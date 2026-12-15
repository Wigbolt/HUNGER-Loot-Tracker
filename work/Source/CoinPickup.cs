// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot
{
    // English notification masks in copper, silver, gold order. Sample the
    // 140 x 24 name area every other pixel, packed row-major, low bit first.
    static readonly byte[][] coinNames = {
        Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAAAACADAAAAAAZwAAQAgAAACAEAAAGAAAAAAgAAIAAy2dRDgI0+SBAJomegYBJJBgSSaIgICgSCYRkkmwICJlEAhKLZ3EGbBTbAAAgCAAAAAAAAAAIAgAAAAAA"),
        Convert.FromBase64String("AAAAAAAAAAAAAAQAAAAAAABAIwEAADKAAACQSAAAQAggAAAEEAAACAAAAADGRMIeAizzAAAjkTyBAJksAIBJGEFgSCQJACQSRhAQkkkCAMmE4AZILLMBAAAAAAAAAAAAAAAAAAAAAAAA"),
        Convert.FromBase64String("AAAAAAAAAAAAAIBAAAAAAACADCAQkAEEAAAQAggEQgABAAAGAAJBAAAAAIABmlgQYJkHACDMJBIEyGQBABgTiQRDIkkAAMRMIoGQTBIAADKK+EBimQ0AAAAAAAAAAAAAAAAAAAAAAAAA")
    };

    static int ReadPickup(Bitmap b)
    {
        // Check the multiplication sign before scanning the name or quantity.
        int cross=0;
        for(int i=-4;i<=4;i++) {
            if(Ink(b,390+i,28+i)) cross++;
            if(Ink(b,390+i,28-i)) cross++;
        }
        if(cross<14 || Ink(b,390,24) || Ink(b,390,32)) return 0;
        int unit=1;
        foreach(var mask in coinNames) {
            int overlap=0, total=0;
            for(int i=0;i<840;i++) {
                bool expected=(mask[i>>3] & (1<<(i&7)))!=0;
                bool actual=Ink(b,12+i%70*2,14+i/70*2);
                if(expected) total++;
                if(actual) total++;
                if(actual && expected) overlap++;
            }
            if(2*overlap>=.78*total) {
                // Never use the inventory reader's implicit quantity of one.
                var points=new List<Point>();
                for(int x=398;x<436;x++)
                    for(int y=20;y<42;y++)
                        if(Ink(b,x,y)) points.Add(new Point(x,y));
                if(points.Count<20 || points.Count>180 || points[0].X>403 ||
                   points[points.Count-1].X>423) return 0;
                int count=StackDigits(points);
                return count>0 && count<=99 ? unit*count : 0;
            }
            unit*=100;
        }
        return 0;
    }

    // The preview never writes to the pouch, receipts, or expedition history.
    sealed class PickupPreview
    {
        public long Pending { get; private set; }
        public DateTime Next;
        int candidate, active;
        DateTime lastSeen, creditedUntil;

        public void Pouch(long increase, DateTime now)
        {
            Pending=0;
            candidate=0;
            // A container can credit the pouch before its notifications appear.
            // Suppress even mixed-denomination notifications during that window.
            if(increase>0) creditedUntil=now.AddSeconds(6);
        }

        public void Observe(int amount, DateTime now)
        {
            Next=now.AddMilliseconds(430);
            if((now-lastSeen).TotalSeconds>1.5) active=candidate=0;
            if(amount==0) { candidate=0; return; }
            lastSeen=now;
            if(now<creditedUntil) { active=amount; candidate=0; return; }
            if(amount==active) { candidate=0; return; }
            if(candidate!=amount) {
                candidate=amount;
                Next=now.AddMilliseconds(100);
                return;
            }
            active=amount;
            candidate=0;
            Pending+=amount;
        }
    }

    PickupPreview pickups=new PickupPreview();
    Bitmap pickupTile;

    void SyncPickup()
    {
        if(hud.pickup==pickups.Pending) return;
        hud.pickup=pickups.Pending;
        hud.Invalidate();
        Invalidate();
        WriteLog("COIN PREVIEW  pending="+hud.pickup+"c");
    }

    void ProbePickup()
    {
        var now=DateTime.UtcNow;
        if(start==null || waitingPouch || !pouchKnown || !hud.Visible ||
           preparedDisplay!=new Size(2560,1440) || now<pickups.Next) return;
        if(pickupTile==null) pickupTile=new Bitmap(440,52);
        using(var g=Graphics.FromImage(pickupTile)) CaptureRegion(g,52,984,440,52,true);
        pickups.Observe(ReadPickup(pickupTile),now);
        SyncPickup();
    }
}
