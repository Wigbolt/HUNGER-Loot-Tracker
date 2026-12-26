#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Read-only regression scorer for archived TraderFormats.ps1 output. No scanner or game.
[CmdletBinding(DefaultParameterSetName='Check')]
param(
    [Parameter(ParameterSetName='Check')][switch]$SelfTest,
    [Parameter(Mandatory,ParameterSetName='Score')][string]$Run,
    [Parameter(Mandatory,ParameterSetName='Score')][string]$Data,
    [Parameter(Mandatory,ParameterSetName='Score')][ValidatePattern('^[0-9a-f]{40}$')][string]$Commit,
    [Parameter(ParameterSetName='Score')][ValidateSet('before','after')][string]$Side='after'
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$rows=@(Import-Csv -LiteralPath "$PSScriptRoot/fixtures/native-regression.csv")

function Get-ExpectedFields($row) {
    $want=@{}
    if($row.Class -eq 'negative'){
        if($row.Vendor -or $row.Rank -or $row.Ask -or $row.Badge){throw "Negative has labels $($row.Id)"}
        return $want
    }
    if(!$row.Vendor -or $row.Rank -notmatch '^[1-9]\d*$' -or !$row.Ask){throw "Missing labels $($row.Id)"}
    $want.Add('Vendor',$row.Vendor)
    $want.Add('Rank',$row.Rank)
    foreach($kind in 'Ask','Badge'){
        if($kind -eq 'Badge' -and $row.Badge -eq '-'){continue}
        foreach($cell in ($row.$kind -split ' ')){
            if($cell -notmatch '^(\d+)=([1-9]\d*)$'){throw "Invalid $kind in $($row.Id)"}
            $want.Add("$kind/$($Matches[1])",$Matches[2])
        }
    }
    return $want
}

function Compare-Fields($row,$want,$got) {
    if($got -isnot [System.Collections.IDictionary]){return 'missing-frame'}
    foreach($key in $want.Keys){
        if(!$got.Contains($key)){"missing $key"}
        elseif([string]$got[$key] -cne $want[$key]){"wrong $key"}
    }
    foreach($key in $got.Keys){
        $labelled=$row.Class -eq 'negative' -or $key -like 'Ask/*' -or
            ($key -like 'Badge/*' -and $row.Badge -ne '-')
        if($labelled -and !$want.Contains($key)){"extra $key"}
    }
}

foreach($field in 'Id','SHA256','File'){
    if(@($rows.$field | Sort-Object -Unique).Count -ne $rows.Count){throw "Duplicate $field"}
}
foreach($size in '2560x1440','1680x1050','2304x1440','2560x720'){
    foreach($kind in 'positive','negative','hard'){
        if(@($rows | Where-Object {$_.Id -clike "native/$size/*" -and $_.Class -ceq $kind}).Count -ne 1){
            throw "Expected one $size $kind"
        }
    }
}
if($rows.Count -ne 12){throw 'Unexpected regression set'}
$expected=@{}
foreach($row in $rows){
    if($row.SHA256 -cnotmatch '^[A-F0-9]{64}$' -or !$row.Group -or
       $row.File -cnotmatch '^[a-zA-Z0-9/_-]+\.bmp$' -or $row.File.StartsWith('/')){
        throw "Invalid fixture $($row.Id)"
    }
    $expected.Add($row.Id,(Get-ExpectedFields $row))
}

if($PSCmdlet.ParameterSetName -eq 'Check'){
    foreach($row in $rows){
        $want=$expected[$row.Id]
        if(Compare-Fields $row $want $want){throw 'Clean fixture rejected'}
        if(!(Compare-Fields $row $want $null)){throw 'Missing frame accepted'}
        $changed=$want.Clone()
        $changed['Ask/999']='1'
        if(!(Compare-Fields $row $want $changed)){throw 'Extra field accepted'}
        foreach($key in $want.Keys){
            $changed=$want.Clone()
            $changed[$key]='!'
            if(!(Compare-Fields $row $want $changed)){throw "Wrong $key accepted"}
            $changed.Remove($key)
            if(!(Compare-Fields $row $want $changed)){throw "Missing $key accepted"}
        }
    }
    $fields=($expected.Values | ForEach-Object {$_.Count} | Measure-Object -Sum).Sum
    Write-Output "PASS 12 native regression labels, $fields fields and $($fields*2+24) synthetic mutations. Independent hold-out: 0."
    return
}

$Data=(Get-Item -LiteralPath $Data).FullName
$builds=@(Get-Content -LiteralPath "$Run/builds.txt")
if($builds -notcontains "$Side $Commit"){throw 'Wrong or missing evaluation commit'}
foreach($tag in 'before','after'){
    if(@($builds -cmatch "^$tag [0-9a-f]{40}$").Count -ne 1){throw "Missing or duplicate $tag commit"}
}
if($builds.Count -eq 2){
    Write-Warning 'Legacy archive: result and harness digests unavailable. Verify the source of the files.'
}else{
    $stamp=@($builds -clike 'inputs *')
    if($builds.Count -ne 5 -or $stamp.Count -ne 1 -or
       $stamp[0] -cnotmatch '^inputs ([A-F0-9]{64}) ([A-F0-9]{64}) ([A-F0-9]{64})$' -or
       $Matches[2] -ne (Get-FileHash -LiteralPath "$Run/cases.tsv").Hash -or
       $Matches[3] -ne (Get-FileHash -LiteralPath "$Run/hashes.txt").Hash){throw 'Incomplete or changed trader input manifest'}
    $harness=$Matches[1]
    foreach($tag in 'before','after'){
        $build=($builds -cmatch "^$tag [0-9a-f]{40}$")[0]
        if(@($builds -cmatch "^result $build $harness [A-F0-9]{64}$").Count -ne 1){throw "Unmatched $tag commit or harness"}
    }
    $result=(Get-FileHash -LiteralPath "$Run/$Side.json").Hash
    if($builds -notcontains "result $Side $Commit $harness $result"){throw 'Result does not match the selected commit'}
}
$inputs=@{}
foreach($line in Get-Content -LiteralPath "$Run/cases.tsv"){
    $id,$file=$line -split "\t",2
    $inputs.Add($id,$file)
}
$hashes=Get-Content -LiteralPath "$Run/hashes.txt"
$found=Get-Content -LiteralPath "$Run/$Side.json" -Raw | ConvertFrom-Json -AsHashtable
$errors=0
foreach($row in $rows){
    $id=$row.Id
    # Only open allowlisted derived bitmaps under Data, never a path supplied by the run.
    $path=[IO.Path]::GetFullPath((Join-Path $Data $row.File))
    if($inputs[$id] -ne $path -or $row.SHA256 -notin $hashes -or
       (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $row.SHA256){
        throw "Unverified fixture $id"
    }
    $issues=@(Compare-Fields $row $expected[$id] $found[$id])
    if($issues.Count){
        $errors++
        Write-Output "FAIL $id $($issues -join ', ')"
    }
}
if($errors){throw "$errors of 12 native regression frames failed"}
Write-Output "PASS $Commit 12 native regression frames (4 positive, 4 hard, 4 negative). Independent hold-out: 0."
