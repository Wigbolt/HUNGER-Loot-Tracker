# Native regression fixtures

`tests/fixtures/native-regression.csv` is a fixed regression subset of previously used TraderFormats inputs. It contains labels and SHA-256 digests of the **derived BMPs**. No recording, screenshot, username or absolute path belongs in Git. There are **zero verified independent hold-out cases**.

Each native size (2560×1440, 1680×1050, 2304×1440, 2560×720) has one positive, one hard positive and one negative. Hard cases cover dense or widely spaced asks, badges and the last labelled frame before a transition. A group is a conservative family for splitting. Multiple frames from a recording never count as independent sources.

| Group | Prior label source | Scope |
|---|---|---|
| T16 | Existing replay captures.csv and negative fixtures | Vendor, rank and asks. A dash means badges are unlabelled. |
| T10-short, T10-full, T10-s, T32 | tests/TraderFormats.csv and the transition rules in tests/TraderFormats.ps1 | Vendor, rank, asks and nonzero badges. Unlisted transitions are legacy negatives. |

These are inherited regression labels. They have no new independent human review. No OCR sales labels, historical HUD values, inferred inventory names or candidate output supply expectations. A negative requires a present, empty result. Missing frames, missing or wrong labelled fields and extra labelled slots fail. Other positive fields remain the responsibility of the full suite.

## Reproduce the local comparison

Use an idle machine with both commits available and separate, fresh output directories. Set `$data` to the private vendor corpus, `$sales` to its sales CSV, `$clips` to the native replay library and `$clip` to one of its videos. The video scripts need a local FFmpeg decoder. Keep the same decoder, corpus and hardware for both sides.

```powershell
$base = '34b37eb9ae93ff55fd1403bcd60fa299a79280bd'
$candidate = git rev-parse HEAD
./tests/TraderFormats.ps1 -Data $data -Sales $sales -Reference $base -Candidate $candidate -TimingPairs 4 -Output "$out/traders"
./scripts/Test-Video.ps1 -Mode Checkpoints -Library $clips -Reference $base -Output "$out/video"
./tests/CheckpointScore.ps1 -Run "$out/video"
./tests/PairedReliability.ps1 -Before $base -After $candidate -Video $clip -Fps 1 -Pairs 4 -DurationMs 9000
./tests/ProfileUpgrade.ps1 -Candidate $candidate
./tests/ScanWindowRaceChecks.ps1
```

Checkpoints samples windows around labelled observations. Check both builds in `checks.csv` even if one fails. A passing window does not certify the full video. Report timing distributions separately for traders and video. Offline playback excludes game frame times and live capture costs.

For continuous playback use `-Mode Full` with the same reference and a new output directory. With the optional private 2560×720 raid frames, run the RaidChecks harness with `--native-anchors <raid-directory>` and then `--false-grid <raid-directory>` in separate processes. The second probe uses a-019.bmp as the background and a-049.bmp as the positive control. It verifies that a misleading header cannot supply items, prices or a raid total.

The scorecard counts distinct clip times separately from decoded frames because two windows can overlap. It checks the original labels independently of the scanner. Only use it with Checkpoints output and the matching version of Recordings.json.

Current trader runs record the input manifest, harness and result digests in builds.txt. Older runs without these links trigger a warning. A digest check detects mismatched files in a local run. It cannot authenticate an untrusted archive.

## Offline check

Run in PowerShell 7.2+ from the repository root. The first command uses only the manifest and synthetic mutations. The second reads an **existing** TraderFormats run and the corresponding local derived fixtures at their original paths. Supply the intended full commit ID separately. Select `-Side before` to check a reference build.

```powershell
pwsh -NoProfile -File tests/FixtureManifest.ps1 -SelfTest
pwsh -NoProfile -File tests/FixtureManifest.ps1 -Run $run -Data $data -Commit $commit -Side after
```

The scorer checks builds.txt, cases.tsv, hashes.txt, each selected BMP and the selected side's JSON. The old hashes file is an unordered membership check. The scorer binds IDs to paths and calculates each digest separately. This is a consistency check on trusted local artifacts. It never builds, starts the app or decodes video. Generate any fresh full run only when idle under the project's existing guards. Keep all existing tests and failure thresholds.

For temporal regression use the existing SHA-256 pins in [ReplaySuite.ps1](../tests/ReplaySuite.ps1) and the separate checkpoints in [Recordings.json](../tests/Recordings.json). Examples are V06 / Death (lockbox and protected value), V07 / Bag (transfer and no duplicate) and V13 / GoldCoin (closed panel at 50,500 ms). Keep the original sampling rates for each suite. This frame subset makes no claim about motion or timing.

## Reserve an independent final set locally

1. Keep a private ledger outside the checkout with recording digest, capture session, source, native geometry, all derivatives, prior access and label provenance. The five proposed reserves already occur in earlier A7 results as X3, X4, X5, X6/X7 and X10. Quarantine those entire sessions and derivatives. Treat unknown provenance the same way.
2. Require new, independently supplied native sessions with documented non-use. Check prior manifests and related captures including remuxes, crops and neighbouring frames. Split by whole session before extracting samples. Keep raw media, hashes, expected answers and paths private. Never pass the reserve to a tuning or reference run.
3. Before scoring, an independent reviewer records frame timestamps, visible positives, genuine negatives and hard transitions per ratio. Verify prices and quantities against separate evidence. Preserve unknowns. Keep OCR, model output and inferred labels explicitly separate. Lock the private manifest, review decisions and scoring rules by digest.
4. Freeze the candidate commit, model, decoder and sampling plan. Only then have the evaluator run the private set once while idle. Report misses, false positives, wrong fields and duplicate transfers by group. Any exposed session becomes regression-only for future tuning. Without that separation report independent coverage as unavailable.
