// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

partial class Loot {
    public static void CheckUpdateRecovery(){
        // A private cmd built-in waits on our input pipe. No subprocess or visible UI.
        using var child=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"cmd.exe"),
            "/d /q /c set /p value="){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true});
        using var ready=new EventWaitHandle(true,EventResetMode.ManualReset);
        var dir=Directory.CreateTempSubdirectory("swap-check-");
        try {
            AwaitUpdated(child,ready,0);
            if(child.HasExited)throw new Exception("Ready child stopped");
            ready.Reset();
            string exe=Path.Combine(dir.FullName,"current"),next=exe+".new",old=exe+".bak";
            File.WriteAllText(old,"older");
            File.WriteAllText(exe,"old");
            File.WriteAllText(next,"new");
            try {
                LauncherSwap.ReplaceAndStart(exe,next,_=>AwaitUpdated(child,ready,1));
                throw new Exception("Timeout missing");
            } catch(TimeoutException) {}
            if(!child.HasExited || File.ReadAllText(exe)!="old")throw new Exception("Unsafe rollback");

            File.WriteAllText(next,"new");
            FileStream locked=null;
            try {
                LauncherSwap.ReplaceAndStart(exe,next,path=>{
                    locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None);
                    throw new TimeoutException();
                });
                throw new Exception("Locked rollback succeeded");
            } catch(LauncherSwap.RollbackFailure error) {
                if(File.ReadAllText(Path.Combine(dir.FullName,error.Backup))!="old" ||
                    dir.GetFiles("*.restore").Length!=0)throw;
            } finally { locked?.Dispose(); }

            File.WriteAllText(exe,"old");
            File.WriteAllText(next,"new");
            try {
                LauncherSwap.ReplaceAndStart(exe,next,_=>throw new LauncherSwap.ExitUnconfirmed(new IOException()));
                throw new Exception("Unconfirmed exit ignored");
            } catch(LauncherSwap.RollbackFailure error) {
                if(File.ReadAllText(Path.Combine(dir.FullName,error.Backup))!="old" ||
                   File.ReadAllText(exe)!="new" || File.ReadAllText(old)!="older")throw;
                using var held=File.Open(next,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                foreach(var cause in new Exception[]{error,new TimeoutException(),new NotSupportedException()}){
                    try {
                        try { throw cause; }
                        finally { LauncherSwap.DiscardStaged(next); }
                    } catch(Exception seen) when(ReferenceEquals(seen,cause)) {}
                }
            }
        } finally {
            child.StandardInput.Close();
            child.WaitForExit(2000);
            dir.Delete(true);
        }
        Console.WriteLine("PASS launcher timeout, rollback and locked cleanup");
    }
}
