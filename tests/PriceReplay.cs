// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Loot {
    // Test assembly only. Consecutive 2560x1440 BGRA frames at 8 fps.
    static long FixtureClock;
    static MouseButtons FixtureButtons=>MouseButtons.None;
    public static void PriceReplay(string file,string output){
        Init();
        if(Environment.GetEnvironmentVariable("LOOT_REPLAY_PREPARE")=="1")
            System.Threading.Tasks.Task.Run(PrepareScanner).GetAwaiter().GetResult();
        using var buffer=CreateCapture();
        using var input=File.OpenRead(file);
        using var worker=new Scanner();
        using var proc=Process.GetCurrentProcess();
        using var rows=new StreamWriter(output+".tsv");
        var grids=new List<int>();
        var bytes=MemoryMarshal.AsBytes(boundPixels.AsSpan());
        using(var app=new Loot()){
            app.liveFrame=buffer;
            app.hoverEnabled.Checked=false;
            app.showGain.Checked=false;
            app.scanner=worker;
            for(int i=0;input.Position<input.Length;i++){
                input.ReadExactly(bytes);
                int ms=(int)((i+.5)*125);
                if(Header(buffer,1098,674) && !Header(buffer,88,168))grids.Add(i);
                app.ReplayPanel(buffer,ms,rows);
            }
            app.liveFrame=null;
        }
        // A separate pass prevents Inspect from pre-populating the price cache.
        matches.Clear();
        data=null;
        using var test=new Loot();
        using var log=new StreamWriter(output+".csv");
        test.liveFrame=buffer;
        test.hoverEnabled.Checked=false;
        test.prices.Bounds=new Rectangle(SystemInformation.VirtualScreen.Left-1200,0,1006,1440);
#if PRICE_TRACE
        test.prices.PrepareWindow();
#endif
        int last=-10,paints=0;
        var cpu=proc.TotalProcessorTime;
        var watch=Stopwatch.StartNew();
        log.WriteLine("index,updateMs,throughPaintMs,paintMs,allocated,changed,visible,labels,total");
        foreach(int i in grids){
            input.Position=(long)i*bytes.Length;
            input.ReadExactly(bytes);
            if(i-last>2)test.DismissPrices();
            last=i;FixtureClock=100000+i*125L;
            test.visibleSlots.Clear();
            CachePixels(buffer);
            test.prices.PaintMs=0;
            string prior=test.lastContainer;
            long allocated=GC.GetAllocatedBytesForCurrentThread(),begin=Stopwatch.GetTimestamp();
            test.UpdatePrices(buffer);
            double update=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            if(test.prices.Visible)test.prices.Update();
            double elapsed=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
            if(test.prices.PaintMs>0)paints++;
            cachedFrame=null;
            long value=0;
            foreach(var tag in test.prices.shown)if(tag.qty>0)value+=tag.price;
            log.WriteLine(FormattableString.Invariant($"{i},{update:F5},{elapsed:F5},{test.prices.PaintMs:F5},{allocated},{prior!=test.lastContainer},{test.prices.Visible},{test.prices.shown.Count},{value}"));
        }
        watch.Stop();
        var cpuMs=(proc.TotalProcessorTime-cpu).TotalMilliseconds;
#if PRICE_TRACE
        test.FlushPanels();
        test.priceLog.Flush(true);
#endif
        test.hubPerf.Drain();
        test.prices.Dispose();
        test.labeled?.Dispose();
        if(paints==0 || grids.Count==0)throw new Exception("No live price paints");
        Console.WriteLine(FormattableString.Invariant($"prices={grids.Count} paints={paints} cpuMs={cpuMs:F2} wallMs={watch.Elapsed.TotalMilliseconds:F2} peakMiB={proc.PeakWorkingSet64/1048576d:F2}"));
    }
}
