// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using static MarketRules;

partial class Loot {
    const int StorageKeyId=7;
    bool storageKey,storageAttempt,storageGeneral;
    Storage storage=Storage.Load(),weaponStorage=Storage.LoadWeapons();
    Storage retainedGeneral,retainedWeapons;
    bool storagePaused;
    string storageHint,storageSource;
    long storageRequestedAt;
    static readonly Rectangle NativeStash=new(0,0,1210,1292);
    bool forceFreshStorage,forceFreshWeapons;
    void RestartStorage(bool fresh=false,bool weapons=false){
        RecoverStorage();
        if(weapons)forceFreshWeapons|=fresh;
        else forceFreshStorage|=fresh;
        HideStorageMarks();
        stashTools?.ResetFeedback();
        storageScan=null;
        storageHint=storageSource=null;
        storageRequestedAt=0;
        storageEpoch++;
        badStorage=0;
        storagePaused=true;
        // A compatible partial scan describes only the open grid. On close or
        // tab change, restore the same snapshot an app restart would load.
        if(retainedGeneral!=null || retainedWeapons!=null){
            storage=retainedGeneral??storage;
            weaponStorage=retainedWeapons??weaponStorage;
            retainedGeneral=retainedWeapons=null;
            RefreshStorageViews();
        }
    }
    StorageScan storageScan;
    Bitmap storageBitmap;
    Task<Shelf> storageWork;
    long nextStorage,lastStorageLog,lastStorage;
    // Let a marked tooltip use the next hover tick. A click or error still
    // requires a normal capture before early reads can resume.
    long priorityAfter=long.MaxValue;
    int PriorityTitle(long now,Entry verified)=>
        verified!=null && now>=priorityAfter ? storageScan?.MarkedTitle(verified)??0 : 0;
    int badStorage;
    int[] storagePixels;
    Task<int[]> storageReserve;
    long reserveUntil;
    bool storagePrepared;
    static int[] AllocateStoragePixels()=>GC.AllocateArray<int>(2560*1440,pinned:true);
    // Reserve only memory. Never capture game pixels or create a bitmap on this worker.
    static int[] PrepareStoragePixels(){
        try{
            var pixels=AllocateStoragePixels();
            for(int i=0;i<pixels.Length;i+=1024)pixels[i]=0;
            return pixels;
        }catch(OutOfMemoryException){return null;}
    }
    void ManageStorageReserve(){
        if(!storagePrepared && hubLooks<3 && storagePixels==null)return;
        if(storageReserve!=null && Environment.TickCount64>=reserveUntil)storageReserve=null;
        if(!setup.MyStash || !HubTools){
            storagePrepared=false;
            storageReserve=null;
            if(storageBitmap==null)storagePixels=null;
        }else if(!storagePrepared && usePrepare && hubLooks>=3 && !stashVisible && wasFocused==true){
            storagePrepared=true;
            if(storagePixels==null){
                reserveUntil=Environment.TickCount64+60000;
                storageReserve=Task.Run(PrepareStoragePixels);
            }
        }
    }
    // The grid starts 275px from the top and ends 149px above the bottom.
    static int StorageViewport(Size display){
        float ratio=DisplayScale(display);
        return ratio>0?Math.Max(1016,(int)Math.Round(display.Height/ratio)-424):1016;
    }
    string EnsureStoragePixels(int height){
        if(storagePixels!=null && storagePixels.Length/2560>=height)return "reuse";
        // A fast open must not wait on a worker or depend on the reservation.
        if(storageReserve?.IsCompletedSuccessfully==true)storagePixels=storageReserve.Result;
        storageReserve=null;
        if(storagePixels!=null && storagePixels.Length/2560>=height)return "prepared";
        storagePixels=GC.AllocateArray<int>(checked(2560*Math.Max(height,1440)),pinned:true);
        return "cold";
    }
    // Same 2560-pixel stride as Pixel(). The UI never writes while storageWork
    // owns the capture. Keep the pinned array alive for the lifetime of the bitmap.
    static unsafe Bitmap StorageCapture(int height,int[] pixels){
        if(height>pixels.Length/2560)throw new ArgumentOutOfRangeException(nameof(height));
        fixed(int* data=pixels)
            return new Bitmap(NativeStash.Width,height,2560*4,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb,(IntPtr)data);
    }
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
            bids[group.Key].Where(b=>ValidOrder(b) && b.Side=="buy").OrderByDescending(b=>b.Price).ToArray()))
        .OrderByDescending(x=>x.Profit.extra).ThenByDescending(x=>x.Demand).ThenBy(x=>x.Name).ToArray();

    // The writer reports recovery or failure. Only the UI can enqueue a retry, and
    // a newer save for the same tab replaces the job before the next tick.
    sealed class StorageSave{
        readonly string file;
        readonly Storage snapshot;
        readonly Dictionary<int,Stock> observed;
        public StorageSave(string file,Storage snapshot,bool fresh,StorageSave previous){
            this.file=file;
            this.snapshot=snapshot;
            // Until the first successful read, a tab change may drop earlier pages
            // from the live grid. Keep their evidence only for checking the old file.
            // A rescan or a changed grid rules out restoring that file altogether.
            if(!snapshot.HistoryPending || fresh)return;
            if(previous==null)observed=snapshot.Manual.Count==0?snapshot.Slots:
                snapshot.Slots.Where(p=>!snapshot.Manual.Contains(p.Key)).ToDictionary();
            else if(previous.observed!=null && previous.snapshot.Used==snapshot.Used &&
                previous.snapshot.Capacity==snapshot.Capacity){
                var combined=new Dictionary<int,Stock>(previous.observed);
                foreach(var (id,item) in snapshot.Slots){
                    if(snapshot.Manual.Contains(id))continue;
                    if(combined.TryGetValue(id,out var old) && old!=item)return;
                    combined[id]=item;
                }
                observed=combined;
            }
        }
        volatile bool retry;
        bool protectComplete;
        bool Estimate=>!snapshot.Complete || snapshot.Cached.Count!=0;
        volatile Storage recovered;
        bool retain;
        int retries;
        long next;
        public enum State { Pending, Saved, Retained, Failed, Superseded }
        public volatile State Status;
        public void Queue(HubPerformance writer){
            Status=State.Pending;
            writer.SaveStorage(file,this);
        }
        public void Write(){
            try{
                var (saved,keep)=snapshot.ForSave(file,observed,protectComplete);
                if(!keep)UserData.SaveJson(file,saved);
                retain=keep;
                if(saved!=snapshot)recovered=saved;
                Status=keep?State.Retained:State.Saved;
            }
            // Replacing a file opened without delete sharing can also return access denied.
            catch(Exception e){
                Status=State.Failed;
                // A lock may have hidden the existing file at startup. Never replay
                // a partial or cached estimate over a potentially complete save.
                retry=Estimate || (e is IOException or UnauthorizedAccessException) && (e.HResult&0xffff) is 5 or 32 or 33;
                throw;
            }
        }
        public Storage Recover(){
            if(recovered is not { } saved)return null;
            recovered=null;
            snapshot.History=saved.History;
            snapshot.HistoryPending=false;
            return retain?saved:null;
        }
        public void Retry(HubPerformance writer,long now,bool immediate=false){
            // Next tick, then after 3s and 6s. A permanent denial must not poll the disk forever.
            // Only a deliberate switch may retry an estimate, after checking
            // the file again on the writer thread for a complete snapshot.
            if(!retry || (!immediate && (Estimate || retries>=3 || now<next)))return;
            protectComplete=Estimate;
            retry=false;
            if(retries<3)next=now+(3000L<<retries++);
            Queue(writer);
        }
    }
    StorageSave generalSave,weaponSave;
    // The writer may finish after the grid has closed or switched tabs.
    // Only the latest job per tab can hand a recovered save back to the UI.
    void RecoverStorage(){
        if(generalSave?.Recover() is { } general){
            if(storageScan?.Weapons==false)retainedGeneral=general;
            else storage=general;
            RefreshStorageViews();
        }
        if(weaponSave?.Recover() is { } weapons){
            if(storageScan?.Weapons==true)retainedWeapons=weapons;
            else weaponStorage=weapons;
            RefreshStorageViews();
        }
    }
    void RecordStorage(Storage current,bool weapons=false){
        // Keep showing live progress, but compare every partial page with the last
        // complete save until a confirmed slot or the occupancy badge contradicts it.
        ref var retained=ref (weapons?ref retainedWeapons:ref retainedGeneral);
        ref var fresh=ref (weapons?ref forceFreshWeapons:ref forceFreshStorage);
        var prior=retained??(weapons?weaponStorage:storage);
        retained=!fresh && prior.CanRetain(current)?prior:null;
        current.HistoryPending=prior.HistoryPending;
        current.History=new(prior.History);
        if(weapons)weaponStorage=current;else storage=current;
        if(current.Complete && current.Cached.Count==0){
            var now=DateTimeOffset.UtcNow;
            var bids=(marketSnapshot??localBids.Value).Values.SelectMany(v=>v).Where(b=>Fresh(b,now)).ToLookup(b=>b.Name,StringComparer.OrdinalIgnoreCase);
            long? gain=setup.Market && bids.Count>0?Holdings(current,bids).Sum(x=>x.Profit.extra):null;
            var history=current.History;
            if(history.LastOrDefault()?.Seen.Date==current.Seen.Date)history.RemoveAt(history.Count-1);
            history.Add(new(current.Seen,current.Vendor,gain,current.Used,current.Capacity));
            if(history.Count>365)history.RemoveRange(0,history.Count-365);
        }
        // Published scans are immutable. Reuse the ordered writer drained on exit.
        if(retained==null){
            ref var job=ref (weapons?ref weaponSave:ref generalSave);
            job=new StorageSave(weapons?Storage.WeaponFile:Storage.FileName,current,fresh,job);
            job.Queue(hubPerf);
        }
        fresh=false;
        WriteLog($"STASH slots={current.Slots.Count}/{current.Used} capacity={current.Capacity} subtotal={current.Vendor} cached={current.Cached.Count} tab={(weapons?"weapons":"general")}");
        RefreshStorageViews();
    }
    void RefreshStorageViews(){
        if(atlasStorage?.Visible==true)atlasStorage.Reload();
        if(atlasBook?.Visible==true)atlasBook.Sync();
    }
    void HideStorage(){
        HideStorageMarks();
        if(storageWork!=null && workEpoch==storageEpoch)storageEpoch++;
        if(storageKey)UnregisterHotKey(Handle,StorageKeyId);
        storageAttempt=storageKey=false;
    }
    // Keep polling as the fallback. Only the UI thread may release the shared
    // capture, merge the result or repaint. A later tick may have won the race.
    static async Task NotifyStorage(Task<Shelf> work,Action<Task<Shelf>> ready){
        if(System.Threading.SynchronizationContext.Current is not WindowsFormsSynchronizationContext)return;
        if(work.IsCompleted)await Task.Yield();
        try{await work;}
        catch(Exception){return;} // ConsumeStorage handles errors on the normal tick.
        ready(work);
    }
    void StorageReady(Task<Shelf> work){
        long now=Environment.TickCount64;
        if(work!=storageWork || workEpoch!=storageEpoch || scanning || IsDisposed || Disposing ||
           !IsHandleCreated || now-lastStorage>=90 || storageScan==null ||
           storageScan.Weapons==storageGeneral || !StorageAvailable || stashEvidence.Switching ||
           stashTools?.ShortcutPressed==true || Control.MouseButtons!=MouseButtons.None || BuddyToolsBlocked)return;
        try{
            ConsumeStorage(now);
            if(stashTools?.Visible==true && setup.Shortcuts)RefreshStorageBar(true);
        }catch(Exception ex){
            StorageFailure(ex,now);
        }
    }
    void StorageFailure(Exception ex,long now){
        priorityAfter=long.MaxValue;
        HideStorageMarks();
        storageHint="Retrying capture";
        nextStorage=now+3000;
        if(now-lastStorageLog>10000){WriteLog("STASH scan failed "+ex.Message);lastStorageLog=now;}
    }
    void ConsumeStorage(long now){
        if(storageWork?.IsCompleted==true){
            var done=storageWork;storageWork=null;
            if(workEpoch==storageEpoch){
                var frame=done.GetAwaiter().GetResult();
                if(storageSource!=storageScan.CapacitySource){
                    storageSource=storageScan.CapacitySource;
                    WriteLog("STASH capacity reader="+storageSource);
                }
                if(frame!=null && storageScan.Merge(frame)){
                    if(storageScan.ResetReason!=null)WriteLog("STASH new layout "+storageScan.ResetReason);
                    if(frame.Titled>0)WriteLog($"STASH title verified slot={frame.Titled}");
                    RecordStorage(storageScan.Current,storageScan.Weapons);
                }
                UpdateStorageMarks(frame);
                badStorage=frame==null?badStorage+1:0;
                storageHint=badStorage>=3?ScanFeedback.ReadHint(storageScan.Blocked,storageSource):null;
                if(badStorage==3 || (badStorage>3 && now-lastStorageLog>15000)){
                    WriteLog($"STASH waiting {storageHint} source={hubPerf.Source} origin={viewLeft} size={preparedDisplay}");
                    lastStorageLog=now;
                }
                storagePaused=badStorage>=3 || storageScan.Verifying || storageScan.Current.Capacity==0;
            }else _=done.Exception; // Observe discarded faults without pausing the new tab.
        }
    }
    StorageScan StartStorageScan(bool weapons){
        var saved=weapons?weaponStorage:storage;
        bool fresh=weapons?forceFreshWeapons:forceFreshStorage;
        return new StorageScan(storagePixels,fresh?null:saved,weapons);
    }
    void SyncStorage(){
        long now=Environment.TickCount64;
        RecoverStorage();
        generalSave?.Retry(hubPerf,now);
        weaponSave?.Retry(hubPerf,now);
        if(!stashVisible && storageKey && hubPerf.Source=="waiting" && now-lastStorage<750 &&
           (HubOnly || stashEvidence.Confirmed) && setup.MyStash){
            stashVisible=true;
            return;
        }
        if(!StorageAvailable){
            HideStorage();
            if(recipeBook==null && now-lastStorage>750){
                if(storageScan!=null)RestartStorage();
                if(storageWork?.IsCompleted!=false && storageBitmap!=null){
                    storageBitmap.Dispose();storageBitmap=null;
                }
                if(storageBitmap==null && (!setup.MyStash || !HubTools || now-lastStorage>30000))storagePixels=null;
            }
            return;
        }
        lastStorage=now;
        // Invalidate outstanding captures before the other tab can publish a result.
        bool weapons=!storageGeneral;
        if(storageScan!=null && storageScan.Weapons!=weapons)RestartStorage();
        if(!storageAttempt){
            storageAttempt=true;
            storageKey=RegisterHotKey(Handle,StorageKeyId,0x4000,(uint)Keys.F8);
            if(!storageKey)WriteLog("F8 unavailable for My Stash");
        }
        // The shortcut window owns this press. It cannot move an item or scrollbar.
        if(stashTools?.ShortcutPressed==true)return;
        if(stashEvidence.Switching || (Control.MouseButtons & (MouseButtons.Left|MouseButtons.Right))!=0){
            // Discard the in-flight capture, not the stash. A mouse press may
            // simply drag the scrollbar. Verify the layout after release.
            HideStorageMarks();
            if(workEpoch==storageEpoch)storageEpoch++;
            storageRequestedAt=0;
            nextStorage=stashEvidence.Switching?now:now+350;
            priorityAfter=long.MaxValue;
        }else{
            try{
                if(MarkersPaused)return;
                ConsumeStorage(now);
                if(IndependentCapture && storageWork==null && Control.MouseButtons==MouseButtons.None){
                    var verified=hoverSample && stashItem?.slot==-1?stashItem:null;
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
                    int marked=PriorityTitle(now,verified);
                    if(now<nextStorage && marked==0)return;
                    storageRequestedAt=0;
                    nextStorage=now+220;
                    int viewport=StorageViewport(preparedDisplay),height=276+viewport;
                    string buffer="active";
                    if(storageBitmap?.Height!=height){
                        storageBitmap?.Dispose();
                        storageBitmap=null;
                        if(storageScan!=null)RestartStorage();
                        buffer=EnsureStoragePixels(height);
                        storageBitmap=StorageCapture(height,storagePixels);
                    }
                    var image=storageBitmap;
                    image.Tag=scale==1?null:(object)preparedDisplay;
                    using(var g=Graphics.FromImage(image))CaptureRegion(g,0,0,image.Width,height,true,extended:true);
                    if(storageScan==null)WriteLog($"STASH capture source={hubPerf.Source} origin={viewLeft} size={preparedDisplay} gdiCalls={hubPerf.Calls} buffer={buffer}");
                    if(storageScan==null)storagePaused=true;
                    var scan=storageScan??=StartStorageScan(weapons);
                    ListenForWheel(true);
                    workEpoch=storageEpoch;
                    priorityAfter=now+80;
                    if(marked!=0)scan.CapturedTitle(marked);
                    storageWork=Task.Run(()=>scan.AnalyzeBuffer(image,viewport,verified));
                    _=NotifyStorage(storageWork,StorageReady);
                }
            }catch(Exception ex){
                StorageFailure(ex,now);
            }
        }
    }
}
