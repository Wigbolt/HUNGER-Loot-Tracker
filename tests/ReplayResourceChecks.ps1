# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
$ErrorActionPreference='Stop'
. "$PSScriptRoot/ReplayResources.ps1"
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('loot-metrics-'+[guid]::NewGuid().ToString('N')))
$root=$stage.FullName
$file=Join-Path $stage.FullName 'performance.csv'
try {
    # Two logical CPUs. Unequal intervals and a short final interval test weighting.
    @(
        'elapsedMs,frames,panels,processors,trackerCpuMs,trackerRam,trackerPeakRam,trackerPrivate,decoderCpuMs,decoderRam,decoderPeakRam,decoderPrivate,managedBytes,gen0,gen1,gen2'
        '0,0,0,2,0,1048576,1048576,1048576,0,2097152,2097152,3145728,0,0,0,2'
        '500,10,10,2,500,3145728,4194304,2097152,100,2097152,3145728,3145728,0,1,0,2'
        '1400,20,12,2,500,3145728,4194304,2097152,280,2097152,3145728,3145728,0,2,1,3'
        '1500,25,12,2,650,3145728,4194304,2097152,300,2097152,3145728,3145728,0,2,1,3'
    )|Set-Content -LiteralPath $file -Encoding ASCII
    $reading=Measure-ReplayResources $stage.FullName 8
    $expected=@{
        'Tracker CPU mean (%)'=21.67
        'Tracker CPU peak (%)'=50
        'Decoder CPU mean (%)'=10
        'Tracker RAM mean (MiB)'=2.7
        'Tracker RAM peak (MiB)'=4
        'Tracker private peak (MiB)'=2
        'Decoder RAM peak (MiB)'=3
        'Tracker CPU ms per frame'=26
        'Inventory or loot (CPU ms per frame)'=50
        'No panel (CPU ms per frame)'=30
        'Video interval at peak CPU'='00:00:00.0 - 00:00:01.2'
        'Managed collections (gen 2)'=1
    }
    foreach($key in $expected.Keys){
        if($reading[$key] -ne $expected[$key]){throw "Incorrect $key = $($reading[$key])"}
    }
    foreach($name in 'CPU','RAM'){
        $chart=New-ResourceChart $stage.FullName $name $reading
        if(([regex]::Matches($chart,'<polyline')).Count -ne 2){throw "Missing $name series"}
    }
    Write-Output 'PASS replay CPU normalization, memory weighting, process separation and charts'
    # Equal totals hide two missing timestamps. An invalid final panel never recovers.
    foreach($side in 'A','B'){
        $dir=(New-Item -ItemType Directory -Path "$root/$side").FullName
        Copy-Item -LiteralPath $file -Destination $dir
        '{"Fps":8,"Profile":"Exploratory","Version":"test"}' | Set-Content "$dir/run.json"
        @('ms';0..24 | ForEach-Object {62+125*$_}) | Set-Content "$dir/results.tsv"
        $index=if($side -eq 'A'){0..11}else{0..2+5..11+13..14}
        $index | ForEach-Object {
            $i=$_
            [pscustomobject]@{ms=62+125*$i;panel='inventory';loot=1+[int]($side -eq 'B' -and $i -eq 1);micros=1000*($i+1)
                valid=[int]($side -eq 'A' -or $i -ne 11);unknown=0;loading=0;stacks=0}
        } | Export-Csv "$dir/frames.tsv" -Delimiter "`t"
    }
    & "$PSScriptRoot/ReplayReport.ps1" -Folder "$root/A"
    $m=(Get-Content "$root/A/summary.json" -Raw | ConvertFrom-Json).Metrics
    if($m.'Offered frames' -ne 25 -or $m.'Frames without panel' -ne 13 -or
       $m.'Median scan (ms)' -ne 6 -or $m.'P99 scan (ms)' -ne 12){
        throw 'Incorrect replay coverage or p99'
    }
    function Assert-ReplayRejected([scriptblock]$run,[string]$reason){
        try { & $run | Out-Null } catch { if($_.Exception.Message -like $reason){return}; throw }
        throw "Expected rejection: $reason"
    }
    $frameLog="$root/B/frames.tsv"
    $saved=Get-Content $frameLog
    $report={ & "$PSScriptRoot/ReplayReport.ps1" -Folder "$root/B" }
    $compare="$PSScriptRoot/../scripts/Compare-Video.ps1"
    $case=@{id='B';manual=@(@{ms=62;kind='inventory';loot=1})}
    $score={ & $compare -Output $root -Builds '.' -Cases @($case) }
    try {
        Assert-ReplayRejected { & $compare -Output $root -Builds '.' -Cases @() } 'Missing builds or replay cases'
        Assert-ReplayRejected { & $compare -Output $root -Builds '.' -Cases @(@{id='B'}) } 'Missing manual checkpoints*'
        $saved[0..1] | Set-Content $frameLog
        Assert-ReplayRejected $report 'Incomplete panel stream'
        $saved -replace 'micros','missing' | Set-Content $frameLog
        Assert-ReplayRejected $report 'Invalid panel row at 62'
        Assert-ReplayRejected $score 'Invalid panel row . B 62'
        # Preserve the count but replace the second timestamp with the first.
        $saved -replace '^"187"','"62"' | Set-Content $frameLog
        Assert-ReplayRejected $score 'Invalid panel row . B 62'
        Assert-ReplayRejected $report 'Invalid panel row at 62'
    } finally { $saved | Set-Content $frameLog }
    Write-Output 'PASS empty checkpoint sets, missing timings, duplicate timestamps and partial reports rejected'
    $pairScript="$PSScriptRoot/PairedReliability.ps1"
    $p=& $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B"
    if($p.Offered -ne 25 -or $p.AfterValid -ne 11 -or $p.AfterNoFreshSnapshot -ne 1 -or
       $p.MatchedPanels -ne 10 -or $p.ChangedPanelData -ne 1 -or $p.BeforePanelP99ms -ne 12 -or
       $p.MissingVsBefore -ne 2 -or $p.AddedVsBefore -ne 2 -or $p.LostValid -ne 3 -or
       $p.Recovered -ne 1 -or $p.Unrecovered -ne 1 -or $p.MaxRecoveryMs -ne 375 -or
       $p.Matched -ne 9 -or $p.ChangedReading -ne 1 -or $p.BeforeP50ms -ne 7 -or
       $p.BeforeP95ms -ne 11 -or $p.BeforeP99ms -ne 11 -or $p.AfterCpuMsPerFrame -ne 26 -or $p.AfterPeakMiB -ne 4){
        throw 'Paired reliability mismatch'
    }
    (Get-Content "$root/B/results.tsv") -replace '^3062$','3063' | Set-Content "$root/B/results.tsv"
    try { & $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B"; throw 'Accepted different timestamps' }
    catch { if($_.Exception.Message -notlike '*timeline mismatch*'){throw} }
    Copy-Item "$root/A/results.tsv" "$root/B/results.tsv" -Force
    (Get-Content "$root/B/frames.tsv" -First 1) | Set-Content "$root/B/frames.tsv"
    try { & $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B"; throw 'Accepted truncated panel log' }
    catch { if($_.Exception.Message -ne 'Incomplete panel stream'){throw} }
    (Get-Content $file) -replace '^(\d+,\d+),\d+,','${1},0,' | Set-Content "$root/B/performance.csv"
    $empty=& $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B"
    if($empty.MissingVsBefore -ne 12 -or $empty.AfterNoPanel -ne 25 -or $empty.Matched -or
       $null -ne $empty.AfterP99ms){throw 'Silent total panel loss'}
    # Rescore a one-Hz clip. Timing pairs include unchanged inventory snapshots.
    Copy-Item $file "$root/B/performance.csv" -Force
    foreach($side in 'A','B'){
        @('ms';0..24 | ForEach-Object {500+1000*$_}) | Set-Content "$root/$side/results.tsv"
    }
    $rows=@(Import-Csv "$root/A/frames.tsv" -Delimiter "`t")
    foreach($row in $rows){$row.ms=500+([int]$row.ms-62)*8}
    $rows | Export-Csv "$root/A/frames.tsv" -Delimiter "`t"
    foreach($row in $rows){$row.micros=[int]$row.micros-100}
    $rows[0].valid=0
    $rows | Export-Csv "$root/B/frames.tsv" -Delimiter "`t"
    try { & $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B"; throw 'Accepted wrong cadence' }
    catch { if($_.Exception.Message -ne 'Expected consecutive samples at 8 Hz'){throw} }
    $one=& $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B" -Fps 1
    if($one.InventoryPairs -ne 12 -or $one.InventoryFreshPairs -ne 11 -or $one.InventoryFaster -ne 12 -or
       $one.InventoryDeltaP50ms -ne -0.1 -or $one.MaxRecoveryMs -ne 2000){throw 'One-Hz paired timing mismatch'}
    Write-Output 'PASS explicit 1 Hz, default cadence guard and paired inventory timing'
    if($one.InventoryReferenceFrames -ne 0){throw 'Legacy rows lack protected values'}
    # Use the same 12 panel times as the one-Hz fixture. Values move with the reference.
    foreach($case in 'early','late','never','interrupted','protected','switch','stale','unknown','same'){
        $reference=@(foreach($row in $rows){
            [pscustomobject]@{ms=$row.ms;panel='inventory';micros=1000;valid=1;items='1=Bronze Key*1;'
                loot=460+[int]$row.ms;protected=0;coins=[int]$row.ms}
        })
        $candidate=@(foreach($row in $reference){$row.psobject.Copy()})
        $candidate[0].valid=0
        $expected=2000; $misses=1; $eligible=12
        switch($case){
            'late' {$candidate[1].loot=$candidate[2].loot=0; $expected=4000; $misses=3}
            'never' {foreach($row in $candidate){$row.items=''}; $expected=$null; $misses=12}
            'interrupted' {$candidate[2].protected=460; $expected=4000; $misses=2}
            'protected' {$candidate[0].valid=1; $candidate[0].protected=460}
            'stale' {$reference[2].valid=0; $expected=$null; $eligible=11}
            'switch' {$reference[2].panel=$candidate[2].panel='container'; $expected=$null; $eligible=11}
            'unknown' {$reference[2].protected=$candidate[2].protected=''; $expected=$null; $eligible=11}
            'same' {$candidate[0].valid=1; $candidate[2].micros=2000; $expected=$null; $misses=0}
        }
        $reference | Export-Csv "$root/A/frames.tsv" -Delimiter "`t"
        $candidate | Export-Csv "$root/B/frames.tsv" -Delimiter "`t"
        $pair=& $pairScript -BeforeFolder "$root/A" -AfterFolder "$root/B" -Fps 1
        $validMs=if($case -notin 'protected','switch','stale','same'){2000}
        if($pair.InventoryReferenceFrames -ne $eligible -or $pair.InventoryReferenceMisses -ne $misses -or
           $pair.InventoryReferenceRecovered -ne [int]($null -ne $expected) -or
           $pair.InventoryReferenceUnrecovered -ne [int]($null -eq $expected -and $misses -gt 0) -or
           $pair.InventoryReferenceMaxRecoveryMs -ne $expected -or
           $pair.MaxRecoveryMs -ne $validMs){
            throw "Inventory reference mismatch $case $($pair|ConvertTo-Json -Compress)"
        }
        Write-Output "PASS inventory reference $case misses=$misses recoveredMs=$expected"
    }
    Write-Output 'PASS paired coverage, p99, recovery, resource counters, timestamp mismatch and total panel loss'
} finally {
    foreach($side in 'A','B'){
        if(Test-Path "$root/$side"){
            Get-ChildItem -LiteralPath "$root/$side" -File | Remove-Item
            Remove-Item -LiteralPath "$root/$side"
        }
    }
    if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
    Remove-Item -LiteralPath $stage.FullName
}
