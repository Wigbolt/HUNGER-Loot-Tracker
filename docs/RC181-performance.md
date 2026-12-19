# RC181 performance and validation

[Back to the README](../README.md#crafting-performance)

## Crafting previews against RC163

Ten pairs on the same desktop, alternating which build ran first. Each trial launched a fresh test process from the RC163 tag or RC181 commit b8ef0ea. Both used the same test entry point, with no changes to application logic. Window and scanner preparation finished before timing began.

The four slots contained Polished Firing Pin, Sharp Screws, Silver Key and Sharp Screws. The test hovered the first slot twice, switched to the second, crossed the key (no preview), returned to the first, then moved away. It checked that the material previews appeared and cleared. Timing covered selection, setting the panel height, requesting paint and drawing to an in-memory bitmap. It excludes desktop presentation and the game frame rate.

| Median | RC163 | RC181 | Reduction |
| --- | ---: | ---: | ---: |
| First preview | 16.576 ms | 14.353 ms | 13% |
| Material switch | 2.308 ms | 1.043 ms | 55% |
| Return to the first material | 11.718 ms | 1.299 ms | 89% |
| Managed allocation on return | 17,744 B | 4,608 B | 74% |

### Individual timings in milliseconds

| Pair | First RC163 | First RC181 | Switch RC163 | Switch RC181 | Return RC163 | Return RC181 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 16.90060 | 14.08380 | 2.57230 | 1.24500 | 12.26390 | 1.69840 |
| 2 | 16.71300 | 14.57100 | 2.55160 | 1.04570 | 12.62610 | 1.27120 |
| 3 | 15.95590 | 13.94450 | 2.30910 | 1.02540 | 11.87050 | 1.75940 |
| 4 | 16.75140 | 13.99250 | 2.29630 | 1.13230 | 11.48240 | 1.32070 |
| 5 | 17.01800 | 14.29500 | 2.30450 | 1.02970 | 11.25030 | 1.25310 |
| 6 | 16.54250 | 15.03080 | 2.29930 | 1.04820 | 11.57610 | 1.25130 |
| 7 | 16.02390 | 14.44640 | 2.33180 | 1.03260 | 11.45250 | 1.27700 |
| 8 | 16.60870 | 14.41020 | 2.29810 | 1.03980 | 11.86050 | 1.25860 |
| 9 | 16.31690 | 14.97880 | 2.49030 | 1.19620 | 11.50200 | 1.99930 |
| 10 | 16.29590 | 14.20260 | 2.30680 | 1.03390 | 11.86790 | 1.64870 |

## Inventory and drawing against RC163

Eight rounds on Windows 10.0.26300, GeForce RTX 5080, 2560 × 1440, .NET SDK 10.0.405. The desktop tests ran with HUNGER and the normal launcher closed. Each build occupied each position twice. The runner also measures internal builds, which are excluded from these tables. The measured candidate was 2649b87. The release documentation changed afterwards.

| Median across eight rounds, ms | RC163 | RC181 |
| --- | ---: | ---: |
| First inventory calculation | 6.443 | 6.923 |
| Repeated calculation, P50 | 0.071 | 0.071 |
| Reopen inventory buttons, P95 | 1.564 | 1.533 |
| Recognize ten icons, P95 | 0.431 | 0.429 |
| Draw six price bars, P95 | 0.339 | 0.316 |
| Repeated calculation, P95 | 0.100 | 0.120 |
| First inventory buttons | 2.266 | 2.275 |
| Reopen inventory buttons, P50 | 1.050 | 1.085 |
| Copy inventory image, P95 | 0.470 | 0.468 |
| Recognize ten icons, P99 | 0.475 | 0.459 |
| Draw six price bars, P99 | 0.416 | 0.392 |

The inventory harness supplies 16 items, times the initial calculation and measures 40 repeats in each process. Showing action buttons is timed separately. The other tests use 20 warmups and 200 measured samples per process. Drawing uses an in-memory surface. Each table cell is the median of eight round results, including the percentile rows. Lower times are better.

### First inventory calculation by round

| Round | RC163 (ms) | RC181 (ms) |
| --- | ---: | ---: |
| 1 | 6.5162 | 6.8633 |
| 2 | 6.3574 | 6.9536 |
| 3 | 6.7518 | 7.0657 |
| 4 | 6.4641 | 6.9357 |
| 5 | 6.421 | 6.9097 |
| 6 | 6.5166 | 6.9152 |
| 7 | 6.35 | 6.8671 |
| 8 | 6.3391 | 6.9302 |

RC181 was 7.45% slower than RC163 by the median of paired first-call differences. This was the only review flag among the 18 RC163 comparisons. Repeat P95 also rose by about 0.02 ms, exceeding the threshold in five of eight rounds. The suite flags a cost increase above 5% in at least 80% of rounds, with a 10% threshold for P99. Small samples and local desktop load limit precision.

To repeat the comparison, use a Windows checkout of the RC181 tag with full history, PowerShell 7.2+ and the .NET 10 SDK. Close Buddy and HUNGER. Keep the desktop idle while test windows appear.

~~~powershell
./scripts/Test-Local.ps1 -Rounds 8
~~~

See [the runner](../scripts/Test-Local.ps1), [inventory harness](../tests/InventoryBenchChecks.cs) and [drawing and recognition harness](../tests/LocalPerf.cs). The runner writes individual samples, first-display.csv, rounds.csv and comparison.csv under outputs/regression.

## One live RC181 expedition

Sarlat Farm, 11 minutes, NVIDIA, 2560 × 1440. Each row describes a different workload. Price processing is included in container timing.

| Operation | Samples | P50 | P95 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| Raid idle | 3,177 | 2.49 ms | 6.01 ms | 28.98 ms |
| Container | 2,114 | 4.35 ms | 8.17 ms | 26.07 ms |
| Price processing | 2,114 | 0.14 ms | 1.90 ms | 15.59 ms |
| Repeat inventory scan | 57 | 4.66 ms | 10.40 ms | 15.75 ms |

A separate first animated draw took 38.38 ms, including 24.97 ms of preparation. Two raid scans exceeded 25 ms. One lockbox item remained unidentified and the final report was estimated. This single run has no matched control. Radeon 5120 × 1440 with FreeSync still needs a hardware test.

## Regression coverage

The fixed-seed stress suite ran 40 simulated raids covering 2,000 inventory transitions, 2,016 drop and replacement cases, 2,769 coin cases and 1,584 bag and lockbox cases. Of 1,617 icon probes, 1,184 were exact and 433 obscured cases were inconclusive. The stack test left 32 unreadable counts and reported no wrong quantities. [Testing guide](TESTING.md)
