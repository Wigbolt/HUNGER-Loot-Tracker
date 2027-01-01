// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot
{
    static void CheckHoverQuantity()
    {
        var old=TestItem("Cloth Armour Plate",5,5);
        var current=TestItem("Cloth Armour Plate",5,-1);
        current.bounds=old.bounds=new Rectangle(1564,731,106,106);
        var cursor=new Point(1648,799);
        if(HoverQuantity(current,old,cursor)!=old || current.count!=-1)
            throw new Exception("Hover fallback must not change the scan");
        if(HoverQuantity(current,old,new Point(1570,750))!=current ||
            HoverQuantity(current,old,new Point(1671,799))!=current ||
            HoverQuantity(current,null,cursor)!=current || HoverQuantity(null,old,cursor)!=null)
            throw new Exception("Unexpected hover quantity outside covered counter");
        current.count=2;
        if(HoverQuantity(current,old,cursor)!=current) throw new Exception("Ignoring new quantity");
        current.count=-1;
        current.item=TestItem("Basic Ampoule",5,1).item;
        if(HoverQuantity(current,old,cursor)!=current) throw new Exception("Reused quantity after swap");
        var from=TestItem("Basic Ampoule",4,1);
        from.bounds=new Rectangle(1452,731,106,106);
        var next=TestItem("Cloth Armour Plate",5,5);
        next.bounds=old.bounds;
        if(!CanSlideHover(from,next,old,125)) throw new Exception("Adjacent verified price delayed");
        if(CanSlideHover(from,next,null,80) || CanSlideHover(from,next,old,300) ||
           CanSlideHover(old,next,old,80)) throw new Exception("Unverified or stale hover transition");
        from.bounds.Offset(-112,0);
        if(CanSlideHover(from,next,old,80)) throw new Exception("Skipped over a slot");
        from.bounds.Offset(224,112);
        from.slot=15;
        if(!CanSlideHover(from,next,old,80)) throw new Exception("Vertical hover transition delayed");
        next.count=4;
        if(CanSlideHover(from,next,old,80)) throw new Exception("Skipped dwell after stack change");
        next.count=old.count;
        next.item=from.item;
        if(CanSlideHover(from,next,old,80)) throw new Exception("Skipped dwell after item swap");
        Console.WriteLine("PASS verified hover transitions and stale target rejection");
        Console.WriteLine("PASS hover quantity, cursor position, swap and live scan isolation");
    }
}
