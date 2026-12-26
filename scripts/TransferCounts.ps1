# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
function Test-DuplicateTransfer($row,$move,$before) {
    # Keep the exact-copy check, but also catch an inflated or uneven stack.
    # Other stacks of this item may already be present before the move.
    $pattern='(?:^|;)[^=;]+='+[regex]::Escape($move.item)+'\*(\d+)(?=;|$)'
    $units=0L; $copies=0
    foreach($match in [regex]::Matches([string]$row.items,$pattern)){
        $count=[long]$match.Groups[1].Value
        $units+=$count
        if($count -eq $move.quantity){$copies++}
    }
    if($copies -gt 1){return $true}
    if(!$before -or $units -le $move.quantity){return $false}
    $initial=0L
    foreach($match in [regex]::Matches([string]$before.items,$pattern)){$initial+=[long]$match.Groups[1].Value}
    return $units -gt $initial
}
