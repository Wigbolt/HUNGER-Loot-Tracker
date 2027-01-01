// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Linq;

partial class Loot {
    sealed record ShopOffer(string Name,int? Badge,int Copper,int Votes) {
        public override string ToString()=>Name+(Badge.HasValue?$", badge {Badge}":"")+
            $", {Votes} {(Votes==1?"report":"reports")}, {FormatMoney(Copper)}";
    }

    sealed record ShopTrader(string Vendor,long? Until,ShopOffer[] Offers) {
        public override string ToString()=>Vendor;
    }

    static ShopTrader[] ShopTraders(PilotResult[] prices,IReadOnlyDictionary<string,string> names,int rank,long now){
        // Use the pilot's existing guard against timer drift at the restock boundary.
        var active=prices.Where(row=>row.Rank==rank && row.Until>now+5)
            .ToDictionary(row=>row.Vendor,StringComparer.Ordinal);
        return TraderPilot.PublicVendors.Select(vendor=>{
            if(!active.TryGetValue(vendor,out var row))return new ShopTrader(vendor,null,[]);
            var offers=row.Stock.Where(ask=>names.ContainsKey(ask.Item))
                .Select(ask=>new ShopOffer(names[ask.Item],ask.Badge,ask.Copper,ask.Votes)).ToArray();
            return new ShopTrader(vendor,row.Until,offers);
        }).OrderBy(trader=>trader.Until??long.MaxValue).ThenBy(trader=>trader.Vendor,StringComparer.Ordinal)
            .ToArray();
    }

    static ShopTrader[] SearchShopTraders(ShopTrader[] traders,string term)=>term.Length==0?traders:
        traders.Select(trader=>trader with {Offers=trader.Offers.Where(offer=>
            offer.Name.Contains(term,StringComparison.OrdinalIgnoreCase)).ToArray()})
            .Where(trader=>trader.Offers.Length>0).ToArray();
}
