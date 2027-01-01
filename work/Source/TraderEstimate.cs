// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

partial class Loot {
    // Match canonical names only. A displayed price cannot resolve shared artwork.
    static int? TraderBaseCopper(string name){
        if(string.IsNullOrWhiteSpace(name) || name==KeyLabel || EpicKeys.Contains(name))return null;
        int? price=null;
        foreach(var p in products){
            if(p.name!=name)continue;
            if(price.HasValue || p.skin || p.CoinValue!=0 || p.price<=0 ||
                sharedArt.ContainsKey(p) || conflictingTitles.Contains(TitleKey(name)))return null;
            price=p.price;
        }
        return price;
    }

    // One journal read only. Cache exact base prices and misses, never bids or inferred rolls.
    static Func<string,int?> HistoryPrices(Func<string,int?> read){
        var prices=new Dictionary<string,int?>(StringComparer.Ordinal);
        return name=>{
            if(name==null)return null;
            if(!prices.TryGetValue(name,out var price))prices[name]=price=read(name);
            return price;
        };
    }

    // Single precision and order matter at half copper (e.g. 200 * 1.05f * 1.05f).
    static int TraderRoundedBid(int price,int rank,int roll)=>
        (int)MathF.Round(price*(roll/100f)*((95+5*rank)/100f),MidpointRounding.AwayFromZero);

    static int? TraderPrediction(string name,int rank,int roll,Func<string,int?> priceOf=null){
        priceOf??=TraderBaseCopper;
        if(rank is <1 or >4 || roll is <80 or >120 || priceOf(name) is not int price)return null;
        return TraderRoundedBid(price,rank,roll);
    }

    // Exclude contradictory readings without deriving a player's rank from prices.
    // Several ranks can produce the same bids. A missing roll alone proves nothing.
    static bool ConflictingRank(TraderSnapshot s,Func<string,int?> priceOf=null){
        if(s is not {Source:"Live",InventorySeen:true,Inventory.Length:>=3,Rank:>=1 and <=4}
            || TraderRoll(s,priceOf)!=null)return false;
        for(int rank=1;rank<=4;rank++)
            if(rank!=s.Rank && TraderRoll(s with {Rank=rank},priceOf)!=null)return true;
        return false;
    }

    static (int First,int Last) TraderBidRange(int price,int rank,int bid){
        int first=0,last=0;
        for(int roll=80;roll<=120;roll++){
            if(TraderRoundedBid(price,rank,roll)!=bid)continue;
            if(first==0)first=roll;
            last=roll;
        }
        return (first,last);
    }

    static int? TraderRoll(TraderSnapshot snapshot,Func<string,int?> priceOf=null,bool stash=false){
        if(snapshot is not {InventorySeen:true, Inventory.Length:>=3, Rank:>=1 and <=4})return null;
        priceOf??=TraderBaseCopper;
        var slots=new HashSet<(string,int)>();
        var anchors=new HashSet<int>();
        int low=80,high=120;
        foreach(var q in snapshot.Inventory){
            if(q==null || (stash?q.Section!="Stash":q.Section is not ("Items" or "Equipment" or "Toolbelt")) ||
                q.Slot<1 || !slots.Add((q.Section,q.Slot)))return null;
            if(q.Copper is not int bid || priceOf(q.Name) is not int price)continue;
            // Each anchor must identify the roll on its own. Cheap items still veto
            // inconsistent results. Repeated stacks of one base count only once.
            var (first,last)=TraderBidRange(price,snapshot.Rank,bid);
            low=Math.Max(low,first);
            high=Math.Min(high,last);
            if(low>high)return null;
            if(first==last)anchors.Add(price);
        }
        return anchors.Count>=3 && low==high ? low : null;
    }
}
