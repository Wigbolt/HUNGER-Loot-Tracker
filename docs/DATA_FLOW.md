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
