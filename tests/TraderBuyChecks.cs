// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;

partial class Loot {
    public static int CheckTraderBuy(){
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var item=new TraderQuote("Stock",1,"Copper",5,750);
        var visit=new TraderSnapshot(now,"Live","Eloise",2,now.AddHours(1),[],[item]);
        var history=new BestQuotes();
        BuyChange? Check(TraderQuote q)=>BuyChange.Compare(history.Rates,visit,q);
        void Require(bool ok,string label){if(!ok)throw new Exception(label);}
        Require(Check(item)==null,"No previous visits");
        history.Add(visit);
        Require(Check(item)==null,"Same restock");
        var past=visit with {Seen=now.AddHours(-2),Restock=now.AddHours(-1),Stock=[item with {Copper=1000}]};
        history.Add(past with {Rank=1});
        history.Add(past with {Vendor="Louis"});
        Require(Check(item)==null,"Different trader or rank");
        history.Add(past with {Seen=now.AddHours(-4),Restock=now.AddHours(-3),Stock=[item with {Copper=2000}]});
        history.Add(past);
        Require(Check(item with {Slot=3}) is {Previous:1000,Difference:250,Percent:25,Label:"SAVE 25%"},"Last match across slots");
        Require(Check(item with {Copper=1120}) is {Difference:-120,Percent:-12,Label:"PAY 12% MORE"},"Higher price");
        Require(Check(item with {Copper=1000}) is {Difference:0,Row:"Same"},"Same price");
        Require(Check(item with {Badge=1})==null&&Check(item with {Name="Other"})==null,"Different badge or name");
        Require(Check(item with {Copper=null})==null&&Check(item with {Copper=0})==null&&Check(item with {Name=null})==null,"Unreadable");
        Require(BuyChange.Compare(history.Rates,visit with {Restock=now},item)==null&&
            BuyChange.Compare(history.Rates,visit with {Restock=null},item)==null,"Reset or missing timer");
        Require(new BuyChange(10000,1).Row=="<0.1% less","Small savings");
        BuyChange? Advice(params TraderSnapshot[] visits){
            var index=new BestQuotes();
            foreach(var snapshot in visits)index.Add(snapshot);
            return BuyChange.Compare(index.Rates,visit,item);
        }
        var repeat=past with {Seen=past.Seen.AddMinutes(1),Restock=past.Restock?.AddSeconds(5)};
        var conflict=repeat with {Stock=[item with {Slot=3,Copper=600}]};
        var batch=new[]{past,conflict,visit};
        var folder=Directory.CreateTempSubdirectory("trader-buy-");
        var file=Path.Combine(folder.FullName,"visits.json");
        try{
            UserData.SaveJson(file,batch);
            var loaded=TraderJournal.Load(folder.FullName,out int skipped);
            Require(skipped==0&&loaded.Length==3&&loaded[0].Seen==visit.Seen,"Reload newest first");
            var live=Advice(batch);
            var reload=Advice(loaded);
            if(live!=null||reload!=null){
                Console.Error.WriteLine($"Conflicting asks gave live '{live?.Label}' and reloaded '{reload?.Label}'");
                return 1;
            }
            string valid=System.Text.Json.JsonSerializer.Serialize(visit);
            string mixed=$"[null,{valid},{{\"Rank\":\"invalid\"}}]";
            File.WriteAllText(file,mixed);
            var recovered=TraderJournal.Load(folder.FullName,out int rejected);
            Require(rejected==2 && recovered.Length==1 && recovered[0].Vendor==visit.Vendor &&
                File.ReadAllText(file)==mixed,"Isolate bad visits without rewriting history");
        }finally{File.Delete(file);folder.Delete();}
        Require(Advice(past,repeat,visit)?.Previous==1000&&Advice(visit,repeat,past)?.Previous==1000,"Identical repeats");
        Require(Advice(past,conflict,past,visit)==null,"Repeat cannot resolve a conflict");
        foreach(int step in new[]{3,4,5}){
            var bridge=repeat with {Restock=past.Restock?.AddSeconds(step)};
            var late=conflict with {Restock=past.Restock?.AddSeconds(2*step)};
            var observations=new[]{past,bridge,late,visit};
            for(int a=0;a<4;a++)for(int b=0;b<4;b++)for(int c=0;c<4;c++){
                if(a==b || b==c || a==c)continue;
                int d=6-a-b-c;
                Require(Advice(observations[a],observations[b],observations[c],observations[d])==null,
                    $"Overlapping timer readings at {step}s in order {a}{b}{c}{d}");
            }
            var liveIndex=new BestQuotes();
            foreach(var snapshot in observations)liveIndex.Add(snapshot);
            Require(BuyChange.Compare(liveIndex.Rates,visit,item)==null,"Live timer chain");
            Require(Advice(past,late,visit)?.Previous==600,"Separated restocks");
        }
        Require(Advice(past,visit,visit with {Stock=[item with {Copper=600}]})==null,"Conflicting current stock");
        // More than two separate groups may still be connected by delayed readings.
        // Verify both sides of the history/live boundary, including the current visit.
        foreach(int step in new[]{3,4,5})
        foreach(bool disagree in new[]{true,false}){
            var chain=new System.Collections.Generic.List<TraderSnapshot>();
            foreach(int offset in new[]{0,2,4,1,3}){
                var sample=offset==0 && disagree?conflict:past;
                chain.Add(sample with {Restock=past.Restock?.AddSeconds(step*offset)});
            }
            chain.Add(visit);
            for(int split=0;split<=chain.Count;split++){
                var index=new BestQuotes();
                // Journal entries arrive most recent first, live entries in arrival order.
                for(int i=split-1;i>=0;i--)index.Add(chain[i]);
                for(int i=split;i<chain.Count;i++)index.Add(chain[i]);
                Require(BuyChange.Compare(index.Rates,visit,item)?.Previous==(disagree?(int?)null:1000),
                    $"Delayed restock chain at {step}s with split {split}, conflict {disagree}");
            }
        }
        var fresh=past with {Seen=now.AddMinutes(-30),Restock=now.AddMinutes(-10),Stock=[item with {Copper=900}]};
        Require(Advice(past,fresh,fresh with {Stock=[item]})==null,"No fallback past a conflicting restock");
        Require(Advice(past,conflict with {Rank=1},conflict with {Stock=[item with {Badge=1}]},visit)?.Previous==1000,
            "Conflicts stay scoped to rank and badge");
        Require(Advice(past,conflict,fresh,visit)?.Previous==900&&Advice(visit,fresh,conflict,past)?.Previous==900,
            "Clean restock restores comparison");
        Init();
        var louis=new PilotResult("Louis",2,now.AddHours(1).ToUnixTimeSeconds(),115,2,[]);
        var eloise=louis with {Vendor="Eloise",Rank=4,Roll=105};
        foreach(var order in new[]{new[]{louis,eloise},new[]{eloise,louis}}){
            Require(TraderPilot.BestHint("Rapier",order)==$"Est. {TraderPanel.Ask(725)}  ·  Eloise R4","Higher rounded Rapier estimate");
            Require(TraderPilot.BestHint("Lionne",order)==$"Est. {TraderPanel.Ask(8453)}  ·  Louis R2","Higher rounded Lionne estimate");
            Require(TraderPilot.BestHint("unknown",order)==null,"Unknown hint");
        }
        Console.WriteLine("PASS trader purchase comparison, restock, rank, badge, amount and percentage");
        return 0;
    }
}
