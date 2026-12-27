# HUNGER Buddy RC193 · Compare offers and sell from your stash

**[Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.193/LootTracker-1.0.0-rc.193-win-x64.zip)** · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.193/SHA256SUMS.txt) · Unsigned pre-release

You can now compare offers on items in your stash without moving them into your bag. Check who pays more before you cross the Château.

## Sell from your stash

1. Open a trader and select the **Stash** tab on the right. Buddy switches to **Sell Stash**.
2. Scroll slowly and pause after each move. Buddy adds stacks as it confirms them. Prices are **per unit**.
3. Pick an item and choose **Compare**. Your visits take priority. If Community Prices is on, Buddy can also show estimates from other players for your reputation rank and the current restock.
4. Sell in the game as usual. If the contents change, let Buddy rescan. Switching back to **Inventory** clears the trader’s stash list.

Visit each trader once so Buddy can learn your rank. A missing offer can mean the scan is incomplete or there are too few matching reports. Check the in-game price before selling, especially at 720p.

## Stash and trading fixes

- **Over capacity after crafting?** General and Weapon Storage now count the extra slots. At 290/264, scroll through all 290 slots and press **F8** to review them.
- Empty backpack slots are less likely to appear as bags. Shop tooltips stay visible as you move onto a price. **Buy Items** can recover your selection after a brief interruption.
- If you turn price sharing off and back on while the upload queue is locked, Buddy discards reports from the earlier session.
- **View all bids** follows your latest stash count. Resizing the order list keeps the visible orders in range. A refreshed order can no longer trigger an old click action.

## Raids, displays and stability

- Split stacks moving through the lockbox get another check before Buddy counts them. Heavy Ammunition prices leave the ammo count visible.
- Improved matchmaking, spawn and extraction detection at **5120 × 2160**, with better text scaling on the stash bar and highest bid card.
- Buddy handles interrupted window capture, a busy raid history file and a stalled update more safely. Adding the first material to an empty wishlist no longer crashes the overlay.

## Update

Finish your raid and choose **Settings → Updates → Update & Restart**. For a manual install, close Buddy, extract the Windows ZIP into a writable folder and run `LootTracker-1.0.0-rc.193.exe`. New users need the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Use the English game UI, default scale and borderless fullscreen on your primary display.

**Before going back to RC192**, close Buddy and back up `%LOCALAPPDATA%\HungerLootTracker`. RC192 can show an over-capacity stash as empty and overwrite it on the next save. It also ignores pending changes in `quotes.json.next`.

[Report a problem](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your resolution, display mode and the steps that triggered it. A screenshot helps with recognition issues.
