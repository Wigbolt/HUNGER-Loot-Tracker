# HUNGER Buddy RC188 — Faster loot prices, steadier raid totals

**Windows x64 · Pre-release · Unsigned**

[Download RC188](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.188/LootTracker-1.0.0-rc.188-win-x64.zip) · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.188/SHA256SUMS.txt) · [Install guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/v1.0.0-rc.188#your-first-raid)

When a second item appears in a container, Buddy can now confirm its price while you're still looking at it. Hover your backpack or purse and the tracker keeps your last reliable total while the tooltip covers your loot.

![A raid hover showing the stack value and a green F7 buyer offer for Damp Rags](raid-hover.png)

*The vendor pays 12 copper for the stack. A player offered 50 silver for each rag. Press **F7** to check the order before selling.*

## Less waiting while you loot

| What we timed | Before | After | Less time |
| --- | ---: | ---: | ---: |
| Show a second price beside an existing one | 77 ms | **29 ms** | 62% |
| Show a price after an interrupted read | 79 ms | **31 ms** | 60% |
| Update the stash bar after a change | 208 ms | **113 ms** | 45% |
| Confirm a marked Jacques Folly Key | 482 ms | **194 ms** | 60% |

Local median timings from individual stages of RC188 development. The first readable container price stayed around 32 ms. The key test used one shared icon. Your results depend on the scene and hardware.

**Compared with RC187**, the first RC188 scanner build processed the same ten icons **4× as fast** and read 50 scaled stack counts **8× as fast** in repeat tests. These figures measure specific scanner tasks. Game FPS and live Radeon performance remain unverified. [See the measurements and limits](https://github.com/Wigbolt/HUNGER-Loot-Tracker/blob/v1.0.0-rc.188/docs/RC188-performance.md)

## Fixes you can see

- **Trading Post** · Buddy measures the tooltip while you hover so the vendor price and green bid can appear together. The bid stays below the tooltip, in front of nearby price labels.
- **Container loot** · Fixed the Cashmere Shawl flickering between 678 copper and Madder Root's 71 copper. Empty slots clear their old prices sooner.
- **Crafting** · Opening the first recipe keeps the price panel visible while the details appear.
- **Raid totals** · A backpack or purse tooltip could make five items look missing. Buddy now waits for a clear view before changing your total.
- **Lockbox** · Moving a verified pickup from your bag to the lockbox counts it once in expedition history.
- **My Stash** · Completed scans update the bar sooner. Marked slots still require two matching reads. Scroll through storage first, then hover the remaining red marks.
- **Weapon Storage** · Fixed a digit recognition issue that could leave the bar stuck on **Check capacity badge** at 28 / 30.

## Updating

Finish your raid, then choose **Settings → Updates → Update & Restart**. For a manual install, verify the ZIP, extract it to a writable folder and run `LootTracker-1.0.0-rc.188.exe`. Requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

If a tooltip takes longer to settle, the vendor price can still appear first. Shared icons and unreadable counts can leave a raid total marked **Estimated**.

[Compare RC187 and RC188](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.187...v1.0.0-rc.188) · [Join Discord](https://discord.gg/RTkhmy8ZMt) · [Support development on Ko-fi](https://ko-fi.com/wigbolt)
