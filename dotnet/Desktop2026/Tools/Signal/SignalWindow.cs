using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow : Form, IAnalysisDocument
{
    string? IAnalysisDocument.DocumentPath => path;
    bool IAnalysisDocument.IsDirty => dirty;
    string? IAnalysisDocument.DocumentName => name.Text.Trim();

    private static readonly SignalDirection[] Directions =
        [SignalDirection.Northbound, SignalDirection.Southbound, SignalDirection.Eastbound, SignalDirection.Westbound];
    private static readonly string[] TurnChoices = Enumerable.Range(0, 9).Select(x => SignalAnalysis.TurnName((SignalTurn)x)).ToArray();
    // Keep the unassigned value for new lanes and existing files. The marking picker omits it.
    private static readonly SignalTurn[] LaneMarkings =
        [SignalTurn.None, SignalTurn.UTurn | SignalTurn.Left, SignalTurn.UTurn, SignalTurn.Left, SignalTurn.Through, SignalTurn.Right,
            SignalTurn.Left | SignalTurn.Through, SignalTurn.Left | SignalTurn.Through | SignalTurn.Right, SignalTurn.Through | SignalTurn.Right,
            // 좌·우 (별표 6 좌우회전): analysed with the 좌·직·우 procedure and no through traffic (편람 확장 적용).
            SignalTurn.Left | SignalTurn.Right];
    private static readonly string[] LaneChoices = LaneMarkings.Select(SignalAnalysis.TurnName).ToArray();
    private const int ThroughQueueColumn = 5;
    private const int LeftModeColumn = 12;
    private const int LeftBusColumn = 13, ThroughBusColumn = 14;
    private const string ProtectedLeft = "보호";
    private const string PermissiveLeft = "비보호";
    private const string CombinedLeft = "보호·비보호 겸용";
    private const int RightModeColumn = 6;
    private const int RightBusColumn = 7;
    private const int RightIslandColumn = 8;
    private const int KhcsRightGreenColumn = 9;
    private const int RightAuxiliaryQueueColumn = 10;
    private const int RightAuxiliaryWidthColumn = 11;
    // Plan drawing only (SignalApproach.Drawing): right-turn channelisation and this leg's exit acceleration lane.
    private const int RightChannelizedColumn = 12, ExitAccelerationColumn = 13, DecelerationDrawingColumn = 14, CrosswalkColumn = 15;
    // Walking speeds for the estimated pedestrian green (경찰청 업무편람: 일반 1.0, 보행약자 0.8, 보호구역 0.7 m/s).
    private static readonly (string Label, double Speed)[] WalkingSpeeds =
        [("일반 1.0 m/s", 1.0), ("보행약자 많은 곳 0.8 m/s", 0.8), ("어린이·노인 보호구역 0.7 m/s", 0.7)];
    private const string Channelized = "도류화";
    private const string NotChannelized = "없음";
    private const string RedRight = "적색 우회전";
    private const string RedRightWithoutCrosswalk = "보행녹색 차단 없음 · 적색 우회전";
    private const string RightSignalGreenLabel = "우회전 전용신호 녹색 (초)";
    private const string NoRedRight = "적색 우회전 금지";
    private const string DedicatedRight = "전용신호";
    private const int UTurnModeColumn = 3;
    private const int UTurnZoneColumn = 6;
    private const int UTurnAuxColumn = 7;
    private const int UTurnBusColumn = 8;
    private const string UTurnLeftGreen = "좌회전 허용 시";
    private const string UTurnPedestrianGreen = "보행녹색";
    private const string UTurnBothGreens = "보행녹색 + 좌회전 허용 시";
    private const string UTurnDedicated = "유턴 전용신호";
    private const SignalTurn UTurnThrough = SignalTurn.UTurn | SignalTurn.Through;
    private readonly AnalysisWindows windows;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage inputPage = new("기본 정보"), lanePage = new("접근로·차로"), trafficPage = new("교통량·기타"),
        phasePage = new("현시 시간·이동"), resultPage = new("분석 결과");
    private readonly Control cardinalLaneView, cardinalPhaseView, cardinalTrafficView;
    private readonly Panel fiveLaneView = new() { Dock = DockStyle.Fill, Visible = false },
        fivePhaseView = new() { Dock = DockStyle.Fill, Visible = false },
        fiveTrafficView = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly ToolStripDropDownButton optimizeButton = new("신호 최적화") { AutoToolTip = false };
    // On: the optimised phases give every crosswalk 7초 + 길이/보행속도. Off reproduces the common practice of
    // optimising without it (user note 2026-12-01: unrealistic, so the result then reports the shortfall).
    private readonly ToolStripMenuItem pedestrianMinimum = new("보행 최소녹색 확보 (횡단보도 길이 기준)") { CheckOnClick = true, Checked = true,
        ToolTipText = "끄면 횡단보도 보행시간을 무시하고 최적화합니다. 이때 결과와 분석지에 보행시간 부족이 표시됩니다." };
    private readonly ToolStripMenuItem optimizeDelay = new("지체 최소화");
    private readonly ToolStripButton exportKhcs = new(Program.ConvertKhcsCommand);
    private SignalInput? fiveLegTemplate;
    private HashSet<SignalDirection> legacyBusApproaches = [];
    private (string? A, string? B, string? C) legacyCrossRoads;
    private readonly TextBox name = new(), surveyor = new(), analyst = new(), loss = new(), extension = new(), period = new();
    private readonly DateTimePicker surveyDate = Calendar(), analysisDate = Calendar();
    private readonly ComboBox hour = Choose(Enumerable.Range(0, 24).Select(h => $"{h:00}:00~{(h + 1) % 24:00}:00").ToArray());
    private readonly ComboBox walkingSpeed = Choose(WalkingSpeeds.Select(item => item.Label).ToArray());
    private readonly CheckBox separateSurvey = new() { Text = "별도 기록", AutoSize = true };
    private readonly TextBox surveyStart = new() { Width = 86, AccessibleName = "조사 시작시간", Enabled = false };
    private readonly TextBox surveyEnd = new() { Width = 86, AccessibleName = "조사 종료시간", Enabled = false };
    private readonly Label singlePointSurveyNote = new() { AutoSize = true, MaximumSize = new Size(650, 0), Padding = new Padding(6, 7, 6, 7) };
    private readonly Label queueImportNote = Note("");
    private Label? fiveQueueImportNote;
    private Dictionary<SignalDirection, double> unassignedQueues = [];
    private Dictionary<SignalDirection, SignalRightGeometry> rightGeometries = [];
    private string? singlePointSurveyTime;
    private readonly ComboBox addDirection = Choose(Directions.Select(SignalDrawingMap.DirectionLabel).ToArray());
    private readonly LaneRoadStrip laneStrip = new() { Margin = new Padding(0, 0, 0, 6) };
    private readonly DataGridView lanes = Grid(), traffic = Grid(), phases = Grid(), rightTraffic = Grid(), uTurnTraffic = Grid();
    private readonly Label cycle = new() { AutoSize = true };
    private readonly TableLayoutPanel resultLayout = Stack();
    private readonly Panel resultView = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly Label resultPrompt = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(12),
        Text = "차로·교통량·현시를 확인하고 분석 실행(F5)을 누르세요.",
    };
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    // 분석지 (xlsx·pdf) in the order of the handbook's 분석 과정 (user request #33, 2026-12-01).
    private readonly ToolStripButton sheetExport = new("분석지 내보내기") { Enabled = false, ToolTipText = "분석 과정 표를 Excel(xlsx) 또는 PDF로 저장합니다." };
    private readonly ToolStripButton batch = new("일괄 분석") { ToolTipText = "폴더 안의 신호교차로 파일(.khcm26, .khcs)을 모두 분석해 요약표와 분석지를 만듭니다." };
    private readonly SignalPlanSketch sketch, phaseSketch;
    private string? path;
    private bool loading, dirty;
    private List<string[]>? csv;

    public SignalWindow(AnalysisWindows windows, string? startupPath)
    {
        this.windows = windows;
        ClientSize = new Size(1160, 730);
        MinimumSize = new Size(930, 620);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { Run(); e.SuppressKeyPress = true; } };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();
        var run = Command("분석 실행", Run);
        run.ToolTipText = "F5";
        var examples = new ToolStripDropDownButton("편람 예제");
        // Only the examples of the handbook (제8장 4. 예제, 표 8-87; user request 2026-12-01). The other cases stay
        // in Verification2026.
        foreach (var sample in new[] { SignalExamples.ManualIntersection(), SignalExamples.ManualCombinedLeft(true),
            SignalExamples.ManualExample3(false), SignalExamples.ManualExample3(true) })
            examples.DropDownItems.Add(sample.Name, null, (_, _) => { if (ConfirmLeave()) { LoadInput(sample, null); Run(); } });
        var tools = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) tools.Renderer = new AnalysisToolbarRenderer(run);
        optimizeDelay.Click += (_, _) => Optimize();
        if (DesktopTheme.CustomColors)
        {
            optimizeButton.DropDown = new ToolStripDropDownMenu { Renderer = new MenuRenderer() };
            optimizeDelay.Image = Glyphs.Bitmap("tune", DesktopTheme.Px(tools, 16), DesktopTheme.Muted);
        }
        optimizeButton.DropDownItems.Add(optimizeDelay);
        optimizeButton.DropDownItems.Add(new ToolStripSeparator());
        optimizeButton.DropDownItems.Add(pedestrianMinimum);
        exportKhcs.Click += (_, _) => Guard(() =>
        {
            var input = ReadInput();
            var hasGuidePaths = input.FiveLegGeometry?.GuidePaths is { Count: > 0 };
            var hasThroughQueues = input.Approaches.Any(approach => approach.Lanes.Any(lane => lane.ThroughQueue.HasValue));
            var minimumGreens = input.Stages.Select((stage, index) => (stage.MinimumGreen, Number: index + 1))
                .Where(phase => phase.MinimumGreen != 0)
                .Select(phase => $"{phase.Number}현시 {F(phase.MinimumGreen)}초")
                .ToArray();
            var omitted = new List<string>();
            if (hasGuidePaths) omitted.Add("차로별 유도선");
            if (input.Approaches.Any(approach => approach.CrosswalkSignalized.HasValue))
                omitted.Add("횡단보도 유무·보행신호 토글");
            if (hasThroughQueues) omitted.Add("공용차로의 직진 초기대기 관측값");
            if (minimumGreens.Length > 0)
                omitted.Add($"신호 최적화용 최소녹색 ({string.Join(", ", minimumGreens)})");
            if (input.AnalysisPeriod != SignalAnalysis.DefaultAnalysisPeriod) omitted.Add($"분석기간 {F(input.AnalysisPeriod)}시간 (KHCS 파일에는 항목이 없어 0.25시간으로 읽힙니다)");
            if (omitted.Count > 0 && AppMessage.Show(this,
                $"KHCS 사본에서 다음 항목을 제외합니다.\n\n{string.Join("\n", omitted)}\n\n입력값은 자체 프로젝트(.khcm26)에 저장할 수 있습니다. KHCS 사본을 내보낼까요?",
                Program.ConvertKhcsCommand, MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2)
                != DialogResult.Yes) return;
            var exchangeInput = hasGuidePaths
                ? input with { FiveLegGeometry = input.FiveLegGeometry! with { GuidePaths = null } } : input;
            if (minimumGreens.Length > 0)
                exchangeInput = exchangeInput with
                {
                    Stages = input.Stages.Select(stage => stage with { MinimumGreen = 0 }).ToArray(),
                };
            if (hasThroughQueues)
                exchangeInput = exchangeInput with
                {
                    Approaches = input.Approaches.Select(approach => approach with
                    {
                        Lanes = approach.Lanes.Select(lane => lane with { ThroughQueue = null }).ToArray(),
                    }).ToArray(),
                };
            if (Program.ExportKhcs(this, path, destination => SignalFiles.WriteOfficial(destination, exchangeInput)))
            {
                var messages = new List<string> { "KHCS 내보내기 완료" };
                if (omitted.Count > 0) messages.Add($"KHCS 사본에서 {string.Join(", ", omitted)}을 제외했습니다.");
                if (SignalFiles.KhcsRoundsTrafficVolume(input))
                    messages.Add("베타에서 재저장하면 교통량이 소수 둘째 자리로 반올림됩니다.");
                if (SignalFiles.KhcsRoundsInitialQueue(input))
                    messages.Add("베타에서 재저장하면 초기대기가 소수 둘째 자리로 반올림됩니다.");
                if (SignalFiles.KhcsApproachPrecisionNotice(input) is { } precisionNotice)
                    messages.Add(precisionNotice);
                if (SignalFiles.KhcsTimingPrecisionNotice(input) is { } timingNotice)
                    messages.Add(timingNotice);
                if (input.Approaches.Any(a => a.UnassignedInitialQueue.HasValue))
                    messages.Add("미배정 초기대기는 접근로 합계로 기록했습니다.");
                if (input.SurveyWindow is not null)
                    messages.Add("조사 시작·종료를 기록했습니다. 분석시간대는 .khcm26에 별도로 저장할 수 있습니다.");
                if (input.Approaches.Any(approach => approach.BranchDemand is not null))
                    messages.Add("분기 교통량을 기종점에 저장했습니다. 베타는 기종점 반영 후 분기 교통량을 사용하며 자체판과 차로 배분이 다를 수 있습니다.");
                else if (input.FiveLegGeometry?.HasRecordedDemand(input.Approaches) == true)
                    messages.Add("KHCS 베타에서 기종점 반영 전후의 계산 결과가 달라질 수 있습니다.");
                if (CalculationLimit(input) is { } limit)
                    messages.Insert(1, limit);
                else if (SignalAnalysis.HasSplitProtectedGreen(input))
                    messages.Insert(1, "분리 보호녹색을 보존했습니다. 베타의 용량·지체는 자체판과 다를 수 있습니다.");
                SetStatus(string.Join(" · ", messages));
            }
        });
        tools.Items.AddRange([Command("새 분석", () => { if (ConfirmLeave()) LoadInput(NewSignalInput(), null); }),
            Command("파일 열기", () => Open()), Command("저장", () => Save()), Command("다른 이름으로 저장", () => Save(true)),
            new ToolStripSeparator(), examples, run,
            optimizeButton, exportKhcs, sheetExport, batch]);
        // 결과 CSV removed (user decision 2026-12-01): the 분석지 (xlsx·pdf) replaces it.
        batch.Click += (_, _) => RunBatch();
        export.Click += (_, _) => Export();
        sheetExport.Click += (_, _) => ExportSheet();

        var basicContent = BuildBasic();
        var basicScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Controls = { basicContent } };
        void FitBasicScroll() => basicScroll.AutoScrollMinSize = new Size(0, basicContent.Height + DesktopTheme.Px(basicScroll, 8));
        basicContent.SizeChanged += (_, _) => FitBasicScroll();
        FitBasicScroll();
        inputPage.Controls.Add(basicScroll);
        sketch = new SignalPlanSketch(Geometry, storage: StorageForSketch, uTurnAuxiliary: UTurnAuxiliaryForSketch)
            { Dock = DockStyle.Fill };
        ConfigureSketch(sketch);
        sketch.SelectedApproach = direction => lanes.CurrentRow?.Tag is SignalDirection current && current == direction;
        sketch.ApproachSelected += direction =>
        {
            // Clicking a leg selects that approach and its first lane.
            SelectLaneDirection(direction);
            if (FindLane(direction, 0) is { } first && lanes.EndEdit()) FocusLane(first);
            sketch.Invalidate();
        };
        DataGridViewRow? FindLane(SignalDirection direction, int index) =>
            lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ElementAtOrDefault(index);
        sketch.SelectedLane = (direction, index) => lanes.CurrentRow is { } current && current == FindLane(direction, index);
        // 2013: a lane of the plan opens its marking; here the marking picker of that lane (user request 2026-11-30).
        sketch.LaneSelected += (direction, index) =>
        {
            if (FindLane(direction, index) is not { } row || !lanes.EndEdit()) return;
            FocusLane(row);
            EditLaneMarkings(direction, index, batch: false);
        };
        // Edit lanes directly on the plan.
        sketch.LaneAddRequested += direction =>
        {
            if (fiveLegTemplate is not null || !lanes.EndEdit()) return;
            addDirection.SelectedIndex = (int)direction;
            AddLane();
            SetStatus($"{SignalDrawingMap.DirectionLabel(direction)} 차로 추가 · 차로 표에서 노면표시를 고르세요.");
        };
        sketch.DiagonalAddRequested += clock => Guard(() => AddDiagonalLeg(clock));
        sketch.ApproachRemoveRequested += direction => Guard(() => RemoveApproach(direction));
        sketch.LaneRemoveRequested += (direction, index) =>
        {
            if (fiveLegTemplate is not null || FindLane(direction, index) is not { } row || !lanes.EndEdit()) return;
            FocusLane(row);
            RemoveLane();
            SetStatus($"{SignalDrawingMap.DirectionLabel(direction)} {index + 1}차로 삭제");
        };
        lanes.CurrentCellChanged += (_, _) =>
        {
            sketch.Invalidate();
            if (!loading) RefreshLaneStrip();
        };
        phaseSketch = new SignalPlanSketch(Geometry, StagePreview, StorageForSketch, UsesDedicatedRight, PreviewPermissiveLeft, UTurnAuxiliaryForSketch)
            { Dock = DockStyle.Fill, ShowGuidePaths = true,
                ConditionalRightPreview = direction => SelectedPhaseRow is { } row && ShowConditionalRight(row, direction) };
        ConfigureSketch(phaseSketch);
        phaseSketch.PedestrianGreenPreview = direction => IsPedestrianGreen(direction, false);
        // Traffic first: its tables hold the approach fields the lane tabs bind to.
        cardinalTrafficView = BuildTraffic();
        cardinalLaneView = BuildLanes();
        cardinalPhaseView = BuildPhases();
        trafficPage.Controls.AddRange([cardinalTrafficView, fiveTrafficView]);
        lanePage.Controls.AddRange([cardinalLaneView, fiveLaneView]);
        phasePage.Controls.AddRange([cardinalPhaseView, fivePhaseView]);
        // Tables as wide as the page: headings wrap instead of the tables running off the right edge (user request 2026-11-30).
        resultLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12), Controls = { resultLayout } };
        resultView.Controls.Add(scroll);
        void FitResults()
        {
            // Use the page viewport, even when the scroll panel is widened to hide its native bar.
            var width = Math.Max(1, resultPage.ClientSize.Width - scroll.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
            var limit = new Size(width, 0);
            if (resultLayout.MaximumSize == limit) return;
            resultLayout.MaximumSize = limit;
            resultLayout.MinimumSize = limit;
        }
        resultPage.ClientSizeChanged += (_, _) => FitResults();
        resultPage.VisibleChanged += (_, _) => { if (resultPage.Visible) FitResults(); };
        resultPage.Controls.Add(resultView);
        resultPage.Controls.Add(resultPrompt);
        tabs.TabPages.AddRange([inputPage, lanePage, phasePage, trafficPage, resultPage]);
        var bar = new StatusStrip { Dock = DockStyle.Fill };
        bar.Items.Add(status);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var title = Note("신호교차로 · 2026 도로용량편람 제8장 · 운영분석");
        title.Font = new Font(Font, FontStyle.Bold);
        layout.Controls.Add(title);
        layout.Controls.Add(tools);
        layout.Controls.Add(tabs);
        layout.Controls.Add(bar);
        Controls.Add(layout);

        foreach (var control in new[] { name, surveyor, analyst, loss, extension, period, surveyStart, surveyEnd })
            control.TextChanged += (_, _) => Changed();
        separateSurvey.CheckedChanged += (_, _) =>
        {
            surveyStart.Enabled = surveyEnd.Enabled = separateSurvey.Checked;
            Changed();
        };
        surveyDate.ValueChanged += (_, _) => Changed();
        analysisDate.ValueChanged += (_, _) => Changed();
        hour.SelectedIndexChanged += (_, _) => Changed();
        foreach (var grid in new[] { lanes, traffic, phases, rightTraffic, uTurnTraffic })
        {
            grid.CellValueChanged += (_, _) => Changed();
            grid.CurrentCellDirtyStateChanged += (_, _) =>
            {
                if (grid.CurrentCell is DataGridViewComboBoxCell && grid.IsCurrentCellDirty)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
        }
        phases.CurrentCellChanged += (_, _) =>
        {
            phaseSketch.Invalidate();
            if (!loading) RefreshPhaseBoard();
        };
        LoadInput(NewSignalInput(), null);
        if (startupPath is not null) Shown += (_, _) => Open(startupPath);
    }

    private Control BuildBasic()
    {
        var panel = Stack();
        panel.Padding = new Padding(12);
        var fields = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, Padding = new Padding(10, 7, 0, 0) };
        for (var col = 0; col < fields.ColumnCount; col++)
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / fields.ColumnCount));
        var surveyTimes = new TableLayoutPanel { AutoSize = true, ColumnCount = 5, RowCount = 1, Margin = Padding.Empty };
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        separateSurvey.Anchor = AnchorStyles.Left;
        surveyStart.Anchor = surveyEnd.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        surveyTimes.Controls.Add(separateSurvey, 0, 0);
        surveyTimes.Controls.Add(new Label { Text = "시작", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 0);
        surveyTimes.Controls.Add(surveyStart, 2, 0);
        surveyTimes.Controls.Add(new Label { Text = "종료", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 0);
        surveyTimes.Controls.Add(surveyEnd, 4, 0);
        (string Label, Control Editor)[] inputs = [
            ("교차로명", name), ("조사자명", surveyor), ("조사일자", surveyDate),
            ("분석자명", analyst), ("분석일자", analysisDate), ("분석시간대", hour),
            ("출발손실시간 (초)", loss), ("진입신호 연장시간 (초)", extension), ("분석기간 (시간)", period)];
        for (var i = 0; i < inputs.Length; i++)
            fields.Controls.Add(new ReferenceField(inputs[i].Label, inputs[i].Editor, i), i % 3, i / 3);
        var survey = new ReferenceField("조사시간", surveyTimes, inputs.Length);
        fields.Controls.Add(survey, 0, 3);
        fields.SetColumnSpan(survey, 2);
        // Pedestrian green estimated from the crosswalk length while ‘우회전 보행녹색’ is unchecked (user decision 2026-12-01).
        walkingSpeed.SelectedIndex = 0;
        walkingSpeed.SelectedIndexChanged += (_, _) => Changed();
        fields.Controls.Add(new ReferenceField("보행속도", walkingSpeed, inputs.Length + 1), 2, 3);
        walkingSpeed.AccessibleDescription = "보행녹색 추정에 사용합니다. 7초에 횡단보도 길이를 보행속도로 나눈 시간을 더합니다.";
        panel.Controls.Add(new RoundedGroupBox { Text = "교차로 기본 정보", Dock = DockStyle.Top, AutoSize = true, Controls = { fields } });
        panel.Controls.Add(singlePointSurveyNote);
        // Each special input uses one centred switch row. The switch state also gates editing in the other tabs.
        var guide = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(8, 2, 8, 2) };
        guide.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        guide.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var rowBackground = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Control;
        var descriptions = new List<Label>();
        var rowChecks = new List<CheckBox>();
        var switchFont = new Font(Font, FontStyle.Bold);
        guide.Disposed += (_, _) => switchFont.Dispose();
        foreach (var special in Specials)
        {
            var check = new ToggleSwitch
            {
                Text = special.Input, AutoSize = true, Font = switchFont, Tag = special.Input, Anchor = AnchorStyles.Left,
                Margin = new Padding(4, DesktopTheme.Px(guide, 8), DesktopTheme.Px(guide, 18), DesktopTheme.Px(guide, 8)), BackColor = rowBackground,
            };
            specialChecks[special.Input] = check;
            rowChecks.Add(check);
            guide.Controls.Add(check);
            var description = new Label
            {
                Text = special.When, AutoSize = true, MaximumSize = new Size(DesktopTheme.Px(guide, 680), 0), BackColor = rowBackground,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, DesktopTheme.Px(guide, 8), 0, DesktopTheme.Px(guide, 8)),
            };
            description.Click += (_, _) => check.Checked = !check.Checked;
            descriptions.Add(description);
            guide.Controls.Add(description);
            check.CheckedChanged += (_, _) =>
            {
                SpecialToggled(special, check);
                check.BackColor = description.BackColor = check.Checked
                    ? DesktopTheme.CustomColors ? DesktopTheme.AccentTint : SystemColors.ControlLight
                    : rowBackground;
                guide.Invalidate();
            };
        }
        guide.CellPaint += (_, e) =>
        {
            if (e.Row >= rowChecks.Count) return;
            if (rowChecks[e.Row].Checked)
                using (var tint = new SolidBrush(rowChecks[e.Row].BackColor)) e.Graphics.FillRectangle(tint, e.CellBounds);
            using var line = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Divider : SystemColors.ControlDark);
            e.Graphics.DrawLine(line, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
        };
        // The descriptions wrap at the width their column really has. A fixed wrap width wider than the column made
        // the text wrap again inside a label sized for fewer lines, cutting off its last line (user report 2026-12-01).
        var wrapping = false;
        void FitDescriptions()
        {
            if (wrapping || guide.GetColumnWidths() is not { Length: 2 } widths) return;
            var width = Math.Max(DesktopTheme.Px(guide, 100), widths[1] - 2);
            if (descriptions.All(label => label.MaximumSize.Width == width)) return;
            wrapping = true;
            try { foreach (var label in descriptions) label.MaximumSize = new Size(width, 0); }
            finally { wrapping = false; }
        }
        guide.SizeChanged += (_, _) => FitDescriptions();
        guide.Layout += (_, _) => FitDescriptions();
        panel.Controls.Add(new RoundedGroupBox { Text = "특수 입력", Dock = DockStyle.Top, AutoSize = true, Controls = { guide } });
        // Analysis order and when the special inputs are needed (user request 2026-11-30).
        var flow = new AnalysisFlowChart(
            ("기본 정보", "분석기간 · 출발손실\n진입연장"),
            ("접근로·차로", "차로 구성 · 노면표시\n기하구조"),
            ("현시 시간·이동", "현시별 이동류\n신호시간"),
            ("교통량·기타", "차종별 교통량\n도착률 · 신호 운영"),
            ("분석 실행", "F5"),
            ("분석 결과", "용량 · 평균접근지체\n서비스수준"));
        panel.Controls.Add(new RoundedGroupBox { Text = "분석 순서", Dock = DockStyle.Top, AutoSize = true, Controls = { flow } });
        return panel;
    }

    private Control BuildLanes()
    {
        Column(lanes, "진행 방향", true);
        Column(lanes, "차로", true);
        ComboColumn(lanes, "노면 방향", LaneChoices);
        Column(lanes, "폭 (m)");
        Column(lanes, "초기대기행렬 (승용차)");
        Column(lanes, "직진 초기대기 (선택)");
        lanes.Columns[ThroughQueueColumn].HeaderCell.ToolTipText =
            "직·우 공용차로의 초기대기 합계에 포함된 직진 승용차환산 대수입니다. 미조사는 공란, 조사값이 0이면 0을 입력하세요.";
        addDirection.SelectedIndex = 0;
        // Plan on the left, the approach tabs on the right (user request 2026-11-30), in a narrow window as well
        // (user request 2026-12-01: no longer one above the other).
        return ApproachView(sketch, BuildLaneDirections());
    }

    private static Control ApproachView(SignalPlanSketch plan, Control directions)
    {
        var view = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, Padding = new Padding(10) };
        var removeNote = WrappedNote("삭제할 접근로를 도면에서 오른쪽 클릭한 뒤 ‘접근로 삭제’를 선택하세요.");
        removeNote.Dock = DockStyle.Bottom;
        view.Panel1.Controls.Add(plan);
        view.Panel1.Controls.Add(removeNote);
        view.Panel2.Controls.Add(directions);
        void Arrange()
        {
            var distance = (int)(view.Width * (view.Width < DesktopTheme.Px(view, 900) ? .42 : .46));
            if (distance > view.Panel1MinSize && view.Width - distance > view.Panel2MinSize && view.SplitterDistance != distance)
                view.SplitterDistance = distance;
        }
        view.SizeChanged += (_, _) => Arrange();
        return view;
    }

    private void RefreshLaneStrip()
    {
        var direction = LaneTabDirection ?? lanes.CurrentRow?.Tag as SignalDirection? ??
            lanes.Rows.Cast<DataGridViewRow>().Select(row => row.Tag).OfType<SignalDirection>().Select(value => (SignalDirection?)value).FirstOrDefault();
        var rows = lanes.Rows.Cast<DataGridViewRow>().Where(row => direction.HasValue && Equals(row.Tag, direction.Value)).ToArray();
        laneStrip.SetLanes(rows.Select(row => Turn(row, 2)).ToArray(), Array.IndexOf(rows, lanes.CurrentRow),
            direction.HasValue ? SignalDrawingMap.DirectionLabel(direction.Value) : "",
            rows, 4, 3, ShowDetailedQueues ? ThroughQueueColumn : -1);
        laneStrip.Visible = rows.Length > 0;
        laneCountEditor?.SetCount(rows.Length, minimum: 0, available: direction.HasValue);
    }

    // A lane of the road strip: its marking picker (after the click, the strip is redrawn).
    private void OpenStripLane(int index)
    {
        if (LaneTabDirection is not { } direction || !lanes.EndEdit()) return;
        var rows = lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray();
        if (index >= rows.Length) return;
        FocusLane(rows[index]);
        BeginInvoke(() => EditLaneMarkings(direction, index, batch: false));
    }

    private Control BuildTraffic()
    {
        Column(traffic, "접근로", true);
        foreach (var title in new[] { "접근로 도로명", "좌 승용차", "좌 화물차", "직 승용차", "직 화물차",
            "PHF", "경사 (%)", "좌회전 반경 (m)", "좌회전 수용 차로 수", "상류 포화도", "녹색신호 도착률" }) Column(traffic, title);
        ComboColumn(traffic, "좌회전 운영", [ProtectedLeft, PermissiveLeft, CombinedLeft]);
        traffic.Columns[LeftModeColumn].DisplayIndex = 2;
        Column(traffic, "좌 버스");
        Column(traffic, "직 버스");
        traffic.Columns[LeftBusColumn].DisplayIndex = traffic.Columns[3].DisplayIndex + 1;
        traffic.Columns[ThroughBusColumn].DisplayIndex = traffic.Columns[5].DisplayIndex + 1;
        foreach (var direction in Directions)
        {
            var index = traffic.Rows.Add(SignalDrawingMap.DirectionLabel(direction));
            traffic[LeftModeColumn, index].Value = ProtectedLeft;
            traffic.Rows[index].Tag = direction;
        }
        Column(rightTraffic, "접근로", true);
        foreach (var title in new[] { "우회전 승용차", "우회전 화물차", "보행녹색 시작 (초)", "보행녹색 지속시간 (초)", "우회전 부가차로 (m)" }) Column(rightTraffic, title);
        ComboColumn(rightTraffic, "우회전 운영", [RedRight, RedRightWithoutCrosswalk, NoRedRight, DedicatedRight]);
        rightTraffic.Columns[RightModeColumn].DisplayIndex = 1;
        Column(rightTraffic, "우회전 버스");
        rightTraffic.Columns[RightBusColumn].DisplayIndex = rightTraffic.Columns[2].DisplayIndex + 1;
        Column(rightTraffic, "교통섬 대기공간 (m)");
        Column(rightTraffic, RightSignalGreenLabel);
        rightTraffic.Columns[KhcsRightGreenColumn].HeaderCell.ToolTipText =
            "KHCS 파일 교환용 값입니다. 공란이면 현시의 우회전 녹색을 사용합니다.";
        Column(rightTraffic, "부가차로 초기대기 (대)");
        rightTraffic.Columns[RightAuxiliaryQueueColumn].DisplayIndex = rightTraffic.Columns[5].DisplayIndex + 1;
        Column(rightTraffic, "부가차로 폭 (m)");
        rightTraffic.Columns[RightAuxiliaryWidthColumn].DisplayIndex = rightTraffic.Columns[5].DisplayIndex + 1;
        rightTraffic.Columns[RightAuxiliaryWidthColumn].HeaderCell.ToolTipText = "공란이면 바로 왼쪽 차로와 같은 폭을 적용합니다.";
        ComboColumn(rightTraffic, "우회전 도류화", [NotChannelized, Channelized]);
        rightTraffic.Columns[RightChannelizedColumn].HeaderCell.ToolTipText =
            "평면도에만 쓰입니다. 도류화이면 우회전 전용 회전로와 교통섬을 그립니다. 계산에는 영향이 없습니다.";
        Column(rightTraffic, "진출 가속차로 (m)");
        rightTraffic.Columns[ExitAccelerationColumn].HeaderCell.ToolTipText =
            "이 접근로 방향으로 나가는 차로의 가속차로 길이입니다. 평면도에만 쓰이며 계산에는 영향이 없습니다.";
        Column(rightTraffic, "감속차로 (m)");
        rightTraffic.Columns[DecelerationDrawingColumn].HeaderCell.ToolTipText =
            "우회전 전용차로 앞 감속차로 길이입니다. 평면도에만 쓰이며 계산에는 영향이 없습니다. 직·우 공용차로의 우회전 부가차로는 ‘우회전 부가차로 길이’에 입력합니다.";
        Column(rightTraffic, "횡단보도 길이 (m)");
        rightTraffic.Columns[CrosswalkColumn].HeaderCell.ToolTipText =
            "이 접근로 갈래를 가로지르는 횡단보도 길이입니다. 평면도에 횡단보도를 그리고, 보행신호 조사값이 없을 때 우회전 보행녹색(7초 + 길이/보행속도)을 정합니다.";
        foreach (var direction in Directions)
            rightTraffic.Rows.Add(SignalDrawingMap.DirectionLabel(direction), 0, 0, "", "", "", RedRight, 0, "", "", "", "", NotChannelized, "", "", "");
        Column(uTurnTraffic, "접근로", true);
        Column(uTurnTraffic, "유턴 승용차 (대/시)");
        Column(uTurnTraffic, "유턴 화물차 (대/시)");
        ComboColumn(uTurnTraffic, "유턴 허용 신호", [UTurnLeftGreen, UTurnPedestrianGreen, UTurnBothGreens, UTurnDedicated]);
        uTurnTraffic.Columns[UTurnModeColumn].DisplayIndex = 1;
        Column(uTurnTraffic, "보행녹색 시작 (초)");
        Column(uTurnTraffic, "보행녹색 지속시간 (초)");
        Column(uTurnTraffic, "유턴 허용구간 (m)");
        uTurnTraffic.Columns[UTurnZoneColumn].ToolTipText = "정지선에서 중앙선 점선 구간 끝까지의 거리";
        Column(uTurnTraffic, "유턴 부가차로 (m)");
        uTurnTraffic.Columns[UTurnAuxColumn].ToolTipText = "공용차로 왼쪽에 연결된 유턴 부가차로의 길이. 없으면 공란 또는 0";
        Column(uTurnTraffic, "유턴 버스 (대/시)");
        uTurnTraffic.Columns[UTurnBusColumn].DisplayIndex = uTurnTraffic.Columns[2].DisplayIndex + 1;
        foreach (var direction in Directions)
            uTurnTraffic.Rows.Add(SignalDrawingMap.DirectionLabel(direction), 0, 0, UTurnLeftGreen, "", "", "", "", 0);
        // The three tables hold the values; the direction tabs edit one approach at a time (SignalWindow.Directions.cs).
        var plan = new SignalPlanSketch(Geometry, storage: StorageForSketch, uTurnAuxiliary: UTurnAuxiliaryForSketch)
        {
            SelectedTrafficMovement = CardinalTrafficMovement,
        };
        ConfigureSketch(plan, editCrosswalk: false);
        return TrafficGuideView(plan, BuildTrafficDirections(), volumeMatrix);
    }

    private Control BuildPhases()
    {
        Column(phases, "현시", true);
        Column(phases, "녹색 (초)");
        Column(phases, "황색 (초)");
        Column(phases, "전적색 (초)");
        Column(phases, "최소 녹색 (초)");
        foreach (var direction in Directions)
            ComboColumn(phases, SignalDrawingMap.DirectionLabel(direction), TurnChoices[..4]);
        var actions = Bar();
        // The cycle stands out (user request 2026-11-30).
        cycle.Font = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);
        cycle.ForeColor = DesktopTheme.Accent;
        cycle.Margin = new Padding(3, 6, 16, 3);
        actions.Controls.Add(cycle);
        actions.Controls.Add(new Label
        {
            Text = "카드의 시간 칸에 바로 입력 · + 현시 추가 · 카드를 끌어 순서 변경 · 오른쪽 클릭이나 휴지통으로 삭제",
            AutoSize = true, Margin = new Padding(3, 10, 3, 3), ForeColor = DesktopTheme.Muted,
        });
        // The phase cards edit times and the selected phase's movement table edits permissions.
        // Keep the backing grid with the page for disposal, but out of the workspace's fill-docked scroll hosts.
        phases.Dock = DockStyle.None;
        phases.Visible = false;
        phasePage.Controls.Add(phases);
        var cards = BuildPhaseHeader();
        actions.WrapContents = true;
        var view = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
        view.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        view.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var timingSection = PhaseSection(DockStyle.Top);
        timingSection.Margin = new Padding(0, 0, 0, 10);
        cards.Dock = DockStyle.Top;
        timingSection.Controls.AddRange([actions, cards]);
        var movementSection = PhaseSection(DockStyle.Fill);
        // The movement table of the selected phase, large as in 2013, with the plan of that phase beside it.
        var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopTheme.Px(editor, 423)));
        phaseSketch.Dock = DockStyle.Fill;
        phaseSketch.Margin = new Padding(6, 0, 0, 0);
        editor.Controls.Add(BuildMovementPanel(), 0, 0);
        editor.Controls.Add(phaseSketch, 1, 0);
        movementSection.Controls.Add(editor);
        view.Controls.Add(timingSection, 0, 0);
        view.Controls.Add(movementSection, 0, 1);
        phaseCards.HeaderHeightChanged += () =>
        {
            phasePage.AutoScrollMinSize = new Size(0, DesktopTheme.Px(view, 716) +
                phaseCards.PreferredHeaderHeight - DesktopTheme.Px(view, PhaseCardStrip.HeaderHeight));
        };
        // Short windows scroll the page instead of squeezing the movement table away.
        // A docked view does not make its page scroll by its minimum size: the page's own scroll minimum does
        // (user report 2026-12-01: short windows could not reach the cards and the movement table).
        phasePage.AutoScroll = true;
        phasePage.AutoScrollMinSize = new Size(0, DesktopTheme.Px(view, 716));
        return view;
    }

    private void AddLane()
    {
        var direction = (SignalDirection)addDirection.SelectedIndex;
        if (lanes.Rows.Cast<DataGridViewRow>().Count(r => Equals(r.Tag, direction)) >= 8) return;
        loading = true;
        int index;
        try { index = AddLane(direction, new()); }
        finally { loading = false; }
        var added = lanes.Rows[index];
        lanes.CurrentCell = added.Cells[2];
        Changed();
        FocusLane(added);
    }

    private int AddLane(SignalDirection direction, SignalLane lane)
    {
        var index = lanes.Rows.Add(SignalDrawingMap.DirectionLabel(direction), "", SignalAnalysis.TurnName(lane.Turns), F(lane.Width), lane.Queue,
            lane.ThroughQueue is double throughQueue ? F(throughQueue) : "");
        lanes.Rows[index].Tag = direction;
        return index;
    }

    // "+ SEB" on a four-leg plan: the same intersection with a diagonal leg as a 5-leg plan. The four legs keep
    // their names, lanes (as the 5-leg lane choices: 좌, 직, 우, 직·우) and volumes; the phases become one
    // phase per approach, which is what the 5-leg analysis supports.
    // Removes every lane of an approach (plan right-click menu). An intersection keeps at least three legs.
    private void RemoveApproach(SignalDirection direction)
    {
        if (fiveLegTemplate is not null || !lanes.EndEdit()) return;
        var legs = Geometry();
        if (!legs.ContainsKey(direction)) return;
        var name = SignalDrawingMap.DirectionLabel(direction);
        if (legs.Count <= 3)
        {
            AppMessage.Show(this, "교차로는 접근로가 3개 이상이어야 합니다. 다른 접근로를 먼저 추가하세요.", "접근로 삭제",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (AppMessage.Show(this, $"{name} 접근로의 차로 {legs[direction].Length}개를 모두 지웁니다. 이 접근로의 교통량과 현시 이동은 계산에서 빠집니다.",
                "접근로 삭제", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        loading = true;
        try
        {
            lanes.CurrentCell = null;
            emptyLegs.Remove(direction);
            foreach (var row in lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray())
                lanes.Rows.Remove(row);
        }
        finally { loading = false; }
        Changed();
        SetStatus($"{name} 접근로 삭제 · {legs.Count - 1}지 교차로");
    }

    private void AddDiagonalLeg(int clock)
    {
        if (fiveLegTemplate is not null || !lanes.EndEdit()) return;
        // The four legs of the plan, with or without lanes (user request 2026-12-01: empty legs may stay empty).
        var legs = Geometry().Keys.ToArray();
        if (legs.Length != 4) return;
        var current = ReadInput();
        var label = SignalPlanSketch.DiagonalLabel(clock);
        // No confirmation (user request 2026-12-01: legs are switched on and off on the plan like any other edit). The
        // 4-leg input is kept, so removing the leg again restores its phases (RemoveFiveLegApproach).
        fourLegBeforeDiagonal = current;
        var clocks = legs.Select(SignalDrawingMap.CardinalClock).Append(clock).Order().ToArray();
        var plan = SignalFiveLegGeometry.NewSingleApproachPlan(clocks);
        static SignalTurn FiveLegTurn(SignalTurn turns) =>
            turns is SignalTurn.None or SignalTurn.Left or SignalTurn.Through or SignalTurn.Right or (SignalTurn.Through | SignalTurn.Right) ? turns :
            turns.HasFlag(SignalTurn.Through) ? turns.HasFlag(SignalTurn.Right) ? SignalTurn.Through | SignalTurn.Right : SignalTurn.Through :
            turns.HasFlag(SignalTurn.Left) ? SignalTurn.Left : turns.HasFlag(SignalTurn.Right) ? SignalTurn.Right : SignalTurn.None;
        var approaches = plan.Approaches.Select(approach =>
            current.Approaches.FirstOrDefault(old => old.Direction == approach.Direction) is { } old
                ? approach with
                {
                    Name = string.IsNullOrWhiteSpace(old.Name) ? SignalDrawingMap.DirectionLabel(old.Direction) : old.Name,
                    Lanes = old.Lanes.Count == 0 ? approach.Lanes : old.Lanes.Select(lane =>
                        new SignalLane(FiveLegTurn(lane.Turns), lane.Width, lane.Queue)).ToArray(),
                    Left = old.Left, Through = old.Through, Right = old.Right, Phf = old.Phf, Grade = old.Grade,
                    LeftRadius = old.LeftRadius, OpposingLanes = old.OpposingLanes, AutomaticOpposingLanes = old.AutomaticOpposingLanes,
                    CrosswalkMetres = old.CrosswalkMetres, CrosswalkSignalized = old.CrosswalkSignalized,
                    RightTiming = old.RightTiming,
                    SurveyedCrosswalkTiming = old.SurveyedCrosswalkTiming,
                    GreenArrival = old.GreenArrival, UpstreamSaturation = old.UpstreamSaturation,
                }
                // Legs without lanes and the new leg: one lane without a marking (user decision 2026-12-01).
                : approach with
                {
                    Name = legs.Contains(approach.Direction) ? SignalDrawingMap.DirectionLabel(approach.Direction) : label,
                    AutomaticOpposingLanes = true,
                    RightTiming = null,
                    Lanes = [new SignalLane(SignalTurn.None)],
                }).ToArray();
        var stages = current.Cycle == 0
            ? plan.Stages.Select(stage => stage with { Green = 0, Yellow = 0 }).ToArray()
            : plan.Stages;
        var converted = current with { Approaches = approaches, Stages = stages, FiveLegGeometry = plan.FiveLegGeometry };
        LoadTopology(converted);
        Changed();
        SetStatus($"{label} 접근로 추가 · 5지 교차로는 편람 5·6지 절차(접근로별 단독현시)로 분석합니다. 현시를 확인하세요. " +
            "이 접근로를 삭제하면 4지 현시로 돌아갑니다.");
    }

    // Marking picker for one lane, or for every lane of the approach in turn (LaneMarkingDialog).
    private void EditLaneMarkings(SignalDirection direction, int start, bool batch)
    {
        using var dialog = CreateLaneMarkingDialog(direction, start, batch);
        if (dialog is null) return;
        dialog.ShowDialog(this);
    }

    private LaneMarkingDialog? CreateLaneMarkingDialog(SignalDirection direction, int start, bool batch)
    {
        if (fiveLegTemplate is not null || !lanes.EndEdit()) return null;
        DataGridViewRow[] Rows() => lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray();
        var count = Rows().Length;
        if (count == 0) return null;
        SignalTurn Current(int lane)
        {
            var rows = Rows();
            var rank = lane < rows.Length ? Array.IndexOf(LaneChoices, Cell(rows[lane], 2)) : -1;
            return rank >= 0 ? LaneMarkings[rank] : SignalTurn.None;
        }
        void Apply(int lane, SignalTurn turns)
        {
            var rows = Rows();
            if (lane >= rows.Length) return;
            rows[lane].Cells[2].Value = SignalAnalysis.TurnName(turns);
            FocusLane(rows[lane]);
            SetStatus($"{SignalDrawingMap.DirectionLabel(direction)} {lane + 1}차로 노면표시: {(turns == SignalTurn.None ? "미지정" : SignalAnalysis.TurnName(turns))}");
        }
        return new LaneMarkingDialog(SignalDrawingMap.DirectionLabel(direction), count, start, batch, AllowedMarkings(direction), Current, Apply);
    }

    // Markings whose movements have somewhere to go (user request 2026-11-30): on a 3-leg intersection an approach
    // without an opposite leg has no through markings, one without a leg on its left no left-turn markings.
    // U-turns always have a way back.
    private SignalTurn[] AllowedMarkings(SignalDirection direction)
    {
        var legs = Geometry().Keys.ToHashSet();
        // Leg of an approach = where its traffic comes from; the leg reached by each movement of `direction`.
        var (left, through, right) = direction switch
        {
            SignalDirection.Northbound => (SignalDirection.Eastbound, SignalDirection.Southbound, SignalDirection.Westbound),
            SignalDirection.Southbound => (SignalDirection.Westbound, SignalDirection.Northbound, SignalDirection.Eastbound),
            SignalDirection.Eastbound => (SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound),
            _ => (SignalDirection.Northbound, SignalDirection.Eastbound, SignalDirection.Southbound),
        };
        // With fewer than three legs nothing is filtered: the plan is still being drawn.
        if (legs.Count < 3) return LaneMarkings;
        return LaneMarkings.Where(turns =>
            (!turns.HasFlag(SignalTurn.Left) || legs.Contains(left)) &&
            (!turns.HasFlag(SignalTurn.Through) || legs.Contains(through)) &&
            (!turns.HasFlag(SignalTurn.Right) || legs.Contains(right))).ToArray();
    }

    private void RemoveLane()
    {
        if (lanes.CurrentRow is not { } row) return;
        lanes.Rows.Remove(row);
        Changed();
    }

    private int AddStage(SignalStage stage)
    {
        var cells = new List<object> { "", F(stage.Green), F(stage.Yellow), F(stage.AllRed), F(stage.MinimumGreen) };
        cells.AddRange(Directions.Select(dir => SignalAnalysis.TurnName(stage.For(dir) & (SignalTurn.Left | SignalTurn.Through))));
        var index = phases.Rows.Add(cells.ToArray());
        phases.Rows[index].Tag = stage;
        var geometry = Geometry();
        foreach (var direction in Directions)
        {
            var turns = stage.For(direction);
            var cell = (DataGridViewComboBoxCell)phases[5 + (int)direction, index];
            SetPhaseChoices(cell, UsesDedicatedRight(direction) || turns.HasFlag(SignalTurn.Right),
                UsesDedicatedUTurn(direction), geometry.GetValueOrDefault(direction)?.Any(t => t.HasFlag(SignalTurn.Through)) == true,
                LeftMode(direction), turns);
        }
        return index;
    }

    // Approaches of a new analysis start without lanes (user decision 2026-12-01): they keep their tab and their
    // "+" on the plan until lanes are added. An approach whose lanes were all deleted leaves the plan as before.
    private readonly HashSet<SignalDirection> emptyLegs = [];

    private Dictionary<SignalDirection, SignalTurn[]> Geometry()
    {
        var geometry = lanes.Rows.Cast<DataGridViewRow>()
            .Where(r => r.Tag is SignalDirection).GroupBy(r => (SignalDirection)r.Tag!)
            .ToDictionary(g => g.Key, g => g.Select(r => Turn(r, 2)).ToArray());
        foreach (var direction in emptyLegs) geometry.TryAdd(direction, []);
        return geometry;
    }

    private string LeftMode(SignalDirection direction) => Cell(traffic.Rows[(int)direction], LeftModeColumn);
    private bool PreviewPermissiveLeft(SignalDirection direction) =>
        LeftMode(direction) == PermissiveLeft ||
        LeftMode(direction) == CombinedLeft && StagePreview(direction).HasFlag(SignalTurn.Through);

    private bool UsesDedicatedRight(SignalDirection direction) =>
        Cell(rightTraffic.Rows[(int)direction], RightModeColumn) == DedicatedRight;

    private bool UsesDedicatedUTurn(SignalDirection direction) =>
        Cell(uTurnTraffic.Rows[(int)direction], UTurnModeColumn) == UTurnDedicated;

    private double StorageForSketch(SignalDirection direction)
    {
        if (UsesDedicatedRight(direction)) return 0;
        var row = rightTraffic.Rows[(int)direction];
        double DrawLength(int column) => double.TryParse(Cell(row, column), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var length) && double.IsFinite(length) ? length : 0;
        return Math.Max(DrawLength(5), DrawLength(RightIslandColumn));
    }

    private double RightLength(SignalDirection direction, int column) =>
        double.TryParse(Cell(rightTraffic.Rows[(int)direction], column), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var length) && double.IsFinite(length) && length > 0 ? length : 0;

    private bool ChannelizedForSketch(SignalDirection direction) =>
        Cell(rightTraffic.Rows[(int)direction], RightChannelizedColumn) == Channelized;

    // The visible field edits the applicable length. Keep legacy drawing-only lengths out of operational analysis.
    private DataGridViewCell RightAuxiliaryLengthCell(SignalDirection direction) =>
        rightTraffic[!UsesDedicatedRight(direction) &&
            Geometry().GetValueOrDefault(direction)?.Contains(SignalTurn.Through | SignalTurn.Right) == true
                ? 5 : DecelerationDrawingColumn, (int)direction];

    private double DecelerationForSketch(SignalDirection direction)
    {
        var row = rightTraffic.Rows[(int)direction];
        return Cell(row, 5).Length > 0 && RightAuxiliaryLengthCell(direction).ColumnIndex == 5
            ? RightLength(direction, 5)
            : RightLength(direction, DecelerationDrawingColumn);
    }

    // Saved only when it differs from what a file without it implies (no acceleration lane, channelised
    // exactly when there is an island wait space), so existing projects save byte for byte as before.
    private SignalApproachDrawing? DrawingFor(SignalDirection direction)
    {
        var channelized = ChannelizedForSketch(direction);
        var acceleration = RightLength(direction, ExitAccelerationColumn);
        var implied = RightLength(direction, RightIslandColumn) > 0;
        var deceleration = RightLength(direction, DecelerationDrawingColumn);
        return channelized == implied && acceleration == 0 && deceleration == 0 ? null : new SignalApproachDrawing(channelized, acceleration, deceleration);
    }

    private double CrosswalkForSketch(SignalDirection direction) => RightLength(direction, CrosswalkColumn);

    private void ConfigureSketch(SignalPlanSketch plan, bool editCrosswalk = true)
    {
        plan.Crosswalk = CrosswalkForSketch;
        plan.HasCrosswalk = direction => CrosswalkEnabled(rightTraffic[CrosswalkColumn, (int)direction]);
        if (editCrosswalk) plan.CrosswalkEditRequested += direction => Guard(() => EditCrosswalk(direction));
        plan.Channelized = ChannelizedForSketch;
        plan.Deceleration = DecelerationForSketch;
        plan.OppositeExitLaneOverride = direction => ManualOpposingLanes(traffic.Rows[(int)direction], 9);
    }

    private static int? ManualOpposingLanes(DataGridViewRow row, int column) =>
        double.TryParse(Cell(row, column), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) &&
        value is >= 1 and <= 8 && value == Math.Truncate(value) ? (int)value : null;

    private static int ReadOpposingLanes(DataGridViewRow row, int column, SignalPlanSketch sketch, SignalDirection direction, int fallback)
    {
        if (Cell(row, column).Length == 0) return sketch.OppositeExitLaneCount(direction) ?? fallback;
        var manual = Whole(row, column);
        if (manual is < 1 or > 8) throw new InvalidDataException("대향진출로 차로 수를 1~8로 입력하거나 비워 두세요.");
        return manual;
    }

    private double UTurnAuxiliaryForSketch(SignalDirection direction)
    {
        var row = uTurnTraffic.Rows[(int)direction];
        return Cell(row, UTurnModeColumn) == UTurnBothGreens &&
            double.TryParse(Cell(row, UTurnAuxColumn), out var length) && double.IsFinite(length) ? length : 0;
    }

    private SignalTurn StagePreview(SignalDirection direction)
    {
        if (SelectedPhaseRow is not { } row) return SignalTurn.None;
        var turns = PhaseTurn(row, 5 + (int)direction);
        if (!Geometry().TryGetValue(direction, out var markings) || !markings.Any(marking => marking.HasFlag(SignalTurn.UTurn))) return turns;
        var uTurn = uTurnTraffic.Rows[(int)direction];
        var mode = Cell(uTurn, UTurnModeColumn);
        if (mode == UTurnDedicated) return turns;
        if (mode != UTurnPedestrianGreen && turns.HasFlag(SignalTurn.Left)) return turns | SignalTurn.UTurn;
        if (mode is not (UTurnPedestrianGreen or UTurnBothGreens) ||
            !double.TryParse(Cell(uTurn, 4), out var start) || !double.TryParse(Cell(uTurn, 5), out var duration) ||
            !double.IsFinite(start) || !double.IsFinite(duration) || start < 0 || duration <= 0) return turns;

        var elapsed = 0d;
        var selectedStart = 0d;
        var selectedEnd = 0d;
        foreach (DataGridViewRow phase in phases.Rows)
        {
            if (!double.TryParse(Cell(phase, 1), out var green) || !double.TryParse(Cell(phase, 2), out var yellow) ||
                !double.TryParse(Cell(phase, 3), out var allRed) || !double.IsFinite(green + yellow + allRed)) return turns;
            if (phase == row) { selectedStart = elapsed; selectedEnd = elapsed + green + yellow + allRed; }
            elapsed += green + yellow + allRed;
        }
        if (start < elapsed && duration < elapsed && (start < selectedEnd && start + duration > selectedStart ||
            start - elapsed < selectedEnd && start + duration - elapsed > selectedStart))
            turns |= SignalTurn.UTurn;
        return turns;
    }

    private static void SetPhaseChoices(DataGridViewComboBoxCell cell, bool includeRight, bool includeUTurn,
        bool hasThroughLane, string leftMode, SignalTurn turns)
    {
        var count = includeRight ? 8 : 4;
        var permissive = leftMode == PermissiveLeft;
        string Format(SignalTurn value) => permissive || leftMode == CombinedLeft && value.HasFlag(SignalTurn.Through)
            ? SignalAnalysis.TurnName(value).Replace("좌", "좌(비보호)") : SignalAnalysis.TurnName(value);
        var options = Enumerable.Range(0, count).Select(i => (SignalTurn)i);
        if (includeUTurn)
        {
            options = options.Append(SignalTurn.UTurn);
            if (hasThroughLane) options = options.Append(UTurnThrough);
            else if (turns == UTurnThrough) turns = SignalTurn.UTurn;
        }
        else turns &= ~SignalTurn.UTurn;
        var choices = options.Where(t => !permissive ||
                t == turns || !t.HasFlag(SignalTurn.Left) || t.HasFlag(SignalTurn.Through))
            .Select(Format).ToArray();
        if (!cell.Items.Cast<string>().SequenceEqual(choices))
        {
            cell.Items.Clear();
            cell.Items.AddRange(choices);
        }
        var value = Format(turns);
        if (!Equals(cell.Value, value)) cell.Value = value;
    }

    private void RefreshViews()
    {
        var geometry = Geometry();
        var numbers = new int[4];
        var sharedThroughRight = SignalTurn.Through | SignalTurn.Right;
        foreach (DataGridViewRow row in lanes.Rows)
        {
            var direction = (SignalDirection)row.Tag!;
            row.Cells[1].Value = ++numbers[(int)direction];
            var throughQueue = row.Cells[ThroughQueueColumn];
            throughQueue.ReadOnly = Turn(row, 2) != sharedThroughRight;
            throughQueue.Style.BackColor = throughQueue.ReadOnly ? SystemColors.Control : SystemColors.Window;
            if (throughQueue.ReadOnly && Cell(row, ThroughQueueColumn).Length > 0)
                throughQueue.Value = "";
        }
        lanes.Columns[ThroughQueueColumn].Visible = geometry.Values.Any(markings => markings.Contains(sharedThroughRight));
        if (traffic.CurrentCell is { } cell && !geometry.ContainsKey((SignalDirection)traffic.Rows[cell.RowIndex].Tag!))
            traffic.CurrentCell = null;
        if (phases.CurrentCell is { ColumnIndex: >= 5 } phaseCell && !geometry.ContainsKey((SignalDirection)(phaseCell.ColumnIndex - 5)))
            phases.CurrentCell = null;
        var rightDirections = geometry.Where(g => g.Value.Any(turn => turn.HasFlag(SignalTurn.Right))).Select(g => g.Key).ToHashSet();
        if (rightTraffic.CurrentCell is { } rightCell && !rightDirections.Contains((SignalDirection)rightCell.RowIndex))
            rightTraffic.CurrentCell = null;
        var uTurnDirections = geometry.Where(g => g.Value.Any(t => t.HasFlag(SignalTurn.UTurn))).Select(g => g.Key).ToHashSet();
        if (uTurnTraffic.CurrentCell is { } uTurnCell && !uTurnDirections.Contains((SignalDirection)uTurnCell.RowIndex))
            uTurnTraffic.CurrentCell = null;
        for (var i = 0; i < 4; i++)
        {
            rightTraffic.Rows[i].Visible = rightDirections.Contains((SignalDirection)i);
            uTurnTraffic.Rows[i].Visible = uTurnDirections.Contains((SignalDirection)i);
            var shared = geometry.TryGetValue((SignalDirection)i, out var markings) && markings.Contains(SignalTurn.Through | SignalTurn.Right);
            var dedicated = UsesDedicatedRight((SignalDirection)i);
            foreach (var column in new[] { 3, 4, 5, RightIslandColumn })
            {
                var timingCell = rightTraffic[column, i];
                timingCell.ReadOnly = dedicated || (column is 5 or RightIslandColumn) && !shared;
                timingCell.Style.BackColor = timingCell.ReadOnly ? SystemColors.Control : SystemColors.Window;
            }
            var khcsGreen = rightTraffic[KhcsRightGreenColumn, i];
            khcsGreen.ReadOnly = !dedicated;
            khcsGreen.Style.BackColor = dedicated ? SystemColors.Window : SystemColors.Control;
            var hasBay = TryTime(rightTraffic.Rows[i], 5, out var auxiliary) && auxiliary > 0 ||
                Cell(rightTraffic.Rows[i], 5).Length == 0 &&
                rightGeometries.GetValueOrDefault((SignalDirection)i) is { AuxiliaryMetres: 0, AuxiliaryLaneMetres: not null };
            foreach (var column in new[] { RightAuxiliaryWidthColumn, RightAuxiliaryQueueColumn })
            {
                var auxiliaryCell = rightTraffic[column, i];
                auxiliaryCell.ReadOnly = dedicated || !shared || !hasBay;
                auxiliaryCell.Style.BackColor = auxiliaryCell.ReadOnly ? SystemColors.Control : SystemColors.Window;
            }
            var enabled = geometry.ContainsKey((SignalDirection)i);
            var exclusiveU = markings?.Contains(SignalTurn.UTurn) == true;
            var sharedU = markings?.Contains(SignalTurn.UTurn | SignalTurn.Left) == true;
            var uTurnMode = (DataGridViewComboBoxCell)uTurnTraffic[UTurnModeColumn, i];
            if (!(exclusiveU || sharedU) || (!exclusiveU && uTurnMode.Value is UTurnPedestrianGreen or UTurnDedicated))
                uTurnMode.Value = UTurnLeftGreen;
            if (exclusiveU && !uTurnMode.Items.Contains(UTurnPedestrianGreen))
                uTurnMode.Items.Insert(1, UTurnPedestrianGreen);
            if (!exclusiveU) uTurnMode.Items.Remove(UTurnPedestrianGreen);
            if (exclusiveU && !uTurnMode.Items.Contains(UTurnDedicated)) uTurnMode.Items.Add(UTurnDedicated);
            if (!exclusiveU) uTurnMode.Items.Remove(UTurnDedicated);
            uTurnMode.ReadOnly = !(exclusiveU || sharedU);
            var pedestrianU = uTurnMode.Value is UTurnPedestrianGreen or UTurnBothGreens;
            for (var column = 4; column <= UTurnAuxColumn; column++)
            {
                var timingCell = uTurnTraffic[column, i];
                timingCell.ReadOnly = !pedestrianU || column >= UTurnZoneColumn && !sharedU;
                timingCell.Style.BackColor = timingCell.ReadOnly ? SystemColors.Control : SystemColors.Window;
            }
            traffic.Rows[i].Visible = enabled;
            traffic[LeftModeColumn, i].ReadOnly = markings?.Any(m => m.HasFlag(SignalTurn.Left)) != true;
            phases.Columns[5 + i].Visible = enabled;
            foreach (DataGridViewRow row in phases.Rows)
            {
                var phaseCellForApproach = (DataGridViewComboBoxCell)row.Cells[5 + i];
                var turns = PhaseTurn(row, 5 + i);
                SetPhaseChoices(phaseCellForApproach, dedicated || turns.HasFlag(SignalTurn.Right),
                    exclusiveU && UsesDedicatedUTurn((SignalDirection)i), markings?.Any(t => t.HasFlag(SignalTurn.Through)) == true,
                    LeftMode((SignalDirection)i), turns);
            }
        }
        var showUTurnZone = geometry.Any(kv => kv.Value.Contains(SignalTurn.UTurn | SignalTurn.Left) &&
            Equals(uTurnTraffic[UTurnModeColumn, (int)kv.Key].Value, UTurnBothGreens));
        if (!showUTurnZone && uTurnTraffic.CurrentCell?.ColumnIndex is UTurnZoneColumn or UTurnAuxColumn)
            uTurnTraffic.CurrentCell = null;
        uTurnTraffic.Columns[UTurnZoneColumn].Visible = showUTurnZone;
        uTurnTraffic.Columns[UTurnAuxColumn].Visible = showUTurnZone;
        var valid = true;
        var draftStages = new List<SignalStage>(phases.Rows.Count);
        foreach (DataGridViewRow row in phases.Rows)
        {
            row.Cells[0].Value = $"{row.Index + 1}현시";
            valid &= TryTime(row, 1, out var green) && green is >= .1 and <= 600;
            valid &= TryTime(row, 2, out var yellow) && yellow is >= 0 and <= 20;
            valid &= TryTime(row, 3, out var allRed) && allRed is >= 0 and <= 30;
            draftStages.Add(new()
            {
                Green = green, Yellow = yellow, AllRed = allRed,
                Permissions = geometry.Keys.Select(d => new SignalPermission(d, PhaseTurn(row, 5 + (int)d))).ToArray(),
            });
        }
        var total = draftStages.Sum(s => s.Green + s.Yellow + s.AllRed);
        valid &= double.IsFinite(total);
        if (valid) RefreshSelectedPedestrianTimes(false);
        if (valid) MoveCrossingGreens(draftStages);
        if (valid) EstimateCrossingGreens(draftStages);
        // Cycle = green + yellow + all-red of every phase in use (all rows of the table are in use).
        // The cycle is shown beside the cards (user request 2026-12-01); this line only flags invalid times.
        cycle.Text = valid ? "" : phases.Rows.Cast<DataGridViewRow>().All(row => IsUnenteredPhase(row, 1, 4))
            ? "현시별 녹색시간을 입력하세요." : "신호시간 입력 확인";
        sketch.Invalidate();
        phaseSketch.Invalidate();
        RefreshPhaseBoard();
        RefreshDirectionTabs();
    }

    // Phases of the last refresh, to move the right-turn pedestrian greens with the phases (user request
    // 2026-11-30). Cleared when a file or example is loaded, so loaded values are kept as they are.
    private List<SignalStage>? crossingBaseline;

    private void MoveCrossingGreens(List<SignalStage> stages)
    {
        var before = crossingBaseline;
        crossingBaseline = stages;
        if (before is null || fiveLegTemplate is not null) return;
        bool Same(SignalStage a, SignalStage b) => a.Green == b.Green && a.Yellow == b.Yellow && a.AllRed == b.AllRed &&
            Directions.All(d => a.For(d).HasFlag(SignalTurn.Through) == b.For(d).HasFlag(SignalTurn.Through));
        if (before.Count == stages.Count && before.Zip(stages).All(pair => Same(pair.First, pair.Second))) return;
        var moved = new List<string>();
        foreach (var direction in Directions)
        {
            var row = (int)direction;
            if (HasSurveyedCrosswalk(rightTraffic.Rows[row]) || !TryTime(rightTraffic.Rows[row], 3, out var start) || !TryTime(rightTraffic.Rows[row], 4, out var duration) ||
                SignalAnalysis.MovePedestrianGreen(before, stages, direction, start, duration) is not double next ||
                Math.Abs(next - start) < 1e-9) continue;
            rightTraffic[3, row].Value = F(next);
            moved.Add($"{SignalDrawingMap.DirectionLabel(direction)} {F(start)}→{F(next)}초");
        }
        if (moved.Count > 0) pendingStatus = "현시 변경에 맞춰 적색 우회전 보행녹색 시작을 옮겼습니다: " + string.Join(", ", moved);
    }

    private string? pendingStatus;

    private void Changed()
    {
        if (loading) return;
        loading = true;
        try
        {
            if (fiveLegTemplate is null) RefreshViews();
            else RefreshFiveLegViews();
        }
        finally { loading = false; }
        dirty = true;
        ClearResult();
        SetStatus(pendingStatus ?? "입력 변경 · 분석 실행(F5)");
        pendingStatus = null;
    }

    private SignalInput ReadInput()
    {
        if (fiveLegTemplate is not null) return ReadFiveLegInput();
        foreach (var grid in new[] { lanes, traffic, phases, rightTraffic, uTurnTraffic }) grid.EndEdit();
        var approaches = new List<SignalApproach>();
        foreach (DataGridViewRow row in traffic.Rows)
        {
            var direction = (SignalDirection)row.Tag!;
            var approachLanes = lanes.Rows.Cast<DataGridViewRow>().Where(r => Equals(r.Tag, direction))
                .Select(r => new SignalLane(Turn(r, 2), Value(r, 3), Value(r, 4))
                {
                    ThroughQueue = Cell(r, ThroughQueueColumn).Length == 0 ? null : Value(r, ThroughQueueColumn),
                }).ToArray();
            if (approachLanes.Length == 0 && !emptyLegs.Contains(direction)) continue;
            var usesRight = approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.Right));
            var rightRow = rightTraffic.Rows[(int)direction];
            var right = new SignalVolume(Value(rightRow, 1), Value(rightRow, 2), Value(rightRow, RightBusColumn));
            if (approachLanes.Length == 0 && right.IsEmpty()) continue;
            var uTurnRow = uTurnTraffic.Rows[(int)direction];
            var uTurnMode = Cell(uTurnRow, UTurnModeColumn);
            var sharedU = approachLanes.Any(l => l.Turns == (SignalTurn.UTurn | SignalTurn.Left));
            SignalRightTiming? timing = null;
            var dedicated = usesRight && UsesDedicatedRight(direction);
            var prohibitRightOnRed = usesRight && Cell(rightRow, RightModeColumn) == NoRedRight;
            var crosswalkSignalized = rightRow.Cells[CrosswalkColumn].Tag as bool?;
            var noPedestrianConflict = usesRight && !dedicated && !prohibitRightOnRed &&
                (crosswalkSignalized == false || Cell(rightRow, RightModeColumn) == RedRightWithoutCrosswalk);
            if (noPedestrianConflict && (crosswalkSignalized == true ||
                (crosswalkSignalized != false && RightLength(direction, CrosswalkColumn) > 0)))
                throw new InvalidDataException($"{SignalDrawingMap.DirectionLabel(direction)}의 우회전 운영과 보행신호 설정을 확인하세요.");
            var hasCrosswalk = !noPedestrianConflict && (Cell(rightRow, 3).Length > 0 || Cell(rightRow, 4).Length > 0);
            if (usesRight && !dedicated)
            {
                SignalRightGeometry? geometry = null;
                if (approachLanes.Any(l => l.Turns == (SignalTurn.Through | SignalTurn.Right)))
                {
                    var auxiliary = Cell(rightRow, 5).Length == 0 ? 0 : Value(rightRow, 5);
                    var island = Cell(rightRow, RightIslandColumn).Length == 0 ? 0 : Value(rightRow, RightIslandColumn);
                    var original = rightGeometries.GetValueOrDefault(direction);
                    if (auxiliary != 0 || island != 0)
                    {
                        var laneLength = original is not null && auxiliary == original.AuxiliaryMetres
                            ? original.AuxiliaryLaneMetres : auxiliary > 0 ? auxiliary : null;
                        var throughMarking = (laneLength.HasValue || island > 0) &&
                            (original?.ThroughMarking ?? laneLength.HasValue);
                        var auxiliaryQueue = laneLength.HasValue && Cell(rightRow, RightAuxiliaryQueueColumn).Length > 0
                            ? Value(rightRow, RightAuxiliaryQueueColumn) : 0;
                        double? auxiliaryWidth = laneLength.HasValue && Cell(rightRow, RightAuxiliaryWidthColumn).Length > 0
                            ? Value(rightRow, RightAuxiliaryWidthColumn) : null;
                        if (auxiliaryWidth is double width && Math.Abs(width - approachLanes[^1].Width) <= 1e-8)
                            auxiliaryWidth = null;
                        geometry = new(auxiliary, island, laneLength, throughMarking, auxiliaryQueue, auxiliaryWidth);
                    }
                }
                if (hasCrosswalk || geometry is not null || noPedestrianConflict)
                    timing = new(hasCrosswalk ? Value(rightRow, 3) : 0, hasCrosswalk ? Value(rightRow, 4) : 0,
                        geometry?.StorageMetres ?? 0, geometry) { NoPedestrianConflict = noPedestrianConflict };
            }
            approaches.Add(new()
            {
                Drawing = DrawingFor(direction),
                CrosswalkMetres = RightLength(direction, CrosswalkColumn), CrosswalkSignalized = crosswalkSignalized,
                SurveyedCrosswalkTiming = ReadSurveyedCrosswalk(rightRow),
                PedestrianPhasesUnassigned = PedestrianPhasesAreUnassigned(rightRow),
                Direction = direction, Name = Cell(row, 1), Lanes = approachLanes, Right = right, RightTiming = timing, DedicatedRightSignal = dedicated,
                ProhibitRightOnRed = prohibitRightOnRed,
                KhcsRightSignalGreen = dedicated && Cell(rightRow, KhcsRightGreenColumn).Length > 0 ? Value(rightRow, KhcsRightGreenColumn) : null,
                UnassignedInitialQueue = RemainingQueue(direction, approachLanes, timing?.Geometry?.AuxiliaryInitialQueue ?? 0),
                LegacyRightBusLane = legacyBusApproaches.Contains(direction),
                PermissiveLeft = LeftMode(direction) == PermissiveLeft && approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.Left)),
                CombinedLeft = LeftMode(direction) == CombinedLeft && approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.Left)),
                UTurn = approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.UTurn))
                    ? new(Value(uTurnRow, 1), Value(uTurnRow, 2), Value(uTurnRow, UTurnBusColumn)) : new(),
                DedicatedUTurnSignal = approachLanes.Any(l => l.Turns == SignalTurn.UTurn) && uTurnMode == UTurnDedicated,
                UTurnTiming = approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.UTurn)) && uTurnMode is UTurnPedestrianGreen or UTurnBothGreens
                    ? new(Value(uTurnRow, 4), Value(uTurnRow, 5), uTurnMode == UTurnBothGreens,
                        sharedU ? Value(uTurnRow, UTurnZoneColumn) : 0,
                        sharedU && Cell(uTurnRow, UTurnAuxColumn).Length > 0 ? Value(uTurnRow, UTurnAuxColumn) : 0)
                    : null,
                Left = new(Value(row, 2), Value(row, 3), Value(row, LeftBusColumn)),
                Through = new(Value(row, 4), Value(row, 5), Value(row, ThroughBusColumn)),
                Phf = Value(row, 6), Grade = Value(row, 7), LeftRadius = Value(row, 8), OpposingLanes = ReadOpposingLanes(row, 9, sketch, direction, 2),
                AutomaticOpposingLanes = Cell(row, 9).Length == 0,
                UpstreamSaturation = Cell(row, 10).Length == 0 ? null : Value(row, 10),
                GreenArrival = Cell(row, 11).Length == 0 ? null : Value(row, 11),
            });
        }
        CheckPhaseTimes(ranges: false);
        var stages = phases.Rows.Cast<DataGridViewRow>().Select(row => new SignalStage
        {
            Green = Value(row, 1), Yellow = Value(row, 2), AllRed = Value(row, 3), MinimumGreen = Value(row, 4),
            HighlightedConditionalRights = ReadConditionalRights(row, approaches),
            PedestrianCrossings = ReadPhaseCrossings(row, false)?.Where(direction =>
                approaches.Any(approach => approach.Direction == direction &&
                    CrosswalkEnabled(rightTraffic[CrosswalkColumn, (int)direction]) && approach.CrosswalkSignalized != false)).ToArray(),
            Permissions = approaches.Select(a => new SignalPermission(a.Direction, PhaseTurn(row, 5 + (int)a.Direction)))
                .Where(p => p.Turns != SignalTurn.None).ToArray(),
        }).ToArray();
        return ReadBasic(approaches) with { Stages = stages };
    }

    private SignalInput ReadBasic(IReadOnlyList<SignalApproach> approaches) => new()
    {
        CrossRoadA = legacyCrossRoads.A, CrossRoadB = legacyCrossRoads.B, CrossRoadC = legacyCrossRoads.C,
        Name = name.Text, Surveyor = surveyor.Text, Analyst = analyst.Text, Hour = hour.SelectedIndex,
        SurveyWindow = separateSurvey.Checked ? new(surveyStart.Text, surveyEnd.Text) : null,
        SinglePointSurveyTime = singlePointSurveyTime,
        SurveyDate = DateOnly.FromDateTime(surveyDate.Value), AnalysisDate = DateOnly.FromDateTime(analysisDate.Value),
        StartupLoss = Parse(loss.Text, loss.AccessibleName!), Extension = Parse(extension.Text, extension.AccessibleName!),
        AnalysisPeriod = Parse(period.Text, period.AccessibleName!),
        PedestrianWalkingSpeed = walkingSpeed.SelectedIndex > 0 ? WalkingSpeeds[walkingSpeed.SelectedIndex].Speed : null,
        Approaches = approaches,
        AutomaticPedestrianGreen = !UsesSurveyedPedestrianGreens && approaches.Any(approach =>
            approach.CrosswalkSignalized != false && (approach.CrosswalkMetres > 0 || approach.CrosswalkSignalized == true)),
    };

    private double? RemainingQueue(SignalDirection direction, IReadOnlyList<SignalLane> approachLanes, double auxiliaryQueue = 0) =>
        unassignedQueues.TryGetValue(direction, out var imported) &&
        Math.Abs(approachLanes.Sum(lane => lane.Queue) + auxiliaryQueue - imported) > 1e-9 ? imported : null;

    private static string QueueImportMessage(SignalInput input)
    {
        var totals = input.Approaches.Where(a => a.UnassignedInitialQueue.HasValue).Select(a =>
            $"{(string.IsNullOrWhiteSpace(a.Name) ? SignalDrawingMap.DirectionLabel(a.Direction) : a.Name)} {a.UnassignedInitialQueue:G}");
        var message = string.Join(" · ", totals);
        var comparisonNote = "";
        return message.Length == 0 ? "" :
            $"가져온 초기대기 합계 (승용차 환산 대수) · {message}\n편람 기준 분석은 차로별 초기대기의 합을 맞춰 주세요.{comparisonNote}";
    }

    private void LoadBasic(SignalInput input)
    {
        name.Text = input.Name;
        legacyCrossRoads = (input.CrossRoadA, input.CrossRoadB, input.CrossRoadC);
        analyst.Text = input.Analyst;
        surveyor.Text = input.Surveyor;
        loss.Text = F(input.StartupLoss);
        extension.Text = F(input.Extension);
        period.Text = F(input.AnalysisPeriod);
        hour.SelectedIndex = input.Hour;
        var speedIndex = Array.FindIndex(WalkingSpeeds, item => Math.Abs(item.Speed - (input.PedestrianWalkingSpeed ?? 1.0)) < 1e-9);
        walkingSpeed.SelectedIndex = speedIndex >= 0 ? speedIndex : 0;
        surveyStart.Text = input.SurveyWindow?.Start ?? "";
        surveyEnd.Text = input.SurveyWindow?.End ?? "";
        separateSurvey.Checked = input.SurveyWindow is not null;
        singlePointSurveyTime = input.SinglePointSurveyTime;
        singlePointSurveyNote.Visible = !string.IsNullOrWhiteSpace(singlePointSurveyTime);
        singlePointSurveyNote.Text = singlePointSurveyNote.Visible
            ? $"결합부 원본 조사시간 · {singlePointSurveyTime}"
            : "";
        SetDate(surveyDate, input.SurveyDate);
        SetDate(analysisDate, input.AnalysisDate);
    }

    private static SignalInput NewSignalInput()
    {
        var input = SignalExamples.FourLegBlank(lanes: false);
        return input with
        {
            Approaches = input.Approaches.Select(a => a with { AutomaticOpposingLanes = true, RightTiming = null }).ToArray(),
            Stages = input.Stages.Select(stage => stage with { Green = 0, Yellow = 0, AllRed = 0, MinimumGreen = 0 }).ToArray(),
        };
    }

    private void LoadInput(SignalInput input, string? file)
    {
        fourLegBeforeDiagonal = null;
        ApplyInput(input, file, input.FiveLegGeometry is null ? inputPage : lanePage);
    }

    private void LoadTopology(SignalInput input)
    {
        const int setRedraw = 0x000B;
        var selectedPage = tabs.SelectedTab ?? lanePage;
        var direction = fiveLegTemplate?.FiveLegGeometry is { } old
            ? old.Legs.FirstOrDefault(leg => leg.Id == FiveLegTab(fiveLegTabs))?.Direction
            : LaneTabDirection;
        var previousEditor = fiveLegTemplate is null ? laneEditor : fiveLaneEditor;
        var offset = previousEditor?.AutoScrollPosition ?? Point.Empty;
        var tabHandle = tabs.IsHandleCreated && tabs.Visible ? tabs.Handle : IntPtr.Zero;
        if (tabHandle != IntPtr.Zero) SendTabMessage(tabHandle, setRedraw, IntPtr.Zero, IntPtr.Zero);
        tabs.SuspendLayout();
        try
        {
            ApplyInput(input, path, selectedPage);
            if (input.FiveLegGeometry is null) fourLegBeforeDiagonal = null;
            if (direction is { } selected)
            {
                if (input.FiveLegGeometry is { } geometry)
                {
                    if (geometry.Legs.FirstOrDefault(leg => leg.Direction == selected) is { } surviving)
                        selectFiveLeg?.Invoke(surviving.Id);
                }
                else SelectLaneDirection(selected);
            }
        }
        finally
        {
            tabs.ResumeLayout(performLayout: true);
            if (selectedPage == lanePage && (fiveLegTemplate is null ? laneEditor : fiveLaneEditor) is { } editor)
                editor.AutoScrollPosition = new Point(-offset.X, -offset.Y);
            if (tabHandle != IntPtr.Zero && tabs.IsHandleCreated && tabs.Handle == tabHandle)
            {
                SendTabMessage(tabHandle, setRedraw, (IntPtr)1, IntPtr.Zero);
                tabs.Invalidate(invalidateChildren: true);
            }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendTabMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    private void SetTopologyViews(bool multiLeg)
    {
        foreach (var (cardinal, multi) in new[]
        {
            (cardinalLaneView, fiveLaneView), (cardinalPhaseView, fivePhaseView), (cardinalTrafficView, fiveTrafficView),
        })
        {
            cardinal.Visible = !multiLeg;
            multi.Visible = multiLeg;
        }
    }

    private void ApplyInput(SignalInput input, string? file, TabPage selectedPage)
    {
        loading = true;
        loadingFile = true;
        crossingBaseline = null;
        try
        {
            fiveLegTemplate = input.FiveLegGeometry is null ? null : input;
            optimizeDelay.Enabled = fiveLegTemplate is null;
            unassignedQueues = input.Approaches.Where(a => a.UnassignedInitialQueue.HasValue)
                .ToDictionary(a => a.Direction, a => a.UnassignedInitialQueue!.Value);
            rightGeometries = input.Approaches.Where(a => a.RightTiming?.Geometry is not null)
                .ToDictionary(a => a.Direction, a => a.RightTiming!.Geometry!);
            queueImportNote.Text = QueueImportMessage(input);
            queueImportNote.Visible = queueImportNote.Text.Length > 0;
            LoadBasic(input);
            if (fiveLegTemplate is not null)
            {
                ShowFiveLegInput(input);
                SetTopologyViews(multiLeg: true);
                LoadSpecials(input);
                if (input.AutomaticPedestrianGreen)
                {
                    loadingFile = false;
                    RefreshFiveLegViews();
                }
                path = file;
                dirty = false;
                ClearResult();
                tabs.SelectedTab = selectedPage;
                SetStatus("접근로별 단독현시의 차로·교통량·신호시간을 입력하세요.");
                return;
            }
            SetTopologyViews(multiLeg: false);
            legacyBusApproaches = input.Approaches.Where(a => a.LegacyRightBusLane).Select(a => a.Direction).ToHashSet();
            emptyLegs.Clear();
            emptyLegs.UnionWith(input.Approaches.Where(a => a.Lanes.Count == 0).Select(a => a.Direction));
            lanes.Rows.Clear();
            phases.Rows.Clear();
            foreach (var direction in Directions)
            {
                var approach = input.Approaches.SingleOrDefault(a => a.Direction == direction) ?? new SignalApproach { Direction = direction, AutomaticOpposingLanes = true };
                foreach (var lane in approach.Lanes) AddLane(direction, lane);
                var row = traffic.Rows[(int)direction];
                object?[] values = [approach.Name, approach.Left.Cars, approach.Left.Heavy, approach.Through.Cars, approach.Through.Heavy,
                    approach.Phf.ToString("0.00###############"), F(approach.Grade), F(approach.LeftRadius),
                    approach.AutomaticOpposingLanes ? "" : approach.OpposingLanes, approach.UpstreamSaturation is double v ? F(v) : "",
                    approach.GreenArrival is double arrival ? F(arrival) : ""];
                for (var i = 0; i < values.Length; i++) row.Cells[i + 1].Value = values[i];
                row.Cells[LeftModeColumn].Value = approach.CombinedLeft ? CombinedLeft : approach.PermissiveLeft ? PermissiveLeft : ProtectedLeft;
                row.Cells[LeftBusColumn].Value = approach.Left.Buses;
                row.Cells[ThroughBusColumn].Value = approach.Through.Buses;
                uTurnTraffic[1, (int)direction].Value = approach.UTurn.Cars;
                uTurnTraffic[2, (int)direction].Value = approach.UTurn.Heavy;
                uTurnTraffic[UTurnBusColumn, (int)direction].Value = approach.UTurn.Buses;
                var uTurnMode = (DataGridViewComboBoxCell)uTurnTraffic[UTurnModeColumn, (int)direction];
                if (approach.UTurnTiming is { IncludesProtectedLeft: false } && !uTurnMode.Items.Contains(UTurnPedestrianGreen))
                    uTurnMode.Items.Insert(1, UTurnPedestrianGreen);
                if (approach.DedicatedUTurnSignal && !uTurnMode.Items.Contains(UTurnDedicated)) uTurnMode.Items.Add(UTurnDedicated);
                uTurnMode.Value = approach.DedicatedUTurnSignal ? UTurnDedicated : approach.UTurnTiming switch
                    { null => UTurnLeftGreen, { IncludesProtectedLeft: true } => UTurnBothGreens, _ => UTurnPedestrianGreen };
                uTurnTraffic[4, (int)direction].Value = approach.UTurnTiming is { } uTurnTiming ? F(uTurnTiming.PedestrianGreenStart) : "";
                uTurnTraffic[5, (int)direction].Value = approach.UTurnTiming is { } uTurnPlan ? F(uTurnPlan.PedestrianGreenDuration) : "";
                uTurnTraffic[UTurnZoneColumn, (int)direction].Value = approach.UTurnTiming is { } zone ? F(zone.ZoneMetres) : "";
                uTurnTraffic[UTurnAuxColumn, (int)direction].Value = approach.UTurnTiming is { AuxiliaryMetres: > 0 } aux ? F(aux.AuxiliaryMetres) : "";
                var rightRow = rightTraffic.Rows[(int)direction];
                rightRow.Cells[1].Value = approach.Right.Cars;
                rightRow.Cells[2].Value = approach.Right.Heavy;
                rightRow.Cells[RightBusColumn].Value = approach.Right.Buses;
                rightRow.Cells[3].Value = approach.RightTiming is { PedestrianGreenDuration: > 0 } timing ? F(timing.PedestrianGreenStart) : "";
                rightRow.Cells[4].Value = approach.RightTiming is { PedestrianGreenDuration: > 0 } plan ? F(plan.PedestrianGreenDuration) : "";
                LoadSurveyedCrosswalk(rightRow, approach.SurveyedCrosswalkTiming, approach.PedestrianPhasesUnassigned);
                var auxiliary = approach.RightTiming?.Geometry?.AuxiliaryMetres ?? approach.RightTiming?.StorageMetres ?? 0;
                var island = approach.RightTiming?.Geometry?.IslandMetres ?? 0;
                rightRow.Cells[5].Value = auxiliary != 0 ? F(auxiliary) : "";
                rightRow.Cells[RightAuxiliaryQueueColumn].Value = approach.RightTiming?.Geometry is { AuxiliaryInitialQueue: > 0 } bay
                    ? F(bay.AuxiliaryInitialQueue) : "";
                rightRow.Cells[RightAuxiliaryWidthColumn].Value = approach.RightTiming?.Geometry?.AuxiliaryLaneWidth is double bayWidth
                    ? F(bayWidth) : "";
                rightRow.Cells[RightIslandColumn].Value = island != 0 ? F(island) : "";
                // Files without drawing data: a leg with an island wait space is drawn channelised.
                rightRow.Cells[RightChannelizedColumn].Value = approach.Drawing?.Channelized ?? island > 0 ? Channelized : NotChannelized;
                rightRow.Cells[ExitAccelerationColumn].Value = approach.Drawing is { AccelerationMetres: > 0 } drawn ? F(drawn.AccelerationMetres) : "";
                rightRow.Cells[DecelerationDrawingColumn].Value = approach.Drawing is { DecelerationMetres: > 0 } slowed ? F(slowed.DecelerationMetres) : "";
                rightRow.Cells[CrosswalkColumn].Tag = approach.CrosswalkSignalized;
                rightRow.Cells[CrosswalkColumn].Value = approach.CrosswalkMetres > 0 ? F(approach.CrosswalkMetres) : "";
                rightRow.Cells[RightModeColumn].Value = approach.DedicatedRightSignal ? DedicatedRight :
                    approach.ProhibitRightOnRed ? NoRedRight :
                    approach.RightTiming?.NoPedestrianConflict == true ? RedRightWithoutCrosswalk : RedRight;
                rightRow.Cells[KhcsRightGreenColumn].Value = approach.KhcsRightSignalGreen is double green ? F(green) : "";
            }
            foreach (var stage in input.Stages) AddStage(stage);
            RefreshViews();
            LoadSpecials(input);
            if (input.AutomaticPedestrianGreen)
            {
                loadingFile = false;
                RefreshViews();
            }
            path = file;
            dirty = false;
            ClearResult();
            tabs.SelectedTab = selectedPage;
            var opened = file is null ? "편람 예제 발췌 또는 교차로 조건을 입력하세요." : $"{Path.GetFileName(file)} 열기 완료 · 입력값을 확인하세요.";
            if (CalculationLimit(input) is { } limit)
                opened += " · " + limit;
            SetStatus(opened);
        }
        finally { loading = false; loadingFile = false; }
    }

    private void ClearResult()
    {
        if (csv is null && resultPrompt.Visible) return;
        csv = null;
        AnalysisPresentation.Set(this, null, null);
        export.Enabled = false;
        sheetExport.Enabled = false;
        EmptyResults();
        resultView.Hide();
        resultPrompt.Show();
    }
    private void EmptyResults()
    {
        while (resultLayout.Controls.Count > 0) resultLayout.Controls[0].Dispose();
    }

    private void Run() => Guard(() =>
    {
        var input = ReadInput();
        if (input.FiveLegGeometry is null && input.Approaches.FirstOrDefault(approach =>
                !approach.Right.IsEmpty() && !approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Right))) is { } missingRightLane)
            throw new InvalidDataException($"{SignalDrawingMap.DirectionLabel(missingRightLane.Direction)} 접근로에 우회전 교통량을 입력했습니다. 접근로·차로에서 우회전 차로(우 또는 직·우)를 지정하세요.");
        CheckPhaseTimes(ranges: true);
        ShowResult(input, SignalAnalysis.Calculate(input));
    });

    private void ShowResult(SignalInput input, SignalResult result)
    {
        resultPrompt.Hide();
        resultView.Show();
        EmptyResults();
        csv = [[input.Name]];
        (string Label, string Value)[] metrics = [
            ("교통량 (대/시)", Volume(result.Volume)), ("평균접근지체 (초/대)", Display(result.Delay)),
            ("서비스수준", result.Los ?? "—"), ("신호 주기 (초)", Display(result.Cycle))];
        resultLayout.Controls.Add(new KeyFigures(metrics.Take(3).ToArray()));
        AnalysisPresentation.Set(this, result.Los, "2026 도로용량편람", metrics);
        {
            const string mode = "2026 도로용량편람";
            csv.Add(["산정 기준", mode]);
            resultLayout.Controls.Add(Note(mode));
            if (result.LeftRightLanes.Count > 0)
            {
                var extended = $"편람 확장 적용 · {string.Join("·", result.LeftRightLanes.Select(SignalDrawingMap.DirectionLabel))} 좌·우 공용차로는 편람에 산정 절차가 없어 좌·직·우 공용차로 계산식에 직진 0대를 적용했습니다.";
                csv.Add(["편람 확장 적용", extended]);
                resultLayout.Controls.Add(Note(extended));
            }
            // Entered phases shorter than a crosswalk needs (user decision 2026-12-01): analysed as entered, reported here.
            if (PedestrianShortfallText(input) is { } shortfall)
            {
                csv.Add(["보행시간 부족", shortfall]);
                resultLayout.Controls.Add(Note(shortfall));
            }
        }
        // 교차로 요약 (user request 2026-11-30): volume, delay and LOS on one line, the adjusted volume small under
        // the volume, and the phases with their times and the cycle on the next line. Numbers open their steps.
        explainedInput = input;
        explainedResult = result;
        AddResult("교차로 요약", ["교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준"],
            [[$"{Volume(result.Volume)}\n보정 {Volume(result.Approaches.Sum(a => a.Demand))} pcph", Display(result.Delay), result.Los ?? "—"]],
            (_, column) => CalculationDialog.Show(this, IntersectionExplanation(result, column)));
        // With the phase pictogram of each phase above its times (user request 2026-12-01).
        var phaseTable = AddResult("신호 현시와 주기", ["신호 현시", .. input.Stages.Select((_, i) => $"{i + 1}현시 (초)"), "주기 (초)"],
            [[string.Join("\n", PhaseCardStrip.TimeNames.Take(3)), .. input.Stages.Select(s => $"{F(s.Green)}\n{F(s.Yellow)}\n{F(s.AllRed)}"), Display(result.Cycle)]],
            (_, column) => CalculationDialog.Show(this, IntersectionExplanation(result, "신호 주기")));
        if (phaseTable is not null) PaintResultPhaseTimes(phaseTable, input.Stages.Count);
        AddResult("접근로별 결과", ["접근로", "교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준", "승용차환산 용량 (pcph)"],
            result.Approaches.Select(a => new[] { ApproachName(a), $"{Volume(a.Volume)}\n보정 {Volume(a.Demand)} pcph", Display(a.Delay), a.Los ?? "—", Display(a.Capacity) }).ToArray(),
            (row, column) => CalculationDialog.Show(this, ApproachExplanation(result.Approaches[row], column)));
        if (SignalAnalysis.HasSplitProtectedGreen(input))
            resultLayout.Controls.Add(Note("분리 보호녹색은 구간마다 출발손실과 진입연장을 적용하고 각 적색의 대기를 반영합니다. KHCS 베타와 용량·지체가 다를 수 있습니다."));
        if (SignalAnalysis.UsesUnequalSharedLaneGreens(input))
            resultLayout.Controls.Add(Note("좌·직 공용차로의 녹색이 다르면 KHCS 방식으로 좌회전·직진 교통량을 배분하고 각 이동의 녹색시간을 적용합니다. 표 8-37의 동시현시 조건을 확장한 계산입니다."));
        if (SignalAnalysis.UsesRightDelayBySignal(input))
            resultLayout.Controls.Add(Note("보행녹색으로 차단되지 않는 우회전 전용차로는 녹색·적색 이동류별로 지체를 산정합니다. 무신호 횡단보도의 보행자 양보 대기는 별도로 반영하지 않습니다."));
        if (SignalAnalysis.HasSplitSharedArrival(input))
            resultLayout.Controls.Add(Note("분리된 공통 녹색에서 좌회전과 직진에 같은 도착률을 적용하고, 표시 녹색과 그 밖의 시간에 각각 일정한 간격으로 도착하는 것으로 계산합니다."));
        else if (SignalAnalysis.HasSplitThroughArrival(input))
            resultLayout.Controls.Add(Note("직진 도착률은 표시 녹색과 그 밖의 시간에 각각 일정한 도착 간격을 적용합니다."));
        const SignalTurn leftThrough = SignalTurn.Left | SignalTurn.Through;
        const SignalTurn throughRight = SignalTurn.Through | SignalTurn.Right;
        if (input.Approaches.Any(approach =>
            approach.Lanes.Count(lane => lane.Turns == leftThrough) > 1 &&
            approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or leftThrough or SignalTurn.Right or throughRight) &&
            result.Approaches.Any(output => output.Direction == approach.Direction && output.LaneAllocation is not null)))
            resultLayout.Controls.Add(Note("복수 좌·직 공용차로의 평형 해가 여러 개이면 차로마다 좌회전 환산부하의 비율을 같게 배분합니다."));
        if (input.FiveLegGeometry is { } geometry && result.ImportedMovementResults is { } movements)
        {
            if (geometry.HasRecordedDemand(input.Approaches)) resultLayout.Controls.Add(Note(
                geometry.IncludeCommonRecordedBranches && !geometry.HasExplicitProtectedPlan
                    ? "기종점의 직진 분기 중 주 직진과 같은 녹색·차로를 사용하는 수요를 계산에 포함합니다. 다른 시간이나 차로를 쓰는 분기는 분기별 분석에서 지정하세요."
                    : BranchDemandNote));
            if (geometry.Phases.Any(phase => phase.BranchOnly != SignalThroughRoutes.None &&
                input.Approaches.Single(approach => approach.Direction == geometry.Legs.Single(leg => leg.Id == phase.From).Direction)
                    .BranchDemand is null))
                resultLayout.Controls.Add(Note("분기 전용 현시를 편람 기준 용량에 반영하려면 해당 접근로에서 분기별 분석과 분기 수요를 지정하세요."));
            var upstreamValues = input.Approaches.Where(approach => approach.UpstreamSaturation.HasValue &&
                result.Approaches.Any(row => row.Direction == approach.Direction)).Select(approach =>
            {
                var name = ApproachName(result.Approaches.Single(row => row.Direction == approach.Direction));
                var entered = approach.UpstreamSaturation!.Value;
                return new[] { name, F(entered), F(Math.Min(1, entered)) };
            }).ToArray();
            if (upstreamValues.Length > 0)
                AddResult("상류 포화도 직접 입력", ["접근로", "입력값", "증분지체 산정 적용값"], upstreamValues);
            if (geometry.Phases.Zip(input.Stages).Any(pair =>
                (pair.Second.ThroughLeftWindow is not null || pair.Second.ThroughRightWindow is not null ||
                    pair.Second.AdditionalThroughLeftWindows is { Count: > 0 } || pair.Second.AdditionalThroughRightWindows is { Count: > 0 }) &&
                geometry.Branches.Any(mark => mark.From == pair.First.From) &&
                input.Approaches.Single(approach => approach.Direction == geometry.Legs.Single(leg => leg.Id == pair.First.From).Direction)
                    .BranchDemand is null))
                resultLayout.Controls.Add(Note("직진 통합 계산에서 분기 차로 표시와 별도 녹색을 함께 썼습니다. 분기별 분석과 분기 수요를 지정하면 편람 기준으로 나누어 계산합니다."));
            if (input.Approaches.Any(a => a.Lanes.Any(lane => lane.Turns == SignalTurn.Right && lane.Queue > 0)))
                resultLayout.Controls.Add(Note("우회전 초기대기 지체에는 편람 표 8-45를 적용했습니다."));
            if (result.Approaches.SelectMany(a => a.Groups).Any(g => g.ThroughRoutes is not
                (SignalThroughRoutes.None or SignalThroughRoutes.Main or SignalThroughRoutes.Left or SignalThroughRoutes.Right)))
                resultLayout.Controls.Add(Note("공용차로의 이동류별 용량은 보정교통량 비율로 배분합니다. 공용차로 수요가 0이면 균등하게 표시합니다."));
            var names = geometry.Legs.Where(leg => leg.HasEntry).ToDictionary(leg => leg.Id,
                leg => ApproachName(result.Approaches.Single(a => a.Direction == leg.Direction)));
            AddResult("이동류별 결과", ["접근로", "이동류", "보정교통량 (pcph)", "용량 (pcph)", "평균접근지체 (초/대)"],
                movements.Select(move => new[] { names[move.ApproachId], move.Code switch
                {
                    "LTOG" => "보호 좌회전", "THOG" => "직진", "THLOG" => "좌측 분기 직진", "THROG" => "우측 분기 직진",
                    "RTOG" => "녹색 우회전", _ => "적색 우회전",
                }, Volume(move.Demand), Display(move.Capacity), Display(move.Delay) }).ToArray());
        }
        static string LaneNames(SignalApproachResult approach, SignalLaneGroup group) =>
            string.Join(", ", group.Lanes.Select(lane => approach.LaneAllocation?.Any(a => a.Lane == lane && a.Auxiliary) == true
                ? "우회전 부가차로" : lane.ToString()));
        static string LaneDirection(SignalApproachResult approach, SignalLaneGroup group)
        {
            if (group.ThroughRoutes != SignalThroughRoutes.None)
                return string.Join("·", new[] { (SignalThroughRoutes.Main, "직진"), (SignalThroughRoutes.Left, "직진(좌)"),
                    (SignalThroughRoutes.Right, "직진(우)") }.Where(item => group.ThroughRoutes.HasFlag(item.Item1)).Select(item => item.Item2));
            if (group.Turns == SignalTurn.Left && approach.PermissiveLeft is { } left)
                return left.Combined is null ? "좌(비보호)" : "좌(겸용)";
            return SignalAnalysis.TurnName(group.Turns);
        }
        AddResult("차로군별 결과", ["접근로", "차로·방향", "교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준", "용량 (pcph)",
            "포화도", "균일지체", "증분지체", "대기행렬지체"],
            result.Approaches.SelectMany(a => a.Groups.Select(g => new[] { ApproachName(a),
                $"{LaneNames(a, g)} · {LaneDirection(a, g)}", $"{Volume(g.Volume)}\n보정 {Volume(g.Demand)} pcph", Display(g.Delay), g.Los ?? "—",
                Display(g.Capacity), double.IsPositiveInfinity(g.Saturation) ? "—" : g.Saturation.ToString("0.00"), Display(g.UniformDelay), Display(g.IncrementalDelay), Display(g.QueueDelay) })).ToArray(),
            (row, column) =>
            {
                var (approach, group) = result.Approaches.SelectMany(a => a.Groups.Select(g => (a, g))).ElementAt(row);
                CalculationDialog.Show(this, GroupExplanation(approach, group, column));
            });
        var allocations = result.Approaches.SelectMany(a => (a.LaneAllocation ?? []).Select(lane => new[]
        {
            ApproachName(a), lane.Auxiliary ? "우회전 부가차로" : $"{lane.Lane}차로", SignalAnalysis.TurnName(lane.Turns),
            Volume(lane.Left), Volume(lane.Through), Volume(lane.Right), Volume(lane.SharedGreenRight),
        })).ToArray();
        if (allocations.Length > 0)
            AddResult("차로별 수요 배분", ["접근로", "차로", "분석상 이용 방향",
                "좌회전 (pcph)", "직진 (pcph)", "우회전 합계 (pcph)", "공용 녹색 우회전 (pcph)"], allocations);
        var directions = result.Approaches.SelectMany(a => (a.Directions ?? []).Select(d => new[]
        {
            ApproachName(a), d.Turn switch { SignalTurn.Left => "좌회전", SignalTurn.Through => "직진", SignalTurn.UTurn => "유턴", _ => "우회전" },
            Volume(d.Demand), Display(d.Delay), d.Delay is double delay ? SignalAnalysis.Los(delay) : "—", Display(d.Capacity),
        })).ToArray();
        if (directions.Length > 0)
            AddResult("접근로 방향별 결과", ["접근로", "이동 방향", "보정교통량 (pcph)",
                "평균접근지체 (초/대)", "서비스수준", "용량 (pcph)"], directions);
        var permitted = result.Approaches.Where(a => a.PermissiveLeft is not null).Select(a =>
        {
            var p = a.PermissiveLeft!;
            return new[] { ApproachName(a), Volume(p.OpposingDemand), p.OpposingLanes.ToString(), Display(p.CriticalGap),
                double.IsPositiveInfinity(p.QueueClearance) ? "미해소" : Display(p.QueueClearance), Display(p.EffectiveGreen), Display(p.Capacity) };
        }).ToArray();
        if (permitted.Length > 0)
            AddResult("비보호 좌회전 결과", ["접근로", "대향 직진 (pcph)", "대향 직진 차로 수", "임계간격 (초)",
                "대향 대기행렬 해소 (초)", "유효녹색 (초)", "좌회전 용량 (pcph)"], permitted);
        var combined = result.Approaches.Where(a => a.PermissiveLeft?.Combined is not null).SelectMany(a =>
        {
            var left = a.PermissiveLeft!.Combined!;
            var movements = left.ProtectedLeads ? new[] { left.Protected, left.Permissive } : [left.Permissive, left.Protected];
            return movements.Select(m => new[]
            {
                ApproachName(a), m.Name, Volume(m.Demand), Display(m.AnalysisCycle), Display(m.EffectiveGreen),
                Display(m.Capacity), m.Demand > 0 || m.ControlDelay.HasValue ? Display(m.UniformDelay) : "—",
                m.ControlDelay is double delay ? Display(delay) : "—", left.ProtectedLeads ? "보호 선행" : "보호 후행",
            });
        }).ToArray();
        if (combined.Length > 0)
            AddResult("보호·비보호 좌회전 이동류", ["접근로", "이동류", "보정교통량 (pcph)", "분석주기 (초)",
                "유효녹색 (초)", "용량 (pcph)", "균일지체 (초/대)", "제어지체 (초/대)", "현시 순서"], combined);
        var uTurnResults = result.Approaches.SelectMany(a =>
        {
            var source = input.Approaches.Single(p => p.Direction == a.Direction);
            return a.Groups.Where(g => g.SharedUTurn is not null || g.Turns == (SignalTurn.UTurn | SignalTurn.Left)).SelectMany(g =>
                new[] { (Name: "유턴", Volume: source.UTurn), (Name: "좌회전", Volume: source.Left) }.Select(m =>
                {
                    var direction = m.Name == "유턴" ? g.SharedUTurn?.UTurn : g.SharedUTurn?.Left;
                    var demand = direction?.Demand ?? m.Volume.Equivalent(source.Phf);
                    var green = direction?.Turn == SignalTurn.UTurn ? null : (double?)g.Green;
                    return new[] { ApproachName(a), m.Name, Volume(m.Volume.Total), Volume(demand), Display(green),
                        g.Demand > 0 ? Display(direction?.Capacity ?? g.Capacity * demand / g.Demand) : "—",
                        Display(direction?.Delay ?? (demand > 0 ? g.Delay : null)) };
                }));
        }).ToArray();
        if (uTurnResults.Length > 0)
            AddResult("유·좌 공용차로 이동류", ["접근로", "이동류", "교통량 (대/시)", "보정교통량 (pcph)",
                "유효녹색 (초)", "배정 용량 (pcph)", "평균접근지체 (초/대)"], uTurnResults);
        var exclusiveUTurns = result.Approaches.SelectMany(a => a.Groups.Where(g => g.Turns == SignalTurn.UTurn)
            .Select(g => new[] { ApproachName(a), Volume(g.Volume), g.Demand > 0 ? Display(g.Delay) : "—", g.Los ?? "—",
                Volume(g.Demand), Display(g.Green), Display(g.Capacity) })).ToArray();
        if (exclusiveUTurns.Length > 0)
            AddResult("유턴 전용차로 결과", ["접근로", "교통량 (대/시)", "평균접근지체 (초/대)", "서비스수준",
                "보정교통량 (pcph)", "유효녹색 (초)", "용량 (pcph)"], exclusiveUTurns);
        var uTurnWindows = result.Approaches.SelectMany(a => a.Groups.SelectMany(g => g.UTurnMovements ?? [])
            .Concat(a.UngroupedUTurnMovements ?? []).Select(m => (Approach: ApproachName(a), Movement: m))).ToArray();
        if (uTurnWindows.Length > 0)
        {
            var showControlDelay = uTurnWindows.Any(row => row.Movement.ControlDelay.HasValue);
            string[] columns = ["접근로", "허용 신호", "보정교통량 (pcph)", "유효녹색 (초)",
                "적용 분석주기 (초)", "용량 (pcph)", "균일지체 (초/대)"];
            AddResult("유턴 허용 신호별 결과", showControlDelay ? [.. columns, "제어지체 (초/대)"] : columns,
                uTurnWindows.Select(row =>
                {
                    var movement = row.Movement;
                    string[] values = [row.Approach, movement.Name, Volume(movement.Demand), Display(movement.EffectiveGreen),
                        Display(movement.AnalysisCycle), Display(movement.Capacity),
                        movement.Demand > 0 ? Display(movement.UniformDelay) : "—"];
                    return showControlDelay ? [.. values, movement.ControlDelay is double delay ? Display(delay) : "—"] : values;
                }).ToArray());
        }
        var uTurnLimits = result.Approaches.SelectMany(a => a.Groups.Where(g => g.SharedUTurn is not null)
            .Select(g => new[] { ApproachName(a), Display(g.SharedUTurn!.LeftStorage), g.SharedUTurn.LimitingFactor })).ToArray();
        if (uTurnLimits.Length > 0)
            AddResult("유·좌 공용차로 보행녹색 제약", ["접근로", "유턴을 막지 않는 좌회전 대기공간 (승용차)", "유턴 수요 제한 요인"], uTurnLimits);
        var arrivalRates = input.Approaches.Where(a => a.GreenArrival.HasValue).ToDictionary(a => a.Direction, a => a.GreenArrival!.Value);
        if (arrivalRates.Count > 0)
        {
            var progressionRows = result.Approaches.Where(a => arrivalRates.ContainsKey(a.Direction)).SelectMany(a =>
            {
                string[] Row(string direction, double? factor) =>
                    [ApproachName(a), direction, F(arrivalRates[a.Direction]), factor?.ToString("0.000") ?? "—"];
                if (a.Directions?.Any(direction => direction.ProgressionFactor.HasValue) == true)
                    return a.Directions.Select(direction => Row(SignalAnalysis.TurnName(direction.Turn), direction.ProgressionFactor));
                return a.Groups.Where(g => g.Turns != SignalTurn.UTurn &&
                    (g.RightTurn is null or { Dedicated: true } || g.Turns.HasFlag(SignalTurn.Through))).Select(g =>
                    Row($"{LaneNames(a, g)} · {LaneDirection(a, g)}", g.Demand > 0 ? g.ProgressionFactor : null));
            }).ToArray();
            AddResult("녹색신호 도착률과 연동 보정", ["접근로", "차로·방향", "직진 녹색신호 도착률", "연동보정계수"], progressionRows);
        }
        foreach (var (title, shared, dedicated) in new[]
        {
            ("우회전 전용신호 결과", false, true),
            ("우회전 전용차로 세부 결과", false, false),
            ("직·우 공용차로 이동류 결과", true, false),
        })
        {
            var rightGroups = result.Approaches.SelectMany(approach => approach.Groups
                .Where(group => group.RightTurn?.Dedicated == dedicated && group.Turns.HasFlag(SignalTurn.Through) == shared)
                .Select(group => (Approach: approach, Right: group.RightTurn!))).ToArray();
                        var rightMovements = rightGroups.SelectMany(group => group.Right.Movements
                .Select(m => new[] { ApproachName(group.Approach), m.Name, Display(m.EffectiveGreen),
                    Volume(m.Demand), Display(m.Capacity), m.Demand > 0 ? Display(m.UniformDelay) : "—",
                    m.Demand > 0 ? Display(m.AccessDelay) : "—", group.Right.ConditionLabel })).ToArray();
            if (rightMovements.Length > 0)
            {
                AddResult(title,
                    ["접근로", "이동류", "유효 진입시간 (초)", "보정교통량 (pcph)", "용량 (pcph)", "균일지체 (초/대)",
                        "접근지체 (초/대)", "산정 조건"], rightMovements);
                if (dedicated)
                    resultLayout.Controls.Add(Note("편람 식 8-5에 따라 우회전 적색 대기를 반영합니다. KHCS 베타와 지체가 다를 수 있습니다."));
                else if (shared)
                    resultLayout.Controls.Add(Note("직·우 공용차로의 적색 우회전 용량은 편람 표 8-47·8-51·8-55~8-59에 따라 앞선 직진차량에 막히기 전 적색에 통과하는 교통량을 적용합니다. KHCS 베타에 표시되는 적색 우회전 용량과 다를 수 있습니다."));
            }
        }
        var directionRows = result.Approaches.Where(a => a.Directions is null).SelectMany(a => a.Groups.Where(g => g.SharedDelay is not null).SelectMany(g =>
            new[] { (Turn: SignalTurn.Through, Label: "직진", Delay: g.SharedDelay!.Through),
                (Turn: SignalTurn.Right, Label: "우회전", Delay: g.SharedDelay!.Right) }.Select(d =>
            {
                var flows = g.RightTurn!.Movements.Where(m => m.Turn == d.Turn).ToArray();
                return new[] { ApproachName(a), d.Label, Volume(flows.Sum(m => m.Demand)), Display(flows.Sum(m => m.Capacity)),
                    Display(d.Delay), d.Delay is double delay ? SignalAnalysis.Los(delay) : "—" };
            }))).ToArray();
        if (directionRows.Length > 0)
            AddResult("직·우 공용차로 방향별 접근지체", ["접근로", "이동 방향", "보정교통량 (pcph)", "용량 (pcph)", "평균접근지체 (초/대)", "서비스수준"], directionRows);
        export.Enabled = true;
        sheetExport.Enabled = true;
        tabs.SelectedTab = resultPage;
        SetStatus("분석 완료 · 신호교차로 운영분석");
    }

    internal static string ApproachLabel(SignalApproachResult approach) => ApproachName(approach);
    internal static IReadOnlyList<SignalDirection> ApproachOrder => TabOrder;

    private void PaintResultPhaseTimes(DataGridView table, int phaseCount)
    {
        var manyLegs = fiveLegTemplate is not null;
        var rows = (manyLegs ? fivePhases : phases).Rows.Cast<DataGridViewRow>().ToArray();
        var pictogram = DesktopTheme.Px(table, 64);
        var pad = DesktopTheme.Px(table, 5);
        var lineHeight = Math.Max(DesktopTheme.Px(table, 20), table.Font.Height + pad);
        table.Rows[0].Height = pictogram + 3 * lineHeight + 2 * pad;
        table.CellPainting += (_, e) =>
        {
            if (e.RowIndex != 0 || e.ColumnIndex < 0 || e.ColumnIndex > phaseCount || e.Graphics is not { } g) return;
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
            var bounds = e.CellBounds;
            if (e.ColumnIndex > 0 && e.ColumnIndex <= rows.Length && bounds.Width > 2 * pad &&
                rows[e.ColumnIndex - 1].DataGridView is not null)
            {
                var side = Math.Min(pictogram, bounds.Width - 2 * pad);
                var diagram = new RectangleF(bounds.X + (bounds.Width - side) / 2f, bounds.Y + (pictogram - side) / 2f + pad, side, side);
                if (manyLegs) DrawFivePhaseArrows(g, diagram, rows[e.ColumnIndex - 1]);
                else DrawPhaseArrows(g, diagram, rows[e.ColumnIndex - 1]);
            }
            var font = e.CellStyle?.Font ?? table.Font;
            var ink = !DesktopTheme.CustomColors && e.State.HasFlag(DataGridViewElementStates.Selected)
                ? SystemColors.HighlightText : DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
            var lines = (e.FormattedValue?.ToString() ?? "").Split('\n');
            for (var i = 0; i < Math.Min(3, lines.Length); i++)
            {
                var line = new Rectangle(bounds.X, bounds.Y + pictogram + pad + i * lineHeight, bounds.Width, lineHeight);
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
                if (e.ColumnIndex == 0)
                {
                    var dot = DesktopTheme.Px(table, 8);
                    using var brush = new SolidBrush(DesktopTheme.CustomColors ? PhaseCardStrip.TimeColors[i] : ink);
                    g.FillEllipse(brush, line.X + pad, line.Y + (line.Height - dot) / 2, dot, dot);
                    line.X += 2 * pad + dot;
                    line.Width -= 3 * pad + dot;
                    flags |= TextFormatFlags.Left | TextFormatFlags.EndEllipsis;
                }
                else flags |= TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(g, lines[i], font, line, ink, flags);
            }
            e.Handled = true;
        };
        void Fit() => table.Height = table.ColumnHeadersHeight + table.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 3;
        Fit();
        table.ColumnHeadersHeightChanged += (_, _) => Fit();
    }

    private static string ApproachName(SignalApproachResult approach) => string.IsNullOrEmpty(approach.Name)
        ? SignalDrawingMap.DirectionLabel(approach.Direction) : approach.Name;

    private DataGridView? AddResult(string title, string[] headers, string[][] rows, Action<int, string>? explain = null)
    {
        csv!.Add([title]);
        csv.Add(headers);
        csv.AddRange(rows.Select(row => row.Select(cell => cell.Replace('\n', ' ')).ToArray()));
        var table = ResultTable(title, headers, rows);
        if (explain is not null && table.Controls.OfType<DataGridView>().FirstOrDefault() is { } grid)
        {
            grid.Cursor = Cursors.Hand;
            grid.CellClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0) explain(e.RowIndex, grid.Columns[e.ColumnIndex].HeaderText);
            };
            grid.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Enter || grid.CurrentCell is not { } cell) return;
                explain(cell.RowIndex, grid.Columns[cell.ColumnIndex].HeaderText);
                e.Handled = true;
            };
            new ToolTip().SetToolTip(grid, "숫자를 누르면 계산 과정을 봅니다");
        }
        resultLayout.Controls.Add(table);
        return table.Controls.OfType<DataGridView>().FirstOrDefault();
    }

    internal static string? PedestrianShortfallText(SignalInput input)
    {
        var shortfalls = SignalCrosswalk.Shortfalls(input);
        if (shortfalls.Count == 0) return null;
        var name = new Func<SignalDirection, string>(direction =>
            input.Approaches.FirstOrDefault(a => a.Direction == direction)?.Name is { Length: > 0 } named ? named : SignalDrawingMap.DirectionLabel(direction));
        return "보행시간 부족 · " + string.Join(", ", shortfalls.Select(item =>
            $"{name(item.Direction)} 횡단보도 필요 {item.Required:0}초 / 확보 {item.Available:0.#}초")) +
            " (입력한 현시로 분석했습니다. 7초 + 횡단보도 길이 / 보행속도 기준)";
    }

    private void Optimize() => Guard(() =>
    {
        var input = ReadInput();
        if (input.FiveLegGeometry is not null)
        {
            // The 5·6-leg cards have no per-phase minimum-green editor.
            input = input with
            {
                Stages = input.Stages.Select(stage => stage.MinimumGreen == 0 ? stage with { MinimumGreen = .1 } : stage).ToArray(),
            };
        }
        if (pedestrianMinimum.Checked)
        {
            // Crosswalk minimums as phase minimum greens (the optimiser keeps every phase at or above them, but not above
            // the entered green when that is already shorter).
            var minimums = SignalCrosswalk.PedestrianMinimumGreens(input);
            input = input with
            {
                Stages = input.Stages.Select((stage, i) => minimums[i] > stage.MinimumGreen ? stage with { MinimumGreen = Math.Min(stage.Green, minimums[i]) } : stage).ToArray(),
            };
        }
        var selectedPhase = (input.FiveLegGeometry is null ? phases : fivePhases).CurrentRow?.Index ?? 0;
        using var dialog = BuildTimingComparison(input, SignalAnalysis.Optimize(input), selectedPhase);
        DesktopTheme.Apply(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Tag is not SignalTimingResult timing) return;
        ApplySignalTiming(timing.Input, timing.Candidate);
    });

    private void ApplySignalTiming(SignalInput input, SignalResult result)
    {
        crossingBaseline = null;
        if (input.FiveLegGeometry is not null)
        {
            LoadInput(input, path);
            Changed();
            ShowResult(input, result);
            SetStatus("신호 현시 적용 완료 · 저장할 수 있습니다.");
            return;
        }
        loading = true;
        try
        {
            for (var i = 0; i < input.Stages.Count; i++)
                phases[1, i].Value = F(input.Stages[i].Green);
            foreach (var approach in input.Approaches.Where(approach => approach.DedicatedRightSignal))
                rightTraffic[KhcsRightGreenColumn, (int)approach.Direction].Value =
                    approach.KhcsRightSignalGreen is double green ? F(green) : "";
            foreach (var approach in input.Approaches.Where(approach => approach.RightTiming is { NoPedestrianConflict: false }))
            {
                var timing = approach.RightTiming!;
                rightTraffic[3, (int)approach.Direction].Value = F(timing.PedestrianGreenStart);
                rightTraffic[4, (int)approach.Direction].Value = F(timing.PedestrianGreenDuration);
            }
            foreach (var approach in input.Approaches.Where(approach => approach.SurveyedCrosswalkTiming is not null))
                LoadSurveyedCrosswalk(rightTraffic.Rows[(int)approach.Direction], approach.SurveyedCrosswalkTiming);
            foreach (var approach in input.Approaches.Where(approach => approach.UTurnTiming is not null))
            {
                var timing = approach.UTurnTiming!;
                uTurnTraffic[4, (int)approach.Direction].Value = F(timing.PedestrianGreenStart);
                uTurnTraffic[5, (int)approach.Direction].Value = F(timing.PedestrianGreenDuration);
            }
        }
        finally { loading = false; }
        Changed();
        ShowResult(input, result);
        SetStatus("신호 현시 적용 완료 · 저장할 수 있습니다.");
    }

    private Form BuildTimingComparison(SignalInput input, SignalTimingResult timing, int selectedPhase)
    {
        var dialog = new Form { Text = "신호 최적화 · 현시 비교", Icon = Program.AppIcon, ClientSize = new Size(870, 660),
            MinimumSize = new Size(740, 535), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.Percent, 100));
        content.RowStyles.Add(new(SizeType.AutoSize));
        var searchOptions = Stack();
        content.Controls.Add(ComparisonCard("최적화 조건", searchOptions));
        var cycleBar = Bar();
        var changeCycle = new ToggleSwitch { Name = "changeCycle", Text = "검토 주기 지정", AutoSize = true,
            Margin = new Padding(6, 8, 4, 4) };
        var requestedCycle = new NumericUpDown { Name = "requestedCycle", AccessibleName = "검토 주기 (초)", DecimalPlaces = 1,
            Increment = 1, Minimum = 0, Maximum = decimal.MaxValue, Value = (decimal)input.Cycle, Width = 82,
            TextAlign = HorizontalAlignment.Right, Enabled = false, Margin = new Padding(3, 5, 3, 3) };
        cycleBar.Controls.Add(changeCycle);
        cycleBar.Controls.Add(requestedCycle);
        cycleBar.Controls.Add(Note("초"));
        searchOptions.Controls.Add(cycleBar);
        var limitBar = Bar();
        var restrict = new ToggleSwitch { Name = "limitApproachDelay", Text = "접근로별 지체 증가 제한", AutoSize = true,
            Margin = new Padding(6, 8, 4, 4) };
        var maximum = new NumericUpDown { Name = "maxApproachDelayIncrease", AccessibleName = "공통 지체 증가 한도 (초/대)",
            DecimalPlaces = 1, Increment = 1, Minimum = 0, Maximum = decimal.MaxValue, Value = 5m, Width = 82,
            TextAlign = HorizontalAlignment.Right, Enabled = false, Margin = new Padding(3, 5, 3, 3) };
        limitBar.Controls.Add(restrict);
        limitBar.Controls.Add(Note("공통 한도"));
        limitBar.Controls.Add(maximum);
        limitBar.Controls.Add(Note("초/대"));
        searchOptions.Controls.Add(limitBar);
        var summary = ResultTable("교차로 비교", ["평균접근지체 (초/대)", "증감 (초/대)", "서비스수준", "신호 주기 (초)"],
            [["", "", "", ""]]);
        content.Controls.Add(summary);
        var summaryValues = summary.Controls.OfType<DataGridView>().Single().Rows[0];

        var comparison = new TabControl { Dock = DockStyle.Fill };
        var phaseComparison = new TabPage("현시별 비교");
        var approachComparison = new TabPage("접근로별 비교");
        comparison.TabPages.AddRange([phaseComparison, approachComparison]);
        content.Controls.Add(comparison);

        var approachDetail = ResultTable("접근로별 평균접근지체", ["접근로", "교통량 (대/시)", "현재 (초/대)", "최적화안 (초/대)",
            "증감 (초/대)", "서비스수준", "개별 한도 (초/대)"], timing.Original.Approaches.Select(before =>
                new[] { ApproachName(before), Volume(before.Volume), Display(before.Delay), "", "", "", "" }).ToArray());
        var approachGrid = approachDetail.Controls.OfType<DataGridView>().Single();
        approachGrid.ReadOnly = false;
        approachGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        foreach (DataGridViewColumn column in approachGrid.Columns) column.ReadOnly = true;
        var individualColumn = approachGrid.Columns[^1];
        individualColumn.Name = "approachDelayLimit";
        individualColumn.ReadOnly = false;
        individualColumn.Visible = false;
        individualColumn.ToolTipText = "공란이면 공통 한도가 적용됩니다. 0은 지체 증가를 허용하지 않는 한도입니다.";
        if (!SystemInformation.HighContrast) individualColumn.DefaultCellStyle.BackColor = Color.FromArgb(230, 244, 245);
        var individualNote = Note("개별 한도를 비워 두면 상단의 공통 한도를 적용합니다.");
        individualNote.Visible = false;
        var approachPane = Stack();
        approachPane.Controls.Add(individualNote);
        approachPane.Controls.Add(approachDetail);
        approachComparison.Controls.Add(new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), AutoScroll = true,
            Controls = { approachPane } });
        var editIndividuals = new LinkLabel { Name = "editApproachLimits", Text = "개별 한도 입력", AutoSize = true,
            Visible = false, Margin = new Padding(6, 9, 3, 3) };
        editIndividuals.LinkClicked += (_, _) =>
        {
            comparison.SelectedTab = approachComparison;
            approachGrid.CurrentCell = approachGrid[individualColumn.Index, 0];
            approachGrid.Focus();
        };
        limitBar.Controls.Add(editIndividuals);

        var phaseContent = Stack();
        var cards = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        var phaseCardsView = new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(dialog, 158), Controls = { cards } };
        phaseContent.Controls.Add(ComparisonCard("현시별 녹색시간", phaseCardsView));
        var candidateLabels = new List<Label>();
        var drawings = new List<Control>();
        for (var i = 0; i < input.Stages.Count; i++)
        {
            var index = i;
            var phase = input.FiveLegGeometry is null ? PhaseCard(index) : FivePhaseCard(index);
            var drawing = new Panel { Dock = DockStyle.Top, Height = 59, AccessibleName = $"{index + 1}현시 이동 그림" };
            drawing.Paint += (_, e) =>
            {
                var size = Math.Min(drawing.ClientSize.Width, drawing.ClientSize.Height);
                phase.Diagram?.Invoke(e.Graphics, new RectangleF((drawing.ClientSize.Width - size) / 2f, 0, size, size));
            };
            var original = TimingCaption($"기존 현시  {F(input.Stages[index].Green)}초");
            var candidate = TimingCaption("변경 현시");
            candidate.ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.WindowText;
            var card = new RoundedGroupBox
            {
                Text = phase.Title, Size = new Size(124, 138), Margin = new Padding(0, 0, 6, 2),
                BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            };
            card.Controls.AddRange([candidate, original, drawing]);
            cards.Controls.Add(card);
            drawings.Add(card);
            candidateLabels.Add(candidate);
        }

        var originalChart = new SignalTimeline { Name = "originalTimingTimeline", Dock = DockStyle.Top, AccessibleName = "기존 현시 시간표" };
        var candidateChart = new SignalTimeline { Name = "candidateTimingTimeline", Dock = DockStyle.Top, AccessibleName = "변경 현시 시간표" };
        phaseContent.Controls.Add(ComparisonCard("기존 현시 시간표", originalChart));
        var candidateChartCard = ComparisonCard("변경 현시 시간표", candidateChart);
        phaseContent.Controls.Add(candidateChartCard);
        phaseComparison.Controls.Add(new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(6), Controls = { phaseContent } });

        static Label TimingCaption(string text) => new()
        {
            Text = text, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Top, Height = 20,
        };
        static RoundedGroupBox ComparisonCard(string title, Control child) => new()
        {
            Text = title, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
            Padding = new Padding(8, 4, 8, 3), Controls = { child },
        };

        static TimelineApproach[] Roads(SignalInput plan) => plan.Approaches.Select(approach => new TimelineApproach(approach.Direction,
            approach.Lanes.Aggregate(SignalTurn.None, (mask, lane) => mask | lane.Turns),
            approach.PermissiveLeft, approach.CombinedLeft, approach.DedicatedRightSignal, approach.DedicatedUTurnSignal,
            approach.UTurnTiming, approach.RightTiming)).ToArray();
        void SelectComparisonPhase(int index)
        {
            selectedPhase = index;
            originalChart.SelectPhase(index);
            candidateChart.SelectPhase(index);
            if (index >= 0 && index < drawings.Count) cards.ScrollControlIntoView(drawings[index]);
        }
        originalChart.PhaseSelected += SelectComparisonPhase;
        candidateChart.PhaseSelected += SelectComparisonPhase;

        double? comparedLimit = null;
        double? comparedCycle = null;
        string? searchError = null;
        Dictionary<SignalDirection, double> comparedIndividuals = new();
        string? ReadSettings(out double? cycle, out double? limit, out Dictionary<SignalDirection, double> individuals, bool readCycle = true)
        {
            cycle = null;
            limit = null;
            individuals = new();
            if (readCycle && changeCycle.Checked)
            {
                if (!decimal.TryParse(requestedCycle.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var seconds) || seconds <= 0)
                    return "검토 주기에 0보다 큰 값을 입력하세요.";
                cycle = (double)seconds;
            }
            if (!restrict.Checked) return null;
            if (!decimal.TryParse(maximum.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var entered) || entered < 0)
                return "공통 한도에 0 이상의 값을 입력하세요.";
            limit = (double)entered;
            for (var i = 0; i < timing.Original.Approaches.Count; i++)
            {
                var approach = timing.Original.Approaches[i];
                var cell = approachGrid[individualColumn.Index, i];
                var text = approachGrid.IsCurrentCellInEditMode && approachGrid.CurrentCell == cell &&
                    approachGrid.EditingControl is TextBoxBase editor
                    ? editor.Text : cell.Value?.ToString();
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (!double.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value) ||
                    !double.IsFinite(value) || value < 0) return $"{ApproachName(approach)} 개별 한도에 0 이상의 값을 입력하세요.";
                individuals.Add(approach.Direction, value);
            }
            return null;
        }
        bool HasNewSettings(double? cycle, double? limit, Dictionary<SignalDirection, double> individuals) =>
            cycle != comparedCycle || limit != comparedLimit || individuals.Count != comparedIndividuals.Count ||
            individuals.Any(entry => !comparedIndividuals.TryGetValue(entry.Key, out var previous) || previous != entry.Value);
        var buttons = Bar();
        buttons.FlowDirection = FlowDirection.RightToLeft;
        var apply = new AccentButton { Text = "최적화 신호 적용", Size = new Size(180, 40), Margin = new Padding(4) };
        buttons.Controls.Add(apply);
        apply.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out var cycle, out var entered, out var individuals) is not null ||
                HasNewSettings(cycle, entered, individuals) || ReferenceEquals(input, timing.Input)) return;
            dialog.Tag = timing;
            dialog.DialogResult = DialogResult.OK;
        };
        dialog.CancelButton = Button(buttons, "닫기", () => dialog.DialogResult = DialogResult.Cancel);
        var comparisonStatus = Note("");
        comparisonStatus.Name = "timingComparisonStatus";
        comparisonStatus.MaximumSize = new Size(680, 0);
        var footer = Stack();
        footer.Controls.Add(comparisonStatus);
        footer.Controls.Add(buttons);
        content.Controls.Add(footer);
        dialog.Controls.Add(content);

        var recalculate = new RoundedButton { Text = "다시 계산", AutoSize = true };
        cycleBar.Controls.Add(recalculate);
        var rangeSearch = new RoundedButton { Text = "주기 범위 검색", AutoSize = true };
        cycleBar.Controls.Add(rangeSearch);
        rangeSearch.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out _, out var limit, out var individuals, readCycle: false) is not null) return;
            using var rangeDialog = BuildCycleSearch(input, limit, individuals);
            DesktopTheme.Apply(rangeDialog);
            if (rangeDialog.ShowDialog(dialog) != DialogResult.OK || rangeDialog.Tag is not SignalCycleTrial trial) return;

            changeCycle.Checked = true;
            requestedCycle.Value = trial.Cycle;
            requestedCycle.Text = trial.Cycle.ToString("0.0", CultureInfo.CurrentCulture);
            timing = trial.Timing;
            comparedCycle = (double)trial.Cycle;
            comparedLimit = limit;
            comparedIndividuals = individuals;
            searchError = null;
            RefreshComparison();
        };
        recalculate.Click += (_, _) =>
        {
            if (!approachGrid.EndEdit() || ReadSettings(out var cycle, out var requestedLimit, out var individuals) is not null) return;
            dialog.UseWaitCursor = true;
            try
            {
                timing = SignalAnalysis.Optimize(input, requestedLimit, individuals, cycle);
                comparedCycle = cycle;
                comparedLimit = requestedLimit;
                comparedIndividuals = individuals;
                searchError = null;
                RefreshComparison();
            }
            catch (InvalidDataException error)
            {
                searchError = error.Message;
                RefreshButtons();
            }
            finally { dialog.UseWaitCursor = false; }
        };
        void RefreshButtons()
        {
            var error = ReadSettings(out var cycle, out var entered, out var individuals);
            var pending = HasNewSettings(cycle, entered, individuals);
            var changed = !ReferenceEquals(input, timing.Input);
            recalculate.Enabled = error is null && pending;
            rangeSearch.Enabled = ReadSettings(out _, out _, out _, readCycle: false) is null;
            apply.Enabled = error is null && !pending && changed;
            comparisonStatus.Text = error ?? searchError ??
                (pending ? "새 조건으로 다시 계산하세요." :
                !timing.RequestedCycleFound ? timing.UnavailableReason ??
                    $"검토 주기 {F(comparedCycle!.Value)}초에서 지체 한도를 만족하는 안을 찾지 못했습니다." :
                !changed ? "입력한 조건에서 지체가 더 낮은 안을 찾지 못했습니다." :
                comparedCycle is double appliedCycle ? $"검토 주기 {F(appliedCycle)}초" :
                comparedIndividuals.Count > 0 ? $"공통 한도 {F(comparedLimit!.Value)}초/대 · 개별 한도 {comparedIndividuals.Count}곳 적용" :
                comparedLimit is double appliedLimit ? $"접근로당 지체 증가 한도 {F(appliedLimit)}초/대 적용" : "");
            comparisonStatus.Visible = comparisonStatus.Text.Length > 0;
        }
        void RefreshComparison()
        {
            bool changed = !ReferenceEquals(input, timing.Input);
            var available = timing.RequestedCycleFound;
            var candidateDelay = available ? timing.Candidate.Delay : null;
            var candidateCycle = available ? timing.Candidate.Cycle : comparedCycle;
            var cycleText = Math.Abs(candidateCycle.GetValueOrDefault() - timing.Original.Cycle) < 1e-8 ? Display(timing.Original.Cycle) :
                $"{Display(timing.Original.Cycle)} → {Display(candidateCycle)}";
            summaryValues.SetValues($"{Display(timing.Original.Delay)} → {Display(candidateDelay)}",
                DisplayDifference(timing.Original.Delay, candidateDelay),
                CompareLos(timing.Original.Los, available ? timing.Candidate.Los : null), cycleText);
            for (var i = 0; i < timing.Original.Approaches.Count; i++)
            {
                var before = timing.Original.Approaches[i];
                var after = timing.Candidate.Approaches.Single(a => a.Direction == before.Direction);
                var delay = available ? after.Delay : null;
                approachGrid[3, i].Value = Display(delay);
                approachGrid[4, i].Value = DisplayDifference(before.Delay, delay);
                approachGrid[5, i].Value = CompareLos(before.Los, available ? after.Los : null);
            }
            for (var i = 0; i < input.Stages.Count; i++)
                candidateLabels[i].Text = available ? $"변경 현시  {F(timing.Input.Stages[i].Green)}초" : "변경 현시  —";
            var axis = Math.Max(input.Cycle, timing.Input.Cycle);
            originalChart.SetPlan(input.Stages, Roads(input), true, axis);
            originalChart.Height = originalChart.ContentHeight;
            candidateChartCard.Visible = available;
            if (available)
            {
                candidateChart.SetPlan(timing.Input.Stages, Roads(timing.Input), true, axis);
                candidateChart.Height = candidateChart.ContentHeight;
            }
            SelectComparisonPhase(selectedPhase);
            RefreshButtons();
        }
        void SettingsEdited()
        {
            searchError = null;
            RefreshButtons();
        }
        changeCycle.CheckedChanged += (_, _) => { requestedCycle.Enabled = changeCycle.Checked; SettingsEdited(); };
        requestedCycle.TextChanged += (_, _) => SettingsEdited();
        restrict.CheckedChanged += (_, _) =>
        {
            if (!restrict.Checked && approachGrid.CurrentCell is { } current && current.ColumnIndex == individualColumn.Index)
            {
                approachGrid.CancelEdit();
                approachGrid.CurrentCell = approachGrid[0, current.RowIndex];
            }
            maximum.Enabled = restrict.Checked;
            individualColumn.Visible = restrict.Checked;
            individualNote.Visible = restrict.Checked;
            editIndividuals.Visible = restrict.Checked;
            SettingsEdited();
        };
        maximum.TextChanged += (_, _) => SettingsEdited();
        void IndividualTextChanged(object? _, EventArgs __) => SettingsEdited();
        approachGrid.EditingControlShowing += (_, e) =>
        {
            e.Control.TextChanged -= IndividualTextChanged;
            e.Control.TextChanged += IndividualTextChanged;
        };
        approachGrid.CellValueChanged += (_, e) => { if (e.ColumnIndex == individualColumn.Index) SettingsEdited(); };
        approachGrid.CellEndEdit += (_, _) => SettingsEdited();
        RefreshComparison();
        dialog.ClientSize = new Size(870, Math.Clamp(Screen.FromControl(this).WorkingArea.Height - 100, 530, 720));
        return dialog;
    }

    private static Form BuildCycleSearch(SignalInput input, double? limit, IReadOnlyDictionary<SignalDirection, double> individuals)
    {
        var dialog = new Form { Text = "신호 최적화 · 주기 범위 검색", Icon = Program.AppIcon, ClientSize = new Size(820, 565),
            MinimumSize = new Size(710, 475), StartPosition = FormStartPosition.CenterParent, MinimizeBox = false };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.Percent, 100));
        var detailRow = new RowStyle(SizeType.Absolute, 0);
        content.RowStyles.Add(detailRow);
        content.RowStyles.Add(new(SizeType.AutoSize));
        content.RowStyles.Add(new(SizeType.AutoSize));
        dialog.Controls.Add(content);

        var settings = Bar();
        content.Controls.Add(settings);
        NumericUpDown Seconds(string name, string label, decimal value)
        {
            settings.Controls.Add(Note(label));
            var box = new NumericUpDown { Name = name, AccessibleName = label, DecimalPlaces = 1, Increment = 1,
                Minimum = 0, Maximum = decimal.MaxValue, Value = value, Width = 75, TextAlign = HorizontalAlignment.Right,
                Margin = new Padding(3, 5, 3, 3) };
            settings.Controls.Add(box);
            return box;
        }
        var (minimum, maximum) = SignalAnalysis.OptimizationCycleBounds(input);
        var first = Seconds("firstCycle", "시작 (초)", (decimal)Math.Ceiling(Math.Max(minimum, input.Cycle - 15) * 10) / 10);
        var last = Seconds("lastCycle", "끝 (초)", (decimal)Math.Floor(Math.Min(maximum, input.Cycle + 15) * 10) / 10);
        var interval = Seconds("cycleInterval", "간격 (초)", 5m);
        var search = new RoundedButton { Text = "검색", AutoSize = true };
        settings.Controls.Add(search);
        CancellationTokenSource? running = null;
        var stop = Button(settings, "중지", () => running?.Cancel());
        stop.Enabled = false;

        var limitText = limit is double cap ? $"공통 한도 {F(cap)}초/대 · 개별 한도 {individuals.Count}곳" : "지체 증가 한도 미설정";
        var boundText = $"{minimum:0.######}~{maximum:0.######}초";
        content.Controls.Add(Note($"현재 {F(input.Cycle)}초 · 입력 가능 범위 {boundText} · {limitText}"));

        var grid = ResultGrid(["주기 (초)", "평균접근지체 (초/대)", "현재 대비 (초/대)", "서비스수준", "검토 결과",
            "고정 대비 (초/대)"], []);
        grid.Name = "cycleTrials";
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Columns[4].FillWeight = 145;
        var referenceColumn = grid.Columns[^1];
        referenceColumn.Visible = false;
        referenceColumn.ToolTipText = "각 후보의 평균접근지체에서 고정 후보의 평균접근지체를 뺀 값입니다.";
        content.Controls.Add(grid);
        var approachTable = ResultTable("선택 주기의 접근로별 지체 (초/대)",
            ["접근로", "현재", "후보", "증감", "적용 한도", "한도 여유", "고정 후보", "고정 대비"],
            input.Approaches.Select(_ => new[] { "", "", "", "", "", "", "", "" }).ToArray());
        var approachGrid = approachTable.Controls.OfType<DataGridView>().Single();
        approachGrid.Name = "cycleApproaches";
        approachGrid.Columns[0].FillWeight = 115;
        approachGrid.Columns[5].ToolTipText = "적용 한도에서 현재안 대비 지체 증감을 뺀 값입니다.";
        approachGrid.Columns[6].Visible = approachGrid.Columns[7].Visible = false;
        approachGrid.Columns[7].ToolTipText = "선택 후보 지체에서 고정 후보 지체를 뺀 값입니다.";
        var phaseGrid = ResultGrid(["현시", "현재안", "고정 후보", "선택 후보", "증감", "최소 녹색", "황색", "전적색"], []);
        phaseGrid.Name = "cyclePhases";
        phaseGrid.Columns[0].FillWeight = 120;
        phaseGrid.Columns[2].Visible = false;
        phaseGrid.Rows.Add("전체 주기");
        phaseGrid.Rows[0].Frozen = true;
        for (var i = 1; i <= input.Stages.Count; i++) phaseGrid.Rows.Add($"{i}현시 녹색");
        var approachTab = new TabPage("접근로별 지체") { Controls = { approachTable } };
        var phaseTab = new TabPage("현시 시간 (초)") { Controls = { phaseGrid } };
        var referenceChart = new SignalTimeline { Name = "cycleReferenceTimeline", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 3) };
        var selectedChart = new SignalTimeline { Name = "cycleSelectedTimeline", Dock = DockStyle.Fill };
        var unavailableChart = Note("선택한 주기의 시간표를 표시할 수 없습니다.");
        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        charts.RowStyles.Add(new(SizeType.Percent, 50));
        charts.RowStyles.Add(new(SizeType.Percent, 50));
        charts.Controls.Add(referenceChart, 0, 0);
        var candidateChartPanel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        candidateChartPanel.Controls.Add(selectedChart);
        candidateChartPanel.Controls.Add(unavailableChart);
        charts.Controls.Add(candidateChartPanel, 0, 1);
        var chartTab = new TabPage("시간축 비교 (초)") { Controls = { charts } };
        var details = new TabControl { Name = "cycleDetails", Dock = DockStyle.Fill, Visible = false };
        details.TabPages.AddRange([approachTab, phaseTab, chartTab]);
        content.Controls.Add(details);
        void FitDetails()
        {
            var needed = details.SelectedTab == phaseTab
                ? phaseGrid.ColumnHeadersHeight + phaseGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 40
                : approachGrid.ColumnHeadersHeight + approachGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 54;
            if (details.SelectedTab == chartTab) needed = referenceChart.ContentHeight + selectedChart.ContentHeight + 40;
            var height = details.Visible ? Math.Clamp(needed, 165, Math.Max(165, content.ClientSize.Height * 9 / 20)) : 0;
            if (detailRow.Height != height) detailRow.Height = height;
        }
        content.SizeChanged += (_, _) => FitDetails();
        details.SelectedIndexChanged += (_, _) => FitDetails();
        void SyncChartPhase()
        {
            var index = (phaseGrid.CurrentRow?.Index ?? 0) - 1;
            referenceChart.SelectPhase(index);
            selectedChart.SelectPhase(index);
        }
        phaseGrid.CurrentCellChanged += (_, _) => SyncChartPhase();
        void SelectChartPhase(int index) => phaseGrid.CurrentCell = phaseGrid[0, index + 1];
        referenceChart.PhaseSelected += SelectChartPhase;
        selectedChart.PhaseSelected += SelectChartPhase;
        const string instructions = "끝 주기를 포함해 최대 120개를 검색합니다.";
        var status = Note(instructions);
        content.Controls.Add(status);
        var buttons = Bar();
        content.Controls.Add(buttons);

        SignalCycleTrial? reference = null;
        SignalCycleTrial? Selected() => grid.CurrentRow?.Tag as SignalCycleTrial;
        var compare = Button(buttons, "선택 주기 비교", () =>
        {
            var trial = Selected();
            if (running is not null || !CanCompareCycle(trial)) return;
            dialog.Tag = trial;
            dialog.DialogResult = DialogResult.OK;
        });
        compare.Enabled = false;
        var pin = new RoundedButton { Text = "기준 후보 고정", AutoSize = true, Enabled = false };
        var unpin = new RoundedButton { Text = "고정 해제", AutoSize = true, Enabled = false };
        buttons.Controls.Add(pin);
        buttons.Controls.Add(unpin);
        dialog.CancelButton = Button(buttons, "닫기", () => dialog.DialogResult = DialogResult.Cancel);

        void SetReference(SignalCycleTrial? trial)
        {
            reference = trial;
            referenceColumn.Visible = approachGrid.Columns[6].Visible = approachGrid.Columns[7].Visible = trial is not null;
            referenceColumn.HeaderText = trial is null ? "고정 대비 (초/대)" : $"{trial.Cycle:0.#}초 대비 (초/대)";
            approachGrid.Columns[6].HeaderText = trial is null ? "고정 후보" : $"고정 {trial.Cycle:0.#}초";
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.Tag is not SignalCycleTrial item) continue;
                var delay = CanCompareCycle(item) ? item.Timing.Candidate.Delay : null;
                row.Cells[0].Value = ReferenceEquals(item, reference) ? $"{item.Cycle:0.#} (고정)" : item.Cycle.ToString("0.#");
                row.Cells[referenceColumn.Index].Value = DisplayDifference(reference?.Timing.Candidate.Delay, delay);
            }
            RefreshSelectedCycle();
        }

        void RefreshSelectedCycle()
        {
            var trial = Selected();
            var comparable = CanCompareCycle(trial);
            compare.Enabled = running is null && comparable;
            pin.Enabled = compare.Enabled && !ReferenceEquals(trial, reference);
            unpin.Enabled = reference is not null;
            details.Visible = running is null && trial is not null;
            FitDetails();
            if (!details.Visible || trial is null)
            {
                details.SelectedTab = approachTab;
                return;
            }

            var candidate = comparable ? trial.Timing.Candidate : null;
            var selectedPlan = comparable ? trial.Timing.Input : null;
            var pinnedPlan = reference?.Timing.Input;
            var referencePlan = pinnedPlan ?? input;
            var axis = Math.Max(referencePlan.Cycle, selectedPlan?.Cycle ?? 0);
            referenceChart.AxisCaption = pinnedPlan is null ? "현재안" : "고정안";
            referenceChart.AccessibleName = $"{referenceChart.AxisCaption} 신호시간표, {referencePlan.Cycle:0.###}초";
            selectedChart.AxisCaption = "선택 후보";
            selectedChart.AccessibleName = $"선택 후보 신호시간표, {trial.Cycle:0.#}초";
            referenceChart.SetPlan(referencePlan.Stages, [], true, axis);
            selectedChart.Visible = selectedPlan is not null;
            unavailableChart.Visible = selectedPlan is null;
            if (selectedPlan is not null) selectedChart.SetPlan(selectedPlan.Stages, [], true, axis);
            SyncChartPhase();
            phaseGrid.Columns[2].Visible = pinnedPlan is not null;
            phaseGrid.Columns[2].HeaderText = reference is null ? "고정 후보" : $"고정 {reference.Cycle:0.#}초";
            phaseGrid.Columns[3].HeaderText = $"선택 {trial.Cycle:0.#}초";
            phaseGrid.Columns[4].HeaderText = reference is null ? "현재안 대비" : "고정안 대비";
            phaseGrid.Rows[0].SetValues("전체 주기", Display(input.Cycle), Display(pinnedPlan?.Cycle), Display(selectedPlan?.Cycle),
                DisplayDifference(pinnedPlan?.Cycle ?? input.Cycle, selectedPlan?.Cycle), "", "", "");
            for (var i = 0; i < input.Stages.Count; i++)
            {
                var originalStage = input.Stages[i];
                var pinnedGreen = pinnedPlan?.Stages[i].Green;
                var selectedGreen = selectedPlan?.Stages[i].Green;
                phaseGrid.Rows[i + 1].SetValues($"{i + 1}현시 녹색", Display(originalStage.Green), Display(pinnedGreen),
                    Display(selectedGreen), DisplayDifference(pinnedGreen ?? originalStage.Green, selectedGreen),
                    Display(originalStage.MinimumGreen), Display(originalStage.Yellow), Display(originalStage.AllRed));
            }
            phaseGrid.ClearSelection();
            SignalApproachResult? mostAffected = null;
            var largestIncrease = 0d;
            for (var i = 0; i < trial.Timing.Original.Approaches.Count; i++)
            {
                var before = trial.Timing.Original.Approaches[i];
                var after = candidate?.Approaches.Single(a => a.Direction == before.Direction);
                var referenceDelay = reference?.Timing.Candidate.Approaches.Single(a => a.Direction == before.Direction).Delay;
                var cap = CycleApproachLimit(before.Direction, limit, individuals);
                var difference = FiniteDelayChange(before.Delay, after?.Delay);
                if (difference is double increase && increase > largestIncrease && ResultTenths(increase) > 0)
                {
                    largestIncrease = increase;
                    mostAffected = before;
                }
                double? headroom = cap is double applied && difference is double change ? Math.Max(0, applied - change) : null;
                approachGrid.Rows[i].SetValues(ApproachName(before), Display(before.Delay), Display(after?.Delay),
                    DisplayDifference(before.Delay, after?.Delay), cap is double allowed ? F(allowed) : "미설정", Display(headroom),
                    Display(referenceDelay), DisplayDifference(referenceDelay, after?.Delay));
                approachGrid[4, i].ToolTipText = individuals.ContainsKey(before.Direction) ? "접근로 개별 한도" :
                    cap.HasValue ? "공통 한도" : "";
            }
            var heading = $"{trial.Cycle:0.#}초 접근로별 지체 (초/대)";
            approachTable.Text = mostAffected is null ? heading :
                $"{heading} · 지체 증가 최대 {SignalDrawingMap.DirectionLabel(mostAffected.Direction)} +{Display(largestIncrease)}";
            for (var i = 0; i < approachGrid.Rows.Count; i++)
                approachGrid.Rows[i].DefaultCellStyle.BackColor = !SystemInformation.HighContrast &&
                    trial.Timing.Original.Approaches[i] == mostAffected ? Color.FromArgb(252, 239, 212) : Color.Empty;
            approachGrid.ClearSelection();
        }

        pin.Click += (_, _) => SetReference(Selected());
        unpin.Click += (_, _) => SetReference(null);
        grid.CurrentCellChanged += (_, _) => RefreshSelectedCycle();
        dialog.Shown += (_, _) => RefreshSelectedCycle();
        dialog.FormClosed += (_, _) => running?.Cancel();

        static bool ReadSeconds(NumericUpDown box, out decimal value) =>
            decimal.TryParse(box.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out value) && decimal.Round(value, 1) == value;
        var fields = new[] { first, last, interval };
        foreach (var field in fields)
            field.TextChanged += (_, _) =>
            {
                if (running is not null) return;
                grid.Rows.Clear();
                SetReference(null);
                compare.Enabled = false;
                status.Text = instructions;
            };
        search.Click += async (_, _) =>
        {
            if (!ReadSeconds(first, out var start) || !ReadSeconds(last, out var end) || !ReadSeconds(interval, out var step))
            {
                status.Text = "시작, 끝, 간격은 소수점 첫째 자리까지 입력하세요.";
                return;
            }
            grid.Rows.Clear();
            SetReference(null);
            compare.Enabled = search.Enabled = false;
            foreach (var field in fields) field.Enabled = false;
            stop.Enabled = true;
            status.Text = "주기별 녹색시간과 지체를 계산하고 있습니다.";

            using var cancellation = new CancellationTokenSource();
            running = cancellation;
            try
            {
                var trials = await Task.Run(() => SignalAnalysis.OptimizeRange(input, start, end, step, limit, individuals, cancellation.Token));
                if (dialog.IsDisposed || dialog.DialogResult != DialogResult.None) return;
                cancellation.Token.ThrowIfCancellationRequested();
                var best = trials.Where(CanCompareCycle).MinBy(trial => trial.Timing.Candidate.Delay);
                foreach (var trial in trials)
                {
                    var comparable = CanCompareCycle(trial);
                    var after = trial.Timing.Candidate;
                    var index = grid.Rows.Add(trial.Cycle.ToString("0.#"), Display(comparable ? after.Delay : null),
                        DisplayDifference(trial.Timing.Original.Delay, comparable ? after.Delay : null),
                        comparable ? after.Los : "—", CycleTrialStatus(trial, best));
                    grid.Rows[index].Tag = trial;
                    if (ReferenceEquals(best, trial)) grid.CurrentCell = grid[0, index];
                }
                var comparableCount = trials.Count(CanCompareCycle);
                status.Text = best is null ? $"검색한 {trials.Count}개 주기에서 비교 가능한 안을 찾지 못했습니다." :
                    $"{trials.Count}개 검색 · {comparableCount}개 비교 가능. 선택한 주기의 현시와 접근로를 비교할 수 있습니다.";
            }
            catch (OperationCanceledException) { if (!dialog.IsDisposed) status.Text = "검색을 중지했습니다."; }
            catch (InvalidDataException error) { if (!dialog.IsDisposed) status.Text = error.Message; }
            finally
            {
                running = null;
                if (!dialog.IsDisposed && dialog.DialogResult == DialogResult.None)
                {
                    foreach (var field in fields) field.Enabled = true;
                    search.Enabled = true;
                    stop.Enabled = false;
                    RefreshSelectedCycle();
                }
            }
        };
        return dialog;
    }

    private static double? CycleApproachLimit(SignalDirection direction, double? common,
        IReadOnlyDictionary<SignalDirection, double> individuals) =>
        individuals.TryGetValue(direction, out var individual) ? individual : common;

    private static double? FiniteDelayChange(double? before, double? after) =>
        before is double from && after is double to && double.IsFinite(from) && double.IsFinite(to) ? to - from : null;

    private static bool CanCompareCycle(SignalCycleTrial? trial) =>
        trial?.Timing is { RequestedCycleFound: true, Candidate.Delay: double delay } && double.IsFinite(delay);

    private static string CycleTrialStatus(SignalCycleTrial trial, SignalCycleTrial? best)
    {
        if (ReferenceEquals(trial, best)) return "최저 지체";
        if (trial.Timing.UnavailableReason is not null) return "현시 조건 미충족";
        if (!trial.Timing.RequestedCycleFound) return "지체 한도 미충족";
        return CanCompareCycle(trial) ? "비교 가능" : "지체 산정 불가";
    }

    private static string CompareLos(string? before, string? after) =>
        before == after ? before ?? "—" : $"{before ?? "—"} → {after ?? "—"}";

    private static string DisplayDifference(double? before, double? after)
    {
        if (before is not double from || after is not double to) return "—";
        if (from == to) return double.IsFinite(from) ? Display(0) : "—";
        if (double.IsPositiveInfinity(from)) return "감소";
        if (double.IsPositiveInfinity(to)) return "증가";
        var magnitude = Display(Math.Abs(to - from));
        return magnitude == Display(0) ? magnitude : (to > from ? "+" : "−") + magnitude;
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (DiamondFiles.ReadSinglePointSignalDraft(file) is { } draft)
            {
                if (!ConfirmLeave()) return;
                LoadInput(draft, null);
                SetStatus($"{Path.GetFileName(file)} · 1점 교차형 기본정보 가져오기 완료. 접근로·교통량·현시를 입력하세요.");
                return;
            }
            if (!SignalFiles.IsSignal(file)) { windows.Start(file); return; }
            var input = SignalFiles.ReadForAnalysis(file);
            if (!ConfirmLeave()) return;
            var imported = !HighwayFiles.IsProjectPath(file);
            LoadInput(input, imported ? null : file);
            RecentFiles.Add(file);
            if (input.Approaches.Any(a => a.UnassignedInitialQueue.HasValue))
                SetStatus($"{Path.GetFileName(file)} 열기 완료 · 차로 구성에서 초기대기 합계를 배정하세요.");
            else if (imported)
                SetStatus($"{Path.GetFileName(file)} 가져오기 완료 · {CalculationLimit(input) ?? ".khcm26으로 저장할 수 있습니다."}");
        });
    }
    private bool Save(bool saveAs = false)
    {
        var location = path;
        // The tab and the file are named after the intersection (user decision 2026-12-01): the first save suggests
        // 교차로명, and after 교차로명 changes the next save writes a file of the new name beside the old one, which is kept.
        var intersection = string.Concat(name.Text.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        if (location is null || saveAs)
        {
            using var dialog = new SaveFileDialog { Filter = Program.SaveProjectFilter, DefaultExt = "khcm26", FileName = intersection };
            if (location is not null) dialog.InitialDirectory = Path.GetDirectoryName(location);
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            location = dialog.FileName;
        }
        else if (intersection.Length > 0 && !string.Equals(Path.GetFileNameWithoutExtension(location), intersection, StringComparison.OrdinalIgnoreCase))
        {
            var renamed = Path.Combine(Path.GetDirectoryName(location) ?? "", intersection + ".khcm26");
            if (File.Exists(renamed) && AppMessage.Show(this, $"같은 이름의 파일이 있습니다. 덮어쓸까요?\n{renamed}", "저장",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return false;
            location = renamed;
        }
        return Guard(() =>
        {
            var input = ReadInput();
            SignalFiles.Write(location, input);
            if (fiveLegTemplate is null)
            {
                foreach (var approach in input.Approaches.Where(a => a.UnassignedInitialQueue is null))
                    unassignedQueues.Remove(approach.Direction);
            }
            else
            {
                foreach (var (leg, approach) in fiveLegTemplate.FiveLegGeometry!.Legs.Zip(input.Approaches)
                    .Where(pair => pair.Second.UnassignedInitialQueue is null))
                    unassignedQueues.Remove(leg.Direction);
            }
            var queueNote = fiveLegTemplate is null ? queueImportNote : fiveQueueImportNote;
            if (queueNote is not null)
            {
                queueNote.Text = QueueImportMessage(input);
                queueNote.Visible = queueNote.Text.Length > 0;
            }
            path = location;
            RecentFiles.Add(location);
            dirty = false;
            SetStatus("저장 완료");
        });
    }
    private bool ConfirmLeave() => !dirty || AppMessage.Show(this, "변경한 입력값을 저장할까요?", Program.ProductName,
        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void Export()
    {
        if (csv is not { } rows) return;
        using var dialog = new SaveFileDialog { Filter = "CSV|*.csv", DefaultExt = "csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Guard(() =>
        {
            WriteCsv(dialog.FileName, rows);
            SetStatus("결과 CSV 저장 완료");
        });
    }

    internal AnalysisSheet? BuildAnalysisSheet() => explainedInput is { } input && explainedResult is { } result && sheetExport.Enabled
        ? SignalAnalysisSheet.Build(input, result) : null;

    private void RunBatch()
    {
        using var dialog = new FolderBrowserDialog { Description = "분석할 신호교차로 파일(.khcm26, .khcs)이 있는 폴더", UseDescriptionForTitle = true };
        if (path is { } current && Path.GetDirectoryName(current) is { } folder) dialog.InitialDirectory = folder;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var count = SignalBatch.Files(dialog.SelectedPath).Count;
        if (count == 0)
        {
            AppMessage.Show(this, "이 폴더에 신호교차로 파일(.khcm26, .khcs)이 없습니다.", "일괄 분석", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Guard(() =>
        {
            UseWaitCursor = true;
            try
            {
                var (items, output) = SignalBatch.Run(dialog.SelectedPath, progress: (i, n, name) =>
                {
                    SetStatus($"일괄 분석 {i}/{n} · {name}");
                    Application.DoEvents();
                });
                var failed = items.Where(item => item.Error is not null).ToArray();
                // The files join the result list at the right; a click opens one as a tab (user decision 2026-12-01).
                (Parent?.FindForm() as WorkspaceWindow)?.SetBatchResults(this, items
                    .Where(item => item.Result is not null).Select(item => (item.File,
                        item.Input?.Name is { Length: > 0 } title ? title : Path.GetFileNameWithoutExtension(item.File), item.Result!.Los,
                        new[] { ("교통량 (대/시)", Volume(item.Result.Volume)), ("평균접근지체 (초/대)", Display(item.Result.Delay)) })));
                var message = $"{items.Count}개 파일을 분석했습니다.\n결과: {output}" +
                    (failed.Length > 0 ? $"\n\n분석하지 못한 파일 {failed.Length}개:\n" + string.Join("\n", failed.Take(8).Select(item => $"· {Path.GetFileName(item.File)}: {item.Error}")) : "");
                SetStatus($"일괄 분석 완료 · {items.Count - failed.Length}/{items.Count}");
                if (AppMessage.Show(this, message + "\n\n결과 폴더를 열까요?", "일괄 분석", MessageBoxButtons.YesNo,
                        failed.Length > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information) == DialogResult.Yes)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(output) { UseShellExecute = true });
            }
            finally { UseWaitCursor = false; }
        });
    }

    private void ExportSheet()
    {
        if (BuildAnalysisSheet() is not { } sheet) return;
        Guard(() =>
        {
            if (AnalysisSheetExport.Save(this, sheet, explainedInput!.Name.Length > 0 ? explainedInput.Name : "신호교차로") is { } written)
                SetStatus($"분석지 저장 완료 · {Path.GetFileName(written)}");
        });
    }

    private static void WriteCsv(string fileName, IEnumerable<string[]> rows) =>
        File.WriteAllLines(fileName, rows.Select(row => string.Join(',', row.Select(
            field => "\"" + field.Replace("\"", "\"\"") + "\""))), new UTF8Encoding(true));

    private bool Guard(Action action)
    {
        try { action(); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            // An input error opens its phase and cell before the message (2013 behaviour).
            if (error is InvalidDataException) LocatePhaseError(error.Message);
            AppMessage.Show(this, error is InvalidDataException ? DescribeInputError(error.Message) : error.Message,
                "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (error is InvalidDataException && RightPedestrianWarningDirection(error.Message) is { } direction)
                FocusRightPedestrianInput(direction);
            return false;
        }
    }

    private string DescribeInputError(string message)
    {
        var direction = RightPedestrianWarningDirection(message);
        foreach (var candidate in Directions)
            message = message.Replace(SignalAnalysis.DirectionName(candidate), SignalDrawingMap.DirectionLabel(candidate), StringComparison.Ordinal);
        if (direction is not { } road) return message;
        var label = fiveLegTemplate is null ? SignalDrawingMap.DirectionLabel(road) : SignalDrawingMap.LegDirectionLabel(FiveSketchClock(road));
        var crosswalk = fiveLegTemplate is null ? RightLength(road, CrosswalkColumn) : FiveCrosswalk(road);
        if (crosswalk <= 0 &&
            message.EndsWith("보행녹색 시작과 지속시간을 입력하세요.", StringComparison.Ordinal))
            return $"{label} 우회전에 적용할 보행녹색 정보가 없습니다.\n" +
                $"• 횡단보도가 있으면 접근로·차로 → {label} → 횡단보도에서 길이를 입력해 자동 추정하세요.\n" +
                $"• 조사한 시간이 있으면 교통량·기타 → {label} → 신호 운영에서 우회전 보행녹색 시작과 지속시간을 입력하세요.\n" +
                $"• 횡단보도에 신호가 없으면 접근로·차로에서 보행신호를 끄세요. 횡단보도가 없으면 신호 운영에서 ‘{RedRightWithoutCrosswalk}’을 지정하세요.";
        var enable = !CanEditSignalField("우회전 보행녹색 시작 (초)", crosswalk)
            ? "\n먼저 기본 정보 → 특수 입력에서 ‘보행녹색 시작·지속시간 (우회전·유턴)’을 켜세요." : "";
        return $"{message}\n교통량·기타 → {label} → 신호 운영에서 ‘우회전 보행녹색 시작’과 ‘우회전 보행녹색 지속시간’을 입력하세요.{enable}";
    }

    private static SignalDirection? RightPedestrianWarningDirection(string message) =>
        Directions.Where(direction => message.StartsWith($"{SignalAnalysis.DirectionName(direction)} 우회전 차로 · 보행녹색",
            StringComparison.Ordinal)).Select(direction => (SignalDirection?)direction).FirstOrDefault();

    private void FocusRightPedestrianInput(SignalDirection direction)
    {
        const string field = "우회전 보행녹색 시작 (초)";
        tabs.SelectedTab = trafficPage;
        Control? editor;
        if (fiveLegTemplate is null)
        {
            SelectTrafficDirection(direction);
            editor = boundFields.FirstOrDefault(item => !item.LanePage && item.Label == field)?.Editor;
        }
        else
        {
            if (FiveRoadRow(direction) is not { } row || fiveTrafficTabs is null) return;
            fiveTrafficTabs.SelectedTab = fiveTrafficTabs.TabPages.Cast<TabPage>().FirstOrDefault(page => Equals(page.Tag, LegId(row)));
            editor = fiveFields.FirstOrDefault(item => !item.LanePage && item.Label == field).Editor;
        }
        if (editor?.Focus() == true) return;
        if (specialChecks.GetValueOrDefault(Specials[0].Input) is not { Checked: false } check) return;
        tabs.SelectedTab = inputPage;
        check.Focus();
    }
    private void SetStatus(string message)
    {
        var label = path is null ? name.Text : Path.GetFileName(path);
        Text = $"신호교차로 · {Program.ProductName}{(label.Length > 0 ? $" · {label}" : "")}{(dirty ? " *" : "")}";
        status.Text = message;
    }

    private static string? CalculationLimit(SignalInput input)
    {
        if (SignalAnalysis.HasRightOnRedWithSeparateThroughGreens(input))
            return "적색 우회전이 있고 직진 녹색이 서로 떨어져 있어 편람 기준으로 계산할 수 없습니다. 직진 녹색을 이어지게 조정하세요.";
        if (SignalAnalysis.HasUnsupportedUnequalSharedLaneGreens(input))
            return "이 차로 구성에서 이동별 녹색이 다른 좌·직 공용차로는 계산할 수 없습니다. 보호현시와 차로 구성을 확인하세요.";
        return null;
    }

    private static string Cell(DataGridViewRow row, int column) => row.Cells[column].Value?.ToString()?.Trim() ?? "";
    private static bool TryTime(DataGridViewRow row, int column, out double value)
    {
        if (double.TryParse(Cell(row, column), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value) &&
            double.IsFinite(value)) return true;
        value = 0;
        return false;
    }
    private static SignalTurn Turn(DataGridViewRow row, int column) => LaneMarkings[Math.Max(0, Array.IndexOf(LaneChoices, Cell(row, column)))];
    private static SignalTurn PhaseTurn(DataGridViewRow row, int column)
    {
        var value = Cell(row, column).Replace("(비보호)", "");
        return value == SignalAnalysis.TurnName(UTurnThrough) ? UTurnThrough :
            (SignalTurn)Math.Max(0, Array.IndexOf(TurnChoices, value));
    }
    private static double Value(DataGridViewRow row, int column) => Parse(Cell(row, column), row.DataGridView!.Columns[column].HeaderText);
    private static int Whole(DataGridViewRow row, int column)
    {
        var value = Value(row, column);
        if (value != Math.Truncate(value) || value < int.MinValue || value > int.MaxValue)
            throw new InvalidDataException($"'{row.DataGridView!.Columns[column].HeaderText}' 항목은 정수를 입력하세요.");
        return (int)value;
    }
    private static double Parse(string value, string field) => double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var parsed) && double.IsFinite(parsed)
        ? parsed : throw new InvalidDataException($"'{field}' 항목을 숫자로 입력하세요.");
    private static string F(double n) => n.ToString("G", CultureInfo.CurrentCulture);
    private static double ResultTenths(double value) => Math.Floor(Math.Round(value * 10, 9)) / 10;
    // Volumes without decimals (user request 2026-12-01).
    private static string Volume(double? value) => value is double n && double.IsFinite(n) ? n.ToString("N0") : "—";
    private static string Display(double? value) => value == double.PositiveInfinity ? "처리 불가" : value is double n ? ResultTenths(n).ToString("N1") : "—";

    private static DateTimePicker Calendar() => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Value = DateTime.Today };
    private static void SetDate(DateTimePicker box, DateOnly date)
    {
        var value = date.ToDateTime(TimeOnly.MinValue);
        box.Value = value >= box.MinDate && value <= box.MaxDate ? value : DateTime.Today;
    }
    private static ComboBox Choose(string[] items)
    {
        var select = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        select.Items.AddRange(items);
        return select;
    }
    private static TableLayoutPanel Stack() => new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
    private static Label Note(string value) => new() { AutoSize = true, Text = value, Padding = new Padding(6, 7, 6, 7) };
    private static FlowLayoutPanel Bar() => new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(3), WrapContents = false };
    private static RoundedButton Button(FlowLayoutPanel parent, string name, Action action)
    {
        var button = new RoundedButton { Text = name, AutoSize = true };
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
        return button;
    }
    private static ToolStripButton Command(string text, Action action)
    {
        var button = new ToolStripButton(text) { Margin = new Padding(2), Padding = new Padding(7, 3, 7, 3) };
        button.Click += (_, _) => action();
        return button;
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
        ColumnHeadersDefaultCellStyle = new() { WrapMode = DataGridViewTriState.True }, BackgroundColor = SystemColors.Window,
    };
    private static void Column(DataGridView table, string title, bool readOnly = false) =>
        table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, ReadOnly = readOnly, SortMode = DataGridViewColumnSortMode.NotSortable });
    private static void ComboColumn(DataGridView table, string title, string[] values)
    {
        var column = new DataGridViewComboBoxColumn { HeaderText = title, FlatStyle = FlatStyle.Flat, SortMode = DataGridViewColumnSortMode.NotSortable };
        column.Items.AddRange(values);
        table.Columns.Add(column);
    }
    private static DataGridView ResultGrid(string[] headers, string[][] rows)
    {
        var grid = Grid();
        grid.ReadOnly = true;
        foreach (var text in headers) Column(grid, text);
        // A second line in a cell is a small, muted note under the value (보정교통량 under 교통량, user request 2026-11-30).
        if (rows.Any(row => row.Any(cell => cell.Contains('\n'))))
        {
            grid.RowTemplate.Height = (int)(grid.Font.Height * 2.4);
            grid.CellPainting += (_, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null || e.FormattedValue is not string text || !text.Contains('\n')) return;
                e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
                var lines = text.Split('\n', 2);
                var selected = (e.State & DataGridViewElementStates.Selected) != 0;
                var font = e.CellStyle?.Font ?? grid.Font;
                using var small = new Font(font.FontFamily, font.Size * .82f);
                var top = new Rectangle(e.CellBounds.X + 2, e.CellBounds.Y + 2, e.CellBounds.Width - 4, e.CellBounds.Height / 2 + 2);
                var bottom = new Rectangle(e.CellBounds.X + 2, top.Bottom - 2, e.CellBounds.Width - 4, e.CellBounds.Height - top.Height - 2);
                TextRenderer.DrawText(e.Graphics, lines[0], font, top, selected ? e.CellStyle!.SelectionForeColor : e.CellStyle?.ForeColor ?? grid.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(e.Graphics, lines[1], small, bottom, selected ? e.CellStyle!.SelectionForeColor : DesktopTheme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                e.Handled = true;
            };
        }
        foreach (var row in rows) grid.Rows.Add(row);
        return grid;
    }

    private static GroupBox ResultTable(string title, string[] headers, string[][] rows)
    {
        var grid = ResultGrid(headers, rows);
        grid.Dock = DockStyle.Top;
        grid.ScrollBars = ScrollBars.None;
        grid.BorderStyle = BorderStyle.None;
        void Fit() => grid.Height = grid.ColumnHeadersHeight + grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 3;
        grid.ColumnHeadersHeightChanged += (_, _) => Fit();
        Fit();
        var group = new RoundedGroupBox { Text = title, AutoSize = true, Dock = DockStyle.Top, Controls = { grid } };
        // Result tables are made after the window was themed: centred cells, unit lines under headings.
        DesktopTheme.Apply(group);
        return group;
    }
}
