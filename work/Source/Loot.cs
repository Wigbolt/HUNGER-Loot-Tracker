// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.0.0-rc.198")]
[assembly: System.Reflection.AssemblyTitle(Loot.Brand)]
[assembly: System.Reflection.AssemblyCompany("Wigbolt")]
// Existing clients verify ProductName before installing an update.
[assembly: System.Reflection.AssemblyProduct("HUNGER Loot Tracker")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (C) 2026 Wigbolt")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.198")]
partial class Loot : Form
{
    internal const string Brand="HUNGER Buddy";
    // Reuse a single pixel buffer on the scan thread. Never keep a GDI lock
    // during recognition, painting, diagnostics or clipboard operations.
    [ThreadStatic] static int[] scanPixels;
    [ThreadStatic] static Bitmap cachedFrame;
    static void CachePixels(Bitmap frame)
    {
        cachedFrame=null;
        if(ReferenceEquals(frame,boundFrame) && boundPixels!=null){scanPixels=boundPixels; cachedFrame=frame; return;}
        if(frame.Width!=2560 || frame.Height!=1440 || frame.PixelFormat!=System.Drawing.Imaging.PixelFormat.Format32bppArgb) return;
        if(scanPixels==null || ReferenceEquals(scanPixels,boundPixels)) scanPixels=new int[2560*1440];
        var bits=frame.LockBits(new Rectangle(0,0,2560,1440),System.Drawing.Imaging.ImageLockMode.ReadOnly,frame.PixelFormat);
        try {
            if(bits.Stride!=2560*4) return;
            Marshal.Copy(bits.Scan0,scanPixels,0,scanPixels.Length);
            cachedFrame=frame;
        } finally { frame.UnlockBits(bits); }
    }
    // Preserve independent export frames without allocating another 14 MiB
    // bitmap every time the displayed count or container labels change.
    static void CopySnapshot(Bitmap frame,ref Bitmap copy)
    {
        if(!ReferenceEquals(frame,cachedFrame)) {
            var next=new Bitmap(frame);
            if(copy!=null) copy.Dispose();
            copy=next;
            return;
        }
        if(copy==null || copy.Size!=frame.Size || copy.PixelFormat!=frame.PixelFormat) {
            if(copy!=null) copy.Dispose();
            copy=new Bitmap(frame.Width,frame.Height,frame.PixelFormat);
        }
        var bits=copy.LockBits(new Rectangle(Point.Empty,copy.Size),System.Drawing.Imaging.ImageLockMode.WriteOnly,copy.PixelFormat);
        try { Marshal.Copy(scanPixels,0,bits.Scan0,scanPixels.Length); }
        finally { copy.UnlockBits(bits); }
    }
    static int Pixel(Bitmap b,int x,int y)
    {
        if(ReferenceEquals(b,boundFrame) && b!=null && (uint)x<2560 && (uint)y<1440)return boundPixels[y*2560+x];
        return ReferenceEquals(b,cachedFrame) && (uint)x<2560 && (uint)y<1440 ?
            scanPixels[y*2560+x] : HoverPixels.Read(b,x,y);
    }
    static int G(Bitmap b, int x, int y)
    {
        int rgb=Pixel(b,x,y);
        return ((rgb & 255)+((rgb>>8)&255)+((rgb>>16)&255))/3;
    }
    static bool Filled(Bitmap b, int x, int y, int w) => Contours(b,x,y,w,80,3);
    static bool Contours(Bitmap b,int x,int y,int w,int bottom,int required)
    {
        // Count local contours across multiple scanlines, ignoring the frame and badges.
        int rows = 0;
        for (int dy = 24; dy <= bottom; dy += 4)
        {
            int edges = 0;
            int last = G(b, x + 21, y + dy);
            for (int dx = 24; dx < w - 20; dx += 3)
            {
                int current = G(b, x + dx, y + dy);
                if (Math.Abs(current - last) >= 13 && ++edges == 2)
                {
                    if (++rows == required)
                        return true;
                    break;
                }
                last = current;
            }
        }
        return false;
    }
    static int Edge(Bitmap b, int x, int y, int w)
    {
        if (x < 0 || y < 0 || (ReferenceEquals(b,boundFrame) ? x+w>=2560 || y+105>=1440 : x+w>=b.Width || y+105>=b.Height))
            return -999;
        int s = 0;
        for (int i = 14; i < 94; i += 8)
        {
            s += G(b, x + i, y) - G(b, x + i, y + 5) + G(b, x, y + i) - G(b, x + 5, y + i);
            s += G(b, x + i, y + 105) - G(b, x + i, y + 100) + G(b, x + w - 1, y + i) - G(b, x + w - 6, y + i);
        }
        return s / 40;
    }
    static void Row(Bitmap b, int x, int y, int cols, int width, out int count, out int total, Span<bool> occupied=default)
    {
        count = total = 0;
        for (int i = 0; i < cols; i++, x += width + 6)
        {
            int e=Edge(b,x,y,width);
            for(int k=-1;k<=1 && e<18;k++)
                for(int l=-1;l<=1 && e<18;l++)
                    if(k!=0 || l!=0)e=Edge(b,x+k,y+l,width);
            if(e<18)
                break;
            bool f = Filled(b, x, y, width);
            if (f)
                count++;
            total++;
            if(!occupied.IsEmpty)occupied[i]=f;
        }
    }
    static string Scan(Bitmap b, int preset = 0) => ReadPanel(b,preset,out data);
    static string ReadPanel(Bitmap b,int preset,out Reading data,UInt128 labels=default)
    {
        data = new Reading();
        int best = 0, x = 0, y = 0, c = 0;
        if (preset != 0)
        {
            c = preset;
            x = c == 12 ? 107 : 1116;
            y = c == 12 ? 224 : 731;
        }
        else
            foreach (int cols in new int[] { 12, 10 })
            {
                int start = cols == 12 ? 0 : 900;
                for (int j = cols == 12 ? 55 : 400; j < Math.Min(b.Height - 165, cols == 12 ? 330 : 900); j++)
                    for (int i = start; i < Math.Min(start + 440, b.Width - cols * 112 - 4); i++)
                    {
                        if (G(b, i, j) < 165 || G(b, i + 12, j) < 165 || G(b, i + 24, j) < 165 || G(b, i, j + 24) < 150)
                            continue;
                        int a = i + 14, d = j + 52;
                        if (Edge(b, a, d, 106) < 15)
                            continue;
                        int score = 0;
                        for (int k = 0; k < cols; k++)
                            score += Math.Min(80, Edge(b, a + 112 * k, d, 106));
                        if (score / cols > best)
                        {
                            best = score / cols;
                            x = a;
                            y = d;
                            c = cols;
                        }
                    }
            }
        if (preset == 0 && best < 22)
            return "Inventory not detected";
        int used = 0, cap = 0, r = 0;
        Span<bool> occupied=stackalloc bool[12*7];
        for (; r < 7; r++)
        {
            int n, t;
            Row(b, x, y + r * 112, c, 106, out n, out t,occupied.Slice(cap,c));
            if (t == 0)
                break;
            used += n;
            cap += t;
            if (t < c)
            {
                r++;
                break;
            }
        }
        if (cap == 0)
            return "Incomplete grid";
        int sy = y + (r - 1) * 112 + 224;
        int sn, st;
        Row(b, x, sy, 5, 218, out sn, out st);
        string sling = st > 0 ? sn + " / " + st + (c == 10 ? "?" : "") : "?";
        string box = "unknown";
        int boxWidth=106;
        if (c == 12)
        {
            int bn, bt;
            if(WideSlot(b,x,sy+224))boxWidth=218;
            Row(b, x, sy + 224, 1, boxWidth, out bn, out bt);
            if (bt == 1)
                box = bn + " / 1";
        }
        data.lockboxVisible = box != "unknown";
        ReadItems(b, x, y, c, cap,data,occupied,labels);
        data.capacity = cap;
        // A tooltip can obscure part of a row while later slots remain visible.
        if (c == 12 && cap % 12 != 0)
        {
            int rowY = y + 112 * (cap / 12);
            for (int col = cap % 12 + 1; col < 12; col++)
            {
                if (Edge(b, x + col * 112, rowY, 106) >= 24)
                {
                    data.valid = false;
                    return "Obscured grid";
                }
            }
        }
        long storageStart=RecognitionClock();
        data.slingVisible = st > 0 && c == 12;
        if (!data.slingVisible)
            st = 0;
        if (box == "1 / 1")
        {
            int by = sy + 224;
            Product item = CachedMatch(b, x, by, boxWidth==218?3200:3000);
            int n = boxWidth==218 || (item != null && item.max == 1)
                        ? 1
                        : CachedAmount(b, x + 74, by + 77, false);
            n=CheckedCount(item,n);
            data.slots.Add(new Entry { slot = 100, bounds = new Rectangle(x, by, boxWidth, 106), item = item, count = n });
        }
        for (int i = 0; i < st; i++)
        {
            int u = x + i * 224;
            if (Filled(b, u, sy, 218))
                data.slots.Add(new Entry { slot = 101 + i, bounds = new Rectangle(u, sy, 218, 106), item = CachedMatch(b, u, sy, 3100 + i,stowed:true), count = 1 });
        }
        if(storageStart!=0)recognition.storage+=System.Diagnostics.Stopwatch.GetTimestamp()-storageStart;
        return (c == 12 ? "Full" : "Container") + "   •   " + used + " / " + cap + " slots\n" + "Sling " + sling +
               "    Lockbox " + box;
    }

    class Product
    {
        public string name;
        public bool skin;
        public int price, max;
        public int UnitPrice=>CoinValue!=0 ? CoinValue : price;
        public int CoinValue=>InventoryValuation.CoinValue(name);
        public List<float[]> variants = new List<float[]>();
        public override string ToString()
        {
            return name;
        }
    }
    static List<Product> products = new List<Product>();
    static Dictionary<int, List<Point>> glyphs = new Dictionary<int, List<Point>>();
    const string KeyLabel = "Epic Key (average)";
    static readonly HashSet<string> EpicKeys =
        new HashSet<string> { "The Pit Key", "Jacques Folly Key", "Undercroft Key" };
    static Product Match(Bitmap b, int x, int y, bool wide = false, bool container = false, bool stowed=false)
    {
        var a = SampleIcon(b,x,y,wide);
        return Identify(b, x, y, a,wide:wide,container:container,stowed:stowed);
    }
    // Only synchronous classification may borrow this array. Callers retaining
    // features (including tooltip candidates) still get an independent array.
    [ThreadStatic] static float[] iconScratch;
    static float[] SampleIcon(Bitmap b,int x,int y,bool wide)=>
        IconFeatures(b,x,y,wide,iconScratch??=new float[400]);
    static float[] IconFeatures(Bitmap b, int x, int y, bool wide,float[] pix=null)
    {
        pix??=new float[400];
        float sum=0;
        // Bound and cached frames have the same normalized 2560-pixel stride.
        // Preserve the two integer divisions and the original accumulation order.
        var pixels=ReferenceEquals(b,boundFrame)?boundPixels:ReferenceEquals(b,cachedFrame)?scanPixels:null;
        if(pixels!=null && (uint)x<=2560-(wide?218:106) && (uint)y<=1440-106){
            static int Gray(int c)=>((c&255)+((c>>8)&255)+((c>>16)&255))/3;
            var offsets=Batch.Offsets(wide);
            int start=y*2560+x,index=0;
            foreach(int i in Batch.Active){
                int p=start+offsets[index++];
                pix[i]=(Gray(pixels[p])+Gray(pixels[p+2])+Gray(pixels[p+5120])+Gray(pixels[p+5122]))/4;
                sum+=pix[i];
            }
        }
        else foreach(int i in Batch.Active)
        {
            int u = x + (i % 20) * (wide ? 218 : 106) / 20 + (wide ? 4 : 2), v = y + (i / 20) * 106 / 20 + 2;
            pix[i] = (byte)((G(b, u, v) + G(b, u + 2, v) + G(b, u, v + 2) + G(b, u + 2, v + 2)) / 4);
            sum+=pix[i];
        }
        float mean=sum/Batch.Active.Length,norm=0;
        foreach(int i in Batch.Active){pix[i]-=mean;norm+=pix[i]*pix[i];}
        norm=(float)Math.Sqrt(norm+1);
        foreach(int i in Batch.Active)pix[i]/=norm;
        return pix;
    }
    static bool EpicKeyMarks(Bitmap b, int x, int y)
    {
        // Three rarity pips and the keyhole badge survive the gold hover rim.
        foreach (var point in new[]{new Point(18,13), new Point(13,22), new Point(23,22)})
        {
            int purple = 0;
            for (int u=-3;u<=3;u++)
            for (int v=-3;v<=3;v++)
            {
                var c = Color.FromArgb(Pixel(b,x+point.X+u,y+point.Y+v));
                if (c.R>130 && c.B>155 && c.B>c.G+8) purple++;
            }
            if (purple < 9) return false;
        }
        int white = 0;
        for (int j=79;j<95;j++)
        for (int i=63;i<81;i++)
            if (Ink(b,x+i,y+j)) white++;
        return white>=85 && G(b,x+72,y+87)<145;
    }
    static bool GreenRim(Bitmap b,int x,int y)
    {
        int hits=0;
        for(int i=14;i<94;i+=10) {
            var c=Color.FromArgb(Pixel(b,x+i,y));
            if(c.G>c.R+22 && c.G>c.B+18) hits++;
        }
        return hits>=5;
    }
    // The hover glow replaces the green frame, but leaves the uncommon pip intact.
    static bool LeatherPip(Bitmap b,int x,int y)
    {
        int green=0;
        for(int j=13;j<=23;j++)
        for(int i=10;i<=21;i++){
            var c=Color.FromArgb(Pixel(b,x+i,y+j));
            if(c.G>110 && c.G>c.R+12 && c.G>c.B+6)green++;
        }
        return green>=10;
    }
    // Wide slots can have similar silhouettes. Require a second, independent
    // ranking by horizontal contrast inside the icon, away from badges and counts.
    static bool ConfirmWideDetail(float[] sample, Product expected)
    {
        float best=0, runner=0;
        Product winner=null;
        foreach(var p in iconProducts) {
            float score=0;
            foreach(var v in p.variants) {
                double dot=0,aa=0,bb=0;
                for(int row=6;row<=13;row++)
                    for(int i=row*20+2;i<row*20+16;i++) {
                        double a=sample[i+2]-sample[i], b=v[i+2]-v[i];
                        dot+=a*b;
                        aa+=a*a;
                        bb+=b*b;
                    }
                if(aa*bb>0) score=Math.Max(score,(float)(dot/Math.Sqrt(aa*bb)));
            }
            if(score>best) { runner=best; best=score; winner=p; }
            else runner=Math.Max(runner,score);
        }
        if(expected.name=="Longboy") return winner==expected && best>=.90f && best-runner>=.06f;
        return winner==expected && best>=.80f && best-runner>=.12f;
    }
    // Re-centre each sample inside the unobstructed strip. The inline price
    // changes the full icon's mean and contrast even when no item has moved.
    static (double shape,double detail) WideStrip(float[] sample,Product product)
    {
        double shape=0,detail=0;
        foreach(var variant in product.variants) {
            double sx=0,sy=0,xx=0,yy=0,xy=0,dx=0,dy=0,dxy=0;
            for(int row=6;row<=13;row++)
                for(int col=2;col<=17;col++) {
                    int i=row*20+col;
                    double x=sample[i],y=variant[i];
                    sx+=x; sy+=y; xx+=x*x; yy+=y*y; xy+=x*y;
                    if(col>15)continue;
                    double a=sample[i+2]-x,b=variant[i+2]-y;
                    dx+=a*a; dy+=b*b; dxy+=a*b;
                }
            const int n=8*16;
            double norm=(xx-sx*sx/n)*(yy-sy*sy/n);
            if(norm>0)shape=Math.Max(shape,(xy-sx*sy/n)/Math.Sqrt(norm));
            if(dx*dy>0)detail=Math.Max(detail,dxy/Math.Sqrt(dx*dy));
        }
        return (shape,detail);
    }

    static Product WidePair(float[] sample,Product first,Product second,bool stowed=false)
    {
        if(first==null || second==null)return null;
        if(first.name=="Volcan" || first.name=="Spear")(first,second)=(second,first);
        bool club=first.name=="Club" && (second.name=="Spear" || stowed && second.name=="Longsword");
        if(!club && !(first.name=="Longboy" && second.name=="Volcan"))return null;
        var a=WideStrip(sample,first);
        var b=WideStrip(sample,second);
        if(a.shape<(club ? .93 : .89) || a.shape-b.shape<(club ? .015 : .003))return null;
        return a.detail>=.79 && a.detail-b.detail>=(club ? .14 : .08)?first:null;
    }

    // The outer frame turns gold under the cursor. The small rarity pips inside
    // the corner retain their colour even on compressed gameplay captures.
    static bool RarityPips(Bitmap b,int x,int y,bool purple){
        bool Pip(int cx,int cy){
            int matches=0;
            for(int j=cy-3;j<=cy+3;j++)
            for(int i=cx-3;i<=cx+3;i++){
                var c=Color.FromArgb(Pixel(b,x+i,y+j));
                if(c.B>135 && c.B>c.G+9 && (purple?c.R>c.G+9:c.G>c.R+12))matches++;
            }
            return matches>=10;
        }
        return purple?Pip(18,13) && Pip(13,22) && Pip(23,22):Pip(14,14) && Pip(22,22);
    }

    static Product Identify(Bitmap b, int x, int y, float[] a, Action<string> report = null, bool highlighted = false, bool wide = false, Product priorIcon = null, bool container = false, bool lockbox=false, bool stowed=false, float[] scores=null,bool equippedBag=false,bool shop=false,bool weakEdge=false,int coreRows=15)
    {
        float best = 0, next = 0;
        Color rim = Color.FromArgb(Pixel(b,x + 32, y + 1));
        Product found = null,runner=null;
        var all=scores??Batch.Evaluate(a);
        int offset=-3;
        foreach (var p in iconProducts)
        {
            offset+=3;
            // Only a strictly higher score can enter the top two. Equal
            // leaders still compete while the runner-up has a lower score.
            if(all[offset]<=next && all[offset+1]<=next && all[offset+2]<=next)continue;
            // The catalog contains two identical Gold Coin entries. Compare
            // against the next distinct item, not the same denomination twice.
            if(container && found!=null && p.name=="Gold Coin" && found.name==p.name) continue;
            if (p.name == "Bottle of Laudanum" && rim.R - rim.B < 30)
                continue;
            float score=Math.Max(0, Math.Max(all[offset], Math.Max(all[offset+1],all[offset+2])));
            if (score > best)
            {
                next = best;
                runner=found;
                best = score;
                found = p;
            }
            else if(score>next) { next=score; runner=p; }
        }

        if (report != null && found != null)
            report(String.Format("candidate={0} similarity={1:F3} margin={2:F3}", found.name, best, best - next));
        if(found?.skin==true)return null; // Only the tooltip can name a cosmetic schema.
        // A faint slot border must be backed by both a distinct winner and
        // independently matching artwork away from the quantity badge.
        if(weakEdge && (found==null || best<.96f || best-next<.05f || !UpperIcon(a,found)))return null;
        if(equippedBag && found!=null && priorIcon==found && best>=.60f && best-next>=.08f)return found;
        // An inline price hides the bottom of round items. Only break a close
        // coin match when the current frame shows the uncommon rim, its pip
        // and a distinct lead inside the exposed artwork, away from the rim.
        if(!wide && coreRows==ExposedRows && found is {CoinValue:0} && runner is {CoinValue:>0} &&
           best>=.97f && best-next is >.02f and <=.035f && GreenRim(b,x,y) && LeatherPip(b,x,y)){
            double core=KeyCore(a,found,coreRows);
            if(core>=.97 && core-KeyCore(a,runner,coreRows)>=.05)return found;
        }
        if(!wide && coreRows==ExposedRows && found is {CoinValue:0} && runner is {CoinValue:0} &&
           best>=.97f && best-next is >.02f and <=.035f && ConfirmPriceDetail(a,found,best,all))return found;
        // A common plate's top border varies around the Laudanum cutoff as
        // the scene moves. Verify the centre and the neutral corner as well.
        if(!wide && found?.name=="Brass Plate" && runner?.name=="Bottle of Laudanum" &&
           best>.95f && best>next && best-next<=.035f && rim.R-rim.B<40 &&
           Color.FromArgb(Pixel(b,x+12,y+1)) is var corner && Math.Abs(corner.R-corner.B)<15 &&
           KeyCore(a,found,coreRows)>.96)return found;
        if(container && found!=null && found.name=="Gold Coin") {
            if(wide || best<.88f || best-next<=.035f) return null;
            // Reject grey loading animation frames and similarly round icons.
            int gold=0;
            for(int j=33;j<=73;j+=10)
                for(int i=33;i<=73;i+=10) {
                    var c=Color.FromArgb(Pixel(b,x+i,y+j));
                    if(c.R>150 && c.G>110 && c.R-c.B>50) gold++;
                }
            return gold>=8 ? found : null;
        }
        // Both a lock and downsampling can obscure the plate material.
        // Outside a lockbox also require a strong whole icon and no rarity pips.
        if(!wide && found?.name=="Cloth Armour Plate" && best-next>.018f &&
           (lockbox || (ScaledInput(b) && !highlighted && best>.96f && !LeatherPip(b,x,y) &&
             !RarityPips(b,x,y,false) && !RarityPips(b,x,y,true)))) {
            if(lockbox && highlighted && priorIcon==found && best>.80f)return found;
            int spread=Math.Max(rim.R,Math.Max(rim.G,rim.B))-Math.Min(rim.R,Math.Min(rim.G,rim.B));
            if(spread<16 && best>.85f && UpperIcon(a,found))return found;
        }
        if(!wide && found!=null && runner!=null && best>next){
            // While the cursor covers the centre, the two close plate templates
            // can swap rank. Require matching pips even when the runner-up wins.
            if(highlighted && next>.86f && best-next<.025f &&
                ((found.name=="Steel Armour Plate" && runner.name=="Ceramic Armour Plate") ||
                 (runner.name=="Steel Armour Plate" && found.name=="Ceramic Armour Plate")) &&
                RarityPips(b,x,y,runner.name=="Steel Armour Plate") &&
                !RarityPips(b,x,y,found.name=="Steel Armour Plate") && KeyCore(a,runner,coreRows)>.81)
                return runner;
            if(best>.87f && (found.name=="Steel Armour Plate" || found.name=="Ceramic Armour Plate") &&
                RarityPips(b,x,y,found.name=="Steel Armour Plate") && KeyCore(a,found,coreRows)>.90)
                return found;
            if(highlighted && best>.51f &&
                ((found.name=="Machinist Tongs" && best-next>.03f && RarityPips(b,x,y,false) && KeyCore(a,found,coreRows)>.71) ||
                 (found.name=="Sharp Screws" && best-next>.08f && KeyCore(a,found,coreRows)>.67)) &&
                KeyCore(a,found,coreRows)-KeyCore(a,runner,coreRows)>.07)
                return found;
        }
        if(highlighted && !wide && found?.name=="Leather Armour Plate" && best>.82f &&
            best>next && LeatherPip(b,x,y) && KeyCore(a,found,coreRows)>.90)return found;
        // Nearly identical silhouettes can be separated by the in-game rarity rim.
        if(found!=null && best>.91f && (found.name=="Leather Armour Plate" || (wide && found.name=="Longsword")) &&
            GreenRim(b,x,y)) return found;
        if(found!=null && found.name=="Cloth Armour Plate" && best>.95f && best-next>.028f &&
            Math.Abs(rim.R-rim.G)<18 && Math.Abs(rim.G-rim.B)<16) return found;
        if (found != null && best > .91 && found.name == "Ceramic Armour Plate")
        {
            Color border = Color.FromArgb(Pixel(b,x + 32, y + 1));
            if (border.B > border.R + 30 && border.G > border.R + 20)
                return found;
        }
        if (!wide && found != null && EpicKeys.Contains(found.name) && best > (highlighted ? .47f : .54f) &&
            best == next && EpicKeyMarks(b,x,y))
            return AverageKey();
        if (found != null && best > .62 && best == next && EpicKeys.Contains(found.name))
        {
            Color border = Color.FromArgb(Pixel(b,x + 32, y + 1));
            if (border.R > border.G + 15 && border.B > border.G + 15)
                return AverageKey();
        }
        // The highlight pulse washes out thin icons. Only reconfirm a clear winner
        // already seen at this position, never a new item or an inventory reading.
        if (highlighted && priorIcon != null && found == priorIcon && best >= .53f && best - next >= .15f)
            return found;
        if (highlighted && best > .63 && best - next > .12) return found;
        if(highlighted && !wide && found?.name=="Bronze Key" && best>=.40f && best>next && runner!=null){
            double core=KeyCore(a,found,coreRows);
            if(core>=.76 && core-KeyCore(a,runner,coreRows)>=.12)return found;
        }
        // The inline coin strip obscures the heel of an Iron File.
        if(container && !wide && found?.name=="Iron File" && runner!=null &&
            best>.55f && best-next>.04f){
            double core=KeyCore(a,found,coreRows);
            if(core>.83 && core-KeyCore(a,runner,coreRows)>.08)return found;
        }
        // Shop decorations obscure the corners. Verify the centre and rarity
        // independently before accepting either of these close matches.
        if(shop && best>=.75f && best-next is >.015f and <=.035f){
            if(wide && found?.name=="Club" && runner?.name=="Spear" && best>.91f &&
                Math.Abs(rim.R-rim.B)<16 && WidePair(a,found,runner)==found)return found;
            if(!wide && found?.name=="Attachés Fold" && runner?.name=="Sealed Gold Reliquary" &&
                RarityPips(b,x,y,false) && TraderQuantity(b,x,y,false)==8){
                var match=WideStrip(a,found);
                var alternative=WideStrip(a,runner);
                if(match.shape>.93 && match.detail>.85 && match.shape-alternative.shape>.04 &&
                    match.detail-alternative.detail>.08)return found;
            }
        }
        // The Sabre and Short Sword silhouettes nearly coincide. Require the
        // epic pips and an independent lead on both blade shape and contrast.
        if(wide && container && found?.name=="Sabre" && runner?.name=="Short Sword" &&
           best>=.85f && best-next is >.01f and <=.035f && RarityPips(b,x,y,true)){
            var blade=WideStrip(a,found);
            var sword=WideStrip(a,runner);
            if(blade.shape>=.90 && blade.detail>=.80 && blade.shape-sword.shape>=.01 &&
               blade.detail-sword.detail>=.05)return found;
        }
        // Stowed slots share the Club artwork with containers, but not their
        // other recognition rules. Require fresh evidence on every changed icon.
        if(wide && best>=.75f && best-next<=.035f &&
           (container || stowed && (found?.name=="Club" || runner?.name=="Club"))){
            var verified=WidePair(a,found,runner,stowed);
            if(verified!=null)return verified;
        }
        if (wide && found!=null && best>.91f && best>next && best-next<=.035 &&
            ((container || stowed) && found.name=="Club" ||
             container && found.name=="Longboy" && best-next>=.015f) && ConfirmWideDetail(a,found))return found;
        // Only WideRetry supplies a wide prior, after verifying the original
        // contours at this exact slot. Never resolve a tie or override a winner.
        if(wide && container && priorIcon!=null && found==priorIcon &&
           best>.60f && best>next)return found;
        // At native 720p, a near tie may be caused by subpixel placement.
        // Require two fresh alignments to win across the entire catalogue.
        if(container && b.Tag is Size { Height:720 } && best>=.75f && best-next<=.035f &&
           x>=2 && y>=3 && x+(wide?221:106)<=b.Width && y+106<=b.Height){
            if(wide && found?.name=="Kompas" && runner?.name=="Brown Betty" &&
               AlignedLoot(b,x+3,y-3,true,runner) && AlignedLoot(b,x+2,y-2,true,runner))
                return runner;
            if(!wide && found?.name=="Robust Ampoule" && runner?.name=="Empusa's Tonic" &&
               AlignedLoot(b,x-1,y-1,false,found) && AlignedLoot(b,x-2,y,false,found))
                return found;
        }
        if(best<=.67 || best-next<=.035) return null;
        // A dark overlay can make a plate resemble a box. Only inspect close
        // calls on square container icons and leave an uncertain price blank.
        if(container && !wide && best<.85f && best-next<.075f && DarkIconBand(b,x,y)) return null;
        return found;
    }
    static bool AlignedLoot(Bitmap b,int x,int y,bool wide,Product expected){
        var features=IconFeatures(b,x,y,wide);
        var scores=Batch.Evaluate(features);
        float win=0,other=0;
        int i=0;
        foreach(var p in iconProducts){
            float score=Math.Max(scores[i],Math.Max(scores[i+1],scores[i+2]));
            if(p==expected)win=score;
            else other=Math.Max(other,score);
            i+=3;
        }
        if(win<(wide?.85f:.80f) || win-other<.08f)return false;
        var strip=WideStrip(features,expected);
        return strip.shape>=(wide?.89:.86) && strip.detail>=(wide?.79:.86);
    }
    static bool UpperIcon(float[] a,Product item)
    {
        foreach(var v in item.variants){
            double aa=0,bb=0,ab=0,sa=0,sb=0;
            int n=0;
            foreach(int k in Batch.Active){
                if(k>=280)break;
                double x=a[k],y=v[k];
                aa+=x*x;bb+=y*y;ab+=x*y;sa+=x;sb+=y;n++;
            }
            double norm=(aa-sa*sa/n)*(bb-sb*sb/n);
            if(norm>0 && ab-sa*sb/n>.94*Math.Sqrt(norm))return true;
        }
        return false;
    }
    static bool DarkIconBand(Bitmap b,int x,int y)
    {
        for(int u=x+12;u<=x+88;u+=4) {
            // Count dark samples bracketed by lighter pixels in an eight-row window.
            int window=0,hits=0;
            for(int v=y+16;v<=y+92;v+=4) {
                int c=G(b,u,v);
                int hit=c<100 && G(b,u-8,v)>c+16 && G(b,u+10,v)>c+16 ? 1 : 0;
                hits+=hit-(window>>7);
                window=((window<<1)|hit)&255;
                if(hits>=6) return true;
            }
        }
        return false;
    }
    static bool Ink(Bitmap b, int x, int y)
    {
        int rgb=Pixel(b,x,y);
        return (rgb&255)>158 && ((rgb>>8)&255)>158 && ((rgb>>16)&255)>158;
    }
    static int SlowDigits(ReadOnlySpan<Point> pts,GlyphRows[] templates)
    {
        if (pts.Length == 0)
            return -1;
        int x = 9999, y = 9999;
        foreach (var p in pts)
        {
            x = Math.Min(x, p.X);
            y = Math.Min(y, p.Y);
        }
        var seen = new HashSet<Point>();
        foreach (var p in pts)
            seen.Add(new Point(p.X - x, p.Y - y));
        double best = .74;
        int answer = -1;
        foreach (var entry in templates)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int hits = 0;
                    foreach (var p in entry.Source)
                        if (seen.Contains(new Point(p.X + dx, p.Y + dy)))
                            hits++;
                    double score = 2.0 * hits / (pts.Length + entry.Source.Count);
                    if (score > best)
                    {
                        best = score;
                        answer = entry.Value;
                    }
                }
        }
        return answer;
    }
    static int Amount(Bitmap b, int x, int y, bool coin)
    {
        int[] src=null;
        if(!coin && Avx2.IsSupported && (uint)x<=2560-26 && (uint)y<=1440-23)
            src=ReferenceEquals(b,boundFrame)?boundPixels:ReferenceEquals(b,cachedFrame)?scanPixels:null;
        if(coin || !ScaledInput(b))return src!=null?PackedRead(b,x,y,src,158):ReadAmount(b,x,y,coin,158,default);
        return ScaledStack(b,x,y,src,true);
    }
    static int ScaledStack(Bitmap b,int x,int y,int[] src,bool retry){
        Span<byte> pixels=stackalloc byte[26*23];
        if(src==null){
            for(int u=0;u<26;u++)
                for(int v=0;v<23;v++) {
                    int rgb=Pixel(b,x+u,y+v);
                    pixels[u*23+v]=(byte)Math.Min((rgb>>16)&255,Math.Min((rgb>>8)&255,rgb&255));
                }
        }
        int a=Threshold(b,x,y,src,136,pixels);
        int c=Threshold(b,x,y,src,151,pixels);
        if(a==c && a>0) return a;
        int d=Threshold(b,x,y,src,121,pixels);
        if((a>0 && a==d) || (c>0 && c==d)) return d;
        int original=Threshold(b,x,y,src,158,pixels);
        if(original>0 && (original==a || original==c || original==d)) return original;
        // On small displays a bright background can merge into one digit before
        // the other has enough contrast. Require agreement on both sides of 151.
        if(c>=10 && a<0 && d<0 && original<0 && DisplayScale((Size)b.Tag)<.75f &&
            Threshold(b,x,y,src,144,pixels)==c && Threshold(b,x,y,src,155,pixels)==c)
            return c;
        // At half scale the cartridge cap can enter the tens column. Only retry
        // unresolved counts. Require two adjacent cartridge shapes and a second
        // full-width read after the cap. Never infer a single unit from artwork.
        if(retry && DisplayScale((Size)b.Tag)==.5f &&
           x>=12 && x+29<=Math.Min(2560,b.Width)){
            int digit=CartridgeCount(b,x,y);
            if(digit>1 && (a<0 || a==digit) && (c<0 || c==digit) &&
               (d<0 || d==digit) && (original<0 || original==digit)){
                int previous=-1;
                for(int dx=-1;dx<=2;dx++){
                    int next=dx==0?digit:CartridgeCount(b,x+dx,y);
                    if(previous==digit && next==digit && ScaledStack(b,x+dx+1,y,src,false)==digit)
                        return digit;
                    previous=next;
                }
            }
        }
        return -1;
    }
    static int Threshold(Bitmap b,int x,int y,int[] src,int level,ReadOnlySpan<byte> pixels)=>
        src!=null?PackedRead(b,x,y,src,level):ReadAmount(b,x,y,false,level,pixels);
    // Eight RGB triples per comparison, ignoring alpha. Overlap the last
    // load to remain inside the 26-pixel crop even at the right edge.
    [ThreadStatic] static DigitSets maskTemplates;
    [ThreadStatic] static (uint[] mask,bool scaled,int value)[] recentDigits;
    static int PackedRead(Bitmap b,int x,int y,int[] src,int threshold){
        static uint Bits(ref int p,Vector256<byte> limit){
            var v=Vector256.LoadUnsafe(ref p).AsByte();
            var pass=Avx2.CompareEqual(Avx2.Max(v,limit),limit).AsUInt32();
            return Vector256.ExtractMostSignificantBits(Avx2.CompareEqual(pass & Vector256.Create(0xffffffu),Vector256<uint>.Zero));
        }
        Span<uint> rows=stackalloc uint[23];
        var limit=Vector256.Create((byte)threshold);
        uint hash=0;
        for(int j=0,p=y*2560+x;j<23;j++,p+=2560){
            uint row=Bits(ref src[p],limit) | Bits(ref src[p+8],limit)<<8 |
                Bits(ref src[p+16],limit)<<16 | Bits(ref src[p+18],limit)<<18;
            rows[j]=row;
            hash=(hash^row)*16777619u;
        }
        // Only the binary glyph and scaling policy affect StackPoints.
        // Confirm every bit before reusing a result, regardless of location.
        var templates=digitSets;
        if(!ReferenceEquals(templates,maskTemplates)){
            recentDigits=new (uint[],bool,int)[256];
            maskTemplates=templates;
        }
        ref var slot=ref recentDigits[hash>>24];
        bool scaled=ScaledInput(b);
        if(slot.scaled==scaled && rows.SequenceEqual(slot.mask))return slot.value;
        Span<uint> columns=stackalloc uint[26];
        columns.Clear();
        for(int j=0;j<23;j++)
            for(uint r=rows[j];r!=0;r&=r-1)
                columns[System.Numerics.BitOperations.TrailingZeroCount(r)]|=1u<<j;
        Span<Point> points=stackalloc Point[26*23];
        int n=0;
        for(int i=0;i<26;i++)
            for(uint c=columns[i];c!=0;c&=c-1)
                points[n++]=new Point(x+i,y+System.Numerics.BitOperations.TrailingZeroCount(c));
        int value=StackPoints(b,x,y,points[..n]);
        slot.mask??=new uint[23];
        rows.CopyTo(slot.mask);
        slot.scaled=scaled;
        return slot.value=value;
    }
    static bool ScaledInput(Bitmap b) { return b.Tag is Size; }
    static int ReadAmount(Bitmap b,int x,int y,bool coin,int threshold,ReadOnlySpan<byte> pixels)
    {
        int total = -1;
        // At most one point per sampled pixel. No pixel or slice escapes this call.
        Span<Point> buffer=stackalloc Point[coin ? 47*29 : 26*23];
        int count=0;
        for (int i = x; i < x + (coin ? 47 : 26); i++)
        {
            bool lit = false;
            for (int j = y; j < y + (coin ? 29 : 23); j++)
                if (pixels.IsEmpty ? Ink(b,i,j) : pixels[(i-x)*23+j-y]>threshold)
                {
                    buffer[count++]=new Point(i,j);
                    lit = true;
                }
            if (coin && !lit && count > 0)
            {
                int d = Recognize(buffer[..count], true);
                if (d < 0)
                    return -1;
                total = Math.Max(0, total) * 10 + d;
                count=0;
            }
        }
        if (coin)
            return count == 0 ? total : -1;
        return StackPoints(b,x,y,buffer[..count]);
    }
    static int StackPoints(Bitmap b,int x,int y,Span<Point> pts){
        int count=pts.Length;
        if (pts.Length < 4)
            return 1;
        int first=0;
        while(first<count && pts[first].X<x+11)first++;
        if (first==count)
            return -1;
        for (int i = first; i > 0; i--)
            if (pts[i].X - pts[i - 1].X > 3 && (!ScaledInput(b) || pts[i-1].X < x+5))
            {
                // The two narrow strokes in 11 can have the same gap as stray
                // icon pixels. Keep both only if the pair and whole template agree.
                int pair=ReadPair(pts,i);
                if (pair==11 && Recognize(pts,false)==11)
                    return 11;
                // A narrow leading 1 can be separated by three empty columns.
                // Keep a weaker pair only when the whole-number template agrees.
                if (pair is >=12 and <=19 && pts[i].X-pts[i-1].X==4 &&
                    !ScaledInput(b) && (ReadPair(pts,i,.92)==pair ||
                    (ReadPair(pts,i,.87)==pair && Recognize(pts,false,false,.88)==pair) ||
                    // Compression can thin the 1. Require a strong unit and every
                    // lit pixel to fit the winning whole-number template together.
                    (Recognize(pts[i..],false,true,.87)==pair%10 &&
                     Recognize(pts,false,false,.87,requireAllInk:true)==pair)))
                    return pair;
                pts=pts[i..];
                break;
            }
        int value=StackDigits(pts);
        // Bright artwork (e.g. Saltpetre) can enter the three rows above the digits.
        // Never replace a successful read or infer a single digit from a partial stack.
        if(value<0){
            int kept=0;
            foreach(var point in pts)if(point.Y>=y+3)pts[kept++]=point;
            if(kept==pts.Length)return value;
            pts=pts[..kept];
            if(pts.Length>=40 && pts[^1].X-pts[0].X>=13){
                int pair=StackDigits(pts);
                if(pair>=10)return pair;
            }
        }
        return value;
    }
    static int StackDigits(ReadOnlySpan<Point> pts)
    {
        // Read individual glyphs before attempting the older whole-stack templates.
        int width = pts[pts.Length - 1].X - pts[0].X + 1;
        if (width >= 14)
        {
            int result = -1;
            for (int i = 1; i < pts.Length; i++)
            {
                if (pts[i].X - pts[i - 1].X < 2)
                    continue;
                int value = ReadPair(pts, i);
                if (value > 0)
                    return value;
            }
            int known = Recognize(pts, false);
            if (known >= 10)
                return known;
            // Italic digits sometimes touch. Accept only an unambiguous vertical split.
            for (int i = 1; i < pts.Length; i++)
            {
                if (pts[i].X == pts[i - 1].X || pts[i].X - pts[0].X < 5 || pts[pts.Length - 1].X - pts[i].X < 4)
                    continue;
                int value = ReadPair(pts, i);
                if (value < 0)
                    continue;
                if (result > 0 && result != value)
                    return StrongSplit(pts);
                result = value;
            }
            return result;
        }
        int digit = Recognize(pts, false, true);
        return digit > 0 ? digit : -1;
    }
    // Adjacent italic glyphs (especially a trailing 6) can admit several weak
    // splits. Only resolve a conflict when both digits agree at high confidence.
    static int StrongSplit(ReadOnlySpan<Point> pts)
    {
        int answer=-1;
        for(int i=20;i<=pts.Length-20;i++){
            if(pts[i].X==pts[i-1].X)continue;
            int tens=Recognize(pts[..i],false,true,.92);
            if(tens<1)continue;
            int units=Recognize(pts[i..],false,true,.92);
            if(units<0)continue;
            int value=tens*10+units;
            if(answer>0 && answer!=value)return -1;
            answer=value;
        }
        return answer;
    }
    static int ReadPair(ReadOnlySpan<Point> pts, int split, double minimum=.74)
    {
        if (split < 20 || pts.Length - split < 20)
            return -1;
        int tens = Recognize(pts[..split], false, true, minimum);
        if (tens <= 0)
            return -1;
        int units = Recognize(pts[split..], false, true, minimum);
        return units < 0 ? -1 : tens * 10 + units;
    }
    class Entry
    {
        public Product item;
        public Product[] sharedIcon;
        public int count, slot;
        public ulong counter;
        public Rectangle bounds;
    }
    class Reading
    {
        public bool full, valid, lockboxVisible;
        public int cx, cy;
        public int capacity;
        public bool provisional, cachedBox, ambiguous, slingVisible, cachedSling;
        public int[] coins = { -1, -1, -1 };
        public List<Entry> slots = new List<Entry>();
        public List<Entry> equipped = new List<Entry>();
        public int unreadGear;
        public bool gearPartial { get { return unreadGear!=0; } }
        public IEnumerable<Entry> AllItems()
        {
            foreach(var e in slots) yield return e;
            foreach(var e in equipped) yield return e;
        }
    }
    static Reading data;
    // A scaled round shot can overlap the tens cell by one pixel. Require its
    // bright rim, dark centre and a clear gap before retrying the units digit.
    static int RoundAmmoCount(Bitmap b,int x,int y){
        if(x<7 || y<0 || x+28>b.Width || y+23>b.Height)return -1;
        if(!Ink(b,x-4,y+9) || !Ink(b,x+5,y+9) || !Ink(b,x,y+5) || !Ink(b,x,y+12) ||
           G(b,x,y+8)>90 || G(b,x+1,y+9)>90)return -1;
        for(int i=7;i<=11;i++)
            for(int j=0;j<23;j++)
                if(G(b,x+i,y+j)>95)return -1;
        int n=Amount(b,x+1,y,false);
        return n is >=2 and <=9 && Amount(b,x+2,y,false)==n?n:-1;
    }
    static int RaidAmount(Bitmap b,Product item,int x,int y)
    {
        if(item?.max==1)return 1;
        int n=CachedAmount(b,x,y,false);
        if(n<0 && item?.name=="Crude Ammunition" && ScaledInput(b))return RoundAmmoCount(b,x,y);
        if(n==1 && item?.name=="Heavy Ammunition")return CheckSingleCartridge(b,x,y);
        if(n>=0 || item?.name!="Heavy Ammunition")return n;
        // A shifted cartridge can put its bright cap inside the tens column.
        // Require two adjacent cartridge reads and a matching full count at the corrected origin.
        int previous=-1;
        for(int dx=-1;dx<=2;dx++){
            int digit=CartridgeCount(b,x+dx,y-2);
            if(digit>0 && digit==previous && Amount(b,x+dx+1,y,false)==digit)
                return digit;
            previous=digit;
        }
        return -1;
    }
    static void ReadItems(Bitmap b, int x, int y, int c, int cap,Reading data,ReadOnlySpan<bool> occupied,UInt128 labels)
    {
        data.full = c == 12;
        data.valid = true;

        for (int i = 0; i < cap; i++)
        {
            int u = x + i % c * 112, v = y + i / c * 112;
            if (!occupied[i])
                continue;
            long iconStart=RecognitionClock();
            Product p = CachedMatch(b,u,v,c*100+i,priceStrip:(labels & ((UInt128)1<<i))!=0);
            long countStart=RecognitionClock();
            if(iconStart!=0)recognition.items+=countStart-iconStart;
            int n=RaidAmount(b,p,u+74,v+77);
            if(countStart!=0)recognition.quantity+=System.Diagnostics.Stopwatch.GetTimestamp()-countStart;
            n=CheckedCount(p,n);
            var bounds=new Rectangle(u,v,106,106);
            data.slots.Add(new Entry { item=p,count=n,slot=i+1,bounds=bounds,
                counter=p!=null && n>1 ? StackFoot(b,bounds):0 });
        }
        int cx = x + (c == 12 ? 1863 : 229), cy = y + (c == 12 ? 1015 : -607);
        data.cx = cx;
        data.cy = cy;
        long pouchStart=RecognitionClock();
        if (cx > 0 && cy > 0 && cx + 261 < b.Width && cy + 29 < b.Height)
            for (int i = 0; i < 3; i++)
                data.coins[i] = CachedAmount(b, cx + 107 * i, cy, true);
        if(pouchStart!=0)recognition.coins+=System.Diagnostics.Stopwatch.GetTimestamp()-pouchStart;
    }

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr handle, out uint pid);
    static int matchCalls;
    static Dictionary<int, Tuple<ulong, Product>> matches = new Dictionary<int, Tuple<ulong, Product>>();
    static Product CachedMatch(Bitmap b, int x, int y, int key, bool container = false, bool stowed=false,bool priceStrip=false)
    {
        // Include the complete rim, rarity pips and classifier context. Pair adjacent
        // pixels on the normalized buffer to avoid per-pixel GDI calls.
        int width=key>=3100?218:106;
        int flags=(container?1:0)|(stowed?2:0)|(priceStrip?4:0)|(ScaledInput(b)?8:0);
        ulong hash=1469598103934665603UL^(uint)flags;
        var pixels=ReferenceEquals(b,boundFrame)?boundPixels:ReferenceEquals(b,cachedFrame)?scanPixels:null;
        using var tile=pixels==null?new HoverPixels(b):default;
        if(pixels!=null && (uint)x<=2560-width && (uint)y<=1440-106){
            for(int j=0;j<106;j++){
                var row=MemoryMarshal.Cast<int,ulong>(pixels.AsSpan((y+j)*2560+x,width));
                foreach(ulong pairPixels in row)hash=unchecked((hash^pairPixels)*1099511628211UL);
            }
        }else for(int j=0;j<106;j++)
            for(int i=0;i<width;i+=2){
                ulong pairPixels=(uint)Pixel(b,x+i,y+j)|((ulong)(uint)Pixel(b,x+i+1,y+j)<<32);
                hash=unchecked((hash^pairPixels)*1099511628211UL);
            }
        Tuple<ulong, Product> pair;
        var memo=localMatches??matches;
        if (memo.TryGetValue(key, out pair) && hash == pair.Item1){
            if(recognition.active)recognition.hits++;
            return pair.Item2;
        }
        if(recognition.active)recognition.misses++;
        matchCalls++;
        var result = priceStrip ? MatchAbovePrice(b,x,y) :
            key==3000 ? Identify(b,x,y,IconFeatures(b,x,y,false),lockbox:true) : Match(b,x,y,key>=3100,container,stowed);
        memo[key] = Tuple.Create(hash, result);
        return result;
    }
    Timer pulse = new Timer { Interval = 145 };
    int resumeInterval;
    // Move just the confirmation tick forward. Never commit a single observation.
    int ConfirmationDelay(int normal,bool full,bool firstBaseline){
        if(full)return firstBaseline && start==null && candidate.Length>0 &&
            Control.MouseButtons==MouseButtons.None ? 45 : normal;
        return Control.MouseButtons==MouseButtons.None && prices.TakePriceCheck() ? 25 : normal;
    }
    CheckBox automatic = new PanelCheck { Checked = true, Text = "Auto scan", FlatStyle = FlatStyle.Flat };
    string candidate = "", previous = "";
    DateTime confirmed;
    static bool Header(Bitmap b, int x, int y)
    {
        if (x < 0 || y < 0 || x + 35 >= b.Width || y + 35 >= b.Height)
            return false;
        // Bright scenery can match the lit tiles. Require the dark tiles in the same icon.
        int center = G(b, x + 17, y + 17);
        if (center - G(b, x + 29, y + 17) < 50 || center - G(b, x + 17, y + 29) < 50 ||
            center - G(b, x + 29, y + 29) < 50)
            return false;
        return G(b, x + 5, y + 5) > 165 && G(b, x + 17, y + 5) > 165 && G(b, x + 29, y + 5) > 165 &&
               G(b, x + 5, y + 29) > 150 && center > 150;
    }
    static float scale=1;
    static int viewLeft;
    static Point gridOffset;
    // Full inventory can pin the bag and equipment to opposite screen edges.
    // Loot, stash and raid probes retain their existing origins.
    const int InventorySplit=1600;
    static int inventorySpan;
    static int PanelOrigin(int x) => inventorySpan==0 ? viewLeft : x<InventorySplit ? 0 : inventorySpan;
    static int InventoryEdge => (int)Math.Round(InventorySplit*scale)+gridOffset.X;
    static int PointerOrigin(int x) => inventorySpan==0 ? viewLeft : x<InventoryEdge ? 0 : inventorySpan;
    static Size ScreenOffset => new(PointerOrigin(Cursor.Position.X)+gridOffset.X,gridOffset.Y);
    static Point PanelCursor(Point p)
    {
        if(inventorySpan>0 && p.X>=InventoryEdge && p.X<InventoryEdge+inventorySpan)return new Point(-1,-1);
        return GridPoint(p-new Size(PointerOrigin(p.X)+gridOffset.X,gridOffset.Y),scale);
    }
    static Point GridCursor => PanelCursor(Cursor.Position);

    // The small inventory header contains two dark seams on each axis.
    // Only compensate when both valleys beat the unshifted sample together.
    static int SeamOffset(Bitmap tile,int x,int y,bool horizontal,bool full,float ratio)
    {
        bool uhd=ratio>1;
        int first=uhd ? (horizontal==full?18:17) : (horizontal || !full?9:8);
        int second=uhd ? (horizontal?36:35) : (horizontal || !full?18:17);
        int best=int.MaxValue,runner=int.MaxValue,worst=0,shift=0;
        int start=uhd?5:3,end=uhd?12:6;
        for(int d=-2;d<=2;d++) {
            int score=0;
            for(int k=start;k<=end;k++)
                score+=horizontal ? G(tile,x+first+d,y+k)+G(tile,x+second+d,y+k)
                    : G(tile,x+k,y+first+d)+G(tile,x+k,y+second+d);
            worst=Math.Max(worst,score);
            if(score<best) { runner=best; best=score; shift=d; }
            else runner=Math.Min(runner,score);
        }
        return worst-best>=40*(end-start+1) && runner>best ? shift : 0;
    }
    static Point Alignment(Bitmap tile,int x,int y,bool full,float ratio)
    {
        return new Point(SeamOffset(tile,x,y,true,full,ratio),SeamOffset(tile,x,y,false,full,ratio));
    }
    void Calibrate(bool full)
    {
        // The seam templates below are specific to 1080p and UHD.
        if(scale!=.75f && scale!=1.5f) return;
        int x=full?88:1098, y=full?168:674;
        var rect=CaptureBounds(x,y,36,36,scale);
        var size=new Size((int)(rect.Width*scale),(int)(rect.Height*scale));
        Bitmap tile;
        if(!captureTiles.TryGetValue(size,out tile)) return;
        Point next=Alignment(tile,(int)((x-rect.Left)*scale),(int)((y-rect.Top)*scale),full,scale);
        if(next==gridOffset) return;
        gridOffset=next;
        prices.Invalidate();
        WriteLog("GRID offset="+next+" scale="+scale);
    }
    static void Resample(Graphics g,Bitmap source,RectangleF dest)
    {
        var state=g.Save();
        g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.Bilinear;
        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        g.DrawImage(source,dest,new RectangleF(0,0,source.Width,source.Height),GraphicsUnit.Pixel);
        g.Restore(state);
    }
    static Bitmap NormalizeShot(Bitmap shot)
    {
        var result=new Bitmap(2560,1440);
        float ratio=DisplayScale(shot.Size);
        result.Tag=shot.Size;
        int height=ratio>0 ? (int)Math.Round(1440*ratio) : shot.Height;
        int width=ratio>0 ? ViewWidth(ratio) : shot.Width;
        using(var crop=height==shot.Height && width==shot.Width ? null : shot.Clone(new Rectangle(ViewLeft(shot.Size,ratio),0,width,height),shot.PixelFormat))
        using(var g=Graphics.FromImage(result)) {
            Resample(g,crop ?? shot,new Rectangle(0,0,2560,1440));
            if(width<shot.Width && !Header(result,1098,674) && !Header(result,88,168)){
                using var edge=shot.Clone(new Rectangle(0,0,width,height),shot.PixelFormat);
                using var bag=new Bitmap(2560,1440);
                using(var bg=Graphics.FromImage(bag))Resample(bg,edge,new Rectangle(0,0,2560,1440));
                if(Header(bag,88,168)){
                    using var gear=shot.Clone(new Rectangle(shot.Width-width,0,width,height),shot.PixelFormat);
                    Resample(g,gear,new Rectangle(0,0,2560,1440));
                    g.DrawImageUnscaledAndClipped(bag,new Rectangle(0,0,InventorySplit,1440));
                }
            }
        }
        return result;
    }
    readonly Dictionary<Size,Bitmap> captureTiles=new Dictionary<Size,Bitmap>();
    void FreeTiles()
    {
        foreach(var tile in captureTiles.Values) tile.Dispose();
        captureTiles.Clear();
    }
    // The returned view borrows the capture buffer until the next capture.
    readonly record struct RawRegion(Bitmap Tile,RectangleF Destination);
    bool PlanHover(Rectangle area){
        if(wideFrame==null)return true;
        var origin=new Point(PointerOrigin(Cursor.Position.X),0);
        origin.Offset(gridOffset);
        return wideFrame.Request(area,origin);
    }
    RawRegion CaptureRegion(Graphics target,int x,int y,int width,int height,bool local=false,bool alignGrid=false,Point? origin=null,bool skipGrid=false,bool extended=false)
    {
        // Tooltip crops may cross the split, so use the hovered panel's origin.
        int leftOrigin=alignGrid ? PointerOrigin(Cursor.Position.X) : local ? viewLeft : PanelOrigin(x);
        var offset=origin??new Point(leftOrigin,0);
        if(scale==1) {
            if(!skipGrid && (!local || alignGrid) && !gridOffset.IsEmpty){
                offset.Offset(gridOffset);
                int clipped=System.Math.Min(height,(extended?preparedDisplay.Height:1440)-y-gridOffset.Y);
                if(clipped<height){
                    target.FillRectangle(Brushes.Black,local?0:x,(local?0:y)+clipped,width,height-clipped);
                    height=clipped;
                }
            }
            if(wideFrame!=null && wideFrame.Copy(target,new Rectangle(x+offset.X,y+offset.Y,width,height),
                local?0:x,local?0:y))return default;
            if(scanning)RecordFallback(new Rectangle(x+offset.X,y+offset.Y,width,height));
            long stamp=System.Diagnostics.Stopwatch.GetTimestamp();
            target.CopyFromScreen(x+offset.X,y+offset.Y,local?0:x,local?0:y,new Size(width,height));
            hubPerf.Calls++;
            hubPerf.Milliseconds+=System.Diagnostics.Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
            return default;
        }
        var rect=PhysicalBounds(new Rectangle(x,y,width,height),scale,Point.Empty);
        int sx=rect.Left,sy=rect.Top;
        var size=rect.Size;
        Point delta=skipGrid || (local && !alignGrid) ? Point.Empty : gridOffset;
        Size visible=new Size(Math.Min(size.Width,ViewWidth(scale)-sx-delta.X),
                              Math.Min(size.Height,(extended?preparedDisplay.Height:ViewHeight(scale))-sy-delta.Y));
        var source=new Rectangle(new Point(offset.X+sx+delta.X,offset.Y+sy+delta.Y),visible);
        var dest=new RectangleF(sx/scale-(local?x:0),sy/scale-(local?y:0),size.Width/scale,size.Height/scale);
        if(!local && visible==size && wideFrame!=null && wideFrame.TryScalePanel(target,source,dest))
            return default;
        Bitmap tile;
        if(!captureTiles.TryGetValue(size,out tile))
            captureTiles[size]=tile=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        using(var g=Graphics.FromImage(tile)) {
            if(visible!=size) g.Clear(Color.Black);
            if(wideFrame==null || !wideFrame.Copy(g,source,0,0)){
                if(scanning)RecordFallback(source);
                long stamp=System.Diagnostics.Stopwatch.GetTimestamp();
                g.CopyFromScreen(offset.X+sx+delta.X,offset.Y+sy+delta.Y,0,0,visible);
                hubPerf.Calls++;
                hubPerf.Milliseconds+=System.Diagnostics.Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
            }
        }
        Resample(target,tile,dest);
        return new RawRegion(tile,dest);
    }
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr window,out NativeRect bounds);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr window,ref Point point);
    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect { public int left,top,right,bottom; }
    static bool GameFits(IntPtr window,Size size)
    {
        NativeRect rect;
        var origin=Point.Empty;
        return GetClientRect(window,out rect) && ClientToScreen(window,ref origin) &&
            origin==Point.Empty && rect.right==size.Width && rect.bottom==size.Height;
    }
    string displayWarning="", shortcutWarning="";
    void DisplayWarning(string warning)
    {
        if(warning==displayWarning) return;
        displayWarning=warning;
        WriteLog("DISPLAY "+(warning==""?"ready":warning));
        Invalidate();
    }
    Size preparedDisplay;
    // A launcher-sized client invalidates our reads, not the graphics device.
    // The launcher can alternate between fullscreen and a small client several
    // times. Only retain an unused, hidden slide on the same verified display.
    Size initialWaitDisplay;
    uint initialWaitDpi;
    bool SameInitialDisplay(Size size)=>initialWaitDisplay==size && initialWaitDpi==monitorDpi &&
        physicalPixels==size && monitorDpi!=0;
    const string SupportedDisplays="Use a landscape display at least 640 × 480 and 5:4 or wider.";
    bool PrepareDisplay()
    {
        var area=Screen.PrimaryScreen.Bounds;
        float next=DisplayScale(area.Size);
        bool physical=PhysicalDisplayMatches(area.Size);
        if(next==0 || !GameFits(gameWindow,area.Size) || !physical) {
            if(!displayDirty && next!=0 && physicalPixels==area.Size && monitorDpi!=0 &&
               (preparedDisplay.IsEmpty || (preparedDisplay==area.Size && preparedDpi==monitorDpi))){
                initialWaitDisplay=area.Size;
                initialWaitDpi=monitorDpi;
            }else if(!SameInitialDisplay(area.Size))initialWaitDisplay=Size.Empty;
            displayDirty=true;
            DismissPrices();
            candidate="";
            pulse.Interval=400;
            DisplayWarning(next==0?SupportedDisplays:!physical?"Waiting for Windows display scaling to settle.":
                "Use borderless fullscreen on the primary screen.");
            return false;
        }
        DisplayWarning("");
        if(next!=scale || LayoutChanged(area.Size,gameWindow,monitorDpi)) {
            ResetDisplayReads();
            if(displayDirty || preparedDisplay!=area.Size){
                if(recoveredHeader)RecoverOffset(Point.Empty);
                bool sameScreen=preparedDisplay.IsEmpty || preparedDisplay==area.Size;
                bool verifiedWait=!displayDirty || SameInitialDisplay(area.Size);
                if(!sameScreen || !verifiedWait || !prices.PreparedForFirstDisplay(next))prices.ResetSlide();
            }
            initialWaitDisplay=Size.Empty;
            preparedDisplay=area.Size;
            preparedWindow=gameWindow;
            preparedDpi=monitorDpi;
            displayDirty=false;
            cycle.Interrupt();
            UpdateOverview();
            scale=next;
            viewLeft=ViewLeft(area.Size,scale);
            inventorySpan=0;
            prices.SetCanvas(new Rectangle(viewLeft,0,(int)Math.Ceiling(1006*scale),area.Height));
            hud.FitDisplay(area.Height);
            hud.AlignDefault(area);
            hud.KeepOnScreen(area);
            WriteLog("DISPLAY "+area.Size+" scale="+scale+" left="+viewLeft+" containerOffset="+ContainerOffset(area.Size)+
                " dpi="+preparedDpi+" awareness="+Application.HighDpiMode);
        }
        return true;
    }
    Bitmap headerProbe,pouchProbe;
    Bitmap searchHeader;
    bool recoveredHeader;
    void RecoverOffset(Point value){
        recoveredHeader=!value.IsEmpty;
        if(gridOffset==value)return;
        gridOffset=value;
        prices?.Invalidate();
    }
    bool Probe(int x, int y)
    {
        bool reset=recoveredHeader;
        inventorySpan=0;
        var tile=headerProbe??=new Bitmap(36,36);
        var area=new Rectangle(x,y,36,36);
        bool At(int left){
            using(var g=Graphics.FromImage(tile))CaptureRegion(g,x,y,36,36,true,origin:new Point(left,0));
            if(Header(tile,0,0)){if(reset)RecoverOffset(Point.Empty);return true;}
            Point delta;
            if(wideFrame!=null){
                if(wideFrame.ShiftedHeader!=area || wideFrame.ShiftedOrigin!=left)return false;
                delta=wideFrame.Shift;
            }else{
                var region=PanelRecognition.Search(area,scale);
                var sample=searchHeader??=new Bitmap(108,108);
                using(var g=Graphics.FromImage(sample))
                    CaptureRegion(g,region.X,region.Y,region.Width,region.Height,true,origin:new Point(left,0));
                if(PanelRecognition.Locate(sample,x-region.X,scale) is not Point shift || shift.IsEmpty)return false;
                delta=shift;
            }
            // Revalidate the actual crop before publishing a cursor/overlay transform.
            using(var g=Graphics.FromImage(tile))
                CaptureRegion(g,x,y,36,36,true,origin:new Point(left+delta.X,delta.Y));
            if(!Header(tile,0,0))return false;
            RecoverOffset(delta);
            return true;
        }
        if(At(viewLeft))return true;
        if(x!=88 || y!=168 || viewLeft==0 || !At(0)){
            // A missed loot header is followed by the bag probe in the same tick.
            if(reset && x==88 && y==168)RecoverOffset(Point.Empty);
            return false;
        }
        inventorySpan=preparedDisplay.Width-ViewWidth(scale);
        return true;
    }
    Entry savedBox;
    List<Entry> savedSling = new List<Entry>();
    readonly Dictionary<Product,int> outsideSling = new Dictionary<Product,int>();
    int boxOutsideCount;
    bool boxOutsideKnown;
    static bool ReliableOutside(Reading r,Product item)=>item!=null && !r.gearPartial &&
        !r.slots.Exists(e=>e.slot<100 && (e.item==null || e.item==item && e.count<1));
    static int VisibleCopies(Reading r,Product item)
    {
        if(item==null) return 0;
        int n=CountBag(r,item);
        foreach(var e in r.equipped) if(e.item==item && e.count>0) n+=e.count;
        return n;
    }
    string pendingCapacity = "", suspect = "";
    int acceptedCapacity;
    bool inContainer, changedInContainer, containerRead, possibleFinal;
    Bitmap liveFrame;
    int lastLayout;
    static int CountBag(Reading r, Product item)
    {
        int n = 0;
        foreach (var e in r.slots)
            if (e.slot < 100 && e.count>0 && e.item != null && item != null && e.item.name == item.name)
                n += e.count;
        return n;
    }
    // The pouch stays fixed when the container panel scrolls.
    static bool PouchAnchor(Bitmap b, int x, int y,bool continuing=false)
    {
        int[,] reference = { { 188, 163, 108 }, { 182, 175, 167 }, { 147, 119, 100 } };
        // Downsampling blends the coins with their dark background. Require
        // all three colours to fit the same palette, even under a tooltip.
        bool normal=true,dim=scale is >=.5f and <.75f;
        int light=0;
        const int gold=188+163+108;
        for (int i = 0; i < 3; i++)
        {
            int r = 0, g = 0, blue = 0;
            for (int j = -12; j <= 12; j += 6)
                for (int k = -12; k <= 12; k += 6)
                {
                    Color pixel = Color.FromArgb(Pixel(b,x + 107 * i + k, y + j));
                    r += pixel.R;
                    g += pixel.G;
                    blue += pixel.B;
                }
            bool Fits(int red,int green,int blueValue,int tolerance)=>
                Math.Abs(r/25-red)<=tolerance && Math.Abs(g/25-green)<=tolerance &&
                Math.Abs(blue/25-blueValue)<=tolerance;
            normal=normal && Fits(reference[i,0],reference[i,1],reference[i,2],24);
            dim=dim && Fits(reference[i,0]*7/8,reference[i,1]*7/8,reference[i,2]*7/8,14);
            // A darker capture may continue an open panel, never open one. Derive
            // one exposure from gold and require all nine channels to match it.
            if(continuing){
                if(i==0)light=(r+g+blue)/25;
                continuing=light>=gold*3/4 && light<gold &&
                    Fits(reference[i,0]*light/gold,reference[i,1]*light/gold,reference[i,2]*light/gold,14);
            }
            if(!normal && !dim && !continuing)return false;
        }
        return true;
    }
    bool ProbePouch(bool continuing=false)
    {
        var tile=pouchProbe??=new Bitmap(239,25);
        using (var g = Graphics.FromImage(tile)) CaptureRegion(g,1302,127,239,25,true);
        return PouchAnchor(tile,12,12,continuing);
    }
    int lostFrames;
    string panelMode = "";
    bool PanelOpen(bool header, bool pouch)
    {
        if (!header && !pouch)
        {
            // Keep the click receipt during close confirmation, never scan gameplay for prices.
            WatchLast(null);
            prices.ClearAll();
            if (inContainer && ++lostFrames <= 2)
                return true;
            if (inContainer)
                WriteLog("PANEL closed: both anchors lost");
            panelMode = "";
            return false;
        }
        lostFrames = 0;
        string mode = header ? "grid" : "pouch";
        if (mode != panelMode)
            WriteLog("PANEL detected by " + mode);
        panelMode = mode;
        return true;
    }
    Entry possibleBox;
    List<Entry> previousBag;
    bool previousBagBoxVisible;
    bool sawEmptyBox;
    // Two-pixel cells sampled from the English LEDGER DESK heading in the
    // 1440p raid recording. Check both strokes and gaps, never the loot icons.
    static readonly string[] ledgerHeading={
        "..........##.....#####...####.....####...#####...####.........####....#####....###...##.##..........",
        "..........#......##.#....##..#...##.......#.......#.##........##..#....#......##.....##.#...........",
        "..........#......####....##..##..#........###.....###.........##..##...###....###....###............",
        "..........#......##.#....##..##..#..###...#.#.....###.........##..##...#.#......##...####...........",
        "..........#......##..#...##..#...##..#....#...#...#.##........##..#....#...#....##...##.##..........",
        ".........#####...#####...#####....####...#####...###.##.......#####...#####...###....##.###........."
    };
    static bool LedgerDesk(Bitmap frame)
    {
        int top=466+(ScaledInput(frame)?ContainerOffset((Size)frame.Tag):0);
        for(int dy=-2;dy<=2;dy++)
            for(int dx=-1;dx<=1;dx++) {
                int errors=0;
                for(int row=0;row<ledgerHeading.Length && errors<=70;row++) {
                    int y=top+dy+row*2;
                    for(int i=0;i<ledgerHeading[row].Length;i++) {
                        int x=460+dx+i*2;
                        bool lit=G(frame,x,y)+G(frame,x+1,y)+G(frame,x,y+1)+G(frame,x+1,y+1)>440;
                        if(lit!=(ledgerHeading[row][i]=='#')) errors++;
                    }
                }
                if(errors<=70) return true;
            }
        return false;
    }
    bool inferredBox;
    void CheckBoxTransfer(Reading r, List<Entry> bag, Entry box)
    {
        inferredBox=false;
        if(box==null || box.item!=null || box.sharedIcon!=null || start==null)return;
        Entry source=null;
        if(sawEmptyBox && previousBag!=null && previousBag.Count==bag.Count+1 &&
           !r.gearPartial && !bag.Exists(e=>e.item==null || e.count<1)) {
            // Require identical remaining stacks, allowing slot compaction.
            var remaining=new List<Entry>(previousBag);
            foreach(var e in bag) {
                int i=remaining.FindIndex(p=>p.item==e.item && p.count==e.count);
                if(i<0) return;
                remaining.RemoveAt(i);
            }
            var missing=remaining[0];
            if(missing.count==1 && OutsideCount(r,missing.item)==0 && box.count==1)
                source=missing;
        } else if(savedBox!=null && savedBox.item!=null && savedBox.count==1 &&
                  box.count==1 && boxOutsideKnown && ReliableOutside(r,savedBox.item) && VisibleCopies(r,savedBox.item)==boxOutsideCount &&
                  !r.equipped.Exists(e=>e.item==savedBox.item)) source=savedBox;
        inferredBox=source!=null && !sharedArt.ContainsKey(source.item);
        if(inferredBox) {
            box.item=source.item;
            r.provisional=true;
            if(source!=savedBox) WriteLog("LOCKBOX inferred transfer: "+source.item.name);
        }
    }

    void ReconcileBox(Reading r,Bitmap opening)
    {
        if(start!=null)FollowBoxMove(r,Environment.TickCount64);
        var bag = r.slots.FindAll(e => e.slot < 100);
        bool reliable = !bag.Exists(e => e.item == null || e.count <= 0);
        if (r.lockboxVisible)
        {
            var box = r.slots.Find(e => e.slot == 100);
            CheckBoxTransfer(r,bag,box);
            if (possibleBox != null)
                WriteLog("LOCKBOX resolved: " +
                         (box != null && box.item != null ? box.item.name : "empty or unreadable"));
            possibleBox = null;
            sawEmptyBox = box == null;
        }
        else if (!r.full && reliable && sawEmptyBox && savedBox == null && start != null)
        {
            if (possibleBox != null && OutsideCount(r, possibleBox.item) > 0)
                possibleBox = null;
            if (possibleBox == null && previousBag != null && !r.gearPartial)
            {
                // Only retain a single whole, distinct stack. A real drop can look identical.
                var missing = previousBag.FindAll(e => OutsideCount(r, e.item) == 0);
                // Preserve transfers when leaving Tab. While the box stays hidden,
                // losing an envelope in the loot panel isn't evidence of a transfer.
                if (missing.Count == 1 && missing[0].count == 1 &&
                    (missing[0].sharedIcon==null || previousBagBoxVisible))
                {
                    var e = missing[0];
                    if(opening!=null && e.item.name=="Bronze Key" && LedgerDesk(opening))
                        WriteLog("KEY inferred use: Bronze Key on opening Ledger Desk");
                    else {
                        possibleBox = new Entry { slot = 100, item = e.item, count = 1 };
                        WriteLog("LOCKBOX unconfirmed transfer or drop: " + e.item.name);
                    }
                }
            }
        }
        if (!r.lockboxVisible && possibleBox != null && OutsideCount(r, possibleBox.item) == 0)
        {
            r.slots.Add(possibleBox);
            r.cachedBox = true;
            r.provisional = true;
        }
        if (reliable) {
            previousBag = bag;
            previousBagBoxVisible = r.lockboxVisible;
        }
    }
    // T1..T6 and E1..E9 keep their identities when the inventory changes layout.
    static Rectangle GearBounds(bool full,int i)
    {
        int x,y;
        if(full) {
            x=i<2 ? 1892+i*224 : i<6 ? 1892+(i-2)*112 : i<10 ? 1773 : 2347;
            y=i<2 ? 976 : i<6 ? 1088 : 224+(i<10?i-6:i-10)*128;
        } else {
            x=1116+112*(i<2?2*i:i<6?i+2:i-6);
            y=i<6?261:496;
        }
        return new Rectangle(x,y,i<2?218:106,106);
    }
    static string GearLabel(int i) { return i<6 ? "T"+(i+1) : "E"+(i-5); }
    // Pixel-only work. No access to previous equipment, controls or raid state.
    sealed record GearScan(Entry[] Visible,int Unread,int Retain);
    static GearScan InspectGear(Bitmap b,bool full)
    {
        var items=new List<Entry>();
        int unread=0,retain=0;
        for(int i=0;i<15;i++) {
            var box=GearBounds(full,i);
            int x=box.X,y=box.Y;
            bool framed=Edge(b,x,y,box.Width)>=15 && Side(b,x,y,1);
            if(framed) {
                // The cursor can light up the grey bag placeholder enough to pass
                // the brightness test. Real bags have capacity badges.
                if((i==6 || i==7) && HighlightRim(b,x,y) && VisibleBagSize(b,box)<=0){
                    int lit=0;
                    for(int v=24;v<80 && lit<20;v+=2)
                        for(int u=18;u<90;u+=2)
                            if(G(b,x+u,y+v)>125)lit++;
                    if(lit<20)continue;
                }
                // Dim placeholder drawings and the lock in the upper corner are not items.
                int bright=0;
                for(int v=28;v<86 && bright<3;v+=4)
                    for(int u=16;u<box.Width-16;u+=4)
                        if(G(b,x+u,y+v)>125) bright++;
                if(bright<3) continue;
            }
            // The two wide toolbelt slots share the sling's Club artwork and detail check.
            var p=framed?CachedMatch(b,x,y,(i<2?5100:1800)+i,stowed:i<2):null;
            // Capacity, durability and loaded ammo are not extra copies of equipped gear.
            int n=1;
            if(p!=null && i>=2 && i<6 && p.max>1) {
                n=CachedAmount(b,x+74,y+77,false);
                n=CheckedCount(p,n);
            }
            if(p!=null && n>0) {
                items.Add(new Entry{slot=i,item=p,count=n,bounds=box});
                continue;
            }
            unread|=1<<i;
            // A visible replacement with a capacity badge is not a covered copy of the old bag.
            if((i==6 || i==7) && framed && VisibleBagSize(b,box)>0)continue;
            retain|=1<<i;
        }
        return new(items.ToArray(),unread,retain);
    }
    static void ReadGear(Bitmap b,Reading r,Reading prior,GearScan prepared=null)
    {
        if(!r.valid || b.Width<2455 || b.Height<1200)return;
        var scan=prepared??InspectGear(b,r.full);
        r.equipped.AddRange(scan.Visible);
        r.unreadGear|=scan.Unread;
        if(prior==null)return;
        // Reconcile in slot order only after cover, title and transfer validation.
        for(int i=0;i<15;i++){
            if((scan.Retain&(1<<i))==0){
                // A gold hover can wash out an equipped bag even with its capacity
                // still readable. Reconfirm the same winner, never infer from size.
                if(i is 6 or 7 && (scan.Unread&(1<<i))!=0 && prior.valid &&
                   prior.full==r.full && prior.capacity==r.capacity){
                    var box=GearBounds(r.full,i);
                    var previous=prior.equipped.Find(e=>e.slot==i && e.bounds==box);
                    if(previous!=null && ConfirmBagHover(b,box,previous.item)){
                        r.equipped.Add(new Entry{slot=i,bounds=box,item=previous.item,count=1});
                        r.unreadGear&=~(1<<i);
                    }
                }
                continue;
            }
            var old=prior.equipped.Find(e=>e.slot==i);
            if(old==null)continue;
            int remaining=0;
            foreach(var e in prior.AllItems()) if(e.item==old.item && e.count>0) remaining+=e.count;
            foreach(var e in r.AllItems()) if(e.item==old.item && e.count>0) remaining-=e.count;
            if(remaining>0) r.equipped.Add(new Entry{slot=old.slot,item=old.item,count=Math.Min(old.count,remaining)});
        }
    }
    // Only re-read an occupied but unidentified slot. The previous Club selects
    // the candidate, never the value. A different reading vetoes the correction.
    static void RecheckStowedClub(Bitmap frame,Reading before,Reading current){
        if(!current.valid || !current.full || !current.slingVisible || current.provisional || current.ambiguous ||
           !before.valid || !before.full || !before.slingVisible || before.provisional || before.ambiguous)return;
        foreach(var slot in current.slots){
            if(slot.slot is <101 or >105 || slot.item!=null || slot.count!=1 || slot.bounds.Width!=218)continue;
            var box=slot.bounds;
            if(box.Top<1 || box.Bottom>=frame.Height || !Filled(frame,box.X,box.Y,218))continue;
            foreach(var prior in before.slots){
                if(prior.slot!=slot.slot || prior.bounds!=box || prior.count!=1 || prior.item?.name!="Club")continue;
                int key=3400+2*(slot.slot-101);
                var up=CachedMatch(frame,box.X,box.Y-1,key,stowed:true);
                var down=CachedMatch(frame,box.X,box.Y+1,key+1,stowed:true);
                if((up!=null && up!=prior.item) || (down!=null && down!=prior.item) ||
                   (up==null && down==null))break;
                var strip=WideStrip(IconFeatures(frame,box.X,box.Y+(up!=null?-1:1),true),prior.item);
                if(strip.shape>=.93 && strip.detail>=.79)slot.item=prior.item;
                break;
            }
        }
    }

    string pendingSling="";
    void ObserveContainerSling(Bitmap frame,Reading r)
    {
        string previousSling=pendingSling;
        pendingSling="";
        if(start==null || r.full || !r.valid || r.gearPartial || r.capacity<5) return;
        // The container layout starts ten pixels below the approximate row used
        // by Scan. Check the section header before reading the two wide slots.
        int top=853+112*((r.capacity+9)/10);
        if(top+106>frame.Height || !MatchesEndText(frame,slingHeader,1098,top-58,20,20,2,false)) return;
        var observed=new List<Entry>();
        string signature=top.ToString();
        for(int i=0;i<2;i++) {
            int x=1116+i*224;
            if(Edge(frame,x,top,218)<24) return;
            if(!Filled(frame,x,top,218)) {
                // The lower corners can be clipped by the panel viewport.
                if(!Side(frame,x,top,1) || !Side(frame,x+217,top,-1) ||
                   G(frame,x+12,top+12)<65 || G(frame,x+205,top+12)<65) return;
                continue;
            }
            var item=CachedMatch(frame,x,top,3300+i,stowed:true);
            if(item==null || CachedMatch(frame,x,top-1,3302+i,stowed:true)!=item) return;
            signature+="|"+i+"="+item.name;
            observed.Add(new Entry {item=item,slot=101+i,count=1,bounds=new Rectangle(x,top,218,106)});
        }
        pendingSling=signature;
        if(previousSling!=signature) return;
        r.slingVisible=true;
        r.slots.AddRange(observed);
    }

    void Sections(Reading r,Bitmap opening=null)
    {
        if (!r.valid)
            return;
        ReconcileBox(r,opening);
        if (r.lockboxVisible)
        {
            var nextBox = r.slots.Find(e => e.slot == 100);
            if(nextBox?.item!=savedBox?.item || nextBox?.count!=savedBox?.count || nextBox==null)
                boxOutsideKnown=false;
            savedBox=nextBox;
            if(ReliableOutside(r,savedBox?.item)){
                boxOutsideCount=VisibleCopies(r,savedBox.item);
                boxOutsideKnown=true;
            }
        }
        else if (savedBox != null)
        {
            r.cachedBox = true;
            if(inferredBox) r.provisional=true;
            bool reliable=boxOutsideKnown && ReliableOutside(r,savedBox.item);
            int moved = reliable ? Math.Max(0, VisibleCopies(r, savedBox.item) - boxOutsideCount) : 0;
            if(!reliable && savedBox.item!=null && VisibleCopies(r,savedBox.item)>0)r.ambiguous=true;
            if (moved > 0)
                r.ambiguous = true;
            if (savedBox.count > moved || savedBox.count < 0)
                r.slots.Add(new Entry { slot = 100, item = savedBox.item,
                                        count = savedBox.count < 0 ? -1 : savedBox.count - moved });
        }
        if (r.slingVisible) {
            savedSling = r.slots.FindAll(e => e.slot > 100);
            outsideSling.Clear();
            foreach(var e in savedSling)
                if(e.item!=null) outsideSling[e.item]=OutsideCount(r,e.item);
        }
        else if (savedSling.Count > 0)
        {
            r.cachedSling = true;
            // A previously stowed item may now be equipped. Reserve only the
            // unseen remainder until Tab distinguishes a move from a new copy.
            var moved=new Dictionary<Product,int>();
            foreach(var pair in outsideSling)
                moved[pair.Key]=Math.Max(0,OutsideCount(r,pair.Key)-pair.Value);
            foreach(var e in savedSling) {
                if(e.item!=null && moved[e.item]>0) {
                    moved[e.item]--;
                    r.ambiguous=true;
                } else r.slots.Add(e);
            }
        }
    }
    static int OutsideCount(Reading r,Product item)
    {
        int n=0;
        foreach(var e in r.slots) if(e.slot<=100 && e.item==item && e.count>0) n+=e.count;
        foreach(var e in r.equipped) if(e.item==item && e.count>0) n+=e.count;
        return n;
    }
    // A container tooltip can truncate the grid. Only expand it when the two
    // visible bag slots independently account for the complete new capacity.
    static bool ConfirmBagHover(Bitmap frame,Rectangle box,Product prior){
        if(prior==null || prior.max!=1 || !HighlightRim(frame,box.X,box.Y))return false;
        var features=IconFeatures(frame,box.X,box.Y,false);
        return Identify(frame,box.X,box.Y,features,priorIcon:prior,equippedBag:true)==prior;
    }
    static int VisibleBagSize(Bitmap frame,Rectangle box)
    {
        int x=box.X,y=box.Y;
        if(Edge(frame,x,y,106)<15 || !Side(frame,x,y,1))return -1;
        int n=Amount(frame,x+74,y+77,false);
        if(n<2 || n>20)return -1;
        // The small inventory emblem shifts left depending on the width of the digits.
        for(int u=52;u<=71;u++)
            if(BagGlyph(frame,x+u,y+81))return n;
        return -1;
    }
    static bool BagGlyph(Bitmap frame,int x,int y)=>
        Ink(frame,x,y) && Ink(frame,x+6,y) && Ink(frame,x+12,y) &&
        Ink(frame,x+6,y+6) && Ink(frame,x,y+12) && !Ink(frame,x+12,y+12);
    static string BagExpansion(Reading before,Reading after,Bitmap frame)
    {
        if(before==null || after.capacity<=before.capacity || after.capacity<=5 ||
           (after.unreadGear & (3<<6))==(3<<6) || Array.Exists(after.coins,n=>n<0)) return null;
        int capacity=5;
        bool changed=false;
        string key="container:"+after.capacity;
        for(int i=6;i<=7;i++) {
            var bag=after.equipped.Find(e=>e.slot==i);
            if((after.unreadGear & (1<<i))!=0) {
                if(bag!=null)return null;
                int badge=VisibleBagSize(frame,GearBounds(false,i));
                if(badge<2)return null;
                capacity+=badge;
                changed=true;
                key+="|"+i+"=unpriced+"+badge;
                continue;
            }
            if(bag==null) continue;
            if(bag.bounds!=GearBounds(false,i) || bag.item==null || bag.count!=1) return null;
            int extra=Amount(frame,bag.bounds.X+74,bag.bounds.Y+77,false);
            if(extra<2) return null;
            capacity+=extra;
            changed|=!before.equipped.Exists(e=>e.slot==i && e.item==bag.item);
            key+="|"+i+"="+bag.item.name+"+"+extra;
        }
        return changed && capacity==after.capacity ? key : null;
    }
    bool Accept(Reading r,string expansion=null)
    {
        if (!r.valid || r.capacity < 2 ||
            r.full && !r.lockboxVisible && !r.slingVisible && r.capacity != acceptedCapacity &&
                (r.capacity < acceptedCapacity || Array.TrueForAll(r.coins, v => v < 0)))
        {
            // A tooltip can hide every slot after the hovered item while coins stay readable.
            pendingCapacity = "";
            return false;
        }
        if (acceptedCapacity != 0 && r.capacity != acceptedCapacity)
        {
            string next = r.full ? r.capacity.ToString() : expansion;
            if (next==null) { pendingCapacity=""; return false; }
            if (pendingCapacity != next)
            {
                pendingCapacity = next;
                return false;
            }
        }
        if(expansion!=null) WriteLog("BAG EXPANSION  "+acceptedCapacity+" -> "+expansion);
        pendingCapacity = "";
        acceptedCapacity = r.capacity;
        return true;
    }
    // Watch only a stable, fully priced last slot.
    readonly Timer clickProbe = new Timer { Interval = 15 };
    long pickupPress;
    IntPtr panelWindow;
    TagPrice watched, clicked, preview;
    DateTime clickTime;
    int beforeClick;
    bool wasDown;
    long animatedEstimate;

    int CountOf(string name)
    {
        int n;
        counts.TryGetValue(name, out n);
        return n;
    }
    void WatchLast(TagPrice tag)
    {
        // The pouch delta is the only receipt for loose coins.
        if (tag == null || tag.product.CoinValue!=0 || start == null || preview != null || tag.qty <= 0 || tag.price <= 0)
        {
            watched = null;
            pickupPress=0;
            clickProbe.Stop();
            return;
        }
        if (watched != null && watched.id == tag.id)
            return;
        pickupPress=0;
        watched = tag;
        panelWindow = GetForegroundWindow();
        wasDown = Control.MouseButtons == MouseButtons.Left;
        clickProbe.Start();
    }
    void CheckClick()
    {
        bool down = Control.MouseButtons == MouseButtons.Left;
        if (down && !wasDown && watched != null && inContainer && prices.Visible &&
            panelWindow == GetForegroundWindow() && (Control.ModifierKeys & Keys.Control) != 0 &&
            new Rectangle(watched.x, watched.y, watched.width, 106).Contains(GridCursor))
        {
            clicked = watched;
            pickupPress=System.Diagnostics.Stopwatch.GetTimestamp();
            beforeClick = CountOf(clicked.product.name);
            clickTime = DateTime.UtcNow;
        }
        // A regular scan during the press consumes this hint. Otherwise sample
        // once on release, without treating the click as evidence of removal.
        long press=pickupPress;
        wasDown = down;
        if(down || press==0)return;
        pickupPress=0;
        if(!scanning && pulse.Enabled && inContainer && prices.Visible && watched!=null &&
           clicked==watched && !busy && !ending && !displayDirty && recipeBook==null &&
           Control.MouseButtons==MouseButtons.None && panelWindow==GetForegroundWindow() &&
           System.Diagnostics.Stopwatch.GetElapsedTime(press).TotalMilliseconds<=150)
            ScanTick("pickup",press);
    }
    void DismissPrices()
    {
        HideBagPrices();
        WatchLast(null);
        clicked = null;
        prices.ClearAll();
    }
    void ClearPreview()
    {
        WatchLast(null);
        clicked = preview = null;
        animatedEstimate = hud.estimate = 0;
        hud.Invalidate();
    }
    void PreviewClose()
    {
        WatchLast(null);
        var tag = clicked;
        clicked = null;
        if (!inContainer || tag == null || start == null || preview != null ||
            (DateTime.UtcNow - clickTime).TotalMilliseconds > 550 || CountOf(tag.product.name) != beforeClick)
            return;
        int original;
        start.TryGetValue(tag.product.name, out original);
        int units = beforeClick + tag.qty - Math.Max(original, beforeClick);
        if (units <= 0 || deferred.Contains(tag.product.name))
            return;
        preview = tag;
        hud.estimate = (long)units * tag.product.price;
        hud.Invalidate();
        WriteLog("PREVIEW  " + tag.product.name + " x" + tag.qty + " +" + hud.estimate + "c");
        if (showGain.Checked && hud.Visible)
        {
            animatedEstimate = hud.estimate;
            gain.Pop(hud, animatedEstimate, "~ " + tag.product.name);
        }
    }
    void EndContainer()
    {
        scrolledRecipe=null;
        pressedDocument=null;
        if(inContainer && start==null){firstBag=null;candidate="";}
        if(inContainer && pendingTitleLoot is {Container:true})
            pendingTitleLoot=pendingTitleLoot with {Closed=true};
        pendingSling="";
        if(pendingCapacity.StartsWith("container:")) pendingCapacity="";
        PreviewClose();
        prices.ClearAll();
        lostFrames = 0;
        panelMode = "";
        lastContainer = "";
        // A reveal or a lone visible item is not evidence of a transfer.
        string reason=awaitingGain?"inventory-change":preview!=null?"preview":
            possibleFinal?"item-click":retryingTransfer?"transfer":hud.pickup>0?"coins":null;
        if(inContainer && start!=null && reason!=null)
        {
            Notice("PENDING  Container closed reason="+reason+" changed="+changedInContainer+" read="+containerRead);
            hud.pending = true;
            hud.Invalidate();
        }
        inContainer = false;
        possibleFinal = false;
        changedInContainer = false;
        containerRead = false;
    }
    readonly CheckBox hoverEnabled = new PanelCheck { Text = "Hover prices", Checked = true };
    readonly HoverTag hover = new HoverTag();
    bool hoverSample;
    string hoverReason = "idle", hoverInfo = "", hoverGrid = "", lastHover = "";
    readonly System.Diagnostics.Stopwatch hoverHeartbeat = new System.Diagnostics.Stopwatch();
    void LogHover()
    {
        if (hoverInfo.Length == 0 && lastHover.Length == 0) return;
        string state = hoverInfo.Length == 0 ? "EXIT" : hover.Visible ? "VISIBLE" : hover.Active ? "INLINE" : "WAIT";
        string key = state+" "+hoverReason+" "+hoverGrid;
        if (key == lastHover && hoverHeartbeat.ElapsedMilliseconds < 2000) return;
        WriteLog("HOVER "+key+" "+hoverInfo);
        lastHover = state == "EXIT" ? "" : key;
        hoverHeartbeat.Restart();
    }
    // Keep an open label moving during a sweep. Require the previous bag
    // reading to corroborate the new target before skipping its initial dwell.
    static bool CanSlideHover(Entry from, Entry next, Entry prior, long elapsed)
    {
        if(from==null || next==null || prior==null || elapsed>=300 ||
           from.slot>=100 || next.slot>=100 || next.slot!=prior.slot ||
           next.item==null || next.item!=prior.item || next.count<1 || next.count!=prior.count ||
           next.bounds!=prior.bounds || from.bounds.Size!=new Size(106,106) ||
           next.bounds.Size!=from.bounds.Size) return false;
        int dx=Math.Abs(from.bounds.Left-next.bounds.Left);
        int dy=Math.Abs(from.bounds.Top-next.bounds.Top);
        return (dx==112 && dy==0) || (dy==112 && dx==0);
    }
    class HoverTag : Glass
    {
        string[] craft;
        Rectangle target;
        Product item;
        Entry tracked;
        bool fullPanel;
        public Product ActiveItem=>item;
        public Rectangle ActiveSlot=>target;
        public Func<Product,Rectangle,bool,bool> WaitForBid;
        public Func<Entry,bool> HasInlinePrice;
        bool priceDue,inlineReady;
        public bool Active=>Visible || inlineReady;
        public Entry Previous(bool full, Point cursor)
        {
            return full == fullPanel && target.Contains(cursor) ? tracked : null;
        }
        readonly System.Diagnostics.Stopwatch seen = new System.Diagnostics.Stopwatch();
        public bool CanHold(Entry prior, Point cursor, float score)
        {
            return Active && prior != null && target == prior.bounds && target.Contains(cursor) &&
                item == prior.item && quantity == prior.count && score >= .50f && seen.ElapsedMilliseconds < 360;
        }
        public string Description
        {
            get { return item == null ? "" : item.name+" x"+quantity+" "+target+" dwell="+dwell.ElapsedMilliseconds+"ms"; }
        }
        int quantity;
        float labelScale;
        readonly System.Diagnostics.Stopwatch dwell = new System.Diagnostics.Stopwatch();
        PriceLayer hubRecipes;
        string shortcut;
        public readonly RaidAction recipes=new(){Opacity=.01,AccessibleName="View crafting recipes"};
        public Product RecipeSource=>Visible && BookRows(item)!=null &&
            (target.Contains(GridCursor) || OverShortcut || hubRecipes?.Visible==true && hubRecipes.OnRecipe(GridCursor))?item:null;
        public bool OverShortcut {
            get {
                if(!recipes.Visible)return false;
                var area=Rectangle.Union(Bounds,recipes.Bounds);
                area.Height+=3;
                return area.Contains(Cursor.Position);
            }
        }
        public bool InHubPath(bool full,Point p)=>hubRecipes?.Visible==true && hubRecipes.InHubPath(full,p);
        public bool OnHubRecipe(Point p)=>OverShortcut || hubRecipes?.Visible==true && hubRecipes.OnRecipe(p);
        protected override void Dispose(bool disposing){
            if(disposing){hubRecipes?.Dispose();recipes.Dispose();}
            base.Dispose(disposing);
        }
        public void Clear()
        {
            recipes.Hide();
            hubRecipes?.CloseHub();
            seen.Reset();
            if (Visible) Hide();
            target = Rectangle.Empty;
            tracked = null;
            priceDue=inlineReady=false;
            dwell.Reset();
        }
        public double FollowMs;
        public void Follow(Entry e, Entry prior, bool full, Point cursor,bool hub=false,bool stash=false){
            long tick=System.Diagnostics.Stopwatch.GetTimestamp();
            try{FollowCore(e,prior,full,cursor,hub,stash);}
            finally{FollowMs+=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;}
        }
        void FollowCore(Entry e,Entry prior,bool full,Point cursor,bool hub,bool stash)
        {
            if (e.bounds.IsEmpty || !e.bounds.Contains(cursor) || (!full && e.slot >= 100 && e.bounds.Width!=218) ||
                e.item == null || e.item.price <= 0 || e.count < 1)
            {
                Clear();
                return;
            }
            bool moved = target != e.bounds;
            if (fullPanel != full || moved || item == null || item.name != e.item.name)
            {
                if (!Active || fullPanel!=full || !CanSlideHover(tracked,e,prior,seen.ElapsedMilliseconds))
                    Clear();
                target = e.bounds;
                dwell.Restart();
            }
            fullPanel = full;
            tracked = e.slot >= 0 && e.slot < 100 ? e : null;
            seen.Restart();
            float zoom=Math.Max(.75f,scale);
            var hints=!hub && (ModifierKeys & Keys.Alt)!=0 ? CraftRows(e.item) : null;
            string hint=hub && stash && setup.BookEnabled && CraftRows(e.item)!=null?RecipeShortcut:null;
            bool inline=!hub && !stash && HasInlinePrice?.Invoke(e)==true;
            bool changed = moved || item != e.item || quantity != e.count || labelScale!=zoom || craft!=hints || shortcut!=hint || inlineReady!=inline;
            shortcut=hint;
            craft=hints;
            item = e.item;
            quantity = e.count;
            // A title-verified slot already waited for OCR and a second frame.
            priceDue=priceDue || Active || e.slot==-1 || dwell.ElapsedMilliseconds>=225;
            bool waiting=(!Active || moved) && WaitForBid?.Invoke(item,target,priceDue)==true;
            // Trading Post and F7 follow the slot even when no vendor window is needed.
            inlineReady=inline && priceDue && !waiting;
            if(waiting || (inline && hints==null)){
                if(Visible)Hide();
                recipes.Hide();
                hubRecipes?.CloseHub();
                return;
            }
            if (priceDue && (!Visible || changed))
            {
                labelScale=zoom;
                int width=(int)Math.Ceiling((craft==null?target.Width:280)*zoom);
                int height=(int)Math.Ceiling(((inlineReady?0:PriceLayer.BarHeight)+CraftHeight(craft))*zoom);
                int left=Math.Max(0, Math.Min(Screen.PrimaryScreen.Bounds.Right - width,
                    PanelOrigin(target.Left)+gridOffset.X+(int)Math.Round((target.Left+target.Width/2)*scale)-width/2));
                if(shortcut!=null){
                    width+=(int)Math.Round(RecipeWidth*zoom);
                    height=(int)Math.Ceiling(32*zoom);
                    left=Math.Min(left,Screen.PrimaryScreen.Bounds.Right-width);
                }
                int top=gridOffset.Y+(int)Math.Round(target.Top*scale) - height - 3;
                if(top<0)top=gridOffset.Y+(int)Math.Round(target.Bottom*scale)+3;
                if(!stash){
                    // Our own desktop-captured tag must never cover the Items probe.
                    var area=full?PanelRecognition.Inventory:PanelRecognition.Grid;
                    var guard=PhysicalBounds(PanelRecognition.Search(area,scale),scale,new Point(PanelOrigin(area.X),0));
                    if(guard.IntersectsWith(new Rectangle(left,top,width,height))){
                        int above=guard.Top-height-3;
                        if(above>=0)top=above;
                        else left=Math.Min(guard.Right+3,Screen.PrimaryScreen.Bounds.Right-width);
                    }
                }
                SetBounds(left,top,width,height);
                if(!Visible) Show();
                Refresh();
            }
            bool hasRecipes=hub && Visible && CraftRows(e.item)!=null;
            if(hasRecipes && stash && setup.BookEnabled){
                var hit=RecipeHit(Bounds,zoom);
                recipes.Size=hit.Size;
                recipes.Place("",hit.X,hit.Y);
            }else recipes.Hide();
            if(hasRecipes && !stash){
                hubRecipes??=new PriceLayer();
                hubRecipes.ShowHub(e,full);
            }else hubRecipes?.CloseHub();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (item == null || labelScale<=0) return;
            var g=e.Graphics;
            g.ScaleTransform(labelScale,labelScale);
            var price=PriceLayer.LabelPrice(quantity,item.UnitPrice);
            if(shortcut!=null){
                PriceLayer.RecipeBar(g,target.Width,price.amount,shortcut,labelScale,MarkedMaterial(item.name),price.each);
                return;
            }
            if(craft!=null)PaintCraft(g,craft);
            if(inlineReady)return;
            PriceLayer.ItemBar(g,new Rectangle(0,CraftHeight(craft),craft==null?target.Width:280,PriceLayer.BarHeight),
                price.amount,item.name==KeyLabel,price.each,PriceLayer.ItemSize(labelScale),MarkedMaterial(item.name));
        }
    }
    readonly List<double> timings = new List<double>();
    int timingMode = -1;
    const string Friz="Friz Quadrata Std Medium";
    static readonly System.Drawing.Text.PrivateFontCollection privateFaces=new System.Drawing.Text.PrivateFontCollection();
    static readonly FontFamily frizFace=LoadFriz();
    static FontFamily LoadFriz()
    {
        try {
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HungerLootTracker",Friz+".otf");
            if(File.Exists(path)) {
                privateFaces.AddFontFile(path);
                foreach(var family in privateFaces.Families)
                    if(family.Name.StartsWith("Friz Quadrata",StringComparison.OrdinalIgnoreCase)) return family;
            }
            using(var installed=new System.Drawing.Text.InstalledFontCollection())
                foreach(var family in installed.Families)
                    if(family.Name==Friz || family.Name=="Friz Quadrata Std") return family;
        } catch(Exception) { }
        return null;
    }
    // Keep the game-like engraving and the simulated game text used by OCR fixtures.
    static Font GameFace(float px)=>frizFace==null
        ? new Font("Palatino Linotype",px,FontStyle.Bold,GraphicsUnit.Pixel)
        : new Font(frizFace,px,FontStyle.Regular,GraphicsUnit.Pixel);
    static void SlotFrame(Graphics g, Rectangle r, bool hot=false)
    {
        var state=g.Save();
        g.TranslateTransform(r.X,r.Y);
        int w=r.Width-1,h=r.Height-1;
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.None;
        using(var fill=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,0),new Point(0,h),
            hot ? Color.FromArgb(78,72,61) : Color.FromArgb(41,39,37),Color.FromArgb(16,15,15)))
        using(var light=new Pen(hot ? Gold : Color.FromArgb(146,143,141)))
        using(var shadow=new Pen(Color.FromArgb(87,84,82)))
        using(var inset=new Pen(Color.FromArgb(53,50,48)))
        {
            g.FillRectangle(fill,0,0,w+1,h+1);
            g.DrawRectangle(Pens.Black,0,0,w,h);
            g.DrawRectangle(shadow,1,1,w-2,h-2);
            g.DrawLine(light,1,1,w-2,1);
            g.DrawLine(light,1,1,1,h-2);
            g.DrawRectangle(inset,2,2,w-4,h-4);
            for(int x=5;x<w-3;x+=7) g.DrawLine(shadow,x,1,x+1,1);
            foreach(int x in new[]{4,w-6}) foreach(int y in new[]{4,h-6}) {
                g.FillRectangle(Brushes.Black,x,y,3,3);
                g.FillRectangle(Brushes.Gray,x,y,2,2);
            }
        }
        g.Restore(state);
    }
    // Draw the small opaque labels as outlines for consistent antialiasing on translucent panels.
    static void FaceText(Graphics g,string text,Font font,Brush ink,RectangleF bounds,StringFormat format)
    {
        if(string.IsNullOrEmpty(text)) return;
        var state=g.Save();
        using(var path=new System.Drawing.Drawing2D.GraphicsPath()) {
            path.AddString(text,font.FontFamily,(int)font.Style,font.Size,bounds,format);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillPath(ink,path);
        }
        g.Restore(state);
    }
    static void PaintAction(Graphics g,Rectangle bounds,string label,bool hot)
    {
        SlotFrame(g,bounds,hot);
        using(var f=UiFont.Pixels(14,UiFont.Weight.Semibold))
        using(var brush=new SolidBrush(hot ? Color.White : Paper))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            FaceText(g,label,f,brush,bounds,fmt);
    }
    static void PaintHudControl(Graphics g, Rectangle r, bool active, bool hot, bool move=false)
    {
        var state=g.Save();
        g.TranslateTransform(r.X,r.Y);
        if (active)
        {
            using(var fill=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,-3),new Point(0,50),
                Color.FromArgb(41,39,37),Color.FromArgb(16,15,15)))
                g.FillRectangle(fill,0,0,r.Width,r.Height);
        }
        else g.FillRectangle(Brushes.Black,0,0,r.Width,r.Height);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if(move)
        {
            g.TranslateTransform(12,11);
            using(var arrow=new Pen(hot ? Gold : Paper,1.55f))
            for(int i=0;i<4;i++)
            {
                g.DrawLine(arrow,0,0,0,-8);
                g.DrawLines(arrow,new[]{new Point(-3,-5),new Point(0,-8),new Point(3,-5)});
                g.RotateTransform(90);
            }
            g.Restore(state);
            return;
        }
        Color ink=hot ? Color.White : active ? Gold : Paper;
        using(var pen=new Pen(ink,1.5f))
        using(var brush=new SolidBrush(ink))
        {
            g.DrawBezier(pen,4,11,9,4,15,4,20,11);
            g.DrawBezier(pen,4,11,9,18,15,18,20,11);
            g.FillEllipse(brush,10,9,4,4);
            if(!active) {
                g.DrawLine(Pens.Black,6,18,19,5);
                g.DrawLine(pen,5,17,18,4);
            }
        }
        g.Restore(state);
    }
    // Only the small inventory controls intercept clicks.
    class RaidAction : Form
    {
        bool hot;
        public bool cross;
        public int Positions,Transitions;
        public RaidAction()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Size = new Size(108, 30);
            if(this is not ActionHost){
                MouseEnter += delegate { hot = true; Invalidate(); };
                MouseLeave += delegate { hot = false; Invalidate(); };
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000080;
                return cp;
            }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }
            if(m.Msg==0x47)Positions++; // WM_WINDOWPOSCHANGED
            if(m.Msg==0x18)Transitions++; // WM_SHOWWINDOW
            base.WndProc(ref m);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if(cross) {
                SlotFrame(e.Graphics,ClientRectangle,hot);
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(var pen=new Pen(hot?Color.White:Gold,2.5f)) {
                    e.Graphics.DrawLine(pen,13,13,29,29);
                    e.Graphics.DrawLine(pen,13,29,29,13);
                }
            }
            else PaintAction(e.Graphics,ClientRectangle,Text,hot);
        }
        public void Place(string label, int x, int y)
        {
            if (Text != label) { Text = label; Invalidate(); }
            if (Left != x || Top != y) Location = new Point(x,y);
            if (!Visible) Show();
        }
    }
    readonly ActionButtonView finishAction = new ActionButtonView { Width=94 }, resetAction = new ActionButtonView { Width=78 };
    readonly ActionButtonView hideAction = new ActionButtonView { Width=54, AccessibleName="Hide overlay (Ctrl + F9 to restore)" };
    readonly RaidAction restoreAction = new RaidAction { Size=new Size(152,36), AccessibleName="Show overlay" };
    readonly ActionButtonView eyeAction = new ActionButtonView { eye=true,Size=new Size(24,22),AccessibleName="Toggle coin frame" };
    readonly ActionButtonView moveAction = new ActionButtonView { move=true,Size=new Size(24,22),AccessibleName="Drag to move HUD",Cursor=Cursors.SizeAll };
    Point? dragOffset;
    readonly ActionHost actions=new(){Cursor=Cursors.Default};
    (Rectangle,Point,bool,bool)? actionLayout;
    (Point,Point,Point,bool)? actionShape;
    bool inventoryOpen;
    IntPtr gameWindow;

    long pickupWindowEnd;
    int pickupChecks;
    // Only advance the normal scan. A press or a held reading is never a receipt.
    void AdvancePickup(bool press,bool priorFinal,string priorSuspect,string priorReading,long now)
    {
        if(timingMode!=10 || !inContainer || lostFrames!=0 || start==null ||
           ending || reported || displayDirty || busy || pulse.Interval!=65)return;
        bool newHold=suspect.Length>0 && suspect!=priorSuspect;
        bool newGain=awaitingGain && previous!=priorReading && loot>confirmedLoot;
        if(!press && !(possibleFinal && !priorFinal) && !newHold && !newGain)return;
        if(now>=pickupWindowEnd){
            pickupWindowEnd=now+300;
            pickupChecks=0;
        }
        if(pickupChecks>=2)return;
        pickupChecks++;
        resumeInterval=pulse.Interval;
        pulse.Interval=25;
    }
    async void ScanTick(string wake=null,long signalAt=0)
    {
        if(NeedsCharacter)return;
        if(recipeBook!=null){
            ClearTrader();
            hubPerf.Stop();
            if(recipeBook.ShouldDismiss || displayDirty || !overlayEnabled)recipeBook.Close();
            return;
        }
        if(scanning||traderPanel?.Searching==true)return;
        bool press=pickupPress!=0 || wake=="pickup";
        pickupPress=0;
        scanning=true;
        try {
            traderVisited=false;
            inventoryOpen = false;
            hoverSample = false;
            questOnlyHover=null;
            preparedBar=Rectangle.Empty;
            stashBeforeCapture=stashVisible;
            stashVisible=false;
            titleVisited=false;
            hoverReason = "inactive";
            hoverGrid = hoverInfo = "";
            ExpireShots(DateTime.UtcNow);
            int previousMode = timingMode;
            timingMode = 0;
            hubPerf.Begin();
            panelMeter.positions=actions.Positions;
            panelMeter.transitions=actions.Transitions;
            panelMeter.beforeCommits=hud.Commits;
            panelMeter.beforeUploads=hud.Uploads;
            sample=new ScanSample{Begin=System.Diagnostics.Stopwatch.GetTimestamp()};
            cost=TickCost.Start();
            hover.FollowMs=prices.PaintMs=prices.RefreshMs=0;
            var priorClick=clicked;
            bool priorFinal=possibleFinal;
            string priorSuspect=suspect,priorReading=previous;
            questLoot.Clear();
            keepQuestLoot=false;
            await TickLive();
            if(IsDisposed || Disposing)return;
            PublishQuestLoot();
            AdvancePickup(press || (clicked!=null && clicked!=priorClick),priorFinal,
                priorSuspect,priorReading,Environment.TickCount64);
            if(pilot is {Mode:2})_=pilot.Retry();
            if(pilot is {Mode:>0} && gameWindow!=IntPtr.Zero && GetForegroundWindow()==gameWindow)
                _=pilot.Refresh();
            if(!traderVisited)ClearTrader(allowResume:HubOnly && !inventoryOpen && !stashVisible);
            if(hoverSample || !HubOnly || hoverReason=="focus-lost")missArea=null;
            if(!titleVisited && Environment.TickCount64-titleSeen>1500)ForgetTitle();
            if(timingMode!=12 || hoverGrid!="full accepted")cadence.Reset();
            if(!currentPanel) problemTicks=0;
            ShowActions(inventoryOpen);
            if (!hoverSample) using(new Measure(Stage.ClearHover)){ hover.Clear(); lastHubItem=null; stashItem=null; }
            using(new Measure(Stage.LogHover))LogHover();
            // Count late price and tooltip reads in this tick's GDI totals.
            long toolBytes=GC.GetAllocatedBytesForCurrentThread();
            long toolsStart=System.Diagnostics.Stopwatch.GetTimestamp();
            using(new Measure(Stage.Recipe))SyncRecipeKey();
            using(new Measure(Stage.Buddy))SyncBuddyTools();
            cost.Tools=GC.GetAllocatedBytesForCurrentThread()-toolBytes;
            sample.Tools=System.Diagnostics.Stopwatch.GetElapsedTime(toolsStart).TotalMilliseconds;
            double elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(sample.Begin).TotalMilliseconds;
            currentPanelMeter?.Switch(Stage.Metrics);
            if(!preparedDisplay.IsEmpty && (sample.Path!=null || hubPerf.Calls>0 || hubPerf.Source!=null)){
                string mode=overlayEnabled?HudStyle.Modes[hud.style.mode]:"Off";
                string path=sample.Path ?? (inventoryOpen?"inventory-probe":stashVisible?"stash-probe":"probes");
                string engine=CaptureSource(wideFrame!=null,hubPerf.Source);
                hubPerf.Add($"display={preparedDisplay.Width}x{preparedDisplay.Height} mode=[{mode}] hud={hud.Visible} path={path} source={engine} renderer={hud.Renderer} gpu={scanner?.Adapter??"-"} hudGpu={hud.Adapter}",sample.Begin,elapsed,hud.Commits,hud.Uploads);
            } else hubPerf.Stop();
            if(wideFrame!=null){
                // The normal scan summary should not count hub DXGI jobs as GDI.
                sample.Path=hubPerf.Source=="reuse"?"reuse":"dxgi";
                sample.BeforeCapture=wideStart;
                if(sample.AfterRead==0)sample.AfterRead=wideEnd;
                sample.Capture+=hubPerf.DxgiMs;
            }
            if (previousMode != timingMode) FlushTimings(previousMode);
            scanWindow.Add(sample,elapsed);
            timings.Add(elapsed);
            if (timings.Count >= 100) FlushTimings(timingMode);
            double total=System.Diagnostics.Stopwatch.GetElapsedTime(sample.Begin).TotalMilliseconds;
            bool measuredPanel=currentPanelMeter!=null;
            if(measuredPanel){
                panelMeter.Finish(this,total);
                if(!panelMeter.full)containers.Add(total,inventoryLog);
                else if(panelMeter.scan>1)repeats.Add(total,inventoryLog);
            }else{
                panelMeter.Closed();
                if(!HubOnly && !reported && !ending && timingMode==0 && wideFrame!=null)
                    roaming.Add(total,inventoryLog);
            }
            CaptureTrace(total,measuredPanel);
            if(wake!=null)
                inventoryLog.Add(FormattableString.Invariant($"qpc={sample.Begin} wake={wake} waitMs={System.Diagnostics.Stopwatch.GetElapsedTime(signalAt,sample.Begin).TotalMilliseconds:F3} scanMs={total:F3} panel={measuredPanel} inventory={inventoryOpen} container={inContainer} focused={wasFocused}"));
            if(total>=SlowMs && (sample.Path!=null || hubPerf.Source!=null || hubPerf.Calls>0 || hubPerf.FlushMs>0))
                TraceSlow(total);
        } finally {
            currentPanelMeter=null;
            wideFrame=null;
            scanning=false;
            if(pendingShortcut is Action pending){
                pendingShortcut=null;
                if(!IsDisposed && !Disposing)pending();
            }
            if(deferredMark && !IsDisposed && !Disposing){deferredMark=false;MarkIssue();}
        }
    }
    void FlushTimings(int mode)
    {
        if (timings.Count >= 5 || (mode>0 && timings.Count>0))
        {
            timings.Sort();
            WriteLog(String.Format("SCAN TIME mode={0} samples={1} median={2:F2}ms p95={3:F2}ms",
                mode == 12 ? "full" : mode == 10 ? "container" : "idle", timings.Count,
                timings[timings.Count/2], timings[(int)Math.Ceiling(timings.Count*.95)-1])+scanWindow.Summary());
        }
        timings.Clear();
        scanWindow=default;
    }

    DateTime runStarted;
    bool reported, uncertain;
    string valueNote="";
    string EndNote()
    {
        if(retryingTransfer || unreadableFrames>0) return "An item was awaiting verification.";
        if(waitingPouch)return "The starting coin balance was not verified.";
        if(awaitingGain || hud.pending || preview!=null || hud.pickup>0) return "A pickup was still unconfirmed when the raid ended.";
        return uncertain ? valueNote : "";
    }
    readonly string reportFolder = Path.Combine(CharacterRoot, "Reports");
    class Expedition
    {
        public readonly List<FindValue> finds=new List<FindValue>();
        public long value, pouch;
        public int seconds;
        public int minutes=-1;
        public string map;
        public int party;
        public bool cachedSplit;
        public string cause;
        public long? protectedLoot;
        public int TimedSeconds { get { return ReportCalculations.TimedSeconds(minutes,seconds); } }
        public string Duration { get { return ReportCalculations.Duration(minutes,seconds); } }
        public string result, id;
        public bool partial;
        public string note;
        public string Record()
        {
            return String.Join("|", id, result, value, pouch, seconds, partial);
        }
        public static Expedition Parse(string line)
        {
            var a = line.Split('|');
            var r = new Expedition();
            if (a.Length != 6 || !long.TryParse(a[2], out r.value) || !long.TryParse(a[3], out r.pouch) ||
                !int.TryParse(a[4], out r.seconds) || !bool.TryParse(a[5], out r.partial)) return null;
            r.id = a[0];
            r.result = a[1];
            return r;
        }
    }
    sealed class FindValue
    {
        public string name;
        public int quantity;
        public long value;
    }
    readonly Dictionary<string,FindValue> netFinds=new Dictionary<string,FindValue>();
    void AddFind(string name,int quantity,int price)
    {
        if(quantity<=0) return;
        long value=InventoryValuation.Copper(quantity,price);
        loot+=value;
        if(value==0){
            freeFinds[name]=freeFinds.GetValueOrDefault(name)+quantity;
            return;
        }
        FindValue find;
        if(!netFinds.TryGetValue(name,out find))
            netFinds[name]=find=new FindValue{name=name};
        find.quantity+=quantity;
        find.value+=value;
    }
    static void Rule(Graphics g,int x,int y,int width,Color tone)
    {
        using(var line=new Pen(Color.FromArgb(150,tone)))
        using(var brush=new SolidBrush(tone)) {
            int m=x+width/2;
            g.DrawLine(line,x,y,m-10,y);
            g.DrawLine(line,m+10,y,x+width,y);
            g.FillPolygon(brush,new[]{new Point(m-5,y),new Point(m,y-5),new Point(m+5,y),new Point(m,y+5)});
        }
    }
    static void ReportScene(Graphics g,bool success)
    {
        using(var stream=Resource("chateau"))
        using(var art=Image.FromStream(stream)) {
            int h=art.Width*370/1200;
            g.DrawImage(art,new Rectangle(0,0,1200,370),0,51,art.Width,h,GraphicsUnit.Pixel);
        }
        if(!success) using(var red=new SolidBrush(Color.FromArgb(70,115,16,12))) g.FillRectangle(red,0,0,1200,370);
        using(var shadow=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,0),new Point(1200,0),Color.Black,Color.Black)) {
            shadow.InterpolationColors=new System.Drawing.Drawing2D.ColorBlend {
                Positions=new[]{0f,.18f,.39f,.61f,.82f,1f},
                Colors=new[]{Color.FromArgb(90,0,0,0),Color.Transparent,Color.FromArgb(193,8,7,6),
                    Color.FromArgb(193,8,7,6),Color.Transparent,Color.FromArgb(90,0,0,0)}};
            g.FillRectangle(shadow,0,0,1200,370);
        }
        using(var fade=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,204),new Point(0,370),
            Color.Transparent,Color.FromArgb(21,19,17))) g.FillRectangle(fade,0,205,1200,165);
    }
    // Index the packed PNGs on first report and decode only the displayed items.
    static readonly Lazy<Dictionary<string,long>> findOffsets=new Lazy<Dictionary<string,long>>(() => {
        var offsets=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        using(var reader=new BinaryReader(Resource("finds"))) {
            var stream=reader.BaseStream;
            while(stream.Position<stream.Length) {
                string name=reader.ReadString();
                offsets[name]=stream.Position;
                stream.Seek(reader.ReadInt32(),SeekOrigin.Current);
            }
        }
        return offsets;
    });
    static bool FindIcon(Graphics g,string name,int y)
    {
        var bytes=PreviewBytes(name);
        if(bytes==null)return false;
        using(var data=new MemoryStream(bytes)){
            using(var icon=new Bitmap(data)) {
                var state=g.Save();
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.None;
                g.FillRectangle(Brushes.Black,91,y-20,40,40);
                using(var rim=new Pen(Color.FromArgb(97,83,65))) g.DrawRectangle(rim,91,y-20,39,39);
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                int w=38*icon.Width/Math.Max(icon.Width,icon.Height);
                int h=38*icon.Height/Math.Max(icon.Width,icon.Height);
                using(var tones=new System.Drawing.Imaging.ImageAttributes()) {
                    // Lift shadow detail on small, dark items without clipping highlights.
                    tones.SetGamma(0.76f);
                    g.DrawImage(icon,new Rectangle(111-w/2,y-h/2,w,h),0,0,icon.Width,icon.Height,GraphicsUnit.Pixel,tones);
                }
                g.Restore(state);
            }
        }
        return true;
    }
    static List<FindValue> SortedFinds(Expedition run)
    {
        var finds=new List<FindValue>(run.finds);
        finds.Sort((a,b)=>a.value==b.value?String.CompareOrdinal(a.name,b.name):b.value.CompareTo(a.value));
        return finds;
    }
    static void DrawFinds(Graphics g,List<FindValue> finds,Color accent,Pen divider)
    {
        for(int i=0;i<Math.Min(3,finds.Count);i++) {
            int y=440+i*49;
            var find=finds[i];
            g.DrawLine(divider,56,y-24,547,y-24);
            CardText(g,"0"+(i+1),17,74,y,i==0?accent:Muted);
            bool image=FindIcon(g,find.name,y);
            using(var f=UiFont.Pixels(19))
            using(var ink=new SolidBrush(i==0?accent:Paper))
            using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
                g.DrawString(find.name,f,ink,new RectangleF(image?138:103,y-22,image?176:211,44),fmt);
            CardText(g,"×"+find.quantity,16,337,y,Muted);
            CardMoney(g,find.value,462,y,20,168);
        }
    }
    // Both screens use recorded successful extractions, including partial and zero-value runs.
    sealed class ExtractionStats
    {
        public Expedition best,previous;
        public int wins,streak,partial,longest;
        public long? perMinute;
        public long? average;
        public ExtractionStats(IEnumerable<Expedition> chronological)
        {
            var stats=new ReportCalculations.History();
            foreach(var r in chronological){
                bool extracted=r.result=="Extracted";
                if(stats.Add(extracted,r.value,r.partial,r.TimedSeconds))best=r;
                if(extracted)previous=r;
            }
            wins=stats.Wins;streak=stats.Streak;longest=stats.Longest;
            partial=stats.Partial;perMinute=stats.PerMinute;average=stats.Average;
        }
    }
    sealed class ValueMark
    {
        public int x,y;
        public string text;
        public ValueMark(int x,int y,string text) { this.x=x; this.y=y; this.text=text; }
        public void Draw(Graphics g)
        {
            var state=g.Save();
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var ring=new Pen(Gold,1.4f)) g.DrawEllipse(ring,x-7,y-7,14,14);
            using(var ink=new SolidBrush(Gold)) {
                g.FillRectangle(ink,x-1,y-4,2,5);
                g.FillEllipse(ink,x-1.2f,y+2,2.4f,2.4f);
            }
            g.Restore(state);
        }
        public static ValueMark Hit(List<ValueMark> marks,Point cursor,int width=1200)
        {
            if(marks==null || width<=0) return null;
            int x=cursor.X*1200/width,y=cursor.Y*1200/width;
            return marks.Find(m=>Math.Abs(x-m.x)<=12 && Math.Abs(y-m.y)<=12);
        }
        public void Explain(Graphics g,int width,bool home=false)
        {
            int cx=Math.Max(230,Math.Min((home?(y<350?798:505):width)-230,x*width/1200));
            int top=home && y<350?191:y*width/1200+(y>350?-60:20);
            var box=new Rectangle(cx-224,top,448,home?32:40);
            SlotFrame(g,box,false);
            CardText(g,text,14,cx,top+box.Height/2,Paper);
        }
    }
    static void DrawComparisons(Graphics g,ExtractionStats stats)
    {
        JournalText(g,"Previous extraction",364,617,17,Muted);
        if(stats.previous!=null) CardMoney(g,stats.previous.value,650,617,19,164);
        else CardText(g,"No info yet",17,650,617,Paper);
        JournalText(g,"Prior average",774,stats.wins>0?607:617,17,Muted);
        if(stats.wins>0) {
            JournalText(g,stats.wins+(stats.wins==1?" extraction":" extractions"),774,630,13,Muted);
            CardMoney(g,stats.average.Value,1060,617,19,169);
        } else CardText(g,"No info yet",17,1060,617,Paper);
    }
    class HoverProbe
    {
        public int edges;
        public float score;
        public string detail = "";
        public string reason = "outside";
    }
    static Entry HighlightedSlot(Bitmap frame, bool full, Point cursor, Entry prior = null, HoverProbe probe = null)
    {
        int dx = cursor.X - (full ? 107 : 1116), dy = cursor.Y - (full ? 224 : 731);
        int columns = full ? 12 : 10;
        if (dx < 0 || dy < 0 || dx / 112 >= columns || dy / 112 >= 7 ||
            dx % 112 >= 106 || dy % 112 >= 106) return null;
        int x = cursor.X - dx % 112, y = cursor.Y - dy % 112;
        if (x + 106 > frame.Width || y + 106 > frame.Height) return null;
        int edges = 0;
        for (int j = 14; j <= 92; j += 13)
        {
            Color rim = Color.FromArgb(Pixel(frame,x + 104, y + j));
            if (G(frame,x,y+j) > 180 && G(frame,x+105,y+j) > 175 &&
                rim.R > 160 && rim.G > 145 && rim.R - rim.B > 35) edges++;
        }
        if (probe != null) { probe.edges = edges; probe.reason = "weak-rim"; }
        // The animated gold rim fades below five samples. The averaged key has
        // no variants of its own, so verify its badges and rematch the catalog.
        bool dimKey = edges >= 2 && edges < 5 && EpicKeyMarks(frame,x,y);
        if (edges < 5 && prior == null && !dimKey) return null;
        if (probe != null) probe.reason = "empty";
        if (!Filled(frame,x,y,106)) return null;
        if (probe != null) probe.reason = "unmatched";
        var features = IconFeatures(frame,x,y,false);
        Product item = null;
        // Recheck the last accepted icon even when the animated rim dims.
        bool sameSlot = prior != null && prior.bounds == new Rectangle(x,y,106,106);
        if (sameSlot && !prior.item.skin)
        {
            foreach (var variant in prior.item.variants)
            {
                float score = 0;
                for (int i=0;i<features.Length;i++) score += features[i]*variant[i];
                if (probe != null) probe.score = Math.Max(probe.score,score);
                if (score > .60f) { item = prior.item; break; }
            }
        }
        if (item == null && (edges >= 5 || dimKey))
        {
            var match = Identify(frame,x,y,features,probe == null ? null : new Action<string>(v => probe.detail = v),
                true, priorIcon: sameSlot && edges >= 5 ? prior.item : null);
            if (!dimKey || (match != null && match.name == KeyLabel)) item = match;
        }
        if (item != null && probe != null) probe.reason = probe.detail.Length == 0 ? "prior" : dimKey ? "key-badges" : "highlight";
        if (item == null) return null;
        int n = item.max == 1
            ? 1 : Amount(frame,x+74,y+77,false);
        n=CheckedCount(item,n);
        return new Entry { slot = dy/112*columns + dx/112 + 1, item = item, count = n,
            bounds = new Rectangle(x,y,106,106) };
    }
    Button endRaid;
    string lastReport;
    bool ending;
    Form ReportWindow(string title, int w, int h)
    {
        var dialog=new BuddyDialog { Text = title, ClientSize = new Size(w,h), BackColor = AtlasInk,
            ForeColor = AtlasPaper, Icon = Icon, Font = AtlasBody, FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterScreen, MaximizeBox = false, MinimizeBox = false,
            TopMost = true, AutoScaleMode = AutoScaleMode.None };
        ThemeFrame(dialog);
        return dialog;
    }
    static Button ReportButton(Form window, string name, int left, int top, int width, bool primary = false)
    {
        var b = new PanelButton { Text = name, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            BackColor = primary ? Gold : Rail, ForeColor = primary ? Surface : Paper };
        b.FlatAppearance.BorderColor = primary ? Gold : Muted;
        b.SetBounds(left,top,width,38);
        window.Controls.Add(b);
        return b;
    }
    Form OutcomeWindow()
    {
        var dialog = ReportWindow(Brand+"  /  End raid",470,204);
        dialog.Controls.Add(new Label { Text = "How did your raid end?", Bounds = new Rectangle(0,20,470,40),
            TextAlign = ContentAlignment.MiddleCenter, Font = UiFont.Pixels(23), ForeColor = Gold });
        dialog.Controls.Add(new Label { Text = "Save your last scan and pause tracking.", Bounds = new Rectangle(0,67,470,28),
            TextAlign = ContentAlignment.MiddleCenter });
        ReportButton(dialog,"Extracted",23,126,140,true).DialogResult = DialogResult.Yes;
        ReportButton(dialog,"Died",175,126,120).DialogResult = DialogResult.No;
        var cancel = ReportButton(dialog,"Cancel",307,126,140);
        cancel.DialogResult = DialogResult.Cancel;
        dialog.CancelButton = cancel;
        dialog.ActiveControl = cancel;
        return dialog;
    }
    Form ReportPreview(Bitmap card,bool rebuilt=false,LootList list=null,int? workingHeight=null)
    {
        var area=Screen.FromControl(this).WorkingArea;
        int available=(workingHeight??area.Height)-156;
        int w=Math.Min(list==null?1100:880,area.Width-40);
        var sheet=list==null?null:new LootSheet(list,w,available);
        int imageWidth=Math.Min(w,Math.Max(16,available-(sheet?.Height??0))*16/9);
        int imageHeight=imageWidth*9/16;
        int h=imageHeight+(sheet?.Height??0);
        var window=ReportWindow(Brand+"  /  Expedition report",w,h+78);
        var picture=new PictureBox { Image=card,SizeMode=PictureBoxSizeMode.Zoom,
            Bounds=new Rectangle((w-imageWidth)/2,0,imageWidth,imageHeight) };
        window.Controls.Add(picture);
        if(sheet!=null){
            sheet.Top=imageHeight;
            window.Controls.Add(sheet);
            window.Shown+=delegate {sheet.Focus();};
        }
        ValueMark tip=null;
        picture.MouseMove+=delegate(object sender,MouseEventArgs e) {
            var hit=ValueMark.Hit(card.Tag as List<ValueMark>,e.Location,imageWidth);
            if(hit!=tip) { tip=hit; picture.Invalidate(); }
        };
        picture.MouseLeave+=delegate { tip=null; picture.Invalidate(); };
        picture.Paint+=delegate(object sender,PaintEventArgs e) { if(tip!=null) tip.Explain(e.Graphics,imageWidth); };
        var note = new Label { Text = list==null ? "Copy the image to share your run." :
            list.Version==0 ? "Older report. Only verified end counts are available." :
            "Picked shows observed gains above your starting inventory.", ForeColor = Muted,
            UseCompatibleTextRendering=true,Bounds = new Rectangle(20,h+9,Math.Max(0,w-484),58), TextAlign = ContentAlignment.MiddleLeft };
        window.Controls.Add(note);
        ReportButton(window,"Copy to share",w-450,h+19,144,true).Click += delegate {
            try
            {
                Clipboard.SetImage(card);
                note.Text = "Copied! Paste with Ctrl + V.";
            }
            catch { note.Text = "Clipboard busy. Try again."; }
        };
        ReportButton(window,"Open folder",w-294,h+19,140).Click += delegate {
            try { FlushPng(); System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"), "\"" + reportFolder + "\""); }
            catch { note.Text = "Could not open folder."; }
        };
        var close = ReportButton(window,"Close",w-142,h+19,118);
        close.DialogResult = DialogResult.Cancel;
        window.CancelButton = close;
        window.AcceptButton = close;
        return window;
    }
    void ShowReport()
    {
        OpenReport(lastReport);
    }
    static bool OldReport(Bitmap image)
    {
        // Pre-RC15 exports have a fixed teal backdrop and bronze lower rule.
        return image.Width==1200 && image.Height==675 &&
            image.GetPixel(0,674).ToArgb()==Color.FromArgb(10,17,20).ToArgb() &&
            image.GetPixel(600,548).ToArgb()==Color.FromArgb(122,104,72).ToArgb();
    }
    Bitmap ReportImage(string path,out bool rebuilt)=>ReportImage(path,out rebuilt,out _);
    Bitmap ReportImage(string path,out bool rebuilt,out LootList list)
    {
        list=null;
        rebuilt=false;
        string id=Path.GetFileNameWithoutExtension(path);
        int index=journal.FindIndex(r=>r.id==id);
        if(index<0 && File.Exists(path)) {
            using(var saved=new Bitmap(path)) return new Bitmap(saved);
        }
        if(index<0) throw new FileNotFoundException("No report or history entry found.",path);
        var prior=EarlierRaids(index);
        ReadNote(prior.FindLast(r=>r.result=="Extracted"));
        ReadNote(journal[index]);
        var run=Expedition.Parse(journal[index].Record());
        run.minutes=journal[index].minutes;
        ReadDetails(run);
        run.note=journal[index].note;
        list=LoadLoot(path,run);
        if(list!=null){
            foreach(var item in list.Items)if(item.Value>0)
                run.finds.Add(new FindValue{name=item.Name,quantity=item.Final,value=item.Value});
            if(run.result=="Died"){run.protectedLoot=list.BoxValue;run.cachedSplit=list.Cached;}
        }else{
            RecoverFinds(run,Path.Combine(Path.GetDirectoryName(reportFolder),"Logs",id+".txt"),out var boxed);
            list=BuildLootList(run,boxed,run.protectedLoot,run.cachedSplit) with {Version=0};
        }
        rebuilt=true;
        var card=RunCard(run,prior);
        // Keep the original finds when the log cannot reconstruct them. Recalculate
        // comparisons from earlier runs only and leave the archived PNG untouched.
        if(run.finds.Count==0 && run.value>run.pouch && lastReport==path)FlushPng();
        if(run.finds.Count==0 && run.value>run.pouch && File.Exists(path)) {
            using(var saved=new Bitmap(path))
            if(saved.Width==1200 && saved.Height==675 && !OldReport(saved))
            using(var g=Graphics.FromImage(card)) {
                var rows=new Rectangle(50,414,508,152);
                g.DrawImage(saved,rows,rows,GraphicsUnit.Pixel);
                if(run.result=="Died" && run.cause==null) {
                    var badge=new Rectangle(351,309,498,52);
                    g.DrawImage(saved,badge,badge,GraphicsUnit.Pixel);
                }
            }
        }
        return card;
    }
    void OpenReport(string path)
    {
        bool rebuilt;
        using (var card=ReportImage(path,out rebuilt,out var list))
        using (var window=ReportPreview(card,rebuilt,list))
            window.ShowDialog();
    }
    void FreezeRun(string file, string result)
    {
        pickups=new PickupPreview();
        hud.pickup=0;
        reported = true;
        lastReport = file;
        DismissPrices();
        ClearPreview();
        hover.Clear();
        gain.Stop();
        hud.message = "Raid ended   ·   " + result;
        hud.Invalidate();
        runState.Text = "Final value   /   " + result;
        endRaid.Text = "View report";
        baseline.Enabled = table.Enabled = false;
        foreach (var field in money) field.ReadOnly = true;
        status.Text = "Report saved. Select New run when you are ready.";
    }
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int key);

    // Keep HUNGER in the foreground. Only the action buttons receive mouse input.
    sealed class RaidReport : Glass
    {
        readonly RaidAction primary=new RaidAction(), secondary=new RaidAction();
        readonly RaidAction dismiss=new RaidAction { Size=new Size(42,42),AccessibleName="Close report",cross=true };
        readonly Timer watch=new Timer { Interval=25 };
        readonly IntPtr game;
        Bitmap image;
        string hint;
        bool escapeDown;
        ValueMark tip;
        public Action<DialogResult> choose;
        public RaidReport(IntPtr foreground)
        {
            game=foreground;
            AutoScaleMode=AutoScaleMode.None;
            primary.MouseClick+=delegate(object sender,MouseEventArgs e) {
                if(e.Button!=MouseButtons.Left || GetForegroundWindow()!=game) return;
                if(image==null) { choose(DialogResult.Yes); return; }
                try { Clipboard.SetImage(image); hint="Copied   ·   Paste with Ctrl + V"; }
                catch { hint="Clipboard busy. Try again."; }
                Invalidate();
            };
            secondary.MouseClick+=delegate(object sender,MouseEventArgs e) {
                if(e.Button!=MouseButtons.Left || GetForegroundWindow()!=game) return;
                if(image==null) choose(DialogResult.No);
                else Close();
            };
            dismiss.MouseClick+=delegate(object sender,MouseEventArgs e) {
                if(e.Button==MouseButtons.Left) Close();
            };
            escapeDown=GetAsyncKeyState((int)Keys.Escape)<0;
            watch.Tick+=delegate {
                bool down=GetAsyncKeyState((int)Keys.Escape)<0;
                if(GetForegroundWindow()!=game || (down && !escapeDown)) { Close(); return; }
                escapeDown=down;
                if(image!=null) {
                    var hit=ValueMark.Hit(image.Tag as List<ValueMark>,PointToClient(Cursor.Position),Width);
                    if(hit!=tip) { tip=hit; Invalidate(); }
                }
            };
        }
        public bool HasCard=>image!=null;
        void SetCard(Bitmap card)
        {
            if(!ReferenceEquals(image,card))image?.Dispose();
            image=card;
            tip=null;
        }
        public void ReplaceCard(Bitmap card)
        {
            SetCard(card);
            hint="Time updated from game";
            Invalidate();
        }
        public void Present(Bitmap card)
        {
            SetCard(card);
            bool report=image!=null;
            var area=Screen.FromHandle(game).Bounds;
            int width=report?Math.Min(1200,Math.Min(area.Width-160,(area.Height-156)*16/9)):504;
            int height=report?width*9/16+66:202;
            Bounds=new Rectangle(area.Left+(area.Width-width)/2,area.Top+(area.Height-height)/2,width,height);
            hint=report?"Esc to close":"Esc to cancel";
            if(!Visible) Show();
            Refresh();
            primary.Size=new Size(160,38);
            secondary.Size=new Size(130,38);
            primary.Place(report?"Copy to share":"Extracted",report?Right-318:Left+101,Bottom-52);
            secondary.Place(report?"Close":"Died",report?Right-146:Left+273,Bottom-52);
            dismiss.Place("Close",Right+6,Top);
            watch.Start();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if(image==null) {
                SlotFrame(g,ClientRectangle,false);
                CardText(g,"How did your raid end?",25,Width/2,42,Gold);
                CardText(g,"Save your last scan and pause tracking.",16,Width/2,80,Paper);
                CardText(g,hint,14,Width/2,112,Muted);
            } else {
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image,0,0,Width,Height-66);
                if(tip!=null) tip.Explain(g,Width);
                using(var brush=new SolidBrush(Surface)) g.FillRectangle(brush,0,Height-66,Width,66);
                JournalText(g,hint,25,Height-33,16,Paper);
                if(Width>=900) CardText(g,"github.com/Wigbolt",16,Width/2,Height-33,Gold);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing) {
                watch.Dispose();
                primary.Dispose();
                secondary.Dispose();
                dismiss.Dispose();
                SetCard(null);
            }
            base.Dispose(disposing);
        }
    }
    RaidReport raidReport;
    [ThreadStatic] static (IntPtr window,uint pid,long expires,bool game) focusCache;
    static bool HungerFocused(IntPtr foreground)
    {
        if(foreground==IntPtr.Zero) return false;
        uint pid;
        GetWindowThreadProcessId(foreground,out pid);
        if(pid==0 || pid==Environment.ProcessId)return false;
        long now=Environment.TickCount64;
        if(focusCache.window==foreground && focusCache.pid==pid && now<focusCache.expires)
            return focusCache.game;
        try {
            using var process=System.Diagnostics.Process.GetProcessById((int)pid);
            bool game=process.ProcessName.StartsWith("Hunger",StringComparison.OrdinalIgnoreCase);
            focusCache=(foreground,pid,now+2000,game);
            return game;
        } catch(ArgumentException) { return false; }
          catch(InvalidOperationException) { return false; }
          catch(System.ComponentModel.Win32Exception) { return false; }
    }
    Bitmap LastOverlayCard()
    {
        bool rebuilt;
        return ReportImage(lastReport,out rebuilt);
    }
    async void ShowRaidOverlay(IntPtr foreground,DialogResult detected=DialogResult.None)
    {
        if(savingRun || (reported && detected!=DialogResult.None))return;
        if(!reported && start==null) {
            hud.message="Open inventory first";
            hud.Invalidate();
            return;
        }
        var ended=DateTime.UtcNow;
        pendingPreview=null;
        if(!reported && detected==DialogResult.No){
            // Save now, but keep the death card unobstructed until the cause is readable.
            try {
                bool failedXp=!checkDeath;
                await FinishRun(detected,ended);
                if(!reported || IsDisposed || closeAfterSave)return;
                pendingPreview=detailRun;
                deathXp=failedXp;
                previewUntil=detailsUntil;
                nextDetails=DateTime.MinValue;
            } catch(Exception ex) {
                if(IsDisposed || Disposing)return;
                WriteLog("AUTO REPORT ERROR "+ex.Message);
                hud.message=reported?"Report saved":"Could not save report";
                hud.Invalidate();
            }
            return;
        }
        var panel=new RaidReport(foreground);
        raidReport=panel;
        ending=true;
        ShowActions(false);
        DismissPrices();
        hover.Clear();
        gain.Stop();
        panel.Disposed+=delegate {
            if(raidReport==panel) {
                if(!reported && !savingRun) {
                    pendingMinutes=confirmedMinutes=-1;
                    ResetDetails(true);
                }
                raidReport=null; ending=savingRun;
            }
        };
        panel.choose=async delegate(DialogResult result) {
            if(reported || savingRun || panel!=raidReport) return;
            if(result!=DialogResult.Yes && result!=DialogResult.No) { panel.Close(); return; }
            try {
                await FinishRun(result,ended);
                if(reported && !closeAfterSave && panel==raidReport)panel.Present(LastOverlayCard());
            } catch(Exception ex) { if(!IsDisposed && !Disposing)OverlayFailure(panel,ex); }
        };
        if(!reported && (detected==DialogResult.Yes || detected==DialogResult.No)) {
            panel.choose(detected);
            return;
        }
        try { panel.Present(reported?LastOverlayCard():null); }
        catch(Exception ex) { OverlayFailure(panel,ex); }
    }
    void OverlayFailure(RaidReport panel,Exception ex)
    {
        panel.Dispose();
        status.Text=(reported?"Report saved, preview failed: ":"Report not saved: ")+ex.Message;
        WriteLog("REPORT ERROR "+status.Text);
        hud.message=reported?"Preview unavailable":"Could not save report";
        hud.Invalidate();
    }
    async void SaveReport()
    {
        if(savingRun)return;
        pendingPreview=null;
        if(raidReport!=null) { raidReport.Close(); return; }
        if (ending) return;
        var foreground=GetForegroundWindow();
        if(HungerFocused(foreground)) { ShowRaidOverlay(foreground); return; }
        ending = true;
        ShowActions(false);
        try
        {
            if (reported) ShowReport();
            else if (start == null)
                MessageBox.Show(this,"Open your full inventory to set a baseline first.","End raid");
            else
            {
                using (var dialog = OutcomeWindow())
                {
                    var ended = DateTime.UtcNow;
                    var choice = dialog.ShowDialog();
                    if (choice != DialogResult.Yes && choice != DialogResult.No) return;
                    await FinishRun(choice,ended);
                }
                if(reported && !IsDisposed && !closeAfterSave)ShowReport();
            }
        }
        catch (Exception ex)
        {
            if(IsDisposed || Disposing)return;
            status.Text = (reported ? "Report saved, preview failed: " : "Report not saved: ") + ex.Message;
            MessageBox.Show(this,status.Text,"Expedition report");
        }
        finally { ending = false; }
    }
    bool savingRun,closeAfterSave;
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        // Keep pumping UI continuations during a normal close. Never veto OS shutdown.
        if(!e.Cancel && savingRun && e.CloseReason==CloseReason.UserClosing)
            e.Cancel=closeAfterSave=true;
    }
    System.Threading.Tasks.Task FinishRun(DialogResult choice, DateTime ended)
    {
        if(savingRun || reported)return System.Threading.Tasks.Task.CompletedTask;
        if(panelWake!=null)WriteLog(panelWake.Summary());
        FlushPanels();
        return SaveConfirmedRun(FinalInventory(choice,ended),choice);
    }
    Expedition FinalInventory(DialogResult choice,DateTime ended)
    {
        var inventory=ReportInventory;
        var run = new Expedition { id = Path.GetFileNameWithoutExtension(logFile),
            result = choice == DialogResult.Yes ? "Extracted" : "Died", value = UseSettled ? settledValue : loot,
            pouch = UseSettled ? settledPouch : PouchGain,
            seconds = ReportCalculations.Elapsed(ended-runStarted),
            partial = EndNote().Length>0 };
        run.finds.AddRange(UseSettled ? settledFinds : netFinds.Values);
        run.map=raidLocation; run.party=party; run.cause=run.result=="Died"?cause:null;
        run.protectedLoot=ProtectedValue(inventory,start,run);
        run.cachedSplit=run.protectedLoot.HasValue && inventory.cachedBox;
        return SnapshotReport(run);
    }

    // The result panel and later blank frames can clear the XP readings before a retry.
    (string id,DialogResult outcome,int party,int minutes) retryResult;
    async System.Threading.Tasks.Task SaveConfirmedRun(Expedition run,DialogResult choice)
    {
        var panel=raidReport;
        bool wasEnding=ending;
        savingRun=ending=true;
        try {
            int minutes=pendingOutcome==choice?confirmedMinutes:-1;
            if(retryResult.id==run.id && retryResult.outcome==choice){
                if(run.party==0)run.party=retryResult.party;
                if(minutes<0)minutes=retryResult.minutes;
            }
            string file=Path.Combine(reportFolder,run.id+".png");
            retryResult=(run.id,choice,run.party,minutes);
            bool added=await PublishRun(run,choice);
            retryResult=default;
            if(IsDisposed || Disposing || run.id!=Path.GetFileNameWithoutExtension(logFile))return;
            party=run.party;
            FreezeRun(file,run.result);
            // Only a bare matching row can be completed. Never replace a report
            // or re-arm history after a downstream export failure.
            bool complete=added || !(File.Exists(file) || File.Exists(LootPath(file)) ||
                File.Exists(TimeFile(reportFolder,run.id)) || File.Exists(Path.ChangeExtension(file,".details")));
            if(complete){
                if(run.partial)WriteLog("VALUE NOTE  "+EndNote());
                ArchiveLoot(run,file);
                SaveDetails(run);
            }
            var rows=await HistoryIO(LoadJournal);
            if(IsDisposed || Disposing || run.id!=Path.GetFileNameWithoutExtension(logFile))return;
            ApplyJournal(rows,complete?run:null);
            if(!complete)return;
            detailRun=run;
            detailsUntil=DateTime.UtcNow.AddMinutes(2);
            WriteLog("REPORT " + run.Record());
            if(minutes>=0){pendingOutcome=choice;confirmedMinutes=minutes;}
            BeginClock(run,choice);
            QueuePng(file,run,EarlierRaids(run));
        } finally {
            savingRun=false;
            ending=wasEnding && panel==raidReport;
            // A failed append leaves this run available for another confirmation.
            if(!reported)closeAfterSave=false;
            else if(closeAfterSave && IsHandleCreated && !IsDisposed && !Disposing)
                BeginInvoke((Action)Close);
        }
    }

    async System.Threading.Tasks.Task TickLive()
    {
        frameProblem=null;
        currentPanel=false;
        visibleSlots.Clear();
        gameWindow=GetForegroundWindow();
        bool focused=HungerFocused(gameWindow);
        UpdateWatch(focused);
        JournalKey(focused);
        if(!focused || (!MarkersPaused && storageWork==null && questLayer?.Visible!=true && storageMarks?.Visible!=true))
            ListenForWheel(false);
        bool freshQuestFrame=true;
        if(focused && WaitForCapture(Environment.TickCount64))return;
        if(!focused || !hud.locked || !automatic.Checked || !Enabled || busy || ending)
            SyncOverlay(focused);
        if(!focused || !hud.locked || !automatic.Checked || !Enabled || busy || ending) resultSequence.Clear();
        if(!focused) {
            ForgetJournal();
            scanner?.Invalidate(false);
            pendingCapacity="";
            cycle.Interrupt();
            returns.ClearReturn();
            queueHits=0;
            InterruptLocation();
            hoverReason="focus-lost";
            DismissPrices();
            candidate="";
            return;
        }
        if(useDxgi && !captureQuarantined && !ending && !busy &&
           automatic.Checked && Enabled && hud.locked && !captureIssues.Checked && recipeBook==null){
            try {
                if(!PrepareDisplay()){SyncOverlay(true);return;}
            }catch(Exception ex){Notice("DISPLAY "+ex.GetType().Name);DismissPrices();return;}
            int epoch=generation;
            var target=gameWindow;
            scanner??=new Scanner();
            wideStart=System.Diagnostics.Stopwatch.GetTimestamp();
            var display=preparedDisplay;
            var mode=HubOnly?CaptureMode.Hub:CaptureMode.Raid;
            var now=DateTime.UtcNow;
            if(LocationDue(now.AddMilliseconds(40)))mode|=CaptureMode.Locate;
            if(arrival!=null)mode|=CaptureMode.Arrival|CaptureMode.Approach|CaptureMode.Loading|CaptureMode.Spawn;
            else if(queueWindow!=0)mode|=CaptureMode.Queue;
            else if(AwaitingSpawn && !(hubPaused && !reported) && now.AddMilliseconds(40)>=nextEntryCheck)
                mode|=cycle.Next(now,advance:false) switch {
                    EntrySignal.Spawn=>CaptureMode.Spawn,
                    EntrySignal.Loading=>CaptureMode.Loading,
                    _=>CaptureMode.Approach
                };
            if(reported && (timedRun!=null || (detailRun!=null && now<=detailsUntil)))mode|=CaptureMode.Report;
            // Prepare just the next scheduled banner. CaptureRegion handles late transitions.
            if(start!=null && !reported && now.AddMilliseconds(40)>=nextResultProbe)
                mode|=checkDeath?CaptureMode.Death:CaptureMode.Extraction;
            var capture=await scanner.ReadWide(epoch,display,mode,Cursor.Position,inContainer);
            wideEnd=System.Diagnostics.Stopwatch.GetTimestamp();
            if(IsDisposed || Disposing)return;
            RecheckScanWindow();
            bool lostFocus=GetForegroundWindow()!=target;
            if(displayDirty || generation!=epoch || busy || ending || !automatic.Checked || !Enabled ||
               !hud.locked || recipeBook!=null || lostFocus || preparedDisplay!=display ||
               Screen.PrimaryScreen.Bounds.Size!=display){
                scanner.Invalidate(displayDirty || Screen.PrimaryScreen.Bounds.Size!=preparedDisplay);
                if(lostFocus){
                    SyncOverlay(false);
                    DismissPrices();
                    candidate="";
                }
                return;
            }
            sample.Wide=true;
            sample.Plan=mode;
            hubPerf.DxgiMs=System.Diagnostics.Stopwatch.GetElapsedTime(wideStart,wideEnd).TotalMilliseconds;
            sample.Opened=scanner.Opened;
            sample.Queue=System.Diagnostics.Stopwatch.GetElapsedTime(wideStart,scanner.WorkerStart).TotalMilliseconds;
            sample.Worker=System.Diagnostics.Stopwatch.GetElapsedTime(scanner.WorkerStart,scanner.WorkerEnd).TotalMilliseconds;
            sample.Resume=System.Diagnostics.Stopwatch.GetElapsedTime(scanner.WorkerEnd,wideEnd).TotalMilliseconds;
            if(scanner.Copies is {Count:>0} completed)
                foreach(var c in completed)
                    gpuTimes.Add(FormattableString.Invariant($"presentQpc={c.Presented} hz={System.Diagnostics.Stopwatch.Frequency} pass={c.Pass} gpuCopyMs={c.Ms:F6}"));
            sample.Device=scanner.Stats;
            sample.DeviceOpen=scanner.DeviceOpenMs;
            if(scanner.Opened)FocusEvent("FOREGROUND CAPTURE STARTED",sample.DeviceOpen);
            sample.Allocation=scanner.AllocationMs;
            sample.CpuStart=scanner.CpuStart;
            sample.CpuEnd=scanner.CpuEnd;
            sample.Acquire=sample.Device.Acquire;
            sample.Map=sample.Device.Map;
            sample.Rows=sample.Device.Rows;
            hubPerf.Source=capture.path;
            hubPerf.Maps=scanner.Maps;
            hubPerf.Bytes=scanner.Bytes;
            if(capture.path=="waiting"){
                keepQuestLoot=true;
                if(dragOffset.HasValue)inventoryOpen=true;
                return;
            }
            if(capture.path=="protected"){DismissPrices();return;}
            if(capture.path.StartsWith("error-"))WriteLog("DXGI fallback "+capture.path);
            freshQuestFrame=FreshQuestFrame(capture.path);
            wideFrame=capture.frame;
        }
        if(reported && detailRun!=null && DateTime.UtcNow<=detailsUntil && automatic.Checked && !busy && Enabled && hud.locked && !preparedDisplay.IsEmpty) {
            try { if(PrepareDisplay()) ProbeDetails(); }
            catch(Exception ex) { Notice("REPORT DETAILS "+ex.Message); }
        }
        if(reported && timedRun!=null) {
            try { CheckLateClock(); }
            catch(Exception ex) { WriteLog("GAME TIME CHECK  "+ex.Message); }
        }
        if(Enabled && !busy && hud.locked && automatic.Checked && GetForegroundWindow()==gameWindow && PreviewDue(DateTime.UtcNow))
            ShowRaidOverlay(gameWindow);
        if (ending) return;
        diagnosticFrame++;
        if (hud.message == "Tracking active" && DateTime.UtcNow > confirmed)
        {
            hud.message = "";
            hud.Invalidate();
        }
        if (!automatic.Checked || !Enabled || busy || !hud.locked || table.IsCurrentCellInEditMode && ContainsFocus)
        {
            DismissPrices();
            return;
        }
        try
        {
            if(wideFrame==null && !PrepareDisplay()) { SyncOverlay(true); return; }
            if(freshQuestFrame)ProbeJournal();
            if(HubOnly)stashEvidence=default;
            if(overlayEnabled && (HubOnly || (!autoStart && start==null)) && TryTrader()){
                stashEvidence=default;
                pulse.Interval=145;
                SyncOverlay(true);
                return;
            }
            if(GetForegroundWindow()!=gameWindow){SyncOverlay(false);return;}
            if(HubOnly) {
                pulse.Interval=145;
                int stashWidth=-1;
                long begin=System.Diagnostics.Stopwatch.GetTimestamp();
                inventoryOpen=wideFrame==null && scale==1 && preparedDisplay.Width==5120 && preparedDisplay.Height==1440 && CanPriceInHub
                    ? ProbeWideHub(out stashWidth) : Probe(88,168);
                if(!inventoryOpen && ProbeStashHover(stashWidth)){
                    if(arrival!=null)ObserveArrival(new(ArrivalKind.Chateau),Environment.TickCount64);
                    AtStash();
                    SyncOverlay(true,true,false);
                    return;
                }
                stashItem=null;
                long afterHubProbe=System.Diagnostics.Stopwatch.GetTimestamp();
                SyncOverlay(true,inventoryOpen,false);
                if(!inventoryOpen){
                    sample.Path="hub-"+hud.style.mode+(hud.Visible?"-visible":"-hidden")+(stashWidth<0?"-separate":"-batched");
                    sample.BeforeCapture=begin;
                    sample.AfterRead=afterHubProbe;
                    sample.Capture=System.Diagnostics.Stopwatch.GetElapsedTime(begin,afterHubProbe).TotalMilliseconds;
                }
                if(AwaitingSpawn && !(hubPaused && !reported)) {
                    if(arrival!=null)ProbeArrival(inventoryOpen);
                    else if(!inventoryOpen)ProbeEntry();
                    else {
                        cycle.Interrupt();
                        compassHits=hubLooks=0;
                        if(locationLabel=="Detecting…")locationLabel="Close Tab to detect";
                        ShowWaitingStatus();
                    }
                }
                ProbeHubHover(inventoryOpen);
                return;
            }
            bool grid = Probe(1098, 674);
            bool full = !grid && Probe(88, 168);
            bool pouch = !grid && (!full || inContainer) && ProbePouch(!full && KnownBagCapacity>=5);
            if (pouch)
                full = false;
            if(RecoverStash(grid || full || pouch || inContainer,Environment.TickCount64)){
                pulse.Interval=145;
                resultSequence.Clear();
                SyncOverlay(true);
                return;
            }
            if(grid || full || pouch) resultSequence.Clear();
            if(inventoryLayer?.Visible==true && (!(grid || full || pouch) || inventoryLayer.Full!=full))
                HideBagPrices();
            if((grid || full) && !recoveredHeader) Calibrate(full);
            hoverReason = full || grid ? "header-lost" : pouch ? "pouch-only" : "no-panel";
            inventoryOpen = full;
            long syncStart=System.Diagnostics.Stopwatch.GetTimestamp(),syncMem=GC.GetAllocatedBytesForCurrentThread();
            bool pendingHud=grid && overlayEnabled && !hud.Visible &&
                DeferGridHud(wideFrame,viewLeft,hud.style.mode,readyForBag || start!=null);
            SyncOverlay(true,full,(grid && !pendingHud) || pouch);
            panelMeter.syncTicks=System.Diagnostics.Stopwatch.GetTimestamp()-syncStart;
            panelMeter.syncBytes=GC.GetAllocatedBytesForCurrentThread()-syncMem;
            if (reported) { pulse.Interval = 145; return; }
            if (!full && !PanelOpen(grid, pouch))
            {
                pulse.Interval = 145;
                EndContainer();
                if(!grid && !pouch) {
                    ProbePickup();
                    long resultStart=System.Diagnostics.Stopwatch.GetTimestamp();
                    ProbeResult();
                    sample.Result=System.Diagnostics.Stopwatch.GetElapsedTime(resultStart).TotalMilliseconds;
                }
                candidate = "";
                return;
            }
            if (!full && !grid && !pouch)
                return;
            timingMode = full ? 12 : 10;
            if(!full){
                // A pouch-only frame or a held view may not reach confirmation.
                prices.CancelPriceCheck();
                pulse.Interval=65;
            }
            if (full)
                EndContainer();
            else
                inContainer = true;
            sample.BeforeCapture=System.Diagnostics.Stopwatch.GetTimestamp();
            if (liveFrame == null)
                liveFrame = CreateCapture();
            var frame = liveFrame;
            frame.Tag=scale==1 && ContainerOffset(preparedDisplay)==0?null:(object)preparedDisplay;
            {
                bool questLeft=overlayEnabled && (hud.Visible || pendingHud) && QuestMarkersActive;
                bool left=captureIssues.Checked || (showPrices.Checked && (hud.Visible || pendingHud)) || questLeft;
                bool key=!containerRead && previousBag!=null && previousBag.Exists(e=>e.item.name=="Bronze Key");
                var version=generation;
                var modeAtRead=hud.style.mode;
                bool diagnostics=captureIssues.Checked,overlayAtRead=overlayEnabled;
                var before=data;
                var pointer=GridCursor;
                void Capture() {
                    using (var g = Graphics.FromImage(frame))
                    {
                        if (full)
                        {
                            if (lastLayout != 12)
                            {
                                g.Clear(Color.Black);
                                lastLayout = 12;
                            }
                            CaptureRegion(g,78,155,1380,1040);
                            CaptureRegion(g,1768,220,116,500);
                            CaptureRegion(g,2344,220,116,628);
                            CaptureRegion(g,1888,972,452,228);
                            CaptureRegion(g,1970,1230,285,55);
                        }
                        else
                        {
                            if (lastLayout != 10)
                            {
                                g.Clear(Color.Black);
                                lastLayout = 10;
                            }
                            if (left)
                                CaptureRegion(g,100,75+ContainerOffset(preparedDisplay),906,1030);
                            else if(key)
                                CaptureRegion(g,456,460+ContainerOffset(preparedDisplay),208,26);
                            CaptureRegion(g,1112,256,900,116);
                            CaptureRegion(g,1112,492,1012,116);
                            CaptureRegion(g,1080,655,1160,785);
                            // Include all three coin icons for the same-frame panel check.
                            CaptureRegion(g,1302,108,328,62);
                        }
                    }
                }
                scanner??=new Scanner();
                long captureStart=System.Diagnostics.Stopwatch.GetTimestamp();
                if(wideFrame!=null && scale==1 && ReferenceEquals(frame,boundFrame)){
                    if(lastLayout!=timingMode)Array.Clear(boundPixels);
                    if(wideFrame.CopyNative(boundPixels,full))lastLayout=timingMode;
                    else Capture();
                }else Capture();
                sample.Capture=System.Diagnostics.Stopwatch.GetElapsedTime(captureStart).TotalMilliseconds;
                var ready=await scanner.Read(frame,full,version,VisiblePriceSlots(full),KnownBagCapacity);
                sample.AfterRead=System.Diagnostics.Stopwatch.GetTimestamp();
                panelMeter.Start(full,sample.AfterRead);
                if(full && panelMeter.scan==1)hud.TraceNext=true;
                panelMeter.Switch(Stage.Validate);
                sample.Read=scanner.ReadMs;
                sample.Path=wideFrame!=null?(full?"inventory":"container"):captureIssues.Checked?"diagnostic":scale!=1?"scaled":"gdi";
                if(IsDisposed || Disposing)return;
                RecheckScanWindow();
                bool lostFocus=GetForegroundWindow()!=gameWindow;
                if(displayDirty || generation!=version || before!=data || busy || ending || reported || !automatic.Checked ||
                    modeAtRead!=hud.style.mode || diagnostics!=captureIssues.Checked || overlayAtRead!=overlayEnabled ||
                    recipeBook!=null || inventoryOpen!=full || (full && ready==null) ||
                    !hud.locked || !Enabled || lostFocus || Screen.PrimaryScreen.Bounds.Size!=preparedDisplay){
                    scanner.Invalidate(displayDirty || Screen.PrimaryScreen.Bounds.Size!=preparedDisplay);
                    inventoryOpen=false;
                    currentPanelMeter=null;
                    panelMeter.Closed();
                    if(lostFocus)SyncOverlay(false);
                    lastLayout=0;
                    candidate="";
                    DismissPrices();
                    return;
                }
                // A moving tooltip can cover the grid between probe and capture.
                // The worker can still verify an exposed bag below a covered heading.
                if (!full && !Header(frame,1098,674))
                {
                    if(!PouchAnchor(frame,1314,139,KnownBagCapacity>=5)) {
                        HideBagPrices();
                        WatchLast(null);
                        prices.ClearAll();
                        WriteLog("PANEL capture lost both anchors");
                        return;
                    }
                    if(grid) PanelOpen(false,true);
                    grid=false;
                }
                if(captureIssues.Checked && GetForegroundWindow()!=gameWindow) return;
                // Keep the first prices in this scan, after the focus and generation guards.
                if(pendingHud && ConfirmGridHud(grid,ready,frame))SyncOverlay(true,false,true);
                currentPanel=captureIssues.Checked && (!full || Header(frame,88,168));
                panelMeter.Switch(Stage.Other);
                using(new Measure(Stage.Pixels))CachePixels(frame);
                if (!full && showPrices.Checked && hud.Visible){
                    long priceBytes=GC.GetAllocatedBytesForCurrentThread();
                    long pricesStart=System.Diagnostics.Stopwatch.GetTimestamp();
                    using(new Measure(Stage.Prices))UpdatePrices(frame);
                    ObserveScrolledRecipe(frame,pointer);
                    cost.Prices=GC.GetAllocatedBytesForCurrentThread()-priceBytes;
                    sample.Prices=System.Diagnostics.Stopwatch.GetElapsedTime(pricesStart).TotalMilliseconds;
                }
                else if(!full && questLeft && ScanQuestLoot)
                    QuestContainerSlots(Inspect(frame,cursor:GridCursor));
                if (full || grid || (ready!=null && (ready.FromPouch
                    ? ContinuesPouch(frame,data,ready.Reading) : RecoveredBag(frame,ready.Reading))))
                {
                    var prev=previous;
                    long liveBytes=GC.GetAllocatedBytesForCurrentThread();
                    long liveStart=System.Diagnostics.Stopwatch.GetTimestamp();
                    bool firstBaseline=start==null && candidate.Length==0;
                    int containerSlots=questLoot.Count;
                    int confirmedSlots=ScanQuestLoot?QuestBagSlots(frame,ready?.Reading,data,GridCursor):containerSlots;
                    ScanDecision decision;
                    using(new Measure(Stage.Live))decision=Live(frame,ready);
                    if(decision is not (ScanDecision.Changed or ScanDecision.Unchanged)){
                        int keep=decision is ScanDecision.Rejected or ScanDecision.Suspect or ScanDecision.Title
                            ?confirmedSlots:containerSlots;
                        questLoot.RemoveRange(keep,questLoot.Count-keep);
                        if(decision==ScanDecision.Reused ||
                            decision==ScanDecision.Covered && questLayer?.Cover.IsEmpty==false)
                            keepQuestLoot=true;
                    }
                    if(inventoryLayer?.Expired==true)HideBagPrices();
                    cost.Live=GC.GetAllocatedBytesForCurrentThread()-liveBytes;
                    sample.Live=System.Diagnostics.Stopwatch.GetElapsedTime(liveStart).TotalMilliseconds;
                    using var cadenceTiming=new Measure(Stage.Cadence);
                    panelMeter.sameReading=prev==previous;
                    bool settled=full && start!=null && prev==previous && !awaitingGain &&
                        hoverGrid=="full accepted" && !retryingTransfer && pendingCapacity=="" &&
                        Control.MouseButtons==MouseButtons.None && pointer==GridCursor;
                    int normal=cadence.Delay(full,settled,pointer);
                    int delay=ConfirmationDelay(normal,full,firstBaseline);
                    if(delay!=normal)resumeInterval=normal;
                    pulse.Interval=delay;
                    if(!full && delay!=normal)
                        priceLog.Add($"qpc={sample.Begin} confirmMs={delay} visibleBefore={prices.shown.Count}");
                    sample.Slowed=full && pulse.Interval==145;
                }
                else {
                    RefreshExposedPrices(frame,data,false);
                    using(new Measure(Stage.Pending))if(IndependentCapture && awaitingGain && VerifyPendingPickup(frame))ConfirmGain();
                    if(hoverEnabled.Checked && hud.Visible && Control.MouseButtons==MouseButtons.None) {
                        var point=GridCursor;
                        var sling=ScrolledSlingHover(frame,point);
                        if(sling!=null) {
                            hoverReason="scrolled sling "+sling.item.name;
                            visibleSlots.Add(sling.bounds);
                            hover.Follow(sling,null,false,point);
                            hoverSample=true;
                        }
                    }
                }
                if(currentPanel)using(new Measure(Stage.Diagnostics))RememberPanel(full,DateTime.UtcNow);
                keepQuestLoot|=hubPerf.Source=="reuse" && ready?.Reading.valid==true;
            }
        }
        catch (Exception ex)
        {
            if(IsDisposed || Disposing)return;
            candidate = "";
            DismissPrices();
            questLoot.Clear();
            hoverReason = "scan-error";
            if(currentPanel) {
                frameProblem="scan-error";
                RememberPanel(timingMode==12,DateTime.UtcNow);
            }
            Notice("AUTO ERROR " + ex.GetType().Name);
            status.Text = "Auto scan paused: " + ex.Message;
        }
        finally { cachedFrame=null; }
    }
    // The pointer can cover the count even with an independently recognized icon.
    // Crossed blades in the stowed section. A scrolled panel is safe for a local
    // price only, never for changing inventory counts or the raid baseline.
    static readonly byte[] slingHeader=Convert.FromBase64String("AcAhAB4G8MGBDzh8AOcDYB8A+ADAB8A+APgNgM8FeDzAgwYc+MDBHhzAwwF4HACHAyA=");
    static Entry ScrolledSlingHover(Bitmap frame,Point cursor)
    {
        if(cursor.X<1116 || cursor.X>=1558 || cursor.Y<740 || cursor.Y>1290) return null;
        int column=(cursor.X-1116)/224,x=1116+224*column;
        if(cursor.X>=x+218) return null;
        int top=0,best=30;
        for(int y=Math.Max(740,cursor.Y-105);y<=Math.Min(cursor.Y,1185);y++) {
            int edge=Edge(frame,x,y,218);
            if(edge>best && HighlightRim(frame,x,y)) { best=edge; top=y; }
        }
        if(top==0 || !MatchesEndText(frame,slingHeader,1098,top-58,20,20,2,false) ||
           !Filled(frame,x,top,218)) return null;
        var item=Match(frame,x,top,true,stowed:true);
        var check=Match(frame,x,top-1,true,stowed:true);
        if(item==null) item=check;
        else if(check!=null && check!=item) return null;
        if(item==null || item.price<=0) return null;
        return new Entry {slot=101+column,item=item,count=1,bounds=new Rectangle(x,top,218,106)};
    }
    // Only the hover display may reuse this quantity. Never modify the scan entry.
    static Entry HoverQuantity(Entry current, Entry prior, Point cursor)
    {
        if(current==null || current.count>0 || current.item==null || prior==null || prior.count<1 ||
           current.item!=prior.item || current.slot!=prior.slot || current.bounds!=prior.bounds ||
           current.slot>=100 || !current.bounds.Contains(cursor)) return current;
        return cursor.X>=current.bounds.Right-48 && cursor.Y>=current.bounds.Bottom-48 ? prior : current;
    }
    // The pointer tip can join the leading digit to stray ink. Retry only
    // the same two-digit stack under the pointer, with its lower strokes intact.
    static bool PointerStack(Bitmap frame,Entry current,Entry prior,Point cursor){
        if(prior==null || prior.count is <10 or >99 || prior.counter==0 ||
            current.item==null || current.item!=prior.item || current.slot!=prior.slot ||
            current.bounds!=prior.bounds || current.count==prior.count || current.bounds.Width!=106 ||
            !current.bounds.Contains(cursor) || ScaledInput(frame))return false;
        int x=current.bounds.X+74,y=current.bounds.Y+77;
        if(cursor.X<x-26 || cursor.X>x+5 || cursor.Y<y-28 || cursor.Y>y+3)return false;
        ulong ink=StackFoot(frame,current.bounds);
        if(System.Numerics.BitOperations.PopCount(ink^prior.counter)>2)return false;
        Span<Point> points=stackalloc Point[26*23];
        int n=0,noise=0;
        for(int i=0;i<26;i++)
            for(int j=0;j<23;j++){
                if(!Ink(frame,x+i,y+j))continue;
                if(i<6 && j<3){noise++;continue;}
                points[n++]=new(x+i,y+j);
            }
        return noise>0 && n>=40 && StackPoints(frame,x,y,points[..n])==prior.count;
    }

    static Entry PointerQuantity(Bitmap frame,Entry current,Entry prior,Point cursor)
    {
        var visual=HoverQuantity(current,prior,cursor);
        // A rendered pointer at the far right can append a false 1 to an intact digit.
        // Reuse only the verified hover value, leaving inventory and valid changes alone.
        if(current!=null && prior!=null && current.item!=null && current.item==prior.item &&
           QuantityRules.IsFiveStack(current.item.name) &&
           current.slot<100 && current.slot==prior.slot && current.bounds==prior.bounds &&
           prior.count>0 && prior.count<10 && current.count==prior.count*10+1 &&
           current.bounds.Contains(cursor) && cursor.X>=current.bounds.Right-12 &&
           cursor.X<current.bounds.Right-6 && cursor.Y>=current.bounds.Bottom-48 &&
           cursor.Y<current.bounds.Bottom-8 && Ink(frame,cursor.X+3,cursor.Y+8))
            return prior;
        return visual;
    }
    void UpdateHover(Bitmap frame, bool full, Point point, Reading old)
    {
        Entry entry = data.slots.Find(e => e.bounds.Contains(point) && e.item != null);
        Entry prior = old == null || old.full != full ? null :
            old.slots.Find(e => e.slot < 100 && e.bounds.Contains(point) && e.item != null);
        // A tooltip can invalidate the grid even after the hovered slot was read.
        prior = hover.Previous(full,point) ?? prior;
        var probe = new HoverProbe();
        if (entry == null)
            entry = HighlightedSlot(frame,full,point,prior,probe);
        else
            probe.reason = "grid";
        if(entry==null && CanProbeTitle(probe)){
            var slot=HoveredSquare(full,point);
            if(!slot.IsEmpty)entry=InspectTitle(frame,slot,slot.X,slot.Y);
            if(entry!=null){
                probe.reason="title";
                RememberTitleLoot(entry,false);
            }
        }
        var visual=PointerQuantity(frame,entry,prior,point);
        if(visual?.item!=null && visual.count<1 && visual.item.max>1 && visual.bounds.Width==106){
            var slot=visual.bounds;
            var verified=ResolveHubHover(frame,slot,slot.X,slot.Y,null,null);
            if(verified?.item==visual.item)visual=verified;
        }
        if(visual!=entry) {
            entry=visual;
            probe.reason=visual.slot==-1?"title-qty":"prior-qty";
        }
        Rectangle bounds = entry != null ? entry.bounds : prior != null ? prior.bounds : Rectangle.Empty;
        if (bounds.IsEmpty && (probe.reason == "outside" || probe.edges < 5))
        {
            hoverReason = "cursor-left";
            return;
        }
        hoverInfo = "cursor="+point.X+","+point.Y+(probe.reason == "grid" ? "" : " rim="+probe.edges+"/7 priorScore="+probe.score.ToString("F3"))+
            " "+probe.detail;
        hoverReason = probe.reason;
        if (entry == null)
        {
            if (probe.reason == "unmatched" && hover.CanHold(prior,point,probe.score))
            {
                hoverReason = "HOLD weak-match";
                hoverSample = true;
            }
            return;
        }
        hoverReason = (entry.count < 1 ? "unreadable-qty" : entry.item.price <= 0 ? "no-price" : probe.reason)
            +" slot="+entry.slot+" "+entry.item.name+" x"+entry.count;
        visibleSlots.Add(entry.bounds);
        hover.Follow(entry,probe.reason=="grid"?prior:null,full,point);
        hoverSample = true;
    }
    static bool CoveredSlotChanged(Reading before,Reading after,Rectangle cover,bool screenSpace=false)
    {
        // Each side of a split inventory has its own screen origin. The
        // floating card can also straddle the gap between the two panels.
        Predicate<Entry> covered=e=>!e.bounds.IsEmpty &&
            (screenSpace?QuestLootBounds(e.bounds):e.bounds).IntersectsWith(cover);
        if(before==null || before.full!=after.full)return after.slots.Exists(covered);
        var a=before.slots.FindAll(covered);
        var b=after.slots.FindAll(covered);
        return a.Count!=b.Count || a.Exists(e=>!b.Exists(n=>n.bounds==e.bounds && n.item==e.item && n.count==e.count));
    }
    // Equipment tooltips can hide the entire icon but leave the bottom of its digits.
    static ulong StackFoot(Bitmap b,Rectangle box){
        ulong mask=0;
        for(int y=88;y<=97;y+=3)
            for(int x=74;x<100;x+=2)
                mask=(mask<<1)|(G(b,box.X+x,box.Y+y)>=150?1UL:0UL);
        return mask;
    }
    static void RestoreCoveredStacks(Bitmap frame,Reading before,Reading after){
        if(!after.valid || before.full!=after.full || before.capacity!=after.capacity)return;
        foreach(var old in before.slots){
            if(old.counter==0 || old.count<2 || old.slot>=100 || old.item==null ||
               after.slots.Exists(e=>e.slot==old.slot))continue;
            var box=old.bounds;
            ulong ink=StackFoot(frame,box);
            int shared=System.Numerics.BitOperations.PopCount(ink & old.counter);
            if(ink==0 || EmptyCorners(frame,box.X,box.Y,106))continue;
            // Similar lower strokes can hide a changed count (e.g. 4 vs 14).
            // A readable counter must agree before the old stack can return.
            // Two exposed lower strokes alone can be misread as 11.
            bool top=false;
            for(int y=81;y<=85 && !top;y+=2)
                for(int x=85;x<100 && !top;x++)top=Ink(frame,box.X+x,box.Y+y);
            int count=top?RaidAmount(frame,old.item,box.X+74,box.Y+77):-1;
            if(count>0 && count!=old.count)continue;
            if(shared<4 || shared*3<2*System.Numerics.BitOperations.PopCount(ink|old.counter)){
                // Allow one pixel of grid drift only with matching OCR and an exact footprint.
                if(count!=old.count)continue;
                bool aligned=false;
                for(int dy=-1;dy<=1 && !aligned;dy++)
                    for(int dx=-1;dx<=1 && !aligned;dx++)
                        aligned=StackFoot(frame,new Rectangle(box.X+dx,box.Y+dy,106,106))==old.counter;
                if(!aligned)continue;
            }
            // Do not infer a duplicate when the same stack has moved or merged.
            if(after.slots.Exists(e=>e.item==old.item && !before.slots.Exists(p=>
                p.slot==e.slot && p.item==e.item && p.count>=e.count)))continue;
            int at=after.slots.FindIndex(e=>e.slot>old.slot);
            after.slots.Insert(at<0?after.slots.Count:at,new Entry{slot=old.slot,item=old.item,
                bounds=box,count=old.count,counter=old.counter});
        }
    }
    int unreadableFrames;
    static void RestoreCoveredPlate(Bitmap frame,Reading before,Reading after)
    {
        var box=after.slots.Find(e=>e.slot==100);
        if(box==null || !after.lockboxVisible || box.bounds.Width!=106)return;
        var prior=before.slots.Find(e=>e.slot==100 && e.item?.name=="Cloth Armour Plate" && e.count>0);
        if(prior==null || (box.item!=null && box.item!=prior.item))return;
        int x=box.bounds.X,y=box.bounds.Y;
        if(!HighlightRim(frame,x,y) || EmptyCorners(frame,x,y,106))return;
        if(box.count>0 && (box.item!=null || box.count!=prior.count))return;
        var features=IconFeatures(frame,x,y,false);
        var match=Identify(frame,x,y,features,highlighted:true,priorIcon:prior.item,lockbox:true);
        if(match!=prior.item)return;
        box.item=match;
        if(box.count<1)box.count=prior.count;
    }
    bool retryingTransfer;
    bool RetryTransfer(Reading before,Reading after)
    {
        // During drag-and-drop the destination can render one scan late.
        // Never block a persistent removal, even if the slot stays unreadable.
        if(retryingTransfer) { retryingTransfer=false; return false; }
        if(before==null || before.full!=after.full) return false;
        foreach(var old in before.equipped) {
            if(after.equipped.Exists(e=>e.slot==old.slot)) continue;
            if(old.slot>=2 && old.slot<6 && before.lockboxVisible && after.lockboxVisible &&
               !after.slots.Exists(e=>e.slot==100) && OutsideCount(after,old.item)<OutsideCount(before,old.item))
                return retryingTransfer=true;
            bool swapped=ReliableOutside(before,old.item) && ReliableOutside(after,old.item) && CountBag(after,old.item)>CountBag(before,old.item);
            if((after.unreadGear & (1<<old.slot))!=0 || (swapped &&
                before.slots.Exists(e=>e.slot<100 && ReliableOutside(before,e.item) && ReliableOutside(after,e.item) && CountBag(after,e.item)<CountBag(before,e.item))))
                return retryingTransfer=true;
        }
        if(before.lockboxVisible && after.lockboxVisible && before.slots.Exists(e=>e.slot==100 && e.item!=null)
           && after.slots.Exists(e=>e.slot==100 && e.item==null) && after.slots.Exists(e=>e.slot<100 && e.item==null))
            return retryingTransfer=true;
        return false;
    }
    bool RetryBagIcon(Reading before, Reading after)
    {
        // One occupied slot lost its identity while everything else in the
        // bag stayed put. Bound retries even when the quantity flickers.
        if(before!=null && before.full==after.full && before.capacity==after.capacity &&
           before.coins[0]==after.coins[0] && before.coins[1]==after.coins[1] &&
           before.coins[2]==after.coins[2]) {
            int missingIcons=0, remaining=0;
            foreach(var e in before.slots) if(e.slot<100) remaining++;
            foreach(var e in after.slots) {
                if(e.slot>=100) continue;
                var prior=before.slots.Find(p=>p.slot==e.slot);
                if(prior==null) { missingIcons=-1; break; }
                remaining--;
                if(e.item==null && prior.item!=null) missingIcons++;
                else if(e.item!=prior.item || e.count!=prior.count) { missingIcons=-1; break; }
            }
            if(remaining==0 && missingIcons==1 && unreadableFrames<6) {
                unreadableFrames++;
                return true;
            }
        }
        unreadableFrames=0;
        return false;
    }
    static bool SuspiciousStackDrop(Reading old,Reading current)
    {
        // Opening/fading panels can lose several leading digits for one scan.
        // Confirm a missing leading digit too. Normal single uses stay immediate.
        Product first=null;
        foreach(var slot in current.slots) {
            if(slot.slot>=100 || slot.item==null || slot.count<1) continue;
            var before=old.slots.Find(e=>e.slot==slot.slot && e.item==slot.item);
            if(before==null || before.count<=slot.count) continue;
            if(before.count>=10 && slot.count<10 && before.count%10==slot.count) return true;
            if(first!=null && first!=slot.item) return true;
            first=slot.item;
        }
        return false;
    }
    long? pouchCandidate;
    bool ObserveStartingCash(Reading r){
        var c=r.coins;
        long? amount=c[0] is >=0 and <=9999 && c[1] is >=0 and <=99 && c[2] is >=0 and <=99
            ? (100L*c[0]+c[1])*100+c[2] : null;
        bool matched=amount.HasValue && pouchCandidate==amount;
        pouchCandidate=amount;
        if(matched && waitingPouch && start!=null){
            savedCash=initialCash=amount.Value;
            waitingPouch=false;
            gainCash=0;
            WriteLog("POUCH BASELINE  Confirmed "+initialCash+"c. Earlier change unknown.");
        }
        return matched;
    }
    Reading firstBag;
    string firstBagLabel;
    // A transfer can reorder the whole bag. Match the old stacks one-to-one
    // and only preserve the earlier baseline for a distinct new stack.
    static bool EarlyTransfer(Reading before,Reading after)
    {
        if(before==null || before.capacity!=after.capacity || after.slots.Count<=before.slots.Count ||
           before.gearPartial || after.gearPartial || before.equipped.Count!=after.equipped.Count ||
           !before.coins.AsSpan().SequenceEqual(after.coins) || Array.Exists(before.coins,n=>n<0) ||
           after.slots.Exists(e=>e.item==null || e.count<1))return false;
        foreach(var e in before.equipped)
            if(!after.equipped.Exists(a=>a.slot==e.slot && a.item==e.item && a.count==e.count))return false;
        var extra=new List<Entry>(after.slots);
        foreach(var e in before.slots){
            int index=extra.FindIndex(a=>a.item==e.item && a.count==e.count);
            if(index<0)return false;
            extra.RemoveAt(index);
        }
        // A missing leading digit must never look like another stack.
        return !extra.Exists(e=>before.slots.Exists(a=>a.item==e.item));
    }
    // A gear tooltip can hide several adjacent top borders while every bottom
    // border still passes Row(). Empty slots retain the same rim as filled ones.
    static bool GearCoversBag(Bitmap frame,int capacity){
        int dark=0,clear=0;
        for(int i=0;i<Math.Min(10,capacity);i++){
            int bright=0;
            for(int x=1116+i*112+10,end=x+90;x<end;x+=10){
                if(G(frame,x,731)>45 || G(frame,x,730)>45 || G(frame,x,732)>45){
                    if(++bright==3)break;
                }
            }
            if(bright==3)clear++;
            else if(bright==0){
                int left=1116+i*112;
                // A card anchored to the item row starts at y=715. Only
                // reject a dark band that continues up into the gap above.
                if(G(frame,left+15,705)<48 && G(frame,left+87,705)<48)dark++;
            }
            if(dark>=2 && clear>0)return true;
        }
        return false;
    }
    int KnownBagCapacity=>start!=null && containerRead ? acceptedCapacity : 0;
    // A card can cover just the heading, or extend down into the first slots.
    // Require both edges of every expected slot before reading past a missing heading.
    static bool ExposedBag(Bitmap frame,int capacity){
        if(capacity is <5 or >50 || !PouchAnchor(frame,1314,139,true))return false;
        for(int i=0;i<capacity;i++)
            if(!StorageScan.StorageRims(frame,1116+i%10*112,731+i/10*112))return false;
        return true;
    }
    // A tooltip can leave between a pouch-only probe and the actual capture.
    // The worker saw the header. Require the same exposed, continuing bag
    // as for a hidden header; Live still owns cover checks and confirmation.
    bool RecoveredBag(Bitmap frame,Reading next){
        int capacity=KnownBagCapacity;
        return capacity>=5 && next is {valid:true,full:false} && next.capacity==capacity &&
            data is {full:false,ambiguous:false,provisional:false} && pendingTitleLoot==null &&
            Array.IndexOf(next.coins,-1)<0 && ContinuesBag(data,next) &&
            !next.slots.Exists(e=>sharedArt.ContainsKey(e.item)) &&
            Header(frame,1098,674) && ExposedBag(frame,capacity) && ContainerStartGrid(frame,next);
    }
    bool ContinuesPouch(Bitmap frame,Reading prior,Reading next){
        if(ContinuesBag(prior,next))return true;
        // A pickup can paint its count before its icon. The next frame may have
        // all the slot rims but a covered heading. Live resolves titles later.
        if(pendingTitleLoot!=null || pressedDocument!=null ||
           prior is not {valid:true,full:false,ambiguous:false,provisional:false} ||
           next is not {valid:true,full:false,ambiguous:false,provisional:false} ||
           prior.capacity!=next.capacity || next.slots.Count!=prior.slots.Count+1 ||
           Array.IndexOf(next.coins,-1)>=0 || !prior.coins.AsSpan().SequenceEqual(next.coins))return false;
        Entry recipe=null;
        int at=0,last=0;
        bool added=false;
        foreach(var cell in next.slots){
            if(cell.count<1 || cell.slot<=last || cell.slot>next.capacity || at==prior.slots.Count)return false;
            last=cell.slot;
            var old=prior.slots[at];
            // The one additional stack must fill a hole between retained slots.
            if(cell.slot!=old.slot){
                if(added || at==0 || cell.slot>old.slot || cell.item==null || sharedArt.ContainsKey(cell.item))return false;
                added=true;
                continue;
            }
            at++;
            if(cell.item==null){
                if(recipe!=null || cell.count!=1 || old is not {item:{max:1},count:1,sharedIcon:not null} ||
                   old.bounds!=cell.bounds || !old.item.name.Contains(" Recipe - ") ||
                   !sharedArt.TryGetValue(old.item,out var family) || family!=old.sharedIcon)return false;
                recipe=old;
            }else if(old.item!=cell.item || old.count!=cell.count || sharedArt.ContainsKey(cell.item))return false;
        }
        // Check the family without naming the item or confirming the gain.
        return recipe!=null && added &&
            TitleFamily(frame,recipe.bounds.X,recipe.bounds.Y)==recipe.sharedIcon;
    }
    static bool ContinuesBag(Reading prior,Reading next){
        if(prior==null || !prior.valid || prior.capacity!=next.capacity ||
           !prior.coins.AsSpan().SequenceEqual(next.coins))return false;
        // Auto-sort can insert a pickup before the old stacks. Match each previous
        // stack once in order, even if its slot shifted. Never infer a missing item.
        int at=0;
        foreach(var cell in next.slots){
            if(cell.item==null || cell.count<1)return false;
            if(at>=prior.slots.Count || prior.slots[at].slot>=100)continue;
            var old=prior.slots[at];
            if(old.item?.name==cell.item.name && old.count>0 && cell.count>=old.count)at++;
        }
        return at==prior.slots.Count || prior.slots[at].slot>=100;
    }
    static bool ContainerStartGrid(Bitmap frame,Reading r)
    {
        if(!r.valid || r.full || r.capacity<5 || r.capacity>50)return false;
        // The stowed weapons header must follow the last bag row. A tooltip
        // can hide whole rows or truncate a row before another visible slot.
        int rows=(r.capacity+9)/10,top=795+112*rows;
        if(top+40>frame.Height || !MatchesEndText(frame,slingHeader,1098,top,20,20,2,false))return false;
        for(int i=r.capacity+1;i<rows*10;i++)
            if(Edge(frame,1116+112*(i%10),731+112*(rows-1),106)>=24)return false;
        return true;
    }
    readonly System.Text.StringBuilder signatureBuffer=new(512);
    // A pointer update and a timeout can both return the last DXGI surface.
    // Keep painting from that surface without advancing observation counters.
    bool IndependentCapture=>hubPerf.Source is not ("reuse" or "waiting" or "protected");
    enum ScanDecision { NoPanel, Reused, OpeningGrid, Covered, Rejected, Title, Suspect, Transfer, Candidate, Unchanged, Changed }
    ScanDecision Live(Bitmap frame,PanelResult ready=null)
    {
        bool full = ready?.FromPouch!=true && Header(frame, 88, 168);
        if(!IndependentCapture){
            if(hubPerf.Source=="reuse" && ReferenceEquals(frame,liveFrame) && data?.full==full){
                hoverSample=hoverEnabled.Checked && hover.Active && hover.ActiveSlot.Contains(GridCursor);
                RefreshExposedPrices(frame,data,full,hoverSample?hover.Previous(full,GridCursor):null);
            }
            return ScanDecision.Reused;
        }
        if (!full && ready?.FromPouch!=true && !Header(frame, 1098, 674))
        {
            candidate = "";
            return ScanDecision.NoPanel;
        }
        bool openingBag=!full && start==null;
        Reading old = data;
        if(full && start!=null && ReferenceEquals(frame,liveFrame) && Control.MouseButtons==MouseButtons.Left &&
           !hover.ActiveSlot.IsEmpty)
            BeginBoxDrag(old,hover.ActiveSlot,hover.ActiveItem,Environment.TickCount64);
        if(!full && start!=null && ReferenceEquals(frame,liveFrame) && Control.MouseButtons!=MouseButtons.None &&
           (hover.Active || pressedDocument!=null)){
            var cursor=GridCursor;
            if(hover.Active || !pressedDocument.bounds.Contains(cursor))
                RememberDocumentPress(old,hover.Previous(false,cursor),cursor,Environment.TickCount64);
        }
        // Desktop capture includes our hover label. Check its position before Follow moves it.
        Rectangle cover=Rectangle.Empty;
        if(ReferenceEquals(frame,liveFrame) && hover.Visible) {
            var offset=new Size(PanelOrigin(hover.ActiveSlot.Left)+gridOffset.X,gridOffset.Y);
            cover.Location=GridPoint(hover.Location-offset,scale);
            cover.Size=new Size((int)Math.Ceiling(hover.Width/scale)+1,(int)Math.Ceiling(hover.Height/scale)+1);
        }
        string label;
        if(ready!=null && ready.Full==full){data=ready.Reading;label=ready.Label;}
        else label=ReadPanel(frame,full?12:10,out data,VisiblePriceSlots(full));
        if(!full && data.valid && GearCoversBag(frame,data.capacity)){
            // Keep the normal rejected-frame hover path, including F7.
            data.valid=false;
            label="Covered container inventory";
        }
        // Validate the player's right-hand grid before Accept can commit a capacity.
        if(openingBag && !ContainerStartGrid(frame,data)){
            candidate="";
            data=old;
            return ScanDecision.OpeningGrid;
        }
        if(old!=null && start!=null){
            if(full && old.full && data.valid && ReferenceEquals(frame,liveFrame) &&
                Control.MouseButtons==MouseButtons.None){
                var cursor=GridCursor;
                var cell=data.slots.Find(e=>e.bounds.Contains(cursor));
                if(cell!=null){
                    var prior=old.slots.Find(e=>e.slot==cell.slot);
                    if(PointerStack(frame,cell,prior,cursor)){
                        cell.count=prior.count;
                        cell.counter=StackFoot(frame,cell.bounds);
                    }
                }
            }
            RestoreCoveredStacks(frame,old,data);
            if(full){
                RestoreCoveredPlate(frame,old,data);
                RecheckStowedClub(frame,old,data);
            }
        }
        bool gearRead=!full && data.valid && acceptedCapacity>0 && data.capacity>acceptedCapacity;
        if(gearRead)using(new Measure(Stage.Gear))ReadGear(frame,data,old);
        string expansion=gearRead ? BagExpansion(old,data,frame) : null;
        if(!data.valid || data.capacity<5) pendingCapacity="";
        bool rejected = (data.valid && data.capacity < acceptedCapacity &&
            (data.capacity < 5 || TooltipTruncatesBag(frame,data))) || !Accept(data,expansion);
        hoverGrid = (full ? "full" : "container") + (rejected ? " rejected="+label.Split('\n')[0] : " accepted");
        hoverReason = !hoverEnabled.Checked ? "disabled" : !hud.Visible ? "hud-hidden" : "mouse-button";
        // Hover can supply a name. Only an accepted inventory can supply ownership.
        if (ReferenceEquals(frame,liveFrame) && hoverEnabled.Checked && hud.Visible &&
            Control.MouseButtons == MouseButtons.None)
            using(new Measure(Stage.Hover))UpdateHover(frame,full,GridCursor,old);
        // A held ownership scan must still refresh the independently verified
        // price cells. Expiring the entire layer interrupts capture and hover.
        void HoldReading(){
            data=old;
            if(ReferenceEquals(frame,liveFrame))
                RefreshExposedPrices(frame,old,full,hoverSample?hover.Previous(full,GridCursor):null);
        }
        var card=questLayer?.Cover??Rectangle.Empty;
        // The highlight can make two similar icons indistinguishable. Wait
        // for an unobstructed read instead of booking a loss or guessing a name.
        if(!rejected && start!=null && ReferenceEquals(frame,liveFrame) &&
            Control.MouseButtons==MouseButtons.None && ObscuredBagIcon(frame,old,data,GridCursor)){
            HoldReading();
            candidate="";
            return ScanDecision.Suspect;
        }
        if((!cover.IsEmpty && CoveredSlotChanged(old,data,cover)) ||
           (!card.IsEmpty && ReferenceEquals(frame,liveFrame) && CoveredSlotChanged(old,data,card,screenSpace:true))) {
            HoldReading();
            candidate="";
            return ScanDecision.Covered;
        }
        if (rejected)
            Notice("REJECTED  " + label + " | previous capacity=" + acceptedCapacity +
                   " | coins=" + String.Join(",", data.coins));
        if (rejected)
        {
            HoldReading();
            candidate = "";
            return ScanDecision.Rejected;
        }
        if (ReferenceEquals(frame, liveFrame))
        {
            int columns = full ? 12 : 10;
            for (int i = 0; i < data.capacity; i++)
                visibleSlots.Add(new Rectangle((full ? 107 : 1116) + i % columns * 112,
                                               (full ? 224 : 731) + i / columns * 112, 106, 106));
            foreach (var e in data.slots)
            {
                if (e.bounds.IsEmpty)
                    continue;
                if (e.slot >= 100)
                    visibleSlots.Add(e.bounds);
                if (captureIssues.Checked && (e.item == null || e.count < 1))
                    Diagnose(e.bounds, "slot-" + e.slot, e.item == null ? "unknown" : "quantity " + e.item.name);
            }
            for (int i = 0; i < 3; i++)
            {
                var coin=new Rectangle(data.cx + 107 * i, data.cy, 47, 29);
                visibleSlots.Add(coin);
                if (captureIssues.Checked && data.coins[i] < 0)
                    Diagnose(coin, "coin-" + i, "unreadable");
            }
            for(int i=0;i<15;i++) visibleSlots.Add(GearBounds(full,i));
        }
        bool usedTitle;
        using(new Measure(Stage.Resolve))usedTitle=ResolveTitleLoot(frame,old,data);
        CheckScrolledRecipe(frame,old,data);
        if(start!=null && RetryTitleReplacement(old,data)){
            HoldReading();
            Notice("HOLD  Checking title replacement");
            return ScanDecision.Title;
        }
        bool retryIcon=start!=null && RetryBagIcon(old,data);
        var parts=signatureBuffer.Clear().Append(label);
        int oldBagCount=0;
        if(old!=null)foreach(var entry in old.slots)if(entry.slot<100)oldBagCount++;
        foreach(var slot in data.slots)
            parts.Append('|').Append(slot.slot).Append(':').Append(slot.item?.name??"?").Append(':').Append(slot.count);
        string beforeSections=parts.Equals(lastAcceptedRaw.AsSpan())?lastAcceptedRaw:parts.ToString();
        if (start != null && old != null &&
            (data.slots.Exists(q => q.item == null || q.count < 1) ||
             data.slots.Count < oldBagCount ||
             SuspiciousStackDrop(old,data)) &&
            (retryIcon || (suspect != beforeSections && lastAcceptedRaw != beforeSections)))
        {
            suspect = beforeSections;
            HoldReading();
            Notice("HOLD  Waiting for repeat scan: " + label);
            return ScanDecision.Suspect;
        }
        suspect = "";
        lastAcceptedRaw = beforeSections;
        if(!gearRead)using(new Measure(Stage.Gear))ReadGear(frame,data,start==null?null:old,ready?.Full==full?ready.Gear:null);
        bool retryTransfer;
        using(new Measure(Stage.Transfer))retryTransfer=start!=null && RetryTransfer(old,data);
        if(retryTransfer) {
            HoldReading();
            Notice("HOLD  Checking equipment or lockbox transfer");
            return ScanDecision.Transfer;
        }
        using(new Measure(Stage.Sections)){
            ObserveContainerSling(frame,data);
            Sections(data,!full && !containerRead && ReferenceEquals(frame,liveFrame)?frame:null);
        }
        string signature,baseSignature;
        using(new Measure(Stage.Signature)){
        parts.Clear().Append(label).Append(':').AppendJoin(",",data.coins);
        int tailStart=parts.Length;
        foreach(var e in data.slots)
            parts.Append('|').Append(e.slot).Append(':').Append(e.item?.name??"?").Append(':').Append(e.count);
        parts.Append("|gear:").Append(data.unreadGear);
        foreach(var e in data.equipped)
            parts.Append('|').Append(GearLabel(e.slot)).Append(e.bounds.IsEmpty?"*":"").Append(':').Append(e.item.name).Append(':').Append(e.count);
        baseSignature=null;
        if(start==null){
            string tail=parts.ToString(tailStart,parts.Length-tailStart);
            baseSignature=openingBag?data.capacity+":"+tail:label+tail;
        }
        parts.Append("|provisional=").Append(data.provisional).Append("|ambiguous=").Append(data.ambiguous)
             .Append("|cached=").Append(data.cachedSling).Append(',').Append(data.cachedBox);
        signature=parts.Equals(previous.AsSpan())?previous:parts.ToString();
        }
        if(start==null && candidate.Length==0)pouchCandidate=null;
        bool stablePouch=(start==null || waitingPouch) && ObserveStartingCash(data);
        if(openingBag && candidate.Length>0 && EarlyTransfer(firstBag,data)){
            var current=data;
            data=firstBag;
            origin="AUTO";
            Display(firstBagLabel);
            SetBase(true);
            data=current;
        }
        if (start == null && candidate != baseSignature)
        {
            WriteLog("CANDIDATE  " + signature);
            candidate = baseSignature;
            firstBag=openingBag?data:null;
            firstBagLabel=label;
            if(openingBag)acceptedCapacity=0;
            data = old;
            return ScanDecision.Candidate;
        }
        if(!full && !awaitingGain && preview==null && signature==previous && Control.MouseButtons==MouseButtons.None)
            possibleFinal=false;
        if (hud.pending)
        {
            WriteLog("PENDING CLEARED  verified inventory reading");
            hud.pending = false;
            hud.Invalidate();
        }
        if(ReferenceEquals(frame,liveFrame))ShowBagPrices(frame,data);
        if (signature == previous)
        {
            if(usedTitle)pendingTitleLoot=null;
            if(pouchKnown && hud.pickup>0) { pickups.Pouch(0,DateTime.UtcNow); SyncPickup(); }
            if (awaitingGain || preview != null)
                using(new Measure(Stage.Gain))ConfirmGain();
            containerRead = !full;
            data = old;
            return ScanDecision.Unchanged;
        }
        if (!full && containerRead)
            changedInContainer = true;
        containerRead = !full;
        previous = signature;
        if(usedTitle)pendingTitleLoot=null;
        using(new Measure(Stage.Snapshot))TakeSnapshot(frame);
        save.Enabled = true;
        origin = "AUTO";
        pendingInventory=start!=null;
        Display(label);
        awaitingGain = pendingInventory;
        if (start == null && (valid || openingBag))
            SetBase(openingBag,stablePouch);
        else if (start == null)
        {
            hud.message = "Review scan in tracker";
            hud.Invalidate();
        }
        return ScanDecision.Changed;
    }
    readonly CheckBox captureIssues = new PanelCheck { Text = "Save issue screenshots locally", Checked = false };
    readonly List<Rectangle> visibleSlots = new List<Rectangle>();
    readonly Dictionary<string, int> lastIssue = new Dictionary<string, int>();
    readonly HashSet<string> savedIssues = new HashSet<string>();
    int diagnosticFrame, autoCrops;
    bool captureFailed;
    string IssueFolder
    {
        get { return Path.Combine(Path.GetDirectoryName(logFile), Path.GetFileNameWithoutExtension(logFile)); }
    }
    void ObserveContainer(Rectangle region, string reason)
    {
        if (reason == null)
            visibleSlots.Add(region);
        else if(captureIssues.Checked)
            Diagnose(region, "container", reason);
    }
    string SlotDetails(Rectangle region)
    {
        if(liveFrame==null || !new Rectangle(Point.Empty,liveFrame.Size).Contains(region)) return "outside capture";
        int x=region.X,y=region.Y;
        if(region.Width==47) return "coin="+Amount(liveFrame,x,y,true);
        bool wide=region.Width==218;
        string info="";
        var match=Identify(liveFrame,x,y,IconFeatures(liveFrame,x,y,wide),
            value=>info=value,wide:wide,container:timingMode==10 && x<1006);
        return info+" accepted="+(match==null?"unknown":match.name)+" edge="+Edge(liveFrame,x,y,region.Width)+
            (wide?"":" counterRead="+Amount(liveFrame,x+74,y+77,false));
    }
    bool deferredMark;
    void MarkIssue()
    {
        if(scanning){deferredMark=true;return;}
        var cursor=GridCursor;
        bool active=timingMode>0 && gameWindow!=IntPtr.Zero && GetForegroundWindow()==gameWindow;
        var region=active?visibleSlots.Find(r=>r.Contains(cursor)):Rectangle.Empty;
        string info="MARK  HUD="+hud.value+"c display="+preparedDisplay+" scale="+scale+
            " mode="+(active?(timingMode==12?"inventory":"container"):"idle")+" frame="+diagnosticFrame;
        if(!region.IsEmpty) {
            info+=" cursor="+cursor+" slot="+region+" "+SlotDetails(region);
            if(captureIssues.Checked && currentPanel) Diagnose(region,"marked","manual",true);
        } else info+=" no visible slot";
        if(captureIssues.Checked) {
            if(active && currentPanel) RememberPanel(timingMode==12,DateTime.UtcNow,true);
            SaveRecent();
        }
        WriteLog(info+" crops="+captureIssues.Checked+" hover="+hoverReason);
    }
    void Diagnose(Rectangle region, string area, string reason, bool manual = false)
    {
        if (!captureIssues.Checked || liveFrame == null || captureFailed || savedIssues.Count >= 100 ||
            !new Rectangle(Point.Empty, liveFrame.Size).Contains(region))
            return;
        try
        {
            string key = area + "-" + region.X + "-" + region.Y + "-" + region.Width + "-" + reason;
            if (!manual)
            {
                int previousFrame;
                lastIssue.TryGetValue(key, out previousFrame);
                lastIssue[key] = diagnosticFrame;
                if (previousFrame == 0 || previousFrame != diagnosticFrame - 1)
                    return;
                // Repeated failures with the same coarse brightness pattern need only one sample.
                ulong pattern = 0;
                for (int j = 1; j <= 8; j++)
                    for (int i = 1; i <= 8; i++)
                        pattern = (pattern << 1) | (G(liveFrame, region.X + i * region.Width / 9,
                            region.Y + j * region.Height / 9) > 85 ? 1UL : 0UL);
                key += "-" + pattern;
                if (savedIssues.Contains(key) || autoCrops >= 90)
                    return;
            }
            else
                key += "-" + savedIssues.Count;
            if(!manual) frameProblem=area+" "+reason;
            string detail = " frame="+diagnosticFrame+" "+SlotDetails(region);
            Directory.CreateDirectory(IssueFolder);
            string file = String.Format("{0:D3}-{1}-{2}-{3}.png", savedIssues.Count + 1, area, region.X, region.Y);
            using (var crop = liveFrame.Clone(region, liveFrame.PixelFormat))
                crop.Save(Path.Combine(IssueFolder, file), System.Drawing.Imaging.ImageFormat.Png);
            savedIssues.Add(key);
            IndexUnknown(detail,file,timingMode==10 && region.X<1006);
            if (!manual)
                autoCrops++;
            WriteLog("DIAGNOSTIC " + file + " " + reason + detail);
        }
        catch (Exception ex)
        {
            captureFailed = true;
            WriteLog("DIAGNOSTIC paused " + ex.GetType().Name);
            status.Text = "Could not save diagnostics. Tracking continues.";
        }
    }
    string logFile;
    Label logLabel;
    Dictionary<string, int> observed;
    long priorCash, priorLoot;
    string origin = "EDIT";
    string lastNotice = "";
    void Notice(string reason)
    {
        if (reason != lastNotice)
            WriteLog(reason);
        lastNotice = reason;
    }
    void ResetRun()
    {
        if (ending) return;
        if (!reported && start != null)
        {
            ending = true;
            try
            {
                using (var confirm = ReportWindow("New run", 430, 150))
                {
                    confirm.Controls.Add(new Label { Text = "Discard this raid without saving a report?",
                        Bounds = new Rectangle(12,18,406,46), TextAlign = ContentAlignment.MiddleCenter });
                    ReportButton(confirm,"Discard raid",64,86,145).DialogResult = DialogResult.Yes;
                    var cancel = ReportButton(confirm,"Cancel",220,86,145,true);
                    cancel.DialogResult = DialogResult.Cancel;
                    confirm.CancelButton = cancel;
                    confirm.ActiveControl = cancel;
                    if (confirm.ShowDialog() != DialogResult.Yes) return;
                }
            }
            finally { ending = false; }
        }
        hover.Clear();
        ClearPreview();
        ResetDetails();
        retryResult=default;
        ClearSearch();
        cycle=new RaidCycle();
        InterruptLocation();
        readyForBag=true;
        stashEvidence=default;
        queueHits=0;
        nextQueueCheck=DateTime.UtcNow.AddSeconds(3);
        hubPaused=false;
        returns.ClearReturn();
        suspect=lastAcceptedRaw="";
        BeginLog();
        endRaid.Text = "End raid";
        lastReport = null;
        timedRun=null;
        pendingMinutes=confirmedMinutes=-1;
        table.Enabled = true;
        foreach (var field in money) field.ReadOnly = false;
        possibleBox = null;
        previousBag = null;
        ForgetBoxMove();
        pressedDocument=null;
        pendingTitleLoot=null;
        scrolledRecipe=null;
        startingIcons.Clear();
        sawEmptyBox = inferredBox = false;
        lastQuantity.Clear();
        netFinds.Clear();
        freeFinds.Clear();
        pickupCounts.Clear();
        pendingInventory=false;
        settledInventory=null;
        loot=0;
        start = null;
        pendingGear=0;
        firstBag=null;
        pendingBoxStart=pendingSlingStart=containerStart=false;
        gain.Stop();
        confirmedLoot = 0;
        awaitingGain = false;
        savedBox = null;
        savedSling.Clear();
        pendingSling="";
        outsideSling.Clear();
        acceptedCapacity = 0;
        pendingCapacity = "";
        hud.pending = hud.pendingBox = false;
        inContainer = false;
        possibleFinal = false;
        changedInContainer = false;
        containerRead = false;
        pickups=new PickupPreview();
        hud.pickup=0;
        unreadableFrames=0;
        retryingTransfer=inferredBox=false;
        initialCash = savedCash = 0;
        waitingPouch = partialStart = uncertain = false;
        valueNote="";
        deferred.Clear();
        previous = candidate = "";
        generation++;
        matches.Clear();
        data = filePreview = null;
        baseline.Enabled = valid = false;
        lines.Clear();
        rebuildGrid=false;
        table.Rows.Clear();
        foreach (var field in money)
            field.Clear();
        summary.Text = "Open Tab or a loot panel to begin.";
        totals.Text = "Awaiting baseline";
        status.Text = "New run ready. Open Tab or a loot panel before taking items.";
        hud.message = "Open Tab or a loot panel";
        runState.Text = "Waiting for inventory";
        hud.value = 0;
        Invalidate();
        hud.Invalidate();
    }
    static readonly string positionFile=UserData.PositionPath;
    static readonly Dictionary<int,Bitmap> coinSizes=new();
    static readonly Lazy<Bitmap> coinStrip=new(()=>{
        using var stream=Resource("currency");
        using var source=new Bitmap(stream);
        var strip=new Bitmap(source);
        // Match the Compendium bronze filter once, before caching scaled sprites.
        for(int y=0;y<64;y++)for(int x=128;x<192;x++){
            var c=strip.GetPixel(x,y);
            if(c.A==0)continue;
            double gray=.213*c.R+.715*c.G+.072*c.B;
            int Bronze(int channel)=>Math.Clamp((int)Math.Round((.48*channel+.52*gray)*.84*1.09-255*.045),0,255);
            strip.SetPixel(x,y,Color.FromArgb(c.A,Bronze(c.R),Bronze(c.G),Bronze(c.B)));
        }
        return strip;
    });
    static Bitmap CoinSprite(int index,int size)
    {
        int key=index*1000+size;
        if(coinSizes.TryGetValue(key,out var icon))return icon;
        icon=new Bitmap(size,size);
        using var g=Graphics.FromImage(icon);
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        g.DrawImage(coinStrip.Value,new Rectangle(0,0,size,size),new Rectangle(64*index,0,64,64),GraphicsUnit.Pixel);
        coinSizes.Add(key,icon);
        return icon;
    }
    static void Coin(Graphics g, int index, int x, int y, int size)
    {
        g.DrawImage(CoinSprite(index,size), new Rectangle(x,y,size,size));
    }
    static List<byte[]> eyes = new List<byte[]>();
    static void LoadEyes()
    {
        using (var r = new BinaryReader(Resource("eyes")))
        {
            for (int i = 0; i < 5; i++)
                eyes.Add(r.ReadBytes(256));
            var pts = new List<Point>();
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
                pts.Add(new Point(r.ReadByte(), r.ReadByte()));
            glyphs[4] = pts;
        }
    }
    static bool ConfirmedEye(Bitmap b,int x,int y)
    {
        bool confirmed;
        Searching(b,x,y,out confirmed);
        return confirmed;
    }
    static bool Searching(Bitmap b, int x, int y,out bool confirmed)
    {
        confirmed=false;
        int[] samples = new int[256];
        int color = 0;
        for (int k = 0; k < 256; k++)
        {
            Color p = Color.FromArgb(Pixel(b,x - 32 + k % 16 * 4, y - 32 + k / 16 * 4));
            samples[k] = (p.R + p.G + p.B) / 3;
            if (Math.Abs(p.R - p.B) > 19)
                color++;
        }
        // A shape match survives brightness changes and tint during the reveal.
        // Low mean error alone also matches dark items, so keep that case separate.
        int sum=0,squares=0;
        foreach(int sample in samples) { sum+=sample; squares+=sample*sample; }
        double variance=squares-sum*(double)sum/256;
        bool dim=false;
        foreach(byte[] eye in eyes) {
            int error=0,refSum=0,refSquares=0,dot=0;
            for(int k=0;k<256;k++) {
                int v=eye[k];
                error+=Math.Abs(v-samples[k]);
                refSum+=v; refSquares+=v*v; dot+=v*samples[k];
            }
            double cov=dot-sum*(double)refSum/256;
            double norm=variance*(refSquares-refSum*(double)refSum/256);
            if(norm>0 && cov>0 && cov*cov>.58*norm) {
                confirmed=true;
                return true;
            }
            if(error<256*17 && color<=30) dim=true;
        }
        // The spinning rays change the template correlation. The pupil and
        // iris stay put even when the lower edge is already revealing loot.
        if(color<=30 && LoadingIris(samples)) {
            confirmed=true;
            return true;
        }
        return dim;
    }
    static bool LoadingIris(int[] samples)
    {
        int ring=0, rim=0, inside=0, outside=0;
        for(int k=0;k<256;k++) {
            int x=k%16-8,y=k/16-8,d=x*x+y*y;
            if(d>=9 && d<=20) { ring+=samples[k]; inside++; }
            if(d>=45 && y<=4) { rim+=samples[k]; outside++; }
        }
        int bright=ring/inside, dark=rim/outside;
        if(bright-dark<24 || samples[136]>dark+(bright-dark)/3) return false;
        // A horizontal reveal sweep can dim just the top or bottom of the iris.
        int weak=0,cut=dark+Math.Min(18,(bright-dark)/2);
        for(int k=0;k<256;k++) {
            int x=k%16-8,y=k/16-8,d=x*x+y*y;
            if(d>=9 && d<=20 && samples[k]<cut && ++weak>3) return false;
        }
        return true;
    }
    static bool HasCategoryBadge(Bitmap b,int x,int y,int width)
    {
        int ink=0;
        for(int u=width-32;u<width-6;u+=2)
            for(int v=7;v<32;v+=2)
                if(Ink(b,x+u,y+v) && ++ink>=8) return true;
        return false;
    }
    // Each edge test samples thirteen rows. Stop once its own threshold is
    // reached or impossible. A failed test still runs every applicable fallback.
    static bool OuterRim(Bitmap b,int x,int y,int sign)
    {
        int hits=0,misses=0;
        for(int j=9;j<100;j+=7){
            if(G(b,x,y+j)-G(b,x-2*sign,y+j)>22){
                if(++hits==10)return true;
            }else if(++misses==4)break;
        }
        return false;
    }
    static bool Side(Bitmap b, int x, int y, int sign)
    {
        var source=ReferenceEquals(b,boundFrame)?boundPixels:ReferenceEquals(b,cachedFrame)?scanPixels:null;
        if((uint)(x-5)>=2550 || (uint)y>1440-100 || (sign!=1 && sign!=-1))source=null;
        int GrayAt(int col,int row){
            int rgb=source==null?Pixel(b,col,row):source[row*2560+col];
            return ((rgb & 255)+((rgb>>8)&255)+((rgb>>16)&255))/3;
        }
        int hits=0,misses=0;
        for(int j=9;j<100;j+=7){
            if(GrayAt(x,y+j)-GrayAt(x+5*sign,y+j)>16){
                if(++hits==8)return true;
            }else if(++misses==6)break;
        }
        if(ScaledInput(b)){
            hits=misses=0;
            for(int j=9;j<100;j+=7){
                int rim=GrayAt(x,y+j),inside=GrayAt(x+sign*4,y+j);
                int seam=GrayAt(x+sign,y+j);
                if(rim-inside>8 || (rim-seam>4 && GrayAt(x+sign*3,y+j)-seam>4)){
                    if(++hits==9)return true;
                }else if(++misses==5)break;
            }
            if(OuterRim(b,x,y,sign))return true;
        }
        // A bright slot background can wash out the outer rim. Check its dark inner seam.
        hits=misses=0;
        for(int j=9;j<100;j+=7){
            int seam=GrayAt(x+sign,y+j);
            if(GrayAt(x,y+j)-seam>24 && GrayAt(x+2*sign,y+j)-seam>24){
                if(++hits==10)return true;
            }else if(++misses==4)break;
        }
        return false;
    }
    class TagPrice
    {
        public int x, y, width, qty, panelOffset;
        public bool hasCounter;
        public short[] detail;
        public bool held,behindTooltip;
        public int maskedReads,tooltipSource;
        public Product product;
        public int UnitPrice=>product.UnitPrice;
        public long price
        {
            get {
                return QuantityRules.DisplayPrice(qty,UnitPrice);
            }
        }
        public string id
        {
            get {
                return x + ":" + y + ":" + width + ":" + product.name + ":" + qty;
            }
        }
    }
    static bool EmptyCorners(Bitmap b, int x, int y, int w)
    {
        // Empty slots have mirrored corner marks. Item art can match their brightness alone.
        int corners = 0;
        foreach (int u in (ReadOnlySpan<int>)[8,w-20])
            foreach (int v in (ReadOnlySpan<int>)[8,86])
            {
                int lit = 0, elbow = 0;
                for (int i = 0; i < 12; i++)
                    for (int j = 0; j < 12; j++)
                        if (G(b, x + u + i, y + v + j) > 75)
                        {
                            lit++;
                            int dx = u == 8 ? i - 4 : 8 - i;
                            int dy = v == 8 ? j - 4 : 7 - j;
                            if (dx >= 0 && dx < 3 && dy >= 0 && dy < 3)
                                elbow++;
                        }
                if (lit < 14 || lit > 60)
                    return false;
                if (elbow >= 5)
                    corners++;
            }
        if(corners<3)return false;
        // A price digit can complete the corner pattern. Require both horizontal
        // edges against the dark interior, since hover changes the outer rim.
        if(w==106 && Contours(b,x,y,w,68,6)){
            int rails=0;
            for(int dx=10;dx<=62;dx+=4)
                if(G(b,x+dx,y+77)-G(b,x+dx,y+80)>28 &&
                   G(b,x+dx,y+99)-G(b,x+dx,y+96)>22)rails++;
            if(rails>=9)return false;
        }
        return true;
    }
    static int hiddenCount, unknownCount, gridDepth, gridHalfWidth;
    static int scrollRow;
    static int ScrollOrigin(Bitmap b,int offset)
    {
        // The six-column scroll frame stays fixed while the slot grid moves continuously.
        if(b.Width<930 || b.Height<878+offset) return 0;
        int corners=0;
        foreach(int x in new[]{195,924})
            foreach(int y in new[]{298+offset,873+offset}) {
                int tolerance=ScaledInput(b)?1:0;
                for(int dy=-tolerance;dy<=tolerance;dy++) {
                    int contrast=0;
                    for(int i=1;i<=16;i+=2) {
                        int u=x+(x==195?i:-i);
                        contrast+=G(b,u,y+dy)-G(b,u,y+dy+(y==298+offset?-3:3));
                    }
                    if(contrast>8*46) { corners++; break; }
                }
            }
        if(corners<3) return 0;
        // Score both horizontal borders across all four complete rows.
        int best=0,origin=-1;
        // A resampled first border can land one pixel above its reference row.
        for(int top=(ScaledInput(b)?318:319)+offset;top<431+offset;top++) {
            int score=0;
            for(int y=top;y<=top+336;y+=112)
                for(int x=232;x<880;x+=53) {
                    // The price plate ends 5 px above the bottom edge. Never let
                    // its horizontal rule compete with the actual slot border.
                    int topEdge=2*G(b,x,y)-G(b,x,y+5)-G(b,x,y-3);
                    int bottomEdge=2*G(b,x,y+106)-G(b,x,y+101)-G(b,x,y+109);
                    score+=topEdge+Math.Clamp(bottomEdge,-80,80);
                }
            if(score>best) { best=score; origin=top; }
        }
        return best>=1800?origin:-1;
    }
    // A tooltip can make the inner rim outscore the real border by 1–2 px.
    // Keep the old grid only if two icons still align better at its exact coordinates.
    static int AlignPlayerGrid(Bitmap frame,int top,int offset,List<TagPrice> prior)
    {
        if(prior==null || prior.Count<2)return top;
        int votes=0,shift=0;
        foreach(var p in prior){
            if(p.panelOffset!=offset || p.y<319+offset || p.detail==null || p.qty<=0 ||
                p.held || p.behindTooltip || (p.x-216)%112!=0)continue;
            int delta=p.y-top;
            delta-=112*(int)Math.Round(delta/112d);
            if(delta==0 || Math.Abs(delta)>2 || top+delta<318+offset || top+delta>=431+offset ||
                (votes!=0 && shift!=delta))return top;
            if(!SameInlineArt(frame,p) || InlineContours(p.detail,IconDetail(frame,p.x,p.y-delta,p.width)))continue;
            shift=delta;
            if(++votes==2)return top+shift;
        }
        return top;
    }
    static bool ScrollSide(Bitmap b,int x,int y,int sign)
    {
        return Side(b,x,y,sign) || Side(b,x+1,y,sign) || (ScaledInput(b) && Side(b,x-1,y,sign));
    }
    static int FrameHalfWidth(Bitmap b,int offset)
    {
        // Use the outer frame even when its outer slots are empty or obscured.
        int top = 506 + offset - gridDepth;
        for (int cols = 8; cols >= 1; cols--)
        {
            int half = cols == 1 ? 80 : cols * 56 + 19;
            if (half < gridHalfWidth)
                continue;
            int x = 560 - half;
            for (int y = top; y <= top + 5; y += 5)
            {
                int contrast = 0;
                for (int j = 1; j <= 14; j++)
                    contrast += G(b,x,y+j) - G(b,x-2,y+j) + G(b,x+j,y) - G(b,x+j,y-2);
                if (contrast > 28 * 65)
                    return half;
            }
        }
        return gridHalfWidth;
    }
    // A hover highlight can obscure a border or lower the catalog score.
    // Require fresh evidence from both the icon and the stack counter.
    static short[] IconDetail(Bitmap b,int x,int y,int width=106)
    {
        // Local contrast preserves thin lines through the moving glow. Skip badges and digits.
        var detail=new short[20*16];
        int i=0;
        for(int v=y+30;v<y+78;v+=3)
            for(int u=x+24;u<x+width-22;u+=width==218?9:3)
                detail[i++]=(short)(2*G(b,u,v)-G(b,u,v-3)-G(b,u,v+3));
        return detail;
    }
    // The inline plate starts at y+76. Check only contours whose entire
    // three-pixel neighbourhood is above it. Never reuse a stack count here.
    static bool SameInlineArt(Bitmap b,TagPrice old)
    {
        if(old.detail==null || old.qty<1)return false;
        return InlineContours(old.detail,IconDetail(b,old.x,old.y,old.width));
    }
    static bool InlineContours(short[] original,short[] current,ReadOnlySpan<bool> masked=default,bool recognized=false)
    {
        double dot=0,a=0,c=0;
        int edges=0;
        for(int i=0;i<20*14;i++){
            if(!masked.IsEmpty && masked[i])continue;
            int p=original[i],q=current[i];
            if(Math.Abs(p)>=12)edges++;
            dot+=p*q;
            a+=p*p;
            c+=q*q;
        }
        if(recognized)return edges>=10 && c>a*.2 && dot>.80*Math.Sqrt(a*c);
        return edges>=16 && c>a*.5 && c<a*2 && dot>.90*Math.Sqrt(a*c);
    }
    // A pointer over a searching slot can obscure the outer rays. Use the
    // pupil and eight points on the iris only to release an old price.
    static bool ExposedIris(Bitmap frame,int x,int y){
        int pupil=G(frame,x,y);
        if(pupil>85)return false;
        int bright=0;
        for(int dx=-1;dx<=1;dx++)
            for(int dy=-1;dy<=1;dy++){
                if(dx==0 && dy==0)continue;
                int step=dx*dy==0?12:9;
                if(G(frame,x+dx*step,y+dy*step)>pupil+76)bright++;
            }
        return bright>=7;
    }
    static bool TrayArtwork(Bitmap b,TagPrice old,Point? cursor){
        int x=old.x,y=old.y;
        if(EmptyCorners(b,x,y,106) || ConfirmedEye(b,x+53,y+53) || ExposedIris(b,x+53,y+53))return false;
        // The highlight can wash out both sides for one frame as it fades.
        // In that case also require a fresh, unambiguous catalog match.
        if(!Side(b,x,y,1) && !Side(b,x+105,y,-1) &&
           (Edge(b,x,y,106)<7 || Match(b,x,y,container:true)!=old.product))return false;
        return HoverDetail(b,old,cursor,true) ||
            InlineContours(old.detail,IconDetail(b,x,y),recognized:true);
    }
    static bool CoveredCounter(Bitmap b,TagPrice old,Point cursor)
    {
        if(old.width!=106 || !old.hasCounter || old.qty<1) return false;
        var counter=new Rectangle(old.x+74,old.y+77,26,23);
        if(!counter.IntersectsWith(new Rectangle(cursor.X-4,cursor.Y-4,44,64))) return false;
        int n=Amount(b,counter.X,counter.Y,false);
        return n<1 || (old.product.max>1 && n>old.product.max);
    }
    static bool SameCounter(Bitmap b, TagPrice old)
    {
        if (!old.hasCounter || old.width != 106 || old.qty < 1 || EmptyCorners(b, old.x, old.y, 106) ||
            ConfirmedEye(b,old.x+53,old.y+53) ||
            Amount(b, old.x + 74, old.y + 77, false) != old.qty)
            return false;
        int ink=0;
        for(int i=74;i<100;i++)
            for(int j=77;j<100;j++)
                if(Ink(b,old.x+i,old.y+j)) ink++;
        return ink>=8;
    }
    static bool SameIcon(Bitmap b, TagPrice old)
    {
        var features = IconFeatures(b, old.x, old.y, false);
        foreach (var variant in old.product.variants)
        {
            float score = 0;
            for (int i = 0; i < features.Length; i++)
                score += features[i] * variant[i];
            if (score > .62f)
                return true;
        }
        return false;
    }
    // Compare against the original confirmed slot, never a previously masked frame.
    // A pointer can obscure the centre, so check the remaining contours separately.
    static bool HoverDetail(Bitmap b, TagPrice old, Point? cursor, bool inline=false)
    {
        if(old.detail==null || !cursor.HasValue || !new Rectangle(old.x,old.y,old.width,106).Contains(cursor.Value))
            return false;
        var current=IconDetail(b,old.x,old.y,old.width);
        var pointer=new Rectangle(cursor.Value.X-5,cursor.Value.Y-6,32,42);
        for(int pass=0;pass<3;pass++) {
            // Only widen the mask when the captured frame shows a bright pointer tip.
            if(pass==2) {
                if(cursor.Value.X+3>=old.x+old.width || cursor.Value.Y+8>=old.y+106 ||
                   !Ink(b,cursor.Value.X+3,cursor.Value.Y+8)) return false;
                pointer.Size=new Size(45,66);
            }
            double dot=0,a=0,c=0;
            int edges=0,visible=0;
            int count=inline ? 20*14 : current.Length;
            for(int i=0;i<count;i++) {
                int px=old.x+24+(old.width==218?9:3)*(i%20),py=old.y+30+3*(i/20);
                if(pass>0 && pointer.Contains(px,py)) {
                    int dx=px-cursor.Value.X,dy=py-cursor.Value.Y;
                    if(pass==1 || (dx<=10+dy*1.3 && (dy<37 || dx>=5))) continue;
                }
                visible++;
                if(Math.Abs(old.detail[i])>=12) edges++;
                dot+=old.detail[i]*current[i];
                a+=old.detail[i]*old.detail[i];
                c+=current[i]*current[i];
            }
            if(visible>=current.Length/4 && edges>=10 && c>a*.2 && dot>.80*Math.Sqrt(a*c)) return true;
        }
        return false;
    }
    // The game opens a dark card to the right of a highlighted slot. Require
    // both the bright rim and the horizontal rule above the obscured icons.
    static bool HighlightRim(Bitmap b,int x,int y)
    {
        int rim=0;
        for(int v=10;v<100;v+=10)
            if(Math.Max(G(b,x+1,y+v),G(b,x+2,y+v))>105) rim++;
        return rim>=5;
    }
    // Only re-verify a confirmed item. Exclude the cursor and the inline price.
    static bool MaskedHoverMatch(Bitmap b,TagPrice old,Point pointer,Product alternative=null){
        var features=IconFeatures(b,old.x,old.y,false);
        var mask=new Rectangle(pointer.X-old.x-6,pointer.Y-old.y-6,40,52);
        return MatchesExposed(features,mask,old.product) &&
            (alternative==null || !MatchesExposed(features,mask,alternative));
    }
    static bool MatchesExposed(float[] features,Rectangle mask,Product product){
        foreach(var art in product.variants){
            double a=0,c=0,aa=0,cc=0,ac=0;
            int n=0;
            for(int y=4;y<14;y++)
            for(int x=4;x<16;x++){
                if(mask.Contains(x*106/20+3,y*106/20+3))continue;
                double f=features[y*20+x],g=art[y*20+x];
                a+=f;c+=g;aa+=f*f;cc+=g*g;ac+=f*g;n++;
            }
            if(n<60)continue;
            double norm=(aa-a*a/n)*(cc-c*c/n);
            if(norm>0 && ac-a*c/n>.78*Math.Sqrt(norm))return true;
        }
        return false;
    }
    static bool ItemTooltip(Bitmap b,TagPrice source,Point? cursor,int limit=1000)
    {
        int right=source.x+source.width,y=source.y;
        int end=Math.Min(limit,right+260);
        if(end-right<100 || y<16) return false;
        bool pointed=cursor.HasValue && new Rectangle(source.x,y,source.width,106).Contains(cursor.Value);
        if(!pointed && !HighlightRim(b,source.x,y)) return false;
        return HasTooltipHeader(b,right,y,end,pointed);
    }
    static bool HasTooltipHeader(Bitmap b,int right,int y,int end,bool pointed)
    {
        int samples=0,dark=0,rule=0;
        for(int u=right+18;u<end;u+=6) {
            samples++;
            int background=G(b,u,y+5);
            if(background<47 && G(b,u,y+13)<47) dark++;
            int peak=0;
            for(int j=-15;j<=-9;j++) peak=Math.Max(peak,G(b,u,y+j));
            if(peak>background+18) rule++;
        }
        if(dark*5<samples*4) return false;
        if(rule*3>=samples*2) return true;
        // A fading card needs both text bands and a pointer on the source.
        if(!pointed)return false;
        for(int band=0;band<2;band++) {
            int hits=0;
            for(int u=right+30;u<end;u+=3)
                for(int v=y+24+band*36;v<y+43+band*36;v+=3)
                    if(G(b,u,v)>100+band*40) { hits++; break; }
            if(hits<6) return false;
        }
        return true;
    }

    static int TooltipBottom(Bitmap b,int right,int y){
        // A short card already covers the upper part of the row below.
        // Extend only through continuous dark bands, stopping at the first lower rule.
        int end=Math.Min(1000,right+260);
        for(int v=y+140;v<Math.Min(y+460,b.Height-4);v+=2){
            int n=0,rule=0,dark=0;
            for(int u=right+18;u<end;u+=8){
                n++;
                int bg=G(b,u,v-6);
                if(bg<48)dark++;
                if(Math.Max(G(b,u,v),G(b,u,v+1))>bg+22)rule++;
            }
            if(rule*4>=n*3 || dark*2<n)return v+3;
        }
        return y+158;
    }

    static void RestoreTooltipSlots(Bitmap b,List<TagPrice> prior,List<TagPrice> tags,List<Rectangle> occupied,
        Point? cursor=null,List<Rectangle> unknown=null,List<Rectangle> hidden=null)
    {
        if(prior==null || prior.Count<2 || tags.Count==0) return;
        int visible=tags.Count;
        for(int i=0;i<visible;i++) {
            var source=tags[i];
            int right=source.x+source.width;
            if(!prior.Exists(t=>t.x==source.x && t.y==source.y && t.width==source.width &&
                t.product==source.product && t.qty==source.qty && t.panelOffset==source.panelOffset) ||
               !prior.Exists(t=>t.y>=source.y && t.x>right)) continue;
            bool tooltip=ItemTooltip(b,source,cursor);
            // A rarity rim and the previous row's bottom edge can imitate a tooltip.
            // Both fixed and scrolling grids can show a fresh icon inside the
            // supposed card. Two intact sides rule out an opaque tooltip.
            if(tooltip){
                for(int j=0;j<visible;j++){
                    var t=tags[j];
                    if(t.held || t.y!=source.y || t.x<=right || t.x>=right+240 || t.qty<=0)continue;
                    if(ScrollSide(b,t.x,t.y,1) && ScrollSide(b,t.x+t.width-1,t.y,-1)){
                        tooltip=false;
                        break;
                    }
                }
            }
            int bottom=tooltip?TooltipBottom(b,right,source.y):source.y+106;
            if(tooltip && hidden!=null){
                // A card can imitate the borders of a searching or unknown slot.
                // Count neither when the card covers the slot's badge.
                hiddenCount-=hidden.RemoveAll(r=>r.X>right && r.Right<=right+500 &&
                    r.Y>=source.y && r.Y+53<bottom && !ConfirmedEye(b,r.X+r.Width/2,r.Y+53));
            }
            foreach(var old in prior) {
                if(old.panelOffset!=source.panelOffset || old.y<source.y || old.y+16>=bottom || old.x<=right ||
                   old.x+old.width>right+500 || old.qty<1) continue;
                var rect=new Rectangle(old.x,old.y,old.width,106);
                var match=tags.Find(t=>rect.IntersectsWith(new Rectangle(t.x,t.y,t.width,106)));
                if(match!=null){
                    if(tooltip && match.y+76<bottom)match.behindTooltip=true;
                    continue;
                }
                if(occupied.Exists(r=>r.IntersectsWith(rect)) &&
                    (!tooltip || unknown?.Contains(rect)!=true || EmptyCorners(b,old.x,old.y,old.width) ||
                    ConfirmedEye(b,old.x+old.width/2,old.y+53)))continue;
                // During fade-out the tooltip rule vanishes one scan before the grid.
                if(!tooltip && (!old.behindTooltip || old.tooltipSource!=source.x || Edge(b,old.x,old.y,old.width)>=15 ||
                    EmptyCorners(b,old.x,old.y,old.width))) continue;
                old.held=true;
                old.behindTooltip=tooltip && old.y+76<bottom;
                if(tooltip && unknown?.Remove(rect)==true)unknownCount--;
                old.tooltipSource=source.x;
                tags.Add(old);
                gridHalfWidth=Math.Max(gridHalfWidth,old.x+old.width-560+22);
                trace+=" tooltip "+old.product.name;
            }
            if(tooltip && tags.Count>visible) break;
        }
    }

    static List<TagPrice> Inspect(Bitmap b, List<TagPrice> prior = null, Action<Rectangle, string> observe = null, Point? cursor = null, bool restorePlayer=true,List<Rectangle> misses=null,HashSet<Rectangle> emptySlots=null)
    {
        trace = "";
        gridDepth = gridHalfWidth = 0;
        hiddenCount = unknownCount = 0;
        var occupied = new List<Rectangle>();
        var unknown = misses??new List<Rectangle>();
        unknown.Clear();
        var hidden = new List<Rectangle>();
        var tags = new List<TagPrice>();
        int offset=ScaledInput(b)?ContainerOffset((Size)b.Tag):0;
        int centerRow=533+offset;
        scrollRow=ScrollOrigin(b,offset);
        if(scrollRow!=0){emptySlots?.Clear(); emptySlots=null;}
        if(scrollRow<0) { trace=" scroll moving"; return tags; }
        bool scrolling=scrollRow>0;
        var playerPointer=cursor;
        if(scrolling){
            scrollRow=AlignPlayerGrid(b,scrollRow,offset,prior);
            cursor=null;
        }
        // Include a clipped row only while its icon centre and full count are in view.
        int firstVisible=scrollRow>=407+offset ? scrollRow-112 : scrollRow;
        if(scrolling) trace=" scroll top="+scrollRow;
        for (int y=scrolling?firstVisible:85+offset; y<=(scrolling?747:981)+offset; y+=scrolling?112:56)
        {
            for (int x=scrolling?216:115; x<=(scrolling?776:899); x+=scrolling?112:56)
            {
                int w;
                if(scrolling) {
                    if(!ScrollSide(b,x,y,1)) continue;
                    w=ScrollSide(b,x+105,y,-1)?106:x<776 && ScrollSide(b,x+217,y,-1)?218:0;
                } else {
                    if(!Side(b,x,y,1)) continue;
                    w=Side(b,x+105,y,-1)?106:x+217<1005 && Side(b,x+217,y,-1)?218:0;
                }
                if (w==0) continue;
                if (Edge(b,x,y,w)<(scrolling?(ScaledInput(b)?7:9):ScaledInput(b)?11:21) &&
                    !(scrolling && ScaledInput(b) && Edge(b,x,y+1,w)>=9) &&
                    !(ScaledInput(b) && OuterRim(b,x,y,1) && OuterRim(b,x+w-1,y,-1)))
                    continue;
                var region = new Rectangle(x, y, w, 106);
                if (Intersects(occupied,region))
                    continue;
                occupied.Add(region);
                gridHalfWidth = Math.Max(gridHalfWidth, Math.Max(560 - x, x + w - 560) + 22);
                if (observe != null)
                    observe(region, null);
                gridDepth = Math.Max(gridDepth, Math.Abs(y - centerRow));
                trace += " " + x + "," + y + ":";
                if (EmptyCorners(b, x, y, w))
                {
                    emptySlots?.Add(region);
                    trace += "empty";
                    continue;
                }
                int ink = 0;
                for (int u = w - 32; u < w - 6; u++)
                    for (int v = 77; v < 100; v++)
                        if (Ink(b, x + u, y + v))
                            ink++;
                bool eye;
                bool dim=Searching(b,x+w/2,y+53,out eye);
                if(eye || (dim && !(w==106 && ink>=8 && Amount(b,x+74,y+77,false)>0) &&
                    !HasCategoryBadge(b,x,y,w))) {
                    // Hover can cover an empty slot's corners. A real search eye overrides history.
                    if(!eye && emptySlots?.Contains(region)==true) {
                        trace+="empty";
                        continue;
                    }
                    emptySlots?.Remove(region);
                    hidden.Add(region);
                    hiddenCount++;
                    trace+="hidden";
                    continue;
                }
                int index=(y-85-offset)/56*16+(x-115)/56;
                bool filled=Filled(b,x,y,w);
                Product item=null;
                int raw=0;
                if(filled)using(new PriceStep(Part.Match))item=pp!=null
                    ?pp.slots.Resolve(b,region,out raw)
                    :CachedMatch(b,x,y,(w==218?4000:2000)+index,container:true);
                if(!filled) {
                    trace+="empty";
                    continue;
                }
                emptySlots?.Remove(region);
                TagPrice anchor=null;
                if(prior!=null && cursor.HasValue && region.Contains(cursor.Value))
                {
                    anchor=PriorSlot(prior,x,y,w,offset,true);
                    // A pointer can turn a known icon into a different positive match.
                    // Require both the original contour and unambiguous exposed artwork.
                    if(anchor!=null && (item==null || (item!=anchor.product && w==106)) &&
                       (w==218 || SameCounter(b,anchor) || CoveredCounter(b,anchor,cursor.Value)) &&
                       (item==null
                           ? HoverDetail(b,anchor,cursor,true) || (w==106 && HighlightRim(b,x,y) &&
                             ItemTooltip(b,anchor,cursor) && MaskedHoverMatch(b,anchor,cursor.Value))
                           : HighlightRim(b,x,y) && HoverDetail(b,anchor,cursor,true) &&
                             MaskedHoverMatch(b,anchor,cursor.Value,item)))
                    {
                        if(item!=null)trace+="cursor conflict "+item.name+" ";
                        anchor.held=true;
                        tags.Add(anchor);
                        trace+="hover verified "+anchor.product.name;
                        x+=w==218?168:56;
                        continue;
                    }
                }
                if (item == null)
                {
                    var old = PriorSlot(prior,x,y,w,offset);
                    if(old!=null && old.product.max==1 && (SameInlineArt(b,old) ||
                        (HighlightRim(b,x,y) && (scrolling || (w==106 && old.qty==1 &&
                         ItemTooltip(b,old,cursor) && !ConfirmedEye(b,x+53,y+53))) &&
                         HoverDetail(b,old,playerPointer,true)))){
                        old.held=true;
                        tags.Add(old);
                        trace+=" verified single "+old.product.name;
                        x+=scrolling ? (w==218?112:0) : (w==218?168:56);
                        continue;
                    }
                    if (old != null && SameCounter(b,old) && (SameIcon(b,old) || SameInlineArt(b,old)))
                    {
                        old.held=false;
                        tags.Add(old);
                        trace += "verified " + old.product.name;
                        continue;
                    }
                    // A pointer on the shared edge can merge two square slots into
                    // one unknown wide slot. Verify each half independently.
                    if(!scrolling && w==218 && prior!=null && HighlightRim(b,x+112,y)) {
                        var left=PriorSlot(prior,x,y,106,offset);
                        var right=PriorSlot(prior,x+112,y,106,offset);
                        if(left!=null && right!=null && SameCounter(b,left) && SameCounter(b,right) &&
                           SameIcon(b,left) && SameIcon(b,right)) {
                            left.held=right.held=true;
                            tags.Add(left);
                            tags.Add(right);
                            trace+=" verified pair";
                            x+=168;
                            continue;
                        }
                    }
                    if (observe != null)
                        observe(region, "unknown");
                    unknown.Add(region);
                    unknownCount++;
                    trace += "unknown";
                    continue;
                }
                trace += item.name;
                int n;
                if(raw!=0)n=raw;
                else using(new PriceStep(Part.Qty))n =
                    w == 218 || item.max == 1
                        ? 1
                        : ContainerAmount(b, item, x + 74, y + 77);
                trace += " x" + n;
                n=CheckedCount(item,n);
                // Only retain an already displayed stack while the same icon remains visible.
                if(n<1 && anchor!=null && anchor.product==item && CoveredCounter(b,anchor,cursor.Value) &&
                    (HoverDetail(b,anchor,cursor,true) || SameInlineArt(b,anchor) ||
                     (HighlightRim(b,x,y) && MaskedHoverMatch(b,anchor,cursor.Value)))) {
                    anchor.held=true;
                    tags.Add(anchor);
                    trace+=" covered counter";
                    x+=56;
                    continue;
                }
                // The highlight can arrive a scan before the cursor position.
                // Beyond six reads require the tooltip to corroborate the count.
                if(n<1 && !scrolling && prior!=null && HighlightRim(b,x,y)) {
                    var recent=PriorSlot(prior,x,y,w,offset,true,item);
                    if(recent!=null && HoverDetail(b,recent,new Point(x,y)) &&
                       (recent.maskedReads<6 || (restorePlayer && ItemTooltip(b,recent,cursor) &&
                        TooltipConfirmsStack(b,region,recent.qty)))) {
                        if(recent.maskedReads<6)recent.maskedReads++;
                        recent.held=true;
                        tags.Add(recent);
                        x+=56;
                        continue;
                    }
                }
                if (observe != null && n < 1)
                    observe(region, "quantity " + item.name);
                var tag=new TagPrice { x = x, y = y, panelOffset = offset, width = w, product = item, qty = n, hasCounter = ink >= 8 };
                if((item.max==1 || w==218 || tag.hasCounter) && n>0 && prior!=null) {
                    var previous=PriorSlot(prior,x,y,w,offset,false,item,n);
                    tag.detail=previous!=null && previous.detail!=null ? previous.detail : IconDetail(b,x,y,w);
                }
                tags.Add(tag);
                x += scrolling ? (w==218?112:0) : (w==218?168:56);
            }
        }
        if (prior != null)
            foreach (var old in prior)
            {
                if(old.panelOffset!=offset) continue;
                if(scrolling && (old.y<firstVisible || old.y>747+offset || (old.y-scrollRow)%112!=0 || (old.x-216)%112!=0)) continue;
                if(!scrolling && (old.x-115)%56!=0) continue;
                var rect = new Rectangle(old.x, old.y, old.width, 106);
                if (Intersects(occupied,rect))continue;
                // Wide weapons have no stack counter. A hover can erase one side
                // of the frame, so re-identify the weapon at its original bounds.
                if(!scrolling && restorePlayer && old.width==218 && old.qty==1 &&
                   !old.behindTooltip && HighlightRim(b,old.x,old.y) &&
                   (Side(b,old.x,old.y,1) || Side(b,old.x+217,old.y,-1)) &&
                   Edge(b,old.x,old.y,218)>=21 && !EmptyCorners(b,old.x,old.y,218) &&
                   SameInlineArt(b,old) && Match(b,old.x,old.y,true,true)==old.product){
                    old.held=true;
                    tags.Add(old);
                    gridDepth=Math.Max(gridDepth,Math.Abs(old.y-centerRow));
                    trace+=" wide verified "+old.product.name;
                    continue;
                }
                if(!SameCounter(b,old))continue;
                bool hovered=HoverDetail(b,old,cursor);
                if(!hovered && (tags.Count==0 || !SameIcon(b,old))) continue;
                old.held=hovered;
                tags.Add(old);
                gridDepth = Math.Max(gridDepth, Math.Abs(old.y - centerRow));
                trace += " border verified " + old.x + "," + old.y + ":" + old.product.name;
            }
        foreach(var seen in tags) seen.behindTooltip=false;
        // A stationary player row can be covered in exactly the same way as a barrel.
        // Require the same grid origin and a verified source before carrying its neighbours.
        if(restorePlayer && (!scrolling || (prior!=null && prior.Count>0 && prior.TrueForAll(t=>
            t.x>=216 && (t.x-216)%112==0 && t.y>=firstVisible && (t.y-scrollRow)%112==0))))
            using(new PriceStep(Part.Overlap))RestoreTooltipSlots(b,prior,tags,occupied,cursor,unknown,hidden);
        if(pp!=null){
            pp.visible=occupied.Count;pp.recognized=tags.Count;
            foreach(var slot in tags)if(slot.behindTooltip)pp.occluded++;
        }
        if (tags.Count > 0)
            gridHalfWidth = scrolling?365:FrameHalfWidth(b,offset);
        return tags;
    }
    class Glass : Form
    {
        public Glass()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(1, 1, 1);
            TransparencyKey = BackColor;
        }
        protected override CreateParams CreateParams
        {
            get {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x080800A0;
                return cp;
            }
        }
        protected override bool ShowWithoutActivation
        {
            get {
                return true;
            }
        }
    }
    partial class PriceLayer : Glass
    {
        public List<TagPrice> shown = new List<TagPrice>();
        public PriceSlots SlotCache;
        public readonly HashSet<Rectangle> EmptySlots=new();
        readonly ContainerMemory memory=new();
        public List<Rectangle> Misses=>memory.Misses;
        List<TagPrice> labels;
        public bool SingleRepeated=>memory.SingleRepeated;
        bool pendingPriceCheck;
        int priceChecks;
        public void CancelPriceCheck()=>pendingPriceCheck=false;
        public bool TakePriceCheck(){
            if(!pendingPriceCheck)return false;
            pendingPriceCheck=false;
            priceChecks++;
            return true;
        }
        // A reveal can be interrupted by a masked frame. Allow one retry,
        // then require a confirmed addition before accelerating another slot.
        void PlanPriceCheck(List<TagPrice> tags,List<TagPrice> stable,bool pressed){
            pendingPriceCheck=false;
            if(pressed)return;
            // Scrolling can move every slot at once. Keep its one opening check.
            if(scrollRow!=0){
                if(Visible || priceChecks!=0 || stable.Count!=0)return;
            }else if(stable.Count>shown.Count)priceChecks=0;
            if(priceChecks>=2 || tags.Count<=stable.Count)return;
            foreach(var tag in tags){
                if(tag.qty<=0 || tag.held || tag.behindTooltip || stable.Contains(tag))continue;
                pendingPriceCheck=true;
                return;
            }
        }
        public int revealed, allItems, depth;
        RevealProgress discovery;
        int displayTotal;
        int halfWidth,viewportRow;
        public bool unpriced;

        int summaryY=-1;
        public PriceLayer()
        {
            motion.Tick+=Animate;
            Bounds = new Rectangle(0, 0, 1006, 1440);
        }
        public void ClearAll()
        {
            pendingPriceCheck=false;
            priceChecks=0;
            ResetCraft();
            lastComplete=0;
            painted.Clear();
            summaryY=-1;
            requested=0;
            depth = halfWidth = viewportRow = 0;
            memory.Clear();
            discovery=default;
            EmptySlots.Clear();
            SlotCache?.Reset();
            labels=null;
            shown.Clear();
            lastView = null;
            if (Visible)
                Hide();
        }
        long lastComplete;
        // A gold hover glow can wash out the absolute brightness test. Only
        // release a held label when both strokes of all four corners survive.
        static bool HoveredVacancy(Bitmap frame,TagPrice old)
        {
            if(old.width!=106 || !HighlightRim(frame,old.x,old.y))return false;
            for(int sx=-1;sx<=1;sx+=2)
            for(int sy=-1;sy<=1;sy+=2){
                int x=old.x+(sx>0?12:93),y=old.y+(sy>0?12:93);
                int horizontal=0,vertical=0;
                for(int d=1;d<=4;d++){
                    int u=x+sx*d,v=y+sy*d;
                    if(G(frame,u,y)-G(frame,u,y-3*sy)>35)horizontal++;
                    if(G(frame,x,v)-G(frame,x-3*sx,v)>35)vertical++;
                }
                if(horizontal<3 || vertical<3)return false;
            }
            return true;
        }
        // Hold only a complete, recently verified display. Never infer a pickup from it.
        public bool KeepView(Bitmap b,List<TagPrice> tags,Point cursor,bool pressed,long now)
        {
            if(pressed || scrollRow!=0 || shown.Count==0 || hiddenCount!=0 || shown.Exists(t=>t.qty<1)){
                lastComplete=0;
                return false;
            }
            foreach(var t in tags){
                if(!shown.Exists(p=>p.x==t.x && p.y==t.y && p.width==t.width && p.product==t.product &&
                    p.panelOffset==t.panelOffset && (p.qty==t.qty || t.qty<1))){
                    lastComplete=0;
                    return false;
                }
            }
            if(tags.Count==shown.Count && unknownCount==0 && !tags.Exists(t=>t.qty<1)){
                lastComplete=now;
                return false;
            }
            // A covered digit can alternate between 1 and unreadable for the
            // whole hover. Keep the connector only with fresh evidence of the
            // same item at the pointer. A click, missing item or new count wins.
            if(tags.Count==shown.Count && unknownCount==0 && System.Linq.Enumerable.Count(tags,t=>t.qty<1)==1){
                var obscured=tags.Find(t=>t.qty<1);
                var prior=PriorSlot(shown,obscured.x,obscured.y,106,obscured.panelOffset,true,obscured.product,1);
                if(prior!=null && !obscured.behindTooltip && !obscured.held &&
                   new Rectangle(prior.x,prior.y,106,106).Contains(cursor) &&
                   HighlightRim(b,prior.x,prior.y) && ItemTooltip(b,prior,cursor) &&
                   !ConfirmedEye(b,prior.x+53,prior.y+53))return true;
            }
            // A covered count on an otherwise unchanged row has stronger evidence than a missing slot.
            bool hover=shown.Exists(old=>new Rectangle(old.x,old.y,old.width,106).Contains(cursor) ||
                HighlightRim(b,old.x,old.y));
            int limit=tags.Count==shown.Count && unknownCount==0 ? 400 : 300;
            if(!hover || lastComplete==0 || now-lastComplete>limit)return false;
            foreach(var old in shown)
                if(!tags.Exists(t=>t.x==old.x && t.y==old.y) &&
                    (EmptyCorners(b,old.x,old.y,old.width) || ConfirmedEye(b,old.x+old.width/2,old.y+53) ||
                     HoveredVacancy(b,old) || (old.width==106 && old.y==533+old.panelOffset &&
                     ExposedIris(b,old.x+53,old.y+53)))){
                    lastComplete=0;
                    return false;
                }
            return true;
        }

        public void RefreshTags(Bitmap frame,List<TagPrice> tags,Point cursor,bool showCraft,TagPrice removed=null)
        {
            long now=Environment.TickCount64;
            bool pressed=Control.MouseButtons!=MouseButtons.None;
            List<TagPrice> stable;
            using(new PriceStep(Part.Confirm)){
            stable=memory.Confirm(frame,tags,scrollRow,now,pressed,
                scrollRow>0 || (gridDepth>0 && hiddenCount==0 && unknownCount==0) ? shown : null);
            PlanPriceCheck(tags,stable,pressed);
            labels=memory.ForDisplay(frame,tags,stable,scrollRow,now,pressed,cursor,removed);
            if(labels!=stable)
                foreach(var label in labels)
                    if(!stable.Contains(label))trace+=" display "+label.x+","+label.y+" "+label.product.name+" x"+label.qty;
            }
            bool same=CompareLabels(out int extent);
            int raw=tags.Count+unknownCount;
            allItems=raw+hiddenCount;
            bool incomplete=unknownCount>0 || (scrollRow==0?labels:stable).Count!=tags.Count || stable.Exists(t=>t.qty<0);
            var progress=discovery.Read(labels,raw,hiddenCount,incomplete,gridHalfWidth,gridDepth,scrollRow,pressed,now);
            revealed=progress.Count;
            displayTotal=progress.Total;
            unpriced=progress.Partial;
            depth=gridDepth;
            halfWidth=progress.Half;
            viewportRow=scrollRow;

            // Refresh recognition timestamps even when the displayed text is identical.
            shown = stable;
            using(new PriceStep(Part.Craft))SelectCraft(cursor,showCraft,frame);
            // Only discovery renders counts. Unknown slots do not change a known subtotal.
            bool loading=revealed<displayTotal;
            var view=new ViewState(halfWidth,viewportRow,loading?revealed:0,loading?displayTotal:0,depth,craftItem,
                focusX,focusY,focus,labels.Count==0?0:labels[0].panelOffset,scale,gridOffset);
            if(same && view==lastView && (Visible || labels.Count==0))
                return;
            bool aligned=lastView?.Alignment==gridOffset && lastView?.Scale==scale;
            lastView = view;
            if (labels.Count == 0)
            {
                painted.Clear();
                summaryY=-1;
                requested=0;
                if(Visible)using(new PriceStep(Part.Visibility))Hide();
                return;
            }
            // Keep the first presentation synchronous. Later invalidations can be
            // combined by Windows. Any moving or interactive layout repaints in full.
            int nextY=focus==null && craftItem==null && !motion.Enabled && (extent>0 || viewportRow>0)
                ? (viewportRow>0?886:678+extent)+labels[0].panelOffset : -1;
            // Resizing may synchronously repaint the vendor bars.
            SyncPlayerPrices(extent>0 || viewportRow>0);
            bool resized=FitLayer(extent);
            bool partial=aligned && Visible && !resized && nextY>=0 && nextY==summaryY;
            summaryY=nextY;
            if(!resized || !Visible)RequestPaint(partial);
            if(partial){
                using var dirtyStep=new PriceStep(Part.Invalidate);
                foreach(var pair in painted)
                    if(!incoming.TryGetValue(pair.Key,out var id) || id!=pair.Value)InvalidatePrice(pair.Key);
                foreach(var pair in incoming)
                    if(!painted.ContainsKey(pair.Key))InvalidatePrice(pair.Key);
                InvalidatePrice(new Rectangle(0,nextY,1006,46));
            }
            (painted,incoming)=(incoming,painted);
            if(Visible){
                if(!partial && !resized)using(new PriceStep(Part.Invalidate))Invalidate();
                return;
            }
            // Keep the entire layered window transparent until its first frame is painted.
            using var visibility=new PriceStep(Part.Visibility);
            if(Opacity!=0)Opacity=0;
            try {
                Show();
                RefreshPrices();
                Opacity=1;
            } catch {
                Hide();
                throw;
            }
        }
        static Rectangle InlineBar(TagPrice t)=>new(t.x+4,t.y+101-BarHeight,t.width==106?66:116,BarHeight);
        void InvalidatePrice(Rectangle r){
            var box=Rectangle.FromLTRB((int)Math.Floor(r.Left*scale),(int)Math.Floor(r.Top*scale),
                (int)Math.Ceiling(r.Right*scale),(int)Math.Ceiling(r.Bottom*scale));
            box.Offset(gridOffset.X,gridOffset.Y-inset);
            box.Inflate(4,4);
            Invalidate(box);
        }
        bool firstSlideLogged;
        public Action<long,double,string> SlowPaint;
        public double RefreshMs,PaintMs;
        void RefreshPrices(){
            long tick=System.Diagnostics.Stopwatch.GetTimestamp();
            try{Refresh();}
            finally{RefreshMs+=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;}
        }
        protected override void OnPaint(PaintEventArgs e){
            var previous=paintTiming;
            paintTiming=default;
            var jit=System.Runtime.JitInfo.GetCompilationTime(currentThread:true);
            var pause=GC.GetTotalPauseDuration();
            long tick=System.Diagnostics.Stopwatch.GetTimestamp();
            try{DrawLayer(e);}
            finally{
                double ms=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;
                PaintMs+=ms;
                var timing=paintTiming;
                paintTiming=previous;
                bool firstSlide=timing.Slide && !firstSlideLogged;
                if(firstSlide)firstSlideLogged=true;
                if(firstSlide || ms>=SlowMs)SlowPaint?.Invoke(tick,ms,timing.Describe(craftItem!=null,motion.Enabled,
                    (labels??shown).Count,(System.Runtime.JitInfo.GetCompilationTime(currentThread:true)-jit).TotalMilliseconds,
                    (GC.GetTotalPauseDuration()-pause).TotalMilliseconds));
            }
        }
        void DrawLayer(PaintEventArgs e)
        {
            if(TrySlide())return;
            if(!keepSlide && slide!=null){
                long begin=System.Diagnostics.Stopwatch.GetTimestamp();
                slide.Hide();
                paintTiming.HideWindow=System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            }
            if(PaintHub(e.Graphics)){paintTiming.Hub=true;return;}
            e.Graphics.TranslateTransform(gridOffset.X,gridOffset.Y-inset);
            e.Graphics.ScaleTransform(scale,scale);
            DrawTimed(e.Graphics);
        }
        public const int BarHeight=25;
        public static int ItemSize(float zoom)
        {
            return Math.Min(26,Math.Max(18,(int)Math.Ceiling(15f/zoom)));
        }
        // Presentation only. TagPrice.price and the raid tracker always use stack values.
        public static (long amount,bool each) LabelPrice(int count,int unit){
            bool each=count<0 || (setup.IndividualPrices && count>1);
            return (each?unit:QuantityRules.DisplayPrice(count,unit),each);
        }
        public static void RecipeBar(Graphics g,int width,long value,string label,float zoom,bool wanted,bool perUnit){
            SlotFrame(g,new Rectangle(0,0,width+RecipeWidth,32));
            if(wanted)WishStar(g,12,16,8);
            Money(g,new Rectangle(wanted?21:4,0,width-(wanted?25:8),32),value,false,"",perUnit?"/ea":"",ItemSize(zoom));
            using var pen=new Pen(Gold,1.3f);
            g.DrawLine(pen,width,6,width,26);
            int x=width+12;
            g.DrawLines(pen,new[]{new Point(x,10),new Point(x+7,12),new Point(x+14,10),
                new Point(x+14,21),new Point(x+7,23),new Point(x,21),new Point(x,10)});
            g.DrawLine(pen,x+7,12,x+7,23);
            using var font=UiFont.Pixels(15,UiFont.Weight.Semibold);
            using var ink=new SolidBrush(Gold);
            using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            FaceText(g,label,font,ink,new Rectangle(x+16,0,96,32),fmt);
        }
        public static void ItemBar(Graphics g, Rectangle bounds, long value, bool estimate, bool perUnit, int itemSize,bool wanted=false)
        {
            SlotFrame(g,bounds);
            bounds.Inflate(-5,0);
            if(wanted){
                WishStar(g,bounds.Left+5,bounds.Top+bounds.Height/2,7);
                bounds.X+=13;bounds.Width-=13;
            }
            Money(g,bounds,value,false,estimate?"~":"",perUnit?"/ea":"",itemSize);
        }
        static void Money(Graphics g, Rectangle bounds, long value, bool large, string prefix, string suffix, int itemSize=22)
        {
            using var fontStep=new PriceStep(Part.Fonts);
            ReadOnlySpan<long> part=stackalloc long[]{value/10000,value/100%100,value%100};
            using (var face = UiFont.Pixels(itemSize,UiFont.Weight.Semibold)) using (
                var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                fmt.LineAlignment = StringAlignment.Center;
                fmt.FormatFlags |= StringFormatFlags.NoWrap;
                int dot = large ? 21 : itemSize-2, gap = large ? 8 : 4;
                int space=large?4:2;
                float width = 0;
                if(prefix.Length>0)width+=g.MeasureString(prefix,face,1000,fmt).Width+3;
                if(suffix.Length>0)width+=g.MeasureString(suffix,face,1000,fmt).Width+3;
                for (int i = 0; i < 3; i++)
                    if (part[i] != 0 || value == 0 && i == 2)
                        width += dot + space + g.MeasureString(part[i].ToString(), face, 1000, fmt).Width + gap;
                width -= gap;
                var state = g.Save();
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                float scale = Math.Min(1, (bounds.Width - 4) / width);
                if(!large) scale=Math.Min(scale,(bounds.Height-6f)/dot);
                g.TranslateTransform(bounds.Left + (bounds.Width - width * scale) / 2, bounds.Top + bounds.Height / 2f);
                g.ScaleTransform(scale, scale);
                using var ink=new SolidBrush(Paper);
                float left = 0;
                if (prefix.Length > 0)
                {
                    g.DrawString(prefix, face, Brushes.Wheat, left, 0, fmt);
                    left += g.MeasureString(prefix, face, 1000, fmt).Width + 3;
                }
                for (int i = 0; i < 3; i++)
                {
                    if (part[i] == 0 && !(value == 0 && i == 2))
                        continue;
                    {
                        string s = part[i].ToString();
                        g.DrawString(s, face, ink, left, 0, fmt);
                        left += g.MeasureString(s, face, 1000, fmt).Width + space;
                        using(new PriceStep(Part.Bitmap))Coin(g,i,(int)Math.Round(left),-dot/2,dot);
                        left+=dot+gap;
                    }
                }
                if (suffix.Length > 0)
                    g.DrawString(suffix, face, Brushes.Wheat, left - gap + 3, 0, fmt);
                g.Restore(state);
            }
        }
        public void PaintPrices(Graphics g,bool live=false)
        {
            using var layoutStep=new PriceStep(Part.Layout);
            var shown=labels??this.shown;
            if (shown.Count == 0)
                return;
            var state = g.Save();
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            int left = 1006, right = 0;
            long sum = 0;
            bool estimate = false;
            using (var title=UiFont.Pixels(17,UiFont.Weight.Semibold))
            using(var muted=new SolidBrush(Muted))
            using(var center=new StringFormat {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center
            })
            {
                int offset = shown[0].panelOffset;
                int extent = depth;
                foreach (var tag in shown)
                    extent = Math.Max(extent, Math.Abs(tag.y - (533+offset)));
                int gridBottom = 639 + offset + extent;
                bool scrolling=viewportRow>0;
                bool inline=scrolling || extent>0;
                bool unified=inline && (!live || LootLabelsVisible);
                if(unified && !live)InventoryLayer.DrawLoot(g,shown);
                // Aim for 15 screen pixels while keeping the amount within its own column.
                int itemSize;
                using(var transform=g.Transform)
                    itemSize=ItemSize(transform.Elements[0]);
                lastDrop=inline?0:rasterSlide?MaxSlide:Drop;
                int pricesTop=gridBottom+12+lastDrop;
                using var thread=new Pen(Gold,2);
                foreach (var t in shown)
                {
                    Rectangle bar;
                    if(inline) {
                        // Keep the frame and the lower-right stack counter clear.
                        bar=InlineBar(t);
                    } else {
                        bar=new Rectangle(t.x,pricesTop,t.width,30);
                        if(IsFocus(t))
                            g.DrawLine(thread,t.x+t.width/2,t.y+106,t.x+t.width/2,pricesTop);
                    }
                    if(!unified && (!inline || (!t.behindTooltip && g.IsVisible(bar)))){
                        var price=LabelPrice(t.qty,t.UnitPrice);
                        ItemBar(g,bar,price.amount,t.product.name==KeyLabel,price.each,itemSize,MarkedMaterial(t.product.name));
                    }
                    if(!unified && IsFocus(t) && !t.behindTooltip)
                        g.DrawRectangle(thread,bar);
                    left = Math.Min(left, t.x);
                    right = Math.Max(right, t.x + t.width);
                    if (t.qty > 0)
                        sum += t.price;
                    if (t.qty > 0 && t.product.name == KeyLabel)
                        estimate = true;
                }
                using var totalStep=new PriceStep(Part.Totals);
                int half = Math.Max(halfWidth, Math.Max(560 - left, right - 560) + 22);
                int x = 560 - Math.Max(80, half), w = 2 * (560 - x);
                int y = scrolling ? 886 + offset : inline ? gridBottom+39 : pricesTop+43;
                using(new PriceStep(Part.TotalFrame))SlotFrame(g,new Rectangle(x,y,w,46));
                bool loading=revealed<displayTotal;
                string caption=loading ? revealed+" of "+displayTotal+" revealed" :
                    w<220 && shown.Count==1 ? "" : "Total value";
                int split=Math.Min(w/2,Math.Max(76,w-184));
                if(w>=220) split=Math.Max(126,split);
                if(loading && w<220) caption=revealed+" / "+displayTotal;
                using(new PriceStep(Part.TotalCaption))FaceText(g,caption,title,muted,new RectangleF(x+6,y,split-6,46),center);
                var moneyBounds=caption.Length==0?new Rectangle(x+8,y,w-16,46):new Rectangle(x+split,y,w-split-8,46);
                using(new PriceStep(Part.TotalMoney))
                if (shown.Exists(t => t.qty > 0))
                    Money(g,moneyBounds,sum,true,estimate ? "~" : "","");
                else
                    g.DrawString("—",title,muted,moneyBounds,center);
                if(craftItem!=null)
                    using(new PriceStep(Part.CraftPaint))DrawCraft(g,w,y+53);
            }
            g.Restore(state);
        }
    }
    class HudStyle
    {
        public static readonly string[] Families = { UiFont.FamilyName, "Segoe UI", "Tahoma", "Arial", "Georgia", "Verdana", "Cambria", "Constantia", "Palatino Linotype", "Bahnschrift", "Candara", "Trebuchet MS", "Sitka Display", Friz };
        public static readonly string[] Sides = { "Left", "Right", "Above" };
        public static readonly string[] Modes = { "Always", "Inventory + loot", "Inventory only", "Raid + panels" };
        public string family = UiFont.FamilyName, side = Sides[0];
        public int counter = 19, gains = 17;
        public bool bold, above, frame;
        public int mode, spacing=12, iconPercent=100, opacity=92, duration=2100;
        public bool names=true;
        public bool ShowIn(bool inventory,bool container)
        {
            return new PanelState(inventory,container).ShowsPanel(mode);
        }
        public bool ShowHud(bool inventory,bool container,bool raid) =>
            new PanelState(inventory,container).ShowsHud(mode,raid);
        public Font Face(int size)
        {
            if(family==UiFont.FamilyName || (family==Friz && frizFace==null))
                return UiFont.Pixels(size,bold?UiFont.Weight.Bold:UiFont.Weight.Regular);
            if(family!=Friz) return new Font(family,size,Weight,GraphicsUnit.Pixel);
            return new Font(frizFace,size,Embolden?FontStyle.Regular:Weight,GraphicsUnit.Pixel);
        }
        // Some private desktop fonts only ship a medium face.
        public bool Embolden { get { return bold && family==Friz && frizFace!=null && !frizFace.IsStyleAvailable(FontStyle.Bold); } }
        public FontStyle Weight { get { return bold ? FontStyle.Bold : FontStyle.Regular; } }
        public int Row { get { return gains+9; } }
        public int PopupWidth { get { return Math.Max(330,352*gains/17); } }
        public int IconSize { get { return (int)Math.Round(counter*iconPercent/100.0); } }
        public int HudHeight { get { return Math.Max(54,Math.Max(IconSize+12,counter*3/2+6)); } }
        public int HudWidth { get { return Math.Max(222,92 + 2*spacing + 3*IconSize + 6*(int)Math.Ceiling(counter*.70)); } }
        public string Encode()
        {
            return String.Join("|",family,counter,gains,bold,side,above,frame,mode,spacing,iconPercent,opacity,duration,names);
        }
        public static HudStyle Parse(string value)
        {
            var a = value.Trim().Split('|');
            var style = new HudStyle();
            if ((a.Length != 6 && a.Length != 7 && a.Length != 13) || (a.Length >= 7 && !bool.TryParse(a[6],out style.frame)) ||
                Array.IndexOf(Families,a[0]) < 0 || Array.IndexOf(Sides,a[4]) < 0 ||
                !int.TryParse(a[1],out style.counter) || style.counter < 10 || style.counter > 48 ||
                !int.TryParse(a[2],out style.gains) || style.gains < 10 || style.gains > 40 ||
                !bool.TryParse(a[3],out style.bold) || !bool.TryParse(a[5],out style.above))
                return new HudStyle();
            style.family = a[0];
            style.side = a[4];
            if(a.Length==13 && (
                !int.TryParse(a[7],out style.mode) || style.mode<0 || style.mode>=Modes.Length ||
                !int.TryParse(a[8],out style.spacing) || style.spacing<4 || style.spacing>28 ||
                !int.TryParse(a[9],out style.iconPercent) || style.iconPercent<70 || style.iconPercent>140 ||
                !int.TryParse(a[10],out style.opacity) || style.opacity<40 || style.opacity>100 ||
                !int.TryParse(a[11],out style.duration) || style.duration<1000 || style.duration>6000 ||
                !bool.TryParse(a[12],out style.names))) return new HudStyle();
            return style;
        }
        public bool GainsAbove(Rectangle h, Rectangle screen)
        {
            int reserve = Row*5 + 15;
            return above ? h.Top-screen.Top >= reserve : h.Bottom+reserve > screen.Bottom;
        }
        public Point Buttons(Rectangle h, Rectangle screen)
        {
            var strip=new Rectangle(PreferredButtons(h,screen),new Size(238,30));
            return ClearPanelHeaders(strip,screen,h);
        }
        Point PreferredButtons(Rectangle h,Rectangle screen)
        {
            int y = h.Top+(h.Height-30)/2;
            if (side=="Above" && h.Top-screen.Top>=38 && !GainsAbove(h,screen))
                return new Point(h.Left+(h.Width-238)/2,h.Top-38);
            bool leftFits = h.Left-screen.Left>=246;
            bool rightFits = screen.Right-h.Right>=246;
            if(!leftFits && !rightFits)
                return new Point(Math.Max(screen.Left,Math.Min(screen.Right-238,h.Left)),h.Top-screen.Top>=38?h.Top-38:h.Bottom+8);
            bool left = leftFits && (side!="Right" || !rightFits);
            return new Point(left ? h.Left-246 : h.Right+8,y);
        }
    }
    static readonly HudStyle standard = new HudStyle();
    static string StylePath { get { return Path.Combine(Path.GetDirectoryName(positionFile),"hud-style.txt"); } }
    void ApplyStyle(HudStyle style)
    {
        gain.Stop();
        hud.style = gain.style = style;
        if(newRun!=null)UpdateOverview();
        hud.FitDisplay(Screen.PrimaryScreen.Bounds.Height);
        hud.AlignDefault(Screen.PrimaryScreen.Bounds);
        hud.SetAlpha(style.opacity/100.0);
        var area = Screen.PrimaryScreen.Bounds;
        hud.KeepOnScreen(area);
        hud.Invalidate();
    }
    static int GainWidth(long value, int size)
    {
        value=Math.Abs(value);
        int width = size;
        foreach (long part in new[] { value / 10000, value / 100 % 100, value % 100 })
            if (part > 0)
                width += size + 7 + (int)Math.Ceiling(size*.72) * part.ToString().Length;
        return width - 6;
    }
    class Gain : Glass
    {
        public HudStyle style = standard;
        int RowHeight { get { return style.Row; } }
        readonly Timer animation = new Timer { Interval = 15 };
        readonly System.Diagnostics.Stopwatch age = new System.Diagnostics.Stopwatch();
        long lastUpdate;
        public bool IsDemo { get; private set; }
        long amount;
        public readonly List<KeyValuePair<string, long>> lines = new List<KeyValuePair<string, long>>();
        int anchor;
        public Gain()
        {
            Size = new Size(352, RowHeight);
            animation.Tick += delegate { Animate(); };
        }
        static double Ease(double t)
        {
            t = Math.Min(1, Math.Max(0, t));
            return t * t * (3 - 2 * t);
        }
        void Animate()
        {
            long now = age.ElapsedMilliseconds;
            long idle = now - lastUpdate;
            if (idle >= style.duration)
            {
                Stop();
                return;
            }
            Top = anchor + (int)Math.Round((amount<0?-9:9) * (1 - Ease(now / 310.0)));
            Opacity = .98 * Math.Min(Ease((now + 15) / 145.0), Ease((style.duration - idle) / 430.0));
        }
        public void Stop()
        {
            animation.Stop();
            age.Reset();
            IsDemo = false;
            Hide();
            amount = 0;
            lines.Clear();
        }
        public void Pop(Hud h, long delta, string source, bool demo = false)
        {
            if (!h.Visible || delta == 0)
                return;
            if (IsDemo != demo || (amount<0)!=(delta<0))
                Stop();
            IsDemo = demo;
            if (!age.IsRunning || age.ElapsedMilliseconds - lastUpdate >= style.duration-430 || lines.Count >= 30)
            {
                age.Restart();
                lines.Clear();
                amount = 0;
            }
            amount += delta;
            int index = lines.FindIndex(line => line.Key == source);
            if (index >= 0)
                lines[index] = new KeyValuePair<string, long>(source, lines[index].Value + delta);
            else
                lines.Add(new KeyValuePair<string, long>(source, delta));
            lastUpdate = age.ElapsedMilliseconds;
            Height = RowHeight * Math.Min(5, lines.Count);
            Align(h);
            if (!Visible) Show();
            Invalidate();
            animation.Start();
        }
        public static int AvailableWidth(HudStyle style,int left,int right)
        {
            return Math.Min(style.PopupWidth,Math.Max(style.HudWidth,right-left));
        }
        public void Align(Hud h)
        {
            var screen = Screen.FromControl(h).Bounds;
            Left=h.Left;
            Width=AvailableWidth(style,Left,screen.Right);
            Invalidate();
            anchor = style.GainsAbove(h.Bounds,screen) ? h.Top - Height - 12 : h.Bottom + 2;
            Animate();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                animation.Dispose();
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            PaintLines(e.Graphics);
        }
        public void PaintLines(Graphics g)
        {
            using (var face = style.Face(style.gains-1))
            using (var format = new StringFormat { LineAlignment = StringAlignment.Center,
                       FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                var state = g.Save();
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                int count = Math.Min(lines.Count, 5);
                long tail = 0;
                for (int i = 4; i < lines.Count; i++)
                    tail += lines[i].Value;
                // Keep the plus signs on the HUD's left edge and share one label column.
                int column=0;
                for(int i=0;i<count;i++)
                    column=Math.Max(column,GainWidth(i==4 && lines.Count>5 ? tail : lines[i].Value,style.gains));
                int label=Math.Max(0,Width-column-14);
                for (int i = 0; i < count; i++)
                {
                    bool more = i == 4 && lines.Count > 5;
                    long value = more ? tail : lines[i].Value;
                    string name = more ? (lines.Count - 4) + (value<0?" more losses":" more gains") : lines[i].Key;
                    var row = g.Save();
                    g.TranslateTransform(0,i*RowHeight);
                    DrawMoney(g,value,true,GainWidth(value,style.gains),RowHeight,style);
                    if(!style.names || label==0) { g.Restore(row); continue; }
                    g.DrawString(name, face, Brushes.Black, new RectangleF(column+11, 1, label, RowHeight), format);
                    Brush ink=value<0?Brushes.LightSalmon:Brushes.Ivory;
                    g.DrawString(name, face, ink, new RectangleF(column+10, 0, label, RowHeight), format);
                    if(style.Embolden) g.DrawString(name,face,ink,new RectangleF(column+11,0,label,RowHeight),format);
                    g.Restore(row);
                }
                g.Restore(state);
            }
        }
    }
    PriceLayer prices = new PriceLayer();
    Gain gain = new Gain();
    CheckBox showPrices = new PanelCheck { Checked = true, Text = "Container prices", FlatStyle = FlatStyle.Flat };
    CheckBox showGain = new PanelCheck { Checked = true, Text = "Loot gains", FlatStyle = FlatStyle.Flat };
    long confirmedLoot;
    bool awaitingGain;
    Bitmap labeled;
    readonly System.Text.StringBuilder containerText=new(512);
    Button exportLabels;
    string lastContainer = "", lastAcceptedRaw = "";
    static string trace = "";
    void UpdatePrices(Bitmap b)
    {
        pricing.Start(prices);
        try{ReadPrices(b);}
        finally{pricing.End(this);}
    }
    void ReadPrices(Bitmap b)
    {
        CheckClick();
        List<TagPrice> tags;
        using(new PriceStep(Part.Grid))tags = Inspect(b, prices.shown, ObserveContainer, GridCursor,Control.MouseButtons==MouseButtons.None,prices.Misses,prices.EmptySlots);
        if(ScanQuestLoot)QuestContainerSlots(tags);
        if(hoverEnabled.Checked && scrollRow==0 && Control.MouseButtons==MouseButtons.None)
            using(new PriceStep(Part.Hint))ContainerHint(b,tags,GridCursor);
        if(scrollRow!=0) clicked=null;
        if (clicked != null && tags.Exists(t => t.id != clicked.id))
            clicked = null;
        TagPrice removed=null;
        if (Control.MouseButtons == MouseButtons.Left)
        {
            Point cursor = GridCursor;
            removed=tags.Find(t=>new Rectangle(t.x,t.y,t.width,106).Contains(cursor));
            if(removed!=null){
                tags.Remove(removed);
                possibleFinal = true;
            }
        }
        var hoverPoint=GridCursor;
        bool showCraft=hoverEnabled.Checked && (Control.MouseButtons==MouseButtons.None || prices.OnRecipe(hoverPoint)) && scrollRow>=0;
        bool keep;
        using(new PriceStep(Part.Compare))keep=prices.KeepView(b,tags,hoverPoint,Control.MouseButtons!=MouseButtons.None,Environment.TickCount64);
        if(keep){
            pricing.same=prices.shown.Count;
            using(new PriceStep(Part.Craft))if(prices.SelectCraft(hoverPoint,showCraft,b) && !prices.ExpandLayer()){prices.RequestPaint(false);prices.Invalidate();}
            WatchLast(null);
            return;
        }
        bool hiddenBefore = !prices.Visible && prices.shown.Count > 0;
        using(new PriceStep(Part.Labels))prices.RefreshTags(b,tags,hoverPoint,showCraft,removed);
        WatchLast(scrollRow==0 && prices.SingleRepeated && prices.allItems==1 && !prices.shown[0].held ? prices.shown[0] : null);
        if (hiddenBefore && prices.Visible)
            WriteLog("PANEL restored hidden labels");
        using var logStep=new PriceStep(Part.Log);
        var text=containerText.Clear().Append(trace).Append(" | labels:");
        foreach(var t in prices.shown)
            text.Append(' ').Append(t.x).Append(',').Append(t.y).Append(' ').Append(t.product.name)
                .Append(" x").Append(t.qty).Append(" @").Append(t.UnitPrice).Append("c;");
        if(text.Equals(lastContainer.AsSpan()))return;
        string view=lastContainer=text.ToString();
        WriteLog("CONTAINER " + view);
        if(ReferenceEquals(b,liveFrame) && view.Contains(":unknown"))
            foreach(var slot in visibleSlots)
                if(slot.Width==218 && slot.X<1006 && view.Contains(" "+slot.X+","+slot.Y+":unknown"))
                    WriteLog("WIDE UNKNOWN "+slot+" "+SlotDetails(slot));
        if (prices.shown.Count == 0 && tags.Count > 0)
            return;
        using(new PriceStep(Part.ExportCopy))CopySnapshot(b,ref labeled);
        using var exportStep=new PriceStep(Part.ExportDraw);
        using (var g = Graphics.FromImage(labeled)) prices.PaintPrices(g);
        exportLabels.Enabled = true;
    }
    void ExportLabels()
    {
        if (labeled == null)
            return;
        try
        {
            Directory.CreateDirectory(folder);
            using (var d = new SaveFileDialog { InitialDirectory = folder, Title = "Last container with price labels",
                                                Filter = "PNG|*.png",
                                                FileName = "Container-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                                                           ".png" }) if (d.ShowDialog(this) == DialogResult.OK)
            {
                labeled.Save(d.FileName, System.Drawing.Imaging.ImageFormat.Png);
                status.Text = "Saved last container view with labels.";
            }
        }
        catch (Exception e)
        {
            status.Text = e.Message;
        }
    }
    Dictionary<string, int> gainCounts = new Dictionary<string, int>();
    long gainCash;
    int gainUnreadGear;
    // Keep the accepted rarity beside the name-based counts, including partial high-water marks.
    readonly Dictionary<string,Product> gainVariants=new();
    static bool VariantPrice(Product item)=>item!=null && sharedArt.ContainsKey(item) &&
        conflictingTitles.Contains(TitleKey(item.name));
    static Product ObservedVariant(string name,int count)
    {
        Product variant=null;
        foreach(var e in data.AllItems()){
            if(e.item?.name!=name)continue;
            if(e.count<1 || (variant!=null && variant!=e.item))return null;
            variant=e.item;
            count-=e.count;
        }
        return count==0?variant:null;
    }
    void RememberVariants(bool partial)
    {
        if(!partial)gainVariants.Clear();
        foreach(var e in data.AllItems()){
            if(!VariantPrice(e.item))continue;
            string name=e.item.name;
            if(!gainVariants.TryGetValue(name,out var prior))
                gainVariants[name]=ObservedVariant(name,gainCounts.GetValueOrDefault(name));
            else if(prior!=e.item)gainVariants[name]=null;
        }
    }
    long PouchGain => waitingPouch ? 0 : ReportCalculations.Gain(cash,initialCash);
    void RememberGain()
    {
        gainUnreadGear=data.unreadGear;
        gainCounts = new Dictionary<string, int>(counts);
        RememberVariants(false);
        gainCash = PouchGain;
    }
    string LossSource(long decrease)
    {
        // A persistent equipment warning does not invalidate a verified drop.
        // Newly obscured gear and unresolved transfers can mimic removals.
        if(decrease<=0 || missing!=0 || (data.unreadGear & ~gainUnreadGear)!=0 ||
           preview!=null || data.provisional || data.ambiguous)return null;
        string source=null;
        long removed=0;
        foreach(var pair in gainCounts) {
            counts.TryGetValue(pair.Key,out int current);
            start.TryGetValue(pair.Key,out int baseline);
            int lost=pair.Value-Math.Max(current,baseline);
            if(lost<=0)continue;
            var product=products.Find(p=>p.name==pair.Key);
            if(VariantPrice(product)){
                product=gainVariants.GetValueOrDefault(pair.Key);
                if(current>0 && product!=ObservedVariant(pair.Key,current))return null;
            }
            if(product==null || deferred.Contains(pair.Key))return null;
            removed+=(long)lost*product.UnitPrice;
            source=source==null?pair.Key:"Net loss";
        }
        return removed==decrease?source:null;
    }
    // When the tooltip hides the grid header, confirm only a previously accepted
    // new stack in the bag. Never derive new inventory state from a covered panel.
    bool VerifyPendingPickup(Bitmap frame)
    {
        if(start==null || data==null || data.full || !data.valid || data.provisional ||
            data.ambiguous || preview!=null || missing!=0 || !pouchKnown || loot<=confirmedLoot ||
            gainCash!=PouchGain || !PouchAnchor(frame,1314,139,KnownBagCapacity>=5))return false;
        foreach(var e in data.slots){
            var p=e.item;
            if(e.slot<1 || e.slot>data.capacity || p==null || e.count<1 ||
               (long)p.UnitPrice*e.count!=loot-confirmedLoot || deferred.Contains(p.name) ||
               gainCounts.GetValueOrDefault(p.name)!=0 || start.GetValueOrDefault(p.name)!=0 ||
               CountOf(p.name)!=e.count)continue;
            int x=1116+(e.slot-1)%10*112,y=731+(e.slot-1)/10*112;
            if(e.bounds!=new Rectangle(x,y,106,106) || y+106>frame.Height ||
               Edge(frame,x,y,106)<(ScaledInput(frame)?11:18) || EmptyCorners(frame,x,y,106) ||
               !Filled(frame,x,y,106) || Match(frame,x,y)!=p)continue;
            if(RaidAmount(frame,p,x+74,y+77)==e.count)return true;
        }
        return false;
    }
    void ConfirmGain()
    {
        awaitingGain = false;
        if (start == null || data.ambiguous)return;
        if(pendingInventory)CommitInventory(missing,"AUTO");
        if(data.provisional)return;
        bool partial = !pouchKnown || hud.caption.Contains("!") || data.slots.Exists(e => e.count < 1);
        long coinsNow = PouchGain;
        long amount = Math.Max(0, coinsNow - gainCash);
        var parts = new List<KeyValuePair<string, long>>();
        long coinGain = amount;
        long alreadyShown = 0;
        foreach (var kv in counts)
        {
            if (deferred.Contains(kv.Key)) continue;
            int baselineCount, previousCount;
            start.TryGetValue(kv.Key, out baselineCount);
            gainCounts.TryGetValue(kv.Key, out previousCount);
            int added = kv.Value - Math.Max(baselineCount, previousCount);
            if (added <= 0)
                continue;
            var product = kv.Key == KeyLabel ? AverageKey() : products.Find(p => p.name == kv.Key);
            if(VariantPrice(product)){
                product=ObservedVariant(kv.Key,kv.Value);
                if(previousCount>0 && product!=gainVariants.GetValueOrDefault(kv.Key))continue;
            }
            if (product != null)
            {
                long itemGain = (long)added * product.UnitPrice;
                amount += itemGain;
                if (preview != null && kv.Key == preview.product.name)
                {
                    int received = Math.Min(added, Math.Max(0, kv.Value - beforeClick));
                    alreadyShown = Math.Min(animatedEstimate, (long)received * product.UnitPrice);
                    itemGain -= alreadyShown;
                }
                if (itemGain > 0)
                    parts.Add(new KeyValuePair<string, long>(kv.Key, itemGain));
            }
        }
        long gross = amount;
        if (!partial)
        {
            if(showGain.Checked && amount==0 && confirmedLoot>loot) {
                string source=LossSource(confirmedLoot-loot);
                if(source!=null) {
                    gain.Pop(hud,loot-confirmedLoot,source);
                    WriteLog("LOSS  "+source+" -"+(confirmedLoot-loot)+"c");
                }
            }
            amount = Math.Min(amount, Math.Max(0, loot - confirmedLoot));
            RememberGain();
            confirmedLoot = loot;
        }
        else
        {
            foreach (var kv in counts)
            {
                int n;
                gainCounts.TryGetValue(kv.Key, out n);
                gainCounts[kv.Key] = Math.Max(n, kv.Value);
            }
            RememberVariants(true);
            gainCash = coinsNow;
            confirmedLoot = Math.Max(confirmedLoot, loot);
        }
        if (preview != null)
        {
            amount = Math.Max(0, amount - alreadyShown);
            int delta = CountOf(preview.product.name) - beforeClick;
            WriteLog("RECONCILE  " + preview.product.name + " observed delta=" + delta + " skipped popup=" + alreadyShown + "c");
            if (delta <= 0 && animatedEstimate > 0)
                gain.Stop();
            ClearPreview();
        }
        if (amount > 0 && showGain.Checked)
        {
            WriteLog("GAIN  +" + amount + "c partial=" + partial);
            // Preserve the net cap on scans that also contain removals.
            if (amount < gross - alreadyShown)
            {
                gain.Pop(hud, amount, "Net gain");
                WriteLog("GAIN SOURCE  Net gain +" + amount + "c");
                return;
            }
            if (coinGain > 0)
                parts.Insert(0, new KeyValuePair<string, long>("Coins", coinGain));
            foreach (var part in parts)
            {
                gain.Pop(hud, part.Value, part.Key);
                WriteLog("GAIN SOURCE  " + part.Key + " +" + part.Value + "c");
            }
        }
    }
    static System.Media.SoundPlayer alertSound;
    static void PlayAlert()
    {
        if(setup.Sound)PreviewAlert();
    }
    static void PreviewAlert()
    {
        try {
            if(alertSound==null) {
                var stream=Resource("notification");
                if(stream==null) return;
                alertSound=new System.Media.SoundPlayer(stream);
            }
            alertSound.Play();
        }
        catch(Exception ex) when(ex is IOException or InvalidOperationException or TimeoutException) {
            System.Diagnostics.Debug.WriteLine(ex.Message);
        }
    }
    partial class Hud : Form
    {
        public string caption = "Ctrl + F8";
        public long value;
        public bool locked = true;
        protected override void SetVisibleCore(bool value){
            base.SetVisibleCore(value && Bench!="F");
        }
        public bool pending;
        public long estimate, pickup;
        public bool pendingBox;
        protected override bool ShowWithoutActivation
        {
            get {
                return true;
            }
        }
        protected override CreateParams CreateParams
        {
            get {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000080 | (locked ? 32 : 0);
                // NOREDIRECTIONBITMAP for composition. Keep LAYERED + TRANSPARENT
                // while locked so hit testing passes through across process boundaries.
                cp.ExStyle |= modern ? 0x200000 | (locked?0x80000:0) : 0x80000;
                return cp;
            }
        }
        public void Lock(bool enable)
        {
            locked = enable;
            RecreateHandle();
            Invalidate();
        }
        Point drag;
        public HudStyle style = standard;
        bool defaultPosition;
        public static Point DefaultAnchor(Rectangle screen,Size size,bool status=false)
        {
            // Leave room for trader currency while displaying status text.
            int inset=Math.Max(0,(screen.Width-(int)Math.Round(screen.Height*16.0/9))/2);
            return new Point(Math.Max(screen.Left,screen.Right-inset-size.Width-44),screen.Top+(status?(int)Math.Round(screen.Height*145d/1440):85));
        }
        public void AlignDefault(Rectangle screen){
            if(defaultPosition)Location=DefaultAnchor(screen,Size,line.Length!=0);
        }
        public void KeepOnScreen(Rectangle screen){
            var point=new Point(Math.Max(screen.Left,Math.Min(screen.Right-Width,Left)),
                Math.Max(screen.Top,Math.Min(screen.Bottom-Height,Top)));
            Location=ClearPanelHeaders(new Rectangle(point,Size),screen);
        }
        public void RestorePosition()
        {
            defaultPosition=true;
            AlignDefault(Screen.PrimaryScreen.Bounds);
            try
            {
                var v = File.ReadAllLines(positionFile);
                var point = new Point(int.Parse(v[0]), int.Parse(v[1]));
                if (Screen.PrimaryScreen.Bounds.Contains(new Rectangle(point, Size))){
                    defaultPosition=false;
                    Location=ClearPanelHeaders(new Rectangle(point,Size),Screen.PrimaryScreen.Bounds);
                }
            }
            catch
            {
            }
        }
        public void SavePosition()
        {
            defaultPosition=false;
            try
            {
                UserData.Write(positionFile,Left+Environment.NewLine+Top+Environment.NewLine);
            }
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){WarnOnce("HUD position",e);}
        }
        public Hud()
        {
            modern=Bench=="G" || DefaultOn("LOOT_COMPOSITION");
            slide=new StatusSlide(this);
            beacon.Tick+=delegate {
                if(Environment.TickCount64-beaconStart>=2*Beat) beacon.Stop();
                Invalidate();
            };
            VisibleChanged+=delegate { if(!Visible) beacon.Stop(); };
            Disposed+=delegate { beacon.Dispose(); };
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            ConfigureWindow();
            FitDisplay(Screen.PrimaryScreen.Bounds.Height);
            StartPosition = FormStartPosition.Manual;
            MouseUp += delegate { if(!locked) SavePosition(); };
            MouseDown += delegate(object s, MouseEventArgs e)
            {
                drag = e.Location;
            };
            MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!locked && e.Button == MouseButtons.Left)
                {
                    var screen = Screen.PrimaryScreen.Bounds;
                    Location=HudPosition(new Point(Left+e.X-drag.X,Top+e.Y-drag.Y),Size,screen);
                }
            };
        }
        const string SpawnPrompt="Open your inventory to start tracking";
        const int Beat=810;
        readonly Timer beacon=new(){Interval=25};
        long beaconStart;
        string line="Open Tab or a loot panel";
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string message {
            get=>line;
            set {
                if(line==SpawnPrompt && value!=line) {
                    beacon.Stop();
                    slide.Reset();
                }
                bool reposition=defaultPosition && (line.Length==0)!=(value.Length==0);
                line=value;
                if(reposition)AlignDefault(Screen.PrimaryScreen.Bounds);
            }
        }
        public bool Prompting=>message==SpawnPrompt;
        public bool Pulsing=>beacon.Enabled;
        public void PromptAtSpawn(Action chime=null)
        {
            if(Prompting) return;
            slide.Reset();
            message=SpawnPrompt;
            Invalidate();
            if(!Visible || !locked) return;
            beaconStart=Environment.TickCount64;
            beacon.Start();
            (chime ?? PlayAlert)();
        }
        int statusPx;
        public void FitDisplay(int screenHeight)
        {
            // Size by height so a 32:9 desktop uses the same type as 16:9 at equal height.
            int px=Math.Clamp((int)Math.Round(screenHeight/72.0),18,32);
            if(px!=statusPx){statusPx=px;lastScene=null;}
            Size=new Size(Math.Max(style.HudWidth,14*px),Math.Max(style.HudHeight,px*3));
        }
        Rectangle MoneyBounds=>new((Width-style.HudWidth)/2,(Height-style.HudHeight)/2,style.HudWidth,style.HudHeight);
        Rectangle StatusBounds=>new((Width-14*statusPx)/2,(Height-3*statusPx)/2,14*statusPx,3*statusPx);
        int PromptX=>Width/2-(int)Math.Round(4.45*statusPx);
        public static void StatusShade(Graphics g,Rectangle bounds,bool alpha)
        {
            // Fade out entirely at the edges. Color-key windows use the glyph shadow only.
            if(!alpha)return;
            using var path=new System.Drawing.Drawing2D.GraphicsPath();
            path.AddEllipse(bounds);
            using var shade=new System.Drawing.Drawing2D.PathGradientBrush(path){
                CenterColor=Color.FromArgb(88,10,9,8),
                SurroundColors=new[]{Color.FromArgb(0,10,9,8)},
                FocusScales=new PointF(.45f,.34f)
            };
            g.FillPath(shade,path);
        }
        void StatusLine(Graphics g,string text,Rectangle bounds,int px,bool primary=true)
        {
            var state=g.Save();
            if(modern)g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using var face=UiFont.Pixels(px,UiFont.Weight.Semibold);
            float width=g.MeasureString(text,face).Width;
            using var fit=width>bounds.Width?UiFont.Pixels(px*bounds.Width/width,UiFont.Weight.Semibold):null;
            OverlayShadow(g,text,fit??face,bounds,primary,modern);
            OverlayText(g,text,fit??face,bounds,primary,Brushes.White);
            g.Restore(state);
        }
        void PaintPrompt(Graphics g)
        {
            PaintPromptText(g);
            double t=Math.Clamp((Environment.TickCount64-beaconStart)/(double)Beat,0,2);
            double glow=Pulsing?Math.Pow(Math.Sin(Math.PI*t),2):0;
            int x=PromptX,y=Height/2;
            using var halo=new SolidBrush(Color.FromArgb(95+(int)(124*glow),64+(int)(91*glow),22));
            int r=7+(int)Math.Round(8*glow);
            g.FillEllipse(halo,x-r,y-r,2*r,2*r);
            g.FillEllipse(Brushes.DarkOrange,x-5,y-5,10,10);
            g.FillEllipse(Brushes.Orange,x-3,y-3,6,6);
        }
        void PaintPromptText(Graphics g)
        {
            var rect=StatusBounds;
            StatusShade(g,rect,modern);
            int px=statusPx;
            var top=new Rectangle(rect.X+3*px,rect.Top,rect.Width-5*px,rect.Height/2+2);
            var bottom=new Rectangle(top.Left,rect.Top+rect.Height/2-2,top.Width,rect.Height/2);
            StatusLine(g,"In raid",top,px);
            StatusLine(g,"Tab or loot to track",bottom,(int)Math.Round(px*.8),false);
        }
        readonly StatusSlide slide;
        long displayedValue;
        bool displayedEstimate;
        protected override void OnPaint(PaintEventArgs e)
        {
            if(TracePaint==null || currentPanelMeter!=null){
                using var painting=new Measure(Stage.Hud);
                PaintHud(e);
                return;
            }
            // Paint dispatched by the message pump is outside synchronous scan work.
            var tick=System.Diagnostics.Stopwatch.GetTimestamp();
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            int before=Commits,uploads=Uploads;
            PaintHud(e);
            double ms=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;
            long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;
            if(TraceNext || ms>=SlowMs){
                TraceNext=false;
                double commit=Commits!=before ? renderer?.CommitMs??0 : 0;
                TracePaint(FormattableString.Invariant($"hudPaintQpc={tick} inclusiveMs={ms:F4} uiBytes={allocated} commitMs={commit:F4} uploads={Uploads-uploads} uploadMs={(Uploads!=uploads?renderer?.UploadMs??0:0):F4} renderer={Renderer}"));
            }
        }
        public Action<string> TracePaint;
        public bool TraceNext;
        void PaintHud(PaintEventArgs e)
        {
            string text=locked?message:"Drag to move  •  Lock HUD to finish";
            if(modern){PresentHud(text);return;}
            if(locked && Prompting) { PaintPrompt(e.Graphics); return; }
            if(locked && message.Length==0){
                displayedValue=value+estimate+pickup;
                displayedEstimate=estimate+pickup>0 || pendingBox;
                CounterBackground(e.Graphics,MoneyBounds,style,false);
            }
            if(!slide.Observe(text,ClientRectangle)){
                PaintLine(e.Graphics,text);
                return;
            }
            slide.Draw(e.Graphics,ClientRectangle,PaintLine);
        }
        void PaintLine(Graphics g,string text)
        {
            if(text.Length>0)
            {
                var plate=StatusBounds;
                plate.Inflate(0,-statusPx/2);
                StatusShade(g,StatusBounds,modern);
                plate.Inflate(-statusPx/2,0);
                StatusLine(g,text,plate,statusPx);
                return;
            }
            var bounds=MoneyBounds;
            var state=g.Save();
            g.TranslateTransform(bounds.Left,bounds.Top);
            DrawMoney(g,displayedValue,false,bounds.Width,bounds.Height,style,modern);
            if (displayedEstimate)
                using (var f = UiFont.Pixels(17,UiFont.Weight.Semibold)){
                    var mark=new Rectangle(6,bounds.Height-28,23,22);
                    if(style.mode==0)OverlayShadow(g,"~",f,mark,false,modern);
                    OverlayText(g,"~",f,mark);
                }
            g.Restore(state);
        }
    }
    Hud hud = new Hud();
    Label status, summary, totals;
    Button baseline, save;
    DataGridView table = new DataGridView();
    TextBox[] money = new TextBox[3];
    Bitmap last;
    bool busy, valid;
    Dictionary<string, int> start, counts;
    long initialCash, cash, total, loot;
    string folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "HUNGER Loot Tracker");
    static readonly Font AtlasBody=UiFont.Pixels(15);
    static readonly Color Gold = Color.FromArgb(229, 193, 128);
    static readonly Color Muted = Color.FromArgb(183,176,160);
    static readonly Color Paper = Color.FromArgb(244,238,225);
    static readonly Color Rail = Color.FromArgb(31,29,27);
    static readonly Color Surface = Color.FromArgb(37,34,32);
    Label runState;
    Label Caption(string text, int x, int y, int width, int h)
    {
        var l = new Label { Text = text, ForeColor = Paper, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };
        l.SetBounds(x, y, width, h);
        Controls.Add(l);
        return l;
    }
    sealed class PanelCheck : CheckBox
    {
        public PanelCheck() { Cursor=Cursors.Hand; DoubleBuffered=true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            if(Parent?.Name=="TrackerSettings") { PaintSettingSwitch(this,e.Graphics); return; }
            // Owner-drawn checkboxes may receive a buffer last painted by another control.
            g.Clear(Parent==null ? Surface : Parent.BackColor);
            var box=new Rectangle(2,(Height-15)/2,15,15);
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            using(var border=new Pen(hot?Paper:Checked?Gold:Muted))
                g.DrawRectangle(border,box);
            if(Checked) {
                using(var fill=new SolidBrush(Gold)) g.FillRectangle(fill,box);
                using(var pen=new Pen(Surface,2)) {
                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.DrawLines(pen,new[]{new Point(5,box.Top+7),new Point(8,box.Top+11),new Point(14,box.Top+4)});
                }
            }
            DashText(g,Text,new Rectangle(24,0,Width-24,Height),14,Enabled?AtlasPaper:AtlasSoft);
        }
    }
    sealed class PanelButton : Button
    {
        public PanelButton(){DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e)
        {
            bool hot=Enabled && (Focused || ClientRectangle.Contains(PointToClient(Cursor.Position)));
            if(Parent is Loot owner && !owner.developerMode &&
               (this==owner.filterButton || this==owner.shortcuts || this==owner.helpButton)){
                e.Graphics.Clear(AtlasInk);
                DashText(e.Graphics,Text,ClientRectangle,14,hot?AtlasGold:this==owner.filterButton?Color.Wheat:AtlasSoft,
                    false,false,this!=owner.shortcuts);
                return;
            }
            e.Graphics.Clear(Parent?.BackColor??AtlasInk);
            PaintLauncherButton(e.Graphics,ClientRectangle,Text,hot,Enabled,BackColor==Gold);
        }
    }
    Button ActionButton(string text, int x, int y, int w, EventHandler click)
    {
        var b = new PanelButton { Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                             BackColor = Rail, ForeColor = Paper };
        b.SetBounds(x, y, w, 36);
        b.Click += click;
        Controls.Add(b);
        return b;
    }
    // Snapshot only complete item groups. Never carry a vanished item forward.
    Dictionary<string, int> lastQuantity = new Dictionary<string, int>();
    void RememberQuantities()
    {
        if (start == null || origin == "FILE")
            return;
        var seen = new HashSet<string>();
        var missing = new HashSet<string>();
        foreach (var row in lines)
        {
            string name = row.Name;
            if (row.Key)
                name = KeyLabel;
            seen.Add(name);
            int n;
            if (!int.TryParse(row.Quantity, out n) || n < 1)
                missing.Add(name);
        }
        foreach (string name in new List<string>(lastQuantity.Keys))
            if (!seen.Contains(name))
                lastQuantity.Remove(name);
        foreach (var kv in counts)
            if (!missing.Contains(kv.Key))
                lastQuantity[kv.Key] = kv.Value;
    }
    bool pouchKnown, waitingPouch, partialStart;
    long savedCash;
    int missing;
    HashSet<string> deferred = new HashSet<string>();
    static string CoinFolder
    {
        get {
            return Path.Combine(Path.GetDirectoryName(positionFile), "Digits");
        }
    }
    void LearnCoins()
    {
        var reading=filePreview??data;
        if (last == null || reading?.valid!=true ||
            !InventoryValuation.TryPouch(money[0].Text,money[1].Text,money[2].Text,out _))
        {
            status.Text = "Enter the exact gold, silver and copper from the scan first.";
            return;
        }
        try
        {
            var pending = new Dictionary<int, byte[]>();
            for (int i = 0; i < 3; i++)
            {
                if (reading.coins[i] >= 0)
                    continue;
                int x = reading.cx + i * 107, y = reading.cy;
                if (x < 0 || y < 0 || x + 47 > last.Width || y + 29 > last.Height)
                    continue;
                var groups = new List<List<Point>>();
                var points = new List<Point>();
                for (int u = x; u < x + 47; u++)
                {
                    int before = points.Count;
                    for (int v = y; v < y + 29; v++)
                        if (Ink(last, u, v))
                            points.Add(new Point(u, v));
                    if (points.Count == before && before > 0)
                    {
                        groups.Add(points);
                        points = new List<Point>();
                    }
                }
                if (groups.Count != money[i].Text.Length || points.Count != 0)
                    continue;
                for (int k = 0; k < groups.Count; k++)
                {
                    var group = groups[k];
                    int digit = money[i].Text[k] - '0';
                    if (digit < 0 || digit > 9 || Recognize(group, true) >= 0 || group.Count < 20 || group.Count > 350)
                        continue;
                    int top = y + 29, bottom = y;
                    foreach (var p in group)
                    {
                        top = Math.Min(top, p.Y);
                        bottom = Math.Max(bottom, p.Y);
                    }
                    if (bottom - top < 15 || group[group.Count - 1].X - group[0].X > 15)
                        continue;
                    var bytes = new List<byte>();
                    foreach (var p in group)
                    {
                        bytes.Add((byte)(p.X - group[0].X));
                        bytes.Add((byte)(p.Y - top));
                    }
                    pending[digit] = bytes.ToArray();
                }
            }
            if (pending.Count == 0)
            {
                status.Text = "No new isolated coin digits found. Tracking continues.";
                return;
            }
            Directory.CreateDirectory(CoinFolder);
            foreach (var pair in pending)
                File.WriteAllBytes(Path.Combine(CoinFolder, pair.Key + ".bin"), pair.Value);
            lock(glyphs) LoadDigits();
            generation++;
            previous = "";
            WriteLog("LEARN  Coin digits: " + String.Join(",", pending.Keys));
            status.Text = "Saved " + pending.Count + " coin digit(s) locally. Reopen inventory to verify.";
        }
        catch (Exception e)
        {
            status.Text = "Digit training failed: " + e.Message;
        }
    }
    int pendingGear;
    bool pendingBoxStart,pendingSlingStart,containerStart;
    void ResolveStartingStacks()
    {
        if(start==null || origin=="FILE" || deferred.Count==0) return;
        // A single unreadable starting stack can share its name with other
        // stacks or gear. Wait for the whole group before valuing a surplus.
        foreach(string name in new List<string>(deferred)) {
            int amount=0;
            foreach(var row in lines) {
                if(row.Name!=name) continue;
                int n;
                if(!int.TryParse(row.Quantity,out n) || n<1 || n>9999) {
                    amount=0;
                    break;
                }
                amount+=n;
            }
            if(amount==0) continue;
            int original;
            start.TryGetValue(name,out original);
            start[name]=Math.Max(original,amount);
            deferred.Remove(name);
            WriteLog("DEFERRED BASELINE "+name+" x"+start[name]);
        }
    }
    void ResolveStartingGear()
    {
        if(start==null || origin=="FILE") return;
        bool box=pendingBoxStart && data.lockboxVisible &&
            !data.slots.Exists(e=>e.slot==100 && (e.item==null || e.count<1));
        bool sling=pendingSlingStart && data.slingVisible &&
            !data.slots.Exists(e=>e.slot>100 && (e.item==null || e.count<1));
        if(pendingGear==0 && !box && !sling)return;
        // A slot first seen after the baseline is uncertain. Only reserve newly visible units.
        var reserved=new Dictionary<string,int>();
        void Reserve(Entry e,string section){
            if(e.item==null || e.count<=0 || e.bounds.IsEmpty)return;
            string name=e.item.name;
            int previousCount,already,original;
            counts.TryGetValue(name,out previousCount);
            reserved.TryGetValue(name,out already);
            start.TryGetValue(name,out original);
            int visible=0;
            foreach(var item in data.AllItems())
                if(item.item!=null && item.item.name==name && item.count>0) visible+=item.count;
            int added=Math.Min(e.count,visible-previousCount-already);
            if(added<=0)return;
            reserved[name]=already+added;
            start[name]=original+added;
            WriteLog("GEAR BASELINE "+section+" "+name+" x"+added);
        }
        foreach(var e in data.equipped)
            if((pendingGear & (1<<e.slot))!=0)Reserve(e,GearLabel(e.slot));
        pendingGear &= data.unreadGear;
        // First sight of hidden storage is not evidence of a pickup.
        // Count only surplus copies so moving tracked loot never resets its value.
        if(box || sling){
            foreach(var e in data.slots)
                if((box && e.slot==100) || (sling && e.slot>100))
                    Reserve(e,e.slot==100?"lockbox":"sling");
            if(box)pendingBoxStart=false;
            if(sling)pendingSlingStart=false;
        }
    }
    void Calculate(bool pouchEdit=false)
    {
        using var sectionTiming=new Measure(Stage.Calculate);
        if (reported || ending || busy || (filePreview??data)?.valid!=true)
            return;
        busy = true;
        try
        {
            if(filePreview!=null){
                CalculatePreview();
                return;
            }
            bool estimated = InventoryValuation.Estimated(data.gearPartial,data.cachedBox,data.cachedSling,
                data.ambiguous,data.full,data.lockboxVisible,data.slingVisible);
            ResolveStartingGear();
            ResolveStartingStacks();
            bool held = false, averageKey=false;
            int issues = 0;
            counts = new Dictionary<string, int>(lines.Count);
            total = 0;
            cash = 0;
            loot = 0;
            netFinds.Clear();
            freeFinds.Clear();
            foreach (var row in lines)
            {
                string name = row.Name;
                int n, price, prior;
                if (start != null && origin != "FILE" && row.Quantity == "?" &&
                    lastQuantity.TryGetValue(name, out prior) && prior > 0 &&
                    InventoryValuation.TryPrice(row.Price,out price))
                {
                    int same = 0;
                    foreach (var other in lines)
                        if (other.Name == name)
                            same++;
                    if (same == 1)
                    {
                        int original;
                        start.TryGetValue(name, out original);
                        counts[name] = prior;
                        long retained=InventoryValuation.Copper(prior,price);
                        total += retained;
                        AddFind(name,prior-original,price);
                        row.Value = "~ " + FormatMoney(retained);
                        row.Ink = Color.Wheat;
                        held = estimated = true;
                        issues++;
                        continue;
                    }
                }
                if (!row.TryValue(out n,out price,out long value))
                {
                    issues++;
                    continue;
                }
                if (name == KeyLabel) averageKey=estimated=true;
                if (row.Key)
                    name = KeyLabel;
                int prev;
                counts.TryGetValue(name, out prev);
                counts[name] = prev + n;
                total += value;
                int old = 0;
                if (start != null)
                    start.TryGetValue(name, out old);
                if(!deferred.Contains(name))
                    AddFind(name,InventoryValuation.GainedUnits(n,old,prev),price);
            }
            bool ok = InventoryValuation.TryPouch(money[0].Text,money[1].Text,money[2].Text,out cash);
            pouchKnown = ok;
            if (ok)
            {
                if (origin != "FILE" && !waitingPouch)
                {
                    pickups.Pouch(origin=="EDIT"?0:cash-savedCash,DateTime.UtcNow);
                    SyncPickup();
                    savedCash = cash;
                }
                if (start != null && waitingPouch && origin == "EDIT")
                {
                    savedCash = initialCash = cash;
                    waitingPouch = false;
                    gainCash = 0;
                    WriteLog("POUCH BASELINE  First readable balance " + cash + "c. Earlier change unknown.");
                }
            }
            else
            {
                issues++;
                estimated = true;
                cash = savedCash;
            }
            total += cash;
            loot += PouchGain;
            missing = issues;
            valid = data.full;
            baseline.Enabled = valid;
            totals.Text = "Inventory   " + FormatMoney(total) + "       " +
                          (start == null ? "No baseline" : "Loot   " + FormatMoney(loot));
            status.Text = issues > 0 ? issues + " unresolved. Edit the missing values or scan again."
                                     : "L = Lockbox    S = Sling    T = Toolbelt    E = Equipment    * = Cached";
            // Correcting coins is not evidence for the items in the same scan.
            bool keepPending = pendingInventory && origin=="EDIT" && pouchEdit;
            if (keepPending)
            {
                if (ok) {
                    settledValue += PouchGain - settledPouch;
                    settledPouch = PouchGain;
                    confirmedLoot = Math.Max(0,confirmedLoot-gainCash) + PouchGain;
                    gainCash = PouchGain;
                }
            }
            else if (origin != "AUTO")
            {
                ClearPreview();
                RememberGain();
                confirmedLoot = loot;
                awaitingGain = false;
            }
            if (held && origin == "AUTO")
                WriteLog("HELD  Keeping last valid count for missing quantity");
            if (held)
                status.Text = "~ Last known quantity retained. Scan again or edit Qty.";
            if (!ok)
                status.Text = "Pouch unreadable. Item tracking active. Correct ? and click Learn coins.";
            if (partialStart && issues == 0)
                status.Text = containerStart ? "Tracking from loot panel. Open Tab to check stored gear." :
                    "Partial starting inventory. Check the log for missing baseline values.";
            estimated |= partialStart;
            if (data.provisional)
                status.Text = "L?   Possible transfer or drop. Open full inventory to verify.";
            RememberQuantities();
            // Recompute for each accepted scan. Recovered reads do not leave a warning behind.
            valueNote = !pouchKnown ? "The final coin balance could not be verified." :
                held ? "An unreadable stack uses its last known count." :
                issues>0 ? "Some items or stack counts could not be read." :
                data.provisional || data.ambiguous ? "An inventory transfer could not be confirmed." :
                data.gearPartial ? "Some equipment or toolbelt slots could not be verified." :
                data.cachedBox || data.cachedSling ? "Some stored gear uses the last available scan." :
                data.full && (!data.lockboxVisible || !data.slingVisible) ? "The sling or lockbox could not be checked." :
                containerStart ? "Tracking started while looting. Hidden starting gear was estimated." :
                partialStart ? "The starting inventory was incomplete." :
                averageKey && netFinds.ContainsKey(KeyLabel) ? "An unidentified epic key uses an average price." : "";
            uncertain = valueNote.Length>0;
            PresentLines();
            if (!keepPending && (!pendingInventory || origin!="AUTO"))CommitInventory(issues,origin);
            else if(origin=="AUTO" && preview is {qty:>0,held:false} && !data.ambiguous && !data.provisional && issues==0 &&
                CountOf(preview.product.name)-beforeClick==preview.qty)
                RecordPreviewPickup(preview);
            using(new Measure(Stage.LogReading))LogReading(issues, estimated);
            // A new reading replaces the estimate immediately. Keep its popup receipt until stable.
            using var updateTiming=new Measure(Stage.HudUpdate);
            hud.estimate = 0;
            runState.Text = start == null ? "No baseline" : "Run value";
            hud.pendingBox = data.provisional;
            hud.value = start == null ? total : loot;
            Invalidate(developerMode ? new Rectangle(696, 90, 310, 110) : new Rectangle(0,65,ClientSize.Width,86));
            hud.caption =
                (start == null ? "BAG + COIN" : "LOOT") + (uncertain ? " ~" : "") + (issues > 0 && !held ? " !" : "");
            hud.Invalidate();
        }
        finally
        {
            busy = false;
        }
    }
    void SetBase(bool fromContainer=false,bool stablePouch=true)
    {
        using var sectionTiming=new Measure(Stage.Baseline);
        if(currentPanelMeter!=null)hud.TraceNext=true;
        // Only the explicit "Replace the current baseline?" action adopts a preview.
        if(filePreview!=null){
            if(!filePreview.full || reported || ending)return;
            data=filePreview;
            filePreview=null;
            candidate=previous="";
            origin="FILE";
            Calculate();
        }
        if (!valid && !(fromContainer && data!=null && data.valid && !data.full))
            return;
        lastQuantity.Clear();
        resultSequence.Clear();
        resultSequence.prompted=DialogResult.None;
        pendingMinutes=confirmedMinutes=-1;
        runStarted = DateTime.UtcNow;
        pickupCounts.Clear();
        pendingInventory=false;
        settledInventory=null;
        start = new Dictionary<string, int>(counts);
        ForgetBoxMove();
        pendingTitleLoot=null;
        startingIcons.Clear();
        foreach(var e in data.slots)if(e.sharedIcon!=null)startingIcons.Add(e.sharedIcon);
        pickups=new PickupPreview();
        hud.pickup=0;
        unreadableFrames=0;
        retryingTransfer=inferredBox=false;
        waitingPouch = !pouchKnown || !stablePouch;
        initialCash = waitingPouch ? 0 : cash;
        if(!waitingPouch)savedCash=initialCash;
        firstBag=null;
        containerStart=fromContainer;
        pendingBoxStart=fromContainer && !data.lockboxVisible;
        pendingSlingStart=fromContainer && !data.slingVisible;
        partialStart = missing > 0 || data.gearPartial || fromContainer;
        pendingGear=data.unreadGear;
        deferred.Clear();
        foreach (var row in lines)
        {
            string key = row.Name;
            if (key != "Unknown" && row.Quantity == "?")
                deferred.Add(key);
        }
        confirmedLoot = 0;
        awaitingGain = false;
        gain.Stop();
        origin = "BASELINE";
        Calculate();
        if (!partialStart)
            status.Text = "Tracking active. Open inventory to update.";
        hud.message = hud.Prompting ? "" : "Tracking active";
        confirmed = DateTime.UtcNow.AddSeconds(1.6);
        hud.Invalidate();
    }
    void Record(Bitmap shot, string source = "MANUAL",bool compareFiles=false)
    {
        if (reported || ending) return;
        float ratio=DisplayScale(shot.Size);
        // Preserve the original manual grid search for cropped screenshots.
        using(var normalized=ratio==0 || shot.Size==new Size(2560,1440) ? null : NormalizeShot(shot)) {
            var input=normalized ?? shot;
            int preset=normalized==null ? 0 : Header(input,88,168) ? 12 : Header(input,1098,674) ? 10 : 0;
            string label=ReadPanel(input,preset,out var reading);
            ReadGear(input,reading,null);
            ApplyShot(shot,source,label,reading,compareFiles);
        }
    }
    void ApplyShot(Bitmap shot,string source,string text,Reading reading,bool compareFiles=false)
    {
        bool previewOnly=source=="FILE" && start!=null && !compareFiles;
        if(previewOnly && (!reading.valid || reading.capacity<2)){
            status.Text=text+". Showing last successful scan.";
            return;
        }
        var snapshot=new Bitmap(shot);
        last?.Dispose();
        last=snapshot;
        save.Enabled=true;
        if(previewOnly){
            filePreview=reading;
            baseline.Enabled=reading.full;
            ShowReading(text,reading);
            return;
        }
        candidate=previous="";
        data=reading;
        if (data.valid && data.capacity >= 2)
        {
            Sections(data);
            hud.pending = false;
        }
        else
            data.valid = false;
        origin = source;
        Display(text);
    }
    void Display(string text)
    {
        using var sectionTiming=new Measure(Stage.Display);
        filePreview=null;
        if(!hud.Prompting) hud.message = "";
        valid = false;
        baseline.Enabled = false;
        if (!data.valid)
        {
            WriteLog(origin + " FAILED  " + text);
            origin = "EDIT";
            status.Text = text + ". Showing last successful scan.";
            hud.caption = "LAST SCAN !";
            hud.Invalidate();
            return;
        }
        ShowReading(text,data);
    }
    void ShowReading(string text,Reading reading)
    {
        busy=true;
        try{
            summary.Text=text;
            PrepareLines(reading);
            for(int i=0;i<3;i++)
                money[i].Text=reading.coins[i]<0?"?":reading.coins[i].ToString();
        }finally{busy=false;}
        Calculate();
    }
    void Open(string file,bool compareFiles=false)
    {
        try
        {
            using (var b = new Bitmap(file)) Record(b, "FILE",compareFiles);
        }
        catch (Exception ex)
        {
            status.Text = ex.Message;
        }
    }
    void ScanScreen()
    {
        if(NeedsCharacter)return;
        double alpha = Opacity;
        try
        {
            Opacity = 0;
            hud.SetAlpha(0);
            System.Threading.Thread.Sleep(60);
            var rect = Screen.PrimaryScreen.Bounds;
            using (Bitmap b = new Bitmap(rect.Width, rect.Height))
            {
                using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
                Record(b);
            }
        }
        catch (Exception ex)
        {
            status.Text = ex.Message;
        }
        finally
        {
            Opacity = alpha;
            hud.SetAlpha(hud.style.opacity/100.0);
        }
    }
    bool overlayEnabled=!File.Exists(HiddenOverlayPath);
    bool developerMode, journalError;
    readonly Dictionary<Control,Rectangle> advancedLayout=new Dictionary<Control,Rectangle>();
    readonly Dictionary<Control,Rectangle> homeLayout=new Dictionary<Control,Rectangle>();
    readonly List<Expedition> journal=new List<Expedition>();
    readonly Button[] reports=new Button[18];
    Button newRun;
    Button modeButton;
    readonly List<ValueMark> homeMarks=new List<ValueMark>();
    ValueMark homeTip;
    ExtractionStats lifetime;
    // Keep history.txt compatible. The log stores the reason immediately before REPORT.
    Button helpButton;
    static string GuideFile { get { return Path.Combine(Path.GetDirectoryName(positionFile),"guide-seen.txt"); } }

    void RemoveSavedRun(Expedition run)
    {
        string path=Path.Combine(reportFolder,"history.txt");
        var lines=new List<string>(File.ReadAllLines(path));
        if(!lines.Contains(run.Record()) || !System.Text.RegularExpressions.Regex.IsMatch(run.id,@"^Run-[0-9a-fA-F-]+$"))
            throw new IOException("The history changed. Select the expedition again.");
        lines.RemoveAll(line=>line.StartsWith(run.id+"|",StringComparison.OrdinalIgnoreCase));
        string report=Path.Combine(reportFolder,run.id+".png");
        FlushPng();
        string tmp=Path.Combine(reportFolder,Guid.NewGuid().ToString("N")+".tmp");
        string backup=tmp+".bak";
        try {
            File.WriteAllLines(tmp,lines);
            File.Replace(tmp,path,backup);
            try { File.Delete(report); }
            catch { File.Replace(backup,path,null); throw; }
        } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        ForgetReportWrites(run.id);
        try { File.Delete(Path.Combine(reportFolder,run.id+".details")); }
        catch(IOException) { WriteLog("Could not remove details for "+run.id); }
        catch(UnauthorizedAccessException) { WriteLog("Could not remove details for "+run.id); }
        try { File.Delete(TimeFile(reportFolder,run.id)); }
        catch(IOException) { WriteLog("Could not remove duration for "+run.id); }
        catch(UnauthorizedAccessException) { WriteLog("Could not remove duration for "+run.id); }
        try { File.Delete(LootPath(report)); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){WriteLog("Could not remove item list for "+run.id);}
        if(recentList?.Record==run.Record())recentList=null;
        if(reported && lastReport==report) { ResetRun(); readyForBag=false; }
        File.Delete(backup);
    }
    void OpenReports() { FlushPng(); OpenLocalFolder(reportFolder); }
    void OpenDiagnostics() { OpenLocalFolder(IssueFolder); }
    void SetDeveloper(bool show)
    {
        if(show && NeedsCharacter)return;
        SuspendLayout();
        if(show && !developerMode) normalHome=WindowState==FormWindowState.Normal?ClientSize:Size.Empty;
        developerMode=AllowDrop=show;
        if(show){AtlasVisible(false);WindowState=FormWindowState.Normal;}
        MinimumSize=SizeFromClientSize(show?new Size(1024,754):new Size(826,572));
        if(show) {
            shareRecap.Visible=older.Visible=newer.Visible=false;
            shortcuts.Visible=filterButton.Visible=bestLink.Visible=false;
        }
        if(helpButton!=null) helpButton.Visible=!show;
        if(!show) {
            table.EndEdit();
            if(!hud.locked) {
                hud.Lock(true);
                foreach(Control c in Controls) if(c.Text=="Lock HUD") c.Text="Move HUD";
            }
        }
        var screen=Screen.FromControl(this).WorkingArea;
        ClientSize=show?new Size(1024,754):normalHome.IsEmpty?
            new Size(Math.Min(1250,screen.Width-65),Math.Min(856,screen.Height-75)):normalHome;
        foreach(var pair in advancedLayout) {
            var c=pair.Key;
            c.Visible=show || homeLayout.ContainsKey(c);
            if(show) c.Bounds=pair.Value;
            else if(homeLayout.ContainsKey(c)) c.Bounds=homeLayout[c];
        }
        modeButton.Text=show?"Back to overview":"Developer options";
        modeButton.SetBounds(show?424:618,show?704:603,show?244:174,36);
        modeButton.Visible=show;
        UpdateOverview();
        modeButton.BringToFront();
        foreach(var pair in advancedLayout)
            if(pair.Key is Label && pair.Value.Y==704) pair.Key.Width=show?390:pair.Value.Width;
        for(int i=0;i<reports.Length;i++) reports[i].Visible=!show && i<journal.Count;
        if(Visible) {
            var area=Screen.FromControl(this).WorkingArea;
            Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
        }
        ResumeLayout();
        if(!show) SelectPage(page);
        Invalidate();
    }
    Loot()
    {
        hover.WaitForBid=PrepareHoverBid;
        // Keep OCR, F7 and crafting active without opening a second vendor window
        // while the first inline frame is being prepared or a tooltip covers it.
        hover.HasInlinePrice=e=>setup.InventoryPrices && !inventoryLayerFailed &&
            (inventoryLayer?.Covers(e)==true || (hud.locked && e.slot>0 && e.slot<100));
        prices.PriceWarning=WriteLog;
        prices.SlideShown=RaiseBid;
        hud.TracePaint=line=>inventoryLog.Add(line);
        prices.SlotCache=pricing.slots;
        prices.PaintTrace=priceLog.Add;
        prices.SlowPaint=(tick,ms,detail)=>spikes.Add(FormattableString.Invariant(
            $"PRICE PAINT qpc={tick} hz={System.Diagnostics.Stopwatch.Frequency} ms={ms:F3} duringScan={scanning} {detail}"));
        MouseMove+=delegate(object sender,MouseEventArgs e) {
            var hit=developerMode?null:ValueMark.Hit(homeMarks,e.Location);
            if(hit!=homeTip) { homeTip=hit; Invalidate(); }
        };
        MouseLeave+=delegate { if(homeTip!=null) { homeTip=null; Invalidate(); } };
        hover.VisibleChanged += delegate {
            WriteLog("HOVER " + (hover.Visible ? "SHOW " : "HIDE ") + hover.Description +
                " reason=" + hoverReason + " " + hoverGrid + " " + hoverInfo);
        };
        try { if (File.Exists(StylePath)) ApplyStyle(HudStyle.Parse(File.ReadAllText(StylePath))); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        hud.RestorePosition();
        actions.Attach(moveAction,eyeAction,finishAction,resetAction,hideAction);
        actions.TracePaint=inventoryLog.Add;
        dragTimer.Tick+=delegate {TrackMove();};
        moveAction.MouseDown += delegate(object sender, MouseEventArgs e) {
            var window=GetForegroundWindow();
            if(e.Button!=MouseButtons.Left || !moveAction.Visible || window!=gameWindow ||
               !HungerFocused(window) || !Probe(88,168))return;
            BeginMove(Cursor.Position,window);
            moveAction.Capture=true;
        };
        moveAction.MouseMove += delegate {TrackMove();};
        moveAction.MouseCaptureChanged += delegate {TrackMove();};
        moveAction.MouseUp += delegate(object sender, MouseEventArgs e) {
            if(e.Button==MouseButtons.Left)TrackMove(released:true);
        };
        eyeAction.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button==MouseButtons.Left && inventoryOpen && GetForegroundWindow()==gameWindow && Probe(88,168))
                ToggleFrame();
        };
        hideAction.MouseClick += delegate(object sender, MouseEventArgs e) {
            if(e.Button==MouseButtons.Left && inventoryOpen && overlayEnabled && GetForegroundWindow()==gameWindow && Probe(88,168))
                Toggle();
        };
        restoreAction.MouseClick += delegate(object sender, MouseEventArgs e) {
            if(e.Button==MouseButtons.Left && inventoryOpen && !overlayEnabled && GetForegroundWindow()==gameWindow && Probe(88,168))
                Toggle();
        };
        finishAction.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) RaidClick(true);
        };
        resetAction.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) RaidClick(false);
        };
        Text = Brand+" by Wigbolt";
        ClientSize = new Size(1024, 754);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        DoubleBuffered = true;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        BackColor = Color.FromArgb(19,16,15);
        ForeColor = Paper;
        Font = UiFont.Pixels(15);
        Caption("H U N G E R", 94, 13, 253, 35).Font = UiFont.Pixels(25);
        Heading("B U D D Y    /    1.0 RC120", 96, 47, 300);
        automatic.SetBounds(726, 25, 122, 34);
        Controls.Add(automatic);
        automatic.CheckedChanged += delegate
        {
            candidate = previous = "";
            DismissPrices();
            gain.Stop();
            WriteLog("AUTO enabled=" + automatic.Checked);
            status.Text = automatic.Checked ? "Auto scan on. Focus HUNGER to resume." : "Auto scan off. Use Ctrl + F8.";
        };
        endRaid = ActionButton("End raid", 424, 24, 132, delegate { SaveReport(); });
        ActionButton("Reports", 566, 24, 127, delegate { OpenReports(); });
        ActionButton("New run", 860, 24, 136, delegate { ResetRun(); });
        Paint += delegate(object o, PaintEventArgs e)
        {
            var g = e.Graphics;
            if(!developerMode) { PaintHome(g); return; }
            using (var side = new SolidBrush(Rail))
            using (var trim = new Pen(Color.FromArgb(66, 78, 72)))
            using (var accent = new Pen(Gold))
            {
                g.FillRectangle(side, 696, 86, 328, 668);
                g.DrawIcon(Icon, new Rectangle(28, 16, 52, 52));
                g.DrawLine(trim, 0, 85, 1024, 85);
                g.DrawLine(accent, 28, 85, 142, 85);
                g.DrawLine(trim, 696, 86, 696, 754);
                foreach (int y in new[] { 207, 393, 523, 642 })
                    g.DrawLine(trim, 724, y, 996, y);
                g.DrawLine(trim, 28, 598, 668, 598);
                for (int i = 0; i < 3; i++)
                    Coin(g, i, 35 + 122 * i, 549, 22);
                var state = g.Save();
                g.TranslateTransform(708, 137);
                DrawMoney(g, hud.value, false, 304, 54);
                g.Restore(state);
            }
        };
        Caption("Inventory", 26, 100, 236, 48).Font = UiFont.Pixels(24,UiFont.Weight.Bold);
        summary = Caption("Open Tab or a loot panel to begin.", 300, 98, 368, 54);
        summary.TextAlign = ContentAlignment.MiddleRight;
        summary.ForeColor = Muted;
        runState = Heading("Waiting for inventory", 724, 106, 270);
        Heading("O V E R L A Y", 724, 220, 128);
        ActionButton("Customize HUD", 864, 212, 132, delegate {
            using (var dialog = StyleDialog()) dialog.ShowDialog(this);
        });
        Heading("S C A N S", 724, 404, 260);
        Heading("D I A G N O S T I C S", 724, 534, 268);
        Heading("S H O R T C U T S", 724, 654, 260);
        Caption("Ctrl + F8     Scan      ·      Ctrl + F9     HUD", 724, 676, 278, 26).Font = UiFont.Pixels(12);
        table.SetBounds(28, 162, 640, 342);
        table.BackgroundColor = Surface;
        table.DefaultCellStyle.SelectionForeColor = Color.White;
        table.Paint += delegate(object sender, PaintEventArgs args) {
            if (table.Rows.Count != 0) return;
            var g = args.Graphics;
            using (var title = UiFont.Pixels(21))
            using (var brush = new SolidBrush(Gold))
            using (var format = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawIcon(Icon, new Rectangle(294, 109, 52, 52));
                g.DrawString("Ready for an expedition", title, brush, 320, 180, format);
                g.DrawString("Open your inventory in HUNGER or drop a screenshot here.", Font, Brushes.Gainsboro, 320, 222, format);
            }
        };
        table.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        table.EnableHeadersVisualStyles = false;
        table.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(52,48,42);
        table.ColumnHeadersDefaultCellStyle.ForeColor = Color.Wheat;
        table.ColumnHeadersDefaultCellStyle.Font = UiFont.Pixels(14,UiFont.Weight.Semibold);
        table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        table.ColumnHeadersHeight = 34;
        table.RowTemplate.Height = 28;
        table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        table.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(42,39,35);
        table.BorderStyle = BorderStyle.None;
        table.AllowUserToAddRows = table.AllowUserToDeleteRows = table.RowHeadersVisible = false;
        table.DefaultCellStyle.BackColor = Color.FromArgb(37,34,32);
        table.DefaultCellStyle.ForeColor = Color.WhiteSmoke;
        table.DefaultCellStyle.SelectionBackColor = Color.FromArgb(85,71,48);
        table.GridColor = Color.FromArgb(57,53,48);
        string[] headers = { "Slot", "Item", "Qty", "Each (c)", "Value" };
        int[] widths = { 58, 242, 64, 98, 156 };
        for (int i = 0; i < 5; i++)
        {
            table.Columns.Add("C" + i, headers[i]);
            table.Columns[i].Width = widths[i];
            table.Columns[i].ReadOnly = i == 0 || i == 4;
            table.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        table.CurrentCellDirtyStateChanged += delegate
        {
            if (!busy && table.CurrentCell is DataGridViewComboBoxCell && table.IsCurrentCellDirty)
                table.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        table.CellValueChanged += (_,ev)=>EditLine(ev.RowIndex,ev.ColumnIndex);
        table.VisibleChanged += (_,_)=>{if(table.Visible && rebuildGrid)PresentLines();};
        table.Columns[4].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        table.DefaultCellStyle.Padding = new Padding(6,0,0,0);
        table.ColumnHeadersDefaultCellStyle.Padding = new Padding(6,0,0,0);
        Controls.Add(table);
        for (int i = 0; i < 3; i++)
        {
            int x = 14 + 122 * i;

            money[i] = new TextBox { MaxLength = 4,
                                     BackColor = BackColor,
                                     ForeColor = Color.Ivory,
                                     BorderStyle = BorderStyle.FixedSingle,
                                     Font = UiFont.Pixels(17),
                                     TextAlign = HorizontalAlignment.Center };
            money[i].SetBounds(x + 57, 546, 60, 28);
            Controls.Add(money[i]);
            money[i].TextChanged += delegate
            {
                Calculate(pouchEdit:true);
            };
        }
        baseline = ActionButton("Set baseline", 519, 542, 149, delegate {
            if (start == null || MessageBox.Show(this, "Replace the current baseline?", "New run",
                                                 MessageBoxButtons.YesNo) == DialogResult.Yes)
                SetBase();
        });
        Heading("C O I N   P O U C H", 26, 511, 240);
        foreach (var check in new[] { automatic, showPrices, showGain, captureIssues })
        {
            check.FlatStyle = FlatStyle.Standard;
            check.BackColor = Color.Transparent;
            check.ForeColor = Paper;
            check.Font = UiFont.Pixels(14);
            check.UseCompatibleTextRendering=true;
        }
        baseline.Enabled = false;
        totals = Caption("Waiting for scan", 26, 610, 642, 38);
        totals.ForeColor = Color.Wheat;
        totals.Font = UiFont.Pixels(17);
        status = Caption("Minimize this window to keep only the overlay visible.", 26, 651, 640, 46);
        ActionButton("Open image", 724, 432, 132, delegate {
            using (var d = new OpenFileDialog {
                InitialDirectory = folder, Title = "Open inventory screenshot",
                Filter = "Screenshots|*.png;*.jpg;*.jpeg;*.bmp"
            }) if (d.ShowDialog(this) == DialogResult.OK) Open(d.FileName);
        });
        save = ActionButton("Save scan", 864, 432, 132, delegate {
            try
            {
                Directory.CreateDirectory(folder);
                using (var d = new SaveFileDialog { InitialDirectory = folder, Title = "Save full screen capture",
                                                    Filter = "PNG|*.png",
                                                    FileName = "Hunger-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                                                               ".png" }) if (d.ShowDialog(this) == DialogResult.OK)
                {
                    last.Save(d.FileName, System.Drawing.Imaging.ImageFormat.Png);
                    folder = Path.GetDirectoryName(d.FileName);
                    status.Text = "Saved " + Path.GetFileName(d.FileName);
                }
            }
            catch (Exception ex)
            {
                status.Text = ex.Message;
            }
        });
        save.Enabled = false;
        ActionButton("Toggle overlay", 724, 296, 132, delegate { Toggle(); });
        ActionButton("Move HUD", 864, 296, 132, delegate(object s, EventArgs e) {
            if (!hud.Visible)
                hud.Show();
            DismissPrices();
            hud.Lock(!hud.locked);
            ((Button)s).Text = hud.locked ? "Move HUD" : "Lock HUD";
        });
        Caption("Base prices via MetaForge   •   Edit item, quantity or unit price to correct a scan.", 26, 704, 640,
                30)
            .Font = UiFont.Pixels(12);
        logLabel = Caption("", 724, 702, 270, 28);
        if(!NeedsCharacter)BeginLog();
        ActionButton("Open log", 724, 597, 112, delegate {
            try
            {
                hubPerf.Drain();
                System.Diagnostics.Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"), Convert.ToChar(34) + logFile + Convert.ToChar(34));
            }
            catch
            {
                status.Text = "Could not open log.";
            }
        });
        exportLabels = ActionButton("Save labels", 724, 475, 272, delegate { ExportLabels(); });
        exportLabels.Enabled = false;
        logLabel.Font = UiFont.Pixels(12);
        showPrices.SetBounds(724, 249, 156, 32);
        showGain.SetBounds(880, 250, 116, 32);
        ActionButton("Learn coins", 394, 542, 115, delegate { LearnCoins(); });
        Controls.Add(showPrices);
        Controls.Add(showGain);
        captureIssues.SetBounds(724, 559, 277, 32);
        Controls.Add(captureIssues);
        captureIssues.CheckedChanged += delegate {
            lastIssue.Clear();
            visibleSlots.Clear();
            captureFailed = false;
            ClearShots();
            Invalidate();
            WriteLog("DIAGNOSTICS enabled=" + captureIssues.Checked);
        };
        ActionButton("Open diagnostics", 844, 597, 152, delegate { OpenDiagnostics(); });
        showPrices.CheckedChanged += delegate
        {
            DismissPrices();
        };
        showGain.CheckedChanged += delegate
        {
            gain.Stop();
        };
        hoverEnabled.SetBounds(724, 340, 137, 36);
        hoverEnabled.Font = UiFont.Pixels(14);
        hoverEnabled.UseCompatibleTextRendering=true;
        hoverEnabled.BackColor = Color.Transparent;
        hoverEnabled.ForeColor = Paper;
        Controls.Add(hoverEnabled);
        ActionButton("Preview gains", 864, 340, 132, delegate { PreviewGains(); });
        showPrices.Checked=setup.ContainerPrices;
        showGain.Checked=setup.Gains;
        hoverEnabled.Checked=setup.Hover;
        BuildHome();
        BuildHelp();
        LayoutHome();
        DragEnter += delegate(object o, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += delegate(object o, DragEventArgs e)
        {
            Open(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);
        };
        hover.recipes.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)OpenRecipeBook();};
        Shown += delegate
        {
            StartCharacterReminder(ReminderGameArea);
            if(!StartupWelcome()){ Close(); return; }
            startupReady=true;
            StartTracking();
        };
        FormClosed += delegate
        {
            StopCharacterReminder();
            if(panelWake!=null)inventoryLog.Add(panelWake.Summary());
            panelWake?.Dispose();
            panelWake=null;
            try { FlushReportWrites(ReportRetry.Closing); }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){ WriteLog("REPORT FLUSH ERROR "+ex.Message); }
            FlushPng();
            StopMarketSync();
            ClearSearch();
            toast?.Close();
            scanner?.Dispose();
            CloseTrader();
            headerProbe?.Dispose();searchHeader?.Dispose();
            pouchProbe?.Dispose();
            if(raidReport!=null) raidReport.Dispose();
            ClearShots();
            hubPerf.Stop();
            gpuTimes.Flush(true);
            FlushPanels();
            inventoryLog.Flush(true);
            priceLog.Flush(true);
            captureLog.Flush(true);
            CompositionHud.ResetSlideDevice();
            focusTrace.Flush(true);
            spikes.Flush(true);
            fallbacks.Flush(true);
            FlushTimings(timingMode);
            WriteLog("END  Tracker closed");
            try{hubPerf.Drain();}
            finally{ReleaseClosedResources();}
        };
        void ReleaseClosedResources(){
            recipeBook?.Close();
            ReleaseRecipeKey();
            UnregisterHotKey(Handle, 4);
            UnregisterHotKey(Handle, 3);
            UnregisterHotKey(Handle, 1);
            UnregisterHotKey(Handle, 2);
            clickProbe.Dispose();
            pulse.Dispose();
            FreeTiles();
            hubTile?.Dispose();
            CloseBuddyTools();
            stashTools?.Dispose();
            ListenForWheel(false);
            questKeys?.Dispose();
            journalBadge?.Dispose();
            questLayer?.Dispose();
            storageMarks?.Dispose();
            if(storageWork?.IsCompleted!=false)storageBitmap?.Dispose();
            else _=storageWork.ContinueWith(_=>storageBitmap?.Dispose(),System.Threading.Tasks.TaskScheduler.Default);
            market?.Dispose();
            bidTile?.Dispose();
            bidRule?.Dispose();
            stashTabs?.Dispose();
            wideHubStrip?.Dispose();
            stashTile?.Dispose();
            hover.Dispose();
            EndMove();
            dragTimer.Dispose();
            reservedExport?.Dispose();
            actions.Dispose();
            restoreAction.Dispose();

            if (labeled != null)
                labeled.Dispose();
            inventoryLayer?.Dispose();
            prices.Dispose();
            gain.Dispose();
            if (liveFrame != null)
                liveFrame.Dispose();
            foreach(var tile in entryTiles) if(tile!=null) tile.Dispose();
            if(deathTile!=null) deathTile.Dispose();
            if(extractionTile!=null) extractionTile.Dispose();
            if(pickupTile!=null) pickupTile.Dispose();
            hud.Close();
            if (last != null)
                last.Dispose();
        }
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0xff && wheelListening)ReadMarkerWheel(m.LParam);
        if(m.Msg is 0x007e or 0x02e0){ // WM_DISPLAYCHANGE, WM_DPICHANGED
            initialWaitDisplay=Size.Empty;
            displayDirty=true;
            nextDisplayCheck=0;
        }
        if(m.Msg==0x312 && NeedsCharacter)return;
        if(m.Msg==0x312 && m.WParam.ToInt32() is StorageKeyId or TradeKeyId or RecipeKeyId or QuestKeyId){
            OpenShortcut(m.WParam.ToInt32());
            return;
        }
        if(m.Msg==0x312 && recipeBook!=null){
            if(m.WParam.ToInt32()==2){recipeBook.Close();Toggle();}
            return;
        }
        if (m.Msg == 0x312 && Enabled)
        {
            if (m.WParam.ToInt32() == 4) SaveReport();
            else if (m.WParam.ToInt32() == 3)
            {
                MarkIssue();
            }
            else if (m.WParam.ToInt32() == 1)
            {
                if (!reported && !ending) ScanScreen();
            }
            else
                Toggle();
        }
        base.WndProc(ref m);
    }
}
