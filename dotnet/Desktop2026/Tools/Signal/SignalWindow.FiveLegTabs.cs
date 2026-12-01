using Khcm.Edition2026;

namespace Khcm.Desktop;

// 5·6-leg input in the same structure as the 3·4-leg one (user decision 2026-12-01): the main tabs 접근로·차로,
// 현시 시간·이동 and 교통량·기타; the plan on the left of the lane page and one tab per leg on the right, from the
// leg at 12 o'clock clockwise. The tables fiveRoads, fiveLanes and fiveVolumes stay the data the 5·6-leg code
// reads and writes; the leg tabs show the lanes of one leg and bind their fields to the cells of that leg's rows.
internal sealed partial class SignalWindow
{
    private readonly TabPage fivePhasePage = new("현시 시간·이동"), fiveTrafficPage = new("교통량·기타");
    private TabControl? fiveLegTabs, fiveTrafficTabs;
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
    private void ArrangeFiveLegPages(TabControl sections, SignalFiveLegGeometry geometry, FlowLayoutPanel lanesBar)
    {
        TabPage Page(string text) => sections.TabPages.Cast<TabPage>().First(page => page.Text == text);
        Control[] Take(TabPage page)
        {
            var controls = page.Controls.Cast<Control>().ToArray();
            page.Controls.Clear();
            return controls;
        }
        fiveFields.Clear();
        var guide = Take(Page("차로별 유도선"));
        var traffic = Take(Page("분석 교통량"));
        var phase = Take(Page("현시 시간·이동"));
        var od = Take(Page("기종점 기록"));
        Take(Page("접근로"));
        Take(Page("차로 구성"));
        var order = geometry.Legs.OrderBy(leg => leg.Clock).ToArray();
        string LegName(SignalFileLeg leg) => SignalDrawingMap.LegDirectionLabel(leg.Clock) is var compass &&
            geometry.Legs.Count(other => SignalDrawingMap.LegDirectionLabel(other.Clock) == compass) > 1
                ? $"{compass}-{order.Where(other => SignalDrawingMap.LegDirectionLabel(other.Clock) == compass).ToList().IndexOf(leg) + 1}" : compass;

        // 접근로·차로: plan | leg tabs (leg fields and its lanes) + 차로별 유도선.
        importedPage.Text = "접근로·차로";
        fiveLegTabs = new TabControl { Dock = DockStyle.Fill };
        var laneEditor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        laneEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var roadFields = FieldFlow();
        BindFive(roadFields, "접근로 이름", () => fiveRoads, 1, true);
        BindFive(roadFields, "갈래 방위", () => fiveRoads, 2, true);
        BindFive(roadFields, "진입 허용", () => fiveRoads, 19, true);
        BindFive(roadFields, "진출 허용", () => fiveRoads, 20, true);
        BindFive(roadFields, "접근 경사 (%)", () => fiveRoads, 4, true);
        BindFive(roadFields, "좌회전 곡선반경 (m)", () => fiveRoads, 5, true);
        BindFive(roadFields, "대향 차로 수 (차로)", () => fiveRoads, 6, true);
        BindFive(roadFields, "우회전 대기공간 (m)", () => fiveRoads, 13, true);
        BindFive(roadFields, "교통섬", () => fiveRoads, 15, true);
        BindFive(roadFields, "교통섬 대기공간 (m)", () => fiveRoads, 14, true);
        BindFive(roadFields, "우회전 부가차로 길이 (m)", () => fiveRoads, 16, true);
        BindFive(roadFields, "우회전 부가차로 폭 (m)", () => fiveRoads, 17, true);
        BindFive(roadFields, "횡단보도 길이 (m)", () => fiveRoads, FiveCrosswalkColumn, true);
        fiveLanes.Columns[0].Visible = false;
        fiveLanes.Dock = DockStyle.Top;
        void FitLanes() => fiveLanes.Height = fiveLanes.ColumnHeadersHeight + Math.Max(fiveLanes.RowTemplate.Height,
            fiveLanes.Rows.GetRowsHeight(DataGridViewElementStates.Visible)) + 4;
        fiveLanes.RowStateChanged += (_, _) => FitLanes();
        fiveLanes.ColumnHeadersHeightChanged += (_, _) => FitLanes();
        foreach (var row in new[] { RowStyle(), RowStyle(), RowStyle(), RowStyle(), RowStyle() }) laneEditor.RowStyles.Add(row);
        lanesBar.Controls[0].Visible = false;
        laneEditor.Controls.Add(lanesBar);
        if (fiveQueueImportNote is not null) laneEditor.Controls.Add(fiveQueueImportNote);
        laneEditor.Controls.Add(fiveLanes);
        laneEditor.Controls.Add(new RoundedGroupBox { Text = "갈래 기하구조", Dock = DockStyle.Top, AutoSize = true, Controls = { roadFields } });
        laneEditor.Controls.Add(WrappedNote("차로 번호는 진행방향의 왼쪽부터 셉니다. 진입을 끄면 갈래는 진출로로만 남고, 진출을 끄면 그 갈래로 나가는 이동류는 계산에서 빠집니다."));
        foreach (var leg in order)
            fiveLegTabs.TabPages.Add(new TabPage(LegName(leg)) { Tag = leg.Id, Padding = new Padding(6) });
        var guidePage = new TabPage("차로별 유도선") { Padding = new Padding(6) };
        foreach (var control in guide) guidePage.Controls.Add(control);
        fiveLegTabs.TabPages.Add(guidePage);
        void ShowLeg()
        {
            if (FiveLegTab(fiveLegTabs) is not int id) return;
            var page = fiveLegTabs.SelectedTab!;
            if (laneEditor.Parent != page) page.Controls.Add(laneEditor);
            if (lanesBar.Controls[0] is ComboBox legChoice)
                legChoice.SelectedIndex = geometry.Legs.Select(leg => leg.Id).ToList().IndexOf(id);
            var rows = fiveLanes.Rows.Cast<DataGridViewRow>().ToArray();
            foreach (var row in rows.Where(row => row.Tag is int tag && tag == id && !row.Visible)) row.Visible = true;
            if (fiveLanes.CurrentRow is { } current && !(current.Tag is int tag && tag == id))
                fiveLanes.CurrentCell = rows.FirstOrDefault(row => row.Tag is int t && t == id)?.Cells[2];
            foreach (var row in rows.Where(row => !(row.Tag is int t && t == id) && row.Visible && row != fiveLanes.CurrentRow)) row.Visible = false;
            FitLanes();
            RefreshFiveFields(id, lanePage: true);
            fiveSketch.Invalidate();
        }
        fiveLegTabs.SelectedIndexChanged += (_, _) => ShowLeg();
        fiveLegTabs.HandleCreated += (_, _) => BeginInvoke(ShowLeg);
        selectFiveLeg = id =>
        {
            foreach (TabPage page in fiveLegTabs.TabPages)
                if (page.Tag is int tag && tag == id) fiveLegTabs.SelectedTab = page;
            ShowLeg();
        };
        fiveSketch.Dock = DockStyle.Fill;
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, Padding = new Padding(10) };
        split.Panel1.Controls.Add(fiveSketch);
        split.Panel2.Controls.Add(fiveLegTabs);
        split.SizeChanged += (_, _) =>
        {
            var distance = (int)(split.Width * .44);
            if (distance > split.Panel1MinSize && split.Width - distance > split.Panel2MinSize && split.SplitterDistance != distance)
                split.SplitterDistance = distance;
        };
        importedPage.Controls.Add(split);

        // 현시 시간·이동: as built.
        fivePhasePage.Controls.Clear();
        foreach (var control in phase) fivePhasePage.Controls.Add(control);

        // 교통량·기타: leg tabs with the volumes by vehicle and movement and the traffic and signal fields, + 기종점 기록.
        fiveTrafficTabs = new TabControl { Dock = DockStyle.Fill };
        var trafficEditor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        trafficEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var row in new[] { RowStyle(), RowStyle(), RowStyle(), RowStyle(), RowStyle() }) trafficEditor.RowStyles.Add(row);
        var matrix = fiveVolumeMatrix = Grid();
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
            if (syncingFive || e.RowIndex < 0 || FiveLegTab(fiveTrafficTabs) is not int id || LegRow(fiveVolumes, id) is not { } row) return;
            row.Cells[FiveVolumeColumns[e.RowIndex, e.ColumnIndex]].Value = matrix[e.ColumnIndex, e.RowIndex].Value?.ToString() ?? "";
        };
        var branchFields = FieldFlow();
        BindFive(branchFields, "분기별 분석", () => fiveVolumes, 7, false);
        trafficEditor.Controls.Add(new RoundedGroupBox
        {
            Text = "교통량 · 버스와 화물차는 중차량으로 합산", Dock = DockStyle.Top, AutoSize = true, Controls = { matrix, branchFields },
        });
        var conditions = FieldFlow();
        BindFive(conditions, "첨두시간계수 (PHF)", () => fiveRoads, 3, false);
        BindFive(conditions, "녹색신호 도착률", () => fiveRoads, 9, false);
        BindFive(conditions, "상류 포화도", () => fiveRoads, 10, false);
        trafficEditor.Controls.Add(new RoundedGroupBox { Text = "교통 조건", Dock = DockStyle.Top, AutoSize = true, Controls = { conditions } });
        var operation = FieldFlow();
        BindFive(operation, "우회전 통행 방법", () => fiveRoads, 11, false);
        BindFive(operation, "우회전 보행녹색 시작 (초)", () => fiveRoads, 7, false);
        BindFive(operation, "우회전 보행녹색 지속시간 (초)", () => fiveRoads, 8, false);
        BindFive(operation, "우회전 부가차로 초기대기 (대)", () => fiveRoads, 18, false);
        BindFive(operation, "KHCS 우회전 녹색 (초)", () => fiveRoads, 12, false);
        trafficEditor.Controls.Add(new RoundedGroupBox { Text = "신호 운영", Dock = DockStyle.Top, AutoSize = true, Controls = { operation } });
        foreach (var note in traffic.OfType<Label>()) trafficEditor.Controls.Add(WrappedNote(note.Text));
        foreach (var leg in order.Where(leg => leg.HasEntry))
            fiveTrafficTabs.TabPages.Add(new TabPage(LegName(leg)) { Tag = leg.Id, Padding = new Padding(6) });
        var odPage = new TabPage("기종점 기록") { Padding = new Padding(6) };
        foreach (var control in od) odPage.Controls.Add(control);
        fiveTrafficTabs.TabPages.Add(odPage);
        void ShowTraffic()
        {
            if (FiveLegTab(fiveTrafficTabs) is not int id || LegRow(fiveVolumes, id) is not { } row) return;
            var page = fiveTrafficTabs.SelectedTab!;
            if (trafficEditor.Parent != page) page.Controls.Add(trafficEditor);
            syncingFive = true;
            try
            {
                var branches = row.Cells[7].Value is true;
                for (var vehicle = 0; vehicle < 3; vehicle++)
                    for (var movement = 0; movement < 5; movement++)
                    {
                        var text = row.Cells[FiveVolumeColumns[vehicle, movement]].Value?.ToString() ?? "";
                        if ((matrix[movement, vehicle].Value?.ToString() ?? "") != text) matrix[movement, vehicle].Value = text;
                    }
                matrix.Columns[3].Visible = matrix.Columns[4].Visible = branches;
            }
            finally { syncingFive = false; }
            RefreshFiveFields(id, lanePage: false);
        }
        fiveTrafficTabs.SelectedIndexChanged += (_, _) => ShowTraffic();
        fiveTrafficTabs.HandleCreated += (_, _) => BeginInvoke(ShowTraffic);
        refreshFiveTabs = () => { ShowLeg(); ShowTraffic(); };
        var trafficView = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10), Controls = { fiveTrafficTabs } };
        while (fiveTrafficPage.Controls.Count > 0) fiveTrafficPage.Controls[0].Dispose();
        fiveTrafficPage.Controls.Add(trafficView);

        // Main tabs: 기본 정보 · 접근로·차로 · 현시 · 교통량 · 결과, as for 3·4 legs.
        var at = tabs.TabPages.IndexOf(importedPage);
        if (!tabs.TabPages.Contains(fivePhasePage)) tabs.TabPages.Insert(at + 1, fivePhasePage);
        if (!tabs.TabPages.Contains(fiveTrafficPage)) tabs.TabPages.Insert(at + 2, fiveTrafficPage);
        foreach (var page in new[] { importedPage, fivePhasePage, fiveTrafficPage }) DesktopTheme.Apply(page);
        foreach (TabPage page in fiveLegTabs.TabPages) DesktopTheme.Apply(page);
        foreach (TabPage page in fiveTrafficTabs.TabPages) DesktopTheme.Apply(page);
        ShowLeg();
        ShowTraffic();

        static RowStyle RowStyle() => new(SizeType.AutoSize);
    }

    private Action<int>? selectFiveLeg;
    private Action? refreshFiveTabs;

    private void BindFive(FlowLayoutPanel parent, string label, Func<DataGridView> grid, int column, bool lanePage)
    {
        var sample = grid().Columns[column];
        Control editor = sample switch
        {
            DataGridViewComboBoxColumn => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList },
            DataGridViewCheckBoxColumn => new CheckBox { Text = label, AutoSize = true },
            _ => new TextBox(),
        };
        var host = new ReferenceField(label, editor, fiveFields.Count)
        {
            Dock = DockStyle.None, MinimumSize = new Size(DesktopTheme.Px(parent, 196), 0), Margin = new Padding(0, 0, 12, 8),
        };
        if (sample.HeaderCell.ToolTipText is { Length: > 0 } tip) new ToolTip().SetToolTip(editor, tip);
        void Store()
        {
            if (syncingFive || FiveLegTab(lanePage ? fiveLegTabs : fiveTrafficTabs) is not int id || LegRow(grid(), id) is not { } row) return;
            var cell = row.Cells[column];
            if (cell.ReadOnly) return;
            object value = editor switch
            {
                CheckBox check => check.Checked,
                ComboBox combo => combo.SelectedItem?.ToString() ?? "",
                _ => editor.Text.Trim(),
            };
            if (!Equals(cell.Value?.ToString(), value.ToString())) cell.Value = value;
        }
        switch (editor)
        {
            case CheckBox check: check.CheckedChanged += (_, _) => Store(); break;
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
            foreach (var (editor, host, grid, column, page, label) in fiveFields.Where(field => field.LanePage == lanePage))
            {
                if (LegRow(grid(), id) is not { } row) continue;
                var cell = row.Cells[column];
                host.Visible = grid().Columns[column].Visible;
                // Special inputs are editable only while checked on the basic tab (user decision 2026-12-01: 5·6지 too).
                editor.Enabled = !cell.ReadOnly && SpecialAllows(label);
                switch (editor)
                {
                    case CheckBox check:
                        var on = cell.Value is true || cell.Value is string text && bool.TryParse(text, out var parsed) && parsed;
                        if (check.Checked != on) check.Checked = on;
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
                        break;
                }
            }
        }
        finally { syncingFive = false; }
    }
}
