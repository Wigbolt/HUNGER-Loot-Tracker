// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    // Build RaidChecks with -p:StartupObject=Loot.RaidSaveChecks and a fresh -o directory.
    public static class RaidSaveChecks {
        [STAThread] public static int Main(){
            Init();
            using var app=new Loot();
            var root=app.reportFolder;
            if(!Path.GetFullPath(root).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase)
                || Directory.Exists(root))throw new Exception("Use an isolated fresh output directory");
            Directory.CreateDirectory(root);
            string file=Path.Combine(root,"history.txt");
            var lines=Enumerable.Range(1,29).Select(i=>$"Run-202612{i:00}-120000-000-abcd|Extracted|100|0|124|True").ToArray();
            var clean=string.Join(Environment.NewLine,lines)+Environment.NewLine;
            File.WriteAllText(file,clean);
            app.RefreshJournal();
            var stats=app.allStats;
            if(stats.count!=29 || stats.wins!=29 || stats.maps.Single().name!="Unknown" ||
               stats.maps.Single().count!=29 || stats.groups.Single().name!="Unknown" ||
               app.journal.Any(r=>r.Duration!="~2:04" || !r.partial))throw new Exception("Missing metadata");
            Console.WriteLine("PASS 29/29 extracted, 29 unknown map and party, zero on each named map, ~2:04");
            int failures=0;
            void Check(bool ok,string info){
                Console.WriteLine((ok?"PASS ":"FAIL ")+info);
                if(!ok)failures++;
            }
            void Death(string suffix,string tail){
                File.WriteAllText(file,clean+tail);
                using var owner=new Loot();
                owner.logFile=Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Run-20261230-111111-111-"+suffix+".txt");
                owner.runStarted=DateTime.UtcNow.AddSeconds(-245);
                owner.CheckReading("death",true,0,0,[]);
                owner.FinishRun(DialogResult.No,DateTime.UtcNow);
                owner.FlushPng();
                var id=owner.detailRun.id;
                owner.detailRun.map=Forest;
                owner.detailRun.party=2;
                owner.detailRun.cause="Waif";
                owner.SaveDetails(owner.detailRun);
                owner.ApplyGameTime(4);
                owner.FlushPng();
                app.RefreshJournal();
                var row=app.journal.Find(r=>r.id==id);
                var s=app.allStats;
                Check(s.wins==29 && s.count==30 && row?.result=="Died" && row.map==Forest && row.party==2 &&
                    row.minutes==4 && row.cause=="Waif" && s.maps.Single(g=>g.name==Forest).count==1 &&
                    File.Exists(owner.lastReport) && File.Exists(LootPath(owner.lastReport)),
                    $"tail={tail.Length}, reload {s.wins}/{s.count}, death={row?.result}, map={row?.map}, party={row?.party}, minutes={row?.minutes}");
            }
            Death("abcd","");
            Death("abce","Run-20261230-091000|Died|");
            Check(Percent(199,200)!="100%","199/200 displayed as "+Percent(199,200));
            Check(Percent(9999,10000,true)=="<100%" && Percent(29,29,true)=="100%" &&
                Percent(29,30,true)=="96.7%" && Percent(0,0,true)=="—","Atlas rounding and actual perfect rate");
            File.WriteAllText(file,clean.TrimEnd());
            AppendRun(file,new Expedition{id="Run-bb1",result="Died"});
            Check(ReadHistory(file).Count==30 && File.ReadAllText(file).StartsWith(clean),
                "Unterminated valid last record retained");
            return failures;
        }
    }
}
