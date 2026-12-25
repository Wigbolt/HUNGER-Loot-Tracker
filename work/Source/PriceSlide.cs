// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    partial class PriceLayer {
        const int MaxSlide=350,SlideMs=150;
        bool composed,rasterSlide;
        bool allowSlide=DefaultOn("LOOT_COMPOSITION") && DefaultOn("LOOT_SLIDE");
        SlideWindow slide;
        public Action SlideShown;
        int SlidePosition {
            get {
                double left=Math.Max(0,1-Stopwatch.GetElapsedTime(started).TotalMilliseconds/SlideMs);
                return dropTo+(int)Math.Round((dropFrom-dropTo)*left*left);
            }
        }
        int SlideHeight=>(int)Math.Ceiling((MaxSlide+230)*scale);
        public bool PreparedForFirstDisplay(float next)=>allowSlide && !firstSlideLogged && !composed && next==scale &&
            slide is {Visible:false} && CompositionHud.SlideDeviceReady && slide.PreparedFor(new Size((int)Math.Ceiling(1006*next),SlideHeight));
        public void ResetSlide(){
            slide?.Dispose();
            slide=null;
            CompositionHud.ResetSlideDevice();
            allowSlide=DefaultOn("LOOT_COMPOSITION") && DefaultOn("LOOT_SLIDE");
        }
        void PrepareSlide(){
            if(!allowSlide || Width<=0 || SlideHeight<=0)return;
            try{
                slide??=new SlideWindow();
                slide.Prepare(new Size(Width,SlideHeight));
            }catch(Exception ex){DisableSlide(ex);return;}
            try{slide.PrimeHiddenSurface();}
            catch(Exception ex){
                // A failed optional warmup must not disable the first real slide.
                WarnOnce("Slide warmup",ex);
                ResetSlide();
            }
        }
        void DisableSlide(Exception ex){
            WarnOnce("Slide composition",ex);
            CompositionHud.ResetSlideDevice();
            allowSlide=false;
            slide?.Dispose();
            slide=null;
            composed=false;
            motion.Interval=16;
        }
        bool TrySlide(){
            var rows=labels??shown;
            if(!allowSlide || !motion.Enabled || !Visible || rows.Count==0 || depth!=0 ||
               viewportRow!=0 || selection>=0 || !hubSource.IsEmpty || dropFrom==dropTo)return false;
            int edge=639+rows[0].panelOffset;
            foreach(var tag in rows)if(tag.y+106!=edge)return false;
            int top=gridOffset.Y-inset+(int)Math.Round(edge*scale);
            if(top<0 || top>=Height)return false;
            try{
                slide??=new SlideWindow();
                var area=new Rectangle(Left,Top+top,Width,SlideHeight);
                // A scan during the slide can change prices. Preserve the original deadline.
                double remaining=composed?SlideMs-Stopwatch.GetElapsedTime(started).TotalMilliseconds:SlideMs;
                if(remaining<1)return false;
                int from=composed?SlidePosition:dropFrom;
                int prior=lastDrop;
                try{
                    rasterSlide=true;
                    bool wasVisible=slide.Visible;
                    slide.Render(this,area,g=>{
                        g.TranslateTransform(gridOffset.X,gridOffset.Y-inset-top);
                        g.ScaleTransform(scale,scale);
                        DrawTimed(g);
                    },(from-MaxSlide)*scale,(dropTo-MaxSlide)*scale,remaining/1000,ref paintTiming);
                    if(!wasVisible)SlideShown?.Invoke();
                }finally{rasterSlide=false;lastDrop=prior;}
                if(craftItem!=null)card.Offset(0,dropTo-MaxSlide);
                target?.Hide();
                if(!composed)started=Stopwatch.GetTimestamp();
                composed=true;
                motion.Interval=SlideMs+20;
                return true;
            }catch(Exception ex){
                paintTiming.Failed=true;
                DisableSlide(ex);
                return false;
            }
        }

        // Clip the moving connector at the item edge. Never activate or take input.
        sealed class SlideWindow : Form {
            CompositionHud renderer;
            public bool PreparedFor(Size size)=>renderer?.Size==size;
            public SlideWindow(){
                FormBorderStyle=FormBorderStyle.None;
                ShowInTaskbar=false;
                StartPosition=FormStartPosition.Manual;
                TopMost=true;
                AutoScaleMode=AutoScaleMode.None;
                SetStyle(ControlStyles.Opaque,true);
            }
            protected override bool ShowWithoutActivation=>true;
            protected override CreateParams CreateParams{
                get{var p=base.CreateParams;p.ExStyle|=0x082800A0;return p;}
            }
            [System.Runtime.InteropServices.DllImport("user32.dll",SetLastError=true)]
            static extern bool SetLayeredWindowAttributes(nint hwnd,uint key,byte alpha,uint flags);
            protected override void OnHandleDestroyed(EventArgs e){
                renderer?.Dispose();
                renderer=null;
                base.OnHandleDestroyed(e);
            }
            public void Prepare(Size size){
                if(renderer==null || renderer.Size!=size){
                    renderer?.Dispose();
                    if(!SetLayeredWindowAttributes(Handle,0,255,2))throw new System.ComponentModel.Win32Exception();
                    renderer=new CompositionHud(Handle,size,slide:true);
                }
            }
            // Pay the first composition commit once during window preparation.
            // Upload a transparent layer without showing the window or starting motion.
            public void PrimeHiddenSurface(){
                if(!Visible && renderer.Commits==0)renderer.Present(static gpu=>gpu.Layer(0,"",static _=>{},1));
            }
            public void Render(Form owner,Rectangle bounds,Action<Graphics> paint,float from,float to,double seconds,ref PaintTiming timing){
                long start=Stopwatch.GetTimestamp();
                timing.Slide=true;
                timing.Cold=renderer==null || renderer.Size!=bounds.Size;
                if(Bounds!=bounds)Bounds=bounds;
                Prepare(bounds.Size);
                timing.Prepare=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                start=Stopwatch.GetTimestamp();
                renderer.Present(gpu=>{
                    gpu.Layer(0,Guid.NewGuid().ToString(),paint,1);
                    gpu.Slide(from,to,seconds);
                });
                timing.Present=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                timing.Upload=renderer.UploadMs;
                timing.Commit=renderer.CommitMs;
                if(!Visible){
                    timing.Show=true;
                    start=Stopwatch.GetTimestamp();
                    Show(owner);
                    timing.ShowWindow=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
            }
        }
    }
}
