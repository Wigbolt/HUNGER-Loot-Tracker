# HUNGER Buddy RC189 — Missive recognition and steadier loot prices

**Windows x64 · Unsigned pre-release**

[Download the Windows ZIP](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.189/LootTracker-1.0.0-rc.189-win-x64.zip) · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.189/SHA256SUMS.txt)

## Missives and stash prices

- Buddy can now identify **Filthy François’ Secret Diary** and **The Lefèvre Findings** on the two original 1440p screenshots. Hover the item to show its title.
- Picking up or dropping one missive is less likely to clear the value of another that shares its icon.
- **The Erosion of Conscience** now uses its rarity marker to distinguish Epic and Legendary prices.
- **Price uncertain** warns you when matching titles have conflicting prices, including Empusa’s Tonic recipes. Unverified prices stay out of confirmed totals.

## Looting

Prices stay visible through more brief recognition gaps when you hover items or take loot from a player. Buddy rechecks wide weapons after a missed scan and clears old labels sooner when a search icon appears.

## Display tests and known issues

We scaled the two screenshots to 38 sizes. Buddy identified the Diary at 26 sizes and the Findings at 29. Both worked at 24 sizes, including 1920 × 1080, 2560 × 1440 and 3840 × 2160. At 1280 × 720 only the Findings worked. At 1366 × 768 neither did. These are simulated title checks. Native 8K remains unverified. [Results by resolution](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.189/docs/RC189-missives.csv)

If a stash title stays unread, move the pointer off the item for two seconds and hover it again. A brief price flicker can still occur when slots shift.

Use **Windowed Fullscreen (Borderless)**. First-time setup now recommends it. A reported freeze and crash when using F6 in exclusive fullscreen remains under investigation.

## Updating

Finish your raid, then choose **Settings → Updates → Update & Restart**. For a manual install, verify the ZIP, extract it to a writable folder and run **LootTracker-1.0.0-rc.189.exe**. Requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

[Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Join Discord](https://discord.gg/RTkhmy8ZMt) · [Compare RC188 and RC189](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.188...v1.0.0-rc.189)
