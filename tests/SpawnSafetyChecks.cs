// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;

partial class Loot {
    static int CheckReusedArrival(){
        int failures=0;
        foreach(var size in new[]{new Size(1920,1200),new Size(5120,1440)}){
            using var app=new Loot{autoStart=true,matchAlerts=false,preparedDisplay=size};
            using var frame=new WideFrame(size,CaptureMode.Hub|CaptureMode.Arrival|CaptureMode.Approach|
                CaptureMode.Loading|CaptureMode.Spawn);
            app.wideFrame=frame;
            var scale=DisplayScale(size);
            var mid=new Point(ViewLeft(size,scale),0);
            using(var g=Graphics.FromImage(frame.Image)){
                g.FillRectangle(Brushes.Red,PhysicalBounds(HealthBand,scale,RaidOrigin(size,BarArea,2)));
                void Mark(int x,int y,int w,int h)=>g.FillRectangle(Brushes.White,
                    PhysicalBounds(new Rectangle(CompassBand.X+x,CompassBand.Y+y,w,h),scale,mid));
                Mark(0,44,600,4);
                Mark(90,16,10,12);
                Mark(252,16,10,12);
            }
            app.arrival=new ArrivalEvidence(0);
            void Tick(long ms,string source){
                app.hubPerf.Source=source;
                var signal=ReadArrival(size,(r,p)=>{
                    var box=PhysicalBounds(r,scale,p);
                    if(!Array.Exists(frame.Regions,a=>a.Contains(box)))throw new Exception("Uncaptured "+box);
                    return WindowTile(frame.Image,r,p);
                });
                if(signal.Kind!=ArrivalKind.RaidHud)throw new Exception("Missing fixture HUD "+size);
                app.ObserveArrival(signal,ms);
            }
            Tick(0,"regions");
            Tick(290,"reuse");
            bool early=app.readyForBag;
            if(!early)Tick(580,"regions");
            Console.WriteLine($"HUD {size} started on reuse={early}, fresh pair confirmed={!early && app.readyForBag}");
            if(early || !app.readyForBag)failures++;
        }
        return failures;
    }

    // Hidden windows from this process only. No desktop or background capture.
    static int CheckHudContinuity(){
        using var app=new Loot{autoStart=true,matchAlerts=false};
        using var replacement=new System.Windows.Forms.Form();
        app.automatic.Checked=true;
        app.preparedDisplay=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size;
        int failures=0;
        void Trial(string name,Action transition,bool continuous=false){
            app.readyForBag=false;
            app.gameWindow=app.Handle;
            app.UpdateWatch(true);
            app.ArmSearch();
            app.SearchResult(true,false);
            long t=app.arrival.Since;
            var hud=new Arrival(ArrivalKind.RaidHud);
            app.ObserveArrival(new(ArrivalKind.Loading,Bridge),t);
            app.ObserveArrival(new(ArrivalKind.Loading,Bridge),t+180);
            app.ObserveArrival(hud,t+360);
            transition();
            if(app.arrival?.Map!=Bridge || app.arrival.Since!=t)throw new Exception("Lost launch or map: "+name);
            app.ObserveArrival(hud,t+840);
            bool started=app.readyForBag;
            if(!started)app.ObserveArrival(hud,t+1020);
            if(started!=continuous || !app.readyForBag || app.raidLocation!=Bridge){
                Console.WriteLine($"FAIL {name}: first={started}, pair={app.readyForBag}, map={app.raidLocation}");
                failures++;
            }
        }
        Trial("continuous",()=>app.UpdateWatch(true),true);
        Trial("focus without background frame",()=>{app.UpdateWatch(false);app.UpdateWatch(true);});
        Trial("display reset",app.ResetDisplayReads);
        Trial("queue size",()=>{app.queueSize=Size.Empty;app.UpdateWatch(true);});
        Trial("replacement HWND",()=>{app.gameWindow=replacement.Handle;app.UpdateWatch(true);});
        Console.WriteLine($"HUD continuity checks {5-failures}/5");
        return failures;
    }

    internal static int SpawnSafety(){
        var masks=new[]{(spawnFarmTitle,Farm,16,140),(spawnBridgeTitle,Bridge,4,144),
            (spawnForestTitle,Forest,4,144),(chateauSpawn,"Chateau",4,144),(spawn1050,"Farm1050",16,140),(home1050,"Home1050",4,144)};
        int total=0,bad=0;
        void Check(string id,Bitmap b,string want=null){
            var got=SpawnMap(b);
            ++total;
            if(got!=want){
                Console.WriteLine($"FAIL {id} got={got??"none"} expected={want??"none"}");
                bad++;
            }
            if(b!=null && b.Width==728 && (b.Height==68 || b.Height==228)){
                var bits=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                if(Math.Abs(bits.Stride)<728*4)throw new Exception("stride");
                b.UnlockBits(bits);
            }
        }
        void Render(Bitmap tile,int index,int x0,int x1,int offset,int level){
            var(mask,name,x,cols)=masks[index];
            if(mask.Length*8<cols*9)throw new Exception("mask "+name);
            using var g=Graphics.FromImage(tile);
            g.SetClip(new Rectangle(x0,0,x1-x0,tile.Height));
            using var brush=new SolidBrush(Color.FromArgb(level,level,level));
            for(int i=0;i<9*cols;i++){
                if((mask[i>>3]&(1<<(i%8)))==0)continue;
                g.FillRectangle(brush,x+i%cols*5-2,11+offset+i/cols*5,5,5);
            }
        }
        Bitmap New(int dy){
            var b=new Bitmap(728,dy==0?68:228);
            using var g=Graphics.FromImage(b);
            g.Clear(Color.FromArgb(40,40,40));
            return b;
        }
        foreach(var (dy,level) in new[]{(0,160),(160,225)})for(int a=0;a<4;a++)for(int b=0;b<4;b++){
            if(a==b)continue;
            using var tile=New(dy);
            Render(tile,a,0,364,dy,level);
            Render(tile,b,364,728,dy,level);
            Check($"split {masks[a].Item2} | {masks[b].Item2} y={dy} level={level}",tile);
        }
        for(int i=0;i<6;i++){
            int dy=i>=4?0:160;
            using var tile=New(160);
            if(i>=4)tile.Tag=new Size(1680,1050);
            Render(tile,i,0,728,dy,150);
            Check($"edge {masks[i].Item2} y={dy}",tile,i==3||i==5?null:i==4?Farm:masks[i].Item2);
        }
        Check("null",null);
        foreach(var size in new[]{new Size(727,68),new Size(729,228),new Size(728,67),new Size(728,69),new Size(728,227),new Size(728,229)}){
            using var b=new Bitmap(size.Width,size.Height);
            Check($"reject {size}",b);
        }
        foreach(int y in new[]{0,160}){
            using var noise=New(y);
            using(var g=Graphics.FromImage(noise)){
                var rand=new Random(14);
                for(int x=5;x<704;x+=20){
                    g.FillRectangle(Brushes.Gray,x,13+y,4,39);
                    g.FillRectangle(Brushes.Gray,x,13+y+rand.Next(6)*5,14,4);
                    g.FillRectangle(Brushes.Gray,x+10,23+y,4,rand.Next(2,7)*5);
                }
            }
            Check($"unrelated text strokes y={y}",noise);
        }
        for(int a=0;a<4;a++)for(int b=a+1;b<4;b++){
            using var tile=New(0);
            Render(tile,a,0,728,0,150);
            Render(tile,b,0,728,0,150);
            Check($"overlap {masks[a].Item2} | {masks[b].Item2}",tile);
        }
        foreach(var (a,b) in new[]{(0,1),(1,2),(2,0),(2,3),(4,3),(5,1)}){
            using var tile=New(160);
            tile.Tag=new Size(1680,1050);
            Render(tile,a,0,728,0,145);
            Render(tile,b,0,728,160,165);
            Check($"separate {masks[a].Item2} | {masks[b].Item2}",tile);
        }
        Console.WriteLine($"Spawn safety checks {total-bad}/{total}");
        return bad+CheckHudContinuity()+CheckReusedArrival()==0?0:1;
    }
}
