// SPDX-License-Identifier: GPL-3.0-only
// Test assembly only. Never starts the launcher, hotkeys or network check.
using System;
using System.IO;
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
        Loot.ReplayVideo(args[0],args[1],int.Parse(args[2]),args[3],args.Length>4?args[4]:"");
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

    public static void ReplayVideo(string ffmpeg,string video,int fps,string output,string cursorFile)
    {
        Init();
        using var worker=Environment.GetEnvironmentVariable("LOOT_REPLAY_WORKER")=="1"?new Scanner():null;
        var pixels=new byte[2560*1440*4];
        var bound=worker==null?null:new int[2560*1440];
        var pin=GCHandle.Alloc((object)bound??pixels,GCHandleType.Pinned);
        try {
            using(var app=new Loot())
            using(var frame=new Bitmap(2560,1440,2560*4,System.Drawing.Imaging.PixelFormat.Format32bppArgb,pin.AddrOfPinnedObject()))
            using(var rows=new StreamWriter(output))
            using(var outcomes=cursorFile=="--death"?new StreamWriter(Path.Combine(Path.GetDirectoryName(output),"results.tsv")):null) {
                if(outcomes!=null) outcomes.WriteLine("ms\tdeath\tfailed\textracted\tminutes");
                else if(cursorFile=="--bag") app.SeedBagRecording();
                else if(cursorFile=="--duo") app.replayDuo=app.replayTooltip=true;
                else if(cursorFile=="--tooltip") app.replayTooltip=true;
                else if(cursorFile.Length>0) app.replayCursor=File.ReadAllLines(cursorFile);
                app.showGain.Checked=false;
                app.hoverEnabled.Checked=false;
                app.liveFrame=frame;
                app.scanner=worker;
                if(worker!=null)BindFrame(frame,bound);
                rows.AutoFlush=true;
                rows.WriteLine("ms\tpanel\tloot\tcoins\tkey\ttags\tunknown\tloading\tstacks\titems\thover\tmicros\tvalid");
                var startInfo=new ProcessStartInfo(ffmpeg,"-nostdin -v error -xerror -threads 6 -i \""+video+
                    "\" -map 0:v:0 -an -sn -vf fps="+fps+",scale=2560:1440 -pix_fmt bgra -f rawvideo pipe:1") {
                    RedirectStandardOutput=true,UseShellExecute=false,CreateNoWindow=true
                };
                int index=0, panels=0;
                using(var counters=new ReplayPerformance(output))
                using(var process=Process.Start(startInfo)) {
                    counters.Start(process);
                    using(var pipe=process.StandardOutput.BaseStream) {
                        while(ReadFrame(pipe,pixels)) {
                            if(bound!=null)Buffer.BlockCopy(pixels,0,bound,0,pixels.Length);
                            int ms=(int)((index++ +.5)*1000/fps);
                            if(outcomes!=null) ReplayResult(frame,ms,outcomes);
                            if(app.replayDuo && ms>=696000 && ms<699000) {
                                using(var tile=frame.Clone(new Rectangle(2058,220,318,24),frame.PixelFormat))
                                    File.AppendAllText(Path.Combine(Path.GetDirectoryName(output),"party.tsv"),
                                        ms+"\t"+ReadParty(tile)+Environment.NewLine);
                            }
                            if(app.ReplayPanel(frame,ms,rows)) panels++;
                            counters.Sample(index,panels);
                            if(index%(60*fps)==0) Console.WriteLine("{0}s / {1} panel frames / {2}c",index/fps,panels,app.loot);
                        }
                    }
                    process.WaitForExit();
                    counters.Sample(index,panels,true);
                    if(process.ExitCode!=0 || index==0 || panels==0 || app.start==null)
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
    static void ReplayResult(Bitmap frame,int ms,StreamWriter outcomes)
    {
        using(var middle=frame.Clone(DeathArea,frame.PixelFormat))
        using(var footer=frame.Clone(ExtractionArea,frame.PixelFormat)) {
            bool failed=FailedBanner(footer);
            int minutes=-1;
            if(failed) using(var time=frame.Clone(TimeArea,frame.PixelFormat)) minutes=ReadMinutes(time,true);
            outcomes.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}",ms,IsDeathScreen(middle)?1:0,
                failed?1:0,IsExtractionScreen(footer)?1:0,minutes);
        }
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

    bool ReplayPanel(Bitmap frame,int ms,StreamWriter rows)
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
        var timer=Stopwatch.StartNew();
        CachePixels(frame);
        try {
            string tags="";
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
                foreach(var t in replayTags)
                    tags+=t.product.name+"*"+t.qty+"="+(t.qty>0?t.price.ToString():"?")+";";
            }
            string hoverValue=ReplayHover(frame,full,ms);
            if(replayDuo && !full && !grid && ms>=542000 && ms<545500) {
                var stowed=ScrolledSlingHover(frame,new Point(1250,990));
                if(stowed!=null) hoverValue=stowed.item.name;
            }
            if((full || grid) && scanner!=null) Live(frame,scanner.Read(frame,full,generation).GetAwaiter().GetResult());
            else
            if(full || grid) Live(frame);
            timer.Stop();
            string items="";
            if(data!=null) foreach(var e in data.AllItems())
                items+=(data.equipped.Contains(e)?GearLabel(e.slot):e.slot.ToString())+"="+
                    (e.item==null?"?":e.item.name)+"*"+e.count+";";

            rows.WriteLine(String.Join("\t",new object[]{ms,full?"inventory":"container",start==null?-1:loot,
                cash-initialCash,start==null?0:CountOf("Bronze Key"),tags,full?0:unknownCount,full?0:hiddenCount,stacks,items,hoverValue,
                (long)(timer.Elapsed.TotalMilliseconds*1000),hoverGrid.Contains("accepted")?1:0}));
        } finally { cachedFrame=null; }
        return true;
    }
}
