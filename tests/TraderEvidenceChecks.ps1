#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Exercise the scorer with tiny synthetic files. Never read a player recording or launch a scanner.
$ErrorActionPreference='Stop'
# Expand Windows 8.3 aliases before recording paths in cases.tsv, just as the scorer does.
$tempRoot=[IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($env:TEMP))
$root=New-Item -ItemType Directory "$tempRoot/hb-evidence-$([guid]::NewGuid().ToString('N'))"
try {
    Copy-Item "$PSScriptRoot/FixtureManifest.ps1" $root
    New-Item -ItemType Directory "$root/fixtures" | Out-Null
    $fields=@{}
    $rows=foreach($size in '2560x1440','1680x1050','2304x1440','2560x720'){
        foreach($kind in 'positive','negative','hard'){
            $id="native/$size/$kind"
            $file="$size-$kind.bmp"
            $id | Set-Content "$root/$file"
            $hit=$kind -ne 'negative'
            $fields[$id]=if($hit){@{Vendor='A';Rank='1';'Ask/0'='7'}}else{@{}}
            [pscustomobject]@{Id=$id;Class=$kind;Group='test';File=$file;SHA256=(Get-FileHash "$root/$file").Hash
                Vendor=if($hit){'A'};Rank=if($hit){1};Ask=if($hit){'0=7'};Badge=if($hit){'-'}}
        }
    }
    $rows | Export-Csv "$root/fixtures/native-regression.csv"
    $rows | ForEach-Object {"$($_.Id)`t$(Join-Path $root $_.File)"} | Set-Content "$root/cases.tsv"
    $rows.SHA256 | Set-Content "$root/hashes.txt"
    $before='1'*40; $after='2'*40
    $fields | ConvertTo-Json | Set-Content "$root/after.json"
    $fields[$rows[0].Id]['Timer']='9'
    $fields | ConvertTo-Json | Set-Content "$root/before.json"
    $builds=@("before $before","after $after")
    $builds | Set-Content "$root/builds.txt"
    function Score([string]$side='after',[string]$commit=$after){
        & "$root/FixtureManifest.ps1" -Run $root -Data $root -Commit $commit -Side $side | Out-Null
    }
    $failures=[Collections.Generic.List[string]]::new()
    function Reject([string]$reason,[string]$commit=$after){
        try { Score after $commit } catch { Write-Output "PASS rejected $reason"; return }
        $failures.Add($reason)
        Write-Output "FAIL accepted $reason"
    }
    Score
    Score before $before
    Reject 'incorrect selected commit' $before
    'broken' | Set-Content "$root/hashes.txt"
    Reject 'broken fixture digest'
    $rows.SHA256 | Set-Content "$root/hashes.txt"
    $first=Join-Path $root $rows[0].File
    Remove-Item -LiteralPath $first
    Reject 'missing selected fixture'
    $rows[0].Id | Set-Content $first
    $proof=@("inputs $('A'*64) $((Get-FileHash "$root/cases.tsv").Hash) $((Get-FileHash "$root/hashes.txt").Hash)",
        "result before $before $('A'*64) $((Get-FileHash "$root/before.json").Hash)",
        "result after $after $('A'*64) $((Get-FileHash "$root/after.json").Hash)")
    $builds+$proof | Set-Content "$root/builds.txt"
    Score
    Score before $before
    $original=Get-Content "$root/after.json" -Raw
    Copy-Item "$root/before.json" "$root/after.json" -Force
    Reject 'substituted output'
    $original | Set-Content "$root/after.json" -NoNewline
    @("before $after","after $before")+$proof | Set-Content "$root/builds.txt"
    Reject 'swapped commit assignments' $before
    $builds+$proof[0..1] | Set-Content "$root/builds.txt"
    Reject 'absent result digest'
    $builds+$proof[0]+$proof[1].Replace('A'*64,'B'*64)+$proof[2] | Set-Content "$root/builds.txt"
    Reject 'different reference harness'
    $builds+$proof | Set-Content "$root/builds.txt"
    $rows.SHA256[11..0] | Set-Content "$root/hashes.txt"
    Reject 'reordered digest list'
    $rows.SHA256 | Set-Content "$root/hashes.txt"
    Score
    if($failures.Count){throw "Incorrectly accepted: $($failures -join ', ')"}
    'PASS synthetic archive checks'
} finally {
    if($root.Parent.FullName -eq $tempRoot -and $root.Name -match '^hb-evidence-[0-9a-f]{32}$' -and !$root.LinkType){
        Remove-Item -LiteralPath $root.FullName -Recurse -Force
    }
}
