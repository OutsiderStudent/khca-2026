using Khcm.Edition2026;

namespace Khcm.Desktop;

// 5·6-leg input in the same structure as the 3·4-leg one (user decision 2026-12-01): the main tabs 접근로·차로,
// 현시 시간·이동 and 교통량·기타; the plan on the left of the lane page and one tab per leg on the right, from the
// leg at 12 o'clock clockwise. The tables fiveRoads, fiveLanes and fiveVolumes stay the data the 5·6-leg code
// reads and writes; the leg tabs show the lanes of one leg and bind their fields to the cells of that leg's rows.
internal sealed partial class SignalWindow
{
    private TabControl? fiveLegTabs, fiveTrafficTabs;
    private TableLayoutPanel? fiveLaneEditor;
    private readonly List<(Control Editor, ReferenceField Host, Func<DataGridView> Grid, int Column, bool LanePage, string Label)> fiveFields = [];
    private DataGridView? fiveVolumeMatrix;
    private bool syncingFive;

    // Columns of fiveVolumes by vehicle (승용차, 버스, 화물차) and movement (좌, 직, 우, 직(좌), 직(우)).
    private static readonly int[,] FiveVolumeColumns = { { 1, 3, 5, 8, 10 }, { 12, 13, 14, 15, 16 }, { 2, 4, 6, 9, 11 } };
    private static readonly string[] FiveMovementNames = ["좌회전", "직진", "우회전", "직진(좌)", "직진(우)"];

    private int? FiveLegTab(TabControl? tabs) => tabs?.SelectedTab?.Tag as int?;

    private static DataGridViewRow? LegRow(DataGridView grid, int id) =>
        grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => row.Tag is int tag && tag == id);

    // Called at the end of ShowFiveLegInput with the pages it built.
    private void ArrangeFiveLegPages(TabControl sections, SignalFiveLegGeometry geometry, FlowLayoutPanel lanesBar,
        Button editBranchQueue, Action<int, int> markLane, Action<int, int> changeCount)
    {
        TabPage Page(string text) => sections.TabPages.Cast<TabPage>().First(page => page.Text == text);
        Control[] Take(TabPage page)
        {
            var controls = page.Controls.Cast<Control>().ToArray();
            page.Controls.Clear();
            return controls;
        }
        fiveFields.Clear();
        var traffic = Take(Page("분석 교통량"));
        var phase = Take(Page("현시 시간·이동"));
        var od = Take(Page("기종점 기록"));
        Take(Page("접근로"));
        Take(Page("차로 구성"));
        var order = geometry.Legs.OrderBy(leg => leg.Clock).ToArray();
        string LegName(SignalFileLeg leg) => SignalDrawingMap.LegDirectionLabel(leg.Clock) is var compass &&
            geometry.Legs.Count(other => SignalDrawingMap.LegDirectionLabel(other.Clock) == compass) > 1
                ? $"{compass}-{order.Where(other => SignalDrawingMap.LegDirectionLabel(other.Clock) == compass).ToList().IndexOf(leg) + 1}" : compass;

        // 접근로·차로: plan | leg tabs (leg fields and lanes).
        var legTabs = fiveLegTabs = new TabControl { Dock = DockStyle.Fill };
        var laneEditor = fiveLaneEditor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        laneEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var roadFields = FieldFlow();
        BindFive(roadFields, "접근로 도로명", () => fiveRoads, 1, true);
        BindFive(roadFields, "갈래 방위", () => fiveRoads, 2, true);
        BindFive(roadFields, "진입 허용", () => fiveRoads, 19, true);
        BindFive(roadFields, "진출 허용", () => fiveRoads, 20, true);
        BindFive(roadFields, "접근 경사 (%)", () => fiveRoads, 4, true);
        BindFive(roadFields, "좌회전 곡선반경 (m)", () => fiveRoads, 5, true);
        BindFive(roadFields, OpposingLanesLabel, () => fiveRoads, 6, true);
        BindFive(roadFields, "우회전 대기공간 (m)", () => fiveRoads, 13, true);
        var rightTurnFields = FieldPair(roadFields);
        BindFive(rightTurnFields, "교통섬", () => fiveRoads, 15, true);
        BindFive(rightTurnFields, "우회전 부가차로 길이 (m)", () => fiveRoads, 16, true);
        var firstOptional = roadFields.Controls.Count;
        BindFive(roadFields, "교통섬 대기공간 (m)", () => fiveRoads, 14, true);
        BindFive(roadFields, "우회전 부가차로 폭 (m)", () => fiveRoads, 17, true);
        BindFive(roadFields, AuxiliaryQueueLabel, () => fiveRoads, 18, true);
        PackOptionalFieldRows(roadFields, firstOptional);
        var crosswalkFields = FieldFlow();
        var hasCrosswalk = AddCrosswalkSwitch(crosswalkFields, () => !syncingFive &&
            FiveLegTab(fiveLegTabs) is int id && LegRow(fiveRoads, id) is { } row ? row.Cells[FiveCrosswalkColumn] : null);
        BindFive(crosswalkFields, "횡단보도 길이 (m)", () => fiveRoads, FiveCrosswalkColumn, true);
        var strip = new LaneRoadStrip { Margin = new Padding(0, 0, 0, 6) };
        strip.LaneClicked += index => { if (FiveLegTab(fiveLegTabs) is int id) markLane(id, index); };
        fiveLanes.Visible = false;
        foreach (var row in new[] { RowStyle(), RowStyle(), RowStyle(), RowStyle(), RowStyle(), RowStyle() }) laneEditor.RowStyles.Add(row);
        var laneCount = new LaneCountEditor(strip,
            () => { if (FiveLegTab(fiveLegTabs) is int id) changeCount(id, -1); },
            () => { if (FiveLegTab(fiveLegTabs) is int id) changeCount(id, 1); });
        laneEditor.Controls.Add(laneCount.InCard());
        laneEditor.Controls.Add(lanesBar);
        if (fiveQueueImportNote is not null) laneEditor.Controls.Add(fiveQueueImportNote);
        laneEditor.Controls.Add(fiveLanes);
        laneEditor.Controls.Add(new RoundedGroupBox { Text = "갈래 기하구조", Dock = DockStyle.Top, AutoSize = true, Controls = { roadFields } });
        laneEditor.Controls.Add(new RoundedGroupBox { Text = "횡단보도", Dock = DockStyle.Top, AutoSize = true, Controls = { crosswalkFields } });
        laneEditor.Controls.Add(WrappedNote("차로 번호는 진행방향의 왼쪽부터 셉니다. 대향진출로 차로 수에서 자동을 선택하면 도면에서 추정합니다. 진입을 끄면 갈래는 진출로로만 남고, 진출을 끄면 그 갈래로 나가는 이동류는 계산에서 빠집니다."));
        foreach (var leg in order)
            fiveLegTabs.TabPages.Add(new TabPage(LegName(leg)) { Tag = leg.Id, Padding = new Padding(6) });
        var showingLeg = false;
        void ShowLeg()
        {
            if (showingLeg || fiveLegTemplate is null || !ReferenceEquals(fiveLegTabs, legTabs) ||
                legTabs.IsDisposed || legTabs.Disposing || FiveLegTab(legTabs) is not int id) return;
            showingLeg = true;
            try
            {
                var page = legTabs.SelectedTab!;
                var host = AutoHideScroll.LayoutHost(laneEditor);
                if (host.Parent != page) page.Controls.Add(host);
                var rows = fiveLanes.Rows.Cast<DataGridViewRow>().ToArray();
                foreach (var row in rows.Where(row => row.Tag is int tag && tag == id && !row.Visible)) row.Visible = true;
                if (fiveLanes.CurrentRow is { } current && !(current.Tag is int tag && tag == id))
                    fiveLanes.CurrentCell = rows.FirstOrDefault(row => row.Tag is int t && t == id)?.Cells[2];
                foreach (var row in rows.Where(row => !(row.Tag is int t && t == id) && row.Visible && row != fiveLanes.CurrentRow)) row.Visible = false;
                var visibleRows = rows.Where(row => Equals(row.Tag, id)).ToArray();
                strip.SetLanes(visibleRows.Select(FiveLaneTurn).ToArray(), Array.IndexOf(visibleRows, fiveLanes.CurrentRow), page.Text,
                    visibleRows, FiveLaneQueueColumn, 3);
                strip.Visible = visibleRows.Length > 0;
                laneCount.SetCount(visibleRows.Length, minimum: 1);
                editBranchQueue.Visible = fiveLanes.CurrentRow is { } currentLane && Equals(currentLane.Tag, id) &&
                    (currentLane.Cells[FiveBranchQueueColumn].Tag is SignalBranchQueue ||
                    FiveLaneTurn(currentLane) == SignalTurn.Through && (currentLane.Cells[4].Value is true || currentLane.Cells[5].Value is true));
                syncingFive = true;
                try
                {
                    if (LegRow(fiveRoads, id) is { } road) RefreshCrosswalk(hasCrosswalk, road.Cells[FiveCrosswalkColumn]);
                }
                finally { syncingFive = false; }
                RefreshFiveFields(id, lanePage: true);
                fiveSketch.Invalidate();
            }
            finally { showingLeg = false; }
        }
        fiveLanes.CurrentCellChanged += (_, _) => ShowLeg();
        legTabs.SelectedIndexChanged += (_, _) => ShowLeg();
        legTabs.HandleCreated += (_, _) => BeginInvoke(ShowLeg);
        selectFiveLeg = id =>
        {
            foreach (TabPage page in fiveLegTabs.TabPages)
                if (page.Tag is int tag && tag == id) fiveLegTabs.SelectedTab = page;
            ShowLeg();
        };
        fiveSketch.Dock = DockStyle.Fill;
        fiveRoads.Dock = DockStyle.None;
        fiveRoads.Visible = false;
        fiveLaneView.Controls.Add(fiveRoads);
        fiveLaneView.Controls.Add(ApproachView(fiveSketch, fiveLegTabs));

        foreach (var control in phase) fivePhaseView.Controls.Add(control);

        // 교통량·기타: leg tabs with the volumes by vehicle and movement and the traffic and signal fields, + 기종점 기록.
        var trafficTabs = fiveTrafficTabs = new TabControl { Dock = DockStyle.Fill };
        var trafficEditor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        trafficEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var row in new[] { RowStyle(), RowStyle(), RowStyle(), RowStyle(), RowStyle() }) trafficEditor.RowStyles.Add(row);
        var matrix = new TrafficVolumeGrid();
        fiveVolumeMatrix = matrix;
        matrix.Dock = DockStyle.Top;
        matrix.RowHeadersVisible = true;
        matrix.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.AutoSizeToAllHeaders;
        matrix.ScrollBars = ScrollBars.None;
        matrix.AccessibleName = "차종별 이동류 교통량 (대/시)";
        foreach (var movement in FiveMovementNames) Column(matrix, movement + " (대/시)");
        foreach (var vehicle in VehicleRows) matrix.Rows[matrix.Rows.Add()].HeaderCell.Value = vehicle;
        void FitMatrix() => matrix.Height = matrix.ColumnHeadersHeight + matrix.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 3;
        matrix.ColumnHeadersHeightChanged += (_, _) => FitMatrix();
        FitMatrix();
        matrix.CellValueChanged += (_, e) =>
        {
            if (syncingFive || e.RowIndex < 0 || e.ColumnIndex < 0 || matrix[e.ColumnIndex, e.RowIndex].ReadOnly ||
                FiveLegTab(fiveTrafficTabs) is not int id || LegRow(fiveVolumes, id) is not { } row) return;
            row.Cells[FiveVolumeColumns[e.RowIndex, e.ColumnIndex]].Value = matrix[e.ColumnIndex, e.RowIndex].Value?.ToString() ?? "";
        };
        var branchFields = FieldFlow();
        BindFive(branchFields, "분기별 분석", () => fiveVolumes, 7, false);
        trafficEditor.Controls.Add(new RoundedGroupBox
        {
            Text = "교통량 · 버스와 화물차는 중차량으로 합산", Dock = DockStyle.Top, AutoSize = true, Controls = { matrix, branchFields },
        });
        var conditions = TrafficConditionRow();
        BindFive(conditions, "첨두시간계수 (PHF)", () => fiveRoads, 3, false);
        BindFive(conditions, "녹색신호 도착률", () => fiveRoads, 9, false);
        BindFive(conditions, "상류 포화도", () => fiveRoads, 10, false);
        trafficEditor.Controls.Add(new RoundedGroupBox { Text = "교통 조건", Dock = DockStyle.Top, AutoSize = true, Controls = { conditions } });
        var operation = FieldFlow();
        BindFive(operation, RightOperationField, () => fiveRoads, FiveRightModeColumn, false);
        operation.SetFlowBreak(operation.Controls[^1], true);
        var summary = fiveRightOperationSummary = Note("");
        summary.AccessibleName = RightOperationSummary;
        operation.Controls.Add(summary);
        operation.SetFlowBreak(summary, true);
        BindFive(operation, "우회전 보행녹색 시작 (초)", () => fiveRoads, 7, false);
        BindFive(operation, "우회전 보행녹색 지속시간 (초)", () => fiveRoads, 8, false);
        BindFive(operation, RightSignalGreenLabel, () => fiveRoads, 12, false);
        trafficEditor.Controls.Add(new RoundedGroupBox { Text = "신호 운영", Dock = DockStyle.Top, AutoSize = true, Controls = { operation } });
        fivePedestrianSource = WrappedNote("");
        trafficEditor.Controls.Add(fivePedestrianSource);
        foreach (var note in traffic.OfType<Label>()) trafficEditor.Controls.Add(WrappedNote(note.Text));
        foreach (var leg in order.Where(leg => leg.HasEntry))
            fiveTrafficTabs.TabPages.Add(new TabPage(LegName(leg)) { Tag = leg.Id, Padding = new Padding(6) });
        var odPage = new TabPage("기종점 기록") { Padding = new Padding(6) };
        foreach (var control in od) odPage.Controls.Add(control);
        fiveTrafficTabs.TabPages.Add(odPage);
        void ShowTraffic()
        {
            // HandleCreated can queue this callback just before a document rebuilds its topology.
            // Only the tabs and grid from this layout may be refreshed by this callback.
            if (fiveLegTemplate is null || !ReferenceEquals(fiveTrafficTabs, trafficTabs) ||
                trafficTabs.IsDisposed || trafficTabs.Disposing || matrix.IsDisposed || matrix.Disposing ||
                FiveLegTab(trafficTabs) is not int id || LegRow(fiveVolumes, id) is not { } row) return;
            var page = trafficTabs.SelectedTab!;
            var host = AutoHideScroll.LayoutHost(trafficEditor);
            if (host.Parent != page) page.Controls.Add(host);
            syncingFive = true;
            try
            {
                var branches = row.Cells[7].Value is true;
                var geometry = LiveMovementGeometry();
                var origin = geometry?.Legs.SingleOrDefault(leg => leg.Id == id);
                var available = geometry?.GuideDestinations(id, 1).Select(move => move.Kind).ToHashSet();
                for (var movement = 0; movement < FiveTrafficKinds.Length; movement++)
                {
                    var restricted = available is not null && !available.Contains(FiveTrafficKinds[movement]) && origin is not null
                        ? $"{SignalDrawingMap.LegDirectionLabel(origin.Clock)} {FiveMovementNames[movement]}의 진출 갈래가 없습니다." : null;
                    matrix.Columns[movement].HeaderCell.ToolTipText = restricted ?? "";
                    for (var vehicle = 0; vehicle < VehicleRows.Length; vehicle++)
                    {
                        var text = row.Cells[FiveVolumeColumns[vehicle, movement]].Value?.ToString() ?? "";
                        matrix.ShowVolume(movement, vehicle, text, restricted);
                    }
                }
                for (var movement = 3; movement < FiveTrafficKinds.Length; movement++)
                    matrix.Columns[movement].Visible = branches ||
                        matrix.Rows.Cast<DataGridViewRow>().Any(vehicle => vehicle.Cells[movement].ErrorText.Length > 0);
                matrix.ResetBlockedSelection();
            }
            finally { syncingFive = false; }
            RefreshFiveFields(id, lanePage: false);
        }
        trafficTabs.SelectedIndexChanged += (_, _) => ShowTraffic();
        trafficTabs.HandleCreated += (_, _) => BeginInvoke(ShowTraffic);
        refreshFiveTabs = () => { ShowLeg(); ShowTraffic(); };
        var trafficPlan = new SignalPlanSketch(FiveSketchGeometry, legClock: FiveSketchClock)
        {
            Crosswalk = FiveCrosswalk,
            HasCrosswalk = HasFiveCrosswalk,
            SelectedTrafficMovement = () => FiveTrafficMovement(matrix),
        };
        ConfigureFiveExitLanes(trafficPlan);
        fiveTrafficView.Controls.Add(TrafficGuideView(trafficPlan, fiveTrafficTabs, matrix, fiveOd));

        foreach (var view in new[] { fiveLaneView, fivePhaseView, fiveTrafficView })
            foreach (Control child in view.Controls)
            {
                DesktopTheme.StretchFieldGrids(child);
                AutoHideScroll.Wrap(child);
            }
        sections.Dispose();
        ShowLeg();
        ShowTraffic();

        static RowStyle RowStyle() => new(SizeType.AutoSize);
    }

    private Action<int>? selectFiveLeg;
    private Action? refreshFiveTabs;

    private void BindFive(Control parent, string label, Func<DataGridView> grid, int column, bool lanePage)
    {
        var sample = grid().Columns[column];
        Control editor = label == OpposingLanesLabel ? new OpposingLanesEditor() :
            sample == fiveRoads.Columns[FiveRightModeColumn] ? new RightOperationCombo() : sample switch
        {
            DataGridViewComboBoxColumn => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList },
            DataGridViewCheckBoxColumn => new ToggleSwitch { Text = label == "교통섬" ? "있음" : "사용", AutoSize = true },
            _ => new TextBox(),
        };
        var host = new ReferenceField(label, editor, fiveFields.Count)
        {
            Dock = parent is TableLayoutPanel ? DockStyle.Fill : DockStyle.None,
            MinimumSize = parent is TableLayoutPanel ? Size.Empty : new Size(DesktopTheme.Px(parent, 196), 0),
            Margin = new Padding(0, 0, 12, 8),
        };
        if (sample.HeaderCell.ToolTipText is { Length: > 0 } tip) new ToolTip().SetToolTip(editor, tip);
        if (editor is ToggleSwitch) editor.AccessibleName = label;
        void Store()
        {
            if (syncingFive || FiveLegTab(lanePage ? fiveLegTabs : fiveTrafficTabs) is not int id || LegRow(grid(), id) is not { } row) return;
            var cell = row.Cells[column];
            if (cell.ReadOnly) return;
            if (editor is RightOperationCombo right)
            {
                SetRightOperation(cell, right.Operation(FiveRedRight));
                return;
            }
            object value = editor switch
            {
                CheckBox check => check.Checked,
                OpposingLanesEditor opposing => opposing.StoredValue,
                ComboBox combo => combo.SelectedItem?.ToString() ?? "",
                _ => editor.Text.Trim(),
            };
            if (!Equals(cell.Value?.ToString(), value.ToString())) cell.Value = value;
        }
        switch (editor)
        {
            case CheckBox check: check.CheckedChanged += (_, _) => Store(); break;
            case RightOperationCombo mode: mode.SelectionChangeCommitted += (_, _) => Store(); break;
            case ComboBox combo: combo.SelectedIndexChanged += (_, _) => Store(); break;
            default: editor.TextChanged += (_, _) => Store(); break;
        }
        fiveFields.Add((editor, host, grid, column, lanePage, label));
        parent.Controls.Add(host);
    }

    private void RefreshFiveFields(int id, bool lanePage)
    {
        syncingFive = true;
        try
        {
            if (!lanePage && LegRow(fiveRoads, id) is { } road)
            {
                ShowPedestrianTimingSource(fivePedestrianSource, road, true);
                if (fiveRightOperationSummary is { } summary) summary.Text = DescribeRightOperation(road, five: true);
            }
            foreach (var (editor, host, grid, column, page, label) in fiveFields.Where(field => field.LanePage == lanePage))
            {
                if (LegRow(grid(), id) is not { } row) continue;
                var cell = row.Cells[column];
                var shown = grid().Columns[column].Visible;
                if (!lanePage && grid() == fiveRoads)
                {
                    var dedicated = UsesDedicatedRight(row, five: true);
                    if (column is 7 or 8)
                        shown &= !dedicated && !UsesNoPedestrianConflict(row, five: true);
                    if (label == RightSignalGreenLabel) shown &= dedicated;
                }
                if (lanePage && grid() == fiveRoads)
                {
                    if (column == 14) shown &= row.Cells[15].Value is true || Cell(row, 14).Length > 0;
                    if (column == 17) shown &= Cell(row, 16).Length > 0 || Cell(row, 17).Length > 0;
                    if (column == 18) shown &= ShowDetailedQueues && (Cell(row, 16).Length > 0 || Cell(row, 18) is not ("" or "0"));
                }
                host.Visible = shown;
                var clock = FiveClock(LegRow(fiveRoads, id)!);
                var crosswalk = clock >= 0 ? FiveCrosswalk(SignalFiveLegGeometry.DirectionAt(clock)) : 0;
                editor.Enabled = !cell.ReadOnly && CanEditSignalField(label, crosswalk);
                if (column == FiveCrosswalkColumn && grid() == fiveRoads) editor.Enabled &= CrosswalkEnabled(cell);
                switch (editor)
                {
                    case CheckBox check:
                        var on = cell.Value is true || cell.Value is string text && bool.TryParse(text, out var parsed) && parsed;
                        if (check.Checked != on) check.Checked = on;
                        break;
                    case OpposingLanesEditor opposing:
                        var estimated = clock >= 0
                            ? fiveSketch.OppositeExitLaneCount(SignalFiveLegGeometry.DirectionAt(clock), includeOverride: false)
                            : null;
                        opposing.ShowValue(cell.Value?.ToString() ?? "", estimated, 1);
                        break;
                    case RightOperationCombo right:
                        right.ShowOperation(cell.Value?.ToString() ?? "");
                        break;
                    case ComboBox combo when cell is DataGridViewComboBoxCell choices:
                        var items = (choices.Items.Count > 0 ? choices.Items : ((DataGridViewComboBoxColumn)grid().Columns[column]).Items)
                            .Cast<object>().Select(item => item.ToString() ?? "").ToArray();
                        if (!combo.Items.Cast<object>().Select(item => item.ToString() ?? "").SequenceEqual(items))
                        {
                            combo.Items.Clear();
                            combo.Items.AddRange(items);
                        }
                        var index = Array.IndexOf(items, cell.Value?.ToString() ?? "");
                        if (combo.SelectedIndex != index) combo.SelectedIndex = index;
                        break;
                    default:
                        var value = cell.Value?.ToString() ?? "";
                        if (editor.Text != value) editor.Text = value;
                        if (label == RightSignalGreenLabel && shown && editor is TextBox rightGreen)
                        {
                            var green = fivePhases.Rows.Cast<DataGridViewRow>().Sum(phase =>
                                FivePhaseTurns(phase, row).HasFlag(SignalTurn.Right) && TryTime(phase, 2, out var seconds) ? seconds : 0);
                            rightGreen.PlaceholderText = $"현시 {F(green)}";
                        }
                        break;
                }
            }
        }
        finally { syncingFive = false; }
    }
}
