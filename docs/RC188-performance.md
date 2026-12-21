# RC188 performance notes

**What changed for players?** Buddy spends less time waiting for the next check when another price is ready to appear. During a stash scan, the bar can update as soon as the scanner finishes. The normal scan interval while walking stays the same.

## From recognition to a price

We supplied item observations to the Windows price window and timed the next confirmation and paint. Each case ran 32 times per build after warmup. We repeated the old build last to check whether the difference persisted.

| Container event | Before median | After median | Before p95 | After p95 | Old build repeated, median |
| --- | ---: | ---: | ---: | ---: | ---: |
| First readable item | 32.1 ms | 32.0 ms | 45.0 ms | 32.6 ms | 32.0 ms |
| Another item appears | 77.0 ms | 29.3 ms | 93.3 ms | 45.4 ms | 76.6 ms |
| A different slot replaces the last price | 77.8 ms | 29.9 ms | 93.5 ms | 45.8 ms | 77.2 ms |
| An interrupted read becomes usable again | 78.7 ms | 31.3 ms | 94.1 ms | 46.2 ms | 78.6 ms |

Builds `a73f57b` and `8e320c3`. The timer starts with a usable observation and ends after the off-screen window updates. It excludes game rendering, waiting for the first capture and monitor presentation. Buddy can schedule up to two early checks without progress. A new confirmed item renews that allowance. The test with 32 alternating observations showed no false labels.

## Stash feedback

| Scenario | Median before → after | p99 before → after |
| --- | ---: | ---: |
| Change to stash bar update | 207.75 → 113.38 ms | 386.07 → 290.19 ms |
| Marked Jacques Folly Key to confirmed bar | 482 → 194 ms | 580 → 292 ms |

The first test compared `c3f320f` and `5045ade` with the Windows stash bar. The second compared `5045ade` and `dac0ee2` from the first check with the tooltip already visible to Windows composition. It repeated one General Storage example with shared key artwork. Both readings still have to agree. These tests cover different actions and their savings cannot be added together.

## Scanner work compared with RC187

Windows x64, Ryzen 7 9800X3D, .NET SDK 10.0.405, Release builds, game closed. The baseline `c565aae` has the same production code as the public RC187 tag. We compared it with `be73e14`, the first optimization build. Two runs per build in alternating order. Each repeat test used 40 warmups and 240 measured iterations per run.

| Work | RC187 median | Early RC188 median |
| --- | ---: | ---: |
| 10 repeated icons | 0.283 ms | 0.070 ms |
| 50 stack counts | 0.134 ms | 0.026 ms |
| 50 scaled stack counts | 0.214 ms | 0.026 ms |
| 16:9 stash frame | 3.254 ms | 2.618 ms |
| 16:10 stash frame | 2.495 ms | 1.807 ms |
| 32:9 stash frame | 3.666 ms | 2.765 ms |

Repeated inputs benefit from reuse. A whole frame includes other work. The initial benchmark also showed a slower first price animation (10.81 → 11.02 ms). In a later replay comparison, p99 panel processing rose from 28.93 to 30.54 ms between `8e320c3` and `a2463ea`. One replay per build cannot establish the cause.

## First inventory and container feedback

From the first available panel image through the second reading, drawing and Windows composition. The earlier timer settings were reproduced in the same binary. All 240 trials required two reads. This excludes the time between your input and the first usable image.

| Step | Median before → after | p95 | p99 |
|---|---:|---:|---:|
| Inventory first read | 4.92 → 4.91 ms | 5.25 → 5.37 | 23.34 → 23.28 |
| Starting value confirmed | 137.39 → 62.54 ms | 157.41 → 81.07 | 169.19 → 87.34 |
| Inventory through composition | 140.94 → 66.34 ms | 161.07 → 85.33 | 172.30 → 89.86 |
| Container first read | 11.83 → 11.77 ms | 12.96 → 12.28 | 26.73 → 26.77 |
| Prices confirmed | 105.16 → 89.49 ms | 117.53 → 99.81 | 127.52 → 128.28 |
| Container through composition | 108.39 → 93.96 ms | 121.39 → 104.33 | 130.80 → 132.21 |

In `8103c12` Buddy requests a one-time 45 ms interval instead of 118 ms for the initial inventory follow-up, and 35 ms instead of 65 ms for the first new container price. A later timer test (`14a4c2a` → `a73f57b`, 64 pairs) reduced median confirmation wait from 47.34 to 31.43 ms. After Ctrl+clicking the final item the median wait for the next check barely changed (31.76 → 31.59 ms), while p95 improved from 78.62 to 47.74 ms.

## What happens before a scan

A Windows timer experiment compared `e4c6da6` with `34b91ab`. Each scenario used 36 pairs with simulated notifications arriving exactly at the state change. These figures measure the wait for a check only. They exclude capture, item recognition, drawing and real Alt+Tab behaviour.

| Simulated event | Median wait before → after | p95 before → after |
|---|---:|---:|
| Inventory opens | 80 → 32 ms | 160 → 33 ms |
| Inventory closes | 76 → 16 ms | 128 → 16 ms |
| Container opens | 64 → 32 ms | 144 → 32 ms |
| Container closes | 32 → 16 ms | 80 → 32 ms |
| Game loses focus | 64 → 16 ms | 160 → 16 ms |
| Game regains focus | 96 → 16 ms | 144 → 16 ms |

Windows can deliver notifications early, late or not at all. The regular timer wins if it is due sooner. Duplicate requests are combined and cursor requests are rate limited. Early notifications can cost additional checks without improving the slowest cases.

## First draw and repeat work

| Isolated graphics task | Median before → after | Saved |
|---|---:|---:|
| Create window and renderer on a prepared graphics device | 20.737 → 4.745 ms | 15.992 ms |
| First HUD through desktop readback | 64.604 → 17.127 ms | 47.477 ms |
| Test start through first HUD, including preparation | 359.449 → 313.712 ms | 45.737 ms |
| First bitmap upload | 1.245 → 0.278 ms | 0.967 ms |
| First paint | 7.796 → 6.331 ms | 1.465 ms |
| First slide | 9.150 → 7.728 ms | 1.422 ms |
| Median slide per process | 2.582 → 2.378 ms | 0.204 ms |

The graphics comparison used 24 pairs. Buddy can reuse graphics resources on the same GPU and prepare the bitmap before the first slide. Preparation took an additional 2.12 ms and reserved about 2.23 MiB for a 1006 × 580 bitmap. The first window show was essentially unchanged (6.242 → 6.243 ms). In a broader desktop replay the median across all panels was also nearly unchanged (14.70 → 14.73 ms). In the cold run p99 rose from 83.63 to 85.82 ms.

An earlier step aligned icon templates and prepared the animation code. In that separate comparison, ten changing icons went from 0.1056 to 0.1024 ms and the first slide from 10.90 to 9.11 ms. The changing-icon difference amounts to just 3.2 microseconds per ten. The early build had regressed by 2.35% on changing icons.

## Storage memory and trade-offs

| Opening a stash pixel buffer | Median | p95 | p99 |
|---|---:|---:|---:|
| Allocate on demand | 2.720 ms | 3.764 ms | 4.295 ms |
| Prepare ahead of time | 1.950 ms | 2.176 ms | 2.401 ms |
| Reuse on reopening | 1.753 ms | 1.885 ms | 1.965 ms |

These are buffer timings only. After three consecutive Château indications, preparation can run in the background when enabled and focused. An unused prepared buffer expires after about 60 seconds. A recently closed buffer can be reused within 30 seconds. Each can retain about 14.1 MiB at 1440p. Opening storage never waits for preparation, so two buffers may briefly coexist.

A separate direct-buffer experiment compared four alternating pairs per aspect ratio. Median processing changed from 2.801 to 2.633 ms on 16:9, 1.691 to 1.807 ms on 16:10 and 2.969 to 2.641 ms on 32:9. The 16:10 median regressed even though p99 improved from 26.866 to 25.294 ms. All 54 + 131 + 35 images matched, including three rejected images. These tests exclude acquiring and drawing the source.

## Visual checks and limits

- **Crafting.** First-click processing fell from 5.20 to 3.05 ms and second-click processing from 1.76 to 1.27 ms. The slowest second click rose from 3.11 to 3.38 ms. The animation layer disappeared before painting finished in 6/6 original DirectComposition trials and 0/6 after the fix.
- **Offers.** A simulated bid on a Tortoise Shell recording appeared on sample 6 instead of 8 with 125 ms sampling. The vendor price appeared on sample 6 in both. The 250 ms sample difference is specific to this experiment. Separate windows may still reach the monitor on different frames. Missing bids and early exits showed no ribbon. If the card cannot be measured, the price can appear alone after an additional 120 ms wait.
- **Pickup.** A Longboy replay cleared the label during the first confirmed empty scan in 10/10 runs versus 5/10. The extra delay after that scan averaged 133.3 → 0 ms. This excludes time waiting for the first empty scan.
- **Transient errors.** The Latch Hook and Burgundy Ragout checks use synthetic artwork and the reported name sequences. They cover an empty slot, a click, a quantity change, different artwork, a persistent replacement, a second conflict and an expired reference. The four-slot case also checks the neighbouring label count. A live repeat is still needed.
- **Verification scope.** Earlier builds passed a 10,000-transition stress run and 1,200 UI cycles. The final flicker change has targeted coverage only. No cumulative end-to-end speedup is inferred from these separate comparisons.


## Recognition and remaining limits

- Through `a2463ea`, 28 recordings produced 1,223 matching panel observations across 4,940 sampled frames. Matching includes 608 frames with unknown slots. Equal output does not imply perfect recognition.
- The follow-up fix in `c116e5e` was checked separately on 195 samples of a gear-hover sequence. The tracker held the prior inventory through covered frames and registered the next Toy Doll pickup for 172 copper. An off-screen window test checked that the bid stayed in front without moving.
- A separate Weapon Storage check reproduced a rejected 28 / 30 badge. After adding a second digit shape for 8, both passes read 28 / 30 and returned 28 weapons. A covered digit still fails validation.
- The release includes the final gear fix. The full 28 recordings were last compared before that fix. The measurements above describe individual development steps. There is no measured game FPS improvement or new live AMD result.

[Back to HUNGER Buddy](../README.md)
