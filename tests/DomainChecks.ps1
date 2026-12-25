# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
# Compile only the domain files, without WinForms, capture or test input adapters.
$ErrorActionPreference='Stop'
$stage=New-Item -ItemType Directory (Join-Path $env:TEMP ('hb-domain-'+[guid]::NewGuid().ToString('N')))
try{
    Copy-Item "$PSScriptRoot/ResolutionChecks.cs" $stage.FullName
    foreach($name in 'MarketRules','QuantityRules','InventoryValuation','CraftingRules','ReportCalculations','DisplayGeometry','RaidEntry','OverlayPolicy'){
        Copy-Item "$PSScriptRoot/../work/Source/$name.cs" $stage.FullName
    }
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>' | Set-Content "$stage/Domain.csproj"
    @'
using System;
foreach(var (w,h) in ResolutionChecks.All){
    var size=new System.Drawing.Size(w,h);
    var s=Math.Min(w/2560f,h/1440f);
    if(DisplayScale(size)!=s || ViewLeft(size,s)!=(w-(int)Math.Round(2560*s))/2 ||
       ContainerOffset(size)!=(int)Math.Round((h/s-1440)/2))throw new Exception("View "+size);
    for(int x=0;x<2400;x+=17){
        int step=s==1?1:s==.9f?10:4;
        int Edge(int n)=>(int)Math.Round(n*s);
        var r=PhysicalBounds(new(x,127,36,25),s,new(9,3));
        if(r.Left!=9+Edge(x/step*step) || r.Right!=9+Edge((x+35+step)/step*step) ||
           r.Top!=3+Edge(127/step*step) || r.Bottom!=3+Edge((151+step)/step*step))
            throw new Exception("Pixel phase "+size);
    }
}
for(int mode=0;mode<4;mode++)for(int mask=0;mask<256;mask++){
    bool Bit(int n)=>(mask & (1<<n))!=0;
    var panel=new PanelState(Bit(0),Bit(1));
    bool show=mode==0 || Bit(0) || (mode!=2 && Bit(1)) || mode==3 && (!Bit(4) || Bit(6));
    if(OverlayPolicy.Visible(panel,mode,Bit(2),Bit(3),Bit(4),Bit(5),Bit(6))!=
        (Bit(2)?Bit(3)&&show:!Bit(4)||Bit(5)) ||
       panel.SupportsTrade(Bit(7))!=(Bit(0)||Bit(1)||Bit(7)) ||
       OverlayPolicy.Actions(Bit(0),Bit(1),Bit(2),Bit(3),Bit(4),Bit(5),Bit(6))!=
        (Bit(0)&&!Bit(1)&&Bit(2)&&Bit(3)&&Bit(4)&&(Bit(5)||Bit(6))))
        throw new Exception("Panel visibility "+mask);
}
var now=DateTime.UnixEpoch;
var cycle=new RaidCycle();
if(cycle.Next(now,false)!=EntrySignal.Queue || cycle.Observe(EntrySignal.Queue,true,now) ||
   cycle.Observe(EntrySignal.Queue,true,now.AddMilliseconds(120)) || !cycle.Searching)
    throw new Exception("Queue confirmation");
cycle.Found(now);
var returns=new ReturnEvidence();
if(cycle.Phase!=EntryPhase.Found || cycle.Observe(EntrySignal.Spawn,true,now,Farm) ||
   cycle.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(89),Farm) ||
   !cycle.Observe(EntrySignal.Spawn,true,now.AddMilliseconds(90),Farm) ||
   returns.Returning(true,now) || !returns.Returning(true,now.AddSeconds(1)))
    throw new Exception("Entry timing");
returns.ClearReturn();
if(returns.Returning(true,now.AddSeconds(1.1)))throw new Exception("Stale return");
var bid=new Bid("A",20,1,now.AddMinutes(1),now);
var history=new ReportCalculations.History();
history.Add(true,2,false,60);
history.Add(true,3,true,60);
if(!MarketRules.Fresh(bid,now) || QuantityRules.CheckedCount(3,4)!=-1 ||
   InventoryValuation.Copper(9999,10000000)!=99990000000L ||
   CraftingRules.Estimate(new(){{"A",2}},5,30,_=>7).Difference!=80 ||
   history.Average!=3 || history.PerMinute!=2 || ReportCalculations.DashboardAverage(5,2)!=2)
    throw new Exception("Domain check failed");
Console.WriteLine("PASS domain calculations, geometry, raid entry and 1024 panel states on net10.0");
'@ | Set-Content "$stage/Program.cs"
    dotnet run --project "$stage/Domain.csproj" -c Release
    if($LASTEXITCODE){throw 'Standalone domain checks failed'}
}finally{
    if($stage.Parent.FullName -eq (Resolve-Path $env:TEMP).Path -and $stage.Name -match '^hb-domain-[a-f0-9]{32}$' -and !$stage.LinkType){
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
