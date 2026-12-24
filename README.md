# HUNGER Buddy

**See what your loot is worth before you pick it up.** Hover an item during a raid to compare its vendor value with player bids. HUNGER Buddy tracks your haul as you loot.

![Looting a jacket in HUNGER with three Damp Rags and the green F7 offers bar](docs/raid-hover.png)

*From a raid. The vendor pays 12 copper for all three Damp Rags. A buyer offered 50 silver for one. Press **F7** to check the orders.*

## [⬇ Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.190/LootTracker-1.0.0-rc.190-win-x64.zip)

[SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.190/SHA256SUMS.txt) · [Installation](#your-first-raid) · [RC190 release notes](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/tag/v1.0.0-rc.190)

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [☕ Support development on Ko-fi](https://ko-fi.com/wigbolt) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

## RC190 · Inventory prices 🎄

See vendor prices directly on items in your raid inventory. Pick one of seven styles and three sizes in the new preview, or open **Settings → Overlay** later. Choose **Per stack** or **Per item** there too.

## RC189 · Missive recognition and loot prices

- Hover **Filthy François’ Secret Diary** or **The Lefèvre Findings** to identify the title. Buddy can now read both on the two reported screenshots at 2560 × 1440.
- When missives share an icon, Buddy uses their position and nearby items to track pickups and drops.
- Price labels stay visible through more brief recognition gaps in small containers and player loot. Wide weapons get a second check when the first match disappears.
- **The Erosion of Conscience** uses the rarity marker to select the Epic or Legendary price. If a title still has conflicting prices, the stash bar shows **Price uncertain**.

We tested two 1440p screenshots scaled to 38 sizes. Both titles worked at 1920 × 1080, 2560 × 1440, 3440 × 1440 and 3840 × 2160. Some sizes still miss one or both titles. [Results by resolution](docs/RC189-missives.csv)

Use **Windowed Fullscreen (Borderless)**. We are still investigating a reported freeze and crash with F6 in exclusive fullscreen.

## RC188 scanner performance compared with RC187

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

Local Windows medians. The second table compares separate RC188 development steps. The key test uses one shared icon. Results vary by hardware and scene. [Full timings, slower cases and test methods](docs/RC188-performance.md)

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

## Tools for the Château

### Crafting Assistant

Open **Crafting Assistant** in the launcher or press **F6** in the Château. **Craftable now** starts with the recipes you can make most often from your last General Storage scan. The gold count marks the ingredient that runs out first.

- **Total gain** compares crafting the full amount with selling the materials. Estimates assume one output per craft and use available bids with vendor prices as a fallback. Confirm orders before trading.
- **Almost there** shows recipes missing one or two ingredient types. Check the missing quantities and the cost of buying them. **Most profitable** and **Better to sell** compare the two options.
- Choose **Plan craft** to change the quantity, inspect the price breakdown or save a wishlist target. This leaves your stash unchanged. Without a scan, choose **Recipe book** to browse recipes and vendor estimates.

#### Launcher and in-game views

![Crafting Assistant in the launcher showing 12 Deux and the gain from crafting](docs/deux-launcher-186.png)

![Crafting Assistant in game with the F6 panel open](docs/deux-f6-186.png)

*Both examples use sample stock and prices.*

### My Stash

Scroll through both storage tabs, pausing briefly after each move. **F8** shows separate totals and histories, plus a combined vendor estimate.

- **Items** compares your stock with current buyer demand. **Extra total** uses the available quantities at each price above vendor. Select an item to view the calculation. **View all bids** opens Trading Post. The external arrow opens Companion.
- **Scan review** shows which slots need attention. Hover items marked with a red ! to reveal their titles. Gold slots use cached values. Recheck shared icons after sorting or use **Rescan stash** in the overlay.
- **Value history** shows the last fully confirmed scan per day over 7 or 30 days. A subtotal or a scan that still uses cached slots does not replace that day's complete reading.

Buddy saves your last scan. Grouped bids show the earliest expiry. Check Companion before trading.

![My Stash showing buyer demand, expiry, vendor prices and potential extra value](docs/my-stash-186.png)

#### Weapon Storage and value history

**Weapons** counts each weapon once. The ammunition shown on a weapon does not increase its quantity. This example uses 30 weapons across four types.

![Weapon Storage showing 30 weapons and a separate vendor total](docs/weapons-186.png)

**Value history** keeps the last confirmed scan for each day. The striped columns mark days without a confirmed scan.

![One confirmed day of stash value with six days without scans](docs/value-history-186.png)

![Container loot with individual prices and a total](docs/loot-prices.png)

[Earlier crafting benchmarks](docs/RC181-performance.md) · [Compare RC188 with RC189](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.188...v1.0.0-rc.189) · [Display testing](#display-testing) · [Build from source](#build-from-source)

## Trading Post

Hover loot during a raid or an item in your stash and press **F7** to see its orders. Press **F7** without hovering to browse the market. In the launcher, select **Trading Post**.

![Trading Post showing buyers, sellers, prices per item and expiry times for Jacques Folly Key](docs/trading-f7-186.png)

In this example, the highest bid for one **Jacques Folly Key** is **4 gold and 20 silver**. The vendor pays **82 silver and 12 copper**. Selling to the buyer would earn **3 gold, 37 silver and 88 copper extra**.

Move the quantity slider to see how much buyers offer for the whole stack. Select **Buyers on Companion** to check availability and arrange a trade. The examples use sample orders.

![Trading Post in the launcher with a Jacques Folly Key selected](docs/trading-launcher-186.png)

**Market prices are available to everyone.** No account or API key is needed to browse. Data comes from [HUNGER Companion](https://hunger-companion.com/community/trade) and refreshes every five minutes. Disable **Settings → Trading Post → Market data** to stop automatic checks.

> **Already using Loot Tracker?** Finish your raid, then choose **Settings → Updates → Update & Restart**. RC190 keeps your saved reports and preferences. The ZIP and EXE still say `LootTracker` so older versions can install this update. Check the version below **Check for updates** in the sidebar.

## Your first raid

1. Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Choose **.NET Desktop Runtime → Windows → x64**.
2. Download the [Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.190/LootTracker-1.0.0-rc.190-win-x64.zip) and [SHA256SUMS.txt](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.190/SHA256SUMS.txt). [Check the download](#check-your-download), extract the ZIP into a writable folder and run the EXE as a standard user.
3. Set HUNGER to **English**, borderless fullscreen and default UI scale on your primary display. Complete the five setup tabs and click **Save settings**. You can reopen any section directly from **Settings**.
4. **Set your starting inventory before looting.** Open Tab after spawn and wait for the counter. Opening a loot panel first also works, though hidden gear may be estimated. Items already in your bag at the first scan count as starting gear.
5. Check Tab again after a bag swap or fast transfers. Before leaving, give Buddy one last look at your inventory and leave the XP screen visible briefly. If detection misses the ending, press **Ctrl + F11**.

## Plan a craft

Open **Crafting Assistant** and choose **Recipe book**. Search by recipe or ingredient, or pick one of nine professions to see recipes in level order. Hover over a material in the stash and press F6 to start with its uses.

![Recipe book showing ingredient costs and expected vendor profit for 15 Apple Pies](docs/recipe-186.png)

**15 Apple Pies** take 45 Fine Cinnamon, 60 Fresh Apples and 60 Flour. Vendor gain is **24 silver and 75 copper**.

- Follow **View recipe** to craft an ingredient or **View uses** to find other recipes that need it.
- Click a star or right-click a recipe or material to save it. **My wishlist** keeps your targets. **Materials** combines the quantities you need across recipes.
- Enable **Settings → Crafting → Wishlist markers** to spot wanted materials while looting. You can switch off recipe hints and keep F6.

## The HUNGER Buddy interface

![HUNGER Buddy overview with extraction rate, loot by map and recent expeditions using sample data](docs/overview-186.png)

Open **F6** Crafting Assistant, **F7** Trading Post or **F8** My Stash in the Château. Find raid reports under **Overview → Recent expeditions**.

### Session and expedition reports

**Session** shows how much you extracted during this play session and how the raids compare.

![Session view with eight sample expeditions and loot per raid](docs/session-186.png)

Select a run under **Recent expeditions**. **Picked** includes items you used or dropped. **At end** shows what remained at the last scan. In this example, both Powder Cakes are in the lockbox and the Thin Gruel is gone.

![Sample expedition report with 10 silver protected, 1 silver and 40 copper outside the lockbox, and four item rows](docs/report-186.png)

## During an expedition

- **Starting mid-raid** — With Auto raid start enabled, close Tab and keep the compass and health bar visible. When **In raid** appears, open Tab or a loot panel to set your starting inventory.
- **HUD visibility** — Select **Overlay → Raid + panels** to hide the counter while walking around the Château.

| When | What Buddy shows |
| --- | --- |
| Opening a chest | Prices beside revealed items and the value of the visible loot. Picking something up updates your haul separately. |
| Looting a player | Labels follow the scrolling grid. If the pointer covers a count, Buddy can reuse the last confirmed quantity while the visible icon still matches. |
| Inspecting your inventory | Stack value on hover. Hold **Alt** over a material for crafting hints. Leave shared icons highlighted until the English title appears. |
| Waiting after Alt+Tab | Wait for **Searching for a raid** before switching apps. With match alerts enabled, Buddy can detect your spawn even if you ignore **Match found**. A minimized game may stop sending frames. |

**Partial** means something could not be priced. **~** marks an estimate. A shared icon, unreadable count or quick transfer can leave a gap. Reinspect recipes and cosmetic schematics after restarting. Avoid switching builds mid-raid because a restart establishes a new starting inventory.

### How Buddy handles player loot

A digit in a price label could look like a corner mark on an empty slot. [The scanner](work/Source/Loot.cs) now checks for the price label’s borders and visible texture on the item above it. This keeps stacks such as Leather Armour Plate visible without holding the old price after a pickup.

When the cursor hides a count, [ContainerMemory](work/Source/ContainerMemory.cs) checks the uncovered part of the icon. A match can keep the label visible for another 200 ms. The next clear count takes priority. After scrolling, a returning stack needs a fresh quantity reading. These checks affect displayed prices only. They cannot add a pickup to your haul.

[Player-loot regression tests](tests/ContainerChecks.cs)

### Setup, settings and match alerts

Choose **Per stack** or **Per item** for hover and container prices. The total tracker always uses the full stack.

![First setup step showing price display and overlay visibility options](docs/setup-186.png)

Open **Settings** to change the HUD, professions, market data or raid alerts after setup.

![Settings with HUD customization, feature controls and diagnostics](docs/settings-186.png)

![Match alert with the option to return to HUNGER](docs/match-139.png)

## Shortcuts and preferences

| Key | Action |
| --- | --- |
| F6 | Open Crafting Assistant in the Château |
| F7 | Open Trading Post where available |
| F8 | Open My Stash in General or Weapon Storage |
| Esc | Go back or close the active Buddy panel |
| Ctrl + F8 | Scan the primary display manually |
| Ctrl + F9 | Hide or restore the overlay |
| Ctrl + F10 | Mark a recognition issue locally |
| Ctrl + F11 | End a raid or reopen its report |

**Settings** has separate pages for Overlay, Crafting, Professions, Trading Post and Raids. Use **Customize HUD** for placement and appearance. [Open the full guide](work/Source/README.md) for troubleshooting.

## Display testing

| Setup | Testing so far |
| --- | --- |
| 2560 × 1440 | Reference layout |
| 1920 × 1080 | In-game checks of stack prices and totals |
| 2304 × 1440, 1920 × 1200, 1680 × 1050, 1920 × 1440 | Experimental 16:10 and 4:3 layouts checked in game |
| 1600 × 900 and smaller | Small digits and thin icons can be missed. A recorded 1600 × 900 stack was corrected in screenshot testing. |
| 5120 × 1440 (32:9) | Checked against player recordings of Château inventory, stash, matchmaking, Jacques Bridge spawn, loot and extraction. Hardware performance still needs field testing. |
| 3840 × 2160, 21:9 and 3840 × 1080 | Simulated layouts. Please report any misplaced panels. |
| GPU-stretched 4:3 or 5:4 | Experimental. Scaling in the driver can change what Windows captures. Native 4:3 checks do not establish compatibility with every stretched setup. |

Use **English**, **borderless fullscreen**, **default UI scale** and the **primary display**. If detection fails, include both the game and desktop resolutions, GPU scaling mode and the screen where it happened. A short full-resolution recording with private details hidden is especially useful. For stutters, include the approximate time and the relevant section of `%LOCALAPPDATA%\\HungerLootTracker\\Logs\\Overlay-performance.txt`. It measures Buddy scan time, not game FPS.

These are checks across development builds. A tested resolution can still miss a stack. If you see a mismatch, [report it](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your resolution, display mode and a cropped screenshot with personal details removed.

At 2304 × 1440 the Sarlat Farm loading title can be missed. The tracker checks the countdown and spawn separately.

## Check your download

RC190 is unsigned. Run this in PowerShell from your download folder and compare all 64 characters with the ZIP entry in **SHA256SUMS.txt** from the same release.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.190-win-x64.zip
```

If they differ, stop. A matching hash checks integrity. It cannot verify the publisher independently. Keep Windows security protections enabled.

## What the tracker can see

- With **Match alerts** enabled, Buddy checks the HUNGER window in the background after a confirmed queue. It can keep checking for up to three minutes after a match alert to recognize the map and spawn. Disable **Settings → Raids → Match alerts** to stop background capture.

- Automatic scans sample the primary display, including full frames with DXGI, when a matching HUNGER window is in front. A manual scan can read the entire primary screen. Overlapping windows can appear in captures.
- The tracker checks the foreground process name, cursor position, mouse buttons and shortcut keys. It uses standard Windows overlay windows. It does not inject code into the game, read game memory or automate gameplay.
- Settings, stash history, run logs, reports and optional diagnostic crops are stored in `%LOCALAPPDATA%\HungerLootTracker`. The tracker can also save recent scan panels on repeated failures or Ctrl + F10. Image capture for diagnostics is off by default. Sharing copies a PNG to the clipboard. The app has no built-in telemetry or uploader.
- GitHub update checks are optional. Market sync is enabled by default. It fetches listings without sending your inventory. Discord, Ko-fi and Companion links open on request.
- Review [security, privacy and removal](SECURITY.md) before sharing logs. This is an independent fan project. Game compatibility and anti-cheat approval are unverified. Check the current game rules before using an overlay.

## Build from source

On Windows x64 with the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed, extract the matching source archive and run from its root.

```powershell
.\work\Source\build.cmd
```

[Build](work/Source/build.cmd) without the game or Companion credentials. The first build may restore SDK components. Find the EXE in `work\Source`.

[Contributing and tests](CONTRIBUTING.md) · [Release procedure](docs/RELEASING.md) · [Security contact](SECURITY.md)

## License and credits

Base item prices come from [MetaForge](https://metaforge.app/hunger/database/all). Crafting and skin data come from [HUNGER Companion](https://hunger-companion.com/).

Copyright © 2026 Wigbolt. The original tracker code is licensed under [GNU GPL version 3 only](LICENSE), without warranty. Game artwork, data, fonts and other external material have separate terms. See [Third-party notices](THIRD_PARTY_NOTICES.md). HUNGER is a game by [GOOD FUN CORPORATION](https://playhunger.com/). This project is independent and unofficial.
