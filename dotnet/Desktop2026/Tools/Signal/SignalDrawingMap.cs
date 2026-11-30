using Khcm.Edition2026;

namespace Khcm.Desktop;

// Explicit mapping between the eight-bearing plan geometry (Shared/Drawing/RoadPlanGeometry.cs, RoadLaneRules.cs)
// and the 2026 signal model; the drawing (SignalPlanSketch) reads only these tables.
internal static class SignalDrawingMap
{
    // 2013 approach index i is the leg whose outward bearing is i × 45° clockwise from north
    // (SignalTopology.Directions: SB, SWB, WB, NWB, NB, NEB, EB, SEB, named by travel direction).
    // 2026 legs sit on clock positions (30° steps; SignalFiveLegGeometry.DirectionAt). Only the four
    // cardinal 2013 legs have an exact 2026 counterpart; the 45° diagonals have none.
    internal static readonly IReadOnlyDictionary<int, SignalDirection> Approach2013 = new Dictionary<int, SignalDirection>
    {
        [0] = SignalDirection.Southbound, // SB: leg at 12 o'clock (north), traffic heading south
        [2] = SignalDirection.Westbound,  // WB: leg at 3 o'clock (east)
        [4] = SignalDirection.Northbound, // NB: leg at 6 o'clock (south)
        [6] = SignalDirection.Eastbound,  // EB: leg at 9 o'clock (west)
    };

    // Direction names on screen and in the plans (user request 2026-11-30): SB, NB, EB, WB. The calculation
    // engine and the KHCS exchange files keep their Korean names (SignalAnalysis.DirectionName).
    internal static string DirectionLabel(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => "NB", SignalDirection.Southbound => "SB",
        SignalDirection.Eastbound => "EB", SignalDirection.Westbound => "WB",
        _ => SignalAnalysis.DirectionName(direction),
    };

    // Clock position of each cardinal 2026 approach (12 o'clock = 0).
    internal static int CardinalClock(SignalDirection direction) => direction switch
    {
        SignalDirection.Southbound => 0, SignalDirection.Westbound => 3,
        SignalDirection.Northbound => 6, SignalDirection.Eastbound => 9,
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    // Outward unit vector (screen coordinates, y down) of a leg at a clock position.
    // Legs are drawn on the eight compass bearings (user request 2026-12-01): the diagonal clock positions
    // 2, 4, 8 and 10 of the 5·6-leg geometry are drawn at 45°, 135°, 225° and 315°. Other clock positions
    // (1, 5, 7, 11, only in older files) keep their 30° step.
    internal static PointF Outward(int clock)
    {
        var degrees = clock switch { 2 => 45f, 4 => 135f, 8 => 225f, 10 => 315f, _ => clock * 30f };
        var angle = degrees * MathF.PI / 180;
        return new PointF(MathF.Sin(angle), -MathF.Cos(angle));
    }

    // Name of a leg by the direction its traffic travels, on the eight compass bearings: the leg at 12 o'clock
    // carries SB traffic, the one at 2 o'clock SWB... Older clock positions take the nearest bearing.
    internal static string LegDirectionLabel(int clock) => (((clock % 12) + 12) % 12) switch
    {
        0 => "SB", 1 or 2 => "SWB", 3 => "WB", 4 or 5 => "NWB", 6 => "NB", 7 or 8 => "NEB", 9 => "EB", _ => "SEB",
    };

    // 2013 lane marking codes (ApproachPlan.MarkingNames) and their 2026 movements.
    //  0 미지정 → None             5 좌회전 → Left            9 좌·직·우 → Left|Through|Right
    //  1 중앙버스 좌회전 → (none)   6 직진 → Through           10 직·우 → Through|Right
    //  2 중앙버스 직진 → (none)     7 우회전 → Right           11 좌·우 → Left|Right
    //  3 좌·유턴 → Left|UTurn       8 좌·직 → Left|Through
    //  4 직·유턴 → Through|UTurn       12 유턴 → UTurn (2026: 별표 6 진행방향(537) 유턴, drawn in the 2013 style)
    // 2026 has no median bus lane type, so codes 1 and 2 have no 2026 movement and are never produced.
    private static readonly (int Code, SignalTurn Turns)[] Markings =
    [
        (0, SignalTurn.None), (3, SignalTurn.Left | SignalTurn.UTurn), (4, SignalTurn.Through | SignalTurn.UTurn),
        (5, SignalTurn.Left), (6, SignalTurn.Through), (7, SignalTurn.Right), (8, SignalTurn.Left | SignalTurn.Through),
        (9, SignalTurn.Left | SignalTurn.Through | SignalTurn.Right), (10, SignalTurn.Through | SignalTurn.Right),
        (11, SignalTurn.Left | SignalTurn.Right), (12, SignalTurn.UTurn),
    ];

    // The marking image for a 2026 lane, or null when there is none (right with U-turn,
    // and other combinations): those are drawn as vector arrows.
    internal static int? MarkingCode(SignalTurn turns)
    {
        foreach (var (code, mapped) in Markings)
            if (mapped == turns) return code;
        return null;
    }

    internal static SignalTurn? Turns(int code)
    {
        foreach (var (mapped, turns) in Markings)
            if (mapped == code) return turns;
        return null;
    }

    // Movement from one leg into another, by the turning angle between the entering and leaving headings
    // (2013 RoadLaneRules.ByBearing, generalised from 45° steps to any angle).
    internal static RoadMovement Movement(PointF fromOutward, PointF toOutward)
    {
        var inX = -fromOutward.X;
        var inY = -fromOutward.Y;
        var cross = inX * toOutward.Y - inY * toOutward.X;
        var dot = inX * toOutward.X + inY * toOutward.Y;
        var angle = MathF.Atan2(cross, dot) * 180 / MathF.PI;
        return Math.Abs(angle) <= 50 ? RoadMovement.Straight
            : Math.Abs(angle) >= 165 ? RoadMovement.Other
            : angle > 0 ? RoadMovement.Right : RoadMovement.Left;
    }

    // 2013 ReceivingLaneCounts: a leg receives at least as many lanes as the through (or left) lanes that
    // feed it; legs without any feeding lanes keep one symbolic receiving lane.
    internal static int[] ReceivingLaneCounts(IReadOnlyList<PointF> outward, IReadOnlyList<SignalTurn[]> lanes)
    {
        var receiving = Enumerable.Repeat(1, outward.Count).ToArray();
        for (var source = 0; source < outward.Count; source++)
        {
            var straight = lanes[source].Count(turns => turns.HasFlag(SignalTurn.Through));
            var left = lanes[source].Count(turns => turns.HasFlag(SignalTurn.Left));
            for (var destination = 0; destination < outward.Count; destination++)
            {
                if (destination == source) continue;
                var minimum = Movement(outward[source], outward[destination]) switch
                {
                    RoadMovement.Straight => straight,
                    RoadMovement.Left => left,
                    _ => 0,
                };
                receiving[destination] = Math.Max(receiving[destination], minimum);
            }
        }
        return receiving;
    }

    // The leg a right turn leaves by: the right-hand leg whose turn is closest to 90°.
    internal static int? RightTurnDestination(IReadOnlyList<PointF> outward, int source)
    {
        int? best = null;
        var bestScore = float.MaxValue;
        for (var destination = 0; destination < outward.Count; destination++)
        {
            if (destination == source || Movement(outward[source], outward[destination]) != RoadMovement.Right) continue;
            var inX = -outward[source].X;
            var inY = -outward[source].Y;
            var dot = inX * outward[destination].X + inY * outward[destination].Y;
            var score = Math.Abs(dot);
            if (score < bestScore) { bestScore = score; best = destination; }
        }
        return best;
    }
}
