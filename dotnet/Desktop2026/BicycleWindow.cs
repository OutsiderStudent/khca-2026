using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class BicycleWindow : Form
{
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
    private readonly DataGridView resultGrid = Grid("결과 항목", "값", "단위");
    private readonly Dictionary<string, (Label Label, TextBox Box)> fields = new();
    private readonly ToolStripStatusLabel status = new();
    private static readonly string[] SignalKinds = ["차량 직진신호", "횡단보도 보행신호"];
    private readonly FacilityPreview facilityPreview;
    private string? path;

    public BicycleWindow(AnalysisWindows windows, string? requested = null)
    {
        Text = $"자전거도로 · {Program.ProductName}";
        ClientSize = new(1030, 640);
        MinimumSize = new(770, 460);
        StartPosition = FormStartPosition.CenterScreen;
        mode.Items.AddRange(["기본구간", "신호교차로", "도시가로"]);
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
        void Add(string caption, Control control, bool numeric = false)
        {
            control.AccessibleName = caption;
            var label = new Label { Text = caption, AutoSize = true, Margin = new Padding(4, 6, 8, 0) };
            options.Controls.Add(label);
            options.Controls.Add(control);
            options.SetFlowBreak(control, true);
            if (numeric && control is TextBox box) fields.Add(caption, (label, box));
        }
        Add("시설 명칭", name);
        Add("분석 유형", mode);
        Add("통행 방향", direction);
        Add("구간명", segmentName);
        Add("관리자", manager);
        Add("조사일자", surveyDate);
        Add("조사시간대", timePeriod);
        Add("자전거도로 유형", bikeType);
        Add("설치 유형", installType);
        foreach (var label in new[] { "폭 (m)", "좌측 여유폭 (m)", "우측 여유폭 (m)", "좌측 장애물 거리 (m, 선택)",
            "우측 장애물 거리 (m, 선택)", "일반자전거 교통량 (대/시)", "전동PMD 교통량 (대/시)" })
            Add(label, new TextBox { Width = 80 }, numeric: true);
        traffic.Columns[0].ReadOnly = true;
        var types = new DataGridViewComboBoxColumn { HeaderText = "신호 유형" };
        types.Items.AddRange(SignalKinds);
        signals.Columns.RemoveAt(0);
        signals.Columns.Insert(0, types);
        signals.AllowUserToAddRows = signals.AllowUserToDeleteRows = true;
        signals.DefaultValuesNeeded += (_, e) => e.Row.Cells[0].Value = SignalKinds[0];
        segments.AllowUserToAddRows = segments.AllowUserToDeleteRows = true;
        signals.RowHeadersVisible = segments.RowHeadersVisible = true;
        resultGrid.ReadOnly = true;
        tabs.TabPages.AddRange([
            new("기본 조건") { Controls = { options } },
            new("방향별 교통량") { Controls = { traffic } },
            new("교차로 신호조건") { Controls = { signals } },
            new("도시가로 부분 구간") { Controls = { segments } },
            new("분석 결과") { Controls = { resultGrid } },
        ]);
        tabs.Selecting += (_, e) =>
        {
            if (e.TabPageIndex is >= 1 and <= 3 && !tabs.TabPages[e.TabPageIndex].Enabled) e.Cancel = true;
        };
        mode.SelectedIndexChanged += (_, _) => UpdateMode();
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var calculate = new ToolStripButton("분석 실행");
        calculate.Click += (_, _) => Guard(() => Run());
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        void AddCommand(string text, Action action) => toolbar.Items.Add(text, null, (_, _) => Guard(action));
        AddCommand("새 분석", () => LoadInput(new()));
        AddCommand("파일 열기", () => Open());
        AddCommand("저장", Save);
        AddCommand("KHCS 내보내기", () =>
        {
            var input = ReadInput();
            if (Program.ExportKhcs(this, path, file => BicycleFiles.WriteOfficial(file, input)))
                status.Text = input.Mode == BicycleMode.Urban && input.Signals.Count == 0
                    ? "KHCS 저장 완료 · 베타 분석에는 신호교차로 1개 이상이 필요합니다."
                    : "KHCS 파일 내보내기 완료";
        });
        toolbar.Items.Add(calculate);
        var examples = new ToolStripDropDownButton("편람 예제");
        for (var i = 1; i <= 6; i++)
        {
            var index = i;
            examples.DropDownItems.Add($"예제 {index}", null, (_, _) => Guard(() => LoadInput(BicycleExamples.Load(index))));
        }
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        facilityPreview = new FacilityPreview(DrawFacility);
        var previewWidth = facilityPreview.AddInput("width", "폭 (m)", value => fields["폭 (m)"].Box.Text = value);
        var previewGreen = facilityPreview.AddInput("green", "녹색 (초)", value => EditPreviewSignal(1, value));
        var previewCycle = facilityPreview.AddInput("cycle", "주기 (초)", value => EditPreviewSignal(2, value));
        var previewSegment = facilityPreview.AddInput("segment", "구간 (km)", value =>
        {
            if (!segments.EndEdit()) return;
            var row = PreviewRow(segments);
            if (row is null)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                row = segments.Rows[segments.Rows.Add(null, null)];
            }
            row.Cells[0].Value = value;
        });
        facilityPreview.AddLink("폭 입력", () => { tabs.SelectedIndex = 0; fields["폭 (m)"].Box.Focus(); });
        var trafficLink = facilityPreview.AddLink("방향별 교통량 입력", () => tabs.SelectedIndex = 1);
        var signalLink = facilityPreview.AddLink("신호조건 입력", () => tabs.SelectedIndex = 2);
        var segmentLink = facilityPreview.AddLink("부분 구간 입력", () => tabs.SelectedIndex = 3);
        void RefreshPreview()
        {
            trafficLink.Visible = mode.SelectedIndex == 0;
            signalLink.Visible = mode.SelectedIndex != 0;
            segmentLink.Visible = mode.SelectedIndex == 2;
            var signal = PreviewSignalRow();
            previewWidth.Sync(fields["폭 (m)"].Box.Text);
            previewGreen.Sync(signal?.Cells[1].Value, mode.SelectedIndex != 0);
            previewCycle.Sync(signal?.Cells[2].Value, mode.SelectedIndex != 0);
            var segment = PreviewRow(segments);
            previewSegment.Sync(segment?.Cells[0].Value, mode.SelectedIndex == 2,
                caption: $"구간 {(segment?.Index ?? 0) + 1} (km)");
            UpdateFacilityPreview();
        }
        foreach (var field in new[] { fields["폭 (m)"].Box, fields["좌측 여유폭 (m)"].Box, fields["우측 여유폭 (m)"].Box })
            field.TextChanged += (_, _) => RefreshPreview();
        mode.SelectedIndexChanged += (_, _) => RefreshPreview();
        direction.SelectedIndexChanged += (_, _) => RefreshPreview();
        bikeType.SelectedIndexChanged += (_, _) => RefreshPreview();
        installType.SelectedIndexChanged += (_, _) => RefreshPreview();
        signals.CurrentCellChanged += (_, _) => RefreshPreview();
        signals.CellValueChanged += (_, _) => RefreshPreview();
        signals.RowsAdded += (_, _) => RefreshPreview();
        signals.RowsRemoved += (_, _) => RefreshPreview();
        segments.RowsAdded += (_, _) => RefreshPreview();
        segments.RowsRemoved += (_, _) => RefreshPreview();
        segments.CurrentCellChanged += (_, _) => RefreshPreview();
        segments.CellValueChanged += (_, _) => RefreshPreview();
        tabs.SelectedIndexChanged += (_, _) =>
        {
            facilityPreview.Visible = tabs.SelectedIndex != 4;
            if (facilityPreview.Visible) RefreshPreview();
        };
        Controls.Add(FacilityPreview.Arrange(facilityPreview, tabs, "자전거도로"));
        Controls.Add(toolbar);
        Controls.Add(strip);
        LoadInput(new());
        RefreshPreview();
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
        var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window };
        foreach (var heading in labels)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = heading, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private void UpdateMode()
    {
        var basic = mode.SelectedIndex == 0;
        var urban = mode.SelectedIndex == 2;
        var width = fields["폭 (m)"];
        width.Label.Text = width.Box.AccessibleName = basic ? "주행 가능 노면폭 (m)" : "기본 유효폭 (m)";
        foreach (var (key, field) in fields)
        {
            var geometry = key.Contains("여유폭", StringComparison.Ordinal) || key.Contains("장애물", StringComparison.Ordinal);
            field.Label.Visible = field.Box.Visible = key == "폭 (m)" || (geometry ? basic : !basic);
        }
        tabs.TabPages[1].Enabled = basic;
        tabs.TabPages[2].Enabled = !basic;
        tabs.TabPages[2].Text = urban ? "교차로 신호조건 (선택)" : "교차로 신호조건";
        tabs.TabPages[3].Enabled = urban;
    }

    private void LoadInput(BicycleInput input, string? source = null)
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
            fields.Values.ElementAt(i).Box.Text = values[i]?.ToString(CultureInfo.CurrentCulture) ?? "";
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
        tabs.SelectedIndex = 0;
        status.Text = source is null ? "분석 유형과 교통조건을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
    }

    private BicycleInput ReadInput()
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
        double? Field(string key) => Number(fields[key].Box.Text, key);
        static double? Cell(DataGridViewRow row, int column) =>
            Number(row.Cells[column].Value, $"{row.Index + 1}행 {row.DataGridView!.Columns[column].HeaderText}");
        var basic = mode.SelectedIndex == 0;
        var urban = mode.SelectedIndex == 2;
        var analysisMode = (BicycleMode)(mode.SelectedIndex + 1);
        double? Timing(DataGridViewRow row, int column) => urban ? Cell(row, column) : Cell(row, column) ?? 0;
        BicycleSignal ReadSignal(DataGridViewRow row)
        {
            var pedestrian = row.Cells[0].Value as string == SignalKinds[1];
            return new(Timing(row, 1), Timing(row, 2), pedestrian, Timing(row, 3), Cell(row, 4), Cell(row, 5), Cell(row, 6))
            {
                KhcsSignalLabel = row.Tag is ValueTuple<BicycleMode, BicycleSignal> original &&
                    original.Item1 == analysisMode && original.Item2.Pedestrian == pedestrian ? original.Item2.KhcsSignalLabel : null,
            };
        }
        BicycleFlow Flow(DataGridViewRow row) => new(Cell(row, 1), Cell(row, 2), Cell(row, 3));
        var forward = basic ? traffic.Rows.Cast<DataGridViewRow>().Take(3).Select(Flow).ToArray() : [new(), new(), new()];
        var twoWay = direction.SelectedIndex == 1;
        var reverse = basic ? traffic.Rows.Cast<DataGridViewRow>().Skip(3).Select(Flow).ToArray() : [new(), new(), new()];
        return new()
        {
            Name = name.Text, Mode = analysisMode, TwoWay = twoWay,
            SegmentName = segmentName.Text, Manager = manager.Text, SurveyDate = surveyDate.Text,
            TimePeriod = timePeriod.SelectedIndex - 1, BikeType = bikeType.SelectedIndex - 1, InstallType = installType.SelectedIndex - 1,
            Width = Field("폭 (m)") ?? 0, LeftClearance = basic ? Field("좌측 여유폭 (m)") ?? 0 : 0,
            RightClearance = basic ? Field("우측 여유폭 (m)") ?? 0 : 0,
            LeftObstacleDistance = basic ? Field("좌측 장애물 거리 (m, 선택)") : null,
            RightObstacleDistance = basic ? Field("우측 장애물 거리 (m, 선택)") : null,
            Bikes = basic ? 0 : Field("일반자전거 교통량 (대/시)") ?? 0, Pmd = basic ? 0 : Field("전동PMD 교통량 (대/시)") ?? 0,
            Forward = forward, Reverse = reverse,
            Signals = basic ? [] : signals.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                .Select(ReadSignal).ToArray(),
            Segments = urban ? segments.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                .Select(row => new BicycleSegment(Cell(row, 0), Cell(row, 1))).ToArray() : [],
        };
    }

    private static DataGridViewRow? PreviewRow(DataGridView grid) => grid.CurrentRow is { IsNewRow: false } active
        ? active : grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => !row.IsNewRow);

    private DataGridViewRow? PreviewSignalRow() => PreviewRow(signals);

    private void EditPreviewSignal(int column, string value)
    {
        if (!signals.EndEdit()) return;
        var row = PreviewSignalRow();
        if (row is null)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            row = signals.Rows[signals.Rows.Add(SignalKinds[0], null, null, null, null, null, null)];
        }
        row.Cells[column].Value = value;
    }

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

    private void DrawFacility(LegacyFacilityDiagram diagram)
    {
        var kind = mode.SelectedIndex switch
        {
            2 => "도시가로상자전거도로",
            1 => "노상자전거도로 - 신호교차로",
            _ when bikeType.SelectedIndex == 3 => "자전거보행자겸용도로",
            _ when direction.SelectedIndex == 1 => "노상자전거도로 - 양방통행",
            _ when installType.SelectedIndex == 2 => "노상자전거도로 - 기본구간",
            _ => "노상자전거도로 - 일방통행",
        };
        diagram.Title(kind);
        var count = signals.Rows.Count - (signals.AllowUserToAddRows ? 1 : 0);
        var selected = facilityPreview.FocusedField == "segment" ? PreviewRow(segments) : PreviewSignalRow();
        diagram.Bicycle(kind, count, selected?.Index ?? -1);
    }

    private void Run(bool compareWithBeta = false)
    {
        var input = ReadInput();
        var result = compareWithBeta ? BicycleAnalysis.CalculateBetaComparison(input) : BicycleAnalysis.Calculate(input);
        resultGrid.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultGrid.Rows.Add("서비스수준", result.Los, "");
        resultGrid.Rows.Add("계산 기준", compareWithBeta ? "KHCS 베타 비교" : "2026 도로용량편람", "");
        void Row(string caption, double? value, string unit, int digits = 1)
        {
            if (value is not double n) return;
            var scale = Math.Pow(10, digits);
            var index = resultGrid.Rows.Add(caption, (Math.Floor(Math.Round(n * scale, 9)) / scale).ToString($"N{digits}"), unit);
            resultGrid[1, index].ToolTipText = n.ToString("G");
        }
        Row("평균 통행속도", result.Speed, "km/h");
        Row("속도비", result.Ratio, "통행속도 / 자유속도", 3);
        Row("실질 유효폭", result.Width, "m");
        Row("총 통행시간", result.TravelTime, "초");
        if (compareWithBeta && input.Mode == BicycleMode.Basic)
        {
            var applied = BicycleAnalysis.BetaBasicGeometry(input);
            if (applied.Width != input.Width) Row("베타 적용 노면폭", applied.Width, "m", 2);
            if (applied.LeftClearance != input.LeftClearance) Row("베타 적용 좌측 여유폭", applied.LeftClearance, "m", 2);
            if (applied.RightClearance != input.RightClearance) Row("베타 적용 우측 여유폭", applied.RightClearance, "m", 2);
            if (applied.LeftObstacleDistance != input.LeftObstacleDistance) Row("베타 적용 좌측 장애물 거리", applied.LeftObstacleDistance, "m", 2);
            if (applied.RightObstacleDistance != input.RightObstacleDistance) Row("베타 적용 우측 장애물 거리", applied.RightObstacleDistance, "m", 2);
        }
        if (compareWithBeta && input.Mode == BicycleMode.Urban)
        {
            var applied = BicycleAnalysis.BetaUrbanDefaults(input);
            if (applied.Width != input.Width) Row("베타 적용 기본 폭", applied.Width, "m", 2);
            if (applied.Bikes != input.Bikes) Row("베타 적용 기본 일반자전거 교통량", applied.Bikes, "대/시");
            if (applied.Pmd != input.Pmd) Row("베타 적용 기본 전동PMD 교통량", applied.Pmd, "대/시");
        }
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
                Row($"{label} 용량", intersection.Capacity, "대/시");
                Row($"{label} 제어지체", intersection.Delay, "초/대");
            }
        if (result.Passing is { } flows)
            foreach (var flow in flows.Where(row => row.Demand > 0))
                Row($"{(flow.Direction == 1 ? "분석방향" : "반대방향")} {(flow.Mode == 0 ? "일반자전거" : "전동PMD")} 통행속도", flow.Speed, "km/h");
        tabs.SelectedIndex = 4;
        var notices = new List<string>();
        if (compareWithBeta) notices.Add("KHCS 베타 비교 완료");
        if (result.UsesDefaultSpeedRatio)
            notices.Add("분석 방향에서 속도비를 산정할 수 없어 KHCS 베타의 기본값 1.0과 서비스수준 A를 표시했습니다.");
        if (compareWithBeta && input.Mode == BicycleMode.Basic &&
            input.Forward.Concat(input.TwoWay ? input.Reverse : []).Any(flow =>
                flow.Mean is < 0 or > 25 || flow.Deviation is < 0 or > 25 || flow.Volume is < 0 or > 9999))
            notices.Add("표 14-5의 속도·표준편차·교통량 범위를 벗어난 입력이 있습니다.");
        if (compareWithBeta && input.Mode == BicycleMode.Urban &&
            input.Segments.Any(segment => segment.Length is < 0 or > 9999 || segment.Speed is < 0 or > 9999))
            notices.Add("표 14-23의 길이·속도 범위를 벗어난 부분 구간이 있습니다.");
        if (!compareWithBeta && input.Mode != BicycleMode.Basic &&
            input.Signals.Any(signal => signal.Cycle > 300 || signal.Green > 100))
            notices.Add($"표 {(input.Mode == BicycleMode.Signal ? "14-19" : "14-24")}의 신호시간 범위를 초과한 입력에 식 14-26을 적용했습니다.");
        if (result.Signals?.Any(signal => signal.Capacity <= 0 || signal.Demand > signal.Capacity) == true)
            notices.Add("용량이 없거나 수요가 용량을 초과하는 교차로가 있습니다.");
        AnalysisPresentation.Publish(this, compareWithBeta ? "KHCS 베타 비교" : "2026 도로용량편람", resultGrid);
        status.Text = notices.Count > 0 ? string.Join(" · ", notices) : "분석 완료";
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        LoadInput(BicycleFiles.Read(file), file);
        RecentFiles.Add(file);
    });

    private void Save()
    {
        var destination = path;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            using var dialog = new SaveFileDialog { Filter = Program.SaveProjectFilter, DefaultExt = "khcm26" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            destination = dialog.FileName;
        }
        BicycleFiles.Write(destination, ReadInput());
        path = destination;
        RecentFiles.Add(destination);
        status.Text = "자전거도로 프로젝트 저장 완료";
    }

    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        { AppMessage.Show(this, error.Message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
