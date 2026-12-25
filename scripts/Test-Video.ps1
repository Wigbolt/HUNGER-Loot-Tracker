#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([ValidateSet('Quick','Full')]$Mode='Quick',
    [string]$Library="$HOME/Videos/NVIDIA/Hunger-Win64-Shipping.exe",
    [string]$Decoder=$env:HB_FFMPEG,[string]$Prepared,[string]$Output)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Candidate.ps1"
$root=(Resolve-Path "$PSScriptRoot/..").Path
$build='RC'+((Read-Candidate $root).Version -split '\.')[-1]
$builds=if($Mode -eq 'Full'){'RC181','RC182',$build}else{$build}
$builds=@($builds)
if(!$Output){$Output="$root/outputs/video-$Mode-$(Get-Date -Format yyyyMMdd-HHmmssfff)"}
$dest=(New-Item -ItemType Directory $Output).FullName
Write-Host "Results in $dest"
if(!$Decoder){
    $cmd=Get-Command ffmpeg.exe -ErrorAction Ignore
    $Decoder=if($cmd){$cmd.Source}else{"$HOME/Documents/Codex/2026-12-14/ik/work/bench136/package/ffmpeg.exe"}
}
$Decoder=(Resolve-Path -LiteralPath $Decoder).Path
$shell=New-Object -ComObject WScript.Shell
$cases=@(Get-Content "$root/tests/Recordings.json" -Raw|ConvertFrom-Json|Where-Object {$Mode -eq 'Full' -or $_.quick})
$paths=@{}
foreach($case in $cases){
    if($case.id -notmatch '^[A-Za-z0-9_-]+$' -or $paths.ContainsKey($case.id) -or !$case.manual){throw "Invalid manifest $($case.id)"}
    $file=(Resolve-Path -LiteralPath (Join-Path $Library $case.file)).Path
    if($file.EndsWith('.lnk')){$file=$shell.CreateShortcut($file).TargetPath}
    if(!$file.EndsWith('.mp4') -or (Get-Item -LiteralPath $file).Length -ne $case.bytes){throw "Check original $file"}
    $paths[$case.id]=$file
}
function Confirm-Idle {
    & "$root/tests/Require-IdleGame.ps1"
    if(Get-Process 'LootTracker*',PresentMon*,LocalPerf -ErrorAction Ignore){throw 'Close Buddy and performance tools first.'}
}
Confirm-Idle
foreach($version in $builds){& "$PSScriptRoot/Build-Video.ps1" $version $dest}
$cases|ConvertTo-Json -Depth 6|Set-Content "$dest/cases.json"
$number=0
foreach($case in $cases){
    $id=$case.id
    $file=$paths[$id]
    $start=0;$length=[int]$case.durationMs
    $fps=if($case.samples){$case.samples}else{1}
    $hints=''
    if($case.hints){$hints="$dest/$id.csv";$case.hints|Set-Content $hints}
    if($Mode -eq 'Quick' -and $case.quickMs){$start=$case.startMs;$length=$case.quickMs}
    if($Prepared -and $fps -eq 1 -and $Mode -eq 'Full'){
        $source=Join-Path $Prepared "$id.mkv"
        if((Get-Content -LiteralPath "$source.ok" -First 1) -ne $file -or
            (Get-Item $source).LastWriteTimeUtc -lt (Get-Item $file).LastWriteTimeUtc){throw "Invalid prepared input $id"}
        $file=$source
    }
    for($i=0;$i -lt $builds.Count;$i++){
        Confirm-Idle
        $version=$builds[($number+$i)%$builds.Count]
        & "$PSScriptRoot/Run-Video.ps1" $version $dest $id $file $Decoder $case.size $fps $start $length $hints
        $count=(Import-Csv "$dest/$version/$id/performance.csv"|Select-Object -Last 1).frames
        $expected=if($length){$fps*$length/1000}else{$fps*$case.seconds}
        if([math]::Abs([long]$count-$expected) -gt 2){throw "Truncated recording $id $version"}
    }
    if($Mode -eq 'Full' -and $case.extraSamples){
        foreach($rate in $case.extraSamples){
            Confirm-Idle
            $trial="$id-$rate"
            & "$PSScriptRoot/Run-Video.ps1" $build $dest $trial $file $Decoder $case.size $rate $start $length $hints
            & "$PSScriptRoot/Check-Transfer.ps1" "$dest/$build/$trial" $case
        }
    }
    $number++
}
& "$PSScriptRoot/Compare-Video.ps1" -Output $dest -Builds $builds -Cases $cases
