// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

partial class Loot {
    public static int ScaleCost(){
        FixtureInput.GuardBenchmark();
        Init();
        CheckCaptureSizes(true);
        return 0;
    }

    static void CompareScaled(WideFrame f,Rectangle[] regions,float ratio,bool bag){
        new Random(187).NextBytes(MemoryMarshal.AsBytes(f.Pixels.AsSpan()));
        // At calibrated scales, request the actual tile, inside the two-pixel margin.
        if(ratio==.75f || ratio==1.5f)
            regions=Array.ConvertAll(regions,r=>Rectangle.Inflate(r,-2,-2));
        var tiles=Array.ConvertAll(regions,r=>new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb));
        var dst=Array.ConvertAll(regions,r=>new RectangleF(0.25f,0.5f,r.Width/ratio,r.Height/ratio));
        var width=(int)Math.Ceiling(dst.Max(r=>r.Width))+1;
        var height=(int)Math.Ceiling(dst.Max(r=>r.Height))+1;
        using var a=new Bitmap(width,height);
        using var b=new Bitmap(width,height);
        using var ga=Graphics.FromImage(a);
        using var gb=Graphics.FromImage(b);
        void Draw(int i,bool direct){
            if(direct){
                if(!f.TryScalePanel(gb,regions[i],dst[i]))throw new Exception("Missed panel");
            }else{
                using(var g=Graphics.FromImage(tiles[i]))
                    if(!f.Copy(g,regions[i],0,0))throw new Exception("Missing reference");
                Resample(ga,tiles[i],dst[i]);
            }
        }
        try{
            for(int i=0;i<regions.Length;i++){
                Draw(i,false);Draw(i,true);
                ga.Flush();gb.Flush();
                EqualPixels(a,b);
            }
            var times=new double[2,12];
            for(int j=0;j<12;j++)for(int k=0;k<2;k++){
                int pass=(j+k)%2;
                long start=Stopwatch.GetTimestamp();
                for(int i=0;i<regions.Length;i++)Draw(i,pass==1);
                (pass==1?gb:ga).Flush();
                times[pass,j]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            for(int j=2;j<12;j++)
                Console.WriteLine(FormattableString.Invariant($"SCALE,{f.Size.Width}x{f.Size.Height},{(bag?"bag":"loot")},{j},{times[0,j]:F4},{times[1,j]:F4}"));
            f.Select(CaptureMode.Hub);
            if(f.TryScalePanel(gb,regions[0],dst[0]))throw new Exception("Stale panel");
        }finally{foreach(var tile in tiles)tile.Dispose();}
    }

    static unsafe void EqualPixels(Bitmap a,Bitmap b,Color? scaledOverlayKey=null){
        var rect=new Rectangle(Point.Empty,a.Size);
        var x=a.LockBits(rect,ImageLockMode.ReadOnly,a.PixelFormat);
        var y=b.LockBits(rect,ImageLockMode.ReadOnly,b.PixelFormat);
        try{
            for(int j=0;j<a.Height;j++){
                var p=new ReadOnlySpan<int>((byte*)x.Scan0+j*x.Stride,a.Width);
                var q=new ReadOnlySpan<int>((byte*)y.Scan0+j*y.Stride,b.Width);
                if(p.SequenceEqual(q))continue;
                if(!scaledOverlayKey.HasValue)throw new Exception($"Scaled pixel mismatch in row {j}");
                // Fractional GDI+ transforms can round antialiasing by one level.
                // Keep the transparency mask and alpha exact even on scaled overlays.
                int key=scaledOverlayKey.Value.ToArgb();
                for(int i=0;i<p.Length;i++){
                    int u=p[i],v=q[i];
                    if(u==v)continue;
                    if(u==key || v==key || (u>>24)!=(v>>24))
                        throw new Exception($"Overlay opacity mismatch at {i},{j}");
                    for(int bit=0;bit<24;bit+=8)
                        if(Math.Abs(((u>>bit)&255)-((v>>bit)&255))>1)
                            throw new Exception($"Overlay color mismatch at {i},{j}");
                }
            }
        }finally{a.UnlockBits(x);b.UnlockBits(y);}
    }
}
