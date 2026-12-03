namespace Khcm.Desktop;

// Keeps the lane strip on one row. Put the stepper above it only where sharing that row would squeeze the lanes.
internal sealed class LaneCountEditor : TableLayoutPanel
{
    private readonly LaneRoadStrip strip;
    private readonly TableLayoutPanel stepper;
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

        stepper = new TableLayoutPanel
        {
            ColumnCount = 1, AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left, Margin = new Padding(6, 4, 18, 8),
            AccessibleName = "차로 수 조정",
        };
        var title = new Label { Text = "차로 수", AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0, 0, 0, 5) };
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.None, Margin = Padding.Empty };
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

    internal RoundedGroupBox InCard() => new()
    {
        Text = "차로 구성", Dock = DockStyle.Top, AutoSize = true,
        Padding = new Padding(8, 4, 8, 6), Margin = new Padding(0, 0, 0, 10), Controls = { this },
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!DesktopTheme.CustomColors || !strip.Visible || stacked != false) return;
        var x = GetColumnWidths()[0] - DesktopTheme.Px(this, 7);
        using var divider = new Pen(DesktopTheme.Divider);
        e.Graphics.DrawLine(divider, x, DesktopTheme.Px(this, 4), x, Height - DesktopTheme.Px(this, 8));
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
        var inset = stepper.Margin;
        var top = needsStack || strip.MinimumSize.Width <= DesktopTheme.Px(this, 16) ? DesktopTheme.Px(this, 4) :
            Math.Max(DesktopTheme.Px(this, 4), (int)Math.Round(strip.RoadCenterY - stepper.PreferredSize.Height / 2f));
        if (inset.Top != top) stepper.Margin = new Padding(inset.Left, top, inset.Right, inset.Bottom);
        Invalidate();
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
