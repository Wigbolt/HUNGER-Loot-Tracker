// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
static void CheckReviewInventory(){
    using(var panel=new RaidReport(IntPtr.Zero)){
        using var first=new Bitmap(4,4);
        using var next=new Bitmap(4,4);
        if(panel.HasCard)throw new Exception("Card before presentation");
        panel.ReplaceCard(first);
        panel.ReplaceCard(first);
        first.GetPixel(0,0);
        panel.ReplaceCard(next);
        try{first.GetPixel(0,0);throw new Exception("Previous card leaked");}
        catch(ArgumentException){}
        panel.Dispose();
        try{next.GetPixel(0,0);throw new Exception("Final card leaked");}
        catch(ArgumentException){}
    }
    foreach(string name in new[]{"Bottle of Laudanum","Brass Plate","Heavy Ammunition"}){
        using var tile=PriceTile(name,106);
        foreach(var (x,y) in new[]{(32,1),(12,1),(14,14),(83,92)}){
            CachedMatch(tile,0,0,1000);
            tile.SetPixel(x,y,Color.Red);
            if(CachedMatch(tile,0,0,1000)!=Match(tile,0,0))throw new Exception($"Stale {name} {x},{y}");
        }
        tile.Tag=new Size(1920,1080);
        if(CachedMatch(tile,0,0,1000)!=Match(tile,0,0) ||
            CachedMatch(tile,0,0,1000,priceStrip:true)!=MatchAbovePrice(tile,0,0))
            throw new Exception("Stale context");
    }
    using var full=new Bitmap(2560,1440);
    var scan=new StorageScan();
    foreach(var (width,height) in new[]{(2561,1440),(3840,720),(3840,2160)}){
        using var bad=new Bitmap(width,height);
        if(scan.Analyze(bad,false)!=null || scanPixels!=null || cachedFrame!=null)throw new Exception("Invalid stride");
        scan.Analyze(full,false);
        if(scanPixels!=null || cachedFrame!=null)throw new Exception("Storage pixel leak");
    }
    using var ctr=new Bitmap(2560,1440);
    using(var g=Graphics.FromImage(full))DrawPanelAnchor(g,88,168,2);
    using(var g=Graphics.FromImage(ctr))DrawPanelAnchor(g,1098,674,2);
    void Read(Loot app,int balance,bool tab=true,params Entry[] items){
        var r=new Reading{valid=true,full=tab,capacity=21,coins=[balance/10000,balance/100%100,balance%100],
            lockboxVisible=tab,slingVisible=tab};
        foreach(var e in items){
            e.bounds=new Rectangle(tab?107:1116,e.slot==100?784:tab?224:731,106,106);
            r.slots.Add(e);
        }
        app.showGain.Checked=false;
        app.Live(tab?full:ctr,new PanelResult(tab,tab?"Full":"Container",r,new GearScan([],0,0)));
    }
    using(var a=new Loot()){
        Read(a,0);Read(a,0);
        var food=TestItem("Thin Gruel",1,1);
        a.preview=new TagPrice{qty=1,product=food.item};
        Read(a,0,true,food);
        for(int i=0;i<4;i++)Read(a,0);
        if(a.pickupCounts[food.item.name].Added!=1 || a.loot!=0)
            throw new Exception("Verified pickup consumed before next scan");
        for(int i=0;i<3;i++)Read(a,10000,true,TestItem("Gold Coin",1,1));
        if(a.loot!=10000 || a.netFinds.ContainsKey("Gold Coin") || a.missing==0)
            throw new Exception("Simultaneous coin and pouch credit");
    }
    foreach(var seq in new[]{new[]{50,5,50,50},[5,50,5,5],[-1,-1,50,50],[99,100,100,100]}){
        using var a=new Loot();
        foreach(var v in seq)Read(a,v);
        if(a.start==null || a.waitingPouch || a.initialCash!=seq[3] || a.loot!=0 || a.confirmedLoot!=0)
            throw new Exception($"Pouch {seq[3]} baseline={a.initialCash} loot={a.loot}");
        Read(a,10001);Read(a,10001);
        if(a.confirmedLoot!=10001-seq[3])throw new Exception("Rollover");
    }
    using(var a=new Loot()){
        foreach(bool tab in new[]{true,true,false,false,false,true})
            Read(a,0,tab,new Entry{slot=1,count=1,item=AverageKey()});
        if(a.confirmedLoot!=0 || a.loot!=0 || data.provisional)throw new Exception("Duplicate epic key");
    }
    using(var a=new Loot()){
        foreach(int n in new[]{1,1,-1,-1,-1})Read(a,0,true,TestItem("Flour",1,n),TestItem("Flour",100,3));
        for(int i=0;i<3;i++)Read(a,0,false,TestItem("Flour",1,1));
        if(data.slots.Single(e=>e.slot==100).count!=3 || data.ambiguous)throw new Exception("Unknown withdrawal");
    }
    using(var a=new Loot()){
        const string item="Heavy Ammunition";
        Read(a,0);
        foreach(string source in new[]{"reuse","waiting","reuse"}){
            a.hubPerf.Source=source;
            Read(a,0);
            if(a.start!=null)throw new Exception("Stale baseline");
        }
        a.hubPerf.Source="panel";
        Read(a,0);
        foreach(int n in new[]{7,7,17,7,7,7}){
            Read(a,0,true,TestItem(item,1,n));
            var final=a.FinalInventory(System.Windows.Forms.DialogResult.Yes,DateTime.UtcNow);
            if(n==17 && (final.value!=1400 || final.finds.Single().quantity!=7 || !final.partial))
                throw new Exception("Unconfirmed stack reached report");
            if(n==17){
                a.hubPerf.Source="reuse";
                Read(a,0,true,TestItem(item,1,17));
                if(!a.awaitingGain || a.confirmedLoot!=1400)throw new Exception("Reused gain");
                a.hubPerf.Source=null;
            }
            if(final.value>1400 || final.finds.Any(f=>f.quantity>7) || a.awaitingGain && !final.partial)
                throw new Exception("Unverified final inventory");
            if(a.pickupCounts.GetValueOrDefault(item)?.Added>7)throw new Exception("Phantom pickup");
        }
        if(a.pickupCounts[item].Added!=7 || a.confirmedLoot!=1400)throw new Exception("Stable pickup");
        Read(a,0,true,TestItem(item,1,6));Read(a,0,true,TestItem(item,1,6));
        if(a.pickupCounts[item].Added!=7 || a.confirmedLoot!=1200)throw new Exception("Consumption");
    }
}
}
