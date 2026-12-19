# HUNGER Buddy RC163 — Faster loot prices, stretched resolutions and ultrawide support

Windows x64 · 1.0.0-rc.163 · Unsigned pre-release

## [⬇ Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.163/LootTracker-1.0.0-rc.163-win-x64.zip)

[SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.163/SHA256SUMS.txt) · [Installation guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker#your-first-raid)

### Less waiting when opening inventory and looting

Buddy now keeps inventory controls ready between Tab presses. The scanner reads small parts of the screen during gameplay and requests extra regions when a panel opens. The HUD reuses its last drawing while the numbers stay the same.

For container prices, Buddy prepares coin icons ahead of time, rechecks changed slots and redraws only the affected labels when the layout allows. RC163 also keeps the price window transparent until it finishes redrawing after a resize. This addresses a brief black rectangle that could appear on the first hover.

### Stretched and ultrawide displays

Buddy now accounts for the way HUNGER places each panel. On narrower screens, loot stays vertically centered while inventory lines up with the top. On **5120 × 1440**, the backpack and equipment can sit at opposite edges while containers and the stash stay near the center.

- **Checked in game** — 1920 × 1440 (4:3), 1680 × 1050, 1920 × 1200 and 2304 × 1440 (16:10).
- **Checked with player recordings** — 5120 × 1440 (32:9), including the Château, spawning, looting and extraction. Thanks to Spideklis for [the report and recordings](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/1).
- **Still experimental** — GPU-stretched 4:3 and 5:4, 21:9 and 4K. Driver scaling can change the image Windows sends to Buddy. If a label lands in the wrong place, please include both your game and desktop resolutions and the GPU scaling setting.

### How much faster?

We timed Buddy on an NVIDIA system at 2560 × 1440, 280 Hz with the Always HUD. Each column below represents a different raid. The first accepted inventory scan establishes which items you brought in.

| Live raid | RC159 | RC160 | RC161 | RC162 |
| --- | ---: | ---: | ---: | ---: |
| First accepted inventory scan | 46.08 ms | 22.85 ms | 11.93 ms | 15.39 ms |
| Inventory controls during that scan | — | 9.23 ms | 2.24 ms | 2.90 ms |
| Slowest container scan | 23.19 ms | 24.10 ms | 21.78 ms | 25.01 ms |
| Container scans | 2,009 | 774 | 876 | 1,500 |

To compare price drawing under the same conditions, we replayed one recording five times per build after warming up the scanner. All 392 recognition results matched on every pass.

| Price replay | RC161 | RC162 | Reduction |
| --- | ---: | ---: | ---: |
| First visible price, median | 26.22 ms | 8.47 ms | 68% |
| Time to finish drawing 95% of updates | 3.82 ms | 2.21 ms | 42% |
| Median memory allocated per update | 25,800 B | 9,008 B | 65% |
| Median CPU time per replay | 953 ms | 734 ms | 23% |

These measurements cover Buddy’s work during development leading up to RC163. Container peaks still vary. Game FPS and Radeon frame pacing with FreeSync need separate testing.

### What changed since RC140

- **Inventory.** Buddy reuses inventory controls when you reopen Tab. New timing logs separate recognition, price drawing and capture delays to help investigate occasional spikes.
- **Screen capture.** The scanner uses DXGI on supported displays and reads small regions for the current scene. It requests a larger area when it detects a panel. Windows screen copies remain available as a fallback.
- **Overlay.** DirectComposition reuses unchanged artwork and text. White status text scales with screen height. Choose **Raid + panels** to hide the HUD while walking around the Château.
- **Match found.** Wait for **Searching for a raid** before switching apps. With match alerts enabled, Buddy can continue checking the game window for up to three minutes after the alert. Clicking the notification is optional. A minimized game may stop sending frames.
- **Joining mid-raid.** Close Tab so Buddy can confirm the compass and health bar. Once you see **In raid**, open Tab or a loot panel. Your first reading sets the starting inventory. Open Tab before looting for the most accurate total.
- **Player loot.** Fixed a case where Buddy mistook a digit on its own price label for an empty slot. The scanner now checks the label edges and the uncovered part of the icon. This addresses flicker on stacks such as Leather Armour Plate.

### Testing a stretched resolution

Use English, default UI scale and borderless fullscreen on the primary display. If a raid start is missed, use **New run** in Tab. Press **Ctrl + F11** if the end screen is missed.

When reporting a problem, include the game and desktop resolutions, GPU scaling setting, HUD mode and approximate time. A short full-resolution recording helps with misplaced prices. For stutters, include the relevant lines from `%LOCALAPPDATA%\HungerLootTracker\Logs\Overlay-performance.txt`. Remove private details before sharing.

### Update

Finish your raid first. Choose **Settings → Updates → Update & Restart** or extract the verified Windows ZIP into a writable folder and run **LootTracker-1.0.0-rc.163.exe**. The filename keeps older updaters working. Check the version in the sidebar. Settings, wishlists and reports carry over.

[Join Discord](https://discord.gg/RTkhmy8ZMt) · [Report a bug](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) · [Support development on Ko-fi](https://ko-fi.com/wigbolt)
