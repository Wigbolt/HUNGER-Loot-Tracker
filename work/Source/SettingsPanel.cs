// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Loot
{
    static void SettingText(Graphics g,string value,Rectangle bounds,int pixels,Color color,bool title=false,bool bold=false)
    {
        using var font=new Font(title?"Georgia":"Segoe UI",pixels,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        TextRenderer.DrawText(g,value,font,bounds,color,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|
            TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }

    static void PaintSettingSwitch(PanelCheck toggle,Graphics g)
    {
        bool on=toggle.Checked;
        bool hot=toggle.Focused || toggle.ClientRectangle.Contains(toggle.PointToClient(Cursor.Position));
        int w=toggle.Width,h=toggle.Height;
        g.Clear(toggle.Parent.BackColor);
        SettingText(g,toggle.Text,new Rectangle(13,0,w-70,h),15,hot?Color.White:Paper);
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int x=w-46,y=h/2-10;
        using var track=new SolidBrush(on?(hot?Color.Wheat:Gold):(hot?Color.FromArgb(116,110,100):Color.FromArgb(84,78,72)));
        using var knob=new SolidBrush(on?Color.FromArgb(42,30,17):Paper);
        g.FillRectangle(track,x+10,y,17,20);
        g.FillEllipse(track,x,y,20,20);
        g.FillEllipse(track,x+17,y,20,20);
        g.FillEllipse(knob,x+(on?20:3),y+3,14,14);
        g.Restore(state);
        if(toggle.Focused)g.DrawLine(Pens.Wheat,13,h-2,w-9,h-2);
    }

    sealed class SettingsHero : Button
    {
        public HudStyle style;
        public SettingsHero()
        {
            Text="Customize HUD";
            Cursor=Cursors.Hand;
            FlatStyle=FlatStyle.Flat;
            DoubleBuffered=true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            Banner(g,ClientRectangle);
            SettingText(g,"In-game display",new Rectangle(20,10,295,31),21,Paper,true);
            SettingText(g,"Adjust your counter, text and loot gains.",new Rectangle(20,42,315,20),14,Paper);
            var button=new Rectangle(20,74,186,35);
            using(var brass=new SolidBrush(hot?Color.Wheat:Gold))g.FillRectangle(brass,button);
            SettingText(g,Text,new Rectangle(36,74,145,35),15,Color.FromArgb(36,26,17),false,true);
            using(var pen=new Pen(Color.FromArgb(36,26,17),1.6f))
                g.DrawLines(pen,new[]{new Point(182,86),new Point(187,91),new Point(182,96)});
            var state=g.Save();
            float scale=Math.Min(1f,270f/style.HudWidth);
            g.TranslateTransform(Width-163-style.HudWidth*scale/2,(Height-style.HudHeight*scale)/2);
            g.ScaleTransform(scale,scale);
            if(style.frame)SlotFrame(g,new Rectangle(0,0,style.HudWidth,style.HudHeight));
            DrawMoney(g,12477,false,style.HudWidth,style.HudHeight,style);
            g.Restore(state);
            if(hot)g.DrawRectangle(Pens.Wheat,0,0,Width-1,Height-1);
        }
    }

    Form SettingsWindow()
    {
        var area=Screen.FromControl(this).WorkingArea;
        var dialog=ReportWindow("HUNGER  /  Settings",Math.Min(724,area.Width-32),Math.Min(566,area.Height-54));
        dialog.Name="TrackerSettings";
        dialog.BackColor=Color.FromArgb(24,22,20);
        dialog.AutoScroll=true;
        dialog.AutoScrollMinSize=new Size(706,560);
        var hero=new SettingsHero { Bounds=new Rectangle(26,55,672,124),style=hud.style };
        dialog.Controls.Add(hero);
        hero.Click+=delegate {
            using(var editor=StyleDialog())editor.ShowDialog(dialog);
            hero.style=hud.style;
            hero.Invalidate();
            Invalidate();
        };
        dialog.Paint+=(_,e)=>{
            var g=e.Graphics;
            g.TranslateTransform(dialog.AutoScrollPosition.X,dialog.AutoScrollPosition.Y);
            void Heading(string label,int x,int y,int size=19)=>
                SettingText(g,label,new Rectangle(x,y,300,32),size,Paper,true);
            Heading("Settings",26,12,25);
            Heading("Loot display",26,196);
            Heading("Raid detection",380,196);
            SettingText(g,"English UI",new Rectangle(595,196,110,32),14,Muted);
            Heading("Diagnostics",26,372);
            using var rule=new Pen(Color.FromArgb(65,57,47));
            g.DrawLine(rule,353,202,353,344);
            foreach(int y in new[]{359,490})g.DrawLine(rule,26,y,698,y);
            SettingText(g,"Ctrl + F10 saves recent views for up to 60 seconds after closing an inventory or chest.",
                new Rectangle(26,440,672,21),14,Muted);
            SettingText(g,"Repeated errors also save local images. Other windows may be visible.",
                new Rectangle(26,462,672,20),14,Muted);
        };
        void Switch(CheckBox source,Rectangle bounds,string label=null)
        {
            var toggle=new PanelCheck { Text=label??source.Text,Checked=source.Checked,Bounds=bounds };
            toggle.CheckedChanged+=delegate { source.Checked=toggle.Checked; };
            dialog.Controls.Add(toggle);
        }
        Switch(showPrices,new Rectangle(13,230,322,37));
        Switch(hoverEnabled,new Rectangle(13,268,322,37),craftHints.Count>0?"Hover prices and recipes":null);
        Switch(showGain,new Rectangle(13,306,322,37));
        AddStartSetting(dialog);
        dialog.Controls[dialog.Controls.Count-1].SetBounds(367,230,340,37);
        AddAutoReportSetting(dialog);
        dialog.Controls[dialog.Controls.Count-1].SetBounds(367,268,340,37);
        var alerts=new PanelCheck { Text="Match alerts after Alt+Tab",Checked=matchAlerts,
            Bounds=new Rectangle(367,306,340,37),
            AccessibleDescription="Checks the HUNGER window while queued with Auto raid start." };
        dialog.Controls.Add(alerts);
        dialog.FormClosing+=delegate {
            if(alerts.Checked==matchAlerts)return;
            try {
                if(alerts.Checked)File.Delete(AlertsOff);
                else {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AlertsOff));
                    File.WriteAllText(AlertsOff,"off");
                }
                matchAlerts=alerts.Checked;
                if(!matchAlerts)watch?.Cancel();
            } catch(Exception ex) { MessageBox.Show(dialog,ex.Message,"Could not save match alerts"); }
        };
        var preview=ReportButton(dialog,"Preview gains",197,194,129);
        preview.Height=31;
        preview.Click+=delegate { PreviewGains(); };
        Switch(captureIssues,new Rectangle(13,401,455,37),"Save issue screenshots this session");
        ReportButton(dialog,"Open diagnostics",518,393,180).Click+=delegate { OpenDiagnostics(); };
        ReportButton(dialog,"Updates",26,507,119).Click+=delegate { ShowUpdates(); };
        ReportButton(dialog,"Developer options",158,507,181).DialogResult=DialogResult.Retry;
        ReportButton(dialog,"Quick setup",351,507,146).Click+=delegate { ShowWelcome(dialog,false);hero.style=hud.style;hero.Invalidate(); };
        var close=ReportButton(dialog,"Done",572,507,126,true);
        close.DialogResult=DialogResult.OK;
        dialog.CancelButton=close;
        return dialog;
    }
}
