namespace Khcm.Edition2026;

public sealed record AppliedResistance(Approach Source, Turn Turn, double Factor);
public sealed record ConflictingFlow(Approach Source, Turn Turn, double Adjusted, double Weight);

public sealed record Movement(
    Approach Source, Turn Turn, Traffic Demand, double? Conflict = null, double? Critical = null,
    double? FollowUp = null, double? Potential = null, double? Impedance = null, double? Capacity = null,
    double? Delay = null, string? Grade = null)
{
    public int? PriorityType { get; init; }
    public double? PotentialDemandRatio => Potential is > 0 ? Demand.Adjusted / Potential : null;
}

public sealed record LaneGroup(Approach Source, Turn[] Turns, double Demand, double Capacity, double Delay, string Grade)
{
    public double ReserveCapacity => Capacity - Demand;
}

public sealed record UnsignalizedResult(
    long Observed, double Adjusted, string? Grade, MajorAxis Major, double? MajorShare,
    double? Conflicts, string? ConflictGrade, double? WorstDelay, double? WeightedDelay,
    Movement[] Movements, LaneGroup[] LaneGroups, string[] Notices)
{
    public double? ConflictCoefficient { get; init; }
    public double? MajorVolume => MajorShare * Adjusted;
    public int? VolumeBand { get; init; }
    internal IReadOnlyDictionary<(Approach, Turn), AppliedResistance[]> ResistanceByMovement { get; init; } =
        new Dictionary<(Approach, Turn), AppliedResistance[]>();

    internal IReadOnlyDictionary<(Approach, Turn), ConflictingFlow[]> ConflictByMovement { get; init; } =
        new Dictionary<(Approach, Turn), ConflictingFlow[]>();

    public IReadOnlyList<ConflictingFlow> ConflictingFlows(Approach approach, Turn turn) =>
        ConflictByMovement.GetValueOrDefault((approach, turn)) ?? [];

    public IReadOnlyList<AppliedResistance> AppliedFactors(Approach approach, Turn turn) =>
        ResistanceByMovement.GetValueOrDefault((approach, turn)) ?? [];

}

public static class UnsignalizedAnalysis
{
    private static readonly Approach[] Approaches = Enum.GetValues<Approach>();
    private static readonly Turn[] Turns = Enum.GetValues<Turn>();
    private static readonly double[] DelayLimits = [10, 15, 25, 35, 50];
    private static readonly double[] ConflictLimits = [60, 120, 180, 240, 300];
    private static readonly double[][] VolumeLimits =
        [[320, 640, 960, 1280, 1600], [360, 720, 1080, 1440, 1800], [400, 800, 1200, 1600, 2000]];
    public static IReadOnlyList<double> TwoWayStopDelayLimits { get; } = Array.AsReadOnly(DelayLimits);
    public static IReadOnlyList<double> UncontrolledVolumeLimits(int band) => Array.AsReadOnly(VolumeLimits[band]);
    public static IReadOnlyList<double> UncontrolledConflictLimits { get; } = Array.AsReadOnly(ConflictLimits);

    // Figure 10-9, page 588. Samples at V/cp = 0, 0.05, …, 1, read to two decimal places.
    private static readonly double[] Resistance =
        [1, .97, .94, .90, .86, .82, .77, .72, .67, .63, .58, .53, .48, .43, .37, .31, .25, .20, .14, .07, 0];

    public static UnsignalizedResult Calculate(UnsignalizedInput input) => Calculate(input, betaComparison: false);

    public static UnsignalizedResult CalculateBetaComparison(UnsignalizedInput input) => Calculate(input, betaComparison: true);

    private static UnsignalizedResult Calculate(UnsignalizedInput input, bool betaComparison)
    {
        input.Validate();
        if (input.Control == ControlType.TwoWayStop && Approaches.Any(approach =>
                approach != input.Missing && input.Approaches[(int)approach].CustomLaneMarkings is not null))
            throw new InvalidDataException("사용자 지정 노면표시는 도면에 보존됩니다. 이 조합의 용량을 계산하려면 접근로 메뉴의 차로 구성에서 편람 기본 조합을 선택하세요.");
        if (input.Control == ControlType.TwoWayStop && Approaches.Any(approach =>
                approach != input.Missing && input.Approaches[(int)approach].AdditionalLanes > 0))
            throw new InvalidDataException("추가 차로는 도면에 표시됩니다. 양방향정지 분석을 실행하려면 편람 표 10-1의 주도로 편도 1·2차로 및 부도로 편도 1차로에 해당하는 차로 구성으로 맞추세요.");
        var movements = (from approach in Approaches
                         from turn in Turns
                         where input.Exists(approach, turn)
                         select new Movement(approach, turn, input.Approaches[(int)approach].For(turn))).ToArray();
        var adjustedTenths = movements.Sum(m => m.Demand.AdjustedTenths);
        var result = new UnsignalizedResult(movements.Sum(m => m.Demand.Observed), adjustedTenths / 10d,
            null, input.Major, null, null, null, null, null, movements, [], []);
        if (input.Control == ControlType.Uncontrolled) return AnalyzeUncontrolled(result, adjustedTenths, betaComparison);
        if (!betaComparison && result.Observed == 0)
            return result with { Notices = ["사용하는 이동류에 관측교통량을 입력하면 서비스수준을 판정할 수 있습니다."] };
        return AnalyzeTwoWayStop(input, result, betaComparison);
    }

    private static UnsignalizedResult AnalyzeUncontrolled(UnsignalizedResult result, long adjustedTenths, bool betaComparison)
    {
        var notices = new List<string>();
        if (betaComparison) notices.Add("KHCS 베타 비교 · 접근로별 교통량 합산과 주도로 비율의 경계 판정에 베타의 소수 계산 순서를 적용했습니다.");
        if (adjustedTenths == 0)
        {
            notices.Add("사용하는 이동류에 관측교통량을 입력하면 서비스수준을 판정할 수 있습니다.");
            return result with { Major = betaComparison ? MajorAxis.NorthSouth : result.Major, Notices = notices.ToArray() };
        }

        var northSouth = result.Movements.Where(m => IsMajor(m.Source, MajorAxis.NorthSouth)).Sum(m => m.Demand.AdjustedTenths);
        var eastWest = adjustedTenths - northSouth;
        var major = Math.Max(northSouth, eastWest);
        var axis = northSouth >= eastWest ? MajorAxis.NorthSouth : MajorAxis.EastWest;
        var adjusted = result.Adjusted;
        var share = (double)major / adjustedTenths;
        // Tables 10-3 and 10-4 use strict boundaries at 60% and 70%.
        var band = major * 10 < adjustedTenths * 6 ? 0 : major * 10 < adjustedTenths * 7 ? 1 : 2;
        if (betaComparison)
        {
            // The beta sums each arm's turning movements first, then the arms in file order.
            var arms = new double[Approaches.Length];
            foreach (var movement in result.Movements)
                arms[(int)movement.Source] += movement.Demand.Light + 1.8 * movement.Demand.Heavy;
            adjusted = arms[0] + arms[1] + arms[2] + arms[3];
            var northSouthFlow = arms[0] + arms[2];
            var eastWestFlow = arms[1] + arms[3];
            axis = northSouthFlow >= eastWestFlow ? MajorAxis.NorthSouth : MajorAxis.EastWest;
            share = Math.Max(northSouthFlow, eastWestFlow) / adjusted;
            band = share < .60 ? 0 : share < .70 ? 1 : 2;
        }
        var slope = band switch { 0 => 0.1508, 1 => 0.1487, _ => 0.1326 };
        var conflicts = slope * adjusted;
        var byVolume = Grade(adjusted, VolumeLimits[band], allowRoundoff: !betaComparison);
        var byConflict = Grade(conflicts, ConflictLimits, allowRoundoff: !betaComparison);
        if (!betaComparison && (major * 10 == adjustedTenths * 6 || major * 10 == adjustedTenths * 7))
        {
            var boundary = band == 1 ? 60 : 70;
            var range = band == 1 ? "60% 이상 70% 미만" : "70% 이상";
            notices.Add($"주도로 교통량 비율이 정확히 {boundary}%이므로 표 10-3·10-4의 {range} 구간을 적용했습니다.");
        }
        if (byVolume != byConflict) notices.Add("교통량과 상충횟수 판정이 달라 표 10-4의 교통량 기준을 적용했습니다.");
        return result with
        {
            Major = axis, Adjusted = adjusted, MajorShare = share, Conflicts = conflicts, ConflictCoefficient = slope,
            ConflictGrade = byConflict, Grade = byVolume, VolumeBand = band, Notices = notices.ToArray(),
        };
    }

    private static UnsignalizedResult AnalyzeTwoWayStop(UnsignalizedInput input, UnsignalizedResult result, bool betaComparison)
    {
        var notices = new List<string>();
        if (betaComparison)
            notices.Add("KHCS 베타 비교 · 베타의 우회전 상충 처리, 저항계수와 운영지체 계산 순서를 적용했습니다.");
        var estimatedLanes = new List<string>();
        if (input.Hours == 0) notices.Add("분석시간이 공란 또는 0이어서 운영지체 계산에 1시간을 적용했습니다.");
        var hours = input.EffectiveHours;
        double Delay(double capacity, double volume) => betaComparison
            ? OperatingDelayBeta(capacity, volume, hours)
            : OperatingDelay(capacity, volume, hours);
        var demand = result.Movements.ToDictionary(m => (m.Source, m.Turn), m => m.Demand.AdjustedTenths);
        long VolumeTenths(Approach source, Turn turn) => demand.GetValueOrDefault((source, turn));
        var analyzed = new Dictionary<(Approach, Turn), Movement>();
        var conflictTrace = new Dictionary<(Approach, Turn), ConflictingFlow[]>();

        foreach (var movement in result.Movements)
        {
            var (source, turn) = (movement.Source, movement.Turn);
            var major = IsMajor(source, input.Major);
            if (major && turn != Turn.Left) continue;

            // Count full movements twice and half movements once to retain exact sums in twentieths.
            var terms = new List<(Approach Source, Turn Turn, int Weight)>();
            void Include(Approach approach, Turn movementTurn, int weight = 2) => terms.Add((approach, movementTurn, weight));

            (double Critical, double FollowUp) gap;
            if (major)
            {
                var opposite = UnsignalizedInput.Exit(source, Turn.Through);
                // Figure 10-5 marks the wide/yield exemption. The beta uses the major-road lane switch.
                var excludeRight = betaComparison ? input.MajorRightTurnLane : input.MinorExemptRightTurn;
                Include(opposite, Turn.Through);
                if (!excludeRight) Include(opposite, Turn.Right);
                gap = (input.TwoLaneMajor ? 4.9 : 4.2, 2.5);
            }
            else
            {
                var near = UnsignalizedInput.Exit(source, Turn.Left);
                var far = UnsignalizedInput.Exit(near, Turn.Through);
                var opposite = UnsignalizedInput.Exit(source, Turn.Through);
                var includeNearRight = !input.MajorRightTurnLane;
                var includeFarRight = !betaComparison || !input.MajorRightTurnLane;
                if (turn == Turn.Right)
                {
                    var rightmostOnly = input.UsesRightmostThrough(near);
                    Include(near, Turn.Through, rightmostOnly ? 1 : 2);
                    if (rightmostOnly && VolumeTenths(near, Turn.Through) > 0 && movement.Demand.Observed > 0)
                        estimatedLanes.Add(ApproachName(near) + "측");
                    if (includeNearRight) Include(near, Turn.Right, 1);
                }
                else
                {
                    Include(near, Turn.Through);
                    Include(near, Turn.Left);
                    Include(far, Turn.Through);
                    Include(far, Turn.Left);
                    // Figure 10-5 applies the far-side removal to type 4, not type 3.
                    if (turn == Turn.Through || betaComparison || !input.MinorExemptRightTurn)
                    {
                        if (includeNearRight) Include(near, Turn.Right, 1);
                        if (includeFarRight && (turn == Turn.Through || betaComparison || !input.TwoLaneMajor))
                            Include(far, Turn.Right);
                    }
                    if (turn == Turn.Left)
                    {
                        Include(opposite, Turn.Through);
                        if (!betaComparison || !input.MinorExemptRightTurn) Include(opposite, Turn.Right);
                    }
                }
                gap = turn switch
                {
                    Turn.Left => (input.TwoLaneMajor ? 5.2 : 4.6, 3),
                    Turn.Through => (input.TwoLaneMajor ? 5.4 : 4.5, 2.7),
                    _ => (input.TwoLaneMajor ? 4.4 : 3.7, 2.8),
                };
            }

            // Chapter 10, equation 10-1. At zero conflicting volume use its limit.
            var conflict = terms.Sum(term => term.Weight * VolumeTenths(term.Source, term.Turn)) / 20d;
            var potential = conflict == 0 ? 3600 / gap.FollowUp :
                conflict * Math.Exp(-conflict * gap.Critical / 3600) / (1 - Math.Exp(-conflict * gap.FollowUp / 3600));
            conflictTrace[(source, turn)] = terms.Where(term => demand.ContainsKey((term.Source, term.Turn))).Select(term =>
                new ConflictingFlow(term.Source, term.Turn, VolumeTenths(term.Source, term.Turn) / 10d, term.Weight / 2d)).ToArray();
            analyzed.Add((source, turn), movement with
            {
                PriorityType = major ? 2 : turn switch { Turn.Right => 1, Turn.Through => 3, _ => 4 },
                Conflict = conflict, Critical = gap.Critical, FollowUp = gap.FollowUp, Potential = potential,
                Impedance = betaComparison ? EquationPassageResistance(movement.Demand.Adjusted, potential) :
                    PassageResistance(movement.Demand.Adjusted, potential),
            });
        }
        if (estimatedLanes.Count > 0)
            notices.Add($"{string.Join("·", estimatedLanes)} 주도로 오른쪽 차로에 전체 직진 교통량의 절반을 적용했습니다.");

        AppliedResistance? FactorFor(Approach source, Turn turn) =>
            analyzed.GetValueOrDefault((source, turn))?.Impedance is double value ? new(source, turn, value) : null;
        var majorFactors = Approaches.Where(source => IsMajor(source, input.Major))
            .Select(source => FactorFor(source, Turn.Left)).OfType<AppliedResistance>().ToArray();
        var majorResistance = majorFactors.Aggregate(1d, (value, factor) => value * factor.Factor);
        var resistanceTrace = new Dictionary<(Approach, Turn), AppliedResistance[]>();
        var final = result.Movements.Select(original =>
        {
            if (!analyzed.TryGetValue((original.Source, original.Turn), out var movement)) return original;
            var opposing = UnsignalizedInput.Exit(movement.Source, Turn.Through);
            var usesMajorResistance = !IsMajor(movement.Source, input.Major) && movement.Turn != Turn.Right;
            AppliedResistance[] factors = usesMajorResistance ? majorFactors : [];
            var adjustment = usesMajorResistance ? majorResistance : 1;
            if (usesMajorResistance && movement.Turn == Turn.Left)
            {
                var through = FactorFor(opposing, Turn.Through);
                var right = FactorFor(opposing, Turn.Right);
                adjustment *= (through?.Factor ?? 1) * (right?.Factor ?? 1);
                factors = [.. majorFactors, .. new[] { through, right }.OfType<AppliedResistance>()];
            }
            var capacity = movement.Potential!.Value * adjustment;
            if (factors.Length > 0) resistanceTrace[(movement.Source, movement.Turn)] = factors;
            var applied = movement with { Capacity = capacity };
            if (betaComparison ? capacity <= 0 : movement.Demand.Observed == 0) return applied;
            var delay = Delay(capacity, movement.Demand.Adjusted);
            return applied with { Delay = delay, Grade = Grade(delay, DelayLimits, allowRoundoff: !betaComparison) };
        }).ToArray();

        var groups = new List<LaneGroup>();
        foreach (var source in Approaches.Where(approach => approach != input.Missing))
        {
            foreach (var turns in LaneGroups(input.Approaches[(int)source].Lanes))
            {
                var eligible = final.Where(m => m.Source == source && turns.Contains(m.Turn) &&
                    (betaComparison ? m.Capacity > 0 : m.Capacity.HasValue)).ToArray();
                var used = eligible.Where(m => m.Demand.Observed > 0).ToArray();
                var volume = used.Sum(m => m.Demand.Adjusted);
                if (volume == 0) continue;
                // A blocked movement with positive demand also blocks its shared lane under equation 10-4.
                var blocked = used.Where(m => m.Capacity == 0).ToArray();
                var capacity = blocked.Length > 0 ? 0 :
                    volume / used.Sum(m => m.Demand.Adjusted / m.Capacity!.Value);
                var delay = Delay(capacity, volume);
                if (blocked.Length > 0)
                {
                    var blockedTurns = string.Join("·", blocked.Select(movement => TurnName(movement.Turn)));
                    var factors = blocked.SelectMany(movement => resistanceTrace.GetValueOrDefault((source, movement.Turn)) ?? [])
                        .Where(factor => factor.Factor == 0).Distinct()
                        .Select(factor => $"{ApproachName(factor.Source)}측 {TurnName(factor.Turn)}").ToArray();
                    var reason = factors.Length == 0 ? "" : $" 적용한 {string.Join("·", factors)}의 저항계수가 0입니다.";
                    notices.Add($"{ApproachName(source)}측 {blockedTurns}의 실제용량이 0입니다.{reason} 해당 차로군은 유한한 지체를 산정할 수 없어 서비스수준 F로 판정했습니다.");
                }
                groups.Add(new LaneGroup(source, eligible.Select(m => m.Turn).ToArray(), volume, capacity, delay,
                    Grade(delay, DelayLimits, allowRoundoff: !betaComparison)));
            }
        }
        var worst = groups.MaxBy(group => group.Delay);
        return result with
        {
            ResistanceByMovement = resistanceTrace, ConflictByMovement = conflictTrace,
            Movements = final, LaneGroups = groups.ToArray(), WorstDelay = worst?.Delay, Grade = worst?.Grade,
            WeightedDelay = worst is null ? null : groups.Sum(group => group.Delay * group.Demand) / groups.Sum(group => group.Demand),
            Notices = notices.ToArray(),
        };
    }

    private static double PassageResistance(double volume, double potential)
    {
        if (volume == 0) return 1;
        if (volume >= potential) return 0;
        var position = volume / potential * (Resistance.Length - 1);
        var index = Math.Min((int)position, Resistance.Length - 2);
        return Resistance[index] + (Resistance[index + 1] - Resistance[index]) * (position - index);
    }

    private static double EquationPassageResistance(double volume, double potential)
    {
        if (potential <= 0) return 1;
        var ratio = Math.Min(1, volume / potential);
        return 1 - .64 * ratio - .04 * ratio * ratio;
    }

    public static double OperatingDelay(double capacity, double volume, double hours)
    {
        if (capacity == 0) return double.PositiveInfinity;
        // Scale the root by capacity and duration in equation 10-5 to keep it finite near zero.
        var term = 8 * volume * hours;
        var delta = (volume - capacity) * hours;
        var root = Math.Sqrt(delta * delta + term);
        var queue = delta < 0 ? term / (root - delta) : root + delta;
        return (3600 + 900 * queue) / capacity + 5;
    }

    private static double OperatingDelayBeta(double capacity, double volume, double hours)
    {
        var saturation = volume / capacity;
        var headway = 3600 / capacity;
        var excess = saturation - 1;
        var radicand = excess * excess + headway * saturation / (450 * hours);
        return headway + 900 * hours * (excess + Math.Sqrt(radicand)) + 5;
    }

    private static string Grade(double value, double[] limits, bool allowRoundoff = false)
    {
        var judged = allowRoundoff ? ResultNumber.Judgment(value) : value;
        var index = Array.FindIndex(limits, limit => judged <= limit);
        return index < 0 ? "F" : ((char)('A' + index)).ToString();
    }

    internal static Turn[][] LaneGroups(LanePlan plan) => plan switch
    {
        LanePlan.LeftExclusive => [[Turn.Left], [Turn.Through, Turn.Right]],
        LanePlan.RightExclusive => [[Turn.Left, Turn.Through], [Turn.Right]],
        LanePlan.AllExclusive => [[Turn.Left], [Turn.Through], [Turn.Right]],
        _ => [[Turn.Left, Turn.Through, Turn.Right]],
    };

    public static bool IsMajor(Approach approach, MajorAxis axis) =>
        ((int)approach % 2 == 0) == (axis == MajorAxis.NorthSouth);

    public static string ApproachName(Approach approach) => approach switch
    {
        Approach.North => "북", Approach.East => "동", Approach.South => "남", _ => "서",
    };

    public static string TurnName(Turn turn) => turn switch { Turn.Left => "좌회전", Turn.Through => "직진", _ => "우회전" };
}
