// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

partial class Loot
{
    string raidLocation;
    Expedition detailRun;
    DateTime nextDetails,detailsUntil;
    int lastParty,party;
    string cause,lastCause;
    DateTime lastCauseAt,previewUntil;
    Expedition pendingPreview;
    static readonly byte[] shamblerMask=Convert.FromBase64String("AAAAAAgAeAMAMAwAbAIAIAgATAIAIAgADJ5To4g5MNr6J0k6YBLTJkkYRJKSJkkYRNLTJskaOLv+5pwdAAAAAAAA");
    static readonly byte[] forestLocation=Convert.FromBase64String("AAAAAAAAAAAAAAAwAAAAAABAAwAIAGAGAACIAAACABgBAAAGAIAAABIAAAjD++e9h2d5ZYObtEniYcnmj4AmSZIIGLIZJqJJkiQCgiwGi83b5h2H4Rl3DgAAAAAAAAAAAAAAAAAAAAAA");
    static bool IsForestLocation(Bitmap b)=>MatchesEndText(b,forestLocation,14,0,70,12,2,false);
    string lastMap;
    static readonly byte[] bridgeFooter=Convert.FromBase64String(
        "CAAAAAANCAIAAgAAAEACgACAGOcWM5CcOJ4hRSXlARwlSfIICUkJA0lIkgRSQlKCQBKSGIE8t7Q70Mx8zyEAIAAAAABABggACAAAAACQwQEAAgAAAAA8AA==");
    static string FooterMap(Bitmap tile,bool death){
        foreach(int x in new[]{50,64})
            if(MatchesEndText(tile,farmMask,x,0,52,10,2,!death))return Farm;
        foreach(int x in new[]{22,36})
            if(MatchesEndText(tile,bridgeFooter,x,0,70,10,2,!death))return Bridge;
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
        lastMap=null;
        lastCause=cause=null;
        pendingPreview=null;
    }

    // Result-screen 2 from the verified Duo run. The stack font has a different shape.
    static readonly byte[] duoMask=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAeAAD8AACQAwAADgAAOAAAcAAA4AAAwAAAgDkAAH8AAPwBAAAAAAAAAAAAAAA=");
    static int ReadParty(Bitmap b)
    {
        if(!MatchesEndText(b,partyIcon,260,0,15,12,2,false) ||
           !MatchesEndText(b,partyMask,0,0,106,7,2,false)) return 0;
        var points=new List<Point>();
        for(int y=0;y<18;y++) for(int x=292;x<318;x++)
            if(Ink(b,x,y)) points.Add(new Point(x,y));
        int size=Recognize(points,false,true);
        if(size<0 && MatchesEndText(b,duoMask,292,0,26,18,1,false)) return 2;
        return size>=1 && size<=3 ? size : 0;
    }

    static string ReadDeathCause(Bitmap tile)
    {
        if(tile.Size!=new Size(240,64))return null;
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

    Bitmap DetailTile(int x,int y,int width,int height)
    {
        var bitmap=new Bitmap(width,height);
        try {
            using(var g=Graphics.FromImage(bitmap)) CaptureRegion(g,x,y,width,height,true);
            return bitmap;
        } catch { bitmap.Dispose(); throw; }
    }

    void ProbeDetails()
    {
        var now=DateTime.UtcNow;
        if(!automatic.Checked || !hud.locked || !Enabled || now<nextDetails ||
           preparedDisplay.Width<=0 || preparedDisplay.Width*9!=preparedDisplay.Height*16 ||
           GetForegroundWindow()!=gameWindow) return;
        var run=detailRun;
        if(!reported || run==null || now>detailsUntil || Path.GetFileNameWithoutExtension(lastReport)!=run.id) return;
        bool death=run.result=="Died";
        nextDetails=now.AddMilliseconds(450);
        try {
            if(death && cause==null && party==0 && raidReport==null) {
                if(raidLocation==null){
                    using var location=DetailTile(1152,870,200,24);
                    string match=IsForestLocation(location)?Forest:null;
                    if(match!=null && lastMap==match)raidLocation=match;
                    lastMap=match;
                }
                using(var b=DetailTile(1152,700,240,64))
                    ObserveCause(GetForegroundWindow()==gameWindow?ReadDeathCause(b):null,now);
            }
            if(party==0) {
                using(var b=DetailTile(2058,220,318,24)) {
                    int hit=ReadParty(b);
                    if(hit>0 && hit==lastParty) party=hit;
                    lastParty=hit;
                }
            }
            if(raidLocation==null && lastParty>0) {
                using(var b=DetailTile(1680,1378,200,20)) {
                    var hit=FooterMap(b,death);
                    if(hit!=null && hit==lastMap) raidLocation=hit;
                    lastMap=hit;
                }
            }
            if(run==null || !reported || GetForegroundWindow()!=gameWindow) return;
            if(run.party==party && run.map==raidLocation && run.cause==cause) return;
            run.party=party; run.map=raidLocation; run.cause=cause;
            WriteLog("RESULT DETAILS  map="+raidLocation+" party="+party+" cause="+cause);
            SaveDetails(run);
            string tmp=lastReport+"."+Guid.NewGuid().ToString("N");
            try {
                var history=journal.FindAll(r=>r.id!=run.id);
                history.Reverse();
                using(var card=RunCard(run,history)) card.Save(tmp,System.Drawing.Imaging.ImageFormat.Png);
                File.Replace(tmp,lastReport,null);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
            if(raidReport!=null && !raidReport.IsDisposed) raidReport.ReplaceCard(LastOverlayCard());
        } catch(Exception ex) { WriteLog("RESULT DETAILS ERROR "+ex.Message); }
    }

    static long? ProtectedValue(Reading reading,Dictionary<string,int> initial,Expedition run)
    {
        if(run.result!="Died" || reading==null || (!reading.lockboxVisible && !reading.cachedBox) || reading.provisional ||
           reading.ambiguous || initial==null) return null;
        var box=reading.slots.Find(e=>e.slot==100);
        if(box==null) return reading.cachedBox ? (long?)null : 0;
        if(box.item==null || box.count<=0 || box.item.name==KeyLabel) return null;
        int original;
        initial.TryGetValue(box.item.name,out original);
        var find=run.finds.Find(f=>f.name==box.item.name);
        if(find==null) return original>=box.count ? (long?)0 : null;
        if(original>0 && find.quantity+original!=box.count) return null;
        if(find.quantity<1 || find.value%find.quantity!=0) return null;
        long value=find.value/find.quantity*Math.Min(find.quantity,box.count);
        return value>=0 && value<=run.value-run.pouch ? (long?)value : null;
    }

    void SaveDetails(Expedition run)
    {
        try {
            File.WriteAllText(Path.Combine(reportFolder,run.id+".details"),
                String.Join("|",run.map??"",run.party,run.result!="Died"?"False":run.cause=="Brute"?"True":run.cause??"False",run.protectedLoot,run.cachedSplit));
            var row=journal.Find(r=>r.id==run.id);
            if(row!=null && (row.party!=run.party || row.map!=run.map || row.cause!=run.cause)) {
                row.map=run.map; row.cause=run.cause;
                row.party=run.party;
                RefreshStats();
                Invalidate();
            }
        } catch(IOException) { WriteLog("Could not save report details"); }
          catch(UnauthorizedAccessException) { WriteLog("Could not save report details"); }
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
                a[2]=="Waif" || a[2]=="Shambler"?a[2]:null;
            long v;
            if(run.result=="Died" && long.TryParse(a[3],out v) && v>=0 && v<=run.value-run.pouch) run.protectedLoot=v;
            run.cachedSplit=run.protectedLoot.HasValue && a.Length==5 && a[4]=="True";
        } catch(IOException) { }
          catch(UnauthorizedAccessException) { }
    }
}
