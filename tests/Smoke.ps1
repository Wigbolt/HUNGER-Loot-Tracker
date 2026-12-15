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
    if ($ref.Name -notin @('mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Runtime.Serialization','System.Xml','System.IO.Compression')) {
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
function Test-ReleaseSelection([string]$Installed, [string[]]$Tags, [string]$Expected) {
    $entries = foreach ($tag in $Tags) {
        $zip = "LootTracker-$($tag.TrimStart('v'))-win-x64.zip"
        @{tag_name=$tag;draft=$false;assets=@(@{name=$zip;state='uploaded'})}
    }
    $data = @($entries) + @(
        @{tag_name='v9.0.0';draft=$true;assets=@(@{name='LootTracker-9.0.0-win-x64.zip';state='uploaded'})},
        @{tag_name='v8.0.0';assets=@(@{name='Source-8.0.0.zip';state='uploaded'})},
        @{tag_name='v7.0.0';assets=@(@{name='LootTracker-7.0.0-win-x64.zip';state='starter'})}
    )
    $json = ConvertTo-Json -InputObject $data -Depth 6
    $stream = [IO.MemoryStream]::new([Text.Encoding]::UTF8.GetBytes($json))
    try {
        $selected = $tracker.GetMethod('FindUpdate',$flags).Invoke($null,@($stream,$Installed))
        if ([string]$selected -ne $Expected) { throw "Unexpected update for $Installed -> $selected" }
    } finally { $stream.Dispose() }
}
Test-ReleaseSelection '1.0.0-rc.9' @('v1.0.0-rc.10','v1.0.0-rc.8','v2.0.0/elsewhere') 'v1.0.0-rc.10'
Test-ReleaseSelection '1.0.0-rc.44' @('v1.0.0','v1.0.0-rc.99') 'v1.0.0'
Test-ReleaseSelection '1.0.0' @('v1.0.0','v1.0.0-rc.99') ''
Test-ReleaseSelection '1.0.0' @('v2.0.0-rc.1','v1.0.1') 'v2.0.0-rc.1'
Write-Output "PASS $($info.ProductVersion) x64, metadata, dependencies, embedded resources, display geometry, HUD preferences and release selection"
