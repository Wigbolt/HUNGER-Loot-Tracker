#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Read saved Test-Video -Mode Checkpoints reports. No decoder or scanner.
[CmdletBinding()]
param(
    [Parameter(Mandatory,ParameterSetName='Test')][switch]$SelfTest,
    [Parameter(Mandatory,ParameterSetName='Report')][string]$Run,
    [Parameter(ParameterSetName='Report')][string]$Build
)
$ErrorActionPreference='Stop'

function Get-Score($source,$windows,$summary,$checks){
    # Only the versioned manual manifest supplies labels. Never infer them from scanner output.
    $clips=@{}; $labels=@{}; $stats=@{}; $results=@{}
    foreach($clip in $source){
        $clips.Add($clip.file,$clip)
        foreach($point in $clip.manual){
            $labels.Add("$($clip.id)/$($point.ms)",($point | ConvertTo-Json -Compress))
        }
    }
    foreach($row in $summary){$stats.Add($row.Id,$row)}
    foreach($row in $checks){
        $key="$($row.Id)/$($row.Ms)"
        if($results.ContainsKey($key)){throw "Duplicate check $key"}
        if(!$row.PSObject.Properties['Failures']){throw "Missing result $key"}
        $results.Add($key,$row)
    }
    $counts=foreach($w in $windows){
        $id=$w.id
        $clip=$clips[$w.file]
        $s=$stats[$id]
        if(!$clip -or !$s -or !$w.manual -or $s.Ratio -ne $clip.ratio -or $w.ratio -ne $clip.ratio -or
           $clip.size -ne $w.size -or $clip.bytes -ne $w.bytes -or $clip.samples -ne $w.samples -or
           $s.Frames -notmatch '^[1-9]\d*$' -or $s.Checks -ne $w.manual.Count){throw "Invalid window $id"}
        $stats.Remove($id)
        # Replay.cs labels the midpoint of each sampling bin, rounded down.
        $hz=if($clip.samples){$clip.samples}else{1}
        $length=if($w.quickMs){$w.quickMs}elseif($clip.durationMs){$clip.durationMs}else{1000*$clip.seconds}
        if([math]::Abs([int]$s.Frames-$length*$hz/1000) -gt 2){throw "Frame count mismatch $id"}
        $times=for($i=0;$i -lt [int]$s.Frames;$i++){
            $ms=[int]$w.startMs+[math]::Floor(($i+0.5)*1000/$hz)
            "$($clip.id)/$ms"
        }
        $closed=$failed=0
        foreach($point in $w.manual){
            $label="$($clip.id)/$($point.ms)"
            $key="$id/$($point.ms)"
            $row=$results[$key]
            if(!$row){throw "Missing check $key"}
            if(!$labels.ContainsKey($label)){throw "Duplicate or unexpected label $label"}
            if($label -notin $times -or $labels[$label] -cne ($point|ConvertTo-Json -Compress) -or
               $labels[$label] -cne $row.Expected){throw "Changed label $key"}
            $labels.Remove($label)
            $results.Remove($key)
            if($point.kind -eq 'closed'){$closed++}
            if($row.Failures){$failed++;continue}
            # Recheck labelled observations in checks.csv even when the producer reported success.
            # Compare as text so a blank or missing amount can never become zero.
            foreach($field in 'Loot','Protected'){
                if($null -ne $point.$field -and [string]$row.$field -cne [string]$point.$field){
                    throw "Wrong $field $key"
                }
            }
            # Replay.cs exports only slot 100 as Box, without its quantity.
            if($point.slot -eq 100 -and $point.item -and [string]$row.Box -cne $point.item){throw "Wrong Box $key"}
        }
        if($s.Failures -ne $failed){throw "Inconsistent failures $id"}
        [pscustomobject]@{Ratio=$clip.ratio;Clip=$clip.id;Times=$times;Manual=$w.manual.Count;Closed=$closed;Failed=$failed}
    }
    if($labels.Count){throw "Missing labels $($labels.Keys -join ', ')"}
    if(!$counts -or $stats.Count -or $results.Count){throw 'Empty report or unmatched rows'}
    foreach($ratio in @($counts.Ratio | Sort-Object -Unique)+'Total'){
        $group=@($counts | Where-Object { $ratio -eq 'Total' -or $_.Ratio -eq $ratio })
        $manual=[int]($group|Measure-Object -Sum Manual).Sum
        $closed=[int]($group|Measure-Object -Sum Closed).Sum
        [pscustomobject]@{
            Ratio=$ratio; Clips=@($group.Clip|Sort-Object -Unique).Count; Windows=$group.Count
            Frames=@($group.Times).Count; UniqueTimes=@($group.Times|Sort-Object -Unique).Count
            Manual=$manual; Positive=$manual-$closed; Closed=$closed; Failed=[int]($group|Measure-Object -Sum Failed).Sum
        }
    }
}

if($SelfTest){
    $open=[ordered]@{ms=1500;kind='inventory';slot=100;item='Gunsmith Recipe - Longboy';protected=1510}
    $closed=[ordered]@{ms=2500;kind='closed'}
    $other=[ordered]@{ms=62;kind='container';loot=0}
    $a=@{id='A';file='A.mp4';ratio='16x9';size='2560x1440';bytes=20;manual=@($open,$closed)}
    $b=@{id='B';file='B.mp4';ratio='16x10';size='2304x1440';bytes=10;manual=@($other);samples=8;durationMs=250}
    $windows=foreach($p in $a.manual){
        $w=$a.Clone()
        $w.id="A-$($p.ms)"; $w.startMs=$p.ms-1500; $w.quickMs=2000; $w.manual=@($p)
        $w
    }
    $windows+=$b
    $summary=foreach($w in $windows){[pscustomobject]@{Id=$w.id;Ratio=$w.ratio;Frames=2;Checks=1;Failures=0}}
    $checks=foreach($w in $windows){
        [pscustomobject]@{Id=$w.id;Ms=$w.manual[0].ms;Expected=($w.manual[0]|ConvertTo-Json -Compress);Failures=''}
    }
    $checks[0] | Add-Member -NotePropertyMembers @{Box='Gunsmith Recipe - Longboy';Protected='1510'}
    $checks[2] | Add-Member -NotePropertyName Loot -NotePropertyValue '0'
    $scores=@(Get-Score @($a,$b) $windows $summary $checks)
    $all=$scores[-1]
    if($all.Clips -ne 2 -or $all.Windows -ne 3 -or $all.Frames -ne 6 -or $all.UniqueTimes -ne 5 -or
       $all.Manual -ne 3 -or $all.Positive -ne 2 -or $all.Closed -ne 1 -or $all.Failed -ne 0 -or
       ($scores | Where-Object Ratio -eq '16x10').Closed -ne 0){throw 'Wrong coverage'}
    function Reject($pattern,$cases,$rows){
        try {$null=Get-Score @($a,$b) $cases $summary $rows}
        catch {if($_.Exception.Message -like $pattern){return}; throw}
        throw "Accepted invalid input $pattern"
    }
    Reject 'Duplicate check*' $windows @($checks[0],$checks[0],$checks[2])
    # Keep both row counts intact but relabel the overlapping time in the second window.
    $duplicate=$windows[1].Clone()
    $duplicate.manual=@($open)
    $copy=$checks[0].PSObject.Copy()
    $copy.Id=$duplicate.id
    Reject 'Duplicate or unexpected label*' @($windows[0],$duplicate,$b) @($checks[0],$copy,$checks[2])
    Reject 'Missing check*' $windows $checks[0..1]
    Reject 'Missing label*' $windows[0..1] $checks[0..1]
    foreach($field in 'Protected','Box','Loot'){
        $i=if($field -eq 'Loot'){2}else{0}
        $mutated=$checks.Clone()
        $mutated[$i]=$checks[$i].PSObject.Copy()
        foreach($bad in '0','1','','?',$null){
            if($bad -ceq $checks[$i].$field){continue}
            $mutated[$i].$field=$bad
            Reject "Wrong $field *" $windows $mutated
        }
        $mutated[$i].PSObject.Properties.Remove($field)
        Reject "Wrong $field *" $windows $mutated
    }
    $checks[0].Failures='panel missing'
    $checks[0].Protected=''
    Reject 'Inconsistent failures*' $windows $checks
    $summary[0].Failures=1
    if((Get-Score @($a,$b) $windows $summary $checks)[-1].Failed -ne 1){throw 'Lost reported failure'}
    $summary[0].Failures=0
    $checks[0].Failures=''
    $checks[0].Expected='{"ms":1500,"kind":"closed"}'
    Reject 'Changed label*' $windows $checks
    'PASS overlap, two rates, missing negatives, duplicate check/label, missing check/label, loot, protected value, box, reported failures and changed expectation'
    return
}

$source=Get-Content -LiteralPath "$PSScriptRoot/Recordings.json" -Raw | ConvertFrom-Json
$windows=Get-Content -LiteralPath "$Run/cases.json" -Raw | ConvertFrom-Json
$summary=Import-Csv -LiteralPath "$Run/summary.csv"
$checks=Import-Csv -LiteralPath "$Run/checks.csv"
if(!$Build){
    $choices=@($summary.Build | Where-Object {$_ -ne 'Reference'} | Sort-Object -Unique)
    if($choices.Count -ne 1){throw 'Select one build with -Build'}
    $Build=$choices[0]
}
$scores=@(Get-Score $source $windows ($summary|Where-Object Build -eq $Build) ($checks|Where-Object Build -eq $Build))
"$Build | Manual checkpoints from Recordings.json. UniqueTimes counts nominal clip/time pairs."
$scores | Format-Table -AutoSize | Out-Host
foreach($score in $scores){
    if(!$score.Closed -and $score.Ratio -ne 'Total'){Write-Warning "$($score.Ratio) lacks negative (closed) checkpoints"}
}
if($scores[-1].Failed){throw "$Build has failed checkpoints"}
