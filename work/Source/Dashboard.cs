// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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
            int border=window is BuddyDialog ? 0x5189bd : ink;
            DwmSetWindowAttribute(window.Handle,34,ref border,4);
            DwmSetWindowAttribute(window.Handle,35,ref ink,4);
            DwmSetWindowAttribute(window.Handle,36,ref text,4);
        };
    }

    // Freeze only the disabled owner's client area, never the game or desktop.
    // Using an ordinary child control also works without layered-child support.
    sealed class DialogShade : Control {
        readonly Bitmap snapshot;
        public DialogShade(Form owner){
            TabStop=false;
            SetStyle(ControlStyles.Selectable,false);
            SetStyle(ControlStyles.Opaque,true);
            Bounds=owner.ClientRectangle;
            Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
            using var frame=new Bitmap(owner.Width,owner.Height);
            owner.DrawToBitmap(frame,new Rectangle(Point.Empty,frame.Size));
            var offset=owner.PointToScreen(Point.Empty)-new Size(owner.Location);
            snapshot=frame.Clone(new Rectangle(offset,owner.ClientSize),frame.PixelFormat);
            using var g=Graphics.FromImage(snapshot);
            using var dim=new SolidBrush(Color.FromArgb(152,Color.Black));
            g.FillRectangle(dim,ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)=>e.Graphics.DrawImageUnscaled(snapshot,0,0);
        protected override void Dispose(bool disposing){
            if(disposing)snapshot?.Dispose();
            base.Dispose(disposing);
        }
    }
    sealed class BuddyDialog : Form {
        DialogShade shade;
        public BuddyDialog(){DoubleBuffered=true;}
        protected override void OnVisibleChanged(EventArgs e){
            if(Visible && Modal && shade==null && Owner is { Visible:true } owner &&
               owner is Loot or BuddyDialog && owner.WindowState!=FormWindowState.Minimized &&
               owner.ClientSize.Width>0 && owner.ClientSize.Height>0 && !SystemInformation.HighContrast){
                try{
                    shade=new DialogShade(owner);
                    owner.Controls.Add(shade);
                    shade.BringToFront();
                }catch(Exception ex)when(ex is ArgumentException or ExternalException or InvalidOperationException){
                    shade?.Dispose();
                    shade=null;
                    WarnOnce("Dialog background",ex);
                }
            }
            if(!Visible){shade?.Dispose();shade=null;}
            base.OnVisibleChanged(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing)shade?.Dispose();
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            var state=g.Save();
            base.OnPaint(e);
            g.Restore(state);
            using var rim=new Pen(Color.FromArgb(148,116,76));
            g.DrawRectangle(rim,0,0,ClientSize.Width-1,ClientSize.Height-1);
            using var accent=new Pen(BookAccent,2);
            g.DrawLine(accent,1,1,ClientSize.Width-2,1);
        }
    }

    const int OverviewPage=5;
    Button sessionNav,shareRecap,older,newer;
    readonly Stack<int> newerSessions=new();
    int sessionOffset;
    int page=OverviewPage;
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
        sessionNav=ActionButton("View session",0,0,112,delegate { SelectPage(page==0?1:0); });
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
        if(NeedsCharacter && index!=OverviewPage)return;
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
    static string Percent(int wins,int total,bool precise=false){
        if(total==0)return "—";
        double percent=100.0*wins/total;
        string value=precise?percent.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture):
            Math.Round(percent).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return wins<total && value=="100"?"<100%":value+"%";
    }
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
