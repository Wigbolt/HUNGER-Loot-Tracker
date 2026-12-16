// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Loot {
    static readonly Color DeathInk=Color.FromArgb(255,77,73), SuccessInk=Color.FromArgb(92,221,104),
        DashPanel=Color.FromArgb(36,30,26),DashBorder=Color.FromArgb(77,62,47),DashMuted=Color.FromArgb(201,189,173);
    static string HiddenOverlayPath=>Path.Combine(Path.GetDirectoryName(positionFile),"overlay-hidden");
    void RememberVisibility(){
        try{
            if(overlayEnabled)File.Delete(HiddenOverlayPath);
            else {Directory.CreateDirectory(Path.GetDirectoryName(positionFile));File.WriteAllText(HiddenOverlayPath,"off");}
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
        BackColor=DashPanel,ForeColor=Paper,Padding=new Padding(3)};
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
        Choice("Always",0);Choice("Inventory only",2);Choice("Inventory + loot",1);Choice("Off",-1);
        menu.Closed+=delegate {if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};
        menu.Show(overlayButton,new Point(0,overlayButton.Height+3));
    }

    static readonly Dictionary<(int,bool),Font> dashboardFonts=new();
    static void DashText(Graphics g,string text,Rectangle rect,int px,Color ink,bool bold=false,bool center=false,bool right=false){
        if(!dashboardFonts.TryGetValue((px,bold),out var face))
            dashboardFonts[(px,bold)]=face=new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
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
        g.Clear(Color.FromArgb(19,16,15));
        Color bg=primary && enabled?(hot?Color.FromArgb(255,218,139):Color.FromArgb(237,186,101)):
            hot?Color.FromArgb(65,49,34):Color.FromArgb(43,35,30);
        DashBox(g,bounds,bg,hot||primary && enabled?Gold:Color.FromArgb(99,79,59));
        DashText(g,primary && label=="New run"?"▶   New run":label,bounds,14,
            !enabled?Color.FromArgb(148,134,119):primary?Color.FromArgb(42,27,13):Paper,primary,true);
    }
    static readonly Lazy<Bitmap> mapStrip=new(()=>{
        using var stream=Resource("maps");
        using var art=Image.FromStream(stream);
        var strip=new Bitmap(54,96);
        using var g=Graphics.FromImage(strip);
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        int height=art.Height/3;
        for(int i=0;i<3;i++)
            g.DrawImage(art,new Rectangle(0,i*32,54,32),new Rectangle(0,i*height+3,art.Width,height-6),GraphicsUnit.Pixel);
        return strip;
    });
    sealed class RunButton:Button{
        public Expedition run;
        public RunButton(){DoubleBuffered=true;FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            if(run==null)return;
            var g=e.Graphics;
            var won=run.result=="Extracted";
            var ink=won?SuccessInk:DeathInk;
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            int cy=Height/2,w=Width;
            g.Clear(Parent.BackColor);
            DashBox(g,ClientRectangle,hot?Color.FromArgb(57,44,33):DashPanel,hot?Gold:DashBorder);
            using(var stripe=new SolidBrush(ink))g.FillRectangle(stripe,0,3,3,Height-6);
            DashText(g,RunDate(run,out var dt)?dt.ToString("HH:mm"):"?",new(14,0,47,Height),13,DashMuted);
            int i=run.map==Farm?0:run.map==Bridge?1:run.map==Forest?2:-1;
            var image=new Rectangle(65,cy-16,54,32);
            if(i>=0)g.DrawImage(mapStrip.Value,image,new Rectangle(0,i*32,54,32),GraphicsUnit.Pixel);
            else {
                DashBox(g,image,Color.FromArgb(50,42,37),DashBorder);
                DashText(g,"?",image,17,Muted,true,true);
            }
            int pill=w-409;
            DashText(g,i<0?"Unknown map":run.map,new(131,cy-20,pill-134,22),14,i<0?Muted:Paper,true);
            DashText(g,run.party is >=1 and <=3?PartyLabel(run.party):"Party unknown",new(131,cy,pill-134,19),12,DashMuted);
            var outcome=new Rectangle(pill,cy-13,won?105:78,26);
            DashBox(g,outcome,won?Color.FromArgb(23,58,27):Color.FromArgb(72,25,24),Color.FromArgb(135,ink),12);
            DashText(g,won?"↗  Extracted":"☠  Died",outcome,13,ink,true,true);
            DashText(g,run.Duration,new(pill+111,0,51,Height),13,DashMuted,false,true);
            if(run.partial){
                var badge=new Rectangle(w-240,cy-11,76,22);
                DashBox(g,badge,Color.FromArgb(59,47,37),Color.FromArgb(128,101,68));
                DashText(g,"Estimated",badge,12,Paper,false,true);
            }
            CardMoney(g,run.value,w-33,cy,17,124,StringAlignment.Far);
            DashText(g,"›",new(w-25,0,20,Height),22,hot?Gold:Muted,false,true);
        }
    }

    Button filterButton,shortcuts,bestLink;
    readonly ToolTip dashTips=new(){InitialDelay=250,ReshowDelay=75,AutoPopDelay=10000};
    readonly List<(int y,string title)> dateHeaders=new();
    int filter;
    int hoveredBar=-1;
    static readonly string[] filters={"All results","Extracted","Died"};
    void OpenRun(Expedition run){
        if(run==null)return;
        try{OpenReport(Path.Combine(reportFolder,run.id+".png"));}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Could not open report");}
    }
    DashboardStats CurrentStats=>page==1?sessionStats:allStats;
    StatusSlide headingSlide;
    void BuildDashboardTools(){
        headingSlide=new StatusSlide(this);
        MouseMove+=(_,e)=>{
            int n=Math.Min(8,Runs.Count),left=ClientSize.Width-MarginX-Sidebar+16;
            int bottom=274+Math.Min(300,ClientSize.Height-345)-60;
            int pitch=n==0?0:(Sidebar-32)/n;
            int index=page!=2 && !developerMode && dateHeaders.Count!=0 && pitch>0 &&
                e.X>=left && e.X<left+n*pitch && e.Y>=343 && e.Y<=bottom?n-1-(e.X-left)/pitch:-1;
            if(index!=hoveredBar){hoveredBar=index;Invalidate(new Rectangle(left-16,274,Sidebar,68));}
        };
        MouseLeave+=delegate {if(hoveredBar>=0){hoveredBar=-1;Invalidate();}};
        filterButton=ActionButton("All results",0,0,100,delegate {
            var menu=QuickMenu();
            for(int i=0;i<filters.Length;i++){
                int option=i;
                menu.Items.Add(new ToolStripMenuItem(filters[i],null,delegate {filter=option;LayoutHome();}){
                    Padding=new Padding(8,6,8,6),ForeColor=filter==i?Gold:Paper});
            }
            menu.Closed+=delegate {BeginInvoke(new Action(menu.Dispose));};
            menu.Show(filterButton,new Point(0,filterButton.Height));
        });
        shortcuts=ActionButton("Keyboard shortcuts   ▴",0,0,180,delegate {
            var menu=QuickMenu();
            foreach(var text in new[]{"Ctrl + F8     Scan now","Ctrl + F9     Toggle overlay","Ctrl + F10   Mark an issue","Ctrl + F11   Raid report"})
                menu.Items.Add(new ToolStripLabel(text){ForeColor=Paper,Padding=new Padding(8,6,8,6)});
            menu.Closed+=delegate {BeginInvoke(new Action(menu.Dispose));};
            menu.Show(shortcuts,new Point(0,0),ToolStripDropDownDirection.AboveRight);
        });
        bestLink=new Button{Text="Best extraction",Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat};
        bestLink.Paint+=(_,e)=>DrawMetric(e.Graphics,bestLink.ClientRectangle,3,CurrentStats,true);
        bestLink.Click+=delegate {OpenRun(CurrentStats.best);};
        Controls.Add(bestLink);
        Disposed+=delegate {dashTips.Dispose();};
    }
    int Sidebar=>ClientSize.Width>=1000?Math.Min(385,ClientSize.Width*28/100):0;
    int TableWidth=>ClientSize.Width-2*MarginX-(Sidebar>0?Sidebar+19:0);
    Rectangle Metric(int i){
        int w=ClientSize.Width-2*MarginX;
        return new Rectangle(MarginX+w*i/4,159,w*(i+1)/4-w*i/4-(i==3?0:10),100);
    }
    void LayoutHome(){
        hoveredBar=-1;
        dashboard?.Dispose();dashboard=null;
        homeMarks.Clear();homeTip=null;dateHeaders.Clear();
        if(nav[0]==null || helpButton==null || developerMode || session==null || WindowState==FormWindowState.Minimized)return;
        int x=MarginX,r=ClientSize.Width-x,h=ClientSize.Height,table=x+TableWidth;
        SuspendLayout();
        bool narrow=ClientSize.Width<1010;
        for(int i=0;i<nav.Length;i++){
            nav[i].Visible=true;
            nav[i].SetBounds(x+(narrow?168:206)+i*(narrow?82:100),8,narrow?82:100,48);
        }
        helpButton.SetBounds(r-65,h-42,65,31);
        preferences.SetBounds(r-103,14,103,36);
        overlayButton.SetBounds(r-242,14,127,36);
        updateButton.Text=narrow?"Update":"Update available";
        updateButton.SetBounds(r-(narrow?335:413),14,narrow?81:159,36);
        newRun.SetBounds(r-149,89,130,40);
        endRaid.SetBounds(newRun.Visible?r-290:r-151,89,130,40);
        shareRecap.Visible=page==1 && session.Count>0;
        shareRecap.SetBounds(r-164,90,146,38);
        older.Visible=newer.Visible=page==1 && journal.Count>session.Count;
        older.Enabled=sessionOffset+session.Count<journal.Count;
        newer.Enabled=sessionOffset>0;
        older.SetBounds(r-344,90,80,38);newer.SetBounds(r-254,90,80,38);
        shortcuts.Visible=true;shortcuts.SetBounds(x,h-42,175,31);
        historyButton.Visible=journal.Count>0;
        historyButton.SetBounds(r-214,h-42,138,31);
        filterButton.Visible=page!=2 && Runs.Count>0;
        filterButton.SetBounds(table-124,273,124,32);
        filterButton.Text=filters[filter]+"   ▾";
        bestLink.Visible=page!=2 && CurrentStats.best!=null;
        bestLink.Bounds=Metric(3);
        if(CurrentStats.best!=null)dashTips.SetToolTip(bestLink,FormatMoney(CurrentStats.best.value)+" • Open report");
        int y=310,n=0;
        DateTime? last=null;
        int step=Math.Clamp((h-420)/6,50,68);
        foreach(var run in Runs){
            if(page==2 || n>=reports.Length)break;
            if(filter>0 && run.result!=filters[filter])continue;
            bool known=RunDate(run,out var date);
            bool day=last!=date.Date;
            if(y+step+(day?27:0)>h-53)break;
            if(day){
                last=date.Date;
                string prefix=date.Date==DateTime.Today?"Today    /    ":date.Date==DateTime.Today.AddDays(-1)?"Yesterday    /    ":"";
                dateHeaders.Add((y,known?prefix+date.ToString("dd MMM yyyy",System.Globalization.CultureInfo.InvariantCulture):"Unknown date"));
                y+=27;
            }
            var b=(RunButton)reports[n++];
            b.run=run;b.SetBounds(x,y,TableWidth,step-5);b.Visible=true;b.Invalidate();
            b.AccessibleName=RunStamp(run)+" "+run.map+" "+run.result+" "+FormatMoney(run.value);
            dashTips.SetToolTip(b,FormatMoney(run.value)+(run.partial?"\nEstimated · "+ValueReason(run):"")+"\nOpen raid report");
            y+=step;
        }
        for(;n<reports.Length;n++)reports[n].Visible=false;
        ResumeLayout();Invalidate();
    }

    void DrawMetric(Graphics g,Rectangle bounds,int index,DashboardStats stats,bool button=false){
        bool hot=button && (bestLink.Focused || bounds.Contains(bestLink.PointToClient(Cursor.Position)));
        if(button)g.Clear(BackColor);
        DashBox(g,bounds,hot?Color.FromArgb(56,44,32):DashPanel,hot?Gold:DashBorder);
        int x=bounds.X+15,y=bounds.Y,w=bounds.Width-30;
        string label,value="",caption;
        long? amount=null,detail=null;
        string sign="";
        switch(index){
            case 0:
                label="Extraction rate";value=Percent(stats.wins,stats.count);
                caption=$"{stats.wins} of {stats.count} raids";
                if(stats.count>0){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    var circle=new Rectangle(bounds.Right-60,y+19,39,39);
                    using var track=new Pen(Color.FromArgb(78,66,55),5);
                    using var progress=new Pen(Paper,5);
                    g.DrawEllipse(track,circle);
                    if(stats.wins>0)g.DrawArc(progress,circle,-90,360f*stats.wins/stats.count);
                    int n=Math.Min(6,Runs.Count);
                    using var ink=new SolidBrush(Paper);
                    using var outline=new Pen(Muted);
                    for(int i=0;i<n;i++){
                        var dot=new Rectangle(bounds.Right-20-i*12,y+76,6,6);
                        if(Runs[i].result=="Extracted")g.FillEllipse(ink,dot);else g.DrawEllipse(outline,dot);
                    }
                }
                break;
            case 1:
                if(page==1){label="Extracted loot";amount=stats.total;caption=PlayTime(stats.seconds)+" in raids";}
                else {
                    label="Extracted today";
                    decimal today=0,yesterday=0;
                    var day=DateTime.Today;
                    foreach(var run in journal)if(run.result=="Extracted" && RunDate(run,out var dt)){
                        if(dt.Date==day)today+=run.value;
                        if(dt.Date==day.AddDays(-1))yesterday+=run.value;
                    }
                    amount=(long)Math.Min(long.MaxValue,today);
                    detail=(long)Math.Min(long.MaxValue,Math.Abs(today-yesterday));
                    sign=today>yesterday?"+":today<yesterday?"−":"";
                    caption="vs yesterday";
                }
                break;
            case 2:
                label="Average per raid";
                if(stats.count==0)value="—";
                else amount=(long)Math.Round((decimal)stats.total/stats.count);
                caption="Deaths count as zero";
                break;
            default:
                label="Best extraction";
                value=stats.best==null?"—":string.IsNullOrEmpty(stats.best.map)?"Unknown map":stats.best.map;
                detail=stats.best?.value;
                caption=stats.best==null?"No extractions yet":stats.best.partial?"Estimated":"";
                if(button)DashText(g,"↗",new(bounds.Right-32,y+7,23,22),17,hot?Gold:Muted);
                break;
        }
        DashText(g,label,new(x,y+9,w,21),14,DashMuted);
        if(amount.HasValue)CardMoney(g,amount.Value,x,y+51,24,w,StringAlignment.Near);
        else DashText(g,value,new(x,y+30,w,39),index==3?21:26,Paper,true);
        if(detail.HasValue){
            int pad=sign.Length==0?0:14;
            int space=caption.Length==0?0:Math.Min(84,w/2);
            if(pad>0)DashText(g,sign,new(x,y+69,pad,21),15,Paper,true);
            CardMoney(g,detail.Value,x+pad,y+81,15,w-pad-space,StringAlignment.Near);
            DashText(g,caption,new(x+w-space,y+70,space,21),12,DashMuted,false,false,true);
        }else DashText(g,caption,new(x,y+70,w,21),13,DashMuted);
    }
    void DrawSidebar(Graphics g,int x,int w,int h){
        int n=Math.Min(8,Runs.Count);
        if(n==0)return;
        int height=Math.Min(300,h-345);
        DashBox(g,new Rectangle(x,274,w,height),DashPanel,DashBorder);
        JournalText(g,"Loot per raid",x+17,301,20,Paper);
        DashText(g,"Last observed value",new(x+17,315,w-34,20),13,DashMuted);
        long peak=1;decimal total=0;
        for(int i=0;i<n;i++){peak=Math.Max(peak,Runs[i].value);total+=Runs[i].value;}
        int bottom=274+height-60,span=bottom-366;
        using var rule=new Pen(DashBorder);
        g.DrawLine(rule,x+16,bottom,x+w-16,bottom);
        using var neutral=new SolidBrush(Color.FromArgb(189,161,128));
        for(int i=0;i<n;i++){
            int pitch=(w-32)/n,cx=x+16+i*pitch+pitch/2;
            var run=Runs[n-1-i];
            int bar=Math.Max(2,(int)(span*((double)run.value/peak))),width=Math.Min(40,pitch-10);
            g.FillRectangle(neutral,cx-width/2,bottom-bar,width,bar);
            string label=RunDate(run,out var time)?time.ToString("HH:mm"):"";
            DashText(g,label,new(cx-pitch/2,bottom-bar-20,pitch,18),11,Paper,false,true);
        }
        using var dashed=new Pen(Paper){DashStyle=DashStyle.Dash};
        int avgY=bottom-(int)(span*(total/n/peak));
        g.DrawLine(dashed,x+16,avgY,x+w-16,avgY);
        DashText(g,"Average · last "+n,new(x+17,bottom+12,w-34,30),13,DashMuted);
        CardMoney(g,(long)Math.Round(total/n),x+w-17,bottom+27,17,w-156,StringAlignment.Far);
        int top=height+288,space=h-60-top;
        if(space<102)return;
        DashBox(g,new Rectangle(x,top,w,space),DashPanel,DashBorder);
        int partial=Runs.FindAll(r=>r.partial).Count;
        JournalText(g,partial>0?"Estimated values":"Raid summary",x+17,top+26,19,Paper);
        var stats=CurrentStats;
        string note=partial>0?$"{partial} "+(partial==1?"raid has":"raids have")+" uncertain values. Hover over the row for details.":"All saved values are complete.";
        using var f=new Font("Segoe UI",13,GraphicsUnit.Pixel);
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
        int x=MarginX,w=ClientSize.Width-2*x,h=ClientSize.Height;
        if(dashboard==null || dashboard.Size!=ClientSize || paintedDate!=DateTime.Today){
            dashboard?.Dispose();
            paintedDate=DateTime.Today;
            dashboard=new Bitmap(ClientSize.Width,h,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using var layer=Graphics.FromImage(dashboard);
            layer.Clear(BackColor);
            DrawDashboard(layer,x,w,h);
        }
        var clip=Rectangle.Intersect(ClientRectangle,Rectangle.Ceiling(g.VisibleClipBounds));
        if(clip.IsEmpty)return;
        g.DrawImage(dashboard,clip,clip,GraphicsUnit.Pixel);
        if(hoveredBar>=0 && hoveredBar<Runs.Count)
            CardMoney(g,Runs[hoveredBar].value,x+w-15,301,16,Sidebar-152,StringAlignment.Far);
        if(page==0){
            string title=reported?runState.Text:hubPaused?"Awaiting outcome":start!=null?"Current expedition":
                AwaitingSpawn?cycle.status:"Ready for an expedition";
            string hint=displayWarning.Length>0?"Check display settings below.":!automatic.Checked?"Auto scan is off in Developer options.":
                reported?"Report saved. Open your report or start a new raid.":hubPaused?"Choose End raid to save the outcome.":
                AwaitingSpawn?"Tracking starts automatically. Already in a raid? Choose New run.":start==null?"Open your inventory in HUNGER to start.":
                uncertain || hud.estimate+hud.pickup>0?"Open inventory to verify the estimate.":"Tracking automatically";
            using var dot=new SolidBrush(Paper);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillEllipse(dot,x+20,105,9,9);
            var band=new Rectangle(x+39,77,w-500,34);
            if(headingSlide.Observe(title,band))
                headingSlide.Draw(g,band,(canvas,text)=>JournalText(canvas,text,x+44,94,22,Paper));
            else JournalText(g,title,x+44,94,22,Paper);
            DashText(g,hint,new(x+44,110,w-350,26),13,Paper);
            if(start!=null || reported)CardMoney(g,hud.value+hud.estimate+hud.pickup,x+w-307,98,19,145,StringAlignment.Far);
        }
        string footer=displayWarning.Length>0?displayWarning:shortcutWarning.Length>0?shortcutWarning:
            overlayEnabled?"Overlay   ·   "+HudStyle.Modes[hud.style.mode]:"Overlay off";
        DashText(g,footer,new(x+190,h-42,w-417,31),13,DashMuted);
    }
    void DrawDashboard(Graphics g,int x,int w,int h){
        g.DrawIcon(Icon,new Rectangle(x,12,39,39));
        JournalText(g,"H U N G E R",x+50,23,18,Paper);
        DashText(g,"LOOT TRACKER",new(x+52,34,120,18),11,DashMuted,true);
        Banner(g,new Rectangle(x,69,w,78));
        if(page>0){
            JournalText(g,page==1?sessionOffset==0?"Latest session":"Past session":"Personal records",x+20,94,22,Paper);
            DashText(g,page==1?SessionRange()+"   ·   "+PlayTime(sessionStats.seconds):
                "All expeditions   ·   "+PlayTime(allStats.seconds)+" in raids",new(x+20,112,w-390,22),14,Paper);
        }
        var stats=CurrentStats;
        using var line=new Pen(DashBorder);
        g.DrawLine(line,x,h-53,x+w,h-53);
        for(int i=0;i<4;i++){
            var rect=Metric(i);
            if(page!=2){ DrawMetric(g,rect,i,stats); continue; }
            DashBox(g,rect,DashPanel,DashBorder);
            string title=i switch {0=>"Best extraction",1=>"Fastest extraction",2=>"Longest streak",_=>"Loot per minute"};
            long? money=i==0?stats.best?.value:i==3?stats.perMinute:null;
            string value=i switch {1=>stats.fastest?.Duration??"—",2=>stats.longest.ToString(),_=>"—"};
            DashText(g,title,new(rect.X+15,171,rect.Width-30,24),14,DashMuted);
            if(money.HasValue)CardMoney(g,money.Value,rect.X+15,220,22,rect.Width-30,StringAlignment.Near);
            else DashText(g,value,new(rect.X+15,198,rect.Width-30,42),23,Paper,true);
        }
        JournalText(g,page==2?"Extraction results":page==1?"Session expeditions":"Recent expeditions",x,289,21,Paper);
        if(stats.count==0 || (page!=2 && dateHeaders.Count==0)){
            CardText(g,journalError?"Could not read local history.":stats.count==0?"Your first report will appear here.":"No raids match this filter.",17,x+w/2,375,Paper);
            return;
        }
        if(page==2){
            DashText(g,"Loot/min uses complete, timed extractions only.",new(x+225,272,w-240,34),14,Muted);
            DrawGroups(g,x,326,w/2-12,"Map",stats.maps,line);
            DrawGroups(g,x+w/2+12,326,w/2-12,"Party",stats.groups,line);
            DrawTrend(g,x,w,374+36*Math.Max(stats.maps.Count,stats.groups.Count));
            return;
        }
        foreach(var header in dateHeaders){
            DashText(g,header.title.ToUpperInvariant(),new(x,header.y,210,25),12,DashMuted,true);
            g.DrawLine(line,x+210,header.y+13,x+TableWidth,header.y+13);
        }
        if(Sidebar>0)DrawSidebar(g,x+w-Sidebar,Sidebar,h);
    }
}
