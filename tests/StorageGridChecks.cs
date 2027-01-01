// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static int CheckStorageGrid(string path){
        Init();
        using var source=new Bitmap(path);
        using var page=source.Clone(NativeStash,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        foreach(var size in new Size[]{new(2560,1440),new(1920,1080)}){
            using var image=new Bitmap(page);
            if(size.Width!=2560){
                float scale=DisplayScale(size);
                using var small=new Bitmap((int)Math.Ceiling(page.Width*scale),(int)Math.Ceiling(page.Height*scale));
                using(var g=Graphics.FromImage(small))Resample(g,page,new(0,0,page.Width*scale,page.Height*scale));
                using(var g=Graphics.FromImage(image))Resample(g,small,new(0,0,small.Width/scale,small.Height/scale));
                image.Tag=size;
            }
            var scan=new StorageScan();
            var normal=scan.Analyze(image,false)??throw new Exception(scan.Blocked);
            if(normal.Read.Count<20)throw new Exception("Expected populated storage");
            using var grid=image.Clone(StashGrid,image.PixelFormat);
            foreach(int dx in new[]{0,-8,6}){
                using var shifted=new Bitmap(image){Tag=image.Tag};
                using(var g=Graphics.FromImage(shifted)){
                    g.FillRectangle(Brushes.Black,StashGrid);
                    g.DrawImageUnscaled(grid,67+dx,275);
                }
                int detected=StorageScan.GridOffset(shifted,106,275,1179);
                if(detected!=dx)throw new Exception($"Grid {size} expected {dx}, found {detected}");
                var result=scan.Analyze(shifted,false)??throw new Exception(scan.Blocked);
                if(!normal.Read.OrderBy(p=>p.Key).SequenceEqual(result.Read.OrderBy(p=>p.Key)))
                    throw new Exception("Translated slot identity or quantity changed");
                Console.WriteLine($"PASS {size} dx={dx} {result.Read.Count} slots");
            }
        }
        using var partial=new Bitmap(page.Width,page.Height);
        using(var g=Graphics.FromImage(partial)){
            g.SetClip(new Rectangle(0,275,500,980));
            g.DrawImageUnscaled(page,7,0);
        }
        if(StorageScan.GridOffset(partial,106,275,1179)!=0 || new StorageScan().Analyze(partial,false)!=null)
            throw new Exception("Partial rows accepted without enough columns or storage anchors");
        // Two equally clear sets of rims must never choose a column by scan order.
        foreach(int offset in new[]{-7,7}){
            using(var g=Graphics.FromImage(partial)){
                if(offset<0)g.Clear(Color.Black);
                for(int x=67+offset;x<1100;x+=224)
                    for(int y=275;y<=723;y+=112)
                        g.DrawRectangle(Pens.White,x,y,217,105);
            }
            int expected=offset<0?offset:0;
            if(StorageScan.GridOffset(partial,218,275,1179)!=expected)
                throw new Exception("Weapon grid alignment or ambiguity");
        }
        Console.WriteLine("PASS incomplete grid, weapon offset and ambiguous rims");
        return 0;
    }
}
