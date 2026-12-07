namespace Khcm.Desktop;

internal readonly record struct RoadArm(int Index, int LaneCount, int OutboundLaneCount, PointF Center, float LaneWidth,
    float Junction, float End, PointF Outward)
{
    internal float InboundWidth => LaneCount * LaneWidth;
    internal float OutboundWidth => OutboundLaneCount * LaneWidth;

    internal PointF Map(float across, float distance) => new(
        Center.X + distance * Outward.X - across * Outward.Y,
        Center.Y + distance * Outward.Y + across * Outward.X);

    internal (float Across, float Distance) Unmap(PointF point)
    {
        var dx = point.X - Center.X;
        var dy = point.Y - Center.Y;
        return (-dx * Outward.Y + dy * Outward.X, dx * Outward.X + dy * Outward.Y);
    }

    internal int? LaneAt(PointF point)
    {
        var (across, distance) = Unmap(point);
        return distance >= Junction && distance <= End && across < 0 && across >= -InboundWidth
            ? Math.Min((int)(-across / LaneWidth), LaneCount - 1)
            : null;
    }

    internal bool ContainsRoad(PointF point)
    {
        var (across, distance) = Unmap(point);
        return distance >= Junction && distance <= End && across >= -InboundWidth && across <= OutboundWidth;
    }
}

internal sealed record ChannelizedTurn(PointF[] Curve, PointF[] OuterKerb, PointF[] InnerKerb, PointF[] Island,
    float EntryJoin, float ExitJoin);

internal static class RoadPlanGeometry
{
    private const float Diagonal = 0.70710678f;
    private static readonly PointF[] Bearings =
    [
        new(0, -1), new(Diagonal, -Diagonal), new(1, 0), new(Diagonal, Diagonal),
        new(0, 1), new(-Diagonal, Diagonal), new(-1, 0), new(-Diagonal, -Diagonal),
    ];

    internal static float AuxiliaryLaneEnd(RoadArm arm, decimal length, float start) =>
        start + (arm.End - start) * (0.13f + 0.82f * (float)(length / (length + 45m)));

    internal static PointF[] AuxiliaryLaneOutline(RoadArm arm, bool entering, decimal length, float? join = null)
    {
        var edge = entering ? -arm.InboundWidth : arm.OutboundWidth;
        var outer = edge + (entering ? -arm.LaneWidth : arm.LaneWidth);
        var start = join ?? arm.Junction;
        var end = AuxiliaryLaneEnd(arm, length, start);
        var taperStart = end - (end - start) * 0.35f;
        return [arm.Map(edge, start), arm.Map(outer, start), arm.Map(outer, taperStart), arm.Map(edge, end)];
    }

    internal static PointF[] OutermostLaneEdge(RoadArm arm, bool entering, decimal length, float? join)
    {
        var edge = entering ? -arm.InboundWidth : arm.OutboundWidth;
        var far = arm.Map(edge, arm.End);
        if (length <= 0)
            return [far, arm.Map(edge, join ?? arm.Junction)];

        var auxiliary = AuxiliaryLaneOutline(arm, entering, length, join);
        return [far, auxiliary[3], auxiliary[2], auxiliary[1]];
    }

    internal static PointF[] AtGradeRightTurn(RoadArm source, RoadArm destination, bool withDeceleration, bool withAcceleration)
    {
        var entry = -source.InboundWidth + source.LaneWidth * (withDeceleration ? -0.5f : 0.5f);
        var exit = destination.OutboundWidth + destination.LaneWidth * (withAcceleration ? 0.5f : -0.5f);
        var start = source.Map(entry, source.Junction);
        var end = destination.Map(exit, destination.Junction);
        var handle = Math.Min(source.LaneWidth * 1.5f, Distance(start, end) * 0.55f);
        return [start, source.Map(entry, source.Junction - handle),
            destination.Map(exit, destination.Junction - handle), end];
    }

    internal static ChannelizedTurn RightTurn(RoadArm source, RoadArm destination, decimal deceleration, decimal acceleration, bool reserveEntryLane = false)
    {
        var width = source.LaneWidth;
        var entryReserve = reserveEntryLane || deceleration > 0 ? Math.Max(width * .9f, 7) : .35f * width;
        var join = Math.Min(source.Junction + 3.1f * width,
            Math.Max(source.Junction + .25f * width, source.End - entryReserve));
        var entry = -source.InboundWidth + width * (deceleration > 0 || reserveEntryLane ? -0.5f : 0.5f);
        var exit = destination.OutboundWidth + width * (acceleration > 0 ? 0.5f : -0.5f);
        var entryPoint = source.Map(entry, join);
        var exitPoint = destination.Map(exit, join);
        var handle = Math.Min((join - source.Junction) * 0.85f, Distance(entryPoint, exitPoint) * 0.48f);
        PointF[] curve = [entryPoint, source.Map(entry, join - handle), destination.Map(exit, join - handle), exitPoint];

        const int steps = 32;
        var outerKerb = new PointF[steps + 1];
        var innerKerb = new PointF[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            outerKerb[i] = OffsetCurve(curve, t, -width * 0.5f);
            innerKerb[i] = OffsetCurve(curve, t, width * 0.5f);
        }

        // The island follows the inside curve, leaving the slip lane clear.
        var island = new PointF[12];
        for (var i = 0; i < island.Length - 1; i++)
            island[i] = OffsetCurve(curve, 0.24f + 0.52f * i / (island.Length - 2), width * 0.5f);
        island[^1] = OffsetCurve(curve, 0.5f, width * 1.52f);
        return new ChannelizedTurn(curve, outerKerb, innerKerb, island, join, join);
    }

    // Follow the inner curb, then return toward the main junction on the land side of the slip lane.
    internal static PointF[] SignalIsland(RoadArm source, RoadArm destination, ChannelizedTurn turn, bool exitBay)
    {
        var width = source.LaneWidth;
        var margin = width * .10f;
        var middle = turn.InnerKerb.Length / 2;
        var inner = turn.InnerKerb[middle];
        var outer = turn.OuterKerb[middle];
        var apex = new PointF(inner.X + (inner.X - outer.X) * 1.05f, inner.Y + (inner.Y - outer.Y) * 1.05f);
        PointF[] polygon = [.. turn.InnerKerb[3..^3], apex];
        polygon = Clip(polygon, point => -source.InboundWidth - source.Unmap(point).Across - margin);
        var exitEdge = destination.OutboundWidth + (exitBay ? width : 0);
        return Clip(polygon, point => destination.Unmap(point).Across - exitEdge - margin);

        static PointF[] Clip(PointF[] points, Func<PointF, float> distance)
        {
            if (points.Length == 0) return points;
            var result = new List<PointF>();
            var previous = points[^1];
            var before = distance(previous);
            foreach (var point in points)
            {
                var after = distance(point);
                if ((before >= 0) != (after >= 0))
                {
                    var t = before / (before - after);
                    result.Add(new(previous.X + t * (point.X - previous.X), previous.Y + t * (point.Y - previous.Y)));
                }
                if (after >= 0) result.Add(point);
                previous = point;
                before = after;
            }
            return result.ToArray();
        }
    }

    private static PointF OffsetCurve(PointF[] curve, float t, float inset)
    {
        var s = 1 - t;
        var point = new PointF(
            s * s * s * curve[0].X + 3 * s * s * t * curve[1].X + 3 * s * t * t * curve[2].X + t * t * t * curve[3].X,
            s * s * s * curve[0].Y + 3 * s * s * t * curve[1].Y + 3 * s * t * t * curve[2].Y + t * t * t * curve[3].Y);
        var dx = s * s * (curve[1].X - curve[0].X) + 2 * t * s * (curve[2].X - curve[1].X) + t * t * (curve[3].X - curve[2].X);
        var dy = s * s * (curve[1].Y - curve[0].Y) + 2 * t * s * (curve[2].Y - curve[1].Y) + t * t * (curve[3].Y - curve[2].Y);
        var scale = inset / Math.Max(0.001f, MathF.Sqrt(dx * dx + dy * dy));
        return new PointF(point.X + dy * scale, point.Y - dx * scale);
    }

    private static float Distance(PointF first, PointF second)
    {
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    internal static RoadArm[] Layout(SizeF viewport, IReadOnlyList<bool> active, IReadOnlyList<int> laneCounts, IReadOnlyList<int> outboundCounts)
    {
        var side = Math.Max(0, Math.Min(viewport.Width, viewport.Height));
        var center = new PointF(viewport.Width / 2, viewport.Height / 2);
        var width = side / 40;
        var reach = side * 0.405f;
        var largest = laneCounts.Select((count, i) => active[i] ? Math.Max(count, outboundCounts[i]) : 0).Max();
        var junction = Math.Min(reach * 0.70f, Math.Max(width * 2.7f, width * (largest + 1)));
        return Bearings.Select((bearing, i) => new RoadArm(i, active[i] ? laneCounts[i] : 0, active[i] ? outboundCounts[i] : 0, center, width,
            junction, reach, bearing)).ToArray();
    }

    internal static PointF[] JunctionOutline(IEnumerable<RoadArm> roads, IEnumerable<PointF>? widenedMouths = null)
    {
        var points = roads.SelectMany(road => new[]
        {
            road.Map(-road.InboundWidth, road.Junction), road.Map(road.OutboundWidth, road.Junction),
        }).Concat(widenedMouths ?? []).Distinct().OrderBy(p => p.X).ThenBy(p => p.Y).ToArray();
        if (points.Length <= 2) return points;

        var hull = new List<PointF>();
        void Append(PointF point, int minimum)
        {
            while (hull.Count >= minimum + 2 && Cross(hull[^2], hull[^1], point) <= 0)
                hull.RemoveAt(hull.Count - 1);
            hull.Add(point);
        }
        foreach (var point in points) Append(point, 0);
        var lower = hull.Count - 1;
        foreach (var point in points.Reverse().Skip(1)) Append(point, lower);
        return hull.Take(hull.Count - 1).ToArray();
    }

    private static float Cross(PointF a, PointF b, PointF c) =>
        (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
}
