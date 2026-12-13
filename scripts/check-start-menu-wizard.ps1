param([Parameter(Mandatory)] [string] $Installer, [switch] $ExistingInstall)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_OS -ne 'Windows') {
    throw '이 검사는 일회용 Windows CI에서 실행합니다.'
}

Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

public static class SetupWizardCheck
{
    private delegate bool WindowCallback(IntPtr hwnd, IntPtr args);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, IntPtr args);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr hwnd, WindowCallback callback, IntPtr args);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int capacity);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern IntPtr Message(IntPtr hwnd, int message, IntPtr wparam, IntPtr lparam);
    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern IntPtr TextMessage(IntPtr hwnd, int message, IntPtr wparam, StringBuilder buffer);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr RectangleMessage(IntPtr hwnd, int message, IntPtr index, out Rect rectangle);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    private static string Name(IntPtr hwnd)
    {
        var name = new StringBuilder(256);
        GetClassName(hwnd, name, name.Capacity);
        return name.ToString();
    }

    private static string Caption(IntPtr hwnd)
    {
        var title = new StringBuilder(256);
        TextMessage(hwnd, 0xD, (IntPtr)title.Capacity, title);
        return title.ToString();
    }

    public static IntPtr Wizard()
    {
        IntPtr wizard = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            if (IsWindowVisible(hwnd) && Name(hwnd) == "TWizardForm")
                wizard = hwnd;
            return wizard == IntPtr.Zero;
        }, IntPtr.Zero);
        return wizard;
    }

    private static IEnumerable<IntPtr> VisibleChildren(IntPtr form)
    {
        var controls = new List<IntPtr>();
        EnumChildWindows(form, (hwnd, _) =>
        {
            if (IsWindowVisible(hwnd) && IsWindowEnabled(hwnd)) controls.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return controls;
    }

    public static bool ClickButton(IntPtr form, string prefix)
    {
        var button = VisibleChildren(form).FirstOrDefault(hwnd =>
            Name(hwnd) == "TNewButton" && Caption(hwnd).StartsWith(prefix, StringComparison.Ordinal));
        if (button == IntPtr.Zero) return false;
        SetForegroundWindow(form);
        Message(button, 0xF5, IntPtr.Zero, IntPtr.Zero);
        return true;
    }

    public static string SelectStartMenuTask(IntPtr form, string prefix)
    {
        foreach (var list in VisibleChildren(form).Where(hwnd => Name(hwnd) == "TNewCheckListBox"))
        {
            var count = Message(list, 0x18B, IntPtr.Zero, IntPtr.Zero).ToInt32();
            for (var index = 0; index < count; index++)
            {
                var caption = new StringBuilder(512);
                TextMessage(list, 0x189, (IntPtr)index, caption);
                if (!caption.ToString().StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (RectangleMessage(list, 0x198, (IntPtr)index, out var row).ToInt64() < 0)
                    throw new InvalidOperationException("Cannot locate the Start menu task checkbox.");
                var position = (IntPtr)(((row.Top + row.Bottom) / 2 << 16) | (row.Left + 8));
                SetForegroundWindow(form);
                Message(list, 0x201, (IntPtr)1, position);
                Message(list, 0x202, IntPtr.Zero, position);
                return caption.ToString();
            }
        }
        return null;
    }
}
'@

$programs = [Environment]::GetFolderPath('Programs')
$link = Join-Path $programs 'KHCA 2026.lnk'
$install = Join-Path $env:LOCALAPPDATA 'KHCA start menu check'
$app = Join-Path $install 'KHCA-2026.exe'
$log = Join-Path $env:RUNNER_TEMP 'khca-start-menu.log'
if (Test-Path -LiteralPath $link) { throw '검사 시작 전에 바로가기가 이미 존재합니다.' }
Write-Host "Windows $([Environment]::OSVersion.Version), Programs=$programs"

$arguments = @('/SP-', '/NORESTART', ('/LOG="{0}"' -f $log))
if ($ExistingInstall) {
    # Reinstall without overrides so the wizard uses the previous location and unchecked task.
    $prior = Start-Process -FilePath $Installer -ArgumentList @(
        '/VERYSILENT', '/SUPPRESSMSGBOXES', '/SP-', '/NORESTART',
        '/TASKS=desktopicon', ('/DIR="{0}"' -f $install)) -Wait -PassThru
    if ($prior.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $app) -or (Test-Path -LiteralPath $link)) {
        throw '시작 메뉴 옵션을 끈 초기 설치에 실패했습니다.'
    }
    Write-Host "기존 설치 확인 · 시작 메뉴 옵션 끔 · $app"
} else {
    $arguments += '/TASKS=desktopicon', ('/DIR="{0}"' -f $install)
}
$process = Start-Process -FilePath $Installer -ArgumentList $arguments -PassThru
try {
    $deadline = (Get-Date).AddSeconds(150)
    $selected = $false
    $installed = $false
    while ((Get-Date) -lt $deadline -and -not $process.HasExited) {
        $wizard = [SetupWizardCheck]::Wizard()
        if ($wizard -ne [IntPtr]::Zero) {
            if (-not $selected) {
                $caption = [SetupWizardCheck]::SelectStartMenuTask($wizard, '시작 메뉴에 바로가기 만들기')
                if ($caption) {
                    Write-Host "선택한 설치 옵션 $caption"
                    $selected = $true
                }
                [SetupWizardCheck]::ClickButton($wizard, '다음') | Out-Null
            }
            elseif (-not $installed) {
                [SetupWizardCheck]::ClickButton($wizard, '다음') | Out-Null
                $installed = [SetupWizardCheck]::ClickButton($wizard, '설치')
            }
            elseif (Test-Path -LiteralPath $app) {
                [SetupWizardCheck]::ClickButton($wizard, '마침') | Out-Null
            }
        }
        Start-Sleep -Milliseconds 500
    }
    if (-not $process.HasExited) { throw "설치 마법사 시간 초과 · 옵션 선택 $selected · 설치 시작 $installed" }
    if (-not $selected -or -not $installed -or $process.ExitCode -ne 0) {
        throw "설치 마법사 실행 실패 · 옵션 선택 $selected · 설치 시작 $installed · 종료 코드 $($process.ExitCode)"
    }
    if (-not (Test-Path -LiteralPath $link -PathType Leaf)) { throw "시작 메뉴 바로가기 파일 누락: $link" }
    $target = (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath
    if ($target -ne $app) { throw "시작 메뉴 바로가기 대상 불일치: $target" }
    Write-Host "PASS · 마법사에서 선택한 바로가기 생성: $link → $target"
}
finally {
    if (-not $process.HasExited) { $process.Kill() }
    $process.Dispose()
    if (Test-Path -LiteralPath $log) {
        Select-String -LiteralPath $log -Pattern 'startmenuicon', 'KHCA 2026.lnk', 'Successfully created the icon'
    }
}
