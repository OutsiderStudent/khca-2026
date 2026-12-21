namespace Khcm.Desktop;

// Keep CheckBox's keyboard and accessibility behavior while drawing a switch and its label.
internal sealed class ToggleSwitch : CheckBox
{
    private const TextFormatFlags CaptionFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

    private readonly MotionClock motion;
    private double from;
    private bool displayedChecked;

    internal ToggleSwitch()
    {
        motion = new MotionClock(Invalidate, animateTabs: true, owner: this);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
    }

    // ReferenceField supplies its own frame. Standalone fields opt in to the same outline here.
    internal bool Boxed { get; init; }

    private (string Caption, Font Font, int Dpi) lastCaption;
    private Size preferred;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var key = (Text, Font, DeviceDpi);
        if (key == lastCaption) return preferred;
        lastCaption = key;
        var caption = TextRenderer.MeasureText(Text, Font, Size.Empty, CaptionFlags);
        var width = DesktopTheme.Space32 + DesktopTheme.Space8 + DesktopTheme.Space4 + (Boxed ? 2 * DesktopTheme.Space8 : 0);
        var height = Boxed ? DesktopTheme.ControlHeight : 22;
        return preferred = new Size(DesktopTheme.Px(this, width) + caption.Width, Math.Max(caption.Height, DesktopTheme.Px(this, height)));
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        from = ThumbPosition();
        displayedChecked = Checked;
        if (IsHandleCreated) motion.Start(MotionClock.Short);
        base.OnCheckedChanged(e);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) motion.Dispose();
        base.Dispose(disposing);
    }

    private double ThumbPosition()
    {
        var target = displayedChecked ? 1 : 0;
        return from + (target - from) * motion.At(MotionClock.Short, 0, MotionClock.Out);
    }

    private static Color Blend(Color start, Color end, double amount)
    {
        int Channel(int from, int to) => (int)Math.Round(from + (to - from) * amount);
        return Color.FromArgb(Channel(start.R, end.R), Channel(start.G, end.G), Channel(start.B, end.B));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using var background = new SolidBrush(BackColor);
        e.Graphics.FillRectangle(background, ClientRectangle);
        var custom = DesktopTheme.CustomColors;
        var height = DesktopTheme.Px(this, DesktopTheme.Space16);
        var padding = Boxed ? DesktopTheme.Px(this, DesktopTheme.Space8) : 0;
        if (Boxed)
        {
            var frame = Rectangle.Inflate(ClientRectangle, -1, -1);
            var fill = custom ? (Enabled ? DesktopTheme.Surface : DesktopTheme.DisabledFill) : SystemColors.Window;
            var border = custom ? DesktopTheme.InputBorder : SystemColors.WindowText;
            DesktopTheme.Round(e.Graphics, frame, DesktopTheme.Px(this, DesktopTheme.Radius), fill, border);
        }
        var track = new Rectangle(1 + padding, (Height - height) / 2, DesktopTheme.Px(this, DesktopTheme.Space32), height);
        var on = custom ? DesktopTheme.Accent : SystemColors.Highlight;
        var off = custom ? DesktopTheme.DisabledFill : SystemColors.Window;
        var position = ThumbPosition();
        var offBorder = custom ? DesktopTheme.InputBorder : SystemColors.WindowText;
        var amount = Enabled ? position : 0;
        DesktopTheme.Round(e.Graphics, track, height / 2, Blend(off, on, amount), Blend(offBorder, on, amount));

        var inset = DesktopTheme.Px(this, 3); // grid-exempt: 선·글리프 내부 및 그림자
        var diameter = height - 2 * inset;
        var x = track.Left + inset + (int)Math.Round((track.Width - 2 * inset - diameter) * position);
        using var thumb = new SolidBrush(Checked && Enabled ? (custom ? Color.White : SystemColors.HighlightText) :
            (custom ? DesktopTheme.Muted : SystemColors.WindowText));
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(thumb, x, track.Top + inset, diameter, diameter);

        var caption = Rectangle.FromLTRB(DesktopTheme.Px(this, DesktopTheme.Space32 + DesktopTheme.Space8 + DesktopTheme.Space4) + padding, 0, Math.Max(0, Width - padding), Height);
        var ink = Enabled ? (custom ? DesktopTheme.Text : SystemColors.WindowText) : SystemColors.GrayText;
        TextRenderer.DrawText(e.Graphics, Text, Font, caption, ink, CaptionFlags);
        if (Focused && ShowFocusCues)
            DesktopTheme.FocusRing(e.Graphics, this, ClientRectangle);
    }
}
