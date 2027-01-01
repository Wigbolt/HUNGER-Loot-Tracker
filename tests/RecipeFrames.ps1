#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Native inputs for RaidChecks --recipe-frames. The one-second replay misses the hover.
param([Parameter(Mandatory)][string]$Output,
    [string]$Library="$HOME/Videos/NVIDIA/Hunger-Win64-Shipping.exe",
    [string]$Decoder=$env:HB_FFMPEG)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/Require-IdleGame.ps1"
if(!$Decoder){
    $cmd=Get-Command ffmpeg.exe -ErrorAction Ignore
    $Decoder=if($cmd){$cmd.Source}else{"$HOME/Documents/Codex/2026-12-14/ik/work/bench136/package/ffmpeg.exe"}
}
$Decoder=(Resolve-Path -LiteralPath $Decoder).Path
$times=@{
    V12=141500,141950,142016,142250,142500,143500,145500,149500,200500,203500,206500,210500,216500,309500,310500
    V23=5500,6500,7500
    V25=102500
}
$dest=(New-Item -ItemType Directory -Path $Output).FullName
$clips=Get-Content "$PSScriptRoot/Recordings.json" -Raw | ConvertFrom-Json
foreach($id in $times.Keys){
    $clip=$clips | Where-Object id -eq $id
    $file=(Resolve-Path -LiteralPath (Join-Path $Library $clip.file)).Path
    if($file.EndsWith('.lnk')){$file=(New-Object -ComObject WScript.Shell).CreateShortcut($file).TargetPath}
    if(!$file.EndsWith('.mp4') -or (Get-Item -LiteralPath $file).Length -ne $clip.bytes){throw "Check original $id"}
    foreach($ms in $times[$id]){
        $frame=Join-Path $dest "$($id.ToLowerInvariant())-$ms.png"
        & $Decoder -nostdin -n -loglevel error -ss "${ms}ms" -i $file -an -frames:v 1 $frame
        if($LASTEXITCODE -or !(Test-Path -LiteralPath $frame)){throw "Missing frame $frame"}
    }
}
Write-Output "Run RaidChecks.exe --recipe-frames `"$dest`""
