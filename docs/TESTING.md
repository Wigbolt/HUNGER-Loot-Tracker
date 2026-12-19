# Reproducing the engineering baseline

Use Windows x64, PowerShell 7, .NET SDK 10 (measured with 10.0.405) and the desktop runtime. Use an isolated Windows profile with a real desktop, no active game or launcher, and writable temporary storage. Some tests show temporary windows and use application log paths. Keep optional recordings and logs outside Git. Start in the repository root.

## RC176 recovery and overlay checks

Run scripts/Check-Candidate.ps1 and tests/RaidChecks.ps1 on the Windows runner. The default raid suite also invokes --queue-replay and --connector. The latter compares the center of the connector and its bar at 13 integer offsets using cold and warm caches. It checks the source pixels submitted for composition. It cannot observe exact monitor presentation times or compositing order.

On an interactive Windows test desktop, build Tracker.csproj with -p:Harness=RaidChecks and run RaidChecks.exe --slide with the game closed. This requires a working GPU compositor. Check first presentation from the trimmed viewport, mid-flight repaint, switching focus, reopening and fallback. Keep this hardware check separate from hosted CI.

For the live check, hover a crafting material in the first newly opened container, then move between slots and reopen it. Watch the line from the item to its individual price. Record the first occurrence at native resolution if possible. Note display refresh, scale, overlay mode and local time. Check an ignored match alert, a missed spawn, and a return after normal game restart. Retain the matching run and focus logs privately.

## Repeatable checks

```powershell
./work/Source/build.cmd
$exe = Get-ChildItem ./work/Source/LootTracker-*.exe | Sort-Object LastWriteTime -Descending | Select-Object -First 1
./tests/Smoke.ps1 -Exe $exe.FullName
./tests/Replay.ps1 -BuildOnly
./tests/ReplayResourceChecks.ps1
./tests/RaidChecks.ps1
./tests/RaidChecks.ps1 -Stress -Seed 1 -Raids 40
```

Check external exit codes. Smoke compares the embedded managed assembly with the output from that exact build. A rebuild in another path can differ. The standalone tests compile the same sources with a different entry point. No GitHub token, private Worker or live market request is needed.

| Contract | Existing fixture |
| --- | --- |
| Item identities, quantities, partial coverage | IconPixels, ScalePixels, HoverPixels, ContainerChecks, PriceChecks |
| Starting equipment, pouch, sling, drops and transfers | RaidChecks, TransferChecks, BagStress, DropStress, InventoryStress, CoinStress |
| Prices, slot changes and first hover | PriceChecks, ContainerCraftChecks, TradingChecks, HubChecks |
| Synthetic orders, quantity selection and routes | TradingChecks, BuddyChecks. Keep --market-live separate. |
| Setup and legacy preferences | WelcomeChecks, Smoke, RaidChecks |
| End screens, duplicate results and history | RaidTimeChecks, ReportDetailChecks, DashboardChecks |
| Geometry and lifecycle | LayoutChecks, WideChecks, WindowChecks, MatchToastChecks, StatusSlideChecks |
| Updater version selection, verification and rollback | Smoke, BridgeChecks and the raid suite |

Extra OCR fixtures use LOOT_CRAFT_TESTS and LOOT_TITLE_TESTS directories and BUDDY_GUNPOWDER pointing to the original PNG. OCR suggestions printed during simulation can differ. A green run means the assertions passed. Stress seed 1 includes 2,000 inventory, 2,016 replacement, 2,769 coin and 1,584 bag cases. Retain the 433 inconclusive icons and 32 unreadable stack probes as limitations.

## Inventory and desktop probes

```powershell
$check = Join-Path $env:TEMP ('hb-check-' + [guid]::NewGuid())
dotnet build work/Source/Tracker.csproj -c Release -p:Harness=RaidChecks -o $check
& "$check/RaidChecks.exe" --composition
1..5 | ForEach-Object {
    & "$check/RaidChecks.exe" --inventory-bench > "$out/inventory-$_.log"
    & "$check/RaidChecks.exe" --probe-bench > "$out/probe-$_.log"
}
```

Create $out as an empty absolute results directory first. READY gives initialization ms, export reserve ms and private byte delta. BENCH gives index, cache, snapshot, display, action show and repeated show ms followed by the last four allocation counts. Probe columns are index, status, elapsed ms, queue ms, map ms, maps and bytes. For controls run --bench-controls with LOOT_BENCH=F and LOOT_DXGI=1 or G and 0 in separate shells. Retain normal defaults outside tests.

## Local replay

Set $clip to the authorized recording, $raw to a new temporary BGRA path, $control to the extracted public source archive and $out to the results directory. The private clip SHA-256 is 56128C4A2915803BD78691B37D93717EE509C05958AF466F7636D757E054CD5C. FFmpeg N-92722-gf22fcd4483 produced 15,659,827,200 bytes. Other decoders may round differently.

```powershell
ffmpeg -nostdin -loglevel error -i $clip -an -vf fps=8 -pix_fmt bgra -f rawvideo $raw
./scripts/Measure-Baseline.ps1 -Raw $raw -Out "$out/replay" -Control $control -Candidate $PWD.Path
./scripts/Summarize-Baseline.ps1 -Folder $out -Reference "$out/replay/ref-0-1" | Export-Csv "$out/summary.csv"
```

Use the saved RC164 benchmarks/expected prefix instead of the first control for subsequent checks. It holds normalized expected.tsv and expected.csv. Compare all fields except recognition microseconds and compare price index, change, visibility, label count and total. Exact pixels and live timing require additional testing. Omit Candidate for a baseline. Each run has a new process. Suffix 0 disables optional preparation and 1 enables it. Both include hidden price preparation. Only the staged harness replaces the clock, button and cursor inputs.

## Semantic audit

```powershell
dotnet restore work/Source/Tracker.csproj
dotnet msbuild work/Source/Tracker.csproj -nologo -t:ResolveReferences -p:Configuration=Release -getItem:ReferencePath > "$out/refs.json"
dotnet run --project scripts/audit/Audit.csproj -c Release -- "$out/refs.json" "$out/audit"
```

The inventory uses compiler assemblies shipped with the SDK. It requires no additional package. Never commit the machine-specific reference JSON. See [architecture limitations](ARCHITECTURE.md).

## RC168 quantity compatibility

Run tests/RaidChecks.ps1. QuantityChecks runs 616 explicit combinations and 4,096 deterministic samples from Random(168). The expected digest was captured with the original eb243a4 production code. Each observation appends the effective catalog cap (Int32), validated amount (Int32) and displayed price (Int64), little endian. Do not regenerate the expected digest to silence a mismatch. Run the same fixture against the old source first. The additional tests use actual entry and display paths for an obscured count, split, partial lockbox transfer, merge and drop. The container and failed XP tests remain mandatory.

Use the same reference replay procedure with the RC167 source as Control. Preserve the RC164 expected recognition and label fields. The reveal fix changed paint frequency, so compare timings to RC167. The historical Check-Moves allowlist is scoped to the mechanical RC166 checkout only.

## RC169 isolated input and inventory valuation

Use PowerShell 7 (pwsh on PATH). RaidChecks, Replay, HubPerf and Scenes compile copies under obj with fixture cursor, buttons, modifiers and Escape state. Smoke and the launcher use the original sources. The reveal check covers idle frames and a simulated pickup reset. Review Stage-Input.ps1 when adding input APIs.

Close HUNGER before benchmarking. Replay, paired price runs, HubPerf and stress tests defer during gameplay. Their test executables check again every second and exit 75 on game detection. Discard interrupted runs and rerun manually. Process monitoring itself adds some overhead. Use the same harness for both sides.

Run tests/RaidChecks.ps1 for RC168 valuation compatibility, including held stacks, unknowns, price limits, partial gear and pouch recovery. Save an uncontended gameplay run before collecting new timing comparisons.

## RC170 crafting and price history

RaidChecks compares the catalog at 1, 3, 15, 50 and 999 crafts with RC169 arithmetic. It checks unknown inputs, zero output, large amounts, hidden professions and overlapping pins. Run RaidChecks.exe --book with a PNG destination in an empty folder to compare the recipe screens.

Overlay-prices keeps the latest 128 rows plus up to 64 older detailed price updates at or above the existing price threshold (default 5 ms). Older peaks are ranked by duration, with earlier entries winning ties. The file stays chronological. This is a biased sample, so use the existing aggregate metrics for percentiles. Other traces retain their 128-row window.

## RC172 comparison

Use the RC171 stable subtotal commit 286134a as control with the same private BGRA input and alternating pairs. Run tests/DomainChecks.ps1 for the independent geometry and arithmetic checks. RaidChecks includes an in-memory panel source to verify probe count and order. The existing wide-frame tests verify actual pixels and coverage.

For the isolated crafting comparison set HB_CARDS to an existing empty directory and run RaidChecks.exe --craft-bench. For the control, stage only the same entry point calling its unchanged CheckPriceBreakdown. Compare rows 1 and 5 in hover.txt separately. These exercise the first render and a later return after a different material and a non-material. The replay harness disables hover, so its general scan timings cannot measure this cache. Close HUNGER before benchmarking.

## RC173 paired crafting runs

Reference 7d31684. Use the same PriceBreakdownChecks.cs in an isolated copy of each tree to expose HB_CRAFT_PREPARE. Set it to 0 for cold and 1 for prepared, with a different HB_CARDS output directory for every fresh process. For each of five pairs run both modes, swapping version order each pair. The prepared fixture calls PrepareWindow on the UI thread and waits for PrepareScanner on a worker before timing the first hover. Record preparation separately. This models a completed warmup. A player opening a container during startup may still pay cold costs.

Compare the first, third and fifth detailed samples for initial hover, different material and returning to the first material. ResourceInit is child time. CraftPaint inclusive bytes are managed allocations on the calling thread. They exclude native image storage. Compare the F6 fixture PNGs and run --resource-cycles to check steady resource counts after warmup. The isolated test has no live game frames.
