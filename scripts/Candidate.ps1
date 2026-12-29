# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
function Read-Candidate([string]$Root) {
    $source=Get-Content -LiteralPath "$Root/work/Source/Loot.cs" -Raw
    function Read-Attribute([string]$name) {
        $items=[regex]::Matches($source,'(?m)^\s*\[assembly:\s*System\.Reflection\.'+$name+'\("([^"]+)"\)\]\s*$')
        if($items.Count -ne 1){throw "Missing or duplicate $name"}
        $items[0].Groups[1].Value
    }
    $version=Read-Attribute AssemblyInformationalVersion
    if($version -cnotmatch '^((?:0|[1-9]\d{0,4})\.(?:0|[1-9]\d{0,4})\.(?:0|[1-9]\d{0,4}))(?:-rc\.([1-9]\d{0,4}))?$'){
        throw 'Invalid release version'
    }
    $core=$Matches[1]
    $revision=[int]$Matches[2]
    $fileVersion="$core.$revision"
    foreach($part in $fileVersion.Split('.')){if([int]$part -gt 65534){throw 'Version component exceeds assembly range'}}
    if((Read-Attribute AssemblyVersion) -cne "$core.0"){throw 'Assembly version mismatch'}
    if((Read-Attribute AssemblyFileVersion) -cne $fileVersion){throw 'File version mismatch'}
    if((Read-Attribute AssemblyCompany) -cne 'Wigbolt'){throw 'Unexpected company'}
    $product=Read-Attribute AssemblyProduct
    if($product -cnotin 'HUNGER Loot Tracker','HUNGER Buddy'){throw 'Unexpected product'}
    $prefix=if($product -ceq 'HUNGER Buddy'){'HungerBuddy'}else{'LootTracker'}
    $base="$prefix-$version"
    foreach($path in 'work/Source/build.cmd','scripts/Overlay-test.cmd','work/Source/README.md','work/Source/RELEASE_NOTES.md'){
        $text=Get-Content -LiteralPath "$Root/$path" -Raw
        if($path.EndsWith("RELEASE_NOTES.md")){
            $text=($text -split "(?m)^## Previous releases\s*$",2)[0]
            if(($text -split '\r?\n',2)[0] -cne "# HUNGER Buddy $version"){throw 'Wrong release heading'}
        }
        if(!$text.Contains("$base.exe")){throw "Expected $base.exe in $path"}
        if($path.EndsWith('README.md') -and !$text.Contains("$base-win-x64.zip")){throw 'Wrong README archive'}
        foreach($m in [regex]::Matches($text,'(?i)(?:LootTracker|HungerBuddy)-[^\s"\\/]+?\.(?:exe|zip)\b')){
            if($m.Value -cnotin "$base.exe","$base-win-x64.zip"){throw "Stale package name in $path"}
        }
        foreach($m in [regex]::Matches($text,'(?<![\d.])\d+\.\d+\.\d+(?:-rc\.\d+)?')){
            if($m.Value -cne $version){throw "Version drift in $path"}
        }
    }
    # RC139 and later accept either package name with the same bound as Installer.PackageLimit.
    [pscustomobject]@{Version=$version;FileVersion=$fileVersion;Prefix=$prefix;Base=$base;Limit=128MB}
}
