namespace Khcm.Edition2026;

public sealed record SignalUTurnTiming(double PedestrianGreenStart, double PedestrianGreenDuration,
    bool IncludesProtectedLeft = true, double ZoneMetres = 0, double AuxiliaryMetres = 0);
public sealed record SignalUTurnMovement(string Name, double EffectiveGreen, double AnalysisCycle, double Capacity,
    double Demand, double UniformDelay, SignalTurn Turn = SignalTurn.UTurn)
{
    public double? ControlDelay { get; init; }
}
public sealed record SignalSharedUTurnResult(string LimitingFactor, double LeftStorage,
    SignalDirectionResult UTurn, SignalDirectionResult Left)
{
    internal double? KhcsProtectedRatio { get; init; }
}

public static partial class SignalAnalysis
{
    private sealed record UTurnWindow(string Name, double Green, double Cycle);

    private static UTurnWindow[] PedestrianUTurnWindows(SignalInput input, SignalApproach approach,
        bool allowKhcsCycleAdjustment = false, double? permissiveGreen = null)
    {
        var timing = approach.UTurnTiming!;
        var cycle = input.Cycle;
        var start = timing.PedestrianGreenStart;
        var duration = timing.PedestrianGreenDuration;
        var pedestrianGreen = duration - input.StartupLoss + input.Extension;
        InvalidDataException Error(string message) => new($"{DirectionName(approach.Direction)} 보행녹색 유턴 · {message}");
        if (!double.IsFinite(start) || start < 0 || start >= cycle || !double.IsFinite(duration) || duration <= 0 ||
            duration >= cycle || pedestrianGreen <= 0 || pedestrianGreen > cycle)
            throw Error("보행녹색 시작은 주기 안의 초, 지속시간과 유효녹색은 0보다 큰 값으로 입력하세요.");

        var elapsed = 0d;
        var leftEnd = 0d;
        var leftStages = 0;
        foreach (var stage in input.Stages)
        {
            var turns = stage.For(approach.Direction);
            var end = elapsed + stage.Green;
            if (turns.HasFlag(SignalTurn.Left) && (!approach.CombinedLeft || !turns.HasFlag(SignalTurn.Through)))
            {
                leftEnd = end;
                leftStages++;
            }
            var next = end + stage.Yellow + stage.AllRed;
            bool Overlaps(double stop) =>
                start < stop - 1e-8 && start + duration > elapsed + 1e-8 ||
                start - cycle < stop - 1e-8 && start + duration - cycle > elapsed + 1e-8;
            if ((turns & Lanes) != 0 && Overlaps(next))
                throw Error("보행녹색은 같은 접근로 차량 녹색과 황색·전적색이 끝난 적색 구간에 배치하세요.");
            var exit = Opposite(approach.Direction);
            if (Overlaps(end + stage.Yellow) && stage.Permissions.Any(p => p.Direction != approach.Direction &&
                (p.Direction == exit && p.Turns.HasFlag(SignalTurn.Through) ||
                 p.Direction == Clockwise(exit) && p.Turns.HasFlag(SignalTurn.Left) ||
                 Clockwise(p.Direction) == exit && p.Turns.HasFlag(SignalTurn.Right))))
                throw Error("보행녹색 유턴과 같은 진출 방향을 쓰는 차량 현시가 겹칩니다.");
            elapsed = next;
        }

        const string pedestrian = "보행녹색 유턴";
        if (!timing.IncludesProtectedLeft) return [new(pedestrian, pedestrianGreen, cycle)];
        if (leftStages == 0 || leftStages > 1 && !(allowKhcsCycleAdjustment && AdjacentUTurnAndThrough(approach)))
            throw Error("보행녹색과 함께 유턴하려면 좌회전 허용 녹색을 한 현시에 지정하세요.");

        // Table 8C-1: each movement's analysis cycle runs from the preceding green's end to its own green's end.
        var pedestrianCycle = (start + duration - leftEnd + cycle) % cycle;
        var leftCycle = cycle - pedestrianCycle;
        var leftGreen = permissiveGreen ?? (approach.CombinedLeft ? CombinedTiming(input, approach, compareKhcsBeta: true).ProtectedGreen :
            EffectiveGreen(input, approach.Direction, SignalTurn.Left));
        if (permissiveGreen == 0) return [new(pedestrian, pedestrianGreen, cycle)];
        if (leftGreen <= 0 || !allowKhcsCycleAdjustment && (pedestrianCycle < pedestrianGreen || leftCycle < leftGreen))
            throw Error("두 유턴 녹색과 출발손실·진행연장시간을 확인하세요.");
        return [new(pedestrian, pedestrianGreen, pedestrianCycle),
            new(permissiveGreen.HasValue ? "비보호 유턴" : "보호 좌회전 녹색 유턴", leftGreen, leftCycle)];
    }

    private static double UTurnUniform(double period, double green, double ratio) => period <= green ? 0 :
        .5 * period * Math.Pow(1 - green / period, 2) / (1 - Math.Min(1, ratio) * green / period);

    private static CapacityRow PedestrianUTurnCapacity(SignalInput input, SignalApproach approach, int lane, double queue,
        double saturation, bool betaPedestrianOnly = false, SignalPermissiveLeftResult? permitted = null,
        UTurnWindow[]? alternateWindows = null)
    {
        var windows = alternateWindows ?? PedestrianUTurnWindows(input, approach, permissiveGreen: permitted?.EffectiveGreen);
        var cycle = input.Cycle;
        var demand = approach.UTurn.Equivalent(approach.Phf);
        var firstSupply = windows[0].Green * saturation / cycle;
        if (windows.Length == 1)
        {
            var window = windows[0];
            var delay = betaPedestrianOnly ? 0 : UTurnUniform(cycle, window.Green, demand / firstSupply);
            SignalUTurnMovement pedestrian = new(window.Name, window.Green, cycle, firstSupply, demand, delay);
            return new(SignalTurn.UTurn, [lane], approach.UTurn.Total, demand, window.Green, saturation, firstSupply, betaPedestrianOnly ? 0 : queue,
                Uniform: delay, UTurnMovements: permitted is null ? [pedestrian] : [pedestrian, new("비보호 유턴", 0, cycle, 0, 0, 0)]);
        }

        // Section 2.7.2 and Tables 8C-3 to 8C-6 analyze the lower capacity per second first.
        var secondSupply = permitted?.Capacity ?? windows[1].Green * saturation / cycle;
        var firstIndex = firstSupply / windows[0].Cycle <= secondSupply / windows[1].Cycle ? 0 : 1;
        var first = windows[firstIndex];
        var second = windows[1 - firstIndex];
        var firstCapacity = firstIndex == 0 ? firstSupply : secondSupply;
        var secondCapacity = firstIndex == 0 ? secondSupply : firstSupply;
        var firstArrivals = demand * first.Cycle / cycle;
        var firstDemand = Math.Min(firstArrivals, firstCapacity);
        var secondDemand = demand - firstDemand;
        var overflow = firstArrivals > firstCapacity;
        var secondCycle = overflow ? cycle * secondDemand / demand : second.Cycle;
        var firstUniform = overflow ? (first.Cycle - first.Green + first.Cycle - cycle * firstDemand / demand) / 2 :
            UTurnUniform(first.Cycle, first.Green, firstDemand / firstCapacity);
        var secondUniform = UTurnUniform(secondCycle, second.Green, secondDemand / secondCapacity);
        double Weighted(double a, double b) => demand > 0 ? (firstDemand * a + secondDemand * b) / demand : 0;
        var fullQueueUniform = Weighted(overflow ? firstUniform : (first.Cycle - first.Green) / 2,
            Math.Max(0, secondCycle - second.Green) / 2);
        var results = new SignalUTurnMovement[2];
        results[firstIndex] = new(first.Name, first.Green, first.Cycle, firstCapacity, firstDemand, firstUniform);
        results[1 - firstIndex] = new(second.Name, second.Green, secondCycle, secondCapacity, secondDemand, secondUniform);
        var green = first.Green + second.Green;
        var capacity = firstCapacity + secondCapacity;
        return new(SignalTurn.UTurn, [lane], approach.UTurn.Total, demand, green, capacity * cycle / green, capacity, queue,
            Uniform: Weighted(firstUniform, secondUniform), UniformAtSaturation: fullQueueUniform, UTurnMovements: results);
    }

    private static CapacityRow BetaCombinedPedestrianUTurn(SignalInput input, SignalApproach approach, SignalLane lane,
        int laneIndex, SignalPermissiveLeftResult permitted)
    {
        var cycle = input.Cycle;
        var timing = approach.UTurnTiming!;
        var duration = timing.PedestrianGreenDuration;
        var (_, permissiveStages) = CombinedStages(input, approach);
        var first = permissiveStages[0];
        var last = permissiveStages[^1];
        var throughEnd = input.Stages.Take(last).Sum(stage => stage.Green + stage.Yellow + stage.AllRed)
            + input.Stages[last].Green + input.Stages[last].Yellow;
        var red = Math.Max(0, cycle - DisplayedGreen(input, approach.Direction, SignalTurn.Through) - input.Stages[last].Yellow - duration);
        var before = Math.Min(red, (timing.PedestrianGreenStart - throughEnd + cycle) % cycle);
        var yellow = input.Stages[first].Yellow;
        var (protectedGreen, _, permissiveCycle, _) = CombinedTiming(input, approach, compareKhcsBeta: true);
        var pedestrianGreen = duration - input.StartupLoss + input.Extension;
        var protectedDisplay = protectedGreen + input.StartupLoss - input.Extension;
        var saturation = BaseSaturation(lane.Width, approach.Grade) / 1.5;
        var demand = approach.UTurn.Equivalent(approach.Phf);
        var queue = demand > 0 ? lane.Queue : 0;
        var permittedUniform = UTurnUniform(permissiveCycle, permitted.EffectiveGreen, 0);
        SignalUTurnMovement permissive = new("비보호 유턴", permitted.EffectiveGreen, permissiveCycle, permitted.Capacity, 0, permittedUniform);

        // The beta calculates the lane-group delay terms before applying Appendix C to the protected and pedestrian movements.
        // Those movements use the beta's concurrent timing branch because the permitted phase contains left and through.
        var windows = new UTurnWindow[]
        {
            new("보행녹색 유턴", pedestrianGreen, Math.Max(pedestrianGreen, yellow + before + duration)),
            new("보호 좌회전 녹색 유턴", protectedGreen, Math.Max(protectedGreen, red - before + protectedDisplay)),
        };
        var appendix = PedestrianUTurnCapacity(input, approach, laneIndex, queue, saturation, alternateWindows: windows);
        var capacity = saturation * protectedGreen / cycle + permitted.Capacity;
        if (demand == 0)
        {
            SignalUTurnMovement walk = new(windows[0].Name, pedestrianGreen, cycle, saturation * pedestrianGreen / cycle, 0, 0)
                { ControlDelay = 2 };
            var uniform = UTurnUniform(cycle, protectedGreen, 0);
            SignalUTurnMovement protection = new(windows[1].Name, protectedGreen, cycle,
                saturation * protectedGreen / cycle, 0, uniform) { ControlDelay = uniform };
            return new(SignalTurn.UTurn, [laneIndex], approach.UTurn.Total, demand, protectedGreen, saturation, capacity, 0,
                Uniform: uniform, UTurnMovements: [protection, walk, permissive]);
        }
        capacity += Math.Max(0, cycle - 2 * duration) * saturation / cycle;
        var appendixQueue = InitialQueueTerms(demand, appendix.Capacity, queue);
        var delay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, appendix.Uniform!.Value,
            1800 * Period * Math.Max(0, appendixQueue.Saturation - 1), 1, appendix.UniformAtSaturation);
        var movements = appendix.UTurnMovements!;
        return new(SignalTurn.UTurn, [laneIndex], approach.UTurn.Total, demand, protectedGreen, saturation, capacity, queue,
            Uniform: permittedUniform, UTurnMovements:
            [movements[1] with { ControlDelay = delay }, movements[0] with { ControlDelay = delay }, permissive]);
    }

    private sealed record SharedUTurnCapacity(string LimitingFactor, double LeftStorage, double LeftSaturation,
        double DemandForDelay, double? BetaProgressionUniformDelay, double? BetaProgressionFactor = null,
        bool BetaNoBlockInSharedLane = false,
        (double ProtectedDemand, double ProtectedCapacity)? BetaSeparateUTurnGroup = null,
        double BetaUnassignedUTurnCapacity = 0);
    private const string AuxiliaryUTurn = "부가차로 보호녹색 유턴";

    private static double SharedUTurnLeftFraction(SignalInput input, SignalApproach approach)
    {
        var left = approach.Left.Equivalent(approach.Phf);
        if (left == 0) return 0;
        var uTurn = approach.UTurn.Equivalent(approach.Phf);
        var sharedFlow = BaseSaturation(approach.Lanes[0].Width, approach.Grade);
        var sharedLeftEquivalent = LeftEquivalent(approach, 1);
        var exclusiveLeftFlow = AdjacentExclusiveLeftSaturation(approach);
        var blockingThreshold = approach.UTurnTiming is { } timing
            ? (SharedUTurnStorage(timing) + 1) * 3600 / input.Cycle : 0;

        // Equations 8-26 to 8-29 balance the protected movements. Equation 8-34
        // estimates green U-turn demand here. Appendix C uses the allocated left flow to find actual demand.
        double LoadDifference(double assignedLeft)
        {
            var greenUTurn = approach.UTurnTiming is null ? uTurn : assignedLeft > blockingThreshold
                ? uTurn * (1 - blockingThreshold / assignedLeft) : 0;
            return (sharedLeftEquivalent * assignedLeft + 1.5 * greenUTurn) / sharedFlow -
                (left - assignedLeft) / exclusiveLeftFlow;
        }

        if (LoadDifference(0) >= 0) return 0;
        var lower = 0d;
        var upper = left;
        for (var step = 0; step < 53; step++)
        {
            var middle = (lower + upper) / 2;
            if (LoadDifference(middle) > 0) upper = middle;
            else lower = middle;
        }
        return (lower + upper) / (2 * left);
    }

    private static double SharedUTurnStorage(SignalUTurnTiming timing) => Math.Max(timing.AuxiliaryMetres, timing.ZoneMetres - 7) / 7;

    private static double AdjacentExclusiveLeftSaturation(SignalApproach approach) => approach.Lanes.Select((lane, index) =>
        lane.Turns == SignalTurn.Left ? BaseSaturation(lane.Width, approach.Grade) / LeftEquivalent(approach, index + 1) : 0).Sum();

    private static SignalLaneDemand[] BetaAdjacentSharedUTurnLaneAllocation(SignalApproach approach, double sharedLeft,
        bool uTurnOnlyWithAuxiliary, IReadOnlyList<SignalLaneDemand>? throughRightAllocation, double rightDemand)
    {
        var remainingLeft = approach.Left.Equivalent(approach.Phf) - sharedLeft;
        var exclusiveLeftFlow = AdjacentExclusiveLeftSaturation(approach);
        var throughFlow = approach.Lanes.Where(lane => lane.Turns == SignalTurn.Through)
            .Sum(lane => BaseSaturation(lane.Width, approach.Grade));
        var through = approach.Through.Equivalent(approach.Phf);
        return approach.Lanes.Select((lane, index) =>
        {
            if (!lane.Turns.HasFlag(SignalTurn.Left) &&
                throughRightAllocation?.FirstOrDefault(result => result.Lane == index + 1) is { } allocated)
                return allocated;
            var saturation = BaseSaturation(lane.Width, approach.Grade);
            var left = lane.Turns switch
            {
                UTurnLeft => sharedLeft,
                SignalTurn.Left => remainingLeft * (saturation / LeftEquivalent(approach, index + 1)) / exclusiveLeftFlow,
                _ => 0,
            };
            var use = lane.Turns != UTurnLeft ? lane.Turns : uTurnOnlyWithAuxiliary ||
                sharedLeft <= 0 && !approach.UTurn.IsEmpty() && approach.UTurnTiming is not { AuxiliaryMetres: > 0 } ? SignalTurn.UTurn :
                approach.UTurn.IsEmpty() && !approach.Left.IsEmpty() ? SignalTurn.Left : UTurnLeft;
            return new SignalLaneDemand(index + 1, use, lane.Turns == SignalTurn.Through ? through * saturation / throughFlow : 0,
                lane.Turns == SignalTurn.Right ? rightDemand : 0, null, Left: left);
        }).ToArray();
    }

    private static bool SupportsBetaAdjacentSharedUTurn(SignalApproach approach) =>
        approach.UTurnTiming is null or { IncludesProtectedLeft: true } &&
        approach.Lanes.Any(lane => lane.Turns == SignalTurn.Through) &&
        (approach.Lanes.All(lane => lane.Turns is UTurnLeft or SignalTurn.Left or SignalTurn.Through) ||
            (approach.Lanes[^1].Turns == ThroughRight && (approach.RightTiming is not null || approach.ProhibitRightOnRed) ||
                approach.Lanes[^1].Turns == SignalTurn.Right && (approach.DedicatedRightSignal ||
                    approach.Lanes.Count(lane => lane.Turns == SignalTurn.Right) > 1)) &&
            approach.Lanes[0].Turns == UTurnLeft &&
            approach.Lanes[1].Turns == SignalTurn.Left && approach.Lanes.Skip(1)
                .SkipWhile(lane => lane.Turns == SignalTurn.Left)
                .TakeWhile(lane => !lane.Turns.HasFlag(SignalTurn.Right)).All(lane => lane.Turns == SignalTurn.Through));

    private static bool AdjacentUTurnAndThrough(SignalApproach approach) =>
        approach.Lanes.Count == 3 && approach.Lanes[0].Turns == UTurnLeft &&
        approach.Lanes[1].Turns == All && approach.Lanes[2].Turns == SignalTurn.Through;

    private static (double InnerLeft, double OuterThrough) BalanceAdjacentUTurnAndThrough(double left, double through,
        double protectedUTurn, double[] supply, double innerEquivalent, double centralEquivalent)
    {
        // Equation 8-32 matches the equivalent workload of lanes sharing a movement.
        var commonLoad = (through + centralEquivalent * (left + 1.5 * protectedUTurn / innerEquivalent)) /
            (supply[1] + supply[2] + centralEquivalent * supply[0] / innerEquivalent);
        return ((commonLoad * supply[0] - 1.5 * protectedUTurn) / innerEquivalent, supply[2] * commonLoad);
    }

    private static double SignalGroupIncremental(double flow, double capacity, int lanes, double variation)
    {
        var saturation = flow / capacity;
        var difference = saturation - 1;
        return 900 * Period * (difference + Math.Sqrt(difference * difference +
            4 * variation * saturation * lanes / (capacity * Period)));
    }

    private static SignalApproachResult EvaluateManualAdjacentUTurnAndThrough(SignalInput input, SignalApproach approach)
    {
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var uTurn = approach.UTurn.Equivalent(approach.Phf);
        if (approach.UTurnTiming is not { IncludesProtectedLeft: true } timing ||
            input.Stages.Count(stage => stage.For(approach.Direction).HasFlag(All)) != 1)
            throw new InvalidDataException("유·좌 및 좌·직 인접 공용차로의 편람 분석에는 한 번의 좌·직 동시현시 및 보행녹색이 필요합니다.");

        var cycle = input.Cycle;
        var green = EffectiveGreen(input, approach.Direction, All);
        var supply = approach.Lanes.Select(lane => BaseSaturation(lane.Width, approach.Grade)).ToArray();
        var innerEquivalent = LeftEquivalent(approach, 1);
        var centralEquivalent = LeftEquivalent(approach, 2);
        var storageRate = (SharedUTurnStorage(timing) + 1) * 3600 / cycle;
        (double InnerLeft, double OuterThrough) Allocate(double protectedUTurn)
        {
            var (inner, outer) = BalanceAdjacentUTurnAndThrough(left, through, protectedUTurn, supply, innerEquivalent, centralEquivalent);
            if (inner >= left)
                return (left, through * supply[2] / (supply[1] + supply[2]));
            if (outer >= through)
            {
                var innerLeftShare = Math.Max(0, (left * centralEquivalent * supply[0] - 1.5 * protectedUTurn * supply[1]) /
                    (innerEquivalent * supply[1] + centralEquivalent * supply[0]));
                return (innerLeftShare, through);
            }
            return (Math.Max(0, inner), outer);
        }

        // Equation 8-34 contributes only the U-turn flow impeded by left-turn storage to the workload.
        var lower = 0d;
        var upper = uTurn;
        for (var step = 0; step < 53; step++)
        {
            var guess = (lower + upper) / 2;
            var inner = Allocate(guess).InnerLeft;
            var estimate = inner > storageRate ? uTurn * (1 - storageRate / inner) : 0;
            if (guess < estimate) lower = guess;
            else upper = guess;
        }
        var (innerLeft, outerThrough) = Allocate((lower + upper) / 2);
        var centralLeft = left - innerLeft;
        var centralThrough = through - outerThrough;
        var centralTurns = centralLeft == 0 ? SignalTurn.Through : centralThrough == 0 ? SignalTurn.Left : All;
        var separate = centralTurns != All;

        CapacityRow appendix;
        if (uTurn == 0)
        {
            _ = PedestrianUTurnWindows(input, approach);
            var innerSaturation = supply[0] / innerEquivalent;
            var innerCapacity = innerSaturation * green / cycle;
            appendix = new(SignalTurn.Left, [1], 0, innerLeft, green, innerSaturation,
                innerCapacity, approach.Lanes[0].Queue, Uniform: UTurnUniform(cycle, green, innerLeft / innerCapacity));
        }
        else
        {
            var fraction = left > 0 ? innerLeft / left : 0;
            var innerVolume = new SignalVolume(approach.Left.Cars * fraction, approach.Left.Heavy * fraction, approach.Left.Buses * fraction);
            appendix = SharedPedestrianUTurnCapacity(input, approach with { Left = innerVolume }, approach.Lanes[0], 1);
        }
        var windows = appendix.UTurnMovements ?? [];
        var innerLeftMovement = windows.LastOrDefault(window => window.Turn == SignalTurn.Left);
        var innerLeftCapacity = innerLeftMovement?.Capacity ?? (uTurn == 0 ? appendix.Capacity : 0);
        var innerLeftUniform = innerLeftMovement?.UniformDelay ?? (uTurn == 0 ? appendix.Uniform!.Value : 0);
        var uTurnUniform = uTurn > 0 ? windows.Where(window => window.Turn == SignalTurn.UTurn)
            .Sum(window => window.Demand * window.UniformDelay) / uTurn : 0;
        var centralDemand = centralLeft + centralThrough;
        var centralSaturation = centralDemand > 0 ? supply[1] * centralDemand / (centralLeft * centralEquivalent + centralThrough) : supply[1];
        var centralCapacity = centralSaturation * green / cycle;
        var centralUniform = UTurnUniform(cycle, green, centralDemand / centralCapacity);
        var outerCapacity = supply[2] * green / cycle;
        var outerUniform = UTurnUniform(cycle, green, outerThrough / outerCapacity);
        var leftCapacity = innerLeftCapacity + (centralDemand > 0 ? centralCapacity * centralLeft / centralDemand : 0);
        var throughCapacity = outerCapacity + (centralDemand > 0 ? centralCapacity * centralThrough / centralDemand : centralCapacity);
        var totalCapacity = appendix.Capacity + centralCapacity + outerCapacity;
        var demand = left + through + uTurn;
        var variation = 1 - .91 * Math.Pow(Math.Min(1, approach.UpstreamSaturation ?? demand / totalCapacity), 2.68);

        var innerLanes = centralTurns == SignalTurn.Through ? new[] { 1 } : separate ? [1, 2] : [1, 2, 3];
        var outerLanes = centralTurns == SignalTurn.Left ? new[] { 3 } : separate ? [2, 3] : innerLanes;
        var innerGroupCapacity = separate ? appendix.Capacity + (centralTurns == SignalTurn.Left ? centralCapacity : 0) : totalCapacity;
        var outerGroupCapacity = separate ? totalCapacity - innerGroupCapacity : totalCapacity;
        var innerDemand = separate ? uTurn + left : demand;
        var outerDemand = separate ? through : demand;
        var innerGroup = InitialQueueTerms(innerDemand, innerGroupCapacity, innerLanes.Sum(lane => approach.Lanes[lane - 1].Queue));
        var outerGroup = InitialQueueTerms(outerDemand, outerGroupCapacity, outerLanes.Sum(lane => approach.Lanes[lane - 1].Queue));
        // With no left-turn demand, Table 8C-7 governs the effectively exclusive U-turn lane.
        var exclusiveUTurn = left == 0 && uTurn > 0;
        var innerIncremental = exclusiveUTurn ? 1800 * Period * Math.Max(0, innerGroup.Saturation - 1) :
            SignalGroupIncremental(innerDemand, innerGroupCapacity, innerLanes.Length, variation);
        var outerIncremental = SignalGroupIncremental(outerDemand, outerGroupCapacity, outerLanes.Length, variation);
        var directionLeft = new CapacityRow(SignalTurn.Left, [], approach.Left.Total, left, green, leftCapacity * cycle / green, leftCapacity, 0);
        var directionThrough = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, through, green, throughCapacity * cycle / green,
            throughCapacity, 0);
        var leftFactor = Progression(input, approach, directionLeft, innerGroup.Saturation, innerLeftUniform);
        var throughFactor = Progression(input, approach, directionThrough, outerGroup.Saturation, outerUniform);
        var uTurnDelay = uTurn > 0 ? QueueAdjustedDelay(cycle, green, innerGroup, uTurnUniform, innerIncremental, leftFactor,
            exclusiveUTurn ? appendix.UniformAtSaturation : null) : 0;
        var innerLeftDelay = QueueAdjustedDelay(cycle, green, innerGroup, innerLeftUniform, innerIncremental, leftFactor);
        var centralFactor = centralTurns == SignalTurn.Left ? leftFactor : throughFactor;
        var centralDelay = centralTurns == SignalTurn.Through
            ? QueueAdjustedDelay(cycle, green, outerGroup, centralUniform, outerIncremental, centralFactor)
            : QueueAdjustedDelay(cycle, green, innerGroup, centralUniform, innerIncremental, centralFactor);
        var outerDelay = QueueAdjustedDelay(cycle, green, outerGroup, outerUniform, outerIncremental, throughFactor);
        var leftDelay = left > 0 ? (innerLeft * innerLeftDelay + centralLeft * centralDelay) / left : 0;
        var throughDelay = through > 0 ? (outerThrough * outerDelay + centralThrough * centralDelay) / through : 0;
        var turnDemand = uTurn + left;
        var turnDelay = turnDemand > 0 ? (uTurn * uTurnDelay + left * leftDelay) / turnDemand : 0;
        var delay = demand > 0 ? (turnDemand * turnDelay + through * throughDelay) / demand : 0;
        var turnVolume = approach.UTurn.Total + approach.Left.Total;
        var volume = turnVolume + approach.Through.Total;
        SignalDirectionResult[] directions =
        [
            new(SignalTurn.UTurn, uTurn, appendix.Capacity - innerLeftCapacity, uTurnDelay, leftFactor),
            new(SignalTurn.Left, left, leftCapacity, leftDelay),
            new(SignalTurn.Through, through, throughCapacity, throughDelay, throughFactor),
        ];
        var turnUniform = turnDemand > 0 ? (appendix.Uniform!.Value * appendix.Demand + centralLeft * centralUniform) / turnDemand : appendix.Uniform!.Value;
        var throughUniform = through > 0 ? (centralThrough * centralUniform + outerThrough * outerUniform) / through : outerUniform;
        var details = windows.Select(window => window with { ControlDelay = window.Turn == SignalTurn.UTurn ? uTurnDelay : innerLeftDelay }).ToArray();
        var shared = appendix.SharedUTurn is { } blocking ? new SignalSharedUTurnResult(blocking.LimitingFactor, blocking.LeftStorage, directions[0],
            new(SignalTurn.Left, innerLeft, innerLeftCapacity, innerLeftDelay, leftFactor)) : null;
        var innerTurns = uTurn == 0 ? SignalTurn.Left : exclusiveUTurn ? SignalTurn.UTurn : UTurnLeft;
        SignalLaneGroup[] groups = separate ?
        [
            new(innerTurns, innerLanes, turnVolume, innerDemand, exclusiveUTurn ? appendix.Green : green,
                appendix.Saturation + (centralTurns == SignalTurn.Left ? centralSaturation : 0), innerGroupCapacity,
                innerGroup.Saturation, turnUniform, innerIncremental, innerGroup.Delay, turnDelay, Los(turnDelay),
                UTurnMovements: details.Length > 0 ? details : null, SharedUTurn: shared),
            new(SignalTurn.Through, outerLanes, approach.Through.Total, through, green,
                supply[2] + (centralTurns == SignalTurn.Through ? centralSaturation : 0), outerGroupCapacity,
                outerGroup.Saturation, throughUniform, outerIncremental, outerGroup.Delay, throughDelay, Los(throughDelay), throughFactor),
        ] :
        [
            new(innerTurns | SignalTurn.Through, innerLanes, volume, demand, green, appendix.Saturation + centralSaturation + supply[2],
                totalCapacity, innerGroup.Saturation, ((uTurn + left) * turnUniform + through * throughUniform) / demand,
                innerIncremental, innerGroup.Delay, delay, Los(delay), UTurnMovements: details.Length > 0 ? details : null, SharedUTurn: shared),
        ];
        SignalLaneDemand[] lanes =
        [
            new(1, innerTurns, 0, 0, null, Left: innerLeft),
            new(2, centralTurns, centralThrough, 0, null, Left: centralLeft),
            new(3, SignalTurn.Through, outerThrough, 0, null),
        ];
        return new(approach.Direction, approach.Name, volume, demand, totalCapacity,
            demand > 0 ? delay : null, demand > 0 ? Los(delay) : null, groups, lanes, directions);
    }

    private static SignalApproachResult EvaluateBetaAdjacentUTurnAndThrough(SignalInput input, SignalApproach approach)
    {
        var leftStages = input.Stages.Where(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Left)).ToArray();
        var throughStages = input.Stages.Where(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Through)).ToArray();
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var uTurn = approach.UTurn.Equivalent(approach.Phf);
        if (approach.UTurnTiming is not { IncludesProtectedLeft: true } timing ||
            leftStages.Length == 0 || throughStages.Length == 0)
            throw new InvalidDataException("유·좌 및 좌·직 인접 공용차로의 베타 비교에는 방향별 보호녹색 및 보행녹색이 필요합니다.");

        var cycle = input.Cycle;
        var windows = BetaSharedUTurnWindows(input, approach);
        var leftGreen = BetaLeftGreen(input, approach.Direction);
        var throughGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        var supply = approach.Lanes.Select(lane => BaseSaturation(lane.Width, approach.Grade)).ToArray();
        var innerEquivalent = LeftEquivalent(approach, 1);
        var centralEquivalent = LeftEquivalent(approach, 2);
        var uTurnSupply = supply[0] / 1.5;
        var storage = SharedUTurnStorage(timing);
        if (uTurn == 0) return EvaluateBetaAdjacentWithoutUTurn(input, approach, windows, leftGreen, throughGreen, supply);
        if (left == 0) return EvaluateBetaAdjacentWithoutLeft(input, approach, windows, leftGreen, throughGreen, supply);
        var storageRate = (storage + 1) * 3600 / cycle;
        var hasAuxiliary = timing.AuxiliaryMetres > 0;
        var seed = hasAuxiliary ? 0 : uTurn * leftGreen / cycle;
        var pedestrianDemand = Math.Min(uTurn * windows[0].Cycle / cycle, uTurnSupply * windows[0].Green / cycle);
        var unblockedProtected = hasAuxiliary ? 0 : uTurn - pedestrianDemand;
        double Target(double innerLeft) => Math.Max(unblockedProtected,
            innerLeft > .0001 ? uTurn * (1 - storageRate / innerLeft) : 0);
        bool IsBlocked(double innerLeft, double target) => storage <= 0 || innerLeft >= supply[0] / innerEquivalent ||
            target > uTurn * (1 - (cycle - leftGreen) / cycle / (1 - innerLeft * innerEquivalent / supply[0])) + 1e-6;
        bool HasEquilibrium(double innerLeft) => innerLeft > 0 && uTurn * (1 - storageRate / innerLeft) > seed + 1e-6;
        (double InnerLeft, double OuterThrough) Balance(double protectedUTurn) =>
            BalanceAdjacentUTurnAndThrough(left, through, protectedUTurn, supply, innerEquivalent, centralEquivalent);

        var assigned = seed;
        var balance = Balance(assigned);
        var target = Target(balance.InnerLeft);
        var initialBlockage = IsBlocked(balance.InnerLeft, target);
        var bypassBeforeReclassification = !initialBlockage;
        if (hasAuxiliary && through == 0)
            return EvaluateBetaAdjacentLeftOnlyCenter(input, approach, left, uTurn, through, leftGreen, throughGreen,
                supply[0] / innerEquivalent, supply[1] / centralEquivalent, supply[2], uTurnSupply, storage,
                bypassBeforeReclassification, Target, IsBlocked);
        var latentEquilibriumFails = !HasEquilibrium(Balance(target).InnerLeft);
        if (!hasAuxiliary && initialBlockage && latentEquilibriumFails)
            return EvaluateBetaSeparatedUTurnAndThrough(input, approach, left, uTurn, through, leftGreen, throughGreen,
                uTurnSupply, supply[1], supply[2], centralEquivalent, seed, unblockedProtected);
        if (!bypassBeforeReclassification && latentEquilibriumFails)
            throw new InvalidDataException("유·좌 및 좌·직 인접 공용차로의 유턴 전용 재분류 조건은 베타 대조 중입니다.");
        for (var step = 1; step < 60 && !bypassBeforeReclassification; step++)
        {
            var previous = assigned;
            assigned = (assigned + target) / 2;
            balance = Balance(assigned);
            target = Target(balance.InnerLeft);
            if (!IsBlocked(balance.InnerLeft, target))
            {
                bypassBeforeReclassification = true;
                break;
            }
            if (Math.Abs(assigned - previous) <= .001 && Math.Abs(target - assigned) <= .001) break;
        }

        var protectedUTurn = bypassBeforeReclassification ? 0 : (assigned + target) / 2;
        var (innerLeft, outerThrough) = Balance(protectedUTurn);
        var initialCentralThrough = through - outerThrough;
        if (bypassBeforeReclassification && initialCentralThrough < 0)
            return EvaluateBetaAdjacentLeftOnlyCenter(input, approach, left, uTurn, through, leftGreen, throughGreen,
                supply[0] / innerEquivalent, supply[1] / centralEquivalent, supply[2], uTurnSupply, storage, true,
                Target, IsBlocked, initialCentralThrough >= -.5 ? (innerLeft, initialCentralThrough) : null);
        var centralLeft = left - innerLeft;
        var reallocateLeft = centralLeft < -.5;
        var separate = centralLeft < 0;
        var uTurnBypasses = bypassBeforeReclassification;
        if (reallocateLeft)
        {
            innerLeft = left;
            centralLeft = 0;
            outerThrough = through * supply[2] / (supply[1] + supply[2]);
            target = Target(left);
            uTurnBypasses |= !IsBlocked(left, target);
            protectedUTurn = uTurnBypasses ? 0 : HasEquilibrium(left) ? SignalRightTurn.BetaDampedDemand(seed, target).First : seed;
        }
        var centralThrough = through - outerThrough;
        if (innerLeft <= 0 || centralThrough <= 0 || outerThrough <= 0)
            throw new InvalidDataException("유·좌 및 좌·직 인접 공용차로의 차로별 수요 경계는 베타 대조 중입니다.");
        // A retained negative left allocation stays in lane diagnostics, but is excluded from movement totals.
        left = Math.Max(left, innerLeft);

        var innerSaturation = (innerLeft + protectedUTurn) / (innerLeft * innerEquivalent / supply[0] + protectedUTurn / uTurnSupply);
        var centralLeftDemand = Math.Max(0, centralLeft);
        var centralLoad = (centralThrough + centralLeftDemand * centralEquivalent) / supply[1];
        var centralLeftSupply = centralLeftDemand / centralLoad;
        var centralSaturation = centralLeftSupply + centralThrough / centralLoad;
        var throughCapacity = (centralThrough / centralLoad + supply[2]) * throughGreen / cycle;
        var preliminaryLeftCapacity = (innerSaturation * innerLeft / (innerLeft + protectedUTurn) +
            centralLeftSupply) * leftGreen / cycle;
        var turnCapacity = (innerSaturation + centralLeftSupply) * leftGreen / cycle + uTurn - protectedUTurn;
        var preliminaryCapacity = turnCapacity + throughCapacity;
        var demand = left + uTurn + through;
        // KHCS includes the nominal protected U-turn supply if the bypass was found before reclassifying linked lanes.
        var upstreamCapacity = preliminaryCapacity + (bypassBeforeReclassification ? innerSaturation * leftGreen / cycle : 0);
        var variation = 1 - .91 * Math.Pow(Math.Min(1, demand / upstreamCapacity), 2.68);
        var appendix = SharedPedestrianUTurnCapacity(input, approach, approach.Lanes[0], 1, compareKhcsBeta: true,
            betaAdjacentThrough: (innerLeft, innerSaturation));
        var appendixDemand = uTurn + innerLeft;
        var appendixVariation = 1 - .91 * Math.Pow(Math.Min(1, appendixDemand / appendix.Capacity), 2.68);
        var appendixIncremental = SignalGroupIncremental(appendixDemand, appendix.Capacity, 1, appendixVariation);
        var turns = appendix.UTurnMovements!;
        var leftMovement = turns[^1];
        var uTurnUniform = turns.Take(turns.Count - 1).Sum(window => window.Demand * window.UniformDelay) / uTurn;
        var turnQueue = separate ? approach.Lanes[0].Queue : approach.Lanes.Average(lane => lane.Queue);
        var throughQueue = separate ? (approach.Lanes[1].Queue + approach.Lanes[2].Queue) / 2 : turnQueue;
        var turnGroupDemand = separate ? uTurn + left : demand;
        var turnGroupCapacity = separate ? turnCapacity : preliminaryCapacity;
        var throughGroupDemand = separate ? through : demand;
        var throughGroupCapacity = separate ? throughCapacity : preliminaryCapacity;
        // KHCS averages both the arrival and service rates over the lanes before clearing the group queue.
        var turnLanes = separate ? 1 : 3;
        var throughLanes = separate ? 2 : 3;
        var turnGroup = InitialQueueTerms(turnGroupDemand / turnLanes, turnGroupCapacity / turnLanes, turnQueue);
        var throughGroup = InitialQueueTerms(throughGroupDemand / throughLanes, throughGroupCapacity / throughLanes, throughQueue);
        var appendixQueue = InitialQueueTerms(appendixDemand, appendix.Capacity, approach.Lanes[0].Queue);

        var preliminaryLeft = new CapacityRow(SignalTurn.Left, [], approach.Left.Total, left, leftGreen,
            innerSaturation + centralSaturation, preliminaryLeftCapacity, 0);
        var preliminaryUniform = UTurnUniform(cycle, leftGreen, left / preliminaryLeftCapacity);
        var leftFactor = BetaProgression(input, approach, preliminaryLeft,
            Math.Max(left / preliminaryLeftCapacity, turnGroup.Saturation >= 1 ? 1 : 0), preliminaryUniform);
        var uTurnDelay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, uTurnUniform, appendixIncremental, leftFactor);
        var leftDelay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, leftMovement.UniformDelay, appendixIncremental, leftFactor);
        var throughUniform = UTurnUniform(cycle, throughGreen, through / throughCapacity);
        var throughIncremental = SignalGroupIncremental(throughGroupDemand, throughGroupCapacity, throughLanes, variation);
        var preliminaryThrough = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, through, throughGreen,
            centralSaturation + supply[2], throughCapacity, 0);
        var throughFactor = BetaProgression(input, approach, preliminaryThrough, throughGroup.Saturation >= 1 ? 1 : 0, throughUniform);
        var throughDelay = QueueAdjustedDelay(cycle, throughGreen, throughGroup, throughUniform, throughIncremental, throughFactor);
        var turnDelay = (uTurn * uTurnDelay + left * leftDelay) / (uTurn + left);
        var delay = ((uTurn + left) * turnDelay + through * throughDelay) / demand;
        var volumes = approach.Left.Total + approach.UTurn.Total + approach.Through.Total;
        SignalDirectionResult[] directions =
        [
            new(SignalTurn.UTurn, uTurn, appendix.Capacity - leftMovement.Capacity, uTurnDelay, leftFactor),
            new(SignalTurn.Left, left, leftMovement.Capacity, leftDelay, leftFactor),
            new(SignalTurn.Through, through, throughCapacity, throughDelay, throughFactor),
        ];
        var movementWindows = turns.Select(window => window with
            { ControlDelay = window.Turn == SignalTurn.Left ? leftDelay : uTurnDelay }).ToArray();
        var sharedResult = new SignalSharedUTurnResult(appendix.SharedUTurn!.LimitingFactor, storage, directions[0], directions[1]);
        SignalLaneGroup[] groups = separate ?
        [
            new(uTurnBypasses ? SignalTurn.Left : UTurnLeft, [1], approach.Left.Total + approach.UTurn.Total, left + uTurn, leftGreen, innerSaturation,
                turnCapacity, (left + uTurn) / turnCapacity, appendix.Uniform!.Value, SignalGroupIncremental(left + uTurn, turnCapacity, 1, variation),
                turnGroup.Delay, turnDelay, Los(turnDelay), leftFactor, UTurnMovements: movementWindows, SharedUTurn: sharedResult),
            new(SignalTurn.Through, [2, 3], approach.Through.Total, through, throughGreen, supply[1] + supply[2],
                throughCapacity, through / throughCapacity, throughUniform, throughIncremental, throughGroup.Delay, throughDelay,
                Los(throughDelay), throughFactor),
        ] :
        [
            new(uTurnBypasses ? All : UTurnLeft | SignalTurn.Through, [1, 2, 3], volumes, demand, leftGreen,
                innerSaturation + supply[2] + centralSaturation,
                preliminaryCapacity, demand / preliminaryCapacity,
                (appendix.Uniform!.Value * (left + uTurn) + throughUniform * through) / demand, throughIncremental,
                throughGroup.Delay, delay, Los(delay), UTurnMovements: movementWindows, SharedUTurn: sharedResult),
        ];
        SignalLaneDemand[] lanes =
        [
            new(1, UTurnLeft, 0, 0, null, Left: innerLeft),
            new(2, separate ? SignalTurn.Through : All, centralThrough, 0, null, Left: centralLeft),
            new(3, SignalTurn.Through, outerThrough, 0, null),
        ];
        return new(approach.Direction, approach.Name, volumes, demand, upstreamCapacity, delay, Los(delay), groups, lanes, directions);
    }

    private static SignalApproachResult EvaluateBetaSeparatedUTurnAndThrough(SignalInput input, SignalApproach approach,
        double left, double uTurn, double through, double leftGreen, double throughGreen,
        double uTurnSaturation, double centralSupply, double throughSaturation, double centralEquivalent, double seed, double target)
    {
        var cycle = input.Cycle;
        var (protectedDemand, _) = SignalRightTurn.BetaDampedDemand(seed, target);
        var protectedCapacity = uTurnSaturation * leftGreen / cycle;
        // With no left turns in lane 1, balance straight traffic across lanes 2 and 3.
        var centralThrough = (through * centralSupply - left * centralEquivalent * throughSaturation) / (centralSupply + throughSaturation);
        // The beta rebalances below -0.5, but retains a small negative raw allocation and excludes it from group demand.
        if (centralThrough < -.5) centralThrough = 0;
        var outerThrough = through - centralThrough;
        var sharedThrough = centralThrough > 0;
        var centralLoad = (left * centralEquivalent + Math.Max(0, centralThrough)) / centralSupply;
        var leftSaturation = left / centralLoad;
        var centralThroughSaturation = sharedThrough ? centralThrough / centralLoad : 0;
        var leftCapacity = leftSaturation * leftGreen / cycle;
        var throughCapacity = (throughSaturation + centralThroughSaturation) * throughGreen / cycle;
        // The preliminary left group includes the pedestrian-window demand and service budget.
        var pedestrianDemand = uTurn - protectedDemand;
        var leftGroupDemand = left + pedestrianDemand;
        var leftGroupCapacity = leftCapacity + pedestrianDemand;
        var carriedThrough = sharedThrough ? through : outerThrough;
        var demand = left + uTurn + carriedThrough;
        var capacity = protectedCapacity + leftGroupCapacity + throughCapacity;
        var variation = 1 - .91 * Math.Pow(Math.Min(1, demand / capacity), 2.68);
        var jointDemand = leftGroupDemand + carriedThrough;
        var jointCapacity = leftGroupCapacity + throughCapacity;
        var leftQueue = sharedThrough ? InitialQueueTerms(jointDemand / 2, jointCapacity / 2,
            (approach.Lanes[1].Queue + approach.Lanes[2].Queue) / 2) :
            InitialQueueTerms(leftGroupDemand, leftGroupCapacity, approach.Lanes[1].Queue);

        var appendix = SharedPedestrianUTurnCapacity(input, approach, approach.Lanes[0], 1, compareKhcsBeta: true,
            betaAdjacentThrough: (left, uTurnSaturation));
        var windows = appendix.UTurnMovements!;
        var finalLeft = windows[^1];
        var finalUTurnUniform = windows.Take(windows.Count - 1).Sum(window => window.Demand * window.UniformDelay) / uTurn;
        var appendixDemand = left + uTurn;
        var appendixVariation = 1 - .91 * Math.Pow(Math.Min(1, appendixDemand / appendix.Capacity), 2.68);
        var appendixIncremental = SignalGroupIncremental(appendixDemand, appendix.Capacity, 1, appendixVariation);
        var appendixQueue = InitialQueueTerms(appendixDemand, appendix.Capacity, approach.Lanes[0].Queue);

        var preliminaryLeft = new CapacityRow(SignalTurn.Left, [], approach.Left.Total, left, leftGreen,
            leftSaturation + centralThroughSaturation + uTurnSaturation, leftCapacity, 0);
        var leftUniform = UTurnUniform(cycle, leftGreen, left / leftCapacity);
        var leftFactor = BetaProgression(input, approach, preliminaryLeft, leftQueue.Saturation >= 1 ? 1 : left / leftCapacity, leftUniform);
        var uTurnDelay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, finalUTurnUniform, appendixIncremental, leftFactor);
        var leftDelay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, finalLeft.UniformDelay, appendixIncremental, leftFactor);

        var throughQueue = sharedThrough ? leftQueue : InitialQueueTerms(carriedThrough, throughCapacity, carriedThrough > 0 ? approach.Lanes[2].Queue : 0);
        var throughRatio = carriedThrough / throughCapacity;
        var throughUniform = UTurnUniform(cycle, throughGreen, throughRatio);
        var throughIncremental = sharedThrough ? SignalGroupIncremental(jointDemand, jointCapacity, 2, variation) :
            SignalGroupIncremental(carriedThrough, throughCapacity, 1, variation);
        // Progression retains the full lane 2 saturation under its original straight marking.
        var preliminaryThrough = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, carriedThrough, throughGreen,
            throughSaturation + leftSaturation + centralThroughSaturation, throughCapacity, 0);
        var throughFactor = BetaProgression(input, approach, preliminaryThrough,
            Math.Max(throughRatio, throughQueue.Saturation >= 1 ? 1 : 0), throughUniform);
        var throughDelay = QueueAdjustedDelay(cycle, throughGreen, throughQueue, throughUniform, throughIncremental, throughFactor);
        var delay = (uTurn * uTurnDelay + left * leftDelay + carriedThrough * throughDelay) / demand;
        SignalDirectionResult[] directions =
        [
            new(SignalTurn.UTurn, uTurn, appendix.Capacity - finalLeft.Capacity, uTurnDelay, leftFactor),
            new(SignalTurn.Left, left, finalLeft.Capacity, leftDelay, leftFactor),
            new(SignalTurn.Through, carriedThrough, throughCapacity, throughDelay, throughFactor),
        ];
        var details = windows.Select(window => window with { ControlDelay = window.Turn == SignalTurn.Left ? leftDelay : uTurnDelay }).ToArray();
        var shared = new SignalSharedUTurnResult(appendix.SharedUTurn!.LimitingFactor, appendix.SharedUTurn.LeftStorage, directions[0], directions[1]);
        var uTurnQueue = InitialQueueTerms(protectedDemand, protectedCapacity, approach.Lanes[0].Queue);
        var groups = new List<SignalLaneGroup>
        {
            new(SignalTurn.UTurn, [1], approach.UTurn.Total, protectedDemand, leftGreen, uTurnSaturation,
                protectedCapacity, uTurnQueue.Saturation, finalUTurnUniform, 1800 * Period * Math.Max(0, uTurnQueue.Saturation - 1),
                uTurnQueue.Delay, uTurnDelay, Los(uTurnDelay), leftFactor, UTurnMovements: details, SharedUTurn: shared),
        };
        if (sharedThrough)
        {
            var sharedDelay = (left * leftDelay + pedestrianDemand * uTurnDelay + carriedThrough * throughDelay) / jointDemand;
            groups.Add(new(All, [2, 3], approach.Left.Total + approach.Through.Total, jointDemand, leftGreen,
                leftSaturation + centralThroughSaturation + throughSaturation, jointCapacity, leftQueue.Saturation,
                (leftGroupDemand * leftUniform + carriedThrough * throughUniform) / jointDemand, throughIncremental,
                leftQueue.Delay, sharedDelay, Los(sharedDelay)));
        }
        else
        {
            groups.Add(new(SignalTurn.Left, [2], approach.Left.Total, leftGroupDemand, leftGreen, leftSaturation, leftGroupCapacity,
                leftQueue.Saturation, leftUniform, SignalGroupIncremental(leftGroupDemand, leftGroupCapacity, 1, variation),
                leftQueue.Delay, leftDelay, Los(leftDelay), leftFactor));
            if (carriedThrough > 0)
                groups.Add(new(SignalTurn.Through, [3], approach.Through.Total, carriedThrough, throughGreen,
                    throughSaturation, throughCapacity, throughQueue.Saturation, throughUniform, throughIncremental, throughQueue.Delay,
                    throughDelay, Los(throughDelay), throughFactor));
        }
        SignalLaneDemand[] lanes =
        [
            new(1, SignalTurn.UTurn, 0, 0, null),
            new(2, sharedThrough ? All : SignalTurn.Left, centralThrough, 0, null, Left: left),
            new(3, outerThrough > 0 ? SignalTurn.Through : SignalTurn.None, outerThrough, 0, null),
        ];
        return new(approach.Direction, approach.Name, approach.UTurn.Total + approach.Left.Total + approach.Through.Total,
            demand, capacity, delay, Los(delay), groups, lanes, directions);
    }

    private static SignalApproachResult EvaluateBetaAdjacentLeftOnlyCenter(SignalInput input, SignalApproach approach,
        double left, double uTurn, double through, double leftGreen, double throughGreen, double innerLeftSupply, double centralLeftSupply,
        double throughSupply, double uTurnSupply, double storage, bool bypass,
        Func<double, double> target, Func<double, double, bool> isBlocked,
        (double InnerLeft, double CentralThrough)? signedAllocation = null)
    {
        var cycle = input.Cycle;
        var signedCentralThrough = signedAllocation?.CentralThrough ?? 0;
        through -= signedCentralThrough;
        var turnDemand = left + uTurn;
        var demand = turnDemand + through;
        double InnerAllocation(double uTurnFlow) =>
            Math.Clamp(innerLeftSupply * (left - uTurnFlow * centralLeftSupply / uTurnSupply) /
                (innerLeftSupply + centralLeftSupply), 0, left);

        // Removing the negative straight allocation leaves only the two left-capable lanes in the workload balance.
        var assigned = 0d;
        var predicted = target(InnerAllocation(assigned));
        for (var step = 1; step < 60 && !bypass; step++)
        {
            var previous = assigned;
            assigned = (assigned + predicted) / 2;
            var allocatedLeft = InnerAllocation(assigned);
            predicted = target(allocatedLeft);
            if (!isBlocked(allocatedLeft, predicted))
            {
                bypass = true;
                break;
            }
            if (Math.Abs(assigned - previous) <= .001 && Math.Abs(predicted - assigned) <= .001) break;
        }
        var assignedUTurn = bypass ? 0 : (assigned + predicted) / 2;
        var innerLeft = signedAllocation?.InnerLeft ?? InnerAllocation(assignedUTurn);
        var innerSaturation = (innerLeft + assignedUTurn) / (innerLeft / innerLeftSupply + assignedUTurn / uTurnSupply);
        var throughCapacity = throughSupply * throughGreen / cycle;
        var groupSaturation = innerSaturation + centralLeftSupply;
        var groupCapacity = groupSaturation * leftGreen / cycle + uTurn - assignedUTurn;
        var approachCapacity = groupCapacity + throughCapacity + (bypass ? innerSaturation * leftGreen / cycle : 0);
        var leftCapacity = (centralLeftSupply + innerSaturation * innerLeft / (innerLeft + assignedUTurn)) * leftGreen / cycle;

        var groupQueue = InitialQueueTerms(turnDemand / 2, groupCapacity / 2, (approach.Lanes[0].Queue + approach.Lanes[1].Queue) / 2);
        var variation = 1 - .91 * Math.Pow(Math.Min(1, demand / approachCapacity), 2.68);
        var incremental = SignalGroupIncremental(turnDemand, groupCapacity, 2, variation);
        var provisionalLeft = new CapacityRow(SignalTurn.Left, [], approach.Left.Total, left, leftGreen, groupSaturation, leftCapacity, 0);
        var leftUniform = UTurnUniform(cycle, leftGreen, left / leftCapacity);
        var leftFactor = BetaProgression(input, approach, provisionalLeft,
            Math.Max(left / leftCapacity, groupQueue.Saturation >= 1 ? 1 : 0), leftUniform);

        var appendix = SharedPedestrianUTurnCapacity(input, approach, approach.Lanes[0], 1, compareKhcsBeta: true,
            betaAdjacentThrough: (innerLeft, innerSaturation));
        var windows = appendix.UTurnMovements!;
        var finalLeft = windows[^1];
        var uTurnUniform = windows.Take(windows.Count - 1).Sum(window => window.Demand * window.UniformDelay) / uTurn;
        var appendixDemand = innerLeft + uTurn;
        var appendixQueue = InitialQueueTerms(appendixDemand, appendix.Capacity, approach.Lanes[0].Queue);
        var appendixVariation = 1 - .91 * Math.Pow(Math.Min(1, appendixQueue.Saturation), 2.68);
        var appendixIncremental = SignalGroupIncremental(appendixDemand, appendix.Capacity, 1, appendixVariation);
        var uTurnDelay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, uTurnUniform, appendixIncremental, leftFactor);
        var leftDelay = QueueAdjustedDelay(cycle, appendix.Green, appendixQueue, finalLeft.UniformDelay, appendixIncremental, leftFactor);
        var throughQueue = InitialQueueTerms(through, throughCapacity, through > 0 ? approach.Lanes[2].Queue : 0);
        var throughUniform = UTurnUniform(cycle, throughGreen, throughQueue.Saturation);
        var throughIncremental = SignalGroupIncremental(through, throughCapacity, 1, variation);
        var provisionalThrough = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, through, throughGreen,
            throughSupply + centralLeftSupply, throughCapacity, 0);
        var throughFactor = BetaProgression(input, approach, provisionalThrough, throughQueue.Saturation, throughUniform);
        var throughDelay = QueueAdjustedDelay(cycle, throughGreen, throughQueue, throughUniform, throughIncremental, throughFactor);
        var turnDelay = (uTurn * uTurnDelay + left * leftDelay) / turnDemand;
        var delay = (turnDemand * turnDelay + through * throughDelay) / demand;
        var turnVolume = approach.UTurn.Total + approach.Left.Total;
        SignalDirectionResult[] directions =
        [
            new(SignalTurn.UTurn, uTurn, appendix.Capacity - finalLeft.Capacity, uTurnDelay, leftFactor),
            new(SignalTurn.Left, left, finalLeft.Capacity, leftDelay, leftFactor),
            new(SignalTurn.Through, through, throughCapacity, throughDelay, throughFactor),
        ];
        var details = windows.Select(window => window with { ControlDelay = window.Turn == SignalTurn.Left ? leftDelay : uTurnDelay }).ToArray();
        var shared = new SignalSharedUTurnResult(appendix.SharedUTurn!.LimitingFactor, storage, directions[0], directions[1]);
        var groups = new List<SignalLaneGroup>
        {
            new(bypass ? SignalTurn.Left : UTurnLeft, [1, 2], turnVolume, turnDemand, leftGreen,
                groupSaturation, groupCapacity, groupQueue.Saturation, appendix.Uniform!.Value, incremental, groupQueue.Delay,
                turnDelay, Los(turnDelay), leftFactor, UTurnMovements: details, SharedUTurn: shared),
        };
        if (through > 0)
            groups.Add(new(SignalTurn.Through, [3], approach.Through.Total, through, throughGreen,
                throughSupply, throughCapacity, throughQueue.Saturation, throughUniform, throughIncremental, throughQueue.Delay,
                throughDelay, Los(throughDelay), throughFactor));
        SignalLaneDemand[] lanes =
        [
            new(1, UTurnLeft, 0, 0, null, Left: innerLeft),
            new(2, SignalTurn.Left, signedCentralThrough, 0, null, Left: left - innerLeft),
            new(3, through > 0 ? SignalTurn.Through : SignalTurn.None, through, 0, null),
        ];
        return new(approach.Direction, approach.Name, turnVolume + approach.Through.Total, demand, approachCapacity, delay, Los(delay), groups, lanes, directions);
    }

    private static SignalApproachResult EvaluateBetaAdjacentWithoutLeft(SignalInput input, SignalApproach approach,
        UTurnWindow[] windows, double leftGreen, double throughGreen, double[] supply)
    {
        var cycle = input.Cycle;
        var demand = approach.UTurn.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var turnSaturation = supply[0] / 1.5;
        var uTurnCapacity = turnSaturation * leftGreen / cycle;
        var walk = windows[0];
        var protectedGreen = windows[1];
        var nominalLeft = supply[0] / LeftEquivalent(approach, 1);
        var withBay = approach.UTurnTiming is { AuxiliaryMetres: > 0 }
            ? BetaAdjacentZeroDemand(input, approach, 1, walk, protectedGreen, nominalLeft, turnSaturation,
                0, demand, SharedUTurnStorage(approach.UTurnTiming)) : null;
        var walkCapacity = turnSaturation * walk.Green / cycle;
        var walkDemand = Math.Min(demand * walk.Cycle / cycle, walkCapacity);
        var protectedDemand = demand - walkDemand;
        var seed = demand * leftGreen / cycle;
        var preliminaryProtected = through > 0 ? seed : SignalRightTurn.BetaDampedDemand(seed, protectedDemand).First;
        var throughCapacity = (supply[1] + supply[2]) * throughGreen / cycle;
        var preliminaryCapacity = throughCapacity + (withBay?.PreAppendixCapacity ?? uTurnCapacity + demand - preliminaryProtected);
        if (withBay is not null && through == 0)
            preliminaryCapacity += supply[1] / LeftEquivalent(approach, 2) * leftGreen / cycle;
        var variation = 1 - .91 * Math.Pow(Math.Min(1, (demand + through) / preliminaryCapacity), 2.68);
        var walkUniform = UTurnUniform(walk.Cycle, walk.Green, walkDemand / walkCapacity);
        var greenUniform = UTurnUniform(windows[1].Cycle, windows[1].Green, protectedDemand / uTurnCapacity);
        var leftUniform = withBay?.UTurnMovements![^1].UniformDelay ?? UTurnUniform(cycle, protectedGreen.Green, protectedDemand / uTurnCapacity);
        var uniform = withBay?.Uniform ?? (walkUniform * walkDemand + greenUniform * protectedDemand) / demand;
        var finalCapacity = withBay?.Capacity ?? walkDemand + uTurnCapacity;
        var saturation = demand / finalCapacity;
        var incremental = SignalGroupIncremental(demand, finalCapacity, 1, 1 - .91 * Math.Pow(Math.Min(1, saturation), 2.68));
        var initialQueue = approach.Lanes[0].Queue;
        var turnQueue = InitialQueueTerms(demand, finalCapacity, initialQueue);
        var preliminaryTurnQueue = InitialQueueTerms(preliminaryProtected, uTurnCapacity, initialQueue);
        var preliminaryLeft = new CapacityRow(SignalTurn.Left, [], 0, 0, leftGreen, turnSaturation + supply[1], 0, 0);
        var leftFactor = BetaProgression(input, approach, preliminaryLeft, 0, leftUniform);
        var uTurnDelay = QueueAdjustedDelay(cycle, leftGreen, turnQueue, uniform, incremental, leftFactor);
        var leftDelay = QueueAdjustedDelay(cycle, leftGreen, turnQueue, leftUniform, incremental, leftFactor);
        var throughUniform = UTurnUniform(cycle, throughGreen, through / throughCapacity);
        var throughIncremental = SignalGroupIncremental(through, throughCapacity, 2, variation);
        var throughQueue = InitialQueueTerms(through / 2, throughCapacity / 2,
            through > 0 ? (approach.Lanes[1].Queue + approach.Lanes[2].Queue) / 2 : 0);
        var preliminaryThrough = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, through, throughGreen,
            supply[1] + supply[2], throughCapacity, 0);
        var throughFactor = BetaProgression(input, approach, preliminaryThrough, throughQueue.Saturation, throughUniform);
        var throughDelay = QueueAdjustedDelay(cycle, throughGreen, throughQueue, throughUniform, throughIncremental, throughFactor);
        var delay = (demand * uTurnDelay + through * throughDelay) / (demand + through);
        SignalUTurnMovement[] details = withBay?.UTurnMovements!.Select(movement => movement with
            { ControlDelay = movement.Turn == SignalTurn.Left ? leftDelay : uTurnDelay }).ToArray() ??
        [
            new(walk.Name, walk.Green, walk.Cycle, walkDemand, walkDemand, walkUniform) { ControlDelay = uTurnDelay },
            new(windows[1].Name, windows[1].Green, windows[1].Cycle, uTurnCapacity, protectedDemand, greenUniform) { ControlDelay = uTurnDelay },
            new("보호 좌회전", windows[1].Green, cycle, 0, 0, leftUniform, SignalTurn.Left) { ControlDelay = leftDelay },
        ];
        var groups = new List<SignalLaneGroup>();
        if (withBay is null)
            groups.Add(new(SignalTurn.UTurn, [1], approach.UTurn.Total, preliminaryProtected, leftGreen, turnSaturation, uTurnCapacity,
                preliminaryTurnQueue.Saturation, uniform, 0, preliminaryTurnQueue.Delay, uTurnDelay, Los(uTurnDelay), leftFactor, UTurnMovements: details));
        if (through > 0)
            groups.Add(new(SignalTurn.Through, [2, 3], approach.Through.Total, through, throughGreen, supply[1] + supply[2],
                throughCapacity, throughQueue.Saturation, throughUniform, throughIncremental, throughQueue.Delay, throughDelay, Los(throughDelay), throughFactor));
        var throughType = through > 0 ? SignalTurn.Through : SignalTurn.None;
        SignalLaneDemand[] lanes =
        [
            new(1, SignalTurn.UTurn, 0, 0, null),
            new(2, throughType, through * supply[1] / (supply[1] + supply[2]), 0, null),
            new(3, throughType, through * supply[2] / (supply[1] + supply[2]), 0, null),
        ];
        SignalDirectionResult[] directions =
        [
            new(SignalTurn.UTurn, demand, details.Where(movement => movement.Turn == SignalTurn.UTurn).Sum(movement => movement.Capacity),
                uTurnDelay, leftFactor),
            new(SignalTurn.Left, 0, details[^1].Capacity, leftDelay, leftFactor),
            new(SignalTurn.Through, through, throughCapacity, throughDelay, throughFactor),
        ];
        return new(approach.Direction, approach.Name, approach.UTurn.Total + approach.Through.Total, demand + through,
            preliminaryCapacity, delay, Los(delay), groups, lanes, directions)
            { UngroupedUTurnMovements = withBay is not null ? details : null };
    }

    private static SignalApproachResult EvaluateBetaAdjacentWithoutUTurn(SignalInput input, SignalApproach approach,
        UTurnWindow[] windows, double leftGreen, double throughGreen, double[] supply)
    {
        var cycle = input.Cycle;
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        var demand = left + through;
        var nominalLeft = supply[0] / LeftEquivalent(approach, 1);
        var centralEquivalent = LeftEquivalent(approach, 2);
        var (innerLeft, outerThrough) = BalanceAdjacentUTurnAndThrough(left, through, 0, supply, LeftEquivalent(approach, 1), centralEquivalent);
        if (innerLeft >= left)
        {
            innerLeft = left;
            outerThrough = through * supply[2] / (supply[1] + supply[2]);
        }
        else if (outerThrough >= through)
        {
            outerThrough = through;
            innerLeft = left * nominalLeft / (nominalLeft + supply[1] / centralEquivalent);
        }
        var centralLeft = left - innerLeft;
        var centralThrough = through - outerThrough;
        var centralLoad = (centralLeft * centralEquivalent + centralThrough) / supply[1];
        var centralLeftSaturation = centralLoad > 0 ? centralLeft / centralLoad : demand == 0 ? supply[1] / centralEquivalent : 0;
        var centralThroughSaturation = centralLoad > 0 ? centralThrough / centralLoad : supply[1];
        var leftCapacity = (nominalLeft + centralLeftSaturation) * leftGreen / cycle;
        var throughCapacity = (supply[2] + centralThroughSaturation) * throughGreen / cycle;
        var uTurnSaturation = supply[0] / 1.5;
        var uTurnCapacity = left == 0 ? uTurnSaturation * leftGreen / cycle :
            SharedUTurnStorage(approach.UTurnTiming!) > 0 && innerLeft < nominalLeft ? nominalLeft * leftGreen / cycle : 0;
        var supplyCapacity = leftCapacity + throughCapacity + uTurnCapacity;
        var variation = 1 - .91 * Math.Pow(Math.Min(1, demand / supplyCapacity), 2.68);
        var leftType = left > 0 ? SignalTurn.Left : SignalTurn.None;
        var throughType = through > 0 ? SignalTurn.Through : SignalTurn.None;
        var center = (centralLeft > 0 ? leftType : SignalTurn.None) | (centralThrough > 0 ? throughType : SignalTurn.None);
        var shared = center == All;
        var leftLanes = shared ? new[] { 1, 2, 3 } : centralLeft > 0 ? [1, 2] : [1];
        var throughLanes = shared ? leftLanes : centralThrough > 0 ? [2, 3] : [3];
        var activeCapacity = leftCapacity + throughCapacity;
        (double Saturation, double Fraction, double Delay) Queue(int[] lanes, double flow, double capacity) =>
            InitialQueueTerms(flow / lanes.Length, capacity / lanes.Length,
                flow > 0 ? lanes.Average(lane => approach.Lanes[lane - 1].Queue) : 0);
        var leftQueue = Queue(leftLanes, shared ? demand : left, shared ? activeCapacity : leftCapacity);
        var throughQueue = shared ? leftQueue : Queue(throughLanes, through, throughCapacity);
        var leftIncremental = shared ? SignalGroupIncremental(demand, activeCapacity, leftLanes.Length, variation) :
            SignalGroupIncremental(left, leftCapacity, leftLanes.Length, variation);
        var throughIncremental = shared ? leftIncremental :
            SignalGroupIncremental(through, throughCapacity, throughLanes.Length, variation);
        var leftRatio = left / leftCapacity;
        var throughRatio = through / throughCapacity;
        var leftUniform = UTurnUniform(cycle, leftGreen, leftRatio);
        var throughUniform = UTurnUniform(cycle, throughGreen, throughRatio);
        var centralSaturation = centralLeftSaturation + centralThroughSaturation;
        var preliminaryLeft = new CapacityRow(SignalTurn.Left, [], approach.Left.Total, left, leftGreen,
            nominalLeft + centralSaturation, leftCapacity, 0);
        var preliminaryThrough = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, through, throughGreen,
            supply[2] + centralSaturation, throughCapacity, 0);
        var leftFactor = BetaProgression(input, approach, preliminaryLeft, Math.Max(leftRatio, leftQueue.Saturation >= 1 ? 1 : 0), leftUniform);
        var throughFactor = BetaProgression(input, approach, preliminaryThrough, Math.Max(throughRatio, throughQueue.Saturation >= 1 ? 1 : 0), throughUniform);
        var leftDelay = QueueAdjustedDelay(cycle, leftGreen, leftQueue, leftUniform, leftIncremental, leftFactor);
        var throughDelay = QueueAdjustedDelay(cycle, throughGreen, throughQueue, throughUniform, throughIncremental, throughFactor);
        var delay = demand == 0 ? 0 : (left * leftDelay + through * throughDelay) / demand;
        var volume = approach.Left.Total + approach.Through.Total;
        var emptyTurnDelay = UTurnUniform(cycle, windows[1].Green, 0);
        SignalUTurnMovement[] details =
        [
            new(windows[0].Name, windows[0].Green, cycle, uTurnSaturation * windows[0].Green / cycle, 0, 0) { ControlDelay = 2 },
            new(windows[1].Name, windows[1].Green, cycle, uTurnCapacity, 0, emptyTurnDelay) { ControlDelay = emptyTurnDelay },
            new("보호 좌회전", leftGreen, cycle, leftCapacity, left, leftUniform, SignalTurn.Left) { ControlDelay = leftDelay },
        ];
        var groups = new List<SignalLaneGroup>();
        if (shared)
            groups.Add(new(All, [1, 2, 3], volume, demand, leftGreen, nominalLeft + supply[2] + centralSaturation,
                activeCapacity, leftQueue.Saturation, (left * leftUniform + through * throughUniform) / demand,
                leftIncremental, leftQueue.Delay, delay, Los(delay)));
        else
        {
            if (left > 0)
                groups.Add(new(SignalTurn.Left, leftLanes, approach.Left.Total, left, leftGreen,
                    nominalLeft + centralLeftSaturation, leftCapacity, leftQueue.Saturation, leftUniform, leftIncremental, leftQueue.Delay, leftDelay, Los(leftDelay), leftFactor));
            if (through > 0)
                groups.Add(new(SignalTurn.Through, throughLanes, approach.Through.Total, through, throughGreen,
                    supply[2] + centralThroughSaturation, throughCapacity, throughQueue.Saturation, throughUniform, throughIncremental, throughQueue.Delay, throughDelay,
                    Los(throughDelay), throughFactor));
        }
        SignalLaneDemand[] lanes =
        [
            new(1, leftType, 0, 0, null, Left: innerLeft),
            new(2, center, centralThrough, 0, null, Left: centralLeft),
            new(3, throughType, outerThrough, 0, null),
        ];
        SignalDirectionResult[] directions =
        [
            new(SignalTurn.UTurn, 0, details[0].Capacity + uTurnCapacity, null, 1),
            new(SignalTurn.Left, left, leftCapacity, leftDelay, leftFactor),
            new(SignalTurn.Through, through, throughCapacity, throughDelay, throughFactor),
        ];
        return new(approach.Direction, approach.Name, volume, demand, supplyCapacity, delay, Los(delay), groups, lanes, directions)
            { UngroupedUTurnMovements = details };
    }

    private static (double Saturation, double Fraction, double Delay) InitialQueueTerms(double demand, double capacity, double queue)
    {
        var saturation = demand / capacity;
        if (queue == 0) return (saturation, 0, 0);
        var fraction = saturation < 1 ? Math.Min(1, queue / (capacity - demand) / Period) : 1;
        var queuePerCapacity = queue / capacity;
        var delay = 1800 * (queuePerCapacity * fraction + Math.Max(0, queuePerCapacity + (saturation - 1) * Period));
        return (saturation, fraction, delay);
    }

    private static double QueueAdjustedDelay(double cycle, double green, (double Saturation, double Fraction, double Delay) queue,
        double uniform, double incremental, double progression, double? fullQueueUniform = null)
    {
        if (queue.Saturation >= 1)
            return Math.Max(0, uniform * (1 - (1 - progression) * queue.Saturation) + (queue.Fraction > 0 ? queue.Delay : incremental));
        return Math.Max(0, progression * uniform + queue.Fraction * ((fullQueueUniform ?? (cycle - green) / 2) - uniform) +
            (1 - queue.Fraction) * incremental + queue.Delay);
    }

    private static CapacityRow? BetaProtectedAdjacentUTurnCapacity(SignalInput input, SignalApproach approach, out double sharedLeft)
    {
        var cycle = input.Cycle;
        var green = EffectiveGreen(input, approach.Direction, SignalTurn.Left);
        var left = approach.Left.Equivalent(approach.Phf);
        var uTurn = approach.UTurn.Equivalent(approach.Phf);
        var commonFlow = BaseSaturation(approach.Lanes[0].Width, approach.Grade);
        var nominalLeftFlow = commonFlow / LeftEquivalent(approach, 1);
        var nominalUTurnFlow = commonFlow / 1.5;
        var exclusiveFlow = AdjacentExclusiveLeftSaturation(approach);
        sharedLeft = left > 0 ? (left / exclusiveFlow - uTurn / nominalUTurnFlow) / (1 / nominalLeftFlow + 1 / exclusiveFlow) : 0;
        if (left > 0 && sharedLeft <= 0)
        {
            // KHCS retains small negative preliminary allocations in its raw lane data.
            // Only the positive lane flow enters the dedicated left movement.
            if (sharedLeft < -.5) sharedLeft = 0;
            return null;
        }
        var commonDemand = sharedLeft + uTurn;
        var demand = left + uTurn;
        var commonGreenFlow = commonDemand == 0 ? nominalLeftFlow : commonDemand /
            (sharedLeft / nominalLeftFlow + uTurn / nominalUTurnFlow);
        var groupedFlow = commonGreenFlow + (left == 0 && uTurn > 0 ? 0 : exclusiveFlow);
        var capacity = groupedFlow * green / cycle;
        var uniform = UTurnUniform(cycle, green, demand / capacity);
        var noDemandDelay = UTurnUniform(cycle, green, 0);
        var uTurnCapacity = demand > 0 ? capacity * uTurn / demand : nominalUTurnFlow * green / cycle;
        var leftCapacity = left == 0 && uTurn > 0 ? exclusiveFlow * green / cycle : capacity * (demand > 0 ? left / demand : 1);
        var lanes = approach.Lanes.Select((lane, index) => (lane, index)).Where(item => item.index == 0 ||
            left > 0 && item.lane.Turns == SignalTurn.Left).ToArray();
        var upstreamCapacity = capacity + (demand == 0 ? uTurnCapacity : left == 0 ? leftCapacity : 0);
        return new(UTurnLeft, lanes.Select(item => item.index + 1).ToArray(), approach.Left.Total + approach.UTurn.Total,
            demand, green, groupedFlow, capacity, demand > 0 ? lanes.Sum(item => item.lane.Queue) : 0,
            LeftDemand: sharedLeft, Uniform: uniform, UTurnMovements:
            [
                new("보호 좌회전 녹색 유턴", green, cycle, uTurnCapacity, uTurn, uTurn > 0 ? uniform : noDemandDelay),
                new("보호 좌회전", green, cycle, leftCapacity, left, left > 0 ? uniform : noDemandDelay, SignalTurn.Left),
            ], PreAppendixCapacity: upstreamCapacity);
    }

    private static (double Left, double GreenUTurn, bool NoBlock, bool UTurnOnly) BetaAdjacentSharedUTurnDemand(double cycle, UTurnWindow walk,
        double green, double storage, double uTurn, double left, double leftFlow, double uTurnFlow, double exclusiveFlow,
        bool hasAuxiliary, int rightIterations, out int iterations)
    {
        iterations = 0;
        var seed = hasAuxiliary ? 0 : uTurn * green / cycle;
        var assigned = seed;
        var unblockedPedestrian = Math.Min(uTurn * walk.Cycle / cycle, uTurnFlow * walk.Green / cycle);
        double SharedLeft(double utog) => (left / exclusiveFlow - utog / uTurnFlow) / (1 / leftFlow + 1 / exclusiveFlow);
        double Target(double utog, out bool noBlock)
        {
            var shared = SharedLeft(utog);
            var blocked = shared > .0001 ? uTurn * (1 - (storage + 1) * 3600 / (cycle * shared)) : 0;
            var next = Math.Max(blocked, hasAuxiliary ? 0 : uTurn - unblockedPedestrian);
            var unblocked = uTurn * (1 - (cycle - green) / cycle * leftFlow / (leftFlow - shared));
            noBlock = storage > 0 && shared < leftFlow && next <= unblocked + 1e-6;
            return next;
        }

        var target = Target(assigned, out var bypasses);
        if (bypasses) return (SharedLeft(0), 0, true, false);
        var proposed = SharedLeft(target);
        if (proposed <= 0 || uTurn * (1 - (storage + 1) * 3600 / (cycle * proposed)) <= seed + 1e-6)
        {
            // After latent equilibrium fails, KHCS solves the turn as an exclusive lane before Appendix C.
            if (hasAuxiliary) return (0, 0, false, true);
            var (protectedDemand, _) = SignalRightTurn.BetaDampedDemand(seed, uTurn - unblockedPedestrian,
                out iterations, rightIterations);
            return (0, protectedDemand, false, true);
        }
        for (var iteration = 1; iteration < 60; iteration++)
        {
            iterations = iteration;
            var previous = assigned;
            assigned = (assigned + target) / 2;
            target = Target(assigned, out bypasses);
            if (bypasses) return (SharedLeft(0), 0, true, false);
            if (iteration >= rightIterations && Math.Abs(assigned - previous) <= .001 && Math.Abs(target - assigned) <= .001) break;
        }
        var final = (assigned + target) / 2;
        if (SharedLeft(final) <= 0) throw Unverified();
        return (SharedLeft(final), final, false, false);

        static InvalidDataException Unverified() => new("유·좌 공용차로의 실질적 이용이 바뀌는 조건은 KHCS 베타 비교 검증 중입니다. 편람 기준으로 분석할 수 있습니다.");
    }

    private static CapacityRow SharedPedestrianUTurnCapacity(SignalInput input, SignalApproach approach, SignalLane lane, int index,
        bool compareKhcsBeta = false, (double Left, double Saturation)? betaAdjacentThrough = null)
    {
        var saturation = BaseSaturation(lane.Width, approach.Grade);
        var uTurnFlow = saturation / 1.5;
        var leftFlow = saturation / LeftEquivalent(approach, index);
        var uTurn = approach.UTurn.Equivalent(approach.Phf);
        var left = approach.Left.Equivalent(approach.Phf);
        var timing = approach.UTurnTiming!;
        var hasAuxiliary = timing.AuxiliaryMetres > 0;
        var cycle = input.Cycle;
        var windows = compareKhcsBeta ? BetaSharedUTurnWindows(input, approach) : PedestrianUTurnWindows(input, approach);
        var pedestrian = windows[0];
        var protectedLeft = windows[1];
        // Table 8-27 and Eq. 8C-2: the first left-turn vehicle beyond usable storage blocks U-turns.
        var storage = SharedUTurnStorage(timing);
        if (compareKhcsBeta && (left == 0 || uTurn == 0) && approach.Lanes.Any(other => other.Turns == SignalTurn.Left))
            return BetaAdjacentZeroDemand(input, approach, index, pedestrian, protectedLeft, leftFlow, uTurnFlow, left, uTurn, storage);
        if (compareKhcsBeta && uTurn == 0)
        {
            var leftCapacity = leftFlow * protectedLeft.Green / cycle;
            // With no turning demand, the beta retains each movement's independent green capacity.
            var greenUTurnCapacity = left == 0 ? uTurnFlow * protectedLeft.Green / cycle :
                storage > 1e-12 && leftFlow - left > 1e-12 ? leftCapacity : 0;
            var greenDelay = UTurnUniform(cycle, protectedLeft.Green, 0);
            SignalUTurnMovement[] movements =
            [
                new(pedestrian.Name, pedestrian.Green, cycle, uTurnFlow * pedestrian.Green / cycle, 0, 0) { ControlDelay = 2 },
                new(protectedLeft.Name, protectedLeft.Green, cycle, greenUTurnCapacity, 0, greenDelay) { ControlDelay = greenDelay },
            ];
            if (left == 0)
                movements = [.. movements, new("보호 좌회전", protectedLeft.Green, cycle, leftCapacity, 0, greenDelay, SignalTurn.Left)
                    { ControlDelay = greenDelay }];
            return new(UTurnLeft, [index], approach.Left.Total, left, protectedLeft.Green, leftFlow, leftCapacity,
                left > 0 ? lane.Queue : 0, LeftDemand: left, UTurnMovements: movements,
                PreAppendixCapacity: leftCapacity + greenUTurnCapacity);
        }
        double? preAppendixCapacity = null;
        double? betaProgressionUniform = null;
        double? betaProgressionFactor = null;
        var betaNoBlock = false;
        (double ProtectedDemand, double ProtectedCapacity)? betaSeparateGroup = null;
        var betaUnassignedUTurnCapacity = 0d;
        double? reportedRightGreenDemand = null;
        var uTurnIterations = 0;
        var reportedLeft = left;
        if (betaAdjacentThrough is { } allocated)
        {
            left = allocated.Left;
            reportedLeft = Math.Max(reportedLeft, left);
            leftFlow = allocated.Saturation;
            uTurnFlow = Math.Max(uTurnFlow, leftFlow);
        }
        else if (compareKhcsBeta && approach.Lanes.Any(other => other.Turns == SignalTurn.Left))
        {
            var exclusiveFlow = AdjacentExclusiveLeftSaturation(approach);
            var rightIterations = 0;
            var throughGreen = Math.Max(0, EffectiveGreen(input, approach.Direction, SignalTurn.Through));
            var rightDemand = approach.Right.Equivalent(approach.Phf);
            if (approach.ProhibitRightOnRed || approach.DedicatedRightSignal)
            {
                SignalRightTurn.BetaGreenOnlyDemand(cycle, throughGreen, rightDemand,
                    approach.RightTiming?.StorageMetres ?? 0, out rightIterations);
            }
            else if (approach.Lanes[^1].Turns == ThroughRight && approach.RightTiming is { } rightTiming)
            {
                // The beta keeps updating the two shared lanes until both movement splits settle.
                SignalRightTurn.Allocate(cycle, SignalRightTurn.GetTimes(input, approach, compareKhcsBeta: true),
                    approach.Through.Equivalent(approach.Phf), rightDemand,
                    BaseSaturation(approach.Lanes[^1].Width, approach.Grade),
                    approach.Lanes.Where(other => other.Turns == SignalTurn.Through).Sum(other => BaseSaturation(other.Width, approach.Grade)),
                    rightTiming.StorageMetres, true, double.PositiveInfinity, out rightIterations);
            }
            var (assignedLeft, greenUTurn, noBlock, uTurnOnly) = BetaAdjacentSharedUTurnDemand(cycle, pedestrian, protectedLeft.Green, storage,
                uTurn, left, leftFlow, uTurnFlow, exclusiveFlow, hasAuxiliary, rightIterations, out uTurnIterations);
            if (approach.DedicatedRightSignal)
                reportedRightGreenDemand = SignalRightTurn.BetaGreenOnlyDemand(cycle, throughGreen, rightDemand, 0,
                    out _, uTurnIterations);
            betaNoBlock = noBlock;
            // The appendix uses all directional left demand when the originally shared lane has none.
            left = uTurnOnly ? reportedLeft : assignedLeft;
            if (!uTurnOnly)
            {
                leftFlow = (left + greenUTurn) / (left / leftFlow + greenUTurn / uTurnFlow);
                uTurnFlow = Math.Max(uTurnFlow, leftFlow);
            }
            else if (!hasAuxiliary)
                leftFlow = uTurnFlow;
            // Appendix C replaces the movement totals, but other movements keep the preliminary approach supply.
            preAppendixCapacity = (leftFlow + exclusiveFlow) * protectedLeft.Green / cycle + uTurn - greenUTurn;
            if (uTurnOnly)
            {
                var protectedCapacity = uTurnFlow * protectedLeft.Green / cycle;
                if (hasAuxiliary) betaUnassignedUTurnCapacity = protectedCapacity;
                else betaSeparateGroup = (greenUTurn, protectedCapacity);
            }
            if (approach.GreenArrival.HasValue)
            {
                // The beta uses all left lanes' green supply to compute progression before replacing the movement results.
                // After auxiliary reclassification the beta retains the zero-demand lane's nominal left capacity.
                var sharedLeftSupply = uTurnOnly ? (hasAuxiliary ? leftFlow : 0) : leftFlow * left / (left + greenUTurn);
                var leftCapacity = (exclusiveFlow + sharedLeftSupply) * protectedLeft.Green / cycle;
                var preliminaryLeft = new CapacityRow(SignalTurn.Left, [], approach.Left.Total, reportedLeft,
                    protectedLeft.Green, leftFlow + exclusiveFlow, leftCapacity, 0);
                var preliminaryUniform = UTurnUniform(cycle, protectedLeft.Green, reportedLeft / leftCapacity);
                betaProgressionFactor = BetaProgression(input, approach, preliminaryLeft,
                    uTurnOnly ? reportedLeft / leftCapacity : (reportedLeft + uTurn) / preAppendixCapacity.Value, preliminaryUniform);
            }
        }
        else if (compareKhcsBeta)
        {
            // The final appendix uses the common saturation flow produced by the preliminary green allocation.
            var rightDemand = approach.Right.Equivalent(approach.Phf);
            var sharesThrough = approach.Lanes[^1].Turns == ThroughRight;
            var bayStorage = sharesThrough ? approach.RightTiming!.StorageMetres : 0;
            var rightSeed = (sharesThrough || approach.DedicatedRightSignal) && bayStorage == 0
                ? rightDemand * Math.Max(0, EffectiveGreen(input, approach.Direction, SignalTurn.Through)) / cycle : 0;
            var otherSaturation = sharesThrough ? approach.Lanes.Where(other => other.Turns == SignalTurn.Through)
                .Sum(other => BaseSaturation(other.Width, approach.Grade)) : 0;
            var sharedSaturation = sharesThrough ? BaseSaturation(approach.Lanes[^1].Width, approach.Grade) : 1;
            var weight = otherSaturation / sharedSaturation;
            var throughDemand = approach.Through.Equivalent(approach.Phf);
            var laneUse = bayStorage > 0 && otherSaturation > 0 && throughDemand > 0 && !approach.ProhibitRightOnRed
                ? AllocateThroughRight(input, approach, throughDemand, rightDemand, sharedSaturation, otherSaturation,
                    compareKhcsBeta: true).Use : SignalRightTurn.LaneUse.Shared;
            var exclusiveRightTarget = laneUse == SignalRightTurn.LaneUse.RightOnly
                ? rightDemand * SignalRightTurn.GetTimes(input, approach, compareKhcsBeta: true).Green / cycle : 0;
            double PredictRight(double assigned)
            {
                if (approach.ProhibitRightOnRed) return rightDemand;
                // Fully separated turns retain their seed. A reclassified through/right lane converges toward its green share.
                if (laneUse == SignalRightTurn.LaneUse.Separate || throughDemand == 0 && bayStorage == 0) return rightSeed;
                if (laneUse == SignalRightTurn.LaneUse.RightOnly) return exclusiveRightTarget;
                var sharedThrough = (throughDemand - weight * 1.2 * assigned) / (1 + weight);
                return SignalRightTurn.GreenRightDemand(cycle, sharedThrough, rightDemand, bayStorage);
            }
            var rightTarget = sharesThrough ? PredictRight(rightSeed) : approach.DedicatedRightSignal ? rightDemand : 0;
            var (greenDemand, leftDemand, separateCapacity, rightAllocation) = BetaSharedUTurnAllocation(cycle, pedestrian,
                protectedLeft.Green, uTurnFlow, leftFlow, uTurn, left, storage, hasAuxiliary, rightSeed, rightTarget,
                sharesThrough && otherSaturation > 0 ? PredictRight : null);
            reportedRightGreenDemand = rightAllocation;
            reportedLeft = leftDemand;
            if (leftDemand + greenDemand == 0)
                preAppendixCapacity = (leftFlow + uTurnFlow) * protectedLeft.Green / cycle + uTurn;
            else
            {
                leftFlow = (leftDemand + greenDemand) / (leftDemand / leftFlow + greenDemand / uTurnFlow);
                var protectedCapacity = leftFlow * protectedLeft.Green / cycle;
                preAppendixCapacity = (separateCapacity ? 2 : 1) * protectedCapacity + (uTurn - greenDemand);
                // The beta computes progression before Appendix C redistributes the U-turn demand.
                betaProgressionUniform = UTurnUniform(cycle, protectedLeft.Green, (leftDemand + greenDemand) / protectedCapacity);
                uTurnFlow = Math.Max(uTurnFlow, leftFlow);
            }
        }
        if (left == 0 && !compareKhcsBeta)
        {
            var unblocked = PedestrianUTurnCapacity(input, approach, index, lane.Queue, uTurnFlow);
            var movements = unblocked.UTurnMovements!;
            return unblocked with
            {
                Turns = UTurnLeft,
                UTurnMovements = hasAuxiliary ? [movements[0], movements[1] with { Name = AuxiliaryUTurn }] : movements,
            };
        }

        var arrivals = uTurn * pedestrian.Cycle / cycle;
        var pedestrianCapacity = uTurnFlow * pedestrian.Green / cycle;
        var untilBlocked = left == 0 ? double.PositiveInfinity : uTurn * (storage + 1) / (cycle * left / 3600);
        var pedestrianDemand = Math.Min(arrivals, Math.Min(pedestrianCapacity, untilBlocked));
        var arrivalsLimit = arrivals <= pedestrianCapacity && arrivals <= untilBlocked;
        var limit = arrivalsLimit ? "보행녹색 종료까지 도착한 수요" :
            pedestrianCapacity <= untilBlocked ? "보행녹색 중 통과 용량" : "좌회전 대기행렬";

        // Equations 8C-3 and 8C-4 separate the drivers who can reach the auxiliary lane before it is blocked.
        var protectedDemand = hasAuxiliary ? Math.Min(uTurn - pedestrianDemand, Math.Max(0, uTurn - untilBlocked)) :
            uTurn - pedestrianDemand;
        var auxiliaryDemand = Math.Max(0, uTurn - pedestrianDemand - protectedDemand);
        var sharedDemand = left + protectedDemand;
        var sharedFlow = sharedDemand == 0 ? leftFlow : sharedDemand / (left / leftFlow + protectedDemand / uTurnFlow);
        var sharedCapacity = protectedLeft.Green * sharedFlow / cycle;
        var uTurnCapacity = sharedDemand == 0 ? 0 : sharedCapacity * protectedDemand / sharedDemand;
        var sharedRatio = sharedDemand / sharedCapacity;
        var protectedFraction = protectedDemand / uTurn;
        var adjustedCycle = cycle * protectedFraction;
        var adjustedGreen = Math.Max(0, protectedLeft.Green - cycle * (1 - protectedFraction) * left / leftFlow);
        var pedestrianDelay = arrivalsLimit
            ? UTurnUniform(pedestrian.Cycle, pedestrian.Green, pedestrianDemand / pedestrianCapacity)
            : Math.Max(0, pedestrian.Cycle - pedestrian.Green - .5 * cycle * pedestrianDemand * (1 / uTurn - 1 / uTurnFlow));
        var protectedDelay = UTurnUniform(adjustedCycle, adjustedGreen, sharedRatio);
        var withoutBlocking = UTurnUniform(adjustedCycle, protectedLeft.Green, sharedRatio);
        var leftDelay = Math.Max(0, UTurnUniform(cycle, protectedLeft.Green, sharedRatio) -
            (left == 0 ? 0 : protectedDemand * (protectedDelay - withoutBlocking) / left));
        // Tables 8C-10 and 8C-12 extend auxiliary red by the part of the pedestrian cycle after the overflow arrives.
        var displayedProtectedLeft = compareKhcsBeta ? protectedLeft.Green + input.StartupLoss - input.Extension :
            DisplayedGreen(input, approach.Direction, SignalTurn.Left);
        var auxiliaryRed = Math.Max(0, protectedLeft.Cycle - displayedProtectedLeft);
        if (!arrivalsLimit) auxiliaryRed += pedestrian.Cycle - cycle * pedestrianDemand / uTurn;
        var auxiliaryDelay = auxiliaryDemand > 0
            ? Math.Max(0, auxiliaryRed - .5 * cycle * auxiliaryDemand * (1 / uTurn - 1 / uTurnFlow)) : 0;
        var demand = uTurn + reportedLeft;
        var movementsForLane = new List<SignalUTurnMovement>
        {
            new(pedestrian.Name, pedestrian.Green, pedestrian.Cycle, pedestrianDemand, pedestrianDemand, pedestrianDelay),
        };
        if (hasAuxiliary)
            movementsForLane.Add(new(AuxiliaryUTurn, protectedLeft.Green, auxiliaryRed + protectedLeft.Green,
                auxiliaryDemand, auxiliaryDemand, auxiliaryDelay));
        movementsForLane.Add(new(protectedLeft.Name, compareKhcsBeta ? protectedLeft.Green : adjustedGreen, adjustedCycle,
            uTurnCapacity, protectedDemand, protectedDelay));
        movementsForLane.Add(new("보호 좌회전", protectedLeft.Green, cycle, sharedCapacity - uTurnCapacity,
            reportedLeft, leftDelay, SignalTurn.Left));
        var uniform = movementsForLane.Sum(m => m.Demand * m.UniformDelay) / demand;
        return new(UTurnLeft, [index], approach.UTurn.Total + approach.Left.Total, demand, protectedLeft.Green,
            sharedFlow, pedestrianDemand + auxiliaryDemand + sharedCapacity, lane.Queue, LeftDemand: left, Uniform: uniform,
            UTurnMovements: movementsForLane, SharedUTurn: new(limit, storage, leftFlow, uTurn + left, betaProgressionUniform,
                betaProgressionFactor, betaNoBlock, betaSeparateGroup, betaUnassignedUTurnCapacity),
            PreAppendixCapacity: preAppendixCapacity, KhcsRightGreenDemand: reportedRightGreenDemand,
            BetaUTurnIterations: uTurnIterations);
    }

    private static CapacityRow BetaAdjacentZeroDemand(SignalInput input, SignalApproach approach, int index, UTurnWindow pedestrian,
        UTurnWindow protectedLeft, double leftFlow, double uTurnFlow, double left, double uTurn, double storage)
    {
        var cycle = input.Cycle;
        var hasAuxiliary = approach.UTurnTiming is { AuxiliaryMetres: > 0 };
        var exclusiveFlow = AdjacentExclusiveLeftSaturation(approach);
        var pedestrianCapacity = uTurnFlow * pedestrian.Green / cycle;
        var green = protectedLeft.Green;
        var leftLanes = Enumerable.Range(0, approach.Lanes.Count).Where(i => approach.Lanes[i].Turns.HasFlag(SignalTurn.Left)).ToArray();
        if (uTurn == 0)
        {
            var leftCapacity = (leftFlow + exclusiveFlow) * green / cycle;
            var sharedLeft = left * leftFlow / (leftFlow + exclusiveFlow);
            var greenUTurnCapacity = left == 0 ? uTurnFlow * green / cycle :
                storage > 1e-12 && sharedLeft < leftFlow ? leftFlow * green / cycle : 0;
            var noDemandDelay = UTurnUniform(cycle, green, 0);
            var leftUniform = UTurnUniform(cycle, green, left / leftCapacity);
            SignalUTurnMovement[] auxiliaryMovements = hasAuxiliary ? [new(AuxiliaryUTurn, green, cycle, 0, 0, 0)] : [];
            return new(UTurnLeft, leftLanes.Select(i => i + 1).ToArray(), approach.Left.Total, left, green,
                leftFlow + exclusiveFlow, leftCapacity, left > 0 ? leftLanes.Sum(i => approach.Lanes[i].Queue) : 0,
                LeftDemand: sharedLeft, Uniform: leftUniform, UTurnMovements:
                [
                    new(pedestrian.Name, pedestrian.Green, cycle, pedestrianCapacity, 0, 0) { ControlDelay = 2 },
                    .. auxiliaryMovements,
                    new(protectedLeft.Name, green, cycle, greenUTurnCapacity, 0, noDemandDelay) { ControlDelay = noDemandDelay },
                    new("보호 좌회전", green, cycle, leftCapacity, left, leftUniform, SignalTurn.Left)
                        { ControlDelay = left == 0 ? noDemandDelay : null },
                ], PreAppendixCapacity: leftCapacity + greenUTurnCapacity);
        }

        var pedestrianDemand = Math.Min(uTurn * pedestrian.Cycle / cycle, pedestrianCapacity);
        var protectedDemand = uTurn - pedestrianDemand;
        var protectedCapacity = uTurnFlow * green / cycle;
        var greenRatio = protectedDemand / protectedCapacity;
        var walkDelay = UTurnUniform(pedestrian.Cycle, pedestrian.Green, pedestrianDemand / pedestrianCapacity);
        if (hasAuxiliary)
        {
            var leftCapacity = leftFlow * green / cycle;
            var auxiliaryRed = Math.Max(0, protectedLeft.Cycle - DisplayedGreen(input, approach.Direction, SignalTurn.Left));
            var capacityLimited = pedestrianDemand < uTurn * pedestrian.Cycle / cycle;
            if (capacityLimited)
            {
                auxiliaryRed += pedestrian.Cycle - cycle * pedestrianDemand / uTurn;
                walkDelay = Math.Max(0, pedestrian.Cycle - pedestrian.Green - .5 * cycle * pedestrianDemand * (1 / uTurn - 1 / uTurnFlow));
            }
            var auxiliaryDelay = Math.Max(0, auxiliaryRed - .5 * cycle * protectedDemand * (1 / uTurn - 1 / uTurnFlow));
            var weightedDelay = (walkDelay * pedestrianDemand + auxiliaryDelay * protectedDemand) / uTurn;
            // Without left demand, the auxiliary lane takes all protected U-turns and the beta omits the turning group.
            return new(UTurnLeft, [index], approach.UTurn.Total, uTurn, green, leftFlow, leftCapacity + uTurn,
                approach.Lanes[index - 1].Queue, Uniform: weightedDelay, UTurnMovements:
                [
                    new(pedestrian.Name, pedestrian.Green, pedestrian.Cycle, pedestrianDemand, pedestrianDemand, walkDelay),
                    new(AuxiliaryUTurn, green, auxiliaryRed + green, protectedDemand, protectedDemand, auxiliaryDelay),
                    new(protectedLeft.Name, green, protectedLeft.Cycle, 0, 0, 0),
                    new("보호 좌회전", green, cycle, leftCapacity, 0, UTurnUniform(cycle, green, 0), SignalTurn.Left),
                ], SharedUTurn: new("보행녹색 종료까지 도착한 수요", storage, leftFlow, uTurn, null),
                PreAppendixCapacity: (leftFlow + exclusiveFlow) * green / cycle + protectedCapacity + uTurn);
        }
        var greenDelay = UTurnUniform(protectedLeft.Cycle, green, greenRatio);
        var uniform = (walkDelay * pedestrianDemand + greenDelay * protectedDemand) / uTurn;
        var (preliminaryGreen, _) = SignalRightTurn.BetaDampedDemand(uTurn * green / cycle, protectedDemand);
        return new(UTurnLeft, [index], approach.UTurn.Total, uTurn, green, uTurnFlow, protectedCapacity + pedestrianDemand,
            approach.Lanes[index - 1].Queue, Uniform: uniform, UTurnMovements:
            [
                new(pedestrian.Name, pedestrian.Green, pedestrian.Cycle, pedestrianDemand, pedestrianDemand, walkDelay),
                new(protectedLeft.Name, green, protectedLeft.Cycle, protectedCapacity, protectedDemand, greenDelay),
                new("보호 좌회전", green, cycle, 0, 0, UTurnUniform(cycle, green, greenRatio), SignalTurn.Left),
            ], SharedUTurn: new("보행녹색 종료까지 도착한 수요", storage, leftFlow, uTurn, null),
            PreAppendixCapacity: protectedCapacity + exclusiveFlow * green / cycle + uTurn - preliminaryGreen);
    }

    private static UTurnWindow[] BetaSharedUTurnWindows(SignalInput input, SignalApproach approach)
    {
        var direction = approach.Direction;
        var through = Enumerable.Range(0, input.Stages.Count)
            .Where(index => input.Stages[index].For(direction).HasFlag(SignalTurn.Through)).ToArray();
        var left = Enumerable.Range(0, input.Stages.Count)
            .Where(index => input.Stages[index].For(direction).HasFlag(SignalTurn.Left)).ToArray();
        if (through.Length == 0 || !AdjacentUTurnAndThrough(approach) &&
            approach.Lanes.Any(lane => lane.Turns is not (UTurnLeft or SignalTurn.Through or SignalTurn.Right or ThroughRight or SignalTurn.Left)) ||
            approach.Lanes.Any(lane => lane.Turns == ThroughRight) && approach.RightTiming is null)
            throw new InvalidDataException("유·좌 공용차로의 베타 비교에 사용할 직진 현시와 차로 구성을 확인하세요. 직·우 공용차로에는 우회전 신호시간을 입력하세요.");

        var windows = PedestrianUTurnWindows(input, approach, allowKhcsCycleAdjustment: true);
        var throughStage = input.Stages[through[0]];
        var lastThroughIndex = through.Last(index => !ThroughGreenContinues(input.Stages, direction, index));
        var lastThrough = input.Stages[lastThroughIndex];
        var throughEnd = input.Stages.Take(lastThroughIndex).Sum(stage => stage.Green + stage.Yellow + stage.AllRed) +
            lastThrough.Green + lastThrough.Yellow;
        var timing = approach.UTurnTiming!;
        // The pedestrian red split uses all straight greens and the final yellow.
        // Appendix C then uses the first straight phase's green and yellow when forming the two U-turn cycles.
        var red = Math.Max(0, input.Cycle - DisplayedGreen(input, direction, SignalTurn.Through) -
            lastThrough.Yellow - timing.PedestrianGreenDuration);
        var beforeWalk = Math.Min(red, (timing.PedestrianGreenStart - throughEnd + input.Cycle) % input.Cycle);
        var afterWalk = red - beforeWalk;
        var displayedLeftGreen = left.Where(index => index != through[0]).Sum(index => input.Stages[index].Green);
        if (displayedLeftGreen == 0) displayedLeftGreen = throughStage.Green;
        var appendixLeftGreen = displayedLeftGreen - input.StartupLoss + input.Extension;
        var (walkCycle, leftCycle) = LeftTiming(input, direction, beta: true) switch
        {
            LeftWindow.Leading or LeftWindow.OverlapLeading =>
                (throughStage.Green + beforeWalk + 2 * throughStage.Yellow + timing.PedestrianGreenDuration, afterWalk - throughStage.Yellow),
            LeftWindow.Lagging or LeftWindow.OverlapLagging =>
                (beforeWalk - displayedLeftGreen + timing.PedestrianGreenDuration, afterWalk + throughStage.Green + throughStage.Yellow + displayedLeftGreen),
            _ => (throughStage.Yellow + beforeWalk + timing.PedestrianGreenDuration, afterWalk + displayedLeftGreen),
        };
        return [windows[0] with { Cycle = Math.Max(windows[0].Green, walkCycle) },
            windows[1] with { Green = appendixLeftGreen, Cycle = Math.Max(appendixLeftGreen, leftCycle) }];
    }

    private static (double GreenUTurn, double Left, bool SeparateCapacity, double Right) BetaSharedUTurnAllocation(
        double cycle, UTurnWindow walk, double green, double uTurnFlow,
        double leftFlow, double uTurn, double left, double storage, bool hasAuxiliary, double rightSeed, double rightDemand,
        Func<double, double>? predictRight)
    {
        var arrivals = uTurn * walk.Cycle / cycle;
        var capacity = uTurnFlow * walk.Green / cycle;
        if (left == 0 && hasAuxiliary) return (0, 0, false, SignalRightTurn.BetaDampedDemand(0, 0, rightSeed, rightDemand, predictRight).Second);
        var reachable = left == 0 ? double.PositiveInfinity : uTurn * (storage + 1) / (cycle * left / 3600);
        var blocked = Math.Max(0, uTurn - reachable);
        var target = hasAuxiliary || (reachable < arrivals && reachable < capacity)
            ? blocked : Math.Max(blocked, uTurn - Math.Min(arrivals, capacity));
        var assigned = hasAuxiliary ? 0 : uTurn * green / cycle;
        var noBlock = leftFlow - left > 1e-12 ? uTurn * (1 - (cycle - green) / cycle * leftFlow / (leftFlow - left)) : -1;
        if (storage > 1e-12 && noBlock >= 0 && target <= noBlock + 1e-6)
            return (0, left, true, SignalRightTurn.BetaDampedDemand(0, 0, rightSeed, rightDemand, predictRight).Second);
        if (left > 0 && uTurn - reachable <= assigned + 1e-6)
        {
            // The reformed lane drops the left movement during allocation. Appendix C later uses its surveyed demand.
            left = 0;
            target = hasAuxiliary ? 0 : Math.Max(0, uTurn - Math.Min(arrivals, capacity));
        }

        // The lane solver stops when both allocations converge.
        var (uTurnAssigned, rightAssigned) = SignalRightTurn.BetaDampedDemand(assigned, target, rightSeed, rightDemand, predictRight);
        return (uTurnAssigned, left, false, rightAssigned);
    }
}
