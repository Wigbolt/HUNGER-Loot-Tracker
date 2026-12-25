// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    // Offline build with RaidChecks and -p:StartupObject=Loot.LateSaveChecks.
    public static class LateSaveChecks {
        [STAThread] public static int Main(){
            Init();
            using var app=new Loot();
            var root=app.reportFolder;
            if(!Path.GetFullPath(root).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase)
                || Directory.Exists(root))throw new Exception("Fresh fixture directory required");
            const string id="Run-20261224-101400-000-ff01";
            app.logFile=Path.Combine(AppContext.BaseDirectory,"Logs",id+".txt");
            app.runStarted=DateTime.UtcNow.AddSeconds(-245);
            app.CheckReading("late results",true,0,0,[]);
            app.FinishRun(DialogResult.Yes,DateTime.UtcNow);
            app.FlushPng();
            var run=app.detailRun;
            string details=Path.Combine(root,id+".details"),clock=TimeFile(root,id);
            string before=File.ReadAllText(details);
            using(var locked=new FileStream(details,FileMode.Open,FileAccess.Read,FileShare.None)){
                run.map=app.raidLocation=Bridge;
                run.party=app.party=2;
                app.SaveDetails(run);
            }
            if(File.ReadAllText(details)!=before)throw new Exception("Lost last good details");
            Directory.CreateDirectory(clock); // Simulate transient denial at the target, independent of ACLs.
            app.ApplyGameTime(4);
            Directory.Delete(clock);
            if(run.minutes!=-1 || app.retryClock!=run || app.retryDetails!=run)throw new Exception("Lost retry or premature clock");
            app.RetryReportWrites(SnapshotReport(run));
            if(File.Exists(clock) || File.ReadAllText(details)!=before)throw new Exception("Wrong report accepted");
            app.RetryReportWrites(run);
            app.RetryReportWrites(run);
            app.FlushPng();
            app.RefreshJournal();
            var row=app.journal[0];
            Console.WriteLine($"Reload: map={row.map??"unknown"}, party={row.party}, minutes={row.minutes}, result={row.result}");
            if(app.retryDetails!=null || app.retryClock!=null || Directory.GetFiles(root,"*.tmp").Length>0)
                throw new Exception("Leftover retries or temporary files");
            app.BeginClock(run,DialogResult.Yes);
            app.ApplyGameTime(6);
            if(File.ReadAllText(clock)!="4" || run.minutes!=4)throw new Exception("Replaced first game time");
            using(var locked=new FileStream(details,FileMode.Open,FileAccess.Read,FileShare.None)){
                app.SaveDetails(run);
                for(int i=0;i<8;i++)app.RetryReportWrites(run);
                if(app.detailAttempts!=0 || app.retryDetails!=null)throw new Exception("Unbounded retry");
            }
            Console.WriteLine("PASS locked details, blocked minutes, isolated report, first clock preserved, retries bounded");
            return row.map==Bridge && row.party==2 && row.minutes==4 && row.result=="Extracted" && app.journal.Count==1?0:1;
        }
    }
}
