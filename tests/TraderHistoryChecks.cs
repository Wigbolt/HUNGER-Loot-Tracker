// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;

partial class Loot {
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool GetWindowDisplayAffinity(IntPtr handle,out uint affinity);
    static void CheckSmallBagOffers(){
        void Check(bool ok,string label){
            if(!ok)throw new Exception("Small bag comparison "+label);
        }
        var now=DateTimeOffset.UtcNow;
        TraderSnapshot Visit(string vendor,int rank,int price,int pocket)=>
            new(now.AddSeconds(-10),"Live",vendor,rank,now.AddMinutes(10),
                [new("Items",1,"Robust Ampoule",1,price),new("Equipment",4,"Silver Pocket",null,pocket)],[]);
        var here=Visit("Eloise",3,603,60016);
        var jean=Visit("Jean Fondeur",3,672,66836);
        var other=Visit("Henriette",1,623,62000);
        var item=here.Inventory[0];
        var board=new BestQuotes();
        foreach(var s in new[]{other,Visit("Filthy François",1,517,51460),jean,here})board.Add(s);
        Check(TraderRoll(here)==null && PilotReport(here,now)==null && board.Rates.Compare(here,now).Length==0,
            "a local offer must not create a trader rate or upload");
        var view=new TraderView(new TraderShop("Eloise",3,TimeSpan.FromMinutes(10),[]),[],[]);
        using var panel=new TraderPanel();
        panel.Prepare(view,0,.9f,here,board,null,null,now);
        Check(panel.SelectedName==item.Name && panel.DirectOffers.Select(x=>x.Copper).SequenceEqual([672,623,603,517]) &&
            panel.DirectOffers[0].Vendor==jean.Vendor && panel.RateSource=="Your visit · just now","four live offers");
        Check(panel.Arrows && panel.DirectOffers.Select(x=>x.Band).SequenceEqual([0,-1,-1,-3]),"per-item offer range");
        Check(!panel.Prepare(view,0,.9f,here,board,null,null,now.AddSeconds(1)),"unchanged visit");
        panel.HandleClick(555,40);
        using var image=new Bitmap(1152,545);
        using(var g=Graphics.FromImage(image))panel.PaintVizier(g);
        Check(image.GetPixel(37,168).R>200,"neutral diamond");
        panel.HandleClick(590,20);
        panel.HandleClick(530,106);
        using(var g=Graphics.FromImage(image))panel.PaintVizier(g);
        Check(!panel.Arrows && image.GetPixel(37,168).R<100,"hide symbols");
        panel.HandleClick(180,12);
        Check(panel.DirectOffers.Length==0,"buy tab");
        panel.HandleClick(64,12);
        Check(panel.DirectOffers.Length==4,"return to sell");
        panel.HandleClick(60,panel.FooterY);
        panel.HandleClick(120,123);
        Check(panel.SelectedName=="Silver Pocket" && panel.DirectOffers[0].Copper==66836,"new selection");
        panel.Prepare(view,0,.9f,here,board,null,null,now.AddMinutes(10));
        Check(panel.DirectOffers.Length==0 && panel.RateSource==null,"restock");
        var one=here with {Inventory=[item]};
        var rival=jean.Inventory[0];
        var pair=new TraderRates();
        pair.Add(jean with {Inventory=[rival]});
        Check(pair.CompareItem(one,item,now).Length==2,"one eligible item");
        foreach(var invalid in new[]{jean with {Source="Recording"},jean with {InventorySeen=false},
            jean with {Seen=now.AddSeconds(1)},jean with {Restock=now.AddSeconds(5)},
            jean with {Inventory=[jean.Inventory[1]]},jean with {Inventory=[rival with {Copper=1}]},
            jean with {Inventory=[rival,rival with {Slot=2,Copper=600}]}}){
            var isolated=new TraderRates();
            isolated.Add(invalid);
            Check(isolated.CompareItem(one,item,now) is [{Vendor:"Eloise"}],"invalid or conflicting offer");
        }
        Check(pair.CompareItem(one with {Source="Screen"},item,now).Length==0 &&
            pair.CompareItem(one,item with {Name="Bronze Key"},now).Length==0,"unverified shop or item");
        // A scrolled bag may retain an equipment quote above the viewport.
        // Each price can be real at this rank while the pair is impossible.
        var temp=Directory.CreateTempSubdirectory("buddy-small-bag-").FullName;
        try{
            var journal=new TraderJournal(temp);
            var tonic=new TraderQuote("Items",1,"Empusa's Tonic",1,4340);
            var pocket=new TraderQuote("Equipment",4,"Silver Pocket",null,70680);
            var first=other with {Inventory=[tonic,pocket]};
            var rivalBid=tonic with {Copper=4492};
            var second=first with {Vendor="Louis",Inventory=[rivalBid]};
            var bids=new TraderRates();
            void Scan(TraderSnapshot visit,int scroll=0){
                journal.Observe(visit,new Point(1340,770-scroll),scroll);
                if(journal.Saved is {} saved)bids.Add(saved);
            }
            Scan(first);
            Check(journal.Saved==null,"premature first shop");
            Scan(first);
            bids.Add(second);
            Check(bids.CompareItem(first,tonic,now) is [{Vendor:"Louis"},{Copper:4340}] &&
                bids.Compare(first,now).Length==0,"first shop with two matching bids");
            var changed=first with {Seen=now.AddSeconds(-5),Inventory=[tonic with {Copper=4568}]};
            Scan(changed,478);
            Check(journal.Saved==null && journal.Display.Inventory[0]==tonic,"single scrolled read");
            Scan(changed,478);
            var mixedBag=journal.Saved;
            Check(mixedBag.Inventory.SequenceEqual([changed.Inventory[0],pocket]) &&
                bids.CompareItem(mixedBag,changed.Inventory[0],now).Length==0 &&
                bids.CompareItem(second,rivalBid,now) is [{Vendor:"Louis"}],"incompatible scrolled prices");
            var loaded=new TraderRates();
            foreach(var s in TraderJournal.Load(temp,out _))loaded.Add(s);
            Check(loaded.CompareItem(second,rivalBid,now) is [{Vendor:"Louis"}],"conflict after reload");
            Scan(first with {Seen=now});Scan(first with {Seen=now});
            Check(bids.CompareItem(second,rivalBid,now).Length==2,"clear prices after scrolling back");
        }finally{Directory.Delete(temp,true);}
        var cheap=new TraderQuote("Items",1,"Burlap",1,4);
        var single=other with {Inventory=[cheap]};
        Check(pair.CompareItem(single,cheap,now) is [{Band:null,Copper:4}],"ambiguous rounded price gets no arrow");
        // One confirmed bid can disprove a community roll without proving a new one.
        var gold=new TraderQuote("Items",3,"Gold Key",1,2560);
        var louis=new TraderSnapshot(now,"Live","Louis",1,now.AddHours(1),
            [new("Items",1,"Bronze Key",1,460),new("Items",2,"Silver Key",1,1260),gold],[]);
        var small=louis with {Vendor="Eloise",Seen=now.AddSeconds(-10),Restock=now.AddMinutes(10),
            Inventory=[gold with {Copper=2048}]};
        var estimate=new PilotResult("Eloise",1,small.Restock.Value.ToUnixTimeSeconds(),120,2,[]);
        var mixed=new TraderRates();
        mixed.Add(small);
        mixed.Add(louis);
        Check(mixed.Compare(louis,now,[estimate]) is [{Vendor:"Louis"}] &&
            mixed.CompareItem(louis,gold,now) is [{Copper:2560},{Copper:2048}] &&
            PilotReport(small,now)==null,"contradictory estimate after switching shops");
        Check(mixed.Compare(louis,now,[estimate with {Roll=80}]) is [_,{Community:true}] &&
            mixed.Compare(louis,now.AddMinutes(11),[estimate with {Until=now.AddMinutes(20).ToUnixTimeSeconds()}])
                is [{Vendor:"Eloise",Community:true},_],"agreeing estimate or new restock");
        mixed.Add(small with {Seen=now,Inventory=[gold with {TooltipOnly=true}]});
        Check(mixed.Compare(louis,now,[estimate]) is [{Community:true},_],"unconfirmed tooltip blocked estimate");
        var file=Path.Combine(Path.GetTempPath(),Path.GetRandomFileName());
        try{
            using var setting=new TraderPanel(file);
            setting.Prepare(view,0,.9f,here,board,null,null,now);
            setting.HandleClick(590,20);
            setting.HandleClick(530,106);
            using var reopened=new TraderPanel(file);
            Check(!reopened.Arrows,"remember arrow choice");
        }finally{File.Delete(file);}
        Console.WriteLine("PASS one-item and four-shop comparison, arrows, selection, restock, conflict and sharing isolation");
    }

    public static int CheckTraderHistory(string data,string csv,string output){
        Init();LoadDigits();
        Directory.CreateDirectory(output);
        string temporary=Directory.CreateTempSubdirectory("buddy-quote-").FullName;
        var ledger=new TraderJournal(temporary);
        var now=DateTimeOffset.Now;
        var a=new TraderSnapshot(now,"Live","Louis",4,now.AddMinutes(2),
            [new("Items",1,"Silver Key",5,222)],[new("Stock",1,null,10,321)]);
        var b=a with {Vendor="Piro"};
        int Count()=>TraderJournal.Load(temporary,out _).Length;
        void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
        ledger.Observe(a);ledger.Observe(b);
        Require(Count()==0,"Mixed visits");
        for(int i=0;i<20;i++)ledger.Observe(b with {Seen=now.AddSeconds(i)});
        Require(Count()==1,"Duplicate frames");
        for(int i=1;i<=8;i++){
            ledger.Leave();
            var retry=b with {Seen=now.AddSeconds(i*1.25)};
            ledger.Observe(retry);
            Require(ledger.Display==null&&ledger.Saved==null,"Retry reused a stale frame");
            ledger.Observe(retry);
            Require(ledger.Saved==retry&&Count()==1,"Duplicate visit after capture interruption");
        }
        var completeVisit=ledger.Saved;
        var partialBag=b with {Inventory=Enumerable.Range(1,8)
            .Select(i=>b.Inventory[0] with {Slot=i,Copper=i<=3?222:null}).ToArray()};
        ledger.Observe(partialBag);
        ledger.Observe(partialBag with {Seen=now.AddMilliseconds(150)});
        Require(Count()==1 && completeVisit!=null && ledger.Saved==completeVisit,"Stalled opening replaced a complete visit");
        var c=b with {Inventory=[new("Items",1,"Silver Key",4,222)]};
        ledger.Observe(c);ledger.Observe(c);
        Require(Count()==2,"Changed inventory");
        var d=c with {Restock=now.AddMinutes(15)};
        ledger.Observe(d);ledger.Observe(d);
        Require(Count()==3,"Restock");
        ledger.Leave();ledger.Observe(d);
        Require(Count()==3,"Single frame after closing");
        File.WriteAllText(Path.Combine(temporary,"broken.json"),"{");
        Require(TraderJournal.Load(temporary,out int errors).Length==3 && errors==1,"Damaged file isolation");
        var full=a with {Vendor="Henriette",Stock=[new("Stock",1,null,null,90),new("Stock",3,"Lavender",15,15),
            new("Stock",5,"Foraging Basket",5,500),new("Stock",7,"Gathering Garlic",null,100)]};
        ledger.Observe(full);ledger.Observe(full);
        var partial=full with {Stock=[full.Stock[0] with {Name="Lavender For Elodie"}]};
        ledger.Observe(partial);ledger.Observe(partial with {Seen=now.AddMilliseconds(700)});
        Require(Count()==4 && ledger.Saved.Stock.Length==4,"Briefly obscured stock was saved");
        var back=full with {Seen=now.AddMilliseconds(780),Stock=[partial.Stock[0],full.Stock[1],full.Stock[2],full.Stock[3] with {Name=null}]};
        ledger.Observe(back);ledger.Observe(back);
        Require(Count()==5 && ledger.Saved.Stock[3].Name=="Gathering Garlic" &&
            ledger.Saved.Stock[0].Name=="Lavender For Elodie","Lost resolved stock names");
        ledger.Observe(partial with {Seen=now.AddSeconds(1)});
        ledger.Observe(partial with {Seen=now.AddSeconds(3)});
        ledger.Observe(partial with {Seen=now.AddSeconds(3.2)});
        Require(Count()==6 && ledger.Saved.Stock.Length==1,"Persistent stock reduction ignored");
        var henriette=full with {Stock=[full.Stock[1],new("Stock",5,null,null,80),new("Stock",7,"Cloves For Oil",null,250)]};
        ledger.Leave();
        ledger.Observe(henriette);ledger.Observe(henriette);
        var reading=henriette with {Stock=[henriette.Stock[0],henriette.Stock[1] with {Name="Lavender For Elodie"}]};
        foreach(int elapsed in new[]{0,1,3,4})
            ledger.Observe(reading with {Seen=now.AddSeconds(elapsed)},new Point(356,397));
        Require(ledger.Saved?.Stock.Length==3&&ledger.Saved.Stock[1].Name=="Lavender For Elodie"&&
            ledger.Saved.Stock[2].Name=="Cloves For Oil","Tooltip lost a missive");
        var known=new BestQuotes();
        known.Add(ledger.Saved);
        var blank=henriette.Stock[1];
        Require(known.DisplayOffer(henriette,blank).Name=="Lavender For Elodie"&&
            known.DisplayOffer(henriette with {Rank=1},blank).Name==null&&
            known.DisplayOffer(henriette with {Restock=now.AddMinutes(22)},blank).Name==null&&
            known.DisplayOffer(henriette,blank with {Copper=82}).Name==null&&blank.Name==null,"Missive cache scope");
        Require(known.DisplayOffer(henriette with {Source="Recording"},blank).Name==null&&
            known.DisplayOffer(henriette with {Restock=now},blank).Name==null&&
            known.DisplayOffer(henriette,blank with {Badge=1}).Name==null,"Cross-source, reset or badge leak");
        known.Add(henriette with {Stock=[blank with {Name="And Rosemary Too"}]});
        Require(known.DisplayOffer(henriette,blank).Name==null,"Conflicting titles should require hover");
        var low=new TraderRate("A",1,106,now);
        var high=new TraderRate("B",2,101,now);
        Require(high.DifferenceLabel(low,false)=="<0.1%"&&high.DifferenceLabel(low,true)=="<0.1% more"&&
            low.DifferenceLabel(high,true)=="<0.1% less"&&low.DifferenceLabel(low,true)=="0%","Small rate difference");
        Directory.Delete(temporary,true);
        Console.WriteLine("PASS history persistence, two-frame checks, restock, inventory changes and damaged file isolation");

        using var app=new Loot();
        using(var opening=new TraderPanel{Bounds=new Rectangle(-16000,-16000,600,400)}){
            app.traderPanel=opening;
            opening.Show();
            Require(GetWindowDisplayAffinity(opening.Handle,out var flags)&&flags==0,"Vizier blocked desktop recording");
            opening.Hide();
            app.traderPanel=null;
        }
        using(var captureLayer=new InventoryLayer()){
            Require(GetWindowDisplayAffinity(captureLayer.Handle,out var flags)&&flags==0,"Raid prices blocked recording");
        }
        Console.WriteLine("PASS Vizier and price windows allow desktop recording");
        if(Environment.GetEnvironmentVariable("BUDDY_LABEL_FRAMES") is string framesDir){
            using var captureLayer=new InventoryLayer();
            int originalStyle=setup.InventoryPriceStyle,checks=0;
            foreach(string name in new[]{"f3.png","f8.png","f64.png","f68.png"}){
                using var raw=new Bitmap(Path.Combine(framesDir,name));
                using var original=new Bitmap(raw);
                CachePixels(original);
                ReadPanel(original,10,out var bag);
                var expected=bag.slots.Where(q=>q.slot<=bag.capacity && q.item!=null && q.count>0).ToArray();
                Require(bag.valid && expected.Length>=2,"Invalid label fixture "+name);
                for(int style=0;style<InventoryLayer.Styles.Length;style++)for(int size=0;size<3;size++){
                    setup.InventoryPriceStyle=style;
                    captureLayer.Present(original,bag,Point.Empty,1,size,Point.Empty,false,Rectangle.Empty,true);
                    Require(captureLayer.PriceSlots!=0,"Missing captureLayer");
                    using var painted=new Bitmap(original);
                    var left=expected[0].bounds;
                    var right=expected.First(q=>q.item!=expected[0].item).bounds;
                    for(int step=0;step<2;step++){
                        using(var g=Graphics.FromImage(painted)){
                            if(step==1){
                                g.DrawImage(original,left,right,GraphicsUnit.Pixel);
                                g.DrawImage(original,right,left,GraphicsUnit.Pixel);
                            }
                            g.TranslateTransform(captureLayer.Left,captureLayer.Top);
                            captureLayer.PaintLabels(g);
                        }
                        CachePixels(painted);
                        ReadPanel(painted,10,out var after,captureLayer.PriceSlots);
                        foreach(var entry in expected){
                            var box=step==0?entry.bounds:entry.bounds==left?right:entry.bounds==right?left:entry.bounds;
                            Require(after.slots.Any(e=>e.bounds==box && e.item==entry.item && e.count==entry.count),
                                $"Recorded label {name} style {style} size {size} swap {step} {entry.item.name}");
                            checks++;
                        }
                    }
                }
            }
            cachedFrame=null;
            setup.InventoryPriceStyle=originalStyle;
            Console.WriteLine($"PASS {checks} item and stack checks with recorded labels including swaps");
        }
        if(Environment.GetEnvironmentVariable("RAID_NATIVE_720") is string raidPath){
            var size=new Size(2560,720);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            app.preparedDisplay=size;
            using var wide=new WideFrame(size,CaptureMode.Raid);
            app.wideFrame=wide;
            using var frame=new Bitmap(2560,1440){Tag=size};
            for(int i=0;i<103;i++){
                using var raw=new Bitmap(Path.Combine(raidPath,$"a-{i:000}.bmp"));
                using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(raw,0,0);
                wide.Select(CaptureMode.Raid,new[]{new Rectangle(Point.Empty,size)});
                bool loot=i is >=7 and <=9 or 30 or >=43 and <=50 or >=97;
                var type=PanelRecognition.Detect(wide,CaptureMode.Raid,viewLeft,false);
                Require(app.ProbePouch()==loot && (type==PanelKind.LootGrid)==loot,"Coin anchor "+i);
                if(i is <55 or >65)Require(type is not (PanelKind.Bag or PanelKind.SplitBag),"Scenery mistaken for bag "+i);
                if(i is not (7 or 8 or 9 or 49 or 50))continue;
                using(var g=Graphics.FromImage(frame))Resample(g,raw,new RectangleF(-1280,0,5120,1440));
                CachePixels(frame);
                var raidTags=Inspect(frame);
                cachedFrame=null;
                Require(raidTags.Any(p=>p.product.name==(i<10?"Brown Betty":"Robust Ampoule")),"Raid loot "+i);
            }
            app.wideFrame=null;
            Console.WriteLine("PASS 720p raid, 18 loot frames, 85 negatives and close icon matches");
        }
        TraderView Capture(string path,Point? pointer=null,bool optional=false,Size? resize=null){
            using var raw=new Bitmap(path);
            var size=resize??raw.Size;
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var wide=new WideFrame(size,CaptureMode.Hub);
            wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,size)});
            using(var g=Graphics.FromImage(wide.Image)){
                if(resize==null)g.DrawImageUnscaled(raw,0,0);
                else{
                    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    g.DrawImage(raw,new Rectangle(Point.Empty,size),0,0,raw.Width,raw.Height,GraphicsUnit.Pixel);
                }
            }
            app.preparedDisplay=size;
            app.wideFrame=wide;
            var scan=app.TraderAt(0)?app.CaptureTrader(0,true,pointer):null;
            app.wideFrame=null;
            return optional?scan:scan??throw new Exception("No trader "+path);
        }
        if(Environment.GetEnvironmentVariable("TRADER_HENRIETTE_1610") is string henPath){
            var actual=Capture(henPath,Point.Empty);
            Require(actual.Shop is {Vendor:"Henriette",Rank:1,Font:TraderFont.Compact} &&
                actual.Shop.Remaining==TimeSpan.FromSeconds(2270) &&
                actual.Rows is [{Copper:1050,Quantity:5},{Copper:280,Kind:"Missive"}] &&
                actual.Bids.Any(b=>b is {Section:"Items",Slot:1,Name:"Empusa's Tonic",Badge:1,Copper:4340}) &&
                actual.Bids.Any(b=>b is {Section:"Equipment",Slot:4,Name:"Silver Pocket",Copper:70680}),
                "Compact shop with general name recognition "+actual.Shop);
            var testDir=Directory.CreateTempSubdirectory("buddy-compact-shop-").FullName;
            try{
                var test=new TraderJournal(testDir);
                var first=Snapshot(actual,now,"Live");
                test.Observe(first);
                Require(test.Saved==null,"Single frame recorded");
                var second=Capture(henPath,Point.Empty);
                test.Observe(Snapshot(second,now.AddMilliseconds(160),"Live"));
                Require(TraderJournal.Load(testDir,out int skipped) is [{Vendor:"Henriette",Rank:1} visit] &&
                    skipped==0 && visit.Restock-visit.Seen==TimeSpan.FromSeconds(2270) &&
                    visit.Inventory.SequenceEqual(first.Inventory) && visit.Stock.SequenceEqual(first.Stock),
                    "Compact trader did not survive reload");
            }finally{Directory.Delete(testDir,true);}
            Console.WriteLine("PASS 2304x1440 Henriette 0h 37m 50s, offers, two readings and reload");
        }
        // Simulate desktop recording. Draw the actual Buy selection on top of
        // the game and use that composite as the input to the next scan.
        foreach(var file in new[]{"native-1610/s-131.bmp","replay/test-63.bmp"}){
            var path=Path.Combine(data,file);
            var clean=Capture(path,Point.Empty);
            var visit=Snapshot(clean,now,"Live");
            using var buy=new TraderPanel();
            buy.Prepare(clean,0,scale,visit,null,app.traderFrame,null,now);
            buy.HandleClick(220,15);
            using var original=new Bitmap(path);
            using var desktop=new WideFrame(original.Size,CaptureMode.Hub);
            desktop.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,original.Size)]);
            app.wideFrame=desktop;
            for(int i=0;i<clean.Rows.Length;i++){
                buy.HandleClick(120,124+i*26);
                using(var g=Graphics.FromImage(desktop.Image)){
                    g.DrawImageUnscaled(original,0,0);
                    g.ScaleTransform(scale,scale);
                    buy.DrawMarkers(g);
                    g.TranslateTransform(TraderPanel.LeftX,buy.TopY);
                    buy.PaintVizier(g);
                }
                var scan=app.CaptureTrader(0,true,Point.Empty);
                Require(scan!=null && scan.Shop.Vendor==visit.Vendor && scan.Shop.Rank==visit.Rank &&
                    scan.Shop.Remaining==clean.Shop.Remaining && scan.Rows.SequenceEqual(clean.Rows) &&
                    scan.Bids.SequenceEqual(clean.Bids),"Buy marker corrupted "+file+" slot "+i);
                buy.Prepare(scan,0,scale,visit,null,app.traderFrame,null,now.AddSeconds(i+1));
                Require(buy.TopY==676 && buy.SelectedName==clean.Rows[i].Name,"Buy reset on rescan");
            }
            app.wideFrame=null;
            Console.WriteLine($"PASS recorded Buy selections {visit.Vendor} {original.Width}x{original.Height}");
        }
        if(Environment.GetEnvironmentVariable("TRADER_NATIVE_TALL") is string nativeDir){
            // Native game text has different character spacing from resized 1440p frames.
            var expected=new HashSet<string>();
            void Visit(string clip,int start,int stop,int checkAt,string vendor,int rank,int timer,
                int recipe,int pocket,int[] asks,int[] badges){
                for(int i=start;i<=stop;i++){
                    string file=Path.Combine(nativeDir,clip,$"f-{i:000}."+(clip=="screen"?"png":"bmp"));
                    expected.Add(file);
                    var observed=Capture(file,Point.Empty);
                    Require(observed.Shop.Vendor==vendor && observed.Shop.Rank==rank &&
                        (i!=checkAt || observed.Shop.Remaining==TimeSpan.FromSeconds(timer)),file+" header");
                    Require(observed.Rows.Select(r=>r.Copper??0).SequenceEqual(asks) &&
                        observed.Rows.Select(r=>r.Quantity??0).SequenceEqual(badges),file+" stock");
                    Require(observed.Bids.SequenceEqual(new TraderBid[]{
                        new("Items",1,null,null,recipe),new("Equipment",4,"Silver Pocket",null,pocket)}),file+" bids");
                }
            }
            Visit("short",8,12,10,"Eloise",3,2239,5724,66836,[144,180,2610,590,27,932,3668,297],[5,5,5,5,20,5,5,0]);
            Visit("short",21,24,23,"Jean Fondeur",3,3373,5899,68882,[2403,2399,4739,1665,63,378,2844,4712],[0,0,0,0,10,0,0,0]);
            Visit("short",34,37,36,"Filthy François",1,6,4514,52700,[150,245,125,255],[0,3,0,0]);
            Visit("full",7,10,9,"Eloise",3,2149,5724,66836,[144,180,2610,590,27,932,3668,297],[5,5,5,5,20,5,5,0]);
            Visit("full",19,24,23,"Henriette",1,102,6372,74400,[280,530,9295,275],[0,5,0,0]);
            Visit("full",37,37,37,"Filthy François",1,3515,5363,62620,[80,265],[10,0]);
            Visit("full",47,49,48,"Jean Fondeur",3,3269,5899,68882,[2403,2399,4739,1665,63,378,2844,4712],[0,0,0,0,10,0,0,0]);
            Visit("full",63,65,63,"Louis",4,2602,6534,76291,[1730,5389],[5,5]);
            Visit("full",77,80,78,"Mr Sweet",2,3015,4628,54033,[109,660,485,257,865,57],[5,0,0,5,0,5]);
            Visit("screen",0,0,0,"Henriette",1,3546,4726,55180,[310,120,85,1050],[0,0,0,5]);
            foreach(var clip in new[]{"full","short"})
                foreach(string file in Directory.GetFiles(Path.Combine(nativeDir,clip),"f-*.bmp"))
                    if(!expected.Contains(file))Require(Capture(file,Point.Empty,true)==null,"False positive "+file);
            Console.WriteLine("PASS 9 native 1680x1050 visits, 34 stable frames, transitions and 1920x1440 Henriette");

            var recipeFrame=Path.Combine(nativeDir,"phys.png");
            var mouse=new Point(1690,765);
            var initial=Snapshot(Capture(recipeFrame,Point.Empty),now,"Live");
            Require(initial.Inventory.Any(q=>q is {Section:"Items",Slot:4,Name:null,Copper:6523}) &&
                !initial.Inventory.Any(q=>q is {Section:"Equipment",Slot:1}),"Missing recipe or ghost equipment");
            Capture(recipeFrame,mouse);
            Require(app.inventoryTitle?.Work.Wait(5000)==true,"No inventory title OCR");
            var identified=Snapshot(Capture(recipeFrame,mouse),now,"Live");
            const string physician="Physician Recipe - Sealed Bloodbag";
            Require(identified.Inventory.Any(q=>q is {Section:"Items",Slot:4,Name:physician,Copper:6523}),"Red recipe title");
            var priorBag=initial with {Inventory=initial.Inventory.Append(new TraderQuote("Items",5,"Pressurised Bloodbag",null,2415)).ToArray()};
            var book=new TraderJournal(Directory.CreateDirectory(Path.Combine(output,"recipe")).FullName);
            for(int i=0;i<2;i++)book.Observe(priorBag);
            for(int i=0;i<2;i++)book.Observe(identified,mouse);
            for(int i=0;i<2;i++)book.Observe(priorBag,Point.Empty);
            var restored=TraderPanel.SellRows(book.Saved,false,false);
            Require(restored.Length==5 && restored.Any(q=>q.Slot==4&&q.Name==physician) &&
                restored.Any(q=>q.Slot==5&&q.Copper==2415),"Tooltip dropped neighbour or lost name");
            book.Leave();
            for(int i=0;i<2;i++)book.Observe(initial);
            Require(book.Saved.Inventory.All(q=>q.Name!=physician),"Title leaked across visits");
            Console.WriteLine("PASS Octave shared recipe, OCR, tooltip overlap, mouse-out and next visit");
        }
        if(Environment.GetEnvironmentVariable("STASH_TALL") is string tallStash){
            using var raw=new Bitmap(tallStash);
            scale=DisplayScale(raw.Size);
            viewLeft=ViewLeft(raw.Size,scale);
            using var wide=new WideFrame(raw.Size,CaptureMode.Hub);
            wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,raw.Size)});
            using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(raw,0,0);
            app.preparedDisplay=raw.Size;
            app.wideFrame=wide;
            int viewport=StorageViewport(raw.Size),height=276+viewport;
            app.EnsureStoragePixels(height);
            using var image=StorageCapture(height,app.storagePixels);
            image.Tag=raw.Size;
            using(var g=Graphics.FromImage(image))app.CaptureRegion(g,0,0,image.Width,height,true,extended:true);
            var page=new StorageScan(app.storagePixels).AnalyzeBuffer(image,viewport);
            Require(page?.Used==224 && page.Capacity==255 && page.Read.Count==120 && page.Unread.Count==10 &&
                page.Read[22] is {Name:"Miser's Purse",Units:1} &&
                page.Read[44].Units==7 && page.Unread[106]==new Point(627,1395),"Tall storage bounds or ammo");
            var crop=StashCrop(new(635,1476),106,false,viewport);
            Require(crop.Contains(new Rectangle(627,1395,106,106)),"Tall storage hover");
            app.wideFrame=null;
            Console.WriteLine("PASS 1920x1440 stash 224/255, 130 slots, x7 ammo and slot 106 hover bounds");
        }
        foreach(var (sampleKey,vendor,roll) in new[]{("TRADER_HEN_720","Henriette",120),("TRADER_FIL_720","Filthy François",85)}){
            if(Environment.GetEnvironmentVariable(sampleKey) is not string path)continue;
            var observed=Capture(path);
            var visit=Snapshot(observed,now,"Live");
            Require(visit.Vendor==vendor && visit.Rank==1 && visit.Inventory.Length==42 &&
                visit.Stock.Length==4 && TraderRoll(visit)==roll,"Neutral reputation "+vendor);
            var invalid=visit with {Rank=4};
            Require(ConflictingRank(invalid) && PilotReport(invalid,now)==null &&
                !ConflictingRank(visit),"Contradictory reputation "+vendor);
            var historyDir=Directory.CreateTempSubdirectory("buddy-rank-").FullName;
            try{
                var rankLog=new TraderJournal(historyDir);
                rankLog.Observe(invalid);rankLog.Observe(invalid);
                Require(rankLog.Saved==null,"Misread rank entered live history");
                UserData.SaveJson(Path.Combine(historyDir,"prior.json"),new[]{visit,invalid});
                var safe=TraderJournal.Load(historyDir,out int ignored);
                Require(ignored==1 && safe.Length==1 && safe[0].Rank==1,"Invalid history reloaded");
            }finally{Directory.Delete(historyDir,true);}
            using var panel=new TraderPanel();
            panel.Prepare(observed,0,.5f,visit,null,app.traderFrame,null,now);
            panel.HandleClick(200,12);
            panel.HandleClick(100,145);
            var name=visit.Stock[1].Name;
            Require(name!=null && panel.SelectedName==name,"Choose second shop offer");
            var misread=observed with {Shop=observed.Shop with {Rank=4}};
            panel.Prepare(misread,0,.5f,null,null,app.traderFrame,null,now);
            Require(panel.SelectedName==name,"Rep change reset Buy");
            panel.Prepare(observed,0,.5f,visit with {Stock=visit.Stock.Skip(1).ToArray()},null,app.traderFrame,null,now);
            Require(panel.SelectedName==name,"Reduced stock changed selected slot");
            panel.Prepare(observed,0,.5f,visit,null,app.traderFrame,null,now);
            panel.HandleClick(100,122);
            var rows=observed.Rows.ToArray();
            rows[0]=rows[0] with {Hovered=true,Kind="Missive",Name="And Rosemary Too"};
            panel.Prepare(observed with {Rows=rows},0,.5f,visit,null,app.traderFrame,null,now);
            panel.Prepare(observed,0,.5f,visit,null,app.traderFrame,null,now.AddSeconds(1));
            Require(panel.SelectedName==rows[0].Name && visit.Stock[0].Name==null,"Missive disappeared or changed history");
            panel.Prepare(observed,0,.5f,visit with {Restock=now.AddMinutes(40)},null,app.traderFrame,null,now);
            Require(panel.SelectedName==null,"Missive crossed restock");
            Console.WriteLine($"PASS {vendor} I, roll {roll}, Buy, selection, missive and reputation checks");
        }
        if(Environment.GetEnvironmentVariable("STASH_AMMO_720") is string ammoPath){
            using var raw=new Bitmap(ammoPath);
            scale=DisplayScale(raw.Size);
            viewLeft=ViewLeft(raw.Size,scale);
            using var wide=new WideFrame(raw.Size,CaptureMode.Hub);
            wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,raw.Size)});
            using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(raw,0,0);
            app.preparedDisplay=raw.Size;
            app.wideFrame=wide;
            using var image=new Bitmap(NativeStash.Width,NativeStash.Height){Tag=raw.Size};
            using(var g=Graphics.FromImage(image))app.CaptureRegion(g,0,0,image.Width,image.Height,true);
            var scan=new StorageScan();
            var page=scan.Analyze(image,false);
            foreach(int dx in new[]{-5,0,5}){
                using var shifted=(Bitmap)image.Clone();
                shifted.Tag=image.Tag;
                using(var g=Graphics.FromImage(shifted)){
                    g.FillRectangle(Brushes.Black,1187,275,23,image.Height-276);
                    var bar=new Rectangle(1194,275,11,image.Height-276);
                    g.DrawImage(image,bar with {X=bar.X+dx},bar,GraphicsUnit.Pixel);
                }
                var test=new StorageScan();
                var moved=test.Analyze(shifted,false);
                Require(moved!=null && moved.Read.OrderBy(p=>p.Key).SequenceEqual(page.Read.OrderBy(p=>p.Key)),
                    "Scrollbar moved the stash grid");
                using(var g=Graphics.FromImage(shifted))g.FillRectangle(Brushes.Black,1187,275,23,50);
                Require(test.Analyze(shifted,false)==null && test.Blocked=="Uncover scrollbar",
                    "Occluded scrollbar shifted the stash by a row");
            }
            Require(page?.Used==224 && Enumerable.Range(41,16).All(i=>page.Read.TryGetValue(i,out var ammo)
                && ammo.Name=="Heavy Ammunition" && ammo.Units==(i==43?7:20)),"Single-digit ammunition");
            using(var g=Graphics.FromImage(image))g.FillRectangle(Brushes.Black,291+60,723+77,22,23);
            Require(scan.Analyze(image,false)?.Read.ContainsKey(43)==false,"Clipped ammo must stay unknown");
            app.wideFrame=null;
            Console.WriteLine("PASS 720p stash, Heavy Ammunition x7 and fifteen x20 stacks");
        }
        if(Environment.GetEnvironmentVariable("TRADER_ULTRAWIDE_FRAME") is string widePath){
            var view=Capture(widePath);
            int[] asks=[108,54,23,2534,1238,824,3767,185];
            int[] bids=[8378,5148,131,3351,877,911,963,655,8583,812,243,175,158,1953,262,115,764,816,1649,
                207,602,213,624,356,423,318,43,407,330,196,695,9,72,3,50,48433,1228,81158,1030,2573,2316,272];
            int?[] counts=[18,1,1,5,1,1,1,2,1,2,3,3,2,14,20,4,20,5,5,5,5,3,null,5,10,null,10,8,6,4,null,9,5,27,5];
            Require(view is {InventoryOffset:606,ScrollY:0,Shop:{Vendor:"Eloise",Rank:3}} &&
                view.Shop.Remaining==new TimeSpan(0,11,17) && view.Rows.Length==asks.Length &&
                view.Rows.Select((r,i)=>r.Copper==asks[i]).All(ok=>ok) &&
                view.Rows[0] is {Kind:"Missive",Name:null} && view.Rows[4] is {Kind:"Recipe",Name:null},"720p shop");
            Require(view.Bids.Length==bids.Length && view.Bids.Select((q,i)=>q.Copper==bids[i]).All(ok=>ok) &&
                view.Bids.Where(q=>q.Section=="Items").Select(q=>q.Badge).SequenceEqual(counts) &&
                view.Bids[3].Name=="Gold Key" && view.Bids[32].Name=="Cloth Armour Plate","720p inventory");
            CachePixels(app.traderFrame);
            foreach(var q in view.Bids.Where(b=>b.Section=="Items")){
                var box=BidBounds(new(q.Section,q.Slot,q.Name,q.Badge,q.Copper));
                Require(Match(app.traderFrame,box.X,box.Y)?.name==q.Name,"Loot and trader disagree on "+q.Name);
                if(q.Badge==20)Require(TinyStack(app.traderFrame,box.Right-32,box.Top+77,20,10)==null,
                    "Mistook a 20 for 10 on "+q.Name);
            }
            cachedFrame=null;
            var visit=Snapshot(view,now,"Live");
            Require(TraderRoll(visit)==119,"720p rate");
            using var panel=new TraderPanel();
            var wideBoard=new BestQuotes();
            wideBoard.Add(visit);
            panel.Prepare(view,0,scale,visit,wideBoard,app.traderFrame,null,now);
            panel.HandleClick(120,115+3*26+8);
            Require(panel.SelectedName=="Gold Key","720p selection");
            using var picture=new Bitmap(widePath);
            using(var g=Graphics.FromImage(picture)){
                g.ScaleTransform(scale,scale);
                panel.DrawMarkers(g);
                var previous=g.Save();
                g.TranslateTransform(1790+view.InventoryOffset/scale,660);
                panel.DrawFilterBar(g);
                g.Restore(previous);
                g.TranslateTransform(TraderPanel.LeftX,panel.TopY);
                panel.PaintVizier(g);
            }
            string widePreview=Path.Combine(output,"Eloise-native-720.png");
            picture.Save(widePreview,System.Drawing.Imaging.ImageFormat.Png);
            var again=Capture(widePreview);
            Require(again.Bids.SequenceEqual(view.Bids)&&again.Shop.Offers.SequenceEqual(view.Shop.Offers),
                "Visible ultrawide overlay changed prices or items");
            using var shifted=new WideFrame(picture.Size,CaptureMode.Hub);
            shifted.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,picture.Size)});
            app.wideFrame=shifted;
            using var original=new Bitmap(widePath);
            foreach(int dx in new[]{1,-1,0,2,-2,7,-8,-72,0,85,224,471,568,-315,-606,0}){
                using(var g=Graphics.FromImage(shifted.Image)){
                    g.DrawImageUnscaled(original,0,0);
                    g.SetClip(new Rectangle(620,0,1940,720));
                    g.FillRectangle(Brushes.Black,620,0,1940,720);
                    g.DrawImageUnscaled(original,dx,0);
                }
                var quick=app.CaptureTrader(0);
                var rescan=app.CaptureTrader(0,true);
                Require(quick?.InventoryOffset==606+dx && rescan?.InventoryOffset==606+dx &&
                    rescan.Bids.SequenceEqual(view.Bids),"Lost or stale inventory alignment at "+dx);
            }
            app.wideFrame=null;
            Console.WriteLine("PASS 2560x720 Eloise, 8 asks, 42 bids, counters and overlay replay");
        }
        // Full native 32:9 recording sampled with ffmpeg -vf fps=2 -start_number 0 t-%03d.bmp.
        if(Environment.GetEnvironmentVariable("TRADER_OPEN_FRAMES") is string openingPath){
            var size=new Size(2560,720);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var wide=new WideFrame(size,CaptureMode.Hub);
            wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,size)});
            app.preparedDisplay=size;
            app.wideFrame=wide;
            foreach(int n in new[]{58,59,60,142,143,146,240,241,243}){
                using var crop=new Bitmap(Path.Combine(openingPath,$"f-{n:000}.bmp"));
                using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(crop,0,0);
                for(int repeat=0;repeat<2;repeat++){
                    var shop=app.CaptureTrader(0,false);
                    Require(n switch {
                        60=>shop?.Rows.ElementAtOrDefault(2) is {Name:"Gold Key",Copper:12406},
                        146=>shop?.Rows.Length==8,
                        243=>shop?.Rows.Length==3,
                        _=>shop==null
                    },"Repeated shop animation "+n);
                }
            }
            app.wideFrame=null;
            Console.WriteLine("PASS opening motion and settled stock");
        }
        if(Environment.GetEnvironmentVariable("TRADER_RECORDED_PANEL") is string panelPath){
            var panelFrame=Capture(panelPath,Point.Empty);
            Require(panelFrame.Shop.Vendor=="Reynauld" && panelFrame.Shop.Rank==3 &&
                panelFrame.Shop.Remaining==TimeSpan.FromSeconds(1763) &&
                string.Join(" ",panelFrame.Rows.Select(r=>r.Copper))=="32 99 540 4613 14 6296" &&
                string.Join(" ",panelFrame.Rows.Select(r=>r.Quantity??0))=="25 5 0 0 30 0",
                "Recorded Vizier obscured Reynauld or his stock");
            Console.WriteLine("PASS recorded Vizier, Reynauld III, timer, prices and badges");
        }
        if(Environment.GetEnvironmentVariable("TRADER_NATIVE_720") is string movie){
            if(Environment.GetEnvironmentVariable("TRADER_STOCK_RIMS") is string rims){
                // Alternate native and reduced captures. Never retain the previous shop's offset.
                foreach(Size? size in new Size?[]{null,new Size(1280,720)}){
                    var jean=Capture(Path.Combine(rims,"82-3.bmp"),Point.Empty,resize:size);
                    Require(jean.Shop.Vendor=="Jean Fondeur" && jean.Rows.Single(r=>r.Position==1).Name=="Longsword",
                        "Jean sword read as wood");
                    var native=Capture(Path.Combine(movie,"t-030.bmp"),Point.Empty);
                    Require(native.Rows.Single(r=>r.Position==7).Name=="Kompas","Native 720p offset leaked");
                    var rey=Capture(Path.Combine(rims,"83-12.bmp"),Point.Empty,resize:size);
                    Require(rey.Shop.Vendor=="Reynauld" && rey.Rows.Single(r=>r.Position==9).Name=="Deux" &&
                        string.Join(" ",rey.Rows.Select(r=>r.Quantity??0))=="5 0 30 0 0 5","Reynauld pistol or badges");
                }
                Console.WriteLine("PASS shop rims, weapons and badges across native and resized captures");
            }
            var stalled=new TraderJournal(Path.Combine(temporary,"opening"));
            var faded=Snapshot(Capture(Path.Combine(movie,"t-027.bmp")),now,"Live");
            stalled.Observe(faded);
            stalled.Observe(faded with {Seen=now.AddMilliseconds(150)});
            Require(stalled.Saved==null,"Stalled Reynauld opening");
            int visits=0;
            foreach(var (first,vendor,rank,roll,seconds,asks720) in new[]{
                (8,"Louis",4,119,1145,"1806 5674 12406 72 4 378"),
                (28,"Reynauld",3,90,835,"158 14 86 5679 540 1521 32 630"),
                (42,"Octave de Villiers",2,107,2028,"1283 5862 67")}){
                TraderView previous=null;
                for(int i=0;i<(first==8?7:5);i++){
                    var current=Capture(Path.Combine(movie,$"t-{first+i:000}.bmp"));
                    Require(current.Shop.Vendor==vendor&&current.Shop.Rank==rank&&current.InventoryOffset==606&&
                        current.Shop.Remaining==TimeSpan.FromSeconds(seconds-(i+1)/2)&&
                        string.Join(" ",current.Rows.Select(r=>r.Copper))==asks720&&
                        current.Bids.Length==42&&current.Bids.All(r=>r.Copper>0)&&
                        TraderRoll(Snapshot(current,now,"Recording"))==roll,"Native 720p frame "+(first+i));
                    Require(previous==null||current.Bids.Select(b=>(b.Section,b.Slot,b.Name,b.Copper))
                        .SequenceEqual(previous.Bids.Select(b=>(b.Section,b.Slot,b.Name,b.Copper))),"Unstable "+vendor);
                    previous=current;
                    visits++;
                }
            }
            Console.WriteLine($"PASS {visits} native 720p frames, three traders, ranks, timers, prices and slots");
        }
        if(Environment.GetEnvironmentVariable("TRADER_REYNAULD_FRAME") is string resetFrame){
            var view=Capture(resetFrame);
            var current=Snapshot(view,now,"Live");
            Console.WriteLine($"Reynauld {view.Shop.Remaining}, inventory {current.Inventory.Length}, stock {current.Stock.Length}, roll {TraderRoll(current)}");
            Require(current.Vendor=="Reynauld"&&view.Shop.Remaining==TimeSpan.Zero&&
                current.Inventory.Count(q=>q.Section=="Items")==35&&current.Stock.Length==6&&
                current.Inventory[0].Copper==1871&&TraderRoll(current)!=null,"Reynauld screenshot");
            var tmp=Directory.CreateTempSubdirectory("buddy-reset-").FullName;
            var timer=new TraderJournal(tmp);
            foreach(int seconds in new[]{0,1,7,8,31,32})
                timer.Observe(Snapshot(view,now.AddSeconds(seconds),"Live"));
            Require(timer.Saved!=null&&TraderJournal.Load(tmp,out _).Length==0,"Zero timer fabricated restock history");
            var boardAtReset=new BestQuotes();
            var neighbour=current with {Vendor="Louis",Rank=4,Restock=now.AddMinutes(10),
                Inventory=[new("Items",1,"Bronze Key",5,582),new("Items",2,"Silver Key",5,1594),new("Items",3,"Gold Key",5,3238)]};
            boardAtReset.Add(neighbour);
            boardAtReset.Add(timer.Saved);
            var checkAt=now.AddSeconds(32);
            var visible=boardAtReset.Rates.Compare(timer.Saved,checkAt,visibleReset:true);
            Require(visible.Length==2&&visible.Single(r=>r.Vendor=="Reynauld").Roll==114&&
                boardAtReset.Rates.Compare(timer.Saved,checkAt).Length==0&&
                boardAtReset.Rates.Compare(neighbour,checkAt).Length==1&&PilotReport(timer.Saved,checkAt)==null,
                "Zero timer leaked past the current shop or prevented live comparison");
            using var resetPanel=new TraderPanel();
            resetPanel.Prepare(view,0,1f,timer.Saved,boardAtReset,app.traderFrame,null,checkAt);
            using var image=new Bitmap(resetFrame);
            using(var g=Graphics.FromImage(image)){
                g.TranslateTransform(TraderPanel.LeftX,resetPanel.TopY);
                resetPanel.PaintVizier(g);
            }
            image.Save(Path.Combine(output,"Reynauld.png"),System.Drawing.Imaging.ImageFormat.Png);
            var renewed=current with {Seen=now.AddMinutes(1),Restock=now.AddMinutes(31)};
            timer.Observe(renewed);timer.Observe(renewed);
            Require(timer.Saved==renewed&&TraderJournal.Load(tmp,out _).Length==1,"Fresh timer after zero");
            Directory.Delete(tmp,true);
        }
        if(Environment.GetEnvironmentVariable("TRADER_SCROLL_FRAME") is string sample){
            var scroll=Capture(sample);
            var items=scroll.Bids.Where(q=>q.Section=="Items").ToArray();
            int[] expected=[1772,144,238,105,694,740,188,546,567,323,39,369,631,8,65,384,2,194,221,159,
                874,594,7790,737,827,796,4672,7603,3041,119,1497,289,178,299,45];
            Require(scroll.ScrollY==478&&scroll.Bids.Length==35&&items.Length==35&&
                items.Select((q,i)=>q.Slot==i+1&&q.Copper==expected[i]).All(match=>match),"Scrolled Eloise bag");
            var visit=Snapshot(scroll,now,"Live");
            using var panel=new TraderPanel();
            panel.Prepare(scroll,0,1f,visit,new BestQuotes(),app.traderFrame,null,now);
            using var picture=new Bitmap(sample);
            using(var g=Graphics.FromImage(picture)){
                panel.DrawMarkers(g);
                var previous=g.Save();
                g.TranslateTransform(1790,661-scroll.ScrollY.Value);
                panel.DrawFilterBar(g);
                g.Restore(previous);
                g.TranslateTransform(TraderPanel.LeftX,panel.TopY);
                panel.PaintVizier(g);
            }
            picture.Save(Path.Combine(output,"Scroll.png"),System.Drawing.Imaging.ImageFormat.Png);
            Console.WriteLine("PASS Eloise scrolled 478px, all 35 slots and prices");
        }
        if(Environment.GetEnvironmentVariable("TRADER_COTTON_FRAME") is string cotton){
            using var frame=new Bitmap(cotton);
            scale=1;
            TraderTitle title=null;
            var view=ReadTraderView(frame,new Point(471,398),ref title);
            Require(view?.Shop.Vendor=="Claude","Claude cotton shop");
            var card=TraderPanel.ShopCard(view,frame);
            Require(card.Contains(570,501) && card.Bottom is >=503 and <=508,$"Cotton tooltip {card}");
            using var panel=new TraderPanel();
            panel.Prepare(view,0,1f,null,null,frame,null,now);
            using var panelLayer=new Bitmap(2560,1440);
            using(var g=Graphics.FromImage(panelLayer)){
                g.TranslateTransform(TraderPanel.LeftX,panel.TopY);
                panel.PaintVizier(g);
            }
            Require(panelLayer.GetPixel(610,501).A==0 && panelLayer.GetPixel(610,521).A==255 &&
                panelLayer.GetPixel(610,620).A==255,"Short tooltip must leave the panel visible below it");
            using(var g=Graphics.FromImage(frame))g.DrawImageUnscaled(panelLayer,0,0);
            Require(TraderPanel.ShopCard(view,frame)==card,"Overlay capture changed the card height");
            Console.WriteLine($"PASS Claude cotton x20, card ends at {card.Bottom}, tab and detail rows visible");
        }
        if(Environment.GetEnvironmentVariable("TRADER_MISSIVE_FRAME") is string missive){
            using var raw=new Bitmap(missive);
            using var frame=new Bitmap(2560,1440);
            using(var g=Graphics.FromImage(frame))g.DrawImageUnscaled(raw,0,1);
            scale=1;
            CachePixels(frame);
            var point=new Point(356,397);
            TraderTitle title=null;
            ReadTraderView(frame,point,ref title);
            var text=title?.Work.GetAwaiter().GetResult();
            var view=ReadTraderView(frame,point,ref title);
            var row=view?.Rows.SingleOrDefault(r=>r.Hovered);
            cachedFrame=null;
            Require(row?.Name=="Lavender For Elodie"&&row.Copper==80,$"Checked missive {text} {row}");
            var card=TraderPanel.ShopCard(view,frame);
            Require(card.Bottom is >=626 and <=636,$"Long missive tooltip clipped {card}");
            Console.WriteLine("PASS Henriette hover "+row);
        }
        var snapshots=new List<TraderSnapshot>();
        var inv=CultureInfo.InvariantCulture;
        DateTimeOffset Stamp(string recording,double second)=>
            new DateTimeOffset(DateTime.ParseExact("2026-12-25 "+recording,"yyyy-MM-dd HH.mm.ss.ff",inv)).AddSeconds(second);
        string Frame(string recording,double second)=>recording switch{
            "11.40.27.03"=>Path.Combine(data,$"replay/test-{Math.Round(second)}.bmp"),
            "13.54.28.04"=>Path.Combine(data,$"native-1610/s-{second*2:000}.bmp"),
            "14.08.08.05"=>Path.Combine(data,$"native-1610/sale/t-{second}.bmp"),
            _=>throw new InvalidDataException(recording)
        };
        int names=0,prices=0,badges=0,extra=0,wrong=0;
        foreach(var group in File.ReadLines(csv).Skip(1).Select(line=>line.Split(',')).GroupBy(r=>(r[1],r[3]))){
            var (clip,time)=group.Key;
            double second=double.Parse(time,inv);
            string path=Frame(clip,second);
            var view=Capture(path);
            if(clip=="11.40.27.03"&&second==6.25){
                using var basis=new Bitmap(path);
                using var split=new Bitmap(5120,1440);
                foreach(int dx in new[]{137,383,710,1212,1280,2560}){
                    using(var g=Graphics.FromImage(split)){
                        g.Clear(Color.Black);
                        g.DrawImage(basis,new Rectangle(0,0,1240,1440),0,0,1240,1440,GraphicsUnit.Pixel);
                        g.DrawImage(basis,new Rectangle(1240+dx,0,1320,1440),1240,0,1320,1440,GraphicsUnit.Pixel);
                    }
                    string sim=Path.Combine(output,Path.GetRandomFileName());
                    split.Save(sim,System.Drawing.Imaging.ImageFormat.Bmp);
                    var wide=Capture(sim);
                    Require(wide.InventoryOffset==dx&&wide.Bids.SequenceEqual(view.Bids)&&
                        wide.Shop.Offers.SequenceEqual(view.Shop.Offers),"5120 split "+dx);
                    File.Delete(sim);
                }
                Console.WriteLine("PASS 5120x1440 split positions");
                view=Capture(path);
            }
            var snap=Snapshot(view,Stamp(clip,second),"Recording");
            if(clip=="11.40.27.03"&&second is 74 or 164)
                Require(view.Rows.Single(r=>r.Position==(second==74?4:0)).Kind==(second==74?"Missive":"Recipe"),"Shared art type");
            string confirm=clip=="11.40.27.03"?path.Replace("test-","train-"):
                Path.Combine(data,"native-1610/sale/verify",Path.GetFileName(path));
            var secondView=Capture(confirm);
            var pair=Snapshot(secondView,snap.Seen,"Verification");
            Require(pair.Vendor==snap.Vendor && pair.Rank==snap.Rank &&
                pair.Inventory.SequenceEqual(snap.Inventory),"Unstable inventory "+path);
            Require(snap.Vendor==group.First()[4] && snap.Rank==int.Parse(group.First()[5]),"Trader mismatch "+time);
            var original=group.Select(r=>new TraderQuote(r[6],int.Parse(r[7]),r[8],
                r[9]==""?null:int.Parse(r[9]),int.Parse(r[11]))).ToArray();
            foreach(var q in snap.Inventory){
                var match=original.SingleOrDefault(x=>x.Section==q.Section && x.Slot==q.Slot);
                if(match==null){extra++;continue;}
                if(q.Name==match.Name)names++;
                if(q.Copper==match.Copper)prices++;
                if(q.Badge!=null && q.Badge==match.Badge)badges++;
                if(q.Name!=match.Name || q.Copper!=null && q.Copper!=match.Copper || q.Badge!=null && q.Badge!=match.Badge){
                    if(wrong++<5)Console.WriteLine($"Mismatch {clip} {time} {q} expected {match}");
                }
            }
            snapshots.Add(snap with {Inventory=original});
        }
        Console.WriteLine($"Replay: {names} inventory names, {prices} bids, {badges} badges, {extra} extra, {wrong} mismatches");
        Require(snapshots.Count==35 && names==1470 && prices==1470 && badges==1225 && wrong==0 && extra==0,"Inventory regression");
        foreach(int s in new[]{8,22,37,51,68,74,93,105}){
            var file=s==105?"test-105":"repeat-"+s;
            var view=Capture(Path.Combine(data,"replay",file+".bmp"));
            if(s==105)Require(view.Rows.Single(r=>r.Position==10).Kind=="Missive","Mr Sweet note");
            snapshots.Add(Snapshot(view,Stamp("11.37.11.01",s==105?105.25:s),"Recording") with {Inventory=[],InventorySeen=false});
        }
        foreach(string path in Directory.GetFiles(Path.Combine(data,"trader-title-tests"),"*.bmp")){
            using var raw=new Bitmap(path);
            using var frame=new Bitmap(raw);
            scale=1;
            CachePixels(frame);
            int pos=Path.GetFileNameWithoutExtension(path) switch{
                "7" or "37" or "111.5"=>4,"39" or "110"=>2,"109"=>0,"114"=>8,"115"=>10,_=>6
            };
            var box=TraderSlot(pos);
            Point point=new(box.X+53,box.Y+53);
            TraderTitle title=null;
            ReadTraderView(frame,point,ref title);
            title?.Work.GetAwaiter().GetResult();
            var view=ReadTraderView(frame,point,ref title);
            var row=view?.Rows.FirstOrDefault(r=>r.Hovered);
            if(row?.Name!=null)foreach(var snap in snapshots.Where(s=>s.Vendor==view.Shop.Vendor && s.Seen.Hour==11)){
                int i=Array.FindIndex(snap.Stock,q=>q.Slot==pos+1 && q.Copper==row.Copper);
                if(i>=0)snap.Stock[i]=snap.Stock[i] with {Name=row.Name};
            }
            cachedFrame=null;
        }
        foreach(var (id,pos) in new[]{(77,0),(74,2),(71,4),(144,2),(139,8),(134,10),(190,0),(186,14),(17,10)}){
            var path=Path.Combine(data,id==17?"native-1610/sale/t-17.bmp":$"native-1610/history/titles/{id}.bmp");
            if(!File.Exists(path))continue;
            var view=Capture(path);
            var box=TraderSlot(pos);
            var point=new Point(box.X+53,box.Y+53);
            TraderTitle title=null;
            CachePixels(app.traderFrame);
            ReadTraderView(app.traderFrame,point,ref title);
            title?.Work.GetAwaiter().GetResult();
            var row=ReadTraderView(app.traderFrame,point,ref title)?.Rows.SingleOrDefault(r=>r.Hovered);
            cachedFrame=null;
            if(row?.Name==null)continue;
            var snap=snapshots.Single(s=>s.Seen.Hour==(id==17?14:13) && s.Vendor==view.Shop.Vendor);
            int i=Array.FindIndex(snap.Stock,q=>q.Slot==pos+1 && q.Copper==row.Copper);
            if(i>=0)snap.Stock[i]=snap.Stock[i] with {Name=row.Name};
        }
        // The envelope in the first slot is only hovered briefly in the earlier clip.
        var firstNote=snapshots.Single(s=>s.Vendor=="Henriette"&&s.Seen.Minute==37&&s.Seen.Hour==11);
        foreach(string second in new[]{"8.53","8.70"}){
            var path=Path.Combine(data,$"replay/repeat-{second}.bmp");
            if(!File.Exists(path))continue;
            var note=Capture(path);
            TraderTitle title=null;
            CachePixels(app.traderFrame);
            var cursor=new Point(133,397);
            ReadTraderView(app.traderFrame,cursor,ref title);
            title?.Work.GetAwaiter().GetResult();
            var row=ReadTraderView(app.traderFrame,cursor,ref title)?.Rows.SingleOrDefault(r=>r.Hovered);
            cachedFrame=null;
            Require(note.Shop.Vendor==firstNote.Vendor&&row?.Name=="And Rosemary Too"&&
                firstNote.Stock[0].Slot==row.Position+1&&firstNote.Stock[0].Copper==row.Copper,"Note tooltip "+row);
            firstNote.Stock[0]=firstNote.Stock[0] with {Name=row.Name};
        }
        var saved=snapshots.OrderByDescending(s=>s.Seen).ToArray();
        var labels=new BestQuotes();
        int displayed=0;
        foreach(var snap in saved.Reverse()){
            labels.Add(snap);
            var display=snap.Stock.Select(q=>labels.DisplayOffer(snap,q)).ToArray();
            displayed+=display.Count(q=>q.Name!=null);
            if(snap.Vendor=="Hector"&&snap.Seen.Hour==14)
                Require(display.SequenceEqual(saved.Single(s=>s.Vendor=="Hector"&&s.Seen.Hour==11).Stock)
                    &&snap.Stock.All(q=>q.Name==null),"Hector same restock display only");
            if(snap.Vendor=="Henriette"&&snap.Seen.Hour==11&&firstNote.Stock[0].Name!=null)
                Require(display[0].Name=="And Rosemary Too","Missive across visits");
            if(snap.Vendor=="Jean Fondeur"&&snap.Seen.Hour==11&&snap.Stock.Any(q=>q.Slot==28&&q.Copper==1224))
                Require(display.Single(q=>q.Slot==28).Name=="Club","Club vs Spear");
            if(snap.Vendor=="Octave de Villiers"&&snap.Seen.Hour==11)
                Require(display.Single(q=>q.Slot==5).Name=="Attachés Fold","Case vs reliquary");
        }
        Console.WriteLine($"Shop names displayed {displayed}/237");
        Require(displayed==(firstNote.Stock[0].Name==null?232:234),"Shop display coverage");
        CheckTraderEstimate(saved);
        CheckTraderPilot(saved);
        var comparison=new BestQuotes();
        foreach(var snap in saved)comparison.Add(snap);
        Require(comparison.Compare(false,"Gold Key",5,3150).Contains("32s 38c at Louis") &&
            comparison.Compare(false,"Gold Key",4,3150)==null,"Compare only matching badges");
        Require(comparison.Compare(true,"Gold Key",5,10957).Contains("88s 87c at Louis"),"Stock direction");
        var folder=Directory.CreateTempSubdirectory("buddy-visit-").FullName;
        app.traderJournal=new TraderJournal(folder);
        app.historicalQuotes=System.Threading.Tasks.Task.FromResult(comparison);
        using(var opening=new TraderPanel()){
            var hen=Capture(Path.Combine(data,"replay/test-63.bmp"));
            var noClock=hen with {Shop=hen.Shop with {Remaining=null}};
            void Show(TraderView v){
                string feedback=app.TraderFeedback(v,Point.Empty);
                opening.Prepare(v with {Feedback=feedback},0,scale,app.traderJournal.Display,comparison,
                    app.traderFrame,null,DateTimeOffset.Now);
            }
            Show(noClock);
            Require(opening.SelectedName==null,"Single untimed frame confirmed a bid");
            Show(noClock);
            Require(opening.SelectedName=="Bag of Maratha","Readable bids blocked by timer");
            Show(noClock with {Bids=noClock.Bids.Skip(1).ToArray()});
            Require(opening.SelectedName=="Burgundy Ragout","Stale opening slot after removal");
            Show(noClock with {ScrollY=null,Bids=[]});
            Require(opening.SelectedName==null,"Opening list survived a missing grid");
            Show(noClock);
            Show(noClock with {Shop=noClock.Shop with {Vendor="Louis"}});
            Require(opening.SelectedName==null,"Opening list crossed shops");
            Show(hen);
            Show(noClock);
            Show(hen);
            Require(app.traderJournal.Saved==null && TraderJournal.Load(folder,out _).Length==0,
                "Unverified timer changed price history");
            app.traderJournal.Leave();
            Console.WriteLine("PASS Henriette opening, independent slot confirmation and missing timer isolation");
        }
        var hover=new Point(1690,765);
        var screen=Capture(Path.Combine(data,"replay/test-6.bmp"));
        app.TraderFeedback(screen,hover);
        Require(TraderJournal.Load(folder,out _).Length==0,"First frame committed");
        var confirmed=Capture(Path.Combine(data,"replay/train-6.bmp"));
        var line=app.TraderFeedback(confirmed,hover);
        Require(line.Contains("32s 38c at Louis") && TraderJournal.Load(folder,out _).Single().Inventory.Length==42,
            "Live history flow "+line);
        Require(app.traderJournal.Saved?.Inventory.Length==42,"Sell overview missing items");
        var tower=app.traderJournal.Saved.Inventory.Single(q=>q.Name=="Zealot's Tower");
        var towerBox=BidBounds(tower);
        var towerPoint=new Point(towerBox.X+48,towerBox.Y+48);
        var obscured=confirmed with {Bids=confirmed.Bids.Where(b=>b.Section!="Items"||b.Slot>13).ToArray()};
        var beforeHover=app.traderJournal.Saved;
        foreach(var frame in new[]{obscured,obscured,obscured,confirmed}){
            app.TraderFeedback(frame,towerPoint);
            Require(ReferenceEquals(app.traderJournal.Saved,beforeHover),"Zealot's Tower tooltip reset the confirmed inventory");
        }
        Require(TraderJournal.Load(folder,out _).Length==1,"Tooltip saved as a sale");
        using var choices=new TraderPanel();
        choices.Prepare(confirmed with {Feedback=line},0,1f,app.traderJournal.Saved,comparison,app.traderFrame,null,DateTimeOffset.Now);
        TraderQuote[] Shown()=>TraderPanel.SellRows(app.traderJournal.Saved,choices.Equipment,choices.Toolbelt);
        Require(Shown().Length==35 && Shown().All(q=>q.Section=="Items"),"Default sell list must show only the bag");
        choices.HandleClick(60,choices.FooterY);
        Require(Shown().Length==39 && Shown().Take(4).Any(q=>q.Name=="Silver Pocket"),"Equipment toggle");
        choices.HandleClick(160,choices.FooterY);
        Require(Shown().Length==42 && Shown().Take(7).All(q=>q.Section!="Items"),"Both extras visible");
        choices.HandleClick(60,choices.FooterY);
        Require(Shown().Length==38 && Shown().All(q=>q.Section!="Equipment"),"Toolbelt alone");
        choices.HandleClick(160,choices.FooterY);
        Require(Shown().Length==35 && app.traderJournal.Saved.Inventory.Length==42,"Filtering changed history");
        choices.HandleClick(120,115+11*26+9);
        Require(choices.SelectedName==Shown()[11].Name,"Twelfth row not reachable in docked view");
        var hoverAt=DateTimeOffset.Now;
        choices.Prepare(confirmed,0,1f,app.traderJournal.Display,comparison,app.traderFrame,null,hoverAt);
        Require(!choices.Prepare(obscured with {Feedback="Hovering equipment"},0,1f,app.traderJournal.Display,comparison,
            app.traderFrame,null,hoverAt)&&choices.SelectedName==Shown()[11].Name,"Tooltip triggered a redraw or reset selection");
        choices.HandleClick(643,390);
        choices.HandleClick(120,124);
        Require(choices.SelectedName==Shown()[23].Name,"Scroll to last page");
        app.TraderFeedback(obscured,towerPoint);
        choices.Prepare(obscured,0,1f,app.traderJournal.Display,comparison,app.traderFrame,null,hoverAt.AddSeconds(1));
        choices.HandleClick(120,150);
        Require(choices.SelectedName==Shown()[24].Name,"Tooltip lost scroll offset");
        choices.HandleClick(643,119);
        choices.HandleClick(120,115+3*26+9);
        using(var picture=new Bitmap(Path.Combine(data,"replay/train-6.bmp"))){
            using(var g=Graphics.FromImage(picture)){
                choices.Prepare(confirmed with {Feedback=line},0,1f,app.traderJournal.Saved,comparison,picture,null,DateTimeOffset.Now);
                choices.DrawMarkers(g);
                var previous=g.Save();
                g.TranslateTransform(1790,661);
                choices.DrawFilterBar(g);
                g.Restore(previous);
                g.TranslateTransform(TraderPanel.LeftX,choices.TopY);
                choices.PaintVizier(g);
            }
            picture.Save(Path.Combine(output,"TraderOverlay.png"),System.Drawing.Imaging.ImageFormat.Png);
            CachePixels(picture);
            Require(TraderScroll(picture)==0&&ReadTraderInventory(picture,0).SequenceEqual(confirmed.Bids),
                "Visible overlay changed inventory readings");
            TraderTitle ignored=null;
            var again=ReadTraderView(picture,Point.Empty,ref ignored);
            Require(again!=null&&again.Rows.Select(q=>q with {Hovered=false}).SequenceEqual(
                confirmed.Rows.Select(q=>q with {Hovered=false})),"Visible overlay changed stock");
            cachedFrame=null;
            using(var g=Graphics.FromImage(picture)){
                choices.HandleClick(60,choices.FooterY);
                choices.HandleClick(160,choices.FooterY);
                g.TranslateTransform(TraderPanel.LeftX,choices.TopY);
                choices.PaintVizier(g);
            }
            picture.Save(Path.Combine(output,"TraderExtras.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        foreach(int dy in new[]{48,180,302,390,478,180,0}){
            using var source=new Bitmap(Path.Combine(data,"replay/train-6.bmp"));
            using var shifted=new Bitmap(source);
            using(var g=Graphics.FromImage(shifted)){
                g.SetClip(new Rectangle(1250,174,1240,1166));
                g.DrawImageUnscaled(source,0,-dy);
            }
            CachePixels(shifted);
            Require(TraderScroll(shifted)==dy,"Items header at "+dy);
            var read=ReadTraderInventory(shifted,dy);
            cachedFrame=null;
            Require(read.Count(q=>q.Section=="Items")==35,"Missing scrolled row "+dy);
            for(int i=0;i<2;i++)app.TraderFeedback(confirmed with {Bids=read,ScrollY=dy},Point.Empty);
            Require(ReferenceEquals(beforeHover,app.traderJournal.Saved),"Scroll changed stock, equipment or bag "+dy);
            Require(OverBid(tower,new Point(towerPoint.X,towerPoint.Y-dy),dy)==(480-dy>=174),"Equipment hover "+dy);
            var first=beforeHover.Inventory.First(q=>q.Section=="Items"&&q.Slot==1);
            Require(OverBid(first,new Point(1350,770-dy),dy),"Scrolled bag hover "+dy);
        }
        app.TraderFeedback(confirmed with {Bids=[],ScrollY=null},hover);
        Require(app.traderJournal.Display==beforeHover,"Obscured Items header cleared panel");
        Require(TraderJournal.Load(folder,out _).Length==1,"Scroll stored as empty bag");
        var afterSale=confirmed with {Bids=confirmed.Bids.Where(b=>b.Section!=tower.Section||b.Slot!=tower.Slot).ToArray()};
        app.TraderFeedback(afterSale,towerPoint);
        Require(app.traderJournal.Display==beforeHover,"Single frame blanked the visible list");
        app.TraderFeedback(afterSale,towerPoint);
        Require(app.traderJournal.Saved==beforeHover,"A persistent hover became a sale");
        app.TraderFeedback(afterSale,Point.Empty);
        Require(app.traderJournal.Display==beforeHover&&app.traderJournal.Saved==null,"Unconfirmed sale after hover");
        app.TraderFeedback(afterSale,Point.Empty);
        Require(app.traderJournal.Saved?.Inventory.Length==41,"Missing sale after unobstructed scans");
        var reducedStack=afterSale with {Bids=afterSale.Bids.Select(b=>b.Name=="Gold Key"?b with {Badge=4}:b).ToArray()};
        app.TraderFeedback(reducedStack,hover);
        app.TraderFeedback(reducedStack,hover);
        Require(app.traderJournal.Saved?.Inventory.Single(q=>q.Name=="Gold Key").Badge==4,"Stack change ignored under pointer");
        Console.WriteLine("PASS tooltip stability, sale confirmation, preserved selection, scroll and 12 docked rows");
        var round=saved.Where(x=>x.Seen.Hour==13&&x.Inventory.Length>0).Select(s=>s with {Source="Live"}).ToArray();
        var at=round.Max(x=>x.Seen).AddSeconds(1);
        var board=new BestQuotes();
        foreach(var snap in saved)board.Add(snap);
        Require(board.Rates.Rank("Louis")==null,"Replay used as personal rank");
        var roundFolder=Path.Combine(folder,"round");
        var journal=new TraderJournal(roundFolder);
        foreach(var snap in round){journal.Observe(snap);journal.Observe(snap);journal.Leave();}
        foreach(var snap in TraderJournal.Load(roundFolder,out _))board.Add(snap);
        var here=round.Single(x=>x.Vendor=="Eloise");
        var louis=round.Single(x=>x.Vendor=="Louis");
        var ranked=board.Rates.Compare(here,at);
        Require(ranked.Length==7&&ranked[0].Vendor=="Louis"&&ranked[1].Vendor=="Mr Sweet"&&
            ranked[0].Rank==4&&Math.Round(ranked[0].ExtraOver(ranked[^1]),1)==38.6,"Reputation after restart");
        var key=here.Inventory.Single(q=>q.Name=="Gold Key");
        Require(ranked[0].Bid(key)==3238&&key.Copper==2337,"Key comparison");
        var stockKey=louis.Stock.Single(q=>q.Name=="Gold Key");
        Require(board.Rates.Previous(louis,stockKey)==8887&&board.Rates.Previous(louis,stockKey with {Badge=1})==null,
            "Compare last matching stock cycle");
        Require(ranked[0].Band==2&&ranked[1].Band==2&&ranked[^1].Band==-2,"Relative offer icons");
        var bands=(from rank in Enumerable.Range(1,4) from roll in Enumerable.Range(80,41)
                   select new TraderRate("test",rank,roll,at)).OrderBy(t=>t.Rate).Select(t=>t.Band).ToArray();
        Require(bands.SequenceEqual(bands.Order())&&bands.Distinct().SequenceEqual(Enumerable.Range(-3,7)),"Seven ordered bands");
        Require(board.Rates.Compare(here,here.Restock.Value).Length==0,"Stale rate after reset");
        var atZero=here with {Restock=here.Seen};
        Require(board.Rates.Compare(atZero,at).Length==0&&
            board.Rates.Compare(atZero,at,visibleReset:true).SequenceEqual(
                ranked.Select(r=>r.Vendor==here.Vendor?r with {End=here.Seen}:r))&&
            board.Rates.Compare(atZero with {Inventory=[]},at,visibleReset:true).Length==0&&
            PilotReport(atZero,at)==null,"Only confirmed on-screen prices may survive a zero timer");
        var framePath=Path.Combine(data,"native-1610/s-193.bmp");
        var eloiseView=Capture(framePath);
        using var vizier=new TraderPanel();
        vizier.Prepare(eloiseView,0,.9f,here,board,app.traderFrame,null,at);
        vizier.HandleClick(120,115+Array.IndexOf(TraderPanel.SellRows(here,false,false),key)*26+8);
        void Render(string name){
            using var picture=new Bitmap(framePath);
            using(var g=Graphics.FromImage(picture)){
                g.ScaleTransform(.9f,.9f);
                vizier.DrawMarkers(g);
                var state=g.Save();
                g.TranslateTransform(1790,661);
                vizier.DrawFilterBar(g);
                g.Restore(state);
                g.TranslateTransform(TraderPanel.LeftX,vizier.TopY);
                vizier.PaintVizier(g);
            }
            picture.Save(Path.Combine(output,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        Render("Vizier");
        var remoteBoard=new BestQuotes();
        remoteBoard.Add(here);
        remoteBoard.Add(louis with {Restock=at.AddMinutes(-1),Seen=at.AddMinutes(-30)});
        var remoteRate=new PilotResult("Louis",4,at.AddMinutes(10).ToUnixTimeSeconds(),110,2,[],
            RollReceived:at.AddSeconds(-230));
        PilotResult[] estimates=[remoteRate];
        vizier.Prepare(eloiseView,0,.9f,here,remoteBoard,app.traderFrame,estimates,at);
        Require(vizier.RateSource=="Community estimate · synced 3m ago","Community rate age");
        Render("CommunityRate");
        using(var panel=new Bitmap(1151,388)){
            using(var g=Graphics.FromImage(panel))vizier.PaintVizier(g);
            panel.Save(Path.Combine(output,"RateSource.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        Require(!vizier.Prepare(eloiseView,0,.9f,here,remoteBoard,app.traderFrame,estimates,at.AddSeconds(1))&&
            vizier.Prepare(eloiseView,0,.9f,here,remoteBoard,app.traderFrame,estimates,at.AddSeconds(10))&&
            vizier.RateSource?.EndsWith("4m ago")==true,"Age should repaint only on change");
        vizier.Prepare(eloiseView,0,.9f,here,remoteBoard,app.traderFrame,estimates,here.Restock.Value);
        Require(vizier.RateSource==null,"Expired advice");
        vizier.Prepare(eloiseView,0,.9f,here,board,app.traderFrame,null,at);
        Require(vizier.RateSource==ranked[0].SourceLabel(at)&&vizier.RateSource.StartsWith("Your visit"),"Local source");
        Bid Fixed(string name,int price)=>new(name,price,2,at.AddMinutes(2),at,ItemId:name);
        var good=Fixed("Gold Key",4500);
        var orders=new[]{good,good with {Price=8000,Negotiable=true},good with {Price=9000,Side="sell"},
            Fixed("Opium Pipe",1500),Fixed("Burgundy Ragout",7200),Fixed("Hartwood",7300),
            Fixed("Silver Pocket",180000),Fixed("Bronze Key",770) with {Expires=at},
            Fixed("Ivory Tusk",1500) with {Captured=at.AddMinutes(-15)},Fixed("Silver Key",1800),
            Fixed("Drooler Jaw",190),Fixed("Ambergris",1000) with {Side="sell"}};
        var market=orders.GroupBy(o=>o.Name).ToDictionary(g=>g.Key,g=>g.ToList());
        vizier.Prepare(eloiseView,0,.9f,here,board,app.traderFrame,null,at,market);
        Require(vizier.PlayerCount==4&&vizier.SelectedOffer==good,"Only meaningful current fixed bids above best trader");
        Render("TradingPost");
        var marked=Capture(Path.Combine(output,"TradingPost.png"));
        Require(marked.Bids.SequenceEqual(eloiseView.Bids)&&marked.ScrollY==eloiseView.ScrollY,
            "Trading Post markers affected the 16:10 scanner: "+string.Join(",",eloiseView.Bids.Except(marked.Bids)));
        vizier.HandleClick(351,44);
        Require(vizier.SelectedName=="Burgundy Ragout","Higher player offers filter");
        vizier.HandleClick(120,150);
        Require(vizier.SelectedName=="Gold Key","Filtered order selection");
        Render("TradingPostFiltered");
        vizier.HandleClick(580,105);
        Require(vizier.SelectedName=="Hartwood","Sort by player bid");
        vizier.HandleClick(34,105);
        vizier.Prepare(eloiseView,0,.9f,here,board,app.traderFrame,null,at.AddSeconds(1));
        Require(vizier.PlayerCount==0&&vizier.SelectedOffer==null,"Market off retained offers");
        vizier.HandleClick(200,20);
        vizier.HandleClick(35,20);
        vizier.HandleClick(120,128);
        Require(vizier.SelectedName==TraderPanel.SellRows(here,false,false).OrderBy(q=>q.Name).First().Name,
            "Sell lost name sorting across a Buy round trip");
        vizier.HandleClick(565,vizier.FooterY);
        vizier.HandleClick(565,vizier.FooterY-98); // Restore slot order explicitly.
        vizier.HandleClick(120,128);
        Require(vizier.SelectedName=="Bag of Maratha","Filter stuck on empty market");
        vizier.HandleClick(120,206);
        Console.WriteLine("PASS player offers vs best trader, fixed quotes, expiry, equipment, filter and removal");
        vizier.HandleClick(595,44);
        Render("Arrows");
        vizier.HandleClick(590,20);
        vizier.HandleClick(530,106);
        Render("Compare");
        vizier.HandleClick(225,20);
        Require(vizier.TopY>=676,"Buy overlaps trader");
        Render("Buy");
        vizier.HandleClick(55,20);
        vizier.HandleClick(590,20);
        vizier.HandleClick(530,51);
        Require(vizier.TopY is >304 and <344,"Large list covers trader identity or timer");
        Render("Large");
        using(var large=new TraderPanel{Bounds=new Rectangle(-16000,-16000,600,400)}){
            large.Prepare(eloiseView,0,.9f,here,board,null,null,at);
            large.HandleClick(590,20);
            large.HandleClick(530,51);
            large.Show();
            app.traderPanel=large;
            app.traderJournal.Leave();
            var covered=Capture(Path.Combine(output,"Large.png"));
            Require(covered.Bids==null&&covered.Rows.SequenceEqual(eloiseView.Rows),"Large list scanned as new stock");
            large.Hide();
            large.Prepare(eloiseView,0,.9f,null,board,null,null,at);
            Require(large.TopY>=494,"Reopening with a large list covered the first scan");
            app.traderPanel=null;
        }
        vizier.HandleClick(225,20);
        Require(vizier.TopY>=676,"Large list didn't shrink for buy");
        vizier.HandleClick(630,20);
        Require(vizier.TopY==1234,"Hints mode");
        board.Rates.Add(louis with {Rank=1,Seen=at,Inventory=[]});
        board.Rates.Add(louis);
        var result=new PilotResult("Louis",4,at.AddMinutes(2).ToUnixTimeSeconds(),110,2,[]);
        Require(board.Rates.Rank("Louis")==1&&board.Rates.Compare(here,at,[result]).Length==6,"Stale personal rank");
        Require(board.Rates.Compare(here,at,[result with {Rank=1}]).Single(x=>x.Vendor=="Louis").Community,"Matching estimate");
        Console.WriteLine("PASS Vizier ranking, saved ranks, restock expiry and community estimates");
        app.CloseTrader();
        Directory.Delete(folder,true);
        Console.WriteLine($"History {saved.Length} snapshots, {saved.Sum(s=>s.Inventory.Length)} bids, {saved.Sum(s=>s.Stock.Length)} asks, {saved.Sum(s=>s.Stock.Count(q=>q.Name!=null))} named");
        Require(saved.Sum(s=>s.Inventory.Length)==1470 && saved.Sum(s=>s.Stock.Length)==237,"Import incomplete");
        UserData.SaveJson(Path.Combine(output,"recordings-20261225.json"),saved);
        using var form=TraderBook(saved,0);
        form.ShowInTaskbar=false;
        form.StartPosition=FormStartPosition.Manual;
        form.Location=new Point(-10000,-10000);
        form.Show();
        var table=form.Controls.OfType<ListView>().Single();
        Require(table.Items.Count==42,"Latest inventory");
        var filters=form.Controls.OfType<ComboBox>().OrderBy(x=>x.Left).ToArray();
        filters[2].SelectedIndex=2;
        Require(table.Items.Count==1470,"Inventory history");
        form.Controls.OfType<TextBox>().Single().Text="Gold Key";
        Require(table.Items.Count==35,"Key search");
        using var preview=new Bitmap(form.Width,form.Height);
        form.DrawToBitmap(preview,new Rectangle(Point.Empty,form.Size));
        preview.Save(Path.Combine(output,"TraderHistory.png"),System.Drawing.Imaging.ImageFormat.Png);
        filters[2].SelectedIndex=3;
        Require(table.Items.Count==1 && table.Items[0].SubItems[3].Text=="Louis","Highest matching bid");
        filters[2].SelectedIndex=2;
        form.Controls.OfType<TextBox>().Single().Clear();
        filters[0].SelectedIndex=1;
        Require(table.Items.Count==237,"Stock history");
        Require(table.Items.Cast<ListViewItem>().Count(r=>r.Text!="Unknown")==displayed,"History display coverage");
        Console.WriteLine("PASS history UI filters, inventory and stock");
        return 0;
    }
}
