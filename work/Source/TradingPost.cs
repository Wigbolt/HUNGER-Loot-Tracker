// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using static MarketRules;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    TradePanel atlasTrade,atlasStorage;
    void LayoutTrading(Rectangle bounds){
        if(page==4){
            if(atlasStorage==null){atlasStorage=new TradePanel(this,null,false,true);Controls.Add(atlasStorage);}
            atlasStorage.Bounds=bounds;
            atlasStorage.Show();
            atlasStorage.BringToFront();
            atlasStorage.Reload();
        }else atlasStorage?.Hide();
        if(page!=3){atlasTrade?.Hide();return;}
        if(atlasTrade==null){
            atlasTrade=new TradePanel(this,null,false);
            Controls.Add(atlasTrade);
        }
        atlasTrade.Bounds=bounds;
        atlasTrade.Show();
        atlasTrade.BringToFront();
        atlasTrade.Reload();
    }
    void RefreshTrading(){
        if(atlasTrade?.Visible==true)atlasTrade.Reload();
        if(atlasStorage?.Visible==true)atlasStorage.Reload();
        recipeBook?.marketView?.Reload();
        if(atlasBook?.Visible==true)atlasBook.Sync();
        recipeBook?.SyncAssistant();
    }
    static string CompanionLink(Bid offer){
        if(string.IsNullOrEmpty(offer?.ItemId) || offer.Side is not ("buy" or "sell"))return null;
        // The site's tabs describe the visitor's action, not the order's side.
        return TradeUrl+"?tab="+(offer.Side=="buy"?"sell":"buy")+"&item="+Uri.EscapeDataString(offer.ItemId);
    }
    sealed partial class TradePanel:UserControl {
        readonly Loot owner;
        readonly bool overlay;
        readonly TextBox query=new(){BorderStyle=BorderStyle.None,ForeColor=AtlasPaper,BackColor=Color.FromArgb(21,21,20),
            PlaceholderText="Search items",AccessibleName="Search Trading Post"};
        readonly Timer clock=new();
        readonly List<(Rectangle rect,Action click)> hits=new();
        readonly Dictionary<(string,int),Bitmap> art=new();
        Font searchFont;
        public Action Dismiss;
        string side="",selected,error;
        string focusedItem;
        int hitVersion;
        void ClearHits(){
            hitVersion++;
            hits?.Clear();
        }
        ILookup<string,Bid> byName;
        bool wishlist,above;
        int offset,levelOffset;
        long orderCount;
        Point mouse=new(-1,-1);
        Bid[] data=Array.Empty<Bid>(),levels=Array.Empty<Bid>();
        string[] names=Array.Empty<string>();
        Bid chosen;
        int Pad=>StorageList?(overlay?Math.Clamp(Width/40,12,48):Math.Clamp(Width/50,10,24)):overlay?Math.Clamp(Width/35,12,56):Parent==owner?owner.AtlasMargin:1;
        int Inner=>Width-2*Pad;
        int Gutter=>Small?8:Math.Clamp(Inner/80,10,26);
        bool Spacious=>overlay && Width>=960 && Height>=650;
        int Header=>Spacious?Height*8/100:Height<620?54:68;
        int SearchH=>Spacious?Math.Clamp(Height*6/100,39,58):39;
        int Hero=>Spacious?Math.Min(Width/18,Height/10):Small?44:Height>=700?72:60;
        int Split=>Pad+Inner*(Small?380:Spacious?335:350)/1000;
        int TopY=>Header+(Height>=700?8:0);
        int BottomY=>Height-(overlay?36:16);
        int StartY=>TopY+10+SearchH+(Spacious?Height/20:Small?28:40);
        bool Small=>Inner<850;
        int RowH=>Spacious?Math.Clamp(Height*8/100,50,82):Height<620?48:Height<740?57:66;
        int Capacity=>Math.Max(1,(BottomY-StartY-8)/RowH);
        int LevelY=>TopY+10+SearchH+Hero+(Height<620?42:60)+(Compare?MetricsH:0);
        int MetricsH=>Height<620?55:Spacious?Math.Clamp(Height/11,70,108):78;
        int OrderRoom=>TotalY-SliderH-LevelY-SummaryGap;
        int LevelCount=>Math.Max(1,OrderRoom/(Small?42:Spacious?Math.Clamp(Height/18,44,60):46));
        int LevelH=>Math.Clamp(OrderRoom/LevelCount,38,Small?50:Spacious?68:56);
        bool StackAction=>Width-Pad-Split-Gutter<540;
        int SummaryGap=>Spacious?16:10;
        int TotalH=>StackAction?111:Spacious?Math.Clamp(Height/10,76,106):86;
        int TotalY=>BottomY-TotalH;
        long quantity=1,available;
        long? stashQuantity;
        int stashVendor;
        bool dragging;
        int SliderH=>available>1?(Spacious?48:36):0;
        Rectangle SliderRow=>new(Split+Gutter,TotalY-SliderH,Width-Pad-Split-Gutter,SliderH);
        Rectangle SliderTrack{
            get{
                var row=SliderRow;
                int left=row.Left+(Small?74:Spacious?142:112);
                return new(left,row.Top,row.Right-left-(Small?32:48)-Math.Max(Small?86:112,(available.ToString().Length*2+3)*(Small?8:11)),row.Height);
            }
        }
        void UpdateRange(bool reset){
            available=levels.Where(o=>o.Side==chosen?.Side && o.Price>0).Sum(o=>(long)o.Quantity);
            if(StorageMode && chosen?.Side=="buy"){
                available=Math.Min(available,stockLimit);
                // Follow profitable demand until the user picks a quantity. A partial
                // rescan can cap that choice temporarily, including at zero.
                long preferred=stashQuantity ?? levels.Where(b=>b.Side=="buy" && b.Price>stashVendor).Sum(b=>(long)b.Quantity);
                quantity=preferred>0?Math.Min(available,preferred):available;
            }else quantity=reset?(StorageMode?Math.Max(1,available):1):Math.Clamp(quantity,1,Math.Max(1,available));
            if(dragging && (reset || available<2)){dragging=false;Capture=false;}
        }
        void SetQuantity(long n){
            if(StorageMode && chosen?.Side=="buy" && available==0)return;
            quantity=Math.Clamp(n,1,Math.Max(1,available));
            if(StorageMode && chosen?.Side=="buy")stashQuantity=quantity;
            Invalidate();
        }
        void DragTo(int x){
            var track=SliderTrack;
            double fraction=Math.Clamp((x-track.Left-7d)/Math.Max(1,track.Width-14),0,1);
            SetQuantity(1+(long)Math.Round(fraction*(available-1)));
        }
        bool Compare=>Height>=490;
        void Choose(Bid bid){
            bool reset=bid.Side!=chosen?.Side;
            chosen=bid;
            UpdateRange(reset);
            ClampOffsets();
            error=null;
            Invalidate();
        }
        static bool Wanted(string name)=>needed.ContainsKey(name)||wishes.ContainsKey(name)||wishes.ContainsKey(Pin+name);
        static long? MarketVendor(string name)=>skins.TryGetValue(name,out var skin)
            ?skin.Items.FirstOrDefault(item=>item.Name==name)?.Price:ValueOf(name);
        static bool Premium(Bid b)=>b.Side=="buy" && MarketVendor(b.Name) is long price && b.Price>price;
        public TradePanel(Loot owner,string source,bool overlay,bool storage=false){
            StorageMode=storage;
            weaponView=storage && (overlay && owner.stashVisible?!owner.storageGeneral:
                owner.storage.Capacity==0 && owner.weaponStorage.Capacity>0);
            if(storage)query.PlaceholderText=query.AccessibleName="Search stash…";
            this.owner=owner;
            this.overlay=overlay;
            DoubleBuffered=ResizeRedraw=true;
            BackColor=AtlasInk;
            searchFont=UiFont.Pixels(storage?14:overlay?19:15);
            query.Font=searchFont;
            query.GotFocus+=delegate{Invalidate();};
            query.LostFocus+=delegate{Invalidate();};
            Controls.Add(query);
            focusedItem=source;
            query.Visible=source==null;
            selected=source;
            query.TextChanged+=delegate{stockOffset=offset=levelOffset=0;Reload();};
            clock.Tick+=delegate{Reload();};
            VisibleChanged+=delegate{clock.Enabled=Visible;if(Visible)Reload();};
            Reload();
        }
        protected override void OnDpiChangedAfterParent(EventArgs e){
            base.OnDpiChangedAfterParent(e);
            if(!StorageMode || !IsHandleCreated || searchFont==null)return;
            using var g=CreateGraphics();
            var old=searchFont;
            query.Font=searchFont=PanelFont(g,14);
            old.Dispose();
            LayoutStorageSearch();
            ClearHits();
            Invalidate();
        }
        public void FocusSearch(){
            if(focusedItem!=null || StorageMode){Focus();return;}
            query.Focus();query.SelectAll();
        }
        public void AllItems(){
            if(BackToStorage())return;
            focusedItem=null;
            query.Visible=true;
            wishlist=false;
            Filter("");
            offset=Math.Max(0,Array.IndexOf(names,selected));
            ClampOffsets();
            FocusSearch();
        }
        protected override void Dispose(bool disposing){
            if(disposing && !IsDisposed){
                clock.Dispose();
                searchFont.Dispose();
                foreach(var bmp in art.Values)bmp.Dispose();
            }
            base.Dispose(disposing);
        }
        protected override void OnResize(EventArgs e){
            ClearHits();
            base.OnResize(e);
            if(query==null || Width<350)return;
            if(StorageMode){
                if(SideDetails)compactDetails=false;
                LayoutStorageSearch();
                if(!StorageList)ClampOffsets();
                return;
            }
            query.SetBounds(Pad+38,TopY+10+(SearchH-query.PreferredHeight)/2,Split-Pad-Gutter-75,query.PreferredHeight);
            ClampOffsets();
        }
        void ClampOffsets(){
            offset=Math.Clamp(offset,0,Math.Max(0,names.Length-Capacity));
            levelOffset=Math.Clamp(levelOffset,0,Math.Max(0,levels.Length-LevelCount));
        }
        public void Reload()=>Reload(DateTimeOffset.UtcNow);
        void Reload(DateTimeOffset now){
            ClearHits();
            var next=DateTimeOffset.MaxValue;
            data=setup.Market?(owner.marketSnapshot??owner.localBids.Value).Values.SelectMany(v=>v)
                .Where(b=>TrackFresh(b,now,ref next)).ToArray():Array.Empty<Bid>();
            clock.Interval=(int)Math.Clamp(Math.Ceiling((next-now).TotalMilliseconds),1,15000);
            byName=data.ToLookup(b=>b.Name,StringComparer.OrdinalIgnoreCase);
            if(StorageMode && focusedItem==null){RefreshStorage();return;}
            if(focusedItem!=null){
                if(StorageMode){
                    stockLimit=0;
                    foreach(var entry in Store.Slots.Values){
                        if(entry.Name!=focusedItem)continue;
                        if(stockLimit==0)stashVendor=entry.Price;
                        stockLimit+=entry.Units;
                    }
                }
                names=new[]{focusedItem};
                selected=focusedItem;
                SetLevels(false);
                return;
            }
            string q=query.Text.Trim();
            var results=data.Where(b=>(side==""||side==b.Side) && (!wishlist || Wanted(b.Name)) &&
                (!above || Premium(b)) && b.Name.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
            byName=results.ToLookup(b=>b.Name,StringComparer.OrdinalIgnoreCase);
            orderCount=OrderCount(results);
            names=results.GroupBy(b=>b.Name,StringComparer.OrdinalIgnoreCase).OrderByDescending(g=>g.Key.Equals(q,StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(g=>OrderCount(g)).ThenBy(g=>g.Key).Select(g=>g.Key).ToArray();
            if(!names.Contains(selected)){selected=names.FirstOrDefault();offset=0;}
            SetLevels(false);
        }
        void SetLevels(bool reset){
            // A queued click could restore an old order before OnPaint rebuilds the row handlers.
            ClearHits();
            var old=chosen;
            levels=(selected==null?Enumerable.Empty<Bid>():byName[selected]).Where(b=>(side==""||side==b.Side) && (!above||Premium(b)))
                .OrderBy(b=>b.Side=="buy"?0:1).ThenBy(b=>b.Price==0)
                .ThenBy(b=>b.Side=="buy"?-b.Price:b.Price).ThenBy(b=>b.Negotiable).ToArray();
            chosen=reset?null:levels.FirstOrDefault(b=>old!=null && b.ItemId==old.ItemId && b.Side==old.Side &&
                b.Price==old.Price && b.Negotiable==old.Negotiable);
            if(chosen==null){chosen=levels.FirstOrDefault();levelOffset=0;}
            bool changed=reset || chosen?.Side!=old?.Side || chosen?.Name!=old?.Name;
            UpdateRange(changed);
            if(changed)error=null;
            ClampOffsets();
            Invalidate();
        }
        void SelectItem(int i){
            if(i<0 || i>=names.Length)return;
            selected=names[i];
            offset=Math.Clamp(offset,Math.Max(0,i-Capacity+1),i);
            SetLevels(true);
        }
        void Filter(string s){side=s;above=false;offset=0;Reload();}
        void OpenCompanion(){
            var url=CompanionLink(chosen);
            if(url==null || !Fresh(chosen,DateTimeOffset.UtcNow)){Reload();return;}
            Visit(url);
        }
        Action<string> navigate=url=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});
        void Visit(string url){
            try{
                navigate(url);
            }catch(Exception e) when(e is System.ComponentModel.Win32Exception or InvalidOperationException){
                error="Could not open your browser.";Invalidate();
            }
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.Escape && BackToStorage())return true;
            int delta=key switch{Keys.Up=>-1,Keys.Down=>1,Keys.PageUp=>-Capacity,Keys.PageDown=>Capacity,_=>0};
            if(StorageList && delta!=0){ScrollStock(delta);return true;}
            if(delta==0 || names.Length==0)return base.ProcessCmdKey(ref msg,key);
            if(focusedItem!=null){
                if(levels.Length==0)return true;
                int index=Math.Clamp(Array.IndexOf(levels,chosen)+Math.Sign(delta)*(Math.Abs(delta)>1?LevelCount:1),0,levels.Length-1);
                Choose(levels[index]);
                levelOffset=Math.Clamp(levelOffset,Math.Max(0,index-LevelCount+1),index);
                Invalidate();
                return true;
            }
            SelectItem(Math.Clamp(Array.IndexOf(names,selected)+delta,0,names.Length-1));
            return true;
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            if(StorageList){ScrollStock(-Math.Sign(e.Delta)*2);return;}
            if(SliderH>0 && SliderRow.Contains(e.Location)){
                SetQuantity(quantity+Math.Sign(e.Delta));return;
            }
            if(focusedItem==null && e.X<Split)offset-=Math.Sign(e.Delta)*2;
            else levelOffset-=Math.Sign(e.Delta);
            ClampOffsets();Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(StorageList || e.Button!=MouseButtons.Left || SliderH==0 || !SliderTrack.Contains(e.Location))return;
            dragging=true;
            Capture=true;
            DragTo(e.X);
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture)dragging=false;
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            if(dragging && e.Button==MouseButtons.Left){
                DragTo(e.X);
                dragging=false;
                Capture=false;
            }
            base.OnMouseUp(e);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(StorageList && stockPage!=0){
                Cursor=hits.Any(h=>h.rect.Contains(e.Location))?Cursors.Hand:Cursors.Default;
                mouse=e.Location;Invalidate();return;
            }
            if(dragging){DragTo(e.X);return;}
            if(!StorageList && SliderH>0 && SliderTrack.Contains(e.Location)){Cursor=Cursors.Hand;mouse=e.Location;return;}
            var hit=hits.Find(h=>h.rect.Contains(e.Location));
            Cursor=hit.click!=null?Cursors.Hand:Cursors.Default;
            if(hit.rect!=hits.Find(h=>h.rect.Contains(mouse)).rect)Invalidate();
            mouse=e.Location;
        }
        protected override void OnMouseLeave(EventArgs e){mouse=new(-1,-1);Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseClick(MouseEventArgs e){
            mouse=e.Location;
            if(dragging)return;
            if(e.Button==MouseButtons.Left)hits.Find(h=>h.rect.Contains(e.Location)).click?.Invoke();
        }
        void Tile(Graphics g,string item,int x,int y,int size){
            if(!art.TryGetValue((item,size),out var icon)){
                if(art.Count>=160){foreach(var image in art.Values)image.Dispose();art.Clear();}
                art[(item,size)]=icon=new Bitmap(size,size);
                using var canvas=Graphics.FromImage(icon);
                PriceLayer.Tile(canvas,new(0,0,size,size),item);
            }
            g.DrawImageUnscaled(icon,x,y);
        }
        static long OrderCount(IEnumerable<Bid> rows)=>rows.Sum(o=>(long)o.Count);
        static string CountLabel(long n,string label)=>n+" "+label+(n==1?"":"s");
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            ClearHits();
            if(Width<400 || Height<320)return;
            DrawPanel(g);
            if(overlay)OverlayFrame(g,ClientRectangle);
        }
        void DrawPanel(Graphics g){
            int gutter=Gutter;
            int x=Split+gutter,w=Width-Pad-x,left=Split-Pad-gutter,top=TopY;
            int px=Small?13:Spacious?Math.Clamp(Height/48,16,23):16,cap=Small?11:Math.Max(12,px*7/10);
            if(StorageList){DrawStorage(g);return;}
            g.Clear(AtlasInk);
            var paper=AtlasPaper;
            var soft=AtlasSoft;
            var mint=ProfitInk;
            using var rule=new Pen(AtlasRule);
            using var gold=new SolidBrush(AtlasGold);
            using var surface=new SolidBrush(AtlasRail);
            using var active=new SolidBrush(Color.FromArgb(56,46,31));
            using var hover=new SolidBrush(Color.FromArgb(47,46,42));
            void Money(long amount,Rectangle box,int size,Color ink,bool signed=false,bool right=false){
                bool gain=signed && amount>0 && ink==ProfitInk;
                if(signed && amount!=0 && !gain){
                    int space=Math.Min(size,box.Width/7);
                    Caption(g,amount<0?"−":"+",new(box.X,box.Y,space,box.Height),space,ink,true);
                    box.X+=space;
                    box.Width-=space;
                }
                AtlasMoney(g,Math.Abs(amount),box,size,right,ink,!right,compact:true,gain:gain);
            }
            void Highlight(Rectangle r,bool on){
                g.FillRectangle(on?active:r.Contains(mouse)?hover:surface,r);
                if(on)g.FillRectangle(gold,r.X,r.Y,3,r.Height);
            }
            void Button(Rectangle r,string text,bool on,Action click,bool outline=false){
                hits.Add((r,click));
                bool hot=r.Contains(mouse);
                DashBox(g,r,on?active.Color:hot?hover.Color:AtlasRail,on?AtlasGold:hot?AtlasSoft:AtlasRule);
                Caption(g,text,r,outline?cap+1:Math.Min(px-1,18),on?AtlasGold:hot?paper:soft,true,false,true);
            }
            void Bar(int edge,int start,int total,int visible,int first,int h){
                if(total<=visible)return;
                int size=visible*h,thumb=Math.Max(22,size*visible/total);
                using var track=new SolidBrush(Color.FromArgb(18,Color.White));
                g.FillRectangle(track,edge,start,5,size);
                g.FillRectangle(gold,edge,start+(size-thumb)*first/(total-visible),5,thumb);
                hits.Add((new Rectangle(edge-3,start,13,size),()=>{
                    int pos=(int)Math.Round((mouse.Y-start-thumb/2d)*(total-visible)/(size-thumb));
                    if(edge<Split)offset=pos;else levelOffset=pos;
                    ClampOffsets();Invalidate();
                }));
            }
            int age=data.Length==0?0:(int)(DateTimeOffset.UtcNow-data.Min(o=>o.Captured)).TotalMinutes;
            string updated=data.Length==0?"No data":age==0?"Just now":$"{age} min ago";
            var ageColor=age>=10?Color.LightSalmon:soft;
            int header=Header;
            Caption(g,"Trading Post",new(Pad,0,Width-Pad*2-140,header),Small?23:Spacious?Math.Min(34,header/2):29,paper,true);
            if(overlay)Button(new(Width-Pad-114,(header-34)/2,114,34),StorageMode?"Esc   Back":"Esc   Close",false,()=>{if(!BackToStorage())Dismiss?.Invoke();},true);
            g.DrawLine(rule,overlay?0:Pad,header-1,overlay?Width:Width-Pad,header-1);
            if(focusedItem!=null){
                var back=new Rectangle(Pad,top+10,left,SearchH);
                Button(back,StorageMode?"‹  My Stash":"‹  All items",false,AllItems,true);
                var orders=byName[focusedItem];
                int y=StartY-12;
                g.FillRectangle(surface,Pad,y,left,32);
                g.FillRectangle(gold,Pad,y,3,32);
                Caption(g,StorageMode?$"IN STASH   ·   {stockLimit}":Wanted(focusedItem)?"MARKET DETAILS   ·   WISHLIST":"MARKET DETAILS",new(Pad+10,y,left-16,32),cap,AtlasGold);
                y+=Spacious?52:34;
                foreach(string kind in new[]{"buy","sell"}){
                    var group=orders.Where(o=>o.Side==kind).ToArray();
                    long count=OrderCount(group);
                    g.DrawLine(rule,Pad,y,Pad+left,y);
                    Caption(g,kind=="buy"?"Demand":"Supply",new(Pad,y+7,left,28),px,paper,true);
                    long units=group.Sum(o=>(long)o.Quantity);
                    string none=kind=="buy"?"No one is buying this item":"No one is selling this item";
                    Caption(g,count==0?none:CountLabel(count,"order")+$"   ·   {units} {(units==1?"unit":"units")}",new(Pad,y+35,left,26),px-1,soft);
                    y+=Small?66:82;
                }
                g.DrawLine(rule,Pad,y,Pad+left,y);
                Caption(g,data.Length==0?updated:$"Updated {data[0].Captured.ToLocalTime():HH:mm}   ·   {updated}",new(Pad,y+8,left,30),px-2,ageColor);
            }else{
                DashBox(g,new(Pad,top+10,left,SearchH),Color.FromArgb(21,21,20),query.Focused?AtlasGold:AtlasRule);
                int cy=top+10+SearchH/2;
                g.DrawEllipse(Pens.Silver,Pad+12,cy-8,13,13);
                g.DrawLine(Pens.Silver,Pad+23,cy+3,Pad+29,cy+9);
                hits.Add((new Rectangle(Pad,cy-18,36,36),FocusSearch));
                if(query.TextLength>0)Button(new(Split-gutter-34,top+10+(SearchH-30)/2,30,30),"×",false,()=>{query.Clear();FocusSearch();});
                var info=new Rectangle(Pad,top+10+SearchH,left,StartY-top-10-SearchH);
                int fs=left<255?11:left<335?12:px-2;
                var counts=info;
                counts.Width-=fs*6;
                Caption(g,CountLabel(names.Length,"item")+" · "+CountLabel(orderCount,"order"),counts,fs,soft);
                Caption(g,updated,info,fs,ageColor,right:true);
                for(int i=offset;i<Math.Min(names.Length,offset+Capacity);i++){
                    int index=i,y=StartY+(i-offset)*RowH;
                    string item=names[i];
                    var rect=new Rectangle(Pad,y,left-9,RowH-1);
                    hits.Add((rect,()=>SelectItem(index)));
                    g.DrawLine(rule,Pad,rect.Bottom,rect.Right,rect.Bottom);
                    Highlight(rect,item==selected);
                    int size=RowH-14;
                    Tile(g,item,Pad+7,y+7,size);
                    int tx=Pad+size+18;
                    var group=byName[item];
                    long buys=OrderCount(group.Where(o=>o.Side=="buy")),sells=OrderCount(group.Where(o=>o.Side=="sell"));
                    Caption(g,item,new(tx,y+2,rect.Right-tx-5,RowH/2),px-1,item==selected?AtlasGold:paper,true);
                    Caption(g,$"{buys} buy  ·  {sells} sell",new(tx,y+RowH/2,rect.Right-tx-10,RowH/2-3),Math.Min(px-2,15),soft);
                    if(Wanted(item))WishStar(g,rect.Right-10,y+RowH*3/4,6);
                }
                Bar(Pad+left-7,StartY,names.Length,Capacity,offset,RowH);
            }
            int step=w/4;
            int k=0;
            foreach(var pair in new[]{("",Small?"All":"All orders"),("buy","Buyers"),("sell","Sellers")}){
                Button(new(x+k++*step,top+10,step-5,SearchH),pair.Item2,side==pair.Item1&&!above,()=>Filter(pair.Item1));
            }
            Button(new(x+3*step,top+10,w-3*step,SearchH),Small?"Bid > vendor":"Bids > vendor",above,()=>{above=!above;side=above?"buy":"";offset=0;Reload();});
            if(focusedItem==null)Button(new(Width-Pad-(overlay?250:124),(header-34)/2,124,34),"☆  Wishlist",wishlist,()=>{wishlist=!wishlist;offset=0;Reload();});
            if(error!=null)Caption(g,error,new(overlay?Width/2+120:x,BottomY,overlay?Width/2-120-Pad:w,Height-BottomY),13,Color.LightSalmon,right:true);
            if(!setup.Market){
                AtlasTitle(g,"Trading Post is off",new(x,top+76,w,42),Small?21:28);
                Caption(g,"Enable market data in Settings › Trading Post.",new(x,top+122,w,38),px,soft);
                return;
            }
            if(chosen==null){
                AtlasTitle(g,data.Length==0?"Market unavailable":selected??"No matching offers",new(x,top+76,w,42),Small?21:28);
                DashText(g,data.Length==0?"Waiting for fresh Trading Post data.":
                    selected==null?"Try a different search or filter.":byName[selected].Any()?"No orders match this filter.":"No active orders for this item.",new(x,top+122,w,38),px,AtlasSoft);
                if(data.Length>0 && selected!=null)return;
                Button(new(x,top+178,Math.Min(256,w),42),data.Length==0?"Open HUNGER Companion ↗":"Clear filters",false,()=>{
                    if(data.Length==0)Visit(TradeUrl);
                    else{wishlist=false;query.Clear();Filter("");}
                });
                return;
            }
            int icon=Hero,ty=top+10+SearchH+(Height<620?5:10);
            long? vendor=MarketVendor(selected);
            Tile(g,selected,x,ty,icon);
            int vx=x+icon+(Small?9:14);
            long ordersShown=OrderCount(levels);
            string detail=CountLabel(ordersShown,"order")+(ordersShown>levels.Length?" in "+CountLabel(levels.Length,"group"):"");
            int titlePx=Spacious?Math.Min(34,icon/2):Small?18:24;
            var titleBox=new Rectangle(vx,ty,x+w-vx,icon*2/3);
            using(var font=PanelFont(g,titlePx,UiFont.Weight.Bold)){
                int needed=TextRenderer.MeasureText(g,selected,font,Size.Empty,TextFormatFlags.NoPadding).Width;
                int fit=Math.Clamp(titlePx*titleBox.Width/Math.Max(1,needed),Math.Min(px,titlePx),titlePx);
                if(needed*fit>titlePx*titleBox.Width){
                    using var wrapped=PanelFont(g,Math.Min(fit,Math.Max(11,icon/3)),UiFont.Weight.Bold);
                    TextRenderer.DrawText(g,selected,wrapped,new Rectangle(vx,ty,titleBox.Width,icon>=70?icon-cap-6:icon),paper,
                        TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
                    if(icon>=70)Caption(g,detail,new(vx,ty+icon-cap-6,titleBox.Width,cap+6),cap,soft);
                }else{
                    Caption(g,selected,titleBox,fit,paper,true);
                    Caption(g,detail,new(vx,titleBox.Bottom-2,titleBox.Width,icon-titleBox.Height+3),cap,soft);
                }
            }

            bool sell=chosen.Side=="buy";
            var best=levels.FirstOrDefault(b=>b.Side==chosen.Side && b.Price>0);
            long? delta=best?.Price-vendor;
            Color Accent(long? change)=>change==null || change==0?paper:
                change>0?(sell?mint:Color.Wheat):(sell?Color.LightSalmon:mint);
            string direction=sell?"Profit":"Cost";
            if(Compare){
                int inset=Height<620?3:7;
                int y=ty+icon+inset*2,h=MetricsH-2*inset;
                int a=x+w*28/100,b=x+w*56/100,pad=Small?6:Spacious?17:11;
                var frame=new Rectangle(x,y-inset,w-1,MetricsH);
                g.FillRectangle(surface,frame);
                g.DrawLine(rule,a,frame.Top,a,frame.Bottom);
                g.DrawLine(rule,b,frame.Top,b,frame.Bottom);
                void Summary(int start,int end,string label,long? amount,bool signed=false){
                    Caption(g,label,new(start,y,end-start-(signed && vendor>0 && amount.HasValue?Math.Min((end-start)/2,cap*6):0),h/3),cap,soft);
                    var area=new Rectangle(start,y+h/3,end-start,h*2/3);
                    var color=signed?Accent(amount):paper;
                    if(signed && vendor>0 && amount.HasValue){
                        string diff=(amount.Value*100d/vendor.Value).ToString("+0.#;-0.#;0")+"%";
                        Caption(g,diff,new(start,y,end-start,h/3),cap,color,right:true);
                        Money(amount.Value,area,px+2,color,true);
                        return;
                    }
                    if(amount.HasValue)Money(amount.Value,area,Spacious?px+4:px+1,color,signed);
                    else Caption(g,"—",area,px,soft);
                }
                Summary(x+pad,a-pad,Small?"Vendor":"Vendor each",vendor);
                Summary(a+pad,b-pad,sell?(Small?"Highest bid":"Highest bid each"):(Small?"Lowest ask":"Lowest ask each"),best?.Price);
                string title=sell?(delta<0?"Loss":"Profit"):"Cost";
                Summary(b+pad,x+w-pad,Small?title:title+" vs vendor",delta,true);
            }
            int end=x+w-12;
            bool narrow=w<490;
            int fsRow=Spacious?Math.Min(px-1,LevelH/3):Small?12:14;
            bool showTotal=w>=745;
            int terms=x+w*21/100,expires=end-(Spacious?121:narrow?56:81);
            int unitEnd=expires-9-(showTotal?w/5:0);
            int qty=showTotal?x+w*44/100:unitEnd-(narrow?Math.Min(125,w*35/100):Math.Min(163,w*30/100));
            int qtyWidth=narrow?qty-terms:qty-(x+w*37/100);
            int qtyPx=fsRow;
            using(var measure=PanelFont(g,qtyPx)){
                int needed=levels.Max(o=>TextRenderer.MeasureText(g,o.Quantity.ToString(),measure,Size.Empty,TextFormatFlags.NoPadding).Width);
                if(needed+5>qtyWidth)qtyPx=Math.Max(9,qtyPx*(qtyWidth-4)/needed);
            }
            using var qtyFont=PanelFont(g,qtyPx);
            int heading=Height<620?26:34;
            g.FillRectangle(hover,x,LevelY-heading,w-9,heading);
            void Label(string s,int a,int b,bool right=false)=>Caption(g,s,new(a,LevelY-heading,b-a,heading),cap,AtlasGold,true,right);
            Label("Order",x+8,terms);
            if(!narrow)Label("Terms",terms,qty-qtyWidth);
            Label("Qty",qty-qtyWidth,qty,true);
            Label(narrow?"Each":"Price each",qty+6,unitEnd,true);
            if(showTotal)Label("Row total",unitEnd+6,expires-9,true);
            Label(levels.Any(o=>o.Count>1)?(narrow?"1st exp.":"First exp."):"Expires",expires,end,true);
            int visible=Math.Min(LevelCount,levels.Length-levelOffset);
            for(int i=levelOffset;i<levelOffset+visible;i++){
                var bid=levels[i];
                int y=LevelY+(i-levelOffset)*LevelH;
                var area=new Rectangle(x,y,w-9,LevelH-1);
                hits.Add((area,()=>Choose(bid)));
                g.DrawLine(rule,x,area.Bottom,area.Right,area.Bottom);
                Highlight(area,chosen==bid);

                string who=bid.Side=="buy"?"Buyer":"Seller";
                string term=bid.Price==0?"Open":bid.Negotiable?"Negotiable":"Fixed";
                int half=LevelH/2;
                int orderEnd=narrow?qty-qtyWidth:terms;
                Caption(g,who+(bid.Side==best?.Side && bid.Price==best.Price && !narrow?" · Best":""),new(x+6,y,orderEnd-x-6,half+2),fsRow,bid.Side==best?.Side && bid.Price==best.Price?AtlasGold:paper);
                Caption(g,CountLabel(bid.Count,"order"),new(x+6,y+half,orderEnd-x-6,half),fsRow-1,soft);
                if(!narrow)Caption(g,term,new(terms,y,qty-qtyWidth-terms,LevelH),fsRow-1,soft);
                TextRenderer.DrawText(g,bid.Quantity.ToString(),qtyFont,new Rectangle(qty-qtyWidth,y,qtyWidth,narrow?half:LevelH),paper,
                    (AtlasFlags & ~TextFormatFlags.EndEllipsis)|TextFormatFlags.Right);
                if(narrow)Caption(g,term,new(terms,y+half,qty-terms,half),11,soft,right:true);
                var box=new Rectangle(qty+9,y,unitEnd-qty-9,LevelH);
                if(bid.Price==0)Caption(g,"Open",box,fsRow,soft,right:true);
                else Money(bid.Price,box,fsRow+1,paper,false,true);
                if(showTotal){
                    var rowTotal=new Rectangle(unitEnd+9,y,expires-unitEnd-18,LevelH);
                    if(bid.Price==0)Caption(g,"—",rowTotal,fsRow,soft,right:true);
                    else Money((long)bid.Price*bid.Quantity,rowTotal,fsRow,paper,false,true);
                }
                var until=bid.Expires.ToLocalTime();
                Caption(g,until.ToString("dd MMM"),new(expires,y,end-expires,half+2),fsRow-1,paper,right:true);
                Caption(g,until.ToString("HH:mm"),new(expires,y+half,end-expires,half),fsRow-1,soft,right:true);
            }
            void Divider(int edge)=>g.DrawLine(rule,edge,LevelY-heading,edge,LevelY+visible*LevelH-1);
            Divider(terms-5);
            if(!narrow)Divider(qty-qtyWidth-4);
            Divider(qty+5);
            if(showTotal)Divider(unitEnd+5);
            Divider(expires-4);
            Bar(x+w-6,LevelY,levels.Length,LevelCount,levelOffset,LevelH);
            var quote=QuoteOrders(levels,chosen.Side,quantity);
            if(SliderH>0){
                var row=SliderRow;
                var track=SliderTrack;
                int cy=row.Top+row.Height/2;
                int radius=Spacious?8:6;
                int start=track.Left+7,finish=track.Right-7;
                int thumb=start+(int)Math.Round((finish-start)*(quantity-1d)/(available-1));
                Caption(g,Small?"Qty":"Quantity",new(x,row.Y,track.Left-x-34,row.Height),fsRow,soft);
                int size=Small?24:30;
                Button(new(track.Left-size-5,cy-size/2,size,size),"−",false,()=>SetQuantity(quantity-1),true);
                Button(new(track.Right+5,cy-size/2,size,size),"+",false,()=>SetQuantity(quantity+1),true);
                g.FillRectangle(Brushes.DimGray,start,cy-2,finish-start,4);
                using var accent=new SolidBrush(AtlasGold);
                g.FillRectangle(accent,start,cy-2,thumb-start,4);
                var state=g.Save();
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(accent,thumb-radius,cy-radius,2*radius,2*radius);
                g.Restore(state);
                int labelX=track.Right+size+10;
                Caption(g,$"{quantity} / {available}",new(labelX,row.Y,row.Right-labelX,row.Height),fsRow,paper,right:true);
            }
            int margin=Spacious?20:12;
            int actionWidth=StackAction?w-2*margin:Spacious?Math.Min(290,w/3):205;
            int actionHeight=StackAction?34:Spacious?48:40;
            var button=new Rectangle(x+w-margin-actionWidth,
                StackAction?BottomY-actionHeight-9:TotalY+(TotalH-actionHeight)/2,actionWidth,actionHeight);
            using var wash=new SolidBrush(AtlasRail);
            g.FillRectangle(wash,x,TotalY,w,TotalH);
            g.DrawRectangle(rule,x,TotalY,w-1,TotalH-1);
            int right=StackAction?x+w:button.Left-margin;
            int height=StackAction?button.Top-TotalY:TotalH;
            if(quote.units==0){
                string message=StorageMode && sell && stockLimit==0?"None in stash":available>0?"Total too large":"No listed price";
                Caption(g,message,new(x+margin,TotalY,right-x-margin,height),fsRow,soft);
            }else{
                long? extra=quote.total-vendor*quote.units;
                int middle=x+(right-x)/2;
                g.DrawLine(rule,middle,TotalY+margin,middle,TotalY+height-margin);
                void Amount(int left,int limit,string title,long? value,bool signed){
                    int width=limit-left-2*margin;
                    Caption(g,title,new(left+margin,TotalY+height/8,width,height/3),fsRow,soft);
                    var box=new Rectangle(left+margin,TotalY+height*4/9,width,height*4/9);
                    if(value.HasValue)Money(value.Value,box,px+3,signed?Accent(value):paper,signed);
                    else Caption(g,"Unknown",box,px,soft);
                }
                string title=sell?"You receive":"You pay";
                if(quote.units>1)title+=" for "+quote.units+" items";
                Amount(x,middle,title,quote.total,false);
                Amount(middle,right,(sell && extra<0?"Loss":direction)+" vs vendor",extra,true);
            }
            if(CompanionLink(chosen)!=null){
                hits.Add((button,OpenCompanion));
                DashBox(g,button,button.Contains(mouse)?Color.Wheat:AtlasGold,AtlasGold);
                Caption(g,sell?"Buyers on Companion ↗":"Sellers on Companion ↗",button,
                    Math.Clamp(button.Width/13,11,17),AtlasRail,true,false,true);
            }else Caption(g,"Link unavailable",button,fsRow,soft,right:true);
        }
    }
}
