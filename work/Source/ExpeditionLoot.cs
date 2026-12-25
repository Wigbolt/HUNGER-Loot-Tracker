// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

partial class Loot {
    // Observations are positive changes across all storage, not a transaction feed.
    sealed class PickupCount {
        public int Added,Previous;
        public long? Unit;
    }
    readonly Dictionary<string,PickupCount> pickupCounts=new();
    sealed record LootItem(string Name,int? Picked,int Final,int? Box,long? Unit,long Value);
    sealed record LootList(int Version,string Record,long? BoxValue,bool Cached,LootItem[] Items);
    LootList recentList;

    readonly Dictionary<string,int> freeFinds=new();
    // A drag can show the bag item alongside an unreadable box, then neither.
    // Only reconcile the pickup counter once the destination is actually read.
    Reading pickupOverlap, pickupGap;
    Entry pickupSource;
    long pickupUntil;

    int MovedToBox(bool partial,int issues,out string name){
        name=null;
        if(origin!="AUTO" || !data.full || !data.lockboxVisible || !data.slingVisible ||
           data.cachedBox || data.cachedSling || data.gearPartial || data.provisional || data.ambiguous){
            pickupOverlap=null;
            return 0;
        }
        long now=Environment.TickCount64;
        if(partial){
            if(issues==1 && data.slots.Exists(e=>e.slot==100 && e.item==null) &&
               data.slots.TrueForAll(e=>e.slot==100 || (e.item!=null && e.count>0))){
                if(pickupOverlap==null || pickupGap!=null)pickupUntil=now+BoxMoveWindowMs;
                pickupOverlap=data;
                pickupGap=null;
            }else pickupOverlap=null;
            return 0;
        }
        var prior=pickupOverlap;
        if(prior==null)return 0;
        pickupOverlap=null;
        if(now>pickupUntil || data.capacity!=prior.capacity ||
           prior.equipped.Count!=data.equipped.Count ||
           prior.equipped.Exists(p=>!data.equipped.Exists(e=>e.slot==p.slot && e.item==p.item && e.count==p.count)))return 0;
        var box=data.slots.Find(e=>e.slot==100);
        if(box==null){
            if(pickupGap==null){
                if(prior.slots.Count!=data.slots.Count+2)return 0;
                var bag=prior.slots.FindAll(e=>e.slot!=100);
                Entry missing=null;
                foreach(var e in bag){
                    if(e.slot>=100 || !SameContents(bag,data.slots,e,null))continue;
                    if(missing!=null)return 0;
                    missing=e;
                }
                if(missing==null || !pickupCounts.TryGetValue(missing.item.name,out var tally) ||
                   tally.Previous<missing.count)return 0;
                pickupGap=data;
                pickupSource=missing;
            }else if(!SameContents(pickupGap.slots,data.slots,null,null))return 0;
            pickupOverlap=prior;
            return 0;
        }
        if(pickupGap==null || box.item!=pickupSource.item || box.count!=pickupSource.count ||
           !SameContents(pickupGap.slots,data.slots,null,box))return 0;
        name=box.item.name;
        return box.count;
    }

    void ObserveLoot(int issues){
        if(start==null || origin=="FILE" || movingSource!=null){pickupOverlap=null;return;}
        bool partial=issues!=0 || data.provisional || data.ambiguous || data.gearPartial;
        int moved=MovedToBox(partial,issues,out string movedName);
        if(partial && origin!="AUTO")return;
        void Observe(string name,int quantity,long value){
            pickupCounts.TryGetValue(name,out var tally);
            if(partial){
                if(tally!=null && quantity<=tally.Previous)return;
                // Only count an increase backed by visible units. Hidden gear,
                // inferred transfers and held quantities cannot prove a pickup.
                if(name==KeyLabel || deferred.Contains(name))return;
                int visible=0;
                foreach(var e in data.slots){
                    if(e.item?.name!=name)continue;
                    if(e.count<=0 || e.slot==100 && (data.cachedBox || data.provisional) ||
                       e.slot>100 && data.cachedSling)return;
                    visible+=e.count;
                }
                foreach(var e in data.equipped){
                    if(e.item?.name!=name)continue;
                    if(e.count<=0 || e.bounds.IsEmpty)return;
                    visible+=e.count;
                }
                if(visible-start.GetValueOrDefault(name)<quantity)return;
            }
            if(tally==null)pickupCounts[name]=tally=new PickupCount();
            if(origin!="EDIT")tally.Added+=Math.Max(0,quantity-tally.Previous-(name==movedName?moved:0));
            tally.Previous=quantity;
            tally.Unit=value%quantity==0?value/quantity:null;
        }
        foreach(var f in netFinds.Values)Observe(f.name,f.quantity,f.value);
        foreach(var f in freeFinds)if(!netFinds.ContainsKey(f.Key))Observe(f.Key,f.Value,0);
        // Absence from a partial reading is not a confirmed removal.
        if(partial)return;
        foreach(var pair in pickupCounts)
            if(!netFinds.ContainsKey(pair.Key) && !freeFinds.ContainsKey(pair.Key))pair.Value.Previous=0;
    }

    static LootList BuildLootList(Expedition run,string boxed,long? amount,bool cached,
        Dictionary<string,PickupCount> seen=null){
        var items=new List<LootItem>();
        foreach(var f in run.finds){
            if(f.quantity<=0)continue;
            long? unit=f.value%f.quantity==0?f.value/f.quantity:null;
            int? saved=null;
            if(amount==0)saved=0;
            else if(amount>0 && boxed!=null){
                if(f.name!=boxed)saved=0;
                else if(unit>0 && amount%unit==0 && amount/unit<=f.quantity)saved=(int)(amount/unit);
            }
            int? picked=null;
            if(seen!=null) picked=seen.TryGetValue(f.name,out var tally)?Math.Max(f.quantity,tally.Added):f.quantity;
            items.Add(new(f.name,picked,f.quantity,saved,unit,f.value));
        }
        if(seen!=null)foreach(var pair in seen){
            if(pair.Value.Added>0 && !items.Exists(i=>i.Name==pair.Key))
                items.Add(new(pair.Key,pair.Value.Added,0,0,pair.Value.Unit,0));
        }
        return new(1,run.Record(),amount,cached,items.OrderByDescending(i=>i.Box>0)
            .ThenByDescending(i=>i.Value).ThenBy(i=>i.Name,StringComparer.Ordinal).ToArray());
    }

    static string LootPath(string png)=>Path.ChangeExtension(png,".loot.json");
    void ArchiveLoot(Expedition run,string png){
        // The death split uses exactly the same conservative rules as the PNG.
        var amount=run.result=="Extracted"?LockboxValue(data,start,run):run.protectedLoot;
        if(freeFinds.Count>0){
            run=SnapshotReport(run);
            foreach(var pair in freeFinds)if(!netFinds.ContainsKey(pair.Key))
                run.finds.Add(new FindValue{name=pair.Key,quantity=pair.Value});
        }
        var box=data?.slots.Find(e=>e.slot==100);
        string name=box?.item?.name;
        if(amount>0 && !run.finds.Exists(f=>f.name==name))name=null;
        var list=recentList=BuildLootList(run,name,amount,data?.cachedBox==true,pickupCounts);
        var path=LootPath(png);
        var log=logFile;
        pngWriter=pngWriter.ContinueWith(_=>{
            var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(list));
                File.Move(temp,path,true);
            }catch(Exception e){
                if(log!=null)hubPerf.Enqueue(()=>File.AppendAllText(log,"LOOT ARCHIVE ERROR "+e.Message+Environment.NewLine));
            }finally{
                try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        },TaskScheduler.Default);
    }

    static bool MatchesLoot(LootList list,Expedition run){
        if(list?.Version!=1 || list.Record!=run.Record() || list.Items==null ||
           list.BoxValue<0 || list.BoxValue>run.value-run.pouch)return false;
        long total=0,box=0;
        var keys=new HashSet<string>();
        foreach(var item in list.Items){
            if(item==null || string.IsNullOrWhiteSpace(item.Name) || !keys.Add(item.Name) ||
               item.Final<0 || item.Picked==null || item.Picked<item.Final || item.Box<0 ||
               item.Box>item.Final || item.Unit is <0 or >10000000 || item.Value<0 ||
               item.Value>run.value-run.pouch-total || item.Final==0 && item.Value!=0 ||
               item.Unit!=null && item.Unit*item.Final!=item.Value)return false;
            total+=item.Value;
            if(item.Box>0){
                if(!item.Unit.HasValue || box>0)return false;
                box+=item.Unit.Value*item.Box.Value;
            }
        }
        return total==run.value-run.pouch && (box==0 || box==list.BoxValue);
    }
    LootList LoadLoot(string png,Expedition run){
        if(recentList?.Record==run.Record() && MatchesLoot(recentList,run))return recentList;
        try{
            var file=new FileInfo(LootPath(png));
            if(file.Exists && file.Length<=4194304){
                var list=JsonSerializer.Deserialize<LootList>(File.ReadAllBytes(file.FullName));
                if(MatchesLoot(list,run))return list;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
        return null;
    }
}
