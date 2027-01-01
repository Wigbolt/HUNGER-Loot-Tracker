// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot
{
    enum QueueView { Unknown, Searching, Chateau, Match, Launch, One, Two, Three, Four }
    static readonly Rectangle CountdownArea=new(1260,400,60,58);
    static readonly byte[][] countdownDigits={
        Convert.FromBase64String("AMABDkAAAhCAAAQhOAEIYAAO8IEAJCAAEQgAAA=="),
        Convert.FromBase64String("AIADPhjDGMIQBjDAAAYQwAACGEAAAxjgD38AAA=="),
        Convert.FromBase64String("AIADPhjDGMAABhDwgAMwAAMYwACGMIzgBx4AAA=="),
        Convert.FromBase64String("AAAGMMABDnhAAxvIQAYziOEf/wADGMAABjAAAA=="),
    };

    static QueueView Countdown(Bitmap tile)
    {
        var result=QueueView.Unknown;
        for(int i=0;i<countdownDigits.Length;i++){
            if(!StartTitle(tile,countdownDigits[i],21,16,11,20,2,200))continue;
            if(result!=QueueView.Unknown)return QueueView.Unknown;
            result=QueueView.One+i;
        }
        return result;
    }
    static readonly byte[] launchTitle=Convert.FromBase64String(
        "AAAAAAAAAEAAAOAAAAAAAAAYCCMDEhNiQAISCUUiIUrERiQwABgMRAiDACgYFIWIQBARk0ABwBDwIRAy4GBwHCKCQURUAoQEhESEgIiAgEEQiAgGEZF5Ng4SHhtHwgMejcPzcRiOQgQ=");
    static readonly Rectangle LaunchArea=new(1064,264,432,40), BarArea=new(918,1348,724,54);
    // Native 2160p glyph spacing survives normalization differently from a
    // resized 1440p frame. Restrict the extra masks to the verified display.
    static readonly byte[] queue2160=Convert.FromBase64String(
        "RojnJDGAM0MAswAUCICIEjCkSBIBARiACBECQMyMRIIDECAQIkgBgCAJJCQBgAAAAAEAAAAAAgA=");
    static readonly byte[] launch2160=Convert.FromBase64String(
        "AAAAAAAAAAAAAAAAAAAAAAAMhJEZiRljQgIKjWTxIEqEhxwQAAwEJAyJAAgcEoGEIBAhRqAAUAjwECgC4CA4HDKCQIQogUJAQkDCwIiAgiFQSAgCMSItGA8JiwkDYgISjUEjIRiEhAg=");
    static bool QueueBanner(Bitmap tile)=>IsQueue(tile) ||
        (WideEntry(tile,QueueArea) && StartTitle(tile,queue2160,16,17,89,5,3,118));

    static QueueView QueueScene(Func<Rectangle,Bitmap> crop)
    {
        using var launch=crop(LaunchArea);
        if(WideEntry(launch,LaunchArea) && StartTitle(launch,launch2160,10,9,138,6,3,140))
            return QueueView.Launch;
        if(Native1050(launch) && StartTitle(launch,launch1050,10,9,138,6,3,140))return QueueView.Launch;
        if(launch.Height==LaunchArea.Height+ExtraRows?BandTitle(launch,launchTitle,10,9,138,6,3,140):
            StartTitle(launch,launchTitle,10,9,138,6,3,140))return QueueView.Launch;
        using var loading=crop(LoadingArea);
        if(EnteringTitle(loading))return LoadingChateau(loading)?QueueView.Chateau:QueueView.Match;
        if(WideEntry(loading,LoadingArea) && EntryLoadingMap(loading)!=null)return QueueView.Match;
        using var spawn=crop(SpawnArea);
        if(ArrivingChateau(spawn))return QueueView.Chateau;
        if(EntrySpawnMap(spawn)!=null)return QueueView.Match;
        using var queue=crop(QueueArea);
        if(QueueBanner(queue))return QueueView.Searching;

        // A partly legible banner still blocks cancellation. A missing title alone
        // is inconclusive during menus, loading, capture loss and HUD transitions.
        int dark=0,letters=0;
        for(int x=16;x<280;x+=4)for(int y=16;y<31;y+=2) {
            int green=queue.GetPixel(x,y).G;
            if(green<80)dark++;
            if(green>140)letters++;
        }
        if(dark>350 && letters>12)return QueueView.Unknown;
        using var bar=crop(BarArea);
        int red=0;
        for(int x=110;x<620;x+=20) {
            var c=bar.GetPixel(x,10);
            if(HealthRed(c))red++;
        }
        if(red<22)return QueueView.Unknown;
        foreach(int center in new[]{28,698}) {
            int white=0;
            for(int x=center-10;x<=center+10;x+=4)for(int y=26;y<=46;y+=4)
                if(bar.GetPixel(x,y).G>180)white++;
            if(white>=16)return QueueView.Unknown;
        }
        return QueueView.Chateau;
    }

    static QueueView SearchLayouts(Size size,Func<Rectangle,Point,Bitmap> crop)
    {
        QueueView result=QueueView.Unknown;
        int layouts=size.Width*9==size.Height*16?1:size.Width*9>size.Height*16?2:3;
        for(int i=0;i<layouts;i++){
            int layout=i==1 && layouts==2?2:i;
            var scene=QueueScene(r=>{
                var area=EntryArea(size,r);
                return crop(area,area==r?RaidOrigin(size,r,layout):Point.Empty);
            });
            // A visible queue or launch takes precedence over the shared health bar.
            if(scene==QueueView.Launch)return scene;
            if(scene==QueueView.Match || (scene==QueueView.Searching && result!=QueueView.Match)
                || result==QueueView.Unknown)result=scene;
        }
        if(size==new Size(2304,1440) && result is QueueView.Unknown or QueueView.Chateau){
            using var tile=crop(CountdownArea,Point.Empty);
            var digit=Countdown(tile);
            if(digit!=QueueView.Unknown)return digit;
        }
        return result;
    }

    enum ArrivalKind { None, Loading, Spawn, Chateau, Queue, RaidHud }
    readonly record struct Arrival(ArrivalKind Kind,string Map=null);
    sealed class ArrivalEvidence
    {
        public readonly long Since;
        public string Map { get; private set; }
        Arrival last;
        long previous;
        public ArrivalEvidence(long now)=>Since=now;
        public bool Expired(long now)=>now-Since>=180000;
        // A focus or display change can occur without an intervening frame.
        public void InterruptHud(){
            if(last.Kind==ArrivalKind.RaidHud)last=default;
        }
        public bool Confirm(Arrival signal,long now,bool background=false)
        {
            // The Château and raid can both look like a HUD during launch.
            // A covered window may confirm a named spawn, never a generic HUD.
            // Also discard a partial foreground match across a focus transition.
            if(background && signal.Kind==ArrivalKind.RaidHud)signal=default;
            if(Expired(now))return false;
            bool repeated=signal==last && now-previous is >=90 and <=1600;
            last=signal;
            previous=now;
            if(signal.Kind==ArrivalKind.Chateau)return true;
            if(!repeated)return false;
            switch(signal.Kind){
                case ArrivalKind.Loading:
                    if(KnownMap(signal.Map))Map=signal.Map;
                    return false;
                case ArrivalKind.Spawn:
                    if(!KnownMap(signal.Map))return false;
                    Map=signal.Map;
                    return true;
                case ArrivalKind.Queue:return now-Since>=3000;
                case ArrivalKind.RaidHud:return true;
                default:return false;
            }
        }
    }
    ArrivalEvidence arrival;
    long nextArrival;
    static Bitmap WindowTile(Bitmap frame,Rectangle r,Point origin){
        var tile=new Bitmap(r.Width,r.Height);
        using var g=Graphics.FromImage(tile);
        float s=DisplayScale(frame.Size);
        tile.Tag=frame.Size;
        g.DrawImage(frame,new Rectangle(0,0,r.Width,r.Height),r.X*s+origin.X,r.Y*s+origin.Y,r.Width*s,r.Height*s,GraphicsUnit.Pixel);
        return tile;
    }
    // Include a guard pixel for the scaled crop's bilinear filter.
    static Rectangle[] WatchRegions(Size size,bool launched){
        var regions=new System.Collections.Generic.List<Rectangle>();
        float scale=DisplayScale(size);
        void Add(Rectangle r,Point p){
            var box=Rectangle.FromLTRB(p.X+(int)Math.Floor(r.Left*scale)-1,p.Y+(int)Math.Floor(r.Top*scale)-1,
                p.X+(int)Math.Ceiling(r.Right*scale)+1,p.Y+(int)Math.Ceiling(r.Bottom*scale)+1);
            box.Intersect(new Rectangle(Point.Empty,size));
            if(!box.IsEmpty && !regions.Contains(box))regions.Add(box);
        }
        foreach(var r in launched?new[]{LoadingArea,SpawnArea,QueueArea}:new[]{LoadingArea,SpawnArea,QueueArea,LaunchArea,BarArea}){
            var area=EntryArea(size,r);
            if(area!=r)Add(area,Point.Empty);
            else foreach(var origin in RaidOrigins(size,r))Add(area,origin);
        }
        if(launched){
            Point mid=new(ViewLeft(size,scale),0);
            Add(StashBand,mid);
            Add(CompassBand,mid);
            Add(HealthBand,RaidOrigin(size,BarArea,2));
            foreach(var p in RaidOrigins(size,ReturnBand))Add(ReturnBand,p);
        }
        if(!launched && size==new Size(2304,1440))Add(CountdownArea,Point.Empty);
        return regions.ToArray();
    }
    // Used at startup and after a confirmed launch. The health bar is shared
    // by both scenes. Detect the compass rule and bearings, independent of keybinds.
    static readonly Rectangle CompassBand=new(980,60,600,58), HealthBand=new(1028,1348,510,24), StashBand=new(50,201,112,44),
        ReturnBand=new(1150,633,260,34);
    static bool HasCompass(Bitmap tile){
        // A thin bright rule crosses the screen below the compass bearings.
        // Ignore the central marker and tolerate breaks at quest icons.
        bool small=tile.Tag is Size s && DisplayScale(s)<.5f;
        int minimum=small?19:12;
        for(int y=40;y<=49;y++){
            int left=0,right=0;
            for(int x=6;x<596;x+=6){
                int line=tile.GetPixel(x,y).G;
                if(line<(small?55:85) || line-Math.Max(tile.GetPixel(x,y-6).G,tile.GetPixel(x,y+6).G)<(small?9:18))continue;
                if(x<285)left++;
                if(x>315)right++;
            }
            if(left>=minimum && right>=minimum)return HasBearings(tile);
        }
        return false;
    }
    // Compass letters move together as the player turns. Require two distinct
    // bright strokes at the observed spacing of adjacent cardinal directions.
    static bool HasBearings(Bitmap tile){
        Span<byte> strokes=stackalloc byte[200];
        strokes.Clear();
        for(int i=0;i<strokes.Length;i++){
            int x=3*i;
            for(int y=14;y<=31;y+=2){
                int v=tile.GetPixel(x,y).G;
                if(v<145 || v-Math.Min(tile.GetPixel(x,6).G,tile.GetPixel(x,37).G)<35)continue;
                strokes[i]=1;
                break;
            }
        }
        for(int i=0;i<140;i++){
            if(strokes[i]+strokes[i+1]+strokes[i+2]<2)continue;
            for(int j=i+51;j<=i+57;j++)
                if(strokes[j]+strokes[j+1]+strokes[j+2]>=2)return true;
        }
        return false;
    }
    static bool HealthRed(Color c)=>c.R>130 && c.R>c.G+75 && c.R>c.B+65;
    static int HealthSamples(Bitmap bar){
        int red=0;
        for(int x=0;x<bar.Width;x+=20){
            var c=bar.GetPixel(x,10);
            if(HealthRed(c))red++;
        }
        return red;
    }
    // A restart mid-raid can leave very little red. Verify the empty track
    // between both horizontal borders before accepting a shorter red fill.
    static bool HasHealthBar(Bitmap bar,int red){
        if(red>=15)return true;
        if(red==0 || !HealthRed(bar.GetPixel(0,10)))return false;
        int track=0;
        bool empty=false;
        for(int x=0;x<bar.Width;x+=20){
            var c=bar.GetPixel(x,10);
            if(HealthRed(c)){
                if(empty)return false;
                continue;
            }
            if(c.G>95 || Math.Abs(c.R-c.G)>22 || Math.Abs(c.B-c.G)>22)continue;
            int edge=c.G+24;
            if(bar.GetPixel(x,4).G>=edge && bar.GetPixel(x,16).G>=edge){
                empty=true;
                track++;
            }
        }
        return red+track>=21;
    }
    static ArrivalKind GameplayHud(Bitmap bar,Bitmap compass){
        int red=HealthSamples(bar);
        // Missing compass pixels can also mean a transient effect. Keep waiting.
        return HasHealthBar(bar,red) && HasCompass(compass)?ArrivalKind.RaidHud:ArrivalKind.None;
    }
    static Arrival Surroundings(Size size,Func<Rectangle,Point,Bitmap> crop){
        var mid=new Point(ViewLeft(size,DisplayScale(size)),0);
        using(var stash=crop(StashBand,mid))
            if(StashWidth(stash)>0)return new(ArrivalKind.Chateau);
        foreach(var p in RaidOrigins(size,ReturnBand)){
            using var back=crop(ReturnBand,p);
            if(ReturnTitle(back,4,4))
                return new(ArrivalKind.Chateau);
        }
        using var bar=crop(HealthBand,RaidOrigin(size,BarArea,2));
        using var compass=crop(CompassBand,mid);
        return new(GameplayHud(bar,compass));
    }
    static Arrival ReadArrival(Size size,Func<Rectangle,Point,Bitmap> crop,bool surroundings=true){
        foreach(var r in new[]{SpawnArea,LoadingArea,QueueArea}){
            var area=EntryArea(size,r);
            foreach(var origin in RaidOrigins(size,r)){
                using var tile=crop(area,area==r?origin:Point.Empty);
                if(r==SpawnArea){
                    if(ArrivingChateau(tile))return new(ArrivalKind.Chateau);
                    if(EntrySpawnMap(tile) is string map)return new(ArrivalKind.Spawn,map);
                }else if(r==LoadingArea){
                    if(EnteringTitle(tile) && LoadingChateau(tile))return new(ArrivalKind.Chateau);
                    if(EntryLoadingMap(tile) is string map)return new(ArrivalKind.Loading,map);
                }else if(QueueBanner(tile))return new(ArrivalKind.Queue);
                if(area!=r)break;
            }
        }
        return surroundings?Surroundings(size,crop):default;
    }
    static Arrival WindowArrival(Bitmap frame,bool surroundings=true)=>
        ReadArrival(frame.Size,(r,p)=>WindowTile(frame,r,p),surroundings);
    void ObserveArrival(Arrival signal,long now,bool background=false){
        if(arrival==null || !AwaitingSpawn || ending)return;
        // A timeout or pointer-only update cannot supply another confirmation.
        // Still let inventory interrupt evidence and Château cancel the launch.
        if(!background && wideFrame!=null && hubPerf.Source=="reuse" &&
           signal.Kind is not (ArrivalKind.None or ArrivalKind.Chateau))return;
        var old=arrival.Map;
        bool confirmed=arrival.Confirm(signal,now,background);
        if(!confirmed){
            if(old!=arrival.Map){
                cycle.ShowLoading(arrival.Map);
                hud.message=cycle.Status;
                hud.Invalidate();
                WriteLog("MATCH  Loading confirmed "+arrival.Map);
            }
            return;
        }
        if(signal.Kind is ArrivalKind.Chateau or ArrivalKind.Queue){
            FocusEvent("QUEUE CANCELLED");
            WriteLog("MATCH  Launch cancelled "+signal.Kind);
            ClearSearch();
            cycle=new RaidCycle();
            hud.message=cycle.Status;
            hud.Invalidate();
            return;
        }
        if(signal.Kind==ArrivalKind.RaidHud)FocusEvent("MISSED SPAWN RECOVERED");
        StartArrival(arrival.Map,signal.Kind);
    }
    void ProbeArrival(bool inventory){
        long now=Environment.TickCount64;
        if(now<nextArrival)return;
        nextArrival=now+180;
        // The same Tab screen is available in both locations. Wait for live HUD pixels.
        if(inventory){ObserveArrival(default,now);return;}
        var signal=ReadArrival(preparedDisplay,(r,p)=>{
            var tile=new Bitmap(r.Width,r.Height);
            tile.Tag=preparedDisplay;
            using var g=Graphics.FromImage(tile);
            CaptureRegion(g,r.X,r.Y,r.Width,r.Height,true,origin:p);
            return tile;
        });
        if(GetForegroundWindow()==queueWindow)ObserveArrival(signal,now);
    }
    static QueueView BackgroundScene(Bitmap frame)=>SearchLayouts(frame.Size,(r,origin)=>WindowTile(frame,r,origin));

    sealed class QueueEvidence
    {
        QueueView last;
        QueueView lastDigit;
        long digitAt;
        long first,previous;
        public bool Confirm(QueueView view,long ms)
        {
            if(view>=QueueView.One){
                bool descending=lastDigit==view+1 && ms-digitAt is >=250 and <=1350;
                lastDigit=view;
                digitAt=ms;
                last=view;
                return descending;
            }
            if(view==QueueView.Searching)lastDigit=QueueView.Unknown;
            if(view!=last || ms-previous>1600 || ms<previous)first=ms;
            last=view;
            previous=ms;
            return view==QueueView.Launch || (view==QueueView.Match && ms-first>=300) ||
                   (view==QueueView.Chateau && ms-first>=6500);
        }
    }

    static string AlertsOff=>Path.Combine(Path.GetDirectoryName(positionFile),"match-alerts-off.txt");
    bool matchAlerts=setup.MatchAlerts??!File.Exists(AlertsOff);
    nint queueWindow;
    uint queuePid;
    long queuedAt,nextBanner;
    QueueEvidence foregroundEvidence=new();
    CancellationTokenSource watch;
    Task watchTask=Task.CompletedTask;
    long resumeCaptureAt;
    bool WaitForCapture(long now){
        if(!watchTask.IsCompleted){
            if(stoppingSince==0 || now-stoppingSince<3000)return true;
            if(!captureQuarantined)FocusEvent("BACKGROUND TIMEOUT, DXGI QUARANTINED");
            captureQuarantined=true;
            return false;
        }
        captureQuarantined=false;
        if(resumeCaptureAt==0)return false;
        if(now<resumeCaptureAt)return true;
        resumeCaptureAt=0;
        FocusEvent("FOREGROUND CAPTURE RESUMED");
        return false;
    }
    MatchToast toast;

    void ArmSearch()
    {
        InterruptLocation();
        queueWindow=gameWindow;
        GetWindowThreadProcessId(queueWindow,out queuePid);
        processStamp=ProcessStamp(queuePid);
        queueSize=preparedDisplay;
        queueDisplay=Screen.PrimaryScreen.Bounds.Size;
        sessionGeneration++;
        failures=0;
        nextWatch=nextIdentityCheck=0;
        queuedAt=Environment.TickCount64;
        FocusEvent("QUEUE CONFIRMED");
        nextBanner=queuedAt+900;
        foregroundEvidence=new();
        WriteLog("MATCH  Queue confirmed "+preparedDisplay+" alerts="+matchAlerts);
    }

    void ClearSearch()
    {
        arrival=null;
        queueWindow=0;
        StopWatchCapture();
        sessionGeneration++;
        queuePid=0;
        queuedAt=nextArrival=nextBanner=processStamp=0;
        foregroundEvidence=new();
    }

    void SearchResult(bool found,bool notify)
    {
        var target=queueWindow;
        var pid=queuePid;
        cycle=new RaidCycle();
        if(found){
            cycle.Found(DateTime.UtcNow);
            arrival=new ArrivalEvidence(Environment.TickCount64);
            nextArrival=0;
        }else {FocusEvent("QUEUE CANCELLED");ClearSearch();}
        hud.message=cycle.Status;
        hud.Invalidate();
        Invalidate();
        WriteLog("MATCH  "+(found?"Launching or entering":"Queue banner gone in Chateau")+(notify?" · background":""));
        if(notify)ShowMatchToast(target,pid,found?"Match found":"Search stopped",
            found?"Your expedition is launching.":"The search banner disappeared in the Château.");
    }

    void CheckBanner()
    {
        long now=Environment.TickCount64;
        if(queueWindow==0 || arrival!=null || now<nextBanner)return;
        nextBanner=now+800;
        var scene=SearchLayouts(preparedDisplay,(r,origin)=>{
            var tile=new Bitmap(r.Width,r.Height);
            tile.Tag=preparedDisplay;
            using var g=Graphics.FromImage(tile);
            CaptureRegion(g,r.X,r.Y,r.Width,r.Height,true,origin:origin);
            return tile;
        });
        if(GetForegroundWindow()==queueWindow && foregroundEvidence.Confirm(scene,now)){
            WriteLog("MATCH  Foreground signal="+scene+" toast=off");
            SearchResult(scene!=QueueView.Chateau,false);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool IsIconic(nint hwnd);

    void ResetLostSearch(){
        toast?.Close();
        toast=null;
        FocusEvent("STALE SEARCH RESET");
        ClearSearch();
        cycle=new RaidCycle();
        InterruptLocation();
        nextEntryCheck=default;
        if(AwaitingSpawn && !ending)ShowWaitingStatus();
    }

    void UpdateWatch(bool focused)
    {
        focusTrace.Pump();
        if(focused && (wasFocused!=true || liveWindow!=gameWindow))CheckGameSession();
        if(wasFocused!=focused){
            arrival?.InterruptHud();
            ForgetBoxMove();
            wasFocused=focused;
            FocusEvent("FOCUS CHANGED");
        }
        if(focused) {
            toast?.Close();
            toast=null;
            if(watch!=null){
                StopWatchCapture();
                resumeCaptureAt=Environment.TickCount64;
            }
        }
        if(queueWindow==0)return;
        if(!matchAlerts)StopWatchCapture();
        long now=Environment.TickCount64;
        bool valid=QueueIdentity(focused,now);
        if(!valid)FocusEvent("GAME PROCESS CHANGED");
        GetWindowThreadProcessId(queueWindow,out var pid);
        if(!valid || !automatic.Checked || !AwaitingSpawn || ending ||
           (focused && gameWindow!=queueWindow) || (arrival?.Expired(Environment.TickCount64) ?? (Environment.TickCount64-queuedAt>600000))) {
            WriteLog("MATCH  Reset search ageMs="+(Environment.TickCount64-queuedAt)+
                " pidChanged="+(pid!=queuePid)+" windowChanged="+(focused && gameWindow!=queueWindow));
            ResetLostSearch();
            return;
        }
        if(!focused && matchAlerts && pid==queuePid && pid!=0 && !displayDirty && preparedDisplay==queueSize && now>=nextWatch && watch==null && watchTask.IsCompleted && HungerFocused(queueWindow)) {
            watch=new();
            WriteLog("MATCH  Background check started minimized="+IsIconic(queueWindow));
            watchTask=WatchSearch(watch,queueWindow,pid,preparedDisplay,queuedAt);
        }
    }

    async Task WatchSearch(CancellationTokenSource owner,nint hwnd,uint pid,Size size,long since)
    {
        var token=owner.Token;
        long id=sessionGeneration;
        stoppingSince=0;
        bool launched=arrival!=null;
        void Post(bool found,Arrival signal,long stamp){
            if(token.IsCancellationRequested)return;
            BeginInvoke((Action)(()=>{
                if(token.IsCancellationRequested || !CurrentWatch(owner,id,hwnd,pid))return;
                if(GetForegroundWindow()==hwnd)return;
                if(found && arrival==null)SearchResult(true,true);
                ObserveArrival(signal,stamp,background:true);
            }));
        }
        try {
            if(scanner!=null)await scanner.SuspendCapture();
            if(token.IsCancellationRequested || !CurrentWatch(owner,id,hwnd,pid))return;
            FocusEvent("FOREGROUND SUSPENDED");
            var result=await Task.Run(()=>{
                var evidence=new QueueEvidence();
                var regions=WatchRegions(size,launched);
                Arrival prior=default;
                long priorAt=0;
                Duplication.WindowStream stream=null;
                long lastFrame=Environment.TickCount64,lastPixels=lastFrame;
                try {
                    while(!token.IsCancellationRequested && GetForegroundWindow()!=hwnd) {
                        GetWindowThreadProcessId(hwnd,out uint current);
                        if(current!=pid)return QueueView.Unknown;
                        long now=Environment.TickCount64;
                        QueueView confirmed=QueueView.Unknown;
                        if(!IsIconic(hwnd)) {
                            if(stream==null){
                                if(token.IsCancellationRequested || GetForegroundWindow()==hwnd)return QueueView.Unknown;
                                stream=new Duplication.WindowStream(hwnd,size);
                                BeginInvoke((Action)(()=>{
                                    if(watch==owner && sessionGeneration==id){
                                        backgroundActive=true;
                                        FocusEvent("BACKGROUND CAPTURE STARTED");
                                    }
                                }));
                            }
                            stream.Read(frame=>{
                                lastPixels=now;
                                if(launched){
                                    var signal=WindowArrival(frame);
                                    Post(false,signal,now);
                                    return;
                                }
                                var view=BackgroundScene(frame);
                                if(view!=QueueView.Unknown)lastFrame=now;
                                var observed=view==QueueView.Match?WindowArrival(frame,false):default;
                                if(evidence.Confirm(view,now)){
                                    if(view==QueueView.Chateau){confirmed=view;return;}
                                    launched=true;
                                    regions=WatchRegions(size,true);
                                    // The alert itself can be triggered by the last two spawn frames.
                                    if(prior.Kind!=ArrivalKind.None && now-priorAt<=1600){
                                        Post(true,prior,priorAt);
                                        Post(false,observed,now);
                                    }else Post(true,observed,now);
                                }
                                prior=observed;
                                priorAt=now;
                            },regions);
                        }
                        if(confirmed!=QueueView.Unknown)return confirmed;
                        if(IsIconic(hwnd))lastPixels=now;
                        else if(now-lastPixels>12000)throw new TimeoutException("No background frames");
                        if(!launched && now-since>=300000 && now-lastFrame>12000)return QueueView.Unknown;
                        if(token.WaitHandle.WaitOne(480))break;
                    }
                    return QueueView.Unknown;
                } finally { stream?.Dispose(); }
            });
            if(token.IsCancellationRequested || !CurrentWatch(owner,id,hwnd,pid))return;
            failures=0;
            bool away=GetForegroundWindow()!=hwnd;
            WriteLog("MATCH  Background result="+result+" away="+away);
            if(!away)return;
            if(result==QueueView.Chateau)SearchResult(false,away);
            else if(!launched && away && Environment.TickCount64-since>=300000)CheckReminder();
        } catch(Exception ex) {
            if(!token.IsCancellationRequested && CurrentWatch(owner,id,hwnd,pid)) {
                WriteLog("MATCH  Window check unavailable: "+ex.GetType().Name);
                nextWatch=Environment.TickCount64+Math.Min(15000,500L<<Math.Min(5,failures++));
                if(!launched && Environment.TickCount64-since>=300000 && GetForegroundWindow()!=hwnd)CheckReminder();
            }
        } finally {
            if(watch==owner)watch=null;
            backgroundActive=false;
            if(!IsDisposed && !Disposing)FocusEvent("BACKGROUND CAPTURE DISPOSED");
            stoppingSince=0;
            owner.Dispose();
        }
    }

    void CheckReminder()
    {
        var target=queueWindow;
        var pid=queuePid;
        ClearSearch();
        cycle=new RaidCycle();
        hud.message=cycle.Status;
        hud.Invalidate();
        Invalidate();
        ShowMatchToast(target,pid,"Check HUNGER","Couldn’t verify the search in the background.");
    }
}
