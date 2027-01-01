# HUNGER Buddy

Previously HUNGER Loot Tracker. The download and executable still use the LootTracker name so existing clients can update.

**1.0.0-rc.197** · Windows x64 · Unsigned pre-release by [Wigbolt](https://github.com/Wigbolt)

A standalone desktop overlay that estimates the value of loot from visible inventory slots and the coin pouch. It reads screen pixels on the primary display. Loot tracking runs locally and works offline.

If startup reports that it cannot read your preferences, close any program using `quick-setup.json` and choose **Retry**. **Cancel** exits without replacing your settings. If the file contains damaged data, review your choices in the setup wizard before saving. Market access starts unchecked in this recovery screen.

## Quest tracking

Choose **Settings → Quests** to control in-game tracking and item icons separately. With automatic detection and the overlay enabled, press **J** in HUNGER and slowly scroll each tab. Pause for the badge. **F5** retries and **F4** opens the quest helper. Use **Esc** to exit. Open **Quests** in the launcher to correct a scan or select **Resume auto** after a manual change.

Map previews use HUNGER Companion online. With tracking enabled Buddy can compare daily titles when you open Quests. No screenshots or quest progress are sent by these requests. See **RELEASE_NOTES.md** for details.

## Overview

Buddy opens on **Overview**. In the **Patch notes** card, select **View all ↗** to read the RC197 and RC196 notes offline in a resizable window. Join the community on **Discord** or use **Support on Ko-fi** to leave an optional tip. All features are free.

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [Support on Ko-fi](https://ko-fi.com/wigbolt)

## Switch characters

**Overview** offers slots for **Eva**, **Gabriel**, **Hugo**, **Marie**, **Otto** and **Serine**.

1. After Quick setup, select **+** in a gray slot, choose a portrait and confirm the hero who should use your existing Buddy files, including files from RC193. Your first hero uses those files in place. Tracking stays paused until confirmation. If HUNGER is in the foreground, a small reminder asks you to **Alt + Tab** back to Buddy.
2. Select **+** and choose an available hero to add and switch to that profile. Click a saved portrait to switch to it. A gold outline marks the active hero.
3. Switch between raids, before opening your in-game stash. Buddy restarts with the selected profile while HUNGER stays open.

Click the **X** on a portrait and confirm to remove its slot. Buddy archives the profile and leaves its files in place. Adding the hero again starts empty. Removing the active hero restarts Buddy into another saved profile or returns to character selection if none remain.

Stash scans and value history, expedition reports, crafting plans and wishlists, and personal trader history and reputation belong to each hero. HUD and Quick setup preferences are shared.

## Trading Assistant

Open two shops with the same item in your bag. **Sell items** shows who pays more, by how much in percent and when Buddy checked the offer.

### Recording and streaming

Start Buddy normally. Desktop capture can include the overlay, inventory prices and loot labels. Game-only capture may leave the overlay out. Existing `--recording` shortcuts still work and use the same settings as a normal launch.

### Why you might need to visit traders at first

**We need to collect prices before Buddy can save you a trip.** Open each trader you want to compare at least once so Buddy can learn your reputation rank on this PC. Visit again after a rank change. Buddy learns ranks separately for each character.

After a restock, you can skip a visit when Buddy has a current community rate for that trader and your rank. It takes matching reports from at least two independent installations in the same restock cycle. Some traders and ranks may take longer to get enough reports, especially at launch. Open the missing shop yourself if you want to compare it right away.

**Your visit** shows when you checked the other trader. **Community estimate** shows when Buddy last downloaded that rate. Cached rates can still help offline until restock. Your own current visit takes priority.

### Try it in two shops

1. Keep one recognizable item in your bag. Open a shop with the overlay on and leave the timer and item price visible until Buddy reads them.
2. Visit another trader with that item before either shop restocks. Select it in **Sell items** and click **Compare**.

**This item · 2 shops** means Buddy compared the actual bids it read for that item on the active character. Pick a different item to see its own offers. These comparisons work offline.

For a **whole-bag comparison**, let Buddy read three items with different base values at each trader. Three stacks of the same item only give one price. Once Buddy can verify each trader’s rate, it can estimate other offers using your reputation at each shop. Equipment and toolbelt items are optional.

**Buy items** shows how much you’d save or pay extra compared with your last matching price at the same shop and rank. A blue shop icon flags a higher **Trading Post** bid.

If a tooltip covers the selected offer, move the pointer aside or choose another row. After a restock, Buddy waits if several offers could match your selection. If **Show deals** is active, click **Show all** to see offers outside the discount filter.

**Buy items** and **Sell items** each remember your search, selection, sort order and scroll position while you stay at the same trader. Clearing the search or selecting **Slot order** lets you find an item by its position in the game.

Several missives and recipes share an icon. If Buddy asks you to hover, point at the item in the game’s shop or inventory until its title appears. Buddy can reuse a confirmed shop title for the same offer until restock.

### Reading the seven symbols

The arrows beside trader names show where a bid sits in the modeled payout range, including reputation. Three green arrows mean a very high offer, a yellow diamond marks the middle and three red arrows mean a very low offer. The **percentage** compares each trader with the shop you’re in. The best shop you’ve visited can still be in the middle of the range.

With one item, Buddy hides the symbol if rounding could put the bid in two levels. **··· → Trader arrows** turns the symbols off or back on. Buddy saves your choice. The markers on your inventory show selection, inclusion and higher player bids. Symbols on shop stock compare asking prices with your last matching visit.

**Sharing is checked on first launch.** Uncheck it before clicking **Continue** or **×** to stay local. For read-only community prices, open **Settings → Trading Post**.

### Loot and raid history

Buddy can read more of your bag while a loot container is open, including partial ammunition stacks. If an item is still missing, move the pointer off the slot and open your inventory with **Tab** for a fresh scan.

Open **Expeditions** and select a raid to inspect its loot breakdown inside the launcher. **Copy to share** still gives you the report image. Use **Back** or **Esc** to return to the list.

### License change in RC191

The included HUNGER Buddy Community License 1.0 applies to this free Windows build. The last public source snapshot is [RC196](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/a16a99c72df221e163b49807c5851d3dd7008ece). Paid versions and fundraising for shared forks are prohibited, including optional donation buttons and links. You can earn money from gameplay videos and livestreams. RC190 and earlier releases keep their original terms.

## Updates

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching Buddy or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

The launcher checks GitHub once after startup and character selection for a newer Windows ZIP, including pre-releases. **Settings → Updates** shows your installed version and lets you check manually or turn startup checks off. **Update available** opens the same dialog. Select **Open GitHub** to review the release. Once your raid is finished, select **Update & Restart** to download the Windows ZIP, verify its SHA-256 against GitHub release metadata and start the new version. This requires a writable folder and a published ZIP digest. Without a digest, use Open GitHub for a manual download.

Finish your raid and close Buddy before backing up `%LOCALAPPDATA%\HungerLootTracker`. Keep that pre-upgrade backup and the old executable.

Before RC139, use the manual ZIP instructions below. Older updaters can reject packages over 32 MiB. RC139 and later support up to 128 MiB each for the ZIP and executable.

Update & Restart replaces the executable and saves a timestamped `.bak` beside it. The filename stays the same for shortcuts, so check the version beside **Check for updates**. If the new launcher fails its startup check, Buddy attempts to restore the previous executable. Session-only settings reset at restart.

**Rolling back to RC193:** Close Buddy. Move the current RC196 data folder to a separate location to preserve your profiles. Restore the pre-upgrade backup as `%LOCALAPPDATA%\HungerLootTracker` before starting RC193. RC193 reads the restored folder and cannot open additional RC196 hero profiles.

GitHub receives a standard request with the app name and your IP address. No game data, screenshots or logs are included. For offline use from the first launch, create an empty file called `updates-off` in `%LOCALAPPDATA%\HungerLootTracker` before starting Buddy and disable **Market data** in Trading Post during setup. On the first Trading Assistant screen, clear **Share trader prices** before selecting **Continue** or **×**. Both actions save your choice. Leave **Community Prices** off. Turn off **Track quests in game** and avoid opening Quests while online if you want to prevent map preview requests.

## Download and verify

Download the [Windows x64 ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.197/LootTracker-1.0.0-rc.197-win-x64.zip) and [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.197/SHA256SUMS.txt) from the same GitHub release. Verify the archive before extraction.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.197-win-x64.zip
```

Compare the full hash with the matching ZIP entry. Stop if the values differ. A matching hash checks integrity only. Leave Windows protections on. Extract into a fresh folder and run LootTracker-1.0.0-rc.197.exe as a standard user.

## Setup and preferences

Finish your raid before updating. A restart establishes a new starting inventory. Click **Save settings** at the end of the tour. Closing it during startup exits Buddy. After setup, open **Settings** and choose a section directly. **Save changes** applies all edited tabs.

| Section | Preferences |
| --- | --- |
| Overlay | Visibility, container prices, hover prices and loot gains |
| Crafting | F6 Crafting Assistant, recipe hints, wishlist stars and the stash shortcut bar |
| Professions | Select at least one of the nine professions |
| Trading Post | Market data, F7 and bid hints |
| Raids | Automatic start and end, match notifications and sound |

## My Stash

Open **General Storage** or **Weapon Storage** in the Château. Scroll slowly and pause briefly after each move. Press **F8** to review your scan or open **My Stash** in the launcher. **General** and **Weapons** keep separate totals and value histories. The combined vendor estimate uses both saved scans.

- **Items** compares your stock with current buyer demand. **Extra total** uses the available quantities at each price above vendor. Select an item to view the calculation. **View all bids** opens Trading Post. The external arrow opens Companion.
- **Scan review** shows which slots need attention. Hover items marked with a red ! to reveal their titles. Gold slots use cached values. Recheck shared icons after sorting or use **Rescan stash** in the overlay.
- **Over capacity** is valid in both storage tabs. A badge such as 290/264 means Buddy needs to scan all 290 occupied slots. Back up your stash files before returning to RC192. It can show an overfull stash as empty and overwrite it on the next save.
- **Value history** shows the last fully confirmed scan per day over 7 or 30 days. A subtotal or a scan that still uses cached slots does not replace that day's complete reading.

The launcher keeps your last inventory reading when the game closes. With market data enabled, bids refresh about every five minutes while Buddy runs. A grouped bid shows the first expiry. Offers can be filled earlier. Check Companion before trading.

## Shop offers

Open **Traders → Shop offers** and choose Reputation 1–4. Use **Ctrl+F** to search across traders and **Esc** to clear the search. Check reset times and saved data labels before visiting a shop. Reports show confirmed offers, not quantities or complete stock. Enable **Community prices** in **Settings → Trading Post** for read-only access.

## Trading Post

Everyone can browse grouped offers from [HUNGER Companion](https://hunger-companion.com/community/trade) without a key. The launcher checks every five minutes and drops prices after 15 minutes. **F7** opens the market or shows offers for the recognized item under your pointer. The quantity slider estimates the value of selling multiple units against priced bids. Open Companion to check the current listing and complete a trade yourself. Market data can change between refreshes. Disabling **Market data** pauses both F7 and bid hints.

## Crafting Assistant and wishlist

Select **Crafting** in the launcher or press **F6** in the Château. **Craftable now** starts with the recipes you can make most often from your last General Storage scan. The gold count marks the ingredient that runs out first.

- **Total gain** compares crafting the full amount with selling the materials. Estimates assume one output per craft and use available bids with vendor prices as a fallback. Confirm orders before trading.
- **Almost there** shows recipes missing one or two ingredient types. Check the missing quantities and the cost of buying them. **Most profitable** and **Better to sell** compare the two options.
- Choose **Plan craft** to change the quantity, inspect the price breakdown or save a wishlist target. This leaves your stash unchanged. Without a scan, choose **Recipe book** to browse recipes and vendor estimates.

Search by recipe or ingredient. Select a profession to browse from the lowest level up. Select **View recipe** for an ingredient you can craft or **View uses** for other recipes that need it.

Set the number of crafts to compare total vendor sale value with the ingredients. Estimates assume one output per craft. Save a recipe or material using its star or right-click. Open **My wishlist** to review targets and **Materials** for combined quantities. Your wishlist is local.

## Crafting and item titles

- Enable **Overlay → Hover prices** and **Crafting → Recipe hints** in Settings. Hover over a material and click a recipe to see its ingredients. If a recipe is missing, check **Settings → Professions**.
- In the Château, hover over a material in your inventory or stash. A stash preview applies to the highlighted item only. You can inspect items without affecting raid history.
- The recipe panel opens on hover. A separate compact text list is available by holding **Alt** over a material in your own inventory during a raid.
- If items share an icon, pause until the English name appears. Windows reads the title locally. When the tracker can match a single pickup to a new slot, the item carries its price into your total. Inspect it again in your bag if you looted several similar items quickly.
- The skin catalog contains 89 schematics. Live tooltip recognition is experimental. A missing title can leave the price unknown.

## Match alerts and player loot

- **Match alerts after Alt+Tab.** Wait for **Searching for a raid** before switching apps. The tracker alerts you when it sees **Launching Expedition**, a loading title or a recognized spawn. Click **Return to HUNGER** to switch back, or use × to dismiss the alert. If Windows blocks the switch, use Alt+Tab.
- **Search stopped.** If the queue banner disappears and the Château remains visible for several seconds, the tracker prompts you to check the queue. If it cannot verify the window after about five minutes, you may get a neutral reminder.
- **Player loot.** If the pointer hides the count, Buddy compares the visible part of the icon with the last confirmed stack. The next readable count replaces the displayed quantity. Scrolling back requires a fresh count. Restored price labels never add pickups to your haul.
- **Bag swaps.** The tracker can confirm a larger inventory from the capacity badges even when one bag is unidentified. Other loot can keep updating while the bag itself remains unpriced.
- **Price feedback.** Verified losses from drops or consumption appear in soft red. Improved recognition for Club and Longboy reduces flicker when the overlay covers part of the icon.

**Background capture.** Match alerts are on by default with automatic scanning and Auto raid start. After a confirmed queue, Windows Graphics Capture checks the game window locally while you are away. These frames are neither saved nor uploaded. Disable **Settings → Raids → Match alerts** to opt out. Minimized games may stop sending frames. After a match alert, Buddy can keep checking for the map and spawn for up to three minutes without a click. Use the English interface at default scale.

## HUNGER Buddy launcher

Use the sidebar to open **Crafting**, **My Stash** or **Trading Post** inside the launcher. Open **Expeditions** for the Atlas, saved reports, and the **View session** button. Select a map to filter the Atlas or select a raid to view its report. During a raid, **Overview** shows **End raid** once Buddy has your starting inventory. After saving, open **Expeditions** to view the report.

## Setup and support

Help and support shows the primary display and any shortcut conflicts. Copy setup puts a brief technical summary on the clipboard, without account details, paths, screenshots or logs. Nothing is sent automatically.

Exclusive fullscreen may cause freezes or crashes when opening F6, F7 or F8. Use English, default UI scale and borderless fullscreen on the primary display. 2560 × 1440 is the reference layout. The 5120 × 1440 scanner supports a split inventory and centered stash. A 5120 × 2160 recording also covered matchmaking, automatic raid start, containers, inventory, solo extraction on Sarlat Farm and the stash. Other maps and party sizes at that resolution still need testing, as do live capture and GPU-stretched modes. Automatic scanning requires a matching game window and a landscape display at least 640 × 480 and 5:4 or wider. Small digits can be missed.

The default HUD sits near the right edge of the central 16:9 area on ultrawide monitors. Existing custom positions are preserved. For display issues, include game and desktop resolutions, GPU scaling mode and the relevant time in `Logs\Overlay-performance.txt` under the active hero's data folder. The timing log measures Buddy scans.

## Start a run

1. Close any previous tracker. Use Windows x64 and borderless fullscreen HUNGER with the English UI on your primary display. Check the display notes above for experimental layouts.
2. **Settings → Raids → Auto raid start** recognizes Sarlat Farm, Jacques Bridge and Sombre Forest at spawn. If you launch Buddy mid-raid, close Tab so the compass and health bar are visible. **Likely Château** is an estimate. Opening inventory alone cannot start a raid while Buddy waits for a spawn.
3. When **In raid** appears, open Tab before picking anything up. A loot panel can also provide the first reading, with estimates for hidden gear. Items already held at that point count as starting gear. If detection fails, use **New run** in Tab.
4. Check your inventory before leaving. Let Auto raid end read the result or use End raid manually. If the tracker sees a return to the Château or another queue with an unfinished run, it pauses and asks for the outcome. Use **Ctrl + F11** if needed. After saving, the next recognized spawn starts a fresh run. Keep HUNGER focused during transitions. A missed return can leave the tracker active until you end the raid manually.

| Shortcut | Action |
| --- | --- |
| F6 | Open Crafting Assistant in the Château |
| F7 | Open Trading Post |
| F8 | Open My Stash in General or Weapon Storage |
| Esc | Go back or close the active Buddy panel |
| Ctrl + F11 | End the raid or view its report |
| Ctrl + F8 | Scan the primary display manually |
| Ctrl + F9 | Hide or restore the entire overlay while tracking continues |
| Ctrl + F10 | Log the current scan mode, scale and hover state. Point at a detected slot to include recognition scores or a coin reading. With screenshots enabled, also save recent panels, even after closing the chest. |

## Read the overlay

The overlay hides automatically when you leave HUNGER. In Tab, click **Hide** beside **New run**. To bring it back, open Tab and click **Show overlay** at the counter position. You can also use **Ctrl + F9** or the launcher’s **Overlay** menu. The eye controls only the coin frame.

When a bag auto-equips while looting, two matching scans must confirm both the larger grid and the capacity badges of the equipped bags. If a badge is obscured or the grid shrinks, open Tab to verify. The HUD shows positive changes since the starting inventory. It combines matching item quantities across the backpack, sling, lockbox, toolbelt and equipped gear, plus positive coin pouch growth. Gear capacity and loaded ammo indicators do not count as extra items. For a reliable starting count, leave the full inventory open briefly with the cursor away from items. Covered starting slots can defer the baseline until they become readable. Before the baseline, the panel can display gross inventory value. Coin stacks in containers use 10,000 copper per gold, 100 per silver and 1 per copper. Container prices describe available loot and do not count as acquired items. Prices appear below regular containers and may move above when a tooltip opens. Two matching views of both stowed slots can confirm their value during looting. Open Tab if the slots are clipped or covered. On scrollable six-column bodies each price appears on the item, and Visible value covers fully visible rows only. Pause scrolling briefly to update the prices.

Coins and named items get separate gain lines. Repeated gains from the same source can combine while visible. More than five sources collapse into a summary after the fourth line. If simultaneous losses reduce the gain, Net gain shows the capped change. Preview gains simulates 23 copper in coins and 50 copper from a Shambler Hand without changing your run.

- A tilde marks an estimate. Ctrl-clicking the last stable priced stack before a container closes may preview its value until the next scan. Other transfers may need a full inventory scan.
- Container bars show stack totals. /ea means the quantity is uncertain. Partial totals can omit unresolved items.
- L and S indicate lockbox and sling. T1 through T6 are toolbelt slots and E1 through E9 are equipment slots. An asterisk marks cached contents. A question mark flags an uncertain reading. Epic keys with shared artwork use an average price. Remaining uses do not multiply their value.
- Move HUD pauses automatic scanning. Lock HUD restores click-through. Edit an item, quantity or unit price to correct a scan. Learn coins saves corrected coin digit examples locally.
- Opening images and manual scans can change the displayed inventory. Keep other windows clear of tracked areas.

## Hover prices and reports

Use Settings → Overlay → Price display to select Per stack (default) or Per item for hover and container labels. This does not change totals. Open a recent expedition and scroll the list under the report to see observed pickups, final quantities, lockbox contents and values.

With Auto scan, HUD and Hover prices enabled, pause over a recognized player slot for about a quarter second. The tag shows the total stack value. While waiting for spawn or after saving a run, the tracker checks a small area around the hovered slot independently. A recently read quantity can be used briefly if the same item stays highlighted. Hidden or unrecognized items do not show prices.

At 1280×720, 1600×900, 1920×1080, 2560×1440 and 3840×2160 with the HUD visible during gameplay, the tracker samples a lower-left area (440×52 at 1440p) for English coin notifications. A ~ marks a provisional total. Rapid or repeated pickups can be missed. Open inventory to reconcile with the pouch before ending a run.

**Auto raid end** is on by default for supported raid layouts. Keep HUNGER focused, automatic scanning enabled and the overlay visible after setting a baseline. A confirmed death or extraction saves the run. After death, the report opens when the XP screen is detected. If you skip it, press Ctrl + F11 to view the saved report.

**Time in raid** uses the whole minutes beside the hourglass on the yellow Extraction Complete or red Extraction Failed screen. Keep that screen visible for a moment. The tracker checks for up to two minutes after confirmation, including after closing the report. If the time arrives late, the current report and its PNG update. Copy the report again to share the updated time. A leading ~ means the time is an estimate from the initial inventory scan and may include time in the Chateau. A new run ends the previous check. Game minutes are saved next to the PNG in a .minutes file. Keep this file when backing up history.

Death reports separate the last observed lockbox loot from other loot when the transfer and starting counts are known. This is an estimate based on the last inventory, not proof of what was kept. Map and group details may appear after confirmation. Leave the death card visible briefly for cause detection. Brute, Shambler and Waif have reference images. When a later container hides the lockbox, the report marks the last observed split as estimated. Trio is experimental. Unknown details are omitted. Back up .details files alongside the report PNGs.

In **Expeditions**, select a run and choose **Timeline** to see observed item and coin changes from the local log. An item leaving your inventory may have been used or dropped. Gaps and delayed changes can occur with incomplete scans. Streaks include all extractions. Loot per minute divides loot from non-partial, timed extractions by their combined minutes.

Before returning to the hub, open full inventory for a final check when possible. With Auto scan on and the HUD locked and visible, open the full inventory after establishing a baseline. Click End raid beside the coin counter or press Ctrl + F11. In HUNGER the choice and report appear over the game without taking focus. Select Extracted or Died to save and pause updates. Escape, the X and Ctrl + F11 dismiss the overlay. Escape can also affect the game. Switching applications dismisses the overlay. Only the buttons accept clicks, so clicks on the picture reach the game. Copy to share copies the PNG content to your clipboard. Close returns to the frozen result. View report reopens it. New run manually clears it for the next baseline. Discarding an active raid asks for confirmation. The PNG shows the most recently tracked loot, not guaranteed proceeds, and the raid duration. Each character has a Reports folder containing PNGs and history.txt. Each run can be recorded once. Select New run for the next expedition. Previous extraction shows the last successful run before that report. Prior average includes all earlier successful runs, including recorded zeroes and partial values, rounded to the nearest copper. Deaths are excluded from value comparisons. Missing history shows No info yet. Raid reports stay local.

SCAN TIME log entries show median and 95th percentile processing time by scanner mode, not game FPS.

## Local data

Buddy stores its data under `%LOCALAPPDATA%\HungerLootTracker`. The first assigned hero uses the existing files in that folder. Additional heroes use separate folders under `Characters`. The root `characters.json` records the roster, active profile, and archived profiles. Back up the entire root to keep profiles and shared preferences together.

Each hero's data folder contains `general-storage.json`, `weapon-storage.json`, `wishlist.json`, and the hero's reports, logs and personal trader history. New reports include a `.loot.json` file beside the PNG. Quick setup saves sound, recipe filters and setup completion in the shared `quick-setup.json` at the root. Recipe and skin data are bundled locally. No Companion key is required.

Before a test, open **Settings** and enable **Save issue screenshots this session**. It starts off each launch. Press **Ctrl + F10** during an issue or within 60 seconds of closing the panel. **Settings → Open diagnostics** opens the current run folder under the active hero's `Logs` folder. Leave Buddy running until the images finish saving.

With diagnostics enabled, unknown-items.txt groups distinct samples by the closest candidate for review. These guesses never assign prices. The tracker keeps up to two recent inventory and two loot views in memory, sampled from the normalized scan regions. Other areas are black. Another chest can replace the earlier views. Repeated recognition failures, unstable hover matches and rejected scans can trigger a save without a hotkey. Overlapping windows can appear in the images. Review files before sharing. Turning capture off or starting a new run clears the buffer. Saved images remain on disk until deleted.

Each run allows 24 automatic panel images and 40 total, plus up to 90 automatic slot crops and 100 total. Automatic panel captures have a five-second cooldown. The log links filenames to frame numbers and recognition details. A candidate is a hint, not a confirmed match.

## Limitations

OCR, fast transfers, tooltips, scroll position and hidden slots can cause incomplete or delayed readings. No compatibility or endorsement by the game developer is implied. Before public distribution, review game rules and redistribution rights for HUNGER coin artwork, catalog and recognition data. Base prices and low-resolution matching descriptors derive from [MetaForge](https://metaforge.app/hunger/database/all), dated 2026-12-14. Digit and search-state templates are derived from supplied screenshots.
HOVER entries in the local run log record visibility transitions, cursor coordinates over slots, match source, fallback scores and scan state. Stable states repeat every two seconds. A weak match can retain a visible price for up to 360 ms since the last positive reading.

## Settings → Customize HUD

Use **Overlay** on the dashboard for **Always**, **Inventory + loot**, **Inventory only**, **Raid + panels** or **Off**. Raid + panels hides the HUD while walking in the Château. Inventory only also hides container prices. Ctrl + F9 toggles visibility. Automatic inventory tracking continues while hidden.

Preview the counter (10–48 px), coin size and spacing, opacity, font, frame and bold weight. Adjust gain text (10–40 px), duration (1–6 seconds), item names and placement. Reset defaults restores the preview. Save HUD writes preferences to hud-style.txt next to position.txt.

The coin frame is off by default. During a tracked run, open the full inventory with Tab and click the eye at the upper right of the locked counter to toggle the frame immediately. The eye hides when you leave inventory. In Customize HUD, click the preview eye or select Framed, then Save HUD.

With the full inventory open during tracking, hold the four arrows at the top left of the counter and drag. The HUD snaps within 10 pixels of the screen edges or center. Release to save. Move HUD is available in Developer options. Customize HUD offers 13 font choices for the counter and gains.

## Expedition report

New PNG reports rank the three most valuable item groups above your starting quantities in the final reading. The report shows observed value before death, not retained loot. A small gold warning icon marks estimates. Hover over the icon for details. Older runs without a saved reason show a general explanation. A streak counts consecutive extractions. Record percentages compare against the previous highest recorded extraction. Earlier PNG reports remain unchanged. The build includes chateau.jpg, a generated background illustration.

View report refreshes older report previews from local history. Copy to share uses this refreshed image. The original PNG stays unchanged. Item details from old logs are included only when their net value matches the saved amount.

The tracker uses the inventory header to correct offsets of up to two physical pixels on supported beta displays. Gain lines start at the left edge of the counter. Amounts and names use shared columns.
Multi-row loot grids use matching row numbers next to the game slots and the price rows below the frame. Unrevealed slots do not contribute to the total. The progress count disappears when all slots are revealed. Partial indicates a price or quantity is still unconfirmed.


## Trading Assistant and community prices

Buddy saves visits in the active character's personal trader history. Each local file can include the visit time, trader, reputation rank, restock time, stock and offers for visible inventory, equipment and toolbelt items. These are quotes, not completed sales.

On the first Trading Assistant screen, **Share trader prices** is checked. **Continue** and the **×** in the title bar both save the current choice. If checked, Buddy starts reading community prices and sharing eligible new visits only after the choice is saved. Uncheck it before either action to stay local. No account or key is needed.

Opening the screen alone never enables sharing. If Buddy stops before you choose or cannot save the choice, sharing stays off. A saved **Off** choice skips this screen on later launches.

Change your choice in **Settings → Trading Post → Community prices** and select **Apply**.

- **Off** uses only local trader history. Buddy stops community price requests.
- **Read community prices only** downloads matching quotes without sending an installation ID or visits.
- **Read and share new trader prices** also submits eligible new visits over HTTPS. Reports include trader, rank, restock time, public shop offers (hashed item codes, quantities and prices), and a price factor calculated locally from bids when available.

When you choose sharing, Buddy creates a random installation ID. The ID stays on your PC. Each report includes a code derived from that ID and the trader name, so repeat reports for that trader can be linked and counted once. This is pseudonymous. Cloudflare processes network information such as your IP address. The reporting database does not store IP addresses. The feature never sends screenshots, searches, inventory lists, individual inventory bids or visits from before you opted in.

Each time you enable sharing, Buddy saves a new local ID in `TraderCommunity/sharing-session.id` to prevent older queued reports from being sent. This ID stays on your PC.

Buddy queues one eligible report per trader and reputation rank in `TraderCommunity/pending.json` before sending. If the connection fails, Buddy retries while running, including after a restart. A more complete scan can add missing shop prices or a price factor for the same restock. Buddy sends reports separately and stops retrying 10 seconds before the trader restocks. Reports queued by an older build keep their original 30-minute limit. Switching to read-only or Off cancels retries and clears the queue. If local storage is unavailable, queued reports may be lost when Buddy closes.

Buddy keeps the latest confirmed prices in `TraderCommunity/quotes.json` until each trader restocks. An outage, an empty reply or a restart leaves still-valid prices available. New observations update the matching trader, rank and item. Conflicting reports withdraw the affected estimate. Off clears the cache. Local trader comparisons stay available.

Community estimates require two matching sources. Every two minutes the service checks for matches and removes raw reports that have reached six hours or the trader's restock. The RC192 service update keeps confirmed prices without source IDs until restock and ignores timers outside the confirmed cycle. It requires a separate server rollout. Buddy checks for updates every five minutes during play and normally hides prices five seconds before restock. When a successful refresh omits a shop, its prices can disappear up to five seconds earlier to allow for timer corrections. Turning sharing off does not retract reports already sent. The separate Trading Post market data setting is unchanged.

To clear personal trader history, close Buddy and remove the visits you want to clear from `TraderHistory` (Main) or `TraderHistory-2` (Second) in that hero's data folder. These trader history choices are separate from Overview hero slots. Removing the shared `TraderCommunity` folder at the data root resets the sharing choice and local ID. Previous private test keys and preferences in `TraderPilot` are ignored.
