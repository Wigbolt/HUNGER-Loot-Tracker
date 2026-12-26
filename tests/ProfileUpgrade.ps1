#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Compare committed readers on identical RC191 bytes. Never launch either application.
param([string]$Candidate='HEAD')
$ErrorActionPreference='Stop'
$repo=(Get-Item "$PSScriptRoot/..").FullName
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("hb-profile-"+[guid]::NewGuid().ToString('N')))
$cache=if($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{"$HOME/.nuget/packages"}
$env:DOTNET_CLI_HOME=$stage.FullName
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1'
$env:DOTNET_PROCESSOR_COUNT='2'
function Build-Reader($name,$revision){
    & "$PSScriptRoot/Require-IdleGame.ps1"
    $commit=git -C $repo rev-parse --verify --end-of-options "$revision^{commit}"
    if($LASTEXITCODE){throw "Missing $revision"}
    Write-Host "$name $commit"
    git -C $repo archive --format=zip "--output=$stage/$name.zip" $commit work/Source
    if($LASTEXITCODE){throw 'Source archive failed'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$stage/$name.zip","$stage/$name")
    $src="$stage/$name/work/Source"
    foreach($file in Get-ChildItem "$src/*.cs"){
        $code=[IO.File]::ReadAllText($file.FullName)
        if($code -notmatch 'SpecialFolder\.(LocalApplicationData|MyPictures)'){continue}
        foreach($key in 'LocalApplicationData','MyPictures'){
            $code=$code.Replace("Environment.GetFolderPath(Environment.SpecialFolder.$key)",'AppContext.BaseDirectory')
        }
        if($code -match 'SpecialFolder\.(LocalApplicationData|MyPictures)'){throw "Unmapped path $file"}
        [IO.File]::WriteAllText($file.FullName,$code)
    }
    Copy-Item "$PSScriptRoot/upgrade/Profile.cs" $src
    dotnet build "$src/Tracker.csproj" -c Release -o "$stage/$name/bin" -p:Harness=Loot.ProfileProbe `
        "-p:RestoreSources=$cache" -p:NuGetAudit=false -p:UseSharedCompilation=false -m:1 -v:q
    if($LASTEXITCODE){throw "Build failed $name"}
}
function Test-Reader($name,$action){
    & "$PSScriptRoot/Require-IdleGame.ps1"
    Write-Host "$name $action"
    & "$stage/$name/bin/Loot.ProfileProbe.exe" $action
    if($LASTEXITCODE){throw "$name $action failed"}
}
try{
    Build-Reader old 590646f9c9761ad306d51eea37c7b94b33fea560
    Build-Reader new $Candidate
    Test-Reader old seed
    Copy-Item "$stage/old/bin/HungerLootTracker" "$stage/new/bin" -Recurse
    Test-Reader old check
    Test-Reader new check
    # Reopen the candidate's output with the original RC191 reader in a fresh directory.
    $rollback=New-Item -ItemType Directory -Path "$stage/rollback/bin"
    Get-ChildItem "$stage/old/bin" -File | Copy-Item -Destination $rollback.FullName
    Copy-Item "$stage/new/bin/HungerLootTracker" $rollback.FullName -Recurse
    Test-Reader rollback reopen
}finally{
    if($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^hb-profile-[0-9a-f]{32}$' -and !$stage.LinkType){
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
