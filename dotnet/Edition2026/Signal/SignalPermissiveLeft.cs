namespace Khcm.Edition2026;

public sealed record SignalPermissiveLeftResult(double OpposingDemand, int OpposingLanes, double QueueClearance,
    double CriticalGap, double EffectiveGreen, double SaturationFlow, double Capacity, SignalCombinedLeftResult? Combined = null)
{
    // Gap-acceptance capacity before lane saturation and effective green corrections (equation 8-18).
    public double? PotentialCapacity { get; init; }
}
public sealed record SignalLeftMovement(string Name, double AnalysisCycle, double EffectiveGreen, double Demand,
    double Capacity, double UniformDelay)
{
    public double? IncrementalDelay { get; init; }
    public double? QueueDelay { get; init; }
    public double? ControlDelay { get; init; }
}
public sealed record SignalCombinedLeftResult(SignalLeftMovement Protected, SignalLeftMovement Permissive, bool ProtectedLeads)
{
    internal double? SharedThroughSaturation { get; init; }
    public double Green => Protected.EffectiveGreen + Permissive.EffectiveGreen;
    public double Capacity => Protected.Capacity + Permissive.Capacity;
    public double UniformDelay => Protected.Demand + Permissive.Demand > 0
        ? (Protected.Demand * Protected.UniformDelay + Permissive.Demand * Permissive.UniformDelay) /
            (Protected.Demand + Permissive.Demand) : 0;
    internal double Saturation(double cycle) => Capacity * cycle / Green;
}

public static partial class SignalAnalysis
{
    private static bool PermissiveOnLeftThrough(SignalApproach approach) => approach.PermissiveLeft &&
        approach.Lanes.Count >= 2 && approach.Lanes[0].Turns == All &&
        approach.Lanes.Skip(1).SkipLast(1).All(lane => lane.Turns == SignalTurn.Through) &&
        approach.Lanes[^1].Turns is SignalTurn.Through or ThroughRight;

    private static SignalDirection Opposite(SignalDirection direction) => Clockwise(Clockwise(direction));
    private static bool SharedPureLeft(SignalApproach approach) => approach.PermissiveLeft && approach.Lanes.All(lane => lane.Turns == All);
    private static bool MixedPureLeft(SignalApproach approach) => approach.PermissiveLeft &&
        approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All) &&
        approach.Lanes.Any(lane => lane.Turns == All) &&
        approach.Lanes.Any(lane => lane.Turns != All);

    private static bool UsesSmallMixedAllocation(SignalApproach approach) =>
        approach.Lanes is [{ Turns: SignalTurn.Left }, { Turns: All }, { Turns: SignalTurn.Through }] ||
            approach.Lanes.Count == 2 && approach.Lanes.Count(lane => lane.Turns == All) == 1 &&
            approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All);
    private static bool PermissiveWithSeparateRight(SignalApproach approach) => approach.PermissiveLeft &&
        !approach.DedicatedRightSignal && (approach.ProhibitRightOnRed || approach.RightTiming is not null) &&
        approach.Lanes[^1].Turns == SignalTurn.Right && approach.Lanes.Any(lane => lane.Turns == All) &&
        approach.Lanes.Take(approach.Lanes.Count - 1).All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All);
    private static bool PermissiveWithSharedRight(SignalApproach approach) => approach.PermissiveLeft &&
        !approach.DedicatedRightSignal && (approach.RightTiming is { StorageMetres: 0 } or
            { Geometry: { IslandMetres: > 0, AuxiliaryLaneMetres: null } } or { Geometry.AuxiliaryLaneMetres: > 0 } ||
            approach.ProhibitRightOnRed && approach.RightTiming is null) &&
        approach.Lanes is [{ Turns: All }, { Turns: SignalTurn.Through }, { Turns: ThroughRight }] or
            [{ Turns: SignalTurn.Left }, { Turns: All }, { Turns: SignalTurn.Through }, { Turns: ThroughRight }];
    private static bool SharedCombinedLeft(SignalApproach approach) => approach.CombinedLeft &&
        approach.Lanes.Any(lane => lane.Turns == All) &&
        approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through or All);

    private static bool ExclusiveCombinedLeft(SignalApproach approach, bool includeSeparateRight = false) => approach.CombinedLeft &&
        approach.Lanes.Any(lane => lane.Turns == SignalTurn.Left) &&
        approach.Lanes.Any(lane => lane.Turns == SignalTurn.Through) &&
        approach.Lanes.All(lane => lane.Turns is SignalTurn.Left or SignalTurn.Through ||
            includeSeparateRight && lane.Turns == SignalTurn.Right);

    private static bool ExclusiveCombinedUTurn(SignalApproach approach) => approach.CombinedLeft &&
        approach.UTurnTiming is not { IncludesProtectedLeft: false } && !approach.DedicatedUTurnSignal &&
        approach.Lanes.Count >= 3 && approach.Lanes[0].Turns == SignalTurn.UTurn &&
        approach.Lanes[1].Turns == SignalTurn.Left &&
        approach.Lanes.Skip(2).All(lane => lane.Turns == SignalTurn.Through);

    private static void ValidatePermissiveLeft(SignalInput input, SignalApproach approach, SignalTurn[] groups,
        bool allowExchangeOnlyPlans)
    {
        var description = DirectionName(approach.Direction);
        var exchangeShared = allowExchangeOnlyPlans && groups.Contains(All);
        if (!exchangeShared && !PermissiveOnLeftThrough(approach) && !ExclusiveCombinedLeft(approach, includeSeparateRight: true) && (approach.Lanes.Count(l => l.Turns == SignalTurn.Left) != 1 || groups.Contains(All) ||
            !groups.Any(g => g.HasFlag(SignalTurn.Through))))
            throw new InvalidDataException($"{description} 비보호 좌회전은 좌회전 전용차로 한 개와 직진 차로, 또는 좌·직 공용차로와 직진 가능한 차로를 지정하세요.");
        var other = input.Approaches.FirstOrDefault(a => a.Direction == Opposite(approach.Direction));
        bool OpposingThrough(SignalLane lane) => lane.Turns is SignalTurn.Through or ThroughRight or All;
        if (other is null || !other.Lanes.Any(OpposingThrough) ||
            other.Lanes.Any(l => l.Turns.HasFlag(SignalTurn.Through) && !OpposingThrough(l)))
            throw new InvalidDataException($"{description} 비보호 좌회전에는 대향 접근로의 직진 가능한 차로와 직진 교통량을 입력하세요.");

        if (approach.CombinedLeft)
        {
            if (approach.PermissiveLeft || approach.GreenArrival.HasValue)
                throw new InvalidDataException($"{description} 보호·비보호 겸용 좌회전은 녹색신호 도착률을 비워 둔 균일도착 조건에서 분석합니다.");
            var (protectedStages, permissiveStages) = CombinedStages(input, approach);
            if (protectedStages.Length == 0 || permissiveStages.Length == 0)
                throw new InvalidDataException($"{description} 보호 좌회전과 비보호 좌회전·직진 현시를 모두 지정하세요.");
            var manualBlocks = allowExchangeOnlyPlans ? null : ManualCombinedBlocks(input, protectedStages, permissiveStages);
            if (!allowExchangeOnlyPlans && manualBlocks is null)
                throw new InvalidDataException($"{description} 편람 부록 D의 기본 분석은 서로 맞닿은 보호·비보호 녹색 구간 한 쌍을 사용합니다. 녹색이 실제로 끊기는 현시는 KHCS 베타 비교에서 확인하세요.");
            var (protectedGreen, permissiveGreen, permissiveCycle, _) = CombinedTiming(input, approach, allowExchangeOnlyPlans);
            if (protectedGreen <= 0 || protectedGreen > input.Cycle - permissiveCycle ||
                permissiveCycle <= 0 || !allowExchangeOnlyPlans && permissiveCycle < permissiveGreen ||
                input.Stages.Where((_, i) => !permissiveStages.Contains(i)).Any(stage =>
                    stage.For(approach.Direction).HasFlag(SignalTurn.Through) || stage.For(other.Direction).HasFlag(SignalTurn.Through)) ||
                permissiveStages.Any(i => !input.Stages[i].For(other.Direction).HasFlag(SignalTurn.Through)))
            {
                if (manualBlocks is { ProtectedLeads: true } blocks && permissiveCycle < permissiveGreen &&
                    input.Stages[blocks.PermissiveEnd] is var ending &&
                    ending.Yellow + ending.AllRed < input.Extension)
                    throw new InvalidDataException($"{description} 겸용 좌회전의 {blocks.PermissiveEnd + 1}현시 황색·전적색 합은 진입신호 연장시간 {input.Extension:G}초 이상이어야 합니다.");
                throw new InvalidDataException($"{description} 겸용 좌회전의 유효시간과 양방향 직진 현시를 확인하세요.");
            }
            return;
        }

        bool SharesGreen(SignalStage stage)
        {
            var own = stage.For(approach.Direction);
            var opposing = stage.For(other.Direction);
            return own.HasFlag(SignalTurn.Left) == own.HasFlag(SignalTurn.Through) &&
                own.HasFlag(SignalTurn.Left) == opposing.HasFlag(SignalTurn.Through);
        }
        for (var i = 0; i < input.Stages.Count; i++)
            if (!SharesGreen(input.Stages[i]))
                throw new InvalidDataException($"{description} 비보호 좌회전과 양방향 직진에 같은 녹색 구간을 지정하세요. {i + 1}현시를 확인하세요.");
    }

    private static (int[] Protected, int[] Permissive) CombinedStages(SignalInput input, SignalApproach approach)
    {
        var left = Enumerable.Range(0, input.Stages.Count)
            .Where(i => input.Stages[i].For(approach.Direction).HasFlag(SignalTurn.Left)).ToArray();
        return (left.Where(i => !input.Stages[i].For(approach.Direction).HasFlag(SignalTurn.Through)).ToArray(),
            left.Where(i => input.Stages[i].For(approach.Direction).HasFlag(SignalTurn.Through)).ToArray());
    }

    private static (int PermissiveEnd, bool ProtectedLeads)? ManualCombinedBlocks(
        SignalInput input, int[] protectedStages, int[] permissiveStages)
    {
        int Next(int stage) => (stage + 1) % input.Stages.Count;
        int[] Ends(int[] stages) => stages.Where(i => input.Stages[i].AllRed > 0 || !stages.Contains(Next(i))).ToArray();
        var protectedEnds = Ends(protectedStages);
        var permissiveEnds = Ends(permissiveStages);
        if (protectedEnds.Length != 1 || permissiveEnds.Length != 1) return null;

        var protectedEnd = protectedEnds[0];
        var permissiveEnd = permissiveEnds[0];
        var leads = permissiveStages.Contains(Next(protectedEnd));
        var lags = protectedStages.Contains(Next(permissiveEnd));
        if (!leads && !lags) return null;
        return (permissiveEnd, leads && (!lags || protectedStages[0] < permissiveStages[0]));
    }

    private static double ProtectedLeftDisplay(SignalInput input, SignalDirection direction, IEnumerable<int> protectedStages)
    {
        var stages = protectedStages.ToHashSet();
        return stages.Sum(i => input.Stages[i].Green +
            (input.Stages[i].AllRed == 0 && !input.Stages[i].ShowsRedDuringYellow(direction) &&
                stages.Contains((i + 1) % input.Stages.Count) ? input.Stages[i].Yellow : 0));
    }

    // Appendix D, table 8D-1. The beta groups repeated greens and uses the first permissive yellow.
    private static (double ProtectedGreen, double PermissiveGreen, double PermissiveCycle, bool ProtectedLeads)
        CombinedTiming(SignalInput input, SignalApproach approach, bool compareKhcsBeta)
    {
        var (protectedStages, permissiveStages) = CombinedStages(input, approach);
        var protectedDisplay = ProtectedLeftDisplay(input, approach.Direction, protectedStages);
        var permissiveDisplay = DisplayedGreen(input, approach.Direction, SignalTurn.Through);
        if (!compareKhcsBeta)
        {
            // Appendix D uses displayed green and the clearance at the end of the continuous permissive block.
            var blocks = ManualCombinedBlocks(input, protectedStages, permissiveStages)
                ?? throw new InvalidDataException("편람 부록 D는 인접한 보호·비보호 녹색 구간을 한 쌍 사용합니다.");
            var lastPermissive = input.Stages[blocks.PermissiveEnd];
            var clearance = lastPermissive.Yellow + lastPermissive.AllRed;
            var analysisCycle = blocks.ProtectedLeads ? permissiveDisplay + clearance - input.Extension
                : input.Cycle - (protectedDisplay + clearance + input.Extension);
            return (protectedDisplay - input.StartupLoss + input.Extension, permissiveDisplay, analysisCycle, blocks.ProtectedLeads);
        }

        var betaClearance = input.Stages[permissiveStages[0]].Yellow;
        var leads = protectedStages[0] < permissiveStages[0];
        foreach (var i in Enumerable.Range(0, input.Stages.Count))
        {
            var next = (i + 1) % input.Stages.Count;
            if (protectedStages.Contains(i) && permissiveStages.Contains(next)) { leads = true; break; }
            if (permissiveStages.Contains(i) && protectedStages.Contains(next)) { leads = false; break; }
        }
        var permissiveCycle = leads ? permissiveDisplay + betaClearance - input.Extension
            : input.Cycle - (protectedDisplay + betaClearance + input.Extension);
        return (protectedDisplay - input.StartupLoss + input.Extension, permissiveDisplay, permissiveCycle, leads);
    }

    // Table 8-12 and equation 8-18 use the opposing through queue and gap capacity.
    private static SignalPermissiveLeftResult CalculatePermissiveLeft(SignalInput input, SignalApproach approach,
        bool compareKhcsBeta, IReadOnlyList<SignalLaneDemand>? laneAllocation = null, SignalTurn turn = SignalTurn.Left)
    {
        var opposing = input.Approaches.Single(a => a.Direction == Opposite(approach.Direction));
        var demand = opposing.Through.Equivalent(opposing.Phf);
        var (laneCount, discharge, initialQueue) = OpposingThroughDischarge(input, opposing, demand, compareKhcsBeta);
        var green = DisplayedGreen(input, opposing.Direction, SignalTurn.Through);
        var effectiveOpposing = EffectiveGreen(input, opposing.Direction, SignalTurn.Through);
        var queued = demand * (input.Cycle - effectiveOpposing) + 3600d * initialQueue;
        var clearance = demand == 0 && initialQueue == 0 ? 0 : demand < discharge ? queued / (discharge - demand) :
            compareKhcsBeta ? input.Cycle - effectiveOpposing : double.PositiveInfinity;
        var effective = Math.Max(0, green - clearance);

        var criticalGap = laneCount <= 1 ? 4.2 : 4.9;
        const double followUp = 2.5;
        var headway = demand * followUp / 3600;
        var arrivalGap = Math.Exp(-demand * criticalGap / 3600);
        // Near zero, evaluate (1 - exp(-headway)) / headway without subtracting two almost equal values.
        var gapCapacity = demand == 0 ? 2200 / 1.53 :
            !compareKhcsBeta && headway < 1e-5 ? (3600 / followUp) * arrivalGap / (1 - headway / 2 + headway * headway / 6) :
            demand * arrivalGap / (1 - Math.Exp(-headway));
        var laneSaturation = approach.Lanes.Where(lane => lane.Turns.HasFlag(turn))
            .Sum(lane => BaseSaturation(lane.Width, approach.Grade));
        var saturation = gapCapacity * laneSaturation / 2200;
        var capacity = saturation * effective / input.Cycle;
        var combined = approach.CombinedLeft && turn == SignalTurn.Left
            ? CalculateCombinedLeft(input, approach, effective, capacity, compareKhcsBeta, laneAllocation) : null;
        return new(demand, laneCount, clearance, criticalGap, effective, saturation, capacity, combined) { PotentialCapacity = gapCapacity };
    }

    private static SignalUTurnMovement[] CombinedUTurnMovements(SignalInput input, SignalApproach approach,
        SignalLane lane, double demand, SignalPermissiveLeftResult permitted, bool compareKhcsBeta)
    {
        var cycle = input.Cycle;
        var (protectedGreen, _, permissiveCycle, _) = CombinedTiming(input, approach, compareKhcsBeta);
        var protectedCapacity = BaseSaturation(lane.Width, approach.Grade) / 1.5 * protectedGreen / cycle;
        var permittedGreen = permitted.EffectiveGreen;
        if (compareKhcsBeta)
        {
            // KHCS retains the permissive capacity but allocates all U-turn arrivals to the protected movement.
            return
            [
                new("보호 좌회전 녹색 유턴", protectedGreen, cycle, protectedCapacity, demand,
                    UTurnUniform(cycle, protectedGreen, demand / protectedCapacity)),
                new("비보호 유턴", permittedGreen, permissiveCycle, permitted.Capacity, 0,
                    UTurnUniform(permissiveCycle, permittedGreen, 0)),
            ];
        }

        // Apply the single-direction, two-window allocation of section 2.7.2 and Appendix D,
        // with the protected U-turn equivalent in place of the protected left-turn equivalent.
        var (protectedMove, permittedMove) = EvaluateCombinedMovements(cycle, protectedGreen, permissiveCycle, permittedGreen,
            demand, protectedCapacity, permitted.Capacity, compareKhcsBeta: false);
        return
        [
            new("보호 좌회전 녹색 유턴", protectedGreen, protectedMove.AnalysisCycle, protectedCapacity,
                protectedMove.Demand, protectedMove.UniformDelay),
            new("비보호 유턴", permittedGreen, permittedMove.AnalysisCycle, permitted.Capacity,
                permittedMove.Demand, permittedMove.UniformDelay),
        ];
    }

    private static (int Count, double Saturation, double Queue) OpposingThroughDischarge(SignalInput input,
        SignalApproach opposing, double demand, bool compareKhcsBeta)
    {
        var dedicated = opposing.Lanes.Where(lane => lane.Turns is SignalTurn.Through or All).ToArray();
        var shared = opposing.Lanes.SingleOrDefault(lane => lane.Turns == ThroughRight);
        var count = dedicated.Length;
        if (compareKhcsBeta)
        {
            // The beta counts the arrow even when all through traffic uses another lane.
            if (shared is not null) count++;
            return (count, 2200 * count, 0);
        }

        if (dedicated.Any(lane => lane.Turns == All && lane.Queue > 0 && !lane.ThroughQueue.HasValue))
            throw new InvalidDataException($"{DirectionName(opposing.Direction)} 좌·직 공용차로의 관측 직진 초기대기를 입력하세요.");
        var saturation = dedicated.Sum(lane => BaseSaturation(lane.Width, opposing.Grade));
        var queue = dedicated.Sum(lane => lane.Turns == All ? lane.ThroughQueue.GetValueOrDefault() : lane.Queue);
        if (shared is null) return (count, saturation, queue);
        var nominal = BaseSaturation(shared.Width, opposing.Grade);
        var right = opposing.Right.Equivalent(opposing.Phf);
        SignalRightTurn.LaneUse use;
        double through, greenRight;
        if (GreenOnlySharedRightTail(opposing))
        {
            (through, greenRight) = BalanceGreenOnlySharedRight(opposing, demand, right);
            use = greenRight == 0 ? SignalRightTurn.LaneUse.ThroughOnly
                : through == 0 ? SignalRightTurn.LaneUse.RightOnly : SignalRightTurn.LaneUse.Shared;
        }
        else
            (use, through, greenRight) = AllocateThroughRight(input, opposing, demand, right, nominal, saturation, compareKhcsBeta: false);
        var direction = DirectionName(opposing.Direction);
        if (use == SignalRightTurn.LaneUse.RightOnly)
        {
            if (shared.ThroughQueue > 0)
                throw new InvalidDataException($"{direction} 직진 교통량이 배정되지 않은 공용차로에 직진 초기대기가 있습니다. 차로 이용과 교통량을 확인하세요.");
            return (count, saturation, queue);
        }
        if (greenRight == 0) return (count + 1, saturation + nominal, queue + (shared.ThroughQueue ?? shared.Queue));
        if (shared.Queue > 0 && !shared.ThroughQueue.HasValue)
            throw new InvalidDataException($"{direction} 직·우 공용차로의 초기대기를 직진·우회전으로 구분할 수 없습니다. 차로 구성에서 관측한 직진 초기대기를 입력하거나 KHCS 베타 비교를 사용하세요.");

        // The through share of the shared lane's green capacity, expressed as a saturation flow.
        return (count + 1, saturation + nominal * through / (through + 1.2 * greenRight), queue + shared.ThroughQueue.GetValueOrDefault());
    }

    private static (SignalRightTurn.LaneUse Use, double Through, double GreenRight) AllocateThroughRight(SignalInput input,
        SignalApproach approach, double through, double right, double sharedSaturation, double extraThroughSaturation, bool compareKhcsBeta,
        double maximumSharedThrough = double.PositiveInfinity, int minimumIterations = 0)
    {
        if (!approach.ProhibitRightOnRed)
            return SignalRightTurn.Allocate(input.Cycle, SignalRightTurn.GetTimes(input, approach, compareKhcsBeta), through, right,
                sharedSaturation, extraThroughSaturation, approach.RightTiming!.StorageMetres, compareKhcsBeta,
                maximumSharedThrough, out _, minimumIterations);
        var allocation = SignalRightTurn.AllocateGreenOnly(input.Cycle, EffectiveGreen(input, approach.Direction, SignalTurn.Through),
            through, right, sharedSaturation, extraThroughSaturation, approach.RightTiming?.StorageMetres ?? 0, compareKhcsBeta,
            minimumIterations);
        return maximumSharedThrough == 0 && right > 0 ? (SignalRightTurn.LaneUse.RightOnly, 0, 0) :
            (allocation.Use, Math.Min(allocation.Through, maximumSharedThrough), allocation.GreenRight);
    }

    private static SignalCombinedLeftResult CalculateCombinedLeft(SignalInput input, SignalApproach approach,
        double permissiveGreen, double permissiveCapacity, bool compareKhcsBeta, IReadOnlyList<SignalLaneDemand>? laneAllocation)
    {
        var cycle = input.Cycle;
        var (protectedGreen, _, permissiveCycle, leads) = CombinedTiming(input, approach, compareKhcsBeta);
        if (!compareKhcsBeta && laneAllocation is not null)
        {
            var leftLanes = laneAllocation.Where(lane => lane.Turns == SignalTurn.Left).ToArray();
            var totalNominal = leftLanes.Sum(lane => BaseSaturation(approach.Lanes[lane.Lane - 1].Width, approach.Grade));
            var movements = leftLanes.Select(lane =>
            {
                var nominal = BaseSaturation(approach.Lanes[lane.Lane - 1].Width, approach.Grade);
                return EvaluateCombinedMovements(cycle, protectedGreen, permissiveCycle, permissiveGreen, lane.Left,
                    nominal / LeftEquivalent(approach, lane.Lane) * protectedGreen / cycle,
                    nominal / totalNominal * permissiveCapacity, compareKhcsBeta: false);
            }).ToArray();

            // Appendix D weights uniform delay by served movement demand before applying lane-group delay terms.
            return new(CombineLeftMovements(movements.Select(pair => pair.Protected), cycle - permissiveCycle),
                CombineLeftMovements(movements.Select(pair => pair.Permissive), permissiveCycle), leads);
        }

        var demand = laneAllocation?.Sum(lane => lane.Left) ?? approach.Left.Equivalent(approach.Phf);
        double protectedCapacity;
        double? sharedThrough = null;
        double? adjustedPermissiveDemand = null;
        if (laneAllocation is null)
        {
            var index = Enumerable.Range(0, approach.Lanes.Count).Single(i => approach.Lanes[i].Turns == SignalTurn.Left);
            protectedCapacity = BaseSaturation(approach.Lanes[index].Width, approach.Grade) / LeftEquivalent(approach, index + 1) * protectedGreen / cycle;
        }
        else
        {
            var split = SplitSharedCombined(input, approach, laneAllocation, permissiveCycle, permissiveCapacity);
            adjustedPermissiveDemand = split.PermissiveDemand;
            protectedCapacity = split.ProtectedSaturation * protectedGreen / cycle;
            sharedThrough = split.ThroughSaturation;
        }

        var (protectedLeft, permissiveLeft) = EvaluateCombinedMovements(cycle, protectedGreen, permissiveCycle, permissiveGreen,
            demand, protectedCapacity, permissiveCapacity, compareKhcsBeta, adjustedPermissiveDemand);
        return new(protectedLeft, permissiveLeft, leads) { SharedThroughSaturation = sharedThrough };
    }

    private static SignalLeftMovement CombineLeftMovements(IEnumerable<SignalLeftMovement> movements, double baseCycle)
    {
        var rows = movements.ToArray();
        var demand = rows.Sum(row => row.Demand);
        var capacity = rows.Sum(row => row.Capacity);
        double Weighted(Func<SignalLeftMovement, double> value) => demand > 0
            ? rows.Sum(row => row.Demand * value(row)) / demand
            : capacity > 0 ? rows.Sum(row => row.Capacity * value(row)) / capacity : 0;
        return rows[0] with
        {
            AnalysisCycle = demand > 0 ? Weighted(row => row.AnalysisCycle) : baseCycle,
            Demand = demand,
            Capacity = capacity,
            UniformDelay = Weighted(row => row.UniformDelay),
        };
    }

    private static (SignalLeftMovement Protected, SignalLeftMovement Permissive) EvaluateCombinedMovements(double cycle,
        double protectedGreen, double permissiveCycle, double permissiveGreen, double demand, double protectedCapacity,
        double permissiveCapacity, bool compareKhcsBeta, double? adjustedPermissiveDemand = null)
    {
        var permissiveArrivals = demand * permissiveCycle / cycle;
        // In the beta, zero permissive capacity retains the time-based demand split.
        var permissiveDemand = adjustedPermissiveDemand ?? (compareKhcsBeta && permissiveCapacity == 0 ? permissiveArrivals :
            Math.Min(permissiveCapacity, permissiveArrivals));
        var protectedDemand = demand - permissiveDemand;
        var overflow = permissiveArrivals > permissiveCapacity;
        var protectedCycle = overflow && !compareKhcsBeta ? cycle * protectedDemand / demand : cycle - permissiveCycle;
        static double Uniform(double time, double green, double flow, double capacity, bool emptyZeroCapacity = false)
        {
            if (green >= time || capacity <= 0 && !emptyZeroCapacity) return 0;
            var ratio = green / time;
            return .5 * time * (1 - ratio) * (1 - ratio) / (1 - (flow == 0 ? 0 : Math.Min(1, flow / capacity)) * ratio);
        }
        // Table 8D-4 includes waiting for the unserved arrivals and extends the protected interval.
        var permissiveDelay = compareKhcsBeta && permissiveCapacity == 0 ? permissiveCycle / 2 :
            !compareKhcsBeta && overflow && permissiveDemand > 0
            ? .5 * (permissiveCycle - permissiveGreen + permissiveCycle - cycle * permissiveDemand / demand)
            : Uniform(permissiveCycle, permissiveGreen, permissiveDemand, permissiveCapacity);
        return (
            new("보호 좌회전", protectedCycle, protectedGreen, protectedDemand, protectedCapacity,
                Uniform(protectedCycle, protectedGreen, protectedDemand, protectedCapacity, compareKhcsBeta && protectedDemand == 0)),
            new("비보호 좌회전", permissiveCycle, permissiveGreen, permissiveDemand, permissiveCapacity, permissiveDelay));
    }

    private static (double PermissiveDemand, double ProtectedSaturation, double ThroughSaturation) SplitSharedCombined(
        SignalInput input, SignalApproach approach, IReadOnlyList<SignalLaneDemand> allocation, double permissiveCycle, double permissiveCapacity)
    {
        var nominal = approach.Lanes.Select(lane => BaseSaturation(lane.Width, approach.Grade)).ToArray();
        var totalSaturation = nominal.Where((_, i) => approach.Lanes[i].Turns.HasFlag(SignalTurn.Left)).Sum();
        var turning = 0d;
        var protectedSaturation = 0d;
        var throughSaturation = 0d;
        var firstLaneRetainsThroughOnly = allocation.Count == 3 && allocation[2].Left > 0 && approach.Through.IsEmpty() &&
            allocation[2].Left * permissiveCycle / input.Cycle < permissiveCapacity * nominal[2] / totalSaturation;
        for (var i = 0; i < allocation.Count; i++)
        {
            var flow = allocation[i];
            var arriving = flow.Left * permissiveCycle / input.Cycle;
            var served = permissiveCapacity > 0 ? Math.Min(arriving, permissiveCapacity * nominal[i] / totalSaturation) : arriving;
            turning += served;
            var protectedFlow = flow.Left - served;
            var equivalent = LeftEquivalent(approach, i + 1);
            var denominator = protectedFlow * equivalent + flow.Through;
            if (denominator > 0)
            {
                protectedSaturation += nominal[i] * protectedFlow / denominator;
                throughSaturation += nominal[i] * flow.Through / denominator;
            }
            else
            {
                if (flow.Turns.HasFlag(SignalTurn.Left) && !(i == 0 && firstLaneRetainsThroughOnly))
                    protectedSaturation += nominal[i] / equivalent;
                if (flow.Turns.HasFlag(SignalTurn.Through)) throughSaturation += nominal[i];
            }
        }
        return (turning, protectedSaturation, throughSaturation);
    }

    private static SignalApproachResult EvaluateBetaLeftAndThrough(SignalInput input, SignalApproach approach,
        SignalLaneGroup? right = null, bool withSharedRight = false, bool timingDisplay = false,
        double reclassifiedThroughSaturation = 0, bool blockUnservedLeft = false)
    {
        var cycle = input.Cycle;
        var left = approach.Left.Equivalent(approach.Phf);
        var through = approach.Through.Equivalent(approach.Phf);
        IReadOnlyList<SignalLaneDemand>? combinedAllocation = approach.CombinedLeft ? AllocateBetaCombinedLanes(input, approach, left, through) : null;
        if (combinedAllocation is not null)
        {
            left = combinedAllocation.Sum(lane => lane.Left);
            through = combinedAllocation.Sum(lane => lane.Through);
        }
        var result = CalculatePermissiveLeft(input, approach, compareKhcsBeta: true, combinedAllocation);
        var combined = result.Combined;
        var throughGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        var laneSaturations = approach.Lanes.Select(lane => BaseSaturation(lane.Width, approach.Grade)).ToArray();
        var mixedPure = MixedPureLeft(approach);
        var throughSaturation = combined?.SharedThroughSaturation ?? (mixedPure || withSharedRight
            ? approach.Lanes.Select((lane, index) => lane.Turns.HasFlag(SignalTurn.Through) ? laneSaturations[index] : 0).Sum()
            : laneSaturations.Sum());
        SignalLaneDemand[]? mixedAllocation = null;
        var orderedMixedAllocation = mixedPure && !UsesSmallMixedAllocation(approach);
        if (orderedMixedAllocation)
            mixedAllocation = AllocatePermissiveLanes(approach.Lanes, laneSaturations, result.SaturationFlow, left, through);
        else if (mixedPure)
        {
            var sharedIndex = approach.Lanes[0].Turns == All ? 0 : 1;
            var throughIndex = approach.Lanes.Count == 3 ? 2 : 1 - sharedIndex;
            var leftPerLane = left / approach.Lanes.Count(lane => lane.Turns.HasFlag(SignalTurn.Left));
            var sharedThrough = through;
            if (approach.Lanes.Count == 3)
            {
                // The beta first balances the two left-serving lanes, then assigns the remaining straight flow to the outer lane.
                var equivalentLeft = left > 0 ? leftPerLane * (laneSaturations[0] + laneSaturations[sharedIndex]) /
                    result.SaturationFlow : 0;
                sharedThrough = Math.Clamp(equivalentLeft * (laneSaturations[sharedIndex] / laneSaturations[0] - 1), 0, through);
            }
            else if (approach.Lanes[throughIndex].Turns == SignalTurn.Through)
            {
                // The permissive left consumes part of the shared lane's load before straight flow is balanced.
                var equivalentLeft = left > 0 ? left * laneSaturations[sharedIndex] / result.SaturationFlow : 0;
                var fraction = laneSaturations[sharedIndex] / throughSaturation;
                sharedThrough = Math.Clamp(through * fraction - equivalentLeft * (1 - fraction), 0, through);
            }
            mixedAllocation = approach.Lanes.Select((lane, index) =>
            {
                var laneLeft = lane.Turns.HasFlag(SignalTurn.Left) ? leftPerLane : 0;
                var laneThrough = index == sharedIndex ? sharedThrough : index == throughIndex ? through - sharedThrough : 0;
                var service = (laneLeft > 0 ? SignalTurn.Left : SignalTurn.None) |
                    (laneThrough > 0 ? SignalTurn.Through : SignalTurn.None);
                return new SignalLaneDemand(index + 1, service == SignalTurn.None ? lane.Turns : service, laneThrough, 0, null,
                    Left: laneLeft);
            }).ToArray();
        }
        var allocation = combinedAllocation ?? mixedAllocation;
        SignalRightResult? sharedRight = null;
        var sharedRedOnly = false;
        var promotedBay = false;
        var independentGreenCapacity = false;
        var auxiliaryReclassified = false;
        var auxiliaryRightDemand = 0d;
        var auxiliaryGeometry = approach.RightTiming?.Geometry is { AuxiliaryLaneMetres: > 0 } geometry ? geometry : null;
        if (withSharedRight)
        {
            var rightDemand = approach.Right.Equivalent(approach.Phf);
            var rightIndex = approach.Lanes.Count - 1;
            var rightSaturation = laneSaturations[rightIndex];
            double? auxiliarySaturation = auxiliaryGeometry is null ? null :
                BaseSaturation(auxiliaryGeometry.AuxiliaryLaneWidth ?? approach.Lanes[rightIndex].Width, approach.Grade);
            var storage = approach.RightTiming?.StorageMetres ?? 0;
            var times = approach.ProhibitRightOnRed ? null : SignalRightTurn.GetTimes(input, approach, compareKhcsBeta: true);
            SignalLaneDemand[] Allocate(double greenRight, bool reform) =>
                AllocatePermissiveLanes(approach.Lanes, laneSaturations, result.SaturationFlow, left, through, greenRight, reform) ??
                throw new InvalidDataException("비보호 좌회전과 우회전 공용차로의 수요를 배정할 수 없습니다.");
            var greenRight = SignalRightTurn.BetaGreenOnlyDemand(cycle, throughGreen, rightDemand, storage);
            var separateRight = false;
            var unblocked = false;
            if (times is not null && rightDemand > 0)
            {
                var initial = storage > 0 ? 0 : rightDemand * times.Green / cycle;
                double Predict(double laneThrough) => SignalRightTurn.BetaGreenRightEstimate(cycle, times,
                    laneThrough, rightDemand, storage);
                bool AllowsUnblockedRight(double laneThrough, double estimate) => storage > 0 && laneThrough < rightSaturation &&
                    estimate <= rightDemand * (1 - (cycle - times.Green) / (cycle * (1 - laneThrough / rightSaturation))) + 1e-6;
                // Check the original markings before reforming lanes with negative straight flow.
                var firstThrough = Allocate(initial, false)[rightIndex].Through;
                var prediction = Predict(firstThrough);
                unblocked = AllowsUnblockedRight(firstThrough, prediction);
                if (!unblocked)
                {
                    var secondThrough = Allocate(prediction, false)[rightIndex].Through;
                    separateRight = secondThrough <= 1e-12 ||
                        SignalRightTurn.GreenRightDemand(cycle, secondThrough, rightDemand, storage) <= initial + 1e-6;
                    if (!separateRight)
                    {
                        // The beta finalizes the no-block choice before removing
                        // negative straight shares from the allocation equations.
                        if (storage > 0) _ = Balance(reform: false);
                        if (!unblocked) greenRight = Balance(reform: true);
                    }

                    double Balance(bool reform)
                    {
                        var estimate = initial;
                        var laneThrough = Allocate(initial, reform)[rightIndex].Through;
                        var next = Predict(laneThrough);
                        if (reform && AllowsUnblockedRight(laneThrough, next)) return estimate;
                        for (var iteration = 1; iteration < 60; iteration++)
                        {
                            var previous = estimate;
                            estimate = (estimate + next) / 2;
                            laneThrough = Allocate(estimate, reform)[rightIndex].Through;
                            next = Predict(laneThrough);
                            if (AllowsUnblockedRight(laneThrough, next))
                            {
                                // A no-block check after a negative share was
                                // removed stops the solve at its current estimate.
                                unblocked = !reform;
                                return estimate;
                            }
                            if (Math.Abs(estimate - previous) <= .001 && Math.Abs(next - estimate) <= .001) break;
                        }
                        return (estimate + next) / 2;
                    }
                }
            }
            mixedAllocation = Allocate(unblocked ? 0 : greenRight, true);
            var sharedThrough = mixedAllocation[rightIndex].Through;
            if (!auxiliarySaturation.HasValue && (separateRight && (rightDemand > rightSaturation / 2 || storage > 0) ||
                times is null && sharedThrough == 0 && rightDemand > 0))
            {
                var separate = approach with { Lanes = [.. approach.Lanes.Take(rightIndex), approach.Lanes[rightIndex] with { Turns = SignalTurn.Right }] };
                var straightAndLeft = separate with { Lanes = separate.Lanes.Take(rightIndex).ToArray() };
                var reclassifiedRight = storage > 0 && times is not null
                    ? SignalRightTurn.EvaluateBetaReclassifiedRight(cycle, times, rightDemand, rightSaturation,
                        auxiliarySaturation: null, hasStorage: true) : null;
                var separateGroup = EvaluateBetaPermissiveSeparateRight(input, separate, timingDisplay, reclassifiedRight: reclassifiedRight);
                if (approach.UnassignedInitialQueue is double unassigned)
                {
                    var baseline = EvaluateBetaLeftAndThrough(input, straightAndLeft with { UnassignedInitialQueue = null }, separateGroup,
                        blockUnservedLeft: blockUnservedLeft);
                    var leftAndThrough = baseline.Groups.Where(group => group.Turns != SignalTurn.Right).ToArray();
                    var connected = baseline.LaneAllocation?.Any(lane => lane.Left > 0 && lane.Through > 0) == true;
                    var maximumSaturation = connected ? GroupSaturation(leftAndThrough.Sum(group => group.Demand),
                        leftAndThrough.Sum(group => group.Capacity)) : leftAndThrough.Max(group => GroupSaturation(group.Demand, group.Capacity));
                    if (GroupSaturation(separateGroup.Demand, separateGroup.Capacity) > maximumSaturation)
                    {
                        straightAndLeft = straightAndLeft with { UnassignedInitialQueue = null };
                        separateGroup = EvaluateBetaPermissiveSeparateRight(input, separate, timingDisplay, unassigned, reclassifiedRight);
                    }
                }
                // The original straight/right marking still contributes to the
                // progression denominator after its through capacity becomes zero.
                return EvaluateBetaLeftAndThrough(input, straightAndLeft, separateGroup,
                    reclassifiedThroughSaturation: rightSaturation / 1.2, blockUnservedLeft: blockUnservedLeft);
            }
            var otherCapacity = (throughSaturation - rightSaturation) * throughGreen / cycle;
            var otherThrough = mixedAllocation.Take(rightIndex).Sum(lane => lane.Through);
            through = otherThrough + sharedThrough;
            var rightForEvaluation = times is null && sharedThrough == 0 && auxiliarySaturation.HasValue ? greenRight : rightDemand;
            sharedRight = times is null || sharedThrough == 0
                ? SignalRightTurn.EvaluateGreenOnly(cycle, throughGreen, sharedThrough, rightForEvaluation, rightSaturation,
                    otherThrough, otherCapacity, auxiliarySaturation, compareKhcsBeta: true)
                : SignalRightTurn.EvaluateShared(cycle, times, sharedThrough, rightDemand, rightSaturation, storage,
                    compareKhcsBeta: true, otherThrough, otherCapacity, auxiliarySaturation);
            if (sharedRight.KhcsLaneGroupDemand is double assignedThroughAndRight && auxiliarySaturation.HasValue)
                auxiliaryRightDemand = Math.Max(0, sharedThrough + rightDemand - assignedThroughAndRight);
            if (times is not null && unblocked)
            {
                var straightCapacity = rightSaturation * throughGreen / cycle;
                var straightUniform = Uniform(through, otherCapacity + straightCapacity, throughGreen);
                var unblockedStraight = new SignalRightMovement("녹색 직진", throughGreen, straightCapacity, sharedThrough,
                    straightUniform, SignalTurn.Through);
                // When the solver leaves this lane with no assigned straight
                // flow, the beta keeps its capacity and reports both right flows as zero.
                // Only the bay's red capacity contributes to the upstream load.
                independentGreenCapacity = sharedThrough == 0 || auxiliarySaturation.HasValue;
                promotedBay = sharedThrough > 0 && auxiliarySaturation.HasValue;
                var rightResult = sharedThrough == 0
                    ? SignalRightTurn.EvaluateBetaUnassignedRight(cycle, times, rightSaturation, auxiliarySaturation,
                        useAuxiliaryRedCapacity: true)
                    : auxiliarySaturation is double baySaturation
                        ? SignalRightTurn.EvaluateBetaPromotedBay(cycle, times, rightDemand, baySaturation, rightSaturation)
                        : SignalRightTurn.EvaluateBetaRedOnly(cycle, times, rightDemand, rightSaturation);
                sharedRedOnly = sharedThrough > 0 && !promotedBay;
                if (sharedRedOnly)
                    sharedRight = rightResult with { Movements = [unblockedStraight, .. rightResult.Movements] };
                else
                {
                    otherCapacity += straightCapacity;
                    sharedRight = rightResult;
                }
                if (promotedBay) auxiliaryRightDemand = rightResult.Movements.Sum(move => move.Demand);
            }
            else if (times is not null && separateRight)
            {
                sharedRight = SignalRightTurn.EvaluateBetaReclassifiedRight(cycle, times, rightDemand, rightSaturation,
                    auxiliarySaturation, hasStorage: storage > 0);
                if (auxiliarySaturation.HasValue && sharedRight.KhcsLaneGroupDemand is double mainRight)
                {
                    auxiliaryReclassified = true;
                    auxiliaryRightDemand = Math.Max(0, sharedRight.Movements.Sum(move => move.Demand) - mainRight);
                }
                if (sharedThrough > 0)
                {
                    SignalLane[] reclassified = [.. approach.Lanes.Take(rightIndex), approach.Lanes[rightIndex] with { Turns = SignalTurn.Right }];
                    mixedAllocation = AllocatePermissiveLanes(reclassified, laneSaturations, result.SaturationFlow, left, through) ??
                        throw new InvalidDataException("비보호 좌회전과 재분류된 우회전 차로의 수요를 배정할 수 없습니다.");
                    through = mixedAllocation.Sum(lane => lane.Through);
                }
            }
            else if (times is not null && sharedThrough == 0)
            {
                // The ordered solve can leave the right lane without straight flow
                // after the latent-balance check. The beta displays its red capacity
                // with zero red demand, so only green capacity contributes to the load.
                sharedRight = sharedRight with
                {
                    GreenOnly = false,
                    Movements =
                    [
                        new("선행 적색 우회전", times.Early, 0, 0, 5,
                            KhcsDisplayedCapacity: rightSaturation / 2 * times.Early / cycle),
                        new("후행 적색 우회전", times.Late, 0, 0, 5,
                            KhcsDisplayedCapacity: rightSaturation / 2 * times.Late / cycle),
                        .. sharedRight.Movements,
                    ],
                };
            }
            else if (times is not null && rightDemand > 0 &&
                SignalRightTurn.GreenRightDemand(cycle, sharedThrough, rightDemand, storage) == 0)
            {
                // Red flow remains in the approach load, while the straight and
                // permissive-left movements use only their green group for d2.
                sharedRedOnly = true;
                var red = SignalRightTurn.EvaluateBetaRedOnly(cycle, times, rightDemand, rightSaturation);
                sharedRight = red with { Movements = [sharedRight.Movements[0], .. red.Movements] };
            }
            var straight = sharedRight.Movements.FirstOrDefault(move => move.Turn == SignalTurn.Through);
            throughSaturation = throughGreen > 0 ? (otherCapacity + (straight?.Capacity ?? 0)) * cycle / throughGreen : 0;
            allocation = mixedAllocation;
        }
        allocation ??= AllocatePermissiveLanes(approach.Lanes, laneSaturations, result.SaturationFlow, left, through);
        if ((SharedPureLeft(approach) || orderedMixedAllocation) && allocation is not null)
            // Small negative shares clipped by the beta can leave a residual below its normalization threshold.
            through = allocation.Sum(lane => lane.Through);
        var leftCapacity = combined?.Capacity ?? result.Capacity;
        var throughCapacity = throughSaturation * throughGreen / cycle;
        var total = left + through;
        var capacity = leftCapacity + throughCapacity;
        var sharedRightDemand = sharedRight?.Movements.Where(move => move.Turn == SignalTurn.Right).Sum(move => move.Demand) ?? 0;
        var sharedRightCapacity = sharedRight?.Movements.Where(move => move.Turn == SignalTurn.Right).Sum(move => move.Capacity) ?? 0;
        var sharedGroupRightDemand = promotedBay ? 0 : sharedRightDemand - auxiliaryRightDemand;
        var approachDemand = total + (right?.Demand ?? sharedRightDemand);
        var approachCapacity = capacity + (right?.Capacity ?? sharedRightCapacity);
        // Diversions stay in the reported approach demand and are excluded
        // from the beta's upstream saturation unless the bay has its own group.
        var upstreamDemand = promotedBay ? approachDemand : approachDemand - auxiliaryRightDemand;
        var variation = 1 - .91 * Math.Pow(approachCapacity > 0 ? Math.Min(1, upstreamDemand / approachCapacity) : 1, 2.68);
        var laneCount = approach.Lanes.Count;
        var delayLanes = combinedAllocation?.Count(lane => !lane.ExcludedFromDelay) ?? laneCount;
        var separatesDirections = combinedAllocation is not null && (laneCount >= 3 || approach.Lanes.Any(lane => lane.Turns != All)) &&
            !combinedAllocation.Any(lane => lane.Left > 0 && lane.Through > 0);
        var shared = left > 0 && through > 0 && !separatesDirections &&
            (mixedAllocation is null || mixedAllocation.Any(lane => lane.Left > 0 && lane.Through > 0));
        var rightSharesThrough = sharedRight?.Movements[0].Turn == SignalTurn.Through;
        var greenConnected = rightSharesThrough && !sharedRedOnly;
        var isExclusive = ExclusiveCombinedLeft(approach);
        var hasLaneQueues = isExclusive && approach.Lanes.Any(lane => lane.Queue > 0);
        var initialQueue = approach.UnassignedInitialQueue ?? approach.Lanes.Sum(lane => lane.Queue);
        var leftOwnsQueue = through == 0 || left > 0 && left * throughCapacity > through * leftCapacity;
        var rightOwnsQueue = false;
        if (withSharedRight && approach.UnassignedInitialQueue.HasValue)
        {
            var leftSaturation = shared ? GroupSaturation(total, capacity) : GroupSaturation(left, leftCapacity);
            var throughSaturationForQueue = shared ? leftSaturation : GroupSaturation(through, throughCapacity);
            if (greenConnected && !shared)
                leftOwnsQueue = leftSaturation > GroupSaturation(through + sharedGroupRightDemand, throughCapacity + sharedRightCapacity);
            else if (!greenConnected)
                rightOwnsQueue = GroupSaturation(sharedRightDemand, sharedRightCapacity) >
                    Math.Max(leftSaturation, throughSaturationForQueue);
        }
        var throughProgression = 1d;
        var progressionSaturation = throughSaturation + reclassifiedThroughSaturation;
        // Green-right capacity for an independent bay or an unused island lane
        // does not enter the straight-movement progression denominator.
        if (sharedRight is not null && throughGreen > 0 && !independentGreenCapacity)
            progressionSaturation += sharedRight.Movements[^1].Capacity * cycle / throughGreen;

        double StraightProgression(double x, double uniform)
        {
            var straight = new CapacityRow(SignalTurn.Through, [], approach.Through.Total, through, throughGreen,
                progressionSaturation, throughCapacity, 0);
            return BetaProgression(input, approach, straight, x, uniform);
        }

        (double Incremental, double Queue, double Delay) Delay(SignalTurn turn, double demand, double movementCapacity, double green, double uniform)
        {
            // Straight vehicles connect the left/straight and straight/right groups
            // when both shared lanes serve their marked movements.
            var sharesRight = greenConnected && (shared || turn is SignalTurn.Through or SignalTurn.Right);
            var groupDemand = sharesRight ? (shared ? total : through) + sharedGroupRightDemand : shared ? total : demand;
            var groupCapacity = sharesRight ? (shared ? capacity : throughCapacity) + sharedRightCapacity :
                shared ? capacity : movementCapacity;
            var x = groupCapacity > 0 ? groupDemand / groupCapacity : 0;
            var adjusted = uniform;
            if (turn == SignalTurn.Through && approach.GreenArrival.HasValue)
            {
                // The beta's progression denominator includes the full green
                // saturation before capacity is split between straight and right.
                throughProgression = StraightProgression(x, uniform);
                adjusted *= x < 1 ? throughProgression : 1 - (1 - throughProgression) * x;
            }
            else if (turn == SignalTurn.Right && greenConnected)
                adjusted *= x < 1 ? throughProgression : 1 - (1 - throughProgression) * x;
            // An opposing queue that consumes the whole green leaves no service for
            // permissive left traffic, even if the straight/right lane group still has capacity.
            if (blockUnservedLeft && turn == SignalTurn.Left && demand > 0 && movementCapacity == 0)
                return (double.PositiveInfinity, 0, double.PositiveInfinity);
            if (demand == 0 || !shared && movementCapacity == 0) return (0, 0, adjusted);
            bool UsesGroup(SignalLaneDemand lane) => separatesDirections
                ? (turn == SignalTurn.Left ? lane.Left > 0 : lane.Through > 0)
                : !lane.ExcludedFromDelay;
            var delayLaneCount = separatesDirections ? combinedAllocation!.Count(UsesGroup) : delayLanes;
            // Only the approach-level queue is assigned to the more saturated group.
            var queue = hasLaneQueues
                ? combinedAllocation!.Where(UsesGroup).Sum(lane => approach.Lanes[lane.Lane - 1].Queue)
                : !separatesDirections || (turn == SignalTurn.Left) == leftOwnsQueue ? initialQueue * delayLaneCount : 0;
            if (mixedAllocation is not null)
            {
                var active = mixedAllocation.Where(lane => shared ? lane.Left + lane.Through > 0 :
                    turn == SignalTurn.Left ? lane.Left > 0 : lane.Through > 0).ToArray();
                delayLaneCount = active.Length;
                queue = active.Sum(lane => approach.Lanes[lane.Lane - 1].Queue);
                // The beta repeats the approach total on each active lane of the group it assigns the queue to.
                if (approach.UnassignedInitialQueue is double approachQueue)
                    queue = !rightOwnsQueue && (shared || (turn == SignalTurn.Left) == leftOwnsQueue) ? approachQueue * delayLaneCount : 0;
            }
            var difference = x - 1;
            var incremental = 900 * Period * (difference + Math.Sqrt(difference * difference + 4 * variation * x * delayLaneCount / (groupCapacity * Period)));
            if (queue == 0) return (incremental, 0, Math.Max(0, adjusted + incremental));
            var fraction = x < 1 ? Math.Min(1, queue / (groupCapacity - groupDemand) / Period) : 1;
            var excess = 1800 * (queue / groupCapacity * fraction + Math.Max(0, queue / groupCapacity + difference * Period));
            var delay = x < 1 ? fraction * ((cycle - green) / 2 + adjusted - uniform) +
                (1 - fraction) * (adjusted + incremental) + excess : adjusted + excess;
            return (incremental, excess, Math.Max(0, delay));
        }

        double Uniform(double demand, double movementCapacity, double green)
        {
            var ratio = green / cycle;
            if (ratio >= 1) return 0;
            var x = demand == 0 ? 0 : movementCapacity > 0 ? Math.Min(1, demand / movementCapacity) : 1;
            return .5 * cycle * Math.Pow(1 - ratio, 2) / (1 - x * ratio);
        }

        var throughUniform = Uniform(through, throughCapacity, throughGreen);
        if (through > 0 && sharedRight?.Movements[0] is { Turn: SignalTurn.Through } sharedStraight)
            throughUniform += (sharedStraight.UniformDelay - throughUniform) * sharedStraight.Demand / through;
        var throughDelay = Delay(SignalTurn.Through, through, throughCapacity, throughGreen, throughUniform);
        var leftUniform = combined?.UniformDelay ?? Uniform(left, leftCapacity, result.EffectiveGreen);
        var leftGreen = combined?.Green ?? result.EffectiveGreen;
        var leftDelay = Delay(SignalTurn.Left, left, leftCapacity, leftGreen, leftUniform);
        var queuedWithoutDemand = total == 0 && !hasLaneQueues && initialQueue > 0;
        var queuedThrough = queuedWithoutDemand && approach.Lanes[0].Turns == SignalTurn.Through;
        if (queuedThrough) throughDelay.Delay = (cycle - throughGreen) / 2;
        if (queuedWithoutDemand && !queuedThrough) leftDelay.Delay = (cycle - leftGreen) / 2;
        if (combined is not null)
        {
            SignalLeftMovement WithDelay(SignalLeftMovement movement)
            {
                var delay = Delay(SignalTurn.Left, left, leftCapacity, movement.EffectiveGreen, movement.UniformDelay);
                if (queuedWithoutDemand && !queuedThrough) delay.Delay = (cycle - movement.EffectiveGreen) / 2;
                return movement with { IncrementalDelay = delay.Incremental, QueueDelay = delay.Queue, ControlDelay = delay.Delay };
            }

            var protectedLeft = WithDelay(combined.Protected);
            var permittedLeft = WithDelay(combined.Permissive);
            if (left > 0)
                leftDelay.Delay = (protectedLeft.Demand * protectedLeft.ControlDelay!.Value +
                    permittedLeft.Demand * permittedLeft.ControlDelay!.Value) / left;
            result = result with { Combined = combined with { Protected = protectedLeft, Permissive = permittedLeft } };
        }

        var lanes = Enumerable.Range(1, laneCount).ToArray();
        int[] LanesFor(SignalTurn turn) => isExclusive || mixedPure || withSharedRight
            ? lanes.Where(number => approach.Lanes[number - 1].Turns.HasFlag(turn)).ToArray() : lanes;
        SignalLaneGroup[] groups =
        [
            new(SignalTurn.Left, LanesFor(SignalTurn.Left), approach.Left.Total, left, leftGreen, combined?.Saturation(cycle) ?? result.SaturationFlow,
                leftCapacity, left > 0 ? left / leftCapacity : 0, leftUniform, leftDelay.Incremental, leftDelay.Queue,
                leftDelay.Delay, left > 0 ? Los(leftDelay.Delay) : null),
            new(SignalTurn.Through, LanesFor(SignalTurn.Through), approach.Through.Total, through, throughGreen, throughSaturation,
                throughCapacity, through > 0 ? through / throughCapacity : 0, throughUniform, throughDelay.Incremental, throughDelay.Queue,
                throughDelay.Delay, through > 0 ? Los(throughDelay.Delay) : null, throughProgression),
        ];
        if (right is not null)
        {
            groups = [.. groups, right];
            allocation = [.. allocation ?? [], new(right.Lanes[0], SignalTurn.Right, 0, right.Demand, null)];
        }
        else if (sharedRight is not null)
        {
            var rightMovements = sharedRight.Movements.Where(move => move.Turn == SignalTurn.Right).ToArray();
            var green = rightMovements[^1];
            var rightIncremental = greenConnected ? throughDelay.Incremental : 0;
            var rightQueue = greenConnected ? throughDelay.Queue : 0;
            var independentQueue = 0d;
            var independentDemand = promotedBay ? sharedRightDemand : sharedGroupRightDemand;
            if (greenConnected)
                rightMovements[^1] = green with { AccessDelay = Delay(SignalTurn.Right, green.Demand,
                    green.Capacity, green.EffectiveGreen, green.UniformDelay).Delay, ProgressionFactor = throughProgression };
            else
            {
                independentQueue = green.Demand == 0 ? 0 : approach.UnassignedInitialQueue is double totalQueue
                    ? rightOwnsQueue ? totalQueue : 0 : promotedBay ? auxiliaryGeometry!.AuxiliaryInitialQueue : approach.Lanes[^1].Queue;
                // With the straight/right lane in use and every right turn on red,
                // the beta still reports the empty green movement's adjusted delay.
                var factor = promotedBay ? throughProgression : sharedRedOnly ? StraightProgression(1, green.UniformDelay) : 1;
                var queueEffect = IndependentRightQueue(independentDemand, sharedRightCapacity, independentQueue,
                    cycle, throughGreen, green.UniformDelay, progression: factor);
                if (green.Demand > 0)
                    rightIncremental = 1800 * Period * Math.Max(0, GroupSaturation(independentDemand, sharedRightCapacity) - 1);
                rightQueue = queueEffect.QueueDelay;
                rightMovements[^1] = green with { AccessDelay = queueEffect.Delay, ProgressionFactor = factor };
            }
            for (var i = 0; i < rightMovements.Length - 1; i++)
                rightMovements[i] = rightMovements[i] with { AccessDelay = rightMovements[i].UniformDelay + throughDelay.Incremental };
            var rightUniform = sharedRightDemand > 0 ? rightMovements.Sum(move => move.Demand * move.UniformDelay) / sharedRightDemand : 0;
            var rightDelay = sharedRightDemand > 0 ? rightMovements.Sum(move => move.Demand * move.AccessDelay!.Value) / sharedRightDemand : 0;
            if (timingDisplay && !sharedRight.GreenOnly && sharedRightDemand > 0)
            {
                // The optimization preview pools red and green right-turn uniform
                // delay before applying the queue clearance and delay adjustments.
                // After reclassification the main lane's red split supplies this
                // average, since the auxiliary lane has no early/late split.
                var previewUniform = auxiliaryReclassified && independentDemand > 0
                    ? (rightMovements.Take(2).Sum(move => move.Demand * move.UniformDelay) + green.Demand * green.UniformDelay) / independentDemand
                    : rightUniform;
                rightDelay = greenConnected
                    ? Delay(SignalTurn.Right, sharedRightDemand, sharedRightCapacity, throughGreen, rightUniform).Delay -
                        rightQueue * (sharedRightDemand - green.Demand) / sharedRightDemand
                    : IndependentRightQueue(independentDemand, sharedRightCapacity, independentQueue, cycle,
                        throughGreen, previewUniform, green.Demand / sharedRightDemand,
                        progression: rightMovements[^1].ProgressionFactor).Delay;
            }
            int[] rightLanes = auxiliaryGeometry is null ? [laneCount] : [laneCount, laneCount + 1];
            var rightGreen = rightMovements.Sum(move => move.EffectiveGreen);
            if (auxiliaryReclassified) rightGreen -= rightMovements[^2].EffectiveGreen;
            right = new(SignalTurn.Right, rightLanes, approach.Right.Total, sharedRightDemand, rightGreen,
                throughGreen > 0 ? green.Capacity * cycle / throughGreen : 0,
                sharedRightCapacity, sharedRightCapacity > 0 ? sharedRightDemand / sharedRightCapacity : 0,
                rightUniform, rightIncremental, rightQueue, rightDelay, sharedRightDemand > 0 ? Los(rightDelay) : null,
                rightMovements[^1].ProgressionFactor, RightTurn: WithBetaRightDelayComponents(sharedRight, rightMovements,
                    rightIncremental, rightQueue, throughDelay.Incremental));
            groups = [.. groups, right];
            mixedAllocation![laneCount - 1] = mixedAllocation[laneCount - 1] with { Right = sharedRightDemand - auxiliaryRightDemand };
            if (auxiliaryGeometry is not null)
                allocation = [.. mixedAllocation, new(laneCount + 1, SignalTurn.Right, 0, auxiliaryRightDemand, null)];
        }
        var average = approachDemand > 0 ? (left * leftDelay.Delay + through * throughDelay.Delay +
            (right is null ? 0 : right.Demand * right.Delay)) / approachDemand : 0;
        var evaluated = new SignalApproachResult(approach.Direction, approach.Name, approach.Left.Total + approach.Through.Total + (right?.Volume ?? 0),
            approachDemand, approachCapacity,
            average, Los(average), groups, allocation, PermissiveLeft: result);
        if (!PermissiveOnLeftThrough(approach) || !greenConnected || right is null || auxiliaryGeometry is not null || mixedAllocation is null)
            return evaluated;

        evaluated = evaluated with { ReportSharedThrough = sharedRight?.Movements.FirstOrDefault(move => move.Turn == SignalTurn.Through) };
        // Straight traffic shares the delay group when it is assigned to the left/straight lane.
        // Use the assigned traffic for the split case, since lane markings alone include both movements.
        if (shared)
            return evaluated with { ReportDelayGroups = [ReportGroup(lanes, Lanes,
                groups[0].Volume + groups[1].Volume + right.Volume, approachDemand, approachCapacity)] };
        if (mixedAllocation[0] is { Left: > 0, Through: 0 } && mixedAllocation.Skip(1).All(lane => lane.Left == 0))
            return evaluated with { ReportDelayGroups = [groups[0], ReportGroup(lanes[1..], ThroughRight,
                groups[1].Volume + right.Volume, through + sharedGroupRightDemand, throughCapacity + sharedRightCapacity)] };
        return evaluated;

        SignalLaneGroup ReportGroup(int[] members, SignalTurn turns, double volume, double demand, double supply) =>
            groups[1] with { Lanes = members, Turns = turns, Volume = volume, Demand = demand, Capacity = supply,
                Saturation = GroupSaturation(demand, supply) };
    }

    private static double GroupSaturation(double demand, double capacity) =>
        capacity > 0 ? demand / capacity : demand > 0 ? double.PositiveInfinity : 0;

    private static SignalRightResult WithBetaRightDelayComponents(SignalRightResult right, SignalRightMovement[] movements,
        double greenIncremental, double greenQueueDelay, double redIncremental)
    {
        var green = movements[^1];
        SignalRightDelayComponents? red = null;
        if (movements.Length > 1)
        {
            const double stopDelay = 5;
            var redTime = movements[0].EffectiveGreen;
            var redUniform = stopDelay;
            if (movements.Length > 2)
            {
                // The first two red rows are consecutive windows. Any auxiliary
                // red row runs in parallel and does not add to this duration.
                var late = movements[1];
                redTime += late.EffectiveGreen;
                if (late.Demand > 0)
                    // KHCS reports the late-window adjustment to the stop delay.
                    redUniform = late.UniformDelay - stopDelay;
            }
            red = new(redTime, redUniform, redIncremental, 0);
        }
        return right with
        {
            Movements = movements,
            KhcsGreenDelay = new(green.EffectiveGreen, green.UniformDelay, greenIncremental, greenQueueDelay),
            KhcsRedDelay = red,
        };
    }

    private static (double Delay, double QueueDelay) IndependentRightQueue(double demand, double capacity, double queue,
        double cycle, double green, double uniform, double queueDelayWeight = 1, double progression = 1)
    {
        var x = GroupSaturation(demand, capacity);
        if (capacity <= 0) return (demand > 0 ? double.PositiveInfinity : uniform * progression, 0);
        var adjusted = uniform * (x < 1 ? progression : 1 - (1 - progression) * x);
        if (queue <= 0) return (Math.Max(0, adjusted + 1800 * Period * Math.Max(0, x - 1)), 0);
        var fraction = x < 1 ? Math.Min(1, queue / (capacity - demand) / Period) : 1;
        var queueDelay = 1800 * (queue / capacity * fraction + Math.Max(0, queue / capacity + (x - 1) * Period));
        var delay = (x < 1 ? fraction * (cycle - green) / 2 + adjusted - fraction * uniform : adjusted) + queueDelay * queueDelayWeight;
        return (Math.Max(0, delay), queueDelay);
    }

    private static SignalLaneGroup EvaluateBetaPermissiveSeparateRight(SignalInput input, SignalApproach approach, bool timingDisplay,
        double? assignedQueue = null, SignalRightResult? reclassifiedRight = null)
    {
        var lane = approach.Lanes[^1];
        var saturation = BaseSaturation(lane.Width, approach.Grade);
        var cycle = input.Cycle;
        var demand = approach.Right.Equivalent(approach.Phf);
        var throughGreen = EffectiveGreen(input, approach.Direction, SignalTurn.Through);
        var green = approach.DedicatedRightSignal
            ? (approach.KhcsRightSignalGreen ?? DisplayedGreen(input, approach.Direction, SignalTurn.Right)) -
                input.StartupLoss + input.Extension : throughGreen;
        // The beta starts the right-turn iterations from the through green in both green-only cases.
        var right = reclassifiedRight ?? (approach.DedicatedRightSignal || approach.ProhibitRightOnRed
            ? SignalRightTurn.EvaluateGreenOnly(cycle, green, 0, SignalRightTurn.BetaGreenOnlyDemand(cycle, throughGreen, demand, 0),
                saturation, 0, 0, null, compareKhcsBeta: true)
            : SignalRightTurn.Evaluate(cycle, SignalRightTurn.GetTimes(input, approach, compareKhcsBeta: true), demand,
                saturation / 2, saturation / 1.2));
        demand = right.Movements.Sum(move => move.Demand);
        var capacity = right.Capacity;
        var uniform = right.UniformDelay;
        var x = demand / capacity;
        var incremental = 1800 * Period * Math.Max(0, x - 1);
        var queue = demand > 0 ? assignedQueue ?? lane.Queue : 0;
        var queueFraction = queue == 0 ? 0 : x < 1 ? Math.Min(1, queue / (capacity - demand) / Period) : 1;
        var queueDelay = queue == 0 ? 0 : 1800 * (queue / capacity * queueFraction +
            Math.Max(0, queue / capacity + (x - 1) * Period));
        double GreenDelay(double delay, double queueContribution)
        {
            if (queue == 0) return delay + incremental;
            if (x >= 1) return delay + queueContribution;
            return queueFraction * (cycle - green) / 2 + (1 - queueFraction) * delay + queueContribution;
        }
        var movements = right.Movements.ToArray();
        for (var i = 0; i < movements.Length - 1; i++)
            movements[i] = movements[i] with { AccessDelay = movements[i].UniformDelay + incremental };
        var greenMovement = movements[^1];
        movements[^1] = greenMovement with { AccessDelay = GreenDelay(greenMovement.UniformDelay, queueDelay) };
        var delay = demand == 0 ? uniform : timingDisplay && !right.GreenOnly
            ? GreenDelay(uniform, queueDelay * greenMovement.Demand / demand)
            : movements.Sum(move => move.Demand * move.AccessDelay!.Value) / demand;
        return new(SignalTurn.Right, [approach.Lanes.Count], approach.Right.Total, demand, movements.Sum(move => move.EffectiveGreen),
            saturation / 1.2, capacity, x, uniform, incremental, queueDelay, delay, demand > 0 ? Los(delay) : null, 1,
            WithBetaRightDelayComponents(right, movements, incremental, queueDelay, incremental));
    }

    private static IReadOnlyList<SignalLaneDemand> AllocateBetaCombinedLanes(SignalInput input, SignalApproach approach, double left, double through)
    {
        if (approach.Lanes.Any(lane => lane.Turns != All))
            return BalanceLeftAndThroughLanes(approach);
        if (approach.Lanes.Count == 1) return [new(1, All, through, 0, null, Left: left)];
        if (approach.Lanes.Count == 2) return AllocateBetaMultipleSharedLanes(input, approach);
        if (left == 0 || through == 0)
        {
            if (approach.Lanes.Count >= 4 && left + through > 0)
                return BalanceLeftAndThroughLanes(approach);
            var last = left > 0 ? SignalTurn.Left : through > 0 ? SignalTurn.Through : All;
            return [.. Enumerable.Range(1, approach.Lanes.Count - 1).Select(index => new SignalLaneDemand(index, All, 0, 0, null)),
                new(approach.Lanes.Count, last, through, 0, null, Left: left)];
        }

        if (approach.Lanes.Count >= 4) return AllocateBetaCombinedPairs(input, approach, left, through);

        // The first pair balances a through lane against a left lane. The third absorbs the remaining flow.
        var lanes = approach.Lanes;
        var assigned = approach with
        {
            Lanes = [lanes[0] with { Turns = SignalTurn.Through }, lanes[1] with { Turns = SignalTurn.Left }, lanes[2]],
        };
        var allocation = AllocateLeftAndThrough(input, assigned, compareKhcsBeta: true);
        if (allocation[2].Turns == All) return allocation;
        var first = BaseSaturation(lanes[0].Width, approach.Grade);
        var second = BaseSaturation(lanes[1].Width, approach.Grade) / LeftEquivalent(approach, 2);
        var firstThrough = Math.Min(through, left * first / second);
        var secondLeft = Math.Min(left, through * second / first);
        return [new(1, SignalTurn.Through, firstThrough, 0, null), new(2, SignalTurn.Left, 0, 0, null, Left: secondLeft),
            new(3, allocation[2].Turns, through - firstThrough, 0, null, Left: left - secondLeft)];
    }

    private static SignalLaneDemand[] BalanceLeftAndThroughLanes(SignalApproach approach)
    {
        const double demandTolerance = .5;
        const int maxReformations = 6;
        var markings = approach.Lanes.Select(lane => lane.Turns).ToArray();
        var laneCount = markings.Length;
        var weights = approach.Lanes.Select((lane, index) =>
        {
            var widthFactor = LaneWidthFactor(lane.Width);
            return (Left: LeftEquivalent(approach, index + 1) / widthFactor, Through: 1 / widthFactor);
        }).ToArray();
        var leftDemand = BetaEquivalentDemand(approach.Left, approach.Phf);
        var throughDemand = BetaEquivalentDemand(approach.Through, approach.Phf);
        var movements = new[] { SignalTurn.Left, SignalTurn.Through };
        var variables = Enumerable.Range(0, laneCount)
            .SelectMany(lane => movements.Where(turn => markings[lane].HasFlag(turn)).Select(turn => (Lane: lane, Turn: turn))).ToList();
        double[] solution;
        for (var pass = 0; ; pass++)
        {
            // Balance consecutive lane loads subject to the observed totals for both movements.
            var equations = new List<double[]>();
            foreach (var turn in movements)
            {
                if (!variables.Any(variable => variable.Turn == turn)) continue;
                equations.Add([.. variables.Select(variable => variable.Turn == turn ? 1d : 0d),
                    turn == SignalTurn.Left ? leftDemand : throughDemand]);
            }
            var throughLanes = variables.Where(variable => variable.Turn == SignalTurn.Through)
                .Select(variable => variable.Lane).ToHashSet();
            for (var lane = 0; lane < laneCount - 1 && equations.Count < variables.Count; lane++)
            {
                // Permissive left continues to link adjacent lanes when protected left is removed.
                if (!(markings[lane] & markings[lane + 1]).HasFlag(SignalTurn.Left) &&
                    !(throughLanes.Contains(lane) && throughLanes.Contains(lane + 1))) continue;
                var row = new double[variables.Count + 1];
                for (var column = 0; column < variables.Count; column++)
                {
                    var (index, turn) = variables[column];
                    var weight = turn == SignalTurn.Left ? weights[index].Left : weights[index].Through;
                    if (index == lane) row[column] = weight;
                    else if (index == lane + 1) row[column] = -weight;
                }
                equations.Add(row);
            }
            // Extra degrees of freedom use the variable order of the comparison model.
            while (equations.Count < variables.Count)
            {
                var row = new double[variables.Count + 1];
                row[equations.Count] = 1;
                equations.Add(row);
            }
            solution = SolveOrderedLaneEquations(equations.ToArray());
            if (pass == maxReformations) break;
            var rejected = variables.Where((_, index) => solution[index] < -demandTolerance).ToHashSet();
            if (rejected.Count == 0) break;
            variables.RemoveAll(rejected.Contains);
        }

        var left = new double[laneCount];
        var through = new double[laneCount];
        for (var i = 0; i < variables.Count; i++)
        {
            var (lane, turn) = variables[i];
            (turn == SignalTurn.Left ? left : through)[lane] = Math.Max(0, solution[i]);
        }
        Normalize(left, leftDemand);
        Normalize(through, throughDemand);
        return Enumerable.Range(0, laneCount).Select(lane =>
        {
            var turns = (left[lane] > 0 ? SignalTurn.Left : SignalTurn.None) |
                (through[lane] > 0 ? SignalTurn.Through : SignalTurn.None);
            return new SignalLaneDemand(lane + 1, turns == SignalTurn.None ? markings[lane] : turns, through[lane], 0, null, Left: left[lane])
            {
                ExcludedFromDelay = turns == SignalTurn.None,
            };
        }).ToArray();

        static void Normalize(double[] flow, double observed)
        {
            var assigned = flow.Sum(value => value);
            if (assigned <= demandTolerance || Math.Abs(assigned - observed) <= demandTolerance) return;
            var scale = observed / assigned;
            for (var lane = 0; lane < flow.Length; lane++) flow[lane] *= scale;
        }
    }

    private static double BetaEquivalentDemand(SignalVolume volume, double phf) => volume.Total > 0
        ? volume.Total / phf * (1 + (volume.Heavy + volume.Buses) / volume.Total * .8)
        : 0;

    private static IReadOnlyList<SignalLaneDemand> AllocateBetaCombinedPairs(SignalInput input, SignalApproach approach,
        double left, double through)
    {
        var lanes = approach.Lanes;
        var nominal = lanes.Select(lane => BaseSaturation(lane.Width, approach.Grade)).ToArray();
        var leftFlow = nominal.Select((saturation, i) => saturation / LeftEquivalent(approach, i + 1)).ToArray();
        var markings = lanes.Select((_, index) => index % 2 == 0 ? SignalTurn.Through : SignalTurn.Left).ToArray();
        var throughSaturation = nominal.Where((_, index) => markings[index] == SignalTurn.Through).Sum();
        var leftSaturation = leftFlow.Where((_, index) => markings[index] == SignalTurn.Left).Sum();
        var last = lanes.Count - 1;
        if (lanes.Count > 6)
        {
            // The first two pairs stay fixed. Test each possible shared lane and the following left lane.
            Array.Fill(markings, SignalTurn.Through, 4, lanes.Count - 4);
            for (var pivot = 4; pivot <= last; pivot++)
            {
                var count = Math.Min(lanes.Count, pivot + 2);
                var candidate = approach with { Lanes = lanes.Take(count).Select((lane, index) => lane with
                    { Turns = index == pivot ? All : index > pivot ? SignalTurn.Left : markings[index] }).ToArray() };
                var assigned = AllocateLeftAndThrough(input, candidate, compareKhcsBeta: true);
                if (assigned[pivot].Turns == All)
                {
                    for (var index = count; index < lanes.Count; index++)
                        assigned.Add(new(index + 1, All, 0, 0, null) { ExcludedFromDelay = true });
                    return assigned;
                }
                if (assigned[pivot].Turns == SignalTurn.Left)
                    markings[pivot] = SignalTurn.Left;
            }
        }
        var throughDominates = through / throughSaturation >= left / leftSaturation;
        var shared = lanes.Count > 6 || lanes.Count % 2 != 0 || throughDominates ? last : last - 1;
        markings[shared] = All;
        var trial = approach with { Lanes = lanes.Select((lane, index) => lane with { Turns = markings[index] }).ToArray() };
        var allocation = AllocateLeftAndThrough(input, trial, compareKhcsBeta: true);
        var remainingTurn = allocation[shared].Turns;
        if (remainingTurn == All) return allocation;

        // Balance the leading lanes against the smaller movement and assign the surplus to the final lane.
        markings[shared] = remainingTurn;
        var leftIsSmaller = remainingTurn == SignalTurn.Through;
        var smallerTurn = leftIsSmaller ? SignalTurn.Left : SignalTurn.Through;
        var smallerSaturation = Enumerable.Range(0, last).Where(index => markings[index] == smallerTurn)
            .Sum(index => leftIsSmaller ? leftFlow[index] : nominal[index]);
        var load = (leftIsSmaller ? left : through) / smallerSaturation;
        var balanced = Enumerable.Range(0, last).Select(index => new SignalLaneDemand(index + 1, markings[index],
            markings[index] == SignalTurn.Through ? nominal[index] * load : 0, 0, null,
            Left: markings[index] == SignalTurn.Left ? leftFlow[index] * load : 0)).ToList();
        balanced.Add(new(last + 1, remainingTurn, leftIsSmaller ? through - balanced.Sum(lane => lane.Through) : 0, 0, null,
            Left: leftIsSmaller ? 0 : left - balanced.Sum(lane => lane.Left)));
        return balanced;
    }

    private static SignalLaneDemand[]? AllocatePermissiveLanes(IReadOnlyList<SignalLane> lanes, double[] laneSaturations,
        double leftSaturation, double left, double through, double right = 0, bool reform = true)
    {
        var leftLanes = lanes.Select(lane => lane.Turns.HasFlag(SignalTurn.Left)).ToArray();
        var leftPerLane = left / leftLanes.Count(value => value);
        var throughByLane = new double[lanes.Count];
        if (through > 0)
        {
            var leftLaneSaturation = laneSaturations.Where((_, index) => leftLanes[index]).Sum();
            var equivalentLeft = left == 0 ? 0 : leftPerLane * leftLaneSaturation / leftSaturation;
            var eligible = Enumerable.Range(0, lanes.Count).Where(index => lanes[index].Turns.HasFlag(SignalTurn.Through)).ToArray();
            var inverseWidths = lanes.Select(lane => 1 / LaneWidthFactor(lane.Width)).ToArray();
            if (lanes.All(lane => lane.Turns == All))
            {
                var loading = (through + lanes.Count * equivalentLeft) / leftLaneSaturation;
                throughByLane = laneSaturations.Select(saturation => saturation * loading - equivalentLeft).ToArray();
            }
            else
                SolveThroughFlows();

            for (var pass = 0; reform && pass < 6 && eligible.Any(index => throughByLane[index] < -.5); pass++)
            {
                eligible = eligible.Where(index => throughByLane[index] >= -.5).ToArray();
                SolveThroughFlows();
            }

            void SolveThroughFlows()
            {
                Array.Clear(throughByLane);
                if (eligible.Length == 0) return;
                // The balance equations use fixed permissive flow and the straight
                // movements still served on adjacent lanes, in physical lane order.
                double[] conservation = [.. Enumerable.Repeat(1d, eligible.Length), through];
                var equations = new List<double[]> { conservation };
                for (var i = 1; i < lanes.Count && equations.Count < eligible.Length; i++)
                {
                    var previous = Array.IndexOf(eligible, i - 1);
                    var next = Array.IndexOf(eligible, i);
                    if (!(leftLanes[i - 1] && leftLanes[i]) && !(previous >= 0 && next >= 0)) continue;
                    var equation = new double[eligible.Length + 1];
                    if (previous >= 0) equation[previous] = inverseWidths[i - 1];
                    if (next >= 0) equation[next] = -inverseWidths[i];
                    equation[^1] = equivalentLeft * ((leftLanes[i] ? inverseWidths[i] : 0) - (leftLanes[i - 1] ? inverseWidths[i - 1] : 0));
                    if (i == lanes.Count - 1) equation[^1] += 1.2 * right * inverseWidths[i];
                    equations.Add(equation);
                }
                while (equations.Count < eligible.Length)
                {
                    var unused = new double[eligible.Length + 1];
                    unused[equations.Count] = 1;
                    equations.Add(unused);
                }
                var solved = SolveOrderedLaneEquations(equations.ToArray());
                for (var column = 0; column < eligible.Length; column++)
                    throughByLane[eligible[column]] = solved[column];
            }
            if (throughByLane.Any(flow => !double.IsFinite(flow))) return null;
            for (var i = 0; i < throughByLane.Length; i++)
                throughByLane[i] = Math.Max(0, throughByLane[i]);
            var assigned = throughByLane.Sum();
            if (reform && assigned > .5 && Math.Abs(through - assigned) > .5)
                for (var i = 0; i < throughByLane.Length; i++)
                    throughByLane[i] *= through / assigned;
        }
        return throughByLane.Select((flow, i) => new SignalLaneDemand(i + 1, lanes[i].Turns, flow, 0, null,
            Left: leftLanes[i] ? leftPerLane : 0)).ToArray();
    }
}
