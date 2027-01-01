# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([string]$Destination)
$ErrorActionPreference='Stop'
# Invoked from the project directory for fixture builds only.
if($Destination -notmatch '^obj[\\/](?!.*\.\.)[\w.\\/-]+[\\/]sim-(RaidChecks|Replay|Scenes|HubPerf)$'){throw 'Expected fixture output inside obj'}
$dir=[IO.Directory]::CreateDirectory((Join-Path $PWD $Destination))
foreach($file in Get-ChildItem -File -Filter '*.cs'){
    $source=[IO.File]::ReadAllText($file.FullName)
    if($Destination.EndsWith('sim-RaidChecks')){
        # Static font loading runs before the test constructor redirects positionFile.
        foreach($folder in 'LocalApplicationData','MyPictures'){
            $source=$source.Replace("Environment.GetFolderPath(Environment.SpecialFolder.$folder)",'AppContext.BaseDirectory')
        }
        if($source -match 'SpecialFolder\.(LocalApplicationData|MyPictures)'){throw "Unmapped profile path in $file"}
    }
    if($Destination.EndsWith('sim-Replay') -and $file.Name -in 'Loot.cs','BoxTransfer.cs','TitleLoot.cs','ExpeditionLoot.cs'){
        $source=$source.Replace('Environment.TickCount64','FixtureInput.Now')
        if($file.Name -eq 'Loot.cs'){
            $source=$source.Replace('target.CopyFromScreen(x+offset.X','VideoCopy(target,x+offset.X')
            $source=$source.Replace('g.CopyFromScreen(offset.X+sx','VideoCopy(g,offset.X+sx')
            if(([regex]::Matches($source,'VideoCopy\(')).Count -ne 2){throw 'Check video capture mapping'}
        }
    }
    $source=$source.Replace('Cursor.Position','FixtureInput.Position').Replace('Control.MouseButtons','FixtureInput.Buttons')
    $source=$source -creplace '\b(Control\.)?ModifierKeys\b','FixtureInput.Modifiers'
    $source=$source.Replace('GetAsyncKeyState((int)Keys.F5)<0','false')
    $source=$source.Replace('GetAsyncKeyState((int)Keys.J)<0','false')
    $source=$source.Replace('GetAsyncKeyState((int)Keys.Escape)<0','false')
    $source=$source.Replace('GetAsyncKeyState(SystemInformation.MouseButtonsSwapped?2:1)>=0','(FixtureInput.Buttons & MouseButtons.Left)==0')
    if($source -cmatch '\b(MousePosition|GetCursorPos|GetKeyState)\b|GetAsyncKeyState\((?!int key\))'){
        throw "Unmapped external input in $file"
    }
    [IO.File]::WriteAllText((Join-Path $dir.FullName $file.Name),$source)
}
