# HUNGER Buddy RC191 — Compare trader offers and track your loot

**[Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.191/LootTracker-1.0.0-rc.191-win-x64.zip)** · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.191/SHA256SUMS.txt) · Unsigned pre-release

**Is it worth walking to another trader?** You can now find out with just one item in your bag. Bring it to two shops before either restocks, let Buddy read the timer and price at each one, then select the item in **Sell items → Compare**.

## One item or the whole bag?

- **This item** lists the bids Buddy saw for that exact item. In one of our test runs, Jean Fondeur offered **11.4% more** than Eloise for a Robust Ampoule. Select another item to check its own offers.
- **Whole-bag estimates** kick in automatically when Buddy can verify each trader’s rate from three distinct item values. Three stacks of the same item count once. Equipment and toolbelt slots stay out of the list until you choose to include them.

![Compare showing eight trader offers for a Robust Ampoule and the seven arrow levels](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.191/trader-compare-reynauld.png)

*Reynauld pays the most for a Robust Ampoule among the eight traders shown. Piro pays 4.2% less, even though both offers earn two green arrows.*

## What the seven arrow levels mean

The **arrows beside trader names** show where an offer falls in the full payout range, including reputation. Three red arrows mark the low end, a yellow diamond marks the middle and three green arrows mark the high end. The best offer you’ve seen today can still land in the middle.

If rounding leaves two possible levels for an item, Buddy shows the price without an arrow. Arrows are on by default. Change **··· → Trader arrows** and Buddy remembers your choice after a restart. Thanks to **Zovc** for the idea!

## Buying, selling and the Trading Post

![Sell items showing a higher Trading Post bid for Blacksmith’s Tongs at Reynauld](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.191/trader-player-offer-reynauld.png)

*Reynauld has the highest trader offer for Blacksmith’s Tongs at 1s 77c each. The blue shop icon flags a player offering 15s 63c each on the Trading Post.*

- **Blue shop icons** flag higher player bids. Select the item to check the Trading Post order.
- **Buy items** compares the current asking price with the last matching offer at the same shop, reputation rank and stack size. Set a minimum discount to find deals.
- **Buy** and **Sell** remember your search, selection, sort order and scroll position separately. Short scan interruptions are less likely to bounce you back to Sell.
- Shop tooltips leave more of the panel visible. If recipes or missives share an icon, hover the item in the shop or your inventory so Buddy can read its title.

## Fewer trips as community prices grow

**We need to collect prices first.** Visit each trader once so Buddy learns your reputation on this PC. Use **Main** and **Second** for different characters. Visit again when your rank changes.

After a restock, **Community estimate** can save you a trip once two independent installations agree on a current rate for your trader and rank. Coverage will take time to build. **Your visit** takes priority and shows how recently you checked the shop yourself.

**Share trader prices is checked on the welcome screen.** Both **Continue** and **×** save the current choice. Uncheck it to stay local. For downloads without sharing, choose **Settings → Trading Post → Community prices → Read community prices only**.

<details>
<summary>What gets shared and what happens offline?</summary>

Reports include the trader, rank, restock time, shop offers, a per-trader code and a verified rate when available. Screenshots, inventory lists and individual bids on your items stay on your PC.

Local comparisons work offline. A failed refresh leaves valid community prices available. Buddy retries pending uploads after a connection loss or restart until just before restock. Turning sharing off clears pending uploads.

</details>

## Loot, stash and expeditions

- **Inventory + Loot** reads more of your bag while a container is open, including partial Heavy Ammunition stacks. If a slot is still missing, move the pointer away and press **Tab** for a fresh scan.
- **Stash and lockbox** tracking handles more key and recipe transfers. A Pit Key with three uses left now counts as one key.
- **Recent expeditions** now opens the loot breakdown inside the launcher. Go back to your place in the list or use **Copy to share** for the illustrated report.
- **Smaller and ultrawide layouts** get improvements to trader, map and party recognition. Small digits can still be hard to read.
- **Recording and streaming** no longer require a special shortcut. Desktop recordings may include the overlay. The always-visible HUD now has a softer background.

## License change in RC191

You can read, build and change the code, and share free forks under the [HUNGER Buddy Community License 1.0](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.191/LICENSE). Paid versions and fundraising for shared forks are prohibited, including optional donation buttons and links. You can earn money from gameplay videos and livestreams. RC190 and earlier releases keep their original terms.

## Updating

Extract the ZIP to a new folder. Close the previous version from the system tray before starting Buddy. Your settings and raid history stay on this PC.

[Join the HUNGER Buddy Discord](https://discord.gg/RTkhmy8ZMt) · [Support development on Ko-fi](https://ko-fi.com/wigbolt)
