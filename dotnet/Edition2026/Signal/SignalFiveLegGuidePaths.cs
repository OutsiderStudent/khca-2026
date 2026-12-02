using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public sealed record SignalGuideMovement(int From, int FromLane, int To, string Kind, int FromClock, int ToClock)
{
    [JsonIgnore]
    public string DirectionLabel => Kind switch
    {
        "L" => "좌회전", "T" => "직진", "R" => "우회전", "TL" => "직진(좌)", "TR" => "직진(우)", _ => Kind,
    };
}

public sealed record SignalGuidePoint(double X, double Y);

public sealed record SignalGuidePath(SignalGuideMovement Movement, int ToLane, IReadOnlyList<SignalGuidePoint> Bends)
{
    public static SignalGuidePoint Anchor(int clock, int lane, bool entry)
    {
        var angle = clock * Math.PI / 6;
        var x = Math.Sin(angle);
        var y = -Math.Cos(angle);
        var shift = (lane - .5) * .026 * (entry ? -1 : 1);
        return new(x - y * shift, y + x * shift);
    }

    public IEnumerable<SignalGuidePoint> Points()
    {
        yield return Anchor(Movement.FromClock, Movement.FromLane, entry: true);
        foreach (var bend in Bends) yield return bend;
        yield return Anchor(Movement.ToClock, ToLane, entry: false);
    }

    internal bool IsValid() => ToLane is >= 1 and <= 8 && Bends is not null && Bends.Count <= 24 &&
        Bends.All(point => point is not null && double.IsFinite(point.X) && double.IsFinite(point.Y) &&
            point.X * point.X + point.Y * point.Y < 1);
}

public sealed partial record SignalFiveLegGeometry
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SignalGuidePath>? GuidePaths { get; init; }

    // These are the same destinations used by the 5·6-leg analysis, before assigning entrance lanes.
    public IReadOnlyList<SignalGuideMovement> GuideDestinations(int from, int lane)
    {
        if (Legs.FirstOrDefault(leg => leg.Id == from && leg.HasEntry) is not { } origin) return [];
        var exits = Exits(origin);
        (string Kind, int? To)[] directions = [("L", exits.Left), ("TL", exits.ThroughLeft),
            ("T", exits.Through), ("TR", exits.ThroughRight), ("R", exits.Right)];
        return directions.Join(Legs.Where(leg => leg.HasExit), direction => direction.To, leg => (int?)leg.Id,
            (direction, leg) => new SignalGuideMovement(from, lane, leg.Id, direction.Kind, origin.Clock, leg.Clock)).ToArray();
    }

    public IReadOnlyList<SignalGuideMovement> GuideMovements(SignalInput input)
    {
        var results = new List<SignalGuideMovement>();
        foreach (var origin in Legs.Where(leg => leg.HasEntry))
        {
            var approach = input.Approaches.Single(item => item.Direction == origin.Direction);
            var exits = Exits(origin);
            var routes = ThroughLaneSets(approach, Branches.Where(mark => mark.From == origin.Id))
                .ToDictionary(lane => lane.Number, lane => lane.Routes);
            for (var i = 0; i < approach.Lanes.Count; i++)
            {
                var lane = approach.Lanes[i];
                var through = routes.GetValueOrDefault(i + 1, SignalThroughRoutes.Main);
                if (lane.Turns.HasFlag(SignalTurn.Left)) Add("L", exits.Left);
                if (lane.Turns.HasFlag(SignalTurn.Right)) Add("R", exits.Right);
                if (!lane.Turns.HasFlag(SignalTurn.Through)) continue;
                if (through.HasFlag(SignalThroughRoutes.Main)) Add("T", exits.Through);
                if (through.HasFlag(SignalThroughRoutes.Left)) Add("TL", exits.ThroughLeft);
                if (through.HasFlag(SignalThroughRoutes.Right)) Add("TR", exits.ThroughRight);

                void Add(string kind, int? destination)
                {
                    if (Legs.FirstOrDefault(leg => leg.Id == destination && leg.HasExit) is { } exit)
                        results.Add(new(origin.Id, i + 1, exit.Id, kind, origin.Clock, exit.Clock));
                }
            }
        }
        return results;
    }

    private void ValidateGuidePaths(SignalInput input)
    {
        if (GuidePaths is not { Count: > 0 } paths) return;
        var choices = GuideMovements(input).ToHashSet();
        var connections = new HashSet<(SignalGuideMovement, int)>();
        foreach (var path in paths)
        {
            if (path is null || !choices.Contains(path.Movement) || !path.IsValid() ||
                !connections.Add((path.Movement, path.ToLane)))
                throw new InvalidDataException("차로 유도선이 현재 방위·노면표시와 맞는지 확인하고 같은 차로 연결은 한 번만 지정하세요.");
        }
    }

    private static bool GuidePathsIntersect(SignalGuidePath first, SignalGuidePath second)
    {
        if (first.Movement.To == second.Movement.To && first.ToLane == second.ToLane) return true;
        var a = first.Points().ToArray();
        var b = second.Points().ToArray();
        for (var i = 1; i < a.Length; i++)
            for (var j = 1; j < b.Length; j++)
                if (Intersect(a[i - 1], a[i], b[j - 1], b[j])) return true;
        return false;

        static bool Intersect(SignalGuidePoint a, SignalGuidePoint b, SignalGuidePoint c, SignalGuidePoint d)
        {
            const double epsilon = 1e-9;
            if (Math.Max(a.X, b.X) < Math.Min(c.X, d.X) - epsilon ||
                Math.Max(c.X, d.X) < Math.Min(a.X, b.X) - epsilon ||
                Math.Max(a.Y, b.Y) < Math.Min(c.Y, d.Y) - epsilon ||
                Math.Max(c.Y, d.Y) < Math.Min(a.Y, b.Y) - epsilon) return false;
            var x = Side(a, b, c);
            var y = Side(a, b, d);
            var z = Side(c, d, a);
            var w = Side(c, d, b);
            return !(x > epsilon && y > epsilon || x < -epsilon && y < -epsilon ||
                z > epsilon && w > epsilon || z < -epsilon && w < -epsilon);
        }

        static double Side(SignalGuidePoint a, SignalGuidePoint b, SignalGuidePoint c) =>
            (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
    }
}
