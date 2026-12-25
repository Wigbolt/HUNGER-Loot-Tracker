# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Local gates for the two non-product milestones. Use a clean engineering checkout.
param([string]$Reference='v1.0.0-rc.163')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try {
    git diff --exit-code --quiet $Reference -- work/Source tests .github scripts/Package.ps1
    if($LASTEXITCODE){throw 'Product, test, workflow or packaging drift'}
    $tracked=git ls-files
    if($LASTEXITCODE){throw 'Cannot list tracked files'}
    foreach($asset in 'skins.json','crafting.json','currency.dat','wordmark.dat','Tracker.csproj'){
        if("work/Source/$asset" -notin $tracked){throw "Missing resource $asset"}
    }
    foreach($p in 'tests/bin/temp.dll','scripts/audit/obj/tmp.json','tests/fixture.bgra','outputs/tmp.log','.env'){
        git check-ignore -q --no-index -- $p
        if($LASTEXITCODE){throw "Expected ignored path $p"}
    }
    foreach($p in 'work/Source/skins.json','work/Source/crafting.json','scripts/audit/Program.cs','.editorconfig'){
        git check-ignore -q --no-index -- $p
        if($LASTEXITCODE -ne 1){throw "Unexpected ignore rule $p"}
    }
    $unexpected=git ls-files --others --exclude-standard -- work/Source tests
    if($unexpected){throw "Untracked source or test files $unexpected"}
    git diff --check $Reference
    if($LASTEXITCODE){throw 'Whitespace errors'}
    dotnet build work/Source/Tracker.csproj -c Release -warnaserror -p:EnableNETAnalyzers=true -v:q
    if($LASTEXITCODE){throw 'Build or analyzer diagnostics'}
    Write-Output 'PASS engineering scope, resource paths, ignore rules and SDK build'
} finally { Pop-Location }
