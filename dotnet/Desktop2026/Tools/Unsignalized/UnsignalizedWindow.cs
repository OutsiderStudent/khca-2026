using System.Globalization;
using System.Text;
using static Khcm.Desktop.AnalysisResultDisplay;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class UnsignalizedWindow : Form, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    bool IAnalysisDocument.IsDirty => dirty;

    private const int RightmostLightColumn = 8;
    private const int RightmostHeavyColumn = 9;
    private static readonly Approach[] Approaches = Enum.GetValues<Approach>();
    private static readonly Turn[] Turns = Enum.GetValues<Turn>();
    private static readonly string[] LaneLabels = ["좌·직·우 공용", "좌회전 전용", "우회전 전용", "좌·직·우 전용"];
    private static readonly string[] AxisLabels = ["남북축 (SB·NB)", "동서축 (WB·EB)"];
    private readonly TextBox name = new() { Dock = DockStyle.Fill, MaxLength = 300, AccessibleName = "교차로명" };
    private readonly ComboBox control = Select("양방향정지", "무통제");
    private readonly ComboBox axis = Select(AxisLabels);
    private Approach? missingArm;
    private bool twoLaneMajor;
    private readonly TextBox surveyedAt = new() { PlaceholderText = "YYYY-MM-DD HH:mm" };
    private readonly TextBox hours = new() { PlaceholderText = "1.00 (기본값)" };
    private readonly TextBox automaticAxis = new() { ReadOnly = true, TabStop = false };
    private ReferenceField manualAxisField = null!;
    private ReferenceField automaticAxisField = null!;
    private readonly ToolTip inputTips = new();
    private readonly CheckBox majorRight = new() { Text = "주도로 우회전 전용차로", AutoSize = true };
    private readonly CheckBox minorRight = new() { Text = "부도로 우회전 광폭·양보 조건", AutoSize = true };
    private readonly TextBox majorWidth = new() { Width = 100 };
    private readonly TextBox majorShoulder = new() { Width = 100 };
    private readonly TextBox majorSpeed = new() { Width = 100 };
    private readonly TextBox minorWidth = new() { Width = 100 };
    private readonly TextBox minorShoulder = new() { Width = 100 };
    private readonly TextBox minorSpeed = new() { Width = 100 };
    private readonly DataGridView traffic = Grid(readOnly: false);
    private readonly Label trafficCaption = Caption("접근로별 첨두 교통량 (대/시)");
    private readonly DataGridView groups = Grid();
    private readonly DataGridView movements = Grid();
    private readonly Label notice = new() { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(8) };
    private readonly Panel metrics = new() { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage resultPage = new("분석 결과");
    private readonly ToolStripStatusLabel status = new();
    private readonly IntersectionPlan plan;
    private readonly ToolStripButton export = new("결과 CSV") { Enabled = false };
    private readonly AnalysisWindows? windows;
    private bool loading, dirty, formattingHours;
    private string? exactHoursText;
    private string? path;
    private UnsignalizedResult? result;
    private DateTime analyzedAt;

    public UnsignalizedWindow(string? startupPath, AnalysisWindows? windows = null)
    {
        this.windows = windows;
        Disposed += (_, _) => inputTips.Dispose();
        Text = Program.ProductName;
        ClientSize = new Size(1060, 740);
        MinimumSize = new Size(860, 620);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        DragEnter += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: 1 } files &&
                Path.GetExtension(files[0]).ToLowerInvariant() is ".khcm26" or ".khcs") e.Effect = DragDropEffects.Copy;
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

        plan = new IntersectionPlan(() => missingArm, () => CurrentAxis, () => control.SelectedIndex == 0)
        {
            Dock = DockStyle.Fill, MinimumSize = new Size(0, 280), TabStop = false,
                LanePlanOf = approach => !IsStop || traffic.Rows.Count <= (int)approach ? LanePlan.Shared
                : (LanePlan)Math.Max(0, Array.IndexOf(LaneLabels, traffic.Rows[(int)approach].Cells[1].Value as string)),
            TwoLaneMajor = () => IsStop && twoLaneMajor,
            MajorRightTurnLane = () => IsStop && majorRight.Checked,
        };
        traffic.CellValueChanged += (_, e) => { if (e.ColumnIndex == 1) plan.Invalidate(); };
        majorRight.CheckedChanged += (_, _) => plan.Invalidate();
        plan.AccessibleName = "비신호교차로 접근로 도면";
        plan.ActiveApproach = () => traffic.CurrentRow is { } current ? Approaches[current.Index] : null;
        plan.ApproachSelected += approach =>
        {
            var row = traffic.Rows[Array.IndexOf(Approaches, approach)];
            if (!row.Visible || !traffic.EndEdit()) return;
            traffic.CurrentCell = row.Cells.Cast<DataGridViewCell>().First(cell => cell.Visible && !cell.ReadOnly && cell.ColumnIndex >= 2);
            traffic.Focus();
        };
        plan.EnableEditing(LaneLabels);
        plan.MissingApproachChanged += arm =>
        {
            if (missingArm == arm || (missingArm is not null && arm is not null) || !traffic.EndEdit()) return;
            missingArm = arm;
            UpdateInputs();
            Changed();
        };
        plan.MajorLaneCountChanged += twoLanes =>
        {
            if (!IsStop || twoLaneMajor == twoLanes || !traffic.EndEdit()) return;
            twoLaneMajor = twoLanes;
            UpdateInputs();
            Changed();
            UpdateTitle($"주도로 양방향 편도 기본 차로 · {(twoLanes ? "2차로 (2×1)" : "1차로 (1×1)")}");
        };
        plan.LanePlanChanged += (approach, layout) =>
        {
            var row = traffic.Rows[(int)approach];
            if (!IsStop || !row.Visible || !traffic.EndEdit()) return;
            var cell = row.Cells[1];
            traffic.CurrentCell = cell;
            cell.Value = LaneLabels[(int)layout];
        };
        traffic.CurrentCellChanged += (_, _) => plan.Invalidate();
        var calculate = new ToolStripButton("분석 실행") { ToolTipText = "F5" };
        calculate.Click += (_, _) => Run();
        var sample = new ToolStripDropDownButton("편람 예제");
        for (var number = 1; number <= 3; number++)
        {
            var selected = number;
            sample.DropDownItems.Add(UnsignalizedExamples.Load(number).Name, null, (_, _) =>
            {
                if (!ConfirmLeave()) return;
                LoadInput(UnsignalizedExamples.Load(selected), null, false);
                Run();
            });
        }
        export.Click += (_, _) => Export();
        var toolbar = new ToolStrip { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(calculate);
        toolbar.Items.AddRange([Command("새 분석", () => NewProject()), Command("파일 열기", () => Open()),
            Command("저장", () => Save()), Command("다른 이름으로 저장", () => Save(true)),
            Command(Program.ConvertKhcsCommand, () => ExportKhcs()),
            new ToolStripSeparator(), sample, calculate, export]);
        foreach (ToolStripItem item in toolbar.Items)
            if (item is ToolStripButton) { item.Padding = new Padding(7, 3, 7, 3); item.Margin = new Padding(2); }

        tabs.TabPages.Add(new TabPage("입력") { Controls = { BuildInput() } });
        tabs.TabPages.Add(new TabPage("도로 제원") { Controls = { BuildRoadGeometry() } });
        resultPage.Controls.Add(BuildResults());
        tabs.TabPages.Add(resultPage);
        tabs.TabPages.Add(new TabPage("이동류 상세") { Controls = { movements } });
        var statusStrip = new StatusStrip { Dock = DockStyle.Fill };
        statusStrip.Items.Add(status);
        var layout = Stack();
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = "비신호교차로  ·  2026 도로용량편람 제10장", AutoSize = true,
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
        surveyedAt.TextChanged += (_, _) => Changed();
        majorRight.CheckedChanged += (_, _) => Changed();
        minorRight.CheckedChanged += (_, _) => Changed();
        foreach (var combo in new[] { control, axis })
            combo.SelectedIndexChanged += (_, _) => { UpdateInputs(); Changed(); };
        traffic.CellValueChanged += (_, _) => Changed();
        traffic.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (traffic.IsCurrentCellDirty && traffic.CurrentCell is DataGridViewComboBoxCell)
                traffic.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        traffic.DataError += (_, e) => { e.ThrowException = false; };
        LoadInput(UnsignalizedInput.Empty(), null, false);
        if (!string.IsNullOrEmpty(startupPath)) Shown += (_, _) => Open(startupPath);
    }

    private MajorAxis CurrentAxis => axis.SelectedIndex == 0 ? MajorAxis.NorthSouth : MajorAxis.EastWest;
    private bool IsStop => control.SelectedIndex == 0;

    private Control BuildInput()
    {
        traffic.Columns.Add("direction", "접근로");
        traffic.Columns[0].ReadOnly = true;
        var lanes = new DataGridViewComboBoxColumn { HeaderText = "차로 구성", MinimumWidth = 125, FlatStyle = FlatStyle.Flat };
        lanes.Items.AddRange(LaneLabels);
        traffic.Columns.Add(lanes);
        foreach (var turn in Turns)
        {
            var title = UnsignalizedAnalysis.TurnName(turn);
            traffic.Columns.Add($"{turn}Light", $"{title}\n소형");
            traffic.Columns.Add($"{turn}Heavy", $"{title}\n대형");
        }
        traffic.Columns.Add("RightmostThroughLight", "오른쪽 차로 직진\n소형");
        traffic.Columns.Add("RightmostThroughHeavy", "오른쪽 차로 직진\n대형");
        foreach (var column in new[] { traffic.Columns[RightmostLightColumn], traffic.Columns[RightmostHeavyColumn] })
        {
            column.FillWeight = 130;
            column.ToolTipText = "주도로 오른쪽 차로에서 관측한 직진 교통량입니다. 두 칸 모두 비우면 전체 직진의 절반을 적용합니다.";
        }
        foreach (var approach in Approaches)
            traffic.Rows.Add(IntersectionPlan.ApproachLabel(approach), LaneLabels[0], 0, 0, 0, 0, 0, 0);

        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Padding = new Padding(8) };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var nameField = new ReferenceField("교차로명", name, 0);
        fields.Controls.Add(nameField, 0, 0);
        fields.SetColumnSpan(nameField, 2);
        fields.Controls.Add(new ReferenceField("운영 유형", control, 1), 0, 1);

        manualAxisField = new ReferenceField("주도로", axis, 3);
        automaticAxisField = new ReferenceField("자동 판정 주도로", automaticAxis, 3) { Visible = false };
        var roadAxis = Stack();
        roadAxis.AutoSize = true;
        roadAxis.Controls.Add(manualAxisField);
        roadAxis.Controls.Add(automaticAxisField);
        fields.Controls.Add(roadAxis, 1, 1);
        fields.Controls.Add(new ReferenceField("분석시간 (시간)", hours, 4), 0, 2);
        fields.Controls.Add(new ReferenceField("조사일시", surveyedAt, 5), 1, 2);
        fields.Controls.Add(majorRight, 0, 3);
        fields.SetColumnSpan(majorRight, 2);
        fields.Controls.Add(minorRight, 0, 4);
        fields.SetColumnSpan(minorRight, 2);
        inputTips.SetToolTip(automaticAxis, "무통제 교차로의 보정교통량으로 분석 실행 시 주도로를 판정합니다.");
        inputTips.SetToolTip(surveyedAt, "현장 조사일시를 입력하세요. 모르면 비워 둘 수 있습니다.");
        inputTips.SetToolTip(hours, "기본값은 1.00시간입니다. 공란이나 0도 운영지체 계산에 1.00시간을 적용합니다.");
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        top.Controls.Add(fields, 0, 0);
        top.Controls.Add(plan, 1, 0);

        var layout = Stack();
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(top);
        layout.Controls.Add(trafficCaption);
        layout.Controls.Add(traffic);
        return layout;
    }

    private Control BuildRoadGeometry()
    {
        var fields = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Top, Padding = new Padding(8) };
        for (var column = 0; column < fields.ColumnCount; column++)
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / fields.ColumnCount));
        AddRoad("주도로", 0, majorWidth, majorShoulder, majorSpeed);
        AddRoad("부도로", 2, minorWidth, minorShoulder, minorSpeed);
        var note = Caption("도로 제원은 KHCS 파일 교환에 사용합니다. 양방향정지의 상충교통량 계산은 입력 탭의 차로 구성과 우회전 조건을 사용합니다.");
        fields.Controls.Add(note, 0, 4);
        fields.SetColumnSpan(note, fields.ColumnCount);
        return new Panel { Dock = DockStyle.Fill, AutoScroll = true, Controls = { fields } };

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

    private Control BuildResults()
    {
        Columns(groups, "접근로", "차로군", "수요 (pcph)", "차로군 용량 (pcph)", "잔여용량 (pcph)", "운영지체 (초/대)", "서비스수준");
        Columns(movements, "접근로", "이동류", "관측 (대/시)", "보정 (pcph)", "상충 (pcph)", "임계간격 (초)",
            "추종시간 (초)", "잠재용량 (pcph)", "저항계수", "이동용량 (pcph)", "이동류 지체 (초/대)", "서비스수준", "우선순위 유형", "수요/잠재용량", "적용 저항계수");
        var outcome = Stack();
        outcome.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        outcome.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        outcome.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        outcome.Controls.Add(metrics);
        var notes = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Height = 130 };
        notice.Dock = DockStyle.Top;
        notes.Controls.Add(notice);
        outcome.Controls.Add(notes);
        outcome.Controls.Add(groups);
        return outcome;
    }

    private void UpdateInputs()
    {
        axis.Enabled = majorRight.Enabled = minorRight.Enabled = hours.Enabled = IsStop;
        manualAxisField.Visible = IsStop;
        automaticAxisField.Visible = !IsStop;
        var showRightmost = IsStop && twoLaneMajor;
        if (traffic.CurrentCell is { } cell &&
            (cell.RowIndex == (int?)missingArm || !IsStop && cell.ColumnIndex == 1 ||
                !showRightmost && cell.ColumnIndex >= RightmostLightColumn))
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
            var editRightmost = showRightmost && UnsignalizedAnalysis.IsMajor(approach, CurrentAxis) &&
                approach != missingArm && UnsignalizedInput.Exit(approach, Turn.Through) != missingArm;
            SetTrafficCellEnabled(row.Cells[RightmostLightColumn], editRightmost);
            SetTrafficCellEnabled(row.Cells[RightmostHeavyColumn], editRightmost);
        }
        traffic.Columns[1].Visible = IsStop;
        traffic.Columns[RightmostLightColumn].Visible = showRightmost;
        traffic.Columns[RightmostHeavyColumn].Visible = showRightmost;
        trafficCaption.Text = showRightmost
            ? "접근로별 첨두 교통량 (대/시) · 오른쪽 차로 직진 두 칸을 비우면 전체 직진의 절반을 적용합니다."
            : "접근로별 첨두 교통량 (대/시)";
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
            path = savedPath;
            name.Text = input.Name;
            surveyedAt.Text = input.SurveyedAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "";
            control.SelectedIndex = (int)input.Control;
            missingArm = input.Missing;
            axis.SelectedIndex = (int)input.Major;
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
                cells[1].Value = LaneLabels[(int)item.Lanes];
                foreach (var turn in Turns)
                {
                    var position = 2 + (int)turn * 2;
                    var volume = item.For(turn);
                    cells[position].Value = volume.Light;
                    cells[position + 1].Value = volume.Heavy;
                }
                cells[RightmostLightColumn].Value = item.RightmostThrough?.Light;
                cells[RightmostHeavyColumn].Value = item.RightmostThrough?.Heavy;
            }
            ClearResult();
            UpdateInputs();
            dirty = imported;
            tabs.SelectedIndex = 0;
            UpdateTitle(imported ? "공식 파일 가져오기 완료 · 새 .khcm26 파일로 저장할 수 있습니다." : "입력값을 확인하고 분석을 실행하세요.");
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
        if (!traffic.EndEdit()) throw new InvalidDataException("교통량 입력값을 확인하세요.");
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
            var light = Read(RightmostLightColumn);
            var heavy = Read(RightmostHeavyColumn);
            records[(int)approach] = new ApproachInput((LanePlan)Math.Max(0, lane), Volume(Turn.Left), Volume(Turn.Through), Volume(Turn.Right))
            {
                RightmostThrough = light is null && heavy is null ? null : new Traffic(light ?? 0, heavy ?? 0),
            };
        }
        var geometry = new UnsignalizedKhcsGeometry(GeometryValue(majorWidth), GeometryValue(majorShoulder), GeometryValue(majorSpeed),
            GeometryValue(minorWidth), GeometryValue(minorShoulder), GeometryValue(minorSpeed));
        var hoursText = exactHoursText ?? hours.Text;
        var hoursBlank = string.IsNullOrWhiteSpace(hoursText);
        var duration = 0d;
        if (!hoursBlank && !TryReadHours(hoursText, out duration))
            throw new InvalidDataException("분석시간(시간)에 0 이상인 숫자를 입력하세요.");
        DateTime? survey = null;
        if (!string.IsNullOrWhiteSpace(surveyedAt.Text))
        {
            if (!DateTime.TryParseExact(surveyedAt.Text.Trim(), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date))
                throw new InvalidDataException("조사일시를 YYYY-MM-DD HH:mm 형식으로 입력하세요.");
            survey = date;
        }
        return new UnsignalizedInput(name.Text, (ControlType)control.SelectedIndex, missingArm, CurrentAxis, twoLaneMajor,
            majorRight.Checked, minorRight.Checked, duration, records)
        {
            KhcsGeometry = geometry == new UnsignalizedKhcsGeometry() ? null : geometry,
            HoursBlank = hoursBlank,
            SurveyedAt = survey,
        };

        static string GeometryValue(TextBox field)
        {
            var text = field.Text.Trim();
            var separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
            return separator == "." ? text : text.Replace(separator, ".", StringComparison.Ordinal);
        }
    }

    private void Run() => Guard(() =>
    {
        var input = ReadInput();
        var calculation = UnsignalizedAnalysis.Calculate(input);
        ClearResult();
        result = calculation;
        analyzedAt = DateTime.Now;
        automaticAxis.Text = calculation.MajorShare is not null ? AxisLabels[(int)calculation.Major] : "유효 교통량 없음";
        (string Label, string Value)[] summary = IsStop
            ? [("전체 관측 교통량 (대/시)", result.Observed.ToString("N0")),
                ("최대 운영지체 (초/대)", Number(result.WorstDelay)),
                ("서비스수준", result.Grade ?? NotCalculated),
                ("보정교통량 (pcph)", Number(result.Adjusted))]
            : [("보정교통량 (pcph)", Number(result.Adjusted)),
                ("주도로 비율 (%)", Number(result.MajorShare * 100)),
                ("교통량 기준 서비스수준", result.Grade ?? NotCalculated),
                ("상충횟수 (회/시)", Number(result.Conflicts)),
                ("전체 관측 교통량 (대/시)", result.Observed.ToString("N0"))];
        metrics.Controls.Add(new KeyFigures(summary));
        var notes = new List<string> { IsStop || result.MajorShare is not null
            ? $"보정교통량 {Number(result.Adjusted)} pcph · 주도로 {AxisLabels[(int)result.Major]}."
            : $"보정교통량 {Number(result.Adjusted)} pcph · 주도로 미산정." };
        if (result.WeightedDelay is { } average)
        {
            var delay = double.IsFinite(average) ? $"{Number(average)}초/대" : Number(average);
            notes.Add($"수요 가중 평균 운영지체 {delay}. 요약의 서비스수준은 최대 운영지체 차로군 기준입니다.");
        }
        if (result.MajorShare is { } share)
            notes.Add($"주도로 교통량 {Number(result.MajorVolume)} pcph · 주도로 비율 {Number(share * 100)}% · 상충계수 {result.ConflictCoefficient:0.0000} · 상충횟수 기준 등급 {result.ConflictGrade}.");
        if (UnsignalizedExamples.Comparison(input) is { } comparison) notes.Add(comparison);
        notes.AddRange(result.Notices);
        notice.Text = string.Join(Environment.NewLine, notes);
        foreach (var group in result.LaneGroups)
            groups.Rows.Add(IntersectionPlan.ApproachLabel(group.Source),
                string.Join("·", group.Turns.Select(UnsignalizedAnalysis.TurnName)) +
                (group.Delay == result.WorstDelay ? " (판정 기준)" : ""),
                Number(group.Demand), Number(group.Capacity), Number(group.ReserveCapacity), Number(group.Delay), group.Grade);
        foreach (var movement in result.Movements)
        {
            var missing = !IsStop || UnsignalizedAnalysis.IsMajor(movement.Source, result.Major) && movement.Turn != Turn.Left
                ? NotApplicable : NotCalculated;
            movements.Rows.Add(IntersectionPlan.ApproachLabel(movement.Source), UnsignalizedAnalysis.TurnName(movement.Turn),
                movement.Demand.Observed, Number(movement.Demand.Adjusted), Number(movement.Conflict, missing), Number(movement.Critical, missing),
                Number(movement.FollowUp, missing), Number(movement.Potential, missing), movement.Impedance?.ToString("0.000") ?? missing,
                Number(movement.Capacity, missing), Number(movement.Delay, missing), movement.Grade ?? missing,
                movement.PriorityType?.ToString() ?? missing, movement.PotentialDemandRatio?.ToString("0.000") ?? missing,
                movement.PriorityType.HasValue ? UnsignalizedAnalysisSheet.ResistanceText(result, movement) : missing);
        }
        AnalysisPresentation.Publish(this, "2026 도로용량편람", summary);
        tabs.SelectedTab = resultPage;
        groups.Visible = IsStop;
        export.Enabled = true;
        UpdateTitle("분석 완료");
    });

    private void ClearResult()
    {
        result = null;
        automaticAxis.Text = "분석 실행 시 판정";
        export.Enabled = false;
        AnalysisPresentation.Clear(this);
        while (metrics.Controls.Count > 0) metrics.Controls[0].Dispose();
        groups.Rows.Clear();
        movements.Rows.Clear();
        notice.Text = "입력 탭에서 조건을 확인하고 분석을 실행하세요.";
    }

    private void Changed()
    {
        if (loading) return;
        if (result is not null) ClearResult();
        dirty = true;
        UpdateTitle("입력 변경 · 분석 실행으로 결과를 갱신할 수 있습니다.");
    }

    private void UpdateTitle(string message)
    {
        var document = path is null ? (string.IsNullOrWhiteSpace(name.Text) ? "새 분석" : name.Text) : Path.GetFileName(path);
        Text = $"{Program.ProductName} · 비신호교차로 · {document}{(dirty ? " *" : "")}";
        status.Text = message;
    }

    private void NewProject()
    {
        if (ConfirmLeave()) LoadInput(UnsignalizedInput.Empty(), null, false);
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
            RecentFiles.Add(file);
            if (imported) status.Text = $"{Path.GetFileName(file)} 가져오기 완료 · 새 .khcm26 파일로 저장할 수 있습니다.";
        });
    }

    private bool Save(bool saveAs = false)
    {
        var destination = path;
        if (saveAs || destination is null)
        {
            using var dialog = new SaveFileDialog { Filter = Program.SaveProjectFilter, DefaultExt = "khcm26" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            destination = dialog.FileName;
        }
        return Guard(() =>
        {
            UnsignalizedFiles.Write(destination, ReadInput());
            path = destination;
            RecentFiles.Add(destination);
            dirty = false;
            UpdateTitle("저장 완료");
        });
    }

    private bool ConfirmLeave() => !dirty || AppMessage.Show(this, "변경한 입력값을 저장할까요?", Program.ProductName,
        MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
    {
        DialogResult.Yes => Save(),
        DialogResult.No => true,
        _ => false,
    };

    private void ExportKhcs()
    {
        Guard(() =>
        {
            var input = ReadInput();
            input.Validate();
            var omitObservations = input.Approaches.Any(approach => approach.RightmostThrough is not null);
            var omitted = new List<string>();
            if (omitObservations) omitted.Add("오른쪽 차로 직진 관측값");
            if (input.SurveyedAt.HasValue) omitted.Add("조사일시");
            if (omitted.Count > 0 && AppMessage.Show(this,
                    $"KHCS 파일 형식에 저장할 수 없는 항목은 .khcm26 프로젝트에 보관할 수 있습니다. 다음 항목을 제외하고 내보낼까요?\n\n{string.Join("· ", omitted)}",
                    Program.ConvertKhcsCommand, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
                return;
            using var dialog = new SaveFileDialog { Filter = "2026 KHCS 분석 프로젝트|*.khcs", DefaultExt = "khcs" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            UnsignalizedFiles.WriteOfficial(dialog.FileName, input, omitRightmostThrough: omitObservations);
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
        using var dialog = new SaveFileDialog { Filter = "CSV|*.csv", DefaultExt = "csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Guard(() =>
        {
            using var output = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true));
            output.WriteLine("편람,2026");
            output.WriteLine("계산 기준,2026 도로용량편람");
            output.WriteLine($"전체 관측 교통량 (대/시),{result.Observed}");
            output.WriteLine($"보정교통량 (pcph),{Csv(Number(result.Adjusted))}");
            output.WriteLine($"최대 운영지체 (초/대),{Csv(Number(result.WorstDelay))}");
            output.WriteLine($"상충횟수 (회/시),{Csv(Number(result.Conflicts))}");
            if (result.MajorShare is { } share)
            {
                output.WriteLine($"주도로 비율 (%),{Csv(Number(share * 100))}");
                output.WriteLine($"상충계수,{result.ConflictCoefficient!.Value.ToString("0.0000", CultureInfo.InvariantCulture)}");
                output.WriteLine($"상충횟수 기준 서비스수준,{result.ConflictGrade}");
            }
            output.WriteLine($"서비스수준,{result.Grade}");
            output.WriteLine();
            foreach (var grid in new[] { groups, movements })
            {
                output.WriteLine(string.Join(',', grid.Columns.Cast<DataGridViewColumn>().Select(column => Csv(column.HeaderText.Replace('\n', ' ')))));
                foreach (DataGridViewRow row in grid.Rows)
                    output.WriteLine(string.Join(',', row.Cells.Cast<DataGridViewCell>().Select(cell => Csv(cell.Value?.ToString() ?? ""))));
                output.WriteLine();
            }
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
            case Keys.F5: Run(); return true;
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

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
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
    private static DataGridView Grid(bool readOnly = true) => new()
    {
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
