#Requires -Version 7.2
# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Compare two offline stress runs. A difference needs review, even if it is an improvement.
[CmdletBinding(DefaultParameterSetName='Compare')]
param(
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$Reference,
    [Parameter(Mandatory,ParameterSetName='Compare')][string]$Candidate,
    [Parameter(Mandatory,ParameterSetName='Test')][switch]$SelfTest
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest

function Get-Pairs($rows,$results,[int]$expected){
    $index=[hashtable]::new([StringComparer]::Ordinal)
    foreach($p in $rows){$index.Add("$($p.Id)/$($p.Mode)",$p)}
    if($index.Count -ne $expected){throw "Expected $expected pairs, found $($index.Count)"}
    $pairs=[hashtable]::new([StringComparer]::Ordinal)
    foreach($r in $results){
        $key="$($r.Id)/$($r.Format)"
        if(!$index.ContainsKey($key)){throw "Unknown pair $key"}
        $p=$index[$key]
        if(!$p.Id -or !$p.Clip -or !$p.Start -or !$p.Mode -or !$p.Size -or $p.Kind -cnotin 'shop','negative','exit' -or
           $p.Size -cne $r.Size -or $r.Raw -isnot [array] -or $r.Raw.Count -ne 2 -or
           $r.Buy -isnot [array] -or $r.Sell -isnot [array] -or $r.Confirmed -isnot [bool] -or
           $p.Confirmed -cne [string][int]$r.Confirmed -or $p.Status -cne [string]$r.Status){
            throw "Inconsistent pair $key"
        }
        if($p.Kind -ne 'shop' -and ($r.Confirmed -or $r.Status -or $r.Buy.Count -or $r.Sell.Count -or
           $null -ne $r.Raw[1] -or ($p.Kind -eq 'negative' -and $null -ne $r.Raw[0]))){
            throw "Unexpected trader $key"
        }
        # Preserve identity even on empty frames. Never use row order or aggregate totals as identity.
        $fields=[hashtable]::new([StringComparer]::Ordinal)
        foreach($k in 'Id','Clip','Start','Mode','Size','Kind','Status','Confirmed','Pending','Miss','Saved'){
            $fields.Add($k,$p.$k)
        }
        foreach($i in 0,1){
            if($null -eq $r.Raw[$i]){continue}
            foreach($k in 'Vendor','Rank','InventorySeen'){$fields.Add("Raw/$i/$k",$r.Raw[$i].$k)}
        }
        foreach($side in 'Buy','Sell'){
            foreach($q in $r.$side){
                if(!$q.Section -or $null -eq $q.Slot){throw "Missing slot identity $key/$side"}
                foreach($k in 'Name','Copper','Badge'){
                    $fields.Add("$side/$($q.Section)/$($q.Slot)/$k",$q.$k)
                }
            }
        }
        $pairs.Add($key,$fields)
    }
    if($pairs.Count -ne $expected){throw 'Missing pair results'}
    return $pairs
}

function Compare-Pairs($before,$after){
    foreach($key in $before.Keys){
        if(!$after.ContainsKey($key)){throw "Missing pair $key"}
        $x=$before[$key]; $y=$after[$key]
        foreach($k in $x.Keys){
            if(!$y.ContainsKey($k) -or ![object]::Equals($x[$k],$y[$k])){throw "Changed $key/$k"}
        }
        if($x.Count -ne $y.Count){throw "Extra fields $key"}
    }
}

if($SelfTest){
    function New-Sample {
        $rows=@(@{Id='A';Clip='test';Start='1';Mode='real';Size='100x50';Kind='shop';Status='';Confirmed='0';Pending='1';Miss='0';Saved='0'},
            @{Id='B';Clip='test';Start='2';Mode='real';Size='100x50';Kind='negative';Status='';Confirmed='0';Pending='0';Miss='0';Saved='0'})
        $raw=@{Vendor='Demo';Rank=1;InventorySeen=$true}
        $shop=@{Id='A';Format='real';Size='100x50';Status='';Confirmed=$false;Raw=@($raw,$raw.Clone())
            Buy=@(@{Section='Stock';Slot=1;Name='Axe';Copper=10;Badge=1},@{Section='Stock';Slot=2;Name='Hat';Copper=20;Badge=1})
            Sell=@(@{Section='Items';Slot=1;Name='Boots';Copper=30;Badge=1})}
        $negative=@{Id='B';Format='real';Size='100x50';Status='';Confirmed=$false;Raw=@($null,$null);Buy=@();Sell=@()}
        return $rows,$shop,$negative
    }
    $rows,$shop,$negative=New-Sample
    $baseline=Get-Pairs $rows @($shop,$negative) 2
    [array]::Reverse($shop.Buy)
    Compare-Pairs $baseline (Get-Pairs $rows @($negative,$shop) 2)
    $mutations=[ordered]@{
        prices={$shop.Buy[0].Copper=20; $shop.Buy[1].Copper=10}
        names={$shop.Buy[0].Name='Hat'; $shop.Buy[1].Name='Axe'}
        pending={$shop.Sell[0].Copper=31}
        pendingName={$shop.Sell[0].Name='Other'}
        status={$rows[0].Status=$shop.Status='Waiting for inventory'}
        saved={$rows[0].Saved='1'}
        vendor={$shop.Raw[1].Vendor='Other'}
        identity={$rows[1].Start='3'}
        size={$rows[1].Size=$negative.Size='50x50'}
        stale={$negative.Buy=$shop.Buy}
        detection={$negative.Raw[0]=$shop.Raw[0]}
        duplicate={$shop.Buy[1].Slot=1}
    }
    foreach($test in $mutations.Keys){
        $rows,$shop,$negative=New-Sample
        & $mutations[$test]
        try {Compare-Pairs $baseline (Get-Pairs $rows @($shop,$negative) 2)}
        catch {Write-Output "PASS rejected $test ($($_.Exception.Message))"; continue}
        throw "Accepted $test"
    }
    Write-Output 'PASS synthetic trader pairs'
    return
}

function Read-Run($root){
    $rows=Import-Csv -LiteralPath (Join-Path $root 'pairs.csv')
    $results=Get-Content -LiteralPath (Join-Path $root 'results.jsonl') | ConvertFrom-Json
    # 46 original pairs and 23 scenes rendered in each of 52 formats.
    Get-Pairs $rows $results (46+23*52)
}
Compare-Pairs (Read-Run $Reference) (Read-Run $Candidate)
Write-Output 'PASS 1242 matching trader pairs'
