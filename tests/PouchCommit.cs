// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Run via Test-PouchCommit.ps1 in the offline test copy only.
using System;
using System.Drawing;
using System.IO;
using System.Linq;

class PouchCommitChecks {
    [STAThread] static void Main(){
        FixtureInput.GuardBenchmark();
        Loot.PouchCommit();
    }
}

partial class Loot {
    Bitmap trialScreen;
    IntPtr trialWindow;
    UInt128 trialLabels;
    bool trialHover,trialMask;
    string trialMode;
    int trialReads,trialChecks=0,trialGains=0;
    Reading lastTrialRead;
    void TrialWindow(PanelResult ready){
        if(ready==null || ready.Reading==lastTrialRead)throw new Exception("No fresh read "+trialMode);
        lastTrialRead=ready.Reading;
        if(ready.FromPouch!=(trialMode=="hidden"))throw new Exception("Wrong worker anchor "+trialMode);
        if(trialMode=="unknown" && !lastTrialRead.slots.Exists(e=>e.item==null))throw new Exception("Expected unknown");
        trialReads++;
        if(trialMode=="focus")trialWindow=2;
        if(trialMode=="raid")generation++;
    }
    void TrialCopy(Graphics g,int x,int y,int u,int v,Size size){
        var box=new Rectangle(x,y,size.Width,size.Height);
        var dest=new Rectangle(u,v,size.Width,size.Height);
        if(trialMask && size.Width<120 && box.IntersectsWith(new Rectangle(1098,674,36,36)))g.FillRectangle(Brushes.Black,dest);
        else g.DrawImage(trialScreen,dest,box,GraphicsUnit.Pixel);
    }
    public static void PouchCommit(){
        if(positionFile!=Path.Combine(AppContext.BaseDirectory,"position.txt"))throw new Exception("RaidChecks only");
        Init();

        using var frame=new Bitmap(2560,1440);
        void Draw(bool pickup,bool labels){
            using(var g=Graphics.FromImage(frame)){
                g.Clear(Color.Black);
                DrawPanelAnchor(g,1098,674,2);
                for(int i=0;i<15;i++){
                    var b=GearBounds(false,i);
                    g.DrawRectangle(Pens.White,b.X,b.Y,b.Width-1,b.Height-1);
                }
                int left=1299;
                foreach(var c in new[]{Color.FromArgb(188,163,108),Color.FromArgb(182,175,167),Color.FromArgb(147,119,100)}){
                    using var brush=new SolidBrush(c);
                    g.FillRectangle(brush,left,124,31,31);
                    left+=107;
                }
                using var reader=new BinaryReader(Resource("finds"));
                for(int i=0;i<5;i++){
                    int x=1116+112*i;
                    if(i==0 || i==1 && pickup){
                        reader.BaseStream.Position=findOffsets.Value[i==0?"Flour":"Bronze Key"];
                        using var bytes=new MemoryStream(reader.ReadBytes(reader.ReadInt32()));
                        using var icon=new Bitmap(bytes);
                        g.DrawImage(icon,x,731,106,106);
                        g.FillRectangle(Brushes.Black,x+74,808,26,23);
                        if(i==0 && labels)InventoryLayer.Example(g,0,0,new Rectangle(x,731,106,106),30,true);
                    }
                    g.DrawRectangle(Pens.White,x,731,105,105);
                }
            }
            for(int i=0;i<400;i++)if((slingHeader[i>>3]&(1<<(i&7)))!=0)
                frame.SetPixel(1098+i%20*2,907+i/20*2,Color.White);
            for(int i=0;i<3;i++)foreach(var p in glyphs[100])frame.SetPixel(1350+i*107+p.X,126+p.Y,Color.White);
            for(int i=0;i<(pickup?2:1);i++)foreach(var p in glyphs[3])frame.SetPixel(1202+i*112+p.X,812+p.Y,Color.White);
        }
        var key=TestItem("Bronze Key",2,3).item;
        int failures=0;
        using var worker=new Scanner();
        using var capture=CreateCapture();
        foreach(string mode in new[]{"clear","return","price","hover","hidden","lockbox","press","limited","close","focus","raid","loss","false-grid","capacity","masked","unknown","coins","same-art","recipes","stale","one","clock","focus2","raid2","change2","repeat","recovered2"}){
            using var app=new Loot();
            app.showGain.Checked=app.overlayEnabled=false;
            app.scanner=worker;
            app.liveFrame=capture;
            app.trialScreen=frame;
            app.preparedDisplay=frame.Size;
            data=null;
            bool price=mode=="price",box=mode=="lockbox";
            if(box)app.CheckReading("box",true,0,0,[TestItem("Flour",1,3),TestItem("White Pearl",100,1)]);
            Draw(false,false);
            for(int i=0;i<2;i++)app.Live(frame,worker.Read(frame,false,0).GetAwaiter().GetResult());
            if(app.KnownBagCapacity!=5 || app.loot!=0 || !app.pouchKnown || data.slots[0].item?.name!="Flour" ||
               data.slots[0].count!=3)throw new Exception($"Baseline {mode}");
            app.trialGains=0; // Exclude the full inventory -> container baseline (cached lockbox).
            if(mode=="limited"){app.pickupChecks=2;app.pickupWindowEnd=300;}
            int shown=0,confirmed=0,ms=0;
            app.trialLabels=price?1u:0u;
            bool blocked=mode is "hover" or "focus" or "raid" or "loss" or "false-grid" or "capacity" or "masked" or "unknown" or "coins" or "same-art" or "recipes" or "stale";
            var recipe=TestItem("Gunsmith Recipe - Longboy",2,1);
            var family=sharedArt[recipe.item];
            if(mode=="stale")app.RememberTitleLoot(new Entry{slot=-1,count=1,item=recipe.item,
                bounds=new Rectangle(1228,731,106,106)},false);
            for(int tick=1;tick<=3;tick++){
                Draw(true,price);
                app.trialMode=tick==1?mode:mode=="focus2"?"focus":mode=="raid2"?"raid":"";
                if(mode=="change2" && tick==2){
                    using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,1302,808,26,23);
                    foreach(var p in glyphs[2])frame.SetPixel(1314+p.X,812+p.Y,Color.White);
                }
                app.trialMask=tick==1 && mode!="clear" || mode=="recovered2" && tick==2;
                app.trialHover=tick==1 && mode=="hover";
                if(app.trialHover)app.hover.Bounds=new Rectangle(1228,740,80,40);
                if(tick==1 && mode is "same-art" or "recipes"){
                    using var reader=new BinaryReader(Resource("finds"));
                    for(int i=1;i<=(mode=="same-art"?1:2);i++){
                        int x=1116+i*112;
                        reader.BaseStream.Position=findOffsets.Value[recipe.item.name];
                        using var bytes=new MemoryStream(reader.ReadBytes(reader.ReadInt32()));
                        using var icon=new Bitmap(bytes);
                        using(var g=Graphics.FromImage(frame)){
                            g.DrawImage(icon,x,731,106,106);
                            g.DrawRectangle(Pens.White,x,731,105,105);
                        }
                        if(TitleFamily(frame,x,731)!=family)throw new Exception("Recipe art");
                    }
                    if(mode=="recipes")app.RememberTitleLoot(new Entry{slot=-1,count=1,item=recipe.item,bounds=new Rectangle(1228,731,106,106)},false);
                }
                if(tick==1)using(var g=Graphics.FromImage(frame)){
                    if(mode=="coins")g.FillRectangle(Brushes.Black,1345,124,47,29);
                    if(mode=="clock")g.FillRectangle(Brushes.DimGray,TimeArea);
                    if(mode=="loss")g.FillRectangle(Brushes.Black,1117,732,104,104);
                    if(mode=="hidden")g.FillRectangle(Brushes.Black,1098,674,36,36);
                    if(mode=="false-grid")g.FillRectangle(Brushes.Black,1098,907,40,40);
                    if(mode=="capacity")g.DrawRectangle(Pens.White,1676,731,105,105);
                    if(mode=="masked")g.FillRectangle(Brushes.Black,1116,731,106,4);
                    if(mode=="unknown")for(int i=0;i<8;i++)g.FillRectangle(Brushes.White,1366+i*7,756,3,44);
                }
                if(mode=="clock" && tick==1){
                    using var tile=frame.Clone(TimeArea,frame.PixelFormat);
                    if(ReadMinutes(tile,true)>=0 || ReadMinutes(tile,false)>=0)throw new Exception("Clock visible");
                }
                var prior=app.previous;
                var suspect=app.suspect;
                System.Threading.SynchronizationContext.SetSynchronizationContext(null);
                app.TickLive().GetAwaiter().GetResult();
                if(app.hoverReason=="scan-error" || app.trialReads!=tick)throw new Exception($"Tick {mode} {tick} {app.status.Text}");
                if(tick==1 && (app.panelMode!=(mode=="clear"?"grid":"pouch")))throw new Exception("Probe "+mode);
                if(box && (!data.cachedBox || data.slots.Count(e=>e.slot==100 && e.item?.name=="White Pearl")!=1))
                    throw new Exception("Lost or duplicated hidden box");
                if(tick==1 && app.trialGains!=0)throw new Exception("Confirmed a single scan");
                if(tick==2 && mode is "focus2" or "raid2" or "change2"){
                    if(mode=="change2" && app.lastTrialRead.slots[1].count!=2)throw new Exception("Second count");
                    app.EndContainer();
                    break;
                }
                if(app.hud.value!=app.loot)throw new Exception("Stale HUD");
                if(app.loot==3*key.price && shown==0)shown=tick;
                if(app.confirmedLoot==3*key.price && confirmed==0)confirmed=tick;
                if(app.loot!=(shown>0?3*key.price:0) || app.confirmedLoot!=(confirmed>0?3*key.price:0) ||
                   tick==1 && (confirmed>0 || blocked && shown>0))throw new Exception("Unsafe "+mode);
                if(mode=="one" && tick==1){app.EndContainer();break;}
                if(mode=="close" && tick==2){app.EndContainer();break;}
                if(confirmed>0){if(mode=="repeat")continue;break;}
                app.AdvancePickup(mode=="press" && tick==1,false,suspect,prior,ms);
                ms+=app.pulse.Interval;
            }
            int expected=blocked?2:1;
            bool interrupted=mode is "one" or "focus2" or "raid2" or "change2";
            bool ok=interrupted ? app.trialGains==0 && app.confirmedLoot==0 :
                shown==expected && confirmed==shown+1 && app.trialGains==1 && !app.hud.pending;
            if(mode is "clear" or "hidden" or "focus" or "raid")ok&=app.trialChecks==0;
            if(!interrupted && !blocked)ok&=ms==(mode=="limited"?65:25);
            if(mode=="recovered2")ok&=app.trialChecks==2;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} {mode} display={shown} commit={confirmed} scans={app.trialReads} nominal={ms}ms pending={app.hud.pending} committed={app.confirmedLoot}c checks={app.trialChecks} gains={app.trialGains}");
            if(!ok)failures++;
            app.scanner=null;
            app.liveFrame=null;
        }
        Environment.ExitCode=failures>0?1:0;
    }
}
