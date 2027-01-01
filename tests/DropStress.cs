// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Linq;
using System.Collections.Generic;

partial class Loot
{
    // Model a three-slot bag independently of the tracker's cached and provisional slots.
    static int CheckDropStress()
    {
        int cases=0;
        string[] names={"Delicate Chain","Polished Handle","Bronze Key"};
        int[] values={120,167,460};
        foreach(bool occupied in new[]{false,true})
        using(var app=new Loot()) {
            var baseline=occupied?new[]{TestItem("Ebony",100,1)}:new Entry[0];
            app.CheckReading("drop baseline",true,0,0,baseline);
            foreach(bool full in new[]{false,true})
            foreach(bool direct in new[]{false,true})
            for(int first=0;first<3;first++)
            for(int step=1;step<=2;step++)
            for(int drop=0;drop<3;drop++)
            for(int count=1;count<=2;count++)
            for(int misses=0;misses<=6;misses++) {
                if(app.unreadableFrames!=0) throw new Exception("Stale icon retry after drop "+cases);
                int id=++cases;
                string tag="drop #"+id+" occupied="+occupied+" full="+full+" direct="+direct+
                    " first="+first+" step="+step+" slot="+(drop+1)+" count="+count+" misses="+misses;
                var bag=new List<Entry>();
                int total=0;
                for(int i=0;i<3;i++) {
                    int item=(first+i*step)%3;
                    int quantity=names[item]=="Bronze Key"?count:1;
                    bag.Add(TestItem(names[item],i+1,quantity));
                    total+=values[item]*quantity;
                }
                var visible=full?baseline:new Entry[0];
                app.CheckReading(tag+" reset",true,0,0,baseline);
                app.CheckReading(tag+" loot",full,0,total,bag.Concat(visible).ToArray());
                for(int m=0;m<misses;m++) {
                    var flicker=new Reading { valid=true, full=full, capacity=21, coins=new int[3] };
                    flicker.slots.AddRange(bag);
                    flicker.slots.AddRange(visible);
                    flicker.slots[drop]=new Entry { slot=drop+1, count=m%2==0?1:-1 };
                    if(!app.RetryBagIcon(data,flicker)) throw new Exception(tag+" lost icon at "+m);
                }
                var removed=bag[drop];
                int loss=values[(first+drop*step)%3]*removed.count;
                int held=!full && !occupied && removed.count==1?loss:0;
                bag.RemoveAt(drop);
                for(int i=drop;i<bag.Count;i++) bag[i]=TestItem(bag[i].item.name,i+1,bag[i].count);
                if(!direct) app.CheckReading(tag+" compact",full,0,total-loss+held,bag.Concat(visible).ToArray());
                bag.Add(TestItem("Grubber's Purse",3,1));
                int final=total-loss+938;
                var next=new Reading { valid=true,full=full,capacity=21,coins=new int[3] };
                next.slots.AddRange(bag);
                next.slots.AddRange(visible);
                if(app.RetryBagIcon(data,next)) throw new Exception(tag+" real change held");
                for(int n=0;n<2;n++) {
                    app.CheckReading(tag+" replacement "+n,full,0,final+held,bag.Concat(visible).ToArray());
                    if(data.provisional!=(held>0)) throw new Exception(tag+" provisional mismatch");
                }
                app.CheckReading(tag+" tab",true,0,final,bag.Concat(baseline).ToArray());
            }
        }
        return cases;
    }
}
