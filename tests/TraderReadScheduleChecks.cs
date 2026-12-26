// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// RaidChecks --trader-schedule in a fresh output folder. --elapsed adds a paced paint measurement.
partial class Loot {
    sealed partial class TraderPanel {
        public TraderQuote TimelineSelection=>Selection;
    }
    public static class TraderReadScheduleChecks {
        const string recipe="Artificer Recipe - Cloth Armour Plate";
        const string ordinary="Robust Ampoule";
        static readonly Rectangle slot=new(1302,245,106,106);
        // A sparse synthetic sampler grid plus a deterministic ink fixture. No Windows OCR.
        static void Seed(Bitmap frame){
            var product=products.Single(p=>p.name==recipe);
            var f=product.variants[0];
            float low=f.Min(),range=f.Max()-low;
            foreach(int i in Batch.Active){
                int x=slot.X+i%20*106/20+2,y=slot.Y+i/20*106/20+2;
                int v=(int)Math.Round((f[i]-low)*250/range);
                foreach(int u in new[]{x,x+2})foreach(int w in new[]{y,y+2})frame.SetPixel(u,w,Color.FromArgb(v,v,v));
            }
            var title=TitleRegion(slot);
            using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.White,title.Left+5,title.Top+8,45,9);
            var family=SharedFromScores(Batch.Evaluate(IconFeatures(frame,slot.Left,slot.Top,false)));
            if(family==null||ResolveTitle(family,recipe)!=product||TraderInk(frame,slot)==null)
                throw new Exception("Invalid synthetic shared icon");
        }
        public static int Run(string[] args){
            FixtureInput.GuardBenchmark();
            if(positionFile!=Path.Combine(AppContext.BaseDirectory,"schedule","position.txt")||Directory.Exists(Path.Combine(AppContext.BaseDirectory,"timeline")))
                throw new Exception("Use fresh isolated output");
            Init();
            using var app=new Loot();
            using var frame=new Bitmap(2560,1440);
            using var output=new Bitmap(1152,850);
            using var g=Graphics.FromImage(output);
            Seed(frame);
            app.traderFrame=frame;
            var family=sharedArt[products.Single(p=>p.name==recipe)];
            int failures=0;
            foreach(bool wall in args.Contains("--elapsed")?new[]{false,true}:new[]{false})
            foreach(var (test,want,boost) in new[]{("grid",4,1),("released",4,1),("steady",2,0),("occlusion",2,0),
                ("switch",5,0),("early",6,0),("invalid",0,0),("shift",0,0),("other-shop",0,0),("hold",4,0),
                ("flicker",7,1),("changed",0,1)}){
                if(wall&&test is not ("grid" or "released" or "steady" or "flicker"))continue;
                using var p=new TraderPanel();
                var folder=Path.Combine(AppContext.BaseDirectory,"timeline",(wall?"elapsed-":"model-")+test);
                app.traderJournal=new TraderJournal(folder);
                app.historicalQuotes=Task.FromResult(new BestQuotes());
                app.traderPanel=p;
                app.nextTraderInventory=0;
                app.inventoryTitle=null;
                bool tooltip=test is "released" or "invalid" or "shift" or "early" or "other-shop" or "hold" or "changed";
                var job=new TaskCompletionSource<string>();
                int reads=0,fast=0,first=0;
                bool priceOk=true,confirmed=false;
                long tick=Environment.TickCount64;
                double shown=0;
                var clock=Stopwatch.StartNew();
                for(int n=1;n<=(test is "steady" or "occlusion"?30:9);n++){
                    int wait=(n-1)*145-(int)clock.ElapsedMilliseconds;
                    if(wall&&wait>0)Thread.Sleep(wait);
                    bool change=test=="switch"&&n>=3||test=="other-shop"&&n>=4;
                    var vendor=change?"Louis":"Eloise";
                    int? scroll=(test is "grid" or "switch" or "flicker")&&n<=2||test=="occlusion"&&n%4==3?null:
                        test=="shift"&&n>=4?0:478;
                    bool hover=test=="early"?(n==1||n>=5):tooltip&&(n==3||test=="hold"&&n>=4);
                    var point=hover?new Point(1355,295):Point.Empty;
                    if(tooltip&&n==(test=="early"?2:4))job.SetResult(test=="invalid"?"unrelated":recipe);
                    var view=new TraderView(new TraderShop(vendor,3,TimeSpan.FromMinutes(8),[]),
                        [new(0,"Bread",1,100,false)],ScrollY:scroll);
                    bool read=app.TraderInventoryDue(point,wall?Environment.TickCount64:tick);
                    if(!read&&app.RefreshTraderInventory(view,0)){
                        fast++;read=true;
                        // Items vanished between the probe and the first full read.
                        if(test=="flicker"&&n==3){scroll=null;view=view with {ScrollY=null};}
                    }
                    if(read){
                        reads++;
                        if(hover&&app.inventoryTitle==null)app.inventoryTitle=new(vendor,1,TraderInk(frame,slot),job.Task);
                        var title=app.inventoryTitle;
                        string name=!tooltip?ordinary:!hover?null:ReadTraderTitle(frame,slot,vendor,1,family,ref title)?.name;
                        app.inventoryTitle=title;
                        int price=test=="changed"&&n>=4?604:603;
                        view=view with {Bids=scroll==null?[]:[new("Items",1,name,1,price)]};
                    }
                    var journal=app.traderJournal;
                    if(journal.Display is {} old&&old.Vendor!=vendor){journal.Leave();app.nextTraderInventory=0;confirmed=false;}
                    view=view with {Feedback=app.TraderFeedback(view,point,wall?null:tick)};
                    // A held hover may propose a new name while the previously confirmed price remains on screen.
                    if(journal.Saved?.Inventory.SingleOrDefault()?.Copper==603)confirmed=true;
                    if(!wall&&test=="steady"&&n<=2&&app.nextTraderInventory-tick!=(n==1?120:550))
                        throw new Exception("Changed confirmation or idle interval");
                    tick+=145;
                    bool paint=p.Prepare(view,0,1,journal.Display,app.historicalQuotes.Result,frame,null,DateTimeOffset.Now);
                    if(wall&&paint){g.Clear(Color.Transparent);p.PaintVizier(g);}
                    var q=p.TimelineSelection;
                    if(test=="changed"&&(q?.Name!=null||n==5&&q?.Copper!=604))priceOk=false;
                    if(q?.Name==(tooltip?recipe:ordinary)&&q.Copper==603&&first==0){
                        first=n;shown=clock.Elapsed.TotalMilliseconds;
                        if(!paint||!confirmed||journal.Display?.Inventory.SingleOrDefault()?.Copper!=603)
                            throw new Exception("No confirmed first paint");
                        if(test=="released"&&!journal.Display.Inventory.Single().TooltipOnly)throw new Exception("Untracked title");
                    }
                    if(test=="grid"&&n==3&&(journal.Saved?.InventorySeen==true||q?.Copper!=null))throw new Exception("Single-read confirmation");
                    if(test=="released"&&journal.Saved?.Inventory.FirstOrDefault()?.Name!=null)throw new Exception("Tooltip persisted");
                    if(wall&&n<=7)Console.WriteLine($"  {test} #{n} full={read} fast={fast} paint={paint} name={q?.Name??"-"} price={q?.Copper}");
                }
                bool pass=wall||priceOk&&first==want&&fast==boost&&reads==(test switch {
                    "grid" or "released" or "flicker" or "switch" or "other-shop"=>5,
                    "steady" or "occlusion"=>9,"hold" or "changed"=>6,_=>4});
                if(!pass)failures++;
                Console.WriteLine($"{(wall?"elapsed":pass?"PASS":"FAIL")} {test} first={first} reads={reads} fast={fast} priceOk={priceOk} ms={(wall?shown.ToString("F1"):"-")}");
                if(p.Visible||app.Visible||app.hud.Visible)throw new Exception("Unexpected live window");
            }
            app.traderPanel=null;app.traderFrame=null;
            return failures;
        }
    }
}
