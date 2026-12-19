// SPDX-License-Identifier: GPL-3.0-only
partial class Loot {
    static int CheckedCount(Product item,int n) => QuantityRules.CheckedCount(item?.max ?? 0,n);
}
