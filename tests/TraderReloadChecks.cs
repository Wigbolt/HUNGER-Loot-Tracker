// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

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

    static void CheckRetainedRateOnReload(){
        using var app=new PreviewLauncher();
        app.traderProfile="Main";
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var end=now.AddMinutes(30);
        var gold=new TraderQuote("Items",1,"Gold Key",1,2560);
        var full=new TraderSnapshot(now.AddMinutes(-2),"Live","Henriette",1,end,
            [gold,new("Items",2,"Silver Key",1,1260),new("Items",3,"Bronze Key",1,460)],[]);
        var sale=full with {Seen=now.AddMinutes(-1),Inventory=[gold]};
        var visits=new[]{sale,full,
            full with {Vendor="Mr Sweet"},sale with {Vendor="Mr Sweet",Inventory=[gold with {Copper=2048}]},
            full with {Vendor="Jean Fondeur"},sale with {Vendor="Jean Fondeur",Restock=end.AddMinutes(1)},
            full with {Vendor="Filthy François"},sale with {Vendor="Filthy François",Rank=2,Inventory=[]}};
        UserData.SaveJson(Path.Combine(app.HistoryDirectory,"sales.json"),visits);
        app.TraderFeedback(new(new("Henriette",1,null,[]),[],[]),Point.Empty);
        var rates=app.historicalQuotes.GetAwaiter().GetResult().Rates;
        if(rates.Compare(sale,now) is not [{Vendor:"Henriette",Roll:100,Community:false}])
            throw new Exception("Reload changed a confirmed trader rate after a sale, conflicting bid, restock or rank change");
        Console.WriteLine("PASS confirmed rate survives a sale and reload only within its rank and restock");
    }

    static void CheckTraderProfileUnlock(){
        using var app=new PreviewLauncher();
        if(ReadTraderProfile()!="Main")throw new Exception("Missing default trader profile");
        UserData.Write(TraderProfileFile,"Second");
        void RequireBlocked(){
            try{_ = app.HistoryDirectory;}
            catch(IOException){return;}
            throw new Exception("Unavailable trader profile fell back to another history");
        }
        string selected;
        using(File.Open(TraderProfileFile,FileMode.Open,FileAccess.Read,FileShare.None)){
            selected=app.ActiveTraderProfile;
            RequireBlocked();
        }
        File.Delete(TraderProfileFile);
        RequireBlocked();
        UserData.Write(TraderProfileFile,"invalid");
        RequireBlocked();
        UserData.Write(TraderProfileFile,"Second");
        string second=Path.Combine(Path.GetDirectoryName(positionFile),"TraderHistory-2");
        if(app.HistoryDirectory!=second)throw new Exception("Trader profile did not recover after unlock");
        if(selected!=app.ActiveTraderProfile)app.SwitchTraderProfile(selected);
        if(app.traderProfileVersion!=0 || ReadTraderProfile()!="Second")
            throw new Exception("Saving unrelated settings changed the recovered profile");
        using(File.Open(TraderProfileFile,FileMode.Open,FileAccess.Read,FileShare.None))
            if(app.HistoryDirectory!=second)throw new Exception("Lost known trader profile during lock");
        Console.WriteLine("PASS trader profile unlock, missing file after lock, invalid selection and cached profile");
    }

    static int CheckTiedBidsOnReload(){
        using var app=new PreviewLauncher();
        app.traderProfile="Main";
        var now=DateTimeOffset.UnixEpoch.AddDays(2);
        var gold=new TraderQuote("Items",1,"Gold Key",1,2560);
        var full=new TraderSnapshot(now.AddMinutes(-2),"Live","Tie control",1,now.AddMinutes(30),
            [gold,new("Items",2,"Silver Key",1,1260),new("Items",3,"Bronze Key",1,460)],[]);
        var partial=full with {Inventory=[gold]};
        var conflict=partial with {Inventory=[gold with {Copper=2048}]};
        var lower=full with {Inventory=[gold with {Copper=2048},new("Items",2,"Silver Key",1,1008),
            new("Items",3,"Bronze Key",1,368)]};
        TraderSnapshot[] Pair(string vendor,TraderSnapshot a,TraderSnapshot b)=>
            [a with {Vendor=vendor},b with {Vendor=vendor}];
        TraderSnapshot[] visits=[full,partial,lower with {Rank=4},conflict with {Source="Recording"},
            conflict with {Restock=null},conflict with {Restock=full.Seen},..Pair("Tie agree",partial,full),
            ..Pair("Full-small",full,conflict),..Pair("Small-full",conflict,full),
            ..Pair("Full-low",full,lower),..Pair("Low-full",lower,full),
            ..Pair("Small-low",partial,conflict),..Pair("Low-small",conflict,partial),
            ..Pair("Tie fresh",full,conflict),full with {Vendor="Tie fresh",Seen=now.AddMinutes(-1)}];
        UserData.SaveJson(Path.Combine(app.HistoryDirectory,"ties.json"),visits);
        app.TraderFeedback(new(new(full.Vendor,1,null,[]),[],[]),Point.Empty);
        var index=app.historicalQuotes.GetAwaiter().GetResult();
        if(index.High(gold)!=2560)throw new Exception("Lost cumulative best price on tied reload");
        var rates=index.Rates;
        var actual=rates.Compare(full,now).Select(r=>$"{r.Vendor}={r.Roll}").Order(StringComparer.Ordinal).ToArray();
        bool ok=actual.SequenceEqual(new[]{"Tie agree=100","Tie control=100","Tie fresh=100"});
        Console.WriteLine($"{(ok?"PASS":"FAIL")} equal-time reload: {string.Join(", ",actual)}");
        var bids=rates.CompareItem(full,gold,now).Select(b=>$"{b.Vendor}={b.Copper}").Order(StringComparer.Ordinal).ToArray();
        bool direct=bids.SequenceEqual(new[]{"Tie agree=2560","Tie control=2560","Tie fresh=2560"});
        Console.WriteLine($"{(direct?"PASS":"FAIL")} equal-time bids: {string.Join(", ",bids)}");
        return ok&&direct?0:1;
    }

    static void CheckHistoryRecovery(string folder){
        using var app=new PreviewLauncher();
        app.traderProfile="Main";
        var clock=new SyncClock();
        var now=clock.GetUtcNow();
        var first=new TraderSnapshot(now.AddMinutes(-3),"Live","Recovery",1,now.AddHours(1),[],[]);
        var newer=first with {Rank=2,Seen=now.AddMinutes(-2)};
        var file=Path.Combine(app.HistoryDirectory,"newest.json");
        UserData.SaveJson(Path.Combine(app.HistoryDirectory,"older.json"),new[]{first});
        UserData.SaveJson(file,new[]{newer});
        UserData.Write(Path.Combine(app.HistoryDirectory,"broken.json"),"{");
        var quote=new PilotResult(first.Vendor,1,now.AddHours(1).ToUnixTimeSeconds(),100,2,[]);
        UserData.SaveJson(Path.Combine(folder,"quotes.json"),new {Received=now,Rows=new[]{quote,quote with {Rank=2}}});
        using var wire=new PilotFixture{Offline=true};
        using var pilot=app.pilot=new TraderPilot(folder,new HttpClient(wire,false),clock);
        void Visit(string name,int rank){
            var view=new TraderView(new(name,rank,TimeSpan.FromMinutes(30),[]),[],[]);
            app.TraderFeedback(view,Point.Empty);
            app.TraderFeedback(view,Point.Empty);
            if(app.traderJournal.Saved?.Rank!=rank)throw new Exception("Missing live visit");
            app.ClearTrader();
        }
        using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            var partial=TraderJournal.Load(app.HistoryDirectory,out int skipped,out bool incomplete,null);
            if(!incomplete || skipped<2 || !partial.Any(s=>s.Vendor==first.Vendor && s.Rank==1))throw new Exception("Missing partial history signal");
            var loading=app.LoadPilotRanks();
            Visit("During lock",1);
            if(loading.Wait(350) || pilot.Hint("Gold Key")!=null)
                throw new Exception("Locked newest file revived an old rank");
        }
        var index=app.historicalQuotes.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
        if(index.Rates.Rank(first.Vendor)!=2 || index.Rates.Rank("During lock")!=1 ||
            pilot.Hint("Gold Key")?.Contains("Recovery R2")!=true)throw new Exception("Unlock did not restore both consumers");

        // Freeze the read after enumeration. A visit must survive leaving before publication.
        app.StopHistoryLoad();
        var gate=new TaskCompletionSource<BestQuotes>();
        app.historicalQuotes=gate.Task;
        Visit("Delayed",1);
        Visit("Changed",1);
        Visit("Changed",2);
        gate.SetResult(new BestQuotes());
        Visit("Next",1);
        var rates=gate.Task.Result.Rates;
        if(rates.Rank("Delayed")!=1 || rates.Rank("Changed")!=2 || rates.Rank("Next")!=1)
            throw new Exception("Lost a confirmed visit during history load");

        using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            app.StopHistoryLoad();
            var pending=app.LoadPilotRanks();
            Visit("Main only",1);
            app.SwitchTraderProfile("Second");
            try{pending.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();throw new Exception("Old load survived switch");}
            catch(OperationCanceledException){}
            var second=app.historicalQuotes.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            if(second.Rates.Rank("Main only")!=null || pilot.Hint("Gold Key")!=null || pilot.History!=app.historicalQuotes)
                throw new Exception("Profile leaked pending history");
        }
        if(wire.Reads+wire.Attempts!=0)throw new Exception("Unexpected pilot traffic");
        Console.WriteLine("PASS delayed visits, changing rank, partial read, unlock, corrupt file and profile switch");
    }

    static void CheckHoverTies(string folder){
        var clock=new SyncClock();
        var now=clock.GetUtcNow();
        var key=new TraderQuote("Items",1,"Gold Key",1,2560);
        var visit=new TraderSnapshot(now.AddMinutes(-1),"Live","Louis",1,now.AddHours(1),[key],[]);
        var quote=new PilotResult("Louis",1,now.AddHours(1).ToUnixTimeSeconds(),100,2,[]);
        UserData.SaveJson(Path.Combine(folder,"quotes.json"),new {Received=now,Rows=new[]{quote}});
        using var wire=new PilotFixture{Offline=true};
        using var pilot=new TraderPilot(folder,new HttpClient(wire,false),clock);
        foreach(var other in new[]{visit with {Rank=2},visit with {Inventory=[key with {Copper=2048}]},visit with {}})
        foreach(bool reverse in new[]{true,false}){
            var load=new HistoryLoad();
            var index=load.Replay(reverse?[other,visit]:[visit,other],TraderBaseCopper);
            pilot.History=Task.FromResult(index);
            bool agree=other==visit;
            if((index.Rates.Rank("Louis")==1)!=agree || (pilot.Hint("Gold Key")!=null)!=agree)
                throw new Exception("Hint and comparison disagree on tied evidence");
            index.Add(visit with {Seen=now});
            if(pilot.Hint("Gold Key")==null)throw new Exception("Fresh visit did not resolve tie");
            load.Stop.Dispose();
        }
        Console.WriteLine("PASS hover and panel agree on tied ranks, bids, repeats and newer evidence");
    }

    static void CheckHistoryFonts(){
        for(int i=0;i<3;i++){
            using var book=TraderBook([],0);
            Font[] fonts=[book.Font,book.Controls.OfType<System.Windows.Forms.Label>().Single(l=>l.Text=="Trader history").Font,
                book.Controls.OfType<System.Windows.Forms.ListView>().Single().Font];
            foreach(var font in fonts)_=font.GetHeight(96);
            book.Dispose();
            foreach(var font in fonts){
                try{_=font.GetHeight(96);throw new Exception("History font survived form disposal");}
                catch(ArgumentException){}
            }
        }
        Console.WriteLine("PASS repeated history form disposal releases all three fonts");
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
        CheckRetainedRateOnReload();
        failures+=CheckTiedBidsOnReload();
        CheckTraderProfileUnlock();
        CheckHistoryFonts();
        CheckHoverTies(folder);
        CheckHistoryRecovery(folder);
        return failures==0?0:1;
    }
}
