namespace Khcm.Desktop;

// Selection is painted at its final position as soon as the active tab changes.
internal sealed class SlidingTabPill
{
    internal Rectangle Bounds { get; private set; }

    internal void MoveTo(Rectangle target) => Bounds = target;
}
