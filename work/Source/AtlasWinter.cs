// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Loot {
    // Use the local launch date. No animation or additional repaint loop.
    readonly bool winterAtlas=DateTime.Today.Month==12;
    static readonly Lazy<Bitmap> garland=new(WinterGarland);

    static void WinterSky(Graphics g,Rectangle bounds,int region){
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int depth=Math.Min(99,bounds.Height/2);
        var random=new Random(1224+region);
        int textTop=bounds.Height-98;
        using var flake=new SolidBrush(Color.White);
        for(int i=0;i<bounds.Width*depth/390;i++){
            int y=random.Next(depth);
            float d=i%11==0?2.7f:i%3==0?1.8f:1.15f;
            flake.Color=Color.FromArgb(random.Next(88,202)*(depth-y/2)/depth,247,250,249);
            int x=random.Next(2,bounds.Width-3);
            if(y+3<textTop || x>bounds.Width-28)g.FillEllipse(flake,x,y,d,d);
        }
        g.Restore(state);
    }

    void WinterHeader(Graphics g,int x,int width){
        int brandY=Math.Clamp(LinkTop(0)-95,2,20)+22;
        WinterHolly(g,RailWidth/2,(brandY+11+LinkTop(0)-28)/2);
        int right=x+width-158;
        int room=right-x-(width<725?235:296);
        if(room<135)return;
        var art=garland.Value;
        int w=Math.Min(room,art.Width);
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(art,right-(room+w)/2,0,w,(int)Math.Round(art.Height*w/(double)art.Width));
        g.Restore(state);
    }

    static void WinterHolly(Graphics g,int x,int y){
        var state=g.Save();
        g.TranslateTransform(x,y);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var leaf=new GraphicsPath();
        leaf.AddBeziers(new Point[]{new(1,1),new(4,0),new(6,-2),new(6,-5),
            new(8,-3),new(11,-3),new(13,-6),new(14,-4),new(17,-4),new(21,-4),
            new(17,-2),new(16,0),new(16,2),new(12,1),new(11,2),new(9,4),
            new(7,2),new(4,1),new(1,1)});
        using var green=new LinearGradientBrush(new Rectangle(-1,-6,24,11),
            Color.FromArgb(98,214,129),Color.FromArgb(10,94,58),90f);
        using var vein=new Pen(Color.FromArgb(156,180,180,111),.8f);
        using var rule=new LinearGradientBrush(new Rectangle(26,0,45,2),
            Color.FromArgb(110,AtlasGold),Color.FromArgb(0,AtlasGold),0f);
        for(int i=0;i<2;i++){
            g.FillPath(green,leaf);
            g.DrawLine(vein,1,1,18,-3);
            g.FillRectangle(rule,26,0,44,1);
            g.ScaleTransform(-1,1);
        }
        using var berry=new SolidBrush(Color.FromArgb(223,54,46));
        foreach(var p in new Point[]{new(-5,-4),new(0,-5),new(-2,0)}){
            g.FillEllipse(berry,p.X,p.Y,5,5);
            g.FillEllipse(Brushes.Wheat,p.X+1,p.Y+1,1.3f,1.3f);
        }
        g.Restore(state);
    }

    static Bitmap WinterGarland(){
        var art=new Bitmap(330,84);
        using var g=Graphics.FromImage(art);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var random=new Random(2412);
        using var brass=new Pen(Color.FromArgb(205,196,155,91),.9f);
        using var gold=new Pen(Color.FromArgb(232,246,207,144),1.1f);
        using var light=new SolidBrush(Color.FromArgb(255,230,174));
        void Spark(int x,int y,int r){
            using var halo=new GraphicsPath();
            halo.AddEllipse(x-3*r,y-3*r,r*6,r*6);
            using var glow=new PathGradientBrush(halo){
                CenterColor=Color.FromArgb(90,255,190,92),SurroundColors=new[]{Color.Transparent}};
            g.FillPath(glow,halo);
            g.FillPolygon(light,new Point[]{new(x,y-r),new(x+1,y-1),new(x+r-1,y),
                new(x+1,y+1),new(x,y+r),new(x-1,y+1),new(x-r+1,y),new(x-1,y-1)});
        }
        void Crystal(int x,int y,float scale){
            g.DrawLine(brass,x,0,x,y-12*scale);
            g.FillEllipse(light,x-1.5f,y-18*scale,3,3);
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform(scale,scale);
            for(int i=0;i<6;i++){
                g.DrawLine(gold,0,0,0,-12);
                g.DrawLines(gold,new Point[]{new(-3,-9),new(0,-6),new(3,-9)});
                g.DrawLine(brass,0,-4,3.46f,-2);
                g.RotateTransform(60);
            }
            g.Restore(state);
        }
        Crystal(100,43,.78f);
        Crystal(227,48,1);
        foreach(var p in new Point[]{new(51,35),new(277,39)}){
            g.DrawLine(brass,p.X,0,p.X,p.Y-8);
            g.FillRectangle(light,p.X-2,p.Y-10,4,4);
            var ornament=new Rectangle(p.X-7,p.Y-7,14,14);
            using var finish=new LinearGradientBrush(ornament,Color.LemonChiffon,Color.SaddleBrown,60f);
            g.FillEllipse(finish,ornament);
            g.DrawEllipse(brass,ornament);
            g.DrawArc(gold,p.X-7,p.Y-4,14,8,12,156);
            Spark(p.X-3,p.Y-3,2);
        }
        g.DrawLine(brass,162,0,162,40);
        g.DrawEllipse(gold,160,35,4,5);
        g.FillRectangle(light,159,39,6,4);
        var ball=new Rectangle(149,42,26,26);
        using(var path=new GraphicsPath()){
            path.AddEllipse(ball);
            using var glass=new PathGradientBrush(path){CenterPoint=new PointF(157,48),
                CenterColor=Color.FromArgb(255,97,69),SurroundColors=new[]{Color.FromArgb(129,13,28)}};
            g.FillPath(glass,path);
        }
        g.DrawEllipse(brass,ball);
        g.DrawArc(brass,149,44,26,13,6,168);
        g.DrawArc(brass,150,49,24,12,10,160);
        g.DrawArc(gold,153,46,16,14,201,37);
        Spark(162,59,4);

        // Independent, tapered sprigs in shadow, spruce green and pale tips.
        using var needle=new Pen(Color.Empty);
        void Sprig(int x,int y,int angle,int length){
            var state=g.Save();
            g.TranslateTransform(x,y);
            g.RotateTransform(angle);
            needle.Color=Color.FromArgb(115,100,64);
            g.DrawLine(needle,0,0,length,0);
            for(int i=0;i<length;i++){
                float taper=(length-i)/(float)length;
                float side=(i%2==0?1:-1)*random.Next(4,12)*MathF.Sqrt(taper);
                float forward=random.Next(5,15)*(.45f+taper);
                int tone=random.Next(48,154);
                needle.Color=Color.FromArgb(245,tone/3,tone+35,tone*2/3);
                g.DrawLine(needle,i,0,i+forward,side);
            }
            g.Restore(state);
        }
        Sprig(96,-6,166,60);
        Sprig(126,-4,158,51);
        Sprig(153,-5,166,64);
        Sprig(147,-5,143,41);
        Sprig(152,-6,55,34);
        Sprig(172,-4,13,60);
        Sprig(200,-6,31,53);
        Sprig(229,-6,15,53);
        Sprig(256,-6,9,47);
        Sprig(78,0,155,48);
        Sprig(108,0,145,37);
        Sprig(183,-2,43,38);
        Sprig(242,0,26,52);
        Sprig(269,-3,19,44);
        using var berry=new SolidBrush(Color.FromArgb(226,51,46));
        foreach(int x in new[]{85,141,209,261}){
            int y=x==141?9:6;
            foreach(var p in new Point[]{new(x,y),new(x+5,y+2),new(x+1,y+5)}){
                g.FillEllipse(berry,p.X,p.Y,5,5);
                g.FillEllipse(light,p.X+1,p.Y+1,1.3f,1.3f);
            }
        }
        Spark(64,23,3);
        Spark(125,29,4);
        Spark(191,35,3);
        Spark(255,27,4);
        Spark(282,16,2);
        foreach(var p in new Point[]{new(36,16),new(75,10),new(104,18),new(132,12),
            new(163,17),new(187,9),new(220,16),new(244,8),new(299,10)})Spark(p.X,p.Y,3);
        return art;
    }
}
