// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Linq;

partial class Loot {
    // Roll is inferred before reputation. Compare the effective rate only once.
    sealed record TraderRate(string Vendor,int Rank,int Roll,DateTimeOffset End,bool Community=false,
        DateTimeOffset? Observed=null) {
        public string SourceLabel(DateTimeOffset now)=>SourceLabel(now,Observed,Community);
        public static string SourceLabel(DateTimeOffset now,DateTimeOffset? observed,bool community){
            string source=community?"Community estimate":"Your visit";
            if(observed is not DateTimeOffset at||at>now)return source;
            var elapsed=now-at;
            string age=elapsed.TotalMinutes<1?"just now":elapsed.TotalHours<1?$"{elapsed.Minutes}m ago":
                elapsed.TotalDays<1?$"{elapsed.Hours}h ago":$"{(int)elapsed.TotalDays}d ago";
            return source+" · "+(community?"synced ":"")+age;
        }
        static int Effective(int rank,int roll)=>roll*(95+5*rank);
        public int Rate=>Effective(Rank,Roll);
        // Position within the model's full I–IV range, not a sample percentile.
        // Using the post-reputation rate keeps symbols and rankings in the same order.
        public int Band=>BandFor(Rank,Roll);
        public static int BandFor(int rank,int roll)=>((Effective(rank,roll)-8000)*100/5800) switch {
            <10=>-3,<25=>-2,<40=>-1,<60=>0,<75=>1,<90=>2,_=>3
        };
        public int? Bid(TraderQuote item,Func<string,int?> priceOf=null)=>item==null?null:TraderPrediction(item.Name,Rank,Roll,priceOf);
        public double ExtraOver(TraderRate current)=>100.0*(Rate-current.Rate)/current.Rate;
        public string DifferenceLabel(TraderRate current,bool signed)=>FormatDifference(ExtraOver(current),signed);
        public static string FormatDifference(double change,bool signed){
            if(change==0)return "0%";
            if(Math.Abs(change)<.1)return !signed?"<0.1%":change>0?"<0.1% more":"<0.1% less";
            return signed?$"{change:+0.0;-0.0;0}%":$"{change:0.0}%";
        }
    }

    // A seen price for one item is never a trader-wide multiplier.
    sealed record SeenBid(string Vendor,int Copper,DateTimeOffset Seen,int? Band){
        public string Difference(int here,bool signed)=>TraderRate.FormatDifference(100.0*(Copper-here)/here,signed);
    }

    // Keep clockless entries in history, but never let one displace a confirmed visit.
    static bool TimedLive(TraderSnapshot s)=>s is {Source:"Live",Restock:not null};

    sealed class TraderRates {
        readonly Dictionary<string,LocalVisit> latest=new();
        readonly Dictionary<string,TraderRate> rates=new();
        // Keep only verified multipliers, never the player's stash or a durable visit.
        readonly Dictionary<string,TraderRate> stashRates=new();
        readonly record struct AskCycle(DateTimeOffset First,DateTimeOffset End,int? Price);
        readonly Dictionary<(string,int,string,int?),List<AskCycle>> asks=new();
        TraderSnapshot handled;

        // A later observation may bridge two estimates (e.g. 0, 8, then 4 seconds).
        // Coalesce the entire interval, keeping a conflict even after identical repeats.
        // Keep one summary per distinct cycle. Even a third cycle can still be
        // linked by delayed observations. Live and journal order must agree.
        static void RecordAsk(List<AskCycle> rows,DateTimeOffset end,int price){
            var next=new AskCycle(end,end,price);
            int i=rows.Count;
            while(i>0 && (end-rows[i-1].End).TotalSeconds>5)i--;
            while(i>0 && (rows[i-1].First-next.End).TotalSeconds<=5){
                var prior=rows[--i];
                rows.RemoveAt(i);
                next=new(prior.First<next.First?prior.First:next.First,
                    prior.End>next.End?prior.End:next.End,prior.Price==next.Price?next.Price:null);
            }
            rows.Insert(i,next);
        }

        // Snapshot files are also our durable rank history. Older imports can
        // supply historical asks but are never current visits for this player.
        public void Add(TraderSnapshot s,Func<string,int?> priceOf=null){
            if(ReferenceEquals(handled,s)||s.Rank is <1 or >4)return;
            handled=s;
            if(s.Restock is DateTimeOffset end){
                foreach(var q in s.Stock){
                    if(q.Name==null||q.Copper is not int p)continue;
                    var key=(s.Vendor,s.Rank,q.Name,q.Badge);
                    if(!asks.TryGetValue(key,out var rows))asks[key]=rows=new();
                    RecordAsk(rows,end,p);
                }
            }
            if(!TimedLive(s)||latest.TryGetValue(s.Vendor,out var old)&&old.Seen>s.Seen)return;
            // Returning to a small bag can leave too few bids to identify a rate.
            // Retain stash evidence for its own tab only, unless this visit contradicts it.
            if(stashRates.TryGetValue(s.Vendor,out var stash) && s.Seen>=stash.Observed &&
               (s.Rank!=stash.Rank || (s.Restock.Value-stash.End).Duration()>TimeSpan.FromSeconds(5) ||
                s.Inventory.Any(q=>EligibleBid(q) && stash.Bid(q,priceOf) is int bid && bid!=q.Copper)))
                stashRates.Remove(s.Vendor);
            latest[s.Vendor]=new(s);
            var until=s.Restock.Value;
            if(TraderRoll(s,priceOf) is int roll){
                rates[s.Vendor]=new(s.Vendor,s.Rank,roll,until,Observed:s.Seen);
                if(stash!=null && s.Seen>=stash.Observed)stashRates.Remove(s.Vendor);
            }
            else if(!rates.TryGetValue(s.Vendor,out var known)||known.Rank!=s.Rank||
                Math.Abs((known.End-until).TotalSeconds)>5||
                s.Inventory.Any(q=>q.Copper!=null&&known.Bid(q,priceOf) is int price&&price!=q.Copper))
                rates.Remove(s.Vendor);
        }
        // File order cannot break a tie. Keep the cumulative history, but do not
        // compare this vendor's roll or individual bids until a newer visit.
        public void CheckReloadTies(IEnumerable<TraderSnapshot> tied,Func<string,int?> priceOf){
            foreach(var group in tied.Where(s=>TimedLive(s)&&!AtReset(s)&&s.Rank is >=1 and <=4).GroupBy(s=>s.Vendor)){
                if(group.Count()<2)continue;
                var rank=group.First().Rank;
                var roll=group.Select(s=>TraderRoll(s,priceOf)).FirstOrDefault(r=>r.HasValue);
                var bids=group.SelectMany(s=>s.Inventory).Where(q=>EligibleBid(q)&&priceOf(q.Name)!=null);
                bool Disagree(IGrouping<string,TraderQuote> offers){
                    var expected=roll is int r?TraderPrediction(offers.Key,rank,r,priceOf):offers.First().Copper;
                    return offers.Any(q=>q.Copper!=expected);
                }
                if(group.All(s=>s.Rank==rank) && !bids.GroupBy(q=>q.Name).Any(Disagree))continue;
                rates.Remove(group.Key);
                latest.Remove(group.Key);
            }
        }
        public bool Allows(PilotResult row,DateTimeOffset now)=>
            latest.TryGetValue(row.Vendor,out var visit) && visit.Allows(row,now);
        public int? Rank(string vendor)=>latest.GetValueOrDefault(vendor)?.Snapshot.Rank;
        static bool CurrentBids(TraderSnapshot s,DateTimeOffset now)=>
            s.InventorySeen && s.Rank is >=1 and <=4 && s.Restock is DateTimeOffset end &&
            end>now.AddSeconds(5) && end-s.Seen<=TimeSpan.FromDays(7) && s.Seen<=now && s.Seen>=now.AddHours(-6);
        static bool EligibleBid(TraderQuote q)=>q is {TooltipOnly:false,Slot:>0,Copper:>0,
            Section:"Items" or "Equipment" or "Toolbelt"};
        // A single bid can contradict a roll. Recheck expiry on every hover,
        // but compare the inventory only when the visit or roll changes.
        public sealed class LocalVisit(TraderSnapshot snapshot){
            public TraderSnapshot Snapshot {get;}=snapshot;
            public DateTimeOffset Seen=>Snapshot.Seen;
            bool? consistent;
            public bool Consistent=>consistent??=BidsAgree(Snapshot);
            // Scrolling can leave an older equipment bid beside a newer item bid.
            // Only veto contradictory offers. Never infer a rate from a small bag.
            static bool BidsAgree(TraderSnapshot s){
                int low=80,high=120;
                foreach(var q in s.Inventory){
                    if(!EligibleBid(q)||TraderBaseCopper(q.Name) is not int price)continue;
                    var (first,last)=TraderBidRange(price,s.Rank,q.Copper.Value);
                    if(first==0)continue; // An impossible price cannot be compared on its own either.
                    low=Math.Max(low,first);
                    high=Math.Min(high,last);
                    if(low>high)return false;
                }
                return true;
            }
            int checkedRoll;
            bool compatible;
            public bool Allows(PilotResult p,DateTimeOffset now){
                if(Seen>now || p.Rank!=Snapshot.Rank || p.Votes<2 || p.Roll is not (>=80 and <=120) ||
                    p.Until<=now.ToUnixTimeSeconds()+5 || p.Until>now.AddDays(7).ToUnixTimeSeconds())return false;
                // A slightly later community timer must not revive offers in the local reset window.
                if(Snapshot.Restock is DateTimeOffset end && end>now && end<=now.AddSeconds(5))return false;
                if(!CurrentBids(Snapshot,now))return true;
                if(checkedRoll!=p.Roll.Value){
                    compatible=!Snapshot.Inventory.Any(q=>EligibleBid(q) &&
                        TraderPrediction(q.Name,p.Rank,p.Roll.Value) is int bid && bid!=q.Copper);
                    checkedRoll=p.Roll.Value;
                }
                return compatible;
            }
        }
        public SeenBid[] CompareItem(TraderSnapshot here,TraderQuote item,DateTimeOffset now){
            if(here is not {Source:"Live",InventorySeen:true} || item is not {Copper:>0,TooltipOnly:false} ||
               TraderBaseCopper(item.Name) is not int price || !here.Inventory.Contains(item))return [];
            SeenBid Read(LocalVisit visit){
                var s=visit.Snapshot;
                if(!CurrentBids(s,now))return null;
                int? bid=null;
                foreach(var q in s.Inventory){
                    if(q.Name!=item.Name || !EligibleBid(q))continue;
                    if(bid!=null && bid!=q.Copper)return null;
                    bid=q.Copper;
                }
                if(bid is not int value || !visit.Consistent)return null;
                // Rounding can put several possible rolls behind one price. Keep the
                // exact bid, but show an item icon only when all those rolls agree.
                int? band=null;
                for(int roll=80;roll<=120;roll++){
                    if(TraderRoundedBid(price,s.Rank,roll)!=value)continue;
                    int next=TraderRate.BandFor(s.Rank,roll);
                    if(band.HasValue&&band!=next)return new(s.Vendor,value,s.Seen,null);
                    band=next;
                }
                return band.HasValue?new(s.Vendor,value,s.Seen,band):null;
            }
            if(!latest.TryGetValue(here.Vendor,out var current)||!ReferenceEquals(current.Snapshot,here))
                current=new(here);
            if(Read(current) is not SeenBid local || local.Copper!=item.Copper)return [];
            var rows=new List<SeenBid>{local};
            foreach(var visit in latest.Values)
                if(visit.Snapshot.Vendor!=here.Vendor && Read(visit) is SeenBid other)rows.Add(other);
            return rows.OrderByDescending(r=>r.Copper).ThenByDescending(r=>r.Vendor==here.Vendor)
                .ThenBy(r=>r.Vendor).ToArray();
        }
        public int? Previous(TraderSnapshot s,TraderQuote row){
            if(s==null||row?.Name==null||!asks.TryGetValue((s.Vendor,s.Rank,row.Name,row.Badge),out var rows))return null;
            // As before, only the latest two cycles are eligible for advice.
            for(int i=0;i<rows.Count && i<2;i++){
                var a=rows[i];
                if(a.Price==null && (s.Restock is not DateTimeOffset end ||
                    (a.First-end).TotalSeconds<=5 && (end-a.End).TotalSeconds<=5))return null;
                if(a.End<s.Seen.AddSeconds(-5))return a.Price;
            }
            return null;
        }
        public IEnumerable<(TraderSnapshot visit,TraderRate rate)> LocalRates(DateTimeOffset now){
            var cutoff=now.AddSeconds(5);
            foreach(var r in rates.Values){
                var visit=latest[r.Vendor].Snapshot;
                if(r.End>cutoff && visit.Restock>cutoff && visit.Seen<=now && visit.Seen>=now.AddHours(-6))
                    yield return (visit,r);
            }
        }
        public TraderRate[] Compare(TraderSnapshot here,DateTimeOffset now,PilotResult[] remote=null,bool visibleReset=false,bool stash=false){
            if(here==null||here.Source!="Live"||!here.InventorySeen||here.Restock==null)return [];
            var cutoff=now.AddSeconds(5);
            // A smaller bag may retain an earlier roll, but its latest timer still applies.
            var active=LocalRates(now).ToDictionary(p=>p.rate.Vendor,p=>p.rate);
            if(stash){
                if(!CurrentBids(here,now))return [];
                if(TraderRoll(here,stash:true) is int estimate)
                    stashRates[here.Vendor]=new(here.Vendor,here.Rank,estimate,here.Restock.Value,Observed:here.Seen);
                else {
                    stashRates.Remove(here.Vendor);
                    if(!active.TryGetValue(here.Vendor,out var saved) ||
                        here.Inventory.Any(q=>q?.Copper is int copper && saved.Bid(q) is int bid && bid!=copper))return [];
                }
                foreach(var rate in stashRates.Values)
                    if(rate.End>cutoff && rate.Observed<=now && rate.Observed>=now.AddHours(-6))
                        active[rate.Vendor]=rate;
            }
            // Only the open shop may use the confirmed on-screen roll during a reset.
            // Do not extend the expired rate or add the temporary rate to the index.
            if(AtReset(here)){
                if(!visibleReset||TraderRoll(here) is not int roll)return [];
                active[here.Vendor]=new(here.Vendor,here.Rank,roll,here.Seen,Observed:here.Seen);
            }else if(here.Restock<=cutoff||!active.TryGetValue(here.Vendor,out var current)||current.Rank!=here.Rank||
                Math.Abs((current.End-here.Restock.Value).TotalSeconds)>5)return [];
            if(remote!=null){
                foreach(var p in remote){
                    if(active.ContainsKey(p.Vendor)||!Allows(p,now))continue;
                    active[p.Vendor]=new(p.Vendor,p.Rank,p.Roll.Value,DateTimeOffset.FromUnixTimeSeconds(p.Until),true,p.RollReceived);
                }
            }
            return active.Values.OrderByDescending(r=>r.Rate).ThenByDescending(r=>r.Vendor==here.Vendor)
                .ThenBy(r=>r.Community).ThenBy(r=>r.Vendor).ToArray();
        }
    }
}
