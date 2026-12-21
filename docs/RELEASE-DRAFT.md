# HUNGER Buddy RC188 — Faster loot prices, steadier raid totals

**Windows x64 · Unsigned pre-release**

[Download the Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.188/LootTracker-1.0.0-rc.188-win-x64.zip) · [Verify the download](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.188/SHA256SUMS.txt) · [Installation](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/v1.0.0-rc.188#your-first-raid)

**Faster stash scans, quicker loot prices and steadier raid totals.**

![Three Damp Rags in a raid with the green F7 buyer offer below the tooltip](raid-hover.png)

*The vendor pays 12 copper for this stack. A player offered 50 silver for each rag. Press **F7** to check the order.*

## Scanner performance compared with RC187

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

Local Windows medians. The second table compares separate RC188 development steps. The key test uses one shared icon. Results vary by hardware and scene. [Full timings, slower cases and test methods](RC188-performance.md)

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

## Updating

Finish your raid, then choose **Settings → Updates → Update & Restart**. For a manual install, verify the ZIP, extract it to a writable folder and run `LootTracker-1.0.0-rc.188.exe`. Requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

[Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Join Discord](https://discord.gg/RTkhmy8ZMt) · [Support development on Ko-fi](https://ko-fi.com/wigbolt)

[Compare RC187 and RC188](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.187...v1.0.0-rc.188)
