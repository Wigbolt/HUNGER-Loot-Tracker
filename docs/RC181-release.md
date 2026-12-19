# HUNGER Buddy RC181 — Faster crafting previews, inventory and Alt+Tab fixes

Windows x64 · 1.0.0-rc.181 · Unsigned pre-release

Changes since RC163

## In game

- **Faster crafting previews.** Switching back to a recipe took **96% less time** in our tests. Switching materials took **55% less time** once previews were ready.
- **Inventory.** Fixed a bug that made some items appear unidentified when switching between inventory and loot screens.
- **Loot.** Fixed false loot gains when closing containers and a bug that brought back the search counter over empty slots.
- **Alt+Tab.** Fixed issues that could start raid tracking too early or leave Buddy stuck on “Searching for a raid” after switching back.
- **Price labels.** Improved label positioning when moving quickly between items.

## Technical changes

- Background window capture and foreground DXGI capture now hand off in sequence. Focus diagnostics record session changes and recovery. The animated price layer reuses a Direct3D device on its UI thread and can reset it after device loss.
- Inventory and container detection share geometry and panel recognition across capture paths. Crafting previews reuse a bounded set of drawing surfaces.
- Slow price draws now log preparation, presentation and commit timings locally. Build identifiers help distinguish logs from different binaries. New regression tools compare recognition, drawing and inventory costs with earlier builds.

## Updating

Finish your raid first. Open **Settings → Updates → Update & Restart** or download **LootTracker-1.0.0-rc.181-win-x64.zip**, verify it against **SHA256SUMS.txt**, and extract it to a new writable folder. Run **LootTracker-1.0.0-rc.181.exe**. The legacy filename keeps older updaters compatible. Keep a backup of your settings and reports.

Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) first, especially when updating from RC61. Windows may show a warning for this unsigned build.

## Known limits

- Restarting Buddy mid-raid sets a new inventory baseline. Earlier gains are excluded from the new report.
- The first animated price label can still take longer to appear. A local NVIDIA run recorded about 38 ms for that first draw. This measures Buddy's work, not the game's frame time.
- Radeon RX 9070 XT at 5120 × 1440 with FreeSync still needs a live comparison. If you see stutter, include the GPU, resolution, refresh rate, frame cap, overlay mode and whether switching from Always to Raid + panels changes it.
