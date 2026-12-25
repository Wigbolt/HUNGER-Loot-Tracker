// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

partial class Loot {
    public static unsafe int CheckContinuity(string root){
        Init();
        using var app=new Loot();
        int failures=0;
        // Six staggered 10 Hz scans through each 60 fps recording segment.
        // Each run has its own first observation and never sees the other phases.
        foreach(var (file,name,count) in new[]{
            ("Purse","Miser's Purse",1),("Opium","Opium",5),("Nacre","Nacre Button",2),
            ("Key","Undercroft Key",1),("Apple","Jellied Apple",2),("Pin","Polished Firing Pin",11)
        })
        for(int phase=0;phase<6;phase++){
            app.ForgetTitle();
            var bytes=new byte[720*216*4];
            using var stream=File.OpenRead(Path.Combine(root,file+"60.raw"));
            stream.Position=phase*bytes.Length;
            var slot=new Rectangle(107,499,106,106);
            var p=new Point(160,552);
            int i=0,exact=0,breaks=0,stamp=-100;
            Entry last=null;
            Rectangle locked=Rectangle.Empty;
            fixed(byte* ptr=bytes)
            using(var frame=new Bitmap(720,216,720*4,PixelFormat.Format32bppArgb,(IntPtr)ptr)){
                while(stream.Position<stream.Length){
                    stream.ReadExactly(bytes);
                    stream.Position+=5*bytes.Length;
                    using var tile=frame.Clone(new Rectangle(1,0,110,216),frame.PixelFormat);
                    using var line=frame.Clone(new Rectangle(137,107,582,38),frame.PixelFormat);
                    var ink=TitleInk(line);
                    if(i-stamp>9)last=null;
                    Entry e;
                    if(file=="Key"){
                        var r=new Rectangle(slot.X,slot.Y,218,106);
                        using var pair=frame.Clone(new Rectangle(1,52,222,110),frame.PixelFormat);
                        e=app.ResolveHubHover(pair,slot,2,2,HubItem(pair,r,-1,p,last),last,_=>ink);
                    }else e=StashRead(tile,StashCrop(p,106),p,last,app,_=>ink);
                    app.titleWork?.GetAwaiter().GetResult();
                    if(e!=last)stamp=i;
                    if(e?.item.name==name && e.count==count){
                        if(locked.IsEmpty)locked=e.bounds;
                        if(locked!=e.bounds)throw new Exception("Jitter "+file);
                        exact++;
                    }else if(!locked.IsEmpty && ink!=null)breaks++;
                    i++;last=e;
                }
            }
            Console.WriteLine($"{file} {phase} {exact}/{i} interruptions={breaks}");
            if(i==0 || exact<i-3 || breaks>0)failures++;
        }
        using var shot=new Bitmap(Path.Combine(root,"Undercroft.png"));
        using var other=new Bitmap(Path.Combine(root,"Jacques.png"));
        var target=new Rectangle(107,224,106,106);
        var cursor=new Point(160,277);
        var pairRegion=HubRegion(true,cursor,out int gear);
        using var pairShot=shot.Clone(Rectangle.Inflate(pairRegion,2,2),shot.PixelFormat);
        using var under=shot.Clone(TitleRegion(target),shot.PixelFormat);
        using var jacques=other.Clone(TitleRegion(new Rectangle(627,387,106,106)),other.PixelFormat);
        Entry Read(Bitmap line){
            var raw=HubItem(pairShot,pairRegion,gear,cursor);
            return app.ResolveHubHover(pairShot,target,2,2,raw,null,_=>line==null?null:TitleInk(line));
        }
        Read(under);
        app.titleWork?.GetAwaiter().GetResult();
        var key=Read(under);
        if(key?.item.name!="Undercroft Key" || key.count!=1 || key.item.price!=8335)
            throw new Exception("Undercroft screenshot "+key?.item.name);
        if(Read(null)?.item==key.item || Read(jacques)?.item==key.item)
            throw new Exception("Carried a specific key into a different title");
        using var blank=new Bitmap(222,110);
        if(app.ResolveHubHover(blank,target,2,2,null,key,_=>TitleInk(under))!=null)
            throw new Exception("Old price on empty slot");
        Console.WriteLine("PASS Undercroft screenshot, changed title and empty slot");
        return failures==0?0:1;
    }
}
