// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;

class HubPerf {
    [STAThread] static void Main(string[] args)=>Loot.CompareHub(args[0],int.Parse(args[1]),bool.Parse(args[2]));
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
        Init();LoadDigits();Application.EnableVisualStyles();
        using var source=new Bitmap(file);
        using var app=new Loot{autoStart=true};
        app.automatic.Checked=true;
        app.hoverEnabled.Checked=true;
        app.hud.Location=new Point(Screen.PrimaryScreen.Bounds.Right-app.hud.Width-44,85);
        Console.WriteLine("Simulated hub, 145 ms virtual ticks. Includes memory crops and UI message pump. Excludes desktop capture and game rendering.");
        Console.WriteLine(overSlot?"Pointer over possible bag slot":"Pointer centered");
        Console.WriteLine("width mode ticks captures pixels paints median_ms p95_ms p99_ms");
        foreach(int width in new[]{2560,5120}){
            simBounds=new(0,0,width,1440);
            simMouse=new(width/2,overSlot?784:720);
            // Overscan preserves moving content even at the edges of a virtual monitor.
            using var image=new Bitmap(width+256,1440);
            using(var g=Graphics.FromImage(image))
                for(int x=width/2-1280+128-2560;x<image.Width;x+=2560)
                    g.DrawImage(source,new Rectangle(x,0,2560,1440));
            simImage=image;
            var costs=new List<double>[4];
            var totals=new (int calls,long area,int repaints)[4];
            for(int i=0;i<4;i++)costs[i]=new();
            for(int round=0;round<4;round++)
            for(int index=0;index<4;index++){
                int mode=(index+round)%4;
                app.overlayEnabled=mode!=3;
                app.hud.style.mode=mode%3;
                app.cycle=new RaidCycle();
                app.nextEntryCheck=default;
                simTime=new DateTime(2026,1,1);
                simPaints=0;
                for(int i=-40;i<ticks;i++){
                    if(i==0 && mode==0 && simPaints==0)throw new Exception("HUD never painted");
                    if(i==0){copies=simPaints=0;pixels=0;}
                    simTime=simTime.AddMilliseconds(145);
                    pan=128+(int)(125*Math.Sin(i*.13));
                    long begin=Stopwatch.GetTimestamp();
                    app.ScanTick();
                    Application.DoEvents();
                    double ms=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
                    if(app.scanning || !app.AwaitingSpawn || app.inventoryOpen || app.cycle.status!="Waiting for spawn" ||
                       app.hud.Visible!=(mode==0) || app.frameProblem!=null || app.pulse.Interval!=145)
                        throw new Exception($"Invalid idle scene {i} {mode} {app.cycle.status} {app.frameProblem}");
                    if(i>=0)costs[mode].Add(ms);
                }
                totals[mode].calls+=copies;
                totals[mode].area+=pixels;
                totals[mode].repaints+=simPaints;
            }
            string[] names={"Always","Inventory+loot","Inventory","Ctrl+F9"};
            if(totals[0].calls!=totals[1].calls || totals[0].area!=totals[1].area)
                throw new Exception("Unexpected extra Always scans");
            for(int i=0;i<4;i++){
                var a=costs[i];a.Sort();
                var t=totals[i];
                Console.WriteLine($"{width} {names[i]} {a.Count} {t.calls} {t.area} {t.repaints} {a[a.Count/2]:F3} {a[a.Count*95/100]:F3} {a[a.Count*99/100]:F3}");
                if(t.calls<a.Count || t.area==0)throw new Exception("Missing scans");
            }
        }
        app.hud.Close();
    }
}
