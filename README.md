# HUNGER Loot Tracker

**A Windows overlay for tracking what you bring home from a raid.** Built by [Wigbolt](https://github.com/Wigbolt).

See estimated prices while looting, follow the value of your inventory in gold, silver and copper, and save a shareable expedition report. Loot tracking runs locally and works offline.

**Source preview (RC47).** The launcher checks GitHub for newer Windows releases on startup. Turn this off in **Settings → Updates** or [disable it before first launch](SECURITY.md#local-files-and-removal). Starting with RC47, **Update & Restart** downloads and verifies a newer release on request, then replaces the EXE and restarts. Earlier versions need a manual upgrade.

**[Download for Windows x64](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases)** · [Quick start](#your-first-raid) · [Verify the download](#check-your-download) · [Build from source](#build-from-source) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

> **Release candidate · 1.0.0-rc.43**
> [Download the RC43 Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.43/LootTracker-1.0.0-rc.43-win-x64.zip) · [SHA256SUMS.txt](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.43/SHA256SUMS.txt) · [Release notes](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/tag/v1.0.0-rc.43)
>
> Close the old tracker first. Extract the Windows ZIP into a fresh folder. Your settings and history stay in your Windows profile.

## What's new since RC31

- **Automatic scaling** for more screen shapes, including 16:10 and 4:3 stretched. See [display testing](#display-testing) for the limits.
- **Less clutter.** Show the counter only while you check your inventory or loot. The overlay hides when you switch away from HUNGER.
- **Easier price checks.** Each stack has a full-width price frame. Reveal progress clears when all slots are visible. Hover and two-digit quantity checks have been improved.
- **More HUD controls.** Adjust coin size, spacing, opacity, text, gain duration and item names in a live preview.

## In the game

**Check the loot before you take it.** This chest holds an Iron Jug worth 4 copper and Tavern Wine worth 18 copper. The total is **22 copper**.

![Chest with two framed stack prices and a single-line total of 22 copper](docs/container.png)

**Already picked it up?** Hover over an inventory item. The small panel above the highlighted Machinist Tongs shows **17 silver and 69 copper** while the game tooltip stays open.

![Machinist Tongs with the tracker’s coin label directly above the highlighted slot](docs/hover.png)

**Watch the counter cross one gold.** Pick up 50 copper and an Opium Pipe worth 7 silver and 36 copper. Each gain appears on its own line.

![Animated tracker rising from 92 silver 25 copper to 1 gold 11 copper](docs/gains.gif)

**Scroll through player loot.** Prices sit on the items so you can follow each row. Here the subtotal covers 21 items in four complete rows. The cut-off row counts once it comes fully into view.

![Scrollable player loot with individual prices and a visible subtotal of 59 silver 57 copper](docs/player-loot.png)

*Container examples use RC42 over gameplay captures. The inventory hover and gain examples are from an earlier build. The animation, launcher history and report use example data.*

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
2. **Verify and extract the ZIP.** Run `LootTracker-1.0.0-rc.43.exe` as a standard user. No installer is needed. Leave automatic scanning enabled and minimize the launcher.
3. **Open Tab before picking anything up.** Move the cursor off your items and wait for **Tracking active**. The first inventory becomes your starting point.
4. **Loot normally.** Hover over a recognized inventory item to see its stack value. The counter combines net item gains and loose coins. Open Tab again after a bag swap or a fast pickup to reconcile the total.
5. **Save your run.** Before returning to the hub, check Tab once more. Choose **End raid → Extracted** or **Died**. Use **Copy to share** to copy the report, then **New run** before the next expedition.

| While playing | What to use |
| --- | --- |
| Move the counter or toggle its frame | Open Tab, then drag the arrows or click the eye |
| Change fonts, size and placement | Customize HUD in the launcher |
| Hide or restore the overlay | In Tab click **Hide** or **Show overlay**, or press Ctrl + F9 |
| End a raid or reopen the report | Ctrl + F11 |
| Close the report | X or Escape. Escape may also reach the game |
| Review or delete saved runs | History in the launcher |

### Choose when the HUD appears

In **Customize HUD**, choose **Always** for the in-game counter, **Inventory + loot** for Tab and containers, or **Inventory only** for Tab alone. Inventory only also hides container prices. Automatic inventory tracking continues while hidden.

![Customize HUD with visibility, coin and gain settings and live preview](docs/customize.png)

<details>
<summary>Preview the launcher and expedition history</summary>

![HUNGER Loot Tracker by Wigbolt showing example extraction stats, recent expeditions and HUD settings](docs/launcher.png)

</details>

### Share your expedition

![Example expedition report with loot value, top finds and run breakdown](docs/report.png)

## How to read an estimate

Prices come from a bundled snapshot and can become outdated. A container shows potential loot. A scrollable body shows a subtotal for fully visible rows. Your personal counter includes matching items across bags, the lockbox, sling, equipment and toolbelt. Moving an item between recognized slots should leave the total unchanged.

A gold warning icon marks uncertainty. Hover for details. Shared icons, unreadable quantities, covered slots and rapidly closing containers can affect the result. Unrecognized items can be missing from the total. The tracker records the outcome you choose manually.

**RC43 recognition fix.** A second icon check restores the missing Club price in a 2304 × 1440 chest capture. If the checks disagree, the tracker can still leave the price blank.

[Full guide and troubleshooting](work/Source/README.md) · [Release notes](work/Source/RELEASE_NOTES.md)

## Check your download

This candidate is **unsigned**. Download only from the [Wigbolt release page](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases). From the folder containing the download, run this in PowerShell.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.43-win-x64.zip
```

Compare all 64 characters with the ZIP entry in **SHA256SUMS.txt** on the same release. Stop if they differ. You can also verify the extracted EXE against its own entry. A matching hash checks file integrity. It cannot prove the identity of the publisher or that an app is safe. Keep Windows security protections enabled.

## What the tracker can see

- Automatic scans read regions of the primary display when a matching HUNGER window is in front. A manual scan can read the entire primary screen. Overlapping windows can appear in captures.
- The tracker checks the foreground process name, cursor position, mouse buttons and shortcut keys. It uses standard Windows overlay windows. It does not inject code into the game, read game memory or automate gameplay.
- Settings, run logs, reports and optional diagnostic crops are stored in `%LOCALAPPDATA%\HungerLootTracker`. RC45 can also save recent scan panels on repeated failures or Ctrl + F10. Image capture for diagnostics is off by default. Sharing copies a PNG to the clipboard. The app has no built-in telemetry or uploader.
- Review [security, privacy and removal](SECURITY.md) before sharing logs. This is an independent fan project. Game compatibility and anti-cheat approval are unverified. Check the current game rules before using an overlay.

## Build from source

On Windows with the x64 .NET Framework 4 compiler installed, extract the matching source archive and run from its root.

```powershell
.\work\Source\build.cmd
```

The build produces a versioned EXE in `work\Source`. No package restore or game installation is needed to compile. All compiler flags and embedded resources are listed in [build.cmd](work/Source/build.cmd). See [Loot.cs](work/Source/Loot.cs), [Updates.cs](work/Source/Updates.cs), [Installer.cs](work/Source/Installer.cs) and [Diagnostics.cs](work/Source/Diagnostics.cs). The legacy compiler can produce different hashes on independent builds.

[Contributing and tests](CONTRIBUTING.md) · [Release procedure](docs/RELEASING.md) · [Security contact](SECURITY.md)

## License and credits

Copyright © 2026 Wigbolt. The original tracker code is licensed under [GNU GPL version 3 only](LICENSE), without warranty. Game artwork, data, fonts and other external material have separate terms. See [Third-party notices](THIRD_PARTY_NOTICES.md). HUNGER is a game by [GOOD FUN CORPORATION](https://playhunger.com/). This project is independent and unofficial.
