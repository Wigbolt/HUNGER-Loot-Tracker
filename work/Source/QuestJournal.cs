// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Globalization;
using Windows.Media.Ocr;

partial class Loot {
    // Measured in the same 1440-high coordinates as the rest of the scanner.
    // The white selected tab is independent of the language of the heading.
    static string JournalTab(Bitmap image){
        int ox=image.Width==256?448:0,oy=ox==0?0:160;
        int Bright(int x,int threshold=186){
            int n=0;
            for(int j=169;j<=193;j+=4)
                for(int i=x-12;i<=x+12;i+=4)if(image.GetPixel(i-ox,j-oy).G>threshold)n++;
            return n;
        }
        bool timed=Bright(566,69)>=32;
        int a=Bright(622),b=Bright(678),c=timed?Bright(566):0;
        bool Rule(int x){
            int center=image.GetPixel(x-ox,181-oy).G;
            return center>image.GetPixel(x-ox,175-oy).G+18 && center>image.GetPixel(x-ox,185-oy).G+18;
        }
        // Completed dailies add a fourth button. The divider now ends at
        // x=472. Check the gap as well as all four buttons before mapping tabs.
        if(timed && Bright(510,69)>=32){
            int d=Bright(510),edge=0,gap=0;
            for(int x=453;x<=469;x+=4)if(Rule(x))edge++;
            for(int x=477;x<=489;x+=4)if(Rule(x))gap++;
            if(edge<4 || gap>1 || Bright(622,69)<32 || Bright(678,69)<32 ||
                (a>12?1:0)+(b>12?1:0)+(c>12?1:0)+(d>12?1:0)!=1)return "";
            return d>=35?"active":c>=35?"done":a>=35?"timed-active":b>=35?"timed-done":"";
        }
        if((a>12?1:0)+(b>12?1:0)+(c>12?1:0)!=1 || Math.Max(c,Math.Max(a,b))<35)return "";
        int line=0;
        for(int x=453;x<(timed?528:584);x+=4)if(Rule(x))line++;
        if(line<(timed?14:24))return "";
        if(timed)return c>12?"active":a>12?"done":"timed-active";
        return a>b?"active":"done";
    }
    static bool JournalVisible(Bitmap image)=>JournalTab(image)!="";

    // Locate complete title lines independently. Partial cards at either edge
    // are deliberately ignored until they enter the visible area.
    static unsafe List<Rectangle> JournalRows(Bitmap image,bool done,bool timed=false){
        var rows=new List<Rectangle>();
        var data=image.LockBits(new Rectangle(0,0,800,1440),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            int top=0,bottom=0,left=0,right=0;
            for(int y=218;y<1270;y++){
                byte* p=(byte*)data.Scan0+y*data.Stride;
                int a=590,b=0,count=0;
                // The selected timed row has a bright hourglass spanning both
                // text lines. Keep it outside the title segmentation area.
                for(int x=148;x<(timed?564:590);x++){
                    if(p[4*x+1]<110)continue;
                    a=Math.Min(a,x);b=x;count++;
                }
                if(count>=2){
                    if(top==0){top=y;left=590;right=0;}
                    bottom=y;left=Math.Min(left,a);right=Math.Max(right,b);
                }
                if(top==0 || y-bottom<4)continue;
                int h=bottom-top+1,mid=(top+bottom)/2;
                if(h>=15 && h<=34 && left<=170 && right-left>=25 && top>=232){
                    int green=0,giver=0;
                    for(int j=mid-31;j<mid+3;j++){
                        byte* line=(byte*)data.Scan0+j*data.Stride;
                        for(int x=605;x<=665;x+=2)
                            if(line[4*x+1]>115 && line[4*x+1]>line[4*x+2]+21)green++;
                    }
                    for(int j=mid-38;j<mid-19;j++){
                        byte* line=(byte*)data.Scan0+j*data.Stride;
                        for(int x=149;x<270;x+=2)if(line[4*x+1]>98)giver++;
                    }
                    if(giver>=22 && (done?green>=70:green<40))rows.Add(new(left,top,right-left+1,h));
                }
                top=0;
            }
        }finally{image.UnlockBits(data);}
        return rows;
    }
    static int TitleDistance(string a,string b){
        var costs=Enumerable.Range(0,b.Length+1).ToArray();
        for(int i=1;i<=a.Length;i++){
            int diagonal=costs[0]++;
            for(int j=1;j<=b.Length;j++){
                int old=costs[j];
                costs[j]=Math.Min(1+Math.Min(old,costs[j-1]),diagonal+(a[i-1]==b[j-1]?0:1));
                diagonal=old;
            }
        }
        return costs[b.Length];
    }
    static string JournalMatch(string text){
        static string Key(string s)=>new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        string key=Key(text);
        if(key.Length<2)return null;
        int limit=key.Any(c=>c>127)?0:Math.Min(3,key.Length/7);
        var candidates=questNames.Value.Select(p=>(key:Key(p.Key),id:p.Value))
            .Where(p=>Math.Abs(p.key.Length-key.Length)<=limit)
            .Select(p=>(distance:TitleDistance(key,p.key),p.id)).OrderBy(p=>p.distance).Take(2).ToArray();
        if(candidates.Length==0 || candidates[0].distance>limit ||
            candidates.Length>1 && candidates[1].distance==candidates[0].distance)return null;
        return candidates[0].id;
    }
    static async Task<QuestReading> ReadJournal(Bitmap image){
        string tab=JournalTab(image);
        if(tab=="")return new("",[]);
        bool timed=tab is "timed-active" or "timed-done";
        var rows=JournalRows(image,tab is "done" or "timed-done",timed);
        if(rows.Count is 0 or >10)return new(tab,[]);
        var ids=new string[rows.Count];
        var engine=OcrEngine.TryCreateFromLanguage(new Language("en-US"));
        if(engine!=null && ids.Any(id=>id==null)){
            const int width=920,step=100;
            var bytes=new byte[width*step*rows.Count];
            Array.Fill(bytes,(byte)255);
            for(int i=0;i<rows.Count;i++){
                var r=rows[i];
                for(int y=0;y<r.Height+4;y++)
                    for(int x=0;x<r.Width+4;x++){
                        int j=(i*step+10+2*y)*width+12+2*x;
                        byte shade=(byte)Math.Clamp(350-2*image.GetPixel(r.X-2+x,r.Y-2+y).G,0,255);
                        bytes[j]=bytes[j+1]=bytes[j+width]=bytes[j+width+1]=shade;
                    }
            }
            using var sheet=new SoftwareBitmap(BitmapPixelFormat.Gray8,width,step*rows.Count);
            sheet.CopyFromBuffer(bytes.AsBuffer());
            var result=await engine.RecognizeAsync(sheet);
            foreach(var line in result.Lines){
                if(line.Words.Count==0)continue;
                int i=(int)line.Words[0].BoundingRect.Y/step;
                if(i>=0 && i<ids.Length)ids[i]??=JournalMatch(line.Text);
            }
        }
        var matched=ids.Where(id=>id!=null && (!timed ||
            questIds.Value[id].Kind!="story")).Distinct().ToArray();
        return new(tab,matched,tab=="timed-active" && matched.Length==rows.Count && EntireTimedList(image,rows));
    }
    // A clipped first card, a missing middle row or ink below the last
    // card makes this an additive scan only. Never infer completion here.
    static bool EntireTimedList(Bitmap image,List<Rectangle> rows){
        if(rows.Count is <1 or >8)return false;
        for(int i=0;i<rows.Count;i++)
            if(Math.Abs(rows[i].Top+rows[i].Height/2-(282+i*116))>8)return false;
        int ink=0;
        for(int y=rows[^1].Bottom+30;y<1260;y+=3)
            for(int x=145;x<690;x+=3)
                if(image.GetPixel(x,y).G>90 && ++ink>12)return false;
        return true;
    }
}
