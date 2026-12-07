param(
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $Version
)

$ErrorActionPreference = 'Stop'
$root = Join-Path $PWD 'artifacts'
$package = Join-Path $root "KHCA-2026-$Version-win-x64.zip"
$inputRoot = Join-Path $root 'packaged-app'
$output = Join-Path $root 'packaged-roundabout-check'
$expectedHash = ((Get-Content (Join-Path $root 'SHA256SUMS.txt') -Raw).Trim() -split '\s+')[0]
$actualHash = (Get-FileHash $package -Algorithm SHA256).Hash
if ($actualHash -ne $expectedHash) { throw '배포 ZIP의 SHA-256이 목록과 다릅니다.' }
Expand-Archive -LiteralPath $package -DestinationPath $inputRoot
$app = Join-Path $inputRoot 'KHCA-2026.exe'
$process = Start-Process -FilePath $app -ArgumentList '--check-roundabout', "`"$output`"" -PassThru
if (-not $process.WaitForExit(150000)) {
    $process.Kill()
    throw '배포 ZIP의 회전교차로 검증이 150초 안에 끝나지 않았습니다.'
}
Get-Content (Join-Path $output 'log.txt') -Tail 20
if ($process.ExitCode -ne 0) { exit $process.ExitCode }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$cases = @(
    @{ Number = 1; Cell = 'C95'; Delay = 59.0284396356; Grade = 'F' },
    @{ Number = 2; Cell = 'C102'; Delay = 17.4584107640; Grade = 'C' }
)
foreach ($case in $cases) {
    $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $output "roundabout-example-$($case.Number).xlsx"))
    try {
        $reader = [IO.StreamReader]::new($zip.GetEntry('xl/worksheets/sheet1.xml').Open())
        try { [xml]$sheet = $reader.ReadToEnd() }
        finally { $reader.Dispose() }
        $ns = [Xml.XmlNamespaceManager]::new($sheet.NameTable)
        $ns.AddNamespace('x', 'http://schemas.openxmlformats.org/spreadsheetml/2006/main')
        $value = $sheet.SelectSingleNode("//x:c[@r='$($case.Cell)']/x:v", $ns).InnerText
        $delay = [double]::Parse($value, [Globalization.CultureInfo]::InvariantCulture)
        if ([math]::Abs($delay - $case.Delay) -gt 5e-10) {
            throw "배포 ZIP의 회전교차로 예제 $($case.Number) 지체 불일치. 실제 $delay, 기대 $($case.Delay)"
        }
        "배포 ZIP 예제 $($case.Number) · $($delay.ToString('F10', [Globalization.CultureInfo]::InvariantCulture))초/대 $($case.Grade)"
    }
    finally { $zip.Dispose() }
}


& "$PSScriptRoot/set-check-desktop.ps1" -MinWidth 1280 -MinHeight 850
$pedestrian = Join-Path $root 'packaged-auto-pedestrian'
$process = Start-Process -FilePath $app -ArgumentList '--check-beta53-pedestrian', "`"$pedestrian`"" -PassThru
if (-not $process.WaitForExit(120000)) {
    $process.Kill()
    throw '배포 ZIP의 자동 보행녹색 검증이 120초 안에 끝나지 않았습니다.'
}
Get-Content (Join-Path $pedestrian 'log.txt'), (Join-Path $pedestrian 'unhandled-exception.txt') -ErrorAction SilentlyContinue
if ($process.ExitCode -ne 0) { exit $process.ExitCode }
