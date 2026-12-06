$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$previous = '0.1.0-beta.48'
$next = '0.1.0-beta.49'
$work = Join-Path $PWD 'artifacts/beta48-update-check'
New-Item -ItemType Directory -Path $work -Force | Out-Null
$name = "KHCA-2026-$previous-win-x64.zip"
$source = "https://github.com/OutsiderStudent/khca-2026/releases/download/v$previous"
$zip = Join-Path $work $name
Invoke-WebRequest -UseBasicParsing -TimeoutSec 90 -Uri "$source/$name" -OutFile $zip
$sums = (Invoke-WebRequest -UseBasicParsing -TimeoutSec 30 -Uri "$source/SHA256SUMS.txt").Content
$expected = ($sums.Trim() -split '\s+')[0]
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne $expected) { throw 'beta.48 ZIP checksum mismatch.' }
$directory = Join-Path $work 'package'
Expand-Archive -Path $zip -DestinationPath $directory
$process = Start-Process (Join-Path $directory 'KHCA-2026.exe') -PassThru
try {
    $root = [Windows.Automation.AutomationElement]::RootElement
    $condition = [Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::ProcessIdProperty, [object]$process.Id)
    $deadline = (Get-Date).AddSeconds(60)
    do {
        foreach ($window in $root.FindAll([Windows.Automation.TreeScope]::Children, $condition)) {
            try {
                foreach ($child in $window.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)) {
                    $label = $child.Current.Name
                    if ($label -like "*$previous*$next*") {
                        Write-Output $label
                        $label | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
                        exit 0
                    }
                }
            }
            catch [Windows.Automation.ElementNotAvailableException] {
                # The splash screen can close while this process is being inspected.
            }
        }
        Start-Sleep -Milliseconds 700
    } while ((Get-Date) -lt $deadline -and -not $process.HasExited)
    throw "The beta.48 program did not show a beta.49 update offer."
}
finally {
    if (-not $process.HasExited) { Stop-Process -Id $process.Id }
}
