// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    [STAThread]
    static void Main(string[] args)
    {
        // Existing shortcuts remain valid. All launches allow recording.
        if(args is ["--recording"])args=[];
        string switchedTo=null;
        if(args.Length>0 && args[0]==CharacterRestartFlag){
            switchedTo=WaitForCharacterParent(args);
            if(switchedTo==null){Environment.ExitCode=1;return;}
            args=[];
        }
        bootTick=System.Diagnostics.Stopwatch.GetTimestamp();
        bootBytes=PrivateBytes();
        TestPowerMode();
        if(args.Length==1 && args[0]=="--runtime-probe") {
            Init();
            Environment.ExitCode=products.Count>0 && Environment.Is64BitProcess && typeof(Form).Assembly.GetName().Version.Major>=10 ? 62 : 1;
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        UiFont.SetApplicationDefault();
        Init();
        if(Bench=="G" && args.Length==0){
            using var guard=new System.Threading.Mutex(false,"Local\\HungerLootTracker.UI",out bool first);
            if(!first){Environment.ExitCode=2;return;}
            if(!LoadCharacters(switchedTo,true)){Environment.ExitCode=1;return;}
            Application.EnableVisualStyles();
            RunStaticHud();
            return;
        }
        LoadDigits();
        Application.EnableVisualStyles();
        bool restarting=RestartRequested(args);
        if (args.Length > 0 && !restarting)
        {
            if(!LoadTrackerState(null,false)){Environment.ExitCode=1;return;}
            if(characters is { Active:null }){
                Console.Error.WriteLine("Open HUNGER Buddy and choose a character before scanning.");
                Environment.ExitCode=1;
                return;
            }
            using var t=new Loot();
            t.RunScreenshots(args);
            return;
        }
        if(restarting) {
            // An update keeps its readiness handshake without a modal prompt.
            if(!LoadTrackerState(null,false)){Environment.ExitCode=1;return;}
            using(var next=new Loot()) {
                var handle=next.Handle;
                try {
                    using(var ready=System.Threading.EventWaitHandle.OpenExisting(ReadyPrefix+args[1])) ready.Set();
                } catch(System.Threading.WaitHandleCannotBeOpenedException) { return; }
                RunSingle(next,null);
            }
        } else RunSingle(null,switchedTo);
    }
    static bool LoadTrackerState(string expectedId,bool interactive){
        bool RetrySetup()=>MessageBox.Show("Could not read your preferences. Close any program using quick-setup.json and try again. Cancel exits without changing your settings.",
            Brand,MessageBoxButtons.RetryCancel,MessageBoxIcon.Warning)==DialogResult.Retry;
        if(!LoadCharacters(expectedId,interactive) || !LoadSetup(interactive?RetrySetup:null))return false;
        LoadWishlist(WishlistPath);
        return true;
    }
    void RunScreenshots(string[] files){
        try{
            foreach(string file in files){
                Open(file,compareFiles:true);
                Console.WriteLine(summary.Text+" "+totals.Text+" "+status.Text);
                if(start==null)SetBase();
            }
        }finally{
            // The CLI never shows the form, so FormClosed will not drain the writer.
            hubPerf.Drain();
        }
    }
    bool startupReady,trackingStarted;
    void CharacterChosen(){
        StopCharacterReminder();
        StartTracking();
    }

    void StartTracking(){
        if(!startupReady || trackingStarted || NeedsCharacter || IsDisposed || Disposing)return;
        trackingStarted=true;
        StartTrackerSession();
    }

    private protected virtual void StartTrackerSession(){
        if(logFile==null){
            BeginLog();
            WriteLog("DISPLAY "+DisplayLabel(Screen.PrimaryScreen.Bounds.Size));
        }
        StartMarketSync();
        if(Pilot.Mode!=0){
            _=Pilot.Refresh();
            _=LoadPilotRanks();
        }
        SyncOverlay(HungerFocused(GetForegroundWindow()));
        prices.VisibleChanged+=delegate {
            if(prices.Visible)RaiseBid();
            WriteLog("PRICE OVERLAY "+(prices.Visible?"shown via "+panelMode:"hidden"));
        };
        clickProbe.Tick+=delegate { CheckClick(); };
        if(DefaultOn("LOOT_PANEL_WAKE"))panelWake=new PanelWake(WakeScan);
        pulse.Tick+=delegate {
            panelWake?.Cancel();
            if(resumeInterval!=0){pulse.Interval=resumeInterval;resumeInterval=0;}
            ScanTick();
        };
        if(usePrepare){PrepareActions();if(showPrices.Checked)prices.PrepareWindow();}
        WarmScanner();
        pulse.Start();
        if(!File.Exists(NoAutoCheck))BeginInvoke(new Action(()=>{if(!IsDisposed)CheckUpdates(true);}));
        var unavailable=new List<string>();
        for(int i=1;i<=4;i++)
            if(!RegisterHotKey(Handle,i,0x4002,(uint)(118+i)))unavailable.Add("F"+(7+i));
        if(unavailable.Count>0){
            shortcutWarning="Shortcut busy. Ctrl + "+String.Join(", ",unavailable)+". Close conflicting apps and restart.";
            status.Text=shortcutWarning;
            WriteLog(shortcutWarning);
        }
    }

    static void RunSingle(Loot next,string expectedId)
    {
        for(int i=0;i<300;i++) {
            bool firstInstance;
            using(var guard=new System.Threading.Mutex(false,"Local\\HungerLootTracker.UI",out firstInstance)) {
                if(firstInstance) {
                    if(next!=null){
                        // The earlier readiness handshake ran while the old
                        // Buddy still owned the process guard.
                        if(!LoadCharacters(characters.ActiveId,true)){Environment.ExitCode=1;return;}
                        Application.Run(next);
                        return;
                    }
                    if(!LoadTrackerState(expectedId,true)){Environment.ExitCode=1;return;}
                    using var current=new Loot();
                    Application.Run(current);
                    return;
                }
            }
            if(next==null) break;
            System.Threading.Thread.Sleep(100);
        }
        if(expectedId==null)MessageBox.Show(Brand+" is already running. Check the taskbar.",Brand);
    }
}
