// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Wigbolt
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Loot
{
    const string Releases="https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases";
    const string Feed="https://api.github.com/repos/Wigbolt/HUNGER-Loot-Tracker/releases?per_page=30";
    static string NoAutoCheck { get { return Path.Combine(Path.GetDirectoryName(positionFile),"updates-off"); } }
    Button updateButton;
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
        return SelectUpdate(input,installed,out digest);
    }
    static string SelectUpdate(Stream input,string installed,out string digest)
    {
        digest=null;
        var releases=(Release[])new DataContractJsonSerializer(typeof(Release[])).ReadObject(input);
        var best=ReleaseVersion(installed);
        if(best==null || releases==null) throw new InvalidDataException();
        string tag=null;
        bool usable=false;
        foreach(var r in releases) {
            if(r==null || r.draft || r.assets==null) continue;
            var version=ReleaseVersion(r.tag_name);
            if(version==null) continue;
            string zip="LootTracker-"+r.tag_name.TrimStart('v')+"-win-x64.zip";
            var asset=Array.Find(r.assets,a=>a!=null && a.state=="uploaded" && a.name==zip);
            if(asset==null) continue;
            usable=true;
            if(version>best) { best=version; tag=r.tag_name; digest=asset.digest; }
        }
        if(!usable) throw new InvalidDataException();
        return tag;
    }
    static string FetchUpdate(string installed,out string digest)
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
            return SelectUpdate(data,installed,out digest);
        }
    }
    void RefreshUpdate()
    {
        updateButton.Visible=!developerMode && available!=null;
        updateButton.Text=available!=null?(ClientSize.Width<935?"Update":"Update available"):checking?"Checking…":"Updates";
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
            try { tag=FetchUpdate(installed,out digest); }
            catch(Exception ex) { error=ex.GetType().Name; }
            try {
                BeginInvoke(new Action(delegate {
                    if(IsDisposed || Disposing) return;
                    checking=false;
                    available=tag;
                    zipDigest=digest;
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
    void ShowUpdates(bool offer=false)
    {
        pendingOffer=false;
        Activated-=ResumeOffer;
        using(var dialog=ReportWindow(offer?"HUNGER  /  Update available":"HUNGER  /  Updates",612,offer?224:300)) {
            if(offer) {
                dialog.TopMost=false;
                dialog.StartPosition=FormStartPosition.CenterParent;
            }
            var automaticCheck=new PanelCheck { Text="Check GitHub at startup",Checked=!File.Exists(NoAutoCheck),
                Bounds=new System.Drawing.Rectangle(26,121,490,30) };
            dialog.Controls.Add(automaticCheck);
            var check=ReportButton(dialog,"Check now",26,236,112);
            var open=ReportButton(dialog,"Open GitHub",148,236,130);
            var install=ReportButton(dialog,"Update & Restart",288,236,182,true);
            var close=ReportButton(dialog,"Close",480,236,106);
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
            bool inRaid=start!=null && !reported;
            Action refresh=delegate {
                check.Enabled=!checking && !busyUpdate;
                open.Enabled=automaticCheck.Enabled=close.Enabled=!busyUpdate;
                install.Visible=available!=null;
                install.Enabled=!busyUpdate && !checking && !inRaid && ValidDigest(zipDigest);
                dialog.Invalidate();
            };
            dialog.FormClosing+=delegate(object sender,FormClosingEventArgs e) {
                if(busyUpdate && e.CloseReason==CloseReason.UserClosing) e.Cancel=true;
            };
            dialog.Paint+=delegate(object sender,PaintEventArgs e) {
                if(offer) {
                    JournalText(e.Graphics,"A new version is available",26,34,25,Paper);
                    JournalText(e.Graphics,"Installed   "+Application.ProductVersion+"      /      New   "+available,26,70,17,Gold);
                    string message=busyUpdate?progress:notice!=""?notice:
                        !ValidDigest(zipDigest)?"No checksum available. Open the release notes to download manually.":
                        "The tracker will restart. Your settings and expedition history will stay here.";
                    JournalText(e.Graphics,message,26,110,15,notice==""?Muted:Gold);
                    e.Graphics.DrawLine(System.Drawing.Pens.DimGray,26,137,586,137);
                    return;
                }
                JournalText(e.Graphics,"Tracker updates",26,33,23,Paper);
                JournalText(e.Graphics,"Installed   /   "+Application.ProductVersion,26,65,15,Muted);
                JournalText(e.Graphics,busyUpdate?progress:checkMessage,26,97,17,Gold);
                string hint=available==null?"Includes release candidates. Updates require your approval.":
                    inRaid?"Finish your current raid before updating.":
                    !ValidDigest(zipDigest)?"No GitHub checksum available. Use Open GitHub.":
                    "Updates replace this EXE and keep a backup in the same folder.";
                JournalText(e.Graphics,hint,26,171,14,Muted);
                JournalText(e.Graphics,notice==""?"Your saved settings and expedition history stay on this PC.":notice,26,198,14,Muted);
            };
            automaticCheck.Click+=delegate {
                try {
                    if(automaticCheck.Checked) File.Delete(NoAutoCheck);
                    else {
                        Directory.CreateDirectory(Path.GetDirectoryName(NoAutoCheck));
                        File.WriteAllText(NoAutoCheck,"off");
                    }
                    notice="Saved for the next launch.";
                } catch(Exception) {
                    automaticCheck.Checked=!File.Exists(NoAutoCheck);
                    notice="Could not save your preference.";
                }
                dialog.Invalidate();
            };
            check.Click+=delegate { notice=""; CheckUpdates(); };
            install.Click+=delegate {
                if(busyUpdate || checking || available==null || (start!=null && !reported)) return;
                busyUpdate=true;
                notice="";
                progress="Downloading "+available+"…";
                refresh();
                string tag=available, digest=zipDigest, exe=Application.ExecutablePath;
                WriteLog("UPDATE requested "+tag);
                System.Threading.ThreadPool.QueueUserWorkItem(delegate {
                    string error=null, failure=null;
                    try {
                        InstallUpdate(tag,digest,exe,delegate(string message) {
                            dialog.BeginInvoke(new Action(delegate { progress=message; dialog.Invalidate(); }));
                        });
                    } catch(Exception ex) {
                        error=ex is NotSupportedException?"Startup check failed. Check .NET 10 Desktop x64.":
                              ex is InvalidDataException?"Verification failed. Check the release on GitHub.":
                            ex is WebException?"Download failed. Check your connection and retry.":
                            ex is UnauthorizedAccessException?"Use a writable folder or update manually from GitHub.":
                            "Update failed. Check the local log or use Open GitHub.";
                        failure=ex.GetType().Name+" "+ex.HResult;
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
                try { Process.Start(new ProcessStartInfo(Releases+(available==null?"":"/tag/"+available)) { UseShellExecute=true }); }
                catch(Exception) { notice="Could not open your browser."; dialog.Invalidate(); }
            };
            UpdateChanged+=refresh;
            try { refresh(); dialog.ShowDialog(this); }
            finally { UpdateChanged-=refresh; }
        }
    }
}
