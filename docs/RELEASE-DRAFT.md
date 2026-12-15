# HUNGER Loot Tracker v1.0.0-rc.30

**Windows x64 pre-release by [Wigbolt](https://github.com/Wigbolt)**

Track loot in gold, silver and copper as you play. Inspect stack prices, check visible rows on scrollable bodies and save a shareable expedition report. The tracker estimates values from screen pixels and stores history on your PC.

[Preview container prices, inventory hover, animated gains and scrollable player loot](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/v1.0.0-rc.30#in-the-game)

## Download

Under **Assets**, choose **LootTracker-1.0.0-rc.30-win-x64.zip** and **SHA256SUMS.txt**. Developers can download **Source-1.0.0-rc.30.zip** for the matching source and build inputs.

This build is unsigned. Check the ZIP in PowerShell before running it.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.30-win-x64.zip
```

Compare all 64 characters with the ZIP entry in SHA256SUMS.txt. Stop if they differ. Keep Windows security protections enabled.

### RC30 scan results

Microsoft Security Intelligence closed its review after both Defender cloud and client scans reported **No malware detected** for the submitted EXE. Microsoft could not reproduce the earlier detection. The EXE's final determination still read **Pending** at closure.

In the original [VirusTotal EXE scan](https://www.virustotal.com/gui/file/5f0d9522e2a2926a391f0199796365e222e8234ab65e9bfd7bc771ce4193c878), 3 of 69 engines flagged the file. The [ZIP scan](https://www.virustotal.com/gui/file/c492e9409e8fc02de4da0c690576414ab92b7b53f6dda4f795bfe9c363cfbd8e) returned 0 of 66 detections, but VirusTotal said the archive exceeded its limits for scanning the enclosed file.

## First run

1. Close any previous version and extract the ZIP into a fresh folder.
2. Launch **LootTracker-1.0.0-rc.30.exe** as a standard user. Use the English HUNGER UI on your primary display in borderless fullscreen.
3. Open Tab before looting. Wait for **Tracking active**. The first reading sets your baseline.
4. Finish through **End raid** or Ctrl + F11. Pick the outcome manually. Use **New run** before the next expedition.

Local history and preferences are stored under `%LOCALAPPDATA%\HungerLootTracker`. Back up this folder before upgrading if you need your records.

## Known limits

- 2560 × 1440 is the reference resolution. Native 1080p and 4K need more testing.
- Missives with shared icons may remain unpriced. Bag swaps can delay updates until you reopen Tab.
- Recording, other overlays and tooltips can affect recognition. A gold warning marks estimated values.
- This project is unofficial. No independent audit or anti-cheat compatibility guarantee is provided.

[User guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.30/work/Source/README.md) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Security](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.30/SECURITY.md)
