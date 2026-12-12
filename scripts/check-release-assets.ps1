param([Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $Version)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$source = "https://github.com/OutsiderStudent/khca-2026/releases/download/v$Version"
$folder = Join-Path $env:RUNNER_TEMP "khca-published-$Version"
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$checksums = (Invoke-WebRequest -UseBasicParsing -Uri "$source/SHA256SUMS.txt" -TimeoutSec 30).Content
if ($checksums -is [byte[]]) { $checksums = [Text.Encoding]::ASCII.GetString($checksums) }
$names = @("KHCA-2026-Setup-$Version.exe", "KHCA-2026-$Version-win-x64.zip")
if ($checksums -match '-win-arm64\.(?:zip|exe)') {
    $names += @("KHCA-2026-Setup-$Version-win-arm64.exe", "KHCA-2026-$Version-win-arm64.zip")
}
foreach ($name in $names) {
    $pattern = '(?m)^([a-fA-F0-9]{64})\s+' + [regex]::Escape($name) + '[ \t]*\r?$'
    if ($checksums -notmatch $pattern) { throw "공개 SHA-256 목록에 없는 파일: $name" }
    $expected = $Matches[1]
    $path = Join-Path $folder $name
    Invoke-WebRequest -UseBasicParsing -Uri "$source/$name" -OutFile $path -TimeoutSec 120
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expected) {
        throw "공개 파일 SHA-256 불일치: $name"
    }
    "$name  $expected"
}
