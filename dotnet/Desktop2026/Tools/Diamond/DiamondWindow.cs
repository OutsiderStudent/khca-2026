using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class DiamondWindow : Form, IAnalysisDocument, IAnalysisSheetSource, ITableDocument
{
    string? IAnalysisDocument.DocumentPath => path;
    string? IAnalysisDocument.DocumentName => mainTabs.OnSheet ? pair.Title : name.Text;
    bool IAnalysisDocument.IsDirty => edits.IsDirty;
    private readonly DocumentEdits edits = new();

    private readonly AnalysisWindows windows;
    private readonly SectionTabs mainTabs;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly FacilityPreview linkDiagram;
    private readonly DiamondLinkMotion linkLaneMotion;
    private readonly TextBox name = new() { Width = 260 };
    private readonly Dictionary<string, TextBox> fields = new();
    private readonly ToolStripStatusLabel status = new();
    private readonly DataGridView geometry = Grid("접근로", "사용", "좌회전 차로", "직진 차로", "우회전 차로", "차로폭 (m)", "경사 (%)",
        "상류링크 길이 (m)", "순행속도 (km/h)");
    private readonly DataGridView traffic = Grid("접근로", "좌회전", "직진", "우회전", "유턴", "좌 FU", "직 FU", "우 FU", "유 FU",
        "El", "Ep", "Eu", "ER", "적색 우회전 보정");
    private readonly CheckBox useOriginDestination = new() { Text = "기종점 교통량으로 분석", AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(6) };
    private readonly DataGridView originDestination = Grid("기종점", "경로", "교통량 (대/시)");
    private readonly DataGridView convertedTraffic = Grid("접근로", "좌회전", "직진", "우회전", "유턴");
    private readonly DataGridView details = Grid("접근로", "정류장 거리 (m)", "좌회전 반경 (m)", "진입 교통량", "진출 교통량", "버스정류장 수",
        "노상주차", "주차 조작량", "보행교통량", "보행 녹색 (초)");
    private readonly DataGridView timings = Grid("차로군", "녹색 (초)", "내부링크 역할", "링크 대기 (대)", "하류 녹색 (초)", "초기 대기 (대)");
    private readonly DataGridView output = AnalysisResultTable.Grid(["차로군", "보정교통량", "포화교통류율", "녹색 손실 (초)", "유효 녹색 (초)",
        "용량", "포화도", "균일 지체", "증분 지체", "추가 지체", "평균제어지체"], [], hoverOnly: true);
    private readonly DataGridView routes = AnalysisResultTable.Grid(["기종점", "보정교통량 (대/시)", "평균제어지체 (초/대)", "서비스수준", "경로"], [], hoverOnly: true);
    private readonly DataGridView independentResults = AnalysisResultTable.Grid(["교차로", "교통량 (대/시)", "평균제어지체 (초/대)", "서비스수준", "주기 (초)", "상태"], [], hoverOnly: true);
    private readonly TabPage resultPage = new("분석 결과");
    private readonly TabPage independentResultPage = new("독립 교차로 결과");
    private readonly Label independentEmpty = new()
    {
        Text = "분석을 실행하면 독립 교차로 결과가 표시됩니다.", Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
    };
    private readonly TabControl resultTabs = new() { Dock = DockStyle.Fill };
    private readonly Label resultSummary = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
    private readonly Label independentSources = new() { AutoSize = true, Padding = new Padding(6) };
    private string? path;
    private FacilityResultView resultView = null!;

    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() => resultReport?.Sheet() ?? GenericAnalysisSheet.Build(this, "연결로–일반도로 결합부", Text);
    private FacilityReport? resultReport;
    private IReadOnlyList<DiamondSignal> inactiveTimings = [];
    private SignalInput? westSignal;
    private SignalInput? eastSignal;

    public DiamondWindow(AnalysisWindows windows, string? requested = null)
    {
        this.windows = windows;
        Text = $"연결로–일반도로 결합부 · {Program.ProductName}";
        ClientSize = new(1100, 675);
        MinimumSize = new(820, 500);
        StartPosition = FormStartPosition.CenterScreen;
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var calculate = AnalysisRunButton.For(this, () => edits.Revision, Guard,
            ReadAnalysisInput, Calculate, ShowResult, sheet: () => mainTabs!.OnSheet);
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        void Command(string label, Action action) => toolbar.Items.Add(label, null, (_, _) => Guard(action));
        Command("새 분석", NewPair);
        Command("차로군 직접 입력", () => LoadInput(DiamondExamples.Blank()));
        Command("파일 열기", () => Open());
        Command("저장", Save);
        Command(Program.ConvertKhcsCommand, ExportKhcs);
        Command("차로군 갱신", () => { if (!mainTabs!.OnSheet) RefreshTimings(); });
        toolbar.Items.Add(calculate);
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        for (var number = 1; number <= 2; number++)
        {
            var example = number;
            examples.DropDownItems.Add($"예제 {number} · {(number == 1 ? "오공구" : "사이육")} 다이아몬드형", null, (_, _) => Guard(() => ShowPair(DiamondPairExamples.Load(example), null)));
        }
        examples.DropDownItems.Add(new ToolStripSeparator());
        for (var number = 1; number <= 2; number++)
        {
            var example = number;
            examples.DropDownItems.Add($"예제 {number} · 차로군 직접 입력", null, (_, _) => Guard(() => LoadInput(DiamondExamples.Load(example))));
        }
        toolbar.Items.Add(examples);
        Command("1점 교차형 · 신호교차로", () => windows.ShowSignal());

        geometry.Columns.RemoveAt(1);
        geometry.Columns.Insert(1, new DataGridViewCheckBoxColumn { HeaderText = "사용" });
        details.Columns.RemoveAt(6);
        details.Columns.Insert(6, new DataGridViewCheckBoxColumn { HeaderText = "노상주차" });
        var roleColumn = new DataGridViewComboBoxColumn { HeaderText = "내부링크 역할" };
        roleColumn.Items.AddRange("해당 없음", "상류", "하류");
        timings.Columns.RemoveAt(2);
        timings.Columns.Insert(2, roleColumn);
        foreach (var table in new[] { geometry, traffic, details, timings }) table.Columns[0].ReadOnly = true;
        foreach (var column in traffic.Columns.Cast<DataGridViewColumn>())
            column.HeaderCell.ToolTipText = column.HeaderText switch
            {
                "El" => "좌회전 직진환산계수 (편람 9장 558쪽)",
                "Ep" => "좌회전곡선반경 영향 (편람 9장 558쪽)",
                "Eu" => "유턴 영향 (편람 9장 558쪽)",
                "ER" => "우회전차로 직진환산계수 (편람 9장 547·558쪽)",
                var text when text.EndsWith(" FU", StringComparison.Ordinal) => $"{text[..^3]} 차로이용률계수 (편람 9장 556쪽)",
                _ => column.HeaderCell.ToolTipText,
            };
        originDestination.Columns[0].ReadOnly = originDestination.Columns[1].ReadOnly = true;
        originDestination.Columns[0].FillWeight = 33;
        originDestination.Columns[1].FillWeight = 175;
        convertedTraffic.ReadOnly = true;
        output.ReadOnly = routes.ReadOnly = independentResults.ReadOnly = true;
        foreach (DataGridViewColumn col in traffic.Columns) col.MinimumWidth = col.Index == 0 ? 112 : 68;
        foreach (DataGridViewColumn col in output.Columns)
            col.MinimumWidth = DesktopTheme.Px(output, col.HeaderText switch
            {
                "차로군" => 125,
                "보정교통량" or "포화교통류율" or "평균제어지체" => 96,
                _ => 68,
            });
        routes.Columns[^1].FillWeight = 210;
        independentResults.Columns[^1].FillWeight = 210;

        var identity = FacilityInputLayout.FormRows();
        var geometryRows = FacilityInputLayout.FormRows();
        var operation = FacilityInputLayout.FormRows();
        var flow = FacilityInputLayout.FormRows();
        var inputTables = new[] { identity, geometryRows, operation, flow };
        foreach (var table in inputTables) table.SuspendLayout();
        void Field(TableLayoutPanel rows, string label, string key)
        {
            var box = new TextBox { Width = 130, AccessibleName = label };
            fields.Add(key, box);
            FacilityInputLayout.AddField(rows, label, box);
        }
        FacilityInputLayout.AddField(identity, "결합부 명칭", name);
        Field(identity, "조사시간", "surveyTime");
        Field(identity, "조사자", "surveyor");
        Field(identity, "교차로1 명칭", "westName");
        Field(identity, "교차로2 명칭", "eastName");
        Field(geometryRows, "교차로 사이 거리 (m)", "length");
        Field(flow, "첨두시간계수 (PHF)", "phf");
        Field(flow, "중차량 비율 (%)", "heavy");
        Field(operation, "기본포화교통류율 (pcphgpl)", "saturation");
        Field(operation, "진행연장시간 (초)", "extension");
        Field(operation, "출발손실시간 (초)", "startup");
        Field(operation, "교차로1 주기 (초)", "west");
        Field(operation, "교차로2 주기 (초)", "east");
        Field(flow, "분석기간 (시간)", "period");
        Field(geometryRows, "차량 간 평균거리 (m)", "spacing");
        Field(geometryRows, "포화차두시간 (초/대)", "headway");
        Field(geometryRows, "상류 순행속도 (m/초)", "upSpeed");
        Field(geometryRows, "하류 순행속도 (m/초)", "downSpeed");
        Field(flow, "상류 포화교통류율 (대/초)", "upFlow");
        Field(flow, "하류 포화교통류율 (대/초)", "downFlow");
        foreach (var table in inputTables) table.ResumeLayout(true);
        var basicCards = FacilityInputLayout.CardFlow(FacilityInputLayout.FormCard("기본 정보", identity),
            FacilityInputLayout.FormCard("교차로 연결 조건", geometryRows));
        var trafficCard = FacilityInputLayout.CardFlow(FacilityInputLayout.FormCard("교통량 공통 조건", flow));
        var operationCard = FacilityInputLayout.CardFlow(FacilityInputLayout.FormCard("신호 운영 조건", operation));
        FacilityDetails.InCard("diamond", "survey", fields["surveyTime"], fields["surveyor"]);
        FacilityDetails.InCard("diamond", "link", fields["spacing"], fields["headway"], fields["upSpeed"], fields["downSpeed"]);
        FacilityDetails.InCard("diamond", "traffic", fields["period"], fields["upFlow"], fields["downFlow"]);
        FacilityDetails.InCard("diamond", "signal", fields["saturation"], fields["extension"], fields["startup"]);
        linkDiagram = new FacilityPreview(DrawLinkPreview);
        linkLaneMotion = new DiamondLinkMotion(linkDiagram);
        linkDiagram.Disposed += (_, _) => linkLaneMotion.Dispose();
        void Preview() => linkDiagram.UpdatePreview("두 교차로와 내부링크",
            $"{LinkEndpointName("westName", "교차로 1")} ↔ {LinkEndpointName("eastName", "교차로 2")} · 내부링크 {LinkSpan()}");
        foreach (var key in new[] { "westName", "eastName", "length" }) fields[key].TextChanged += (_, _) => Preview();
        geometry.CellValueChanged += (_, e) =>
        {
            if (e.ColumnIndex is >= 1 and <= 4 && e.RowIndex is (int)DiamondLeg.WestLink or (int)DiamondLeg.EastLink)
                linkDiagram.Invalidate(invalidateChildren: true);
        };
        Preview();
        var formulaNote = new Label { AutoSize = true, Padding = new Padding(6),
            Text = "포화교통류율을 비워 두면 포화차두시간의 역수를 사용합니다." };

        resultView = new FacilityResultView(() =>
        {
            resultTabs.TabPages.AddRange([
                new("요약") { Controls = { FacilityInputLayout.GridCard("차로군별 결과", output), resultSummary } },
                new("기종점 이동류") { Controls = { FacilityInputLayout.GridCard("기종점 이동류별 결과", routes) } },
                independentResultPage,
            ]);
            return resultTabs;
        }, resultTabs, output, resultSummary, routes, independentResultPage);
        resultPage.Controls.Add(resultView);
        var independentActions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        for (var number = 1; number <= 2; number++)
        {
            var side = number;
            var connect = new RoundedButton { Text = $"교차로{side} 파일 연결", AutoSize = true };
            connect.Click += (_, _) => Guard(() => ConnectSignal(side));
            var remove = new RoundedButton { Text = $"교차로{side} 연결 해제", AutoSize = true };
            remove.Click += (_, _) => SetSignal(side, null);
            independentActions.Controls.AddRange([connect, remove]);
        }
        var independentInputs = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true };
        independentInputs.Controls.Add(new Label { Text = "내부링크 200m 이상에서는 제8장 신호교차로 파일을 연결해 교차로별로 분석합니다.",
            AutoSize = true, Padding = new Padding(6) });
        independentInputs.Controls.Add(independentActions);
        independentInputs.Controls.Add(independentSources);
        independentResultPage.Controls.Add(independentResults);
        independentResultPage.Controls.Add(independentEmpty);
        independentResults.Visible = false;

        var originDestinationLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        originDestinationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        originDestinationLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        originDestinationLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        originDestinationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        originDestinationLayout.Controls.Add(new Label { Text = "기종점별 조사 교통량 (대/시)", AutoSize = true, Padding = new Padding(6) }, 0, 0);
        originDestinationLayout.Controls.Add(new Label { Text = "변환된 회전교통량 (대/시)", AutoSize = true, Padding = new Padding(6) }, 1, 0);
        originDestinationLayout.Controls.Add(originDestination, 0, 1);
        originDestinationLayout.Controls.Add(convertedTraffic, 1, 1);
        useOriginDestination.CheckedChanged += (_, _) =>
        {
            for (var i = 1; i <= 4; i++) traffic.Columns[i].Visible = !useOriginDestination.Checked;
            originDestination.Columns[2].ReadOnly = !useOriginDestination.Checked;
            Guard(UpdateConvertedTraffic);
        };
        originDestination.CellEndEdit += (_, _) => Guard(UpdateConvertedTraffic);
        Control GridSection(string title, Control grid, int height)
        {
            var card = FacilityInputLayout.GridCard(title, grid);
            card.Dock = DockStyle.Top;
            card.Height = height;
            return card;
        }
        TabPage InputPage(string title, params Control[] contents)
        {
            var stack = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true,
                ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) } };
            foreach (var item in contents)
            {
                item.Dock = DockStyle.Top;
                stack.Controls.Add(item);
            }
            return new TabPage(title)
            {
                Controls = { new Panel { Dock = DockStyle.Fill, AutoScroll = true, Controls = { stack } } },
            };
        }
        var geometryTab = new TabPage("차로·기하구조");
        var grade = new FacilityDetails("diamond", "grade", null,
            [FacilityDetails.InspectColumn(geometry, 6, value => decimal.TryParse(value?.ToString(), out var number) && number == 0)],
            expanded => FacilityDetails.ShowColumns(geometry, expanded, 6), "세부 열 보기");
        geometry.CellValueChanged += (_, _) => grade.UpdateSummary();
        geometryTab.Controls.Add(FacilityInputLayout.GridCard("차로·기하구조", geometry));
        geometryTab.Controls.Add(grade);
        var surveyGrid = GridSection("접근로 조사 자료", details, 242);
        var surveyFields = Enumerable.Range(1, details.Columns.Count - 1).Select(column =>
            FacilityDetails.InspectColumn(details, column, value => string.IsNullOrWhiteSpace(value?.ToString())
                || decimal.TryParse(value?.ToString(), out var number) && number == 0)).ToArray();
        var survey = new FacilityDetails("diamond", "approachSurvey", surveyGrid, surveyFields, title: "접근로 조사 자료");
        details.CellValueChanged += (_, _) => survey.UpdateSummary();
        var trafficTab = InputPage("교통량", trafficCard, formulaNote, traffic, useOriginDestination,
            GridSection("기종점 교통량", originDestinationLayout, 322), survey);
        var trafficStack = (TableLayoutPanel)traffic.Parent!;
        traffic.Visible = false;
        trafficTab.VisibleChanged += (_, _) =>
        {
            if (!trafficTab.Visible || traffic.Parent != trafficStack) return;
            var index = trafficStack.Controls.GetChildIndex(traffic);
            trafficStack.SuspendLayout();
            try
            {
                var card = GridSection("교통량 및 보정계수", traffic, 265);
                DesktopTheme.Apply(card);
                trafficStack.Controls.Add(card);
                trafficStack.Controls.SetChildIndex(card, index);
                traffic.Visible = true;
            }
            finally { trafficStack.ResumeLayout(performLayout: true); }
        };
        var signalTab = InputPage("신호조건", operationCard, GridSection("차로군 신호조건", timings, 300));
        tabs.TabPages.AddRange([InputPage("기본·연결", FacilityInputLayout.DiagramCard(linkDiagram), basicCards, independentInputs), geometryTab, trafficTab, signalTab, resultPage]);
        tabs.Selecting += (_, e) =>
        {
            if (e.TabPage != signalTab) return;
            Guard(RefreshTimings);
        };
        var strip = new StatusStrip();
        strip.Items.Add(status);
        mainTabs = FacilityInputLayout.Pages(PairPage(), tabs, resultPage);
        Controls.Add(FacilityInputLayout.View("연결로–일반도로 결합부", 9, resultView.WithTabCommand(mainTabs)));
        Controls.Add(toolbar);
        Controls.Add(strip);
        edits.Attach(this, () => Guard(Save), [name, geometry, traffic, originDestination, details, timings, useOriginDestination, .. fields.Values]);
        FillDetail(DiamondExamples.Blank(), null, true);
        var phf = fields["phf"];
        DefaultHints.RecordField(phf);
        flow.Controls.Add(DefaultHints.TextReset(phf, phf.Text), 2, flow.GetRow(phf));
        if (requested is null) NewPair(); else Open(requested);
    }

    private static DataGridView Grid(params string[] headers)
    {
        var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersDefaultCellStyle = new() { WrapMode = DataGridViewTriState.True },
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            BackgroundColor = SystemColors.Window };
        foreach (var header in headers)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private string LinkEndpointName(string key, string fallback) =>
        fields[key].Text.Trim() is { Length: > 0 } text ? text : fallback;

    private string LinkSpan() => FacilityPreview.Display(FacilityPreview.Number(fields["length"].Text), " m");

    private void DrawLinkPreview(FacilityDiagram canvas) =>
        canvas.Diamond(LinkEndpointName("westName", "교차로 1"), LinkEndpointName("eastName", "교차로 2"), LinkSpan(),
            linkLaneMotion.Bands(LinkLanes(DiamondLeg.WestLink), LinkLanes(DiamondLeg.EastLink)));

    private long LinkLanes(DiamondLeg approach)
    {
        var index = (int)approach;
        if (index >= geometry.Rows.Count || geometry.Rows[index] is not { IsNewRow: false } row || row.Cells[1].Value is not true)
            return 0;
        long total = 0;
        for (var column = 2; column <= 4; column++)
        {
            if (int.TryParse(Convert.ToString(row.Cells[column].Value, CultureInfo.CurrentCulture),
                NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var lanes))
                total += Math.Max(0, lanes);
        }
        return total;
    }

    private void LoadInput(DiamondInput input, string? source = null) => FillDetail(input, source, false);

    private void FillDetail(DiamondInput input, string? source, bool pairs)
    {
        linkLaneMotion.Reset();
        _ = DiamondAnalysis.LaneGroups(input);
        path = source;
        name.Text = input.Name;
        fields["surveyTime"].Text = input.SurveyTime;
        fields["surveyor"].Text = input.Surveyor;
        fields["westName"].Text = input.WestName;
        fields["eastName"].Text = input.EastName;
        westSignal = input.WestSignal;
        eastSignal = input.EastSignal;
        UpdateSignalSources();
        foreach (var (key, value) in new (string, double?)[]
        {
            ("length", input.LinkLength), ("heavy", 100 * input.HeavyShare),
            ("saturation", input.BasicSaturationFlow), ("extension", input.GreenExtension), ("startup", input.StartupLoss),
            ("west", input.WestCycle), ("east", input.EastCycle), ("period", input.Period),
            ("spacing", input.QueueSpacing), ("headway", input.SaturationHeadway), ("upSpeed", input.UpstreamSpeed),
            ("downSpeed", input.DownstreamSpeed), ("upFlow", input.UpstreamFlow), ("downFlow", input.DownstreamFlow),
        }) fields[key].Text = value?.ToString(CultureInfo.CurrentCulture) ?? "";
        fields["phf"].Text = input.PeakHourFactor.ToString(input.PeakHourFactor == 1 ? "0.00" : "G", CultureInfo.CurrentCulture);
        geometry.Rows.Clear();
        traffic.Rows.Clear();
        details.Rows.Clear();
        timings.Rows.Clear();
        foreach (var a in input.Approaches.OrderBy(a => a.Leg))
        {
            var label = DiamondAnalysis.LegName(a.Leg);
            geometry.Rows.Add(label, a.Enabled, a.LeftLanes, a.ThroughLanes, a.RightLanes, a.Width, a.Grade,
                a.UpstreamLinkLength, a.CruiseSpeed);
            var detail = a.KhcsDetails ?? new();
            details.Rows.Add(label, detail.BusStopDistance, detail.LeftRadius, detail.EnteringVolume, detail.ExitingVolume,
                detail.BusStops, detail.HasParking, detail.ParkingActivity, detail.Pedestrians, detail.PedestrianGreen);
            traffic.Rows.Add(label, a.Left, a.Through, a.Right, a.UTurn, a.LeftUse, a.ThroughUse, a.RightUse, a.UTurnUse,
                a.LeftGeometry, a.LeftPedestrians, a.LeftUTurns, a.RightEquivalent, a.RedRightFactor);
        }
        originDestination.Rows.Clear();
        string[] paths = [
            "교차로2 NB 좌회전 → 교차로1 WB 직진", "교차로2 NB 우회전", "교차로1 SB 우회전",
            "교차로1 SB 좌회전 → 교차로2 EB 직진", "교차로1 EB 직진 → 교차로2 EB 좌회전", "교차로1 EB 우회전",
            "교차로2 WB 우회전", "교차로2 WB 직진 → 교차로1 WB 좌회전", "EB 두 교차로 직진",
            "WB 두 교차로 직진", "교차로2 NB 직진", "교차로1 SB 직진", "교차로2 NB 유턴", "교차로1 SB 유턴",
        ];
        for (var i = 0; i < paths.Length; i++)
            originDestination.Rows.Add(DiamondAnalysis.OriginDestinationCodes[i].ToString(), paths[i], input.OriginDestinationDemand?[i] ?? 0);
        useOriginDestination.Checked = input.OriginDestinationDemand is not null;
        originDestination.Columns[2].ReadOnly = !useOriginDestination.Checked;
        UpdateConvertedTraffic();
        FillTimings(input);
        output.Rows.Clear();
        AnalysisPresentation.Clear(this);
        resultView.Clear();
        resultReport = null;
        routes.Rows.Clear();
        resultSummary.Text = "";
        // The page of the two junctions stays in place while its own input loads.
        if (!pairs) mainTabs.Present(false);
        tabs.SelectedIndex = 0;
        status.Text = source is null ? "기본 조건과 접근로 교통량을 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        FacilityDetails.AfterLoad(this, source is not null);
        edits.Reset(replaceInput: true);
    }

    private static double Parse(string? text, string label) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value) && double.IsFinite(value)
            ? value : throw new InvalidDataException($"{label}에 숫자를 입력하세요.");

    private double FieldValue(string key)
    {
        var editor = fields[key];
        try { return Parse(editor.Text, editor.AccessibleName!); }
        catch (InvalidDataException error) { throw new FacilityInputError(error.Message, editor); }
    }

    private double[]? ReadOriginDestination()
    {
        if (!useOriginDestination.Checked) return null;
        return originDestination.Rows.Cast<DataGridViewRow>().Select(row =>
        {
            var value = Convert.ToString(row.Cells[2].Value);
            if (string.IsNullOrWhiteSpace(value)) return 0d;
            try { return Parse(value, $"기종점 {row.Cells[0].Value} 교통량"); }
            catch (InvalidDataException error) { throw new FacilityInputError(error.Message, row.Cells[2]); }
        }).ToArray();
    }

    private void UpdateConvertedTraffic()
    {
        var volumes = ReadOriginDestination();
        convertedTraffic.Rows.Clear();
        if (volumes is null) return;
        var converted = DiamondAnalysis.ResolveOriginDestination(DiamondExamples.Blank() with { OriginDestinationDemand = volumes });
        foreach (var approach in converted.Approaches)
            convertedTraffic.Rows.Add(DiamondAnalysis.LegName(approach.Leg), approach.Left, approach.Through, approach.Right, approach.UTurn);
    }

    private DiamondInput ReadInput()
    {
        double? Flow(string key) => string.IsNullOrWhiteSpace(fields[key].Text) ? null : FieldValue(key);
        if (!geometry.EndEdit() || !traffic.EndEdit() || !details.EndEdit() || !timings.EndEdit() || !originDestination.EndEdit())
            throw new InvalidDataException("편집 중인 입력을 확인하세요.");
        static double Cell(DataGridViewRow row, int index, double fallback = 0)
        {
            var text = Convert.ToString(row.Cells[index].Value);
            return string.IsNullOrWhiteSpace(text) ? fallback :
                Parse(text, $"{row.Cells[0].Value} {row.DataGridView!.Columns[index].HeaderText}");
        }
        static int Lanes(DataGridViewRow row, int index)
        {
            var value = Cell(row, index);
            return value >= 0 && value <= int.MaxValue && double.Truncate(value) == value ? (int)value :
                throw new InvalidDataException("차로수에 0 이상의 정수를 입력하세요.");
        }
        var approaches = Enum.GetValues<DiamondLeg>().Select((leg, i) =>
        {
            var g = geometry.Rows[i];
            var t = traffic.Rows[i];
            var d = details.Rows[i];
            var enabled = g.Cells[1].Value is true;
            var detail = new DiamondKhcsApproachDetails(Cell(d, 1), Cell(d, 2), Cell(d, 3), Cell(d, 4), Cell(d, 5),
                d.Cells[6].Value is true, Cell(d, 7), Cell(d, 8), Cell(d, 9));
            return new DiamondApproach(leg, Lanes(g, 2), Lanes(g, 3), Lanes(g, 4),
                Cell(t, 1), Cell(t, 2), Cell(t, 3), Cell(t, 4), Cell(g, 5, 3.5), Cell(g, 6),
                Cell(t, 5, 1), Cell(t, 6, 1), Cell(t, 7, 1), Cell(t, 8, 1), Cell(t, 9, 1), Cell(t, 10, 1), Cell(t, 11, 1),
                Cell(t, 12, 1.16), Cell(t, 13, 1), enabled)
            {
                UpstreamLinkLength = Cell(g, 7), CruiseSpeed = Cell(g, 8, 60),
                KhcsDetails = detail == new DiamondKhcsApproachDetails() ? null : detail,
            };
        }).ToArray();
        var signals = timings.Rows.Cast<DataGridViewRow>().Select(row =>
        {
            var (leg, group) = ((DiamondLeg, string))row.Tag!;
            var role = (row.Cells[2].Value as string) switch
            {
                "상류" => DiamondLinkRole.Upstream, "하류" => DiamondLinkRole.Downstream, _ => DiamondLinkRole.Unrelated,
            };
            return new DiamondSignal(leg, group, Cell(row, 1), role, Cell(row, 3), Cell(row, 4), Cell(row, 5));
        }).Concat(inactiveTimings).ToArray();
        return new DiamondInput
        {
            Name = name.Text, LinkLength = FieldValue("length"), PeakHourFactor = FieldValue("phf"), HeavyShare = FieldValue("heavy") / 100,
            SurveyTime = fields["surveyTime"].Text, Surveyor = fields["surveyor"].Text,
            WestName = fields["westName"].Text, EastName = fields["eastName"].Text,
            BasicSaturationFlow = FieldValue("saturation"), GreenExtension = FieldValue("extension"), StartupLoss = FieldValue("startup"),
            WestCycle = FieldValue("west"), EastCycle = FieldValue("east"), Period = FieldValue("period"), QueueSpacing = FieldValue("spacing"),
            SaturationHeadway = FieldValue("headway"), UpstreamSpeed = FieldValue("upSpeed"), DownstreamSpeed = FieldValue("downSpeed"),
            UpstreamFlow = Flow("upFlow"), DownstreamFlow = Flow("downFlow"), Approaches = approaches, Signals = signals,
            WestSignal = westSignal, EastSignal = eastSignal, OriginDestinationDemand = ReadOriginDestination(),
        };
    }

    private void FillTimings(DiamondInput input)
    {
        var groups = DiamondAnalysis.LaneGroups(input);
        var saved = input.Signals.ToDictionary(row => (row.Leg, row.Group));
        timings.Rows.Clear();
        foreach (var group in groups)
        {
            saved.Remove((group.Leg, group.Code), out var signal);
            var role = signal?.Role switch { DiamondLinkRole.Upstream => "상류", DiamondLinkRole.Downstream => "하류", _ => "해당 없음" };
            var row = timings.Rows.Add($"{DiamondAnalysis.LegName(group.Leg)}-{group.Code}",
                signal?.Green ?? 0, role, signal?.LinkQueue ?? 0, signal?.OverlapGreen ?? 0, signal?.InitialQueue ?? 0);
            timings.Rows[row].Tag = (group.Leg, group.Code);
        }
        inactiveTimings = saved.Values.ToArray();
    }

    private void RefreshTimings() => FillTimings(ReadInput());

    private DiamondInput ReadAnalysisInput()
    {
        var linkLength = FieldValue("length");
        resultView.Clear();
        resultReport = null;
        if (DiamondAnalysis.RequiresIndependentAnalysis(linkLength))
        {
            return new()
            {
                LinkLength = linkLength, WestName = fields["westName"].Text, EastName = fields["eastName"].Text,
                WestSignal = westSignal, EastSignal = eastSignal,
            };
        }
        var input = ReadInput();
        if (input.PeakHourFactor is < .25 or > 1)
            throw new FacilityInputError("첨두시간계수(PHF)는 0.25~1이어야 합니다.", fields["phf"]);
        return input;
    }

    private static (DiamondInput Input, DiamondResult? Combined, IReadOnlyList<DiamondIndependentIntersection>? Independent)
        Calculate(DiamondInput input) => DiamondAnalysis.RequiresIndependentAnalysis(input.LinkLength)
            ? (input, null, DiamondAnalysis.CalculateIndependent(input))
            : (input, DiamondAnalysis.Calculate(input), null);

    private void ShowResult((DiamondInput Input, DiamondResult? Combined, IReadOnlyList<DiamondIndependentIntersection>? Independent) calculation)
    {
        static string Show(double? value) => FacilityReport.Value(value, "0.0");
        if (calculation.Independent is { } independent)
        {
            output.Rows.Clear();
            routes.Rows.Clear();
            resultSummary.Text = "";
            AnalysisPresentation.Publish(this, "독립 교차로 분석", independent.Select(row =>
                ($"{row.Name} 서비스수준", row.Result?.Los ?? "—")).ToArray());
            independentResults.Rows.Clear();
            independentEmpty.Visible = false;
            independentResults.Visible = true;
            AutoHideScroll.LayoutHost(independentResults).Visible = true;
            foreach (var row in independent)
                independentResults.Rows.Add($"{row.Number} · {row.Name}", row.Result?.Volume.ToString("#,0.#") ?? "—",
                    ResultNumber.Format(row.Result?.Delay, 1, ResultMeasure.LowerInclusive), row.Result?.Los ?? "—", Show(row.Result?.Cycle), row.Issue ?? "분석 완료");
            mainTabs.SelectedTab = resultPage;
            resultView.EnsureBody();
            resultTabs.SelectedTab = independentResultPage;
            status.Text = independent.All(row => row.Result is not null) ? "두 교차로 독립 분석 완료" : "개별 교차로의 분석 상태를 확인하세요.";
            return;
        }
        var input = calculation.Input;
        var result = calculation.Combined!;
        ShowIndependentNotice("내부링크가 200 m 미만이어서 독립 교차로 분석에 해당하지 않습니다.");
        const string basis = "2026 도로용량편람";
        resultSummary.Text = $"최대 포화도 {ResultNumber.Format(result.MaximumSaturation, 2, ResultMeasure.LowerInclusive)}";
        resultReport = HighwayReports.Diamond(input, result);
        resultView.Present(resultReport.Explain(), ("기종점 보정교통량 (대/시)", FacilityReport.Value(result.Demand, "0")),
            ("평균제어지체 (초/대)", ResultNumber.Format(result.Delay, 1, ResultMeasure.LowerInclusive)), ("서비스수준", result.Los ?? "—"));
        AnalysisPresentation.Publish(this, basis, ("기종점 보정교통량 (대/시)", FacilityReport.Value(result.Demand, "0")), ("평균제어지체 (초/대)", ResultNumber.Format(result.Delay, 1, ResultMeasure.LowerInclusive)),
            ("서비스수준", result.Los ?? "—"), ("최대 포화도", ResultNumber.Format(result.MaximumSaturation, 2, ResultMeasure.LowerInclusive)));
        output.Rows.Clear();
        foreach (var row in result.Groups)
            output.Rows.Add($"{DiamondAnalysis.LegName(row.Group.Leg)}-{row.Group.Code}", FacilityReport.Value(row.Group.Demand, "0"),
                ResultNumber.Format(row.Group.SaturationFlow, 0, ResultMeasure.Supply), Show(row.GreenLoss), Show(row.EffectiveGreen),
                ResultNumber.Format(row.Capacity, 0, ResultMeasure.Supply),
                ResultNumber.Format(row.Saturation, 2, ResultMeasure.LowerInclusive), Show(row.UniformDelay), Show(row.IncrementalDelay), Show(row.QueueDelay), ResultNumber.Format(row.Delay, 1, ResultMeasure.LowerInclusive));
        routes.Rows.Clear();
        foreach (var route in result.Routes)
            routes.Rows.Add(route.Code, route.Demand > 0 ? route.Demand.ToString("N0") : "—",
                ResultNumber.Format(route.Demand > 0 ? route.Delay : null, 1, ResultMeasure.LowerInclusive),
                route.Demand > 0 ? route.Los ?? "—" : "—",
                string.Join(" → ", route.Path.Select(group => $"{DiamondAnalysis.LegName(group.Leg)}-{group.Code}")));
        mainTabs.SelectedTab = resultPage;
        resultTabs.SelectedIndex = 0;
        status.Text = result.Notices.Count == 0 ? "분석 완료" : string.Join(" ", result.Notices);
    }

    private void ConnectSignal(int number, string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = "2026 신호교차로 파일|*.khca26;*.khcm26;*.khcs" };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        SetSignal(number, SignalFiles.Read(file));
    }

    private void SetSignal(int number, SignalInput? signal)
    {
        if (number == 1) westSignal = signal;
        else eastSignal = signal;
        edits.MarkChanged();
        UpdateSignalSources();
        status.Text = signal is null ? $"교차로{number} 연결 해제" : $"교차로{number} 입력 연결 완료";
    }

    private void UpdateSignalSources()
    {
        static string Show(SignalInput? signal) => signal is null ? "연결 안 됨" :
            string.IsNullOrWhiteSpace(signal.Name) ? "파일 연결됨" : signal.Name;
        independentSources.Text = $"교차로1  {Show(westSignal)}    교차로2  {Show(eastSignal)}";
        ShowIndependentNotice("분석을 실행하면 독립 교차로 결과가 표시됩니다.");
    }

    private void ShowIndependentNotice(string message)
    {
        independentResults.Rows.Clear();
        independentResults.Visible = false;
        AutoHideScroll.LayoutHost(independentResults).Visible = false;
        independentEmpty.Text = message;
        independentEmpty.Visible = true;
        independentEmpty.BringToFront();
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        if (DiamondFiles.ReadSinglePointSignalDraft(file) is not null)
        {
            windows.ShowSignal(file);
            return;
        }
        if (DiamondPairFiles.IsPair(file)) ShowPair(DiamondPairFiles.Read(file), file);
        else LoadInput(DiamondFiles.Read(file), file);
        RecentFiles.AddOpened(file);
    });

    private void Save()
    {
        if (mainTabs.OnSheet) pair.Finish();
        var destination = path;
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
        if (mainTabs.OnSheet) DiamondPairFiles.Write(destination, pair.Input);
        else DiamondFiles.Write(destination, ReadInput());
        path = destination;
        if (chooseFolder) SaveLocation.RememberFile(destination);
        RecentFiles.Add(destination);
        status.Text = migration + "결합부 프로젝트 저장 완료";
        edits.Reset();
    }

    private void ExportKhcs()
    {
        var input = mainTabs.OnSheet ? PairExchange() : ReadInput();
        var changes = DiamondFiles.KhcsPrecisionChanges(input);
        var useBetaPrecision = changes.Count > 0;
        if (useBetaPrecision && AppMessage.Show(this,
                $"KHCS 베타에 맞춰 다음 항목의 소수 자릿수를 줄여 내보낼까요?\n{string.Join(", ", changes)}\n원래 입력은 .khca26 프로젝트로 저장할 수 있습니다.",
                Program.ConvertKhcsCommand, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
            return;
        if (Program.ExportKhcs(this, path, destination => DiamondFiles.WriteOfficial(destination, input, useBetaPrecision)))
        {
            var message = useBetaPrecision ? "베타 입력 정밀도로 KHCS 파일 변환 완료" : "KHCS 파일 변환 완료";
            if (input.OriginDestinationDemand is not null)
                message += " · 기종점 교통량을 회전교통량으로 변환했습니다.";
            status.Text = DiamondFiles.KhcsTrimsMetadata(input)
                ? message + " · 베타에서 재저장하면 결합부 명칭·조사 정보의 앞뒤 공백이 제거됩니다." : message;
        }
    }

    private bool Guard(Action action) => AppMessage.TryInputAction(this, action);
}
