namespace Khcm.Desktop;

internal sealed class DiamondLinkMotion : IDisposable
{
    private readonly Control owner;
    private readonly MotionClock motion;
    private (float Westbound, float Eastbound)? origin, target;

    internal DiamondLinkMotion(Control owner)
    {
        this.owner = owner;
        motion = new(() => owner.Invalidate(invalidateChildren: true), animateTabs: true, owner: owner, sampleInCapture: true);
    }

    internal bool Active => origin is not null;

    internal (float Westbound, float Eastbound) Bands(long westbound, long eastbound)
    {
        static float BandWidth(long lanes) => 4 + .75f * Math.Min(8, lanes);
        var next = (BandWidth(westbound), BandWidth(eastbound));
        if (target is { } previous && previous != next)
        {
            origin = MotionClock.Allowed && owner.Visible && MotionClock.IsOwnerActive(owner)
                ? At(previous) : null;
            if (origin is not null) motion.Start(MotionClock.Normal);
        }
        target = next;
        return At(next);
    }

    private (float Westbound, float Eastbound) At((float Westbound, float Eastbound) value)
    {
        if (origin is not { } start) return value;
        var fraction = (float)motion.At(MotionClock.Normal, 0, MotionClock.Out);
        if (fraction >= 1)
        {
            origin = null;
            return value;
        }
        return (start.Westbound + (value.Westbound - start.Westbound) * fraction,
            start.Eastbound + (value.Eastbound - start.Eastbound) * fraction);
    }

    internal void Reset() => origin = target = null;

    public void Dispose() => motion.Dispose();
}
