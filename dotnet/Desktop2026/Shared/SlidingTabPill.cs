namespace Khcm.Desktop;

// The marked tab. The page and the target change at once. A pill made with a repaint action slides there: its front edge
// leaves first and its back edge follows, so it stretches on the way.
internal sealed class SlidingTabPill
{
    private const int Lead = 150, Trail = 300;
    private readonly MotionClock? motion;
    private Rectangle from;

    internal SlidingTabPill() { }

    internal SlidingTabPill(Action repaint, Control owner)
    {
        motion = new MotionClock(repaint, animateTabs: true, owner: owner);
        owner.Disposed += (_, _) => motion.Dispose();
    }

    internal Rectangle Bounds { get; private set; }

    internal void MoveTo(Rectangle target) => Bounds = target;

    internal void SlideTo(Rectangle target)
    {
        from = Shown;
        Bounds = target;
        if (motion is null || from.Width <= 0 || target.Width <= 0 || from.Top != target.Top || from == target) return;
        motion.Start(Trail);
    }

    internal Rectangle Shown
    {
        get
        {
            if (motion is null || from.Width <= 0 || Bounds.Width <= 0) return Bounds;
            double lead = motion.At(Lead, 0, MotionClock.Out), trail = motion.At(Trail, 0, MotionClock.Out);
            if (trail >= 1) return Bounds;
            var forward = Bounds.Left > from.Left;
            int Move(int start, int end, double at) => (int)Math.Round(start + (end - start) * at);
            return Rectangle.FromLTRB(Move(from.Left, Bounds.Left, forward ? trail : lead), Bounds.Top,
                Move(from.Right, Bounds.Right, forward ? lead : trail), Bounds.Bottom);
        }
    }
}
