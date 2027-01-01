# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([string]$Build,[string]$Output,[ValidatePattern('^[0-9a-f]{40}$')][string]$Reference)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$refs=@{RC181='9cce536db41974cf8ffc76ab9f803e25bb293a0b';RC182='32b44dad340b4f6ab68d6e8e44545162d1994ced'}
$tree=$root
$expected="1.0.0-rc.$($Build.Substring(2))"
if($Build -eq 'Reference'){
    if(!$Reference){throw 'Expected a full reference commit'}
    $refs.Reference=$Reference
}
if($refs.ContainsKey($Build)){
    $tree=Join-Path $Output "$Build-src"
    git -C $root archive --format=zip --output="$tree.zip" $refs[$Build] work/Source tests
    if($LASTEXITCODE){throw "Missing reference $Build"}
    Expand-Archive "$tree.zip" $tree -Force
    if($Build -eq 'Reference'){
        $source=Get-Content "$tree/work/Source/Loot.cs" -Raw
        if($source -notmatch 'AssemblyInformationalVersion\("([\d.]+-rc\.\d+)"\)'){throw 'Unknown reference version'}
        $expected=$Matches[1]
        Copy-Item "$root/tests/PriceReplay.cs" "$tree/tests/" -Force
    }
    foreach($test in 'Replay.cs','ReplayPerformance.cs','FixtureInput.cs','Stage-Input.ps1'){
        Copy-Item "$root/tests/$test" "$tree/tests/" -Force
    }
}
dotnet build "$tree/work/Source/Tracker.csproj" -t:Rebuild -c Release -p:Harness=Replay -o "$Output/$Build-bin" -v:q
if($LASTEXITCODE){throw "Replay build failed for $Build"}
if((Get-Item "$Output/$Build-bin/Replay.dll").VersionInfo.ProductVersion -ne $expected){throw "Wrong build for $Build"}
