// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;

partial class Loot {
    static bool DefaultOn(string name) {
        string value=Environment.GetEnvironmentVariable(name);
        return value!="0" && !string.Equals(value,"false",StringComparison.OrdinalIgnoreCase);
    }
    static readonly bool useDxgi=DefaultOn("LOOT_DXGI");
    static readonly bool useAdaptive=DefaultOn("LOOT_ADAPTIVE");
    static readonly bool usePrepare=DefaultOn("LOOT_PREPARE");

    async void WarmScanner(){
        if(!usePrepare)return;
        long start=Stopwatch.GetTimestamp();
        string result;
        try {
            var reserve=await System.Threading.Tasks.Task.Run(()=>{
                PrepareScanner();
                return PrepareExport();
            });
            if(IsDisposed || Disposing || last!=null)reserve.Dispose();
            else reservedExport=reserve;
            result="ready";
        } catch(Exception e){ result="skipped "+e.GetType().Name; }
        if(!IsDisposed && !Disposing)
            WriteLog(FormattableString.Invariant($"WARMUP {result} elapsed={Stopwatch.GetElapsedTime(start).TotalMilliseconds:F2}ms mainToReadyMs={Stopwatch.GetElapsedTime(bootTick).TotalMilliseconds:F2} privateDelta={PrivateBytes()-bootBytes} reservedBytes={(reservedExport==null?0:2560*1440*4)}"));
    }

    struct ScanSample {
        public long Begin,BeforeCapture,AfterRead;
        public bool Wide;
        public CaptureMode Plan;
        public Duplication.CaptureStats Device;
        public uint CpuStart,CpuEnd;
        public double Capture,Read;
        public double DeviceOpen,Allocation,Queue,Worker,Resume,Acquire,Map,Rows,Prices,Live,Tools,Result;
        public string Spike(double total,HubPerformance perf){
            if(Path==null)Path=perf.Source??"gdi";
            var end=DateTimeOffset.Now;
            var start=end.AddMilliseconds(-total);
            return FormattableString.Invariant($"SCAN SPIKE start={start:O} total={total:F2}ms {Describe(total)} queue={Queue:F2} worker={Worker:F2} resume={Resume:F2} acquire={Acquire:F2} map={Map:F2} rows={Rows:F2} prices={Prices:F2} live={Live:F2} tools={Tools:F2} result={Result:F2} gdiCalls={perf.Calls} gdiMs={perf.Milliseconds:F2} maps={perf.Maps} bytes={perf.Bytes}");
        }
        public string Path;
        public bool Slowed,Opened;
        public string Describe(double total){
            if(BeforeCapture==0 || AfterRead<BeforeCapture)return $"path={Path} open={Opened}";
            double probe=Stopwatch.GetElapsedTime(Begin,BeforeCapture).TotalMilliseconds;
            double wait=Stopwatch.GetElapsedTime(BeforeCapture,AfterRead).TotalMilliseconds;
            return $"path={Path} open={Opened} pre={probe:F2} capture={Capture:F2} read={Read:F2} dispatch={Math.Max(0,wait-Capture-Read):F2} post={Math.Max(0,total-probe-wait):F2}";
        }
    }
    struct ScanWindow {
        int copies,reuse,gdi,scaled,diagnostic,slow,opens;
        double peak;
        ScanSample worst;
        public void Add(ScanSample sample,double ms){
            if(sample.Path==null)return;
            switch(sample.Path){
                case "dxgi": copies++;break;
                case "reuse": reuse++;break;
                case "scaled": scaled++;break;
                case "diagnostic": diagnostic++;break;
                default: gdi++;break;
            }
            if(sample.Opened)opens++;
            if(sample.Slowed)slow++;
            if(ms>peak){peak=ms;worst=sample;}
        }
        public string Summary()=>peak==0?"":$" dxgi={copies} reuse={reuse} gdi={gdi} scaledGdi={scaled} diagnosticGdi={diagnostic} opens={opens} adaptive145={slow} peak={peak:F2}ms [{worst.Describe(peak)}]";
    }
    ScanWindow scanWindow;
    ScanSample sample;
}
