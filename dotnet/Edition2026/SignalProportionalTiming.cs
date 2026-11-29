namespace Khcm.Edition2026;

public sealed record SignalPhaseAllocationInput(double CriticalFlowRatio, double MinimumGreen, double Yellow, double AllRed = 0);

public sealed record SignalPhaseAllocation(IReadOnlyList<int> Greens, bool Feasible);

public sealed record SignalKhcsFixedTimingComparison(SignalPhaseAllocation Allocation, SignalResult Original,
    IReadOnlyList<SignalPhaseAllocationInput> PhaseInputs, SignalInput? CandidateInput = null, SignalResult? Candidate = null,
    string? AnalysisError = null);

public sealed record SignalKhcsCycleCandidate(double Cycle, SignalKhcsFixedTimingComparison Timing, string? AnalysisError = null);

public sealed record SignalKhcsCycleSearch(double? FormulaCycle, SignalResult Original,
    IReadOnlyList<SignalKhcsCycleCandidate> Candidates, SignalKhcsCycleCandidate? Selected);

public sealed record SignalKhcsMinimumGreenOptions(bool UseCrossingDistance = false, double PedestrianStartup = 7,
    double WalkingSpeed = 1, double VehicleMinimum = 15, IReadOnlyDictionary<SignalDirection, double>? CrossingDistances = null,
    double OtherVehicleMinimum = 5);

public static partial class SignalAnalysis
{
    private const double KhcsTimingGreenLoss = .3;
    private const double KhcsTimingTolerance = 1e-6;

    public static IReadOnlyList<SignalPhaseAllocationInput> PrepareKhcsFixedCycle(SignalInput input,
        SignalKhcsMinimumGreenOptions? minimumGreenOptions = null) =>
        PrepareKhcsFixedCycle(input, CalculateKhcsBetaComparison(input), minimumGreenOptions);

    public static SignalKhcsFixedTimingComparison CompareKhcsFixedTiming(SignalInput input,
        bool prioritizeMinimumGreen = false, SignalKhcsMinimumGreenOptions? minimumGreenOptions = null,
        bool useRecordedBranches = false)
    {
        var comparisonInput = useRecordedBranches ? KhcsRecordedDemandInput(input) : input;
        var original = KhcsTimingResult(comparisonInput, useRecordedBranches);
        var phaseInputs = PrepareKhcsFixedCycle(comparisonInput, original, minimumGreenOptions, useRecordedBranches);
        var preview = new SignalKhcsFixedTimingComparison(
            AllocateKhcsFixedCycle(input.Cycle, phaseInputs, prioritizeMinimumGreen), original, phaseInputs);
        try { return EvaluateKhcsTimingCandidate(input, preview, useRecordedBranches); }
        catch (InvalidDataException error) { return preview with { AnalysisError = error.Message }; }
    }

    public static SignalKhcsCycleSearch CompareKhcsAutomaticTiming(SignalInput input, bool prioritizeMinimumGreen = false,
        double? maximumCycle = null, double cycleStep = 10, SignalKhcsMinimumGreenOptions? minimumGreenOptions = null,
        bool useRecordedBranches = false)
    {
        var cycleLimit = maximumCycle ?? (input.Approaches.Count >= 5 ? 180d : 150d);
        if (!double.IsFinite(cycleLimit) || cycleLimit <= 0 || cycleLimit > int.MaxValue ||
            !double.IsFinite(cycleStep) || cycleStep <= 0)
            throw new InvalidDataException("최대 주기와 주기 간격을 양수로 입력하세요.");
        cycleStep = Math.Max(1, cycleStep);

        var comparisonInput = useRecordedBranches ? KhcsRecordedDemandInput(input) : input;
        var original = KhcsTimingResult(comparisonInput, useRecordedBranches);
        var phases = PrepareKhcsFixedCycle(comparisonInput, original, minimumGreenOptions, useRecordedBranches);
        var flow = phases.Sum(phase => phase.CriticalFlowRatio);
        var lost = phases.Sum(phase => phase.Yellow + phase.AllRed + KhcsTimingGreenLoss);
        double? formula = flow < 1 - KhcsTimingTolerance ? (1.5 * lost + 5) / (1 - flow) : null;
        if (flow <= KhcsTimingTolerance) return new(formula, original, [], null);

        var trials = new List<SignalKhcsCycleCandidate>();
        if (formula is not double estimated || estimated > cycleLimit)
        {
            AddTrial(cycleLimit);
        }
        else
        {
            var lower = Math.Floor(estimated / cycleStep + KhcsTimingTolerance) * cycleStep;
            var upper = Math.Ceiling(estimated / cycleStep - KhcsTimingTolerance) * cycleStep;
            AddTrial(lower);
            if (upper > lower + KhcsTimingTolerance && upper <= cycleLimit + KhcsTimingTolerance) AddTrial(upper);
        }
        for (var extension = 0; extension < 40 && !trials.Any(trial => trial.Timing.Allocation.Feasible); extension++)
        {
            var next = trials[^1].Cycle + cycleStep;
            if (next > cycleLimit + KhcsTimingTolerance) break;
            AddTrial(next);
        }

        for (var index = 0; index < trials.Count; index++)
        {
            var trial = trials[index];
            try { trials[index] = trial with { Timing = EvaluateKhcsTimingCandidate(input, trial.Timing, useRecordedBranches) }; }
            catch (InvalidDataException error) { trials[index] = trial with { AnalysisError = error.Message }; }
        }
        var selected = trials.Where(trial => trial.Timing.Candidate?.Delay is not null)
            .OrderBy(trial => trial.Timing.Candidate!.Delay).FirstOrDefault();
        return new(formula, original, trials, selected);

        void AddTrial(double cycle)
        {
            var allocation = cycle > 0 ? AllocateKhcsFixedCycle(cycle, phases, prioritizeMinimumGreen) :
                new SignalPhaseAllocation(new int[phases.Count], false);
            trials.Add(new(cycle, new(allocation, original, phases)));
        }

    }

    private static SignalResult KhcsTimingResult(SignalInput input, bool useRecordedBranches) =>
        useRecordedBranches ? CalculateKhcsRecordedBranchComparison(input, timingDisplay: true) :
            CalculateKhcsBetaComparison(input, timingDisplay: true);

    private static SignalKhcsFixedTimingComparison EvaluateKhcsTimingCandidate(SignalInput input,
        SignalKhcsFixedTimingComparison comparison, bool useRecordedBranches = false)
    {
        if (!comparison.Allocation.Feasible) return comparison;
        var crosswalks = SignalFiles.RetimeCrosswalks(input, comparison.Allocation.Greens);
        var candidateInput = input with
        {
            Stages = input.Stages.Select((stage, index) => RetimeStage(stage, comparison.Allocation.Greens[index],
                input.FiveLegGeometry is { } geometry
                    ? geometry.TerminalBranchChanges(geometry.Phases[index], stage) : SignalThroughRoutes.None)).ToArray(),
            Approaches = input.Approaches.Select(approach =>
            {
                var crossing = crosswalks.GetValueOrDefault(approach.Direction);
                return approach with
                {
                    RightTiming = approach.RightTiming is not null ? crossing ?? approach.RightTiming : null,
                    UTurnTiming = approach.UTurnTiming is { } uTurn && crossing is not null ? uTurn with
                    {
                        PedestrianGreenStart = crossing.PedestrianGreenStart,
                        PedestrianGreenDuration = crossing.PedestrianGreenDuration,
                    } : approach.UTurnTiming,
                    // The beta timing candidate retains the approach-level right-arrow duration.
                    KhcsRightSignalGreen = approach.DedicatedRightSignal
                        ? approach.KhcsRightSignalGreen ?? DisplayedGreen(input, approach.Direction, SignalTurn.Right)
                        : approach.KhcsRightSignalGreen,
                };
            }).ToArray(),
        };
        if (input.FiveLegGeometry is { } geometry)
        {
            candidateInput = candidateInput with
            {
                FiveLegGeometry = geometry with
                {
                    Phases = geometry.Phases.Select((phase, index) =>
                        RetimeBranchPermissions(geometry, phase, input.Stages[index], candidateInput.Stages[index])).ToArray(),
                },
            };
        }
        return comparison with { CandidateInput = candidateInput, Candidate = KhcsTimingResult(candidateInput, useRecordedBranches) };
    }

    private static SignalStage RetimeStage(SignalStage stage, int green, SignalThroughRoutes terminalChanges)
    {
        var left = RetimedWindows(stage.BranchWindows(true), !terminalChanges.HasFlag(SignalThroughRoutes.Left));
        var right = RetimedWindows(stage.BranchWindows(false), !terminalChanges.HasFlag(SignalThroughRoutes.Right));
        return stage with
        {
            Green = green,
            ThroughLeftWindow = left.FirstOrDefault(),
            ThroughRightWindow = right.FirstOrDefault(),
            AdditionalThroughLeftWindows = left.Length > 1 ? left[1..] : null,
            AdditionalThroughRightWindows = right.Length > 1 ? right[1..] : null,
            ConcurrentLeftWindows = RetimedConcurrent(stage.ConcurrentLeftWindows),
            ConcurrentRightWindows = RetimedConcurrent(stage.ConcurrentRightWindows),
        };

        SignalBranchWindow[] RetimedWindows(IEnumerable<SignalBranchWindow> windows, bool extendEnd = true) =>
            ResizeBranchWindows(windows, stage.Green, green, extendEnd);

        SignalBranchWindow[]? RetimedConcurrent(IReadOnlyList<SignalBranchWindow>? windows)
        {
            var updated = windows is null ? [] : RetimedWindows(windows);
            return updated.Length > 0 ? updated : null;
        }
    }

    private static SignalBranchWindow[] ResizeBranchWindows(IEnumerable<SignalBranchWindow> windows,
        double previousGreen, double green, bool extendEnd = true) => windows.Where(window => window.Start < green)
        .Select(window => new SignalBranchWindow(window.Start,
            (extendEnd && Math.Abs(window.Start + window.Green - previousGreen) < 1e-8
                ? green : Math.Min(green, window.Start + window.Green)) - window.Start)).ToArray();

    private static SignalFilePhase RetimeBranchPermissions(SignalFiveLegGeometry geometry, SignalFilePhase phase,
        SignalStage before, SignalStage after)
    {
        var lostLeft = before.ThroughLeftWindow is not null && after.ThroughLeftWindow is null;
        var lostRight = before.ThroughRightWindow is not null && after.ThroughRightWindow is null;
        var branchOnly = phase.BranchOnly;
        if (lostLeft) branchOnly &= ~SignalThroughRoutes.Left;
        if (lostRight) branchOnly &= ~SignalThroughRoutes.Right;
        if (phase.BranchOnly != SignalThroughRoutes.None && branchOnly == SignalThroughRoutes.None)
            throw new InvalidDataException($"{phase.Number}현시의 후보에서 직진 분기 녹색이 모두 사라집니다.");
        var unserved = phase.KhcsUnservedMainBranches;
        if (phase.IsMain && lostLeft && !geometry.HasBranchOnlyPhase(phase.From, SignalThroughRoutes.Left))
            unserved |= SignalThroughRoutes.Left;
        if (phase.IsMain && lostRight && !geometry.HasBranchOnlyPhase(phase.From, SignalThroughRoutes.Right))
            unserved |= SignalThroughRoutes.Right;

        var concurrent = phase.ConcurrentBranch;
        if (concurrent is not null)
        {
            var routes = concurrent.Routes;
            if (before.ConcurrentLeftWindows is not null && after.ConcurrentLeftWindows is null)
                routes &= ~SignalThroughRoutes.Left;
            if (before.ConcurrentRightWindows is not null && after.ConcurrentRightWindows is null)
                routes &= ~SignalThroughRoutes.Right;
            concurrent = routes == SignalThroughRoutes.None ? null : concurrent with { Routes = routes };
        }
        var additional = phase.AdditionalConcurrentBranches?.Select(branch =>
        {
            var left = branch.LeftWindows is null ? null : ResizeBranchWindows(branch.LeftWindows, before.Green, after.Green);
            var right = branch.RightWindows is null ? null : ResizeBranchWindows(branch.RightWindows, before.Green, after.Green);
            var routes = branch.Routes;
            if (left is { Length: 0 }) routes &= ~SignalThroughRoutes.Left;
            if (right is { Length: 0 }) routes &= ~SignalThroughRoutes.Right;
            return branch with { Routes = routes, LeftWindows = left is { Length: > 0 } ? left : null,
                RightWindows = right is { Length: > 0 } ? right : null };
        }).Where(branch => branch.Routes != SignalThroughRoutes.None).ToArray();
        return phase with { LeftBranch = phase.LeftBranch && !lostLeft || unserved.HasFlag(SignalThroughRoutes.Left),
            RightBranch = phase.RightBranch && !lostRight || unserved.HasFlag(SignalThroughRoutes.Right), KhcsUnservedMainBranches = unserved,
            BranchOnly = branchOnly, ConcurrentBranch = concurrent, AdditionalConcurrentBranches = additional is { Length: > 0 } ? additional : null };
    }

    private static IReadOnlyList<SignalPhaseAllocationInput> PrepareKhcsFixedCycle(SignalInput input,
        SignalResult result, SignalKhcsMinimumGreenOptions? minimumGreenOptions, bool useRecordedBranches = false)
    {
        var options = minimumGreenOptions ?? new();
        if (!double.IsFinite(options.VehicleMinimum) || options.VehicleMinimum < 0 ||
            !double.IsFinite(options.OtherVehicleMinimum) || options.OtherVehicleMinimum < 0 ||
            options.UseCrossingDistance && (!double.IsFinite(options.PedestrianStartup) || options.PedestrianStartup < 0 ||
                !double.IsFinite(options.WalkingSpeed) || options.WalkingSpeed <= 0 ||
                options.CrossingDistances?.Any(pair => !double.IsFinite(pair.Value) || pair.Value <= 0) == true))
            throw new InvalidDataException("최소녹색·보행 출발시간·보행속도와 횡단 길이를 확인하세요.");

        var ratios = KhcsPhaseFlowRatios(input, result, useRecordedBranches);
        var elapsed = 0d;
        var phases = new List<SignalPhaseAllocationInput>(input.Stages.Count);
        var crossings = input.Approaches.Select(SignalFiles.CrosswalkTiming).ToArray();
        foreach (var stage in input.Stages)
        {
            var start = elapsed;
            var end = start + stage.Green;
            var crossingRequirement = input.Approaches.Select((approach, index) =>
            {
                if (crossings[index] is not { } timing) return 0;
                var pedStart = timing.PedestrianGreenStart;
                var pedEnd = pedStart + timing.PedestrianGreenDuration;
                var overlap = Overlap(start, end, pedStart, pedEnd) +
                    Overlap(start, end, pedStart - result.Cycle, pedEnd - result.Cycle);
                if (overlap <= 1e-6 || !options.UseCrossingDistance) return overlap;
                var length = options.CrossingDistances?.TryGetValue(approach.Direction, out var measuredLength) == true
                    ? measuredLength : Math.Round(2 * approach.Lanes.Sum(lane => lane.Width), 1);
                return options.PedestrianStartup + length / Math.Max(options.WalkingSpeed, .1);
            }).Max();
            var servesThrough = stage.Permissions.Any(permission => permission.Turns.HasFlag(SignalTurn.Through));
            if (input.FiveLegGeometry is { } geometry)
            {
                var phase = geometry.Phases[phases.Count];
                var ownerRoutes = phase.BranchOnly;
                if (phase.IsMain)
                    ownerRoutes = SignalThroughRoutes.Main |
                        (phase.LeftBranch ? SignalThroughRoutes.Left : SignalThroughRoutes.None) |
                        (phase.RightBranch ? SignalThroughRoutes.Right : SignalThroughRoutes.None);
                servesThrough = UsesOpenExit(phase.From, ownerRoutes) ||
                    phase.ConcurrentBranches().Any(branch => UsesOpenExit(branch.From, branch.Routes));

                bool UsesOpenExit(int from, SignalThroughRoutes routes)
                {
                    var leg = geometry.Legs.Single(item => item.Id == from);
                    return leg.HasEntry && (routes & ~geometry.ClosedExitMovements(leg).Through) != SignalThroughRoutes.None;
                }
            }
            var vehicleMinimum = servesThrough ? options.VehicleMinimum : options.OtherVehicleMinimum;
            var minimum = crossingRequirement > 1e-6 ? Math.Ceiling(crossingRequirement - 1e-6) : vehicleMinimum;
            phases.Add(new(ratios[phases.Count], minimum, stage.Yellow, stage.AllRed));
            elapsed = end + stage.Yellow + stage.AllRed;
        }
        return phases;

        static double Overlap(double start, double end, double otherStart, double otherEnd) =>
            Math.Max(0, Math.Min(end, otherEnd) - Math.Max(start, otherStart));
    }

    private static double[] KhcsPhaseFlowRatios(SignalInput input, SignalResult result, bool useRecordedBranches)
    {
        var ratios = new double[input.Stages.Count];
        var overlapping = new List<(double Ratio, int[] Stages)>();
        foreach (var approach in result.Approaches)
        {
            var permissiveLeft = input.Approaches.Any(item => item.Direction == approach.Direction && item.PermissiveLeft);
            var recordedMain = useRecordedBranches && input.FiveLegGeometry is { } recordedGeometry
                ? result.ImportedMovementResults!.Single(row => row.Code == "THOG" &&
                    row.ApproachId == recordedGeometry.Legs.Single(leg => leg.Direction == approach.Direction).Id)
                : null;
            foreach (var turn in Movements)
            {
                // KHCS gives an allocation ratio to protected left turns only.
                if (turn == SignalTurn.Left && permissiveLeft) continue;
                var serving = Enumerable.Range(0, input.Stages.Count)
                    .Where(index => input.Stages[index].For(approach.Direction).HasFlag(turn)).ToArray();
                if (turn == SignalTurn.Left && approach.Groups.FirstOrDefault(row => row.Turns == UTurnLeft)
                    ?.SharedUTurn?.KhcsProtectedRatio is double protectedRatio)
                {
                    AddRatio(protectedRatio, serving);
                    continue;
                }
                var direction = approach.Directions?.FirstOrDefault(row => row.Turn == turn);
                var group = approach.Groups.FirstOrDefault(row => row.Turns == turn);
                var demand = direction?.Demand ?? group?.Demand ?? 0;
                var capacity = direction?.Capacity ?? group?.Capacity ?? 0;
                var green = direction is null && group is not null ? group.Green :
                    turn == SignalTurn.Left ? BetaLeftGreen(input, approach.Direction) : EffectiveGreen(input, approach.Direction, turn);
                if (direction is null && turn == SignalTurn.Through && approach.Groups
                    .FirstOrDefault(row => row.Turns == ThroughRight) is { RightTurn: { } rightTurn } sharedRight &&
                    rightTurn.Movements.FirstOrDefault(movement => movement.Turn == SignalTurn.Through) is { } sharedThrough)
                {
                    demand += sharedThrough.Demand;
                    capacity += sharedThrough.Capacity;
                    green = sharedThrough.EffectiveGreen;
                    if (group is null && sharedRight.Lanes.Length > 1 && approach.Groups.Any(row => row.SharedUTurn is not null))
                    {
                        demand += sharedRight.Demand - rightTurn.Movements.Sum(movement => movement.Demand);
                        capacity += sharedRight.Capacity - rightTurn.Capacity;
                    }
                }
                else if (direction is null && group is null && turn is SignalTurn.Left or SignalTurn.Through &&
                    approach.Groups.FirstOrDefault(row => row.Turns == (SignalTurn.Left | SignalTurn.Through)) is { } shared)
                {
                    // A common-green left/through lane has the same v/c for both movements.
                    demand = shared.Demand;
                    capacity = shared.Capacity;
                    green = shared.Green;
                }
                if (direction is null && group is null && turn == SignalTurn.Left &&
                    approach.Groups.FirstOrDefault(row => row.Turns == UTurnLeft) is { } sharedU)
                {
                    // The left movement uses the shared lane's v/c. U-turn flow has no separate optimization ratio.
                    demand = sharedU.Demand;
                    capacity = sharedU.Capacity;
                    green = BetaLeftGreen(input, approach.Direction);
                }
                if (turn == SignalTurn.Through && recordedMain is not null)
                {
                    demand = recordedMain.Demand;
                    capacity = recordedMain.Capacity;
                }
                if (demand <= 0 || capacity <= 0) continue;
                var ratio = demand / capacity * green / result.Cycle;
                AddRatio(ratio, serving);
            }
        }
        if (useRecordedBranches && input.FiveLegGeometry is { } geometry)
        {
            foreach (var (route, code) in SignalFiveLegGeometry.ThroughMovements.Skip(1))
                foreach (var movement in result.ImportedMovementResults!.Where(row => row.Code == code && row.Demand > 0 && row.Capacity > 0))
                {
                    var displayed = geometry.ExplicitBranchGreen(input, movement.ApproachId, route);
                    if (displayed == 0)
                        displayed = geometry.Phases.Zip(input.Stages).Single(pair => pair.First.From == movement.ApproachId &&
                            pair.First.IsMain).Second.Green;
                    var green = displayed - input.StartupLoss + input.Extension;
                    if (green <= 0) continue;
                    var serving = Enumerable.Range(0, geometry.Phases.Count).Where(index =>
                    {
                        var phase = geometry.Phases[index];
                        return SignalFiveLegGeometry.BranchOnlyPhaseIncludes(phase, movement.ApproachId, route) ||
                            phase.From == movement.ApproachId && phase.IsMain &&
                            (route == SignalThroughRoutes.Left ? phase.LeftBranch : phase.RightBranch);
                    }).ToArray();
                    AddRatio(movement.Demand / movement.Capacity * green / result.Cycle, serving);
                }
        }

        // Single-phase movements establish a baseline. Only the unmet part of a shared movement needs more green.
        foreach (var (ratio, serving) in overlapping.OrderByDescending(item => item.Ratio))
        {
            var assigned = serving.Sum(index => ratios[index]);
            var shortage = ratio - assigned;
            if (shortage <= 1e-6) continue;
            foreach (var index in serving)
                ratios[index] += shortage * (assigned > 1e-6 ? ratios[index] / assigned : 1d / serving.Length);
        }
        return ratios;

        void AddRatio(double ratio, int[] serving)
        {
            if (serving is [var only]) ratios[only] = Math.Max(ratios[only], ratio);
            else if (serving.Length > 1) overlapping.Add((ratio, serving));
        }
    }

    public static SignalPhaseAllocation AllocateKhcsFixedCycle(double cycle, IReadOnlyList<SignalPhaseAllocationInput> phases,
        bool prioritizeMinimumGreen = false)
    {
        const double tolerance = 1e-6;
        if (!double.IsFinite(cycle) || cycle <= 0 || cycle > int.MaxValue || phases.Count == 0 ||
            phases.Any(phase => !ValidValue(phase.CriticalFlowRatio) || !ValidValue(phase.MinimumGreen) ||
                !ValidValue(phase.Yellow) || !ValidValue(phase.AllRed)))
            throw new InvalidDataException("고정 주기와 현시별 교통량비·최소녹색·황색·전적색을 확인하세요.");

        var budget = cycle - phases.Sum(phase => phase.Yellow + phase.AllRed);
        if (budget <= 0) return new(new int[phases.Count], false);
        var greens = phases.Select(phase => phase.MinimumGreen).ToArray();
        var proportional = Enumerable.Range(0, phases.Count)
            .Where(index => phases[index].CriticalFlowRatio > tolerance).ToArray();
        var remaining = budget - greens.Sum() + proportional.Sum(index => greens[index]);
        while (proportional.Length > 0)
        {
            var totalRatio = proportional.Sum(index => phases[index].CriticalFlowRatio);
            var effectiveBudget = remaining - proportional.Length * KhcsTimingGreenLoss;
            foreach (var index in proportional)
                greens[index] = KhcsTimingGreenLoss + effectiveBudget * (phases[index].CriticalFlowRatio / totalRatio);
            if (!prioritizeMinimumGreen) break;

            var belowMinimum = proportional.Where(index => greens[index] < phases[index].MinimumGreen - tolerance).ToHashSet();
            if (belowMinimum.Count == 0) break;
            foreach (var index in belowMinimum)
            {
                greens[index] = phases[index].MinimumGreen;
                remaining -= greens[index];
            }
            proportional = proportional.Where(index => !belowMinimum.Contains(index)).ToArray();
        }

        var expectedTotal = (int)Math.Round(budget);
        int[] seconds;
        if (greens.Sum() > budget + .5)
        {
            seconds = greens.Select(green => (int)Math.Round(green)).ToArray();
        }
        else
        {
            seconds = greens.Select(green => (int)Math.Floor(green + tolerance)).ToArray();
            // Largest remainders receive the extra seconds, with ties in phase order.
            var order = Enumerable.Range(0, greens.Length)
                .OrderByDescending(index => greens[index] - seconds[index]).ToArray();
            var extra = Math.Max(0, (long)expectedTotal - seconds.Sum(second => (long)second));
            foreach (var (index, rank) in order.Select((index, rank) => (index, rank)))
                seconds[index] += (int)(extra / seconds.Length + (rank < extra % seconds.Length ? 1 : 0));
        }
        return new(seconds, seconds.Sum(second => (long)second) == expectedTotal &&
            seconds.Select((green, index) => green > 0 && green >= phases[index].MinimumGreen - tolerance).All(valid => valid));

        static bool ValidValue(double value) => double.IsFinite(value) && value is >= 0 and <= int.MaxValue;
    }
}
