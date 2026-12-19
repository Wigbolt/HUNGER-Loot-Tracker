# HUNGER Buddy

**See what a stack is worth before you take it.** HUNGER Buddy reads the inventory on your screen, shows vendor and market prices, and tracks what you bring home. In the Château, compare bids and check whether a recipe is worth crafting.

Formerly HUNGER Loot Tracker · Windows x64 · [How it works](#inside-the-overlay) · [Benchmarks](#performance) · [Privacy](#what-the-tracker-can-see)

## [⬇ Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.181/LootTracker-1.0.0-rc.181-win-x64.zip)

[SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.181/SHA256SUMS.txt) · [Installation](#your-first-raid) · [RC181 release notes](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/tag/v1.0.0-rc.181)

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [☕ Support development on Ko-fi](https://ko-fi.com/wigbolt) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

## RC181 · From matchmaking to extraction

![Container loot with individual prices and a total](docs/loot-prices.png)

| While you play | What changed since RC163 |
| --- | --- |
| Alt+Tab during matchmaking | Buddy checks that it has returned to the right game window. Seeing a generic HUD in the background is no longer enough to start a raid. |
| Take one of four items | Once the fourth slot is confirmed empty, moving the mouse across its border keeps the total visible instead of restarting the 3/4 counter. A real search icon still counts. |
| Hover a Missive and switch panels | A verified document title can follow the same inventory slot when the match is unique. |
| Compare crafting materials | Recently drawn recipe previews can be reused as you move between items. Price labels wait for the tooltip border before moving. |
| Close a container | Buddy checks for evidence of a pickup before adding it to your gains. An unreadable item can still leave the report incomplete. |

**Updating from RC163?** Finish your raid before choosing **Settings → Updates → Update & Restart**. Restarting mid-raid sets a new starting inventory. [Release notes and known limits](docs/RC181-release.md)

## Performance

**Returning to a crafting preview fell from 10.44 ms to 0.39 ms** in a four-slot hover test. Buddy keeps the six most recently used crafting surfaces per layer. The first visit still has to build the preview.

| Work measured | Earlier | Later | Change |
| --- | ---: | ---: | ---: |
| First hover, RC171 hotfix → RC172 | 23.82 ms | 23.69 ms | −0.6% |
| Return hover, same pair | 10.44 ms | 0.39 ms | −96.2% |
| Managed allocation on return, same pair | 13,400 B | 264 B | −98.0% |
| Switch material after preparation, RC172 → RC173 | 2.36 ms | 1.06 ms | −54.9% |
| First crafting draw after preparation, same pair | 109,536 B | 15,752 B | −85.6% |

Five alternating pairs of fresh processes per condition. These measurements isolate individual changes between development builds. The percentages use unrounded values.

### RC163 vs. RC181 on the same PC

| Median across eight rounds, ms | RC163 | RC179 | RC180 | RC181 |
| --- | ---: | ---: | ---: | ---: |
| First inventory calculation | 6.443 | 7.103 | 7.044 | 6.923 |
| Repeated calculation, P50 | 0.071 | 0.072 | 0.071 | 0.071 |
| Reopen inventory buttons, P95 | 1.564 | 1.615 | 1.520 | 1.533 |
| Recognize ten icons, P95 | 0.431 | 0.436 | 0.432 | 0.429 |
| Draw six price bars, P95 | 0.339 | 0.319 | 0.312 | 0.316 |

The first inventory calculation took **0.48 ms longer** than in RC163. It crossed the 5% review threshold in seven of eight paired rounds. Repeat calculations stayed near 0.07 ms. These are isolated operations on a Windows PC with an RTX 5080, so they cannot establish a change in game FPS or Radeon frame pacing.

**In a full 11-minute RC181 raid** on Sarlat Farm, 95% of 2,114 container scans finished within **8.17 ms**. Price processing took **1.90 ms** at the same percentile and is included in the scan. The first animated price box took **38.38 ms** to draw separately. That first draw remains a target for improvement.

[Benchmark details and reproduction](docs/RC181-performance.md) · [Earlier inventory and price work through RC163](docs/RELEASE-DRAFT.md#how-much-faster)

## Inside the overlay

Buddy uses Windows screen capture and draws its own windows. The refactor separates three questions that used to be harder to test independently.

| Question | How RC181 answers it |
| --- | --- |
| Which pixels belong to the game panel? | [Display geometry](work/Source/DisplayGeometry.cs) maps screen coordinates to panel regions. [Panel recognition](work/Source/PanelRecognition.cs) can test those samples independently of DXGI or the scaled capture path. On 32:9, the backpack can sit at the far left while loot stays centered. |
| What changed in the raid? | [Raid entry](work/Source/RaidEntry.cs) tracks queue and loading signals. [Focus handling](work/Source/FocusSession.cs) rejects stale sessions. [Stack rules](work/Source/QuantityRules.cs) and [valuation](work/Source/InventoryValuation.cs) calculate quantities and copper values independently of the overlay. |
| What should appear on screen? | [Reveal progress](work/Source/RevealProgress.cs) controls the counter without recording a pickup. [Overlay policy](work/Source/OverlayPolicy.cs) decides what to show. The [animated price layer](work/Source/PriceSlide.cs) uses DirectComposition and reuses a Direct3D device on its UI thread. |

For example, a gold border can hide the corner marks of an empty slot. Buddy remembers the confirmed empty position until the panel closes or scrolls. A temporary visual change can then leave the price display alone without inventing an item.

The Windows Forms launcher still coordinates these parts. Across the refactor, **Loot.cs shrank from 7,407 to 6,500 lines**. Some methods moved into partial classes. The important change for testing is that calculations, panel decisions and raid transitions can now run without opening the game.

[Compare RC163 with RC181](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.163...v1.0.0-rc.181) · [Display testing](#display-testing) · [Build from source](#build-from-source)

**Starting mid-raid?** With Auto raid start enabled, close Tab and leave the compass and health bar visible. When **In raid** appears, open Tab or a loot panel to set your starting inventory.

**Want a quieter HUD?** Choose **Overlay → Raid + panels** to hide the counter while walking around the Château and show it in raids or on inventory and loot screens.

## Trading Post

**1. Hover in your stash.** The green strip appears when a buyer offers more than the vendor. Here the highest bid for the *Ceramic Armour Plate* recipe is **15 gold**.

![Stash hover showing the 15 gold bid below the Ceramic Armour Plate tooltip and the F7 Offers shortcut](docs/trading-post-hover.png)

**2. Press F7 on the item.** Compare the orders and see what you would receive. This bid pays **13 gold, 92 silver and 70 copper more** than the vendor. Choose **View buyers on Companion** to check the listing and arrange a trade.

![RC139 Trading Post comparing a vendor value of 1 gold, 7 silver and 30 copper with the 15 gold bid](docs/trading-post-ceramic.png)

*RC139 previews using sample orders and a recorded stash screen. Prices can change.*

Press **F7** without hovering to browse all items, or open **Trading Post** in the launcher. When buyers want multiple units, move the slider to estimate proceeds across their bids.

**Market prices are available to everyone.** No account or API key is needed to browse. Data comes from [HUNGER Companion](https://hunger-companion.com/community/trade) and refreshes every five minutes. Disable **Settings → Trading Post → Market data** to stop automatic checks.

> **Already using Loot Tracker?** Finish your raid, then choose **Settings → Updates → Update & Restart**. RC181 keeps your saved reports and preferences. The ZIP and EXE still say `LootTracker` so older versions can install this update. Check the version below **Check for updates** in the sidebar.

## Your first raid

1. Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Choose **.NET Desktop Runtime → Windows → x64**.
2. Download the [Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.181/LootTracker-1.0.0-rc.181-win-x64.zip) and [SHA256SUMS.txt](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.181/SHA256SUMS.txt). [Check the download](#check-your-download), extract the ZIP into a writable folder and run the EXE as a standard user.
3. Set HUNGER to **English**, borderless fullscreen and default UI scale on your primary display. Complete the five setup tabs and click **Save settings**. You can reopen any section directly from **Settings**.
4. **Set your starting inventory before looting.** Open Tab after spawn and wait for the counter. Opening a loot panel first also works, though hidden gear may be estimated. Items already in your bag at the first scan count as starting gear.
5. Check Tab again after a bag swap or fast transfers. Before leaving, give Buddy one last look at your inventory and leave the XP screen visible briefly. If detection misses the ending, press **Ctrl + F11**.

## Plan a craft

Open **Recipe book** in the launcher or press **F6** in the Château. Search by recipe or ingredient, or pick one of nine professions to see recipes in level order. Hover over a material in the stash and press F6 to start with its uses.

![Recipe Book calculating material costs, output and estimated vendor profit for 15 Apple Pies](docs/recipe-139.png)

For example, set **Apple Pie** to **15 crafts**. The calculator shows 45 Fine Cinnamon, 60 Fresh Apples and 60 Flour. With the bundled vendor prices and one pie per craft, the output is worth **24 silver and 75 copper more** than the ingredients.

- Follow **View recipe** to craft an ingredient or **View uses** to find other recipes that need it.
- Click a star or right-click a recipe or material to save it. **My wishlist** keeps your targets. **Materials** combines the quantities you need across recipes.
- Enable **Settings → Crafting → Wishlist markers** to spot wanted materials while looting. You can switch off recipe hints and keep F6.

## The HUNGER Buddy interface

![HUNGER Buddy overview with extraction rate, loot by map and recent expeditions using sample data](docs/overview-139.png)

The sidebar puts **Recipe Book** and **Trading Post** inside the launcher. In game, **F6** and **F7** open the same tools over your stash. On **Overview**, select a map and scroll through **Recent expeditions** to find a report. You can revisit each setup choice in **Settings**.

## During an expedition

| When | What Buddy shows |
| --- | --- |
| Opening a chest | Prices beside revealed items and the value of the visible loot. Picking something up updates your haul separately. |
| Looting a player | Labels follow the scrolling grid. If the pointer covers a count, Buddy can reuse the last confirmed quantity while the visible icon still matches. |
| Inspecting your inventory | Stack value on hover. Hold **Alt** over a material for crafting hints. Leave shared icons highlighted until the English title appears. |
| Waiting after Alt+Tab | Wait for **Searching for a raid** before switching apps. With match alerts enabled, Buddy can detect your spawn even if you ignore **Match found**. A minimized game may stop sending frames. |

**Partial** means something could not be priced. **~** marks an estimate. A shared icon, unreadable count or quick transfer can leave a gap. Reinspect recipes and cosmetic schematics after restarting. Avoid switching builds mid-raid because a restart establishes a new starting inventory.

<details>
<summary>How Buddy handles player loot</summary>

A digit in a price label could look like a corner mark on an empty slot. [The scanner](work/Source/Loot.cs) now checks for the price label’s borders and visible texture on the item above it. This keeps stacks such as Leather Armour Plate visible without holding the old price after a pickup.

When the cursor hides a count, [ContainerMemory](work/Source/ContainerMemory.cs) checks the uncovered part of the icon. A match can keep the label visible for another 200 ms. The next clear count takes priority. After scrolling, a returning stack needs a fresh quantity reading. These checks affect displayed prices only. They cannot add a pickup to your haul.

[Player-loot regression tests](tests/ContainerChecks.cs)

</details>

<details>
<summary>Setup, match alerts and reports</summary>

![Five setup tabs with individual switches for raid tracking and alerts](docs/setup-139.png)

![Match alert with the option to return to HUNGER](docs/match-139.png)

![Example expedition report](docs/report.png)

The launcher uses sample expeditions. The example report comes from an earlier build.
</details>

## Shortcuts and preferences

| Key | Action |
| --- | --- |
| F6 | Open Recipe Book in the Château |
| F7 | Open Trading Post where available |
| Esc | Close the active Buddy panel |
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

RC181 is unsigned. Run this in PowerShell from your download folder and compare all 64 characters with the ZIP entry in **SHA256SUMS.txt** from the same release.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.181-win-x64.zip
```

If they differ, stop. A matching hash checks integrity. It cannot verify the publisher independently. Keep Windows security protections enabled.

## What the tracker can see

- With **Match alerts** enabled, Buddy checks the HUNGER window in the background after a confirmed queue. It can keep checking for up to three minutes after a match alert to recognize the map and spawn. Disable **Settings → Raids → Match alerts** to stop background capture.

- Automatic scans sample the primary display, including full frames with DXGI, when a matching HUNGER window is in front. A manual scan can read the entire primary screen. Overlapping windows can appear in captures.
- The tracker checks the foreground process name, cursor position, mouse buttons and shortcut keys. It uses standard Windows overlay windows. It does not inject code into the game, read game memory or automate gameplay.
- Settings, run logs, reports and optional diagnostic crops are stored in `%LOCALAPPDATA%\HungerLootTracker`. The tracker can also save recent scan panels on repeated failures or Ctrl + F10. Image capture for diagnostics is off by default. Sharing copies a PNG to the clipboard. The app has no built-in telemetry or uploader.
- GitHub update checks are optional. Market sync is enabled by default. It fetches listings without sending your inventory. Discord, Ko-fi and Companion links open on request.
- Review [security, privacy and removal](SECURITY.md) before sharing logs. This is an independent fan project. Game compatibility and anti-cheat approval are unverified. Check the current game rules before using an overlay.

## Build from source

On Windows x64 with the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed, extract the matching source archive and run from its root.

```powershell
.\work\Source\build.cmd
```

The project embeds local recipe and skin catalogs when available. It needs no Companion credentials. The build produces a versioned EXE in `work\Source`. The first build may restore SDK components. No game installation is needed to compile. See [build.cmd](work/Source/build.cmd), [recognition](work/Source/Batch.cs), [capture](work/Source/Duplication.cs) and [raid detection](work/Source/RaidCycle.cs).

[Contributing and tests](CONTRIBUTING.md) · [Release procedure](docs/RELEASING.md) · [Security contact](SECURITY.md)

## License and credits

Base item prices come from [MetaForge](https://metaforge.app/hunger/database/all). Crafting and skin data come from [HUNGER Companion](https://hunger-companion.com/).

Copyright © 2026 Wigbolt. The original tracker code is licensed under [GNU GPL version 3 only](LICENSE), without warranty. Game artwork, data, fonts and other external material have separate terms. See [Third-party notices](THIRD_PARTY_NOTICES.md). HUNGER is a game by [GOOD FUN CORPORATION](https://playhunger.com/). This project is independent and unofficial.
