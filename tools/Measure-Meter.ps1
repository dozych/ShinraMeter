param([int]$Seconds=300,[string]$Csv='meter.csv')
$ErrorActionPreference='Stop'
$p=Get-Process ShinraMeter
if (@($p).Count -ne 1) {throw 'Expected one meter process'}
$clock=[Diagnostics.Stopwatch]::StartNew()
$prev=$p.TotalProcessorTime.TotalSeconds
$last=0
$cores=[Environment]::ProcessorCount
$writer=[IO.StreamWriter]::new($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Csv),$false)
$writer.AutoFlush=$true
try {
 $writer.WriteLine('seconds,cpu_machine_pct,cpu_core_pct,working_bytes,private_bytes,peak_working_bytes,threads,handles,responding')
 for($i=1;$i -le $Seconds;$i++){
  Start-Sleep -Milliseconds ([Math]::Max(1,$i*1000-$clock.ElapsedMilliseconds))
  $p.Refresh()
  if($p.HasExited){break}
  $now=$clock.Elapsed.TotalSeconds
  $cpu=$p.TotalProcessorTime.TotalSeconds
  $load=100*($cpu-$prev)/($now-$last)
  $writer.WriteLine([string]::Format([Globalization.CultureInfo]::InvariantCulture,'{0:F3},{1:F4},{2:F4},{3},{4},{5},{6},{7},{8}',[object[]]@($now,($load/$cores),$load,$p.WorkingSet64,$p.PrivateMemorySize64,$p.PeakWorkingSet64,$p.Threads.Count,$p.HandleCount,$p.Responding)))
  $last=$now
  $prev=$cpu
 }
} finally {$writer.Dispose()}
