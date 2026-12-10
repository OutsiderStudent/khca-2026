[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $App,
    [ValidateRange(1,20)] [int] $Repeats = 5
)

$ErrorActionPreference = 'Stop'
$executable = (Resolve-Path $App).Path
$records = for ($attempt = 1; $attempt -le $Repeats; $attempt++) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $executable -PassThru
    try {
        if (-not $process.WaitForInputIdle(15000)) { throw 'The application did not become idle.' }
        $idle = $watch.Elapsed.TotalMilliseconds
        do {
            if ($watch.Elapsed.TotalSeconds -gt 30) { throw 'The workspace did not open.' }
            Start-Sleep -Milliseconds 20
            $process.Refresh()
            if ($process.HasExited) { throw 'The desktop application exited before opening the workspace.' }
        } until ($process.MainWindowHandle -ne 0 -and $process.MainWindowTitle -eq 'KHCA 2026')
        [pscustomobject]@{
            attempt = $attempt
            inputIdleMs = [math]::Round($idle, 1)
            workspaceTitleMs = [math]::Round($watch.Elapsed.TotalMilliseconds, 1)
            warmWorkingSetBytes = $process.WorkingSet64
            handleCount = $process.HandleCount
        }
    } finally {
        if (-not $process.HasExited) {
            $process.CloseMainWindow() | Out-Null
            if (-not $process.WaitForExit(3000)) { $process.Kill(); $process.WaitForExit() }
        }
        $process.Dispose()
    }
}
$records | ConvertTo-Json
