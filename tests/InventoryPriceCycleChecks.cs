// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    // Use the report artwork, independently of the 20x20 matcher templates.
    static Bitmap PriceTile(string name,int size){
        using var stream=new MemoryStream(PreviewBytes(name) ?? throw new Exception("Missing art: "+name));
        using var icon=new Bitmap(stream);
        var tile=new Bitmap(106,106);
        using var g=Graphics.FromImage(tile);
        g.Clear(Color.FromArgb(30,30,30));
        g.DrawImage(icon,(106-size)/2,(106-size)/2,size,size);
        return tile;
    }

    public static void CheckInventoryPriceCycles(){
        Init();
        CheckReviewInventory();
        CheckCoveredRoundIcon();
        int images=0,correct=0,unknown=0,other=0,kept=0,lost=0,wrong=0,extra=0;
        var losses=new SortedSet<string>(StringComparer.Ordinal);
        var failures=new List<string>();
        foreach(var p in products.DistinctBy(p=>p.name))
        foreach(int size in new[]{106,95,85}){
            using var tile=PriceTile(p.name,size);
            var first=CachedMatch(tile,0,0,1000);
            images++;
            if(first?.name==p.name)correct++;
            else if(first==null)unknown++;
            else {
                other++;
                // Square report art lacks the wide weapon layout and the native rarity rim.
                if(size is not (106 or 95 or 85) || (p.name,first.name) is not
                    (("Longsword","Zweihander") or ("Bottle of Laudanum","Brass Plate")))
                    failures.Add($"Wrong base identity {p.name} {size} => {first.name}");
            }
            foreach(int label in new[]{0,1,2}){
                using var shown=new Bitmap(tile);
                using(var g=Graphics.FromImage(shown))
                    InventoryLayer.Example(g,label,6,new Rectangle(0,0,106,106),Math.Max(1,p.UnitPrice),true);
                var covered=CachedMatch(shown,0,0,1000,priceStrip:true);
                var back=CachedMatch(tile,0,0,1000);
                if(back!=first)throw new Exception("Changed after removing price: "+p);
                if(first==null && covered?.name==p.name)extra++;
                if(covered?.name=="Gold Coin" && p.name!="Gold Coin")
                    throw new Exception("False Gold Coin: "+p);
                if(covered!=null && covered.name!=p.name && covered!=first){
                    wrong++;
                    failures.Add($"{p} {size}/{label} became {covered}");
                }
                if(first?.name==p.name){
                    if(covered==null){lost++;losses.Add(p.name+" "+size);}
                    else if(covered.name==p.name)kept++;
                }
                if((p.name=="Wool" && size!=85 || p.name=="Saffron Threads" && size==95 ||
                    p.name=="Thin Mead" && size==106 || p.name=="Ash Solution" && size==95) && (first!=p || covered!=p))
                    failures.Add($"{p} {size}/{label} lost above price");
            }
        }
        Console.WriteLine($"Art={images} full correct={correct} unknown={unknown} other={other}; covered kept={kept} lost={lost} new wrong={wrong} additional correct={extra}");
        Console.WriteLine("Unresolved above price: "+string.Join(", ",losses));
        if(failures.Count!=0)throw new Exception(string.Join(", ",failures));
        // Reuse the same cached slot and leave the previous label painted.
        using var old=PriceTile("Wool",106);
        using var next=PriceTile("Cotton",106);
        using(var g=Graphics.FromImage(old))InventoryLayer.Example(g,2,0,new Rectangle(0,0,106,106),100,true);
        Product Read()=>CachedMatch(old,0,0,1000,priceStrip:true);
        if(Read()?.name!="Wool")throw new Exception("Wool with price");
        // Introduce a third, close coin behind Cotton. A clear local detail
        // advantage over Cotton alone must no longer suffice.
        var scores=(float[])exposedScores.Clone();
        int coin=Array.FindIndex(iconProducts,p=>p.name=="Gold Coin");
        scores[3*coin]=scores.Max()-.034f;
        var sample=IconFeatures(old,0,0,false);
        CenterAbovePrice(sample,true);
        if(Identify(old,0,0,sample,scores:scores,coreRows:ExposedRows)!=null)
            throw new Exception("Close coin competitor ignored");
        var top=new Rectangle(0,0,106,72);
        using(var g=Graphics.FromImage(old))g.DrawImage(next,top,top,GraphicsUnit.Pixel);
        if(Read()?.name!="Cotton")throw new Exception("Stale price after swap");
        using(var g=Graphics.FromImage(old))g.FillRectangle(Brushes.Black,top);
        if(Read()!=null)throw new Exception("Stale price after removal");
        Console.WriteLine("PASS inventory price cycles, swap and removal");
    }
}
