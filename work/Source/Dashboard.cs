// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    static void ThemeFrame(Form window){
        window.HandleCreated+=delegate {
            if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,17763))return;
            int dark=1,ink=0x0f1013,text=0xe1eef4;
            DwmSetWindowAttribute(window.Handle,20,ref dark,4);
            if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;
            DwmSetWindowAttribute(window.Handle,34,ref ink,4);
            DwmSetWindowAttribute(window.Handle,35,ref ink,4);
            DwmSetWindowAttribute(window.Handle,36,ref text,4);
        };
    }

    sealed class NavTab : Button {
        public bool selected;
        public NavTab(){FlatStyle=FlatStyle.Flat; Cursor=Cursors.Hand; DoubleBuffered=true;}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            DashText(g,Text,ClientRectangle,14,selected?Gold:hot?Paper:Muted,true,true);
            if(selected || hot)using(var b=new SolidBrush(selected?Gold:Muted))g.FillRectangle(b,9,Height-3,Width-18,2);
        }
    }
    readonly NavTab[] nav=new NavTab[3];
    Button shareRecap,older,newer;
    readonly Stack<int> newerSessions=new();
    int sessionOffset;
    int page;
    Size normalHome;
    Bitmap dashboard;
    List<Expedition> session;
    DashboardStats allStats,sessionStats;
    static readonly Lazy<Bitmap> skyline=new Lazy<Bitmap>(() => {
        using var stream=Resource("chateau");
        using var image=Image.FromStream(stream);
        var reduced=new Bitmap(1100,190);
        using var g=Graphics.FromImage(reduced);
        g.DrawImage(image,new Rectangle(0,0,1100,190),0,51,image.Width,image.Width*190/1100,GraphicsUnit.Pixel);
        using var fade=new LinearGradientBrush(new Point(0,0),new Point(1100,0),Color.FromArgb(250,28,25,22),Color.FromArgb(60,22,18,14));
        g.FillRectangle(fade,0,0,1100,190);
        return reduced;
    });
    void CreateNavigation(){
        ThemeFrame(this);
        BuildDashboardTools();
        for(int i=0;i<3;i++){
            int next=i;
            var tab=nav[i]=new NavTab{Text=new[]{"Overview","Session","Records"}[i]};
            tab.Click+=delegate { SelectPage(next); };
            Controls.Add(tab);
        }
        shareRecap=ActionButton("Share session",0,0,146,delegate { PreviewSession(); });
        older=ActionButton("Older",0,0,80,delegate {
            if(sessionOffset+session.Count>=journal.Count)return;
            newerSessions.Push(sessionOffset);
            sessionOffset+=session.Count;
            LoadSession();
        });
        newer=ActionButton("Newer",0,0,80,delegate {
            if(newerSessions.TryPop(out int offset)){sessionOffset=offset;LoadSession();}
        });
        Disposed+=delegate {dashboard?.Dispose();};
        ResizeRedraw=true;
        Resize+=delegate { if(!developerMode && WindowState!=FormWindowState.Minimized)LayoutHome(); };
    }
    void SelectPage(int index){
        headingSlide.Reset();
        page=index;
        filter=0;
        for(int i=0;i<nav.Length;i++){
            nav[i].selected=i==index;
            nav[i].AccessibleDescription=i==index?"Current page":"Open "+nav[i].Text;
            nav[i].Invalidate();
        }
        UpdateOverview();
        LayoutHome();
    }
    void RefreshStats(){
        newerSessions.Clear();
        sessionOffset=0;
        allStats=Summarize(journal);
        LoadSession();
    }
    void LoadSession(){
        filter=0;
        session=LatestSession(journal,sessionOffset);
        sessionStats=Summarize(session);
        foreach(var run in session.GetRange(0,Math.Min(session.Count,reports.Length)))ReadNote(run);
        LayoutHome();
    }
    List<Expedition> Runs=>page==1?session:journal;
    int MarginX=>Math.Max(24,(ClientSize.Width-1330)/2);
    static void Banner(Graphics g,Rectangle bounds){
        g.DrawImage(skyline.Value,bounds);
        using var line=new Pen(Color.FromArgb(104,83,56));
        g.DrawRectangle(line,bounds.X,bounds.Y,bounds.Width-1,bounds.Height-1);
    }
    static string Percent(int wins,int total)=>total==0?"—":Math.Round(100.0*wins/total)+"%";
    static string PlayTime(long seconds)=>seconds>=3600?$"{seconds/3600}h {seconds/60%60}m":$"{seconds/60}m {seconds%60}s";
    string SessionRange(){
        if(session.Count==0)return "No saved expeditions";
        var last=session[0];
        if(!RunDate(last,out var date))return "Session time unavailable";
        return RunStamp(session[^1])+"   –   "+date.AddSeconds(last.seconds).ToString("HH:mm");
    }
    void DrawTrend(Graphics g,int x,int width,int y){
        int bottom=Math.Min(ClientSize.Height-96,y+186);
        if(bottom-y<90)return;
        int n=Math.Min(12,journal.Count);
        JournalText(g,"Loot by expedition",x,y,19,Paper);
        JournalText(g,"Oldest to newest     /     Green = extracted     /     Red = fallen",x+212,y,14,Muted);
        long peak=1;
        for(int i=0;i<n;i++)peak=Math.Max(peak,journal[i].value);
        using var win=new SolidBrush(SuccessInk);
        using var lost=new SolidBrush(DeathInk);
        for(int i=0;i<n;i++){
            var run=journal[n-1-i];
            int pitch=width/n,cx=x+i*pitch+pitch/2;
            int height=Math.Max(2,(int)((bottom-y-46)*(double)run.value/peak));
            int bar=Math.Min(pitch-14,84);
            g.FillRectangle(run.result=="Extracted"?win:lost,cx-bar/2,bottom-height,bar,height);
            CardMoney(g,run.value,cx,bottom-height-14,14,pitch-8);
            CardText(g,(run.partial?"~ ":"")+(pitch>120?RunStamp(run):run.result=="Extracted"?"Out":"Died"),13,cx,bottom+15,Muted);
        }
    }
    void DrawGroups(Graphics g,int x,int y,int width,string label,List<DashboardGroup> rows,Pen line){
        JournalText(g,label,x,y,15,Muted);
        CardText(g,"Escaped",14,x+width/2,y,Muted);
        CardText(g,"Extracted loot",14,x+width-67,y,Muted);
        foreach(var group in rows){
            y+=36;
            if(y>ClientSize.Height-80)break;
            g.DrawLine(line,x,y-19,x+width,y-19);
            JournalText(g,group.name,x,y,15,Paper);
            CardText(g,$"{group.wins} / {group.count}   ·   {Percent(group.wins,group.count)}",14,x+width/2,y,Gold);
            CardMoney(g,group.total,x+width-67,y,16,130);
        }
    }

    Bitmap SessionCard(){
        var s=sessionStats;
        var card=new Bitmap(1080,560);
        using var g=Graphics.FromImage(card);
        g.Clear(BackColor);
        Banner(g,new Rectangle(0,0,1080,180));
        JournalText(g,"H U N G E R     /     LOOT TRACKER",42,41,18,Gold);
        JournalText(g,"Expedition recap",42,92,39,Paper);
        JournalText(g,SessionRange(),42,141,19,Paper);
        string[] labels={"Expeditions","Extraction rate","Time in raids","Best streak"};
        string[] values={s.count.ToString(),Percent(s.wins,s.count),PlayTime(s.seconds),s.longest.ToString()};
        for(int i=0;i<4;i++){
            CardText(g,labels[i],19,135+i*270,225,Muted);
            CardText(g,values[i],30,135+i*270,270,Paper);
        }
        using var pen=new Pen(Color.FromArgb(86,71,51));
        g.DrawLine(pen,46,316,1034,316);
        CardText(g,"TOTAL EXTRACTED",17,540,353,Gold);
        CardMoney(g,s.total,540,403,41,780);
        CardText(g,$"{s.wins} extracted    /    {s.count-s.wins} fallen"+(s.partial>0?$"    /    {s.partial} estimated":""),18,540,469,Paper);
        CardText(g,"HUNGER Loot Tracker     ·     github.com/Wigbolt",15,540,525,Muted);
        return card;
    }
    void PreviewSession(){
        if(session.Count==0)return;
        using var card=SessionCard();
        using var dialog=ReportWindow("HUNGER  /  Session recap",740,452);
        dialog.Paint+=(_,e)=>e.Graphics.DrawImage(card,new Rectangle(10,8,720,373));
        var copy=ReportButton(dialog,"Copy image",20,396,158,true);
        copy.Click+=delegate {
            try { Clipboard.SetImage(card); copy.Text="Copied"; }
            catch(ExternalException){copy.Text="Retry copy";}
        };
        ReportButton(dialog,"Save PNG",191,396,138).Click+=delegate {
            using var save=new SaveFileDialog { Filter="PNG image|*.png",FileName="Hunger-session-"+DateTime.Now.ToString("yyyyMMdd")+".png" };
            if(save.ShowDialog(dialog)!=DialogResult.OK)return;
            try {card.Save(save.FileName,System.Drawing.Imaging.ImageFormat.Png);}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ExternalException){
                MessageBox.Show(dialog,"Choose another folder or filename.","Could not save image");
            }
        };
        var done=ReportButton(dialog,"Done",598,396,120);
        done.DialogResult=DialogResult.Cancel;
        dialog.CancelButton=done;
        dialog.ShowDialog(this);
    }
}
