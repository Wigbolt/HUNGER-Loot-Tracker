# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Run with the local .NET 10 SDK on PATH. Only the scratch copy is compiled.
$ErrorActionPreference='Stop'
& "$PSScriptRoot/Require-IdleGame.ps1"
$root=Join-Path ([IO.Path]::GetTempPath()) ('PouchCheck-'+[guid]::NewGuid().ToString('N'))
$src=New-Item -ItemType Directory -Path "$root/work/Source"
$tests=New-Item -ItemType Directory -Path "$root/tests"
Get-ChildItem "$PSScriptRoot/../work/Source" -File | Copy-Item -Destination $src
Get-ChildItem "$PSScriptRoot" -File -Filter '*.cs' | Copy-Item -Destination $tests
Copy-Item "$PSScriptRoot/Stage-Input.ps1" $tests
Copy-Item "$PSScriptRoot/PouchCommit.cs" "$tests/PouchCommitChecks.cs"
Push-Location $src
try {
    # Run TickLive from the actual raid probes onwards. Substitute OS input only in this test build.
    $path=Join-Path $src 'Loot.cs'
    $s=[IO.File]::ReadAllText($path)
    $start=$s.IndexOf('async System.Threading.Tasks.Task TickLive()')
    $a=$s.IndexOf('gameWindow=GetForegroundWindow();',$start)
    $b=$s.IndexOf('bool grid = Probe(1098, 674);',$a)
    $c=$s.IndexOf('catch (Exception ex)',$b)
    if($start -lt 0 -or $a -lt $start -or $b -lt $a -or $c -lt $b){throw 'Check TickLive boundaries'}
    $tick=$s.Substring($b,$c-$b).Replace('RecheckScanWindow();','TrialWindow(ready);').Replace('GetForegroundWindow()','trialWindow')
    $tick=$tick.Replace('Screen.PrimaryScreen.Bounds.Size','trialScreen.Size').Replace('VisiblePriceSlots(full)','trialLabels')
    # Synthetic pouch frames have no journal capture. Initialize the skipped capture flag at fixture entry.
    # Preserve the non-raid methods and metrics at compile time. Skip unrelated window setup.
    $t=$s.LastIndexOf('try',$s.IndexOf('if(wideFrame==null && !PrepareDisplay()',$a))
    if($t -lt $a -or !$s.Substring($t,$b-$t).Contains('if(wideFrame==null && !PrepareDisplay()')){throw 'Missing raid block'}
    $s=$s.Substring(0,$a)+'if(trialScreen==null)throw new InvalidOperationException(); gameWindow=trialWindow=1; if(trialScreen!=null)goto fixture; '+
       $s.Substring($a,$t-$a)+'fixture: freshQuestFrame=false; try { if(trialScreen!=null)goto probe; '+$s.Substring($t+3,$b-$t-3).TrimStart().Substring(1)+
       'probe: '+$tick+$s.Substring($c)
    $s=$s.Replace('target.CopyFromScreen(x+offset.X','TrialCopy(target,x+offset.X').Replace('g.CopyFromScreen(offset.X+sx','TrialCopy(g,offset.X+sx')
    $s=$s.Replace('ReferenceEquals(frame,liveFrame) && hover.Visible)', 'ReferenceEquals(frame,liveFrame) && trialHover)')
    $s=$s.Replace('g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);','TrialCopy(g,0,0,0,0,rect.Size);')
    if($s.Contains('CopyFromScreen') -or !$tick.Contains('TrialWindow(ready);') -or !$s.Contains('&& trialHover)')){throw 'Fixture boundary changed'}
    # Counters only, with the original short-circuit evaluation and confirmations intact.
    $s=$s.Replace('bool RecoveredBag(Bitmap frame,Reading next){','bool RecoveredBag(Bitmap frame,Reading next){ trialChecks++;')
    $s=$s.Replace('void ConfirmGain()', 'void ConfirmGain(){trialGains++;TrialConfirmGain();} void TrialConfirmGain()')
    [IO.File]::WriteAllText($path,$s)
    Write-Output "Build $root"
    dotnet build Tracker.csproj -c Release -p:Harness=RaidChecks -p:StartupObject=PouchCommitChecks -p:NuGetAudit=false "-p:RestoreSources=$root" -o "$root/out" -v:q
    if($LASTEXITCODE){throw 'Build failed'}
    & "$PSScriptRoot/Require-IdleGame.ps1"
    & "$root/out/RaidChecks.exe"
    if($LASTEXITCODE){throw 'Pouch check failed'}
}finally{
    Pop-Location
    $stage=Get-Item -LiteralPath $root
    if($stage.Parent.FullName -eq (Resolve-Path ([IO.Path]::GetTempPath())).Path.TrimEnd('\') -and
       $stage.Name -match '^PouchCheck-[0-9a-f]{32}$' -and
       !($stage.Attributes -band [IO.FileAttributes]::ReparsePoint)){
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
