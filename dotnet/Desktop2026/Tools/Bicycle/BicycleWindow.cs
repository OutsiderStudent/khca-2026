using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class BicycleWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => tables.ImportedTitle ?? name.Text;
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    private readonly DocumentEdits edits = new();

    private readonly SectionTabs mainTabs;
    private readonly AnalysisWindows windows;
    private readonly TabPage trafficPage = new("방향별 교통량"), signalPage = new("교차로 신호조건"), urbanPage = new("도시가로 부분 구간");
    private readonly TableLayoutPanel urbanTables = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
        RowStyles = { new RowStyle(SizeType.Percent, 55), new RowStyle(SizeType.Percent, 45) } };
    private readonly Control signalCard;
    private readonly TabPage resultPage = new("분석 결과");
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly ComboBox mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly ComboBox direction = Choice("일방통행", "양방통행");
    private readonly TextBox name = new() { Width = 220 };
    private readonly TextBox segmentName = new() { Width = 180 }, manager = new() { Width = 150 }, surveyDate = new() { Width = 125 };
    private readonly ComboBox timePeriod = Choice("선택 안 함", "오전 첨두", "오후 첨두", "비첨두", "주말");
    private readonly ComboBox bikeType = Choice("선택 안 함", "자전거 전용도로", "자전거 전용차로", "자전거·보행자 겸용도로 (분리형)");
    private readonly ComboBox installType = Choice("선택 안 함", "독립 설치형", "차도 설치형", "보도 설치형");
    private readonly DataGridView traffic = Grid("방향·수단", "평균속도 (km/h)", "표준편차 (km/h)", "교통량 (대/시)");
    private readonly DataGridView signals = Grid("신호 유형", "녹색시간 (초)", "주기 (초)", "횡단길이 (m)",
        "유효폭 (m, 선택)", "자전거 (대/시, 선택)", "전동PMD (대/시, 선택)");
    private readonly DataGridView segments = Grid("길이 (km)", "평균 통행속도 (km/h)");
    private readonly DataGridView resultGrid = AnalysisResultTable.Grid(["산정 항목", "값", "단위·근거"], [], hoverOnly: true);
    private readonly FacilityResultView resultView;
    private FacilityReport? report;
    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => report?.Sheet() ??
        throw new InvalidDataException("자전거도로 분석을 먼저 실행하세요.");
    private readonly Dictionary<string, (Label Label, TextBox Box)> fields = new();
    private readonly ToolStripStatusLabel status = new();
    private static readonly string[] SignalKinds = ["차량 직진신호", "횡단보도 보행신호"];
    private readonly FacilityPreview facilityPreview;
    private string? path;

    public BicycleWindow(AnalysisWindows windows, string? requested = null)
    {
        this.windows = windows;
        Text = $"자전거도로 · {Program.ProductName}";
        ClientSize = new(1030, 640);
        MinimumSize = new(770, 460);
        StartPosition = FormStartPosition.CenterScreen;
        mode.Items.AddRange(["기본구간", "신호교차로", "도시가로"]);
        var basics = FacilityInputLayout.FormRows();
        var geometry = FacilityInputLayout.FormRows();
        var demand = FacilityInputLayout.FormRows();
        void Add(TableLayoutPanel rows, string caption, Control control)
        {
            var label = FacilityInputLayout.AddField(rows, caption, control);
            if (rows != basics && control is TextBox box) fields.Add(caption, (label, box));
        }
        Add(basics, "시설 명칭", name);
        Add(basics, "분석 유형", mode);
        Add(basics, "통행 방향", direction);
        Add(basics, "구간명", segmentName);
        Add(basics, "관리자", manager);
        Add(basics, "조사일자", surveyDate);
        Add(basics, "조사시간대", timePeriod);
        Add(geometry, "자전거도로 유형", bikeType);
        Add(geometry, "설치 유형", installType);
        foreach (var label in new[] { "폭 (m)", "좌측 여유폭 (m)", "우측 여유폭 (m)", "좌측 장애물 거리 (m, 선택)", "우측 장애물 거리 (m, 선택)" })
            Add(geometry, label, new TextBox { Width = 80 });
        foreach (var label in new[] { "일반자전거 교통량 (대/시)", "전동PMD 교통량 (대/시)" })
            Add(demand, label, new TextBox { Width = 80 });
        demandCard = FacilityInputLayout.FormCard("교통 조건", demand);
        var options = FacilityInputLayout.Cards(FacilityInputLayout.FormCard("기본 정보", basics),
            FacilityInputLayout.FormCard("시설 조건", geometry), demandCard);
        traffic.Columns[0].ReadOnly = true;
        FacilityInputLayout.GroupWholeQuantities(traffic, 3);
        var types = new DataGridViewComboBoxColumn { HeaderText = "신호 유형" };
        types.Items.AddRange(SignalKinds);
        signals.Columns.RemoveAt(0);
        signals.Columns.Insert(0, types);
        FacilityInputLayout.GroupWholeQuantities(signals, 5, 6);
        signals.AllowUserToAddRows = signals.AllowUserToDeleteRows = true;
        signals.DefaultValuesNeeded += (_, e) => e.Row.Cells[0].Value = SignalKinds[0];
        segments.AllowUserToAddRows = segments.AllowUserToDeleteRows = true;
        signals.RowHeadersVisible = segments.RowHeadersVisible = true;
        resultGrid.ReadOnly = true;
        // Native grid tooltips can remain visible after leaving the tool.
        resultGrid.ShowCellToolTips = false;
        resultView = new FacilityResultView(() => FacilityInputLayout.GridCard("자전거도로 산정 결과", resultGrid), resultGrid);
        resultPage.Controls.Add(resultView);
        var basicPage = new TabPage("기본 조건") { Controls = { options } };
        trafficPage.Controls.Add(FacilityInputLayout.GridCard("방향별 교통량", traffic));
        signalCard = FacilityInputLayout.GridCard("교차로 신호조건", signals);
        signalPage.Controls.Add(signalCard);
        urbanTables.Dock = DockStyle.Top;
        urbanTables.Height = 500;
        urbanPage.Controls.Add(new Panel { Dock = DockStyle.Fill, AutoScroll = true, Controls = { urbanTables } });
        urbanTables.Controls.Add(FacilityInputLayout.GridCard("도시가로 부분 구간", segments), 0, 0);
        tabs.TabPages.AddRange([basicPage, resultPage]);
        mode.SelectedIndexChanged += (_, _) => UpdateMode();
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var calculate = AnalysisRunButton.For(this, () => edits.Revision, Guard,
            ReadAnalysisInput, input => (Input: input, Result: BicycleAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result), table: () => tables.Active);
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        void AddCommand(string text, Action action) => toolbar.Items.Add(text, null, (_, _) => Guard(action));
        AddCommand("새 분석", NewTable);
        AddCommand("파일 열기", () => Open());
        AddCommand("저장", Save);
        AddCommand("다른 이름으로 저장", () => Save(saveAs: true));
        AddCommand(Program.ConvertKhcsCommand, () =>
        {
            var input = tables.Active is null ? ReadInput() : tables.Exchange<BicycleInput>();
            if (Program.ExportKhcs(this, path, file => BicycleFiles.WriteOfficial(file, input)))
                status.Text = input.Mode == BicycleMode.Urban && input.Signals.Count == 0
                    ? "KHCS 저장 완료 · 베타 분석에는 신호교차로 1개 이상이 필요합니다."
                    : "KHCS 파일 변환 완료";
        });
        toolbar.Items.Add(calculate);
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        string[] exampleLabels =
        [
            "기본구간 · 자전거 전용",
            "기본구간 · 보행자 혼합",
            "기본구간 · 자전거·개인형 이동장치·보행자 혼합",
            "신호교차로 · 자전거 전용",
            "신호교차로 · 개인형 이동장치와 횡단보도 신호",
            "도시가로 · 부분 구간과 신호교차로",
        ];
        for (var i = 1; i <= 6; i++)
        {
            var index = i;
            examples.DropDownItems.Add($"예제 {index} · {exampleLabels[index - 1]}", null, (_, _) => Guard(() => OpenDetail(BicycleExamples.Load(index), null)));
        }
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        facilityPreview = new FacilityPreview(DrawFacility);
        foreach (var field in fields.Values)
            field.Box.TextChanged += (_, _) => UpdateFacilityPreview();
        mode.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        direction.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        bikeType.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        installType.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        foreach (var grid in new[] { signals, segments })
        {
            grid.CurrentCellChanged += (_, _) => UpdateFacilityPreview();
            grid.CellValueChanged += (_, _) => UpdateFacilityPreview();
            grid.RowsAdded += (_, _) => UpdateFacilityPreview();
            grid.RowsRemoved += (_, _) => UpdateFacilityPreview();
        }
        tabs.SelectedIndexChanged += (_, _) => UpdateFacilityPreview();
        mainTabs = FacilityInputLayout.Pages(tables, tabs, resultPage, facilityPreview);
        Controls.Add(FacilityInputLayout.View("자전거도로", 14, resultView.WithTabCommand(mainTabs)));
        Controls.Add(toolbar);
        Controls.Add(strip);
        InitTable();
        edits.Attach(this, () => Guard(Save), [mode, direction, name, segmentName, manager, surveyDate, timePeriod, bikeType, installType, traffic, signals, segments, .. fields.Values.Select(field => field.Box)]);
        FacilityDetails.InCard("bicycle", "survey", segmentName, manager, surveyDate, timePeriod);
        sectionGeometry = FacilityDetails.InCard("bicycle", "geometry", bikeType, installType, fields["좌측 장애물 거리 (m, 선택)"].Box,
            fields["우측 장애물 거리 (m, 선택)"].Box);
        Disposed += (_, _) => { trafficPage.Dispose(); signalPage.Dispose(); urbanPage.Dispose(); };
        NewTable();
        UpdateFacilityPreview();
        if (requested is not null) Open(requested);
    }

    private static ComboBox Choice(params string[] values)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        combo.Items.AddRange(values);
        return combo;
    }

    private static DataGridView Grid(params string[] labels)
    {
        var grid = new BufferedInputGrid { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window };
        foreach (var heading in labels)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = heading, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private Control? demandCard;
    private FacilityDetails? sectionGeometry;

    private void UpdateMode()
    {
        var basic = mode.SelectedIndex == 0;
        var urban = mode.SelectedIndex == 2;
        if (demandCard is not null) demandCard.Visible = !basic;
        if (sectionGeometry is not null) sectionGeometry.Visible = basic;
        var width = fields["폭 (m)"];
        width.Label.Text = width.Box.AccessibleName = basic ? "주행 가능 노면폭 (m)" : "기본 유효폭 (m)";
        foreach (var (key, field) in fields)
        {
            var geometry = key.Contains("여유폭", StringComparison.Ordinal) || key.Contains("장애물", StringComparison.Ordinal);
            field.Label.Visible = field.Box.Visible = key == "폭 (m)" || (geometry ? basic : !basic);
        }
        var applicable = basic ? trafficPage : urban ? urbanPage : signalPage;
        if (urban && signalCard.Parent != urbanTables) urbanTables.Controls.Add(signalCard, 0, 1);
        if (!urban && signalCard.Parent != signalPage) signalPage.Controls.Add(signalCard);
        if (tabs.TabPages.Count != 2 || tabs.TabPages[1] != applicable)
        {
            if (tabs.TabPages.Count > 1) tabs.TabPages.RemoveAt(1);
            tabs.TabPages.Add(applicable);
        }
    }

    private void LoadInput(BicycleInput input, string? source = null, bool showTable = false)
    {
        if (!Enum.IsDefined(input.Mode) || input.Forward.Count != 3 || input.Reverse.Count != 3)
            throw new InvalidDataException("자전거도로 분석 유형 또는 방향별 교통조건을 확인하세요.");
        path = source;
        name.Text = input.Name;
        segmentName.Text = input.SegmentName;
        manager.Text = input.Manager;
        surveyDate.Text = input.SurveyDate;
        timePeriod.SelectedIndex = Math.Clamp(input.TimePeriod + 1, 0, timePeriod.Items.Count - 1);
        bikeType.SelectedIndex = Math.Clamp(input.BikeType + 1, 0, bikeType.Items.Count - 1);
        installType.SelectedIndex = Math.Clamp(input.InstallType + 1, 0, installType.Items.Count - 1);
        mode.SelectedIndex = (int)input.Mode - 1;
        direction.SelectedIndex = input.TwoWay ? 1 : 0;
        double?[] values = [input.Width, input.LeftClearance, input.RightClearance, input.LeftObstacleDistance,
            input.RightObstacleDistance, input.Bikes, input.Pmd];
        for (var i = 0; i < values.Length; i++)
            fields.Values.ElementAt(i).Box.Text = values[i] is { } value
                ? i < 5 ? value.ToString(CultureInfo.CurrentCulture) : FacilityInputLayout.WholeQuantity(value)
                : "";
        traffic.Rows.Clear();
        string[] trafficLabels = ["분석방향 일반자전거", "분석방향 전동PMD", "분석방향 보행자",
            "반대방향 일반자전거", "반대방향 전동PMD", "반대방향 보행자"];
        var flows = input.Forward.Concat(input.Reverse).ToArray();
        for (var i = 0; i < flows.Length; i++)
            traffic.Rows.Add(trafficLabels[i], flows[i].Mean, flows[i].Deviation, flows[i].Volume);
        signals.Rows.Clear();
        segments.Rows.Clear();
        foreach (var signal in input.Signals)
        {
            var row = signals.Rows.Add(SignalKinds[signal.Pedestrian ? 1 : 0], signal.Green, signal.Cycle, signal.Crossing,
                signal.Width, signal.Bikes, signal.Pmd);
            signals.Rows[row].Tag = (input.Mode, signal);
        }
        foreach (var segment in input.Segments) segments.Rows.Add(segment.Length, segment.Speed);
        resultGrid.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        report = null;
        mainTabs.Present(showTable);
        tabs.SelectedIndex = 0;
        status.Text = source is null ? "분석 유형과 교통조건을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        FacilityDetails.AfterLoad(this, source is not null);
        edits.Reset(replaceInput: true);
    }

    private BicycleInput ReadInput(bool preserveInactive = false)
    {
        if (!traffic.EndEdit() || !signals.EndEdit() || !segments.EndEdit()) throw new InvalidDataException("편집 중인 입력을 확인하세요.");
        static double? Number(object? input, string label)
        {
            var text = Convert.ToString(input)?.Trim();
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var result) &&
                double.IsFinite(result)) return result;
            throw new InvalidDataException($"{label} 값을 확인하세요.");
        }
        double? Field(string key)
        {
            var box = fields[key].Box;
            try { return Number(box.Text, key); }
            catch (InvalidDataException error) { throw new FacilityInputError(error.Message, box); }
        }
        static double? Cell(DataGridViewRow row, int column)
        {
            var cell = row.Cells[column];
            try { return Number(cell.Value, $"{row.Index + 1}행 {row.DataGridView!.Columns[column].HeaderText}"); }
            catch (InvalidDataException error) { throw new FacilityInputError(error.Message, cell); }
        }
        var basic = mode.SelectedIndex == 0;
        var urban = mode.SelectedIndex == 2;
        var analysisMode = (BicycleMode)(mode.SelectedIndex + 1);
        double? Timing(DataGridViewRow row, int column) => urban || (preserveInactive && basic) ? Cell(row, column) : Cell(row, column) ?? 0;
        BicycleSignal ReadSignal(DataGridViewRow row)
        {
            var pedestrian = row.Cells[0].Value as string == SignalKinds[1];
            return new(Timing(row, 1), Timing(row, 2), pedestrian, Timing(row, 3), Cell(row, 4), Cell(row, 5), Cell(row, 6))
            {
                KhcsSignalLabel = row.Tag is ValueTuple<BicycleMode, BicycleSignal> original &&
                    (original.Item1 == analysisMode || preserveInactive && basic) && original.Item2.Pedestrian == pedestrian ? original.Item2.KhcsSignalLabel : null,
            };
        }
        BicycleFlow Flow(DataGridViewRow row) => new(Cell(row, 1), Cell(row, 2), Cell(row, 3));
        var forward = basic || preserveInactive ? traffic.Rows.Cast<DataGridViewRow>().Take(3).Select(Flow).ToArray() : [new(), new(), new()];
        var twoWay = direction.SelectedIndex == 1;
        var reverse = basic || preserveInactive ? traffic.Rows.Cast<DataGridViewRow>().Skip(3).Select(Flow).ToArray() : [new(), new(), new()];
        return new()
        {
            Name = name.Text, Mode = analysisMode, TwoWay = twoWay,
            SegmentName = segmentName.Text, Manager = manager.Text, SurveyDate = surveyDate.Text,
            TimePeriod = timePeriod.SelectedIndex - 1, BikeType = bikeType.SelectedIndex - 1, InstallType = installType.SelectedIndex - 1,
            Width = Field("폭 (m)") ?? 0, LeftClearance = basic || preserveInactive ? Field("좌측 여유폭 (m)") ?? 0 : 0,
            RightClearance = basic || preserveInactive ? Field("우측 여유폭 (m)") ?? 0 : 0,
            LeftObstacleDistance = basic || preserveInactive ? Field("좌측 장애물 거리 (m, 선택)") : null,
            RightObstacleDistance = basic || preserveInactive ? Field("우측 장애물 거리 (m, 선택)") : null,
            Bikes = basic && !preserveInactive ? 0 : Field("일반자전거 교통량 (대/시)") ?? 0, Pmd = basic && !preserveInactive ? 0 : Field("전동PMD 교통량 (대/시)") ?? 0,
            Forward = forward, Reverse = reverse,
            Signals = basic && !preserveInactive ? [] : signals.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                .Select(ReadSignal).ToArray(),
            Segments = urban || preserveInactive ? segments.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                .Select(row => new BicycleSegment(Cell(row, 0), Cell(row, 1))).ToArray() : [],
        };
    }

    private static DataGridViewRow? PreviewRow(DataGridView grid) => grid.CurrentRow is { IsNewRow: false } active
        ? active : grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => !row.IsNewRow);

    private DataGridViewRow? PreviewSignalRow() => PreviewRow(signals);

    private void UpdateFacilityPreview()
    {
        var road = mode.SelectedIndex == 0;
        var urban = mode.SelectedIndex == 2;
        var size = FacilityPreview.Display(FacilityPreview.Number(fields["폭 (m)"].Box.Text), " m");
        double? SignalInput(int index) => FacilityPreview.Number(PreviewSignalRow()?.Cells[index].Value);
        var green = SignalInput(1);
        var cycle = SignalInput(2);
        var ratio = green <= cycle && cycle > 0 ? green / cycle * 100 : null;
        var detail = road
            ? $"노면폭 {size}  ·  {direction.Text}\n여유폭  좌 {FacilityPreview.Display(FacilityPreview.Number(fields["좌측 여유폭 (m)"].Box.Text), " m")}  /  우 {FacilityPreview.Display(FacilityPreview.Number(fields["우측 여유폭 (m)"].Box.Text), " m")}"
            : urban
                ? $"기본 유효폭 {size}  ·  부분 구간 {segments.Rows.Cast<DataGridViewRow>().Count(row => !row.IsNewRow)}개  ·  신호 {signals.Rows.Cast<DataGridViewRow>().Count(row => !row.IsNewRow)}개"
                : $"기본 유효폭 {size}  ·  녹색/주기 {FacilityPreview.Display(green, "초")} / {FacilityPreview.Display(cycle, "초")}\n입력한 녹색 비율 {FacilityPreview.Display(ratio, "%")}";
        facilityPreview.UpdatePreview(road ? "자전거도로 기본구간" : urban ? "도시가로 분석 구간" : "자전거도로 신호교차로", detail);
    }

    private void DrawFacility(FacilityDiagram diagram)
    {
        double? Field(string label) => FacilityPreview.Number(fields[label].Box.Text);
        double Reduction(string label) => Field(label) is double distance ? Math.Max(.25 - distance, 0) : 0;
        var total = Field("폭 (m)") + (Field("좌측 여유폭 (m)") ?? 0) + (Field("우측 여유폭 (m)") ?? 0);
        diagram.Bicycle(mode.SelectedIndex, direction.SelectedIndex == 1,
            PreviewSignalRow()?.Cells[0].Value as string == SignalKinds[1],
            total, Reduction("좌측 장애물 거리 (m, 선택)"), Reduction("우측 장애물 거리 (m, 선택)"));
    }

    private BicycleInput ReadAnalysisInput()
    {
        var input = ReadInput();
        if (input.Width < 0 || input.Mode != BicycleMode.Basic && input.Width > 3.5)
            throw new FacilityInputError(input.Mode == BicycleMode.Basic ? "자전거도로 폭에 0 이상의 값을 입력하세요."
                : "자전거도로 폭에 0~3.5 m를 입력하세요.", fields["폭 (m)"].Box);
        return input;
    }

    private void ShowResult(BicycleInput input, BicycleResult result)
    {
        resultGrid.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        report = null;
        resultGrid.Rows.Add("서비스수준", result.Los, "");
        resultGrid.Rows.Add("계산 기준", "2026 도로용량편람", "");
        void Row(string caption, double? value, string unit, int digits = 1, ResultMeasure? measure = null)
        {
            if (value is not double n) return;
            var scale = Math.Pow(10, digits);
            var display = measure is { } rule ? ResultNumber.Format(n, digits, rule) :
                (Math.Floor(Math.Round(n * scale, 9)) / scale).ToString($"N{digits}");
            resultGrid.Rows.Add(caption, display, unit);
        }
        Row("평균 통행속도", result.Speed, "km/h", measure: ResultMeasure.HigherExclusive);
        Row("속도비", result.Ratio, "통행속도 / 자유속도", 2, ResultMeasure.HigherExclusive);
        Row("실질 유효폭", result.Width, "m");
        Row("총 통행시간", result.TravelTime, "초");
        if (result.Signals is { } intersections)
            for (var i = 0; i < intersections.Count; i++)
            {
                var intersection = intersections[i];
                var label = $"교차로 {i + 1}";
                if (intersection.AdjustedInput is { } applied)
                {
                    if (input.Mode == BicycleMode.Signal)
                    {
                        Row($"{label} 베타 적용 주기", applied.Cycle, "초");
                        Row($"{label} 베타 적용 녹색시간", applied.Green, "초");
                        if (applied.Crossing != input.Signals[i].Crossing)
                            Row($"{label} 베타 적용 횡단도 길이", applied.Crossing, "m");
                    }
                    if (applied.Width != input.Signals[i].Width)
                        Row($"{label} 베타 적용 폭", applied.Width, "m", 2);
                    if (applied.Bikes != input.Signals[i].Bikes)
                        Row($"{label} 베타 적용 일반자전거 교통량", applied.Bikes, "대/시");
                    if (applied.Pmd != input.Signals[i].Pmd)
                        Row($"{label} 베타 적용 전동PMD 교통량", applied.Pmd, "대/시");
                }
                Row($"{label} 유효녹색", intersection.EffectiveGreen, "초");
                Row($"{label} 용량", intersection.Capacity, "대/시", 0, ResultMeasure.Supply);
                Row($"{label} 제어지체", intersection.Delay, "초/대", measure: ResultMeasure.LowerExclusive);
            }
        if (result.Passing is { } flows)
            foreach (var flow in flows.Where(row => row.Demand > 0))
                Row($"{(flow.Direction == 1 ? "분석방향" : "반대방향")} {(flow.Mode == 0 ? "일반자전거" : "전동PMD")} 통행속도", flow.Speed, "km/h");
        report = OtherFacilityReports.Bicycle(input, result);
        var measure = input.Mode switch
        {
            BicycleMode.Basic => ("통행속도비", ResultNumber.Format(result.Ratio, 2, ResultMeasure.HigherExclusive)),
            BicycleMode.Signal => ("제어지체 (초/대)", ResultNumber.Format(result.Signals?.FirstOrDefault()?.Delay, 1, ResultMeasure.LowerExclusive)),
            _ => ("평균 통행속도 (km/h)", ResultNumber.Format(result.Speed, 1, ResultMeasure.HigherExclusive)),
        };
        var primary = input.Mode switch
        {
            BicycleMode.Basic => ("분석 방향 교통량 (대/시)", FacilityReport.Value(input.Forward.Sum(row => row.Volume ?? 0), "0")),
            BicycleMode.Signal => ("교차로 수요 (대/시)", FacilityReport.Value(result.Signals?.FirstOrDefault()?.Demand, "0")),
            _ => ("교통량 (대/시)", FacilityReport.Value(input.Bikes + input.Pmd, "0")),
        };
        resultView.Present(report.Explain(), primary, measure, ("서비스수준", result.Los));
        mainTabs.SelectedTab = resultPage;
        var notices = new List<string>();
        if (result.UsesDefaultSpeedRatio)
            notices.Add("분석 방향에서 속도비를 산정할 수 없어 KHCS 베타의 기본값 1.0과 서비스수준 A를 표시했습니다.");
        if (input.Mode != BicycleMode.Basic &&
            input.Signals.Any(signal => signal.Cycle > 300 || signal.Green > 100))
            notices.Add($"표 {(input.Mode == BicycleMode.Signal ? "14-19" : "14-24")}의 신호시간 범위를 초과한 입력에 식 14-26을 적용했습니다.");
        if (result.Signals?.Any(signal => signal.Capacity <= 0 || signal.Demand > signal.Capacity) == true)
            notices.Add("용량이 없거나 수요가 용량을 초과하는 교차로가 있습니다.");
        AnalysisPresentation.Publish(this, "2026 도로용량편람", resultGrid);
        status.Text = notices.Count > 0 ? string.Join(" · ", notices) : "분석 완료";
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        if (tables.IsTable(file)) OpenTable(file);
        else OpenDetail(BicycleFiles.Read(file), file);
        RecentFiles.AddOpened(file);
    });

    private void Save() => Save(saveAs: false);

    private void Save(bool saveAs)
    {
        var destination = saveAs ? null : path;
        var chooseFolder = false;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
            destination = dialog.FileName;
            chooseFolder = true;
        }

        if (ProjectSavePath.Resolve(this, destination, out var migration) is not { } target) return;
        destination = target;
        if (tables.Active is null) BicycleFiles.Write(destination, ReadInput(preserveInactive: true));
        else tables.Save(destination);
        path = destination;
        if (chooseFolder) SaveLocation.RememberFile(destination);
        RecentFiles.Add(destination);
        status.Text = migration + "자전거도로 프로젝트 저장 완료";
        edits.Reset();
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);
}
