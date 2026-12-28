using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class CorridorWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => TableTitle ?? name.Text;
    bool IAnalysisDocument.IsDirty => dirty || tables.Pending;

    internal static readonly string[] KindLabels = ["기본구간", "합류", "분류", "본선–연결로 엇갈림", "연결로–연결로 엇갈림"];
    private static readonly string[] ModeLabels = ["정상류 운영", "계획·설계 검토", "혼잡류 연계 · 첨두 15분"];
    private readonly AnalysisWindows windows;
    private readonly List<CorridorSegment> segments = [];
    private readonly TextBox name = new() { Width = 230, MaxLength = 300 };
    private readonly ComboBox mode = Select(ModeLabels), target = Select("A", "B", "C", "D", "E");
    private readonly ComboBox bottleneck = Select();
    private readonly NumericUpDown drop = new() { Minimum = 0, Maximum = 30, Value = 7, DecimalPlaces = 1, Width = 67 };
    private readonly NumericUpDown jam = new() { Minimum = 28m, Maximum = 300, Value = 120, DecimalPlaces = 1, Width = 73 };
    private readonly TextBox quarters = new() { Width = 265, PlaceholderText = "예: 5600 / 6701 / 5800 / 5500" };
    private readonly FlowLayoutPanel congestionSettings = Flow();
    private readonly FlowLayoutPanel designSettings = Flow();
    private readonly BufferedInputGrid inputTable = Grid();
    private readonly DataGridView outputTable = AnalysisResultTable.Grid([], [], hoverOnly: true);
    private readonly SectionTabs tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage inputPage = new("상세 입력"), resultPage = new("분석 결과");
    private readonly Label notices = new() { AutoSize = true, Padding = new Padding(6) };
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    private readonly CorridorSketch sketch;
    private CorridorResult? result;
    private int analysisGeneration;
    private string? path;
    private FacilityResultView resultView = null!;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => result is { } value ? HighwayReports.Corridor(value).Sheet() :
        throw new InvalidDataException("분석을 먼저 실행하세요.");
    private bool loading, dirty;

    public CorridorWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1220, 750);
        MinimumSize = new Size(950, 630);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        var run = new AnalysisRunButton(Run, RunInteractive)
        {
            Padding = new Padding(7, 3, 7, 3), Margin = new Padding(2), ToolTipText = "F5",
        };
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { run.PerformClick(); e.SuppressKeyPress = true; } };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();
        AllowDrop = true;
        DragEnter += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
                Path.GetExtension(files[0]).ToLowerInvariant() is ".khca26" or ".khcm26" or ".khcs") e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files) Open(files[0]);
        };

        var examples = AnalysisToolbarRenderer.HandbookExamples();
        foreach (var index in new[] { 1, 3, 2 })
        {
            var sample = CorridorExamples.Load(index);
            examples.DropDownItems.Add(sample.Name, null, (_, _) => { if (ConfirmLeave()) OpenDetail(sample, null); });
        }
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        toolbar.Items.AddRange([Command("새 분석", () => { if (ConfirmLeave()) NewTable(); }),
            Command("파일 열기", () => Open()), Command("저장", () => Save()), Command("다른 이름으로 저장", () => Save(true)),
            new ToolStripSeparator(), examples, run, export]);
        export.Click += (_, _) => Export();

        sketch = new CorridorSketch(() => result?.Rows) { Dock = DockStyle.Top, Height = 117 };
        sketch.SegmentSelected += index => ((PresentationGrid)outputTable).RevealLinkedRow(index);
        BuildInput();
        BuildResult();
        SectionTableView.PrepareDetailPage(inputPage);
        tabs.AddPages(tables.Page, inputPage, resultPage);
        InitTable();
        var statusBar = new StatusStrip();
        statusBar.Items.Add(status);
        Controls.Add(FacilityInputLayout.View("고속도로 종합분석", 5, resultView.WithTabCommand(tabs)));
        Controls.Add(toolbar);
        Controls.Add(statusBar);
        name.TextChanged += (_, _) => Changed();
        mode.SelectedIndexChanged += (_, _) => { UpdateMode(); Changed(); };
        target.SelectedIndexChanged += (_, _) => Changed();
        bottleneck.SelectedIndexChanged += (_, _) => Changed();
        drop.ValueChanged += (_, _) => Changed();
        jam.ValueChanged += (_, _) => Changed();
        quarters.TextChanged += (_, _) => Changed();
        NewTable();
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private void BuildInput()
    {
        var top = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true };
        var common = FacilityInputLayout.Fields("기본 정보", ("노선명", name), ("분석 방식", mode));
        Field(designSettings, "목표 서비스수준", target);
        Field(congestionSettings, "병목 소구간", bottleneck);
        Field(congestionSettings, "용량 감소율 (%)", drop);
        Field(congestionSettings, "정지 밀도", jam);
        Field(congestionSettings, "병목 15분 환산 수요 4개 (선택)", quarters);
        var actions = Flow();
        ActionButton(actions, "소구간 추가", () => EditSegment(-1));
        ActionButton(actions, "파일에서 소구간 추가", ImportSegment);
        ActionButton(actions, "조건 편집", () => { if (Selected >= 0) EditSegment(Selected); });
        ActionButton(actions, "위로", () => MoveSegment(-1));
        ActionButton(actions, "아래로", () => MoveSegment(1));
        ActionButton(actions, "삭제", RemoveSegment);
        top.Controls.Add(common);
        top.Controls.Add(designSettings);
        top.Controls.Add(congestionSettings);
        top.Controls.Add(actions);
        top.Controls.Add(new Label { Text = "상류부터 하류 순서로 배치합니다. 교통량은 첨두환산승용차교통류율(승용차/시)입니다.",
            Padding = new Padding(6), AutoSize = true });
        AddColumns(inputTable, ["번호", "소구간", "유형", "길이 (m)", "편도 차로", "본선 진입", "유입 / R1", "유출 / R2"]);
        FacilityInputLayout.InputGrid(inputTable);
        inputTable.Columns[0].FillWeight = 45;
        inputTable.Columns[1].FillWeight = 150;
        inputTable.Columns[2].FillWeight = 140;
        inputTable.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSegment(e.RowIndex); };
        inputPage.Padding = new Padding(7);
        inputPage.Controls.Add(inputTable);
        inputPage.Controls.Add(top);
    }

    private void BuildResult()
    {
        resultView = new FacilityResultView(() =>
        {
            var top = new Panel { Dock = DockStyle.Top, AutoScroll = true, TabStop = false };
            var overview = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            overview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            overview.Controls.Add(sketch);
            var noteBox = new Panel { Dock = DockStyle.Top, Height = 46, AutoScroll = true };
            noteBox.Controls.Add(notices);
            overview.Controls.Add(noteBox);
            top.Controls.Add(overview);
            AddColumns(outputTable, Headers);
            outputTable.Columns[0].FillWeight = 42;
            outputTable.Columns[1].FillWeight = 117;
            outputTable.Columns[2].FillWeight = 120;
            resultPage.Padding = new Padding(7);
            var body = new Panel { Dock = DockStyle.Fill, Controls = { outputTable, top } };
            void FitOverview()
            {
                var minimumTable = DesktopTheme.Px(body, 136);
                var available = Math.Max(0, body.ClientSize.Height - minimumTable);
                top.Height = Math.Min(overview.GetPreferredSize(new Size(top.ClientSize.Width, 0)).Height, available);
            }
            body.ClientSizeChanged += (_, _) => FitOverview();
            overview.SizeChanged += (_, _) => FitOverview();
            return body;
        }, sketch, notices, outputTable);
        resultPage.Controls.Add(resultView);
    }

    private static readonly string[] Headers = ["번호", "소구간", "환산 수요", "용량", "개별 밀도", "개별 LOS",
        "평가 밀도", "평가 LOS", "최소 본선 차로", "조정 교통량", "혼잡 비율 (%)", "도달 시간 (분)", "충격파 속도 (km/h)", "대기행렬 (m)"];

    private int Selected => inputTable.CurrentCell?.RowIndex ?? -1;
    private CorridorMode Mode => (CorridorMode)mode.SelectedIndex;

    private void EditSegment(int index)
    {
        if (index < 0 && segments.Count >= 150) return;
        var seed = index < 0 ? new CorridorSegment { Name = $"소구간 {segments.Count + 1}" } : segments[index];
        using var dialog = new CorridorSegmentDialog(seed, Mode == CorridorMode.Congestion);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (index < 0)
        {
            AddSegment(dialog.Segment);
            return;
        }
        segments[index] = dialog.Segment;
        RefreshSegments(index);
        Changed();
    }

    private void AddSegment(CorridorSegment segment)
    {
        segments.Add(segment);
        var index = segments.Count - 1;
        RefreshSegments(index);
        Changed();
    }

    private void ImportSegment()
    {
        if (segments.Count >= 150) return;
        using var dialog = new OpenFileDialog { Filter = "개별 고속도로 분석|*.khca26;*.khcm26;*.khcs" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Guard(() =>
        {
            var candidate = CorridorFiles.ImportSegment(dialog.FileName);
            using var editor = new CorridorSegmentDialog(candidate, Mode == CorridorMode.Congestion);
            if (editor.ShowDialog(this) != DialogResult.OK) return;
            AddSegment(editor.Segment);
        });
    }

    private void MoveSegment(int step)
    {
        var index = Selected;
        var destination = index + step;
        if (index < 0 || destination < 0 || destination >= segments.Count) return;
        var selectedBottleneck = bottleneck.SelectedIndex;
        (segments[index], segments[destination]) = (segments[destination], segments[index]);
        RefreshSegments(destination, selectedBottleneck == index ? destination : selectedBottleneck == destination ? index : selectedBottleneck);
        Changed();
    }

    private void RemoveSegment()
    {
        var index = Selected;
        if (index < 0) return;
        var selectedBottleneck = bottleneck.SelectedIndex;
        segments.RemoveAt(index);
        RefreshSegments(Math.Min(index, segments.Count - 1), selectedBottleneck > index ? selectedBottleneck - 1 : selectedBottleneck);
        Changed();
    }

    private void RefreshSegments(int selected = -1, int? bottleneckIndex = null)
    {
        var previous = loading;
        loading = true;
        try
        {
            var current = bottleneckIndex ?? bottleneck.SelectedIndex;
            inputTable.Rows.Clear();
            bottleneck.Items.Clear();
            for (var i = 0; i < segments.Count; i++)
            {
                var item = segments[i];
                var title = string.IsNullOrWhiteSpace(item.Name) ? $"소구간 {i + 1}" : item.Name;
                var kind = item.Major is not null ? item.Kind == CorridorKind.Merge ? "고속도로 간 합류" : "고속도로 간 분류" :
                    item.ChangesMainlineLanes ? item.Kind == CorridorKind.Merge ? "합류 · 차로 추가" : "분류 · 차로 축소" :
                    KindLabels[(int)item.Kind];
                var lanes = item.Major is { } major ? $"{major.Main.Lanes} → {major.Through.Lanes}" : item.ChangesMainlineLanes ? $"{item.Lanes} → {item.MainDown}" :
                    item.Kind == CorridorKind.RampRamp ? "2" : item.Lanes.ToString();
                inputTable.Rows.Add(i + 1, title, kind, item.LengthM.ToString("N0"), lanes, item.Main.ToString("N0"),
                    item.Entry.ToString("N0"), item.Exit.ToString("N0"));
                bottleneck.Items.Add($"{i + 1} · {title}");
            }
            if (segments.Count > 0)
            {
                bottleneck.SelectedIndex = Math.Clamp(current, 0, segments.Count - 1);
                inputTable.CurrentCell = inputTable[0, Math.Clamp(selected, 0, segments.Count - 1)];
            }
        }
        finally { loading = previous; }
    }

    private CorridorInput ReadInput()
    {
        var value = quarters.Text.Trim();
        var rates = Array.Empty<decimal>();
        if (Mode == CorridorMode.Congestion && value.Length > 0)
        {
            var items = value.Split('/');
            if (items.Length != 4) throw new FacilityInputError("15분 환산 수요 4개를 슬래시(/)로 구분해 입력하세요.", quarters);
            rates = items.Select(item => decimal.TryParse(item, NumberStyles.Number, CultureInfo.CurrentCulture, out var rate)
                ? rate : throw new FacilityInputError("15분 환산 수요 값을 확인하세요.", quarters)).ToArray();
        }
        return new CorridorInput { Name = name.Text.Trim(), Mode = Mode, Target = (HighwayServiceLevel)target.SelectedIndex,
            Segments = segments.ToArray(), Bottleneck = Math.Max(1, bottleneck.SelectedIndex + 1), CapacityDrop = drop.Value,
            JamDensity = jam.Value, PeakQuarterRates = rates };
    }

    private void LoadInput(CorridorInput value, string? destination)
    {
        sketch.ResetGrades();
        loading = true;
        try
        {
            name.Text = value.Name;
            mode.SelectedIndex = (int)value.Mode;
            target.SelectedIndex = (int)value.Target;
            drop.Value = value.CapacityDrop;
            jam.Value = value.JamDensity;
            quarters.Text = string.Join(" / ", value.PeakQuarterRates.Select(x => x.ToString(CultureInfo.CurrentCulture)));
            segments.Clear();
            segments.AddRange(value.Segments);
            RefreshSegments(bottleneckIndex: value.Bottleneck - 1);
        }
        finally { loading = false; }
        path = destination;
        dirty = false;
        ClearResults();
        UpdateMode();
        tabs.Present(false);
        FacilityDetails.AfterLoad(this, destination is not null);
        SetStatus(destination is null ? "상류에서 하류 순서로 소구간을 추가하세요." : "파일 열기 완료 · 소구간을 확인하세요.");
    }

    private void UpdateMode()
    {
        congestionSettings.Visible = Mode == CorridorMode.Congestion;
        designSettings.Visible = Mode == CorridorMode.Design;
    }

    private void Changed()
    {
        if (loading) return;
        dirty = true;
        ClearResults();
        SetStatus("입력 변경 · F5로 분석");
    }

    private void ClearResults()
    {
        analysisGeneration++;
        if (result is not null)
        {
            result = null;
            resultView.Clear();
            outputTable.Rows.Clear();
        }
        AnalysisPresentation.Set(this, null, null);
        export.Enabled = false;
        notices.Text = "";
        sketch.Invalidate();
    }

    private void Run()
    {
        if (tables.Active is { } view) view.Run();
        else Guard(() => ShowResult(CorridorAnalysis.Calculate(ReadAnalysisInput())));
    }

    private Task RunInteractive(AnalysisRunButton command)
    {
        CorridorInput? input = null;
        if (command.Enabled && tables.Active is { } view) { view.Run(); return Task.CompletedTask; }
        if (!command.Enabled || !Guard(() => input = ReadAnalysisInput()) || input is null) return Task.CompletedTask;
        var generation = analysisGeneration;
        return command.Calculate(this, () => CorridorAnalysis.Calculate(input), () => generation == analysisGeneration,
            ShowResult, Guard);
    }

    private CorridorInput ReadAnalysisInput()
    {
        if (segments.Count == 0)
            throw new FacilityInputError("소구간을 한 개 이상 추가하세요.", inputTable);
        return ReadInput();
    }

    private void ShowResult(CorridorResult evaluated)
    {
        analysisGeneration++;
        result = evaluated;
        var indicators = new List<(string Label, string Value)>();
        void Metric(string label, string value) => indicators.Add((label, value));
        AnalysisPresentation.Set(this, evaluated.Los, "2026 도로용량편람",
            ("소구간 수", evaluated.Rows.Count.ToString()), ("노선 최저 서비스수준", DisplayLos(evaluated.Los)));
        var maximumDensity = evaluated.Rows.Where(row => row.Density.HasValue).Select(row => row.Density).DefaultIfEmpty().Max();
        resultView.Present(HighwayReports.Corridor(evaluated).Explain(), ("최대 소구간 수요 (승용차/시)", FacilityReport.Value(evaluated.Rows.Max(row => row.Demand), "0")),
            ("최대 평가 밀도 (승용차/km/차로)", ResultNumber.Format(maximumDensity, 1, ResultMeasure.LowerInclusive)),
            ("노선 최저 서비스수준", DisplayLos(evaluated.Los)));
        if (evaluated.CriticalSegments.Count > 0)
            Metric("최저 LOS 소구간", string.Join(", ", evaluated.CriticalSegments.Take(10)) +
                (evaluated.CriticalSegments.Count > 10 ? " 외" : ""));
        var roadChecks = evaluated.Rows.SelectMany(row => row.RoadChecks).ToArray();
        if (roadChecks.Length > 0)
            Metric("용량 도달·초과 도로", $"{roadChecks.Count(check => !check.Pass)} / {roadChecks.Length}");
        if (evaluated.BottleneckDischarge.HasValue) Metric("15분 후 대기행렬 (m)", FacilityReport.Value(evaluated.QueueLengthM, "0"));
        if (Mode == CorridorMode.Design && evaluated.Los.Length > 0)
        {
            var rated = evaluated.Rows.Where(row => row.Los.Length > 0).ToArray();
            Metric("목표 충족 소구간", $"{rated.Count(row => row.Los[0] - 'A' <= target.SelectedIndex)} / {rated.Length}");
        }
        resultView.SetIndicators(indicators.ToArray());
        outputTable.Rows.Clear();
        outputTable.Columns[4].Visible = outputTable.Columns[5].Visible = Mode == CorridorMode.Congestion;
        outputTable.Columns[8].Visible = Mode == CorridorMode.Design;
        for (var i = 9; i < Headers.Length; i++) outputTable.Columns[i].Visible = Mode == CorridorMode.Congestion;
        foreach (var row in evaluated.Rows)
        {
            var idx = outputTable.Rows.Add(ResultColumns(row));
            if (row.SpillbackLimited)
                outputTable.Rows[idx].Cells[3].ToolTipText = $"역류 보정 전 본선 용량 {FacilityReport.Value(row.NominalCapacity, "0")}승용차/시";
            if (row.RoadChecks.Count > 0)
                outputTable.Rows[idx].Cells[3].ToolTipText = string.Join(Environment.NewLine, row.RoadChecks.Select(check =>
                    $"{check.Name} · {ResultNumber.Format(check.Flow, 0, ResultMeasure.Supply)} / {ResultNumber.Format(check.Capacity, 0, ResultMeasure.Supply)}승용차/시 · {(check.Pass ? "용량 미만" : "용량 도달·초과")}"));
            outputTable.Rows[idx].Cells[12].ToolTipText = "정방향은 진행 방향, 음수는 상류 방향의 충격파입니다.";
            var cell = outputTable.Rows[idx].Cells[7];
            if (row.AdjustedWeavingMovements is { } movements)
                outputTable.Rows[idx].Cells[9].ToolTipText =
                    $"하류 연계 (승용차/시)\n본선 통과 {Display((double)movements.MainThrough)} · 연결로→본선 {Display((double)movements.RampEntry)}" +
                    $"\n본선→연결로 {Display((double)movements.RampExit)} · 연결로 통과 {Display((double)movements.RampThrough)}" +
                    $"\n다음 구간 본선 진입 {Display((double)movements.MainLeaving)}";
            if (row.ConnectorComparison is { } comparison)
                cell.ToolTipText = string.Join(Environment.NewLine, new[] { comparison.Isolated, comparison.Adjacent }.Select(item =>
                    $"{item.Name} · 밀도 {ResultNumber.Format(item.Density, 1, ResultMeasure.LowerInclusive)}승용차/km/차로 · LOS {item.Los}"));

        }
        notices.Text = string.Join(Environment.NewLine, evaluated.Warnings);
        tabs.SelectedTab = resultPage;
        sketch.ShowGrades(evaluated.Rows);
        export.Enabled = true;
        SetStatus(evaluated.Warnings.Count > 0 ? "분석 완료 · 검토 사항을 확인하세요." : "분석 완료");
    }

    private static string[] ResultColumns(CorridorRow row) =>
        [row.Index.ToString(), row.Segment.Name, FacilityReport.Value(row.Demand, "0"), ResultNumber.Format(row.Capacity, 0, ResultMeasure.Supply),
            ResultNumber.Format(row.IndependentDensity, 1, ResultMeasure.LowerInclusive), DisplayLos(row.IndependentLos), ResultNumber.Format(row.Density, 1, ResultMeasure.LowerInclusive), DisplayLos(row.Los),
            row.RequiredLanes?.ToString("N0") ?? "—", FacilityReport.Value(row.AdjustedFlow, "0"), Display(row.Share * 100),
            Display(row.ArrivalMinute), FacilityReport.Value(row.WaveSpeed, "0.0"), FacilityReport.Value(row.QueueLengthM, "0")];

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var selected = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (!CorridorFiles.IsCorridor(selected)) { windows.Start(selected); return; }
            if (!ConfirmLeave()) return;
            if (tables.IsTable(selected)) OpenTable(selected);
            else OpenDetail(CorridorFiles.Read(selected), selected);
            RecentFiles.AddOpened(selected);
        });
    }

    private bool Save(bool saveAs = false)
    {
        var destination = path;
        var chooseFolder = false;
        if (destination is null || saveAs)
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return false;
            destination = dialog.FileName;
            chooseFolder = true;
        }

        if (ProjectSavePath.Resolve(this, destination, out var migration) is not { } target) return false;
        destination = target;
        return Guard(() =>
        {
            if (tables.Active is null) CorridorFiles.Write(destination, ReadInput());
            else tables.Save(destination);
            path = destination;
            if (chooseFolder) SaveLocation.RememberFile(destination);
            RecentFiles.Add(destination);
            dirty = false;
            SetStatus(migration + "저장 완료");
        });
    }

    private bool ConfirmLeave() => !dirty || AppMessage.AskToSaveChanges(this) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void Export()
    {
        if (result is not { } value) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Guard(() =>
        {
            using var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true));
            static string Quoted(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
            void Write(params string[] items) => writer.WriteLine(string.Join(',', items.Select(Quoted)));
            Write("노선", value.Input.Name, ModeLabels[(int)value.Input.Mode], "최저 LOS", DisplayLos(value.Los));
            var visible = outputTable.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => c.Index).ToArray();
            Write(visible.Select(i => Headers[i]).ToArray());
            foreach (var row in value.Rows)
            {
                var data = ResultColumns(row);
                Write(visible.Select(i => data[i]).ToArray());
            }
            if (value.Rows.Any(row => row.RoadChecks.Count > 0))
            {
                Write("소구간", "부록 B.5 도로", "수요 (승용차/시)", "용량 (승용차/시)", "용량 검토");
                foreach (var row in value.Rows)
                    foreach (var check in row.RoadChecks)
                        Write(row.Index.ToString(), check.Name, ResultNumber.Format(check.Flow, 0, ResultMeasure.Supply), ResultNumber.Format(check.Capacity, 0, ResultMeasure.Supply),
                            check.Pass ? "용량 미만" : "용량 도달·초과");
            }
            if (value.Rows.Any(row => row.ConnectorComparison is not null))
            {
                Write("소구간", "접속부 평가 조건", "밀도 (승용차/km/차로)", "LOS", "적용 조건");
                foreach (var row in value.Rows)
                {
                    if (row.ConnectorComparison is not { } comparison) continue;
                    Write(row.Index.ToString(), comparison.Isolated.Name, ResultNumber.Format(comparison.Isolated.Density, 1, ResultMeasure.LowerInclusive), comparison.Isolated.Los,
                        comparison.UseAdjacent ? "" : "적용");
                    Write(row.Index.ToString(), comparison.Adjacent.Name, ResultNumber.Format(comparison.Adjacent.Density, 1, ResultMeasure.LowerInclusive), comparison.Adjacent.Los,
                        comparison.UseAdjacent ? "적용" : "");
                }
            }
            if (value.Rows.Any(row => row.AdjustedWeavingMovements is not null))
            {
                Write("소구간", "하류 연계 (승용차/시)", "본선 통과", "연결로→본선", "본선→연결로", "연결로 통과", "다음 구간 본선 진입");
                foreach (var row in value.Rows)
                {
                    if (row.AdjustedWeavingMovements is not { } movements) continue;
                    Write(row.Index.ToString(), row.Segment.Name, Display((double)movements.MainThrough),
                        Display((double)movements.RampEntry), Display((double)movements.RampExit),
                        Display((double)movements.RampThrough), Display((double)movements.MainLeaving));
                }
            }
            foreach (var warning in value.Warnings) Write("검토 사항", warning);
            SaveLocation.RememberFile(dialog.FileName);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);

    private void SetStatus(string text)
    {
        var current = path is null ? TableTitle ?? name.Text : Path.GetFileName(path);
        Text = $"고속도로 종합분석 · {Program.ProductName}{(current.Length > 0 ? $" · {current}" : "")}{(dirty ? " *" : "")}";
        status.Text = text;
    }

    private static string DisplayLos(string value) => value.Length > 0 ? value : "—";

    private static string Display(double? n) => n is { } v
        ? (Math.Floor(Math.Round(v * 10, 9)) / 10).ToString("N1", CultureInfo.CurrentCulture) : "—";
    private static void Field(FlowLayoutPanel panel, string label, Control control)
    {
        panel.Controls.Add(new Label { Text = label, Padding = new Padding(4, 5, 0, 0), AutoSize = true });
        control.AccessibleName = label;
        panel.Controls.Add(control);
    }
    private static FlowLayoutPanel Flow() => new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(3) };
    private static ComboBox Select(params string[] items)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = items.Length == 3 ? 190 : 105 };
        box.Items.AddRange(items);
        return box;
    }
    private static void ActionButton(FlowLayoutPanel panel, string text, Action action)
    {
        var button = new RoundedButton { Text = text, AutoSize = true };
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }
    private static ToolStripButton Command(string text, Action action)
    {
        var button = new ToolStripButton(text) { Padding = new Padding(7, 3, 7, 3), Margin = new Padding(2) };
        button.Click += (_, _) => action();
        return button;
    }
    private static BufferedInputGrid Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
        BackgroundColor = SystemColors.Window,
    };
    private static void AddColumns(DataGridView table, string[] names)
    {
        foreach (var heading in names)
        {
            var index = table.Columns.Add($"c{table.Columns.Count}", heading);
            table.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    }
}
