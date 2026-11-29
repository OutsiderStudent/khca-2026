using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class Program
{
    internal const string ProductName = "KHCA 2026";
    internal const string OpenProjectFilter = ProductName + " 및 KHCS 분석 파일|*.khcm26;*.khcs";
    internal const string SaveProjectFilter = ProductName + " 분석 프로젝트|*.khcm26";
    internal static string? KoreanFontFamily { get; } = FindKoreanFont();

    // Program icon (design-references/icon). Null if the resource is missing, so windows keep the default icon.
    internal static Icon? AppIcon { get; } = LoadIcon();

    private static Icon? LoadIcon()
    {
        using var stream = typeof(Program).Assembly.GetManifestResourceStream("khca-2026.ico");
        return stream is null ? null : new Icon(stream);
    }

    private static string? FindKoreanFont()
    {
        foreach (var name in new[] { "Malgun Gothic", "Noto Sans CJK KR" })
        {
            using var font = new Font(name, 9);
            if (font.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return font.Name;
        }
        return null;
    }

    internal static void ConfigureDefaultFont()
    {
        if (KoreanFontFamily is { } family)
            Application.SetDefaultFont(new Font(family, SystemFonts.MessageBoxFont!.SizeInPoints));
    }

    internal static bool ExportKhcs(IWin32Window owner, string? source, Action<string> write)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "2026 KHCS 파일|*.khcs", DefaultExt = "khcs",
            FileName = source is null ? "" : Path.GetFileNameWithoutExtension(source) + ".khcs",
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
        write(dialog.FileName);
        return true;
    }

    [STAThread]
    private static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ko-KR");
        ApplicationConfiguration.Initialize();
        ConfigureDefaultFont();
        if (DesktopTheme.CustomColors)
        {
            RoundedButton.Painter = DesktopTheme.PaintButton;
            RoundedGroupBox.Painter = DesktopTheme.PaintGroup;
        }
        if (UiSnapshot.TryRun(args)) return;
        using var windows = new AnalysisWindows();
        windows.Start(args.FirstOrDefault());
        Application.Run(windows);
    }
}

internal sealed class AnalysisWindows : ApplicationContext
{
    public void Start(string? path)
    {
        EnsureWorkspace();
        if (path is null) return;

        try
        {
            if (RoundaboutFiles.IsRoundabout(path))
            {
                ShowRoundabout(path);
                return;
            }
            if (BicycleFiles.IsBicycle(path))
            {
                ShowBicycle(path);
                return;
            }
            if (TransitFiles.IsTransit(path))
            {
                ShowTransit(path);
                return;
            }
            if (PedestrianFiles.IsPedestrian(path))
            {
                ShowPedestrian(path);
                return;
            }
            if (ArterialFiles.IsArterial(path))
            {
                ShowArterial(path);
                return;
            }
            if (DiamondFiles.IsDiamond(path))
            {
                if (DiamondFiles.ReadSinglePointSignalDraft(path) is not null) ShowSignal(path);
                else ShowDiamond(path);
                return;
            }
            if (SignalFiles.IsSignal(path))
            {
                ShowSignal(path);
                return;
            }
            if (TwoLaneFiles.IsTwoLane(path))
            {
                ShowTwoLane(path);
                return;
            }
            if (MultilaneFiles.IsMultilane(path))
            {
                ShowMultilane(path);
                return;
            }
            if (CorridorFiles.IsCorridor(path))
            {
                ShowCorridor(path);
                return;
            }
            if (WeavingFiles.IsWeaving(path))
            {
                ShowWeaving(path);
                return;
            }
            if (ConnectorFiles.IsConnector(path))
            {
                ShowConnector(path);
                return;
            }
            if (HighwayFiles.IsHighway(path))
            {
                ShowHighway(path);
                return;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            // The input window reports the file error with its normal open dialog.
        }
        ShowUnsignalized(path);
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

    private WorkspaceWindow EnsureWorkspace()
    {
        if (MainForm is WorkspaceWindow { IsDisposed: false } workspace) return workspace;

        workspace = new WorkspaceWindow(this);
        MainForm = workspace;
        workspace.Show();
        return workspace;
    }

    private void ShowAnalysis<T>(Func<T> create, Action<T, string> open, string? path) where T : Form
    {
        var workspace = EnsureWorkspace();
        var analysis = workspace.GetAnalysis(create);
        workspace.ShowAnalysis(analysis);
        if (path is not null) open(analysis, path);
    }
}
