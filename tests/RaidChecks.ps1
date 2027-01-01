# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([switch]$Stress, [string]$Screens, [ValidateRange(0,2000000000)][int]$Seed=1, [ValidateRange(1,10000)][int]$Raids=40)
$ErrorActionPreference = 'Stop'
if($Stress){& "$PSScriptRoot/../tests/Require-IdleGame.ps1"}
if ($Screens -and $Stress) { throw "Run -Screens and -Stress separately." }
if ($Screens) { $Screens=(Resolve-Path -LiteralPath $Screens -ErrorAction Stop).Path }
$stage = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('raid-check-' + [guid]::NewGuid().ToString('N')))
Push-Location "$PSScriptRoot/../work/Source"
try {
    $exe = Join-Path $stage.FullName 'RaidChecks.exe'
    & dotnet build Tracker.csproj -c Release -p:Harness=RaidChecks -o $stage.FullName -v:q
    if ($LASTEXITCODE) { throw 'Test build failed' }
    if ($Screens) { & $exe $Screens }
    elseif ($Stress) { & $exe $Seed $Raids } else { & $exe }
    if ($LASTEXITCODE) { throw 'Raid check failed' }
    if(!$Stress -and !$Screens){
        foreach($mode in '--queue-replay','--connector','--stack-digits','--pickup-move','--trader-selection',
            '--trader-offline','--trader-buy','--match-parity','--storage-atomic','--community-offline','--shop-offers',
            '--raid-fixtures','--box-move','--update-recovery','--panel-recovery','--loot-details','--market-cache','--spawn-fades','--trader-reload',
            '--trader-schedule','--raid-persistence','--price-cycles','--character-profiles'){
            & $exe $mode
            if($LASTEXITCODE){throw "Failed offline check $mode"}
        }
        $reminderPreview = Join-Path $stage.FullName 'character-reminder.png'
        & $exe --character-reminder $reminderPreview
        if($LASTEXITCODE){throw 'Failed offline check --character-reminder'}
        if(!(Test-Path -LiteralPath $reminderPreview -PathType Leaf) -or (Get-Item -LiteralPath $reminderPreview).Length -eq 0){
            throw 'Missing or empty character reminder preview'
        }
        if($env:HB_RECIPE_FRAMES){
            & $exe --recipe-frames $env:HB_RECIPE_FRAMES
            if($LASTEXITCODE){throw 'Failed native recipe replay'}
        }
    }
} finally {
    Pop-Location
    if ($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^raid-check-[0-9a-f]{32}$' -and
        !((Get-Item -LiteralPath $stage.FullName).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
