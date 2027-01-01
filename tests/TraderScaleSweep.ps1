#requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param(
    [Parameter(Mandatory)][string]$Source,
    [Parameter(Mandatory)][string]$ReleasePrep,
    [Parameter(Mandatory)][string]$Frames,
    [Parameter(Mandatory)][string]$Output,
    [string]$Reference
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=(Get-Item -LiteralPath $Frames).FullName
$out=(New-Item -ItemType Directory -Path $Output).FullName
# A candidate must use the same labels, pixels and test harness as the reference.
$inputs=@((Get-Item "$root/captures.csv"),(Get-Item "$ReleasePrep/ScannerReplay.cs")) +
    @(Get-ChildItem "$root/test-*.bmp","$root/negative-*.bmp" | Sort-Object Name)
$hashes=$inputs | ForEach-Object {"$($_.Name) $((Get-FileHash -LiteralPath $_.FullName).Hash)"}
$hashes | Set-Content -LiteralPath "$out/inputs.txt"
if($Reference){
    $refDir=(Get-Item -LiteralPath $Reference).DirectoryName
    if(Compare-Object $hashes (Get-Content -LiteralPath "$refDir/inputs.txt")){throw 'Replay inputs differ'}
}
$src=(New-Item -ItemType Directory -Path "$out/source").FullName
foreach($file in '*.cs','*.dat','chateau.jpg','notification.wav','crafting.json','skins.json','Tracker.csproj','PackCatalogs.ps1'){
    Copy-Item "$Source/$file" $src -Exclude UserData.cs
}
# Isolate settings and logs, including optional local digit training.
$storage=[IO.File]::ReadAllText((Get-Item -LiteralPath "$Source/UserData.cs").FullName)
$local='Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)'
if(!$storage.Contains($local)){throw 'Review UserData isolation'}
[IO.File]::WriteAllText("$src/UserData.cs",$storage.Replace($local,'AppContext.BaseDirectory'))

# Keep the release harness, including negative frames, and change the test renderings.
$code=[IO.File]::ReadAllText((Get-Item -LiteralPath "$ReleasePrep/ScannerReplay.cs").FullName)
$matrix='(?s)foreach\(var \(w,h,d\) in new\[\]\{.*?\}\)'
if([regex]::Matches($code,$matrix).Count -ne 1 -or !$code.Contains('CaptureAlignedTrader(')){throw 'Review release harness'}
# Pair the original full-window resize with a centered 16:9 image of the same height.
# Compute the input geometry independently of the production DisplayGeometry.
$cases='(0,0,0),(1304,732,0),(1304,732,-1),(1320,740,0),(1320,740,-1),(1328,744,0),(1328,744,-1)'
$draw='else if(shift==0)'
$label='$"{width}x{height}"'
if(!$code.Contains($draw) -or !$code.Contains($label)){throw 'Review drawing and labels'}
$center='else if(shift==-1){
                    int w=(int)Math.Round(height*16d/9);
                    g.Clear(Color.Black);
                    g.DrawImage(original,new Rectangle((width-w)/2,0,w,height));
                }'
$code=$code.Replace($draw,$center+$draw).Replace($label,$label+'+(shift==-1?"-center":"-fill")')
[IO.File]::WriteAllText("$src/ScannerReplay.cs",($code -replace $matrix,"foreach(var (w,h,d) in new[]{$cases})"))
$cache=if($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{"$HOME/.nuget/packages"}
# Launch this script in a separate pwsh process to keep CLI state local.
$env:DOTNET_CLI_HOME=$out
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_NOLOGO='1'
$env:NUGET_PACKAGES=$cache
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1'
& dotnet build "$src/Tracker.csproj" -c Release -p:Harness=Loot.ScannerReplay -p:DefineConstants=ALIGNED_TRADER_REPLAY -p:NuGetAudit=false -p:UseSharedCompilation=false "-p:RestoreSources=$cache" -v:q -o "$out/bin"
if($LASTEXITCODE){throw 'Build failed'}
& "$out/bin/Loot.ScannerReplay.exe" $root "$out/frames.json"
if($LASTEXITCODE){throw 'Scanner failed'}

# Prices, vendor and rank have independent labels. Other fields are consistency
# checks against the frozen native RC191 reading, never a new candidate's OCR.
function Read-Sweep([string]$path){
    $map=@{}
    foreach($row in Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -AsHashtable){
        $map.Add("$($row.Size)/$($row.Id)",$row.Values)
    }
    return $map
}
$scan=Read-Sweep "$out/frames.json"
$base=if($Reference){Read-Sweep $Reference}else{$scan}
$gold=@{}
foreach($r in Import-Csv -LiteralPath "$root/captures.csv"){
    $id="test-$($r.Second)"
    $labels=$base["native/$id"].Clone()
    foreach($k in @($labels.Keys -like 'Ask/*')){$labels.Remove($k)}
    $labels['Vendor']=$r.Vendor
    $labels['Rank']=$r.Rank
    $pos=$r.Positions.Split(' ')
    $prices=$r.Copper.Split(' ')
    if($pos.Count -ne $prices.Count){throw "Bad labels $id"}
    for($i=0;$i -lt $pos.Count;$i++){$labels.Add("Ask/$($pos[$i])",$prices[$i])}
    $gold.Add($id,$labels)
}
if(@($gold.psbase.Values.Keys -like 'Bid/*').Count -ne 757){throw 'Incomplete native reference bids'}
if($gold.Count -ne 19 -or @($gold.psbase.Values.Keys -like 'Ask/*').Count -ne 105){throw 'Wrong label set'}
foreach($f in Get-ChildItem "$root/negative-*.bmp"){$gold.Add($f.BaseName,@{})}
if($gold.Count -ne 23 -or $scan.Count -ne 161 -or $base.Count -ne 161){throw 'Incomplete sweep'}

function Status-Of($expected,$actual){
    if($null -eq $actual){if($null -eq $expected){return 'absent'}else{return 'missing'}}
    if($null -eq $expected){return 'extra'}
    if($actual -ceq $expected){return 'ok'}
    return 'wrong'
}
$fail=0
$diff=[Collections.Generic.List[object]]::new()
$summary=foreach($size in 'native','1304x732-fill','1304x732-center','1320x740-fill','1320x740-center','1328x744-fill','1328x744-center'){
    $s=[ordered]@{Size=$size;Shops=0;Timers=0;Asks=0;AskMiss=0;Bids=0;BidMiss=0;Badges=0;Counts=0;WrongNumbers=0;ExtraNumbers=0;ExtraItems=0;FalseShops=0;Regressions=0}
    foreach($id in $gold.Keys | Sort-Object){
        $key="$size/$id"
        $a=$base[$key]; $b=$scan[$key]; $g=$gold[$id]
        if($null -eq $a -or $null -eq $b){throw "Missing $key"}
        if($id.StartsWith('negative-') -and $b.Count){$s.FalseShops++;$fail++}
        if($g.Count -and $g.Vendor -ceq $b['Vendor'] -and $g.Rank -ceq $b['Rank']){$s.Shops++}
        # Include every extra slot, even if it is absent from both native labels and RC191.
        foreach($k in (@($g.Keys)+@($a.Keys)+@($b.Keys) | Sort-Object -Unique)){
            $old=Status-Of $g[$k] $a[$k]
            $new=Status-Of $g[$k] $b[$k]
            $m=$k.Split('/')[0]
            if($new -eq 'ok' -and $m -in 'Ask','Bid','Badge','Count','Timer'){$s[$m+'s']++}
            if($new -eq 'missing' -and $m -in 'Ask','Bid'){$s[$m+'Miss']++}
            if($new -eq 'extra' -and $m -eq 'Item'){$s.ExtraItems++}
            if($new -in 'extra','wrong' -and $m -notin 'Item','Name','Vendor'){$s[$new+'Numbers']++}
            if($new -in 'wrong','extra' -and $m -in 'Ask','Rank','Vendor'){$fail++}
            if($new -eq 'ok' -and $old -eq 'ok'){continue}
            $loss=($old -eq 'ok' -and $new -ne 'ok') -or ($new -in 'wrong','extra' -and $a[$k] -cne $b[$k])
            if($loss){$s.Regressions++;$fail++}
            $diff.Add([pscustomobject]@{Size=$size;Frame=$id;Field=$k;Expected=$g[$k];Before=$a[$k];After=$b[$k];Status=$new;Regression=$loss})
        }
    }
    [pscustomobject]$s
}
$summary | Export-Csv "$out/summary.csv"
$diff | Export-Csv "$out/details.csv"
$summary | Format-Table Size,Shops,Timers,Asks,Bids,WrongNumbers,ExtraNumbers,FalseShops,Regressions -AutoSize
Write-Host "Per-field comparison saved in $out/details.csv"
if($fail){throw "Wrong labels, regressions or detections on negatives. Review $out/details.csv"}
