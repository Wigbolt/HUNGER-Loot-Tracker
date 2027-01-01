// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;

// RaidChecks --storage-boundary Universal-03/stash.png [12.23/f001.bmp]
partial class Loot {
    internal static int CheckStorageBoundary(string[] files){
        FixtureInput.GuardBenchmark();
        Init();LoadDigits();
        using var raw=new Bitmap(files[0]);
        using var high=files.Length==2?new Bitmap(files[1]):null;
        if(high!=null && high.Size!=new Size(2560,1440))throw new Exception("Different reference");
        if(raw.Size!=new Size(2560,720))throw new Exception("Different source");
        scale=DisplayScale(raw.Size);viewLeft=ViewLeft(raw.Size,scale);
        var bounds=PhysicalBounds(NativeStash,scale,new(viewLeft,0));
        using var sample=raw.Clone(bounds,PixelFormat.Format32bppRgb);
        using var native=new Bitmap(NativeStash.Width,NativeStash.Height);
        using(var g=Graphics.FromImage(native))
            Resample(g,sample,new RectangleF(0,0,bounds.Width/scale,bounds.Height/scale));
        int failures=0,cases=0;
        foreach(Size display in new[]{raw.Size,new Size(5120,1440),new Size(1920,1080),new Size(2304,1440),new Size(1680,1050)}){
            if(display!=raw.Size && high==null)continue;
            scale=DisplayScale(display);viewLeft=ViewLeft(display,scale);
            int height=StorageViewport(display),edge=275+height;
            int row=height/112,start=275+row*112,limit=start+106-edge;
            using var page=new Bitmap(1210,edge+1){Tag=scale==1?null:display};
            DrawBoundaryHeader(page);
            var scan=new StorageScan();
            foreach(int scroll in new[]{limit+14,limit+7,limit+1,limit,limit-1,limit-2,limit-42,row*112-1,row*112,row*112+1}){
                cases++;
                int target=start-scroll;
                bool visible=target>=275 && target+106<=edge;
                double length=(height-6d)*(height+32)/(22*112);
                int top=278+(int)Math.Round((height-6-length)*scroll/(22*112-height));
                using(var g=Graphics.FromImage(page)){
                    g.FillRectangle(Brushes.Black,0,250,1210,page.Height-250);
                    g.FillRectangle(Brushes.White,1198,top,3,(int)Math.Round(length));
                    g.SetClip(new Rectangle(0,275,1190,height));
                    for(int r=0;r<22;r++){
                        int y=275+r*112-scroll;
                        if(y+105<275 || y>=edge)continue;
                        if(r==row){
                            g.DrawImage(display==raw.Size?native:high,new Rectangle(67,y,1114,106),67,723,1114,106,GraphicsUnit.Pixel);
                            // The other recording has the seven-round stack one row lower.
                            if(display!=raw.Size)g.DrawImage(high,new Rectangle(291,y,106,106),291,835,106,106,GraphicsUnit.Pixel);
                        }
                        else for(int j=0;j<10;j++)g.DrawRectangle(Pens.White,67+j*112,y,105,105);
                    }
                }
                var view=scan.Analyze(page,false);
                if(view==null)throw new Exception($"Missing page {scroll} {scan.Blocked}");
                int read=0,hover=0,wrong=0;
                if(!StashCrop(new Point(120,edge),106,TallHud(display),height).IsEmpty ||
                    !StashCrop(new Point(173,edge-1),106,TallHud(display),height).IsEmpty ||
                    StashCrop(new Point(120,edge-1),106,TallHud(display),height).IsEmpty)wrong++;
                for(int j=0;j<10;j++){
                    int x=67+112*j,n=j==2?7:20,id=row*10+j+1;
                    if(view.Read.TryGetValue(id,out var stock)){
                        if(stock.Name=="Heavy Ammunition" && stock.Units==n)read++;
                        else wrong++;
                    }
                    var p=new Point(x+53,target+53);
                    var crop=StashCrop(p,106,TallHud(display),height);
                    if(crop.IsEmpty)continue;
                    using var tile=new Bitmap(222,216){Tag=page.Tag};
                    using(var g=Graphics.FromImage(tile))g.DrawImageUnscaled(page,-crop.X,-crop.Y);
                    var item=StashRead(tile,crop,p);
                    if(item!=null){
                        if(item.item.name=="Heavy Ammunition" && item.count==n && item.bounds.Left==x && Math.Abs(item.bounds.Top-target)<=1)hover++;
                        else wrong++;
                    }
                }
                if(scroll==limit){
                    using var clipped=page.Clone(new Rectangle(0,0,page.Width,edge),PixelFormat.Format32bppArgb);
                    clipped.Tag=page.Tag;
                    var cut=scan.Analyze(clipped,false);
                    if(cut==null || cut.Read.Count!=0 || cut.Unread.Count!=0)wrong++;
                }
                bool pass=view.Unread.Count==0 && wrong==0 && view.Read.Count==read && read==(visible?10:0) && hover==read;
                if(!pass)failures++;
                Console.WriteLine($"{(pass?"PASS":"FAIL")} {display.Width}x{display.Height} scroll={scroll} target={target} full={visible} read={read} hover={hover} wrong={wrong}");
            }
        }
        Console.WriteLine($"summary {cases-failures}/{cases}");
        return failures==0?0:1;
    }
    static void DrawBoundaryHeader(Bitmap page){
        using(var g=Graphics.FromImage(page)){
            g.Clear(Color.White);
            g.FillRectangle(Brushes.Black,96,200,20,45);
            g.FillRectangle(Brushes.Gray,118,200,44,45);
        }
        void Glyph(int x,params int[] columns){
            for(int i=0;i<columns.Length;i++)
                for(int j=0;j<16;j++)
                    if((columns[i]&(1<<j))!=0)page.SetPixel(x+i,216+j,Color.Black);
        }
        Glyph(1053,32796,49182,64515,56835,51139,50175,49278);
        Glyph(1063,3,3,65535,65535);
        Glyph(1071,8184,16380,49155,49155,49155,32766,4080);
        Glyph(1098,32796,57374,63495,56835,51139,49663,49278);
        Glyph(1108,3,3,65535,65535);
        Glyph(1116,16384,49272,49279,49251,28900,32707,8067);
        for(int y=0;y<16;y++)page.SetPixel(1091-(y+2)*10/22,216+y,Color.Black);
        if(StorageBadge.Read(page)!=(210,215))throw new Exception("Badge");
    }
}
