// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;

partial class Loot {
    partial class PriceLayer {
        public void CheckTiming(){
            using var tile=new Bitmap(1006,820);
            using var g=Graphics.FromImage(tile);
            using var args=new System.Windows.Forms.PaintEventArgs(g,new Rectangle(Point.Empty,tile.Size));
            shown.Add(new TagPrice{x=451,y=533,width=106,qty=1,product=products.Find(p=>p.name=="Polished Firing Pin")});
            paintTiming=new PaintTiming{Slide=true,Show=true,Prepare=1.5};
            OnPaint(args);
            if(tile.GetPixel(465,660).A==0 || !paintTiming.Slide || paintTiming.Draw!=0 || Visible)
                throw new Exception("Offscreen price draw changed or nested timing leaked");
            string line=paintTiming.Describe(false,true,1,2.25,0);
            if(!line.Contains("path=slide") || !line.Contains("prepareMs=1.500") ||
               !line.Contains("threadJitMs=2.250"))throw new Exception("Paint timing fields");
        }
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
    public static int CheckPaintTiming(){
        Init();
        scale=1;
        using var panel=new PriceLayer();
        panel.CheckTiming();
        CheckRecoveryCases();
        Console.WriteLine("PASS offscreen paint, nested timing isolation and invariant fields");
        return 0;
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
