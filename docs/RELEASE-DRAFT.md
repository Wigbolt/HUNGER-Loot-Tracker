# HUNGER Buddy RC188 — Faster loot prices, steadier raid totals

**Windows x64 · Unsigned pre-release**

[Download the Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.188/LootTracker-1.0.0-rc.188-win-x64.zip) · [Verify the download](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.188/SHA256SUMS.txt) · [Installation](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/v1.0.0-rc.188#your-first-raid)

**Open a barrel, check the next item and take it.** RC188 cuts the wait for the next price, keeps confirmed prices steady through brief recognition errors and removes the label as soon as Buddy can verify the empty slot.

![Three Damp Rags in a raid with the green F7 buyer offer below the tooltip](raid-hover.png)

*The vendor pays 12 copper for this stack. A player offered 50 silver for each rag. Press **F7** to check the order.*

## Where you get time back

| Action | Before | After | Time saved |
|---|---:|---:|---:|
| Confirm a marked Jacques Folly Key in storage | 482 ms | **194 ms** | 287 ms · 60% |
| Show a stash change in the top bar | 208 ms | **113 ms** | 94 ms · 45% |
| Show the first inventory total of a raid | 141 ms | **66 ms** | 75 ms · 53% |
| Show the first container price from a readable panel | 108 ms | **94 ms** | 14 ms · 13% |
| Add another price next to one already on screen | 77 ms | **29 ms** | 48 ms · 62% |
| Replace the last label with a different slot | 78 ms | **30 ms** | 48 ms · 62% |
| Restore a price after an interrupted read | 79 ms | **31 ms** | 47 ms · 60% |

Local medians from separate comparisons during RC188 development. Savings use unrounded timings. The first four tests include Windows composition. The last three start with a usable item reading and end with the price window update. These actions overlap, so the savings do not add up to a total per raid.

## Looting and item recognition

- **New discoveries.** Buddy checks sooner when another item becomes readable, including after a missed read. Up to two early retries are allowed until another item is confirmed. An unreadable slot cannot keep the scanner running at the faster rate.
- **Empty slots.** A glow under the cursor could leave a price behind after a pickup. Buddy now checks all four empty corners. In ten repeats, the 55 copper Cloth Armour Plate label cleared on the first empty scan **10/10 times, up from 5/10**. Five of those checks previously took another 266–267 ms. Iron Nails beside it kept its 70 copper label.
- **Cashmere Shawl.** The cursor could make a 678 copper shawl look like 71 copper Madder Root. Buddy checks the artwork outside the cursor and the stack count. In a targeted replay the shawl stayed confirmed for **79 of 79 samples**, up from 11.
- **Latch Hook and Burgundy Ragout.** One wrong reading could briefly replace these with Tempered Trigger Arm or Seamstress Needle. The price disappeared for about 64 ms and the entire overlay could blink if it was the only label. Buddy can now keep the displayed price through one disagreement when the icon contours, position and quantity still match. A click, missing item or changed stack bypasses that protection. The temporary label never enters your raid history.
- **Last item.** Buddy checks sooner after Ctrl+clicking the last item when the next regular check would be late. In the timer test the 95th percentile fell from **79 to 48 ms**.

## Hover prices, Trading Post and crafting

- **One hover, two prices.** Buddy measures the tooltip while waiting to show the vendor price. When two readings agree, the green F7 offer can appear in the same scan. On a Tortoise Shell replay the bid went from two samples behind to the same sample. No additional market request is needed.
- **Offer placement.** The green ribbon stays below the tooltip and draws in front of overlapping container prices. A neighbouring label can no longer cover the bid. If the tooltip is still moving, the vendor price can appear first.
- **First recipe click.** Opening a crafting option used to resize the price window and briefly hide the animation before painting finished. The first click now keeps the price layer visible. Window resizes dropped from **12/12 to 0/12**, and median first-click processing fell from **5.20 to 3.05 ms**.
- **Price animations.** Buddy prepares drawing resources and reserves space for the first slide in advance. In one 24-pair test the first bitmap upload fell from **1.25 to 0.28 ms** and the first slide from **9.15 to 7.73 ms**. The animation plays at its original speed.

## Inventory, raid history and switching windows

- **Backpack and purse.** An equipment tooltip could hide five items and make the tracked value jump. Buddy keeps the last reliable total through the covered view. A 195-sample check also verified that the next Toy Doll pickup still added 172 copper.
- **Lockbox transfers.** Dragging an item from your bag to the lockbox can temporarily hide both ends of the move. Buddy waits for a verified destination before reconciling the pickup. Moving Chipped Flint this way counts it once in expedition history.
- **First inventory total.** Buddy brings forward the second check when it needs a starting value. Both reads still have to agree.
- **Alt+Tab and panel changes.** Windows cursor and focus notifications can bring forward a pending check. The regular timer stays active when a signal is missing or late. Walking around without an open panel keeps the same scan interval.

- **First HUD draw.** When the price layer has already prepared the graphics device, the HUD can reuse it on the same GPU. In 24 paired tests, median window and renderer setup fell from **20.74 to 4.75 ms**. Including preparation, the first HUD test went from **359 to 314 ms**.

## My Stash and Weapon Storage

- **Faster progress bar.** A completed scan can go straight to the interface instead of waiting for the next Château update. Median handoff time fell from **92.95 ms to 0.024 ms** in the isolated test. The complete bar update is measured separately above.
- **Shared icons.** Scroll through storage first, then hover the remaining red marks. A readable tooltip now prioritizes two independent checks of that slot. Keys with matching artwork still need both checks.
- **Weapon Storage.** Fixed an alternate shape of the digit 8 that could leave Buddy showing **Check capacity badge** at **28 / 30**. The screenshot check returned 28 weapons on both passes. Covered digits still fail validation.
- **Opening and reopening storage.** Buddy can prepare pixel memory in the Château and reuse it for another opening within 30 seconds. This reuses memory only. The new scan reads the current contents. Median buffer setup fell from **2.72 to 1.75 ms** on reuse, at the cost of retaining about 14 MiB per 1440p buffer for longer.

## Scanner performance compared with RC187

| Repeated scanner task | RC187 | Early RC188 | Speedup |
|---|---:|---:|---:|
| Match 10 unchanged icons | 0.283 ms | 0.070 ms | **4.03×** |
| Read 50 stack counts | 0.134 ms | 0.026 ms | **5.24×** |
| Read 50 scaled stack counts | 0.214 ms | 0.026 ms | **8.13×** |
| Process a 16:9 stash frame | 3.254 ms | 2.618 ms | **1.24×** |
| Process a 16:10 stash frame | 2.495 ms | 1.807 ms | **1.38×** |
| Process a 32:9 stash frame | 3.666 ms | 2.765 ms | **1.33×** |

Buddy reuses exact matches, batches stash calculations and reuses drawing buffers. The biggest gains apply to repeated inputs. A whole frame includes detection, positioning and other work.

## How we checked it

Across 28 recordings, 4,940 sampled frames yielded **1,223 matching panel observations** through the hover update. Separate storage comparisons matched **220/220 images** across 16:9, 16:10 and 32:9. The later gear, weapon counter and flicker fixes have separate targeted checks. The flicker checks use simulated item sequences. Matching earlier results includes previously unknown items.

These measurements come from one Windows PC. Some slow frames took longer, including a container p99 of 132.21 ms versus 130.80 ms in the first-price test. We have no measured game FPS increase or new live AMD GPU result.

[Full timings, test methods and trade-offs](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.188/docs/RC188-performance.md) · [Compare RC187 and RC188](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.187...v1.0.0-rc.188)

## Updating

Finish your raid, then choose **Settings → Updates → Update & Restart**. For a manual install, verify the ZIP, extract it to a writable folder and run `LootTracker-1.0.0-rc.188.exe`. Requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

[Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Join Discord](https://discord.gg/RTkhmy8ZMt) · [Support development on Ko-fi](https://ko-fi.com/wigbolt)
