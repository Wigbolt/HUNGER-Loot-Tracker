// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Loot
{
    const string Releases="https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases";
    // The repository ID survives a rename. Do not follow a reused old slug.
    const string Feed="https://api.github.com/repositories/1496887996/releases?per_page=30";
    string releasePage=Releases;
    Uri packageUri;
    static readonly string[] PackagePrefixes={"HungerBuddy-","LootTracker-"};
    static string NoAutoCheck { get { return Path.Combine(Path.GetDirectoryName(positionFile),"updates-off"); } }
    bool checking;
    string available, zipDigest, checkMessage="No check yet.";
    event Action UpdateChanged;

    [DataContract] class Release
    {
        [DataMember] public string tag_name { get; set; }
        [DataMember] public bool draft { get; set; }
        [DataMember] public Asset[] assets { get; set; }
    }
    [DataContract] class Asset
    {
        [DataMember] public string name { get; set; }
        [DataMember] public string state { get; set; }
        [DataMember] public string digest { get; set; }
        [DataMember] public string browser_download_url { get; set; }
    }
    // The fourth component orders RC9 before RC10 and the final build after either.
    static Version ReleaseVersion(string value)
    {
        var m=Regex.Match(value??"", @"\Av?([0-9]{1,6})\.([0-9]{1,6})\.([0-9]{1,6})(?:-rc\.([0-9]{1,6}))?\z");
        if(!m.Success) return null;
        return new Version(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value),
            int.Parse(m.Groups[3].Value),m.Groups[4].Success?int.Parse(m.Groups[4].Value):int.MaxValue);
    }
    static string FindUpdate(Stream input,string installed)
    {
        string digest;
        return SelectUpdate(input,installed,out digest,out _,out _);
    }
    static Uri AssetUri(string tag,Asset asset){
        if(ReleaseVersion(tag)==null || asset==null ||
            !Array.Exists(PackagePrefixes,p=>asset.name==p+tag.TrimStart('v')+"-win-x64.zip") ||
            !Uri.TryCreate(asset.browser_download_url,UriKind.Absolute,out var uri) ||
            !AssetHost(uri) || uri.Host!="github.com" || uri.Query!="" || uri.Fragment!="" ||
            !Regex.IsMatch(uri.AbsolutePath,@"\A/Wigbolt/[A-Za-z0-9_.-]+/releases/download/"+
                Regex.Escape(tag+"/"+asset.name)+@"\z"))throw new InvalidDataException();
        return uri;
    }
    static string SelectUpdate(Stream input,string installed,out string digest,out Uri download,out string page)
    {
        digest=null;
        download=null;
        page=Releases;
        var releases=(Release[])new DataContractJsonSerializer(typeof(Release[])).ReadObject(input);
        var best=ReleaseVersion(installed);
        if(best==null || releases==null) throw new InvalidDataException();
        string tag=null;
        bool usable=false;
        foreach(var r in releases) {
            if(r==null || r.draft || r.assets==null) continue;
            var version=ReleaseVersion(r.tag_name);
            if(version==null) continue;
            Asset asset=null;
            foreach(string prefix in PackagePrefixes){
                string zip=prefix+r.tag_name.TrimStart('v')+"-win-x64.zip";
                asset=Array.Find(r.assets,a=>a!=null && a.state=="uploaded" && a.name==zip);
                if(asset!=null)break;
            }
            if(asset==null) continue;
            usable=true;
            if(tag==null || version>best){
                var uri=AssetUri(r.tag_name,asset);
                page=uri.AbsoluteUri.Split("/download/")[0];
                if(version>best){best=version;tag=r.tag_name;digest=asset.digest;download=uri;}
            }
        }
        if(!usable) throw new InvalidDataException();
        return tag;
    }
    static string FetchUpdate(string installed,out string digest,out Uri download,out string page)
    {
        // Legacy .NET Framework hosts may default to TLS 1.0.
        if((int)ServicePointManager.SecurityProtocol!=0)
            ServicePointManager.SecurityProtocol|=(SecurityProtocolType)3072;
        var req=(HttpWebRequest)WebRequest.Create(Feed);
        req.UserAgent="HUNGER-Loot-Tracker";
        req.Accept="application/vnd.github+json";
        req.AllowAutoRedirect=false;
        req.Timeout=req.ReadWriteTimeout=6000;
        using(var response=(HttpWebResponse)req.GetResponse())
        using(var stream=response.GetResponseStream())
        using(var data=new MemoryStream()) {
            if(response.StatusCode!=HttpStatusCode.OK) throw new InvalidDataException();
            var buffer=new byte[8192];
            int n;
            while((n=stream.Read(buffer,0,buffer.Length))>0) {
                if(data.Length+n>2097152) throw new InvalidDataException();
                data.Write(buffer,0,n);
            }
            data.Position=0;
            return SelectUpdate(data,installed,out digest,out download,out page);
        }
    }
    void RefreshUpdate()
    {
        AtlasUpdate();
        if(UpdateChanged!=null) UpdateChanged();
    }
    // A check can finish behind the first-run guide or while the game has focus.
    // Defer the offer until the launcher itself is foreground again.
    void OfferStartupUpdate()
    {
        if(!pendingOffer || IsDisposed || Disposing || !IsHandleCreated)return;
        if(GetForegroundWindow()!=Handle || !Enabled || !Visible || WindowState==FormWindowState.Minimized)return;
        pendingOffer=false;
        Activated-=ResumeOffer;
        if(available==null || checking || UpdateChanged!=null || File.Exists(NoAutoCheck) ||
           ending || (start!=null && !reported))return;
        ShowUpdates(true);
    }
    void ResumeOffer(object sender,EventArgs args)
    {
        // Let activation and modal close processing complete before showing a dialog.
        BeginInvoke(new Action(OfferStartupUpdate));
    }
    bool pendingOffer;
    void CheckUpdates(bool startup=false)
    {
        if(checking || (startup && File.Exists(NoAutoCheck))) return;
        checking=true;
        string installed=Application.ProductVersion;
        checkMessage="Checking GitHub…";
        RefreshUpdate();
        System.Threading.ThreadPool.QueueUserWorkItem(delegate {
            string tag=null, error=null, digest=null;
            Uri download=null;
            string page=Releases;
            try { tag=FetchUpdate(installed,out digest,out download,out page); }
            catch(Exception ex) { error=ex.GetType().Name; }
            try {
                BeginInvoke(new Action(delegate {
                    if(IsDisposed || Disposing) return;
                    checking=false;
                    available=tag;
                    zipDigest=digest;
                    packageUri=download;
                    releasePage=page;
                    checkMessage=error!=null?"Check unavailable. Try again later.":
                        tag==null?"No newer Windows release found.":"New version available   /   "+tag;
                    WriteLog("UPDATES "+(error??tag??"current"));
                    RefreshUpdate();
                    if(startup && tag!=null && UpdateChanged==null) {
                        pendingOffer=true;
                        Activated+=ResumeOffer;
                        OfferStartupUpdate();
                    }
                }));
            } catch(InvalidOperationException) { /* Launcher already closed. */ }
        });
    }
    bool UpdateInRaid=>start!=null && !reported;
    bool CanInstallUpdate(bool busy)=>!busy && !checking && available!=null && !UpdateInRaid && ValidDigest(zipDigest);

    static void PostUpdateProgress(Form dialog,Action show){
        // A closing owner may destroy the handle between the post and delivery.
        try {
            dialog.BeginInvoke(new Action(delegate {
                if(!dialog.IsDisposed && !dialog.Disposing)show();
            }));
        } catch(InvalidOperationException) { /* No dialog handle remains. */ }
    }

    void ShowUpdates(bool offer=false)
    {
        pendingOffer=false;
        Activated-=ResumeOffer;
        bool highlights=!offer && Application.ProductVersion.Split('+')[0]=="1.0.0-rc.163";
        int extra=highlights?164:0;
        using(var dialog=ReportWindow(offer?Brand+"  /  Update available":Brand+"  /  Updates",612,offer?224:300+extra)) {
            dialog.BackColor=AtlasInk;
            if(offer) {
                dialog.TopMost=false;
                dialog.StartPosition=FormStartPosition.CenterParent;
            }
            var automaticCheck=new PanelCheck { Text="Check GitHub at startup",Checked=!File.Exists(NoAutoCheck),
                Bounds=new System.Drawing.Rectangle(26,121,490,30) };
            dialog.Controls.Add(automaticCheck);
            var check=ReportButton(dialog,"Check now",26,236+extra,112);
            var open=ReportButton(dialog,"Open GitHub",148,236+extra,130);
            var install=ReportButton(dialog,"Update & Restart",288,236+extra,182,true);
            var close=ReportButton(dialog,"Close",480,236+extra,106);
            if(offer) {
                automaticCheck.Visible=check.Visible=false;
                open.SetBounds(26,160,154,38);
                open.Text="Release notes";
                install.SetBounds(262,160,196,38);
                close.Top=160;
                dialog.ActiveControl=close;
            }
            close.DialogResult=DialogResult.Cancel;
            dialog.CancelButton=close;
            string notice="",progress="";
            bool busyUpdate=false;
            bool shownRaid=false;
            Action refresh=delegate {
                check.Enabled=!checking && !busyUpdate;
                open.Enabled=automaticCheck.Enabled=close.Enabled=!busyUpdate;
                install.Visible=available!=null;
                shownRaid=UpdateInRaid;
                install.Enabled=CanInstallUpdate(busyUpdate);
                dialog.Invalidate();
            };
            // Raid transitions do not raise UpdateChanged. Refresh only on a
            // transition while the modal dialog is open, and recheck on click.
            using var raidWatch=new System.Windows.Forms.Timer { Interval=250 };
            raidWatch.Tick+=delegate { if(shownRaid!=UpdateInRaid)refresh(); };
            raidWatch.Start();
            dialog.FormClosing+=delegate(object sender,FormClosingEventArgs e) {
                if(busyUpdate && e.CloseReason==CloseReason.UserClosing) e.Cancel=true;
            };
            dialog.Paint+=delegate(object sender,PaintEventArgs e) {
                var g=e.Graphics;
                using var rule=new Pen(AtlasRule);
                AtlasTitle(g,offer?"A new version is available":Brand+" updates",new(26,13,560,40),27);
                g.DrawLine(rule,26,offer?137:220+extra,586,offer?137:220+extra);
                if(offer) {
                    AtlasText(g,"Installed   "+Application.ProductVersion+"      /      New   "+available,new(26,55,560,28),16,AtlasGold);
                    string message=busyUpdate?progress:notice!=""?notice:
                        UpdateInRaid?"Finish your current raid before updating.":
                        !ValidDigest(zipDigest)?"No checksum available. Open the release notes to download manually.":
                        Brand+" will restart. Your settings and raid history stay here.";
                    DashText(g,message,new(26,92,560,28),15,notice==""?AtlasSoft:AtlasGold);
                    return;
                }
                DashText(g,"Installed   /   "+Application.ProductVersion,new(26,51,560,24),15,AtlasSoft);
                AtlasText(g,busyUpdate?progress:checkMessage,new(26,82,560,30),17,AtlasGold);
                string hint=available==null?"Includes release candidates. Updates require your approval.":
                    UpdateInRaid?"Finish your current raid before updating.":
                    !ValidDigest(zipDigest)?"No GitHub checksum available. Use Open GitHub.":
                    "Updates replace this EXE and keep a backup in the same folder.";
                DashText(g,hint,new(26,159,560,24),14,AtlasSoft);
                DashText(g,notice==""?"Your saved settings and expedition history stay on this PC.":notice,new(26,186,560,24),14,notice==""?AtlasSoft:AtlasGold);
                if(highlights){
                    g.DrawLine(rule,26,220,586,220);
                    AtlasText(g,"What’s new in RC163",new(26,230,560,30),20,AtlasGold);
                    DashText(g,"Faster inventory and loot prices",new(26,265,560,21),15,AtlasPaper,true);
                    DashText(g,"Buddy reuses inventory controls and skips unchanged price labels.",new(26,286,560,21),14,AtlasSoft);
                    DashText(g,"First price drew 68% sooner in replay (RC161 vs RC162, median).",new(26,307,560,21),14,AtlasSoft);
                    DashText(g,"Stretched displays and split inventory on 32:9",new(26,334,560,21),15,AtlasPaper,true);
                    DashText(g,"4:3 and 16:10 tested in game. GPU stretching is still experimental.",new(26,355,560,21),14,AtlasSoft);
                }
            };
            automaticCheck.Click+=delegate {
                try {
                    if(automaticCheck.Checked) File.Delete(NoAutoCheck);
                    else UserData.Write(NoAutoCheck,"off");
                    notice="Saved for the next launch.";
                } catch(Exception e)when(e is IOException or UnauthorizedAccessException) {
                    WarnOnce("Update preference",e);
                    automaticCheck.Checked=!File.Exists(NoAutoCheck);
                    notice="Could not save your preference.";
                }
                dialog.Invalidate();
            };
            check.Click+=delegate { notice=""; CheckUpdates(); };
            install.Click+=delegate {
                if(!CanInstallUpdate(busyUpdate))return;
                busyUpdate=true;
                notice="";
                progress="Downloading "+available+"…";
                refresh();
                string tag=available, digest=zipDigest, exe=Application.ExecutablePath;
                var uri=packageUri;
                WriteLog("UPDATE requested "+tag);
                System.Threading.ThreadPool.QueueUserWorkItem(delegate {
                    string error=null, failure=null;
                    try {
                        InstallUpdate(tag,digest,uri,exe,delegate(string message) {
                            PostUpdateProgress(dialog,delegate { progress=message; dialog.Invalidate(); });
                        });
                    } catch(Exception ex) {
                        error=ex is LauncherSwap.RollbackFailure?"Restore failed. See the log for the backup filename.":
                            ex is NotSupportedException?"Startup check failed. Check .NET 10 Desktop x64.":
                              ex is InvalidDataException?"Verification failed. Check the release on GitHub.":
                            ex is WebException?"Download failed. Check your connection and retry.":
                            ex is UnauthorizedAccessException?"Use a writable folder or update manually from GitHub.":
                            "Update failed. Check the local log or use Open GitHub.";
                        failure=ex.GetType().Name+" "+ex.HResult;
                        if(ex is LauncherSwap.RollbackFailure rollback)failure+=" backup="+rollback.Backup;
                    }
                    try {
                        dialog.BeginInvoke(new Action(delegate {
                            busyUpdate=false;
                            if(error!=null) { WriteLog("UPDATE failed "+failure); notice=error; refresh(); return; }
                            WriteLog("UPDATE restarted "+tag);
                            Application.Exit();
                        }));
                    } catch(InvalidOperationException) {}
                });
            };
            open.Click+=delegate {
                try { Process.Start(new ProcessStartInfo(releasePage+(available==null?"":"/tag/"+available)) { UseShellExecute=true }); }
                catch(Exception) { notice="Could not open your browser."; dialog.Invalidate(); }
            };
            UpdateChanged+=refresh;
            try { refresh(); dialog.ShowDialog(this); }
            finally { UpdateChanged-=refresh; }
        }
    }
}
