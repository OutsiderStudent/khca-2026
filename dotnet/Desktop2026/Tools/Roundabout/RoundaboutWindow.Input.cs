using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly TextBox roadName = new();
    private TabControl approachTabs = null!;
    private bool syncingApproachTabs;
    private bool syncingRoad;

    private Control BuildInput(RoundaboutPlan plan)
    {
        var fields = InputStack();
        fields.AccessibleName = "회전교차로 기본 정보";
        fields.Padding = new Padding(8, 6, 0, 4);
        fields.Controls.Add(new ReferenceField("교차로명", name, 0));
        fields.Controls.Add(JunctionInputLayout.Columns(new ReferenceField("조사일자", surveyDate, 1),
            new ReferenceField("분석시간대", surveyTime, 2), 50));
        fields.Controls.Add(new Label { Text = "유형", AutoSize = true });
        fields.Controls.Add(ChoiceCards("유형", kind));
        var defaults = new RoundaboutInput();
        fields.Controls.Add(new ReferenceField("내접원 (m)", diameter, 3));
        fields.Controls.Add(new ReferenceField("분석기간 (시간)", period, 4));
        diameter.PlaceholderText = $"{defaults.Diameter} (기본값)";
        period.PlaceholderText = $"{defaults.Period:0.00} (기본값)";
        phf.PlaceholderText = $"{defaults.PeakHourFactor:0.00} (기본값)";
        equivalent.PlaceholderText = $"{defaults.HeavyEquivalent:0.00} (기본값)";
        var coefficients = BuildFields(3, ("PHF", phf), ("중차량 환산계수", equivalent), ("회전차로 수 (기록)", circulation));
        var factorField = ReferenceField.Of(phf);
        factorField.AddRestoreButton(DefaultHints.TextReset(phf, defaults.PeakHourFactor.ToString("0.00", CultureInfo.CurrentCulture)));
        circulation.AccessibleName = "회전차로 수 (기록)";
        circulation.Enabled = false;
        fields.Controls.Add(laneWarning);
        var coefficientCard = new RoundedGroupBox
        {
            Text = "분석 계수", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(9, 5, 9, 4),
            Margin = new Padding(0, 4, 8, 0), Controls = { coefficients },
        };

        plan.Dock = DockStyle.Fill;
        plan.MinimumSize = new Size(0, DesktopTheme.Px(this, 305));
        plan.LegMenuRequested += (index, location) => ShowPlanMenu(plan, index, location);

        approachTabs = new TabControl
        {
            Dock = DockStyle.Top, AccessibleName = "교통량 입력 접근로", Height = DesktopTheme.Px(this, 38),
        };
        approachTabs.SelectedIndexChanged += (_, _) =>
        {
            if (syncingApproachTabs || loadingInput || approachTabs.SelectedIndex < 0) return;
            if (!SelectApproach(approachTabs.SelectedIndex)) SyncApproachTabs();
        };
        TabHeader.FitToContent(approachTabs);

        ConfigureInputGrid(traffic, "접근로별 첨두 교통량 입력표");
        traffic.RowHeadersVisible = true;
        traffic.RowHeadersWidth = DesktopTheme.Px(this, 55);
        traffic.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        var trafficCard = new RoundedGroupBox
        {
            Text = "교통량", Dock = DockStyle.Top, AutoSize = true, Controls = { TightGrid(traffic) },
        };
        var laneCard = BuildLaneCard();
        laneCard.Margin = new Padding(0, 0, 8, 0);
        ConfigureInputGrid(lanes, "차로별 허용 이동");
        lanes.Columns[0].Visible = false;

        ConfigureInputGrid(geometry, "전체 접근로");
        foreach (DataGridViewColumn column in geometry.Columns)
            column.ReadOnly = column.Index is not (0 or 3 or 4 or 5 or 6 or 7);
        geometry.SelectionMode = DataGridViewSelectionMode.CellSelect;
        geometry.CellValidating += (_, e) =>
        {
            if (loadingInput || !geometry.IsCurrentCellInEditMode || e.RowIndex < 0) return;
            var cell = geometry[e.ColumnIndex, e.RowIndex];
            if (e.ColumnIndex == 3)
            {
                e.Cancel = ParseVolume(e.FormattedValue) is null;
                cell.ErrorText = e.Cancel ? "횡단보행자는 0 이상의 숫자를 입력하세요." : "";
            }
            if (e.ColumnIndex == 4 && Equals(e.FormattedValue, BypassTypes[0]) && !Equals(cell.Value, BypassTypes[0]))
                e.Cancel = !ConfirmBypassOff(e.RowIndex);
        };
        geometry.MultiSelect = false;
        geometry.Columns[6].DisplayIndex = 1;
        geometry.Columns[7].DisplayIndex = 2;
        geometry.ScrollBars = ScrollBars.Horizontal;
        foreach (DataGridViewColumn column in geometry.Columns)
            if (column.Visible) column.MinimumWidth = DesktopTheme.Px(geometry, 94);
        geometry.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex is 4 or 5 && geometry.CurrentCell == geometry[e.ColumnIndex, e.RowIndex]
                && geometry.BeginEdit(true) && geometry.EditingControl is ComboBox list) list.DroppedDown = true;
        };
        foreach (var column in new[] { 2, ApproachWidthColumn, SplitterIslandColumn }) geometry.Columns[column].Visible = false;
        var overview = Accordion("전체 접근로 보기", TightGrid(geometry));

        var body = InputStack();
        body.Padding = new Padding(8, 0, 8, 10);
        body.Controls.Add(JunctionInputLayout.Columns(fields, plan, 42));
        body.Controls.Add(coefficientCard);
        body.Controls.Add(new Label { Text = "접근로별 첨두 교통량 (대/시)", AutoSize = true, Padding = new Padding(0, 4, 4, 4) });
        body.Controls.Add(approachTabs);
        body.Controls.Add(JunctionInputLayout.Columns(laneCard, trafficCard, 60));
        body.Controls.Add(BuildRoadCard());
        // Keep the lane rows as backing data for the editor opened from the marking card.
        lanes.Visible = false;
        lanes.TabStop = false;
        body.Controls.Add(lanes);
        body.Controls.Add(overview);
        // Keep the expanded table's bottom clear of the scroll viewport after the lane card reflows.
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 24), Margin = Padding.Empty });
        return new Panel { Name = "roundaboutInputScroll", Dock = DockStyle.Fill, AutoScroll = true, Controls = { body } };
    }

    private Control BuildRoadCard()
    {
        var pedestrian = new TextBox();
        var operation = Choice(Operations);
        var conflict = Choice(["1", "2"]);
        var island = new ToggleSwitch { Text = "분리섬 있음", AutoSize = true };
        foreach (var (column, editor) in new (int, Control)[] { (0, roadName), (2, conflict), (3, pedestrian),
            (5, operation), (SplitterIslandColumn, island) })
            BindRoadEditor(column, editor);
        var contents = InputStack();
        contents.Padding = new Padding(8);
        contents.Controls.Add(BuildFields(3, ("접근로명", roadName), ("운영 방식", ChoiceCards("운영 방식", operation)),
            ("횡단보행자 (인/시)", pedestrian), ("상충 차로", conflict),
            ("분리섬", island)));
        contents.Controls.Add(new Label { Text = "선택한 접근로의 운영 방식과 도로 제원을 입력하세요.", AutoSize = true });
        return new RoundedGroupBox { Text = "도로 조건", Dock = DockStyle.Top, AutoSize = true, Controls = { contents } };
    }

    private Control ChoiceCards(string label, ComboBox options)
    {
        var cards = new TableLayoutPanel
        {
            AccessibleName = label, AccessibleRole = AccessibleRole.Grouping, ColumnCount = options.Items.Count,
            RowCount = 1, Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 58), Margin = new Padding(0, 0, 4, 10),
        };
        for (var i = 0; i < options.Items.Count; i++)
        {
            var index = i;
            var card = JunctionInputLayout.ChoiceCard(options.Items[i]!.ToString()!);
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / options.Items.Count));
            cards.Controls.Add(card, i, 0);
            card.CheckedChanged += (_, _) => { if (card.Checked) options.SelectedIndex = index; };
            options.SelectedIndexChanged += (_, _) => { if (options.SelectedIndex == index) card.Checked = true; };
            card.Checked = options.SelectedIndex == index;
        }
        cards.Disposed += (_, _) => options.Dispose();
        return cards;
    }

    private void SyncApproachTabs()
    {
        syncingApproachTabs = true;
        try
        {
            while (approachTabs.TabCount > geometry.Rows.Count)
                approachTabs.TabPages[approachTabs.TabCount - 1].Dispose();
            for (var i = 0; i < geometry.Rows.Count; i++)
            {
                if (i == approachTabs.TabCount) approachTabs.TabPages.Add(new TabPage());
                var page = approachTabs.TabPages[i];
                page.Text = DirectionAt(i);
                page.ToolTipText = ApproachLabel(i) + Environment.NewLine + BearingMeaning(BearingAt(i));
            }
            approachTabs.ShowToolTips = true;
            approachTabs.SelectedIndex = ApproachIndex ?? -1;
        }
        finally { syncingApproachTabs = false; }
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
            roadEditors[2].Enabled = kind.SelectedIndex == 2 && Convert.ToInt32(row.Cells[1].Value) == 2;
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
            lanes.Columns[4 + i].HeaderText = DirectionAt(i);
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
        var header = new DisclosureHeader { Text = title, AccessibleName = title, Dock = DockStyle.Top, Height = 31 };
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

    private static TableLayoutPanel BuildFields(int columns, params (string Label, Control Editor)[] fields)
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = columns, Margin = Padding.Empty,
        };
        for (var column = 0; column < columns; column++)
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        for (var i = 0; i < fields.Length; i++)
        {
            var field = new ReferenceField(fields[i].Label, fields[i].Editor, i);
            field.Margin = new Padding(0, 0, DesktopTheme.Px(grid, 10), DesktopTheme.Px(grid, 5));
            grid.Controls.Add(field, i % columns, i / columns);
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
            grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 2 +
            (grid.ScrollBars == ScrollBars.Horizontal ? SystemInformation.HorizontalScrollBarHeight : 0);
        grid.RowsAdded += (_, _) => Fit();
        grid.RowsRemoved += (_, _) => Fit();
        grid.RowHeightChanged += (_, _) => Fit();
        grid.RowStateChanged += (_, e) => { if (e.StateChanged == DataGridViewElementStates.Visible) Fit(); };
        grid.ColumnHeadersHeightChanged += (_, _) => Fit();
        Fit();
        return grid;
    }
}
