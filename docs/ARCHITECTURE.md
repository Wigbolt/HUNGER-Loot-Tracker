# RC163 architecture audit

Reference [v1.0.0-rc.163](https://github.com/Wigbolt/HUNGER-Loot-Tracker/tree/1bf3bfdb85ef8d5390a1b2f94b135337272cb5a6). The engineering branch keeps this release's Windows x64, .NET 10 desktop target, resource names and GPL-3.0-only attribution. The audit covers the client repository. No server implementation is required for offline tracking.

## Boundaries that exist today

Tracker.csproj disables default items and compiles work/Source/*.cs into one assembly. Nested directories would silently drop new types. Its Harness property selects test entry points. Tests often reopen Loot to access private members. Changing visibility or moving nested types can break these tests and reflection callers even when the launcher compiles.

Of 67 production C# files, 64 contribute to the partial Loot type. Other roots are CompositionHud and Duplication (also WindowStream). The compiler inventory finds 974 method/constructor declarations and 1,269 field variables. Loot.cs alone contains 325 and 351 respectively in 7,408 text lines. Counts include nested types. Files separate concerns on disk, while most features can still read and write the same form state.

```mermaid
flowchart TD
    Main[Main and Loot form] --> Timer[ScanTick and TickLive]
    Timer --> Scanner[Scanner worker]
    Scanner --> Wide[WideCapture and Duplication]
    Timer --> Live[Live and Calculate]
    Timer --> Prices[UpdatePrices and PriceLayer]
    Prices --> Recipes[RecipePanel and CraftPlanner]
    Live --> HUD[HudComposition and ActionHost]
    HUD --> Surface[CompositionHud or legacy Forms]
    Live --> Report[ReportDetails and DashboardStats]
    Main --> Queue[QueueWatch and WindowStream]
    Main --> Market[MarketSync]
    Market --> Trade[TradingPost and BuddyTools]
    Main --> Updates[Updates and Installer]
```

[Data flow](DATA_FLOW.md) · [Ownership](THREADING.md) · [Tests](TESTING.md) · [Measurements](PERFORMANCE.md) · [Every production file and migration order](REFACTOR_PLAN.md) · [Release checks](RELEASE_CHECKLIST.md)

## Audit findings, in risk order

1. Shared state crosses scan jobs. Batch.bindings are static, scanner caches are thread-local, and UI decisions use the latest generation. Preserve the completion checks before exposing any new frame or asynchronous boundary. Never route a background replay through a live instance.
2. Position math is spread across DisplayScale, ViewLeft, ContainerOffset, split inventory, RaidLayout, RaidScroll, hover probes and price insets. A valid capture size need not be a known raid layout. Audit output identifies 655 possible geometry construction sites, including implicit constructors that may represent other data. Scalar probes also require manual review. Preserve the native tall glyphs.
3. Two ways to show prices coexist. The HUD uses composition and a fallback. Container labels use a keyed WinForms window. Preserve the synchronous resize guard and separate action hit regions. Compare both UI and worker costs before moving work.
4. Timing and recognition depend on ordering. Prime resolves methods by string. FindUpdate looks unused in production but Smoke.cs calls it reflectively. TooltipChecks calls LoadCraftHints. Main is the entry point. Keep all three. No duplicated method bodies of at least 35 tokens were found by exact token comparison. Candidate overlaps include normalization across hover paths, quantity evidence in counters and tooltip OCR, and repeated region calculations. Evidence and rounding differ. Do not merge on resemblance alone.
5. The production inventory contains 114 catch clauses, including 27 with empty bodies. Examples include denied diagnostic writes, UI close races, and broad catches in Loot.cs near 1834 and 3962. Classify cancellation and acceptable missing files separately from corruption or lost state before adding diagnostics. Avoid synchronous logging in the scan loop.
6. Settings, reports and session traces have different write and retention behavior. Style writes use direct file replacement by WriteAllText. Test interruption, malformed content and migration on temporary copies before changing formats. SessionLogs retains the current session plus up to seven previous matching directories. Test in an isolated profile when preserving field evidence.
7. Packaging uses tracked sources. crafting.json and skins.json are conditional embedded resources tracked despite the original ignore rules. Missing either may still compile. Treat deletion as a broken release. A test ZIP retains the old executable name for updater compatibility.

## Evidence

Run the SDK-only inventory described in TESTING. Files and members tables cover production and test C# declarations. References resolves named source symbols in the production compilation. Filter Field rows by target file for shared dependencies. Partial symbols can resolve to their first declaration. The table counts uses, including multiple uses on one line. It cannot infer runtime event order, aliases, implicit calls, reflection, native lifetimes or whether a reference writes. Review rows locate catches, locks and candidate geometry. The audit directory also includes the tracked tag manifest and a script/test index. Keep raw diagnostic and replay files local.

## RC168 update since the RC163 audit

QuantityRules owns the ten catalog exceptions and three calculations previously embedded in Loot. CatalogLimit and CheckedCount came from CatalogRules.cs. DisplayPrice came from the TagPrice.price getter. IsFiveStack is the ordinal lookup shared by the cap policy and the existing pointer guard. These four callable decisions require only System and collections. No Form, Product, bitmap, user settings or raid instance is needed. The private static name set is initialized once and never exposed. The remaining CheckedCount(Product, int) adapter supplies zero for a missing maximum.

| Candidate and input | Output and exceptions | Dependencies, effects and cost | Tests and decision |
| --- | --- | --- | --- |
| Item name and catalog max | Upgrade 1 to 5 only for the ten exact names. Preserve a new catalog cap, null or other spelling. | One ordinal lookup on load, also used in a pointer correction. No mutation. | QuantityChecks, TooltipChecks. Extracted. |
| Observed count and item max | Reject nonpositive and over-limit counts as -1. A missing product or a nonpositive maximum imposes no upper bound. An empty slot normally has no entry. | Hot path, integer comparisons. No allocations per call. | QuantityChecks boundaries, unreadable stress probes. Extracted. |
| Tag quantity and unit price | At least one unit for the label, multiply as Int64. Never turn -1 into a confirmed unit. | Arithmetic only. PaintPrices sums positive quantities only and independently marks uncertainty. | QuantityChecks, RevealChecks. Extracted. |
| No ink, wide slots, singletons | Some readers supply one for a 218 px slot or max one. ReadAmount can return one under four points for items. Coin zero is valid, unreadable coins can be -1. | Pixel evidence, glyph templates, cached counts and badge rules vary by reader. Hot path. | CoinStress, ScalePixels, TooltipChecks. Keep in readers. |
| Covered quantity and prior entry | HoverQuantity may reuse a positive count for the same item, slot and bounds near the counter. PointerQuantity has a narrow false suffix rule. | Requires cursor position, art, timing and on some paths mutation of held flags or maskedReads. | QuantityChecks, HoverContinuityChecks and ContainerChecks. Keep in recognition. |
| Partial slot and confirmed labels | Raw quantity zero can mean no cached read. Confirmed and shown values can differ. The summary tolerates transient uncertainty for up to 450 ms. | ContainerMemory, RevealProgress and prior scan order. Updates display history only. | RevealChecks, last removal and scroll. Keep stateful. |
| Split, merge, transfer, pickup or drop | Count net change once across slots. Missing evidence can defer correction. An unknown lockbox remainder can stay -1. | Baseline, gear, lockbox, click evidence, capacity and pending receipts interact. Mutates raid state. | QuantityChecks, TransferChecks, BagStress and DropStress. Deferred. |

The RC163 counts above remain historical. This phase removes no additional UI types and introduces no copies of slots. Recognition thresholds, capture and scheduling are unchanged.

## RC171 combined audit

Same compiler inventory and production filter as RC164. Counts include nested types. For a reproducible definition of independently testable rules, count method declarations in non-UI domain components compiled without the launcher. Properties and constructors are excluded. Existing helpers inside Loot are outside this metric.

| Measure | RC164 | RC171 |
|---|---:|---:|
| Loot.cs lines | 7408 | 6705 |
| Production C# files | 67 | 85 |
| Files declaring Loot | 64 | 77 |
| Standalone domain components | 0 | 5 |
| Fields | 1269 | 1293 |
| Empty catches | 27 | 23 |
| Geometry constructions | 655 | 657 |
| Independently compilable domain methods | 0 | 25 |

MarketRules (3), QuantityRules (4), InventoryValuation (8), CraftingRules (3) and ReportCalculations (7) compile with the .NET base libraries. They accept numeric inputs, domain data or a price lookup. They do not read launcher controls, capture surfaces or the active raid. History owns aggregate counters, while the caller retains references to the previous and best reports. Dashboard and extraction averages intentionally retain different tie rules.

The 25 method moves in 5945ba1 preserve dependencies. Run the audit tool at that commit with the extra arguments pointing to an extracted 37b7e43 tree and stage 171. The new files still share Loot state. Field and geometry counts increased. Capture and recognition still share display state, and raid transitions still update controls directly. See EXCEPTIONS.md and OWNERSHIP.md for remaining risks.

Future work is grouped by risk. RC172 targets capture boundaries and geometry, RC173 lifecycle and UI ownership, RC174 persistence and recovery, RC175 profiling and CI, RC176 hardware and endurance validation. Do not infer frame delivery from scanner timings.

## RC172 capture and resource boundaries

The reference is 286134a, including empty-container F7 and the stable subtotal. The displayed caption is now Total value, with amount-only layout on narrow single-item summaries. Discovery, uncertain reads and pickup resets retain their RC171 behavior. A subtotal includes priced visible items only. Trader status text uses an offset scaled from y=145 at 1440p. A saved position takes precedence.

DisplayGeometry owns scaling, view extents, container offset, phase alignment and grid conversion. Scaled fallback reads and WideFrame share PhysicalBounds. Native reads keep their original rectangle. RaidLayout selects the relevant anchor for each result region. Display support policy, calibration and UI placement remain separate.

WideFrame implements IPanelSamples. A returned sample may use the same scratch pixels as the next call. PanelRecognition consumes each sample immediately and returns a panel kind. WideFrame owns coverage, prediction, buffer lifetime and copy regions. Pixel classifiers, the scan scheduler and device recovery remain in place. Recognition still depends on Loot pixel helpers.

Each PriceLayer owns up to six recently used crafting bitmaps. Cache keys include filtered row array identity, width, selection and card type. Treat row arrays as immutable and replace them on filter changes. Eviction and layer disposal release the images. A first hover still has to build its card. The cache bounds entry count, not total bytes.

The run and performance headers include the assembly version and module MVID. Identical deterministic builds may share this identifier. It is independent of the user and machine. Use SHA256 for exact packaged artifact verification.

## RC173 state and UI boundaries

Reference 7d31684 includes the delayed tooltip border and RC172 hotfixes.

| State | Owner and inputs | Reset and effect |
|---|---|---|
| Entry evidence | RaidCycle consumes timestamped queue, loading and spawn observations. EntryPhase drives decisions. Status is presentation text. | Interrupt drops a candidate. Replacing the cycle restarts search history. ShowLoading from the background match watcher changes the displayed phase only. |
| Return evidence | ReturnEvidence holds the last positive observation independently of search history. | Two increasing observations at most one second apart confirm. Focus/reset paths explicitly clear it. |
| Active raid | Loot retains autoStart, readyForBag, start, reported, hubPaused, ending, report and pickup state. | Existing reset and finish order preserved. These flags can overlap during recovery, so converting the entire raid to one enum remains deferred. |
| Panels | PanelState describes inventory and container evidence. Trading uses confirmed panel context with the lost-frame guard. | Screen visibility may be false while a container is empty. The trading shortcut still works on the right. |
| Overlay | OverlayPolicy combines panel facts with focus, enabled, locked, preview, raid and mode inputs. | Loot.OverlayVisibility applies the decision and clears visual state on hide. Action buttons have a separate visibility rule. |

The RC173 compiler gate compares ff0a730 to 3ad51f9 with stage 173. Seventeen methods moved to four partial files. Those moves group WinForms responsibilities without eliminating their shared state. RaidEntry and OverlayPolicy are independently compiled without WinForms. Pixel classifiers, automatic result evidence and DXGI scheduling remain unchanged.
