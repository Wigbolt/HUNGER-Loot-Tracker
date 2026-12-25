# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
if(Get-Process -Name Hunger-Win64-Shipping,Hunger -ErrorAction SilentlyContinue){
    throw 'Benchmark deferred while HUNGER is running. Retry after closing the game.'
}
