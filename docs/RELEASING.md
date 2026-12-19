# Local candidate verification

Run from a clean Git checkout on Windows x64 with PowerShell 7 and .NET 10. Keep HUNGER closed for stress tests. Keep private recordings, credentials, Worker files and diagnostics outside the source tree.

## Before packaging

1. Confirm the intended commit and review the diff against the previous test build. Check the [rebrand plan](REBRAND.md) before changing any product or asset names.
2. Run the same offline gates as the Windows workflow.

```powershell
./scripts/Check-Candidate.ps1
./tests/ReleaseVersions.ps1
./tests/Replay.ps1 -BuildOnly
./tests/ReplayResourceChecks.ps1
./tests/RaidChecks.ps1
./tests/RaidChecks.ps1 -Stress
./scripts/Package.ps1
```

The candidate check rejects mismatched executable names, version drift and selected sensitive paths. Manually inspect the source archive for unexpected content. The historical Check-Engineering.ps1 compares frozen milestones against RC163 and has a different purpose.

## Package verification

Find the commit-specific directory under outputs. Verify SHA256SUMS.txt against both archives and the extracted EXE. Check BUILD.txt against the intended commit. Rebuild the extracted source separately and run tests/Smoke.ps1 against that build. Separate builds can have different hashes. Keep the existing LootTracker naming and 32 MiB compatibility ceiling until the updater transition is validated.

Have the maintainer test the extracted package in a fresh folder. Preserve settings, reports and a previous executable for rollback. Use the [release checklist](RELEASE_CHECKLIST.md) and [test guide](TESTING.md). Include an upgrade and failed-start rollback with a previous client.

## Stable transition rehearsal

Use an isolated local checkout of the intended commit. Keep the public README links unchanged. Set the informational version to the three-component stable version and both assembly and file versions to the same core with a fourth component of zero. For RCs, use the RC number as the file revision and zero as the assembly revision. The selector orders the stable tag after RCs of that core. Comparing Windows file revisions alone gives the wrong order.

Update the build command, overlay test command, bundled README and current notes above the Previous releases heading. Keep LootTracker filenames, HUNGER Loot Tracker product identity and Wigbolt company metadata. Commit only in the temporary checkout and run the offline gates. Check the extracted launcher against the managed assembly of the clean source rebuild using the same SDK, then compare executable hashes. ZIP metadata may differ across packaging runs.

From a checkout with the historical tags and RC177 commit available, run the following against the locally built, trusted 1.0.0 rehearsal ZIP. Supply the verified ZIP digest.

```powershell
./tests/UpgradeRehearsal.ps1 -Package $stableZip -Sha256 $verifiedDigest
```

For RC181 add `-Target 1.0.0-rc.181` and supply the matching Windows ZIP and its SHA-256. The default target remains 1.0.0.

This opt-in test compiles historical selector and installer source under .NET 10. It substitutes local transport and a launch callback. The runtime probe actually runs for clients that implement it. The rehearsal swaps disposable files and checks synthetic preferences. It does not exercise GitHub redirects, live process replacement, Windows account migration, or a full UI restart.

Measure compressed ZIP and uncompressed EXE independently. RC61 through RC101 in the local tag set reject either file above 32 MiB. RC139 and the tested later clients permit 128 MiB. Keep the compatibility cap for direct updates. If either artifact exceeds it, stop packaging and review a verified manual extraction path or a separately approved bridge build within both limits. An old launcher may select the newest asset directly and skip an intermediate release. Retain the old executable and back up the data folder before a manual upgrade.

## Publication boundary

Packaging and CI do not publish a release. Keep public download links pointed to the current public version until the maintainer approves publication. Before any approved release, reconcile the tag, BUILD.txt revision, public notes, links and artifact names. Verify the uploaded digests, direct download and discovery by an older client.
