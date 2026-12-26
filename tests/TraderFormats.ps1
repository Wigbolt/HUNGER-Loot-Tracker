#requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Compare two committed scanner versions on local VendorLabData + Verkoopprijzen.csv.
# Output must be a new directory. Suffix 0 = reference, 1 = candidate.
# A nonzero exit indicates wrong/extra fields, false positives or a regression.
param(
    [Parameter(Mandatory)][string]$Data,
    [Parameter(Mandatory)][string]$Sales,
    [Parameter(Mandatory)][string]$Output,
    [string]$Reference='590646f9c9761ad306d51eea37c7b94b33fea560',
    [string]$Candidate='HEAD',
    [ValidateRange(0,20)][int]$TimingPairs=0
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
if($TimingPairs){& "$PSScriptRoot/Require-IdleGame.ps1"}
$repo=(Get-Item "$PSScriptRoot/..").FullName
$data=(Get-Item -LiteralPath $Data).FullName
$out=(New-Item -ItemType Directory -Path $Output).FullName
$wide="$data/32x9-review"
$saleRows=Import-Csv -LiteralPath $Sales
$cases=[ordered]@{}
function Add-Capture([string]$key,[string]$path){
    $cases.Add($key,(Get-Item -LiteralPath $path).FullName)
}
$manifest=Import-Csv "$data/replay/captures.csv"
$ids=@($manifest | ForEach-Object {"test-$($_.Second)"})+
    @(Get-ChildItem "$data/replay/negative-*.bmp" | Sort-Object Name | ForEach-Object BaseName)
if($ids.Count -ne 23 -or $manifest.Count -ne 19){throw 'Expected 19 shops and four negatives'}
foreach($id in $ids){Add-Capture "native/2560x1440/$id" "$data/replay/$id.bmp"}
foreach($clip in 'short','full'){
    $last=if($clip -eq 'short'){41}else{84}
    foreach($n in 0..$last){
        Add-Capture "native/1680x1050/$clip-$n" ("$wide/Universal-04/$clip/f-{0:000}.bmp" -f $n)
    }
}
foreach($n in 17,52,69,105,131,164,193,117,121,150,154){
    Add-Capture "native/2304x1440/s-$n" ("$data/native-1610/s-{0:000}.bmp" -f $n)
}
foreach($n in @(0,1,2,3)+(8..14)+(28..32)+(42..46)){
    Add-Capture "native/2560x720/t-$n" ("$wide/Universal-01/full/t-{0:000}.bmp" -f $n)
}
foreach($n in ($saleRows | Where-Object opname -eq '14.08.08.05' | ForEach-Object seconde | Sort-Object -Unique)){
    Add-Capture "native/2304x1440/sale-$n" "$data/native-1610/sale/t-$n.bmp"
}
foreach($size in '1680x1050','1920x1200','2304x1440','2560x1600','1920x1080','3840x2160','2560x720','3840x1080','5120x1440'){
    foreach($id in $ids){Add-Capture "sim/$size/$id" "$data/replay/$id.bmp"}
}
if($cases.Count -ne 399){throw 'Incomplete format matrix'}
$cases.GetEnumerator() | ForEach-Object {"$($_.Key)`t$($_.Value)"} | Set-Content "$out/cases.tsv"
function Get-Inputs {
    foreach($file in @($cases.Values)+@($Sales,"$data/replay/captures.csv","$PSScriptRoot/TraderFormats.csv") | Sort-Object -Unique){
        (Get-FileHash -LiteralPath $file).Hash
    }
}
$hashes=Get-Inputs
$hashes | Set-Content "$out/hashes.txt"
$harness=(Get-FileHash -LiteralPath "$PSScriptRoot/TraderFormats.cs").Hash
$matrix=(Get-FileHash -LiteralPath "$out/cases.tsv").Hash
$digestList=(Get-FileHash -LiteralPath "$out/hashes.txt").Hash
"inputs $harness $matrix $digestList" | Set-Content "$out/builds.txt"
function Assert-Inputs {
    # Get-Inputs uses stable path order. Compare-Object misses swaps between paths.
    if(($hashes -join ',') -cne ((Get-Inputs) -join ',') -or
       (Get-FileHash -LiteralPath "$out/cases.tsv").Hash -ne $matrix -or
       (Get-FileHash -LiteralPath "$out/hashes.txt").Hash -ne $digestList){throw 'Replay inputs changed'}
}
$cache=if($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{"$HOME/.nuget/packages"}
$env:DOTNET_CLI_HOME=$out
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_NOLOGO='1'
$env:NUGET_PACKAGES=$cache
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1'
function Invoke-Formats([string]$tag,[string]$revision){
    $commit=git -C $repo rev-parse --verify --end-of-options "$revision^{commit}"
    if($LASTEXITCODE){throw "Missing $revision"}
    "$tag $commit" | Tee-Object -FilePath "$out/builds.txt" -Append
    git -C $repo archive --format=zip "--output=$out/$tag.zip" $commit work/Source
    if($LASTEXITCODE){throw 'Source archive failed'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$out/$tag.zip","$out/$tag")
    $src="$out/$tag/work/Source"
    # Isolate all settings and logs in the test build.
    $path="$src/UserData.cs"
    $local='Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)'
    $code=[IO.File]::ReadAllText($path)
    if(!$code.Contains($local)){throw 'Review UserData isolation'}
    [IO.File]::WriteAllText($path,$code.Replace($local,'AppContext.BaseDirectory'))
    Copy-Item -LiteralPath "$PSScriptRoot/TraderFormats.cs" -Destination $src
    $staged=(Get-FileHash -LiteralPath "$src/TraderFormats.cs").Hash
    if($staged -ne $harness){throw 'Trader harness changed'}
    & dotnet build "$src/Tracker.csproj" -c Release -p:Harness=Loot.TraderFormats -p:NuGetAudit=false "-p:RestoreSources=$cache" -v:q -o "$out/$tag/bin"
    if($LASTEXITCODE){throw 'Build failed'}
    if((Get-FileHash -LiteralPath "$out/cases.tsv").Hash -ne $matrix){throw 'Replay matrix changed'}
    & "$out/$tag/bin/Loot.TraderFormats.exe" "$out/cases.tsv" "$out/$tag.json"
    if($LASTEXITCODE){throw 'Replay failed'}
    "result $tag $commit $staged $((Get-FileHash -LiteralPath "$out/$tag.json").Hash)" | Add-Content "$out/builds.txt"
}
Invoke-Formats before $Reference
Invoke-Formats after $Candidate
Assert-Inputs


# Independent labels where available. For stability checks use the corresponding
# native reference, never a resized result or a candidate-generated expectation.
$before=Get-Content "$out/before.json" -Raw | ConvertFrom-Json -AsHashtable
$after=Get-Content "$out/after.json" -Raw | ConvertFrom-Json -AsHashtable
if($before.Count -ne $cases.Count -or $after.Count -ne $cases.Count){throw 'Incomplete results'}
$gold=@{}
function Add-Shop($id,$row){
    $g=$before[$id].Clone()
    $g['Vendor']=$row.Vendor
    $g['Rank']=$row.Rank
    $pos=$row.Positions.Split(' ')
    $prices=$row.Copper.Split(' ')
    $badges=$row.PSObject.Properties['Badges']
    if($badges){$counts=$row.Badges.Split(' ')}
    if($prices.Count -ne $pos.Count -or ($badges -and $counts.Count -ne $pos.Count)){throw "Bad labels $id"}
    foreach($k in @($g.Keys)){
        if($k -like 'Ask/*' -or ($badges -and $k -like 'Badge/*')){$g.Remove($k)}
    }
    for($i=0;$i -lt $pos.Count;$i++){
        $g.Add("Ask/$($pos[$i])",$prices[$i])
        if($badges -and $counts[$i] -ne '0'){$g.Add("Badge/$($pos[$i])",$counts[$i])}
    }
    if($id -like 'native/1680x1050/*'){
        $g['Bid/Items/1']=$row.Recipe
        $g['Bid/Equipment/4']=$row.Pocket
        $g['Item/Equipment/4']='Silver Pocket'
    }
    $gold.Add($id,$g)
}
foreach($r in $manifest){Add-Shop "native/2560x1440/test-$($r.Second)" $r}
# Stable ranges from TraderHistoryChecks and TraderChecks. Unlisted transitions are negatives.
foreach($r in Import-Csv "$PSScriptRoot/TraderFormats.csv"){
    $size=switch($r.Group){'s'{'2304x1440'} 't'{'2560x720'} default{'1680x1050'}}
    foreach($n in [int]$r.First..[int]$r.Last){Add-Shop "native/$size/$($r.Group)-$n" $r}
}
$inventory=@{}
foreach($r in $saleRows){
    $t=[double]::Parse($r.seconde,[cultureinfo]::InvariantCulture)
    $id=switch($r.opname){
        '11.40.27.03' {"native/2560x1440/test-$([math]::Round($t))"}
        '13.54.28.04' {"native/2304x1440/s-$($t*2)"}
        '14.08.08.05' {"native/2304x1440/sale-$($r.seconde)"}
        default {throw "Unknown sales recording $($r.opname)"}
    }
    if(!$inventory.Contains($id)){
        if(!$gold.Contains($id)){$gold.Add($id,$before[$id].Clone())}
        $inventory[$id]=@{}
        $g=$gold[$id]
        $g['Vendor']=$r.trader
        $g['Rank']=$r.reputatie
        foreach($k in @($g.Keys -match '^(Item|Bid|Count)/')){$g.Remove($k)}
    }
    $slot="$($r.sectie)/$($r.vak)"
    $inventory[$id].Add($slot,$r.item)
    $gold[$id].Add("Item/$slot",$r.item)
    $gold[$id].Add("Bid/$slot",$r.verkoopbod_koper)
    if($r.getal_op_icoon){$gold[$id].Add("Count/$slot",$r.getal_op_icoon)}
}
if($saleRows.Count -ne 1470 -or $inventory.Count -ne 35 -or $gold.Count -ne 87){throw 'Incomplete trader labels'}
foreach($id in $gold.Keys){
    if(!$cases.Contains($id)){throw "Unused label $id"}
    # Same 42 equipped and carried items in the three 720p visits.
    if($id -like 'native/2560x720/*'){
        foreach($slot in $inventory['native/2560x1440/test-6'].Keys){
            $gold[$id]["Item/$slot"]=$inventory['native/2560x1440/test-6'][$slot]
        }
    }
}

function Get-State($want,$found){
    if($null -eq $found){if($null -eq $want){return 'absent'}else{return 'missing'}}
    if($null -eq $want){return 'extra'}
    if($found -ceq $want){return 'ok'}
    return 'wrong'
}
$totals=[ordered]@{}
$diff=foreach($key in $cases.Keys){
    $mode,$size,$name=$key.Split('/')
    $id=if($mode -eq 'sim'){"native/2560x1440/$name"}else{$key}
    $a=$before[$key]; $b=$after[$key]
    if($null -eq $a -or $null -eq $b){throw "Missing frame $key"}
    if(!$totals.Contains("$mode/$size")){
        $totals["$mode/$size"]=[ordered]@{Mode=$mode;Size=$size;Positive=0;Negative=0;FP0=0;FP1=0;Wrong0=0;Wrong1=0;Extra0=0;Extra1=0;Changes=0;Regressions=0}
    }
    $s=$totals["$mode/$size"]
    $g=$gold[$id]
    if($null -eq $g){
        $s.Negative++
        if($a.Count){$s.FP0++}
        if($b.Count){$s.FP1++}
        $g=@{}
    }else{
        $s.Positive++
        # The reference can miss the timer on a stable frame. Preserve the miss explicitly.
        if(!$g.Contains('Timer')){$g['Timer']='visible'}
    }
    foreach($field in (@($g.Keys)+@($a.Keys)+@($b.Keys) | Sort-Object -Unique)){
        $metric=$field.Split('/')[0]
        if(!$s.Contains($metric)){
            foreach($suffix in '','0','1'){$s[$metric+$suffix]=0}
        }
        $v=$g[$field]; $x=$a[$field]; $y=$b[$field]
        if($null -ne $v){$s[$metric]++}
        if($v -eq 'visible'){
            $left=if($null -eq $x){'missing'}else{'review'}
            $right=if($null -eq $y){'missing'}else{'review'}
        }else{
            $left=Get-State $v $x
            $right=Get-State $v $y
        }
        if($left -eq 'wrong'){$s.Wrong0++}
        if($right -eq 'wrong'){$s.Wrong1++}
        if($left -eq 'extra'){$s.Extra0++}
        if($right -eq 'extra'){$s.Extra1++}
        if($left -eq 'ok'){$s[$metric+'0']++}
        if($right -eq 'ok'){$s[$metric+'1']++}
        if($left -eq 'ok' -and $right -eq 'ok'){continue}
        $loss=($left -eq 'ok' -and $right -ne 'ok') -or ($right -in 'wrong','extra' -and $x -cne $y)
        if($loss){$s.Regressions++}
        if($x -cne $y){$s.Changes++}
        [pscustomobject]@{Mode=$mode;Size=$size;Frame=$name;Field=$field;Expected=$v;Before=$x;After=$y;Old=$left;New=$right;Regression=$loss}
    }
}
$summary=foreach($s in $totals.Values){[pscustomobject]$s}
$summary | Export-Csv "$out/summary.csv"
$diff | Export-Csv "$out/details.csv"
$summary | Format-Table Mode,Size,Positive,Negative,FP1,Ask0,Ask1,Bid0,Bid1,Item0,Item1,Changes,Regressions -AutoSize
if(($summary | Where-Object {$_.FP1 -or $_.Regressions -or $_.Wrong1 -or $_.Extra1})){throw "Review $out/details.csv"}

if(!$TimingPairs){return}
# Same full frames and executable as the correctness check. Include every miss.
# Scan time excludes rendering the fixture. CPU and memory include setup and bitmap decoding.
$native=@(Get-Content "$out/cases.tsv" | Where-Object { $_ -clike 'native/*' })
$native | Set-Content "$out/native.tsv"
function Get-Percentile($sorted,$p){$sorted[[math]::Ceiling($sorted.Count*$p)-1]}
$samples=foreach($round in 1..$TimingPairs){
    $order=if($round%2){'before','after'}else{'after','before'}
    foreach($tag in $order){
        & "$PSScriptRoot/Require-IdleGame.ps1"
        $file="$out/$tag-$round"
        & "$out/$tag/bin/Loot.TraderFormats.exe" "$out/native.tsv" "$file.json" "$file-metrics.json"
        if($LASTEXITCODE){throw 'Timed replay failed'}
        $run=Get-Content "$file-metrics.json" -Raw | ConvertFrom-Json -AsHashtable
        $fields=Get-Content "$file.json" -Raw | ConvertFrom-Json -AsHashtable
        $expected=if($tag -eq 'before'){$before}else{$after}
        if($run.ScanMs.Count -ne $native.Count -or $fields.Count -ne $native.Count){throw 'Incomplete timed replay'}
        foreach($line in $native){
            $id=$line.Split("`t")[0]
            if(!$run.ScanMs.Contains($id) -or !$fields.Contains($id) -or
                (ConvertTo-Json $fields[$id] -Compress) -cne (ConvertTo-Json $expected[$id] -Compress)){
                throw "Non-repeatable scan $tag $round $id"
            }
        }
        $ms=@($run.ScanMs.Values | Sort-Object)
        [pscustomobject]@{
            Build=$tag;Round=$round;Frames=$ms.Count;P50ms=Get-Percentile $ms .50
            P95ms=Get-Percentile $ms .95;P99ms=Get-Percentile $ms .99
            CpuMs=$run.CpuMs;ElapsedMs=$run.ElapsedMs
            PeakWorkingSetMiB=$run.PeakWorkingSet/1MB;EndPrivateMiB=$run.EndPrivate/1MB
        }
    }
}
Assert-Inputs
$samples | Export-Csv "$out/timings.csv"
$samples | Format-Table -AutoSize
