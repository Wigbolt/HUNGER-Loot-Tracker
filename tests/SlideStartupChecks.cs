// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

// Build with -p:Harness=RaidChecks -p:StartupObject=SlideStartup.
// One process per observation. An invisible borderless window supplies only geometry.
static class SlideStartup {
    [STAThread] internal static void Main(string[] args){
        FixtureInput.GuardBenchmark();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Environment.SetEnvironmentVariable("LOOT_BENCH","A");
        Environment.SetEnvironmentVariable("LOOT_TRACE_MS","25");
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Loot.FirstSlide(args.Length==0?"clean":args[0],Array.IndexOf(args,"--expect-warm")>=0);
    }
}

partial class Loot {
    partial class PriceLayer {
        public bool Prepared=>slide!=null;
        public void FirstHover(){
            foreach(string name in new[]{"Polished Firing Pin","Sharp Screws","Silver Key"})
                shown.Add(new TagPrice{x=395+112*shown.Count,y=533,width=106,qty=1,
                    product=products.Find(p=>p.name==name)});
            labels=shown;
            SetCanvas(new Rectangle(SystemInformation.VirtualScreen.Left-Width-100,0,Width,Height));
            Show();
            Opacity=1;
            using var buffer=new Bitmap(Width,Height);
            using var graphics=Graphics.FromImage(buffer);
            using var paint=new PaintEventArgs(graphics,ClientRectangle);
            OnPaint(paint);
            SelectCraft(new Point(430,550),true);
            OnPaint(paint);
            if(!composed || slide?.Visible!=true || !motion.Enabled)
                throw new Exception("First hover did not start a composed slide");
        }
    }
    public static void FirstSlide(string scenario,bool expectWarm){
        using var p=Process.GetCurrentProcess();
        using var window=new Form{StartPosition=FormStartPosition.Manual,
            FormBorderStyle=FormBorderStyle.None,Bounds=Screen.PrimaryScreen.Bounds};
        using var game=new Form{StartPosition=FormStartPosition.Manual,
            FormBorderStyle=FormBorderStyle.None,Bounds=window.Bounds};
        var hwnd=window.Handle;
        long start=Stopwatch.GetTimestamp();
        Init();
        LoadDigits();
        using var app=new Loot{gameWindow=hwnd};
        app.PrepareActions();
        app.prices.PrepareWindow();
        if(!app.prices.Prepared)throw new Exception("Startup preparation failed");
        long ready=Stopwatch.GetTimestamp();
        if(scenario!="clean"){
            var bounds=window.Bounds;
            window.Width-=100;
            for(int i=0;i<5;i++){
                if(app.PrepareDisplay() || !app.displayDirty)throw new Exception("Invalid window accepted");
            }
            if(scenario.StartsWith("repeat",StringComparison.Ordinal)){
                for(int i=0;i<3;i++){
                    window.Bounds=bounds;
                    if(!app.PrepareDisplay())throw new Exception("Valid window rejected");
                    window.Width-=100;
                    if(app.PrepareDisplay() || !app.displayDirty)throw new Exception("Repeated invalid window accepted");
                }
            }
            if(scenario=="wait60")System.Threading.Thread.Sleep(60000);
            if(scenario is "mode" or "repeat-mode"){
                var msg=Message.Create(app.Handle,0x007e,IntPtr.Zero,IntPtr.Zero);
                app.WndProc(ref msg);
            }
            if(scenario is "mismatch" or "repeat-mismatch"){
                app.physicalPixels=new Size(1111,777);
                app.nextDisplayCheck=long.MaxValue;
                if(app.PrepareDisplay())throw new Exception("Physical mismatch accepted");
                app.nextDisplayCheck=0;
            }
            if(scenario is "dpi" or "repeat-dpi"){
                app.monitorDpi+=24;
                app.nextDisplayCheck=long.MaxValue;
            }
            if(scenario is "device" or "repeat-device")CompositionHud.ResetSlideDevice();
            if(scenario is "handoff" or "wait60"){
                app.gameWindow=game.Handle;
                app.livePid=uint.MaxValue;
                app.CheckGameSession();
            }else window.Bounds=bounds;
        }
        long valid=Stopwatch.GetTimestamp();
        if(!app.PrepareDisplay())throw new Exception("Preparation failed");
        long display=Stopwatch.GetTimestamp();
        bool reused=app.prices.Prepared;
        if(reused && (scenario.StartsWith("repeat-",StringComparison.Ordinal) || scenario is "mode" or "mismatch" or "device" or "dpi"))throw new Exception("Unsafe reuse");
        p.Refresh();
        long idle=p.PrivateMemorySize64;
        int handles=p.HandleCount;
        uint gdi=GetGuiResources(p.Handle,0),user=GetGuiResources(p.Handle,1);
        double paint=0;
        string trace=null;
        app.prices.SlowPaint=(_,ms,detail)=>{
            if(trace==null && detail.Contains("path=slide")){paint=ms;trace=detail;}
        };
        long first=Stopwatch.GetTimestamp();
        app.prices.FirstHover();
        long end=Stopwatch.GetTimestamp();
        p.Refresh();
        if(expectWarm && (!reused || trace?.Contains("coldSlide=False")!=true))throw new Exception("Prepared renderer lost");
        if(trace==null)throw new Exception("No slide paint sample");
        Console.WriteLine(FormattableString.Invariant($"SLIDE,{reused},{Stopwatch.GetElapsedTime(start,ready).TotalMilliseconds:F4},{Stopwatch.GetElapsedTime(valid,display).TotalMilliseconds:F4},{Stopwatch.GetElapsedTime(first,end).TotalMilliseconds:F4},{idle},{p.PrivateMemorySize64},{p.HandleCount},{GetGuiResources(p.Handle,0)},{GetGuiResources(p.Handle,1)},{handles},{gdi},{user},{paint:F4},{trace}"));
        app.prices.Hide();
        var full=window.Bounds;
        if(scenario=="repeat"){
            window.Width-=100;
            if(app.PrepareDisplay())throw new Exception("Invalid window accepted after slide");
            window.Bounds=full;
        }else app.displayDirty=true;
        if(!app.PrepareDisplay() || app.prices.Prepared)throw new Exception("Display change did not invalidate slide");
        if(scenario=="repeat"){
            // Same HWND and desktop throughout. Only the game client changes mid-read.
            foreach(var shifted in new[]{new Rectangle(full.X+1,full.Y,full.Width,full.Height),
                                        new Rectangle(full.X,full.Y,full.Width-1,full.Height)}){
                app.candidate="pending";
                app.prices.shown.Add(new TagPrice{qty=1});
                app.RecheckScanWindow();
                if(app.displayDirty || app.prices.shown.Count!=1 || app.candidate!="pending")
                    throw new Exception("Unchanged client lost its scan");
                window.Bounds=shifted;
                app.RecheckScanWindow();
                if(!app.displayDirty || app.prices.shown.Count!=0 || app.candidate!="")
                    throw new Exception("Changed client kept its scan");
                window.Bounds=full;
                app.RecheckScanWindow();
                if(!app.displayDirty || !app.PrepareDisplay() || app.displayDirty)
                    throw new Exception("Client recovery skipped recalibration");
            }
        }
        app.prices.Dispose();
    }
}
