# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Use files from the same machine and boot. An overlap is not proof of causation.
param(
    [Parameter(Mandatory)][string]$Csv,
    [Parameter(Mandatory)][string]$Trace
)
$ErrorActionPreference='Stop'
$stream=Import-Csv -LiteralPath $Csv | Where-Object Application -eq 'Hunger-Win64-Shipping.exe' |
    Group-Object ProcessID,SwapChainAddress | Sort-Object Count -Descending | Select-Object -First 1
if (!$stream) { throw 'No HUNGER frames in the supplied CSV.' }
$cols=$stream.Group[0].PSObject.Properties.Name
$clock='QPCTime','CPUStartQPC','QPC' | Where-Object { $_ -in $cols } | Select-Object -First 1
if (!$clock) { throw 'Use PresentMon --qpc_time (integer ticks). Relative times cannot be aligned.' }
$frames=@($stream.Group | Where-Object { $_.$clock -match '^\d+$' } | Sort-Object { [long]$_.$clock })
if ($frames.Count -lt 2) { throw 'Need at least two valid QPC samples.' }
$count=0
foreach ($line in Get-Content -LiteralPath $Trace) {
    if ($line -match '^(SCAN SPIKE|PRICE PAINT) ') { $kind=$Matches[1] }
    elseif ($line -match '^qpc=\d+ hz=\d+ raid=') { $kind='PANEL' }
    elseif ($line -match '^qpc=\d+ hz=\d+ totalMs=') { $kind=if($line -match 'visibleSlots='){'PRICES'}else{'CAPTURE'} }
    else { continue }
    $fields=@{}
    foreach ($pair in [regex]::Matches($line,'(\w+)=([^\s]+)')) { $fields[$pair.Groups[1].Value]=$pair.Groups[2].Value }
    $t=[long]$fields.qpc
    $hz=[long]$fields.hz
    $duration=[double](($fields.total -replace 'ms$','') -replace ',','.')
    if ($kind -in 'PANEL','PRICES','CAPTURE') { $duration=[double]$fields.totalMs }
    if ($kind -eq 'PRICE PAINT') { $duration=[double]($fields.ms -replace ',','.') }
    if ($hz -le 0 -or $duration -le 0) { continue }
    $end=$t+$hz*$duration/1000
    if ($end -le [long]$frames[0].$clock -or $t -ge [long]$frames[-1].$clock) { continue }
    $lo=1
    $hi=$frames.Count-1
    while ($lo -lt $hi) {
        $mid=($lo+$hi) -shr 1
        if ([long]$frames[$mid].$clock -le $t) { $lo=$mid+1 } else { $hi=$mid }
    }
    $peak=0
    $modes=@()
    for ($i=$lo; $i -lt $frames.Count -and [long]$frames[$i-1].$clock -lt $end; $i++) {
        $interval=([long]$frames[$i].$clock-[long]$frames[$i-1].$clock)*1000.0/$hz
        $peak=[Math]::Max($peak,[double]$interval)
        $modes+=$frames[$i].PresentMode
    }
    $count++
    [pscustomobject]@{
        Event=$kind; QPC=$t; BuddyMs=$duration; Source=$fields.source; Mode=$fields.mode
        Clock=$clock; OverlappingIntervals=$modes.Count; LongestIntervalMs=[Math]::Round($peak,3)
        PresentModes=($modes | Select-Object -Unique) -join ', '
    }
}
if (!$count) { Write-Warning 'No trace events overlap the selected capture. Check the profile, recording interval and QPC clock.' }
