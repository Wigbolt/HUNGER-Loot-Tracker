// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static void BoxMoveChecks(){Init();CheckBoxMove();}

    // Synthetic accepted readings. No player screenshots, paths or account data.
    static void CheckBoxMove(){
        using var app=new Loot();
        app.showGain.Checked=false;
        app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
        var other=new Product{name="Other loot",price=10643,max=1};
        var stack=new Product{name="Stack",price=141,max=10};
        var sling=new Product{name="Sling item",price=296,max=1};
        var recipe=products.Single(p=>p.name=="Metallurgist Recipe - Longsword");
        Entry Slot(int slot,Product item,bool named=false)=>new(){
            slot=slot,count=1,item=named?item:null,sharedIcon=sharedArt[item],
            bounds=new Rectangle(slot==100?107:667,slot==100?896:224,106,106)};
        void Read(params Entry[] entries){
            var old=data;
            data=new Reading{valid=true,full=true,capacity=21,lockboxVisible=true,slingVisible=true,coins=new[]{0,0,70}};
            data.slots.Add(new Entry{slot=1,count=1,item=other});
            data.slots.Add(new Entry{slot=entries.Any(e=>e.slot==6)?7:6,count=4,item=stack});
            data.slots.Add(new Entry{slot=101,count=1,item=sling});
            data.slots.AddRange(entries);
            app.ResolveSlotNames(old,data,null,null);
            app.Sections(data);
            app.origin="AUTO";
            app.Display("Test");
        }
        // A plausible but unrelated sprite must not replace the only known
        // title on the first frame. A persistent change is a real replacement.
        Reading Frame(params Entry[] slots){
            var r=new Reading{valid=true,full=true,capacity=21,lockboxVisible=true,slingVisible=true};
            r.slots.AddRange(slots);
            return r;
        }
        foreach(var named in new[]{recipe,products.Single(p=>p.name=="Grotesquerie - Cherub"),
                                   products.Single(p=>p.name=="Noble - Halberd")}){
            foreach(int position in new[]{6,100}){
                var old=Frame(Slot(position,named,true));
                var wrong=Frame(new Entry{slot=position,item=other,count=1});
                if(!app.RetryTitleReplacement(old,wrong) || app.RetryTitleReplacement(old,wrong))
                    throw new Exception("Replacement must defer exactly once");
                if(app.RetryTitleReplacement(old,Frame()) ||
                   app.RetryTitleReplacement(old,Frame(Slot(position,named,true))) ||
                   app.RetryTitleReplacement(old,Frame(Slot(position,recipe,true))))
                    throw new Exception("Unexpected retry for drop or real verified title");
                if(!app.RetryTitleReplacement(old,wrong) ||
                    app.RetryTitleReplacement(old,Frame(Slot(position,named,true))))
                    throw new Exception("Returning identity was delayed");
            }
        }
        var known=Frame(Slot(6,recipe,true));
        var obscured=Frame(new Entry{slot=6,item=other,count=1});
        var slingGhost=Frame(Slot(6,recipe,true),new Entry{slot=101,item=other,count=1});
        var emptyIcon=Frame(Slot(6,recipe,true),new Entry{slot=100,count=1});
        var matching=Frame(Slot(6,recipe,true),Slot(100,recipe));
        app.ForgetBoxMove();
        if(app.RetryTitleReplacement(known,slingGhost) || !app.RetryTitleReplacement(known,obscured))
            throw new Exception("Conflict requires a previous titled slot");
        long deadline=app.replacementUntil;
        if(!app.RetryTitleReplacement(known,slingGhost) || !app.RetryTitleReplacement(known,emptyIcon) ||
            app.replacementUntil!=deadline || app.RetryTitleReplacement(known,matching))
            throw new Exception("Drag must defer only unproven extra storage icons");
        app.replacementUntil=Environment.TickCount64-1;
        if(app.RetryTitleReplacement(known,slingGhost))throw new Exception("Expired drag delayed a real addition");
        app.ForgetBoxMove();
        var original=Frame(Slot(6,recipe,true),new Entry{slot=7,item=other,count=1});
        var swapped=Frame(new Entry{slot=6,item=other,count=1},Slot(7,recipe,true));
        if(app.RetryTitleReplacement(original,swapped))throw new Exception("Two-slot swap delayed");
        Console.WriteLine("PASS bounded identity retry, persistent replacement, removal, recovery and swap");
        Read(Slot(6,recipe,true));
        if(app.loot!=16823)throw new Exception("Invalid fixture");
        // Accepted frames were 1381, 249 and 250 ms apart during a drag.
        System.Threading.Thread.Sleep(1381);
        Read(Slot(6,recipe),Slot(100,recipe));
        if(app.loot!=16823 || data.slots.Last().item!=null)throw new Exception("Overlap double counted");
        System.Threading.Thread.Sleep(249);
        Read();
        if(app.loot!=11573)throw new Exception("Empty reading created phantom loot");
        System.Threading.Thread.Sleep(250);
        Read(Slot(100,recipe));
        if(app.loot!=16823 || app.missing!=0 || data.provisional || data.slots.Last().item!=recipe)
            throw new Exception($"Lost named transfer after overlap and gap: {app.loot}c");
        var run=new Expedition{result="Died",value=app.loot,pouch=ReportCalculations.Gain(app.cash,app.initialCash)};
        run.finds.AddRange(app.netFinds.Values);
        var kept=ProtectedValue(data,app.start,run);
        if(run.finds.Sum(f=>f.value)!=16753 || run.pouch!=70 || kept!=5250 || run.value-kept!=11573)
            throw new Exception("Incorrect death split");
        Console.WriteLine("PASS 16753 items + 70 coins = 16823, protected 5250, outside 11573");
        void Unknown(){
            if(data.slots.Last().item!=null || app.missing==0 || ProtectedValue(data,app.start,run)!=null)
                throw new Exception("Priced an unproven move");
        }
        var missive=products.Single(p=>p.name=="Grotesquerie - Cherub");
        foreach(var item in new[]{recipe,missive,products.Single(p=>p.name=="Noble - Halberd")}){
            Read();
            Read(Slot(6,item,true));
            Read(Slot(6,item),Slot(100,item));
            Read();
            Read(Slot(100,item));
            Read(Slot(100,item));
            if(data.slots.Last().item!=item || app.loot!=11573+item.price || app.missing!=0)
                throw new Exception("Missing deposit "+item.name);
            Read(Slot(3,item),Slot(100,item));
            if(app.loot!=11573+item.price)throw new Exception("Reverse overlap");
            Read();
            Read(Slot(3,item));
            if(data.slots.Last().item!=item || app.loot!=11573+item.price ||
               ProtectedValue(data,app.start,run)!=0)throw new Exception("Missing withdrawal");
            Read(Slot(100,item));
            if(data.slots.Last().item!=item)throw new Exception("Direct transfer");
        }
        Read();
        Read(Slot(6,recipe,true));
        Read();
        Read(Slot(100,recipe)); // Drop, no overlap before a later appearance.
        Unknown();
        Read(Slot(6,recipe,true),Slot(8,recipe,true));
        Read(Slot(100,recipe));
        Unknown();
        Read(Slot(6,recipe,true));
        Read(Slot(100,missive));
        Unknown();
        Read(Slot(6,recipe,true));
        Read(new Entry{slot=100,count=1});
        Unknown();
        Read(Slot(6,recipe,true));
        Read(Slot(6,recipe),Slot(100,recipe));
        System.Threading.Thread.Sleep(1300);
        Read();
        Read(Slot(100,recipe));
        Unknown();
        Read(Slot(6,recipe,true));
        Read(Slot(6,recipe),Slot(100,recipe));
        Read();
        app.reported=true;
        app.ResetRun();
        app.CheckReading("next",true,0,0,Array.Empty<Entry>());
        Read(Slot(100,recipe));
        Unknown();
        Console.WriteLine("PASS recipe, Missive, schematic, reverse, drop, duplicates, unknown, expiry and reset");
    }
}
