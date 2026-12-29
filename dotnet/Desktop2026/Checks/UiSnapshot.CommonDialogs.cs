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
        CheckFeedbackReport(folder);
        var feedback = help.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == "오류·의견 보내기");
        if (!Modal<FeedbackDialog>(feedback.PerformClick, dialog =>
        {
            DesktopTheme.Descendants(dialog).OfType<TextBox>().Single().Text = "분석 실행을 누르면 결과가 나오지 않습니다.";
            Save(dialog, folder, $"workspace-feedback-{size.Width}x{size.Height}", log, includePopups: true);
        }, DialogResult.Cancel))
            log.AppendLine("미실행 · 오류·의견 보내기 대화상자를 열지 못했습니다.");
    }

    // The links must carry the whole text, or say that it was copied, and the folder must hold what was chosen.
    private static void CheckFeedbackReport(string folder)
    {
        void Require(bool condition, string what) { if (!condition) throw new InvalidOperationException($"오류·의견 보내기: {what}"); }
        const string text = "좌회전 1&2차로 50% + 결과가\r\n#다릅니다?";
        var report = new FeedbackReport(true, text, "신호교차로");
        foreach (var link in new[] { report.MailLink(96), report.GmailLink(96) })
        {
            Require(link.Contains(FeedbackReport.Address) || link.Contains(Uri.EscapeDataString(FeedbackReport.Address)), "받는 사람이 다릅니다.");
            Require(Uri.UnescapeDataString(link[(link.IndexOf("body=", StringComparison.Ordinal) + 5)..]) == report.Body(96), "메일 내용이 다릅니다.");
        }
        Require(report.Subject.StartsWith("[KHCA 오류]", StringComparison.Ordinal), "제목이 다릅니다.");
        var tooLong = new FeedbackReport(false, new string('가', 3000), "");
        Require(tooLong.Shortened(96) && tooLong.MailLink(96).Length <= FeedbackReport.LinkLimit, "긴 내용의 주소가 줄지 않았습니다.");
        var root = Path.Combine(folder, "feedback-check");
        using var picture = new Bitmap(4, 4);
        Require(report.Collect(null, null, null, root) is null, "고르지 않은 파일의 폴더를 만들었습니다.");
        var made = report.Collect(picture, null, "기록", root)!;
        Require(Directory.GetFiles(made).Select(Path.GetFileName).Order(StringComparer.Ordinal).SequenceEqual(new[] { "오류 기록.txt", "화면.png" }), "첨부할 파일이 다릅니다.");
        Directory.Delete(root, recursive: true);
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
                    if (ScreenCaptureGuard.FindVisibleFilePicker() is { } hidden && hidden != IntPtr.Zero)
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
