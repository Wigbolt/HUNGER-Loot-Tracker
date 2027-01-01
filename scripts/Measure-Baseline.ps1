# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Run in PowerShell 7 on an interactive Windows desktop. Output must be new.
param([Parameter(Mandatory)][string]$Raw,[Parameter(Mandatory)][string]$Out,
      [Parameter(Mandatory)][string]$Control,[string]$Candidate,[int]$Pairs=5)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/../tests/Require-IdleGame.ps1"
if($Pairs -lt 5){throw 'Use at least five pairs'}
if((Get-Item $Raw).Length % 14745600){throw 'Expected complete 2560x1440 BGRA frames'}
$root=(New-Item $Out -ItemType Directory).FullName
$staging=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('hb-check-'+[guid]::NewGuid().ToString('N')))
$trees=@{ref=$Control}
if($Candidate){$trees['next']=$Candidate}
$prev=$env:LOOT_REPLAY_PREPARE
Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class BuddyGuiStats {
 [DllImport("user32.dll")] public static extern int GetGuiResources(System.IntPtr h,int flags);
}
'@
try{
foreach($key in $trees.Keys){
    $tree=$trees[$key]
    & "$tree/tests/PriceReplay.ps1" -Project $tree -Stage "$staging/$key" > "$root/$key-build.log"
}
foreach($i in 1..$Pairs){
    $order=if($i%2){'ref','next'}else{'next','ref'}
    foreach($warm in 0,1){
        $env:LOOT_REPLAY_PREPARE="$warm"
        foreach($key in $order){
            if(!$trees.ContainsKey($key)){continue}
            $name="$key-$warm-$i"
            $prefix="$root/$name"
            $timer=[Diagnostics.Stopwatch]::StartNew()
            $p=Start-Process "$staging/$key/bin/Replay.exe" -ArgumentList "--prices ""$Raw"" ""$prefix""" -PassThru -WindowStyle Hidden -RedirectStandardOutput "$prefix.log" -RedirectStandardError "$prefix.err"
            $samples=[Collections.Generic.List[string]]::new()
            $samples.Add('elapsedMs,gdi,user,handles,workingBytes,privateBytes,cpuMs')
            while(!$p.HasExited){
                try{
                    $p.Refresh()
                    $h=$p.Handle
                    $samples.Add("$($timer.ElapsedMilliseconds),$([BuddyGuiStats]::GetGuiResources($h,0)),$([BuddyGuiStats]::GetGuiResources($h,1)),$($p.HandleCount),$($p.WorkingSet64),$($p.PrivateMemorySize64),$([int]$p.TotalProcessorTime.TotalMilliseconds)")
                } catch {if(!$p.HasExited){throw}}
                Start-Sleep -Milliseconds 50
            }
            $p.WaitForExit()
            $samples|Set-Content "$prefix.resources"
            if($p.ExitCode -ne 0){throw "Replay failed $name"}
            $p.Dispose()
            "$name $(Get-Content "$prefix.log" -Tail 1)"
        }
    }
}
}finally{
    $env:LOOT_REPLAY_PREPARE=$prev
    if($staging.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $staging.Name -match '^hb-check-[0-9a-f]{32}$' -and !$staging.LinkType){
        Remove-Item -LiteralPath $staging.FullName -Recurse -Force
    }
}
