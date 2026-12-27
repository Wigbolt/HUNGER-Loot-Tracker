// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.IO;
using System.Threading;

partial class Loot
{
    // Group already deduplicated opt-in crops by the recognizer's best guess.
    // These are investigation hints only and never train or price an item.
    readonly System.Collections.Generic.SortedDictionary<string,int> misses =
        new System.Collections.Generic.SortedDictionary<string,int>();
    void IndexUnknown(string detail,string file,bool container=false)
    {
        if(!captureIssues.Checked) return;
        // Diagnose has already saved this crop. Record the original single-frame
        // decision so a future recognizer can be compared without another raid.
        // This manifest is only read by the offline test harness.
        if(liveFrame!=null && detail.StartsWith(" frame=",StringComparison.Ordinal)) {
            try {
                File.AppendAllText(Path.Combine(IssueFolder,"replay.tsv"),
                    string.Join("\t",file,container,ScaledInput(liveFrame),detail.Trim(),"-","-")+Environment.NewLine);
            } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {
                WriteLog("Could not index diagnostic crop "+file);
            }
        }
        if(!detail.Contains(" accepted=unknown")) return;
        int first=detail.IndexOf("candidate=",StringComparison.Ordinal);
        int end=detail.IndexOf(" similarity=",StringComparison.Ordinal);
        string name=first>=0 && end>first+10 ? detail.Substring(first+10,end-first-10) : "Unmatched";
        int count;
        misses.TryGetValue(name,out count);
        misses[name]=count+1;
        WriteLog("UNKNOWN REVIEW  candidate="+name+" samples="+(count+1)+" file="+file);
        try {
            using(var output=new StreamWriter(Path.Combine(IssueFolder,"unknown-items.txt"))) {
                output.WriteLine("Unconfirmed candidates by distinct diagnostic sample. See UNKNOWN REVIEW in the run log for file names.");
                foreach(var pair in misses) output.WriteLine(pair.Value+"  "+pair.Key);
            }
        } catch(IOException) { WriteLog("Could not write unknown item summary"); }
          catch(UnauthorizedAccessException) { WriteLog("Could not write unknown item summary"); }
    }

    // Reuse the scanner's panel pixels only. Never read the desktop on a hotkey.
    sealed class PanelShot
    {
        public Bitmap image;
        public DateTime time;
        public int frame;
        public string panel, detail, file, container;
    }
    readonly PanelShot[] recentShots=new PanelShot[4];
    bool currentPanel;
    string frameProblem, repeatedProblem;
    int problemTicks, shotCount, problemPanel;
    int pendingShots;
    DateTime nextAutoShot;

    void ExpireShots(DateTime now)
    {
        for(int i=0;i<recentShots.Length;i++) {
            var shot=recentShots[i];
            if(shot==null || (now-shot.time).TotalSeconds<60) continue;
            shot.image.Dispose();
            recentShots[i]=null;
        }
    }
    void ClearShots()
    {
        ExpireShots(DateTime.MaxValue);
        currentPanel=false;
        nextAutoShot=DateTime.MinValue;
        problemTicks=0;
        repeatedProblem=frameProblem=null;
    }
    void RememberPanel(bool full,DateTime now,bool manual=false)
    {
        if(!captureIssues.Checked || !currentPanel || liveFrame==null || captureFailed) return;
        int index=full?2:0;
        var previous=recentShots[index];
        if(manual && previous!=null && previous.frame==diagnosticFrame) return;
        string problem=hoverReason=="unmatched" || hoverReason=="HOLD weak-match" ? "hover miss" :
            hoverGrid.Contains(" rejected=") ? "rejected scan" : null;
        if(!manual) {
            problemTicks=problem==null?0:problem==repeatedProblem && problemPanel==index?problemTicks+1:1;
            repeatedProblem=problem;
            problemPanel=index;
        }
        if(problemTicks==3 && frameProblem==null) frameProblem=problem;
        bool auto=!manual && frameProblem!=null && now>=nextAutoShot && shotCount<24;
        if(!manual && !auto && previous!=null) {
            double age=(now-previous.time).TotalMilliseconds;
            if(age<120 || (age<450 && (full || previous.container==lastContainer))) return;
        }
        try {
            var shot=new PanelShot {
                panel=full?"inventory":"container", time=now, frame=diagnosticFrame, container=lastContainer,
                detail="display="+preparedDisplay+" cursor="+GridCursor+" hover="+hoverReason+
                       " grid="+hoverGrid+" HUD="+hud.value+"c",
                image=(Bitmap)liveFrame.Clone()
            };
            if(recentShots[index+1]!=null) recentShots[index+1].image.Dispose();
            recentShots[index+1]=previous;
            recentShots[index]=shot;
            if(auto) {
                nextAutoShot=now.AddSeconds(5);
                SaveShot(shot,frameProblem);
                if(previous!=null && (now-previous.time).TotalSeconds<2 && shotCount<24)
                    SaveShot(previous,"before "+frameProblem);
            }
        } catch(Exception ex) {
            captureFailed=true;
            WriteLog("SNAPSHOT paused "+ex.GetType().Name);
        }
    }
    void SaveRecent()
    {
        ExpireShots(DateTime.UtcNow);
        bool found=false;
        foreach(var shot in recentShots) {
            if(shot==null) continue;
            found=true;
            SaveShot(shot,"Ctrl+F10");
        }
        if(!found) WriteLog("SNAPSHOT no panel in the last 60 seconds");
    }
    void SaveShot(PanelShot shot,string reason)
    {
        if(!captureIssues.Checked) return;
        if(shot.file!=null) {
            WriteLog("SNAPSHOT reference "+shot.file+" "+reason);
            return;
        }
        if(shotCount>=40 || Thread.VolatileRead(ref pendingShots)>=6) {
            WriteLog("SNAPSHOT skipped "+(shotCount>=40?"run limit":"writer busy"));
            return;
        }
        string folder=IssueFolder, log=logFile;
        string file=String.Format("{0:HHmmss-fff}-{1}-frame{2}.png",shot.time.ToLocalTime(),shot.panel,shot.frame);
        try {
            // The UI can rotate or clear the buffer while the writer encodes PNGs.
            var copy=(Bitmap)shot.image.Clone();
            // Keep accepted PNGs alive through process shutdown without blocking the UI.
            var writer=new Thread(new ThreadStart(delegate {
                try {
                    Directory.CreateDirectory(folder);
                    copy.Save(Path.Combine(folder,file),System.Drawing.Imaging.ImageFormat.Png);
                } catch(Exception ex) {
                    try {
                        BeginInvoke(new Action(delegate {
                            if(logFile!=log) return;
                            shot.file=null;
                            WriteLog("SNAPSHOT failed "+file+" "+ex.GetType().Name);
                            status.Text="Could not save screenshot. Check folder permissions.";
                        }));
                    } catch(InvalidOperationException) {}
                } finally {
                    copy.Dispose();
                    Interlocked.Decrement(ref pendingShots);
                }
            })){IsBackground=false};
            Interlocked.Increment(ref pendingShots);
            try { writer.Start(); }
            catch { Interlocked.Decrement(ref pendingShots); copy.Dispose(); throw; }
            shotCount++;
            shot.file=file;
            WriteLog("SNAPSHOT queued "+file+" reason="+reason+" "+shot.detail);
        } catch(Exception ex) { WriteLog("SNAPSHOT unavailable "+ex.GetType().Name); }
    }
}
