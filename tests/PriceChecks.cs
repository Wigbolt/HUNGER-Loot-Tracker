// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;

partial class Loot {
    partial class PriceLayer {
        public void CheckHoverPixels(Size size){
            var previous=(scale,gridOffset);
            try{
                scale=DisplayScale(size);
                gridOffset=new Point(2,-2);
                int offset=ContainerOffset(size);
                SetCanvas(new Rectangle(-25000,0,(int)Math.Ceiling(1006*scale),size.Height));
                // Windows may clamp a 4K test window on a smaller desktop.
                var untrimmed=Bounds;
                var item=products.Find(p=>p.name=="Polished Firing Pin");
                labels=shown;
                labels.Add(new TagPrice{x=451,y=533+offset,width=106,product=item,qty=1,panelOffset=offset});
                focus=craftItem=item;
                focusX=451;focusY=533+offset;
                using var full=new Bitmap(canvas.Width,canvas.Height);
                using var result=new Bitmap(canvas.Width,canvas.Height);
                foreach(int dy in new[]{0,78,MaxSlide}){
                    dropFrom=dropTo=dy;
                    SetCanvas(canvas);
                    void Paint(Bitmap b){
                        using var g=Graphics.FromImage(b);
                        g.Clear(BackColor);
                        using var args=new PaintEventArgs(g,ClientRectangle);
                        DrawLayer(args);
                    }
                    Paint(full);
                    if(!FitLayer(0) || Height>=canvas.Height)throw new Exception("Missing hover band");
                    using var tile=new Bitmap(Width,Height);
                    Paint(tile);
                    using(var g=Graphics.FromImage(result)){
                        g.Clear(BackColor);
                        g.DrawImageUnscaled(tile,0,inset);
                    }
                    EqualPixels(full,result,scale==1?null:BackColor);
                }
                selection=0;
                if(!ExpandLayer() || Bounds!=untrimmed || inset!=0)throw new Exception($"Recipe detail clipped {size} {Bounds} {untrimmed}");
                selection=-1;
                labels.Add(new TagPrice{x=451,y=645+offset,width=106,product=item,qty=1,panelOffset=offset});
                if(HoverBand()!=canvas)throw new Exception("Multiple rows cropped");
            }finally{(scale,gridOffset)=previous;}
        }
        public void CheckPriceViewport(){
            var previous=(scale,gridOffset);
            try{
                var item=new Product{name="Fresh Gunpowder",price=2,max=99};
                labels=new();
                foreach(float zoom in new[]{.75f,1f,1.5f}){
                    scale=zoom;
                    gridOffset=new Point(2,-2);
                    var screen=new Rectangle(1280,0,(int)Math.Ceiling(1006*zoom),(int)(1440*zoom));
                    SetCanvas(screen);
                    foreach(int h in new[]{0,56,112,224,448}){
                        depth=h;
                        labels.Clear();
                        for(int y=533-h;y<=533+h;y+=112)
                            labels.Add(new TagPrice{x=451,y=y,width=106,product=item,qty=12});
                        var bounds=Viewport(h);
                        inset=bounds.Top-screen.Top;
                        if(bounds.Height>=screen.Height || bounds.Left!=screen.Left ||
                            bounds.Top>=(h==0?651:609-h)*scale+gridOffset.Y ||
                            bounds.Bottom<=(h==0?740:724+h)*scale+gridOffset.Y)
                            throw new Exception("Price layer clips a label");
                        using var tile=new Bitmap(bounds.Width,bounds.Height);
                        using(var g=Graphics.FromImage(tile))using(var args=new PaintEventArgs(g,new Rectangle(Point.Empty,tile.Size)))DrawLayer(args);
                        int tx=(int)(465*scale)+gridOffset.X;
                        int ty=(int)((h==0?660:618-h)*scale)+gridOffset.Y-inset;
                        if(tile.GetPixel(tx,ty).A==0)throw new Exception("Missing cropped bar");
                        focus=item;
                        if(Viewport(h)!=screen)throw new Exception("Tooltip expansion");
                        focus=null;
                    }
                }
                labels.Clear();painted.Clear();
                var tag=new TagPrice{x=451,y=533,width=106,product=item,qty=12};
                labels.Add(tag);
                void Accept(bool same){
                    if(CompareLabels(out _)!=same)throw new Exception("Incorrect price difference");
                    (painted,incoming)=(incoming,painted);
                }
                Accept(false);Accept(true);
                item.price++;Accept(false);tag.qty--;Accept(false);
                tag.x+=112;Accept(false);tag.behindTooltip=true;Accept(false);
                labels.Clear();Accept(false);Accept(true);
                // Exercise a live layered HWND offscreen, including the first hover.
                scale=.5f;gridOffset=Point.Empty;depth=0;
                SetCanvas(new Rectangle(-25000,0,503,440));
                labels.Clear();labels.Add(tag);
                FitLayer(0);
                Show();RefreshPrices();
                bool exposed=false;
                SizeChanged+=(_,_)=>exposed|=Visible && Opacity>0;
                double before=PaintMs;
                if(!ExpandLayer())throw new Exception("Expected a cropped window before hover");
                if(exposed || !Visible || Opacity!=1 || Bounds!=canvas || PaintMs<=before)
                    throw new Exception($"Hover resize exposed={exposed} visible={Visible} opacity={Opacity} actual={Bounds} expected={canvas} paintMs={PaintMs-before}");
                Hide();
                Console.WriteLine("PASS first hover repainted before reveal");
            }finally{(scale,gridOffset)=previous;}
            Console.WriteLine("PASS 15 cropped layouts, tooltip expansion, price, stack, move, overlap and removal");
        }
    }

    public static int ProbeBench(){
        Init();
        using var s=new Scanner();
        var size=Screen.PrimaryScreen.Bounds.Size;
        for(int i=0;i<101;i++){
            var mode=CaptureMode.Raid|(i%3==0?CaptureMode.Death:i%3==1?CaptureMode.Extraction:0);
            var timer=Stopwatch.GetTimestamp();
            var (_,status)=s.ReadWide(1,size,mode,Point.Empty,false).GetAwaiter().GetResult();
            Console.WriteLine(FormattableString.Invariant($"{i},{status},{Stopwatch.GetElapsedTime(timer).TotalMilliseconds:F4},{s.captureJob.Delay:F4},{s.Stats.Map:F4},{s.Maps},{s.Bytes}"));
            System.Threading.Thread.Sleep(110);
        }
        return 0;
    }
}
