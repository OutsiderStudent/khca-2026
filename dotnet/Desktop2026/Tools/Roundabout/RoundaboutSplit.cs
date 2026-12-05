namespace Khcm.Desktop;

internal sealed class RoundaboutSplit : TableLayoutPanel
{
    private readonly Control diagram;
    private readonly Control content;
    private readonly Control? header;
    private readonly Func<int> diagramHeight;
    private readonly double diagramFraction;
    private readonly int diagramMinimum;
    private bool? split;

    internal RoundaboutSplit(Control diagram, Control content, Func<int> diagramHeight, Control? header = null,
        double diagramFraction = .45, int diagramMinimum = 360)
    {
        this.diagram = diagram;
        this.content = content;
        this.header = header;
        this.diagramFraction = diagramFraction;
        this.diagramMinimum = diagramMinimum;
        this.diagramHeight = diagramHeight;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        ColumnCount = 3;
        RowCount = 4;
        foreach (var style in new[] { new ColumnStyle(SizeType.Absolute), new ColumnStyle(SizeType.Absolute),
            new ColumnStyle(SizeType.Percent, 100) }) ColumnStyles.Add(style);
        foreach (var style in new[] { new RowStyle(SizeType.AutoSize), new RowStyle(SizeType.Absolute),
            new RowStyle(SizeType.Percent, 100), new RowStyle(SizeType.Absolute) }) RowStyles.Add(style);
        // Host fill-docked scrollable controls so the workspace theme can wrap them in place.
        Controls.Add(diagram, 0, 1);
        Controls.Add(content, 0, 2);
        if (header is not null) Controls.Add(header, 0, 0);
        UpdateSplit();
    }

    internal bool IsSplit => split == true;

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (diagram is not null) UpdateSplit();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateSplit();
    }

    internal void UpdateSplit()
    {
        var wide = ClientSize.Width >= DesktopTheme.Px(this, 850);
        var gap = DesktopTheme.Px(this, 8);
        SuspendLayout();
        if (wide != split)
        {
            split = wide;
            SetRowSpan(diagram, 1);
            SetColumnSpan(diagram, 1);
            SetColumnSpan(content, 1);
            if (header is not null) SetColumnSpan(header, 1);
            SetCellPosition(diagram, new TableLayoutPanelCellPosition(0, wide ? 0 : 1));
            SetCellPosition(content, new TableLayoutPanelCellPosition(wide ? 2 : 0, 2));
            if (header is not null) SetCellPosition(header, new TableLayoutPanelCellPosition(wide ? 2 : 0, 0));
            if (wide) SetRowSpan(diagram, 3);
            else
            {
                SetColumnSpan(diagram, 3);
                SetColumnSpan(content, 3);
                if (header is not null) SetColumnSpan(header, 3);
            }
        }
        var leftMin = DesktopTheme.Px(this, diagramMinimum);
        var rightMin = DesktopTheme.Px(this, 480);
        ColumnStyles[0].Width = wide ? Math.Max(leftMin, Math.Min(
            (int)Math.Round(ClientSize.Width * diagramFraction), ClientSize.Width - gap - rightMin)) : 0;
        ColumnStyles[1].Width = wide ? gap : 0;
        RowStyles[1].Height = wide ? 0 : diagramHeight();
        ResumeLayout(true);
    }
}
