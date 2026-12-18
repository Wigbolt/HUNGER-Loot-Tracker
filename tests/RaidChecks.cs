// SPDX-License-Identifier: GPL-3.0-only
// Compiled only by RaidChecks.ps1. Do not start the live scan loop or contact GitHub.
using System;
using System.Drawing;
using System.IO;
using System.Linq;

class RaidChecks
{
    [STAThread]
    static int Main(string[] args)
    {
        if(args.Length==1 && args[0]=="--market-live")return Loot.CheckMarketLive();
        if(args.Length==2 && args[0]=="--atlas")return Loot.AtlasPreview(args[1]);
        if(args.Length==2 && args[0]=="--book")return Loot.CheckBook(args[1]);
        if(args.Length==2 && args[0]=="--layout")return Loot.CheckLayout(args[1]);
        if(args.Length==2 && args[0]=="--scaled-stacks")return Loot.CheckScaledStacks(args[1]);
        if(args.Length==2 && args[0]=="--skins")return Loot.CheckSkins(args[1]);
        if(args.Length==2 && args[0]=="--title-loot")return Loot.CheckTitleLoot(args[1]);
        if(args.Length==2 && args[0]=="--continuity")return Loot.CheckContinuity(args[1]);
        if(args.Length==2 && args[0]=="--stability")return Loot.CheckStability(args[1]);
        if(args.Length>=1 && args[0]=="--window-test")return Loot.CheckCapture();
        if(args.Length==2 && args[0]=="--welcome")return Loot.PreviewWelcome(args[1]);
        if(args.Length==2 && args[0]=="--wide-clip")return Loot.CheckWideClip(args[1]);
        if(args.Length==2 && args[0]=="--scroll-clip")return Loot.CheckScrollClip(args[1]);
        if(args.Length==2 && args[0]=="--player-clip")return Loot.CheckPlayerClip(args[1]);
        if(args.Length==1) return Loot.ScreenChecks(args[0]);
        if(args.Length==2) return Loot.Stress(int.Parse(args[0]),int.Parse(args[1]));
        Loot.CheckRaid();
        return 0;
    }
}

partial class Loot
{
    static Loot()
    {
        positionFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"position.txt");
    }

    static Entry TestItem(string name,int slot,int count)
    {
        var product=products.Find(p=>p.name==name);
        if(product==null) throw new Exception("Missing fixture "+name);
        return new Entry { item=product,slot=slot,count=count,bounds=new Rectangle(0,0,106,106) };
    }

    Bitmap testOpening;
    void CheckReading(string label,bool full,int balance,long expected,Entry[] bag,params Entry[] gear)
    {
        data=new Reading { valid=true, full=full, capacity=21, slingVisible=full, lockboxVisible=full,
            coins=new[]{balance/10000,balance/100%100,balance%100} };
        data.slots.AddRange(bag);
        data.equipped.AddRange(gear);
        Sections(data,testOpening);
        origin="AUTO";
        Display(label);
        if(start==null) SetBase();
        if(loot!=expected) throw new Exception(label+" expected "+expected+" got "+loot);
    }

    static void CheckLossFeedback()
    {
        using var app=new Loot();
        var empty=Array.Empty<Entry>();
        app.CheckReading("empty",true,0,0,empty);
        var food=TestItem("Thin Gruel",1,1);
        int cost=food.item.price;
        app.CheckReading("pickup",true,0,cost,new[]{food});
        app.ConfirmGain();
        app.CheckReading("move",true,0,cost,empty,TestItem("Thin Gruel",4,1));
        if(app.LossSource(0)!=null)throw new Exception("Move shown as loss");
        app.CheckReading("eat",true,0,0,empty);
        if(app.LossSource(cost)!="Thin Gruel" || app.LossSource(cost+1)!=null)
            throw new Exception("Incorrect consumption feedback");
        data.provisional=true;
        if(app.LossSource(cost)!=null)throw new Exception("Unconfirmed transfer shown as loss");
        data.provisional=false;
        app.ConfirmGain();
        // RC72 log, 20:47:51 and 20:48:03. E2 stayed unreadable through both drops.
        app.showGain.Checked=true;
        app.hud.StartPosition=System.Windows.Forms.FormStartPosition.Manual;
        app.hud.Location=new Point(-20000,-20000);
        app.hud.Show();
        try {
            var wood=TestItem("Hornbeam",1,2);
            var crude=TestItem("Crude Ammunition",2,11);
            var ammo=TestItem("Medium Ammunition",3,6);
            void Read(params Entry[] items) {
                app.CheckReading("drop replay",true,0,items.Length==3?257:209,items);
                data.unreadGear=1<<7;
                app.origin="AUTO";
                app.Calculate();
                if(!app.uncertain)throw new Exception("Expected partial equipment");
                app.ConfirmGain();
            }
            Read(wood,crude);
            app.gain.Stop();
            for(int i=0;i<2;i++) {
                Read(wood,crude,ammo);
                if(app.gain.lines.Count!=1 || app.gain.lines[0].Value!=48)throw new Exception("Pickup missing");
                Read(wood,crude);
                Read(wood,crude);
                if(!app.gain.Visible || app.gain.lines.Count!=1 || app.gain.lines[0].Value!=-48 ||
                    app.gain.lines[0].Key!="Medium Ammunition")throw new Exception("Expected one -48c drop despite E2");
            }
        } finally { app.gain.Stop(); app.hud.Hide(); }
        if(GainWidth(-cost,20)!=GainWidth(cost,20))throw new Exception("Loss width");
        using var bitmap=new Bitmap(300,60);
        using var g=Graphics.FromImage(bitmap);
        DrawMoney(g,-cost,true,GainWidth(-cost,standard.gains),60);
        int red=0;
        for(int x=0;x<standard.gains;x++)for(int y=0;y<60;y++)
            if(bitmap.GetPixel(x,y).ToArgb()==Color.LightSalmon.ToArgb())red++;
        if(red==0)throw new Exception("Missing minus sign");
        Console.WriteLine("PASS consumption, transfers, uncertain losses and signed HUD");
    }
    static void CheckStowedValue()
    {
        using(var app=new Loot())
        using(var blank=new Bitmap(2560,1440)) {
            var empty=new Entry[0];
            app.CheckReading("empty sling",true,0,0,empty);
            var stowed=TestItem("Rapier",101,1);
            var observed=new Reading {valid=true,capacity=21,coins=new int[3]};
            app.ObserveContainerSling(blank,observed);
            if(observed.slingVisible) throw new Exception("Invented sling on empty frame");
            observed.slingVisible=true;
            observed.slots.Add(stowed);
            data=observed;
            app.Sections(data);
            app.origin="AUTO";
            app.Display("confirmed sling while looting");
            if(app.loot!=600) throw new Exception("No sling credit before Tab");
            app.CheckReading("hidden sling",false,0,600,empty);
            app.CheckReading("confirmed with Tab",true,0,600,new[]{stowed});
            app.CheckReading("equipped from sling",false,0,600,empty,TestItem("Rapier",0,1));
            app.CheckReading("dropped",true,0,0,empty);
        }
        Console.WriteLine("PASS container sling credit, Tab, re-equip and drop");
    }

    static void CheckClockHistory()
    {
        using(var app=new Loot()) {
            Directory.CreateDirectory(app.reportFolder);
            string history=Path.Combine(app.reportFolder,"history.txt");
            string old="Run-20251201-150000-111-ab12|Died|819|0|231|False";
            File.WriteAllText(history,old+Environment.NewLine);
            app.logFile=Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Run-20261215-111111-111-ab12.txt");
            app.runStarted=DateTime.UtcNow.AddSeconds(-231);
            app.raidLocation=Bridge;
            app.autoReport=app.overlayEnabled=true;
            app.CheckReading("death test",true,0,0,new Entry[0]);
            app.ShowRaidOverlay(IntPtr.Zero,System.Windows.Forms.DialogResult.No);
            if(!app.reported || app.pendingPreview==null || app.raidReport!=null)throw new Exception("Death popup shown early");
            if(app.journal[0].result!="Died" || app.journal[0].map!=Bridge) throw new Exception("Death or map lost");
            if(app.journal[0].minutes!=-1) throw new Exception("Invented game time");
            app.ApplyGameTime(1);
            app.ApplyGameTime(2);
            var runs=ReadHistory(history);
            if(runs.Count!=2 || runs[0].Record()!=old || runs[0].minutes!=-1 ||
               runs[1].Duration!="1m" || runs[1].TimedSeconds!=60 || !File.Exists(app.lastReport))
                throw new Exception("Late game time or duplicate report");
            app.RemoveSavedRun(runs[1]);
            if(File.Exists(TimeFile(app.reportFolder,runs[1].id)) || ReadHistory(history).Count!=1)
                throw new Exception("Game time cleanup");
            app.logFile=Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Run-20261215-111222-111-ab12.txt");
            app.pendingOutcome=System.Windows.Forms.DialogResult.Yes;
            app.confirmedMinutes=18;
            app.FinishRun(System.Windows.Forms.DialogResult.Yes,DateTime.UtcNow);
            if(app.journal[0].result!="Extracted" || app.journal[0].Duration!="18m" || app.journal[0].TimedSeconds!=1080)
                throw new Exception("Extraction minutes unavailable");
        }
        Console.WriteLine("PASS late death time, extraction time, deletion and legacy records");
    }

    static void CheckAutoReport()
    {
        using(var tile=new Bitmap(DeathArea.Width,DeathArea.Height))
        using(var g=Graphics.FromImage(tile)) {
            g.Clear(Color.Black);
            g.DrawLine(Pens.Red,0,24,tile.Width,24);
            g.DrawLine(Pens.Red,0,177,tile.Width,177);
            if(IsDeathScreen(tile)) throw new Exception("Red lines alone triggered death");
        }
        using(var tile=new Bitmap(ExtractionArea.Width,ExtractionArea.Height))
        using(var g=Graphics.FromImage(tile)) {
            g.Clear(Color.Khaki);
            if(IsExtractionScreen(tile)) throw new Exception("Yellow alone triggered extraction");
        }
        if(!PickupSize(new Size(1920,1080)) || PickupSize(new Size(1920,1200)))
            throw new Exception("Unexpected pickup geometry");
        var changes=Timeline(new StringReader("2026-12-15 12:34:56.123 +01:00  AUTO  Full\n"+
            "  ADDED +2 Iron Nails (0 -> 2)\n  REMOVED -1 Bronze Key (1 -> 0)\n"+
            "  CHANGE  pouch=29c  loot=100c\n2026-12-15 12:35:12.123 +01:00  REPORT run\n  ADDED +1 Extra (0 -> 1)"));
        if(changes.Count!=3 || changes[0]!="12:34:56    +2 Iron Nails" || changes[1]!="12:34:56    -1 Bronze Key" ||
           changes[2]!="12:34:56    +29c  Coin pouch") throw new Exception("Timeline events");
        var signal=new ResultSequence();
        var now=DateTime.UtcNow;
        var death=System.Windows.Forms.DialogResult.No;
        var win=System.Windows.Forms.DialogResult.Yes;
        if(signal.Observe(win,now) || signal.Observe(win,now.AddMilliseconds(150)) ||
           signal.Observe(death,now.AddMilliseconds(300)) || signal.Observe(death,now.AddSeconds(3)) ||
           signal.Observe(death,now.AddMilliseconds(3150)) || !signal.Observe(death,now.AddMilliseconds(3300)) ||
           signal.Observe(death,now.AddMilliseconds(3450))) throw new Exception("Unstable or duplicate result");
        signal.Clear();
        if(signal.Observe(win,now) || signal.Observe(win,now.AddMilliseconds(150)) ||
           !signal.Observe(win,now.AddMilliseconds(300))) throw new Exception("Stable extraction missed");
        signal.Clear();
        for(int i=1;i<=5;i++)
            if(signal.Observe(win,now.AddSeconds(i))) throw new Exception("Repeated prompt");
        for(int i=0;i<3;i++) signal.Miss(win);
        if(signal.prompted!=System.Windows.Forms.DialogResult.None) throw new Exception("Stale outcome");
        var stats=new ExtractionStats(new[]{
            new Expedition{result="Extracted",value=200,seconds=60},
            new Expedition{result="Extracted",value=999,seconds=60,partial=true},
            new Expedition{result="Died",value=100,seconds=60},
            new Expedition{result="Extracted",value=100,seconds=120}});
        if(stats.longest!=2 || stats.streak!=1 || stats.perMinute!=100 ||
           new ExtractionStats(new Expedition[0]).perMinute!=null) throw new Exception("History metrics");
        Console.WriteLine("PASS outcome stability, streaks and weighted loot per minute");
    }

    static void CheckCycle()
    {
        CheckHubHover();
        CheckDashboardStats();
        CheckStatusSlide();
        CheckMatchEvidence();
        CheckMatchToast();
        CheckBuddyTools();
        CheckTradingPost();
        CheckLossFeedback();
        CheckBridge();
        CheckDecemberClips();
        CheckTransferClips();
        var c=new RaidCycle();
        var now=DateTime.UtcNow;
        foreach(var signal in new[]{EntrySignal.Queue,EntrySignal.Loading}) {
            if(c.Observe(signal,true,now,signal==EntrySignal.Queue?null:Farm) || c.Observe(signal,true,now.AddMilliseconds(160),signal==EntrySignal.Queue?null:Farm))
                throw new Exception("Premature raid start");
            now=now.AddSeconds(3);
        }
        if(c.Next(now)!=EntrySignal.Spawn || c.Observe(EntrySignal.Spawn,true,now,Farm))
            throw new Exception("Missing spawn confirmation");
        c.Interrupt();
        if(c.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(180),Farm) ||
           !c.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(350),Farm))
            throw new Exception("Spawn after focus interruption");
        using(var app=new Loot()) {
            app.autoStart=true;
            app.preparedDisplay=new Size(2560,1440);
            if(!app.AwaitingSpawn) throw new Exception("Fresh launch accepted hub inventory");
            app.ResetRun();
            if(app.AwaitingSpawn) throw new Exception("Manual baseline blocked");
            app.CheckReading("manual",true,0,0,new Entry[0]);
            if(app.AwaitingSpawn) throw new Exception("Live raid reset risk");
            app.reported=true;
            if(!app.AwaitingSpawn) throw new Exception("Hub sales not blocked");
            app.ResetRun();
            if(app.reported || app.start!=null || app.AwaitingSpawn || app.loot!=0)
                throw new Exception("Previous run leaked through reset");
            app.preparedDisplay=new Size(2304,1440);
            app.readyForBag=false;
            if(!app.AwaitingSpawn) throw new Exception("16:10 did not wait for spawn");
            if(!RaidOrigins(app.preparedDisplay,QueueArea).SequenceEqual(new[]{Point.Empty,new Point(0,72),new Point(0,144)}))
                throw new Exception("16:10 queue offsets");
            app.preparedDisplay=new Size(1280,1024);
            if(app.AwaitingSpawn) throw new Exception("Untested layout blocked");
            if(app.Returning(true,now) || !app.Returning(true,now.AddMilliseconds(145)) ||
               app.Returning(false,now.AddMilliseconds(300)) || app.Returning(true,now.AddSeconds(3)))
                throw new Exception("Hub confirmation");
        }
        using(var frame=new Bitmap(2560,1440)) {
            Bitmap copy=null;
            try {
                frame.SetPixel(511,330,Color.Red);
                CachePixels(frame); CopySnapshot(frame,ref copy);
                var first=copy;
                frame.SetPixel(511,330,Color.Blue);
                if(copy.GetPixel(511,330).ToArgb()!=Color.Red.ToArgb()) throw new Exception("Shared export");
                CachePixels(frame); CopySnapshot(frame,ref copy);
                if(first!=copy || copy.GetPixel(511,330).ToArgb()!=Color.Blue.ToArgb()) throw new Exception("Export refresh");
            } finally { cachedFrame=null; if(copy!=null) copy.Dispose(); }
        }
        Console.WriteLine("PASS queue, loading, stable spawn, return, independent export buffers");
    }
    static void CheckSettingsPaint()
    {
        CheckWelcome();
        using(var app=new Loot())
        using(var dialog=app.SettingsWindow()) {
            int count=0;
            var paint=typeof(PanelCheck).GetMethod("OnPaint",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            foreach(var control in dialog.Controls) {
                var check=control as PanelCheck;
                if(check==null) continue;
                count++;
                using(var image=new Bitmap(check.Width,check.Height))
                using(var g=Graphics.FromImage(image)) {
                    for(int i=0;i<6;i++) {
                        check.Checked=!check.Checked;
                        g.Clear(Color.Magenta); // Simulate a reused WinForms buffer.
                        using(var args=new System.Windows.Forms.PaintEventArgs(g,check.ClientRectangle))
                            paint.Invoke(check,new object[]{args});
                        if(image.GetPixel(check.Width-2,2).ToArgb()!=dialog.BackColor.ToArgb() ||
                           (!check.Checked && image.GetPixel(9,check.Height/2).ToArgb()!=dialog.BackColor.ToArgb()))
                            throw new Exception("Stale checkbox pixels on "+check.Text);
                    }
                }
            }
            if(count!=1 || dialog.Controls.OfType<SetupLink>().Count()!=5) throw new Exception("Missing Settings checkboxes");
        }
        Console.WriteLine("PASS Settings checkbox repaints");
    }

    static void CheckInstaller()
    {
        if(AssetHost(new Uri("http://github.com/x")) ||
           AssetHost(new Uri("https://github.com.example.com/x")) ||
           !AssetHost(new Uri("https://release-assets.githubusercontent.com/x")))
            throw new Exception("Unexpected release host handling");
        const string tag="v1.0.0-rc.140";
        const string name="HungerBuddy-1.0.0-rc.140-win-x64.zip";
        var newer=new Asset{name=name,browser_download_url="https://github.com/Wigbolt/HUNGER-Buddy/releases/download/"+tag+"/"+name};
        if(AssetUri(tag,newer).Host!="github.com")throw new Exception("Renamed repository");
        foreach(var bad in new[]{"WigboltX/HUNGER-Buddy","Wigbolt/extra/path","Wigbolt/../other"}){
            var invalid=new Asset{name=name,browser_download_url=newer.browser_download_url.Replace("Wigbolt/HUNGER-Buddy",bad)};
            try{AssetUri(tag,invalid);throw new Exception("Invalid release path");}catch(InvalidDataException){}
        }
        try{CopyBounded(Stream.Null,Stream.Null,128L*1024*1024+1,null);throw new Exception("Size limit");}
        catch(InvalidDataException){}
        using(var large=new MemoryStream()){
            using(var archive=new System.IO.Compression.ZipArchive(large,System.IO.Compression.ZipArchiveMode.Create,true)){
                using var payload=archive.CreateEntry("HungerBuddy-1.0.0-rc.140.exe").Open();
                var block=new byte[65536];
                for(int i=0;i<513;i++)payload.Write(block);
            }
            var hash="sha256:"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(large.ToArray())).ToLowerInvariant();
            VerifyPackage(large,hash,tag.Substring(1),Stream.Null);
        }
        Console.WriteLine("PASS Buddy rename, >32 MiB executable and bounded download");
        string version="1.0.0-rc.48";
        using(var zip=new MemoryStream())
        using(var result=new MemoryStream()) {
            using(var archive=new System.IO.Compression.ZipArchive(zip,System.IO.Compression.ZipArchiveMode.Create,true)) {
                archive.CreateEntry("../ignored.exe");
                using(var entry=archive.CreateEntry("LootTracker-"+version+".exe").Open()) entry.WriteByte(42);
            }
            string hash;
            using(var sha=System.Security.Cryptography.SHA256.Create())
                hash="sha256:"+BitConverter.ToString(sha.ComputeHash(zip.ToArray())).Replace("-","").ToLowerInvariant();
            foreach(var bad in new[]{null,"sha256:"+new string('0',64),hash}) {
                try {
                    VerifyPackage(zip,bad,bad==hash?"1.0.0":version,result);
                    throw new Exception("Accepted unverified or wrong release");
                } catch(InvalidDataException) {}
            }
            VerifyPackage(zip,hash,version,result);
            if(result.Length!=1 || result.ToArray()[0]!=42) throw new Exception("Unexpected extracted data");
        }
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"swap-test.txt");
        File.WriteAllText(path,"original");
        File.WriteAllText(path+".new","update");
        try {
            ReplaceAndStart(path,path+".new",delegate(string installed) {
                if(File.ReadAllText(installed)!="update") throw new Exception("Replacement failed");
                throw new InvalidOperationException("Simulated startup failure");
            });
        } catch(InvalidOperationException) {}
        if(File.ReadAllText(path)!="original") throw new Exception("Rollback failed");
        Console.WriteLine("PASS update hosts, ZIP hash, exact entry and rollback");
    }

    static void CheckCoinStacks()
    {
        using(var tile=new Bitmap(106,106))
        using(var app=new Loot()) {
            var empty=new Entry[0];
            app.CheckReading("initial gold",true,10000,0,empty);
            string[] names={"Gold Coin","Silver Coin","Copper Coin"};
            int[] values={10000,100,1};
            long sum=0;
            for(int i=0;i<names.Length;i++) {
                var product=TestItem(names[i],1,1).item;
                using(var g=Graphics.FromImage(tile)) g.Clear(i==0?Color.Goldenrod:i==1?Color.Silver:Color.Peru);
                foreach(var descriptor in product.variants) {
                    var found=Identify(tile,0,0,descriptor,container:true);
                    if(found==null || found.name!=names[i]) throw new Exception("Unrecognized "+names[i]);
                }
                var tag=new TagPrice { product=product,qty=i+1 };
                app.WatchLast(tag);
                if(app.watched!=null || tag.price!=values[i]*(i+1)) throw new Exception("Coin preview or price error");
                sum+=tag.price;
            }
            if(sum!=10203) throw new Exception("Unexpected mixed coin value");
            app.CheckReading("pouch only",false,20203,10203,empty);
            app.CheckReading("pouch repeat",true,20203,10203,empty);
            var gold=TestItem("Gold Coin",1,1).item;
            using(var g=Graphics.FromImage(tile)) g.Clear(Color.Gray);
            if(Identify(tile,0,0,gold.variants[0],container:true)!=null) throw new Exception("Grey tile identified as gold");
        }
        Console.WriteLine("PASS container coin values, template matching and pouch-only pickup");
    }

    static void CheckTransfers()
    {
        using(var app=new Loot()) {
            var empty=new Entry[0];
            app.CheckReading("empty",true,0,0,empty);
            var pin=TestItem("Polished Firing Pin",1,1);
            app.CheckReading("pickup",true,0,584,new[]{pin});
            app.ConfirmGain();
            for(int i=0;i<2;i++) {
                app.CheckReading("occupied but unreadable",true,0,584,new[]{new Entry { slot=100,count=1 }});
                if(!data.provisional || !app.hud.pendingBox) throw new Exception("Inferred transfer not flagged");
            }
            app.CheckReading("hidden",false,0,584,empty);
            if(!data.provisional) throw new Exception("Unverified transfer lost its flag");
            app.CheckReading("verified",true,0,584,new[]{TestItem(pin.item.name,100,1)});
            if(data.provisional || app.hud.pendingBox) throw new Exception("Transfer still provisional");
            var before=data;
            var during=new Reading { full=true,lockboxVisible=true,slots={new Entry{slot=100},new Entry{slot=2}} };
            if(!app.RetryTransfer(before,during) || app.RetryTransfer(before,during))
                throw new Exception("Lockbox retry did not expire");
            app.CheckReading("withdrawal",true,0,584,new[]{pin});
            if(app.confirmedLoot!=584 || app.loot!=app.confirmedLoot) throw new Exception("Duplicate credit");
            app.CheckReading("empty again",true,0,0,empty);
            app.CheckReading("two candidates",true,0,704,new[]{pin,TestItem("Delicate Chain",2,1)});
            app.CheckReading("ambiguous",true,0,0,new[]{new Entry{slot=100,count=1}});
            if(data.slots[0].item!=null) throw new Exception("Ambiguous transfer guessed");
            var tongs=TestItem("Journeyman Tongs",3,1);
            var belt=new Reading { slots={TestItem("Leather Armour Plate",4,2)},equipped={tongs} };
            var swap=new Reading { slots={TestItem(tongs.item.name,5,1)} };
            if(!app.RetryTransfer(belt,swap) || app.RetryTransfer(belt,swap))
                throw new Exception("Toolbelt retry did not expire");
        }
        Console.WriteLine("PASS single lockbox transfer, withdrawal, ambiguous loss and toolbelt exchange");
    }

    static void CheckPurse()
    {
        using(var app=new Loot())
        using(var frame=new Bitmap(2560,1440)) {
            var empty=new Entry[0];
            app.CheckReading("empty",true,0,0,empty);
            var prior=new Reading { valid=true,capacity=5,full=true };
            var bag=TestItem("Grubber's Purse",7,1);
            bag.bounds=GearBounds(false,7);
            var current=new Reading { valid=true,capacity=12,coins=new[]{0,0,0},equipped={bag} };
            app.acceptedCapacity=5;
            if(BagExpansion(prior,current,frame)!=null) throw new Exception("Missing capacity badge accepted");
            foreach(var p in glyphs[7]) frame.SetPixel(bag.bounds.X+86+p.X,bag.bounds.Y+81+p.Y,Color.White);
            string proof=BagExpansion(prior,current,frame);
            if(proof==null || app.Accept(current,proof)) throw new Exception("First capacity check");
            current.capacity=11;
            if(app.Accept(current,BagExpansion(prior,current,frame))) throw new Exception("Partial row accepted");
            current.capacity=12;
            if(app.Accept(current,proof) || !app.Accept(current,proof) || app.acceptedCapacity!=12)
                throw new Exception("Repeated expansion not verified");
            if(app.Accept(new Reading {valid=true,capacity=5},null)) throw new Exception("Container shrink accepted");
            // An Epic Key tooltip hid the remainder of a 21-slot grid and both lower sections.
            app.acceptedCapacity=21;
            var masked=new Reading { valid=true,full=true,capacity=8,coins=new[]{0,5,70} };
            for(int i=0;i<8;i++) masked.slots.Add(new Entry { slot=i+1,count=1 });
            for(int i=0;i<4;i++) if(app.Accept(masked) || app.acceptedCapacity!=21)
                throw new Exception("Tooltip truncated the full inventory");
            masked.lockboxVisible=true;
            if(app.Accept(masked)) throw new Exception("First visible shrink accepted");
            masked.lockboxVisible=false;
            if(app.Accept(masked)) throw new Exception("Covered frame confirmed a shrink");
            masked.slingVisible=true;
            if(app.Accept(masked) || !app.Accept(masked) || app.acceptedCapacity!=8)
                throw new Exception("Confirmed inventory shrink blocked");
            app.CheckReading("equipped during loot",false,0,938,empty,bag);
            app.CheckReading("still equipped",true,0,938,empty,bag);
            var box=TestItem(bag.item.name,100,1);
            app.CheckReading("stored",true,0,938,new[]{box});
            app.CheckReading("stored plus coins",false,12,950,empty);
            app.CheckReading("re-equipped with hidden lockbox",false,12,950,empty,bag);
            if(!data.ambiguous) throw new Exception("Hidden box transfer not flagged");
        }
        Console.WriteLine("PASS verified bag expansion, lockbox and re-equip without duplicate credit");
    }

    static void CheckBagSwap()
    {
        using(var app=new Loot()) {
            var handle=TestItem("Polished Handle",12,1);
            var prior=new Reading { slots={handle} };
            var unreadable=new Reading { slots={new Entry { slot=12, count=1 }} };
            for(int i=0;i<6;i++) {
                unreadable.slots[0].count=i%2==0?1:-1;
                if(!app.RetryBagIcon(prior,unreadable)) throw new Exception("Short icon loss accepted");
            }
            if(app.RetryBagIcon(prior,unreadable) || app.RetryBagIcon(prior,new Reading()) ||
               app.RetryBagIcon(prior,new Reading { slots={TestItem("Bronze Key",12,1)} }))
                throw new Exception("Persistent loss or real swap held");
            unreadable.coins[2]=10;
            if(app.RetryBagIcon(prior,unreadable)) throw new Exception("Pouch update delayed");

            var chain=TestItem("Delicate Chain",11,1);
            var box=TestItem("Ebony",100,1);
            app.CheckReading("occupied lockbox",true,0,0,new[]{box});
            app.CheckReading("before drop",true,0,287,new[]{chain,handle,box});
            var moved=TestItem("Polished Handle",11,1);
            app.CheckReading("compacted",false,0,167,new[]{moved});
            app.CheckReading("replacement",false,0,627,new[]{moved,TestItem("Bronze Key",12,1)});
            app.CheckReading("stack",true,0,1087,new[]{moved,TestItem("Bronze Key",12,2),box});
            app.CheckReading("direct swap",true,0,1040,new[]{chain,TestItem("Bronze Key",12,2),box});
        }
        using(var app=new Loot()) {
            app.CheckReading("empty lockbox",true,0,0,new Entry[0]);
            app.CheckReading("chain",true,0,120,new[]{TestItem("Delicate Chain",1,1)});
            var replacement=new[]{TestItem("Bronze Key",1,1)};
            app.CheckReading("hidden lockbox",false,0,580,replacement);
            if(!data.provisional || !app.uncertain) throw new Exception("Unconfirmed transfer treated as certain");
            app.CheckReading("drop confirmed",true,0,460,replacement);
        }
        Console.WriteLine("PASS temporary icon loss, drop, compaction, replacement and stack");
    }

    static void CheckPickups()
    {
        var preview=new PickupPreview();
        var now=DateTime.UtcNow;
        preview.Observe(29,now);
        if(preview.Pending!=0) throw new Exception("Single observation credited");
        preview.Observe(29,now.AddMilliseconds(145));
        preview.Observe(29,now.AddMilliseconds(650));
        preview.Observe(200,now.AddSeconds(1));
        preview.Observe(200,now.AddSeconds(1.2));
        if(preview.Pending!=229) throw new Exception("Mixed or repeated notification");
        preview.Pouch(229,now.AddSeconds(2));
        preview.Observe(29,now.AddSeconds(3));
        preview.Observe(29,now.AddSeconds(3.2));
        if(preview.Pending!=0) throw new Exception("Duplicate credit after pouch update");
        preview.Observe(10000,now.AddSeconds(10));
        preview.Observe(10000,now.AddSeconds(10.2));
        if(preview.Pending!=10000) throw new Exception("Missing gold pickup");
        preview.Pouch(0,now.AddSeconds(11));
        if(preview.Pending!=0) throw new Exception("Unchanged pouch did not clear estimate");

        var item=TestItem("Longboy",1,1).item;
        var other=TestItem("Volcan",1,1).item;
        using(var tile=new Bitmap(218,106)) {
            var sample=new float[400];
            double norm=0;
            for(int i=0;i<400;i++) {
                sample[i]=.7f*item.variants[0][i]+.3f*other.variants[0][i];
                norm+=sample[i]*sample[i];
            }
            for(int i=0;i<400;i++) sample[i]/=(float)Math.Sqrt(norm);
            if(Identify(tile,0,0,sample,wide:true)!=null ||
               Identify(tile,0,0,sample,wide:true,container:true)!=item ||
               Identify(tile,0,0,other.variants[0],wide:true,container:true)==item)
                throw new Exception("Wide container confirmation failed");
        }
        Console.WriteLine("PASS provisional pickups, pouch reconciliation and wide container confirmation");
    }

    public static void CheckRaid()
    {
        Init();
        CheckCatalogRules();
        CheckContainerCraft();
        CheckInstaller();
        CheckCoinStacks();
        CheckPickups();
        CheckWidePairs();
        CheckContainerMemory();
        CheckBagSwap();
        CheckPurse();
        CheckStowedValue();
        CheckTransfers();
        CheckAutoReport();
        CheckMinuteReading();
        CheckClockHistory();
        CheckCycle();
        CheckReportDetails();
        CheckPartyHistory();
        CheckSettingsPaint();
        CheckDiagnostics();
        CheckDiagnosticReplay();
        CheckHoverQuantity();
        var ring=new int[256];
        if(LoadingIris(ring)) throw new Exception("Flat tile matched loading eye");
        for(int k=0;k<256;k++) {
            int dx=k%16-8,dy=k/16-8,d=dx*dx+dy*dy;
            ring[k]=d>=9 && d<=20 ? (dy>0?60:180) : 24;
        }
        if(!LoadingIris(ring)) throw new Exception("Dimmed loading eye missed");
        ring[136]=150;
        if(LoadingIris(ring)) throw new Exception("Solid center matched loading eye");
        using(var app=new Loot())
        using(var frame=new Bitmap(2560,1440)) {
            frame.SetPixel(2559,1439,Color.Coral);
            CachePixels(frame);
            if(cachedFrame!=frame || Pixel(frame,2559,1439)!=Color.Coral.ToArgb())
                throw new Exception("Frame cache mismatch");
            cachedFrame=null;
            app.liveFrame=frame;
            var region=new Rectangle(216,398,106,106);
            app.Diagnose(region,"marked","manual",true);
            if(app.savedIssues.Count!=0) throw new Exception("Unexpected diagnostic");
            app.captureIssues.Checked=true;
            app.Diagnose(region,"marked","manual",true);
            if(app.savedIssues.Count!=1 || Directory.GetFiles(app.IssueFolder,"*.png").Length!=1)
                throw new Exception("Missing crop");
            app.liveFrame=null;
        }
        var plates=TestItem("Ceramic Armour Plate",1,3);
        var tongs=TestItem("Machinist Tongs",3,1);
        var heal=TestItem("Basic Ampoule",2,5);
        var empty=new Entry[0];
        var prior=new Reading();
        prior.slots.Add(plates);
        prior.slots.Add(heal);
        var current=new Reading();
        current.slots.Add(TestItem(plates.item.name,1,1));
        if(SuspiciousStackDrop(prior,current)) throw new Exception("Single use should stay immediate");
        current.slots.Add(TestItem(heal.item.name,2,1));
        if(!SuspiciousStackDrop(prior,current)) throw new Exception("Missed double quantity drop");
        prior.slots.Add(TestItem("Iron Nails",3,12));
        current.slots.Clear();
        current.slots.Add(TestItem("Iron Nails",3,2));
        if(!SuspiciousStackDrop(prior,current)) throw new Exception("Missed leading digit loss");
        var key=TestItem("Bronze Key",1,1);
        var extra=TestItem("Journeyman Tongs",2,1);
        using(var heading=new Bitmap(2560,1440)) {
            for(int y=0;y<ledgerHeading.Length;y++)
                for(int x=0;x<ledgerHeading[y].Length;x++)
                    if(ledgerHeading[y][x]=='#')
                        for(int i=0;i<4;i++) heading.SetPixel(460+2*x+i%2,466+2*y+i/2,Color.White);
            using(var app=new Loot()) {
                app.CheckReading("empty",true,0,0,empty);
                app.CheckReading("picked up key",false,0,460,new[]{key});
                app.testOpening=heading;
                app.CheckReading("ledger plus tongs",false,0,477,new[]{extra});
                app.testOpening=null;
                app.CheckReading("repeat after unlock",false,0,477,new[]{extra});
                app.CheckReading("confirmed",true,0,477,new[]{extra});
            }
            using(var app=new Loot()) {
                app.CheckReading("start",true,0,0,empty);
                app.CheckReading("picked up key",false,0,460,new[]{key});
                using(var g=Graphics.FromImage(heading)) g.Clear(Color.Black);
                app.testOpening=heading;
                app.CheckReading("other container",false,0,460,empty);
                if(!data.provisional) throw new Exception("Lost possible key transfer");
                app.CheckReading("confirmed lockbox",true,0,460,new[]{TestItem("Bronze Key",100,1)});
            }
        }
        using(var app=new Loot()) {
            app.CheckReading("start",true,99,0,new[]{plates},tongs,heal);
            for(int i=0;i<3;i++) {
                app.CheckReading("swap",false,99,0,new[]{TestItem(tongs.item.name,1,1)},TestItem(plates.item.name,3,3),heal);
                app.CheckReading("swap back",false,99,0,new[]{plates},tongs,heal);
            }
            app.CheckReading("consumed and moved",false,99,0,empty,TestItem(plates.item.name,3,2),TestItem(heal.item.name,2,4));
            app.CheckReading("rollover",true,125,26,new[]{plates},tongs,heal);
            app.CheckReading("split stack",true,125,26+plates.item.price,new[]{plates},TestItem(plates.item.name,3,1),heal);
            app.CheckReading("repeat",true,125,26+plates.item.price,new[]{plates},TestItem(plates.item.name,3,1),heal);
        }
        using(var app=new Loot()) {
            app.CheckReading("one item",true,0,0,new[]{TestItem(tongs.item.name,1,1)});
            app.CheckReading("move to belt",false,0,0,empty,tongs);
            if(data.provisional) throw new Exception("Equipped item also reserved for lockbox");
        }
        using(var app=new Loot()) {
            var stored=TestItem("Dagger",101,1);
            var equipped=TestItem("Dagger",0,1);
            app.CheckReading("stowed",true,0,0,new[]{stored});
            app.CheckReading("equip",false,0,0,empty,equipped);
            app.CheckReading("confirmed second copy",true,0,stored.item.price,new[]{stored},equipped);
        }
        using(var app=new Loot()) {
            app.CheckReading("partial start",true,0,0,new[]{plates,TestItem(plates.item.name,2,-1)});
            app.CheckReading("recovered",true,0,0,new[]{plates,TestItem(plates.item.name,2,2)});
            app.CheckReading("new unit",true,0,plates.item.price,new[]{plates,TestItem(plates.item.name,2,3)});
        }
        Console.WriteLine("PASS gear, swaps, consumption, split stacks, rollovers and partial starts");
    }
}
