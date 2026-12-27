using Khcm.Edition2026;

namespace Khcm.Desktop;

// Direction tabs of the 접근로·차로 and 교통량·기타 pages (user request 2026-11-30): one tab per approach, from the
// north leg clockwise (SB, WB, NB, EB). The tables lanes, traffic, rightTraffic and uTurnTraffic stay the data the
// window reads and writes (ReadInput, LoadInput, RefreshViews); the tabs show the rows of one approach and bind
// their fields to the cells of that approach. Each editor keeps a fixed host below the tab header.
internal sealed partial class SignalWindow
{
    private static readonly SignalDirection[] TabOrder =
        [SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound, SignalDirection.Eastbound];
    private static readonly string[] VehicleRows = ["승용차", "버스", "화물차"];
    private static readonly string[] MovementColumns = ["유턴", "좌회전", "직진", "우회전"];
    private const string OpposingLanesLabel = "대향진출로 차로 수 (차로)";

    private readonly TabControl laneDirections = new() { Dock = DockStyle.Fill };
    private readonly TabControl trafficDirections = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel laneEditor = new ScrollTable { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
    private readonly TableLayoutPanel trafficEditor = new ScrollTable { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
    private readonly TrafficVolumeGrid volumeMatrix = new();
    private LaneCountEditor? laneCountEditor;
    private readonly List<BoundField> boundFields = [];
    private bool syncingDirections, rebuildingDirectionTabs;

    private sealed class OpposingLanesEditor : ComboBox
    {
        internal OpposingLanesEditor()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            Items.Add("자동");
            Items.AddRange(Enumerable.Range(1, 8).Select(count => (object)count.ToString()).ToArray());
        }

        internal string StoredValue => SelectedIndex > 0 ? (string)SelectedItem! : "";

        internal void ShowValue(string value, int? estimated, int fallback)
        {
            var automatic = estimated is int count ? $"자동 ({count})" : $"자동 (기본 {fallback})";
            if (!Equals(Items[0], automatic)) Items[0] = automatic;

            // Imported files may contain a count outside the supported range. Keep it visible for correction.
            const int extraIndex = 9;
            if (Items.Count > extraIndex && !Equals(Items[extraIndex], value)) Items.RemoveAt(extraIndex);
            var index = value.Length == 0 ? 0 : Items.IndexOf(value);
            if (index < 0) index = Items.Add(value);
            if (SelectedIndex != index) SelectedIndex = index;
        }
    }

    // A field of one approach, stored in a cell of one of the tables.
    private sealed record BoundField(Control Editor, ReferenceField Host, Func<SignalDirection, DataGridViewCell> Cell, bool LanePage, string Label,
        bool Always = false);

    private SignalDirection? LaneTabDirection => laneDirections.SelectedTab?.Tag as SignalDirection?;
    private SignalDirection? TrafficTabDirection => trafficDirections.SelectedTab?.Tag as SignalDirection?;

    // Storage cell of a vehicle class (승용차, 버스, 화물차) and a movement (유턴, 좌, 직, 우).
    private DataGridViewCell VolumeCell(SignalDirection direction, int vehicle, int movement)
    {
        var i = (int)direction;
        return movement switch
        {
            0 => uTurnTraffic[vehicle switch { 0 => 1, 1 => UTurnBusColumn, _ => 2 }, i],
            1 => traffic[vehicle switch { 0 => 2, 1 => LeftBusColumn, _ => 3 }, i],
            2 => traffic[vehicle switch { 0 => 4, 1 => ThroughBusColumn, _ => 5 }, i],
            _ => rightTraffic[vehicle switch { 0 => 1, 1 => RightBusColumn, _ => 2 }, i],
        };
    }

    private Control BuildLaneDirections()
    {
        // One column as wide as the tab: fields wrap inside it instead of widening the page.
        laneEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 6; i++) laneEditor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lanes.Visible = false;
        laneStrip.LaneClicked += OpenStripLane;
        laneCountEditor = new(laneStrip, DecreaseLaneCount, () =>
        {
            if (LaneTabDirection is not { } direction || !lanes.EndEdit()) return;
            addDirection.SelectedIndex = (int)direction;
            AddLane();
        });
        laneEditor.Controls.Add(laneCountEditor.InCard());
        laneEditor.Controls.Add(queueImportNote);
        laneEditor.Controls.Add(lanes);
        var geometryFields = TrafficConditionRow(rows: 5);
        Bind(geometryFields, "접근로 도로명", d => traffic[1, (int)d], lanePage: true);
        Bind(geometryFields, "접근 경사 (%)", d => traffic[7, (int)d], lanePage: true);
        var leftEquivalent = BuildLeftEquivalentChoice(() => LaneTabDirection is { } direction ? traffic[8, (int)direction] : null);
        geometryFields.Controls.Add(leftEquivalent, 0, 1);
        geometryFields.SetColumnSpan(leftEquivalent, 3);
        geometryFields.SetCellPosition(Bind(geometryFields, "대향진출로 곡선반경 (m)", d => traffic[8, (int)d], lanePage: true), new(0, 2));
        geometryFields.SetCellPosition(Bind(geometryFields, OpposingLanesLabel, d => traffic[9, (int)d], lanePage: true, always: true), new(1, 2));
        var channel = Bind(geometryFields, "우회전 도류화", d => rightTraffic[RightChannelizedColumn, (int)d], lanePage: true, always: true, toggle: true);
        geometryFields.SetCellPosition(channel, new TableLayoutPanelCellPosition(0, 3));
        geometryFields.SetCellPosition(Bind(geometryFields, "우회전 부가차로 길이 (m)", RightAuxiliaryLengthCell, lanePage: true, always: true), new(1, 3));
        var island = Bind(geometryFields, "교통섬 대기공간 길이 (m)", d => rightTraffic[RightIslandColumn, (int)d], lanePage: true);
        geometryFields.SetCellPosition(island, new(0, 4));
        var auxiliaryWidth = Bind(geometryFields, "우회전 부가차로 폭 (m)", d => rightTraffic[RightAuxiliaryWidthColumn, (int)d], lanePage: true);
        geometryFields.SetCellPosition(auxiliaryWidth, new(2, 3));
        var uTurnZone = Bind(geometryFields, "유턴 허용구간 길이 (m)", d => uTurnTraffic[UTurnZoneColumn, (int)d], lanePage: true);
        geometryFields.SetCellPosition(uTurnZone, new(1, 4));
        var uTurnAux = Bind(geometryFields, "유턴 부가차로 길이 (m)", d => uTurnTraffic[UTurnAuxColumn, (int)d], lanePage: true);
        geometryFields.SetCellPosition(uTurnAux, new(2, 4));
        FitApproachGeometryColumns(geometryFields, leftEquivalent, island, auxiliaryWidth, uTurnZone, uTurnAux);
        laneEditor.Controls.Add(new RoundedGroupBox { Text = "접근로 기하구조", Dock = DockStyle.Top, AutoSize = true, Controls = { geometryFields } });
        // The approach's crosswalk in its own group, shown for every approach (user request 2026-12-01). The
        // pedestrian green serves right turns and U-turns on red alike (편람 표 8-10).
        var crosswalkFields = FieldFlow();
        var hasCrosswalk = AddCrosswalkSwitch(crosswalkFields, () =>
            LaneTabDirection is { } direction && !syncingDirections ? rightTraffic[CrosswalkColumn, (int)direction] : null);
        Bind(crosswalkFields, "횡단보도 길이 (m)", d => rightTraffic[CrosswalkColumn, (int)d], lanePage: true, always: true);
        cardinalCrosswalkSwitch = hasCrosswalk;
        laneEditor.Controls.Add(new RoundedGroupBox { Text = "횡단보도", Dock = DockStyle.Top, AutoSize = true, Controls = { crosswalkFields } });
        laneEditor.Controls.Add(WrappedNote("차로 번호는 진행방향의 왼쪽부터 셉니다. 좌회전 환산에 쓸 대향진출로 차로 수나 곡선반경을 선택하세요. 차로 수를 자동으로 두면 도면에서 추정합니다. 우회전 부가차로 길이는 직·우 공용차로의 적용 조건에서 분석에 쓰입니다. 우회전 도류화 표시는 평면도에 쓰입니다. " +
            "보행녹색은 현시 카드에서 편집합니다. 조사값이 없으면 횡단보도 길이로 추정합니다. 시작 시각은 1현시 시작부터의 경과 초입니다."));
        laneDirections.SelectedIndexChanged += (_, _) =>
        {
            laneEditor.AutoScrollPosition = Point.Empty;
            ShowLaneDirection();
        };
        laneDirections.HandleCreated += (_, _) => BeginInvoke(ShowLaneDirection);
        // The approach page was found empty after a new analysis (user report 2026-12-01): show the editor again
        // whenever the tabs become visible.
        laneDirections.VisibleChanged += (_, _) => { if (laneDirections.Visible) ShowLaneDirection(); };
        return HostDirectionEditor(laneDirections, laneEditor);
    }

    private Control BuildTrafficDirections()
    {
        trafficEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 4; i++) trafficEditor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        volumeMatrix.Dock = DockStyle.Top;
        volumeMatrix.RowHeadersVisible = true;
        volumeMatrix.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.AutoSizeToAllHeaders;
        volumeMatrix.ScrollBars = ScrollBars.None;
        volumeMatrix.AccessibleName = "차종별 이동류 교통량 (대/시)";
        foreach (var movement in MovementColumns) Column(volumeMatrix, movement + "\n(대/시)");
        foreach (var vehicle in VehicleRows) volumeMatrix.Rows[volumeMatrix.Rows.Add()].HeaderCell.Value = vehicle;
        void FitMatrix() => volumeMatrix.Height = volumeMatrix.ColumnHeadersHeight + volumeMatrix.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 3;
        volumeMatrix.ColumnHeadersHeightChanged += (_, _) => FitMatrix();
        FitMatrix();
        volumeMatrix.CellValueChanged += (_, e) =>
        {
            if (syncingDirections || e.RowIndex < 0 || e.ColumnIndex < 0 || TrafficTabDirection is not { } direction ||
                volumeMatrix[e.ColumnIndex, e.RowIndex].ReadOnly) return;
            VolumeCell(direction, e.RowIndex, e.ColumnIndex).Value = volumeMatrix[e.ColumnIndex, e.RowIndex].Value?.ToString() ?? "";
        };
        volumeMatrix.CellEndEdit += (_, e) =>
        {
            if (e.ColumnIndex == 0 && IsHandleCreated) BeginInvoke(ShowTrafficDirection);
        };
        trafficEditor.Controls.Add(new RoundedGroupBox
        {
            Text = "교통량 · 버스와 화물차는 중차량으로 합산", Dock = DockStyle.Top, AutoSize = true, Controls = { volumeMatrix },
        });
        var conditions = TrafficConditionRow();
        var phf = Bind(conditions, "첨두시간계수 (PHF)", d => traffic[6, (int)d], lanePage: false);
        var bulk = BuildBulkPhf(() => Geometry().Keys.Select(direction => traffic[6, (int)direction]).ToArray(), phf);
        var surveys = FieldFlow();
        Bind(surveys, "녹색신호 도착률", d => traffic[11, (int)d], lanePage: false);
        Bind(surveys, "상류 포화도", d => traffic[10, (int)d], lanePage: false);
        Bind(surveys, AuxiliaryQueueLabel, d => rightTraffic[RightAuxiliaryQueueColumn, (int)d], lanePage: false);
        trafficEditor.Controls.Add(TrafficConditionsCard(conditions, bulk, BuildSurveyValues(surveys)));
        trafficEditor.Controls.Add(WrappedNote("우회전 금지와 전용신호, 보행녹색은 ‘현시 시간·이동’에서 설정합니다."));
        trafficDirections.Deselecting += (_, e) => e.Cancel |= !volumeMatrix.FinishVolume();
        trafficDirections.SelectedIndexChanged += (_, _) => ShowTrafficDirection();
        trafficDirections.HandleCreated += (_, _) => BeginInvoke(ShowTrafficDirection);
        trafficDirections.VisibleChanged += (_, _) => { if (trafficDirections.Visible) ShowTrafficDirection(); };
        tabs.SelectedIndexChanged += (_, _) =>
        {
            if (tabs.SelectedTab == trafficPage) ShowTrafficDirection();
            else if (tabs.SelectedTab == lanePage) ShowLaneDirection();
        };
        return HostDirectionEditor(trafficDirections, trafficEditor);
    }

    private void DecreaseLaneCount()
    {
        if (LaneTabDirection is not { } direction || !lanes.EndEdit()) return;
        var rows = lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray();
        if (rows.Length == 0 || !ConfirmLastUTurnLaneChange(rows[^1], SignalTurn.None)) return;
        // A zero-lane approach remains available for editing, as it is in a new analysis.
        if (rows.Length == 1) emptyLegs.Add(direction);
        lanes.Rows.Remove(rows[^1]);
        Changed();
    }

    // WinForms may hide the first native TabPage without raising a selection change when the same tab is reused
    // during loading. Keep the shared editor as a sibling of the tabs so page visibility cannot hide its content.
    private static Panel HostDirectionEditor(TabControl tabs, Control editor)
    {
        var editorHost = new DirectionEditorHost(tabs) { Dock = DockStyle.Fill, Padding = new Padding(8), TabIndex = 1, Controls = { editor } };
        tabs.TabIndex = 0;
        tabs.Dock = DockStyle.Top;
        var view = new Panel { Dock = DockStyle.Fill, Controls = { editorHost, tabs } };
        TabHeader.FitToContent(tabs);
        void SetEditorVisibility() => editorHost.Visible = tabs.TabCount > 0;
        tabs.ControlAdded += (_, _) => SetEditorVisibility();
        tabs.ControlRemoved += (_, _) => SetEditorVisibility();
        SetEditorVisibility();
        return view;
    }

    private sealed class DirectionEditorHost(TabControl tabs) : Panel
    {
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (tabs.TabCount > 1 && keyData is (Keys.Control | Keys.Tab) or (Keys.Control | Keys.Shift | Keys.Tab))
            {
                var step = keyData.HasFlag(Keys.Shift) ? -1 : 1;
                tabs.SelectedIndex = (tabs.SelectedIndex + step + tabs.TabCount) % tabs.TabCount;
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // A note that wraps to the width of its column.
    private static Label WrappedNote(string text)
    {
        var note = new SpacedLabel { Text = text, Padding = new Padding(8), AutoSize = false, Dock = DockStyle.Top };
        (int Width, Font Font, string Text, int Dpi) last = default;
        void Fit()
        {
            if (!note.Visible) return;
            var key = (note.Width, note.Font, note.Text, note.DeviceDpi);
            if (last == key) return;
            last = key;
            var height = note.HeightFor(note.Width);
            if (note.Height == height) return;
            note.Height = height;
            // The page is often being laid out right now and ignores the change. It would keep the scroll range of the old height.
            if (note.IsHandleCreated)
                note.BeginInvoke(() => { if (!note.IsDisposed && note.Parent is ScrollTable page) page.PerformLayout(); });
        }
        note.SizeChanged += (_, _) => Fit();
        note.FontChanged += (_, _) => Fit();
        note.TextChanged += (_, _) => Fit();
        note.VisibleChanged += (_, _) => Fit();
        return note;
    }

    private static void FitApproachGeometryColumns(TableLayoutPanel grid, Control leftEquivalent,
        ReferenceField island, ReferenceField auxiliaryWidth, ReferenceField uTurnZone, ReferenceField uTurnAux)
    {
        const int minimumColumnWidth = 160;
        bool queued = false;

        void Schedule()
        {
            if (!grid.IsHandleCreated || queued) return;
            queued = true;
            grid.BeginInvoke((Action)(() =>
            {
                queued = false;
                if (grid.IsDisposed || grid.ClientSize.Width <= grid.Padding.Horizontal) return;

                var columnWidth = (grid.ClientSize.Width - grid.Padding.Horizontal) / 3;
                var columns = columnWidth >= DesktopTheme.Px(grid, minimumColumnWidth) &&
                    grid.Controls.OfType<ReferenceField>().All(field =>
                        field.GetPreferredSize(new Size(columnWidth - field.Margin.Horizontal, 0)).Height <=
                        field.GetPreferredSize(new Size(4096, 0)).Height)
                    ? 3 : 2;
                if (columns == grid.ColumnCount) return;

                grid.SuspendLayout();
                try
                {
                    var wide = columns == 3;
                    if (wide)
                    {
                        grid.ColumnCount = 3;
                        grid.SetColumnSpan(leftEquivalent, 3);
                    }
                    grid.SetCellPosition(island, wide ? new(0, 4) : new(1, 4));
                    grid.SetCellPosition(auxiliaryWidth, wide ? new(2, 3) : new(0, 4));
                    grid.SetCellPosition(uTurnZone, wide ? new(1, 4) : new(0, 5));
                    grid.SetCellPosition(uTurnAux, wide ? new(2, 4) : new(1, 5));
                    grid.SetColumnSpan(leftEquivalent, columns);
                    grid.ColumnCount = columns;
                    grid.RowCount = wide ? 5 : 6;
                    grid.ColumnStyles.Clear();
                    for (var column = 0; column < columns; column++)
                        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
                }
                finally
                {
                    grid.ResumeLayout();
                }
            }));
        }

        grid.HandleCreated += (_, _) => Schedule();
        grid.SizeChanged += (_, _) => Schedule();
        grid.DpiChangedAfterParent += (_, _) => Schedule();
    }

    private static TableLayoutPanel TrafficConditionRow(int rows = 1)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3, RowCount = rows, GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            Padding = new Padding(8, 8, 0, 0),
        };
        for (var column = 0; column < row.ColumnCount; column++)
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / row.ColumnCount));
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        return row;
    }

    // Fields wrap to the width; the height follows the wrapped rows (an auto-sized flow panel keeps one row).
    private static FlowLayoutPanel FieldFlow()
    {
        var flow = new FlowLayoutPanel { Dock = DockStyle.Top, WrapContents = true, Padding = new Padding(8, 8, 0, 0) };
        void Fit()
        {
            if (flow.Width <= 0) return;
            var height = flow.GetPreferredSize(new Size(flow.Width, 0)).Height;
            if (flow.Height != height) flow.Height = height;
        }
        flow.SizeChanged += (_, _) => Fit();
        flow.Layout += (_, _) => { if (flow.IsHandleCreated) flow.BeginInvoke(Fit); };
        flow.HandleCreated += (_, _) => Fit();
        return flow;
    }

    private ReferenceField Bind(Control parent, string label, Func<SignalDirection, DataGridViewCell> cell, bool lanePage,
        Func<SignalDirection, DataGridViewCell>? mirror = null, bool always = false, bool toggle = false)
    {
        var sample = cell(SignalDirection.Northbound);
        Control editor = label == OpposingLanesLabel ? new OpposingLanesEditor() :
            toggle ? new ToggleSwitch { Text = "사용", AutoSize = true } :
            sample is DataGridViewComboBoxCell ? new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList } : new TextBox();
        var host = new ReferenceField(label, editor, boundFields.Count)
        {
            Dock = parent is TableLayoutPanel ? DockStyle.Fill : DockStyle.None,
            MinimumSize = parent is TableLayoutPanel ? Size.Empty : new Size(DesktopTheme.Px(parent, 200), 0),
            Margin = new Padding(0, 0, 8, 8),
        };
        if ((SurveyHelp(label) ?? sample.OwningColumn?.ToolTipText) is { Length: > 0 } tip)
        {
            var tooltip = new MotionToolTip();
            tooltip.SetToolTip(editor, tip);
            editor.Disposed += (_, _) => tooltip.Dispose();
        }
        ObserveTrafficCondition(host, editor, label);
        var field = new BoundField(editor, host, cell, lanePage, label, always);
        void Store()
        {
            var direction = lanePage ? LaneTabDirection : TrafficTabDirection;
            if (syncingDirections || direction is not { } current) return;
            var target = cell(current);
            if (target.ReadOnly) return;
            var value = editor switch
            {
                ToggleSwitch check => check.Checked ? Channelized : NotChannelized,
                OpposingLanesEditor opposing => opposing.StoredValue,
                ComboBox combo => combo.SelectedItem?.ToString() ?? "",
                _ => editor.Text.Trim(),
            };
            if (!SameConditionText(label, target.Value?.ToString(), value))
            {
                target.Value = value;
                if (label == "우회전 부가차로 길이 (m)" && target.ColumnIndex == 5)
                    rightTraffic[DecelerationDrawingColumn, (int)current].Value = "";
            }
            if (mirror?.Invoke(current) is { ReadOnly: false } copy && (copy.Value?.ToString() ?? "") != value) copy.Value = value;
        }
        if (editor is ComboBox choice) choice.SelectedIndexChanged += (_, _) => Store();
        else if (editor is ToggleSwitch check) check.CheckedChanged += (_, _) => Store();
        else editor.TextChanged += (_, _) => Store();
        boundFields.Add(field);
        parent.Controls.Add(host);
        return host;
    }

    private static void ObserveTrafficCondition(ReferenceField host, Control editor, string label)
    {
        if (TrafficConditionMinimum(label) is null) return;
        editor.TextChanged += (_, _) => host.SetValidationMessage(TrafficConditionMessage(label, editor.Text));
        if (label == "첨두시간계수 (PHF)")
            editor.Leave += (_, _) =>
            {
                if (TryPhf(editor.Text, out var phf)) editor.Text = DisplayPhf(phf);
            };
    }

    private static bool SameConditionText(string label, string? current, string? value) =>
        string.Equals(current ?? "", value ?? "", StringComparison.Ordinal) ||
        label == "첨두시간계수 (PHF)" && TryPhf(current, out var stored) && TryPhf(value, out var entered) && stored == entered;

    private static double? TrafficConditionMinimum(string label) => label switch
    {
        "첨두시간계수 (PHF)" => .01,
        "녹색신호 도착률" or "상류 포화도" => 0,
        _ => null,
    };

    private static string? TrafficConditionMessage(string label, string text)
    {
        if (TrafficConditionMinimum(label) is not { } minimum) return null;
        var value = text.Trim();
        if (minimum == 0 && value.Length == 0) return null;
        if (!TrySignalNumber(value, out var number)) return $"{label}은 숫자여야 합니다.";
        return number < minimum || number > 1 ? $"{label}은 {F(minimum)} 이상 1 이하여야 합니다." : null;
    }

    private bool ConfirmTrafficConditions()
    {
        var directionTabs = fiveLegTemplate is null ? trafficDirections : fiveTrafficTabs;
        if (directionTabs is null) return true;
        var errors = new List<(TabPage Page, Control Editor, string Message)>();
        var approachesWithLanes = fiveLegTemplate is null
            ? lanes.Rows.Cast<DataGridViewRow>().Select(row => row.Tag).OfType<SignalDirection>().ToHashSet()
            : null;
        foreach (TabPage page in directionTabs.TabPages)
        {
            if (page.Tag is SignalDirection direction && approachesWithLanes?.Contains(direction) == true)
            {
                foreach (var field in boundFields.Where(field => !field.LanePage && TrafficConditionMinimum(field.Label).HasValue))
                    Collect(page, field.Editor, field.Cell(direction), field.Label);
            }
            else if (page.Tag is int id && LegRow(fiveRoads, id) is { } road && road.Cells[19].Value is true)
            {
                foreach (var field in fiveFields.Where(field => !field.LanePage && TrafficConditionMinimum(field.Label).HasValue))
                    Collect(page, field.Editor, road.Cells[field.Column], field.Label);
            }
        }
        if (errors.Count == 0) return true;
        var first = errors[0];
        AppMessage.Show(this, $"입력 오류 {errors.Count}개\n{first.Page.Text} {first.Message}",
            "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        tabs.SelectedTab = trafficPage;
        directionTabs.SelectedTab = first.Page;
        var host = ReferenceField.Of(first.Editor);
        for (var parent = host.Parent; parent is not null; parent = parent.Parent)
            if (parent is ScrollableControl { AutoScroll: true } scroll) scroll.ScrollControlIntoView(host);
        first.Editor.Focus();
        return false;

        void Collect(TabPage page, Control editor, DataGridViewCell cell, string label)
        {
            if (!cell.ReadOnly && TrafficConditionMessage(label, cell.Value?.ToString() ?? "") is { } message)
                errors.Add((page, editor, message));
        }
    }

    // Tabs for the approaches that have lanes, from the north leg clockwise. Called after every refresh.
    private void RefreshDirectionTabs()
    {
        var present = Geometry().Keys.ToHashSet();
        var order = TabOrder.Where(present.Contains).ToArray();
        rebuildingDirectionTabs = true;
        try
        {
            SyncTabs(laneDirections, order);
            SyncTabs(trafficDirections, order);
        }
        finally { rebuildingDirectionTabs = false; }
        ShowLaneDirection();
        ShowTrafficDirection();
    }

    private static void SyncTabs(TabControl tabs, SignalDirection[] order)
    {
        var current = tabs.TabPages.Cast<TabPage>().Select(page => (SignalDirection)page.Tag!).ToArray();
        if (current.SequenceEqual(order)) return;
        var selected = tabs.SelectedTab?.Tag as SignalDirection?;
        tabs.SuspendLayout();
        foreach (TabPage page in tabs.TabPages.Cast<TabPage>().ToArray())
        {
            tabs.TabPages.Remove(page);
            page.Dispose();
        }
        foreach (var direction in order)
        {
            var page = new TabPage(SignalDrawingMap.DirectionLabel(direction)) { Tag = direction, Padding = new Padding(8) };
            DesktopTheme.Apply(page);
            tabs.TabPages.Add(page);
        }
        // A tab control without a window handle reports no selection: select explicitly.
        tabs.SelectedIndex = selected is { } keep && Array.IndexOf(order, keep) is var index and >= 0 ? index : order.Length > 0 ? 0 : -1;
        tabs.ResumeLayout();
    }

    private void SelectLaneDirection(SignalDirection direction)
    {
        foreach (TabPage page in laneDirections.TabPages)
            if (Equals(page.Tag, direction)) laneDirections.SelectedTab = page;
    }

    // Makes a lane the current one: its approach tab first, so the row is shown.
    private void FocusLane(DataGridViewRow row)
    {
        if (row.DataGridView != lanes) return;
        if (row.Tag is SignalDirection direction) SelectLaneDirection(direction);
        if (!row.Visible) row.Visible = true;
        lanes.CurrentCell = row.Cells[2];
    }

    private void SelectTrafficDirection(SignalDirection direction)
    {
        foreach (TabPage page in trafficDirections.TabPages)
            if (Equals(page.Tag, direction)) trafficDirections.SelectedTab = page;
    }

    private void ShowLaneDirection()
    {
        if (rebuildingDirectionTabs || fiveLegTemplate is not null) return;
        // A tab control that lost its selection while its pages were replaced selects its first page.
        if (laneDirections.SelectedTab is null && laneDirections.TabCount > 0) laneDirections.SelectedIndex = 0;
        if (LaneTabDirection is not { } direction) return;
        addDirection.SelectedIndex = (int)direction;
        var rows = lanes.Rows.Cast<DataGridViewRow>().ToArray();
        // Show this approach first: the current cell may only move to a visible row, and the current row may
        // not be hidden.
        foreach (var row in rows.Where(row => Equals(row.Tag, direction) && !row.Visible)) row.Visible = true;
        if (lanes.CurrentRow is { } current && !Equals(current.Tag, direction))
        {
            lanes.EndEdit();
            lanes.CurrentCell = rows.FirstOrDefault(row => Equals(row.Tag, direction))?.Cells[2];
        }
        foreach (var row in rows.Where(row => !Equals(row.Tag, direction) && row.Visible && row != lanes.CurrentRow))
            row.Visible = false;
        RefreshBoundFields(direction, lanePage: true);
        RefreshLaneStrip();
    }

    private void ShowTrafficDirection()
    {
        // A native show-window notification may arrive while the grid releases its columns.
        if (Disposing || IsDisposed || volumeMatrix.Disposing || volumeMatrix.IsDisposed ||
            volumeMatrix.Columns.Count != MovementColumns.Length ||
            rebuildingDirectionTabs || fiveLegTemplate is not null) return;
        if (trafficDirections.SelectedTab is null && trafficDirections.TabCount > 0) trafficDirections.SelectedIndex = 0;
        if (TrafficTabDirection is not { } direction) return;
        var hasUTurnLane = HasUTurnLane(direction);
        var showUTurn = hasUTurnLane || UTurnVolumeRestriction(direction).Description is not null;
        // A correction to the last invalid value can arrive while the grid finishes its own edit.
        if (!showUTurn && volumeMatrix.CurrentCell?.ColumnIndex == 0 && volumeMatrix.IsCurrentCellInEditMode) return;
        syncingDirections = true;
        try
        {
            if (!showUTurn && volumeMatrix.CurrentCell?.ColumnIndex == 0) volumeMatrix.CurrentCell = null;
            volumeMatrix.Columns[0].Visible = showUTurn;
            var available = Geometry().Keys.ToHashSet();
            for (var movement = 0; movement < MovementColumns.Length; movement++)
            {
                var restricted = movement == 0 && !hasUTurnLane ? MissingUTurnVolumes :
                    CardinalVolumeRestriction(direction, movement, available);
                volumeMatrix.Columns[movement].HeaderCell.ToolTipText = restricted ?? "";
                for (var vehicle = 0; vehicle < VehicleRows.Length; vehicle++)
                {
                    var source = VolumeCell(direction, vehicle, movement);
                    volumeMatrix.ShowVolume(movement, vehicle, source.Value?.ToString(), restricted);
                }
            }
            volumeMatrix.ResetBlockedSelection();
        }
        finally { syncingDirections = false; }
        RefreshBoundFields(direction, lanePage: false);
        refreshCardinalBulkPhf?.Invoke();
    }


    private void RefreshBoundFields(SignalDirection direction, bool lanePage)
    {
        syncingDirections = true;
        try
        {
            var crossing = rightTraffic[CrosswalkColumn, (int)direction];
            var hasUTurnLane = HasUTurnLane(direction);
            if (lanePage && cardinalCrosswalkSwitch is { } hasCrosswalk)
                RefreshCrosswalk(hasCrosswalk, crossing);
            if (lanePage) updateCardinalLeftEquivalent?.Invoke();
            else RefreshThroughQueueFields(direction);
            foreach (var field in boundFields.Where(field => field.LanePage == lanePage))
            {
                var cell = field.Cell(direction);
                var shown = field.Always || cell.OwningColumn?.Visible != false && cell.OwningRow?.Visible != false;
                if (lanePage && cell.OwningRow?.DataGridView == rightTraffic)
                {
                    if (cell.ColumnIndex == RightAuxiliaryWidthColumn) shown &= !cell.ReadOnly;
                    if (cell.ColumnIndex == RightIslandColumn)
                        shown &= !cell.ReadOnly && (ChannelizedForSketch(direction) || Cell(cell.OwningRow, RightIslandColumn).Length > 0);
                }
                if (field.Label == AuxiliaryQueueLabel) shown &= !cell.ReadOnly;
                if (cell.OwningRow?.DataGridView == uTurnTraffic)
                {
                    shown &= hasUTurnLane;
                    if (cell.ColumnIndex is 4 or 5) shown &= !cell.ReadOnly;
                    if (cell.ColumnIndex is UTurnZoneColumn or UTurnAuxColumn) shown = hasUTurnLane;
                }
                field.Host.Visible = shown;
                if (lanePage && cell.DataGridView == traffic && cell.ColumnIndex is 8 or 9)
                    SetLeftEquivalentField(field.Host, cell, isRadius: cell.ColumnIndex == 8, useRadius: UsesLeftRadius(traffic[8, (int)direction]));
                else field.Editor.Enabled = !cell.ReadOnly;
                var value = cell.Value?.ToString() ?? "";
                if (field.Label == "첨두시간계수 (PHF)" && !field.Editor.Focused && TryPhf(value, out var factor)) value = DisplayPhf(factor);
                if (field.Label == "횡단보도 길이 (m)") field.Editor.Enabled &= CrosswalkEnabled(cell);
                if (field.Editor is ToggleSwitch check) check.Checked = value == Channelized;
                else if (field.Editor is OpposingLanesEditor opposing)
                    opposing.ShowValue(value, sketch.OppositeExitLaneCount(direction, includeOverride: false), 2);
                else if (field.Editor is ComboBox combo && cell is DataGridViewComboBoxCell choices)
                {
                    var items = choices.Items.Cast<object>().Select(item => item.ToString() ?? "").ToArray();
                    if (!combo.Items.Cast<object>().Select(item => item.ToString() ?? "").SequenceEqual(items))
                    {
                        combo.Items.Clear();
                        combo.Items.AddRange(items);
                    }
                    var index = Array.IndexOf(items, value);
                    if (combo.SelectedIndex != index) combo.SelectedIndex = index;
                }
                else if (field.Editor is TextBox box)
                {
                    if (box.Text != value) box.Text = value;
                    if (field.Label == RightSignalGreenLabel && shown)
                    {
                        var green = phases.Rows.Cast<DataGridViewRow>().Sum(row =>
                            PhaseTurn(row, 5 + (int)direction).HasFlag(SignalTurn.Right) && TryTime(row, 1, out var seconds) ? seconds : 0);
                        box.PlaceholderText = $"현시 {F(green)}";
                    }
                    if (field.Label == "우회전 부가차로 길이 (m)" && cell.ColumnIndex == 5)
                        box.PlaceholderText = RightLength(direction, DecelerationDrawingColumn) is > 0 and var legacy
                            ? $"{F(legacy)} (도면값)" : "";
                    else if (field.Label == "우회전 부가차로 길이 (m)") box.PlaceholderText = "";
                }
            }
        }
        finally { syncingDirections = false; }
    }
}
