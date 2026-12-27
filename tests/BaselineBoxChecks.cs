// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

partial class Loot {
    static void CheckBaselineBoxPickups(){
        const string name="Sharp Screws";
        foreach(string variant in new[]{"transfer","repeat gap","drop and loot","wrong amount","expired","move smaller"}){
            using var app=new Loot();
            app.showGain.Checked=false;
            var ten=TestItem(name,1,10);
            var five=TestItem(name,2,5);
            long unit=ten.item.price;
            bool small=variant=="move smaller";
            int moved=small?5:10, left=15-moved;
            app.CheckReading("brought in",true,0,0,[ten]);
            app.CheckReading("picked five",true,0,5*unit,[ten,five]);
            if(variant!="drop and loot")
                app.CheckReading("unknown box",true,0,5*unit,[ten,five,new Entry{slot=100,count=1}]);
            var rest=TestItem(name,1,left);
            app.CheckReading("gap",true,0,0,[rest]);
            if(variant=="repeat gap")app.CheckReading("second gap",true,0,0,[rest]);
            if(variant=="expired")app.pickupUntil=Environment.TickCount64-1;
            if(variant=="wrong amount")moved++;
            int final=left+moved-10;
            var target=TestItem(name,variant=="drop and loot"?2:100,moved);
            app.CheckReading("destination",true,0,final*unit,[rest,target]);
            int expected=variant is "expired" or "wrong amount" or "drop and loot"?5+final:5;
            var tally=app.pickupCounts[name];
            if(tally.Added!=expected || tally.Previous!=final)
                throw new Exception($"{variant} picked {tally.Added}/{expected}, net {tally.Previous}/{final}");
            Console.WriteLine($"PASS {variant} picked={tally.Added}, net={final}");
        }
    }
}
