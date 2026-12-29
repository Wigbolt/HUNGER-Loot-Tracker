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
            if(run.minutes!=-1 || !app.retryClock.ContainsKey(run) || !app.retryDetails.Contains(run))throw new Exception("Lost retry or premature clock");
            app.RetryReportWrites(SnapshotReport(run));
            if(File.Exists(clock) || File.ReadAllText(details)!=before)throw new Exception("Wrong report accepted");
            app.RetryReportWrites(run);
            app.RetryReportWrites(run);
            app.FlushPng();
            app.RefreshJournal();
            var row=app.journal[0];
            Console.WriteLine($"Reload: map={row.map??"unknown"}, party={row.party}, minutes={row.minutes}, result={row.result}");
            if(app.PendingReportWrites || Directory.GetFiles(root,"*.tmp").Length>0)
                throw new Exception("Leftover retries or temporary files");
            app.BeginClock(run,DialogResult.Yes);
            app.ApplyGameTime(6);
            if(File.ReadAllText(clock)!="4" || run.minutes!=4)throw new Exception("Replaced first game time");
            using(var locked=new FileStream(details,FileMode.Open,FileAccess.Read,FileShare.None)){
                app.SaveDetails(run);
                for(int i=0;i<8;i++)app.RetryReportWrites(run);
                if(app.detailAttempts!=0 || !app.retryDetails.Contains(run))throw new Exception("Unbounded retry or lost pending details");
            }
            Console.WriteLine("PASS locked details, blocked minutes, isolated report, first clock preserved, retries bounded");
            return row.map==Bridge && row.party==2 && row.minutes==4 && row.result=="Extracted" && app.journal.Count==1?0:1;
        }

        internal static void CheckPendingSwitch(DirectoryInfo fixtures){
            Init();
            foreach(int automaticRetries in new[]{2,3}){
                CheckPendingSwitch(fixtures.CreateSubdirectory("locked-"+automaticRetries),automaticRetries,removed:false);
            }
            CheckPendingSwitch(fixtures.CreateSubdirectory("removed"),3,removed:true);
            CheckPreviousRaid(fixtures.CreateSubdirectory("previous"),removed:false);
            CheckPreviousRaid(fixtures.CreateSubdirectory("previous-removed"),removed:true);
            CheckPreviousRaid(fixtures.CreateSubdirectory("previous-close"),removed:false,closing:true);
            CheckMalformedClock(fixtures.CreateSubdirectory("malformed"),competingValue:false);
            CheckMalformedClock(fixtures.CreateSubdirectory("competing"),competingValue:true);
        }

        static void CheckPreviousRaid(DirectoryInfo reports,bool removed,bool closing=false){
            using var app=new Loot(reports);
            string root=reports.FullName;
            Expedition Finish(string id){
                app.logFile=Path.Combine(root,id+".txt");
                app.runStarted=DateTime.UtcNow.AddSeconds(-245);
                app.CheckReading("late results",true,0,0,[]);
                app.FinishRun(DialogResult.Yes,DateTime.UtcNow).GetAwaiter().GetResult();
                app.FlushPng();
                return app.detailRun;
            }
            var first=Finish("Run-20261224-101400-000-ff04");
            string details=Path.ChangeExtension(app.lastReport,".details"),clock=TimeFile(root,first.id);
            string firstCard=app.lastReport;
            Directory.CreateDirectory(clock);
            byte[] secondCard;
            using(var locked=File.Open(details,FileMode.Open,FileAccess.Read,FileShare.None)){
                first.map=Bridge;
                first.party=2;
                app.SaveDetails(first);
                app.ApplyGameTime(4);
                app.ResetRun();
                Finish("Run-20261224-102400-000-ff05");
                app.ApplyGameTime(7);
                app.FlushPng();
                secondCard=File.ReadAllBytes(app.lastReport);
                try { app.FlushCharacterWrites();throw new Exception("Switch dropped a locked previous raid."); }
                catch(IOException){}
            }
            Directory.Delete(clock);
            if(removed)app.RemoveSavedRun(first);
            if(closing){
                app.FlushReportWrites(ReportRetry.Closing);
                app.FlushPng();
            }else app.FlushCharacterWrites();
            app.RefreshJournal();
            if(app.journal[0].minutes!=7 || !File.ReadAllBytes(app.lastReport).AsSpan().SequenceEqual(secondCard))
                throw new Exception("Recovering a previous raid changed the current report.");
            if(removed){
                if(File.Exists(details) || File.Exists(clock) || File.Exists(firstCard))
                    throw new Exception("Recovered a deleted previous raid.");
            }else if(app.journal[1].minutes!=4 || app.journal[1].party!=2 || app.journal[1].map!=Bridge){
                throw new Exception("Previous raid sidecars did not recover.");
            }
            Console.WriteLine("PASS pending previous raid "+(removed?"respects deletion":closing?"recovers at exit":"recovers after next raid"));
        }

        static void CheckMalformedClock(DirectoryInfo reports,bool competingValue){
            const string id="Run-20261224-101400-000-ff03";
            using var app=new Loot(reports);
            string root=reports.FullName;
            app.logFile=Path.Combine(root,id+".txt");
            app.runStarted=DateTime.UtcNow.AddSeconds(-245);
            app.CheckReading("late results",true,0,0,[]);
            app.FinishRun(DialogResult.Yes,DateTime.UtcNow).GetAwaiter().GetResult();
            app.FlushPng();
            string clock=TimeFile(root,id);
            byte[] malformed=[0xef,0xbb,0xbf,(byte)'c',(byte)'o',(byte)'r',(byte)'r',(byte)'u',(byte)'p',(byte)'t'];
            File.WriteAllBytes(clock,malformed);
            app.timedRun=app.detailRun;
            app.ApplyGameTime(4);
            app.RetryReportWrites(app.detailRun);
            app.FlushReportWrites(ReportRetry.Closing);
            if(!File.ReadAllBytes(clock).AsSpan().SequenceEqual(malformed) ||
               Directory.GetFiles(root,"*.corrupt.bak").Length!=0)
                throw new Exception("Automatic clock retries archived or replaced the malformed file.");
            using(var locked=File.Open(clock,FileMode.Open,FileAccess.Read,FileShare.None)){
                try { app.FlushCharacterWrites();throw new Exception("Switching ignored a locked duration file."); }
                catch(IOException){}
                if(!app.retryClock.ContainsKey(app.detailRun) || Directory.GetFiles(root,"*.corrupt.bak").Length!=0)
                    throw new Exception("Recovery touched a locked duration.");
            }
            if(competingValue)File.WriteAllText(clock,"7");
            app.FlushCharacterWrites();
            app.FlushCharacterWrites();
            var backups=Directory.GetFiles(root,"*.corrupt.bak");
            bool preserved=competingValue?backups.Length==0:
                backups.Length==1 && File.ReadAllBytes(backups[0]).AsSpan().SequenceEqual(malformed);
            if(app.retryClock.Count!=0 || File.ReadAllText(clock)!=(competingValue?"7":"4") || !preserved)
                throw new Exception("Recovery lost the original malformed file or overwrote a valid duration.");
            Console.WriteLine("PASS explicit malformed duration recovery "+(competingValue?
                "preserves a competing valid result":"keeps exactly one byte-for-byte backup"));
        }

        static void CheckPendingSwitch(DirectoryInfo reports,int automaticRetries,bool removed){
            const string id="Run-20261224-101400-000-ff02";
            using var app=new Loot(reports);
            string root=reports.FullName;
            app.logFile=Path.Combine(root,id+".txt");
            app.runStarted=DateTime.UtcNow.AddSeconds(-245);
            app.CheckReading("late results",true,0,0,[]);
            app.FinishRun(DialogResult.Yes,DateTime.UtcNow).GetAwaiter().GetResult();
            app.FlushPng();
            var run=app.detailRun;
            string details=Path.Combine(root,id+".details"),clock=TimeFile(root,id);
            string before=File.ReadAllText(details);
            Directory.CreateDirectory(clock);
            using(var locked=File.Open(details,FileMode.Open,FileAccess.Read,FileShare.None)){
                run.map=Bridge;
                run.party=2;
                app.SaveDetails(run);
                app.timedRun=run;
                app.ApplyGameTime(4);
                for(int i=0;i<automaticRetries;i++)app.RetryReportWrites(run);
                if(app.detailAttempts!=3-automaticRetries || app.clockAttempts!=3-automaticRetries)
                    throw new Exception("Incorrect remaining retry budget.");
                try { app.FlushCharacterWrites();throw new Exception("Pending report data allowed a character switch."); }
                catch(IOException){}
                if(!app.retryDetails.Contains(run) || !app.retryClock.ContainsKey(run) || app.detailAttempts!=0 || app.clockAttempts!=0)
                    throw new Exception("Failure on the last retry lost a pending report write.");
            }
            Directory.Delete(clock);
            app.RetryReportWrites(run);
            if(File.Exists(clock) || File.ReadAllText(details)!=before)
                throw new Exception("An exhausted retry re-opened automatic polling.");
            app.detailsUntil=DateTime.UtcNow.AddSeconds(-1);
            if(removed){
                // Preserve the stale in-memory row to exercise the retry's
                // on-disk verification even without a journal refresh.
                UserData.Write(Path.Combine(root,"history.txt"),"");
                File.Delete(details);
                File.Delete(app.lastReport);
            }
            app.FlushCharacterWrites();
            if(app.PendingReportWrites)
                throw new Exception("A deliberate retry did not settle the pending writes.");
            if(removed){
                if(File.Exists(details) || File.Exists(clock) || File.Exists(app.lastReport))
                    throw new Exception("Switching recreated sidecars or a card for a deleted raid.");
            }else if(!File.ReadAllText(details).StartsWith(Bridge+"|2|") || File.ReadAllText(clock)!="4"){
                throw new Exception("Unlocking did not recover exhausted sidecar writes.");
            }
            Console.WriteLine("PASS pending character switch retries "+(removed?"respect raid removal":
                "settle after unlocking with "+automaticRetries+" automatic retries"));
        }
    }
}
