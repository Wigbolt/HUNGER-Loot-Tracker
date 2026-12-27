// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

partial class Loot {
    public static int CheckStorageAtomicity(){
        FixtureInput.GuardBenchmark();
        if(Storage.FileName!=Path.Combine(AppContext.BaseDirectory,"atomic","general-storage.json") ||
           File.Exists(Storage.FileName) || File.Exists(Storage.WeaponFile))
            throw new InvalidOperationException("Expected a fresh storage test directory.");
        CheckWriterExit();
        Init();
        using var app=new PreviewLauncher{marketSnapshot=new()};
        int cases=0,failed=0;
        const int price=74;
        static Shelf Page(int[] units)=>new(units.Length,80,units.Select((n,i)=>(n,i))
            .ToDictionary(p=>9+p.i,p=>new Stock("Saffron Flower",p.n,price)));
        static string Slots(Storage s)=>string.Join(",",s.Slots.OrderBy(p=>p.Key).Select(p=>p.Value.Units));
        void Run(string name,int[] start,int[] finish,params int[][] transient){
            cases++;
            app.storage=new();
            var scan=new StorageScan();
            bool ok=true;
            int frame=0;
            void Step(int[] read,int[] expected,bool publish){
                frame++;
                bool changed=scan.Merge(Page(read));
                if(changed){
                    app.RecordStorage(scan.Current);
                    app.hubPerf.Drain();
                    if(app.hubPerf.Failed)throw new IOException("Storage write failed");
                }
                if(expected==null && !changed)return;
                var disk=Storage.Load();
                var daily=disk.History.LastOrDefault();
                bool Matches(Storage s)=>expected!=null && s.Complete && s.Used==expected.Length &&
                    s.Cached.Count==0 && Page(expected).Read.All(p=>s.Slots.GetValueOrDefault(p.Key)==p.Value);
                bool valid=changed==publish && Matches(disk) && Matches(app.storage) &&
                    daily?.Vendor==expected.Sum()*price && daily.Used==expected.Length;
                ok&=valid;
                Console.WriteLine($"{name} #{frame} read={string.Join(",",read)} published={changed} disk={Slots(disk)} day={daily?.Vendor} expected={string.Join(",",expected??[])} {(valid?"ok":"FAIL")}");
            }
            Step(start,null,false);
            Step(start,start,true);
            foreach(var read in transient){
                if(read==null){
                    app.storage=Storage.Load();
                    scan=new StorageScan(saved:app.storage);
                    Console.WriteLine($"{name} reopen={Slots(app.storage)} day={app.storage.History.Last().Vendor}");
                }else Step(read,start,false);
            }
            Step(finish,start,false);
            Step(finish,finish,true);
            Step(finish,finish,false);
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} {name}");
        }
        Run("leading",[3,15],[15,3],[15,15]);
        Run("leading-reverse",[15,3],[3,15],[3,3]);
        Run("moving-count",[3,15],[15,3],[15,15],[15,9],[15,6]);
        Run("two-swaps",[3,15,7,11],[15,3,11,7],[15,15,11,11]);
        Run("third-unchanged",[3,15,15],[15,3,15],[15,15,15]);
        Run("three-cycle",[3,15,7],[15,7,3],[15,15,7]);
        Run("third-added",[3,15],[3,15,15]);
        Run("real-increase",[3,15,7],[15,15,7]);
        Run("real-decrease",[15,15,7],[3,15,7]);
        Run("reopen-before-confirm",[3,15],[15,3],[15,15],null);
        // Both slots remain visible. One returns to its old count for just one read.
        Run("lost-low",[3,15],[15,3],[15,3],[15,15]);
        Run("lost-high",[15,3],[3,15],[3,15],[3,3]);
        Run("lost-with-third",[3,15,15],[15,3,15],[15,3,15],[15,15,15]);
        Run("lost-reopen",[3,15],[15,3],[15,3],[15,15],null);
        // Same destination reads whether the distant stack moved or both are now equal.
        foreach(bool cached in new[]{false,true})
        foreach(bool reverse in new[]{false,true})
        foreach(bool swap in new[]{false,true}){
            cases++;
            app.storage=new();
            var scan=new StorageScan();
            Stock left=new("Saffron Flower",reverse?15:3,price),right=left with {Units=18-left.Units};
            var top=new Shelf(5,255,new(){[9]=left});
            var end=new Shelf(5,255,new(){[241]=new("A",1,10),[242]=new("B",1,10),[243]=new("A",1,10),[255]=right});
            bool Feed(Shelf page){
                if(!scan.Merge(page))return false;
                app.RecordStorage(scan.Current);
                app.hubPerf.Drain();
                if(app.hubPerf.Failed)throw new IOException("Storage write failed");
                return true;
            }
            Feed(top);Feed(top);Feed(end);Feed(end);
            var prior=Storage.Load();
            if(cached){
                scan=new StorageScan(saved:prior);
                Feed(end);Feed(end);
                if(!scan.Current.Cached.SetEquals(new[]{9}))throw new Exception("Destination not restored");
            }
            var changed=top with {Read=new(){[9]=right}};
            var remote=end with {Read=new(end.Read){[255]=swap?left:right}};
            bool accepted=!Feed(changed) && Feed(changed);
            var estimate=Storage.Load();
            bool resolved=!Feed(remote) && Feed(remote);
            var final=Storage.Load();
            bool ok=accepted && estimate.Slots[9]==right && estimate.Cached.SetEquals(new[]{255}) &&
                estimate.FromCompleteScan==false && estimate.History.Last().Vendor==prior.Vendor &&
                resolved && final.Complete && final.Cached.Count==0 && final.Slots[9]==right &&
                final.Slots[255]==remote.Read[255] && final.Vendor==30+price*(right.Units+remote.Read[255].Units) &&
                final.History.Last().Vendor==final.Vendor && !Feed(changed) && !Feed(remote);
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} remote cached={cached} reverse={reverse} swap={swap} day={estimate.History.Last().Vendor} final={final.Vendor}");
        }
        // A repeated cached count cannot settle a rotation while its neighbour changes.
        // The next page may clip that neighbour. A real increase must still settle.
        foreach(bool reverse in new[]{false,true})
        foreach(bool clip in new[]{false,true})
        foreach(bool rotate in new[]{false,true}){
            cases++;
            app.storage=new();
            var scan=new StorageScan();
            Stock Stack(int n)=>new("Saffron Flower",n,price);
            Shelf Top(int n)=>new(3,255,new(){[9]=Stack(n)});
            Shelf End(int m,int n)=>new(3,255,new(){[241]=Stack(m),[255]=Stack(n)});
            void Feed(Shelf page){
                if(!scan.Merge(page))return;
                app.RecordStorage(scan.Current);
                app.hubPerf.Drain();
                if(app.hubPerf.Failed)throw new IOException("Storage write failed");
            }
            void Twice(Shelf page){Feed(page);Feed(page);}
            int a=reverse?15:3,b=18-a;
            Twice(Top(a));Twice(End(7,b));Twice(Top(b));
            Feed(End(7,b));Feed(End(a,b));
            if(clip)Twice(new Shelf(3,255,new(){[255]=Stack(b)}));
            var held=Storage.Load();
            var clear=rotate?End(a,7):End(7,b);
            Feed(clear);
            var first=Storage.Load();
            Feed(clear);
            var final=Storage.Load();
            bool ok=held.Cached.SetEquals([255]) && !held.SavedScan && held.History.Last().Vendor==25*price &&
                first.History.Last().Vendor==25*price && final.Cached.Count==0 && final.Complete &&
                final.Slots[9]==Stack(b) && clear.Read.All(p=>final.Slots[p.Key]==p.Value) &&
                final.History.Last().Vendor==(rotate?25:2*b+7)*price;
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} mixed reverse={reverse} clip={clip} rotate={rotate} held={held.History.Last().Vendor} first={first.History.Last().Vendor} final={final.History.Last().Vendor}");
        }
        // First sight of another unchanged cached stack is not a contradictory read.
        {
            cases++;
            Stock ammo=new("Heavy Ammunition",20,10);
            var top=new Shelf(6,255,new(){[1]=ammo,[2]=ammo,[3]=ammo,[4]=new("A",1,10)});
            var saved=new Storage{Used=6,Capacity=255,Slots=new(top.Read){[241]=ammo,[255]=ammo}};
            var scan=new StorageScan(saved:saved);
            scan.Merge(top);scan.Merge(top);
            scan.Merge(new(6,255,new(){[241]=ammo}));
            scan.Merge(new(6,255,new(){[241]=ammo,[255]=ammo}));
            scan.Merge(new(6,255,new(){[255]=ammo}));
            bool ok=scan.Current.Complete && scan.Current.Cached.Count==0 && scan.Current.Vendor==1010;
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} overlapping full ammo cached={scan.Current.Cached.Count}");
        }
        // Many full stacks do not identify a source. Ordinary changes must not require another scroll.
        {
            cases++;
            var scan=new StorageScan();
            Stock ammo=new("Heavy Ammunition",20,10);
            var top=new Shelf(41,255,new(){[9]=ammo with {Units=7}});
            var end=new Shelf(41,255,Enumerable.Range(216,40).ToDictionary(id=>id,id=>ammo));
            scan.Merge(top);scan.Merge(top);scan.Merge(end);scan.Merge(end);
            var filled=top with {Read=new(){[9]=ammo}};
            bool ok=!scan.Merge(filled) && scan.Merge(filled) && scan.Current.Complete &&
                scan.Current.Cached.Count==0 && scan.Current.Vendor==8200 && !scan.Merge(end);
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} repeated full ammo stacks");
        }
        // Returning the original count closes a swap, while a third distinct
        // count really can implicate a third page.
        foreach(bool cycle in new[]{false,true}){
            cases++;
            var scan=new StorageScan();
            Shelf At(int id,int units)=>new(3,255,new(){[id]=new("Saffron Flower",units,price)});
            void Twice(Shelf shelf){scan.Merge(shelf);scan.Merge(shelf);}
            Twice(At(9,3));Twice(At(125,cycle?7:3));Twice(At(255,15));
            long total=scan.Current.Vendor;
            Twice(At(9,15));Twice(At(255,cycle?7:3));
            bool ok=cycle?scan.Current.Cached.SetEquals(new[]{125}):scan.Current.Cached.Count==0;
            if(cycle)Twice(At(125,3));
            ok&=scan.Current.Complete && scan.Current.Cached.Count==0 && scan.Current.Vendor==total;
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} third page cycle={cycle}");
        }
        // Every start, destination and page order for three distinct stacks.
        // Never publish a mixed total or require a second pass over stable pages.
        int[][] orders=[[0,1,2],[0,2,1],[1,0,2],[1,2,0],[2,0,1],[2,1,0]];
        int[] ids=[9,125,255],units=[3,7,15];
        foreach(var seed in orders)foreach(var target in orders)foreach(var visit in orders){
            var scan=new StorageScan();
            Shelf At(int i,int q)=>new(3,255,new(){[ids[i]]=new("Saffron Flower",units[q],price)});
            bool Settled(int[] layout)=>scan.Current.Complete && scan.Current.Cached.Count==0 &&
                visit.All(i=>scan.Current.Slots.TryGetValue(ids[i],out var item) && item.Units==units[layout[i]]);
            string Detail()=>$"seed={string.Concat(seed)} target={string.Concat(target)} visit={string.Concat(visit)}";
            foreach(int i in orders[0]){
                var page=At(i,seed[i]);
                scan.Merge(page);scan.Merge(page);
            }
            if(!Settled(seed))throw new Exception("Invalid stash seed "+Detail());
            foreach(int i in visit)for(int repeat=0;repeat<2;repeat++){
                scan.Merge(At(i,target[i]));
                if(scan.Current.Complete && scan.Current.Cached.Count==0 && scan.Current.Vendor!=25*price)
                    throw new Exception($"Premature stash total {scan.Current.Vendor} at {ids[i]} "+Detail());
            }
            if(!Settled(target))throw new Exception("Unsettled stash after one pass "+Detail());
        }
        Console.WriteLine("PASS 216 three-page stash permutations");
        // A weak layout must leave verification and accept new reads without erasing a complete save.
        foreach(bool weapons in new[]{false,true}){
            int used=weapons?26:3,capacity=weapons?30:80;
            Storage Disk()=>weapons?Storage.LoadWeapons():Storage.Load();
            Storage Live()=>weapons?app.weaponStorage:app.storage;
            var full=new Shelf(used,capacity,Enumerable.Range(1,used).ToDictionary(id=>id,
                id=>new Stock(weapons?"Longsword":id==2?"Flour":"Saffron Flower",1,price)));
            var weak=new Shelf(used,capacity,new(full.Read));
            weak.Read.Remove(used);
            weak.Unread[used]=new(67,275);
            foreach(string change in weapons?new[]{"item","capacity","complete"}:new[]{"units","slot","used","complete"}){
                cases++;
                app.RecordStorage(new(){Seen=DateTime.Now.AddHours(-1),Capacity=capacity,Used=used,Slots=new(full.Read)},weapons);
                app.hubPerf.Drain();
                var saved=Disk();
                app.RestartStorage();
                app.storageGeneral=!weapons;
                var scan=app.storageScan=new StorageScan(saved:saved,weapons:weapons);
                void Feed(Shelf page,int count){
                    for(int i=0;i<count;i++)if(scan.Merge(page))app.RecordStorage(scan.Current,weapons);
                    app.hubPerf.Drain();
                    if(app.hubPerf.Failed)throw new IOException("Storage write failed");
                }
                // A second matching subset must still be compared with the full save.
                var first=new Shelf(used,capacity,new(weak.Read));
                first.Read.Remove(used-1);
                if(change=="complete")Feed(first,6);
                Feed(change=="slot"?first:weak,6);
                var held=Disk();
                bool ok=!scan.Verifying && Live()==scan.Current && Live().Missing==(change=="slot"?2:1) && Live().Cached.Count==0 &&
                    !Live().Slots.ContainsKey(used) && held.Complete && held.Seen==saved.Seen &&
                    full.Read.All(p=>held.Slots.GetValueOrDefault(p.Key)==p.Value);
                var next=new Shelf(used,capacity,new(weak.Read));
                switch(change){
                    case "item": next.Read[1]=new("Sabre",1,91);break;
                    case "units": next.Read[1]=next.Read[1] with {Units=4};break;
                    case "slot": next.Read.Remove(used-1);next.Read[used+1]=full.Read[used];break;
                    case "used": next=next with {Used=used-1};break;
                    case "capacity": next=next with {Capacity=capacity-1};break;
                    case "complete": next=full;break;
                }
                Feed(next,2);
                var final=Disk();
                ok&=new[]{Live(),final}.All(s=>s.Seen!=saved.Seen && s.Capacity==next.Capacity && s.Used==next.Used &&
                    s.Slots.Count==next.Read.Count && s.Cached.Count==0 &&
                    next.Read.All(p=>s.Slots.GetValueOrDefault(p.Key)==p.Value)) &&
                    final.History.Last().Vendor==(final.Complete?final.Vendor:saved.Vendor);
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} reopen weapons={weapons} change={change} held={held.Slots.Count}/{used} final={final.Slots.Count}/{final.Used} capacity={final.Capacity}");
            }
            // Reopen without reloading the saved file. F6 and F8 use this session's stock.
            foreach(string action in new[]{"close","resume","fresh"}){
                cases++;
                app.RestartStorage();
                app.storageGeneral=!weapons;
                int size=weapons?26:5;
                var stock=Enumerable.Range(1,size).ToDictionary(id=>id,id=>full.Read[1]);
                stock[size]=new(weapons?"Sabre":"Flour",1,price);
                app.RecordStorage(new(){Seen=DateTime.Now.AddHours(-1),Capacity=capacity,Used=size,Slots=stock},weapons);
                var original=Live();
                void PartialScan(int hidden){
                    app.storageScan=app.StartStorageScan(weapons);
                    var page=new Shelf(size,capacity,new(stock));
                    page.Read.Remove(hidden);
                    app.workEpoch=app.storageEpoch;
                    for(int i=0;i<6;i++){
                        app.storageWork=Task.FromResult(page);
                        app.ConsumeStorage(1000+i);
                    }
                    app.hubPerf.Drain();
                    if(app.hubPerf.Failed || app.storageScan.Verifying || app.storageScan.Current.Capacity!=capacity)
                        throw new Exception("Expected a stable scan");
                }
                PartialScan(size); // Identical icons cannot prove that the layout still matches.
                bool ok=Live().Missing==1 && Disk().Complete;
                if(action=="fresh"){
                    app.RestartStorage(fresh:true,weapons:weapons);
                    PartialScan(size-1);
                    app.RestartStorage();
                    ok&=Live().Missing==1 && Disk().Missing==1 && !Live().Slots.ContainsKey(size-1) &&
                        Disk().History.Last().Vendor==size*price;
                }else{
                    app.stashVisible=false;
                    app.lastStorage=Environment.TickCount64-1000;
                    app.SyncStorage();
                    ok&=app.storageScan==null && Live().Complete && Live().Vendor==size*price && Live().Seen==original.Seen;
                    PartialScan(action=="resume"?size-1:size);
                    ok&=action=="resume"?Live().SavedScan && Live().Cached.SetEquals([size-1]):Live().Missing==1;
                    app.RestartStorage();
                    ok&=Live().Complete && stock.All(p=>Live().Slots.GetValueOrDefault(p.Key)==p.Value);
                }
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} same session weapons={weapons} action={action} memory={Live().Slots.Count} disk={Disk().Slots.Count}");
            }
            // A capture finishing after a tab switch must not even seed the new tab's pending layout.
            var late=new TaskCompletionSource<Shelf>();
            app.storageWork=late.Task;
            app.workEpoch=app.storageEpoch;
            app.RestartStorage();
            app.storageGeneral=weapons;
            app.storageScan=new StorageScan(weapons:!weapons);
            late.SetResult(full);
            app.ConsumeStorage(1000);
            if(app.storageWork!=null || app.storageScan.Verifying || app.storageScan.Current.Capacity!=0)
                throw new Exception("Stale capture reached the opposite tab");
            Console.WriteLine($"PASS late capture dropped weapons={weapons}");
        }
        foreach(var (weapons,used,cap) in new[]{(false,265,264),(false,290,264),(true,31,30),(true,56,30)}){
            cases++;
            var scan=new StorageScan(weapons:weapons);
            Stock item=new(weapons?"Sabre":"Flour",1,price);
            Shelf PageOf(int total,int first,int count)=>new(total,cap,Enumerable.Range(first,count).ToDictionary(id=>id,id=>item));
            bool Publish(Shelf page){
                if(scan.Merge(page) || !scan.Merge(page))return false;
                app.RecordStorage(scan.Current,weapons);
                app.hubPerf.Drain();
                return !app.hubPerf.Failed;
            }
            Storage Reload()=>weapons?Storage.LoadWeapons():Storage.Load();
            bool ok=Publish(PageOf(used,1,cap)) && Reload().Missing==used-cap &&
                Publish(PageOf(used,cap+1,used-cap));
            var saved=Reload();
            ok&=saved.Complete && saved.Used==used && saved.Capacity==cap &&
                saved.Slots.GetValueOrDefault(used)==item && saved.Vendor==used*price &&
                saved.History.Last().Vendor==used*price;
            var invalid=PageOf(used,used+1,1);
            ok&=!scan.Merge(invalid) && !scan.Merge(invalid) && Publish(PageOf(cap,1,cap)) &&
                Reload().Complete && Reload().Vendor==cap*price && !Reload().Slots.ContainsKey(used);
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} overflow weapons={weapons} {used}/{cap} saved={saved.Slots.Count}");
        }
        foreach(var (weapons,overflow,cap) in new[]{(false,290,264),(true,56,30)}){
            // A stable grid will not publish again just because the file was unlocked.
            foreach(bool newer in new[]{false,true}){
                cases++;
                using var owner=new PreviewLauncher{marketSnapshot=new(),storageGeneral=!weapons};
                owner.storageScan=owner.StartStorageScan(weapons);
                var file=weapons?Storage.WeaponFile:Storage.FileName;
                var other=weapons?Storage.FileName:Storage.WeaponFile;
                var untouched=File.ReadAllText(other);
                Storage Disk()=>weapons?Storage.LoadWeapons():Storage.Load();
                Storage Live()=>weapons?owner.weaponStorage:owner.storage;
                void Frame(int n){
                    owner.workEpoch=owner.storageEpoch;
                    owner.storageWork=Task.FromResult(new Shelf(n,cap,Enumerable.Range(1,n)
                        .ToDictionary(i=>i,i=>new Stock(weapons?"Sabre":"Flour",1,price))));
                    owner.ConsumeStorage(Environment.TickCount64);
                    owner.hubPerf.Drain();
                }
                Frame(overflow);Frame(overflow);
                var saved=Disk();
                bool ok=saved.Complete && saved.Used==overflow && !owner.hubPerf.Failed;
                using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    Frame(cap);
                    ok&=Live().Used==overflow;
                    Frame(cap);
                    ok&=Live().Complete && Live().Used==cap && Disk().Used==overflow;
                }
                int expected=newer?cap-1:cap;
                Frame(expected);Frame(expected);
                owner.RestartStorage();
                owner.storageGeneral=weapons;
                owner.stashVisible=false;
                owner.SyncStorage();
                owner.hubPerf.Drain();
                var actual=Disk();
                ok&=actual.Complete && actual.Used==expected && actual.Capacity==cap &&
                    actual.Slots.Keys.Max()==expected && actual.History.Last().Vendor==expected*price &&
                    File.ReadAllText(other)==untouched;
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} unlock {overflow}/{cap} newer={newer} disk={actual.Used} expected={expected}");
            }
            // If startup could not read the previous save, a retry of an incomplete
            // observation must not overwrite an unknown full snapshot on unlock.
            {
                cases++;
                var file=weapons?Storage.WeaponFile:Storage.FileName;
                var original=File.ReadAllText(file);
                var prior=weapons?Storage.LoadWeapons():Storage.Load();
                using var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None);
                using var owner=new PreviewLauncher{marketSnapshot=new()};
                var partial=new Storage{Used=prior.Used,Capacity=cap,Seen=DateTime.Now,Slots=new(prior.Slots)};
                partial.Slots.Remove(prior.Used);
                owner.RecordStorage(partial,weapons);
                owner.hubPerf.Drain();
                locked.Dispose();
                owner.SyncStorage();
                owner.hubPerf.Drain();
                bool ok=owner.hubPerf.Failed && File.ReadAllText(file)==original;
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} inaccessible prior weapons={weapons}");
            }
            // Release before the first or second partial write. Honour an explicit
            // rescan even when the first page could not reach disk.
            foreach(string action in new[]{"close","switch","changed","fresh","late","late-fresh","late-match","late-conflict"}){
                cases++;
                var file=weapons?Storage.WeaponFile:Storage.FileName;
                var other=weapons?Storage.FileName:Storage.WeaponFile;
                var untouched=File.ReadAllText(other);
                var day=DateTime.Today.AddDays(-1);
                var original=new Storage{Used=overflow,Capacity=cap,Seen=day,
                    Slots=Enumerable.Range(1,overflow).ToDictionary(i=>i,i=>new Stock(weapons?"Sabre":"Flour",1,price)),
                    History=[new(day,overflow*price,null,overflow,cap)]};
                UserData.SaveJson(file,original);
                var before=File.ReadAllText(file);
                using var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None);
                using var owner=new PreviewLauncher{marketSnapshot=new(),storageGeneral=!weapons};
                Storage Live()=>weapons?owner.weaponStorage:owner.storage;
                Storage Disk()=>weapons?Storage.LoadWeapons():Storage.Load();
                bool ok=Live().HistoryPending;
                bool lateUnlock=action.StartsWith("late",StringComparison.Ordinal);
                bool disjoint=action is "late-match" or "late-conflict";
                bool fresh=action is "fresh" or "late-fresh";
                owner.RestartStorage(fresh:fresh,weapons:weapons);
                owner.storageScan=owner.StartStorageScan(weapons);
                owner.lastStorage=long.MaxValue; // Keep the scan open during the writer handoff.
                void Partial(bool changed,int count,int skip=0){
                    var page=new Shelf(overflow,cap,new(original.Slots.Skip(skip).Take(count)));
                    if(changed)page.Read[1]=new("Replacement",1,price);
                    var gate=new TaskCompletionSource();
                    if(action=="switch")owner.hubPerf.Enqueue(()=>gate.Task.GetAwaiter().GetResult());
                    try{
                        for(int i=0;i<2;i++)if(owner.storageScan.Merge(page))owner.RecordStorage(owner.storageScan.Current,weapons);
                        if(action=="switch"){
                            owner.RestartStorage();
                            owner.storageGeneral=weapons;
                            owner.storageScan=owner.StartStorageScan(!weapons);
                        }
                    }finally{gate.SetResult();}
                    owner.hubPerf.Drain();
                    owner.SyncStorage();
                }
                if(lateUnlock){
                    int count=disjoint?overflow-cap:cap-1;
                    Partial(action=="late-conflict",count);
                    ok&=owner.hubPerf.Failed && Live().Slots.Count==count;
                    if(disjoint){
                        owner.RestartStorage();
                        owner.storageScan=owner.StartStorageScan(!weapons);
                        owner.RestartStorage();
                        owner.storageScan=owner.StartStorageScan(weapons);
                    }
                }
                locked.Dispose();
                Partial(false,cap,disjoint?overflow-cap:0);
                bool held=File.ReadAllText(file)==before;
                bool retain=!fresh && action!="late-conflict";
                ok&=held==retain && Live().Missing==(action=="switch"?0:overflow-cap) && Live().History.SequenceEqual(original.History);
                if(action=="changed")Partial(true,cap);
                owner.RestartStorage();
                var saved=Disk();
                ok&=new[]{Live(),saved}.All(s=>s.Missing==(retain && action!="changed"?0:overflow-cap) &&
                    s.History.SequenceEqual(original.History) && (action=="late-conflict"?!s.Slots.ContainsKey(1):
                        s.Slots[1].Name==(action=="changed"?"Replacement":original.Slots[1].Name))) &&
                    owner.hubPerf.Failed==lateUnlock && File.ReadAllText(other)==untouched;
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} startup partial weapons={weapons} action={action} held={held} disk={saved.Slots.Count} memory={Live().Slots.Count}");
            }
            // Startup could not read the file. The lock may clear before the first write or only on retry.
            foreach(bool retry in new[]{false,true}){
                cases++;
                var file=weapons?Storage.WeaponFile:Storage.FileName;
                var other=weapons?Storage.FileName:Storage.WeaponFile;
                var untouched=File.ReadAllText(other);
                var today=DateTime.Today.AddHours(12);
                Storage Snapshot(int n)=>new(){Used=n,Capacity=cap,Seen=today,
                    Slots=Enumerable.Range(1,n).ToDictionary(i=>i,i=>new Stock(weapons?"Sabre":"Flour",1,price))};
                var original=Snapshot(overflow);
                original.History=[new(today.AddDays(-2),123,42,1,cap),new(today.AddDays(-1),234,null,2,cap),
                    new(today.AddHours(-1),original.Vendor,null,overflow,cap)];
                UserData.SaveJson(file,original);
                using var locked=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None);
                using var owner=new PreviewLauncher{marketSnapshot=new()};
                Storage Live()=>weapons?owner.weaponStorage:owner.storage;
                Storage Disk()=>weapons?Storage.LoadWeapons():Storage.Load();
                bool Matches(Storage s,int n)=>s.Complete && s.Used==n && s.History.Count==3 &&
                    s.History.Take(2).SequenceEqual(original.History.Take(2)) &&
                    s.History.Last()==new Valuation(today,n*price,null,n,cap);
                bool ok=Live().Capacity==0;
                if(!retry)locked.Dispose();
                owner.RecordStorage(Snapshot(cap),weapons);
                owner.hubPerf.Drain();
                var job=weapons?owner.weaponSave:owner.generalSave;
                ok&=owner.hubPerf.Failed==retry && job.Status==(retry?StorageSave.State.Failed:StorageSave.State.Saved);
                locked.Dispose();
                owner.SyncStorage();
                owner.hubPerf.Drain();
                owner.SyncStorage();
                var first=Disk();
                ok&=job.Status==StorageSave.State.Saved && Matches(first,cap) && Matches(Live(),cap);
                owner.RecordStorage(Snapshot(cap-1),weapons);
                owner.hubPerf.Drain();
                ok&=Matches(Disk(),cap-1) && Matches(Live(),cap-1) && File.ReadAllText(other)==untouched;
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} startup history weapons={weapons} retry={retry} days={first.History.Count} next={Disk().History.Count}");
            }
            // Exhaust one job while replacement is denied. Time is synthetic, the lock is real.
            {
                cases++;
                using var owner=new PreviewLauncher{marketSnapshot=new()};
                var file=weapons?Storage.WeaponFile:Storage.FileName;
                var original=File.ReadAllText(file);
                Storage Snapshot(int n)=>new(){Used=n,Capacity=cap,Seen=DateTime.Now,
                    Slots=Enumerable.Range(1,n).ToDictionary(i=>i,i=>new Stock(weapons?"Sabre":"Flour",1,price))};
                void Retry(long now){
                    (weapons?owner.weaponSave:owner.generalSave).Retry(owner.hubPerf,now);
                    owner.hubPerf.Drain();
                }
                using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    owner.RecordStorage(Snapshot(overflow),weapons);
                    owner.hubPerf.Drain();
                    for(int i=1;i<=10;i++)Retry(i*60000L);
                }
                Retry(660000);
                bool ok=owner.hubPerf.Failed && File.ReadAllText(file)==original;
                owner.RecordStorage(Snapshot(cap),weapons);
                owner.hubPerf.Drain();
                var saved=weapons?Storage.LoadWeapons():Storage.Load();
                ok&=saved.Complete && saved.Used==cap;
                if(!ok)failed++;
                Console.WriteLine($"{(ok?"PASS":"FAIL")} bounded retries and fresh save weapons={weapons}");
            }
            cases++;
            app.storageScan=app.StartStorageScan(weapons);
            app.workEpoch=app.storageEpoch;
            var late=new TaskCompletionSource<Shelf>();
            app.storageWork=late.Task;
            app.RestartStorage();
            app.storageGeneral=weapons;
            app.storageScan=app.StartStorageScan(!weapons);
            late.SetException(new IOException("old tab"));
            try{app.ConsumeStorage(1000);}
            catch(IOException e){app.StorageFailure(e,1000);}
            bool ignored=app.storageWork==null && app.storageHint==null && !app.storageScan.Verifying;
            if(!ignored)failed++;
            Console.WriteLine($"{(ignored?"PASS":"FAIL")} late fault weapons={weapons} hint={app.storageHint}");
        }
        // A damaged old snapshot must not crash loading while reconstructing FromCompleteScan.
        {
            cases++;
            var invalid=new {
                Used=3,Capacity=80,Cached=new[]{1},
                Slots=Enumerable.Range(1,3).ToDictionary(i=>i,i=>new Stock("Flour",int.MaxValue,int.MaxValue)),
                History=new[]{new Valuation(DateTime.Today,1,null,3,80)}
            };
            UserData.SaveJson(Storage.FileName,invalid);
            bool ok;
            try{ok=Storage.Load().Capacity==0;}
            catch(OverflowException){ok=false;}
            if(!ok)failed++;
            Console.WriteLine($"{(ok?"PASS":"FAIL")} corrupted legacy stash total");
        }
        Console.WriteLine($"StorageAtomic passed={cases-failed}/{cases} failed={failed}");
        return failed==0?0:1;
    }
}
