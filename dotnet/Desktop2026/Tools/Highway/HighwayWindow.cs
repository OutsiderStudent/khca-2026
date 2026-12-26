using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class HighwayWindow : Form, IAnalysisDocument, IAnalysisSheetSource, ISectionDocument
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => string.IsNullOrWhiteSpace(name.Text) ? route.Text : name.Text;
    bool IAnalysisDocument.IsDirty => dirty || sections.Pending;

    private readonly AnalysisWindows windows;
    private readonly TextBox name = new() { MaxLength = 300 };
    private readonly TextBox route = new(), routeNumber = new(), direction = new(), start = new(), end = new();
    private static readonly string[] ModeLabels = ["운영분석", "계획분석", "설계분석"];
    private readonly ComboBox mode = Choose(ModeLabels);
    private readonly ComboBox designDemand = Choose("DDHV 직접 입력", "AADT에서 환산");
    private readonly ComboBox expansionLevel = Choose("A", "B", "C", "D", "E"), targetLevel = Choose("A", "B", "C", "D", "E");
    private readonly NumericUpDown growth = Number(-99.99m, 100, 2, .1m), years = Number(0, 100);
    private readonly NumericUpDown aadt = Number(0, 10000000, 0, 1000);
    private readonly NumericUpDown k = Number(0, 1, 3, .01m), d = Number(0, 1, 3, .01m);
    private readonly ComboBox speed = Choose("80", "100", "120");
    private readonly ComboBox speedLimit = Choose("설계속도와 같음", "80", "100", "120");
    private readonly ComboBox obstacle = Choose("길어깨측", "중앙분리대측", "양쪽 평균");
    private readonly ComboBox betaTerrain = Choose("경사도에 따름", "평지", "경사지");
    private readonly ComboBox weather = Choose("맑음", "약한 비 · 5 mm/h 미만", "비 · 5~10 mm/h", "강한 비 · 10 mm/h 이상",
        "약한 눈 · 0.1 cm/h 미만", "눈 · 0.1~2 cm/h", "강한 눈 · 2 cm/h 이상");
    private readonly ComboBox dayNight = Choose("주간", "야간");
    private readonly NumericUpDown lanes = Number(2, 5);
    private readonly NumericUpDown width = Number(2.75m, 10, 2, .25m, compact: true);
    private readonly NumericUpDown median = Number(0, 100, 2, .5m, compact: true), shoulder = Number(0, 100, 2, .5m, compact: true);
    private readonly NumericUpDown slope = Number(0, 100, 2, .25m), slopeLength = Number(0, 100000, 2, 100, compact: true);
    private readonly NumericUpDown openLanes = Number(1, 3);
    private readonly NumericUpDown tunnelLength = Number(0, 100000, 2, 100, compact: true), workLength = Number(0, 100, 2, .5m, compact: true);
    private readonly NumericUpDown volume = Number(0, 1000000, 0, 100), phf = Number(0, 1, 2, .01m);
    private readonly NumericUpDown light = Number(0, 100, 2), middle = Number(0, 100, 2), heavy = Number(0, 100, 2);
    private readonly ComboBox facility = Choose("일반구간", "터널", "교량");
    private readonly CheckBox work = new() { Text = "차로폐쇄 공사", AutoSize = true };
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly SectionTableView sections = new(SectionLayout.Freeway);
    private readonly TabPage tablePage = new("분석표"), inputPage = new("상세 입력"), resultPage = new("분석 결과");
    private bool detailChanged;
    public SectionTableView? ActiveTable => tabs.SelectedTab == tablePage ? sections : null;
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false, Name = WorkspaceWindow.KeepResultCsv };
    private readonly DataGridView detail = AnalysisResultTable.StackedGrid(hoverOnly: true), forecast = AnalysisResultTable.StackedGrid(hoverOnly: true);

    private readonly HighwayPlan plan;
    private HighwayPlan? designPlan;
    private HighwayResult? result;
    private int analysisGeneration;
    private string? path;
    private FacilityResultView resultView = null!;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => result is { } value ? HighwayReports.Basic(value).Sheet() :
        throw new InvalidDataException("분석을 먼저 실행하세요.");
    private bool loading, dirty;

    public HighwayWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1060, 745);
        MinimumSize = new Size(870, 650);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        var calculate = new AnalysisRunButton(() =>
        {
            if (ActiveTable != null) sections.Run();
            else Guard(() => ShowResult(HighwayAnalysis.Calculate(ReadAnalysisInput())));
        }, command =>
        {
            if (ActiveTable != null) { sections.Run(); return Task.CompletedTask; }
            HighwayInput? captured = null;
            if (!Guard(() => captured = ReadAnalysisInput()) || captured == null) return Task.CompletedTask;
            var revision = analysisGeneration;
            return command.Calculate(this, () => HighwayAnalysis.Calculate(captured),
                () => revision == analysisGeneration, ShowResult, Guard);
        }) { ToolTipText = "F5", Padding = new Padding(8,4,8,4), Margin = new Padding(4) };
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F5) { calculate.PerformClick(); e.SuppressKeyPress = true; }
        };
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
        foreach (var n in Enumerable.Range(1, 6))
        {
            var example = HighwayExamples.Load(n);
            examples.DropDownItems.Add(example.Name, null, (_, _) =>
            {
                if (!ConfirmLeave()) return;
                sections.LoadRows([]);
                LoadInput(example, null);
            });
        }
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        var batch = new ToolStripButton("일괄 분석");
        batch.Click += async (_, _) => await RunBatch(batch);
        toolbar.Items.AddRange([Button("새 분석", () => { if (ConfirmLeave()) NewTable(); }),
            Button("파일 열기", () => Open()), Button("저장", () => Save()), Button("다른 이름으로 저장", () => Save(true)),
            Button(Program.ConvertKhcsCommand, () => Guard(() =>
            {
                if (ActiveTable != null) throw new InvalidDataException(SectionTableView.DetailRequired);
                if (Program.ExportKhcs(this, path, file => HighwayFiles.WriteOfficial(file, ReadInput())))
                    UpdateTitle("KHCS 파일 변환 완료");
            })),
            new ToolStripSeparator(), examples, calculate, export, batch]);
        export.Click += (_, _) => Export();

        plan = new HighwayPlan(ReadInput) { Dock = DockStyle.Fill, Height = 185, TabStop = false };
        tablePage.Controls.Add(sections);
        inputPage.Controls.Add(BuildInput());
        sections.Edited += () => { dirty = true; UpdateTitle("분석표 변경"); };
        sections.Status += message => status.Text = message;
        sections.OpenDetail += item => Guard(() => CopySection(item));
        resultView = new FacilityResultView(() =>
        {
            var output = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), AutoScroll = true };
            var column = Stack();
            detail.Columns.Add("factor", "산정 항목");
            detail.Columns.Add("value", "값");
            detail.Columns.Add("unit", "단위·근거");
            detail.Columns[0].FillWeight = 145;
            forecast.Columns.Add("scenario", "시점");
            forecast.Columns.Add("volume", "교통량 (대/시)");
            forecast.Columns.Add("density", "밀도 (승용차/km/차로)");
            forecast.Columns.Add("los", "서비스수준");
            forecast.Columns.Add("ratio", "교통량 대 용량비");
            forecast.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            forecast.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            column.Controls.Add(forecast);
            column.Controls.Add(detail);
            designPlan = new HighwayPlan(ReadInput, () => result?.Design?.RequiredLanes)
            {
                Dock = DockStyle.Fill, Height = 155, Margin = new Padding(0, 10, 0, 0), TabStop = false, Visible = false,
            };
            column.Controls.Add(designPlan);
            output.Controls.Add(column);
            return output;
        }, detail, forecast);
        resultPage.Controls.Add(resultView);
        tabs.TabPages.AddRange([tablePage, inputPage, resultPage]);
        tabs.SelectedIndexChanged += (_, _) => export.Enabled = ActiveTable != null || result != null;
        var statusBar = new StatusStrip { Dock = DockStyle.Fill };
        statusBar.Items.Add(status);
        var layout = Stack();
        layout.Dock = DockStyle.Fill;
        layout.RowCount = 4;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(FacilityInputLayout.Heading("고속도로 기본구간", 2), 0, 0);
        layout.Controls.Add(toolbar, 0, 1);
        layout.Controls.Add(resultView.WithTabCommand(tabs), 0, 2);
        layout.Controls.Add(statusBar, 0, 3);
        Controls.Add(layout);

        foreach (var value in new[] { lanes, width, median, shoulder, slope, slopeLength, openLanes,
            tunnelLength, workLength, volume, phf, light, middle, heavy, growth, years, aadt, k, d })
        {
            value.ValueChanged += (_, _) => Changed();
        }
        foreach (var combo in new[] { speed, obstacle, betaTerrain, weather, dayNight, speedLimit, mode, designDemand, expansionLevel, targetLevel, facility })
            combo.SelectedIndexChanged += (_, _) => Changed();
        foreach (var box in new[] { name, route, routeNumber, direction, start, end })
            box.TextChanged += (_, _) => Changed();
        work.CheckedChanged += (_, _) => Changed();
        FacilityDetails.InCard("highway", "geometry", width, median, shoulder, obstacle, slope, slopeLength, betaTerrain);
        FacilityDetails.InCard("highway", "weather", weather, dayNight);
        FacilityDetails.InCard("highway", "route", route, routeNumber, direction);
        FacilityDetails.InCard("highway", "location", start, end);
        NewTable();
        FacilityInputLayout.RegisterNumericDefaults(this);
        DefaultHints.RecordField(phf);
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private void NewTable()
    {
        sections.LoadRows([]);
        LoadInput(new(), null);
        tabs.SelectedTab = tablePage;
    }

    private void CopySection(SectionAnalysis item)
    {
        var input = FreewaySectionProject.ToDetail(item, sections.SelectedRoute);
        if (detailChanged && AppMessage.Show(this, "저장하지 않은 상세 입력을 덮어쓸까요?", "상세 입력 열기",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var notes = new List<string>();
        var design = item.Applied.Value(SectionField.Design);
        if (design != input.DesignSpeed) notes.Add($"설계속도 {design}→{input.DesignSpeed} 적용");
        if (item.Applied.Value(SectionField.Other) != 1) notes.Add("기타 보정계수는 상세 입력에서 제외합니다.");
        LoadInput(input, path);
        Changed();
        if (notes.Count > 0) AppMessage.Show(this, string.Join("\n",notes), "상세 입력 적용",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private Task RunBatch(ToolStripItem command) => AnalysisBatchCommand.Run<HighwayInput, HighwayResult>(
        this, command, "고속도로 기본구간", folder => AnalysisBatch.Files(folder, HighwayFiles.IsHighway),
        (folder, files, progress, cancellation) => AnalysisBatch.Run<HighwayInput, HighwayResult>(
            folder, files, HighwayFiles.Read, HighwayAnalysis.Calculate,
            (_, value) => HighwayReports.Basic(value).Sheet(), BatchSummary, progress: progress, cancellation: cancellation),
        text => status.Text = text,
        items => (Parent?.FindForm() as WorkspaceWindow)?.SetBatchResults(this,
            items.Where(item => item.Result != null).Select(item =>
            {
                var value = item.Result!;
                return (item.File, value.Input.Name, value.Design == null ? value.Grade : null,
                    Summary(value).Select(m => (m.Label, $"{m.Value} {m.Unit}".TrimEnd())).ToArray());
            })));

    private static AnalysisSheet BatchSummary(string folder, IReadOnlyList<AnalysisBatch.Item<HighwayInput, HighwayResult>> items)
    {
        List<IReadOnlyList<SheetCell>> rows = [["파일", "구간", "분석 방식", "분석 결과"]];
        foreach (var item in items)
        {
            if (item.Result is { } value)
                rows.Add([Path.GetFileName(item.File), value.Input.Name, ModeLabels[(int)value.Input.Mode],
                    new(string.Join("\n", Summary(value).Select(m => $"{m.Label} {m.Value} {m.Unit}"))) { FitText = true }]);
            else rows.Add([Path.GetFileName(item.File), "", "", new(item.Error ?? "분석 실패") { FitText = true }]);
        }
        return new("고속도로 기본구간 일괄 분석 요약", folder, [new SheetTable(rows, 1)])
            { FitNotes = true, ColumnWidths = [28, 24, 16, 54] };
    }

    private Control BuildInput()
    {
        var road = Fields("도로 조건",
            ("설계속도 (km/h)", speed), ("편도 차로 수", lanes), ("차로폭 (m)", width),
            ("중앙분리대측 여유 (m)", median), ("길어깨측 여유 (m)", shoulder), ("장애물 위치", obstacle),
            ("오르막 종단경사 (%)", slope), ("경사구간 길이 (m)", slopeLength), ("KHCS 지형 분류", betaTerrain));
        var traffic = Fields("교통 조건",
            ("수요 입력 방식", designDemand), ("편도 교통량 (대/시)", volume),
            ("목표연도 AADT (대/일)", aadt), ("설계시간계수 (K)", k), ("중방향계수 (D)", d),
            ("첨두시간계수 (PHF)", phf),
            ("소형 중차량 (%)", light), ("중형 중차량 (%)", middle), ("대형 중차량 (%)", heavy), ("기상", weather), ("시간 조건", dayNight));
        var special = Fields("특수 조건",
            ("구간 유형", facility), ("터널 길이 (m)", tunnelLength),
            ("차로 운영", work), ("개방 차로 수", openLanes), ("공사 연장 (km)", workLength),
            ("제한속도 (km/h)", speedLimit));
        var planning = Fields("계획·설계 기준", ("예측 기간 (년)", years),
            ("연평균 증가율 (%)", growth), ("확장 기준 LOS", expansionLevel), ("목표 서비스수준", targetLevel));
        var conditions = FacilityInputLayout.CardFlow(Fields("기본 정보", ("구간명", name), ("분석 방식", mode)),
            road, traffic, special, planning);
        var stack = Stack();
        stack.Controls.Add(plan);
        stack.Controls.Add(conditions);
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), Controls = { stack } };
        var metadata = FacilityInputLayout.Cards(
            Fields("노선 정보", ("노선명", route), ("노선 번호", routeNumber), ("분석 방향", direction)),
            Fields("구간 위치", ("시점 (km)", start), ("종점 (km)", end)));
        var inputTabs = new TabControl { Dock = DockStyle.Fill, Multiline = true };
        inputTabs.TabPages.Add(new TabPage("분석 조건") { Controls = { scroll } });
        inputTabs.TabPages.Add(new TabPage("노선·위치") { Controls = { metadata } });
        return inputTabs;
    }

    private static GroupBox Fields(string title, params (string Label, Control Control)[] fields) =>
        FacilityInputLayout.Fields(title, fields);

    private HighwayMode Mode => (HighwayMode)mode.SelectedIndex;

    private HighwayInput ReadInput() => new()
    {
        Mode = Mode, DesignDemand = (HighwayDesignDemand)designDemand.SelectedIndex, ForecastYears = (int)years.Value,
        AnnualGrowthPercent = growth.Value, ExpansionLevel = (HighwayServiceLevel)expansionLevel.SelectedIndex,
        TargetLevel = (HighwayServiceLevel)targetLevel.SelectedIndex, Aadt = aadt.Value, K = k.Value, D = d.Value,
        Name = name.Text.Trim(), RouteName = route.Text, RouteNumber = routeNumber.Text, Direction = direction.Text,
        StartKm = start.Text, EndKm = end.Text, DesignSpeed = 80 + 20 * speed.SelectedIndex, Lanes = (int)lanes.Value,
        LaneWidth = width.Value, MedianClearance = median.Value, ShoulderClearance = shoulder.Value,
        Obstacle = (HighwayObstacle)obstacle.SelectedIndex, GradePercent = slope.Value, GradeLengthM = slopeLength.Value,
        KhcsSlopingTerrain = betaTerrain.SelectedIndex switch { 1 => false, 2 => true, _ => null },
        Tunnel = facility.SelectedIndex == 1, Bridge = facility.SelectedIndex == 2,
        TunnelLengthM = tunnelLength.Value, WorkZone = work.Checked,
        OpenLanes = (int)openLanes.Value, WorkLengthKm = workLength.Value, Volume = volume.Value, Phf = phf.Value,
        LightPercent = light.Value, MiddlePercent = middle.Value, HeavyPercent = heavy.Value,
        Weather = (HighwayWeather)weather.SelectedIndex, Night = dayNight.SelectedIndex == 1,
        SpeedLimit = speedLimit.SelectedIndex == 0 ? null : 60 + 20 * speedLimit.SelectedIndex,
    };

    private void LoadInput(HighwayInput input, string? destination)
    {
        loading = true;
        try
        {
            mode.SelectedIndex = (int)input.Mode; designDemand.SelectedIndex = (int)input.DesignDemand;
            years.Value = input.ForecastYears; growth.Value = input.AnnualGrowthPercent;
            expansionLevel.SelectedIndex = (int)input.ExpansionLevel; targetLevel.SelectedIndex = (int)input.TargetLevel;
            aadt.Value = input.Aadt; k.Value = input.K; d.Value = input.D;
            name.Text = input.Name; route.Text = input.RouteName; routeNumber.Text = input.RouteNumber;
            direction.Text = input.Direction; start.Text = input.StartKm; end.Text = input.EndKm;
            speed.SelectedIndex = (input.DesignSpeed - 80) / 20; lanes.Value = input.Lanes;
            width.Value = input.LaneWidth; median.Value = input.MedianClearance; shoulder.Value = input.ShoulderClearance;
            obstacle.SelectedIndex = (int)input.Obstacle; slope.Value = input.GradePercent; slopeLength.Value = input.GradeLengthM;
            betaTerrain.SelectedIndex = input.KhcsSlopingTerrain switch { true => 2, false => 1, null => 0 };
            facility.SelectedIndex = input.Tunnel ? 1 : input.Bridge ? 2 : 0;
            tunnelLength.Value = input.TunnelLengthM; work.Checked = input.WorkZone;
            openLanes.Maximum = input.UsesWorkZone ? Math.Min(3, input.Lanes - 1) : 3; openLanes.Value = input.OpenLanes; workLength.Value = input.WorkLengthKm;
            volume.Value = input.Volume; phf.Value = input.Phf; light.Value = input.LightPercent;
            middle.Value = input.MiddlePercent; heavy.Value = input.HeavyPercent;
            weather.SelectedIndex = (int)input.Weather; dayNight.SelectedIndex = input.Night ? 1 : 0;
            speedLimit.SelectedIndex = input.SpeedLimit is { } limit ? (limit - 60) / 20 : 0;
        }
        finally { loading = false; }
        path = destination;
        detailChanged = dirty = false;
        ClearResults();
        tabs.SelectedTab = inputPage;
        RefreshFields();
        FacilityDetails.AfterLoad(this, destination is not null);
        UpdateTitle(destination is null ? "분석 조건을 입력하세요." : "파일 열기 완료 · 입력값을 확인하세요.");
    }

    private void Changed()
    {
        if (loading) return;
        var allowedOpenLanes = work.Checked && Mode != HighwayMode.Design ? Math.Min(3, lanes.Value - 1) : 3;
        if (openLanes.Maximum != allowedOpenLanes)
        {
            loading = true;
            try { openLanes.Maximum = allowedOpenLanes; }
            finally { loading = false; }
        }
        detailChanged = dirty = true;
        ClearResults();
        RefreshFields();
        UpdateTitle("입력 변경 · F5로 분석");
    }

    private void RefreshFields()
    {
        var isDesign = Mode == HighwayMode.Design;
        var isPlanning = Mode == HighwayMode.Planning;
        var useAadt = isDesign && designDemand.SelectedIndex == (int)HighwayDesignDemand.Aadt;
        ShowField(lanes, !isDesign);
        ShowField(work, !isDesign);
        ShowField(openLanes, !isDesign);
        ShowField(workLength, !isDesign);
        ShowField(designDemand, isDesign);
        ShowField(volume, !useAadt, isDesign ? "중방향 설계시간 교통량 (대/시)" : "편도 첨두시간 교통량 (대/시)");
        ShowField(aadt, useAadt);
        ShowField(k, useAadt);
        ShowField(d, useAadt);
        ShowField(years, isPlanning);
        ShowField(growth, isPlanning);
        ShowField(expansionLevel, isPlanning);
        ShowField(targetLevel, isDesign);
        targetLevel.Parent!.Parent!.Visible = isPlanning || isDesign;
        plan.Visible = !isDesign;
        slopeLength.Enabled = slope.Value >= 2 || betaTerrain.SelectedIndex == 2;
        tunnelLength.Enabled = facility.SelectedIndex == 1;
        openLanes.Enabled = workLength.Enabled = work.Checked;
        speedLimit.Enabled = weather.SelectedIndex != 0 || dayNight.SelectedIndex == 1;
        plan.Invalidate();
    }

    private static void ShowField(Control control, bool show, string? text = null) =>
        FacilityInputLayout.SetField(control, show, text);

    private void ClearResults()
    {
        analysisGeneration++;
        if (result is not null)
        {
            detail.Rows.Clear();
            forecast.Rows.Clear();
        }
        result = null;
        resultView.Clear();
        AnalysisPresentation.Set(this, null, null);
        detail.Visible = forecast.Visible = false;
        if (designPlan != null) designPlan.Visible = false;
        export.Enabled = false;
    }

    private HighwayInput ReadAnalysisInput()
    {
        if (phf.Value <= 0)
            throw new FacilityInputError("첨두시간계수(PHF)는 0 초과 1 이하여야 합니다.", phf);
        return ReadInput();
    }

    private void ShowResult(HighwayResult calculated)
    {
        analysisGeneration++;
        result = calculated;
        var summary = Summary(calculated).Select(metric =>
            (metric.Unit.Length == 0 ? metric.Label : $"{metric.Label} ({metric.Unit})", metric.Value)).ToArray();
        resultView.Present(HighwayReports.Basic(calculated).Explain(), summary);
        AnalysisPresentation.Set(this, calculated.Design is null ? calculated.Grade : null,
            "2026 도로용량편람",
            calculated.Design is null ? [.. summary, ("교통량 대 용량비 (v/c)", ResultNumber.Format(calculated.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive))] : summary);

        detail.Rows.Clear();
        foreach (var row in ResultRows(calculated)) detail.Rows.Add(row.Label, row.Value, row.Unit);
        tabs.SelectedTab = resultPage;
        FitTable(detail);
        forecast.Rows.Clear();
        foreach (var row in ForecastRows(calculated)) forecast.Rows.Add(row);
        forecast.Visible = calculated.Planning is not null;
        if (forecast.Visible) FitTable(forecast);
        designPlan!.Visible = calculated.Design?.RequiredLanes is <= 8;
        designPlan.Invalidate();
        export.Enabled = true;
        var basis = ModeLabels[(int)Mode];
        UpdateTitle(calculated.CapacityExceeded || calculated.Planning?.Future.CapacityExceeded == true
            ? $"{basis} 완료 · 용량을 초과한 시점의 밀도는 등급 경계인 28.0 초과로 표시합니다." : $"{basis} 완료");
    }

    private static void FitTable(DataGridView grid)
    {
        grid.Visible = true;
        grid.Height = grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + grid.ColumnHeadersHeight + 3;
        grid.ClearSelection();
    }

    private static IEnumerable<(string Label, string Value, string Unit)> Summary(HighwayResult result)
    {
        if (result.Design is { } design)
        {
            yield return ("중방향 설계시간 교통량", FacilityReport.Value(design.Ddhv, "0"), "대/시");
            yield return ("차로당 서비스교통량", ResultNumber.Format(design.ServiceFlowPerLane, 0, ResultMeasure.Supply), "대/시");
            yield return ("목표 서비스수준", result.Input.TargetLevel.ToString(), "");
            yield return ("필요 편도 차로 수", design.RequiredLanes.ToString("N0", CultureInfo.CurrentCulture), "차로");
        }
        else if (result.Planning is { } planning)
        {
            var timing = planning.YearsToExpansion switch
            {
                null => "미도달",
                0 => "현재",
                < .1 => "0.1년 미만",
                double years when double.IsPositiveInfinity(years) => "계산값 ∞",
                double years => $"{Display(years)}년 후",
            };
            yield return ("첨두시간 교통량", FacilityReport.Value((double)result.Input.Volume, "0"), "대/시");
            yield return ("확장 기준 도달", timing, "");
            yield return ("확장 기준 서비스수준", result.Input.ExpansionLevel.ToString(), "");
            yield return ($"LOS {result.Input.ExpansionLevel} 서비스교통량", FacilityReport.Value(planning.ExpansionServiceFlow, "0"), "대/시");
            yield return ("용량", ResultNumber.Format(result.Capacity, 0, ResultMeasure.Supply), "대/시");
        }
        else
        {
            yield return ("첨두시간 교통량", FacilityReport.Value((double)result.Input.Volume, "0"), "대/시");
            yield return ("밀도", Density(result.EstimatedDensity), "승용차/km/차로");
            yield return ("서비스수준", result.Grade, "");
            yield return ("용량", ResultNumber.Format(result.Capacity, 0, ResultMeasure.Supply), "대/시");
        }
    }

    private static IEnumerable<string[]> ForecastRows(HighwayResult result)
    {
        if (result.Planning is not { } planning) yield break;
        yield return ["현재", FacilityReport.Value((double)result.Input.Volume, "0"), Density(result.EstimatedDensity),
            result.Grade, ResultNumber.Format(result.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive)];
        var future = planning.Future;
        yield return [$"{result.Input.ForecastYears}년 후", FacilityReport.Value(future.Volume, "0"), Density(future.EstimatedDensity),
            future.Grade, ResultNumber.Format(future.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive)];
    }

    private static IEnumerable<(string Label, string Value, string Unit)> ResultRows(HighwayResult value)
    {
        yield return ("계산 기준", "2026 도로용량편람", "");
        if (value.Design is { } design)
        {
            yield return ("첨두설계시간 교통량 (PDDHV)", FacilityReport.Value(value.PeakFlow, "0"), "대/시 · 식 2-6");
            if (design.RequiredLanes == 3 && design.ExactLanes <= 2)
                yield return ("편도 2차로 서비스교통량", FacilityReport.Value(design.TwoLaneServiceFlow, "0"),
                    "대/시 · 2차로 보정 기준에서 설계 수요 초과");
            yield return ("산정 차로 수 (올림 전)", design.ExactLanes.ToString("N2", CultureInfo.CurrentCulture), "차로 · 식 2-10");
        }
        else
        {
            yield return ("첨두환산교통류율", FacilityReport.Value(value.PeakFlow, "0"), "대/시 · 식 2-5");
            if (value.Planning is { } planning)
            {
                yield return ("장래 첨두환산교통류율", FacilityReport.Value(planning.Future.PeakFlow, "0"), "대/시 · 식 2-5");
                if (planning.YearsToExpansion is { } yearsToExpansion)
                    yield return ("확장 기준 도달 기간 (상세)", Factor(yearsToExpansion), "년 · 식 2-7");
            }
            else
                yield return ("교통량 대 용량비 (V/c)", ResultNumber.Format(value.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive), "표 2-7");
        }
        yield return ("차로당 기본 용량", ResultNumber.Format(value.BaseCapacity, 0, ResultMeasure.Supply), value.Input.UsesWorkZone ? "승용차/시/차로 · 표 2-13" : "승용차/시/차로 · 표 2-7");
        yield return ("차로폭·측방여유폭 보정", Factor(value.WidthFactor), "표 2-1");
        yield return ("중차량 보정", Factor(value.HeavyVehicleFactor), "용량 산정 · 식 2-3");
        if (value.Input.LightPercent > 0) yield return ("소형 중차량 환산계수", Factor(value.LightPce), "승용차/대");
        if (value.Input.MiddlePercent > 0) yield return ("중형 중차량 환산계수", Factor(value.MiddlePce), "승용차/대");
        if (value.Input.HeavyPercent > 0) yield return ("대형 중차량 환산계수", Factor(value.HeavyPce), "승용차/대");
        if (value.Input.Tunnel) yield return ("터널 연장 보정", Factor(value.TunnelFactor), "표 2-6");
        if (value.Input.UsesWorkZone)
        {
            yield return ("차로폐쇄 보정", Factor(value.ClosureFactor), "표 2-14");
            yield return ("공사 연장 보정", Factor(value.WorkLengthFactor), "표 2-15");
        }
        if (value.Input.Weather != HighwayWeather.Clear) yield return ("기상 보정", Factor(value.WeatherFactor), "표 2-20");
        if (value.Input.Night) yield return ("야간 보정", Factor(value.NightFactor), "표 2-20");
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (SignalFiles.IsSignal(file)) { windows.ShowSignal(file); return; }
            if (TwoLaneFiles.IsTwoLane(file)) { windows.ShowTwoLane(file); return; }
            if (MultilaneFiles.IsMultilane(file)) { windows.ShowMultilane(file); return; }
            if (CorridorFiles.IsCorridor(file)) { windows.ShowCorridor(file); return; }
            if (WeavingFiles.IsWeaving(file)) { windows.ShowWeaving(file); return; }
            if (ConnectorFiles.IsConnector(file)) { windows.ShowConnector(file); return; }
            if (!HighwayFiles.IsHighway(file)) { windows.ShowUnsignalized(file); return; }
            if (!ConfirmLeave()) return;
            var imported = !HighwayFiles.IsProjectPath(file);
            var project = FreewaySectionProject.Open(file);
            sections.LoadRows(project.Rows);
            LoadInput(project.Detail, imported ? null : file);
            if (project.Rows.Length > 0) tabs.SelectedTab = tablePage;
            RecentFiles.AddOpened(file);
            if (imported) UpdateTitle($"{Path.GetFileName(file)} 가져오기 완료 · 새 .khca26 파일로 저장할 수 있습니다.");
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
            new FreewaySectionProject(ReadInput(), sections.Snapshot()).Save(destination);
            path = destination; if (chooseFolder) SaveLocation.RememberFile(destination);
            RecentFiles.Add(destination); detailChanged = dirty = false;
            UpdateTitle(migration + "저장 완료");
        });
    }

    private bool ConfirmLeave() => !dirty && !sections.Pending || AppMessage.AskToSaveChanges(this) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void Export()
    {
        if (ActiveTable != null)
        {
            AppMessage.Show(this, SectionTableView.DetailRequired, "결과 CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (result is not { } calculated) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Guard(() =>
        {
            using var output = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true));
            static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
            void Row(string label, string value, string unit = "") =>
                output.WriteLine(string.Join(',', Csv(label), Csv(value), Csv(unit)));
            Row("분석", $"2026 고속도로 기본구간 {ModeLabels[(int)calculated.Input.Mode]}");
            foreach (var (label, value, unit) in Summary(calculated)) Row(label, value, unit);
            if (calculated.Planning is not null)
            {
                output.WriteLine();
                output.WriteLine(string.Join(',', forecast.Columns.Cast<DataGridViewColumn>().Select(column => Csv(column.HeaderText))));
                foreach (var row in ForecastRows(calculated)) output.WriteLine(string.Join(',', row.Select(Csv)));
                output.WriteLine();
            }
            foreach (var (label, value, unit) in ResultRows(calculated)) Row(label, value, unit);
            SaveLocation.RememberFile(dialog.FileName);
            UpdateTitle("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action, message => status.Text = message);

    private void UpdateTitle(string message)
    {
        var current = path is null ? name.Text : Path.GetFileName(path);
        Text = $"고속도로 기본구간 · {Program.ProductName}{(current.Length == 0 ? "" : $" · {current}")}{(dirty ? " *" : "")}";
        status.Text = message;
    }

    private static string Density(double? density) => density is { } estimated ? ResultNumber.Format(estimated, 1, ResultMeasure.LowerInclusive) : "28.0 초과";
    private static string Display(double value) => (Math.Floor(Math.Round(value * 10, 9)) / 10).ToString("N1", CultureInfo.CurrentCulture);
    private static string Factor(double value) => value.ToString("0.000", CultureInfo.CurrentCulture);
    private static TableLayoutPanel Stack() => new() { ColumnCount = 1, Dock = DockStyle.Top, AutoSize = true };
    private static ComboBox Choose(params string[] values)
    {
        var control = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 175 };
        control.Items.AddRange(values);
        return control;
    }
    private static NumericUpDown Number(decimal min, decimal max, int digits = 0, decimal step = 1, bool compact = false) =>
        new FacilityNumberInput(compact) { Minimum = min, Maximum = max, DecimalPlaces = digits, Increment = step, ThousandsSeparator = max >= 1000 };
    private static ToolStripButton Button(string label, Action click)
    {
        var item = new ToolStripButton(label) { Padding = new Padding(7, 3, 7, 3), Margin = new Padding(2) };
        item.Click += (_, _) => click();
        return item;
    }
}
