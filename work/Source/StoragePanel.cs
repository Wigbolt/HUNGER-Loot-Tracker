// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static MarketRules;

partial class Loot {
    sealed partial class TradePanel {
        public readonly bool StorageMode;
        bool StorageList=>StorageMode && focusedItem==null;
        Holding[] stock=Array.Empty<Holding>(),shownStock=Array.Empty<Holding>();
        int stockPage,stockFilter,stockOffset,stockEnd;
        bool selectedFilter;
        long stockLimit;
        int Days=7,reviewId;
        int StockRow=>Math.Clamp(Height*69/1000,40,74);
        int StockHeader=>Math.Clamp(Height/11,50,82);
        int StockMeta=>Math.Clamp(Height/16,36,55);
        int StockCards=>Math.Clamp(Height/10,62,102);
        int StockControls=>StockHeader+StockMeta+StockCards+Math.Clamp(Height/50,10,20);
        int StockButton=>Math.Clamp(Height/21,30,44);
        int StockStart=>StockControls+2*StockButton+Math.Clamp(Height/64,8,16);
        int StockVisible=>Math.Max(1,(Height-StockStart-36)/StockRow);
        int SX(int percent)=>Pad+Inner*percent/100;
        int SearchLeft=>TableRight-Math.Clamp(TableWidth/5,144,260);
        int RightEdge=>Width-Pad;
        static void Caption(Graphics g,string text,Rectangle r,int size,Color color,bool bold=false,bool right=false,bool center=false){
            using var face=PanelFont(g,size,bold?UiFont.Weight.Bold:UiFont.Weight.Regular);
            TextRenderer.DrawText(g,text,face,r,color,AtlasFlags|(center?TextFormatFlags.HorizontalCenter:right?TextFormatFlags.Right:0));
        }
        void LayoutStorageSearch(){
            query.Visible=StorageList && stockPage==0 && !compactDetails;
            query.AutoSize=false;
            int height=Math.Clamp(query.PreferredHeight,Math.Min(22,StockButton-4),StockButton-4);
            query.SetBounds(SearchLeft+34,StockControls+(StockButton-height)/2,
                Math.Max(40,TableRight-SearchLeft-44),height);
        }
        void ScrollStock(int delta){
            if(compactDetails)return;
            ClearHits();
            stockOffset=Math.Clamp(stockOffset+delta,0,stockEnd);
            Invalidate();
        }
        bool weaponView;
        Storage Store=>weaponView?owner.weaponStorage:owner.storage;
        string StoreName=>weaponView?"Weapon Storage":"General Storage";
        bool CurrentTab=>overlay && weaponView!=owner.storageGeneral;
        StorageScan ActiveScan=>owner.storageScan?.Weapons==weaponView?owner.storageScan:null;
        void SelectStorage(bool weapons){
            if(weaponView==weapons)return;
            weaponView=weapons;
            selectedFilter=compactDetails=false;
            stockOffset=reviewId=0;
            pickedName=error=null;
            query.Clear();
            Reload();
        }
        void RefreshStorage(){
            ClearHits();
            stock=Holdings(Store,byName);
            if(!selectedFilter)stockFilter=!setup.Market || data.Length==0 || !stock.Any(h=>h.Demand>0)?2:0;
            string q=query.Text.Trim();
            shownStock=stock.Where(h=>(stockFilter==2 || (stockFilter==0?h.Demand>0:stockFilter==1?h.Profit.extra>0:!(h.Best?.Price>0))) &&
                h.Name.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
            if(!shownStock.Any(h=>h.Name==pickedName)){
                pickedName=shownStock.FirstOrDefault()?.Name;
                compactDetails=false;
            }
            LayoutStorageSearch();
            Invalidate();
        }
        public bool BackToStorage(){
            if(StorageList && compactDetails){
                ClearHits();compactDetails=false;LayoutStorageSearch();Invalidate();return true;
            }
            if(!StorageMode || focusedItem==null)return false;
            focusedItem=selected=null;
            side="";
            above=dragging=false;
            available=0;chosen=null;levels=Array.Empty<Bid>();
            Reload();Focus();return true;
        }
        void ViewBids(Holding h){
            focusedItem=h.Name;
            stashQuantity=null;
            side="buy";above=false;levelOffset=0;
            query.Hide();Focus();Reload();
        }
        static Valuation[] HistoryDays(Storage store,DateTime today,int days){
            var slots=new Valuation[days];
            foreach(var scan in store.History){
                int age=(today.Date-scan.Seen.Date).Days;
                if(age>=0 && age<days && (slots[age]==null || slots[age].Seen<scan.Seen))slots[age]=scan;
            }
            return slots;
        }
        void DrawHistory(Graphics g,Storage s,int y,int px,int cap,Color paper,Color soft){
            var today=DateTime.Today;
            var days=HistoryDays(s,today,Days);
            int inset=Small?10:22,l=Pad+inset,r=RightEdge-inset;
            using var rule=new Pen(AtlasRule);
            using var vacant=new Pen(Color.FromArgb(95,91,84)){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash};
            using var stripes=new System.Drawing.Drawing2D.HatchBrush(System.Drawing.Drawing2D.HatchStyle.LightUpwardDiagonal,
                Color.FromArgb(49,48,45),Color.FromArgb(33,32,31));
            int legend=l;
            foreach(var (label,color) in new[]{("Vendor value",AtlasGold),("Extra from bids",ProfitInk),("No scan",Color.Empty)}){
                int size=cap-2;
                var swatch=new Rectangle(legend,y-16-StockButton/2-size/2,size,size);
                if(color.IsEmpty){g.FillRectangle(stripes,swatch);g.DrawRectangle(vacant,swatch);}
                else{using var tint=new SolidBrush(color);g.FillRectangle(tint,swatch);}
                int w=cap*(label.Length+1)/2+8;
                Caption(g,label,new(legend+size+7,y-StockButton-16,w,StockButton),cap,paper);
                legend+=size+w+cap;
            }
            if(!s.SavedScan && (!s.Complete || s.Cached.Count>0)){
                AlertIcon(g,new(l,y+3,17,17));
                Caption(g,weaponView?"Uncover weapon slots and pause scrolling to complete your scan.":
                    "Scroll through General Storage first. Then hover only the remaining red ! icons.",
                    new(l+25,y,r-l-25,24),cap,paper);
                y+=30;
            }
            int latest=Array.FindIndex(days,v=>v!=null);
            int footer=Math.Clamp(Height/9,64,100),baseline=Height-36-footer-cap-34;
            int top=y+px+10,h=baseline-top;
            if(h<32)return;
            double peak=days.Max(v=>v==null?0d:v.Vendor+(double)(v.Premium??0));
            int coin=peak>=10000?0:peak>=100?1:2,unit=coin==0?10000:coin==1?100:1;
            double raw=Math.Max(1,peak/unit/5);
            double power=Math.Pow(10,Math.Floor(Math.Log10(raw)));
            double step=Math.Ceiling(raw/power*2)*power/2;
            double ratio=h/(5*step*unit);
            int left=l+cap*4,right=r;
            for(int j=0;j<=5;j++){
                int ym=baseline-j*h/5;
                g.DrawLine(rule,left,ym,right,ym);
                if(peak<=0 || h<105 && j>0 && j<5)continue;
                Caption(g,(j*step).ToString("0.#"),new(l,ym-cap,left-l-cap-10,cap*2),cap,soft,false,true);
                Coin(g,coin,left-cap-7,ym-cap/2,cap);
            }
            int pick=Math.Max(0,latest);
            if(mouse.X>=left && mouse.X<right && mouse.Y>=top && mouse.Y<baseline+cap+27)
                pick=(mouse.X-left)*days.Length/(right-left);
            int pitch=(right-left)/days.Length,bar=Math.Max(5,Math.Min(120,(right-left)/days.Length*3/5));
            int stride=Days==7?1:Math.Max(1,(cap*5+pitch-1)/pitch);
            void Segment(int x,int bottom,int height,long amount,bool bid){
                if(height<=0)return;
                var area=new Rectangle(x,bottom-height,bar,height);
                using var tint=new System.Drawing.Drawing2D.LinearGradientBrush(area,
                    bid?Color.FromArgb(21,190,115):Color.FromArgb(245,191,104),
                    bid?Color.FromArgb(3,120,79):Color.FromArgb(191,137,61),90f);
                g.FillRectangle(tint,area);
                if(height>px+6 && bar>=px*4)
                    Caption(g,(bid?"+":"")+(amount/(double)unit).ToString("0.#"),area,px,bid?Color.White:AtlasRail,true,false,true);
            }
            for(int i=0;i<days.Length;i++){
                int cx=left+(2*i+1)*(right-left)/(2*days.Length),x=cx-bar/2;
                if(days[i] is {} day){
                    int a=(int)Math.Round(day.Vendor*ratio),b=(int)Math.Round((day.Premium??0)*ratio);
                    Segment(x,baseline,a,day.Vendor,false);
                    Segment(x,baseline-a,b,day.Premium??0,true);
                    if(a+b==0)g.FillRectangle(Brushes.Tan,x,baseline-2,bar,2);
                    if(a>0 && b>0)g.DrawLine(Pens.Black,x,baseline-a,x+bar,baseline-a);
                    if(Days==7 && pitch>=70){
                        var str=((day.Vendor+(day.Premium??0))/(double)unit).ToString("0.#");
                        Caption(g,str,new(cx-pitch/2,baseline-a-b-px-11,pitch-px,px+9),px+2,paper,true,false,true);
                        Coin(g,coin,cx+Math.Min(pitch/2-px,px*str.Length/4),baseline-a-b-px-5,px);
                    }
                }else{
                    int ghost=h*(34+(i*17%29))/100;
                    var empty=new Rectangle(x,baseline-ghost,bar,ghost);
                    g.FillRectangle(stripes,empty);g.DrawRectangle(vacant,empty);
                    if(bar>=32)Caption(g,"—",new(x,empty.Y-22,bar,22),cap,soft,false,false,true);
                }
                if(i%stride==0){
                    string date=i==0?"Today":today.AddDays(-i).ToString("d MMM");
                    Caption(g,date,new(cx-44,baseline+4,88,cap+15),cap,i==pick?AtlasGold:soft,i==pick,false,true);
                }
            }
            int fy=baseline+cap+28;
            g.DrawLine(rule,l,fy,r,fy);
            var v=days[pick];
            AtlasText(g,today.AddDays(-pick).ToString("dd MMM"),new(l,fy+4,Inner/5,footer/2),px+6,paper);
            if(v==null){
                Caption(g,latest<0?"Finish a full scan to start value history.":"No complete scan for this day.",new(SX(22),fy,Inner*7/10,footer),px,soft);
                return;
            }
            Caption(g,$"{v.Seen:HH:mm} · {v.Used} stacks",new(l,fy+footer/2,Inner/5,footer/3),cap,soft);
            for(int i=0;i<3;i++){
                int x=SX(24+i*25),w=Inner*23/100;
                Caption(g,i==0?"Vendor value":i==1?"Extra from bids":"Estimated total",new(x,fy+5,w,footer/2),cap,paper);
                Rectangle box=new(x,fy+footer/2,w,footer*2/5);
                long? amount=i==0?v.Vendor:i==1?v.Premium:v.Vendor+v.Premium;
                if(amount.HasValue)AtlasMoney(g,amount.Value,box,px+4,false,i==1?ProfitInk:paper,true,compact:true,gain:i==1);
                else Caption(g,"—",box,px,soft);
            }
        }
        void DrawStorage(Graphics g){
            var s=Store;
            g.Clear(AtlasInk);
            int px=Small?13:Math.Clamp(Inner/76,14,19),cap=Math.Max(11,px-2);
            var paper=AtlasPaper;
            var soft=AtlasSoft;
            var green=ProfitInk;
            using var rule=new Pen(AtlasRule);
            using var highlight=new SolidBrush(Color.FromArgb(50,45,38));
            using var rail=new SolidBrush(AtlasRail);
            void Label(string str,Rectangle r,int size,Color c,bool center=false)=>Caption(g,str,r,size,c,false,false,center);
            void Link(string str,Rectangle r,Action action,bool on=false,bool border=true){
                hits.Add((r,action));
                bool hot=r.Contains(mouse);
                if(border)DashBox(g,r,on?Color.FromArgb(68,51,30):hot?Color.FromArgb(52,47,38):AtlasRail,
                    on?Color.FromArgb(166,123,71):Color.FromArgb(82,77,68));
                else if(hot)g.FillRectangle(highlight,r);
                if(on && !border)g.DrawLine(Pens.Wheat,r.Left,r.Bottom-2,r.Right,r.Bottom-2);
                Caption(g,str,r,FitCaption(g,str,r.Width-10,px-1),on || hot?AtlasGold:soft,true,false,true);
            }
            void Page(int p){ClearHits();compactDetails=false;stockPage=p;stockOffset=reviewId=0;LayoutStorageSearch();Focus();Invalidate();}
            int step=Math.Min(Inner/5,px*10),end=RightEdge-(overlay?Small?75:112:0);
            int first=step*2/3,start=end-2*step-first;
            string[] tabs={"Items","Value history","Scan review"};
            string title=stockPage==0?"My Stash":tabs[stockPage];
            AtlasText(g,title,new(Pad,0,start-Pad-4,StockHeader),Small?19:Math.Min(32,px*2),paper);
            g.DrawLine(rule,Pad,StockHeader-1,RightEdge,StockHeader-1);
            for(int j=0;j<3;j++){
                int k=j;
                Link(tabs[k],new(k==0?start:end-(3-k)*step,0,k==0?first:step,StockHeader),()=>Page(k),stockPage==k,false);
            }
            if(overlay)Link(Small?"Esc":compactDetails?"Esc   Back":"Esc   Close",new(end+12,(StockHeader-32)/2,RightEdge-end-12,32),()=>{if(!BackToStorage())Dismiss?.Invoke();});
            int toReview=s.SavedScan?0:s.Missing+s.Cached.Count;
            string status=s.Capacity==0?"Scan review":s.SavedScan?"Saved scan":toReview>0?$"{toReview} to review":"✓  Scan complete";
            int span=Small?123:175;
            var review=new Rectangle(RightEdge-span,StockHeader,span,StockMeta);
            hits.Add((review,()=>Page(2)));
            Caption(g,status+"   ›",review,cap,review.Contains(mouse)||s.Missing>0?AtlasGold:paper,false,true);
            string info=CurrentTab && owner.storageHint!=null?owner.storageHint:CurrentTab && owner.storagePaused?"Verifying layout · last scan shown":!setup.MyStash?"Scanning disabled in Settings":s.Capacity==0?"Scroll through storage to scan":
                stockPage==1?s.History.Count==0?"No complete scans yet":$"{CountLabel(s.History.Count,"complete scan")}   ·   Last complete {s.History[^1].Seen:dd MMM, HH:mm}":
                $"{s.Used} / {s.Capacity} occupied   ·   {s.Slots.Count} {(weaponView?"weapons":"stacks")} valued   ·   Scanned {s.Seen:HH:mm}";
            int tabWidth=Small?76:Math.Clamp(Inner/8,91,140);
            int headerY=StockHeader+(StockMeta-30)/2;
            Link("General",new(Pad,headerY,tabWidth-4,30),()=>SelectStorage(false),!weaponView);
            Link("Weapons",new(Pad+tabWidth,headerY,tabWidth-4,30),()=>SelectStorage(true),weaponView);
            int metaLeft=Pad+2*tabWidth+6;
            bool both=owner.storage.Capacity>0 && owner.weaponStorage.Capacity>0;
            int bothWidth=both?Math.Clamp(Inner/4,170,290):0;
            int metaWidth=review.Left-metaLeft-bothWidth;
            if(metaWidth<395 && s.Capacity>0 && stockPage!=1 && setup.MyStash &&
                (!CurrentTab || owner.storageHint==null && !owner.storagePaused))
                info=metaWidth<165?$"{s.Used}/{s.Capacity} · {s.Seen:HH:mm}":$"{s.Used}/{s.Capacity} occupied · {s.Seen:HH:mm}";
            Label(info,new(metaLeft,StockHeader,metaWidth,StockMeta),cap,paper);
            if(both){
                int left=review.Left-bothWidth;
                bool estimate=!owner.storage.Complete || !owner.weaponStorage.Complete ||
                    owner.storage.Cached.Count+owner.weaponStorage.Cached.Count>0;
                int labelWidth=bothWidth<280?60:131;
                Label((estimate?"≈ ":"")+(bothWidth<280?"Both":"Both · vendor"),new(left,StockHeader,labelWidth,StockMeta),cap,AtlasGold);
                AtlasMoney(g,owner.storage.Vendor+owner.weaponStorage.Vendor,
                    new(left+labelWidth,StockHeader,bothWidth-labelWidth-4,StockMeta),px,false,paper,true,compact:true);
            }
            int top=StockHeader+StockMeta;
            int y=StockControls;
            stockEnd=0;
            if(stockPage==1){
                g.FillRectangle(rail,Pad,top,Inner,Height-top-36);
                int button=Small?72:80;
                foreach(int d in new[]{7,30})Link(d+" days",new(RightEdge-15-(d==7?button*2+5:button),top+14,button,StockButton),
                    ()=>{Days=d;Invalidate();},Days==d);
                DrawHistory(g,s,top+StockButton+30,px,cap,paper,soft);
                if(!overlay)Label("Each bar uses the last complete scan of the day. Striped bars have no scan.",
                    new(Pad,Height-35,Inner,34),cap,soft);
                return;
            }
            bool priced=setup.Market && data.Length>0;
            long extra=stock.Sum(h=>h.Profit.extra);
            int aboveCount=stock.Count(h=>h.Profit.extra>0);
            int pad=Small?9:Math.Min(28,Inner/44);
            DashBox(g,new(Pad,top,Inner,StockCards),AtlasRail,AtlasRule,6);
            for(int i=0;i<3;i++){
                int x=Pad+pad+Inner*i/3,w=Inner/3-pad*2;
                if(i>0)g.DrawLine(rule,x-pad,top+StockCards/5,x-pad,top+StockCards*4/5);
                string t=i==0?!s.Complete?"Vendor subtotal":s.Cached.Count>0?"Estimated vendor value":"Vendor value":i==1?"With player bids":"Extra above vendor";
                Label(t,new(x,top+StockCards/8,w,StockCards/3),cap,soft);
                var value=new Rectangle(x,top+StockCards*4/10,w,StockCards/2);
                if(s.Capacity==0 || i!=0 && !priced)Label("—",value,px+3,soft);
                else AtlasMoney(g,i==0?s.Vendor:i==1?s.Vendor+extra:extra,value,i==1?px*9/5:px*3/2,false,i==2?green:paper,true,compact:true,gain:i==2);
            }
            if(stockPage==2){
                int columns=weaponView?5:10,percent=60/columns;
                int cell=Math.Max(24,StockRow*2/3);
                int visible=Math.Max(1,(Height-y-38)/cell);
                stockEnd=Math.Max(0,(s.GridSize+columns-1)/columns-visible);
                stockOffset=Math.Min(stockEnd,stockOffset);
                for(int r=0;r<visible;r++)for(int col=0;col<columns;col++){
                    int id=(r+stockOffset)*columns+col+1;
                    if(id>s.GridSize)break;
                    var rect=new Rectangle(SX(col*percent),y+cell*r,Inner*percent/100-3,cell-3);
                    bool ok=s.Slots.TryGetValue(id,out var slot);
                    bool cached=s.Cached.Contains(id);
                    DashBox(g,rect,cached?Color.FromArgb(62,49,29):ok?Color.FromArgb(31,53,43):Color.FromArgb(42,40,37),rule.Color);
                    if(!s.SavedScan && (cached || (!ok && ActiveScan?.Unresolved.Contains(id)==true))){
                        AlertIcon(g,new(rect.X+1,rect.Bottom-15,14,14));
                        if(ActiveScan is { } scan && scan.ReviewIcon(id) is string key)
                            hits.Add((rect,()=>CorrectSlot(scan,id,key)));
                    }
                    if(id==reviewId)g.DrawRectangle(Pens.Wheat,rect);
                    Label(id.ToString(),rect,cap,cached?Color.Wheat:ok?green:soft,true);
                    if(rect.Contains(mouse) && ok)Label(slot.Name+" × "+slot.Units,new(SX(63),y+cell*4,Inner*36/100,cell),px,paper);
                }
                string[] help={"Green = confirmed","Grey = unread or empty",s.Cached.Count>0?$"Gold = cached ({s.Cached.Count})":"Scroll through "+StoreName+".",s.SavedScan?"Saved scan · Rescan to refresh.":ActiveScan?.Unresolved.Count>0?"Click a red ! to review.":weaponView?"Keep weapon slots uncovered.":"Scroll first, then hover only red ! slots."};
                for(int i=0;i<help.Length;i++)Label(help[i],new(SX(63),y+i*cell,Inner*36/100,cell),cap,i==0?green:soft);
                if(toReview>0)Link("Next unverified slot",new(SX(63),y+cell*5,Inner*34/100,StockButton),()=>{
                    for(int i=0;i<s.GridSize;i++){
                        reviewId=reviewId%s.GridSize+1;
                        if(s.Cached.Contains(reviewId) || (ActiveScan?.Unresolved.Count>0?ActiveScan.Unresolved.Contains(reviewId):
                            !s.Slots.ContainsKey(reviewId)))break;
                    }
                    stockOffset=Math.Clamp((reviewId-1)/columns-visible/2,0,stockEnd);
                    Invalidate();
                });
                if(CurrentTab && setup.MyStash)Link("Rescan stash",new(SX(63),y+cell*7,Inner*34/100,StockButton),
                    ()=>{owner.RestartStorage(fresh:true,weapons:weaponView);Dismiss?.Invoke();});
                return;
            }
            if(compactDetails && !SideDetails && shownStock.Length>0){
                DrawItemDetails(g,Picked,new(Pad,y+StockButton+8,Inner,Height-y-StockButton-(overlay?44:18)),true);
                return;
            }
            bool shortTabs=TableWidth<900;
            string[] filters={shortTabs?"Wanted":"Wanted items","Above vendor","All items",shortTabs?"No bid":"No bid price"};
            int[] counts={stock.Count(h=>h.Demand>0),aboveCount,stock.Length,stock.Count(h=>!(h.Best?.Price>0))};
            int tabsWidth=Math.Min(SearchLeft-Pad-8,px*43);
            int[] portions=shortTabs?new[]{0,24,55,79,100}:new[]{0,26,54,75,100};
            for(int j=0;j<filters.Length;j++){
                int k=j;
                int left=Pad+tabsWidth*portions[k]/100,right=Pad+tabsWidth*portions[k+1]/100;
                Link(filters[k]+"  "+counts[k],new(left,y,right-left-4,StockButton),
                    ()=>{selectedFilter=true;stockFilter=k;stockOffset=0;RefreshStorage();},stockFilter==k,stockFilter==k);
            }
            DashBox(g,new(SearchLeft,y,TableRight-SearchLeft,StockButton),query.BackColor,query.Focused?AtlasGold:rule.Color);
            int cy=y+StockButton/2;
            using var glass=new Pen(soft,1.5f);
            g.DrawEllipse(glass,SearchLeft+11,cy-7,11,11);
            g.DrawLine(glass,SearchLeft+20,cy+3,SearchLeft+26,cy+9);
            hits.Add((new Rectangle(SearchLeft,y,TableRight-SearchLeft,StockButton),()=>query.Focus()));
            DrawStockTable(g,priced);
        }
    }
}
