using System.Diagnostics;
using System.Text;

namespace Khcm.Desktop;

// 도움말 > 오류·의견 보내기. 프로그램은 메일을 보내지 않는다. 메일 쓰기 창을 열고 첨부할 파일을 한 폴더에
// 모아 줄 뿐이며, 보내는 것은 사용자가 내용을 확인하고 직접 한다(사용자 결정 2026-12-29).
internal sealed record FeedbackReport(bool IsError, string Message, string Tool)
{
    internal const string Address = "yuhyun1245@gmail.com";
    // Mail programs and browsers cut long links. The whole text always goes into the folder and to the clipboard.
    internal const int LinkLimit = 1800;

    internal string Subject => $"[KHCA {(IsError ? "오류" : "의견")}] {UpdateService.Current.DisplayName()} {Tool}".TrimEnd();

    internal static string Environment(int dpi)
    {
        var version = System.Environment.OSVersion.Version;
        var windows = version.Build >= 22000 ? "Windows 11" : $"Windows {version.Major}";
        return $"{Program.ProductName} {UpdateService.Current.DisplayName()} · {windows} ({version.Build}) · 배율 {dpi * 100 / 96}%";
    }

    internal string Body(int dpi) => $"{Message.Trim()}\r\n\r\n---\r\n{(Tool.Length > 0 ? $"분석 도구: {Tool}\r\n" : "")}{Environment(dpi)}";

    internal string MailLink(int dpi) => Link($"mailto:{Address}?subject={Uri.EscapeDataString(Subject)}&body=", Body(dpi));

    internal string GmailLink(int dpi) =>
        Link($"https://mail.google.com/mail/?view=cm&fs=1&to={Uri.EscapeDataString(Address)}&su={Uri.EscapeDataString(Subject)}&body=", Body(dpi));

    private static string Link(string start, string body)
    {
        var text = Uri.EscapeDataString(body);
        if (start.Length + text.Length <= LinkLimit) return start + text;
        const string note = "내용이 길어 복사해 두었습니다. 이 줄을 지우고 붙여 넣어 주세요(Ctrl+V).";
        return start + Uri.EscapeDataString(note);
    }

    internal bool Shortened(int dpi) => !MailLink(dpi).EndsWith(Uri.EscapeDataString(Body(dpi)), StringComparison.Ordinal) ||
        !GmailLink(dpi).EndsWith(Uri.EscapeDataString(Body(dpi)), StringComparison.Ordinal);

    // Returns the folder with the files to attach, or null when nothing was chosen.
    internal string? Collect(Bitmap? screen, string? project, string? errors, string? root = null)
    {
        if (screen is null && project is null && errors is null) return null;
        root ??= Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), Program.ProductName, "reports");
        var folder = Path.Combine(root, $"{DateTime.Now:yyyyMMdd-HHmmss}");
        Directory.CreateDirectory(folder);
        screen?.Save(Path.Combine(folder, "화면.png"), System.Drawing.Imaging.ImageFormat.Png);
        if (project is not null) File.Copy(project, Path.Combine(folder, Path.GetFileName(project)), overwrite: true);
        if (errors is not null) File.WriteAllText(Path.Combine(folder, "오류 기록.txt"), errors, new UTF8Encoding(true));
        return folder;
    }

    // The newest entries of errors.log, or null when the program has not recorded an error.
    internal static string? RecentErrors(string? path = null)
    {
        path ??= Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), Program.ProductName, "errors.log");
        try
        {
            if (!File.Exists(path)) return null;
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            file.Seek(-Math.Min(file.Length, 20_000), SeekOrigin.End);
            using var reader = new StreamReader(file, Encoding.UTF8);
            return reader.ReadToEnd() is { Length: > 0 } text ? text : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    internal static bool Open(string target)
    {
        try
        {
            using var started = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return true;
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException) { return false; }
    }
}
