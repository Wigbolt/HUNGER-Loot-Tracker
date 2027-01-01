# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
$ErrorActionPreference='Stop'
. "$PSScriptRoot/../scripts/RegressionMetrics.ps1"
function Assert-Rejected([scriptblock]$Action){
    try{& $Action | Out-Null}catch{return}
    throw 'Invalid measurement accepted'
}
$cases=@{
    'Paint.P95ms'=@(150,100,100,100,100)
    'Paint.P99ms'=@(109,109,109,109,109)
    'Game.P99ms'=@(111,111,111,111,100)
    'Game.Low1PctFPS'=@(94,94,94,94,94)
    'Game.Above25ms'=@(1,1,1,1,1)
}
$rows=foreach($key in $cases.Keys){
    foreach($round in 1..5){
        foreach($build in 'RC163','RC179','Next'){
            $value=if($build -eq 'Next'){$cases[$key][$round-1]}elseif($key -match 'Above'){0}else{100}
            [pscustomobject]@{Build=$build;Round=$round;Metric=$key;Value=$value}
        }
    }
}
$report=@(Compare-RegressionRuns $rows Next RC163,RC179 5)
$review=@($report | Where-Object Status -eq REVIEW)
if($report.Count -ne 10 -or $review.Count -ne 6 -or ($review.Metric -match 'Paint') -or
   ($report | Where-Object {$_.Metric -match 'Above' -and $null -ne $_.DeltaPct})){throw 'Invalid regression classification'}
Assert-Rejected {Compare-RegressionRuns ($rows+$rows[0]) Next RC163,RC179 5}
Assert-Rejected {Compare-RegressionRuns $rows[1..($rows.Count-1)] Next RC163,RC179 5}
Assert-Rejected {Compare-RegressionRuns $rows Next RC163,RC179 4}
Write-Output 'PASS paired medians, spike tolerance, zero baseline, FPS direction, missing and duplicate rounds'

# End-to-end synthetic PresentMon data. Never mix with real measurements.
. "$PSScriptRoot/../scripts/Candidate.ps1"
$candidate='RC'+((Read-Candidate "$PSScriptRoot/..").FileVersion.Split('.')[-1])
$dir=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-fps-'+[guid]::NewGuid().ToString('N')))
try{
    $fixture="$dir/inventory.log"
    'BENCH 0 0.0002 0.4000 6.8123 2.1000 0.0010 48 37200 200 0' | Set-Content $fixture
    Assert-Rejected {Read-FirstDisplay $fixture Next 1 3}
    'DISPLAY 0 threadJitMs=2.2510 processPauseMs=0.0100' | Add-Content $fixture
    $first=Read-FirstDisplay $fixture Next 1 3
    if($first.FirstMs -ne 6.8123 -or $first.AllocatedBytes -ne 37200 -or
        $first.ThreadJitMs -ne 2.251 -or $first.ProcessPauseMs -ne .01){throw 'First display fields'}
    Write-Output 'PASS first display time, allocation and runtime counters'
    $pidValue=100
    foreach($build in 'Game','RC163','RC179',$candidate){
        $mode=if($build -eq 'Game'){'E'}else{'Tracker'}
        foreach($round in 1..5){
            $pidValue++
            $ms=if($build -eq $candidate){12}else{10}
            $line="Hunger-Win64-Shipping.exe,$pidValue,0xbeef,Flip,$ms"
            $csv=@('Application,ProcessID,SwapChainAddress,PresentMode,MsBetweenPresents',
                   'Other.exe,1,1,Other,200','Hunger-Win64-Shipping.exe,2,2,Other,50')
            $csv+=@($line)*[int](12000/$ms)
            $csv | Set-Content "$dir/$build-$mode-$round.csv"
        }
    }
    $compare="$PSScriptRoot/../scripts/Compare-Game.ps1"
    & $compare -Session $dir.FullName 6>$null | Out-Null
    $report=Import-Csv "$dir/Tracker-comparison.csv"
    $runs=Import-Csv "$dir/Tracker-runs.csv"
    if($runs.Count -ne 20 -or $report.Count -ne 24 -or
        ($report | Where-Object {$_.Metric -eq 'P99ms' -and $_.Status -eq 'REVIEW'}).Count -ne 3 -or
        $runs[0].PresentModes -ne 'Flip (1200)' -or $runs[0].Streams -ne 2){throw 'Incorrect game metrics'}
    Assert-Rejected {& $compare -Session $dir.FullName -FailOnReview 6>$null}
    Copy-Item "$dir/Game-E-1.csv" "$dir/Game-E-2.csv" -Force
    Assert-Rejected {& $compare -Session $dir.FullName}
    Write-Output 'PASS simulated game recordings, dominant stream, repeated files and review exit'
}finally{
    if($dir.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $dir.Name -match '^hb-fps-[a-f0-9]{32}$' -and !$dir.LinkType){
        Remove-Item -LiteralPath $dir.FullName -Recurse -Force
    }
}
