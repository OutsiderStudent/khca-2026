namespace Khcm.Desktop;

// Keeps the lane strip on one row. Put the stepper above it only where sharing that row would squeeze the lanes.
internal sealed class LaneCountEditor : TableLayoutPanel
{
    private readonly LaneRoadStrip strip;
    private readonly FlowLayoutPanel stepper;
    private readonly RoundedButton minus, plus;
    private readonly Label value;
    private bool? stacked;

    internal LaneCountEditor(LaneRoadStrip strip, Action decrease, Action increase)
    {
        this.strip = strip;
        AutoSize = true;
        Dock = DockStyle.Top;
        GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        ColumnCount = RowCount = 2;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));

        stepper = new FlowLayoutPanel
        {
            AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.TopDown,
            Anchor = AnchorStyles.Top | AnchorStyles.Left, Margin = new Padding(3, 2, 10, 5),
            AccessibleName = "차로 수 조정",
        };
        var title = new Label { Text = "차로 수", AutoSize = true, Margin = new Padding(3, 0, 0, 3) };
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        minus = MakeButton("−", "차로 수 줄이기", decrease);
        plus = MakeButton("+", "차로 수 늘리기", increase);
        minus.AccessibleDescription = "가장 바깥쪽 차로를 삭제합니다.";
        value = new Label
        {
            Text = "0", AccessibleName = "현재 차로 수", TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(DesktopTheme.Px(this, 23), plus.Height), Margin = Padding.Empty,
        };
        row.Controls.AddRange([minus, value, plus]);
        stepper.Controls.AddRange([title, row]);
        Controls.Add(stepper, 0, 0);
        Controls.Add(strip, 1, 0);
        SizeChanged += (_, _) => Fit();
        DpiChangedAfterParent += (_, _) => Fit();
    }

    internal void SetCount(int count, int minimum, bool available = true)
    {
        value.Text = count.ToString();
        minus.Enabled = available && count > minimum;
        plus.Enabled = available && count < 8;
        Fit();
    }

    private void Fit()
    {
        if (ClientSize.Width < 1) return;
        var needsStack = stepper.PreferredSize.Width + stepper.Margin.Horizontal + strip.MinimumSize.Width +
            strip.Margin.Horizontal > ClientSize.Width;
        if (stacked == needsStack) return;
        stacked = needsStack;
        SuspendLayout();
        try
        {
            SetColumnSpan(strip, 1);
            SetCellPosition(strip, needsStack ? new TableLayoutPanelCellPosition(0, 1) : new TableLayoutPanelCellPosition(1, 0));
            SetColumnSpan(stepper, needsStack ? 2 : 1);
            if (needsStack) SetColumnSpan(strip, 2);
        }
        finally { ResumeLayout(true); }
    }

    private RoundedButton MakeButton(string text, string name, Action clicked)
    {
        var button = new RoundedButton
        {
            Text = text, AccessibleName = name, Margin = Padding.Empty,
            Size = new Size(DesktopTheme.Px(this, 29), DesktopTheme.Px(this, 30)),
        };
        button.Click += (_, _) => clicked();
        return button;
    }
}
