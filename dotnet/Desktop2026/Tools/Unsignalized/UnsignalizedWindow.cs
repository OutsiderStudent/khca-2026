using System.Globalization;
using System.Text;
using static Khcm.Desktop.AnalysisResultDisplay;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class UnsignalizedWindow : Form, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    bool IAnalysisDocument.IsDirty => dirty;
    string? IAnalysisDocument.DocumentName => name.Text.Trim();

    private readonly Traffic?[] legacyRightmostThrough = new Traffic?[4];
    private readonly int[] additionalLanes = new int[4];
    private readonly SignalTurn[]?[] customLaneMarkings = new SignalTurn[]?[4];
    private static readonly Approach[] Approaches = Enum.GetValues<Approach>();
    private static readonly Turn[] Turns = Enum.GetValues<Turn>();
    private static readonly string[] LaneLabels = ["좌·직·우 공용", "좌회전 전용", "우회전 전용", "좌·직·우 전용"];
    private static readonly string[] AxisLabels = ["남북축 (SB·NB)", "동서축 (WB·EB)"];
    private static readonly string[] LaneGroupHeaders =
        ["접근로", "배분된 차로", "수요 (pcph)", "cSH (pcph)", "cR = cSH − V", "평균운영지체 d (초/대)", "서비스수준"];
    private readonly TextBox name = new() { Dock = DockStyle.Fill, MaxLength = 300, AccessibleName = "교차로명" };
    private readonly RadioButton twoWayStop = JunctionInputLayout.ChoiceCard("양방향정지");
    private readonly RadioButton uncontrolled = JunctionInputLayout.ChoiceCard("무통제");
    private MajorAxis currentAxis = MajorAxis.EastWest;
    private Approach? missingArm;
    private bool twoLaneMajor;
    private readonly SurveyDateEditor surveyDate = new();
    private readonly SurveyTimeEditor surveyTime = new();
    private readonly TextBox hours = new() { PlaceholderText = "1.00 (기본값)" };
    private readonly MotionToolTip inputTips = new();
    private readonly ToggleSwitch majorRight = new() { Boxed = true, Text = "주도로 우회전 전용차로" };
    private readonly ToggleSwitch minorRight = new() { Boxed = true, Text = "부도로 우회전 광폭·양보 조건" };
    private readonly RoundedGroupBox specialInputs;
    private readonly TextBox majorWidth = new() { Width = 104 };
    private readonly TextBox majorShoulder = new() { Width = 104 };
    private readonly TextBox majorSpeed = new() { Width = 104 };
    private readonly TextBox minorWidth = new() { Width = 104 };
    private readonly TextBox minorShoulder = new() { Width = 104 };
    private readonly TextBox minorSpeed = new() { Width = 104 };
    private readonly DataGridView traffic = Grid(readOnly: false);
    private readonly Label trafficCaption = Caption("접근로별 첨두 교통량 (대/시)");
    private readonly PresentationGrid movements = Grid();
    private readonly Dictionary<string, (string[] Headers, string[][] Rows)> resultTableValues = new(StringComparer.Ordinal);
    private readonly Label resultPrompt = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(16),
        Text = "입력값을 확인하고 분석 실행(F5)을 누르세요.",
    };
    private readonly TableLayoutPanel resultSummary = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
    private readonly TableLayoutPanel resultOverview = new()
    {
        Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty,
    };
    private readonly Label resultNotice = new()
    {
        AccessibleName = "이동류 상세 주석", Dock = DockStyle.Top, AutoSize = true,
    };
    private readonly Panel resultScroll = new ResultScrollPanel() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16), Visible = false };
    private readonly RoundedGroupBox resultDetails = new() { Text = "이동류 상세", Dock = DockStyle.Top, AutoSize = true };
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage resultPage = new("분석 결과");
    private readonly AnalysisRunButton runCommand;
    internal ToolStripItem AnalysisCommand => runCommand;
    private int analysisGeneration;
    private readonly ToolStripStatusLabel status = new();
    private readonly IntersectionPlan plan;
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    private readonly AnalysisWindows? windows;
    private bool loading, dirty, formattingHours;
    private string? exactHoursText;
    private string? path;
    private UnsignalizedResult? result;
    private UnsignalizedInput? analyzedInput;
    private DateTime analyzedAt;

    public UnsignalizedWindow(string? startupPath, AnalysisWindows? windows = null)
    {
        this.windows = windows;
        Disposed += (_, _) => inputTips.Dispose();
        Text = Program.ProductName;
        ClientSize = new Size(1064, 744);
        MinimumSize = new Size(864, 624);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        DragEnter += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
                Path.GetExtension(files[0]).ToLowerInvariant() is ".khca26" or ".khcm26" or ".khcs") e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files)
            {
                if (Parent?.FindForm() is WorkspaceWindow && windows is not null) windows.Start(files[0]);
                else Open(files[0]);
            }
        };
        FormClosing += (_, e) => e.Cancel = !ConfirmLeave();

        plan = new IntersectionPlan(() => missingArm, () => currentAxis, () => IsStop)
        {
            Dock = DockStyle.Fill, MinimumSize = new Size(0, 256), TabStop = false,
                LanePlanOf = approach => !IsStop || traffic.Rows.Count <= (int)approach ? LanePlan.Shared
                : (LanePlan)Math.Max(0, Array.IndexOf(LaneLabels, traffic.Rows[(int)approach].Cells[1].Value as string)),
            AdditionalLanesOf = approach => additionalLanes[(int)approach],
            CustomLaneMarkingsOf = approach => customLaneMarkings[(int)approach],
            TwoLaneMajor = () => IsStop && twoLaneMajor,
            MajorRightTurnLane = () => IsStop && majorRight.Checked,
        };
        traffic.CellValueChanged += (_, e) => { if (e.ColumnIndex == 1) plan.Invalidate(); };
        plan.AccessibleName = "비신호교차로 접근로 도면";
        plan.ActiveApproach = () => selectedApproach;
        plan.ApproachSelected += SelectApproach;
        plan.EnableEditing(LaneLabels);
        plan.AnalyzedMajorAxis = () => result is { MajorShare: not null } analysis ? analysis.Major : null;
        plan.MajorAxisChanged += major =>
        {
            if (!IsStop || currentAxis == major || !EndTrafficEdit()) return;
            var previous = currentAxis;
            currentAxis = major;
            plan.TransitionMajorAxis(previous, major);
            UpdateInputs();
            Changed();
            UpdateTitle($"주도로 · {AxisLabels[(int)major]}");
        };
        plan.MissingApproachChanged += arm =>
        {
            if (missingArm == arm || (missingArm is not null && arm is not null) ||
                (arm ?? missingArm) is not { } changed || !EndTrafficEdit()) return;
            using var departure = arm is null ? null : plan.CaptureDepartingApproach(changed);
            missingArm = arm;
            UpdateInputs();
            Changed();
            plan.DisplayApproachChange(changed, restored: arm is null, departure);
        };
        plan.MajorLaneCountChanged += twoLanes =>
        {
            if (!IsStop || twoLaneMajor == twoLanes || !EndTrafficEdit()) return;
            twoLaneMajor = twoLanes;
            UpdateInputs();
            Changed();
            UpdateTitle($"주도로 양방향 편도 기본 차로 · {(twoLanes ? "2차로 (2×1)" : "1차로 (1×1)")}");
        };
        plan.AdditionalLanesChanged += (approach, count) =>
        {
            if (!EndTrafficEdit()) return;
            additionalLanes[(int)approach] = count;
            SelectApproach(approach);
            RefreshApproachEditor();
            Changed();
            UpdateTitle(count > 0 ? "추가 차로 · 도면 표시 전용" : "차로 구성 변경");
        };
        plan.MarkingsChanged += ApplyApproachMarkings;
        plan.LanePlanChanged += (approach, layout) =>
        {
            var row = traffic.Rows[(int)approach];
            if (!IsStop || !row.Visible || !EndTrafficEdit()) return;
            customLaneMarkings[(int)approach] = null;
            SelectApproach(approach);
            row.Cells[1].Value = LaneLabels[(int)layout];
            RefreshApproachEditor();
            Changed();
        };
        var calculate = runCommand = AnalysisRunButton.For(this, () => analysisGeneration, Guard,
            ReadInput, input => (Input: input, Result: UnsignalizedAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result));
        calculate.ToolTipText = "F5";
        var sample = AnalysisToolbarRenderer.HandbookExamples();
        for (var number = 1; number <= 3; number++)
        {
            var selected = number;
            sample.DropDownItems.Add(UnsignalizedExamples.Load(number).Name, null, (_, _) =>
            {
                if (!ConfirmLeave()) return;
                LoadInput(UnsignalizedExamples.Load(selected), null, false);
            });
        }
        export.Click += (_, _) => Export();
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        var batch = new ToolStripButton("일괄 분석");
        batch.Click += async (_, _) => await RunBatch(batch);
        batch.ToolTipText = "폴더 안의 비신호교차로 파일을 모두 분석합니다.";
        toolbar.Items.AddRange([Command("새 분석", () => NewProject()), Command("파일 열기", () => Open()),
            Command("저장", () => Save()), Command("다른 이름으로 저장", () => Save(true)),
            new ToolStripSeparator(), sample, calculate, Command(Program.ConvertKhcsCommand, ExportKhcs), export, batch]);
        foreach (ToolStripItem item in toolbar.Items)
            if (item is ToolStripButton) { item.Padding = new Padding(8, 4, 8, 4); item.Margin = new Padding(4); }

        specialInputs = SpecialInputCard.BuildWithToolTips(Font, [
            (majorRight, "양방향정지에서 주도로에 우회전 전용차로가 있으면 켜세요."),
            (minorRight, "양방향정지에서 부도로 우회전 반경이 넓거나 우회전 차량이 정지·양보 통제를 받으면 켜세요."),
        ], inputTips);
        tabs.TabPages.Add(new TabPage("입력") { Controls = { BuildInput() } });
        BuildResults();
        tabs.TabPages.Add(resultPage);
        var statusStrip = new StatusStrip { Dock = DockStyle.Fill };
        statusStrip.Items.Add(status);
        var layout = Stack();
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "비신호교차로 · 2026 도로용량편람 제10장", AutoSize = true,
            Font = new Font(Font, FontStyle.Bold), Padding = new Padding(8) });
        layout.Controls.Add(toolbar);
        layout.Controls.Add(tabs);
        layout.Controls.Add(statusStrip);
        Controls.Add(layout);

        name.TextChanged += (_, _) => Changed();
        foreach (var field in new[] { majorWidth, majorShoulder, majorSpeed, minorWidth, minorShoulder, minorSpeed })
            field.TextChanged += (_, _) => Changed();
        hours.TextChanged += (_, _) =>
        {
            if (formattingHours) return;
            exactHoursText = null;
            Changed();
        };
        hours.Enter += (_, _) =>
        {
            if (exactHoursText is { } exact && TryReadHours(exact, out var value) &&
                TryReadHours(hours.Text, out var displayed) && value != displayed)
                DisplayHours(exact);
        };
        hours.Leave += (_, _) => FormatHours(exactHoursText ?? hours.Text);
        surveyDate.TextChanged += (_, _) => Changed();
        surveyTime.TextChanged += (_, _) => Changed();
        majorRight.CheckedChanged += (_, _) =>
        {
            if (!loading) RefreshApproachEditor();
            Changed();
        };
        minorRight.CheckedChanged += (_, _) => Changed();
        twoWayStop.CheckedChanged += (_, _) =>
        {
            var previousAxis = IsStop ? plan.AnalyzedMajorAxis?.Invoke() : currentAxis;
            UpdateInputs();
            Changed();
            if (!loading) plan.TransitionMajorAxisVisibility(previousAxis, IsStop ? currentAxis : null);
        };
        traffic.CellValueChanged += (_, _) =>
        {
            if (!loading && !syncingApproach) RefreshApproachEditor();
            Changed();
        };
        traffic.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (traffic.IsCurrentCellDirty && traffic.CurrentCell is DataGridViewComboBoxCell)
                traffic.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        traffic.DataError += (_, e) => { e.ThrowException = false; };
        LoadInput(NewInput(), null, false);
        if (!string.IsNullOrEmpty(startupPath)) Shown += (_, _) => Open(startupPath);
    }

    private bool IsStop => twoWayStop.Checked;

    private Control BuildInput()
    {
        traffic.Columns.Add("direction", "접근로");
        traffic.Columns[0].ReadOnly = true;
        var lanes = new DataGridViewComboBoxColumn { HeaderText = "차로 구성", MinimumWidth = 128, FlatStyle = FlatStyle.Flat };
        lanes.Items.AddRange(LaneLabels);
        traffic.Columns.Add(lanes);
        foreach (var turn in Turns)
        {
            var title = UnsignalizedAnalysis.TurnName(turn);
            traffic.Columns.Add($"{turn}Light", $"{title}\n소형");
            traffic.Columns.Add($"{turn}Heavy", $"{title}\n대형");
        }
        foreach (var approach in Approaches)
            traffic.Rows.Add(IntersectionPlan.ApproachLabel(approach), LaneLabels[0], 0, 0, 0, 0, 0, 0);

        var fields = Stack();
        fields.Dock = DockStyle.Top;
        fields.AutoSize = true;
        fields.Padding = new Padding(8, 8, 0, 4);
        fields.Controls.Add(new ReferenceField("교차로명", name, 0));
        var survey = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty,
        };
        survey.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        survey.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        survey.Controls.Add(new ReferenceField("조사일자", surveyDate, 1), 0, 0);
        survey.Controls.Add(new ReferenceField("분석시간대", surveyTime, 2), 1, 0);
        fields.Controls.Add(survey);
        fields.Controls.Add(Caption("운영 유형"));

        var modes = new TableLayoutPanel
        {
            AccessibleName = "운영 유형", AccessibleRole = AccessibleRole.Grouping,
            ColumnCount = 2, RowCount = 1, Dock = DockStyle.Top, Height = DesktopTheme.Px(this, JunctionInputLayout.AnalysisChoiceHeight), Margin = new Padding(0, 0, 4, 8),
        };
        modes.DpiChangedAfterParent += (_, _) => modes.Height = DesktopTheme.Px(modes, JunctionInputLayout.AnalysisChoiceHeight);
        modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        modes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        modes.Controls.Add(twoWayStop, 0, 0);
        modes.Controls.Add(uncontrolled, 1, 0);
        fields.Controls.Add(modes);
        fields.Controls.Add(new ReferenceField("분석시간 (시간)", hours, 3));

        specialInputs.Margin = new Padding(0, 0, 16, 0);
        fields.Controls.Add(specialInputs);

        inputTips.SetToolTip(surveyDate.TextInput, "날짜를 입력하거나 달력에서 선택하세요. 조사일시가 없으면 날짜와 시간대를 모두 비워 둘 수 있습니다.");
        inputTips.SetToolTip(surveyTime, "조사 시작 시각을 선택하거나 HH:mm 형식으로 입력하세요. 시간을 모르면 비워 둘 수 있습니다.");
        inputTips.SetToolTip(hours, "기본값은 1.00시간입니다. 공란이나 0도 운영지체 계산에 1.00시간을 적용합니다.");
        var top = JunctionInputLayout.Columns(fields, plan, 42);
        top.Margin = new Padding(4);

        var layout = Stack();
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Dock = DockStyle.Top;
        layout.AutoSize = true;
        // One left line for the cards and the caption between them.
        trafficCaption.Margin = new Padding(12, trafficCaption.Margin.Top, 0, trafficCaption.Margin.Bottom);
        layout.Controls.Add(top);
        layout.Controls.Add(trafficCaption);
        layout.Controls.Add(BuildApproachEditor());
        layout.Controls.Add(BuildRoadGeometry());
        // Keep the backing grid in the input tree without giving it its own scroll host.
        traffic.Dock = DockStyle.Top;
        traffic.ScrollBars = ScrollBars.None;
        traffic.Visible = false;
        layout.Controls.Add(traffic);
        return new Panel { Name = "unsignalizedInputScroll", Dock = DockStyle.Fill, AutoScroll = true, Controls = { layout } };
    }

    private Control BuildRoadGeometry()
    {
        var fields = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Top, Padding = new Padding(8) };
        for (var column = 0; column < fields.ColumnCount; column++)
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / fields.ColumnCount));
        AddRoad("주도로", 0, majorWidth, majorShoulder, majorSpeed);
        AddRoad("부도로", 2, minorWidth, minorShoulder, minorSpeed);
        var note = Caption("도로 제원은 KHCS 파일 교환에 사용합니다. 양방향정지의 상충교통량 계산에는 차로 구성과 우회전 조건이 적용됩니다.");
        note.Margin = new Padding(0, 8, 0, 16);
        fields.Controls.Add(note, 0, 4);
        fields.SetColumnSpan(note, fields.ColumnCount);
        return new RoundedGroupBox
        {
            Text = "도로 제원", Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(14, 0, 8, 8),
            Controls = { fields },
        };

        void AddRoad(string road, int row, TextBox width, TextBox shoulder, TextBox speed)
        {
            var heading = Caption(road);
            fields.Controls.Add(heading, 0, row);
            fields.SetColumnSpan(heading, fields.ColumnCount);
            fields.Controls.Add(new ReferenceField($"{road} 차로폭 (m)", width, row * 3), 0, row + 1);
            fields.Controls.Add(new ReferenceField($"{road} 길어깨 폭 (m)", shoulder, row * 3 + 1), 1, row + 1);
            fields.Controls.Add(new ReferenceField($"{road} 속도 (km/h)", speed, row * 3 + 2), 2, row + 1);
        }
    }

    private void BuildResults()
    {
        Columns(movements, "접근로", "이동류", "관측 (대/시)", "보정 (pcph)", "상충 (pcph)", "임계간격 (초)",
            "추종시간 (초)", "잠재용량 (pcph)", "저항계수", "이동용량 (pcph)", "이동류 지체 (초/대)", "서비스수준", "우선순위 유형", "수요/잠재용량", "적용 저항계수");
        movements.ShowCellToolTips = true;
        movements.Dock = DockStyle.Top;
        movements.KeepCompactColumns = true;
        movements.ScrollBars = ScrollBars.Horizontal;
        movements.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        var resistance = movements.Columns[^1];
        resistance.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        resistance.DefaultCellStyle.WrapMode = DataGridViewTriState.False;

        var fitPending = false;
        void QueueMovementFit()
        {
            if (fitPending || !movements.IsHandleCreated || !movements.Visible || movements.IsDisposed) return;
            fitPending = true;
            movements.BeginInvoke(() =>
            {
                try
                {
                    if (!movements.IsDisposed && movements.Visible) FitMovements();
                }
                finally { fitPending = false; }
            });
        }

        void FitMovements()
        {
            var columns = movements.Columns.Cast<DataGridViewColumn>().Where(column => column.Visible).ToArray();
            if (columns.Length == 0) return;
            var border = movements.BorderStyle switch
            {
                BorderStyle.FixedSingle => 2 * SystemInformation.BorderSize.Width,
                BorderStyle.Fixed3D => 2 * SystemInformation.Border3DSize.Width,
                _ => 0,
            };
            var vertical = movements.Controls.OfType<VScrollBar>().FirstOrDefault(bar => bar.Visible)?.Width ?? 0;
            var rowHeader = movements.RowHeadersVisible ? movements.RowHeadersWidth : 0;
            var available = Math.Max(0, Math.Min(movements.ClientSize.Width, movements.DisplayRectangle.Width) -
                border - rowHeader - vertical);
            var minimum = DesktopTheme.Px(movements, DesktopTheme.ControlHeight + DesktopTheme.Space8);
            var resistanceMinimum = DesktopTheme.Px(movements, DesktopTheme.ControlHeight);
            var fixedWidth = Math.Max(minimum, available / columns.Length);
            var wantedWidth = 0;
            foreach (var column in columns)
            {
                var isResistance = column == resistance;
                var columnMinimum = isResistance ? resistanceMinimum : minimum;
                if (column.MinimumWidth != columnMinimum) column.MinimumWidth = columnMinimum;
                if (!isResistance && column.Width != fixedWidth) column.Width = fixedWidth;
                // The Fill column gets the remainder, down to its minimum.
                wantedWidth += isResistance ? resistanceMinimum : fixedWidth;
            }

            var height = movements.ColumnHeadersHeight + movements.Rows.GetRowsHeight(DataGridViewElementStates.Visible) +
                (wantedWidth > available ? SystemInformation.HorizontalScrollBarHeight : 0) + DesktopTheme.Px(movements, DesktopTheme.Space4);
            if (movements.Height != height) movements.Height = height;
        }

        movements.HandleCreated += (_, _) => QueueMovementFit();
        movements.VisibleChanged += (_, _) => QueueMovementFit();
        movements.ClientSizeChanged += (_, _) => QueueMovementFit();
        movements.DpiChangedAfterParent += (_, _) => QueueMovementFit();
        // The shared numeric sizing pass can raise a minimum after the values are loaded.
        movements.ColumnMinimumWidthChanged += (_, _) => QueueMovementFit();
        movements.ColumnHeadersHeightChanged += (_, _) => QueueMovementFit();
        movements.RowHeightChanged += (_, _) => QueueMovementFit();
        movements.RowsAdded += (_, _) => QueueMovementFit();
        movements.RowsRemoved += (_, _) => QueueMovementFit();

        void FitNotice()
        {
            var inset = DesktopTheme.Px(resultDetails, DesktopTheme.Space8);
            var width = Math.Max(1, resultDetails.DisplayRectangle.Width);
            resultNotice.Padding = new Padding(inset, inset, inset, 2 * inset);
            var maximum = new Size(width, 0);
            if (resultNotice.MaximumSize != maximum) resultNotice.MaximumSize = maximum;
        }
        resultDetails.ClientSizeChanged += (_, _) => FitNotice();
        resultDetails.DpiChangedAfterParent += (_, _) => FitNotice();
        // WinForms docks top controls in reverse collection order.
        resultDetails.Controls.AddRange([resultNotice, movements]);
        FitNotice();
        resultOverview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        resultSummary.Controls.AddRange([resultOverview, resultDetails]);
        resultScroll.Controls.Add(resultSummary);
        resultSummary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        void FitSummary()
        {
            var width = Math.Max(1, resultPage.ClientSize.Width - resultScroll.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
            var limit = new Size(width, 0);
            if (resultSummary.MaximumSize == limit) return;
            resultSummary.MaximumSize = resultSummary.MinimumSize = limit;
        }
        resultPage.ClientSizeChanged += (_, _) => FitSummary();
        resultPage.VisibleChanged += (_, _) => { if (resultPage.Visible) FitSummary(); };
        CalculationDialog.Bind(movements, (row, column) =>
        {
            if (analyzedInput is { } input && result is { } analysis && row < analysis.Movements.Length)
                CalculationDialog.Show(this, MovementExplanation(input, analysis, analysis.Movements[row], column));
        });
        resultPage.Controls.AddRange([resultScroll, resultPrompt]);
    }

    private void UpdateInputs()
    {
        majorRight.Enabled = minorRight.Enabled = hours.Enabled = IsStop;
        specialInputs.SetDimmed(!IsStop);
        if (traffic.CurrentCell is { } cell &&
            (cell.RowIndex == (int?)missingArm || !IsStop && cell.ColumnIndex == 1))
            traffic.CurrentCell = null;
        foreach (var approach in Approaches)
        {
            var row = traffic.Rows[(int)approach];
            row.Visible = approach != missingArm;
            row.Cells[1].ReadOnly = !IsStop;
            foreach (var turn in Turns)
            {
                var disabled = UnsignalizedInput.Exit(approach, turn) == missingArm;
                var index = 2 + 2 * (int)turn;
                for (var column = index; column <= index + 1; column++)
                    SetTrafficCellEnabled(row.Cells[column], !disabled);
            }
        }
        traffic.Columns[1].Visible = IsStop;
        RefreshApproachTabs();
        plan.Invalidate();
    }

    private static void SetTrafficCellEnabled(DataGridViewCell cell, bool enabled)
    {
        cell.ReadOnly = !enabled;
        cell.Style.BackColor = enabled ? SystemColors.Window
            : DesktopTheme.CustomColors ? DesktopTheme.DisabledFill : SystemColors.Control;
        cell.Style.ForeColor = enabled ? SystemColors.WindowText
            : DesktopTheme.CustomColors ? DesktopTheme.DisabledText : SystemColors.GrayText;
    }

    private void LoadInput(UnsignalizedInput input, string? savedPath, bool imported)
    {
        loading = true;
        try
        {
            resultTableValues.Clear();
            path = savedPath;
            name.Text = input.Name;
            surveyDate.SetDate(input.SurveyedAt is { } surveyed ? DateOnly.FromDateTime(surveyed) : input.SurveyDate);
            surveyTime.Text = SurveyTimeEditor.Display(input.SurveyedAt is { } surveyedAt ? TimeOnly.FromDateTime(surveyedAt) : null);
            (input.Control == ControlType.TwoWayStop ? twoWayStop : uncontrolled).Checked = true;
            missingArm = input.Missing;
            currentAxis = input.Major;
            twoLaneMajor = input.TwoLaneMajor;
            FormatHours(input.HoursBlank && input.Hours == 0 ? "" : input.Hours.ToString("R", CultureInfo.CurrentCulture));
            majorRight.Checked = input.MajorRightTurnLane;
            minorRight.Checked = input.MinorExemptRightTurn;
            var geometry = input.KhcsGeometry ?? new UnsignalizedKhcsGeometry();
            majorWidth.Text = geometry.MajorWidth;
            majorShoulder.Text = geometry.MajorShoulder;
            majorSpeed.Text = geometry.MajorSpeed;
            minorWidth.Text = geometry.MinorWidth;
            minorShoulder.Text = geometry.MinorShoulder;
            minorSpeed.Text = geometry.MinorSpeed;
            foreach (var approach in Approaches)
            {
                var cells = traffic.Rows[(int)approach].Cells;
                var item = input.Approaches[(int)approach];
                additionalLanes[(int)approach] = item.AdditionalLanes;
                customLaneMarkings[(int)approach] = item.CustomLaneMarkings;
                cells[1].Value = LaneLabels[(int)item.Lanes];
                foreach (var turn in Turns)
                {
                    var position = 2 + (int)turn * 2;
                    var volume = item.For(turn);
                    cells[position].Value = volume.Light;
                    cells[position + 1].Value = volume.Heavy;
                }
                legacyRightmostThrough[(int)approach] = item.RightmostThrough;
            }
            ClearResult();
            UpdateInputs();
            dirty = imported;
            tabs.SelectedIndex = 0;
            UpdateTitle(imported ? "공식 파일 가져오기 완료 · 새 .khca26 파일로 저장할 수 있습니다." : "입력값을 확인하고 분석을 실행하세요.");
        }
        finally { loading = false; }
    }

    private static bool TryReadHours(string text, out double duration) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out duration) &&
        double.IsFinite(duration) && duration >= 0;

    private void FormatHours(string text)
    {
        exactHoursText = text;
        DisplayHours(TryReadHours(text, out var duration) ? duration.ToString("0.00", CultureInfo.CurrentCulture) : text);
    }

    private void DisplayHours(string text)
    {
        formattingHours = true;
        try { hours.Text = text; }
        finally { formattingHours = false; }
    }

    private UnsignalizedInput ReadInput()
    {
        if (!EndTrafficEdit()) throw new InvalidDataException("교통량 입력값을 확인하세요.");
        var records = new ApproachInput[4];
        foreach (var approach in Approaches)
        {
            var cells = traffic.Rows[(int)approach].Cells;
            int? Read(int column)
            {
                var text = Convert.ToString(cells[column].Value);
                if (string.IsNullOrWhiteSpace(text)) return null;
                if (int.TryParse(text, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) && value >= 0)
                    return value;
                throw new InvalidDataException($"{UnsignalizedAnalysis.ApproachName(approach)}측 {traffic.Columns[column].HeaderText.Replace('\n', ' ')} 교통량에 0 이상의 정수를 입력하세요.");
            }
            Traffic Volume(Turn turn)
            {
                var index = 2 + 2 * (int)turn;
                return new Traffic(Read(index) ?? 0, Read(index + 1) ?? 0);
            }
            var lane = Array.IndexOf(LaneLabels, cells[1].Value as string);
            records[(int)approach] = new ApproachInput((LanePlan)Math.Max(0, lane), Volume(Turn.Left), Volume(Turn.Through), Volume(Turn.Right))
            {
                RightmostThrough = legacyRightmostThrough[(int)approach],
                AdditionalLanes = additionalLanes[(int)approach],
                CustomLaneMarkings = customLaneMarkings[(int)approach],
            };
        }
        var geometry = new UnsignalizedKhcsGeometry(GeometryValue(majorWidth), GeometryValue(majorShoulder), GeometryValue(majorSpeed),
            GeometryValue(minorWidth), GeometryValue(minorShoulder), GeometryValue(minorSpeed));
        var hoursText = exactHoursText ?? hours.Text;
        var hoursBlank = string.IsNullOrWhiteSpace(hoursText);
        var duration = 0d;
        if (!hoursBlank && !TryReadHours(hoursText, out duration))
            throw new InvalidDataException("분석시간(시간)에 0 이상인 숫자를 입력하세요.");
        DateOnly? day = null;
        if (!string.IsNullOrWhiteSpace(surveyDate.Text))
        {
            if (!surveyDate.TryGetDate(out var date))
                throw new InvalidDataException("조사일자를 YYYY-MM-DD 형식으로 입력하거나 달력에서 선택하세요.");
            day = date;
        }
        DateTime? survey = null;
        if (!string.IsNullOrWhiteSpace(surveyTime.Text))
        {
            if (day is not { } surveyDay) throw new InvalidDataException("분석시간대를 입력하려면 조사일자도 입력하세요.");
            if (!SurveyTimeEditor.TryReadStart(surveyTime.Text, out var time))
                throw new InvalidDataException("분석시간대는 HH:mm~HH:mm 형식의 1시간 구간이어야 합니다.");
            survey = surveyDay.ToDateTime(time);
        }
        return new UnsignalizedInput(name.Text, IsStop ? ControlType.TwoWayStop : ControlType.Uncontrolled, missingArm, currentAxis, twoLaneMajor,
            majorRight.Checked, minorRight.Checked, duration, records)
        {
            KhcsGeometry = geometry == new UnsignalizedKhcsGeometry() ? null : geometry,
            HoursBlank = hoursBlank,
            SurveyedAt = survey,
            SurveyDate = survey.HasValue ? null : day,
        };

        static string GeometryValue(TextBox field)
        {
            var text = field.Text.Trim();
            var separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
            return separator == "." ? text : text.Replace(separator, ".", StringComparison.Ordinal);
        }
    }

    private void ShowResult(UnsignalizedInput input, UnsignalizedResult calculation)
    {
        ClearResult();
        result = calculation;
        analyzedInput = input;
        analyzedAt = DateTime.Now;
        plan.Invalidate();
        (string Label, string Value)[] summary = IsStop
            ? [("전체 관측 교통량 (대/시)", result.Observed.ToString("N0")),
                ("평균운영지체 d (초/대)", UnsignalizedAnalysisSheet.DelayDisplay(result.WorstDelay, result.Grade)),
                ("서비스수준", result.Grade ?? NotCalculated),
                ("보정교통량 (pcph)", Number(result.Adjusted))]
            : [("보정교통량 (pcph)", Number(result.Adjusted)),
                ("주도로 비율 (%)", Number(result.MajorShare * 100)),
                ("교통량 기준 서비스수준", result.Grade ?? NotCalculated),
                ("상충횟수 (회/시)", ResultNumber.Format(result.Conflicts, 1, ResultMeasure.LowerInclusive)),
                ("전체 관측 교통량 (대/시)", result.Observed.ToString("N0"))];
        resultOverview.Controls.Add(new KeyFigures(summary)
        {
            PlainCardSpacing = true, Margin = new Padding(3, 0, 3, 16),
            OpenCalculation = index => CalculationDialog.Show(this, IntersectionExplanation(input, calculation, summary[index].Label)),
        });
        var notes = new List<string> { IsStop || result.MajorShare is not null
            ? $"보정교통량 {Number(result.Adjusted)} pcph · 주도로 {AxisLabels[(int)result.Major]}."
            : result.Adjusted == 0 ? "교통량이 없어 지체와 서비스수준을 미산정으로 표시합니다."
            : $"보정교통량 {Number(result.Adjusted)} pcph · 주도로 미산정." };
        if (IsStop)
        {
            notes.Add("서비스수준은 평균운영지체 d가 가장 큰 차로를 기준으로 판정합니다.");
        }
        if (result.MajorShare is { } share)
            notes.Add($"주도로 보정교통량 {Number(result.MajorVolume)} pcph · 주도로 비율 {Number(share * 100)} % · 상충계수 {result.ConflictCoefficient:0.0000} · 상충횟수 기준 등급 {result.ConflictGrade}.");
        if (UnsignalizedExamples.Comparison(input) is { } comparison) notes.Add(comparison);
        notes.AddRange(result.Notices);
        var volume = $"{result.Observed:N0}\n보정 {Number(result.Adjusted)} pcph";
        if (IsStop)
        {
            var worst = result.LaneGroups.MaxBy(group => group.Delay);
            AddExplainedResult("교차로 요약",
                ["교통량 (대/시)", "지체가 가장 큰 차로", "평균운영지체 d (초/대)", "교통량 가중 운영지체 (참고)", "서비스수준"],
                [[volume, worst is null ? NotCalculated : GroupLabel(worst),
                    UnsignalizedAnalysisSheet.DelayDisplay(result.WorstDelay, result.Grade), Number(result.WeightedDelay), result.Grade ?? NotCalculated]],
                (_, column) => IntersectionExplanation(input, calculation, column));
            AddExplainedResult("접근로·배분된 차로별 결과", LaneGroupHeaders, LaneGroupRows(result).ToArray(),
                (row, column) => GroupExplanation(input, calculation, calculation.LaneGroups[row], column), wrapColumn: 1);
        }
        else
        {
            resultTableValues.Remove("접근로·배분된 차로별 결과");
            AddExplainedResult("교차로 요약",
                ["교통량 (대/시)", "주도로 비율 (%)", "상충횟수 (회/시)", "교통량 기준 서비스수준"],
                [[volume, Number(result.MajorShare * 100), ResultNumber.Format(result.Conflicts, 1, ResultMeasure.LowerInclusive), result.Grade ?? NotCalculated]],
                (_, column) => IntersectionExplanation(input, calculation, column));
        }
        for (var i = 4; i < movements.ColumnCount; i++) movements.Columns[i].Visible = IsStop;
        resultNotice.Text = string.Join(Environment.NewLine + Environment.NewLine, notes);
        foreach (var movement in result.Movements)
        {
            var missing = !IsStop || UnsignalizedAnalysis.IsMajor(movement.Source, result.Major) && movement.Turn != Turn.Left
                ? "—" : NotCalculated;
            var row = movements.Rows.Add(IntersectionPlan.ApproachLabel(movement.Source), UnsignalizedAnalysis.TurnName(movement.Turn),
                movement.Demand.Observed, Number(movement.Demand.Adjusted), Number(movement.Conflict, missing), Number(movement.Critical, missing),
                Number(movement.FollowUp, missing), Number(movement.Potential, missing), movement.Impedance?.ToString("0.000") ?? missing,
                ResultNumber.Format(movement.Capacity, 1, ResultMeasure.Supply), UnsignalizedAnalysisSheet.DelayDisplay(movement.Delay, movement.Grade, missing), movement.Grade ?? missing,
                movement.PriorityType?.ToString() ?? missing, movement.PotentialDemandRatio?.ToString("0.000") ?? missing,
                movement.PriorityType.HasValue ? UnsignalizedAnalysisSheet.ResistanceText(result, movement) : missing);
            var resistance = movements.Rows[row].Cells[^1];
            if (movement.PriorityType.HasValue) resistance.ToolTipText = (string?)resistance.Value;
        }
        AnalysisPresentation.Publish(this, "2026 도로용량편람", summary);
        resultPrompt.Hide();
        resultScroll.Show();
        tabs.SelectedTab = resultPage;
        resultScroll.AutoScrollPosition = Point.Empty;
        export.Enabled = true;
        UpdateTitle("분석 완료");
    }

    private void ClearResult()
    {
        analysisGeneration++;
        result = null;
        analyzedInput = null;
        plan.Invalidate();
        export.Enabled = false;
        AnalysisPresentation.Clear(this);
        while (resultOverview.Controls.Count > 0) resultOverview.Controls[0].Dispose();
        resultNotice.Text = "";
        movements.Rows.Clear();
        resultScroll.Hide();
        resultPrompt.Show();
    }

    private void Changed()
    {
        if (loading) return;
        if (result is not null) ClearResult();
        else analysisGeneration++;
        dirty = true;
        UpdateTitle("입력 변경 · 분석 실행으로 결과를 갱신할 수 있습니다.");
    }

    private void UpdateTitle(string message)
    {
        var document = path is null ? name.Text.Trim() : Path.GetFileName(path);
        Text = $"비신호교차로 · {Program.ProductName}{(document.Length > 0 ? $" · {document}" : "")}{(dirty ? " *" : "")}";
        status.Text = message;
    }

    private static UnsignalizedInput NewInput() => UnsignalizedInput.Empty() with
    {
        SurveyedAt = DateTime.Today,
        SurveyDate = DateOnly.FromDateTime(DateTime.Today),
    };

    private void NewProject()
    {
        if (ConfirmLeave()) LoadInput(NewInput(), null, false);
    }

    internal void Open(string? requested = null)
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        Guard(() =>
        {
            if (windows is not null && RoundaboutFiles.IsRoundabout(file)) { windows.ShowRoundabout(file); return; }
            if (windows is not null && BicycleFiles.IsBicycle(file)) { windows.ShowBicycle(file); return; }
            if (windows is not null && TransitFiles.IsTransit(file)) { windows.ShowTransit(file); return; }
            if (windows is not null && PedestrianFiles.IsPedestrian(file)) { windows.ShowPedestrian(file); return; }
            if (windows is not null && ArterialFiles.IsArterial(file)) { windows.ShowArterial(file); return; }
            if (windows is not null && DiamondFiles.IsDiamond(file)) { windows.ShowDiamond(file); return; }
            if (windows is not null && SignalFiles.IsSignal(file)) { windows.ShowSignal(file); return; }
            if (windows is not null && TwoLaneFiles.IsTwoLane(file)) { windows.ShowTwoLane(file); return; }
            if (windows is not null && MultilaneFiles.IsMultilane(file)) { windows.ShowMultilane(file); return; }
            if (windows is not null && CorridorFiles.IsCorridor(file)) { windows.ShowCorridor(file); return; }
            if (windows is not null && WeavingFiles.IsWeaving(file)) { windows.ShowWeaving(file); return; }
            if (windows is not null && ConnectorFiles.IsConnector(file))
            {
                windows.ShowConnector(file);
                return;
            }
            if (windows is not null && HighwayFiles.IsHighway(file))
            {
                windows.ShowHighway(file);
                return;
            }
            if (!ConfirmLeave()) return;
            var imported = string.Equals(Path.GetExtension(file), ".khcs", StringComparison.OrdinalIgnoreCase);
            LoadInput(UnsignalizedFiles.Read(file), imported ? null : file, imported);
            RecentFiles.AddOpened(file);
            if (imported) status.Text = $"{Path.GetFileName(file)} 가져오기 완료 · 새 .khca26 파일로 저장할 수 있습니다.";
        });
    }

    private bool Save(bool saveAs = false)
    {
        var destination = path;
        var chooseFolder = false;
        if (saveAs || destination is null)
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
            UnsignalizedFiles.Write(destination, ReadInput());
            path = destination;
            if (chooseFolder) SaveLocation.RememberFile(destination);
            RecentFiles.Add(destination);
            dirty = false;
            UpdateTitle(migration + "저장 완료");
        });
    }

    private bool ConfirmLeave() => !dirty || AppMessage.AskToSaveChanges(this) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private Task RunBatch(ToolStripItem command) => AnalysisBatchCommand.Run<UnsignalizedInput, UnsignalizedResult>(
        this, command, "비신호교차로", UnsignalizedBatch.Files,
        (folder, files, progress, cancellation) => UnsignalizedBatch.Run(folder,
            files: files, progress: progress, cancellation: cancellation),
        text => status.Text = text,
        items => (Parent?.FindForm() as WorkspaceWindow)?.SetBatchResults(this,
            items.Where(item => item.Result is not null && item.Input is not null).Select(item =>
            {
                var result = item.Result!;
                var title = string.IsNullOrWhiteSpace(item.Input!.Name) ? Path.GetFileNameWithoutExtension(item.File) : item.Input.Name;
                return (item.File, title, result.Grade, new[]
                {
                    ("보정교통량 (pcph)", Number(result.Adjusted)),
                    item.Input.Control == ControlType.TwoWayStop
                        ? ("평균운영지체 d (초/대)", UnsignalizedAnalysisSheet.DelayDisplay(result.WorstDelay, result.Grade))
                        : ("상충횟수 (회/시)", ResultNumber.Format(result.Conflicts, 1, ResultMeasure.LowerInclusive)),
                });
            })));

    private void ExportKhcs()
    {
        Guard(() =>
        {
            var input = ReadInput();
            UnsignalizedFiles.CheckKhcsLaneCounts(input);
            input.Validate();
            var omitted = new List<string>();
            if (input.SurveyedAt.HasValue || input.SurveyDate.HasValue) omitted.Add("조사일시");
            if (omitted.Count > 0 && AppMessage.Show(this,
                    $"KHCS 파일 형식에 저장할 수 없는 항목은 .khca26 프로젝트에 보관할 수 있습니다. 다음 항목을 제외하고 내보낼까요?\n\n{string.Join("· ", omitted)}",
                    Program.ConvertKhcsCommand, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
                return;
            using var dialog = Program.CreateKhcsExportDialog(this, path);
            dialog.Filter = "2026 KHCS 분석 프로젝트|*.khcs";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            UnsignalizedFiles.WriteOfficial(dialog.FileName, input);
            SaveLocation.RememberFile(dialog.FileName);
            var message = omitted.Count > 0 ? $"KHCS 파일 변환 완료 · {string.Join("· ", omitted)} 제외" : "KHCS 파일 변환 완료";
            if (UnsignalizedFiles.KhcsGeometryNotice(input) is { } geometryNotice) message += " · " + geometryNotice;
            UpdateTitle(message);
        });
    }

    public AnalysisSheet BuildAnalysisSheet()
    {
        var input = ReadInput();
        return UnsignalizedAnalysisSheet.Build(input,
            result ?? throw new InvalidDataException("분석을 실행한 뒤 분석지를 내보내세요."), analyzedAt);
    }

    private void Export()
    {
        if (result is null) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        Guard(() =>
        {
            using var output = AnalysisCsv.Open(dialog.FileName);
            output.WriteLine("편람,2026");
            output.WriteLine("계산 기준,2026 도로용량편람");
            output.WriteLine($"전체 관측 교통량 (대/시),{result.Observed}");
            output.WriteLine($"보정교통량 (pcph),{Csv(Number(result.Adjusted))}");
            output.WriteLine($"평균운영지체 d (초/대),{Csv(UnsignalizedAnalysisSheet.DelayDisplay(result.WorstDelay, result.Grade))}");
            output.WriteLine($"상충횟수 (회/시),{Csv(ResultNumber.Format(result.Conflicts, 1, ResultMeasure.LowerInclusive))}");
            if (result.MajorShare is { } share)
            {
                output.WriteLine($"주도로 비율 (%),{Csv(Number(share * 100))}");
                output.WriteLine($"상충계수,{result.ConflictCoefficient!.Value.ToString("0.0000", CultureInfo.InvariantCulture)}");
                output.WriteLine($"상충횟수 기준 서비스수준,{result.ConflictGrade}");
            }
            output.WriteLine($"서비스수준,{result.Grade}");
            output.WriteLine();
            WriteRow(LaneGroupHeaders);
            foreach (var row in LaneGroupRows(result)) WriteRow(row);
            output.WriteLine();
            WriteRow(movements.Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText));
            foreach (DataGridViewRow row in movements.Rows)
                WriteRow(row.Cells.Cast<DataGridViewCell>().Select(cell => cell.Value?.ToString() ?? ""));
            output.WriteLine();

            void WriteRow(IEnumerable<string> values) => AnalysisCsv.WriteRow(output, values);
            SaveLocation.RememberFile(dialog.FileName);
            UpdateTitle("결과 CSV 저장 완료");
        });
    }

    private bool Guard(Action action)
    {
        try { action(); return true; }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException or DecoderFallbackException)
        {
            AppMessage.Show(this, error.Message, Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
        HandleShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);

    internal bool HandleShortcut(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5: runCommand.PerformClick(); return true;
            case Keys.Control | Keys.N:
                if (Parent?.FindForm() is WorkspaceWindow workspace) workspace.NewDocument();
                else NewProject();
                return true;
            case Keys.Control | Keys.O:
                if (Parent?.FindForm() is WorkspaceWindow host) host.OpenDocument();
                else Open();
                return true;
            case Keys.Control | Keys.S: Save(); return true;
            case Keys.Control | Keys.Shift | Keys.S: Save(true); return true;
            default: return false;
        }
    }

    private static IEnumerable<string[]> LaneGroupRows(UnsignalizedResult analysis) =>
        analysis.LaneGroups.Select(group => new[]
        {
            IntersectionPlan.ApproachLabel(group.Source),
            string.Join("·", group.Turns.Select(UnsignalizedAnalysis.TurnName)) +
                (group.Delay == analysis.WorstDelay ? " (판정 기준)" : ""),
            Number(group.Demand), ResultNumber.Format(group.Capacity, 1, ResultMeasure.Supply), ResultNumber.Format(group.ReserveCapacity, 1, ResultMeasure.Supply), UnsignalizedAnalysisSheet.DelayDisplay(group.Delay, group.Grade), group.Grade,
        });

    private static string Csv(string value) => AnalysisCsv.Quote(value);
    private static ToolStripButton Command(string title, Action action)
    {
        var button = new ToolStripButton(title);
        button.Click += (_, _) => action();
        return button;
    }
    private static ComboBox Select(params string[] options)
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        box.Items.AddRange(options);
        return box;
    }
    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Padding = new Padding(0, 4, 4, 4) };
    private static TableLayoutPanel Stack() => new() { Dock = DockStyle.Fill, ColumnCount = 1, GrowStyle = TableLayoutPanelGrowStyle.AddRows };
    private static PresentationGrid Grid(bool readOnly = true) => new()
    {
        HoverOnly = false, HideIdleSelection = readOnly,
        Dock = DockStyle.Fill, BackgroundColor = SystemColors.Window, ReadOnly = readOnly, RowHeadersVisible = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True },
    };
    private static void Columns(DataGridView table, params string[] captions)
    {
        foreach (var caption in captions) table.Columns.Add(caption, caption);
    }
}
