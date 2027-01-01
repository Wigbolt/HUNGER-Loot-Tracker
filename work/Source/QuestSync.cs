// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot {
    sealed record QuestReading(string Tab,string[] Ids,bool CompleteTimed=false){
        internal bool Done=>Tab is "done" or "timed-done" or "hand-in";
    }
    static readonly Lazy<Dictionary<string,string>> questNames=new(()=>{
        var names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var q in questDefinitions.Value){
            names[q.English]=q.Id;
        }
        return names;
    });
    static readonly Lazy<Dictionary<string,QuestDef>> questIds=new(()=>questDefinitions.Value.ToDictionary(q=>q.Id));
    static int ApplyJournal(List<QuestGoal> goals,QuestReading reading,DateTime now){
        if(reading.Tab is not ("done" or "active" or "timed-done" or "timed-active" or "pinned" or "accepted" or "hand-in"))return 0;
        var ids=reading.Ids.ToHashSet();
        int updated=0;
        for(int i=0;i<goals.Count;i++){
            var goal=goals[i];
            if(goal.Id==null || goal.Locked || !ids.Contains(goal.Id) || !questIds.Value.TryGetValue(goal.Id,out var def))continue;
            if(reading.Tab=="hand-in" && goal.State!=QuestState.Tracking)continue;
            if(reading.Tab=="pinned" && goal.State==QuestState.Available &&
                goal.Observed!=null && def.Kind=="daily")continue;
            bool story=def.Kind=="story";
            if(story && reading.Tab.StartsWith("timed-",StringComparison.Ordinal))continue;
            var state=reading.Done?QuestState.Done:QuestState.Tracking;
            // A stale pinned objective cannot reopen a finished quest. Timed
            // quests can be accepted again in the active journal.
            if(goal.Observed!=null && goal.State==QuestState.Done && !reading.Done && (story || reading.Tab=="pinned"))continue;
            if(goal.State==state && goal.Observed!=null && now-goal.Observed.Value<TimeSpan.FromHours(1))continue;
            goals[i]=goal with {State=state,Observed=now};
            updated++;
        }
        return updated;
    }

    static bool SameTimedList(QuestReading prior,QuestReading reading,bool fresh)=>
        fresh && prior is {Tab:"timed-active",CompleteTimed:true} && reading is {Tab:"timed-active",CompleteTimed:true} &&
        reading.Ids.Length>0 && prior.Ids.SequenceEqual(reading.Ids);
    static int RetireMissingDailies(List<QuestGoal> goals,QuestReading reading){
        if(reading.Tab!="timed-active" || !reading.CompleteTimed || reading.Ids.Length==0)return 0;
        int count=0;
        for(int i=0;i<goals.Count;i++){
            var q=goals[i];
            if(q.Locked || q.State!=QuestState.Tracking || q.Observed==null || q.Id==null ||
                questIds.Value.GetValueOrDefault(q.Id)?.Kind!="daily" || reading.Ids.Contains(q.Id))continue;
            goals[i]=q with {State=QuestState.Available};
            count++;
        }
        return count;
    }
    string questNotice;
    long nextQuestProbe,nextPinnedProbe,questSampleAt;
    bool questBusy,questKey,questDialog;
    QuestReading previousQuests;
    string questRoot;
    int questGeneration;
    static bool FreshQuestFrame(string path)=>path is not ("reuse" or "waiting" or "protected");
    bool journalOpen;
    void ForgetJournal(){
        CloseJournalBadge();
        journalOpen=false;
        previousQuests=null;
        questGeneration++;
    }
    static string[] AgreedQuests(QuestReading prior,QuestReading reading,bool fresh)=>
        prior?.Tab==reading.Tab && fresh?reading.Ids.Intersect(prior.Ids).ToArray():[];
    long questRetry,journalHintUntil;
    System.Windows.Forms.Timer questKeys;
    void WatchQuestKeys(bool enable){
        if(enable && questKeys==null){
            questKeys=new(){Interval=25};
            questKeys.Tick+=(_,_)=>{
                bool focused=gameWindow!=0 && GetForegroundWindow()==gameWindow && QuestTrackingActive;
                JournalKey(focused);
            };
        }
        if(questKeys!=null)questKeys.Enabled=enable;
    }
    void PromptJournal(long now){
        if(!QuestTrackingActive || scale<=0)return;
        nextQuestProbe=0;
        questRetry=now+1800;
        if(journalOpen && journalBadge?.Visible==true && badgeTab!=null)return;
        journalHintUntil=now+3500;
        journalBadge??=new();
        journalBadge.Place(viewLeft,scale,"Looking for journal…",[]);
    }
    void JournalKey(bool focused){
        bool pressed=focused && GetAsyncKeyState((int)Keys.J)<0;
        long now=Environment.TickCount64;
        if(pressed && !journalShortcut)PromptJournal(now);
        journalShortcut=pressed;
        if(!focused || !QuestTrackingActive || now>journalHintUntil && now-badgeSeen>2500){
            if(journalBadge?.Visible==true || badgeTab!=null)CloseJournalBadge();
        }
        else if(now<journalHintUntil && now>=questRetry && !journalOpen)
            journalBadge?.Place(viewLeft,scale,"No journal found · F5",[]);
        bool key=focused && GetAsyncKeyState((int)Keys.F5)<0;
        if(!focused)questRetry=0;
        if(key && !questKey)PromptJournal(now);
        questKey=key;
    }
    void ApplyQuestPreferences(){
        if(!setup.QuestTracking){
            ForgetJournal();
            questNotice=null;
            journalHintUntil=questRetry=0;
            SyncQuestShortcut(false);
        }
        // The visible marker and its open card both depend on the enabled kinds.
        questLayer?.Clear();
        questLoot.Clear();
        questHints=null;
        nextQuestLoad=0;
        atlasQuests?.Invalidate();
    }
    void ProbeJournal(){
        if(!setup.QuestTracking)return;
        long now=Environment.TickCount64;
        bool force=now<questRetry;
        // Once the journal is open, keep the list in the next GPU capture.
        // This avoids missing a row as it scrolls past during a probe round trip.
        if((force || journalOpen && now-nextQuestProbe<1500) && !questDialog && wideFrame!=null)
            wideFrame.Request(new(0,0,800,1440),new Point(viewLeft,0));
        if(questDialog || questBusy || (!force && now<nextQuestProbe) || NeedsCharacter || gameWindow==IntPtr.Zero ||
            GetForegroundWindow()!=gameWindow || captureQuarantined)return;
        nextQuestProbe=now+650;
        if(questRoot!=CharacterRoot){
            ForgetJournal();questRoot=CharacterRoot;questNotice=null;
            if(force)PromptJournal(now);
        }
        try{
            bool Ready(Rectangle r){
                if(wideFrame==null || wideFrame.StashReady(r))return true;
                nextQuestProbe=now;
                return false;
            }
            Bitmap Take(int x,int y,int width,int height){
                var b=new Bitmap(width,height);
                try{
                    using var g=Graphics.FromImage(b);
                    CaptureRegion(g,x,y,width,height,true,origin:new Point(viewLeft,0),skipGrid:true);
                    return b;
                }catch{b.Dispose();throw;}
            }
            bool pinsDue=!journalOpen && !force && now>=nextPinnedProbe;
            // Request all small probes in one DXGI pass before larger crops.
            bool leftReady=Ready(new(448,160,256,44));
            var markArea=new Rectangle(40,964,16,24);
            bool markReady=Ready(markArea);
            var handArea=new Rectangle(1487,291,28,28);
            bool handReady=Ready(handArea);
            bool rightReady=!pinsDue || Ready(new(2320,192,240,16));
            if(!leftReady)return;
            using var probe=Take(448,160,256,44);
            string tab=JournalTab(probe);
            bool journal=journalOpen=tab!="",toast=false;
            if(!journal){
                if(badgeTab!=null && now-badgeSeen>350){previousQuests=null;CloseJournalBadge();}
            }else{
                badgeSeen=now;
                journalHintUntil=0;
                if(badgeTab!=tab || journalBadge?.Visible!=true)ShowJournalBadge(tab,"Reading journal…",[]);
            }
            if(journal){
                if(!Ready(new(0,0,800,1440))){nextPinnedProbe=now+650;return;}
                nextQuestProbe=now+125;
            }else{
                if(!markReady){wideFrame.Request(new(448,160,256,44),new Point(viewLeft,0));return;}
                using var mark=Take(40,964,16,24);
                toast=ToastMark(mark);
                if(toast && !Ready(new(0,912,960,88))){
                    wideFrame.Request(new(448,160,256,44),new Point(viewLeft,0));
                    return;
                }
            }
            if(!journal && !toast && handReady){
                using var knot=Take(1487,291,28,28);
                if(HandInMark(knot)){
                    if(!Ready(new(120,96,1640,380))){
                        wideFrame.Request(markArea,new Point(viewLeft,0));
                        return;
                    }
                    using var crop=Take(120,96,1640,380);
                    var id=HandInId(crop);
                    if(id!=null){
                        nextQuestProbe=now+280;
                        CommitReading(new("hand-in",[id]),false,false,false);
                        return;
                    }
                }
            }
            if(!journal && !toast){
                if(previousQuests?.Tab=="accepted")previousQuests=null;
                if(previousQuests?.Tab=="hand-in" && handReady)previousQuests=null;
                if(force || !pinsDue)return;
                if(!rightReady){wideFrame.Request(markArea,new Point(viewLeft,0));wideFrame.Request(new(448,160,256,44),new Point(viewLeft,0));return;}
                using var rule=Take(2320,192,240,16);
                if(!PinnedHeader(rule)){
                    nextPinnedProbe=now+3200;
                    questRetry=0;
                    return;
                }
                if(!Ready(new(1710,124,850,1080))){
                    // The next pass must also include both left probes.
                    wideFrame.Request(markArea,new Point(viewLeft,0));
                    wideFrame.Request(new(448,160,256,44),new Point(viewLeft,0));
                    return;
                }
                nextPinnedProbe=now+3200;
            }
            if(!toast)questRetry=0;
            var image=toast?Take(0,912,960,88):journal?Take(0,0,800,1440):Take(1710,124,850,1080);
            if(GetForegroundWindow()!=gameWindow){image.Dispose();ForgetJournal();return;}
            questBusy=true;
            _=AnalyzeJournal(image,journal,toast,questGeneration,questRoot,force);
        }catch(Exception e){nextQuestProbe=now+5000;WriteLog("Journal capture skipped "+e.GetType().Name);}
    }
    async Task AnalyzeJournal(Bitmap image,bool journal,bool toast,int epoch,string root,bool force){
        try{
            var reading=await Task.Run(async ()=>{
                using(image){
                    if(journal)return await ReadJournal(image);
                    if(toast)return await ReadQuestToast(image);
                    if(!MayHavePinned(image))return new QuestReading("",[]);
                    return new QuestReading("pinned",await ReadPinnedQuests(image,questNames.Value));
                }
            });
            if(!setup.QuestTracking || epoch!=questGeneration || root!=CharacterRoot || ending || IsDisposed || !Enabled || !automatic.Checked ||
                GetForegroundWindow()!=gameWindow)return;
            CommitReading(reading,journal,toast,force);
        }catch(Exception e){
            if(!setup.QuestTracking || epoch!=questGeneration)return;
            previousQuests=null;
            nextQuestProbe=Environment.TickCount64+5000;
            if(journal && epoch==questGeneration && !IsDisposed)
                ShowJournalBadge(badgeTab,"Scan failed · F5 retry",[]);
            questNotice="Quest sync failed. Check your journal and local files.";
            WriteLog("Journal scan skipped "+e.GetType().Name);
        }finally{questBusy=false;}
    }
    void CommitReading(QuestReading reading,bool journal,bool toast,bool force){
        if(GetForegroundWindow()!=gameWindow || questRoot!=CharacterRoot)return;
        long time=Environment.TickCount64;
        var prior=previousQuests;
        long priorTime=questSampleAt;
        previousQuests=reading;
        bool fresh=time-questSampleAt<(toast || reading.Tab=="hand-in"?1800:6000);
        questSampleAt=time;
        if(reading.Ids.Length==0){
            if(journal && badgeQuests.Count==0)ShowJournalBadge(reading.Tab,"No matches · F5 retry",[]);
            if(force)questNotice="No matching titles. Open the Journal and pause on a tab.";
            return;
        }
        var agreed=AgreedQuests(prior,reading,fresh);
        if(toast && agreed.Length==0)nextQuestProbe=time+180;
        else if(!journal && agreed.Length==0)nextPinnedProbe=time+650;
        if(agreed.Length==0){
            if(journal && badgeQuests.Count==0)ShowJournalBadge(reading.Tab,"Checking titles…",[]);
            return;
        }
        string file=Path.Combine(questRoot,"quests.json");
        var goals=ReadGoals(file);
        int changed=ApplyJournal(goals,reading with {Ids=agreed},DateTime.UtcNow);
        bool full=SameTimedList(prior,reading,fresh && time-priorTime<1800);
        if(full)changed+=RetireMissingDailies(goals,reading);
        if(changed>0){UserData.SaveJson(file,goals);questHints=null;}
        if(journal)JournalResult(goals,reading with {Ids=agreed,CompleteTimed=full});
        questNotice=$"Last scan {DateTime.Now:t}  ·  {agreed.Length} visible  ·  J to scan each tab  ·  F5 to retry";
    }
}
