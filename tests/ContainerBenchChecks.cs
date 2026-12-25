// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Exercise every possible set of thirteen matching sample rows independently.
    public static int GridBench(){
        FixtureInput.GuardBenchmark();
        using var b=CreateCapture();
        int X=108;
        for(int mode=0;mode<5;mode++){
            b.Tag=mode>=2?new Size(1920,1080):null;
            foreach(int sign in new[]{-1,1})for(int mask=0;mask<8192;mask++){
                for(int n=0;n<13;n++){
                    int p=2560*(9+n*7)+X;
                    Array.Fill(boundPixels,0x646464,p-5,11);
                    if((mask&(1<<n))==0)continue;
                    int col=mode switch {0=>5,1=>1,2=>4,3=>1,_=>-2};
                    boundPixels[p+col*sign]=mode==3?0x5E5E5E:0;
                }
                int hits=System.Numerics.BitOperations.PopCount((uint)mask);
                int threshold=mode switch {0=>8,2 or 3=>9,_=>10};
                if(Side(b,X,0,sign)!=(hits>=threshold))throw new Exception($"Grid mode {mode}, mask {mask}");
            }
        }
        Console.WriteLine("mode,iteration,ms,hits");
        foreach(bool scaled in new[]{false,true}){
            b.Tag=scaled?new Size(1920,1080):null;
            foreach(bool noise in new[]{false,true}){
                if(noise)new Random(187).NextBytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(boundPixels.AsSpan()));
                else Array.Fill(boundPixels,0x202020);
                for(int i=-20;i<160;i++){
                    int count=0;
                    long start=Stopwatch.GetTimestamp();
                    for(int y=85;y<=981;y+=56)
                    for(int x=115;x<=899;x+=56)
                        if(Side(b,x,y,1))count++;
                    double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    if(i>=0)Console.WriteLine(FormattableString.Invariant($"{(scaled?"scaled":"native")}-{(noise?"noise":"flat")},{i},{ms:F6},{count}"));
                }
            }
        }
        return 0;
    }
    public static int ContainerBench(){
        FixtureInput.GuardBenchmark();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        var watch=Stopwatch.StartNew();
        Init();
        scale=1;
        using var app=new Loot();
        using var layer=app.prices;
        layer.SetCanvas(new Rectangle(SystemInformation.VirtualScreen.Left-2000,0,1006,1440));
        layer.PrepareWindow();
        double ui=watch.Elapsed.TotalMilliseconds;
        System.Threading.Tasks.Task.Run(PrepareScanner).GetAwaiter().GetResult();
        Application.DoEvents();
        double ready=watch.Elapsed.TotalMilliseconds;
        using var hud=new Hud{Location=new Point(SystemInformation.VirtualScreen.Left-2000,0)};
        if(Environment.GetEnvironmentVariable("HB_BENCH_ALWAYS")=="1"){
            hud.message="Waiting for spawn";
            hud.Show();
            Application.DoEvents();
            hud.Refresh();
            if(hud.Commits==0)throw new Exception("No composed HUD");
        }
        Console.Error.WriteLine(FormattableString.Invariant($"ready {ready:F4} ui {ui:F4} hud {hud.Commits} book {book.IsValueCreated}"));
        string trace=null;
        layer.SlowPaint=(_,_,s)=>{if(s.Contains("path=slide"))trace??=s;};
        layer.ProbeReveal();
        Console.Error.WriteLine(trace);
        return 0;
    }
    partial class PriceLayer {
        public void ProbeReveal(){
            TagPrice Slot(string name,int x,int qty)=>new TagPrice{x=x,y=533,width=106,qty=qty,
                product=products.Find(p=>p.name==name)??throw new Exception(name)};
            var first=Slot("Woodchips",339,12);
            var second=Slot("Thin Mead",451,1);
            var third=Slot("Polished Firing Pin",563,1);
            using var frame=new Bitmap(2560,1440);
            bool exposed=false;
            SizeChanged+=(_,_)=>exposed|=Visible && Opacity>0;
            Console.WriteLine("iteration,stage,ms,onPaintMs,bytes,height,slide");
            for(int i=0;i<12;i++){
                ClearAll();
                labels=shown;
                shown.Add(first);
                void Measure(string stage,Action work){
                    long mem=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                    PaintMs=0;
                    work();
                    Update();
                    double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-mem;
                    if(PaintMs==0)throw new Exception("No window paint, discard this sample");
                    if(!Visible || exposed || Opacity!=1)throw new Exception("Layer exposed or hidden");
                    Console.WriteLine(FormattableString.Invariant($"{i},{stage},{ms:F4},{PaintMs:F4},{bytes},{Height},{composed}"));
                }
                Measure("show",()=>{
                    FitLayer(0);
                    Opacity=0;Show();RefreshPrices();Opacity=1;
                });
                Measure("reveal",()=>{
                    shown.Add(second);
                    SelectCraft(new Point(465,560),true,frame);
                    if(!FitLayer(0))Invalidate();
                });
                Measure("slide",()=>{
                    shown.Add(third);
                    SelectCraft(new Point(578,560),true);
                    if(!FitLayer(0))Invalidate();
                });
                if(!composed || slide?.Visible!=true || !motion.Enabled)
                    throw new Exception("Missing composed slide");
                Hide();
                Application.DoEvents();
            }
        }
    }
}
