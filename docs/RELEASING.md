# Maintainer release checklist

The candidate tag is `v1.0.0-rc.70`. Packaging is local. The workflow does not create tags, publish releases or change visibility.

## Before making anything public

- [ ] Check [resource provenance](../THIRD_PARTY_NOTICES.md) and obtain permission for public redistribution or replace affected material. Include embedded resources, screenshots and old commits in the review. Check current game rules for overlays.
- [ ] Include the GPL text, applicable notices and matching source alongside the binary.
- [ ] Review the branch and history for secrets, personal screens, diagnostic logs, usernames and fonts. Check repository visibility, issues and private vulnerability reporting. A private repository restricts downloads.
- [ ] Test a standard user launch and a full raid. Include a bag swap, stacked loot, a scrolling body, a pouch rollover and a reopened report. Keep native 1080p and 4K experimental until tested.

## Package and verify

1. Match the version in the assembly metadata, launcher labels, log header, compiler command, guides and release notes. Commit the reviewed files.
2. From a clean Windows checkout with the .NET 10 SDK run `.\scripts\Package.ps1`. It exports the committed revision, compiles the export and checks the resources and ZIP contents.
3. Find the Windows ZIP, source ZIP and SHA256SUMS.txt in `outputs/github-<version>-<short commit>/`. Existing builds are protected from replacement.
4. Extract the source archive into a new directory and run `.\work\Source\build.cmd` and the [smoke check](../tests/Smoke.ps1). Verify both archives and the distributed EXE with Get-FileHash. Independent builds can have different hashes.
5. The [Windows workflow](../.github/workflows/windows.yml) runs with read-only repository permissions. Review artifacts are kept for manual runs on a private repository only.

## When publication is authorized

1. Follow [GitHub's release guide](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository). Verify that the tag resolves to the exact commit from BUILD.txt.
2. Create a draft, mark it as a pre-release and use [the draft notes](RELEASE-DRAFT.md). Attach all three files from the same package build.
3. Verify the version, signature status and hashes. If using [immutable releases](https://docs.github.com/en/code-security/concepts/supply-chain-security/immutable-releases), attach all assets before publication.
4. After publication test the download and checksums from a user account with the intended access. Give subsequent builds new versions.

## Suggested description

Windows overlay for HUNGER. Track loot, compare expeditions and share run reports using local screen recognition.

Topics include `hunger`, `loot-tracker`, `windows`, `csharp`, `winforms` and `game-overlay`.
