using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static async Task MeasureWorkspace(AnalysisWindows windows, WorkspaceWindow workspace, string folder, string? path)
    {
        if (path is null || !File.Exists(path)) throw new ArgumentException("합성 신호 검증 파일이 필요합니다.");
        var progress = Path.Combine(folder, "workspace-progress.txt");
        void Mark(string message) => File.AppendAllText(progress, $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}");
        Mark("입력 읽기");
        var tabs = new List<Form>();
        var input = SignalFiles.ReadForAnalysis(path);
        for (var i = 0; i < 11; i++)
        {
            var copy = Path.Combine(folder, $"대안 {i + 1}.khcm26");
            SignalFiles.Write(copy, input with { Name = $"합성 {input.Approaches.Count}지 대안 {i + 1}" });
            windows.ShowSignal(copy);
            tabs.Add(workspace.ActiveAnalysis ?? throw new InvalidOperationException("신호 작업 창 없음"));
        }
        if (tabs.Distinct().Count() != tabs.Count)
            throw new InvalidOperationException("대안별 작업 탭이 열리지 않았습니다.");

        Mark("대안 11개 열기 완료");
        workspace.ShowAnalysis(tabs[0]);
        workspace.Update();
        var open = new List<double>();
        var mainTab = new List<double>();
        var innerTab = new List<double>();
        var analysis = new List<double>();
        var export = new List<double>();
        double Measure(Action action)
        {
            var elapsed = Stopwatch.StartNew();
            action();
            workspace.Update();
            return Math.Round(elapsed.Elapsed.TotalMilliseconds, 3);
        }

        var signalTabs = DesktopTheme.Descendants(tabs[0]).OfType<TabControl>()
            .First(tab => tab.Visible && tab.TabPages.Count > 1);
        for (var i = 0; i < 20; i++)
        {
            var next = tabs[(i + 1) % tabs.Count];
            mainTab.Add(Measure(() => workspace.ShowAnalysis(next)));
            if (workspace.ActiveAnalysis != next) throw new InvalidOperationException("선택한 작업 탭이 열리지 않았습니다.");
            await Task.Yield();
        }
        workspace.ShowAnalysis(tabs[0]);
        for (var i = 0; i < 20; i++)
        {
            var index = (i + 1) % 2;
            innerTab.Add(Measure(() => signalTabs.SelectedIndex = index));
            if (signalTabs.SelectedIndex != index) throw new InvalidOperationException("하위 탭이 전환되지 않았습니다.");
            await Task.Yield();
        }
        Mark("작업 탭·하위 탭 전환 각각 20회 완료");
        var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령 없음");
        for (var i = 0; i < 5; i++)
        {
            analysis.Add(Measure(run.PerformClick));
            export.Add(Measure(() =>
            {
                var sheet = ((SignalWindow)tabs[0]).BuildAnalysisSheet() ??
                    throw new InvalidOperationException("분석지 데이터 없음");
                XlsxSheetWriter.Write(sheet, Path.Combine(folder, "신호 분석지.xlsx"));
            }));
        }
        Mark("분석·Excel 내보내기 각각 5회 완료");
        foreach (var tab in tabs.Skip(1)) tab.Close();
        await Task.Yield();
        using var process = Process.GetCurrentProcess();
        object Memory()
        {
            process.Refresh();
            return new { workingSetBytes = process.WorkingSet64, handles = process.HandleCount,
                gdi = WorkspaceGuiResources(process.Handle, 0), user = WorkspaceGuiResources(process.Handle, 1) };
        }
        // Two warm-up opens let WinForms create shared menu, fonts and toolbar resources.
        var repeated = Path.Combine(folder, "대안 2.khcm26");
        for (var i = 0; i < 2; i++)
        {
            windows.ShowSignal(repeated);
            workspace.ActiveAnalysis?.Close();
        }
        await Task.Yield();
        var before = Memory();
        var windowsBefore = WindowClasses();
        for (var i = 0; i < 50; i++)
        {
            open.Add(Measure(() => windows.ShowSignal(repeated)));
            var active = workspace.ActiveAnalysis;
            if (active is null || active == tabs[0]) throw new InvalidOperationException("반복 열기 실패");
            active.Close();
            if (!active.IsDisposed) throw new InvalidOperationException("반복 닫기 실패");
            await Task.Yield();
            if ((i + 1) % 10 == 0) Mark($"열고 닫기 {i + 1}/50회 완료");
        }
        var after = Memory();
        var windowsAfter = WindowClasses();
        File.WriteAllText(Path.Combine(folder, "workspace-performance.json"), JsonSerializer.Serialize(new
        {
            mainTabMs = mainTab, innerTabMs = innerTab, openMs = open, analysisMs = analysis,
            xlsxMs = export, before, after, windowsBefore, windowsAfter, iterations = 50,
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static SortedDictionary<string, int> WindowClasses()
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        bool Record(IntPtr window, IntPtr _)
        {
            var name = new System.Text.StringBuilder(128);
            if (GetClassName(window, name, name.Capacity) > 0)
            {
                var key = name.ToString();
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }
            return true;
        }
        EnumThreadWindows(GetCurrentThreadId(), (window, parameter) =>
        {
            Record(window, parameter);
            EnumChildWindows(window, Record, parameter);
            return true;
        }, IntPtr.Zero);
        return counts;
    }

    [DllImport("user32.dll", EntryPoint = "GetGuiResources")]
    private static extern uint WorkspaceGuiResources(IntPtr process, uint flags);
}
