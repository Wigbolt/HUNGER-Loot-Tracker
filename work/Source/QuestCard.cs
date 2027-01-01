// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    static readonly Color LaterInk=Color.FromArgb(142,207,238);
    static readonly Lazy<Bitmap> activeSign=new(()=>PrepareSign(true)),laterSign=new(()=>PrepareSign(false));
    static Bitmap PrepareSign(bool active){
        using var s=typeof(Loot).Assembly.GetManifestResourceStream("quest-mark");
        using var input=new Bitmap(s);
        var icon=new Bitmap(18,54);
        // Keep the original gold gradient. A hard alpha edge is intentional
        // because the layered window uses a colour key over the game.
        for(int y=0;y<icon.Height;y++)
            for(int x=0;x<icon.Width;x++){
                var c=input.GetPixel(x+23,y+5);
                if(c.R<105 || c.R-c.B<60)continue;
                icon.SetPixel(x,y,active?c:Color.FromArgb(75+c.G/4,134+c.G/3,246));
            }
        return icon;
    }
    static Rectangle MarkBox(Rectangle slot,bool stash,bool daily=false){
        // Desktop capture includes our marks. Stay inside the unused corners
        // of Batch.Active at every scale, clear of the rim, count and price.
        int h=Math.Max(1,(int)Math.Round(slot.Height*.21));
        int margin=Math.Max(1,(int)Math.Round(slot.Height*.055));
        int width=daily?h*4/5:h/2;
        return new(stash?slot.Left+margin:slot.Right-margin-width,
            stash?slot.Bottom-margin-h:slot.Top+margin,width,h);
    }
    static void PaintMark(Graphics g,Rectangle bounds,bool active,bool daily=false){
        if(daily){
            int x=bounds.X,y=bounds.Y,w=bounds.Width-1,h=bounds.Height-1;
            var stateBefore=g.Save();
            g.SmoothingMode=SmoothingMode.None;
            int lineWidth=Math.Max(2,h/10);
            using var shade=new Pen(Color.FromArgb(25,16,6),lineWidth+2);
            using var ink=new Pen(active?Color.FromArgb(255,209,46):LaterInk,lineWidth);
            foreach(var p in new[]{shade,ink}){
                int edge=lineWidth,top=y+edge,bottom=y+h-edge;
                g.DrawLine(p,x+edge,top,x+w-edge,top);
                g.DrawLine(p,x+edge,bottom,x+w-edge,bottom);
                g.DrawLines(p,new Point[]{new(x+edge+1,top),new(x+edge+1,top+h/6),
                    new(x+w-edge-1,bottom-h/6),new(x+w-edge-1,bottom)});
                g.DrawLines(p,new Point[]{new(x+w-edge-1,top),new(x+w-edge-1,top+h/6),
                    new(x+edge+1,bottom-h/6),new(x+edge+1,bottom)});
            }
            g.Restore(stateBefore);
            return;
        }
        var icon=active?activeSign.Value:laterSign.Value;
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        int line=Math.Max(1,bounds.Height/20);
        var r=Rectangle.Inflate(bounds,-line,0);
        // A thin dark outline stays readable on pale inventory art.
        using var attr=new System.Drawing.Imaging.ImageAttributes();
        attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix{Matrix00=.05f,Matrix11=.05f,Matrix22=.05f});
        foreach(var (x,y) in new[]{(-line,0),(line,0),(0,-line),(0,line)}){
            var shadow=r;shadow.Offset(x,y);
            g.DrawImage(icon,shadow,0,0,icon.Width,icon.Height,GraphicsUnit.Pixel,attr);
        }
        g.DrawImage(icon,r);
        g.Restore(state);
    }
    static Rectangle QuestCardBounds(Rectangle slot,Rectangle screen,int uses,Rectangle header=default){
        float z=Math.Clamp(slot.Height/106f,.75f,2f);
        int px(int n)=>(int)Math.Round(n*z);
        int w=Math.Min(screen.Width,px(398)),h=Math.Min(screen.Height,px(96+Math.Min(uses,4)*54));
        int gap=px(10);
        // HUNGER attaches the item description to the side of the slot.
        // Prefer space above the item, away from that side and the price label.
        bool tipLeft=slot.Right+px(620)>screen.Right;
        int x=tipLeft?slot.Left:slot.Right-w;
        int y=slot.Top-h-px(40);
        if(y<screen.Top+gap){
            if(!tipLeft && slot.Left>=screen.Left+w+gap){x=slot.Left-w-gap;y=slot.Top;}
            else if(tipLeft && slot.Right+w+gap<=screen.Right){x=slot.Right+gap;y=slot.Top;}
            else{
                // At a top corner leave the entire native tooltip column clear.
                y=slot.Top;
                x=tipLeft?slot.Left-px(656)-w:slot.Right+px(656);
            }
        }
        var box=new Rectangle(Math.Clamp(x,screen.Left,screen.Right-w),Math.Clamp(y,screen.Top,screen.Bottom-h),w,h);
        // Keep the live Items probe visible even for taller multi-quest cards.
        if(!header.IsEmpty && box.Bottom<=slot.Top && box.IntersectsWith(header) && header.Right+gap+w<=screen.Right)
            box.X=header.Right+gap;
        return box;
    }
    sealed class QuestCard:Glass {
        QuestHint hint;
        int offset;
        // The small badges are transparent to input. Only this solid card
        // participates in hit testing, without activating the launcher.
        protected override CreateParams CreateParams{
            get{var p=base.CreateParams;p.ExStyle&=~0x20;return p;}
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x21){m.Result=(IntPtr)3;return;} // MA_NOACTIVATE
            base.WndProc(ref m);
        }
        public bool CanScroll=>hint?.Uses.Length>4;
        public bool Pressed {get;private set;}
        protected override void OnMouseDown(MouseEventArgs e){
            Pressed=true;
            Capture=true;
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            Pressed=false;
            Capture=false;
            base.OnMouseUp(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture)Pressed=false;
            base.OnMouseCaptureChanged(e);
        }
        public void Place(Rectangle slot,QuestHint next,Rectangle screen,Rectangle header=default){
            if(!Visible || hint?.Item!=next.Item)offset=0;
            hint=next;
            PresentTraderLayer(this,QuestCardBounds(slot,screen,next.Uses.Length,header));
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            offset=Math.Clamp(offset-Math.Sign(e.Delta),0,Math.Max(0,hint.Uses.Length-4));
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            if(hint!=null)DrawHint(e.Graphics,ClientRectangle,hint,offset);
        }
    }

    static void DrawHint(Graphics g,Rectangle area,QuestHint hint,int offset){
        float zoom=area.Width/398f;
        int P(int n)=>(int)Math.Round(n*zoom);
        Rectangle R(int x,int y,int w,int h)=>new(area.X+P(x),area.Y+P(y),P(w),P(h));
        void Text(string s,int x,int y,int w,int h,int size,Color ink,bool bold=false,bool right=false)=>
            DashText(g,s,R(x,y,w,h),P(size),ink,bold,false,right);
        var accent=hint.Active?AtlasGold:LaterInk;
        using var bg=new SolidBrush(Color.FromArgb(25,23,20));
        g.FillRectangle(bg,area);
        using var border=new Pen(Color.FromArgb(110,97,75));
        g.DrawRectangle(border,area.X,area.Y,area.Width-1,area.Height-1);
        using var strip=new SolidBrush(accent);
        g.FillRectangle(strip,R(0,0,4,50));
        PaintMark(g,R(10,11,21,28),hint.Active,hint.Daily);
        Text(QuestItem(hint.Item),36,4,252,42,18,AtlasPaper,true);
        Text(hint.Daily?"DAILY ITEM":"QUEST ITEM",288,5,96,40,13,accent,true,true);
        int top=50;
        foreach(var use in hint.Uses.Skip(offset).Take(4)){
            g.DrawLine(border,area.X+P(12),area.Y+P(top),area.Right-P(12),area.Y+P(top));
            var color=use.Active?AtlasGold:LaterInk;
            string[] name=use.Title.Split(" · ",2);
            string category=use.Kind switch{
                "story"=>"Story","daily"=>"Daily","weekly"=>"Weekly",
                "monthly"=>"Monthly",_=>"Custom"};
            Text(name.Last(),16,top+3,308,25,16,AtlasPaper,true);
            Text("× "+use.Units,322,top+3,60,25,16,color,true,true);
            string state=use.Active?"ACTIVE":"POSSIBLE";
            Text(state,16,top+26,82,24,13,color,true);
            Text((name.Length==2?name[0]+"  ·  ":"")+category,102,top+26,278,24,14,AtlasSoft);
            top+=54;
        }
        using var foot=new SolidBrush(Color.FromArgb(43,39,32));
        g.FillRectangle(foot,R(2,top,394,44));
        Text("Stash"+"  "+hint.Owned+(hint.Partial?" confirmed":""),16,top,180,44,14,AtlasPaper);
        long missing=Math.Max(0,hint.Required-hint.Owned);
        string info=!hint.Active?"Future need"+"  × "+hint.Required:
            missing==0?"Enough in stash":
            "Still need"+"  "+(hint.Partial?"≤ ":"")+missing;
        if(hint.Uses.Length>4)info+=(offset+4<hint.Uses.Length?"  ↓":"  ↑");
        Text(info,196,top,186,44,15,missing==0 && hint.Active?SuccessInk:accent,true,true);
    }
}
