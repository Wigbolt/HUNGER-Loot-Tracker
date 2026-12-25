// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
partial class Loot {
    static int CheckedCount(Product item,int n) => QuantityRules.CheckedCount(item?.max ?? 0,n);
}
