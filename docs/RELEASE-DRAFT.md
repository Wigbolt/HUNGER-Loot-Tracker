# HUNGER Loot Tracker RC76

Unsigned release candidate for Windows x64 · 1.0.0-rc.76

**Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) before launching RC76 or using Update & Restart in RC61.** Choose **.NET Desktop Runtime → Windows → x64**. RC61 cannot check this prerequisite before replacing its executable.

If you already use RC61, RC66 or RC70, finish your raid, install the runtime and choose **Settings → Updates → Update & Restart**. Your shortcut may keep its old filename. Check the version in Settings. For a first install or an older build, close the tracker, verify the ZIP and extract it to a new writable folder. Settings and history stay in your Windows profile.

## What changed since RC70

- **Match alerts after Alt+Tab.** Wait for **Searching for a raid** before switching apps. The tracker alerts you when it sees **Launching Expedition**, a loading title or a recognized spawn. Click **Return to HUNGER** to switch back, or use × to dismiss the alert. If Windows blocks the switch, use Alt+Tab.
- **Search stopped.** If the queue banner disappears and the Château remains visible for several seconds, the tracker prompts you to check the queue. If it cannot verify the window after about five minutes, you may get a neutral reminder.
- **Smoother player looting.** Prices follow matching items as the grid scrolls. A short-lived memory helps confirmed labels return after an interrupted read. Closing the container clears it. Fast scrolling can still hide some prices.
- **Bag swaps.** The tracker can confirm a larger inventory from the capacity badges even when one bag is unidentified. Other loot can keep updating while the bag itself remains unpriced.
- **Price feedback.** Verified losses from drops or consumption appear in soft red. Improved recognition for Club and Longboy reduces flicker when the overlay covers part of the icon.

**Background capture.** Match alerts are on by default with automatic scanning and Auto raid start. After a confirmed queue, Windows Graphics Capture checks the game window locally while you are away. These frames are neither saved nor uploaded. Disable **Settings → Match alerts after Alt+Tab** to opt out. Minimized games may stop sending frames. Return before spawn for automatic raid tracking. Alerts target the English 16:9 interface.

## Download and verify

Choose **LootTracker-1.0.0-rc.76-win-x64.zip** under Assets. Check the ZIP against **SHA256SUMS.txt** before extracting. Run **LootTracker-1.0.0-rc.76.exe** as a standard user. **Source-1.0.0-rc.76.zip** contains the matching source and build scripts.
