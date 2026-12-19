# HUNGER Buddy RC181 — Raid detection, container prices and Alt+Tab recovery

Windows x64 · 1.0.0-rc.181 · Unsigned pre-release

Changes since RC163

## In game

- **Matchmaking and Alt+Tab.** Buddy checks the game window again when you return and ignores late results from an old capture session. A generic HUD seen in the background can no longer start a raid on its own. Named spawns and match alerts still work.
- **Container prices.** Once Buddy has confirmed a slot is empty, hovering over its border should keep the total visible. A real search icon takes priority. The search counter waits for confirmed labels while other items are still hidden.
- **Loot and documents.** Closing a container now requires evidence of a pickup before Buddy credits it. A verified document title can carry over from inventory to a unique matching slot in the loot view.
- **Price animations.** Labels wait for the tooltip border before moving. The connector and price box have additional checks for clipping and rapid hover changes.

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
