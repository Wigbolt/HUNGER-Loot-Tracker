# HUNGER Buddy RC186 — Crafting Assistant & Weapon Storage

Windows x64 · Unsigned pre-release

[Download for Windows x64](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.186/LootTracker-1.0.0-rc.186-win-x64.zip) · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.186/SHA256SUMS.txt) · [Installation guide](https://github.com/Wigbolt/HUNGER-Loot-Tracker#your-first-raid)

![Looting a jacket in HUNGER with three Damp Rags and the green F7 offers bar](raid-hover.png)

*From a raid. The vendor pays 12 copper for all three Damp Rags. A buyer offered 50 silver for one. Press **F7** to check the orders.*

## Crafting Assistant

Press **F6** in the Château or open **Crafting Assistant** in the launcher. After scanning General Storage, start with **Craftable now**. See how many items you can make, which ingredient limits you and how much you could gain compared with selling the materials.

- Use **Almost there** to find recipes missing one or two ingredient types and check what buying them would cost.
- Compare **Most profitable** and **Better to sell**. Estimates assume one output per craft and depend on saved stock, available offers and vendor prices.
- Select **Plan craft** for quantity controls, detailed prices and the wishlist. Saving a plan leaves your stash untouched.
- Choose **Recipe book** to browse recipes and vendor estimates without a stash scan.

<details>
<summary>Crafting Assistant previews</summary>

![Crafting Assistant showing the limiting ingredient and total gain for 12 Deux](deux-f6-186.png)

[Launcher preview](deux-launcher-186.png) · Sample inventory and prices

</details>

## My Stash and Trading Post

- **F8** now tracks General Storage and Weapon Storage separately, with a combined vendor estimate and independent value histories. Each weapon counts once, regardless of ammunition.
- **F7** and the launcher show clearer order columns and more compact prices. The in-game panels share the same frame and HUNGER Buddy footer.
- If scanning pauses, check the stash bar for the next step. Hover unresolved items and confirm cached slots before relying on the total.

![My Stash showing stock, buyer demand and extra value above vendor](my-stash-186.png)

<details>
<summary>View Weapon Storage, value history and Trading Post</summary>

![Weapon Storage showing weapons grouped by type](weapons-186.png)

![Value history with one confirmed day and six days without scans](value-history-186.png)

![Trading Post showing prices and expiry times for Jacques Folly Key](trading-f7-186.png)

</details>

## Fixes since RC185

- Fixed a 16:10 scan that could read beyond the bottom of the stash capture. Improved scaled capacity readings and centered the stash capture at 5120 × 1440.
- Fixed a case where Buddy read 16 Woodchips as 6, temporarily reducing the total by 20 copper.
- Fixed clipped maximum craft counts in narrow launcher rows.

## Before updating

Small stack digits may still be unreadable at lower resolutions. Stash recordings were checked at 2560 × 1440, 2304 × 1440 and 5120 × 1440. Live AMD performance remains unverified.

Finish your raid before using **Update & Restart**. For a manual install, verify the Windows ZIP against SHA256SUMS.txt, extract it to a writable folder and run LootTracker-1.0.0-rc.186.exe. The app requires the .NET 10 Desktop Runtime for Windows x64.

[Compare RC185 and RC186](https://github.com/Wigbolt/HUNGER-Loot-Tracker/compare/v1.0.0-rc.185...v1.0.0-rc.186)
