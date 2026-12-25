# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Run in a Git checkout. Keep Check-Engineering.ps1 for the frozen RC163 audit.
param([switch]$MetadataOnly)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try {
    . "$PSScriptRoot/Candidate.ps1"
    $version=(Read-Candidate $PWD.Path).Version
    $tracked=git ls-files
    if($LASTEXITCODE){throw 'Cannot inspect tracked inputs'}
    foreach($file in 'crafting.json','skins.json','wordmark.dat','currency.dat','Tracker.csproj'){
        if("work/Source/$file" -cnotin $tracked){throw "Untracked resource $file"}
    }
    $private=$tracked | Where-Object {$_ -match '(^|/)(\.env($|\.)|\.dev\.vars|outputs/|bin/|obj/|wrangler\.(toml|jsonc?)$)|\.(dmp|pfx|mp4|mov|bgra|raw)$|(^|/)(Overlay-.+|Run-\d.+)\.txt$'}
    if($private){throw "Unexpected release inputs $private"}
    Write-Output "PASS $version metadata, resources and archive path policy"
    if(!$MetadataOnly){
        dotnet build work/Source/Tracker.csproj -c Release -warnaserror -p:EnableNETAnalyzers=true -v:q
        if($LASTEXITCODE){throw 'Release build or analyzer failure'}
        & ./tests/DomainChecks.ps1
    }
} finally {Pop-Location}
