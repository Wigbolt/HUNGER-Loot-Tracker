// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

partial class Loot
{
    public static int CheckRaidHud(string file){
        Init();
        CheckMatchEvidence();
        using var frame=new Bitmap(file);
        using var bar=WindowTile(frame,HealthBand,RaidOrigin(frame.Size,BarArea,2));
        using var compass=WindowTile(frame,CompassBand,new Point(ViewLeft(frame.Size,DisplayScale(frame.Size)),0));
        var kind=GameplayHud(bar,compass);
        Console.WriteLine($"Red samples={HealthSamples(bar)} Compass={HasCompass(compass)} Result={kind}");
        if(kind!=ArrivalKind.RaidHud)return 1;
        using var app=new Loot{preparedDisplay=frame.Size,autoStart=true,readyForBag=false};
        var now=DateTime.UtcNow;
        for(int i=0;i<3;i++){
            int red=HealthSamples(bar);
            bool match=HasHealthBar(bar,red) && HasCompass(compass);
            if(app.ConfirmLocation(now.AddMilliseconds(300*i),match,red)!=(i==2))
                throw new Exception("Unexpected confirmation timing");
        }
        if(!app.readyForBag || app.AwaitingSpawn)throw new Exception("Still waiting");
        Console.WriteLine("PASS third sample starts tracking and waits for inventory");
        return 0;
    }
    static void CheckLowHealth(){
        using var bar=new Bitmap(HealthBand.Width,HealthBand.Height);
        using var compass=new Bitmap(CompassBand.Width,CompassBand.Height);
        using var g=Graphics.FromImage(bar);
        using var c=Graphics.FromImage(compass);
        c.DrawLine(Pens.White,0,44,599,44);
        c.FillRectangle(Brushes.White,90,16,10,12);
        c.FillRectangle(Brushes.White,252,16,10,12);
        foreach(int samples in new[]{1,9,14}){
            g.Clear(Color.FromArgb(50,50,50));
            int width=samples*20;
            g.FillRectangle(Brushes.Red,0,0,width,24);
            void Expect(ArrivalKind kind){
                if(GameplayHud(bar,compass)!=kind)throw new Exception($"Low HP samples={samples} expected {kind}");
            }
            Expect(ArrivalKind.None);
            g.DrawLine(Pens.Gray,width,4,509,4);
            Expect(ArrivalKind.None);
            g.DrawLine(Pens.Gray,width,16,509,16);
            Expect(ArrivalKind.RaidHud);
            g.FillRectangle(Brushes.Red,480,0,20,24);
            if(samples<14)Expect(ArrivalKind.None);
        }
        c.Clear(Color.Black);
        g.FillRectangle(Brushes.Red,0,0,180,24);
        g.FillRectangle(Brushes.Black,180,0,330,24);
        g.DrawLine(Pens.Gray,180,4,509,4);
        g.DrawLine(Pens.Gray,180,16,509,16);
        if(GameplayHud(bar,compass)!=ArrivalKind.None)throw new Exception("Missing compass");
        Console.WriteLine("PASS low health, missing borders, stray red and missing compass");
    }
    static void CheckWideQueue(){
        var display=new Size(5120,2160);
        bool showLaunch=false;
        Bitmap Crop(Rectangle area){
            var tile=new Bitmap(area.Width,area.Height){Tag=display};
            if(area!=QueueArea && !(showLaunch && area==LaunchArea))return tile;
            bool queue=area==QueueArea;
            var mask=queue?queue2160:launch2160;
            int width=queue?89:138;
            for(int i=1;i<width*(queue?5:6);i++)
                if(i%11!=0 && (mask[i>>3]&(1<<(i%8)))!=0)
                    tile.SetPixel((queue?16:10)+3*(i%width),(queue?17:9)+3*(i/width),Color.White);
            return tile;
        }
        if(QueueScene(Crop)!=QueueView.Searching || ReadArrival(display,(r,p)=>Crop(r)).Kind!=ArrivalKind.Queue)
            throw new Exception("2160p search missed");
        showLaunch=true;
        if(QueueScene(Crop)!=QueueView.Launch)throw new Exception("2160p launch lost to queue");
        display=new Size(2560,1440);
        if(QueueScene(Crop)!=QueueView.Unknown)throw new Exception("2160p masks applied to 1440p");
    }

    static void CheckMatchEvidence()
    {
        CheckWideQueue();
        CheckLowHealth();
        using(var app=new Loot{preparedDisplay=new Size(5120,1440),autoStart=true}){
            app.readyForBag=false;
            app.inventoryOpen=true;
            app.locationLabel="Close Tab to detect";
            app.ShowWaitingStatus();
            if(app.hud.message!="Close Tab to detect")throw new Exception("Open Tab prompt");
            app.inventoryOpen=false;
            app.ConfirmLocation(DateTime.UnixEpoch,false,18);
            app.ShowWaitingStatus();
            if(app.hud.message!="Detecting…")throw new Exception("Closed Tab prompt");
            app.InterruptLocation();
            using(var owner=new System.Threading.CancellationTokenSource()){
                app.watch=owner;
                app.queueWindow=app.Handle;
                app.queuePid=(uint)Environment.ProcessId;
                app.sessionGeneration++;
                if(app.CurrentWatch(owner,app.sessionGeneration-1,app.Handle,app.queuePid))
                    throw new Exception("Stale callback");
                app.ClearSearch();
                if(!owner.IsCancellationRequested)throw new Exception("Watcher not cancelled");
                app.ClearSearch();
            }
            using(var replacement=new Form()){
                app.queueWindow=app.Handle;
                app.queuePid=(uint)Environment.ProcessId;
                app.processStamp=ProcessStamp(app.queuePid);
                app.gameWindow=replacement.Handle;
                if(!app.QueueIdentity(true,Environment.TickCount64) || app.queueWindow!=replacement.Handle)
                    throw new Exception("Same process lost queue");
                app.processStamp++;
                app.nextIdentityCheck=0;
                if(app.QueueIdentity(true,Environment.TickCount64))throw new Exception("PID reuse");
                app.ClearSearch();
            }
            var queueTime=DateTime.UtcNow;
            void Queue(){
                app.cycle.Observe(EntrySignal.Queue,true,queueTime);
                app.cycle.Observe(EntrySignal.Queue,true,queueTime.AddMilliseconds(200));
                app.queueWindow=1;
            }
            Queue();
            app.ResetLostSearch();
            if(app.cycle.Searching || app.queueWindow!=0 || !app.LocationDue(queueTime))
                throw new Exception("Stale search after game restart");
            var gate=new TaskCompletionSource();
            app.stoppingSince=1;
            app.watchTask=gate.Task;
            for(int i=1;i<100;i++)if(!app.WaitForCapture(i))throw new Exception("Rapid focus handoff");
            if(app.WaitForCapture(3001) || !app.captureQuarantined)throw new Exception("Missing quarantine");
            app.stoppingSince=0;
            app.resumeCaptureAt=250;
            if(!app.WaitForCapture(300))throw new Exception("Overlapping captures");
            gate.SetResult();
            if(!app.WaitForCapture(249) || app.WaitForCapture(300))throw new Exception("Focus cooldown");
            Queue();
            queueTime=queueTime.AddMinutes(2);
            if(!app.LocationDue(queueTime) || app.ConfirmLocation(queueTime,false,25) ||
                app.ConfirmLocation(queueTime.AddMilliseconds(300),true,25) ||
                app.ConfirmLocation(queueTime.AddMilliseconds(600),true,25))
                throw new Exception("Premature or blocked queue recovery");
            if(!app.ConfirmLocation(queueTime.AddMilliseconds(900),true,25) || !app.readyForBag || app.queueWindow!=0)
                throw new Exception("Queued HUD recovery");
            app.readyForBag=false;
            app.cycle.ShowLoading(Bridge);
            for(int i=0;i<3;i++)app.ConfirmLocation(queueTime.AddSeconds(3).AddMilliseconds(i*300),true,25);
            if(!app.readyForBag || app.raidLocation!=Bridge)throw new Exception("Lost map during HUD recovery");
            Console.WriteLine("PASS stale game reset, focus handoff and queued compass recovery");
            app.start=new();
            var baseline=app.start;
            app.matchAlerts=false;
            app.UpdateWatch(false);
            if(app.start!=baseline || app.watch!=null)throw new Exception("Focus lost active baseline");
            app.inContainer=true;
            app.EndContainer();
            if(app.hud.pending || app.loot!=0)throw new Exception("Reveal-only close invented pickup");
            app.inContainer=app.possibleFinal=true;
            app.EndContainer();
            if(!app.hud.pending || app.loot!=0 || !app.EndNote().Contains("unconfirmed"))
                throw new Exception("Unverified close lost evidence or added value");
            app.start=null;
            app.hud.pending=false;
            Console.WriteLine("PASS stale callback, repeated cancellation, alerts off, preserved baseline and pickup close");
            void Launch(){
                app.readyForBag=false;
                app.queueWindow=1;
                app.SearchResult(true,false);
            }
            Launch();
            long clock=app.arrival.Since;
            void Repeat(ArrivalKind kind,string map=null){
                for(int i=0;i<2;i++)app.ObserveArrival(new(kind,map),clock+=480);
            }
            Repeat(ArrivalKind.None);
            if(!app.AwaitingSpawn || app.queueWindow==0)throw new Exception("Match alone started a raid");
            Repeat(ArrivalKind.None);
            if(app.arrival==null)throw new Exception("Countdown interrupted launch");
            Repeat(ArrivalKind.Loading,Farm);
            Repeat(ArrivalKind.Chateau);
            if(app.arrival!=null || app.readyForBag)throw new Exception("Cancelled launch started a run");
            Launch();
            Repeat(ArrivalKind.Queue);
            if(app.arrival!=null || app.readyForBag)throw new Exception("Stale launch after requeue");
            Launch();
            Repeat(ArrivalKind.Loading,Bridge);
            Repeat(ArrivalKind.Spawn,Bridge);
            if(!app.readyForBag || app.raidLocation!=Bridge || app.queueWindow!=0)throw new Exception("Background spawn");
            var log=app.logFile;
            Repeat(ArrivalKind.Spawn,Farm);
            if(log!=app.logFile || app.raidLocation!=Bridge)throw new Exception("Duplicate launch");
            Launch();
            Repeat(ArrivalKind.Loading,Forest);
            for(int i=0;i<4;i++){app.nextArrival=0;app.ProbeArrival(true);}
            if(app.readyForBag)throw new Exception("Inventory after missed return started a raid");
            Repeat(ArrivalKind.None);
            if(app.arrival==null || app.readyForBag)throw new Exception("Uncertain HUD should wait");
            Repeat(ArrivalKind.Chateau);
            Launch();
            Repeat(ArrivalKind.Loading,Forest);
            app.ObserveArrival(new(ArrivalKind.RaidHud),clock+=480);
            app.ObserveArrival(default,clock+=480);
            if(app.readyForBag)throw new Exception("Single compass frame started a raid");
            Repeat(ArrivalKind.RaidHud);
            if(!app.readyForBag || app.raidLocation!=Forest)throw new Exception("Missed spawn HUD recovery");
            Launch();
            Repeat(ArrivalKind.RaidHud);
            if(!app.readyForBag || app.raidLocation!=null)throw new Exception("Missed load recovery");
            Launch();
            clock+=180000;
            Repeat(ArrivalKind.Spawn,Farm);
            if(app.readyForBag)throw new Exception("Expired launch");
            app.ClearSearch();
        }
        Console.WriteLine("PASS background spawn, cancellation, duplicate, stale and late focus recovery");
        using(var health=new Bitmap(HealthBand.Width,HealthBand.Height))
        using(var compass=new Bitmap(CompassBand.Width,CompassBand.Height)){
            using(var g=Graphics.FromImage(health))g.Clear(Color.Red);
            using(var g=Graphics.FromImage(compass))g.DrawLine(Pens.White,0,44,599,44);
            if(GameplayHud(health,compass)!=ArrivalKind.None)throw new Exception("Bare horizontal line matched compass");
        }
        using(var stash=new Bitmap(5120,1440)){
            using(var g=Graphics.FromImage(stash)){
                g.Clear(Color.Black);
                g.FillRectangle(Brushes.White,1334,201,40,44);
                g.FillRectangle(Brushes.Gray,1398,201,40,44);
            }
            if(WindowArrival(stash).Kind!=ArrivalKind.Chateau)throw new Exception("Stash did not cancel launch");
        }
        var countdown=new QueueEvidence();
        if(countdown.Confirm(QueueView.Three,0) || countdown.Confirm(QueueView.Three,480) ||
            countdown.Confirm(QueueView.Four,960) || countdown.Confirm(QueueView.Two,1440) ||
            countdown.Confirm(QueueView.One,3500) || countdown.Confirm(QueueView.Four,4000) ||
            countdown.Confirm(QueueView.Searching,4250) || countdown.Confirm(QueueView.Three,4480) ||
            !countdown.Confirm(QueueView.Two,4960))throw new Exception("Countdown sequence");
        var size=new Size(2304,1440);
        var tall=EntryArea(size,QueueArea);
        using(var tile=new Bitmap(tall.Width,tall.Height)){
            if(IsQueue(tile))throw new Exception("Blank queue band");
            foreach(int offset in new[]{0,41,80,113,160}){
                using(var g=Graphics.FromImage(tile))g.Clear(Color.Black);
                for(int i=0;i<445;i++)if((plottingTitle[i>>3]&(1<<(i%8)))!=0)
                    tile.SetPixel(16+i%89*3,offset+17+i/89*3,Color.White);
                if(!IsQueue(tile))throw new Exception("Queue missed at "+offset);
            }
        }
        if(EntryArea(new Size(1920,1080),QueueArea)!=QueueArea ||
            new RaidCycle().Next(DateTime.UtcNow)!=EntrySignal.Queue)throw new Exception("Queue polling");
        Console.WriteLine("PASS 16:10 queue band, intermediate positions and first probe");
        var q=new QueueEvidence();
        if(!q.Confirm(QueueView.Launch,0))throw new Exception("Launch must be definitive");
        var cycle=new RaidCycle();
        var now=DateTime.UtcNow;
        cycle.Found(now);
        for(int i=1;i<=110;i++)
            if(cycle.Next(now.AddSeconds(i))==EntrySignal.Queue || cycle.Searching ||
                cycle.Status!="Match found")throw new Exception("Launch was lost during loading");
        if(q.Confirm(QueueView.Searching,0) || q.Confirm(QueueView.Searching,301000))
            throw new Exception("Time alone must not end a search");
        for(int i=0;i<6;i++)if(q.Confirm(QueueView.Chateau,302000+i*1000))
            throw new Exception("Transient banner loss");
        if(q.Confirm(QueueView.Unknown,308000) || q.Confirm(QueueView.Chateau,309000)
           || q.Confirm(QueueView.Chateau,319000) || q.Confirm(QueueView.Match,320000)
           || !q.Confirm(QueueView.Match,320480))throw new Exception("Match confirmation");
        for(int i=0;i<=7;i++)if(q.Confirm(QueueView.Chateau,321000+i*1000)!=(i==7))
            throw new Exception("Chateau confirmation");
        using var black=new Bitmap(1920,1080);
        if(BackgroundScene(black)!=QueueView.Unknown)throw new Exception("Blank frame");
    }

    sealed class SampleWindow : Form
    {
        protected override bool ShowWithoutActivation=>true;
        public SampleWindow(Color color) {
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            Bounds=new Rectangle(16,16,320,180);
            BackColor=color;
            ShowInTaskbar=false;
        }
    }

    public static int CheckMatchWindow(string folder)
    {
        using var load=new Bitmap(System.IO.Path.Combine(folder,"farmLoad.png"));
        using var spawn=new Bitmap(System.IO.Path.Combine(folder,"farmSpawn.png"));
        var size=new Size(1280,720);
        using var sample=new SampleWindow(Color.Black){Size=size,BackgroundImageLayout=ImageLayout.Stretch};
        using var cover=new SampleWindow(Color.Black){Size=size};
        using var app=new Loot{preparedDisplay=size,matchAlerts=true,autoStart=true};
        _=app.Handle;
        sample.Show();
        cover.Show();
        sample.BackgroundImage=load;
        // A static covered window may not submit another compositor frame.
        int tick=0;
        sample.Paint+=(_,e)=>e.Graphics.FillRectangle((++tick&1)==0?Brushes.Black:Brushes.White,1,1,8,8);
        app.gameWindow=sample.Handle;
        app.ArmSearch();
        app.SearchResult(true,false);
        app.watch=new();
        app.watchTask=app.WatchSearch(app.watch,app.queueWindow,app.queuePid,size,app.queuedAt);
        bool Wait(Func<bool> ready){
            long until=Environment.TickCount64+4500;
            while(!ready() && Environment.TickCount64<until){
                Application.DoEvents();
                sample.Refresh();
                System.Threading.Thread.Sleep(60);
            }
            return ready();
        }
        try {
            if(!Wait(()=>app.arrival?.Map==Farm) || app.readyForBag)throw new Exception("Background loading");
            sample.BackgroundImage=spawn;
            if(!Wait(()=>app.readyForBag) || app.raidLocation!=Farm || app.watch!=null || app.queueWindow!=0)
                throw new Exception("Background spawn did not release watcher");
            Console.WriteLine("PASS covered game window, map loading, auto-start, watcher shutdown");
            return 0;
        } finally {app.ClearSearch();}
    }

    public static int CheckCapture()
    {
        foreach(string path in Environment.GetCommandLineArgs()[2..]) {
            using var b=new Bitmap(path);
            Console.WriteLine(path+" "+BackgroundScene(b));
        }
        using var sample=new SampleWindow(Color.DarkSlateBlue);
        using var cover=new SampleWindow(Color.Black);
        sample.Show();
        cover.Show();
        var handle=sample.Handle;
        var size=sample.Size;
        var test=Task.Run(()=>{
            using var stream=new Duplication.WindowStream(handle,size);
            bool ok=false;
            for(int i=0;i<30 && !ok;i++) {
                System.Threading.Thread.Sleep(120);
                stream.Read(b=>{var p=b.GetPixel(160,90); ok=p.B>110 && p.R<100 && p.G<100;},new[]{new Rectangle(150,80,20,20)});
            }
            return ok;
        });
        while(!test.IsCompleted) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
        try {
            Console.WriteLine("Covered window capture = "+test.Result);
            return test.Result?0:1;
        } catch(Exception e) { Console.WriteLine(e); return 1; }
    }
}
