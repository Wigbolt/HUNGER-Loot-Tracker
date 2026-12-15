# Security and privacy

## Reporting a concern

For a security vulnerability, use [private vulnerability reporting](https://github.com/Wigbolt/HUNGER-Loot-Tracker/security/advisories/new) if available. If unavailable, ask [Wigbolt](https://github.com/Wigbolt) for a private channel without disclosing sensitive details. Include the build version, Windows version, impact and minimal reproduction. Please keep private logs, desktop screenshots and exploit details out of public issues.

The project is in pre-release testing. Review the most recent candidate first. No independent audit, signed publisher identity or guaranteed anti-cheat compatibility is claimed.

## Inspect the implementation

| Area in [Loot.cs](work/Source/Loot.cs) | Behavior |
| --- | --- |
| `TickLive`, `CaptureRegion`, `ScanScreen` | Read on-screen pixels. Automatic scans use foreground process names and screen geometry. Ctrl + F8 can capture the primary screen manually. A matching process name does not authenticate a window. |
| `CheckClick`, `RaidReport`, `WndProc` | Observe relevant mouse and modifier state, Escape while the overlay is open, and registered Ctrl + F8 through F11 shortcuts. |
| `WriteLog`, `LogReading`, `Diagnose` | Save timestamps, item readings, stack counts, balances, scan timings and hover positions. Optional crops may show unrelated desktop content. |
| `FinishRun`, `RemoveSavedRun` | Save history and PNG reports locally. Confirmed deletion removes the selected history record and its PNG. Diagnostic files remain. |
| `Clipboard.SetImage`, `Clipboard.SetText`, `Process.Start` | Copy reports, setup details or a project link on request. Open local folders and logs with Windows Explorer or Notepad. Windows clipboard synchronization may copy data across devices. |

Automatic desktop capture and streaming software can include the overlay. A report can reveal loot and play times. Inspect screenshots before sharing them. Do not send an entire diagnostic directory.

## Local files and removal

Open `%LOCALAPPDATA%\HungerLootTracker` in File Explorer. The app keeps settings, digit samples, Logs and Reports here. Manual exports can also be saved at locations you choose. To uninstall, close the tracker and remove its extracted application folder. Back up any reports you want to keep before removing local data. Removing the application alone leaves personal data intact.

## RC30 scan results

**RC30 Windows EXE · 15 December 2026** — [2 of 68 VirusTotal engines flagged this file](https://www.virustotal.com/gui/file/5f0d9522e2a2926a391f0199796365e222e8234ab65e9bfd7bc771ce4193c878/detection). Microsoft reported **Undetected**. CrowdStrike Falcon and SecureAge flagged the file.

### Earlier results

In the initial scan on 15 December 2026, [3 of 69 VirusTotal engines flagged the RC30 EXE](https://www.virustotal.com/gui/file/5f0d9522e2a2926a391f0199796365e222e8234ab65e9bfd7bc771ce4193c878). Microsoft reported `Trojan:Win32/Wacatac.B!ml`. The [Windows ZIP scan](https://www.virustotal.com/gui/file/c492e9409e8fc02de4da0c690576414ab92b7b53f6dda4f795bfe9c363cfbd8e) returned 0 of 66 detections, but VirusTotal said the archive exceeded its limits for scanning the enclosed file.

Microsoft Security Intelligence subsequently closed the submission without further action. Both Defender cloud and client scans reported **No malware detected**. The analyst reported no telemetry indicators for the file. The EXE's final determination still read **Pending** when the case closed. Microsoft did not confirm a false positive or assess the other vendors' findings.

These results apply to `LootTracker-1.0.0-rc.30.exe` with SHA-256 `5f0d9522e2a2926a391f0199796365e222e8234ab65e9bfd7bc771ce4193c878`. Rebuilding from source can produce a different hash.

## Verifying a package

Check the archive and EXE against the release checksums. If either differs, do not launch the file. Do not disable Defender or add exclusions to run this app. If you have concerns, review the source and build locally. A hash distributed alongside a file cannot protect against compromise of the release account itself.
