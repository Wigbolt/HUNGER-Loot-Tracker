// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Drawing;
partial class Loot {
    public static void CheckHandIn(string dir){
        Init();
        int hits=0,streak=0;bool agreed=false;
        const string rye="where-the-rye-still-grows";
        foreach(var path in Directory.GetFiles(dir,"*.png").OrderBy(p=>p)){
            using var b=new Bitmap(path);
            int frame=int.Parse(Path.GetFileNameWithoutExtension(path));
            string id=HandInId(b);
            if(id==null){streak=0;continue;}
            if(id!=rye || frame<17 || frame>28)throw new Exception("Unexpected hand-in "+path);
            if(++streak>=2)agreed=true;
            hits++;
            using(var g=Graphics.FromImage(b))g.FillRectangle(Brushes.Black,1381,244,106,106);
            if(HandInId(b)!=null)throw new Exception("Unverified hand-in");
        }
        Console.WriteLine($"Hand-in frames {hits}");
        if(!agreed)throw new Exception("No consistent reward match");
        var reading=new QuestReading("hand-in",[rye]);
        var goals=StoryGoals().Where(g=>g.Id==rye).ToList();
        if(ApplyJournal(goals,reading,DateTime.UtcNow)!=0)throw new Exception("Not tracked");
        goals[0]=goals[0] with {State=QuestState.Tracking,Locked=true};
        if(ApplyJournal(goals,reading,DateTime.UtcNow)!=0)throw new Exception("Locked");
        goals[0]=goals[0] with {Locked=false};
        if(ApplyJournal(goals,reading,DateTime.UtcNow)!=1 || goals[0].State!=QuestState.Done)
            throw new Exception("Hand-in not applied");
    }
}
