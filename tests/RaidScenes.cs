// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

class Scenes {
    [STAThread] static int Main(string[] args)=>Loot.RunScenes(args[0]);
}

partial class Loot {
    static Loot(){positionFile=Path.Combine(AppContext.BaseDirectory,"position.txt");}
    static Bitmap scene;
    static DateTime sceneTime=new(2026,12,17);
    static nint sceneFocus=1;
    int sceneStarts,manualPrompts,results;
    DialogResult detectedOutcome;
    static void SceneCopy(Graphics g,int x,int y,int tx,int ty,Size size){
        if(!new Rectangle(Point.Empty,scene.Size).Contains(new Rectangle(x,y,size.Width,size.Height)))
            throw new Exception("Capture outside game window");
        g.DrawImage(scene,new Rectangle(tx,ty,size.Width,size.Height),x,y,size.Width,size.Height,GraphicsUnit.Pixel);
    }
    void SceneResult(DialogResult outcome){
        results++;
        detectedOutcome=outcome;
        reported=true;
    }
    void SaveSceneResult(){
        // SceneResult stops the simulated detector before the real save runs.
        if(!reported || results!=1 || lastReport!=null)throw new Exception("Unexpected simulated result");
        reported=false;
        FinishRun(detectedOutcome,DateTime.UtcNow).GetAwaiter().GetResult();
        if(!reported || lastReport==null)throw new Exception("Scene report was not saved");
    }
    public static int RunScenes(string root){
        Init();LoadDigits();
        int failed=0;
        void Verify(bool ok,string label){
            Console.WriteLine((ok?"PASS ":"FAIL ")+label);
            if(!ok)failed++;
        }
        Bitmap Open(string id){
            var file=Path.Combine(root,id+".png");
            if(!File.Exists(file))throw new FileNotFoundException("Missing required scene "+id);
            return new Bitmap(file);
        }
        void Frame(Bitmap b){
            scene=b;scale=DisplayScale(b.Size);viewLeft=ViewLeft(b.Size,scale);
        }
        Loot Session(){
            var app=new Loot{preparedDisplay=scene.Size,gameWindow=sceneFocus,autoStart=true,
                autoReport=true,overlayEnabled=true};
            return app;
        }
        // Native 1680x1050 footage, two frames per second from the start of the recording.
        if(Environment.GetEnvironmentVariable("LOOT_1680_FRAMES") is string folder){
            Bitmap Load(int index){
                var b=new Bitmap(Path.Combine(folder,$"{index:000}.png"));
                if(b.Size!=new Size(1680,1050))throw new Exception("Wrong 1680x1050 fixture");
                Frame(b);
                return b;
            }
            using var queue=Load(27);
            using var run=Session();
            run.matchAlerts=false;
            void Tick(int count,bool result=false){
                for(int j=0;j<count;j++){
                    sceneTime=sceneTime.AddMilliseconds(170);
                    if(result)run.ProbeResult();else run.ProbeEntry();
                }
            }
            Tick(5);
            Verify(run.cycle.Searching && BackgroundScene(queue)==QueueView.Searching,"1680 queue");
            using(var launch=Load(59))Verify(BackgroundScene(launch)==QueueView.Launch,"1680 launch");
            using var loading=Load(83);
            Tick(10);
            Verify(run.cycle.LoadingMap==Farm && WindowArrival(loading)==new Arrival(ArrivalKind.Loading,Farm),"1680 loading");
            using var spawn=Load(99);
            for(int j=0;j<14 && run.sceneStarts==0;j++)Tick(1);
            Verify(run.sceneStarts==1 && run.raidLocation==Farm && WindowArrival(spawn)==new Arrival(ArrivalKind.Spawn,Farm),"1680 spawn");
            run.start=new();
            using var gameplay1680=Load(382);
            Tick(9,true);
            Verify(run.results==0 && !run.hubPaused,"1680 gameplay");
            using var death=Load(399);
            Tick(12,true);
            Verify(run.results==1 && run.detectedOutcome==DialogResult.No,"1680 death");
            using var card=Load(406);
            Verify(run.ReadDetail(CauseArea,ReadDeathCause)=="Dreg","1680 cause");
            using var xp=Load(411);
            Tick(12,true);
            Verify(run.results==1 && run.detectedOutcome==DialogResult.No,"1680 no duplicate report");
            Verify(run.ReadDetail(PartyArea,ReadParty)==1,"1680 solo");
            Verify(run.ReadDetail(FooterArea,b=>FooterMap(b,true))==Farm,"1680 fallback map");
            // The compact footer survives a full 16:10 resize, including the bottom anchor.
            using(var scaledXp=new Bitmap(1920,1200)){
                using(var g=Graphics.FromImage(scaledXp)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.DrawImage(xp,new Rectangle(Point.Empty,scaledXp.Size));
                }
                Frame(scaledXp);
                using var result=Session();
                result.start=new();
                for(int i=0;i<16 && !result.reported;i++){
                    sceneTime=sceneTime.AddMilliseconds(200);
                    result.ProbeResult();
                }
                Verify(result.results==1 && result.detectedOutcome==DialogResult.No && result.party==1 &&
                    result.raidLocation==Farm,"1920x1200 compact failed XP with Solo and Sarlat Farm");
                using(var g=Graphics.FromImage(scaledXp))g.FillRectangle(Brushes.Black,PhysicalBounds(
                    FooterArea,scale,RaidOrigin(scaledXp.Size,FooterArea,2)));
                Verify(result.ReadDetail(FooterArea,b=>FooterMap(b,true))==null,"1920x1200 hidden map stays unknown");
                Frame(xp);
            }
            // Preserve the top-right XP row when fitting a 16:10 HUD to a 4:3 display.
            using(var resized=new Bitmap(1600,1200)){
                using(var g=Graphics.FromImage(resized)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.DrawImage(xp,new Rectangle(0,0,1600,300),new Rectangle(0,0,1680,315),GraphicsUnit.Pixel);
                    g.DrawImage(xp,new Rectangle(0,300,1600,900),new Rectangle(0,105,1680,945),GraphicsUnit.Pixel);
                }
                Frame(resized);
                using var projected=Session();
                projected.start=new();
                for(int i=0;i<16 && !projected.reported;i++){
                    sceneTime=sceneTime.AddMilliseconds(200);
                    projected.ProbeResult();
                }
                Verify(projected.results==1 && projected.detectedOutcome==DialogResult.No,"Failed raid after 4:3 resize");
                Verify(projected.party==1,$"Solo after 16:10 to 4:3 resize, read {projected.party}");
                using(var g=Graphics.FromImage(resized))
                    g.FillRectangle(Brushes.Black,PhysicalBounds(new Rectangle(PartyArea.X+298,PartyArea.Y,20,24),scale,Point.Empty));
                Verify(projected.ReadDetail(PartyArea,ReadParty)==0,"Obscured group size stays unknown");
                Frame(xp);
            }
            using var fallback=Session();
            fallback.start=new();
            for(int j=0;j<14;j++){sceneTime=sceneTime.AddMilliseconds(180);fallback.ProbeResult();}
            Verify(fallback.results==1 && fallback.detectedOutcome==DialogResult.No,"1680 failed XP without death banner");
            foreach(int index in new[]{417,431,441}){
                using var hub=Load(index);
                Verify(WindowArrival(hub).Kind==ArrivalKind.Chateau,"1680 return "+index);
            }
            using var stash=Load(470);
            Tick(9);
            Verify(run.sceneStarts==1 && run.results==1,"1680 no restart at stash");
        }
        using(var gameplay=Open("gameplay"))
        using(var chateau=Open("queue"))
        using(var reference=Open("farmSpawn"))
        using(var load=Open("farmLoad"))
        foreach(var (w,h) in new[]{(640,480),(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160),
            (1280,1024),(1440,1080),(1600,1200),(1920,1440),(1680,1050),(1728,1080),(1920,1200),(2304,1440),(2560,1600),
            (2560,1080),(3440,1440),(3840,1600),(2560,720),(3840,1080),(5120,1440)}){
            using var scaled=new Bitmap(w,h);
            var s=DisplayScale(scaled.Size);
            var regions=WatchRegions(scaled.Size,true);
            Arrival Render(Bitmap image,Rectangle area){
                using(var brush=Graphics.FromImage(scaled)){
                    brush.Clear(Color.Black);
                    brush.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    brush.PixelOffsetMode=PixelOffsetMode.Half;
                    using var mask=new Region();
                    mask.MakeEmpty();
                    foreach(var r in regions)mask.Union(r);
                    brush.Clip=mask;
                    var p=RaidOrigin(scaled.Size,area,2);
                    brush.DrawImage(image,new Rectangle(p.X,p.Y,(int)Math.Round(2560*s),(int)Math.Round(1440*s)));
                }
                return WindowArrival(scaled);
            }
            Arrival Hud(Bitmap source){
                using var brush=Graphics.FromImage(scaled);
                brush.Clear(Color.Black);
                brush.InterpolationMode=InterpolationMode.HighQualityBicubic;
                brush.PixelOffsetMode=PixelOffsetMode.Half;
                int width=(int)Math.Round(2560*s),height=(int)Math.Round(720*s);
                int left=ViewLeft(scaled.Size,s);
                using var mask=new Region();
                mask.MakeEmpty();
                foreach(var r in regions)mask.Union(r);
                mask.Intersect(new Rectangle(0,0,w,h));
                mask.Exclude(new Rectangle(0,h/3,w,h/2));
                brush.Clip=mask;
                brush.DrawImage(source,new Rectangle(left,0,width,height),0,0,2304,648,GraphicsUnit.Pixel);
                brush.DrawImage(source,new Rectangle(left,h-height,width,height),0,792,2304,648,GraphicsUnit.Pixel);
                return WindowArrival(scaled);
            }
            var raid=Hud(gameplay);
            Frame(scaled);
            using(var cold=Session()){
                void Tick(){sceneTime=sceneTime.AddMilliseconds(290);cold.ProbeEntry();}
                Tick();Tick();
                bool waited=cold.sceneStarts==0;
                Tick();
                Verify(waited && cold.sceneStarts==1 && cold.hud.Prompting && cold.raidLocation==null,
                    $"cold start without queue {w}x{h}");
            }
            using(var missed=Session()){
                missed.matchAlerts=false;
                missed.cycle.Observe(EntrySignal.Queue,true,sceneTime.AddSeconds(-120));
                missed.cycle.Observe(EntrySignal.Queue,true,sceneTime.AddMilliseconds(-119800));
                missed.queueWindow=sceneFocus;
                for(int i=0;i<3;i++){sceneTime=sceneTime.AddMilliseconds(290);missed.ProbeEntry();}
                Verify(missed.sceneStarts==1,$"missed transition from queue in 870 ms {w}x{h}");
            }
            using(var saved=Session()){
                saved.reported=true;
                for(int i=0;i<4;i++){sceneTime=sceneTime.AddMilliseconds(290);saved.ProbeEntry();}
                Verify(saved.sceneStarts==0,$"no duplicate after report {w}x{h}");
            }
            var hub=Hud(chateau);
            using(var home=Session()){
                for(int i=0;i<4;i++){sceneTime=sceneTime.AddMilliseconds(290);home.ProbeEntry();}
                Verify(home.sceneStarts==0 && home.hud.message=="Likely Château",$"cold hub {w}x{h}");
            }
            Verify(raid.Kind==ArrivalKind.RaidHud && hub.Kind==ArrivalKind.None,
                $"simulated {w}x{h} HUD raid={raid.Kind} hub={hub.Kind}");
            var loading=Render(load,LoadingArea);
            var spawning=Render(reference,SpawnArea);
            Verify(loading==new Arrival(ArrivalKind.Loading,Farm) && spawning==new Arrival(ArrivalKind.Spawn,Farm),
                $"simulated {w}x{h} background load={loading.Kind} spawn={spawning.Kind}");
        }
        using(var source=Open("death"))
        using(var wide=new Bitmap(5120,1440)){
            using(var g=Graphics.FromImage(wide))g.DrawImageUnscaled(source,1280,0);
            Frame(wide);
            using var app=Session();
            app.start=new();
            for(int j=0;j<20&&!app.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
            Verify(app.results==1 && app.detectedOutcome==DialogResult.No,"Simulated 32:9 centered death");
        }
        // Project independent recorded XP screens onto the wide HUD. The
        // party row is top-right, while both footer edges are bottom-aligned.
        int serial=0;
        void CheckWideXp(Bitmap src,string map,int minutes,bool death){
            foreach(int h in new[]{1440,1080,720}){
                int w=h*16/9;
                using var sim=new Bitmap(2*w,h);
                using(var g=Graphics.FromImage(sim)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    if(src.Width==5120)g.DrawImage(src,new Rectangle(0,0,2*w,h));
                    else{
                        g.DrawImage(src,new Rectangle(w,0,w,h),new Rectangle(0,0,2304,1296),GraphicsUnit.Pixel);
                        foreach(int x in new[]{0,w})
                            g.DrawImage(src,new Rectangle(x,h-h/4,w,h/4),new Rectangle(0,1116,2304,324),GraphicsUnit.Pixel);
                    }
                }
                Frame(sim);
                foreach(bool hidden in new[]{false,true}){
                    if(hidden)using(var g=Graphics.FromImage(sim))g.FillRectangle(Brushes.Black,w,0,w,h/4);
                    using var run=Session();
                    run.start=new();
                    for(int i=0;i<20&&!run.reported;i++){sceneTime=sceneTime.AddMilliseconds(200);run.ProbeResult();}
                    string label=$"simulated {2*w}x{h} {map}, party hidden={hidden}";
                    Verify(run.results==1 && run.detectedOutcome==(death?DialogResult.No:DialogResult.Yes) &&
                        run.party==(hidden?0:1) && run.raidLocation==map && run.confirmedMinutes==minutes,
                        $"{label} -> {run.detectedOutcome} {run.raidLocation} {run.party} {run.confirmedMinutes}m");
                    if(!run.reported)continue;
                    if(!Path.GetFullPath(run.reportFolder).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Scene storage must be isolated");
                    string id=$"Run-20261225-122000-000-{++serial:x4}";
                    run.logFile=Path.Combine(AppContext.BaseDirectory,"Logs",id+".txt");
                    run.runStarted=DateTime.UtcNow.AddMinutes(-minutes);
                    run.SaveSceneResult();
                    run.FlushPng();
                    using var fresh=Session();
                    fresh.RefreshJournal();
                    var row=fresh.journal.Find(e=>e.id==id);
                    Verify(row?.map==map && row.party==(hidden?0:1) && row.minutes==minutes &&
                        row.result==(death?"Died":"Extracted"),"reloaded "+label);
                }
            }
        }
        using(var xp=Open("xp1"))CheckWideXp(xp,Farm,8,false);
        if(File.Exists(Path.Combine(root,"failed2-2304x1440.png"))){
            using var xp=Open("failed2-2304x1440");
            CheckWideXp(xp,Forest,1,true);
        }
        if(Environment.GetEnvironmentVariable("LOOT_BRIDGE_XP") is string bridgeResult){
            using var card=new Bitmap(bridgeResult);
            if(card.Size!=new Size(2304,1440))throw new Exception("Wrong Bridge XP fixture");
            Frame(card);
            using var result=Session();
            result.start=new();
            for(int i=0;i<16 && !result.reported;i++){
                sceneTime=sceneTime.AddMilliseconds(200);
                result.ProbeResult();
            }
            Verify(result.results==1 && result.detectedOutcome==DialogResult.No &&
                result.raidLocation==Bridge && result.party==1 && result.confirmedMinutes==0,
                $"Native 2304x1440 failed Bridge Solo 0m, read {result.raidLocation} {result.party} {result.confirmedMinutes}m");
        }
        if(Environment.GetEnvironmentVariable("LOOT_WIDE_RESULTS") is string wideFolder){
            int verified=0;
            foreach(string path in Directory.GetFiles(wideFolder,"x??.jpg")){
                using var wide=new Bitmap(path);
                if(wide.Size!=new Size(5120,1440))continue;
                Frame(wide);
                using var app=Session();
                app.start=new();
                for(int j=0;j<20&&!app.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
                if(app.results==1 && app.detectedOutcome==DialogResult.Yes && app.party==1 &&
                   app.raidLocation==Bridge && app.confirmedMinutes==22){
                    verified++;
                    Console.WriteLine("Detected extraction "+Path.GetFileName(path));
                }
                if(Path.GetFileName(path)=="x08.jpg")CheckWideXp(wide,Bridge,22,false);
            }
            Verify(verified==15,"Native 32:9 extraction, Jacques Bridge, solo, 22m (15 frames)");
        }
        if(Environment.GetEnvironmentVariable("LOOT_WIDE_ENTRY") is string entry){
            // Extracting at 90s returns home. Loading in Game at 43s enters a raid.
            foreach(var (file,expected,view) in new[]{
                ("E90.bmp",new Arrival(ArrivalKind.Chateau),QueueView.Chateau),
                ("L43.bmp",new Arrival(ArrivalKind.Loading,Bridge),QueueView.Match),
                ("L52.bmp",new Arrival(ArrivalKind.Spawn,Bridge),QueueView.Match)}){
                using var wide=new Bitmap(Path.Combine(entry,file));
                Verify(wide.Size==new Size(5120,1440) && WindowArrival(wide)==expected &&
                    BackgroundScene(wide)==view,"Native 32:9 entry "+file);
            }
        }
        if(Environment.GetEnvironmentVariable("LOOT_WIDE_SEQUENCE") is string clips){
            int complete=0;
            for(int i=148;i<=163;i++){
                using var xp=new Bitmap(Path.Combine(clips,"series",$"E-{i}.bmp"));
                Frame(xp);
                using var app=Session();
                app.start=new();
                for(int j=0;j<20&&!app.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
                if(app.results==1 && app.detectedOutcome==DialogResult.Yes && app.raidLocation==Bridge &&
                   app.party==1 && app.confirmedMinutes==22)complete++;
            }
            Verify(complete==16,$"native decoded extraction, Jacques Bridge solo 22m ({complete}/16)");
            // Use the loss-screen palette. The same label is dark on a successful extraction.
            foreach(int i in new[]{31,34,37,40,49}){
                using var original=new Bitmap(Path.Combine(clips,"death",$"D{i}.bmp"));
                using var reduced=new Bitmap(2560,720);
                using(var g=Graphics.FromImage(reduced)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.DrawImage(original,new Rectangle(Point.Empty,reduced.Size));
                }
                Frame(reduced);
                using var reader=Session();
                string Map(bool death)=>reader.ReadDetail(FooterArea,b=>FooterMap(b,death));
                Verify(reader.ReadDetail(ExtractionArea,FailedBanner) && Map(true)==Bridge && Map(false)==null,
                    $"32:9 reduced failed XP D{i}, Jacques Bridge");
                using(var g=Graphics.FromImage(reduced))g.FillRectangle(Brushes.Black,PhysicalBounds(
                    FooterArea,scale,RaidOrigin(reduced.Size,FooterArea,2)));
                Verify(Map(true)==null,$"32:9 covered map D{i}");
            }
            // A death is saved before the XP screen is visible. The same row
            // must gain its metadata later, even when the party row is covered.
            foreach(bool hidden in new[]{false,true}){
                using var death=new Bitmap(Path.Combine(clips,"death","D22.bmp"));
                Frame(death);
                using var run=Session();
                run.start=new();
                for(int j=0;j<20&&!run.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);run.ProbeResult();}
                Verify(run.results==1 && run.detectedOutcome==DialogResult.No,"native death before XP");
                if(!run.reported)continue;
                string id=$"Run-20261225-122000-000-{++serial:x4}";
                run.logFile=Path.Combine(AppContext.BaseDirectory,"Logs",id+".txt");
                run.runStarted=DateTime.UtcNow.AddMinutes(-20);
                run.SaveSceneResult();
                run.detailsUntil=sceneTime.AddMinutes(2);
                foreach(int i in new[]{31,34,37,40,49}){
                    using var xp=new Bitmap(Path.Combine(clips,"death",$"D{i}.bmp"));
                    if(hidden)using(var g=Graphics.FromImage(xp))g.FillRectangle(Brushes.Black,2560,0,2560,360);
                    Frame(xp);
                    sceneTime=sceneTime.AddSeconds(1);
                    run.ProbeResult();
                    run.ProbeDetails();
                    if(run.timedRun!=null && run.ReadDetail(ExtractionArea,FailedBanner))run.ReadClock(true);
                }
                run.FlushPng();
                Frame(death);
                using var fresh=Session();
                fresh.RefreshJournal();
                var row=fresh.journal.Find(e=>e.id==id);
                Verify(run.results==1 && row?.map==Bridge && row.party==(hidden?0:1) && row.minutes==20 &&
                    row.result=="Died","native death reloaded after late XP, Jacques Bridge 20m, party hidden="+hidden);
            }
        }
        using(var q=Open("queue")){
            if(q.Size!=new Size(2304,1440))throw new Exception("Wrong queue fixture dimensions");
            Frame(q);
            using var app=Session();
            for(int i=0;i<5;i++){sceneTime=sceneTime.AddMilliseconds(155);app.ProbeEntry();}
            Verify(app.queueWindow!=0 && app.cycle.Searching && BackgroundScene(q)==QueueView.Searching,
                "Native queue confirmed and armed before Alt+Tab");
        }
        foreach(var name in new[]{"return","loadingHub","spawnHub"}){
            using var b=Open(name);Frame(b);
            if(b.Size!=new Size(2304,1440))throw new Exception("Wrong fixture dimensions "+name);
            using var app=Session();app.start=new();
            for(int j=0;j<20&&!app.hubPaused;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
            Verify(WindowArrival(b).Kind==ArrivalKind.Chateau,name+" blocked background start");
            bool hub=BackgroundScene(b) is not (QueueView.Launch or QueueView.Match);
            Verify(hub && app.hubPaused && app.manualPrompts==1 && app.results==0,name+" pauses without assuming a win");
        }
        foreach(string name in new[]{"first","inventory","gameplay","xp1","xp2","xp3"}){
            using var b=Open(name);Frame(b);
            if(b.Size!=new Size(2304,1440))throw new Exception("Wrong fixture dimensions "+name);
            using var app=Session();app.start=new();
            for(int j=0;j<16&&!app.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
            if(name=="inventory")Verify(WindowArrival(b).Kind==ArrivalKind.None,"Tab alone never confirms a raid");
            if(name=="gameplay")Verify(WindowArrival(b).Kind==ArrivalKind.RaidHud,"Native 16:10 compass, abilities and health");
            bool xp=name.StartsWith("xp");
            Verify(xp?app.results==1 && app.detectedOutcome==DialogResult.Yes && app.confirmedMinutes==8 &&
                app.ReadDetail(PartyArea,ReadParty)==1 && app.ReadDetail(FooterArea,x=>FooterMap(x,false))==Farm:
                app.results==0 && !app.hubPaused,name+" native outcome / details");
        }
        foreach(var (id,map,anchor) in new[]{("farmSpawn",Farm,0),("bridgeSpawn",Bridge,0),
            ("forestSpawn",Forest,0),("farmLoad",Farm,144),("bridgeLoad",Bridge,144),
            ("launch","",0),("death","",72),("failed","",144)}){
            using var original=Open(id);
            if(original.Size!=new Size(2560,1440))throw new Exception(id+" is not a 16:9 reference");
            using var sim=new Bitmap(2304,1440);
            using(var g=Graphics.FromImage(sim)){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(original,new Rectangle(0,anchor,2304,1296));
            }
            string nativeId=id+"-2304x1440";
            using var native=File.Exists(Path.Combine(root,nativeId+".png"))?Open(nativeId):null;
            if(native==null)Console.WriteLine("UNTESTED native 16:10 "+id);
            else if(native.Size!=new Size(2304,1440))throw new Exception("Wrong dimensions "+nativeId);
            foreach(var b in new[]{original,sim,native}){
                if(b==null)continue;
                Frame(b);
                using var app=Session();
                string label=(b==sim?"Simulated 16:10 ":b==native?"Native 16:10 ":"Native 16:9 ")+id;
                if(id=="death" || id=="failed"){
                    app.start=new();
                    for(int j=0;j<16&&!app.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
                    Verify(app.results==1 && app.detectedOutcome==DialogResult.No,label);
                    continue;
                }
                if(KnownMap(map)){
                    var phase=id.EndsWith("Spawn")?ArrivalKind.Spawn:ArrivalKind.Loading;
                    using var clipped=new Bitmap(b.Width,b.Height);
                    using(var g=Graphics.FromImage(clipped))
                        foreach(var region in WatchRegions(b.Size,true))g.DrawImage(b,region,region,GraphicsUnit.Pixel);
                    Verify(WindowArrival(clipped)==new Arrival(phase,map),label+" background map");
                }
                var view=BackgroundScene(b);
                var evidence=new QueueEvidence();
                bool alert=evidence.Confirm(view,0)||evidence.Confirm(view,480);
                bool ok=alert && view==(id=="launch"?QueueView.Launch:QueueView.Match);
                if(id.EndsWith("Spawn")){
                    for(int j=0;j<15&&app.sceneStarts==0;j++){sceneTime=sceneTime.AddMilliseconds(155);app.ProbeEntry();}
                    ok&=app.sceneStarts==1 && app.raidLocation==map;
                }else if(id.EndsWith("Load"))ok&=app.ReadDetail(LoadingArea,LoadingMap)==map;
                Verify(ok,label+" / match evidence");
            }
        }
        foreach(string name in new[]{"forestLoadTest","causeTest","failedTest","failed2"}){
            var id=name+"-2304x1440";
            if(!File.Exists(Path.Combine(root,id+".png"))){
                Console.WriteLine("UNTESTED native 16:10 "+name);
                continue;
            }
            using var b=Open(id);Frame(b);
            if(b.Size!=new Size(2304,1440))throw new Exception("Wrong fixture dimensions "+name);
            using var app=Session();
            if(name=="forestLoadTest"){
                Verify(app.ReadDetail(LoadingArea,LoadingMap)==Forest && BackgroundScene(b)==QueueView.Match,
                    "Native Sombre Forest loading and background match signal");
            }else if(name=="causeTest"){
                for(int j=0;j<2;j++){
                    sceneTime=sceneTime.AddMilliseconds(450);
                    app.ObserveCause(app.ReadDetail(new(1152,700,240,64),ReadDeathCause),sceneTime);
                }
                Verify(app.cause=="Suicide","Native Sombre Forest cause");
            }else{
                app.start=new();
                for(int j=0;j<16&&!app.reported;j++){sceneTime=sceneTime.AddMilliseconds(200);app.ProbeResult();}
                Verify(app.results==1 && app.detectedOutcome==DialogResult.No && app.confirmedMinutes==1 &&
                    app.ReadDetail(PartyArea,ReadParty)==1 && app.ReadDetail(FooterArea,x=>FooterMap(x,true))==Forest,
                    "Native death fallback, solo, map and duration "+name);
            }
        }
        if(File.Exists(Path.Combine(root,"dregCheck-2304x1440.png"))){
            using var card=Open("dregCheck-2304x1440");Frame(card);
            using var app=Session();
            Verify(app.ReadDetail(new(1152,700,240,64),ReadDeathCause)=="Dreg","Native Jacques Bridge cause");
        }else Console.WriteLine("UNTESTED native Dreg");
        // 4 seconds at 25 fps, 80x80 BGRA crop at 1120,350 from the 2304x1440 capture.
        var digits=Path.Combine(root,"countdown-2304x1440.raw");
        if(File.Exists(digits)){
            var raw=File.ReadAllBytes(digits);
            const int stride=80*80*4;
            if(raw.Length!=100*stride)throw new Exception("Incomplete countdown capture");
            using var crop=new Bitmap(80,80);
            using var normalized=new Bitmap(60,58);
            var views=new QueueView[100];
            for(int i=0;i<100;i++){
                var bits=crop.LockBits(new Rectangle(0,0,80,80),System.Drawing.Imaging.ImageLockMode.WriteOnly,
                    System.Drawing.Imaging.PixelFormat.Format32bppRgb);
                try{System.Runtime.InteropServices.Marshal.Copy(raw,i*stride,bits.Scan0,stride);}
                finally{crop.UnlockBits(bits);}
                using(var g=Graphics.FromImage(normalized))
                    g.DrawImage(crop,new Rectangle(0,0,60,58),14f,10f,54f,52.2f,GraphicsUnit.Pixel);
                views[i]=Countdown(normalized);
            }
            int hits=0,latest=0;
            for(int phase=0;phase<12;phase++){
                var evidence=new QueueEvidence();
                for(int n=phase;n<100;n+=12)if(evidence.Confirm(views[n],n*40)){
                    hits++;latest=Math.Max(latest,n*40);break;
                }
            }
            Verify(hits==12,$"Countdown at 480 ms, {hits}/12 phases, latest {latest} ms");
        }else Console.WriteLine("UNTESTED native 16:10 countdown");
        Console.WriteLine("UNTESTED Windows notification delivery");
        return failed==0?0:1;
    }
}
