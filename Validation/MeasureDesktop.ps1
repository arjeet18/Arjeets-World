# Run from the extracted package while Arjeet's World 7.0 is open.
# Read-only. Samples the selected desktop and its recovery helper.
[CmdletBinding()]
param(
 [ValidateRange(1,60)][int]$Samples=30,
 [string]$Executable
)
$ErrorActionPreference="Stop"
if(!$Executable){$Executable=Join-Path (Split-Path -Parent $PSScriptRoot) 'ArjeetsWorld.exe'}
$src=(Resolve-Path -LiteralPath $Executable).Path
$name=[IO.Path]::GetFileNameWithoutExtension($src)
$cpuList=@()
$resList=@()
$wsList=@()
$start6=Get-Date
foreach($n in 1..$Samples) {
 $a=Get-Process -Name $name -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $src}
 if(!@($a).Count){throw 'Open the selected desktop before measuring.'}
 $t0=($a|Measure-Object CPU -Sum).Sum
 $timer=[Diagnostics.Stopwatch]::StartNew()
 Start-Sleep -Seconds 10
 $b=Get-Process -Id $a.Id
 $t1=($b|Measure-Object CPU -Sum).Sum
 $cpu=[Math]::Round(($t1-$t0)*100/$timer.Elapsed.TotalSeconds/[Environment]::ProcessorCount,2)
 $ws=[Math]::Round(($b|Measure-Object WorkingSet64 -Sum).Sum/1MB,1)
 $priv=[Math]::Round(($b|Measure-Object PrivateMemorySize64 -Sum).Sum/1MB,1)
 $filter=($b.Id | ForEach-Object {"IDProcess = $_"}) -join ' OR '
 $resident=Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter $filter
 if(@($resident).Count -ne @($b).Count){throw "Could not read every process memory counter."}
 $ram=[Math]::Round(($resident|Measure-Object WorkingSetPrivate -Sum).Sum/1MB,1)
 $cpuList+=$cpu
 $resList+=$ram
 $wsList+=$ws
 "10s sample $n with "+$b.Count+" processes, CPU $cpu%, resident private $ram MiB, working set total $ws MiB, allocated private $priv MiB"
}
"Duration "+[Math]::Round(((Get-Date)-$start6).TotalSeconds,1)+" seconds"
"Mean CPU across all cores {0:N2}%" -f ($cpuList|Measure-Object -Average).Average
"Private resident mean {0:N1} MiB, highest sample {1:N1} MiB" -f ($resList|Measure-Object -Average).Average,($resList|Measure-Object -Maximum).Maximum
"Working sets including shared pages, mean {0:N1} MiB" -f ($wsList|Measure-Object -Average).Average
