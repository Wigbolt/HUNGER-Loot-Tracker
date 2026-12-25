// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot {
    partial class PriceLayer { public int TestTotal=>displayTotal; }
    // RC179. Generate a slot without depending on a private game screenshot.
    public static int CheckEmptySlot(){
        Init();
        using var frame=new Bitmap(2560,1440);
        using var layer=new PriceLayer();
        var slot=new Rectangle(563,533,106,106);
        void Draw(bool highlighted){
            using var g=Graphics.FromImage(frame);
            g.Clear(Color.FromArgb(25,25,25));
            g.DrawRectangle(Pens.White,slot.X,slot.Y,105,105);
            foreach(int x in new[]{571,649})foreach(int y in new[]{541,619}){
                if(highlighted)g.FillRectangle(Brushes.Gold,x,y,12,12);
                else g.FillRectangle(Brushes.White,x+4,y+4,5,4);
            }
        }
        void Read(int hidden,bool remembered){
            Inspect(frame,layer.shown,cursor:new Point(600,588),emptySlots:layer.EmptySlots);
            if(hiddenCount!=hidden || layer.EmptySlots.Contains(slot)!=remembered)
                throw new Exception($"Expected hidden={hidden} empty={remembered}, got {trace}");
        }
        Draw(false);
        Read(0,true);
        Draw(true);
        Read(0,true);
        layer.ClearAll();
        Read(1,false);
        Draw(false);
        Read(0,true);
        Draw(true);
        for(int i=0;i<256;i++){
            int v=eyes[0][i];
            frame.SetPixel(584+4*(i%16),554+4*(i/16),Color.FromArgb(v,v,v));
        }
        Read(1,false);
        Console.WriteLine("PASS empty slot survives hover, clears on close and yields to a real search eye");
        return 0;
    }
    public static int CheckEmptyHover(string path){
        Init();
        using var frame=new System.Drawing.Bitmap(path);
        using var layer=new PriceLayer();
        var cursor=new System.Drawing.Point(600,588);
        void Read(){
            var tags=Inspect(frame,layer.shown,cursor:cursor,emptySlots:layer.EmptySlots);
            layer.RefreshTags(frame,tags,cursor,false);
            Console.WriteLine($"{trace} => {layer.revealed}/{layer.TestTotal}");
        }
        Read();Read();
        if(layer.shown.Count!=1 || layer.shown[0].product.name!="Waif Head" ||
           layer.shown[0].price!=14 || hiddenCount!=0)throw new Exception("Waif fixture");
        // Simulate a hover highlight obscuring the four empty corner marks.
        using(var g=System.Drawing.Graphics.FromImage(frame))
            foreach(int x in new[]{571,649})foreach(int y in new[]{541,619})
                g.FillRectangle(System.Drawing.Brushes.Gold,x,y,12,12);
        Read();
        if(hiddenCount!=0 || layer.TestTotal!=1 || layer.revealed!=1)
            throw new Exception("Empty hover restarted the reveal");
        layer.ClearAll();
        if(layer.EmptySlots.Count!=0)throw new Exception("Stale empty slot after close");
        using var original=new System.Drawing.Bitmap(path);
        void CopySlot(int from,int to,System.Drawing.Bitmap source){
            using var tile=source.Clone(new System.Drawing.Rectangle(from,533,106,106),source.PixelFormat);
            using var g=System.Drawing.Graphics.FromImage(frame);
            g.DrawImageUnscaled(tile,to,533);
        }
        CopySlot(563,675,frame);
        CopySlot(451,339,original);
        CopySlot(451,563,original);
        cursor=new System.Drawing.Point(710,588);
        Read();
        if(hiddenCount!=1)throw new Exception("Unseen dim slot suppressed");
        layer.ClearAll();
        CopySlot(451,675,original);
        Read();Read();
        if(layer.TestTotal!=4)throw new Exception("Four slots expected");
        CopySlot(563,675,original);
        Read();Read();
        using(var g=System.Drawing.Graphics.FromImage(frame))
            foreach(int x in new[]{683,761})foreach(int y in new[]{541,619})
                g.FillRectangle(System.Drawing.Brushes.Gold,x,y,12,12);
        Read();Read();
        if(hiddenCount!=0 || layer.TestTotal!=3 || layer.revealed!=3)
            throw new Exception("Fourth slot hover restarted the reveal");
        Console.WriteLine("PASS Waif Head 14c and empty hover in two and four slots");
        return 0;
    }

    static void CheckRecoveryCases(){
        var errors=new List<string>();
        var evidence=new ArrivalEvidence(0);
        var hud=new Arrival(ArrivalKind.RaidHud);
        evidence.Confirm(hud,1958,true);
        if(evidence.Confirm(hud,2438,true))errors.Add("background Chateau started a raid");
        if(evidence.Confirm(hud,2710))errors.Add("stale HUD crossed focus");
        if(!evidence.Confirm(hud,3000))errors.Add("missed spawn did not recover");
        var spawn=new Arrival(ArrivalKind.Spawn,Farm);
        if(evidence.Confirm(spawn,3300,true) || !evidence.Confirm(spawn,3700,true))
            errors.Add("lost real spawn");

        var progress=new RevealProgress();
        var peel=new TagPrice{x=339,y=533,width=106,product=new Product{name="Lemon Peel"},qty=9};
        var wine=new TagPrice{x=451,y=533,width=106,product=new Product{name="Tavern Wine"},qty=1};
        var tags=new List<TagPrice>{peel};
        void Frame(long ms,int raw,int hidden,bool uncertain,int expected){
            var s=progress.Read(tags,raw,hidden,uncertain,243,0,0,false,ms);
            if(s.Count!=expected || s.Total!=4)errors.Add($"reveal {ms} got {s.Count}/{s.Total}");
        }
        Frame(8131,1,3,false,1);
        Frame(8500,1,3,false,1);
        for(int ms=8904;ms<9386;ms+=77)Frame(ms,2,2,true,1);
        Frame(9386,1,2,false,1);
        Frame(9543,2,1,true,1);
        tags.Add(wine);
        Frame(9618,2,2,false,2);
        Frame(9990,2,2,false,2);
        Frame(10318,3,1,true,2);
        Frame(10780,3,1,true,2);
        Frame(10863,2,1,false,2);

        using var app=new Loot();
        app.start=new();
        var item=products.Find(p=>p.name=="Grotesquerie - Cherub");
        var family=sharedArt[item];
        var src=new System.Drawing.Rectangle(107,224,106,106);
        var prev=new Reading{full=true,valid=true,capacity=5};
        prev.slots.Add(new Entry{slot=1,bounds=src,sharedIcon=family});
        var next=new Reading{valid=true,capacity=5};
        var dest=new Entry{slot=1,bounds=new System.Drawing.Rectangle(1116,731,106,106),sharedIcon=family};
        next.slots.Add(dest);
        var hint=new TitleLoot(item,family,src,false,Environment.TickCount64);
        if(!app.ResolveSlotNames(prev,next,hint,null) || dest.item!=item)errors.Add("verified Missive lost across Tab to bag");
        dest.item=null;
        dest.slot=2;
        if(app.ResolveSlotNames(prev,next,hint,null) || dest.item!=null)errors.Add("stale Missive followed a move");
        dest.slot=1;
        dest.sharedIcon=new[]{item};
        if(app.ResolveSlotNames(prev,next,hint,null) || dest.item!=null)errors.Add("different document family");
        dest.sharedIcon=family;
        next.slots.Add(new Entry{slot=2,sharedIcon=family});
        if(app.ResolveSlotNames(prev,next,hint,null) || dest.item!=null)errors.Add("ambiguous documents");
        if(errors.Count!=0)throw new Exception(string.Join(", ",errors));
        Console.WriteLine("PASS background HUD, four-slot reveal and Missive layout transition");
    }

    static void CheckRevealProgress(){
        var progress=new RevealProgress();
        TagPrice Item(int x,string name,int price)=>new(){
            x=x,y=533,width=106,product=new Product{name=name,price=price},qty=1
        };
        var first=Item(395,"A",10);
        var second=Item(507,"B",15);
        var third=Item(619,"C",21);
        var one=new List<TagPrice>{first};
        var two=new List<TagPrice>{first,second};
        var three=new List<TagPrice>{first,second,third};
        void Check(int ms,List<TagPrice> labels,int raw,int hidden,bool uncertain,
            int count,int total,bool partial,int width=187,bool pressed=false,int scroll=0){
            var s=progress.Read(labels,raw,hidden,uncertain,width,0,scroll,pressed,ms);
            if(s.Count!=count || s.Total!=total || s.Partial!=partial ||
               (width==131 && s.Half!=187))
                throw new Exception($"Discovery {ms}: {s}");
        }
        // Three-slot barrel. The next eye can look like an unknown, empty or new raw item.
        Check(0,one,1,2,false,1,3,false);
        Check(65,one,2,1,true,1,3,false);
        Check(130,one,1,1,false,1,3,false,131);
        Check(195,one,3,0,true,1,3,false);
        Check(260,two,2,1,false,2,3,false);
        Check(1100,two,2,1,false,2,3,false);
        Check(1165,two,3,0,true,2,3,false);
        Check(1230,two,2,0,false,2,3,false);
        Check(1295,two,2,1,false,2,3,false);
        Check(1360,two,3,0,true,2,3,false);
        Check(1425,three,3,0,false,3,3,false);
        Check(1490,two,2,0,false,2,2,false);
        Check(1555,one,1,1,false,1,2,false);
        Check(1620,one,2,0,true,1,2,false);
        Check(2200,one,2,0,true,2,2,true);
        Check(2300,one,1,2,false,1,3,false);
        Check(2365,one,1,0,false,1,1,false,pressed:true);
        Check(2500,one,1,2,false,1,3,false);
        Check(2565,new(){second},1,0,false,1,1,false);
        Check(2700,one,1,2,false,1,3,false);
        Check(2765,one,2,0,true,2,2,true,scroll:112);
        Check(2900,one,1,2,false,1,3,false);
        Check(2965,new(),0,0,false,0,0,false);
        Check(3030,one,1,0,false,1,1,false);
        // RC171 Clove Bud: the last slot appears before its count stabilizes.
        var unread=Item(507,"B",15);
        unread.qty=-1;
        var covered=new List<TagPrice>{first,unread};
        Check(4000,one,1,1,false,1,2,false);
        Check(4080,one,2,0,true,1,2,false);
        Check(4233,covered,2,0,true,1,2,false);
        Check(4627,one,2,0,true,1,2,false);
        Check(4701,two,2,0,false,2,2,false);
        Check(4800,one,1,1,false,1,2,false);
        Check(4880,covered,2,0,true,1,2,false);
        Check(5280,covered,2,0,true,1,2,false);
        Check(5680,covered,2,0,true,2,2,true);
        // Drive the real confirmation and rendering path, including the last slot's
        // raw-but-unconfirmed frame. Compare the entire summary, not just its text.
        var saved=(gridDepth,gridHalfWidth,scrollRow,unknownCount,hiddenCount,scale,gridOffset);
        try{
            gridDepth=scrollRow=0;
            scale=.5f;gridOffset=System.Drawing.Point.Empty;
            using var frame=new System.Drawing.Bitmap(1024,1440);
            using var layer=new PriceLayer();
            layer.SetCanvas(new System.Drawing.Rectangle(-25000,0,503,440));
            void Read(List<TagPrice> slots,int searching,int unknown,int width=187){
                gridHalfWidth=width;hiddenCount=searching;unknownCount=unknown;
                layer.RefreshTags(frame,slots,FixtureInput.Position,false);
            }
            int[] Bar(){
                using var image=new System.Drawing.Bitmap(400,50);
                using(var canvas=System.Drawing.Graphics.FromImage(image)){
                    canvas.TranslateTransform(-360,-692);
                    layer.PaintPrices(canvas);
                }
                var pixels=new int[400*50];
                for(int y=0;y<50;y++)for(int x=0;x<400;x++)
                    pixels[y*400+x]=image.GetPixel(x,y).ToArgb();
                return pixels;
            }
            Read(two,1,0);Read(two,1,0);
            var baseline=Bar();
            void Same(){
                if(layer.unpriced || layer.revealed!=2 || !Bar().AsSpan().SequenceEqual(baseline))
                    throw new Exception("Bar changed during reveal");
            }
            Read(two,0,1);Same();
            Read(two,0,0,131);Same();
            Read(two,1,0);Same();
            Read(three,0,0);Same();
            Read(three,0,0);
            if(layer.revealed!=3 || layer.unpriced || layer.shown.Count!=3 ||
                layer.shown[0].price+layer.shown[1].price+layer.shown[2].price!=46 ||
                Bar().AsSpan().SequenceEqual(baseline))throw new Exception("Final price not committed");
            layer.ClearAll();
            Read(two,0,0);Read(two,0,0);
            var known=Bar();
            for(int i=0;i<8;i++){
                Read(two,0,i%2==0?1:0);
                if(layer.unpriced!=(i%2==0) || !Bar().AsSpan().SequenceEqual(known))
                    throw new Exception("Unknown slot toggled the known-value bar");
            }
            Console.WriteLine("PASS identical summary pixels through eight unknown/clear transitions");
            layer.ClearAll();
            Read(two,1,0);Read(two,1,0);
            FixtureInput.Buttons=System.Windows.Forms.MouseButtons.Left;
            try{
                Read(two,0,1);
                if(!layer.unpriced)throw new Exception("Simulated pickup failed to reset discovery");
            }finally{FixtureInput.Buttons=System.Windows.Forms.MouseButtons.None;}
            layer.ClearAll();
            if(layer.Visible)throw new Exception("Discovery survived close");
            Console.WriteLine("PASS rendered barrel 2/3 25c through glow to 46c");
        }finally{
            (gridDepth,gridHalfWidth,scrollRow,unknownCount,hiddenCount,scale,gridOffset)=saved;
        }
        Console.WriteLine("PASS reveal progress, unknown expiry, removal, replacement, scroll and empty");
    }
}
