namespace Khcm.Desktop;

// Wrapped text with room between the lines. The program font reports a line height close to its glyph height,
// so the native multi-line drawing leaves the lines touching.
internal static class SpacedText
{
    private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
        TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;

    internal static int LineHeight(Control control, Font font) =>
        Math.Max(font.Height, (int)Math.Round(font.SizeInPoints / 72 * control.DeviceDpi * 1.55));

    internal static int Width(string text, Font font) => TextRenderer.MeasureText(text, font, Size.Empty, Flags).Width;

    // Break at spaces; a single word wider than the line breaks where it must.
    internal static List<string> Wrap(string text, Font font, int width)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = line.Length == 0 ? word : line + " " + word;
                if (Width(candidate, font) <= width) { line = candidate; continue; }
                if (line.Length > 0) lines.Add(line);
                line = word;
                while (line.Length > 1 && Width(line, font) > width)
                {
                    var fit = line.Length - 1;
                    while (fit > 1 && Width(line[..fit], font) > width) fit--;
                    lines.Add(line[..fit]);
                    line = line[fit..];
                }
            }
            lines.Add(line);
        }
        return lines;
    }

    internal static void Draw(Graphics graphics, Control control, string text, Font font, Rectangle bounds, Color color, bool center = false)
    {
        if (bounds.Width < 1 || bounds.Height < 1) return;
        var lines = Wrap(text, font, bounds.Width);
        var height = LineHeight(control, font);
        var shown = Math.Clamp(bounds.Height / height, 1, lines.Count);
        var y = bounds.Top + (center ? Math.Max(0, (bounds.Height - shown * height) / 2) : 0);
        for (var i = 0; i < shown; i++, y += height)
            TextRenderer.DrawText(graphics, i == shown - 1 && shown < lines.Count ? string.Join(" ", lines.Skip(i)) : lines[i], font,
                new Rectangle(bounds.Left, y, bounds.Width, height), color, Flags | TextFormatFlags.EndEllipsis);
    }
}

// Text that wraps to its own width, or to MaximumSize when it sizes itself.
internal sealed class SpacedLabel : Label
{
    // Layout asks for the same wrapping many times.
    private (string Text, Font Font, int Width, int Dpi) wrappedFor;
    private List<string> wrapped = [];

    private List<string> Lines(int width)
    {
        var key = (Text, Font, width, DeviceDpi);
        if (wrapped.Count == 0 || wrappedFor != key)
        {
            wrapped = SpacedText.Wrap(Text, Font, width);
            wrappedFor = key;
        }
        return wrapped;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var room = MaximumSize.Width > 0 ? Math.Max(1, MaximumSize.Width - Padding.Horizontal - 2) : int.MaxValue;
        var lines = Lines(room);
        return new Size(lines.Max(line => SpacedText.Width(line, Font)) + 2 + Padding.Horizontal,
            lines.Count * SpacedText.LineHeight(this, Font) + Padding.Vertical);
    }

    internal int HeightFor(int width) => Padding.Vertical + SpacedText.LineHeight(this, Font) *
        Lines(Math.Max(1, width - Padding.Horizontal)).Count;

    protected override void OnPaint(PaintEventArgs e)
    {
        var y = Padding.Top;
        var height = SpacedText.LineHeight(this, Font);
        var width = Math.Max(1, Width - Padding.Horizontal);
        foreach (var line in Lines(width))
        {
            TextRenderer.DrawText(e.Graphics, line, Font, new Rectangle(Padding.Left, y, width, height), Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            y += height;
        }
    }
}
