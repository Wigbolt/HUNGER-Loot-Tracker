// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    JournalBadge journalBadge;
    string badgeTab;
    readonly List<string> badgeQuests=new();
    long badgeSeen;
    bool journalShortcut;
    void CloseJournalBadge(){
        journalHintUntil=0;
        journalBadge?.Hide();
        badgeTab=null;
        badgeQuests.Clear();
    }
    void ShowJournalBadge(string tab,string status,string[] names){
        if(!journalOpen || !QuestTrackingActive || GetForegroundWindow()!=gameWindow)return;
        if(tab!=badgeTab)badgeQuests.Clear();
        badgeTab=tab;
        journalBadge??=new();
        journalBadge.Place(viewLeft,scale,status,names);
    }
    static string[] ConfirmedTitles(List<QuestGoal> goals,QuestReading reading){
        var state=reading.Done?QuestState.Done:QuestState.Tracking;
        return reading.Ids.Where(id=>goals.Any(g=>g.Id==id && g.State==state))
            .Select(id=>QuestTitle(questIds.Value[id])).ToArray();
    }
    void JournalResult(List<QuestGoal> goals,QuestReading reading){
        // Keep confirmed entries for this tab visit through cursor occlusion.
        // Never feed this display history back into detection or persistence.
        if(badgeTab!=reading.Tab || reading.CompleteTimed)badgeQuests.Clear();
        foreach(var id in reading.Ids)if(!badgeQuests.Contains(id))badgeQuests.Add(id);
        var names=ConfirmedTitles(goals,reading with {Ids=badgeQuests.ToArray()});
        var label=reading.Done?"Completed":
            reading.Tab=="timed-active"?"Timed quests tracked":"Tracking";
        ShowJournalBadge(reading.Tab,label+"  "+names.Length,names);
    }
    sealed class JournalBadge:Glass {
        string heading;
        string[] titles=[];
        public void Place(int origin,float zoom,string status,string[] names){
            int P(int n)=>(int)Math.Round(n*zoom);
            int h=126+Math.Min(4,names.Length)*28;
            var bounds=new Rectangle(origin+P(2010),P(1316-h),P(444),P(h));
            if(Visible && Bounds==bounds && heading==status && titles.SequenceEqual(names))return;
            heading=status;titles=names;
            PresentTraderLayer(this,bounds);
        }
        protected override void OnPaint(PaintEventArgs e)=>DrawJournalBadge(e.Graphics,ClientRectangle,heading,titles);
    }
    static void DrawJournalBadge(Graphics g,Rectangle bounds,string heading,string[] names){
        int P(int n)=>(int)Math.Round(n*bounds.Width/444d);
        using var bg=new SolidBrush(Color.FromArgb(25,23,20));
        using var gold=new SolidBrush(AtlasGold);
        g.FillRectangle(bg,bounds);
        g.FillRectangle(gold,0,0,P(4),bounds.Height);
        DashText(g,"HUNGER Buddy",new(P(16),0,P(146),P(46)),P(17),AtlasGold,true);
        DashText(g,heading,new(P(164),0,P(264),P(46)),P(17),AtlasPaper,true,false,true);
        for(int i=0;i<Math.Min(4,names.Length);i++){
            string label=i==3 && names.Length>4?$"+ {names.Length-3} more":names[i];
            bool daily=questDefinitions.Value.Any(q=>q.Kind=="daily" && QuestTitle(q)==label);
            if(i<3 || names.Length<=4)PaintMark(g,new(P(16),P(43+28*i),P(16),P(20)),true,daily);
            DashText(g,label,new(P(42),P(40+28*i),P(388),P(28)),P(17),AtlasPaper);
        }
        int y=46+Math.Min(4,names.Length)*28;
        using var rule=new Pen(Color.FromArgb(86,72,48));
        g.DrawLine(rule,P(16),P(y),P(426),P(y));
        void Row(string en,int top,Color color)=>DashText(g,en,
            new(P(16),P(y+top),P(424),P(24)),P(15),color);
        Row("Scroll each tab slowly. Pause on the hourglass.",3,AtlasPaper);
        Row("Gold = active     Blue = possible     F5 = rescan",26,AtlasSoft);
        Row("F4   Open quest guide and maps",49,AtlasGold);
    }
}
