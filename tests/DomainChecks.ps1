# SPDX-License-Identifier: GPL-3.0-only
# Compile only the domain files, without WinForms, capture or test input adapters.
$ErrorActionPreference='Stop'
$stage=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-domain-'+[guid]::NewGuid().ToString('N')))
try{
    foreach($name in 'MarketRules','QuantityRules','InventoryValuation','CraftingRules','ReportCalculations'){
        Copy-Item "$PSScriptRoot/../work/Source/$name.cs" $stage.FullName
    }
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>' | Set-Content "$stage/Domain.csproj"
    @'
using System;
var now=DateTimeOffset.UnixEpoch;
var bid=new Bid("A",20,1,now.AddMinutes(1),now);
var history=new ReportCalculations.History();
history.Add(true,2,false,60);
history.Add(true,3,true,60);
if(!MarketRules.Fresh(bid,now) || QuantityRules.CheckedCount(3,4)!=-1 ||
   InventoryValuation.Copper(9999,10000000)!=99990000000L ||
   CraftingRules.Estimate(new(){{"A",2}},5,30,_=>7).Difference!=80 ||
   history.Average!=3 || history.PerMinute!=2 || ReportCalculations.DashboardAverage(5,2)!=2)
    throw new Exception("Domain check failed");
Console.WriteLine("PASS five independent domain components on net10.0");
'@ | Set-Content "$stage/Program.cs"
    dotnet run --project "$stage/Domain.csproj" -c Release
    if($LASTEXITCODE){throw 'Standalone domain checks failed'}
}finally{
    if($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^hb-domain-[a-f0-9]{32}$' -and !$stage.LinkType){
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
