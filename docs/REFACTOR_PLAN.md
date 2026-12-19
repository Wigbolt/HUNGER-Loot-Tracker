# Incremental migration map

Stay on the local engineering branch. Each row is a review boundary, not a requirement to create a new class. The RC numbers are prospective milestones. Split each risky step into one commit per responsibility. Build, run the focused fixture, then run the full suite and the replay comparison before accepting a move. Revert that commit on unexplained differences. Never combine a move with a new algorithm.

## RC166 mechanical sequence

Loot.cs line anchors refer to v1.0.0-rc.163. Move whole method declarations only. Use audit/members.tsv for exact declarations. Keep field initializers, nested types, assembly metadata, designer state and constructor event ordering stationary.

| Start around | Candidate methods | Destination and gate |
| --- | --- | --- |
| 284 | Init and catalog helpers | Loot.Startup.cs after resource and smoke checks |
| 900 | DisplayScale, ViewLeft, ContainerOffset | Loot.Geometry.cs with native, tall and wide fixtures |
| 1200 | PanelOpen and ReconcileBox | Loot.Inventory.cs after partial bag and lockbox replay |
| 1880 | PaintAction and MoveCounter | Loot.Actions.cs after focus and input tests |
| 2101 and 3000 | ScanTick and TickLive | Loot.Scanning.cs last, preserve async guards and generation |
| 2625 and 3000 | ReportWindow and SaveReport | Loot.Reporting.cs with legacy reports and duplicate end guards |
| 3540 and 3634 | RetryTransfer and Live | Loot.Raid.cs after repeat, transfer and starting gear tests |
| 4300 and 5511 | Slot evidence and UpdatePrices | Loot.Containers.cs and Loot.Pricing.cs after price replay |
| 6260–6470 | ResolveStartingGear, Calculate and SetBase | Loot.Inventory.cs after exact copper and unknown-count checks |
| 7244–end | FormClosed wiring and Main | Leave in entry type until ownership and shutdown have tests |

Before moving RefreshTags or ExportLabels, update the positional edits in tests/PriceReplay.ps1 with a failing guard for every replaced token. Check Prime method names and Smoke reflection. Tracker.csproj currently includes only direct source children. Keep scripts, resource LogicalName values and tests in sync. RC167 extracts pure arithmetic, RC168 separates capture from recognition, RC169 centralizes coordinates, RC170 separates state transitions, RC171 isolates drawing, RC172 isolates services, RC173 adds deterministic CI checks, RC174 collects hardware evidence.

## Source responsibilities and first safe change

| Source | Earliest RC | Responsibility | Safeguard |
| --- | --- | --- | --- |
| [ActionHost.cs](../work/Source/ActionHost.cs) | 171 | Action buttons and hit regions | Keep shared HWND, capture release, focus and drag tests. |
| [Atlas.cs](../work/Source/Atlas.cs) | 171 | Launcher navigation and drawing | Keep sidebar handlers and keyboard reachability. |
| [AtlasBook.cs](../work/Source/AtlasBook.cs) | 171 | Atlas detail and item visuals | Keep shared PriceLayer tile rendering until image checks. |
| [AutoReport.cs](../work/Source/AutoReport.cs) | 170 | Result sequence | Record transition inputs before separating timers from decisions. |
| [Batch.cs](../work/Source/Batch.cs) | 168 | Pinned capture and pixel operations | Preserve backing storage lifetime and SIMD equivalence. |
| [BuddyTools.cs](../work/Source/BuddyTools.cs) | 167 | Bid interpretation and offer panel | Separate fixed copper calculations before moving controls. |
| [CaptureTrace.cs](../work/Source/CaptureTrace.cs) | 168 | Worker and recognition timings | Keep QPC units and per-thread accounting. |
| [CatalogRules.cs](../work/Source/CatalogRules.cs) | 167 | Stack and quantity constraints | Pin unknown and out-of-range policies. |
| [CoinPickup.cs](../work/Source/CoinPickup.cs) | 170 | Coin pickup preview and confirmation | Replay delayed pouch evidence and drops. |
| [CompositionHud.cs](../work/Source/CompositionHud.cs) | 171 | Native DirectComposition surface | Keep COM disposal and test simulated loss. |
| [ContainerCraft.cs](../work/Source/ContainerCraft.cs) | 167 | Recipe links and price tiles | Preserve quantity multiplication and recipe eligibility. |
| [ContainerMemory.cs](../work/Source/ContainerMemory.cs) | 168 | Temporal container confirmation | Test covers, single repeat, movement and final removal. |
| [CraftPlanner.cs](../work/Source/CraftPlanner.cs) | 167 | Recipe and ingredient quotes | Pin nested choices, missing bids and quantities. |
| [CraftSummary.cs](../work/Source/CraftSummary.cs) | 167 | Craft totals and display | Extract arithmetic without changing formatting. |
| [Dashboard.cs](../work/Source/Dashboard.cs) | 171 | Session view and refresh | Keep record sorting and empty states. |
| [DashboardStats.cs](../work/Source/DashboardStats.cs) | 167 | Report grouping and statistics | Use fixed dates and zero-raid fixtures. |
| [Diagnostics.cs](../work/Source/Diagnostics.cs) | 172 | Opt-in capture and diagnostic writer | Preserve opt-in, expiry, duplicate suppression and shutdown. |
| [Digits.cs](../work/Source/Digits.cs) | 168 | Glyph recognition | Keep packed per-thread masks and scaled tests. |
| [DisplayChecks.cs](../work/Source/DisplayChecks.cs) | 169 | Monitor validation and reset | Test physical mode mismatch and invalidation. |
| [Duplication.cs](../work/Source/Duplication.cs) | 168 | DXGI and staging textures | Pair acquire/release and map/unmap even on lost access. |
| [EndScreen.cs](../work/Source/EndScreen.cs) | 168 | Death and extraction detection | Preserve negative cases and result-area coverage. |
| [HubHover.cs](../work/Source/HubHover.cs) | 168 | Château item recognition | Separate slot candidates from visibility checks. |
| [HubPerformance.cs](../work/Source/HubPerformance.cs) | 172 | Performance batches and file writes | Bound pending output and check shutdown drain. |
| [HudComposition.cs](../work/Source/HudComposition.cs) | 171 | HUD caching and fallback | Compare uploads and commits for steady values. |
| [HudEditor.cs](../work/Source/HudEditor.cs) | 171 | Style controls | Retain persisted formats and drag limits. |
| [Installer.cs](../work/Source/Installer.cs) | 172 | Validated download and replacement | Test bad digest, size, duplicate EXE and rollback. |
| [InventoryLines.cs](../work/Source/InventoryLines.cs) | 171 | Inventory rows and manual corrections | Keep edits tied to the same entry and recheck gains. |
| [Loot.cs](../work/Source/Loot.cs) | 166 | Launcher, scanner coordinator and shared state | Use the method ranges below. Leave all field initializers in place. |
| [MarketSync.cs](../work/Source/MarketSync.cs) | 172 | Market refresh and cancellation | Test offline, cancellation and five-minute interval. |
| [MatchToast.cs](../work/Source/MatchToast.cs) | 171 | Match notification | Check foreground, stale handles and dismissal. |
| [OverlayBench.cs](../work/Source/OverlayBench.cs) | 174 | Isolated benchmark modes | Keep profile E external and F/G independently runnable. |
| [Overview.cs](../work/Source/Overview.cs) | 171 | Dashboard controls and shared drawing | Keep text metrics, theme and click targets. |
| [PanelMeter.cs](../work/Source/PanelMeter.cs) | 172 | Panel stage samples | Retain exclusive timing and group denominators. |
| [PriceModel.cs](../work/Source/PriceModel.cs) | 168 | Slot proofs and display comparison | Require exact evidence. Recheck quantities and scroll resets. |
| [PriceProbe.cs](../work/Source/PriceProbe.cs) | 172 | Price stage and paint tracing | Test pending paint timestamps and nested cost. |
| [PriceRows.cs](../work/Source/PriceRows.cs) | 172 | Compact price counters | Preserve flush bounds and column schema. |
| [PriceViewport.cs](../work/Source/PriceViewport.cs) | 171 | Layer bounds and paint transition | Run the offscreen first-hover guard before touching opacity. |
| [Prime.cs](../work/Source/Prime.cs) | 168 | Reflection-based worker warmup | Reconcile method names after moves and time cold starts. |
| [QueueWatch.cs](../work/Source/QueueWatch.cs) | 170 | Background queue and spawn evidence | Exercise cancellation, refocus and ignored notification. |
| [RaidCycle.cs](../work/Source/RaidCycle.cs) | 170 | Raid entry and exit decisions | Table-test duplicate and delayed signals. |
| [RaidLayout.cs](../work/Source/RaidLayout.cs) | 169 | Raid display geometry | Check 4:3 and split inventory coordinate origins. |
| [RaidScroll.cs](../work/Source/RaidScroll.cs) | 169 | Scrolled panel mapping | Test partial rows, offsets and scroll reset. |
| [RaidTime.cs](../work/Source/RaidTime.cs) | 168 | End-screen timing and banner probes | Preserve reporting coverage and failed banner cases. |
| [RecipeActions.cs](../work/Source/RecipeActions.cs) | 171 | Recipe interactions | Replay wishlist and navigation clicks. |
| [RecipeBook.cs](../work/Source/RecipeBook.cs) | 171 | F6 form and selection | Keep focus restoration and search behavior. |
| [RecipePanel.cs](../work/Source/RecipePanel.cs) | 171 | Interactive overlay recipe strip | Verify hit regions, motion and disposal. |
| [ReportDetails.cs](../work/Source/ReportDetails.cs) | 172 | Report detail persistence | Round-trip legacy and missing fields. |
| [ScanMetrics.cs](../work/Source/ScanMetrics.cs) | 168 | Scanner preparation and scan windows | Keep reserved export independent from live reads. |
| [Scanner.cs](../work/Source/Scanner.cs) | 168 | Queue, counters and cadence | Retain capacity one, worker-local caches and join. |
| [ScanTrace.cs](../work/Source/ScanTrace.cs) | 172 | Slow scans and trace storage | Check ring bounds and final flush. |
| [SessionLogs.cs](../work/Source/SessionLogs.cs) | 172 | Session paths and retention | Check reparse exclusions and seven previous sessions. |
| [SettingsPanel.cs](../work/Source/SettingsPanel.cs) | 171 | Preference navigation | Reopen each tab and verify toggle persistence. |
| [Skins.cs](../work/Source/Skins.cs) | 167 | Skin catalog and mapping | Test absent assets and existing IDs. |
| [StartScreen.cs](../work/Source/StartScreen.cs) | 168 | Map and spawn cues | Replay transitions and hub negatives. |
| [StartupCosts.cs](../work/Source/StartupCosts.cs) | 172 | Thread timing and startup costs | Document unavailable CPU samples and QPC origin. |
| [StashHover.cs](../work/Source/StashHover.cs) | 168 | Stash slot recognition | Check left and right tooltips and F7 target. |
| [StatusSlide.cs](../work/Source/StatusSlide.cs) | 171 | HUD status animation | Check interruption, hide and timer stop. |
| [TallTitles.cs](../work/Source/TallTitles.cs) | 169 | Native tall layout glyphs | Keep native fixtures separate from resized screenshots. |
| [Timeline.cs](../work/Source/Timeline.cs) | 170 | Run timeline | Preserve event order and reset between raids. |
| [TitleLoot.cs](../work/Source/TitleLoot.cs) | 168 | Name-based loot resolution | Reject stale or truncated bag evidence. |
| [TooltipCount.cs](../work/Source/TooltipCount.cs) | 168 | Tooltip stack reading | Check covered digits and ambiguous counts. |
| [TooltipReader.cs](../work/Source/TooltipReader.cs) | 168 | Title OCR and matching | Keep stale result guard and immutable worker inputs. |
| [TradingPost.cs](../work/Source/TradingPost.cs) | 171 | Market orders and F7 interaction | Check selected side, expiry and quantities. |
| [Updates.cs](../work/Source/Updates.cs) | 172 | Release discovery and prompts | Test old and new names, candidate ordering and digest. |
| [Welcome.cs](../work/Source/Welcome.cs) | 171 | Onboarding and preferences | Keep existing setup migration and one-time offer. |
| [WideCapture.cs](../work/Source/WideCapture.cs) | 168 | Capture plans and reusable regions | Compare region coverage, fallback reasons and retry. |
| [WindowStream.cs](../work/Source/WindowStream.cs) | 168 | Window capture for background detection | Keep MTA and frame-pool teardown on the owner. |

## Local sequence after RC167

The table above records the original plan. RC167 merged the two gameplay fixes and separated market rules. RC168 isolates the catalog maximum and count validator (two method bodies), display multiplication (one getter calculation) and name membership (one lookup). Four decisions can run without Windows Forms. Preserve the Product adapter and leave readers, transfers, partial evidence and lifecycle logic in place. See the candidate inventory in ARCHITECTURE.md.

Next investigate independent valuation inputs in RC169, recipes in RC170 and reporting in RC171. Repeat the dependency audit in RC172. Defer capture boundaries to RC173, geometry to RC174 and state ownership until after those checks. These are working milestones. Do not mix recognition changes with arithmetic moves.

RC169.1 isolates test inputs and guards benchmark entry points. RC169.2 extracts InventoryValuation from RC168. Calculate retains scan state, baseline, duplicate detection, retention, UI and logging. Keep crafting, report calculations and the next audit separate.
