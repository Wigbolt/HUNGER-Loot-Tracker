// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;

partial class Loot {
    // Local review against build 52195. Do not overwrite a newer upstream stack size.
    static readonly HashSet<string> FiveStacks = new(StringComparer.Ordinal) {
        "Cloth Armour Plate", "Leather Armour Plate", "Ceramic Armour Plate",
        "Steel Armour Plate", "Damascus Armour Plate", "Crude Ampoule", "Basic Ampoule",
        "Robust Ampoule", "Ambrosia", "Empusa's Tonic"
    };
    static int CatalogLimit(string name,int original) =>
        original==1 && FiveStacks.Contains(name) ? 5 : original;

    static int CheckedCount(Product item,int n) =>
        n<1 || (item!=null && item.max>0 && n>item.max) ? -1 : n;
}
