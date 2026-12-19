# Exception inventory

The references below cover the 27 empty production catches in the RC164 compiler inventory. Counts refer to catches, including separate access and I/O clauses. RC171 keeps the default behavior of optional reads.

| RC164 location | Count | Classification and handling |
|---|---:|---|
| Diagnostics 156, Updates 170 and 291 | 3 | Expected race with closing a window. Skip the late callback. Leave updater recovery unchanged. |
| QueueWatch 477 | 1 | Intentional cancellation on stop. |
| SessionLogs 19 | 1 | Cleanup. A locked older session can remain until a later pruning pass. |
| HubPerformance 112, OverlayBench 29, ScanTrace 52 | 3 | Recoverable telemetry write failures. Omit the sample to avoid recursive logging. |
| Loot 1834 | 1 | Optional font fallback. Broad catch may hide a broken installation. Investigate font loader separately. |
| Loot 3962 | 1 | Potentially hidden log directory failure. RC171 limits exceptions and traces once. |
| Loot 5817, 5829–30 | 3 | Recoverable position reads and writes. Defaults cover invalid coordinates. Broad read catch remains a risk. |
| Loot 6152 and 6155 | 2 | Optional learned digits. RC171 traces access failures once and retains built-in digits. |
| Loot 6662–63, RaidTime 125–26, ReportDetails 206–07 | 6 | Optional history metadata. A missing or locked file leaves the saved report usable with incomplete details. |
| Loot 6934–35, TooltipReader 240 | 3 | Recoverable style or crafting override failure. Use defaults without logging on hover. |
| Timeline 46–47 | 2 | Possible hidden functional failure. Unreadable log can look like an empty timeline. Defer user-facing changes. |
| Welcome 55 | 1 | Potentially hidden setup error. RC171 traces once and keeps defaults. |

The three bounded warnings use Trace listeners, one message per operation per process. No file paths or data are recorded. No new per-scan logging. Capture and update recovery require dedicated fault injection before narrowing their handling.
