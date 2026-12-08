using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class TransitWindow : Form, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => Convert.ToString(values.GetValueOrDefault("name")?.Value);
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    private readonly DocumentEdits edits = new();

    private static readonly string[] Buses = ["입석형", "좌석형", "순환형"];
    private static readonly string[] DwellModes = ["정류장 자료", "첨두시 평균", "직접 입력"];
    private static readonly string[] StandeeModes = ["자동", "있음", "없음"];
    private static readonly string[] YesNo = ["아니오", "예"];
    private const string AutomaticStop = "자동 (최대부하 정류장)";
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabControl resultTabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage resultPage = new("분석 결과");
    private readonly DataGridView route = Grid("항목", "입력값");
    private readonly DataGridView capacity = Grid("항목", "입력값");
    private readonly DataGridView stops = Grid("정류장명", "승차 인원", "하차 인원");
    private readonly DataGridView summary = AnalysisResultTable.Grid(["분석 항목", "결과", "단위", "서비스수준"], [], hoverOnly: true);
    private readonly DataGridView stopResults = AnalysisResultTable.Grid(["번호", "정류장명", "승차", "하차", "탑승 인원", "정차 (초)", "점유면적 (㎡/인)", "서비스수준"], [], hoverOnly: true);
    private readonly Dictionary<string, DataGridViewCell> values = new();
    private readonly FacilityResultView resultView;
    private FacilityReport? report;
    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => report?.Sheet() ??
        throw new InvalidDataException("대중교통 분석을 먼저 실행하세요.");

    private readonly ToolStripStatusLabel status = new();
    private readonly FacilityPreview facilityPreview;
    private bool showSchedule;
    private string? path;
    private TransitBus lastBus;

    public TransitWindow(AnalysisWindows windows, string? requested = null)
    {
        Text = $"대중교통 · {Program.ProductName}";
        ClientSize = new(980, 620);
        MinimumSize = new(750, 460);
        StartPosition = FormStartPosition.CenterScreen;
        stops.AllowUserToAddRows = stops.AllowUserToDeleteRows = true;
        stops.RowHeadersVisible = true;
        stops.RowHeadersWidth = 58;
        stops.RowsAdded += (_, _) => RefreshTargetStops();
        stops.RowsRemoved += (_, _) => RefreshTargetStops();
        route.CellEndEdit += (_, e) =>
        {
            if (values.TryGetValue("bus", out var bus) && bus.RowIndex == e.RowIndex && bus.ColumnIndex == e.ColumnIndex)
                ApplyVehicleDefaults();
        };
        summary.ReadOnly = stopResults.ReadOnly = true;
        resultTabs.TabPages.AddRange([
            new("요약") { Controls = { summary } },
            new("정류장별 결과") { Controls = { stopResults } },
        ]);
        resultView = new FacilityResultView(resultTabs);
        resultPage.Controls.Add(resultView);
        tabs.TabPages.AddRange([
            new("노선·차량 조건") { Controls = { route } },
            new("정류장별 승·하차") { Controls = { stops } },
            new("정차면 조건") { Controls = { capacity } },
            resultPage,
        ]);
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var calculate = new ToolStripButton("분석 실행");
        calculate.Click += (_, _) => Guard(() => Run());
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        void Add(string text, Action action) => toolbar.Items.Add(text, null, (_, _) => Guard(action));
        Add("새 분석", () => LoadInput(new()));
        Add("파일 열기", () => Open());
        Add("저장", Save);
        Add(Program.ConvertKhcsCommand, ExportKhcs);
        toolbar.Items.Add(calculate);
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        examples.DropDownItems.Add("편람 예제 1~6", null, (_, _) => Guard(() => LoadInput(TransitExamples.Load())));
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        facilityPreview = new FacilityPreview(DrawFacility);
        void EditValue(DataGridView grid, string key, string value)
        {
            if (grid.EndEdit() && values.TryGetValue(key, out var cell)) cell.Value = value;
        }
        var previewLength = facilityPreview.AddInput("stopLength", "정류장 (m)", value => EditValue(capacity, "stopLength", value));
        var previewBerth = facilityPreview.AddInput("berth", "정차면 (면)", value =>
            EditValue(capacity, LengthBasedBerths ? "berthLength" : "berths", value));
        var previewBoard = facilityPreview.AddInput("board", "승차 (인)", value => EditPreviewStop(1, value));
        var previewAlight = facilityPreview.AddInput("alight", "하차 (인)", value => EditPreviewStop(2, value));
        var previewFirst = facilityPreview.AddInput("first", "첫차 (HH:mm)", value => EditValue(route, "first", value));
        var previewLast = facilityPreview.AddInput("last", "막차 (HH:mm)", value => EditValue(route, "last", value));
        var previewHeadway = facilityPreview.AddInput("headway", "배차간격 (분)", value => EditValue(route, "headway", value));
        facilityPreview.AddLink("정류장 삽도", () => { showSchedule = false; RefreshPreview(); });
        facilityPreview.AddLink("운행시간 삽도", () => { showSchedule = true; RefreshPreview(); });
        void RefreshPreview()
        {
            var stop = PreviewStopRow();
            previewLength.Sync(values.GetValueOrDefault("stopLength")?.Value, !showSchedule && LengthBasedBerths);
            previewBerth.Sync(values.GetValueOrDefault(LengthBasedBerths ? "berthLength" : "berths")?.Value, !showSchedule,
                caption: LengthBasedBerths ? "정차면 (m)" : "정차면 (면)");
            previewBoard.Sync(stop?.Cells[1].Value, !showSchedule);
            previewAlight.Sync(stop?.Cells[2].Value, !showSchedule);
            previewFirst.Sync(PreviewValue("first"), showSchedule);
            previewLast.Sync(PreviewValue("last"), showSchedule);
            previewHeadway.Sync(PreviewValue("headway"), showSchedule);
            UpdateFacilityPreview();
        }
        facilityPreview.AddLink("승·하차 인원 입력", () => tabs.SelectedIndex = 1);
        facilityPreview.AddLink("정차면 조건 입력", () => tabs.SelectedIndex = 2);
        foreach (var grid in new[] { route, capacity, stops })
        {
            grid.CellValueChanged += (_, _) => RefreshPreview();
            grid.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewComboBoxCell)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
        }
        stops.RowsAdded += (_, _) => RefreshPreview();
        stops.RowsRemoved += (_, _) => RefreshPreview();
        stops.CurrentCellChanged += (_, _) => RefreshPreview();
        tabs.SelectedIndexChanged += (_, _) =>
        {
            facilityPreview.Visible = tabs.SelectedIndex < 3;
            if (facilityPreview.Visible) RefreshPreview();
        };
        Controls.Add(FacilityPreview.Arrange(facilityPreview, tabs, "대중교통"));
        Controls.Add(toolbar);
        Controls.Add(strip);
        edits.Attach(this, () => Guard(Save), route, capacity, stops);
        LoadInput(new());
        RefreshPreview();
        if (requested is not null) Open(requested);
    }

    private static DataGridView Grid(params string[] labels)
    {
        var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window };
        foreach (var label in labels)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = label, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private void LoadInput(TransitInput input, string? source = null)
    {
        if (!Enum.IsDefined(input.Bus) || !Enum.IsDefined(input.DwellMode) || !Enum.IsDefined(input.Standees))
            throw new InvalidDataException("버스 유형, 정차시간 산정 방법 및 입석 조건을 확인하세요.");
        path = source;
        lastBus = input.Bus;
        route.Rows.Clear();
        capacity.Rows.Clear();
        values.Clear();
        void Field(DataGridView table, string key, string label, object value, string[]? choices = null)
        {
            var row = table.Rows[table.Rows.Add(label, value)];
            row.Cells[0].ReadOnly = true;
            if (choices is not null)
            {
                var combo = new DataGridViewComboBoxCell();
                combo.Items.AddRange(choices);
                combo.Value = value;
                row.Cells[1] = combo;
            }
            values.Add(key, row.Cells[1]);
        }
        Field(route, "name", "노선명", input.Name);
        Field(route, "bus", "버스 유형", Buses[(int)input.Bus], Buses);
        Field(route, "metro", "대도시 기준", YesNo[input.Metro ? 1 : 0], YesNo);
        Field(route, "seats", "좌석수", input.Seats);
        Field(route, "onboard", "최대부하 탑승인원 (정류장 자료가 없을 때)", input.Onboard);
        Field(route, "area", "차량 면적 (㎡)", input.Area);
        Field(route, "standingArea", "입석 면적 (㎡)", input.StandingArea ?? TransitAnalysis.StandardVehicle(input.Bus).StandingArea);
        Field(route, "door", "출입문 개폐시간 (초)", input.DoorTime);
        Field(route, "alight", "하차 요율 (초/인)", input.AlightRate);
        Field(route, "card", "교통카드 비율 (%)", input.Card);
        Field(route, "exact", "현금 비율 · 거스름돈 없음 (%)", input.ExactCash);
        Field(route, "change", "현금 비율 · 거스름돈 있음 (%)", input.ChangeCash);
        Field(route, "headway", "노선 배차간격 (분)", input.Headway);
        Field(route, "routeCount", "노선 수", input.RouteCount);
        Field(route, "first", "첫차 (HH:mm)", input.FirstBus);
        Field(route, "last", "막차 (HH:mm)", input.LastBus);
        Field(route, "hours", "일 운행시간 직접 입력 (시간)",
            input.OperatingHoursBlank && input.OperatingHours == 0 ? "" : input.OperatingHours);
        Field(capacity, "target", "분석 대상 정류장", AutomaticStop, [AutomaticStop]);
        Field(capacity, "dwellMode", "정차시간 산정 방법", DwellModes[(int)input.DwellMode], DwellModes);
        Field(capacity, "peakStanding", "첨두시 입석승객", StandeeModes[(int)input.Standees], StandeeModes);
        Field(capacity, "peakBoard", "첨두시 승차 인원", input.PeakBoarding);
        Field(capacity, "peakAlight", "첨두시 하차 인원", input.PeakAlighting);
        Field(capacity, "dwell", "직접 입력 정차시간 (초)", input.ObservedDwell);
        Field(capacity, "table", "편람 소거시간 적용", YesNo[input.TableClearance ? 1 : 0], YesNo);
        Field(capacity, "bay", "버스베이 설치", YesNo[input.BusBay ? 1 : 0], YesNo);
        Field(capacity, "clearance", "직접 입력 소거시간 (초)", input.Clearance);
        Field(capacity, "flow", "단속류 통행로", YesNo[input.Interrupted ? 1 : 0], YesNo);
        Field(capacity, "green", "유효녹색시간 비율 (0~1)", input.GreenRatio);
        Field(capacity, "queue", "버스 대기 비율 (%)", input.QueuePercentage);
        Field(capacity, "byLength", "길이로 정차면 수 계산", YesNo[input.BerthsFromLength ? 1 : 0], YesNo);
        Field(capacity, "stopLength", "정류장 길이 (m)", input.StopLength);
        Field(capacity, "berthLength", "정차면 1개 길이 (m)", input.BerthLength);
        Field(capacity, "berths", "직접 입력 정차면 수", input.Berths);
        Field(capacity, "persons", "차량당 승객수 (명/대)", input.PassengersPerBus);
        stops.Rows.Clear();
        foreach (var stop in input.Stops)
            stops.Rows.Add(stop.Name, stop.Included && !stop.BoardingBlank ? stop.Boarding : null,
                stop.Included && !stop.AlightingBlank ? stop.Alighting : null);
        RefreshTargetStops();
        if (input.TargetStop > 0 && values["target"] is DataGridViewComboBoxCell target)
        {
            var number = input.TargetStop.ToString(CultureInfo.CurrentCulture);
            if (!target.Items.Contains(number)) target.Items.Add(number);
            target.Value = number;
        }
        summary.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        report = null;
        stopResults.Rows.Clear();
        tabs.SelectedIndex = 0;
        status.Text = source is null ? "노선 및 정류장 조건을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        edits.Reset();
    }

    private void RefreshTargetStops()
    {
        if (values.GetValueOrDefault("target") is not DataGridViewComboBoxCell target) return;
        var rows = stops.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
        var earlier = target.Value;
        target.Value = AutomaticStop;
        target.Items.Clear();
        target.Items.Add(AutomaticStop);
        for (var index = 0; index < rows.Length; index++)
        {
            var number = (index + 1).ToString(CultureInfo.CurrentCulture);
            rows[index].HeaderCell.Value = number;
            target.Items.Add(number);
        }
        if (earlier is not null && target.Items.Contains(earlier)) target.Value = earlier;
    }

    private void ApplyVehicleDefaults()
    {
        var bus = (TransitBus)Array.IndexOf(Buses, values["bus"].Value as string);
        if (!Enum.IsDefined(bus) || bus == lastBus) return;
        var original = TransitAnalysis.StandardVehicle(lastBus);
        var selected = TransitAnalysis.StandardVehicle(bus);
        void Update(string key, double oldDefault, double newDefault)
        {
            if (double.TryParse(Convert.ToString(values[key].Value, CultureInfo.CurrentCulture), out var value) && value == oldDefault)
                values[key].Value = newDefault;
        }
        Update("area", original.Area, selected.Area);
        Update("standingArea", original.StandingArea, selected.StandingArea);
        Update("seats", original.Seats, selected.Seats);
        Update("door", original.DoorTime, selected.DoorTime);
        lastBus = bus;
    }

    private TransitInput ReadInput()
    {
        if (!route.EndEdit() || !capacity.EndEdit() || !stops.EndEdit()) throw new InvalidDataException("편집 중인 입력을 확인하세요.");
        static string Text(object? value) => Convert.ToString(value) ?? "";
        string Value(string key) => Text(values[key].Value).Trim();
        static double Number(string text, string label)
        {
            if (double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var n) &&
                double.IsFinite(n)) return n;
            throw new InvalidDataException($"{label} 값을 확인하세요.");
        }
        double Get(string key) => Number(Value(key), Text(values[key].OwningRow.Cells[0].Value));
        static int Integer(string text, string label) => text.Length == 0 ? 0 :
            int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var n) && n >= 0 ? n :
            throw new InvalidDataException($"{label}에 0 이상의 정수를 입력하세요.");
        int Count(string key) => Integer(Value(key), Text(values[key].OwningRow.Cells[0].Value));
        bool Yes(string key) => Value(key) == "예";
        var rows = stops.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).Select(row =>
        {
            var boarding = Text(row.Cells[1].Value).Trim();
            var alighting = Text(row.Cells[2].Value).Trim();
            return new TransitStop(Text(row.Cells[0].Value), Integer(boarding, "승차 인원"), Integer(alighting, "하차 인원"),
                boarding.Length > 0 || alighting.Length > 0)
            {
                BoardingBlank = boarding.Length == 0 && alighting.Length > 0,
                AlightingBlank = alighting.Length == 0 && boarding.Length > 0,
            };
        }).ToArray();
        var hoursBlank = Value("hours").Length == 0;
        return new()
        {
            Name = Text(values["name"].Value), Bus = (TransitBus)Array.IndexOf(Buses, Value("bus")), Metro = Yes("metro"),
            Seats = Count("seats"), Onboard = Count("onboard"), Area = Get("area"), StandingArea = Get("standingArea"),
            DoorTime = Get("door"), AlightRate = Get("alight"),
            Card = Get("card"), ExactCash = Get("exact"), ChangeCash = Get("change"), Headway = Get("headway"),
            RouteCount = Count("routeCount"), FirstBus = Text(values["first"].Value), LastBus = Text(values["last"].Value),
            OperatingHours = hoursBlank ? 0 : Get("hours"), OperatingHoursBlank = hoursBlank,
            TargetStop = Value("target") == AutomaticStop ? 0 : Count("target"),
            DwellMode = (TransitDwell)Array.IndexOf(DwellModes, Value("dwellMode")),
            Standees = (TransitStandee)Array.IndexOf(StandeeModes, Value("peakStanding")),
            PeakBoarding = Count("peakBoard"), PeakAlighting = Count("peakAlight"), ObservedDwell = Get("dwell"),
            TableClearance = Yes("table"), BusBay = Yes("bay"), Clearance = Get("clearance"), Interrupted = Yes("flow"),
            GreenRatio = Get("green"), QueuePercentage = Get("queue"), BerthsFromLength = Yes("byLength"),
            StopLength = Get("stopLength"), BerthLength = Get("berthLength"), Berths = Count("berths"), PassengersPerBus = Get("persons"), Stops = rows,
        };
    }

    private DataGridViewRow? PreviewStopRow() => stops.CurrentRow is { IsNewRow: false } active
        ? active : stops.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => !row.IsNewRow);

    private void EditPreviewStop(int column, string value)
    {
        if (!stops.EndEdit()) return;
        var row = PreviewStopRow();
        if (row is null)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            row = stops.Rows[stops.Rows.Add("정류장 1", null, null)];
        }
        row.Cells[column].Value = value;
    }

    private bool LengthBasedBerths => values.GetValueOrDefault("byLength")?.Value as string == "예";

    private bool HasBusBay => values.GetValueOrDefault("bay")?.Value as string == "예";

    private string PreviewValue(string key) => Convert.ToString(values.GetValueOrDefault(key)?.Value, CultureInfo.CurrentCulture) ?? "";

    private void UpdateFacilityPreview()
    {
        if (showSchedule)
        {
            facilityPreview.UpdatePreview("운행시격 및 운행시간",
                $"첫차 {PreviewValue("first")}  ·  막차 {PreviewValue("last")}\n노선 배차간격 {FacilityPreview.Display(FacilityPreview.Number(PreviewValue("headway")), "분")}");
            return;
        }
        var byLength = LengthBasedBerths;
        var count = stops.Rows.Cast<DataGridViewRow>().Count(row =>
            !row.IsNewRow && (FacilityPreview.Number(row.Cells[1].Value).HasValue || FacilityPreview.Number(row.Cells[2].Value).HasValue));
        var berth = byLength
            ? $"정류장 {FacilityPreview.Display(FacilityPreview.Number(PreviewValue("stopLength")), " m")} / 정차면 1개 {FacilityPreview.Display(FacilityPreview.Number(PreviewValue("berthLength")), " m")}"
            : $"직접 입력 정차면 {FacilityPreview.Display(FacilityPreview.Number(PreviewValue("berths")), "면")}";
        facilityPreview.UpdatePreview(HasBusBay ? "버스베이 정류장" : "차로변 정류장",
            $"{berth}  ·  승·하차 입력 정류장 {count}개\n편집 정류장: {(PreviewStopRow() is { } row ? $"{row.Index + 1}번 {row.Cells[0].Value}".Trim() : "새 정류장")}  ·  앞문 승차 / 뒷문 하차");
    }

    private void DrawFacility(FacilityDiagram diagram)
    {
        diagram.Title(showSchedule ? "운행시격 및 운행시간 산정" : "버스승객 용량 산정");
        if (showSchedule) diagram.TransitSchedule(PreviewValue("first"), PreviewValue("last"));
        else diagram.Transit();
    }

    private void Run()
    {
        var input = ReadInput();
        var result = TransitAnalysis.Calculate(input);
        static string Display(double? value) => ResultNumber.Format(value, 1, ResultMeasure.Supply);
        string Space(double? area) => area is double measure
            ? ResultNumber.FormatBand(measure, 1, TransitAnalysis.SpaceLimits(input.Bus), ResultMeasure.HigherExclusive)
            : "—";
        summary.Rows.Clear();
        AnalysisPresentation.Publish(this, "2026 도로용량편람",
            ("탑승인원 (인)", result.Load.Persons.ToString()), ("탑승 서비스수준", result.Load.Los ?? "—"),
            ("유효 배차간격 (분)", ResultNumber.Format(result.EffectiveHeadway, 1, ResultMeasure.LowerInclusive)), ("배차간격 서비스수준", result.HeadwayLos ?? "—"),
            ("정류장 용량 (대/시)", ResultNumber.Format(result.StopCapacity, 0, ResultMeasure.Supply)));
        summary.Rows.Add("대상 정류장", result.TargetStop?.ToString() ?? "직접 입력", "", "");
        summary.Rows.Add("탑승인원", result.Load.Persons, "인", result.Load.Los ?? "—");
        summary.Rows.Add("좌석당 탑승인원", result.Load.PersonsPerSeat is double occupancy ? ResultNumber.FormatBand(occupancy, 1,
            TransitAnalysis.OccupancyLimits, ResultMeasure.LowerInclusive) : "—", "인/좌석", "");
        summary.Rows.Add("1인당 점유면적", Space(result.Load.AreaPerPerson), "㎡/인", "");
        summary.Rows.Add("유효 배차간격", ResultNumber.Format(result.EffectiveHeadway, 1, ResultMeasure.LowerInclusive), "분", result.HeadwayLos ?? "—");
        summary.Rows.Add("일 운행시간", ResultNumber.Format(result.Hours, 1, ResultMeasure.HigherExclusive), "시간", result.HoursLos ?? "—");
        summary.Rows.Add("정차시간", Display(result.Dwell), "초", "");
        summary.Rows.Add("소거시간", Display(result.Clearance), "초", "");
        summary.Rows.Add("정차면 수", result.Berths, "면", "");
        summary.Rows.Add("정차면 용량", ResultNumber.Format(result.BerthCapacity, 0, ResultMeasure.Supply), "대/시", "");
        summary.Rows.Add("정류장 용량", ResultNumber.Format(result.StopCapacity, 0, ResultMeasure.Supply), "대/시", "");
        summary.Rows.Add("사람 용량", ResultNumber.Format(result.PersonCapacity, 0, ResultMeasure.Supply), "인/시", "");
        summary.Rows.Add("계산 기준", "2026 도로용량편람", "", "");
        stopResults.Rows.Clear();
        foreach (var item in result.Stops)
            stopResults.Rows.Add(item.Number, item.Stop.Name, item.Stop.Boarding, item.Stop.Alighting, item.Load.Persons,
                Display(item.Dwell), Space(item.Load.AreaPerPerson), item.Load.Los ?? "—");
        report = OtherFacilityReports.Transit(input, result);
        resultView.Present(report.Explain(), ("탑승 인원 (인)", result.Load.Persons.ToString()),
            ("정류장 용량 (대/시)", ResultNumber.Format(result.StopCapacity, 0, ResultMeasure.Supply)),
            ("차내 서비스수준", result.Load.Los ?? "—"));
        tabs.SelectedTab = resultPage;
        resultTabs.SelectedIndex = 0;
        status.Text = result.Notices.Count == 0 ? "분석 완료" : string.Join(" ", result.Notices);
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        LoadInput(TransitFiles.Read(file), file);
        RecentFiles.Add(file);
    });

    private void Save()
    {
        var file = path;
        if (file is null || !HighwayFiles.IsProjectPath(file))
        {
            using var dialog = new SaveFileDialog { Filter = Program.SaveProjectFilter, DefaultExt = "khcm26" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            file = dialog.FileName;
        }
        TransitFiles.Write(file, ReadInput());
        path = file;
        RecentFiles.Add(file);
        status.Text = "대중교통 프로젝트 저장 완료";
        edits.Reset();
    }

    private void ExportKhcs()
    {
        if (Program.ExportKhcs(this, path, destination => TransitFiles.WriteOfficial(destination, ReadInput())))
            status.Text = "KHCS 파일 변환 완료";
    }

    private void Guard(Action action) => AppMessage.TryInputAction(this, action);
}
