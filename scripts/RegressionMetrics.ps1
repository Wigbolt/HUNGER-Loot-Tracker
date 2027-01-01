# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
function Get-RunMedian([double[]]$Values){
    $sorted=@($Values | Sort-Object)
    $middle=$sorted.Count -shr 1
    if($sorted.Count % 2){return $sorted[$middle]}
    return ($sorted[$middle-1]+$sorted[$middle])/2
}

function Read-LocalSamples([string]$Path){
    $samples=@(Import-Csv -LiteralPath $Path)
    if($samples.Count -ne 600){throw "Incomplete benchmark $Path"}
    foreach($name in 'Recognize10','InventoryCopy','PricePaint6'){
        $group=@($samples | Where-Object Metric -CEQ $name)
        if($group.Count -ne 200){throw "Wrong sample count for $name"}
        $values=for($i=0;$i -lt 200;$i++){
            $row=$group[$i]
            if($row.Index -cne "$i" -or $row.Ms -notmatch '^[0-9]+\.[0-9]+$' -or
                [double]$row.Ms -le 0 -or $row.Bytes -notmatch '^[0-9]+$'){throw "Invalid sample $name $i"}
            [double]$row.Ms
        }
        $sorted=@($values | Sort-Object)
        foreach($q in 50,95,99){
            [pscustomobject]@{Metric="$name.P${q}ms";Value=$sorted[2*$q-1]}
        }
        [pscustomobject]@{Metric="$name.MeanBytes";Value=($group | Measure-Object Bytes -Average).Average}
    }
}

function Read-FirstDisplay([string]$Path,[string]$Build,[int]$Round,[int]$Order){
    $lines=Get-Content -LiteralPath $Path
    $first=@($lines -cmatch '^BENCH 0 ')
    $trace=@($lines -cmatch '^DISPLAY 0 ')
    if($first.Count -ne 1 -or $trace.Count -ne 1 -or
        $trace[0] -cnotmatch '^DISPLAY 0 threadJitMs=(\d+\.\d+) processPauseMs=(\d+\.\d+)$'){
        throw "Missing or invalid first display counters in $Path"
    }
    $fields=$first[0].Split(' ')
    [pscustomobject]@{Build=$Build;Round=$Round;Order=$Order;FirstMs=[double]$fields[4]
        AllocatedBytes=[long]$fields[8];ThreadJitMs=[double]$Matches[1];ProcessPauseMs=[double]$Matches[2]}
}

function Read-InventorySamples([string]$Path){
    $lines=@(Get-Content -LiteralPath $Path | Where-Object {$_ -match '^BENCH '})
    if($lines.Count -ne 41){throw "Missing inventory iterations in $Path"}
    $values=for($i=0;$i -lt 41;$i++){
        $parts=$lines[$i].Split(' ')
        if($parts.Count -ne 11 -or $parts[1] -ne "$i" -or
            ($parts[2..10] -notmatch '^\d+(\.\d+)?$')){throw "Invalid inventory iteration $i"}
        [pscustomobject]@{Display=[double]$parts[4];Actions=[double]$parts[5]}
    }
    foreach($part in 'Display','Actions'){
        [pscustomobject]@{Metric="Inventory$part.FirstMs";Value=$values[0].$part}
        $sorted=@($values[1..40].$part | Sort-Object)
        [pscustomobject]@{Metric="Inventory$part.RepeatP50ms";Value=$sorted[19]}
        [pscustomobject]@{Metric="Inventory$part.RepeatP95ms";Value=$sorted[37]}
    }
}

# Compare matching rounds, never pooled frames or a mean of percentiles.
function Compare-RegressionRuns($Rows,[string]$Candidate,[string[]]$References,[int]$Rounds){
    if($Rounds -lt 5){throw 'At least five rounds required'}
    foreach($series in ($Rows | Group-Object Metric)){
        $metric=$series.Name
        $threshold=if($metric -match 'P99|Low01'){10}else{5}
        $direction=if($metric -match 'FPS$'){-1}else{1}
        $lookup=@{}
        foreach($row in $series.Group){
            $key="$($row.Build)/$($row.Round)"
            if($lookup.ContainsKey($key) -or $null -eq $row.Value -or
                ![double]::IsFinite([double]$row.Value) -or [double]$row.Value -lt 0){throw "Invalid $metric $key"}
            $lookup[$key]=[double]$row.Value
        }
        foreach($ref in $References){
            $before=@();$after=@();$changes=@();$slow=0
            foreach($round in 1..$Rounds){
                $a=$lookup["$ref/$round"]
                $b=$lookup["$Candidate/$round"]
                if($null -eq $a -or $null -eq $b){throw "Missing $metric $ref/$Candidate round $round"}
                $before+=$a
                $after+=$b
                if($a -gt 0){$changes+=100*($b-$a)/$a}
                if(($b-$a)*$direction -gt $a*$threshold/100){$slow++}
            }
            $status=if($slow -ge [math]::Ceiling(.8*$Rounds)){'REVIEW'}else{'OK'}
            [pscustomobject]@{
                Reference=$ref;Candidate=$Candidate;Metric=$metric
                ReferenceMedian=Get-RunMedian $before
                CandidateMedian=Get-RunMedian $after
                DeltaPct=if($changes.Count -eq $Rounds){[math]::Round((Get-RunMedian $changes),2)}
                LimitPct=$threshold;WorseRounds=$slow;Rounds=$Rounds;Status=$status
            }
        }
    }
}
