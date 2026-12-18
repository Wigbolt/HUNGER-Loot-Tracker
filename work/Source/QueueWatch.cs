// SPDX-License-Identifier: GPL-3.0-only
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
    static QueueView QueueScene(Func<Rectangle,Bitmap> crop)
    {
        using var launch=crop(LaunchArea);
        if(launch.Height==LaunchArea.Height+ExtraRows?BandTitle(launch,launchTitle,10,9,138,6,3,140):
            StartTitle(launch,launchTitle,10,9,138,6,3,140))return QueueView.Launch;
        using var loading=crop(LoadingArea);
        if(EnteringTitle(loading))return LoadingChateau(loading)?QueueView.Chateau:QueueView.Match;
        using var spawn=crop(SpawnArea);
        if(ArrivingChateau(spawn))return QueueView.Chateau;
        if(SpawnMap(spawn)!=null)return QueueView.Match;
        using var queue=crop(QueueArea);
        if(IsQueue(queue))return QueueView.Searching;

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
            if(c.R>130 && c.R>c.G+75 && c.R>c.B+65)red++;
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

    static QueueView BackgroundScene(Bitmap frame)=>SearchLayouts(frame.Size,(r,origin)=>{
        var tile=new Bitmap(r.Width,r.Height);
        using var g=Graphics.FromImage(tile);
        float s=DisplayScale(frame.Size);
        g.DrawImage(frame,new Rectangle(0,0,r.Width,r.Height),r.X*s+origin.X,r.Y*s+origin.Y,r.Width*s,r.Height*s,GraphicsUnit.Pixel);
        return tile;
    });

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
    MatchToast toast;

    void ArmSearch()
    {
        queueWindow=gameWindow;
        GetWindowThreadProcessId(queueWindow,out queuePid);
        queuedAt=Environment.TickCount64;
        nextBanner=queuedAt+900;
        foregroundEvidence=new();
        WriteLog("MATCH  Queue confirmed "+preparedDisplay+" alerts="+matchAlerts);
    }

    void ClearSearch()
    {
        queueWindow=0;
        watch?.Cancel();
        watch=null;
    }

    void SearchResult(bool found,bool notify)
    {
        var target=queueWindow;
        var pid=queuePid;
        ClearSearch();
        cycle=new RaidCycle();
        if(found)cycle.Found(DateTime.UtcNow);
        hud.message=cycle.status;
        hud.Invalidate();
        Invalidate();
        WriteLog("MATCH  "+(found?"Launching or entering":"Queue banner gone in Chateau")+(notify?" · background":""));
        if(notify)ShowMatchToast(target,pid,found?"Match found":"Search stopped",
            found?"Your expedition is launching.":"The search banner disappeared in the Château.");
    }

    void CheckBanner()
    {
        long now=Environment.TickCount64;
        if(queueWindow==0 || now<nextBanner)return;
        nextBanner=now+800;
        var scene=SearchLayouts(preparedDisplay,(r,origin)=>{
            var tile=new Bitmap(r.Width,r.Height);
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

    void UpdateWatch(bool focused)
    {
        if(focused) {
            toast?.Close();
            toast=null;
            watch?.Cancel();
            watch=null;
        }
        if(queueWindow==0)return;
        GetWindowThreadProcessId(queueWindow,out var pid);
        if(pid!=queuePid || pid==0 || !automatic.Checked || !AwaitingSpawn || ending ||
           (focused && gameWindow!=queueWindow) || Environment.TickCount64-queuedAt>600000) {
            ClearSearch();
            return;
        }
        if(!focused && matchAlerts && watch==null && HungerFocused(queueWindow)) {
            watch=new();
            WriteLog("MATCH  Background check started minimized="+IsIconic(queueWindow));
            WatchSearch(watch,queueWindow,pid,preparedDisplay,queuedAt);
        }
    }

    async void WatchSearch(CancellationTokenSource owner,nint hwnd,uint pid,Size size,long since)
    {
        var token=owner.Token;
        try {
            var result=await Task.Run(()=>{
                var evidence=new QueueEvidence();
                Duplication.WindowStream stream=null;
                long lastFrame=Environment.TickCount64;
                try {
                    while(!token.IsCancellationRequested && GetForegroundWindow()!=hwnd) {
                        GetWindowThreadProcessId(hwnd,out uint current);
                        if(current!=pid)return QueueView.Unknown;
                        long now=Environment.TickCount64;
                        QueueView confirmed=QueueView.Unknown;
                        if(!IsIconic(hwnd)) {
                            stream??=new Duplication.WindowStream(hwnd,size);
                            stream.Read(frame=>{
                                var view=BackgroundScene(frame);
                                if(view!=QueueView.Unknown)lastFrame=now;
                                if(evidence.Confirm(view,now))confirmed=view;
                            });
                        }
                        if(confirmed!=QueueView.Unknown)return confirmed;
                        if(now-since>=300000 && now-lastFrame>12000)return QueueView.Unknown;
                        if(token.WaitHandle.WaitOne(480))break;
                    }
                    return QueueView.Unknown;
                } finally { stream?.Dispose(); }
            });
            if(token.IsCancellationRequested)return;
            bool away=GetForegroundWindow()!=hwnd;
            WriteLog("MATCH  Background result="+result+" away="+away);
            if(result!=QueueView.Unknown)SearchResult(result!=QueueView.Chateau,away);
            else if(away && Environment.TickCount64-since>=300000)CheckReminder();
        } catch(Exception ex) {
            if(!token.IsCancellationRequested) {
                WriteLog("MATCH  Window check unavailable: "+ex.Message);
                try {
                    await Task.Delay((int)Math.Max(0,300000-(Environment.TickCount64-since)),token);
                    if(!token.IsCancellationRequested && GetForegroundWindow()!=hwnd)CheckReminder();
                } catch(OperationCanceledException) { }
            }
        } finally {
            if(watch==owner)watch=null;
            owner.Dispose();
        }
    }

    void CheckReminder()
    {
        var target=queueWindow;
        var pid=queuePid;
        ClearSearch();
        cycle=new RaidCycle();
        hud.message=cycle.status;
        hud.Invalidate();
        Invalidate();
        ShowMatchToast(target,pid,"Check HUNGER","Couldn’t verify the search in the background.");
    }
}
