// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;

partial class Loot
{
    // A rendered pointer, unlike a cursor position alone, hides stack digits and edges.
    static void StressPointer(Graphics g,Point at,int height)
    {
        var path=new[]{new Point(0,0),new Point(0,23),new Point(6,18),new Point(11,30),
            new Point(16,28),new Point(11,16),new Point(20,16)};
        for(int i=0;i<path.Length;i++)
            path[i]=new Point(at.X+height*path[i].X/30,at.Y+height*path[i].Y/30);
        g.FillPolygon(Brushes.White,path);
        g.DrawPolygon(Pens.Black,path);
    }

    static int CheckTooltipMemory()
    {
        using(var frame=new Bitmap(1100,1200)) {
            var a=new TagPrice {x=395,y=533,width=106,qty=2,product=TestItem("Flour",1,2).item};
            var b=new TagPrice {x=507,y=533,width=106,qty=3,product=TestItem("Bronze Key",1,3).item};
            var c=new TagPrice {x=619,y=533,width=106,qty=1,product=TestItem("Basic Ampoule",1,1).item};
            var prior=new List<TagPrice>{a,b,c};
            var occupied=new List<Rectangle>{new Rectangle(a.x,a.y,106,106)};
            var visible=new List<TagPrice>{a};
            using(var g=Graphics.FromImage(frame)) {
                g.Clear(Color.Black);
                g.DrawLine(Pens.Gold,396,533,396,638);
                RestoreTooltipSlots(frame,prior,visible,occupied);
                if(visible.Count!=1) throw new Exception("Invented tooltip from rim alone");
                g.DrawLine(Pens.Gray,507,521,900,521);
            }
            RestoreTooltipSlots(frame,null,visible,occupied);
            if(visible.Count!=1) throw new Exception("Recovered prices after reset");
            RestoreTooltipSlots(frame,prior,visible,occupied);
            if(visible.Count!=3 || !b.behindTooltip || !c.held) throw new Exception("Missing covered prices");
            visible=new List<TagPrice>{a};
            occupied.Add(new Rectangle(b.x,b.y,106,106));
            c.panelOffset=80;
            RestoreTooltipSlots(frame,prior,visible,occupied);
            if(visible.Count!=1) throw new Exception("Resurrected cleared slot or changed layout");
            using(var g=Graphics.FromImage(frame)) g.Clear(Color.Black);
            c.panelOffset=0;
            RestoreTooltipSlots(frame,prior,visible,occupied);
            if(visible.Count!=2 || c.behindTooltip) throw new Exception("Missing fade transition");
            visible=new List<TagPrice>{a};
            RestoreTooltipSlots(frame,prior,visible,occupied);
            if(visible.Count!=1) throw new Exception("Tooltip survived fade");
            using(var g=Graphics.FromImage(frame)) {
                g.DrawLine(Pens.White,540,560,680,560);
                g.DrawLine(Pens.White,540,596,680,596);
            }
            if(ItemTooltip(frame,a,null) || !ItemTooltip(frame,a,new Point(445,590)))
                throw new Exception("Faded tooltip must require a pointed source");
            return 7;
        }
    }

    static int CheckContainerContinuity()
    {
        int cases=0;
        using(var reader=new BinaryReader(Resource("finds")))
        using(var frame=new Bitmap(1100,1200)) {
            const int x=507,y=533;
            var point=new Point(x+83,y+75);
            var prior=new List<TagPrice>();
            foreach(string name in new[]{"Flour","Basic Ampoule","Bronze Key"}) {
                reader.BaseStream.Position=findOffsets.Value[name];
                using(var bytes=new MemoryStream(reader.ReadBytes(reader.ReadInt32())))
                using(var icon=new Bitmap(bytes))
                using(var g=Graphics.FromImage(frame)) {
                    g.Clear(Color.Black);
                    g.DrawImage(icon,x,y,106,106);
                    g.DrawRectangle(Pens.White,x,y,105,105);
                    g.FillRectangle(Brushes.Black,x+74,y+77,26,23);
                }
                foreach(var p in glyphs[3]) frame.SetPixel(x+86+p.X,y+81+p.Y,Color.White);
                prior=Inspect(frame,prior,null,point);
                if(prior.Count!=1 || prior[0].product.name!=name || prior[0].qty!=3)
                    throw new Exception("Stale container item "+name+" "+trace);
                string id=prior[0].id;
                using(var g=Graphics.FromImage(frame)) g.FillRectangle(Brushes.White,point.X,point.Y,15,28);
                for(int i=0;i<8;i++) {
                    prior=Inspect(frame,prior,null,point);
                    if(prior.Count!=1 || prior[0].id!=id || !prior[0].held)
                        throw new Exception("Lost covered label "+id+" "+trace);
                    cases++;
                }
                if(Inspect(frame,prior).Exists(t=>t.id==id))
                    throw new Exception("Kept obscured count without cursor "+id);
                using(var g=Graphics.FromImage(frame)) g.FillRectangle(Brushes.Black,x+74,y+77,26,23);
                foreach(var p in glyphs[1]) frame.SetPixel(x+86+p.X,y+81+p.Y,Color.White);
                prior=Inspect(frame,prior,null,point);
                if(prior.Count!=1 || prior[0].qty!=1 || prior[0].held)
                    throw new Exception("Ignored partial loot "+id);
                cases+=3;
            }
            using(var g=Graphics.FromImage(frame)) g.FillRectangle(Brushes.Black,x+1,y+1,104,104);
            if(Inspect(frame,prior,null,point).Count!=0) throw new Exception("Price left on empty slot");
            return cases+1;
        }
    }

    static int CheckHoverPixels()
    {
        int cases=CheckTooltipMemory()+CheckContainerContinuity(),covered=0;
        using(var reference=new Bitmap(106,106))
        using(var frame=new Bitmap(160,160)) {
            // Different contour patterns model a real swap at the same stack count.
            using(var g=Graphics.FromImage(reference)) {
                g.Clear(Color.FromArgb(25,23,20));
                for(int y=15;y<81;y+=9) g.FillEllipse(Brushes.Peru,21,y,64,5);
            }
            var tag=new TagPrice { width=106, detail=IconDetail(reference,0,0) };
            foreach(int height in new[]{18,24,30,36,44,55})
            foreach(int glow in new[]{0,48,96})
            for(int y=0;y<106;y+=9)
            for(int x=0;x<106;x+=9) {
                var cursor=new Point(x,y);
                foreach(bool swap in new[]{false,true}) {
                    using(var g=Graphics.FromImage(frame))
                    using(var tint=new SolidBrush(Color.FromArgb(glow,255,215,132))) {
                        g.Clear(Color.FromArgb(25,23,20));
                        if(swap) {
                            for(int i=15;i<81;i+=9) g.FillEllipse(Brushes.Peru,i,21,5,64);
                        } else g.DrawImageUnscaled(reference,0,0);
                        g.FillRectangle(tint,0,0,106,106);
                        StressPointer(g,cursor,height);
                    }
                    if(HoverDetail(frame,tag,cursor)==swap)
                        throw new Exception("Hover contour x="+x+" y="+y+" height="+height+" glow="+glow+" swap="+swap);
                    cases++;
                }
            }
            var prior=TestItem("Cloth Armour Plate",1,3);
            var current=TestItem(prior.item.name,1,3);
            var replacement=TestItem("Basic Ampoule",1,3);
            var tip=new Point(96,68);
            using(var g=Graphics.FromImage(frame)) g.Clear(Color.Black);
            foreach(var p in glyphs[3]) frame.SetPixel(86+p.X,81+p.Y,Color.White);
            using(var g=Graphics.FromImage(frame)) StressPointer(g,tip,30);
            current.count=Amount(frame,74,77,false);
            if(PointerQuantity(frame,current,prior,tip).count!=3)
                throw new Exception("Pointer appended a false digit to the hover quantity");
            current.count=replacement.count=31;
            if(PointerQuantity(frame,current,prior,tip)!=prior || current.count!=31 ||
               PointerQuantity(frame,replacement,prior,tip)!=replacement)
                throw new Exception("Pointer correction changed inventory or reused an old item");
            using(var g=Graphics.FromImage(frame)) g.Clear(Color.Black);
            if(PointerQuantity(frame,current,prior,tip)!=current)
                throw new Exception("New stack overridden without visible cursor");
            cases++;
            foreach(int height in new[]{18,30,44})
            for(int y=60;y<106;y+=4)
            for(int x=60;x<106;x+=4) {
                var cursor=new Point(x,y);
                using(var g=Graphics.FromImage(frame)) g.Clear(Color.Black);
                foreach(var p in glyphs[3]) frame.SetPixel(86+p.X,81+p.Y,Color.White);
                using(var g=Graphics.FromImage(frame)) StressPointer(g,cursor,height);
                int n=Amount(frame,74,77,false);
                if((x>=100 || y>=100) && n!=3) throw new Exception("Clear counter changed");
                replacement.count=current.count=n;
                if(n<1) covered++;
                if(HoverQuantity(current,prior,cursor)!=(n<1?prior:current) ||
                   HoverQuantity(replacement,prior,cursor)!=replacement || current.count!=n)
                    throw new Exception("Hover fallback x="+x+" y="+y+" height="+height+" count="+n);
                cases++;
            }
        }
        if(covered==0) throw new Exception("No unreadable counter simulated");
        return cases;
    }
}
