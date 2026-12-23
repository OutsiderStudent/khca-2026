[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $Version,
    [string] $PublishDirectory = 'artifacts/publish',
    [string] $OutputDirectory = 'artifacts',
    [ValidateSet('x64', 'arm64')] [string] $Architecture = 'x64'
)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    choco install innosetup --version=6.4.3 --yes --no-progress
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup 설치에 실패했습니다.' }
}
$source = (Resolve-Path -LiteralPath $PublishDirectory).Path
$destination = (Resolve-Path -LiteralPath $OutputDirectory).Path
$info = [Diagnostics.ProcessStartInfo]::new((Join-Path $source 'KHCA-2026.exe'), '--display-version')
$info.UseShellExecute = $false
$info.RedirectStandardOutput = $true
$info.StandardOutputEncoding = [Text.Encoding]::UTF8
$process = [Diagnostics.Process]::Start($info)
$display = $process.StandardOutput.ReadToEnd().Trim()
$process.WaitForExit()
if ($process.ExitCode -ne 0 -or !$display) { throw '배포 버전 표시를 읽지 못했습니다.' }
if ($env:GITHUB_OUTPUT) { "display=$display" >> $env:GITHUB_OUTPUT }
$defines = @("/DAppVersion=$Version", "/DDisplayVersion=$display", "/DBinaryVersion=$($Version.Split('-')[0]).0",
    "/DPublishDir=$source", "/DOutputPath=$destination")
if ($Architecture -eq 'arm64') { $defines += '/DSetupArchitectures=arm64', '/DSetupSuffix=-win-arm64' }
& $compiler @defines (Join-Path $PSScriptRoot 'khca-setup.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup 컴파일 오류 ($LASTEXITCODE)" }
