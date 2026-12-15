# HUNGER Loot Tracker v1.0.0-rc.43

**Windows x64 pre-release by [Wigbolt](https://github.com/Wigbolt)**

Track loot in gold, silver and copper as you play. Inspect stack prices, check visible rows on scrollable bodies and save a shareable expedition report. The tracker estimates values from screen pixels and stores history on your PC.

[Preview container prices, inventory hover, animated gains and scrollable player loot](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/v1.0.0-rc.43#in-the-game)

## What's new since RC31

- RC43 adds a second check for the Club in wide chest slots. It recovered a missing price of 2 silver and 48 copper in a 2304 × 1440 screenshot. Other items keep their existing recognition thresholds.
- Automatic scaling now handles more resolutions, including experimental 16:10 and 4:3 stretched layouts.
- Choose **Always**, **Inventory + loot** or **Inventory only** in **Customize HUD**. Use **Hide** and **Show overlay** in Tab or Ctrl + F9. Switching away from HUNGER hides the overlay.
- Change coin size, spacing, counter opacity, gain text, item names and notification duration in the live preview.
- Framed prices line up with item slots. The total fits on one line and the reveal count clears when all slots are visible.
- Improved stack recognition on small screens and hover checks when a tooltip covers the inventory header. The price panel stays transparent until the first frame is drawn.

## Download

Under **Assets**, choose **LootTracker-1.0.0-rc.43-win-x64.zip** and **SHA256SUMS.txt**. Developers can download **Source-1.0.0-rc.43.zip** for the matching source and build inputs.

This build is unsigned. Check the ZIP in PowerShell before running it.

```powershell
Get-FileHash -Algorithm SHA256 .\LootTracker-1.0.0-rc.43-win-x64.zip
```

Compare all 64 characters with the ZIP entry in SHA256SUMS.txt. Stop if they differ. Keep Windows security protections enabled.

## First run

1. Close any previous version and extract the ZIP into a fresh folder.
2. Launch **LootTracker-1.0.0-rc.43.exe** as a standard user. Use the English HUNGER UI on your primary display in borderless fullscreen.
3. Open Tab before looting. Wait for **Tracking active**. The first reading sets your baseline.
4. Finish through **End raid** or Ctrl + F11. Pick the outcome manually. Use **New run** before the next expedition.

Local history and preferences are stored under `%LOCALAPPDATA%\HungerLootTracker`. Back up this folder before upgrading if you need your records.

## Known limits

- Low-confidence matches can still be left blank. Open Tab before ending a run to confirm the final pickup.
- 2560 × 1440 is the reference. In-game checks across development builds include 1920 × 1080, 1920 × 1200, 2304 × 1440, 1680 × 1050 and 1920 × 1440. Small text and thin icons can still be missed. 4K and ultrawide layouts have only been simulated.
- Missives with shared icons may remain unpriced. Bag swaps can delay updates until you reopen Tab.
- Recording, other overlays and tooltips can affect recognition. A gold warning marks estimated values.
- This project is unofficial. No independent audit or anti-cheat compatibility guarantee is provided.

[User guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.43/work/Source/README.md) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Security](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.43/SECURITY.md)
