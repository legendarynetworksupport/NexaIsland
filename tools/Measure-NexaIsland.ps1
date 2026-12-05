param(
    [ValidateRange(10, 3600)][int]$Seconds = 300,
    [ValidateRange(1, 30)][int]$IntervalSeconds = 1,
    [string]$OutputPath = ".\nexaisland-performance.csv"
)

$ErrorActionPreference = 'Stop'
$logicalProcessors = [Environment]::ProcessorCount
if ($logicalProcessors -lt 1) { $logicalProcessors = 1 }

$processes = @(Get-Process -Name 'NexaIsland' -ErrorAction SilentlyContinue)
if ($processes.Count -eq 0) {
    throw 'NexaIsland is not running. Start the app in the UI state you want to measure, then run this script.'
}
if ($processes.Count -gt 1) {
    Write-Warning 'More than one NexaIsland process was found; sampling the first process only.'
}
$process = $processes[0]
$previousCpu = $process.TotalProcessorTime.TotalSeconds
$previousTimestamp = [Diagnostics.Stopwatch]::GetTimestamp()
$rows = [System.Collections.Generic.List[object]]::new()
$deadline = [DateTimeOffset]::Now.AddSeconds($Seconds)

Write-Host "Sampling PID $($process.Id) for $Seconds seconds at $IntervalSeconds-second intervals."
Write-Host "CPU is normalized to total machine capacity ($logicalProcessors logical processors)."

while ([DateTimeOffset]::Now -lt $deadline) {
    Start-Sleep -Seconds $IntervalSeconds
    $process.Refresh()
    if ($process.HasExited) {
        throw 'NexaIsland exited during measurement.'
    }

    $timestamp = [Diagnostics.Stopwatch]::GetTimestamp()
    $elapsedSeconds = ($timestamp - $previousTimestamp) / [Diagnostics.Stopwatch]::Frequency
    $cpuSeconds = $process.TotalProcessorTime.TotalSeconds
    $cpuPercent = if ($elapsedSeconds -gt 0) {
        (($cpuSeconds - $previousCpu) / $elapsedSeconds / $logicalProcessors) * 100
    } else {
        0
    }

    $rows.Add([pscustomobject]@{
        Timestamp = [DateTimeOffset]::Now.ToString('O')
        CpuPercentOfTotalMachine = [Math]::Round([Math]::Max(0, $cpuPercent), 3)
        WorkingSetMB = [Math]::Round($process.WorkingSet64 / 1MB, 1)
        PrivateBytesMB = [Math]::Round($process.PrivateMemorySize64 / 1MB, 1)
        Handles = $process.HandleCount
        Threads = $process.Threads.Count
    })

    $previousCpu = $cpuSeconds
    $previousTimestamp = $timestamp
}

if ($rows.Count -eq 0) {
    throw 'No samples were collected.'
}

$cpuValues = @($rows | ForEach-Object { [double]$_.CpuPercentOfTotalMachine } | Sort-Object)
$privateValues = @($rows | ForEach-Object { [double]$_.PrivateBytesMB } | Sort-Object)
$workingValues = @($rows | ForEach-Object { [double]$_.WorkingSetMB } | Sort-Object)
$p95Index = [Math]::Min($cpuValues.Count - 1, [Math]::Floor(($cpuValues.Count - 1) * 0.95))
$p50Index = [Math]::Min($cpuValues.Count - 1, [Math]::Floor(($cpuValues.Count - 1) * 0.50))

$parent = Split-Path -Parent $OutputPath
if (-not [string]::IsNullOrWhiteSpace($parent) -and -not (Test-Path $parent)) {
    New-Item -ItemType Directory -Path $parent -Force | Out-Null
}
$rows | Export-Csv -Path $OutputPath -NoTypeInformation -Encoding UTF8
$resolvedOutput = (Resolve-Path $OutputPath).Path

[pscustomobject]@{
    ProcessId = $process.Id
    Samples = $rows.Count
    LogicalProcessors = $logicalProcessors
    CpuAveragePercentOfTotalMachine = [Math]::Round(($cpuValues | Measure-Object -Average).Average, 3)
    CpuP50PercentOfTotalMachine = $cpuValues[$p50Index]
    CpuP95PercentOfTotalMachine = $cpuValues[$p95Index]
    PrivateBytesPeakMB = ($privateValues | Measure-Object -Maximum).Maximum
    WorkingSetPeakMB = ($workingValues | Measure-Object -Maximum).Maximum
    HandlesPeak = ($rows | Measure-Object Handles -Maximum).Maximum
    ThreadsPeak = ($rows | Measure-Object Threads -Maximum).Maximum
    OutputCsv = $resolvedOutput
} | Format-List
