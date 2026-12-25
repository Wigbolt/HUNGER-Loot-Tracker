// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    static void CheckStorageTabs(){
        static void Expect(bool ok,string message){
            if(!ok)throw new Exception("Stash tabs: "+message);
        }
        using var tile=new Bitmap(112,44);
        using var g=Graphics.FromImage(tile);
        void Draw(int left,int right){
            g.Clear(Color.Black);
            using var a=new SolidBrush(Color.FromArgb(left,left,left));
            using var b=new SolidBrush(Color.FromArgb(right,right,right));
            g.FillRectangle(a,3,1,41,42);
            g.FillRectangle(b,67,1,41,42);
        }
        Draw(172,240);
        Expect(StashWidth(tile)==0,"plain bright patches");
        void Grid(){
            for(int i=0;i<3;i++)for(int j=0;j<3;j++)
                g.FillRectangle(Brushes.DimGray,10+i*9,9+j*9,7,7);
        }
        Draw(178,179);Grid();
        Expect(StashWidth(tile)==0 && StashSelection(tile)==SwitchingStorage,"ambiguous transition");
        Draw(172,240);Grid();
        bool gridHover=StashWidth(tile)==218;
        tile.SetPixel(49,22,Color.White);
        Expect(StashWidth(tile)==218,"cursor over gap");
        Draw(240,173);Grid();
        bool weaponHover=StashWidth(tile)==106;
        var saved=new Storage{Used=196,Capacity=255};
        for(int i=1;i<=196;i++)saved.Slots.Add(i,new Stock("item"+i,1,100+i));
        Shelf Page(int n)=>new(196,255,saved.Slots.Take(n).ToDictionary());
        var scan=new StorageScan(saved:saved);
        var full=Page(80);
        scan.Merge(Page(2));
        bool published=scan.Merge(full);
        Console.WriteLine($"grid hover={gridHover}, weapon hover={weaponHover}, published={published}, slots={scan.Current.Slots.Count}");
        Expect(!published && scan.Verifying,"two anchors replaced the full save");
        Expect(scan.Merge(full) && scan.Current.SavedScan && scan.Current.Cached.Count==116 &&
            scan.Current.Vendor==saved.Vendor && !scan.Current.Confirmed(196),"lost completed scan");
        var weak=new StorageScan(saved:saved);
        for(int i=0;i<8;i++)weak.Merge(Page(2));
        Expect(!weak.Verifying && weak.Current.Slots.Count==2 && !weak.Current.Complete,"endless verification");
        var changed=new StorageScan(saved:saved);
        var moved=Page(80);
        moved.Read[3]=saved.Slots[4];
        changed.Merge(Page(2));changed.Merge(moved);changed.Merge(moved);
        Expect(!changed.Current.Complete && changed.Current.Cached.Count==0,"reused stale layout");
        var resized=new StorageScan(saved:saved);
        var smaller=full with {Used=195};
        resized.Merge(smaller);resized.Merge(smaller);
        Expect(resized.Current.Used==195 && resized.Current.Cached.Count==0,"resumed changed occupancy");
        var manual=new StorageScan();
        manual.Merge(full);manual.Merge(full);
        Expect(manual.Current.Missing==116 && manual.Current.Cached.Count==0,"manual rescan retained older slots");
        Expect(gridHover && weaponHover,"inactive tab hover hid the selected tab");
        Console.WriteLine("PASS stash tab hover, ambiguous switch, partial first frame, bounded retry and changed layout");
    }

    public static int StorageTabChecks(string folder){
        if(folder!=null){
            Init();
            var buffer=new int[2560*1440];
            var general=new StorageScan(buffer);
            var weapons=new StorageScan(buffer,weapons:true);
            // Use each tab's first populated page as a known partial save.
            Storage generalSave=null,weaponSave=null;
            StorageScan active=null;
            int restored=0;
            foreach(string file in Directory.GetFiles(folder,"*.png").OrderBy(x=>x)){
                using var image=new Bitmap(file);
                using var crop=image.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                int width=StashSelection(crop,50,201);
                var scan=width==106?general:weapons;
                var frame=width<=0?null:scan.Analyze(crop,false);
                if(width==0)throw new Exception("Stash not detected "+file);
                if(frame!=null){
                    if(active==null || active.Weapons!=scan.Weapons){
                        var prior=scan.Weapons?weaponSave:generalSave;
                        active=new StorageScan(saved:prior,weapons:scan.Weapons);
                        if(prior!=null)active.Merge(frame with {Read=frame.Read.Take(2).ToDictionary()});
                    }
                    if(active.Merge(frame)){
                        var prior=scan.Weapons?weaponSave:generalSave;
                        if(prior!=null && active.Current.Slots.Count<prior.Slots.Count)
                            throw new Exception("Published partial tab "+file);
                        if(prior!=null)restored++;
                        if(scan.Weapons)weaponSave=active.Current;
                        else generalSave=active.Current;
                    }
                }
                Console.WriteLine($"{Path.GetFileNameWithoutExtension(file)} {width} {frame?.Used} {frame?.Read.Count}");
            }
            if(restored<2 || weaponSave==null || generalSave==null)throw new Exception("Expected repeated tab changes");
            Console.WriteLine($"PASS tab replay general={generalSave.Slots.Count}, weapons={weaponSave.Slots.Count}");
        }
        CheckStorageTabs();
        return 0;
    }
}
