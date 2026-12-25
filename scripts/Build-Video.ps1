# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([string]$Build,[string]$Output)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$refs=@{RC181='9cce536db41974cf8ffc76ab9f803e25bb293a0b';RC182='32b44dad340b4f6ab68d6e8e44545162d1994ced'}
$tree=$root
if($refs.ContainsKey($Build)){
    $tree=Join-Path $Output "$Build-src"
    git -C $root archive --format=zip --output="$tree.zip" $refs[$Build] work/Source tests
    if($LASTEXITCODE){throw "Missing reference $Build"}
    Expand-Archive "$tree.zip" $tree -Force
    foreach($test in 'Replay.cs','ReplayPerformance.cs','FixtureInput.cs','Stage-Input.ps1'){
        Copy-Item "$root/tests/$test" "$tree/tests/" -Force
    }
}
dotnet build "$tree/work/Source/Tracker.csproj" -t:Rebuild -c Release -p:Harness=Replay -o "$Output/$Build-bin" -v:q
if($LASTEXITCODE){throw "Replay build failed for $Build"}
if((Get-Item "$Output/$Build-bin/Replay.dll").VersionInfo.ProductVersion -ne "1.0.0-rc.$($Build.Substring(2))"){throw "Wrong build for $Build"}
