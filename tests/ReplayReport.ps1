# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
param([Parameter(Mandatory)][string]$Folder,[string]$Reference,
      [ValidateRange(0,100)][double]$MaxCpuPercent=0,[ValidateRange(0,1048576)][double]$MaxRamMiB=0)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/ReplayResources.ps1"
function Get-ReplayMetrics($rows) {
    $cost=@($rows|ForEach-Object {[int]$_.micros}|Sort-Object)
    $dips=0
    for($i=1;$i -lt $rows.Count-1;$i++) {
        $p,$r,$n=$rows[$i-1],$rows[$i],$rows[$i+1]
        if([int]$r.loot -ge 0 -and [int]$r.loot -lt [int]$p.loot -and [int]$n.loot -ge [int]$p.loot -and
           ([int]$n.ms-[int]$r.ms) -lt 500){$dips++}
    }
    [ordered]@{
        'Panel frames'=$rows.Count
        'Unidentified container slots'=[int]($rows|Measure-Object unknown -Sum).Sum
        'Loading slots'=[int]($rows|Measure-Object loading -Sum).Sum
        'Unreadable stack quantities'=[int]($rows|Measure-Object stacks -Sum).Sum
        'One-sample dips recovered within 500 ms'=$dips
        'Median scan (ms)'=[math]::Round($cost[[int][math]::Ceiling($cost.Count*.50)-1]/1000,2)
        'P95 scan (ms)'=[math]::Round($cost[[int][math]::Ceiling($cost.Count*.95)-1]/1000,2)
        'P99 scan (ms)'=[math]::Round($cost[[int][math]::Ceiling($cost.Count*.99)-1]/1000,2)
    }
}
function Test-Recording($rows) {
    $checks=[ordered]@{}
    function Get-Window([int]$from,[int]$until) {
        foreach($row in $rows) {
            if([int]$row.ms -ge $until){break}
            if([int]$row.ms -ge $from){$row}
        }
    }
    $checks['00:02   Starting loadout']=@((Get-Window 2400 3400)|Where-Object {$_.loot -eq 0 -and $_.items.Contains('1=Cloth Armour Plate*5;2=Crude Ammunition*11;')}).Count -ge 3
    $eye=@(Get-Window 27300 28250)
    $checks['00:27   Loading eye without price or unknown item']=$eye.Count -ge 7 -and @($eye|Where-Object {$_.tags -or $_.loading -ne 1 -or $_.unknown -ne 0}).Count -eq 0
    $checks['00:29   Drooler Jaw (100c)']=@((Get-Window 28000 31000)|Where-Object {$_.tags.Contains('Drooler Jaw*1=100;')}).Count -ge 2
    $checks['01:09   First full check (397c)']=@((Get-Window 68000 70000)|Where-Object {$_.panel -eq 'inventory' -and $_.loot -eq 397 -and $_.coins -eq 11}).Count -ge 2
    $checks['03:03   No transient stack collapse']=@((Get-Window 183100 183700)|Where-Object {$_.loot -eq 1112}).Count -ge 3 -and @((Get-Window 183100 183700)|Where-Object {$_.loot -ne 1112}).Count -eq 0
    $checks['03:18   Journeyman Tongs (477c)']=@((Get-Window 197000 201000)|Where-Object {$_.tags.Contains('Journeyman Tongs*1=477;')}).Count -ge 2
    $checks['04:06   Bronze Key price (460c)']=@((Get-Window 245000 248000)|Where-Object {$_.tags.Contains('Bronze Key*1=460;')}).Count -ge 2
    # The clip starts with an empty sling. Both panels show an additional 920c
    # item in slot 101, separate from the starting copy in the toolbelt.
    $checks['04:19   Key in bag and sling occupied (3379c)']=@((Get-Window 259000 265000)|Where-Object {
        $_.key -eq 1 -and $_.loot -eq 3379 -and $_.items.Contains('101=Spear*1;') -and $_.items.Contains('T1=Spear*1;')
    }).Count -ge 2
    $checks['04:57   Key used and tongs added (3396c)']=@((Get-Window 296600 298000)|Where-Object {
        $_.key -eq 0 -and $_.loot -eq 3396 -and $_.items.Contains('101=Spear*1;') -and
        [regex]::Matches($_.items,'=Journeyman Tongs\*1;').Count -eq 3
    }).Count -ge 4
    $checks['05:01   Ledger Desk (301c)']=@((Get-Window 300000 303000)|Where-Object {$_.tags -eq 'Dank Tobacco*3=54;Red Ochre*2=220;Coat Toggle*1=27;'}).Count -ge 2
    $checks['06:04   Keep both leading digits']=@((Get-Window 364200 365000)|Where-Object {$_.items.Contains('9=Crude Ammunition*17;') -and $_.items.Contains('11=Iron Nails*12;')}).Count -ge 3 -and @((Get-Window 364200 365000)|Where-Object {[int]$_.loot -lt 2476}).Count -eq 0
    $checks['09:07   One gold (10066c in pouch)']=@((Get-Window 546000 549000)|Where-Object {$_.coins -eq 10066 -and $_.loot -eq 14106}).Count -ge 3
    $checks['11:14   Keep 12 Iron Nails']=@((Get-Window 674300 675000)|Where-Object {$_.loot -eq 14531}).Count -ge 3 -and @((Get-Window 674300 675000)|Where-Object {$_.loot -ne 14531}).Count -eq 0
    $end=@(Get-Window 796000 798500)
    $checks['13:17   Final inventory before report']=$end.Count -ge 8 -and @($end|Where-Object {$_.panel -ne 'inventory' -or $_.valid -ne 1 -or $_.loot -ne 14649 -or $_.coins -ne 10515 -or $_.key -ne 0}).Count -eq 0
    $checks['13:17   Swapped gear and counts']=@($end|Where-Object {$_.items.Contains('T4=Cloth Armour Plate*2;') -and $_.items.Contains('15=Iron Nails*12;') -and [regex]::Matches($_.items,'=Journeyman Tongs\*1;').Count -eq 3}).Count -ge 8
    $expectedBag='1=Brute Foot*1;2=Drooler Jaw*2;3=Tail Hair*1;4=Iron Ore*6;5=Shiny Buckle*1;6=Basic Ampoule*1;7=Journeyman Tongs*1;8=Journeyman Tongs*1;9=Journeyman Tongs*1;10=Leather Barrel Bag*1;11=Lime Slag*2;12=Madder Root*2;13=Crude Ammunition*13;14=Damaged Screws*1;15=Iron Nails*12;'
    $checks['13:17   All 15 backpack items and quantities']=@($end|Where-Object {$_.items.StartsWith($expectedBag)}).Count -ge 8
    $checks['13:29   End of recording reached']=[int]$rows[-1].ms -ge 809000
    $checks
}
function Test-GoldCoin($rows) {
    $checks=[ordered]@{}
    function Window([int]$from,[int]$until) {
        $rows|Where-Object {[int]$_.ms -ge $from -and [int]$_.ms -lt $until}
    }
    $checks['00:02   Starting bag and belt']=@((Window 1800 3500)|Where-Object {$_.loot -eq 0 -and $_.items.Contains('3=Journeyman Tongs*1;') -and $_.items.Contains('T4=Cloth Armour Plate*5;')}).Count -ge 3
    $checks['00:39   Tooling Bin (815c)']=@((Window 37800 40000)|Where-Object {$_.tags -eq 'Chipped Flint*1=20;Leather Armour Plate*2=544;Rusty Tongs*1=75;Sinew String*1=176;'}).Count -ge 3
    $checks['00:42   Plates and string (720c)']=@((Window 41000 49000)|Where-Object {$_.loot -eq 720 -and $_.items.Contains('T4=Journeyman Tongs*1;')}).Count -ge 3
    $checks['01:04   Four food container prices']=@((Window 63400 65500)|Where-Object {$_.tags -eq 'Foraging Basket*1=90;Indigo Flakes*3=177;Flour*8=24;Rye*16=48;'}).Count -ge 2
    $swap=@(Window 68900 71800)
    $checks['01:09   Keep 720c throughout the swap']=$swap.Count -ge 12 -and @($swap|Where-Object {$_.loot -ne 720}).Count -eq 0
    $checks['01:11   Plates on belt, tongs in bag']=@($swap|Where-Object {$_.items.Contains('T4=Leather Armour Plate*2;') -and $_.items.Contains('5=Journeyman Tongs*1;')}).Count -ge 3
    # Only one sample remains before the player closes the panel. Require
    # confirmation on reopening, before the next plate is consumed.
    $food=@(Window 73600 74000)
    $next=@(Window 106000 107000)
    $checks['01:13   Thin Gruel (+33c), retained at 01:46']=$food.Count -ge 1 -and $next.Count -ge 3 -and @(
        ($food+$next)|Where-Object {$_.loot -ne 753 -or !$_.items.Contains('T5=Thin Gruel*1;')}
    ).Count -eq 0
    $checks['01:50   One plate consumed (-272c)']=@((Window 109900 111500)|Where-Object {$_.loot -eq 481 -and $_.items.Contains('T4=Leather Armour Plate*1;')}).Count -ge 3
    $checks['01:51   Drooler contents (396c)']=@((Window 110500 111600)|Where-Object {$_.tags -eq 'Drooler Jaw*1=100;Cinnamon Bark*5=90;Sealed Bronze Reliquary*1=206;'}).Count -ge 2
    $checks['02:24   Tongs restored, one plate in bag']=@((Window 143900 147000)|Where-Object {$_.loot -eq 877 -and $_.items.Contains('T4=Journeyman Tongs*1;') -and $_.items.Contains('7=Leather Armour Plate*1;')}).Count -ge 3
    $end=@(Window 161700 165000)
    $checks['02:42   Gold and two forks (10022c)']=@($end|Where-Object {$_.tags -eq 'Gold Coin*1=10000;Wooden Fork*2=22;'}).Count -ge 8
    $checks['02:44   Gold still in container, no payout']=$end.Count -ge 8 -and [int]$rows[-1].ms -ge 164000 -and @($end|Where-Object {$_.loot -ne 877 -or $_.coins -ne 0}).Count -eq 0
    $checks
}
function Test-DeathRecording($rows,$path) {
    $checks=[ordered]@{}
    $result=@(Import-Csv -LiteralPath "$path/results.tsv" -Delimiter ([char]9))
    $checks['00:02   Empty starting bag']=@($rows|Where-Object {
        [int]$_.ms -lt 5000 -and $_.panel -eq 'inventory' -and $_.loot -eq 0 -and $_.items -notmatch 'Apple Pie'
    }).Count -ge 2
    $checks['00:21   Apple Pie and Flour priced separately']=@($rows|Where-Object {
        [int]$_.ms -ge 20000 -and [int]$_.ms -lt 22000 -and $_.tags -eq 'Apple Pie*1=819;Flour*1=3;' -and $_.loot -eq 0
    }).Count -ge 3
    $checks['00:22   Only the pie picked up']=@($rows|Where-Object {
        [int]$_.ms -ge 22000 -and [int]$_.ms -lt 25000 -and $_.items.StartsWith('1=Apple Pie*1;') -and $_.loot -eq 819
    }).Count -ge 3
    $box=@($rows|Where-Object {[int]$_.ms -ge 28500})
    $checks['00:29   Lockbox transfer preserves 819c']=$box.Count -ge 10 -and @($box|Where-Object {
        !$_.items.StartsWith('100=Apple Pie*1;') -or $_.loot -ne 819 -or $_.coins -ne 0
    }).Count -eq 0
    $checks['01:03   Death banner']=$result.Count -ge 760 -and @($result|Where-Object {
        [int]$_.ms -ge 60000 -and [int]$_.ms -lt 67000 -and $_.death -eq 1
    }).Count -ge 3
    $checks['01:26   Failure footer reads one minute']=@($result|Where-Object {
        [int]$_.ms -ge 85000 -and $_.failed -eq 1 -and $_.minutes -eq 1
    }).Count -ge 20 -and @($result|Where-Object {$_.minutes -notin '-1','1'}).Count -eq 0
    $checks['01:36   No early or conflicting outcome']=@($result|Where-Object {
        $_.extracted -eq 1 -or ([int]$_.ms -lt 60000 -and $_.death -eq 1) -or ([int]$_.ms -lt 84000 -and $_.failed -eq 1)
    }).Count -eq 0 -and [int]$result[-1].ms -ge 96000
    $checks
}
function Test-BagRecording($rows) {
    $checks=[ordered]@{}
    function Window([int]$from,[int]$until) {
        $rows|Where-Object {[int]$_.ms -ge $from -and [int]$_.ms -lt $until}
    }
    $checks['00:02   Empty bag and starting Silver Pocket']=@((Window 1500 3100)|Where-Object {
        $_.loot -eq 0 -and $_.items -eq 'E4=Silver Pocket*1;' -and $_.valid -eq 1
    }).Count -ge 3
    $checks['00:04   Purse and flour priced before pickup']=@((Window 4500 5300)|Where-Object {
        $_.tags -eq "Grubber's Purse*1=938;Flour*5=15;" -and $_.loot -eq 0
    }).Count -ge 3
    $checks['00:06   Purse equipped inside container (5 to 12 slots)']=@((Window 5600 7000)|Where-Object {
        $_.panel -eq 'container' -and $_.valid -eq 1 -and $_.loot -eq 938 -and $_.items.Contains("E2=Grubber's Purse*1;")
    }).Count -ge 3
    $move=@(Window 7000 15000)
    $checks['00:07   No dip or duplicate during transfer']=$move.Count -ge 30 -and @($move|Where-Object {
        $_.loot -ne 938 -or [regex]::Matches($_.items,"=Grubber's Purse\*1;").Count -ne 1
    }).Count -eq 0
    $checks['00:14   Purse in lockbox']=@((Window 14000 16000)|Where-Object {
        $_.items.Contains("100=Grubber's Purse*1;") -and $_.loot -eq 938 -and $_.coins -eq 0
    }).Count -ge 3
    $last=@(Window 39000 57000)
    $checks['00:50   Lockbox plus 12 copper before death']=$last.Count -ge 15 -and [int]$last[-1].ms -ge 50500 -and @($last|Where-Object {
        $_.loot -ne 950 -or $_.coins -ne 12 -or !$_.items.Contains("100=Grubber's Purse*1;")
    }).Count -eq 0
    $checks
}
function Read-Replay([string]$path) {
    $meta=Get-Content -LiteralPath "$path/run.json" -Raw|ConvertFrom-Json
    $rows=@(Import-Csv -LiteralPath "$path/frames.tsv" -Delimiter ([char]9))
    if(!$rows.Count){throw 'Empty replay'}
    $seen=[Collections.Generic.HashSet[string]]::new()
    foreach($row in $rows){
        if($row.ms -notmatch '^\d+$' -or !$seen.Add($row.ms) -or $row.micros -notmatch '^\d+$' -or
           $row.loot -notmatch '^-?\d+$' -or $row.valid -notin '0','1'){throw "Invalid panel row at $($row.ms)"}
    }
    # Resource counters span the entire input, including gameplay and the hub.
    $detected=$rows.Count
    $performance=Measure-ReplayResources $path $meta.Fps
    # The bag clip continues into the hub. Its verified death is at ~57 s.
    # The replay scanner has no interactive end-raid confirmation.
    if($meta.Profile -eq 'Bag transfer') {
        $rows=@($rows|Where-Object {[int]$_.ms -lt 57000})
    }
    $checks=[ordered]@{}
    $metrics=Get-ReplayMetrics $rows
    if($performance){
        $offered=$performance['Frames processed']
        $last=Import-Csv -LiteralPath "$path/performance.csv" | Select-Object -Last 1
        if($last.panels -notmatch '^\d+$' -or [int]$last.panels -ne $detected){throw 'Incomplete panel stream'}
        if($offered -lt $detected){throw 'More detected panels than input frames'}
        $metrics['Offered frames']=$offered
        $metrics['Detected panels (full input)']=$detected
        $metrics['Frames without panel']=$offered-$detected
    }
    if($meta.VideoHash -eq '2110D08D187A6390CD3623A45D4715E981851DA8A08FFA1AAED7AFD58DF97B11' -and $meta.Fps -eq 4) {
        $meta.Profile='Player loot and bag swap'
        $checks['01:57   Scrolled prices stay visible']=@($rows|Where-Object {
            [int]$_.ms -ge 117000 -and [int]$_.ms -lt 118200 -and $_.tags.Split(';').Count -ge 10
        }).Count -eq 5
        $checks['02:16   New bag capacity accepted during loot']=@($rows|Where-Object {
            [int]$_.ms -ge 136000 -and [int]$_.ms -lt 138000 -and $_.panel -eq 'container' -and
            $_.valid -eq 1 -and $_.items.Contains('18=') -and !$_.items.Contains('E2=Old Satchel')
        }).Count -ge 4
        $late=@($rows|Where-Object {[int]$_.ms -ge 218000 -and [int]$_.ms -lt 220000})
        $tab=@($rows|Where-Object {[int]$_.ms -ge 309000 -and $_.panel -eq 'inventory'})
        $checks['03:38   Filled 26th slot and swapped equipment']=$late.Count -ge 6 -and @($late|Where-Object {
            $_.valid -ne 1 -or !$_.items.Contains('26=Fresh Gunpowder*14;') -or !$_.items.Contains('T4=Leather Armour Plate*5;')
        }).Count -eq 0
        $checks['05:09   No catch-up gain on Tab']=$tab.Count -ge 4 -and $late.Count -ge 6 -and
            [int]$tab[-1].loot -gt 0 -and $tab[-1].loot -eq $late[-1].loot -and $tab[-1].coins -eq $late[-1].coins
    }
    if($meta.Profile -eq 'Duo') {
        $checks['Epic Key counts once at start']=@($rows|Where-Object {
            [int]$_.ms -lt 16000 -and $_.items.Contains('2=Epic Key (average)*1;')
        }).Count -ge 2
        $chest=@($rows|Where-Object {[int]$_.ms -ge 424000 -and [int]$_.ms -lt 432000})
        $checks['Five prices through Sinew String tooltip']=$chest.Count -eq 64 -and @($chest|Where-Object {
            $_.tags -ne 'Red Ochre*1=110;Sinew String*1=176;Silver Candleholder*1=30;Tanned Hide*1=26;Marjoram*1=31;'
        }).Count -eq 0
        $checks['Rapier credited before Tab']=@($rows|Where-Object {
            [int]$_.ms -ge 536000 -and [int]$_.ms -lt 537500 -and $_.loot -eq 8642 -and $_.items.Contains('101=Rapier*1;')
        }).Count -ge 3
        $checks['Scrolled sling hover']=@($rows|Where-Object {
            [int]$_.ms -ge 542000 -and [int]$_.ms -lt 545500 -and $_.hover -eq 'Rapier'
        }).Count -ge 24
        $end=@($rows|Where-Object {[int]$_.ms -ge 631000 -and [int]$_.ms -le 632562})
        $checks['Epic Key hover does not truncate inventory']=$end.Count -ge 8 -and @($end|Where-Object {
            [int]$_.loot -ne 11516
        }).Count -eq 0
        $checks['One key, twelve gunpowder, 544 loose copper at death']=$rows[-1].items.Contains('8=Epic Key (average)*1;') -and
            $rows[-1].items.Contains('100=Fresh Gunpowder*12;') -and $rows[-1].coins -eq 544
        $party=@(Get-Content -LiteralPath "$path/party.tsv")
        $checks['Consecutive Duo result samples']=($party -join ',') -match '\s2,\d+\s2,\d+\s2,\d+\s2,\d+\s2'
    }
    if($meta.Profile -eq 'Tooltip') {
        $pair='Sprouting Tuber*2=10;Mouldy Baguette*1=38;'
        $barrel=$pair+'Lime Slag*3=216;'
        foreach($window in @(@(65400,66800,'Lye Crumble*5=335;Fresh Gunpowder*12=24;'),
                              @(91900,94500,$barrel),@(95700,96300,$barrel),@(98500,99100,$barrel))) {
            $sample=@($rows|Where-Object {[int]$_.ms -ge $window[0] -and [int]$_.ms -lt $window[1]})
            $checks["Tooltip at $($window[0]) ms retains confirmed prices"]=$sample.Count -ge [Math]::Floor(($window[1]-$window[0])/125) -and
                @($sample|Where-Object {$_.tags -ne $window[2]}).Count -eq 0
        }
        $sweep=@($rows|Where-Object {[int]$_.ms -ge 89562 -and [int]$_.ms -le 106312})
        $checks['Oak Barrel stable throughout cursor sweep']=$sweep.Count -eq 135 -and
            @($sweep|Where-Object {$_.tags -ne $barrel}).Count -eq 0
        $checks['Lime Slag removed after looting']=@($rows|Where-Object {
            [int]$_.ms -ge 106500 -and [int]$_.ms -lt 106900 -and $_.loot -eq 594 -and $_.tags -eq $pair
        }).Count -ge 2
    }
    if($meta.Profile -eq 'Bag transfer') { $checks=Test-BagRecording $rows }
    if($meta.Profile -eq 'Death') { $checks=Test-DeathRecording $rows $path }
    if($meta.VideoHash -eq 'E1F747E0C43934ED469EB916E04A727B61B20498F904D84EC91D857FF003F9A3' -and $meta.Fps -eq 8) {
        $meta.Profile='Gold Coin'
        $checks=Test-GoldCoin $rows
    }
    if($meta.Profile -eq 'Raid 009') {
        $checks=Test-Recording $rows
        $expected=@('1=Drooler Jaw*1','2=Tail Hair*1','3=Lime Slag*2','4=Madder Root*2','5=Cloth Armour Plate*5','6=Crude Ammunition*17')
        $hover=@($rows|Where-Object hover)
        $correct=@($hover|Where-Object {$expected -contains $_.hover})
        $metrics['Hover samples with correct name and count']=$correct.Count
        $metrics['Hover samples with no reliable quantity']=@($hover|Where-Object {$_.hover.EndsWith('*-1')}).Count
        $metrics['Hover samples with wrong or missing name']=@($hover|Where-Object {$_.hover.Split('*')[0] -notin ($expected|ForEach-Object {$_.Split('*')[0]})}).Count
        $checks['02:47   Correct quantities throughout the hover sweep']=($correct.Count -eq 30)
        $checks['02:46   All six hover names identified']=($hover.Count -eq 30 -and $metrics['Hover samples with wrong or missing name'] -eq 0)
    }
    [pscustomobject]@{Meta=$meta;Metrics=$metrics;Checks=$checks;Final=[int]$rows[-1].loot;Coins=[int]$rows[-1].coins;Performance=$performance}
}
$current=Read-Replay $Folder
$baseline=$null
if($Reference) {
    $baseline=Read-Replay $Reference
    foreach($field in 'VideoHash','Decoder','Harness','Fps','Profile') {
        if(!$current.Meta.$field -or $baseline.Meta.$field -ne $current.Meta.$field){throw "Incompatible reference ($field)"}
    }
    # Compare every stable, priced label at the same sample time. Keep additions
    # and deliberate repricings reviewable without treating additions as losses.
    $currentTags=@{}
    foreach($row in (Import-Csv -LiteralPath "$Folder/frames.tsv" -Delimiter ([char]9))) {
        if($row.tags){$currentTags[$row.ms]=$row.tags.Split(';')}
    }
    $losses=@(foreach($row in (Import-Csv -LiteralPath "$Reference/frames.tsv" -Delimiter ([char]9))) {
        if(!$row.tags){continue}
        $remaining=@($currentTags[$row.ms])
        foreach($tag in $row.tags.Split(';')) {
            if(!$tag -or $tag.EndsWith('=?')){continue}
            $index=[array]::IndexOf($remaining,$tag)
            if($index -ge 0){$remaining[$index]=$null}
            else{"$($row.ms) ms   $tag"}
        }
    })
    $losses | Set-Content "$Folder/changed-labels.txt" -Encoding UTF8
}
function Encode-Text($s) { [Net.WebUtility]::HtmlEncode([string]$s) }
$before=if($baseline){Encode-Text $baseline.Meta.Version}else{'Reference'}
$after=Encode-Text $current.Meta.Version
$perf=$current.Performance
$resourceHtml=''
$over=@()
if($perf) {
    if($MaxCpuPercent -gt 0 -and $perf['Tracker CPU mean (%)'] -gt $MaxCpuPercent){$over+="Mean CPU above $MaxCpuPercent%"}
    if($MaxRamMiB -gt 0 -and $perf['Tracker RAM peak (MiB)'] -gt $MaxRamMiB){$over+="Peak RAM above $MaxRamMiB MiB"}
    $warning=if($over.Count){'<p class="Fail">'+($over -join ' · ')+'</p>'}
    $perfRows=foreach($name in $perf.Keys) {
        $old=if($baseline.Performance){$baseline.Performance[$name]}else{'—'}
        "<tr><td>$name</td><td>$old</td><td>$($perf[$name])</td></tr>"
    }
    $resourceHtml=@"
<h2>Process performance</h2>$warning
<strong>Tracker replay</strong> &nbsp; $($perf['Tracker CPU mean (%)'])% mean CPU · $($perf['Tracker CPU peak (%)'])% peak CPU · $($perf['Tracker RAM mean (MiB)']) MiB mean RAM · $($perf['Tracker RAM peak (MiB)']) MiB peak RAM
<p style="color:#7ebdd4">FFmpeg decoder &nbsp; $($perf['Decoder CPU mean (%)'])% mean CPU · $($perf['Decoder CPU peak (%)'])% peak CPU · $($perf['Decoder RAM mean (MiB)']) MiB mean RAM · $($perf['Decoder RAM peak (MiB)']) MiB peak RAM</p>
$(New-ResourceChart $Folder CPU $perf)
$(New-ResourceChart $Folder RAM $perf)
<details><summary>Full counters and comparison</summary>
<table><tr><th>Counter</th><th>$before</th><th>$after</th></tr>$perfRows</table></details>
<p>CPU uses all logical processors as 100%. Peaks use half-second intervals. RAM is the working set, including shared pages. Private bytes measure committed memory. The tracker process includes frame transfer, analysis and test logging. This offline replay runs as fast as possible without the game or desktop capture. <a href="performance.csv">Raw samples</a></p>
"@
    Write-Host "Tracker CPU $($perf['Tracker CPU mean (%)'])% mean, RAM $($perf['Tracker RAM peak (MiB)']) MiB peak"
} elseif($MaxCpuPercent -or $MaxRamMiB){throw 'Resource limits require a measured run.'}
$metricRows=foreach($name in $current.Metrics.Keys) {
    $old=if($baseline){$baseline.Metrics[$name]}else{'—'}
    "<tr><td>$name</td><td>$old</td><td>$($current.Metrics[$name])</td></tr>"
}
$failed=0
$testRows=foreach($name in ($current.Checks.Keys|Sort-Object)) {
    $old=if(!$baseline){'—'}elseif($baseline.Checks[$name]){'Pass'}else{'Fail'}
    $value=if($current.Checks[$name]){'Pass'}else{$failed++;'Fail'}
    "<tr><td>$name</td><td class='$old'>$old</td><td class='$value'>$value</td></tr>"
}
$total=$current.Checks.Count
$result=if(!$total){'No verified checkpoints'}else{"$($total-$failed) / $total checks passed"}
$comparison=if(!$baseline){'No reference selected.'}elseif($losses.Count){
    "<a class='Fail' href='changed-labels.txt'>$($losses.Count) previous price readings missing or changed</a>"
}else{'All previously priced labels retained at matching timestamps.'}
$title=Encode-Text $current.Meta.Profile
$loot=$current.Final
$amount=if($loot -lt 0){'Pending'}else{"$([math]::Floor($loot/10000))g $([math]::Floor(($loot%10000)/100))s $($loot%100)c"}
$series=@(Import-Csv -LiteralPath "$Folder/frames.tsv" -Delimiter ([char]9) | Where-Object {[long]$_.loot -ge 0})
$clipNote=''
if($current.Meta.Profile -eq 'Player loot and bag swap') {
    $clipNote='<p>This recording begins mid-raid. Values are relative to the first readable inventory in the clip. Compare the last loot panel with the full inventory at extraction. The original live report uses an earlier starting inventory.</p>'
}
if($current.Meta.Profile -eq 'Bag transfer') {
    $series=@($series|Where-Object {[int]$_.ms -lt 57000})
    $clipNote='<p>The clip starts after the baseline. The matching log provides five empty slots, one equipped Silver Pocket and zero coins. Loot, coins and the chart end at the last panel before death (00:57). Raw frames and performance data include the later Château visit.</p>'
}
$peak=[math]::Max(1.0,[double](($series|Measure-Object loot -Maximum).Maximum))
$duration=[math]::Max(1.0,[double]$series[-1].ms)
$points=foreach($frame in $series) {
    $x=[int](900*[double]$frame.ms/$duration)
    $y=132-[int](124*[double]$frame.loot/$peak)
    "$x,$y"
}
$path=$points -join ' '
$minutes=[TimeSpan]::FromMilliseconds($duration).ToString('hh\:mm\:ss')
$html=@"
<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>HUNGER · $title replay</title>
<style>
body{background:#121210;color:#eee9db;font:16px/1.5 system-ui;margin:0 auto;padding:36px 5%;max-width:920px}
header{color:#ddb978;letter-spacing:3px;font-size:13px;border-bottom:1px solid #53442e;padding-bottom:15px}
h1,h2{font:normal 2.4em Georgia;margin:25px 0 8px}h2{font-size:1.55em}strong{color:#efd195}
table{width:100%;border-collapse:collapse;font-variant-numeric:tabular-nums}td,th{padding:9px 5px;text-align:right;border-bottom:1px solid #383530}
td:first-child,th:first-child{text-align:left;width:60%}th{color:#daba7b}tr:hover{background:#25241f}
p,small{color:#beb9ac}.Fail{color:#ff9985}.Pass{color:#95d4af}a{color:#ebc986}
</style><header>HUNGER &nbsp; / &nbsp; LOOT TRACKER &nbsp; · &nbsp; OFFLINE REPLAY</header>
<h1>$title &nbsp; $amount</h1><strong>$result</strong> &nbsp; · &nbsp; $($current.Meta.Fps) samples/s &nbsp; · &nbsp; $($current.Coins)c in coins
$clipNote
<svg viewBox="0 0 900 166" role="img" aria-label="Loot value over time in the current replay" style="display:block;width:100%;margin-top:24px">
<path d="M0 8H900 M0 70H900 M0 132H900" stroke="#484034" stroke-dasharray="4 5"/>
<polyline points="$path" stroke="#dbb96c" stroke-width="2.5" fill="none" stroke-linejoin="round"/>
<g fill="#c7bcaa" font-size="13"><text y="156">00:00:00</text><text x="450" y="156" text-anchor="middle">Current loot · sampled panels</text><text x="900" y="156" text-anchor="end">$minutes</text></g></svg>
$resourceHtml
<h2>Recognition and timing</h2><p>$comparison</p><table><tr><th>Observation</th><th>$before</th><th>$after</th></tr>
$metricRows</table>
<p>Slot counts include repeated observations. Hover estimates use recorded cursor positions, not visible popup timings. Scan times exclude capture, decoding and drawing the overlay. They do not measure game FPS.</p>
<h2>Checkpoints</h2><table><tr><th>Source time</th><th>$before</th><th>$after</th></tr>
$testRows</table><p><a href="frames.tsv">Frame readings</a> · <a href="summary.json">JSON summary</a></p></html>
"@
$html | Set-Content "$Folder/report.html" -Encoding UTF8
$current | ConvertTo-Json -Depth 6 | Set-Content "$Folder/summary.json" -Encoding UTF8
Write-Host "$result  /  $amount  /  $Folder/report.html"
if($failed){throw "Failed checkpoints: $(($current.Checks.Keys|Where-Object {!$current.Checks[$_]}) -join ', ')"}
if($baseline -and $losses.Count){throw "Review $($losses.Count) changed price readings in $Folder/changed-labels.txt"}
if($over.Count){throw ($over -join ', ')}
