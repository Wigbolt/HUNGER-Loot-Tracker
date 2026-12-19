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

    static void CheckInlineCorners()
    {
        using var tile=new Bitmap(106,106);
        using var g=Graphics.FromImage(tile);
        void Mark(int x,int y){
            g.FillRectangle(Brushes.White,x,y,5,4);
        }
        Mark(8,8);
        Mark(92,12);
        Mark(92,91);
        Mark(12,91);
        if(!EmptyCorners(tile,0,0,106))throw new Exception("Missing empty slot");
        // Recreate a lower-left price digit plus the two right-hand marks.
        g.DrawLine(Pens.Gray,5,77,68,77);
        g.DrawLine(Pens.Gray,5,99,68,99);
        if(!EmptyCorners(tile,0,0,106))throw new Exception("Price alone kept a removed stack");
        for(int x=27;x<=69;x+=9)g.FillRectangle(Brushes.Silver,x,25,4,43);
        if(EmptyCorners(tile,0,0,106))throw new Exception("Price obscured a textured stack");
        g.DrawLine(Pens.Gold,5,76,68,76);
        g.DrawLine(Pens.Gold,5,100,68,100);
        if(EmptyCorners(tile,0,0,106))throw new Exception("Hovered price obscured a stack");
        g.FillRectangle(Brushes.Black,20,20,60,55);
        Mark(12,12);
        if(!EmptyCorners(tile,0,0,106))throw new Exception("Cleared slot retained an item");
        Console.WriteLine("PASS inline price overlap, removal and empty marks");
    }

    static void CheckContainerMemory()
    {
        CheckInlineCorners();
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
        // Scrollable player loot only. The same stack can be the sole revealed item.
        var stack=Tag(216,432,b,4);
        stack.detail=new short[320];
        Array.Fill(stack.detail,(short)18);
        TagPrice Moved(int x,int y,int qty=4){
            var t=Tag(x,y,b,qty);
            t.detail=stack.detail;
            return t;
        }
        int AfterMove(int top,TagPrice current,bool pressed=false,int delay=80){
            memory.Clear();
            Count(2500,320,stack);
            var prior=memory.Confirm(frame,new(){stack},320,2580);
            return memory.Confirm(frame,new(){current},top,2580+delay,pressed,prior).Count;
        }
        var changed=Moved(216,492);
        changed.detail=new short[320];
        if(AfterMove(380,changed)!=0 || AfterMove(380,Moved(216,492))!=1 || AfterMove(380,Moved(216,492,3))!=0 ||
           AfterMove(380,Moved(216,492),true)!=0 || AfterMove(380,Moved(216,492),delay:240)!=0 ||
           AfterMove(380,Moved(328,492))!=0 || AfterMove(320,Moved(776,320))!=1 ||
           AfterMove(320,Moved(552,320))!=0 || AfterMove(0,Moved(776,320))!=0)
            throw new Exception("Player confirmation crossed a quantity, column, click, timeout or panel boundary");
        // Simulate an icon travelling with the grid and two missing catalog reads.
        var weapon=Tag(216,320,TestItem("Spear",1,1).item);
        weapon.width=218;
        using(var g=Graphics.FromImage(frame))
            for(int y=340;y<399;y+=6)g.FillRectangle(Brushes.White,240,y,176,3);
        weapon.detail=IconDetail(frame,216,320,218);
        void Seed(){
            memory.Clear();
            memory.ForDisplay(frame,new(){weapon},new(){weapon},320,1000,false);
            memory.Misses.Clear();
            memory.Misses.Add(new Rectangle(216,326,218,106));
        }
        int Paint(int time,bool pressed=false,int top=326,TagPrice replacement=null){
            var raw=new List<TagPrice>();
            if(replacement!=null)raw.Add(replacement);
            var stable=new List<TagPrice>();
            var labels=memory.ForDisplay(frame,raw,stable,top,time,pressed);
            if(stable.Count!=0 || labels.Exists(t=>t.y!=326 || !t.held))throw new Exception("Display leaked into tracking");
            return labels.Count;
        }
        Seed();
        if(Paint(1080)!=1 || Paint(1160)!=1 || Paint(1201)!=0)throw new Exception("Player label timeout");
        Seed();
        if(Paint(1080,true)!=0 || Paint(1160)!=0)throw new Exception("Click retained label");
        Seed();
        if(Paint(1080,top:0)!=0 || Paint(1160)!=0)throw new Exception("Container inherited label");
        Seed();
        if(Paint(1080,replacement:Tag(216,326,b))!=0 || Paint(1160)!=0)throw new Exception("Replacement retained label");
        Seed();
        var changedQty=Tag(216,326,weapon.product,2);
        changedQty.width=218;
        if(Paint(1080,replacement:changedQty)!=0)throw new Exception("Quantity retained label");
        Seed();
        using(var g=Graphics.FromImage(frame))g.Clear(Color.Black);
        if(Paint(1080)!=0)throw new Exception("Vanished icon retained price");
        Console.WriteLine("PASS player display timeout, movement, click, replacement and removal");
        Console.WriteLine("PASS player scroll and pickup isolation");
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
        var recognized=new List<TagPrice>();
        int movingPainted=0,blankPainted=0,conflicts=0;
        int[] blank=new int[3],labels=new int[3];
        while(stream.Position<stream.Length) {
            for(int y=240;y<920;y++)
                stream.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560,960)));
            CachePixels(frame);
            var current=Inspect(frame,shown,misses:memory.Misses);
            shown=memory.Confirm(frame,current,scrollRow,frames++*1000L/12,displayed:scrollRow>0?shown:null);
            bool sarlat=Path.GetFileName(path)=="sarlat-134.raw";
            Point? pointer=sarlat?(frames-1) switch{
                673=>new Point(297,613),716=>new Point(399,496),_=>null
            }:null;
            var rendered=memory.ForDisplay(frame,current,shown,scrollRow,(frames-1)*1000L/12,false,pointer);
            // RC134, 15.59.50.01, first 65 seconds with the crop documented above.
            if(sarlat){
                int index=frames-1;
                void Expect(int x,int y,string name,int quantity){
                    if(!rendered.Exists(t=>t.x==x && t.y==y && t.qty==quantity && t.product.name==name && !t.behindTooltip))
                        throw new Exception($"Missing {name} x{quantity} at frame {index}");
                }
                if(index is >=88 and <=118)Expect(440,319,"Cloth Armour Plate",5);
                if(index is >=237 and <=251)Expect(664,431,"Leather Armour Plate",5);
                if(index is >=520 and <=526){
                    Expect(328,431,"Crude Bloodbag",1);
                    Expect(440,431,"Crude Ammunition",30);
                    Expect(552,431,"Journeyman Tongs",1);
                    Expect(664,431,"Old Gunpowder",22);
                }
                if(index is >=669 and <=678)Expect(216,543,"Shambler Hand",1);
                if(index is >=710 and <=719)Expect(328,431,"Crude Ammunition",30);
                if(index==670){
                    var ammo=shown.Find(t=>t.product.name=="Crude Ammunition");
                    var before=new TagPrice{x=ammo.x,y=ammo.y,width=106,product=ammo.product,qty=29,
                        detail=ammo.detail,hasCounter=true};
                    var test=new ContainerMemory();
                    test.ForDisplay(frame,new(){before},new(){before},scrollRow,1000,false);
                    var corrected=test.ForDisplay(frame,new(){ammo},new(),scrollRow,1080,false);
                    if(corrected.Count!=1 || corrected[0].qty!=30)throw new Exception("Stale stack count");
                }
                if(index is 226 or 227 && !shown.Exists(t=>t.product.name=="Basic Ampoule" && t.qty==4))
                    throw new Exception("Single exposed stack lost while scrolling");
                if(index is >=417 and <=421 && (scrollRow!=319 || !shown.Exists(t=>t.product.name=="Brown Betty" && t.y==319)))
                    throw new Exception("Tooltip displaced player weapon");
                if(index is 293 or 752 && shown.Count<4)throw new Exception("Pickup lost adjacent prices");
            }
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
                foreach(int n in new[]{exact,nearest,rendered.Count}) {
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
                var reread=Inspect(frame,recognized,misses:feedback.Misses);
                recognized=feedback.Confirm(frame,reread,scrollRow,(frames-1)*1000L/12,displayed:scrollRow>0?recognized:null);
                painted=feedback.ForDisplay(frame,reread,recognized,scrollRow,(frames-1)*1000L/12,false);
                if(Path.GetFileName(path)=="sarlat-134.raw" && frames-1 is >=510 and <=512 &&
                    !painted.Exists(t=>t.x==216 && t.y==scrollRow && t.product.name=="Gristle Wax" && t.qty==4))
                    throw new Exception("Lost moving stack under price bar");
                foreach(var t in painted)
                    if(current.Exists(p=>p.x==t.x && p.y==t.y && p.width==t.width && p.qty>0 && t.qty>0 &&
                       (t.product.name!=p.product.name || t.qty!=p.qty)))conflicts++;
                if(inMotion) {
                    movingPainted+=painted.Count;
                    if(painted.Count==0)blankPainted++;
                }
                cachedFrame=null;
            } else { feedback.Clear(); painted.Clear(); recognized.Clear(); }
        }
        Console.WriteLine($"{frames} frames, {moving} moving, exact/nearest/consensus blanks {string.Join("/",blank)}, labels {string.Join("/",labels)}, restored stationary {extra}");
        Console.WriteLine($"With overlay feedback {blankPainted} blank moving frames, {movingPainted} labels, {conflicts} conflicting readings");
        if(Path.GetFileName(path)=="sarlat-134.raw" && (frames!=780 || moving==0 || blankPainted>0 || blank[2]>0))
            throw new Exception("Sarlat scroll price dropout");
        if(conflicts!=0 || (moving>10 && blankPainted*2>=moving))
            throw new Exception("Unstable prices with delayed overlay");
        if(blank[2]>blank[0] || labels[2]<labels[0])throw new Exception("Lost moving labels");
        return 0;
    }
}
