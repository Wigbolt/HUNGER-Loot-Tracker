# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Replay only. The real click-through HUD appears briefly during Always samples.
param([Parameter(Mandatory)][string]$Scene,[ValidateRange(60,3000)][int]$Ticks=300,
    [switch]$OverSlot)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/../tests/Require-IdleGame.ps1"
$root=(Resolve-Path "$PSScriptRoot/../work/Source").Path
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('hub-perf-'+[guid]::NewGuid().ToString('N')))
try {
    Copy-Item "$PSScriptRoot/Stage-Input.ps1","$PSScriptRoot/FixtureInput.cs","$root/PackCatalogs.ps1" $stage.FullName
    Copy-Item "$root/*.cs","$root/*.png","$root/chateau.jpg","$root/*.dat","$root/notification.wav","$root/Tracker.csproj","$root/*.json","$PSScriptRoot/HubPerf.cs" $stage.FullName
    function Replace-HubProbe($file,$from,$to){
        $path=Join-Path $stage.FullName $file
        $code=[IO.File]::ReadAllText($path)
        if(!$code.Contains($from)){throw "Replay adapter mismatch in $file for $from"}
        [IO.File]::WriteAllText($path,$code.Replace($from,$to))
    }
    # Keep the actual paint surface visible when the simulated game exceeds the physical display.
    Replace-HubProbe Loot.cs 'hud.AlignDefault(area);' 'hud.AlignDefault(Screen.PrimaryScreen.Bounds);'
    Replace-HubProbe Loot.cs 'var area=Screen.PrimaryScreen.Bounds;' 'var area=simBounds;'
    Replace-HubProbe Loot.cs '!GameFits(gameWindow,area.Size)' 'area.Size!=simBounds.Size'
    Replace-HubProbe ScanWindow.cs 'Screen.PrimaryScreen?.Bounds.Size??Size.Empty' 'simBounds.Size'
    Replace-HubProbe ScanWindow.cs 'GameFits(gameWindow,desktop)' '(gameWindow==simFocus && desktop==simBounds.Size)'
    Replace-HubProbe Loot.cs 'bool physical=PhysicalDisplayMatches(area.Size);' 'bool physical=true;'
    Replace-HubProbe Loot.cs 'bool focused=HungerFocused(gameWindow);' 'bool focused=true;'
    Replace-HubProbe Loot.cs 'PanelCursor(Cursor.Position)' 'PanelCursor(simMouse)'
    Replace-HubProbe Loot.cs 'g.CopyFromScreen(offset.X+sx+delta.X,offset.Y+sy+delta.Y,0,0,visible);' 'SimCopy(g,offset.X+sx+delta.X,offset.Y+sy+delta.Y,0,0,visible.Width,visible.Height);'
    Replace-HubProbe HubHover.cs 'Control.MouseButtons' 'simButtons'
    # All focus rechecks, including the trader and hover probes, need the same simulated window.
    $lootSource=[IO.File]::ReadAllText((Join-Path $stage.FullName 'Loot.cs'))
    $focusImport=[regex]::Match($lootSource,'\[DllImport\("user32\.dll"\)\]\s+static extern IntPtr GetForegroundWindow\(\);')
    if(!$focusImport.Success){throw 'Missing focus import in Loot.cs'}
    Replace-HubProbe Loot.cs $focusImport.Value 'static IntPtr GetForegroundWindow()=>simFocus;'
    Replace-HubProbe RaidCycle.cs 'DateTime.UtcNow' 'simTime'
    Replace-HubProbe Loot.cs 'target.CopyFromScreen(x+offset.X,y+offset.Y,local?0:x,local?0:y,new Size(width,height));' 'SimCopy(target,x+offset.X,y+offset.Y,local?0:x,local?0:y,width,height);'
    Replace-HubProbe Loot.cs 'if(modern){PresentHud(text);return;}' 'simPaints++; if(modern){PresentHud(text);return;}'
    & dotnet build "$stage/Tracker.csproj" -p:Harness=HubPerf -c Release -o "$stage/out" -v:q
    if($LASTEXITCODE){throw 'Build failed'}
    & "$stage/out/HubPerf.exe" (Resolve-Path $Scene).Path $Ticks $OverSlot.IsPresent
    if($LASTEXITCODE){throw 'Hub replay failed'}
}finally{
    if($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^hub-perf-[a-f0-9]{32}$' -and
       !((Get-Item -LiteralPath $stage.FullName).Attributes -band [IO.FileAttributes]::ReparsePoint)){
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
