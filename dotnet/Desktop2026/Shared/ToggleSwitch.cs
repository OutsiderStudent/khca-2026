namespace Khcm.Desktop;

// Keep CheckBox's keyboard and accessibility behavior while drawing a switch and its label.
internal sealed class ToggleSwitch : CheckBox
{
    private const TextFormatFlags CaptionFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

    internal int CaptionInset => DesktopTheme.Px(this, 44);

    internal ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var caption = TextRenderer.MeasureText(Text, Font, Size.Empty, CaptionFlags);
        return new Size(CaptionInset + caption.Width, Math.Max(caption.Height, DesktopTheme.Px(this, 22)));
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var background = new SolidBrush(BackColor);
        e.Graphics.FillRectangle(background, ClientRectangle);
        var custom = DesktopTheme.CustomColors;
        var height = DesktopTheme.Px(this, 18);
        var track = new Rectangle(1, (Height - height) / 2, DesktopTheme.Px(this, 34), height);
        var on = custom ? DesktopTheme.Accent : SystemColors.Highlight;
        var off = custom ? DesktopTheme.DisabledFill : SystemColors.Window;
        var border = Checked && Enabled ? on : custom ? DesktopTheme.InputBorder : SystemColors.WindowText;
        DesktopTheme.Round(e.Graphics, track, height / 2, Checked && Enabled ? on : off, border);

        var inset = DesktopTheme.Px(this, 3);
        var diameter = height - 2 * inset;
        var x = Checked ? track.Right - inset - diameter : track.Left + inset;
        using var thumb = new SolidBrush(Checked && Enabled ? (custom ? Color.White : SystemColors.HighlightText) :
            (custom ? DesktopTheme.Muted : SystemColors.WindowText));
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(thumb, x, track.Top + inset, diameter, diameter);

        var caption = Rectangle.FromLTRB(CaptionInset, 0, Width, Height);
        var ink = Enabled ? (custom ? DesktopTheme.Text : SystemColors.WindowText) : SystemColors.GrayText;
        TextRenderer.DrawText(e.Graphics, Text, Font, caption, ink, CaptionFlags);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1));
    }
}
