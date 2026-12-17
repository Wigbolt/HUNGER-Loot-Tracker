# HUNGER Loot Tracker

See what a chest is worth before you take it, check prices in your inventory and share a report after each expedition. This Windows overlay by [Wigbolt](https://github.com/Wigbolt) reads the visible game interface locally. Loot tracking works offline.

**[Download RC84 for Windows x64](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.84/LootTracker-1.0.0-rc.84-win-x64.zip)** · [Checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.84/SHA256SUMS.txt) · [Release notes](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/tag/v1.0.0-rc.84) · [Quick start](#your-first-raid) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

> [!IMPORTANT]
> **Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC84 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61, RC66, RC70 or RC76, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC76

- **Spawn reminder.** When the tracker confirms your spawn with the HUD visible, a gold dot pulses twice and a short sound plays once. Open your inventory before looting. The coin counter appears as soon as the first stable scan sets your starting gear.
- **Earlier match alerts.** After a confirmed queue, the tracker can recognize the launch countdown while HUNGER is in the background. Match alerts use the same short sound as the spawn reminder.
- **More display layouts.** Automatic raid detection now runs on selected 16:10, 4:3 and ultrawide resolutions. The tracker checks where the game places the queue banner, map title, death screen and extraction details. Layouts outside 16:9 remain experimental.
- **Replay testing.** The scene tests report results for native recordings and simulated layouts separately.

**Known limitation.** At 2304 × 1440 the tracker can miss the Sarlat Farm loading title. The countdown and spawn are checked independently. If you miss the spawn, choose **New run** before looting. Some death causes may be absent from reports.

## RC76 highlights

- **Match alerts after Alt+Tab.** Wait for **Searching for a raid** before switching apps. The tracker alerts you when it sees **Launching Expedition**, a loading title or a recognized spawn. Click **Return to HUNGER** to switch back, or use × to dismiss the alert. If Windows blocks the switch, use Alt+Tab.
- **Search stopped.** If the queue banner disappears and the Château remains visible for several seconds, the tracker prompts you to check the queue. If it cannot verify the window after about five minutes, you may get a neutral reminder.
- **Smoother player looting.** Prices follow matching items as the grid scrolls. A short-lived memory helps confirmed labels return after an interrupted read. Closing the container clears it. Fast scrolling can still hide some prices.
- **Bag swaps.** The tracker can confirm a larger inventory from the capacity badges even when one bag is unidentified. Other loot can keep updating while the bag itself remains unpriced.
- **Price feedback.** Verified losses from drops or consumption appear in soft red. Improved recognition for Club and Longboy reduces flicker when the overlay covers part of the icon.

**Background capture.** Match alerts are on by default with automatic scanning and Auto raid start. After a confirmed queue, Windows Graphics Capture checks the game window locally while you are away. These frames are neither saved nor uploaded. Disable **Settings → Match alerts after Alt+Tab** to opt out. Minimized games may stop sending frames. Return before spawn for automatic raid tracking. Use the English interface at default scale.

![Match found notification with a Return to HUNGER button](docs/match-found.png)

## Earlier improvements in RC70

- **Resizable dashboard.** Filter recent expeditions by outcome, open a report by clicking its row and hover over an estimated value for the reason. Illustrated map thumbnails distinguish Sarlat Farm, Jacques Bridge and Sombre Forest.
- **Session recaps.** Browse earlier sessions and copy or save a PNG to share. A new session starts at local midnight or after a break of more than 90 minutes.
- **Personal records.** Compare results by map and party size, check your fastest extraction and longest streak, and review the loot chart. The chart shows the last observed value. Average earnings per raid count deaths as zero.
- **HUD editor.** Open Settings → Customize HUD, try Compact, Classic or Large, and preview changes to text, coins, opacity, spacing and gain notifications. Choose Save HUD to apply them.
- **Overlay controls.** Use the launcher’s Overlay menu to choose Always, Inventory only, Inventory + loot or Off. Your choice persists across restarts. Gold, silver and copper icons show amounts throughout the dashboard.
- **Status transitions.** When a status changes, the next line slides up over 410 ms. The timer stops after the transition. Coin changes alone do not trigger it.
- **Update prompt.** Starting with RC70, startup checks can show Release notes, Update & Restart and Close when a newer build is available. The prompt waits for the launcher to have focus. Installing an update still requires a click.
- **Diagnostics.** With issue screenshots enabled, the tracker creates a local replay index alongside saved crops for offline recognition tests.

**Known limitation.** An occupied sling slot can remain unidentified. Its value may be missing from an estimated total. Open the full inventory briefly with the cursor away from the items to give the tracker another reading.

![RC70 dashboard with sample expeditions, map illustrations and loot chart](docs/launcher.png)

## In the game

**Hover over an epic key.** The Undercroft Key has two uses left. It still counts as one key. Several epic keys share the same icon, so the tracker shows their average value with a **~** when it cannot tell them apart.

![Undercroft Key with two uses left and an estimated price of 82 silver and 33 copper above the slot](docs/epic-key.png)

**Spot the Gold Coin.** The coin contributes its face value. The two Wooden Forks add 22 copper. The total below the slots shows what you could take, while your personal counter tracks what you actually pick up.

![Gold Coin and two Wooden Forks with a combined value of one gold and 22 copper](docs/gold-coin.png)

*Both examples use RC66’s price display rendered over earlier gameplay recordings. The Gold Coin example was rescanned with RC66.*

## Earlier improvements in RC66

- **Automatic raid start** now recognizes the spawn titles for Jacques Bridge and Sombre Forest alongside Sarlat Farm. On supported screens the tracker can follow matchmaking, wait for a confirmed spawn and then use the first stable inventory as your starting gear.
- **Automatic raid end** saves a recognized extraction or death without the old Yes/No prompt. After a death the tracker leaves the cause card visible and waits for the XP screen before opening the report. If you skip that screen, reopen the saved report with **Ctrl + F11**.
- **Château hover prices** let you check gear and stacks while waiting for spawn or after a saved run. The tracker reads the slot under your cursor separately, so checking a price leaves the raid total and history alone. A brief hold covers an unreadable quantity only while the same highlighted item stays in place.
- **Inventory transfers** now handle wide lockbox slots and stacked armour plates moved from the toolbelt more reliably. An item moved between tracked slots should keep its value and count once.
- **Expedition reports** can identify Shambler alongside Brute and Waif. The tracker checks for the game’s duration and party information on the XP screen. Short minute digits are easier to distinguish. Unknown causes stay blank.
- **Faster scanning** uses .NET 10, parallel CPU vector operations, reusable pixel buffers and a background inventory reader. Scanner warm-up, adaptive timing and DXGI capture are enabled by default. Windows screen copying remains available as a fallback.
- **Updates after RC66** check that the staged executable can start before replacing the running copy. Recovery after a failed restart has also been improved.

Use the English interface at default scale and keep the game focused for automatic raid start and end detection. Château prices are experimental on the standard inventory layouts. Vendor screens and custom layouts are unverified.

## Performance measured on recorded gameplay

We replayed the same **1,144 inventory panels** five times per configuration on one Windows machine. The table compares RC61 with the RC62 development build that introduced the background reader used in RC66. These are replay measurements. They exclude live capture and HUD drawing, and cannot predict your in-game FPS.

| Measurement | RC61 | New background reader |
| --- | ---: | ---: |
| Median processing time per panel | 13.263 ms | 0.705 ms |
| 95th percentile per panel | 16.313 ms | 1.403 ms |
| Time for all panels, including report rows | 13.80 s | 0.887 s |
| Peak working set | 110 MiB | 145 MiB |

Median panel time fell by about **95%**. Peak memory rose by **35 MiB**. The compared replay rows agreed after excluding timing. RC66’s separate recognition checks matched all **9,896,250 scores** for each of three calculation paths. Matching the reference still allows both versions to miss the same covered icon.

<details>
<summary>More examples of the overlay</summary>

**Compare a whole container.** The four slots in this Oak Barrel are worth 42, 45, 15 and 38 copper. Together they add up to **1 silver and 40 copper**.

![Oak Barrel with four individual price bars and a total of one silver and forty copper](docs/loot-prices.png)

**Check a stack.** The bar above the slot shows the combined value of all 20 Woodchips.

![Highlighted Woodchips with a 40 copper stack price](docs/hover-stack.png)

**Check the loot before you take it.** This chest holds an Iron Jug worth 4 copper and Tavern Wine worth 18 copper. The total is **22 copper**.

![Chest with two framed stack prices and a single-line total of 22 copper](docs/container.png)

**Already picked it up?** Hover over an inventory item. The small panel above the highlighted Machinist Tongs shows **17 silver and 69 copper** while the game tooltip stays open.

![Machinist Tongs with the tracker’s coin label directly above the highlighted slot](docs/hover.png)

**Watch the counter cross one gold.** Pick up 50 copper and an Opium Pipe worth 7 silver and 36 copper. Each gain appears on its own line.

![Animated tracker rising from 92 silver 25 copper to 1 gold 11 copper](docs/gains.gif)

**Scroll through player loot.** Prices sit on the items so you can follow each row. Here the subtotal covers 21 items in four complete rows. The cut-off row counts once it comes fully into view.

![Scrollable player loot with individual prices and a visible subtotal of 59 silver 57 copper](docs/player-loot.png)

*These examples come from earlier builds. The animation and launcher history use example data.*

</details>

## Display testing

| Setup | Testing so far |
| --- | --- |
| 2560 × 1440 | Reference layout |
| 1920 × 1080 | In-game checks of stack prices and totals |
| 2304 × 1440, 1920 × 1200, 1680 × 1050, 1920 × 1440 | Experimental 16:10 and 4:3 layouts checked in game |
| 1600 × 900 and smaller | Small digits and thin icons can be missed. A recorded 1600 × 900 stack was corrected in screenshot testing. |
| 3840 × 2160, 21:9 and 32:9 | Simulated layouts only. Ultrawide assumes a centered 16:9 interface. |

These are checks across development builds. A tested resolution can still miss a stack. If you see a mismatch, [report it](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your resolution, display mode and a cropped screenshot with personal details removed.

## Your first raid

1. **Check your display.** Use Windows x64, HUNGER in English, borderless fullscreen, default game UI scale and your primary monitor.
2. **Verify and extract the ZIP.** Run `LootTracker-1.0.0-rc.84.exe` as a standard user. Install the desktop runtime first. Leave automatic scanning enabled and minimize the launcher.
3. **Open Tab after spawning, before picking anything up.** Move the cursor off your items and wait for the coin counter. The first inventory becomes your starting point.
4. **Loot normally.** Hover over a recognized inventory item to see its stack value. The counter combines net item gains and loose coins. Open Tab again after a bag swap or a fast pickup to reconcile the total.
5. **Leave the XP screen visible briefly.** With Auto raid end enabled, the tracker saves a recognized result. Use **Ctrl + F11** for a missed ending or to reopen a saved report. Choose **Copy to share** to copy the report image.

| While playing | What to use |
| --- | --- |
| Move the counter or toggle its frame | Open Tab, then drag the arrows or click the eye |
| Change fonts, size and placement | Settings → Customize HUD |
| Hide or restore the overlay | In Tab click **Hide** or **Show overlay**, or press Ctrl + F9 |
| End a raid or reopen the report | Ctrl + F11 |
| Close the report | X or Escape. Escape may also reach the game |
| Review or delete saved runs | All expeditions in the launcher |

### Choose when the HUD appears

Use **Overlay** on the dashboard for **Always**, **Inventory + loot**, **Inventory only** or **Off**. Inventory only also hides container prices. Ctrl + F9 toggles visibility. Automatic inventory tracking continues while hidden.

![HUD editor with presets, coin controls and live preview](docs/customize.png)

<details>
<summary>Example session card</summary>

![Sample session recap with four expeditions and three extractions](docs/session.png)

</details>

### Share your expedition

**Copy to share** puts the report image on your clipboard. An extraction shows what you brought home. A death report shows the last observed value before you fell.

![Example expedition report with loot value, top finds and run breakdown](docs/report.png)

This solo run on Jacques Bridge ended after one minute. The warning icon flags an uncertain reading in the recorded build.

![Fallen report for Jacques Bridge showing Waif as the cause of death and one silver and four copper in finds](docs/raid-result.png)

## How to read an estimate

Prices come from a bundled snapshot and can become outdated. A container shows potential loot. A scrollable body shows a subtotal for fully visible rows. Your personal counter includes matching items across bags, the lockbox, sling, equipment and toolbelt. Moving an item between recognized slots should leave the total unchanged.

A gold warning icon marks uncertainty. Hover for details. Shared icons, unreadable quantities, covered slots and rapidly closing containers can affect the result. Unrecognized items can be missing from the total. Check the saved outcome in **All expeditions**.

**Settings → Auto raid start** and **Auto raid end** can be switched independently. Keep automatic scanning on and the overlay visible for end detection.

[Full guide and troubleshooting](work/Source/README.md) · [Release notes](work/Source/RELEASE_NOTES.md)

## Check your download

This candidate is **unsigned**. Download only from the [Wigbolt release page](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases). From the folder containing the download, run this in PowerShell.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.84-win-x64.zip
```

Compare all 64 characters with the ZIP entry in **SHA256SUMS.txt** on the same release. Stop if they differ. You can also verify the extracted EXE against its own entry. A matching hash checks file integrity. It cannot prove the identity of the publisher or that an app is safe. Keep Windows security protections enabled.

## What the tracker can see

- Automatic scans sample the primary display, including full frames with DXGI, when a matching HUNGER window is in front. A manual scan can read the entire primary screen. Overlapping windows can appear in captures.
- The tracker checks the foreground process name, cursor position, mouse buttons and shortcut keys. It uses standard Windows overlay windows. It does not inject code into the game, read game memory or automate gameplay.
- Settings, run logs, reports and optional diagnostic crops are stored in `%LOCALAPPDATA%\HungerLootTracker`. The tracker can also save recent scan panels on repeated failures or Ctrl + F10. Image capture for diagnostics is off by default. Sharing copies a PNG to the clipboard. The app has no built-in telemetry or uploader.
- Review [security, privacy and removal](SECURITY.md) before sharing logs. This is an independent fan project. Game compatibility and anti-cheat approval are unverified. Check the current game rules before using an overlay.

## Build from source

On Windows x64 with the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed, extract the matching source archive and run from its root.

```powershell
.\work\Source\build.cmd
```

The build produces a versioned EXE in `work\Source`. The first build may restore SDK components. No game installation is needed to compile. See [build.cmd](work/Source/build.cmd), [recognition](work/Source/Batch.cs), [capture](work/Source/Duplication.cs) and [raid detection](work/Source/RaidCycle.cs).

[Contributing and tests](CONTRIBUTING.md) · [Release procedure](docs/RELEASING.md) · [Security contact](SECURITY.md)

## License and credits

Copyright © 2026 Wigbolt. The original tracker code is licensed under [GNU GPL version 3 only](LICENSE), without warranty. Game artwork, data, fonts and other external material have separate terms. See [Third-party notices](THIRD_PARTY_NOTICES.md). HUNGER is a game by [GOOD FUN CORPORATION](https://playhunger.com/). This project is independent and unofficial.
