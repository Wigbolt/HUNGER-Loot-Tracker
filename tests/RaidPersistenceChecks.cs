// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot
{
    // Isolate this test from reports left by other checks in the same build.
    Loot(DirectoryInfo reports):this(){reportFolder=reports.FullName;}

    internal static class RaidPersistenceChecks
    {
        [STAThread] public static int Main()
        {
            FixtureInput.GuardBenchmark();
            Init();
            using var loop=new ApplicationContext();
            int result=1;
            async void Start(object sender,EventArgs args){
                Application.Idle-=Start;
                try {await Check();result=0;}
                catch(Exception error){Console.Error.WriteLine(error);}
                finally {loop.ExitThread();}
            }
            Application.Idle+=Start;
            Application.Run(loop); // Pump UI continuations without showing a window.
            return result;
        }

        static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
        static async Task Check(){
            var root=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"raid-"+Guid.NewGuid().ToString("N")));
            string file=Path.Combine(root.FullName,"history.txt");
            using var app=new Loot(root);
            app.autoReport=app.overlayEnabled=true;
            var started=DateTime.UtcNow.AddSeconds(-245);
            void Begin(string suffix){
                app.logFile=Path.Combine(root.FullName,"Run-20261215-111111-111-"+suffix+".txt");
                app.CheckReading("inventory",true,0,0,[]);
                app.AddFind("Copper Ore",3,15);
                app.runStarted=started;
            }
            void Banner(int ms){
                if(app.reported || !app.resultSequence.Observe(DialogResult.No,DateTime.UnixEpoch.AddMilliseconds(ms)))return;
                app.resultSequence.Clear();
                app.ShowRaidOverlay(IntPtr.Zero,DialogResult.No);
            }
            async Task Settled(Loot owner){
                for(int i=0;owner.savingRun && i<300;i++)await Task.Delay(20);
                Require(!owner.savingRun && !owner.ending && owner.raidReport==null,"Stuck save or unexpected panel");
                owner.FlushPng();
            }
            Begin("ab12");
            using(var held=File.Open(file,FileMode.Create,FileAccess.ReadWrite,FileShare.None)){
                Banner(0); Banner(150); Banner(300);
                await Task.Delay(70);
                Require(app.savingRun && !app.reported && held.Length==0,"UI blocked or false success during lock");
                app.ShowRaidOverlay(IntPtr.Zero,DialogResult.No);
                app.loot=999;
            }
            await Settled(app);
            Banner(900); Banner(1050); Banner(1200);
            app.ShowRaidOverlay(IntPtr.Zero,DialogResult.No);
            app.RefreshJournal();
            int raw=File.ReadAllLines(file).Length;
            Console.WriteLine($"lock then failed XP: raw={raw}, reloaded={app.journal.Count}, reported={app.reported}, prompted={app.resultSequence.prompted}, loot={app.journal.FirstOrDefault()?.value}");
            Require(raw==1 && app.reported && app.journal.Single() is {result:"Died",value:45},"Lost or duplicate death");
            string first=app.lastReport;
            Require(File.Exists(first) && File.Exists(LootPath(first)) && app.pendingPreview==app.detailRun,"Missing report");

            app.ResetRun(); Begin("ab13");
            _=app.Handle;
            using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                Banner(2000); Banner(2150); Banner(2300);
                app.Close();
                Require(app.savingRun && app.closeAfterSave && !app.IsDisposed,"Close did not wait for the pending append");
                await Settled(app);
                await Task.Yield();
                Console.WriteLine($"Exhausted lock: closed={app.IsDisposed}, deferred={app.closeAfterSave}, probe delayed={app.nextResultProbe>DateTime.UtcNow}");
                Require(!app.IsDisposed && !app.closeAfterSave,"Failed append honored or retained a deferred close");
                Require(app.nextResultProbe>DateTime.UtcNow,"No probe delay after exhausting lock retries");
                Require(!app.reported && app.resultSequence.prompted==DialogResult.None &&
                    File.ReadAllLines(file).Length==1,"Exhaustion marked the outcome as saved");
            }
            Banner(5000); Banner(5150);
            Require(!app.savingRun && !app.reported,"Confirmation reused old votes");
            Banner(5300);
            await Settled(app);
            Require(app.reported && app.detailRun.id.EndsWith("ab13") && File.ReadAllLines(file).Length==2,"Reconfirmation suppressed");
            Console.WriteLine("PASS bounded lock failure and fresh loss confirmation with the same start time");

            app.ResetRun(); Begin("ab14");
            Task save;
            using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                save=app.FinishRun(DialogResult.Yes,started.AddSeconds(220));
                await Task.Delay(70);
                Require(!save.IsCompleted && !app.reported,"Extraction blocked");
            }
            await save;
            await Settled(app);
            var run=app.detailRun;
            Require(run is {result:"Extracted",value:45,seconds:220},"Wrong extraction");
            // The late XP clock updates only the minutes file. A concurrent history lock
            // must not empty Atlas or drop the saved raids from the session totals.
            string savedRows=File.ReadAllText(file);
            using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None))
                app.ApplyGameTime(4);
            app.FlushPng();
            Console.WriteLine($"Late clock under lock: rows={app.journal.Count}, wins={app.allStats.wins}, minutes={app.journal.FirstOrDefault()?.minutes}");
            Require(!app.journalError && app.journal.Count==3 && app.journal[0].id==run.id &&
                app.journal[0].minutes==4 && File.ReadAllText(file)==savedRows,"Locked history lost raids after late clock");
            AppendRun(file,run);
            var conflict=SnapshotReport(run);
            conflict.result="Died";
            try {AppendRun(file,conflict);throw new Exception("Conflicting outcome accepted");}
            catch(InvalidDataException){}
            using var fresh=new Loot(root);
            fresh.RefreshJournal();
            Require(File.ReadAllLines(file).Length==3 && fresh.allStats.count==3 && fresh.allStats.wins==1 &&
                fresh.journal[0].minutes==4,"History duplicate after details or repeated append");
            Require(app.journal.Select(r=>r.Record()).SequenceEqual(fresh.journal.Select(r=>r.Record())) &&
                app.allStats.wins==fresh.allStats.wins && app.allStats.seconds==fresh.allStats.seconds &&
                app.sessionStats.seconds==fresh.sessionStats.seconds && app.lifetime.perMinute==fresh.lifetime.perMinute,
                "Late clock stats differ from reloaded history");
            Require(fresh.LoadLoot(first,fresh.journal[2])?.Items.Single() is {Name:"Copper Ore",Final:3,Value:45},"Changed item snapshot");
            Console.WriteLine("PASS locked extraction, exact duplicate, conflicting outcome and late clock");

            app.ResetRun(); Begin("ab15");
            string id=Path.GetFileNameWithoutExtension(app.logFile);
            Directory.CreateDirectory(Path.Combine(root.FullName,id+".details"));
            Directory.CreateDirectory(Path.Combine(root.FullName,id+".png"));
            Banner(6000); Banner(6150); Banner(6300);
            await Settled(app);
            Require(app.reported && app.retryDetails.Contains(app.detailRun) && !File.Exists(app.lastReport),"Export failure not exercised");
            app.RetryReportWrites(app.detailRun);
            app.ShowRaidOverlay(IntPtr.Zero,DialogResult.No);
            Require(File.ReadAllLines(file).Length==4 && !app.savingRun,"Export re-appended history");

            var bad=root.CreateSubdirectory("blocked");
            bad.CreateSubdirectory("history.txt");
            using var denied=new Loot(bad);
            denied.CheckReading("inventory",true,0,0,[]);
            denied.resultSequence.prompted=DialogResult.No;
            denied.ShowRaidOverlay(IntPtr.Zero,DialogResult.No);
            await Settled(denied);
            Require(!denied.reported && denied.resultSequence.prompted==DialogResult.None &&
                denied.lastReport==null && denied.pendingPreview==null,"Permanent error masked or prompt suppressed");
            Console.WriteLine("PASS permanent path error, blocked details and failed PNG without duplicate history");

            app.ResetRun(); Begin("ab16");
            string bare="Run-20261215-111111-111-ab16|Died|45|0|180|False";
            File.AppendAllText(file,bare);
            await app.FinishRun(DialogResult.No,started.AddSeconds(180));
            await Settled(app);
            Require(app.reported && app.detailRun.Record()==bare && File.Exists(app.lastReport) &&
                File.ReadAllLines(file).Length==5,"Already published row was duplicated or left incomplete");
            Console.WriteLine("PASS complete bare final record without appending");

            // The XP screen may be gone when the user confirms the extraction again.
            var folder=root.CreateSubdirectory("locked-xp");
            string history=Path.Combine(folder.FullName,"history.txt");
            using var xp=new Loot(folder);
            xp.logFile=Path.Combine(folder.FullName,"Run-20261215-111111-111-ab18.txt");
            xp.CheckReading("inventory",true,0,0,[]);
            xp.AddFind("Copper Ore",3,15);
            xp.runStarted=started;
            xp.checkDeath=false;
            var votes=xp.resultSequence;
            for(int i=0;i<3;i++)
                Require(votes.Observe(DialogResult.Yes,started.AddMilliseconds(i*145),2,Farm)==(i==2),"Extraction votes");
            xp.party=votes.Party;
            xp.raidLocation=votes.Map;
            votes.Clear();
            xp.pendingOutcome=DialogResult.Yes;
            xp.pendingMinutes=xp.confirmedMinutes=4;
            using(var held=File.Open(history,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
                xp.ShowRaidOverlay(IntPtr.Zero,DialogResult.Yes);
                await Settled(xp);
                Require(!xp.reported && held.Length==0 && votes.prompted==DialogResult.None,"Extraction not retryable");
            }
            xp.pendingMinutes=xp.confirmedMinutes=-1; // No XP screen on the next probe.
            await xp.FinishRun(DialogResult.Yes,DateTime.UtcNow);
            await Settled(xp);
            using var reload=new Loot(folder);
            reload.RefreshJournal();
            var row=reload.journal.Single();
            Console.WriteLine($"Retried extraction: party={row.party}, minutes={row.minutes}, map={row.map}");
            Require(xp.reported && File.ReadAllLines(history).Length==1 &&
                row is {result:"Extracted",value:45,map:Farm,party:2,minutes:4},"Lost XP metadata after a locked extraction");
            Require(xp.party==2 && xp.retryResult==default,"Stale retry state after successful append");

            xp.ResetRun();
            xp.logFile=Path.Combine(folder.FullName,"Run-20261215-111111-111-ab19.txt");
            xp.CheckReading("inventory",true,0,0,[]);
            xp.retryResult=(Path.GetFileNameWithoutExtension(xp.logFile),DialogResult.Yes,3,7);
            await xp.FinishRun(DialogResult.No,DateTime.UtcNow);
            await Settled(xp);
            Require(xp.detailRun is {result:"Died",party:0,minutes:-1},"Conflicting outcome reused failed extraction details");

            // FreezeRun notifies the UI after the append but before the journal reload.
            // Take the lock at that point so this is deterministic even on fast disks.
            var busy=root.CreateSubdirectory("locked-reload");
            string path=Path.Combine(busy.FullName,"history.txt");
            File.WriteAllText(path,"Run-20261215-110000-111-ab20|Died|10|0|120|False\n");
            using var finishing=new Loot(busy);
            finishing.RefreshJournal();
            finishing.logFile=Path.Combine(busy.FullName,"Run-20261215-111111-111-ab21.txt");
            finishing.CheckReading("inventory",true,0,0,[]);
            finishing.AddFind("Copper Ore",3,15);
            finishing.runStarted=started;
            finishing.pendingOutcome=DialogResult.Yes;
            finishing.confirmedMinutes=4;
            FileStream locked=null;
            finishing.runState.TextChanged+=(_,_)=>{
                if(finishing.reported)locked??=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None);
            };
            try{
                await finishing.FinishRun(DialogResult.Yes,started.AddSeconds(220));
                await Settled(finishing);
                Require(locked!=null && finishing.reported,"Did not lock history after append");
            }finally{locked?.Dispose();}
            using var reopened=new Loot(busy);
            reopened.RefreshJournal();
            Console.WriteLine($"Locked reload: rows={finishing.journal.Count}, reopened={reopened.journal.Count}, minutes={reopened.journal[0].minutes}");
            Require(finishing.allStats.count==2 && finishing.allStats.wins==1 && finishing.journal[0].minutes==4 &&
                finishing.journal.Select(r=>r.Record()).SequenceEqual(reopened.journal.Select(r=>r.Record())) &&
                reopened.journal[0] is {value:45,minutes:4} && File.ReadAllLines(path).Length==2,
                "Lock after append lost the journal or confirmed XP time");
            Require(finishing.journalError,"Deletion enabled on potentially stale history");
            // The first delete request after a failed reload may only refresh the list.
            var selected=finishing.journal[0];
            string before=File.ReadAllText(path);
            using(var held=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){
                finishing.DeleteExpedition(finishing,selected);
                Require(finishing.journalError && finishing.journal.Count==2 && finishing.journal[0]==selected,
                    "Retrying a locked journal discarded the visible history");
            }
            finishing.DeleteExpedition(finishing,selected);
            bool recovered=!finishing.journalError && finishing.journal.Count==2 && !finishing.journal.Contains(selected);
            Require(File.ReadAllText(path)==before,"The refresh request deleted a raid");
            Console.WriteLine($"Delete after unlock: recovered={recovered}, rows={finishing.journal.Count}");
            finishing.RefreshJournal();
            Require(!finishing.journalError && finishing.journal.Count==2,"Clean reload did not restore the journal");

            // Completing a previously written row must not move it ahead of a newer expedition.
            AppendRun(path,new Expedition{id="Run-20261215-112222-111-ab22",result="Died",seconds=90});
            reopened.RefreshJournal();
            var ids=reopened.journal.Select(r=>r.id).ToArray();
            var middle=SnapshotReport(reopened.journal[1]);
            middle.party=2;
            using(var held=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None))
                reopened.ApplyJournal(reopened.LoadJournal(),middle);
            int index=reopened.journal.FindIndex(r=>r.id==middle.id);
            Console.WriteLine($"Recovered middle raid: earlier={reopened.journal.Count-index-1}");
            Require(reopened.journalError && index==1 && reopened.journal[index].party==2 &&
                reopened.journal.Select(r=>r.id).SequenceEqual(ids),"Recovery reordered the journal");
            Require(recovered,"Delete did not restore the journal after unlocking");

            // Complete the third bare row after a more valuable fourth raid was recorded.
            // Two different prior extractions also expose a reversed "previous extraction".
            var cards=root.CreateSubdirectory("late-cards");
            string ledger=Path.Combine(cards.FullName,"history.txt");
            const string target="Run-20261215-110000-111-ab32";
            File.WriteAllLines(ledger,[
                "Run-20261215-090000-111-ab30|Extracted|10|0|180|False",
                "Run-20261215-100000-111-ab31|Extracted|30|0|180|False",
                target+"|Extracted|45|0|180|False",
                "Run-20261215-120000-111-ab33|Extracted|900|0|180|False"]);
            var prior=ReadHistory(ledger).GetRange(0,2);
            using var restored=new Loot(cards);
            restored.logFile=Path.Combine(cards.FullName,target+".txt");
            restored.CheckReading("inventory",true,0,0,[]);
            restored.AddFind("Copper Ore",3,15);
            restored.runStarted=started;
            await restored.FinishRun(DialogResult.Yes,started.AddSeconds(180));
            bool CorrectCard(){
                restored.FlushPng();
                using var card=RunCard(restored.detailRun,prior);
                using var expected=new MemoryStream();
                card.Save(expected,System.Drawing.Imaging.ImageFormat.Png);
                return expected.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(restored.lastReport));
            }
            bool initial=CorrectCard();
            restored.ApplyGameTime(4);
            bool clock=CorrectCard();
            restored.party=2;
            restored.raidLocation=Farm;
            restored.ApplyResultDetails(restored.detailRun);
            bool details=CorrectCard();
            Console.WriteLine($"Third card with two predecessors: initial={initial}, clock={clock}, details={details}");
            Require(initial && clock && details && restored.detailRun is {minutes:4,party:2,map:Farm} &&
                File.ReadAllLines(ledger).Length==4,"Late export changed the raid's predecessors");

            app.ResetRun(); Begin("ab17");
            _=app.Handle; // Create the hidden test window so Close follows the normal WinForms path.
            using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                save=app.FinishRun(DialogResult.Yes,started.AddSeconds(205));
                app.Close();
                Require(!app.IsDisposed && app.savingRun,"Closing interrupted a confirmed raid");
            }
            await save;
            for(int i=0;!app.IsDisposed && i<100;i++)await Task.Delay(20);
            Require(app.IsDisposed && File.ReadAllLines(file).Length==6 && File.Exists(app.lastReport) &&
                File.Exists(LootPath(app.lastReport)),"Deferred close lost a report or did not finish");
            Console.WriteLine("PASS close during locked save waits for one report and then exits");
        }
    }
}
