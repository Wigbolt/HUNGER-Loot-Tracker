// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    internal static void CheckQuestToast(string[] frames){
        const string id="where-the-rye-still-grows";
        const string title="Daily Quest: Where The Rye Still Grows";
        if(AcceptedTitle("ADDED TO JOURNAL",title)!=id ||
            AcceptedTitle("QUEST COMPLETED",title)!=null ||
            AcceptedTitle("ADDED TO JOURNAL",title+" Again")!=null ||
            AcceptedTitle("ADDED TO JOURNAL","Daily Quest: Making Dough")!=null)
            throw new Exception("Quest toast heading or exact title");
        var reading=new QuestReading("accepted",[id]);
        if(AgreedQuests(null,reading,true).Length!=0 || AgreedQuests(reading,reading,false).Length!=0 ||
            AgreedQuests(reading,reading with {Ids=["clean-water"]},true).Length!=0 ||
            AgreedQuests(reading,reading,true).Single()!=id)throw new Exception("Quest toast agreement");
        var now=DateTime.UtcNow;
        var goals=StoryGoals().Where(g=>g.Id==id).ToList();
        goals[0]=goals[0] with {Locked=true,State=QuestState.Done,Observed=now};
        if(ApplyJournal(goals,reading,now)!=0)throw new Exception("Locked quest toast");
        goals[0]=goals[0] with {Locked=false};
        if(ApplyJournal(goals,reading,now)!=1 || goals[0].State!=QuestState.Tracking ||
            ApplyJournal(goals,reading,now)!=0)throw new Exception("Repeated daily acceptance");
        // Optional 1440p crops (0,912,960,88) from the English daily quest recording.
        foreach(var path in frames){
            using var crop=new Bitmap(path);
            using var mark=crop.Clone(new Rectangle(40,52,16,24),crop.PixelFormat);
            if(!ToastMark(mark) || ReadQuestToast(crop).GetAwaiter().GetResult().Ids.Single()!=id)
                throw new Exception("Missed quest toast "+path);
            using(var g=Graphics.FromImage(crop))g.FillRectangle(Brushes.Black,0,0,320,42);
            if(ReadQuestToast(crop).GetAwaiter().GetResult().Ids.Length!=0)throw new Exception("Missing cue");
        }
        Console.WriteLine("PASS quest acceptance, locks and agreement, "+frames.Length+" recorded frames");
    }
}
