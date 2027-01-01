# Security and privacy

## Reporting a concern

For a security vulnerability, use [private vulnerability reporting](https://github.com/Wigbolt/HUNGER-Loot-Tracker/security/advisories/new) if available. If unavailable, ask [Wigbolt](https://github.com/Wigbolt) for a private channel without disclosing sensitive details. Include the build version, Windows version, impact and minimal reproduction. Please keep private logs, desktop screenshots and exploit details out of public issues.

The project is in pre-release testing. Review the most recent candidate first. No independent audit, signed publisher identity or guaranteed anti-cheat compatibility is claimed.

## Data and connections

| Component | Behavior |
| --- | --- |
| Updates | By default the launcher requests public release metadata from api.github.com once at startup. Updates → Check now repeats the request. GitHub receives normal connection information such as your IP address and the app name. No account, game data, screenshots or logs are sent. Only an explicit click opens the project release page in your browser. |
| Atlas | The Discord and Ko-fi buttons open their respective websites in your default browser only when clicked. The launcher sends no game data to either site. |
| DailyCatalog, QuestMaps | Opening Quests with tracking enabled can request public daily titles from HUNGER Companion. Viewing a mapped objective or opening a map requests a zone image even during manual browsing. The service receives normal connection details including your IP address. These requests contain no screenshots or progress. Disable in-game quest tracking and avoid opening Quests to prevent both requests. |
| MarketSync | By default the app requests grouped prices over HTTPS from the HUNGER Buddy Cloudflare Worker at startup and every five minutes. Cloudflare sees normal connection details including your IP address. No token, inventory or hover data is sent. Disable Market data in Trading Post settings to stop these requests. Companion links can include the item ID and market side. |
| Installer | Only **Update & Restart** downloads a release. HTTPS redirects are restricted to GitHub and its release asset hosts. The client reads release metadata by repository ID, checks the Wigbolt download path, limits both ZIP and EXE to 128 MiB and verifies the ZIP against the SHA-256 digest from the GitHub API. It extracts only the exact versioned EXE. This trusts the repository and GitHub. It does not authenticate a publisher independently. The EXE keeps its original path and the previous version is retained as a .bak file. |
| `TickLive`, `CaptureRegion`, `ScanScreen` | Read on-screen pixels. DXGI desktop duplication can acquire full display frames in memory. Buddy reads selected regions based on which panel or scene it expects. Local scan timings are recorded in `Logs\\Overlay-performance.txt`. The tracker also uses Windows screen copies for individual areas and fallback capture. Automatic scans use foreground process names and screen geometry. Ctrl + F8 can capture the primary screen manually. A matching process name does not authenticate a window. |
| QueueWatch, WindowStream | After detecting a queue, the tracker can capture the previously identified game window while it is in the background. Match alerts are enabled by default. After a match alert, the game-window check can continue for up to three minutes to identify the map and spawn. These frames stay in memory and are discarded. Turn off **Match alerts after Alt+Tab** in Settings to disable this capture. Clicking an alert requests focus for the original game window after checking its process ID and name. |
| `CheckClick`, `RaidReport`, `WndProc` | Observe relevant mouse and modifier state, Escape while the overlay is open, and registered Ctrl + F8 through F11 shortcuts. |
| `WriteLog`, `LogReading`, `Diagnose` | Save timestamps, item readings, stack counts, balances, scan timings and hover positions. In Settings, screenshot capture is opt-in per session. Diagnostics retains up to four recent scan panels in memory for up to 60 seconds and can save images on Ctrl + F10 or repeated recognition failures. Images may show overlapping windows. |
| `FinishRun`, `RemoveSavedRun` | Save history and PNG reports locally. Confirmed deletion removes the selected history record and its PNG. Diagnostic files remain. |
| `Clipboard.SetImage`, `Clipboard.SetText`, `Process.Start` | Copy reports, setup details or a project link on request. Open local folders and logs with Windows Explorer or Notepad. Windows clipboard synchronization may copy data across devices. |

Automatic desktop capture and streaming software can include the overlay. A report can reveal loot and play times. Inspect screenshots before sharing them. Do not send an entire diagnostic directory.

## Local files and removal

Turn off **Settings → Updates → Check GitHub at startup** for future launches. To prevent even the first check, create an empty file named `updates-off` in `%LOCALAPPDATA%\HungerLootTracker` before launch. The app does not download or install updates automatically.

Open `%LOCALAPPDATA%\HungerLootTracker` in File Explorer. The app keeps settings, digit samples, Logs and Reports here. Manual exports can also be saved at locations you choose. To uninstall, close the tracker and remove its extracted application folder. Back up any reports you want to keep before removing local data. Removing the application alone leaves personal data intact.

## Verifying a package

Scan results apply only to the exact file hash tested. Independent builds can have different hashes.

Check the archive and EXE against the release checksums. If either differs, do not launch the file. Do not disable Defender or add exclusions to run this app. If you have concerns, review the source and build locally. A hash distributed alongside a file cannot protect against compromise of the release account itself.


## Trading Assistant and community prices

By default, Buddy saves visits in `%LOCALAPPDATA%\HungerLootTracker\TraderHistory`. Each local file can include the visit time, trader, reputation rank, restock time, stock and offers for visible inventory, equipment and toolbelt items. These are quotes, not completed sales.

On the first Trading Assistant screen, **Share trader prices** is checked. **Continue** and the **×** in the title bar both save the current choice. If checked, Buddy starts reading community prices and sharing eligible new visits only after the choice is saved. Uncheck it before either action to stay local. No account or key is needed.

Opening the screen alone never enables sharing. If Buddy stops before you choose or cannot save the choice, sharing stays off. A saved **Off** choice skips this screen on later launches.

Change your choice in **Settings → Trading Post → Community prices** and select **Apply**.

If two game accounts use this PC, choose **Main** or **Second** under **Settings → Trading Post → Trader profile** and save before visiting a shop. Each profile has its own local prices and reputation. Second uses the sibling folder `TraderHistory-2`. Switching is manual. Both profiles share the community preference and installation ID.

- **Off** uses only local trader history. Buddy stops community price requests.
- **Read community prices only** downloads matching quotes without sending an installation ID or visits.
- **Read and share new trader prices** also submits eligible new visits over HTTPS. Reports include trader, rank, restock time, public shop offers (hashed item codes, quantities and prices), and a price factor calculated locally from bids when available.

When you choose sharing, Buddy creates a random installation ID. The ID stays on your PC. Each report includes a code derived from that ID and the trader name, so repeat reports for that trader can be linked and counted once. This is pseudonymous. Cloudflare processes network information such as your IP address. The reporting database does not store IP addresses. The feature never sends screenshots, searches, inventory lists, individual inventory bids or visits from before you opted in.

Buddy queues one eligible report per trader and reputation rank in `TraderCommunity/pending.json` before sending. If the connection fails, Buddy retries while running, including after a restart. A more complete scan can add missing shop prices or a price factor for the same restock. Buddy sends reports separately and stops retrying 10 seconds before the trader restocks. Reports queued by an older build keep their original 30-minute limit. Switching to read-only or Off cancels retries and clears the queue. If local storage is unavailable, queued reports may be lost when Buddy closes.

Buddy keeps the latest confirmed prices in `TraderCommunity/quotes.json` until each trader restocks. An outage, an empty reply or a restart leaves still-valid prices available. New observations update the matching trader, rank and item. Conflicting reports withdraw the affected estimate. Off clears the cache. Local trader comparisons stay available.

Community estimates require two matching sources. Every two minutes the service checks for matches and removes raw reports that have reached six hours or the trader's restock. The RC192 service update keeps confirmed prices without source IDs until restock and ignores timers outside the confirmed cycle. It requires a separate server rollout. Buddy checks for updates every five minutes during play and normally hides prices five seconds before restock. When a successful refresh omits a shop, its prices can disappear up to five seconds earlier to allow for timer corrections. Turning sharing off does not retract reports already sent. The separate Trading Post market data setting is unchanged.

To remove local data, close Buddy and delete the visits you want to clear from `TraderHistory` (Main) or `TraderHistory-2` (Second). Removing the `TraderCommunity` folder resets the choice and local ID. Previous private test keys and preferences in `TraderPilot` are ignored.
