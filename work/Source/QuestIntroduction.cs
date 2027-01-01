// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    static (PanelCheck tracking,PanelCheck icons) QuestOptions(Form form,int y){
        var tracking=new PanelCheck{Text="Track quests in game",Checked=setup.QuestTracking,
            AccessibleDescription="Scan quests automatically and enable the in-game helper.",
            Bounds=new(32,y,476,73)};
        var icons=new PanelCheck{Text="Quest item icons",Checked=setup.QuestIcons,Bounds=new(32,y+75,476,73)};
        void DescribeIcons(){
            icons.AccessibleDescription=tracking.Checked?"Mark quest items in loot and your stash.":
                "Icons are paused while in-game tracking is off.";
            icons.Invalidate();
        }
        DescribeIcons();
        tracking.CheckedChanged+=delegate{DescribeIcons();};
        form.Controls.AddRange([tracking,icons]);
        return (tracking,icons);
    }

    static void DrawQuestGuide(Graphics g,int top,bool compact=false,int left=0){
        Rectangle At(int x,int y,int w,int h)=>new(left+x,y,w,h);
        DashText(g,compact?"SHOW ICONS FOR":"ITEM ICONS",At(32,top+(compact?215:228),460,24),13,BookAccent,true);
        void Mark(int x,int y,string text,bool active,bool daily=false){
            y+=top;
            PaintMark(g,At(x+(daily?2:6),y+5,daily?21:13,26),active,daily);
            DashText(g,text,At(x+34,y,191,36),15,AtlasPaper);
        }
        if(compact){
            Mark(32,338,"Active",true);
            Mark(148,338,"Later",false);
            Mark(266,338,"Daily",true,true);
            DashText(g,"!",At(384,top+336,24,38),27,Color.Salmon,true,true);
            DashText(g,"Review",At(418,top+338,90,36),15,AtlasPaper);
        }else{
            Mark(32,258,"Active quest",true);
            Mark(268,258,"Needed later",false);
            Mark(32,306,"Daily quest",true,true);
            DashText(g,"!",At(268,top+304,24,38),27,Color.Salmon,true,true);
            DashText(g,"Check your stash",At(302,top+306,206,36),15,AtlasPaper);
        }
        DashBox(g,At(536,top,372,359),AtlasRail,AtlasRule,4);
        DashText(g,"IN THE GAME",At(558,top+16,320,26),13,BookAccent,true);
        void Key(string key,int y,string title,string a,string b){
            y+=top;
            DashBox(g,At(558,y,42,34),AtlasInk,AtlasRule,4);
            DashText(g,key,At(558,y,42,34),16,BookAccent,true,true);
            DashText(g,title,At(614,y,281,34),16,AtlasPaper,true);
            DashText(g,a,At(614,y+34,281,23),14,AtlasSoft);
            DashText(g,b,At(614,y+57,281,23),14,AtlasSoft);
        }
        Key("J",54,"Open your journal","Visit each tab. Scroll slowly and","pause after each scroll to sync.");
        Key("F5",154,"Rescan visible quests","If Buddy missed a quest, keep it","on screen and press F5 to retry.");
        Key("F4",254,"Toggle the quest helper","View your active quests, guides","and maps without leaving the game.");
    }

    Form QuestIntroduction(string path){
        var area=Screen.FromControl(this).WorkingArea;
        var form=ReportWindow(Brand+"  /  What's new",Math.Min(940,area.Width-32),Math.Min(504,area.Height-54));
        form.Name="TrackerSettings";
        form.AutoScroll=true;
        form.AutoScrollMinSize=new Size(910,504);
        var quests=QuestOptions(form,111);
        var keep=ReportButton(form,"Keep current",580,442,145);
        var save=ReportButton(form,"Save settings",740,442,168,true);
        form.AcceptButton=save;
        form.CancelButton=keep;
        keep.DialogResult=DialogResult.Cancel;
        save.DialogResult=DialogResult.OK;
        form.FormClosing+=(_,e)=>{
            var options=setup.Copy();
            if(form.DialogResult==DialogResult.OK){
                options.QuestTracking=quests.tracking.Checked;
                options.QuestIcons=quests.icons.Checked;
            }
            options.QuestsIntroduced=true;
            try{
                SetupStore.Save(path,options);
                setup=options;
                ApplyQuestPreferences();
            }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){
                WarnOnce("Quest settings",ex);
                if(form.DialogResult==DialogResult.OK){
                    e.Cancel=true;
                    MessageBox.Show(form,ex.Message,"Could not save preferences");
                }
            }
        };
        form.Paint+=(_,e)=>{
            var g=e.Graphics;
            // TextRenderer and GDI+ must use the same scrolled coordinates.
            var scroll=form.AutoScrollPosition;
            Rectangle At(int y,int w,int h)=>new(scroll.X+32,scroll.Y+y,w,h);
            DashText(g,"NEW IN HUNGER BUDDY",At(13,460,24),13,BookAccent,true);
            AtlasTitle(g,"Quest tracking",At(40,476,38),28);
            DashText(g,"You can always manage quests manually in the launcher.",At(80,480,25),15,AtlasSoft);
            DrawQuestGuide(g,46+scroll.Y,left:scroll.X);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,32+scroll.X,423+scroll.Y,908+scroll.X,423+scroll.Y);
            DashText(g,"Change later in Settings → Quests",At(442,500,38),14,AtlasSoft);
        };
        return form;
    }
}
