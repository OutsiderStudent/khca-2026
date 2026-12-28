using System.Collections.Concurrent;

namespace Khcm.Desktop;

// Text in the middle of its box by the shapes that are seen. The program font leaves more room below its letters than above them,
// and Windows rounds the rest upwards, so the plain vertical centre puts a letter one or two pixels too high in a badge or a button.
internal static class CenteredText
{
    // The height of a line and the middle of the letters in it, in pixels.
    private static readonly ConcurrentDictionary<(string Name, float Size, FontStyle Style, GraphicsUnit Unit, int Dpi), (int Line, double Middle)> Known = new();

    internal static void Draw(IDeviceContext target, string? text, Font? font, Rectangle box, Color ink, TextFormatFlags flags) =>
        TextRenderer.DrawText(target, text, font, Place(target, text, font, box, flags), ink, flags);

    internal static void Draw(IDeviceContext target, string? text, Font? font, Rectangle box, Color ink, Color back, TextFormatFlags flags) =>
        TextRenderer.DrawText(target, text, font, Place(target, text, font, box, flags), ink, back, flags);

    private static Rectangle Place(IDeviceContext target, string? text, Font? font, Rectangle box, TextFormatFlags flags)
    {
        if (!flags.HasFlag(TextFormatFlags.VerticalCenter) || font is null || string.IsNullOrEmpty(text)) return box;
        var lines = 1;
        if (!flags.HasFlag(TextFormatFlags.SingleLine))
        {
            var (line, _) = Measure(target, font);
            var room = flags.HasFlag(TextFormatFlags.WordBreak) ? new Size(Math.Max(1, box.Width), int.MaxValue) : Size.Empty;
            if (line > 0) lines = Math.Max(1, TextRenderer.MeasureText(target, text, font, room, flags & ~TextFormatFlags.VerticalCenter).Height / line);
        }
        return box with { Y = box.Y + Shift(target, font, box.Height, lines) };
    }

    // How far lines that Windows centres in this height have to go down.
    internal static int Shift(IDeviceContext target, Font font, int height, int lines = 1)
    {
        var (line, middle) = Measure(target, font);
        if (line == 0) return 0;
        var top = Math.Floor((height - lines * line) / 2.0);
        return (int)Math.Round(height / 2.0 - top - (lines - 1) * line / 2.0 - middle, MidpointRounding.AwayFromZero);
    }

    // The same for text that a toolbar, menu or status bar draws itself.
    internal static void Lower(ToolStripItemTextRenderEventArgs e)
    {
        if (e.TextFont is not { } font || e.TextRectangle.Height <= 0) return;
        e.TextRectangle = e.TextRectangle with { Y = e.TextRectangle.Y + Shift(e.Graphics, font, e.TextRectangle.Height) };
    }

    // A native text box shows its text at the top of its line; the box itself goes down by this much.
    internal static int EditShift(Control box) => DesktopTheme.Px(box, 2); // grid-exempt: 네이티브 편집 영역 보정

    private static (int Line, double Middle) Measure(IDeviceContext target, Font font)
    {
        var dpi = target is Graphics graphics ? (int)Math.Round(graphics.DpiY) : 96;
        var key = (font.Name, font.Size, font.Style, font.Unit, dpi);
        if (Known.TryGetValue(key, out var known)) return known;
        const TextFormatFlags plain = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        var size = TextRenderer.MeasureText(target, "E한", font, Size.Empty, plain);
        if (size.Width <= 0 || size.Height <= 0) return default;
        var middles = new List<double>();
        foreach (var letter in new[] { "E", "한" })
        {
            using var sample = new Bitmap(size.Width + 4, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            sample.SetResolution(dpi, dpi);
            using (var canvas = Graphics.FromImage(sample))
            {
                canvas.Clear(Color.White);
                TextRenderer.DrawText(canvas, letter, font, new Point(1, 0), Color.Black, Color.White, plain);
            }
            int top = -1, bottom = -1;
            for (var y = 0; y < sample.Height; y++)
                for (var x = 0; x < sample.Width; x++)
                    if (sample.GetPixel(x, y).G < 224) { if (top < 0) top = y; bottom = y; break; }
            if (top >= 0) middles.Add((top + bottom + 1) / 2.0);
        }
        // Letters, digits and Hangul share one place, so the texts of a row stay on one line.
        return Known[key] = middles.Count == 0 ? default : (size.Height, middles.Average());
    }
}
