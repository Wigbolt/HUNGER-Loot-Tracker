// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Build Tracker.csproj with -p:Harness=RaidChecks -p:StartupObject=PickupMoveChecks.
using System;

class PickupMoveChecks {
    [STAThread] static int Main(){
        try { Loot.CheckPickupMove();return 0; }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}

partial class Loot {
    public static void CheckPickupMove(){
        Init();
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
    }
}
