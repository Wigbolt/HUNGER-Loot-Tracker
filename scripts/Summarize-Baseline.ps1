# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([Parameter(Mandatory)][string]$Folder,[Parameter(Mandatory)][string]$Reference)
$ErrorActionPreference='Stop'
function Get-Distribution($Name,$Data){
    $v=@($Data|ForEach-Object {[double]$_}|Sort-Object)
    if(!$v.Count){return}
    $q=foreach($p in .5,.95,.99,1){[math]::Round($v[[math]::Ceiling($p*$v.Count)-1],5)}
    [pscustomobject]@{metric=$Name;n=$v.Count;p50=$q[0];p95=$q[1];p99=$q[2];max=$q[3]}
}
function Read-Frames($Path){
    Get-Content "$Path.tsv"|ForEach-Object {
        $parts=$_.Split("`t")
        if($parts.Count -ne 13){throw 'Replay schema'}
        $parts[11]=''
        $parts -join "`t"
    }
}
function Read-Labels($Path){
    Import-Csv "$Path.csv"|ForEach-Object {"$($_.index) $($_.changed) $($_.visible) $($_.labels) $($_.total)"}
}
$frames=Read-Frames $Reference
$labels=Read-Labels $Reference
if(!$frames -or !$labels){throw 'Empty reference'}
foreach($tag in 'ref-0','ref-1','next-0','next-1'){
    $runs=@(Get-ChildItem "$Folder/replay/$tag-*.tsv")
    if(!$runs.Count){continue}
    if($runs.Count -lt 5){throw 'Missing runs'}
    $prices=@();$panels=@();$cpu=@();$peak=@();$first=@();$resources=@()
    foreach($run in $runs){
        $path=Join-Path $run.Directory $run.BaseName
        if(Compare-Object $frames (Read-Frames $path) -CaseSensitive -SyncWindow 0){throw "Recognition drift $path"}
        if(Compare-Object $labels (Read-Labels $path) -CaseSensitive -SyncWindow 0){throw "Price drift $path"}
        $rows=Import-Csv "$path.csv"
        $prices+=$rows
        $first+=($rows|Where-Object visible -eq 'True'|Select-Object -First 1).throughPaintMs
        $previous=-999
        $panels+=Get-Content "$path.tsv"|ForEach-Object {
            $f=$_.Split("`t")
            $kind=if($f[1] -eq 'container'){'container'}elseif([int]$f[0]-$previous -eq 125){'repeat'}else{'open'}
            $previous=if($f[1] -eq 'inventory'){[int]$f[0]}else{-999}
            [pscustomobject]@{kind=$kind;ms=[double]$f[11]/1000}
        }
        if((Get-Content "$path.log" -Raw) -notmatch 'cpuMs=([\d.]+).*peakMiB=([\d.]+)'){throw "No summary $path"}
        $cpu+=$Matches[1];$peak+=$Matches[2]
        $samples=Import-Csv "$path.resources"
        $high=@{}
        foreach($key in 'gdi','user','handles','privateBytes','cpuMs'){
            $high[$key]=($samples|Measure-Object $key -Maximum).Maximum
        }
        $resources+=[pscustomobject]$high
    }
    foreach($k in 'open','repeat','container'){Get-Distribution "$tag.$k" ($panels|Where-Object kind -eq $k).ms}
    foreach($k in 'updateMs','throughPaintMs','allocated'){Get-Distribution "$tag.$k" $prices.$k}
    Get-Distribution "$tag.firstPrice" $first
    Get-Distribution "$tag.stable" ($prices|Where-Object {$_.visible -eq 'True' -and $_.changed -eq 'False'}).throughPaintMs
    Get-Distribution "$tag.priceCPU" $cpu
    Get-Distribution "$tag.peakMiB" $peak
    foreach($k in 'gdi','user','handles','privateBytes','cpuMs'){Get-Distribution "$tag.$k" $resources.$k}
}
if(Test-Path "$Folder/inventory-1.log"){
    $log=Get-Content "$Folder/inventory-*.log"
    Get-Distribution 'startup' ($log -match '^READY '|ForEach-Object {$_.Split(' ')[1]})
    foreach($k in 3..6){
        $name=@('snapshot','display','show','repeat')[$k-3]
        Get-Distribution "$name.first" ($log -match '^BENCH 0 '|ForEach-Object {$_.Split(' ')[$k]})
        Get-Distribution "$name.later" ($log -match '^BENCH [1-9]'|ForEach-Object {$_.Split(' ')[$k]})
    }
    $probe=Import-Csv -Path (Get-ChildItem "$Folder/probe-*.log").FullName -Header n,status,elapsed,queue,map,maps,bytes
    Get-Distribution 'probe.first' ($probe|Where-Object n -eq 0).elapsed
    $fresh=$probe|Where-Object {$_.n -ne '0' -and [int]$_.maps -gt 0}
    foreach($k in 'elapsed','queue','map','maps','bytes'){Get-Distribution "probe.$k" $fresh.$k}
}
