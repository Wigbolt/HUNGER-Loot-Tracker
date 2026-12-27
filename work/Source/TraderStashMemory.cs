// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    sealed class StashMemory {
        // Absolute slots survive scrolling. A confirmed null is an empty slot,
        // distinct from a missing observation (occluded or still unreadable).
        readonly Dictionary<int,TraderQuote> known=new();
        readonly Dictionary<int,int> lastCounts=new();
        readonly HashSet<int> disputed=new();
        Dictionary<int,TraderQuote> previous=new();
        long rescanNoticeUntil;

        public void Clear(){
            rescanNoticeUntil=0;
            known.Clear();
            lastCounts.Clear();
            previous.Clear();
            disputed.Clear();
        }

        public StashList Observe(ShopGrid grid,StashCell[] cells,long? tick=null){
            long now=tick??Environment.TickCount64;
            var visible=new Dictionary<int,Rectangle>();
            StashList Result(string status){
                var items=known.Values.Where(q=>q!=null && !disputed.Contains(q.Slot))
                    .OrderBy(q=>q.Slot).ToArray();
                // Keep the notice readable across fast scans without pausing slot updates.
                return new(items,visible,now<rescanNoticeUntil?"Stash changed · Scroll to rescan":status);
            }
            if(grid==null || cells is not {Length:>0}){
                previous.Clear();
                return Result("Scrolling…");
            }

            var current=new Dictionary<int,TraderQuote>();
            var stable=new Dictionary<int,TraderQuote>();
            bool changed=false;
            foreach(var group in cells.Where(c=>c is {Slot:>0}).GroupBy(c=>c.Slot)){
                // Ambiguous geometry must not count twice in the same frame.
                if(group.Count()!=1)continue;
                var cell=group.First();
                int slot=cell.Slot;
                TraderQuote quote=null;
                if(!cell.Empty){
                    var bid=cell.Bid;
                    if(string.IsNullOrWhiteSpace(bid?.Name))continue;
                    quote=new("Stash",slot,bid.Name,bid.Badge,bid.Copper);
                }else if(cell.Bid!=null)continue;

                current.Add(slot,quote);
                bool different=known.TryGetValue(slot,out var old) && old!=quote;
                if(different)disputed.Add(slot);
                if(!previous.TryGetValue(slot,out var last) || last!=quote)continue;
                stable.Add(slot,quote);
                // An unreadable count is not evidence that an item moved.
                // Keep the price, but do not claim a total until the badge is readable.
                changed|=different && (old==null || quote==null || old.Name!=quote.Name ||
                    old.Copper!=quote.Copper || quote.Badge is int qty && lastCounts.TryGetValue(slot,out int prior) && prior!=qty);
                if(quote!=null && cell.Bounds.Width>0 && cell.Bounds.Height>0)
                    visible.Add(slot,cell.Bounds);
            }
            previous=current;

            // A confirmed change can be a sale, move or sort involving hidden
            // rows. Rebuild once from this frame's confirmed slots, in any order.
            if(changed){
                rescanNoticeUntil=now+2500;
                known.Clear();
                lastCounts.Clear();
                disputed.Clear();
            }
            foreach(var pair in stable){
                known[pair.Key]=pair.Value;
                if(pair.Value?.Badge is int qty)lastCounts[pair.Key]=qty;
                disputed.Remove(pair.Key);
            }
            int checkedSlots=known.Count-disputed.Count;
            return Result(stable.Count<cells.Length?$"Scanning · {checkedSlots} checked":$"{checkedSlots} slots checked");
        }
    }
}
