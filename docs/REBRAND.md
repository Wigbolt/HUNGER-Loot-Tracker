# HUNGER Buddy transition

RC139 is the compatibility release for HUNGER Loot Tracker. Keep the existing repository name and download names through rollout. The dashboard uses the HUNGER Buddy wordmark and the launcher uses the skull icon.

## RC139

- Publish from `Wigbolt/HUNGER-Loot-Tracker`. Previous clients use that path with redirects disabled.
- Keep the tag `v1.0.0-rc.139`, ZIP `LootTracker-1.0.0-rc.139-win-x64.zip` and root entry `LootTracker-1.0.0-rc.139.exe`. Both files must fit 32 MiB. Keep ProductName `HUNGER Loot Tracker` and CompanyName `Wigbolt`.
- RC139 requests release metadata for repository ID `1496887996`. It reads the asset's GitHub download URL from this feed and validates the owner, path, tag and file name. Automatic installation requires the SHA-256 digest.
- The updater accepts both filename families and product names. ZIP and extracted EXE each have a 128 MiB cap. Downloaded archives use temporary storage. The existing EXE path is preserved on upgrade.

## Later releases

1. Allow time for users to install RC139. Keep the bridge release available. Users skipping it can use a manual installation if their updater stops finding releases.
2. In a new version, change AssemblyProduct to `HUNGER Buddy` and the build.cmd output to `HungerBuddy-<version>.exe`. Package.ps1 then produces `HungerBuddy-<version>-win-x64.zip`. Use exactly one supported root EXE. Verify installation from RC139 before changing the repository name.
3. Rename the same repository under Wigbolt. Confirm the repository ID and fresh release feed, update links and retest a real update. A transfer to another owner or a new repository needs another client change.
4. Keep local data paths, the single-instance mutex, updater readiness event and existing shortcut targets stable. See [GitHub's rename guidance](https://docs.github.com/en/repositories/creating-and-managing-repositories/renaming-a-repository).
