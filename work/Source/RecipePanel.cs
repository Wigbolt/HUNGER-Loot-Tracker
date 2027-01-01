// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;

partial class Loot {
    partial class PriceLayer {
        Product craftItem,focus;
        int focusX,focusY,selection=-1,dropFrom,dropTo;
        long started;
        // Each layer owns its rendered cards. A filter refresh replaces the row arrays.
        readonly record struct CardImage(string[] Rows,int Width,int Selected,bool Detail,Bitmap Image);
        readonly CardImage[] cards=new CardImage[6];
        Bitmap RecipeImage(string[] rows,int width,int selected,bool detail){
            int index=0;
            while(index<cards.Length){
                var entry=cards[index];
                if(entry.Rows==rows && entry.Width==width && entry.Selected==selected && entry.Detail==detail){
                    if(index>0){
                        Array.Copy(cards,0,cards,1,index);
                        cards[0]=entry;
                    }
                    return entry.Image;
                }
                index++;
            }
            Bitmap image;
            long start=Stopwatch.GetTimestamp();
            using(new PriceStep(Part.ResourceInit))
                image=detail?MakeDetail(Output(rows[selected]),width,this):MakeStrip(rows,width,selected,this);
            paintTiming.Card+=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            cards[^1].Image?.Dispose();
            Array.Copy(cards,0,cards,1,cards.Length-1);
            cards[0]=new(rows,width,selected,detail,image);
            return image;
        }
        Rectangle card,details;
        RecipeTarget target;
        readonly Timer motion=new(){Interval=16};
        int lastDrop;
        int Drop {
            get {
                if(dropFrom==dropTo)return dropTo;
                double t=Math.Clamp(Stopwatch.GetElapsedTime(started).TotalMilliseconds/160d,0,1);
                // Keep some initial velocity and ease into the resting position.
                double progress=t<0.8 ? t/0.9 : 1-(1-t)*(1-t)/0.36;
                return dropFrom+(int)Math.Round((dropTo-dropFrom)*progress);
            }
        }
        void Animate(object sender,EventArgs e){
            if(composed){
                if(Stopwatch.GetElapsedTime(started).TotalMilliseconds<SlideMs)return;
                motion.Stop();
                lastDrop=dropFrom=dropTo;
                composed=false;
                if(craftItem!=null && Visible && !card.IsEmpty){
                    target??=new RecipeTarget(this);
                    target.Place(card,CraftRows(craftItem).Length);
                }
                return;
            }
            int next=Drop;
            if(next==dropTo || !Visible){
                motion.Stop();
                dropFrom=dropTo;
            }
            if(!Visible || next==lastDrop)return;
            if(selection>=0 || depth!=0 || viewportRow>0 || shown.Count==0 || !hubSource.IsEmpty){
                Invalidate();
                return;
            }
            // Cover the connector, both bar positions, total and optional recipe strip.
            int top=639+shown[0].panelOffset;
            int bottom=top+12+43+(craftItem==null?46:53+116)+Math.Max(lastDrop,Math.Max(next,dropTo));
            InvalidatePrice(Rectangle.FromLTRB(0,top,1120,bottom));
        }
        void Shift(int pixels){
            if(dropTo==pixels)return;
            dropFrom=composed?SlidePosition:lastDrop;
            composed=false;
            motion.Interval=16;
            dropTo=pixels;
            started=Stopwatch.GetTimestamp();
            if(Visible)motion.Start();
            else dropFrom=pixels;
        }
        long? pendingSince;
        bool usedFallback;
        void ResetCraft(bool retract=true){
            pendingSince=null;
            usedFallback=false;
            target?.Hide();
            craftItem=focus=null;
            card=details=Rectangle.Empty;
            selection=-1;
            if(retract)Shift(0);
        }
        protected override void OnVisibleChanged(EventArgs e){
            if(!Visible){
                playerLayer?.Hide();
                slide?.Hide();
                composed=false;
                motion.Stop();
                lastDrop=dropFrom=dropTo;
                target?.Hide();
            }
            base.OnVisibleChanged(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                ResetCraft();
                foreach(var entry in cards)entry.Image?.Dispose();
                Array.Clear(cards);
                foreach(var sprite in sprites.Values)sprite.Dispose();
                sprites.Clear();
                spriteOrder.Clear();
                playerLayer?.Dispose();
                motion.Dispose();
                slide?.Dispose();
                target?.Dispose();
            }
            base.Dispose(disposing);
        }
        bool IsFocus(TagPrice t)=>focus!=null && focus==t.product && focusX==t.x && focusY==t.y;
        public bool OnRecipe(Point p)=>card.Contains(p) || details.Contains(p);

        // Look for a fine horizontal bottom rule preceded by a dark margin.
        // Fall back to the category when the popup is still fading in.
        static int PopupDrop(Bitmap b,TagPrice t){
            int fallback=t.product.name.Contains("Basket") || t.product.name.Contains("Backpack") ? 252 : 78;
            if(b==null)return fallback;
            int x=t.x+t.width+16;
            if(x+178>=b.Width || t.y+458>=b.Height)return fallback;
            for(int y=t.y+143;y<t.y+447;y+=2){
                int hits=0;
                for(int u=x;u<x+178;u+=10){
                    int bg=G(b,u,y-6);
                    if(bg<48 && Math.Max(G(b,u,y),G(b,u,y+1))>bg+22)hits++;
                }
                if(hits>=15)return Math.Clamp(y-t.y-94,60,350);
            }
            return -fallback;
        }
        public bool SelectCraft(Point cursor,bool enabled,Bitmap frame=null){
            TagPrice hit=enabled?shown.Find(t=>t.qty>0 && !t.behindTooltip &&
                new Rectangle(t.x,t.y,t.width,106).Contains(cursor)):null;
            if(enabled && hit==null && craftItem!=null && shown.Exists(IsFocus)){
                // Keep the source anchored while crossing the gap to its recipes.
                var path=Rectangle.Union(card,new Rectangle(focusX,focusY+106,106,1));
                if(!card.IsEmpty && (path.Contains(cursor) || OnRecipe(cursor) ||
                    (!details.IsEmpty && Rectangle.Union(card,details).Contains(cursor))))return false;
            }
            if(hit==null){
                if(focus==null)return false;
                ResetCraft();
            }else{
                bool same=IsFocus(hit);
                int shift=depth==0 && viewportRow==0 ? PopupDrop(frame,hit) : 0;
                if(!same){
                    // Switch directly from the current height, without a trip through zero.
                    ResetCraft(retract:false);
                    focus=hit.product;
                    focusX=hit.x;
                    focusY=hit.y;
                    if(shift<0 && Visible)pendingSince=Environment.TickCount64;
                }else if(!pendingSince.HasValue){
                    if(shift<0 || Math.Abs(shift-dropTo)<(usedFallback?20:8))return false;
                }
                // During fade-in the missing border is not a measured destination.
                // Keep an upper bound for tooltips whose border never becomes readable.
                if(shift<0 && pendingSince.HasValue && Environment.TickCount64-pendingSince.Value<150){
                    if(same)return false;
                }else{
                    pendingSince=null;
                    usedFallback=shift<0;
                    if(CraftRows(focus)!=null)craftItem=focus;
                    Shift(Math.Abs(shift));
                }
            }
            lastView=null;
            return true;
        }

        static string Output(string row)=>row.Substring(0,row.LastIndexOf(" ×",StringComparison.Ordinal));
        const int Cell=66,Header=36;
        static int Center(int width,int count,int index)=>(width-count*Cell)/2+index*Cell+Cell/2;
        static Bitmap MakeStrip(string[] rows,int width,int selected,PriceLayer owner=null){
            var bmp=new Bitmap(width,116);
            try{
                using var g=Graphics.FromImage(bmp);
                SlotFrame(g,new Rectangle(Point.Empty,bmp.Size));
                using var gold=new SolidBrush(Gold);
                using var face=UiFont.Pixels(16);
                using var pen=new Pen(Gold,2);
                using var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
                FaceText(g,"USED IN CRAFTING",face,gold,new Rectangle(0,0,width,Header),format);
                for(int i=0;i<rows.Length;i++){
                    string name=Output(rows[i]);
                    int x=Center(width,rows.Length,i);
                    Tile(g,new Rectangle(x-29,Header,58,51),name,owner);
                    FaceText(g,rows[i].Substring(name.Length+1),face,Brushes.WhiteSmoke,new Rectangle(x-30,87,60,23),format);
                    if(i==selected)g.DrawRectangle(pen,x-31,Header-2,62,76);
                }
                return bmp;
            }catch{bmp.Dispose();throw;}
        }
        static Bitmap MakeDetail(string name,int width,PriceLayer owner=null){
            var recipe=Catalog.Recipes[name];
            var bmp=new Bitmap(width,DetailHeight(recipe));
            try{
                using var g=Graphics.FromImage(bmp);
                SlotFrame(g,new Rectangle(Point.Empty,bmp.Size));
                using var title=UiFont.Pixels(20,UiFont.Weight.Bold);
                using var text=UiFont.Pixels(16);
                using var gold=new SolidBrush(Gold);
                using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,
                    FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
                FaceText(g,name,title,Brushes.WhiteSmoke,new Rectangle(16,3,width-200,42),fmt);
                fmt.Alignment=StringAlignment.Far;
                FaceText(g,recipe.Job+" · Lv. "+recipe.Level,text,gold,new Rectangle(width-188,3,171,42),fmt);
                g.DrawLine(Pens.DimGray,15,45,width-15,45);
                int i=0,col=(width-22)/2;
                foreach(var part in recipe.Parts){
                    int x=12+(i%2)*col,y=52+(i/2)*46;
                    Tile(g,new Rectangle(x,y,39,39),part.Key,owner);
                    fmt.Alignment=StringAlignment.Near;
                    FaceText(g,part.Key,text,Brushes.WhiteSmoke,new Rectangle(x+45,y,col-92,39),fmt);
                    fmt.Alignment=StringAlignment.Far;
                    FaceText(g,"×"+part.Value,text,gold,new Rectangle(x+col-47,y,40,39),fmt);
                    i++;
                }
                return bmp;
            }catch{bmp.Dispose();throw;}
        }
        static int DetailHeight(Recipe recipe)=>60+((recipe.Parts.Count+1)/2)*46;
        static Rectangle DetailArea(Rectangle strip,int height,bool above){
            bool below=!above && strip.Bottom+42+height<=1330;
            return new Rectangle(strip.Left,below?strip.Bottom+42:strip.Top-height-(above?42:16),strip.Width,height);
        }
        bool DetailFits(string[] rows){
            if(card.IsEmpty || motion.Enabled || rows==null || selection<0 || selection>=rows.Length)return false;
            var area=DetailArea(card,DetailHeight(Catalog.Recipes[Output(rows[selection])]),false);
            int offset=gridOffset.Y-inset;
            return area.Top*scale+offset>=2 && area.Bottom*scale+offset<=Height-2;
        }
        bool keepSlide;
        public void ToggleRecipe(int index){
            var rows=CraftRows(craftItem);
            if(rows==null || index<0 || index>=rows.Length)return;
            selection=selection==index ? -1 : index;
            details=Rectangle.Empty;
            if(Visible && hubSource.IsEmpty)RequestPaint(false);
            if(selection<0 || !Visible || !hubSource.IsEmpty){Invalidate();return;}
            // The settled slide is still the visible frame. Retire it only after
            // the owner's buffered paint has returned and opacity is restored.
            keepSlide=slide?.Visible==true;
            try{
                if(inset!=0 && !DetailFits(rows) && ExpandLayer())return;
                if(keepSlide)RefreshPrices();
                else Invalidate();
            }finally{
                if(keepSlide)slide?.Hide();
                keepSlide=false;
            }
        }
        static int CardWidth(int totalWidth,int count)=>Math.Clamp(Math.Max(totalWidth,count*Cell+22),484,850);
        void DrawCraft(Graphics g,int totalWidth,int y,int center=560,bool above=false){
            string[] rows;
            int width;
            using(new PriceStep(Part.CraftLayout)){
                rows=CraftRows(craftItem);
                width=CardWidth(totalWidth,rows.Length);
                card=new Rectangle(center-width/2,y,width,116);
            }
            var strip=RecipeImage(rows,width,selection,false);
            g.DrawImage(strip,card);
            if(selection>=0){
                int x=card.Left+Center(width,rows.Length,selection);
                using var line=new Pen(Gold,2);
                var detail=RecipeImage(rows,width,selection,true);
                details=DetailArea(card,detail.Height,above);
                bool below=details.Top>=card.Bottom;
                g.DrawLine(line,x,below?card.Bottom-5:card.Top,x,below?details.Top:details.Bottom);
                g.DrawImage(detail,details);
            }
            if(Visible && IsHandleCreated && !rasterSlide){
                target??=new RecipeTarget(this);
                target.Place(card,rows.Length);
            }
        }

        Rectangle hubSource,hubArea;
        bool hubAbove,hubFull;
        static Rectangle HubCard(Rectangle slot,int count,bool full,out bool above){
            int w=CardWidth(0,count);
            above=slot.Bottom+72+116+42+198>1330;
            // Leave the side inventory detection header at (1098,674) unobstructed.
            int x=Math.Clamp(slot.Left+(slot.Width-w)/2,!full && above?1150:16,2544-w);
            return new Rectangle(x,above?slot.Top-72-116:slot.Bottom+72,w,116);
        }
        public bool InHubPath(bool full,Point p){
            if(hubSource.IsEmpty || full!=hubFull || hubSource.Contains(p))return false;
            if((details.IsEmpty?card:Rectangle.Union(card,details)).Contains(p))return true;
            // Widen the corridor towards the card without locking adjacent slots.
            int top=hubAbove?card.Bottom:hubSource.Bottom;
            int bottom=hubAbove?hubSource.Top:card.Top;
            if(p.Y<top || p.Y>=bottom)return false;
            double f=(hubAbove?bottom-p.Y:p.Y-top)/(double)(bottom-top);
            return p.X>=hubSource.Left+(card.Left-hubSource.Left)*f-24 &&
                p.X<hubSource.Right+(card.Right-hubSource.Right)*f+24;
        }
        bool PrepareHub(Entry entry,bool full){
            var rows=CraftRows(entry.item);
            if(rows==null){CloseHub();return false;}
            if(entry.item!=craftItem || entry.bounds!=hubSource || full!=hubFull){
                ResetCraft();
                craftItem=entry.item;
                hubSource=entry.bounds;
                hubFull=full;
                card=HubCard(hubSource,rows.Length,full,out hubAbove);
                hubArea=new Rectangle(card.Left,hubAbove?card.Top-240:hubSource.Bottom,
                    card.Width,428);
                Invalidate();
            }
            return true;
        }
        public void ShowHub(Entry entry,bool full){
            if(!PrepareHub(entry,full))return;
            var bounds=new Rectangle(ScreenOffset.Width+(int)Math.Round(hubArea.Left*scale),
                ScreenOffset.Height+(int)Math.Round(hubArea.Top*scale),
                (int)Math.Ceiling(hubArea.Width*scale),(int)Math.Ceiling(hubArea.Height*scale));
            if(Bounds!=bounds){Bounds=bounds;Invalidate();}
            if(!Visible)Show();
        }
        public void CloseHub(){
            if(hubSource.IsEmpty)return;
            hubSource=hubArea=Rectangle.Empty;
            ResetCraft();
            Hide();
        }
        bool PaintHub(Graphics g){
            if(hubSource.IsEmpty)return false;
            g.ScaleTransform(scale,scale);
            g.TranslateTransform(-hubArea.Left,-hubArea.Top);
            int x=hubSource.Left+hubSource.Width/2;
            using var line=new Pen(Gold,2);
            g.DrawLine(line,x,hubAbove?hubSource.Top-29:hubSource.Bottom,x,hubAbove?card.Bottom:card.Top);
            DrawCraft(g,card.Width,card.Top,card.Left+card.Width/2,hubAbove);
            return true;
        }

        // Separate non-activating hit surface. The original Glass stays click-through.
        sealed partial class RecipeTarget : Form {
            readonly PriceLayer owner;
            int count;
            public RecipeTarget(PriceLayer layer){
                owner=layer;
                FormBorderStyle=FormBorderStyle.None;
                ShowInTaskbar=false;
                TopMost=true;
                StartPosition=FormStartPosition.Manual;
                AutoScaleMode=AutoScaleMode.None;
                Opacity=.01;
                Cursor=Cursors.Hand;
            }
            protected override bool ShowWithoutActivation=>true;
            protected override CreateParams CreateParams{
                get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}
            }
            protected override void WndProc(ref Message m){
                if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
                base.WndProc(ref m);
            }
            public void Place(Rectangle rect,int n){
                count=n;
                int x=rect.X+(rect.Width-n*Cell)/2;
                var r=new Rectangle(ScreenOffset.Width+(int)Math.Round(x*scale),
                    ScreenOffset.Height+(int)Math.Round((rect.Y+Header)*scale),
                    (int)Math.Round(n*Cell*scale),(int)Math.Round(74*scale));
                if(Bounds!=r)Bounds=r;
                if(!Visible)Show(owner);
            }
            protected override void OnMouseClick(MouseEventArgs e){
                if(e.Button==MouseButtons.Left && ClientRectangle.Contains(e.Location))
                    owner.ToggleRecipe(e.X*count/ClientSize.Width);
            }
        }
    }
}
