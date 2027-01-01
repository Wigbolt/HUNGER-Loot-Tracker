# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Local packaging only. Does not publish or modify a GitHub repository.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").ProviderPath
$stage = $null
$tempRoot = (Resolve-Path -LiteralPath $env:TEMP).ProviderPath
Push-Location $root
try {
    $changes = git status --porcelain
    if ($LASTEXITCODE -ne 0 -or $changes) { throw 'Package a clean, committed checkout.' }
    & ./scripts/Check-Candidate.ps1 -MetadataOnly
    $commit = git rev-parse --verify HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Could not identify source revision.' }
    . "$PSScriptRoot/Candidate.ps1"
    $candidate=Read-Candidate $root
    $version=$candidate.Version
    $prefix=$candidate.Prefix
    $limit=$candidate.Limit
    $base=$candidate.Base
    $dest = Join-Path $root "outputs/github-$version-$($commit.Substring(0,8))"
    if (Test-Path -LiteralPath $dest) { throw "Output already exists. Move it before rebuilding: $dest" }
    $stage = Join-Path $tempRoot ("hunger-build-" + [guid]::NewGuid().ToString('N'))
    $src = Join-Path $stage 'src'
    $bin = Join-Path $stage 'win'
    $out = Join-Path $stage 'out'
    New-Item -ItemType Directory -Path $bin,$out | Out-Null
    # Build from a clean private snapshot. It must never enter the upload directory.
    $archive = Join-Path $stage 'build-input.zip'
    git archive --format=zip --output=$archive $commit
    if ($LASTEXITCODE -ne 0) { throw 'Source export failed' }
    Expand-Archive -LiteralPath $archive -DestinationPath $src
    $inputs = Join-Path $src 'work/Source'
    & "$inputs/build.cmd"
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $exe = "$inputs/$base.exe"
    & "$src/tests/Smoke.ps1" -Exe $exe
    if ((Get-Item -LiteralPath $exe).Length -gt $limit) { throw 'Executable exceeds client limit' }
    $info=[Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if($info.ProductVersion -cne $version -or $info.FileVersion -cne $candidate.FileVersion){throw 'Published version mismatch'}
    $files = @($exe,"$inputs/README.md","$inputs/RELEASE_NOTES.md","$src/LICENSE","$src/THIRD_PARTY_NOTICES.md","$src/SECURITY.md")
    Copy-Item -LiteralPath $files -Destination $bin
    @("HUNGER Buddy $version","Windows x64","Release tag: v$version") |
        Set-Content -Path "$bin/BUILD.txt" -Encoding ASCII
    $win = Join-Path $out "$base-win-x64.zip"
    Compress-Archive -Path "$bin/*" -DestinationPath $win
    if ((Get-Item -LiteralPath $win).Length -gt $limit) { throw "Windows ZIP exceeds the $prefix updater limit." }
    Expand-Archive -LiteralPath $win -DestinationPath "$stage/check"
    $names = @("$base.exe",'BUILD.txt','README.md','RELEASE_NOTES.md','LICENSE','THIRD_PARTY_NOTICES.md','SECURITY.md')
    if (Compare-Object $names @(Get-ChildItem "$stage/check" -Name -Force)) { throw 'Unexpected ZIP contents' }
    foreach ($name in $names) {
        if ((Get-FileHash "$stage/check/$name").Hash -ne (Get-FileHash "$bin/$name").Hash) { throw "Failed ZIP check: $name" }
    }
    $hashes = foreach ($file in @($win,$exe)) {
        (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($file)
    }
    $hashes | Set-Content "$out/SHA256SUMS.txt" -Encoding ASCII
    New-Item -ItemType Directory -Path $dest | Out-Null
    Copy-Item -LiteralPath $win,"$out/SHA256SUMS.txt" -Destination $dest
    if(Compare-Object @("$base-win-x64.zip",'SHA256SUMS.txt') @(Get-ChildItem -LiteralPath $dest -Name -Force)){
        throw 'Unexpected public release files'
    }
    Write-Output "Verified local package at $dest"
} finally {
    Pop-Location
    if ($stage -and (Test-Path -LiteralPath $stage)) {
        $check = Get-Item -LiteralPath $stage
        if ($check.Parent.FullName -eq $tempRoot -and $check.Name -match '^hunger-build-[0-9a-f]{32}$' -and
            !($check.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            Remove-Item -LiteralPath $check.FullName -Recurse -Force
        }
    }
}
