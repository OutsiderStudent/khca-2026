namespace Khcm.Desktop;

internal sealed class RecentFileButton : Button
{
    private MotionClock? hoverMotion;
    private Color from, target;
    private bool hovered;

    // A button breaks a long name into two lines and shows the first one high in the row. The name is drawn here on one line.
    internal string Caption { get; init; } = "";

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var right = DesktopTheme.Px(this, 4);
        var box = new Rectangle(Padding.Left + right, 0, Math.Max(1, Width - Padding.Left - 2 * right), Height);
        CenteredText.Draw(e.Graphics, Caption, Font, box, ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        SetHovered(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHovered(false);
    }

    private void SetHovered(bool value)
    {
        if (hovered == value || !DesktopTheme.CustomColors) return;
        hovered = value;
        from = BackColor;
        target = value ? DesktopTheme.Hover : DesktopTheme.Surface;
        if (MotionClock.Allowed)
        {
            hoverMotion ??= new MotionClock(UpdateHover, animateTabs: true, owner: this);
            hoverMotion.Start(MotionClock.Short);
        }
        UpdateHover();
    }

    private void UpdateHover()
    {
        var progress = hoverMotion?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1;
        var color = DesktopTheme.Blend(from, target, progress);
        if (BackColor == color) return;
        BackColor = color;
        FlatAppearance.MouseOverBackColor = color;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) hoverMotion?.Dispose();
        base.Dispose(disposing);
    }
}
