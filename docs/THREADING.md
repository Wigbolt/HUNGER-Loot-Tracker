# Thread and resource ownership

```mermaid
sequenceDiagram
    participant UI as WinForms
    participant W as Loot panels
    participant D as DXGI
    UI->>W: ReadWide with generation and display
    W->>D: Acquire and copy planned regions
    D-->>W: Mapped staging data
    W->>D: Unmap and release
    W-->>UI: Frame and source status
    UI->>UI: Recheck focus, generation and display
    UI->>W: Read normalized panel when needed
    W-->>UI: Reading and gear
    UI->>UI: Reconcile, refresh views, enqueue traces
```

| Owner | State and lifetime | Failure to test |
| --- | --- | --- |
| WinForms thread | Loot owns pulse, clickProbe, controls, action host, overlays, raid state, displayed readings, hover and market snapshot. ScanTick is an async timer entry. Keep scanning guards and UI continuations. | Close or focus change across an await. No stale writes. |
| Scanner.Run | One background thread named Loot panels. BlockingCollection capacity one. Local item and counter caches, epoch, wide frame and duplication device. Dispose completes adding, joins and disposes queue. Idle release after 20 seconds. | Queue backpressure or a slow driver can delay shutdown. Invalidate image independently of closing the device. |
| Batch and scanner | CreateCapture pins 2560 × 1440 integers (14,745,600 bytes) behind a Bitmap. Static boundFrame and boundPixels retain the binding. Thread-local scanPixels and cachedFrame do not make this binding thread-safe. | Never overwrite during a consumer read. CopySnapshot must outlive the next live overwrite. Dispose any unused prepared export on late completion. |
| Duplication / WideFrame | Worker owns adapter, D3D context, duplication, staging textures and timing queries. Pair acquire/release and map/unmap on exceptional paths. WideFrame owns image and probe storage. | Lost access, uncovered crops, protected content, pointer-only changes, display reset, version mismatch. Do not retain mapped addresses. |
| QueueWatch | Background window monitoring uses a separate Windows.Graphics.Capture WindowStream on its MTA worker. Check cancellation owner and handle before posting evidence. | Minimize, stale window, timeout and refocus. Close frame pool and native references on the owner. |
| Presentation | HudComposition owns surface reuse. CompositionHud wraps native objects. Glass uses keyed transparency. PriceLayer.ApplyBounds paints synchronously before restoring opacity. | Device loss, hidden-to-shown, first hover, resize, hotkeys and dragging. |
| Other workers | WarmScanner prepares methods and export memory. Title OCR takes captured ink. MarketSync owns cancellation. Updater work returns through BeginInvoke. | A callback after the form closes must not revive controls. |
| Telemetry | TraceRing has 128 lines on the UI side. Background writes receive snapshots. Final flush waits for prior work. HubPerformance queues output and drains on close. Diagnostics has a separate writer. | Time final waits separately. Slow disks can affect shutdown. |

FormClosed in Loot.cs cancels market and search, closes the toast, joins the scanner, disposes probes and reports, drains logs, releases hotkeys and timers and cleans up overlays. Audit each acquired bitmap, font, COM object and event subscription on its actual creation and exit paths before moving it. Five short process samples do not establish leak freedom. Keep the existing 65 ms panel, 118 ms full and 145 ms settled cadence decisions in Scanner.Cadence separate from idle timer policy.
