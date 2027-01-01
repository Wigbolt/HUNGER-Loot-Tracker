// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

partial class Loot {
    // At 1440p each title sits just above a horizontal rule, on a 33px text grid.
    static bool PinnedHeader(Bitmap strip){
        for(int y=4;y<12;y++){
            int count=0;
            for(int x=0;x<238;x+=3){
                int g=strip.GetPixel(x,y).G;
                if(g>75 && g>strip.GetPixel(x,y-2).G+22 && g>strip.GetPixel(x,y+2).G+22)count++;
            }
            if(count>=28)return true;
        }
        return false;
    }
    static bool MayHavePinned(Bitmap right)=>PinnedRows(right,true).Count!=0;
    static unsafe List<int> PinnedRows(Bitmap right,bool first){
        var rows=new List<int>();
        if(right==null || right.Width!=850 || right.Height!=1080)return rows;
        var data=right.LockBits(new Rectangle(0,0,850,1080),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            int stride=data.Stride;
            for(int n=0;n<30 && (n==0 || rows.Count!=0);n++){
                int center=75+(int)Math.Round(n*33.1),best=0,y=0;
                for(int j=center-3;j<=center+3;j++){
                    byte* p=(byte*)data.Scan0+stride*j+1;
                    int count=0;
                    for(int x=610*4;x<848*4;x+=12)
                        if(p[x]>75 && p[x]>p[x-2*stride]+22 && p[x]>p[x+2*stride]+22)count++;
                    if(count>best){best=count;y=j;}
                }
                if(best<28)continue;
                int ink=0;
                for(int j=y-20;j<y-3;j++){
                    byte* p=(byte*)data.Scan0+stride*j;
                    for(int x=757*4;x<817*4;x+=4)if(p[x+1]>175 && p[x]>145 && p[x+2]>150)ink++;
                }
                if(ink<48)continue;
                rows.Add(y);
                if(first || rows.Count==5)break;
                n+=2;
            }
        }finally{right.UnlockBits(data);}
        return rows;
    }
    const int PinWidth=460,PinHeight=34;
    static unsafe byte[] PinPixels(Bitmap right,int y){
        var pixels=new byte[PinWidth*PinHeight];
        var data=right.LockBits(new Rectangle(820-PinWidth,y-27,PinWidth,PinHeight),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            for(int j=0;j<PinHeight;j++){
                byte* p=(byte*)data.Scan0+j*data.Stride;
                for(int x=0;x<PinWidth;x++,p+=4)pixels[j*PinWidth+x]=(byte)Math.Clamp((p[1]-167)*5,0,255);
            }
        }finally{right.UnlockBits(data);}
        return pixels;
    }
    static string PinTextMatch(string line,Dictionary<string,string> titles){
        static string Key(string s)=>new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        string text=Key(line);
        string found=null;
        int best=3;
        foreach(var (name,id) in titles){
            string key=Key(name);
            if(key.Length<2 || key.Length>text.Length)continue;
            int errors=0,limit=key.Length>=12?2:key.Length>=7?1:0;
            for(int i=1;i<=key.Length && errors<=limit;i++)
                if(text[^i]!=key[^i])errors++;
            if(errors>limit || errors>best)continue;
            if(errors==best && found!=id){found=null;continue;}
            best=errors;
            found=id;
        }
        return found;
    }
    static async Task<string[]> ReadPinnedQuests(Bitmap right,Dictionary<string,string> titles){
        var rows=PinnedRows(right,false);
        if(rows.Count==0)return Array.Empty<string>();
        var strips=rows.Select(y=>PinPixels(right,y)).ToArray();
        var ids=new string[rows.Count];
        foreach(string lang in new[]{"en-US"}){
            if(ids.All(id=>id!=null))break;
            try{
                var engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(lang));
                if(engine==null)continue;
                const int width=PinWidth*2+40,step=100;
                var bytes=new byte[width*step*rows.Count];
                Array.Fill(bytes,(byte)255);
                for(int r=0;r<rows.Count;r++)
                    for(int y=0;y<PinHeight;y++)
                        for(int x=0;x<PinWidth;x++){
                            int i=(step*r+y*2+16)*width+20+2*x;
                            bytes[i]=bytes[i+1]=bytes[i+width]=bytes[i+width+1]=(byte)(255-strips[r][y*PinWidth+x]);
                        }
                using var image=new SoftwareBitmap(BitmapPixelFormat.Gray8,width,step*rows.Count);
                image.CopyFromBuffer(bytes.AsBuffer());
                var result=await engine.RecognizeAsync(image);
                foreach(var line in result.Lines){
                    var last=line.Words.LastOrDefault();
                    if(last==null || last.BoundingRect.Right<width-58)continue;
                    int r=(int)last.BoundingRect.Y/step;
                    if(r>=0 && r<ids.Length)ids[r]??=PinTextMatch(line.Text,titles);
                }
            }catch(Exception e) when(e is System.Runtime.InteropServices.COMException or ArgumentException or
                InvalidOperationException or NotSupportedException or TypeLoadException){}
        }
        return ids.Where(id=>id!=null).Distinct().ToArray();
    }
}
