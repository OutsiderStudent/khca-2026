using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed partial class StartupSplash : Form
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
    private SplashLayer? layer;
    private bool animate;
    private readonly string version;

    internal StartupSplash(ReleaseVersion? release = null)
    {
        version = (release ?? UpdateService.Current).DisplayName(prefix: true);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(506, 296);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = DesktopTheme.Surface;
        ShowInTaskbar = false;

        timer.Tick += (_, _) =>
        {
            if (elapsed.ElapsedMilliseconds >= Duration) Close();
            else if (animate) Present(elapsed.Elapsed.TotalMilliseconds);
        };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x00080000; // WS_EX_LAYERED
            return parameters;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        animate = MotionClock.Allowed;
        Present(animate ? 0 : Duration);
        elapsed.Start();
        timer.Start();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        if (layer is null) return;
        layer.Dispose();
        layer = null;
        Present(animate ? elapsed.Elapsed.TotalMilliseconds : Duration);
    }

    private void Present(double milliseconds)
    {
        layer ??= new SplashLayer(DeviceDpi);
        layer.Draw(this, milliseconds);
        layer.Present(Handle, Location);
    }

    internal void DrawFrame(Graphics graphics, double milliseconds, Size content, int dpi)
    {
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
        var lineGap = Scale(12, dpi);
        var left = (content.Width - lineWidth) / 2;
        var top = (content.Height - (titleBottom - titleTop + lineGap + subtitleBounds.Height)) / 2;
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
                var color = i >= 4 ? DesktopTheme.Accent : Theme.WindowText;
                var offset = (float)((1 - reveal) * Scale(6, dpi));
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
            DrawSubtitle(graphics, subtitle, subtitleProgress, subtitleReveal, dpi);
            titleAndSubtitle?.AddPath(subtitle, connect: false);
        }

        if (titleAndSubtitle is not null)
            DrawShine(graphics, titleAndSubtitle, (float)((milliseconds - ShineDelay) / ShineDuration), dpi);
        DrawVersion(graphics, content, dpi);
    }

    private void DrawSubtitle(Graphics graphics, GraphicsPath subtitle, double progress, double reveal, int dpi)
    {
        // Feather the edges with increasingly faint strokes, then bring the solid outline into focus.
        var blur = (float)(1 - progress) * Scale(6, dpi);
        var opacity = (int)Math.Round(20 * Math.Sin(Math.PI * progress));
        if (opacity > 0)
        {
            using var feather = new Pen(Color.FromArgb(opacity, Theme.WindowText), blur) { LineJoin = LineJoin.Round };
            for (var layer = 3; layer > 0; layer--)
            {
                feather.Width = blur * layer / 3;
                graphics.DrawPath(feather, subtitle);
            }
        }
        using var ink = new SolidBrush(DesktopTheme.Blend(BackColor, Theme.WindowText, reveal * reveal));
        graphics.FillPath(ink, subtitle);
    }

    private void DrawShine(Graphics graphics, GraphicsPath text, float progress, int dpi)
    {
        var bounds = text.GetBounds();
        var width = Math.Max(1, Scale(52, dpi));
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

    internal bool VersionFits { get; private set; }

    private void DrawVersion(Graphics graphics, Size content, int dpi)
    {
        var inset = Scale(14, dpi);
        var bounds = Rectangle.Inflate(new Rectangle(Point.Empty, content), -inset, -inset);
        using var format = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far };
        using var ink = new SolidBrush(Theme.Tone(Color.FromArgb(111, 118, 128)));
        var size = graphics.MeasureString(version, versionFont);
        VersionFits = size.Width <= bounds.Width && size.Height <= bounds.Height;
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
            layer?.Dispose();
            titleFont.Dispose();
            versionFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
