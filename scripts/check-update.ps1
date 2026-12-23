param(
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $PreviousVersion,
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $ExpectedVersion,
    [string] $OutputDirectory = 'artifacts/update-check',
    [string] $LocalExecutable
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$work = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $work -Force | Out-Null
if (-not $LocalExecutable) {
    $name = "KHCA-2026-$PreviousVersion-win-x64.zip"
    $source = "https://github.com/OutsiderStudent/khca-2026/releases/download/v$PreviousVersion"
    $zip = Join-Path $work $name
    $checksums = Join-Path $work 'SHA256SUMS.txt'
    Invoke-WebRequest -UseBasicParsing -TimeoutSec 90 -Uri "$source/$name" -OutFile $zip
    Invoke-WebRequest -UseBasicParsing -TimeoutSec 30 -Uri "$source/SHA256SUMS.txt" -OutFile $checksums
    $line = Get-Content -Raw -LiteralPath $checksums
    $pattern = '(?m)^([0-9a-fA-F]{64})\s+' + [regex]::Escape($name) + '\s*$'
    if (-not ($line -match $pattern) -or (Get-FileHash $zip -Algorithm SHA256).Hash -ne $Matches[1]) {
        throw "$PreviousVersion ZIP checksum mismatch."
    }
    $directory = Join-Path $work 'package'
    Expand-Archive -LiteralPath $zip -DestinationPath $directory -Force
    $LocalExecutable = Join-Path $directory 'KHCA-2026.exe'
    Write-Output "Package verified with PowerShell $($PSVersionTable.PSVersion)."
    if ($PSVersionTable.PSEdition -eq 'Core') {
        # Windows UI Automation uses the .NET Framework version of PowerShell.
        & powershell.exe -NoProfile -STA -File $PSCommandPath -PreviousVersion $PreviousVersion `
            -ExpectedVersion $ExpectedVersion -OutputDirectory $work -LocalExecutable $LocalExecutable
        exit $LASTEXITCODE
    }
}

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
$root = [Windows.Automation.AutomationElement]::RootElement
$children = [Windows.Automation.TreeScope]::Children
$descendants = [Windows.Automation.TreeScope]::Descendants
$all = [Windows.Automation.Condition]::TrueCondition
$helpName = [regex]::Unescape('\uB3C4\uC6C0\uB9D0')
$checkName = [regex]::Unescape('\uC5C5\uB370\uC774\uD2B8 \uD655\uC778')
$settings = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'KHCA 2026/settings.ini'
$hadSettings = Test-Path -LiteralPath $settings
$savedSettings = if ($hadSettings) { [IO.File]::ReadAllBytes($settings) }
New-Item -ItemType Directory -Path (Split-Path -Parent $settings) -Force | Out-Null

function Wait-Ui($process, [scriptblock] $find, [string] $description) {
    $condition = [Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::ProcessIdProperty, [object]$process.Id)
    $deadline = (Get-Date).AddSeconds(65)
    do {
        foreach ($window in $root.FindAll($children, $condition)) {
            try {
                $match = & $find $window
                if ($null -ne $match) { return $match }
            }
            catch [Windows.Automation.ElementNotAvailableException] { }
        }
        Start-Sleep -Milliseconds 350
    } while ((Get-Date) -lt $deadline -and -not $process.HasExited)
    throw "$PreviousVersion did not display $description."
}

function Find-MenuItem($window, [string] $name) {
    $named = [Windows.Automation.PropertyCondition]::new(
        [Windows.Automation.AutomationElement]::NameProperty, $name)
    $window.FindFirst($descendants, $named)
}

function Open-MenuItem($item) {
    $pattern = $null
    if ($item.TryGetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$pattern)) {
        $pattern.Expand()
    } elseif ($item.TryGetCurrentPattern([Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
        $pattern.Invoke()
    } else {
        $item.SetFocus()
        [Windows.Forms.SendKeys]::SendWait('{ENTER}')
    }
}

try {
    foreach ($mode in 'startup', 'help-menu') {
        [IO.File]::WriteAllText($settings, $(if ($mode -eq 'startup') { 'update.check=1' } else { 'update.check=0' }))
        $process = Start-Process -FilePath $LocalExecutable -PassThru
        try {
            if ($mode -eq 'help-menu') {
                $help = Wait-Ui $process { param($window) Find-MenuItem $window $helpName } 'the Help menu'
                Open-MenuItem $help
                $check = Wait-Ui $process { param($window) Find-MenuItem $window $checkName } 'the update menu command'
                Open-MenuItem $check
            }
            $offer = Wait-Ui $process {
                param($window)
                foreach ($child in $window.FindAll($descendants, $all)) {
                    # The previous executable controls how both versions are rendered.
                    $current = $PreviousVersion
                    $next = $ExpectedVersion
                    if ($PreviousVersion -match '-beta$') {
                        $current = ([char]0xBCA0).ToString() + [char]0xD0C0 + ' ' + $PreviousVersion.Split('-')[0]
                        if ($ExpectedVersion -match '-beta$') {
                            $next = $current.Split(' ')[0] + ' ' + $ExpectedVersion.Split('-')[0]
                        }
                    }
                    if ($child.Current.Name -like "*$current*$next*") {
                        return @{ Window = $window; Label = $child.Current.Name }
                    }
                }
            } "$ExpectedVersion via $mode"
            Start-Sleep -Milliseconds 300
            $bounds = $offer.Window.Current.BoundingRectangle
            $bitmap = [Drawing.Bitmap]::new([int]$bounds.Width, [int]$bounds.Height)
            $graphics = [Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.CopyFromScreen([int]$bounds.X, [int]$bounds.Y, 0, 0, $bitmap.Size)
                $bitmap.Save((Join-Path $work "$mode.png"), [Drawing.Imaging.ImageFormat]::Png)
            }
            finally { $graphics.Dispose(); $bitmap.Dispose() }
            $message = "$mode - $($offer.Label)"
            Write-Output $message
            if ($env:GITHUB_STEP_SUMMARY) { $message | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8 }
        }
        finally {
            if (-not $process.HasExited) { Stop-Process -Id $process.Id; $process.WaitForExit() }
        }
    }
}
finally {
    if ($hadSettings) { [IO.File]::WriteAllBytes($settings, $savedSettings) }
    else { Remove-Item -LiteralPath $settings }
}
