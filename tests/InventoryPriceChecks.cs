// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    static void CheckCoveredRoundIcon(){
        // Exposed grayscale samples from the first slot, in Batch.Active order.
        var ink=Convert.FromHexString("2B28282524262623262121222424211E221F1F1E22201C17"+
            "21212124221D1918262D7D9CB27C271B221F1C1C2640D5CABCB7AA92311A171A1817"+
            "1C19171E2DD1CABDB4B3B0986917191916161715152177D1BCB1B0ABAA8D58281B161514"+
            "12111222A7C2B7B5B1A59D844D281B1513130E0E1222A3BEB7A5A79A92844B281B141212"+
            "0A0E101F59AFAA9FA09387733E1F1A130D0C");
        using var tile=new Bitmap(106,106);
        int pos=0;
        foreach(int i in Batch.Active){
            if(pos==ink.Length)break;
            int x=i%20*106/20+2,y=i/20*106/20+2,v=ink[pos++];
            for(int dy=0;dy<=2;dy+=2)for(int dx=0;dx<=2;dx+=2)
                tile.SetPixel(x+dx,y+dy,Color.FromArgb(v,v,v));
        }
        if(MatchAbovePrice(tile,0,0)!=null)throw new Exception("Ambiguous round icon without rarity");
        using(var g=Graphics.FromImage(tile)){
            g.DrawLine(Pens.LimeGreen,0,0,105,0);
            g.FillEllipse(Brushes.LightGreen,11,14,9,9);
        }
        foreach(var fill in new[]{Brushes.Black,Brushes.White}){
            using(var g=Graphics.FromImage(tile))g.FillRectangle(fill,0,72,106,34);
            if(CachedMatch(tile,0,0,1000,priceStrip:true)?.name!="Bezoar")
                throw new Exception("Bezoar lost above inventory price");
        }
        using(var g=Graphics.FromImage(tile))g.FillRectangle(Brushes.Black,20,25,66,42);
        if(CachedMatch(tile,0,0,1000,priceStrip:true)!=null)throw new Exception("Held a removed Bezoar");
        Console.WriteLine("PASS exposed inventory artwork, rarity, label changes and removal");
    }

    public static void CheckBezoarFrame(string file){
        Init();
        LoadDigits();
        using var frame=new Bitmap(file);
        using var layer=new InventoryLayer();
        // Six neighbouring prices remain visible. Drive the next read from the layer itself.
        UInt128 mask=126;
        using var capture=new Bitmap(frame);
        for(int pass=0;pass<=InventoryLayer.Styles.Length*3;pass++){
            CachePixels(capture);
            ReadPanel(capture,10,out var bag,mask);
            var first=bag.slots.Single(e=>e.slot==1);
            if(!bag.valid || bag.capacity!=15 || bag.slots.Count!=7 || first.item?.name!="Bezoar" ||
               first.count!=1 || first.item.UnitPrice!=105)
                throw new Exception($"First slot on pass {pass}, labels {mask}, item {first.item?.name ?? "unknown"}");
            if(ExposedPrices(capture,bag,false,null,Point.Empty,mask).slots.Count!=7)
                throw new Exception($"Missing price during partial scan on pass {pass}");
            if(pass==InventoryLayer.Styles.Length*3)break;
            setup.InventoryPriceStyle=pass/3;
            layer.Present(capture,bag,Point.Empty,1,pass%3,Point.Empty,false,Rectangle.Empty,true);
            mask=layer.PriceSlots;
            if(mask!=127)throw new Exception($"Expected all seven prices, got mask {mask}");
            using var g=Graphics.FromImage(capture);
            g.DrawImageUnscaled(frame,0,0);
            g.TranslateTransform(layer.Left,layer.Top);
            layer.PaintLabels(g);
        }
        // A change under a still-visible price must take effect on the next read.
        using(var g=Graphics.FromImage(capture)){
            var first=new Rectangle(1116,731,106,106);
            var second=new Rectangle(1228,731,106,106);
            g.DrawImage(frame,first,second,GraphicsUnit.Pixel);
            g.DrawImage(frame,second,first,GraphicsUnit.Pixel);
        }
        CachePixels(capture);
        ReadPanel(capture,10,out var moved,mask);
        if(moved.slots.Single(e=>e.slot==1).item?.name!="Burlap Haversack" ||
           moved.slots.Single(e=>e.slot==2).item?.name!="Bezoar")throw new Exception("Stale first price after swap");
        Console.WriteLine("PASS 7/15 inventory with Bezoar x1 at 105c, every label style and size, partial scans and slot swap");
    }
}
