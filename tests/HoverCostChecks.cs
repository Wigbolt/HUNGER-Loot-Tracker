// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;

partial class Loot {
    // Feed the same native slot pixels to both small capture paths, without a live game.
    public static int HoverCost(string file){
        FixtureInput.GuardBenchmark();
        Init();
        using var source=new Bitmap(file);
        int origin=(source.Width-2560)/2;
        int width=StashWidth(source,50+origin,201);
        if(width==0 || source.Height!=1440 || origin<0)throw new ArgumentException("Expected 1440p stash at the top");
        using var stash=new Bitmap(222,216);
        using var hub=new Bitmap(222,110);
        Console.WriteLine("stage,pass,x,y,ms,bytes,result");
        foreach(bool storage in new[]{true,false}){
            var tile=storage?stash:hub;
            int matches=0;
            for(int pass=0;pass<=3;pass++)
            for(int y=275;y<=1171;y+=112)
            for(int x=67;x<1181;x+=width+6){
                var cursor=new Point(x+53,y+53);
                int left=67+(x-67)/224*224;
                var region=new Rectangle(left,y,218,106);
                var crop=storage?StashCrop(cursor,width):Rectangle.Inflate(region,2,2);
                using(var g=Graphics.FromImage(tile))
                    g.DrawImage(source,new Rectangle(0,0,crop.Width,crop.Height),
                        new Rectangle(crop.X+origin,crop.Y,crop.Width,crop.Height),GraphicsUnit.Pixel);
                long before=GC.GetAllocatedBytesForCurrentThread();
                long tick=Stopwatch.GetTimestamp();
                Entry hit;
                if(storage)hit=StashRead(tile,crop,cursor);
                else using(new HoverPixels(tile))hit=HubItem(tile,region,-1,cursor);
                double ms=Stopwatch.GetElapsedTime(tick).TotalMilliseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                if(pass==0){
                    using(new HoverPixels(tile))
                    using(new HoverPixels(storage?hub:stash)){
                        foreach(var b in new[]{hub,stash})
                        for(int i=0;i<100;i++){
                            int u=i*13%b.Width,v=i*23%b.Height;
                            if(Pixel(b,u,v)!=b.GetPixel(u,v).ToArgb())throw new Exception("Stale hover sample");
                        }
                    }
                    tile.SetPixel(0,0,Color.Red);
                    if(Pixel(tile,0,0)!=Color.Red.ToArgb())throw new Exception("Hover scope leaked");
                    continue;
                }
                if(hit!=null)matches++;
                string result=hit==null?"-":$"{hit.item.name}|{hit.count}|{hit.bounds}";
                Console.WriteLine(FormattableString.Invariant($"{(storage?"stash":"hub")},{pass},{x},{y},{ms:F6},{bytes},\"{result}\""));
            }
            if(matches==0)throw new Exception("No hover matches");
        }
        return 0;
    }
}
