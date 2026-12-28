// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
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
        static readonly Font TitleFace=new("Palatino Linotype",39,FontStyle.Bold,GraphicsUnit.Pixel),
            ReleaseFace=new("Palatino Linotype",25,FontStyle.Bold,GraphicsUnit.Pixel),
            NoteFace=new("Segoe UI",16,GraphicsUnit.Pixel), GapFace=new("Segoe UI",6,GraphicsUnit.Pixel);

        readonly bool quiet;
        readonly Label title,versions;
        readonly LandingNotesButton close;
        Rectangle document;
        public readonly RichTextBox Content;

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
            Content=new RichTextBox {
                AccessibleName="Full patch notes", Font=NoteFace, ForeColor=AtlasSoft, BackColor=LandingPanel,
                BorderStyle=BorderStyle.None, ReadOnly=true, DetectUrls=false, WordWrap=true,
                ScrollBars=RichTextBoxScrollBars.Vertical, BulletIndent=17
            };
            close=new LandingNotesButton("Close");
            close.Click+=(_,_)=>Close();
            Controls.AddRange(new Control[]{title,versions,Content,close});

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
                foreach(string entry in entries){
                    Append(entry,NoteFace,AtlasSoft,true);
                    Append("",GapFace,AtlasSoft);
                }
            }
            Content.Select(0,0);
            Content.ScrollToCaret();
        }

        void PlaceContent(){
            int width=Math.Min(770,Math.Max(1,ClientSize.Width-56));
            int left=(ClientSize.Width-width)/2, height=ClientSize.Height;
            document=new Rectangle(left,105,width,Math.Max(40,height-173));
            title.SetBounds(left,29,Math.Max(1,width-136),54);
            versions.SetBounds(document.Right-121,46,121,29);
            Content.SetBounds(left+22,document.Top+16,Math.Max(1,width-44),Math.Max(1,document.Height-32));
            close.SetBounds(document.Right-98,height-52,98,34);
        }

        protected override bool ShowWithoutActivation=>quiet;
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
            if(keyData!=Keys.Escape)return base.ProcessCmdKey(ref msg,keyData);
            Close();
            return true;
        }

        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            DashBox(e.Graphics,document,LandingPanel,LandingEdge,6);
            using var accent=new Pen(LandingAccent,2);
            e.Graphics.DrawLine(accent,document.Left+1,25,document.Left+28,25);
        }
    }
}
