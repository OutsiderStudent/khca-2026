namespace Khcm.Desktop;

internal sealed class RecentFileButton : Button
{
    private MotionClock? hoverMotion;
    private Color from, target;
    private bool hovered;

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
