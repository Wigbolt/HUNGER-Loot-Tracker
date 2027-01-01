// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Collections.Generic;

partial class Loot {
    // Optional native capture. The snip may omit the last two columns and
    // twelve bottom rows. Never scale the glyphs to fill the missing border.
    static void CheckCompactVendor1080(){
        string file=Environment.GetEnvironmentVariable("HUNGER_LOUIS_1080");
        if(string.IsNullOrEmpty(file))return;
        using var source=new Bitmap(file);
        var size=new Size(1920,1080);
        if(source.Size!=size && source.Size!=new Size(1918,1068))throw new Exception("Unexpected Louis fixture dimensions");
        var saved=(scale,viewLeft);
        try{
            scale=DisplayScale(size);
            viewLeft=0;
            using var display=new WideFrame(size,CaptureMode.Hub);
            display.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            using var app=new Loot{preparedDisplay=size,wideFrame=display};
            foreach(bool inventory in new[]{true,false})
            foreach(string mask in new[]{"none","voice","right","prices","first","timer","rank"}){
                using(var g=Graphics.FromImage(display.Image)){
                    g.Clear(Color.Black);
                    g.DrawImageUnscaled(source,0,0);
                    var cover=mask switch {
                        "voice"=>new Rectangle(20,379,177,128),
                        "right"=>new Rectangle(930,0,990,1080),
                        "prices"=>new Rectangle(60,340,170,24),
                        "first"=>new Rectangle(60,340,79,24),
                        "timer"=>new Rectangle(205,200,118,30),
                        "rank"=>new Rectangle(320,86,59,48),
                        _=>Rectangle.Empty
                    };
                    if(!cover.IsEmpty)g.FillRectangle(Brushes.Black,cover);
                }
                int origin=0;
                var view=app.TraderAt(0)?app.CaptureAlignedTrader(ref origin,inventory,Point.Empty):null;
                if(mask is "prices" or "rank"){
                    if(view!=null)throw new Exception("Invented Louis shop with hidden "+mask);
                }else if(mask=="first"){
                    if(view?.Rows is not [{Position:2,Copper:10413}])throw new Exception("Hidden price contaminated adjacent key");
                }else if(view?.Shop.Vendor!="Louis" || view.Shop.Rank!=3 ||
                    view.Shop.Remaining!=(mask=="timer"?null:TimeSpan.FromSeconds(2493)) ||
                    view.Rows is not [{Position:0,Name:"Bronze Key",Quantity:5,Copper:2291},
                                      {Position:2,Name:"Gold Key",Quantity:5,Copper:10413}] ||
                    view.Bids is {Length:>0} || view.ScrollY!=null)
                    throw new Exception($"Louis 1080p inventory={inventory} mask={mask}: {view?.Shop}");
            }
            Console.WriteLine("PASS 1080p Louis, both keys, timer, overlay and covered fields");
        }finally{(scale,viewLeft)=saved;}
    }


    static void CheckTraderCurrencies(){
        // Reduced chroma can turn copper into gold under a fixed red/green cutoff.
        using var tile=new Bitmap(16,16);
        var pixels=new TraderPixels(tile,0);
        void Check(int r,int g,int b,int expected){
            using(var canvas=Graphics.FromImage(tile))canvas.Clear(Color.FromArgb(r,g,b));
            int scale=pixels.ReadGroup(0,7,0).Scale;
            if(scale!=expected)throw new Exception($"Currency {r},{g},{b} produced {scale} instead of {expected}");
        }
        Check(184,169,134,1);
        Check(185,183,181,100);
        Check(201,198,150,10000);
        Check(200,192,154,0); // In between copper and gold.
        Check(118,106,82,0);  // Too dark to establish a denomination.
        Console.WriteLine("PASS compressed copper, silver, gold and ambiguous colours");
    }

    static void CheckTraderPricePrefix(){
        // Render the same two price glyphs for the shop and bag, fading just the tens.
        using var tile=new Bitmap(1200,480);
        var pixels=new TraderPixels(tile,0);
        var text=TraderText.Instance;
        var field=typeof(TraderText).GetField("digits",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var digits=(List<(int Digit,float[] Shape)>)field.GetValue(text);
        void Draw(int digit,int left,int peak){
            var a=digits.First(t=>t.Digit==digit).Shape;
            float max=a.Max();
            for(int i=0;i<a.Length;i++){
                int r=(int)Math.Round(34+(peak-34)*a[i]/max);
                tile.SetPixel(left+i%8,459+i/8,Color.FromArgb(r,r-15,Math.Max(0,r-50)));
            }
        }
        foreach(var (peak,expected) in new (int,int?)[]{(184,15),(95,15),(94,null),(0,5)}){
            using(var g=Graphics.FromImage(tile))g.Clear(Color.Black);
            if(peak>0)Draw(1,126,peak);
            Draw(5,134,184);
            var groups=pixels.Prices(1).Single().Groups;
            var ask=text.PriceAt(pixels,459,groups)??FallbackPrice(pixels,459,groups,true)
                ??text.PriceAt(pixels,459,groups,consensus:true);
            var bid=TraderBidPrice(pixels,text,81,344,106);
            if(ask!=expected || bid!=expected)
                throw new Exception($"Leading 1 peak {peak}: ask {ask}, bid {bid}, expected {expected}");
        }
        // A native 1 can have a three-column cap and a two-column stem.
        // Check the whole price, including the other two currency groups.
        void NarrowOne(int left,int green,int blue){
            for(int y=0;y<15;y++)
                for(int x=y<2?0:1;x<3;x++)
                    tile.SetPixel(left+x,459+y,Color.FromArgb(243,green,blue));
        }
        void Check(int? expected){
            var groups=pixels.Prices(1).Single().Groups;
            var ask=text.PriceAt(pixels,459,groups);
            var bid=TraderBidPrice(pixels,text,81,344,106);
            if(ask!=expected || bid!=expected)
                throw new Exception($"Narrow price: ask {ask}, bid {bid}, expected {expected}");
        }
        using(var g=Graphics.FromImage(tile))g.Clear(Color.Black);
        NarrowOne(109,240,143);
        Draw(5,128,220);
        for(int x=128;x<136;x++)for(int y=459;y<474;y++){
            int r=tile.GetPixel(x,y).R;
            tile.SetPixel(x,y,Color.FromArgb(r,r,r));
        }
        Draw(5,150,210);
        Draw(7,158,210);
        Check(10557);
        using(var g=Graphics.FromImage(tile))g.FillRectangle(Brushes.Black,109,459,3,2);
        Check(null);
        foreach(var (green,blue,unit) in new[]{(240,143,10000),(242,241,100),(200,140,1)}){
            using(var g=Graphics.FromImage(tile))g.Clear(Color.Black);
            NarrowOne(133,green,blue);
            Check(unit);
            Draw(1,123,94);
            Check(null);
        }
    }

    static void CheckTraderTransitions(){
        var now=DateTimeOffset.UnixEpoch;
        var end=now.AddMinutes(1);
        var shop=new TraderShop("Louis",4,TimeSpan.FromSeconds(60),[]);
        bool Matches(TraderShop current)=>SameTraderCycle(shop.Vendor,shop.Rank,end,current,now);
        if(!Matches(shop) || !Matches(shop with {Remaining=TimeSpan.FromSeconds(55)}) ||
            Matches(null) || Matches(shop with {Vendor="Reynauld"}) || Matches(shop with {Rank=3}) ||
            Matches(shop with {Remaining=null}) || Matches(shop with {Remaining=TimeSpan.Zero}) ||
            Matches(shop with {Remaining=TimeSpan.FromSeconds(66)}) ||
            SameTraderCycle(shop.Vendor,shop.Rank,end,shop with {Remaining=TimeSpan.FromSeconds(1)},end))
            throw new Exception("Trader cycle must be current and independently identified");

        var row=new TraderRow(2,"A",5,102,false);
        var saved=new TraderSnapshot(now,"Live","Louis",4,end,[],[new("Stock",3,"A",5,102)]);
        bool Same(TraderRow current)=>SameTraderStock(saved,new(shop,[current]));
        if(!Same(row) || Same(row with {Copper=101}) || Same(row with {Quantity=4}) ||
            Same(row with {Position=0}) || Same(row with {Name="B"}) || SameTraderStock(saved,new(shop,[])))
            throw new Exception("Cannot preserve a changed offer when the timer is missing");

        using(var panel=new TraderPanel()){
            var live=DateTimeOffset.Now;
            var first=new TraderView(shop,[row]);
            panel.Prepare(first,0,1,null,null,null,null,live);
            panel.HandleClick(220,15);
            var tab=panel.RememberBuy(500);
            if(tab==null || tab.Deadline!=1700 || !SameTraderCycle(tab.Vendor,tab.Rank,tab.End,shop,live) ||
                SameTraderCycle(tab.Vendor,tab.Rank,tab.End,shop with {Rank=1},live))
                throw new Exception("Lost Buy before the first confirmed inventory");
            using var fresh=new TraderPanel();
            fresh.Prepare(first,0,1,null,null,null,null,live);
            tab.Restore(fresh);
            if(fresh.TopY!=676)throw new Exception("Buy reverted to Sell across a missing frame");
            fresh.HandleClick(50,15);
            if(fresh.RememberBuy(650)!=null)throw new Exception("Sell must cancel Buy recovery");
        }
        using var tile=new Bitmap(32,32);
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            g.FillRectangle(Brushes.White,0,0,8,32);
        }
        if(!TraderHourglass(tile,0,0) || TraderProbeShape(tile))
            throw new Exception("Unrelated bright edge should not trigger a trader scan");
        Console.WriteLine("PASS trader cycle and false probe");
    }

    static void CheckPanelOffsets(){
        int checks=0;
        foreach(var size in new[]{new Size(1280,720),new Size(1366,768),new Size(1680,1050),
            new Size(1920,1080),new Size(2304,1440),new Size(2560,1440),new Size(3440,1440),new Size(3840,2160)}){
            float z=DisplayScale(size);
            using var display=new WideFrame(size,CaptureMode.Raid);
            foreach(var r in new[]{PanelRecognition.Inventory,PanelRecognition.Grid}){
                int left=r==PanelRecognition.Inventory?0:ViewLeft(size,z);
                foreach(int d in new[]{-8,-4,-2,-1,1,2,4,8})
                foreach(var shift in new[]{new Point(d,0),new Point(0,d),new Point(d,-d)}){
                    display.Select(CaptureMode.Raid);
                    using(var g=Graphics.FromImage(display.Image)){
                        g.FillRectangle(Brushes.Black,left+r.X*z-20,r.Y*z-20,36*z+40,36*z+40);
                        foreach(var (x,y) in new[]{(5,5),(17,5),(29,5),(17,17),(5,29)})
                            g.FillRectangle(Brushes.White,left+(r.X+x-4)*z+shift.X,(r.Y+y-4)*z+shift.Y,9*z,9*z);
                    }
                    var plan=display.PanelRegions();
                    if(plan?.Length!=5 || plan.Any(a=>!new Rectangle(Point.Empty,size).Contains(a)))
                        throw new Exception($"Missed shifted panel {size} {r} {shift}");
                    checks++;
                }
                using(var g=Graphics.FromImage(display.Image))g.Clear(Color.Black);
                display.Select(CaptureMode.Raid);
                if(display.PanelRegions()!=null || !display.Shift.IsEmpty)throw new Exception("Stale panel alignment");
            }
        }
        Console.WriteLine($"PASS {checks} shifted inventory and loot headers");
    }

    static void CheckSingleStockRim(){
        using var tile=new Bitmap(1200,650);
        TraderOffer[] last=[new(13,374)];
        using var rim=new Pen(Color.FromArgb(60,60,60));
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            g.DrawRectangle(rim,752,344,218,106);
            g.DrawLine(Pens.Silver,744,345,744,449);
        }
        // A tooltip hides all prices but the last. One bright icon tap
        // can pair with the adjacent slot rim eight pixels to the left.
        tile.SetPixel(962,357,Color.White);
        if(StockOffset(tile,last)!=0)throw new Exception("Single visible offer lost to icon");
        using(var g=Graphics.FromImage(tile))g.DrawLine(Pens.Silver,962,345,962,449);
        if(StockOffset(tile,last)!=null)throw new Exception("Competing shifted pair accepted");
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            g.DrawRectangle(rim,744,344,218,106);
        }
        if(StockOffset(tile,last)!=null)throw new Exception("Moving stock accepted");
    }

    static void CheckUhdStash(string variable,string vendor,int seconds,int[] stock,int[] prices){
        string path=Environment.GetEnvironmentVariable(variable);
        if(string.IsNullOrEmpty(path))return;
        using var source=new Bitmap(path);
        var size=new Size(3840,2160);
        if(source.Size!=size)throw new Exception("Expected native UHD stash");
        var saved=(scale,viewLeft,cachedFrame,scanPixels);
        try{
            scale=DisplayScale(size);
            viewLeft=0;
            using var display=new WideFrame(size,CaptureMode.Hub);
            using var app=new Loot{preparedDisplay=size,wideFrame=display};
            var bounds=new Rectangle(Point.Empty,size);
            display.Select(CaptureMode.Hub,[bounds]);
            using(var g=Graphics.FromImage(display.Image))g.DrawImage(source,bounds,bounds,GraphicsUnit.Pixel);
            int origin=0;
            if(!app.TraderAt(0) || app.CaptureAlignedTrader(ref origin,true,Point.Empty)?.Stash?.Slots.Length!=0)
                throw new Exception("Expected unconfirmed stash on first capture");
            var view=app.CaptureAlignedTrader(ref origin,true,Point.Empty);
            if(view?.Shop.Vendor!=vendor || view.Shop.Rank!=3 || view.Shop.Remaining!=TimeSpan.FromSeconds(seconds) ||
                !view.Rows.Select(r=>r.Copper??-1).SequenceEqual(stock))
                throw new Exception($"UHD {vendor} stock or timer");
            if(vendor=="Louis" && view.Rows[3] is not {Name:"Gold Key",Quantity:5})
                throw new Exception("Missing key offer");
            var page=view.Stash;
            if(page.Slots.Length!=55 || page.Items.Length!=36 || page.Slots.Any(q=>q.Badge is not >0) ||
               page.Slots.Single(q=>q.Name=="Convex Glass").Badge!=1 ||
               page.Slots.Any(q=>q.Slot is 2 or 42))
                throw new Exception($"UHD {vendor} stash grouping, quantity or ambiguous key");
            var frame=app.traderFrame;
            CachePixels(frame);
            var cells=ReadStashCells(frame,ReadStashGrid(frame),view.Shop.Font);
            var pixels=new TraderPixels(frame,0,view.Shop.Font);
            var actual=cells.Select(c=>TraderBidPrice(pixels,TraderText.Instance,c.Bounds.X,c.Bounds.Y,c.Bounds.Width)??0);
            if(!actual.SequenceEqual(prices) || page.Slots.Any(q=>cells.Single(c=>c.Slot==q.Slot).Bid?.Copper!=q.Copper))
                throw new Exception($"UHD {vendor} price mismatch");
            app.CloseTrader();
            Console.WriteLine($"PASS UHD {vendor}: {stock.Length} offers, 57 prices, 2 blank cells, 55 confirmed slots, 36 groups");
        }finally{(scale,viewLeft,cachedFrame,scanPixels)=saved;}
    }


    static void CheckShop4K(){
        var size=new Size(3840,2160);
        var saved=(scale,viewLeft,cachedFrame,scanPixels);
        try{
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var display=new WideFrame(size,CaptureMode.Hub);
            using var app=new Loot{preparedDisplay=size,wideFrame=display};
            // Exercise both positions even without a private game capture.
            foreach(int x in new[]{252,267}){
                using(var g=Graphics.FromImage(display.Image)){
                    g.Clear(Color.Black);
                    g.FillRectangle(Brushes.White,PhysicalBounds(new Rectangle(x,276,8,20),scale,Point.Empty));
                }
                if(!app.TraderAt(0))throw new Exception($"4K shop probe missed at {x}");
            }
            Console.WriteLine("PASS 4K standard and shifted shop probes");
            string file=Environment.GetEnvironmentVariable("HUNGER_SWEET_4K");
            if(string.IsNullOrEmpty(file)){app.CloseTrader();return;}
            using var source=new Bitmap(file);
            if(source.Size!=size)throw new Exception("Expected native 3840x2160 Mr Sweet");
            // Ignore screenshot DPI metadata and copy the original pixels.
            var bounds=new Rectangle(Point.Empty,size);
            using(var g=Graphics.FromImage(display.Image))g.DrawImage(source,bounds,bounds,GraphicsUnit.Pixel);
            if(!app.TraderAt(0))throw new Exception("Native 4K hourglass missed");
            display.Select(CaptureMode.Hub,[bounds]);
            foreach(bool inventory in new[]{false,true}){
                int origin=0;
                var view=app.CaptureAlignedTrader(ref origin,inventory,Point.Empty);
                if(view?.Shop.Vendor!="Mr Sweet" || view.Shop.Rank!=3 ||
                   view.Shop.Remaining!=TimeSpan.FromSeconds(1508) ||
                   !view.Rows.Select(r=>r.Copper).SequenceEqual(new int?[]{302,77,252,99,365,468,243,1355}))
                    throw new Exception($"Native 4K shop mismatch, inventory={inventory}");
                if(inventory && !view.Bids.Select(q=>q.Copper??-1).SequenceEqual(
                    new[]{1400,176,530,222,222,359,1169,1944,68882,798,874,583,4666,590,302}))
                    throw new Exception("UHD inventory, equipment or toolbelt price mismatch");
                using var panel=new TraderPanel();
                if(!panel.Prepare(view,origin,scale,null,null,app.traderFrame,null,DateTimeOffset.Now))
                    throw new Exception("4K panel did not prepare");
            }
            using(var g=Graphics.FromImage(display.Image))g.Clear(Color.Black);
            if(app.TraderAt(0) || app.CaptureTrader(0)!=null)throw new Exception("Stale native 4K shop");
            app.CloseTrader();
            Console.WriteLine("PASS native 4K Mr Sweet III, timer, 8 prices, both capture sizes and cleared screen");
        }finally{(scale,viewLeft,cachedFrame,scanPixels)=saved;}
    }

    // Keep generated inputs separate from the optional player recordings.
    internal static void CheckTraderOffline(){
        Init();
        CheckTraderCurrencies();
        CheckCompactVendor1080();
        CheckShop4K();
        CheckUhdStash("HUNGER_LOUIS_STASH_4K","Louis",598,[311,5,77,11988,1818],
            [10360,12677,1928,1928,1928,2160,2032,2610,1144,1360,510,522,
             4515,4515,4515,351,435,6464,843,467,234,685,280,280,
             4732,4732,9944,797,526,3182,3182,873,5966,5966,833,833,
             723,865,10208,334,776,776,776,776,776,776,0,8701,
             8701,2841,5221,5221,0,5221,5221,5221,5221,5096,5221]);
        CheckUhdStash("HUNGER_SWEET_STASH_4K","Mr Sweet",305,[302,77,252,99,365,468,243,1355],
            [9260,11331,1723,1723,1723,1931,1816,2333,1022,1215,456,467,
             4035,4035,4035,313,389,5777,753,418,209,612,250,250,
             4230,4230,8888,712,470,2844,2844,780,5333,5333,744,744,
             647,773,9124,299,693,693,693,693,693,693,0,7777,
             7777,2540,4666,4666,0,4666,4666,4666,4666,4555,4666]);
        LoadDigits();
        CheckTraderStashGrid();
        CheckTraderStashPanel();
        CheckTraderStashCells();
        CheckTraderStashMemory();
        CheckTraderStashRates();
        CheckTraderStashClips();
        CheckTraderFeedbackHover();
        CheckTraderPricePrefix();
        CheckTraderTransitions();
        CheckSingleStockRim();
        CheckSmallBagCutoff();
        CheckProfileResetGuard();
        CheckPanelOffsets();
    }

    // Same captured header, but the Items glyph either disagrees with the
    // horizontal correction or is missing. Compare against the original pixels.
    static void CheckTraderStretch(string root){
        var saved=(scale,viewLeft,cachedFrame,scanPixels);
        try{
            var size=new Size(1312,736);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var display=new WideFrame(size,CaptureMode.Hub);
            display.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            using var app=new Loot{preparedDisplay=size,wideFrame=display};
            using var original=new Bitmap(2560,1440){Tag=size};
            scanPixels=null;
            int failed=0;
            foreach(int second in new[]{18,6})
            foreach(bool inventory in new[]{false,true})
            foreach(string glyph in new[]{"offset","missing","centered"}){
                using var source=new Bitmap(Path.Combine(root,$"test-{second}.bmp"));
                using(var g=Graphics.FromImage(display.Image)){
                    g.DrawImage(source,new Rectangle(Point.Empty,size));
                    var area=new Rectangle(630,80,96,288);
                    if(glyph=="missing")g.FillRectangle(Brushes.Black,area);
                    if(glyph=="offset"){
                        g.SetClip(area);
                        g.DrawImage(source,new Rectangle(0,0,ViewWidth(scale),size.Height));
                    }
                }
                RawRegion raw;
                using(var g=Graphics.FromImage(original))
                    raw=app.CaptureRegion(g,0,0,inventory?2560:1820,inventory?1440:720,true,origin:Point.Empty);
                CachePixels(original);
                TraderTitle title=null;
                var prior=ReadTraderView(original,Point.Empty,ref title);
                var header=prior?.Shop??AlignedShop(original,0);
                if(header==null || header.Remaining!=null || (prior==null)!=(second==6))
                    throw new Exception($"Missing stretch precondition {second} {inventory} {glyph}");
                cachedFrame=null;
                var result=app.CaptureTrader(0,inventory,Point.Empty);
                bool Same(Rectangle area){
                    for(int y=area.Top;y<area.Bottom;y++){
                        int i=y*2560+area.Left;
                        if(!scanPixels.AsSpan(i,area.Width).SequenceEqual(app.traderPixels.AsSpan(i,area.Width)))return false;
                    }
                    return true;
                }
                // A valid original shop can still run its own right-hand inventory search.
                bool intact=Same(new(0,0,prior!=null?1240:inventory?2560:1820,inventory?1440:720));
                var dest=raw.Destination;
                dest.Width=raw.Tile.Width*2560f/size.Width;
                using(var g=Graphics.FromImage(original))Resample(g,raw.Tile,dest);
                CachePixels(original);
                var corrected=TraderText.Instance.Read(original,0);
                var shift=TraderScroll(original);
                if(corrected?.Remaining==null || corrected.Vendor!=header.Vendor || corrected.Rank!=header.Rank ||
                    shift.HasValue!=(glyph!="missing") || shift.HasValue && ItemsCentered(original,shift.Value)!=(glyph=="centered"))
                    throw new Exception($"Unexpected Items glyph {second} {inventory} {glyph} {shift}");
                if(glyph=="centered"){
                    if(result?.Shop.Remaining!=TimeSpan.FromSeconds(second==6?1467:974) ||
                        prior==null && !Same(TitleRegion(TraderSlot(12))) ||
                        prior!=null && !prior.Rows.SequenceEqual(result.Rows))
                        throw new Exception($"Stretched shop {second}, inventory={inventory}, timer={result?.Shop.Remaining}, title={Same(TitleRegion(TraderSlot(12)))}, stock={prior?.Rows.SequenceEqual(result?.Rows??[])}");
                    continue;
                }
                if(!intact || (prior==null?result!=null:result==null || result.Shop.Remaining!=null ||
                    !result.Rows.SequenceEqual(prior.Rows))){
                    failed++;
                    Console.WriteLine($"FAIL stretch {second} inventory={inventory} glyph={glyph} intact={intact} timer={result?.Shop.Remaining}");
                }
            }
            if(failed!=0)throw new Exception($"Accepted rejected stretch in {failed}/8 cases");
            Console.WriteLine("PASS 8 rejected stretches preserve stock, timer and original pixels, 4 accepted with coherent title crops");
        }finally{(scale,viewLeft,cachedFrame,scanPixels)=saved;}
    }

    public static int CheckTraders(string root,string preview,string titles){
        CheckTraderOffline();
        CheckTraderStretch(root);
        var counts=new Dictionary<int,string>{
            [6]="5 5 10 10 20 5 10",[18]="25 0 30",[24]="0 2 8 4 20 0",[41]="0 10 0 0 0 10 0 0",
            [51]="10 0 0 0",[63]="0 5 0 0",[74]="5 5 0 5 5 10 20 5",[84]="30 5 25 0 0 0",
            [108]="0 0 0 0 0 0",[127]="10 0 0 5 5 20 5 20",[137]="30 15 15 15",[150]="5 5 5 20 5 5",
            [164]="0 0 0 10 5 0",[176]="20 10 10 10",[190]="6 7 10 0",[201]="0 20 0 0 25 10",
            [213]="10 10 30 30 10 20 20",[223]="5 0",[105]="5 5 5 5 5 0"
        };
        TraderTitle title=null;
        int prices=0,badges=0,names=0;
        var samples=File.ReadAllLines(Path.Combine(root,"captures.csv")).Skip(1)
            .Select(line=>line.Split(',')).ToDictionary(f=>int.Parse(f[3]));
        void Check(string file,int second,int length){
            var f=samples[second];
            using var raw=new Bitmap(Path.Combine(root,file+".bmp"));
            using var frame=new Bitmap(raw);
            if(!TraderHourglass(frame,232,272))throw new Exception("Probe "+file);
            CachePixels(frame);
            var view=ReadTraderView(frame,Point.Empty,ref title);
            if(view==null || view.Shop.Vendor!=f[0] || view.Shop.Rank!=int.Parse(f[1]) ||
                view.Shop.Remaining==null || view.Rows.Length!=length)throw new Exception("Shop "+file);
            for(int i=0;i<length;i++){
                var row=view.Rows[i];
                if(row.Position!=int.Parse(f[4].Split(' ')[i]) || row.Copper!=int.Parse(f[5].Split(' ')[i]) ||
                    (row.Quantity??0)!=int.Parse(counts[second].Split(' ')[i]))throw new Exception(file+" "+row);
                prices++;
                if(row.Quantity.HasValue)badges++;
                if(row.Name!=null)names++;
            }
            if(file=="test-201"){
                // A silver 1 under the vacant last cell lines up with the real
                // offers, including wide weapons. It must not reach the journal.
                int x=TraderPixels.Center(18)-1,y=TraderPixels.Baseline(18);
                for(int j=0;j<15;j++)
                    for(int i=j<2?0:1;i<3;i++)frame.SetPixel(x+i,y+j,Color.FromArgb(243,242,241));
                void ExpectUnchanged(){
                    CachePixels(frame);
                    var next=ReadTraderView(frame,Point.Empty,ref title);
                    if(next==null || !next.Shop.Offers.SequenceEqual(view.Shop.Offers) ||
                       !next.Rows.SequenceEqual(view.Rows))
                        throw new Exception($"Loose price changed Voyant stock: {length} -> {next?.Rows.Length}");
                }
                ExpectUnchanged();
                // A tooltip can also put contours above the price, without a slot rim.
                using var card=new Bitmap(Path.Combine(root,"repeat-37.bmp"));
                var line=TitleRegion(TraderSlot(4));
                using(var g=Graphics.FromImage(frame))
                    g.DrawImage(card,new Rectangle(x-50,372,100,line.Height),line.X,line.Y,100,line.Height,GraphicsUnit.Pixel);
                ExpectUnchanged();
            }
            if(file=="test-6"){
                Console.WriteLine(string.Join(", ",view.Rows.Select(r=>r.Name+" x"+r.Quantity)));
                using(var g=Graphics.FromImage(frame)){
                    int h=TraderPanel.PanelHeight(view.Rows.Length);
                    TraderPanel.Draw(g,view,new Rectangle(80,1290-h,996,h));
                }
                frame.Save(preview,ImageFormat.Png);
            }
            if(file=="repeat-37"){
                var pointer=new Point(356,396);
                ReadTraderView(frame,pointer,ref title);
                Console.WriteLine("OCR "+title?.Work.GetAwaiter().GetResult());
                var hovered=ReadTraderView(frame,pointer,ref title).Rows.Single(r=>r.Hovered);
                Console.WriteLine("Hover "+hovered);
                if(hovered.Name!="Lead Discovered Near Jacques Bridge")throw new Exception("Missive title");
            }
            cachedFrame=null;
        }
        foreach(var second in samples.Keys)Check("test-"+second,second,counts[second].Split(' ').Length);
        Console.WriteLine($"PASS {samples.Count} shops, {prices} prices, {badges} quantities, {names} icon suggestions");
        foreach(var (time,source,visible) in new[]{(8,63,2),(22,84,6),(37,51,3),(51,41,6),(68,18,3),(74,24,6),(93,6,7)})
            Check("repeat-"+time,source,visible);
        foreach(var file in Directory.GetFiles(root,"negative-*.bmp")){
            using var frame=new Bitmap(file);
            if(ReadTraderView(frame,Point.Empty,ref title)!=null || title!=null)throw new Exception("False positive "+file);
        }
        Console.WriteLine($"PASS {prices} total prices, {badges} explicit quantities, negatives rejected");
        if(titles!=null){
            int exact=0;
            foreach(var (time,pos,name) in new (string,int,string)[]{
                ("7",4,"Cloves For Oil"),("5",6,"Gathering Garlic"),("23",6,"Lavender For Elodie"),
                ("39",2,"Copper in the Sombre Forest Region"),("37",4,"Lead Discovered Near Jacques Bridge"),
                ("35",6,"A Miner’s Guide to Lead: Sombre Forest"),("109",0,"Ascensio - Longsword"),
                ("110",2,"Partisan - Spear"),("111.5",4,"Honoured Agreement - Brown Betty"),
                ("112.3",6,"Fire of Saint George - Brown Betty"),("114",8,"Sister of the Seventh Depth - Marie"),
                ("115",10,"Austerlitz - Mace"),("189",6,"Outfitter Recipe - Leather Barrel Bag")
            }){
                using var raw=new Bitmap(Path.Combine(titles,time+".bmp"));
                using var frame=new Bitmap(raw);
                CachePixels(frame);
                var slot=TraderSlot(pos);
                var pointer=new Point(slot.X+53,slot.Y+53);
                ReadTraderView(frame,pointer,ref title);
                string read=title?.Work.GetAwaiter().GetResult();
                var row=ReadTraderView(frame,pointer,ref title)?.Rows.SingleOrDefault(r=>r.Hovered);
                Console.WriteLine($"{time}  {row?.Name??"—"}  ({read})");
                if(row?.Name!=null && TitleKey(name)!=TitleKey(row.Name))throw new Exception("Wrong title "+time);
                if(row?.Name!=null)exact++;
                cachedFrame=null;
            }
            Console.WriteLine($"Title OCR {exact}/13");
            if(exact!=13)throw new Exception("Incomplete tooltip recognition");
        }
        using var app=new Loot();
        // A single set of known traders across UI scales. Count missing prices
        // separately, but reject incorrect amounts and identities at every size.
        foreach(int height in new[]{720,768,900,960,1024,1080,1152,1200,1224,1296,1440,1536}){
            var size=new Size((int)Math.Round(height*16.0/9),height);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var display=new WideFrame(size,CaptureMode.Hub);
            display.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,size)});
            app.preparedDisplay=size;
            app.wideFrame=display;
            int matched=0,expected=0,bids=0,available=0;
            foreach(var (second,fields) in samples){
                using var original=new Bitmap(Path.Combine(root,$"test-{second}.bmp"));
                using var normalized=new Bitmap(original);
                scale=1;
                CachePixels(normalized);
                var reference=ReadTraderShop(normalized);
                var bag=ReadTraderInventory(normalized,TraderScroll(normalized)??0);
                cachedFrame=null;
                scale=DisplayScale(size);
                using(var g=Graphics.FromImage(display.Image))g.DrawImage(original,new Rectangle(Point.Empty,size));
                var seen=app.TraderAt(0)?app.CaptureTrader(0,true):null;
                if(seen?.Shop.Vendor!=fields[0] || seen.Shop.Rank!=int.Parse(fields[1]) ||
                    seen.Shop.Remaining!=reference.Remaining || seen.Shop.Offers.Except(reference.Offers).Any())
                    throw new Exception($"Scaled trader or price mismatch {height}p {fields[0]}");
                matched+=seen.Shop.Offers.Length;
                expected+=reference.Offers.Length;
                if(second==24 && height is 720 or 1080 && seen.Rows.Single(q=>q.Position==6).Quantity!=4)
                    throw new Exception($"Scaled bag capacity missing at {height}p");
                if(height is 720 or 768 && second is 24 or 63 or 190){
                    int? Stock(int pos)=>seen.Rows.Single(q=>q.Position==pos).Quantity;
                    if(second==24 && (Stock(0)!=null || Stock(2)!=2) ||
                       second==63 && Stock(2)!=5 ||
                       second==190 && (Stock(0)!=6 || Stock(2)!=7 || Stock(4)!=10))
                        throw new Exception($"Scaled stock badge mismatch {height}p {fields[0]}");
                }
                if(second==6 && height is 720 or 768 or 900){
                    // This bag has a grid beside the digit. The ammo has a
                    // two-digit stack and the cuirass has no counter at all.
                    int? Badge(string section,int slot)=>seen.Bids.Single(b=>b.Section==section && b.Slot==slot).Badge;
                    if(Badge("Equipment",2)!=7 || Badge("Items",28)!=8 ||
                       Badge("Items",12)!=3 || Badge("Items",15)!=20 || Badge("Items",26)!=null)
                        throw new Exception($"Scaled badge mismatch {height}p, purse {Badge("Equipment",2)}, box {Badge("Items",28)}, tongs {Badge("Items",12)}");
                }
                available+=bag.Count(q=>q.Copper.HasValue);
                foreach(var q in seen.Bids){
                    var originalBid=bag.Single(o=>o.Section==q.Section && o.Slot==q.Slot);
                    if(q.Name!=originalBid.Name || q.Copper.HasValue && q.Copper!=originalBid.Copper ||
                        q.Badge.HasValue && q.Badge!=originalBid.Badge)
                        throw new Exception($"Scaled inventory mismatch {height}p {fields[0]} {q} vs {originalBid}");
                    if(q.Copper.HasValue)bids++;
                }
            }
            if(matched!=expected || available==0 ||
                bids*100<available*(height==720?94:height==768?98:100))
                throw new Exception($"Scaled prices {height}p {matched}/{expected}, bids {bids}/{available}");
            Console.WriteLine($"PASS simulated {height}p, {samples.Count} shops and timers, {matched}/{expected} prices, {bids}/{available} bids");
            app.wideFrame=null;
        }
        using var louis=new Bitmap(Path.Combine(root,"test-6.bmp"));
        // A two-pixel margin puts both hourglass probes inside the same icon.
        // Keep the content at its original aspect when centering the game view.
        {
            var size=new Size(1312,736);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var display=new WideFrame(size,CaptureMode.Hub);
            display.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            app.preparedDisplay=size;
            app.wideFrame=display;
            int timed=0,centeredPrices=0;
            // Seconds transcribed from the original screenshots, keyed by capture time.
            var timers=new Dictionary<int,int>{
                [6]=1467,[18]=974,[24]=2350,[41]=2092,[51]=2323,[63]=2369,[74]=918,
                [84]=489,[108]=439844,[127]=2665,[137]=3495,[150]=1983,[164]=648,
                [176]=936,[190]=2722,[201]=2351,[213]=239,[223]=1729,[105]=1922
            };
            foreach(var (second,fields) in samples){
                using var original=new Bitmap(Path.Combine(root,$"test-{second}.bmp"));
                using(var g=Graphics.FromImage(display.Image))
                    g.DrawImage(original,new Rectangle(viewLeft,0,ViewWidth(scale),size.Height));
                int origin=app.TraderAt(0)?0:viewLeft;
                var seen=app.CaptureAlignedTrader(ref origin,true,Point.Empty);
                if(seen?.Shop.Vendor!=fields[0] || seen.Shop.Rank!=int.Parse(fields[1]))
                    throw new Exception($"Centered shop mismatch {fields[0]}");
                var wanted=fields[4].Split(' ').Select(int.Parse).Zip(fields[5].Split(' ').Select(int.Parse))
                    .ToDictionary(p=>p.First,p=>p.Second);
                if(seen.Shop.Offers.Any(q=>!wanted.TryGetValue(q.Position,out var price)||price!=q.Copper))
                    throw new Exception($"Centered shop price mismatch {fields[0]}");
                centeredPrices+=seen.Shop.Offers.Length;
                if(seen.Shop.Remaining!=null)timed++;

                // Same screen dimensions, but now the content fills the entire width.
                using(var g=Graphics.FromImage(display.Image))g.DrawImage(original,new Rectangle(Point.Empty,size));
                origin=app.TraderAt(0)?0:viewLeft;
                var full=app.TraderAt(origin)?app.CaptureAlignedTrader(ref origin,false,Point.Empty)?.Shop:null;
                if(full?.Vendor!=fields[0] || full.Rank!=int.Parse(fields[1]) ||
                    full.Remaining!=TimeSpan.FromSeconds(timers[second]) || full.Offers.Length!=wanted.Count ||
                    full.Offers.Any(q=>!wanted.TryGetValue(q.Position,out var price)||price!=q.Copper))
                    throw new Exception($"Stretched shop, timer or price mismatch {fields[0]}");
                using(var g=Graphics.FromImage(display.Image))g.Clear(Color.Black);
            }
            foreach(var file in Directory.GetFiles(root,"negative-*.bmp")){
                using var original=new Bitmap(file);
                using(var g=Graphics.FromImage(display.Image))g.DrawImage(original,new Rectangle(Point.Empty,size));
                int origin=app.TraderAt(0)?0:viewLeft;
                if(app.TraderAt(origin) && app.CaptureAlignedTrader(ref origin,false,Point.Empty)!=null)
                    throw new Exception($"Stretched false positive {file}");
            }
            Console.WriteLine($"PASS stretched grid, {samples.Count} shops, exact timers and prices, negatives rejected");
            app.wideFrame=null;
            if(timed<18 || centeredPrices<99)throw new Exception($"Centered coverage {timed} timers, {centeredPrices} prices");
            Console.WriteLine($"PASS centered grid, {samples.Count} shops, {timed} timers, {centeredPrices} prices");
        }
        // A narrow black border used to put the Silver Key in the Gold Key bucket.
        {
            var size=new Size(1928,1080);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var display=new WideFrame(size,CaptureMode.Hub);
            display.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            app.preparedDisplay=size;
            using(var g=Graphics.FromImage(display.Image)){
                g.Clear(Color.Black);
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(louis,new Rectangle(4,0,1920,1080),0,0,louis.Width,louis.Height,GraphicsUnit.Pixel);
            }
            app.wideFrame=display;
            int origin=app.TraderAt(0)?0:viewLeft;
            var key=app.CaptureAlignedTrader(ref origin,true,Point.Empty)?.Rows.FirstOrDefault();
            app.wideFrame=null;
            if(key is not {Name:"Silver Key",Quantity:5,Copper:5287})
                throw new Exception($"Bordered shop key mismatch {key}");
            Console.WriteLine("PASS bordered shop Silver Key x5");
        }
        {
            var size=new Size(2580,1440);
            scale=DisplayScale(size);
            viewLeft=ViewLeft(size,scale);
            using var display=new WideFrame(size,CaptureMode.Hub);
            display.Select(CaptureMode.Hub,[new Rectangle(Point.Empty,size)]);
            app.preparedDisplay=size;
            app.wideFrame=display;
            foreach(int dx in new[]{-2,-1,-1,0,1,2,0}){
                using(var g=Graphics.FromImage(display.Image)){
                    g.Clear(Color.Black);
                    g.DrawImageUnscaled(louis,viewLeft+dx,0);
                }
                int origin=app.TraderAt(0)?0:viewLeft;
                var shop=app.CaptureAlignedTrader(ref origin,true,Point.Empty);
                if(shop?.Shop.Vendor!="Louis" || origin+shop.InventoryOffset!=viewLeft+dx ||
                    shop.Bids.Count(b=>b.Section=="Items"&&b.Copper>0)!=35)
                    throw new Exception($"Bag alignment {dx}, offset {shop?.InventoryOffset}, origin {origin}");
            }
            app.wideFrame=null;
            Console.WriteLine("PASS left and right bag alignment, cache and return to center");
        }
        viewLeft=0;
        foreach(int height in new[]{1080,1440,2160}){
            var size=new Size(height*16/9,height);
            scale=DisplayScale(size);
            app.preparedDisplay=size;
            using var wide=new WideFrame(size,CaptureMode.Hub);
            wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,size)});
            using(var g=Graphics.FromImage(wide.Image))g.DrawImage(louis,new Rectangle(Point.Empty,size));
            app.wideFrame=wide;
            var scan=app.TraderAt(0)?app.CaptureTrader(0,true):null;
            if(scan?.Bids.Single(q=>q.Section=="Items" && q.Slot==29).Badge!=6 ||
                scan.Bids.Single(q=>q.Section=="Items" && q.Slot==30).Badge!=4)
                throw new Exception($"Scaled inventory bag capacity missing at {height}p");
            Console.WriteLine($"Capture {height}p: {scan?.Shop.Vendor} {string.Join(", ",scan?.Rows.Select(r=>r.Quantity+":"+r.Copper)??Array.Empty<string>())}");
            if(height==1440 && (scan?.Shop.Vendor!="Louis" || scan.Rows.Length!=7 ||
                !scan.Rows.Select(r=>r.Quantity??0).SequenceEqual(counts[6].Split(' ').Select(int.Parse))))
                throw new Exception("Normalized shop capture failed");
            using(var g=Graphics.FromImage(wide.Image))g.Clear(Color.Black);
            if(app.TraderAt(0) || app.CaptureTrader(0)!=null)throw new Exception("Stale shop");
            app.wideFrame=null;
        }
        // Native 2304x1440 capture sampled at 2 fps, zero-based s-000.bmp etc.
        if(Environment.GetEnvironmentVariable("TRADER_2304_FRAMES") is string folder){
            var size=new Size(2304,1440);
            scale=DisplayScale(size);
            using var wide=new WideFrame(size,CaptureMode.Hub);
            wide.Select(CaptureMode.Hub,new[]{new Rectangle(Point.Empty,size)});
            app.preparedDisplay=size;
            app.wideFrame=wide;
            foreach(var (id,vendor,rank,seconds,items) in new (int,string,int,int,string)[]{
                (17,"Louis",4,624,"0:10957:5 2:2027:5 4:5814:5"),
                (52,"Jean Fondeur",3,1325,"0:212:10 3:1454:0 6:77:10 9:2124:0 13:2453:0 21:1161:0"),
                (69,"Filthy François",1,1557,"0:130:0 2:145:0 4:255:0 6:225:3"),
                (105,"Reynauld",3,160,"1:5495:0 4:14:30 6:153:5 9:4865:0 13:765:0 16:77:5 20:36:20 23:594:0"),
                (131,"Mr Sweet",2,926,"0:52:5 2:556:0 4:271:5 6:1264:5 8:247:0 10:637:0"),
                (164,"Piro",3,1509,"0:14:30 3:477:0 7:473:0"),
                (193,"Eloise",3,55,"0:108:0 2:914:5 4:18:20 6:153:5 8:203:5 10:3173:5 12:32:5 14:243:0"),
                (117,null,0,0,null),(121,null,0,0,null),(150,null,0,0,null),(154,null,0,0,null)
            }){
                using var raw=new Bitmap(Path.Combine(folder,$"s-{id:000}.bmp"));
                if(raw.Size!=size)throw new Exception("Unexpected capture dimensions");
                using(var g=Graphics.FromImage(wide.Image))g.DrawImageUnscaled(raw,0,0);
                var scan=app.TraderAt(0)?app.CaptureTrader(0):null;
                if(scan?.Shop.Vendor!=vendor)throw new Exception("Wrong trader at "+id);
                if(scan==null)continue;
                var actual=string.Join(" ",scan.Rows.Select(r=>$"{r.Position}:{r.Copper}:{r.Quantity??0}"));
                if(scan.Shop.Rank!=rank || scan.Shop.Remaining!=TimeSpan.FromSeconds(seconds) || actual!=items)
                    throw new Exception($"2304x1440 frame {id} {scan.Shop} {actual}");
                if(id==17){
                    // Change only the name in this normalized recording. The timer
                    // and the price rows must keep the original compact spacing.
                    using var mixed=new Bitmap(app.traderFrame);
                    var box=new Rectangle(36,127,375,30);
                    foreach(int other in new[]{63,24}){
                        using var otherShop=new Bitmap(Path.Combine(root,$"test-{other}.bmp"));
                        using(var g=Graphics.FromImage(mixed))g.DrawImage(otherShop,box,box,GraphicsUnit.Pixel);
                        CachePixels(mixed);
                        var read=ReadTraderShop(mixed);
                        if(read?.Vendor!=samples[other][0] || read.Font!=TraderFont.Compact ||
                            read.Remaining!=scan.Shop.Remaining || !read.Offers.SequenceEqual(scan.Shop.Offers))
                            throw new Exception("Heading changed timer or stock "+other);
                    }
                    using(var g=Graphics.FromImage(mixed))g.FillRectangle(Brushes.Black,274,275,175,27);
                    CachePixels(mixed);
                    if(ReadTraderShop(mixed) is not {Remaining:null})throw new Exception("Invented missing timer");
                    using(var g=Graphics.FromImage(mixed))g.FillRectangle(Brushes.Black,box);
                    CachePixels(mixed);
                    if(ReadTraderShop(mixed)!=null)throw new Exception("Invented missing vendor");
                    cachedFrame=null;
                    Console.WriteLine("PASS mixed headings, missing timer and missing vendor");
                }
            }
            app.wideFrame=null;
            Console.WriteLine("PASS 2304x1440: 7 vendors, 38 offers, 4 negatives");
        }
        app.CloseTrader();
        return 0;
    }
}
