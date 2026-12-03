namespace Khcm.Desktop;

// The stepper stays on the left while a long lane strip scrolls in place.
internal sealed class LaneCountEditor : TableLayoutPanel
{
    private readonly LaneRoadStrip strip;
    private readonly Panel viewport = new() { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty };
    private readonly RoundedButton minus, plus;
    private readonly Label value;

    internal LaneCountEditor(LaneRoadStrip strip, Action decrease, Action increase)
    {
        this.strip = strip;
        AutoSize = true;
        Dock = DockStyle.Top;
        GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        ColumnCount = 2;
        RowCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.Absolute, strip.Height + ScrollbarSpace));

        var stepper = new TableLayoutPanel
        {
            ColumnCount = 1, AutoSize = true,
            Anchor = AnchorStyles.None, Margin = new Padding(4, 0, 12, 0),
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
        strip.Dock = DockStyle.None;
        viewport.Controls.Add(strip);
        Controls.Add(viewport, 1, 0);
        viewport.ClientSizeChanged += (_, _) => Fit();
        strip.SizeChanged += (_, _) => Fit();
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
        if (!DesktopTheme.CustomColors || !strip.Visible) return;
        var x = viewport.Left - DesktopTheme.Px(this, 2);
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

    private int ScrollbarSpace => Math.Max(SystemInformation.HorizontalScrollBarHeight, DesktopTheme.Px(this, 18));

    private void Fit()
    {
        var height = strip.Height + ScrollbarSpace;
        if (RowStyles[0].Height != height) RowStyles[0].Height = height;
        var width = Math.Max(viewport.ClientSize.Width, strip.MinimumSize.Width);
        if (width > 0 && strip.Width != width) strip.Width = width;
        Invalidate();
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
