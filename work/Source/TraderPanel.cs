// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    sealed partial class TraderPanel:Glass {
        const int W=996,Row=42;
        const int PanelWidth=650,Tabs=29,Details=57,Columns=95,First=115,Line=26,Footer=40;
        static readonly Rectangle PlayerFilter=new(282,Tabs,242,Details-Tabs);
        public string RateSource {get;private set;}
        public const int LeftX=34;
        public const float Unit=1.77f;
        sealed class TabState {
            public int Offset,Sort,Page,Selected;
            public bool Pending;
            public string Search="";
            public (string Section,int Slot) Choice;
            public (string Name,int? Badge,DateTimeOffset? End) Buy;
            public bool ForStash;
            public (string Name,int? Copper) StashChoice;
            public bool Matches(TraderQuote q)=>Choice==(q.Section,q.Slot);
        }
        TabState sellTab=new(),buyTab=new();
        bool InStash=>view?.Stash!=null;
        bool hasShopGrid;
        TabState ActiveTab=>buying?buyTab:sellTab;
        int selected{get=>ActiveTab.Selected;set=>ActiveTab.Selected=value;}
        int anchor,rankOffset,menu,grip;
        bool awaitingRestock;
        bool Restocking=>awaitingRestock||AtReset(bag);
        Rectangle shopCard;
        // The game draws a rule below the last line of the tooltip. Its width
        // does not predict its height. Avoid matching the panel's own tab border
        // on the first capture, when it still covers the end of the card.
        static int CardBottom(Bitmap frame,int x,int y,int width,int fallback){
            int limit=Math.Min(fallback,Math.Min(720,frame.Height)-5);
            for(int v=y+134;v<limit;v+=2){
                int votes=0;
                for(int i=1;i<=16;i++){
                    int u=x+width*i/18;
                    int bg=G(frame,u,v-6);
                    if(bg<44 && Math.Max(G(frame,u,v),G(frame,u,v+1))>bg+22)votes++;
                    if(i-votes>4)break;
                }
                if(votes<12)continue;
                int outside=0;
                for(int u=x-64;u<x-8;u+=8)
                    if(Math.Max(G(frame,u,v),G(frame,u,v+1))>G(frame,u,v-6)+18)outside++;
                if(outside<5)return Math.Min(v+5,fallback);
            }
            return fallback;
        }
        // The card outlives hover over the icon. A dark slot alone also passes
        // the pointed header test, so require a local top rule and both text bands.
        static bool LingeringCard(Bitmap frame,int x,int y){
            int bg=G(frame,x+24,y+5);
            if(bg>=40 || G(frame,x+24,y-20)<bg+8)return false;
            int votes=0;
            for(int u=x+18;u<x+60;u+=6){
                int peak=Math.Max(G(frame,u,y+5),G(frame,u,y-20))+18;
                for(int v=y-15;v<=y-9;v++)if(G(frame,u,v)>peak){votes++;break;}
            }
            if(votes<4 || HasTooltipHeader(frame,x-108,y,x-10,false) ||
                !HasTooltipHeader(frame,x,y,x+260,false) || !HasTooltipHeader(frame,x+260,y,x+500,false))return false;
            for(int band=0;band<2;band++){
                int hits=0;
                for(int u=x+30;u<x+260 && hits<6;u+=3)
                    for(int v=y+24+band*36;v<y+43+band*36;v+=3)
                        if(G(frame,u,v)>100+band*40){hits++;break;}
                if(hits<6)return false;
            }
            return true;
        }
        public static Rectangle ShopCard(TraderView next,Bitmap capture){
            if(capture==null)return Rectangle.Empty;
            Rectangle Card(Rectangle box,bool pointed){
                int x=box.Right,y=box.Top;
                if(x+628>capture.Width||y<20||y+90>capture.Height)return Rectangle.Empty;
                bool visible=pointed?HasTooltipHeader(capture,x,y,x+260,true):LingeringCard(capture,x,y);
                if(!visible)return Rectangle.Empty;
                bool wide=HasTooltipHeader(capture,x+514,y,x+574,false);
                int width=wide?624:540;
                int bottom=CardBottom(capture,x,y,width,y-16+(wide?332:306));
                return Rectangle.FromLTRB(x+4,y-16,x+4+width,bottom);
            }
            foreach(var row in next.Rows)
                if(row.Hovered)return Card(TraderSlot(row.Position,next.StockY),true);
            // Both widths end on the same grid. The price may have disappeared.
            Rectangle found=Rectangle.Empty;
            for(int pos=0;pos<40;pos+=2){
                var card=Card(TraderSlot(pos,next.StockY),false);
                if(card.IsEmpty)continue;
                if(!found.IsEmpty)return Rectangle.Empty;
                found=card;
            }
            return found;
        }
        bool buying,folded,comparing,expanded,discounts,dragging;
        readonly string arrowFile;
        public bool Arrows {get;private set;}=true;
        public TraderPanel(string arrowFile=null){
            this.arrowFile=arrowFile;
            if(arrowFile==null)return;
            try{Arrows=File.ReadAllText(arrowFile).Trim()!="Off";}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
        }
        void ToggleArrows(){
            Arrows=!Arrows;
            if(comparing)rankOffset=Math.Min(rankOffset,MaxOffset);
            if(arrowFile==null)return;
            try{UserData.Write(arrowFile,Arrows?"On":"Off");}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){
                System.Diagnostics.Trace.WriteLine("Trader arrow choice only applies to this session");
            }
        }
        int threshold=10;
        string search=>ActiveTab.Search;
        int sort=>ActiveTab.Sort;
        TraderFilters filters;
        public bool Equipment {get;private set;}
        public bool Toolbelt {get;private set;}
        bool CanExpandSell=>bag?.InventorySeen==true&&bag.Source!="Screen";
        public TraderView CoveredShop=>Visible&&expanded&&!buying&&!folded?view:null;
        public int? CurrentScroll=>view?.ScrollY;
        static bool Includes(string section,bool equipment,bool toolbelt)=>section=="Items" ||
            (section=="Equipment" && equipment) || (section=="Toolbelt" && toolbelt);
        public bool Includes(string section)=>InStash?section=="Stash":Includes(section,Equipment,Toolbelt);
        public static TraderQuote[] SellRows(TraderSnapshot snapshot,bool equipment,bool toolbelt)=>
            snapshot?.Inventory.Where(q=>Includes(q.Section,equipment,toolbelt))
                .OrderBy(q=>q.Section=="Items").ToArray()??[];
        float factor;
        TraderSnapshot bag;
        BestQuotes quotes;
        TraderView view;
        readonly Dictionary<TraderQuote,Bitmap> icons=new();
        TraderRate[] ranks=[];
        public SeenBid[] DirectOffers {get;private set;}=[];
        SeenBid[] ItemOffers(TraderQuote item)=>buying||awaitingRestock||ranks.Length>=2||
            view?.Shop.Remaining==TimeSpan.Zero?[]:quotes?.Rates.CompareItem(bag,item,marketTime)??[];
        PilotResult[] remote;
        TraderQuote[] sell=[],stock=[];
        TraderMarkers markers;
        long checkedAt;
        TraderQuote[] visibleRows=[];
        readonly Dictionary<string,Bid> players=new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,int> playerBaselines=new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string,List<Bid>> orderBook;
        readonly Dictionary<string,(List<Bid> Orders,int Count)> watchedOrders=new();
        DateTimeOffset? nextCapture;
        DateTimeOffset marketTime;
        bool playersOnly;
        Bid pressedBid;
        public Action<string> OpenOrders;
        static readonly Rectangle OrderButton=new(502,Details,137,Columns-Details);
        public int PlayerCount=>players.Count;
        public string SelectedName=>Selection?.Name;
        public Bid SelectedOffer=>Selection?.Name is string name&&!buying?players.GetValueOrDefault(name):null;
        TraderQuote Selection=>ActiveTab.Pending?null:visibleRows.ElementAtOrDefault(selected);
        // Even the large list must leave the trader name, rank and timer readable.
        public int TopY=>folded?1234:expanded&&!buying?316:Math.Max(buying?676:494,
            stock.Length==0?0:stock.Max(r=>TraderSlot(r.Slot-1,view.StockY).Bottom)+44);
        int HeightNeeded{
            get{
                if(folded)return Details;
                int available=(int)((1335-TopY)/Unit);
                return comparing?available:available-(available-First-Footer)%Line;
            }
        }
        int StartY=>comparing?Details+22:First;
        int LineH=>comparing?32:Line;
        bool ShowScale=>comparing&&Arrows&&(ranks.Length>0||DirectOffers.Any(o=>o.Band.HasValue));
        int BottomY=>HeightNeeded-(comparing?(ShowScale?32:1):Footer);
        int Rows=>comparing?(DirectOffers.Length>0?DirectOffers.Length:ranks.Length):visibleRows.Length;
        int Offset{get=>comparing?rankOffset:ActiveTab.Offset;set{if(comparing)rankOffset=value;else ActiveTab.Offset=value;}}
        int PageSize=>Math.Max(1,(BottomY-StartY)/LineH);
        int MaxOffset=>Math.Max(0,Rows-PageSize);
        int Track=>BottomY-StartY-8;
        int Thumb=>Math.Max(14,Track*PageSize/Rows);
        int ThumbTop=>StartY+4+(Track-Thumb)*Offset/MaxOffset;
        bool BetterTrader=>ranks.Length>1&&ranks[0].Vendor!=view.Shop.Vendor;
        int QuantityRight=>buying?288:BetterTrader||playersOnly?360:470;
        public int FooterY=>HeightNeeded-Footer/2;
        public static int PanelHeight(int count)=>148+count*Row;
        public static string Ask(int value){
            int gold=value/10000,silver=value/100%100,copper=value%100;
            return ((gold>0?gold+"g ":"")+(silver>0?silver+"s ":"")+(copper>0||value==0?copper+"c":"")).TrimEnd();
        }
        protected override CreateParams CreateParams{
            get{var p=base.CreateParams;p.ExStyle&=~0x20;return p;}
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
            base.WndProc(ref m);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left||view==null||OverCard(e.Location))return;
            int x=(int)(e.X/(factor*Unit)),y=(int)(e.Y/(factor*Unit));
            pressedBid=!folded&&!comparing&&menu==0&&OrderButton.Contains(x,y)?SelectedOffer:null;
            if(pressedBid==null)HandleClick(x,y);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(dragging&&e.Button==MouseButtons.Left&&view!=null){
                ScrollTo((int)(e.Y/(factor*Unit)));
                Invalidate();
            }
        }
        protected override void OnMouseUp(MouseEventArgs e){
            dragging=false;
            var bid=pressedBid;
            pressedBid=null;
            base.OnMouseUp(e);
            if(bid!=null&&Visible&&!OverCard(e.Location)&&bid==SelectedOffer&&MarketRules.Fresh(bid,DateTimeOffset.UtcNow)&&
                OrderButton.Contains((int)(e.X/(factor*Unit)),(int)(e.Y/(factor*Unit))))OpenOrders?.Invoke(bid.Name);
        }
        bool OverCard(Point at)=>!shopCard.IsEmpty && shopCard.Contains(LeftX+(int)(at.X/factor),TopY+(int)(at.Y/factor));
        protected override void OnMouseWheel(MouseEventArgs e){
            if(!folded&&menu==0&&view!=null){Offset=Math.Clamp(Offset-Math.Sign(e.Delta)*3,0,MaxOffset);Invalidate();}
        }
        void ScrollTo(int y){
            if(folded||MaxOffset==0||Track<=Thumb)return;
            Offset=Math.Clamp((int)Math.Round((y-StartY-4-grip)*(double)MaxOffset/(Track-Thumb)),0,MaxOffset);
        }
        BuyChange? ChangeFor(TraderQuote q)=>awaitingRestock?null:BuyChange.Compare(quotes?.Rates,bag,q);
        int? LastAsk(TraderQuote q)=>ChangeFor(q)?.Previous;
        double? Saving(TraderQuote q)=>ChangeFor(q)?.Percent;
        void ApplySearch(string text){
            ActiveTab.Search=text.Trim();
            RefreshRows(true);
            if(Visible)LayoutPanel();
        }
        // On the existing second tick, check only the lists relevant to the inventory.
        bool OrdersChanged(){
            foreach(var (name,old) in watchedOrders){
                var orders=orderBook.GetValueOrDefault(name);
                if(orders!=old.Orders||(orders?.Count??0)!=old.Count)return true;
            }
            return false;
        }
        // Fixed buy orders are per unit. Never multiply a price by a bag capacity or a stack badge.
        void CheckPlayers(IEnumerable<TraderQuote> items){
            players.Clear();
            playerBaselines.Clear();
            if(orderBook==null)return;
            var now=marketTime;
            foreach(var q in items){
                if(q.Name==null||q.Copper is not int local||local<=0)continue;
                var orders=orderBook.GetValueOrDefault(q.Name);
                watchedOrders[q.Name]=(orders,orders?.Count??0);
                if(orders==null)continue;
                int? best=ItemOffers(q).FirstOrDefault()?.Copper??ranks.FirstOrDefault()?.Bid(q);
                if(best is not int predicted)continue;
                int baseline=Math.Max(local,predicted);
                foreach(var b in orders){
                    if(!MarketRules.ValidOrder(b)||b.Side!="buy"||b.Negotiable||
                        b.Price<baseline+100L||b.Price*5L<baseline*6L)continue;
                    if(b.Captured>now&&b.Captured<b.Expires&&(nextCapture==null||b.Captured<nextCapture))
                        nextCapture=b.Captured;
                    if(!MarketRules.Fresh(b,now))continue;
                    if(!players.TryGetValue(q.Name,out var prior)||b.Price>prior.Price){
                        players[q.Name]=b;
                        playerBaselines[q.Name]=baseline;
                    }
                }
            }
        }
        string ItemLabel(TraderQuote q){
            if(q.Name!=null)return q.Name;
            if(q.Section=="Stash")return "Unidentified stash item";
            if(q.Section=="Items")return "Recipe · Hover in inventory";
            string kind=view?.Rows.FirstOrDefault(r=>r.Position+1==q.Slot&&r.Copper==q.Copper)?.Kind;
            return kind==null?"Hover in shop":kind+" · Hover in shop";
        }
        void RefreshRows(bool reset=false){
            nextCapture=null;
            watchedOrders.Clear();
            // A short-lived bookmark may restore the other inventory's tab.
            if(sellTab.ForStash!=InStash)sellTab=new(){ForStash=InStash};
            sell=InStash?(bag==null?[]:view.Stash.Items):SellRows(bag,Equipment,Toolbelt);
            // Keep only navigation state while the journal verifies a new reading.
            if(!buying && bag==null){visibleRows=[];players.Clear();DirectOffers=[];return;}
            var items=buying?stock:sell;
            var rows=items.Where(q=>ItemLabel(q).Contains(search,StringComparison.OrdinalIgnoreCase));
            if(buying&&discounts)rows=rows.Where(q=>Saving(q)>=threshold);
            if(!buying){
                CheckPlayers(rows);
                if(PlayerCount==0)playersOnly=false;
                if(playersOnly)rows=rows.Where(q=>q.Name!=null&&players.ContainsKey(q.Name)).DistinctBy(q=>q.Name);
            }
            visibleRows=(sort switch{
                1=>rows.OrderByDescending(q=>playersOnly?players[q.Name].Price:q.Copper),2=>rows.OrderBy(q=>q.Name),
                3=>rows.OrderByDescending(Saving),4=>rows.OrderByDescending(q=>q.Badge),
                5=>rows.OrderByDescending(LastAsk),_=>rows}).ToArray();
            var tab=ActiveTab;
            int page=folded?Math.Max(1,tab.Page):Math.Max(1,(HeightNeeded-Footer-First)/Line);
            int match=Array.FindIndex(visibleRows,tab.Matches);
            bool keepStash=InStash&&!buying&&!reset&&tab.Choice.Section=="Stash";
            if(keepStash){
                // A stack can disappear or move when the stash is scrolled or sorted.
                var (name,price)=tab.StashChoice;
                match=Array.FindIndex(visibleRows,q=>q.Name==name && q.Copper==price &&
                    (name!=null || tab.Matches(q)));
            }
            bool keepBuy=buying&&!reset&&tab.Choice.Section=="Stock";
            if(keepBuy){
                // Slot numbers survive a tooltip but can be reused after restock.
                // Follow a named offer across cycles only when it is unique.
                var (name,badge,end)=tab.Buy;
                if(end.HasValue && (end<=marketTime || bag?.Restock is DateTimeOffset until &&
                    (until-end.Value).Duration()>TimeSpan.FromSeconds(5))){
                    match=-1;
                    if(name!=null && bag?.Restock>marketTime){
                        bool Same(TraderQuote q)=>q.Name==name && q.Badge==badge;
                        if(bag.Stock.Count(Same)==1 && stock.Count(Same)==1){
                            int candidate=Array.FindIndex(visibleRows,Same);
                            // A second screen offer may not be in the confirmed stock yet.
                            if(candidate>=0 && !view.Rows.Any(r=>r.Name==name && r.Quantity==badge &&
                                r.Position+1!=visibleRows[candidate].Slot))match=candidate;
                        }
                    }
                }else if(match>=0 && (visibleRows[match].Badge!=badge ||
                    name!=null && visibleRows[match].Name!=null && visibleRows[match].Name!=name))match=-1;
            }
            // A late tooltip title can move the selected slot in a sorted list.
            // Test visibility before the reorder so a deliberate scroll stays put.
            if(match>=0&&tab.Selected>=tab.Offset&&tab.Selected<tab.Offset+tab.Page)
                tab.Offset=Math.Clamp(tab.Offset,match-page+1,match);
            tab.Page=page;
            tab.Offset=reset?0:Math.Clamp(tab.Offset,0,Math.Max(0,visibleRows.Length-page));
            // A title change also needs two matching screen reads. Preserve the
            // slot and page while pending, never a quote or a filtered-out row.
            if(keepStash && match<0)SelectRow(-1);
            else if(keepBuy && (match<0 || visibleRows[match].Copper is not >0 ||
               tab.Buy.Name!=null && visibleRows[match].Name==null))SelectRow(-1);
            else if(!reset&&match<0&&!buying&&Includes(tab.Choice.Section)&&view.ScrollY!=null&&
                (SelectionOffscreen||
                 bag.Source=="Screen"&&!Array.Exists(sell,tab.Matches)&&HasSellSlot(openingBids)))SelectRow(-1);
            else SelectRow(reset||match<0?tab.Offset:match);
        }
        bool HasSellSlot(TraderBid[] bids)=>bids!=null&&Array.Exists(bids,b=>sellTab.Choice==(b.Section,b.Slot));
        void SelectRow(int i){
            var q=visibleRows.ElementAtOrDefault(i);
            ActiveTab.Pending=i<0;
            if(!ActiveTab.Pending){
                selected=i;
                ActiveTab.Choice=q==null?default:(q.Section,q.Slot);
                if(buying)buyTab.Buy=(q?.Name,q?.Badge,bag?.Restock??marketTime+view.Shop.Remaining);
                else if(InStash)sellTab.StashChoice=(q?.Name,q?.Copper);
            }
            DirectOffers=ItemOffers(q);
            if(ranks.Length<2)RateSource=ItemSource;
        }
        string ItemSource=>DirectOffers.Length>0 && DirectOffers[0].Vendor!=bag.Vendor?
            TraderRate.SourceLabel(marketTime,DirectOffers[0].Seen,false):null;
        public void HandleClick(int x,int y){
            if(view==null)return;
            if(menu!=0){
                int pick=menu;
                menu=0;
                int n=pick==1?(y-Tabs)/31:pick==2?(y-Details)/31:(y-(HeightNeeded-Footer-(buying?4:3)*31))/31;
                if(pick==1&&x>=412&&y>=Tabs&&n is >=0 and <4){
                    if(n==0&&CanExpandSell){
                        expanded=!expanded;
                        if(!buying){folded=comparing=false;RefreshRows();}
                    }
                    if(n==1)Symbols=(Symbols+1)%3;
                    if(n==2)ToggleArrows();
                    if(n==3){folded=true;comparing=false;}
                }else if(pick==2&&x>=550&&y>=Details&&n is >=0 and <4){threshold=5+5*n;RefreshRows(true);}
                else if(pick==3&&x>=471&&y>=HeightNeeded-Footer-(buying?4:3)*31&&y<HeightNeeded-Footer&&n>=0&&n<(buying?4:3)){ActiveTab.Sort=n;RefreshRows(true);}
            }else if(y<Tabs){
                if(x>=612){folded=!folded;comparing=false;}
                else if(x>=566){folded=false;menu=1;}
                else if(x<308){
                    if(buying!=(x>=160)){playersOnly=discounts=false;players.Clear();}
                    buying=x>=160;folded=comparing=false;RefreshRows();
                }else return;
            }else if(y<Details){
                if(!buying&&x>=527){comparing=!comparing;rankOffset=0;folded=false;}
                else if(!buying&&!comparing&&PlayerCount>0&&PlayerFilter.Contains(x,y)){
                    playersOnly=!playersOnly;folded=false;RefreshRows(true);
                }
                else if(buying&&x>=550){folded=false;menu=2;}
                else if(buying&&(discounts||stock.Any(q=>Saving(q)>=threshold))){discounts=!discounts;RefreshRows(true);}
                else return;
            }else if(folded)return;
            else if(y>=StartY&&y<BottomY){
                if(x>=636&&MaxOffset>0){
                    dragging=true;
                    int at=y-ThumbTop;
                    grip=at>=0&&at<Thumb?at:Thumb/2;
                    ScrollTo(y);
                }
                else if(!comparing){
                    int i=Offset+(y-StartY)/Line;
                    if(i>=Rows)return;
                    SelectRow(i);
                }
            }else if(!comparing&&y>=BottomY){
                if(x>=525)menu=3;
                else if(!buying&&x<215){
                    if(InStash)return;
                    if(x<119)Equipment=!Equipment;else Toolbelt=!Toolbelt;
                    RefreshRows(!Includes(sellTab.Choice.Section));
                }else if(Visible){
                    int start=buying?10:220;
                    BeginSearch(RectangleToScreen(Rectangle.Round(new RectangleF(start*Unit*factor,(BottomY+6)*Unit*factor,(521-start)*Unit*factor,29*Unit*factor))));
                    return;
                }
            }else if(!comparing&&y>=Columns){
                ActiveTab.Sort=x<QuantityRight-60?2:x<QuantityRight+10?4:!buying||x<407?1:x<520?5:3;
                RefreshRows(true);
            }else return;
            if(!folded&&(comparing||buying||bag!=null))Offset=Math.Clamp(Offset,0,MaxOffset);
            if(Visible)LayoutPanel();
        }
        public void Present(TraderView next,int origin,float zoom,TraderSnapshot saved,BestQuotes index,
            Bitmap capture,PilotResult[] prices,Dictionary<string,List<Bid>> market){
            if(Prepare(next,origin,zoom,saved,index,capture,prices,DateTimeOffset.Now,market)){
                LayoutPanel();
            }
        }
        // Price history requires the whole visit to agree. The visible list only
        // needs two matching reads of each slot, even if a missive or timer flickers.
        TraderBid[] openingBids;
        TraderSnapshot OpeningList(TraderView next,DateTimeOffset now){
            var previous=openingBids;
            if(next.ScrollY==null){openingBids=null;return null;}
            if(next.Bids==null)return bag?.Source=="Screen" && previous!=null?bag:null;
            openingBids=next.Bids;
            if(previous==null || previous.Length==0 || next.Bids.Length==0)return null;
            var stable=next.Bids.Where(b=>b.Copper>0 && Array.IndexOf(previous,b)>=0).ToArray();
            if(stable.Length==0)return null;
            var visible=Snapshot(next with {Bids=stable},now,"Screen") with {Restock=null};
            // A pending bid can disappear without changing any confirmed row.
            if(sellTab.Pending&&HasSellSlot(previous)&&!HasSellSlot(next.Bids))return visible;
            return bag?.Source=="Screen" && bag.Inventory.SequenceEqual(visible.Inventory) &&
                bag.Stock.SequenceEqual(visible.Stock)?bag:visible;
        }
        public bool Prepare(TraderView next,int origin,float zoom,TraderSnapshot saved,BestQuotes index,
            Bitmap capture,PilotResult[] prices,DateTimeOffset now,Dictionary<string,List<Bid>> market=null){
            bool newShop=view==null||next.Shop.Vendor!=view.Shop.Vendor;
            bool switchList=InStash!=(next.Stash!=null);
            bool changed=newShop||switchList||next.Shop.Rank!=view.Shop.Rank;
            // Snapshot-only views have no capture, bids or shop grid. Once a grid
            // is available, even an empty read must supersede the saved prices.
            if(newShop)hasShopGrid=false;
            bool firstGrid=!hasShopGrid && (capture!=null || next.Bids!=null || next.Rows.Length>0);
            hasShopGrid|=firstGrid;
            if(newShop||switchList){
                if(newShop||!buying)CancelSearch();
                sellTab=new(){ForStash=next.Stash!=null};
                menu=rankOffset=0;
                comparing=dragging=playersOnly=false;
                players.Clear();
                pressedBid=null;
                if(newShop){buyTab=new();expanded=buying=discounts=false;}
            }
            if(saved?.Vendor!=next.Shop.Vendor||saved.Rank!=next.Shop.Rank)saved=null;
            if(saved!=null || changed || origin!=anchor || factor!=zoom || view.ScrollY!=next.ScrollY ||
                view.InventoryOffset!=next.InventoryOffset ||
                view.Shop.Remaining is TimeSpan old && next.Shop.Remaining is TimeSpan leftNow &&
                ((old==TimeSpan.Zero)!=(leftNow==TimeSpan.Zero) || (leftNow-old).Duration()>TimeSpan.FromSeconds(5)))
                openingBids=null;
            saved??=OpeningList(next,now);
            // A title can finish between two inventory captures. Keep it for this
            // exact offer on screen only. The journal confirms its own readings.
            bool sameCycle=!changed && saved?.Restock is DateTimeOffset end && end>now &&
                bag?.Restock is DateTimeOffset priorEnd && (priorEnd-end).Duration()<=TimeSpan.FromSeconds(5) &&
                next.Shop.Remaining is TimeSpan left && left>TimeSpan.Zero &&
                (now+left-end).Duration()<=TimeSpan.FromSeconds(5);
            TraderQuote WithTitle(TraderQuote q){
                if(!sameCycle || q.Name!=null || q.Copper==null)return q;
                var match=next.Rows.FirstOrDefault(r=>r.Position+1==q.Slot);
                if(match!=null && (match.Copper!=q.Copper || match.Quantity!=q.Badge))return q;
                var name=match is {Hovered:true,Kind:not null,Name:not null}?match.Name:
                    stock.FirstOrDefault(old=>old.Slot==q.Slot && old.Badge==q.Badge && old.Copper==q.Copper)?.Name;
                return name==null?q:q with {Name=name};
            }
            // The timer can reach zero before the next confirmed inventory capture.
            bool waiting=saved!=null&&!AtReset(saved)&&(next.Shop.Remaining==TimeSpan.Zero||saved.Restock<=now);
            bool rebuild=waiting!=awaitingRestock||changed||!ReferenceEquals(next.Stash,view?.Stash)||
                !ReferenceEquals(saved,bag)||index!=quotes||remote!=prices||market!=orderBook||
                firstGrid||saved!=null&&!view.Rows.SequenceEqual(next.Rows)||
                now>=nextCapture||
                market is {Count:0}&&PlayerCount!=0|| // MarketSync clears the existing book on rejection.
                sameCycle&&stock.Any(q=>q.Name==null && WithTitle(q).Name!=null)||
                (view.Shop.Remaining==TimeSpan.Zero)!=(next.Shop.Remaining==TimeSpan.Zero);
            bool same=!changed&&(saved!=null||view.Rows.SequenceEqual(next.Rows)&&next.Feedback==view.Feedback);
            bool tick=checkedAt!=now.ToUnixTimeSeconds();
            var card=ShopCard(next,capture);
            if(card!=shopCard)pressedBid=null;
            bool moved=card!=shopCard||view?.StockY!=next.StockY||origin!=anchor||factor!=zoom||view?.ScrollY!=next.ScrollY||view?.InventoryOffset!=next.InventoryOffset;
            if(!rebuild&&same&&!moved&&!tick)return false;
            shopCard=card;
            anchor=origin;factor=zoom;quotes=index;view=next;remote=prices;
            checkedAt=now.ToUnixTimeSeconds();
            orderBook=market;
            marketTime=now;
            bag=saved;
            // A covered shop cannot finish the reads needed to enable docking.
            if(!CanExpandSell)expanded=false;
            awaitingRestock=waiting;
            TraderRate[] current=waiting?[]:quotes?.Rates.Compare(bag,now,prices,next.Shop.Remaining==TimeSpan.Zero,InStash)??[];
            string source=current.Length>1&&current[0].Vendor!=bag.Vendor?current[0].SourceLabel(now):null;
            if(!rebuild&&same&&!moved&&ranks.SequenceEqual(current)&&DirectOffers.SequenceEqual(ItemOffers(Selection))&&
               !OrdersChanged() && !players.Values.Any(b=>!MarketRules.Fresh(b,now)) && (ranks.Length>=2 || PlayerCount==0)){
                if(DirectOffers.Length>0)source=ItemSource;
                if(RateSource==source)return false;
                RateSource=source;
                return true;
            }
            RateSource=source;
            ranks=current;
            // The journal can retain a complete visit while a tooltip covers current prices.
            // Do not display a prior quote for an absent or changed screen offer.
            bool Current(TraderQuote q)=>!hasShopGrid || Array.Exists(next.Rows,r=>
                r.Position+1==q.Slot && r.Copper==q.Copper && r.Quantity==q.Badge &&
                (r.Name==null || q.Name==null || r.Name==q.Name));
            stock=Restocking||next.Shop.Remaining==TimeSpan.Zero?[]:
                (InStash && bag?.Stock.Length==0?null:bag?.Stock.Where(Current).Select(WithTitle).ToArray())??
                next.Rows.Select(r=>new TraderQuote("Stock",r.Position+1,r.Name,r.Quantity,r.Copper)).ToArray();
            if(bag!=null&&quotes!=null)stock=stock.Select(q=>quotes.DisplayOffer(bag,q)).ToArray();
            if(changed)ClearIcons();
            markerHeight=InStash?capture?.Height??1440:1440;
            CacheIcons(capture);
            RefreshRows(newShop);
            if(comparing)rankOffset=Math.Clamp(rankOffset,0,MaxOffset);
            return true;
        }
        // The live capture bitmap is reused and can contain a tooltip on the very next tick.
        // Keep only small, confirmed icon crops for the current visit.
        void CacheIcons(Bitmap capture){
            if(capture==null)return;
            var wanted=stock.Concat(bag?.Inventory??[]).ToHashSet();
            foreach(var key in icons.Keys.Where(q=>!wanted.Contains(q)).ToArray()){
                icons[key].Dispose();
                icons.Remove(key);
            }
            var stashBoxes=InStash?VisibleStashBoxes(capture):null;
            foreach(var q in wanted){
                if(icons.ContainsKey(q))continue;
                Rectangle r;
                if(q.Section=="Stash"){
                    if(stashBoxes==null||q.Name==null||!stashBoxes.TryGetValue((q.Name,q.Copper),out r))continue;
                }else{
                    if(q.Section!="Stock"&&(InStash||view.ScrollY==null))continue;
                    r=IconBox(q);
                    if(q.Section!="Stock"&&!VisibleBid(r.Y))continue;
                }
                if(!shopCard.IsEmpty){
                    var screen=r;
                    if(q.Section!="Stock")screen.Offset((int)Math.Round(view.InventoryOffset/factor),0);
                    if(shopCard.IntersectsWith(screen))continue;
                }
                r.X+=(r.Width-r.Height)/2;r.Width=r.Height;
                icons[q]=capture.Clone(r,capture.PixelFormat);
            }
        }
        Dictionary<(string,int?),Rectangle> VisibleStashBoxes(Bitmap capture){
            var boxes=new Dictionary<(string,int?),Rectangle>();
            var bounds=new Rectangle(Point.Empty,capture.Size);
            foreach(var slot in view.Stash.Slots??[]){
                if(slot.Name==null||!view.Stash.Visible.TryGetValue(slot.Slot,out var r)||
                    r.Height<=0||r.Width<r.Height||!bounds.Contains(r))continue;
                boxes.TryAdd((slot.Name,slot.Copper),r);
            }
            return boxes;
        }
        void ClearIcons(){
            foreach(var bitmap in icons.Values)bitmap.Dispose();
            icons.Clear();
        }
        int markerHeight=1440;
        void LayoutPanel(){
            var bounds=new Rectangle(anchor+(int)(LeftX*factor),(int)(TopY*factor),
                (int)Math.Round(PanelWidth*Unit*factor),(int)Math.Round(HeightNeeded*Unit*factor));
            try{
                bool ready=bag!=null&&bag.InventorySeen;
                markers??=new(this);
                markers.UpdateLayer(anchor,factor,ready&&Symbols!=2,view.InventoryOffset,markerHeight);
                filters??=new(this);
                filters.UpdateLayer(anchor+view.InventoryOffset,factor,!InStash&&markers.Visible&&Symbols==0,view.ScrollY);
                PresentTraderLayer(this,bounds);
            }catch{
                // The separate windows may already be visible when the panel fails to open.
                filters?.Hide();
                markers?.Hide();
                throw;
            }
        }
        protected override void OnVisibleChanged(EventArgs e){
            if(!Visible){ClearIcons();CancelSearch();filters?.Hide();markers?.Hide();view=null;bag=null;openingBids=null;pressedBid=null;players.Clear();watchedOrders.Clear();nextCapture=null;orderBook=null;}
            base.OnVisibleChanged(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing){ClearIcons();CancelSearch();filters?.Dispose();markers?.Dispose();}
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e){
            if(view==null)return;
            e.Graphics.ScaleTransform(factor,factor);
            PaintVizier(e.Graphics);
        }
        Rectangle IconBox(TraderQuote q)=>q.Section=="Stock"?TraderSlot(q.Slot-1,view.StockY):BidBounds(q,view.ScrollY??0);
        public static void Draw(Graphics g,TraderView view,Rectangle rect){
            var state=g.Save();
            int h=PanelHeight(view.Rows.Length);
            g.TranslateTransform(rect.X,rect.Y);
            g.ScaleTransform(rect.Width/(float)W,rect.Height/(float)h);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var shade=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,0),new Point(W,h),
                Color.FromArgb(32,31,28),Color.FromArgb(16,16,16));
            g.FillRectangle(shade,0,0,W,h);
            using var border=new Pen(Color.FromArgb(121,102,72),2);
            g.DrawRectangle(border,1,1,W-2,h-2);
            using var accent=new SolidBrush(Gold);
            using var ink=new SolidBrush(Color.FromArgb(240,235,222));
            using var muted=new SolidBrush(Color.FromArgb(185,180,167));
            using var selected=new SolidBrush(Color.FromArgb(68,56,37));
            using var stripe=new SolidBrush(Color.FromArgb(34,33,30));
            using var heading=GameFace(28);
            using var body=new Font("Segoe UI",22,FontStyle.Regular,GraphicsUnit.Pixel);
            using var strong=new Font("Segoe UI",22,FontStyle.Bold,GraphicsUnit.Pixel);
            using var small=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel);
            using var fmt=new StringFormat(StringFormatFlags.NoWrap){
                LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter};
            void TextAt(string text,int x,int y,int width,Font face,Brush brush,bool right=false){
                fmt.Alignment=right?StringAlignment.Far:StringAlignment.Near;
                g.DrawString(text,face,brush,new RectangleF(x,y,width,Row),fmt);
            }
            var shop=view.Shop;
            TextAt("TRADER",22,10,140,small,accent);
            TextAt(shop.Vendor+"   /   Rep "+shop.Rank,157,10,510,heading,ink);
            var timer=shop.Remaining is TimeSpan t?$"Restock   {(int)t.TotalHours}h {t.Minutes:00}m {t.Seconds:00}s":"Restock   —";
            TextAt(timer,655,10,316,body,accent,true);
            g.DrawLine(border,23,60,W-23,60);
            TextAt("SLOT",22,61,72,small,muted);
            TextAt("ITEM",118,61,500,small,muted);
            TextAt("STOCK",599,61,106,small,muted,true);
            TextAt("ASKING PRICE",711,61,260,small,muted,true);
            for(int i=0;i<view.Rows.Length;i++){
                var row=view.Rows[i];
                int y=99+i*Row;
                if(row.Hovered || i%2==0)g.FillRectangle(row.Hovered?selected:stripe,12,y,W-24,Row);
                if(row.Hovered)g.FillRectangle(accent,12,y,4,Row);
                TextAt($"{row.Position/20+1} / {row.Position%20/2+1}",22,y,90,body,muted);
                TextAt(row.Name??(row.Hovered?"Reading title…":"Hover for name"),118,y,480,body,row.Name==null?muted:ink);
                TextAt(row.Quantity?.ToString()??"—",599,y,106,strong,row.Quantity==null?muted:ink,true);
                TextAt(row.Copper is int value?Ask(value):"—",711,y,260,body,accent,true);
            }
            TextAt(view.Feedback??"Trader history",22,h-45,948,small,muted);
            g.Restore(state);
        }
    }
}
