# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Build the same deterministic, offscreen price fixture against either tree.
param([Parameter(Mandatory)][string]$Project,[Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Project).Path
$out=(New-Item -ItemType Directory -Path $Stage).FullName
$src=(New-Item -ItemType Directory -Path "$out/work/Source").FullName
New-Item -ItemType Directory "$out/tests" | Out-Null
Get-ChildItem "$root/work/Source" -File | Where-Object Extension -ne '.exe' | Copy-Item -Destination $src
Copy-Item "$PSScriptRoot/Stage-Input.ps1","$PSScriptRoot/FixtureInput.cs","$PSScriptRoot/Replay.cs","$PSScriptRoot/ReplayPerformance.cs","$PSScriptRoot/PriceReplay.cs" "$out/tests"
Copy-Item "$PSScriptRoot/../work/Source/Tracker.csproj" $src
dotnet run --project "$PSScriptRoot/../scripts/audit/Audit.csproj" -c Release -- --stage-replay $src
if($LASTEXITCODE){throw "Replay input validation failed"}
$project="$src/Tracker.csproj"
if(Test-Path "$src/PriceProbe.cs"){
    $xml=[IO.File]::ReadAllText($project).Replace('<DebugType>','<DefineConstants>$(DefineConstants);PRICE_TRACE</DefineConstants><DebugType>')
    [IO.File]::WriteAllText($project,$xml)
}
dotnet build $project -c Release -p:Harness=Replay -o "$out/bin" -v:q
if($LASTEXITCODE){throw "Price fixture compilation failed"}
# Run bin/Replay.exe --prices raw-file output-prefix. Supply uncompressed
# 2560x1440 BGRA at 8 fps. TSV has recognition rows and CSV has price timings.
