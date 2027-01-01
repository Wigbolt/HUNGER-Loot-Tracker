// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot
{
    // Synthetic capacity badges exercise the same pixel reader as container scans.
    static Entry StressBadge(Bitmap frame,int slot,int size)
    {
        var e=TestItem("Grubber's Purse",slot,1);
        e.bounds=GearBounds(false,slot);
        int x=e.bounds.X+74,y=e.bounds.Y+77;
        using(var g=Graphics.FromImage(frame)) g.FillRectangle(Brushes.Black,x,y,26,23);
        if(size>=10) foreach(var p in glyphs[1]) frame.SetPixel(x+4+p.X,y+4+p.Y,Color.White);
        if(size!=0) foreach(var p in glyphs[size%10])
            frame.SetPixel(x+12+p.X,y+4+p.Y,Color.White);
        return e;
    }

    static int CheckBagStress()
    {
        int cases=0;
        var sizes=new[]{2,3,5,6,7,8,9,10,11,12,13,15};
        using(var app=new Loot())
        using(var frame=new Bitmap(2560,1440)) {
            foreach(int slot in new[]{6,7})
            foreach(int extra in sizes)
            foreach(int other in new[]{0,2,3,5,6,7,8,9}) {
                var before=new Reading { valid=true,capacity=5+other,full=true };
                var after=new Reading { valid=true,capacity=5+other+extra,coins=new[]{0,0,0} };
                if(other!=0) {
                    var existing=StressBadge(frame,13-slot,other);
                    before.equipped.Add(existing);
                    after.equipped.Add(existing);
                }
                after.equipped.Add(StressBadge(frame,slot,extra));
                string label="bag slot="+slot+" extra="+extra+" other="+other;
                string proof=BagExpansion(before,after,frame);
                if(proof==null) throw new Exception(label+" missing expansion proof");
                foreach(int interruption in new[]{-2,-1,1,2,3,4,5,6}) {
                    app.acceptedCapacity=before.capacity;
                    app.pendingCapacity="";
                    if(app.Accept(after,proof)) throw new Exception(label+" premature approval");
                    var bad=new Reading { valid=true,capacity=after.capacity,coins=new[]{0,0,0} };
                    bad.equipped.AddRange(after.equipped);
                    if(interruption<=2) bad.capacity+=interruption;
                    else if(interruption==3) bad.unreadGear=1<<slot;
                    else if(interruption==4) bad.coins[2]=-1;
                    else if(interruption==5) bad.equipped.RemoveAt(bad.equipped.Count-1);
                    else StressBadge(frame,slot,0);
                    string rejected=BagExpansion(before,bad,frame);
                    if(rejected!=null || app.Accept(bad,rejected)!=(bad.capacity==before.capacity) || app.acceptedCapacity!=before.capacity)
                        throw new Exception(label+" accepted interruption="+interruption);
                    if(interruption==6) StressBadge(frame,slot,extra);
                    if(app.Accept(after,proof) || !app.Accept(after,proof) || app.acceptedCapacity!=after.capacity)
                        throw new Exception(label+" recovery after interruption="+interruption);
                    cases++;
                }
            }

            var empty=new Entry[0];
            app.CheckReading("empty",true,0,0,empty);
            foreach(int slot in new[]{6,7})
            foreach(int coins in new[]{0,1,99,100,9999,10000})
            foreach(bool backpack in new[]{false,true})
            foreach(bool hidden in new[]{false,true}) {
                string label="slot="+slot+" coins="+coins+" backpack="+backpack+" hidden="+hidden;
                var bag=TestItem("Grubber's Purse",slot,1);
                var boxed=new[]{TestItem(bag.item.name,100,1)};
                var carried=new[]{TestItem(bag.item.name,1,1)};
                long total=coins+bag.item.price;
                app.CheckReading(label+" pickup",false,coins,total,empty,bag);
                if(backpack) app.CheckReading(label+" carry",true,coins,total,carried);
                app.CheckReading(label+" store",true,coins,total,boxed);
                app.CheckReading(label+" cached",false,coins,total,empty);
                app.CheckReading(label+" re-equip",!hidden,coins,total,empty,bag);
                app.CheckReading(label+" confirm",true,coins,total,empty,bag);
                app.CheckReading(label+" drop",true,coins,coins,empty);
                cases++;
            }
        }
        return cases;
    }
}
