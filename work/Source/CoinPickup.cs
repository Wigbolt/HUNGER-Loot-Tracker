// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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

    static bool PickupInk(Bitmap b,int x,int y,int threshold)
    {
        var c=b.GetPixel(x,y);
        return c.R>threshold && c.G>threshold && c.B>threshold;
    }

    static int ReadPickup(Bitmap b,int threshold=158)
    {
        // Check the multiplication sign before scanning the name or quantity.
        int cross=0;
        for(int i=-4;i<=4;i++) {
            if(PickupInk(b,390+i,28+i,threshold)) cross++;
            if(PickupInk(b,390+i,28-i,threshold)) cross++;
        }
        if(cross<14 || PickupInk(b,390,24,threshold) || PickupInk(b,390,32,threshold)) return 0;
        int unit=1;
        foreach(var mask in coinNames) {
            int overlap=0, total=0;
            for(int i=0;i<840;i++) {
                bool expected=(mask[i>>3] & (1<<(i&7)))!=0;
                bool actual=PickupInk(b,12+i%70*2,14+i/70*2,threshold);
                if(expected) total++;
                if(actual) total++;
                if(actual && expected) overlap++;
            }
            if(2*overlap>=.78*total) {
                // Never use the inventory reader's implicit quantity of one.
                var points=new List<Point>();
                for(int x=398;x<436;x++)
                    for(int y=20;y<42;y++)
                        if(PickupInk(b,x,y,threshold)) points.Add(new Point(x,y));
                if(points.Count<20 || points.Count>180 || points[0].X>403 ||
                   points[points.Count-1].X>423) return 0;
                int count=StackDigits(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(points));
                return count>0 && count<=99 ? unit*count : 0;
            }
            unit*=100;
        }
        return 0;
    }

    // Resampling softens thin strokes. Require agreement at two contrasts
    // before submitting a normalized tile for temporal confirmation.
    static int DisplayPickup(Bitmap tile,int width)
    {
        if(width==2560) return ReadPickup(tile);
        int threshold=width==1280 ? 110 : width==1600 ? 115 : width==1920 ? 125 : 140;
        int amount=ReadPickup(tile,threshold);
        return amount>0 && amount==ReadPickup(tile,threshold+10) ? amount : 0;
    }

    static bool PickupSize(Size size)
    {
        return size.Width*9==size.Height*16 &&
            (size.Width==1280 || size.Width==1600 || size.Width==1920 || size.Width==2560 || size.Width==3840);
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
           !PickupSize(preparedDisplay) || now<pickups.Next) return;
        if(pickupTile==null) pickupTile=new Bitmap(440,52);
        using(var g=Graphics.FromImage(pickupTile)) CaptureRegion(g,52,984,440,52,true);
        pickups.Observe(DisplayPickup(pickupTile,preparedDisplay.Width),now);
        SyncPickup();
    }
}
