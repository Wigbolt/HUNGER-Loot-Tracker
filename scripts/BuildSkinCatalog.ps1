# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Build the local, offline snapshot from an English Companion export and four icon files.
param([Parameter(Mandatory)][string]$Exports,[Parameter(Mandatory)][string]$Icons,
      [Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
$source=Get-Content (Join-Path $Exports 'items.json') -Raw -Encoding UTF8|ConvertFrom-Json
$manifest=Get-Content (Join-Path $Exports 'manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($source.lang -ne 'en' -or !$source.version -or $source.version -ne $manifest.datasets.items.version -or
   $source.data.Count -ne $manifest.datasets.items.count){throw 'Invalid English item snapshot'}
$skins=@($source.data|Where-Object {$_.category -eq 'schema' -and $_.id -like 'ID_Rec_C_*' -and
    $_.description -like '*Appearance menu*'})
if(!$skins.Count -or ($skins.name|Sort-Object -Unique).Count -ne $skins.Count){throw 'Missing or duplicate skins'}
$groups=foreach($group in ($skins|Group-Object rarity|Sort-Object Name)){
    if($group.Name -notin 'uncommon','rare','epic','legendary'){throw "Missing art for $($group.Name)"}
    $name=(Get-Culture).TextInfo.ToTitleCase($group.Name)
    $path=(Resolve-Path (Join-Path $Icons "$name.png")).Path
    $rows=foreach($item in ($group.Group|Sort-Object id)){
        if($item.stack_size -ne 1 -or $item.value_sell -le 0 -or !$item.name){throw "Invalid skin $($item.id)"}
        [ordered]@{Id=$item.id;Name=$item.name.Trim();Price=[int]$item.value_sell}
    }
    [ordered]@{Rarity=$group.Name;Icon=[Convert]::ToBase64String([IO.File]::ReadAllBytes($path));Items=@($rows)}
}
$json=[ordered]@{Version=$source.version;Groups=@($groups)}|ConvertTo-Json -Compress -Depth 6
[IO.File]::WriteAllText($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination),$json)
Write-Output "Exported $($skins.Count) skins in $($groups.Count) groups"
