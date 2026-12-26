# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Compare two commits with the same local harness, or rescore two completed --record runs.
[CmdletBinding(DefaultParameterSetName='Run')]
param(
    [Parameter(Mandatory,ParameterSetName='Run')][string]$Before,
    [Parameter(Mandatory,ParameterSetName='Run')][string]$After,
    [Parameter(Mandatory,ParameterSetName='Run')][string]$Video,
    [Parameter(Mandatory,ParameterSetName='Report')][string]$BeforeFolder,
    [Parameter(Mandatory,ParameterSetName='Report')][string]$AfterFolder,
    [string]$FFmpegPath='ffmpeg.exe',[ValidateRange(1,50)][int]$Pairs=5,
    [ValidateSet(1,8)][int]$Fps=8,
    [ValidateRange(0,86400000)][int]$StartMs=0,[ValidateRange(125,3600000)][int]$DurationMs=30000
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/ReplayResources.ps1"
$stepMs=1000/$Fps

function Read-PanelRun($dir) {
    $perf=Measure-ReplayResources $dir $Fps
    $samples=@(Import-Csv -LiteralPath "$dir/results.tsv" -Delimiter "`t" | ForEach-Object { $_.ms })
    if(!$perf -or $samples.Count -ne $perf['Frames processed']){throw 'Incomplete offered frame stream'}
    $timeline=[Collections.Generic.HashSet[string]]::new()
    foreach($ms in $samples){
        if($ms -notmatch '^\d+$' -or !$timeline.Add($ms)){throw 'Invalid offered timestamp'}
    }
    $frames=@{}
    foreach($row in (Import-Csv -LiteralPath "$dir/frames.tsv" -Delimiter "`t")){
        if(!$timeline.Contains($row.ms) -or $row.panel -notin 'inventory','container' -or
           $row.valid -notin '0','1' -or $row.micros -notmatch '^\d+$'){
            throw "Invalid panel row at $($row.ms)"
        }
        $frames.Add($row.ms,$row)
    }
    $last=Import-Csv -LiteralPath "$dir/performance.csv" | Select-Object -Last 1
    if($frames.Count -ne [int]$last.panels){throw 'Incomplete panel stream'}
    @{Times=$samples;Frames=$frames;Perf=$perf;Cost=[Collections.Generic.List[long]]::new()
      Panels=[Collections.Generic.List[long]]::new()}
}

function Compare-PanelRuns($left,$right) {
    $a=Read-PanelRun $left
    $b=Read-PanelRun $right
    if(($a.Times -join ',') -ne ($b.Times -join ',')){throw 'Replay timeline mismatch'}
    for($i=1;$i -lt $a.Times.Count;$i++){
        if([int]$a.Times[$i]-[int]$a.Times[$i-1] -ne $stepMs){throw "Expected consecutive samples at $Fps Hz"}
    }
    $result=[ordered]@{Offered=$a.Times.Count;MissingVsBefore=0;AddedVsBefore=0;ChangedPanel=0;ChangedReading=0
        LostValid=0;Recovered=0;Unrecovered=0;MaxRecoveryMs=$null;ChangedPanelData=0}
    # A missing detection is relative to A. Gameplay with no panel on either side is neutral.
    $gap=$null
    $referenceGap=$maxReferenceMs=$null
    $referenceFrames=$referenceMisses=$referenceRecovered=$referenceUnrecovered=0
    $inventory=[Collections.Generic.List[long]]::new()
    $result.InventoryFreshPairs=0
    $result.InventoryFaster=0
    foreach($ms in $a.Times){
        $old=$a.Frames[$ms]
        $new=$b.Frames[$ms]
        if($old -and !$new){$result.MissingVsBefore++}
        if($new -and !$old){$result.AddedVsBefore++}
        if($old -and $new -and $old.panel -ne $new.panel){$result.ChangedPanel++}
        $sameData=$false
        # Replay sets valid only on a fresh accepted snapshot. Unchanged frames also cost time.
        if($old -and $new -and $old.panel -eq $new.panel){
            $a.Panels.Add([long]$old.micros)
            $b.Panels.Add([long]$new.micros)
            # A difference of marginal medians can compare two unrelated frames.
            if($old.panel -eq 'inventory'){
                $delta=[long]$new.micros-[long]$old.micros
                $inventory.Add($delta)
                if($delta -lt 0){$result.InventoryFaster++}
                if($old.valid -eq '1' -and $new.valid -eq '1'){$result.InventoryFreshPairs++}
            }
            $sameData=$true
            foreach($key in 'loot','coins','key','items','tags','box','protected','title','missing','unknown','stacks'){
                if($old.$key -cne $new.$key){$sameData=$false;$result.ChangedPanelData++;break}
            }
        }
        # Compare with Before at this timestamp. The reference itself can be wrong.
        # Missing values, a closed panel or a stale reference end the observation window.
        if($old.panel -ne 'inventory' -or $old.valid -ne '1' -or $null -eq $old.items -or
           $old.loot -notmatch '^\d+$' -or $old.protected -notmatch '^\d+$'){
            if($null -ne $referenceGap){$referenceUnrecovered++; $referenceGap=$null}
        }else{
            $referenceFrames++
            if(!$sameData -or $new.valid -ne '1'){
                $referenceMisses++
                if($null -eq $referenceGap){$referenceGap=[int]$ms}
                $referenceStreak=0
            }elseif($null -ne $referenceGap -and (++$referenceStreak) -eq 2){
                $referenceRecovered++
                $maxReferenceMs=[math]::Max([int]$maxReferenceMs,([int]$ms-$referenceGap))
                $referenceGap=$null
            }
        }
        if($null -ne $gap -and ($old.valid -ne '1' -or $old.panel -ne $kind)){
            $result.Unrecovered++
            $gap=$null
        }
        if($old.valid -ne '1'){continue}
        if($new.valid -ne '1' -or $new.panel -ne $old.panel){
            $result.LostValid++
            if($null -eq $gap){$gap=[int]$ms;$kind=$old.panel}
            $streak=0
            continue
        }
        # Compare exactly the same valid panel samples. Recovery needs two in a row.
        if($old.loot -cne $new.loot -or $old.coins -cne $new.coins -or
           $old.items -cne $new.items -or $old.tags -cne $new.tags){$result.ChangedReading++}
        $a.Cost.Add([long]$old.micros)
        $b.Cost.Add([long]$new.micros)
        if($null -ne $gap -and (++$streak) -eq 2){
            $result.Recovered++
            $result.MaxRecoveryMs=[math]::Max([int]$result.MaxRecoveryMs,([int]$ms-$gap))
            $gap=$null
        }
    }
    if($null -ne $gap){$result.Unrecovered++}
    if($null -ne $referenceGap){$referenceUnrecovered++}
    $result.Matched=$a.Cost.Count
    $result.MatchedPanels=$a.Panels.Count
    $result.InventoryPairs=$inventory.Count
    $result.InventoryDeltaP50ms=if($inventory.Count){
        $inventory.Sort()
        $inventory[[int][math]::Ceiling($inventory.Count/2)-1]/1000
    }
    foreach($name in 'Before','After'){
        $run=if($name -eq 'Before'){$a}else{$b}
        $run.Cost.Sort()
        $run.Panels.Sort()
        $result["${name}Panels"]=$run.Frames.Count
        $result["${name}NoPanel"]=$result.Offered-$run.Frames.Count
        $unchangedOrInvalid=@($run.Frames.Values | Where-Object valid -eq '0').Count
        $result["${name}NoFreshSnapshot"]=$unchangedOrInvalid
        $result["${name}Valid"]=$run.Frames.Count-$unchangedOrInvalid
        foreach($q in 50,95,99){
            $result["${name}PanelP${q}ms"]=if($result.MatchedPanels){
                $run.Panels[[int][math]::Ceiling($result.MatchedPanels*$q/100)-1]/1000
            }
            $result["${name}P${q}ms"]=if($result.Matched){
                $run.Cost[[int][math]::Ceiling($result.Matched*$q/100)-1]/1000
            }
        }
        $result["${name}CpuMsPerFrame"]=$run.Perf['Tracker CPU ms per frame']
        $result["${name}PeakMiB"]=$run.Perf['Tracker RAM peak (MiB)']
        $result["${name}PrivateMiB"]=$run.Perf['Tracker private peak (MiB)']
    }
    $result.InventoryReferenceFrames=$referenceFrames
    $result.InventoryReferenceMisses=$referenceMisses
    $result.InventoryReferenceRecovered=$referenceRecovered
    $result.InventoryReferenceUnrecovered=$referenceUnrecovered
    $result.InventoryReferenceMaxRecoveryMs=$maxReferenceMs
    [pscustomobject]$result
}

if($PSCmdlet.ParameterSetName -eq 'Report'){Compare-PanelRuns $BeforeFolder $AfterFolder;return}
& "$PSScriptRoot/Require-IdleGame.ps1"
if($DurationMs%$stepMs){throw "Use whole $stepMs ms samples at $Fps Hz"}
$root=(Resolve-Path "$PSScriptRoot/..").Path
$clip=(Get-Item -LiteralPath $Video).FullName
$ff=(Get-Command $FFmpegPath -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$out=(New-Item -ItemType Directory -Path "$env:TEMP/hb-pairs-$([guid]::NewGuid().ToString('N'))").FullName
Write-Host "Replay output $out"
$meta=[ordered]@{VideoHash=(Get-FileHash -LiteralPath $clip).Hash;Decoder=(Get-FileHash -LiteralPath $ff).Hash
    Fps=$Fps;StartMs=$StartMs;DurationMs=$DurationMs;Pairs=$Pairs;Prepared=$env:HB_REPLAY_PREPARE;Worker=$env:LOOT_REPLAY_WORKER}
$harness='Replay.cs','ReplayPerformance.cs','PriceReplay.cs','FixtureInput.cs','Stage-Input.ps1'
$meta.Harness=@{}
foreach($name in $harness){$meta.Harness[$name]=(Get-FileHash -LiteralPath "$PSScriptRoot/$name").Hash}
foreach($side in 'Before','After'){
    & "$PSScriptRoot/Require-IdleGame.ps1"
    $ref=if($side -eq 'Before'){$Before}else{$After}
    $sha=git -C $root rev-parse --verify --end-of-options "$ref^{commit}"
    if($LASTEXITCODE){throw "Missing commit $ref"}
    $meta[$side]=$sha
    $tree="$out/$side"
    git -C $root archive --format=zip --output="$tree.zip" $sha work/Source
    if($LASTEXITCODE){throw "Cannot stage $sha"}
    [IO.Compression.ZipFile]::ExtractToDirectory("$tree.zip",$tree)
    New-Item -ItemType Directory "$tree/tests" | Out-Null
    foreach($file in $harness){
        Copy-Item -LiteralPath "$PSScriptRoot/$file" -Destination "$tree/tests"
        if((Get-FileHash -LiteralPath "$tree/tests/$file").Hash -ne $meta.Harness[$file]){throw 'Harness changed'}
    }
    & "$PSScriptRoot/Require-IdleGame.ps1"
    & dotnet build "$tree/work/Source/Tracker.csproj" -c Release -p:Harness=Replay -p:NuGetAudit=false --source "$HOME/.nuget/packages" -o "$tree/bin" -v:q
    if($LASTEXITCODE){throw "Replay build failed for $sha"}
}
$meta | ConvertTo-Json | Set-Content "$out/run.json"
for($i=1;$i -le $Pairs;$i++){
    $order=if($i%2){'Before','After'}else{'After','Before'}
    foreach($side in $order){
        & "$PSScriptRoot/Require-IdleGame.ps1"
        $dir=(New-Item -ItemType Directory "$out/$i-$side").FullName
        & "$out/$side/bin/Replay.exe" $ff $clip $Fps "$dir/frames.tsv" --record $StartMs $DurationMs *> "$dir/run.log"
        if($LASTEXITCODE){throw "Discard incomplete replay ($LASTEXITCODE). See $dir/run.log"}
    }
    $row=Compare-PanelRuns "$out/$i-Before" "$out/$i-After"
    if($row.Offered -ne $DurationMs/$stepMs){throw 'Short input. Choose a complete clip interval.'}
    if(!$row.MatchedPanels){Write-Warning 'No common panels. Timings unavailable.'}
    $row | Select-Object @{n='Pair';e={$i}},@{n='First';e={$order[0]}},* | Export-Csv "$out/pairs.csv" -Append
    Write-Host "Pair $i, $($row.Matched) valid matches, $($row.LostValid) lost"
}
Import-Csv "$out/pairs.csv"
