# RC171 resource ownership review

| Boundary | Ownership and remaining risk |
|---|---|
| PriceLayer and RecipePanel | ResetCraft releases strip and detail bitmaps on replacement and disposal. Motion timer and target belong to the layer. The target holds its click handler until disposal. Separate hover and report fixtures own their Graphics and canvas. Exceptions between bitmap creation and return in MakeStrip and MakeDetail deserve fault injection. |
| Report cards and price painting | Callers dispose returned cards. Drawing scopes own Graphics, brushes, fonts and pens they create. Shared fonts and catalog images live for the process. Do not dispose shared assets at the end of one paint. |
| Launcher and event callbacks | The launcher close path owns live capture tiles, labels, actions and price windows. Tests using Dispose without FormClosed must explicitly own detached windows. Double Dispose after Close was exercised on the price form only. |
| QueueWatch and MarketSync | The search owner releases its stream and cancellation source in finally. Market stop cancels, disposes and clears its source. Verify outstanding downloads and late UI callbacks under forced shutdown before changing ownership. |
| CompositionHud and Duplication | Constructors unwind on failure. Native releases clear owned pointers. Wide capture closes the GPU device and disposes frame bitmaps on replacement. Exercise physical device loss separately from simulated fallback. Timer and handler retention outside the tested window is still possible. |

Run RaidChecks.exe --resource-cycles on an idle desktop. Twenty warm-up windows precede five batches of twenty. Each has six hover states with size changes. The test samples handles, USER and GDI objects, private bytes and managed heap after cleanup. This is a bounded diagnostic, not proof of leak-free operation over long sessions.

## RC173 recipe panel

Each layer retains up to six complete cards and 24 scaled icon bitmaps. The sprite key is the catalog name and requested tile dimensions. Current container tiles are 58 by 51 or 39 by 39. Artwork is fixed for the process. Filtered rows and selections belong to the card key, not the sprite key. FIFO eviction and layer disposal release owned sprites. Other UI callers own a temporary sprite for one draw. No dictionary or bitmap is shared across UI threads.

The transparency pass locks only a newly allocated 32-bit ARGB sprite and unlocks in finally. It changes only alpha using the existing brightness formula. Exceptions while drawing release incomplete bitmaps. Tests compare all channels of 289 synthetic pixels and check disposed images after eviction and shutdown.
