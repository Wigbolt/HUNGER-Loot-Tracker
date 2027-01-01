# HUNGER Buddy RC197 · Quest tracking, daily quests and maps

**[Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.197/LootTracker-1.0.0-rc.197-win-x64.zip)** · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.197/SHA256SUMS.txt) · Unsigned pre-release

## Track quests from your journal

*Screenshots use example quests and inventory from the Windows test build.*

Buddy now keeps a quest list for each character. Start with **Settings → Quests**. The first time you open this version, the setup window explains both switches. You can change them later without losing progress.

- **Track quests in game** enables automatic recognition, journal feedback and the F4 helper. Switch it off to use the launcher as a manual checklist.
- **Quest item icons** controls the marks and hover cards on loot and stash items. Under **Settings → Quests**, choose Regular quests, Dailies, Weeklies and Monthlies independently. These filters apply to active and future quests. Shared items still show the enabled quests. Turning off all icons keeps your choices and leaves F4 available while tracking is on. Stash review warnings and crafting markers are separate.

![Choose tracking and icons on first launch](https://raw.githubusercontent.com/Wigbolt/HUNGER-Loot-Tracker/v1.0.0-rc.197/docs/rc197/setup.png)

### Your first scan

1. Choose the character you are playing in Buddy. Enable the overlay and automatic detection, then return to HUNGER.
2. Press **J**. Visit each journal tab, including timed quests and completed quests. Pause until the badge shows what Buddy read.
3. Scroll slowly, pausing with each group of titles visible. Buddy reads the visible rows. Press **F5** to retry if a title is missing.
4. Open **Quests** in Buddy or press **F4** in the game to check the result. Repeat the scan after changing characters or if a hand-in was missed.

![Journal feedback showing three tracked dailies](https://raw.githubusercontent.com/Wigbolt/HUNGER-Loot-Tracker/v1.0.0-rc.197/docs/rc197/badge.png)

## Plan a run

The launcher includes **99 quests**, including **32 dailies**. Switch between regular quests and dailies, search by title, then select a quest for its objectives, locations and rewards. Quests without a shopping list still show what to do. Item and coin icons help distinguish rewards.

Compare a single quest with **All active items** to see how much to keep. Buddy combines confirmed stock across General and Weapons. With a partial stash scan you may own more than Buddy can see. Manual estimates do not count as confirmed stock.

![Quest details with rewards and a map preview](https://raw.githubusercontent.com/Wigbolt/HUNGER-Loot-Tracker/v1.0.0-rc.197/docs/rc197/launcher.png)

### What happens when a daily returns?

Buddy looks for matching acceptance notifications and can recognize certain unambiguous hand-ins. If the result looks wrong, scan the journal again. A complete timed list can retire missing automatically tracked dailies. A partial list does not clear the rest.

A scanned daily can return to tracking when Buddy reads it as active again, even if it was completed yesterday. There is no midnight reset. Manual choices such as **Complete** or **Stop tracking** stay in place until you choose **Resume auto** for that quest.

## F4 in the game

With HUNGER focused, press **F4** to review tracked quests, switch steps or **Untrack** a quest without leaving the game. Like the Trading Post, the helper opens in its own focused window so you can click through objectives and maps during a raid. The raid keeps running. **Esc** or the close button exits directly, even from a map. If another app owns F4, use the launcher.

![The F4 quest helper with sample quests](https://raw.githubusercontent.com/Wigbolt/HUNGER-Loot-Tracker/v1.0.0-rc.197/docs/rc197/helper.png)

### Find a destination

Choose **Show on map** below a supported objective. Use the numbered destinations or Previous and Next, then roll the mouse wheel over the location to zoom. **Back to quest** returns to the details. Locations are available for selected steps on Sarlat Farm, Jacques Bridge and Sombre Forest. A marker indicates a suggested destination, not your live position.

Map previews and larger maps load online from HUNGER Companion, including when you browse manually with tracking off. With tracking enabled, opening Quests can also check the public daily list for changes. That comparison does not overwrite your list. These requests do not send your screenshots or quest progress. The built-in objectives are available offline.

![Sweet Nothings destination on Sarlat Farm](https://raw.githubusercontent.com/Wigbolt/HUNGER-Loot-Tracker/v1.0.0-rc.197/docs/rc197/map.png)

## Know what to keep

A **gold exclamation mark** means an active quest needs the item. **Blue** means it may be useful later. An **hourglass** identifies a daily. Hover to see the quest and quantity. A **red exclamation mark** asks you to check an uncertain stash reading.

![Simulated loot with active quest and daily hover cards](https://raw.githubusercontent.com/Wigbolt/HUNGER-Loot-Tracker/v1.0.0-rc.197/docs/rc197/loot.png)

## Stash, shop and display fixes

- Review uncertain stash slots, search for the right item and correct an estimate. Suggestions can be enabled per character.
- Loot markers sit in the upper corner to keep item recognition stable while you inspect a container.
- Quest marks clear while scrolling the stash and return after the grid settles. Scrolling over the right inventory should leave the left grid alone.
- The extra gray estimate strip has been removed from loot hover. Regular prices remain available.
- Improved recognition of both trader layouts at 3840 × 2160 and reading of single quantities and prices. My Stash and the sidebar adapt better to narrow windows and Windows display scaling.

## Install or update

Finish your raid, close Buddy and back up `%LOCALAPPDATA%\HungerLootTracker`. Keep your previous executable. On RC139 or later use **Settings → Updates → Update & Restart** once the release is available.

For a manual install, especially before RC139, check the Windows ZIP against `SHA256SUMS.txt`, extract it to a new writable folder and run `LootTracker-1.0.0-rc.197.exe` as a standard user. Older updaters may reject executables over 32 MiB. You need the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

To roll back, close Buddy, keep a separate copy of the newer data and restore your pre-upgrade backup before opening the previous executable.

[Report a problem](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your version, resolution and steps to reproduce it. Review screenshots and logs before sharing.
