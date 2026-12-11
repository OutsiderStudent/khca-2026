using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

internal sealed class ToolbarActivity : IDisposable
{
    private const int Delay = 300;
    private static readonly ConditionalWeakTable<ToolStripItem, ToolbarActivity> Activities = new();
    private readonly ToolStripItem item;
    private readonly Form? window;
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer timer = new();
    private bool visible;
    private bool animated;

    internal ToolbarActivity(ToolStripItem item)
    {
        this.item = item;
        window = item.Owner?.FindForm();
        while (window is { TopLevel: false, Parent: { } parent }) window = parent.FindForm();
        Activities.Add(item, this);
        if (window is not null)
        {
            window.Activated += ActivityChanged;
            window.Deactivate += ActivityChanged;
            window.SizeChanged += ActivityChanged;
        }
        AppSettings.MotionPreferenceChanged += Update;
        timer.Tick += ActivityChanged;
        Update();
    }

    private void ActivityChanged(object? sender, EventArgs e) => Update();

    private void Update()
    {
        if (item.IsDisposed)
        {
            timer.Stop();
            return;
        }
        var active = window is { WindowState: not FormWindowState.Minimized } && Form.ActiveForm == window;
        visible = elapsed.ElapsedMilliseconds >= Delay;
        animated = visible && active && MotionClock.Allowed;
        if (active && (!visible || animated))
        {
            var interval = visible ? 16 : Math.Max(1, Delay - (int)elapsed.ElapsedMilliseconds);
            if (timer.Interval != interval) timer.Interval = interval;
            if (!timer.Enabled) timer.Start();
        }
        else timer.Stop();
        item.Invalidate();
    }

    internal static bool Paint(ToolStripItem item, Graphics graphics, Rectangle bounds, Color ink)
    {
        if (!Activities.TryGetValue(item, out var activity) || !activity.visible || bounds.Width < 4 || bounds.Height < 4)
            return false;
        var diameter = Math.Max(2, Math.Min(bounds.Width, bounds.Height) - 4);
        var ring = new RectangleF(bounds.X + (bounds.Width - diameter) / 2f,
            bounds.Y + (bounds.Height - diameter) / 2f, diameter, diameter);
        var previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (activity.animated)
        {
            using var pen = new Pen(ink, Math.Max(1, diameter / 6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawArc(pen, ring, (float)(activity.elapsed.ElapsedMilliseconds % 900 * 360d / 900), 235);
        }
        else
        {
            using var fill = new SolidBrush(ink);
            graphics.FillEllipse(fill, RectangleF.Inflate(ring, -diameter / 4f, -diameter / 4f));
        }
        graphics.SmoothingMode = previous;
        return true;
    }

    public void Dispose()
    {
        timer.Dispose();
        AppSettings.MotionPreferenceChanged -= Update;
        if (window is not null)
        {
            window.Activated -= ActivityChanged;
            window.Deactivate -= ActivityChanged;
            window.SizeChanged -= ActivityChanged;
        }
        Activities.Remove(item);
        if (!item.IsDisposed) item.Invalidate();
    }
}
