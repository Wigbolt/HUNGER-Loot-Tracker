# Local candidate verification

Run from a clean Git checkout on Windows x64 with PowerShell 7 and .NET 10. Keep HUNGER closed for stress tests. Keep private recordings, credentials, Worker files and diagnostics outside the source tree.

## Before packaging

1. Confirm the intended commit and review the diff against the previous test build. Check the [rebrand plan](REBRAND.md) before changing any product or asset names.
2. Run the same offline gates as the Windows workflow.

```powershell
./scripts/Check-Candidate.ps1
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

## Publication boundary

Packaging and CI do not publish a release. Keep public download links pointed to the current public version until the maintainer approves publication. Before any approved release, reconcile the tag, BUILD.txt revision, public notes, links and artifact names. Verify the uploaded digests, direct download and discovery by an older client.
