# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param($Build,$Output,$Id,$InputFile,$Decoder,$Size,[int]$Samples,[int]$StartMs=0,[int]$DurationMs=0,[string]$Hints='')
$ErrorActionPreference='Stop'
& "$PSScriptRoot/../tests/Require-IdleGame.ps1"
$dir=(New-Item -ItemType Directory -Force "$Output/$Build/$Id").FullName
$params=@($Decoder,$InputFile,$Samples,"$dir/frames.tsv",'--record',$StartMs,$DurationMs)
if($Hints){$params+=$Hints}
& "$Output/$Build-bin/Replay.exe" @params *> "$dir/run.log"
if($LASTEXITCODE -or !(Select-String -Quiet -SimpleMatch "Source $Size " "$dir/run.log")){
    Get-Content "$dir/run.log" -Tail 8|Out-Host
    throw "Invalid replay $Build $Id"
}
Write-Host "$Build $Id" (Get-Content "$dir/run.log" -Tail 1)
