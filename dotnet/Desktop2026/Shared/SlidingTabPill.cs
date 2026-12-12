namespace Khcm.Desktop;

// Selection moves between labels without moving the controls or blocking selection.
internal sealed class SlidingTabPill
{
    private readonly int duration;
    private readonly MotionClock clock;
    private Rectangle from, to;

    internal SlidingTabPill(Control owner, int duration = MotionClock.Short, Action? redraw = null)
    {
        this.duration = duration;
        clock = new MotionClock(redraw ?? owner.Invalidate, animateTabs: true, owner: owner);
        owner.Disposed += (_, _) => clock.Dispose();
    }

    internal void MoveTo(Rectangle target, bool animate, Rectangle? start = null)
    {
        if (to == target && start is null) return;
        var previous = start ?? Bounds;
        to = target;
        from = animate && !previous.IsEmpty && !target.IsEmpty ? previous : target;
        if (from != to) clock.Start(duration);
    }

    internal Rectangle Bounds
    {
        get
        {
            if (from == to) return to;
            var progress = clock.At(duration, 0, MotionClock.InOut);
            int Fit(int start, int end) => (int)Math.Round(start + (end - start) * progress);
            return new Rectangle(Fit(from.X, to.X), Fit(from.Y, to.Y),
                Math.Max(1, Fit(from.Width, to.Width)), Math.Max(1, Fit(from.Height, to.Height)));
        }
    }
}
