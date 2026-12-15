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
    bool lastBrute,brute,lastFarm,lastWaif,waif;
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
        lastFarm=lastBrute=brute=lastWaif=waif=false;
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

    static bool ReadBrute(Bitmap b)
    {
        return ReadCause(b,bruteMask,65);
    }

    static bool ReadCause(Bitmap b,byte[] nameMask,int end)
    {
        if(!MatchesEndText(b,causeMask,0,0,110,8,2,false) ||
           !MatchesEndText(b,nameMask,0,40,35,11,2,false)) return false;
        // Longer names sharing this prefix are not the same enemy.
        for(int x=end;x<155;x+=2) for(int y=42;y<60;y+=2) if(Ink(b,x,y)) return false;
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
        bool death;
        if(reported) {
            if(run==null || now>detailsUntil || Path.GetFileNameWithoutExtension(lastReport)!=run.id) return;
            death=run.result=="Died";
        } else {
            if(!ending || raidReport==null || raidReport.detected==DialogResult.None) return;
            death=raidReport.detected==DialogResult.No;
        }
        nextDetails=now.AddMilliseconds(450);
        try {
            if(death && !brute && !waif && party==0 && raidReport==null) {
                using(var b=DetailTile(1170,700,220,64)) {
                    bool hit=ReadBrute(b);
                    if(hit && lastBrute) brute=true;
                    lastBrute=hit;
                    bool hitWaif=!hit && ReadCause(b,waifMask,53);
                    if(hitWaif && lastWaif) waif=true;
                    lastWaif=hitWaif;
                }
            }
            if(party==0) {
                using(var b=DetailTile(2058,220,318,24)) {
                    int hit=ReadParty(b);
                    if(hit>0 && hit==lastParty) party=hit;
                    lastParty=hit;
                }
            }
            if(raidLocation==null && lastParty>0) {
                using(var b=DetailTile(1728,1378,136,20)) {
                    bool hit=false;
                    // The footer shifts when the duration has a second digit.
                    foreach(int i in new[]{2,16})
                        if(MatchesEndText(b,farmMask,i,0,52,10,2,!death)) { hit=true; break; }
                    if(hit && lastFarm) raidLocation="Sarlat Farm";
                    lastFarm=hit;
                }
            }
            if(run==null || !reported || GetForegroundWindow()!=gameWindow) return;
            if(run.party==party && run.map==raidLocation && run.brute==brute && run.waif==waif) return;
            run.party=party; run.map=raidLocation; run.brute=brute; run.waif=waif;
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
                String.Join("|",run.map??"",run.party,run.result!="Died"?"False":run.waif?"Waif":run.brute.ToString(),run.protectedLoot,run.cachedSplit));
            var row=journal.Find(r=>r.id==run.id);
            if(row!=null && row.party!=run.party) {
                row.party=run.party;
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
            if(a[0]=="Sarlat Farm") run.map=a[0];
            int n;
            if(int.TryParse(a[1],out n) && n>=1 && n<=3) run.party=n;
            run.brute=run.result=="Died" && a[2]=="True";
            run.waif=run.result=="Died" && a[2]=="Waif";
            long v;
            if(run.result=="Died" && long.TryParse(a[3],out v) && v>=0 && v<=run.value-run.pouch) run.protectedLoot=v;
            run.cachedSplit=run.protectedLoot.HasValue && a.Length==5 && a[4]=="True";
        } catch(IOException) { }
          catch(UnauthorizedAccessException) { }
    }
}
