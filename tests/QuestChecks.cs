// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    void CheckMarkerPause(){
        _=Handle;
        ListenForWheel(true);
        if(!wheelListening)throw new Exception("Mouse wheel registration");
        ListenForWheel(false);
        if(wheelListening)throw new Exception("Mouse wheel unregistration");
        var gate=new System.Threading.Tasks.TaskCompletionSource<Shelf>().Task;
        storageWork=gate;
        workEpoch=storageEpoch;
        storageMarks=new StorageMarks();
        storageMarks.Place([new Point(150,150)],0,1);
        long now=Environment.TickCount64;
        PauseMarkers(now);
        if(storageMarks.Visible || workEpoch==storageEpoch || marksResume!=now+180)throw new Exception("Late marker");
        PauseMarkers(now+100);
        if(nextStorage!=now+280 || !MarkersPaused)throw new Exception("Repeated scroll");
        storageWork=null;
        storageMarks.Dispose();storageMarks=null;
    }
    internal static void CheckQuests(string folder){
        Init();
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,Guid.NewGuid()+".json");
        CheckQuestTrackerRead();
        var tracked=StoryGoals();
        string[] activeIds=["hat-repair","patrol-the-chokepoint","sweet-nothings"];
        const string ryeId="where-the-rye-still-grows";
        var snapshot=new QuestReading("timed-active",activeIds,true);
        ApplyJournal(tracked,new("active",[ryeId,"seeing-clearly",..activeIds]),DateTime.UtcNow);
        if(SameTimedList(snapshot with {CompleteTimed=false},snapshot,true) || SameTimedList(snapshot,snapshot,false) ||
            RetireMissingDailies(tracked,snapshot with {CompleteTimed=false})!=0 ||
            RetireMissingDailies(tracked,snapshot)!=1 || tracked.Single(g=>g.Id==ryeId).State!=QuestState.Available ||
            tracked.Count(g=>g.State==QuestState.Tracking)!=4)throw new Exception("Timed list reconciliation");
        if(ApplyJournal(tracked,new("pinned",[ryeId]),DateTime.UtcNow)!=0 ||
            ApplyJournal(tracked,new("accepted",[ryeId]),DateTime.UtcNow)!=1)
            throw new Exception("Stale pin or new acceptance");
        UserData.SaveJson(file,tracked);
        var selectedGoal=tracked.Single(g=>g.Id=="hat-repair");
        if(UntrackGoal(file,selectedGoal,DateTime.MinValue) ||
            !UntrackGoal(file,selectedGoal,File.GetLastWriteTimeUtc(file)))throw new Exception("Helper untrack");
        tracked=ReadGoals(file);
        ApplyJournal(tracked,snapshot,DateTime.UtcNow);
        if(tracked.Single(g=>g.Id=="hat-repair") is not {State:QuestState.Available,Locked:true})
            throw new Exception("Untrack was overridden");
        File.Delete(file);
        var legacy=LegacyGoals();
        legacy[0]=legacy[0] with {State=QuestState.Done};
        legacy.Add(new("Custom test",new()));
        UserData.SaveJson(file,legacy);
        var migrated=ReadGoals(file);
        if(migrated.Count!=100 || migrated.Single(q=>q.Id=="tissue-and-blood").State!=QuestState.Done ||
            migrated.Last().Id!=null)throw new Exception("Legacy quest migration");
        File.Delete(file);
        var goals=ReadGoals(file);
        QuestReading sample=null;
        int confirmed=0;
        foreach(var path in new[]{"regions","reuse","reuse","regions"}){
            if(!FreshQuestFrame(path))continue;
            var read=new QuestReading("done",[goals[0].Id]);
            confirmed+=AgreedQuests(sample,read,true).Length;
            sample=read;
        }
        if(confirmed!=1)throw new Exception("Repeated DXGI snapshot");
        var manual=goals.ToList();
        manual[0]=manual[0] with {State=QuestState.Done,Locked=true};
        var stamp=DateTime.UtcNow;
        var seen=new QuestReading("active",[manual[0].Id]);
        if(ApplyJournal(manual,seen,stamp)!=0 || AgreedQuests(null,seen,true).Length!=0 ||
            AgreedQuests(seen,seen with {Tab="done"},true).Length!=0 || AgreedQuests(seen,seen,false).Length!=0)
            throw new Exception("Manual or stale quest");
        manual[0]=manual[0] with {Locked=false};
        if(ApplyJournal(manual,seen,stamp)!=1 || ApplyJournal(manual,seen with {Tab="done"},stamp)!=1 ||
            ApplyJournal(manual,seen with {Tab="pinned"},stamp)!=0)throw new Exception("Manual resume and stale pin");
        var items=goals.SelectMany(q=>q.Items).ToArray();
        if(goals.Count!=99 || items.Select(p=>p.Key).Distinct().Count()!=88 || items.Sum(i=>i.Value)!=420)throw new Exception("Story counts");
        foreach(var i in items)if(!products.Any(p=>p.name==i.Key))throw new Exception("Missing "+i.Key);
        goals.Add(new("Test",new(){["Flour"]=3},QuestState.Tracking));
        goals[1]=goals[1] with {State=QuestState.Tracking};
        UserData.SaveJson(file,goals);
        var active=ReadGoals(file).Where(q=>q.State==QuestState.Tracking);
        var g=new Storage{Used=2,Capacity=3,Slots={{1,new("Flour",7,1)},{2,new("Flour",9,1)}},Cached={2}};
        var w=new Storage{Capacity=5};
        if(QuestNeeds(active,g,w).Single() is not {Required:13,Seen:7,Missing:6,Partial:true})throw new Exception("Cached counts");
        g.Cached.Clear();
        if(QuestNeeds(active,g,w).Single() is not {Seen:16,Missing:0,Partial:false})throw new Exception("Confirmed counts");
        using var app=new PreviewLauncher{storage=g,weaponStorage=w};
        using(var probe=new Bitmap(256,44)){
            using var gr=Graphics.FromImage(probe);
            gr.DrawLine(Pens.White,5,21,80,21);
            foreach(var (button,tab) in new[]{(566,"active"),(622,"done"),(678,"timed-active")}){
                foreach(int x in new[]{566,622,678})
                    gr.FillRectangle(x==button?Brushes.White:Brushes.Gray,x-448-16,5,32,32);
                if(JournalTab(probe)!=tab)throw new Exception("Three-button journal "+tab);
            }
        }
        using(var probe=new Bitmap(256,44)){
            using var gr=Graphics.FromImage(probe);
            foreach(var tabs in new[]{new[]{"active","done"},new[]{"active","done","timed-active","timed-done"}}){
                int first=678-56*(tabs.Length-1);
                for(int i=0;i<tabs.Length;i++){
                    gr.Clear(Color.Black);
                    gr.DrawLine(Pens.White,5,21,first-448-38,21);
                    for(int j=0;j<tabs.Length;j++)
                        gr.FillRectangle(i==j?Brushes.White:Brushes.Gray,first+j*56-448-16,5,32,32);
                    if(JournalTab(probe)!=tabs[i])throw new Exception("Journal tab "+tabs[i]);
                    gr.FillRectangle(Brushes.White,first+((i+1)%tabs.Length)*56-448-16,5,32,32);
                    if(JournalTab(probe)!="")throw new Exception("Ambiguous journal");
                }
            }
        }
        using(var probe=new Bitmap(256,44)){
            using var gr=Graphics.FromImage(probe);
            foreach(int x in new[]{510,566,622,678})
                gr.FillRectangle(x==510?Brushes.White:Brushes.Gray,x-448-16,5,32,32);
            if(JournalVisible(probe))throw new Exception("Missing journal divider");
            gr.DrawLine(Pens.White,5,21,44,21);
            if(JournalVisible(probe))throw new Exception("No gap before journal buttons");
            gr.FillRectangle(Brushes.Black,25,0,20,44);
            gr.FillRectangle(Brushes.Black,214,5,32,32);
            if(JournalVisible(probe))throw new Exception("Incomplete four-tab journal");
        }
        var completed=StoryGoals();
        var lastTab=new QuestReading("timed-done",[ryeId,"seeing-clearly"],true);
        if(ApplyJournal(completed,lastTab,DateTime.UtcNow)!=1 ||
            completed.Single(g=>g.Id==ryeId).State!=QuestState.Done ||
            completed.Single(g=>g.Id=="seeing-clearly").State!=QuestState.Available ||
            RetireMissingDailies(completed,lastTab)!=0)throw new Exception("Completed daily isolation");
        var daily=StoryGoals();
        var timed=new QuestReading("timed-active",["gardons-fort","the-right-kind-of-smoke","signs-of-life"]);
        if(ApplyJournal(daily,timed,stamp)!=3 || ConfirmedTitles(daily,timed).Length!=3 ||
            ApplyJournal(daily,timed with {Tab="done"},stamp)!=3 || ConfirmedTitles(daily,timed).Length!=0 ||
            ApplyJournal(daily,timed,stamp)!=3)throw new Exception("Daily repeat");
        using(var badge=new Bitmap(444,210)){
            using var canvas=Graphics.FromImage(badge);
            DrawJournalBadge(canvas,new(0,0,444,210),"Timed quests tracked  3",ConfirmedTitles(daily,timed));
            badge.Save(Path.Combine(folder,"Journal.png"));
        }
        app.CheckMarkerPause();
        var prefs=setup;
        try{
            setup=prefs.Copy();
            setup.QuestIcons=false;
            setup.QuestTracking=true;
            app.journalOpen=true;
            int epoch=app.questGeneration;
            app.ApplyQuestPreferences();
            if(app.QuestMarkersActive || !app.journalOpen || epoch!=app.questGeneration)
                throw new Exception("Icons must not interrupt journal tracking");
            setup.QuestTracking=false;
            setup.QuestIcons=true;
            app.questRetry=long.MaxValue;
            app.ApplyQuestPreferences();
            app.ProbeJournal();
            if(app.QuestContext || app.QuestMarkersActive || app.journalOpen || epoch==app.questGeneration ||
                app.questRetry!=0 || app.questAttempted || app.questKeys?.Enabled==true)
                throw new Exception("Disabled quests left a scan or shortcut active");
        }finally{setup=prefs;}
        using var form=app.QuestWindow(goals,file);
        form.Show();
        var body=(TableLayoutPanel)form.Controls[0];
        var list=(ListBox)body.GetControlFromPosition(0,1);
        var buttons=(TableLayoutPanel)body.GetControlFromPosition(0,2);
        ((Button)buttons.GetControlFromPosition(1,0)).PerformClick();
        if(ReadGoals(file)[1].State!=QuestState.Done || list.SelectedIndex!=1)throw new Exception("Completion");
        ((CheckBox)body.GetControlFromPosition(1,0)).Checked=true;
        if(((ListView)body.GetControlFromPosition(1,1)).Items[0].SubItems[1].Text!="3")throw new Exception("Combined list");
        ((CheckBox)body.GetControlFromPosition(1,0)).Checked=false;
        list.SelectedIndex=goals.FindIndex(q=>q.Id=="tissue-and-blood");
        foreach(int width in new[]{660,900}){
            form.Width=width;
            Application.DoEvents();
            using var image=new Bitmap(form.Width,form.Height);
            form.DrawToBitmap(image,form.Bounds with {X=0,Y=0});
            image.Save(Path.Combine(folder,"Quests-"+width+".png"));
        }
        {
            ((CheckBox)body.GetControlFromPosition(1,0)).Checked=false;
            var create=(TableLayoutPanel)body.GetControlFromPosition(0,3);
            create.GetControlFromPosition(0,0).Text="Custom";
            ((Button)create.GetControlFromPosition(1,0)).PerformClick();
            var edit=(TableLayoutPanel)body.GetControlFromPosition(1,2);
            edit.GetControlFromPosition(0,0).Text=QuestItem("Saltpetre");
            ((NumericUpDown)edit.GetControlFromPosition(1,0)).Value=6;
            ((Button)edit.GetControlFromPosition(2,0)).PerformClick();
            if(ReadGoals(file).Last() is not {Name:"Custom",State:QuestState.Tracking} custom ||
                custom.Items["Saltpetre"]!=6)throw new Exception("Custom goal");
        }
        File.Delete(file);
        Console.WriteLine("Quest checks OK");
    }
}
