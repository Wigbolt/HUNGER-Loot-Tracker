// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    static readonly Color NotesCaptionInk=Color.FromArgb(26,25,23);

    static void PrintNotesClient(ref Message m){
        const int print=0x317, nonClient=2;
        if(m.Msg==print)m.LParam=(IntPtr)(m.LParam.ToInt64()&~nonClient);
    }

    void OpenLandingNotes(){
        if(landingNotesWindow is { IsDisposed:false } existing){
            if(existing.WindowState==FormWindowState.Minimized)existing.WindowState=FormWindowState.Normal;
            if(!ShowWithoutActivation)existing.Activate();
            return;
        }

        var window=new LandingNotesWindow(Screen.FromControl(this).WorkingArea,ShowWithoutActivation);
        landingNotesWindow=window;
        window.Disposed+=(_,_)=>landingNotesWindow=null;
        window.Show(this);
    }

    sealed class LandingNotesWindow:Form {
        const int CaptionHeight=36, ResizeEdge=6;
        static readonly Font TitleFace=UiFont.Pixels(39,UiFont.Weight.Bold),
            ReleaseFace=UiFont.Pixels(25,UiFont.Weight.Bold),
            NoteFace=UiFont.Pixels(16), GapFace=UiFont.Pixels(6);

        readonly bool quiet;
        readonly Label title,versions;
        readonly LandingNotesButton close;
        Rectangle document;
        public Rectangle DocumentBounds=>document;
        public readonly Panel Viewport;
        public readonly LandingNotesText Content;
        public readonly RaidScroll Track=new(){AccessibleName="Scroll patch notes"};
        public readonly NotesCaptionButton MaximizeControl=new(false), CaptionCloseControl=new(true);

        public LandingNotesWindow(Rectangle workArea,bool quiet){
            this.quiet=quiet;
            Text="Patch notes · "+Brand;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.Sizable;
            ShowInTaskbar=false;
            MinimizeBox=false;
            BackColor=AtlasInk;
            DoubleBuffered=true;
            ResizeRedraw=true;
            ThemeFrame(this);
            if(quiet)Opacity=0;

            title=new Label {
                Text="Patch notes", Font=TitleFace, ForeColor=AtlasPaper, BackColor=AtlasInk,
                TextAlign=ContentAlignment.MiddleLeft, UseMnemonic=false
            };
            versions=new Label {
                Text=LandingReleaseNotes[0].Version+"  ·  "+LandingReleaseNotes[1].Version,
                Font=LandingCopy, ForeColor=AtlasSoft, BackColor=AtlasInk,
                TextAlign=ContentAlignment.MiddleRight, UseMnemonic=false
            };
            Content=new LandingNotesText {
                AccessibleName="Full patch notes", Font=NoteFace, ForeColor=AtlasSoft, BackColor=LandingPanel,
                BorderStyle=BorderStyle.None, ReadOnly=true, DetectUrls=false, WordWrap=true,
                ScrollBars=RichTextBoxScrollBars.ForcedVertical, BulletIndent=17
            };
            // Keep the RichEdit scroll range and keyboard behavior. The viewport clips its system scrollbar.
            Viewport=new Panel { BackColor=LandingPanel, TabStop=false };
            Viewport.Controls.Add(Content);
            Content.ViewChanged=SyncTrack;
            Track.scroll=Content.ScrollTo;
            Track.MouseWheel+=(_,e)=>Content.ScrollWheel(e.Delta);
            MaximizeControl.Click+=(_,_)=>WindowState=WindowState==FormWindowState.Maximized
                ?FormWindowState.Normal:FormWindowState.Maximized;
            CaptionCloseControl.Click+=(_,_)=>Close();
            close=new LandingNotesButton("Close");
            close.Click+=(_,_)=>Close();
            Controls.AddRange(new Control[]{title,versions,Viewport,Track,close,MaximizeControl,CaptionCloseControl});

            int width=Math.Min(852,Math.Max(1,workArea.Width-24));
            int height=Math.Min(768,Math.Max(1,workArea.Height-24));
            MinimumSize=new Size(Math.Min(550,width),Math.Min(420,height));
            Bounds=new Rectangle(workArea.Left+(workArea.Width-width)/2,workArea.Top+(workArea.Height-height)/2,width,height);
            Populate();
            ActiveControl=Content;
            Resize+=(_,_)=>PlaceContent();
            PlaceContent();
        }

        void Populate(){
            void Append(string text,Font font,Color ink,bool bullet=false){
                Content.Select(Content.TextLength,0);
                Content.SelectionFont=font;
                Content.SelectionColor=ink;
                Content.SelectionBullet=bullet;
                Content.AppendText(text+"\n");
            }
            foreach(var (version,entries) in LandingReleaseNotes){
                if(Content.TextLength>0)Append("",NoteFace,AtlasSoft);
                Append(version,ReleaseFace,LandingAccent);
                Append("",GapFace,AtlasSoft);
                foreach(var (heading,entry) in entries){
                    if(heading.Length>0){
                        Append("",GapFace,AtlasSoft);
                        Append(heading,LandingItem,AtlasPaper);
                        Append("",GapFace,AtlasSoft);
                    }
                    Append(entry,NoteFace,AtlasSoft,true);
                    Append("",GapFace,AtlasSoft);
                }
            }
            Content.Select(0,0);
            Content.ScrollToCaret();
        }

        void PlaceContent(){
            const int trackGap=6, trackWidth=16;
            int width=Math.Min(770,Math.Max(1,ClientSize.Width-56-trackGap-trackWidth));
            int left=(ClientSize.Width-width-trackGap-trackWidth)/2, height=ClientSize.Height;
            document=new Rectangle(left,131,width,Math.Max(40,height-199));
            title.SetBounds(left,55,Math.Max(1,width-136),54);
            versions.SetBounds(document.Right-121,72,121,29);
            Viewport.SetBounds(left+22,document.Top+16,Math.Max(1,width-44),Math.Max(1,document.Height-32));
            int gutter=Content.Width-Content.ClientSize.Width;
            if(gutter<=0)gutter=SystemInformation.VerticalScrollBarWidth;
            Content.SetBounds(0,0,Viewport.Width+gutter,Viewport.Height);
            Track.SetBounds(document.Right+trackGap,Viewport.Top,trackWidth,Viewport.Height);
            close.SetBounds(document.Right-98,height-52,98,34);
            CaptionCloseControl.SetBounds(ClientSize.Width-44,5,39,26);
            MaximizeControl.SetBounds(ClientSize.Width-84,5,39,26);
            MaximizeControl.SetRestoring(WindowState==FormWindowState.Maximized);
            SyncTrack();
        }

        void SyncTrack(){
            if(!Content.IsHandleCreated || Disposing || Track.IsDisposed)return;
            var (position,total,capacity)=Content.ScrollMetrics();
            Track.Visible=total>capacity;
            if((Track.first,Track.total,Track.capacity)==(position,total,capacity))return;
            (Track.first,Track.total,Track.capacity)=(position,total,capacity);
            Track.Invalidate();
        }

        protected override void WndProc(ref Message m){
            const int calculateClientArea=0x83, hitTest=0x84;
            PrintNotesClient(ref m);
            if(m.Msg==calculateClientArea){
                // Retain the sizing style and use its whole client area for the custom caption.
                if(IsZoomed(m.HWnd)){
                    var native=Marshal.PtrToStructure<NativeRect>(m.LParam);
                    var work=Screen.FromRectangle(Rectangle.FromLTRB(native.left,native.top,native.right,native.bottom)).WorkingArea;
                    Marshal.StructureToPtr(new NativeRect { left=work.Left,top=work.Top,right=work.Right,bottom=work.Bottom },
                        m.LParam,false);
                }
                m.Result=IntPtr.Zero;
                return;
            }
            if(m.Msg==hitTest){
                long packed=m.LParam.ToInt64();
                var point=PointToClient(new Point(unchecked((short)packed),unchecked((short)(packed>>16))));
                if(ClientRectangle.Contains(point)){
                    m.Result=(IntPtr)CaptionHit(point);
                    return;
                }
            }
            base.WndProc(ref m);
        }

        int CaptionHit(Point point){
            const int client=1, caption=2, left=10, right=11, top=12,
                topLeft=13, topRight=14, bottom=15, bottomLeft=16, bottomRight=17;
            if(WindowState==FormWindowState.Normal){
                bool atLeft=point.X<ResizeEdge, atRight=point.X>=ClientSize.Width-ResizeEdge;
                if(point.Y<ResizeEdge)return atLeft?topLeft:atRight?topRight:top;
                if(point.Y>=ClientSize.Height-ResizeEdge)return atLeft?bottomLeft:atRight?bottomRight:bottom;
                if(atLeft)return left;
                if(atRight)return right;
            }
            return point.Y<CaptionHeight && point.X<ClientSize.Width-84?caption:client;
        }

        [DllImport("user32.dll")]
        [return:MarshalAs(UnmanagedType.Bool)]
        static extern bool IsZoomed(IntPtr window);

        protected override bool ShowWithoutActivation=>quiet;
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
            if(keyData!=Keys.Escape)return base.ProcessCmdKey(ref msg,keyData);
            Close();
            return true;
        }

        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;
            using var caption=new SolidBrush(NotesCaptionInk);
            g.FillRectangle(caption,0,0,ClientSize.Width,CaptionHeight);
            using var rule=new Pen(LandingRule);
            g.DrawLine(rule,0,CaptionHeight-1,ClientSize.Width,CaptionHeight-1);
            DashText(g,Text,new Rectangle(15,0,Math.Max(1,ClientSize.Width-105),CaptionHeight),13,AtlasSoft);
            DashBox(g,document,LandingPanel,LandingEdge,6);
            using var accent=new Pen(LandingAccent,2);
            g.DrawLine(accent,document.Left+1,51,document.Left+28,51);
        }
    }
    sealed class NotesCaptionButton:LandingControl {
        readonly bool close;
        bool restoring;

        public NotesCaptionButton(bool close){
            this.close=close;
            SetRestoring(false);
        }

        public void SetRestoring(bool restore){
            restoring=restore;
            Text=close?"Close":restore?"Restore":"Maximize";
            AccessibleName=Text+" patch notes window";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var fill=Hot?(close?Color.FromArgb(107,52,43):Color.FromArgb(54,48,38)):NotesCaptionInk;
            g.Clear(fill);
            using var stroke=new Pen(AtlasPaper,1);
            int x=Width/2,y=Height/2;
            if(close){
                g.DrawLine(stroke,x-5,y-5,x+5,y+5);
                g.DrawLine(stroke,x+5,y-5,x-5,y+5);
            }else if(restoring){
                g.DrawRectangle(stroke,x-2,y-6,8,8);
                using var background=new SolidBrush(fill);
                g.FillRectangle(background,x-5,y-3,9,9);
                g.DrawRectangle(stroke,x-5,y-3,8,8);
            }else{
                g.DrawRectangle(stroke,x-5,y-5,10,10);
            }
            DrawFocus(g);
        }
    }

    sealed class LandingNotesText:RichTextBox {
        const int VerticalBar=1, MouseWheelMessage=0x20A, VerticalScrollMessage=0x115,
            GetScrollPosition=0x4DD, SetScrollPosition=0x4DE;
        int wheelRemainder;
        public Action ViewChanged;

        [StructLayout(LayoutKind.Sequential)]
        struct ScrollInfo {
            public uint Size,Mask;
            public int Min,Max;
            public uint Page;
            public int Position,TrackPosition;
        }

        [DllImport("user32.dll")]
        [return:MarshalAs(UnmanagedType.Bool)]
        static extern bool GetScrollInfo(IntPtr handle,int bar,ref ScrollInfo info);

        [DllImport("user32.dll",EntryPoint="SendMessageW")]
        static extern IntPtr NotesMessage(IntPtr handle,int message,IntPtr wp,IntPtr lp);

        [DllImport("user32.dll",EntryPoint="SendMessageW")]
        static extern IntPtr NotesMessage(IntPtr handle,int message,IntPtr wp,ref Point point);

        public (int Position,int Total,int Capacity) ScrollMetrics(){
            const uint rangePageAndPosition=7;
            var info=new ScrollInfo { Size=(uint)Marshal.SizeOf<ScrollInfo>(),Mask=rangePageAndPosition };
            if(!GetScrollInfo(Handle,VerticalBar,ref info))return (0,0,0);
            // A forced native scrollbar can report the old page after the viewport grows.
            if(TextLength>2){
                var origin=Point.Empty;
                NotesMessage(Handle,GetScrollPosition,IntPtr.Zero,ref origin);
                int lastLine=GetPositionFromCharIndex(TextLength-3).Y;
                if(lastLine>=0 && origin.Y+lastLine+Font.Height<=ClientSize.Height)
                    return (0,0,0);
            }
            return (info.Position-info.Min,info.Max-info.Min+1,(int)info.Page);
        }

        public void ScrollTo(int position){
            var point=new Point(0,Math.Max(0,position));
            NotesMessage(Handle,SetScrollPosition,IntPtr.Zero,ref point);
        }

        public void ScrollWheel(int delta){
            int increment=SystemInformation.MouseWheelScrollDelta;
            wheelRemainder+=delta;
            int steps=wheelRemainder/increment;
            wheelRemainder%=increment;
            int lines=SystemInformation.MouseWheelScrollLines;
            // Forward wheel input over the external track using the native edit's line or page commands.
            int command=(lines<0?2:0)+(steps<0?1:0);
            int count=Math.Abs(steps)*Math.Max(1,lines);
            if(lines==0)return;
            for(int i=0;i<count;i++)NotesMessage(Handle,VerticalScrollMessage,(IntPtr)command,IntPtr.Zero);
        }

        protected override void WndProc(ref Message m){
            const int size=0x5, paint=0xF, keyDown=0x100, scrollCaret=0xB7;
            PrintNotesClient(ref m);
            base.WndProc(ref m);
            if(m.Msg is size or paint or keyDown or VerticalScrollMessage or scrollCaret or MouseWheelMessage or SetScrollPosition)
                ViewChanged?.Invoke();
        }
    }
}
