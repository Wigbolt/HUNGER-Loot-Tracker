// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

internal static class QuantityRules {
    // Local review against build 52195. Do not overwrite a newer upstream stack size.
    static readonly HashSet<string> FiveStacks = new(StringComparer.Ordinal) {
        "Cloth Armour Plate", "Leather Armour Plate", "Ceramic Armour Plate",
        "Steel Armour Plate", "Damascus Armour Plate", "Crude Ampoule", "Basic Ampoule",
        "Robust Ampoule", "Ambrosia", "Empusa's Tonic"
    };
    internal static bool IsFiveStack(string name) => FiveStacks.Contains(name);

    internal static int CatalogLimit(string name,int original) =>
        original==1 && IsFiveStack(name) ? 5 : original;

    // A non-positive limit carries no maximum evidence. Zero is not a confirmed stack.
    internal static int CheckedCount(int maximum,int count) =>
        count<1 || (maximum>0 && count>maximum) ? -1 : count;

    // TagPrice's fallback is only for display. It must not confirm an unknown reading.
    internal static long DisplayPrice(int quantity,int unitPrice) =>
        (long)Math.Max(1,quantity)*unitPrice;
}
