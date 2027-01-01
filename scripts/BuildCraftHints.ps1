# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Local use with approved English Companion exports. Keep the output outside source control.
param([Parameter(Mandatory)][string]$Exports,[Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
$manifest=Get-Content (Join-Path $Exports 'manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json
function Read-CatalogExport($dataset){
    $rows=Get-Content (Join-Path $Exports "$dataset.json") -Raw -Encoding UTF8|ConvertFrom-Json
    $expected=$manifest.datasets.$dataset
    if($rows.lang -ne 'en' -or !$rows.version -or $rows.version -ne $expected.version -or
       $rows.data.Count -ne $expected.count){throw "Invalid $dataset snapshot"}
    $rows.data
}
$items=@{}
$rarity=@{}
foreach($item in Read-CatalogExport items){
    $items.Add($item.id,$item.name.Trim())
    $rarity[$item.name.Trim()]=$item.rarity
}
$lookup=@{}
$recipes=@{}
foreach($recipe in Read-CatalogExport recipes){
    $name=$items[$recipe.crafted_item_id]
    if(!$name){throw "Missing product for $($recipe.name)"}
    $parts=@{}
    foreach($part in $recipe.ingredients){
        $key=$items[$part.item_id]
        if(!$key -or $part.quantity -lt 1){throw "Invalid ingredient for $name"}
        $lookup[$key]+= @("$name ×$($part.quantity)")
        $parts.Add($key,[int]$part.quantity)
    }
    $recipes.Add($name,@{Job=$recipe.professions -join ' / '; Level=[int]$recipe.unlock_level; Parts=$parts})
}
$book=Join-Path (Split-Path -Parent ([IO.Path]::GetFullPath($Destination))) 'crafting.json'
@{Recipes=$recipes; Hints=$lookup; Rarities=$rarity} | ConvertTo-Json -Compress -Depth 6 |
    Set-Content -LiteralPath $book -Encoding UTF8
$lookup|ConvertTo-Json -Depth 4|Set-Content -LiteralPath $Destination -Encoding UTF8
$rarity|ConvertTo-Json|Set-Content -LiteralPath (Join-Path (Split-Path -Parent ([IO.Path]::GetFullPath($Destination))) 'craft-rarity.json') -Encoding UTF8
Write-Output "Indexed $($lookup.Count) ingredients"
