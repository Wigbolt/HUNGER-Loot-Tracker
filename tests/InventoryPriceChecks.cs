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
        CheckAmmunitionPrices();
        CheckInventoryHoverPrices();
        CheckBodyLootPrices();
        CheckRoundAmmo();
    }

    static void CheckRoundAmmo(){
        var ammo=products.Single(p=>p.name=="Crude Ammunition");
        using var tile=new Bitmap(106,106);
        const int x=74,y=77;
        foreach(var size in new[]{new Size(3440,1440),new Size(3840,2160),new Size(5120,2160)}){
            tile.Tag=size;
            foreach(int n in new[]{3,7}){
                using(var g=Graphics.FromImage(tile)){
                    g.Clear(Color.Black);
                    g.FillEllipse(Brushes.White,x-7,y+3,13,14);
                    g.FillEllipse(Brushes.Black,x-1,y+6,4,5);
                }
                foreach(var p in glyphs[n])tile.SetPixel(x+14+p.X,y+4+p.Y,Color.White);
                if(Amount(tile,x,y,false)!=-1 || RaidAmount(tile,ammo,x,y)!=n)
                    throw new Exception($"Round ammunition x{n} at {size}");
                tile.SetPixel(x+9,y+10,Color.White);
                if(RaidAmount(tile,ammo,x,y)!=-1)throw new Exception("Damaged separator");
                tile.SetPixel(x+9,y+10,Color.Black);
                tile.SetPixel(x,y+8,Color.White);
                if(RaidAmount(tile,ammo,x,y)!=-1)throw new Exception("Missing round ammunition centre");
                tile.SetPixel(x,y+8,Color.Black);
                foreach(var p in glyphs[1])tile.SetPixel(x+6+p.X,y+4+p.Y,Color.White);
                if(RaidAmount(tile,ammo,x,y)==n)throw new Exception("Dropped tens digit on ammunition");
            }
        }
        Console.WriteLine("PASS round ammunition counts and damaged markers");
    }

    static void CheckBodyLootPrices(){
        var saved=(setup.InventoryPriceStyle,setup.InventoryPriceSize,cachedFrame,scanPixels);
        using var tile=PriceTile("Heavy Ammunition",106);
        using var frame=new Bitmap(620,680);
        var box=new Rectangle(451,533,106,106);
        var ammo=products.Single(p=>p.name=="Heavy Ammunition");
        var tag=new TagPrice{x=box.X,y=box.Y,width=box.Width,qty=7,product=ammo};
        int lost=0,total=0;
        try{
            cachedFrame=null;
            scanPixels=null;
            for(int style=0;style<InventoryLayer.Styles.Length;style++)
            for(int size=0;size<=2;size++){
                setup.InventoryPriceStyle=style;
                setup.InventoryPriceSize=size;
                DrawPriceStack(frame,tile,box,7,137,true);
                int Read()=>ContainerAmount(frame,ammo,box.X+74,box.Y+77);
                if(Read()!=7)throw new Exception("Invalid body loot fixture");
                var area=new Rectangle(box.X+4,box.Bottom-24,54,20);
                using var before=frame.Clone(area,frame.PixelFormat);
                using(var g=Graphics.FromImage(frame))InventoryLayer.DrawLoot(g,[tag]);
                if(!Enumerable.Range(0,area.Width).Any(x=>before.GetPixel(x,10)!=frame.GetPixel(area.X+x,area.Y+10)))
                    throw new Exception("Missing body loot label");
                if(Read()!=7)lost++;
                total++;
            }
        }finally{(setup.InventoryPriceStyle,setup.InventoryPriceSize,cachedFrame,scanPixels)=saved;}
        Console.WriteLine($"Body loot labels: missed x7={lost}/{total}");
        if(lost!=0)throw new Exception("Body loot label obscured Heavy Ammunition");
    }

    static void DrawPriceStack(Bitmap frame,Bitmap tile,Rectangle box,int n,int light,bool cartridge){
        int x=box.X+74,y=box.Y+77;
        using(var g=Graphics.FromImage(frame)){
            g.DrawImageUnscaled(tile,box.Location);
            g.DrawRectangle(Pens.LightGray,box.X,box.Y,105,105);
            g.FillRectangle(Brushes.Black,x-14,y,41,23);
        }
        var ink=Color.FromArgb(light,light,light);
        if(n<10){
            if(cartridge)for(int i=-14;i<=5;i++)for(int j=7;j<=12;j++)frame.SetPixel(x+i,y+j,ink);
        }else foreach(var p in glyphs[1])frame.SetPixel(x+6+p.X,y+4+p.Y,ink);
        foreach(var p in glyphs[n%10])frame.SetPixel(x+(n==1?17:14)+p.X,y+4+p.Y,ink);
    }

    static void CheckInventoryHoverPrices(){
        using var frame=new Bitmap(2560,1440);
        using var layer=new InventoryLayer();
        using var ammo=PriceTile("Heavy Ammunition",106);
        using var bezoar=PriceTile("Bezoar",106);
        var box=new Rectangle(1116,731,106,106);
        int x=box.X+74,y=box.Y+77;
        var pointer=new Point(x+15,y+6);
        var saved=(setup.InventoryPriceStyle,cachedFrame,scanPixels,localMatches,counters);
        try{
            scanPixels=null;localMatches=new();counters=new();
            // The desktop capture includes the previous label, even when the stack has just changed.
            Reading Read(Bitmap tile,int n,bool paint){
                DrawPriceStack(frame,tile,box,n,tile==ammo?137:255,tile==ammo);
                if(paint)using(var g=Graphics.FromImage(frame)){
                    g.TranslateTransform(layer.Left,layer.Top);
                    layer.PaintLabels(g);
                }
                CachePixels(frame);
                var bag=new Reading{capacity=10};
                ReadItems(frame,box.X,box.Y,10,1,bag,new bool[]{true},paint?layer.PriceSlots:0);
                return bag;
            }
            int lost=0,stale=0;
            for(int style=0;style<InventoryLayer.Styles.Length;style++)
            for(int size=0;size<=2;size++){
                setup.InventoryPriceStyle=style;
                var first=Read(ammo,1,false);
                var old=first.slots.Single();
                if(old.item?.name!="Heavy Ammunition" || old.count!=1)throw new Exception("Missing first cartridge");
                layer.Present(frame,first,Point.Empty,1,size,pointer,false,Rectangle.Empty,true);
                if(layer.PriceSlots!=1)throw new Exception("Missing first price");
                foreach(int n in new[]{7,7,1,17,7}){
                    var bag=Read(ammo,n,true);
                    var current=bag.slots.Single();
                    var hover=PointerQuantity(frame,current,old,pointer);
                    layer.Present(frame,bag,Point.Empty,1,size,pointer,false,Rectangle.Empty,true,hover);
                    if(current.item!=old.item)throw new Exception("Lost cartridge identity");
                    if(n==17){
                        if(current.count!=-1 || hover!=old || layer.PriceSlots!=0)stale++;
                    }else if(n==1){
                        if(current.count!=1 || layer.PriceSlots!=1)throw new Exception("Lost single cartridge");
                        old=current;
                    }else if(current.count!=7 || layer.PriceSlots!=1)lost++;
                }
            }
            var prior=Read(bezoar,1,false);
            var held=prior.slots.Single();
            if(held.item?.name!="Bezoar" || held.count!=1 ||
                ExposedPrices(frame,prior,false,held,pointer).slots.Count!=1)throw new Exception("Missing initial Bezoar");
            var changed=Read(bezoar,3,false).slots.Single();
            if(changed.item!=held.item || changed.count!=3)throw new Exception("Invalid Bezoar fixture");
            int retained=ExposedPrices(frame,prior,false,held,pointer).slots.Count;
            Console.WriteLine($"Inventory labels: missed x7={lost}, stale x1 on x17={stale}, stale Bezoar={retained}");
            if(lost+stale+retained!=0)throw new Exception("Inventory hover prices");
        }finally{(setup.InventoryPriceStyle,cachedFrame,scanPixels,localMatches,counters)=saved;}
    }

    static void CheckAmmunitionPrices(){
        var ammo=products.Single(p=>p.name=="Heavy Ammunition");
        using var tile=PriceTile(ammo.name,106);
        using var frame=new Bitmap(2560,1440);
        var box=new Rectangle(115,533,106,106);
        int x=box.X+74,y=box.Y+77;
        var entry=new Entry{slot=1,item=ammo,bounds=box};
        var prior=new Reading{valid=true,capacity=10,slots={entry}};
        var saved=(pp,scrollRow,cachedFrame,scanPixels,localMatches,counters);
        try{
            pp=new();scrollRow=0;scanPixels=null;localMatches=new();counters=new();
            int errors=0;
            // Reuse one bitmap and slot. The dim counters all have the same empty high-threshold mask.
            foreach(var (n,light,label,expected) in new[]{(1,137,false,1),(7,137,false,7),
                (17,137,false,-1),(7,137,true,-1),(1,137,true,1),(17,255,false,17),(7,137,false,7)}){
                DrawPriceStack(frame,tile,box,n,light,true);
                if(label)using(var g=Graphics.FromImage(frame))InventoryLayer.Example(g,0,0,box,n*ammo.UnitPrice,true);
                bool Shows(int count,bool hover){
                    entry.count=count;
                    return ExposedPrices(frame,prior,false,hover?entry:null,box.Location,label?(UInt128)1:0).slots.Count>0;
                }
                cachedFrame=null;
                for(int pass=0;pass<3;pass++){
                    if(pass==1)CachePixels(frame);
                    pp.slots.Begin();
                    var item=pp.slots.Resolve(frame,box,out int raw);
                    // The uncached slot leaves the count to the caller. Verify the direct read independently.
                    bool shown=Shows(n,false),one=Shows(1,false),hoverOne=Shows(1,true);
                    if(item!=ammo || ContainerAmount(frame,ammo,x,y)!=expected || raw!=(pass==0?0:expected) ||
                       shown!=(expected==n) || one!=(expected==1) || hoverOne!=(expected==1)){
                        errors++;
                        Console.WriteLine($"Ammo x{n} light={light} label={label} pass={pass} expected={expected} slot={raw} shown={shown} x1={one} hoverX1={hoverOne}");
                    }
                }
            }
            if(errors!=0 || pp.hits==0)throw new Exception($"Ammunition price errors={errors} cache hits={pp.hits}");
        }finally{(pp,scrollRow,cachedFrame,scanPixels,localMatches,counters)=saved;}
        Console.WriteLine("PASS ammunition prices on reused slot, covered counters and hover");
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
