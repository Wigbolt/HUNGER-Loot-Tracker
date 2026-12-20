// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using static MarketRules;

partial class Loot {
    const int StorageKeyId=7;
    bool storageKey,storageAttempt,storageGeneral;
    Storage storage=Storage.Load();
    bool storagePaused;
    string storageHint,storageSource;
    long storageRequestedAt;
    static readonly Rectangle NativeStash=new(0,0,1210,1292);
    bool forceFreshStorage;
    void RestartStorage(bool fresh=false){
        forceFreshStorage|=fresh;
        storageMarks?.Hide();
        storageScan=null;
        storageHint=storageSource=null;
        storageRequestedAt=0;
        storageEpoch++;
        badStorage=0;
        storagePaused=true;
    }
    StorageScan storageScan;
    Bitmap storageBitmap;
    Task<Shelf> storageWork;
    long nextStorage,lastStorageLog,lastStorage;
    int badStorage;
    int[] storagePixels;
    int storageEpoch,workEpoch;

    sealed record Holding(string Name,long Units,long Price,Bid[] Orders){
        public long Demand=>Orders.Sum(b=>(long)b.Quantity);
        public Bid Best=>Orders.FirstOrDefault();
        public (long units,long extra) Profit{
            get{
                var (units,total)=QuoteOrders(Orders.TakeWhile(b=>b.Price>Price),"buy",Units);
                return (units,total-units*Price);
            }
        }
    }
    static Holding[] Holdings(Storage store,ILookup<string,Bid> bids)=>store.Slots.Values.GroupBy(p=>p.Name)
        .Select(group=>new Holding(group.Key,group.Sum(p=>(long)p.Units),group.First().Price,
            bids[group.Key].Where(b=>b.Side=="buy" && b.Quantity>0).OrderByDescending(b=>b.Price).ToArray()))
        .OrderByDescending(x=>x.Profit.extra).ThenByDescending(x=>x.Demand).ThenBy(x=>x.Name).ToArray();

    void RecordStorage(Storage current){
        current.History=new(storage.History);
        storage=current;
        if(current.Complete && current.Cached.Count==0){
            var now=DateTimeOffset.UtcNow;
            var bids=(marketSnapshot??localBids.Value).Values.SelectMany(v=>v).Where(b=>Fresh(b,now)).ToLookup(b=>b.Name);
            long? gain=setup.Market && bids.Count>0?Holdings(current,bids).Sum(x=>x.Profit.extra):null;
            var history=current.History;
            if(history.LastOrDefault()?.Seen.Date==current.Seen.Date)history.RemoveAt(history.Count-1);
            history.Add(new(current.Seen,current.Vendor,gain,current.Used,current.Capacity));
            if(history.Count>365)history.RemoveRange(0,history.Count-365);
        }
        // Published scans are immutable. Reuse the ordered writer drained on exit.
        hubPerf.Enqueue(()=>UserData.SaveJson(Storage.FileName,current));
        WriteLog($"STASH slots={current.Slots.Count}/{current.Used} capacity={current.Capacity} subtotal={current.Vendor} cached={current.Cached.Count}");
        if(atlasStorage?.Visible==true)atlasStorage.Reload();
        if(atlasBook?.Visible==true)atlasBook.Sync();
    }
    void HideStorage(){
        storageMarks?.Hide();
        if(storageKey)UnregisterHotKey(Handle,StorageKeyId);
        storageAttempt=storageKey=false;
    }
    void SyncStorage(){
        long now=Environment.TickCount64;
        if(!stashVisible && storageKey && hubPerf.Source=="waiting" && now-lastStorage<750 && HubOnly && setup.MyStash){
            stashVisible=true;
            return;
        }
        if(!stashVisible || !setup.MyStash || !HubOnly){
            HideStorage();
            if(recipeBook==null && now-lastStorage>750){
                if(storageScan!=null)RestartStorage();
                if(storageWork?.IsCompleted!=false && storageBitmap!=null){
                    storageBitmap.Dispose();storageBitmap=null;storagePixels=null;
                }
            }
            return;
        }
        lastStorage=now;
        if(!storageGeneral && storageScan!=null)RestartStorage();
        if(!storageAttempt){
            storageAttempt=true;
            storageKey=RegisterHotKey(Handle,StorageKeyId,0x4000,(uint)Keys.F8);
            if(!storageKey)WriteLog("F8 unavailable for My Stash");
        }
        if(storageGeneral && (Control.MouseButtons & (MouseButtons.Left|MouseButtons.Right))!=0){
            // Discard the in-flight capture, not the stash. A mouse press may
            // simply drag the scrollbar. Verify the layout after release.
            storageMarks?.Hide();
            if(workEpoch==storageEpoch)storageEpoch++;
            storageRequestedAt=0;
            nextStorage=now+350;
        }else if(storageGeneral){
            try{
                if(storageWork?.IsCompleted==true){
                    var done=storageWork;storageWork=null;
                    var frame=done.GetAwaiter().GetResult();
                    if(workEpoch==storageEpoch){
                        if(storageSource!=storageScan.CapacitySource){
                            storageSource=storageScan.CapacitySource;
                            WriteLog("STASH capacity reader="+storageSource);
                        }
                        if(frame!=null && storageScan.Merge(frame)){
                            if(storageScan.ResetReason!=null)WriteLog("STASH new layout "+storageScan.ResetReason);
                            if(frame.Titled>0)WriteLog($"STASH title verified slot={frame.Titled}");
                            forceFreshStorage=false;
                            RecordStorage(storageScan.Current);
                        }
                        UpdateStorageMarks(frame);
                        badStorage=frame==null?badStorage+1:0;
                        storageHint=badStorage>=3?storageScan.Blocked:null;
                        if(badStorage==3 || (badStorage>3 && now-lastStorageLog>15000)){
                            WriteLog($"STASH waiting {storageHint} source={hubPerf.Source} origin={viewLeft} size={preparedDisplay}");
                            lastStorageLog=now;
                        }
                        storagePaused=badStorage>=3 || storageScan.Verifying || storageScan.Current.Capacity==0;
                    }
                }
                if(storageWork==null && Control.MouseButtons==MouseButtons.None){
                    // Ask one hub tick ahead. Do not copy the full stash from
                    // the desktop when the current DXGI frame has only probes.
                    if(now+145<nextStorage)return;
                    if(wideFrame!=null && preparedDisplay==new Size(5120,1440) && !wideFrame.StashReady(NativeStash)){
                        if(storageRequestedAt==0)storageRequestedAt=now;
                        if(now-storageRequestedAt>1500){
                            storageHint="Waiting for capture";
                            if(now-lastStorageLog>10000){
                                WriteLog($"STASH waiting DXGI crop source={hubPerf.Source} origin={viewLeft}");
                                lastStorageLog=now;
                            }
                        }
                        return;
                    }
                    if(now<nextStorage)return;
                    storageRequestedAt=0;
                    nextStorage=now+220;
                    bool tall=TallHud(preparedDisplay);
                    int height=tall?1440:NativeStash.Height;
                    if(storageBitmap?.Height!=height){
                        storageBitmap?.Dispose();
                        storageBitmap=new Bitmap(NativeStash.Width,height);
                    }
                    var image=storageBitmap;
                    image.Tag=scale==1?null:(object)preparedDisplay;
                    using(var g=Graphics.FromImage(image))CaptureRegion(g,0,0,image.Width,height,true);
                    if(storageScan==null)WriteLog($"STASH capture source={hubPerf.Source} origin={viewLeft} size={preparedDisplay} gdiCalls={hubPerf.Calls}");
                    if(storageScan==null)storagePaused=true;
                    var scan=storageScan??=new StorageScan(storagePixels??=new int[2560*1440],
                        forceFreshStorage?null:storage);
                    workEpoch=storageEpoch;
                    var verified=hoverSample && stashItem?.slot==-1?stashItem:null;
                    storageWork=Task.Run(()=>scan.Analyze(image,tall,verified));
                }
            }catch(Exception ex){
                storageMarks?.Hide();
                storageHint="Retrying capture";
                nextStorage=now+3000;
                if(now-lastStorageLog>10000){WriteLog("STASH scan failed "+ex.Message);lastStorageLog=now;}
            }
        }
    }
}
