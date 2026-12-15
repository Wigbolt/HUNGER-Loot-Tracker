// SPDX-License-Identifier: GPL-3.0-only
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
        Console.WriteLine("PASS hover quantity, cursor position, swap and live scan isolation");
    }
}
