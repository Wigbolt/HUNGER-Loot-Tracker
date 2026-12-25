// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Loot
{
    // Use observed combined counts, not receipt animations. Moving a stack
    // between backpack and belt leaves its combined count unchanged.
    static List<string> Timeline(TextReader reader)
    {
        var events=new List<string>();
        string stamp=null,line;
        while((line=reader.ReadLine())!=null) {
            if(line.Length>=19 && line[10]==' ' && line[13]==':' && line[16]==':') {
                if(line.Contains("  REPORT ")) break;
                stamp=line.Contains("  AUTO  ") ? line.Substring(11,8) : null;
                continue;
            }
            if(stamp==null) continue;
            if(line.StartsWith("  ADDED +") || line.StartsWith("  REMOVED -")) {
                int first=line.IndexOf(' ',2)+1;
                int end=line.LastIndexOf(" (",StringComparison.Ordinal);
                if(end>first) events.Add(stamp+"    "+line.Substring(first,end-first));
            } else if(line.StartsWith("  CHANGE  pouch=")) {
                int first=line.IndexOf('=')+1;
                int end=line.IndexOf('c',first);
                long delta;
                if(end>first && long.TryParse(line.Substring(first,end-first),out delta) && delta!=0)
                    events.Add(stamp+"    "+(delta>0?"+":"")+delta+"c  Coin pouch");
            }
        }
        return events;
    }

    void ShowTimeline(Form owner,Expedition run)
    {
        if(run==null || Path.GetFileName(run.id)!=run.id) return;
        var rows=new List<string>();
        try {
            string path=Path.Combine(Path.GetDirectoryName(reportFolder),"Logs",run.id+".txt");
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
            using(var reader=new StreamReader(file)) rows=Timeline(reader);
        } catch(IOException) { }
          catch(UnauthorizedAccessException) { }
        using(var dialog=ReportWindow("Loot timeline   /   "+RunStamp(run,true),674,508)) {
            var list=new ListBox { Bounds=new Rectangle(24,92,626,342),BackColor=AtlasRail,ForeColor=AtlasPaper,
                DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=38,BorderStyle=BorderStyle.None,AccessibleName="Inventory changes" };
            dialog.Controls.Add(list);
            dialog.Paint+=delegate(object sender,PaintEventArgs e) {
                var g=e.Graphics;
                AtlasTitle(g,"Loot timeline",new(24,13,310,45),29);
                DashText(g,RunStamp(run,true),new(340,15,310,42),15,AtlasSoft,false,false,true);
                AtlasLabel(g,"TIME",new(38,60,90,25),12,AtlasGold,1.3f);
                AtlasLabel(g,"INVENTORY CHANGE",new(142,60,320,25),12,AtlasGold,1.3f);
                DashText(g,"A loss can mean use, a drop or a missed scan.",new(24,451,482,36),15,AtlasSoft);
                if(rows.Count==0)DashText(g,"No changes available in the local log.",list.Bounds,16,AtlasSoft,false,true);
            };
            list.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0 || e.Index>=list.Items.Count)return;
                string row=(string)list.Items[e.Index];
                int y=e.Bounds.Top;
                var g=e.Graphics;
                using var bg=new SolidBrush((e.State & DrawItemState.Selected)!=0?Color.FromArgb(59,49,35):AtlasRail);
                using var rule=new Pen(AtlasRule);
                g.FillRectangle(bg,e.Bounds);
                g.DrawLine(rule,0,y,e.Bounds.Width,y);
                DashText(g,row.Substring(0,8),new(14,y,92,38),14,AtlasSoft);
                AtlasText(g,row.Substring(12),new(118,y,e.Bounds.Width-132,38),15,
                    row[12]=='-'?Color.FromArgb(237,171,153):Color.FromArgb(165,214,179));
            };
            list.Visible=rows.Count>0;
            list.Items.AddRange(rows.ToArray());
            var close=ReportButton(dialog,"Close",532,450,118,true);
            close.DialogResult=DialogResult.Cancel;
            dialog.CancelButton=close;
            dialog.ShowDialog(owner);
        }
    }
}
