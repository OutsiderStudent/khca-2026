using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow : Form, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    bool IAnalysisDocument.IsDirty => edits.IsDirty || traffic.IsCurrentCellDirty;
    string? IAnalysisDocument.DocumentName => name.Text.Trim();
    private readonly DocumentEdits edits = new();

    private static readonly string[] BypassTypes = ["없음", "양보형", "비양보형"];
    private static readonly string[] Operations = ["진입·진출", "진입 전용", "진출 전용"];
    private const int ApproachWidthColumn = 8;
    private const int SplitterIslandColumn = 9;
    private readonly RoundaboutPlan InputPlan;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage inputPage = new("입력");
    private readonly TabPage resultPage = new("분석 결과");
    private readonly DataGridView geometry = Grid("접근로명", "진입 차로", "상충 차로", "횡단보행자\n(인/시)", "우회로", "운영 방식",
        "출발 지점", "도착 지점", "접근로 폭 (m)");
    private readonly DataGridView lanes = Grid("접근로 번호", "차로\n번호", "차로폭\n(m)");
    private readonly DataGridView traffic = Grid("진출 접근로", "승용차\n(대/시)", "중차량\n(대/시)");
    private readonly List<List<RoundaboutMovement>> movements = [];
    private bool loadingInput;
    private readonly DataGridView output = Grid("접근로", "차로\n번호", "교통량\n(대/시)", "제한 전\n상충교통류율\n(pcph)", "용량\n(대/시)",
        "포화도", "평균제어지체\n(초/대)", "서비스\n수준", "보행\n상충계수", "적용\n상충량 (pcph)");
    private readonly TextBox name = new() { Width = 125 };
    private readonly ComboBox kind = new() { Width = 91, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox circulation = new() { Width = 87, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox diameter = new() { Width = 52 };
    private readonly TextBox phf = new() { Width = 52 };
    private readonly TextBox equivalent = new() { Width = 52 };
    private readonly TextBox period = new() { Width = 52 };
    private readonly SurveyDateEditor surveyDate = new();
    private readonly ComboBox surveyTime = new() { DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 5, MaxDropDownItems = 8 };
    private readonly Panel summary = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(8) };
    private DateTime analyzedAt;
    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() =>
        RoundaboutAnalysisSheet.Build(evaluatedInput!, evaluated!, analyzedAt);

    private RoundaboutInput? evaluatedInput;
    private RoundaboutResult? evaluated;
    private readonly List<(int Approach, RoundaboutLaneResult? Lane)> resultRows = [];
    private readonly ToolStripStatusLabel status = new();
    private string? path;

    public RoundaboutWindow(AnalysisWindows windows, string? requested = null)
    {
        Text = $"회전교차로 · {Program.ProductName}";
        ClientSize = new(1030, 660);
        MinimumSize = new(780, 470);
        StartPosition = FormStartPosition.CenterScreen;
        kind.Items.AddRange(["소형", "1차로형", "2차로형"]);
        circulation.Items.AddRange(["유형에 따름", "1", "2"]);
        var bypass = new DataGridViewComboBoxColumn { HeaderText = "우회로" };
        bypass.Items.AddRange(BypassTypes);
        geometry.Columns.RemoveAt(4);
        geometry.Columns.Insert(4, bypass);
        var operation = new DataGridViewComboBoxColumn { HeaderText = "운영 방식" };
        operation.Items.AddRange(Operations);
        geometry.Columns.RemoveAt(5);
        geometry.Columns.Insert(5, operation);
        geometry.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "분리섬 있음" });
        geometry.Columns[ApproachWidthColumn].ToolTipText = "접근로의 제원입니다. 차로마다 다른 폭은 차로별 허용 이동에 입력하세요.";
        geometry.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        geometry.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        lanes.Columns[0].ReadOnly = lanes.Columns[1].ReadOnly = true;
        lanes.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "유턴" });
        for (var destination = 1; destination <= 6; destination++)
            lanes.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = $"접근로 {destination} 진출" });
        geometry.AllowUserToAddRows = geometry.AllowUserToDeleteRows = false;
        geometry.RowHeadersVisible = true;
        ConfigureTraffic();
        geometry.DefaultValuesNeeded += (_, e) =>
        {
            e.Row.Cells[0].Value = $"접근로 {e.Row.Index + 1}";
            e.Row.Cells[1].Value = e.Row.Cells[2].Value = 1;
            e.Row.Cells[3].Value = 0;
            e.Row.Cells[4].Value = BypassTypes[0];
            e.Row.Cells[5].Value = Operations[0];
            e.Row.Cells[ApproachWidthColumn].Value = 3.5;
            e.Row.Cells[SplitterIslandColumn].Value = true;
        };
        output.ReadOnly = true;
        var columnOrder = new[] { 0, 1, 2, 5, 6, 7, 4, 3, 8, 9 };
        for (var display = 0; display < columnOrder.Length; display++)
            output.Columns[columnOrder[display]].DisplayIndex = display;
        output.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex != 7 || e.CellStyle is null || DesktopTheme.GradeColor(e.Value as string) is not { } grade) return;
            e.CellStyle.BackColor = ResultGradeFill(grade);
            e.CellStyle.SelectionBackColor = e.CellStyle.BackColor;
            e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = evaluated is not null && !resultPlanCurrent
                ? DesktopTheme.CustomColors ? DesktopTheme.DisabledText : SystemColors.GrayText
                : DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.WindowText;
        };
        CalculationDialog.Bind(output, (row, column) =>
        {
            if (evaluatedInput is { } input && evaluated is { } result && row < resultRows.Count)
            {
                var (approach, lane) = resultRows[row];
                if (result.Approaches[approach].Lanes.Count > 0)
                    CalculationDialog.Show(this, Explain(input, result, approach, lane,
                        column == "서비스\n수준" ? "서비스수준" : column.Replace('\n', ' ')));
            }
        });
        output.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        output.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        surveyTime.Items.Add("");
        for (var hour = 0; hour < 24; hour++) surveyTime.Items.Add($"{hour:00}:00");
        var plan = InputPlan = new RoundaboutPlan(PlanLegs,
            () => circulation.SelectedIndex == 0 ? (kind.SelectedIndex == 2 ? 2 : 1) : circulation.SelectedIndex,
            () => kind.SelectedIndex == 0,
            () => ApproachIndex)
        {
            AccessibleName = "회전교차로 평면도. 접근로를 누르면 도로 조건을 선택하고, 차로를 누르면 노면표시를 엽니다.",
        };
        plan.SelectedLane = (approach, lane) => ApproachIndex == approach && lanes.CurrentRow?.Tag is (DataGridViewRow row, int index) &&
            row.Index == approach && index == lane;
        plan.ApproachSelected += index => SelectApproach(index);
        plan.TrafficMovement = SelectedMovement;
        plan.TrafficSource = ApproachLabel;
        traffic.CurrentCellChanged += (_, _) => plan.Invalidate();
        traffic.Enter += (_, _) => plan.Invalidate();
        traffic.Leave += (_, _) => plan.Invalidate();
        traffic.CellValueChanged += (_, _) => plan.Invalidate();
        lanes.CurrentCellChanged += (_, _) => plan.Invalidate();
        plan.LaneSelected += (approach, lane) => Guard(() => OpenLaneMarking(approach, lane));
        Disposed += (_, _) => planMenu.Dispose();
        lanes.CellValueChanged += (_, _) => plan.Invalidate();
        geometry.CurrentCellChanged += (_, _) =>
        {
            plan.Invalidate();
            if (!loadingInput && !selectingOverview && geometry.ContainsFocus && geometry.CurrentRow is { } row)
            {
                ApproachIndex = row.Index;
                RefreshApproachEditors();
            }
        };
        geometry.VisibleChanged += (_, _) => { if (!loadingInput) SyncOverview(); };
        geometry.CellValueChanged += (_, e) =>
        {
            plan.Invalidate();
            if (!loadingInput && e.ColumnIndex is 0 or 4 or 5) RefreshApproachEditors();
        };
        geometry.RowsAdded += (_, _) => plan.Invalidate();
        geometry.RowsRemoved += (_, _) => plan.Invalidate();
        kind.SelectedIndexChanged += (_, _) => plan.Invalidate();
        circulation.SelectedIndexChanged += (_, _) => plan.Invalidate();
        kind.SelectedIndexChanged += (_, _) => UpdateRoadCard();
        inputPage.Controls.Add(BuildInput(plan));
        resultPage.Controls.Add(BuildResultPlan());
        tabs.TabPages.AddRange([inputPage, resultPage]);
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var run = new ToolStripButton("분석 실행") { ToolTipText = "F5" };
        run.Click += (_, _) => Guard(() => Run());
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        void Button(string label, Action action) => toolbar.Items.Add(label, null, (_, _) => Guard(action));
        Button("새 분석", () => LoadInput(NewInput()));
        Button("파일 열기", () => Open());
        Button("저장", Save);
        Button("다른 이름으로 저장", () => Save(true));
        toolbar.Items.Add(new ToolStripSeparator());
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        examples.DropDownItems.Add("예제 1", null, (_, _) => Guard(() => { LoadInput(RoundaboutExamples.Load(1)); Run(); }));
        examples.DropDownItems.Add("예제 2", null, (_, _) => Guard(() => { LoadInput(RoundaboutExamples.Load(2)); Run(); }));
        toolbar.Items.Add(examples);
        toolbar.Items.Add(run);
        Button(Program.ConvertKhcsCommand, ExportKhcs);
        var batch = new ToolStripButton("일괄 분석")
        {
            Name = WorkspaceWindow.GenericSheetBefore,
            Overflow = ToolStripItemOverflow.Never,
            ToolTipText = "폴더 안의 회전교차로 파일을 분석해 Excel 요약표와 분석지를 만듭니다.",
        };
        batch.Click += (_, _) => Guard(RunBatch);
        toolbar.Items.Add(batch);
        var strip = new StatusStrip { ShowItemToolTips = true };
        strip.Items.Add(status);
        Controls.Add(tabs);
        Controls.Add(toolbar);
        Controls.Add(strip);
        edits.Attach(this, () => Guard(Save), geometry, lanes, name, kind, circulation, diameter, phf, equivalent, period);
        surveyDate.TextChanged += (_, _) => edits.MarkChanged();
        surveyTime.TextChanged += (_, _) => edits.MarkChanged();
        LoadInput(NewInput());
        if (requested is not null) Open(requested);
    }

    private static DataGridView Grid(params string[] headings)
    {
        var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window };
        foreach (var heading in headings)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = heading, SortMode = DataGridViewColumnSortMode.NotSortable });
        return grid;
    }

    private static RoundaboutInput NewInput() => RoundaboutExamples.Blank() with { SurveyDate = DateOnly.FromDateTime(DateTime.Today) };

    private void LoadInput(RoundaboutInput input, string? source = null, bool preserveUndo = false)
    {
        if (!Enum.IsDefined(input.Form) || input.CirculatingLanes is < 1 or > 2 || input.Approaches.Any(approach =>
                !Enum.IsDefined(approach.Bypass) || !Enum.IsDefined(approach.Operation)))
            throw new InvalidDataException("회전교차로 유형, 회전차로 수, 우회로와 접근로 운영 방식을 확인하세요.");
        if (!preserveUndo) removedLegs.Clear();
        path = source;
        surveyDate.SetDate(input.SurveyDate);
        surveyTime.Text = input.SurveyTime?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "";
        circulation.SelectedIndex = input.CirculatingLanes ?? 0;
        name.Text = input.Name;
        kind.SelectedIndex = (int)input.Form;
        diameter.Text = input.Diameter.ToString(CultureInfo.CurrentCulture);
        phf.Text = input.PeakHourFactor.ToString(CultureInfo.CurrentCulture);
        equivalent.Text = input.HeavyEquivalent.ToString(CultureInfo.CurrentCulture);
        period.Text = input.Period.ToString(CultureInfo.CurrentCulture);
        loadingInput = true;
        try
        {
            geometry.Rows.Clear();
            movements.Clear();
            for (var i = 0; i < input.Approaches.Count; i++)
            {
                var approach = input.Approaches[i];
                var index = geometry.Rows.Add(approach.Name, approach.EntryLanes, approach.ConflictLanes, approach.Pedestrians,
                    BypassTypes[(int)approach.Bypass], Operations[(int)approach.Operation], approach.FromName, approach.ToName,
                    approach.ApproachWidth, approach.HasSplitterIsland);
                geometry.Rows[index].HeaderCell.Value = RoundaboutPlan.DirectionLabel(i, input.Approaches.Count);
                movements.Add(approach.Movements.ToList());
            }
            ApproachIndex = geometry.Rows.Count > 0 ? 0 : null;
            FillLaneRows(input);
            approachTabs.SelectedIndex = 0;
            SyncOverview();
            FilterLaneRows();
        }
        finally { loadingInput = false; }
        RefreshApproachEditors();
        if (!preserveUndo)
        {
            output.Rows.Clear();
            foreach (Control control in summary.Controls.Cast<Control>().ToArray()) control.Dispose();
            refreshResultCards = null;
            evaluated = null;
            evaluatedInput = null;
            resultPlanCurrent = false;
            resultRows.Clear();
            AnalysisPresentation.Clear(this);
            refreshResultPlan?.Invoke();
        }
        tabs.SelectedTab = inputPage;
        status.Text = source is null ? "북쪽부터 시계 방향으로 접근로를 입력하세요." : $"{Path.GetFileName(source)} 열기 완료";
        edits.Reset();
    }

    private RoundaboutInput ReadInput()
    {
        if (!geometry.EndEdit() || !traffic.EndEdit() || !lanes.EndEdit()) throw new InvalidDataException("편집 중인 입력을 확인하세요.");
        static string TextValue(object? value) => Convert.ToString(value) ?? "";
        static double Number(object? value, string label)
        {
            if (double.TryParse(TextValue(value), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var number) &&
                double.IsFinite(number)) return number;
            throw new InvalidDataException($"{label} 값을 입력하세요.");
        }
        static double Cell(DataGridViewRow row, int col) => Number(row.Cells[col].Value, $"{row.Index + 1}행 {row.DataGridView!.Columns[col].HeaderText}");
        static int IntCell(DataGridViewRow row, int col)
        {
            var value = Cell(row, col);
            return value >= 1 && value <= 6 && double.Truncate(value) == value ? (int)value :
                throw new InvalidDataException("차로수와 접근로 번호는 1~6의 정수입니다.");
        }
        var road = geometry.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
        var laneRows = lanes.Rows.Cast<DataGridViewRow>().ToLookup(row => ((DataGridViewRow, int))row.Tag!);
        DateOnly? day = null;
        TimeOnly? time = null;
        if (!string.IsNullOrWhiteSpace(surveyDate.Text))
        {
            if (!surveyDate.TryGetDate(out var entered)) throw new InvalidDataException("조사일자를 YYYY-MM-DD 형식으로 입력하세요.");
            day = entered;
        }
        if (!string.IsNullOrWhiteSpace(surveyTime.Text))
        {
            if (!TimeOnly.TryParseExact(surveyTime.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var entered))
                throw new InvalidDataException("조사시간대를 HH:mm 형식으로 입력하세요.");
            time = entered;
        }
        return new()
        {
            SurveyDate = day, SurveyTime = time, Name = name.Text, Form = (RoundaboutForm)kind.SelectedIndex,
            CirculatingLanes = circulation.SelectedIndex > 0 ? circulation.SelectedIndex : null,
            Diameter = Number(diameter.Text, "내접원"), PeakHourFactor = Number(phf.Text, "PHF"),
            HeavyEquivalent = Number(equivalent.Text, "중차량 환산계수"), Period = Number(period.Text, "분석기간"),
            Approaches = road.Select((row, i) =>
            {
                var approach = new RoundaboutApproach(TextValue(row.Cells[0].Value), IntCell(row, 1), IntCell(row, 2),
                    Cell(row, 3), (RoundaboutBypass)Array.IndexOf(BypassTypes, TextValue(row.Cells[4].Value)),
                    movements[i].ToArray())
                {
                    Operation = (RoundaboutApproachOperation)Array.IndexOf(Operations, TextValue(row.Cells[5].Value)),
                    FromName = TextValue(row.Cells[6].Value), ToName = TextValue(row.Cells[7].Value),
                    ApproachWidth = Cell(row, ApproachWidthColumn),
                    HasSplitterIsland = row.Cells[SplitterIslandColumn].Value is true,
                };
                var defaults = RoundaboutFiles.DefaultLanes(i, road.Length, approach);
                var laneSettings = defaults.Select((fallback, lane) =>
                {
                    var saved = laneRows[(row, lane)].SingleOrDefault();
                    if (saved is null) return fallback;
                    return new RoundaboutLane(Cell(saved, 2), saved.Cells[3].Value is true, Enumerable.Range(0, road.Length)
                        .Where(destination => destination != i && saved.Cells[4 + destination].Value is true).ToArray());
                }).ToArray();
                return approach with { Lanes = laneSettings };
            }).ToArray(),
        };
    }

    // Legs for the plan, read leniently from the grids so the drawing follows partial input. Exit lanes are
    // not an input: 2 for a two-lane entry of a 2차로형, otherwise 1. Lane exits as in ReadInput.
    private RoundaboutPlan.Leg[] PlanLegs()
    {
        var road = geometry.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToArray();
        var laneRows = lanes.Rows.Cast<DataGridViewRow>().Where(row => row.Tag is (DataGridViewRow, int))
            .ToLookup(row => ((DataGridViewRow, int))row.Tag!);
        return road.Select((row, i) =>
        {
            var name = Convert.ToString(row.Cells[0].Value);
            var entry = int.TryParse(Convert.ToString(row.Cells[1].Value), out var count) ? Math.Clamp(count, 1, 2) : 1;
            var bypass = (RoundaboutBypass)Math.Max(0, Array.IndexOf(BypassTypes, Convert.ToString(row.Cells[4].Value)));
            var operation = (RoundaboutApproachOperation)Math.Max(0, Array.IndexOf(Operations, Convert.ToString(row.Cells[5].Value)));
            IReadOnlyList<RoundaboutLane> lanesOf = [];
            try
            {
                lanesOf = RoundaboutFiles.DefaultLanes(i, road.Length, new RoundaboutApproach(name ?? "", entry, 1, 0, bypass, []));
            }
            catch (InvalidDataException) { }
            lanesOf = lanesOf.Select((fallback, lane) => laneRows[(row, lane)].SingleOrDefault() is { } saved
                ? new RoundaboutLane(fallback.Width, saved.Cells[3].Value is true, Enumerable.Range(0, road.Length)
                    .Where(destination => destination != i && 4 + destination < saved.Cells.Count && saved.Cells[4 + destination].Value is true).ToArray())
                : fallback).ToArray();
            var exit = kind.SelectedIndex == 2 && entry == 2 ? 2 : 1;
            return new RoundaboutPlan.Leg(RoundaboutPlan.DirectionLabel(i, road.Length),
                operation == RoundaboutApproachOperation.ExitOnly ? 0 : entry,
                operation == RoundaboutApproachOperation.EntryOnly ? 0 : exit,
                bypass, row.Cells[SplitterIslandColumn].Value is true, lanesOf);
        }).ToArray();
    }

    private void FillLaneRows(RoundaboutInput input)
    {
        lanes.Rows.Clear();
        var count = input.Approaches.Count;
        for (var destination = 0; destination < 6; destination++) lanes.Columns[4 + destination].Visible = destination < count;
        for (var i = 0; i < count; i++)
        {
            var approach = input.Approaches[i];
            var laneSettings = approach.Lanes ?? RoundaboutFiles.DefaultLanes(i, count, approach);
            for (var lane = 0; lane < laneSettings.Count; lane++)
            {
                var settings = laneSettings[lane];
                var index = lanes.Rows.Add(i + 1, lane + 1, settings.Width, settings.UTurn);
                var row = lanes.Rows[index];
                row.Tag = (geometry.Rows[i], lane);
                for (var destination = 0; destination < count; destination++)
                {
                    row.Cells[4 + destination].Value = settings.Destinations.Contains(destination);
                    row.Cells[4 + destination].ReadOnly = destination == i;
                }
            }
        }
    }

    private void Run()
    {
        var input = ReadInput();
        var result = RoundaboutAnalysis.Calculate(input);
        evaluatedInput = input;
        evaluated = result;
        analyzedAt = DateTime.Now;
        foreach (Control control in summary.Controls.Cast<Control>().ToArray()) control.Dispose();
        (string Label, string Value)[] headline = [("교차로 교통량 (대/시)", Show(result.Volume)),
            ("평균제어지체 (초/대)", Delay(result.Delay)), ("서비스수준", RoundaboutAnalysis.LosText(result))];
        if (input.Approaches.Any(road => road.Operation != RoundaboutApproachOperation.Both))
            summary.Controls.Add(new Label
            {
                Text = RoundaboutAnalysisSheet.KhcsOperationNotice,
                Dock = DockStyle.Top,
                Height = Math.Max(40, Font.Height * 3),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 4, 0),
            });
        summary.Controls.Add(RoundaboutResultCards(headline,
            index => CalculationDialog.Show(this, Explain(input, result, null, null, headline[index].Label))));
        AnalysisPresentation.Publish(this, "2026 도로용량편람", headline);
        var minWidths = new[] { 130, 63, 55, 88, 57, 55, 88, 66, 64, 72 };
        for (var col = 0; col < minWidths.Length; col++)
            output.Columns[col].MinimumWidth = DesktopTheme.Px(this, minWidths[col]);
        resultRows.Clear();
        output.Rows.Clear();
        for (var i = 0; i < result.Approaches.Count; i++)
        {
            var approach = result.Approaches[i];
            var label = DisplayApproach(RoundaboutPlan.DirectionLabel(i, result.Approaches.Count), approach.Name);
            if (approach.Lanes.Count == 0)
            {
                output.Rows.Add(label, "진출 전용", "", "", "", "", "", "—");
                resultRows.Add((i, null));
                continue;
            }
            output.Rows.Add(label, "전체", "", Show(approach.InitialConflict), "", approach.Saturation.ToString("N3"),
                Delay(approach.Delay), approach.Los, approach.PedestrianFactor.ToString("N3"), Show(approach.CapacityConflict));
            resultRows.Add((i, null));
            void Lane(RoundaboutLaneResult lane, double? conflict, double? pedestrianFactor, double? capacityConflict)
            {
                output.Rows.Add("", lane.Lane, Show(lane.Vehicles), Show(conflict),
                    Show(lane.CapacityVehicles), lane.Saturation.ToString("N3"), Delay(lane.Delay), lane.Los,
                    pedestrianFactor?.ToString("N3"), Show(capacityConflict));
                resultRows.Add((i, lane));
            }
            foreach (var lane in approach.Lanes)
                Lane(lane, approach.InitialConflict, approach.PedestrianFactor, approach.CapacityConflict);
            if (approach.Bypass is { } bypass)
                Lane(bypass, approach.InitialBypassConflict, approach.BypassPedestrianFactor, approach.BypassCapacityConflict);
        }
        resultPlanCurrent = true;
        refreshResultPlan?.Invoke();
        tabs.SelectedTab = resultPage;
        status.Text = result.Notices.Count == 0 ? "분석 완료" : string.Join(" ", result.Notices);
        status.ToolTipText = status.Text;
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        LoadInput(RoundaboutFiles.Read(file), file);
        RecentFiles.Add(file);
    });

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData != Keys.F5) return base.ProcessCmdKey(ref msg, keyData);
        Guard(Run);
        return true;
    }

    private void Save() => Save(false);

    private void Save(bool forcePrompt)
    {
        var destination = forcePrompt ? null : path;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            using var dialog = new SaveFileDialog
            {
                Filter = Program.SaveProjectFilter, DefaultExt = "khcm26",
                FileName = string.Concat(name.Text.Trim().Split(Path.GetInvalidFileNameChars())),
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            destination = dialog.FileName;
        }
        RoundaboutFiles.Write(destination, ReadInput());
        path = destination;
        RecentFiles.Add(destination);
        status.Text = "회전교차로 프로젝트 저장 완료";
        edits.Reset();
    }

    private void ExportKhcs()
    {
        var input = ReadInput();
        var warnings = new List<string>();
        if (input.SurveyDate.HasValue || input.SurveyTime.HasValue)
            warnings.Add("KHCS 파일에 조사일자와 조사시간대를 저장할 수 없습니다.");
        if (RoundaboutFiles.KhcsLaneWidthNotice(input) is { } widths) warnings.Add(widths);
        if (warnings.Count > 0 && AppMessage.Show(this,
                string.Join("\n\n", warnings) + "\n\nKHCS 파일로 변환할까요?",
                Program.ConvertKhcsCommand, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
        if (Program.ExportKhcs(this, path, destination => RoundaboutFiles.WriteOfficial(destination, input)))
        {
            var notice = RoundaboutFiles.KhcsNameNotice(input);
            status.Text = notice is null ? "KHCS 파일 변환 완료" : $"KHCS 파일 변환 완료 · {notice}";
        }
    }

    private void Guard(Action action)
    {
        try { action(); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        { AppMessage.Show(this, error.Message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
