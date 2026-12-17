// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint hwnd,int command);

    static bool ReturnToGame(nint target,uint pid)
    {
        if(target==0 || pid==0)return false;
        GetWindowThreadProcessId(target,out var current);
        if(current!=pid || !HungerFocused(target))return false;
        if(IsIconic(target))ShowWindowAsync(target,9); // SW_RESTORE
        return GetForegroundWindow()==target || SetForegroundWindow(target);
    }

    sealed class MatchToast : Form
    {
        protected override bool ShowWithoutActivation=>true;
        protected override CreateParams CreateParams {
            get { var p=base.CreateParams; p.ExStyle|=0x08000080; return p; }
        }
        readonly Timer timeout=new(){Interval=12000};
        readonly Rectangle dismiss=new(364,5,40,40);
        readonly Func<bool> activate;
        readonly Icon crest;
        readonly string title;
        string detail;
        bool hot,overClose,pressed,downOnClose;

        public MatchToast(string title,string detail,Icon crest,Func<bool> activate)
        {
            this.title=title;
            this.detail=detail;
            this.crest=crest;
            this.activate=activate;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;
            TopMost=true;
            DoubleBuffered=true;
            Cursor=Cursors.Hand;
            AccessibleName=title;
            AccessibleDescription=detail+" Click to return to HUNGER.";
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            Bounds=new Rectangle(area.Right-424,area.Bottom-176,408,160);
            timeout.Tick+=delegate { Close(); };
            Shown+=delegate { timeout.Start(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            var scene=skyline.Value;
            int crop=Width*scene.Height/Height;
            g.DrawImage(scene,ClientRectangle,scene.Width-crop,0,crop,scene.Height,GraphicsUnit.Pixel);
            using var shade=new LinearGradientBrush(ClientRectangle,Color.FromArgb(225,17,15,12),
                Color.FromArgb(55,17,15,12),LinearGradientMode.Horizontal);
            shade.Blend=new Blend { Positions=new[]{0f,.49f,1f},Factors=new[]{0f,.15f,1f} };
            g.FillRectangle(shade,ClientRectangle);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using var rim=new Pen(hot && !overClose?Gold:Color.FromArgb(141,112,72));
            g.DrawRectangle(rim,0,0,Width-1,Height-1);
            g.DrawIcon(crest,new Rectangle(18,18,44,44));
            SettingText(g,"H U N G E R    /    LOOT TRACKER",new(76,14,280,20),12,Gold,false,true);
            SettingText(g,title,new(75,34,283,34),26,Paper,true);
            SettingText(g,detail,new(21,72,372,24),15,Paper);
            using var brass=new SolidBrush(hot && !overClose?Color.Wheat:Gold);
            g.FillRectangle(brass,21,106,202,36);
            var dark=Color.FromArgb(36,26,17);
            SettingText(g,"Return to HUNGER",new(36,106,155,36),15,dark,false,true);
            using var arrow=new Pen(dark,1.7f);
            int x=hot && !overClose?207:204;
            g.DrawLine(arrow,x-14,124,x,124);
            g.DrawLines(arrow,new[]{new Point(x-6,118),new Point(x,124),new Point(x-6,130)});
            if(overClose)g.FillEllipse(Brushes.DimGray,369,10,30,30);
            using var cross=new Pen(overClose?Color.White:Paper,1.6f);
            g.DrawLine(cross,378,19,390,31);
            g.DrawLine(cross,378,31,390,19);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool close=dismiss.Contains(e.Location);
            if(hot && close==overClose)return;
            hot=true;
            overClose=close;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hot=overClose=false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            pressed=e.Button==MouseButtons.Left;
            downOnClose=dismiss.Contains(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool click=pressed && e.Button==MouseButtons.Left && ClientRectangle.Contains(e.Location);
            pressed=false;
            if(!click || downOnClose!=dismiss.Contains(e.Location))return;
            if(downOnClose || activate()) { Close(); return; }
            detail="Couldn’t switch windows. Try Alt + Tab.";
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)timeout.Dispose();
            base.Dispose(disposing);
        }
    }

    void ShowMatchToast(nint target,uint pid,string title,string detail)
    {
        toast?.Close();
        toast=new MatchToast(title,detail,Icon,()=>ReturnToGame(target,pid));
        toast.Show();
        WriteLog("MATCH  Popup opened: "+title);
        PlayAlert();
    }
}
