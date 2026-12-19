# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding(DefaultParameterSetName='Capture')]
param(
    [Parameter(Mandatory,ParameterSetName='Capture')][string]$PresentMonPath,
    [Parameter(Mandatory,ParameterSetName='Capture')][ValidateSet('Baseline','Tracker','A','B','C','D','E','F','G')][string]$Label,
    [Parameter(ParameterSetName='Capture')][ValidateRange(10,300)][int]$Seconds=30,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$BaselineCsv,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$TrackerCsv
)
$ErrorActionPreference='Stop'
$game='Hunger-Win64-Shipping'
function Measure-Frames([string]$file,[string]$name) {
    $stream=Import-Csv -LiteralPath $file | Where-Object { $_.Application -eq "$game.exe" } |
        Group-Object ProcessID,SwapChainAddress | Sort-Object Count -Descending | Select-Object -First 1
    $ms=@($stream.Group | ForEach-Object { [double]$_.MsBetweenPresents } |
        Where-Object { $_ -gt 0 } | Sort-Object)
    if ($ms.Count -lt 100) { throw "Too few HUNGER frames in $file. Use PresentMon --v1_metrics." }
    $slow=[int][Math]::Ceiling($ms.Count/100)
    [pscustomobject]@{
        Run=$name
        Frames=$ms.Count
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
$running=Get-Process -Name 'LootTracker*' -ErrorAction SilentlyContinue
if ([bool]$running -ne ($Label -notin @('Baseline','E'))) { throw "Tracker state does not match $Label." }
$dir=Join-Path $env:LOCALAPPDATA 'HungerLootTracker/Benchmarks'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$csv=Join-Path $dir "$Label-$(Get-Date -Format yyyyMMdd-HHmmssfff).csv"
Write-Host "Return to the game within 8 seconds. Recording $Seconds seconds to $csv"
& (Resolve-Path -LiteralPath $PresentMonPath).Path --v1_metrics --qpc_time --process_id $target[0].Id --delay 8 --timed $Seconds --terminate_after_timed --no_console_stats --output_file $csv
if ($LASTEXITCODE) { throw "PresentMon exited with code $LASTEXITCODE" }
Measure-Frames $csv $Label
