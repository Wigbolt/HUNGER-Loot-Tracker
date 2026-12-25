# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param($Directory,$Case)
$ErrorActionPreference='Stop'
$frames=@(Import-Csv "$Directory/frames.tsv" -Delimiter "`t")
foreach($move in $Case.manual|Where-Object transferFrom){
    $before=$frames|Where-Object {[int]$_.ms -le $move.transferFrom}|Select-Object -Last 1
    $after=@($frames|Where-Object {[int]$_.ms -ge $move.ms})
    $expected="$($move.item)*$($move.quantity)"
    if(!$before -or !$after.Count -or !($before.items.Contains("=$expected;")) -or
       !($frames|Where-Object title -eq $move.item)){throw "Missing title or source $Directory"}
    foreach($row in $frames|Where-Object {[int]$_.ms -ge $move.transferFrom}){
        $copies=@(($row.items -split ';')|Where-Object {$_.EndsWith("=$expected")})
        if($copies.Count -gt 1 -or $row.loot -ne $before.loot){throw "Unstable value at $($row.ms) $Directory"}
    }
    foreach($row in $after){
        if($row.box -ne $move.item -or [string]$row.protected -ne [string]$move.protected){throw "Unconfirmed transfer $Directory"}
    }
    Write-Host "PASS $Directory $expected $($before.loot)c"
}
