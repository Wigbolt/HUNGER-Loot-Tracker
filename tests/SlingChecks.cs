// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
partial class Loot {
    static void CheckToolbeltClub(){
        var club=TestItem("Club",0,1).item.variants[1];
        var sword=TestItem("Longsword",0,1).item.variants[0];
        using var frame=new Bitmap(2560,1440);
        foreach(bool full in new[]{false,true}){
            void Draw(int slot,float[] icon,bool ambiguous){
                var r=GearBounds(full,slot);
                using var g=Graphics.FromImage(frame);
                g.DrawRectangle(Pens.White,r.X,r.Y,217,105);
                // Blend in a competing silhouette to exercise the narrow-margin detail check.
                for(int j=0;j<400;j++){
                    float value=ambiguous ? .75f*icon[j]+.25f*sword[j] : icon[j];
                    int level=Math.Clamp((int)Math.Round(60+900*value),0,255);
                    using var brush=new SolidBrush(Color.FromArgb(level,level,level));
                    g.FillRectangle(brush,r.X+j%20*218/20+4,r.Y+j/20*106/20+2,3,3);
                }
            }
            int target=full?1:0;
            Draw(target,club,true);
            Draw(1-target,sword,false);
            var box=GearBounds(full,target);
            if(Match(frame,box.X,box.Y,true)!=null)throw new Exception("Expected ambiguous toolbelt icon");
            var gear=InspectGear(frame,full);
            if(!Array.Exists(gear.Visible,e=>e.slot==target && e.item.name=="Club" && e.count==1) ||
               !Array.Exists(gear.Visible,e=>e.slot==1-target && e.item.name=="Longsword"))
                throw new Exception("Toolbelt Club or adjacent Longsword");
        }
    }
    static void CheckStowedClub(){
        CheckToolbeltClub();
        var club=TestItem("Club",101,1).item;
        using var tile=new Bitmap(240,130);
        foreach(var name in new[]{"Spear","Longsword","Longboy","Volcan","Rapier"}){
            var other=TestItem(name,101,1).item;
            foreach(var v in other.variants){
                var normal=Identify(tile,5,5,v,wide:true);
                var stored=Identify(tile,5,5,v,wide:true,stowed:true);
                if(stored!=normal || stored==club)throw new Exception("Stowed weapon changed: "+name);
            }
        }
        var sword=TestItem("Longsword",101,1).item;
        // The first variant has insufficient detail separation from Longsword.
        if(WidePair(club.variants[0],club,sword,stowed:true)!=null ||
           WidePair(club.variants[1],club,sword,stowed:true)!=club ||
           WidePair(club.variants[1],club,sword)!=null ||
           WidePair(sword.variants[0],club,sword,stowed:true)!=null)
            throw new Exception("Stowed Club detail check or container isolation");
        // A prior Club and a filled slot alone are not proof.
        var box=new Rectangle(6,6,218,106);
        Reading View(Product p)=>new Reading{full=true,valid=true,slingVisible=true,
            slots={new Entry{slot=101,count=1,bounds=box,item=p}}};
        var prior=View(club);
        var unknown=View(null);
        RecheckStowedClub(tile,prior,unknown);
        if(unknown.slots[0].item!=null)throw new Exception("Empty slot retained Club");
        using(var g=Graphics.FromImage(tile))
            for(int x=0;x<230;x+=12)g.FillRectangle(Brushes.White,x,0,6,120);
        if(!Filled(tile,6,6,218))throw new Exception("Occlusion fixture");
        RecheckStowedClub(tile,prior,unknown);
        if(unknown.slots[0].item!=null)throw new Exception("Occlusion retained Club");
        using var app=new Loot();
        var empty=Array.Empty<Entry>();
        app.CheckReading("empty sling",true,0,0,empty);
        var storedClub=TestItem("Club",101,1);
        var otherSlot=TestItem("Club",102,1);
        app.CheckReading("Club acquired",true,0,248,new[]{storedClub});
        app.CheckReading("Club seen again",true,0,248,new[]{storedClub});
        app.CheckReading("Club moved",true,0,248,new[]{otherSlot});
        app.CheckReading("Club equipped",false,0,248,empty,TestItem("Club",0,1));
        app.CheckReading("Club swapped",true,0,600,new[]{TestItem("Rapier",102,1)});
        app.CheckReading("Club gone",true,0,0,empty);
        Console.WriteLine("PASS stowed Club, competing weapons, empty and unreadable slots, move, equip, swap and drop");
    }
    // Place the recorded pixels into S1 of a five-slot Tab inventory.
    static void CheckStowedSequence(Bitmap sample,int x,int y){
        using var tab=new Bitmap(2560,1440);
        using var app=new Loot();
        using var g=Graphics.FromImage(tab);
        g.Clear(Color.Black);
        for(int i=0;i<5;i++)g.DrawRectangle(Pens.White,107+i*112,224,105,105);
        Reading ScanSlot(int shift){
            g.FillRectangle(Brushes.Black,107,448,218,106);
            if(shift>=0){
                using var crop=sample.Clone(new Rectangle(x,y+shift,218,106),sample.PixelFormat);
                g.DrawImageUnscaled(crop,107,448);
            }
            g.DrawRectangle(Pens.White,107,448,217,105);
            ReadPanel(tab,12,out var read);
            if(!read.valid || !read.slingVisible || read.capacity!=5)throw new Exception("Tab fixture");
            return read;
        }
        var empty=Array.Empty<Entry>();
        app.CheckReading("empty",true,0,0,empty);
        var first=ScanSlot(0);
        if(first.slots.Find(e=>e.slot==101)?.item?.name!="Club")throw new Exception("First Club");
        app.CheckReading("confirmed",true,0,248,first.slots.ToArray());
        var next=ScanSlot(1);
        if(next.slots.Find(e=>e.slot==101)?.item!=null)throw new Exception("Expected ambiguous Club");
        RecheckStowedClub(tab,first,next);
        app.CheckReading("recovered",true,0,248,next.slots.ToArray());
        var last=ScanSlot(-1);
        RecheckStowedClub(tab,next,last);
        if(last.slots.Count!=0)throw new Exception("Stale after empty");
        app.CheckReading("removed",true,0,0,last.slots.ToArray());
        Console.WriteLine("PASS Tab S1 confirmed Club, unreadable offset, recovered 248c, empty 0c");
    }
    // Same 360-frame V09 crop as --wide-clip. Feed the visible Club pixels
    // through the stowed slot matcher, including the container compaction.
    public static int CheckSlingClip(string path){
        Init();
        CheckStowedClub();
        using var file=File.OpenRead(path);
        using var frame=CreateCapture();
        int hits=0,side=0,shift=0;
        var club=TestItem("Club",101,1).item;
        for(int i=0;i<360;i++){
            for(int y=310;y<810;y++)
                file.ReadExactly(MemoryMarshal.AsBytes(boundPixels.AsSpan(y*2560+160,800)));
            if(i<158 || i==310 || i>=329 && i<344 || i>=349)continue;
            int x=i<310?227:675,top=i<310?645:533;
            if(CachedMatch(frame,x,top,3100,stowed:true)==club)hits++;
            if(CachedMatch(frame,x,top,3300,stowed:true)==club && CachedMatch(frame,x,top-1,3302,stowed:true)==club)side++;
            var bounds=new Rectangle(x,top+1,218,106);
            Reading View(Product p)=>new Reading{full=true,valid=true,slingVisible=true,
                slots={new Entry{slot=101,count=1,bounds=bounds,item=p}}};
            var current=View(CachedMatch(frame,x,top+1,3101,stowed:true));
            RecheckStowedClub(frame,View(club),current);
            if(current.slots[0].item==club)shift++;
            if(i==159){
                CheckStowedSequence(frame,x,top);
                var replacement=View(TestItem("Spear",101,1).item);
                RecheckStowedClub(frame,View(club),replacement);
                if(replacement.slots[0].item.name!="Spear")throw new Exception("Replaced a confirmed weapon");
                var unrelated=View(null);
                var moved=View(club);
                moved.slots[0].slot=102;
                RecheckStowedClub(frame,moved,unrelated);
                if(unrelated.slots[0].item!=null)throw new Exception("Cross-slot recovery");
            }
        }
        Console.WriteLine($"V09 Club: {hits}/175 full, {side}/175 dual side samples, {shift}/175 offset");
        if(hits!=175 || side!=175 || shift!=175)throw new Exception("Stowed Club dropped");
        return 0;
    }
}
