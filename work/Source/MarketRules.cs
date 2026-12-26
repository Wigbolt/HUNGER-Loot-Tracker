// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

internal sealed record Bid(string Name,int Price,int Quantity,DateTimeOffset Expires,DateTimeOffset Captured,int Count=1,string ItemId=null,string Side="buy",bool Negotiable=false);

internal static class MarketRules {
    internal static (Bid best,int count) BestBid(List<Bid> bids,int vendor,DateTimeOffset now){
        Bid best=null;
        int n=0;
        foreach(var b in bids){
            if(b.Side!="buy" || b.Price<=0 || b.Quantity<=0 || b.Count<=0 || !Fresh(b,now))continue;
            if(b.Count>int.MaxValue-n)return default; // The hover label requires an exact count.
            n+=b.Count;
            if(b.Price>vendor && (best==null || b.Price>best.Price))best=b;
        }
        return (best,n);
    }

    internal static bool Fresh(Bid b,DateTimeOffset now)=>b.Expires>now && b.Captured<=now &&
        now-b.Captured<TimeSpan.FromMinutes(15);

    internal static (long units,long total) QuoteOrders(IEnumerable<Bid> source,string side,long requested=1){
        long units=0,total=0;
        // The order book is sorted highest bid first, lowest ask first.
        foreach(var o in source){
            if(units>=requested)break;
            if(o.Side!=side || o.Price<=0 || o.Quantity<=0)continue;
            long take=Math.Min(o.Quantity,requested-units);
            long cost=take*o.Price;
            if(cost>long.MaxValue-total)return default; // Never quote a wrapped or partial total.
            units+=take;
            total+=cost;
        }
        return (units,total);
    }
}
