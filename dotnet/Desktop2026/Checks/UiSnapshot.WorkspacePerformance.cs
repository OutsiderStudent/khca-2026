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
        var exportBuild = new List<double>();
        var exportWrite = new List<double>();
        var xlsxPath = Path.Combine(folder, "신호 분석지.xlsx");
        double Measure(Action action)
        {
            var elapsed = Stopwatch.StartNew();
            action();
            workspace.Update();
            return Math.Round(elapsed.Elapsed.TotalMilliseconds, 3);
        }

        async Task<double> MeasureAnalysis(ToolStripItem command)
        {
            if (!command.Enabled) throw new InvalidOperationException("분석 명령이 비활성인 상태에서 시간을 잴 수 없습니다.");
            var completed = new TaskCompletionSource();
            void EnabledChanged(object? sender, EventArgs args)
            {
                if (command.Enabled) completed.TrySetResult();
            }
            command.EnabledChanged += EnabledChanged;
            try
            {
                var elapsed = Stopwatch.StartNew();
                command.PerformClick();
                if (!command.Enabled) await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
                workspace.Update();
                return Math.Round(elapsed.Elapsed.TotalMilliseconds, 3);
            }
            finally { command.EnabledChanged -= EnabledChanged; }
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
        var tools = workspace.SnapshotTargets().Where(target => target.Name is nameof(ConnectorWindow) or nameof(WeavingWindow)).ToArray();
        var firstToolOpen = tools.Select(tool => Measure(tool.Open)).ToArray();
        var toolSwitch = new List<double>();
        for (var i = 0; i < 20; i++)
        {
            toolSwitch.Add(Measure(tools[i % tools.Length].Open));
            await Task.Yield();
        }
        workspace.ShowAnalysis(tabs[0]);
        var run = workspace.SnapshotCommand("분석 실행") ?? throw new InvalidOperationException("분석 실행 명령 없음");
        for (var i = 0; i < 5; i++)
        {
            analysis.Add(await MeasureAnalysis(run));
            export.Add(Measure(() =>
            {
                var elapsed = Stopwatch.StartNew();
                var sheet = ((SignalWindow)tabs[0]).BuildAnalysisSheet() ??
                    throw new InvalidOperationException("분석지 데이터 없음");
                exportBuild.Add(Math.Round(elapsed.Elapsed.TotalMilliseconds, 3));
                elapsed.Restart();
                XlsxSheetWriter.Write(sheet, xlsxPath);
                exportWrite.Add(Math.Round(elapsed.Elapsed.TotalMilliseconds, 3));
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
        var leakedComboLists = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var comboOrigins = new Dictionary<IntPtr, string>();
        for (var i = 0; i < 50; i++)
        {
            var previousLists = i == 0 ? NativeComboLists().Select(list => list.Handle).ToHashSet() : [];
            var elapsed = i == 0
                ? TraceComboCreation(comboOrigins, () => Measure(() => windows.ShowSignal(repeated)))
                : Measure(() => windows.ShowSignal(repeated));
            open.Add(elapsed);
            var active = workspace.ActiveAnalysis;
            if (active is null || active == tabs[0]) throw new InvalidOperationException("반복 열기 실패");
            var lists = i == 0 ? NativeComboLists().Where(list => !previousLists.Contains(list.Handle)).ToArray() : [];
            active.Close();
            if (!active.IsDisposed) throw new InvalidOperationException("반복 닫기 실패");
            await Task.Yield();
            foreach (var list in lists.Where(list => WorkspaceWindowExists(list.Handle)))
            {
                var source = comboOrigins.GetValueOrDefault(list.Handle, list.Source);
                leakedComboLists[source] = leakedComboLists.GetValueOrDefault(source) + 1;
            }
            if ((i + 1) % 10 == 0) Mark($"열고 닫기 {i + 1}/50회 완료");
        }
        var after = Memory();
        var windowsAfter = WindowClasses();
        var roundaboutOpen = new List<double>();
        var roundaboutFirstResult = new List<double>();
        var roundaboutFirstAnalysis = new List<double>();
        var roundaboutResultControlsOnOpen = new List<int>();
        var roundaboutFile = Path.Combine(folder, "합성 회전교차로 성능.khcm26");
        RoundaboutFiles.Write(roundaboutFile, RoundaboutExamples.Load(2));
        for (var i = 0; i < 10; i++)
        {
            roundaboutOpen.Add(Measure(() => windows.ShowRoundabout(roundaboutFile)));
            var active = workspace.ActiveAnalysis as RoundaboutWindow ??
                throw new InvalidOperationException("회전교차로 성능 검사 탭을 열 수 없습니다.");
            var roundaboutTabs = DesktopTheme.Descendants(active).OfType<TabControl>()
                .Single(tab => tab.TabPages.Count == 2 && tab.TabPages[1].Text == "분석 결과");
            roundaboutResultControlsOnOpen.Add(roundaboutTabs.TabPages[1].Controls.Count);
            if (i % 2 == 0)
                roundaboutFirstResult.Add(Measure(() => roundaboutTabs.SelectedIndex = 1));
            else
            {
                var calculate = workspace.SnapshotCommand("분석 실행") ??
                    throw new InvalidOperationException("회전교차로 분석 실행 명령이 없습니다.");
                roundaboutFirstAnalysis.Add(await MeasureAnalysis(calculate));
            }
            if (roundaboutTabs.SelectedIndex != 1 || roundaboutTabs.TabPages[1].Controls.Count != 1)
                throw new InvalidOperationException("회전교차로 결과 탭을 준비하지 못했습니다.");
            active.Close();
            if (!active.IsDisposed) throw new InvalidOperationException("회전교차로 성능 검사 탭 닫기 실패");
            await Task.Yield();
        }
        Mark("회전교차로 열기 10회, 첫 결과 탭과 첫 분석 각각 5회 완료");
        var signalFirstAnalysisByDocument = new List<double>();
        for (var i = 2; i <= 6; i++)
        {
            windows.ShowSignal(Path.Combine(folder, $"대안 {i}.khcm26"));
            workspace.Update();
            var active = workspace.ActiveAnalysis as SignalWindow;
            var calculate = workspace.SnapshotCommand("분석 실행");
            if (active is null || active == tabs[0] || calculate is null)
                throw new InvalidOperationException("처음 분석할 신호 대안을 열 수 없습니다.");
            signalFirstAnalysisByDocument.Add(await MeasureAnalysis(calculate));
            if (active.BuildAnalysisSheet() is null)
                throw new InvalidOperationException("신호 대안을 처음 분석한 뒤 분석지를 만들 수 없습니다.");
            active.Close();
            if (!active.IsDisposed) throw new InvalidOperationException("신호 대안 성능 검사 탭 닫기 실패");
            await Task.Yield();
        }
        Mark("프로세스 예열 후 처음 분석하는 신호 대안 5건 완료");
        const System.Reflection.BindingFlags privateInstance =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var readInput = typeof(SignalWindow).GetMethod("ReadInput", privateInstance) ??
            throw new InvalidOperationException("신호 입력 읽기 단계가 없습니다.");
        var showResult = typeof(SignalWindow).GetMethod("ShowResult", privateInstance) ??
            throw new InvalidOperationException("신호 결과 구성 단계가 없습니다.");
        var signalFirstReadInput = new List<double>();
        var signalFirstShowResult = new List<double>();
        var signalFirstUpdateWindow = new List<double>();
        for (var i = 7; i <= 11; i++)
        {
            windows.ShowSignal(Path.Combine(folder, $"대안 {i}.khcm26"));
            var active = workspace.ActiveAnalysis as SignalWindow ??
                throw new InvalidOperationException("단계별로 계측할 신호 대안이 없습니다.");
            workspace.Update();
            var elapsed = Stopwatch.StartNew();
            var liveInput = (SignalInput)readInput.Invoke(active, null)!;
            signalFirstReadInput.Add(Math.Round(elapsed.Elapsed.TotalMilliseconds, 3));
            var evaluated = SignalAnalysis.Calculate(liveInput);
            elapsed.Restart();
            showResult.Invoke(active, [liveInput, evaluated]);
            signalFirstShowResult.Add(Math.Round(elapsed.Elapsed.TotalMilliseconds, 3));
            elapsed.Restart();
            workspace.Update();
            signalFirstUpdateWindow.Add(Math.Round(elapsed.Elapsed.TotalMilliseconds, 3));
            if (active.BuildAnalysisSheet() is null)
                throw new InvalidOperationException("단계별 계측 뒤 신호 분석지를 만들 수 없습니다.");
            active.Close();
            if (!active.IsDisposed) throw new InvalidOperationException("단계별 계측용 신호 탭 닫기 실패");
            await Task.Yield();
        }
        Mark("신호 대안 5건 입력 읽기·표 구성·창 갱신 분리 계측 완료");
        var signalEngine = new List<double>(200);
        for (var i = 0; i < 225; i++)
        {
            var start = Stopwatch.GetTimestamp();
            var result = SignalAnalysis.Calculate(input);
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (result.Delay is not { } delay || !double.IsFinite(delay) || result.Los is null)
                throw new InvalidOperationException("신호 계산 엔진의 성능 예제 결과를 확인하지 못했습니다.");
            if (i >= 25) signalEngine.Add(Math.Round(elapsed, 4));
        }
        Mark("같은 6지 입력의 계산 엔진 예열 25회 후 200회 완료");
        File.WriteAllText(Path.Combine(folder, "tool-switch.json"), JsonSerializer.Serialize(
            new { firstToolOpen, toolSwitch }, new JsonSerializerOptions { WriteIndented = true }));
        File.WriteAllText(Path.Combine(folder, "workspace-performance.json"), JsonSerializer.Serialize(new
        {
            mainTabMs = mainTab, innerTabMs = innerTab, openMs = open, analysisMs = analysis,
            signalFirstAnalysisByDocumentMs = signalFirstAnalysisByDocument,
            signalEngineMs = signalEngine, signalFirstReadInputMs = signalFirstReadInput,
            signalFirstShowResultMs = signalFirstShowResult, signalFirstUpdateWindowMs = signalFirstUpdateWindow,
            xlsxMs = export, xlsxBuildMs = exportBuild, xlsxWriteMs = exportWrite,
            xlsxBytes = new FileInfo(xlsxPath).Length, before, after, windowsBefore, windowsAfter, leakedComboLists, iterations = 50,
            roundaboutOpenMs = roundaboutOpen, roundaboutFirstResultMs = roundaboutFirstResult,
            roundaboutFirstAnalysisMs = roundaboutFirstAnalysis, roundaboutResultControlsOnOpen,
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

    private static List<(IntPtr Handle, string Source)> NativeComboLists()
    {
        var lists = new Dictionary<IntPtr, string>();
        var owners = new List<IntPtr>();
        bool Record(IntPtr window, IntPtr _)
        {
            if (Control.FromHandle(window) is ComboBox combo)
            {
                var info = new WorkspaceComboInfo { Size = Marshal.SizeOf<WorkspaceComboInfo>() };
                if (WorkspaceComboInfoFor(window, ref info) && info.List != IntPtr.Zero)
                    lists[info.List] = $"{combo.GetType().Name} / {combo.AccessibleName ?? combo.Name}";
            }
            else
            {
                var name = new System.Text.StringBuilder(64);
                GetClassName(window, name, name.Capacity);
                if (name.ToString() == "ComboLBox") owners.Add(window);
            }
            return true;
        }
        EnumThreadWindows(GetCurrentThreadId(), (window, parameter) =>
        {
            Record(window, parameter);
            EnumChildWindows(window, Record, parameter);
            return true;
        }, IntPtr.Zero);
        return owners.Select(handle => (handle, lists.GetValueOrDefault(handle, "이미 연결이 끊긴 목록"))).ToList();
    }

    private static async Task TraceWorkspaceResources(AnalysisWindows windows, string folder, string? path)
    {
        if (path is null || !File.Exists(path)) throw new ArgumentException("합성 신호 검증 파일이 필요합니다.");
        var project = Path.Combine(Directory.CreateTempSubdirectory("khca-resource-check-").FullName, "합성 6지.khcm26");
        SignalFiles.Write(project, SignalFiles.ReadForAnalysis(path));
        var existing = NativeComboLists().Select(list => list.Handle).ToHashSet();
        var origins = new Dictionary<IntPtr, string>();
        TraceComboCreation(origins, () =>
        {
            windows.ShowSignal(project);
            return 0;
        });
        var workspace = (WorkspaceWindow)windows.MainForm!;
        var active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("계측할 신호교차로가 열리지 않았습니다.");
        var created = NativeComboLists().Where(list => !existing.Contains(list.Handle)).ToArray();
        active.Close();
        if (!active.IsDisposed) throw new InvalidOperationException("계측할 신호교차로가 닫히지 않았습니다.");
        await Task.Yield();
        var remaining = created.Where(list => WorkspaceWindowExists(list.Handle))
            .Select(list => new { Owner = list.Source, Creation = origins.GetValueOrDefault(list.Handle, "생성 위치 미확인") })
            .ToArray();
        File.WriteAllText(Path.Combine(folder, "remaining-combo-lists.json"),
            JsonSerializer.Serialize(remaining, new JsonSerializerOptions { WriteIndented = true }));
        if (remaining.Length != 0)
            throw new InvalidOperationException($"신호 문서를 닫은 뒤 콤보 목록 {remaining.Length}개가 남았습니다.");
    }

    // During a single diagnostic open, attribute lists at creation time, before a parent handle can be recreated.
    private static double TraceComboCreation(Dictionary<IntPtr, string> origins, Func<double> open)
    {
        const int createWindow = 3, cbt = 5;
        var className = new System.Text.StringBuilder(32);
        WorkspaceCreateHook callback = (code, window, details) =>
        {
            if (code == createWindow &&
                GetClassName(window, className, className.Capacity) > 0 && className.ToString() == "ComboLBox")
            {
                var callsite = new StackTrace().GetFrames().Skip(1).Take(48)
                    .Select(frame => frame.GetMethod()).Where(method => method is not null)
                    .Select(method => $"{method!.DeclaringType?.Name}.{method.Name}");
                origins[window] = string.Join(" → ", callsite);
            }
            return ContinueWorkspaceHook(IntPtr.Zero, code, window, details);
        };
        var hook = InstallWorkspaceHook(cbt, callback, IntPtr.Zero, GetCurrentThreadId());
        try { return open(); }
        finally
        {
            if (hook != IntPtr.Zero) RemoveWorkspaceHook(hook);
            GC.KeepAlive(callback);
        }
    }

    private delegate IntPtr WorkspaceCreateHook(int code, IntPtr window, IntPtr details);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    private static extern IntPtr InstallWorkspaceHook(int kind, WorkspaceCreateHook procedure, IntPtr module, uint thread);

    [DllImport("user32.dll", EntryPoint = "CallNextHookEx")]
    private static extern IntPtr ContinueWorkspaceHook(IntPtr hook, int code, IntPtr window, IntPtr details);

    [DllImport("user32.dll", EntryPoint = "UnhookWindowsHookEx")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWorkspaceHook(IntPtr hook);

    [StructLayout(LayoutKind.Sequential)]
    private struct WorkspaceComboInfo
    {
        public int Size;
        public Rectangle Item, Button;
        public uint ButtonState;
        public IntPtr Combo, Edit, List;
    }

    [DllImport("user32.dll", EntryPoint = "GetComboBoxInfo")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WorkspaceComboInfoFor(IntPtr window, ref WorkspaceComboInfo info);

    [DllImport("user32.dll", EntryPoint = "IsWindow")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WorkspaceWindowExists(IntPtr window);

    [DllImport("user32.dll", EntryPoint = "GetGuiResources")]
    private static extern uint WorkspaceGuiResources(IntPtr process, uint flags);
}
