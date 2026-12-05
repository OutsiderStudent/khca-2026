namespace Khcm.Desktop;

internal sealed class RoundaboutDisclosure : RoundedButton
{
    private bool expanded;
    internal Control? Summary { get; set; }
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (Summary is not { } summary) return;
        var width = Math.Min(Math.Max(0, Width - DesktopTheme.Px(this, 106)), summary.GetPreferredSize(Size.Empty).Width);
        summary.Bounds = new Rectangle(Width - width - DesktopTheme.Px(this, 5), (Height - summary.Height) / 2, width, summary.Height);
    }

    internal bool Expanded
    {
        get => expanded;
        set { expanded = value; AccessibleDescription = value ? "펼쳐짐" : "접힘"; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var outline = DesktopTheme.CustomColors ? DesktopTheme.InputBorder : SystemColors.WindowText;
        var fill = DesktopTheme.CustomColors
            ? Expanded ? DesktopTheme.AccentTint : DesktopTheme.Surface
            : Expanded ? SystemColors.Highlight : SystemColors.Window;
        var ink = DesktopTheme.CustomColors
            ? Expanded ? DesktopTheme.AccentText : DesktopTheme.Text
            : Expanded ? SystemColors.HighlightText : SystemColors.WindowText;
        var bounds = Rectangle.Inflate(ClientRectangle, -1, -1);
        DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, 9), fill, outline);
        var x = DesktopTheme.Px(this, 11);
        var y = Height / 2;
        var tip = DesktopTheme.Px(this, 4);
        Point[] arrow = Expanded
            ? [new(x - tip, y - tip / 2), new(x + tip, y - tip / 2), new(x, y + tip)]
            : [new(x - tip / 2, y - tip), new(x - tip / 2, y + tip), new(x + tip, y)];
        using var brush = new SolidBrush(ink);
        e.Graphics.FillPolygon(brush, arrow);
        if (Summary is { } summary) summary.BackColor = fill;
        var label = Rectangle.FromLTRB(DesktopTheme.Px(this, 21), 0, Summary?.Left ?? Width - 2, Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, label, ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues)
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, 9), Color.Transparent,
                DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.Highlight);
    }
}
