using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly TextBox roadName = new();
    private readonly ComboBox entryLanes = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label[] coefficientValues = Enumerable.Range(0, 4).Select(_ => new Label { AutoSize = true }).ToArray();
    private TabControl approachTabs = null!;
    private RoundaboutSplit inputSplit = null!;
    private bool syncingRoad;
    private int lastApproachTab = 1;
    private readonly LinkLabel intersectionSummary = new() { Dock = DockStyle.Top, Height = 28,
        TextAlign = ContentAlignment.MiddleLeft, LinkBehavior = LinkBehavior.HoverUnderline };
    private const int JunctionTab = 0, RoadTab = 1, TrafficTab = 2, LanesTab = 3;

    private Control BuildInput(RoundaboutPlan plan)
    {
        var body = InputStack();
        body.Padding = new Padding(8, 8, 8, 12);
        var basic = BuildFields(("교차로명", name), ("유형", kind),
            ("조사일자", surveyDate), ("조사시간대", surveyTime), ("내접원 (m)", diameter));
        basic.AccessibleName = "회전교차로 기본 정보";
        var intersection = InputStack();
        intersection.Controls.Add(basic);
        intersection.Controls.Add(BuildCoefficients());
        var header = BuildApproachCard(body, intersection);
        ConfigureInputGrid(geometry, "전체 접근로");
        geometry.ReadOnly = true;
        geometry.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        geometry.MultiSelect = false;
        foreach (var col in new[] { 2, 6, 7, ApproachWidthColumn, SplitterIslandColumn }) geometry.Columns[col].Visible = false;
        overviewDisclosure = Accordion("전체 접근로 보기", TightGrid(geometry));
        overviewDisclosure.Visible = approachTabs.SelectedIndex != JunctionTab;
        body.Controls.Add(overviewDisclosure);
        var scroll = new Panel { Name = "roundaboutInputScroll", Dock = DockStyle.Fill, AutoScroll = true };
        scroll.Controls.Add(body);

        var diagram = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, TabIndex = 0 };
        plan.Dock = DockStyle.Fill;
        plan.TabIndex = 1;
        var fold = new RoundedButton { Text = "도면 접기", AccessibleName = "입력 도면 접기", AutoSize = true, Dock = DockStyle.Right, TabIndex = 1 };
        var commands = ApproachCommands(plan, fold);
        commands.TabIndex = 0;
        diagram.Controls.AddRange([plan, commands]);
        var folded = false;
        int HeightForDiagram() => commands.Height + (folded ? 0 : DesktopTheme.Px(this, 200));
        scroll.TabIndex = 1;
        header.TabIndex = 0;
        var editor = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, TabIndex = 1,
            Controls = { scroll, header } };
        inputSplit = new RoundaboutSplit(diagram, editor, HeightForDiagram);
        void UpdateDiagram()
        {
            inputSplit.UpdateSplit();
            fold.Visible = !inputSplit.IsSplit;
            plan.Visible = inputSplit.IsSplit || !folded;
            fold.Text = folded ? "도면 펼치기" : "도면 접기";
            inputSplit.UpdateSplit();
        }
        fold.Click += (_, _) => { folded = !folded; UpdateDiagram(); };
        inputSplit.SizeChanged += (_, _) => UpdateDiagram();
        inputSplit.HandleCreated += (_, _) => UpdateDiagram();
        return inputSplit;
    }

    private Control BuildCoefficients()
    {
        var advanced = BuildFields(("회전차로 수 (기록)", circulation), ("PHF", phf),
            ("중차량 환산계수", equivalent), ("분석기간 (시간)", period));
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Top,
            AccessibleName = "분석 계수 적용값", Margin = Padding.Empty };
        row.Controls.AddRange(coefficientValues);
        var defaults = new RoundaboutInput();
        var regular = new Font(Font, FontStyle.Regular);
        var bold = new Font(Font, FontStyle.Bold);
        row.Disposed += (_, _) => { regular.Dispose(); bold.Dispose(); };
        void Refresh()
        {
            var typeLanes = kind.SelectedIndex == (int)RoundaboutForm.TwoLanes ? 2 : 1;
            Show(0, $"회전 {(circulation.SelectedIndex > 0 ? circulation.SelectedIndex : typeLanes)}차로",
                circulation.SelectedIndex > 0 && circulation.SelectedIndex != typeLanes);
            void Show(int i, string value, bool differs)
            {
                coefficientValues[i].Text = value;
                coefficientValues[i].Font = differs ? bold : regular;
            }
            void Number(int i, string label, TextBox box, double baseline, string unit = "")
            {
                var value = box.Text.Trim();
                var differs = double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands,
                    CultureInfo.CurrentCulture, out var shown) && shown != baseline;
                Show(i, $"· {label} {(value.Length > 0 ? value + unit : "미입력")}", differs);
            }
            Number(1, "PHF", phf, defaults.PeakHourFactor);
            Number(2, "중차량", equivalent, defaults.HeavyEquivalent);
            Number(3, "분석", period, defaults.Period, "시간");
        }
        foreach (var control in new Control[] { phf, equivalent, period }) control.TextChanged += (_, _) => Refresh();
        kind.SelectedIndexChanged += (_, _) => Refresh();
        circulation.SelectedIndexChanged += (_, _) => Refresh();
        Refresh();
        return Accordion("분석 계수", advanced, row);
    }

    private Control? overviewDisclosure;

    private Control BuildApproachCard(TableLayoutPanel body, Control intersection)
    {
        var header = InputStack();
        header.Padding = new Padding(8, 4, 8, 0);
        var selector = new TableLayoutPanel { Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 31),
            ColumnCount = 3, Margin = Padding.Empty };
        selector.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        selector.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopTheme.Px(this, 36)));
        selector.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopTheme.Px(this, 36)));
        approachPicker.Dock = DockStyle.Fill;
        approachPicker.AccessibleName = "선택 접근로";
        approachPicker.TabIndex = 0;
        selector.Controls.Add(approachPicker, 0, 0);
        void AddDirection(string text, string accessibleName, int offset, int column)
        {
            var button = new RoundedButton { Text = text, AccessibleName = accessibleName, Dock = DockStyle.Fill,
                Margin = new Padding(1), TabIndex = column };
            button.Click += (_, _) => MoveApproach(offset);
            selector.Controls.Add(button, column, 0);
        }
        AddDirection("◀", "카드 이전 접근로", -1, 1);
        AddDirection("▶", "카드 다음 접근로", 1, 2);
        selector.TabIndex = 1;
        approachTabs = new TabControl { Dock = DockStyle.Top, AccessibleName = "선택 접근로 편집",
            Height = DesktopTheme.Px(this, 41), TabIndex = 0 };
        var road = InputStack();
        var pedestrian = new TextBox();
        var bypass = BypassEditor("도로 조건 우회전 우회로");
        var operation = Choice(Operations);
        var conflict = Choice(["1", "2"]);
        var from = new TextBox();
        var to = new TextBox();
        var width = new TextBox();
        var island = new CheckBox { Text = "분리섬 있음", AutoSize = true };
        entryLanes.Items.AddRange(["1", "2"]);
        road.Controls.Add(BuildFields(("접근로명", roadName), ("진입 차로 수", entryLanes), ("횡단보행자 (인/시)", pedestrian),
            ("우회로", bypass), ("운영 방식", operation)));
        road.Controls.Add(Accordion("추가 제원", BuildFields(("상충 차로", conflict), ("출발 지점", from),
            ("도착 지점", to), ("접근로 폭 (m)", width), ("분리섬", island))));
        foreach (var (column, editor) in new (int, Control)[] { (0, roadName), (2, conflict), (3, pedestrian),
            (5, operation), (6, from), (7, to), (8, width), (9, island) })
            BindRoadEditor(column, editor);
        entryLanes.SelectionChangeCommitted += (_, _) =>
        {
            if (ApproachIndex is not int index || entryLanes.SelectedIndex < 0) return;
            try { Guard(() => ChangeLaneCount(index, entryLanes.SelectedIndex + 1)); }
            finally { UpdateRoadCard(); }
        };
        ConfigureInputGrid(traffic, "기종점 교통량");
        var volumes = InputStack();
        volumes.Controls.Add(TightGrid(traffic));
        ConfigureInputGrid(lanes, "차로별 허용 이동");
        lanes.Columns[0].Visible = false;
        var markings = InputStack();
        markings.Controls.Add(BuildLaneCard());
        markings.Controls.Add(Accordion("진출로별 상세", TightGrid(lanes)));
        var pages = new (string Label, Control Content)[] { ("교차로", intersection), ("도로 조건", road),
            ("기종점 교통량", volumes), ("차로 구성", markings) };
        foreach (var (label, content) in pages)
        {
            approachTabs.TabPages.Add(new TabPage(label));
            body.Controls.Add(content);
        }
        void SelectTab()
        {
            body.SuspendLayout();
            var selected = approachTabs.SelectedIndex;
            var approach = selected > JunctionTab;
            if (approach) lastApproachTab = selected;
            selector.Visible = intersectionSummary.Visible = approach;
            if (overviewDisclosure is not null) overviewDisclosure.Visible = approach;
            for (var i = 0; i < pages.Length; i++) pages[i].Content.Visible = i == selected;
            body.ResumeLayout(true);
            if (body.Parent is ScrollableControl panel) panel.AutoScrollPosition = Point.Empty;
            InputPlan.Invalidate();
        }
        approachTabs.SelectedIndex = JunctionTab;
        approachTabs.SelectedIndexChanged += (_, _) => SelectTab();
        header.Controls.Add(approachTabs);
        header.Controls.Add(selector);
        intersectionSummary.LinkColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText;
        intersectionSummary.LinkClicked += (_, _) => approachTabs.SelectedIndex = JunctionTab;
        header.Controls.Add(intersectionSummary);
        void Summarize() => intersectionSummary.Text =
            $"{(name.Text.Length == 0 ? "교차로명 미입력" : name.Text)} · {kind.Text} · 내접원 {diameter.Text} m · PHF {phf.Text}";
        foreach (var editor in new Control[] { name, kind, diameter, phf }) editor.TextChanged += (_, _) => Summarize();
        SelectTab();
        return header;
    }

    private static ComboBox Choice(string[] values)
    {
        var editor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        editor.Items.AddRange(values);
        return editor;
    }

    private readonly Dictionary<int, Control> roadEditors = [];

    private void BindRoadEditor(int column, Control editor)
    {
        roadEditors.Add(column, editor);
        void Write()
        {
            if (syncingRoad || ApproachIndex is not int index) return;
            geometry.Rows[index].Cells[column].Value = editor is CheckBox flag ? flag.Checked : editor.Text;
        }
        if (editor is CheckBox check) check.CheckedChanged += (_, _) => Write();
        else editor.TextChanged += (_, _) => Write();
    }

    private void UpdateRoadCard()
    {
        if (ApproachIndex is not int index) return;
        syncingRoad = true;
        try
        {
            var row = geometry.Rows[index];
            foreach (var (column, editor) in roadEditors)
            {
                var value = row.Cells[column].Value;
                if (editor is CheckBox flag) flag.Checked = value is true;
                else if (editor.Text != Convert.ToString(value)) editor.Text = Convert.ToString(value) ?? "";
            }
            var count = Convert.ToInt32(row.Cells[1].Value);
            entryLanes.SelectedIndex = count is 1 or 2 ? count - 1 : -1;
            entryLanes.Enabled = count == 2 || kind.SelectedIndex == (int)RoundaboutForm.TwoLanes;
            UpdateLaneCard();
        }
        finally { syncingRoad = false; }
    }

    private void FilterLaneRows()
    {
        lanes.CurrentCell = null;
        foreach (DataGridViewRow row in lanes.Rows)
            row.Visible = row.Tag is (DataGridViewRow source, int _) && source.Index == ApproachIndex;
        for (var i = 0; i < geometry.Rows.Count; i++)
        {
            lanes.Columns[4 + i].Visible = i != ApproachIndex;
            lanes.Columns[4 + i].ToolTipText = ApproachLabel(i);
            lanes.Columns[4 + i].HeaderText = RoundaboutPlan.DirectionLabel(i, geometry.Rows.Count);
        }
    }

    private static TableLayoutPanel InputStack() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1, GrowStyle = TableLayoutPanelGrowStyle.AddRows, Margin = Padding.Empty,
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
    };

    private static Control Accordion(string title, Control contents, Control? summary = null)
    {
        var stack = InputStack();
        var header = new RoundaboutDisclosure { Text = title, AccessibleName = title, Dock = DockStyle.Top, Height = 31 };
        contents.Visible = false;
        header.Click += (_, _) =>
        {
            header.Expanded = !header.Expanded;
            contents.Visible = header.Expanded;
            stack.PerformLayout();
        };
        stack.Controls.Add(header);
        if (summary is not null)
        {
            header.Summary = summary;
            header.Controls.Add(summary);
        }
        stack.Controls.Add(contents);
        return stack;
    }

    private static Control BuildFields(params (string Label, Control Editor)[] fields)
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, Margin = Padding.Empty,
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var i = 0; i < fields.Length; i++)
        {
            var field = new ReferenceField(fields[i].Label, fields[i].Editor, i);
            field.Margin = new Padding(0, 0, DesktopTheme.Px(grid, 10), DesktopTheme.Px(grid, 5));
            grid.Controls.Add(field, i % 2, i / 2);
        }
        return grid;
    }

    private static void ConfigureInputGrid(DataGridView grid, string title)
    {
        grid.AccessibleName = title;
        grid.ScrollBars = ScrollBars.None;
        grid.Dock = DockStyle.Top;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
    }

    private static Control TightGrid(DataGridView grid)
    {
        void Fit() => grid.Height = grid.ColumnHeadersHeight +
            grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 2;
        grid.RowsAdded += (_, _) => Fit();
        grid.RowsRemoved += (_, _) => Fit();
        grid.RowHeightChanged += (_, _) => Fit();
        grid.RowStateChanged += (_, e) => { if (e.StateChanged == DataGridViewElementStates.Visible) Fit(); };
        grid.ColumnHeadersHeightChanged += (_, _) => Fit();
        Fit();
        return grid;
    }
}
