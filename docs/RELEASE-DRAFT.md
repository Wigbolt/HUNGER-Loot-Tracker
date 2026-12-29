# HUNGER Buddy RC196 · Shop offers and a refreshed Overview

**[Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.196/LootTracker-1.0.0-rc.196-win-x64.zip)** · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.196/SHA256SUMS.txt) · Unsigned pre-release

## Shop offers

- Open **Traders → Shop offers** to browse community reports from 19 traders. Choose **Reputation 1–4** and search for an item across shops. Enable **Community prices** in **Settings → Trading Post** to read offers without sharing your own prices.
- Compare purchase prices, item icons, badge variants and report counts. Hover over a shortened name to read it in full. Stock quantities are unknown and traders may have more items.
- Trader portraits are ordered by reset time. Buddy distinguishes an unknown reset from a reported reset with no confirmed offers at your rank. Saved data is labeled when offline.
- **Ctrl+F** focuses search and **Esc** clears it. Navigate with Tab and the arrow keys. Changing reputation preserves scroll position. A price refresh keeps the same item and badge selected if still available.
- Switching traders clears the previous list immediately. Countdown ticks redraw only the digits, keeping portraits and the gold focus border steady.

## Overview and readability

- Switch heroes from the sidebar between raids. Use **+** to add a hero or **…** to see the full roster. **Character** and **Traders** group related tools. The sidebar shows overlay status and the next confirmed shop reset for the selected reputation.
- The character picker introduced in RC195 has a new layout. Portraits now show **Active**, **Switch** or **Add** so you can see what each card does. Empty slots keep their **+** button and match the darker Overview colors.
- Add and remove confirmations show the hero and the action. Keyboard focus and screen reader prompts are clearer. Tall windows can show two rows of portraits.
- Patch notes have illustrated highlights, a single-line version badge and grouped offline notes for RC196 and RC195 under **View all ↗**. **Join Discord** and **Support on Ko-fi** explain where each link goes.
- Buddy now bundles an Inter-based typeface for the launcher, prices, tooltips and report images. The executable includes the font licenses.

## Profiles, stash and raid reports

- Buddy asks you to restore a missing profile folder instead of creating an empty replacement. It also guards the active character folder against moves during use.
- Switching heroes retries a locked stash save while protecting the last complete scan from a partial estimate. If the scan is invalid, rescan before switching.
- Pending raid details and playtime now stay with the correct raid even after another raid starts. Buddy retries saves before switching or closing, keeps report images paired with their raid and skips deleted reports. A failed save can block switching. Resolve file locks before exiting because pending changes are held in memory.

## Updating from RC195 or earlier

Finish your raid, close Buddy and back up `%LOCALAPPDATA%\HungerLootTracker`. Keep your old executable. RC195 profiles carry over. On RC139 or later, use **Settings → Updates → Update & Restart** once the release is available.

Buddy now packages both pre-release and stable builds with a 128 MiB limit each for the ZIP and executable. Item catalogs use lossless compression. Older updaters with a 32 MiB limit may reject this build. **Before RC139**, verify the Windows ZIP against `SHA256SUMS.txt`, extract it to a new writable folder and run `LootTracker-1.0.0-rc.196.exe`. You need the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

To roll back, close Buddy, keep a separate copy of the newer data and restore your pre-upgrade backup before opening the old executable. RC193 cannot read additional hero profiles.

[Report a problem](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your version, resolution, and steps to reproduce it. Review screenshots and logs before sharing.
