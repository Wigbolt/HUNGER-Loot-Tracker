#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([Parameter(Mandatory)][string]$Session,
      [ValidateSet('Tracker','A','B','C','D','F','G')][string]$Label='Tracker',
      [ValidateRange(5,50)][int]$Rounds=5,[switch]$FailOnReview)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Candidate.ps1"
. "$PSScriptRoot/RegressionMetrics.ps1"
$Session=(Resolve-Path -LiteralPath $Session).Path
$candidate='RC'+((Read-Candidate "$PSScriptRoot/..").FileVersion.Split('.')[-1])
$refs=@('RC163','RC179')
if(Get-ChildItem -LiteralPath $Session -Filter 'Game-E-*.csv'){$refs+='Game'}
$duration=$null
$hashes=@{}
$runs=foreach($build in ($refs+$candidate)){
    $mode=if($build -eq 'Game'){'E'}else{$Label}
    foreach($round in 1..$Rounds){
        $path=Join-Path $Session "$build-$mode-$round.csv"
        $hash=(Get-FileHash -LiteralPath $path).Hash
        if($hashes.ContainsKey($hash)){throw "Repeated recording $path"}
        $hashes[$hash]=$true
        $data=& "$PSScriptRoot/Measure-Fps.ps1" -AnalyzeCsv $path
        if(!$duration){$duration=$data.DurationMs}
        if($duration -lt 9000 -or [math]::Abs($data.DurationMs-$duration) -gt .1*$duration){
            throw "Inconsistent capture duration $path"
        }
        $data.Run=$build
        $data | Add-Member Round $round
        $data | Add-Member SHA256 $hash
        $data
    }
}
$rows=foreach($run in $runs){
    foreach($metric in 'AvgFPS','Low1PctFPS','Low01PctFPS','P95ms','P99ms','P999ms','Above16_67ms','Above25ms'){
        $value=$run.$metric
        $name=$metric
        if($metric.StartsWith('Above')){
            $value=$value*60000/$run.DurationMs
            $name+='PerMinute'
        }
        [pscustomobject]@{Build=$run.Run;Round=$run.Round;Metric=$name;Value=$value}
    }
}
$report=@(Compare-RegressionRuns $rows $candidate $refs $Rounds)
$runs | Export-Csv "$Session/$Label-runs.csv"
$report | Export-Csv "$Session/$Label-comparison.csv"
$report | Format-Table -AutoSize
Write-Host "Check PresentModes and Streams in $Session/$Label-runs.csv for presentation changes."
if($FailOnReview -and ($report.Status -contains 'REVIEW')){throw 'Review game timing differences'}
