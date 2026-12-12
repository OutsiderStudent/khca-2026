[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Baseline,
    [Parameter(Mandatory)] [string] $Candidate,
    [Parameter(Mandatory)] [string] $Fixture,
    [switch] $RequireKhca26
)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or -not $env:RUNNER_TEMP) {
    throw 'This check uses the disposable Windows CI profile.'
}

$install = Join-Path $env:RUNNER_TEMP ('khca-overwrite-' + [guid]::NewGuid())
$fixture = (Resolve-Path -LiteralPath $Fixture).Path
$app = Join-Path $install 'KHCA-2026.exe'
$profile = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'KHCA 2026'
$settings = Join-Path $profile 'settings.ini'
$recent = Join-Path $profile 'recent.txt'

function Install-Package([string] $Source) {
    Get-ChildItem -LiteralPath $Source | Copy-Item -Destination $install -Recurse -Force
}

function Open-Fixture([string] $Path = $fixture) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $app -ArgumentList ('"{0}"' -f $Path) -PassThru
    try {
        do {
            Start-Sleep -Milliseconds 25
            $process.Refresh()
            if ($process.HasExited -or $timer.Elapsed.TotalSeconds -gt 35) {
                throw 'The installed application did not open the synthetic document.'
            }
        } until ($process.MainWindowHandle -ne 0 -and
            $process.MainWindowTitle.Contains([IO.Path]::GetFileName($Path)))
        [math]::Round($timer.Elapsed.TotalMilliseconds, 1)
    } finally {
        if (-not $process.HasExited) {
            $process.CloseMainWindow() | Out-Null
            if (-not $process.WaitForExit(3000)) { $process.Kill(); $process.WaitForExit() }
        }
        $process.Dispose()
    }
}

function Get-Associations {
    foreach ($type in 'Project', 'Exchange') {
        $key = Get-Item "HKCU:\Software\Classes\KHCA.2026.$type"
        $command = $key.OpenSubKey('shell\open\command')
        $icon = $key.OpenSubKey('DefaultIcon')
        try {
            if ($command.GetValue('') -ne ('"{0}" "%1"' -f $app) -or
                $icon.GetValue('') -ne ('"{0}",0' -f $app)) {
                throw "The file association is not registered at the installation path. $type"
            }
            "$type $($command.GetValue('')) $($icon.GetValue(''))"
        } finally {
            $command.Dispose()
            $icon.Dispose()
        }
    }
}

New-Item -ItemType Directory -Path $install, $profile -Force | Out-Null
@('update.check=0', 'appearance.reduceMotion=1') | Set-Content -LiteralPath $settings
$fixture | Set-Content -LiteralPath $recent
Install-Package $Baseline
$baselineMs = Open-Fixture
$associationBefore = @(Get-Associations)
$hashesBefore = @(Get-FileHash -LiteralPath $settings, $recent | ForEach-Object Hash)

Install-Package $Candidate
$candidateMs = Open-Fixture
$associationAfter = @(Get-Associations)
$hashesAfter = @(Get-FileHash -LiteralPath $settings, $recent | ForEach-Object Hash)

if (($hashesBefore -join ',') -ne ($hashesAfter -join ',')) { throw 'The settings or recent list changed after overwrite.' }
if (($associationBefore -join ',') -ne ($associationAfter -join ',')) { throw 'File associations changed after overwrite.' }

$currentFixtureMs = $null
if ($RequireKhca26) {
    $capabilities = Get-Item 'HKCU:\Software\KHCA\2026\Capabilities\FileAssociations'
    foreach ($extension in '.khca26', '.khcm26', '.khcs') {
        $type = if ($extension -eq '.khcs') { 'Exchange' } else { 'Project' }
        if ($capabilities.GetValue($extension) -ne "KHCA.2026.$type") {
            throw "The installed application did not register $extension."
        }
    }
    $currentFixture = Join-Path $install ([IO.Path]::GetFileNameWithoutExtension($fixture) + '.khca26')
    Copy-Item -LiteralPath $fixture -Destination $currentFixture
    $currentFixtureMs = Open-Fixture $currentFixture
}

[pscustomobject]@{
    baselineFixtureMs = $baselineMs
    candidateFixtureMs = $candidateMs
    candidateKhca26Ms = $currentFixtureMs
    settingsAndRecentUnchanged = $true
    registeredCommandsAndIconsUnchanged = $true
} | ConvertTo-Json
