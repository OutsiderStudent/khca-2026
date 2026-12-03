namespace Khcm.Edition2026;

// Estimated pedestrian green of an approach's own crosswalk when no surveyed pedestrian signal times are given (user
// decision 2026-12-01). 편람 2.5.2.2·표 8-10: a right turn on red enters while the approach's crosswalk shows 보행적색 (the
// red interval splits into 선행·후행 적색 around its 보행녹색), and a U-turn on red enters during that 보행녹색.
// Duration: 보행진입시간 7초 + 횡단보도 길이 / 보행속도 (경찰청 교통신호기 설치·운영·관리 업무편람: 1.0 m/s, 보행약자
// 0.8, 보호구역 0.7). Start: the crosswalk across this approach's leg is walked with the crossing through movements, so
// its green starts with the first phase after this approach's through green in which a crossing approach's through runs.
public static class SignalCrosswalk
{
    public const double EntryTime = 7;
    public const double DefaultWalkingSpeed = 1.0;

    public static double Duration(double crosswalkMetres, double? walkingSpeed) =>
        EntryTime + crosswalkMetres / (walkingSpeed is > 0 ? walkingSpeed.Value : DefaultWalkingSpeed);

    // (start, duration) in seconds from the start of phase 1, or null without a crosswalk or a red interval.
    // crossing: whether a phase lets a crossing movement through (a 3·4-leg crossing approach, a 5·6-leg other leg).
    public static (double Start, double Duration)? EstimatedGreen(IReadOnlyList<SignalStage> stages, SignalDirection direction,
        double crosswalkMetres, double? walkingSpeed, Func<SignalStage, bool>? crossing = null, bool useFirstRedFallback = true,
        Func<SignalStage, SignalDirection, bool>? yieldingLeft = null)
    {
        if (crosswalkMetres <= 0 || stages.Count == 0) return null;
        var cardinal = crossing is null;
        bool Fallback(SignalStage stage) => !cardinal || CardinalCrossingClear(stage, direction, yieldingLeft);
        crossing ??= stage => CardinalCrossingFits(stage, direction, yieldingLeft);
        bool Moving(SignalStage stage) => stage.For(direction).HasFlag(SignalTurn.Through);
        var count = stages.Count;
        var lastGreen = Enumerable.Range(0, count).LastOrDefault(i => Moving(stages[i]), -1);
        if (lastGreen < 0) return null;
        // From the phase after the through green, cyclically, while the approach stays red.
        int? chosen = null, firstRed = null;
        for (var step = 1; step <= count; step++)
        {
            var i = (lastGreen + step) % count;
            if (Moving(stages[i])) continue;
            if (Fallback(stages[i])) firstRed ??= i;
            if (crossing(stages[i])) { chosen = i; break; }
        }
        if ((chosen ?? (useFirstRedFallback ? firstRed : null)) is not int index) return null;
        var start = stages.Take(index).Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
        var available = Available(stages, index, chosen is not null ? crossing : Fallback, Moving);
        if (available <= 0) return null;
        var duration = Math.Min(Math.Ceiling(Duration(crosswalkMetres, walkingSpeed)), available);
        return (start, duration);
    }

    // Pedestrians cross while the crossing through movements have green: the greens of the consecutive crossing phases
    // from the start (with the change intervals between them), never past this approach's own green.
    private static double Available(IReadOnlyList<SignalStage> stages, int index, Func<SignalStage, bool> crossing,
        Func<SignalStage, bool> moving)
    {
        var available = 0.0;
        for (var step = 0; step < stages.Count; step++)
        {
            var stage = stages[(index + step) % stages.Count];
            if (moving(stage) || !crossing(stage)) break;
            if (step > 0) available += stages[(index + step - 1) % stages.Count] is var before ? before.Yellow + before.AllRed : 0;
            available += stage.Green;
        }
        return available;
    }

    public sealed record Shortfall(SignalDirection Direction, double Required, double Available);

    // Crosswalks whose required pedestrian time (7초 + 길이/보행속도) the entered phases do not give (user decision
    // 2026-12-01: the analysis keeps the phases and reports the shortfall).
    public static IReadOnlyList<Shortfall> Shortfalls(SignalInput input)
    {
        var list = new List<Shortfall>();
        foreach (var approach in input.Approaches.Where(a => a.CrosswalkMetres > 0 && a.CrosswalkSignalized != false))
        {
            var direction = approach.Direction;
            var crossing = CrossingPredicate(input, direction);
            if (AvailableFor(input.Stages, direction, crossing) is not double available) continue;
            var required = Math.Ceiling(Duration(approach.CrosswalkMetres, input.PedestrianWalkingSpeed) - 1e-9);
            if (available + 1e-6 < required) list.Add(new(direction, required, available));
        }
        return list;
    }

    // The crossing green available to an approach's crosswalk, or null when the phases give it none.
    public static double? AvailableFor(IReadOnlyList<SignalStage> stages, SignalDirection direction, Func<SignalStage, bool>? crossing = null)
    {
        crossing ??= stage => CardinalCrossingFits(stage, direction);
        bool Moving(SignalStage stage) => stage.For(direction).HasFlag(SignalTurn.Through);
        var count = stages.Count;
        var lastGreen = Enumerable.Range(0, count).LastOrDefault(i => Moving(stages[i]), -1);
        if (lastGreen < 0) return null;
        for (var step = 1; step <= count; step++)
        {
            var i = (lastGreen + step) % count;
            if (Moving(stages[i])) continue;
            if (crossing(stages[i])) return Available(stages, i, crossing, Moving);
        }
        return null;
    }

    // Phase minimum greens that give every crosswalk its pedestrian time (for signal optimisation, user decision
    // 2026-12-01). Each crosswalk's requirement less the greens of the phases after its first crossing phase.
    public static double[] PedestrianMinimumGreens(SignalInput input)
    {
        var minimums = new double[input.Stages.Count];
        var stages = input.Stages;
        foreach (var approach in input.Approaches.Where(a => a.CrosswalkMetres > 0 && a.CrosswalkSignalized != false))
        {
            var direction = approach.Direction;
            var crossing = CrossingPredicate(input, direction);
            bool Moving(SignalStage stage) => stage.For(direction).HasFlag(SignalTurn.Through);
            var count = stages.Count;
            var lastGreen = Enumerable.Range(0, count).LastOrDefault(i => Moving(stages[i]), -1);
            if (lastGreen < 0) continue;
            var required = Math.Ceiling(Duration(approach.CrosswalkMetres, input.PedestrianWalkingSpeed) - 1e-9);
            for (var step = 1; step <= count; step++)
            {
                var i = (lastGreen + step) % count;
                if (Moving(stages[i])) continue;
                if (!crossing(stages[i])) continue;
                // Later consecutive crossing phases carry part of the walk.
                var later = Available(stages, i, crossing, Moving) - stages[i].Green;
                minimums[i] = Math.Max(minimums[i], required - later);
                break;
            }
        }
        return minimums;
    }

    public static Func<SignalStage, bool> CrossingPredicate(SignalInput input, SignalDirection direction)
    {
        if (input.FiveLegGeometry is not { } geometry)
        {
            bool YieldingLeft(SignalStage stage, SignalDirection origin)
            {
                var approach = input.Approaches.FirstOrDefault(item => item.Direction == origin);
                return approach?.PermissiveLeft == true ||
                    approach?.CombinedLeft == true && stage.For(origin).HasFlag(SignalTurn.Through);
            }
            return stage => CardinalCrossingFits(stage, direction, YieldingLeft);
        }
        if (!geometry.HasExplicitProtectedPlan)
            return stage => stage.Permissions.Any(permission => permission.Direction != direction && permission.Turns.HasFlag(SignalTurn.Through));
        var candidates = input.Stages.Where((stage, index) => geometry.CrossingFitsProtectedPhase(stage, index, direction))
            .ToHashSet(ReferenceEqualityComparer.Instance);
        return candidates.Contains;
    }

    private static bool CardinalCrossingFits(SignalStage stage, SignalDirection leg, Func<SignalStage, SignalDirection, bool>? yieldingLeft = null) =>
        CardinalCrossingClear(stage, leg, yieldingLeft) && stage.Permissions.Any(permission =>
            permission.Direction != leg && permission.Direction != SignalAnalysis.Clockwise(SignalAnalysis.Clockwise(leg)) &&
            permission.Turns.HasFlag(SignalTurn.Through));

    // The crosswalk spans its own entry and exit. A protected turn into that exit conflicts even when
    // there is a green for the perpendicular through movement. Conditional right turns do not set a stage permission.
    private static bool CardinalCrossingClear(SignalStage stage, SignalDirection leg, Func<SignalStage, SignalDirection, bool>? yieldingLeft)
    {
        var rightIntoLeg = SignalAnalysis.Clockwise(leg);
        var opposite = SignalAnalysis.Clockwise(rightIntoLeg);
        var leftIntoLeg = SignalAnalysis.Clockwise(opposite);
        return (stage.For(leg) & (SignalTurn.Through | SignalTurn.Left | SignalTurn.Right)) == SignalTurn.None &&
            !stage.For(opposite).HasFlag(SignalTurn.Through) &&
            !stage.For(rightIntoLeg).HasFlag(SignalTurn.Right) &&
            (!stage.For(leftIntoLeg).HasFlag(SignalTurn.Left) || yieldingLeft?.Invoke(stage, leftIntoLeg) == true);
    }
}
