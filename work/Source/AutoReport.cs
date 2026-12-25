// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot
{
    static string AutoReportPath { get { return Path.Combine(Path.GetDirectoryName(positionFile),"disable-result-prompts.txt"); } }
    bool autoReport=setup.AutoEnd??!File.Exists(AutoReportPath);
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
        int previousParty;
        string previousMap;
        public int Party { get; private set; }
        public string Map { get; private set; }
        public void Clear() {
            matches=0;
            candidate=DialogResult.None;
            previousParty=Party=0;
            previousMap=Map=null;
        }
        public void Miss(DialogResult type)
        {
            Clear();
            if(prompted==type && ++absent>=3) prompted=DialogResult.None;
        }
        public bool Observe(DialogResult result,DateTime now,int size=0,string map=null)
        {
            if(result==DialogResult.None) { Clear(); return false; }
            if(result==prompted) { absent=0; return false; }
            if(result!=candidate || now<last || (now-last).TotalMilliseconds>900) Clear();
            else if((now-last).TotalMilliseconds<100) return false;
            if(size>0 && size==previousParty)Party=size;
            if(map!=null && map==previousMap)Map=map;
            previousParty=size;
            previousMap=map;
            candidate=result;
            last=now;
            if(++matches!=3) return false;
            prompted=result;
            absent=0;
            return true;
        }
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
        // Read both fields during banner confirmation, before the player can
        // dismiss the XP page. The earlier death splash has no XP details.
        int size=0;
        string map=null;
        if(!checkDeath) {
            ReadClock(failedXp);
            size=ReadDetail(PartyArea,ReadParty);
            if(raidLocation==null)map=ReadDetail(FooterArea,b=>FooterMap(b,failedXp));
            if(GetForegroundWindow()!=gameWindow){resultSequence.Clear();return;}
        }
        if(!resultSequence.Observe(outcome,now,size,map)) {
            if(resultSequence.prompted==outcome) checkDeath=!checkDeath;
            return;
        }
        if(party==0)party=resultSequence.Party;
        raidLocation??=resultSequence.Map;
        resultSequence.Clear();
        WriteLog("AUTO RESULT  "+(failedXp?"failed XP":checkDeath?"death":"extraction"));
        ShowRaidOverlay(gameWindow,outcome);
        if(failedXp && reported)deathXp=true;
    }
}
