# HUNGER Buddy 1.0.0-rc.198

Windows x64 · Unsigned pre-release · LootTracker-1.0.0-rc.198.exe

## Inventory and quest hotfix

- **Weapon Storage** checks blade details and the hovered title to help identify the Zweihander. If a red review mark remains, hover the sword until the game shows its name. You can also use **My Stash → Scan Review** to correct the slot.
- **Quest and daily icons** use the visible part of a highlighted item to keep the marker steady while hovering items such as Rottenstone. Stash markers and cards stay visible when the game tooltip covers the scrollbar, including when item prices are off.
- **Inventory** rechecks a previously confirmed item such as Brass Plate when the hover highlight obscures it. An unreadable quantity can still hide the price until you move the pointer off the number.
- **Ultrawide** inventory scans now check which slots a quest card covers on 21:9 and 32:9 screens.
- **Scan Review** enables Apply as soon as you type a valid quantity. Clearing the selection disables Apply.
- **Quests** keeps the search prompt behind an open map when you resize the window or change display scaling. The setup text scrolls with the controls on small screens. Journal retries skip an unused screen capture.

## Updating

Finish your raid and back up `%LOCALAPPDATA%\HungerLootTracker`. In RC139 or later, use **Settings → Updates → Update & Restart**. For an older version, verify the Windows ZIP against **SHA256SUMS.txt**, extract it to a fresh folder and run **LootTracker-1.0.0-rc.198.exe**. Keep the previous executable and backup until you have checked your profiles.

## Previous releases

# HUNGER Buddy 1.0.0-rc.197

Windows x64 · Unsigned pre-release · LootTracker-1.0.0-rc.197.exe

## Track quests from your journal

Buddy now keeps a quest list for each character. Start with **Settings → Quests**. The first time you open this version, the setup window explains both switches. You can change them later without losing progress.

- **Track quests in game** enables automatic recognition, journal feedback and the F4 helper. Switch it off to use the launcher as a manual checklist.
- **Quest item icons** controls the marks and hover cards on loot and stash items. Under **Settings → Quests**, choose Regular quests, Dailies, Weeklies and Monthlies independently. These filters apply to active and future quests. Shared items still show the enabled quests. Turning off all icons keeps your choices and leaves F4 available while tracking is on. Stash review warnings and crafting markers are separate.

### Your first scan

1. Choose the character you are playing in Buddy. Enable the overlay and automatic detection, then return to HUNGER.
2. Press **J**. Visit each journal tab, including timed quests and completed quests. Pause until the badge shows what Buddy read.
3. Scroll slowly, pausing with each group of titles visible. Buddy reads the visible rows. Press **F5** to retry if a title is missing.
4. Open **Quests** in Buddy or press **F4** in the game to check the result. Repeat the scan after changing characters or if a hand-in was missed.

## Plan a run

The launcher includes **99 quests**, including **32 dailies**. Switch between regular quests and dailies, search by title, then select a quest for its objectives, locations and rewards. Quests without a shopping list still show what to do. Item and coin icons help distinguish rewards.

Compare a single quest with **All active items** to see how much to keep. Buddy combines confirmed stock across General and Weapons. With a partial stash scan you may own more than Buddy can see. Manual estimates do not count as confirmed stock.

### What happens when a daily returns?

Buddy looks for matching acceptance notifications and can recognize certain unambiguous hand-ins. If the result looks wrong, scan the journal again. A complete timed list can retire missing automatically tracked dailies. A partial list does not clear the rest.

A scanned daily can return to tracking when Buddy reads it as active again, even if it was completed yesterday. There is no midnight reset. Manual choices such as **Complete** or **Stop tracking** stay in place until you choose **Resume auto** for that quest.

## F4 in the game

With HUNGER focused, press **F4** to review tracked quests, switch steps or **Untrack** a quest without leaving the game. Like the Trading Post, the helper opens in its own focused window so you can click through objectives and maps during a raid. The raid keeps running. **Esc** or the close button exits directly, even from a map. If another app owns F4, use the launcher.

### Find a destination

Choose **Show on map** below a supported objective. Use the numbered destinations or Previous and Next, then roll the mouse wheel over the location to zoom. **Back to quest** returns to the details. Locations are available for selected steps on Sarlat Farm, Jacques Bridge and Sombre Forest. A marker indicates a suggested destination, not your live position.

Map previews and larger maps load online from HUNGER Companion, including when you browse manually with tracking off. With tracking enabled, opening Quests can also check the public daily list for changes. That comparison does not overwrite your list. These requests do not send your screenshots or quest progress. The built-in objectives are available offline.

## Know what to keep

A **gold exclamation mark** means an active quest needs the item. **Blue** means it may be useful later. An **hourglass** identifies a daily. Hover to see the quest and quantity. A **red exclamation mark** asks you to check an uncertain stash reading.

## Stash, shop and display fixes

- Review uncertain stash slots, search for the right item and correct an estimate. Suggestions can be enabled per character.
- Loot markers sit in the upper corner to keep item recognition stable while you inspect a container.
- Quest marks clear while scrolling the stash and return after the grid settles. Scrolling over the right inventory should leave the left grid alone.
- The extra gray estimate strip has been removed from loot hover. Regular prices remain available.
- Improved recognition of both trader layouts at 3840 × 2160 and reading of single quantities and prices. My Stash and the sidebar adapt better to narrow windows and Windows display scaling.

## Install or update

Finish your raid, close Buddy and back up `%LOCALAPPDATA%\HungerLootTracker`. Keep your previous executable. On RC139 or later use **Settings → Updates → Update & Restart** once the release is available.

For a manual install, especially before RC139, check the Windows ZIP against `SHA256SUMS.txt`, extract it to a new writable folder and run `LootTracker-1.0.0-rc.197.exe` as a standard user. Older updaters may reject executables over 32 MiB. You need the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

To roll back, close Buddy, keep a separate copy of the newer data and restore your pre-upgrade backup before opening the previous executable.

## Previous releases

# HUNGER Buddy 1.0.0-rc.196

Windows x64 · Unsigned pre-release · LootTracker-1.0.0-rc.196.exe

## Shop offers

- Open **Traders → Shop offers** to browse community reports from 19 traders. Choose **Reputation 1–4** and search for an item across shops. Enable **Community prices** in **Settings → Trading Post** to read offers without sharing your own prices.
- Compare purchase prices, item icons, badge variants and report counts. Hover over a shortened name to read it in full. Stock quantities are unknown and traders may have more items.
- Trader portraits are ordered by reset time. Buddy distinguishes an unknown reset from a reported reset with no confirmed offers at your rank. Saved data is labeled when offline.
- **Ctrl+F** focuses search and **Esc** clears it. Navigate with Tab and the arrow keys. Changing reputation preserves scroll position. A price refresh keeps the same item and badge selected if still available.
- Switching traders clears the previous list immediately. Countdown ticks redraw only the digits, keeping portraits and the gold focus border steady.

## Overview and readability

- Switch heroes from the sidebar between raids. Use **+** to add a hero or **…** to see the full roster. **Character** and **Traders** group related tools. The sidebar shows overlay status and the next confirmed shop reset for the selected reputation.
- The character picker introduced in RC195 has a new layout. Portraits now show **Active**, **Switch** or **Add** so you can see what each card does. Empty slots keep their **+** button and match the darker Overview colors.
- Add and remove confirmations show the hero and the action. Keyboard focus and screen reader prompts are clearer. Tall windows can show two rows of portraits.
- Patch notes have illustrated highlights, a single-line version badge and grouped offline notes for RC196 and RC195 under **View all ↗**. **Join Discord** and **Support on Ko-fi** explain where each link goes.
- Buddy now bundles an Inter-based typeface for the launcher, prices, tooltips and report images. The executable includes the font licenses.

## Profiles, stash and raid reports

- Buddy asks you to restore a missing profile folder instead of creating an empty replacement. It also guards the active character folder against moves during use.
- Switching heroes retries a locked stash save while protecting the last complete scan from a partial estimate. If the scan is invalid, rescan before switching.
- Pending raid details and playtime now stay with the correct raid even after another raid starts. Buddy retries saves before switching or closing, keeps report images paired with their raid and skips deleted reports. A failed save can block switching. Resolve file locks before exiting because pending changes are held in memory.

## Updating from RC195 or earlier

Finish your raid, close Buddy and back up `%LOCALAPPDATA%\HungerLootTracker`. Keep your old executable. RC195 profiles carry over. On RC139 or later, use **Settings → Updates → Update & Restart** once the release is available.

Buddy now packages both pre-release and stable builds with a 128 MiB limit each for the ZIP and executable. Item catalogs use lossless compression. Older updaters with a 32 MiB limit may reject this build. **Before RC139**, verify the Windows ZIP against `SHA256SUMS.txt`, extract it to a new writable folder and run `LootTracker-1.0.0-rc.196.exe`. You need the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

To roll back, close Buddy, keep a separate copy of the newer data and restore your pre-upgrade backup before opening the old executable. RC193 cannot read additional hero profiles.

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [Support on Ko-fi](https://ko-fi.com/wigbolt)

## Previous releases

# HUNGER Buddy 1.0.0-rc.195

Windows x64 · Unsigned pre-release · LootTracker-1.0.0-rc.195.exe

## Overview and character profiles

- **Overview** opens by default with hero slots, **Patch notes**, **Join Discord**, and the optional **Buy me a coffee** link. **View all ↗** opens the RC195 and RC194 patch notes offline in a resizable window.
- After Quick setup, click the first **+** and confirm Eva, Gabriel, Hugo, Marie, Otto or Serine. Your first hero uses the Buddy data already on this PC, including data from RC193. Stash scans, crafting plans, raid reports, and personal trader history are separate for each hero. HUD and Quick setup preferences are shared.
- Tracking waits for your first choice. If HUNGER is in the foreground, a small reminder asks you to return to Buddy and choose a hero.
- Use another **+** to add and switch to an unused hero, or click a saved portrait to switch. Switch between raids before opening your in-game stash. Buddy restarts with the selected profile while HUNGER stays open.
- Click a portrait's **X** and confirm to remove its slot. Buddy archives the profile and leaves its files in place. Adding the hero again starts empty. Removing the active hero restarts Buddy into another saved profile or returns to character selection if none remain.
- Overview clears the raid action once a report is saved. **View report** remains available in **Expeditions**. Buddy retries pending report writes before switching heroes and can recover malformed raid duration files.

## Raid, trader and stash fixes

This release includes the work from the unreleased RC194 development build.

- Buddy requires two matching readings for starting pouch coins. Item tracking can start during that check. A brief inventory misread no longer becomes a permanent pickup. A report saved during verification uses the last settled inventory and is marked partial.
- Repeated capture frames count once. Item recognition checks the icon rim. Unidentified Epic Keys and unreadable transfers through the lockbox are handled more conservatively.
- Trader visits made while history loads remain in comparisons. Buddy retries locked history files and withholds uncertain reputation hints. Trading Post, Crafting and My Stash agree on item names regardless of capitalization. Invalid order directions leave the last usable market snapshot in place.
- F7 waits for a scan in progress. A stash refresh clears stale click targets. Pending stash saves survive busy diagnostic logs, and a failed write no longer blocks later jobs.

## Before upgrading

Finish your raid and close Buddy before backing up `%LOCALAPPDATA%\HungerLootTracker`. Keep the old executable and the pre-upgrade backup.

**Rolling back to RC193:** Close Buddy. Move the current RC195 data folder to a separate location to preserve your profiles. Restore the pre-upgrade backup as `%LOCALAPPDATA%\HungerLootTracker` before starting RC193. RC193 reads the restored folder and cannot open additional RC195 hero profiles. See the [installation and data guide](README.md#updates).

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [Buy me a coffee](https://ko-fi.com/wigbolt)

## Previous releases

# HUNGER Buddy 1.0.0-rc.194

Windows x64 · Unsigned local test build · LootTracker-1.0.0-rc.194.exe

## Raid tracking

- The starting pouch balance needs two matching readings. Item tracking can start while coins are still being verified.
- A single misread stack no longer adds permanent pickups to your report. If a raid ends during verification, the report uses the last settled inventory and marks the result as partial.
- Switching between a container and your inventory keeps unidentified epic keys and unreadable lockbox transfers from changing your haul.
- Reused desktop frames no longer count as a second inventory or stash scan. Item recognition checks the full icon, including its rim.

## Traders, market and storage

- Visits made during history loading stay in comparisons. Buddy retries locked history files and withholds uncertain reputation hints.
- Trading Post, Crafting and My Stash agree on item names regardless of capitalization. Invalid order directions leave the last usable market snapshot in place.
- F7 waits for a scan in progress. Refreshing stash data invalidates old click targets.
- Pending stash saves survive busy diagnostic logs. A failed write no longer blocks later jobs.

# HUNGER Buddy 1.0.0-rc.193

Windows x64 · Unsigned local test build · LootTracker-1.0.0-rc.193.exe

## Stability and panels

- If window capture fails to start, Buddy now releases temporary capture resources before shutting down the capture session. Closing the dashboard with a menu open also cleans up the menu safely.
- You can pin a material from an empty Wishlist or Materials tab. The Materials count in the wide Recipe Book updates as soon as you change the wishlist.
- In My Stash, **View all bids** now updates the quantity after a scan and keeps the order list in bounds when you resize the window. If stock reaches zero, bids stay visible without a sale total.

## Inventory and raid reports

- Moving a stack that includes supplies you brought into the raid no longer counts those pickups twice after a brief gap in the lockbox scan. Unidentified Epic Key labels stay visible when the container reshuffles.

- At 5120 × 2160, Buddy now recognizes matchmaking, the Sarlat Farm spawn and the solo extraction report. The recording covered one successful raid on this map.
- A Club in the toolbelt now gets the same detail check as a stowed Club. A round ammunition symbol can extend into the stack count. Buddy checks the gap and the digit twice before showing the quantity.
- Dragging a split stack into or out of your lockbox can briefly show the same stack twice. Buddy now checks the next scan before counting that extra stack. It also checks a brief gap when moving a stack back to your bag.
- Heavy Ammunition price labels leave the cartridge counter visible in your bag and on player loot. When the amount is unclear, the price can stay blank until Buddy can read it again.
- When a tooltip covers the inventory heading, Buddy can still pick up a newly visible stack between items beside a previously identified recipe. The gain still needs confirmation.
- Repeated copies of the same captured HUD frame no longer confirm a raid start on their own.
- If the history file is busy, confirming the same result again can recover the group size and game time. A late game timer can update the expedition without clearing the Atlas.
- If Buddy saved a raid but could not read the history back, the Atlas keeps the known raids and the new result. Trying to delete a raid first refreshes the list. Select the raid again after the refresh to confirm deletion.
- A late time, map or party update on an older raid now compares it only with raids that came before it.

## Stash and traders

- Switching back from Stash can dock the large Sell list while Buddy reads your inventory. A missing price no longer cancels a confirmed trader rate. A player bid on a different item no longer replaces an uncertain offer with a sell recommendation.
- The Stash tab is easier to detect in dim 2560 × 720 captures. The first row tolerates a one-pixel shift at the top. Gold brackets mark selected stash slots without covering the row edges, and the rescan notice stays visible for 2.5 seconds.

- Moving the pointer from the shop to a bag slot with no price no longer interrupts the trader panel or replaces the shop comparison.
- Switch to Stash at a trader to compare sell prices. Scroll slowly to add confirmed stacks to the list. Prices are per unit. Switching back to Inventory clears the stash list.

- The shortcut bar and highest bid card now compensate for extra text scaling. The stash scanner can read three-digit capacity badges with the wider spacing seen at 5120 × 2160 without Windows OCR.
- Trader tooltips stay readable when you move from an item onto its price. Buddy also checks for empty backpack slots behind its markers and for a separated leading 1 on stacks such as 16 rounds.
- Crafting can leave General Storage or Weapon Storage over capacity. Buddy now counts the extra slots and lets you review them in F8.
- A partial scan shows live progress. After you close or switch tabs, Buddy restores the last full scan if all readable slots and the capacity badge still agree. Choosing **Rescan stash** starts fresh.
- If another program briefly locks your stash file, Buddy retries a fully verified save up to three times. It checks for saved history again if the file was locked at startup.
- After a startup lock, a matching partial page can preserve the full stash. A manual rescan or a conflicting item on an earlier page prevents the old full scan from coming back, even after a tab switch.
- Reopening Buddy after selling items can keep your confirmed trader rate for that rank and restock. Conflicting bids with the same timestamp are withheld from the current comparison until you revisit the trader.
- **Buy items** keeps your selection and discount filter through short interruptions. After a restock, Buddy follows the selected item only if it can match a single offer with the same quantity.
- The Trading Post ignores clicks on an old order while the list refreshes. This also fixes a crash when the last order disappears.
- Buddy reads more scaled or dim capacity badges and narrow digits in trader prices. A stray number below an empty shop slot should no longer create an offer.
- Turning Community Prices off clears saved prices. If the price file is locked, Buddy records the reset or any confirmed withdrawals in a separate local file when the folder is writable. It can finish the correction offline once the file is available.
- If you turn price sharing off and back on while the upload queue is locked, Buddy discards reports from the earlier session.
- If another program locks the upload queue at startup, Buddy waits to recover queued reports and the server's retry time before uploading. Keep Buddy open while the file is busy so new visits can be saved.

## Settings

- The update button follows raid starts and ends while the window is open. If a replacement launcher hangs before confirming startup, Buddy waits for it to stop before restoring the backup. A locked temporary file no longer hides the original error.
- If Buddy cannot read your preferences at startup, it tries again twice. Choose **Retry** once the file is available or **Cancel** to exit safely. An unattended update stops before confirming the new installation if the file stays locked.

## Previous releases

# HUNGER Buddy 1.0.0-rc.192

Windows x64 · Unsigned local candidate · LootTracker-1.0.0-rc.192.exe

## Scanning and prices

- Inventory price labels stay visible for more items, including Wool and Saffron Threads. Buddy checks the exposed artwork again before showing a price.
- With hover prices enabled, Buddy can follow a recipe from a scrolled loot panel into your bag, even after a long hover or when the original slot empties. If the title or transfer is unclear, hover over the scroll in your bag.
- When several scrolls slide into new slots, Buddy keeps their confirmed names if it can verify the order. A conflicting title leaves the price blank.
- Sell Items shows when your selected item is out of view or waiting for a second scan. You can scroll back or select another row.
- Weapon Storage recognizes more Sabres, including the highlighted slot.
- The stash bar and F8 can recover after a manual New run or with Auto raid start off. They stay available when the screen is still and during the fade between storage tabs. Opening storage leaves your active raid and loot intact.
- Buddy can track the scrollbar when the pointer covers its centre and two nearby columns agree on its position.
- Buddy reads more scaled capacity badges directly. If English OCR is unavailable, it can use an installed Windows recognizer for numbers, including Russian. Item titles still require English OCR.
- Buddy clears old price labels if the game window moves or changes size during a scan. Return to borderless fullscreen on the primary display to resume scanning.
- A second check helps locate inventory and loot panels when their icons sit near the edge of the search area.
- Loot notifications use the confirmed rarity for items that share a name and icon. An ambiguous variant can leave the individual amount blank.
- When a tooltip hides part of a stash swap, Buddy waits for a clearer view before counting a possible duplicate. After a confirmed reshuffle, red markers show which slots still need a clear view.
- On stretched displays, Buddy checks the Items icon before accepting a corrected trader timer and reads tooltips at a consistent scale across both panels.
- Conflicting prices in the same restock suppress buy advice even during a timer read or after a restart.
- If a successful community refresh omits a shop close to restock, Buddy can hide its prices up to five seconds earlier. Connection failures keep the usual local countdown.

## Raid history

If another program briefly locks your raid history, Buddy retries the save up to three times. Closing Buddy during a save lets it finish. If the file stays locked, Buddy stays open and pauses automatic checks for a second. You can confirm the result again after unlocking the file.

## Settings

If a settings file is locked, Buddy tries to restore the previous files before you retry. The overlay changes only after saving succeeds. Existing settings and history keep their file formats.

## Previous releases

# HUNGER Buddy 1.0.0-rc.191

Windows x64 · Unsigned pre-release · LootTracker-1.0.0-rc.191.exe

**Who pays more for what’s in your bag?** Bring the same item to two shops before restock. Select it in **Sell items** and open **Compare** to see both offers. Even a single ampoule is enough when Buddy can verify both prices.

## At the trader

- **This item** compares bids Buddy actually read for the selected item. The percentage shows how much more another trader pays and **Your visit** tells you when you checked.
- **Whole-bag estimates** become available when Buddy can verify a rate from three different item values at each shop. Three stacks of the same item count once. You can include equipment and toolbelt slots separately.
- **Buy items** compares matching stock at the same shop, reputation rank and stack size. Set a minimum discount to find deals.
- **Trader arrows** show seven levels from low to high beside trader names. The yellow diamond marks the middle of the payout range. The percentage compares offers with the current shop. Use **··· → Trader arrows** to hide them. Thanks to Zovc for the idea.
- **Blue shop icons** flag higher player bids on the Trading Post.
- **Buy** and **Sell** keep separate searches, selections and scroll positions during a visit. Hover a recipe or missive in the game if Buddy needs its title.

## Fewer trips as players share prices

Visit each trader once so Buddy learns your reputation. Use **Main** and **Second** for different characters. After two independent installations agree on a rate for the same trader, rank and restock, **Community estimate** can save you another trip. Coverage will take time to build. Check the shop yourself if your rank changes or a rate is missing.

**Share trader prices is checked on the welcome screen.** Both **Continue** and **×** save the current choice. Uncheck it to stay local. You can also receive prices without sharing under **Settings → Trading Post → Community prices**.

Shared reports include the trader, reputation rank, restock, available shop prices, a per-trader code and a verified rate when available. Screenshots, inventory lists and individual bids on your items stay on your PC. Buddy keeps valid estimates through outages and retries pending reports after a restart until just before restock. Turning sharing off clears pending uploads.

## In raids and back at the Château

- Improved bag scans while looting, including partial Heavy Ammunition stacks. If a tooltip covers a slot, move the pointer away. **Tab** still gives you a fresh scan.
- Improved key and recipe recognition in the stash and lockbox, plus trader and raid detection on smaller and ultrawide layouts.
- Open a recent expedition inside the launcher, inspect its breakdown and use **Copy to share** for the illustrated report.
- The always-visible overlay has a softer background. Recording and streaming work with a normal launch. Desktop recordings may include the overlay.

## License change in RC191

You can read, build and change the code, and share free forks under the [HUNGER Buddy Community License 1.0](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.191/LICENSE). Paid versions and fundraising for shared forks are prohibited, including optional donation buttons and links. You can earn money from gameplay videos and livestreams. RC190 and earlier releases keep their original terms.

## Previous releases

## RC190 · Inventory prices

**Merry Christmas!** 🎁

One last slot in your bag and three things worth taking? Open your inventory and compare their vendor prices at a glance. You can now see prices right on the items during a raid, without hovering over each one.

## Make it yours

The first time you open Buddy after updating, you’ll see a preview with five items. Try a few looks, switch prices on or off, then choose **Save settings** or **Keep current**. New players can set this up during Quick setup.

You can change everything later under **Settings → Overlay**.

| Option | Choices |
| --- | --- |
| Inventory prices | On or off |
| Style | Classic, Fade, Engraved, Tinted, Split, Pennant or Tinted Fade |
| Size | Small, Medium or Large |
| Price display | Per stack (default) or per item. This also applies to hover and container prices. |

**Try Tinted Fade on Medium** if you want to keep the item artwork easy to see. Hover still gives you extra details such as Trading Post bids and crafting hints when enabled.

For items worth at least one gold, the small labels leave out copper to save space. Your raid total still counts every coin. Some recording tools may leave the labels out of captures.

## Also in this update

- Steadier prices when hovering over equipment or moving items between slots.
- Better missive tracking when a pickup changes the order of your bag.
- Improved recognition of Brass Plate and Bag of Maratha.
- Fewer false prices while dragging a recipe into the lockbox.
- Settings and other dialogs now dim the window behind them.
- A little Christmas greenery, gold ornaments and winter lights in the Expedition atlas for December.

**[Join the HUNGER Buddy Discord](https://discord.gg/RTkhmy8ZMt)**

Happy holidays and good luck getting that loot home!

— Wigbolt

# HUNGER Buddy 1.0.0-rc.189

Windows x64 · Unsigned bugfix pre-release

- Price labels stay visible through brief recognition gaps when hovering items or moving loot out of a container. Wide weapons get a second check when the first match disappears.
- Missives with the same icon retain their identity through more pickups, drops and inventory shifts.
- Improved hover recognition for Filthy François' Secret Diary and The Lefèvre Findings.
- Added a fallback for accented titles during the existing hover retry. Small or blurred text may still remain unreadable, especially at 720p.
- The Erosion of Conscience now uses its rarity marker to distinguish Epic and Legendary prices.
- The stash bar shows “Price uncertain” when a title matches conflicting prices, including the two identical Empusa's Tonic recipe entries. Unverified prices stay out of confirmed totals.
- First-time setup now recommends Windowed Fullscreen (Borderless). Exclusive fullscreen may cause freezes or crashes with F6–F8. This patch adds a warning. The crash itself remains under investigation.

Extract the full ZIP and run LootTracker-1.0.0-rc.189.exe.


# HUNGER Buddy 1.0.0-rc.188

Windows x64 · Unsigned pre-release

## Scanner performance compared with RC187

| Scanner task | RC187 | Early RC188 | Speedup |
|---|---:|---:|---:|
| Match 10 unchanged icons | 0.283 ms | **0.070 ms** | 4.03× |
| Read 50 stack counts | 0.134 ms | **0.026 ms** | 5.24× |
| Read 50 scaled counts | 0.214 ms | **0.026 ms** | 8.13× |
| Scan a 16:9 stash frame | 3.254 ms | **2.618 ms** | 1.24× |
| Scan a 16:10 stash frame | 2.495 ms | **1.807 ms** | 1.38× |
| Scan a 32:9 stash frame | 3.666 ms | **2.765 ms** | 1.33× |

## Storage and loot response times

| Action | Before | After | Less time |
|---|---:|---:|---:|
| Confirm a marked Jacques Folly Key | 481.57 ms | **194.40 ms** | 60% |
| Show a stash change in the top bar | 207.75 ms | **113.38 ms** | 45% |
| Prepare the stash buffer on reopening | 2.72 ms | **1.75 ms** | 36% |
| Show the first inventory total | 140.94 ms | **66.34 ms** | 53% |
| Show the first price from a readable panel | 108.39 ms | **93.96 ms** | 13% |
| Add another container price | 77.0 ms | **29.3 ms** | 62% |
| Replace the last label with another slot | 77.8 ms | **29.9 ms** | 62% |
| Restore a price after an interrupted read | 78.7 ms | **31.3 ms** | 60% |
| Process the first recipe click | 5.20 ms | **3.05 ms** | 41% |
| Prepare the first price slide | 9.15 ms | **7.73 ms** | 16% |

Local Windows medians. The second table compares separate RC188 development steps. The key test uses one shared icon. Results vary by hardware and scene. [Full timings, slower cases and test methods](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.188/docs/RC188-performance.md)

## RC188 fixes

- **Loot prices** stay steady on Cashmere Shawl, Latch Hook and Burgundy Ragout.
- **Empty slots** clear their price even under the cursor glow.
- **Ctrl+click** checks the last pickup sooner.
- **Trading Post** can show the vendor price and bid together on a stable tooltip.
- **F7 offers** stay below the tooltip, in front of neighbouring prices.
- **Crafting** keeps loot prices visible on the first recipe click.
- **Backpack and purse** tooltips no longer make covered loot drop from the total.
- **Lockbox transfers** count a verified pickup once in raid history.
- **Weapon Storage** reads the alternate 8 in 28 / 30.
- **Stash markers** update sooner after two matching tooltip reads.
- **Alt+Tab** can trigger an earlier scan when Windows reports a focus change.

Verify the Windows archive before launching LootTracker-1.0.0-rc.188.exe.

---

# HUNGER Buddy 1.0.0-rc.187

Windows x64 · Unsigned local performance test

- Recent Expeditions keeps verified pickups and stack increases when another slot is unreadable. A missing item in a partial scan no longer counts as proof of removal.
- Keep a verified document name when a different document with identical artwork is clicked out of the last bag slot and the other items stay in place.
- Keep the saved stash while the first rows load after switching tabs. Hovering the inactive grid or weapon button no longer hides the stash. Wait for the selected tab to settle before scanning.
- The stash bar shows newly confirmed slots and a green check when all occupied slots are verified. Cached slots still need confirmation.
- Scroll first, then hover only the remaining red marks. Reopening a matching completed stash keeps the saved total without asking for another scan.
- Scale fully captured inventory and loot panels directly from the current frame. Keep the existing path for clipped regions and hover samples.
- Score identical artwork once while retaining separate item identities and ties.
- Read stash and Château hover pixels in one pass. Publish trained coin digits together so scans keep a consistent set during updates.
- Reduce temporary allocations when reading stack quantities and coins, including scaled displays.
- Reuse icon sampling positions and avoid a repeated template comparison for uncertain stash items.
- Prepare the enlarged capacity badge only when Windows OCR is needed.
- Include icon sampling and stack splitting in the existing background warmup.
- Prepare the hidden animation surface once and load recipe data in the background. Single-row container hovers redraw a smaller area. Recipe details still use the full canvas.
- Skip unnecessary edge samples once the result is certain. Keep slow window paint timings in the existing price log.

Verify the Windows archive before launching LootTracker-1.0.0-rc.187.exe.

---

# HUNGER Buddy 1.0.0-rc.186

Windows x64 · Unsigned pre-release

## Crafting Assistant

Press **F6** in the Château or open **Crafting Assistant** in the launcher. After scanning General Storage, start with **Craftable now**. See how many items you can make, which ingredient limits you and how much you could gain compared with selling the materials.

- Use **Almost there** to find recipes missing one or two ingredient types and check what buying them would cost.
- Compare **Most profitable** and **Better to sell**. Estimates assume one output per craft and depend on saved stock, available offers and vendor prices.
- Select **Plan craft** for quantity controls, detailed prices and the wishlist. Saving a plan leaves your stash untouched.
- Choose **Recipe book** to browse recipes and vendor estimates without a stash scan.

## My Stash and Trading Post

- **F8** now tracks General Storage and Weapon Storage separately, with a combined vendor estimate and independent value histories. Each weapon counts once, regardless of ammunition.
- **F7** and the launcher show clearer order columns and more compact prices. The in-game panels share the same frame and HUNGER Buddy footer.
- If scanning pauses, check the stash bar for the next step. Hover unresolved items and confirm cached slots before relying on the total.

## Fixes since RC185

- Fixed a 16:10 scan that could read beyond the bottom of the stash capture. Improved scaled capacity readings and centered the stash capture at 5120 × 1440.
- Fixed a case where Buddy read 16 Woodchips as 6, temporarily reducing the total by 20 copper.
- Fixed clipped maximum craft counts in narrow launcher rows.

## Before updating

Small stack digits may still be unreadable at lower resolutions. Stash recordings were checked at 2560 × 1440, 2304 × 1440 and 5120 × 1440. Live AMD performance remains unverified.

Finish your raid before using **Update & Restart**. For a manual install, verify the Windows ZIP against SHA256SUMS.txt, extract it to a writable folder and run LootTracker-1.0.0-rc.186.exe. The app requires the .NET 10 Desktop Runtime for Windows x64.

---

# HUNGER Buddy 1.0.0-rc.185

Windows x64 · Unsigned pre-release · Changes since RC181

## My Stash

Open General Storage in the Château and scroll through your items. Press **F8** to review them in game, or open **My Stash** in the launcher to see the last saved scan.

- See your vendor value, the estimated value with player bids and the potential extra above vendor. Buddy limits the estimate to what you own and what buyers want at each price.
- Select an item to see quantities, bid expiry and the estimated sale value. **View all bids** opens Trading Post. The arrow opens HUNGER Companion. For grouped orders, the first expiry is shown.
- **Scan review** helps you find unread or cached slots. Hover items marked with a red ! to confirm their titles. Recheck shared icons after sorting or moving items.
- **Value history** shows the last complete, fully confirmed scan of each day over 7 or 30 days. Reopening a stash can reuse saved values without creating a new history entry.

## Loot and pricing

- Open a recent expedition for a scrollable breakdown of observed pickups, final quantities, lockbox contents, coins and item values. Older reports can show fewer details.
- Choose **Per stack** (default) or **Per item** under Settings → Overlay → Price display. This affects hover and container labels. Totals still use the full stack.
- Discord and Ko-fi now sit together at the bottom of the launcher sidebar.

## Fixes and performance

- Fixed a missed lockbox transfer when an item appeared in both places briefly and the destination went blank during a drag. Buddy requires a unique match before carrying a confirmed title across.
- Improved recognition of a stowed Club that could revert to Unknown after a small shift in the same slot.
- Fixed interrupted HUD dragging and kept the tracker and its controls clear of inventory detection areas.
- Improved detection when joining an active raid with a partially depleted health bar and a visible compass.
- Kept the prepared price animation across startup on an unchanged display and moved report PNG export off the scan thread.

## Before updating

Finish your raid first. Install the .NET 10 Desktop Runtime for Windows x64, then use **Update & Restart** where available. For manual installation, verify the ZIP against SHA256SUMS.txt, extract it and start LootTracker-1.0.0-rc.185.exe.

Stash scans use the visible game screen. Buyer offers can change between five-minute refreshes. Confirm availability on Companion before trading.

---

# HUNGER Buddy 1.0.0-rc.184

Windows x64 · 1.0.0-rc.184 · Unsigned local slide test

- Retain the prepared price animation during the initial launcher handoff on a verified unchanged display.
- Record the first slide timing even below the usual slow paint threshold.
- Verify the local archive checksum before running LootTracker-1.0.0-rc.184.exe.

---

# HUNGER Buddy 1.0.0-rc.183

Windows x64 · 1.0.0-rc.183 · Unsigned local test build

- Recheck a conflicting icon once when dragging a titled item. Only transfer a title with matching storage evidence.
- Verify the local archive checksum before running LootTracker-1.0.0-rc.183.exe.

---

# HUNGER Buddy 1.0.0-rc.182

Windows x64 · 1.0.0-rc.182 · Unsigned local test build

- Preserve a verified title when a unique single item moves between the backpack and lockbox, including a brief overlap followed by an empty frame. Uncertain moves remain unpriced.
- Keep the prepared animation renderer on the first matching display. This reduces first-hover setup and retains graphics resources until that hover.
- Use the supplied local archive. Verify its checksum before running LootTracker-1.0.0-rc.182.exe.

---

# HUNGER Buddy 1.0.0-rc.181

Windows x64 · 1.0.0-rc.181 · Unsigned pre-release

Changes since RC163

## In game

- **Faster crafting previews.** Compared with RC163, returning to a preview took **89% less time** and switching materials took **55% less time** in our benchmark.
- **Inventory.** Fixed a bug that made some items appear unidentified when switching between inventory and loot screens.
- **Loot.** Fixed false loot gains when closing containers and a bug that brought back the search counter over empty slots.
- **Alt+Tab.** Fixed issues that could start raid tracking too early or leave Buddy stuck on “Searching for a raid” after switching back.
- **Price labels.** Improved label positioning when moving quickly between items.

## Technical changes

- Background window capture and foreground DXGI capture now hand off in sequence. Focus diagnostics record session changes and recovery. The animated price layer reuses a Direct3D device on its UI thread and can reset it after device loss.
- Inventory and container detection share geometry and panel recognition across capture paths. Crafting previews reuse a bounded set of drawing surfaces.
- Slow price draws now log preparation, presentation and commit timings locally. Build identifiers help distinguish logs from different binaries. New regression tools compare recognition, drawing and inventory costs with earlier builds.

## Updating

Finish your raid first. Open **Settings → Updates → Update & Restart** or download **LootTracker-1.0.0-rc.181-win-x64.zip**, verify it against **SHA256SUMS.txt**, and extract it to a new writable folder. Run **LootTracker-1.0.0-rc.181.exe**. The legacy filename keeps older updaters compatible. Keep a backup of your settings and reports.

Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) first, especially when updating from RC61. Windows may show a warning for this unsigned build.

## Known limits

- Restarting Buddy mid-raid sets a new inventory baseline. Earlier gains are excluded from the new report.
- The first animated price label can still take longer to appear. A local NVIDIA run recorded about 38 ms for that first draw. This measures Buddy's work, not the game's frame time.
- Radeon RX 9070 XT at 5120 × 1440 with FreeSync still needs a live comparison. If you see stutter, include the GPU, resolution, refresh rate, frame cap, overlay mode and whether switching from Always to Raid + panels changes it.

---

# HUNGER Buddy 1.0.0-rc.180

Windows x64 · 1.0.0-rc.180 · Unsigned local test build

- Engineering release for local regression and performance comparisons. Gameplay, recognition and overlay behavior remain unchanged.

Verify the checksum before running LootTracker-1.0.0-rc.180.exe.

---

# HUNGER Buddy 1.0.0-rc.179

Windows x64 · 1.0.0-rc.179 · Unsigned local test build

- Hovering a confirmed empty container slot no longer restarts the search counter when the highlight obscures the corner marks.

Close the previous launcher and extract the full archive into a new folder. Verify the checksum before running LootTracker-1.0.0-rc.179.exe.

---

# HUNGER Buddy 1.0.0-rc.178

Windows x64 · 1.0.0-rc.178 · Unsigned local test build

- While the game is in the background, a generic HUD alone can no longer start a raid. Named spawns and match notifications remain available.
- During a search, the container counter waits for confirmed labels while hidden slots are still visible.
- A verified document title can follow the same unique inventory slot from Tab to the container view.

Close the previous launcher and extract the full archive into a new folder. Verify the checksum before running LootTracker-1.0.0-rc.178.exe.

# HUNGER Buddy 1.0.0-rc.177

Windows x64 · 1.0.0-rc.177 · Unsigned local rehearsal

This build checks release packaging and update compatibility ahead of 1.0. It keeps the RC176 overlay, focus recovery, animations and loot tracking behavior.

Compare the supplied ZIP with SHA256SUMS.txt. Extract the full archive into a new writable folder and run LootTracker-1.0.0-rc.177.exe after closing the previous launcher. Keep the previous folder and a backup of your data until you have checked settings, wishlist and reports.

# HUNGER Buddy RC176

Windows x64 · 1.0.0-rc.176 · Unsigned local test build

RC176 keeps RC175's gameplay and overlay behavior. It adds checks for the price connector during movement, returning from matchmaking after a missed transition, and consistency between the executable and release files.

## Testing the build

Extract the ZIP to a writable folder and close older versions of Buddy before starting LootTracker-1.0.0-rc.176.exe. Settings, reports and wishlists are shared with previous versions. Keep your previous folder for rollback.

- Hover the first item in a newly opened container, then move quickly to another item and back. Report any line that appears inside the price box. Include the display resolution, whether it was the first hover and the local time.
- Try switching away during matchmaking. On returning after spawn, keep the compass and health bar visible. Check that the run starts once.
- Check stored gear in the report. An estimate can remain partial when gear was read from an earlier scan.

The first-hover artifact is still under investigation. A game crash during an earlier focus change has no confirmed cause. Live Radeon 32:9 testing is pending.

---

# HUNGER Buddy RC163 — Faster loot prices, stretched resolutions and ultrawide support

Windows x64 · 1.0.0-rc.163 · Unsigned pre-release

## [⬇ Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.163/LootTracker-1.0.0-rc.163-win-x64.zip)

[SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.163/SHA256SUMS.txt) · [Installation guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker#your-first-raid)

### Less waiting when opening inventory and looting

Buddy now keeps inventory controls ready between Tab presses. The scanner reads small parts of the screen during gameplay and requests extra regions when a panel opens. The HUD reuses its last drawing while the numbers stay the same.

For container prices, Buddy prepares coin icons ahead of time, rechecks changed slots and redraws only the affected labels when the layout allows. RC163 also keeps the price window transparent until it finishes redrawing after a resize. This addresses a brief black rectangle that could appear on the first hover.

### Stretched and ultrawide displays

Buddy now accounts for the way HUNGER places each panel. On narrower screens, loot stays vertically centered while inventory lines up with the top. On **5120 × 1440**, the backpack and equipment can sit at opposite edges while containers and the stash stay near the center.

- **Checked in game** — 1920 × 1440 (4:3), 1680 × 1050, 1920 × 1200 and 2304 × 1440 (16:10).
- **Checked with player recordings** — 5120 × 1440 (32:9), including the Château, spawning, looting and extraction. Thanks to Spideklis for [the report and recordings](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/1).
- **Still experimental** — GPU-stretched 4:3 and 5:4, 21:9 and 4K. Driver scaling can change the image Windows sends to Buddy. If a label lands in the wrong place, please include both your game and desktop resolutions and the GPU scaling setting.

### How much faster?

We timed Buddy on an NVIDIA system at 2560 × 1440, 280 Hz with the Always HUD. Each column below represents a different raid. The first accepted inventory scan establishes which items you brought in.

| Live raid | RC159 | RC160 | RC161 | RC162 |
| --- | ---: | ---: | ---: | ---: |
| First accepted inventory scan | 46.08 ms | 22.85 ms | 11.93 ms | 15.39 ms |
| Inventory controls during that scan | — | 9.23 ms | 2.24 ms | 2.90 ms |
| Slowest container scan | 23.19 ms | 24.10 ms | 21.78 ms | 25.01 ms |
| Container scans | 2,009 | 774 | 876 | 1,500 |

To compare price drawing under the same conditions, we replayed one recording five times per build after warming up the scanner. All 392 recognition results matched on every pass.

| Price replay | RC161 | RC162 | Reduction |
| --- | ---: | ---: | ---: |
| First visible price, median | 26.22 ms | 8.47 ms | 68% |
| Time to finish drawing 95% of updates | 3.82 ms | 2.21 ms | 42% |
| Median memory allocated per update | 25,800 B | 9,008 B | 65% |
| Median CPU time per replay | 953 ms | 734 ms | 23% |

These measurements cover Buddy’s work during development leading up to RC163. Container peaks still vary. Game FPS and Radeon frame pacing with FreeSync need separate testing.

### What changed since RC140

- **Inventory.** Buddy reuses inventory controls when you reopen Tab. New timing logs separate recognition, price drawing and capture delays to help investigate occasional spikes.
- **Screen capture.** The scanner uses DXGI on supported displays and reads small regions for the current scene. It requests a larger area when it detects a panel. Windows screen copies remain available as a fallback.
- **Overlay.** DirectComposition reuses unchanged artwork and text. White status text scales with screen height. Choose **Raid + panels** to hide the HUD while walking around the Château.
- **Match found.** Wait for **Searching for a raid** before switching apps. With match alerts enabled, Buddy can continue checking the game window for up to three minutes after the alert. Clicking the notification is optional. A minimized game may stop sending frames.
- **Joining mid-raid.** Close Tab so Buddy can confirm the compass and health bar. Once you see **In raid**, open Tab or a loot panel. Your first reading sets the starting inventory. Open Tab before looting for the most accurate total.
- **Player loot.** Fixed a case where Buddy mistook a digit on its own price label for an empty slot. The scanner now checks the label edges and the uncovered part of the icon. This addresses flicker on stacks such as Leather Armour Plate.

### Testing a stretched resolution

Use English, default UI scale and borderless fullscreen on the primary display. If a raid start is missed, use **New run** in Tab. Press **Ctrl + F11** if the end screen is missed.

When reporting a problem, include the game and desktop resolutions, GPU scaling setting, HUD mode and approximate time. A short full-resolution recording helps with misplaced prices. For stutters, include the relevant lines from `%LOCALAPPDATA%\HungerLootTracker\Logs\Overlay-performance.txt`. Remove private details before sharing.

### Update

Finish your raid first. Choose **Settings → Updates → Update & Restart** or extract the verified Windows ZIP into a writable folder and run **LootTracker-1.0.0-rc.163.exe**. The filename keeps older updaters working. Check the version in the sidebar. Settings, wishlists and reports carry over.

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Support development on Ko-fi](https://ko-fi.com/wigbolt)

---

# HUNGER Buddy RC140

Windows x64 · 1.0.0-rc.140 · Unsigned pre-release

## [⬇ Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.140/LootTracker-1.0.0-rc.140-win-x64.zip)

[SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.140/SHA256SUMS.txt) · [Installation guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker#your-first-raid)

## Quick Setup hotfix

Switching from **Inventory + loot** to **Always** could trigger a `ContextMenuStrip` exception in RC139. Quick Setup now keeps the menu alive until the window closes. We tested repeated mouse selections across all four modes for both new and returning users.

This fixes the menu exception reported in [issue #1](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/1). Stuttering and inventory recognition at 5120 × 1440 are still under investigation.

The launcher footer also includes an optional [Support my work on Ko-fi](https://ko-fi.com/wigbolt) link. All features remain free.

## How to update

Finish your raid, then choose **Settings → Updates → Update & Restart**. If Quick Setup blocks you, close Buddy, download the ZIP above and extract it to a writable folder. Run **LootTracker-1.0.0-rc.140.exe** and check for **v1.0.0-rc.140** in the sidebar. Your saved reports and preferences carry over.

[RC139 feature overview](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/tag/v1.0.0-rc.139) · [Join Discord](https://discord.gg/RTkhmy8ZMt) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

# HUNGER Buddy RC139

Windows x64 · 1.0.0-rc.139 · Unsigned pre-release

**HUNGER Loot Tracker is now HUNGER Buddy.** Your settings and saved expeditions carry over.

## Trading Post

Hover over a stash item to see when a buyer beats the vendor. Press **F7** to inspect that item's orders, or press it without a hovered item to browse the market. The calculator starts at one item and works down the priced bids as you increase the quantity. Open Companion to check the listing and arrange the trade. Everyone can browse prices without a token. The app refreshes grouped offers every five minutes.

## What changed since RC101

- **HUNGER Buddy interface.** Recipe Book and Trading Post now open inside the launcher. Their in-game views share the same navigation, price columns and selection highlights. Recent expeditions scroll on Overview. The five setup sections remain available in Settings.
- **Craft planning.** Follow an ingredient to its recipe or other uses. Changing the craft count recalculates material quantities, output and vendor profit together. The wishlist combines requirements across recipes and marks wanted materials while looting.
- **Updater compatibility.** The updater looks up releases by GitHub repository ID and accepts both `LootTracker-` and `HungerBuddy-` package names. RC139 still fits the old 32 MiB limit. Once installed, it can verify future ZIPs and executables up to 128 MiB each.

### Why some player-loot prices disappeared

- **Whole rows.** A rarity border and the bottom edge of the row above could look like a tooltip. The scanner now checks for intact slot edges and a readable item icon before hiding a price. Two matching icons also let it correct a 1–2 pixel grid shift.
- **Covered counts.** When the pointer covers a stack count, the scanner masks the pointer and price label, then compares the visible icon with the last confirmed one. At least half the samples must remain visible. A match renews a 200 ms display window. A readable count replaces the old one immediately.
- **Scrolling back.** For 1.2 seconds, the scanner can match a returning icon against its saved outline. It still needs a fresh item and quantity reading. Restoring a label never records a pickup or changes the raid total. Ordinary chests keep their own confirmation rules.

## Updating

Finish your current raid first. Choose **Settings → Updates → Update & Restart**. The first launch walks you through the revised setup. Click **Save settings** to finish. Check for **v1.0.0-rc.139** below **Check for updates**.

This release keeps the original LootTracker filenames for compatibility. Install it before future changes to the project name or download size. If an older updater cannot find the release, use the manual installation below.

## Manual installation

1. Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
2. Download **LootTracker-1.0.0-rc.139-win-x64.zip** and **SHA256SUMS.txt**. Check the ZIP with PowerShell.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.139-win-x64.zip
```

3. If the hash matches, close the previous client, extract into a writable folder and run **LootTracker-1.0.0-rc.139.exe** as a standard user. The corresponding source is **Source-1.0.0-rc.139.zip**.
4. Use English, default UI scale and borderless fullscreen on the primary display. Open **Tab** after spawning and before looting.

## Known limitations

Recognition depends on visible icons, digits and English tooltips. Reinspect shared icons after restarting. Fast transfers, covered stacks and experimental display layouts can still cause omissions. Craft estimates assume one output per craft. The overlay is unofficial and anti-cheat approval is unverified.

Thanks to Kamille from [HUNGER Companion](https://hunger-companion.com/) for API access and inventory examples. [Join Discord](https://discord.gg/RTkhmy8ZMt) or [report an issue](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose).

[☕ Support development on Ko-fi](https://ko-fi.com/wigbolt)

# HUNGER Loot Tracker RC101

Windows x64 · 1.0.0-rc.101 · Unsigned pre-release

RC101 keeps the features below and compresses the château background so the executable fits the RC84 updater’s 32 MiB limit. If an update failed, check again in **Settings → Updates**. Your saved settings and completed Quick setup carry over.

# HUNGER Loot Tracker RC100

Windows x64 · 1.0.0-rc.100 · Unsigned pre-release

**Upgrading from RC84?** Finish your raid and choose **Settings → Updates → Update & Restart**. On the first launch, complete **Quick setup** and click **Save settings**. Your saved expeditions stay in place. If you close setup early, the tracker exits and asks again next time.

## What changed since RC84

- **Crafting while looting.** Hover over a material in a container to see its price and crafting uses. Click a recipe to see the ingredients, quantities and required level. Filter 158 recipes by any of nine professions, or pick Prices only.
- **Château and stash.** Inspect items while waiting for a raid. The stash panel shows the hovered item’s value and crafting uses without adding anything to a raid.
- **More stable prices.** The tracker remembers recently confirmed items through brief glow and tooltip changes. Player loot prices follow scrolling rows. A visible subtotal covers complete rows only.
- **Shared icons.** Local English text recognition helps distinguish missives, recipe items and skin schematics. A single clearly matched pickup can carry its inspected price into your bag. Hovering alone adds nothing.
- **Three-step setup.** Choose when the overlay appears, select professions and try the match and spawn sound. Reopen **Settings → Quick setup** whenever you like.

Thanks to **Kamille** from [HUNGER Companion](https://hunger-companion.com/) for the API access and inventory screenshots that helped test item recognition.

## First install

Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Download **LootTracker-1.0.0-rc.100-win-x64.zip** under Assets and compare its SHA-256 with **SHA256SUMS.txt**. Extract it into a writable folder and run **LootTracker-1.0.0-rc.100.exe** as a standard user. The matching source archive is **Source-1.0.0-rc.100.zip**.

Use the English interface at default scale on the primary display. Open **Tab** after spawning and before looting. If detection misses the start, choose **New run** first.

## Known limitations

- The 89 skin titles passed simulated English tooltip tests. Live skin tooltips still need verification. Similar icons and rapid transfers can leave items unpriced.
- The stash preview covers individual visible items. It does not total the entire stash.
- Layouts outside 16:9 remain experimental. The Sarlat Farm loading title can be missed at 2304 × 1440.
- This is an unofficial overlay. Anti-cheat approval is unverified. Review the current game rules before use.

# HUNGER Loot Tracker RC84

Unsigned release candidate for Windows x64 · 1.0.0-rc.84

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC84 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61, RC66, RC70 or RC76, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC76

- **Spawn reminder.** When the tracker confirms your spawn with the HUD visible, a gold dot pulses twice and a short sound plays once. Open your inventory before looting. The coin counter appears as soon as the first stable scan sets your starting gear.
- **Earlier match alerts.** After a confirmed queue, the tracker can recognize the launch countdown while HUNGER is in the background. Match alerts use the same short sound as the spawn reminder.
- **More display layouts.** Automatic raid detection now runs on selected 16:10, 4:3 and ultrawide resolutions. The tracker checks where the game places the queue banner, map title, death screen and extraction details. Layouts outside 16:9 remain experimental.
- **Replay testing.** The scene tests report results for native recordings and simulated layouts separately.

**Known limitation.** At 2304 × 1440 the tracker can miss the Sarlat Farm loading title. The countdown and spawn are checked independently. If you miss the spawn, choose **New run** before looting. Some death causes may be absent from reports.

**Background capture.** Match alerts are on by default with automatic scanning and Auto raid start. After a confirmed queue, Windows Graphics Capture checks the game window locally while you are away. These frames are neither saved nor uploaded. Disable **Settings → Match alerts after Alt+Tab** to opt out. Minimized games may stop sending frames. Return before spawn for automatic raid tracking. Use the English interface at default scale.

## Download and verify

Choose **LootTracker-1.0.0-rc.84-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.84.exe** as a standard user. **Source-1.0.0-rc.84.zip** contains the matching source and build scripts.

---

# HUNGER Loot Tracker RC76

Unsigned release candidate for Windows x64 · 1.0.0-rc.76

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC76 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61, RC66 or RC70, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC70

- **Match alerts after Alt+Tab.** Wait for **Searching for a raid** before switching apps. The tracker alerts you when it sees **Launching Expedition**, a loading title or a recognized spawn. Click **Return to HUNGER** to switch back, or use × to dismiss the alert. If Windows blocks the switch, use Alt+Tab.
- **Search stopped.** If the queue banner disappears and the Château remains visible for several seconds, the tracker prompts you to check the queue. If it cannot verify the window after about five minutes, you may get a neutral reminder.
- **Smoother player looting.** Prices follow matching items as the grid scrolls. A short-lived memory helps confirmed labels return after an interrupted read. Closing the container clears it. Fast scrolling can still hide some prices.
- **Bag swaps.** The tracker can confirm a larger inventory from the capacity badges even when one bag is unidentified. Other loot can keep updating while the bag itself remains unpriced.
- **Price feedback.** Verified losses from drops or consumption appear in soft red. Improved recognition for Club and Longboy reduces flicker when the overlay covers part of the icon.

**Background capture.** Match alerts are on by default with automatic scanning and Auto raid start. After a confirmed queue, Windows Graphics Capture checks the game window locally while you are away. These frames are neither saved nor uploaded. Disable **Settings → Match alerts after Alt+Tab** to opt out. Minimized games may stop sending frames. Return before spawn for automatic raid tracking. Alerts target the English 16:9 interface.

## Download and verify

Choose **LootTracker-1.0.0-rc.76-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.76.exe** as a standard user. **Source-1.0.0-rc.76.zip** contains the matching source and build scripts.

---

# HUNGER Loot Tracker RC70

Unsigned release candidate for Windows x64 · 1.0.0-rc.70

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC70 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61 or RC66, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC66

- **Resizable dashboard.** Filter recent expeditions by outcome, open a report by clicking its row and hover over an estimated value for the reason. Illustrated map thumbnails distinguish Sarlat Farm, Jacques Bridge and Sombre Forest.
- **Session recaps.** Browse earlier sessions and copy or save a PNG to share. A new session starts at local midnight or after a break of more than 90 minutes.
- **Personal records.** Compare results by map and party size, check your fastest extraction and longest streak, and review the loot chart. The chart shows the last observed value. Average earnings per raid count deaths as zero.
- **HUD editor.** Open Settings → Customize HUD, try Compact, Classic or Large, and preview changes to text, coins, opacity, spacing and gain notifications. Choose Save HUD to apply them.
- **Overlay controls.** Use the launcher’s Overlay menu to choose Always, Inventory only, Inventory + loot or Off. Your choice persists across restarts. Gold, silver and copper icons show amounts throughout the dashboard.
- **Status transitions.** When a status changes, the next line slides up over 410 ms. The timer stops after the transition. Coin changes alone do not trigger it.
- **Update prompt.** Starting with RC70, startup checks can show Release notes, Update & Restart and Close when a newer build is available. The prompt waits for the launcher to have focus. Installing an update still requires a click.
- **Diagnostics.** With issue screenshots enabled, the tracker creates a local replay index alongside saved crops for offline recognition tests.

**Known limitation.** An occupied sling slot can remain unidentified. Its value may be missing from an estimated total. Open the full inventory briefly with the cursor away from the items to give the tracker another reading.

## Download and verify

Choose **LootTracker-1.0.0-rc.70-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.70.exe** as a standard user. **Source-1.0.0-rc.70.zip** contains the matching source and build scripts.

---

# HUNGER Loot Tracker RC66

Unsigned release candidate for Windows x64 · 1.0.0-rc.66

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC66 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC61

- **Automatic raid start** now recognizes the spawn titles for Jacques Bridge and Sombre Forest alongside Sarlat Farm. On 16:9 screens the tracker can follow matchmaking, wait for a confirmed spawn and then use the first stable inventory as your starting gear.
- **Automatic raid end** saves a recognized extraction or death without the old Yes/No prompt. After a death the tracker leaves the cause card visible and waits for the XP screen before opening the report. If you skip that screen, reopen the saved report with **Ctrl + F11**.
- **Château hover prices** let you check gear and stacks while waiting for spawn or after a saved run. The tracker reads the slot under your cursor separately, so checking a price leaves the raid total and history alone. A brief hold covers an unreadable quantity only while the same highlighted item stays in place.
- **Inventory transfers** now handle wide lockbox slots and stacked armour plates moved from the toolbelt more reliably. An item moved between tracked slots should keep its value and count once.
- **Expedition reports** can identify Shambler alongside Brute and Waif. The tracker checks for the game’s duration and party information on the XP screen. Short minute digits are easier to distinguish. Unknown causes stay blank.
- **Faster scanning** uses .NET 10, parallel CPU vector operations, reusable pixel buffers and a background inventory reader. Scanner warm-up, adaptive timing and DXGI capture are enabled by default. Windows screen copying remains available as a fallback.
- **Updates after RC66** check that the staged executable can start before replacing the running copy. Recovery after a failed restart has also been improved.

Automatic start and end detection target **16:9, English UI, default scale**. Keep the game focused. Sombre Forest is recognized at spawn. The loading title is recognized for Sarlat Farm and Jacques Bridge. If you join late or miss the title, use **New run** before looting. Other aspect ratios use inventory-based starts and manual endings. Château prices are experimental on the standard inventory layouts. Vendor screens and custom layouts are unverified.

## Performance measured on recorded gameplay

We replayed the same **1,144 inventory panels** five times per configuration on one Windows machine. The table compares RC61 with the RC62 development build that introduced the background reader used in RC66. These are replay measurements. They exclude live capture and HUD drawing, and cannot predict your in-game FPS.

| Measurement | RC61 | New background reader |
| --- | ---: | ---: |
| Median processing time per panel | 13.263 ms | 0.705 ms |
| 95th percentile per panel | 16.313 ms | 1.403 ms |
| Time for all panels, including report rows | 13.80 s | 0.887 s |
| Peak working set | 110 MiB | 145 MiB |

Median panel time fell by about **95%**. Peak memory rose by **35 MiB**. The compared replay rows agreed after excluding timing. RC66’s separate recognition checks matched all **9,896,250 scores** for each of three calculation paths. Matching the reference still allows both versions to miss the same covered icon.

## Download and verify

Choose **LootTracker-1.0.0-rc.66-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.66.exe** as a standard user. **Source-1.0.0-rc.66.zip** contains the matching source and build scripts.

## Earlier releases through RC61


- RC61 rejects truncated inventory scans, recognizes the Duo result glyph, treats epic key charges as one item, and adds a price hover for visible stowed slots in scrolled loot panels. Two matching views of the sling can now update its value before opening Tab. Confirmed container values can survive a faint tooltip border.

- RC60 remembers confirmed prices behind a game tooltip on the same row. The price strip moves above the container when space allows and stays there until the panel closes.

- RC59 keeps verified container labels visible when the pointer masks a count, improves large cursor handling, rejects uncertain covered icons and fixes narrow stacks of 11.

- RC58 shows confirmed Solo, Duo or Trio labels in Recent expeditions and All expeditions. Unknown sizes stay blank.

- RC57 counts verified bag expansions while the container stays open. Re-equipping a stored bag no longer counts a hidden copy in the lockbox. Death reports label cached lockbox amounts and recognize Waif.

- RC56 waits for the Sarlat Farm spawn on 16:9 screens. Open Tab after spawning to establish your starting gear. Use New run on other maps or if you miss the title. Disable Auto start (Farm) in Settings for the previous behavior.
- Unfinished runs pause on detected return to the Château or matchmaking. You still confirm the outcome.
- Reports can show the map, party size, Brute deaths and the last known lockbox split. Duo and Trio need live testing.
- Reused export buffers, grouped unknown item samples in opt-in diagnostics and added the death recording to the local regression suite.

- RC55 reads whole minutes from 16:9 extraction and failure screens for new reports, history and loot per minute. A ~ marks fallback timing from the inventory scan.

- RC54 asks for confirmation when it detects a death or extraction on a 16:9 screen. Choose Yes to save, or No to keep tracking. Settings → Raid end prompts controls this feature.
- All expeditions now shows your current and longest streak, loot per minute and a local timeline of observed changes.
- Hover prices move directly between verified adjacent backpack slots. Coin previews now also support 720p, 900p, 1080p and 4K UHD in tests with scaled images.

- RC53 retries transient equipment losses during swaps and marks a single inferred backpack-to-lockbox transfer as provisional until confirmed.

- RC52 briefly retries an isolated unreadable backpack icon. Visible replacements, removed slots and changed balances bypass this extra delay.

- RC51 previews English coin pickups at 2560×1440. Only confirmed pouch changes count in reports. Longboy gets a second visual check for close container matches.

- RC50 shows loose gold, silver and copper at face value in containers. Duplicate gold coin templates no longer compete with each other. Pickups use the pouch balance to avoid duplicate gains.

- RC49 checks the shape of the loading eye before pricing a container slot. The tracker asks for a repeat reading when multiple stacks suddenly shrink or a count appears to lose its leading digit. Hover labels can retain the previous count while the cursor obscures the same item. This display fallback does not alter the raid total.

- RC48 infers Bronze Key use when the last single key disappears on opening a recognized English Ledger Desk. Other unconfirmed transfers keep the existing lockbox check. Confirm with Tab if unsure.

- RC47 adds Update & Restart in Settings → Updates for future releases. The tracker verifies the Windows ZIP, keeps a backup and checks the new launcher starts. Finish your current raid first. Earlier builds need a manual upgrade to RC47.

- RC46 fixes overlapping labels and black rectangles when checkboxes repaint in Settings, Customize HUD, Updates and Developer options.

- RC45 groups overlay, diagnostic and update controls under Settings. Manage saved reports in All expeditions. Hover and container prices share one style.
- Enable local issue screenshots in Settings before testing. Ctrl + F10 can save recent loot and inventory panels up to a minute after closing them. Repeated scan failures also trigger automatic captures.

- RC44 checks public GitHub releases in the background. Open Settings → Updates to check now or disable startup checks. The startup check never installs files or uploads tracking data.
- Improved scrolling loot detection on scaled screens and reduced time spent reading pixels during scans.
- Moving items between your bag and equipment while the lockbox is hidden is less likely to inflate loot value. Unreadable starting stacks are reconciled together when their counts become readable.
- Ctrl + F10 records more details about the slot under your pointer. Saving diagnostic images still requires opt-in.

- RC43 adds a second check for the Club in wide container slots. In the reported 2304 × 1440 screenshot it restores the missing stack price of 2 silver and 48 copper.

- RC42 centers each price in a frame spanning the full slot below the item. On scrollable bodies, fixed-width labels leave room for the item counter.

- RC41 uses the hover frame for item prices and a single-line container total. Reveal progress disappears once all slots are revealed. Partial indicates a price or quantity is still unconfirmed.

- RC40 keeps the container overlay transparent until its first paint completes to reduce startup flashes.

- RC39 adds Show overlay in Tab, three visibility modes and expanded counter and gain settings. Moving tooltips can now cover the inventory header without interrupting prices when the coin bar remains visible.

- RC38 retries uncertain two-digit stack counts at smaller interface scales. The additional contrast checks must agree before the stack contributes to the total.

- RC37 hides the overlay when HUNGER loses focus. Hide in the inventory or Ctrl + F9 toggles overlay visibility without ending the raid. Confirmed stack prices can stay visible through hover effects while the visible icon details and quantity still match.

- RC36 enlarges container prices and coin icons, fits long values to their slots and briefly retains confirmed hover prices while the same stack count remains visible.

- RC35 rechecks fine icon details and stack counts to keep container prices stable during hover highlights on stationary grids.

- RC34 calculates display scaling automatically for landscape screens from 640 × 480, 5:4 or wider. Stretched and ultrawide layouts are experimental. Low resolutions may miss item prices. Check the first inventory and container before relying on totals.

- RC33 aligns container prices and totals with the vertically centered loot panel on 16:10 displays and improves border detection in scaled scrolling lists.

- RC32 adds automatic detection for top-aligned 16:10 inventories at 2304 × 1440 and 1920 × 1200. Container placement and hover prices still need live testing on these displays.

- RC31 keeps the hover price visible when the highlight pulses over a recognized item. This also applies while a tooltip covers nearby slots.

- RC30 credits Wigbolt in the launcher and EXE metadata. Windows helper programs use explicit system paths. The distribution includes source, documentation and verification instructions.

- RC29 adds a confirmation before deleting an expedition and its PNG, with immediate statistics updates. Hover over a gold warning for details on estimated values. Bold text now works with Friz Quadrata Medium.

- RC28 uses recorded extractions consistently for the overview, records and report comparisons. Partial values are labeled. Missing values are distinct from zero. View report refreshes comparisons without changing saved files.

- RC27 centers github.com/Wigbolt in the in-game report toolbar.

- RC26 shows the in-game raid outcome and report without taking focus. Use Escape, the top-right X or Ctrl + F11 to dismiss. The desktop report viewer retains Open folder.

- RC25 places prices in the lower left of each fully visible item in scrollable player loot. Regular containers retain their prices below the grid.

- RC24 detects scrolling six-column player loot, aligns numbered prices to complete rows and shows their visible subtotal.

- RC23 tracks equipment and toolbelt stacks in both inventory layouts. Moving starting items between slots no longer counts as loot when the items are recognized. Logs identify unreadable gear slots.

- RC22 allows desktop recorders to capture container prices, hover labels and gains by default.

- RC21 adds local item icons to Top finds and refreshes earlier report previews when logs verify the finds.

- RC20 separates numbered price rows from multi-row container frames, verifies search icons and uses rarity borders to resolve similar item icons.

- RC19 aligns gain notifications with the left edge of the HUD, including in the preview. Long labels truncate at the edge.

- RC18 checks dark single-item icons before marking them as searching. Gain lines now center on the counter near screen edges. Beta 1080p and 4K capture corrects small header shifts. Fixed-size labels use pixel font sizes to avoid clipping at higher DPI.

- RC17 adds beta 1080p and 4K UHD scanning, scaled hover and container positions, a first-run guide, support details, window checks, duplicate launch protection and specific shortcut warnings.

- RC16 refreshes pre-RC15 report previews using the recorded result and earlier runs. The original files are preserved.

- RC15 redesigns the expedition report with a chateau engraving, ranked finds, extraction streaks and personal best comparisons. The report opens immediately and Copy to share copies the PNG to the clipboard.

- RC14 opens on the expedition overview with recent reports, statistics and HUD controls. Developer options reveals the full scanner. Diagnostic image capture is opt-in. The stone frames use a local Friz Quadrata Std Medium font when available.

- RC13 adds a drag handle to the full inventory, screen snapping, a compact counter with measured spacing, and seven more font choices.

- RC12 rechecks epic key icons and badges during dim phases of the inventory highlight to prevent intermittent price loss.

- RC11 adds silver corner frames to hover prices and raid actions. Toggle the optional coin frame with the eye in the full inventory or in Customize HUD.

- RC8 shows only total stack value on inventory hover.

- RC7 uses coin icons for hover prices and evaluates hovered slots independently of grid acceptance.

- RC6 adds inventory actions, Ctrl + F11, immediate report preview, clipboard sharing and a highlighted-slot fallback for obstructed grids.

- RC5 adds illustrated 1200 x 675 expedition cards, coin icons on every value and distinct extraction and defeat themes.

- RC4 adds optional hover prices, local expedition cards, manual results, personal best comparisons and scan timings.

- RC3 keeps Preview gains visible during automatic scans and aligns the total panel with the container frame.

- RC2 uses compact metallic coins, a centered two-column gain stack and eased motion with a short fade.

- Separate loose coins and named loot in gain notifications and run logs.
- New inventory dashboard, HUD controls, keyboard reference and application emblem.
- Small HUNGER gold, silver and copper sprites across HUD, gain notifications and container prices.

## Playtest

1. Start with a full inventory scan. Try Preview gains and verify that the total stays unchanged.
2. Collect loose coins and an item before the next scan. Look for separate lines and compare the pouch with the game.
3. Ctrl-click the final stack in a container. Reopen inventory and check for a duplicate gain.
4. Move loot to the lockbox and reopen full inventory. Confirm that the value returns correctly.
5. Check single and multi-row prices, bright scenery and tooltips. Mark issues with Ctrl + F10.

Supported test setup: 2560 × 1440 primary screen, English game UI, borderless mode. The executable is unsigned. Automatic end detection was introduced in later builds.
RC9 adds hover diagnostics and a short grace period for weak matches on the same slot.
RC10 adds HUD customization, bold gain labels and fixed side buttons. Hovering a shared epic key icon uses the group average when the highlighted key markings match.
In-game checks now include 1080p and several experimental 16:10 and 4:3 layouts. A slightly cropped 1440p sample upscaled to 4K missed one item. Native 4K, ultrawide and frame rates still need testing.
