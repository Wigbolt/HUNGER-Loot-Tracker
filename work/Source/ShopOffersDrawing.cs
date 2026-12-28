// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    sealed partial class ShopOffersPanel {
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            if(panel.Width<=0 || panel.Height<=0)return;
            var g=e.Graphics;
            var digits=ResetDigits();
            if(digits.Contains(e.ClipRectangle)){
                FillHeader(g,digits);
                DrawResetDigits(g,digits);
                return;
            }
            TextAt(g,"Shop offers",title,25,Paper,UiFont.Weight.Bold);
            Round(g,search,5,PanelInk,query.Focused?Accent:Rule);
            int x=search.X+Px(20),y=search.Y+search.Height/2,r=Px(5);
            using(var pen=new Pen(Soft,Math.Max(1,Px(1)))){
                g.DrawEllipse(pen,x-r,y-r-1,2*r,2*r);
                g.DrawLine(pen,x+r-1,y+r-2,x+r+Px(4),y+r+Px(3));
            }
            Round(g,reputation,5,PanelInk,Rule);
            TextAt(g,"Reputation",ranksLabel,13,Soft,UiFont.Weight.Semibold);
            var legendText=Rectangle.Inflate(legend,-Px(2),0);
            legendText.Height-=Px(8);
            TextAt(g,"Traders",legendText,19,Paper,UiFont.Weight.Bold);
            legendText.Width-=Px(22);
            TextAt(g,"Reset ↑",legendText,13,Soft,align:TextFormatFlags.Right);
            DrawOffers(g,e.ClipRectangle);
        }

        GraphicsPath Rounded(Rectangle bounds,int radius){
            var path=new GraphicsPath();
            path.AddRoundedRectangle(new Rectangle(bounds.X,bounds.Y,bounds.Width-1,bounds.Height-1),
                new Size(Px(radius),Px(radius)));
            return path;
        }

        void Round(Graphics g,Rectangle bounds,int radius,Color fill,Color stroke){
            if(bounds.Width<2 || bounds.Height<2)return;
            using var path=Rounded(bounds,radius);
            using var background=new SolidBrush(fill);
            using var line=new Pen(stroke);
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillPath(background,path);
            g.DrawPath(line,path);
            g.SmoothingMode=old;
        }

        void FocusRing(Graphics g,Rectangle bounds){
            var inset=Rectangle.Inflate(bounds,-Px(3),-Px(3));
            using var path=Rounded(inset,4);
            using var pen=new Pen(Paper,Math.Max(1,Px(1))){DashStyle=DashStyle.Dot};
            g.DrawPath(pen,path);
        }

        void DrawTrader(object sender,DrawItemEventArgs e){
            if(e.Index<0 || e.Index>=shown.Length)return;
            var g=e.Graphics;
            var trader=shown[e.Index];
            var row=e.Bounds;
            var (face,name,digits)=TraderTextBounds(trader,row);
            bool active=(e.State&DrawItemState.Selected)!=0;
            long? seconds=Remaining(trader);
            var ink=active || seconds is <=900?Accent:Soft;
            string clock=seconds is long s?ShortClock(s):"—";
            if(digits.Contains(NativePaintBounds(g,row))){
                using var buffer=BufferedGraphicsManager.Current.Allocate(g,digits);
                buffer.Graphics.ResetTransform();
                buffer.Graphics.Clear(active?ActiveInk:PanelInk);
                TextAt(buffer.Graphics,clock,new Rectangle(Point.Empty,digits.Size),13,ink,align:TextFormatFlags.Right);
                buffer.Render();
                return;
            }
            using(var clear=new SolidBrush(Ink))g.FillRectangle(clear,row);
            row.Height-=Px(6);
            Round(g,row,5,active?ActiveInk:PanelInk,active?Accent:Rule);
            DrawPortrait(g,trader.Vendor,face,active);
            TextAt(g,trader.Vendor,name,14,active?Accent:Paper,UiFont.Weight.Semibold,wrap:true);
            TextAt(g,clock,digits,13,ink,align:TextFormatFlags.Right);
            if((e.State&DrawItemState.Focus)!=0)FocusRing(g,row);
        }

        (Rectangle Face,Rectangle Name,Rectangle Digits) TraderTextBounds(ShopTrader trader,Rectangle row){
            row.Height-=Px(6);
            int faceSize=Px(40),inset=Px(compact?9:12);
            var face=new Rectangle(row.X+inset,row.Y+(row.Height-faceSize)/2,faceSize,faceSize);
            int nameX=face.Right+Px(compact?9:12),timeWidth=Measure("00h 00m",Face(13))+Px(3);
            int digitH=Face(13).Height+Px(2);
            var digits=new Rectangle(row.Right-inset-timeWidth,row.Y+(row.Height-digitH)/2,timeWidth,digitH);
            var name=new Rectangle(nameX,row.Y,digits.X-nameX-Px(8),row.Height);
            var nameFont=Face(14,UiFont.Weight.Semibold);
            if(TextRenderer.MeasureText(trader.Vendor,nameFont,new Size(Math.Max(1,name.Width),0),Wrap).Height>nameFont.Height*2){
                name.Width=row.Right-nameX-inset;
                name.Height-=Px(18);
                digits.Y=row.Bottom-digits.Height-Px(5);
            }
            return (face,name,digits);
        }

        [DllImport("gdi32.dll")]
        static extern int GetClipBox(IntPtr device,out NativeRect bounds);
        [DllImport("gdi32.dll")]
        static extern int SaveDC(IntPtr device);
        [DllImport("gdi32.dll")]
        static extern bool RestoreDC(IntPtr device,int saved);
        [DllImport("gdi32.dll")]
        static extern int IntersectClipRect(IntPtr device,int left,int top,int right,int bottom);

        static Rectangle NativePaintBounds(Graphics g,Rectangle row){
            IntPtr device=g.GetHdc();
            int saved=0;
            try{
                // A native paint can contain the disjoint clock regions of several rows.
                saved=SaveDC(device);
                if(saved==0 || IntersectClipRect(device,row.Left,row.Top,row.Right,row.Bottom)<=1)return Rectangle.Empty;
                return GetClipBox(device,out var rect)>1?Rectangle.FromLTRB(rect.left,rect.top,rect.right,rect.bottom):Rectangle.Empty;
            }finally{
                if(saved!=0)RestoreDC(device,saved);
                g.ReleaseHdc(device);
            }
        }

        static void DrawPortrait(Graphics g,string vendor,Rectangle face,bool selected){
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var outline=new Pen(selected?Accent:Color.FromArgb(0x77,0x68,0x53),selected?1.5f:1);
            if(!ShopPortraits.TryDraw(g,vendor,face)){
                using var fill=new SolidBrush(Color.FromArgb(0x2d,0x29,0x24));
                using var person=new Pen(Color.FromArgb(0x96,0x87,0x70),Math.Max(1,face.Width*.033f));
                g.FillEllipse(fill,face);
                float x=face.X+face.Width/2f,y=face.Y+face.Height/2f,s=face.Width;
                g.DrawEllipse(person,x-.104f*s,y-.235f*s,.208f*s,.208f*s);
                g.DrawArc(person,x-.23f*s,y+.04f*s,.46f*s,.41f*s,190,160);
            }
            g.DrawEllipse(outline,face);
            g.SmoothingMode=old;
        }

        int OfferInset=>Px(compact?12:24);
        int PriceFontSize=>compact?15:17;
        int DenominationWidth(int index)=>Measure(index==0?"1000":"00",Face(PriceFontSize,UiFont.Weight.Bold))+Px(24);

        (Rectangle Item,Rectangle Votes,Rectangle Price) Columns(Rectangle r){
            r=Rectangle.Inflate(r,-OfferInset,0);
            int priceWidth=DenominationWidth(0)+DenominationWidth(1)+DenominationWidth(2)+Px(10);
            int votesWidth=compact?Px(50):Math.Max(Px(50),(int)(r.Width*.15f));
            int width=Math.Max(0,r.Width-priceWidth-votesWidth);
            return (new Rectangle(r.X,r.Y,width,r.Height),new Rectangle(r.X+width,r.Y,votesWidth,r.Height),
                new Rectangle(r.Right-priceWidth,r.Y,priceWidth,r.Height));
        }

        void DrawOffers(Graphics g,Rectangle dirty){
            if(!dirty.IntersectsWith(panel))return;
            Round(g,panel,6,PanelInk,Rule);
            using var clip=Rounded(panel,6);
            var state=g.Save();
            g.SetClip(clip,CombineMode.Intersect);
            if(dirty.IntersectsWith(header)){
                FillHeader(g,header);
                DrawHeader(g);
            }
            using var line=new Pen(RowRule);
            if(dirty.IntersectsWith(headings)){
                using var shade=new SolidBrush(Color.FromArgb(0x1d,0x1c,0x1a));
                g.FillRectangle(shade,headings);
                var area=new Rectangle(headings.X+1,headings.Y,offers.Visible?offers.ClientSize.Width:headings.Width-2,headings.Height);
                var columns=Columns(area);
                ColumnLabel(g,"ITEM",columns.Item,0);
                ColumnLabel(g,"VOTES",columns.Votes,TextFormatFlags.HorizontalCenter);
                ColumnLabel(g,"BUY PRICE",columns.Price,TextFormatFlags.Right);
                g.DrawLine(line,headings.Left,headings.Bottom-1,headings.Right,headings.Bottom-1);
            }
            if(dirty.IntersectsWith(foot)){
                DrawFooter(g);
                g.DrawLine(line,foot.Left,foot.Top,foot.Right,foot.Top);
            }
            g.Restore(state);
            using var edge=new Pen(Rule);
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawPath(edge,clip);
            g.SmoothingMode=old;
        }

        void FillHeader(Graphics g,Rectangle bounds){
            using var gradient=new LinearGradientBrush(header,Color.FromArgb(0x32,0x2c,0x23),
                Color.FromArgb(0x22,0x20,0x1d),10f);
            g.FillRectangle(gradient,bounds);
        }

        Rectangle ResetDigits(){
            int h=Face(22,UiFont.Weight.Semibold).Height+Px(2);
            int width=Measure(selected?.Until.HasValue==true?"0d 00:00:00":"—",Face(22,UiFont.Weight.Semibold))+Px(2);
            int middle=header.Top+(header.Height==Px(82)?Px(57):header.Height/2);
            return new Rectangle(header.Right-OfferInset-width,middle-h/2,width,h);
        }

        void DrawResetDigits(Graphics g,Rectangle digits)=>TextAt(g,
            Remaining(selected) is long seconds?LongClock(seconds):"—",digits,22,Accent,UiFont.Weight.Semibold,TextFormatFlags.Right);

        void DrawHeader(Graphics g){
            var title=selected?.Vendor??"Traders";
            var content=Rectangle.Inflate(header,-OfferInset,0);
            bool stack=header.Height==Px(82);
            string caption=ResetCaption(selected);
            var digits=ResetDigits();
            int labelW=Measure(caption,Face(14))+Px(2);
            int timerW=Px(25)+labelW+Px(compact?8:12)+digits.Width;
            var timerBounds=new Rectangle(content.Right-timerW,stack?content.Y+Px(40):content.Y,
                timerW,stack?Px(34):content.Height);
            var titleBounds=new Rectangle(content.X,content.Y,stack?content.Width:timerBounds.Left-content.X-Px(12),
                stack?Px(44):content.Height);
            TextAt(g,title,titleBounds,compact?20:23,Paper,UiFont.Weight.Bold,wrap:!stack);
            DrawClock(g,new Rectangle(timerBounds.X,timerBounds.Y+(timerBounds.Height-Px(16))/2,Px(16),Px(16)));
            TextAt(g,caption,new Rectangle(timerBounds.X+Px(25),timerBounds.Y,labelW,timerBounds.Height),14,Soft);
            DrawResetDigits(g,digits);
            using var line=new Pen(Color.FromArgb(0x61,0x51,0x3d));
            g.DrawLine(line,header.Left,header.Bottom-1,header.Right,header.Bottom-1);
        }

        void DrawClock(Graphics g,Rectangle bounds){
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var pen=new Pen(Accent,Math.Max(1,Px(1)));
            int x=bounds.X+bounds.Width/2,y=bounds.Y+bounds.Height/2;
            g.DrawEllipse(pen,bounds);
            g.DrawLines(pen,[new Point(x,y-Px(5)),new Point(x,y),new Point(x+Px(4),y+Px(2))]);
            g.SmoothingMode=old;
        }

        void ColumnLabel(Graphics g,string value,Rectangle bounds,TextFormatFlags align){
            int size=compact?11:12;
            var face=Face(size);
            int width=Measure(value,face)+Px(value.Length-1);
            int x=align==TextFormatFlags.Right?bounds.Right-width:
                align==TextFormatFlags.HorizontalCenter?bounds.X+(bounds.Width-width)/2:bounds.X;
            foreach(char glyph in value){
                string letter=glyph.ToString();
                int letterWidth=Measure(letter,face)+Px(1);
                TextAt(g,letter,new Rectangle(x,bounds.Y,letterWidth,bounds.Height),size,Soft);
                x+=letterWidth;
            }
        }

        void DrawOffer(object sender,DrawItemEventArgs e){
            if(e.Index<0 || e.Index>=offers.Items.Count)return;
            var offer=(ShopOffer)offers.Items[e.Index];
            var g=e.Graphics;
            var r=e.Bounds;
            bool focused=(e.State&DrawItemState.Focus)!=0;
            using(var fill=new SolidBrush(focused?ActiveInk:Ink))g.FillRectangle(fill,r);
            var cells=Columns(r);
            int size=Px(36);
            var tile=new Rectangle(cells.Item.X,r.Y+(r.Height-size)/2,size,size);
            g.DrawImageUnscaled(ItemTile(offer.Name,size),tile.Location);
            var name=OfferNameBounds(r,cells.Item,offer.Badge.HasValue);
            if(offer.Badge is int badge)
                TextAt(g,$"Badge {badge}",new Rectangle(name.X,name.Bottom-Px(2),name.Width,Px(14)),11,Soft);
            TextAt(g,offer.Name,name,compact?14:16,Paper,wrap:true);
            TextAt(g,offer.Votes.ToString(ClockCulture),cells.Votes,14,Soft,align:TextFormatFlags.HorizontalCenter);
            BuyPrice(g,offer.Copper,cells.Price);
            using var edge=new Pen(RowRule);
            g.DrawLine(edge,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
            if(focused)FocusRing(g,r);
        }

        Rectangle OfferNameBounds(Rectangle row,Rectangle item,bool hasBadge){
            int x=item.Left+Px(36)+Px(compact?8:14);
            return new Rectangle(x,row.Y,item.Right-x-Px(7),row.Height-(hasBadge?Px(14):0));
        }

        string OfferHintAt(Point point){
            if(!offers.ClientRectangle.Contains(point))return null;
            int index=offers.IndexFromPoint(point);
            if(index<0)return null;
            var offer=(ShopOffer)offers.Items[index];
            var row=offers.GetItemRectangle(index);
            var bounds=OfferNameBounds(row,Columns(row).Item,offer.Badge.HasValue);
            var size=TextRenderer.MeasureText(offer.Name,Face(compact?14:16),
                new Size(Math.Max(1,bounds.Width),0),Wrap&~TextFormatFlags.EndEllipsis);
            return size.Width>bounds.Width || size.Height>bounds.Height?offer.Name:null;
        }

        void SetOfferTip(string text){
            if(offerTip.GetToolTip(offers)!=(text??""))offerTip.SetToolTip(offers,text);
        }

        Bitmap ItemTile(string name,int size){
            if(tiles.TryGetValue((name,size),out var tile))return tile;
            if(tiles.Count>=120){
                foreach(var art in tiles.Values)art.Dispose();
                tiles.Clear();
            }
            tile=new Bitmap(size,size);
            using(var g=Graphics.FromImage(tile))PriceLayer.Tile(g,new Rectangle(0,0,size,size),name);
            return tiles[(name,size)]=tile;
        }

        void BuyPrice(Graphics g,int amount,Rectangle r){
            int right=r.Right,coin=Px(20);
            int[] denominations=[amount/10000,amount/100%100,amount%100];
            for(int i=2;i>=0;i--){
                int value=denominations[i],width=DenominationWidth(i);
                if(value>0){
                    Coin(g,i,right-coin,r.Y+(r.Height-coin)/2,coin);
                    TextAt(g,value.ToString(ClockCulture),new Rectangle(right-width,r.Y,width-coin-Px(4),r.Height),
                        PriceFontSize,Paper,UiFont.Weight.Bold,TextFormatFlags.Right);
                }
                right-=width+Px(5);
            }
        }

        (string Title,string Detail) EmptyMessage(){
            bool saved=HasRankOffers;
            return readState switch{
                CommunityReadState.Off=>("Community prices are off","Enable them in Settings → Trading Post → Community prices."),
                CommunityReadState.Ready or CommunityReadState.Loading when !saved=>
                    ("Syncing community prices","Waiting for confirmed offers."),
                CommunityReadState.Offline when !saved=>
                    ("Could not sync community prices","Buddy will retry automatically."),
                _ when term.Length>0=>("No matching items","Try another item or reputation level."),
                _=>("No confirmed offers","Offers appear as the community confirms prices at this reputation.")
            };
        }

        void DrawFooter(Graphics g){
            int count=selected?.Offers.Length??0;
            var content=Rectangle.Inflate(foot,-OfferInset,0);
            if(readState==CommunityReadState.Off ||
                !HasRankOffers && readState is CommunityReadState.Ready or CommunityReadState.Loading or CommunityReadState.Offline)return;
            string label=$"{count} confirmed offer"+(count==1?"":"s");
            bool stack=foot.Height==Px(59);
            TextAt(g,label,new Rectangle(content.X,content.Y,content.Width,stack?Px(28):content.Height),
                13,Accent,UiFont.Weight.Semibold);
            int detailY=stack?content.Y+Px(25):content.Y;
            TextAt(g,StockNote,new Rectangle(content.X,detailY,content.Width,content.Bottom-detailY),13,Soft,
                align:stack?0:TextFormatFlags.Right,wrap:stack);
        }
    }
}
