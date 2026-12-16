# HUNGER Loot Tracker RC70

Unsigned release candidate for Windows x64 · 1.0.0-rc.70

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC70 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61 or RC66, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC66

- **Resizable dashboard.** Filter recent expeditions by outcome, open a report by clicking its row and hover over an estimated value for the reason. Illustrated map thumbnails distinguish Sarlat Farm, Jacques Bridge and Sombre Forest.
- **Session recaps.** Browse earlier sessions and copy or save a PNG to share. A new session starts at local midnight or after a break of more than 90 minutes.
- **Personal records.** Compare results by map and party size, check your fastest extraction and longest streak, and review the loot chart. The chart shows the last observed value. Average earnings per raid count deaths as zero.
- **HUD editor.** Open Settings → Customize HUD, try Compact, Classic or Large, and preview changes to text, coins, opacity, spacing and gain notifications. Choose Save HUD to apply them.
- **Overlay controls.** Use the launcher’s Overlay menu to choose Always, Inventory only, Inventory + loot or Off. Your choice persists across restarts. Gold, silver and copper icons show amounts throughout the dashboard.
- **Status transitions.** When a status changes, the next line slides up over 410 ms. The timer stops after the transition. Coin changes alone do not trigger it.
- **Update prompt.** Starting with RC70, startup checks can show Release notes, Update & Restart and Close when a newer build is available. The prompt waits for the launcher to have focus. Installing an update still requires a click.
- **Diagnostics.** With issue screenshots enabled, the tracker creates a local replay index alongside saved crops for offline recognition tests.

**Known limitation.** An occupied sling slot can remain unidentified. Its value may be missing from an estimated total. Open the full inventory briefly with the cursor away from the items to give the tracker another reading.

## Download and verify

Choose **LootTracker-1.0.0-rc.70-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.70.exe** as a standard user. **Source-1.0.0-rc.70.zip** contains the matching source and build scripts.
