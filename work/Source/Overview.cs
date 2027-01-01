// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Loot {
    static readonly Color DeathInk=Color.FromArgb(237,171,153), SuccessInk=Color.FromArgb(165,214,179),
        DashPanel=Color.FromArgb(33,31,29),DashBorder=Color.FromArgb(85,75,60),DashMuted=Color.FromArgb(195,184,167);
    static string HiddenOverlayPath=>Path.Combine(Path.GetDirectoryName(positionFile),"overlay-hidden");
    void RememberVisibility(){
        try{
            if(overlayEnabled)File.Delete(HiddenOverlayPath);
            else UserData.Write(HiddenOverlayPath,"off");
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException){WriteLog("Overlay visibility could not be saved");}
    }
    sealed class MenuColors:ProfessionalColorTable {
        public override Color ToolStripDropDownBackground=>DashPanel;
        public override Color ImageMarginGradientBegin=>DashPanel;
        public override Color ImageMarginGradientMiddle=>DashPanel;
        public override Color ImageMarginGradientEnd=>DashPanel;
        public override Color MenuBorder=>DashBorder;
        public override Color MenuItemSelected=>Color.FromArgb(78,57,36);
        public override Color MenuItemBorder=>Gold;
        public override Color CheckBackground=>DashPanel;
        public override Color CheckSelectedBackground=>DashPanel;
    }
    static ContextMenuStrip QuickMenu()=>new ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=false,
        Renderer=new ToolStripProfessionalRenderer(new MenuColors()){RoundedEdges=false},
        Font=Control.DefaultFont,BackColor=DashPanel,ForeColor=Paper,Padding=new Padding(3)};
    void OverlayMenu(){
        var menu=QuickMenu();
        void Choice(string label,int mode){
            bool active=mode<0?!overlayEnabled:overlayEnabled && hud.style.mode==mode;
            var item=new ToolStripMenuItem((active?"✓   ":"     ")+label){
                ForeColor=active?Gold:Paper,Padding=new Padding(8,6,8,6)};
            item.Click+=delegate{
                if(mode>=0){
                    var next=HudStyle.Parse(hud.style.Encode());
                    next.mode=mode;
                    try{SaveStyle(next);}
                    catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){
                        MessageBox.Show(this,"Could not save your overlay preference.","Overlay");return;
                    }
                    ApplyStyle(next);
                }
                if(overlayEnabled!=(mode>=0))Toggle();
                else { SyncOverlay(HungerFocused(GetForegroundWindow()),inventoryOpen,inContainer);Invalidate(); }
            };
            menu.Items.Add(item);
        }
        Choice("Always",0);Choice("Raid + panels",3);Choice("Inventory only",2);Choice("Inventory + loot",1);Choice("Off",-1);
        menu.Closed+=delegate {RetireDashboardMenu(this,menu);};
        var anchor=atlasMenu[3];
        menu.Show(anchor,new Point(anchor.Width,anchor.Height),ToolStripDropDownDirection.AboveRight);
    }

    static readonly Dictionary<(float,bool),Font> dashboardFonts=new();
    static void DashText(Graphics g,string text,Rectangle rect,int px,Color ink,bool bold=false,bool center=false,bool right=false){
        float size=px*PanelTextScale(g);
        if(!dashboardFonts.TryGetValue((size,bold),out var face))
            dashboardFonts[(size,bold)]=face=UiFont.Pixels(size,bold?UiFont.Weight.Bold:UiFont.Weight.Regular);
        TextRenderer.DrawText(g,text,face,rect,ink,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
            TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|
            (center?TextFormatFlags.HorizontalCenter:right?TextFormatFlags.Right:TextFormatFlags.Left));
    }
    static void DashBox(Graphics g,Rectangle bounds,Color fill,Color edge,int radius=4){
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int d=radius*2,x=bounds.X,y=bounds.Y,r=bounds.Right-1,b=bounds.Bottom-1;
        using var shape=new GraphicsPath();
        shape.AddArc(x,y,d,d,180,90);shape.AddArc(r-d,y,d,d,270,90);
        shape.AddArc(r-d,b-d,d,d,0,90);shape.AddArc(x,b-d,d,d,90,90);shape.CloseFigure();
        using var brush=new SolidBrush(fill);
        using var pen=new Pen(edge);
        g.FillPath(brush,shape);g.DrawPath(pen,shape);
        g.Restore(state);
    }
    static void PaintLauncherButton(Graphics g,Rectangle bounds,string label,bool hot,bool enabled,bool primary){
        var fill=!enabled?AtlasRail:primary?(hot?Color.FromArgb(255,205,133):AtlasGold):
            hot?Color.FromArgb(67,58,46):Color.FromArgb(48,48,45);
        var edge=!enabled?AtlasRule:primary?Color.FromArgb(255,208,139):hot?AtlasGold:Color.FromArgb(86,83,75);
        DashBox(g,bounds,fill,edge,5);
        var ink=!enabled?Color.FromArgb(144,140,132):primary?AtlasRail:hot?Color.Wheat:AtlasPaper;
        int px=bounds.Height<34?13:15;
        if(label.Length*px*.53>bounds.Width-12)px=13;
        AtlasText(g,label,bounds,px,ink,true);
    }
    sealed class RunButton:Button{
        public Expedition run;
        public RunButton(){DoubleBuffered=true;FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            if(run!=null)AtlasRow(e.Graphics,ClientRectangle,run,Focused || ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }
    }

    Button filterButton,shortcuts,bestLink;
    readonly ToolTip dashTips=new UiToolTip{InitialDelay=250,ReshowDelay=75,AutoPopDelay=10000};

    int filter;
    int hoveredBar=-1;
    static readonly string[] filters={"All results","Extracted","Died"};
    void OpenRun(Expedition run){
        if(run==null||atlasDetail!=null)return;
        try{
            var path=Path.Combine(reportFolder,run.id+".png");
            var list=LoadLoot(path,run);
            if(list==null){
                // Use the report's verified log recovery without rendering its artwork.
                var old=Expedition.Parse(run.Record());
                old.protectedLoot=run.protectedLoot;
                RecoverFinds(old,Path.Combine(Path.GetDirectoryName(reportFolder),"Logs",run.id+".txt"),out var boxed);
                list=BuildLootList(old,boxed,old.protectedLoot,run.cachedSplit) with {Version=0};
            }
            atlasDetail=new AtlasDetail(this,run,list,path);
            Controls.Add(atlasDetail);
            LayoutHome();
            atlasDetail.Focus();
        }
        catch(Exception ex){
            DismissDetail();
            LayoutHome();
            MessageBox.Show(this,ex.Message,"Could not open report");
        }
    }
    DashboardStats CurrentStats=>page==1?sessionStats:allStats;

    static void RetireDashboardMenu(Control owner,ContextMenuStrip menu){
        // Let the menu finish dispatching its click. A destroyed handle drops
        // pending callbacks, so also retire the menu if shutdown wins the race.
        void OnDestroyed(object sender,EventArgs e)=>Finish();
        void Finish(){
            owner.HandleDestroyed-=OnDestroyed;
            if(!menu.IsDisposed)menu.Dispose();
        }
        if(!owner.IsHandleCreated || owner.Disposing || owner.IsDisposed){
            menu.Dispose();
            return;
        }
        owner.HandleDestroyed+=OnDestroyed;
        try { owner.BeginInvoke(new Action(Finish)); }
        catch(InvalidOperationException) when(!owner.IsHandleCreated || owner.Disposing || owner.IsDisposed){
            Finish();
        }
    }

    void BuildDashboardTools(){
        BuildAtlas();
        BuildLanding();
        BuildRaidList();
        MouseMove+=(_,e)=>{
            int n=Math.Min(8,Runs.Count),left=AtlasLeft+AtlasWidth-Sidebar+16;
            int bottom=274+Math.Min(300,ClientSize.Height-345)-69;
            int pitch=n==0?0:(Sidebar-32)/n;
            int index=atlasDetail==null && page==1 && !developerMode && atlasRows!=0 && pitch>0 &&
                e.X>=left && e.X<left+n*pitch && e.Y>=343 && e.Y<=bottom?n-1-(e.X-left)/pitch:-1;
            if(index!=hoveredBar){hoveredBar=index;Invalidate(new Rectangle(left-16,274,Sidebar,68));}
        };
        MouseLeave+=delegate {if(hoveredBar>=0){hoveredBar=-1;Invalidate();}};
        filterButton=ActionButton("All results",0,0,100,delegate {
            var menu=QuickMenu();
            for(int i=0;i<filters.Length;i++){
                int option=i;
                menu.Items.Add(new ToolStripMenuItem(filters[i],null,delegate {filter=option;raidOffset=0;LayoutHome();}){
                    Padding=new Padding(8,6,8,6),ForeColor=filter==i?Gold:Paper});
            }
            menu.Closed+=delegate {RetireDashboardMenu(this,menu);};
            menu.Show(filterButton,new Point(0,filterButton.Height));
        });
        shortcuts=ActionButton("Keyboard shortcuts   ▴",0,0,180,delegate {
            var menu=QuickMenu();
            foreach(var text in new[]{"F6                Crafting Assistant (Château)","F7                Trading Post (Château / inventory / loot)","F8                My Stash (General / Weapons)",
                !setup.QuestTracking?"Quests          Off in Settings":"F4                Quest helper and maps",
                "Ctrl + F8     Scan now","Ctrl + F9     Toggle overlay","Ctrl + F10   Mark an issue","Ctrl + F11   Raid report"})
                menu.Items.Add(new ToolStripLabel(text){ForeColor=Paper,Padding=new Padding(8,6,8,6)});
            menu.Closed+=delegate {RetireDashboardMenu(this,menu);};
            menu.Show(shortcuts,new Point(0,0),ToolStripDropDownDirection.AboveRight);
        });
        bestLink=new Button{Text="Best extraction",Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat};
        bestLink.Paint+=(_,e)=>{e.Graphics.Clear(AtlasInk);AtlasStat(e.Graphics,bestLink.ClientRectangle,3);};
        bestLink.Click+=delegate {OpenRun(CurrentStats.best);};
        Controls.Add(bestLink);
        Disposed+=delegate {dashTips.Dispose();};
    }
    int Sidebar=>page==1 && AtlasWidth>=896?Math.Min(350,AtlasWidth-632):0;
    int TableWidth=>AtlasWidth-(Sidebar>0?Sidebar+19:0);
    void LayoutHome(){
        hoveredBar=-1;
        dashboard?.Dispose();dashboard=null;
        homeMarks.Clear();homeTip=null;
        if(discord==null || helpButton==null || developerMode || session==null || WindowState==FormWindowState.Minimized)return;
        SuspendLayout();
        try{LayoutAtlas();}
        finally{ResumeLayout();}
        Invalidate();
    }
    void DrawSidebar(Graphics g,int x,int w,int h){
        int n=Math.Min(8,Runs.Count);
        if(n==0)return;
        int height=Math.Min(300,h-345);
        DashBox(g,new Rectangle(x,274,w,height),AtlasRail,AtlasRule);
        AtlasTitle(g,"Loot per raid",new(x+17,284,w-34,32),20);
        DashText(g,"Last observed value",new(x+17,315,w-34,20),13,DashMuted);
        long peak=1;decimal total=0;
        for(int i=0;i<n;i++){peak=Math.Max(peak,Runs[i].value);total+=Runs[i].value;}
        int bottom=274+height-69,span=bottom-346;
        using var rule=new Pen(DashBorder);
        g.DrawLine(rule,x+16,bottom,x+w-16,bottom);
        using var neutral=new LinearGradientBrush(new Point(0,346),new Point(0,bottom),Gold,Color.FromArgb(126,90,46));
        for(int i=0;i<n;i++){
            int pitch=(w-32)/n,cx=x+16+i*pitch+pitch/2;
            var run=Runs[n-1-i];
            int bar=Math.Max(2,(int)(span*((double)run.value/peak))),width=Math.Min(40,pitch-10);
            g.FillRectangle(neutral,cx-width/2,bottom-bar,width,bar);
            string label=RunDate(run,out var time)?time.ToString("HH:mm"):"";
            if(pitch>=32 || i%2==1)DashText(g,label,new(cx-pitch/2-3,bottom+1,pitch+6,18),11,DashMuted,false,true);
        }
        using var dashed=new Pen(Paper){DashStyle=DashStyle.Dash};
        int avgY=bottom-(int)(span*(total/n/peak));
        g.DrawLine(dashed,x+16,avgY,x+w-16,avgY);
        DashText(g,"Average · last "+n,new(x+17,bottom+24,w-34,30),13,DashMuted);
        AtlasMoney(g,ReportCalculations.DashboardAverage(total,n),new(x+139,bottom+22,w-156,34),17,true);
        int top=height+288,space=h-60-top;
        if(space<102)return;
        DashBox(g,new Rectangle(x,top,w,space),AtlasRail,AtlasRule);
        int partial=Runs.FindAll(r=>r.partial).Count;
        AtlasTitle(g,partial>0?"Estimated values":"Raid summary",new(x+17,top+10,w-34,32),19);
        var stats=CurrentStats;
        string note=partial>0?$"{partial} "+(partial==1?"raid has":"raids have")+" uncertain values. Hover over the row for details.":"All saved values are complete.";
        using var f=PanelFont(g,13);
        TextRenderer.DrawText(g,note,f,new Rectangle(x+17,top+46,w-34,48),DashMuted,TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
        if(space>=145){
            g.DrawLine(rule,x+17,top+94,x+w-17,top+94);
            DashText(g,"Time in raids",new(x+17,top+103,w-34,26),13,DashMuted);
            DashText(g,PlayTime(stats.seconds),new(x+17,top+103,w-34,26),14,Paper,true,false,true);
        }
        if(space>=181){
            DashText(g,"Extraction streak",new(x+17,top+136,w-34,26),13,DashMuted);
            DashText(g,stats.streak+" in a row",new(x+17,top+136,w-34,26),14,Paper,true,false,true);
        }
    }
    DateTime paintedDate;
    void PaintHome(Graphics g){
        if(allStats==null || ClientSize.Width<800 || ClientSize.Height<495)return;
        int x=AtlasLeft,w=AtlasWidth,h=ClientSize.Height;
        if(dashboard==null || dashboard.Size!=ClientSize || paintedDate!=DateTime.Today){
            dashboard?.Dispose();
            paintedDate=DateTime.Today;
            dashboard=new Bitmap(ClientSize.Width,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using var layer=Graphics.FromImage(dashboard);
            DrawAtlas(layer);
        }
        var clip=Rectangle.Intersect(ClientRectangle,Rectangle.Ceiling(g.VisibleClipBounds));
        if(clip.IsEmpty)return;
        g.DrawImage(dashboard,clip,clip,GraphicsUnit.Pixel);
        if(hoveredBar>=0 && hoveredBar<Runs.Count)
            AtlasMoney(g,Runs[hoveredBar].value,new(x+w-Sidebar+140,286,Sidebar-154,30),16,true);
        if(atlasDetail==null && LastRaidOffset>0)DashText(g,$"{raidOffset+1} – {raidOffset+atlasRows} of {matchingRuns.Count}",
            new(x+TableWidth-248,raidY-48,122,36),13,AtlasSoft,false,false,true);
        if(NeedsCharacter && displayWarning.Length==0)return;
        string footer=displayWarning.Length>0?displayWarning:shortcutWarning.Length>0?shortcutWarning:
            overlayEnabled?(w<690 && hud.style.mode!=0?"":"Overlay   ·   ")+HudStyle.Modes[hud.style.mode]:"Overlay off";
        int footerEnd=helpButton.Left;
        DashText(g,footer,new(x+187,h-39,Math.Max(0,footerEnd-x-199),30),14,AtlasSoft);
    }
    void DrawStatistics(Graphics g,int x,int w,int h){
        var stats=CurrentStats;
        AtlasTitle(g,sessionOffset==0?"Latest session":"Past session",new(x,34,w-316,51),w<710?29:35);
        using var rule=new Pen(AtlasRule);
        foreach(int y in new[]{87,176})g.DrawLine(rule,x,y,x+w,y);
        for(int i=0;i<4;i++)AtlasStat(g,AtlasMetric(i),i);
        DashText(g,SessionRange()+"   ·   "+PlayTime(stats.seconds)+" in raids",new(x,182,w,28),14,AtlasSoft);
        if(stats.count==0 || atlasRows==0){
            DashText(g,stats.count==0?"Your first report will appear here.":"No raids match this filter.",new(x,255,w,50),16,AtlasSoft,false,true);
            return;
        }
        AtlasTitle(g,"Session expeditions",new(x,224,TableWidth-246,40),25);
        if(Sidebar>0)DrawSidebar(g,x+w-Sidebar,Sidebar,h);
    }
}
