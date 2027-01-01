#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([ValidateSet('Quick','Full')]$Mode='Quick',[string]$Library="$HOME/Videos/NVIDIA/Hunger-Win64-Shipping.exe",
    [string]$Decoder=$env:HB_FFMPEG,[string]$Prepared)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
Push-Location $root
try {
    if(!(Get-Command dotnet -ErrorAction Ignore) -or !(dotnet --list-sdks|Where-Object {$_ -match '^10\.'})){
        $env:DOTNET_ROOT=if($env:HB_SDK){$env:HB_SDK}else{"$HOME/Documents/Codex/RC62-local-bench/sdk"}
        $env:Path="$env:DOTNET_ROOT;$env:Path"
    }
    & ./tests/Require-IdleGame.ps1
    if(Get-Process 'LootTracker*',PresentMon*,LocalPerf,Replay -ErrorAction Ignore){throw 'Close Buddy and other benchmarks first.'}
    $dir="$root/outputs/video-$Mode-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
    if($Mode -eq 'Full'){
        & ./scripts/Test-Local.ps1 -Rounds 6
    }else{
        $bin="$root/outputs/quick-raid"
        dotnet build work/Source/Tracker.csproj -t:Rebuild -c Release -p:Harness=RaidChecks -o $bin -v:q
        if($LASTEXITCODE){throw 'Build failed'}
        foreach($option in 'all','--queue-replay','--empty-slot','--connector','--paint-check'){
            & ./tests/Require-IdleGame.ps1
            $options=if($option -ne 'all'){$option}
            if($options){& "$bin/RaidChecks.exe" $options}else{& "$bin/RaidChecks.exe"}
            if($LASTEXITCODE){throw "Failed $option"}
        }
    }
    & ./scripts/Test-Video.ps1 -Mode $Mode -Library $Library -Decoder $Decoder -Prepared $Prepared -Output $dir
}finally{Pop-Location}
