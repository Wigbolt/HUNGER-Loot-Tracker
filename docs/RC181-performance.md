# RC181 performance and validation

[Back to the README](../README.md#performance)

## What the public release comparison covers

Eight rounds on Windows 10.0.26300, GeForce RTX 5080, 2560 × 1440, .NET SDK 10.0.405. The desktop tests ran with HUNGER and the normal launcher closed. Each build occupied each position twice. The measured candidate was 2649b87. The release documentation changed afterwards.

| Median across eight rounds, ms | RC163 | RC179 | RC180 | RC181 |
| --- | ---: | ---: | ---: | ---: |
| First inventory calculation | 6.443 | 7.103 | 7.044 | 6.923 |
| Repeated calculation, P50 | 0.071 | 0.072 | 0.071 | 0.071 |
| Reopen inventory buttons, P95 | 1.564 | 1.615 | 1.520 | 1.533 |
| Recognize ten icons, P95 | 0.431 | 0.436 | 0.432 | 0.429 |
| Draw six price bars, P95 | 0.339 | 0.319 | 0.312 | 0.316 |
| Repeated calculation, P95 | 0.100 | 0.109 | 0.099 | 0.120 |
| First inventory buttons | 2.266 | 2.398 | 2.314 | 2.275 |
| Reopen inventory buttons, P50 | 1.050 | 1.105 | 1.063 | 1.085 |
| Copy inventory image, P95 | 0.470 | 0.470 | 0.469 | 0.468 |
| Recognize ten icons, P99 | 0.475 | 0.464 | 0.462 | 0.459 |
| Draw six price bars, P99 | 0.416 | 0.410 | 0.386 | 0.392 |

The inventory harness supplies 16 items, times the initial calculation and measures 40 repeats in each process. Showing action buttons is timed separately. The other tests use 20 warmups and 200 measured samples per process. Drawing uses an in-memory surface. Each table cell is the median of eight round results, including the percentile rows. Lower times are better.

### First inventory calculation by round

| Round | RC163 (ms) | RC179 (ms) | RC180 (ms) | RC181 (ms) |
| --- | ---: | ---: | ---: | ---: |
| 1 | 6.5162 | 7.6704 | 7.6013 | 6.8633 |
| 2 | 6.3574 | 7.279 | 7.048 | 6.9536 |
| 3 | 6.7518 | 7.0964 | 7.0551 | 7.0657 |
| 4 | 6.4641 | 7.4214 | 8.2408 | 6.9357 |
| 5 | 6.421 | 7.0752 | 7.0409 | 6.9097 |
| 6 | 6.5166 | 7.1087 | 7.006 | 6.9152 |
| 7 | 6.35 | 6.9643 | 7.0162 | 6.8671 |
| 8 | 6.3391 | 6.9565 | 6.9584 | 6.9302 |

RC181 was 7.45% slower than RC163 by the median of paired first-call differences. This was the only review flag across 54 comparisons. The gap was already present in RC179. Repeat P95 also rose by about 0.02 ms, exceeding the threshold in five of eight rounds. The suite flags a cost increase above 5% in at least 80% of rounds, with a 10% threshold for P99. Small samples and local desktop load limit precision.

To repeat the comparison, use a Windows checkout of the RC181 tag with full history, PowerShell 7.2+ and the .NET 10 SDK. Close Buddy and HUNGER. Keep the desktop idle while test windows appear.

~~~powershell
./scripts/Test-Local.ps1 -Rounds 8
~~~

See [the runner](../scripts/Test-Local.ps1), [inventory harness](../tests/InventoryBenchChecks.cs) and [drawing and recognition harness](../tests/LocalPerf.cs). The runner writes individual samples, first-display.csv, rounds.csv and comparison.csv under outputs/regression.

## How crafting changed during development

Five alternating fresh-process pairs per condition used the same four-slot synthetic sequence. Between the RC171 hotfix (286134a) and RC172 (261a91d), revisiting a cached preview avoided a bitmap rebuild on all five returns. Median time fell from 10.4375 to 0.3941 ms. The first hover changed from 23.8241 to 23.6892 ms.

RC173 reused scaled icons and prepared some work before the first hover. The trade-off is visible below. Preparation and hover were timed separately.

| Median per operation | RC172 | RC173 |
| --- | ---: | ---: |
| Preparation | 37.5690 ms | 40.8225 ms |
| Cold first hover | 22.9322 ms | 22.8808 ms |
| First hover after preparation | 17.9532 ms | 14.5386 ms |
| Material switch after preparation | 2.3609 ms | 1.0641 ms |
| Managed bytes in first crafting draw after preparation | 109,536 | 15,752 |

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
