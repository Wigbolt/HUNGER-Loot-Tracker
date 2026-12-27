// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;
using System.Collections.Generic;

partial class Loot {
    // All coordinates use the normalized 1440p grid. A viewport may be taller.
    sealed record ShopGrid(int Scroll, int Bottom, int Left=1301);
    sealed record StashCell(int Slot, Rectangle Bounds, TraderBid Bid, bool Empty=false);
    sealed record StashList(TraderQuote[] Items, Dictionary<int, Rectangle> Visible, string Status){
        public TraderQuote[] Slots {get;init;}=Items;
    }
}
