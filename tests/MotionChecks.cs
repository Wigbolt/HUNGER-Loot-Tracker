// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

partial class Loot {
    partial class PriceLayer {
        public int CurrentOffset=>Drop;
        public void PrepareSlideTest()=>PrepareSlide();
        public void CheckSlide(){
            void PaintSlide(){
                using var buffer=new Bitmap(Width,Height);
                using var graphics=Graphics.FromImage(buffer);
                using var paint=new PaintEventArgs(graphics,ClientRectangle);
                DrawLayer(paint);
            }
            SelectCraft(new Point(430,550),true);
            PaintSlide();
            if(!composed || slide?.Visible!=true)throw new Exception($"Slide did not start {composed} {slide?.Visible} {allowSlide} {dropFrom} {dropTo} {Visible} {motion.Enabled} {PaintMs}");
            void Pump(int ms){
                var clock=Stopwatch.StartNew();
                while(clock.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(1);}
            }
            var begin=started;
            Pump(42);
            PaintSlide();
            if(started!=begin)throw new Exception("Repaint restarted animation");
            Pump(213);
            if(motion.Enabled || lastDrop!=78 || !slide.Visible)throw new Exception("Slide did not settle");
            SelectCraft(Point.Empty,true);
            PaintSlide();
            if(!composed)throw new Exception("No reverse slide");
            Pump(45);
            SelectCraft(new Point(430,550),true);
            PaintSlide();
            if(!composed || dropFrom>=78)throw new Exception("Reversal jumped");
            Hide();
            if(motion.Enabled || slide.Visible)throw new Exception("Slide leaked");
            // Reopen from a trimmed viewport and swap the hovered item mid-slide.
            ClearAll();
            foreach(string name in new[]{"Polished Firing Pin","Sharp Screws"})
                shown.Add(new TagPrice{x=395+112*shown.Count,y=533,width=106,qty=1,product=products.Find(p=>p.name==name)});
            labels=shown;
            FitLayer(0);
            if(Height>=canvas.Height)throw new Exception("Expected trimmed viewport");
            Show();
            using var frame=new Bitmap(1006,1000);
            using(var g=Graphics.FromImage(frame))g.DrawLine(Pens.White,515,690,820,690);
            SelectCraft(new Point(430,550),true,frame);
            ExpandLayer();
            PaintSlide();
            // The overlay can move, but the animated window must stay on the
            // same screen pixels and fit completely inside the new band.
            if(!composed || slide.Top!=canvas.Top+639 || Top!=canvas.Top+inset ||
                slide.Left!=canvas.Left || Height>=canvas.Height || !Bounds.Contains(slide.Bounds))
                throw new Exception($"First visible slide alignment composed={composed} top={slide?.Top} base={Top} height={Height} target={dropTo}");
            SelectCraft(new Point(539,550),true,frame);
            PaintSlide();
            if(!IsFocus(shown[1]) || !slide.Visible)throw new Exception("Hover swap");
            Hide();
            if(slide.Visible || motion.Enabled)throw new Exception("Focus loss");
            DisableSlide(new InvalidOperationException("Simulated loss"));
            if(allowSlide || slide!=null)throw new Exception("Stale renderer on loss");
            Show();
            SelectCraft(Point.Empty,true);
            PaintSlide();
            if(composed || slide!=null)throw new Exception("Fallback handoff");
            Hide();
            ResetSlide();
            PrepareSlide();
            if(!allowSlide || slide==null)throw new Exception("Slide recovery");
            Console.WriteLine("PASS simulated Slide loss and reinitialization");
            Console.WriteLine("PASS slide start, settle, reversal and hide");
        }
    }
    sealed class MotionLayer : PriceLayer {
        public int steps,pixels,previous,maxJump,paints;
        public long allocated;
        protected override void OnPaint(PaintEventArgs e){
            int offset=CurrentOffset;
            long before=GC.GetAllocatedBytesForCurrentThread();
            base.OnPaint(e);
            allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
            paints++;
            pixels+=e.ClipRectangle.Width*e.ClipRectangle.Height;
            if(previous!=offset){
                maxJump=Math.Max(maxJump,Math.Abs(offset-previous));
                previous=offset;
                steps++;
            }
        }
    }
    public static int MotionBench(bool slide=false){
        FixtureInput.GuardBenchmark();
        if(!slide)Environment.SetEnvironmentVariable("LOOT_SLIDE","0");
        Init();
        scale=1;
        using var panel=new MotionLayer();
        using var process=Process.GetCurrentProcess();
        foreach(string name in new[]{"Polished Firing Pin","Sharp Screws","Silver Key","Sharp Screws"})
            panel.shown.Add(new TagPrice{x=395+112*panel.shown.Count,y=533,width=106,qty=1,
                product=products.Find(p=>p.name==name)});
        panel.SetCanvas(new Rectangle(SystemInformation.VirtualScreen.Left-2000,0,1006,1440));
        if(slide)panel.PrepareSlideTest();
        panel.Show();panel.Refresh();
        if(slide){panel.CheckSlide();return 0;}
        Console.WriteLine("cycle,steps,maxJump,paints,pixels,paintUs,bytes,cpuTicks");
        for(int i=-2;i<16;i++){
            panel.steps=panel.maxJump=panel.pixels=panel.paints=0;
            panel.allocated=0;panel.PaintMs=0;
            long cpu=process.TotalProcessorTime.Ticks;
            bool open=i%2==0;
            panel.SelectCraft(open?new Point(430,550):Point.Empty,true);
            panel.Invalidate();
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<218){Application.DoEvents();Thread.Sleep(1);}
            if(panel.previous!=(open?78:0))throw new Exception("Missed end position");
            if(i>=0)Console.WriteLine($"{i},{panel.steps},{panel.maxJump},{panel.paints},{panel.pixels},{(int)(panel.PaintMs*1000)},{panel.allocated},{process.TotalProcessorTime.Ticks-cpu}");
        }
        return 0;
    }
}
