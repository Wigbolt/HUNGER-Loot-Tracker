// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Graphics.Imaging;

partial class Loot {
    sealed record Destination(int Step,int Zone,int X,int Y);
    static bool HasQuestMap(string id)=>id!=null && destinations.ContainsKey(id);
    static RouteView QuestMap(string id,Action close,Action exit=null)=>new RouteView(id,close,exit??close){Dock=DockStyle.Fill};
    sealed partial class RouteView:Control,IMessageFilter {
        readonly string id;
        readonly Destination[] points;
        readonly Action close,exit;
        readonly List<(Rectangle box,Action run)> buttons=new();
        static readonly string[] maps=["sarlat-farm.webp?v=908070a4","jacques-bridge.webp?v=21f202c6","sombre-forest.webp?v=e91a13ee"];
        static readonly string[] titles=["Sarlat Farm","Jacques Bridge","Sombre Forest"];
        static readonly HttpClient client=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
            DefaultRequestHeaders={{"User-Agent","HUNGER-Buddy/1.0"}},Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=24*1024*1024};
        // One 2048px texture per area, shared for the lifetime of Buddy. Shared by the preview and full map.
        static readonly Dictionary<int,Task<Bitmap>> textures=new();
        int index,zoomLevel;
        int scale=>1<<zoomLevel;
        internal Exception Failure=>textures.GetValueOrDefault(Target.Zone)?.Exception;
        internal bool Ready=>textures.TryGetValue(Target.Zone,out var task) && task.IsCompletedSuccessfully;
        Destination Target=>points[index];
        public RouteView(string id,Action close,Action exit){
            this.id=id;this.close=close;this.exit=exit;
            points=destinations[id].OrderBy(p=>p.Step).ToArray();
            DoubleBuffered=true;
            SetStyle(ControlStyles.Selectable,false);TabStop=false;
            BackColor=Color.FromArgb(29,28,26);
        }
        internal static async Task<Bitmap> Fetch(int zone){
            byte[] data=await client.GetByteArrayAsync("https://www.hunger-companion.com/media/maps/"+maps[zone]).ConfigureAwait(false);
            using var source=new MemoryStream(data);
            using var stream=source.AsRandomAccessStream();
            var reader=await BitmapDecoder.CreateAsync(stream);
            if(reader.PixelWidth!=4096 || reader.PixelHeight!=4096)throw new InvalidDataException();
            var pixels=await reader.GetPixelDataAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Straight,
                new BitmapTransform{ScaledWidth=2048,ScaledHeight=2048},ExifOrientationMode.IgnoreExifOrientation,ColorManagementMode.DoNotColorManage);
            var bytes=pixels.DetachPixelData();
            var image=new Bitmap(2048,2048,PixelFormat.Format32bppRgb);
            var buf=image.LockBits(new Rectangle(0,0,2048,2048),ImageLockMode.WriteOnly,image.PixelFormat);
            try{Marshal.Copy(bytes,0,buf.Scan0,bytes.Length);}
            finally{image.UnlockBits(buf);}
            return image;
        }
        protected override void OnHandleCreated(EventArgs e){
            base.OnHandleCreated(e);
            Application.AddMessageFilter(this);
            LoadZone();
        }
        protected override void OnHandleDestroyed(EventArgs e){
            Application.RemoveMessageFilter(this);
            base.OnHandleDestroyed(e);
        }
        int wheelRemainder;
        void SetZoom(int level){
            zoomLevel=Math.Clamp(level,0,2);
            Invalidate();
        }
        void Zoom(int delta){
            wheelRemainder+=delta;
            int steps=wheelRemainder/120;
            wheelRemainder%=120;
            if(steps!=0)SetZoom(zoomLevel+steps);
        }
        const int MapHeader=56;
        float MapUnit=>Math.Min(Width/760f,Height/(470f+MapHeader));
        int MapSide(float unit)=>Math.Min((int)(Width/unit)-300,(int)(Height/unit)-MapHeader-28);
        bool WheelInMap(Point point,int delta){
            float unit=MapUnit;
            if(unit<=0)return false;
            int side=MapSide(unit);
            if(!new RectangleF(14*unit,(14+MapHeader)*unit,side*unit,side*unit).Contains(point))return false;
            Zoom(delta);
            return true;
        }
        internal bool WheelAt(Point screen,int delta)=>Visible && IsHandleCreated && WheelInMap(PointToClient(screen),delta);
        // Windows may address the wheel to a focused sibling. Only intercept our own form.
        public bool PreFilterMessage(ref Message msg){
            if(msg.Msg==0x100 && msg.WParam.ToInt32()==(int)Keys.Escape && Visible &&
                FindForm() is not RecipeBook && Control.FromChildHandle(msg.HWnd)?.FindForm()==FindForm()){
                exit();
                return true;
            }
            if(msg.Msg!=0x20a || !Visible || msg.HWnd==Handle ||
                Control.FromChildHandle(msg.HWnd)?.FindForm()!=FindForm())return false;
            return WheelAt(new Point(unchecked((int)msg.LParam.ToInt64())),(short)(msg.WParam.ToInt64()>>16));
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            WheelInMap(e.Location,e.Delta);
            if(e is HandledMouseEventArgs handled)handled.Handled=true;
        }
        async void LoadZone(){
            int zone=Target.Zone;
            var task=Texture(zone,true);
            try{await task;}catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
            if(!IsDisposed)Invalidate();
        }
        void SelectPoint(int next){
            index=(next+points.Length)%points.Length;
            LoadZone();Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            Cursor=buttons.Any(b=>b.box.Contains(e.Location))?Cursors.Hand:Cursors.Default;
        }
        protected override void OnMouseClick(MouseEventArgs e){
            if(e.Button==MouseButtons.Left)buttons.FirstOrDefault(b=>b.box.Contains(e.Location)).run?.Invoke();
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            buttons.Clear();
            float unit=MapUnit;
            if(unit<=0)return;
            g.ScaleTransform(unit,unit);
            int w=(int)(Width/unit),h=(int)(Height/unit)-MapHeader,side=MapSide(unit),left=side+30,r=w-left-14;
            using var font=UiFont.Pixels(15,UiFont.Weight.Semibold);
            using var heading=UiFont.Pixels(21,UiFont.Weight.Semibold);
            using var gold=new SolidBrush(AtlasGold);
            using var paper=new SolidBrush(AtlasPaper);
            using var dark=new SolidBrush(Color.FromArgb(48,44,37));
            using var rule=new Pen(Color.FromArgb(102,88,66));
            using var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            int offset=0;
            void Button(string caption,int x,int y,int width,Action run){
                var rect=new Rectangle(x,y,width,34);
                g.FillRectangle(dark,rect);g.DrawRectangle(rule,rect);
                g.DrawString(caption,font,gold,rect,format);
                buttons.Add((Rectangle.Round(new RectangleF(x*unit,(y+offset)*unit,width*unit,34*unit)),run));
            }
            Button("×",14,11,36,exit);
            g.DrawString("HUNGER Buddy",font,gold,63,18);
            g.DrawLine(rule,203,16,203,40);
            using var captionFormat=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,
                FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center};
            g.DrawString(QuestTitle(questIds.Value[id]),font,paper,new Rectangle(219,0,w-365,MapHeader),captionFormat);
            Button("Esc   Close",w-128,11,114,exit);
            g.DrawLine(rule,0,MapHeader-1,w,MapHeader-1);
            offset=MapHeader;
            g.TranslateTransform(0,offset);
            var p=Target;
            var area=new Rectangle(14,14,side,side);
            int span=4096/scale,x0=Math.Clamp(p.X-span/2,0,4096-span),y0=Math.Clamp(p.Y-span/2,0,4096-span);
            textures.TryGetValue(p.Zone,out var task);
            if(task?.IsCompletedSuccessfully==true){
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(task.Result,area,new RectangleF(x0/2f,y0/2f,span/2f,span/2f),GraphicsUnit.Pixel);
            }else{
                g.FillRectangle(dark,area);
                for(int n=1;n<8;n++){
                    int v=14+side*n/8;
                    g.DrawLine(rule,v,14,v,area.Bottom);g.DrawLine(rule,14,v,area.Right,v);
                }
            }
            g.DrawRectangle(rule,area);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            foreach(var a in points.Where(a=>a.Zone==p.Zone).OrderBy(a=>a==p)){
                float x=14+(a.X-x0)*side/(float)span,y=14+(a.Y-y0)*side/(float)span;
                if(x<area.Left || y<area.Top || x>=area.Right || y>=area.Bottom)continue;
                if(a==p){
                    using var outline=new Pen(Color.Black,3);
                    using var ring=new Pen(AtlasGold,1.5f);
                    g.DrawEllipse(outline,x-6,y-6,12,12);
                    g.DrawEllipse(ring,x-6,y-6,12,12);
                }
                g.FillEllipse(Brushes.Black,x-3,y-3,6,6);
                g.FillEllipse(a==p?gold:paper,x-2,y-2,4,4);
            }
            Button("‹  Back to quest",left,14,r,close);
            g.DrawString(titles[p.Zone],heading,paper,left,61);
            var step=points.Where(a=>a.Step==p.Step).ToArray();
            string line=$"Step {p.Step}";
            if(step.Length>1)line+="  ·  Site "+(Array.IndexOf(step,p)+1)+"/"+step.Length;
            if(stepNames.TryGetValue(id,out var names))line+="  ·  "+names[p.Step-1];
            g.DrawString(line,font,gold,new Rectangle(left,95,r,42));
            g.DrawString(guides[id].Objective,font,paper,new Rectangle(left,139,r,h-370));
            if(points.Length>1)g.DrawString($"Location {index+1} of {points.Length}",font,paper,left,h-183);
            int[] steps=points.Select(a=>a.Step).Distinct().ToArray();
            if(steps.Length>1){
                int dx=Math.Min(43,r/steps.Length);
                for(int i=0;i<steps.Length;i++){
                    int n=steps[i];
                    Button(n.ToString(),left+dx*i,h-226,dx-3,()=>SelectPoint(Array.FindIndex(points,a=>a.Step==n)));
                }
            }
            int half=(r-8)/2;
            if(points.Length>1){
                Button("‹ Previous",left,h-151,half,()=>SelectPoint(index-1));
                Button("Next ›",left+half+8,h-151,half,()=>SelectPoint(index+1));
            }
            Button("Zoom"+"   "+scale+"×",left,h-107,r,()=>{wheelRemainder=0;SetZoom((zoomLevel+1)%3);});
            g.DrawString("Scroll over the map to zoom",font,paper,
                new Rectangle(left,h-63,r,48),format);
            if(task?.IsFaulted==true || task?.IsCanceled==true)
                Button("Map offline · Retry",area.Left+side/2-102,area.Bottom-60,204,LoadZone);
            else if(task?.IsCompletedSuccessfully!=true)
                g.DrawString("Loading map…",font,gold,new Rectangle(area.Left,area.Bottom-60,side,34),format);
        }
    }
}
