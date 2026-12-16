// SPDX-License-Identifier: GPL-3.0-only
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
            await System.Threading.Tasks.Task.Run(PrepareScanner);
            result="ready";
        } catch(Exception e){ result="skipped "+e.GetType().Name; }
        if(!IsDisposed && !Disposing)
            WriteLog($"WARMUP {result} elapsed={Stopwatch.GetElapsedTime(start).TotalMilliseconds:F2}ms");
    }

    struct ScanSample {
        public long Begin,BeforeCapture,AfterRead;
        public double Capture,Read;
        public string Path;
        public bool Slowed,Opened;
        public string Describe(double total){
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
