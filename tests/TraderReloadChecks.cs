// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;

partial class Loot {
    static void CheckHistoryPrices(string directory){
        if(Directory.Exists(directory))throw new Exception("Fresh price fixture required");
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var gold=new TraderQuote("Items",1,"Gold Key",1,2048);
        var ask=gold with {Section="Stock",Copper=8887};
        var visit=new TraderSnapshot(now,"Live","Louis",1,now.AddMinutes(30),
            [gold,new("Items",2,"Silver Key",1,1008),new("Items",3,"Bronze Key",1,368),
             gold with {Slot=4,Badge=5},gold with {Slot=5,Name="Gold-Key"},gold with {Slot=6,Name="gold key"},
             gold with {Slot=7,Name=null},gold with {Slot=8,Name="The Pit Key"}],
            [ask,ask with {Slot=2,Badge=5,Copper=10000}]);
        var file=Path.Combine(directory,"visits.json");
        UserData.SaveJson(file,new[]{visit,visit with {Rank=4},visit with {Restock=null,Seen=now.AddMinutes(1)}});
        var reads=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        var priceOf=HistoryPrices(name=>{
            if(!reads.Add(name))throw new Exception("Duplicate price read for "+name);
            return TraderBaseCopper(name);
        });
        var index=new BestQuotes();
        var rows=TraderJournal.Load(directory,out int skipped,priceOf);
        foreach(var row in rows)index.Add(row,priceOf);
        var next=visit with {Seen=now.AddHours(1),Restock=now.AddHours(2)};
        if(skipped!=1||rows.Length!=2||rows[0].Restock!=null||reads.Count!=6||
           index.Rates.Compare(rows[1],now) is not [{Roll:80}]||
           index.Rates.Previous(next,ask)!=8887||index.Rates.Previous(next,ask with {Badge=5})!=10000||
           priceOf("Gold Key")!=2560||priceOf("Gold-Key")!=null||priceOf("gold key")!=null||
           priceOf(null)!=null||priceOf("The Pit Key")!=null||priceOf(KeyLabel)!=null)
            throw new Exception("Price identity, rank, legacy or badge regression");

        var clockless=next with {Restock=null};
        index.Rates.Add(next);
        if(index.Rates.Previous(clockless,ask)!=8887)throw new Exception("Lost uncontested previous price");
        index.Rates.Add(next with {Stock=[ask with {Copper=9001}]});
        if(index.Rates.Previous(clockless,ask)!=null || index.Rates.Previous(next,ask)!=null ||
           index.Rates.Previous(clockless,ask with {Badge=5})!=10000)
            throw new Exception("Current price conflict leaked an older price or crossed badges");

        // A later catalog can contain a second same-name variant. Neither result may outlive its load.
        var variant=new Product{name="Gold Key",price=5000,max=5};
        products.Add(variant);
        try{
            if(HistoryPrices(TraderBaseCopper)("Gold Key")!=null||TraderJournal.Load(directory,out _).Length!=3)
                throw new Exception("Reused positive result across loads");
        }finally{products.Remove(variant);}
        if(TraderJournal.Load(directory,out _).Length!=2)throw new Exception("Reused ambiguous result across loads");
        Console.WriteLine("PASS one lookup per exact name, aliases, epic keys, badges, rank and catalog reload");
    }

    public static int CheckTraderReload(){
        FixtureInput.GuardBenchmark();
        if(positionFile!=Path.Combine(AppContext.BaseDirectory,"reload","position.txt"))
            throw new InvalidOperationException("Run the isolated RaidChecks harness.");
        Init();
        CheckHistoryPrices(Path.Combine(Path.GetDirectoryName(positionFile),"price-fixture"));
        var folder=Path.Combine(Path.GetDirectoryName(positionFile),"TraderCommunity");
        if(Directory.Exists(folder))throw new Exception("Fresh fixture directory required");
        UserData.Write(Path.Combine(folder,"participation.txt"),"1");
        var cache=Path.Combine(folder,"quotes.json");
        int failures=0;
        foreach(bool legacy in new[]{false,true}){
            var clock=new SyncClock();
            clock.Advance(120); // Keep the freshly saved Louis visit before the simulated cutoff.
            var now=clock.GetUtcNow();
            var gold=new TraderQuote("Items",1,"Gold Key",1,2048);
            var timed=new TraderSnapshot(now.AddMinutes(-4),"Live","Eloise",1,now.AddSeconds(5),[gold],[]);
            var unknown=timed with {Restock=null,Seen=now.AddMinutes(-3)};
            var wire=new PilotFixture{Offline=true};
            var quote=new PilotResult("Eloise",1,now.ToUnixTimeSeconds()+6,120,2,[]);
            var orphan=unknown with {Vendor="Henriette"};
            using var app=new PreviewLauncher();
            app.traderProfile=legacy?"Second":"Main";
            var dir=app.HistoryDirectory;
            if(Directory.Exists(dir))throw new Exception("Fresh fixture directory required");
            var file=Path.Combine(dir,"visits.json");
            UserData.SaveJson(file,legacy?new[]{timed,unknown,orphan}:new[]{timed});
            var original=File.ReadAllBytes(file);
            UserData.SaveJson(cache,new {Received=now,Rows=new[]{quote}});
            using var pilot=app.pilot=new TraderPilot(folder,new HttpClient(wire,false),clock);
            var prior=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            try{app.LoadPilotRanks().GetAwaiter().GetResult();}
            finally{SynchronizationContext.SetSynchronizationContext(prior);}
            var view=new TraderView(new("Louis",1,null,[]),[],[
                new("Items",1,"Gold Key",1,2560),new("Items",2,"Silver Key",1,1260),new("Items",3,"Bronze Key",1,460)]);
            var cursor=new Point(1312,733);
            app.TraderFeedback(view,cursor);app.TraderFeedback(view,cursor);
            var index=app.historicalQuotes.GetAwaiter().GetResult();
            if(app.traderJournal.Saved!=null || Directory.GetFiles(dir,"*.json").Length!=1 ||
                pilot.Prices.Length!=1 || wire.Reads+wire.Attempts!=0)throw new Exception("Invalid startup fixture");
            view=view with {Shop=view.Shop with {Remaining=TimeSpan.FromHours(1)}};
            app.TraderFeedback(view,cursor);
            string feedback=app.TraderFeedback(view,cursor);
            var here=app.traderJournal.Saved??throw new Exception("Missing confirmed shop");
            var ranks=index.Rates.Compare(here,now,pilot.Prices);
            using var panel=new TraderPanel();
            panel.Prepare(view,0,1,here,index,null,pilot.Prices,now);
            var rows=TraderJournal.Load(dir,out int skipped);
            bool intact=skipped==0 && rows.Length==(legacy?4:2) && File.ReadAllBytes(file).SequenceEqual(original) &&
                rows.Count(s=>s.Restock==null)==(legacy?2:0);
            var hint=pilot.Hint("Gold Key");
            var full=timed with {Inventory=here.Inventory,Restock=here.Restock};
            var model=CommunityPrices(legacy?[unknown,full]:[full],[],true,"Gold Key",now);
            bool local=model.SingleOrDefault()?.Inventory.Single().Copper==2560;
            var next=quote with {Until=now.AddHours(1).ToUnixTimeSeconds()};
            clock.Advance(5);
            UserData.SaveJson(cache,new {Received=now.AddSeconds(5),Rows=new[]{next}});
            pilot.Configure(1,false);
            bool recovered=index.Rates.Compare(here,now.AddSeconds(5),pilot.Prices) is [{Vendor:"Eloise",Community:true},_] &&
                pilot.Hint("Gold Key")?.Contains("Eloise R1")==true;
            var orphanRank=index.Rates.Rank("Henriette");
            bool ok=intact && local && recovered && orphanRank==null && ranks is [{Vendor:"Louis"}] &&
                hint==null && panel.RateSource==null && !feedback.Contains("Community");
            Console.WriteLine($"{(ok?"PASS":"FAIL")} legacy={legacy} intact={intact} local={local} recovered={recovered} "+
                $"orphanRank={orphanRank??0} ranks={ranks.Length} panel={panel.RateSource??"none"} hint={hint??"none"} feedback={feedback}");
            if(!ok)failures++;
        }
        return failures==0?0:1;
    }
}
