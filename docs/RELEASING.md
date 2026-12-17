# Maintainer release checklist

The candidate tag is `v1.0.0-rc.100`. Packaging is local. The workflow does not create tags, publish releases or change visibility.

## RC100 checks

- [ ] Confirm permission to redistribute the two derived catalogs and four skin icons. Keep the original API exports, secrets and test screenshots private. The default ignore rules exclude new JSON files. Include only `work/Source/crafting.json` and `work/Source/skins.json` alongside the source and verify both with `git ls-files --error-unmatch work/Source/crafting.json work/Source/skins.json`. Packaging uses the committed tree. Without those files, the application can build with both features missing.
- [ ] Test an upgrade from RC84 with a saved expedition. Close Quick setup before saving, restart and complete all three steps. Check that the next launch goes straight to the dashboard and the old report still opens.
- [ ] Check the Flour recipe panel with Cook selected and hidden. Test a real skin tooltip if available. Keep the experimental notice until live recognition is verified.
- [ ] Check both README animations in the rendered preview. After publication, verify the RC100 download and checksum links.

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

Free, open-source Windows overlay for HUNGER. Check loot prices and crafting recipes, get match alerts and share expedition reports.

Topics include `hunger`, `loot-tracker`, `windows`, `csharp`, `winforms` and `game-overlay`.
