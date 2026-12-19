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
