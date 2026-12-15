# HUNGER Loot Tracker

**A Windows overlay for tracking what you bring home from a raid.** Built by [Wigbolt](https://github.com/Wigbolt).

See estimated prices while looting, follow the value of your inventory in gold, silver and copper, and save a shareable expedition report. The tracker runs locally, without an account or a connection to a tracking service.

**[Download for Windows x64](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases)** · [Quick start](#your-first-raid) · [Verify the download](#check-your-download) · [Build from source](#build-from-source) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose)

> **Release candidate · 1.0.0-rc.30**
> Open **Releases**, choose the matching pre-release and expand **Assets**. Download `LootTracker-1.0.0-rc.30-win-x64.zip` and `SHA256SUMS.txt`. If no release is listed, a public build is not available yet. The automatically generated source archives are for developers.

## In the game

**Check the loot before you take it.** Each price sits under its stack. The three items on this Drooler add up to **3 silver and 75 copper**.

![Drooler with stack prices of 88 copper, 1 silver, and 1 silver 87 copper above the total](docs/container.png)

**Already picked it up?** Hover over an inventory item. The small panel above the highlighted Machinist Tongs shows **17 silver and 69 copper** while the game tooltip stays open.

![Machinist Tongs with the tracker’s coin label directly above the highlighted slot](docs/hover.png)

**Watch the counter cross one gold.** Pick up 50 copper and an Opium Pipe worth 7 silver and 36 copper. Each gain appears on its own line.

![Animated tracker rising from 92 silver 25 copper to 1 gold 11 copper](docs/gains.gif)

**Scroll through player loot.** Prices sit on the items so you can follow each row. Here the subtotal covers 21 items in four complete rows. The cut-off row counts once it comes fully into view.

![Scrollable player loot with individual prices and a visible subtotal of 59 silver 57 copper](docs/player-loot.png)

*RC30 overlays rendered on gameplay screenshots. The animation, launcher history and report use example data.*

## Your first raid

1. **Check your display.** Use Windows x64, HUNGER in English, borderless fullscreen, default game UI scale and your primary monitor. 2560 × 1440 is the reference resolution. 1920 × 1080 and 3840 × 2160 are experimental.
2. **Verify and extract the ZIP.** Run `LootTracker-1.0.0-rc.30.exe` as a standard user. No installer is needed. Leave automatic scanning enabled and minimize the launcher.
3. **Open Tab before picking anything up.** Move the cursor off your items and wait for **Tracking active**. The first inventory becomes your starting point.
4. **Loot normally.** Hover over a recognized inventory item to see its stack value. The counter combines net item gains and loose coins. Open Tab again after a bag swap or a fast pickup to reconcile the total.
5. **Save your run.** Before returning to the hub, check Tab once more. Choose **End raid → Extracted** or **Died**. Use **Copy to share** to copy the report, then **New run** before the next expedition.

| While playing | What to use |
| --- | --- |
| Move the counter or toggle its frame | Open Tab, then drag the arrows or click the eye |
| Change fonts, size and placement | Customize HUD in the launcher |
| Toggle the overlay | Ctrl + F9 |
| End a raid or reopen the report | Ctrl + F11 |
| Close the report | X or Escape. Escape may also reach the game |
| Review or delete saved runs | History in the launcher |

<details>
<summary>Preview the launcher and expedition history</summary>

![HUNGER Loot Tracker by Wigbolt showing example extraction stats, recent expeditions and HUD settings](docs/launcher.png)

</details>

### Share your expedition

![Example expedition report with loot value, top finds and run breakdown](docs/report.png)

## How to read an estimate

Prices come from a bundled snapshot and can become outdated. A container shows potential loot. A scrollable body shows a subtotal for fully visible rows. Your personal counter includes matching items across bags, the lockbox, sling, equipment and toolbelt. Moving an item between recognized slots should leave the total unchanged.

A gold warning icon marks uncertainty. Hover for details. Shared icons, unreadable quantities, covered slots and rapidly closing containers can affect the result. Unrecognized items can be missing from the total. The tracker records the outcome you choose manually.

[Full guide and troubleshooting](work/Source/README.md) · [Release notes](work/Source/RELEASE_NOTES.md)

## Check your download

**RC30 Windows EXE · 15 December 2026** — [2 of 68 VirusTotal engines flagged this file](https://www.virustotal.com/gui/file/5f0d9522e2a2926a391f0199796365e222e8234ab65e9bfd7bc771ce4193c878/detection). Microsoft reported **Undetected**. CrowdStrike Falcon and SecureAge flagged the file. [Scan history](SECURITY.md#rc30-scan-results)

This candidate is **unsigned**. Download only from the [Wigbolt release page](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases). From the folder containing the download, run this in PowerShell.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.30-win-x64.zip
```

Compare all 64 characters with the ZIP entry in **SHA256SUMS.txt** on the same release. Stop if they differ. You can also verify the extracted EXE against its own entry. A matching hash checks file integrity. It cannot prove the identity of the publisher or that an app is safe. Keep Windows security protections enabled.

## What the tracker can see

- Automatic scans read regions of the primary display when a matching HUNGER window is in front. A manual scan can read the entire primary screen. Overlapping windows can appear in captures.
- The tracker checks the foreground process name, cursor position, mouse buttons and shortcut keys. It uses standard Windows overlay windows. It does not inject code into the game, read game memory or automate gameplay.
- Settings, run logs, reports and optional diagnostic crops are stored in `%LOCALAPPDATA%\HungerLootTracker`. Diagnostic crops are off by default. Sharing copies a PNG to the clipboard. The app has no built-in telemetry, uploader or auto-updater.
- Review [security, privacy and removal](SECURITY.md) before sharing logs. This is an independent fan project. Game compatibility and anti-cheat approval are unverified. Check the current game rules before using an overlay.

## Build from source

On Windows with the x64 .NET Framework 4 compiler installed, extract the matching source archive and run from its root.

```powershell
.\work\Source\build.cmd
```

The build produces `work\Source\LootTracker-1.0.0-rc.30.exe`. No package restore or game installation is needed to compile. All compiler flags and embedded resources are listed in [build.cmd](work/Source/build.cmd). The application code is in [Loot.cs](work/Source/Loot.cs). The legacy compiler can produce different hashes on independent builds.

[Contributing and tests](CONTRIBUTING.md) · [Release procedure](docs/RELEASING.md) · [Security contact](SECURITY.md)

## License and credits

Copyright © 2026 Wigbolt. The original tracker code is licensed under [GNU GPL version 3 only](LICENSE), without warranty. Game artwork, data, fonts and other external material have separate terms. See [Third-party notices](THIRD_PARTY_NOTICES.md). HUNGER is a game by [GOOD FUN CORPORATION](https://playhunger.com/). This project is independent and unofficial.
