# HUNGER Loot Tracker 0.9.0
Windows x64, 2560 x 1440, English UI, primary display, borderless. Close older versions. Build locally with build.cmd using the Windows .NET Framework compiler. No online requests or game memory access.

## First run
- Enable Auto scan, minimize the panel and focus the game. Open your full inventory before looting. Leave it unobstructed until Tracking active appears (two matching readings). The first accepted full inventory is your baseline, even in the hub. Click New run between expeditions.
- The floating counter shows positive combined backpack, lockbox and sling quantity differences grouped by item name and positive pouch growth, in gold, silver and copper. Before a manual baseline, it shows gross values. A tilde indicates estimated key prices. An exclamation mark warns of missing data.
- Move HUD enables dragging and pauses automatic scanning. Lock HUD restores click-through. Position is stored under LocalAppData/HungerLootTracker. Keep the HUD away from inventory elements.
- Ctrl + F8 manually scans the primary display. Ctrl + F9 toggles the HUD. Open image is for manual testing. Click Set baseline to accept a corrected full reading. Manual scans and image imports can change the displayed value.
- Save scan saves the last captured image on request. Automatic scans capture selected screen regions only. Manual scans can include private desktop content.

## Local diagnostics (0.9.0)
Save diagnostic crops locally is enabled by default for automatic scanning. Two consecutive failures at the same position can save an unknown item, unreadable stack or coin field. The run log includes the filename and, when available, the nearest catalog candidate and similarity. Candidates are diagnostic hints only.
Hover a detected slot and press Ctrl + F10 to mark a mistake. The marker is logged even if no slot is available. Open diagnostics opens the current run folder next to its log under %LOCALAPPDATA%/HungerLootTracker/Logs. Similar crops are filtered. A run saves at most 90 automatic crops and 100 total. Files remain local until you delete them. Disabling capture does not delete earlier files. Overlapping windows may appear in crops.

## Limitations
Automatic polling checks for a foreground process beginning with Hunger and the two sampled grid header positions every 145 ms when idle, targeting 118 ms for full inventory and 65 ms for containers. Scrolled layouts, other scales and obscured inventories can fail. The counter keeps the last reading between scans. Verify the baseline in the panel. The scan does not independently verify every slot against the text header. Matching reads can share errors. No automatic extraction or death detection yet.
Equipped gear and toolbelt are excluded. L denotes the single lockbox slot, L* a cached reading, S a sling slot. Hidden contents may become stale. Reopen full inventory to confirm. A question mark on the HUD flags a container that closed with no confirmed change. Instant transfers without an observable frame require another scan. Automatic scans reject missing currency, invalid grids and abrupt container capacity changes. A full inventory scan is needed after changing bags. Some numbers and shared icons are ambiguous. Check and edit the table as needed. Corrections last for the current reading. Epic keys default to the mean of The Pit, Jacques Folly and Undercroft prices. Use the dropdown to override one scan. All three share one baseline count.

## Release checks
catalog.dat contains local matching descriptors and base prices derived from https://metaforge.app/hunger/database/all on 2026-12-14. digits.dat contains glyph samples. coins.png is the supplied game HUD reference. Private test resources. Verify game rules and redistribution rights before publication. No anti-cheat compatibility or endorsement is implied.
English text logs in %LOCALAPPDATA%\HungerLootTracker\Logs. New run starts a new file. Ctrl + F10 marks the current time. Open log opens a snapshot in Notepad. Changed readings only. ADDED and REMOVED describe observed net differences between complete readings. Automatic diagnostic crops are optional. Logs persist until deleted.


## 0.6 test features
Container prices and Loot gains are separate controls. Leave Auto scan enabled. Preview gain shows a sample without changing your balance. Revealed is a subtotal of recognized visible stacks on the left. It never credits your personal balance. Detection targets centered 106 and 218 pixel slots on the sample 1440p layout. Labels require two matching scans. Unrecognized or searching slots are skipped. The eye templates and digit sample in eyes.dat come from the supplied video frames. Other animations, hover tooltips, scroll offsets or sizes may affect results.
A floating gain shows net positive change between repeated valid automatic readings. Short bursts can combine. Manual scans, baseline creation and edits do not trigger it. A fast pickup may only appear when the inventory reopens. Ctrl + F9 toggles the main HUD. Use Container prices for the separate price layer.

## 0.6.1
Save labels exports the last stored container scan with reconstructed price labels, not a recording of real-time positioning. Save scan remains the raw view. CONTAINER log lines include detected slots, estimates and displayed prices. A quantity of -1 indicates an unreadable quantity. /ea means unit price only and does not contribute to Revealed.
Partial scans can now trigger gains for confirmed increases in known items. A question mark after a fast close means reopen your inventory to verify the pickup. No gain is inferred solely from closing a container. Numerical descriptors updated from the supplied Tinker screenshot.
0.6.2: A single recognized stack with unreadable quantity retains the last valid count while present. A tilde marks an estimate. Check Qty to correct it. Obscured grids and abrupt automatic drops below five slots are guarded. Restarting the app starts a fresh baseline.
0.6.3: Item tracking continues when currency is unreadable. The last complete pouch is retained until all fields are readable. The first valid balance is the reference if the starting pouch is unknown. Unidentified initial items can affect later totals. Review PARTIAL and POUCH HELD log entries. Optionally correct unknown money fields and select Learn coins. Local glyph samples are stored in %LOCALAPPDATA%\HungerLootTracker\Digits.
0.6.4: Sling contents are read only in full inventory. S* rows reuse the last full reading. Open full inventory after a sling change. BREAKDOWN records item gain and pouch gain separately. A first unreadable balance still defers the reference until the first complete reading.

## 0.7
The HUD and gain popup use transparent backgrounds. Use Move HUD and drag the visible text. Estimates and diagnostic flags are in the main panel and log.
The compact inventory header and pouch graphics are separate panel anchors. Two missed probes are tolerated. Clicking a slot hides its own label only. The remaining labels keep their confirmation history. A hidden price window can restore itself on an unchanged scan.
L? indicates an unconfirmed move or drop. When one single item disappears while the lockbox is hidden and the last confirmed box was empty, the display can keep its value until full inventory is opened. A real drop can therefore temporarily overstate loot. L* is a previously seen item. Open full inventory after transfers and before extraction.
0.7.1: Container price strips use gold, silver and copper dots. Zero denominations are omitted. Rows with native counters move the strips up. Total value includes priced stacks only. Revealed counts are inferred from visible items and search icons, excluding empty slots. Wide items count once. Partial means an item or quantity could not be priced. The main HUD stays transparent.
0.7.2: Price bars stay at the bottom of each slot with space reserved for stack counts. Neutral transparency key and crisp edges for the HUD and gain animation. Copper clipping scales with icon size.
0.7.3: Full-width price strips start immediately below the item grid. Multiple rows are mirrored in order underneath the entire grid. This replaces the earlier in-slot layout.
0.8: Individual stack glyphs 0-9, split recognition for touching digits and legacy templates as fallback. Adjusted full inventory pouch reading area. Version 0.8.1 includes all ten pouch digits, including 2, 6 and 8 from the supplied screenshots. Use Learn coins for local samples.

0.8.2: Larger centered gain popup with a 1.85 second duration. Preview gain simulates a positive change without changing the loot balance.
0.8.3: With automatic scans and container prices enabled, Ctrl-clicking the last stable priced stack just before auto-close previews its gain (~). The next inventory reading replaces the estimate. PREVIEW and RECONCILE log entries record the estimate and observed count change. Dragging, Take All and missed clicks rely on normal scans.
0.8.4: Check visible stack digits before marking dark icons as searching. Recheck previously priced stacks against the current icon and quantity when a border or match drops out.
0.8.5: Container slot detection checks the inner seam when bright backgrounds obscure the outer rim.
0.8.6: Validate the inventory icon contrast and hide container prices on the first missed panel probe. PRICE OVERLAY logs show visibility changes.
0.8.7: Empty container slots require aligned corner markings to avoid skipping visible items such as Cabbage Soup.
0.8.8: Slot occupancy uses local contour detection across multiple scanlines.
