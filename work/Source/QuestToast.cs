// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

partial class Loot {
    // At 1440p a pale yellow exclamation mark sits left of the new title.
    static bool ToastMark(Bitmap mark){
        int hits=0;
        for(int y=3;y<=17;y+=2){
            if(mark.GetPixel(0,y).G>130 || mark.GetPixel(15,y).G>130)continue;
            for(int x=4;x<=11;x++){
                var c=mark.GetPixel(x,y);
                if(c.G<165 || c.R<165 || c.G-c.B<20)continue;
                hits++;
                break;
            }
        }
        return hits>=6;
    }
    static string AcceptedTitle(string heading,string line){
        static string Key(string s)=>new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        string cue=Key(heading),text=Key(line);
        if(cue!="ADDEDTOJOURNAL")return null;
        foreach(var (name,id) in questNames.Value){
            var title=Key(name);
            if(!text.EndsWith(title,StringComparison.Ordinal))continue;
            string prefix=text[..^title.Length];
            if(prefix=="" || prefix=="QUEST" || prefix==questIds.Value[id].Kind.ToUpperInvariant()+"QUEST")return id;
        }
        return null;
    }
    static async Task<QuestReading> ReadQuestToast(Bitmap crop){
        // Locate the bright journal keycap to exclude it and the View prompt.
        int end=0;
        for(int x=144;x<920;x+=2){
            if(crop.GetPixel(x,30).G<188 || crop.GetPixel(x,55).G<188)continue;
            int bright=0;
            for(int y=28;y<59;y+=5)
                for(int i=x;i<x+30;i+=5)if(crop.GetPixel(i,y).G>=188)bright++;
            if(bright>=36){end=x-10;break;}
        }
        if(end==0)return new("accepted",[]);
        int width=2*Math.Max(320,end),height=180;
        var pixels=new byte[width*height];
        Array.Fill(pixels,(byte)255);
        for(int y=14;y<77;y++){
            bool header=y<42;
            if(y>=42 && y<48)continue;
            for(int x=header?34:72;x<(header?Math.Min(310,end):end);x++){
                int green=crop.GetPixel(x,y).G;
                byte shade=(byte)Math.Clamp(255-(green-(header?82:155))*4,0,255);
                int i=(y*2+(header?0:10))*width+2*x;
                pixels[i]=pixels[i+1]=pixels[i+width]=pixels[i+width+1]=shade;
            }
        }
        using var image=new SoftwareBitmap(BitmapPixelFormat.Gray8,width,height);
        image.CopyFromBuffer(pixels.AsBuffer());
        foreach(string lang in new[]{"en-US"}){
            var engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(lang));
            if(engine==null)continue;
            var result=await engine.RecognizeAsync(image);
            if(result.Lines.Count==2 && AcceptedTitle(result.Lines[0].Text,result.Lines[1].Text) is string id)
                return new("accepted",[id]);
        }
        return new("accepted",[]);
    }
}
