# HUNGER Buddy RC195 · A profile for each character

**[Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.195/LootTracker-1.0.0-rc.195-win-x64.zip)** · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.195/SHA256SUMS.txt) · Unsigned pre-release

Keep stash scans, crafting plans, raid reports, and personal trader history separate for each hero. Buddy now opens on **Overview**, with character slots, patch notes, Discord, and an optional **Buy me a coffee** link. Select **View all ↗** to read the RC195 and RC194 notes offline in a resizable window.

## Choose your first character

1. After Quick setup, click the first **+** and confirm your hero before tracking. **Upgrading from RC193?** Choose the hero who should keep your existing Buddy data. The first hero uses those files where they already are.
2. Use another **+** to add an unused hero, or click a saved portrait to switch. A gold outline marks the active hero. Switch between raids, before opening your in-game stash. Buddy restarts with the selected profile while HUNGER stays open.
3. Click the **X** on a portrait and confirm to remove its slot. Buddy archives the profile and leaves its files in place. Adding that hero again starts empty. Removing the active hero restarts Buddy into another saved profile or returns you to character selection if none remain.

Until you confirm a hero, tracking stays paused. If HUNGER is in the foreground, a small reminder asks you to **Alt + Tab** back to Buddy and choose a character.

## Fixes since RC193

This update includes the fixes developed for RC194, which was never released separately.

- **Raid totals.** Buddy verifies the starting pouch balance with two matching readings while item tracking can already begin. A brief misread no longer becomes a permanent pickup. If a raid ends during verification, the report uses the last settled inventory and marks the result as partial.
- **Scanning and stash.** Repeated capture frames count once. Unreadable lockbox transfers and unidentified Epic Keys are handled more conservatively. Pending stash saves can finish even when diagnostic logs are busy.
- **Trading.** Visits made while history loads stay in comparisons. Buddy retries locked history files, withholds uncertain reputation hints, and keeps the last usable market snapshot if it receives an invalid order direction. F7 waits for scans in progress, and a stash refresh clears stale click targets.
- **After a raid.** Overview shows **End raid** once Buddy captures your starting inventory. The button disappears when Buddy saves the report. Open **Expeditions** to review saved reports.

## Update and back up

Finish your raid, close Buddy, and copy `%LOCALAPPDATA%\HungerLootTracker` to a separate location. Then reopen Buddy and use **Settings → Updates → Update & Restart**. For a manual install, verify the ZIP against `SHA256SUMS.txt`, extract it to a writable folder, and run `LootTracker-1.0.0-rc.195.exe`. Buddy requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

**Rolling back to RC193:** Close Buddy. Move the current RC195 data folder to a separate location to preserve your profiles. Restore the pre-upgrade backup as `%LOCALAPPDATA%\HungerLootTracker` before starting RC193. RC193 reads the restored folder and cannot open additional RC195 hero profiles.

[Report a problem](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your version, resolution, and steps to reproduce it. Review screenshots and logs before sharing.
