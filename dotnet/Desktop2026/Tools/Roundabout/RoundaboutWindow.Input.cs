using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly ToggleSwitch approachDetails = new()
    {
        Text = "접근로 상세 입력", AutoSize = true, Margin = new Padding(0, 10, 0, 4),
    };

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

        var top = new Panel { Dock = DockStyle.Top, Margin = Padding.Empty };
        var diagramHeight = DesktopTheme.Px(this, 265);
        fields.Dock = DockStyle.None;
        fields.AutoSize = false;
        top.Controls.AddRange([plan, fields]);

        var roadDetails = approachDetails;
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

        var approachCommands = ApproachCommands(plan);
        roadDetails.AutoSize = false;
        roadDetails.Dock = DockStyle.Top;
        roadDetails.Height = DesktopTheme.Px(this, 32);
        var inset = DesktopTheme.Px(this, 8);
        var body = new Panel
        {
            // The scroll host measures unanchored child widths as horizontally scrollable content.
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Location = new Point(inset, inset),
        };
        body.Controls.AddRange([
            InputGrid("차로별 허용 이동", lanes, 245),
            InputGrid("기종점 교통량", traffic, 265),
            InputGrid("도로 조건", geometry, 240),
            roadDetails,
            approachCommands,
            top,
        ]);
        var scroll = new Panel
        {
            Name = "roundaboutInputScroll", Dock = DockStyle.Fill, AutoScroll = true,
            Controls = { body },
        };

        var layingOut = false;
        void FitInput()
        {
            if (layingOut || scroll.ClientSize.Width <= 0) return;
            layingOut = true;
            try
            {
                // Leave room for the vertical scroll bar while it is shown or hidden by the workspace.
                var width = Math.Max(1, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2 * inset);
                body.Width = width;
                var narrow = width < DesktopTheme.Px(this, 850);
                var gap = DesktopTheme.Px(this, 8);
                var planWidth = narrow ? width : (int)(width * .42);
                var fieldLeft = narrow ? 0 : planWidth + gap;
                var fieldTop = narrow ? diagramHeight + gap : 0;
                var fieldWidth = width - fieldLeft;

                applied.MaximumSize = new Size(Math.Max(1, fieldWidth - 4), 0);
                fields.Width = fieldWidth;
                var fieldHeight = fields.GetPreferredSize(new Size(fieldWidth, 0)).Height;
                plan.SetBounds(0, 0, planWidth, diagramHeight);
                fields.SetBounds(fieldLeft, fieldTop, fieldWidth, fieldHeight);
                top.Height = Math.Max(diagramHeight, fields.Bottom);
                // Use the completed responsive layout, rather than a previous auto-sized scroll extent.
                body.Height = body.Controls.Cast<Control>().Sum(control => control.Height);
                scroll.AutoScrollMinSize = new Size(0, body.Height + 2 * inset);
            }
            finally { layingOut = false; }
        }

        scroll.ClientSizeChanged += (_, _) => FitInput();
        applied.TextChanged += (_, _) => FitInput();
        fields.FontChanged += (_, _) => FitInput();
        details.CheckedChanged += (_, _) =>
        {
            advanced.Visible = details.Checked;
            FitInput();
        };
        FitInput();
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
