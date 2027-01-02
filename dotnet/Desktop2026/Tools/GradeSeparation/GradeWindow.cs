using Khcm.Edition2026;

namespace Khcm.Desktop;

// 입체화검토. 교차로 설계 지침(2025.06)의 영역 A~D와 2026 도로용량편람의 보정계수를 쓴다.
internal sealed partial class GradeWindow : Form, IAnalysisDocument, IResultActions
{
    internal const string ToolName = "입체화검토";
    internal const string CriteriaCommand = "적용 기준";

    string? IAnalysisDocument.DocumentPath => path;
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    string? IAnalysisDocument.DocumentName => path is null && source is not null ? Path.GetFileNameWithoutExtension(source) : null;

    private readonly DocumentEdits edits = new();
    private readonly AnalysisWindows windows;
    private readonly AnalysisRunButton run;
    private readonly Panel header = new() { Dock = DockStyle.Top };
    private readonly Label heading = new() { Text = ToolName, AutoSize = true, UseMnemonic = false };
    private readonly GradeChoice inputTab = new("교차로·교통량", strong: true) { Selected = true }, resultTab = new("검토 결과", strong: true);
    private readonly Panel inputHost = new() { Dock = DockStyle.Fill }, resultHost = new() { Dock = DockStyle.Fill, Visible = false };
    private GradeInput input = GradeInput.New();
    private string? path, source;
    private bool legacy, loading;

    public GradeWindow(AnalysisWindows windows)
    {
        this.windows = windows;
        Text = $"{ToolName} · {Program.ProductName}";
        ClientSize = new(1030, 640);
        MinimumSize = new(770, 460);
        StartPosition = FormStartPosition.CenterScreen;
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        run = AnalysisRunButton.For(this, () => edits.Revision, Guard, () => input, GradeAnalysis.Calculate, ShowResult);
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        void AddCommand(string text, Action action) => toolbar.Items.Add(text, null, (_, _) => Guard(action));
        AddCommand("새 분석", () => LoadInput(GradeInput.New()));
        AddCommand("파일 열기", () => Open());
        AddCommand("저장", () => Save(saveAs: false));
        AddCommand("다른 이름으로 저장", () => Save(saveAs: true));
        toolbar.Items.Add(run);
        AddCommand(CriteriaCommand, () => { using var dialog = new GradeCriteriaDialog(); dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)); });

        lanesNotice = new("편도 차로수는 좌·우회전 전용차로를 뺀 추정값입니다. 확인해 주세요.", "확인", () =>
        {
            if (input.Source is { } signal) Change(input with { Source = signal with { LanesConfirmed = true } }, affectsResult: false);
        });
        staleNotice = new("입력이 바뀌었습니다. F5로 다시 분석하세요.", "다시 분석 (F5)", () => run.PerformClick());
        inputTab.Click += (_, _) => ShowTab(results: false);
        resultTab.Click += (_, _) => ShowTab(results: true);
        header.Controls.AddRange([heading, inputTab, resultTab]);
        header.Layout += (_, _) => ArrangeHeader();
        BuildInput();
        BuildResults();
        Controls.AddRange([inputHost, resultHost, header, toolbar]);
        edits.Attach(this, () => Guard(() => Save(saveAs: false)));
        LoadInput(GradeInput.New());
    }

    private int Px(int value) => DesktopTheme.Px(this, value);

    private void ArrangeHeader()
    {
        var font = GradeUi.Font(this, 1.5f, bold: true);
        if (heading.Font != font) heading.Font = font;
        heading.ForeColor = DesktopTheme.AccentText;
        header.Height = Px(48);
        var left = Px(16);
        heading.Location = new Point(left, (header.Height - heading.Height) / 2 + Px(4));
        left = heading.Right + Px(16);
        foreach (var tab in new[] { inputTab, resultTab })
        {
            tab.Fit();
            tab.Location = new Point(left, (header.Height - tab.Height) / 2 + Px(4));
            left = tab.Right + Px(8);
        }
    }

    internal void ShowTab(bool results)
    {
        if (resultTab.Selected == results && resultHost.Visible == results) return;
        inputTab.Selected = !results;
        resultTab.Selected = results;
        resultHost.Visible = results;
        inputHost.Visible = !results;
        (results ? resultPage : inputPage).Arrange();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is (Keys.Control | Keys.Tab) or (Keys.Control | Keys.Shift | Keys.Tab))
        {
            ShowTab(!resultTab.Selected);
            (resultTab.Selected ? resultTab : inputTab).Focus();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void LoadInput(GradeInput value, string? document = null, string? imported = null)
    {
        loading = true;
        try
        {
            input = value;
            path = document;
            source = imported;
            legacy = imported is not null;
            ClearResult();
            ShowInput();
        }
        finally { loading = false; }
        ShowTab(results: false);
        edits.Reset(replaceInput: true);
        RefreshActions();
    }

    // 계산에 쓰는 입력이 바뀌면 결과는 그대로 두고 다시 분석하도록 알린다.
    private void Change(GradeInput value, bool affectsResult = true, bool rebuild = false)
    {
        if (loading) return;
        input = value;
        if (affectsResult && !input.RoadsChosen) input = GradeAnalysis.RecommendRoads(input);
        edits.MarkChanged();
        if (affectsResult && result is not null) SetStale(true);
        if (rebuild) ShowInput();
        else RefreshInput();
    }

    private GradeInput WithApproach(GradeDirection direction, Func<GradeApproach, GradeApproach> edit) => input with
    {
        Approaches = input.Approaches.Select(approach => approach.Direction == direction ? edit(approach) : approach).ToArray(),
    };

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        var value = GradeFiles.Read(file);
        if (GradeFiles.IsLegacy(file))
        {
            LoadInput(value, imported: file);
            AnalysisToast.Notify(this, "기존 입체화검토 파일을 불러왔습니다. 저장하면 KHCA 파일(.khca26)로 새로 만듭니다.");
        }
        else LoadInput(value, document: file);
        RecentFiles.AddOpened(file);
    });

    private void Save(bool saveAs)
    {
        var destination = saveAs ? null : path;
        var chooseFolder = false;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            var name = ((IAnalysisDocument)this).DocumentName;
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26", name ?? "");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
            destination = dialog.FileName;
            chooseFolder = true;
        }
        GradeFiles.Write(destination, input);
        path = destination;
        source = null;
        legacy = false;
        if (chooseFolder) SaveLocation.RememberFile(destination);
        RecentFiles.Add(destination);
        AnalysisToast.Notify(this, "입체화검토 파일 저장 완료");
        edits.Reset();
        RefreshActions();
    }

    internal int LegCount => input.Approaches.Count;
    internal void RemoveForCheck(GradeDirection direction) => RemoveApproach(direction);

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);
}
