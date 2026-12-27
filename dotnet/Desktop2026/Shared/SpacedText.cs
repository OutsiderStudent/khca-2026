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

// Message text whose lines were already broken by the dialog.
internal sealed class SpacedLabel : Label
{
    public override Size GetPreferredSize(Size proposedSize)
    {
        var lines = Text.ReplaceLineEndings("\n").Split('\n');
        return new Size(lines.Max(line => SpacedText.Width(line, Font)) + 2, lines.Length * SpacedText.LineHeight(this, Font));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var y = 0;
        var height = SpacedText.LineHeight(this, Font);
        foreach (var line in Text.ReplaceLineEndings("\n").Split('\n'))
        {
            TextRenderer.DrawText(e.Graphics, line, Font, new Rectangle(0, y, Width, height), Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            y += height;
        }
    }
}
