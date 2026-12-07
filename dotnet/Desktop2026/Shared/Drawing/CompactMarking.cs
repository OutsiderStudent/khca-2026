using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Short approach symbols reuse Annex 6's white stems and triangular heads.
// A head dimension of one unit corresponds to the minimum measurable head size.
internal static class CompactMarking
{
    internal static float HeadSize(SignalTurn turns, RectangleF box)
    {
        if (turns.HasFlag(SignalTurn.UTurn))
            return RoadMarkings.MeasureHead(turns, box, RoadMarkingStyle.General);
        if (turns == SignalTurn.None) return 0;
        var (_, width, height) = Dimensions(turns);
        return Math.Max(0, Math.Min(box.Width / width, box.Height / height));
    }

    internal static bool Draw(Graphics graphics, SignalTurn turns, RectangleF box, bool plan = false)
    {
        if (turns.HasFlag(SignalTurn.UTurn))
            return RoadMarkings.Draw(graphics, turns, box, RoadMarkingStyle.General, plan);
        var scale = HeadSize(turns, box);
        if (!float.IsFinite(scale) || scale <= 0 || plan && scale * PlanMarking.DeviceScale(graphics) < RoadMarkings.MinimumPlanHead) return false;
        var (minX, width, height) = Dimensions(turns);
        var center = minX + width / 2;
        var through = turns.HasFlag(SignalTurn.Through);
        var forkY = through ? 4.65f : .75f;
        const float halfStem = .125f; // Annex 6 nominal shaft/head ratio of 15:60.
        const float straightHeadLength = 220f / 60;
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        void Add(params PointF[] points) => graphics.FillPolygon(Brushes.White, points.Select(point =>
            new PointF(box.Left + box.Width / 2 + (center - point.X) * scale,
                box.Bottom - point.Y * scale)).ToArray());

        Add(new(-halfStem, through ? straightHeadLength - .05f : forkY - halfStem),
            new(halfStem, through ? straightHeadLength - .05f : forkY - halfStem),
            new(halfStem, height), new(-halfStem, height));
        if (through)
            Add(new(0, 0), new(.5f, straightHeadLength), new(-.5f, straightHeadLength));

        if (turns.HasFlag(SignalTurn.Left))
            Add(new(0, forkY - halfStem), new(-.63f, forkY - halfStem), new(-.63f, forkY - .75f),
                new(-1.63f, forkY), new(-.63f, forkY + .75f), new(-.63f, forkY + halfStem), new(0, forkY + halfStem));
        if (turns.HasFlag(SignalTurn.Right))
            Add(new(0, forkY + halfStem), new(.63f, forkY + halfStem), new(.63f, forkY + .75f),
                new(1.63f, forkY), new(.63f, forkY - .75f), new(.63f, forkY - halfStem), new(0, forkY - halfStem));

        graphics.Restore(state);
        return true;
    }

    private static (float MinX, float Width, float Height) Dimensions(SignalTurn turns)
    {
        var through = turns.HasFlag(SignalTurn.Through);
        var left = turns.HasFlag(SignalTurn.Left) ? -1.63f : through ? -.5f : -.125f;
        var right = turns.HasFlag(SignalTurn.Right) ? 1.63f : through ? .5f : .125f;
        return (left, right - left, through ? 8.33f : 4.25f);
    }
}
