# HUNGER Buddy RC139

Windows x64 · 1.0.0-rc.139 · Unsigned pre-release

**HUNGER Loot Tracker is now HUNGER Buddy.** You can plan a craft before a raid, spot the materials you need while looting and review the result afterwards. Existing settings and saved expeditions stay in place.

## What changed since RC101

- **Expedition atlas.** Filter and scroll through recent runs, compare maps, open a report or review the current session.
- **Recipe Book in the launcher and in game.** Press F6 in the Château. Search 158 recipes across nine professions, follow ingredients and adjust the craft count to estimate vendor profit.
- **Wishlist.** Save recipes or materials, review combined requirements and look for stars as you loot.
- **Player loot.** Improved scroll tracking and stack recognition keep prices visible when the pointer covers a count. Fixed cases where ordinary item borders hid prices across a row.
- **Setup.** Customize the overlay, crafting, professions, market tools and raid alerts. Revisit any section in Settings.
- **Trading Post preview.** F7 opens listings for testers with access. Compare bids against the vendor and open an item in Companion. Live data remains a private test. No credentials are included.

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
