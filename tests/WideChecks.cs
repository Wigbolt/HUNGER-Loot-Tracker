// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

partial class Loot
{
    static void CheckWidePairs()
    {
        foreach(var names in new[]{("Longboy","Volcan"),("Club","Spear")}) {
            var target=TestItem(names.Item1,1,1).item;
            var similar=TestItem(names.Item2,1,1).item;
            foreach(var v in similar.variants)
                if(WidePair(v,target,similar)!=null || WidePair(v,similar,target)!=null)
                    throw new Exception("False match for "+similar.name);
            if(WidePair(new float[400],target,similar)!=null)throw new Exception("Blank slot accepted");
            var sample=(float[])target.variants[0].Clone();
            for(int row=14;row<20;row++)for(int col=0;col<11;col++)sample[row*20+col]=.25f;
            if(WidePair(sample,similar,target)!=target)throw new Exception("Price changed "+target.name);
        }
        Console.WriteLine("PASS wide price overlays and similar icon rejection");
    }

    // Local 20:51:11 clip. ffmpeg -ss 20 -i INPUT -t 30 -vf fps=12,crop=800:500:160:310 -pix_fmt bgra -f rawvideo clip.raw
    public static int CheckWideClip(string path)
    {
        Init();
        using var file=File.OpenRead(path);
        using var frame=CreateCapture();
        var memory=new ContainerMemory();
        var prior=new List<TagPrice>();
        int club=0,longboy=0;
        for(int i=0;i<360;i++) {
            for(int y=310;y<810;y++)
                file.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560+160,800)));
            // Recreate the feedback loop, including prices absent from the source recording.
            using(var g=Graphics.FromImage(frame))
                foreach(var t in prior)if(t.width==218)
                    PriceLayer.ItemBar(g,new Rectangle(t.x+4,t.y+76,116,25),t.price,false,false,18);
            CachePixels(frame);
            var tags=Inspect(frame,prior);
            prior=memory.Confirm(frame,tags,scrollRow,i*1000L/12);
            cachedFrame=null;
            bool open=i>=25 && i<=328 || i>=344 && i<=348;
            if(open) {
                if(!prior.Exists(t=>t.x==451 && t.y==421 && t.product.name=="Longboy"))
                    throw new Exception("Longboy missing at "+i);
                longboy++;
                if(i>=158 && i!=310) {
                    if(!prior.Exists(t=>t.x==(i<310?227:675) && t.y==(i<310?645:533) && t.product.name=="Club"))
                        throw new Exception("Club missing at "+i);
                    club++;
                }
            }
            if(i>=310 && prior.Exists(t=>t.x==227 && t.y==645 && t.product.name=="Club"))
                throw new Exception("Stale price after compaction");
            if((i>=329 && i<=342 || i>=350) && prior.Count>0)throw new Exception("Stale panel at "+i);
        }
        Console.WriteLine($"PASS wide clip, Club {club}, Longboy {longboy}, no stale panels");
        return 0;
    }
}
