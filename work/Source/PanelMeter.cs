// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Text;

partial class Loot {
    readonly TraceRing inventoryLog=new(HubPerformance.TraceName("inventory"));
    readonly PanelMeter panelMeter=new();
    [ThreadStatic] static PanelMeter currentPanelMeter;
    internal enum Stage { Other, Validate, Pixels, Prices, Live, Hover, Resolve, Gear, Sections,
        Snapshot, Display, Calculate, Baseline, Gain, Cadence, Actions, Move, Eye, Finish, Reset,
        Hide, Restore, Region, Bounds, Layout, Host, ClearHover, LogHover, Recipe, Buddy, Market, HudUpdate, Hud, Commit, Metrics, LogReading, Diagnostics, Transfer, Signature, Pending, Count }

    // Only installed on the UI thread after the worker returns. No scope crosses an await.
    // Charge elapsed ticks and allocations to the innermost scope, including on early returns.
    internal readonly struct Measure : IDisposable {
        readonly PanelMeter meter;
        readonly Stage previous;
        public Measure(Stage next){
            meter=currentPanelMeter;
            previous=meter?.Switch(next)??Stage.Other;
        }
        public void Dispose()=>meter?.Switch(previous);
    }
    sealed class PanelMeter {
        readonly long[] ticks=new long[(int)Stage.Count],bytes=new long[(int)Stage.Count];
        Stage stage;
        long last,allocated,cpu;
        public int beforeCommits,beforeUploads,positions,transitions;
        bool wasContainer,firstContainer;
        public long syncTicks,syncBytes;
        public bool full,wasFull,sameReading;
        public int opening,scan;
        public void Closed(){wasFull=wasContainer=false;}
        public void NewRaid(){Closed();opening=scan=0;}
        public void Start(bool inventory,long now){
            Array.Clear(ticks);
            Array.Clear(bytes);
            last=now;
            allocated=GC.GetAllocatedBytesForCurrentThread();
            stage=Stage.Other;
            cpu=ThreadCpu();
            sameReading=false;
            full=inventory;
            firstContainer=!full && !wasContainer;
            wasContainer=!full;
            if(full){
                if(!wasFull){opening++;scan=0;}
                scan++;
            }
            wasFull=full;
            currentPanelMeter=this;
        }
        public Stage Switch(Stage next){
            long now=Stopwatch.GetTimestamp(),b=GC.GetAllocatedBytesForCurrentThread();
            var old=stage;
            ticks[(int)old]+=now-last;
            bytes[(int)old]+=b-allocated;
            last=now;allocated=b;stage=next;
            return old;
        }
        public void Finish(Loot app,double total){
            currentPanelMeter=null;
            Switch(Stage.Other);
            bool baseline=ticks[(int)Stage.Baseline]>0;
            double remaining=ticks[(int)Stage.Other]*1000d/Stopwatch.Frequency;
            app.residual.Add(remaining,app.inventoryLog);
            if(!(full && scan==1) && !firstContainer && !baseline && total<(full?repeatLimit:containerLimit) && remaining<1)return;
            double postCpu=CpuDelta(cpu);
            var s=app.sample;
            long actionTicks=0;
            for(int i=(int)Stage.Actions;i<=(int)Stage.Host;i++)actionTicks+=ticks[i];
            if(full && scan==1 && opening>1){
                app.reopens.Add(total,app.inventoryLog);
                if(ticks[(int)Stage.Host]>0)app.showCosts.Add(actionTicks*1000d/Stopwatch.Frequency,app.inventoryLog);
            }
            var line=new StringBuilder(800);
            line.Append(FormattableString.Invariant($"qpc={s.Begin} hz={Stopwatch.Frequency} raid={System.IO.Path.GetFileNameWithoutExtension(app.logFile)} mode={(full?"inventory":"container")} opening={opening} scan={(full?scan:0)} sameReading={sameReading} baseline={baseline} totalMs={total:F3} postMs={Stopwatch.GetElapsedTime(s.AfterRead,last).TotalMilliseconds:F3} actionsInclusiveMs={actionTicks*1000d/Stopwatch.Frequency:F3} liveInclusiveMs={s.Live:F3} posChanges={app.actions.Positions-positions} visibilityChanges={app.actions.Transitions-transitions} commits={app.hud.Commits-beforeCommits} uploads={app.hud.Uploads-beforeUploads} snapshotBytes={(ticks[(int)Stage.Snapshot]>0?14745600:0)} cpuStatus={(Bench==null?"off":postCpu<0?"unavailable":"coarse")} postCpuMs={postCpu:F3} workerCpuMs={app.scanner?.PanelCpu??-1:F3} workerCacheMs={app.scanner?.CacheMs??0:F4} preSyncMs/bytes={syncTicks*1000d/Stopwatch.Frequency:F4}/{syncBytes} exclusiveMs/bytes"));
            for(int i=0;i<ticks.Length;i++)if(ticks[i]!=0)
                line.Append(FormattableString.Invariant($" {(Stage)i}={ticks[i]*1000d/Stopwatch.Frequency:F4}/{bytes[i]}"));
            app.inventoryLog.Add(line.ToString());
        }
    }

    // Aggregate exact nearest-rank percentiles without formatting every panel scan.
    sealed class Samples(string name){
        public string Name=>name;
        readonly double[] values=new double[16384];
        int n;
        public void Add(double ms,TraceRing log){
            values[n++]=ms;
            if(n==values.Length)Flush(log);
        }
        public void Flush(TraceRing log){
            if(n==0)return;
            Array.Sort(values,0,n);
            log.Add(FormattableString.Invariant($"qpc={Stopwatch.GetTimestamp()} group={name} n={n} p50Ms={values[(n-1)/2]:F3} p99Ms={values[(int)Math.Ceiling(n*.99)-1]:F3} p95Ms={values[(int)Math.Ceiling(n*.95)-1]:F3} maxMs={values[n-1]:F3}"));
            n=0;
        }
    }
    readonly Samples residual=new("post-other"),repeats=new("inventory-repeat"),containers=new("container"),roaming=new("raid-idle"),reopens=new("inventory-reopen"),showCosts=new("actions-reopen");
    void FlushPanels(){
        if(panelWake!=null)inventoryLog.Add(panelWake.Summary());
        residual.Flush(inventoryLog);repeats.Flush(inventoryLog);containers.Flush(inventoryLog);roaming.Flush(inventoryLog);
        reopens.Flush(inventoryLog);showCosts.Flush(inventoryLog);
        priceSamples.Flush(priceLog);stableSamples.Flush(priceLog);
        priceLog.Flush(false);
        FlushRows();
        FlushCapture();
        inventoryLog.Flush(false);
    }
}
