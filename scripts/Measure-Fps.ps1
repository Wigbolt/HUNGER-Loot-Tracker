# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
[CmdletBinding(DefaultParameterSetName='Capture')]
param(
    [Parameter(Mandatory,ParameterSetName='Capture')][string]$PresentMonPath,
    [Parameter(Mandatory,ParameterSetName='Capture')][ValidateSet('Baseline','Tracker','A','B','C','D','E','F','G')][string]$Label,
    [Parameter(ParameterSetName='Capture')][ValidateRange(10,300)][int]$Seconds=30,
    [Parameter(ParameterSetName='Capture')][string]$Session,
    [Parameter(ParameterSetName='Capture')][ValidateRange(1,50)][int]$Round=1,
    [Parameter(Mandatory,ParameterSetName='Analyze')][string]$AnalyzeCsv,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$BaselineCsv,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$TrackerCsv
)
$ErrorActionPreference='Stop'
$game='Hunger-Win64-Shipping'
function Measure-Frames([string]$file,[string]$name) {
    $streams=@(Import-Csv -LiteralPath $file | Where-Object { $_.Application -eq "$game.exe" } |
        Group-Object ProcessID,SwapChainAddress | Sort-Object Count -Descending)
    if(!$streams.Count){throw "No HUNGER frames in $file"}
    $stream=$streams[0]
    $ms=@($stream.Group | ForEach-Object {
        if($_.MsBetweenPresents -notmatch '^\d+(\.\d+)?$' -or !($_.PresentMode) -or
            !($_.ProcessID) -or !($_.SwapChainAddress)){throw "Invalid PresentMon row in $file"}
        [double]$_.MsBetweenPresents } |
        Where-Object { $_ -gt 0 } | Sort-Object)
    if ($ms.Count -lt 100) { throw "Too few HUNGER frames in $file. Use PresentMon --v1_metrics." }
    $slow=[int][Math]::Ceiling($ms.Count/100)
    [pscustomobject]@{
        Run=$name
        Frames=$ms.Count
        DurationMs=($ms | Measure-Object -Sum).Sum
        Streams=$streams.Count
        AvgFPS=[Math]::Round(1000/($ms | Measure-Object -Average).Average,2)
        Low1PctFPS=[Math]::Round(1000/($ms | Select-Object -Last $slow | Measure-Object -Average).Average,2)
        Low01PctFPS=[Math]::Round(1000/($ms | Select-Object -Last ([int][Math]::Ceiling($ms.Count/1000)) | Measure-Object -Average).Average,2)
        PresentModes=($stream.Group | Group-Object PresentMode | ForEach-Object { "$($_.Name) ($($_.Count))" }) -join ', '
        P95ms=$ms[[Math]::Ceiling($ms.Count*0.95)-1]
        P99ms=$ms[[Math]::Ceiling($ms.Count*0.99)-1]
        P999ms=$ms[[Math]::Ceiling($ms.Count*0.999)-1]
        Above16_67ms=@($ms | Where-Object { $_ -gt 16.67 }).Count
        Above25ms=@($ms | Where-Object { $_ -gt 25 }).Count
    }
}
if($PSCmdlet.ParameterSetName -eq 'Analyze'){Measure-Frames $AnalyzeCsv 'HUNGER';return}
if ($PSCmdlet.ParameterSetName -eq 'Compare') {
    $before=Measure-Frames $BaselineCsv Baseline
    $after=Measure-Frames $TrackerCsv Tracker
    $before
    $after
    Write-Host ('Average FPS change {0:+0.00;-0.00;0.00}%' -f (100*($after.AvgFPS/$before.AvgFPS-1)))
    return
}
$target=@(Get-Process -Name $game -ErrorAction SilentlyContinue)
if ($target.Count -ne 1) { throw 'Start one instance of HUNGER first.' }
$running=@(Get-Process -Name 'LootTracker*' -ErrorAction SilentlyContinue)
if ([bool]$running -ne ($Label -notin @('Baseline','E'))) { throw "Tracker state does not match $Label." }
$dir=Join-Path $env:LOCALAPPDATA 'HungerLootTracker/Benchmarks'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$csv=Join-Path $dir "$Label-$(Get-Date -Format yyyyMMdd-HHmmssfff).csv"
if($Session){
    if($Label -eq 'Baseline'){$Label='E'}
    $build='Game'
    if($Label -ne 'E'){
        if($running.Count -ne 1 -or $running[0].MainModule.FileVersionInfo.ProductVersion -notmatch '^1\.0\.0-rc\.(\d+)$'){
            throw 'Expected exactly one versioned Buddy process'
        }
        $build="RC$($Matches[1])"
    }
    if($Label -eq 'G' -and $Seconds -gt 75){throw 'Static HUD exits after 90 seconds'}
    $dir=[IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Session)).FullName
    $destination=Join-Path $dir "$build-$Label-$Round.csv"
    if(Test-Path -LiteralPath $destination){throw "Already recorded $destination"}
}
Write-Host "Return to the game within 8 seconds. Recording $Seconds seconds to $csv"
& (Resolve-Path -LiteralPath $PresentMonPath).Path --v1_metrics --qpc_time --process_id $target[0].Id --delay 8 --timed $Seconds --terminate_after_timed --no_console_stats --output_file $csv
if ($LASTEXITCODE) { throw "PresentMon exited with code $LASTEXITCODE" }
$result=Measure-Frames $csv $Label
if($Session){
    if($target[0].HasExited -or ($running.Count -and $running[0].HasExited) -or
        [math]::Abs($result.DurationMs/1000-$Seconds) -gt .1*$Seconds){throw "Interrupted run. Raw data in $csv"}
    [IO.File]::Copy($csv,$destination,$false)
    Write-Host "Saved $destination"
}
$result
