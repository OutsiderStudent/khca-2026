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
        [SignalTurn.None, SignalTurn.UTurn | SignalTurn.Left, SignalTurn.UTurn, .. LaneMarkingDialog.StandardChoices];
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
    private readonly SurveyTimeEditor hour = new(allowBlank: false);
    private readonly ComboBox walkingSpeed = Choose(WalkingSpeeds.Select(item => item.Label).ToArray());
    private readonly ToggleSwitch separateSurvey = new() { Text = "별도 기록", AutoSize = true };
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
    private readonly ToolStripButton sheetExport = new("분석지 내보내기") { ToolTipText = "현재 입력을 분석하고 분석지를 저장합니다 (Excel·PDF)." };
    private readonly ToolStripButton batch = new("일괄 분석") { ToolTipText = "폴더 안의 신호교차로 파일(.khca26, .khcm26, .khcs)을 모두 분석해 요약표와 분석지를 만듭니다." };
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
        var run = new AnalysisRunButton(RunImmediately, command => RunInteractive(command, SignalAnalysis.Calculate))
        {
            Margin = new Padding(2), Padding = new Padding(7, 3, 7, 3), ToolTipText = "F5",
        };
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { run.PerformClick(); e.SuppressKeyPress = true; } };
        // Clear the editable combo's initial native selection after layout and focus settle.
        void ClearInitialHourSelection()
        {
            if (!IsHandleCreated) return;
            BeginInvoke(() =>
            {
                if (!hour.IsDisposed && hour.Visible)
                {
                    hour.Select(0, 0);
                    NativeChrome.ClearComboEditSelection(hour);
                }
            });
        }
        Shown += (_, _) => ClearInitialHourSelection();
        hour.VisibleChanged += (_, _) => ClearInitialHourSelection();
        void OnFirstHourFocus(object? sender, EventArgs args)
        {
            hour.Enter -= OnFirstHourFocus;
            ClearInitialHourSelection();
        }
        hour.Enter += OnFirstHourFocus;
        hour.HandleCreated += (_, _) => ClearInitialHourSelection();
        hour.TextChanged += (_, _) => { if (loading) ClearInitialHourSelection(); };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        // Only the examples of the handbook (제8장 4. 예제, 표 8-87; user request 2026-12-01). The other cases stay
        // in Verification2026.
        foreach (var sample in new[] { SignalExamples.ManualIntersection(), SignalExamples.ManualCombinedLeft(true),
            SignalExamples.ManualExample3(false), SignalExamples.ManualExample3(true) })
            examples.DropDownItems.Add(sample.Name, null, (_, _) => { if (ConfirmLeave()) { LoadInput(sample, null); } });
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
            var analysisTimeNotice = input.HourMinute == 0 ? null
                : input.SurveyWindow is null
                    ? $"분석시간대 {SurveyTimeEditor.Display(new TimeOnly(input.Hour, input.HourMinute))}는 KHCS 파일에 {SurveyTimeEditor.Display(new TimeOnly(input.Hour, 0))}으로 저장됩니다."
                    : "KHCS 파일에는 별도로 입력한 조사시간이 저장되며, 분석시간대는 자체 프로젝트에 보존됩니다.";
            if (analysisTimeNotice is not null && AppMessage.Show(this, $"{analysisTimeNotice}\nKHCS 사본을 내보낼까요?",
                    Program.ConvertKhcsCommand, MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2)
                != DialogResult.Yes) return;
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
                    messages.Add("조사 시작·종료를 기록했습니다. 분석시간대는 .khca26에 별도로 저장할 수 있습니다.");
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
        batch.Click += async (_, _) => await RunBatch();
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
            if (!RemoveLane()) return;
            SetStatus($"{SignalDrawingMap.DirectionLabel(direction)} {index + 1}차로 삭제");
        };
        lanes.CurrentCellChanged += (_, _) =>
        {
            sketch.Invalidate();
            if (!loading) RefreshLaneStrip();
        };
        phaseSketch = new SignalPlanSketch(Geometry, StagePreview, StorageForSketch, UsesDedicatedRight, PreviewPermissiveLeft, UTurnAuxiliaryForSketch)
            { Dock = DockStyle.Fill, ShowGuidePaths = true,
                RightProhibitionPreview = direction => IsRightOnRedProhibited(rightTraffic.Rows[(int)direction], false),
                ConditionalRightPreview = direction => SelectedPhaseRow is { } row && ShowConditionalRight(row, direction) };
        ConfigureSketch(phaseSketch);
        phaseSketch.GuidePhase = () => SelectedPhaseRow;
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
        var titleFont = new Font(Font, FontStyle.Bold);
        title.Font = titleFont;
        title.Disposed += (_, _) => titleFont.Dispose();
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
        hour.TextChanged += (_, _) => Changed();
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

    private string LeftMode(SignalDirection direction) => Cell(traffic.Rows[(int)direction], LeftModeColumn);
    private bool PreviewPermissiveLeft(SignalDirection direction) =>
        LeftMode(direction) == PermissiveLeft ||
        LeftMode(direction) == CombinedLeft && StagePreview(direction).HasFlag(SignalTurn.Through);

    private bool UsesDedicatedRight(SignalDirection direction) =>
        UsesDedicatedRight(rightTraffic.Rows[(int)direction], five: false);

    private bool UsesDedicatedUTurn(SignalDirection direction) =>
        Cell(uTurnTraffic.Rows[(int)direction], UTurnModeColumn) == UTurnDedicated;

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
                SetPhaseChoices(phaseCellForApproach, rightDirections.Contains((SignalDirection)i) || turns.HasFlag(SignalTurn.Right),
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

    private string? pendingStatus;

    private void Changed()
    {
        if (loading) return;
        phaseCards?.ClearTimingHighlight();
        fiveCards?.ClearTimingHighlight();
        permissiveNoticeDirection = null;
        permissiveNotice.Hide();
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

    private bool Guard(Action action)
    {
        try { action(); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or
            ArgumentException or System.Text.Json.JsonException)
        {
            if (error is InvalidDataException && PhasePedestrianAnalysisError(error.Message) is { } conflict)
            {
                if (AppMessage.ShowWarningWithAction(this, conflict.Analysis, "입력 및 파일 확인", "해당 현시로 이동"))
                    GoToPedestrianConflict(conflict);
                return false;
            }
            if (error is InvalidDataException)
            {
                var message = error.Message;
                if (message == AnalysisTimeError)
                {
                    AppMessage.Show(this, message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    tabs.SelectedIndex = 0;
                    hour.Focus();
                    return false;
                }
                if (RightPedestrianWarningDirection(message) is { } direction)
                {
                    if (AppMessage.ShowWarningWithAction(this, DescribeInputError(message), "입력 및 파일 확인", "해당 현시로 이동"))
                        FocusRightPedestrianInput(direction);
                    return false;
                }
                if (RightOperationWarningDirection(message) is { } approach)
                {
                    if (AppMessage.ShowWarningWithAction(this, DescribeInputError(message), "입력 및 파일 확인", "해당 현시로 이동"))
                        FocusRightMovementInput(approach);
                    return false;
                }
                LocatePhaseError(message);
            }
            AppMessage.Show(this, error is InvalidDataException ? DescribeInputError(error.Message) : error.Message,
                "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private string DescribeInputError(string message)
    {
        var direction = RightPedestrianWarningDirection(message);
        foreach (var candidate in Directions)
            message = message.Replace(SignalAnalysis.DirectionName(candidate), SignalDrawingMap.DirectionLabel(candidate), StringComparison.Ordinal);
        if (direction is not { } road) return RightOperationWarningDirection(message) is null ? message :
            $"{message}\n현시 시간·이동 → 우회전 이동 칸에서 ‘우’를 지정하거나 적신호시 우회전 금지 설정을 확인하세요.";
        var label = fiveLegTemplate is null ? SignalDrawingMap.DirectionLabel(road) : SignalDrawingMap.LegDirectionLabel(FiveSketchClock(road));
        var crosswalk = fiveLegTemplate is null ? RightLength(road, CrosswalkColumn) : FiveCrosswalk(road);
        if (message.EndsWith("보행녹색 시작과 지속시간을 입력하세요.", StringComparison.Ordinal) &&
            !UsesSurveyedPedestrianGreens)
            return crosswalk <= 0 ? $"{label} 횡단보도 길이를 입력하면 보행녹색을 추정합니다." :
                $"{label} 횡단보도를 건널 수 있는 현시가 없습니다. 현시 카드에서 보행 현시를 지정하거나 조사값을 입력하세요.";
        return $"{message}\n현시 시간·이동 → 현시 카드 → {label} 횡단보도 보행녹색에서 조사값이나 보행 현시를 지정하세요.";
    }

    private static SignalDirection? RightPedestrianWarningDirection(string message) =>
        Directions.Where(direction => message.StartsWith($"{SignalAnalysis.DirectionName(direction)} 우회전 차로 · 보행녹색",
            StringComparison.Ordinal)).Select(direction => (SignalDirection?)direction).FirstOrDefault();

    private static SignalDirection? RightOperationWarningDirection(string message) =>
        Directions.Where(direction => message.StartsWith(SignalAnalysis.DirectionName(direction), StringComparison.Ordinal) &&
            (message.Contains("우회전 전용신호", StringComparison.Ordinal) || message.Contains("적색 우회전 금지", StringComparison.Ordinal)))
            .Select(direction => (SignalDirection?)direction).FirstOrDefault();

    private void FocusRightPedestrianInput(SignalDirection direction) => FocusPedestrianCard(direction);

    private void FocusRightMovementInput(SignalDirection direction)
    {
        tabs.SelectedTab = phasePage;
        var label = fiveLegTemplate is null ? Short(direction) : SignalDrawingMap.LegDirectionLabel(FiveSketchClock(direction));
        var target = DesktopTheme.Descendants(phasePage).FirstOrDefault(control => control.Visible &&
            control.AccessibleName is { } name && name.StartsWith(label + " ", StringComparison.Ordinal) &&
            name.Contains("우회전", StringComparison.Ordinal));
        target?.Focus();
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
    private static bool TrySignalNumber(string value, out double parsed) =>
        double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out parsed) && double.IsFinite(parsed);

    private static double Parse(string value, string field) => TrySignalNumber(value, out var parsed)
        ? parsed : throw new InvalidDataException($"'{field}' 항목을 숫자로 입력하세요.");
    private static string F(double n) => n.ToString("G", CultureInfo.CurrentCulture);
    private static double ResultTenths(double value) => Math.Floor(Math.Round(value * 10, 9)) / 10;
    // Volumes without decimals (user request 2026-12-01).
    private static string Volume(double? value) => value is double n && double.IsFinite(n) ? n.ToString("N0") : "—";
    private static string Display(double? value) => value == double.PositiveInfinity ? "처리 불가" : value is double n ? ResultTenths(n).ToString("N1") : "—";
    private static string DisplayCycle(double? value) => value is double seconds && double.IsFinite(seconds)
        ? ResultTenths(seconds).ToString("#,##0.#", CultureInfo.CurrentCulture) : Display(value);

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
}
