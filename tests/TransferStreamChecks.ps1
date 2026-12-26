#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Synthetic output only. No decoder or private recordings required.
$ErrorActionPreference='Stop'
$root=New-Item -ItemType Directory "$env:TEMP/hb-transfer-$([guid]::NewGuid().ToString('N'))"
$scripts="$PSScriptRoot/../scripts"
try {
    $move=@{ms=1437;kind='inventory';slot=100;transferFrom=562;item='A (B)';quantity=1;protected=10}
    $case=@{id='Move';ratio='16x9';durationMs=2000;manual=@($move)}
    function Write-Sample($build,$fps,$middle,[int]$cut=0){
        $dir=New-Item -ItemType Directory -Force "$root/$build/Move"
        $total=2*$fps-$cut
        $events=foreach($i in 0..($total-1)){[pscustomobject]@{ms=[math]::Floor(($i+.5)*1000/$fps)}}
        $events | Export-Csv "$dir/results.tsv" -Delimiter "`t"
        $panels=foreach($event in $events){
            $ms=$event.ms
            $box=$ms -ge $move.ms
            $items=if($box){'100=A (B)*1;'}elseif($ms -in 812,937,833){$middle}else{'1=A (B)*1;'}
            [pscustomobject]@{ms=$ms;panel='inventory';items=$items;loot=10;title='A (B)';valid=1
                box=if($box){'A (B)'}else{'-'};protected=if($box){10}else{0};bytes=20;geometryUs=2;micros=100}
        }
        $panels | Export-Csv "$dir/frames.tsv" -Delimiter "`t"
        @('elapsedMs,frames,panels,processors,trackerCpuMs,trackerPeakRam,decoderCpuMs',
            "500,$total,$total,2,20,1048576,10") | Set-Content "$dir/performance.csv"
    }
    function Reject([scriptblock]$check,$reason){
        try { & $check } catch { if($_.Exception.Message -like $reason){return}; throw }
        throw "Expected $reason"
    }
    $score={& "$scripts/Compare-Video.ps1" -Output $root -Builds Reference,Candidate -Cases @($case)}
    $extra={& "$scripts/Check-Transfer.ps1" "$root/Candidate/Move" $case -Samples 9}
    Write-Sample Reference 8 '1=A (B)*1;'
    Write-Sample Candidate 8 '2=A (B)*1;3=Other*2;'
    & $score
    foreach($bad in '1=A (B)*1;100=A (B)*1;','100=A (B)*2;','1=A (B)*1;100=A (B)*2;'){
        Write-Sample Candidate 8 $bad
        Reject $score 'Manual checkpoint failures*'
        $s=Import-Csv "$root/summary.csv" | Select-Object -Last 1
        if($s.DuplicateTransfers -ne '1' -or $s.TransferDelta -ne '0'){throw 'Expected one affected transfer and unchanged endpoint'}
    }
    Write-Sample Candidate 9 '1=A (B)*1;'
    & $extra
    Write-Sample Candidate 9 '1=A (B)*1;' 3
    Reject $extra 'Incomplete transfer replay*'
    Write-Sample Candidate 9 '100=A (B)*2;'
    Reject $extra 'Unstable value at 833*'
    Write-Output 'PASS transient duplicates, corrected endpoint, off-grid transfer and truncated input'
} finally {
    if($root.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $root.Name -match '^hb-transfer-[0-9a-f]{32}$' -and !$root.LinkType){
        Remove-Item -LiteralPath $root.FullName -Recurse -Force
    }
}
