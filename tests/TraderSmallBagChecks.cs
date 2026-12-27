// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    static void CheckMarkedBagSlot(){
        Point[] diamond=[new(16,78),new(26,88),new(16,98),new(6,88)];
        using var tile=new Bitmap(106,106);
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            foreach(var (x,y,dx,dy) in new[]{(12,12,1,1),(94,12,-1,1),(94,94,-1,-1)}){
                g.DrawLine(Pens.White,x,y,x+7*dx,y);
                g.DrawLine(Pens.White,x,y,x,y+7*dy);
                g.FillRectangle(Brushes.White,Math.Min(x,x+2*dx),Math.Min(y,y+2*dy),3,3);
            }
            g.FillPolygon(Brushes.Goldenrod,diamond);
        }
        if(!MarkedEmptyBag(tile,0,0))throw new Exception("Marked empty bag slot accepted");
        using(var g=Graphics.FromImage(tile))g.FillRectangle(Brushes.Black,86,86,12,12);
        if(MarkedEmptyBag(tile,0,0))throw new Exception("Two corners alone cannot exclude a bag");
        using var reader=new System.IO.BinaryReader(Resource("finds"));
        reader.BaseStream.Position=findOffsets.Value["Leather Barrel Bag"];
        using var bytes=new System.IO.MemoryStream(reader.ReadBytes(reader.ReadInt32()));
        using var icon=new Bitmap(bytes);
        using(var g=Graphics.FromImage(tile)){
            g.Clear(Color.Black);
            g.DrawImage(icon,0,0,106,106);
            g.FillPolygon(Brushes.Goldenrod,diamond);
        }
        if(MarkedEmptyBag(tile,0,0))throw new Exception("Marked Leather Barrel Bag excluded");
    }

    // Synthetic visits only. Run after catalog initialization.
    static void CheckSmallBagCutoff(){
        CheckMarkedBagSlot();
        var now=DateTimeOffset.UnixEpoch.AddDays(1);
        var before=now.AddMilliseconds(-1);
        var end=now.AddSeconds(5);
        var gold=new TraderQuote("Items",1,"Gold Key",1,2560);
        var here=new TraderSnapshot(now.AddMinutes(-1),"Live","Louis",1,now.AddHours(1),
            [gold,new("Items",2,"Silver Key",1,1260),new("Items",3,"Bronze Key",1,460)],[]);
        var small=here with {Vendor="Eloise",Restock=end,Inventory=[gold with {Copper=2048}]};
        var estimate=new PilotResult(small.Vendor,1,end.ToUnixTimeSeconds()+1,120,2,[]);
        var rates=new TraderRates();
        rates.Add(here);
        rates.Add(small);
        if(rates.CompareItem(here,gold,before) is not [{Copper:2560},{Copper:2048}] ||
           rates.CompareItem(here,gold,now) is not [{Copper:2560}] ||
           rates.Compare(here,before,[estimate]) is not [{Vendor:"Louis"}] ||
           rates.Compare(here,end,[estimate with {Until=end.AddHours(1).ToUnixTimeSeconds()}])
               is not [{Vendor:"Eloise",Community:true},_])
            throw new Exception("Wrong item, contradictory estimate or new cycle");
        var remote=rates.Compare(here,now,[estimate]);

        // A prior full visit can retain a valid roll when the bag shrinks.
        // Its timer was one second later than the confirmed two-item reading.
        var full=small with {Seen=small.Seen.AddMinutes(-1),Restock=end.AddSeconds(1),
            Inventory=[gold with {Copper=3072},new("Items",2,"Silver Key",1,1512),new("Items",3,"Bronze Key",1,552)]};
        var two=small with {Inventory=full.Inventory[..2]};
        var local=new TraderRates();
        local.Add(here);
        local.Add(full);
        var open=local.Compare(two,now);
        local.Add(two);
        if(local.Compare(here,before) is not [{Vendor:"Eloise",Roll:120},_] ||
           local.Compare(two,before).Length!=2 || local.CompareItem(here,gold,now).Length!=1)
            throw new Exception("Retained roll or direct comparison boundary");
        var rival=local.Compare(here,now);
        var own=local.Compare(two,now);
        if(remote.Length!=1 || rival.Length!=1 || own.Length!=0 || open.Length!=0)
            throw new Exception($"Restock guard: community={remote.Length}, rival={rival.Length}, own={own.Length}, open={open.Length}; expected 1,1,0,0");
    }
}
