# From pixels to a report

```mermaid
flowchart TD
  A[UI timer] --> B{Focus and display valid?}
  B -->|no| C[Interrupt reads and hide affected layers]
  B -->|yes| D[Probe and plan regions]
  D --> E[DXGI region or validated reuse]
  D --> F[Fallback screen crop]
  E --> G{Panel evidence}
  F --> G
  G -->|inventory| H[ReadPanel and gear]
  G -->|container| I[Inspect and ContainerMemory]
  G -->|no panel| J[Queue, spawn and end cues]
  H --> K[Live, baseline, reconciliation]
  I --> K
  I --> L[Price labels, total and hover]
  K --> M[Calculate, inventory lines and HUD]
  J --> N[RaidCycle and ResultSequence]
  N --> O[Report and history]
  M --> O
```

## Contracts to preserve

- Main initializes the catalog, form and timers. Auto-start uses queue, map and spawn evidence. Late focus can use the compass and HUD. Inventory observed in the Château alone is insufficient. A first accepted panel establishes initial possessions. A container opening may need deferred gear confirmation.
- DisplayScale takes the smaller of width/2560 and height/1440 after size and aspect checks. ViewLeft centers the normalized area. ContainerOffset compensates vertical centering. The inventory can have two edge origins. Keep scale, gridOffset, inventorySpan and prepared display together when validating each read.
- Readings carry quantities, capacity, coins and gear evidence. Unknown counts and hidden slots require confirmation. Moving a stack between bag, toolbelt, sling, pouch and lockbox can change its location without changing net loot. Keep the sequence from Live through ResolveStartingGear, SetBase, Calculate and display. Test consumption, drops and user corrections alongside gains.
- ContainerMemory distinguishes confirmed slots from temporarily displayed ones. KeepView is a display grace period. A visible price is insufficient proof of a pickup. PriceSlots checks content and geometry. CompareLabels and view state determine the invalidation area. First display and resizing paint under transparency. Motion, scrolling and craft targets may require the full canvas.
- A title read can arrive after cursor movement. Match it to the current target before applying it. F6 uses catalog and recipe resources. F7 and the offer strip read an optional market snapshot. Store and compare prices in copper. Avoid treating expired or open offers as fixed-price totals.
- MarketSync checks settings, fetches the configured read-only endpoint and waits five minutes between attempts. Authorization failure clears offers. A network failure follows a different path. Check snapshot age, expiry and cancellation. The offline test uses fixed orders.
- End-screen recognition feeds result sequencing. Keep end detection, report finalization and history persistence distinct. Duplicate and delayed results have regression tests. Report previews and shared pictures use independent data. The tracker stores preferences and logs under the local HungerLootTracker folder. Check the report path under Pictures separately.
- Updates reads GitHub release metadata, validates the host, version, asset name and SHA-256, checks executable metadata and runtime and retains a backup during replacement. Preserve both recognized name prefixes and the fixed repository ID. See RELEASE_CHECKLIST.
