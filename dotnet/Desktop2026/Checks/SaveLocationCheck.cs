using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Khcm.Desktop;

internal static class SaveLocationCheck
{
    internal static void Run(string folder, bool verifyRestart)
    {
        Directory.CreateDirectory(folder);
        var saved = Path.Combine(folder, "최근 저장");
        var opened = Path.Combine(folder, "최근 열기");
        if (verifyRestart)
        {
            Require(SaveLocation.Folder == opened, "같은 로그온 세션에서 최근 경로가 유지되지 않았습니다.");
            Console.WriteLine("PASS · 같은 로그온 세션에서 앱 재실행");
            return;
        }
        Directory.CreateDirectory(saved);
        Directory.CreateDirectory(opened);
        SaveLocation.Clear();
        AppSettings.Set(SaveLocation.Setting, "123|" + saved);
        SaveLocation.Initialize();
        Require(AppSettings.Get(SaveLocation.Setting) == "", "이전 설정 값 정리");
        Require(SaveLocation.Folder == SaveLocation.Desktop, "바탕화면 기본값");
        var saveFile = Path.Combine(saved, "분석.khca26");
        File.WriteAllText(saveFile, "합성 저장 경로 검사");
        SaveLocation.RememberFile(saveFile);
        Require(SaveLocation.Folder == saved, "저장 성공 후 최근 경로");
        using (var session = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(SaveLocation.SessionKey, writable: true))
        {
            Require(session is not null, "세션 키 생성");
            var volatileKey = false;
            try { session!.CreateSubKey("probe", writable: true, Microsoft.Win32.RegistryOptions.None)?.Dispose(); session.DeleteSubKey("probe", false); }
            catch (IOException) { volatileKey = true; } // 휘발성 키 아래에는 비휘발성 하위 키를 만들 수 없습니다.
            Require(volatileKey, "최근 경로 키가 휘발성(로그오프·종료 시 삭제)이 아닙니다.");
        }
        SaveLocation.Clear();
        Require(SaveLocation.Folder == SaveLocation.Desktop, "종료·로그오프 후 초기화");
        SaveLocation.RememberFolder(Path.Combine(folder, "없는 폴더"));
        Require(SaveLocation.Folder == SaveLocation.Desktop, "없는 폴더는 기억하지 않음");
        SaveLocation.RememberFolder(saved);
        Directory.Delete(saved, recursive: true);
        Require(SaveLocation.Folder == SaveLocation.Desktop, "폴더가 사라지면 바탕화면");
        RecentFiles.AddOpened(Path.Combine(opened, "분석.khcs"));
        Require(SaveLocation.Folder == opened, "파일 열기 후 최근 경로");

        using var owner = new Form { Text = "KHCA 파일 대화상자 검증", StartPosition = FormStartPosition.CenterScreen };
        owner.Show();
        owner.Activate();
        foreach (var (name, filter, extension) in new[]
        {
            ("save", Program.SaveProjectFilter, "khca26"),
            ("save-as", Program.SaveProjectFilter, "khca26"),
            ("xlsx", AnalysisSheetExport.Filter, "xlsx"),
            ("pdf", AnalysisSheetExport.Filter, "pdf"),
            ("csv", "CSV|*.csv", "csv"),
            ("khcs", "2026 KHCS 파일|*.khcs", "khcs"),
        })
        {
            var title = $"KHCA 경로 검사 · {name}";
            using var dialog = SaveLocation.CreateDialog(filter, extension, "시설 분석");
            dialog.Title = title;
            if (extension == "pdf") dialog.FilterIndex = 2;
            Require(dialog.InitialDirectory == opened, $"초기 폴더 {name}");
            Capture(owner, dialog, title, Path.Combine(folder, name + ".png"));
        }
        using var batch = SaveLocation.CreateBatchDialog("일괄 분석");
        Require(batch.InitialDirectory == opened, "일괄 분석 시작 폴더");
        Capture(owner, batch, batch.Description, Path.Combine(folder, "batch.png"));
        Require(SaveLocation.Folder == opened, "취소 후 최근 경로 보존");
        Console.WriteLine("PASS · 기본 폴더, 저장·열기, 휘발성 세션 키, 접근할 수 없는 폴더, 저장 대화상자 7개");
    }

    private static void Capture(Form owner, CommonDialog dialog, string title, string target)
    {
        Exception? failure = null;
        var elapsed = Stopwatch.StartNew();
        var ready = 0;
        using var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (_, _) =>
        {
            var window = FindWindow("#32770", title);
            if (window == IntPtr.Zero && elapsed.ElapsedMilliseconds < 5000) return;
            if (window == IntPtr.Zero) window = ScreenCaptureGuard.FindVisibleFilePicker();
            if (window == IntPtr.Zero) return;
            if (GetForegroundWindow() != window && elapsed.ElapsedMilliseconds < 5000)
            {
                SetForegroundWindow(window);
                ready = 0;
                return;
            }
            if (++ready < 3) return;
            timer.Stop();
            try
            {
                Require(GetForegroundWindow() == window && GetWindowRect(window, out _), title);
                GetWindowRect(window, out var rect);
                var bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
                ScreenCaptureGuard.RequireNoUnexpectedDialog(bounds, expectedNative: window);
                using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                bitmap.Save(target, System.Drawing.Imaging.ImageFormat.Png);
            }
            catch (Exception error) { failure = error; }
            finally { SendMessage(window, 0x0111, 2, IntPtr.Zero); }
        };
        timer.Start();
        dialog.ShowDialog(owner);
        timer.Stop();
        if (failure is not null) throw failure;
        Require(File.Exists(target), $"캡처 {title}");
    }

    private static void Require(bool condition, string text)
    {
        if (!condition) throw new InvalidOperationException(text);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string title);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wparam, IntPtr lparam);
}
