using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Khcm.Edition2026;

internal static class Program
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const string ReportName = "KHCA-beta-windows-x64-log.txt";
    private static readonly string BaseDirectory = AppContext.BaseDirectory;
    private static readonly string Fixtures = Path.Combine(BaseDirectory, "Fixtures");

    [STAThread]
    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        var report = Path.Combine(BaseDirectory, ReportName);
        using var log = new StreamWriter(report, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)) { AutoFlush = true };
        void Log(string line) { Console.WriteLine(line); log.WriteLine(line); }

        var passed = 0;
        var failed = 0;
        void Test(string label, Action action)
        {
            Log($"[RUN] {label}");
            try
            {
                action();
                passed++;
                Log($"[PASS] {label}");
            }
            catch (Exception error)
            {
                failed++;
                Log($"[FAIL] {label}\n{(error is TargetInvocationException { InnerException: { } cause } ? cause : error)}");
            }
        }

        try
        {
            RequireNativeWindows();
            Log($"{RuntimeInformation.OSDescription} | OS {RuntimeInformation.OSArchitecture} | process {RuntimeInformation.ProcessArchitecture}");
            foreach (var binary in new[] { "KHCA-2026.exe", "KHCA-2026.dll", "Edition2026.dll", "SignalDesktopCheck.dll" })
            {
                using var stream = File.OpenRead(Path.Combine(BaseDirectory, binary));
                Log($"{binary} SHA-256 {Convert.ToHexString(SHA256.HashData(stream))}");
            }

            var scratch = Directory.CreateTempSubdirectory("KHCA-beta-");
            try
            {
                Test("KHCA-2026.exe 실행 및 기본 창", CheckStandaloneStartup);
                Test("14개 장 수치 및 파일 왕복 회귀 검사", () => RunNumericalRegression(log));
                Test("제8장 신호교차로 Windows 화면 시나리오", () => RunSignalRegression(log));

                // Match the production desktop culture for the input and output controls.
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ko-KR");
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                ApplicationConfiguration.Initialize();
                var assembly = Assembly.LoadFrom(Path.Combine(BaseDirectory, "KHCA-2026.dll"));
                var contextType = assembly.GetType("Khcm.Desktop.AnalysisWindows", throwOnError: true)!;
                Test("빈 시작 화면 및 분석 목록 전환", () => CheckWorkspace(contextType));

                string Fixture(string module, string name) => Path.Combine(Fixtures, module, name);
                void Chapter<T>(int chapter, string module, string fixture, Action<string, T>? export)
                {
                    Test($"제{chapter}장 {module} / {fixture}", () =>
                    {
                        var source = Fixture(module, fixture);
                        if (export is null)
                        {
                            source = Path.Combine(scratch.FullName, "corridor-example.khcm26");
                            CorridorFiles.Write(source, CorridorExamples.Load(1));
                        }
                        CheckWindow(contextType, module, source, scratch.FullName, export);
                    });
                }

                Chapter<HighwayInput>(2, "Highway", "example-1.khcs", HighwayFiles.WriteOfficial);
                Chapter<HighwayInput>(2, "Highway", "example-3.khcs", HighwayFiles.WriteOfficial);
                Chapter<HighwayInput>(2, "Highway", "example-5.khcs", HighwayFiles.WriteOfficial);
                Chapter<ConnectorInput>(3, "Connector", "example-1.khcs", ConnectorFiles.WriteOfficial);
                Chapter<WeavingInput>(4, "Weaving", "examples-example-1.khcs", WeavingFiles.WriteOfficial);
                Chapter<CorridorInput>(5, "Corridor", "example-1.khcm26", null);
                Chapter<MultilaneInput>(6, "Multilane", "example-1.khcs", MultilaneFiles.WriteOfficial);
                Chapter<TwoLaneInput>(7, "TwoLane", "base-0.khcs", TwoLaneFiles.WriteOfficial);
                Chapter<DiamondInput>(9, "Diamond", "route-all.khcs", (path, input) => DiamondFiles.WriteOfficial(path, input));
                Chapter<UnsignalizedInput>(10, "Unsignalized", "unsignalized-export-1.khcs",
                    (path, input) => UnsignalizedFiles.WriteOfficial(path, input));
                Chapter<RoundaboutInput>(11, "Roundabout", "manual-example-1.khcs", RoundaboutFiles.WriteOfficial);
                Chapter<ArterialInput>(12, "Arterial", "example-1.khcs", ArterialFiles.WriteOfficial);
                Chapter<PedestrianInput>(13, "Pedestrian", "example-1.khcs", PedestrianFiles.WriteOfficial);
                Chapter<BicycleInput>(14, "Bicycle", "example-1.khcs", BicycleFiles.WriteOfficial);
                Chapter<TransitInput>(15, "Transit", "route-manual.khcs", TransitFiles.WriteOfficial);
            }
            finally { scratch.Delete(recursive: true); }
        }
        catch (Exception error)
        {
            failed++;
            Log($"[FAIL] 실행 환경 또는 검증 도구 초기화\n{error}");
        }

        Log($"[SUMMARY] {passed} passed / {failed} failed");
        Log($"결과 파일: {ReportName}");
        return failed == 0 ? 0 : 1;
    }

    private static void RequireNativeWindows()
    {
        Check(OperatingSystem.IsWindows() && RuntimeInformation.OSArchitecture == Architecture.X64 &&
            RuntimeInformation.ProcessArchitecture == Architecture.X64, "실제 Windows x64 환경이 필요합니다.");
        var ntdll = NativeLibrary.Load("ntdll.dll");
        try { Check(!NativeLibrary.TryGetExport(ntdll, "wine_get_version", out _), "Wine은 실제 Windows 검증 범위에서 제외합니다."); }
        finally { NativeLibrary.Free(ntdll); }
    }

    private static void CheckStandaloneStartup()
    {
        using var app = Start("KHCA-2026.exe", redirect: false);
        try
        {
            Check(app.WaitForInputIdle(30_000), "30초 이내에 앱의 메시지 루프가 시작되지 않았습니다.");
            for (var elapsed = 0; elapsed < 3000; elapsed += 100)
            {
                app.Refresh();
                if (app.HasExited || app.MainWindowHandle != IntPtr.Zero) break;
                Thread.Sleep(100);
            }
            Check(!app.HasExited && app.MainWindowTitle.Contains("KHCA 2026", StringComparison.Ordinal), "KHCA 기본 창을 찾을 수 없습니다.");
            Check(app.CloseMainWindow() && app.WaitForExit(10_000) && app.ExitCode == 0, "기본 창이 정상 종료되지 않았습니다.");
        }
        finally
        {
            if (!app.HasExited) app.Kill(entireProcessTree: true);
        }
    }

    private static void RunNumericalRegression(TextWriter log)
    {
        var originalOutput = Console.Out;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Console.SetOut(log);
            Assembly.LoadFrom(Path.Combine(BaseDirectory, "Verification2026.dll")).EntryPoint!.Invoke(null, [Array.Empty<string>()]);
        }
        finally { Console.SetOut(originalOutput); }
    }

    private static void RunSignalRegression(TextWriter log)
    {
        using var process = Start("SignalDesktopCheck.exe", redirect: true, "--require-native-windows-x64");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(300_000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            log.Write(output.GetAwaiter().GetResult());
            throw new TimeoutException("신호교차로 화면 검사가 5분 내에 종료되지 않았습니다.");
        }
        var stdout = output.GetAwaiter().GetResult();
        log.Write(stdout);
        log.Write(errors.GetAwaiter().GetResult());
        Check(process.ExitCode == 0 && stdout.Split('\n').Count(line => line.TrimEnd().EndsWith("passed", StringComparison.Ordinal)) == 76,
            "신호교차로 화면 검사 76건의 통과 로그를 확인하세요.");
    }

    private static Process Start(string file, bool redirect, params string[] args)
    {
        var start = new ProcessStartInfo(Path.Combine(BaseDirectory, file))
        {
            WorkingDirectory = BaseDirectory, UseShellExecute = false,
            RedirectStandardOutput = redirect, RedirectStandardError = redirect, CreateNoWindow = redirect,
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        return Process.Start(start) ?? throw new InvalidOperationException($"{file} 실행 실패");
    }

    private static void CheckWindow<T>(Type contextType, string module, string source, string scratch, Action<string, T>? export)
    {
        Check(File.Exists(source), $"검증 입력 파일 없음: {source}");
        var key = module + "-" + Path.GetFileNameWithoutExtension(source);
        var project = Path.Combine(scratch, key + ".khcm26");
        var exchange = Path.Combine(scratch, key + ".khcs");
        const string editedName = "KHCA Windows beta check";

        void Open(string path, Action<Form> inspect)
        {
            var previouslyOpen = Application.OpenForms.Cast<Form>().ToHashSet();
            using var context = (ApplicationContext)Activator.CreateInstance(contextType, nonPublic: true)!;
            try
            {
                contextType.GetMethod("Start", Members)!.Invoke(context, [path]);
                Application.DoEvents();
                var form = ActiveAnalysis(context.MainForm!) ?? throw new InvalidOperationException("파일의 분석 화면을 찾지 못했습니다.");
                Check(form.GetType().Name == module + "Window", $"파일이 {form.GetType().Name}에서 열렸습니다.");
                inspect(form);
            }
            finally
            {
                foreach (var form in Application.OpenForms.Cast<Form>().Where(window => !previouslyOpen.Contains(window)).ToArray())
                    form.Dispose();
            }
        }

        string[]? results = null;
        Open(source, form =>
        {
            SetName(form, module, editedName);
            results = Run(form, module);
            form.GetType().GetField("path", Members)!.SetValue(form, project);
            Command(form, "저장");
            Check(File.Exists(project) && new FileInfo(project).Length > 0, "자체 프로젝트 저장 실패");
        });
        Open(project, form =>
        {
            Check(ReadName(form, module) == editedName, "편집한 이름이 재열기에서 보존되지 않았습니다.");
            Check(Run(form, module).SequenceEqual(results!), "저장 전후 화면의 분석 결과가 다릅니다.");
            if (export is not null)
            {
                var input = (T)form.GetType().GetMethod("ReadInput", Members)!.Invoke(form, null)!;
                export(exchange, input);
            }
        });
        if (export is not null)
        {
            Open(exchange, form =>
            {
                Check(ReadName(form, module) == editedName, "KHCS 파일 교환 후 이름이 일치하지 않습니다.");
                Run(form, module);
            });
        }
    }

    private static void CheckWorkspace(Type contextType)
    {
        using var context = (ApplicationContext)Activator.CreateInstance(contextType, nonPublic: true)!;
        contextType.GetMethod("Start", Members)!.Invoke(context, [null]);
        using var workspace = context.MainForm!;
        Application.DoEvents();
        Check(ActiveAnalysis(workspace) is null, "실행 시 작업 화면이 비어 있어야 합니다.");
        var navigation = Field<TreeView>(workspace, "navigation");
        Check(navigation.Nodes.Cast<TreeNode>().Select(node => node.Text).SequenceEqual(
            new[] { "교차로", "고속도로", "일반도로", "기타시설" }), "분석 분류 목록");
        Check(navigation.Nodes.Cast<TreeNode>().Sum(node => node.Nodes.Count) == 14, "14개 분석 메뉴");
        ((Action)navigation.Nodes[0].Nodes[0].Tag!)();
        var signal = ActiveAnalysis(workspace) ?? throw new InvalidOperationException("신호교차로 화면 없음");
        Check(signal.GetType().Name == "SignalWindow" && !signal.TopLevel && signal.Visible, "작업 창에 신호교차로 표시");
        Field<TextBox>(signal, "name").Text = "KHCA workspace state";
        ((Action)navigation.Nodes[2].Nodes[1].Tag!)();
        Check(ActiveAnalysis(workspace)?.GetType().Name == "TwoLaneWindow" && !signal.Visible, "2차로도로 화면 전환");
        ((Action)navigation.Nodes[0].Nodes[0].Tag!)();
        Check(ReferenceEquals(ActiveAnalysis(workspace), signal) && Field<TextBox>(signal, "name").Text == "KHCA workspace state",
            "분석을 바꿔도 편집 중인 입력 유지");
    }

    private static Form? ActiveAnalysis(Form workspace) =>
        (Form?)workspace.GetType().GetProperty("ActiveAnalysis", Members)!.GetValue(workspace);

    private static string ReadName(Form form, string module) => module == "Transit"
        ? Field<Dictionary<string, DataGridViewCell>>(form, "values")["name"].Value?.ToString() ?? ""
        : Field<TextBox>(form, "name").Text;

    private static void SetName(Form form, string module, string name)
    {
        if (module == "Transit") Field<Dictionary<string, DataGridViewCell>>(form, "values")["name"].Value = name;
        else Field<TextBox>(form, "name").Text = name;
    }

    private static string[] Run(Form form, string module)
    {
        Command(form, "분석 실행");
        Application.DoEvents();
        var page = Field<TabControl>(form, module == "TwoLane" ? "pages" : "tabs").SelectedTab;
        Check(page?.Text == "분석 결과", $"분석 결과 탭이 표시되지 않았습니다: {page?.Text}");
        var results = Controls(page!).Where(control => control.Visible)
            .SelectMany(control => control switch
            {
                DataGridView grid => grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                    .SelectMany(row => row.Cells.Cast<DataGridViewCell>()).Select(cell => cell.Value?.ToString() ?? ""),
                Label label => new[] { label.Text },
                _ => [],
            }).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray();
        Check(results.Any(value => value.Any(char.IsDigit)), "수치가 포함된 분석 결과를 찾지 못했습니다.");
        return results;
    }

    private static void Command(Form form, string label)
    {
        var item = Controls(form).OfType<ToolStrip>().SelectMany(strip => strip.Items.Cast<ToolStripItem>())
            .SingleOrDefault(candidate => candidate.Text == label);
        Check(item is { Enabled: true, Available: true }, $"도구 모음 명령을 실행할 수 없습니다: {label}");
        item!.PerformClick();
    }

    private static IEnumerable<Control> Controls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => Controls(child).Prepend(child));
    private static T Field<T>(Form form, string name) => (T)form.GetType().GetField(name, Members)!.GetValue(form)!;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
