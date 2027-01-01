// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Security.Cryptography;

partial class Loot {
    static void CheckQuantityBehavior(){
        var item=new Product{name="Synthetic",max=5,price=int.MaxValue};
        var tag=new TagPrice{product=item};
        var random=new Random(168);
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int cases=0;
        void Observe(string name,int max,int count,bool missing){
            item.max=max;
            tag.qty=count;
            int limit=QuantityRules.CatalogLimit(name,max);
            int checkedCount=CheckedCount(missing?null:item,count);
            long display=tag.price;
            hash.AppendData(BitConverter.GetBytes(limit));
            hash.AppendData(BitConverter.GetBytes(checkedCount));
            hash.AppendData(BitConverter.GetBytes(display));
            cases++;
        }
        foreach(string name in new[]{"Coal","Cloth Armour Plate","cloth armour plate",null})
            foreach(int max in new[]{int.MinValue,-1,0,1,5,99,int.MaxValue})
                foreach(int n in new[]{int.MinValue,-2,-1,0,1,4,5,6,99,100,int.MaxValue})
                    foreach(bool missing in new[]{false,true})Observe(name,max,n,missing);
        for(int i=0;i<4096;i++)
            Observe(i%2==0?"Empusa's Tonic":"Test",random.Next(-2,101),random.Next(-5,150),i%7==0);
        string digest=Convert.ToHexString(hash.GetHashAndReset());
        Console.WriteLine($"Quantity seed 168 cases={cases} SHA256={digest}");
        // Captured against unmodified eb243a4 on Windows x64.
        if(digest!="E9A96809E3C741A7225E53351F87F80C17FE2F928A71C5B48124DD683E426E90")
            throw new Exception("RC167 quantity behavior changed");
        item.max=5;
        if(CheckedCount(item,0)!=-1 || CheckedCount(item,-1)!=-1 || CheckedCount(item,1)!=1 ||
           CheckedCount(item,5)!=5 || CheckedCount(item,6)!=-1 || CheckedCount(null,6)!=6)
            throw new Exception("Quantity boundaries");
        var prior=TestItem("Cloth Armour Plate",2,4);
        var hidden=TestItem("Cloth Armour Plate",2,-1);
        if(HoverQuantity(hidden,prior,new Point(95,95))!=prior || hidden.count!=-1 ||
           HoverQuantity(hidden,prior,new Point(10,10))!=hidden ||
           HoverQuantity(hidden,null,new Point(95,95))!=hidden)throw new Exception("Display evidence");
        using var app=new Loot();
        long value=prior.item.UnitPrice;
        Entry Slot(int slot,int n)=>TestItem("Cloth Armour Plate",slot,n);
        app.CheckReading("empty",true,0,0,Array.Empty<Entry>());
        app.CheckReading("five",true,0,5*value,new[]{Slot(1,5)});
        app.CheckReading("split",true,0,5*value,new[]{Slot(1,3),Slot(2,2)});
        app.CheckReading("partial transfer",true,0,5*value,new[]{Slot(1,3),Slot(2,1),Slot(100,1)});
        app.CheckReading("merge",true,0,5*value,new[]{Slot(1,5)});
        app.CheckReading("drop",true,0,2*value,new[]{Slot(1,2)});
        Console.WriteLine("PASS quantity boundaries, covered display, transfer, merge and drop");
    }
}
