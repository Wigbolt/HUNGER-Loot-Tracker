# SPDX-License-Identifier: GPL-3.0-only
# Run in a Git checkout. Keep Check-Engineering.ps1 for the frozen RC163 audit.
param([switch]$MetadataOnly)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try {
    $source=Get-Content work/Source/Loot.cs -Raw
    if($source -cnotmatch 'AssemblyInformationalVersion\("(\d+\.\d+\.\d+)-rc\.(\d+)"\)'){throw 'Missing RC version'}
    $version=$Matches[1]+'-rc.'+$Matches[2]
    $fileVersion=$Matches[1]+'.'+$Matches[2]
    if(!$source.Contains('AssemblyFileVersion("'+$fileVersion+'")')){throw 'File version mismatch'}
    $prefix=if($source.Contains('AssemblyProduct("HUNGER Buddy")')){'HungerBuddy'}else{'LootTracker'}
    $exe="$prefix-$version.exe"
    foreach($path in 'work/Source/build.cmd','scripts/Overlay-test.cmd','work/Source/README.md','work/Source/RELEASE_NOTES.md'){
        $text=Get-Content -LiteralPath $path -Raw
        if($path.EndsWith("RELEASE_NOTES.md")){$text=($text -split "(?m)^## Previous releases",2)[0]}
        if(!$text.Contains($exe)){throw "Expected $exe in $path"}
        foreach($m in [regex]::Matches($text,'(?:LootTracker|HungerBuddy)-[\d.]+-rc\.\d+\.exe')){
            if($m.Value -cne $exe){throw "Stale executable name in $path"}
        }
    }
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
