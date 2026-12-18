# HUNGER Buddy RC139

Windows x64 · 1.0.0-rc.139 · Unsigned pre-release

## [⬇ Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.139/LootTracker-1.0.0-rc.139-win-x64.zip)

[SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.139/SHA256SUMS.txt) · [Installation guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker#your-first-raid)

**HUNGER Loot Tracker is now HUNGER Buddy.** Your settings and saved expeditions carry over.

## Trading Post

Hover over a stash item to see when a buyer beats the vendor. Press **F7** to inspect that item's orders, or press it without a hovered item to browse the market. The calculator starts at one item and works down the priced bids as you increase the quantity. Open Companion to check the listing and arrange the trade. Everyone can browse prices without a token. The app refreshes grouped offers every five minutes.

## What changed since RC101

- **HUNGER Buddy interface.** Recipe Book and Trading Post now open inside the launcher. Their in-game views share the same navigation, price columns and selection highlights. Recent expeditions scroll on Overview. The five setup sections remain available in Settings.
- **Craft planning.** Follow an ingredient to its recipe or other uses. Changing the craft count recalculates material quantities, output and vendor profit together. The wishlist combines requirements across recipes and marks wanted materials while looting.
- **Updater compatibility.** The updater looks up releases by GitHub repository ID and accepts both `LootTracker-` and `HungerBuddy-` package names. RC139 still fits the old 32 MiB limit. Once installed, it can verify future ZIPs and executables up to 128 MiB each.

### Why some player-loot prices disappeared

- **Whole rows.** A rarity border and the bottom edge of the row above could look like a tooltip. The scanner now checks for intact slot edges and a readable item icon before hiding a price. Two matching icons also let it correct a 1–2 pixel grid shift.
- **Covered counts.** When the pointer covers a stack count, the scanner masks the pointer and price label, then compares the visible icon with the last confirmed one. At least half the samples must remain visible. A match renews a 200 ms display window. A readable count replaces the old one immediately.
- **Scrolling back.** For 1.2 seconds, the scanner can match a returning icon against its saved outline. It still needs a fresh item and quantity reading. Restoring a label never records a pickup or changes the raid total. Ordinary chests keep their own confirmation rules.

## Updating

Finish your current raid first. Choose **Settings → Updates → Update & Restart**. The first launch walks you through the revised setup. Click **Save settings** to finish. Check for **v1.0.0-rc.139** below **Check for updates**.

This release keeps the original LootTracker filenames for compatibility. Install it before future changes to the project name or download size. If an older updater cannot find the release, use the manual installation below.

## Manual installation

1. Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
2. Download the [Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.139/LootTracker-1.0.0-rc.139-win-x64.zip) and [SHA256SUMS.txt](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.139/SHA256SUMS.txt). Check the ZIP with PowerShell.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.139-win-x64.zip
```

3. If the hash matches, close the previous client, extract into a writable folder and run **LootTracker-1.0.0-rc.139.exe** as a standard user. The corresponding source is **Source-1.0.0-rc.139.zip**.
4. Use English, default UI scale and borderless fullscreen on the primary display. Open **Tab** after spawning and before looting.

## Known limitations

Recognition depends on visible icons, digits and English tooltips. Reinspect shared icons after restarting. Fast transfers, covered stacks and experimental display layouts can still cause omissions. Craft estimates assume one output per craft. The overlay is unofficial and anti-cheat approval is unverified.

Thanks to Kamille from [HUNGER Companion](https://hunger-companion.com/) for API access and inventory examples. [Join Discord](https://discord.gg/RTkhmy8ZMt) or [report an issue](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose).

[☕ Support development on Ko-fi](https://ko-fi.com/wigbolt)
