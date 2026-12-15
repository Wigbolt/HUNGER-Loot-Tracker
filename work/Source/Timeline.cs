// SPDX-License-Identifier: GPL-3.0-only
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
        using(var dialog=ReportWindow("Loot timeline   /   "+RunStamp(run,true),600,432)) {
            var list=new ListBox { Bounds=new Rectangle(20,54,560,308),BackColor=Surface,ForeColor=Paper,
                DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=30,BorderStyle=BorderStyle.None };
            dialog.Controls.Add(list);
            dialog.Paint+=delegate(object sender,PaintEventArgs e) {
                JournalText(e.Graphics,"Observed inventory changes",20,27,19,Gold);
                JournalText(e.Graphics,"A loss can mean use, a drop or a missed scan.",20,395,14,Muted);
            };
            list.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
                if(e.Index<0) return;
                string row=(string)list.Items[e.Index];
                e.DrawBackground();
                int y=e.Bounds.Top+15;
                JournalText(e.Graphics,row.Substring(0,8),10,y,14,Muted);
                JournalText(e.Graphics,row.Substring(12),108,y,15,row[12]=='-'?Color.LightSalmon:Paper);
            };
            if(rows.Count==0) rows.Add("            No changes available in the local log.");
            list.Items.AddRange(rows.ToArray());
            var close=ReportButton(dialog,"Close",462,376,118);
            close.DialogResult=DialogResult.Cancel;
            dialog.CancelButton=close;
            dialog.ShowDialog(owner);
        }
    }
}
