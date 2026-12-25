# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
$ErrorActionPreference='Stop'
. "$PSScriptRoot/ReplayResources.ps1"
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('loot-metrics-'+[guid]::NewGuid().ToString('N')))
$file=Join-Path $stage.FullName 'performance.csv'
try {
    # Two logical CPUs. Unequal intervals and a short final interval test weighting.
    @(
        'elapsedMs,frames,panels,processors,trackerCpuMs,trackerRam,trackerPeakRam,trackerPrivate,decoderCpuMs,decoderRam,decoderPeakRam,decoderPrivate,managedBytes,gen0,gen1,gen2'
        '0,0,0,2,0,1048576,1048576,1048576,0,2097152,2097152,3145728,0,0,0,2'
        '500,10,10,2,500,3145728,4194304,2097152,100,2097152,3145728,3145728,0,1,0,2'
        '1400,20,12,2,500,3145728,4194304,2097152,280,2097152,3145728,3145728,0,2,1,3'
        '1500,25,12,2,650,3145728,4194304,2097152,300,2097152,3145728,3145728,0,2,1,3'
    )|Set-Content -LiteralPath $file -Encoding ASCII
    $reading=Measure-ReplayResources $stage.FullName 8
    $expected=@{
        'Tracker CPU mean (%)'=21.67
        'Tracker CPU peak (%)'=50
        'Decoder CPU mean (%)'=10
        'Tracker RAM mean (MiB)'=2.7
        'Tracker RAM peak (MiB)'=4
        'Tracker private peak (MiB)'=2
        'Decoder RAM peak (MiB)'=3
        'Tracker CPU ms per frame'=26
        'Inventory or loot (CPU ms per frame)'=50
        'No panel (CPU ms per frame)'=30
        'Video interval at peak CPU'='00:00:00.0 - 00:00:01.2'
        'Managed collections (gen 2)'=1
    }
    foreach($key in $expected.Keys){
        if($reading[$key] -ne $expected[$key]){throw "Incorrect $key = $($reading[$key])"}
    }
    foreach($name in 'CPU','RAM'){
        $chart=New-ResourceChart $stage.FullName $name $reading
        if(([regex]::Matches($chart,'<polyline')).Count -ne 2){throw "Missing $name series"}
    }
    Write-Output 'PASS replay CPU normalization, memory weighting, process separation and charts'
} finally {
    if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file}
    Remove-Item -LiteralPath $stage.FullName
}
