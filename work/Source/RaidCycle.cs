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
        public EntrySignal Next(DateTime now)
        {
            if(hits>0 && (now-seen).TotalSeconds<1) return candidate;
            if((now-loading).TotalSeconds<90) return EntrySignal.Spawn;
            if(now<matchUntil || (now-queued).TotalMinutes<10)
                return ++turn%2==0?EntrySignal.Loading:EntrySignal.Spawn;
            status="Waiting for spawn";
            // Check the queue first, then alternate it with spawn and loading.
            return (++turn%4) switch { 2=>EntrySignal.Spawn,0=>EntrySignal.Loading,_=>EntrySignal.Queue };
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
    bool autoStart=!File.Exists(ManualStartFile),readyForBag;
    RaidCycle cycle=new RaidCycle();
    DateTime nextEntryCheck;
    readonly Bitmap[] entryTiles=new Bitmap[3];
    Bitmap EntryTile(int index,Rectangle area)
    {
        var old=entryTiles[index];
        if(old!=null && old.Size==area.Size)return old;
        old?.Dispose();
        return entryTiles[index]=new Bitmap(area.Width,area.Height);
    }

    T ReadEntry<T>(Rectangle area,Bitmap tile,Func<Bitmap,T> read)
    {
        if(!TallHud(preparedDisplay) || area==LoadingArea)return ReadRaidTile(area,tile,read);
        using(var g=Graphics.FromImage(tile))CaptureRegion(g,area.X,area.Y,area.Width,area.Height,true);
        return read(tile);
    }
    bool AwaitingSpawn {
        get {
            var size=preparedDisplay.IsEmpty?Screen.PrimaryScreen.Bounds.Size:preparedDisplay;
            return autoStart && RaidDisplay(size) && (reported || (start==null && !readyForBag));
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

    void ProbeEntry()
    {
        CheckBanner();
        DateTime now=DateTime.UtcNow;
        if(now<nextEntryCheck) return;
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
            if(!AwaitingSpawn || ending) return;
            ResetRun();
            raidLocation=map;
            hud.PromptAtSpawn();
            WriteLog("AUTO START  "+map+" spawn confirmed. Awaiting starting gear.");
        } else if(hud.message!=cycle.status) {
            hud.message=cycle.status;
            hud.Invalidate();
            if(!developerMode && page==0)Invalidate(new Rectangle(0,69,ClientSize.Width,78));
            WriteLog("RAID WAIT  "+cycle.status);
            Invalidate();
        }
    }

    void AddStartSetting(Form dialog)
    {
        var toggle=new PanelCheck { Text="Auto raid start",Checked=autoStart,
            Bounds=new Rectangle(410,123,174,32),ForeColor=Paper,Font=Font,UseCompatibleTextRendering=true };
        dialog.Controls.Add(toggle);
        dialog.FormClosing+=delegate {
            if(toggle.Checked==autoStart) return;
            try {
                if(toggle.Checked) File.Delete(ManualStartFile);
                else {
                    Directory.CreateDirectory(Path.GetDirectoryName(ManualStartFile));
                    File.WriteAllText(ManualStartFile,"manual");
                }
                autoStart=toggle.Checked;
                ClearSearch();
                cycle=new RaidCycle();
                if(start==null) {
                    readyForBag=false;
                    hud.message=AwaitingSpawn?cycle.status:"Open inventory to start tracking";
                    hud.Invalidate();
                }
                UpdateOverview();
                Invalidate();
            } catch(Exception ex) { MessageBox.Show(dialog,ex.Message,"Could not save auto start"); }
        };
    }
}
