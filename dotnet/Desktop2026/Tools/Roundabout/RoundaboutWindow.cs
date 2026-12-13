using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow : Form, IAnalysisDocument, IAnalysisSheetSource
{
    string? IAnalysisDocument.DocumentPath => path;
    bool IAnalysisDocument.IsDirty => edits.IsDirty || traffic.IsCurrentCellDirty || geometry.IsCurrentCellDirty;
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
    private readonly DataGridView traffic = Grid();
    private readonly List<List<RoundaboutMovement>> movements = [];
    private bool loadingInput;
    private readonly TextBox name = new() { Width = 125 };
    private readonly ComboBox kind = new() { Width = 91, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label laneWarning = new() { AutoSize = true, ForeColor = Color.Firebrick, Visible = false };
    private bool implicitCirculation;
    private int TypeLanes => kind.SelectedIndex == 2 ? 2 : 1;

    private void CheckLaneRules()
    {
        var mismatches = geometry.Rows.Cast<DataGridViewRow>().Where(row =>
        {
            var entry = Convert.ToInt32(row.Cells[1].Value);
            var conflict = Convert.ToInt32(row.Cells[2].Value);
            return entry > TypeLanes || (entry == 1 && conflict != TypeLanes);
        }).Select(row => DirectionAt(row.Index)).ToList();
        if (circulation.SelectedIndex != TypeLanes) mismatches.Insert(0, "회전차로 수");
        laneWarning.Text = $"편람 표 11-3과 다름 · {string.Join(", ", mismatches)}";
        laneWarning.Visible = mismatches.Count != 0;
    }

    private readonly ComboBox circulation = new() { Width = 87, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox diameter = new() { Width = 52 };
    private readonly TextBox phf = new() { Width = 52 };
    private readonly TextBox equivalent = new() { Width = 52 };
    private readonly TextBox period = new() { Width = 52 };
    private readonly SurveyDateEditor surveyDate = new();
    private readonly SurveyTimeEditor surveyTime = new();
    private DateTime analyzedAt;
    AnalysisSheet IAnalysisSheetSource.BuildAnalysisSheet() =>
        RoundaboutAnalysisSheet.Build(evaluatedInput!, evaluated!, analyzedAt);

    private RoundaboutInput? evaluatedInput;
    private RoundaboutResult? evaluated;
    private readonly AnalysisRunButton runCommand;
    internal ToolStripItem AnalysisCommand => runCommand;
    private readonly ToolStripStatusLabel status = new();
    private readonly ToolStripButton csv = new("결과 CSV") { Name = WorkspaceWindow.KeepResultCsv, Enabled = false,
        ToolTipText = "현재 분석 결과를 CSV로 저장합니다." };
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
        var plan = InputPlan = new RoundaboutPlan(PlanLegs,
            () => circulation.SelectedIndex == 0 ? (kind.SelectedIndex == 2 ? 2 : 1) : circulation.SelectedIndex,
            () => kind.SelectedIndex == 0,
            () => ApproachIndex)
        {
            AccessibleName = "회전교차로 평면도. 접근로를 누르면 도로 조건을 선택하고, 차로를 누르면 노면표시를 엽니다.",
        };
        plan.SelectedLane = (approach, lane) => ApproachIndex == approach && laneStrip?.SelectedIndex == lane;
        plan.ApproachSelected += index => SelectApproach(index);
        plan.BypassSelected += index =>
        {
            if (!SelectApproach(index)) return;
            bypassEditors.Last().Toggle.Focus();
        };
        plan.TrafficMovement = SelectedMovement;
        plan.MovementTitle = (origin, destination) => MovementColumn(origin, destination).Title;
        traffic.CurrentCellChanged += (_, _) => plan.Invalidate();
        traffic.Enter += (_, _) => plan.Invalidate();
        traffic.Leave += (_, _) => plan.Invalidate();
        traffic.CellValueChanged += (_, _) => plan.Invalidate();
        lanes.CurrentCellChanged += (_, _) =>
        {
            plan.Invalidate();
            if (!loadingInput) UpdateLaneCard();
        };
        plan.CanChangeLanes = (index, delta) => index >= 0 && index < geometry.Rows.Count &&
            !Equals(geometry.Rows[index].Cells[5].Value,
            Operations[(int)RoundaboutApproachOperation.ExitOnly]) &&
            (delta < 0 ? Convert.ToInt32(geometry.Rows[index].Cells[1].Value) == 2
                : kind.SelectedIndex == (int)RoundaboutForm.TwoLanes &&
                    Convert.ToInt32(geometry.Rows[index].Cells[1].Value) == 1);
        plan.LaneCountRequested += (index, delta) => Guard(() => ChangeLaneCount(index,
            Convert.ToInt32(geometry.Rows[index].Cells[1].Value) + delta));
        plan.AddableBearings = () => removedLegs.Count == 0 ? AvailableBearings() :
            [removedLegs.Peek().Approaches[removedLegs.Peek().Index].Bearing!.Value];
        plan.BearingRequested += bearing => Guard(() =>
        {
            if (removedLegs.Count > 0) RestoreApproach();
            else AddApproach(bearing);
        });
        plan.LaneSelected += (approach, lane) => Guard(() => OpenLaneMarking(approach, lane));
        Disposed += (_, _) => { planMenu.Dispose(); bypassHints.Dispose(); };
        lanes.CellValueChanged += (_, _) =>
        {
            plan.Invalidate();
            if (!loadingInput) UpdateLaneCard();
        };
        geometry.CurrentCellChanged += (_, _) =>
        {
            plan.Invalidate();
            if (!loadingInput && !selectingOverview && geometry.ContainsFocus && geometry.CurrentRow is { } row)
            {
                ApproachIndex = row.Index;
                RefreshApproachEditors();
            }
        };
        geometry.VisibleChanged += (_, _) => { if (!loadingInput && !WorkspaceWindow.Restoring(this)) SyncOverview(); };
        geometry.CellValueChanged += (_, e) =>
        {
            plan.Invalidate();
            if (!loadingInput && e.ColumnIndex == 4 && e.RowIndex >= 0 && e.RowIndex < movements.Count)
            {
                var moves = movements[e.RowIndex];
                var exit = (e.RowIndex + geometry.Rows.Count - 1) % geometry.Rows.Count;
                var index = moves.FindIndex(move => move.Destination == exit);
                if (index >= 0 && moves.Count(move => move.Destination == exit) == 1)
                    moves[index] = moves[index] with { Bypass = !Equals(geometry[4, e.RowIndex].Value, BypassTypes[0]) };
            }
            if (!loadingInput && e.ColumnIndex is 0 or 4 or 5) RefreshApproachEditors();
            else if (!loadingInput && e.ColumnIndex == 3) UpdateRoadCard();
            resultPlan?.Invalidate();
        };
        geometry.RowsAdded += (_, _) => plan.Invalidate();
        geometry.RowsRemoved += (_, _) => plan.Invalidate();
        kind.SelectedIndexChanged += (_, _) => plan.Invalidate();
        circulation.SelectedIndexChanged += (_, _) => plan.Invalidate();
        kind.SelectedIndexChanged += (_, _) =>
        {
            if (loadingInput) return;
            circulation.SelectedIndex = TypeLanes;
            foreach (DataGridViewRow row in geometry.Rows)
                if (Convert.ToInt32(row.Cells[1].Value) == 1) row.Cells[2].Value = TypeLanes;
            CheckLaneRules();
            UpdateRoadCard();
        };
        inputPage.Controls.Add(BuildInput(plan));
        resultPage.Controls.Add(BuildResultPlan());
        tabs.TabPages.AddRange([inputPage, resultPage]);
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var run = runCommand = AnalysisRunButton.For(this, () => edits.Revision, Guard,
            ReadInput, input => (Input: input, Result: RoundaboutAnalysis.Calculate(input)),
            calculation => ShowResult(calculation.Input, calculation.Result));
        run.ToolTipText = "F5";
        if (!SystemInformation.HighContrast) toolbar.Renderer = new AnalysisToolbarRenderer(run);
        void Button(string label, Action action) => toolbar.Items.Add(label, null, (_, _) => Guard(action));
        Button("새 분석", () => LoadInput(NewInput()));
        Button("파일 열기", () => Open());
        Button("저장", Save);
        Button("다른 이름으로 저장", () => Save(true));
        toolbar.Items.Add(new ToolStripSeparator());
        var examples = AnalysisToolbarRenderer.HandbookExamples();
        AddExample(1, "1차로형");
        AddExample(2, "2차로형");
        void AddExample(int number, string type)
        {
            var title = $"편람 예제 {number} · {type}";
            examples.DropDownItems.Add(title, null, (_, _) => Guard(() =>
            {
                LoadInput(RoundaboutExamples.Load(number) with { Name = title });
            }));
        }
        toolbar.Items.Add(examples);
        toolbar.Items.Add(run);
        Button(Program.ConvertKhcsCommand, ExportKhcs);
        csv.Click += (_, _) => Guard(ExportCsv);
        toolbar.Items.Add(csv);
        var batch = new ToolStripButton("일괄 분석")
        {
            Name = WorkspaceWindow.GenericSheetBefore,
            ToolTipText = "폴더 안의 회전교차로 파일을 분석해 Excel 요약표와 분석지를 만듭니다.",
        };
        batch.Click += async (_, _) => await RunBatch(batch);
        toolbar.Items.Add(batch);
        var strip = new StatusStrip { ShowItemToolTips = true };
        strip.Items.Add(status);
        var heading = new Label { Text = "회전교차로 · 2026 도로용량편람 제11장", AutoSize = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(tabs, 0, 1);
        Controls.Add(layout);
        Controls.Add(toolbar);
        Controls.Add(strip);
        edits.Attach(this, () => Guard(Save), geometry, lanes, name, kind, circulation, diameter, phf, equivalent, period);
        edits.Changed += () =>
        {
            if (loadingInput) return;
            csv.Enabled = false;
            UpdateTitle("입력 변경 · 분석 실행으로 결과를 갱신할 수 있습니다.");
        };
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

    private static RoundaboutInput NewInput()
    {
        var blank = RoundaboutExamples.Blank();
        return blank with
        {
            SurveyDate = DateOnly.FromDateTime(DateTime.Today),
            Approaches = blank.Approaches.Select((approach, index) => approach with
            {
                Lanes = RoundaboutFiles.DefaultLanes(index, blank.Approaches.Count, approach)
                    .Select(lane => lane with { UTurn = false }).ToArray(),
            }).ToArray(),
        };
    }

    private void LoadInput(RoundaboutInput input, string? source = null, bool preserveUndo = false)
    {
        if (!Enum.IsDefined(input.Form) || input.CirculatingLanes is < 1 or > 2 || input.Approaches.Any(approach =>
                !Enum.IsDefined(approach.Bypass) || !Enum.IsDefined(approach.Operation)))
            throw new InvalidDataException("회전교차로 유형, 회전차로 수, 우회로와 접근로 운영 방식을 확인하세요.");
        var bearings = RoundaboutPlan.ResolveBearings(input.Approaches);
        InputPlan.RefreshLegs();
        if (!preserveUndo) removedLegs.Clear();
        path = source;
        surveyDate.SetDate(input.SurveyDate);
        surveyTime.Text = SurveyTimeEditor.Display(input.SurveyTime);
        loadingInput = true;
        implicitCirculation = input.CirculatingLanes is null;
        circulation.SelectedIndex = input.CirculatingLanes ?? (input.Form == RoundaboutForm.TwoLanes ? 2 : 1);
        name.Text = input.Name;
        kind.SelectedIndex = (int)input.Form;
        diameter.Text = input.Diameter.ToString(CultureInfo.CurrentCulture);
        phf.Text = input.PeakHourFactor.ToString(CultureInfo.CurrentCulture);
        equivalent.Text = input.HeavyEquivalent.ToString(CultureInfo.CurrentCulture);
        period.Text = input.Period.ToString(CultureInfo.CurrentCulture);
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
                geometry.Rows[index].Tag = bearings[i];
                geometry.Rows[index].HeaderCell.Value = RoundaboutPlan.DirectionLabel(bearings[i]);
                movements.Add(approach.Movements.ToList());
            }
            ApproachIndex = geometry.Rows.Count > 0 ? 0 : null;
            FillLaneRows(input);
            SyncOverview();
            FilterLaneRows();
        }
        finally { loadingInput = false; }
        RefreshApproachEditors();
        CheckLaneRules();
        if (!preserveUndo)
        {
            ClearResultCards();
            evaluated = null;
            evaluatedInput = null;
            resultPlanCurrent = false;
            csv.Enabled = false;
            AnalysisPresentation.Clear(this);
            refreshResultPlan?.Invoke();
        }
        tabs.SelectedTab = inputPage;
        edits.Reset(replaceInput: true);
        UpdateTitle(source is null ? "입력값을 확인하고 분석 실행(F5)을 누르세요." : $"{Path.GetFileName(source)} 열기 완료");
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
            if (!SurveyTimeEditor.TryReadStart(surveyTime.Text, out var entered))
                throw new InvalidDataException("분석시간대는 HH:mm~HH:mm 형식의 1시간 구간이어야 합니다.");
            time = entered;
        }
        return new()
        {
            SurveyDate = day, SurveyTime = time, Name = name.Text, Form = (RoundaboutForm)kind.SelectedIndex,
            CirculatingLanes = implicitCirculation ? null : circulation.SelectedIndex,
            Diameter = Number(diameter.Text, "내접원"), PeakHourFactor = Number(phf.Text, "PHF"),
            HeavyEquivalent = Number(equivalent.Text, "중차량 환산계수"), Period = Number(period.Text, "분석기간"),
            Approaches = road.Select((row, i) =>
            {
                var approach = new RoundaboutApproach(TextValue(row.Cells[0].Value), IntCell(row, 1), IntCell(row, 2),
                    Cell(row, 3), (RoundaboutBypass)Array.IndexOf(BypassTypes, TextValue(row.Cells[4].Value)),
                    movements[i].ToArray())
                {
                    Bearing = BearingAt(i),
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
            return new RoundaboutPlan.Leg(DirectionAt(i),
                operation == RoundaboutApproachOperation.ExitOnly ? 0 : entry,
                operation == RoundaboutApproachOperation.EntryOnly ? 0 : exit,
                bypass, row.Cells[SplitterIslandColumn].Value is true, lanesOf, BearingAt(i));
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

    private void ShowResult(RoundaboutInput input, RoundaboutResult result)
    {
        evaluatedInput = input;
        evaluated = result;
        analyzedAt = DateTime.Now;
        resultPlanCurrent = true;
        PresentResults(input, result);
        refreshResultPlan?.Invoke();
        tabs.SelectedTab = resultPage;
        resultScroll.AutoScrollPosition = Point.Empty;
        csv.Enabled = true;
        UpdateTitle("분석 완료");
    }

    internal void Open(string? requested = null) => Guard(() =>
    {
        using var dialog = new OpenFileDialog { Filter = Program.OpenProjectFilter };
        if (requested is null && dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = requested ?? dialog.FileName;
        LoadInput(RoundaboutFiles.Read(file), file);
        RecentFiles.AddOpened(file);
    });

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5: runCommand.PerformClick(); return true;
            case Keys.Control | Keys.N:
                if (Parent?.FindForm() is WorkspaceWindow workspace) workspace.NewDocument();
                else LoadInput(NewInput());
                return true;
            case Keys.Control | Keys.O:
                if (Parent?.FindForm() is WorkspaceWindow host) host.OpenDocument();
                else Open();
                return true;
            case Keys.Control | Keys.S: Guard(Save); return true;
            case Keys.Control | Keys.Shift | Keys.S: Guard(() => Save(true)); return true;
            default: return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    private void Save() => Save(false);

    private void Save(bool forcePrompt)
    {
        var destination = forcePrompt ? null : path;
        var chooseFolder = false;
        if (destination is null || !HighwayFiles.IsProjectPath(destination))
        {
            using var dialog = SaveLocation.CreateDialog(Program.SaveProjectFilter, "khca26",
                string.Concat(name.Text.Trim().Split(Path.GetInvalidFileNameChars())));
            if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
            destination = dialog.FileName;
            chooseFolder = true;
        }

        if (ProjectSavePath.Resolve(this, destination, out var migration) is not { } target) return;
        destination = target;
        RoundaboutFiles.Write(destination, ReadInput());
        path = destination;
        if (chooseFolder) SaveLocation.RememberFile(destination);
        RecentFiles.Add(destination);
        edits.Reset();
        UpdateTitle(migration + "회전교차로 프로젝트 저장 완료");
    }

    private void ExportKhcs()
    {
        var input = ReadInput();
        if (RoundaboutFiles.KhcsDisabledBypassNotice(input, "변환을") is { } blocked)
            throw new InvalidDataException(blocked);
        if (RoundaboutFiles.KhcsPhfNotice(input) is { } phfNotice)
            throw new InvalidDataException(phfNotice);
        var warnings = new List<string>();
        if (input.SurveyDate.HasValue || input.SurveyTime.HasValue)
            warnings.Add("KHCS 파일에 조사일자와 분석시간대를 저장할 수 없습니다.");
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

    private void UpdateTitle(string message)
    {
        var document = path is null ? name.Text.Trim() : Path.GetFileName(path);
        Text = $"회전교차로 · {Program.ProductName}{(document.Length > 0 ? $" · {document}" : "")}{(edits.IsDirty ? " *" : "")}";
        status.Text = message;
        status.ToolTipText = message;
    }

    private void ExportCsv()
    {
        if (!resultPlanCurrent) return;
        using var dialog = SaveLocation.CreateDialog("CSV|*.csv", "csv");
        if (dialog.ShowDialog(ThemedDialog.TopLevelOwner(this)) != DialogResult.OK) return;
        using var output = AnalysisCsv.Open(dialog.FileName);
        WriteResultCsv(output);
        SaveLocation.RememberFile(dialog.FileName);
        UpdateTitle("결과 CSV 저장 완료");
    }

    internal void WriteResultCsv(TextWriter output)
    {
        output.WriteLine("편람,2026");
        output.WriteLine("계산 기준,2026 도로용량편람");
        foreach (var (grid, _, rows) in resultTables)
        {
            output.WriteLine();
            AnalysisCsv.WriteRow(output, [grid.AccessibleName ?? ""]);
            AnalysisCsv.WriteRow(output, grid.Columns.Cast<DataGridViewColumn>().Select(column => column.HeaderText));
            foreach (var row in rows) AnalysisCsv.WriteRow(output, row.Cells);
        }
    }

    private bool Guard(Action action)
    {
        try { action(); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        {
            AppMessage.Show(this, error.Message, "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }
}
