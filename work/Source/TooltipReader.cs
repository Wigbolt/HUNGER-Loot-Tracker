// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

partial class Loot {
    // All three template sizes must agree. Titles can only disambiguate within a family.
    static readonly Dictionary<Product,Product[]> sharedArt=new();
    static readonly HashSet<string> conflictingTitles=new();
    static void IndexArt(){
        sharedArt.Clear();
        conflictingTitles.Clear();
        foreach(var group in products.GroupBy(p=>TitleKey(p.name)))
            if(group.Select(p=>(p.price,p.max)).Distinct().Skip(1).Any())
                conflictingTitles.Add(group.Key);
        var groups=products.GroupBy(p=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(p.variants.SelectMany(a=>a).ToArray().AsSpan()))));
        foreach(var group in groups){
            var rows=group.ToArray();
            if(rows.Length>1)foreach(var p in rows)sharedArt[p]=rows;
        }
    }

    static Product[] SharedCandidates(float[] pixels){
        var scores=Batch.Evaluate(pixels);
        int k=-1;
        float best=.64f;
        for(int i=0;i<iconProducts.Length*3;i++)if(scores[i]>best){best=scores[i];k=i/3;}
        if(k<0 || !sharedArt.TryGetValue(iconProducts[k],out var group))return null;
        return group;
    }

    // At 90% scale OCR sometimes splits a lowercase m into rn. Reject collisions below.
    static string TitleKey(string text)=>new string(text.Normalize(System.Text.NormalizationForm.FormD)
        .Where(char.IsLetterOrDigit).ToArray())
        .ToUpperInvariant().Replace("M","RN");
    static Product ResolveTitle(Product[] candidates,string text){
        var key=TitleKey(text);
        if(key.Length<4 || conflictingTitles.Contains(key))return null;
        Product result=null;
        foreach(var p in candidates){
            if(TitleKey(p.name)!=key)continue;
            if(result!=null && (result.name!=p.name || result.price!=p.price || result.max!=p.max))return null;
            result=p;
        }
        return result!=null && result.price>0 ? result : null;
    }

    const int TitleWidth=582,TitleHeight=38;
    static Rectangle TitleRegion(Rectangle slot)=>new(slot.Right+28,slot.Top+53,TitleWidth,TitleHeight);
    static byte[] TitleInk(Bitmap tile){
        var ink=new byte[TitleWidth*TitleHeight];
        int bright=0,dark=0;
        var rect=new Rectangle(0,0,TitleWidth,TitleHeight);
        var data=tile.LockBits(rect,System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try {
            for(int y=0;y<TitleHeight;y++)
            for(int x=0;x<TitleWidth;x++){
                int level;
                unsafe {
                    var px=(byte*)data.Scan0+y*data.Stride+x*4;
                    // Locked recipes are saturated red. Averaging RGB erased
                    // the letters before OCR ever received a title.
                    level=px[2]>px[1]+50 && px[2]>px[0]+50 ? Math.Min(255,px[2]+22) : (px[0]+px[1]+px[2])/3;
                }
                if(x<100 && level<70)dark++;
                if(level>=117 && x<100)bright++;
                ink[y*TitleWidth+x]=(byte)level;
            }
        } finally { tile.UnlockBits(data); }
        return dark>2300 && bright>=55?ink:null;
    }

    static bool SameTitle(byte[] a,byte[] b){
        if(a==null || b==null)return false;
        int diff=0,total=0;
        for(int i=0;i<a.Length;i++){
            bool x=a[i]>=117,y=b[i]>=117;
            if(x!=y)diff++;
            if(x||y)total++;
        }
        return total>0 && diff*12<=total;
    }

    static OcrEngine titleEngine;
    static async Task<string> RecognizeTitle(byte[] ink,Product[] family){
        string title=await ReadTitle(ink);
        if(ResolveTitle(family,title)!=null)return title;
        if(family[0].skin || family.Any(p=>p.name.Contains(" Recipe - "))){
            title=await ReadTitle(ink,threshold:122);
            if(ResolveTitle(family,title)!=null)return title;
        }
        // A second pass preserves fine strokes lost to scaling. No fuzzy price guesses.
        title=await ReadTitle(ink,true);
        if(ResolveTitle(family,title)!=null)return title;
        return await ReadTitle(ink,padded:true);
    }
    static async Task<string> ReadTitle(byte[] ink,bool grayscale=false,bool padded=false,int threshold=117){
        // One small monochrome line on a worker. No game frames or text leave this process.
        try {
            titleEngine??=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
            if(titleEngine==null)return "";
            int pad=padded?20:0,w=TitleWidth*2+2*pad,h=TitleHeight*2+2*pad;
            var bytes=new byte[w*h];
            if(padded)Array.Fill(bytes,(byte)255);
            for(int i=0;i<ink.Length;i++){
                int j=2*(i%TitleWidth)+2*w*(i/TitleWidth)+pad*(w+1);
                int shade=grayscale?255-ink[i]:ink[i]<(padded?155:threshold)?255:0;
                bytes[j]=bytes[j+1]=bytes[j+w]=bytes[j+w+1]=(byte)shade;
            }
            using var image=new SoftwareBitmap(BitmapPixelFormat.Gray8,w,h);
            image.CopyFromBuffer(bytes.AsBuffer());
            var result=await titleEngine.RecognizeAsync(image);
            if(result.Lines.Count==0)return "";
            var line=result.Lines[0];
            // The game can append a separate quantity badge to the item title.
            return System.Text.RegularExpressions.Regex.Replace(line.Text,@"\s+[×xX]\s*\d+\s*$","");
        }catch(Exception ex) when(ex is System.Runtime.InteropServices.COMException or ArgumentException or
            InvalidOperationException or NotSupportedException or TypeLoadException){
            return "";
        }
    }

    // Poll completed work only while the same slot, artwork and title are still visible.
    Task<string> titleWork;
    Rectangle titleSlot;
    Product[] titleFamily;
    byte[] titlePixels;
    long titleSeen,titleAttempt;
    bool titleRetried;
    bool titleVisited;
    void ForgetTitle(){
        titleFamily=null;
        titlePixels=null;
        titleSlot=Rectangle.Empty;
    }

    // The inventory rim pulses. A dim rim may still have the same item and tooltip.
    // Keep the stricter border check for ordinary icon prices in HighlightedSlot.
    static bool CanProbeTitle(HoverProbe probe)=>probe.reason is "unmatched" or "weak-rim";
    static Product[] TitleFamily(Bitmap source,int x,int y){
        if(x<0 || y<0 || x+106>source.Width || y+106>source.Height || !Filled(source,x,y,106))return null;
        return SharedCandidates(IconFeatures(source,x,y,false));
    }

    // For close stash matches, require an exact title and a plausible icon score.
    // Keep a stable family reference so VerifyTitle can compare consecutive frames.
    Product[] stashCandidates;
    Product[] StashFamily(Bitmap source,int x,int y,bool wide){
        var features=IconFeatures(source,x,y,wide);
        var shared=SharedCandidates(features);
        if(shared!=null)return shared;
        var scores=Batch.Evaluate(features);
        if(!wide && EpicKeyMarks(source,x,y)){
            int best=Array.IndexOf(scores,scores.Max())/3;
            if(scores.Max()>.42f && EpicKeys.Contains(iconProducts[best].name) &&
                sharedArt.TryGetValue(iconProducts[best],out var keys))return keys;
        }
        float cutoff=Math.Max(.50f,scores.Max()-.06f);
        float Score(int i)=>Math.Max(scores[3*i],Math.Max(scores[3*i+1],scores[3*i+2]));
        var candidates=Enumerable.Range(0,iconProducts.Length).Where(i=>Score(i)>=cutoff)
            .OrderByDescending(Score).Take(3).Select(i=>iconProducts[i]).ToArray();
        if(candidates.Length==0)return null;
        if(stashCandidates==null || !stashCandidates.SequenceEqual(candidates))stashCandidates=candidates;
        return stashCandidates;
    }

    byte[] ReadHoverTitle(Rectangle slot){
        var region=TitleRegion(slot);
        if(region.Right>2560 || region.Bottom>1440)return null;
        if(!slot.Contains(GridCursor) || Control.MouseButtons!=MouseButtons.None ||
            GetForegroundWindow()!=gameWindow)return null;
        PlanHover(region); // Preserve immediate title recognition. Rechecks use DXGI.
        using var tile=new Bitmap(TitleWidth,TitleHeight);
        try {
            using var g=Graphics.FromImage(tile);
            CaptureRegion(g,region.Left,region.Top,region.Width,region.Height,true,true);
        }catch(System.ComponentModel.Win32Exception){ForgetTitle();return null;}
        if(!slot.Contains(GridCursor) || GetForegroundWindow()!=gameWindow){ForgetTitle();return null;}
        return TitleInk(tile);
    }

    Entry InspectTitle(Bitmap source,Rectangle slot,int x,int y){
        if(!hoverEnabled.Checked || slot.Width!=106 || !slot.Contains(GridCursor) ||
            Control.MouseButtons!=MouseButtons.None)return null;
        var family=TitleFamily(source,x,y);
        if(family==null)return null;
        titleVisited=true;
        if(titleWork?.IsCompleted==false)return null;
        return VerifyTitle(source,slot,x,y,family,ReadHoverTitle(slot),Environment.TickCount64);
    }

    Entry VerifyTitle(Bitmap source,Rectangle slot,int x,int y,Product[] family,byte[] ink,long now){
        if(slot!=titleSlot || family!=titleFamily || now-titleSeen>1500){
            titleFamily=family;
            titleSlot=slot;
            titlePixels=null;
            titleAttempt=now-200;
            titleRetried=false;
        }
        titleSeen=now;
        // Keep the last reading across a brief cursor exit, but never display it
        // without a matching title and icon on the current frame.
        if(ink==null)return null;
        if(SameTitle(ink,titlePixels) && titleWork?.IsCompletedSuccessfully==true){
            var p=ResolveTitle(family,titleWork.Result);
            if(p!=null){
                int qty=p.max==1 || slot.Width==218?1:CheckedCount(p,HoverAmount(source,x+74,y+77));
                if(qty<1){
                    int badge=CheckedCount(p,BadgeCount(ink));
                    if(badge>1 && badge==BadgeCount(titlePixels))qty=badge;
                    else if(badge<1)qty=NearbyCount(source,x+74,y+77,p);
                }
                if(qty>0)return new Entry{item=p,bounds=slot,count=qty,slot=-1};
            }
            if(p!=null || titleRetried || now-titleAttempt<350)return null;
            titleRetried=true;
        }
        if(now-titleAttempt>=200){
            titleAttempt=now;
            titlePixels=ink;
            titleWork=Task.Run(()=>RecognizeTitle(ink,family));
        }
        return null;
    }

    static Dictionary<string,string[]> LoadCraftHints(string path){
        try {
            if(!File.Exists(path) || new FileInfo(path).Length>512000)return new();
            var map=System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText(path));
            if(map!=null && map.Values.All(v=>v!=null && v.Length>0 && v.All(t=>!string.IsNullOrWhiteSpace(t))))return map;
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException){}
        return new();
    }
    static Dictionary<string,string[]> craftHints=>Catalog.Hints;
    static string[] CraftRows(Product p)=>setup.Recipes?BookRows(p):null;
    static string[] BookRows(Product p){
        if(p==null || sharedArt.ContainsKey(p) || conflictingTitles.Contains(TitleKey(p.name)))return null;
        return (visibleRecipes??craftHints).GetValueOrDefault(p.name);
    }
    static int CraftHeight(string[] rows)=>rows==null?0:34+Math.Min(5,rows.Length)*21;
    static void PaintCraft(Graphics g,string[] rows){
        SlotFrame(g,new Rectangle(0,0,280,CraftHeight(rows)));
        using var font=GameFace(15);
        using var accent=new SolidBrush(Gold);
        using var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
        g.DrawString(rows.Length>5?$"Crafting   ·   5 of {rows.Length} recipes":"Used in crafting",font,accent,12,7);
        for(int i=0;i<Math.Min(5,rows.Length);i++)
            g.DrawString(rows[i],font,Brushes.WhiteSmoke,new Rectangle(12,30+i*21,256,21),fmt);
    }
    static Rectangle HoveredSquare(bool full,Point cursor){
        int dx=cursor.X-(full?107:1116),dy=cursor.Y-(full?224:731);
        if(dx<0 || dy<0 || dx/112>=(full?12:10) || dy/112>=7 || dx%112>=106 || dy%112>=106)
            return Rectangle.Empty;
        var r=new Rectangle(cursor.X-dx%112,cursor.Y-dy%112,106,106);
        return r.Bottom<=1440?r:Rectangle.Empty;
    }
    void ContainerHint(Bitmap frame,List<TagPrice> tags,Point cursor){
        if(cursor.X>=1006)return;
        foreach(var slot in visibleSlots){
            if(slot.Width!=106 || !slot.Contains(cursor))continue;
            var tag=tags.Find(t=>t.x==slot.X && t.y==slot.Y);
            Entry entry;
            if(tag==null)entry=InspectTitle(frame,slot,slot.X,slot.Y);
            else return;
            if(entry!=null){
                RememberTitleLoot(entry,true);
                hover.Follow(entry,null,false,cursor);
                hoverSample=true;
            }
            return;
        }
    }
}
