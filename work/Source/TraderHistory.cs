// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
    // All values are the amounts on screen, in copper. A badge can denote capacity.
    // These are quotes, never player trades or completed sales.
    sealed record TraderQuote(string Section,int Slot,string Name,int? Badge,int? Copper){
        [System.Text.Json.Serialization.JsonIgnore] public bool TooltipOnly {get;init;}
    }
    sealed record TraderSnapshot(DateTimeOffset Seen,string Source,string Vendor,int Rank,
        DateTimeOffset? Restock,TraderQuote[] Inventory,TraderQuote[] Stock,bool InventorySeen=true);
    // At 0h 0m 0s the game can keep showing the previous offers until the shop refreshes.
    static bool AtReset(TraderSnapshot s)=>s!=null&&s.Restock==s.Seen;
    static string TraderProfileFile=>Path.Combine(Path.GetDirectoryName(positionFile),"TraderProfile.txt");
    string traderProfile;
    int traderProfileVersion;
    static string ReadTraderProfile(bool allowDefault=true){
        try{
            string value=File.ReadAllText(TraderProfileFile).Trim();
            return value is "Main" or "Second"?value:"Choose profile";
        }catch(FileNotFoundException)when(allowDefault){return "Main";}
        catch(DirectoryNotFoundException)when(allowDefault){return "Main";}
        catch(Exception e)when(e is IOException or UnauthorizedAccessException){return "Choose profile";}
    }
    // Retry an unavailable selection. Only a first read may treat a missing
    // file as Main. A temporarily missing profile could belong to Second.
    string ActiveTraderProfile=>traderProfile is "Main" or "Second"?traderProfile:
        traderProfile=ReadTraderProfile(allowDefault:traderProfile==null);
    string HistoryDirectory=>Path.Combine(Path.GetDirectoryName(positionFile),ActiveTraderProfile switch {
        "Main"=>"TraderHistory",
        "Second"=>"TraderHistory-2",
        _=>throw new IOException("Choose a trader profile in Settings / Trading Post.")
    });
    void SwitchTraderProfile(string selected){
        // Settings may have opened while the file was locked and recovered before Save.
        if(selected=="Choose profile" && traderProfile is "Main" or "Second")return;
        if(selected is not ("Main" or "Second"))throw new IOException("Choose a trader profile in Trading Post.");
        if(selected==ActiveTraderProfile)return;
        UserData.Write(TraderProfileFile,selected);
        traderProfile=selected;
        traderProfileVersion++;
        ClearTrader();
        traderJournal=null;
        StopHistoryLoad();
        traderVisited=false;
        traderRetry=0;
        pilot?.ResetProfile();
        traderPanel?.Dispose();
        traderPanel=null;
        if(pilot is {Mode:>0})_=LoadPilotRanks();
    }
    static TraderSnapshot Snapshot(TraderView view,DateTimeOffset now,string source){
        var shop=view.Shop;
        return new(now,source,shop.Vendor,shop.Rank,now+shop.Remaining,
            view.Bids.Select(b=>new TraderQuote(b.Section,b.Slot,b.Name,b.Badge,b.Copper)).ToArray(),
            view.Rows.Select(r=>new TraderQuote("Stock",r.Position+1,r.Name,r.Quantity,r.Copper)).ToArray(),view.ScrollY.HasValue);
    }

    sealed class TraderJournal(string directory) {
        TraderSnapshot candidate,saved,lastRecorded;
        DateTimeOffset? reducedSince;
        public TraderSnapshot Saved=>SameContents(saved,candidate)?saved:null;
        // Keep displaying the last confirmed visit while the next clear frame is pending.
        public TraderSnapshot Display=>!SameVisit(saved,candidate)?null:
            ReferenceEquals(saved,titleSource)&&titled!=null?titled:saved;
        // Late tooltip results belong to a confirmed slot, never to the current
        // pointer. Project them into Display only. Saved remains journal evidence.
        sealed record TitleRead(TraderTitle Job,Product[] Family,int? Scroll,long Started){
            public readonly string Kind=ShopKind(Family);
            public bool Finished;
            public string Name;
        }
        readonly Dictionary<TraderQuote,TitleRead> reads=new();
        TraderSnapshot titleSource,titled;
        const int MaxWaitMs=2000;
        // A completed title can request a full read. Only TrackTitles may validate and display it.
        public bool InventoryTitleReady(int scroll){
            if(reads.Count==0 || !ReferenceEquals(saved,titleSource))return false;
            long tick=Environment.TickCount64;
            foreach(var read in reads.Values){
                if(read.Scroll!=scroll || read.Finished || tick-read.Started>MaxWaitMs)continue;
                var work=read.Job.Work;
                if(work.IsCompletedSuccessfully && ResolveTitle(read.Family,work.Result)!=null)return true;
            }
            return false;
        }
        void ClearTitles(){
            reads.Clear();
            titleSource=titled=null;
        }
        public void TrackTitles(TraderView view,Point cursor,Bitmap frame,ref TraderTitle shopJob,ref TraderTitle bagJob){
            if(titleSource!=null&&!ReferenceEquals(saved,titleSource))ClearTitles();
            if(reads.Count==0 && shopJob==null && bagJob==null)return;
            var now=DateTimeOffset.Now;
            if(saved==null || saved.Source!="Live" || !SameVisit(saved,candidate) ||
                saved.Vendor!=view.Shop.Vendor || saved.Rank!=view.Shop.Rank ||
                saved.Restock is not DateTimeOffset end || end<=now || AtReset(saved) ||
                view.Shop.Remaining is not TimeSpan left || left<=TimeSpan.Zero ||
                (now+left-end).Duration()>TimeSpan.FromSeconds(5)){
                ClearTitles();
                return;
            }
            titleSource=saved;
            long tick=Environment.TickCount64;
            bool dirty=false;
            void Start(TraderQuote q,Rectangle bounds,int pos,ref TraderTitle job){
                if(frame==null || job==null || q==null || q.Copper is not >0 || !bounds.Contains(cursor))return;
                bool stock=q.Section=="Stock";
                if(stock&&!HasTooltipHeader(frame,bounds.Right,bounds.Top,bounds.Right+260,true))return;
                var ink=TraderInk(frame,bounds);
                if(ink==null)return;
                if(reads.TryGetValue(q,out var existing)){
                    if(SameTitle(ink,existing.Job.Ink)&&
                        (!existing.Finished||existing.Name!=null||ReferenceEquals(existing.Job,job)))return;
                    reads.Remove(q);
                    dirty=true;
                }
                var scores=Batch.Evaluate(IconFeatures(frame,bounds.X,bounds.Y,bounds.Width==218));
                var family=SharedFromScores(scores);
                if(family==null&&stock){
                    var near=CloseIconCandidates(scores);
                    if(near.Length!=0)sharedArt.TryGetValue(near[0],out family);
                }
                if(family==null || !stock&&ShopKind(family)!="Recipe")return;
                // The normal reader may still be busy with the previous tooltip.
                // Keep its task separate and start only verified, bounded work.
                if(job.Vendor!=saved.Vendor || job.Position!=pos || !SameTitle(ink,job.Ink)){
                    if(reads.Values.Count(p=>!p.Job.Work.IsCompleted)>=3)return;
                    bool retry=scale<1;
                    job=new(saved.Vendor,pos,ink,Task.Run(()=>RecognizeTitle(ink,family,retry)));
                }
                reads[q]=new(job,family,stock?null:view.ScrollY,tick);
                dirty=true;
            }
            var hover=Array.Find(view.Rows,r=>r.Hovered);
            var origin=hover==null?Rectangle.Empty:TraderSlot(hover.Position,view.StockY);
            if(hover is {Name:null}){
                var quote=Array.Find(saved.Stock,q=>q.Slot==hover.Position+1&&q.Copper==hover.Copper&&q.Badge==hover.Quantity);
                Start(quote,origin,hover.Position,ref shopJob);
            }
            if(view.Bids!=null && view.ScrollY is int scroll && bagJob!=null){
                foreach(var q in saved.Inventory){
                    if(q.Section!="Items" || !OverBid(q,cursor,scroll))continue;
                    if(view.Bids.Any(b=>b.Section==q.Section&&b.Slot==q.Slot&&b.Name==null&&b.Copper==q.Copper&&b.Badge==q.Badge))
                        Start(q,BidBounds(q,scroll),q.Slot,ref bagJob);
                    break;
                }
            }
            foreach(var (q,read) in reads){
                bool stock=q.Section=="Stock";
                bool expired=tick-read.Started>MaxWaitMs;
                var row=stock?Array.Find(view.Rows,r=>r.Position+1==q.Slot):null;
                // A neighbouring card can hide this slot. Wait for the quote to
                // reappear instead of assigning the result to the next hover.
                if(stock&&row==null&&hover!=null&&frame!=null&&!expired){
                    var target=TraderSlot(q.Slot-1,view.StockY);
                    if(target.Top==origin.Top && target.Left>origin.Right && target.Left<origin.Right+624 &&
                        HasTooltipHeader(frame,origin.Right,origin.Top,origin.Right+260,true))continue;
                }
                if(!stock&&view.Bids==null&&view.ScrollY==read.Scroll)continue;
                var bid=stock||view.Bids==null?null:Array.Find(view.Bids,b=>b.Section==q.Section&&b.Slot==q.Slot);
                bool same=stock?row!=null&&row.Copper==q.Copper&&row.Quantity==q.Badge&&
                    (row.Kind==null||row.Kind==read.Kind):
                    bid!=null&&view.ScrollY==read.Scroll&&bid.Copper==q.Copper&&bid.Badge==q.Badge;
                var current=stock?row?.Name:bid?.Name;
                if(same){
                    if(!read.Finished&&(expired||read.Job.Work.IsCompleted)){
                        read.Finished=true;
                        if(!expired&&read.Job.Work.IsCompletedSuccessfully){
                            read.Name=ResolveTitle(read.Family,read.Job.Work.Result)?.name;
                            dirty|=read.Name!=null;
                        }
                    }
                    // Failed or late OCR must not uncover an older cached title.
                    if(current==null||current==read.Name)continue;
                }
                reads.Remove(q);
                dirty=true;
            }
            if(!dirty)return;
            TraderQuote Label(TraderQuote q)=>reads.TryGetValue(q,out var read)?
                q with {Name=read.Name,TooltipOnly=true}:q;
            titled=reads.Count>0?saved with {
                Stock=saved.Stock.Select(Label).ToArray(),Inventory=saved.Inventory.Select(Label).ToArray()
            }:null;
        }
        long lastAttempt;
        public string Status {get;private set;}
        public void Leave(){
            ClearTitles();
            candidate=saved=null;
            reducedSince=null;
            Status=null;
            lastAttempt=0;
        }
        static bool SameVisit(TraderSnapshot a,TraderSnapshot b)=>a!=null && b!=null && a.Vendor==b.Vendor &&
            a.Source==b.Source && a.Rank==b.Rank && AtReset(a)==AtReset(b) && (AtReset(a) || a.Restock==null || b.Restock==null ||
            (a.Restock.Value-b.Restock.Value).Duration()<=TimeSpan.FromSeconds(5));
        public static bool SameContents(TraderSnapshot a,TraderSnapshot b)=>SameVisit(a,b) &&
            a.InventorySeen==b.InventorySeen && a.Inventory.SequenceEqual(b.Inventory) && a.Stock.SequenceEqual(b.Stock);

        public void Observe(TraderSnapshot next,Point? pointer=null,int scrollY=0,Bitmap frame=null,int stockY=0){
            if(ConflictingRank(next)){
                if(!SameVisit(saved,next))Leave();
                candidate=saved;
                Status="Checking reputation…";
                return;
            }
            if(!SameVisit(candidate,next) || (saved!=null && !SameVisit(saved,next)))Leave();
            // Some traders fade prices in after the grid. Do not turn a stalled
            // opening or covered screen into a confirmed partial price list.
            if(next.InventorySeen && next.Inventory.Length>=6 &&
                next.Inventory.Count(q=>q.Copper>0)*2<next.Inventory.Length){
                candidate=saved;
                Status=saved==null?null:SavedLabel(saved);
                return;
            }
            // Retain resolved names only while the same offer remains visible.
            if(saved!=null){
                if(saved.InventorySeen&&!next.InventorySeen){candidate=saved;return;}
                // Carry a verified recipe across mouse-out only for the same visible offer.
                next=next with {Inventory=next.Inventory.Select(q=>q.Section!="Items" || q.Name!=null || q.Copper==null?q:
                    saved.Inventory.FirstOrDefault(old=>old.Section==q.Section && old.Slot==q.Slot &&
                        old.Copper==q.Copper && old.Badge==q.Badge && old.Name?.Contains(" Recipe - ")==true)??q).ToArray()};
                // A section that moved above the viewport was not sold.
                if(scrollY>0 && saved.InventorySeen)
                    next=next with {Inventory=next.Inventory.Concat(saved.Inventory.Where(q=>
                        !VisibleBid(BidBounds(q,scrollY).Y))).ToArray()};
                // A tooltip can obscure the same slots for many consecutive frames.
                // Do not turn those frames into a sale or a smaller inventory.
                if(pointer is Point cursor&&saved.InventorySeen&&next.InventorySeen){
                    bool overShop=saved.Stock.Any(q=>TraderSlot(q.Slot-1,stockY).Contains(cursor));
                    var hovered=saved.Inventory.FirstOrDefault(q=>OverBid(q,cursor,scrollY));
                    if(hovered!=null||overShop){
                        if(next.Inventory.Length<saved.Inventory.Length){
                            // Two identical misses can be one persistent tooltip. While hovering,
                            // require positive evidence of an empty slot on both frames.
                            var box=hovered==null?Rectangle.Empty:BidBounds(hovered,scrollY);
                            bool empty=hovered!=null && frame!=null && next.Inventory.Length==saved.Inventory.Length-1 &&
                                next.Inventory.SequenceEqual(saved.Inventory.Where(q=>q!=hovered)) &&
                                EmptyCorners(frame,box.X,box.Y,box.Width) &&
                                // Empty equipment and toolbelt slots still show a silhouette.
                                (hovered.Section!="Items" || !Filled(frame,box.X,box.Y,box.Width));
                            if(!empty){
                                // The title can cover a neighbouring item. Accept the new name
                                // for the hovered slot without dropping the obscured neighbours.
                                var named=hovered is {Section:"Items",Name:null,Copper:>0}?
                                    next.Inventory.FirstOrDefault(q=>q.Section==hovered.Section && q.Slot==hovered.Slot &&
                                        q.Copper==hovered.Copper && q.Badge==hovered.Badge && q.Name?.Contains(" Recipe - ")==true):null;
                                next=next with {Inventory=named==null?saved.Inventory:
                                    saved.Inventory.Select(old=>old==hovered?named:old).ToArray()};
                            }
                        }else if(next.Inventory.Length==saved.Inventory.Length){
                            // Preserve temporarily unreadable labels, but let actual stack changes through.
                            for(int i=0;i<next.Inventory.Length;i++){
                                var a=saved.Inventory[i];
                                var b=next.Inventory[i];
                                if(a.Section==b.Section&&a.Slot==b.Slot&&a.Name==b.Name&&
                                    (a.Badge!=null&&b.Badge==null||a.Copper!=null&&b.Copper==null)){
                                    next=next with {Inventory=saved.Inventory};
                                    break;
                                }
                            }
                        }
                        if(next.Stock.Length<saved.Stock.Length){
                            if(!overShop)next=next with {Stock=saved.Stock};
                            else if(next.Stock.Any(q=>TraderSlot(q.Slot-1,stockY).Contains(cursor))){
                                // Keep the covered offers, but accept the title we just read.
                                next=next with {Stock=saved.Stock.Select(old=>next.Stock.FirstOrDefault(q=>
                                    q.Slot==old.Slot&&q.Copper==old.Copper&&q.Badge==old.Badge&&
                                    q.Name!=null&&TraderSlot(q.Slot-1,stockY).Contains(cursor))??old).ToArray()};
                            }
                        }
                    }
                }
                // A tooltip can hide several offers long enough to pass the two-frame check.
                bool reduced=next.InventorySeen && saved.InventorySeen && next.Stock.Length<saved.Stock.Length &&
                    next.Inventory.SequenceEqual(saved.Inventory) && next.Stock.All(q=>saved.Stock.Any(old=>
                        old.Slot==q.Slot && old.Copper==q.Copper && old.Badge==q.Badge));
                if(!reduced)reducedSince=null;
                else{
                    reducedSince??=next.Seen;
                    if(next.Seen-reducedSince.Value<TimeSpan.FromSeconds(1.5)){
                        candidate=saved;
                        Status=SavedLabel(saved);
                        return;
                    }
                }
                var stock=next.Stock.Select(q=>q.Name!=null?q:saved.Stock.FirstOrDefault(old=>
                    old.Slot==q.Slot && old.Copper==q.Copper && old.Badge==q.Badge)??q).ToArray();
                if(!next.InventorySeen && saved.Stock.SequenceEqual(stock)){candidate=next;return;}
                next=next with {Stock=stock,Restock=next.Restock??saved.Restock};
            }
            var prev=candidate;
            candidate=next;
            if(SameContents(saved,next) && (saved.Restock!=null || next.Restock==null)){
                Status=SavedLabel(next);
                return;
            }
            if(!SameContents(prev,next)){Status=null;return;}
            if(AtReset(next)){
                saved=next;
                Status="Restock pending · Current screen only";
                return;
            }
            // A capture interruption can reopen the same visit several times.
            // Compare only after two fresh frames. Never use a previous visit
            // as evidence or suppress changes to the items, prices or restock.
            if(lastRecorded is {Restock:DateTimeOffset until} && next.Restock.HasValue &&
                next.Seen<until && next.Seen>=lastRecorded.Seen &&
                next.Seen-lastRecorded.Seen<=TimeSpan.FromSeconds(5) && SameContents(lastRecorded,next)){
                saved=next;
                lastRecorded=next;
                reducedSince=null;
                Status=SavedLabel(next);
                return;
            }
            if(Environment.TickCount64<lastAttempt)return;
            try{
                var file=$"live-{next.Seen.UtcDateTime:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.json";
                UserData.SaveJson(Path.Combine(directory,file),new[]{next});
                lastRecorded=next;
                saved=next;
                reducedSince=null;
                Status=SavedLabel(next);
            }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
                WarnOnce("Trader history",e);
                Status="Could not save trader history";
                lastAttempt=Environment.TickCount64+5000;
            }
        }

        static string SavedLabel(TraderSnapshot snapshot)=>
            $"Saved locally    ·    {snapshot.Inventory.Count(q=>q.Section=="Items")} in bag    /    {snapshot.Stock.Length} stock";

        public static TraderSnapshot[] Load(string directory,out int skipped,Func<string,int?> priceOf=null)=>
            Load(directory,out skipped,out _,priceOf);
        public static TraderSnapshot[] Load(string directory,out int skipped,out bool incomplete,Func<string,int?> priceOf){
            incomplete=false;
            skipped=0;
            priceOf??=HistoryPrices(TraderBaseCopper);
            var rows=new List<TraderSnapshot>();
            try{
                foreach(var file in Directory.EnumerateFiles(directory,"*.json")){
                    try{
                        // Keep intact visits even when another entry in the array is damaged.
                        // The normal case still deserializes the entire batch in one pass.
                        string json=File.ReadAllText(file);
                        TraderSnapshot[] batch;
                        try{batch=JsonSerializer.Deserialize<TraderSnapshot[]>(json);}
                        catch(JsonException){
                            using var doc=JsonDocument.Parse(json);
                            if(doc.RootElement.ValueKind!=JsonValueKind.Array)throw;
                            batch=new TraderSnapshot[doc.RootElement.GetArrayLength()];
                            int i=0;
                            foreach(var entry in doc.RootElement.EnumerateArray()){
                                try{batch[i]=entry.Deserialize<TraderSnapshot>();}
                                catch(JsonException){ /* Count the invalid entry below. */ }
                                i++;
                            }
                        }
                        if(batch==null)throw new JsonException();
                        foreach(var visit in batch){
                            if(visit?.Vendor==null || visit.Stock==null || visit.Inventory==null ||
                                visit.Stock.Concat(visit.Inventory).Any(q=>q?.Section==null) ||
                                ConflictingRank(visit,priceOf)){skipped++;continue;}
                            rows.Add(visit);
                        }
                    }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){
                        skipped++;
                        if(e is not JsonException)incomplete=true;
                    }
                }
            }catch(DirectoryNotFoundException)when(rows.Count==0 && skipped==0){
                // First run, before the first confirmed visit creates the directory.
            }
            return rows.OrderByDescending(x=>x.Seen).ToArray();
        }
    }

    sealed class BestQuotes {
        public readonly TraderRates Rates=new();
        // UI only. Never write a previously seen title into a new measurement.
        readonly Dictionary<(string Source,string Vendor,int Rank,int Slot),(DateTimeOffset End,TraderQuote Offer)> titles=new();
        public TraderQuote DisplayOffer(TraderSnapshot visit,TraderQuote offer){
            if(!offer.TooltipOnly&&offer.Name==null&&offer.Copper!=null&&visit.Restock is DateTimeOffset end&&visit.Seen<end&&
                titles.TryGetValue((visit.Source,visit.Vendor,visit.Rank,offer.Slot),out var prior)&&
                (prior.End-end).Duration()<=TimeSpan.FromSeconds(5)&&visit.Seen<prior.End&&
                prior.Offer!=null&&prior.Offer.Copper==offer.Copper&&prior.Offer.Badge==offer.Badge)
                return offer with {Name=prior.Offer.Name};
            return offer;
        }
        TraderSnapshot handled;
        readonly Dictionary<(bool,string,int?),(int Price,string Vendor)> best=new();
        readonly HashSet<(bool,string,int?)> varied=new();
        public int? High(TraderQuote q){
            var k=(false,q.Name,q.Badge);
            return varied.Contains(k)?best[k].Price:null;
        }
        public void Add(TraderSnapshot snapshot,Func<string,int?> priceOf=null){
            if(ReferenceEquals(snapshot,handled)||AtReset(snapshot))return;
            handled=snapshot;
            Rates.Add(snapshot,priceOf);
            if(snapshot.Source is "Live" or "Recording"&&snapshot.Restock is DateTimeOffset end&&snapshot.Seen<end){
                foreach(var q in snapshot.Stock){
                    if(q.Name==null||q.Copper==null)continue;
                    var key=(snapshot.Source,snapshot.Vendor,snapshot.Rank,q.Slot);
                    if(!titles.TryGetValue(key,out var old)||(end-old.End).TotalSeconds>5)
                        titles[key]=(end,q);
                    else if((old.End-end).TotalSeconds<=5&&old.Offer!=q)
                        titles[key]=(old.End,null); // Conflicting evidence. Wait for a new restock.
                }
            }
            void Index(TraderQuote[] rows,bool stock){
                foreach(var q in rows){
                    if(q.Name==null || q.Copper is not int p)continue;
                    var key=(stock,q.Name,q.Badge);
                    if(best.TryGetValue(key,out var existing) && existing.Price!=p)varied.Add(key);
                    if(!best.TryGetValue(key,out var old) || (stock?p<old.Price:p>old.Price))
                        best[key]=(p,snapshot.Vendor);
                }
            }
            Index(snapshot.Inventory,false);
            Index(snapshot.Stock,true);
        }
        public string Compare(bool stock,string name,int? badge,int? price){
            if(name==null || price==null || !best.TryGetValue((stock,name,badge),out var prior))return null;
            string label=stock?"Lowest ask seen":"Highest bid seen";
            return $"{name}    ·    Here {TraderPanel.Ask(price.Value)}    /    {label} {TraderPanel.Ask(prior.Price)} at {prior.Vendor}";
        }
    }

    static Rectangle BidBounds(TraderQuote q,int scrollY=0)=>BidSlot((q.Section,q.Slot),scrollY);
    static Rectangle BidSlot((string Section,int Slot) q,int scrollY){
        int i=q.Slot-1;
        int y=q.Section switch{"Items"=>723+i/10*152,"Equipment"=>480,_=>237};
        return new Rectangle(1302+i%10*112,y-scrollY,q.Section=="Toolbelt" && i<4?218:106,106);
    }
    static bool OverBid(TraderQuote q,Point cursor,int scrollY){
        var box=BidBounds(q,scrollY);
        return VisibleBid(box.Y)&&box.Contains(cursor);
    }

    sealed partial class TraderPanel {
        // WithTitle can otherwise revive an invalidated name at the same price.
        // Only clear the panel's own copy, before the next Prepare rebuilds it.
        public void ExpireLateTitles(TraderSnapshot next){
            if(bag==null||next==null||ReferenceEquals(bag,next))return;
            for(int i=0;i<stock.Length;i++){
                var old=stock[i];
                if(old.Name!=null&&(old.TooltipOnly||Array.Exists(next.Stock,q=>q.TooltipOnly&&q.Slot==old.Slot)))
                    stock[i]=old with {Name=null};
            }
        }
    }

    TraderJournal traderJournal;
    Task<BestQuotes> historicalQuotes;
    HistoryLoad historyLoad;
    sealed class HistoryLoad {
        readonly List<TraderSnapshot> pending=new();
        BestQuotes published;
        public readonly CancellationTokenSource Stop=new();
        TraderSnapshot recorded;
        public void Record(TraderSnapshot visit,Task<BestQuotes> history){
            if(visit==null || AtReset(visit) || ReferenceEquals(recorded,visit))return;
            recorded=visit;
            lock(pending){
                if(history.IsCompletedSuccessfully)Publish(history.Result);
                if(published==null)pending.Add(visit);
                else published.Add(visit);
            }
        }
        BestQuotes Publish(BestQuotes index){
            foreach(var visit in pending)index.Add(visit);
            pending.Clear();
            return published=index;
        }
        public async Task<BestQuotes> Read(string directory,CancellationToken cancel){
            for(int delay=250;;delay=Math.Min(delay*2,30000)){
                cancel.ThrowIfCancellationRequested();
                try{
                    var priceOf=HistoryPrices(TraderBaseCopper);
                    var visits=TraderJournal.Load(directory,out _,out bool incomplete,priceOf);
                    if(!incomplete)return Replay(visits,priceOf);
                }catch(Exception e)when(e is IOException or UnauthorizedAccessException){WarnOnce("Trader comparison",e);}
                // A missing file may contain any vendor's newer rank. Never publish a partial index.
                await Task.Delay(delay,cancel).ConfigureAwait(false);
            }
        }
        public BestQuotes Replay(TraderSnapshot[] visits,Func<string,int?> priceOf){
            TraderSnapshot[] saved;
            lock(pending){
                saved=pending.ToArray();
                pending.Clear();
            }
            if(saved.Length!=0){
                // A retry can already include some or all of the visits saved during loading.
                var loaded=visits.ToLookup(s=>s.Seen);
                visits=visits.Concat(saved.Where(s=>!loaded[s.Seen].Any(v=>v.Restock==s.Restock &&
                    TraderJournal.SameContents(v,s)))).OrderByDescending(s=>s.Seen).ToArray();
            }
            var index=new BestQuotes();
            // Replay oldest first so a sale can retain or invalidate a prior rate.
            for(int i=visits.Length-1;i>=0;){
                int last=i;
                do index.Add(visits[i--],priceOf);
                while(i>=0 && visits[i].Seen==visits[last].Seen);
                if(last-i>1)index.Rates.CheckReloadTies(new ArraySegment<TraderSnapshot>(visits,i+1,last-i),priceOf);
            }
            // Only the handoff is synchronized. Disk reads and replay never block a live scan.
            lock(pending)return Publish(index);
        }
    }
    void StopHistoryLoad(){
        historyLoad?.Stop.Cancel();
        historyLoad?.Stop.Dispose();
        historyLoad=null;
        historicalQuotes=null;
    }
    Task<BestQuotes> StartHistoryLoad(string directory){
        var load=historyLoad??=new HistoryLoad();
        if(historicalQuotes==null){
            var token=load.Stop.Token;
            historicalQuotes=Task.Run(()=>load.Read(directory,token),token);
        }
        return historicalQuotes;
    }
    long nextTraderInventory;
    string TraderFeedback(TraderView view,Point cursor,long? tick=null){
        var directory=HistoryDirectory;
        traderJournal??=new(directory);
        StartHistoryLoad(directory);
        if(view.Stash!=null)return view.Stash.Status;
        // A missing clock can last for the entire visit. Only the on-screen
        // list may use these frames. Restart confirmation when the clock returns.
        if(view.Shop.Remaining==null){
            traderJournal.Leave();
            nextTraderInventory=0;
            return "Reading the restock timer…";
        }
        if(view.Bids!=null){
            traderJournal.Observe(Snapshot(view,DateTimeOffset.Now,"Live"),cursor,view.ScrollY??0,traderFrame,view.StockY);
            // A failed extra read must not postpone the regular poll.
            if(!traderRefreshUsed || view.ScrollY!=null || traderJournal.Status==null)
                nextTraderInventory=(tick??Environment.TickCount64)+(traderJournal.Status==null?120:550);
        }
        historyLoad.Record(traderJournal.Saved,historicalQuotes);
        traderJournal.TrackTitles(view,cursor,traderFrame,ref traderTitle,ref inventoryTitle);
        traderPanel?.ExpireLateTitles(traderJournal.Display);
        if(view.ScrollY==null)return "Waiting for inventory…";
        var saved=traderJournal.Saved;
        const string checking="Checking inventory and stock…";
        if(saved==null)return traderJournal.Status??checking;
        if(saved.Vendor!=view.Shop.Vendor || saved.Rank!=view.Shop.Rank)return checking;
        if(historicalQuotes.IsCompletedSuccessfully){
            var index=historicalQuotes.Result;
            var ask=view.Rows.FirstOrDefault(r=>r.Hovered);
            // The cursor can reach the bag after the shop hover was captured.
            if(ask!=null)return index.Compare(true,ask.Name,ask.Quantity,ask.Copper)??traderJournal.Status??checking;
            var bid=saved.Inventory.FirstOrDefault(q=>(traderPanel?.Includes(q.Section)??q.Section=="Items") && OverBid(q,cursor,view.ScrollY.Value));
            if(bid?.Copper is int copper && index.Compare(false,bid.Name,bid.Badge,copper) is string comparison){
                if(pilot?.Hint(bid.Name) is string estimate)
                    return $"{bid.Name}   ·   Here {TraderPanel.Ask(copper)}   /   Community   {estimate}";
                return comparison;
            }
        }
        return traderJournal.Status??checking;
    }
}
