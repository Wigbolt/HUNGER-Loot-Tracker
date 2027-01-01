// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    // Use the same packing and the same item keys in both languages and both windows.
    sealed class RewardRows {
        readonly List<(int row,int x,int width,QuestPrize prize)> cells=new();
        readonly int px,moneyX;
        readonly QuestGuide guide;
        readonly string reputation;
        public int Count {get;private set;}=1;
        public RewardRows(QuestGuide guide,int width,int px){
            this.guide=guide;
            this.px=px;
            using var font=UiFont.Pixels(px,UiFont.Weight.Semibold);
            int Measure(string text)=>TextRenderer.MeasureText(text,font,Size.Empty,
                TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width+6;
            reputation="Reputation +"+guide.Reputation;
            moneyX=Measure(reputation)+px;
            int x=0;
            if(guide.Prizes.Length>0)Count++;
            foreach(var prize in guide.Prizes){
                int w=Math.Min(width,4*px+Measure(prize.Caption));
                if(x+w>width){Count++;x=0;}
                cells.Add((Count-1,x,w,prize));
                x+=w+px/2;
            }
        }
        public void Draw(Graphics g,Rectangle bounds,int row){
            if(row==0){
                DashText(g,reputation,new(bounds.X,bounds.Y,moneyX,bounds.Height),px,AtlasSoft);
                if(guide.Copper>0)AtlasMoney(g,guide.Copper,new(bounds.X+moneyX,bounds.Y,bounds.Width-moneyX,bounds.Height),px,compact:true);
            }
            foreach(var cell in cells){
                if(cell.row!=row)continue;
                int x=bounds.Left+cell.x,size=Math.Min(bounds.Height-10,px*9/4);
                var tile=new Rectangle(x,bounds.Top+2,cell.width,bounds.Height-4);
                DashBox(g,tile,Color.FromArgb(46,43,38),Color.FromArgb(76,67,55),3);
                x+=px/3;
                var icon=new Rectangle(x,bounds.Top+(bounds.Height-size)/2,size,size);
                if(cell.prize.Art==null)DashText(g,"◆",icon,px,AtlasGold,true,true);
                else PriceLayer.Tile(g,icon,cell.prize.Art);
                int start=size+px/2;
                DashText(g,cell.prize.Caption,new(x+start,bounds.Y,cell.width-start-px/2,bounds.Height),px,AtlasPaper);
            }
        }
    }
    sealed class RewardStrip:Control {
        RewardRows rows;
        int line;
        public RewardStrip(){DoubleBuffered=true;TabStop=false;}
        public int Measure(QuestGuide guide,int width,int size,int lineHeight){
            line=lineHeight;
            rows=new(guide,width,size);
            AccessibleRole=AccessibleRole.StaticText;
            AccessibleName="Rewards";
            AccessibleDescription="Reputation +"+guide.Reputation+", "+
                guide.Copper+" copper"+", "+string.Join(", ",guide.Prizes.Select(p=>p.Caption));
            Invalidate();
            return rows.Count*line;
        }
        protected override void OnPaint(PaintEventArgs e){
            if(rows==null)return;
            for(int i=0;i<rows.Count;i++){
                var area=new Rectangle(0,i*line,Width,line);
                if(e.ClipRectangle.IntersectsWith(area))rows.Draw(e.Graphics,area,i);
            }
        }
    }
}
