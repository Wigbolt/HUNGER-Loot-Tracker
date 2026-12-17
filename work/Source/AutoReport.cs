// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot
{
    static string AutoReportPath { get { return Path.Combine(Path.GetDirectoryName(positionFile),"disable-result-prompts.txt"); } }
    bool autoReport=!File.Exists(AutoReportPath);
    readonly ResultSequence resultSequence=new ResultSequence();
    DateTime nextResultProbe;
    Bitmap deathTile, extractionTile;
    bool checkDeath=true;

    sealed class ResultSequence
    {
        public DialogResult candidate;
        int matches,absent;
        public DialogResult prompted;
        DateTime last;
        public void Clear() { matches=0; candidate=DialogResult.None; }
        public void Miss(DialogResult type)
        {
            Clear();
            if(prompted==type && ++absent>=3) prompted=DialogResult.None;
        }
        public bool Observe(DialogResult result,DateTime now)
        {
            if(result==DialogResult.None) { Clear(); return false; }
            if(result==prompted) { absent=0; return false; }
            if(result!=candidate || now<last || (now-last).TotalMilliseconds>900) matches=0;
            else if((now-last).TotalMilliseconds<100) return false;
            candidate=result;
            last=now;
            if(++matches!=3) return false;
            prompted=result;
            absent=0;
            return true;
        }
    }

    void AddAutoReportSetting(Form dialog)
    {
        var toggle=new PanelCheck { Text="Auto raid end",Checked=autoReport,
            Bounds=new Rectangle(410,89,174,32),ForeColor=Paper,Font=Font,UseCompatibleTextRendering=true };
        dialog.Controls.Add(toggle);
        dialog.FormClosing+=delegate {
            if(toggle.Checked==autoReport) return;
            try {
                if(!toggle.Checked) {
                    Directory.CreateDirectory(Path.GetDirectoryName(AutoReportPath));
                    File.WriteAllText(AutoReportPath,"disabled");
                } else File.Delete(AutoReportPath);
                autoReport=toggle.Checked;
                resultSequence.Clear();
            } catch(Exception ex) {
                MessageBox.Show(dialog,ex.Message,"Could not save auto raid end");
            }
        };
    }

    void ProbeResult()
    {
        var now=DateTime.UtcNow;
        if((!autoStart && (!autoReport || !overlayEnabled)) || start==null || reported || ending ||
           !RaidDisplay(preparedDisplay) || now<nextResultProbe) return;
        // A queue can still be observed if focus was lost during return.
        if(autoStart && HubSignal(now) is string hub) { PauseAtHub(hub); return; }
        // Alternate small regions until a match, then verify the same banner.
        var area=checkDeath?DeathArea:ExtractionArea;
        if(checkDeath && deathTile==null) deathTile=new Bitmap(area.Width,area.Height);
        if(!checkDeath && extractionTile==null) extractionTile=new Bitmap(area.Width,area.Height);
        var tile=checkDeath?deathTile:extractionTile;
        int signal=ReadRaidTile(area,tile,b=>checkDeath?
            (IsReturning(b)?2:IsDeathScreen(b)?1:0):(IsExtractionScreen(b)?1:FailedBanner(b)?3:0));
        bool failedXp=signal==3;
        bool match=signal==1 || failedXp;
        nextResultProbe=now.AddMilliseconds(match?135:350);
        var outcome=checkDeath || failedXp?DialogResult.No:DialogResult.Yes;
        if(GetForegroundWindow()!=gameWindow) { resultSequence.Clear(); return; }
        if(checkDeath && autoStart) {
            bool returning=signal==2;
            if(Returning(returning,now)) { PauseAtHub("Returning to Chateau"); return; }
            if(returning) { nextResultProbe=now.AddMilliseconds(135); return; }
        }
        if(!autoReport || !overlayEnabled) { checkDeath=true; return; }
        if(!match) { if(!checkDeath) pendingMinutes=confirmedMinutes=-1; resultSequence.Miss(outcome); checkDeath=!checkDeath; return; }
        if(!checkDeath) ReadClock(failedXp);
        if(!resultSequence.Observe(outcome,now)) {
            if(resultSequence.prompted==outcome) checkDeath=!checkDeath;
            return;
        }
        resultSequence.Clear();
        WriteLog("AUTO RESULT  "+(failedXp?"failed XP":checkDeath?"death":"extraction"));
        ShowRaidOverlay(gameWindow,outcome);
        if(failedXp && reported)deathXp=true;
    }
}
