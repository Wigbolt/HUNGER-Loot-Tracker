// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot
{
    enum EntrySignal { Queue, Loading, Spawn }
    sealed class RaidCycle
    {
        public string status="Waiting for spawn";
        DateTime queued,loading,seen;
        EntrySignal candidate;
        string candidateMap;
        int hits,turn;
        public void Interrupt() { hits=0; }
        public bool Searching=>status=="Searching for a raid";
        DateTime matchUntil;
        public void Found(DateTime now)
        {
            status="Match found";
            matchUntil=now.AddMinutes(2);
        }
        public EntrySignal Next(DateTime now,bool advance=true)
        {
            if(hits>0 && (now-seen).TotalSeconds<1) return candidate;
            if((now-loading).TotalSeconds<90) return EntrySignal.Spawn;
            int next=turn+1;
            if(advance)turn=next;
            if(now<matchUntil || (now-queued).TotalMinutes<10)
                return next%2==0?EntrySignal.Loading:EntrySignal.Spawn;
            if(advance)status="Waiting for spawn";
            // Check the queue first, then alternate it with spawn and loading.
            return (next%4) switch { 2=>EntrySignal.Spawn,0=>EntrySignal.Loading,_=>EntrySignal.Queue };
        }
        public bool Observe(EntrySignal signal,bool match,DateTime now,string map=null)
        {
            if(!match || (signal!=EntrySignal.Queue && !KnownMap(map))) { Interrupt(); return false; }
            if(signal!=candidate || map!=candidateMap || now<seen || (now-seen).TotalSeconds>1) hits=0;
            if(hits>0 && (now-seen).TotalMilliseconds<90) return false;
            seen=now;
            candidate=signal;
            candidateMap=map;
            if(++hits<2) return false;
            Interrupt();
            if(signal==EntrySignal.Queue) {
                queued=now;
                status="Searching for a raid";
            } else if(signal==EntrySignal.Loading) {
                loading=now;
                status="Loading "+map;
            } else return true;
            return false;
        }
    }

    static string ManualStartFile { get { return Path.Combine(Path.GetDirectoryName(positionFile),"manual-start.txt"); } }
    bool autoStart=setup.AutoStart??!File.Exists(ManualStartFile),readyForBag;
    RaidCycle cycle=new RaidCycle();
    DateTime nextEntryCheck;
    readonly Bitmap[] entryTiles=new Bitmap[5];
    Bitmap EntryTile(int index,Rectangle area)
    {
        var old=entryTiles[index];
        if(old!=null && old.Size==area.Size)return old;
        old?.Dispose();
        return entryTiles[index]=new Bitmap(area.Width,area.Height);
    }

    T ReadEntry<T>(Rectangle area,Bitmap tile,Func<Bitmap,T> read)
    {
        tile.Tag=scale<.5f?preparedDisplay:null;
        if(!TallHud(preparedDisplay) || area==LoadingArea)return ReadRaidTile(area,tile,read);
        using(var g=Graphics.FromImage(tile))CaptureRegion(g,area.X,area.Y,area.Width,area.Height,true);
        return read(tile);
    }
    bool AwaitingSpawn {
        get {
            var size=preparedDisplay.IsEmpty?Screen.PrimaryScreen.Bounds.Size:preparedDisplay;
            return autoStart && DisplayScale(size)>0 && (reported || (start==null && !readyForBag));
        }
    }

    bool hubPaused;
    DateTime returnSeen;
    bool Returning(bool match,DateTime now)
    {
        bool confirmed=match && now>returnSeen && (now-returnSeen).TotalSeconds<=1;
        returnSeen=match?now:DateTime.MinValue;
        return confirmed;
    }

    DateTime nextQueueCheck;
    int queueHits;
    string lastHubSignal;
    string HubSignal(DateTime now)
    {
        if(now<nextQueueCheck) return null;
        int i=(int)EntrySignal.Queue;
        var a=EntryArea(preparedDisplay,QueueArea);
        string signal=ReadEntry(a,EntryTile(i,a),IsQueue)?"Plotting Approach":null;
        if(signal==null && TallHud(preparedDisplay)){
            // The Château titles are anchored to the bottom left and top center.
            bool Check(Rectangle r,Point origin,Func<Bitmap,bool> match,int index){
                var b=EntryTile(index,r);
                using(var g=Graphics.FromImage(b))CaptureRegion(g,r.X,r.Y,r.Width,r.Height,true,origin:origin);
                return match(b);
            }
            if(Check(LoadingArea,RaidOrigin(preparedDisplay,LoadingArea,2),
                     b=>EnteringTitle(b) && LoadingChateau(b),(int)EntrySignal.Loading) ||
               Check(SpawnArea,Point.Empty,ArrivingChateau,(int)EntrySignal.Spawn))
                signal="The Chateau";
        }
        if((now-nextQueueCheck).TotalSeconds>1 || signal!=lastHubSignal)queueHits=0;
        lastHubSignal=signal;
        queueHits=signal!=null && GetForegroundWindow()==gameWindow ? queueHits+1 : 0;
        nextQueueCheck=now.AddMilliseconds(queueHits>0?135:2400);
        return queueHits>=2?signal:null;
    }

    void PauseAtHub(string signal)
    {
        hubPaused=true;
        hud.message="Raid paused · Ctrl + F11";
        hud.Invalidate();
        gain.Stop();
        WriteLog("RAID PAUSED  "+signal+". Awaiting outcome.");
        Invalidate();
        if(autoReport && overlayEnabled) ShowRaidOverlay(gameWindow);
    }

    DateTime nextLocationCheck,lastLocationCheck;
    int compassHits,hubLooks;
    string locationLabel="Detecting…";
    bool LocationDue(DateTime now)=>AwaitingSpawn && !hubPaused && arrival==null && queueWindow==0 &&
        cycle.status=="Waiting for spawn" && now>=nextLocationCheck;
    void InterruptLocation(){
        compassHits=hubLooks=0;
        nextLocationCheck=lastLocationCheck=default;
        locationLabel="Detecting…";
    }
    void ShowWaitingStatus(){
        string text=cycle.status=="Waiting for spawn"?locationLabel:cycle.status;
        if(hud.message==text)return;
        hud.message=text;
        hud.Invalidate();
        if(!developerMode && page==0)Invalidate(new Rectangle(0,69,ClientSize.Width,78));
        WriteLog("RAID WAIT  "+text);
        Invalidate();
    }
    void AtStash(){
        InterruptLocation();
        locationLabel="In Château";
        if(AwaitingSpawn && !hubPaused)ShowWaitingStatus();
    }
    // A cold start has no queue history. Require consecutive foreground samples,
    // and never resurrect a raid after its report has already been saved.
    bool ProbeLocation(DateTime now){
        if(!LocationDue(now))return false;
        Bitmap Tile(int index,Rectangle area,Point origin){
            var tile=EntryTile(index,area);
            tile.Tag=scale<.5f?preparedDisplay:null;
            using var g=Graphics.FromImage(tile);
            CaptureRegion(g,area.X,area.Y,area.Width,area.Height,true,origin:origin);
            return tile;
        }
        var mid=new Point(viewLeft,0);
        var bar=Tile(3,HealthBand,RaidOrigin(preparedDisplay,BarArea,2));
        int red=HealthSamples(bar);
        bool compass=red>=15 && HasCompass(Tile(4,CompassBand,mid));
        if(GetForegroundWindow()!=gameWindow){InterruptLocation();return false;}
        if((now-lastLocationCheck).TotalMilliseconds is <90 or >1600)compassHits=hubLooks=0;
        lastLocationCheck=now;
        compassHits=compass?compassHits+1:0;
        hubLooks=!compass && red>=22?Math.Min(3,hubLooks+1):0;
        nextLocationCheck=now.AddMilliseconds(compassHits is 1 or 2 || hubLooks is 1 or 2?200:1000);
        if(compassHits>=3 && !reported){
            StartArrival(null,ArrivalKind.RaidHud);
            return true;
        }
        if(hubLooks>=3)locationLabel="Likely Château";
        else if(compass || red<15)locationLabel="Detecting…";
        return false;
    }

    void StartArrival(string map,ArrivalKind kind){
        if(!AwaitingSpawn || ending)return;
        ResetRun();
        raidLocation=map;
        hud.PromptAtSpawn();
        WriteLog("AUTO START  "+(map??"unknown map")+" via "+kind+". Awaiting starting gear.");
    }

    void ProbeEntry()
    {
        CheckBanner();
        if(arrival!=null){ProbeArrival(false);return;}
        DateTime now=DateTime.UtcNow;
        if(ProbeLocation(now))return;
        if(now<nextEntryCheck){ShowWaitingStatus();return;}
        EntrySignal signal=cycle.Next(now);
        var area=EntryArea(preparedDisplay,signal==EntrySignal.Queue?QueueArea:signal==EntrySignal.Loading?LoadingArea:SpawnArea);
        int index=(int)signal;
        var tile=EntryTile(index,area);
        string map=signal==EntrySignal.Loading?ReadEntry(area,tile,LoadingMap):
            signal==EntrySignal.Spawn?ReadEntry(area,tile,SpawnMap):null;
        bool match=signal==EntrySignal.Queue?ReadEntry(area,tile,IsQueue):map!=null;
        nextEntryCheck=now.AddMilliseconds(match || signal==EntrySignal.Queue?120:290);
        if(GetForegroundWindow()!=gameWindow) { cycle.Interrupt(); return; }
        bool spawn=cycle.Observe(signal,match,now,map);
        if(match && signal==EntrySignal.Queue && !cycle.Searching)WriteLog("MATCH  Queue seen, awaiting confirmation");
        if(cycle.Searching && signal==EntrySignal.Queue && match && queueWindow==0)ArmSearch();
        if(!cycle.Searching && queueWindow!=0)ClearSearch();
        if(spawn) {
            StartArrival(map,ArrivalKind.Spawn);
        } else ShowWaitingStatus();
    }
}
