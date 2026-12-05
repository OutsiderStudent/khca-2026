using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private Control BuildInput(RoundaboutPlan plan)
    {
        var standard = BuildFields(("교차로명", name), ("유형", kind),
            ("조사일자", surveyDate), ("조사시간대", surveyTime), ("내접원 (m)", diameter));
        var advanced = BuildFields(("회전차로 수 (기록)", circulation), ("PHF", phf),
            ("중차량 환산계수", equivalent), ("분석기간 (시간)", period));
        advanced.Visible = false;

        var details = new ToggleSwitch { Text = "상세 입력", AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
        var applied = new Label
        {
            AccessibleName = "상세 입력 적용값", AutoSize = true, UseMnemonic = false,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.ControlText,
            Margin = new Padding(0, 0, 0, 6),
        };

        var fields = InputStack();
        fields.AccessibleName = "회전교차로 기본 정보";
        fields.Controls.Add(standard);
        fields.Controls.Add(details);
        fields.Controls.Add(applied);
        fields.Controls.Add(advanced);
        fields.SizeChanged += (_, _) => applied.MaximumSize = new Size(Math.Max(1, fields.ClientSize.Width - 4), 0);
        details.CheckedChanged += (_, _) => advanced.Visible = details.Checked;

        var defaults = new RoundaboutInput();
        static string AppliedValue(TextBox box, double defaultValue, string unit = "")
        {
            var value = box.Text.Trim();
            if (value.Length == 0) return "미입력";
            var baseline = double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.CurrentCulture, out var number) && number == defaultValue;
            return $"{value}{unit}{(baseline ? " (기본값)" : "")}";
        }

        void RefreshAppliedValues()
        {
            var circulationText = circulation.SelectedIndex switch
            {
                1 => "1차로",
                2 => "2차로",
                _ => kind.SelectedIndex == (int)RoundaboutForm.TwoLanes ? "2차로 (유형에 따름)" : "1차로 (유형에 따름)",
            };
            applied.Text = $"회전차로 수 (기록) {circulationText}\nPHF {AppliedValue(phf, defaults.PeakHourFactor)} · " +
                $"중차량 환산계수 {AppliedValue(equivalent, defaults.HeavyEquivalent)}\n" +
                $"분석기간 {AppliedValue(period, defaults.Period, "시간")}";
        }

        foreach (var control in new Control[] { phf, equivalent, period })
            control.TextChanged += (_, _) => RefreshAppliedValues();
        kind.SelectedIndexChanged += (_, _) => RefreshAppliedValues();
        circulation.SelectedIndexChanged += (_, _) => RefreshAppliedValues();
        RefreshAppliedValues();

        var top = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, RowCount = 2, Margin = Padding.Empty,
        };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        top.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        plan.Dock = DockStyle.Top;
        plan.Height = DesktopTheme.Px(this, 265);
        top.Controls.Add(plan, 0, 0);
        top.Controls.Add(fields, 1, 0);

        bool? stacked = null;
        void FitHeader()
        {
            var narrow = top.ClientSize.Width < DesktopTheme.Px(this, 850);
            if (stacked == narrow) return;
            stacked = narrow;
            top.SuspendLayout();
            top.SetColumnSpan(plan, 1);
            top.SetColumnSpan(fields, 1);
            top.SetCellPosition(fields, narrow ? new TableLayoutPanelCellPosition(0, 1) : new TableLayoutPanelCellPosition(1, 0));
            if (narrow)
            {
                top.SetColumnSpan(plan, 2);
                top.SetColumnSpan(fields, 2);
            }
            top.ResumeLayout();
        }

        top.SizeChanged += (_, _) => FitHeader();
        FitHeader();

        var roadDetails = new ToggleSwitch
        {
            Text = "접근로 상세 입력", AutoSize = true, Margin = new Padding(0, 10, 0, 4),
        };
        int[] extraColumns = [2, 6, 7, ApproachWidthColumn, SplitterIslandColumn];
        foreach (var column in extraColumns) geometry.Columns[column].Visible = false;
        roadDetails.CheckedChanged += (_, _) =>
        {
            if (!geometry.EndEdit())
            {
                roadDetails.Checked = true;
                return;
            }
            if (!roadDetails.Checked && geometry.CurrentCell is { } cell && extraColumns.Contains(cell.ColumnIndex))
                geometry.CurrentCell = geometry.Rows[cell.RowIndex].Cells[0];
            foreach (var column in extraColumns) geometry.Columns[column].Visible = roadDetails.Checked;
        };

        var body = InputStack();
        body.Controls.Add(top);
        body.Controls.Add(roadDetails);
        body.Controls.Add(InputGrid("도로 조건", geometry, 240));
        body.Controls.Add(InputGrid("기종점 교통량", traffic, 265));
        body.Controls.Add(InputGrid("차로별 허용 이동", lanes, 245));
        var scroll = new Panel
        {
            Name = "roundaboutInputScroll", Dock = DockStyle.Fill, AutoScroll = true,
            Padding = new Padding(8), Controls = { body },
        };
        // A wrapped WinForms scroll panel can retain the previous scroll range when an auto-sized,
        // docked child changes height during a responsive reflow. Track the laid-out height explicitly.
        void FitScrollRange() => scroll.AutoScrollMinSize = new Size(0, body.Height + scroll.Padding.Vertical);
        body.SizeChanged += (_, _) => FitScrollRange();
        FitScrollRange();
        return scroll;
    }

    private static TableLayoutPanel InputStack() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1, GrowStyle = TableLayoutPanelGrowStyle.AddRows, Margin = Padding.Empty,
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
    };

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
            grid.Controls.Add(new ReferenceField(fields[i].Label, fields[i].Editor, i), i % 2, i / 2);
        return grid;
    }

    private Control InputGrid(string title, DataGridView grid, int height)
    {
        grid.AccessibleName = title;
        grid.ScrollBars = ScrollBars.Vertical;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        return new RoundedGroupBox
        {
            Text = title, Dock = DockStyle.Top, Height = DesktopTheme.Px(this, height),
            Margin = new Padding(0, 4, 0, 10), Padding = new Padding(8, 3, 8, 8), Controls = { grid },
        };
    }
}
