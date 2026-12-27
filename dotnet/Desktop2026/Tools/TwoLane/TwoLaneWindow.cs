using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class TwoLaneWindow : Form, IAnalysisDocument, IAnalysisSheetSource, IFacilityTableDocument
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => importedTitle ?? (string.IsNullOrWhiteSpace(name.Text) ? route.Text : name.Text);
    bool IAnalysisDocument.IsDirty => dirty || sections.Pending;

    private readonly AnalysisWindows windows;
    private readonly SectionTabs pages = new() { Dock = DockStyle.Fill };
    private readonly TabPage inputPage = new("상세 입력"), outputPage = new("분석 결과");
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false, Name = WorkspaceWindow.KeepResultCsv };
    private readonly TextBox name = new(), route = new(), direction = new();
    private readonly ComboBox mode = Choice("운영분석", "계획·설계", "오르막차로 검토"), terrain = Choice("평지", "경사지");
    private readonly ComboBox width = Choice("3.50 이상", "3.25 이상", "3.00 이상", "2.75 이상");
    private readonly ComboBox clearance = Choice("1.50 이상", "1.00 이상", "0.50 이상", "0.00 이상");
    private readonly ComboBox passing = Choice("0 (전 구간 금지)", "20 이하", "40 이하", "60 이하", "80 이하", "100 이하");
    private readonly ComboBox target = Choice("A", "B", "C", "D", "E"), expansion = Choice("A", "B", "C", "D", "E");
    private readonly NumericUpDown start = Number(100000, 3, compact: true), end = Number(100000, 3, compact: true), design = Number(150, 1, compact: true);
    private readonly NumericUpDown slope = Number(100), length = Number(100000, 1, compact: true), reference = Number(150, 1, compact: true);
    private readonly NumericUpDown volume = Number(100000, 0, compact: true), phf = Number(1), small = Number(100), medium = Number(100), large = Number(100);
    private readonly NumericUpDown aadt = Number(10000000, 0, compact: true), k = Number(1, 3), d = Number(1, 3);
    private readonly NumericUpDown current = Number(100000, 0), growth = Number(100), construction = Number(100);
    private readonly NumericUpDown turnoutSpeed = Number(150, compact: true), turnoutLength = Number(100000, compact: true), fourLaneLength = Number(100, 3, compact: true);
    private readonly TextBox truckSpeed = new(), climbStart = new(), climbEnd = new();
    private readonly RoundedButton gradeSegmentsButton = new() { Text = "편집", AutoSize = true };
    private IReadOnlyList<TwoLaneGradeSegment>? gradeSegments;
    private readonly CheckBox appendixTruckCurves = new() { Text = "편람 곡선으로 자동 추정", AutoSize = true };
    private readonly Button truckProfileButton = new() { Text = "편집", AutoSize = true };
    private IReadOnlyList<TwoLaneTruckSpeedPoint>? truckSpeedProfile;
    private readonly NumericUpDown truckDownstreamGrade = new() { Minimum = -100, Maximum = 100, DecimalPlaces = 2, Increment = .1m };
    private readonly ToolStripButton khcsExport;
    private readonly GroupBox operating, planning, climbing, grade;
    private readonly CollapsibleCard climbingSection;
    private readonly TableLayoutPanel results = Stack();
    private readonly TwoLaneSketch sketch;
    private FacilityResultView resultView = null!;
    private FacilityReport? report;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => report?.Sheet() ??
        throw new InvalidDataException("2차로도로 분석을 먼저 실행하세요.");

    private string? path;
    private int analysisGeneration;
    private bool loading, dirty;
    private List<string[]>? csv;

    public TwoLaneWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1100, 725);
        MinimumSize = new Size(930, 610);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        var run = AnalysisRunButton.For(this, () => analysisGeneration, GuardAnalysis,
            ReadAnalysisInput, input => (Input: input, Result: TwoLaneAnalysis.Calculate(input)), calculation => ShowResult(calculation.Input, calculation.Result), useF5: true,
            table: () => ActiveTable);
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { run.PerformClick(); e.SuppressKeyPress = true; } };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();

        var examples = AnalysisToolbarRenderer.HandbookExamples();
        foreach (var number in Enumerable.Range(1, 7))
        {
            var sample = TwoLaneExamples.Load(number);
            examples.DropDownItems.Add(sample.Name, null, (_, _) =>
            {
                if (ConfirmLeave()) OpenDetail(sample, null);
            });
        }
        var tools = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) tools.Renderer = new AnalysisToolbarRenderer(run);
        khcsExport = Command(Program.ConvertKhcsCommand, () => Guard(() =>
        {
            var input = ActiveTable is null ? ReadInput() : TableDetail().Input;
            var climb = input.Mode == TwoLaneMode.ClimbingLane;
            var composite = input.GradeSegments is { Count: > 0 };
            Action<string> save = climb ? file => TwoLaneFiles.WriteKhcsClimbingOperation(file, input)
                : composite ? file => TwoLaneFiles.WriteKhcsEquivalentGrade(file, input)
                : file => TwoLaneFiles.WriteOfficial(file, input);
            if (Program.ExportKhcs(this, path, save))
                SetStatus(composite ? "KHCS 환산 경사 조건 내보내기 완료" :
                    climb ? "KHCS 경사지 운영 입력 내보내기 완료" : "KHCS 파일 변환 완료");
        }));
        tools.Items.AddRange([Command("새 분석", () => { if (ConfirmLeave()) NewTable(); }),
            Command("파일 열기", () => Open()), Command("저장", () => Save()), Command("다른 이름으로 저장", () => Save(true)), khcsExport,
            new ToolStripSeparator(), examples, run, export]);
        export.Click += (_, _) => Export();

        var setup = Fields("기본 정보", ("구간명", name), ("노선명", route), ("분석 방향", direction),
            ("시점 (km)", start), ("종점 (km)", end), ("분석 방식", mode));
        var road = Fields("도로 조건", ("지형", terrain), ("설계속도 (km/h)", design), ("차로폭 (m)", width),
            ("측방여유폭 (m)", clearance), ("앞지르기 가능 구간 (%)", passing));
        grade = Fields("경사지 보정", ("경사도 (%)", slope), ("경사 길이 (m)", length), ("복합 상향 경사", gradeSegmentsButton),
            ("환산 기준 속도 (km/h)", reference));
        var traffic = Fields("중차량 구성", ("소형 (%)", small), ("중형 (%)", medium), ("대형 (%)", large));
        operating = Fields("운영 조건", ("일방향 첨두 교통량 (대/시)", volume), ("PHF (0 = 자동)", phf),
            ("중방향계수 D", d), ("환산할 서비스수준", target));
        planning = Fields("계획·설계 및 확장", ("연평균 일교통량 (대/일)", aadt), ("설계시간계수 K", k), ("중방향계수 D", new Control()),
            ("목표 서비스수준", new Control()), ("확장 기준 서비스수준", expansion), ("현재 첨두 환산 교통류율 (대/시)", current),
            ("연간 교통량 증가율 (%)", growth), ("공사기간 (년)", construction));
        climbing = Fields("표준트럭 곡선", ("판독 방식", appendixTruckCurves), ("경사 종점 이후 경사 (%)", truckDownstreamGrade),
            ("거리별 표준트럭 속도", truckProfileButton),
            ("경사 끝 속도 (km/h)", truckSpeed),
            ("차로 시점 (m)", climbStart), ("차로 종점 (m)", climbEnd));
        var columns = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3 };
        for (var i = 0; i < 3; i++) columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        var identity = Stack();
        identity.Controls.Add(setup);
        climbingSection = new CollapsibleCard(climbing);
        identity.Controls.Add(climbingSection);
        var geometry = Stack();
        geometry.Controls.Add(road);
        geometry.Controls.Add(grade);
        geometry.Controls.Add(Fields("개량시설 검토 (0 = 미입력)",
            ("턴아웃 접근속도 (km/h)", turnoutSpeed), ("턴아웃 계획 길이 (m)", turnoutLength),
            ("짧은 4차로 구간 길이 (km)", fourLaneLength)));
        var demand = Stack();
        demand.Controls.Add(traffic);
        demand.Controls.Add(operating);
        demand.Controls.Add(planning);
        columns.Controls.Add(identity);
        columns.Controls.Add(geometry);
        columns.Controls.Add(demand);
        sketch = new TwoLaneSketch(() => terrain.SelectedIndex == 1, () => passing.SelectedIndex, () => direction.Text)
            { Dock = DockStyle.Top, Height = 109, Margin = new Padding(4, 3, 4, 6) };
        var inputs = Stack();
        inputs.Controls.Add(FacilityInputLayout.DiagramCard(sketch));
        inputs.Controls.Add(FacilityInputLayout.CardFlow(columns.Controls.Cast<Control>().ToArray()));
        columns.Dispose();
        inputs.Controls.Add(Note("교통량이 많은 한 방향을 입력하세요. 제7장은 직진 통행이 유지되는 연속류 구간에 적용합니다. 신호교차로 간격은 약 3 km 이상이 기본 조건입니다."));
        var inputScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
        inputScroll.Controls.Add(inputs);
        inputPage.Controls.Add(inputScroll);
        SectionTableView.PrepareDetailPage(inputPage);
        resultView = new FacilityResultView(() =>
        {
            var resultScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
            resultScroll.Controls.Add(results);
            return resultScroll;
        }, results);
        outputPage.Controls.Add(resultView);
        InitTable();
        pages.AddPages(tablePage, inputPage, outputPage);
        var bar = new StatusStrip();
        bar.Items.Add(status);
        Controls.Add(FacilityInputLayout.View("2차로도로", 7, resultView.WithTabCommand(pages)));
        Controls.Add(tools);
        Controls.Add(bar);

        foreach (var item in new[] { mode, terrain, width, clearance, passing, target, expansion })
            item.SelectedIndexChanged += (_, _) => Changed();
        foreach (var item in new[] { start, end, design, slope, length, reference, volume, phf, small, medium, large, aadt, k, d, current, growth, construction,
            turnoutSpeed, turnoutLength, fourLaneLength, truckDownstreamGrade })
            item.ValueChanged += (_, _) => Changed();
        foreach (var item in new[] { name, route, direction, truckSpeed, climbStart, climbEnd })
            item.TextChanged += (_, _) => Changed();
        appendixTruckCurves.CheckedChanged += (_, _) => Changed();
        truckProfileButton.Click += (_, _) => EditTruckSpeedProfile();
        gradeSegmentsButton.Click += (_, _) => EditGradeSegments();
        FacilityDetails.InCard("twolane", "location", route, direction, start, end);
        FacilityDetails.InCard("twolane", "geometry", width, clearance);
        slopeDetails = FacilityDetails.InCard("twolane", "slope", slope, length);
        FacilityDetails.InCard("twolane", "truck", appendixTruckCurves, truckDownstreamGrade, truckProfileButton, truckSpeed);
        FacilityDetails.InCard("twolane", "improvements", turnoutSpeed, turnoutLength, fourLaneLength);
        NewTable();
        FacilityInputLayout.RegisterNumericDefaults(this);
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private FacilityDetails? slopeDetails;

    private void UpdateMode()
    {
        var plan = mode.SelectedIndex == 1;
        var climb = mode.SelectedIndex == 2;
        if (climb) terrain.SelectedIndex = 1;
        var equivalent = terrain.SelectedIndex == 1 ? TwoLaneGradeSegment.Equivalent(gradeSegments) : null;
        var composite = equivalent is not null;
        khcsExport.Text = Program.ConvertKhcsCommand;
        khcsExport.ToolTipText = composite ? "KHCS 환산 조건 내보내기" : climb ? "KHCS 운영 입력 내보내기" : Program.ConvertKhcsCommand;
        khcsExport.ToolTipText = composite ? "합계 길이와 길이 가중평균 경사를 KHCS 파일로 저장합니다. 구간별 입력은 자체 프로젝트에 저장합니다."
            : climb ? "경사지 운영에 쓰는 입력을 KHCS 파일로 저장합니다. 표준트럭 판독값은 자체 프로젝트에 저장합니다." : "";
        terrain.Enabled = !climb;
        slopeDetails?.ShowAsMain(terrain.SelectedIndex == 1);
        if (slopeDetails is not null)
        {
            FacilityInputLayout.SetField(gradeSegmentsButton, terrain.SelectedIndex == 1);
            FacilityInputLayout.SetField(reference, terrain.SelectedIndex == 1);
        }
        passing.Enabled = terrain.SelectedIndex == 0;
        slope.Enabled = length.Enabled = !composite;
        gradeSegmentsButton.Text = equivalent is { } geometry ? $"{gradeSegments!.Count}구간 · {geometry.SlopePercent:0.###}%" : "편집";
        var active = (TableLayoutPanel)(plan ? planning : operating).Controls[0];
        if (d.Parent != active)
        {
            active.Controls.Add(d, 1, 2);
            active.Controls.Add(target, 1, 3);
        }
        operating.Visible = !plan;
        planning.Visible = plan;
        climbingSection.SetExpanded(climb);
        var useCurve = appendixTruckCurves.Checked;
        truckDownstreamGrade.Enabled = useCurve;
        truckProfileButton.Text = truckSpeedProfile is { Count: > 0 } items ? $"편집 ({items.Count})" : "편집";
        foreach (var manual in new[] { truckSpeed, climbStart, climbEnd })
            manual.Enabled = !useCurve && truckSpeedProfile is not { Count: > 0 };
        sketch.Invalidate();
    }

    private void Changed()
    {
        if (loading) return;
        UpdateMode();
        dirty = true;
        ClearResults();
        SetStatus("입력 변경 · 분석 실행(F5)");
    }

    private double? Optional(TextBox box)
    {
        if (string.IsNullOrWhiteSpace(box.Text)) return null;
        if (double.TryParse(box.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value)) return value;
        throw new FacilityInputError($"{box.AccessibleName} 값은 숫자여야 합니다.", box);
    }

    private TwoLaneInput ReadInput()
    {
        var isClimb = mode.SelectedIndex == 2;
        var activeGrades = terrain.SelectedIndex == 1 ? gradeSegments : null;
        return new()
        {
            Name = name.Text, Route = route.Text, Direction = direction.Text, StartKm = (double)start.Value, EndKm = (double)end.Value,
            Mode = (TwoLaneMode)mode.SelectedIndex, Grade = terrain.SelectedIndex == 1, DesignSpeed = (double)design.Value,
            Width = width.SelectedIndex, Clearance = clearance.SelectedIndex, Passing = passing.SelectedIndex, Slope = (double)slope.Value,
            Length = (double)length.Value, GradeSegments = activeGrades,
            ReferenceSpeed = (double)reference.Value, Volume = (double)volume.Value, Phf = (double)phf.Value,
            Small = (double)small.Value, Medium = (double)medium.Value, Large = (double)large.Value, Aadt = (double)aadt.Value,
            K = (double)k.Value, D = (double)d.Value, Target = target.SelectedIndex, ExpansionTarget = expansion.SelectedIndex,
            CurrentVolume = (double)current.Value, GrowthPercent = (double)growth.Value, ConstructionYears = (double)construction.Value,
            TruckEndSpeed = isClimb ? Optional(truckSpeed) : null, StartOffset = isClimb ? Optional(climbStart) : null,
            EndOffset = isClimb ? Optional(climbEnd) : null,
            UseAppendixTruckCurves = isClimb && appendixTruckCurves.Checked,
            TruckDownstreamGrade = isClimb ? (double)truckDownstreamGrade.Value : 0,
            TruckSpeedProfile = isClimb ? truckSpeedProfile : null,
            TurnoutApproachSpeed = turnoutSpeed.Value == 0 ? null : turnoutSpeed.Value,
            TurnoutLengthM = turnoutLength.Value == 0 ? null : turnoutLength.Value,
            ShortFourLaneLengthKm = fourLaneLength.Value == 0 ? null : fourLaneLength.Value,
        };
    }

    private void LoadInput(TwoLaneInput input, string? file, bool showTable = false)
    {
        loading = true;
        try
        {
            gradeSegments = input.GradeSegments;
            static void Put(NumericUpDown box, double value) => box.Value = (decimal)value;
            static void PutPrecise(NumericUpDown box, double value, int defaultPlaces)
            {
                var number = decimal.Parse(value.ToString("R", CultureInfo.InvariantCulture),
                    NumberStyles.Float, CultureInfo.InvariantCulture);
                var places = (decimal.GetBits(number)[3] >> 16) & 0xff;
                box.DecimalPlaces = Math.Max(defaultPlaces, places);
                box.Value = number;
            }
            name.Text = input.Name; route.Text = input.Route; direction.Text = input.Direction;
            Put(start, input.StartKm); Put(end, input.EndKm); Put(design, input.DesignSpeed);
            mode.SelectedIndex = (int)input.Mode; terrain.SelectedIndex = input.Grade ? 1 : 0;
            width.SelectedIndex = input.Width; clearance.SelectedIndex = input.Clearance; passing.SelectedIndex = input.Passing;
            Put(slope, input.Slope); Put(length, input.Length); Put(reference, input.ReferenceSpeed);
            PutPrecise(volume, input.Volume, 2); PutPrecise(phf, input.Phf, 2);
            Put(small, input.Small); Put(medium, input.Medium); Put(large, input.Large);
            PutPrecise(aadt, input.Aadt, 0); PutPrecise(k, input.K, 3); PutPrecise(d, input.D, 3);
            PutPrecise(current, input.CurrentVolume, 2); PutPrecise(growth, input.GrowthPercent, 2);
            PutPrecise(construction, input.ConstructionYears, 2);
            target.SelectedIndex = input.Target; expansion.SelectedIndex = input.ExpansionTarget;
            truckSpeed.Text = input.TruckEndSpeed?.ToString(CultureInfo.CurrentCulture) ?? "";
            climbStart.Text = input.StartOffset?.ToString(CultureInfo.CurrentCulture) ?? "";
            climbEnd.Text = input.EndOffset?.ToString(CultureInfo.CurrentCulture) ?? "";
            appendixTruckCurves.Checked = input.UseAppendixTruckCurves;
            truckSpeedProfile = input.TruckSpeedProfile;
            Put(truckDownstreamGrade, input.Mode == TwoLaneMode.ClimbingLane ? input.TruckDownstreamGrade : 0);
            turnoutSpeed.Value = input.TurnoutApproachSpeed ?? 0;
            turnoutLength.Value = input.TurnoutLengthM ?? 0;
            fourLaneLength.Value = input.ShortFourLaneLengthKm ?? 0;
            path = file; dirty = false; importedTitle = null;
            UpdateMode();
            ClearResults();
            pages.Present(showTable ? tablePage : inputPage);
            FacilityDetails.AfterLoad(this, file is not null);
            SetStatus(file is null ? "입력 또는 편람 예제를 선택하세요." : $"{Path.GetFileName(file)} 열기 완료 · 입력값을 확인하세요.");
        }
        finally { loading = false; }
    }

    private void ClearResults()
    {
        analysisGeneration++;
        if (csv is null && results.Controls.Count > 0) return;
        csv = null;
        export.Enabled = false;
        AnalysisPresentation.Clear(this);
        report = null;
        resultView.Clear();
        while (results.Controls.Count > 0) results.Controls[0].Dispose();
        results.Controls.Add(Note("입력값을 확인하고 분석 실행(F5)을 누르세요."));
    }

    private TwoLaneInput ReadAnalysisInput()
    {
        if (small.Value + medium.Value + large.Value > 100)
            throw new FacilityInputError("중차량 구성비의 합은 100% 이하여야 합니다.", new[] { small, medium, large }.FirstOrDefault(field => field.ContainsFocus) ?? small);
        return ReadInput();
    }

    private bool GuardAnalysis(Action action) => Guard(() =>
    {
        try { action(); }
        catch (InvalidDataException error) when (error.Data[nameof(TwoLaneInput)] is string field &&
            error.Data["Minimum"] is double minimum && error.Data["Maximum"] is double maximum)
        {
            if (length.ContainsFocus && (terrain.SelectedIndex != 1 || gradeSegments is not { Count: > 0 }) &&
                field is nameof(TwoLaneInput.StartOffset) or nameof(TwoLaneInput.EndOffset))
                throw new FacilityInputError("경사 길이 (m)는 차로 시점 이상이고 차로 종점 이하여야 합니다.", length);

            var editor = field switch
            {
                nameof(TwoLaneInput.TruckEndSpeed) => truckSpeed,
                nameof(TwoLaneInput.StartOffset) => climbStart,
                nameof(TwoLaneInput.EndOffset) => climbEnd,
                _ => null,
            };
            if (editor is null) throw;
            throw new FacilityInputError(
                $"{editor.AccessibleName}은 {Display(minimum)} 이상 {Display(maximum)} 이하여야 합니다.", editor);
        }
    });

    private void ShowResult(TwoLaneInput input, TwoLaneResult result)
    {
        analysisGeneration++;
        while (results.Controls.Count > 0) results.Controls[0].Dispose();
        var plan = input.Mode == TwoLaneMode.Planning;
        var serviceFlowOnly = !plan && result.PeakFlow is null;
        var target = result.Rows[input.Target];
        string Effect(double? value, string unit) => value is null ? "—" : $"{Display(value)} {unit}";
        var effectLabel = input.Grade ? "추정 평균 오르막속도"
            : "추정 지체차량비율";
        var effectValue = input.Grade
            ? result.Los is null ? "—" : $"{GeneralRoadReports.TwoLaneUphillSpeed(result)} km/h"
            : Effect(result.DelayedPercent, "%");
        string[] summaryHeaders = plan
            ? ["계획 교통량 (대/일)", "첨두 설계시간 교통량 (대/시)", "목표 서비스수준", "검토 차로 수 (편도)"]
            : serviceFlowOnly ? ["목표 서비스 교통량 (대/시/차로)", "용량 (대/시/차로)", "목표 서비스수준"]
            : ["일방향 교통량 (대/시)", effectLabel, "서비스수준", "용량 (대/시/차로)"];
        string[] summary = plan
            ? [FacilityReport.Value(input.Aadt, "0"), FacilityReport.Value(target.DesignFlow, "0"), target.Los, result.Lanes!.Value.ToString()]
            : serviceFlowOnly ? [ResultNumber.Format(target.Flow, 0, ResultMeasure.Supply), ResultNumber.Format(result.Capacity, 0, ResultMeasure.Supply), target.Los]
            : [input.Volume > 0 ? FacilityReport.Value(input.Volume, "0") : "—", effectValue, result.Los ?? "—", ResultNumber.Format(result.Capacity, 0, ResultMeasure.Supply)];
        csv = [[input.Name, input.Route, input.Direction], summaryHeaders, summary];
        string[][] summaryRows = plan
            ? [[ "계획 교통량", summary[0], "대/일"], ["첨두 설계시간 교통량", summary[1], "대/시"],
                ["목표 서비스수준", summary[2], ""], ["검토 차로 수", summary[3], "차로/방향"]]
            : serviceFlowOnly ? [["목표 서비스 교통량", summary[0], "대/시/차로"], ["용량", summary[1], "대/시/차로"],
                ["목표 서비스수준", summary[2], ""], ["서비스수준 판정", "교통량 입력 시 수행", ""]]
            : [["일방향 교통량", summary[0], "대/시"], [effectLabel, effectValue.Replace(" km/h", "").Replace(" %", ""), input.Grade ? "km/h" : "%"],
                ["서비스수준", summary[2], ""], ["용량", summary[3], "대/시/차로"]];
        results.Controls.Add(ResultTable("산정 항목", ["산정 항목", "값", "단위·근거"], summaryRows));
        report = GeneralRoadReports.TwoLane(input, result);
        resultView.Present(report.Explain(), plan
            ? [("첨두 설계교통량 (대/시)", summary[1]), ("소요 차로 (편도)", summary[3]), ("목표 서비스수준", summary[2])]
            : serviceFlowOnly ? summaryHeaders.Zip(summary).ToArray()
                : [(summaryHeaders[0], summary[0]), (effectLabel + (input.Grade ? " (km/h)" : " (%)"), effectValue.Replace(" km/h", "").Replace(" %", "")),
                ("서비스수준", summary[2]), ("용량 (대/시/차로)", summary[3])]);
        AnalysisPresentation.Publish(this, "2026 도로용량편람", summaryHeaders.Zip(summary).ToArray());
        var phfLabel = $"PHF {(result.Phf > 0 ? result.Phf.Value.ToString("F2") : "—")}";
        string[] metrics = plan
            ? [$"편도 {result.Lanes}차로 검토", result.NeedsFourLaneReview ? "4차로 확장 검토 · 상세 차로 수는 제6장 절차로 검토하세요." : "편도 1차로로 목표 수준 충족"]
            : serviceFlowOnly ? []
            : [$"첨두 환산 교통류율 {(result.PeakFlow is double flow ? ResultNumber.FormatBand(flow, 0, result.Rows.Select(row => row.Flow).ToArray(), ResultMeasure.LowerInclusive) + " 대/시" : "—")}", phfLabel,
                $"환산 기준 {target.Los}의 양방향 최대 시간교통량 {Effect(result.BothDirectionsHourly, "대/시")}"];
        if (metrics.Length > 0)
        {
            results.Controls.Add(Note(string.Join("  ·  ", metrics)));
            csv.Add(metrics);
        }
        string[] tableHeaders = plan
            ? ["서비스수준", "서비스 교통량 (대/시/차로)", "PHF", "설계 교통량 (대/시)", "필요 차로 수 (편도)", "참고 AADT 한계 (대/일)"]
            : ["서비스수준", "서비스 교통량 (대/시/차로)", "최대 시간교통량 (대/시)", "기준 V/c", "기준 속도 (km/h)"];
        var rows = result.Rows.Select(row => plan
            ? new[] { row.Los, ResultNumber.Format(row.Flow, 0, ResultMeasure.Supply), row.DesignPhf!.Value.ToString("F2"), FacilityReport.Value(row.DesignFlow, "0"),
                row.Lanes!.Value.ToString("F2"), FacilityReport.Value(row.MaximumAadt, "0") }
            : new[] { row.Los, ResultNumber.Format(row.Flow, 0, ResultMeasure.Supply), FacilityReport.Value(row.Hourly, "0"), row.Vc.ToString("F3"), Display(row.Speed) }).ToArray();
        results.Controls.Add(ResultTable("서비스수준별 기준", tableHeaders, rows));
        csv.Add(tableHeaders);
        csv.AddRange(rows);
        void Detail(string label, string content)
        {
            results.Controls.Add(Note($"{label}  ·  {content}"));
            csv.Add([label, content]);
        }
        if (result.EquivalentGrade is { } equivalent)
            Detail("복합 상향 경사", $"{input.GradeSegments!.Count}구간 · 합계 {equivalent.LengthM:0.###}m · 길이 가중평균 {equivalent.SlopePercent:0.###}%");
        var pceFormat = GeneralRoadReports.TwoLanePceFormat(input.Grade);
        Detail("보정계수", $"차로폭·측방여유폭 {result.WidthFactor:F3}  ·  중차량 {result.HeavyFactor:F3}  ·  소형 / 중형 / 대형 환산계수 " +
            $"{FacilityReport.Value(result.SmallPce, pceFormat)} / {FacilityReport.Value(result.MediumPce, pceFormat)} / {FacilityReport.Value(result.LargePce, pceFormat)}");
        if (result.BeyondGradeCapacityTable)
            Detail("경사 길이", "표 7-6에 제시된 길이 범위를 넘어 해당 경사의 마지막 V/c 구간을 적용했습니다.");
        if (!input.Grade && !plan && result.DelayedPercent.HasValue)
            Detail("지체차량비율", "식 7-1 추정값입니다. 서비스수준은 첨두 환산 교통류율과 서비스 교통량을 비교해 판정합니다.");
        if (result.ExpansionYears.HasValue)
            Detail("확장 시기", $"한계 도달 {Effect(result.ExpansionYears, "년 후")}  ·  " +
                (result.ConstructionStartYears <= 0 ? "즉시 착수 검토" : $"착수까지 최대 {Effect(result.ConstructionStartYears, "년")}"));
        if (result.Climbing is { } climb)
        {
            var usesProfile = climb.UsedSpeedProfileFallback || !input.UseAppendixTruckCurves && input.TruckSpeedProfile is { Count: > 0 };
            string Length(double? meters) => input.UseAppendixTruckCurves && !usesProfile && meters is double estimate
                ? $"약 {Math.Round(estimate / 10, MidpointRounding.AwayFromZero) * 10:N0} m" : Effect(meters, "m");
            Detail("오르막차로", climb.Needed switch
            {
                true when climb.MultipleLowSpeedIntervals => "설치 검토 · 기준속도 미만인 구간이 여러 곳입니다. 각 구간의 설치 범위를 따로 검토하세요.",
                true when usesProfile && climb.EndOffset is null => "설치 검토 · 입력한 거리별 속도에서 회복을 확인할 수 없어 종점과 길이를 비웠습니다.",
                true when input.UseAppendixTruckCurves && climb.EndOffset is null =>
                    $"설치 검토 · 하류 경사 곡선의 판독 범위에서 {Effect(climb.MinimumSpeed, "km/h")} 회복 지점을 확인할 수 없어 종점과 길이를 비웠습니다.",
                true when climb.InstallationLength is null => "설치 검토 · 차로 시점과 종점을 모두 입력하면 설치 길이가 표시됩니다.",
                null when input.UseAppendixTruckCurves => "설치 판정 보류 · 감속곡선에서 경사 끝 속도를 판독할 수 없습니다.",
                true => $"설치 검토 · 설치 길이 {Length(climb.InstallationLength)} (테이퍼 45 m + 60 m 포함)",
                false => "입력 조건에서 설치 검토 기준에 해당하지 않습니다.",
                _ => "서비스수준 E 또는 F에 해당합니다. 표준트럭 감속곡선에서 경사 끝 속도를 판독해 입력하세요.",
            });
            Detail("표준트럭", $"진입 {Effect(climb.EntrySpeed, "km/h")}  ·  유지 기준 {Effect(climb.MinimumSpeed, "km/h")}  ·  속도 감소 {Effect(climb.SpeedLoss, "km/h")}");
            if (usesProfile)
                Detail("거리별 속도 자료", $"판독점 {input.TruckSpeedProfile!.Count}개 · 첫 하락 위치 {Length(climb.StartOffset)} · 회복 위치 {Length(climb.EndOffset)}");
            if (climb.UsedSpeedProfileFallback)
                Detail("적용 기준", climb.CurveLimitSegment is int limitedSegment
                    ? $"자동 추정이 {limitedSegment}구간에서 판독 범위를 벗어나 거리별 속도 자료를 적용했습니다."
                    : "자동 추정으로 설치 범위를 확정할 수 없어 거리별 속도 자료를 적용했습니다.");
            if (input.UseAppendixTruckCurves)
            {
                var decelerationFigure = climb.EntrySpeed <= 60 ? "7B-1" : "7-8";
                var upstream = result.EquivalentGrade is null ? $"상류 경사 {input.Slope:0.##}%" : "구간별 경사와 진입속도로 곡선 연결";
                Detail("편람 곡선", $"그림 {decelerationFigure}·7B-2 판독 근사값 · {upstream} · 하류 경사 {input.TruckDownstreamGrade:+0.##;-0.##;0}%");
                Detail("경사 끝 표준트럭 속도", climb.SpeedLoss.HasValue ? $"{(usesProfile ? "" : "약 ")}{Effect(climb.EntrySpeed - climb.SpeedLoss, "km/h")}"
                    : climb.CurveLimitSegment is int segment ? $"{segment}구간에서 속도 또는 길이가 곡선 판독 범위를 벗어납니다."
                    : "진입속도가 감속곡선의 수렴속도보다 낮습니다. 이 경우의 종점 속도는 감속곡선에서 읽을 수 없습니다.");
                if (climb.SegmentEndSpeeds is { Count: > 0 } speeds)
                {
                    string[] headers = ["상향 경사 구간", "종점 누적 거리 (m)", "종점 추정 속도 (km/h)"];
                    var speedRows = speeds.Select((point, index) => new[] { $"{index + 1}구간", Display(point.Distance), Display(point.Speed) }).ToArray();
                    results.Controls.Add(ResultTable("구간별 표준트럭 속도", headers, speedRows));
                    csv.Add(headers);
                    csv.AddRange(speedRows);
                }
                if (!usesProfile && climb.StartOffset.HasValue)
                {
                    var minimumSpeed = Effect(climb.MinimumSpeed, "km/h");
                    var recovery = climb.EndOffset.HasValue ? $" · {minimumSpeed} 회복 {Length(climb.EndOffset)}" : "";
                    Detail("경사 시점부터 거리", $"{minimumSpeed}까지 감소 {Length(climb.StartOffset)}{recovery}");
                }
            }
        }
        if (result.Improvement is { } improvement)
        {
            if (improvement.TurnoutMinimumM is { } minimum)
            {
                var verdict = improvement.TurnoutMeetsMinimum switch
                {
                    true => $" · 계획 {input.TurnoutLengthM:0.##}m, 최소 길이 충족",
                    false => $" · 계획 {input.TurnoutLengthM:0.##}m, 최소 길이 미달",
                    _ => "",
                };
                Detail("턴아웃", $"접근속도 {input.TurnoutApproachSpeed:0.##}km/h · 최소 {minimum}m (표 7B-1){verdict}");
            }
            else if (input.TurnoutApproachSpeed.HasValue)
                Detail("턴아웃", "표 7B-1의 길이 기준은 접근속도 40km/h 초과부터 제시됩니다.");
            else if (input.TurnoutLengthM.HasValue)
                Detail("턴아웃", "계획 길이와 비교할 접근속도를 입력하세요.");

            if (improvement.ShortFourLaneInReferenceRange is { } inRange)
            {
                var guide = inRange ? "부록 B.7 참고 범위 1.6~2.4km 이내" : "부록 B.7 참고 범위 1.6~2.4km 밖";
                Detail("짧은 4차로 구간", $"계획 {input.ShortFourLaneLengthKm:0.###}km · {guide}");
                if (improvement.ShortFourLaneAtOrAboveUpperReference)
                    Detail("짧은 4차로 구간", "2.4km 이상에서는 기본 2차로 도로라는 운전자 인식이 약해질 수 있습니다.");
            }
        }
        export.Enabled = true;
        pages.SelectedTab = outputPage;
        SetStatus("분석 완료");
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (!TwoLaneFiles.IsTwoLane(file)) { windows.Start(file); return; }
            if (!ConfirmLeave()) return;
            if (FacilityTableProject.IsTable(file, sections.Table)) OpenTable(file);
            else OpenDetail(TwoLaneFiles.Read(file), file);
            RecentFiles.AddOpened(file);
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
            if (ActiveTable is null) TwoLaneFiles.Write(destination, ReadInput());
            else FacilityTableProject.Save(destination, (sections.Table, sections.Snapshot()));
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
        if (csv is not { } rows) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Guard(() =>
        {
            File.WriteAllLines(dialog.FileName, rows.Select(row => string.Join(',', row.Select(
                field => "\"" + field.Replace("\"", "\"\"") + "\""))), new UTF8Encoding(true));
            SaveLocation.RememberFile(dialog.FileName);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);

    private void SetStatus(string message)
    {
        var label = path is null ? importedTitle ?? name.Text : Path.GetFileName(path);
        Text = $"2차로도로 · {Program.ProductName}{(label.Length > 0 ? $" · {label}" : "")}{(dirty ? " *" : "")}";
        status.Text = message;
    }

    private static string Display(double? value) => value is double n ? (Math.Floor(Math.Round(n * 10, 9)) / 10).ToString("N1") : "—";
    private static NumericUpDown Number(decimal max, int decimals = 2, bool compact = false) => new FacilityNumberInput(compact)
    {
        Maximum = max, DecimalPlaces = decimals, Increment = max <= 1 ? .01m : 1, ThousandsSeparator = max >= 1000,
    };
    private static ComboBox Choice(params string[] values)
    {
        var result = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 145 };
        result.Items.AddRange(values);
        return result;
    }
    private static Label Note(string text) => new() { Text = text, AutoSize = true, Padding = new Padding(7, 6, 7, 6) };

    private void EditGradeSegments()
    {
        using var editor = new Form { Text = "복합 상향 경사", ClientSize = new Size(590, 340), StartPosition = FormStartPosition.CenterParent };
        var grid = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "길이 (m)", SortMode = DataGridViewColumnSortMode.NotSortable });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "상향 경사도 (%)", SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var segment in gradeSegments ?? []) grid.Rows.Add(segment.LengthM, segment.SlopePercent);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var accept = new RoundedButton { Text = "적용", AutoSize = true };
        var cancel = new RoundedButton { Text = "취소", AutoSize = true, DialogResult = DialogResult.Cancel };
        actions.Controls.AddRange([cancel, accept]);
        editor.AcceptButton = accept;
        editor.CancelButton = cancel;
        editor.Controls.Add(grid);
        editor.Controls.Add(actions);
        editor.Controls.Add(new Label { Dock = DockStyle.Top, Height = 67, Padding = new Padding(6),
            Text = "구간 길이로 가중평균한 경사도를 서비스 교통량 계산에 적용합니다.\n오르막차로 곡선 추정에는 상향 경사 순서대로 입력하세요.\n모든 행을 지우면 단일 경사 입력으로 돌아갑니다." });
        accept.Click += (_, _) =>
        {
            if (!grid.EndEdit()) return;
            var segments = new List<TwoLaneGradeSegment>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                if (!decimal.TryParse(Convert.ToString(row.Cells[0].Value), out var lengthM) || lengthM <= 0 ||
                    !decimal.TryParse(Convert.ToString(row.Cells[1].Value), out var slopePercent) || slopePercent is < 0 or > 100)
                {
                    AppMessage.Show(editor, $"{row.Index + 1}행의 길이와 상향 경사도를 확인하세요.");
                    return;
                }
                segments.Add(new(lengthM, slopePercent));
            }
            try { TwoLaneGradeSegment.Equivalent(segments); }
            catch (InvalidDataException error) { AppMessage.Show(editor, error.Message); return; }
            gradeSegments = segments.Count > 0 ? segments.ToArray() : null;
            editor.DialogResult = DialogResult.OK;
        };
        DesktopTheme.Apply(editor);
        if (editor.ShowDialog(this) == DialogResult.OK) Changed();
    }

    private void EditTruckSpeedProfile()
    {
        using var editor = new Form { Text = "거리별 표준트럭 속도", ClientSize = new Size(550, 340), StartPosition = FormStartPosition.CenterParent };
        var grid = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "경사 시작부터 거리 (m)", SortMode = DataGridViewColumnSortMode.NotSortable });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "표준트럭 속도 (km/h)", SortMode = DataGridViewColumnSortMode.NotSortable });
        foreach (var point in truckSpeedProfile ?? []) grid.Rows.Add(point.Distance, point.Speed);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var accept = new Button { Text = "적용", AutoSize = true };
        var cancel = new Button { Text = "취소", AutoSize = true, DialogResult = DialogResult.Cancel };
        actions.Controls.AddRange([cancel, accept]);
        editor.CancelButton = cancel;
        editor.Controls.Add(grid);
        editor.Controls.Add(actions);
        editor.Controls.Add(new Label { Dock = DockStyle.Top, Height = 50, Padding = new Padding(6),
            Text = "경사 종점과 이후 속도를 거리 순으로 입력하세요. 0m의 진입속도는 자동으로 적용합니다.\n자동 추정으로 설치 범위를 정할 수 없으면 이 자료를 사용합니다." });
        accept.Click += (_, _) =>
        {
            if (!grid.EndEdit()) return;
            var points = new List<TwoLaneTruckSpeedPoint>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                if (!double.TryParse(Convert.ToString(row.Cells[0].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var distance) ||
                    !double.TryParse(Convert.ToString(row.Cells[1].Value), NumberStyles.Number, CultureInfo.CurrentCulture, out var speed) ||
                    distance <= (points.Count == 0 ? 0 : points[^1].Distance) || distance > 100000 || speed is < 0 or > 150)
                {
                    AppMessage.Show(editor, $"{row.Index + 1}행의 거리 또는 속도를 확인하세요. 거리는 0m 초과부터 오름차순으로 입력하세요.");
                    return;
                }
                points.Add(new(distance, speed));
            }
            truckSpeedProfile = points.Count > 0 ? points.ToArray() : null;
            editor.DialogResult = DialogResult.OK;
        };
        DesktopTheme.Apply(editor);
        if (editor.ShowDialog(this) == DialogResult.OK) Changed();
    }
    private static TableLayoutPanel Stack() => new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
    private static GroupBox Fields(string title, params (string Label, Control Control)[] fields) =>
        FacilityInputLayout.Fields(title, fields);

    private static Control ResultTable(string title, string[] headers, string[][] rows) =>
        AnalysisResultTable.Card(title, headers, rows, facility: true);

    private static ToolStripButton Command(string text, Action action)
    {
        var button = new ToolStripButton(text) { Padding = new Padding(7, 3, 7, 3), Margin = new Padding(2) };
        button.Click += (_, _) => action();
        return button;
    }
}

internal sealed class TwoLaneSketch : Control
{
    private readonly Func<bool> grade;
    private readonly Func<int> passing;
    private readonly Func<string> direction;

    public TwoLaneSketch(Func<bool> grade, Func<int> passing, Func<string> direction)
    {
        this.grade = grade;
        this.passing = passing;
        this.direction = direction;
        AccessibleName = "우측통행 2차로 및 일방향 분석 개념도";
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 420 || Height < 100) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Color.FromArgb(242, 247, 250), Color.FromArgb(202, 219, 227));
        using var ink = new SolidBrush(Color.FromArgb(28, 55, 71));
        using var road = new SolidBrush(Color.FromArgb(43, 60, 71));
        using var analysis = new SolidBrush(Color.FromArgb(26, 102, 116));
        using var stripe = new Pen(Color.FromArgb(246, 195, 67), 2);
        using var dashed = new Pen(stripe.Color, 2) { DashStyle = DashStyle.Dash };
        using var tip = new AdjustableArrowCap(3, 4);
        using var arrow = new Pen(Color.White, 2) { CustomEndCap = tip };
        const int left = 18;
        var top = Font.Height + DesktopTheme.Px(this, 14);
        var lane = Math.Max(1, (Height - top - Font.Height - DesktopTheme.Px(this, 12)) / 2);
        var right = Width - left;
        var span = right - left;
        g.DrawString(grade() ? "경사지 · 선택 방향 오르막" : "평지 · 양방향 2차로", Font, ink, left, 8);
        g.FillRectangle(road, left, top, span, lane);
        g.FillRectangle(analysis, left, top + lane, span, lane);
        var allowed = grade() ? 0 : Math.Max(0, passing()) * span / 5;
        g.DrawLine(dashed, left, top + lane, left + allowed, top + lane);
        g.DrawLine(stripe, left + allowed, top + lane, right, top + lane);
        var middle = Width / 2;
        g.DrawLine(arrow, middle + 36, top + lane / 2, middle - 36, top + lane / 2);
        g.DrawLine(arrow, middle - 36, top + 3 * lane / 2, middle + 36, top + 3 * lane / 2);
        var label = string.IsNullOrWhiteSpace(direction()) ? "분석 방향 →" : $"분석 방향 → {direction()}";
        TextRenderer.DrawText(g, label, Font, new Rectangle(left, top + 2 * lane + 2, span, Font.Height + 4), ink.Color,
            TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
