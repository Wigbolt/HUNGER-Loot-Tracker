// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    static void CardText(Graphics g, string text, float size, int x, int y, Color color, bool title = false)
    {
        using (var f = UiFont.Pixels(size,UiFont.Weight.Semibold))
        using (var ink = new SolidBrush(color))
        using (var align = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            FaceText(g,text,f,ink,new RectangleF(x,y,0,0),align);
    }
    static void CardMoney(Graphics g,long amount,int center,int y,int size,int limit,
        StringAlignment align=StringAlignment.Center,Color? color=null,bool signed=false,bool coinFirst=false,bool headline=false,bool compact=false)
    {
        long value=Math.Abs(amount);
        long[] parts={value/10000,value/100%100,value%100};
        int coin=headline?size*7/10:coinFirst?size:Math.Min(size,16);
        int pad=headline?8:4,gap=headline?22:9,width=-gap;
        if(compact){coin=Math.Max(10,size*9/10);pad=2;gap=Math.Max(3,size/4);width=-gap;}
        string sign=signed && amount!=0?(amount>0?"+":"−"):"";
        using var font=UiFont.Pixels(size,UiFont.Weight.Semibold);
        using var ink=new SolidBrush(color??AtlasPaper);
        using var fmt=(StringFormat)StringFormat.GenericTypographic.Clone();
        fmt.LineAlignment=StringAlignment.Center;
        int prefix=coinFirst && sign!=""?(int)Math.Ceiling(g.MeasureString(sign,font,1000,fmt).Width)+pad:0;
        width+=prefix;
        var runs=new List<(int index,string text,int length)>();
        for(int i=0;i<3;i++){
            if(parts[i]==0 && (i!=2 || value!=0))continue;
            string text=(coinFirst?"":sign)+parts[i];
            if(!coinFirst)sign="";
            int length=(int)Math.Ceiling(g.MeasureString(text,font,1000,fmt).Width);
            runs.Add((i,text,length));
            width+=length+pad+coin+gap;
        }
        var state=g.Save();
        float fit=Math.Min(1,limit/(float)width);
        float offset=align==StringAlignment.Near?0:align==StringAlignment.Far?1:.5f;
        g.TranslateTransform(center-width*fit*offset,y);
        g.ScaleTransform(fit,fit);
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        if(prefix>0)FaceText(g,sign,font,ink,new RectangleF(0,-1,0,0),fmt);
        int x=prefix;
        foreach(var run in runs){
            var bounds=new RectangleF(x+(coinFirst?coin+pad:0),-1,0,0);
            if(compact && signed && amount>0){
                using var path=new System.Drawing.Drawing2D.GraphicsPath();
                path.AddString(run.text,font.FontFamily,(int)font.Style,font.Size,bounds,fmt);
                using var edge=new Pen(Color.Black,2){LineJoin=System.Drawing.Drawing2D.LineJoin.Round};
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawPath(edge,path);
                g.FillPath(ink,path);
            }else FaceText(g,run.text,font,ink,bounds,fmt);
            g.DrawImage(exportCoins?[run.index]??CoinSprite(run.index,64),new Rectangle(x+(coinFirst?0:run.length+pad),(headline?3:0)-coin/2,coin,coin));
            x+=coin+gap+run.length+pad;
        }
        g.Restore(state);
    }
    static Bitmap RunCard(Expedition run,List<Expedition> history)
    {
        var stats=new ExtractionStats(history);
        bool success=run.result=="Extracted";
        bool record=success && stats.best!=null && run.value>stats.best.value;
        Color accent=success?Gold:Color.FromArgb(228,148,121);
        var finds=SortedFinds(run);
        var card=new Bitmap(1200,675);
        using(var g=Graphics.FromImage(card))
        using(var border=new Pen(Color.FromArgb(128,115,92)))
        using(var divider=new Pen(Color.FromArgb(71,63,53)))
        using(var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)) {
            g.Clear(Color.FromArgb(21,19,17));
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            ReportScene(g,success);
            g.DrawRectangle(border,13,13,1173,648);
            g.DrawRectangle(divider,17,17,1165,640);
            DateTime stamp;
            if(run.id!=null && run.id.Length>=19 && DateTime.TryParseExact(run.id.Substring(4,15),"yyyyMMdd-HHmmss",
                System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out stamp))
                CardText(g,stamp.ToString("dd MMM yyyy",System.Globalization.CultureInfo.InvariantCulture),16,106,47,Paper);
            string title="E X P E D I T I O N    /    "+(history.Count+1).ToString("000");
            if(run.map!=null) title+="    ·    "+run.map;
            string group=PartyLabel(run.party);
            if(group.Length>0) title+="    ·    "+group;
            CardText(g,title,17,600,51,Paper);
            CardText(g,success?"Extracted":"Fallen",71,600,111,success?Paper:accent);
            Rule(g,448,163,304,accent);
            CardText(g,success?"LOOT VALUE":"LAST OBSERVED VALUE",17,600,193,Muted);
            CardMoney(g,run.value,600,256,66,796,headline:true);
            string badge=record?"NEW PERSONAL BEST":!success?"EXPEDITION LOST":stats.wins==0?"FIRST EXTRACTION":
                stats.streak>0?(stats.streak+1)+" EXTRACTIONS IN A ROW":"SUCCESSFUL EXTRACTION";
            if(record && stats.best.value>0) {
                decimal change=(run.value-(decimal)stats.best.value)*100/stats.best.value;
                if(change>=1 && change<10000) badge+="    +"+Math.Round(change)+"%";
            }
            if(!success && finds.Count>0 && run.value>0)
                badge="TOP FIND    /    "+Math.Round(100m*finds[0].value/run.value)+"% OF LOOT VALUE";
            if(run.cause!=null) badge="CAUSE OF DEATH    /    "+run.cause.ToUpperInvariant();
            g.DrawLine(border,53,335,344,335);
            g.DrawLine(border,856,335,1147,335);
            SlotFrame(g,new Rectangle(351,309,498,52));
            if(record) {
                using(var crest=new SolidBrush(Gold))
                foreach(int x in new[]{385,815}) {
                    g.FillPolygon(crest,new[]{new Point(x-11,329),new Point(x-5,334),new Point(x,325),
                        new Point(x+5,334),new Point(x+11,329),new Point(x+8,341),new Point(x-8,341)});
                    g.FillRectangle(crest,x-8,343,16,2);
                }
            }
            CardText(g,badge,21,600,335,accent);
            JournalText(g,success?"Top finds":"Top finds before death",57,390,25,Paper);
            JournalText(g,"Run breakdown",652,390,25,Paper);
            g.DrawLine(divider,600,381,600,562);
            for(int i=0;i<3;i++) {
                int y=440+i*49;
                g.DrawLine(divider,650,y-24,1144,y-24);
                bool split=run.protectedLoot.HasValue;
                string label=i==2?"Time in raid":split?(i==0?"Loot in lockbox":"Loot outside lockbox"):(i==0?"Item value":"Loose coins");
                if(split && run.cachedSplit && i<2) label=i==0?"Last seen in lockbox":"Outside lockbox (est.)";
                JournalText(g,label,650,y,19,Muted);
                if(i==2) CardText(g,run.Duration,24,1039,y,Paper);
                else if(split) CardMoney(g,i==0?run.protectedLoot.Value:run.value-run.protectedLoot.Value,1039,y,22,208);
                else CardMoney(g,i==0?ReportCalculations.Gain(run.value,run.pouch):run.pouch,1039,y,22,208);
            }
            DrawFinds(g,finds,accent,divider);
            if(run.finds.Count==0) {
                bool unavailable=run.value>run.pouch;
                JournalText(g,unavailable?"Item details unavailable":run.pouch>0?"All value came from coins":"No new items confirmed",56,452,21,Paper);
                JournalText(g,unavailable?"The saved totals are shown on the right.":"Only items above your starting count appear here.",56,493,16,Muted);
            }
            g.DrawLine(border,54,578,1146,578);
            g.DrawIcon(icon,new Rectangle(55,598,38,38));
            JournalText(g,Brand,105,617,17,Muted);
            DrawComparisons(g,stats);
            var marks=ReportMarks(run,stats);
            foreach(var mark in marks) mark.Draw(g);
            card.Tag=marks;
        }
        return card;
    }
}
