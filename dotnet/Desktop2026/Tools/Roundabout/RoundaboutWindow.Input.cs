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
        fields.Padding = new Padding(8, 8, 0, 4);
        fields.Controls.Add(new ReferenceField("교차로명", name, 0));
        fields.Controls.Add(JunctionInputLayout.Columns(new ReferenceField("조사일자", surveyDate, 1),
            new ReferenceField("분석시간대", surveyTime, 2), 50));
        fields.Controls.Add(new Label { Text = "유형", AutoSize = true });
        fields.Controls.Add(ChoiceCards("유형", kind, JunctionInputLayout.AnalysisChoiceHeight));
        var defaults = new RoundaboutInput();
        fields.Controls.Add(JunctionInputLayout.Columns(new ReferenceField("내접원 (m)", diameter, 3),
            new ReferenceField("분석기간 (시간)", period, 4), 50));
        diameter.PlaceholderText = $"{defaults.Diameter} (기본값)";
        period.PlaceholderText = $"{defaults.Period:0.00} (기본값)";
        equivalent.PlaceholderText = $"{defaults.HeavyEquivalent:0.00} (기본값)";
        var coefficients = BuildFields([34, 33, 33], ("PHF", phf), ("중차량 환산계수", equivalent), ("회전차로 수 (기록)", circulation));
        var factorField = ReferenceField.Of(phf);
        var defaultPhf = defaults.PeakHourFactor.ToString("0.00", CultureInfo.CurrentCulture);
        var resetPhf = DefaultHints.TextReset(phf, defaultPhf);
        factorField.AddInlineRestore(resetPhf);
        PlacePhfDefaultMark(resetPhf, defaultPhf);
        circulation.AccessibleName = "회전차로 수 (기록)";
        circulation.Enabled = false;
        fields.Controls.Add(laneWarning);
        var coefficientCard = new RoundedGroupBox
        {
            Text = "분석 계수", AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(DesktopTheme.CardPadding),
            Margin = new Padding(0, 4, 8, 0), Controls = { coefficients },
        };

        fields.Controls.Add(coefficientCard);
        FitCoefficientFields(fields, coefficientCard, coefficients);

        plan.Dock = DockStyle.Fill;
        plan.MinimumSize = new Size(0, DesktopTheme.Px(this, 320));
        plan.LegMenuRequested += (index, location) => ShowPlanMenu(plan, index, location);

        approachTabs = new TabControl
        {
            Dock = DockStyle.Top, AccessibleName = "교통량 입력 접근로", Height = DesktopTheme.Px(this, DesktopTheme.TabHeight),
        };
        approachTabs.Deselecting += (_, e) => e.Cancel |= !syncingApproachTabs && !loadingInput && !traffic.FinishVolume();
        approachTabs.SelectedIndexChanged += (_, _) =>
        {
            if (syncingApproachTabs || loadingInput || approachTabs.SelectedIndex < 0) return;
            if (!SelectApproach(approachTabs.SelectedIndex)) SyncApproachTabs();
        };
        TabHeader.FitToContent(approachTabs);

        ConfigureInputGrid(traffic, "접근로별 첨두 교통량 입력표");
        traffic.RowHeadersVisible = true;
        traffic.RowHeadersWidth = DesktopTheme.Px(this, 56);
        traffic.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        var trafficCard = new RoundedGroupBox
        {
            Text = "교통량", AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(DesktopTheme.CardPadding), Controls = { TightGrid(traffic) },
        };
        var laneCard = BuildLaneCard();
        bool pendingLanes = false;
        laneCard.VisibleChanged += FitVisibleLanes;
        inputPage.VisibleChanged += FitVisibleLanes;
        Shown += FitVisibleLanes;
        laneCard.HandleCreated += FitVisibleLanes;
        void FitVisibleLanes(object? sender, EventArgs e)
        {
            if (pendingLanes || !laneCard.Visible || loadingInput || !laneCard.IsHandleCreated) return;
            pendingLanes = true;
            laneCard.BeginInvoke((Action)(() =>
            {
                pendingLanes = false;
                if (laneCard.IsDisposed || !laneCard.Visible || loadingInput) return;
                UpdateLaneCard();
                laneCard.Parent?.PerformLayout();
                laneCard.PerformLayout();
                laneStepper?.PerformLayout();
                laneCard.Invalidate(true);
                laneCard.Parent?.PerformLayout();
            }));
        }
        // The shared row matches the bottom margins. Match the top margins as well
        // so the two card titles start together when the bypass options wrap.
        laneCard.Margin = new Padding(6, trafficCard.Margin.Top, 8, 0);
        ConfigureInputGrid(lanes, "차로별 허용 이동");
        lanes.Columns[0].Visible = false;

        // Keep the geometry cells as the backing model for file exchange and the approach editors.
        geometry.Visible = false;
        geometry.TabStop = false;
        geometry.Columns[ApproachWidthColumn].Visible = false;

        var body = InputStack();
        body.Padding = new Padding(8, 0, 8, 16);
        body.Controls.Add(JunctionInputLayout.Columns(fields, plan, 42));
        body.Controls.Add(new Label { Text = "접근로별 첨두 교통량 (대/시)", AutoSize = true, Padding = new Padding(4, 4, 4, 4) });
        body.Controls.Add(approachTabs);
        body.Controls.Add(JunctionInputLayout.Columns(laneCard, trafficCard, 60, alignBottom: true));
        body.Controls.Add(BuildRoadCard());
        // Keep the lane rows as backing data for the editor opened from the marking card.
        lanes.Visible = false;
        lanes.TabStop = false;
        body.Controls.Add(lanes);
        body.Controls.Add(geometry);
        return new Panel { Name = "roundaboutInputScroll", Dock = DockStyle.Fill, AutoScroll = true, Controls = { body } };
    }

    private void PlacePhfDefaultMark(RoundedButton reset, string defaultText)
    {
        var frame = phf.Parent!;
        var mark = new Label
        {
            Name = "phfDefaultMark", Text = "(기본값)", AutoSize = true,
            ForeColor = SystemColors.GrayText, BackColor = phf.BackColor, Font = phf.Font,
        };
        frame.Controls.Add(mark);
        mark.BringToFront();
        mark.Click += (_, _) => phf.Focus();
        phf.TextAlign = HorizontalAlignment.Left;
        void Fit()
        {
            mark.Visible = phf.Text == defaultText;
            if (phf.Text != defaultText) return;
            var gap = DesktopTheme.Px(phf, 4);
            var valueWidth = TextRenderer.MeasureText(defaultText, phf.Font).Width;
            var right = reset.Left - gap;
            mark.Location = new Point(Math.Min(phf.Left + valueWidth + gap, right - mark.PreferredWidth),
                phf.Top + (phf.Height - mark.PreferredHeight) / 2);
        }
        phf.TextChanged += (_, _) => Fit();
        phf.FontChanged += (_, _) => { mark.Font = phf.Font; Fit(); };
        frame.Layout += (_, _) => Fit();
        Fit();
    }

    private void FitCoefficientFields(TableLayoutPanel fields, RoundedGroupBox card, TableLayoutPanel grid)
    {
        var editors = new Control[] { phf, equivalent, circulation };
        var items = editors.Select(ReferenceField.Of).ToArray();
        var captions = new[] { "PHF", "중차량 환산계수", "회전차로 수 (기록)" };
        var previous = (Columns: 0, Gap: 0, First: 0, Second: 0, Third: 0);
        void Fit()
        {
            var gap = DesktopTheme.Px(grid, 8);
            var minimums = items.Select((field, index) =>
            {
                var captionWidth = TextRenderer.MeasureText(captions[index], field.Font).Width + gap;
                var valueWidth = TextRenderer.MeasureText(index < 2 ? "0.00 (기본값)" : "2", editors[index].Font).Width;
                if (index == 0)
                    valueWidth = TextRenderer.MeasureText("1.00", phf.Font).Width + TextRenderer.MeasureText("(기본값)", phf.Font).Width;
                var chrome = DesktopTheme.Px(grid, index == 0 ? 56 : 16);
                return Math.Max(captionWidth, valueWidth + chrome);
            }).ToArray();
            var available = fields.DisplayRectangle.Width - card.Margin.Horizontal - card.Padding.Horizontal;
            var columns = available >= minimums.Max() * 3 + 3 * gap ? 3 : 2;

            var layout = (columns, gap, minimums[0], minimums[1], minimums[2]);
            if (layout == previous) return;
            previous = layout;

            grid.SuspendLayout();
            try
            {
                grid.SetColumnSpan(items[2], 1);
                if (columns == 3) grid.ColumnCount = 3;
                else grid.RowCount = 2;
                grid.SetCellPosition(items[2], columns == 3 ? new(2, 0) : new(0, 1));
                if (columns == 3) grid.RowCount = 1;
                else grid.ColumnCount = 2;
                grid.SetColumnSpan(items[2], columns == 3 ? 1 : 2);
                grid.ColumnStyles.Clear();
                for (var index = 0; index < columns; index++)
                {
                    var width = 1f;
                    grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
                }
                for (var index = 0; index < items.Length; index++)
                {
                    items[index].Dock = DockStyle.Fill;
                    items[index].Margin = new Padding(gap / 2, 0, gap / 2, 0);
                    items[index].MinimumSize = new Size(minimums[index], 0);
                }
            }
            finally { grid.ResumeLayout(true); }
        }
        fields.SizeChanged += (_, _) => Fit();
        grid.DpiChangedAfterParent += (_, _) => Fit();
        grid.FontChanged += (_, _) => Fit();
        Fit();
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
        contents.Controls.Add(BuildFields([34, 33, 33], ("접근로명", roadName), ("운영 방식", ChoiceCards("운영 방식", operation)),
            ("횡단보행자 (인/시)", pedestrian), ("상충 차로", conflict),
            ("분리섬", island)));
        contents.Controls.Add(new Label { Text = "선택한 접근로의 운영 방식과 도로 제원을 입력하세요.", AutoSize = true });
        return new RoundedGroupBox { Text = "도로 조건", Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(6, 3, 3, 3), Padding = new Padding(DesktopTheme.CardPadding), Controls = { contents } };
    }

    private Control ChoiceCards(string label, ComboBox options, int logicalHeight = DesktopTheme.ControlHeight)
    {
        var cards = new TableLayoutPanel
        {
            AccessibleName = label, AccessibleRole = AccessibleRole.Grouping, ColumnCount = options.Items.Count,
            RowCount = 1, Dock = DockStyle.Top, Margin = new Padding(0, 0, 4, 8),
        };
        void FitHeight()
        {
            var height = DesktopTheme.Px(cards, logicalHeight);
            cards.MinimumSize = new Size(0, height);
            cards.Height = height;
        }
        cards.DpiChangedAfterParent += (_, _) => FitHeight();
        FitHeight();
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

    private static TableLayoutPanel BuildFields(int[] columnWidths, params (string Label, Control Editor)[] fields)
    {
        var columns = columnWidths.Length;
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = columns, Margin = Padding.Empty,
        };
        foreach (var width in columnWidths)
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        for (var i = 0; i < fields.Length; i++)
        {
            var field = new ReferenceField(fields[i].Label, fields[i].Editor, i);
            field.Margin = new Padding(0, 0, DesktopTheme.Px(grid, 8), DesktopTheme.Px(grid, 4));
            // Keep the edit frames on the same baseline when a caption needs a second line.
            field.Dock = DockStyle.None;
            field.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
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
