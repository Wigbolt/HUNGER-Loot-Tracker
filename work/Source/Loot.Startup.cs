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
        bootTick=System.Diagnostics.Stopwatch.GetTimestamp();
        bootBytes=PrivateBytes();
        TestPowerMode();
        if(args.Length==1 && args[0]=="--runtime-probe") {
            Init();
            Environment.ExitCode=products.Count>0 && Environment.Is64BitProcess && typeof(Form).Assembly.GetName().Version.Major>=10 ? 62 : 1;
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Init();
        if(Bench=="G" && args.Length==0){
            using var guard=new System.Threading.Mutex(false,"Local\\HungerLootTracker.UI",out bool first);
            if(!first){Environment.ExitCode=2;return;}
            Application.EnableVisualStyles();
            RunStaticHud();
            return;
        }
        LoadDigits();
        // An update must finish its readiness handshake without a modal prompt.
        bool RetrySetup()=>MessageBox.Show("Could not read your preferences. Close any program using quick-setup.json and try again. Cancel exits without changing your settings.",
            Brand,MessageBoxButtons.RetryCancel,MessageBoxIcon.Warning)==DialogResult.Retry;
        if(!LoadSetup(args.Length==0?RetrySetup:null)){Environment.ExitCode=1;return;}
        LoadWishlist(WishlistPath);
        Application.EnableVisualStyles();
        bool restarting=RestartRequested(args);
        if (args.Length > 0 && !restarting)
        {
            using var t=new Loot();
            t.RunScreenshots(args);
            return;
        }
        if(restarting) {
            using(var next=new Loot()) {
                var handle=next.Handle;
                try {
                    using(var ready=System.Threading.EventWaitHandle.OpenExisting(ReadyPrefix+args[1])) ready.Set();
                } catch(System.Threading.WaitHandleCannotBeOpenedException) { return; }
                RunSingle(next);
            }
        } else RunSingle(null);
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
    static void RunSingle(Loot next)
    {
        for(int i=0;i<300;i++) {
            bool firstInstance;
            using(var guard=new System.Threading.Mutex(false,"Local\\HungerLootTracker.UI",out firstInstance)) {
                if(firstInstance) {
                    Application.Run(next??new Loot());
                    return;
                }
            }
            if(next==null) break;
            System.Threading.Thread.Sleep(100);
        }
        MessageBox.Show(Brand+" is already running. Check the taskbar.",Brand);
    }
}
