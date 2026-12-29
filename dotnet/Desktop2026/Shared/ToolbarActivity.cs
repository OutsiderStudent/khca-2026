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
    private readonly string? stillCaption;
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer timer = new();
    private bool visible;
    private bool animated;
    private double? completedAt;
    private double opacity = 1;
    private bool disposed;

    internal ToolbarActivity(ToolStripItem item, string? stillCaption = null)
    {
        this.item = item;
        this.stillCaption = stillCaption;
        window = item.Owner?.FindForm();
        while (window is { TopLevel: false, Parent: { } parent }) window = parent.FindForm();
        if (Activities.TryGetValue(item, out var previous)) previous.Finish();
        Activities.Add(item, this);
        item.Disposed += ItemDisposed;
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

    // The soft shadow of the main command lies outside the button.
    private void Repaint()
    {
        if (item.Owner is { } strip && item.Placement == ToolStripItemPlacement.Main) strip.Invalidate(Rectangle.Inflate(item.Bounds, 12, 12)); // grid-exempt: 선·글리프 내부 및 그림자
        else item.Invalidate();
    }
    private void ItemDisposed(object? sender, EventArgs e) => Finish();

    private bool OwnerActive => window is { WindowState: not FormWindowState.Minimized } && Form.ActiveForm == window;

    private void Update()
    {
        if (item.IsDisposed)
        {
            Finish();
            return;
        }
        var active = OwnerActive;
        if (completedAt is { } end)
        {
            var exitTime = MotionClock.ElapsedMillisecondsForCheck ?? (elapsed.Elapsed.TotalMilliseconds - end);
            opacity = 1 - MotionClock.Out.At(exitTime / MotionClock.Short);
            if (!active || !MotionClock.Allowed || opacity <= 0) Finish();
            else Repaint();
            return;
        }
        visible = elapsed.ElapsedMilliseconds >= Delay;
        animated = visible && active && MotionClock.Allowed;
        if (active && (!visible || animated))
        {
            var interval = visible ? 16 : Math.Max(1, Delay - (int)elapsed.ElapsedMilliseconds);
            if (timer.Interval != interval) timer.Interval = interval;
            if (!timer.Enabled) timer.Start();
        }
        else timer.Stop();
        Repaint();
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
        ink = Color.FromArgb((int)Math.Round(ink.A * activity.opacity), ink);
        if (activity.animated)
        {
            using var pen = new Pen(ink, Math.Max(1, diameter / 6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            var clock = activity.completedAt ?? activity.elapsed.Elapsed.TotalMilliseconds;
            graphics.DrawArc(pen, ring, (float)(clock % 900 * 360d / 900), 235);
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
        if (disposed || completedAt is not null) return;
        if (visible && OwnerActive && MotionClock.Allowed)
        {
            completedAt = elapsed.Elapsed.TotalMilliseconds;
            timer.Interval = 16;
            timer.Start();
        }
        else Finish();
    }

    internal static (double Opacity, bool Animated) Snapshot(ToolStripItem item) =>
        Activities.TryGetValue(item, out var activity) && activity.visible ? (activity.opacity, activity.animated) : default;

    internal static bool IsBusy(ToolStripItem item) => Activities.TryGetValue(item, out var activity) && activity.completedAt is null;

    // Time since the progress sign appeared, while it turns.
    internal static double? RunningFor(ToolStripItem item) =>
        Activities.TryGetValue(item, out var activity) && activity is { animated: true, completedAt: null }
            ? Math.Max(0, activity.elapsed.Elapsed.TotalMilliseconds - Delay) : null;

    internal static string? StillCaption(ToolStripItem item) =>
        Activities.TryGetValue(item, out var activity) && activity.visible && !activity.animated ? activity.stillCaption : null;

    private void Finish()
    {
        if (disposed) return;
        disposed = true;
        timer.Dispose();
        item.Disposed -= ItemDisposed;
        AppSettings.MotionPreferenceChanged -= Update;
        if (window is not null)
        {
            window.Activated -= ActivityChanged;
            window.Deactivate -= ActivityChanged;
            window.SizeChanged -= ActivityChanged;
        }
        Activities.Remove(item);
        if (!item.IsDisposed) Repaint();
    }
}
