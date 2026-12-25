// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;

partial class Loot
{
    static void CheckPartyHistory()
    {
        using(var app=new Loot()) {
            app.lastParty=app.party=3;
            app.raidLocation="Sarlat Farm";
            app.ResetDetails(true);
            if(app.party!=0 || app.lastParty!=0 || app.raidLocation!="Sarlat Farm")
                throw new Exception("Stale group after dismissed end prompt");
            Directory.CreateDirectory(app.reportFolder);
            string path=Path.Combine(app.reportFolder,"history.txt");
            string prior=File.Exists(path)?File.ReadAllText(path):null;
            string[] labels={"","Solo","Duo","Trio"};
            if(PartyLabel(-1)!="" || PartyLabel(4)!="") throw new Exception("Invalid party label");
            var records=new string[8];
            int[] sizes={2,0,0,0,0,1,2,3};
            for(int i=0;i<records.Length;i++) {
                var run=new Expedition { map=i==5?Bridge:i==6?Forest:null,id="Run-20261215-143000-000-a10"+i,party=sizes[i],
                    result=i==6?"Died":"Extracted",value=100*(i+1),seconds=60 };
                records[i]=run.Record();
                string details=Path.Combine(app.reportFolder,run.id+".details");
                if(i==0) File.WriteAllText(details,"Sarlat Farm|2|False|");
                else if(i==1) File.WriteAllText(details,"Sarlat Farm|4|False||False");
                else if(i==2) File.WriteAllText(details,"broken|1");
                else if(i!=3) app.SaveDetails(run); // Entry 3 predates metadata.
                var copy=Expedition.Parse(records[i]);
                app.ReadDetails(copy);
                if(i==6 && copy.map!=Forest)throw new Exception("Lost Sombre Forest");
                if(i==5 && copy.map!=Bridge) throw new Exception("Lost Jacques Bridge");
                if(copy.party!=sizes[i] || PartyLabel(copy.party)!=labels[sizes[i]] || copy.Record()!=records[i])
                    throw new Exception("Unexpected saved party for "+run.id);
            }
            try {
                File.WriteAllLines(path,records);
                app.RefreshJournal();
                if(app.journal.Count!=records.Length) throw new Exception("Party history count");
                for(int i=0;i<records.Length;i++) {
                    var run=app.journal[records.Length-1-i];
                    if(run.Record()!=records[i] || run.party!=sizes[i]) throw new Exception("Party history mismatch "+i);
                }
                var late=Expedition.Parse(records[4]);
                late.party=2;
                app.SaveDetails(late);
                if(app.journal[3].party!=2 || app.journal[2].party!=1) throw new Exception("Late party update");
                app.RefreshJournal();
                if(app.journal[3].party!=2) throw new Exception("Late party reload");
                if(app.lifetime.wins!=7 || app.lifetime.streak!=1 || app.lifetime.average!=414 ||
                   app.lifetime.perMinute!=414 || app.lifetime.best.value!=800)
                    throw new Exception("Party metadata affected stats");
            } finally {
                if(prior==null) File.Delete(path);
                else File.WriteAllText(path,prior);
            }
        }
        Console.WriteLine("PASS party labels, legacy and missing details, recent history and unchanged stats");
    }
}
