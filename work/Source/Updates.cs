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
    string available, checkMessage="No check yet.";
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
            if(!Array.Exists(r.assets,a=>a!=null && a.state=="uploaded" && a.name==zip)) continue;
            usable=true;
            if(version>best) { best=version; tag=r.tag_name; }
        }
        if(!usable) throw new InvalidDataException();
        return tag;
    }
    static string FetchUpdate(string installed)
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
            return FindUpdate(data,installed);
        }
    }
    void RefreshUpdate()
    {
        updateButton.Visible=!developerMode && available!=null;
        updateButton.Text=available!=null?"Update available":checking?"Checking…":"Updates";
        if(UpdateChanged!=null) UpdateChanged();
    }
    void CheckUpdates()
    {
        if(checking) return;
        checking=true;
        string installed=Application.ProductVersion;
        checkMessage="Checking GitHub…";
        RefreshUpdate();
        System.Threading.ThreadPool.QueueUserWorkItem(delegate {
            string tag=null, error=null;
            try { tag=FetchUpdate(installed); }
            catch(Exception ex) { error=ex.GetType().Name; }
            try {
                BeginInvoke(new Action(delegate {
                    if(IsDisposed || Disposing) return;
                    checking=false;
                    if(error==null) available=tag;
                    checkMessage=error!=null?"Check unavailable. Try again later.":
                        tag==null?"No newer Windows release found.":"New version available   /   "+tag;
                    WriteLog("UPDATES "+(error??tag??"current"));
                    RefreshUpdate();
                }));
            } catch(InvalidOperationException) { /* Launcher already closed. */ }
        });
    }
    void ShowUpdates()
    {
        using(var dialog=ReportWindow("HUNGER  /  Updates",558,300)) {
            var automaticCheck=new PanelCheck { Text="Check GitHub at startup",Checked=!File.Exists(NoAutoCheck),
                Bounds=new System.Drawing.Rectangle(26,121,490,30) };
            dialog.Controls.Add(automaticCheck);
            var check=ReportButton(dialog,"Check now",26,236,132);
            var open=ReportButton(dialog,"Open GitHub",170,236,176,true);
            var close=ReportButton(dialog,"Close",416,236,116);
            close.DialogResult=DialogResult.Cancel;
            dialog.CancelButton=close;
            string notice="";
            Action refresh=delegate {
                check.Enabled=!checking;
                open.Text=available==null?"Open GitHub":"View "+available;
                dialog.Invalidate();
            };
            dialog.Paint+=delegate(object sender,PaintEventArgs e) {
                JournalText(e.Graphics,"Tracker updates",26,33,23,Paper);
                JournalText(e.Graphics,"Installed   /   "+Application.ProductVersion,26,65,15,Muted);
                JournalText(e.Graphics,checkMessage,26,97,17,Gold);
                JournalText(e.Graphics,"Includes release candidates. Downloads are always manual.",26,171,14,Muted);
                JournalText(e.Graphics,notice==""?"No loot, logs or screenshots are sent.":notice,26,198,14,Muted);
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
            check.Click+=delegate { CheckUpdates(); };
            open.Click+=delegate {
                try { Process.Start(Releases+(available==null?"":"/tag/"+available)); }
                catch(Exception) { notice="Could not open your browser."; dialog.Invalidate(); }
            };
            UpdateChanged+=refresh;
            try { refresh(); dialog.ShowDialog(this); }
            finally { UpdateChanged-=refresh; }
        }
    }
}
