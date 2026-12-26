# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([string]$Output,[string[]]$Builds,[object[]]$Cases)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/RegressionMetrics.ps1"
$raw=@(Import-Csv "$Output/summary.csv")
$metrics=foreach($version in $Builds){
    $all=@(foreach($c in $Cases){Import-Csv "$Output/$version/$($c.id)/frames.tsv" -Delimiter "`t"})
    $meta=@($raw|Where-Object Build -eq $version)
    foreach($group in 'all','inventory','container'){
        $set=if($group -eq 'all'){$all}else{$all|Where-Object panel -eq $group}
        $times=@($set|ForEach-Object {[long]$_.micros}|Sort-Object)
        if(!$times.Count){continue}
        function QuantileMs($q){$times[[math]::Ceiling($times.Count*$q)-1]/1000}
        [pscustomobject]@{
            Build=$version;Group=$group;N=$times.Count;P05=QuantileMs .05;P50=QuantileMs .5
            P95=QuantileMs .95;P99=QuantileMs .99;MaxMs=QuantileMs 1
            ThreadBytesMean=[math]::Round(($set|Measure-Object -Property bytes -Average).Average)
            GeometryMeanUs=[math]::Round(($set|Measure-Object -Property geometryUs -Average).Average)
            ProcessPeakMiB=($meta|Measure-Object -Property PeakMiB -Maximum).Maximum
            ProcessCpuPctMedian=Get-RunMedian @($meta.CpuPct)
            DecodeCpuSec=[math]::Round(($meta|Measure-Object -Property DecodeCpuMs -Sum).Sum/1000,2)
            TrackerCpuSec=[math]::Round(($meta|Measure-Object -Property TrackerCpuMs -Sum).Sum/1000,2)
        }
    }
}
$metrics|Export-Csv "$Output/profile.csv"
if($Builds.Count -eq 1){return}
$comparison=foreach($now in $metrics|Where-Object Build -eq $Builds[-1]){
    foreach($prior in $metrics|Where-Object {$_.Build -ne $now.Build -and $_.Group -eq $now.Group}){
        foreach($key in 'P50','P95','P99','ThreadBytesMean','ProcessPeakMiB','ProcessCpuPctMedian'){
            $diff=$now.$key-$prior.$key
            if(!$prior.$key){continue}
            $pct=100*$diff/$prior.$key
            [pscustomobject]@{Reference=$prior.Build;Candidate=$now.Build;Group=$now.Group;Metric=$key
                Before=$prior.$key;After=$now.$key;Absolute=[math]::Round($diff,4);Percent=[math]::Round($pct,2)
                Status=if($pct -gt 5){'REVIEW'}else{'OK'}}
        }
    }
}
$comparison|Export-Csv "$Output/profile-diff.csv"
$comparison|Where-Object Status -eq REVIEW|Format-Table|Out-Host
$clips=foreach($c in $Cases){
    $rows=@($raw|Where-Object Id -eq $c.id)
    $next=$rows[-1]
    foreach($old in $rows|Where-Object Build -ne $next.Build){
        foreach($key in 'P50','P95','P99','ContainerP50','InventoryP50','PeakMiB','CpuPct','ThreadBytes'){
            if(!$old.$key -or [double]$old.$key -le 0){continue}
            $missing=[string]::IsNullOrWhiteSpace($next.$key) -or
                ($key -eq 'ThreadBytes' -and [int]$next.Inventory+[int]$next.Container -eq 0)
            $delta=if(!$missing){[double]$next.$key-[double]$old.$key}
            $pct=if(!$missing){100*$delta/[double]$old.$key}
            [pscustomobject]@{Id=$c.id;Reference=$old.Build;Candidate=$next.Build;Metric=$key
                Absolute=if(!$missing){[math]::Round($delta,4)};Percent=if(!$missing){[math]::Round($pct,2)}
                Status=if($missing -or $pct -gt 5){'REVIEW'}else{'OK'}}
        }
    }
}
$clips|Export-Csv "$Output/clip-diff.csv"
