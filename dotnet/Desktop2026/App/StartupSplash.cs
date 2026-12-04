using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed class StartupSplash : Form
{
    private const int LetterDelay = 90;
    private const int RevealDuration = 280;
    private const int SubtitleDelay = 700;
    private const int HoldDuration = 820;
    internal const int Duration = SubtitleDelay + RevealDuration + HoldDuration;
    private const string Title = "KHCA2026";
    private const string Subtitle = "Korea Highway Capacity Analyzer";
    private readonly Stopwatch elapsed = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Font titleFont = new(FontFamily.GenericSansSerif, 39, FontStyle.Bold);

    internal StartupSplash()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(470, 260);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.White;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        timer.Tick += (_, _) =>
        {
            if (elapsed.ElapsedMilliseconds >= Duration) Close();
            else Invalidate();
        };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        elapsed.Start();
        timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        DrawFrame(e.Graphics, elapsed.Elapsed.TotalMilliseconds);
    }

    internal void DrawFrame(Graphics graphics, double milliseconds)
    {
        graphics.Clear(BackColor);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var format = new StringFormat(StringFormat.GenericTypographic);
        var letters = Title.Select(c => c.ToString()).ToArray();
        var widths = letters.Select(letter => graphics.MeasureString(letter, titleFont, PointF.Empty, format).Width).ToArray();
        var emSize = titleFont.SizeInPoints * graphics.DpiY / 72;
        var wordGap = titleFont.GetHeight(graphics) * .28f;
        var titleWidth = widths.Sum() + wordGap;

        // Use the visible edges of K and 6, excluding the font side bearings.
        using var firstLetter = CreateOutline(letters[0], FontStyle.Bold, emSize, PointF.Empty, format);
        using var lastLetter = CreateOutline(letters[^1], FontStyle.Bold, emSize, new PointF(titleWidth - widths[^1], 0), format);
        var leftEdge = firstLetter.GetBounds().Left;
        var rightEdge = lastLetter.GetBounds().Right;
        var lineWidth = rightEdge - leftEdge;
        var titleTop = firstLetter.GetBounds().Top;
        var titleBottom = Math.Max(firstLetter.GetBounds().Bottom, lastLetter.GetBounds().Bottom);
        using var subtitle = CreateOutline(Subtitle, FontStyle.Regular, emSize * .31f, PointF.Empty, format);
        var subtitleBounds = subtitle.GetBounds();
        var lineGap = DesktopTheme.Px(this, 12);
        var left = (ClientSize.Width - lineWidth) / 2;
        var top = (ClientSize.Height - (titleBottom - titleTop + lineGap + subtitleBounds.Height)) / 2;
        var x = left - leftEdge;
        var y = top - titleTop;

        for (var i = 0; i < letters.Length; i++)
        {
            if (i == 4) x += wordGap;
            var reveal = RevealAt(milliseconds - i * LetterDelay);
            if (reveal > 0)
            {
                var color = i >= 4 ? DesktopTheme.Accent : Color.Black;
                var offset = (float)((1 - reveal) * DesktopTheme.Px(this, 6));
                using var letter = CreateOutline(letters[i], FontStyle.Bold, emSize, new PointF(x, y + offset), format);
                using var ink = new SolidBrush(DesktopTheme.Blend(BackColor, color, reveal));
                graphics.FillPath(ink, letter);
            }
            x += widths[i];
        }

        var subtitleReveal = RevealAt(milliseconds - SubtitleDelay);
        if (subtitleReveal > 0)
        {
            var scale = lineWidth / subtitleBounds.Width;
            using var position = new Matrix(scale, 0, 0, 1,
                left - subtitleBounds.Left * scale, y + titleBottom + lineGap - subtitleBounds.Top);
            subtitle.Transform(position);
            using var ink = new SolidBrush(DesktopTheme.Blend(BackColor, Color.Black, subtitleReveal));
            graphics.FillPath(ink, subtitle);
        }
    }

    private GraphicsPath CreateOutline(string text, FontStyle style, float size, PointF origin, StringFormat format)
    {
        var outline = new GraphicsPath();
        outline.AddString(text, titleFont.FontFamily, (int)style, size, origin, format);
        return outline;
    }

    private static double RevealAt(double milliseconds)
    {
        var progress = Math.Clamp(milliseconds / RevealDuration, 0, 1);
        return 1 - Math.Pow(1 - progress, 2);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            titleFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
