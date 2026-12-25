# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Optional developer build. Keep the distributable build independent of private videos.
[CmdletBinding()]
param(
    [string]$Raid009=$env:HUNGER_RAID009,
    [string]$GoldCoin=$env:HUNGER_GOLDCOIN,
    [string]$FFmpegPath='ffmpeg.exe',
    [string]$Reference,
    [string]$OutputRoot="$PSScriptRoot/../outputs/replay-suites",
    [switch]$CheckInputsOnly,
    [string]$Death=$env:HUNGER_DEATH,
    [string]$Bag=$env:HUNGER_BAG,
    [string]$Tooltip=$env:HUNGER_TOOLTIP,
    [string]$Duo=$env:HUNGER_DUO
)
$ErrorActionPreference='Stop'
if(!$CheckInputsOnly){& "$PSScriptRoot/../tests/Require-IdleGame.ps1"}
$ff=(Get-Command $FFmpegPath -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$videos=[ordered]@{Raid009=$Raid009; GoldCoin=$GoldCoin}
$hashes=@{
    Raid009='1FEE2E115D7A0CC4CC336D0101FE864E69663E8B71E98AA91BB7531709822968'
    GoldCoin='E1F747E0C43934ED469EB916E04A727B61B20498F904D84EC91D857FF003F9A3'
}
if($Death) {
    $videos.Death=$Death
    $hashes.Death='FBCEAE695A9E3B4B53FE6146FEE3979A1F04D34027E374977C6762AF91D365A5'
}
if($Bag) {
    $videos.Bag=$Bag
    $hashes.Bag='D7DC9FAD64BEE57681B8CFB662E00AC23EF073F68B823AF0D8ABF6B68A86F299'
}
if($Tooltip) {
    $videos.Tooltip=$Tooltip
    $hashes.Tooltip='EF56E4B2663EB555667092FBF61F61F7845D31F3B79A9C3D7B6D77C7B430C10F'
}
if($Duo) {
    $videos.Duo=$Duo
    $hashes.Duo='470FCA2EF63784B8D16CB5D3F35C5E3791E4C35F867218EC5DB364E73ADD4FCC'
}
function Get-RecordingRun($suite,$name) {
    $dirs=@(Get-ChildItem -LiteralPath (Join-Path $suite $name) -Directory)
    if($dirs.Count -ne 1) { throw "Expected one replay for $name in $suite." }
    $dirs[0].FullName
}
$references=@{}
foreach($name in $hashes.Keys) {
    if(!$videos[$name]) { throw "Supply -$name with the original recording." }
    $videos[$name]=(Get-Item -LiteralPath $videos[$name]).FullName
    if((Get-FileHash -LiteralPath $videos[$name] -Algorithm SHA256).Hash -ne $hashes[$name]) {
        throw "Unexpected $name recording. Replay.ps1 accepts exploratory videos."
    }
    if($Reference) {
        $dir=Get-RecordingRun $Reference $name
        $meta=Get-Content -LiteralPath "$dir/run.json" -Raw | ConvertFrom-Json
        if($meta.VideoHash -ne $hashes[$name] -or $meta.Fps -ne 8 -or !(Test-Path -LiteralPath "$dir/summary.json")) {
            throw "Incomplete or incompatible reference for $name."
        }
        $references[$name]=$dir
    }
}
Write-Host "PASS $($videos.Count) original recordings verified"
if($CheckInputsOnly) { return }

& "$PSScriptRoot/../work/Source/build.cmd"
if($LASTEXITCODE) { throw 'Application build failed.' }
$suite=(New-Item -ItemType Directory -Path (Join-Path $OutputRoot (Get-Date -Format yyyyMMdd-HHmmssfff))).FullName
Write-Host "Replay suite in $suite"
$results=foreach($name in $videos.Keys) {
    $failure=$null
    try {
        & "$PSScriptRoot/Replay.ps1" -Video $videos[$name] -FFmpegPath $ff -Fps 8 -OutputRoot (Join-Path $suite $name) -Reference $references[$name] | Out-Host
        $dir=Get-RecordingRun $suite $name
        $summary=Get-Content -LiteralPath "$dir/summary.json" -Raw | ConvertFrom-Json
        if($summary.Meta.VideoHash -ne $hashes[$name] -or !@($summary.Checks.PSObject.Properties).Count) {
            throw "Missing verified checkpoints for $name."
        }
    } catch {
        $failure=$_.Exception.Message
        Write-Warning "$name failed. $failure"
    }
    [pscustomobject]@{Recording=$name; Passed=($null -eq $failure); Error=$failure}
}
$results | ConvertTo-Json | Set-Content -LiteralPath "$suite/suite.json" -Encoding UTF8
$results | Format-Table -AutoSize | Out-Host
if($results | Where-Object { !$_.Passed }) { throw "Replay suite failed. See $suite/suite.json" }
