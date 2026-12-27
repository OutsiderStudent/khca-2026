using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class TransitWindow : Form, IFacilityTableDocument, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => tables.ImportedTitle ?? values.GetValueOrDefault("name")?.Text;
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    private readonly DocumentEdits edits = new();

    private static readonly string[] Buses = ["입석형", "좌석형", "순환형"];
    private static readonly string[] DwellModes = ["정류장 자료", "첨두시 평균", "직접 입력"];
    private static readonly string[] StandeeModes = ["자동", "있음", "없음"];
    private static readonly string[] YesNo = ["아니오", "예"];
    private const string AutomaticStop = "자동 (최대부하 정류장)";
    private readonly SectionTabs mainTabs;
    private readonly AnalysisWindows windows;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabControl resultTabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage resultPage = new("분석 결과");
    private readonly TableLayoutPanel route = FacilityInputLayout.FormRows(), vehicle = FacilityInputLayout.FormRows(),
        payment = FacilityInputLayout.FormRows(), dwell = FacilityInputLayout.FormRows(), capacity = FacilityInputLayout.FormRows();
    private readonly DataGridView stops = Grid("정류장명", "승차 인원", "하차 인원");
    private readonly DataGridView summary = AnalysisResultTable.Grid(["산정 항목", "값", "단위·근거"], [], hoverOnly: true);
    private readonly DataGridView stopResults = AnalysisResultTable.Grid(TransitFieldSheet.StopHeaders, [], hoverOnly: true);
    private readonly Dictionary<string, Control> values = new();
    private readonly FacilityResultView resultView;
    private FacilityReport? report;
    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => report?.Sheet() ??
        throw new InvalidDataException("대중교통 분석을 먼저 실행하세요.");

    private readonly ToolStripStatusLabel status = new();
    private bool loading;
    private string? path;
    private TransitBus lastBus;

    public TransitWindow(AnalysisWindows windows, string? requested = null)
    {
        this.windows = windows;
        Text = $"대중교통 · {Program.ProductName}";
        ClientSize = new(980, 620);
        MinimumSize = new(750, 460);
        StartPosition = FormStartPosition.CenterScreen;
        stops.AllowUserToAddRows = stops.AllowUserToDeleteRows = true;
        stops.RowHeadersVisible = true;
        stops.RowHeadersWidth = 58;
        FacilityInputLayout.GroupWholeQuantities(stops, 1, 2);
        stops.RowsAdded += (_, _) => RefreshTargetStops();
        stops.RowsRemoved += (_, _) => RefreshTargetStops();
        summary.ReadOnly = stopResults.ReadOnly = true;
        stopResults.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 6 || e.Value is not string text) return;
            var separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
            int Digits(string value)
            {
                var index = value.LastIndexOf(separator, StringComparison.Ordinal);
                return index < 0 ? 0 : value.Length - index - separator.Length;
            }
            var digits = Digits(text);
            if (digits == 0) return;
            var longest = stopResults.Rows.Cast<DataGridViewRow>()
                .Max(row => Digits(row.Cells[6].Value as string ?? ""));
            if (longest <= digits) return;
            e.Value = text.PadRight(text.Length + longest - digits, '0');
            e.FormattingApplied = true;
        };
        resultView = new FacilityResultView(() =>
        {
            resultTabs.TabPages.AddRange([
                new("요약") { Controls = { summary } },
                new("정류장별 결과") { Controls = { stopResults } },
            ]);
            return resultTabs;
        }, summary, stopResults, resultTabs);
        resultPage.Controls.Add(resultView);
        tabs.TabPages.AddRange([
            new("노선·차량 조건") { Controls = { FacilityInputLayout.Cards(
                FacilityInputLayout.FormCard("노선 및 운행시간", route), FacilityInputLayout.FormCard("차량 조건", vehicle),
                FacilityInputLayout.FormCard("요금 및 서비스시간", payment)) } },
            new("정류장별 승·하차") { Controls = { FacilityInputLayout.GridCard("정류장별 승·하차", stops) } },
            new("정차면 조건") { Controls = { FacilityInputLayout.Cards(
                FacilityInputLayout.FormCard("정차시간·소거시간", dwell), FacilityInputLayout.FormCard("정차면 조건", capacity)) } },
            resultPage,
        ]);
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var calculate = AnalysisRunButton.For(this, () => edits.Revision, Guard,
            ReadInput, input => (Input: input, Result: TransitAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result), table: () => tables.Active);
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        void Add(string text, Action action) => toolbar.Items.Add(text, null, (_, _) => Guard(action));
        Add("새 분석", NewTable);
        Add("파일 열기", () => Open());
        Add("저장", Save);
        Add("다른 이름으로 저장", () => Save(saveAs: true));
        Add(Program.ConvertKhcsCommand, ExportKhcs);
        toolbar.Items.Add(calculate);
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        examples.DropDownItems.Add("편람 예제 1~6", null, (_, _) => Guard(() => OpenDetail(TransitExamples.Load(), null)));
        toolbar.Items.Add(examples);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        int StopCount() => stops.Rows.Cast<DataGridViewRow>().Count(row => !row.IsNewRow);
        var routeDiagram = new FacilityPreview(diagram => diagram.Transit(StopCount()));
        void RefreshDiagram() => routeDiagram.UpdatePreview("노선과 정류장 순서",
            "정류장별 승·하차 표에 입력한 순서대로 표시합니다.");
        stops.RowsAdded += (_, _) => RefreshDiagram();
        stops.RowsRemoved += (_, _) => RefreshDiagram();
        RefreshDiagram();
        mainTabs = FacilityInputLayout.Pages(tables, tabs, resultPage, routeDiagram);
        Controls.Add(FacilityInputLayout.View("대중교통", 15, resultView.WithTabCommand(mainTabs)));
        Controls.Add(toolbar);
        Controls.Add(strip);
        NewTable();
        FacilityDetails.InCard("transit", "door", values["door"]).SetTitle("세부 조건 · 개폐시간");
        FacilityDetails.InCard("transit", "queue", values["queue"]).SetTitle("세부 조건 · 대기 비율");
        FacilityDetails.AfterLoad(this, false);
        ((ComboBox)values["bus"]).SelectedIndexChanged += (_, _) => { if (!loading) ApplyVehicleDefaults(); };
        InitTable();
        edits.Attach(this, () => Guard(Save), [stops, .. values.Values]);
        if (requested is not null) Open(requested);
    }

    private static DataGridView Grid(params string[] labels)
    {
        var grid = new BufferedInputGrid { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window };
        foreach (var label in labels)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = label, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private void LoadInput(TransitInput input, string? source = null, bool showTable = false)
    {
        if (!Enum.IsDefined(input.Bus) || !Enum.IsDefined(input.DwellMode) || !Enum.IsDefined(input.Standees))
            throw new InvalidDataException("버스 유형, 정차시간 산정 방법 및 입석 조건을 확인하세요.");
        path = source;
        lastBus = input.Bus;
        loading = true;
        try { FillFields(input); }
        finally { loading = false; }
        summary.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        report = null;
        stopResults.Rows.Clear();
        mainTabs.Present(showTable);
        tabs.SelectedIndex = 0;
        FacilityDetails.AfterLoad(this, source is not null);
        status.Text = source is null ? "노선 및 정류장 조건을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        edits.Reset(replaceInput: true);
    }

    private void FillFields(TransitInput input)
    {
        void Field(TableLayoutPanel table, string key, string label, object value, string[]? choices = null)
        {
            if (!values.TryGetValue(key, out var editor))
            {
                if (choices is null) editor = new TextBox();
                else
                {
                    var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                    combo.Items.AddRange(choices);
                    editor = combo;
                }
                FacilityInputLayout.AddField(table, label, editor);
                if (editor is TextBox countEditor && (value is int || key is "peakBoard" or "peakAlight" or "persons"))
                    FacilityInputLayout.GroupWholeQuantities(countEditor);
                values.Add(key, editor);
            }
            var text = value switch
            {
                int count => FacilityInputLayout.WholeQuantity(count),
                double count when key is "peakBoard" or "peakAlight" or "persons" => FacilityInputLayout.WholeQuantity(count),
                _ => Convert.ToString(value, CultureInfo.CurrentCulture),
            };
            if (editor is ComboBox list) list.SelectedItem = text;
            else editor.Text = text;
        }
        Field(route, "name", "노선명", input.Name);
        Field(vehicle, "bus", "버스 유형", Buses[(int)input.Bus], Buses);
        Field(vehicle, "metro", "대도시 기준", YesNo[input.Metro ? 1 : 0], YesNo);
        Field(vehicle, "seats", "좌석수", input.Seats);
        Field(vehicle, "onboard", "최대부하 탑승인원 (정류장 자료가 없을 때)", input.Onboard);
        Field(vehicle, "area", "차량 면적 (㎡)", input.Area);
        Field(vehicle, "standingArea", "입석 면적 (㎡)", input.StandingArea ?? TransitAnalysis.StandardVehicle(input.Bus).StandingArea);
        Field(dwell, "door", "출입문 개폐시간 (초)", input.DoorTime);
        Field(payment, "alight", "하차 요율 (초/인)", input.AlightRate);
        Field(payment, "card", "교통카드 비율 (%)", input.Card);
        Field(payment, "exact", "현금 비율 · 거스름돈 없음 (%)", input.ExactCash);
        Field(payment, "change", "현금 비율 · 거스름돈 있음 (%)", input.ChangeCash);
        Field(route, "headway", "노선 배차간격 (분)", input.Headway);
        Field(route, "routeCount", "노선 수", input.RouteCount);
        Field(route, "first", "첫차 (HH:mm)", input.FirstBus);
        Field(route, "last", "막차 (HH:mm)", input.LastBus);
        Field(route, "hours", "일 운행시간 직접 입력 (시간)",
            input.OperatingHoursBlank && input.OperatingHours == 0 ? "" : input.OperatingHours);
        Field(dwell, "target", "분석 대상 정류장", AutomaticStop, [AutomaticStop]);
        Field(dwell, "dwellMode", "정차시간 산정 방법", DwellModes[(int)input.DwellMode], DwellModes);
        Field(dwell, "peakStanding", "첨두시 입석승객", StandeeModes[(int)input.Standees], StandeeModes);
        Field(dwell, "peakBoard", "첨두시 승차 인원", input.PeakBoarding);
        Field(dwell, "peakAlight", "첨두시 하차 인원", input.PeakAlighting);
        Field(dwell, "dwell", "직접 입력 정차시간 (초)", input.ObservedDwell);
        Field(dwell, "table", "편람 소거시간 적용", YesNo[input.TableClearance ? 1 : 0], YesNo);
        Field(capacity, "bay", "버스베이 설치", YesNo[input.BusBay ? 1 : 0], YesNo);
        Field(dwell, "clearance", "직접 입력 소거시간 (초)", input.Clearance);
        Field(capacity, "flow", "단속류 통행로", YesNo[input.Interrupted ? 1 : 0], YesNo);
        Field(capacity, "green", "유효녹색시간 비율 (0~1)", input.GreenRatio);
        Field(dwell, "queue", "버스 대기 비율 (%)", input.QueuePercentage);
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
        if (input.TargetStop > 0 && values["target"] is ComboBox target)
        {
            var number = input.TargetStop.ToString(CultureInfo.CurrentCulture);
            if (!target.Items.Contains(number)) target.Items.Add(number);
            target.SelectedItem = number;
        }
    }

    private void RefreshTargetStops()
    {
        if (values.GetValueOrDefault("target") is not ComboBox target) return;
        var rows = stops.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
        var earlier = target.SelectedItem;
        target.Items.Clear();
        target.Items.Add(AutomaticStop);
        for (var index = 0; index < rows.Length; index++)
        {
            var number = (index + 1).ToString(CultureInfo.CurrentCulture);
            rows[index].HeaderCell.Value = number;
            target.Items.Add(number);
        }
        target.SelectedItem = earlier is not null && target.Items.Contains(earlier) ? earlier : AutomaticStop;
    }

    private void ApplyVehicleDefaults()
    {
        var bus = (TransitBus)Array.IndexOf(Buses, values["bus"].Text);
        if (!Enum.IsDefined(bus) || bus == lastBus) return;
        var original = TransitAnalysis.StandardVehicle(lastBus);
        var selected = TransitAnalysis.StandardVehicle(bus);
        void Update(string key, double oldDefault, double newDefault)
        {
            if (double.TryParse(values[key].Text, out var value) && value == oldDefault)
                values[key].Text = newDefault.ToString(CultureInfo.CurrentCulture);
        }
        Update("area", original.Area, selected.Area);
        Update("standingArea", original.StandingArea, selected.StandingArea);
        Update("seats", original.Seats, selected.Seats);
        Update("door", original.DoorTime, selected.DoorTime);
        lastBus = bus;
    }

    private TransitInput ReadInput()
    {
        if (!stops.EndEdit()) throw new InvalidDataException("편집 중인 입력을 확인하세요.");
        static string Text(object? value) => Convert.ToString(value) ?? "";
        string Value(string key) => values[key].Text.Trim();
        static double Number(string text, string label)
        {
            if (double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var n) &&
                double.IsFinite(n)) return n;
            throw new InvalidDataException($"{label} 값을 확인하세요.");
        }
        double Get(string key)
        {
            var editor = values[key];
            try { return Number(Value(key), editor.AccessibleName!); }
            catch (InvalidDataException error) { throw new FacilityInputError(error.Message, editor); }
        }
        static int Integer(string text, string label) => text.Length == 0 ? 0 :
            int.TryParse(text, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var n) && n >= 0 ? n :
            throw new InvalidDataException($"{label}에 0 이상의 정수를 입력하세요.");
        int Count(string key)
        {
            var editor = values[key];
            try { return Integer(Value(key), editor.AccessibleName!); }
            catch (InvalidDataException error) { throw new FacilityInputError(error.Message, editor); }
        }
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
            Name = values["name"].Text, Bus = (TransitBus)Array.IndexOf(Buses, Value("bus")), Metro = Yes("metro"),
            Seats = Count("seats"), Onboard = Count("onboard"), Area = Get("area"), StandingArea = Get("standingArea"),
            DoorTime = Get("door"), AlightRate = Get("alight"),
            Card = Get("card"), ExactCash = Get("exact"), ChangeCash = Get("change"), Headway = Get("headway"),
            RouteCount = Count("routeCount"), FirstBus = values["first"].Text, LastBus = values["last"].Text,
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

    private void ShowResult(TransitInput input, TransitResult result)
    {
        static string Display(double? value) => ResultNumber.Format(value, 1, ResultMeasure.Supply);
        string Space(double? area) => area is double measure
            ? ResultNumber.FormatBand(measure, 1, TransitAnalysis.SpaceLimits(input.Bus), ResultMeasure.HigherExclusive)
            : "—";
        summary.Rows.Clear();
        AnalysisPresentation.Publish(this, "2026 도로용량편람",
            ("탑승인원 (인)", result.Load.Persons.ToString("N0", CultureInfo.CurrentCulture)), ("탑승 서비스수준", result.Load.Los ?? "—"),
            ("유효 배차간격 (분)", ResultNumber.Format(result.EffectiveHeadway, 1, ResultMeasure.LowerInclusive)), ("배차간격 서비스수준", result.HeadwayLos ?? "—"),
            ("정류장 용량 (대/시)", ResultNumber.Format(result.StopCapacity, 0, ResultMeasure.Supply)));
        void Row(string caption, object value, string unit = "") => summary.Rows.Add(caption, value, unit);
        Row(TransitFieldSheet.TargetStopLabel(input, result), result.TargetStop?.ToString() ?? "직접 입력");
        Row("탑승인원", result.Load.Persons.ToString("N0", CultureInfo.CurrentCulture), "인");
        Row("탑승 서비스수준", result.Load.Los ?? "—", "표 15-3·15-4");
        Row("좌석당 탑승인원", result.Load.PersonsPerSeat is double occupancy ? ResultNumber.FormatBand(occupancy, 1,
            TransitAnalysis.OccupancyLimits, ResultMeasure.LowerInclusive) : "—", "인/좌석");
        Row("1인당 점유면적", Space(result.Load.AreaPerPerson), "㎡/인");
        Row("유효 배차간격", ResultNumber.Format(result.EffectiveHeadway, 1, ResultMeasure.LowerInclusive), "분");
        Row("배차간격 서비스수준", result.HeadwayLos ?? "—", "표 15-5");
        Row("일 운행시간", ResultNumber.Format(result.Hours, 1, ResultMeasure.HigherExclusive), "시간");
        Row("운행시간 서비스수준", result.HoursLos ?? "—", "표 15-6");
        Row("정차시간", Display(result.Dwell), "초");
        Row("소거시간", Display(result.Clearance), "초");
        Row("정차면 수", result.Berths, "면");
        Row("정차면 용량", ResultNumber.Format(result.BerthCapacity, 0, ResultMeasure.Supply), "대/시");
        Row("정류장 용량", ResultNumber.Format(result.StopCapacity, 0, ResultMeasure.Supply), "대/시");
        Row(TransitFieldSheet.PassengerCapacityLabel, ResultNumber.Format(result.PersonCapacity, 0, ResultMeasure.Supply), "인/시");
        Row("계산 기준", "2026 도로용량편람");
        stopResults.Rows.Clear();
        stopResults.Columns[1].Visible = result.Stops.Any(item => !string.IsNullOrWhiteSpace(item.Stop.Name));
        foreach (var item in result.Stops)
            stopResults.Rows.Add(item.Number, item.Stop.Name, item.Stop.Boarding, item.Stop.Alighting, item.Load.Persons,
                Display(item.Dwell), Space(item.Load.AreaPerPerson), item.Load.Los ?? "—");
        report = OtherFacilityReports.Transit(input, result);
        resultView.Present(report.Explain(), ("탑승 인원 (인)", result.Load.Persons.ToString("N0", CultureInfo.CurrentCulture)),
            ("정류장 용량 (대/시)", ResultNumber.Format(result.StopCapacity, 0, ResultMeasure.Supply)),
            ("차내 서비스수준", result.Load.Los ?? "—"),
            ("유효 배차간격 (분)", ResultNumber.Format(result.EffectiveHeadway, 1, ResultMeasure.LowerInclusive)),
            (TransitFieldSheet.PassengerCapacityLabel + " (인/시)", ResultNumber.Format(result.PersonCapacity, 0, ResultMeasure.Supply)));
        mainTabs.SelectedTab = resultPage;
        resultTabs.SelectedIndex = 0;
        status.Text = result.Notices.Count == 0 ? "분석 완료" : string.Join(" ", result.Notices);
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        if (tables.IsTable(file)) OpenTable(file);
        else OpenDetail(TransitFiles.Read(file), file);
        RecentFiles.AddOpened(file);
    });

    private void Save() => Save(saveAs: false);

    private void Save(bool saveAs)
    {
        var file = saveAs ? null : path;
        var chooseFolder = false;
        if (file is null || !HighwayFiles.IsProjectPath(file))
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26");
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
            file = dialog.FileName;
            chooseFolder = true;
        }

        if (ProjectSavePath.Resolve(this, file, out var migration) is not { } target) return;
        file = target;
        if (tables.Active is null) TransitFiles.Write(file, ReadInput());
        else tables.Save(file);
        path = file;
        if (chooseFolder) SaveLocation.RememberFile(file);
        RecentFiles.Add(file);
        status.Text = migration + "대중교통 프로젝트 저장 완료";
        edits.Reset();
    }

    private void ExportKhcs()
    {
        var input = tables.Active is null ? ReadInput() : tables.Exchange<TransitInput>();
        if (Program.ExportKhcs(this, path, destination => TransitFiles.WriteOfficial(destination, input)))
            status.Text = "KHCS 파일 변환 완료";
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);
}
