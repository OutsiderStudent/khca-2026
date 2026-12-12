namespace Khcm.Desktop;

// A textless checkbox in a facility form. Paint the entire glyph instead of layering it over the native glyph.
internal sealed class FacilityCheckBox : CheckBox
{
    internal FacilityCheckBox()
    {
        AutoSize = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var minimum = DesktopTheme.Px(this, 22);
        return new Size(minimum, minimum);
    }

    protected override void OnMouseEnter(EventArgs eventargs)
    {
        base.OnMouseEnter(eventargs);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs eventargs)
    {
        base.OnMouseLeave(eventargs);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!DesktopTheme.CustomColors)
        {
            base.OnPaint(e);
            return;
        }

        var g = e.Graphics;
        using var background = new SolidBrush(Parent?.BackColor ?? BackColor);
        g.FillRectangle(background, ClientRectangle);
        var size = Math.Min(DesktopTheme.Px(this, 15), Math.Min(Width, Height) - 2);
        if (size < 2) return;
        var box = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var hovered = ClientRectangle.Contains(PointToClient(Cursor.Position));
        var fill = !Enabled ? DesktopTheme.DisabledFill : Checked ? DesktopTheme.Accent : DesktopTheme.Surface;
        var border = !Enabled ? DesktopTheme.Muted : Checked || hovered ? DesktopTheme.Accent : DesktopTheme.Muted;
        DesktopTheme.Round(g, box, DesktopTheme.Px(this, 4), fill, border, DesktopTheme.Px(this, 1));
        if (Checked)
        {
            using var tick = new Pen(Enabled ? Color.White : DesktopTheme.Muted, DesktopTheme.Px(this, 2));
            g.DrawLines(tick, [
                new PointF(box.Left + size * .22f, box.Top + size * .52f),
                new PointF(box.Left + size * .43f, box.Top + size * .68f),
                new PointF(box.Left + size * .78f, box.Top + size * .29f),
            ]);
        }
        if (Enabled && Focused && ShowFocusCues)
            DesktopTheme.Round(g, Rectangle.Inflate(box, 2, 2), DesktopTheme.Px(this, 5), Color.Transparent,
                DesktopTheme.Accent, DesktopTheme.Px(this, 2));
    }
}
