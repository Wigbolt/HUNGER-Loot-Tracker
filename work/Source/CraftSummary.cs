// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

partial class Loot {
    static readonly Color BookAccent=Color.FromArgb(224,205,172);
    static void RecipeRow(Graphics g,Rectangle bounds,bool selected,bool hot=false){
        using var fill=new SolidBrush(selected?Color.FromArgb(56,46,31):hot?Color.FromArgb(47,46,42):AtlasRail);
        g.FillRectangle(fill,bounds);
        if(selected){
            using var stripe=new SolidBrush(AtlasGold);
            g.FillRectangle(stripe,bounds.X,bounds.Y,3,bounds.Height);
        }
        using var rule=new Pen(AtlasRule);
        g.DrawLine(rule,bounds.X,bounds.Bottom-1,bounds.Right-1,bounds.Bottom-1);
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
        return saved==null?"☆  Save to wishlist · "+qty:saved==plan?"★  Remove from wishlist":
            "★  Update · "+qty;
    }
    static string CraftMargin(CraftingRules.Quote quote)=>quote.Margin is double margin?
        margin.ToString("+0.#;-0.#;0")+"% margin":"Margin unavailable";

    // Both clients use the same units, quote and columns. The F6 surface scales its graphics context.
    static void PaintEstimate(Graphics g,string name,Plan plan,Rectangle area,int tableGap,int rowHeight,
        Func<string,bool> link,Func<string,Rectangle,bool> hover,Action<Graphics,Rectangle,string> tile){
        var quote=Estimate(name,plan);
        bool compact=area.Width<460;
        int x=area.X,w=area.Width,right=area.Right,top=area.Top;
        int header=compact?22:28,bar=area.Height;
        int px=compact?13:16,small=compact?11:13;
        var green=ProfitInk;
        var red=Color.FromArgb(255,169,150);
        var accent=quote.Difference>0?green:quote.Difference<0?red:AtlasPaper;
        using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,
            Trimming=StringTrimming.EllipsisCharacter};
        void Text(string s,int left,int y,int width,int h,int size,Color color,bool far=false){
            using var font=new Font("Segoe UI",size,color==AtlasGold || (color==accent && size==px)?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(color);
            fmt.Alignment=far?StringAlignment.Far:StringAlignment.Near;
            FaceText(g,s,font,brush,new Rectangle(left,y,Math.Max(width,1),h),fmt);
        }
        void Money(long? n,int edge,int y,int width,Color ink,bool signed=false,int size=0){
            if(n.HasValue)CardMoney(g,n.Value,edge,y,size==0?px:size,width,StringAlignment.Far,ink,signed,compact:true);
            else Text("Unknown",edge-width,y-10,width,20,small,AtlasSoft,true);
        }
        using var tint=new SolidBrush(AtlasRail);
        using var frame=new Pen(AtlasRule);
        g.FillRectangle(tint,area);
        g.DrawRectangle(frame,x,top,w-1,bar-1);
        int half=w/2,pad=compact?6:11;
        int split=x+w*36/100,last=x+w*71/100;
        g.DrawLine(frame,split,top,split,top+bar-1);
        g.DrawLine(frame,last,top,last,top+bar-1);
        void Metric(int start,int end,string label,long? amount){
            Text(label,start+pad,top+3,end-start-2*pad,bar*2/5,small,AtlasSoft);
            if(amount.HasValue)CardMoney(g,amount.Value,start+pad,top+bar*2/3,compact?15:19,end-start-2*pad,StringAlignment.Near,accent,true,compact:true);
            else Text("—",start+pad,top+bar/2,end-start-pad,bar/3,px,AtlasSoft);
        }
        Metric(x,split,quote.Difference<0?"Total loss":"Total profit",quote.Difference);
        Metric(split,last,"Per craft",quote.Difference/plan.Crafts);
        Text("Margin",last+pad,top+3,right-last-2*pad,bar*2/5,small,AtlasSoft);
        Text(quote.Output>0 && quote.Difference.HasValue?CraftMargin(quote).Replace(" margin",""):"—",last+pad,top+bar/2-2,right-last-2*pad,bar*2/5,px,accent);
        int y=top+bar+tableGap;
        int col=x+w*42/100,each=x+w*56/100,total=x+w*71/100,price=right-total-2*pad;
        using var heading=new SolidBrush(Color.FromArgb(47,46,42));
        g.FillRectangle(heading,x,y,w,header);
        Text("Materials",x+pad,y,col-x-pad,header,small,AtlasGold);
        Text(w<515?"Each":"Per craft",col,y,each-col-4,header,small,AtlasGold,true);
        Text((w<515?"× ":"Total × ")+plan.Crafts,each,y,total-each-4,header,small,AtlasGold,true);
        Text("Sell value",total,y,right-total-pad,header,small,AtlasGold,true);
        void Columns(int start,int height){
            g.DrawLine(frame,col,start,col,start+height-1);
            g.DrawLine(frame,each,start,each,start+height-1);
            g.DrawLine(frame,total,start,total,start+height-1);
        }
        Columns(y,header);
        y+=header;
        void Row(string item,int unit,long? value,bool output){
            var bounds=new Rectangle(x,y,w,rowHeight);
            RecipeRow(g,bounds,false,!output && hover(item,bounds));
            Columns(y,rowHeight);
            int icon=Math.Min(40,rowHeight-5),left=x+icon+12;
            if(icon>=16)tile(g,new Rectangle(x+5,y+(rowHeight-icon)/2,icon,icon),item);
            else left=x+5;
            bool two=rowHeight>=40;
            int line=Math.Min(22,rowHeight/2),middle=y+rowHeight/2;
            bool pinned=!output && wishes.ContainsKey(Pin+item);
            int textWidth=col-left-(pinned?21:6);
            if(two)Text(item,left,middle-line,textWidth,line+2,px,AtlasPaper);
            else{
                Text(output?"Output":item,left,y,textWidth-(output?0:14),rowHeight,compact?13:15,AtlasPaper);
                if(!output && !pinned)Text("›",col-19,y,12,rowHeight,16,AtlasGold);
            }
            if(two)Text(output?"Output":link(item)?"View recipe  ›":"View uses  ›",left,middle,
                col-left-6,line,small,AtlasGold);
            if(pinned)WishStar(g,col-10,y+rowHeight/2,6);
            Text(unit.ToString(),col+2,y,each-col-8,rowHeight,px,AtlasSoft,true);
            Text((unit*plan.Crafts).ToString(),each,y,total-each-6,rowHeight,px,AtlasPaper,true);
            Money(value,right-pad,y+rowHeight/2,price,output?green:AtlasPaper,output);
            y+=rowHeight;
        }
        foreach(var part in Catalog.Recipes[name].Parts)
            Row(part.Key,part.Value,CraftingRules.Amount(ValueOf(part.Key),part.Value,plan.Crafts),false);
        int costHeight=Math.Min(34,rowHeight);
        g.FillRectangle(heading,x,y,w,costHeight);
        Text("Material cost",x+pad,y,half,costHeight,px,AtlasPaper);
        Money(-quote.Cost,right-pad,y+costHeight/2,w/2,red,true);
        y+=costHeight;
        Row(name,1,quote.Output,true);
    }
}
