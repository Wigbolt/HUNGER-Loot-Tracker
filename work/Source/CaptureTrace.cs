// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;

partial class Loot {
    [ThreadStatic] static RecognitionCost recognition;
    static long RecognitionClock()=>recognition.active?Stopwatch.GetTimestamp():0;
    struct RecognitionCost {
        public bool active;
        public long items,quantity,coins,storage;
        public int hits,misses;
        public string Describe(){
            double k=1000d/Stopwatch.Frequency;
            return FormattableString.Invariant($" bagMatch={items*k:F4} bagQty={quantity*k:F4} pouch={coins*k:F4} slingBox={storage*k:F4} matchHits={hits} matchMisses={misses}");
        }
    }
    struct JobTiming {
        public long Enqueue,Previous,Wake,Start,End;
        public int Depth;
        public double Cpu;
        public double Delay=>Stopwatch.GetElapsedTime(Enqueue,Start).TotalMilliseconds;
        public string Describe(long resumed)=>FormattableString.Invariant(
            $"queued={Enqueue} previous={Previous} wake={Wake} start={Start} end={End} depth={Depth} idleMs={(Previous>0?Math.Max(0,Stopwatch.GetElapsedTime(Previous,Enqueue).TotalMilliseconds):0):F4} delayMs={Delay:F4} workMs={Stopwatch.GetElapsedTime(Start,End).TotalMilliseconds:F4} resumeMs={Stopwatch.GetElapsedTime(End,resumed).TotalMilliseconds:F4} cpuMs={Cpu:F4} cpuStatus={(Bench==null?"off":Cpu<0?"unavailable":"coarse")}");
    }
    sealed partial class Scanner {
        public JobTiming captureJob,readJob;
        public RecognitionCost lastRead;
        public double glyphWait,panelRead,gearRead;
        long woke,finished;
        JobTiming Queued()=>new(){Depth=work.Count,Enqueue=Stopwatch.GetTimestamp()};
        void StartJob(ref JobTiming job){
            job.Previous=finished;
            job.Wake=woke;
            job.Start=Stopwatch.GetTimestamp();
        }
    }

    readonly Samples idleResult=new("raid-idle-result-probe"),idleLocation=new("raid-idle-location-probe"),
        idleHud=new("raid-idle-hud-change"),idleOther=new("raid-idle-other"),idleHover=new("raid-idle-hover");
    void CaptureTrace(double total,bool panel){
        if(!sample.Wide || scanner==null)return;
        var job=scanner.captureJob;
        var d=sample.Device;
        bool idle=!panel && !HubOnly && !reported && !ending && timingMode==0 && wideFrame!=null;
        var mode=sample.Plan;
        var group=hoverSample?idleHover:hud.Commits!=panelMeter.beforeCommits?idleHud:
            (mode&CaptureMode.Locate)!=0?idleLocation:
            (mode&(CaptureMode.Death|CaptureMode.Extraction))!=0?idleResult:idleOther;
        if(idle)group.Add(total,captureLog);
        if(!(idle && total>=idleLimit) && d.Map<mapLimit && job.Delay<queueLimit &&
           !(panel && (scanner.readJob.Delay>=queueLimit || total>=(panelMeter.full?repeatLimit:containerLimit))))return;
        string why=idle?group.Name:panel?(panelMeter.full?"inventory":"container"):reported?"result":"other";
        string text=FormattableString.Invariant($"qpc={sample.Begin} hz={Stopwatch.Frequency} totalMs={total:F4} group={why} flags={(int)mode} source={hubPerf.Source} bytes={hubPerf.Bytes} pixels={hubPerf.Bytes/4} maps={hubPerf.Maps} acquire={d.Acquire:F4} submit={d.Submit:F4} map={d.Map:F4} mapMax={d.MapMax:F4} rows={d.Rows:F4} unmap={d.Unmap:F4} release={d.Release:F4} drop={d.Drop:F4} accumulated={d.Accumulated} gpuSamples={d.GpuSamples} gpuMs={d.GpuCopy:F4} result={sample.Result:F4} commits={hud.Commits-panelMeter.beforeCommits} uploads={hud.Uploads-panelMeter.beforeUploads} captureJob ")+job.Describe(wideEnd);
        if(panel)text+=" panelJob "+scanner.readJob.Describe(sample.AfterRead)+
            FormattableString.Invariant($" glyphWait={scanner.glyphWait:F4} panelRead={scanner.panelRead:F4} gearRead={scanner.gearRead:F4}")+scanner.lastRead.Describe();
        captureLog.Add(text);
    }
    void FlushCapture(){
        idleResult.Flush(captureLog);idleLocation.Flush(captureLog);idleHud.Flush(captureLog);
        idleHover.Flush(captureLog);idleOther.Flush(captureLog);
        captureLog.Flush(false);
    }
}
