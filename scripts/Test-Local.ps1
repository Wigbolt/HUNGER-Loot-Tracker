#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
[CmdletBinding()]
param([ValidateRange(5,50)][int]$Rounds=5,[switch]$FailOnReview,[string]$HoverImage)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/Candidate.ps1"
. "$PSScriptRoot/RegressionMetrics.ps1"
$root=(Resolve-Path "$PSScriptRoot/..").Path
$version=(Read-Candidate $root).Version
$next='RC'+($version -split '\.')[-1]
$refs=[ordered]@{
    RC163='1bf3bfdb85ef8d5390a1b2f94b135337272cb5a6'
    RC179='0c9601ab410f3667ce5d2cbf19dd04e2aa195752'
    RC180='421bd15f12c292ae13be0af19f313064802d1b63'
    RC181='9cce536db41974cf8ffc76ab9f803e25bb293a0b'
    RC182='32b44dad340b4f6ab68d6e8e44545162d1994ced'
}
if($refs.Contains($next)){throw 'Candidate must differ from references'}
function Assert-IdleDesktop {
    & "$root/tests/Require-IdleGame.ps1"
    if(Get-Process 'LootTracker*' -ErrorAction SilentlyContinue){throw 'Close Buddy before measuring the local suite.'}
}
Assert-IdleDesktop
if($HoverImage){$HoverImage=(Resolve-Path -LiteralPath $HoverImage).Path}
$out=(New-Item -ItemType Directory "$root/outputs/regression/$next-$(Get-Date -Format yyyyMMdd-HHmmssfff)").FullName
Write-Host "Results in $out"
$tmp=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-local-'+[guid]::NewGuid().ToString('N')))
$oldPath=$env:Path
$oldRoot=$env:DOTNET_ROOT
function Invoke-Checked([string]$Name,[string]$Command,[string[]]$Arguments){
    & $Command @Arguments > "$out/$Name.log" 2>&1
    if($LASTEXITCODE){
        Get-Content "$out/$Name.log" -Tail 12 | Out-Host
        throw "$Name failed ($LASTEXITCODE)"
    }
}
Push-Location $root
try{
    if(!(Get-Command dotnet -ErrorAction SilentlyContinue) -or !(dotnet --list-sdks | Where-Object {$_ -match '^10\.'})){
        $sdk=if($env:HB_SDK){$env:HB_SDK}else{"$HOME/Documents/Codex/RC62-local-bench/sdk"}
        if(!(Test-Path "$sdk/dotnet.exe")){throw 'Set HB_SDK to a local .NET 10 SDK directory.'}
        $env:DOTNET_ROOT=$sdk
        $env:Path="$sdk;$oldPath"
    }
    $sdkVersion=dotnet --version
    if($LASTEXITCODE){throw 'No working SDK'}
    $head=git rev-parse HEAD
    if($LASTEXITCODE){throw 'Run in a Git checkout with all reference commits'}
    $meta=[ordered]@{candidate=$version;head=$head;changes=@(git status --porcelain);references=$refs
        sdk=$sdkVersion;rounds=$Rounds;windows=[Environment]::OSVersion.VersionString
        gpu=@(Get-CimInstance Win32_VideoController | Select-Object Name,DriverVersion,CurrentHorizontalResolution,CurrentVerticalResolution,CurrentRefreshRate)
        hoverImage=[bool]$HoverImage;liveGame='Not measured';state='STARTED'}
    $meta | ConvertTo-Json -Depth 5 | Set-Content "$out/run.json"
    Write-Host 'Checking release build, functional regressions and fixed-seed stress'
    Invoke-Checked quality pwsh @('-NoProfile','-File','scripts/Check-Candidate.ps1')
    Invoke-Checked metrics pwsh @('-NoProfile','-File','tests/RegressionMetrics.ps1')
    Invoke-Checked versions pwsh @('-NoProfile','-File','tests/ReleaseVersions.ps1')
    Invoke-Checked resources pwsh @('-NoProfile','-File','tests/ReplayResourceChecks.ps1')
    $raid="$tmp/raid"
    Invoke-Checked build dotnet @('build','work/Source/Tracker.csproj','-c','Release','-p:Harness=RaidChecks','-o',$raid,'-v:q')
    Invoke-Checked raid "$raid/RaidChecks.exe" @()
    Invoke-Checked queue "$raid/RaidChecks.exe" @('--queue-replay')
    Invoke-Checked connector "$raid/RaidChecks.exe" @('--connector')
    Invoke-Checked slide "$raid/RaidChecks.exe" @('--slide')
    Invoke-Checked paint "$raid/RaidChecks.exe" @('--paint-check')
    Invoke-Checked empty "$raid/RaidChecks.exe" @('--empty-slot')
    Invoke-Checked stress "$raid/RaidChecks.exe" @('1','40')
    if($HoverImage){Invoke-Checked hover "$raid/RaidChecks.exe" @('--empty-hover',$HoverImage)}
    $builds=@($refs.Keys)+$next
    $inventory=@{$next="$raid/RaidChecks.exe"}
    foreach($build in $builds){
        Write-Host "Preparing $build"
        $src="$tmp/$build/work/Source"
        if($refs.Contains($build)){
            $zip="$tmp/$build.zip"
            Invoke-Checked "export-$build" git @('archive','--format=zip',"--output=$zip",$refs[$build],'work/Source','tests')
            [IO.Compression.ZipFile]::ExtractToDirectory($zip,"$tmp/$build")
            # Use identical measurement boundaries and diagnostic assertions for every build.
            Copy-Item tests/InventoryBenchChecks.cs -Destination "$tmp/$build/tests" -Force
            Invoke-Checked "inventory-$build" dotnet @('build',"$src/Tracker.csproj",'-c','Release','-p:Harness=RaidChecks','-o',"$tmp/$build/raid",'-v:q')
            $inventory[$build]="$tmp/$build/raid/RaidChecks.exe"
        }else{
            New-Item -ItemType Directory $src | Out-Null
            Get-ChildItem work/Source -File | Where-Object Extension -In '.cs','.csproj','.dat','.json','.ico','.jpg','.wav' |
                Copy-Item -Destination $src
            Copy-Item work/Source/PackCatalogs.ps1 -Destination $src
        }
        Copy-Item tests/LocalPerf.cs,tests/FixtureInput.cs -Destination $src
        Get-ChildItem $src -File | Get-FileHash | Select-Object @{n='File';e={Split-Path $_.Path -Leaf}},Hash |
            Export-Csv "$out/$build-inputs.csv"
        Invoke-Checked "build-$build" dotnet @('build',"$src/Tracker.csproj",'-c','Release','-p:Harness=LocalPerf','-o',"$tmp/$build/bin",'-v:q')
        $actual=(Get-Item "$tmp/$build/bin/LocalPerf.dll").VersionInfo.ProductVersion
        if($actual -cne "1.0.0-rc.$($build.Substring(2))"){throw "Unexpected version $actual for $build"}
    }
    $firstDisplay=[Collections.Generic.List[object]]::new()
    $rows=foreach($round in 1..$Rounds){
        foreach($offset in 0..($builds.Count-1)){
            $build=$builds[($round-1+$offset)%$builds.Count]
            Write-Host "Round $round/$Rounds $build"
            $file="$out/$build-$round.csv"
            & "$tmp/$build/bin/LocalPerf.exe" > $file 2> "$file.err"
            if($LASTEXITCODE){Get-Content "$file.err" | Out-Host;throw "Benchmark failed $build"}
            Assert-IdleDesktop
            $name="inventory-$build-$round"
            Invoke-Checked $name $inventory[$build] @('--inventory-bench')
            Assert-IdleDesktop
            $samples=@(Read-LocalSamples $file)+@(Read-InventorySamples "$out/$name.log")
            $firstDisplay.Add((Read-FirstDisplay "$out/$name.log" $build $round ($offset+1)))
            foreach($sample in $samples){
                [pscustomobject]@{Build=$build;Round=$round;Order=$offset+1;Metric=$sample.Metric;Value=$sample.Value}
            }
        }
    }
    $rows | Export-Csv "$out/rounds.csv"
    $firstDisplay | Export-Csv "$out/first-display.csv"
    $report=@(Compare-RegressionRuns $rows $next @($refs.Keys) $Rounds)
    $report | Export-Csv "$out/comparison.csv"
    $report | Format-Table -AutoSize | Out-String -Width 180 | Tee-Object "$out/summary.txt" | Out-Host
    $alerts=@($report | Where-Object Status -eq REVIEW)
    $meta.state=if($alerts.Count){'REVIEW'}else{'PASS'}
    $meta | ConvertTo-Json -Depth 5 | Set-Content "$out/run.json"
    Write-Host "Functional checks passed. $($alerts.Count) performance flags. Game FPS not measured."
    if($alerts.Count -and $FailOnReview){throw 'Review flagged performance differences'}
}finally{
    Pop-Location
    $env:Path=$oldPath
    $env:DOTNET_ROOT=$oldRoot
    if($tmp.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $tmp.Name -match '^hb-local-[a-f0-9]{32}$' -and !$tmp.LinkType){
        Remove-Item -LiteralPath $tmp.FullName -Recurse -Force
    }
}
