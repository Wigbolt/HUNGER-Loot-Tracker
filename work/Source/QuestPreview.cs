// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot {
    sealed partial class RouteView {
        internal static Task<Bitmap> Texture(int zone,bool retry=false){
            if(!textures.TryGetValue(zone,out var task) || retry && (task.IsFaulted || task.IsCanceled))
                textures[zone]=task=Fetch(zone);
            return task;
        }
        internal sealed class Inset {
            Task<Bitmap> pending;
            async void RefreshAfterLoad(Control owner,Task<Bitmap> task){
                pending=task;
                try{await task;}catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
                if(!owner.IsDisposed && owner.IsHandleCreated && pending==task)owner.Invalidate();
            }
            public void Draw(Control owner,Graphics g,Rectangle area,string id,int px,bool hot=false){
                var p=destinations[id].MinBy(d=>d.Step);
                var task=Texture(p.Zone);
                if(!task.IsCompleted && task!=pending)RefreshAfterLoad(owner,task);
                var state=g.Save();
                g.SetClip(area,CombineMode.Intersect);
                int pad=px,rail=Math.Min(area.Width/2,px*13);
                var terrain=new Rectangle(area.X+rail,area.Y,area.Width-rail,area.Height);
                var edge=hot?AtlasGold:Color.FromArgb(100,82,55);
                DashBox(g,area,Color.FromArgb(46,40,31),edge);
                if(task.IsCompletedSuccessfully){
                    float sw=620,sh=Math.Min(2048,sw*terrain.Height/Math.Max(1,terrain.Width));
                    float x=Math.Clamp(p.X/2f-sw/2,0,2048-sw),y=Math.Clamp(p.Y/2f-sh/2,0,2048-sh);
                    g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    g.DrawImage(task.Result,terrain,new RectangleF(x,y,sw,sh),GraphicsUnit.Pixel);
                    float cx=terrain.Left+(p.X/2f-x)*terrain.Width/sw,cy=terrain.Top+(p.Y/2f-y)*terrain.Height/sh;
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    float radius=px*.46f;
                    using var gold=new SolidBrush(AtlasGold);
                    g.FillEllipse(Brushes.Black,cx-radius,cy-radius,2*radius,2*radius);
                    g.FillEllipse(gold,cx-radius*.65f,cy-radius*.65f,radius*1.3f,radius*1.3f);
                    using var outline=new Pen(Color.FromArgb(180,48,30,10),Math.Max(1,px/10));
                    g.DrawEllipse(outline,cx-2*radius,cy-2*radius,4*radius,4*radius);
                }else DashText(g,task.IsCompleted?"Map offline":"Loading map…",terrain,px,AtlasSoft,false,true);
                using var rule=new Pen(edge);
                g.DrawRectangle(rule,area.Left,area.Top,area.Width-1,area.Height-1);
                string detail=area.Height>=px*7 && stepNames.TryGetValue(id,out var names)?names[p.Step-1]:null;
                int height=px*2+4,sub=detail==null?0:px*3/2,top=area.Top+(area.Height-height-px*2-sub)/2;
                DashText(g,titles[p.Zone],new(area.Left+pad,top,rail-pad*2,px*2),px,AtlasPaper,true);
                if(detail!=null)DashText(g,detail,new(area.Left+pad,top+px*2-px/3,rail-pad*2,sub),px-1,AtlasSoft);
                var action=new Rectangle(area.Left+pad,top+px*2+sub,rail-pad*2,height);
                DashBox(g,action,hot?AtlasPaper:AtlasGold,AtlasGold,3);
                using var line=new Pen(Color.FromArgb(45,34,18),Math.Max(1.3f,px*.105f));
                int a=action.Left+px*3/4,b=action.Top+(height-px)/2,d=px/3;
                g.DrawPolygon(line,new Point[]{new(a,b+d),new(a+d,b),new(a+2*d,b+d),new(a+3*d,b),
                    new(a+3*d,b+px),new(a+2*d,b+px+d),new(a+d,b+px),new(a,b+px+d)});
                g.DrawLine(line,a+d,b,a+d,b+px);
                g.DrawLine(line,a+2*d,b+d,a+2*d,b+px+d);
                DashText(g,"Show on map",new(a+px+px/2,action.Y,action.Width-3*px,height),px,Color.FromArgb(35,28,18),true,true);
                g.Restore(state);
            }
        }
    }
    sealed class PreviewButton:Button {
        readonly RouteView.Inset preview=new();
        public string Quest;
        public int Pixels;
        public PreviewButton(){
            DoubleBuffered=true;
            Cursor=Cursors.Hand;
            AccessibleName="Show on map";
        }
        protected override void OnPaint(PaintEventArgs e){
            if(HasQuestMap(Quest) && Width>1 && Height>1)
                preview.Draw(this,e.Graphics,ClientRectangle,Quest,Pixels,Focused || ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }
    }
}
