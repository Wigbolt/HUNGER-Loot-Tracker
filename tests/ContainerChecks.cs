// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

partial class Loot
{
    // RC90 recording from 18.31.04.08, -ss 138 -t 19 -vf fps=12,crop=1006:780:0:170 -pix_fmt bgra -f rawvideo
    public static int CheckPlayerClip(string path){
        Init();
        using var stream=File.OpenRead(path);
        using var frame=CreateCapture();
        using var layer=new PriceLayer();
        var memory=new ContainerMemory();
        int i=0,correct=0,covered=0,partial=0;
        long prev=-1;
        while(stream.Position<stream.Length){
            for(int y=170;y<950;y++)
                stream.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560,1006)));
            CachePixels(frame);
            long now=1000+i*1000L/12;
            // Approximate pointer positions from the recorded hover intervals.
            var cursor=i switch {
                >=6 and <=20=>new Point(633,583),
                >=45 and <=71 or >=88 and <=99 or >=142 and <=167=>new Point(425,486),
                >=81 and <=87=>new Point(524,583),
                >=100 and <=121=>new Point(527,603),
                _=>Point.Empty
            };
            var tags=Inspect(frame,layer.shown,cursor:cursor);
            bool kept=layer.KeepView(frame,tags,cursor,false,now);
            if(!kept)
                layer.shown=memory.Confirm(frame,tags,scrollRow,now,false,
                    gridDepth>0 && hiddenCount==0 && unknownCount==0 ? layer.shown : null);
            long value=0;
            foreach(var t in layer.shown)if(t.qty>0)value+=t.price;
            if(value!=prev)Console.WriteLine($"{i} {value}");
            // Four warmup frames, then coins, tassels and gruel are taken in order.
            if(i>=4){
                if(value==(i<41?505:i<168?492:i<187?411:378))correct++;
                if(!kept && (unknownCount>0 || hiddenCount>0))partial++;
                if(i>=49 && i<=70 && !layer.shown.Exists(t=>t.y==421 && t.x>445 && !t.behindTooltip))covered++;
            }
            prev=value;
            cachedFrame=null;
            i++;
        }
        Console.WriteLine($"Player {correct}/{i-4} correct, {covered}/22 clear, {partial} partial");
        if(i!=228 || correct!=224 || covered!=22)throw new Exception("Player hover or pickup regression");
        return 0;
    }

    static void CheckContainerMemory()
    {
        using var frame=new Bitmap(2560,1440);
        var memory=new ContainerMemory();
        var a=TestItem("Thin Gruel",1,1).item;
        var b=TestItem("Hornbeam",2,1).item;
        TagPrice Tag(int x,int y,Product item,int qty=1)=>new(){x=x,y=y,product=item,qty=qty,width=106};
        int Count(int time,int top,params TagPrice[] tags)=>memory.Confirm(frame,new(tags),top,time).Count;
        var one=Tag(227,421,a);
        var oldGrid=new List<TagPrice>{one,Tag(339,421,b),Tag(451,421,a),Tag(563,421,b)};
        var shifted=new List<TagPrice>{one,Tag(339,421,a),Tag(451,421,b)};
        memory.Confirm(frame,oldGrid,0,10);
        if(memory.Confirm(frame,shifted,0,90,false,oldGrid).Count!=3)
            throw new Exception("Verified player grid did not compact");
        memory.Clear();
        memory.Confirm(frame,oldGrid,0,10);
        shifted[2].qty=2;
        if(memory.Confirm(frame,shifted,0,90,false,oldGrid).Count!=1)
            throw new Exception("Changed quantity bypassed player confirmation");
        memory.Clear();
        var two=Tag(339,421,b,3);
        if(Count(0,0,one,two)!=0 || Count(80,0,one,two)!=2 || Count(160,0,two)!=1 ||
           Count(240,0,one,two)!=2)throw new Exception("Recovery after a missed read");
        if(Count(320,0,Tag(227,421,b),Tag(339,421,b,2))!=0 || Count(400,0,one,two)!=0)
            throw new Exception("Reused replacement or split stack");
        if(Count(480,0,one,two)!=2 || Count(560,0)!=0 || Count(1040,0,one,two)!=0)
            throw new Exception("Stale after timeout");
        memory.Clear();
        if(Count(1120,0,one,two)!=0)throw new Exception("Previous panel leaked");
        Count(1200,0,one,two);
        memory.Confirm(frame,new(),0,1250,true);
        if(Count(1300,0,one,two)!=0)throw new Exception("Remembered after click");
        var first=Tag(216,335,a);
        var second=Tag(328,447,b,3);
        if(Count(1400,335,first,second)!=0 || Count(1480,415,Tag(216,415,a),Tag(328,527,b,3))!=2 ||
           Count(1560,375,Tag(216,375,b),Tag(328,487,b,3))!=0)
            throw new Exception("Unverified motion or replacement");
        memory.Clear();
        Count(1700,320,Tag(216,432,a),Tag(328,544,b));
        if(Count(1780,415,Tag(216,415,a),Tag(328,527,b))!=2)
            throw new Exception("Row wrap lost matching items");
        memory.Clear();
        if(Count(1800,0,Tag(227,421,AverageKey()))!=0 ||
           Count(1880,0,Tag(227,421,AverageKey()))!=1 || !memory.SingleRepeated ||
           Count(1960,0)!=0 || Count(2040,0,Tag(227,421,AverageKey()))!=1 || memory.SingleRepeated)
            throw new Exception("Recovered label must not count as a pickup");
        memory.Clear();
        Count(2100,320,Tag(216,432,a),Tag(328,544,b));
        if(Count(2180,370,Tag(216,370,a),Tag(328,482,b),Tag(216,482,a),Tag(328,594,b))!=0)
            throw new Exception("Ambiguous motion");
        memory.Clear();
        Count(2200,320,Tag(216,432,a),Tag(328,544,b));
        if(Count(2280,370,Tag(216,370,a),Tag(328,482,b),Tag(440,482,b))!=2)
            throw new Exception("Unconfirmed third item inherited a price");
        Console.WriteLine("PASS container memory, movement, row wrap, expiry and replacement");
    }

    // Local fixtures: ffmpeg -ss START -i INPUT -t LENGTH -vf fps=12,crop=960:680:0:240 -pix_fmt bgra -f rawvideo clip.raw
    public static int CheckScrollClip(string path)
    {
        Init();
        using var stream=File.OpenRead(path);
        using var frame=CreateCapture();
        var memory=new ContainerMemory();
        var last=new List<TagPrice>();
        var shown=new List<TagPrice>();
        int frames=0,previous=0,moving=0,extra=0;
        var feedback=new ContainerMemory();
        var painted=new List<TagPrice>();
        int movingPainted=0,blankPainted=0,conflicts=0;
        int[] blank=new int[3],labels=new int[3];
        while(stream.Position<stream.Length) {
            for(int y=240;y<920;y++)
                stream.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560,960)));
            CachePixels(frame);
            var current=Inspect(frame,shown);
            shown=memory.Confirm(frame,current,scrollRow,frames++*1000L/12);
            bool inMotion=scrollRow>0 && previous>0 && scrollRow!=previous && current.Count>0;
            if(inMotion) {
                moving++;
                int exact=0,nearest=0;
                foreach(var t in current) {
                    if(last.Exists(p=>p.id==t.id))exact++;
                    if(last.Exists(p=>p.x==t.x && p.width==t.width && p.product==t.product &&
                       p.qty==t.qty && Math.Abs(p.y-t.y)<=56))nearest++;
                }
                int j=0;
                foreach(int n in new[]{exact,nearest,shown.Count}) {
                    if(n==0)blank[j]++;
                    labels[j++]+=n;
                }
            } else if(scrollRow==0)
                foreach(var t in shown)if(!last.Exists(p=>p.id==t.id))extra++;
            if(shown.Exists(t=>!current.Contains(t)))throw new Exception("Stale slot");
            previous=scrollRow;
            last=current;
            cachedFrame=null;
            // Simulate one scan of display lag on top of the original recording.
            if(previous>0) {
                using(var g=Graphics.FromImage(frame))
                    foreach(var t in painted)
                        PriceLayer.ItemBar(g,new Rectangle(t.x+4,t.y+76,t.width==218?116:66,25),
                            t.price,t.product.name==KeyLabel,t.qty<0,18);
                CachePixels(frame);
                var reread=Inspect(frame,painted);
                painted=feedback.Confirm(frame,reread,scrollRow,(frames-1)*1000L/12);
                foreach(var t in painted)
                    if(current.Exists(p=>p.x==t.x && p.y==t.y && p.width==t.width && p.qty>0 && t.qty>0 &&
                       (t.product.name!=p.product.name || t.qty!=p.qty)))conflicts++;
                if(inMotion) {
                    movingPainted+=painted.Count;
                    if(painted.Count==0)blankPainted++;
                }
                cachedFrame=null;
            } else { feedback.Clear(); painted.Clear(); }
        }
        Console.WriteLine($"{frames} frames, {moving} moving, exact/nearest/consensus blanks {string.Join("/",blank)}, labels {string.Join("/",labels)}, restored stationary {extra}");
        Console.WriteLine($"With overlay feedback {blankPainted} blank moving frames, {movingPainted} labels, {conflicts} conflicting readings");
        if(conflicts!=0 || (moving>10 && blankPainted*2>=moving))
            throw new Exception("Unstable prices with delayed overlay");
        if(blank[2]>blank[0] || labels[2]<labels[0])throw new Exception("Lost moving labels");
        return 0;
    }
}
