# Contributing to HUNGER Loot Tracker

Start with [the setup guide](work/Source/README.md) and [security notes](SECURITY.md). Use a supported Windows x64 display and default game UI scaling.

## Report a problem

Search existing [issues](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues) first. Include the version and resolution from **Help and support → Copy setup**, what you did, and the values you expected and saw. For an inventory mismatch, say whether you changed bags and whether opening Tab fixed it.

Review anything you attach. Crop out names, chats, paths and other windows. A short excerpt around the event is usually enough. Please do not attach full run folders, fonts, game files or proprietary source.

## Build and test

Use Windows x64, Git, PowerShell and the .NET 10 SDK. From the repository root run

```powershell
.\work\Source\build.cmd
.\tests\Smoke.ps1 -Exe .\work\Source\LootTracker-1.0.0-rc.76.exe
.\tests\RaidChecks.ps1
```

The smoke check validates the compiled assembly, references and embedded data. It does not open HUNGER. For UI changes, test the affected flow on 1440p and report which other resolutions were simulated or tested on hardware. Check that a pickup followed by opening Tab never counts twice. Include an empty or uncertain reading as well as a successful one.

Keep pull requests scoped. Describe the original symptom and how to reproduce the fix. Contribute only material you can share under the applicable license. Original code is licensed under the [HUNGER Buddy Community License 1.0](LICENSE). Leave binaries, personal diagnostics and unrelated assets out of patches.

## Simulate inventory changes

Run the offline stress tests with the same Windows setup as RaidChecks. The default CI run includes 40 simulated raids of 50 actions each. To explore more sequences or reproduce the first failure, run

```powershell
.\tests\RaidChecks.ps1 -Stress -Seed 1001 -Raids 1000
.\tests\RaidChecks.ps1 -Stress -Seed 1001 -Raids 1
```

Use the failing seed from the trace in the second command. Each mixed raid starts from a known balance and stack count. A separate calculation checks net loot after each action. In the trace, 0 means absent, 1 means backpack, 2 means equipped and 3 means lockbox. The mixed test feeds readings into the tracker after recognition. Use video replay to check actual pixels and timing.

### Check visual stability

The stress run also renders catalog icons under tints and obstructions, simulated cursors over hover targets, and quantity digits at 14 resolutions. The icon test allows an obscured icon to remain unknown. The scale test reports unreadable digits and rejects incorrect quantities.

For an optional local check with full-size PNGs, run `.\tests\RaidChecks.ps1 -Screens .\local\screens.txt`. Each line contains a path relative to the manifest, inventory capacity, gold/silver/copper counts and the ordered container contents. Use a trailing pipe for inventory-only frames.

```text
chest.png|5|0,0,26|Bone Char*18,Copper Twine*4
inventory.png|5|0,0,26|
```

This checks the original readings, masks the counter at 252 pointer positions and sizes per item, then verifies recovery. It also checks empty slots, replacements and partial stack removal where possible. Changes affect only the test buffer. Keep screenshots and manifests private and outside Git.

## Replay a local raid

Use the original 2560 × 1440 recording with the inventory visible before looting. Supply a local FFmpeg executable. This runs the scanner from the current checkout without starting the tracker UI or connecting to GitHub. The video stays on your computer. The initial scan uses the bundled digit templates, independent of any locally trained digits.

```powershell
.\tests\Replay.ps1 -Video .\raid.mp4 -FFmpegPath .\ffmpeg.exe
.\tests\Replay.ps1 -Video .\raid.mp4 -FFmpegPath .\ffmpeg.exe -Reference .\outputs\replays\<previous-run>
```

Replace the last path with the folder printed by the earlier run. Reports go into `outputs/replays` by default. Open `report.html` for the comparison, `frames.tsv` for individual panel readings or `summary.json` for automation. The reference must use the same video, decoder, sampling rate and test harness. A failed checkpoint returns a nonzero exit code after saving the results.

The original Raid 009 is identified by its SHA-256 digest and sampled at 8 fps. Its checks include ledger prices, key consumption, stack counts and the last unobstructed inventory before the report. The cursor fixture gives start and end times in milliseconds with x and y coordinates for six known hover intervals. The Gold Coin recording at 8 fps checks belt swaps, plate consumption, container prices and the distinction between seeing gold and receiving it. The optional death recording checks the Apple Pie pickup and lockbox transfer, the death banner and the one-minute result. It writes result samples to `results.tsv`. The optional bag transfer recording checks the purse pickup, equipment swap, lockbox and coin balance. It begins after the initial inventory. Only this SHA-256 profile at 8 fps uses a test baseline from its matching log (five empty slots, Silver Pocket equipped, zero coins). The report ends at the last panel before the death at 00:57. Raw frames and performance measurements retain the later Château visit. Other recordings produce exploratory measurements only. The video is private and is not distributed with the source. CI compiles the replay harness and runs the synthetic raid tests without the recording.

The replay uses the inventory and container recognizers, with the same short-lived label memory and scroll confirmation as the overlay. It does not simulate clicks, mouse movement, popup drawing, foreground handling or real-time scheduling. A brief event can fall between samples. The per-panel scan timer excludes decoding and desktop capture. Run builds separately on an idle machine for comparable timing.

### Build and replay the regression suite

This local command runs both required recordings and up to two optional recordings after a successful build. Set the paths once per PowerShell session.

```powershell
$env:HUNGER_RAID009 = 'D:\Recordings\raid009.mp4'
$env:HUNGER_GOLDCOIN = 'D:\Recordings\goldcoin video.mp4'
.\tests\ReplaySuite.ps1 -FFmpegPath .\ffmpeg.exe
```

Alternatively, pass `-Raid009` and `-GoldCoin` directly. To include the death recording, pass `-Death <path-to-video>` or set `HUNGER_DEATH`. For the bag transfer recording, pass `-Bag <path-to-video>` or set `HUNGER_BAG`. For the container tooltip recording, use `-Tooltip <path-to-video>` or `HUNGER_TOOLTIP`. For the Duo run with the scrolled sling and Epic Key, use `-Duo <path-to-video>` or `HUNGER_DUO`. Add `-CheckInputsOnly` to validate the input hashes and locate FFmpeg without building. Add `-Reference <previous-suite-folder>` to compare each recording with its previous run. Use the timestamped folder under `outputs/replay-suites` that contains `suite.json`. Recordings run sequentially at eight samples per second. A failed replay lets the remaining runs finish and causes the suite to return an error. Each recording has its own HTML report. The regular `build.cmd` and public CI remain independent of private recordings.

### Replay performance

The test executable samples its own Windows process and the FFmpeg child about every half second of elapsed time. The measurement starts just before FFmpeg launches and ends when decoding and scanning finish. It excludes compilation, hashing and report generation. The tracker column includes receiving decoded frames through the pipe, recognition, bookkeeping and test logging. Decoding runs in a separate process. These counters are only compiled into the test executable.

Open the performance section of `report.html` for the CPU and RAM graphs. Expand the table for the reference run. `performance.csv` contains cumulative CPU milliseconds, bytes, managed heap and collection counts. CPU percentages use the entire logical processor capacity. Averages use total CPU time and peaks use intervals of at least 250 ms. Working-set averages are time-weighted. Peak RAM uses the Windows process high-water mark, which can include startup. Private memory is sampled committed memory. Shared pages can be counted in both working sets.

For version comparisons, start with tracker CPU milliseconds per sampled video frame. CPU percentages depend on how quickly the decoder feeds the scanner. The breakdown by panel presence uses only sampling intervals containing exclusively one type of frame. To enforce optional limits, pass `-MaxCpuPercent` for average tracker CPU or `-MaxRamMiB` for peak tracker RAM to Replay.ps1. Both default to zero, which disables the limits. To check a saved run without replaying it, use `.\tests\ReplayReport.ps1 -Folder <run-folder> -MaxRamMiB 200`. The report is saved even if a limit is exceeded.

## Optional FPS comparison

Use the Intel PresentMon console executable with v1 metrics support (tested CSV format from 2.6.1). Start HUNGER and pick a repeatable scene. Close the tracker for the baseline, then launch it for the second capture. Return to the game within eight seconds each time. Keep resolution, frame cap, camera and inventory state identical. Each recording lasts 30 seconds.

```powershell
.\scripts\Measure-Fps.ps1 -PresentMonPath .\PresentMon.exe -Label Baseline
.\scripts\Measure-Fps.ps1 -PresentMonPath .\PresentMon.exe -Label Tracker
.\scripts\Measure-Fps.ps1 -BaselineCsv <first-file> -TrackerCsv <second-file>
```

Replace the last two paths with the printed CSV paths under `%LOCALAPPDATA%\HungerLootTracker\Benchmarks`. The script uses the busiest HUNGER swap chain. The 1% low is 1000 divided by the mean of the slowest 1% of frame intervals in milliseconds. Repeat both captures to check for scene variation.

## Engineering branch

Start with [the architecture audit](docs/ARCHITECTURE.md), [test instructions](docs/TESTING.md)
and [release gates](docs/RELEASE_CHECKLIST.md). Run scripts/Check-Engineering.ps1 on the
RC164 and RC165 engineering snapshots after fetching the RC163 tag. The scope check
intentionally rejects production changes. Replace that gate with the reviewed move
manifest before RC166. The SDK build treats emitted warnings as errors for this check.
Disposal and cancellation suggestions are review prompts. Review existing NoWarn
entries separately. Keep formatting local to edited lines. Use PascalCase for new
types and methods and camelCase for parameters and local variables. Never rename
a persisted key, a reflection target or a resource as a style-only change.
