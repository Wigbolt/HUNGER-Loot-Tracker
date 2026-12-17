# HUNGER Loot Tracker RC101

Windows x64 · 1.0.0-rc.101 · Unsigned pre-release

RC101 includes all RC100 features in a smaller executable that fits the RC84 updater’s 32 MiB limit. If your update to RC100 failed, check for updates again and select RC101.

**Upgrading from RC84?** Finish your raid and choose **Settings → Updates → Update & Restart**. On the first launch, complete **Quick setup** and click **Save settings**. Your saved expeditions stay in place. If you close setup early, the tracker exits and asks again next time.

## What changed since RC84

- **Crafting while looting.** Hover over a material in a container to see its price and crafting uses. Click a recipe to see the ingredients, quantities and required level. Filter 158 recipes by any of nine professions, or pick Prices only.
- **Château and stash.** Inspect items while waiting for a raid. The stash panel shows the hovered item’s value and crafting uses without adding anything to a raid.
- **More stable prices.** The tracker remembers recently confirmed items through brief glow and tooltip changes. Player loot prices follow scrolling rows. A visible subtotal covers complete rows only.
- **Shared icons.** Local English text recognition helps distinguish missives, recipe items and skin schematics. A single clearly matched pickup can carry its inspected price into your bag. Hovering alone adds nothing.
- **Three-step setup.** Choose when the overlay appears, select professions and try the match and spawn sound. Reopen **Settings → Quick setup** whenever you like.

Thanks to **Kamille** from [HUNGER Companion](https://hunger-companion.com/) for the API access and inventory screenshots that helped test item recognition.

## First install

Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Download **LootTracker-1.0.0-rc.101-win-x64.zip** under Assets and compare its SHA-256 with **SHA256SUMS.txt**. Extract it into a writable folder and run **LootTracker-1.0.0-rc.101.exe** as a standard user. The matching source archive is **Source-1.0.0-rc.101.zip**.

Use the English interface at default scale on the primary display. Open **Tab** after spawning and before looting. If detection misses the start, choose **New run** first.

## Known limitations

- The 89 skin titles passed simulated English tooltip tests. Live skin tooltips still need verification. Similar icons and rapid transfers can leave items unpriced.
- The stash preview covers individual visible items. It does not total the entire stash.
- Layouts outside 16:9 remain experimental. The Sarlat Farm loading title can be missed at 2304 × 1440.
- This is an unofficial overlay. Anti-cheat approval is unverified. Review the current game rules before use.
