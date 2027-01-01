# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
function Measure-ReplayResources([string]$Path,[int]$Fps=0) {
    $file=Join-Path $Path 'performance.csv'
    if(!(Test-Path -LiteralPath $file)){return}
    $samples=@(Import-Csv -LiteralPath $file)
    $last=$samples[-1]
    $elapsed=[double]$last.elapsedMs
    $cores=[int]$last.processors
    if($samples.Count -lt 2 -or $elapsed -le 0 -or $cores -lt 1 -or [int]$last.frames -lt 1){
        throw 'Incomplete performance data'
    }
    $result=[ordered]@{
        'Elapsed (s)'=[math]::Round($elapsed/1000,2)
        'Logical processors'=$cores
        'Frames processed'=[int]$last.frames
        'Frames per wall second'=[math]::Round(1000*[int]$last.frames/$elapsed,2)
        'Tracker CPU ms per frame'=[math]::Round([double]$last.trackerCpuMs/[int]$last.frames,3)
        'Managed collections (gen 2)'=[int]$last.gen2-[int]$samples[0].gen2
    }
    # Don't assign a mixed interval to either group: ffmpeg can deliver many
    # gameplay frames and one inventory frame in the same sampling period.
    $prior=$samples[0]
    $frames=@(0,0)
    $cpuTime=@(0.0,0.0)
    foreach($sample in $samples){
        $count=[int]$sample.frames-[int]$prior.frames
        $panels=[int]$sample.panels-[int]$prior.panels
        if($count -lt 0 -or $panels -lt 0 -or $panels -gt $count){throw 'Invalid frame counts'}
        if($count -gt 0 -and ($panels -eq 0 -or $panels -eq $count)){
            $index=[int]($panels -gt 0)
            $frames[$index]+=$count
            $cpuTime[$index]+=[double]$sample.trackerCpuMs-[double]$prior.trackerCpuMs
        }
        $prior=$sample
    }
    foreach($index in 0,1){
        $kind=@('No panel','Inventory or loot')[$index]
        $result["$kind (frames in unmixed intervals)"]=$frames[$index]
        if($frames[$index]){$result["$kind (CPU ms per frame)"]=[math]::Round($cpuTime[$index]/$frames[$index],3)}
    }
    foreach($name in 'Tracker','Decoder') {
        $cpu=$name+'CpuMs'
        $ram=$name+'Ram'
        $private=$name+'Private'
        $peak=$name+'PeakRam'
        $area=0.0
        $maxLoad=-1
        $peakRange=''
        $prev=$samples[0]
        $intervals=@(foreach($row in $samples) {
            $dt=[double]$row.elapsedMs-[double]$prev.elapsedMs
            $work=[double]$row.$cpu-[double]$prev.$cpu
            if($dt -lt 0 -or $work -lt 0 -or [int]$row.processors -ne $cores){throw 'Invalid counter sequence'}
            $area+=$dt*([double]$row.$ram+[double]$prev.$ram)/2
            # Ignore a short trailing interval for peaks, keep its CPU time in the mean.
            if($dt -ge 250){
                $load=100*$work/($dt*$cores)
                if($load -gt $maxLoad -and $Fps -gt 0){
                    $maxLoad=$load
                    $begin=[timespan]::FromSeconds([int]$prev.frames/$Fps)
                    $end=[timespan]::FromSeconds([int]$row.frames/$Fps)
                    $peakRange=$begin.ToString('hh\:mm\:ss\.f')+' - '+$end.ToString('hh\:mm\:ss\.f')
                }
                $load
            }
            $prev=$row
        })
        $span=$elapsed-[double]$samples[0].elapsedMs
        if($span -le 0){throw 'No elapsed time between resource samples'}
        $result["$name CPU seconds"]=[math]::Round([double]$last.$cpu/1000,2)
        $result["$name CPU mean (%)"]=[math]::Round(100*[double]$last.$cpu/($elapsed*$cores),2)
        $result["$name CPU peak (%)"]=if($intervals.Count){[math]::Round(($intervals|Measure-Object -Maximum).Maximum,2)}else{$null}
        if($name -eq 'Tracker' -and $peakRange){$result['Video interval at peak CPU']=$peakRange}
        $result["$name RAM mean (MiB)"]=[math]::Round($area/$span/1MB,1)
        $result["$name RAM peak (MiB)"]=[math]::Round(($samples|Measure-Object $peak -Maximum).Maximum/1MB,1)
        $result["$name private peak (MiB)"]=[math]::Round(($samples|Measure-Object $private -Maximum).Maximum/1MB,1)
    }
    $result
}

function New-ResourceChart([string]$Path,[string]$Metric,$Performance) {
    $samples=@(Import-Csv -LiteralPath "$Path/performance.csv")
    $last=$samples[-1]
    $clock=[double]$last.elapsedMs
    $limit=if($Metric -eq 'CPU'){
        $cpuMax=[math]::Max([double]$Performance['Tracker CPU peak (%)'],[double]$Performance['Decoder CPU peak (%)'])
        10*[math]::Max(1.0,[math]::Ceiling($cpuMax/10))
    }else{
        $max=($samples|Measure-Object trackerRam,decoderRam -Maximum|Measure-Object Maximum -Maximum).Maximum
        25*[Math]::Max(1.0,[Math]::Ceiling($max/25MB))
    }
    $units=if($Metric -eq 'CPU'){'%'}else{' MiB'}
    $lines=foreach($name in 'decoder','tracker') {
        $color=if($name -eq 'tracker'){'#efc477'}else{'#7ebdd4'}
        $field=if($Metric -eq 'CPU'){$name+'CpuMs'}else{$name+'Ram'}
        $previous=$samples[0]
        $points=foreach($row in $samples) {
            $dt=[double]$row.elapsedMs-[double]$previous.elapsedMs
            if($Metric -eq 'CPU' -and $dt -lt 250){continue}
            $reading=if($Metric -eq 'CPU'){
                100*([double]$row.$field-[double]$previous.$field)/($dt*[int]$last.processors)
            }else{[double]$row.$field/1MB}
            $x=[int](900*[double]$row.elapsedMs/$clock)
            $y=122-[int](115*$reading/$limit)
            "$x,$y"
            $previous=$row
        }
        '<polyline fill="none" stroke="'+$color+'" stroke-width="1.8" points="'+($points -join ' ')+'"/>'
    }
    $seconds=[math]::Round($clock/1000,1)
    @"
<div style="margin-top:16px">$Metric · 0–$limit$units</div>
<svg viewBox="0 0 900 150" role="img" aria-label="$Metric during replay" style="width:100%">
<path d="M0 7H900 M0 64H900 M0 122H900" stroke="#484034" stroke-dasharray="4 5"/>
$lines
<g fill="#c7bcaa" font-size="13"><text y="144">0 s</text><text x="450" y="144" text-anchor="middle">Elapsed time</text><text x="900" y="144" text-anchor="end">$seconds s</text></g></svg>
"@
}
