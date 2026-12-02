namespace Khcm.Edition2026;

public sealed partial record SignalFiveLegGeometry
{
    // Editing a six-leg plan keeps the IDs and timings of surviving main stages. Remove connections whose
    // destinations no longer match the handbook's route assignment for the reduced geometry.
    public static SignalInput RemoveSixthLeg(SignalInput input, SignalDirection direction)
    {
        if (input.FiveLegGeometry is not { Legs.Count: 6 } original ||
            original.Legs.SingleOrDefault(leg => leg.Direction == direction) is not { } removed)
            throw new ArgumentException("삭제할 6지 교차로 접근로를 확인하세요.", nameof(direction));

        var legs = original.Legs.Where(leg => leg.Id != removed.Id).ToArray();
        var availableRoutes = legs.ToDictionary(leg => leg.Id, leg =>
        {
            var old = original.Exits(leg);
            var current = Exits(legs, leg);
            return (current.ThroughLeft is not null && current.ThroughLeft == old.ThroughLeft ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
                   (current.ThroughRight is not null && current.ThroughRight == old.ThroughRight ? SignalThroughRoutes.Right : SignalThroughRoutes.None);
        });
        var branches = original.Branches.Where(mark => mark.From != removed.Id).Select(mark => mark with
        {
            Left = mark.Left && availableRoutes[mark.From].HasFlag(SignalThroughRoutes.Left),
            Right = mark.Right && availableRoutes[mark.From].HasFlag(SignalThroughRoutes.Right),
        }).Where(mark => mark.Left || mark.Right).ToArray();

        var phases = new List<SignalFilePhase>();
        var stages = new List<SignalStage>();
        var removedPeriods = new List<(double Start, double Length)>();
        double position = 0;
        foreach (var (phase, stage) in original.Phases.Zip(input.Stages))
        {
            var duration = stage.Green + stage.Yellow + stage.AllRed;
            var survivingPermissions = stage.Permissions.Where(permission => permission.Direction != direction).ToArray();
            var routes = availableRoutes.GetValueOrDefault(phase.From);
            var branchOnly = phase.BranchOnly & routes;
            if (phase.ExplicitProtected ? survivingPermissions.Length == 0 :
                phase.From == removed.Id || phase.BranchOnly != SignalThroughRoutes.None && branchOnly == SignalThroughRoutes.None)
            {
                removedPeriods.Add((position, duration));
            }
            else
            {
                var concurrent = Surviving(phase.ConcurrentBranch);
                var others = (phase.AdditionalConcurrentBranches ?? []).Select(Surviving).OfType<SignalBranchPhasePermission>().ToArray();
                var owner = phase.From;
                if (owner == removed.Id)
                    owner = legs.First(leg => concurrent?.From != leg.Id && others.All(branch => branch.From != leg.Id)).Id;
                phases.Add(phase with
                {
                    From = owner,
                    BranchOnly = branchOnly,
                    LeftBranch = phase.LeftBranch && routes.HasFlag(SignalThroughRoutes.Left),
                    RightBranch = phase.RightBranch && routes.HasFlag(SignalThroughRoutes.Right),
                    KhcsUnservedMainBranches = phase.KhcsUnservedMainBranches & routes,
                    KhcsFilteredBranchSummary = phase.KhcsFilteredBranchSummary & routes,
                    ConcurrentBranch = concurrent,
                    AdditionalConcurrentBranches = others.Length > 0 ? others : null,
                });
                stages.Add(stage with
                {
                    Permissions = survivingPermissions,
                    ThroughLeftWindow = routes.HasFlag(SignalThroughRoutes.Left) ? stage.ThroughLeftWindow : null,
                    ThroughRightWindow = routes.HasFlag(SignalThroughRoutes.Right) ? stage.ThroughRightWindow : null,
                    AdditionalThroughLeftWindows = routes.HasFlag(SignalThroughRoutes.Left) ? stage.AdditionalThroughLeftWindows : null,
                    AdditionalThroughRightWindows = routes.HasFlag(SignalThroughRoutes.Right) ? stage.AdditionalThroughRightWindows : null,
                    ConcurrentLeftWindows = concurrent?.Routes.HasFlag(SignalThroughRoutes.Left) == true ? stage.ConcurrentLeftWindows : null,
                    ConcurrentRightWindows = concurrent?.Routes.HasFlag(SignalThroughRoutes.Right) == true ? stage.ConcurrentRightWindows : null,
                });
            }
            position += duration;
        }

        var newCycle = stages.Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
        var approaches = input.Approaches.Where(approach => approach.Direction != direction).Select(approach =>
        {
            var leg = legs.Single(item => item.Direction == approach.Direction);
            var routes = availableRoutes[leg.Id];
            var demand = approach.BranchDemand;
            var laneInputs = approach.Lanes.Select((lane, index) =>
            {
                if (lane.BranchQueue is not { } queue) return lane;
                var mark = branches.FirstOrDefault(item => item.From == leg.Id && item.Lane == index + 1);
                if (mark is null) return lane with { BranchQueue = null, Queue = queue.Main };
                var remaining = new SignalBranchQueue(mark.Main ? queue.Main : 0, mark.Left ? queue.Left : 0, mark.Right ? queue.Right : 0);
                return lane with { BranchQueue = remaining, Queue = remaining.Main + remaining.Left + remaining.Right };
            }).ToArray();
            var timing = approach.RightTiming;
            if (timing is not null && newCycle > 0)
            {
                var start = timing.PedestrianGreenStart;
                var shift = removedPeriods.Sum(period => Math.Clamp(start - period.Start, 0, period.Length));
                timing = timing with { PedestrianGreenStart = (start - shift) % newCycle };
            }
            return approach with
            {
                Lanes = laneInputs,
                RightTiming = timing,
                BranchDemand = demand is not null && routes != SignalThroughRoutes.None
                    ? new(routes.HasFlag(SignalThroughRoutes.Left) ? demand.Left : new(),
                          routes.HasFlag(SignalThroughRoutes.Right) ? demand.Right : new())
                    : null,
            };
        }).ToArray();

        var byId = legs.ToDictionary(leg => leg.Id);
        var movements = original.Movements.Where(move =>
        {
            if (!byId.TryGetValue(move.From, out var origin) || !byId.ContainsKey(move.To)) return false;
            var exits = Exits(legs, origin);
            return move.Kind switch
            {
                "L" => move.To == exits.Left,
                "T" => move.To == exits.Through,
                "R" => move.To == exits.Right,
                "TL" => move.To == exits.ThroughLeft,
                "TR" => move.To == exits.ThroughRight,
                _ => true,
            };
        }).ToArray();
        var geometry = original with { Legs = legs, Movements = movements, Branches = branches, Phases = phases, GuidePaths = null };
        var reduced = input with { Approaches = approaches, Stages = stages, FiveLegGeometry = geometry };
        if (original.GuidePaths is not { Count: > 0 } paths) return reduced;
        var choices = geometry.GuideMovements(reduced).ToHashSet();
        var remainingPaths = paths.Where(path => choices.Contains(path.Movement)).ToArray();
        return reduced with { FiveLegGeometry = geometry with { GuidePaths = remainingPaths.Length > 0 ? remainingPaths : null } };

        SignalBranchPhasePermission? Surviving(SignalBranchPhasePermission? permission)
        {
            if (permission is null) return null;
            var routes = permission.Routes & availableRoutes.GetValueOrDefault(permission.From);
            return routes == SignalThroughRoutes.None ? null : permission with
            {
                Routes = routes,
                LeftWindows = routes.HasFlag(SignalThroughRoutes.Left) ? permission.LeftWindows : null,
                RightWindows = routes.HasFlag(SignalThroughRoutes.Right) ? permission.RightWindows : null,
            };
        }
    }
}
