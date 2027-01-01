// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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
        if(args is ["--hand-in",var framesDir]){Loot.CheckHandIn(framesDir);return 0;}
        if(args is ["--quest-hover-replay",var raidDir]){Loot.CheckQuestHoverReplay(raidDir);return 0;}
        if(args is ["--inventory-hover",var invDir]){Loot.CheckInventoryHover(invDir);return 0;}
        if(args is ["--quest-focus",var tmp]){Loot.CheckQuestFocus(tmp);return 0;}
        if(args is ["--quest-flicker",var samples]){Loot.CheckQuestFlicker(samples);return 0;}
        if(args is ["--quest-map",var dirMap]){Loot.CheckMaps(dirMap);return 0;}
        if(args is ["--quest-toast",..]){Loot.CheckQuestToast(args[1..]);return 0;}
        if(args is ["--daily-catalog",var pages]){Loot.CheckDailyCatalog(pages);return 0;}
        if(args is ["--journal",var frames]){Loot.CheckJournal(frames);return 0;}
        if(args is ["--quest-hints",var dest]){Loot.CheckQuestHints(dest);return 0;}
        if(args is ["--quests",var folder]){Loot.CheckQuests(folder);return 0;}
        if(args is ["--storage-review"]){Loot.CheckStorageReview();return 0;}
        if(args is ["--character-profiles"]){Loot.CheckCharacterProfiles();return 0;}
        if(args is ["--character-profile-relay",var operation,var hero])return Loot.RelayCharacterRestart(operation,hero);
        if(args.Length==4 && args[0]=="--switch-character")return Loot.CheckRestartedCharacter(args);
        if(args.Length==1 && args[0]=="--raid-persistence")return Loot.RaidPersistenceChecks.Main();
        if(args.Length==1 && args[0]=="--price-cycles"){Loot.CheckInventoryPriceCycles();return 0;}
        if(args.Length==2 && args[0]=="--recipe-frames")return Loot.CheckUnresolvedSlots(args[1]);
        if(args.Length==1 && args[0]=="--scan-window"){SlideStartup.Main(["repeat","--expect-warm"]);return 0;}
        if(args.Length==2 && args[0]=="--native-anchors"){Loot.CheckNativeAnchors(args[1]);return 0;}
        if(args.Length==2 && args[0] is "--false-grid" or "--grid-hud"){
            string scenery=Path.Combine(args[1],"a-019.bmp"),loot=Path.Combine(args[1],"a-049.bmp");
            if(args[0]=="--false-grid")Loot.CheckFalseGrid(scenery,loot);
            else Loot.CheckGridHud(scenery,loot);
            return 0;
        }
        if(args.Length==1 && args[0]=="--raid-fixtures"){
            Loot.CheckRaidFixtures();
            Loot.CheckPouchRecipe();
            Loot.CheckGridFallback();
            Loot.CheckRaidTransitions();
            Console.WriteLine("PASS panel interruptions, named arrivals and repeated result signals");
            return 0;
        }
        if(args is ["--writer-checks"]){Loot.CheckWriters();return 0;}
        if(args.Length==1 && args[0]=="--storage-atomic")return Loot.CheckStorageAtomicity();
        if(args.Length==1 && args[0]=="--setup-startup"){Loot.CheckPreferenceStartup();return 0;}
        if(args is ["--weapon-review",var fullPage,var hoverCrop]){Loot.CheckWeaponReview(fullPage,hoverCrop);return 0;}
        if(args is ["--storage-grid",var framePath])return Loot.CheckStorageGrid(framePath);
        if(args.Length==2 && args[0]=="--storage-native")return Loot.CheckNativeStorage(args[1]);
        if(args.Length is 3 or 4 && args[0]=="--storage-page")
            return Loot.CheckStoragePage(args[1],args[2],args.Length==4?int.Parse(args[3]):null);
        if(args.Length is 2 or 3 && args[0]=="--storage-boundary")return Loot.CheckStorageBoundary(args[1..]);
        if(args.Length==1 && args[0]=="--market-cache")return Loot.CheckCachedOrders();
        if(args.Length==1 && args[0]=="--trader-reload")return Loot.CheckTraderReload();
        if(args.Length is 1 or 2 && args[0]=="--trader-schedule")return Loot.TraderReadScheduleChecks.Run(args);
        if(args.Length is 1 or 2 && args[0]=="--spawn-fades")return Loot.CheckSpawnFades(args.ElementAtOrDefault(1));
        if(args.Length==1 && args[0]=="--community-offline"){Loot.CheckCommunityOffline();return 0;}
        if(args.Length is 1 or 2 && args[0]=="--shop-offers"){
            try{Loot.CheckShopOffers(args.ElementAtOrDefault(1));return 0;}
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
        if(args.Length==1 && args[0]=="--trader-offline"){Loot.CheckTraderOffline();return 0;}
        if(args.Length==3 && args[0]=="--trader-tall")return Loot.CheckTallTraders(args[1],args[2]);
        if(args.Length==2 && args[0]=="--community")return Loot.CheckCommunityClient(args[1]);
        if(args.Length==1 && args[0]=="--trader-buy")return Loot.CheckTraderBuy();
        if(args.Length==1 && args[0]=="--trader-selection")return Loot.CheckTraderSelection();
        if(args.Length==4 && args[0]=="--trader-history")return Loot.CheckTraderHistory(args[1],args[2],args[3]);
        if(args.Length is 3 or 4 && args[0]=="--traders")return Loot.CheckTraders(args[1],args[2],args.Length==4?args[3]:null);
        if(args.Length==1 && args[0]=="--stash-clicks"){Loot.CheckClicks();return 0;}
        if(args.Length==2 && args[0]=="--hover-cost")return Loot.HoverCost(args[1]);
        if(args.Length is 1 or 2 && args[0]=="--storage-tabs")return Loot.StorageTabChecks(args.Length==2?args[1]:null);
        if(args.Length==2 && args[0]=="--stash-feedback")return Loot.CheckScanFeedback(args[1]);
        if((args.Length==1 && args[0] is "--probe-bench" or "--inventory-bench") ||
           (args.Length==2 && int.TryParse(args[0],out _)))FixtureInput.GuardBenchmark();
        if(args.Length==2 && args[0]=="--raid-hud")return Loot.CheckRaidHud(args[1]);
        if(args.Length==1 && args[0]=="--hud-drag"){Loot.DragChecks();return 0;}
        if(args.Length==1 && args[0]=="--loot-details"){Loot.DetailsChecks();return 0;}
        if(args.Length==1 && args[0]=="--report-bench"){Loot.ProfileReport();return 0;}
        if(args.Length==1 && args[0]=="--probe-bench")return Loot.ProbeBench();
        if(args.Length==1 && args[0]=="--inventory-bench")return Loot.InventoryBench();
        if(args.Length==1 && args[0]=="--bench-controls")return Loot.CheckControls();
        if(args.Length==1 && args[0]=="--queue-replay")return Loot.ReplayQueue();
        if(args.Length==2 && args[0]=="--empty-hover")return Loot.CheckEmptyHover(args[1]);
        if(args.Length==1 && args[0]=="--connector")return Loot.ConnectorChecks();
        if(args.Length==1 && args[0]=="--paint-check")return Loot.CheckPaintTiming();
        if(args.Length==1 && args[0]=="--box-move"){Loot.BoxMoveChecks();Loot.CheckContainerKeys();return 0;}
        if(args.Length==1 && args[0]=="--panel-recovery"){
            Loot.CheckWishlistPanel();
            Loot.CheckStashBid();
            Loot.CheckDashboardMenu();
            return 0;
        }
        if(args.Length==1 && args[0]=="--update-recovery"){Loot.CheckUpdateRecovery();Loot.CheckUpdateGuards();return 0;}
        if(args.Length==1 && args[0]=="--pickup-move"){Loot.CheckPickupMove();return 0;}
        if(args.Length==1 && args[0]=="--empty-slot")return Loot.CheckEmptySlot();
        if(args.Length==1 && args[0]=="--slide")return Loot.MotionBench(true);
        if(args.Length==1 && args[0]=="--motion-bench")return Loot.MotionBench();
        if(args.Length==1 && args[0]=="--craft-bench")return Loot.CraftBench();
        if(args.Length==1 && args[0]=="--container-bench")return Loot.ContainerBench();
        if(args.Length==1 && args[0]=="--grid-bench")return Loot.GridBench();
        if(args.Length==1 && args[0]=="--resource-soak")return Loot.ResourceCycles(60);
        if(args.Length==1 && args[0]=="--resource-cycles")return Loot.ResourceCycles();
        if(args.Length==1 && args[0]=="--composition")return Loot.CheckComposition();
        if(args.Length==1 && args[0]=="--market-live")return Loot.CheckMarketLive();
        if(args.Length==1 && args[0]=="--scale-cost")return Loot.ScaleCost();
        if(args.Length==1 && args[0]=="--scan-cost")return Loot.ScanCost();
        if(args.Length==1 && args[0]=="--match-parity"){Loot.MatchParity();return 0;}
        if(args.Length==1 && args[0]=="--stack-digits")return Loot.StackChecks();
        if(args.Length==2 && args[0]=="--weapon-frame")return Loot.WeaponFrame(args[1]);
        if(args.Length==2 && args[0]=="--weapon-sabres")return Loot.WeaponSabres(args[1]);
        if(args.Length==2 && args[0]=="--bezoar-frame"){Loot.CheckBezoarFrame(args[1]);return 0;}
        if(args.Length==2 && args[0]=="--stash-frames")return Loot.StorageFrames(args[1]);
        if(args.Length==2 && args[0]=="--panels")return Loot.AtlasPreview(args[1],panelsOnly:true);
        if(args is ["--character-reminder",var preview]){Loot.CheckCharacterReminder(preview);return 0;}
        if(args.Length==2 && args[0]=="--atlas")return Loot.AtlasPreview(args[1]);
        if(args.Length==2 && args[0]=="--book")return Loot.CheckBook(args[1]);
        if(args.Length==2 && args[0]=="--layout")return Loot.CheckLayout(args[1]);
        if(args.Length==2 && args[0]=="--scaled-stacks")return Loot.CheckScaledStacks(args[1]);
        if(args.Length==2 && args[0]=="--skins")return Loot.CheckSkins(args[1]);
        if(args.Length==2 && args[0]=="--title-loot")return Loot.CheckTitleLoot(args[1]);
        if(args.Length==2 && args[0]=="--continuity")return Loot.CheckContinuity(args[1]);
        if(args.Length==2 && args[0]=="--stability")return Loot.CheckStability(args[1]);
        if(args.Length==2 && args[0]=="--match-window")return Loot.CheckMatchWindow(args[1]);
        if(args.Length>=1 && args[0]=="--window-test")return Loot.CheckCapture();
        if(args.Length==2 && args[0]=="--welcome")return Loot.PreviewWelcome(args[1]);
        if(args.Length==2 && args[0]=="--sling-clip")return Loot.CheckSlingClip(args[1]);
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
        var args=Environment.GetCommandLineArgs();
        string subdir=args.ElementAtOrDefault(1) switch {
            "--writer-checks"=>"writers", "--storage-atomic"=>"atomic", "--market-cache"=>"orders", "--panel-recovery"=>"panels", "--trader-reload"=>"reload",
            "--trader-schedule"=>"schedule", _=>""
        };
        var characterRoot=args.ElementAtOrDefault(1) is CharacterRelay or CharacterRestartFlag?
            Environment.GetEnvironmentVariable(CharacterFixtureRoot):null;
        positionFile=Path.Combine(characterRoot??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,subdir),"position.txt");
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
            app.FlushPng();
            var runs=ReadHistory(history);
            if(runs.Count!=2 || runs[0].Record()!=old || runs[0].minutes!=-1 ||
               runs[1].Duration!="1m" || runs[1].TimedSeconds!=60 || !File.Exists(app.lastReport))
                throw new Exception("Late game time or duplicate report");
            app.QueuePng(app.lastReport,app.detailRun,new System.Collections.Generic.List<Expedition>());
            app.RemoveSavedRun(runs[1]);
            if(File.Exists(Path.Combine(app.reportFolder,runs[1].id+".png")))throw new Exception("Deleted PNG returned");
            if(File.Exists(TimeFile(app.reportFolder,runs[1].id)) || ReadHistory(history).Count!=1)
                throw new Exception("Game time cleanup");
            app.logFile=Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Run-20261215-111222-111-ab12.txt");
            app.pendingOutcome=System.Windows.Forms.DialogResult.Yes;
            app.confirmedMinutes=18;
            app.FinishRun(System.Windows.Forms.DialogResult.Yes,DateTime.UtcNow);
            app.FlushPng();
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
        CheckAssistant();
        CheckLossFeedback();
        CheckBridge();
        CheckDecemberClips();
        CheckTransferClips();
        CheckBoxMove();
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
            if(!app.AwaitingSpawn) throw new Exception("5:4 auto start disabled");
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
        ServiceChecks.Run();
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
            if(count!=1 || !dialog.Controls.OfType<SetupLink>().Select(c=>c.Text).SequenceEqual(SetupPages)) throw new Exception("Missing Settings checkboxes");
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
            LauncherSwap.ReplaceAndStart(path,path+".new",delegate(string installed) {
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

    static void CheckCaptureSizes(bool measure=false)
    {
        var cycle=new RaidCycle();
        var now=DateTime.UtcNow;
        foreach(var expected in new[]{EntrySignal.Queue,EntrySignal.Spawn,EntrySignal.Queue,EntrySignal.Loading})
            if(cycle.Next(now,false)!=expected || cycle.Next(now)!=expected)throw new Exception("Capture advanced queue");
        var sizes=measure ? ResolutionChecks.Benchmark : ResolutionChecks.All;
        foreach(var (w,h) in sizes){
            Size size=new(w,h);
            var bounds=new Rectangle(Point.Empty,size);
            if(measure)using(var layer=new PriceLayer())layer.CheckHoverPixels(size);
            using var f=new WideFrame(size,CaptureMode.Hub);
            using var output=new Bitmap(36,36);
            using var g=Graphics.FromImage(output);
            int idle=f.Regions.Sum(r=>r.Width*r.Height);
            var active=f.Plan(CaptureMode.Hub|CaptureMode.Approach);
            if(f.Regions==active || active.Length<=f.Regions.Length)throw new Exception("Uncommitted capture plan");
            foreach(var mode in new[]{CaptureMode.Hub|CaptureMode.Queue,CaptureMode.Hub|CaptureMode.Report,
                CaptureMode.Raid,CaptureMode.Raid|CaptureMode.Death,CaptureMode.Raid|CaptureMode.Extraction,CaptureMode.All}){
                f.Select(mode);
                if(f.Regions.Any(r=>!bounds.Contains(r) || r.IsEmpty))throw new Exception("Offscreen capture "+size+" "+mode);
            }
            if(idle>=f.Regions.Sum(r=>r.Width*r.Height)/2)throw new Exception("Idle capture too large "+size);
            float ratio=DisplayScale(size);
            int left=ViewLeft(size,ratio);
            foreach(bool bag in new[]{false,true}){
                int x=bag?88:1098, y=bag?168:674;
                f.Select(CaptureMode.Raid);
                using(var brush=Graphics.FromImage(f.Image)){
                    brush.Clear(Color.Black);
                    foreach(var (dx,dy) in new[]{(5,5),(17,5),(29,5),(17,17),(5,29)})
                        brush.FillRectangle(Brushes.White,(bag?0:left)+(x+dx-4)*ratio,(y+dy-4)*ratio,9*ratio,9*ratio);
                }
                var panel=f.PanelRegions();
                if(panel?.Length!=5 || panel.Any(r=>!bounds.Contains(r)) ||
                   panel.Sum(r=>r.Width*r.Height)>=2560*1440*ratio*ratio*.7 ||
                   !ReferenceEquals(panel,f.Predict(CaptureMode.Raid,Point.Empty)) ||
                   f.Predict(CaptureMode.Hub,Point.Empty)!=null)
                    throw new Exception("Missing DXGI panel "+size+" bag="+bag);
                if(ratio!=1 && measure)CompareScaled(f,panel,ratio,bag);
                f.Select(CaptureMode.Hub);
                if(f.HasPanel || f.Copy(g,new Rectangle(w/2,h/2,1,1),0,0))
                    throw new Exception("Stale panel "+size);
            }
            if(w==5120 || w==3840 || w==2560)Console.WriteLine($"Hub {size} pixels={idle}");
        }
        Console.WriteLine($"PASS {sizes.Length} capture sizes, hub/queue/report/raid plans and panel isolation");
    }

    public static int CheckControls(){
        System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);
        Init();
        if(Bench=="G"){
            RunStaticHud(()=>true,1200);
            string file=Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Overlay-test-G.txt");
            var end=File.ReadLines(file).Last();
            Console.WriteLine(end);
            if(Environment.ExitCode!=0 || !end.Contains("finished source=off scans=0 hud=True renderer=dcomp") ||
               !end.Contains("commits=1 uploads=1"))throw new Exception("Static control changed");
        }else if(Bench=="F"){
            using var panel=new Hud();
            panel.Show();
            System.Windows.Forms.Application.DoEvents();
            if(panel.Visible || panel.Commits!=0 || !useDxgi)throw new Exception("Hidden HUD control");
            using var scanner=new Scanner();
            var size=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size;
            for(int i=0;i<10;i++){
                var result=scanner.ReadWide(1,size,CaptureMode.Hub,Point.Empty,false).GetAwaiter().GetResult();
                if(result.frame!=null && scanner.Maps>0){
                    Console.WriteLine($"PASS hidden HUD, DXGI maps={scanner.Maps} bytes={scanner.Bytes}");
                    return 0;
                }
                System.Threading.Thread.Sleep(25);
            }
            throw new Exception("No DXGI capture in F");
        }else throw new Exception("Run with LOOT_BENCH=F or G");
        return 0;
    }
    static void CheckStackCover(){
        using var frame=new Bitmap(2560,1440);
        using var brush=Graphics.FromImage(frame);
        var item=new Product{name="Test stack",max=20};
        Rectangle box=new(1340,731,106,106);
        var old=new Reading{valid=true,capacity=10};
        var entry=new Entry{slot=3,item=item,count=14,bounds=box};
        old.slots.Add(entry);
        brush.FillRectangle(Brushes.White,1420,819,4,12);
        brush.FillRectangle(Brushes.White,1432,819,4,12);
        entry.counter=StackFoot(frame,box);
        var now=new Reading{valid=true,capacity=10};
        RestoreCoveredStacks(frame,old,now);
        if(now.slots.Count!=1 || now.slots[0].count!=14)throw new Exception("Lost covered stack");
        now.slots.Clear();
        now.slots.Add(new Entry{slot=4,item=item,count=14});
        RestoreCoveredStacks(frame,old,now);
        if(now.slots.Count!=1)throw new Exception("Duplicated move");
        now.slots[0]=new Entry{slot=3,item=item,count=9};
        RestoreCoveredStacks(frame,old,now);
        if(now.slots.Count!=1 || now.slots[0].count!=9)throw new Exception("Ignored new count");
        now.slots.Clear();
        brush.Clear(Color.Black);
        RestoreCoveredStacks(frame,old,now);
        if(now.slots.Count!=0)throw new Exception("Kept removed stack");
        Console.WriteLine("PASS covered counter, move, quantity change and removal");
    }
    static void CheckWideRegions()
    {
        using var snapshot=new WideFrame(new Size(5120,1440),CaptureMode.All);
        using var target=new Bitmap(2560,1440);
        using var g=Graphics.FromImage(target);
        var bounds=new Rectangle(Point.Empty,snapshot.Size);
        long area=0;
        foreach(var region in snapshot.Regions){
            if(!bounds.Contains(region) || !snapshot.Copy(g,region,0,0))
                throw new Exception("Probe outside captured regions "+region);
            area+=region.Width*region.Height;
        }
        if(snapshot.PanelRegions()!=null || snapshot.Copy(g,new Rectangle(2400,800,100,100),0,0))
            throw new Exception("Idle capture exposed an old panel");
        void HeaderAt(int x,int y){
            using var brush=Graphics.FromImage(snapshot.Image);
            brush.Clear(Color.Black);
            foreach(var p in new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)})
                brush.FillRectangle(Brushes.White,x+p.X-2,y+p.Y-2,5,5);
        }
        HeaderAt(88,168);
        snapshot.Image.SetPixel(4333,224,Color.Red);
        if(snapshot.PanelRegions()?.Length!=5 ||
           !snapshot.Copy(g,new Rectangle(78,155,1380,1040),78,155) ||
           !snapshot.Copy(g,new Rectangle(4328,220,116,500),1768,220) ||
           target.GetPixel(1773,224).R!=255 || !Header(target,88,168) ||
           snapshot.Copy(g,new Rectangle(2396,731,106,106),0,0))
            throw new Exception("Split DXGI inventory");
        var native=new int[2560*1440];
        if(!snapshot.CopyNative(native,true) || native[224*2560+1773]!=snapshot.Pixels[224*5120+4333] ||
           snapshot.CopyNative(native,false))throw new Exception("Native split panel");
        HeaderAt(2378,674);
        if(snapshot.PanelRegions()?.Length!=5 ||
           !snapshot.Copy(g,new Rectangle(2360,655,1160,785),1080,655) ||
           !Header(target,1098,674) || snapshot.Copy(g,new Rectangle(4328,220,116,500),0,0))
            throw new Exception("Centered DXGI container");
        using(var brush=Graphics.FromImage(snapshot.Image)){
            brush.Clear(Color.Black);
            brush.FillRectangle(Brushes.White,1334,201,40,44);
            brush.FillRectangle(Brushes.Gray,1398,201,40,44);
        }
        var stash=snapshot.PanelRegions(new Point(1780,520));
        if(stash?.Length!=1 || !stash[0].Contains(new Rectangle(1680,420,210,210)) ||
           stash[0].Width>660 || snapshot.Copy(g,new Rectangle(2360,655,1160,785),0,0))
            throw new Exception("DXGI stash");
        snapshot.Select(CaptureMode.Hub);
        snapshot.PanelRegions(new Point(1780,520));
        var moved=snapshot.Predict(CaptureMode.Hub,new Point(2400,600));
        if(!moved[0].Contains(2400,600) || snapshot.Copy(g,new Rectangle(2400,600,1,1),0,0))
            throw new Exception("Prediction leaked uncommitted hover pixels");
        var predicted=snapshot.NextPlan(CaptureMode.Hub,true,new Point(1780,520));
        if(!Array.Exists(predicted,a=>a.Contains(new Rectangle(1860,492,582,38))))
            throw new Exception("Missing first title prediction");
        var title=new Rectangle(840,510,582,38);
        var origin=new Point(1280,0);
        if(snapshot.Request(title,origin))throw new Exception("Stale tooltip");
        var plan=snapshot.NextPlan(CaptureMode.Hub,true);
        title.Offset(origin);
        if(snapshot.Copy(g,title,0,0))throw new Exception("Uncommitted tooltip");
        snapshot.Select(CaptureMode.Hub,plan);
        if(!snapshot.Copy(g,title,0,0))throw new Exception("Missing DXGI tooltip");
        snapshot.Select(CaptureMode.Hub);
        if(snapshot.Copy(g,title,0,0))throw new Exception("Expired tooltip");
        if(!new[]{0,250,1000,3000,10000,30000,30000}.SequenceEqual(
            Enumerable.Range(0,7).Select(i=>Scanner.RetryDelay(i,true))) ||
            Scanner.RetryDelay(0,false)!=250)throw new Exception("DXGI retry");
        Console.WriteLine($"PASS wide DXGI idle pixels={area}, stash, split bag and centered loot");
    }

    static void CheckContainerStart()
    {
        using var frame=new Bitmap(2560,1440);
        // Synthetic right-hand header, stowed header and empty toolbelt.
        using(var g=Graphics.FromImage(frame)){
            foreach(var p in new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)})
                g.FillRectangle(Brushes.White,1098+p.X-2,674+p.Y-2,5,5);
            for(int i=0;i<15;i++){
                var r=GearBounds(false,i);
                g.DrawRectangle(Pens.White,r.X,r.Y,r.Width-1,r.Height-1);
            }
        }
        for(int i=0;i<400;i++)
            if((slingHeader[i>>3]&(1<<(i&7)))!=0)frame.SetPixel(1098+i%20*2,907+i/20*2,Color.White);
        Reading Bag(params Entry[] items){
            var r=new Reading{valid=true,capacity=5,coins=new[]{0,4,11}};
            r.slots.AddRange(items);
            return r;
        }
        void Feed(Loot app,Reading r)=>app.Live(frame,new PanelResult(false,"Container",r));
        var food=TestItem("Thin Gruel",1,1);
        var key=TestItem("Bronze Key",2,1);
        using var app=new Loot();
        app.showGain.Checked=false;
        data=null;
        var bad=Bag(food);
        bad.capacity=21;
        Feed(app,bad);
        if(app.start!=null || app.acceptedCapacity!=0)throw new Exception("Truncated start");
        Feed(app,Bag(food));
        if(app.start!=null)throw new Exception("Single frame baseline");
        Feed(app,Bag(food,key));
        if(app.start==null || app.initialCash!=411 || app.loot!=key.item.price)
            throw new Exception("First transfer");
        app.CheckReading("first Tab",true,420,key.item.price+9,new[]{food,key,
            TestItem("White Pearl",100,1),TestItem("Longsword",101,1)});
        app.CheckReading("later transfer",true,420,key.item.price+9,new[]{food,
            TestItem("Bronze Key",100,1),TestItem("Longsword",101,1)});
        using var regular=new Loot();
        data=null;
        Feed(regular,Bag(food));
        Feed(regular,Bag(food));
        if(!regular.containerStart || regular.start==null || regular.loot!=0)
            throw new Exception("Repeated loot panel");
        regular.CheckReading("first lockbox move",true,411,0,new[]{TestItem("Thin Gruel",100,1)});
        if(regular.start[food.item.name]!=1)throw new Exception("Duplicate baseline after move");
        if(EarlyTransfer(Bag(TestItem("Grape Must",1,2)),Bag(TestItem("Grape Must",1,12),key)))
            throw new Exception("Unstable count");
        Console.WriteLine("PASS container start, early transfer, hidden gear, pouch and Tab reconciliation");
    }

    static void CheckSplitInventory()
    {
        var old=(scale,viewLeft,inventorySpan,gridOffset);
        try {
            gridOffset=Point.Empty;
            foreach(int width in new[]{5120,3840}){
                using var shot=new Bitmap(width,width*9/32);
                scale=DisplayScale(shot.Size);
                viewLeft=ViewLeft(shot.Size,scale);
                inventorySpan=width-(int)Math.Round(2560*scale);
                int Px(int x)=>(int)Math.Round(x*scale);
                using(var g=Graphics.FromImage(shot)){
                    g.ScaleTransform(scale,scale);
                    foreach(var p in new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)})
                        g.FillRectangle(Brushes.White,88+p.X-3,168+p.Y-3,7,7);
                    g.FillRectangle(Brushes.Red,4340,232,16,16);
                    g.FillRectangle(Brushes.Blue,2480,740,16,16);
                }
                using(var frame=NormalizeShot(shot))
                    if(!Header(frame,88,168) || frame.GetPixel(1788,240).R<220 ||
                       PanelOrigin(78)!=0 || PanelOrigin(1768)!=inventorySpan ||
                       PanelCursor(new Point(Px(4348),Px(240)))!=new Point(1788,240) ||
                       PanelCursor(new Point(width/2,Px(240))).X>=0)
                        throw new Exception("Split inventory "+width);
                inventorySpan=0;
                using(var g=Graphics.FromImage(shot))g.FillRectangle(Brushes.Black,0,0,Px(130),Px(210));
                using var loot=NormalizeShot(shot);
                if(loot.GetPixel(1208,748).B<220 || PanelOrigin(1112)!=viewLeft ||
                   PanelCursor(new Point(Px(2488),Px(748)))!=new Point(1208,748))
                    throw new Exception("Centered loot "+width);
            }
        } finally { (scale,viewLeft,inventorySpan,gridOffset)=old; }
        Console.WriteLine("PASS 32:9 edge inventory, equipment, cursor and centered loot");
    }

    static void CheckPickupTiming(){
        using var app=new Loot();
        app.inContainer=true;
        app.timingMode=10;
        void Check(long now,int interval,bool press=false,string held="",string prior=""){
            app.pulse.Interval=65;
            app.resumeInterval=0;
            app.AdvancePickup(press,false,held,prior,now);
            if(app.pulse.Interval!=interval || app.resumeInterval!=(interval==25?65:0))
                throw new Exception("Pickup scan interval at "+now);
        }
        Check(0,65,true);
        app.CheckReading("empty",true,0,0,[]);
        app.scanning=true;
        app.pickupPress=123;
        app.ScanTick();
        if(app.pickupPress!=123)throw new Exception("Busy tick discarded pickup");
        app.scanning=false;
        Check(100,25,true);
        app.suspect="unknown";
        Check(125,25);
        Check(160,65,true);
        Check(450,65,held:"unknown");
        app.suspect="";
        app.lostFrames=1;
        Check(500,65,true);
        app.lostFrames=0;
        app.previous="lever";
        app.CheckReading("gain",false,0,194,[TestItem("Lever Arm",1,1)]);
        app.awaitingGain=true;
        Check(600,25);
        Check(620,65,prior:"lever");
        if(app.confirmedLoot!=0 || !app.awaitingGain)throw new Exception("Press credited loot");
        Console.WriteLine("PASS bounded pickup rescan without an early receipt");
    }

    static void CheckRaidCartridges(){
        string path=Environment.GetEnvironmentVariable("STASH_PIT_KEY");
        if(string.IsNullOrEmpty(path))return;
        using var raw=new Bitmap(path);
        var saved=scale;
        try{
            scale=DisplayScale(raw.Size);
            using var shot=NormalizeShot(raw);
            using var bag=new Bitmap(2560,1440){Tag=raw.Size};
            static Rectangle Cell(int n)=>new(67+(n-1)%10*112,275+(n-1)/10*112,106,106);
            int tests=0;
            foreach(int cols in new[]{10,12})
            foreach(int n in new[]{18,24,26,36,53,54}){
                // Replay the real 7 and 20 stacks. For 1 use four actual single
                // digits over the cartridge from slot 53, not a guessed quantity.
                using var ammo=shot.Clone(Cell(n==54?54:53),shot.PixelFormat);
                var cell=Cell(n);
                using var single=shot.Clone(new Rectangle(cell.X+85,cell.Y+77,16,23),shot.PixelFormat);
                int x=cols==10?1116:107,y=cols==10?731:224;
                for(int dy=-1;dy<=1;dy++)for(int dx=0;dx<=3;dx++){
                    using(var g=Graphics.FromImage(bag)){
                        g.FillRectangle(Brushes.Black,x+328,y-8,122,122);
                        g.DrawImageUnscaled(ammo,x+336+dx,y+dy);
                        if(n<53)g.DrawImageUnscaled(single,x+336+85+dx,y+77+dy);
                    }
                    CachePixels(bag);
                    var reading=new Reading();
                    ReadItems(bag,x,y,cols,4,reading,[false,false,false,true],0);
                    var result=reading.slots.Single();
                    if(result.item?.name!="Heavy Ammunition" || result.count!=(n==53?7:n==54?20:1))
                        throw new Exception($"Cartridge {n} in grid {cols} at {dx},{dy}");
                    tests++;
                }
            }
            Console.WriteLine($"PASS {tests} shifted heavy ammunition reads in both inventories");
        }finally{scale=saved;cachedFrame=null;scanPixels=null;}
    }

    public static void CheckPouchRecipe(){
        using var app=new Loot();
        const string recipe="Gunsmith Recipe - Longboy";
        var known=TestItem(recipe,1,1);
        known.sharedIcon=sharedArt[known.item];
        using var frame=PriceTile(recipe,106);
        using var wrong=PriceTile("Heavy Ammunition",106);
        var prior=new Reading{valid=true,capacity=22,coins=[0,0,0],
            slots={known,TestItem("Journeyman Tongs",3,1),TestItem("Crude Ammunition",4,29)}};
        Reading Current()=>new(){valid=true,capacity=22,coins=[0,0,0],
            slots={new(){slot=1,count=1,bounds=known.bounds},TestItem("Intact Leather Gasket",2,3),
                TestItem("Journeyman Tongs",3,1),TestItem("Crude Ammunition",4,29)}};
        var next=Current();
        if(!app.ContinuesPouch(frame,prior,next) || next.slots[0].item!=null || next.slots[0].sharedIcon!=null)
            throw new Exception("Pouch pickup beside known recipe lost or named before acceptance");
        void Reject(Action<Reading> change){
            var sample=Current();
            change(sample);
            if(app.ContinuesPouch(frame,prior,sample))throw new Exception("Unsafe pouch pickup "+change.Method.Name);
        }
        Reject(r=>r.slots[0].slot=5);
        Reject(r=>r.slots[0].bounds=new Rectangle(1,0,106,106));
        Reject(r=>r.slots[1].item=null);
        Reject(r=>r.slots[1].slot=1);
        Reject(r=>r.slots[1].slot=5);
        Reject(r=>r.slots[2].slot=6);
        Reject(r=>r.slots[1].item=known.item);
        Reject(r=>r.slots[1].count=-1);
        Reject(r=>r.slots[3].count--);
        Reject(r=>r.coins[2]++);
        Reject(r=>r.ambiguous=true);
        Reject(r=>r.provisional=true);
        if(app.ContinuesPouch(wrong,prior,next))throw new Exception("Different icon accepted as recipe");
        app.pendingTitleLoot=new(known.item,known.sharedIcon,known.bounds,false,Environment.TickCount64);
        Reject(_=>{});
        Console.WriteLine("PASS pouch pickup beside one stable recipe, no premature title or conflicting transfers");
    }

    static void CheckCoveredInventory(){
        Reading Bag(params Entry[] cells){
            var r=new Reading{valid=true,capacity=19};
            r.slots.AddRange(cells);
            return r;
        }
        var ammo=TestItem("Heavy Ammunition",1,7);
        var prior=Bag(ammo,TestItem("Heavy Ammunition",2,7));
        if(!ContinuesBag(prior,Bag(TestItem("Pitch",1,3),TestItem("Heavy Ammunition",2,7),TestItem("Heavy Ammunition",3,8))) ||
           ContinuesBag(prior,Bag(ammo)) || ContinuesBag(prior,Bag(ammo,TestItem("Heavy Ammunition",2,6))) ||
           ContinuesBag(prior,Bag(ammo,TestItem("Heavy Ammunition",2,-1))) ||
           ContinuesBag(prior,Bag(ammo,TestItem("Tail Hair",2,1))))
            throw new Exception("Unsafe pickup behind a covered inventory heading");
        Console.WriteLine("PASS shifted and duplicate stacks, loss, unreadable and replaced slots");
        string root=Environment.GetEnvironmentVariable("LOOT_COVERED_BAG");
        if(string.IsNullOrEmpty(root))return;
        using var worker=new Scanner();
        foreach(int id in new[]{20,24,26,71,80,97}){
            using var frame=new Bitmap(Path.Combine(root,$"frame{id}.png"));
            var read=worker.Read(frame,false,0,0,26).GetAwaiter().GetResult();
            if(id is 20 or 26 && (PouchAnchor(frame,1314,139) || !PouchAnchor(frame,1314,139,true) ||
               read is not {FromPouch:true} || worker.Read(frame,false,0).GetAwaiter().GetResult()!=null))
                throw new Exception("Dim pouch should only continue a known inventory "+id);
            if(read?.Reading.slots.Find(e=>e.item?.name=="Grape Must")?.count!=12 ||
               read.Reading.slots.Find(e=>e.item?.name=="Heavy Ammunition")?.count!=9)
                throw new Exception("Unstable ultrawide stack "+id);
        }
        Console.WriteLine("PASS 32:9 coin anchor, Grape Must x12 and Heavy Ammunition x9");
        foreach(var (file,cap) in new[]{("pitch",0),("pitch",18),("V09-162",26),("V14-220",5),("Short-71",21)}){
            using var frame=new Bitmap(Path.Combine(root,file+".png"));
            if(worker.Read(frame,false,0,0,cap).GetAwaiter().GetResult()!=null)
                throw new Exception("Accepted a covered slot or unverified capacity "+file);
        }
        foreach(var (before,after,repeat,item,count) in new[]{
            ("before","pitch","pitch","Pitch",3),("Short-69","Short-72","Short-73","Delicate Tongs",1)}){
            using var app=new Loot();
            data=null;
            long value=(long)TestItem(item,1,count).item.price*count;
            int index=0;
            foreach(string file in new[]{before,before,after,repeat,repeat,repeat}){
                using var frame=new Bitmap(Path.Combine(root,file+".png"));
                var read=worker.Read(frame,false,0,0,app.KnownBagCapacity).GetAwaiter().GetResult();
                if(read==null || (index==2 && !read.FromPouch) || (read.FromPouch && !ContinuesBag(data,read.Reading)))
                    throw new Exception("Missed bag "+file);
                app.Live(frame,read);
                // The tongs tooltip hides equipment on the first scan. Allow another clear frame.
                if(app.loot!=(index<2?0:value) || (index<3 && app.confirmedLoot!=0) ||
                   (index>=4 && app.confirmedLoot!=value))
                    throw new Exception($"Pickup {file} {index} expected {value}, got {app.loot}/{app.confirmedLoot}");
                index++;
            }
            Console.WriteLine($"PASS {item} x{count} confirmed once without Tab");
        }
    }

    internal static void CheckRaidFixtures()
    {
        Init();
        CheckVariantFeedback();
        CheckClippedAnchor();
    }

    public static void CheckRaid()
    {
        CheckRaidFixtures();
        CheckCatalogRules();
        CheckQuantityBehavior();
        CheckValuation();
        if(!BuildIdentity.EndsWith(" mvid="+typeof(Loot).Module.ModuleVersionId.ToString("N")) ||
           typeof(Loot).Module.ModuleVersionId==Guid.Empty)throw new Exception("Missing build identity");
        Console.WriteLine("PASS test module "+BuildIdentity);
        CheckCraftingReference();
        CheckReportReference();
        CheckContainerCraft();
        CheckTradeContext();
        CheckSmallBagOffers();
        CheckStorage();
        CheckRecoveryCases();
        CheckRevealProgress();
        CheckPriceBreakdown();
        using(var layer=new PriceLayer())layer.CheckPriceViewport();
        CheckInstaller();
        CheckCoinStacks();
        CheckCoveredRoundIcon();
        CheckPickups();
        CheckWidePairs();
        CheckStowedClub();
        CheckSplitInventory();
        CheckContainerStart();
        CheckPanelSamples();
        CheckHudDrag();
        CheckWideRegions();
        CheckStackCover();
        if(TraceLimit(null,"8")!=25 || TraceLimit("A",null)!=8 || TraceLimit("F","12")!=12 ||
           TraceLimit("B","0")!=8 || CaptureSource(true,"reuse")!="reuse" ||
           CaptureSource(true,"regions")!="dxgi" || CaptureSource(false,"waiting")!="waiting" ||
           CaptureSource(false,null)!="gdi")throw new Exception("Invalid benchmark settings or source");
        Console.WriteLine("PASS benchmark thresholds and fresh/reuse/fallback classification");
        var pricesTrace=new TraceRing("check-prices.txt",keepPeaks:64);
        for(int i=0;i<1000;i++)
            pricesTrace.Add(i.ToString(),i==0?487:i==1?0:i%10+1);
        pricesTrace.Flush(true);
        var history=File.ReadAllLines(Path.Combine(Path.GetDirectoryName(positionFile),"Logs","check-prices.txt"))
            .Select(int.Parse).ToArray();
        if(!history.SequenceEqual(new[]{0}.Concat(Enumerable.Range(0,63).Select(i=>10*i+9))
            .Concat(Enumerable.Range(872,128))))throw new Exception("Lost early spike or incorrect trace order");
        Console.WriteLine("PASS 64 older price peaks and 128 recent rows, ties and ordering");
        var records=new TraceRing("check-spikes.txt");
        for(int i=0;i<140;i++)records.Add(i.ToString());
        records.Flush(true);
        var saved=File.ReadAllLines(Path.Combine(Path.GetDirectoryName(positionFile),"Logs","check-spikes.txt"));
        if(saved.Length!=128 || saved[0]!="12" || saved[^1]!="139")throw new Exception("Trace history");
        var trace=new ScanSample{Begin=1}.Spike(31,new HubPerformance{Source="waiting"});
        if(!trace.Contains("path=waiting") || trace.Contains("pre=-"))throw new Exception("Incomplete scan timing");
        Console.WriteLine("PASS 128-entry trace history and waiting timings");
        CheckCaptureSizes();
        var perf=new HubPerformance();
        var perfFile=Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Overlay-performance.txt");
        long tick=System.Diagnostics.Stopwatch.Frequency;
        for(int i=1;i<=35;i++){
            perf.Begin();
            perf.Calls=2;
            perf.Milliseconds=i;
            perf.Add("mode=[Always] hud=True",i*tick,i+1);
        }
        perf.Begin();
        perf.Add("mode=[Raid + panels] hud=False",40*tick,2);
        perf.Add("mode=[Off] hud=False",41*tick,3);
        perf.Stop();
        perf.Drain();
        var lines=File.ReadAllLines(perfFile);
        if(!lines[^3].Contains("scans=35 gdiCalls=70 gdiP95Ms=34.00 gdiMaxMs=35.00") ||
           !lines[^2].Contains("mode=[Raid + panels] hud=False scans=1 gdiCalls=0") ||
           !lines[^1].Contains("mode=[Off] hud=False scans=1"))
            throw new Exception("Performance log grouping");
        Console.WriteLine("PASS isolated performance log, percentiles and mode switches");
        if(!lines[^4].Contains("refreshHz=") || !lines[^4].Contains("vrr="))
            throw new Exception("Missing display metadata");
        perf.Begin();
        perf.Add("same panel",tick,1);
        perf.Stop();
        perf.Begin();
        perf.Add("same panel",9*tick,1);
        if(!perf.Summary().Contains("maxScanGapMs=0.00"))throw new Exception("Book pause counted as stall");
        perf.Stop();
        perf.Drain();
        var raidHud=new HudStyle{mode=3};
        if(raidHud.ShowHud(false,false,false) || !raidHud.ShowHud(true,false,false) ||
           !raidHud.ShowHud(false,true,false) || !raidHud.ShowHud(false,false,true) ||
           !new HudStyle{mode=0}.ShowHud(false,false,false))
            throw new Exception("Raid + panels visibility");
        using(var strip=new Bitmap(1392,77)){
            using(var g=Graphics.FromImage(strip)){
                g.FillRectangle(Brushes.White,1284,33,40,44);
                g.FillRectangle(Brushes.Gray,1348,33,40,44);
            }
            if(StashWidth(strip,1280,33)!=106 || StashWidth(strip)!=0)
                throw new Exception("Wide stash origin");
        }
        Console.WriteLine("PASS Raid + panels visibility and batched stash tabs");
        CheckIndividualPrices();
        CheckContainerMemory();
        CheckBagSwap();
        CheckPurse();
        CheckStowedValue();
        CheckTransfers();
        CheckAutoReport();
        CheckMinuteReading();
        CheckClockHistory();
        CheckPartialPickups();
        CheckLootArchive();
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
        CheckPickupTiming();
        CheckRaidCartridges();
        CheckCoveredInventory();
    }
}
