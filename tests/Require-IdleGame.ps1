# SPDX-License-Identifier: GPL-3.0-only
if(Get-Process -Name Hunger-Win64-Shipping,Hunger -ErrorAction SilentlyContinue){
    throw 'Benchmark deferred while HUNGER is running. Retry after closing the game.'
}
