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
$allowed = if ($Architecture -eq 'arm64') { 'arm64' } else { 'x64compatible' }
$suffix = if ($Architecture -eq 'arm64') { '-win-arm64' } else { '' }
& $compiler "/DSetupArchitectures=$allowed" "/DSetupSuffix=$suffix" "/DAppVersion=$Version" "/DBinaryVersion=$($Version.Split('-')[0]).0" "/DPublishDir=$source" "/DOutputPath=$destination" (Join-Path $PSScriptRoot 'khca-setup.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup 컴파일 오류 ($LASTEXITCODE)" }
