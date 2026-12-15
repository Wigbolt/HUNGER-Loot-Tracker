# SPDX-License-Identifier: GPL-3.0-only
param([switch]$Stress, [string]$Screens, [ValidateRange(0,2000000000)][int]$Seed=1, [ValidateRange(1,10000)][int]$Raids=40)
$ErrorActionPreference = 'Stop'
if ($Screens -and $Stress) { throw "Run -Screens and -Stress separately." }
if ($Screens) { $Screens=(Resolve-Path -LiteralPath $Screens -ErrorAction Stop).Path }
$stage = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('raid-check-' + [guid]::NewGuid().ToString('N')))
Push-Location "$PSScriptRoot/../work/Source"
try {
    $exe = Join-Path $stage.FullName 'RaidChecks.exe'
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /main:RaidChecks "/out:$exe" /r:System.Runtime.Serialization.dll /r:System.Xml.dll /r:System.IO.Compression.dll /resource:eyes.dat,eyes /resource:catalog.dat,catalog /resource:digits.dat,digits /resource:coins.png,coins /resource:finds.dat,finds /resource:chateau.png,chateau Loot.cs Updates.cs Diagnostics.cs Installer.cs CoinPickup.cs EndScreen.cs AutoReport.cs Timeline.cs RaidTime.cs RaidCycle.cs StartScreen.cs ReportDetails.cs ..\..\tests\RaidChecks.cs ..\..\tests\DiagnosticChecks.cs ..\..\tests\HoverChecks.cs ..\..\tests\RaidTimeChecks.cs ..\..\tests\ReportDetailChecks.cs ..\..\tests\PartyChecks.cs ..\..\tests\InventoryStress.cs ..\..\tests\DropStress.cs ..\..\tests\CoinStress.cs ..\..\tests\BagStress.cs ..\..\tests\ScreenPixels.cs ..\..\tests\IconPixels.cs ..\..\tests\HoverPixels.cs ..\..\tests\ScalePixels.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    if ($Screens) { & $exe $Screens }
    elseif ($Stress) { & $exe $Seed $Raids } else { & $exe }
    if ($LASTEXITCODE) { throw 'Raid check failed' }
} finally {
    Pop-Location
    if ($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^raid-check-[0-9a-f]{32}$' -and
        !((Get-Item -LiteralPath $stage.FullName).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
