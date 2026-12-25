// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Native 1440p capture after changing Windows scaling with the game open.
    public static int CheckScaledStacks(string file){
        Init();LoadDigits();
        using var b=new Bitmap(file);
        using var tabs=b.Clone(new Rectangle(50,201,112,44),b.PixelFormat);
        if(StashWidth(tabs)!=106)throw new Exception("Stash tabs");
        int failures=0;
        void Check(Point p,string expected){
            var crop=StashCrop(p,106);
            using var tile=b.Clone(crop,b.PixelFormat);
            var entry=StashRead(tile,crop,p);
            var actual=entry==null?"empty":entry.item.name+" x"+entry.count;
            if(actual==expected)return;
            failures++;
            Console.WriteLine($"{p} expected {expected}, got {actual}");
        }
        for(int i=31;i<=42;i++)
            Check(new Point(120+i%10*112,328+i/10*112),"Heavy Ammunition x20");
        string[] bag={"Heavy Ammunition x20","Heavy Ammunition x20","Heavy Ammunition x10",
            "Machinist Tongs x1","Crude Ammunition x15"};
        for(int i=0;i<22;i++)
            Check(new Point(1409+i%10*112,760+i/10*112),i<bag.Length?bag[i]:"empty");
        foreach(var p in new[]{new Point(1539,774),new Point(1520,754),new Point(1541,743)})
            Check(p,bag[1]);
        // Replay the same pixels through ordinary paired inventory slots too.
        for(int i=0;i<3;i++){
            using var tile=b.Clone(new Rectangle(1354+i/2*224,705,222,110),b.PixelFormat);
            var region=new Rectangle(107+i/2*224,224,218,106);
            var entry=HubItem(tile,region,-1,new Point(160+i*112,277));
            if($"{entry?.item.name} x{entry?.count}"!=bag[i]){
                failures++;
                Console.WriteLine($"Inventory slot {i} expected {bag[i]}, got {entry?.item.name} x{entry?.count}");
            }
        }
        Console.WriteLine($"Scaled stacks: {failures} failures in 40 probes");
        return failures==0?0:1;
    }

    public static int CheckLayout(string file){
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Init();LoadDigits();
        using var app=new Loot();
        var size=Screen.PrimaryScreen.Bounds.Size;
        if(!app.PhysicalDisplayMatches(size) || app.physicalPixels!=size || app.monitorDpi==0 ||
            Application.HighDpiMode!=HighDpiMode.PerMonitorV2)throw new Exception("DPI setup");
        Console.WriteLine($"PASS desktop={size} physical={app.physicalPixels} dpi={app.monitorDpi}");
        app.preparedWindow=1;app.preparedDpi=96;app.preparedDisplay=size;
        if(app.LayoutChanged(size,1,96) || !app.LayoutChanged(size,1,120) ||
           !app.LayoutChanged(size,2,96) || !app.LayoutChanged(new Size(10,10),1,96))
            throw new Exception("Recalibration");
        app.CheckReading("start",true,0,0,Array.Empty<Entry>());
        var baseline=app.start;
        gridOffset=new Point(1,-1);
        app.stashItem=app.lastHubItem=TestItem("Heavy Ammunition",1,10);
        app.ResetDisplayReads();
        if(!gridOffset.IsEmpty || app.stashItem!=null || app.lastHubItem!=null || app.start!=baseline)
            throw new Exception("Stale display data");
        using var raw=new Bitmap(file);
        using var panel=new PriceLayer();
        var flour=TestItem("Flour",1,10);
        flour.bounds=new Rectangle(1468,707,106,106);
        panel.CheckRightRecipes(flour);
        foreach(int width in new[]{2560,1920,2304}){
            int height=width*9/16;
            using var scaled=new Bitmap(width,height);
            using(var g=Graphics.FromImage(scaled))Resample(g,raw,new RectangleF(0,0,width,height));
            using var b=NormalizeShot(scaled);
            using var tabs=b.Clone(new Rectangle(50,201,112,44),b.PixelFormat);
            if(StashWidth(tabs)!=106)throw new Exception("Stash tabs");
            Entry Read(int x,int y,int shift=0){
                var p=new Point(x,y+shift);
                var crop=StashCrop(p,106);
                var src=crop;src.Y-=shift;
                using var tile=b.Clone(src,b.PixelFormat);
                tile.Tag=width==2560?null:scaled.Size;
                return StashRead(tile,crop,p);
            }
            string[] expected={"Longsword x1","Longsword x1","Deux x1","Leather Armour Plate x2",
                "Leather Barrel Bag x1","Grubber's Purse x1","Hunting Sling x1","Silver Pocket x1",
                "Leather Helmet x1","Sapper's Cuirass x1","Crude Ammunition x15","Machinist Tongs x1",
                "Heavy Ammunition x20","Heavy Ammunition x20","Heavy Ammunition x10"};
            int matched=0;
            foreach(var (x,y) in new[]{(1410,290),(1520,290),(1632,290),(1968,290),(1410,525),(1520,525),(1632,525),(1744,525),(1856,525),(1968,525),(1410,760),(1520,760),(1632,760),(1744,760),(1856,760)}){
                var entry=Read(x,y);
                if($"{entry?.item.name} x{entry?.count}"!=expected[matched])
                    throw new Exception($"{width} {x} {y} expected {expected[matched]}, got {entry?.item.name} x{entry?.count}");
                matched++;
            }
            for(int i=5;i<22;i++)if(Read(1409+i%10*112,760+i/10*112)!=null)
                throw new Exception("False price on empty bag slot "+i);
            foreach(var (x,y) in new[]{(1856,290),(2080,290),(2192,290),(2080,525),(2192,525),(2304,525),(1410,1218),(1520,1218),(1632,1218)})
                if(Read(x,y)!=null)throw new Exception($"Placeholder at {x},{y} received a price");
            foreach(int shift in new[]{0,-71,50}){
                var tongs=Read(1520,760,shift);
                if(tongs?.item.name!="Machinist Tongs" || Math.Abs(tongs.bounds.Top-707-shift)>1)
                    throw new Exception("Right side scroll");
            }
            Console.WriteLine($"PASS {width} {matched}/15 probes including both weapon halves");
        }
        return 0;
    }
    partial class PriceLayer {
        public void CheckRightRecipes(Entry entry){
            CheckStashPanel(entry);
            entry.bounds=new Rectangle(2364,707,106,106);
            CheckStashPanel(entry);
        }
    }
}
