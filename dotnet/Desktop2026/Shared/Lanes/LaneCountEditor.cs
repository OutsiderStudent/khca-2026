namespace Khcm.Desktop;

// The lane count and row labels stay on the left while a long strip scrolls in place.
internal sealed class LaneCountEditor : TableLayoutPanel
{
    private readonly LaneRoadStrip strip;
    private readonly Panel viewport = new() { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty };
    private readonly RoundedButton minus, plus;
    private readonly Label value;
    private readonly Label queueLabel, widthLabel, throughLabel;

    internal LaneCountEditor(LaneRoadStrip strip, Action decrease, Action increase)
    {
        this.strip = strip;
        if (strip.ShowsLaneInputs) BackColor = viewport.BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window;
        AutoSize = true;
        Dock = DockStyle.Top;
        GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
        ColumnCount = 2;
        RowCount = 5;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < RowCount; i++) RowStyles.Add(new RowStyle(SizeType.Absolute));

        var stepper = new TableLayoutPanel
        {
            ColumnCount = 1, AutoSize = true,
            Anchor = AnchorStyles.None, Margin = new Padding(4, 0, 16, 0),
            AccessibleName = "차로 수 조정",
        };
        var title = new Label { Text = "차로 수", AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0, 0, 0, 4) };
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.None, Margin = Padding.Empty };
        minus = MakeButton("−", "차로 수 줄이기", decrease);
        plus = MakeButton("+", "차로 수 늘리기", increase);
        minus.AccessibleDescription = "가장 바깥쪽 차로를 삭제합니다.";
        value = new Label
        {
            Text = "0", AccessibleName = "현재 차로 수", TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(DesktopTheme.Px(this, 24), plus.Height), Margin = Padding.Empty,
        };
        row.Controls.AddRange([minus, value, plus]);
        stepper.Controls.AddRange([title, row]);
        Controls.Add(stepper, 0, 0);
        queueLabel = AddLabel("초기대기 (대)", 1);
        widthLabel = AddLabel("폭 (m)", 2);
        throughLabel = AddLabel("직진 대기 (대)", 3);
        strip.Dock = DockStyle.None;
        viewport.Controls.Add(strip);
        Controls.Add(viewport, 1, 0);
        SetRowSpan(viewport, RowCount);
        viewport.ClientSizeChanged += (_, _) => Fit();
        strip.SizeChanged += (_, _) => Fit();
        DpiChangedAfterParent += (_, _) => Fit();
        Fit();
    }

    internal RoundedGroupBox InCard() => new()
    {
        Text = "차로 구성", Dock = DockStyle.Top, AutoSize = true,
        Padding = new Padding(8, 4, 8, 8), Margin = new Padding(3, 0, 3, 8), Controls = { this }, // grid-exempt: 아래 카드의 기본 여백과 같은 선
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!DesktopTheme.CustomColors || !strip.Visible) return;
        var x = viewport.Left - DesktopTheme.Px(this, 2); // grid-exempt: 선·글리프 내부 및 그림자
        using var divider = new Pen(DesktopTheme.Divider);
        e.Graphics.DrawLine(divider, x, DesktopTheme.Px(this, 4), x, Height - DesktopTheme.Px(this, 8));
    }

    internal void SetCount(int count, int minimum, bool available = true, bool? canDecrease = null, bool? canIncrease = null)
    {
        value.Text = count.ToString();
        minus.Enabled = available && (canDecrease ?? count > minimum);
        plus.Enabled = available && (canIncrease ?? count < 8);
        queueLabel.Visible = strip.HasQueueInput && count > 0;
        widthLabel.Visible = strip.ShowsLaneInputs && count > 0;
        throughLabel.Visible = strip.HasThroughInput;
        Fit();
    }

    private int ScrollbarSpace => Math.Max(SystemInformation.HorizontalScrollBarHeight, DesktopTheme.Px(this, 24));

    private void Fit()
    {
        SetRowHeight(0, strip.HeaderHeight);
        SetRowHeight(1, strip.HasQueueInput ? strip.InputRowHeight : 0);
        SetRowHeight(2, strip.ShowsLaneInputs ? strip.InputRowHeight : 0);
        SetRowHeight(3, strip.HasThroughInput ? strip.InputRowHeight : 0);
        var scrolls = strip.ShowsLaneInputs && !strip.HasWidthChoice;
        if (viewport.AutoScroll != scrolls)
        {
            viewport.AutoScroll = scrolls;
            strip.Location = Point.Empty;
        }
        var width = Math.Max(viewport.ClientSize.Width, strip.MinimumSize.Width);
        if (width > 0 && strip.Width != width) strip.Width = width;
        SetRowHeight(4, scrolls ? ScrollbarSpace : 0);
        Invalidate();
    }

    private void SetRowHeight(int row, int height)
    {
        if (RowStyles[row].Height != height) RowStyles[row].Height = height;
    }

    private Label AddLabel(string text, int row)
    {
        var label = new Label
        {
            Text = text, AutoSize = true, Anchor = AnchorStyles.None,
            Margin = new Padding(4, 0, 16, 0),
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.WindowText,
        };
        Controls.Add(label, 0, row);
        return label;
    }

    private RoundedButton MakeButton(string text, string name, Action clicked)
    {
        var button = new RoundedButton
        {
            Text = text, AccessibleName = name, Margin = Padding.Empty,
            Size = new Size(DesktopTheme.Px(this, 32), DesktopTheme.Px(this, 32)),
        };
        button.Click += (_, _) => clicked();
        return button;
    }
}
