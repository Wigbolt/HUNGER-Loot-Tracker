# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([ValidateRange(0,3)][int]$Stage=3)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
$temp=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-moves-'+[guid]::NewGuid().ToString('N')))
try {
    $base='1bf3bfdb85ef8d5390a1b2f94b135337272cb5a6'
    git archive -o "$temp/base.zip" $base work/Source
    if($LASTEXITCODE){throw 'Fetch the RC163 history first'}
    Expand-Archive "$temp/base.zip" "$temp/base"
    git diff --quiet $base -- work/Source tests .github scripts/Package.ps1 ':!work/Source/*.cs' ':!tests/PriceReplay.ps1'
    if($LASTEXITCODE){throw 'Unexpected project, resource or test change'}
    dotnet build work/Source/Tracker.csproj -c Release -warnaserror -v:q
    if($LASTEXITCODE){throw 'Release build failed'}
    dotnet msbuild work/Source/Tracker.csproj -nologo -t:ResolveReferences -p:Configuration=Release -getItem:ReferencePath > "$temp/refs.json"
    if($LASTEXITCODE){throw 'Reference resolution failed'}
    dotnet run --project scripts/audit/Audit.csproj -c Release -- "$temp/refs.json" "$temp/index" "$temp/base" $Stage
    if($LASTEXITCODE){throw 'Move verification failed'}
}finally{
    Pop-Location
    if($temp.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $temp.Name -match '^hb-moves-[0-9a-f]{32}$' -and !$temp.LinkType){
        Remove-Item -LiteralPath $temp.FullName -Recurse -Force
    }
}
