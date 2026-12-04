using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed class StartupSplash : Form
{
    private const int LetterDelay = 90;
    private const int RevealDuration = 280;
    internal const int SubtitleDelay = 960;
    internal const int SubtitleDuration = 400;
    internal const int ShineDelay = 1450;
    internal const int ShineDuration = 540;
    private const int HoldDuration = 660;
    internal const int Duration = ShineDelay + ShineDuration + HoldDuration;
    private const string Title = "KHCA2026";
    private const string Subtitle = "Korea Highway Capacity Analyzer";
    private readonly Stopwatch elapsed = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    private readonly Font titleFont = new(FontFamily.GenericSansSerif, 39, FontStyle.Bold);
    private readonly Font versionFont = new(FontFamily.GenericSansSerif, 8.25f);
    private readonly string version = $"v{UpdateService.Current}";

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

        var shining = milliseconds >= ShineDelay && milliseconds < ShineDelay + ShineDuration;
        using var titleAndSubtitle = shining ? new GraphicsPath(FillMode.Winding) : null;
        for (var i = 0; i < letters.Length; i++)
        {
            if (i == 4) x += wordGap;
            var reveal = RevealAt(milliseconds - i * LetterDelay, RevealDuration);
            if (reveal > 0)
            {
                var color = i >= 4 ? DesktopTheme.Accent : Color.Black;
                var offset = (float)((1 - reveal) * DesktopTheme.Px(this, 6));
                using var letter = CreateOutline(letters[i], FontStyle.Bold, emSize, new PointF(x, y + offset), format);
                using var ink = new SolidBrush(DesktopTheme.Blend(BackColor, color, reveal));
                graphics.FillPath(ink, letter);
                titleAndSubtitle?.AddPath(letter, connect: false);
            }
            x += widths[i];
        }

        var subtitleProgress = Math.Clamp((milliseconds - SubtitleDelay) / SubtitleDuration, 0, 1);
        var subtitleReveal = RevealAt(milliseconds - SubtitleDelay, SubtitleDuration);
        if (subtitleReveal > 0)
        {
            var scale = lineWidth / subtitleBounds.Width;
            using var position = new Matrix(scale, 0, 0, 1,
                left - subtitleBounds.Left * scale, y + titleBottom + lineGap - subtitleBounds.Top);
            subtitle.Transform(position);
            DrawSubtitle(graphics, subtitle, subtitleProgress, subtitleReveal);
            titleAndSubtitle?.AddPath(subtitle, connect: false);
        }

        if (titleAndSubtitle is not null)
            DrawShine(graphics, titleAndSubtitle, (float)((milliseconds - ShineDelay) / ShineDuration));
        DrawVersion(graphics);
    }

    private void DrawSubtitle(Graphics graphics, GraphicsPath subtitle, double progress, double reveal)
    {
        // Feather the edges with increasingly faint strokes, then bring the solid outline into focus.
        var blur = (float)(1 - progress) * DesktopTheme.Px(this, 6);
        var opacity = (int)Math.Round(20 * Math.Sin(Math.PI * progress));
        if (opacity > 0)
        {
            using var feather = new Pen(Color.FromArgb(opacity, Color.Black), blur) { LineJoin = LineJoin.Round };
            for (var layer = 3; layer > 0; layer--)
            {
                feather.Width = blur * layer / 3;
                graphics.DrawPath(feather, subtitle);
            }
        }
        using var ink = new SolidBrush(DesktopTheme.Blend(BackColor, Color.Black, reveal * reveal));
        graphics.FillPath(ink, subtitle);
    }

    private void DrawShine(Graphics graphics, GraphicsPath text, float progress)
    {
        var bounds = text.GetBounds();
        var width = Math.Max(1, DesktopTheme.Px(this, 52));
        var center = bounds.Left - width + (bounds.Width + width * 2) * progress;
        var band = new RectangleF(center - width, bounds.Top, width * 2, bounds.Height);
        using var shine = new LinearGradientBrush(band, Color.Transparent, Color.Transparent, LinearGradientMode.Horizontal)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = [Color.FromArgb(0, Color.White), Color.FromArgb(185, Color.White), Color.FromArgb(0, Color.White)],
                Positions = [0f, .5f, 1f],
            },
        };
        var saved = graphics.Save();
        graphics.SetClip(band, CombineMode.Intersect);
        graphics.FillPath(shine, text);
        graphics.Restore(saved);
    }

    private void DrawVersion(Graphics graphics)
    {
        var inset = DesktopTheme.Px(this, 14);
        var bounds = Rectangle.Inflate(ClientRectangle, -inset, -inset);
        using var format = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far };
        using var ink = new SolidBrush(Color.FromArgb(111, 118, 128));
        graphics.DrawString(version, versionFont, ink, bounds, format);
    }

    private GraphicsPath CreateOutline(string text, FontStyle style, float size, PointF origin, StringFormat format)
    {
        var outline = new GraphicsPath();
        outline.AddString(text, titleFont.FontFamily, (int)style, size, origin, format);
        return outline;
    }

    private static double RevealAt(double milliseconds, int duration)
    {
        var progress = Math.Clamp(milliseconds / duration, 0, 1);
        return 1 - Math.Pow(1 - progress, 2);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            titleFont.Dispose();
            versionFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
