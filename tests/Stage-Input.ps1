# SPDX-License-Identifier: GPL-3.0-only
param([string]$Destination)
$ErrorActionPreference='Stop'
# Invoked from the project directory for fixture builds only.
if($Destination -notmatch '^obj[\\/](?!.*\.\.)[\w.\\/-]+[\\/]sim-(RaidChecks|Replay|Scenes|HubPerf)$'){throw 'Expected fixture output inside obj'}
$dir=[IO.Directory]::CreateDirectory((Join-Path $PWD $Destination))
foreach($file in Get-ChildItem -File -Filter '*.cs'){
    $source=[IO.File]::ReadAllText($file.FullName)
    $source=$source.Replace('Cursor.Position','FixtureInput.Position').Replace('Control.MouseButtons','FixtureInput.Buttons')
    $source=$source -creplace '\b(Control\.)?ModifierKeys\b','FixtureInput.Modifiers'
    $source=$source.Replace('GetAsyncKeyState((int)Keys.Escape)<0','false')
    if($source -cmatch '\b(MousePosition|GetCursorPos|GetKeyState)\b|GetAsyncKeyState\((?!int key\))'){
        throw "Unmapped external input in $file"
    }
    [IO.File]::WriteAllText((Join-Path $dir.FullName $file.Name),$source)
}
