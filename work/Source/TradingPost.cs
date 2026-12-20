// SPDX-License-Identifier: GPL-3.0-only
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
        readonly Timer clock=new(){Interval=15000};
        readonly List<(Rectangle rect,Action click)> hits=new();
        readonly Dictionary<(string,int),Bitmap> art=new();
        readonly Font searchFont;
        public Action Dismiss;
        string side="",selected,error;
        string focusedItem;
        ILookup<string,Bid> byName;
        bool wishlist,above;
        int offset,levelOffset,orderCount;
        Point mouse=new(-1,-1);
        Bid[] data=Array.Empty<Bid>(),levels=Array.Empty<Bid>();
        string[] names=Array.Empty<string>();
        Bid chosen;
        int Pad=>StorageList?(overlay?Math.Clamp(Width/40,12,48):Math.Clamp(Width/50,10,24)):overlay?Width/20:Parent==owner?owner.AtlasMargin:1;
        int Inner=>Width-2*Pad;
        int Gutter=>Small?12:Inner*35/1000;
        bool Spacious=>overlay && Width>=960 && Height>=590;
        int Header=>Spacious?Height*8/100:Height<620?54:68;
        int SearchH=>Spacious?Math.Clamp(Height*6/100,39,58):39;
        int Hero=>Spacious?Math.Min(Width*7/100,Height/8):Small?44:Height>=700?72:60;
        int Split=>Pad+Inner*(Small?380:Spacious?335:350)/1000;
        int TopY=>Spacious?Height*15/100-10:Header+(Height>=700?16:0);
        int BottomY=>Height-(Spacious?Height*7/100:overlay?24:16);
        int StartY=>TopY+10+SearchH+(Spacious?Height/20:Small?28:40);
        bool Small=>Inner<850;
        int RowH=>Spacious?Math.Clamp(Height*8/100,50,82):Height<620?48:Height<740?57:66;
        int Capacity=>Math.Max(1,(BottomY-StartY-8)/RowH);
        int LevelY=>Spacious?Height*48/100:TopY+(Small?140:176)+(Compare?(Height<620?55:82):0);
        int LevelH=>Spacious?Math.Clamp(Height/16,46,64):Small?44:49;
        bool StackAction=>Width-Pad-Split-Gutter<540;
        int SummaryGap=>Spacious?32:18;
        int TotalH=>StackAction?111:Spacious?106:86;
        int TotalY=>BottomY-TotalH;
        long quantity=1,available;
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
            if(StorageMode && chosen?.Side=="buy")available=Math.Min(available,stockLimit);
            quantity=reset?(StorageMode?Math.Max(1,available):1):Math.Clamp(quantity,1,Math.Max(1,available));
            if(dragging && (reset || available<2)){dragging=false;Capture=false;}
        }
        void SetQuantity(long n){
            quantity=Math.Clamp(n,1,Math.Max(1,available));
            Invalidate();
        }
        void DragTo(int x){
            var track=SliderTrack;
            double fraction=Math.Clamp((x-track.Left-7d)/Math.Max(1,track.Width-14),0,1);
            SetQuantity(1+(long)Math.Round(fraction*(available-1)));
        }
        bool Compare=>Height>=490;
        int LevelCount=>Math.Max(1,(TotalY-SliderH-LevelY-SummaryGap)/LevelH);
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
            if(storage)query.PlaceholderText=query.AccessibleName="Search stash…";
            this.owner=owner;
            this.overlay=overlay;
            DoubleBuffered=ResizeRedraw=true;
            BackColor=AtlasInk;
            searchFont=new Font(storage?"Segoe UI":"Georgia",storage?14:overlay?19:15,GraphicsUnit.Pixel);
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
            base.OnResize(e);
            if(query==null || Width<350)return;
            if(StorageMode){if(SideDetails)compactDetails=false;LayoutStorageSearch();return;}
            query.SetBounds(Pad+38,TopY+10+(SearchH-query.PreferredHeight)/2,Split-Pad-Gutter-75,query.PreferredHeight);
            ClampOffsets();
        }
        void ClampOffsets(){
            offset=Math.Clamp(offset,0,Math.Max(0,names.Length-Capacity));
            levelOffset=Math.Clamp(levelOffset,0,Math.Max(0,levels.Length-LevelCount));
        }
        public void Reload(){
            var now=DateTimeOffset.UtcNow;
            data=setup.Market?(owner.marketSnapshot??owner.localBids.Value).Values.SelectMany(v=>v).Where(b=>Fresh(b,now)).ToArray():Array.Empty<Bid>();
            byName=data.ToLookup(b=>b.Name);
            if(StorageMode && focusedItem==null){RefreshStorage();return;}
            if(focusedItem!=null){
                names=new[]{focusedItem};
                selected=focusedItem;
                SetLevels(false);
                return;
            }
            string q=query.Text.Trim();
            var results=data.Where(b=>(side==""||side==b.Side) && (!wishlist || Wanted(b.Name)) &&
                (!above || Premium(b)) && b.Name.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
            byName=results.ToLookup(b=>b.Name);
            orderCount=results.Sum(o=>o.Count);
            names=results.GroupBy(b=>b.Name).OrderByDescending(g=>g.Key.Equals(q,StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(g=>g.Sum(b=>b.Count)).ThenBy(g=>g.Key).Select(g=>g.Key).ToArray();
            if(!names.Contains(selected)){selected=names.FirstOrDefault();offset=0;}
            SetLevels(false);
        }
        void SetLevels(bool reset){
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
        void Visit(string url){
            try{
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});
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
        static int TextWidth(Graphics g,string text,int px){
            using var font=new Font("Georgia",px,GraphicsUnit.Pixel);
            return TextRenderer.MeasureText(g,text,font,Size.Empty,TextFormatFlags.NoPadding).Width;
        }
        static void Type(Graphics g,string text,Rectangle rect,int px,Color ink,bool right=false,bool center=false){
            using var font=new Font(text.Any(char.IsDigit)?"Segoe UI":"Georgia",px,GraphicsUnit.Pixel);
            if(px>=12 && text.Length>2 && text.All(c=>!char.IsLower(c)) && text.Any(char.IsUpper)){
                int[] widths=text.Select(c=>TextRenderer.MeasureText(g,c.ToString(),font,Size.Empty,TextFormatFlags.NoPadding).Width).ToArray();
                int gap=Math.Min(px/7,(rect.Width-widths.Sum())/(text.Length-1));
                if(gap>0){
                    int length=widths.Sum()+gap*(text.Length-1);
                    int x=right?rect.Right-length:center?rect.X+(rect.Width-length)/2:rect.X;
                    for(int i=0;i<text.Length;i++){
                        TextRenderer.DrawText(g,text[i].ToString(),font,new Rectangle(x,rect.Y,widths[i]+3,rect.Height),ink,AtlasFlags);
                        x+=widths[i]+gap;
                    }
                    return;
                }
            }
            TextRenderer.DrawText(g,text,font,rect,ink,AtlasFlags|(right?TextFormatFlags.Right:center?TextFormatFlags.HorizontalCenter:0));
        }
        static int Coins(Graphics g,long amount,Rectangle box,int px,Color ink,bool signed=false,bool right=false){
            long value=Math.Abs(amount);
            long[] parts={value/10000,value/100%100,value%100};
            string sign=!signed||amount==0?"":amount>0?"+":"−";
            for(;;px--){
                using var font=new Font("Segoe UI Semibold",px,GraphicsUnit.Pixel);
                int Measure(string s)=>s.Length==0?0:TextRenderer.MeasureText(g,s,font,Size.Empty,TextFormatFlags.NoPadding).Width;
                int gap=px/2,pad=px/5,width=sign==""?0:Measure(sign)+pad;
                var runs=new List<(int index,string text,int size)>();
                for(int i=0;i<3;i++){
                    if(parts[i]==0 && (i!=2||value!=0))continue;
                    string digits=parts[i].ToString();
                    int size=Measure(digits);
                    width+=px+pad+size+(runs.Count>0?gap:0);
                    runs.Add((i,digits,size));
                }
                if(width>box.Width && px>9)continue;
                int x=right?box.Right-width:box.X;
                void Draw(string text,int len){
                    TextRenderer.DrawText(g,text,font,new Rectangle(x,box.Y,len+3,box.Height),ink,AtlasFlags);
                    x+=len+pad;
                }
                if(sign!="")Draw(sign,Measure(sign));
                foreach(var run in runs){
                    g.DrawImageUnscaled(CoinSprite(run.index,px),x,box.Y+(box.Height-px)/2);
                    x+=px+pad;
                    Draw(run.text,run.size);
                    x+=gap-pad;
                }
                return width;
            }
        }
        static string CountLabel(int n,string label)=>n+" "+label+(n==1?"":"s");
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            hits.Clear();
            if(Width<400 || Height<320)return;
            int gutter=Gutter;
            int x=Split+gutter,w=Width-Pad-x,left=Split-Pad-gutter,top=TopY;
            int px=Small?13:Spacious?Math.Clamp(Width/75,16,24):16,cap=Small?11:Math.Max(12,px*7/10);
            var paper=Color.FromArgb(229,224,215);
            var soft=Color.FromArgb(190,182,168);
            var mint=Color.FromArgb(54,196,90);
            using var rule=new Pen(Color.FromArgb(78,75,70));
            using var gold=new SolidBrush(soft);
            if(StorageList){DrawStorage(g);return;}
            CompendiumSurface(g,ClientRectangle,overlay);
            void Highlight(Rectangle r,bool on){if(on || r.Contains(mouse))BookHighlight(g,r,on);}
            void Button(Rectangle r,string text,bool on,Action click,bool outline=false){
                hits.Add((r,click));
                bool hot=r.Contains(mouse);
                if(outline){
                    DashBox(g,r,hot?Color.FromArgb(66,63,57):Color.FromArgb(41,40,38),soft);
                    g.DrawRectangle(rule,Rectangle.Inflate(r,-3,-3));
                }
                if(on)Highlight(r,true);
                Type(g,Spacious&&!outline?text.ToUpperInvariant():text,r,outline?cap+1:Spacious?cap:px-1,on||hot||outline?paper:soft,false,true);
                if(on){
                    using var path=new System.Drawing.Drawing2D.GraphicsPath();
                    path.AddEllipse(r.X+4,r.Bottom-14,r.Width-8,22);
                    using var glow=new System.Drawing.Drawing2D.PathGradientBrush(path){
                        CenterColor=Color.FromArgb(85,Color.Wheat),SurroundColors=new[]{Color.FromArgb(0,Color.Wheat)}
                    };
                    g.FillPath(glow,path);
                    g.DrawLine(Pens.Wheat,r.Left+10,r.Bottom-3,r.Right-10,r.Bottom-3);
                }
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
            if(overlay){
                Type(g,"HUNGER Buddy",new(Pad,0,180,header),cap+2,paper);
                Button(new(Width-Pad-114,(header-34)/2,114,34),StorageMode?"Esc   Back":"Esc   Close",false,()=>{if(!BackToStorage())Dismiss?.Invoke();},true);
            }else Type(g,"Trading Post",new(Pad,0,230,header),Small?24:32,paper);
            g.DrawLine(rule,overlay?0:Pad,header-1,overlay?Width:Width-Pad,header-1);
            if(focusedItem!=null){
                var back=new Rectangle(Pad,top+10,Math.Min(136,left),36);
                hits.Add((back,AllItems));
                Type(g,StorageMode?"‹  My stash":"‹  All items",back,px,back.Contains(mouse)?Color.Wheat:paper);
                var orders=byName[focusedItem];
                int y=StartY-12;
                Type(g,StorageMode?$"IN STASH   ·   {stockLimit}":Wanted(focusedItem)?"MARKET DETAILS   ·   WISHLIST":"MARKET DETAILS",new(Pad,y,left,32),cap,soft);
                y+=Spacious?52:34;
                foreach(string kind in new[]{"buy","sell"}){
                    var group=orders.Where(o=>o.Side==kind).ToArray();
                    int count=group.Sum(o=>o.Count);
                    g.DrawLine(rule,Pad,y,Pad+left,y);
                    Type(g,kind=="buy"?"Demand":"Supply",new(Pad,y+7,left,28),px,paper);
                    long units=group.Sum(o=>(long)o.Quantity);
                    string none=kind=="buy"?"No one is buying this item":"No one is selling this item";
                    Type(g,count==0?none:CountLabel(count,"order")+$"   ·   {units} {(units==1?"unit":"units")}",new(Pad,y+35,left,26),px-1,soft);
                    y+=Small?66:82;
                }
                g.DrawLine(rule,Pad,y,Pad+left,y);
                Type(g,data.Length==0?updated:$"Updated {data[0].Captured.ToLocalTime():HH:mm}   ·   {updated}",new(Pad,y+8,left,30),px-2,ageColor);
            }else{
                DashBox(g,new(Pad,top+10,left,SearchH),Color.FromArgb(21,21,20),query.Focused?soft:DashBorder);
                int cy=top+10+SearchH/2;
                g.DrawEllipse(Pens.Silver,Pad+12,cy-8,13,13);
                g.DrawLine(Pens.Silver,Pad+23,cy+3,Pad+29,cy+9);
                hits.Add((new Rectangle(Pad,cy-18,36,36),FocusSearch));
                if(query.TextLength>0)Button(new(Split-gutter-34,top+10+(SearchH-30)/2,30,30),"×",false,()=>{query.Clear();FocusSearch();});
                var info=new Rectangle(Pad,top+10+SearchH,left,StartY-top-10-SearchH);
                int fs=left<255?11:left<335?12:px-2;
                Type(g,CountLabel(names.Length,"item")+" · "+CountLabel(orderCount,"order"),info,fs,soft);
                Type(g,updated,info,fs,ageColor,true);
                for(int i=offset;i<Math.Min(names.Length,offset+Capacity);i++){
                    int index=i,y=StartY+(i-offset)*RowH;
                    string item=names[i];
                    var rect=new Rectangle(Pad,y,left-9,RowH-1);
                    hits.Add((rect,()=>SelectItem(index)));
                    g.DrawLine(rule,Pad,rect.Bottom,rect.Right,rect.Bottom);
                    Highlight(rect,item==selected);
                    int size=RowH-14;
                    Tile(g,item,Pad+7,y+7,size);
                    if(item==selected)g.DrawRectangle(Pens.Wheat,Pad+7,y+7,size,size);
                    int tx=Pad+size+18;
                    var group=byName[item];
                    int buys=group.Where(o=>o.Side=="buy").Sum(o=>o.Count),sells=group.Where(o=>o.Side=="sell").Sum(o=>o.Count);
                    Type(g,item,new(tx,y+2,rect.Right-tx-5,RowH/2),px,paper);
                    Type(g,$"{buys} buy  ·  {sells} sell",new(tx,y+RowH/2,rect.Right-tx-10,RowH/2-3),Math.Min(px-2,15),soft);
                    if(Wanted(item))WishStar(g,rect.Right-10,y+RowH*3/4,6);
                }
                Bar(Pad+left-7,StartY,names.Length,Capacity,offset,RowH);
            }
            int step=Spacious?Math.Min(Width/9,180):w/4;
            int tabStart=Spacious?Width/2-step*2:x;
            int tabY=Spacious?0:top+10;
            int tabH=Spacious?header-2:37;
            int k=0;
            foreach(var pair in new[]{("",Small?"All":"All orders"),("buy","Buyers"),("sell","Sellers")}){
                Button(new(tabStart+k++*step,tabY,step,tabH),pair.Item2,side==pair.Item1&&!above,()=>Filter(pair.Item1));
            }
            Button(new(tabStart+3*step,tabY,step,tabH),Small?"Bid > vendor":"Bids > vendor",above,()=>{above=!above;side=above?"buy":"";offset=0;Reload();});
            if(focusedItem==null)Button(new(overlay?Pad+(Small?102:Spacious?Width/10:153):Width-Pad-122,(header-34)/2,Spacious?Width/11:122,34),"☆  Wishlist",wishlist,()=>{wishlist=!wishlist;offset=0;Reload();});
            if(error!=null)Type(g,error,new(x,BottomY,w,Height-BottomY),13,Color.LightSalmon,true);
            if(!setup.Market){
                AtlasTitle(g,"Trading Post is off",new(x,top+76,w,42),Small?21:28);
                Type(g,"Enable market data in Settings › Trading Post.",new(x,top+122,w,38),px,soft);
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
            int icon=Hero,ty=top+(Spacious?10:55);
            long? vendor=MarketVendor(selected);
            Tile(g,selected,x,ty,icon);
            int vx=x+icon+(Spacious?Width/50:14);
            Type(g,(Small?"":"TRADING POST   ·   ")+CountLabel(levels.Sum(o=>o.Count),"order").ToUpperInvariant()+(levels.Sum(o=>o.Count)>levels.Length?" IN "+CountLabel(levels.Length,"group").ToUpperInvariant():""),new(vx,ty+icon/12,x+w-vx,icon/3),cap,soft);
            int titlePx=Spacious?Width/40:Small?19:25;
            while(titlePx>px && TextWidth(g,selected,titlePx)>x+w-vx)titlePx--;
            var titleBox=new Rectangle(vx,ty+icon/3,x+w-vx,icon*2/3);
            using(var font=new Font("Georgia",titlePx,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,selected,font,titleBox,paper,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
            bool sell=chosen.Side=="buy";
            var best=levels.FirstOrDefault(b=>b.Side==chosen.Side && b.Price>0);
            long? delta=best?.Price-vendor;
            Color Accent(long? change)=>change==null || change==0?paper:
                change>0?(sell?mint:Color.Wheat):(sell?Color.LightSalmon:mint);
            string direction=sell?"Profit":"Cost";
            if(Compare){
                int y=Spacious?Height*31/100:LevelY-(Height<620?85:107),h=Spacious?Height*8/100:Height<620?51:68;
                int a=x+w*26/100,b=x+w*54/100,pad=Small?6:Spacious?17:11;
                int inset=Spacious?10:Height<620?2:5;
                using var tint=new SolidBrush(Color.FromArgb(22,Color.Black));
                var frame=new Rectangle(x,y-inset,w-1,h+2*inset);
                g.FillRectangle(tint,frame);
                g.DrawRectangle(rule,frame);
                g.DrawLine(rule,a,frame.Top,a,frame.Bottom);
                g.DrawLine(rule,b,frame.Top,b,frame.Bottom);
                void Summary(int start,int end,string label,long? amount,bool signed=false){
                    Type(g,label,new(start,y,end-start,h/3),cap,soft);
                    var area=new Rectangle(start,y+h/3,end-start,h*2/3);
                    var color=signed?Accent(amount):paper;
                    if(signed && vendor>0 && amount.HasValue){
                        string diff=(amount.Value*100d/vendor.Value).ToString("+0.#;-0.#;0")+"%";
                        int dw=Math.Min(area.Width/2,TextWidth(g,diff,px-1)+10);
                        area.Width-=dw+3;
                        int used=Coins(g,amount.Value,area,Spacious?px+4:px+1,color,true);
                        Type(g,diff,new(Math.Min(end-dw,start+used+12),area.Y,dw,area.Height),Small?11:px-2,color);
                        return;
                    }
                    if(amount.HasValue)Coins(g,amount.Value,area,Spacious?px+4:px+1,color,signed);
                    else Type(g,"—",area,px,soft);
                }
                Summary(x+pad,a-pad,Small?"Vendor":"Vendor each",vendor);
                Summary(a+pad,b-pad,sell?(Small?"Highest bid":"Highest bid each"):(Small?"Lowest ask":"Lowest ask each"),best?.Price);
                string title=sell?(delta<0?"Loss":"Profit"):"Cost";
                Summary(b+pad,x+w-pad,Small?title+" vs vendor":title+" vs vendor per item",delta,true);
            }
            int end=x+w-12;
            bool narrow=w<490;
            int fsRow=Spacious?px-2:Small?12:14;
            bool showTotal=w>=745;
            int terms=x+w*21/100,expires=end-(Spacious?121:narrow?56:75);
            int unitEnd=expires-9-(showTotal?w/5:0);
            int qty=showTotal?x+w*44/100:unitEnd-(narrow?Math.Min(125,w*35/100):Math.Min(163,w*30/100));
            int qtyWidth=narrow?qty-terms:qty-(x+w*37/100);
            int qtyPx=fsRow;
            using(var measure=new Font("Segoe UI",qtyPx,GraphicsUnit.Pixel)){
                int needed=levels.Max(o=>TextRenderer.MeasureText(g,o.Quantity.ToString(),measure,Size.Empty,TextFormatFlags.NoPadding).Width);
                if(needed+5>qtyWidth)qtyPx=Math.Max(9,qtyPx*(qtyWidth-4)/needed);
            }
            using var qtyFont=new Font("Segoe UI",qtyPx,GraphicsUnit.Pixel);
            void Label(string s,int a,int b,bool right=false)=>Type(g,s,new(a,LevelY-(Spacious?48:30),b-a,Spacious?48:30),cap,soft,right);
            Label("ORDER",x+5,terms);
            if(!narrow)Label("TERMS",terms,qty-qtyWidth);
            Label("QTY",qty-qtyWidth,qty,true);
            Label(narrow?"EACH":"PRICE EACH",qty+3,unitEnd,true);
            if(showTotal)Label("ROW TOTAL",unitEnd+5,expires-9,true);
            Label(!narrow && levels.Any(o=>o.Count>1)?"FIRST EXP.":"EXPIRES",expires,end,true);
            g.DrawLine(rule,x,LevelY-1,end,LevelY-1);
            int visible=Math.Min(LevelCount,levels.Length-levelOffset);
            for(int i=levelOffset;i<levelOffset+visible;i++){
                var bid=levels[i];
                int y=LevelY+(i-levelOffset)*LevelH;
                var area=new Rectangle(x,y,w-9,LevelH-1);
                hits.Add((area,()=>Choose(bid)));
                g.DrawLine(rule,x,area.Bottom,area.Right,area.Bottom);
                Highlight(area,chosen==bid);
                if(chosen==bid)g.FillRectangle(gold,x,y,3,area.Height);
                string who=bid.Side=="buy"?"Buyer":"Seller";
                string term=bid.Price==0?"Open":bid.Negotiable?"Negotiable":"Fixed";
                int half=LevelH/2;
                int orderEnd=narrow?qty-qtyWidth:terms;
                Type(g,who+(bid.Side==best?.Side && bid.Price==best.Price && !narrow?" · Best":""),new(x+6,y,orderEnd-x-6,half+2),fsRow,bid.Side==best?.Side && bid.Price==best.Price?Color.Wheat:paper);
                Type(g,CountLabel(bid.Count,"order"),new(x+6,y+half,orderEnd-x-6,half),fsRow-1,soft);
                if(!narrow)Type(g,term,new(terms,y,qty-qtyWidth-terms,LevelH),fsRow-1,soft);
                TextRenderer.DrawText(g,bid.Quantity.ToString(),qtyFont,new Rectangle(qty-qtyWidth,y,qtyWidth,narrow?half:LevelH),paper,
                    (AtlasFlags & ~TextFormatFlags.EndEllipsis)|TextFormatFlags.Right);
                if(narrow)Type(g,term,new(terms,y+half,qty-terms,half),11,soft,true);
                var box=new Rectangle(qty+4,y,unitEnd-qty-4,LevelH);
                if(bid.Price==0)Type(g,"Open",box,fsRow,soft,true);
                else Coins(g,bid.Price,box,fsRow+1,paper,false,true);
                if(showTotal){
                    var rowTotal=new Rectangle(unitEnd+6,y,expires-unitEnd-15,LevelH);
                    if(bid.Price==0)Type(g,"—",rowTotal,fsRow,soft,true);
                    else Coins(g,(long)bid.Price*bid.Quantity,rowTotal,fsRow,paper,false,true);
                }
                var until=bid.Expires.ToLocalTime();
                Type(g,until.ToString("dd MMM"),new(expires,y,end-expires,half+2),fsRow-1,paper,true);
                Type(g,until.ToString("HH:mm"),new(expires,y+half,end-expires,half),fsRow-1,soft,true);
            }
            Bar(x+w-6,LevelY,levels.Length,LevelCount,levelOffset,LevelH);
            var quote=QuoteOrders(levels,chosen.Side,quantity);
            if(SliderH>0){
                var row=SliderRow;
                var track=SliderTrack;
                int cy=row.Top+row.Height/2;
                int radius=Spacious?8:6;
                int start=track.Left+7,finish=track.Right-7;
                int thumb=start+(int)Math.Round((finish-start)*(quantity-1d)/(available-1));
                Type(g,Small?"Qty":"Quantity",new(x,row.Y,track.Left-x-34,row.Height),fsRow,soft);
                int size=Small?24:30;
                Button(new(track.Left-size-5,cy-size/2,size,size),"−",false,()=>SetQuantity(quantity-1),true);
                Button(new(track.Right+5,cy-size/2,size,size),"+",false,()=>SetQuantity(quantity+1),true);
                g.FillRectangle(Brushes.DimGray,start,cy-2,finish-start,4);
                using var accent=new SolidBrush(BookAccent);
                g.FillRectangle(accent,start,cy-2,thumb-start,4);
                var state=g.Save();
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(accent,thumb-radius,cy-radius,2*radius,2*radius);
                g.Restore(state);
                int labelX=track.Right+size+10;
                Type(g,$"{quantity} / {available}",new(labelX,row.Y,row.Right-labelX,row.Height),fsRow,paper,true);
            }
            int margin=Spacious?20:12;
            int actionWidth=StackAction?w-2*margin:Spacious?Math.Min(290,w/3):205;
            int actionHeight=StackAction?34:Spacious?48:40;
            var button=new Rectangle(x+w-margin-actionWidth,
                StackAction?BottomY-actionHeight-9:TotalY+(TotalH-actionHeight)/2,actionWidth,actionHeight);
            using var wash=new SolidBrush(Color.FromArgb(16,Color.White));
            g.FillRectangle(wash,x,TotalY,w,TotalH);
            g.DrawRectangle(rule,x,TotalY,w-1,TotalH-1);
            int right=StackAction?x+w:button.Left-margin;
            int height=StackAction?button.Top-TotalY:TotalH;
            if(quote.units==0){
                Type(g,"No listed price",new(x+margin,TotalY,right-x-margin,height),fsRow,soft);
            }else{
                long? extra=quote.total-vendor*quote.units;
                int middle=x+(right-x)/2;
                g.DrawLine(rule,middle,TotalY+margin,middle,TotalY+height-margin);
                void Amount(int left,int limit,string title,long? value,bool signed){
                    int width=limit-left-2*margin;
                    Type(g,title,new(left+margin,TotalY+height/8,width,height/3),fsRow,soft);
                    var box=new Rectangle(left+margin,TotalY+height*4/9,width,height*4/9);
                    if(value.HasValue)Coins(g,value.Value,box,px+3,signed?Accent(value):paper,signed);
                    else Type(g,"Unknown",box,px,soft);
                }
                string title=sell?"You receive":"You pay";
                if(quote.units>1)title+=" for "+quote.units+" items";
                Amount(x,middle,title,quote.total,false);
                Amount(middle,right,(sell && extra<0?"Loss":direction)+" vs vendor",extra,true);
            }
            if(CompanionLink(chosen)!=null){
                hits.Add((button,OpenCompanion));
                DashBox(g,button,button.Contains(mouse)?Color.Wheat:Color.FromArgb(224,205,172),Color.Wheat);
                Type(g,sell?"View buyers on Companion ↗":"View sellers on Companion ↗",button,
                    Spacious?Math.Min(17,button.Width/15):13,AtlasRail,false,true);
            }else Type(g,"Link unavailable",button,fsRow,soft,true);
        }
    }
}
