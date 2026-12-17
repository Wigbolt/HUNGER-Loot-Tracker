# SPDX-License-Identifier: GPL-3.0-only
param([Parameter(Mandatory=$true)][string]$Exe)
$ErrorActionPreference = 'Stop'
$path = (Resolve-Path -LiteralPath $Exe).ProviderPath
$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($path)
if ($info.CompanyName -ne 'Wigbolt' -or [IO.Path]::GetFileName($path) -ne "LootTracker-$($info.ProductVersion).exe") {
    throw 'Unexpected author or version metadata'
}
# A single-file .NET launcher is a native PE. Run managed checks using the target runtime.
$src = (Resolve-Path "$PSScriptRoot/../work/Source").Path
$assembly = "$src/bin/Release/net10.0-windows10.0.19041.0/win-x64/LootTracker.dll"
& dotnet build "$src/Tracker.csproj" -p:Harness=Smoke -c Release -o "$src/bin/check" -v:q
if ($LASTEXITCODE) { throw 'Smoke test build failed' }
& "$src/bin/check/Smoke.exe" $path $assembly $src
if ($LASTEXITCODE) { throw 'Smoke checks failed' }
$probe = Start-Process -FilePath $path -WindowStyle Hidden -ArgumentList '--runtime-probe' -PassThru
if (!$probe.WaitForExit(15000)) { $probe.Kill(); throw 'Launcher timed out' }
if ($probe.ExitCode -ne 62) { throw 'Launcher runtime check failed' }
Write-Output "PASS $($info.ProductVersion) x64, metadata, resources, geometry, preferences, updates and runtime"
