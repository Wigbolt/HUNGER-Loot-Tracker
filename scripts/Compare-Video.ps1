# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([string]$Output,[string[]]$Builds,[object[]]$Cases)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/TransferCounts.ps1"
if(!$Builds.Count -or !$Cases.Count){throw 'Missing builds or replay cases'}
function Percentile($sorted,$p){
    if($sorted.Count){[math]::Round($sorted[[math]::Ceiling($sorted.Count*$p)-1]/1000,3)}
}
function ReadingKey($row){
    if(!$row){return 'closed'}
    @($row.panel,$row.items,$row.tags,$row.loot,$row.coins,$row.missing,$row.box,$row.title,$row.protected,$row.unknown,$row.loading,$row.stacks,$row.hover,$row.valid) -join '|'
}
$checks=[Collections.Generic.List[object]]::new()
$diffs=[Collections.Generic.List[object]]::new()
$summary=foreach($case in $Cases){
    $id=$case.id
    if(!$id -or !$case.manual.Count){throw "Missing manual checkpoints for $id"}
    $baseline=@{}
    foreach($build in $Builds){
        $dir="$Output/$build/$id"
        $data=@(Import-Csv "$dir/frames.tsv" -Delimiter "`t")
        $states=@(Import-Csv "$dir/results.tsv" -Delimiter "`t")
        $perf=Import-Csv "$dir/performance.csv"|Select-Object -Last 1
        if(!$states.Count -or $states.Count -ne $perf.frames -or $data.Count -ne $perf.panels){throw "Incomplete $build $id"}
        $panels=@{};$events=@{}
        foreach($row in $states){
            if($row.ms -notmatch '^\d+$' -or $events.ContainsKey($row.ms)){throw "Invalid sample time $build $id $($row.ms)"}
            $events.Add($row.ms,$row)
        }
        foreach($row in $data){
            if(!$events.ContainsKey($row.ms) -or $panels.ContainsKey($row.ms) -or
               $row.micros -notmatch '^\d+$' -or $row.loot -notmatch '^-?\d+$' -or $row.valid -notin '0','1'){
                throw "Invalid panel row $build $id $($row.ms)"
            }
            $panels.Add($row.ms,$row)
        }
        $missing=0;$wrong=0;$duplicates=0;$failures=0;$unknown=0;$delta=$null
        foreach($point in $case.manual){
            $ms=[string]$point.ms
            $p=$panels[$ms];$e=$events[$ms]
            $fail=@()
            if(!$e){$fail+='sample absent'}
            switch($point.kind){
                'closed' {if($p){$fail+='unexpected panel'}}
                'death' {if($e.death -ne 1){$fail+='death absent'}}
                'extracted' {if($e.extracted -ne 1){$fail+='extraction absent'}}
                {$_ -in 'loading','spawn','chateau','raidhud'} {
                    if($e.arrival -ne $point.kind -or ($point.map -and $point.map -ne $e.map)){$fail+="arrival $($e.arrival) $($e.map)"}
                }
                default {if($p.panel -ne $point.kind){$fail+="panel $($p.panel)"}}
            }
            if($point.title -and $point.title -ne $p.title){$fail+="title $($p.title)"}
            if($point.equipment -and ($p.items -split ';') -notcontains "E$($point.slot)=$($point.equipment)*1"){$fail+='equipment'}
            if($point.item){
                $seen=($p.items -split ';'|Where-Object {$_.StartsWith("$($point.slot)=")}) -replace '^[^=]+=',''
                if(!$seen -or $seen.StartsWith('?')){$unknown++}
                elseif(($seen -replace '\*\d+$','') -ne $point.item){$wrong++}
                if($seen -ne "$($point.item)*$($point.quantity)"){$fail+="slot $($point.slot) saw $seen"}
            }
            if($point.unitPrice){
                $value=if($point.slot -eq 100){$p.protected}else{$p.loot}
                if([int]$value -ne $point.quantity*$point.unitPrice){$fail+='single item valuation'}
            }
            foreach($metric in 'loot','protected'){
                if($null -ne $point.$metric -and [string]$point.$metric -ne [string]$p.$metric){$fail+="$metric $($p.$metric)"}
            }
            if($point.transferFrom){
                $before=$panels[[string]$point.transferFrom]
                $delta=[int]$p.loot-[int]$before.loot
                if(!$before -or $p.box -ne $point.item){$missing++;$fail+='missed transfer'}
                foreach($r in $data){
                    if([int]$r.ms -lt $point.transferFrom -or [int]$r.ms -gt $point.ms){continue}
                    if($fail -notcontains 'double transfer' -and (Test-DuplicateTransfer $r $point $before)){
                        $duplicates++;$fail+='double transfer'
                    }
                    if($before -and $r.loot -ne $before.loot -and $fail -notcontains 'value changed'){$fail+='value changed'}
                }
            }
            if($fail){$failures++}
            $checks.Add([pscustomobject]@{Id=$id;Build=$build;Ms=$ms;Expected=($point|ConvertTo-Json -Compress)
                Failures=$fail -join ', ';Loot=$p.loot;Box=$p.box;Protected=$p.protected})
        }
        foreach($ref in $baseline.Keys){
            $base=$baseline[$ref]
            foreach($time in @($events.Keys)+@($base.events.Keys|Where-Object {!$events.ContainsKey($_)})){
                $here=$events[$time];$there=$base.events[$time]
                $a=ReadingKey $base.panels[$time];$b=ReadingKey $panels[$time]
                if($a -cne $b -or "$there" -cne "$here"){
                    $diffs.Add([pscustomobject]@{Id=$id;Reference=$ref;Candidate=$build;Ms=$time;Before=$a;After=$b;PriorState="$there";State="$here"})
                }
            }
        }
        $baseline[$build]=@{panels=$panels;events=$events}
        $times=@($data|ForEach-Object {[long]$_.micros}|Sort-Object)
        $inv=@($data|Where-Object panel -eq inventory|ForEach-Object {[long]$_.micros}|Sort-Object)
        $cont=@($data|Where-Object panel -eq container|ForEach-Object {[long]$_.micros}|Sort-Object)
        $unresolved=0
        foreach($r in $data){$unresolved+=[int]$r.unknown+([regex]::Matches($r.items,'=\?\*')).Count}
        [pscustomobject]@{Id=$id;Ratio=$case.ratio;Build=$build;Frames=$states.Count;Inventory=$inv.Count;Container=$cont.Count
            Death=@($states|Where-Object death -eq 1).Count;Extract=@($states|Where-Object extracted -eq 1).Count
            Checks=$case.manual.Count;Failures=$failures;WrongKnown=$wrong;UnverifiedKnown=$unknown
            UnknownSlotFrames=$unresolved;MissedTransfers=$missing;DuplicateTransfers=$duplicates;TransferDelta=$delta
            LastLoot=($data|Select-Object -Last 1).loot
            P50=Percentile $times .5;P95=Percentile $times .95;P99=Percentile $times .99
            InventoryP50=Percentile $inv .5;ContainerP50=Percentile $cont .5
            ThreadBytes=($data|Measure-Object -Property bytes -Sum).Sum
            CpuPct=[math]::Round(100*$perf.trackerCpuMs/([double]$perf.elapsedMs*$perf.processors),2)
            PeakMiB=[math]::Round($perf.trackerPeakRam/1MB,2)
            DecodeCpuMs=$perf.decoderCpuMs;TrackerCpuMs=$perf.trackerCpuMs}
    }
}
$summary|Export-Csv "$Output/summary.csv"
$checks|Export-Csv "$Output/checks.csv"
$diffs|Export-Csv "$Output/differences.csv"
& "$PSScriptRoot/Measure-Video.ps1" -Output $Output -Builds $Builds -Cases $Cases
$alerts=@($summary|Where-Object {$_.Build -eq $Builds[-1] -and $_.Failures})
$alerts|Format-Table Id,Build,Failures|Out-Host
Write-Host "Results in $Output. $($diffs.Count) changed observations. $($alerts.Count) candidate clips failed."
if($alerts){throw 'Manual checkpoint failures. See checks.csv.'}
