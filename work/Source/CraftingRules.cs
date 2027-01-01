// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

internal static class CraftingRules {
    internal record Quote(long? Cost,long? Output){
        public long? Difference=>Output-Cost;
        public double? Margin=>Output>0 ? 100d*Difference/Output : null;
    }

    internal static long? Amount(long? unitPrice,int units,int crafts)=>
        unitPrice*units*crafts;

    internal static Quote Estimate(Dictionary<string,int> parts,int crafts,long? outputPrice,
        Func<string,long?> price){
        long? cost=0;
        foreach(var part in parts)cost+=Amount(price(part.Key),part.Value,crafts);
        return new Quote(cost,Amount(outputPrice,1,crafts));
    }

    internal static void AddMaterials(Dictionary<string,int> totals,Dictionary<string,int> parts,int crafts){
        foreach(var part in parts)
            totals[part.Key]=totals.GetValueOrDefault(part.Key)+part.Value*crafts;
    }
}
