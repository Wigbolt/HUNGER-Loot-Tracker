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
            int dark=1,ink=0x191b1b,text=0xe1eef4;
            DwmSetWindowAttribute(window.Handle,20,ref dark,4);
            if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;
            DwmSetWindowAttribute(window.Handle,34,ref ink,4);
            DwmSetWindowAttribute(window.Handle,35,ref ink,4);
            DwmSetWindowAttribute(window.Handle,36,ref text,4);
        };
    }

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
        region=-1;
        page=index;
        filter=0;
        raidOffset=0;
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
        raidOffset=0;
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
    Bitmap SessionCard(){
        var s=sessionStats;
        var card=new Bitmap(1080,560);
        using var g=Graphics.FromImage(card);
        g.Clear(AtlasInk);
        Banner(g,new Rectangle(0,0,1080,180));
        JournalText(g,Brand,42,41,18,Gold);
        AtlasTitle(g,"Expedition recap",new(42,59,960,60),39);
        JournalText(g,SessionRange(),42,141,19,Paper);
        string[] labels={"Expeditions","Extraction rate","Time in raids","Best streak"};
        string[] values={s.count.ToString(),Percent(s.wins,s.count),PlayTime(s.seconds),s.longest.ToString()};
        for(int i=0;i<4;i++){
            DashText(g,labels[i],new(i*270,205,270,36),17,AtlasSoft,false,true);
            AtlasText(g,values[i],new(i*270,245,270,46),29,AtlasPaper,true);
        }
        using var pen=new Pen(Color.FromArgb(86,71,51));
        g.DrawLine(pen,46,316,1034,316);
        CardText(g,"TOTAL EXTRACTED",17,540,353,Gold);
        CardMoney(g,s.total,540,403,41,780);
        CardText(g,$"{s.wins} extracted    /    {s.count-s.wins} fallen"+(s.partial>0?$"    /    {s.partial} estimated":""),18,540,469,Paper);
        CardText(g,Brand+"     ·     github.com/Wigbolt",15,540,525,Muted);
        return card;
    }
    void PreviewSession(){
        if(session.Count==0)return;
        using var card=SessionCard();
        using var dialog=ReportWindow(Brand+"  /  Session recap",740,452);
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
