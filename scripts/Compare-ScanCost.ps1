#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Isolated scanner comparison. Use the same tests and unmodified production sources.
param([ValidateRange(1,30)][int]$Pairs=6,[string[]]$StashFrames=@(),
      [string]$Output="$PSScriptRoot/../outputs/scanner-$(Get-Date -Format yyyyMMdd-HHmmssfff)")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$dest=(New-Item -ItemType Directory $Output).FullName
$reference='940618fb48a4be3615ffb3bab9641f3e77b5dbc7'
$old=$env:HB_STASH_PROFILE
function Confirm-Idle {
    & "$root/tests/Require-IdleGame.ps1"
    if(Get-Process LootTracker*,Replay,PresentMon*,RaidChecks -ErrorAction Ignore){throw 'Another measurement or Buddy is active'}
}
function Measure-Group($Name,$Rows){
    $times=@($Rows|ForEach-Object {[double]$_.ms}|Sort-Object)
    if(!$times.Count){throw "No samples for $Name"}
    [pscustomobject]@{
        Pair=$round;Build=$build;Metric=$Name;Samples=$times.Count
        Median=$times[[math]::Ceiling($times.Count*.5)-1]
        P95=$times[[math]::Ceiling($times.Count*.95)-1]
        P99=$times[[math]::Ceiling($times.Count*.99)-1]
        MeanBytes=[math]::Round(($Rows|Measure-Object -Property bytes -Average).Average,2)
    }
}
try {
    Confirm-Idle
    git -C $root archive --format=zip --output="$dest/base.zip" $reference work/Source tests
    if($LASTEXITCODE){throw 'Fetch the public RC186 tag before comparing'}
    Expand-Archive "$dest/base.zip" "$dest/base"
    Copy-Item "$root/tests/ScanCostChecks.cs" "$dest/base/tests" -Force
    # Share only the fixture reader. Candidate UI checks depend on newer APIs.
    $storage="$dest/base/tests/StorageChecks.cs"
    $original=Get-Content $storage -Raw
    $current=Get-Content "$root/tests/StorageChecks.cs" -Raw
    $begin='public static int StorageFrames('
    $end='static void CheckStorage('
    $a=$current.IndexOf($begin)
    $b=$current.IndexOf($end)
    if($a -lt 0 -or $b -le $a -or $original.IndexOf($begin) -lt 0 -or
       $original.IndexOf($end) -le $original.IndexOf($begin)){throw 'Missing stash benchmark entry point'}
    Set-Content $storage ($original.Substring(0,$original.IndexOf($begin))+
        $current.Substring($a,$b-$a)+$original.Substring($original.IndexOf($end)))
    # Keep the original entry point independent of the candidate's new capture APIs.
    $entry="$dest/base/tests/RaidChecks.cs"
    $hook='if(args.Length==1 && args[0]=="--stack-digits")'
    $code=Get-Content $entry -Raw
    if(!$code.Contains($hook)){throw 'Missing reference entry point'}
    Set-Content $entry $code.Replace($hook,'if(args.Length==1 && args[0]=="--scan-cost")return Loot.ScanCost();'+$hook)
    foreach($build in 'RC186','candidate'){
        $src=if($build -eq 'RC186'){"$dest/base"}else{$root}
        dotnet build "$src/work/Source/Tracker.csproj" -c Release -p:Harness=RaidChecks -o "$dest/$build" -v:q
        if($LASTEXITCODE){throw "Build failed $build"}
    }
    $env:HB_STASH_PROFILE='1'
    $summary=foreach($round in 1..$Pairs){
        $order=if($round%2){'RC186','candidate'}else{'candidate','RC186'}
        $expected=$null
        foreach($build in $order){
            Confirm-Idle
            $exe="$dest/$build/RaidChecks.exe"
            $file="$dest/$round-$build"
            & $exe --scan-cost > "$file.csv" 2> "$file.hash"
            if($LASTEXITCODE){throw "Scanner failed $file"}
            $data=Import-Csv "$file.csv"
            if($data.Count -ne 720){throw 'Incomplete scanner samples'}
            foreach($metric in 'icons10','native50','scaled50'){
                Measure-Group $metric @($data|Where-Object metric -eq $metric)
            }
            $signature=Get-Content "$file.hash" -Raw
            if($signature.Trim() -notmatch '^[A-F0-9]{64}$'){throw 'Invalid scanner fingerprint'}
            for($i=0;$i -lt $StashFrames.Count;$i++){
                Confirm-Idle
                $log="$file-stash$i.txt"
                & $exe --stash-frames $StashFrames[$i] > $log
                if($LASTEXITCODE){throw "Stash failed $log"}
                $rows=Get-Content $log|Where-Object {$_ -like 'SCAN,*'}|ConvertFrom-Csv -Header kind,id,ms,bytes,digest
                $signature+=($rows.digest -join ',')+"|"
                Measure-Group "stash$i" $rows
            }
            if($null -ne $expected -and $signature -cne $expected){throw "Recognition differs in pair $round"}
            $expected=$signature
        }
    }
    $summary|Export-Csv "$dest/summary.csv"
    Write-Output "PASS $Pairs paired comparisons in $dest"
} finally { $env:HB_STASH_PROFILE=$old }
