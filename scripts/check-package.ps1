[CmdletBinding(DefaultParameterSetName = 'Package')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Package')] [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')] [string] $Version,
    [Parameter(ParameterSetName = 'Package')] [ValidateSet('x64', 'arm64')] [string] $Architecture = 'x64',
    [Parameter(Mandatory, ParameterSetName = 'Workbooks')] [string] $WorkbookDirectory
)

$ErrorActionPreference = 'Stop'

function Test-RoundaboutWorkbooks([string] $Directory) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $cases = @(
        @{ Number = 1; Cell = 'C95'; RawDelay = 59.0284396356; Grade = 'F' },
        @{ Number = 2; Cell = 'C102'; RawDelay = 17.4584107640; Grade = 'C' }
    )
    foreach ($case in $cases) {
        $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $Directory "roundabout-example-$($case.Number).xlsx"))
        try {
            $reader = [IO.StreamReader]::new($zip.GetEntry('xl/worksheets/sheet1.xml').Open())
            try { [xml]$sheet = $reader.ReadToEnd() }
            finally { $reader.Dispose() }
            $ns = [Xml.XmlNamespaceManager]::new($sheet.NameTable)
            $ns.AddNamespace('x', 'http://schemas.openxmlformats.org/spreadsheetml/2006/main')
            $value = $sheet.SelectSingleNode("//x:c[@r='$($case.Cell)']/x:v", $ns).InnerText
            $culture = [Globalization.CultureInfo]::InvariantCulture
            $delay = [decimal]::Parse($value, $culture)
            # ResultNumber.Judgment followed by LowerInclusive quantization at the workbook's two decimal places.
            $judged = [decimal]::Round([decimal]$case.RawDelay, 9, [MidpointRounding]::ToEven)
            $expected = [decimal]::Ceiling($judged * 100) / 100
            if ($delay -ne $expected) {
                throw "회전교차로 예제 $($case.Number) Excel 지체 불일치. 실제 $delay, 기대 $expected"
            }
            "회전교차로 예제 $($case.Number) Excel 지체 · $($delay.ToString('F2', $culture))초/대 $($case.Grade)"
        }
        finally { $zip.Dispose() }
    }
}

if ($PSCmdlet.ParameterSetName -eq 'Workbooks') {
    Test-RoundaboutWorkbooks $WorkbookDirectory
    return
}

function Test-PackageInventory([string] $Path) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $files = @($archive.Entries | Where-Object { $_.Name.Length -gt 0 })
        foreach ($file in $files) {
            $name = $file.FullName.Replace('\', '/')
            if (-not $seen.Add($name)) { throw "배포 ZIP에 파일 이름이 중복됐습니다. $name" }
            if ($name -notmatch '^(?:[A-Za-z0-9_.-]+\.dll|KHCA-2026(?:\.exe|\.runtimeconfig\.json|\.deps\.json)|createdump\.exe|THIRD-PARTY-NOTICES\.txt|licenses/OFL-KHCA-Square\.txt|ko/[A-Za-z0-9_.-]+\.resources\.dll)$') {
                throw "배포 ZIP 허용 목록에 없는 파일입니다. $name"
            }
        }
        foreach ($required in 'KHCA-2026.exe', 'THIRD-PARTY-NOTICES.txt', 'licenses/OFL-KHCA-Square.txt') {
            if (-not $seen.Contains($required)) { throw "배포 ZIP에 $required 파일이 없습니다." }
        }
        "배포 ZIP 파일 $($files.Count)개 · 압축 전 $(($files | Measure-Object Length -Sum).Sum)바이트"
        $files | Sort-Object Length -Descending | Select-Object -First 20 FullName, Length, CompressedLength | Format-Table
    } finally {
        $archive.Dispose()
    }
}

$root = Join-Path $PWD 'artifacts'
$package = Join-Path $root "KHCA-2026-$Version-win-$Architecture.zip"
$inputRoot = Join-Path $root 'packaged-app'
$output = Join-Path $root 'packaged-roundabout-check'
$installerSuffix = if ($Architecture -eq 'arm64') { '-win-arm64' } else { '' }
$installer = Join-Path $root "KHCA-2026-Setup-$Version$installerSuffix.exe"
$checksums = Get-Content (Join-Path $root 'SHA256SUMS.txt') -Raw
foreach ($file in $package, $installer) {
    $name = [IO.Path]::GetFileName($file)
    $pattern = '(?m)^([a-fA-F0-9]{64})\s+' + [regex]::Escape($name) + '[ \t]*\r?$'
    if ($checksums -notmatch $pattern -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $Matches[1]) {
        throw "SHA-256 목록 불일치: $name"
    }
}
$versionInfo = (Get-Item -LiteralPath $installer).VersionInfo
$binaryVersion = "$($versionInfo.FileMajorPart).$($versionInfo.FileMinorPart).$($versionInfo.FileBuildPart).$($versionInfo.FilePrivatePart)"
$expectedBinary = "$($Version.Split('-')[0]).0"
if ($binaryVersion -ne $expectedBinary) {
    throw "설치 파일 바이너리 버전 불일치: $binaryVersion, 기대 $expectedBinary"
}
"설치 파일 버전 $binaryVersion · 제품 표시 $($versionInfo.ProductVersion)"
Test-PackageInventory $package
Expand-Archive -LiteralPath $package -DestinationPath $inputRoot
$app = Join-Path $inputRoot 'KHCA-2026.exe'
& "$PSScriptRoot/set-check-desktop.ps1" -MinWidth 1280 -MinHeight 850
$process = Start-Process -FilePath $app -ArgumentList '--check-roundabout', "`"$output`"" -PassThru
if (-not $process.WaitForExit(150000)) {
    $process.Kill()
    throw '배포 ZIP의 회전교차로 검증이 150초 안에 끝나지 않았습니다.'
}
Get-Content (Join-Path $output 'log.txt') -Tail 20
if ($process.ExitCode -ne 0) { exit $process.ExitCode }
Test-RoundaboutWorkbooks $output

$pedestrian = Join-Path $root 'packaged-auto-pedestrian'
$process = Start-Process -FilePath $app -ArgumentList '--check-beta53-pedestrian', "`"$pedestrian`"" -PassThru
if (-not $process.WaitForExit(120000)) {
    $process.Kill()
    throw '배포 ZIP의 자동 보행녹색 검증이 120초 안에 끝나지 않았습니다.'
}
Get-Content (Join-Path $pedestrian 'log.txt'), (Join-Path $pedestrian 'unhandled-exception.txt') -ErrorAction SilentlyContinue
if ($process.ExitCode -ne 0) { exit $process.ExitCode }

& "$PSScriptRoot/check-installer.ps1" -Installer $installer -Version $Version -UnpackedZip $inputRoot
