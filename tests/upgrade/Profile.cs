// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Compiled beside each revision by ProfileUpgrade.ps1. No UI, capture or HTTP transport.
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
    public static class ProfileProbe {
        static readonly string Root=Path.Combine(AppContext.BaseDirectory,"HungerLootTracker");
        static readonly string Community=Path.Combine(Root,"TraderCommunity");
        static readonly string Log=Path.Combine(Root,"Reports","history.txt");
        const string Run="Run-20261219-171647-509-7374";
        static readonly DateTimeOffset Now=DateTimeOffset.UnixEpoch.AddDays(20000);
        static void Check(bool ok,string what){
            if(!ok)throw new Exception(what);
        }
        sealed class Offline:HttpMessageHandler {
            public int Calls;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel){
                Calls++;
                throw new InvalidOperationException("Unexpected HTTP attempt");
            }
        }
        static TraderSnapshot Visit(int rank,int price)=>new(Now,"Live","Louis",rank,Now.AddHours(1),
            [new("Items",1,"Silver Pocket",1,100)],[new("Stock",1,"Gold Key",5,price)]);
        static void Seed(){
            Check(!Directory.Exists(Root),"Expected a fresh profile");
            SetupStore.Save(SetupPath,new SetupOptions{Seen="setup-v3",Hidden=["Cook"],Market=false,MatchAlerts=false,
                RecipeKey=false,AutoEnd=false,InventoryPricesIntroduced=true,InventoryPrices=false,InventoryPriceSize=2,
                InventoryPriceStyle=4,IndividualPrices=true,BidHints=false});
            UserData.Write(positionFile,"48\r\n60\r\n");
            UserData.Write(StylePath,new HudStyle{mode=3,opacity=83}.Encode());
            UserData.Write(WishlistPath,"{\"Sharp Screws\":{\"Crafts\":2}}");
            UserData.Write(NoAutoCheck,"off");
            using(var pilot=new TraderPilot(Community,new HttpClient(new Offline())))pilot.Configure(0);
            UserData.Write(TraderProfileFile,"Second");
            UserData.SaveJson(Path.Combine(Root,"TraderHistory","main.json"),new[]{Visit(1,1100)});
            UserData.SaveJson(Path.Combine(Root,"TraderHistory-2","second.json"),new[]{Visit(4,4400)});
            UserData.Write(Path.Combine(Root,"TraderHistory-2","broken.json"),"[{\"Seen\":");
            UserData.Write(Log,Run+"|Died|3044|29|317|True\r\nRun-abc|Extracted|9000|0|241|False\r\nRun-bad|Died|");
            UserData.Write(TimeFile(Path.GetDirectoryName(Log),Run),"5");
        }
        static void Reopen(){
            var options=SetupStore.Load(SetupPath);
            Check(options.InventoryPriceSize==1 && !options.Market && options.MatchAlerts==false &&
                File.Exists(NoAutoCheck) && File.ReadAllText(Path.Combine(Community,"participation.txt"))=="0" &&
                ReadTraderProfile()=="Second" && ReadHistory(Log).Count==3,"Rollback settings or reports");
            foreach(bool second in new[]{false,true}){
                var rows=TraderJournal.Load(Path.Combine(Root,second?"TraderHistory-2":"TraderHistory"),out int bad);
                Check(bad==0 && rows.Length==(second?3:2) && rows.All(r=>r.Rank==(second?4:1)) &&
                    rows[0].Stock.Single().Copper==(second?4600:1200),"New visits crossed accounts");
            }
            Console.WriteLine("PASS reopened settings, opt-outs, appends and 2 Main / 3 Second visits");
        }
        static void Overflow(bool seed){
            foreach(bool weapons in new[]{false,true}){
                int used=weapons?56:290,capacity=weapons?30:264;
                var expected=new Storage{Used=used,Capacity=capacity,Seen=Now.UtcDateTime,
                    Slots=Enumerable.Range(1,used).ToDictionary(i=>i,i=>weapons?
                        new Stock("Sabre",1,3800):new Stock("Flour",1+i%3,20))};
                expected.History.Add(new(expected.Seen,expected.Vendor,null,used,capacity));
                string path=weapons?Storage.WeaponFile:Storage.FileName;
                Check(Path.GetDirectoryName(path)==Root,"Unisolated storage");
                if(seed)UserData.SaveJson(path,expected);
                var actual=weapons?Storage.LoadWeapons():Storage.Load();
                Check(actual.Complete && actual.Used==used && actual.Capacity==capacity &&
                    actual.Seen==expected.Seen && actual.Cached.Count==0 && actual.Vendor==expected.Vendor &&
                    expected.Slots.All(p=>actual.Slots.TryGetValue(p.Key,out var item) && item==p.Value) &&
                    actual.History.SequenceEqual(expected.History),
                    $"{Path.GetFileName(path)} expected {used}/{capacity}, read {actual.Used}/{actual.Capacity}");
                Console.WriteLine($"PASS {Path.GetFileName(path)} {used}/{capacity}, all slots and history");
            }
        }
        static void InterruptedUpgrade(){
            // Exercise the real swap on inert files only. No process is launched.
            string current=Path.Combine(AppContext.BaseDirectory,"launcher.test"),next=current+".next";
            File.WriteAllText(current,"192");
            File.WriteAllText(next,"193");
            var failure=new TimeoutException("Simulated startup failure");
            try{
                LauncherSwap.ReplaceAndStart(current,next,path=>{
                    Check(File.ReadAllText(path)=="193","Missing replacement");
                    throw failure;
                });
                throw new Exception("Startup failure swallowed");
            }catch(TimeoutException e)when(e==failure){}
            Check(File.ReadAllText(current)=="192","Launcher not restored");
            // RC192 rejects over-capacity saves. A passive reopen must leave them recoverable.
            foreach(var stock in new[]{Storage.Load(),Storage.LoadWeapons()})
                Check(stock.Used==0 && stock.Capacity==0 && stock.Slots.Count==0 &&
                    stock.History.Count==0,"Unexpected RC192 overflow view");
            Console.WriteLine("PASS failed start restored launcher, RC192 shows both stores empty");
        }
        static void Verify(){
            var originals=Directory.GetFiles(Root,"*",SearchOption.AllDirectories).ToDictionary(p=>p,File.ReadAllBytes);
            Init();
            LoadSetup();
            LoadWishlist(WishlistPath);
            var style=HudStyle.Parse(File.ReadAllText(StylePath));
            Check(setup.Seen==Tour && !setup.Market && setup.MatchAlerts==false && setup.AutoEnd==false &&
                !setup.BookEnabled && setup.Hidden.SequenceEqual(new[]{"Cook"}) && setup.InventoryPricesIntroduced &&
                !setup.InventoryPrices && setup.InventoryPriceSize==2 && setup.InventoryPriceStyle==4 &&
                setup.IndividualPrices && !setup.BidHints && style.mode==3 && style.opacity==83 &&
                !wishReadError && wishes["Sharp Screws"].Crafts==2 && File.Exists(NoAutoCheck),"Settings reset");
            var runs=ReadHistory(Log);
            Check(runs.Count==2 && runs[0].id==Run && runs[0].minutes==5 && runs[0].partial &&
                runs[0].value==3044 && runs[0].pouch==29 && runs[1].value==9000,"Old raids lost");
            // Only exercise account state. Do not construct the overlay or start the application.
            var app=(Loot)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Loot));
            GC.SuppressFinalize(app);
            var offline=new Offline();
            using var pilot=app.pilot=new TraderPilot(Community,new HttpClient(offline));
            Check(pilot.Configured && pilot.Mode==0,"Community opt-out lost");
            void Account(string name,int rank,int expected,int damaged){
                Check(app.ActiveTraderProfile==name && ReadTraderProfile()==name,"Wrong profile");
                var rows=TraderJournal.Load(app.HistoryDirectory,out int skipped);
                Check(skipped==damaged && rows.Length==1 && rows[0].Rank==rank &&
                    rows[0].Stock.Single().Copper==expected,"History crossed profiles or lost valid rows");
                pilot.Refresh().GetAwaiter().GetResult();
                pilot.Offer(rows[0] with {Seen=DateTimeOffset.UtcNow,Restock=DateTimeOffset.UtcNow.AddHours(1)}).GetAwaiter().GetResult();
                Check(pilot.Mode==0 && offline.Calls==0,"Opt-out ignored");
                app.traderJournal=new TraderJournal(app.HistoryDirectory);
                app.historicalQuotes=Task.FromResult(new BestQuotes());
                app.historicalQuotes.Result.Add(rows[0]);
            }
            Account("Second",4,4400,1);
            using(var held=File.Open(TraderProfileFile,FileMode.Open,FileAccess.Read,FileShare.Read)){
                try{app.SwitchTraderProfile("Main");throw new Exception("Switched through lock");}
                catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
                Check(app.ActiveTraderProfile=="Second" && app.traderProfileVersion==0 &&
                    app.historicalQuotes.Result.Rates.Rank("Louis")==4,"Failed switch lost active account");
            }
            foreach(string name in new[]{"Main","Second"}){
                app.SwitchTraderProfile(name);
                Check(app.traderJournal==null && app.historicalQuotes==null,"Stale account state");
                if(name=="Main")Account(name,1,1100,0);else Account(name,4,4400,1);
            }
            foreach(var pair in originals)
                Check(File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value),"Changed "+Path.GetRelativePath(Root,pair.Key));
            Check(Directory.GetFiles(Root,"*",SearchOption.AllDirectories).Length==originals.Count,"Unexpected profile files");
            Console.WriteLine($"PASS {originals.Count} original files unchanged, two profiles, locked switch, corrupt visit skipped, two raids, 0 HTTP");
            AppendRun(Log,new Expedition{id="Run-def",result="Extracted",value=42,seconds=32});
            Check(File.ReadAllBytes(Log).AsSpan().StartsWith(originals[Log]) && ReadHistory(Log).Count==3,"Interrupted raid append");
            UserData.SaveJson(Path.Combine(app.HistoryDirectory,"broken.json"),new[]{Visit(4,4500) with {Seen=Now.AddMinutes(2)}});
            var fixedRows=TraderJournal.Load(app.HistoryDirectory,out int bad);
            Check(bad==0 && fixedRows.Length==2 && fixedRows[0].Stock[0].Copper==4500,"Repaired history not reloaded");
            Console.WriteLine("PASS raid append after truncated line and reload after explicit JSON repair");
            foreach(bool second in new[]{false,true}){
                app.SwitchTraderProfile(second?"Second":"Main");
                var journal=app.traderJournal=new TraderJournal(app.HistoryDirectory);
                var next=Visit(second?4:1,second?4600:1200) with {Seen=Now.AddMinutes(3)};
                journal.Observe(next);journal.Observe(next);
                Check(journal.Saved!=null,"New visit not recorded");
            }
            setup.InventoryPriceSize=1;
            SetupStore.Save(SetupPath,setup);
            Reopen();

            // Report batch recovery separately. Never require valid neighbours to be discarded.
            var import=Path.Combine(AppContext.BaseDirectory,"import");
            var file=Path.Combine(import,"mixed.json");
            var valid=Visit(1,1100);
            UserData.SaveJson(file,new[]{valid,valid with {Stock=null}});
            var bytes=File.ReadAllBytes(file);
            var recovered=TraderJournal.Load(import,out int skipped);
            Check(skipped==1 && recovered.Length<=1 && recovered.All(r=>r.Stock?.Single().Copper==1100) &&
                File.ReadAllBytes(file).SequenceEqual(bytes),"Invalid batch admitted or rewritten");
            Console.WriteLine($"OBS mixed batch: {recovered.Length}/1 valid visits read, {skipped} skipped, source intact");
        }
        public static int Main(string[] args){
            try{
                Check(Path.GetDirectoryName(positionFile)==Root,"Unisolated profile");
                if(args is ["seed"])Seed();
                else if(args is ["check"])Verify();
                else if(args is ["reopen"])Reopen();
                else if(args is ["seed-overflow"])Overflow(true);
                else if(args is ["interrupt"])InterruptedUpgrade();
                else if(args is ["return"]){Reopen();Overflow(false);}
                else throw new ArgumentException();
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
