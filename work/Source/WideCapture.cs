// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;

partial class Loot
{
    [Flags] enum CaptureMode {
        Hub=1, Queue=2, Raid=4, Report=8, Death=16, Extraction=32,
        Approach=64, Loading=128, Spawn=256, Arrival=512, Locate=1024, All=2047
    }
    WideFrame wideFrame;
    long wideStart,wideEnd;

    // One writer on the scan thread. The UI borrows the result only until this tick ends.
    sealed class WideFrame : IDisposable, IPanelSamples
    {
        public readonly int[] Pixels;
        public readonly Bitmap Image;
        public readonly Size Size;
        readonly float ratio;
        readonly int left;
        readonly Rectangle[] bag,splitBag,loot;
        readonly Rectangle[] hoverCrop=new Rectangle[1],nextHover=new Rectangle[1];
        readonly Dictionary<CaptureMode,Rectangle[]> plans=new();
        readonly Bitmap probe;
        Rectangle[] panel;
        public bool HasPanel=>panel!=null;
        public Rectangle[] Regions { get; private set; }
        public CaptureMode Mode { get; private set; }
        public Rectangle[] Plan(CaptureMode mode){
            if(!plans.TryGetValue(mode,out var areas))plans[mode]=areas=BuildRegions(mode);
            return areas;
        }
        // Extra tooltip reads are known only after recognition. Batch them with the
        // next probe pass. Commit coverage only when a new frame actually arrives.
        readonly List<Rectangle> requested=new(6);
        public bool Request(Rectangle area,Point origin){
            var r=Rectangle.Intersect(Physical(area,origin),new Rectangle(Point.Empty,Size));
            if(r.Width<=0 || r.Height<=0 || Covered(panel,r) || Covered(Plan(Mode),r))return true;
            if(requested.Count<8 && !requested.Contains(r))requested.Add(r);
            return Covered(Regions,r);
        }
        // A queued crop is readable only after Select commits its coverage.
        public bool StashReady(Rectangle crop){
            var origin=new Point(left,0);
            return Covered(Regions,Physical(crop,origin)) || Request(crop,origin);
        }
        public Rectangle[] NextPlan(CaptureMode mode,bool fresh,Point? pointer=null){
            var probes=Plan(mode);
            if(!fresh)return probes;
            // The title is to the right of a slot. Cover both 106 and 218 px slots,
            // including the cursor moving between the frame and the hover check.
            Rectangle strip=default;
            if(panel!=null && pointer is Point p && ((mode^Mode)&CaptureMode.Raid)==0){
                int Px(int n)=>(int)Math.Ceiling(n*ratio);
                var r=new Rectangle(p.X-Px(48),p.Y-Px(116),Px(948),Px(266));
                r.Intersect(new Rectangle(Point.Empty,Size));
                if(r.Width>0 && r.Height>0 && !Covered(panel,r))strip=r;
            }
            int extra=strip.IsEmpty?0:1;
            foreach(var area in requested)if(!strip.Contains(area))extra++;
            if(extra==0)return probes;
            var result=new Rectangle[probes.Length+extra];
            probes.CopyTo(result,0);
            int next=probes.Length;
            foreach(var area in requested)if(!strip.Contains(area))result[next++]=area;
            if(!strip.IsEmpty)result[next]=strip;
            return result;
        }
        public void Select(CaptureMode mode,Rectangle[] captured=null){
            Shift=Point.Empty;ShiftedHeader=Rectangle.Empty;
            requested.Clear();
            Mode=mode;
            panel=null;
            Regions=captured??Plan(mode);
        }
        Rectangle Physical(Rectangle area,Point origin)=>PhysicalBounds(area,ratio,origin);
        Rectangle[] BuildRegions(CaptureMode mode){
            var list=new List<Rectangle>();
            void Add(Rectangle area,Point origin){
                if(area==PanelRecognition.Inventory || area==PanelRecognition.Grid)area=PanelRecognition.Search(area,ratio);
                var r=Physical(area,origin);
                if(!list.Contains(r))list.Add(r);
            }
            void Raid(Rectangle area){
                var entry=EntryArea(Size,area);
                if(entry!=area)Add(entry,Point.Empty);
                else foreach(var origin in RaidOrigins(Size,area))Add(area,origin);
            }
            Point mid=new(left,0);
            Add(PanelRecognition.Inventory,mid);
            if(left!=0)Add(PanelRecognition.Inventory,Point.Empty);
            Add(PanelRecognition.Grid,mid); // loot hover is also available in the hub
            if((mode & CaptureMode.Hub)!=0)Add(PanelRecognition.Stash,mid);
            if((mode & CaptureMode.Hub)!=0){
                Add(ShopProbe(Size),Point.Empty);
                if(left!=0)Add(ShopProbe(Size),mid);
            }
            if((mode & (CaptureMode.Queue|CaptureMode.Approach|CaptureMode.Death|CaptureMode.Extraction))!=0)Raid(QueueArea);
            if((mode & (CaptureMode.Queue|CaptureMode.Loading))!=0)Raid(LoadingArea);
            if((mode & (CaptureMode.Queue|CaptureMode.Spawn))!=0)Raid(SpawnArea);
            if((mode & (CaptureMode.Arrival|CaptureMode.Locate))!=0){
                Add(CompassBand,mid);
                Add(HealthBand,RaidOrigin(Size,BarArea,2));
                if((mode & CaptureMode.Arrival)!=0)Raid(ReturnBand);
            }
            if((mode & CaptureMode.Queue)!=0){
                Raid(LaunchArea);
                Raid(BarArea);
                if(Size==new Size(2304,1440))Add(CountdownArea,Point.Empty);
            }
            if((mode & CaptureMode.Raid)!=0){
                Add(PanelRecognition.Pouch,mid);
                Add(new(52,984,440,52),mid);
            }
            if((mode & (CaptureMode.Death|CaptureMode.Extraction))!=0 && TallHud(Size)){
                Raid(LoadingArea);
                Raid(SpawnArea);
            }
            if((mode & CaptureMode.Death)!=0)Raid(DeathArea);
            // The post-raid clock reads the same banner for extraction and death.
            if((mode & (CaptureMode.Extraction|CaptureMode.Report))!=0)Raid(ExtractionArea);
            if((mode & (CaptureMode.Extraction|CaptureMode.Report))!=0){
                Raid(TimeArea);
                Raid(PartyArea);
                Raid(FooterArea);
            }
            if((mode & CaptureMode.Report)!=0){
                Raid(CauseArea);
                Raid(LocationArea);
            }
            return list.ToArray();
        }
        public unsafe WideFrame(Size size,CaptureMode mode){
            Size=size;
            ratio=DisplayScale(size);
            left=ViewLeft(size,ratio);
            int span=size.Width-ViewWidth(ratio);
            Rectangle Tile(int x,int y,int w,int h,bool split=false){
                int dx=split?(x<InventorySplit?0:span):left;
                var r=Physical(new(x,y,w,h),new Point(dx,0));
                // Allow calibration to move either seam by two physical pixels.
                if(ratio==.75f || ratio==1.5f)r.Inflate(2,2);
                return Rectangle.Intersect(r,new Rectangle(Point.Empty,size));
            }
            Rectangle[] Bag(bool split)=>new[]{Tile(78,155,1380,1040,split),Tile(1768,220,116,500,split),
                Tile(2344,220,116,628,split),Tile(1888,972,452,228,split),Tile(1970,1230,285,55,split)};
            bag=Bag(false);
            splitBag=Bag(true);
            loot=new[]{Tile(100,75+ContainerOffset(size),906,1030),Tile(1112,256,900,116),
                Tile(1112,492,1012,116),Tile(1080,655,1160,785),Tile(1302,108,328,62)};
            // A scaled view may start mid-row and end at the last scanline.
            // Reserve its trailing stride padding without extending capture coverage.
            int padding=ratio==1?0:size.Width;
            Pixels=GC.AllocateArray<int>(checked(size.Width*size.Height+padding),pinned:true);
            fixed(int* p=Pixels)Image=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppRgb,(IntPtr)p);
            if(ratio!=1)probe=new Bitmap(239,44,PixelFormat.Format32bppRgb);
            Select(mode);
        }
        // Use the scanner's pixel phase, including the 16:10 seam padding.
        (Bitmap,int,int) IPanelSamples.Sample(Rectangle area,int origin){
            int x=area.X,y=area.Y;
            var r=Physical(area,new Point(origin,0));
            int dx=r.X,dy=r.Y;
            if(ratio!=1){
                using var g=Graphics.FromImage(probe);
                g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(Image,new RectangleF((r.X-origin)/ratio-x,r.Y/ratio-y,r.Width/ratio,r.Height/ratio),r,GraphicsUnit.Pixel);
                dx=dy=0;
            }
            return (probe??Image,dx,dy);
        }
        Rectangle HoverArea(Point p){
            int radius=(int)Math.Ceiling(320*ratio)+4;
            int height=(int)Math.Ceiling(230*ratio)+4;
            return Rectangle.Intersect(new Rectangle(Point.Empty,Size),
                new Rectangle(p.X-radius,p.Y-height,2*radius,2*height));
        }
        // Never mutate committed coverage on a timeout or pointer-only frame.
        public Rectangle[] Predict(CaptureMode mode,Point cursor){
            if(((Mode^mode)&CaptureMode.Raid)!=0)return null;
            if(panel==hoverCrop){
                nextHover[0]=HoverArea(cursor);
                return nextHover[0].IsEmpty?null:nextHover;
            }
            return panel;
        }
        public Point Shift {get;private set;}
        public Rectangle ShiftedHeader {get;private set;}
        public int ShiftedOrigin {get;private set;}
        readonly Bitmap searchTile=new Bitmap(108,108);
        internal bool FindShift(Rectangle area,int origin){
            var padded=PanelRecognition.Search(area,ratio);
            var r=Physical(padded,new Point(origin,0));
            if(!Covered(Regions,r))return false;
            using(var g=Graphics.FromImage(searchTile)){
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(Image,new RectangleF((r.X-origin)/ratio-padded.X,r.Y/ratio-padded.Y,r.Width/ratio,r.Height/ratio),r,GraphicsUnit.Pixel);
            }
            if(PanelRecognition.Locate(searchTile,area.X-padded.X,ratio) is not Point found || found.IsEmpty)return false;
            Shift=found;ShiftedHeader=area;ShiftedOrigin=origin;
            return true;
        }
        public Rectangle[] PanelRegions(Point cursor=default,bool inContainer=false){
            Shift=Point.Empty;ShiftedHeader=Rectangle.Empty;
            var kind=PanelRecognition.Detect(this,Mode,left,inContainer);
            panel=kind switch {
                PanelKind.LootGrid=>loot, PanelKind.Bag=>bag, PanelKind.SplitBag=>splitBag, _=>null
            };
            if(!Shift.IsEmpty && panel!=null){
                panel=(Rectangle[])panel.Clone();
                for(int i=0;i<panel.Length;i++){
                    panel[i].Offset(Shift);
                    panel[i]=Rectangle.Intersect(panel[i],new Rectangle(Point.Empty,Size));
                }
            }
            if(kind==PanelKind.Hover){
                hoverCrop[0]=HoverArea(cursor);
                if(!hoverCrop[0].IsEmpty)panel=hoverCrop;
            }
            return panel;
        }
        // Native 1440p panels can bypass GDI+ entirely, including split ultrawide bags.
        public bool CopyNative(int[] target,bool full){
            if(ratio!=1 || (full ? panel!=bag && panel!=splitBag : panel!=loot))return false;
            for(int i=0;i<panel.Length;i++){
                var src=panel[i];
                int x=full?bag[i].X-left:src.X-left;
                for(int y=src.Top;y<src.Bottom;y++)
                    Pixels.AsSpan(y*Size.Width+src.X,src.Width).CopyTo(target.AsSpan(y*2560+x,src.Width));
            }
            return true;
        }
        static bool Covered(Rectangle[] regions,Rectangle source){
            if(regions!=null)foreach(var r in regions)if(r.Contains(source))return true;
            return false;
        }
        // Borrow only a fully captured panel rectangle for this synchronous draw.
        // A separate view keeps the same bilinear sampling boundary as the old tile.
        public unsafe bool TryScalePanel(Graphics target,Rectangle source,RectangleF dest){
            if(ratio==1 || source.Width<=0 || source.Height<=0 || source.Left<0 || source.Top<0 ||
               source.Left>Size.Width-source.Width || source.Top>Size.Height-source.Height ||
               !Covered(panel,source))return false;
            fixed(int* p=Pixels){
                using var view=new Bitmap(source.Width,source.Height,Size.Width*4,
                    PixelFormat.Format32bppRgb,(IntPtr)(p+source.Y*Size.Width+source.X));
                Resample(target,view,dest);
            }
            return true;
        }
        public bool Copy(Graphics g,Rectangle source,int x,int y){
            if(!new Rectangle(Point.Empty,Size).Contains(source))return false;
            // Untouched pixels may belong to a prior frame.
            if(!Covered(panel,source) && !Covered(Regions,source))return false;
            g.DrawImage(Image,new Rectangle(x,y,source.Width,source.Height),source,GraphicsUnit.Pixel);
            return true;
        }
        public void Dispose(){probe?.Dispose();searchTile.Dispose();Image.Dispose();}
    }

    sealed partial class Scanner
    {
        public bool Opened;
        public long WorkerStart,WorkerEnd;
        public double DeviceOpenMs,AllocationMs;
        public Duplication.CaptureStats Stats;
        public uint CpuStart,CpuEnd;
        Duplication wideGpu;
        public string Adapter=>wideGpu?.Adapter??"-";
        public List<(long Presented,int Pass,double Ms)> Copies=>wideGpu?.Copies;
        public int Maps=>wideGpu?.Maps??0;
        public int Bytes=>wideGpu?.Bytes??0;
        WideFrame wide;
        int wideVersion=-1;
        long retryWide;
        int failures;
        public static int RetryDelay(int failures,bool lost)=> (failures+(lost?0:1)) switch {
            0=>0,1=>250,2=>1000,3=>3000,4=>10000,_=>30000
        };
        void CloseWide(){
            wideGpu?.Dispose();
            wideGpu=null;
            wideVersion=-1;
        }
        public Task<(WideFrame frame,string path)> ReadWide(int version,Size size,CaptureMode mode,Point cursor,bool inContainer){
            var done=new TaskCompletionSource<(WideFrame,string)>(TaskCreationOptions.RunContinuationsAsynchronously);
            var timing=Queued();
            long cpu=-1;
            void Complete((WideFrame,string) result){
                if(wideGpu!=null)Stats=wideGpu.Stats;
                CpuEnd=GetCurrentProcessorNumber();
                WorkerEnd=System.Diagnostics.Stopwatch.GetTimestamp();
                timing.End=WorkerEnd;timing.Cpu=CpuDelta(cpu);captureJob=timing;
                done.SetResult(result);
            }
            work.Add(()=>{
                StartJob(ref timing);
                WorkerStart=timing.Start;
                cpu=ThreadCpu();
                CpuStart=GetCurrentProcessorNumber();
                Stats=default;
                DeviceOpenMs=AllocationMs=0;
                for(;;)try {
                    Opened=false;
                    if(System.Threading.Interlocked.Exchange(ref discardFrame,0)!=0)wideVersion=-1;
                    if(Environment.TickCount64<retryWide){Complete((null,"fallback"));return;}
                    if(wide!=null && wide.Size!=size){
                        CloseWide();
                        wide.Dispose();
                        wide=null;
                    }
                    Opened=wideGpu==null || wideGpu.Paused;
                    if(Opened){
                        long tick=System.Diagnostics.Stopwatch.GetTimestamp();
                        try{
                            if(wideGpu==null || !wideGpu.TryResume())wideGpu=new Duplication(size);
                        }
                        finally{DeviceOpenMs+=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;}
                    }
                    if(wide==null){
                        long tick=System.Diagnostics.Stopwatch.GetTimestamp();
                        wide=new WideFrame(size,mode);
                        AllocationMs=System.Diagnostics.Stopwatch.GetElapsedTime(tick).TotalMilliseconds;
                    }
                    bool reuse=wideVersion==version && wide.Mode==mode;
                    var plan=wide.NextPlan(mode,wideVersion==version,cursor);
                    var expected=wideVersion==version?wide.Predict(mode,cursor):null;
                    // Commit the new coverage only after DXGI delivers fresh pixels.
                    // On a pointer-only update Copy still checks the previous regions.
                    Rectangle[] ResolvePanel(){
                        wide.Select(mode,plan);
                        var actual=wide.PanelRegions(cursor,inContainer);
                        return actual==expected || (actual is {Length:1} && expected is {Length:1}
                            && actual[0]==expected[0])?null:actual;
                    }
                    var state=wideGpu.Capture(wide.Pixels,Opened?12u:0u,plan,ResolvePanel,expected);
                    if(state==Duplication.Status.Protected){
                        wideVersion=-1;
                        Complete((null,"protected"));
                    }else if(state==Duplication.Status.Copied){
                        failures=0;
                        wideVersion=version;
                        Complete((wide,wide.HasPanel?"panel":"regions"));
                    }else Complete(reuse?(wide,"reuse"):(null,"waiting"));
                    break;
                } catch(Exception e){
                    if(wideGpu!=null)Stats=wideGpu.Stats;
                    CloseWide();
                    int delay=RetryDelay(failures++,e.HResult==unchecked((int)0x887A0026));
                    if(delay==0)continue;
                    retryWide=Environment.TickCount64+delay;
                    Complete((null,"error-"+e.HResult.ToString("X8")));
                    break;
                }
            });
            return done.Task;
        }
    }
}
