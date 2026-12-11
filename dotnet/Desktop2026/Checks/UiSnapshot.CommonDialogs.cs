using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CaptureHelpDialogs(MenuStrip menu, string folder, StringBuilder log, Size size)
    {
        var help = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "도움말");
        foreach (var (text, key) in new[] { ("단축키 안내", "shortcuts"), ("버전 정보", "about") })
        {
            var command = help.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == text);
            if (!Modal<AppMessage.MessageDialog>(command.PerformClick,
                dialog => Save(dialog, folder, $"workspace-{key}-{size.Width}x{size.Height}", log, includePopups: true),
                DialogResult.OK))
                log.AppendLine($"미실행 · {text} 대화상자를 열지 못했습니다.");
        }
        var licenses = help.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == "제3자 고지 (라이선스)");
        if (!Modal<LicenseNoticeDialog>(licenses.PerformClick, dialog =>
        {
            if (DesktopTheme.Descendants(dialog).OfType<RichTextBox>().SingleOrDefault() is not { ReadOnly: true, TextLength: > 0 })
                throw new InvalidOperationException("라이선스 고지가 읽기 전용으로 표시되지 않았습니다.");
            Save(dialog, folder, $"workspace-licenses-{size.Width}x{size.Height}", log, includePopups: true);
        }, DialogResult.OK))
            log.AppendLine("미실행 · 제3자 고지 대화상자를 열지 못했습니다.");
    }

    private static void CaptureNativeFileDialogs(WorkspaceWindow workspace, string folder, StringBuilder log, Size size,
        System.Windows.Forms.Timer? dialogCloser)
    {
        foreach (var (text, key) in new[] { ("파일 열기", "open"), ("저장", "save"), ("다른 이름으로 저장", "save-as") })
        {
            var command = workspace.SnapshotCommand(text);
            if (command is not { Enabled: true })
            {
                log.AppendLine($"미실행 · {text} 명령이 비활성입니다.");
                continue;
            }
            var captured = false;
            Exception? failure = null;
            var timeout = Stopwatch.StartNew();
            using var watcher = new System.Windows.Forms.Timer { Interval = 100 };
            watcher.Tick += (_, _) =>
            {
                var window = GetForegroundWindow();
                GetWindowThreadProcessId(window, out var process);
                var type = new StringBuilder(32);
                GetClassName(window, type, type.Capacity);
                if (process != Environment.ProcessId || type.ToString() != "#32770" || !GetDialogBounds(window, out var native))
                {
                    if (timeout.ElapsedMilliseconds < 2500) return;
                    // Windows can leave a system file picker behind another window. Close it without
                    // taking a screenshot so the intentional modal cannot stall the rest of the review.
                    if (ScreenCaptureGuard.FindVisibleNativeDialog() is { } hidden && hidden != IntPtr.Zero)
                    {
                        watcher.Stop();
                        failure = new InvalidOperationException("파일 대화상자를 전경에 표시하지 못했습니다.");
                        SendMessage(hidden, 0x0111, 2, IntPtr.Zero);
                    }
                    return;
                }
                watcher.Stop();
                try
                {
                    var bounds = Rectangle.FromLTRB(native.Left, native.Top, native.Right, native.Bottom);
                    ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, expectedNative: window);
                    if (!Screen.FromHandle(window).Bounds.Contains(bounds))
                        throw new InvalidOperationException("파일 대화상자가 캡처 화면을 벗어납니다.");
                    using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                    using var graphics = Graphics.FromImage(bitmap);
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                    var photo = $"workspace-{key}-dialog-{size.Width}x{size.Height}";
                    bitmap.Save(Path.Combine(folder, photo + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                    log.AppendLine("저장 " + photo);
                    captured = true;
                }
                catch (Exception error) { failure = error; }
                finally { SendMessage(window, 0x0111, 2, IntPtr.Zero); }
            };
            var wasRunning = dialogCloser is { Enabled: true };
            dialogCloser?.Stop();
            try
            {
                watcher.Start();
                command.PerformClick();
            }
            finally
            {
                watcher.Stop();
                if (wasRunning) dialogCloser?.Start();
            }
            if (failure is not null) log.AppendLine($"캡처 중 관찰 · {text}: {failure.Message}");
            else if (!captured) log.AppendLine($"미실행 · {text} 파일 대화상자가 열리지 않았습니다.");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DialogBounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", EntryPoint = "GetWindowRect")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDialogBounds(IntPtr window, out DialogBounds bounds);
}
