# Compares how fast two versions of ReDownload start and what they use.
#
#   powershell -ExecutionPolicy Bypass -File scripts\compare.ps1
#
# It opens and closes each version several times, so leave the computer alone while it runs.
param(
    [string]$Old = "$PSScriptRoot\..\..\ReDownload-old",
    [string]$New = "$PSScriptRoot\..",
    [int]$Runs = 10
)
$ErrorActionPreference = 'Stop'

function Build([string]$folder) {
    # Release is the optimized build. Debug builds are slower and say little about the real app.
    dotnet build (Join-Path $folder 'src\App') -c Release -v quiet --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Couldn't build $folder" }
    Join-Path $folder 'src\App\bin\Release\net10.0\ReDownload.exe'
}

function Measure-Once([string]$exe) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $app = Start-Process $exe -PassThru
    try {
        # Windows gives the process a main window once the window is on screen
        while ($app.MainWindowHandle -eq 0) {
            if ($app.HasExited) { throw "$exe closed by itself" }
            if ($clock.Elapsed.TotalSeconds -gt 30) { throw "$exe didn't open a window" }
            Start-Sleep -Milliseconds 5
            $app.Refresh()
        }
        $start = $clock.Elapsed.TotalMilliseconds

        Start-Sleep -Seconds 2 # let it settle
        $app.Refresh()
        $cpu = $app.TotalProcessorTime.TotalMilliseconds
        Start-Sleep -Seconds 2
        $app.Refresh()
        [pscustomobject]@{
            Start  = $start
            Memory = $app.PrivateMemorySize64 / 1MB
            Idle   = ($app.TotalProcessorTime.TotalMilliseconds - $cpu) / 2000 * 100
        }
    }
    finally {
        if (-not $app.HasExited) {
            [void]$app.CloseMainWindow()
            if (-not $app.WaitForExit(5000)) { $app.Kill() }
        }
    }
}

function Median($values) {
    $sorted = @($values | Sort-Object)
    $middle = [math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { $sorted[$middle] } else { ($sorted[$middle - 1] + $sorted[$middle]) / 2 }
}

$versions = [ordered]@{ Old = Build $Old; New = Build $New }
$results = @{ Old = @(); New = @() }

# The very first start is always slow because Windows has to read the files from disk
foreach ($exe in $versions.Values) { [void](Measure-Once $exe) }

# Taking turns keeps it fair if something else slows the computer down for a while
for ($run = 1; $run -le $Runs; $run++) {
    Write-Host "Run $run of $Runs"
    foreach ($name in $versions.Keys) { $results[$name] += Measure-Once $versions[$name] }
}

$table = foreach ($name in $versions.Keys) {
    [pscustomobject]@{
        Version               = $name
        'Start (ms)'          = [math]::Round((Median $results[$name].Start))
        'Fastest-slowest'     = '{0:0}-{1:0}' -f ($results[$name].Start | Measure-Object -Minimum).Minimum, ($results[$name].Start | Measure-Object -Maximum).Maximum
        'Memory (MB)'         = [math]::Round((Median $results[$name].Memory))
        'CPU when idle (%)'   = [math]::Round((Median $results[$name].Idle), 1)
    }
}
$table | Format-Table -AutoSize | Out-String -Width 120
