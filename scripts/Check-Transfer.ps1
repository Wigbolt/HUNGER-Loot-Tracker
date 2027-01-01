# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param($Directory,$Case,[ValidateRange(1,240)][int]$Samples)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/TransferCounts.ps1"
$frames=@(Import-Csv "$Directory/frames.tsv" -Delimiter "`t")
if($Samples){
    $states=@(Import-Csv "$Directory/results.tsv" -Delimiter "`t")
    $perf=Import-Csv "$Directory/performance.csv" | Select-Object -Last 1
    $expected=if($Case.durationMs){$Case.durationMs*$Samples/1000}else{$Case.seconds*$Samples}
    if(!$states.Count -or $states.Count -ne $perf.frames -or $frames.Count -ne $perf.panels -or
       [math]::Abs($states.Count-$expected) -gt 2){throw "Incomplete transfer replay $Directory"}
    $times=[Collections.Generic.HashSet[string]]::new()
    for($i=0;$i -lt $states.Count;$i++){
        $ms=[math]::Floor(($i+0.5)*1000/$Samples)
        if($states[$i].ms -ne [string]$ms){throw "Invalid transfer timestamp at index $i in $Directory"}
        [void]$times.Add($states[$i].ms)
    }
    foreach($row in $frames){
        if(!$times.Remove($row.ms)){throw "Unexpected transfer panel at $($row.ms) in $Directory"}
    }
}
foreach($move in $Case.manual|Where-Object transferFrom){
    $before=$frames|Where-Object {[int]$_.ms -le $move.transferFrom}|Select-Object -Last 1
    $after=@($frames|Where-Object {[int]$_.ms -ge $move.ms})
    $expected="$($move.item)*$($move.quantity)"
    if(!$before -or !$after.Count -or !($before.items.Contains("=$expected;")) -or
       !($frames|Where-Object title -eq $move.item)){throw "Missing title or source $Directory"}
    # At another rate the actual source sample may precede the labelled timestamp.
    foreach($row in $frames|Where-Object {[int]$_.ms -ge [int]$before.ms}){
        if((Test-DuplicateTransfer $row $move $before) -or $row.loot -ne $before.loot){throw "Unstable value at $($row.ms) $Directory"}
    }
    foreach($row in $after){
        if($row.box -ne $move.item -or [string]$row.protected -ne [string]$move.protected){throw "Unconfirmed transfer $Directory"}
    }
    Write-Host "PASS $Directory $expected $($before.loot)c"
}
