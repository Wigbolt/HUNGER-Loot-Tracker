// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

partial class Loot {
    sealed class StyleButton : Button {
        public Func<bool> selected;
        public bool primary;
        public StyleButton(){DoubleBuffered=true;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;}
        protected override void OnPaint(PaintEventArgs e){
            bool on=selected?.Invoke()==true,hot=Focused||ClientRectangle.Contains(PointToClient(Cursor.Position));
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            if(!on)PaintLauncherButton(g,ClientRectangle,Text,hot,Enabled,primary);
            else{
                DashBox(g,ClientRectangle,Color.FromArgb(61,49,32),hot?Color.Wheat:AtlasGold);
                AtlasText(g,Text,ClientRectangle,15,AtlasGold,true);
            }
        }
    }

    sealed class StyleSlider : Control {
        public Func<int> read;
        public Action<int> write;
        public int low,high,step;
        public Func<int,string> format;
        public StyleSlider(){
            DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;
            AccessibleRole=AccessibleRole.Slider;
        }
        void Set(int value){
            write(Math.Clamp(value,low,high));
            AccessibleDescription=format(read());
        }
        void Track(int x)=>Set(low+step*(int)Math.Round((x-8.0)/(Width-16)*(high-low)/step));
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button==MouseButtons.Left){Focus();Capture=true;Track(e.X);}
        }
        protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Track(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
        protected override bool IsInputKey(Keys k)=>k is Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(k);
        protected override void OnKeyDown(KeyEventArgs e){
            switch(e.KeyCode){
                case Keys.Left:Set(read()-step);break;
                case Keys.Right:Set(read()+step);break;
                case Keys.Home:Set(low);break;
                case Keys.End:Set(high);break;
                default:base.OnKeyDown(e);return;
            }
            e.Handled=true;
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            AtlasText(g,Text,new(0,0,Width-90,21),15,AtlasPaper);
            DashText(g,format(read()),new(Width-90,0,90,21),14,AtlasGold,false,false,true);
            int x=8+(Width-16)*(read()-low)/(high-low);
            using var track=new SolidBrush(Color.FromArgb(79,77,70));
            using var fill=new SolidBrush(AtlasGold);
            g.FillRectangle(track,8,34,Width-16,4);
            g.FillRectangle(fill,8,34,x-8,4);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(Focused)g.DrawEllipse(Pens.Wheat,x-8,28,16,16);
            g.FillEllipse(fill,x-6,30,12,12);
        }
    }

    Form StyleDialog(){
        var area=Screen.FromControl(this).WorkingArea;
        int w=Math.Clamp(area.Width-48,760,1000),right=w-26,previewX=410,pw=right-previewX;
        var form=ReportWindow(Brand+"  /  HUD studio",w,Math.Min(604,area.Height-60));
        form.BackColor=AtlasInk;
        form.AutoScroll=true;
        form.AutoScrollMinSize=new Size(w-24,600);
        var normal=new Font("Segoe UI",14,GraphicsUnit.Pixel);
        var title=new Font("Palatino Linotype",28,FontStyle.Bold,GraphicsUnit.Pixel);
        var small=new Font("Segoe UI Semibold",12,GraphicsUnit.Pixel);
        form.Font=normal;
        form.Paint+=(_,e)=>{
            var g=e.Graphics;
            g.TranslateTransform(form.AutoScrollPosition.X,form.AutoScrollPosition.Y);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,394,22,394,494);
            g.DrawLine(rule,26,532,right,532);
        };
        var draft=HudStyle.Parse(hud.style.Encode());
        var preview=new Gain();
        preview.lines.Add(new("Gold Coin",10000));
        preview.lines.Add(new("Wooden Fork",22));
        var timer=new System.Windows.Forms.Timer();
        var sample=new PictureBox{Bounds=new Rectangle(previewX,111,pw,344)};
        form.Controls.Add(sample);
        Label LabelAt(Control parent,string text,int x,int y,int width,Font font,Color color,int height=22){
            var l=new Label{Text=text,Font=font,ForeColor=color,Bounds=new Rectangle(x,y,width,height),TextAlign=ContentAlignment.MiddleLeft};
            parent.Controls.Add(l);return l;
        }
        StyleButton ButtonAt(Control parent,string text,int x,int y,int width,Action click,Func<bool> active=null){
            var b=new StyleButton{Text=text,Bounds=new Rectangle(x,y,width,36),selected=active};
            b.Click+=delegate {click();};
            parent.Controls.Add(b);return b;
        }
        LabelAt(form,"Customize HUD",26,15,330,title,AtlasPaper,36);
        LabelAt(form,"Adjust the sample, then save to apply in game.",26,53,365,normal,AtlasSoft);
        LabelAt(form,"QUICK STYLES",previewX,17,pw,small,AtlasGold);
        LabelAt(form,"LIVE PREVIEW",previewX,84,pw,small,AtlasGold);
        var hint=LabelAt(form,"",previewX,461,pw,normal,AtlasSoft,42);
        var note=LabelAt(form,"",26,501,w-52,normal,AtlasGold,31);
        var pages=new Panel[3];
        int page=0;
        var gainDemo=ButtonAt(form,"Replay gains",right-125,461,125,delegate {
            timer.Stop();timer.Interval=draft.duration;timer.Start();sample.Invalidate();
        });
        gainDemo.BringToFront();
        hint.Width=pw-136;
        bool showing=true;
        gainDemo.Click+=delegate{showing=true;};
        timer.Tick+=delegate {timer.Stop();showing=false;sample.Invalidate();};
        var picker=QuickMenu();
        picker.Font=normal;
        StyleButton fontButton=null;
        void RefreshSample(){
            timer.Stop();showing=true;
            fontButton.Text=(draft.family==Friz?"Hunger":draft.family)+"    ▾";
            note.Text=draft.family==Friz && frizFace==null?"Hunger font unavailable. Using Palatino Linotype.":"";
            if(!overlayEnabled)note.Text="Overlay is off. Choose Overlay in the dashboard or press Ctrl + F9 to show it.";
            hint.Text=page==1?"Replay to check the display time.":page==2?"In Tab, drag the arrows to move the HUD.":"Click the eye to toggle the background.";
            form.Invalidate(true);
        }
        void Preset(int i){
            int mode=draft.mode;
            draft=i==0?new HudStyle{counter=15,spacing=7,gains=14,names=false}:
                i==1?new HudStyle{counter=21,gains=18,frame=true}:new HudStyle{counter=30,gains=25,bold=true,frame=true,opacity=100};
            draft.mode=mode;RefreshSample();
        }
        int presetWidth=(pw-12)/3;
        for(int i=0;i<3;i++){
            int index=i;
            ButtonAt(form,new[]{"Compact","Classic","Large"}[i],previewX+i*(presetWidth+6),42,presetWidth,()=>Preset(index));
            var p=pages[i]=new Panel{Bounds=new Rectangle(26,146,352,355),Visible=i==0};
            form.Controls.Add(p);
            ButtonAt(form,new[]{"Counter","Gains","Layout"}[i],26+119*i,96,113,delegate{
                page=index;for(int j=0;j<3;j++)pages[j].Visible=j==page;
                RefreshSample();
            },()=>page==index);
        }
        void Range(int tab,string text,int y,int low,int high,Func<int> read,Action<int> write,string suffix=" px",int step=1){
            var slider=new StyleSlider{Text=text,AccessibleName=text,Bounds=new Rectangle(0,y,352,46),low=low,high=high,step=step,
                read=read,write=v=>{write(v);RefreshSample();},format=v=>step==100?(v/1000d).ToString("0.0")+" s":v+suffix};
            pages[tab].Controls.Add(slider);
        }
        void Choices(int tab,string name,int y,string[] values,Func<int> read,Action<int> write){
            var p=pages[tab];
            LabelAt(p,name,0,y,352,normal,AtlasPaper);
            int pitch=358/values.Length;
            for(int i=0;i<values.Length;i++){
                int k=i;
                ButtonAt(p,values[i],i*pitch,y+27,pitch-6,()=>{write(k);RefreshSample();},()=>read()==k).AccessibleName=name+" "+values[i];
            }
        }
        LabelAt(pages[0],"Typeface",0,0,145,normal,AtlasPaper);
        fontButton=ButtonAt(pages[0],"",0,27,176,()=>picker.Show(fontButton,new Point(0,fontButton.Height)));
        foreach(string name in HudStyle.Families)
            picker.Items.Add(name==Friz?"Hunger":name,null,delegate {draft.family=name;RefreshSample();});
        ButtonAt(pages[0],"Regular",182,27,85,()=>{draft.bold=false;RefreshSample();},()=>!draft.bold);
        ButtonAt(pages[0],"Bold",273,27,79,()=>{draft.bold=true;RefreshSample();},()=>draft.bold);
        Range(0,"Text size",79,10,48,()=>draft.counter,v=>draft.counter=v);
        Range(0,"Coin size",134,70,140,()=>draft.iconPercent,v=>draft.iconPercent=v,"%");
        Range(0,"Coin spacing",189,4,28,()=>draft.spacing,v=>draft.spacing=v);
        Range(0,"Opacity",244,40,100,()=>draft.opacity,v=>draft.opacity=v,"%");
        ButtonAt(pages[0],"No background",0,310,173,()=>{draft.frame=false;RefreshSample();},()=>!draft.frame);
        ButtonAt(pages[0],"Background",179,310,173,()=>{draft.frame=true;RefreshSample();},()=>draft.frame);
        Range(1,"Gain text size",8,10,40,()=>draft.gains,v=>draft.gains=v);
        Range(1,"Display time",85,1000,6000,()=>draft.duration,v=>draft.duration=v,"",100);
        Choices(1,"Position relative to counter",164,["Below","Above"],()=>draft.above?1:0,v=>draft.above=v==1);
        Choices(1,"Show in each gain",252,["Value only","Value and item"],()=>draft.names?1:0,v=>draft.names=v==1);
        Choices(2,"Show overlay",8,["Always","Tab + loot","Tab only","Raid +"],()=>draft.mode,v=>draft.mode=v);
        Choices(2,"Raid buttons",104,HudStyle.Sides,()=>Array.IndexOf(HudStyle.Sides,draft.side),v=>draft.side=HudStyle.Sides[v]);
        LabelAt(pages[2],"Raid + shows the HUD in raids and on panels, hiding it while walking in the Château. Tab only hides container prices.",0,181,345,normal,AtlasSoft,70);
        var cancel=ButtonAt(form,"Cancel",right-254,544,106,()=>form.DialogResult=DialogResult.Cancel);
        form.CancelButton=cancel;
        ButtonAt(form,"Reset defaults",26,544,136,()=>{draft=new HudStyle();RefreshSample();});
        var save=ButtonAt(form,"Save HUD",right-136,544,136,delegate{
            try{SaveStyle(draft);ApplyStyle(draft);Invalidate();form.DialogResult=DialogResult.OK;}
            catch(Exception ex){note.Text="Could not save HUD. "+ex.Message;}
        });
        save.primary=true;form.AcceptButton=save;
        Rectangle eye=Rectangle.Empty;
        sample.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left && eye.Contains(e.Location)){draft.frame=!draft.frame;RefreshSample();}};
        sample.MouseMove+=(_,e)=>sample.Cursor=eye.Contains(e.Location)?Cursors.Hand:Cursors.Default;
        var landscape=new Bitmap(pw,sample.Height);
        using(var stream=Resource("chateau"))
        using(var scene=Image.FromStream(stream))
        using(var g=Graphics.FromImage(landscape)){
            float s=Math.Max((float)pw/scene.Width,(float)sample.Height/scene.Height);
            g.DrawImage(scene,pw-scene.Width*s,0,scene.Width*s,scene.Height*s);
            using var tint=new SolidBrush(Color.FromArgb(86,12,9,7));
            g.FillRectangle(tint,sample.ClientRectangle);
        }
        sample.Image=landscape;
        sample.Paint+=(_,e)=>{
            var g=e.Graphics;
            bool above=draft.side=="Above" && !draft.above;
            bool left=draft.side=="Left" || (draft.side=="Above" && draft.above);
            int width=Math.Max(draft.HudWidth,draft.names?draft.PopupWidth:0);
            int span=left?width+246:Math.Max(width,draft.HudWidth+(above?0:246));
            float zoom=Math.Min(1f,(pw-28f)/span);
            int height=draft.HudHeight+2*draft.Row+14+(above?38:0);
            float dx=(pw-span*zoom)/2,dy=(sample.Height-height*zoom)/2;
            g.TranslateTransform(dx,dy);g.ScaleTransform(zoom,zoom);
            var h=new Rectangle(left?246:0,draft.above?2*draft.Row+12:above?38:0,draft.HudWidth,draft.HudHeight);
            var pos=draft.Buttons(h,new Rectangle(0,-400,span+246,1000));
            PaintAction(g,new Rectangle(pos.X,pos.Y,94,30),"End raid",false);
            PaintAction(g,new Rectangle(pos.X+100,pos.Y,78,30),"New run",false);
            PaintAction(g,new Rectangle(pos.X+184,pos.Y,54,30),"Hide",false);
            using var counter=new Bitmap(h.Width,h.Height);
            using(var target=Graphics.FromImage(counter)){
                CounterBackground(target,new Rectangle(Point.Empty,h.Size),draft);
                DrawMoney(target,34218,false,h.Width,h.Height,draft);
            }
            using var alpha=new ImageAttributes();
            alpha.SetColorMatrix(new ColorMatrix{Matrix33=draft.opacity/100f});
            g.DrawImage(counter,h,0,0,h.Width,h.Height,GraphicsUnit.Pixel,alpha);
            PaintHudControl(g,new Rectangle(h.Left+14,h.Top+3,24,22),draft.frame,false,true);
            var icon=new Rectangle(h.Right-38,h.Top+3,24,22);
            PaintHudControl(g,icon,draft.frame,false);
            eye=Rectangle.Round(new RectangleF(dx+icon.Left*zoom,dy+icon.Top*zoom,24*zoom,22*zoom));
            if(showing){
                preview.style=draft;preview.Width=width;
                g.TranslateTransform(h.X,draft.above?h.Top-2*draft.Row-12:h.Bottom+2);
                preview.PaintLines(g);
            }
        };
        form.Disposed+=delegate{timer.Dispose();picker.Dispose();preview.Dispose();landscape.Dispose();title.Dispose();small.Dispose();normal.Dispose();};
        RefreshSample();
        return form;
    }
}
