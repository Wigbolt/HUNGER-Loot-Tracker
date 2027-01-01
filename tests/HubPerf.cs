// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;

class HubPerf {
    [STAThread] static void Main(string[] args){
        FixtureInput.GuardBenchmark();
        // Select the simulated GDI path before Loot initializes its capture settings.
        Environment.SetEnvironmentVariable("LOOT_DXGI","0");
        Loot.CompareHub(args[0],int.Parse(args[1]),bool.Parse(args[2]));
    }
}
partial class Loot {
    static Loot(){positionFile=Path.Combine(AppContext.BaseDirectory,"position.txt");}
    static Rectangle simBounds;
    static Point simMouse;
    static MouseButtons simButtons=>MouseButtons.None;
    static DateTime simTime;
    static readonly nint simFocus=1;
    static Bitmap simImage;
    static int simPaints,copies,pan;
    static long pixels;
    static void SimCopy(Graphics g,int x,int y,int tx,int ty,int w,int h){
        if(!simBounds.Contains(new Rectangle(x,y,w,h)))throw new Exception("Outside virtual display");
        copies++;pixels+=(long)w*h;
        g.DrawImage(simImage,new Rectangle(tx,ty,w,h),x+pan,y,w,h,GraphicsUnit.Pixel);
    }
    public static void CompareHub(string file,int ticks,bool overSlot){
        if(useDxgi)throw new InvalidOperationException("Hub replay requires simulated capture");
        Init();LoadDigits();Application.EnableVisualStyles();
        using var source=new Bitmap(file);
        using var app=new Loot{autoStart=true};
        app.automatic.Checked=true;
        app.hoverEnabled.Checked=true;
        app.hud.Location=new Point(Screen.PrimaryScreen.Bounds.Right-app.hud.Width-44,85);
        Console.WriteLine("Simulated hub, 145 ms virtual ticks. Includes memory crops and UI message pump. Excludes desktop capture and game rendering.");
        Console.WriteLine(overSlot?"Pointer over possible bag slot":"Pointer centered");
        Console.WriteLine("width mode ticks captures pixels paints median_ms p95_ms p99_ms");
        string[] names=[..HudStyle.Modes,"Ctrl+F9"];
        int modes=names.Length;
        foreach(var (width,height) in new[]{(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160),
            (1280,1024),(1440,1080),(1600,1200),(1920,1440),(1680,1050),(1728,1080),(1920,1200),(2304,1440),(2560,1600),
            (2560,1080),(3440,1440),(3840,1600),(3840,1080),(5120,1440)}){
            simBounds=new(0,0,width,height);
            FixtureInput.Position=simMouse=new(width/2,(int)((overSlot?784:720)*DisplayScale(simBounds.Size)));
            // Overscan preserves moving content even at the edges of a virtual monitor.
            using var image=new Bitmap(width+256,height);
            using(var g=Graphics.FromImage(image))
                g.DrawImage(source,new Rectangle(0,0,image.Width,height));
            simImage=image;
            var costs=new List<double>[modes];
            var totals=new (int calls,long area,int repaints)[modes];
            for(int i=0;i<modes;i++)costs[i]=new();
            for(int round=0;round<modes;round++)
            for(int index=0;index<modes;index++){
                int mode=(index+round)%modes;
                app.overlayEnabled=mode!=modes-1;
                app.hud.style.mode=mode%HudStyle.Modes.Length;
                app.cycle=new RaidCycle();
                app.nextEntryCheck=default;
                app.InterruptLocation();
                simTime=new DateTime(2026,1,1);
                simPaints=0;
                int commits=0;
                for(int i=-40;i<ticks;i++){
                    // Scans advance virtually but StatusSlide uses a real 410 ms timer.
                    // Finish any warm-up transition before measuring idle commits.
                    if(i==0 && mode==0 && app.hud.message=="Likely Château"){
                        long end=Environment.TickCount64+460;
                        while(Environment.TickCount64<end){Application.DoEvents();System.Threading.Thread.Sleep(10);}
                        Application.DoEvents();
                    }
                    if(i==0 && mode==0 && simPaints==0)throw new Exception("HUD never painted");
                    if(i==0){copies=simPaints=0;pixels=0;commits=app.hud.Commits;}
                    simTime=simTime.AddMilliseconds(145);
                    pan=128+(int)(125*Math.Sin(i*.13));
                    long begin=Stopwatch.GetTimestamp();
                    app.ScanTick();
                    Application.DoEvents();
                    double ms=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                    if(app.scanning || app.AwaitingSpawn!=(DisplayScale(simBounds.Size)>0) || app.inventoryOpen || app.cycle.Status!="Waiting for spawn" ||
                       app.hud.Visible!=(mode==0) || app.frameProblem!=null || app.pulse.Interval!=145)
                        throw new Exception($"Invalid idle scene {width}x{height} {i} {mode} {app.cycle.Status} {app.frameProblem} scanning={app.scanning} awaiting={app.AwaitingSpawn} inventory={app.inventoryOpen} hud={app.hud.Visible} pulse={app.pulse.Interval} prepared={app.preparedDisplay}");
                    if(i>=0)costs[mode].Add(ms);
                }
                if(app.hud.Renderer!="dcomp" || app.hud.Commits!=commits)
                    throw new Exception($"Unexpected renderer or idle redraw {width}x{height} {names[mode]}");
                totals[mode].calls+=copies;
                totals[mode].area+=pixels;
                totals[mode].repaints+=simPaints;
            }

            if(totals[0].calls!=totals[1].calls || totals[0].area!=totals[1].area)
                throw new Exception("Unexpected extra Always scans");
            for(int i=0;i<modes;i++){
                var a=costs[i];a.Sort();
                var t=totals[i];
                Console.WriteLine($"{width}x{height} {names[i]} {a.Count} {t.calls} {t.area} {t.repaints} {a[a.Count/2]:F3} {a[a.Count*95/100]:F3} {a[a.Count*99/100]:F3}");
                if(t.calls<a.Count || t.area==0)throw new Exception("Missing scans");
            }
        }
        app.hud.Close();
    }
}
