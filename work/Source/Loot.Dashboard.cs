// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    void UpdateOverview()
    {
        if(newRun==null)return;
        bool hasRaidAction=!NeedsCharacter && (reported || start!=null);
        endRaid.Visible=developerMode || (hasRaidAction && atlasDetail==null &&
            (page==0 || (page==OverviewPage && !reported)));
        newRun.Visible=developerMode;
        if(discord!=null)
            discord.Visible=!developerMode && page!=OverviewPage && (page!=0 || atlasDetail==null && !hasRaidAction);
    }
    void BuildHome()
    {
        foreach(Control c in Controls) advancedLayout.Add(c,c.Bounds);
        foreach(Control c in Controls) {
            if(!(c is Button || c is CheckBox)) continue;
            switch(c.Text) {
                case "End raid": homeLayout[c]=new Rectangle(531,120,125,38); break;
                case "New run": newRun=(Button)c; homeLayout[c]=new Rectangle(666,120,106,38); break;
            }
        }
        for(int i=0;i<reports.Length;i++) {
            var button=new RunButton();
            reports[i]=button;
            button.Click+=delegate {OpenRun(button.run);};
            Controls.Add(button);
        }
        modeButton=ActionButton("Developer options",618,603,174,delegate { SetDeveloper(!developerMode); });
        CreateNavigation();
        RefreshJournal();
        SetDeveloper(false);
        automatic.CheckedChanged+=delegate { Invalidate(); };
        hud.VisibleChanged+=delegate { if(!IsDisposed) Invalidate(); };
        runState.TextChanged+=delegate { UpdateOverview(); Invalidate(); };
        status.TextChanged+=delegate { if(!developerMode) Invalidate(new Rectangle(0,ClientSize.Height-63,ClientSize.Width,63)); };
    }
    static void JournalText(Graphics g,string value,int x,int y,int px,Color color)
    {
        using(var face=GameFace(px))
        using(var ink=new SolidBrush(color))
        using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            FaceText(g,value,face,ink,new RectangleF(x,y,0,0),fmt);
    }
    Label Heading(string text, int x, int y, int width)
    {
        var label = Caption(text, x, y, width, 22);
        label.Font = new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel);
        label.ForeColor = Gold;
        return label;
    }
}
