// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Loot {
    readonly Cadence cadence=new();
    sealed class Cadence {
        readonly bool enabled;
        int quiet;
        Point last;
        public Cadence(bool? allow=null){enabled=allow??useAdaptive;}
        public void Reset()=>quiet=0;
        public int Delay(bool full,bool settled,Point cursor){
            quiet=enabled && full && settled && cursor==last ? Math.Min(8,quiet+1) : 0;
            last=cursor;
            return !full?65:quiet==8?145:118;
        }
    }

    bool scanning;
    int generation;
    Scanner scanner;
    sealed record PanelResult(bool Full,string Label,Reading Reading);
    [ThreadStatic] static Dictionary<int,Tuple<ulong,Product>> localMatches;
    [ThreadStatic] static Dictionary<(int,int,bool),Counter> counters;
    sealed record Counter(uint[] Columns,int Amount);
    static int CachedAmount(Bitmap b,int x,int y,bool coin) {
        if(counters==null || ScaledInput(b)) return Amount(b,x,y,coin);
        Span<uint> ink=stackalloc uint[coin?47:26];
        for(int i=0;i<ink.Length;i++) {
            uint column=0;
            for(int j=0;j<(coin?29:23);j++) column=(column<<1)|(Ink(b,x+i,y+j)?1u:0);
            ink[i]=column;
        }
        var key=(x,y,coin);
        if(counters.TryGetValue(key,out var previous) && ink.SequenceEqual(previous.Columns))
            return previous.Amount;
        int n=Amount(b,x,y,coin);
        counters[key]=new(ink.ToArray(),n);
        return n;
    }

    // One owner for the GPU context and frame. No UI callbacks on this thread.
    sealed class Scanner : IDisposable {
        readonly BlockingCollection<Action> work=new(1);
        readonly Thread thread;
        Duplication gpu;
        bool enable=useDxgi;
        public double CaptureMs,ReadMs;
        public bool Opened;
        public bool Copied,Reused;
        volatile Bitmap lastFrame;
        bool lastFull;
        volatile bool release;
        public void Invalidate(bool close=false){
            lastFrame=null;
            if(close)release=true;
        }
        void ReleaseDevice(){
            gpu?.Dispose();
            gpu=null;
            lastFrame=null;
            release=false;
        }
        public string Error;
        int epoch=-1,lastVersion;
        public Scanner(){
            thread=new Thread(Run){IsBackground=true,Name="Loot panels"};
            thread.Start();
        }
        void Run(){
            localMatches=new();
            counters=new();
            try {
                long lastJob=Environment.TickCount64;
                while(!work.IsCompleted){
                    bool received=work.TryTake(out var job,1000);
                    // Reopening D3D for every brief inventory gap cost over 100ms.
                    // Keep the device warm, never the old panel image.
                    if(release || Environment.TickCount64-lastJob>=20000)ReleaseDevice();
                    if(received){job();lastJob=Environment.TickCount64;}
                    else lastFrame=null;
                }
            }
            finally { gpu?.Dispose(); }
        }
        bool Copy(Bitmap frame,bool mayReuse) {
            if(!enable || !ReferenceEquals(frame,boundFrame))return false;
            try {
                Opened=gpu==null;
                gpu??=new Duplication(new Size(2560,1440));
                var state=gpu.Capture(boundPixels);
                if(state==Duplication.Status.Protected) throw new InvalidOperationException("Protected frame");
                Reused=mayReuse && (state==Duplication.Status.Unchanged || state==Duplication.Status.PointerOnly);
                return state==Duplication.Status.Copied;
            } catch(Exception e) {
                Error=e.Message;
                gpu?.Dispose(); gpu=null; enable=false;
                return false;
            }
        }
        public Task<PanelResult> Read(Bitmap frame,bool full,int version,Action fallback=null,bool native=false){
            var done=new TaskCompletionSource<PanelResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            work.Add(()=>{
                PanelResult result=null;
                try {
                    if(epoch!=version){localMatches.Clear();counters.Clear();epoch=version;}
                    long captureStart=Stopwatch.GetTimestamp();
                    Opened=Reused=false;
                    bool reusable=ReferenceEquals(lastFrame,frame) && lastFull==full && lastVersion==version;
                    lastFrame=null;
                    Copied=native && Copy(frame,reusable);
                    if(Copied || Reused){lastFrame=frame;lastFull=full;lastVersion=version;}
                    else fallback?.Invoke();
                    long readStart=Stopwatch.GetTimestamp();
                    CaptureMs=Stopwatch.GetElapsedTime(captureStart,readStart).TotalMilliseconds;
                    CachePixels(frame);
                    if(Header(frame,full?88:1098,full?168:674)){
                        string label;
                        Reading reading;
                        lock(glyphs)label=ReadPanel(frame,full?12:10,out reading);
                        result=new(full,label,reading);
                    }
                    ReadMs=Stopwatch.GetElapsedTime(readStart).TotalMilliseconds;
                } catch(Exception e){lastFrame=null;done.SetException(e);return;}
                finally { cachedFrame=null;scanPixels=null; }
                done.SetResult(result);
            });
            return done.Task;
        }
        public void Dispose(){work.CompleteAdding();thread.Join();work.Dispose();}
    }
}
