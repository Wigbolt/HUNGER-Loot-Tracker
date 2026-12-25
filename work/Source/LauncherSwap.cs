// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;

internal static class LauncherSwap {
    internal sealed class RollbackFailure : IOException {
        internal readonly string Backup;
        internal RollbackFailure(string backup,Exception startup,Exception failure)
            :base("Launcher rollback failed",new AggregateException(startup,failure)){
            Backup=Path.GetFileName(backup);
        }
    }
    internal static void ReplaceAndStart(string exe,string staged,Action<string> launch)
    {
        string backup=exe+".previous-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".bak";
        File.Replace(staged,exe,backup);
        try { launch(exe); }
        catch(Exception startup) {
            // The backup can still be mapped by this process. Restore from a copy.
            string restore=exe+"."+Guid.NewGuid().ToString("N")+".restore";
            try {
                File.Copy(backup,restore,false);
                if(File.Exists(exe))File.Replace(restore,exe,null);
                else File.Move(restore,exe);
            } catch(Exception failure) when(failure is IOException or UnauthorizedAccessException) {
                // Keep both failures and the backup available for manual recovery.
                throw new RollbackFailure(backup,startup,failure);
            }
            throw;
        }
    }
}
