// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using static MarketRules;
using System.Drawing;
using System.IO;

partial class Loot {
    static void CheckTradeContext(){
        using var app=new Loot{autoStart=false,inContainer=true,panelMode="grid"};
        using var layer=app.prices;
        using var hint=app.hover;
        if(layer.Visible || !app.TradeContext)throw new Exception("F7 lost after emptying left container");
        app.panelMode="pouch";
        if(!app.TradeContext)throw new Exception("F7 lost in split inventory");
        app.lostFrames=1;
        if(app.TradeContext)throw new Exception("F7 survived panel loss");
        app.inContainer=false;
        app.inventoryOpen=true;
        if(!app.TradeContext)throw new Exception("F7 lost in Tab inventory");
        app.inventoryOpen=false;
        if(app.TradeContext)throw new Exception("F7 active in gameplay");
        Console.WriteLine("PASS F7 empty container, right inventory, Tab and panel loss");
    }
    // Opt-in only. Exercise the same anonymous request and JSON path as the launcher.
    public static int CheckMarketLive(){
        using var http=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false}){
            Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=1_000_000};
        var bids=MarketClient.Download(http,default).GetAwaiter().GetResult();
        Init();
        int offers=0,matches=0,premiums=0;
        foreach(var pair in bids){
            var product=products.Find(p=>p.name==pair.Key);
            var (best,count)=BestBid(pair.Value,product?.UnitPrice??0,DateTimeOffset.UtcNow);
            foreach(var bid in pair.Value)offers+=bid.Count;
            if(product==null)continue;
            matches++;
            if(best==null || product.UnitPrice<=0)continue;
            premiums++;
            if(Environment.GetEnvironmentVariable("BUDDY_PREVIEW") is string folder &&
               pair.Key is "Undercroft Key" or "Heavy Ammunition"){
                using var image=new Bitmap(552,60);
                using(var g=Graphics.FromImage(image))
                    DrawBid(g,new(0,0,552,60),best,count,product.UnitPrice,true);
                image.Save(Path.Combine(folder,pair.Key.Replace(" ","-")+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        if(Environment.GetEnvironmentVariable("BUDDY_PREVIEW") is string dir){
            using var owner=new PreviewLauncher();
            owner.marketSnapshot=bids;
            foreach(var name in bids.Keys)if(PreviewBytes(name)==null)Console.WriteLine("Missing icon: "+name);
            using var popup=new RecipeBook(null,trade:new TradePanel(owner,"Undercroft Key",true));
            popup.Opacity=0;
            popup.TopMost=false;
            popup.Show();
            if(!popup.marketView.Visible || popup.marketView.Bounds!=popup.ClientRectangle)
                throw new Exception("Market panel did not fill F7 overlay");
            using var bmp=new Bitmap(popup.Width,popup.Height);
            popup.DrawToBitmap(bmp,popup.ClientRectangle);
            bmp.Save(Path.Combine(dir,"Trading-F7.png"));
            popup.marketView.AllItems();
            popup.DrawToBitmap(bmp,popup.ClientRectangle);
            bmp.Save(Path.Combine(dir,"Trading-All.png"));
            popup.Close();
            foreach(string item in new[]{"Heavy Ammunition","Jacques Folly Key","Artificer Recipe - Ceramic Armour Plate","Frey - War Axe"}){
                using var test=new TradePanel(owner,item,true){Size=bmp.Size};
                test.DrawToBitmap(bmp,test.ClientRectangle);
                bmp.Save(Path.Combine(dir,item+"-F7.png"));
                if(item=="Heavy Ammunition" && test.Preview300()){
                    test.DrawToBitmap(bmp,test.ClientRectangle);
                    bmp.Save(Path.Combine(dir,"Heavy-300.png"));
                }
            }
            owner.Opacity=0;
            owner.ShowInTaskbar=false;
            owner.Show();
            owner.ClientSize=new Size(1250,856);
            owner.SelectPage(3);
            using(var full=new Bitmap(1250,856)){
                using var screen=Graphics.FromImage(full);
                owner.PaintHome(screen);
                foreach(System.Windows.Forms.Control c in owner.Controls){
                    if(!c.Visible)continue;
                    using var part=new Bitmap(c.Width,c.Height);
                    c.DrawToBitmap(part,c.ClientRectangle);
                    screen.DrawImageUnscaled(part,c.Location);
                }
                full.Save(Path.Combine(dir,"Trading-Launcher.png"));
            }
            using var panel=new TradePanel(owner,null,false);
            foreach(int width in new[]{600,950}){
                panel.Size=new Size(width,width==600?526:760);
                using var render=new Bitmap(width,panel.Height);
                panel.DrawToBitmap(render,panel.ClientRectangle);
                render.Save(Path.Combine(dir,"Trading-"+width+".png"));
            }
        }
        if(offers==0 || matches==0)throw new Exception("No matching market orders");
        Console.WriteLine($"PASS public feed: {offers} offers, {bids.Count} items, {matches} catalogue matches, {premiums} premiums");
        return 0;
    }
    sealed partial class BuddyPanel {
        public void CheckShortcutClicks(){
            int clicked=0;
            ActivateKey=id=>clicked=id;
            var foreground=GetForegroundWindow();
            SetShortcuts(true,true,true,true,null,false,questKey:true);
            Bounds=new Rectangle(System.Windows.Forms.SystemInformation.VirtualScreen.Left-1600,0,ShortcutWidth,54);
            Show();
            void Mouse(int message,int x)=>AtlasTestMessage(target.Handle,message,
                message==0x201?(IntPtr)1:IntPtr.Zero,(IntPtr)((23<<16)+(int)(x*Zoom)));
            // Windows can constrain a top-level test form to the runner's desktop.
            // Send design-space clicks at the same scale as the rendered captions.
            foreach(int requested in new[]{ShortcutWidth,1024}){
                Width=requested;
                SyncTarget();
                if(target.Bounds!=RectangleToScreen(KeyArea) || GetForegroundWindow()!=foreground)
                    throw new Exception("Stash hit area moved or stole focus");
                foreach(var (x,id) in new[]{(30,RecipeKeyId),(84,RecipeKeyId),(154,TradeKeyId),(208,TradeKeyId),
                    (278,StorageKeyId),(332,StorageKeyId),(402,QuestKeyId),(456,QuestKeyId)}){
                    clicked=0;
                    Mouse(0x201,x);Mouse(0x202,x);
                    if(clicked!=id)throw new Exception($"Stash click at {x} got {clicked} expected {id}");
                }
            }
            clicked=0;
            Mouse(0x201,30);Mouse(0x202,250);
            Mouse(0x204,30);Mouse(0x205,30);
            Mouse(0x201,30);Hide();
            if(clicked!=0 || target.Visible || target.Capture)throw new Exception("Stale stash click");
            Show();
            SyncTarget();
            Mouse(0x201,30);
            SetShortcuts(false,true,true,true,null,false);
            SyncTarget();
            Mouse(0x202,30);
            if(clicked!=0 || !target.Visible)throw new Exception("Layout changed during press");
            SetShortcuts(false,false,false,true,null,false,questKey:false);
            SyncTarget();
            Mouse(0x201,60);Mouse(0x202,60);
            if(clicked!=QuestKeyId)throw new Exception("Unavailable F4 blocked the Quests button");
            SetShortcuts(false,false,false,true,null,false);
            SyncTarget();
            if(target.Visible)throw new Exception("Empty bar takes input");
            Hide();
            foreach(int height in new[]{18,27,40,54,81})
            for(int mask=0;mask<16;mask++){
                SetShortcuts((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,true,null,false,questKey:(mask&8)!=0?true:null);
                Size=new Size((int)Math.Round(ShortcutWidth*height/54d),height);
                float z=Math.Min(height/54f,Width/(float)ShortcutWidth);
                int x=160;
                if(HitKey(new Point(5,5))!=0)throw new Exception("Clickable logo");
                foreach(var (flag,id) in new[]{(1,RecipeKeyId),(2,TradeKeyId),(4,StorageKeyId),(8,QuestKeyId)}){
                    if((mask&flag)==0)continue;
                    if(HitKey(new Point((int)((x+24)*z),5))!=id || HitKey(new Point((int)((x+90)*z),5))!=id)
                        throw new Exception("Shortcut layout "+mask);
                    x+=124;
                }
                if(HitKey(new Point((int)((x+20)*z),5))!=0)throw new Exception("Clickable stash value");
            }
            Console.WriteLine("PASS stash key and caption clicks, F4 fallback, cancellation, focus and 80 scaled layouts");
        }
    }
    public static void CheckClicks(){
        using var bar=new BuddyPanel();
        bar.CheckShortcutClicks();
        using var app=new Loot{scanning=true,questShortcut=true};
        app.OpenShortcut(QuestKeyId);
        if(app.pendingShortcut==null)throw new Exception("F4 lost during capture");
        app.questShortcut=false; // No OS key was registered by this fixture.
        app.CloseBuddyTools();
        if(app.pendingShortcut!=null)throw new Exception("F4 survived focus loss");
    }
    static void CheckBuddyTools(){
        CheckClicks();
        var now=DateTimeOffset.UtcNow;
        foreach(var (key,x,y,expected) in new[]{("BUDDY_PLATE",251,240,585),("BUDDY_JACQUES",169,36,595),("BUDDY_KEY_SCREEN",219,208,554)}){
            if(Environment.GetEnvironmentVariable(key) is not string path)continue;
            using var screen=new Bitmap(path);
            int length=Math.Min(1000,screen.Width-x);
            using var sample=screen.Clone(new Rectangle(x,y,length,16),screen.PixelFormat);
            int width=BidWidth(sample,length,false);
            if(Math.Abs(width-expected)>2)throw new Exception(key+" width "+width);
            foreach(float ratio in new[]{.75f,.9f}){
                using var smaller=new Bitmap(sample,(int)(ratio*length),(int)(ratio*16));
                using var normalized=new Bitmap(smaller,length,16);
                int scaled=BidWidth(normalized,length,false);
                if(Math.Abs(scaled-expected)>4)throw new Exception(key+" scaled "+ratio+" width "+scaled);
            }
            sample.RotateFlip(RotateFlipType.RotateNoneFlipX);
            if(BidWidth(sample,length,true)!=width)throw new Exception("Mirrored width");
            Console.WriteLine("PASS "+key+" tooltip width "+width);
        }
        var valid=new Bid("Key",41000,1,now.AddHours(1),now);
        var (best,count)=BestBid(new(){valid,valid with{Price=31500},valid with{Price=50000,Expires=now},
            valid with{Price=60000,Captured=now.AddDays(-1)},valid with{Captured=now.AddMinutes(2)}},8335,now);
        if(best!=valid || count!=2 || BestBid(new(){valid},41000,now).best!=null)
            throw new Exception("Stale or non-premium offer");
        var grouped=BestBid(new(){valid with{Count=3}},8335,now);
        if(grouped.count!=3 || BestBid(new(){valid},8335,now.AddMinutes(15)).best!=null)
            throw new Exception("Stale market data or missing offers");
        using var tile=new Bitmap(224,540);
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            if(BidEdge(tile)!=-1)throw new Exception("Blank card");
            g.DrawLine(Pens.Gray,0,326,223,326);
        }
        if(BidEdge(tile)!=327)throw new Exception("Price ribbon must touch lower rule");
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            g.DrawLine(Pens.DimGray,0,171,223,171);
            g.DrawLine(Pens.Gray,0,173,223,173);
            g.DrawLine(Pens.White,0,283,223,283);
        }
        if(BidEdge(tile)!=174)throw new Exception("Ribbon overlapped craft panel");
        if(Environment.GetEnvironmentVariable("BUDDY_GUNPOWDER") is string shot){
            using var image=new Bitmap(shot);
            using var rule=image.Clone(new Rectangle(563,517,1000,16),image.PixelFormat);
            using var body=image.Clone(new Rectangle(563,517,224,540),image.PixelFormat);
            if(BidWidth(rule,1000,false)!=534 || BidEdge(body)!=174)
                throw new Exception("Gunpowder tooltip mismatch");
            foreach(float z in new[]{.75f,.9f,1.5f}){
                using var resized=new Bitmap(image,(int)(image.Width*z),(int)(image.Height*z));
                using var normalized=new Bitmap(resized,image.Size);
                using var line=normalized.Clone(new Rectangle(563,517,1000,16),normalized.PixelFormat);
                using var card=normalized.Clone(new Rectangle(563,517,224,540),normalized.PixelFormat);
                if(Math.Abs(BidWidth(line,1000,false)-534)>2 || Math.Abs(BidEdge(card)-174)>1)
                    throw new Exception("Scaled Gunpowder tooltip mismatch "+z);
            }
            Console.WriteLine("PASS Fresh Gunpowder x12 ribbon at 563,691 width 534 and scaled");
        }
        if(Environment.GetEnvironmentVariable("BUDDY_PREVIEW") is string dir){
            using var tools=new BuddyPanel{book=true,trade=true};
            tools.ClientSize=new Size(tools.ShortcutWidth,54);
            using var bitmap=new Bitmap(tools.Width,tools.Height);
            tools.DrawToBitmap(bitmap,tools.ClientRectangle);
            bitmap.Save(Path.Combine(dir,"stash.png"));
            if(Environment.GetEnvironmentVariable("BUDDY_KEY_SCREEN") is string file){
                using var screen=new Bitmap(file);
                using var sample=screen.Clone(new Rectangle(219,208,224,540),screen.PixelFormat);
                int edge=BidEdge(sample);
                if(!HasTooltipHeader(sample,0,16,224,true) || Math.Abs(208+edge-537)>5)
                    throw new Exception("Undercroft Key edge "+edge);
                Console.WriteLine("PASS Undercroft Key tooltip ends at "+(208+edge));
            }
            var bids=ReadBids();
            var offer=bids.TryGetValue("Undercroft Key",out var key)
                ?BestBid(key,8335,key[0].Captured):(best:valid,count:3);
            if(offer.best==null)throw new Exception("Expected a premium in the key fixture");
            foreach(int width in new[]{414,552}){
                foreach(bool shortcut in new[]{true,false}){
                    using var bar=new Bitmap(width,width*60/552);
                    using(var g=Graphics.FromImage(bar))
                        DrawBid(g,new(0,0,width,bar.Height),offer.best,offer.count,8335,shortcut);
                    string name=(shortcut?"bid":"raid")+(width==414?"-1080":"");
                    bar.Save(Path.Combine(dir,name+".png"));
                }
            }
        }
        Console.WriteLine("PASS market premium, expiry, snapshot age and tooltip edge");
    }
}
