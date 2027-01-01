// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Loot
{
    static void SettingText(Graphics g,string value,Rectangle bounds,int pixels,Color color,bool title=false,bool bold=false)
    {
        using var font=PanelFont(g,pixels,title||bold?UiFont.Weight.Bold:UiFont.Weight.Regular);
        TextRenderer.DrawText(g,value,font,bounds,color,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|
            TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }

    static void PaintSettingSwitch(PanelCheck toggle,Graphics g)
    {
        bool on=toggle.Checked;
        bool muted=!toggle.Enabled;
        bool hot=toggle.Focused || toggle.ClientRectangle.Contains(toggle.PointToClient(Cursor.Position));
        int w=toggle.Width,h=toggle.Height;
        g.Clear(toggle.Parent.BackColor);
        if(toggle.AccessibleDescription!=null){
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,0,h-1,w,h-1);
            bool details=toggle.AccessibleDescription.Length>0;
            DashText(g,toggle.Text,new(0,details?9:0,w-60,details?26:h),16,muted?AtlasSoft:hot?BookAccent:AtlasPaper,true);
            if(details)DashText(g,toggle.AccessibleDescription,new(0,36,w-54,26),14,AtlasSoft);
        }else AtlasText(g,toggle.Text,new Rectangle(13,0,w-70,h),15,hot?Color.White:AtlasPaper);
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int x=w-46,y=h/2-10;
        using var track=new SolidBrush(muted?AtlasRule:on?(hot?Color.Wheat:AtlasGold):(hot?Color.FromArgb(107,105,98):Color.FromArgb(76,75,71)));
        using var knob=new SolidBrush(muted?AtlasSoft:on?AtlasRail:AtlasPaper);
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
            using var shade=new LinearGradientBrush(ClientRectangle,Color.FromArgb(190,20,20,18),Color.Transparent,0f);
            g.FillRectangle(shade,ClientRectangle);
            AtlasTitle(g,"In-game display",new(20,10,295,31),23);
            DashText(g,"Adjust your counter, text and loot gains.",new(20,42,315,20),14,AtlasPaper);
            PaintLauncherButton(g,new(20,74,171,35),Text,hot,true,true);
            var state=g.Save();
            float scale=Math.Min(1f,270f/style.HudWidth);
            g.TranslateTransform(Width-163-style.HudWidth*scale/2,(Height-style.HudHeight*scale)/2);
            g.ScaleTransform(scale,scale);
            CounterBackground(g,new Rectangle(0,0,style.HudWidth,style.HudHeight),style);
            DrawMoney(g,12477,false,style.HudWidth,style.HudHeight,style);
            g.Restore(state);
            if(hot)g.DrawRectangle(Pens.Wheat,0,0,Width-1,Height-1);
        }
    }

    Form SettingsWindow()
    {
        var area=Screen.FromControl(this).WorkingArea;
        var dialog=ReportWindow(Brand+"  /  Settings",Math.Min(724,area.Width-32),Math.Min(654,area.Height-54));
        dialog.Name="TrackerSettings";
        dialog.BackColor=AtlasInk;
        dialog.AutoScroll=true;
        dialog.AutoScrollMinSize=new Size(698,654); // Leave the right margin for the vertical scrollbar.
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
            void Heading(string label,int x,int y,int size=21)=>
                AtlasTitle(g,label,new(x,y,300,36),size);
            Heading("Settings",26,9,28);
            Heading("Diagnostics",26,451);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,26,585,698,585);
            SettingText(g,"Ctrl + F10 saves recent views for up to 60 seconds after closing an inventory or chest.",
                new(26,527,672,21),14,AtlasSoft);
            SettingText(g,"Repeated errors also save local images. Other windows may be visible.",
                new(26,550,672,20),14,AtlasSoft);
        };
        string[] details={"Visibility, prices and loot gains","Crafting Assistant, hints, wishlist and stash shortcuts",
            "Choose which recipes appear","Market data, F7 and bid hints","Auto start, auto end, match alerts and sound",
            "Journal scans, F4 helper and quest item icons"};
        for(int i=0;i<SetupPages.Length;i++){
            int page=i;
            var link=new SetupLink{Text=SetupPages[i],Detail=details[i],AccessibleDescription=details[i],
                Bounds=new(26,190+41*i,672,41)};
            dialog.Controls.Add(link);
            link.Click+=delegate{
                using var editor=WelcomeWindow(false,initialPage:page);
                editor.ShowDialog(dialog);
                hero.style=hud.style;
                hero.Invalidate();
            };
        }
        var capture=new PanelCheck{Text="Save issue screenshots this session",Checked=captureIssues.Checked,Bounds=new(13,484,455,37)};
        capture.CheckedChanged+=delegate{captureIssues.Checked=capture.Checked;};
        dialog.Controls.Add(capture);
        ReportButton(dialog,"Open diagnostics",518,484,180).Click+=delegate { OpenDiagnostics(); };
        ReportButton(dialog,"Updates",26,599,119).Click+=delegate { ShowUpdates(); };
        ReportButton(dialog,"Developer options",158,599,181).DialogResult=DialogResult.Retry;
        ReportButton(dialog,"Preview gains",352,599,146).Click+=delegate { PreviewGains(); };
        var close=ReportButton(dialog,"Done",572,599,126,true);
        close.DialogResult=DialogResult.OK;
        dialog.CancelButton=close;
        return dialog;
    }
}
