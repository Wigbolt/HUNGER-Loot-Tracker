// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using static MarketRules;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

partial class Loot {
    const int TradeKeyId=6,QuestKeyId=8;
    bool questShortcut,questAttempted;
    const string TradeUrl="https://hunger-companion.com/community/trade";
    bool stashVisible,tradeKey,tradeAttempted;
    BuddyPanel stashTools,market;
    readonly Lazy<Dictionary<string,List<Bid>>> localBids=new(ReadBids);

    // Optional private cache beside the test build. Never query the API from a hover.
    static Dictionary<string,List<Bid>> ReadBids(){
        var result=new Dictionary<string,List<Bid>>(StringComparer.OrdinalIgnoreCase);
        try{
            var file=new FileInfo(Path.Combine(AppContext.BaseDirectory,"buddy-bids.local.json"));
            if(!file.Exists || file.Length>1000000)return result;
            var rows=JsonSerializer.Deserialize<Bid[]>(File.ReadAllBytes(file.FullName))??Array.Empty<Bid>();
            return MarketClient.Index(rows.Where(ValidOrder),marketNames.Value);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){
            result.Clear();
        }
        return result;
    }
    sealed partial class BuddyPanel:Glass {
        public bool book,trade;
        bool weapons;
        public bool stash;
        long subtotal=-1;
        string progress;
        // null hides the action, false keeps it clickable if F4 is in use.
        bool? quests;
        const int KeyWidth=124,KeyStart=160;
        int KeySpan=>KeyWidth*((book?1:0)+(trade?1:0)+(stash?1:0)+(quests.HasValue?1:0));
        float Zoom=>Math.Min(Height/54f,Width/(float)ShortcutWidth);
        int Edge(int offset)=>(int)((KeyStart+offset)*Zoom);
        public Rectangle KeyArea=>Rectangle.FromLTRB(Edge(0),0,Edge(KeySpan),Height);
        public int HitKey(Point p){
            if(!KeyArea.Contains(p))return 0;
            int offset=0;
            if(book && p.X<Edge(offset+=KeyWidth))return RecipeKeyId;
            if(trade && p.X<Edge(offset+=KeyWidth))return TradeKeyId;
            if(stash && p.X<Edge(offset+=KeyWidth))return StorageKeyId;
            return quests.HasValue?QuestKeyId:0;
        }
        public Action<int> ActivateKey;
        ShortcutTarget target;
        public bool ShortcutPressed=>target is {Visible:true,Capture:true};
        protected override void OnVisibleChanged(EventArgs e){
            if(!Visible)target?.Hide();
            base.OnVisibleChanged(e);
        }
        // Only the shortcut strip takes mouse input. The logo, value, progress
        // and market tooltip retain Glass's native click-through behaviour.
        sealed class ShortcutTarget: RaidAction {
            readonly BuddyPanel bar;
            int pressed;
            public int Hot {get;private set;}
            public ShortcutTarget(BuddyPanel bar){
                this.bar=bar;
                AutoScaleMode=AutoScaleMode.None;
                Opacity=.01;
            }
            protected override void OnPaint(PaintEventArgs e){}
            public void Align(){
                var rect=bar.KeyArea;
                rect.Offset(bar.Location);
                if(Bounds!=rect){Cancel();Bounds=rect;}
                if(!Visible)Show(bar);
            }
            int Hit(Point p)=>ClientRectangle.Contains(p)?bar.HitKey(new Point(p.X+bar.KeyArea.Left,p.Y)):0;
            void Highlight(int id){
                if(Hot==id)return;
                Hot=id;
                if(bar.Visible)bar.Invalidate();
            }
            public void Cancel(){
                pressed=0;
                if(Capture)Capture=false;
                Highlight(0);
            }
            protected override void OnVisibleChanged(EventArgs e){
                if(!Visible)Cancel();
                base.OnVisibleChanged(e);
            }
            protected override void OnMouseCaptureChanged(EventArgs e){
                if(!Capture)pressed=0;
                base.OnMouseCaptureChanged(e);
            }
            protected override void OnMouseMove(MouseEventArgs e)=>Highlight(Hit(e.Location));
            protected override void OnMouseLeave(EventArgs e)=>Highlight(0);
            protected override void OnMouseDown(MouseEventArgs e)=>pressed=e.Button==MouseButtons.Left?Hit(e.Location):0;
            protected override void OnMouseUp(MouseEventArgs e){
                int id=pressed;
                pressed=0;
                if(id!=0 && e.Button==MouseButtons.Left && id==Hit(e.Location) && Visible)
                    bar.ActivateKey?.Invoke(id);
            }
        }
        public int ShortcutWidth=>KeyStart+KeySpan+(progress!=null?452:6);
        public void SetShortcuts(bool recipes,bool orders,bool storageKey,bool showValue,Storage snapshot,bool verifying,string hint=null,bool weaponTab=false,bool marked=false,bool reviewReady=false,bool conflict=false,bool? questKey=null){
            bool known=showValue && snapshot?.Capacity>0;
            if(weapons!=weaponTab || !known)scan=default;
            bool repaint=known && scan.Update(snapshot,verifying,Environment.TickCount64,marked,weaponTab,reviewReady,conflict,hint);
            string next=!showValue?null:known?scan.Label:hint??"Scanning…";
            long value=known?snapshot.Vendor:-1;
            bool layout=book!=recipes || trade!=orders || stash!=storageKey || quests!=questKey;
            if(!repaint && weapons==weaponTab && !layout && progress==next && subtotal==value)return;
            if(layout)target?.Cancel();
            quests=questKey;
            weapons=weaponTab;
            book=recipes;trade=orders;stash=storageKey;progress=next;subtotal=value;
            Invalidate();
        }
        public Bid bid;
        public int count,vendor;
        public void Place(Rectangle area){
            var bounds=new Rectangle(ScreenOffset.Width+(int)Math.Round(area.X*scale),
                ScreenOffset.Height+(int)Math.Round(area.Y*scale),
                (int)Math.Round(area.Width*scale),(int)Math.Round(area.Height*scale));
            if(Bounds!=bounds)Bounds=bounds;
            if(!Visible)Show();
            SyncTarget();
        }
        void SyncTarget(){
            if(ActivateKey!=null && KeySpan>0)(target??=new ShortcutTarget(this)).Align();
            else target?.Hide();
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            if(bid==null){
                float z=Zoom;
                g.Clear(Color.FromArgb(37,36,34));
                using var trim=new Pen(Color.FromArgb(75,66,54));
                g.DrawRectangle(trim,0,0,Width-1,Height-1);
                float correction=PanelTextScale(g),label=z*correction;
                using var brand=UiFont.Pixels(18*label,UiFont.Weight.Bold);
                using var text=UiFont.Pixels(16*label,UiFont.Weight.Semibold);
                using var shortcut=UiFont.Pixels(15*label,UiFont.Weight.Semibold);
                int start=(int)(10*z);
                int len=TextRenderer.MeasureText(g,"HUNGER",brand,Size.Empty,TextFormatFlags.NoPadding).Width;
                TextRenderer.DrawText(g,"HUNGER",brand,new Rectangle(start,0,len+2,Height),AtlasPaper,AtlasFlags);
                TextRenderer.DrawText(g,"Buddy",brand,new Rectangle(start+len+(int)(4*z),0,(int)(70*z),Height),AtlasGold,AtlasFlags);
                int x=0;
                void Key(int id,string key,string name){
                    int edge=Edge(x);
                    var rect=Rectangle.FromLTRB(edge+(int)(4*z),(int)(8*z),Edge(x+KeyWidth)-(int)(4*z),Height-(int)(8*z));
                    bool hot=target?.Hot==id;
                    DashBox(g,rect,hot?Color.FromArgb(57,47,34):Color.FromArgb(33,31,28),hot?AtlasGold:trim.Color);
                    if(key!=null){
                        int w=(int)(37*z);
                        TextRenderer.DrawText(g,key,shortcut,new Rectangle(rect.Left,0,w,Height),AtlasGold,AtlasFlags|TextFormatFlags.HorizontalCenter);
                        rect.X+=w;rect.Width-=w;
                        g.DrawLine(trim,rect.Left,Height/3,rect.Left,Height*2/3);
                    }
                    TextRenderer.DrawText(g,name,text,rect,hot?AtlasGold:AtlasPaper,AtlasFlags|TextFormatFlags.HorizontalCenter);
                    x+=KeyWidth;
                }
                if(book)Key(RecipeKeyId,"F6","Crafting");
                if(trade)Key(TradeKeyId,"F7","Trade");
                if(stash)Key(StorageKeyId,"F8","Stash");
                if(quests.HasValue)Key(QuestKeyId,quests.Value?"F4":null,"Quests");
                if(progress!=null){
                    Rectangle Box(int dx,int w)=>new(Edge(x+12+dx),0,(int)(w*z),Height);
                    string caption=scan.Cached?(weapons?"≈ Weapons":"Est. value"):z<.65f?"Value":weapons?"Weapons":"Stash value";
                    TextRenderer.DrawText(g,caption,text,Box(0,100),AtlasSoft,AtlasFlags);
                    if(subtotal>=0)AtlasMoney(g,subtotal,Box(105,157),Math.Max(11,(int)(18*z)),compact:true);
                    if(subtotal<0)TextRenderer.DrawText(g,progress,shortcut,Box(108,290),AtlasGold,AtlasFlags);
                    else scan.Draw(g,Box(265,163),shortcut,z);
                }
                return;
            }
            DrawBid(g,ClientRectangle,bid,count,vendor,trade);
        }
    }
    // Fixed pixel layouts need one GDI measurement per paint surface.
    static float FitPanelText(float expected,int actual)=>actual>expected+2?expected/actual:1f;
    sealed record TextCorrection(float Factor);
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Graphics,TextCorrection> textCorrections=new();
    static float PanelTextScale(Graphics g)=>textCorrections.GetValue(g,static surface=>new(MeasurePanelText(surface))).Factor;
    static Font PanelFont(Graphics g,float px,UiFont.Weight weight=UiFont.Weight.Regular)=>
        UiFont.Pixels(px*PanelTextScale(g),weight);
    static float MeasurePanelText(Graphics g){
        using var probe=UiFont.Pixels(48);
        int height=TextRenderer.MeasureText(g,"Hg",probe,Size.Empty,TextFormatFlags.NoPadding).Height;
        return FitPanelText(probe.GetHeight(96),height);
    }
    static string BidPremium(int price,int vendor){
        double gain=100d*(price-vendor)/vendor;
        return gain<=.5?"<1%":"+"+Math.Round(gain)+"%";
    }
    static void DrawBid(Graphics g,Rectangle bounds,Bid bid,int count,int vendor,bool trade){
        float z=Math.Min(bounds.Height/60f,bounds.Width/552f);
        int Px(int size)=>Math.Max(1,(int)Math.Round(size*z));
        float surplus=bounds.Width-552*z;
        Rectangle R(int x,int y,int w,int h)=>new((int)(x*z+surplus*(x>=454?1:x>=333?.64f:x>=184?.32f:0)),
            (int)(y*z+(bounds.Height-60*z)/2),(int)(w*z+(x==341?.36f*surplus:0)),(int)(h*z));
        var mint=Color.FromArgb(157,229,181);
        using var wash=new System.Drawing.Drawing2D.LinearGradientBrush(bounds,
            Color.FromArgb(25,43,35),Color.FromArgb(21,24,22),110f);
        using var rim=new Pen(Color.FromArgb(97,133,107));
        g.FillRectangle(wash,bounds);
        g.DrawRectangle(rim,0,0,bounds.Width-1,bounds.Height-1);
        DashText(g,"Highest bid · each",R(16,5,160,26),Px(17),mint,true);
        DashText(g,count+(count==1?" offer":" offers")+" · "+bid.Captured.ToLocalTime().ToString("dd MMM HH:mm"),
            R(16,30,163,24),Px(14),AtlasSoft);
        AtlasMoney(g,bid.Price,R(184,3,142,30),(int)Math.Round(23*z));
        DashText(g,"HUNGER Companion",R(184,30,146,24),Px(14),AtlasSoft);
        using var divider=new SolidBrush(Color.FromArgb(75,85,78));
        g.FillRectangle(divider,R(333,17,2,26));
        string premium=BidPremium(bid.Price,vendor);
        DashText(g,"↗ "+premium,R(341,0,trade?105:201,60),Px(premium.Length>6?15:18),mint,true,true);
        if(trade){
            var key=R(454,17,32,26);
            DashBox(g,key,Color.FromArgb(48,49,47),Color.FromArgb(137,109,72),3);
            DashText(g,"F7",key,Px(15),Color.FromArgb(234,195,131),true,true);
            DashText(g,"Offers",R(493,0,56,60),Px(17),AtlasPaper);
        }
    }
    Action pendingShortcut;
    void ClickShortcut(int id){
        // ScanTick clears stashVisible before awaiting the capture worker.
        // Recheck the completed frame before acting on a click during that gap.
        if(scanning){DeferShortcut(id,true);return;}
        if(setup.Shortcuts && stashTools?.Visible==true && stashVisible && HubTools)
            OpenShortcut(id,true);
    }
    void DeferShortcut(int id,bool click){
        var window=gameWindow;
        int version=generation;
        // The visibility flags are temporarily cleared during both awaits.
        string item=id==TradeKeyId?TradeSelection(includePendingStash:true):null;
        pendingShortcut=()=>{
            if(version!=generation || displayDirty || window!=gameWindow || window!=GetForegroundWindow())return;
            if(id==TradeKeyId && (item!=TradeSelection() || hubPerf.Source is "waiting" or "protected"))return;
            if(click)ClickShortcut(id);else OpenShortcut(id);
        };
    }
    void OpenShortcut(int id,bool click=false){
        // WM_HOTKEY can arrive during the same capture gap as a bar click.
        // Repeat all focus and visibility checks after the scan, including with shortcuts hidden.
        if(scanning && (id==StorageKeyId && storageKey || id==TradeKeyId && tradeKey || id==QuestKeyId && questShortcut)){
            DeferShortcut(id,false);
            return;
        }
        if(!overlayEnabled || !automatic.Checked || !hud.locked || busy || ending || !Enabled ||
           displayDirty || recipeBook!=null || Control.MouseButtons!=MouseButtons.None ||
           gameWindow==0 || GetForegroundWindow()!=gameWindow || !HungerFocused(gameWindow))return;
        if(id==RecipeKeyId && recipeKey)OpenRecipeBook();
        else if(id==TradeKeyId && setup.Market && setup.TradeKey && tradeKey && TradeContext)
            OpenBook(null,new TradePanel(this,TradeSelection(),true));
        else if(id==StorageKeyId && storageKey && StorageAvailable)
            OpenBook(null,new TradePanel(this,null,true,true));
        else if(id==QuestKeyId && (click || questShortcut) && QuestContext && hoverReason!="focus-lost")
            OpenQuestHelper();
    }
    bool QuestContext=>QuestTrackingActive;
    void SyncQuestShortcut(bool available){
        if(available && !questAttempted){
            questShortcut=RegisterHotKey(Handle,QuestKeyId,0x4000,(uint)Keys.F4);
            if(!questShortcut)WriteLog("F4 unavailable for Quests");
        }else if(!available && questShortcut){
            UnregisterHotKey(Handle,QuestKeyId);
            questShortcut=false;
        }
        questAttempted=available;
        WatchQuestKeys(available);
    }
    void CloseBuddyTools(bool leaveQuests=false){
        if(!leaveQuests)SyncQuestShortcut(false);
        stashEvidence=default;
        ResetBidProbe();
        pendingShortcut=null;
        HideStorage();
        stashTools?.Hide();
        market?.Hide();
        if(tradeKey)UnregisterHotKey(Handle,TradeKeyId);
        tradeKey=tradeAttempted=stashVisible=false;
    }
    // The right inventory remains usable after the last left-hand price disappears.
    PanelState ActivePanels=>new(inventoryOpen,inContainer && lostFrames==0 && panelMode!="");
    bool TradeContext=>ActivePanels.SupportsTrade(HubTools)||traderPanel?.Visible==true;
    string TradeSelection(bool includePendingStash=false){
        if(traderPanel?.Visible==true)return traderPanel.SelectedName;
        var p=GridCursor;
        if((stashVisible || includePendingStash) && stashItem!=null && stashItem.bounds.Contains(p))return stashItem.item.name;
        if(hover.Active && hover.ActiveSlot.Contains(p))return hover.ActiveItem?.name;
        if(inContainer && prices.Visible)
            return prices.shown.Find(t=>t.qty>0 && !t.behindTooltip && new Rectangle(t.x,t.y,t.width,106).Contains(p))?.product?.name;
        return null;
    }
    void RefreshStorageBar(bool showValue){
        stashTools.SetShortcuts(recipeKey,tradeKey,storageKey,showValue,storageScan?.Current,storagePaused,storageHint,
            !storageGeneral,storageMarks?.Visible==true,storageScan?.ReviewReady==true,
            storageGeneral && Environment.TickCount64<priceConflictUntil,questAttempted?questShortcut:null);
    }
    bool BuddyToolsBlocked=>!overlayEnabled || !automatic.Checked || !hud.locked || busy || ending || displayDirty ||
            !Enabled || recipeBook!=null || gameWindow==0 || GetForegroundWindow()!=gameWindow ||
            hoverReason=="focus-lost" || !HungerFocused(gameWindow);
    void SyncBuddyTools(){
        ManageStorageReserve();
        if(BuddyToolsBlocked){
            CloseBuddyTools();
            return;
        }
        SyncStorage();
        SyncQuestShortcut(QuestContext);
        if(TradeContext){
            if(setup.Market && setup.TradeKey && !tradeAttempted){
                tradeAttempted=true;
                tradeKey=RegisterHotKey(Handle,TradeKeyId,0x4000,(uint)Keys.F7);
                if(!tradeKey)WriteLog("F7 unavailable for Trading Post");
            }
            bool showValue=setup.MyStash && stashVisible;
            if(setup.Shortcuts && stashVisible && (recipeKey || tradeKey || storageKey || showValue || questAttempted)){
                stashTools??=new BuddyPanel{ActivateKey=ClickShortcut};
                RefreshStorageBar(showValue);
                stashTools.Place(new(67,12,stashTools.ShortcutWidth,54));
            }else stashTools?.Hide();
        }else if(tradeAttempted)CloseBuddyTools(leaveQuests:true);
        else stashTools?.Hide();
        if(!setup.Market || !setup.BidHints || !TryMarket()){
            market?.Hide();
            if(!bidSlot.Contains(GridCursor) || Control.MouseButtons!=MouseButtons.None ||
                (!hoverSample && !inContainer))ResetBidProbe();
        }
    }
    Rectangle bidSlot;
    Bitmap bidTile,bidRule;
    // The title border is a thin bright line. Stop after a gap, ignoring isolated dark pixels.
    static int BidWidth(Bitmap strip,int available,bool left){
        int Sample(int d,int y)=>G(strip,left?available-1-d:d,y);
        int row=0,score=0;
        for(int y=1;y<=9;y++){
            int n=0;
            for(int d=20;d<380;d+=8)
                if(Sample(d,y)>Sample(d,y+5)+18)n++;
            if(n>score){score=n;row=y;}
        }
        if(score<31)return 0;
        int end=380;
        for(int d=380;d<available && d-end<=6;d++){
            int v=Sample(d,row);
            if(v>Sample(d,row+5)+12 && v>Sample(d,row+3)+6)end=d+1;
        }
        return end>=460?end:0;
    }
    long nextProbe;
    Rectangle pendingBid,measuredBar;
    long measuredAt;
    static int BidEdge(Bitmap image){
        // Stop at the first lower rule. A second hairline can follow two pixels
        // below it. A later horizontal line may be the crafting panel itself.
        int last=-1,limit=image.Height;
        for(int y=155;y<limit;y++){
            int hits=0;
            for(int x=18;x<212;x+=11){
                int bg=G(image,x,y-6);
                if(bg<48 && G(image,x,y)>bg+14)hits++;
            }
            if(last<0 && hits>=16)limit=Math.Min(limit,y+3);
            if(hits>=(last<0?16:12))last=y;
        }
        if(last>=0)return last+1;
        return -1;
    }
    Product probeItem;
    Rectangle preparedBar;
    long priceDeadline;
    void ResetBidProbe(){
        probeItem=null;
        bidSlot=pendingBid=measuredBar=preparedBar=Rectangle.Empty;
        priceDeadline=nextProbe=measuredAt=0;
    }
    void SelectProbe(Product item,Rectangle slot){
        if(item==probeItem && slot==bidSlot)return;
        ResetBidProbe();
        probeItem=item;
        bidSlot=slot;
        market?.Hide();
    }
    (Bid best,int count) HoverBid(Product item){
        if(item==null || item.UnitPrice<=0 || !(marketSnapshot??localBids.Value).TryGetValue(item.name,out var bids))
            return default;
        return BestBid(bids,item.UnitPrice,DateTimeOffset.UtcNow);
    }
    // Measure during the existing dwell. Never let a missing game tooltip block a price indefinitely.
    bool PrepareHoverBid(Product item,Rectangle slot,bool due){
        if(!setup.Market || !setup.BidHints || !hoverEnabled.Checked || Control.MouseButtons!=MouseButtons.None ||
           HoverBid(item).best==null)return false;
        if(!slot.Contains(GridCursor)){ResetBidProbe();return true;}
        SelectProbe(item,slot);
        bool ready=MeasureBid(slot,out var bar);
        if(!slot.Contains(GridCursor)){ResetBidProbe();return true;}
        return WaitForGeometry(due,ready?bar:Rectangle.Empty,Environment.TickCount64);
    }
    bool WaitForGeometry(bool due,Rectangle bar,long now){
        if(!due)return false;
        if(!bar.IsEmpty){preparedBar=bar;return false;}
        if(priceDeadline==0)priceDeadline=now+120;
        return now<priceDeadline;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowPos")]
    static extern bool PositionBidWindow(nint window,nint after,int x,int y,int width,int height,uint flags);
    void RaiseBid(){
        // HWND_TOPMOST, without moving, resizing or taking focus from HUNGER.
        if(market is {Visible:true})PositionBidWindow(market.Handle,-1,0,0,0,0,0x0001|0x0002|0x0010);
    }
    bool TryMarket(){
        using var marketStep=new Measure(Stage.Market);
        if(!hoverEnabled.Checked || Control.MouseButtons!=MouseButtons.None)return false;
        var p=GridCursor;
        Product item=null;
        Rectangle slot=default;
        if(hoverSample && hover.Active && hover.ActiveSlot.Contains(p)){
            item=hover.ActiveItem;
            slot=hover.ActiveSlot;
        }else if(!HubOnly && prices.Visible && inContainer){
            var tag=prices.shown.Find(t=>t.qty>0 && !t.behindTooltip && new Rectangle(t.x,t.y,t.width,106).Contains(p));
            if(tag!=null){item=tag.product;slot=new(tag.x,tag.y,tag.width,106);}
        }
        var (best,count)=HoverBid(item);
        if(best==null)return false;
        SelectProbe(item,slot);
        market??=new BuddyPanel();
        if(market.Visible && bidSlot==slot && market.bid==best && market.count==count &&
            market.trade==tradeKey && market.vendor==item.UnitPrice)return true;
        var bar=preparedBar;
        if(bar.IsEmpty && !MeasureBid(slot,out bar))return false;
        if(!slot.Contains(GridCursor) || Control.MouseButtons!=MouseButtons.None)return false;
        market.bid=best;
        market.vendor=item.UnitPrice;
        market.trade=tradeKey;
        market.count=count;
        // Keep the measured lower edge, even when another item sits behind it.
        market.Place(bar);
        RaiseBid();
        market.Refresh();
        WriteLog($"BID SHOW {item.name} paired={!preparedBar.IsEmpty}");
        return true;
    }
    bool MeasureBid(Rectangle slot,out Rectangle bar){
        bar=Rectangle.Empty;
        if(Environment.TickCount64<nextProbe)return false;
        int x=slot.Right+6,y=slot.Top-16;
        if(y<0 || y+156>=1440)return false;
        // A new game's tooltip takes a tick to settle. Ask DXGI for its rule
        // and likely body together, with a bounded fallback if capture stalls.
        if(wideFrame!=null){
            int leftEdge=Math.Max(0,slot.Left-1006),rightEdge=Math.Min(2560,x+1000);
            bool ready=PlanHover(new Rectangle(leftEdge,y,rightEdge-leftEdge,16));
            int body=x+552<=2560?x:slot.Left-558;
            ready&=PlanHover(new Rectangle(body,y,224,Math.Min(540,1440-y)));
            if(!ready && pendingBid!=slot){pendingBid=slot;return false;}
        }
        pendingBid=Rectangle.Empty;
        nextProbe=Environment.TickCount64+(hover.Active || hover.ActiveSlot!=slot?100:60);
        bidRule??=new Bitmap(1000,16);
        int width=0;
        try{
            using var rule=Graphics.FromImage(bidRule);
            foreach(bool left in new[]{false,true}){
                int anchor=left?slot.Left-6:slot.Right+6;
                int available=Math.Min(bidRule.Width,left?anchor:2560-anchor);
                if(available<460)continue;
                CaptureRegion(rule,left?anchor-available:anchor,y,available,16,true,true);
                width=BidWidth(bidRule,available,left);
                if(width==0)continue;
                x=left?anchor-width:anchor;
                break;
            }
        }catch(System.ComponentModel.Win32Exception){return false;}
        // During fade-in the body can be visible before the top rule. Never
        // lock a guessed width or a line in the background to this slot.
        if(width==0)return false;
        bidTile??=new Bitmap(224,540);
        int height=Math.Min(540,1440-y);
        try{
            using var g=Graphics.FromImage(bidTile);
            g.Clear(Color.Black);
            CaptureRegion(g,x,y,224,height,true,true);
        }catch(System.ComponentModel.Win32Exception){return false;}
        if(!HasTooltipHeader(bidTile,0,16,224,true))return false;
        int drop=BidEdge(bidTile);
        if(drop<0 || drop+60>1440-y || !slot.Contains(GridCursor))return false;
        bar=new Rectangle(x,y+drop,width,60);
        long now=Environment.TickCount64;
        bool stable=now-measuredAt<=500 && Math.Abs(bar.Left-measuredBar.Left)<=2 &&
            Math.Abs(bar.Right-measuredBar.Right)<=2 && Math.Abs(bar.Top-measuredBar.Top)<=2;
        measuredAt=now;
        measuredBar=bar;
        nextProbe=now;
        return stable;
    }
}
