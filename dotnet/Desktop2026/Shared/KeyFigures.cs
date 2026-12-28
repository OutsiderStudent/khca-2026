namespace Khcm.Desktop;

// The three key figures at the top of a result tab, read left to right as cause and effect:
// demand → performance measure → level of service (2026-11-29 canvas, "분석 결과").
// Wide: three equal cards. Narrow: a numbered list, one figure per row with the
// value on the right ("분석 결과 (좁은 창)"). A label may end with its unit in parentheses,
// "교통량 (대/시)"; the unit is then drawn small after the value. A value that is a grade A–F gets
// its grade colour.
internal sealed class KeyFigures : Control
{
    private const int CardHeight = 88, RowHeight = 40, RowGap = 4, Arrow = 24, WideMinimum = 520;
    private readonly (string Label, string Unit, string Value)[] figures;
    private readonly MotionClock motion;
    private readonly Font valueFont, rowValueFont, unitFont;
    private bool shown, previousResult;
    private int keyboardIndex;
    internal bool PreviousResult
    {
        get => previousResult;
        set
        {
            if (previousResult == value) return;
            previousResult = value;
            AccessibleName = value ? $"{AccessibleName} · 이전 결과" : AccessibleName?.Replace(" · 이전 결과", "");
            Invalidate();
        }
    }

    internal void EnableKeyboardCalculation()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
    }

    protected override bool IsInputKey(Keys keyData) => TabStop &&
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!TabStop || figures.Length == 0) return;
        if (e.KeyCode is Keys.Left or Keys.Right)
            keyboardIndex = Math.Clamp(keyboardIndex + (e.KeyCode == Keys.Left ? -1 : 1), 0, figures.Length - 1);
        else if (e.KeyCode == Keys.Enter) OpenCalculation?.Invoke(keyboardIndex);
        else return;
        e.Handled = e.SuppressKeyPress = true;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    internal Action<int>? OpenCalculation { get; set; }

    internal KeyFigures(params (string Label, string Value)[] metrics)
    {
        figures = metrics.Take(3).Select(metric => Split(metric.Label, metric.Value)).ToArray();
        Dock = DockStyle.Top;
        Margin = new Padding(0, 0, 0, 16);
        TabStop = false;
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = "핵심 결과: " + string.Join(", ", figures.Select(f =>
            $"{f.Label} {f.Value}{(f.Unit.Length > 0 ? " " + f.Unit : "")}"));
        valueFont = new Font(Font.FontFamily, 19.5f, FontStyle.Bold);
        rowValueFont = new Font(Font.FontFamily, 16.5f, FontStyle.Bold);
        unitFont = new Font(Font.FontFamily, 9f);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        motion = new MotionClock(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        Height = HeightFor(600);
    }

    private static (string, string, string) Split(string label, string value)
    {
        var open = label.LastIndexOf(" (", StringComparison.Ordinal);
        return open > 0 && label.EndsWith(')')
            ? (label[..open], label[(open + 2)..^1], value)
            : (label, "", value);
    }

    internal bool KeepThreeColumns { get; init; }
    internal bool PlainCardSpacing { get; init; }
    private int CardGap => PlainCardSpacing ? DesktopTheme.Px(this, DesktopTheme.Space16) : Gap(this);
    private int ListGap => DesktopTheme.Px(this, PlainCardSpacing ? DesktopTheme.Space16 : RowGap);

    internal static int Gap(Control control) => DesktopTheme.Px(control, Arrow);

    private bool Wide(int width) => width >= DesktopTheme.Px(this, KeepThreeColumns ? 440 : WideMinimum);

    private int HeightFor(int width) => Wide(width)
        ? DesktopTheme.Px(this, CardHeight)
        : figures.Length * DesktopTheme.Px(this, RowHeight) + Math.Max(0, figures.Length - 1) * ListGap;

    public override Size GetPreferredSize(Size proposedSize)
    {
        var width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width : Math.Max(Width, 600);
        return new Size(width, HeightFor(width));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        // Height follows width only, so this settles after one pass.
        var height = HeightFor(Width);
        if (Height != height) Height = height;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (OpenCalculation is not null) Cursor = CardAt(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (OpenCalculation is { } open && e.Button == MouseButtons.Left && CardAt(e.Location) is >= 0 and var index)
            open(index);
    }

    private int CardAt(Point point)
    {
        for (var i = 0; i < figures.Length; i++)
            if (CardBounds(i, Wide(Width)).Contains(point)) return i;
        return -1;
    }

    private Rectangle CardBounds(int index, bool wide)
    {
        var gap = CardGap;
        var width = (Width - gap * (figures.Length - 1)) / figures.Length;
        var rowHeight = DesktopTheme.Px(this, RowHeight);
        return wide
            ? new Rectangle(index * (width + gap) + 1, 1, width - 2, Height - DesktopTheme.Px(this, 4) - 1)
            : new Rectangle(1, index * (rowHeight + ListGap), Width - 3, rowHeight - 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (figures.Length == 0) return;
        if (!shown && Visible && FindForm()?.Visible == true)
        {
            shown = true;
            motion.Start(MotionClock.Normal);
        }
        var custom = DesktopTheme.CustomColors;
        var background = custom ? DesktopTheme.Background : SystemColors.Control;
        var ink = custom ? DesktopTheme.Text : SystemColors.WindowText;
        var muted = custom ? DesktopTheme.Muted : SystemColors.WindowText;
        var border = custom ? DesktopTheme.Border : SystemColors.WindowText;
        var surface = custom ? DesktopTheme.Surface : SystemColors.Window;
        var radius = DesktopTheme.Px(this, DesktopTheme.Radius);
        var wide = Wide(Width);
        var inset = DesktopTheme.Px(this, 16);
        var progress = motion.At(MotionClock.Normal, 0, MotionClock.Out);
        Color Fade(Color color) => DesktopTheme.Blend(background, color, progress);

        for (var i = 0; i < figures.Length; i++)
        {
            var (label, unit, value) = figures[i];
            // Leave a few pixels around each card for its light shadow.
            var bounds = CardBounds(i, wide);
            if (custom)
                DesktopTheme.DrawShadow(e.Graphics, bounds, radius, DesktopTheme.Px(this, 4), DesktopTheme.Px(this, 1), // grid-exempt: 선·글리프 내부 및 그림자
                    DesktopTheme.Text, (int)(26 * Math.Clamp(progress, 0, 1)));
            DesktopTheme.Round(e.Graphics, bounds, radius, Fade(surface), Fade(border));

            var grade = DesktopTheme.GradeColor(value);
            if (PreviousResult && grade.HasValue) grade = custom ? DesktopTheme.DisabledFill : SystemColors.Control;
            var caption = PreviousResult ? $"{label} · 이전 결과" : label;
            if (TabStop && Focused && i == keyboardIndex)
                DesktopTheme.Round(e.Graphics, bounds, radius, Color.Transparent, custom ? DesktopTheme.Accent : SystemColors.Highlight);
            if (wide)
            {
                var top = new Rectangle(bounds.X + inset, bounds.Y + DesktopTheme.Px(this, 8), bounds.Width - inset * 2, Font.Height + 2);
                var labelBox = WithGlyph(e.Graphics, label, top, DesktopTheme.Accent);
                CenteredText.Draw(e.Graphics, caption, Font, labelBox, muted, Flags);
                var line = new Rectangle(top.X, top.Bottom + DesktopTheme.Px(this, 4), top.Width, bounds.Bottom - top.Bottom - DesktopTheme.Px(this, 8));
                DrawValue(e.Graphics, value, unit, grade, valueFont, line, false, ink, muted, radius);
                if (!PlainCardSpacing && i < figures.Length - 1)
                {
                    var gapBox = new Rectangle(bounds.Right, bounds.Y, CardGap, bounds.Height);
                    CenteredText.Draw(e.Graphics, "→", Font, gapBox, muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
            else
            {
                var text = new Rectangle(bounds.X + inset, bounds.Y, bounds.Width - inset * 2, bounds.Height);
                var labelBox = WithGlyph(e.Graphics, label, text, DesktopTheme.Accent);
                CenteredText.Draw(e.Graphics, $"{i + 1}. {caption}", Font, labelBox, muted, Flags | TextFormatFlags.VerticalCenter);
                DrawValue(e.Graphics, value, unit, grade, rowValueFont, text, true, ink, muted, radius);
            }
        }
    }

    // Pictogram for the quantity (volume, delay, density, LOS) before its label; returns the space left for text.
    private Rectangle WithGlyph(Graphics graphics, string label, Rectangle box, Color ink)
    {
        if (!DesktopTheme.CustomColors || Glyphs.ForQuantity(label) is not { } glyph) return box;
        var size = DesktopTheme.Px(this, 15); // grid-exempt: 선·글리프 내부 및 그림자
        Glyphs.Draw(graphics, glyph, new RectangleF(box.X, box.Y + (box.Height - size) / 2f, size, size), ink);
        var shift = size + DesktopTheme.Px(this, 6); // grid-exempt: 선·글리프 내부 및 그림자
        return new Rectangle(box.X + shift, box.Y, Math.Max(1, box.Width - shift), box.Height);
    }

    private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

    // Draws "value unit" left-aligned (cards) or right-aligned (rows), vertically centred in the box.
    private void DrawValue(Graphics graphics, string value, string unit, Color? grade, Font font, Rectangle box, bool right,
        Color ink, Color muted, int radius)
    {
        var plain = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        var valueSize = TextRenderer.MeasureText(graphics, value, font, Size.Empty, plain);
        var unitSize = unit.Length == 0 ? Size.Empty : TextRenderer.MeasureText(graphics, unit, unitFont, Size.Empty, plain);
        var pad = grade is null ? 0 : DesktopTheme.Px(this, 12); // grid-exempt: 선·글리프 내부 및 그림자
        var spacing = unit.Length == 0 ? 0 : DesktopTheme.Px(this, 4);
        var total = valueSize.Width + pad * 2 + spacing + unitSize.Width;
        var x = right ? box.Right - total : box.X;
        var y = box.Y + (box.Height - valueSize.Height) / 2;
        if (grade is { } fill && DesktopTheme.CustomColors)
        {
            var pill = new Rectangle(x, y - DesktopTheme.Px(this, 2), valueSize.Width + pad * 2, valueSize.Height + DesktopTheme.Px(this, 4)); // grid-exempt: 선·글리프 내부 및 그림자
            DesktopTheme.Round(graphics, pill, radius, fill, fill);
        }
        // Emphasised values use the accent; a grade on its colour keeps the dark ink.
        var valueInk = PreviousResult ? DesktopTheme.CustomColors ? DesktopTheme.DisabledText : SystemColors.GrayText
            : grade is null && DesktopTheme.CustomColors ? DesktopTheme.AccentText : ink;
        y += CenteredText.Shift(graphics, font, valueSize.Height);
        TextRenderer.DrawText(graphics, value, font, new Point(x + pad, y), valueInk, plain);
        if (unit.Length > 0)
            TextRenderer.DrawText(graphics, unit, unitFont,
                new Point(x + pad * 2 + valueSize.Width + spacing, y + valueSize.Height - unitSize.Height - DesktopTheme.Px(this, 2)), // grid-exempt: 선·글리프 내부 및 그림자
                muted, plain);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            motion.Dispose();
            valueFont.Dispose();
            rowValueFont.Dispose();
            unitFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
