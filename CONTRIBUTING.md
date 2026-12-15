# Contributing to HUNGER Loot Tracker

Start with [the setup guide](work/Source/README.md) and [security notes](SECURITY.md). Use a supported Windows x64 display and default game UI scaling.

## Report a problem

Search existing [issues](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues) first. Include the version and resolution from **Help and support → Copy setup**, what you did, and the values you expected and saw. For an inventory mismatch, say whether you changed bags and whether opening Tab fixed it.

Review anything you attach. Crop out names, chats, paths and other windows. A short excerpt around the event is usually enough. Please do not attach full run folders, fonts, game files or proprietary source.

## Build and test

Use Windows x64, Git, PowerShell and the .NET Framework 4 compiler. From the repository root run

```powershell
.\work\Source\build.cmd
.\tests\Smoke.ps1 -Exe .\work\Source\LootTracker-1.0.0-rc.48.exe
.\tests\RaidChecks.ps1
```

The smoke check validates the compiled assembly, references and embedded data. It does not open HUNGER. For UI changes, test the affected flow on 1440p and report which other resolutions were simulated or tested on hardware. Check that a pickup followed by opening Tab never counts twice. Include an empty or uncertain reading as well as a successful one.

Keep pull requests scoped. Describe the original symptom and how to reproduce the fix. Contribute only material you can share under the applicable license. Original code is GPL-3.0-only. Leave binaries, personal diagnostics and unrelated assets out of patches.

## Optional FPS comparison

Use the Intel PresentMon console executable with v1 metrics support (tested CSV format from 2.6.1). Start HUNGER and pick a repeatable scene. Close the tracker for the baseline, then launch it for the second capture. Return to the game within eight seconds each time. Keep resolution, frame cap, camera and inventory state identical. Each recording lasts 30 seconds.

```powershell
.\scripts\Measure-Fps.ps1 -PresentMonPath .\PresentMon.exe -Label Baseline
.\scripts\Measure-Fps.ps1 -PresentMonPath .\PresentMon.exe -Label Tracker
.\scripts\Measure-Fps.ps1 -BaselineCsv <first-file> -TrackerCsv <second-file>
```

Replace the last two paths with the printed CSV paths under `%LOCALAPPDATA%\HungerLootTracker\Benchmarks`. The script uses the busiest HUNGER swap chain. The 1% low is 1000 divided by the mean of the slowest 1% of frame intervals in milliseconds. Repeat both captures to check for scene variation.
