using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class Program
{
    internal const string ConvertKhcsCommand = "KHCS 파일로 변환하기";
    internal const string OpenProjectFilter = "모든 분석 파일|*.khca26;*.khcs;*.igr3|KHCA 분석 파일 (*.khca26)|*.khca26|KHCS 분석 파일 (*.khcs)|*.khcs|입체화검토 이전 파일 (*.igr3)|*.igr3";
    internal const string SaveProjectFilter = ProductName + " 분석 프로젝트|*.khca26";
    // Program font (user decision 2026-11-29): NAVER NanumSquare, bundled as "KHCA Square" (Fonts/README.md).
    // If it cannot be loaded, an installed Korean font is used as before.
    private static readonly PrivateFontCollection BundledFonts = new();
    internal static FontFamily? UiFontFamily { get; } = LoadBundledFont() ?? FindKoreanFont();

    // Program icon (design-references/icon). Null if the resource is missing, so windows keep the default icon.
    internal static Icon? AppIcon { get; } = LoadIcon();

    private static Icon? LoadIcon()
    {
        using var stream = typeof(Program).Assembly.GetManifestResourceStream("khca-2026.ico");
        return stream is null ? null : new Icon(stream);
    }

    // Title bar icon: the program icon fills its canvas, which put it flush against the caption text.
    // Small sizes with a transparent margin (khca-2026-title.ico) are sent as the window's small icon.
    private static readonly Dictionary<int, Icon> TitleIcons = [];

    internal static void UseTitleIcon(Form form)
    {
        void Apply()
        {
            if (!form.IsHandleCreated) return;
            int size;
            try { size = GetSystemMetricsForDpi(49, (uint)form.DeviceDpi); } // SM_CXSMICON
            catch (EntryPointNotFoundException) { size = 0; }
            if (size <= 0) size = SystemInformation.SmallIconSize.Width;
            if (!TitleIcons.TryGetValue(size, out var icon))
            {
                using var stream = typeof(Program).Assembly.GetManifestResourceStream("khca-2026-title.ico");
                if (stream is null) return;
                TitleIcons[size] = icon = new Icon(stream, size, size);
            }
            _ = SendMessage(form.Handle, 0x0080, 0, icon.Handle); // WM_SETICON, ICON_SMALL
        }
        form.HandleCreated += (_, _) => form.BeginInvoke(Apply);
        form.DpiChanged += (_, _) => form.BeginInvoke(Apply);
        form.Shown += (_, _) => Apply();
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, nint wParam, IntPtr lParam);

    private static FontFamily? FindKoreanFont()
    {
        foreach (var name in new[] { "Malgun Gothic", "Noto Sans CJK KR" })
        {
            using var font = new Font(name, 9);
            if (font.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return new FontFamily(name);
        }
        return null;
    }

    // GDI+ (Font objects) reads the font from PrivateFontCollection; GDI (TextRenderer, native controls)
    // from AddFontMemResourceEx. Both keep pointing at the memory, so it is never freed.
    private static FontFamily? LoadBundledFont()
    {
        try
        {
            foreach (var name in new[] { "KHCASquare-Regular.ttf", "KHCASquare-Bold.ttf" })
            {
                using var stream = typeof(Program).Assembly.GetManifestResourceStream(name);
                if (stream is null) return null;
                var data = new byte[stream.Length];
                stream.ReadExactly(data);
                var memory = Marshal.AllocCoTaskMem(data.Length);
                Marshal.Copy(data, 0, memory, data.Length);
                BundledFonts.AddMemoryFont(memory, data.Length);
                uint installed = 0;
                AddFontMemResourceEx(memory, (uint)data.Length, IntPtr.Zero, ref installed);
            }
            return BundledFonts.Families.FirstOrDefault(family =>
                family.Name == "KHCA Square" && family.IsStyleAvailable(FontStyle.Regular) && family.IsStyleAvailable(FontStyle.Bold));
        }
        catch (Exception error) when (error is ArgumentException or ExternalException or IOException or OutOfMemoryException)
        {
            return null;
        }
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr AddFontMemResourceEx(IntPtr font, uint length, IntPtr reserved, ref uint fonts);

    internal static void ConfigureDefaultFont()
    {
        if (UiFontFamily is { } family)
            Application.SetDefaultFont(new Font(family, SystemFonts.MessageBoxFont!.SizeInPoints));
    }

    internal static SaveFileDialog CreateKhcsExportDialog(IWin32Window owner, string? source)
    {
        var name = source is not null ? Path.GetFileNameWithoutExtension(source) :
            (owner as IAnalysisDocument)?.DocumentName;
        var stem = string.Concat((name ?? "").Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
        if (string.IsNullOrWhiteSpace(stem)) stem = "새 분석";
        return SaveLocation.CreateDialog("2026 KHCS 파일|*.khcs", "khcs",
            stem.EndsWith(".khcs", StringComparison.OrdinalIgnoreCase) ? stem : stem + ".khcs");
    }

    internal static bool ExportKhcs(IWin32Window owner, string? source, Action<string> write)
    {
        using var dialog = CreateKhcsExportDialog(owner, source);
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(owner)) != DialogResult.OK) return false;
        write(dialog.FileName);
        SaveLocation.RememberFile(dialog.FileName);
        return true;
    }

    [STAThread]
    private static void Main(string[] args)
    {
        // Packaging reads the same display name as the UI from the published executable.
        if (args is ["--display-version"])
        {
            using var output = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false));
            output.WriteLine(UpdateService.Current.DisplayName());
            return;
        }
        if (args.FirstOrDefault() == ExcelReportPdf.WorkerArgument)
        {
            Environment.ExitCode = ExcelReportPdf.RunWorker(args);
            return;
        }
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ko-KR");
        ApplicationConfiguration.Initialize();
        var checkFolder = args.Length >= 2 && args[0] is
            "--ui-snapshot" or "--check-beta51-followups" or "--check-beta53-pedestrian" or
            "--check-signal-phases" or "--check-signal-movements" or "--check-unsignalized" or "--check-roundabout" or "--check-grade-separation" or
            "--capture-signal-plan-comparison" or "--measure-signal-lanes" or "--measure-lanes" or "--render-signal-drawings"
            ? args[1] : null;
        DisplayScaleNotice.AutomatedSession = checkFolder is not null ||
            Environment.GetEnvironmentVariable("CI")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true ||
            Environment.GetEnvironmentVariable("GITHUB_ACTIONS")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        UnhandledErrors.Install(checkFolder);
        SheetPdfDocument.ValidateGlyphsForChecks = checkFolder is not null;
        if (args.Length >= 2 && args[0] is "--check-save-location" or "--check-startup-splash")
        {
            try
            {
                if (args[0] == "--check-save-location")
                    SaveLocationCheck.Run(args[1], args.ElementAtOrDefault(2) == "restart");
                else StartupSplashCheck.Run(args[1]);
            }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(args[1], "error.txt"), error.ToString());
                Environment.ExitCode = 1;
            }
            return;
        }
        if (args.Length == 2 && args[0] == "--check-report-pdf-fallback")
        {
            Environment.ExitCode = ReportPdfFallbackCheck.Run(args[1]);
            return;
        }
        using var wheelScroll = new PanelWheelScroll();
        Application.AddMessageFilter(wheelScroll);
        ConfigureDefaultFont();
        if (DesktopTheme.CustomColors)
        {
            RoundedButton.Painter = DesktopTheme.PaintButton;
            RoundedGroupBox.Painter = DesktopTheme.PaintGroup;
        }
        if (UiSnapshot.TryRun(args)) return;
        if (args.Length >= 2 && args[0] == "--check-beta53-pedestrian")
        {
            Environment.ExitCode = SignalWorkflowCheck.RunPedestrianRegression(args[1]);
            return;
        }
        if (args.Length >= 2 && args[0] == "--check-beta51-followups")
        {
            SignalWorkflowCheck.Run(args[1]);
            return;
        }
        if (args.Length >= 3 && args[0] == "--capture-signal-plan-comparison")
        {
            SignalPlanComparisonCapture.Run(args[1], args[2]);
            return;
        }
        if (args.Length >= 2 && args[0] == "--measure-signal-lanes")
        {
            SignalPlanMeasure.Run(args[1]);
            return;
        }
        if (args.Length >= 2 && args[0] == "--measure-lanes")
        {
            LaneMeasure.Run(args[1]);
            return;
        }
        if (args.Length >= 2 && args[0] == "--render-signal-drawings")
        {
            Environment.ExitCode = SignalDrawingRender.Run(args[1], args.Skip(2));
            return;
        }
        if (args.Length >= 2 && args[0] == "--batch-signal")
        {
            Environment.ExitCode = SignalBatch.RunCommand(args[1], args.Length >= 3 ? args[2] : null);
            return;
        }
        if (args.Length >= 3 && args[0] == "--check-signal-movements")
        {
            Environment.ExitCode = SignalMovementCardCheck.Run(args[1], args[2], args.Contains("--capture-only"));
            return;
        }
        if (args.Length >= 4 && args[0] == "--check-signal-phases")
        {
            Environment.ExitCode = SignalPhaseCheck.Run(args[1], args[2], args[3]);
            return;
        }
        if (args.Length >= 2 && args[0] == "--check-unsignalized")
        {
            Environment.ExitCode = UnsignalizedScreenCheck.Run(args[1]);
            return;
        }
        if (args.Length >= 2 && args[0] == "--check-grade-separation")
        {
            Environment.ExitCode = GradeScreenCheck.Run(Path.GetFullPath(args[1]));
            return;
        }
        if (args.Length >= 2 && args[0] == "--check-roundabout")
        {
            Environment.ExitCode = RoundaboutScreenCheck.Run(args[1]);
            return;
        }
        var files = new List<string>();
        foreach (var path in args.Where(path => Path.GetExtension(path).ToLowerInvariant() is ".khca26" or ".khcs" or GradeFiles.LegacyExtension))
        {
            try { files.Add(Path.GetFullPath(path)); }
            catch (Exception error) when (error is ArgumentException or NotSupportedException or IOException)
            {
                UnhandledErrors.WriteAppError(error);
                AppMessage.Show($"파일 경로를 확인하세요.\n{path}", ProductName, icon: MessageBoxIcon.Warning);
            }
        }
        using var instance = new ProjectOpenInstance();
        if (!instance.Primary && instance.Forward(files.ToArray())) return;
        SaveLocation.Initialize();
        using var setupMutex = new Mutex(false, @"Local\KHCA.2026.Setup");
        using (var intro = new StartupSplash()) intro.ShowDialog();
        using var windows = new AnalysisWindows();
        windows.Start(null);
        var workspace = (WorkspaceWindow)windows.MainForm!;
        instance.Listen(workspace, paths => windows.OpenProjects(paths, foreground: true));
        windows.OpenProjects(files);
        DisplayScaleNotice.Attach(workspace);
        Application.Run(windows);
    }
}

internal sealed partial class AnalysisWindows : ApplicationContext
{
    private sealed record FileTool(string WindowName, string Facility, Func<string, bool> Matches, Action<AnalysisWindows, string> Open);

    // Compatibility for beta.65 projects. This does not register a tool in the workspace.
    private const string RetiredFacility = "grade-separation";
    internal const string RetiredProjectMessage = "2026년 12월 베타의 입체화검토 파일은 구조가 달라 열 수 없습니다. 기타 도구의 입체화검토에서 새로 입력하세요.";
    private static readonly FileTool RetiredProject = new("", RetiredFacility, _ => false, (windows, _) =>
        AppMessage.Show(windows.EnsureWorkspace(), RetiredProjectMessage, Program.ProductName,
            MessageBoxButtons.OK, MessageBoxIcon.Information));

    private static readonly FileTool[] FileTools =
    [
        new(nameof(RoundaboutWindow), RoundaboutFiles.Facility, RoundaboutFiles.IsRoundabout, (windows, path) => windows.ShowRoundabout(path)),
        new(nameof(BicycleWindow), BicycleFiles.Facility, BicycleFiles.IsBicycle, (windows, path) => windows.ShowBicycle(path)),
        new(nameof(TransitWindow), TransitFiles.Facility, TransitFiles.IsTransit, (windows, path) => windows.ShowTransit(path)),
        new(nameof(PedestrianWindow), PedestrianFiles.Facility, PedestrianFiles.IsPedestrian, (windows, path) => windows.ShowPedestrian(path)),
        new(nameof(ArterialWindow), ArterialFiles.Facility, ArterialFiles.IsArterial, (windows, path) => windows.ShowArterial(path)),
        new(nameof(DiamondWindow), DiamondFiles.Facility, DiamondFiles.IsDiamond, (windows, path) => windows.ShowDiamond(path)),
        new(nameof(SignalWindow), SignalFiles.Facility, SignalFiles.IsSignal, (windows, path) => windows.ShowSignal(path)),
        new(nameof(TwoLaneWindow), TwoLaneFiles.Facility, TwoLaneFiles.IsTwoLane, (windows, path) => windows.ShowTwoLane(path)),
        new(nameof(MultilaneWindow), MultilaneFiles.Facility, MultilaneFiles.IsMultilane, (windows, path) => windows.ShowMultilane(path)),
        new(nameof(CorridorWindow), CorridorFiles.Facility, CorridorFiles.IsCorridor, (windows, path) => windows.ShowCorridor(path)),
        new(nameof(WeavingWindow), WeavingFiles.Facility, WeavingFiles.IsWeaving, (windows, path) => windows.ShowWeaving(path)),
        new(nameof(ConnectorWindow), ConnectorFiles.Facility, ConnectorFiles.IsConnector, (windows, path) => windows.ShowConnector(path)),
        new(nameof(HighwayWindow), HighwayFiles.Facility, HighwayFiles.IsHighway, (windows, path) => windows.ShowHighway(path)),
        new(nameof(GradeWindow), GradeFiles.Facility, GradeFiles.IsGrade, (windows, path) => windows.ShowGrade(path)),
        new(nameof(UnsignalizedWindow), UnsignalizedFiles.Facility, UnsignalizedFiles.IsUnsignalized, (windows, path) => windows.ShowUnsignalized(path)),
    ];

    private static FileTool? ResolveFileTool(string path)
    {
        try
        {
            if (HighwayFiles.IsProjectPath(path))
            {
                // Every native file declares its tool in the same envelope. Parse it once.
                var facility = FacilityProject.ReadFacility(path);
                if (facility == SectionProject.Facility) facility = MultilaneFiles.Facility;
                if (facility == FreewaySectionProject.Facility) facility = HighwayFiles.Facility;
                if (facility == DiamondPairFiles.Facility) facility = DiamondFiles.Facility;
                facility = FacilityTableProject.Tool(facility);
                return facility == RetiredFacility ? RetiredProject : FileTools.FirstOrDefault(tool => tool.Facility == facility);
            }
            var tool = FileTools.FirstOrDefault(candidate => candidate.Matches(path));
            // The single-point signal draft uses the interchange file format and opens in the signal editor.
            return tool?.WindowName == nameof(DiamondWindow) && DiamondFiles.ReadSinglePointSignalDraft(path) is not null
                ? FileTools.Single(candidate => candidate.WindowName == nameof(SignalWindow)) : tool;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            // The input window still reports the file error with its normal open dialog.
            return null;
        }
    }

    internal static string? FileToolName(string path) =>
        ResolveFileTool(path) is { WindowName.Length: > 0 } tool ? tool.WindowName : null;

    public void Start(string? path)
    {
        EnsureWorkspace();
        if (path is not null) OpenWithTool(path, ResolveFileTool(path));
    }

    public void ShowUnsignalized(string? path = null) =>
        ShowAnalysis(() => new UnsignalizedWindow(null, this), (window, file) => window.Open(file), path);

    public void ShowHighway(string? path = null) =>
        ShowAnalysis(() => new HighwayWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowConnector(string? path = null) =>
        ShowAnalysis(() => new ConnectorWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowWeaving(string? path = null) =>
        ShowAnalysis(() => new WeavingWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowCorridor(string? path = null) =>
        ShowAnalysis(() => new CorridorWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowMultilane(string? path = null) =>
        ShowAnalysis(() => new MultilaneWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowTwoLane(string? path = null) =>
        ShowAnalysis(() => new TwoLaneWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowSignal(string? path = null) =>
        ShowAnalysis(() => new SignalWindow(this, null), (window, file) => window.Open(file), path);

    public void ShowDiamond(string? path = null) =>
        ShowAnalysis(() => new DiamondWindow(this), (window, file) => window.Open(file), path);

    public void ShowArterial(string? path = null) =>
        ShowAnalysis(() => new ArterialWindow(this), (window, file) => window.Open(file), path);

    public void ShowPedestrian(string? path = null) =>
        ShowAnalysis(() => new PedestrianWindow(this), (window, file) => window.Open(file), path);

    public void ShowTransit(string? path = null) =>
        ShowAnalysis(() => new TransitWindow(this), (window, file) => window.Open(file), path);

    public void ShowBicycle(string? path = null) =>
        ShowAnalysis(() => new BicycleWindow(this), (window, file) => window.Open(file), path);

    public void ShowRoundabout(string? path = null) =>
        ShowAnalysis(() => new RoundaboutWindow(this), (window, file) => window.Open(file), path);

    public void ShowGrade(string? path = null) =>
        ShowAnalysis(() => new GradeWindow(this), (window, file) => window.Open(file), path);

    private WorkspaceWindow EnsureWorkspace()
    {
        if (MainForm is WorkspaceWindow { IsDisposed: false } workspace) return workspace;

        workspace = new WorkspaceWindow(this);
        MainForm = workspace;
        workspace.Show();
        workspace.Refresh();
        return workspace;
    }

    internal void RememberImportedSource(Form form, string path)
    {
        SaveLocation.RememberFile(path);
        EnsureWorkspace().RememberSource(form, Path.GetFullPath(path));
    }

    internal void OpenProjects(IReadOnlyList<string> paths, bool foreground = false)
    {
        var workspace = EnsureWorkspace();
        if (foreground) workspace.RestoreForProjectOpen();
        for (var i = 0; i < paths.Count; i++)
        {
            var previous = workspace.OpenInBackground;
            workspace.OpenInBackground = i < paths.Count - 1;
            try { Start(paths[i]); }
            finally { workspace.OpenInBackground = previous; }
        }
    }

    private void ShowAnalysis<T>(Func<T> create, Action<T, string> open, string? path) where T : Form
    {
        var workspace = EnsureWorkspace();
        if (path is not null && workspace.FindDocument(path) is { } already)
        {
            SaveLocation.RememberFile(path);
            if (!workspace.OpenInBackground) workspace.ShowAnalysis(already);
            return;
        }
        var started = Environment.TickCount64;
        using var cover = workspace.StartOpening(typeof(T), path != null);
        var analysis = workspace.GetAnalysis(create, path is null ? WorkspaceWindow.DocumentReuse.Current : WorkspaceWindow.DocumentReuse.Fresh);
        if (!workspace.OpenInBackground) workspace.ShowAnalysis(analysis, started, cover);
        cover?.Hide();
        if (path is null) return;
        void Remember(string recentPath)
        {
            if (string.Equals(Path.GetFullPath(path), recentPath, StringComparison.OrdinalIgnoreCase))
                workspace.RememberSource(analysis, recentPath);
        }
        RecentFiles.Added += Remember;
        try { open(analysis, path); }
        finally { RecentFiles.Added -= Remember; }
    }
}
