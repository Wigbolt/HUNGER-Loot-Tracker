# RC163 release checklist

## Local review

1. Follow the [transition plan](REBRAND.md). Verify that the client source includes crafting.json, skins.json, currency.dat and wordmark.dat. Exclude private API exports, provisioned credentials, Worker configuration, recordings and diagnostic files.
2. Run `tests/RaidChecks.ps1` and `tests/RaidChecks.ps1 -Stress`. Build a clean committed checkout with `scripts/Package.ps1`. The output folder contains the Windows ZIP, source ZIP and SHA256SUMS.txt.
3. Extract the source archive separately, build with `work/Source/build.cmd` and run `tests/Smoke.ps1 -Exe <path>`. Compare the packaged EXE and archives to the published hashes. Separate builds may have different hashes.
4. Have the maintainer test the packaged RC163 EXE before uploading. Check the five setup tabs, old reports, F6, wishlist, ordinary containers and the first stack on a player. Test an ignored match alert, mid-raid startup, a return to the Château and one end-of-raid report. Confirm the game and desktop resolutions for any stretched setup. Verify Trading Post on a standard installation without credentials. Check the Market data switch and the offline state.
5. Check upgrade and rollback with the previous client. Confirm both archive and executable are within 32 MiB.

## Publication after approval

Update the direct Windows and checksum links in both READMEs and the release notes for the new tag. Verify the filenames against the package before publishing.

Push the reviewed commit and verify the Windows workflow. Use tag `v1.0.0-rc.163` at the commit in BUILD.txt. Create a GitHub pre-release with [these notes](RELEASE-DRAFT.md). Attach all three files from the same package build. Keep the repository name unchanged.

Verify the uploaded SHA-256 digests, the Windows download, the source ZIP and update discovery from an older client. The workflow only builds and tests. It does not publish releases.
