// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;

partial class Loot {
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
