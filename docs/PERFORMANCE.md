# Performance reference

Numbers are milliseconds inside Buddy. There is no game frame-time capture in this reference. Use separate PresentMon or CapFrameX data for game performance.

## Field observations

NVIDIA 2560 × 1440, 280 Hz, Always, DirectComposition. Independent raids, differing loot and scene duration. The run suffix selects the local folder under outputs/RCxxx/raid-*. Earlier summary peaks use the rounded Run log. RC163 uses the individual panel distribution.

| Build and run | Accepted first baseline | Container scans | Peak container |
| --- | ---: | ---: | ---: |
| RC159 002554-adcd | 46.08 | 2,009 | 23.19 |
| RC160 005047-eaf1 | 22.849 | 774 | 24.10 |
| RC161 011619-e2a6 | 11.926 | 876 | 21.78 |
| RC162 014947-9d1a | 15.385 | 1,500 | 25.01 |
| RC163 020741-bb70 | 10.062 via container | 423 | 23.438 |

RC163 first full inventory opening took 7.505 ms including 3.211 ms of actions. It followed the accepted container baseline. Comparing its duration directly with an inventory-first baseline would be misleading.

| RC163 group | n | Median | P95 | P99 | Max |
| --- | ---: | ---: | ---: | ---: | ---: |
| Raid idle | 694 | 2.244 | 5.360 | 6.751 | 9.698 |
| Container | 423 | 4.140 | 9.122 | 15.551 | 23.438 |
| Repeat inventory | 11 | 2.882 | 6.917 | 6.917 | 6.917 |
| Price processing | 423 | 0.219 | 3.472 | 10.132 | 21.224 |
| Stable prices | 200 | 0.208 | 0.658 | 1.202 | 16.681 |
| Exclusive Hover stage, selected trace rows | 23 | 0.0032 | 0.0548 | 1.1692 | 1.1692 |

One inventory reopen took 6.310 ms. Hover rows are biased towards traced ticks and exclude other tooltip work. The test binary used for field play may predate the final launcher copy. One Hub fallback appears after active play. Avoid averaging group percentiles.

## Public tag replay

Five fresh processes per condition, alternating cold and prepared. Each reads 1,062 frames at simulated 125 ms steps. 31 inventory and 361 container observations per process. Grid detection and the second offscreen price pass are timed separately. The second pass includes the synchronous Update call. It disables live hover and uses a neutral cursor. The separate first-hover test checks visibility while resizing. Paint completion cannot identify the monitor presentation instant.

| Scenario | n per condition | Cold median / P95 | Prepared median / P95 |
| --- | ---: | ---: | ---: |
| Inventory recognition after consecutive inventory frames | 145 | 0.429 / 8.828 | 0.441 / 5.922 |
| Container recognition | 1,805 | 0.512 / 1.169 | 0.515 / 1.072 |
| Price through paint | 1,805 | 0.172 / 2.275 | 0.171 / 2.213 |
| Visible unchanged signature | 935 | 0.157 / 0.316 | 0.157 / 0.304 |
| First visible price | 5 | 8.483 / 8.654 | 8.321 / 8.591 |

Prepared median allocation per price update was 9,008 bytes. Median price pass CPU was 687.50 ms including cached input reads. Median process peak was 140.04 MiB. The highest sampled counts were 74 GDI objects, 27 USER objects and 475 handles across the prepared runs. Polling every 50 ms can miss short peaks. No long-run leak conclusion follows.

Five inventory fixture launches measured a 293.829 ms median from Init through the prepared export and action setup. First synthetic display cost 6.343 ms and first action show 2.267 ms. Subsequent 200 action shows had median 1.019 ms. Desktop probes open a new device each process. Five first reads had median 118.198 ms. Of the subsequent 500 reads, 131 performed a Map. Their median queue, Map and total were 0.0134, 0.177 and 0.3425 ms. The number of fresh desktop frames depends on activity. The static G fixture committed and uploaded once with zero scans. F hid the HUD and mapped once. Inspect raw rows and summary.csv for tails.

## Comparison rules

Use individual observations, nearest rank, identical video and hardware. Alternate control and candidate in at least five pairs for both preparation modes. Investigate relative increases over 5% for median, P95, CPU, stable memory or hot-path allocations and over 10% for P99. Investigate any recognition difference, unexpected GDI use or visual regression. Repeat outliers under controlled load. Do not silently drop first reads, compare sparse tails as robust estimates or make hardware timings a CI gate.

For live validation record NVIDIA 2560 × 1440 at 280 Hz with recording on and off. Also test RX 9070 XT, 5120 × 1440, FreeSync, 120 FPS cap, borderless. Keep the route constant across E (closed), F (DXGI hidden), G (static HUD), A/B (DXGI with composition/legacy) and C/D (GDI with composition/legacy). Keep same-boot integer QPC, PresentMode, average FPS, 1% and 0.1% lows, P95/P99/P99.9 and counts over 16.67 and 25 ms. See scripts/Compare-ScanFrames.ps1. No Radeon or stretched-mode sign-off yet.
