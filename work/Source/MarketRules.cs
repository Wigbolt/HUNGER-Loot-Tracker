// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

internal sealed record Bid(string Name,int Price,int Quantity,DateTimeOffset Expires,DateTimeOffset Captured,int Count=1,string ItemId=null,string Side="buy",bool Negotiable=false);

internal static class MarketRules {
    // Open listings can have a zero price. Older local orders may lack a link ID.
    internal static bool ValidOrder(Bid b)=>b is {Count:>0,Quantity:>0,Price:>=0,Side:"buy" or "sell"} &&
        !string.IsNullOrWhiteSpace(b.Name);

    internal static (Bid best,int count) BestBid(List<Bid> bids,int vendor,DateTimeOffset now){
        Bid best=null;
        int n=0;
        foreach(var b in bids){
            if(!Fresh(b,now) || b.Side!="buy" || b.Price==0)continue;
            if(b.Count>int.MaxValue-n)return default; // The hover label requires an exact count.
            n+=b.Count;
            if(b.Price>vendor && (best==null || b.Price>best.Price))best=b;
        }
        return (best,n);
    }

    static readonly TimeSpan Lifetime=TimeSpan.FromMinutes(15);
    internal static bool Fresh(Bid b,DateTimeOffset now)=>ValidOrder(b) && b.Expires>now && b.Captured<=now &&
        now-b.Captured<Lifetime;

    // A snapshot can arrive before its timestamp according to the local clock.
    internal static bool TrackFresh(Bid b,DateTimeOffset now,ref DateTimeOffset next){
        if(!Fresh(b,now)){
            if(b!=null && b.Captured>now && b.Captured<next && b.Expires>b.Captured && ValidOrder(b))
                next=b.Captured;
            return false;
        }
        var end=b.Expires-b.Captured>Lifetime?b.Captured+Lifetime:b.Expires;
        if(end<next)next=end;
        return true;
    }

    internal static (long units,long total) QuoteOrders(IEnumerable<Bid> source,string side,long requested=1){
        long units=0,total=0;
        // The order book is sorted highest bid first, lowest ask first.
        foreach(var o in source){
            if(units>=requested)break;
            if(!ValidOrder(o) || o.Side!=side || o.Price==0)continue;
            long take=Math.Min(o.Quantity,requested-units);
            long cost=take*o.Price;
            if(cost>long.MaxValue-total)return default; // Never quote a wrapped or partial total.
            units+=take;
            total+=cost;
        }
        return (units,total);
    }
}
