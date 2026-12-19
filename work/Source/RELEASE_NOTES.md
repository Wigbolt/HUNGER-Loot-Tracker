# HUNGER Buddy RC176

Windows x64 · 1.0.0-rc.176 · Unsigned local test build

RC176 keeps RC175's gameplay and overlay behavior. It adds checks for the price connector during movement, returning from matchmaking after a missed transition, and consistency between the executable and release files.

## Testing the build

Extract the ZIP to a writable folder and close older versions of Buddy before starting LootTracker-1.0.0-rc.176.exe. Settings, reports and wishlists are shared with previous versions. Keep your previous folder for rollback.

- Hover the first item in a newly opened container, then move quickly to another item and back. Report any line that appears inside the price box. Include the display resolution, whether it was the first hover and the local time.
- Try switching away during matchmaking. On returning after spawn, keep the compass and health bar visible. Check that the run starts once.
- Check stored gear in the report. An estimate can remain partial when gear was read from an earlier scan.

The first-hover artifact is still under investigation. A game crash during an earlier focus change has no confirmed cause. Live Radeon 32:9 testing is pending.
