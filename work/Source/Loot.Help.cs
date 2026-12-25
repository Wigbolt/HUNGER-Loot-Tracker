// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    void BuildHelp()
    {
        ActiveControl=atlasMenu[0];
        helpButton=ActionButton("Help",544,25,104,delegate { using var guide=GuideWindow();guide.ShowDialog(this); });
        WriteLog("DISPLAY "+DisplayLabel(Screen.PrimaryScreen.Bounds.Size));
        if(DisplayScale(Screen.PrimaryScreen.Bounds.Size)==0)
            DisplayWarning(SupportedDisplays);
    }
    Form GuideWindow()
    {
        var dialog=ReportWindow(Brand+"   /   Help and support",710,512);
        var display=DisplayLabel(Screen.PrimaryScreen.Bounds.Size);
        string info=Brand+" "+Application.ProductVersion+Environment.NewLine+
            "Primary display: "+display+Environment.NewLine+"Auto scan: "+automatic.Checked+
            "   HUD: "+hud.Visible+Environment.NewLine+"Status: "+(displayWarning.Length>0?displayWarning:
            shortcutWarning.Length>0?shortcutWarning:hoverReason=="scan-error"?"Scan error":"No display warning")+
            Environment.NewLine+"What happened: ";
        string feedback="Copy setup includes only the version, display and tracker status.";
        dialog.Paint+=delegate(object sender,PaintEventArgs e) {
            var g=e.Graphics;
            using var rule=new Pen(AtlasRule);
            AtlasTitle(g,"Help and support",new(26,15,335,45),30);
            DashText(g,Brand+"   /   "+Application.ProductVersion,new(363,20,321,32),14,AtlasSoft,false,false,true);
            DashBox(g,new(26,74,658,74),AtlasRail,AtlasRule);
            AtlasText(g,display,new(43,83,625,28),17,AtlasGold);
            DashText(g,"Use borderless fullscreen on your primary display with the English UI.",new(43,110,625,27),15,AtlasPaper);
            string[] headings={"Start tracking","Check your loot","Finish the run"};
            string[] notes={"Open Tab or a loot panel. If needed, choose New run on the overlay.",
                "Hover for prices in raids and at the Château. Ctrl + F9 toggles the overlay.",
                "Results save automatically. Press Ctrl + F11 if a result is missed."};
            for(int i=0;i<3;i++) {
                int y=161+i*65;
                AtlasLabel(g,"0"+(i+1),new(30,y,40,28),13,AtlasGold,1.5f);
                AtlasText(g,headings[i],new(75,y,609,28),17,AtlasPaper);
                DashText(g,notes[i],new(75,y+26,609,23),15,AtlasSoft);
                g.DrawLine(rule,26,y+58,684,y+58);
            }
            string warning=displayWarning.Length>0?displayWarning:shortcutWarning.Length>0?shortcutWarning:
                "If a value looks wrong, reopen your inventory and wait for a fresh scan.";
            TextRenderer.DrawText(g,warning,dialog.Font,new Rectangle(26,362,658,48),AtlasGold,
                TextFormatFlags.WordBreak|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
            DashText(g,feedback,new(26,411,658,25),14,AtlasSoft);
        };
        ReportButton(dialog,"Copy setup",26,451,143).Click+=delegate {
            try { Clipboard.SetText(info); feedback="Copied. Add what happened before sharing. No files are attached."; }
            catch { feedback="Clipboard busy. Try again."; }
            dialog.Invalidate();
        };
        ReportButton(dialog,"Copy GitHub link",180,451,190).Click+=delegate {
            try { Clipboard.SetText("https://github.com/Wigbolt"); feedback="Copied github.com/Wigbolt. Paste the link into your browser."; }
            catch { feedback="Open github.com/Wigbolt in your browser."; }
            dialog.Invalidate();
        };
        var done=ReportButton(dialog,"Close",524,451,160,true);
        done.DialogResult=DialogResult.OK;
        dialog.AcceptButton=done;
        dialog.CancelButton=done;
        return dialog;
    }
    void OpenLocalFolder(string folder)
    {
        try {
            Directory.CreateDirectory(folder);
            System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"), "\""+folder+"\"");
        } catch { MessageBox.Show(this,"Could not open the folder.",Brand); }
    }
}
