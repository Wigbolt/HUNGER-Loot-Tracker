// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

partial class Loot {
    [DllImport("kernel32.dll")] static extern uint GetCurrentProcessorNumber();
    [StructLayout(LayoutKind.Sequential)] struct PowerPolicy { public uint Version,Control,State; }
    [DllImport("kernel32.dll")] static extern bool GetProcessInformation(nint process,int kind,ref PowerPolicy policy,int size);
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(nint process,int kind,ref PowerPolicy policy,int size);
    static void TestPowerMode(){
        if(Environment.GetEnvironmentVariable("LOOT_TEST_NO_ECO")!="1")return;
        // Only this test process. No registry or system power plan changes.
        var policy=new PowerPolicy{Version=1,Control=1,State=0};
        SetProcessInformation(-1,4,ref policy,12);
    }
    static string PowerMode(){
        var policy=new PowerPolicy{Version=1};
        if(!GetProcessInformation(-1,4,ref policy,12))return "unknown";
        return (policy.Control&1)==0?"system":(policy.State&1)==0?"off":"on";
    }

    // Only the UI thread touches the ring. Disk writes receive immutable snapshots.
    sealed class TraceRing(string name,int keepPeaks=0){
        readonly record struct Entry(long Order,string Line,double Duration);
        readonly Queue<Entry> lines=new(128);
        readonly PriorityQueue<Entry,(double Duration,long ReverseOrder)> peaks=
            keepPeaks>0?new(keepPeaks):null;
        long sequence;
        Task writing=Task.CompletedTask;
        long next;
        bool dirty;
        public void Pump(){if(dirty && Environment.TickCount64>=next && writing.IsCompleted)Flush(false);}
        public void Add(string line)=>Add(line,0);
        public void Add(string line,double duration){
            if(lines.Count==128){
                var old=lines.Dequeue();
                // Only rank evicted details. Summaries and recent rows never appear twice.
                if(peaks!=null && old.Duration>0){
                    var priority=(old.Duration,-old.Order);
                    if(peaks.Count<keepPeaks)peaks.Enqueue(old,priority);
                    else peaks.EnqueueDequeue(old,priority);
                }
            }
            lines.Enqueue(new(++sequence,line,duration));
            dirty=true;
            if(Environment.TickCount64>=next && writing.IsCompleted)Flush(false);
        }
        public void Flush(bool final){
            if(final)writing.GetAwaiter().GetResult();
            if(!dirty)return;
            var rows=new string[lines.Count+(peaks?.Count??0)];
            int index=0;
            if(peaks!=null)
                foreach(var peak in peaks.UnorderedItems.OrderBy(p=>p.Element.Order))
                    rows[index++]=peak.Element.Line;
            foreach(var entry in lines)rows[index++]=entry.Line;
            next=Environment.TickCount64+5000;
            dirty=false;
            void Save(){
                try{
                    string dir=Path.Combine(Path.GetDirectoryName(positionFile),"Logs");
                    Directory.CreateDirectory(dir);
                    string path=Path.Combine(dir,name);
                    File.WriteAllLines(path,rows);
                    ArchiveLog(path);
                }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
            }
            if(final)Save();else writing=writing.IsCompleted?Task.Run(Save):writing.ContinueWith(_=>Save(),TaskScheduler.Default);
        }
    }
    readonly TraceRing spikes=new(HubPerformance.TraceName("slow")),fallbacks=new(HubPerformance.TraceName("gdi"));
    readonly TraceRing gpuTimes=new(HubPerformance.TraceName("gpu"));
    void RecordFallback(Rectangle rect){
        string why=wideFrame==null?hubPerf.Source??(captureIssues.Checked?"diagnostic":"disabled"):
            !new Rectangle(Point.Empty,wideFrame.Size).Contains(rect)?"outside":"uncovered";
        fallbacks.Add(FormattableString.Invariant($"{DateTimeOffset.Now:O} qpc={Stopwatch.GetTimestamp()} hz={Stopwatch.Frequency} mode={wideFrame?.Mode.ToString()??(HubOnly?"Hub":"Raid")} status={hubPerf.Source??"none"} reason={why} panel={wideFrame?.HasPanel==true} rect={rect.X},{rect.Y},{rect.Width},{rect.Height}"));
    }

    struct TickCost {
        public long Alloc,Prices,Live,Tools;
        public int Gen0,Gen1,Gen2;
        public TimeSpan Pause;
        public uint Cpu;
        public double Io;
        public static TickCost Start()=>new(){
            Alloc=GC.GetAllocatedBytesForCurrentThread(),Pause=GC.GetTotalPauseDuration(),
            Gen0=GC.CollectionCount(0),Gen1=GC.CollectionCount(1),Gen2=GC.CollectionCount(2),
            Cpu=GetCurrentProcessorNumber()
        };
    }
    TickCost cost;
    void TraceSlow(double elapsed){
        var s=sample;
        var d=s.Device;
        long allocated=GC.GetAllocatedBytesForCurrentThread()-cost.Alloc;
        double pause=(GC.GetTotalPauseDuration()-cost.Pause).TotalMilliseconds;
        string mode=timingMode==12?"inventory":timingMode==10?"container":HubOnly?"hub":"probes";
        spikes.Add(s.Spike(elapsed,hubPerf)+$" phase={(reported || ending?"result":HubOnly?"hub":"raid")}"+
            FormattableString.Invariant($" qpc={s.Begin} hz={Stopwatch.Frequency} mode={mode} source={hubPerf.Source} uiCpu={cost.Cpu}/{GetCurrentProcessorNumber()} workerCpu={s.CpuStart}/{s.CpuEnd} powerPolicy={PowerMode()}")+
            FormattableString.Invariant($" openMs={s.DeviceOpen:F3} allocMs={s.Allocation:F3} mapMax={d.MapMax:F3} gpuCopyMs={d.GpuCopy:F4} gpuSamples={d.GpuSamples} gpuSkipped={d.GpuSkipped} hr=0x{d.Hr:X8} accumulated={d.Accumulated} presentQpc={d.Presented} deltaQpc={d.Gap} query={d.Query:F3} submit={d.Submit:F3} event={d.Event} gpuWait={d.Gpu:F3} pending={d.Pending} unmap={d.Unmap:F3} probe={d.Probe:F3} drop={d.Drop:F3} release={d.Release:F3}")+
            FormattableString.Invariant($" gcPause={pause:F3} gc={GC.CollectionCount(0)-cost.Gen0}/{GC.CollectionCount(1)-cost.Gen1}/{GC.CollectionCount(2)-cost.Gen2} uiBytes={allocated} priceBytes={cost.Prices} liveBytes={cost.Live} toolBytes={cost.Tools}")+
            FormattableString.Invariant($" follow={hover.FollowMs:F3} refresh={prices.RefreshMs:F3} paint={prices.PaintMs:F3} runEnqueue={cost.Io:F3} perfEnqueue={hubPerf.FlushMs:F3}"));
    }
}
