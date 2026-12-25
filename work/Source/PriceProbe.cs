// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Collections.Generic;

partial class Loot {
    static double Limit(string key,double normal)=>Bench!=null &&
        int.TryParse(Environment.GetEnvironmentVariable("LOOT_"+key+"_MS"),out int n) && n>=1 && n<=1000?n:normal;
    static readonly double priceLimit=Limit("PRICE",5),repeatLimit=Limit("REPEAT",8),
        containerLimit=Limit("CONTAINER",10),idleLimit=Limit("IDLE",8),
        mapLimit=Limit("MAP",5),queueLimit=Limit("QUEUE",3);
    readonly TraceRing priceLog=new(HubPerformance.TraceName("prices"),keepPeaks:64);
    readonly TraceRing captureLog=new(HubPerformance.TraceName("capture"));
    readonly PriceProbe pricing=new();
    [ThreadStatic] static PriceProbe pp;
    enum Part { Prep,Grid,Match,Qty,Overlap,Hint,Confirm,Compare,Labels,Craft,Layout,Position,
        Visibility,Invalidate,Paint,Fonts,Bitmap,Totals,TotalFrame,TotalCaption,TotalMoney,CraftLayout,CraftPaint,ResourceInit,Log,ExportCopy,ExportDraw,Count }
    readonly struct PriceStep:IDisposable {
        readonly PriceProbe meter;
        readonly Part old;
        public PriceStep(Part part){meter=pp;old=meter?.Enter(part)??Part.Prep;}
        public void Dispose()=>meter?.Exit(old);
    }
    sealed class PriceProbe {
        readonly long[] ticks=new long[(int)Part.Count],inclusive=new long[(int)Part.Count],
            memory=new long[(int)Part.Count],inclusiveBytes=new long[(int)Part.Count],
            startBytes=new long[(int)Part.Count],started=new long[(int)Part.Count];
        Part part;
        public readonly PriceSlots slots=new();
        long begin,prior,bytes;
        public int hits,misses,visible,recognized,occluded,changed,same,added,removed;
        public bool full,partial;
        Rectangle bounds;
        bool shown;
        public void Start(PriceLayer layer){
            slots.Begin();
            Array.Clear(ticks);Array.Clear(inclusive);Array.Clear(memory);Array.Clear(inclusiveBytes);
            hits=misses=visible=recognized=occluded=changed=same=added=removed=0;
            full=partial=false;bounds=layer.Bounds;shown=layer.Visible;
            pp=this;part=Part.Prep;
            bytes=GC.GetAllocatedBytesForCurrentThread();
            startBytes[0]=bytes;
            started[0]=prior=begin=Stopwatch.GetTimestamp();
        }
        Part Charge(Part next){
            long now=Stopwatch.GetTimestamp(),b=GC.GetAllocatedBytesForCurrentThread();
            var old=part;
            ticks[(int)old]+=now-prior;memory[(int)old]+=b-bytes;
            bytes=b;prior=now;part=next;
            return old;
        }
        public Part Enter(Part next){
            var old=Charge(next);started[(int)next]=prior;startBytes[(int)next]=bytes;return old;
        }
        public void Exit(Part old){
            var child=Charge(old);
            inclusive[(int)child]+=prior-started[(int)child];
            inclusiveBytes[(int)child]+=bytes-startBytes[(int)child];
        }
        public void End(Loot app){
            pp=null;Charge(Part.Prep);
            double ms=Stopwatch.GetElapsedTime(begin,prior).TotalMilliseconds;
            var layer=app.prices;
            app.SavePriceRow(new(begin,ms,visible,recognized,changed,same,added,removed,occluded,
                hits,misses,full,partial,!shown && layer.Visible,shown && !layer.Visible,
                bounds.Location!=layer.Location,bounds.Size!=layer.Size));
            app.priceSamples.Add(ms,app.priceLog);
            if(!full && !partial && shown==layer.Visible && shown && same>0 && changed+removed+added==0)
                app.stableSamples.Add(ms,app.priceLog);
            if(ms<priceLimit && !full && !partial && shown==layer.Visible)return;
            var s=new StringBuilder(600);
            s.Append(FormattableString.Invariant($"qpc={begin} hz={Stopwatch.Frequency} totalMs={ms:F4} visibleSlots={visible} recognizedSlots={recognized} changedSlots={changed} unchangedSlots={same} newSlots={added} removedSlots={removed} occludedSlots={occluded} priceCacheHits={hits} priceCacheMisses={misses} fullRepaint={full} partialRepaint={partial} windowShown={!shown && layer.Visible} windowHidden={shown && !layer.Visible} windowMoved={bounds.Location!=layer.Location} windowResized={bounds.Size!=layer.Size} exclusiveMs/inclusiveMs/bytes/inclusiveBytes"));
            for(int j=0;j<ticks.Length;j++)if(ticks[j]>0 || inclusive[j]>0)
                s.Append(FormattableString.Invariant($" {(Part)j}={ticks[j]*1000d/Stopwatch.Frequency:F4}/{(j==0?ms:inclusive[j]*1000d/Stopwatch.Frequency):F4}/{memory[j]}/{(j==0?bytes-startBytes[0]:inclusiveBytes[j])}"));
            app.priceLog.Add(s.ToString(),ms>=priceLimit?ms:0);
        }
    }
    readonly Samples priceSamples=new("prices"),stableSamples=new("prices-stable");
    partial class PriceLayer {
        // OnPaint can run after PriceProbe.End, or re-enter through an HWND operation.
        // Times are inclusive. Format only on the existing slow-paint path.
        struct PaintTiming {
            public bool Slide,Cold,Show,Hub,Failed;
            public double Prepare,Present,Upload,Commit,ShowWindow,HideWindow,Draw,Card;
            public readonly string Describe(bool craft,bool motion,int rows,double jit,double pause){
                string path=Failed?"fallback":Slide?"slide":Hub?"hub":"raster";
                return FormattableString.Invariant($"path={path} rows={rows} craft={craft} motion={motion} coldSlide={Cold} showSlide={Show} prepareMs={Prepare:F3} presentMs={Present:F3} uploadMs={Upload:F3} commitMs={Commit:F3} showMs={ShowWindow:F3} hideMs={HideWindow:F3} drawMs={Draw:F3} cardMs={Card:F3} threadJitMs={jit:F3} processPauseMs={pause:F3}");
            }
        }
        PaintTiming paintTiming;
        void DrawTimed(Graphics g){
            long start=Stopwatch.GetTimestamp();
            PaintPrices(g,true);
            paintTiming.Draw+=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        public Action<string,double> PaintTrace;
        long requested;
        public void RequestPaint(bool partial){
            if(requested==0)requested=Stopwatch.GetTimestamp();
            if(pp!=null){pp.partial|=partial;pp.full|=!partial;}
        }
        protected override void WndProc(ref System.Windows.Forms.Message m){
            if(m.Msg!=15 || PaintTrace==null){base.WndProc(ref m);return;}
            long start=Stopwatch.GetTimestamp(),pending=requested,b=GC.GetAllocatedBytesForCurrentThread();
            double before=PaintMs;
            requested=0;
            using(new PriceStep(Part.Paint))base.WndProc(ref m);
            long end=Stopwatch.GetTimestamp(),used=GC.GetAllocatedBytesForCurrentThread()-b;
            double ms=Stopwatch.GetElapsedTime(start,end).TotalMilliseconds;
            if(pending!=0 || ms>=priceLimit){
                // Preserve slow window paints even when OnPaint itself was fast.
                double peak=ms>=SlowMs?ms:0;
                string detail=peak>0?FormattableString.Invariant($" onPaintMs={PaintMs-before:F4} window={Width}x{Height}"):"";
                PaintTrace(FormattableString.Invariant($"paintQpc={start} requestQpc={pending} sync={pp!=null} paintMs={ms:F4} requestToPaintEndMs={(pending==0?0:Stopwatch.GetElapsedTime(pending,end).TotalMilliseconds):F4} bytes={used}{detail}"),peak);
            }
        }
    }
}
