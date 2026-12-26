// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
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
    sealed record PanelResult(bool Full,string Label,Reading Reading,GearScan Gear=null,bool FromPouch=false);
    [ThreadStatic] static Dictionary<int,Tuple<ulong,Product>> localMatches;
    [ThreadStatic] static Dictionary<(int,int,bool),Counter> counters;
    readonly record struct Counter(uint[] Mask,int Amount,DigitSets Templates);

    // Coin OCR uses Ink (>158 in every RGB channel) at every scale. Preserve all
    // 47 bits in each row, including the final column that terminates a number.
    static void CoinMask(int[] pixels,int start,Span<uint> mask){
        static uint Eight(ref int pixel){
            var v=Vector256.LoadUnsafe(ref pixel).AsByte();
            var limit=Vector256.Create((byte)158);
            var dark=Avx2.CompareEqual(Avx2.Max(v,limit),limit).AsUInt32();
            return Vector256.ExtractMostSignificantBits(
                Avx2.CompareEqual(dark & Vector256.Create(0xffffffu),Vector256<uint>.Zero));
        }
        for(int j=0,p=start;j<29;j++,p+=2560){
            if(Avx2.IsSupported){
                mask[2*j]=Eight(ref pixels[p]) | Eight(ref pixels[p+8])<<8 |
                    Eight(ref pixels[p+16])<<16 | Eight(ref pixels[p+24])<<24;
                // Overlap one pixel so the last load ends inside the crop.
                mask[2*j+1]=Eight(ref pixels[p+32]) | Eight(ref pixels[p+39])<<7;
            }else{
                ulong row=0;
                for(int i=0;i<47;i++){
                    int c=pixels[p+i];
                    if((c&255)>158 && (c>>8&255)>158 && (c>>16&255)>158)row|=1UL<<i;
                }
                mask[2*j]=(uint)row;
                mask[2*j+1]=(uint)(row>>32);
            }
        }
    }

    static int CachedAmount(Bitmap b,int x,int y,bool coin) {
        // On native scan buffers Amount already checks the complete 26x23 mask
        // in PackedRead. Avoid rebuilding the same mask one pixel at a time.
        bool packed=coin && ReferenceEquals(b,cachedFrame) && (uint)x<=2560-47 && (uint)y<=1440-29;
        if(counters==null || (!packed && ScaledInput(b)) || (!coin && Avx2.IsSupported && ReferenceEquals(b,cachedFrame)))
            return Amount(b,x,y,coin);
        Span<uint> ink=stackalloc uint[packed?58:coin?47:26];
        if(packed)CoinMask(scanPixels,y*2560+x,ink);
        else for(int i=0;i<ink.Length;i++) {
            uint column=0;
            for(int j=0;j<(coin?29:23);j++) column=(column<<1)|(Ink(b,x+i,y+j)?1u:0);
            ink[i]=column;
        }
        var key=(x,y,coin);
        var templates=digitSets;
        if(counters.TryGetValue(key,out var previous) && ReferenceEquals(previous.Templates,templates) &&
           ink.SequenceEqual(previous.Mask))return previous.Amount;
        int n=Amount(b,x,y,coin);
        var mask=previous.Mask?.Length==ink.Length?previous.Mask:new uint[ink.Length];
        ink.CopyTo(mask);
        counters[key]=new(mask,n,templates);
        return n;
    }

    // One owner for the GPU context and frame. No UI callbacks on this thread.
    sealed partial class Scanner : IDisposable {
        readonly BlockingCollection<Action> work=new(1);
        readonly Thread thread;
        public double ReadMs;
        volatile bool release;
        int discardFrame;
        public void Invalidate(bool close=true){
            Interlocked.Exchange(ref discardFrame,1);
            if(close)release=true;
        }
        public Task SuspendCapture(){
            var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            if(!work.TryAdd(()=>{
                try{PauseCapture();done.SetResult();}
                catch(Exception e){done.SetException(e);}
            }))done.SetException(new InvalidOperationException("Scanner busy"));
            return done.Task;
        }
        void ReleaseDevice(){
            release=false;
            CloseWide();
        }
        void PauseCapture(){
            wideVersion=-1;
            wideGpu?.Pause();
        }
        void CheckIdle(long idle){
            if(release || idle>=60000){ReleaseDevice();return;}
            if(idle<20000 || wideGpu==null || wideGpu.Paused)return;
            if(wide==null || (wide.Mode & (CaptureMode.Raid|CaptureMode.Report))!=CaptureMode.Raid){
                ReleaseDevice();
                return;
            }
            PauseCapture();
        }
        int epoch=-1;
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
                    if(received)woke=Stopwatch.GetTimestamp();
                    // Reopening D3D for every brief inventory gap cost over 100ms.
                    // Keep the device warm, never the old panel image.
                    CheckIdle(Environment.TickCount64-lastJob);
                    if(received){job();finished=Stopwatch.GetTimestamp();lastJob=Environment.TickCount64;}
                }
            }
            finally { CloseWide(); wide?.Dispose(); }
        }
        public double CacheMs,PanelCpu;
        public Task<PanelResult> Read(Bitmap frame,bool full,int version,UInt128 labels=default,int knownCapacity=0){
            var done=new TaskCompletionSource<PanelResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var timing=Queued();
            work.Add(()=>{
                StartJob(ref timing);
                glyphWait=panelRead=gearRead=0;
                recognition=new RecognitionCost{active=true};
                PanelResult result=null;
                try {
                    if(epoch!=version){localMatches.Clear();counters.Clear();epoch=version;}
                    long cpu=ThreadCpu();
                    long readStart=Stopwatch.GetTimestamp();
                    CachePixels(frame);
                    CacheMs=Stopwatch.GetElapsedTime(readStart).TotalMilliseconds;
                    bool header=Header(frame,full?88:1098,full?168:674);
                    if(header || (!full && ExposedBag(frame,knownCapacity))){
                        string label;
                        Reading reading;
                        long request=Stopwatch.GetTimestamp();
                        lock(glyphs){
                            long entered=Stopwatch.GetTimestamp();
                            glyphWait=Stopwatch.GetElapsedTime(request,entered).TotalMilliseconds;
                            label=ReadPanel(frame,full?12:10,out reading,labels);
                            long gear=Stopwatch.GetTimestamp();
                            panelRead=Stopwatch.GetElapsedTime(entered,gear).TotalMilliseconds;
                            // Ownership of the result passes to the UI exactly once via done.
                            if(header || (reading.capacity==knownCapacity && ContainerStartGrid(frame,reading) &&
                                          !GearCoversBag(frame,knownCapacity)))
                                result=new(full,label,reading,full && reading.valid?InspectGear(frame,true):null,!header);
                            gearRead=Stopwatch.GetElapsedTime(gear).TotalMilliseconds;
                        }
                    }
                    ReadMs=Stopwatch.GetElapsedTime(readStart).TotalMilliseconds;
                    PanelCpu=CpuDelta(cpu);
                } catch(Exception e){done.SetException(e);return;}
                finally { lastRead=recognition;recognition.active=false;cachedFrame=null;scanPixels=null; }
                timing.Cpu=PanelCpu;timing.End=Stopwatch.GetTimestamp();readJob=timing;
                done.SetResult(result);
            });
            return done.Task;
        }
        public void Dispose(){work.CompleteAdding();thread.Join();work.Dispose();}
    }
}
