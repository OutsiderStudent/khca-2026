namespace Khcm.Desktop;

// Selection moves across the tab strip. The tab pages themselves still switch natively.
internal sealed class SlidingTabPill
{
    private const int Duration = MotionClock.Short;
    private readonly MotionClock clock;
    private Rectangle from, to;

    internal SlidingTabPill(Control owner)
    {
        clock = new MotionClock(owner.Invalidate, animateTabs: true, owner: owner);
        owner.Disposed += (_, _) => clock.Dispose();
    }

    internal void MoveTo(Rectangle target, bool animate)
    {
        if (to == target) return;
        var previous = Bounds;
        to = target;
        from = animate && !previous.IsEmpty && !target.IsEmpty ? previous : target;
        if (from != to) clock.Start(Duration);
    }

    internal Rectangle Bounds
    {
        get
        {
            if (from == to) return to;
            var progress = clock.At(Duration, 0, MotionClock.InOut);
            int Fit(int start, int end) => (int)Math.Round(start + (end - start) * progress);
            return new Rectangle(Fit(from.X, to.X), Fit(from.Y, to.Y),
                Math.Max(1, Fit(from.Width, to.Width)), Math.Max(1, Fit(from.Height, to.Height)));
        }
    }
}
