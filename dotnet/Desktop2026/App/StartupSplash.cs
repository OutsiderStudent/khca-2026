using System.Diagnostics;
using System.Drawing.Text;

namespace Khcm.Desktop;

internal sealed class StartupSplash : Form
{
    internal const int Duration = 680;
    private const int LetterDelay = 53;
    private const int RevealDuration = 180;
    private const string Title = "KHCM2026";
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
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var format = new StringFormat(StringFormat.GenericTypographic);
        var letters = Title.Select(c => c.ToString()).ToArray();
        var widths = letters.Select(letter => graphics.MeasureString(letter, titleFont, PointF.Empty, format).Width).ToArray();
        var gap = Math.Max(1, titleFont.GetHeight(graphics) * .28f);
        var x = (ClientSize.Width - widths.Sum() - gap) / 2;
        var y = (ClientSize.Height - titleFont.GetHeight(graphics)) / 2;
        for (var i = 0; i < letters.Length; i++)
        {
            var part = i >= 4;
            if (i == 4) x += gap;
            var progress = Math.Clamp((milliseconds - i * LetterDelay) / RevealDuration, 0, 1);
            if (progress > 0)
            {
                var eased = 1 - Math.Pow(1 - progress, 2);
                using var ink = new SolidBrush(DesktopTheme.Blend(BackColor, part ? DesktopTheme.Accent : Color.Black, eased));
                var offset = (float)((1 - eased) * DesktopTheme.Px(this, 6));
                graphics.DrawString(letters[i], titleFont, ink, new PointF(x, y + offset), format);
            }
            x += widths[i];
        }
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
