// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot
{
    partial class Hud
    {
        bool modern,failed;
        float alpha=.92f;
        CompositionHud renderer;
        string lastScene;
        public string Renderer=>failed?"legacy-fallback-"+Failure:modern?"dcomp":"legacy";
        public string Adapter=>renderer?.Adapter??"-";
        int pastCommits,pastUploads;
        public int Commits=>pastCommits+(renderer?.Commits??0);
        public int Uploads=>pastUploads+(renderer?.Uploads??0);
        public string Failure {get;private set;}
        void ConfigureWindow(){
            DoubleBuffered=!modern;
            SetStyle(ControlStyles.Opaque,modern);
            BackColor=Color.FromArgb(1,1,1);
            TransparencyKey=modern?Color.Empty:BackColor;
            Opacity=modern?1:alpha;
        }
        public void SetAlpha(double value){
            if(alpha==(float)value && (modern || Opacity==value))return;
            alpha=(float)value;
            if(!modern)Opacity=value;
            else if(Visible){Invalidate();Update();}
        }
        [System.Runtime.InteropServices.DllImport("user32.dll",SetLastError=true)]
        static extern bool SetLayeredWindowAttributes(nint hwnd,uint key,byte alpha,uint flags);
        protected override void OnHandleCreated(EventArgs e){
            base.OnHandleCreated(e);
            if(modern && locked && !SetLayeredWindowAttributes(Handle,0,255,2))
                FallBack(new System.ComponentModel.Win32Exception());
        }
        protected override void OnHandleDestroyed(EventArgs e){
            ReleaseRenderer();
            base.OnHandleDestroyed(e);
        }
        void ReleaseRenderer(){
            pastCommits=Commits;
            pastUploads=Uploads;
            renderer?.Dispose();
            renderer=null;
            lastScene=null;
        }
        protected override void WndProc(ref Message m){
            if(modern && locked && m.Msg==0x84){m.Result=-1;return;} // HTTRANSPARENT
            if(modern && m.Msg==0x7e){ReleaseRenderer();Invalidate();} // WM_DISPLAYCHANGE
            base.WndProc(ref m);
        }

        void PresentHud(string text){
            if(failed || ClientSize.Width<=0 || ClientSize.Height<=0)return;
            try {
                if(renderer!=null && renderer.Size!=ClientSize)ReleaseRenderer();
                renderer??=new CompositionHud(Handle,ClientSize);
                bool prompt=locked && Prompting;
                bool moving=!prompt && slide.Observe(text,ClientRectangle);
                if(locked && text.Length==0){
                    displayedValue=value+estimate+pickup;
                    displayedEstimate=estimate+pickup>0 || pendingBox;
                }
                string styleKey=style.Encode();
                string Key(string line)=>line.Length==0?$"{styleKey}/{displayedValue}/{displayedEstimate}":"text/"+statusPx+"/"+line;
                string scene=prompt?"prompt":Key(text);
                scene+="/"+alpha;
                if(!moving && !Pulsing && lastScene==scene)return;
                renderer.Present(gpu=>{
                    if(prompt){
                        double t=Math.Clamp((Environment.TickCount64-beaconStart)/(double)Beat,0,2);
                        double glow=Pulsing?Math.Pow(Math.Sin(Math.PI*t),2):0;
                        int x=PromptX,y=Height/2;
                        gpu.Layer(0,"prompt/"+statusPx,PaintPromptText,alpha);
                        gpu.Dot(x,y,7+(int)Math.Round(6*glow),Color.DarkOrange,alpha*(float)(.28+.32*glow));
                        gpu.Dot(x,y,5,Color.DarkOrange,alpha);
                        gpu.Dot(x,y,3,Color.Orange,alpha);
                        return;
                    }
                    if(locked && text.Length==0 && style.frame)
                        gpu.Layer(0,"frame/"+styleKey,g=>CounterBackground(g,MoneyBounds,style),alpha);
                    if(!moving){
                        gpu.Layer(1,Key(text),g=>PaintLine(g,text),alpha);
                        return;
                    }
                    int height=Height;
                    var (oldY,newY)=slide.Position(height);
                    gpu.Layer(2,Key(slide.Previous),g=>PaintLine(g,slide.Previous),alpha,oldY,height);
                    gpu.Layer(1,Key(text),g=>PaintLine(g,text),alpha,newY,height);
                });
                lastScene=moving || Pulsing?null:scene;
            } catch(Exception ex){FallBack(ex);}
        }
        public void FallBack(Exception ex){
            if(failed)return;
            Failure=ex.GetType().Name+"-"+ex.HResult.ToString("X8");
            failed=true;
            ReleaseRenderer();
            // Recreate outside WM_PAINT. Keep the saved visibility, position and mode.
            if(IsHandleCreated && !Disposing)BeginInvoke(new Action(()=>{
                if(IsDisposed || Disposing)return;
                modern=false;
                ConfigureWindow();
                if(IsHandleCreated)RecreateHandle();
            }));
        }
    }
}
