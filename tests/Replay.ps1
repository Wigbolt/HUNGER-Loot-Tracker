# SPDX-License-Identifier: GPL-3.0-only
[CmdletBinding(DefaultParameterSetName="Run")]
param(
    [Parameter(Mandatory,ParameterSetName="Run")][string]$Video,
    [Parameter(Mandatory,ParameterSetName="Build")][switch]$BuildOnly,
    [string]$FFmpegPath='ffmpeg.exe',
    [string]$Reference,
    [string]$OutputRoot,
    [ValidateRange(0,100)][double]$MaxCpuPercent=0,
    [ValidateRange(0,1048576)][double]$MaxRamMiB=0,
    [ValidateRange(1,30)][int]$Fps=8
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
if (!$BuildOnly) {
    $inputFile=(Get-Item -LiteralPath $Video -ErrorAction Stop).FullName
    $ff=(Get-Command $FFmpegPath -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    if (!$OutputRoot) { $OutputRoot=Join-Path $root 'outputs/replays' }
    $OutputRoot=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
    if ($Reference) { $Reference=(Resolve-Path -LiteralPath $Reference).Path }
    $hash=(Get-FileHash -LiteralPath $inputFile -Algorithm SHA256).Hash
    $recording=$hash -eq '1FEE2E115D7A0CC4CC336D0101FE864E69663E8B71E98AA91BB7531709822968'
    $duo=$hash -eq "470FCA2EF63784B8D16CB5D3F35C5E3791E4C35F867218EC5DB364E73ADD4FCC" -and $Fps -eq 8
    $tooltip=$hash -eq "EF56E4B2663EB555667092FBF61F61F7845D31F3B79A9C3D7B6D77C7B430C10F" -and $Fps -eq 8
    $death=$hash -eq 'FBCEAE695A9E3B4B53FE6146FEE3979A1F04D34027E374977C6762AF91D365A5' -and $Fps -eq 8
    $bag=$hash -eq 'D7DC9FAD64BEE57681B8CFB662E00AC23EF073F68B823AF0D8ABF6B68A86F299' -and $Fps -eq 8
    if ($recording -and $Fps -ne 8) { throw 'Raid 009 checkpoints require 8 fps.' }
}
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('loot-replay-'+[guid]::NewGuid().ToString('N')))
Push-Location "$root/work/Source"
try {
    $exe=Join-Path $stage.FullName 'Replay.exe'
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /main:Replay "/out:$exe" /r:System.Runtime.Serialization.dll /r:System.Xml.dll /r:System.IO.Compression.dll /resource:eyes.dat,eyes /resource:catalog.dat,catalog /resource:digits.dat,digits /resource:coins.png,coins /resource:finds.dat,finds /resource:chateau.png,chateau Loot.cs Updates.cs Diagnostics.cs Installer.cs CoinPickup.cs EndScreen.cs AutoReport.cs Timeline.cs RaidTime.cs RaidCycle.cs StartScreen.cs ReportDetails.cs ..\..\tests\Replay.cs ..\..\tests\ReplayPerformance.cs
    if ($LASTEXITCODE) { throw 'Replay build failed' }
    if ($BuildOnly) { Write-Output "PASS replay harness build"; return }
    $version=(Get-Item $exe).VersionInfo.ProductVersion
    $folder=(New-Item -ItemType Directory -Path (Join-Path $OutputRoot ("$version-"+(Get-Date -Format yyyyMMdd-HHmmssfff)))).FullName
    $profile=if ($recording) {'Raid 009'} elseif ($death) {'Death'} elseif ($bag) {'Bag transfer'} elseif ($tooltip) {'Tooltip'} elseif ($duo) {'Duo'} else {'Exploratory'}
    # Git may normalize line endings when the harness is checked out on Windows.
    $sources=Get-Content "$PSScriptRoot/Replay.cs" -Raw
    $sources+=Get-Content "$PSScriptRoot/ReplayPerformance.cs" -Raw
    if ($recording) { $sources+=Get-Content "$PSScriptRoot/raid009-cursor.csv" -Raw }
    $bytes=[Text.Encoding]::UTF8.GetBytes($sources.Replace("`r`n","`n"))
    $stream=[IO.MemoryStream]::new($bytes)
    try { $harness=(Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
    $meta=[ordered]@{Version=$version;Profile=$profile;VideoHash=$hash;Fps=$Fps;Decoder=(Get-FileHash -LiteralPath $ff).Hash;Harness=$harness}
    $meta|ConvertTo-Json|Set-Content "$folder/run.json" -Encoding UTF8
    $options=@($ff,$inputFile,$Fps,"$folder/frames.tsv")
    if ($recording) { $options+="$PSScriptRoot/raid009-cursor.csv" }
    if ($tooltip) { $options+='--tooltip' }
    if ($duo) { $options+='--duo' }
    if ($death) { $options+='--death' }
    if ($bag) { $options+='--bag' }
    Write-Host "Replaying $profile at $Fps fps into $folder"
    & $exe @options
    if ($LASTEXITCODE) { throw 'Incomplete replay. Check FFmpeg and the input file.' }
    & "$PSScriptRoot/ReplayReport.ps1" -Folder $folder -Reference $Reference -MaxCpuPercent $MaxCpuPercent -MaxRamMiB $MaxRamMiB
} finally {
    Pop-Location
    if ($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^loot-replay-[0-9a-f]{32}$' -and
        !((Get-Item -LiteralPath $stage.FullName).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
