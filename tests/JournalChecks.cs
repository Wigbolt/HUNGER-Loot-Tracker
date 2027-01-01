// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    public static void CheckJournal(string folder){
        const string prefix="journal_1_";
        var goals=StoryGoals();
        QuestReading prior=null;
        int timedComplete=0,fullCount=0;
        bool replay=Path.GetFileName(folder)=="replay";
        foreach(var f in Directory.GetFiles(folder,prefix+"*.jpg").OrderBy(s=>double.Parse(Path.GetFileNameWithoutExtension(s)[prefix.Length..],System.Globalization.CultureInfo.InvariantCulture))){
            using var frame=new Bitmap(f);
            using var panel=frame.Clone(new Rectangle(0,0,800,1440),frame.PixelFormat);
            using var strip=panel.Clone(new Rectangle(448,160,256,44),panel.PixelFormat);
            if(JournalVisible(strip)!=JournalVisible(panel))throw new Exception("Journal probe mismatch");
            var result=ReadJournal(panel).GetAwaiter().GetResult();
            Console.WriteLine($"{Path.GetFileName(f)} {result.Tab} {result.Ids.Length} {string.Join(",",result.Ids)}");
            if(result.Tab=="timed-active" && result.Ids.Length==3)timedComplete++;
            if(SameTimedList(prior,result,true))fullCount++;
            var verified=AgreedQuests(prior,result,true);
            ApplyJournal(goals,result with {Ids=verified},DateTime.UtcNow);
            prior=result;
        }
        foreach(var g in goals.Where(g=>g.State!=QuestState.Available))Console.WriteLine($"{g.State} {g.Id}");
        if(Path.GetFileName(folder)=="timed-journal"){
            Console.WriteLine("Repeated complete lists "+fullCount);
            if(fullCount<2)throw new Exception("No full timed lists");
            var expected=new[]{"gardons-fort","the-right-kind-of-smoke","signs-of-life"};
            if(timedComplete<30 || !goals.Where(g=>g.State==QuestState.Tracking).Select(g=>g.Id).ToHashSet().SetEquals(expected) ||
                goals.Any(g=>g.State==QuestState.Done) || prior?.Tab!="timed-active")
                throw new Exception("Daily tab misread");
            Console.WriteLine("PASS 3 timed active, none done");
            return;
        }
        if(Path.GetFileName(folder)=="four-tabs"){
            if(prior?.Tab!="active" || !goals.Where(g=>g.State==QuestState.Tracking).Select(g=>g.Id)
                .ToHashSet().SetEquals(new[]{"seeing-clearly","an-unusual-necklace","eat-the-messenger"}) ||
                goals.Any(g=>g.State==QuestState.Done))throw new Exception("Four-tab active journal");
            Console.WriteLine("PASS 3 active on four-tab page");
            return;
        }
        if(replay){
            string active="seeing-clearly an-unusual-necklace eat-the-messenger";
            string done="a-warm-welcome making-dough the-gavroche-family last-embers mapping-the-front bare-necessities "+
                "ink-in-the-ashes pushing-back-the-shadows down-from-mount-sinai crossing-the-threshold remains-of-the-day "+
                "along-the-watchtowers bearing-arms call-to-the-fallen still-alive gardons-gambit a-friend-in-need a-gift-for-the-giver "+
                "childs-play returning-home sleeping-eye-mill a-sombre-revelation the-black-swordsman the-last-prisoner "+
                "sweet-lubrication a-long-boy a-walk-in-the-woods a-touch-of-bribery";
            void Verify(QuestState state,string expected){
                var actual=goals.Where(q=>q.State==state).Select(q=>q.Id).ToHashSet();
                if(!actual.SetEquals(expected.Split(' ')))throw new Exception("Unexpected journal state "+state+" "+string.Join(",",actual));
            }
            Verify(QuestState.Tracking,active);
            Verify(QuestState.Done,done);
            Console.WriteLine("PASS 3 active, 28 completed, 68 unknown");
            return;
        }
        foreach(var name in new[]{"en_68_77","en_68_79","en_24_6"}){
            using var frame=new Bitmap(Path.Combine(folder,name+".jpg"));
            using var right=frame.Clone(new Rectangle(1710,124,850,1080),frame.PixelFormat);
            var ids=ReadPinnedQuests(right,questNames.Value).GetAwaiter().GetResult();
            using var header=right.Clone(new Rectangle(610,68,240,16),right.PixelFormat);
            if((name.StartsWith("en_68") && ids.Length!=5) || (name is "en_24_6" && ids.Length!=0))
                throw new Exception("Bad pinned count "+name);
            if(ids.Length>0 && !PinnedHeader(header))throw new Exception("Pinned probe mismatch "+name);
            Console.WriteLine($"{name} {ids.Length} {string.Join(",",ids)}");
        }
    }
}
