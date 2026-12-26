# HUNGER Buddy RC192 · More reliable stash, loot and trader prices

**[Download for Windows x64 (ZIP)](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.192/LootTracker-1.0.0-rc.192-win-x64.zip)** · [SHA-256 checksums](https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/v1.0.0-rc.192/SHA256SUMS.txt) · Unsigned pre-release

RC192 fixes cases where the stash bar disappeared, a recipe lost its name on pickup, or a trader showed an empty list while Buddy was still reading your selection.

## At the Château

- **Stash bar and F8** can recover after a manual **New run** or with **Auto raid start** off. They stay available when you stop moving the mouse or switch between General and Weapon Storage. Opening your stash keeps your active raid and loot intact.
- **Stash scans** handle a partly covered scrollbar, highlighted Sabres and rearranged stacks more reliably. If a tooltip hides a possible duplicate, move the cursor away so Buddy can verify the count.
- **Capacity numbers** are easier to read on scaled displays. If English text recognition is missing, Buddy can use an installed Windows recognizer such as Russian for the digits. Reading item titles still requires English OCR.

## During a raid

- **Recipes** can keep their names when you pick them up from a scrolled container, even after a long hover or when the source slot becomes empty. With hover prices enabled, hover the scroll in your bag if its name is still missing.
- **Inventory labels** stay visible for more items, including Wool and Saffron Threads. Buddy clears old labels if the game window moves or resizes during a scan.
- **Raid history** gets up to three retries if another program locks the file. If saving still fails, Buddy stays open so you can unlock the file and confirm the result again.

## At the trader

- **Sell Items** now tells you when your selection is out of view or needs another scan. Scroll back or pick another row.
- On stretched displays, Buddy checks the inventory position before accepting a corrected restock timer. Tooltips that cross the middle of the screen are read at one scale.
- If prices conflict during the same restock, Buddy holds back buy advice, even after a restart. A connection failure keeps saved prices on their existing countdown.

## Update

Finish your raid, then choose **Settings → Updates → Update & Restart**. For a manual install, close Buddy, extract the ZIP into a writable folder and run `LootTracker-1.0.0-rc.192.exe`. Existing settings and raid history use the same file formats.

**Display setup** · Use the English game UI at default scale and borderless fullscreen on your primary display. At 720p and 768p, Buddy can still miss a few inventory offers. Check the in-game price when an offer is missing.

[Report a problem](https://github.com/Wigbolt/HUNGER-Loot-Tracker/issues/new/choose) with your resolution, display mode and the steps that triggered it. For a scan issue, a screenshot of the affected panel helps.
