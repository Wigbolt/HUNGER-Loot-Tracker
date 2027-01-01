// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    static void CheckIndividualPrices(){
        var original=setup;
        try{
            setup=new SetupOptions();
            using var app=new Loot();
            var rag=TestItem("Damp Rag",1,3);
            var tag=new TagPrice{x=451,y=477,width=106,product=rag.item,qty=3};
            app.CheckReading("empty bag",true,0,0,Array.Empty<Entry>());
            app.CheckReading("stack",true,0,12,new[]{rag});
            using var layer=new PriceLayer{depth=56};
            layer.shown.Add(tag);
            Bitmap Render(){
                var image=new Bitmap(1006,820);
                using var g=Graphics.FromImage(image);
                layer.PaintPrices(g);
                return image;
            }
            if(PriceLayer.LabelPrice(3,4)!=(12L,false) || PriceLayer.LabelPrice(-1,4)!=(4L,true))
                throw new Exception("Default stack or unknown count");
            using var stack=Render();
            setup.IndividualPrices=true;
            if(PriceLayer.LabelPrice(3,4)!=(4L,true) || PriceLayer.LabelPrice(1,4)!=(4L,false) ||
               PriceLayer.LabelPrice(-1,4)!=(4L,true) || tag.price!=12)
                throw new Exception("Individual item display or stack valuation");
            using var each=Render();
            bool changed=false;
            for(int y=553;y<578;y++)
                for(int x=455;x<521;x++)changed|=stack.GetPixel(x,y)!=each.GetPixel(x,y);
            if(!changed || each.GetPixel(500,750).A==0)throw new Exception("Missing price or total");
            for(int y=734;y<780;y++)
                for(int x=420;x<700;x++)
                    if(stack.GetPixel(x,y)!=each.GetPixel(x,y))throw new Exception("Container total changed");
            app.CheckReading("per-item display",true,0,12,new[]{rag});
            if(app.netFinds["Damp Rag"].value!=12)throw new Exception("Report stack changed");
            app.CheckReading("stack reduced",true,0,8,new[]{TestItem("Damp Rag",1,2)});
            Console.WriteLine("PASS per-item labels, unchanged container total, raid value and report, single and unknown quantities");
        }finally{setup=original;}
    }
}
