# HUNGER Loot Tracker

**Free and open source for Windows x64.** Check a chest before you empty it, see what you can craft and track what you bring home. The overlay reads the English game interface on your PC. No account or API key needed.

[**Download RC100 for Windows x64**](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.100/LootTracker-1.0.0-rc.100-win-x64.zip) · [Checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.100/SHA256SUMS.txt) · [First raid](#your-first-raid) · [Release notes](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/tag/v1.0.0-rc.100) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

Requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and HUNGER’s English interface.

## Crafting recipes

Hover over a material to see its value and which recipes use it. Click a recipe to check the ingredients, quantities and required level. You can filter recipes by profession in **Settings → Quick setup**.

![Hovering over a material and opening several recipes while looting](docs/crafting.gif)

### What changed since RC84

| Where | What you can do |
| --- | --- |
| Containers | Check individual prices and the total while inspecting loot. Open a recipe to see ingredients, quantities and the required profession level. |
| Château | Hover over your inventory or a visible stash slot to check prices and crafting uses without starting a raid. Stash checks cover the hovered item only. |
| Player loot | Follow prices as you scroll. Pause briefly for the visible subtotal to settle. |
| Items that look alike | Leave the English tooltip open for a moment. The tracker can read the title locally to distinguish missives, recipe items and skin schematics. |

RC100 covers **186 materials, 158 recipes across 9 professions** and **89 skin schematics**. A big thanks to **Kamille** from [HUNGER Companion](https://hunger-companion.com/) for giving me API access and sharing inventory screenshots to help test item recognition.

When the tracker can match an inspected item to a new slot in your bag, it adds the item’s value to your total. Hovering alone adds nothing. If you picked up several similar items, inspect them again in your bag.

## Quick setup

**Upgrading from RC84?** Finish your raid, then use **Settings → Updates → Update & Restart**. The filename of your shortcut can stay the same. Check the installed version in Settings.

Both returning and new players complete Quick setup once before scanning starts. Closing it before saving exits the tracker. Your expedition history stays in place.

1. **Overlay** · Choose Always, Inventory + loot, Inventory only or Off.
2. **Crafting** · Pick the professions you care about or choose Prices only.
3. **Alerts** · Play a sample, choose Sound on or Silent, then select **Save settings**.

![Quick setup showing the overlay modes, all nine professions, prices only and the match alert preview](docs/quick-setup.gif)

Reopen **Settings → Quick setup** at any time. Silent mode leaves visual alerts available. Change the pop-up separately under **Settings → Match alerts after Alt+Tab**.

## Your first raid

1. Install the [**.NET 10 Desktop Runtime for Windows x64**](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Choose **.NET Desktop Runtime → Windows → x64**. If you’re still on RC61, install it before updating.
2. Download the **win-x64.zip** under Assets, [verify it](#check-your-download) and extract it to a writable folder. Run the included EXE as a standard user.
3. Use HUNGER in English on your primary display with borderless fullscreen and default UI scale. Keep automatic scanning enabled. Wait for **Searching for a raid** before switching apps.
4. **Open Tab after spawning, before looting.** Move the cursor off your items and wait for the coin counter. The first stable scan records your starting gear. If the tracker missed your spawn, choose **New run** first.
5. Check Tab again after a fast pickup or bag swap. Leave the XP screen visible briefly so the tracker can save the result. Press **Ctrl + F11** if it missed the ending.

| Action | Where |
| --- | --- |
| Toggle the overlay | Ctrl + F9 |
| Change fonts, size or placement | Settings → Customize HUD |
| Mark a recognition issue locally | Ctrl + F10 |
| End a raid or reopen its report | Ctrl + F11 |
| Review or delete saved runs | All expeditions |

## While you play

**Waiting for a match?** Once the tracker sees the queue, you can switch apps. Click **Return to HUNGER** when the launch alert appears. If the queue disappears and the Château stays visible, you may get a reminder to check the search.

![Match found notification with a Return to HUNGER button](docs/match-found.png)

Match alerts use Windows Graphics Capture to check the game window locally after a confirmed queue. They require automatic scanning and Auto raid start. A minimized game may stop sending frames. Return before spawn for automatic tracking.

**Watch your haul change.** The counter combines gains over your starting inventory with loose coins. Confirmed losses appear in soft red. Moving an item between tracked slots should leave the total unchanged.

![Example counter crossing one gold after a coin pickup and an Opium Pipe](docs/gains.gif)

**Review your runs.** Click an expedition for its report. Compare extraction rates, map results and personal records, or copy a session recap to share. A death report shows the last observed value before you fell.

![Dashboard with sample expeditions, map illustrations and loot chart](docs/launcher.png)

<details>
<summary>Player loot, HUD editor and sample reports</summary>

![Visible player loot with individual prices and a subtotal for complete rows](docs/player-loot.png)

![HUD editor with presets and live preview](docs/customize.png)

![Example session card](docs/session.png)

![Sample expedition report with the top finds](docs/report.png)

Some examples come from earlier builds. The dashboard and gain animation use sample data.

</details>

## How to read an estimate

Prices use bundled sell values and can become outdated. A chest shows potential loot. A scrolling body shows a subtotal for fully visible rows. Your own counter tracks matching items across bags, the lockbox, sling, equipment and toolbelt.

Hover over a warning in the dashboard for the reason. Covered icons, unreadable quantities, missing English text recognition and fast transfers can leave items out of the total. An epic key marked **~** uses an estimated price. Remaining uses do not count as extra keys.

**Skin recognition is experimental.** The tracker recognized 36 shared skin icons in inventory and stash screenshots. All 89 English titles passed simulated tests at 2560 × 1440 and 2304 × 1440. The latter used scaled images. Live skin tooltips still need testing.

[Full guide and troubleshooting](work/Source/README.md) · [Release history](work/Source/RELEASE_NOTES.md)

## Display testing

| Setup | Testing so far |
| --- | --- |
| 2560 × 1440 | Reference layout |
| 1920 × 1080 | In-game checks of stack prices and totals |
| 2304 × 1440, 1920 × 1200, 1680 × 1050, 1920 × 1440 | Experimental 16:10 and 4:3 layouts checked in game |
| 1600 × 900 and smaller | Small digits and thin icons can be missed. A recorded 1600 × 900 stack was corrected in screenshot testing. |
| 3840 × 2160, 21:9 and 32:9 | Simulated layouts only. Ultrawide assumes a centered 16:9 interface. |

These are checks across development builds. A tested resolution can still miss a stack. If you see a mismatch, [report it](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your resolution, display mode and a cropped screenshot with personal details removed.

At 2304 × 1440 the Sarlat Farm loading title can be missed. The tracker checks the countdown and spawn separately.

<details>
<summary>Earlier performance measurements (RC61 and RC62)</summary>

We replayed the same **1,144 inventory panels** five times per configuration on one Windows machine. The table compares RC61 with the RC62 development build that introduced the background reader used in RC66. These are replay measurements. They exclude live capture and HUD drawing, and cannot predict your in-game FPS.

| Measurement | RC61 | New background reader |
| --- | ---: | ---: |
| Median processing time per panel | 13.263 ms | 0.705 ms |
| 95th percentile per panel | 16.313 ms | 1.403 ms |
| Time for all panels, including report rows | 13.80 s | 0.887 s |
| Peak working set | 110 MiB | 145 MiB |

Median panel time fell by about **95%**. Peak memory rose by **35 MiB**. The compared replay rows agreed after excluding timing. RC66’s separate recognition checks matched all **9,896,250 scores** for each of three calculation paths. Matching the reference still allows both versions to miss the same covered icon.

</details>

## Check your download

This candidate is **unsigned**. Download only from the [Wigbolt release page](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases). For RC100, run this in PowerShell from the download folder. For an earlier release, substitute the filename on that release.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.100-win-x64.zip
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

The project embeds local recipe and skin catalogs when available. It needs no Companion credentials. The build produces a versioned EXE in `work\Source`. The first build may restore SDK components. No game installation is needed to compile. See [build.cmd](work/Source/build.cmd), [recognition](work/Source/Batch.cs), [capture](work/Source/Duplication.cs) and [raid detection](work/Source/RaidCycle.cs).

[Contributing and tests](CONTRIBUTING.md) · [Release procedure](docs/RELEASING.md) · [Security contact](SECURITY.md)

## License and credits

Base item prices come from [MetaForge](https://metaforge.app/hunger/database/all). Crafting and skin data come from [HUNGER Companion](https://hunger-companion.com/).

Copyright © 2026 Wigbolt. The original tracker code is licensed under [GNU GPL version 3 only](LICENSE), without warranty. Game artwork, data, fonts and other external material have separate terms. See [Third-party notices](THIRD_PARTY_NOTICES.md). HUNGER is a game by [GOOD FUN CORPORATION](https://playhunger.com/). This project is independent and unofficial.
