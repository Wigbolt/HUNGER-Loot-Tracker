// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

partial class Loot {
    // Low resolution light map for the Compendium's radial wash over charcoal.
    static Bitmap LightMap(bool overlay){
        var map=new Bitmap(160,90);
        for(int y=0;y<90;y++)for(int x=0;x<160;x++){
            double u=x/159d,v=y/89d;
            double spot=Math.Max(0,1-Math.Sqrt(Math.Pow((u-.68)/.68,2)+Math.Pow((v-.32)/.68,2))/.71);
            double baseTone=34-17*Math.Min(1,(u*.55+v*.45)/.77);
            double fade=overlay?0:Math.Clamp((v-.86)/.14,0,1);
            int Shade(double a,int end)=>(int)Math.Round(a*(1-fade)+end*fade);
            double tone=baseTone+(50-baseTone)*spot;
            map.SetPixel(x,y,Color.FromArgb(Shade(tone,36),Shade(tone-spot,36),Shade(tone-3*spot,34)));
        }
        return map;
    }
    static readonly Lazy<Bitmap> overlayLight=new(()=>LightMap(true)),launcherLight=new(()=>LightMap(false));
    static readonly Color BookAccent=Color.FromArgb(224,205,172),BookRule=Color.FromArgb(78,75,70);
    static void CompendiumSurface(Graphics g,Rectangle bounds,bool overlay){
        using var edges=new System.Drawing.Imaging.ImageAttributes();
        edges.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
        g.DrawImage((overlay?overlayLight:launcherLight).Value,bounds,0,0,160,90,GraphicsUnit.Pixel,edges);
        if(!overlay)g.DrawLine(Pens.Black,bounds.X,bounds.Y,bounds.X,bounds.Bottom);
    }
    static void BookNavigation(Graphics g,Rectangle bounds,bool hot,bool active=false){
        var fill=active?Color.FromArgb(68,56,41):hot?Color.FromArgb(61,57,51):Color.FromArgb(28,27,25);
        var edge=active||hot?BookAccent:Color.FromArgb(122,113,99);
        DashBox(g,bounds,fill,edge,3);
        if(active){
            using var underline=new Pen(BookAccent,2);
            g.DrawLine(underline,bounds.Left+3,bounds.Bottom-2,bounds.Right-3,bounds.Bottom-2);
        }
    }
    static void BookHighlight(Graphics g,Rectangle r,bool on=true){
        using var wash=new System.Drawing.Drawing2D.LinearGradientBrush(r,Color.FromArgb(on?34:18,Color.White),Color.FromArgb(9,Color.Wheat),0f);
        g.FillRectangle(wash,r);
        if(!on)return;
        using var edge=new Pen(Color.FromArgb(154,144,122));
        g.DrawLine(edge,r.Left,r.Top,r.Right,r.Top);
        g.DrawLine(edge,r.Left,r.Bottom,r.Right,r.Bottom);
    }

    static string CraftAction(Plan saved,Plan plan){
        string qty=plan.Crafts+(plan.Crafts==1?" craft":" crafts");
        return saved==null?"Add to wishlist · "+qty:saved==plan?"★  In wishlist · Remove":
            "Save "+qty+" · was "+saved.Crafts;
    }
    static string CraftMargin(Quote quote)=>quote.Output>0 && quote.Difference.HasValue?
        (100d*quote.Difference.Value/quote.Output.Value).ToString("+0.#;-0.#;0")+"% margin":"Margin unavailable";

    // Both clients use the same units, quote and columns. The F6 surface scales its graphics context.
    static void PaintEstimate(Graphics g,string name,Plan plan,Rectangle area,int tableGap,int rowHeight,
        Func<string,bool> link,Func<string,Rectangle,bool> hover,Action<Graphics,Rectangle,string> tile){
        var quote=Estimate(name,plan);
        bool compact=area.Width<460;
        int x=area.X,w=area.Width,right=area.Right,top=area.Top;
        int header=compact?22:28,bar=area.Height;
        int px=compact?13:16,small=compact?11:13;
        var green=Color.FromArgb(54,196,90);
        var red=Color.FromArgb(255,169,150);
        var accent=quote.Difference>0?green:quote.Difference<0?red:AtlasPaper;
        using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,
            Trimming=StringTrimming.EllipsisCharacter};
        void Text(string s,int left,int y,int width,int h,int size,Color color,bool far=false){
            using var font=new Font(s.Any(char.IsDigit)?"Segoe UI":"Georgia",size,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(color);
            fmt.Alignment=far?StringAlignment.Far:StringAlignment.Near;
            FaceText(g,s,font,brush,new Rectangle(left,y,Math.Max(width,1),h),fmt);
        }
        void Money(long? n,int edge,int y,int width,Color ink,bool signed=false,int size=0){
            if(n.HasValue)CardMoney(g,n.Value,edge,y,size==0?px:size,width,StringAlignment.Far,ink,signed,true);
            else Text("Unknown",edge-width,y-10,width,20,small,AtlasSoft,true);
        }
        using var tint=new SolidBrush(Color.FromArgb(22,Color.Black));
        using var frame=new Pen(BookRule);
        g.FillRectangle(tint,area);
        g.DrawRectangle(frame,x,top,w-1,bar-1);
        int half=w/2,pad=compact?6:11;
        int split=x+w*36/100,last=x+w*71/100;
        g.DrawLine(frame,split,top,split,top+bar-1);
        g.DrawLine(frame,last,top,last,top+bar-1);
        void Metric(int start,int end,string label,long? amount){
            Text(label,start+pad,top+3,end-start-2*pad,bar*2/5,small,AtlasSoft);
            if(amount.HasValue)CardMoney(g,amount.Value,start+pad,top+bar*2/3,compact?15:19,end-start-2*pad,StringAlignment.Near,accent,true,true);
            else Text("—",start+pad,top+bar/2,end-start-pad,bar/3,px,AtlasSoft);
        }
        Metric(x,split,quote.Difference<0?"Total loss":"Total profit",quote.Difference);
        Metric(split,last,"Per craft",quote.Difference/plan.Crafts);
        Text("Margin",last+pad,top+3,right-last-2*pad,bar*2/5,small,AtlasSoft);
        Text(quote.Output>0 && quote.Difference.HasValue?CraftMargin(quote).Replace(" margin",""):"—",last+pad,top+bar/2-2,right-last-2*pad,bar*2/5,px,accent);
        int y=top+bar+tableGap;
        int col=x+w*42/100,each=x+w*55/100,total=x+w*70/100,price=right-total-6;
        Text("MATERIALS",x,y,col-x,header,small,AtlasSoft);
        Text(compact?"EACH":"PER CRAFT",col-12,y,each-col+12,header,small,AtlasSoft,true);
        Text((compact?"× ":"TOTAL × ")+plan.Crafts,each,y,total-each,header,plan.Crafts>99?11:small,AtlasSoft,true);
        Text(compact?"TOTAL VALUE":"SELL VALUE (TOTAL)",total,y,right-total,header,small,AtlasSoft,true);
        y+=header;
        using var rule=new Pen(BookRule);
        void Row(string item,int unit,long? value,bool output){
            var bounds=new Rectangle(x,y,w,rowHeight);
            if(!output && hover(item,bounds)){
                using var wash=new SolidBrush(Color.FromArgb(22,Color.White));
                g.FillRectangle(wash,bounds);
            }
            g.DrawLine(rule,x,y,right,y);
            int icon=Math.Min(40,rowHeight-5),left=x+icon+8;
            if(icon>=16)tile(g,new Rectangle(x,y+(rowHeight-icon)/2,icon,icon),item);
            else left=x;
            bool two=rowHeight>=40;
            int line=Math.Min(22,rowHeight/2),middle=y+rowHeight/2;
            int textWidth=col-left-6;
            if(two)Text(item,left,middle-line,textWidth,line+2,px,AtlasPaper);
            else{
                Text(output?"Output":item,left,y,textWidth-(output?0:14),rowHeight,compact?13:15,AtlasPaper);
                if(!output)Text("›",col-19,y,12,rowHeight,16,BookAccent);
            }
            if(two)Text(output?"Output":link(item)?"View recipe  ›":"View uses  ›",left,middle,
                col-left-6,line,small,BookAccent);
            if(!output && wishes.ContainsKey(Pin+item))WishStar(g,col,y+rowHeight/2,6);
            Text(unit.ToString(),col+6,y,each-col-6,rowHeight,px,AtlasSoft,true);
            Text((unit*plan.Crafts).ToString(),each,y,total-each,rowHeight,px,AtlasPaper,true);
            Money(value,right,y+rowHeight/2,price,output?green:AtlasPaper,output);
            y+=rowHeight;
        }
        foreach(var part in Catalog.Recipes[name].Parts)
            Row(part.Key,part.Value,ValueOf(part.Key)*part.Value*plan.Crafts,false);
        g.DrawLine(rule,x,y,right,y);
        int costHeight=Math.Min(34,rowHeight);
        Text("Material cost",x,y,half,costHeight,px,AtlasPaper);
        Money(-quote.Cost,right,y+costHeight/2,w/2,red,true);
        y+=costHeight;
        Row(name,1,quote.Output,true);
    }
}
