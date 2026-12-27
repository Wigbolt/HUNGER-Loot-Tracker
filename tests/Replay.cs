// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Test assembly only. Never starts the launcher, hotkeys or network check.
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Replay
{
    [STAThread]
    static void Main(string[] args)
    {
        FixtureInput.GuardBenchmark();
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.Length==3 && args[0]=="--prices"){Loot.PriceReplay(args[1],args[2]);return;}
        Loot.ReplayVideo(args[0],args[1],int.Parse(args[2]),args[3],args.Length>4?args[4]:"",args.Length>5?int.Parse(args[5]):0,args.Length>6?int.Parse(args[6]):0,args.Length>7?args[7]:"");
    }
}

partial class Loot
{
    static Loot() { positionFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"position.txt"); }

    static bool ReadFrame(Stream stream,byte[] buffer)
    {
        int offset=0;
        while(offset<buffer.Length) {
            int read=stream.Read(buffer,offset,buffer.Length-offset);
            if(read==0) {
                if(offset!=0) throw new InvalidDataException("Truncated raw frame");
                return false;
            }
            offset+=read;
        }
        return true;
    }

    public static void ReplayVideo(string ffmpeg,string video,int fps,string output,string cursorFile,int offset=0,int duration=0,string hints="")
    {
        if(offset<0 || duration<0 || fps<0 || fps>240)throw new ArgumentOutOfRangeException();
        var probe=new ProcessStartInfo(ffmpeg){RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};
        foreach(string arg in new[]{"-nostdin","-hide_banner","-i",video})probe.ArgumentList.Add(arg);
        Size size;
        using(var info=Process.Start(probe)){
            var match=Regex.Match(info.StandardError.ReadToEnd(),@"Video: [^\r\n]*? (\d{3,5})x(\d{3,5})[ ,]");
            info.WaitForExit();
            if(!match.Success)throw new InvalidDataException("No video geometry");
            size=new Size(int.Parse(match.Groups[1].Value),int.Parse(match.Groups[2].Value));
        }
        bool corpus=cursorFile=="--record";
        bool native=size==new Size(2560,1440);
        scale=DisplayScale(size);
        if(scale==0)throw new InvalidDataException("Unsupported display");
        viewLeft=ViewLeft(size,scale);
        Init();
        using var worker=Environment.GetEnvironmentVariable("LOOT_REPLAY_WORKER")=="1"?new Scanner():null;
        var pixels=new byte[checked(size.Width*size.Height*4)];
        var bound=worker==null || !native?null:new int[2560*1440];
        var pin=GCHandle.Alloc((object)bound??pixels,GCHandleType.Pinned);
        try {
            using(var app=new Loot())
            using(var raw=new Bitmap(size.Width,size.Height,size.Width*4,System.Drawing.Imaging.PixelFormat.Format32bppArgb,pin.AddrOfPinnedObject()))
            using(var rows=new StreamWriter(output))
            using(var outcomes=corpus || cursorFile=="--death"?new StreamWriter(Path.Combine(Path.GetDirectoryName(output),"results.tsv")):null) {
                if(outcomes!=null) outcomes.WriteLine("ms\tdeath\tfailed\textracted\tminutes"+(corpus?"\tarrival\tmap":""));
                else if(cursorFile=="--bag") app.SeedBagRecording();
                else if(cursorFile=="--duo") app.replayDuo=app.replayTooltip=true;
                else if(cursorFile=="--tooltip") app.replayTooltip=true;
                else if(cursorFile.Length>0) app.replayCursor=File.ReadAllLines(cursorFile);
                app.showGain.Checked=false;
                app.hoverEnabled.Checked=false;
                app.preparedDisplay=size;
                if(hints.Length>0)app.videoHints=File.ReadAllLines(hints).Select(s=>s.Split(',').Select(int.Parse).ToArray()).ToArray();
                app.scanner=worker;
                // Opt in for paired runs. Keep historical cold replay timings comparable.
                if(Environment.GetEnvironmentVariable("HB_REPLAY_PREPARE")=="1")
                    System.Threading.Tasks.Task.Run(PrepareScanner).GetAwaiter().GetResult();
                if(bound!=null)BindFrame(raw,bound);
                rows.AutoFlush=true;
                rows.WriteLine("ms\tpanel\tloot\tcoins\tkey\ttags\tunknown\tloading\tstacks\titems\thover\tmicros\tvalid"+(corpus?"\tbytes\tgeometryUs\tbox\tmissing\ttitle\tprotected":"")+"\taccepted\tchanged\treason");
                var startInfo=new ProcessStartInfo(ffmpeg){RedirectStandardOutput=true,UseShellExecute=false,CreateNoWindow=true};
                void Args(params string[] values){foreach(var value in values)startInfo.ArgumentList.Add(value);}
                Args("-nostdin","-v","error","-xerror","-threads","6","-ss",(offset/1000d).ToString(),"-i",video,
                    "-map","0:v:0","-an","-sn");
                if(fps==0)Args("-frames:v","1");
                else {
                    if(duration>0)Args("-t",(duration/1000d).ToString());
                    Args("-vf","fps="+fps);
                }
                Args("-pix_fmt","bgra","-f","rawvideo","pipe:1");
                Console.WriteLine($"Source {size.Width}x{size.Height} zoom={scale} left={viewLeft} container={ContainerOffset(size)}");
                int index=0, panels=0;
                using(var counters=new ReplayPerformance(output))
                using(var process=Process.Start(startInfo)) {
                    counters.Start(process);
                    using(var pipe=process.StandardOutput.BaseStream) {
                        while(ReadFrame(pipe,pixels)) {
                            if(bound!=null)Buffer.BlockCopy(pixels,0,bound,0,pixels.Length);
                            int ms=offset+(fps==0?0:(int)((index+.5)*1000/fps));
                            index++;
                            FixtureInput.VideoTime=100000L+ms;
                            long startGeo=Stopwatch.GetTimestamp();
                            using var normalized=native?null:NormalizeShot(raw);
                            var frame=normalized??raw;
                            frame.Tag=scale==1 && ContainerOffset(size)==0?null:(object)size;
                            app.liveFrame=frame;
                            app.geometryUs=(long)Stopwatch.GetElapsedTime(startGeo).TotalMicroseconds;
                            if(outcomes!=null) app.ReplayResult(frame,ms,outcomes,raw,corpus);
                            if(app.replayDuo && ms>=696000 && ms<699000) {
                                using(var tile=frame.Clone(new Rectangle(2058,220,318,24),frame.PixelFormat))
                                    File.AppendAllText(Path.Combine(Path.GetDirectoryName(output),"party.tsv"),
                                        ms+"\t"+ReadParty(tile)+Environment.NewLine);
                            }
                            if(app.ReplayPanel(frame,ms,rows,corpus)) panels++;
                            counters.Sample(index,panels);
                            if(fps>0 && index%(60*fps)==0) Console.WriteLine("{0}s / {1} panel frames / {2}c",index/fps,panels,app.loot);
                        }
                    }
                    process.WaitForExit();
                    counters.Sample(index,panels,true);
                    if(process.ExitCode!=0 || index==0 || (!corpus && (panels==0 || app.start==null)))
                        throw new InvalidDataException("Decode failed or no usable starting inventory");
                }
                Console.WriteLine("Scanned {0} frames, {1} panels. Last value {2}c",index,panels,app.loot);
                app.liveFrame=null;
            }
        } finally { pin.Free(); }
    }

    // This clip begins in the field. Its matching pre-clip baseline log lists
    // an empty five-slot bag, no cash, and only the Silver Pocket equipped.
    void SeedBagRecording()
    {
        data=new Reading { valid=true,full=true,capacity=5,lockboxVisible=true,slingVisible=true,coins=new int[3] };
        data.equipped.Add(new Entry { slot=9,item=products.Find(p=>p.name=="Silver Pocket"),count=1,bounds=GearBounds(true,9) });
        if(data.equipped[0].item==null || !Accept(data)) throw new InvalidDataException("Missing bag replay baseline");
        Sections(data);
        origin="AUTO";
        Display("Pre-clip inventory");
        SetBase();
    }

    // Keep result frames separate, so they cannot affect panel timings or counts.
    Bitmap videoSource;
    void VideoCopy(Graphics g,int x,int y,int tx,int ty,Size size){
        var area=new Rectangle(x,y,size.Width,size.Height);
        if(!new Rectangle(Point.Empty,videoSource.Size).Contains(area))
            throw new InvalidDataException("Tile outside video");
        g.DrawImage(videoSource,new Rectangle(tx,ty,size.Width,size.Height),area,GraphicsUnit.Pixel);
    }
    void ReplayResult(Bitmap frame,int ms,StreamWriter outcomes,Bitmap source,bool corpus){
        videoSource=source;
        int death,footer,minutes=-1;
        if(source.Size==frame.Size){
            using var middle=frame.Clone(DeathArea,frame.PixelFormat);
            using var bottom=frame.Clone(ExtractionArea,frame.PixelFormat);
            death=IsDeathScreen(middle)?1:0;
            footer=IsExtractionScreen(bottom)?1:FailedBanner(bottom)?3:0;
            if(footer==3){using var time=frame.Clone(TimeArea,frame.PixelFormat);minutes=ReadMinutes(time,true);}
        }else{
            // The death banner, bottom left status and timer use different
            // origins. Route the native frame through the production tile reader.
            death=ReadDetail(DeathArea,b=>IsReturning(b)?2:IsDeathScreen(b)?1:0);
            footer=ReadDetail(ExtractionArea,b=>IsExtractionScreen(b)?1:FailedBanner(b)?3:0);
            if(footer==3){
                using var tile=new Bitmap(TimeArea.Width,TimeArea.Height);
                minutes=ReadRaidTile(TimeArea,tile,b=>ReadMinutes(b,true),-1);
            }
        }
        var arrival=corpus?WindowArrival(source):default;
        outcomes.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}{5}",ms,death==1?1:0,
            footer==3?1:0,footer==1?1:0,minutes,corpus?$"\t{arrival.Kind}\t{arrival.Map}":"");
    }

    readonly ContainerMemory replayMemory=new();
    List<TagPrice> replayTags=new List<TagPrice>();
    Entry lastHighlighted;
    bool replayTooltip,replayDuo;
    int previousPanelMs=-1000;
    // Older builds don't have the counter-occlusion fallback. Keep one
    // replay implementation for comparing those builds to current source.
    static readonly System.Reflection.MethodInfo hoverQuantity=typeof(Loot).GetMethod("HoverQuantity",
        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    string[] replayCursor=new string[0];
    // Test the grid and highlighted-slot recognizers, not wall-clock WinForms dwell.
    string ReplayHover(Bitmap frame,bool full,int ms)
    {
        foreach(string record in replayCursor) {
            var fields=record.Split(',');
            if(ms<int.Parse(fields[0]) || ms>=int.Parse(fields[1])) continue;
            var point=new Point(int.Parse(fields[2]),int.Parse(fields[3]));
            int columns=full?12:10;
            int x=full?107:1116,y=full?224:731;
            int col=(point.X-x)/112,row=(point.Y-y)/112;
            int slot=row*columns+col+1;
            x+=col*112; y+=row*112;
            Entry prior=lastHighlighted!=null && lastHighlighted.bounds.Contains(point)?lastHighlighted:
                data==null || data.full!=full?null:data.slots.Find(e=>e.item!=null && e.bounds.Contains(point));
            var item=Filled(frame,x,y,106)?CachedMatch(frame,x,y,columns*100+slot-1):null;
            Entry selected=null;
            if(item!=null) {
                int qty=item.max==1
                    ?1:Amount(frame,x+74,y+77,false);
                selected=new Entry{item=item,slot=slot,count=CheckedCount(item,qty),bounds=new Rectangle(x,y,106,106)};
            } else selected=HighlightedSlot(frame,full,point,prior,new HoverProbe());
            if(hoverQuantity!=null) selected=(Entry)hoverQuantity.Invoke(null,new object[]{selected,prior,point});
            lastHighlighted=selected;
            return slot+"="+(selected==null?"?":selected.item.name+"*"+selected.count);
        }
        lastHighlighted=null;
        return "";
    }

    long geometryUs;
    int[][] videoHints=Array.Empty<int[]>();
    string ReadRecordedTitle(Bitmap frame,int ms){
        foreach(var h in videoHints){
            if(ms<h[0] || ms>=h[1])continue;
            var slot=new Rectangle(h[2],h[3],106,106);
            var family=TitleFamily(frame,slot.X,slot.Y);
            if(family==null)continue;
            using var tile=frame.Clone(TitleRegion(slot),frame.PixelFormat);
            var entry=VerifyTitle(frame,slot,slot.X,slot.Y,family,TitleInk(tile),FixtureInput.Now);
            titleWork?.Wait();
            if(entry==null)continue;
            RememberTitleLoot(entry,h[4]!=0);
            return entry.item.name;
        }
        return "";
    }

    bool ReplayPanel(Bitmap frame,int ms,StreamWriter rows,bool corpus=false)
    {
        bool full=Header(frame,88,168);
        bool grid=Header(frame,1098,674);
        // A wide tooltip can cover the inventory header. Mirror the live pouch fallback.
        if(!full && !grid && !(replayTooltip && PouchAnchor(frame,1314,139))) {
            if(ms-previousPanelMs>250) {
                containerRead=false; candidate=""; replayMemory.Clear(); replayTags.Clear(); lastHighlighted=null;
            }
            return false;
        }
        previousPanelMs=ms;
        var decision=ScanDecision.NoPanel;
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        long timer=Stopwatch.GetTimestamp();
        CachePixels(frame);
        try {
            string tags="",title=ReadRecordedTitle(frame,ms);
            long formatTicks=0,formatBytes=0;
            int stacks=0;
            if(full) {
                replayMemory.Clear(); replayTags.Clear(); containerRead=false;
            } else {
                Point? tip=replayDuo && ms>=424000 && ms<432000 ? new Point(446,589) : (Point?)null;
                var raw=Inspect(frame,replayTags,null,tip);
                replayTags=replayMemory.Confirm(frame,raw,scrollRow,ms);
                foreach(var t in raw) {
                    if(t.qty<1) stacks++;
                }
                long stamp=Stopwatch.GetTimestamp(),allocated=GC.GetAllocatedBytesForCurrentThread();
                foreach(var t in replayTags)
                    tags+=t.product.name+"*"+t.qty+"="+(t.qty>0?t.price.ToString():"?")+";";
                formatTicks=Stopwatch.GetTimestamp()-stamp;
                formatBytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
            }
            string hoverValue=ReplayHover(frame,full,ms);
            if(replayDuo && !full && !grid && ms>=542000 && ms<545500) {
                var stowed=ScrolledSlingHover(frame,new Point(1250,990));
                if(stowed!=null) hoverValue=stowed.item.name;
            }
            if((full || grid) && scanner!=null) decision=Live(frame,scanner.Read(frame,full,generation).GetAwaiter().GetResult());
            else
            if(full || grid) decision=Live(frame);
            long micros=(long)Stopwatch.GetElapsedTime(timer,Stopwatch.GetTimestamp()-formatTicks).TotalMicroseconds;
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes-formatBytes;
            var box=data?.slots.Find(e=>e.slot==100);
            string extra="";
            if(corpus){
                var run=new Expedition{result="Died",value=loot,pouch=ReportCalculations.Gain(cash,initialCash)};
                run.finds.AddRange(netFinds.Values);
                var kept=start!=null && data!=null?ProtectedValue(data,start,run):null;
                extra=$"\t{bytes}\t{geometryUs}\t{(box==null?"-":box.item?.name??"?")}\t{missing}\t{title}\t{kept}";
            }
            string items="";
            if(data!=null) foreach(var e in data.AllItems())
                items+=(data.equipped.Contains(e)?GearLabel(e.slot):e.slot.ToString())+"="+
                    (e.item==null?"?":e.item.name)+"*"+e.count+";";

            int accepted=decision is ScanDecision.Unchanged or ScanDecision.Changed?1:0;
        rows.WriteLine(String.Join("\t",new object[]{ms,full?"inventory":"container",start==null?-1:loot,
                waitingPouch?0:cash-initialCash,start==null?0:CountOf("Bronze Key"),tags,full?0:unknownCount,full?0:hiddenCount,stacks,items,hoverValue,
                micros,accepted})+extra+$"\t{accepted}\t{(decision==ScanDecision.Changed?1:0)}\t{(accepted==1?"":decision.ToString())}");
        } finally { cachedFrame=null; }
        return true;
    }
}
