# SPDX-License-Identifier: GPL-3.0-only
param([Parameter(Mandatory=$true)][string]$Exe)
$ErrorActionPreference = 'Stop'
$path = (Resolve-Path -LiteralPath $Exe).ProviderPath
$info = [Diagnostics.FileVersionInfo]::GetVersionInfo($path)
if ($info.CompanyName -ne 'Wigbolt' -or [IO.Path]::GetFileName($path) -ne "LootTracker-$($info.ProductVersion).exe") {
    throw 'Unexpected author or version metadata'
}
# Read a byte copy to avoid locking the EXE during packaging.
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($path))
$kind = [Reflection.PortableExecutableKinds]0
$machine = [Reflection.ImageFileMachine]::I386
$asm.ManifestModule.GetPEKind([ref]$kind, [ref]$machine)
if ($machine -ne 'AMD64') { throw "Unexpected target $machine" }
foreach ($ref in $asm.GetReferencedAssemblies()) {
    if ($ref.Name -notin @('mscorlib','System','System.Core','System.Windows.Forms','System.Drawing')) {
        throw "Review new dependency $($ref.Name)"
    }
}
$assets = @{coins='coins.png';chateau='chateau.png';catalog='catalog.dat';finds='finds.dat';eyes='eyes.dat';digits='digits.dat'}
if ($asm.GetManifestResourceNames().Length -ne $assets.Count) { throw 'Unexpected resource count' }
foreach ($name in $assets.Keys) {
    $stream = $asm.GetManifestResourceStream($name)
    if (!$stream -or $stream.Length -eq 0) { throw "Missing $name" }
    try {
        $source = Join-Path "$PSScriptRoot/../work/Source" $assets[$name]
        if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $source).Hash) {
            throw "Embedded data differs from $source"
        }
    } finally { $stream.Dispose() }
}
Add-Type -AssemblyName System.Drawing
$tracker = $asm.GetType('Loot', $true)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
foreach ($case in @(
    @(1920,1080,0.75,0,0), @(2304,1440,0.9,0,80), @(1920,1440,0.75,0,240),
    @(1280,1024,0.5,0,304), @(1680,1050,0.65625,0,80), @(3440,1440,1,440,0),
    @(3840,1080,0.75,960,0), @(5120,1440,1,1280,0), @(3840,2160,1.5,0,0)
)) {
    $size = [Drawing.Size]::new($case[0], $case[1])
    $scale = $tracker.GetMethod('DisplayScale',$flags).Invoke($null,@($size))
    $left = $tracker.GetMethod('ViewLeft',$flags).Invoke($null,@($size,$scale))
    $offset = $tracker.GetMethod('ContainerOffset',$flags).Invoke($null,@($size))
    if ([Math]::Abs($scale-$case[2]) -gt 0.00001 -or $left -ne $case[3] -or $offset -ne $case[4]) {
        throw "Unexpected layout for $size"
    }
}
$parse = $asm.GetType('Loot+HudStyle', $true).GetMethod('Parse')
$legacy = $parse.Invoke($null,@('Georgia|21|20|True|Left|False|True'))
if ($legacy.counter -ne 21 -or !$legacy.frame -or !$legacy.ShowIn($false,$false)) {
    throw 'Existing HUD preferences did not migrate'
}
foreach ($mode in 0..2) {
    $encoded = "Georgia|48|40|True|Right|True|True|$mode|28|140|40|6000|False"
    $style = $parse.Invoke($null,@($encoded))
    if ($style.Encode() -ne $encoded -or !$style.ShowIn($true,$false) -or
        $style.ShowIn($false,$false) -ne ($mode -eq 0) -or
        $style.ShowIn($false,$true) -ne ($mode -ne 2)) {
        throw "Unexpected HUD settings or visibility for mode $mode"
    }
}
Write-Output "PASS $($info.ProductVersion) x64, metadata, dependencies, embedded resources, display geometry and HUD preferences"
