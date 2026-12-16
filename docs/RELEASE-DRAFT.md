# HUNGER Loot Tracker RC66

Unsigned release candidate for Windows x64 · 1.0.0-rc.66

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC66 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC61

- **Automatic raid start** now recognizes the spawn titles for Jacques Bridge and Sombre Forest alongside Sarlat Farm. On 16:9 screens the tracker can follow matchmaking, wait for a confirmed spawn and then use the first stable inventory as your starting gear.
- **Automatic raid end** saves a recognized extraction or death without the old Yes/No prompt. After a death the tracker leaves the cause card visible and waits for the XP screen before opening the report. If you skip that screen, reopen the saved report with **Ctrl + F11**.
- **Château hover prices** let you check gear and stacks while waiting for spawn or after a saved run. The tracker reads the slot under your cursor separately, so checking a price leaves the raid total and history alone. A brief hold covers an unreadable quantity only while the same highlighted item stays in place.
- **Inventory transfers** now handle wide lockbox slots and stacked armour plates moved from the toolbelt more reliably. An item moved between tracked slots should keep its value and count once.
- **Expedition reports** can identify Shambler alongside Brute and Waif. The tracker checks for the game’s duration and party information on the XP screen. Short minute digits are easier to distinguish. Unknown causes stay blank.
- **Faster scanning** uses .NET 10, parallel CPU vector operations, reusable pixel buffers and a background inventory reader. Scanner warm-up, adaptive timing and DXGI capture are enabled by default. Windows screen copying remains available as a fallback.
- **Updates after RC66** check that the staged executable can start before replacing the running copy. Recovery after a failed restart has also been improved.

Automatic start and end detection target **16:9, English UI, default scale**. Keep the game focused. Sombre Forest is recognized at spawn. The loading title is recognized for Sarlat Farm and Jacques Bridge. If you join late or miss the title, use **New run** before looting. Other aspect ratios use inventory-based starts and manual endings. Château prices are experimental on the standard inventory layouts. Vendor screens and custom layouts are unverified.

## Performance measured on recorded gameplay

We replayed the same **1,144 inventory panels** five times per configuration on one Windows machine. The table compares RC61 with the RC62 development build that introduced the background reader used in RC66. These are replay measurements. They exclude live capture and HUD drawing, and cannot predict your in-game FPS.

| Measurement | RC61 | New background reader |
| --- | ---: | ---: |
| Median processing time per panel | 13.263 ms | 0.705 ms |
| 95th percentile per panel | 16.313 ms | 1.403 ms |
| Time for all panels, including report rows | 13.80 s | 0.887 s |
| Peak working set | 110 MiB | 145 MiB |

Median panel time fell by about **95%**. Peak memory rose by **35 MiB**. The compared replay rows agreed after excluding timing. RC66’s separate recognition checks matched all **9,896,250 scores** for each of three calculation paths. Matching the reference still allows both versions to miss the same covered icon.

## Download and verify

Choose **LootTracker-1.0.0-rc.66-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.66.exe** as a standard user. **Source-1.0.0-rc.66.zip** contains the matching source and build scripts.
