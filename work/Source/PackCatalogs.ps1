# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([string]$Destination)
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory($Destination)
foreach($file in 'crafting.json','skins.json','catalog.dat'){
    if(!(Test-Path $file)){continue}
    $name=[IO.Path]::GetFileNameWithoutExtension($file)
    $output=[IO.File]::Create((Join-Path $Destination "$name.br"))
    try {
        $zip=[IO.Compression.BrotliStream]::new($output,[IO.Compression.CompressionLevel]::SmallestSize)
        try { $zip.Write([IO.File]::ReadAllBytes($file)) }
        finally { $zip.Dispose() }
    } finally { $output.Dispose() }
}
