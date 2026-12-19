// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Drawing.Imaging;

partial class Loot {
    partial class PriceLayer {
        // Compare the clipped compositor source with independently placed fallback bars.
        // This verifies the submitted pixels, not the presentation order of two HWNDs.
        public void CheckConnector(){
            var tag=shown[0];
            int x=tag.x+tag.width/2;
            int edge=tag.y+106;
            int width=1006;
            int height=SlideHeight;
            SelectCraft(new Point(tag.x+10,tag.y+10),true);
            if(!IsFocus(tag) || craftItem==null)throw new Exception("Missing crafting hover");
            Bitmap Draw(int pixels,bool slideSource){
                var b=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
                using var g=Graphics.FromImage(b);
                g.TranslateTransform(0,-edge);
                dropTo=dropFrom=pixels;
                rasterSlide=slideSource;
                try{PaintPrices(g);}finally{rasterSlide=false;}
                return b;
            }
            using var source=Draw(0,true);
            foreach(int offset in new[]{0,1,7,18,39,62,77,78,91,150,252,349,350}){
                using var fallback=Draw(offset,false);
                int top=12+offset;
                for(int y=1;y<top+32;y++){
                    int sourceY=y+MaxSlide-offset;
                    if(y<top && source.GetPixel(x,sourceY).A<128)throw new Exception("Connector gap "+offset);
                    for(int dx=-3;dx<=3;dx++)
                        if(source.GetPixel(x+dx,sourceY)!=fallback.GetPixel(x+dx,y))
                            throw new Exception($"Connector mismatch drop={offset} x={dx} y={y}");
                }
                if(source.GetPixel(x-14,top+MaxSlide-offset).A<128)throw new Exception("Bar missing");
            }
        }
    }
    public static int ConnectorChecks(){
        Init();
        scale=1;
        using var panel=new PriceLayer();
        panel.shown.Add(new TagPrice{x=395,y=533,width=106,qty=1,product=products.Find(p=>p.name=="Polished Firing Pin")});
        panel.CheckConnector();
        panel.CheckConnector();
        Console.WriteLine("PASS cold and warm connector, 13 clipped positions vs fallback");
        return 0;
    }
}
