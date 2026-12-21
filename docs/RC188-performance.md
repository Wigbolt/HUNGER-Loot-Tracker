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

## Recognition and remaining limits

- Through `a2463ea`, 28 recordings produced 1,223 matching panel observations across 4,940 sampled frames. Matching includes 608 frames with unknown slots. Equal output does not imply perfect recognition.
- The follow-up fix in `c116e5e` was checked separately on 195 samples of a gear-hover sequence. The tracker held the prior inventory through covered frames and registered the next Toy Doll pickup for 172 copper. An off-screen window test checked that the bid stayed in front without moving.
- A separate Weapon Storage check reproduced a rejected 28 / 30 badge. After adding a second digit shape for 8, both passes read 28 / 30 and returned 28 weapons. A covered digit still fails validation.
- The release includes the final gear fix. The full 28 recordings were last compared before that fix. The measurements above describe individual development steps. There is no measured game FPS improvement or new live AMD result.

[Back to HUNGER Buddy](../README.md)
