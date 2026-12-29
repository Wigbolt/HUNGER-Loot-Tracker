// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot
{
    string raidLocation;
    Expedition detailRun;
    // The form owns one immutable report folder. Only the current raid polls,
    // but earlier failed writes remain available at character switch or exit.
    readonly HashSet<Expedition> retryDetails=new();
    readonly Dictionary<Expedition,int> retryClock=new();
    bool PendingReportWrites=>retryDetails.Count!=0 || retryClock.Count!=0;
    int detailAttempts,clockAttempts;
    DateTime nextDetails,detailsUntil;
    int lastParty,party;
    string cause,lastCause;
    DateTime lastCauseAt,previewUntil;
    Expedition pendingPreview;
    static readonly byte[] shamblerMask=Convert.FromBase64String("AAAAAAgAeAMAMAwAbAIAIAgATAIAIAgADJ5To4g5MNr6J0k6YBLTJkkYRJKSJkkYRNLTJskaOLv+5pwdAAAAAAAA");
    static readonly byte[] forestLocation=Convert.FromBase64String("AAAAAAAAAAAAAAAwAAAAAABAAwAIAGAGAACIAAACABgBAAAGAIAAABIAAAjD++e9h2d5ZYObtEniYcnmj4AmSZIIGLIZJqJJkiQCgiwGi83b5h2H4Rl3DgAAAAAAAAAAAAAAAAAAAAAA");
    static bool IsForestLocation(Bitmap b)=>MatchesEndText(b,forestLocation,14,0,70,12,2,false);
    string lastMap,lastFooterMap;
    static readonly byte[] bridgeFooter=Convert.FromBase64String(
        "CAAAAAANCAIAAgAAAEACgACAGOcWM5CcOJ4hRSXlARwlSfIICUkJA0lIkgRSQlKCQBKSGIE8t7Q70Mx8zyEAIAAAAABABggACAAAAACQwQEAAgAAAAA8AA==");
    // Native 16:10 failed XP. Different letter spacing spans both words.
    static readonly byte[] tallBridgeFooter=Convert.FromBase64String(
        "CAAAAABoYAgACAAAAABIAAgACMM4jRFoLs4ziKJoyQs4Lkl7CCJkSRhIImkJiCNkSRBIIskJiOdoyxtoJu1xCABgAAAAAEADCAAgAAAAACACDgAgAAAAAGAB");
    // At 5120x2160 the XP footer and party label retain different kerning
    // after normalization. These masks contain only the printed UI glyphs.
    static bool WideXp(Bitmap tile)=>tile.Tag is Size {Width:5120,Height:2160};
    static readonly byte[] wideFarm=Convert.FromBase64String("AAAGAAAAANAAEAAgAwBAAEAAgAIAAMM5OQfOeT84JIQAKEQogZyQEyAYoWR6Qs6AcMQSR5krAsc6awAAAAAAAAAAAAAAAAAAAA==");
    static readonly byte[] wideParty=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAIAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAIAAAAAAAAAAAAAAAsJSTBBBSQMiKhJYokeSRiICCCAiEIEEKShBIkEgEgIBEBEKQIAWFCCRIlCJCABICI0mQlFIFkiQCACAAOQBApAlAAyAAEg==");
    static readonly byte[] wideSolo=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAOADwA8AHAAwAEABwAMADgA4ADAAwAfABgAAAA=");
    static string FooterMap(Bitmap tile,bool death){
        if(MatchesEndText(tile,tallForestFooter,38,0,70,10,2,!death))return Forest;
        if(MatchesEndText(tile,tallFarm,60,0,58,10,2,!death) ||
           (death && Native1050(tile) && MatchesEndText(tile,footer1050,60,0,58,10,2,false)))return Farm;
        foreach(int x in new[]{50,64})
            if(MatchesEndText(tile,farmMask,x,0,52,10,2,!death))return Farm;
        foreach(int x in new[]{22,36})
            if(MatchesEndText(tile,bridgeFooter,x,0,70,10,2,!death))return Bridge;
        if(!death && WideXp(tile) && MatchesEndText(tile,wideFarm,60,0,58,10,2,true) &&
            TextCorrelation(tile,wideFarm,60,0,58,10,2)<=-.80)return Farm;
        // A resampled failed XP footer can retain its original kerning. Do not
        // change a normal match or apply these light-on-dark checks to wins.
        if(death && tile.Tag is Size size){
            if(size.Width*10==size.Height*16){
                if(MatchesEndText(tile,footer1050,60,0,58,10,2,false) &&
                   TextCorrelation(tile,footer1050,60,0,58,10,2)>=.80)return Farm;
                if(MatchesEndText(tile,tallBridgeFooter,33,0,72,10,2,false) &&
                   TextCorrelation(tile,tallBridgeFooter,33,0,72,10,2)>=.80)return Bridge;
            }
            // Thin strokes disappear at the fixed ink threshold in downscaled
            // wide footage. Check the full greyscale word at its right anchor.
            if(size.Width*9==size.Height*32 && TextCorrelation(tile,bridgeFooter,22,0,70,10,2)>=.78)return Bridge;
        }
        return null;
    }
    static readonly byte[] waifMask=Convert.FromBase64String("AAAAAHB3IBoAEYEZAJgJwACALE4OAGRZMwDgD5MBADaUDAAw8WQAgAi9AwAAAAAAAA==");
    static readonly byte[] causeMask=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAGBBuODeBhA3xYIHzcQQLBREACzFAAEwYIDCIQ4DBhUAAzHMCEAweDCAQ4RDAUwAwFMOHAwWACCQobCQEgQQBsmFAwmIDjhoXhAzA4gA8/Nwx3AAAAAAAAAAAAAAAAAAA=");
    static readonly byte[] bruteMask=Convert.FromBase64String("AAAAAOADAAAANgAAADABAACAzW3HADxOEg1gM5IMAJGRZACYjCQO4HMsYwAAAAAAAA==");
    static readonly byte[] partyMask=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADAAAAAAAAAABAAAAAAAAAAAAAAAAAACaue+IjsE4FccUkRPTSOUiESOPlPakl6JE2yKTicBMBEJSkkIaE0UJ");
    static readonly byte[] partyIcon=Convert.FromBase64String("AADmBn8HPOD9ceD57/x3/hv4AfgAPAA=");
    static readonly byte[] farmMask=Convert.FromBase64String("GgACACIAIAEgACAAAAJxIgYSccooJSUgKbUYE2ICEhMKKSElICihghNyDoITCwAAAAAAAAAAAAAAAAAAAAAAAAA=");

    void ResetDetails(bool keepMap=false)
    {
        detailRun=null;
        if(!keepMap) raidLocation=null;
        lastParty=party=0;
        lastMap=lastFooterMap=null;
        lastCause=cause=null;
        pendingPreview=null;
    }

    // Result-screen 2 from the verified Duo run. The stack font has a different shape.
    static readonly byte[] duoMask=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAeAAD8AACQAwAADgAAOAAAcAAA4AAAwAAAgDkAAH8AAPwBAAAAAAAAAAAAAAA=");
    static int ReadParty(Bitmap b)
    {
        if(WideXp(b) && MatchesEndText(b,tallPartyIcon,271,0,15,12,2,false) &&
            MatchesEndText(b,wideParty,0,0,111,10,2,false) &&
            MatchesEndText(b,wideSolo,300,0,18,18,1,false) &&
            TextCorrelation(b,wideSolo,300,0,18,18)>=.81)return 1;
        // A rescaled result can retain its original kerning. Match the label and
        // icon on this tile before using the corresponding Solo glyph.
        bool icon=MatchesEndText(b,tallPartyIcon,268,0,15,12,2,false);
        bool compact=icon && MatchesEndText(b,party1050,0,0,106,7,2,false);
        bool tall=compact || (icon && MatchesEndText(b,tallParty,0,0,106,7,2,false));
        if(!tall && (!MatchesEndText(b,partyIcon,260,0,15,12,2,false) ||
           (!MatchesEndText(b,partyMask,0,0,106,7,2,false) &&
            TextCorrelation(b,partyMask,0,0,106,7,2)<.78)))return 0;
        if(tall && (MatchesEndText(b,tallSolo,292,0,26,18,1,false) ||
            (compact && MatchesEndText(b,solo1050,292,0,26,18,1,false))))return 1;
        var points=new List<Point>();
        for(int y=0;y<18;y++) for(int x=292;x<318;x++)
            if(Ink(b,x,y)) points.Add(new Point(x,y));
        int size=Recognize(points,false,true);
        if(size<0 && MatchesEndText(b,duoMask,292,0,26,18,1,false)) return 2;
        ReadOnlySpan<byte> solo=[30,30,28,12,14,14,6,6,7,15,7];
        if(size<0 && !tall && TextCorrelation(b,solo,300,4,8,11,pad:1)>=.81)return 1;
        return size>=1 && size<=3 ? size : 0;
    }

    // The short Sarlat Farm label shifts the native 16:10 summary to the right.
    static readonly byte[] farmTallHeading=Convert.FromBase64String("AADoMB6AwwMePAA+AICGICOQABsCkLBApNgAA4aMQQFEKECGgIEgAgQcMgwHEOEAEQYOgg0wcEhgFECEAGQIOAgmgEJjo7ABCwPQMLEgmAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==");
    static readonly byte[] farmTallCause=Convert.FromBase64String("AAAAAAAAAAAAAeABBgwDIAEECAMgAAAAA+DYpm1TgMk2LBsASxYsCzBLNiwb8Nnm7HMAAAAAAA==");
    static string ReadDeathCause(Bitmap tile)
    {
        if(tile.Size!=new Size(240,64))return null;
        if(Native1050(tile) && MatchesEndText(tile,why1050,26,0,106,8,2,false) &&
            ReadCause(tile,26,dreg1050,30,62))return "Dreg";
        if(MatchesEndText(tile,farmTallHeading,26,0,106,8,2,false) &&
            ReadCause(tile,26,farmTallCause,40,80))return "Suicide";
        if(MatchesEndText(tile,bridgeCauseHeading,18,0,106,8,2,false) &&
            MatchesEndText(tile,tallDreg,18,40,30,12,2,false))return "Dreg";
        if(MatchesEndText(tile,tallCauseHeading,20,0,106,8,2,false) &&
            ReadCause(tile,20,tallSuicide,40,80))return "Suicide";
        // Longer map names shift the entire result card. Align the heading first.
        for(int x=0;x<=20;x++) {
            if(!MatchesEndText(tile,causeMask,x,0,110,8,2,false))continue;
            if(ReadCause(tile,x,shamblerMask,48,98))return "Shambler";
            if(ReadCause(tile,x,bruteMask,35,65))return "Brute";
            if(ReadCause(tile,x,waifMask,35,53))return "Waif";
        }
        return null;
    }
    static bool ReadCause(Bitmap b,int left,byte[] nameMask,int cols,int end)
    {
        if(!MatchesEndText(b,nameMask,left,40,cols,11,2,false)) return false;
        for(int x=end;x<155;x+=2) for(int y=42;y<60;y+=2) if(Ink(b,left+x,y)) return false;
        return true;
    }
    void ObserveCause(string hit,DateTime now)
    {
        var gap=(now-lastCauseAt).TotalMilliseconds;
        if(hit!=null && hit==lastCause && gap>=100 && gap<=1100)cause=hit;
        lastCause=hit;
        lastCauseAt=now;
    }
    bool deathXp;
    bool PreviewDue(DateTime now)
    {
        if(pendingPreview==null)return false;
        if(!reported || pendingPreview!=detailRun || ending || !overlayEnabled || !autoReport ||
            now>previewUntil) {pendingPreview=null;return false;}
        // A confirmed party row is a second XP-screen signal if the footer is obscured.
        if(!deathXp && party==0)return false;
        pendingPreview=null;
        return true;
    }

    void ProbeDetails()
    {
        var now=DateTime.UtcNow;
        if(!automatic.Checked || !hud.locked || !Enabled || now<nextDetails ||
           !RaidDisplay(preparedDisplay) ||
           GetForegroundWindow()!=gameWindow) return;
        var run=detailRun;
        if(!reported || run==null || now>detailsUntil || Path.GetFileNameWithoutExtension(lastReport)!=run.id) return;
        bool death=run.result=="Died";
        nextDetails=now.AddMilliseconds(450);
        try {
            RetryReportWrites(run);
            if(death && cause==null && party==0 && raidReport==null) {
                if(raidLocation==null){
                    string match=ReadDetail(LocationArea,IsForestLocation)?Forest:null;
                    if(match!=null && lastMap==match)raidLocation=match;
                    lastMap=match;
                }
                var detected=ReadDetail(CauseArea,ReadDeathCause);
                ObserveCause(GetForegroundWindow()==gameWindow?detected:null,now);
            }
            if(party==0) {
                int hit=ReadDetail(PartyArea,ReadParty);
                if(hit>0 && hit==lastParty) party=hit;
                lastParty=hit;
            }
            if(raidLocation==null) {
                // A missing group label must not suppress a legible map. Require
                // the matching XP banner instead, and two matching footer reads.
                bool xp=lastParty>0 || ReadDetail(ExtractionArea,b=>death?FailedBanner(b):IsExtractionScreen(b));
                var hit=xp?ReadDetail(FooterArea,b=>FooterMap(b,death)):null;
                if(hit!=null && hit==lastFooterMap && GetForegroundWindow()==gameWindow) raidLocation=hit;
                lastFooterMap=hit;
            }
            if(run==null || !reported || GetForegroundWindow()!=gameWindow) return;
            ApplyResultDetails(run);
        } catch(Exception ex) { WriteLog("RESULT DETAILS ERROR "+ex.Message); }
    }

    void ApplyResultDetails(Expedition run)
    {
        if(run.party==party && run.map==raidLocation && run.cause==cause) return;
        run.party=party; run.map=raidLocation; run.cause=cause;
        WriteLog("RESULT DETAILS  map="+raidLocation+" party="+party+" cause="+cause);
        SaveDetails(run);
        QueuePng(lastReport,run,EarlierRaids(run));
        if(raidReport is {IsDisposed:false,HasCard:true}) raidReport.ReplaceCard(LastOverlayCard());
    }

    static long? ProtectedValue(Reading reading,Dictionary<string,int> initial,Expedition run)
    {
        return run.result=="Died"?LockboxValue(reading,initial,run):null;
    }
    static long? LockboxValue(Reading reading,Dictionary<string,int> initial,Expedition run)
    {
        if(reading==null || (!reading.lockboxVisible && !reading.cachedBox) || reading.provisional ||
           reading.ambiguous || initial==null) return null;
        var box=reading.slots.Find(e=>e.slot==100);
        if(box==null) return reading.cachedBox ? (long?)null : 0;
        if(box.item==null || box.count<=0 || box.item.name==KeyLabel) return null;
        int original;
        initial.TryGetValue(box.item.name,out original);
        var find=run.finds.Find(f=>f.name==box.item.name);
        return ReportCalculations.Protected(box.count,original,find?.quantity,find?.value??0,run.value-run.pouch);
    }

    void RetryReportWrites(Expedition run)
    {
        if(!reported || run==null || run!=detailRun || DateTime.UtcNow>detailsUntil ||
           Path.GetFileNameWithoutExtension(lastReport)!=run.id)return;
        RetryPendingReport(run,ReportRetry.Automatic);
    }

    enum ReportRetry { Automatic, Closing, Switching }

    void RetryPendingReport(Expedition run,ReportRetry mode)
    {
        if((mode!=ReportRetry.Automatic || detailAttempts>0) && retryDetails.Contains(run)){
            if(run==detailRun && detailAttempts>0)detailAttempts--;
            WriteDetails(run);
        }
        if((mode!=ReportRetry.Automatic || clockAttempts>0) && retryClock.TryGetValue(run,out int minutes)){
            if(run==detailRun && clockAttempts>0)clockAttempts--;
            WriteGameTime(run,minutes,mode);
        }
    }

    void ForgetReportWrites(string id)
    {
        retryDetails.RemoveWhere(r=>r.id==id);
        foreach(var run in retryClock.Keys.Where(r=>r.id==id).ToArray())retryClock.Remove(run);
    }

    void FlushReportWrites(ReportRetry mode)
    {
        if(!PendingReportWrites)return;
        // Read once before mutating the queues. A locked history must block
        // switching, while a removed or replaced record must stay removed.
        var history=File.ReadLines(Path.Combine(reportFolder,"history.txt")).ToHashSet();
        foreach(var run in retryDetails.Union(retryClock.Keys).ToArray()){
            if(!history.Contains(run.Record())){
                retryDetails.Remove(run);
                retryClock.Remove(run);
                continue;
            }
            RetryPendingReport(run,mode);
        }
    }

    void SaveDetails(Expedition run)
    {
        detailAttempts=3;
        WriteDetails(run);
    }
    void WriteDetails(Expedition run)
    {
        try {
            UserData.Write(Path.Combine(reportFolder,run.id+".details"),
                String.Join("|",run.map??"",run.party,run.result!="Died"?"False":run.cause=="Brute"?"True":run.cause??"False",run.protectedLoot,run.cachedSplit));
            retryDetails.Remove(run);
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
            retryDetails.Add(run);
            WriteLog("Could not save report details "+run.id+" "+ex.Message);
            return;
        }
        try {
            var row=journal.Find(r=>r.id==run.id);
            if(row!=null && (row.party!=run.party || row.map!=run.map || row.cause!=run.cause)) {
                row.map=run.map; row.cause=run.cause;
                row.party=run.party;
                RefreshStats();
                Invalidate();
            }
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
            WriteLog("Could not refresh report details "+run.id+" "+ex.Message);
        }
    }

    void ReadDetails(Expedition run)
    {
        try {
            string path=Path.Combine(reportFolder,run.id+".details");
            if(!File.Exists(path)) return;
            var a=File.ReadAllText(path).Split('|');
            if(a.Length!=4 && a.Length!=5) return;
            if(KnownMap(a[0])) run.map=a[0];
            int n;
            if(int.TryParse(a[1],out n) && n>=1 && n<=3) run.party=n;
            run.cause=run.result!="Died"?null:a[2]=="True"?"Brute":
                a[2] is "Waif" or "Shambler" or "Suicide" or "Dreg"?a[2]:null;
            long v;
            if(run.result=="Died" && long.TryParse(a[3],out v) && v>=0 && v<=run.value-run.pouch) run.protectedLoot=v;
            run.cachedSplit=run.protectedLoot.HasValue && a.Length==5 && a[4]=="True";
        } catch(IOException) { }
          catch(UnauthorizedAccessException) { }
    }
}
