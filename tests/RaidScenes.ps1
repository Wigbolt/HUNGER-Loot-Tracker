# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([Parameter(Mandatory)][string]$Fixtures,[string]$Source="$PSScriptRoot/../work/Source")
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Fixtures).Path
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('scene-check-'+[guid]::NewGuid().ToString('N')))
try {
    Copy-Item "$PSScriptRoot/Stage-Input.ps1","$PSScriptRoot/FixtureInput.cs" $stage.FullName
    Copy-Item "$Source/PackCatalogs.ps1","$Source/crafting.json","$Source/skins.json" $stage.FullName
    Copy-Item "$Source/*.cs","$Source/*.png","$Source/chateau.jpg","$Source/*.dat","$Source/notification.wav","$Source/Tracker.csproj","$PSScriptRoot/RaidScenes.cs" $stage.FullName
    # Substitute only external I/O, the foreground handle and clock in an isolated build.
    function Replace-SceneCall($name,$old,$new){
        $path=Join-Path $stage.FullName $name
        $code=[IO.File]::ReadAllText($path)
        if(!$code.Contains($old)){throw "Scene test adapter out of date in $name"}
        [IO.File]::WriteAllText($path,$code.Replace($old,$new))
    }
    Replace-SceneCall Loot.cs 'g.CopyFromScreen(offset.X+sx+delta.X,offset.Y+sy+delta.Y,0,0,visible);' 'SceneCopy(g,offset.X+sx+delta.X,offset.Y+sy+delta.Y,0,0,visible);'
    Replace-SceneCall Loot.cs 'target.CopyFromScreen(x+offset.X,y+offset.Y,local?0:x,local?0:y,new Size(width,height));' 'SceneCopy(target,x+offset.X,y+offset.Y,local?0:x,local?0:y,new Size(width,height));'
    foreach($file in 'AutoReport.cs','RaidCycle.cs','RaidTime.cs','ReportDetails.cs'){
        Replace-SceneCall $file 'GetForegroundWindow()' 'sceneFocus'
        Replace-SceneCall $file 'DateTime.UtcNow' 'sceneTime'
    }
    Replace-SceneCall AutoReport.cs 'ShowRaidOverlay(gameWindow,outcome);' 'SceneResult(outcome);'
    Replace-SceneCall RaidCycle.cs 'ShowRaidOverlay(gameWindow);' 'manualPrompts++;'
    Replace-SceneCall RaidCycle.cs 'ResetRun();' 'sceneStarts++;'
    Replace-SceneCall RaidCycle.cs 'CheckBanner();' '/* tested separately via BackgroundScene */'
    & dotnet build "$($stage.FullName)/Tracker.csproj" -p:Harness=Scenes -c Release -o "$($stage.FullName)/out" -v:q
    if($LASTEXITCODE){throw 'Scene test build failed'}
    & "$($stage.FullName)/out/Scenes.exe" $root
    if($LASTEXITCODE){throw 'Scene checks failed or required fixtures are missing'}
} finally {
    if($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^scene-check-[a-f0-9]{32}$' -and
       !(($stage.Attributes -band [IO.FileAttributes]::ReparsePoint))){
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
