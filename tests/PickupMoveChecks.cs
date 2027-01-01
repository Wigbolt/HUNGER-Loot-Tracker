// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Build Tracker.csproj with -p:Harness=RaidChecks -p:StartupObject=PickupMoveChecks.
using System;
using System.Drawing;
using System.IO;
using System.Linq;

class PickupMoveChecks {
    [STAThread] static int Main(){
        try { Loot.CheckPickupMove();return 0; }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}

partial class Loot {
    public static void CheckPickupMove(){
        Init();
        CheckBaselineBoxPickups();
        foreach(string variant in new[]{"transfer","repeat gap","re-pick","different item","focus reset","different count","expired","same bag"}){
            using var app=new Loot();
            app.showGain.Checked=false;
            var boat=TestItem("Tianlong Gravy Boat",1,1);
            var carrot=TestItem("Crisp Carrot",2,1);
            var stone=TestItem("Chipped Flint",3,1);
            var gun=TestItem("Snub",101,1);
            var box=TestItem(variant=="different item"?"Pine Oil":"Chipped Flint",100,variant=="different count"?2:1);
            var unknown=new Entry{slot=100,count=1};
            long rest=boat.item.price+carrot.item.price+gun.item.price;
            app.CheckReading("start",true,0,0,Array.Empty<Entry>());
            app.CheckReading("bag",true,0,rest+20,new[]{boat,carrot,stone,gun});
            if(variant!="re-pick")
                app.CheckReading("overlap",true,0,rest+20,new[]{boat,carrot,stone,unknown,gun});
            app.CheckReading("gap",true,0,rest,new[]{boat,carrot,gun});
            if(variant=="repeat gap")app.CheckReading("gap again",true,0,rest,new[]{boat,carrot,gun});
            if(variant=="focus reset")app.ForgetBoxMove();
            if(variant=="expired")app.pickupUntil=Environment.TickCount64-1;
            if(variant=="same bag")box.slot=3;
            app.CheckReading("destination",true,0,rest+box.item.price*box.count,new[]{boat,carrot,box,gun});
            if(variant=="different item" && app.pickupCounts["Pine Oil"].Added!=1)throw new Exception("Missing new item");
            int expected=variant is "transfer" or "repeat gap" or "different item"?1:1+box.count;
            int actual=app.pickupCounts["Chipped Flint"].Added;
            if(actual!=expected)throw new Exception($"{variant} picked {actual}, expected {expected}");
            Console.WriteLine("PASS "+variant);
        }
        CheckBoxWithdrawal();
        CheckStackDrag();
        CheckSplitStackDrag();
        CheckSplitWithdrawal();
    }

    // A single drag can show the selected part in both the bag and the lockbox.
    // Feed Live each scan so the temporary HUD and the cumulative report are both checked.
    static void CheckSplitStackDrag(){
        const string item="Heavy Ammunition";
        int unit=TestItem(item,1,1).item.price,failures=0;
        using var bag=new Bitmap(2560,1440);
        using var container=new Bitmap(2560,1440);
        using(var g=Graphics.FromImage(bag))DrawPanelAnchor(g,88,168,2);
        using(var g=Graphics.FromImage(container))DrawPanelAnchor(g,1098,674,2);
        foreach(string variant in new[]{"deposit","cancel","gap","persistent","other stack","no press"}){
            using var app=new Loot();
            app.showGain.Checked=false;
            app.CheckReading("start",true,0,0,[]);
            void Read(int first,int second,int box,int repeat=1,bool full=true){
                for(int n=0;n<repeat;n++){
                    var r=new Reading{valid=true,full=full,capacity=21,coins=[0,0,0],lockboxVisible=full,slingVisible=full};
                    void Stack(int slot,int qty){
                        if(qty==0)return;
                        var e=TestItem(item,slot,qty);
                        e.bounds=slot==100?new Rectangle(107,784,106,106):
                            new Rectangle((full?107:1116)+112*(slot-1),full?224:731,106,106);
                        r.slots.Add(e);
                    }
                    Stack(1,first);Stack(2,second);Stack(100,box);
                    app.Live(full?bag:container,new PanelResult(full,full?"Full":"Container",r,new GearScan([],0,0)));
                }
            }
            Read(10,0,0,2,false);
            Read(10,0,0,2);
            Read(7,3,0,2);
            if(app.confirmedLoot!=10*unit || app.pickupCounts[item].Added!=10)throw new Exception("Split stack baseline");
            var source=data.slots[variant=="other stack"?0:1];
            if(variant!="no press")app.BeginBoxDrag(data,source.bounds,source.item,Environment.TickCount64);
            if(variant=="gap")Read(7,0,0);
            else Read(7,3,3);
            long firstHud=app.hud.value;
            bool extra=variant is "persistent" or "other stack" or "no press";
            if(extra)Read(7,3,3,2);
            else{
                if(variant!="cancel")Read(7,0,3,2);
                Read(7,3,0,2);
                Read(10,0,0,3);
            }
            var run=new Expedition{result="Extracted",value=app.loot};
            run.finds.AddRange(app.netFinds.Values);
            var row=BuildLootList(run,item,LockboxValue(data,app.start,run),false,app.pickupCounts).Items.Single(e=>e.Name==item);
            int expected=extra?13:10;
            bool ok=firstHud==(variant is "other stack" or "no press"?13:10)*unit &&
                app.confirmedLoot==expected*unit && app.hud.value==expected*unit &&
                row.Picked==expected && row.Final==expected && row.Box==(extra?3:0) && row.Value==expected*unit;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} split {variant} HUD={firstHud}/{app.hud.value} picked={row.Picked} final={row.Final} box={row.Box}");
            if(!ok)failures++;
        }
        if(failures!=0)throw new Exception($"{failures} split stack failures");
    }

    // Accepted slot sequences from Dec 24 at 12:22:41 and 21:13:30.
    // Simulate the press on the last hovered slot. Never price from that press.
    static void CheckStackDrag(){
        int failures=0;
        foreach(string variant in new[]{"twine","sheets","persistent","no press","expired","reset","other slot","other count","changed bag"}){
            using var app=new Loot();
            app.showGain.Checked=false;
            bool twine=variant=="twine";
            string item=twine?"Impeccable Twine":"Cotton Bed Sheets";
            Entry[] bag=twine
                ? [TestItem("Pickaxe",1,1),TestItem("Crude Ammunition",2,24),TestItem(item,3,2),
                   TestItem("Old Gunpowder",4,11),TestItem("Twine Ball",5,3)]
                : [TestItem("Iron Nails",1,10),TestItem("Brass Plate",2,3),TestItem("Madder Root",3,2),
                   TestItem(item,4,2),TestItem("Cloth Armour Plate",5,1)];
            foreach(var e in bag)e.bounds=new Rectangle(107+(e.slot-1)*112,224,106,106);
            var pricker=TestItem("Pricker",1,1);
            var pocket=TestItem("Silver Pocket",9,1);
            Entry[] gear=twine?[pricker,TestItem("Cloth Armour Plate",3,1),TestItem("Stewed Apple",4,1),pocket]
                              :[pricker,TestItem("Rusty Tongs",3,1),pocket];
            app.CheckReading("start",true,0,0,[],pricker,pocket);
            void Read(params Entry[] cells){
                var next=new Reading{valid=true,full=true,capacity=5,coins=[0,0,twine?0:40],
                    lockboxVisible=true,slingVisible=true};
                next.slots.AddRange(cells);
                if(app.RetryTitleReplacement(data,next))return;
                next.equipped.AddRange(gear);
                data=next;
                app.Sections(data);
                app.origin="AUTO";
                app.Display("Full");
            }
            Read(bag);
            long original=app.loot;
            var source=variant=="other slot"?bag[0]:bag.Single(e=>e.item.name==item);
            if(variant!="no press")app.BeginBoxDrag(data,source.bounds,source.item,
                Environment.TickCount64-(variant=="expired"?2500:twine?252:502));
            if(variant=="reset")app.ForgetBoxMove();
            var box=TestItem(item,100,variant=="other count"?1:2);
            var overlap=bag.Append(box).ToArray();
            if(variant=="changed bag")overlap[0]=TestItem("Iron Nails",1,9);
            Read(overlap);
            long peak=app.loot;
            if(variant=="persistent")Read(overlap);
            if(twine)Read(bag);
            if(twine || variant=="sheets"){
                var final=bag.Where(e=>e.item.name!=item).Select((e,i)=>TestItem(e.item.name,i+1,e.count)).Append(box).ToArray();
                Read(final);
                Read(final);
            }
            var run=new Expedition{result="Extracted",value=app.loot};
            run.finds.AddRange(app.netFinds.Values);
            var row=BuildLootList(run,item,LockboxValue(data,app.start,run),false,app.pickupCounts).Items.Single(e=>e.Name==item);
            bool move=twine || variant=="sheets";
            int expected=move?2:2+box.count;
            bool ok=row.Picked==expected && row.Final==expected && row.Box==box.count &&
                (!move || (peak==original && app.loot==original));
            Console.WriteLine($"{(ok?"PASS":"FAIL")} mirror {variant} picked={row.Picked} final={row.Final} box={row.Box} loot={original}/{peak}/{app.loot}");
            if(!ok)failures++;
        }
        if(failures>0)throw new Exception("Stack drag failures "+failures);
    }

    // The box and bag can update on different scans. Exercise the reverse drag
    // through Live, including the first HUD value and the final pickup count.
    static void CheckSplitWithdrawal(){
        const string item="Heavy Ammunition";
        int unit=TestItem(item,1,1).item.price,failures=0;
        using var frame=new Bitmap(2560,1440);
        using(var g=Graphics.FromImage(frame))DrawPanelAnchor(g,88,168,2);
        foreach(string variant in new[]{"copy","cancel","gap","copy-gap","merge","persistent","drop",
                                        "no press","expired","reset","different count","changed bag"}){
            using var app=new Loot();
            app.showGain.Checked=false;
            app.CheckReading("start",true,0,0,[]);
            void Scan(int first,int second,int box,int repeat=1){
                for(int n=0;n<repeat;n++){
                    var r=new Reading{valid=true,full=true,capacity=21,coins=[0,0,0],lockboxVisible=true,slingVisible=true};
                    r.slots.Add(TestItem(item,1,first));
                    if(second>0)r.slots.Add(TestItem(item,2,second));
                    if(box>0){
                        var e=TestItem(item,100,box);
                        e.bounds=new Rectangle(107,784,106,106);
                        r.slots.Add(e);
                    }
                    app.Live(frame,new PanelResult(true,"Full",r,new GearScan([],0,0)));
                }
            }
            Scan(7,3,0,2);
            Scan(7,0,3,2);
            if(app.confirmedLoot!=10*unit || app.pickupCounts[item].Added!=10)throw new Exception("Withdrawal baseline");
            var source=data.slots.Single(e=>e.slot==100);
            if(variant!="no press")app.BeginBoxDrag(data,source.bounds,source.item,
                Environment.TickCount64-(variant=="expired"?2500:0));
            if(variant=="reset")app.ForgetBoxMove();

            int a=variant=="changed bag"?6:7,b=variant=="different count"?2:3;
            bool extra=variant is "persistent" or "no press" or "expired" or "reset" or "different count" or "changed bag";
            if(variant=="merge")Scan(10,0,3);
            else if(variant is not ("gap" or "drop"))Scan(a,b,3);
            long first=app.hud.value;
            if(variant is "gap" or "copy-gap" or "drop")Scan(7,0,0);
            long second=app.hud.value;
            if(extra)Scan(a,b,3,2);
            else if(variant=="cancel")Scan(7,0,3,2);
            else if(variant=="drop")Scan(7,0,0,2);
            else if(variant=="merge")Scan(10,0,0,2);
            else Scan(7,3,0,2);

            var run=new Expedition{result="Extracted",value=app.loot};
            run.finds.AddRange(app.netFinds.Values);
            var row=BuildLootList(run,item,LockboxValue(data,app.start,run),false,app.pickupCounts).Items.Single(e=>e.Name==item);
            int final=extra?a+b+3:variant=="drop"?7:10;
            int initial=extra && variant!="persistent"?final:10;
            bool ok=first==initial*unit && second==initial*unit && app.hud.value==final*unit &&
                app.confirmedLoot==final*unit && row.Picked==Math.Max(10,final) && row.Final==final &&
                row.Box==(extra || variant=="cancel"?3:0) && row.Value==final*unit;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} box drag {variant} HUD={first}/{second}/{app.hud.value} picked={row.Picked} final={row.Final} box={row.Box}");
            if(!ok)failures++;
        }
        if(failures!=0)throw new Exception($"{failures} split stack withdrawal failures");
    }

    // Synthetic scanner results through Live, including its HOLD and repeat frames.
    static void CheckBoxWithdrawal(){
        using var frame=new Bitmap(2560,1440);
        foreach(var (x,y) in new[]{(5,5),(17,5),(29,5),(17,17),(5,29)})
            frame.SetPixel(88+x,168+y,Color.White);
        int failures=0;
        foreach(string variant in new[]{"return","stack","no overlap","different slot","different count",
                                        "expired","focus reset","extra unknown","gear changed","hidden box",
                                        "duplicate","no prior box","count conflict","changed target","re-pick"}){
            using var app=new Loot();
            app.showGain.Checked=false;
            const string item="Chipped Flint";
            int count=variant=="stack"?2:1;
            var anchor=TestItem(variant=="duplicate"?item:"Crisp Carrot",1,1);
            var sling=TestItem("Snub",101,1);
            var box=TestItem(item,100,count);
            var unknown=new Entry{slot=2,count=variant=="count conflict"?2:-1,bounds=new Rectangle(219,224,106,106)};
            app.CheckReading("start",true,0,0,[anchor,sling]);
            void Scan(int expected,params Entry[] cells){
                for(int i=0;i<3;i++){
                    var r=new Reading{valid=true,full=true,capacity=21,coins=[0,0,0],
                        lockboxVisible=true,slingVisible=true};
                    r.slots.Add(anchor);
                    r.slots.AddRange(cells);
                    r.slots.Add(sling);
                    app.Live(frame,new PanelResult(true,"Inventory",r,new GearScan([],0,0)));
                }
                if(app.loot!=expected)throw new Exception($"{variant} expected {expected}c, got {app.loot}c");
            }
            Scan(20*count,TestItem(item,2,count));
            if(variant!="no prior box")Scan(20*count,box);
            if(variant=="changed target")Scan(20*count,new Entry{slot=3,count=-1,bounds=new Rectangle(331,224,106,106)},box);
            if(variant=="extra unknown")Scan(20*count,unknown,new Entry{slot=3,count=-1},box);
            else if(variant!="no overlap")Scan(20*count,unknown,box);
            if(variant=="hidden box")app.CheckReading("container",false,0,20*count,[anchor]);
            if(variant=="gear changed"){
                var plate=TestItem("Cloth Armour Plate",3,1);
                app.CheckReading("gear",true,0,plate.item.price,[anchor,sling],plate);
            }
            Scan(0);
            if(variant=="expired")app.pickupUntil=Environment.TickCount64-1;
            if(variant=="focus reset")app.ForgetBoxMove();
            int received=variant=="different count"?2:count;
            Scan(20*received,TestItem(item,variant=="different slot"?3:2,received));
            if(variant=="re-pick"){
                Scan(0);
                Scan(20,TestItem(item,2,1));
            }
            var run=new Expedition{id=Guid.NewGuid().ToString("N"),result="Extracted",value=app.loot};
            run.finds.AddRange(app.netFinds.Values);
            var path=Path.Combine(AppContext.BaseDirectory,variant+".png");
            app.ArchiveLoot(run,path);
            app.FlushPng();
            app.recentList=null;
            var row=app.LoadLoot(path,run).Items.Single(e=>e.Name==item);
            int expected=variant is "return" or "stack"?count:count+received;
            bool ok=row.Picked==expected && row.Final==received && row.Box==0 && row.Value==20*received;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} withdrawal {variant} picked={row.Picked} expected={expected} final={row.Final} value={row.Value}c");
            if(!ok)failures++;
        }
        if(failures!=0)throw new Exception($"{failures} withdrawal failures");
    }
}
