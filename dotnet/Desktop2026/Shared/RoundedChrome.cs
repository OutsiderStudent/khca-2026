using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal static class RoundedChrome
{
    internal const int Radius = 5;

    internal static void Draw(Graphics graphics, Rectangle bounds, int dpi, Color background, Color outline)
    {
        if (bounds.Width < 2 || bounds.Height < 2) return;
        var diameter = Math.Min(2f * Radius * dpi / 96, Math.Min(bounds.Width, bounds.Height));
        var left = bounds.Left + 0.5f;
        var top = bounds.Top + 0.5f;
        var right = bounds.Right - 0.5f;
        var bottom = bounds.Bottom - 0.5f;
        diameter = Math.Min(diameter, Math.Min(right - left, bottom - top));

        using var path = new GraphicsPath();
        path.AddArc(left, top, diameter, diameter, 180, 90);
        path.AddArc(right - diameter, top, diameter, diameter, 270, 90);
        path.AddArc(right - diameter, bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(left, bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        using var fill = new SolidBrush(background);
        using var border = new Pen(outline);
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPath(fill, path);
        graphics.DrawPath(border, path);
        graphics.SmoothingMode = smoothing;
    }
}

internal class RoundedButton : Button
{
    internal float ImageRotation { get; set; }
    private bool hovered;
    private bool pressed;
    protected bool Hovered => hovered;
    protected bool Pressed => pressed;

    internal RoundedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Padding = new Padding(4, 0, 4, 0);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (SystemInformation.HighContrast)
        {
            base.OnPaintBackground(e);
            return;
        }
        e.Graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
    }

    // An app can supply its own button look (KHCA 2026: pill buttons from its theme). Null keeps this one.
    internal static Action<RoundedButton, PaintEventArgs, bool, bool>? Painter;

    protected override void OnPaint(PaintEventArgs e)
    {
        if (SystemInformation.HighContrast)
        {
            base.OnPaint(e);
            return;
        }
        if (Painter is { } paint)
        {
            paint(this, e, hovered, pressed);
            return;
        }
        var fill = BackColor == SystemColors.Control ? DesktopTheme.Surface : BackColor;
        if (!Enabled) fill = Theme.Control;
        else if (pressed) fill = ControlPaint.Dark(fill, 0.12f);
        else if (hovered) fill = ControlPaint.Dark(fill, 0.04f);
        var outline = Enabled && (hovered || Focused) ? SystemColors.Highlight : Theme.Tone(Color.FromArgb(163, 175, 190));
        RoundedChrome.Draw(e.Graphics, ClientRectangle, DeviceDpi, fill, outline);
        if (Text.Length != 0)
        {
            var bounds = Rectangle.FromLTRB(Padding.Left, Padding.Top, Width - Padding.Right, Height - Padding.Bottom);
            var vertical = TextAlign == ContentAlignment.BottomCenter ? TextFormatFlags.Bottom : TextFormatFlags.VerticalCenter;
            CenteredText.Draw(e.Graphics, Text, Font, bounds, Enabled ? ForeColor : Theme.GrayText,
                vertical | TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak |
                (ShowKeyboardCues ? 0 : TextFormatFlags.HidePrefix));
        }
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4));
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        pressed = e.Button == MouseButtons.Left;
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        pressed = false;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        pressed = false;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode != Keys.Space) return;
        pressed = true;
        Invalidate();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        pressed = false;
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        pressed = false;
        Invalidate();
    }
}

internal sealed class RoundedGroupBox : GroupBox
{
    private const TextFormatFlags TitleFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
    private int TitleWidth => Math.Max(1, ClientSize.Width - 2 * LogicalToDeviceUnits(16));
    private (int Width, string Caption, Font Font, int Dpi) lastTitle;
    private int titleExtra;

    private int ExtraHeight()
    {
        var key = (TitleWidth, Text, Font, DeviceDpi);
        if (key == lastTitle) return titleExtra;
        lastTitle = key;
        var measured = TextRenderer.MeasureText(Text, Font, new Size(TitleWidth, int.MaxValue), TitleFlags).Height;
        return titleExtra = Math.Clamp(measured - Font.Height, 0, Font.Height);
    }

    internal bool InlineHeading { get; init; }

    internal int TitleContentTop => base.DisplayRectangle.Top +
        (!SystemInformation.HighContrast && Text.Length > 0 ? ExtraHeight() : 0);

    public override Rectangle DisplayRectangle
    {
        get
        {
            var bounds = base.DisplayRectangle;
            var top = InlineHeading
                ? Math.Max(0, DesktopTheme.GroupTitleTop(this) - (LogicalToDeviceUnits(DesktopTheme.ControlHeight) - Font.Height - 2) / 2)
                : TitleContentTop;
            return Rectangle.FromLTRB(bounds.Left, top, bounds.Right, Math.Max(top, bounds.Bottom));
        }
    }

    internal bool Dimmed { get; private set; }

    internal void SetDimmed(bool dimmed)
    {
        if (Dimmed == dimmed) return;
        Dimmed = dimmed;
        if (DesktopTheme.CustomColors) BackColor = dimmed ? DesktopTheme.DisabledFill : DesktopTheme.Surface;
        Invalidate();
    }

    // An app can supply its own group look (KHCA 2026: white card with the title inside). Null keeps this one.
    internal static Action<GroupBox, Graphics>? Painter;

    protected override void OnPaint(PaintEventArgs e)
    {
        if (SystemInformation.HighContrast)
        {
            base.OnPaint(e);
            return;
        }
        if (Painter is { } paint)
        {
            paint(this, e.Graphics);
            return;
        }
        var outline = Rectangle.FromLTRB(0, Font.Height / 2, Width, Height);
        RoundedChrome.Draw(e.Graphics, outline, DeviceDpi, BackColor, Theme.Tone(Color.FromArgb(201, 211, 221)));
        var title = new Rectangle(LogicalToDeviceUnits(16), 0, TitleWidth, Font.Height + ExtraHeight());
        CenteredText.Draw(e.Graphics, Text, Font, title, ForeColor, BackColor, TitleFlags);
    }
}
