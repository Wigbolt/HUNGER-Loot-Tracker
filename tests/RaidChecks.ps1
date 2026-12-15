# SPDX-License-Identifier: GPL-3.0-only
$ErrorActionPreference = 'Stop'
$stage = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('raid-check-' + [guid]::NewGuid().ToString('N')))
Push-Location "$PSScriptRoot/../work/Source"
try {
    $exe = Join-Path $stage.FullName 'RaidChecks.exe'
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /main:RaidChecks "/out:$exe" /r:System.Runtime.Serialization.dll /r:System.Xml.dll /r:System.IO.Compression.dll /resource:eyes.dat,eyes /resource:catalog.dat,catalog /resource:digits.dat,digits /resource:coins.png,coins /resource:finds.dat,finds /resource:chateau.png,chateau Loot.cs Updates.cs Diagnostics.cs Installer.cs CoinPickup.cs EndScreen.cs AutoReport.cs Timeline.cs RaidTime.cs RaidCycle.cs StartScreen.cs ReportDetails.cs ..\..\tests\RaidChecks.cs ..\..\tests\DiagnosticChecks.cs ..\..\tests\HoverChecks.cs ..\..\tests\RaidTimeChecks.cs ..\..\tests\ReportDetailChecks.cs ..\..\tests\PartyChecks.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    & $exe
    if ($LASTEXITCODE) { throw 'Raid check failed' }
} finally {
    Pop-Location
    if ($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^raid-check-[0-9a-f]{32}$' -and
        !((Get-Item -LiteralPath $stage.FullName).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
