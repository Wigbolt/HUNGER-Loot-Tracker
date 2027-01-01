// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;

partial class Loot
{
    static int CheckCoinStress()
    {
        int cases=0;
        var epoch=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
        int[] units={1,100,10000};
        // Sweep every supported pickup amount. A missed frame breaks confirmation,
        // while a brief gap in an already confirmed notification must not re-credit it.
        foreach(int unit in units)
        for(int count=1;count<=99;count++)
        foreach(int interval in new[]{100,430,700})
        foreach(int credit in new[]{-1,0,1}) {
            int amount=unit*count;
            string id="coin amount="+amount+" interval="+interval+" credit="+credit;
            var preview=new PickupPreview();
            var t=epoch;
            preview.Observe(amount,t);
            preview.Observe(0,t=t.AddMilliseconds(interval));
            preview.Observe(amount,t=t.AddMilliseconds(interval));
            if(preview.Pending!=0) throw new Exception(id+" unconfirmed");
            preview.Observe(amount,t=t.AddMilliseconds(interval));
            preview.Observe(0,t=t.AddMilliseconds(interval));
            for(int i=0;i<4;i++) preview.Observe(amount,t=t.AddMilliseconds(interval));
            if(preview.Pending!=amount) throw new Exception(id+" repeated toast");
            preview.Pouch(credit*amount,t=t.AddMilliseconds(interval));
            if(preview.Pending!=0) throw new Exception(id+" stale preview");
            int next=unit==1?100:1;
            preview.Observe(next,t=t.AddMilliseconds(interval));
            preview.Observe(next,t=t.AddMilliseconds(interval));
            long expected=credit>0?0:next;
            if(preview.Pending!=expected) throw new Exception(id+" mixed denominations");
            t=t.AddSeconds(7);
            preview.Observe(next,t);
            preview.Observe(next,t.AddMilliseconds(interval));
            if(preview.Pending!=expected+next) throw new Exception(id+" new pickup after gap");
            cases++;
        }

        // Exercise the real inventory calculation on both sides of each rollover.
        var empty=new Entry[0];
        foreach(int baseline in new[]{0,99,9999,19999})
        using(var app=new Loot()) {
            app.CheckReading("coin baseline",true,baseline,0,empty);
            foreach(int unit in units)
            foreach(int count in new[]{1,2,29,99})
            foreach(bool full in new[]{false,true}) {
                int amount=unit*count;
                string id="coin baseline="+baseline+" amount="+amount+" full="+full;
                app.SetBase();
                app.pickups.Observe(amount,epoch);
                app.pickups.Observe(amount,epoch.AddMilliseconds(120));
                app.SyncPickup();
                if(app.hud.pickup!=amount || app.loot!=0) throw new Exception(id+" premature credit");
                data.coins[2-Array.IndexOf(units,unit)]=-1; // Inventory uses gold first.
                app.origin="AUTO";
                app.Display(id+" unreadable");
                if(app.pouchKnown || app.cash!=baseline || app.loot!=0 || app.hud.pickup!=amount)
                    throw new Exception(id+" unreadable balance changed loot");
                app.CheckReading(id,full,baseline+amount,amount,empty);
                if(app.hud.pickup!=0 || app.pickups.Pending!=0) throw new Exception(id+" double credit");
                app.CheckReading(id+" repeat",!full,baseline+amount,amount,empty);
                app.CheckReading(id+" restored",true,baseline,0,empty);
                cases++;
            }
        }
        return cases;
    }
}
