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
            Require(SaveLocation.Folder == opened, "같은 부팅에서 최근 경로가 유지되지 않았습니다.");
            Console.WriteLine("PASS · 같은 부팅에서 앱 재실행");
            return;
        }
        Directory.CreateDirectory(saved);
        Directory.CreateDirectory(opened);
        AppSettings.Set(SaveLocation.Setting, "");
        Require(SaveLocation.Folder == Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "바탕화면 기본값");
        var saveFile = Path.Combine(saved, "분석.khca26");
        File.WriteAllText(saveFile, "합성 저장 경로 검사");
        SaveLocation.RememberFile(saveFile);
        Require(SaveLocation.Folder == saved, "저장 성공 후 최근 경로");
        var current = AppSettings.Get(SaveLocation.Setting)!;
        var boot = long.Parse(current.Split('|')[0], System.Globalization.CultureInfo.InvariantCulture);
        Require(SaveLocation.Read(current, boot + 3 * TimeSpan.TicksPerSecond, Directory.Exists) == saved, "부팅 시각 오차");
        AppSettings.Set(SaveLocation.Setting, SaveLocation.Encode(boot - TimeSpan.TicksPerMinute, saved));
        SaveLocation.Initialize();
        Require(AppSettings.Get(SaveLocation.Setting) == "" && SaveLocation.Folder == SaveLocation.Desktop, "재부팅 초기화");
        AppSettings.Set(SaveLocation.Setting, SaveLocation.Encode(boot, Path.Combine(folder, "없는 폴더")));
        Require(SaveLocation.Folder == SaveLocation.Desktop && AppSettings.Get(SaveLocation.Setting) == "", "폴더가 없을 때 초기화");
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
        Console.WriteLine("PASS · 기본 폴더, 저장·열기, 부팅, 접근할 수 없는 폴더, 저장 대화상자 7개");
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
