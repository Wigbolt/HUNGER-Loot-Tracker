// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
partial class Loot {
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern nint BenchMessage(nint hwnd,uint msg,nint wp,nint lp);
    void CheckButtons(){
        var focus=GetForegroundWindow();
        ShowActions(true);
        actions.Update();
        var window=actions.Handle;
        int moves=actions.Positions,shows=actions.Transitions;
        ShowActions(true);
        if(moves!=actions.Positions || shows!=actions.Transitions || actions.Controls.Count!=0 ||
            actions.AccessibilityObject.GetChildCount()!=5)throw new Exception("Redundant native operation");
        int clicks=0;
        var click=eyeAction.MouseClick;
        eyeAction.MouseClick=(_,_)=>clicks++;
        void Send(uint msg,ActionButtonView b){
            var p=b.Location;
            BenchMessage(window,msg,msg==0x201?1:0,(p.X+4)|((p.Y+4)<<16));
        }
        foreach(var b in new[]{moveAction,eyeAction,finishAction,resetAction,hideAction})
            if(actions.Hit(b.Location)!=b || !actions.Region.IsVisible(b.Location))throw new Exception("Button region");
        if(actions.Hit(new Point(finishAction.Bounds.Right+2,finishAction.Location.Y+5))!=null)
            throw new Exception("Gap intercepted");
        Send(0x201,eyeAction);Send(0x202,eyeAction);
        Send(0x201,eyeAction);Send(0x202,resetAction);
        if(clicks!=1)throw new Exception("Click dispatch count "+clicks);
        eyeAction.MouseClick=click;
        int dragged=0;
        moveAction.MouseDown=(_,_)=>moveAction.Capture=true;
        moveAction.MouseMove=(_,_)=>dragged++;
        Send(0x201,moveAction);Send(0x200,hideAction);
        ShowActions(false);
        if(actions.Visible || actions.Capture || dragged!=1)
            throw new Exception($"Action host visible={actions.Visible} captured={actions.Capture} moves={dragged}");
        if(focus!=GetForegroundWindow())
            throw new Exception("Foreground window changed during button test. Repeat on an idle desktop.");
        ShowActions(true);
        if(window!=actions.Handle)throw new Exception("Host recreated");
        ShowActions(false);
    }
    public static int InventoryBench(){
        var startup=Stopwatch.GetTimestamp();
        long bytesBefore=PrivateBytes();
        Init();
        using var a=new Loot();
        using var frame=CreateCapture();
        Array.Fill(boundPixels,unchecked((int)0xff010101));
        a.hud.locked=true;
        a.overlayEnabled=true;
        a.PrepareActions();
        if(a.actions.Visible)throw new Exception("Warmup showed action host");
        a.hud.Show();
        a.hud.Update();
        long warm=Stopwatch.GetTimestamp();
        Bitmap snapshot=PrepareExport();
        Console.WriteLine(FormattableString.Invariant($"READY {Stopwatch.GetElapsedTime(startup).TotalMilliseconds:F3} {Stopwatch.GetElapsedTime(warm).TotalMilliseconds:F3} {PrivateBytes()-bytesBefore}"));
        if(Environment.GetEnvironmentVariable("HB_TEST_RESET")=="1"){
            a.autoStart=true;a.readyForBag=false;a.preparedDisplay=new Size(2560,1440);
            a.ShowActions(true);a.actions.Update();a.ShowActions(false);
            a.readyForBag=true;
        }
        var bag=new Entry[16];
        for(int i=0;i<bag.Length;i++)bag[i]=TestItem("Hunting Sling",i,1);
        static double Run(Action action,out long bytes){
            long b=GC.GetAllocatedBytesForCurrentThread(), t=Stopwatch.GetTimestamp();
            action();
            bytes=GC.GetAllocatedBytesForCurrentThread()-b;
            return Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        }
        try {
            for(int i=0;i<41;i++){
                double cache=Run(()=>CachePixels(frame),out _);
                double copy=Run(()=>CopySnapshot(frame,ref snapshot),out long cb);
                // Counters sit outside the historical BENCH interval. First use includes
                // Sections, Display and SetBase (which calls Calculate a second time).
                var jit=System.Runtime.JitInfo.GetCompilationTime(currentThread:true);
                var pause=GC.GetTotalPauseDuration();
                double display=Run(()=>a.CheckReading("bench",true,0,0,bag),out long db);
                var compiled=System.Runtime.JitInfo.GetCompilationTime(currentThread:true)-jit;
                var paused=GC.GetTotalPauseDuration()-pause;
                double show=Run(()=>a.ShowActions(true),out long sb);
                if(!a.finishAction.Visible || !a.moveAction.Visible || a.start==null)throw new Exception("fixture");
                double repeat=Run(()=>a.ShowActions(true),out long rb);
                var pos=a.hud.style.Buttons(a.hud.Bounds,Screen.PrimaryScreen.Bounds);
                if(a.finishAction.PointToScreen(Point.Empty)!=pos ||
                    a.actions.Region.IsVisible(pos.X+96-a.actions.Left,pos.Y+2-a.actions.Top))
                    throw new Exception("Action position or input gap changed");
                a.ShowActions(false);
                if(a.actions.Visible || a.moveAction.Visible)throw new Exception("Failed to hide");
                Console.WriteLine(FormattableString.Invariant($"BENCH {i} {cache:F4} {copy:F4} {display:F4} {show:F4} {repeat:F4} {cb} {db} {sb} {rb}"));
                if(i<2) Console.WriteLine(FormattableString.Invariant($"DISPLAY {i} threadJitMs={compiled.TotalMilliseconds:F4} processPauseMs={paused.TotalMilliseconds:F4}"));
            }
            a.CheckButtons();
            var saved=snapshot.GetPixel(0,0);
            boundPixels[0]=unchecked((int)0xffff0000);
            if(snapshot.GetPixel(0,0)!=saved)throw new Exception("Export shares live storage");
            if(!a.rebuildGrid || a.table.Rows.Count!=0)throw new Exception("Hidden grid rebuilt");
            // Exercise the real visibility handler without launching a tracker or hotkeys.
            a.table.Parent=null;
            a.table.Visible=false;
            a.table.Visible=true;
            if(a.table.Rows.Count!=16 || a.rebuildGrid)throw new Exception("Lazy grid presentation");
            var prior=a.total;
            var cells=a.table.Rows[0].Cells;
            cells[2].Value="2";
            if(a.total!=prior+1750 || a.loot!=1750)throw new Exception("Manual quantity");
            cells[2].Value="1";
            if(a.total!=prior || a.loot!=0)throw new Exception("Manual restoration");
            a.table.Dispose();
            a.start=null;a.autoStart=true;a.readyForBag=false;a.preparedDisplay=new Size(5120,1440);
            a.ShowActions(true);
            if(!a.resetAction.Visible || a.finishAction.Visible || a.actions.Size!=a.resetAction.Size)
                throw new Exception("Reset-only layout");
            a.overlayEnabled=false;a.hud.Hide();a.ShowActions(true);
            if(!a.restoreAction.Visible || a.actions.Visible)throw new Exception("Restore layout");
            a.ShowActions(false);
            if(a.restoreAction.Visible)throw new Exception("Restore stayed open");
            var meter=a.panelMeter;
            foreach(bool full in new[]{true,true,false,true}){
                long begin=Stopwatch.GetTimestamp();
                a.sample=new ScanSample{Begin=begin,AfterRead=begin};
                meter.Start(full,begin);
                using(new Measure(Stage.Live))using(new Measure(Stage.Hover)){}
                meter.Finish(a,0);
            }
            if(meter.opening!=2 || meter.scan!=1 || currentPanelMeter!=null)throw new Exception("Opening counter");
            meter.NewRaid();
            if(meter.opening!=0 || meter.wasFull)throw new Exception("Raid counter");
            a.repeats.Add(2,a.inventoryLog);
            a.containers.Add(4,a.inventoryLog);
            a.FlushPanels();
            a.inventoryLog.Flush(true);
            var file=System.IO.Path.Combine(sessionDir.Value,HubPerformance.TraceName("inventory"));
            string log=System.IO.File.ReadAllText(file);
            if(!log.Contains("group=inventory-repeat") || !log.Contains("group=container"))
                throw new Exception("Lost last measurement batch");
        }finally{snapshot?.Dispose();a.ShowActions(false);a.hud.Hide();}
        return 0;
    }
}
