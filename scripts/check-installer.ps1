[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Installer,
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $UnpackedZip
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows') {
    throw '설치 검사는 일회용 Windows CI 사용자 프로필에서 실행합니다.'
}
$setup = (Resolve-Path -LiteralPath $Installer).Path
$zipRoot = (Resolve-Path -LiteralPath $UnpackedZip).Path
$defaultInstall = Join-Path $env:LOCALAPPDATA 'Programs/KHCA 2026'
$install = Join-Path $env:LOCALAPPDATA '설치 경로 검사\KHCA 2026'
$app = Join-Path $install 'KHCA-2026.exe'
$desktopLink = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'KHCA 2026.lnk'
$menuLink = Join-Path ([Environment]::GetFolderPath('Programs')) 'KHCA 2026.lnk'
$profile = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'KHCA 2026'
$settings = Join-Path $profile 'settings.ini'
$session = 'HKCU:\Software\KHCA 2026 Session'
$recent = Join-Path $profile 'recent.txt'
$fixtureFolder = Join-Path $env:RUNNER_TEMP '설치 검사 입력'
$fixture = Join-Path $fixtureFolder '시설 분석.khcs'
$source = 'dotnet/Verification2026/Fixtures/Cardinal/four-separate.khcs'
$classes = 'HKCU:\Software\Classes'
$otherKhcs = 'Test.ExistingKhcsApp'
$common = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-')
New-Item -ItemType Directory -Path $fixtureFolder, $profile -Force | Out-Null
Copy-Item -LiteralPath $source -Destination $fixture
New-Item -Path "$classes\.khcs" -Value $otherKhcs -Force | Out-Null
'update.check=0', 'appearance.reduceMotion=1' | Set-Content -LiteralPath $settings -Encoding utf8
$fixture | Set-Content -LiteralPath $recent -Encoding utf8

function Run-Installer([string] $File, [string[]] $Extra = @()) {
    $log = Join-Path $env:RUNNER_TEMP "khca-setup-$([guid]::NewGuid()).log"
    $process = Start-Process -FilePath $File -ArgumentList ($common + $Extra + ('/LOG="{0}"' -f $log)) -PassThru
    try {
        if (-not $process.WaitForExit(120000)) { $process.Kill(); throw '설치 또는 제거가 제한 시간을 초과했습니다.' }
        if ($process.ExitCode -ne 0) {
            if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 45 | Write-Host }
            throw "설치 또는 제거 종료 코드: $($process.ExitCode)"
        }
    }
    finally { $process.Dispose() }
}

# WScript.Shell can return the ANSI target on runners whose code page cannot represent the path.
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

public static class InstallerShortcut
{
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"),
        InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path,
            int capacity, IntPtr findData, uint flags);
    }

    public static string ReadTarget(string shortcut)
    {
        object link = Activator.CreateInstance(Type.GetTypeFromCLSID(
            new Guid("00021401-0000-0000-C000-000000000046")));
        try
        {
            ((IPersistFile)link).Load(shortcut, 0);
            var target = new StringBuilder(32768);
            ((IShellLinkW)link).GetPath(target, target.Capacity, IntPtr.Zero, 0);
            return target.ToString();
        }
        finally { Marshal.ReleaseComObject(link); }
    }
}
'@

function Check-Shortcut([string] $Link, [bool] $Expected) {
    if ((Test-Path -LiteralPath $Link) -ne $Expected) { throw "바로가기 상태 불일치: $Link" }
    if ($Expected) {
        $target = [InstallerShortcut]::ReadTarget($Link)
        if ($target -ne $app) { throw "바로가기 실행 경로 불일치: $Link · 실제 [$target] · 예상 [$app]" }
    }
}

function Check-Associations {
    $caps = Get-Item 'HKCU:\Software\KHCA\2026\Capabilities\FileAssociations'
    foreach ($extension in '.khca26', '.khcs') {
        $type = if ($extension -eq '.khcs') { 'KHCA.2026.Exchange' } else { 'KHCA.2026.Project' }
        if ($caps.GetValue($extension) -ne $type) { throw "파일 유형 등록 불일치: $extension" }
        if ((Get-Item -LiteralPath "$classes\$extension\OpenWithProgids").GetValueNames() -notcontains $type) {
            throw "연결 프로그램이 등록되지 않았습니다: $extension"
        }
        if ((Get-Item -LiteralPath "$classes\$type\shell\open\command").GetValue('') -ne ('"{0}" "%1"' -f $app) -or
            (Get-Item -LiteralPath "$classes\$type\DefaultIcon").GetValue('') -ne ('"{0}",0' -f $app)) {
            throw "열기 명령 또는 아이콘 불일치: $extension"
        }
    }
    # Setup clears what earlier versions registered for .khcm26.
    if ($caps.GetValueNames() -contains '.khcm26' -or (Get-Item -LiteralPath "$classes\.khcm26").GetValue('') -or
        (Get-Item -LiteralPath "$classes\.khcm26\OpenWithProgids").GetValueNames() -contains 'KHCA.2026.Project') {
        throw '이전 확장자 .khcm26의 연결이 남았습니다.'
    }
    if ((Get-Item -LiteralPath "$classes\.khcs").GetValue('') -ne $otherKhcs) {
        throw '기존 KHCS 연결을 덮어썼습니다.'
    }
}

function Check-InstalledInventory {
    $expected = @(Get-ChildItem -LiteralPath $zipRoot -Recurse -File | ForEach-Object {
        [IO.Path]::GetRelativePath($zipRoot, $_.FullName)
    } | Sort-Object)
    $actual = @(Get-ChildItem -LiteralPath $install -Recurse -File | ForEach-Object {
        [IO.Path]::GetRelativePath($install, $_.FullName)
    } | Where-Object { $_ -notmatch '^unins\d+\.(exe|dat|msg)$' } | Sort-Object)
    if (Compare-Object $expected $actual) { throw '설치 파일 목록이 배포 ZIP과 다릅니다.' }
    foreach ($name in $expected) {
        if ((Get-FileHash (Join-Path $zipRoot $name)).Hash -ne (Get-FileHash (Join-Path $install $name)).Hash) {
            throw "설치 파일과 ZIP의 해시가 다릅니다: $name"
        }
    }
    "설치 파일 $($actual.Length)개, ZIP과 이름 및 SHA-256 일치"
}

function Check-Launch([string] $Executable, [string] $OpenFile = $fixture, [string] $Title = '4지 보호현시', [switch] $Shell) {
    $process = if ($Shell) {
        Start-Process -FilePath $OpenFile -Verb Open -PassThru
    } else {
        Start-Process -FilePath $Executable -ArgumentList ('"{0}"' -f $OpenFile) -PassThru
    }
    try {
        $deadline = (Get-Date).AddSeconds(35)
        do {
            Start-Sleep -Milliseconds 150
            $process.Refresh()
            if ($process.HasExited) { throw 'KHCA가 분석 파일을 열기 전에 종료됐습니다.' }
            if ($process.MainWindowTitle.Contains($Title)) { return }
        } while ((Get-Date) -lt $deadline)
        throw "KHCS 합성 예제가 열리지 않았습니다: $($process.MainWindowTitle)"
    }
    finally {
        if (-not $process.HasExited) {
            $process.CloseMainWindow() | Out-Null
            if (-not $process.WaitForExit(4000)) { $process.Kill(); $process.WaitForExit() }
        }
        $process.Dispose()
    }
}

# Open with the ZIP first, so setup and upgrade both encounter an existing real profile.
Check-Launch (Join-Path $zipRoot 'KHCA-2026.exe')
$before = @(Get-FileHash -LiteralPath $settings, $recent | ForEach-Object Hash)
if ((Get-ItemPropertyValue -LiteralPath $session -Name SaveFolder) -ne $fixtureFolder) {
    throw 'ZIP에서 열었을 때 최근 저장 경로를 기록하지 않았습니다.'
}

New-Item -Path "$classes\.khcm26\OpenWithProgids" -Force | Out-Null
Set-ItemProperty -LiteralPath "$classes\.khcm26" -Name '(default)' -Value 'KHCA.2026.Project'
New-ItemProperty -LiteralPath "$classes\.khcm26\OpenWithProgids" -Name 'KHCA.2026.Project' -Value '' | Out-Null
Run-Installer $setup ('/DIR="{0}"' -f $install)
if (-not (Test-Path -LiteralPath $app -PathType Leaf)) {
    throw "사용자 지정 경로에 실행 파일이 없습니다: $app"
}
if (Test-Path -LiteralPath (Join-Path $defaultInstall 'KHCA-2026.exe')) {
    throw '사용자 지정 경로를 지정했는데 기본 경로에 설치했습니다.'
}
Check-Shortcut $desktopLink $true
Check-Shortcut $menuLink $true
Check-Associations
Check-InstalledInventory
$appEntry = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7589DCE7-82AE-4EA3-98EC-2F1BA4F57AA6}_is1'
if ($appEntry.DisplayVersion -ne $Version -or $appEntry.Publisher -ne 'KHCA 2026 프로젝트' -or
    $appEntry.DisplayIcon -ne $app) {
    throw '앱 및 기능의 버전·게시자·아이콘 불일치'
}

# Omit /DIR during upgrades to check that Inno Setup reuses the chosen location.
Run-Installer $setup '/TASKS=desktopicon'
Check-Shortcut $desktopLink $true
Check-Shortcut $menuLink $false
Run-Installer $setup '/TASKS=startmenuicon'
Check-Shortcut $desktopLink $false
Check-Shortcut $menuLink $true
Run-Installer $setup '/TASKS='
Check-Shortcut $desktopLink $false
Check-Shortcut $menuLink $false
Check-Associations
if (($before -join ',') -ne (@(Get-FileHash -LiteralPath $settings, $recent | ForEach-Object Hash) -join ',') -or
    (Get-ItemPropertyValue -LiteralPath $session -Name SaveFolder) -ne $fixtureFolder) {
    throw '덮어 설치 후 설정, 최근 파일 또는 최근 경로가 변경됐습니다.'
}
Check-Launch $app
foreach ($extension in '.khca26') {
    if ((Get-Item -LiteralPath "$classes\$extension").GetValue('') -ne 'KHCA.2026.Project') {
        throw "기본 파일 연결이 등록되지 않았습니다: $extension"
    }
    $document = Join-Path $fixtureFolder "파일 연결 검사$extension"
    Copy-Item -LiteralPath 'dotnet/Verification2026/Fixtures/SignalRightBay/4-exclusive-0-off.khca26' -Destination $document
    Check-Launch $app -OpenFile $document -Title ([IO.Path]::GetFileName($document)) -Shell
}
# Verify that setup can also make KHCA the default for an unassigned exchange type.
$khcsExtension = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Classes\.khcs', $true)
try { $khcsExtension.DeleteValue('') }
finally { $khcsExtension.Dispose() }
Run-Installer $setup '/TASKS=desktopicon,startmenuicon'
Check-Launch $app -Shell
$khcsExtension = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Classes\.khcs', $true)
try { $khcsExtension.SetValue('', $otherKhcs) }
finally { $khcsExtension.Dispose() }
Check-Shortcut $desktopLink $true
Check-Shortcut $menuLink $true
$beforeUninstall = @(Get-FileHash -LiteralPath $settings, $recent, $fixture | ForEach-Object Hash)
Run-Installer (Join-Path $install 'unins000.exe')
Check-Shortcut $desktopLink $false
Check-Shortcut $menuLink $false
foreach ($type in 'Project', 'Exchange') {
    if (Test-Path -LiteralPath "$classes\KHCA.2026.$type") { throw "제거 뒤 파일 유형이 남았습니다: $type" }
}
foreach ($extension in '.khca26', '.khcs') {
    $key = Get-Item -LiteralPath "$classes\$extension" -ErrorAction SilentlyContinue
    if ($key -and [string]$key.GetValue('') -like 'KHCA.2026.*') { throw "제거 뒤 기본 연결이 남았습니다: $extension" }
    $choices = Get-Item -LiteralPath "$classes\$extension\OpenWithProgids" -ErrorAction SilentlyContinue
    if ($choices -and ($choices.GetValueNames() -like 'KHCA.2026.*')) { throw "제거 뒤 연결 프로그램이 남았습니다: $extension" }
}
if ((Get-Item -LiteralPath "$classes\.khcs").GetValue('') -ne $otherKhcs -or
    (Get-ItemPropertyValue -LiteralPath $session -Name SaveFolder) -ne $fixtureFolder -or
    ($beforeUninstall -join ',') -ne (@(Get-FileHash -LiteralPath $settings, $recent, $fixture | ForEach-Object Hash) -join ',')) {
    throw '제거 뒤 기존 연결, 설정, 최근 파일, 최근 경로 또는 분석 파일이 변경됐습니다.'
}
if (Test-Path -LiteralPath $app) { throw '제거 뒤 실행 파일이 남았습니다.' }
'PASS · 한글·공백을 포함한 사용자 지정 경로와 덮어 설치 시 경로 보존, 바로가기 각각·해제, 파일 연결, 실행, 제거와 사용자 파일 보존'
