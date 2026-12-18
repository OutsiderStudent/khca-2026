using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public enum RoundaboutForm { Mini, OneLane, TwoLanes }
public enum RoundaboutBypass { None, Yield, Free }
public enum RoundaboutBearing { North = 0, Northeast = 2, East = 3, Southeast = 4, South = 6, Southwest = 8, West = 9, Northwest = 10 }
public enum RoundaboutApproachOperation { Both, EntryOnly, ExitOnly }
public sealed record RoundaboutMovement(int Destination, double Passenger, double Heavy, bool Bypass = false);
public sealed record RoundaboutLane(double Width, bool UTurn, IReadOnlyList<int> Destinations);
public sealed record RoundaboutApproach(string Name, int EntryLanes, int ConflictLanes, double Pedestrians,
    RoundaboutBypass Bypass, IReadOnlyList<RoundaboutMovement> Movements)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RoundaboutBearing? Bearing { get; init; }
    public RoundaboutApproachOperation Operation { get; init; }
    public string FromName { get; init; } = "";
    public string ToName { get; init; } = "";
    public double ApproachWidth { get; init; } = 3.5;
    public bool HasSplitterIsland { get; init; } = true;
    public IReadOnlyList<RoundaboutLane>? Lanes { get; init; }

    public IReadOnlyList<RoundaboutMovement> AnalysisMovements()
    {
        if (Bypass != RoundaboutBypass.None || !Movements.Any(move => move.Bypass)) return Movements;
        var circulating = Movements.Where(move => !move.Bypass).ToDictionary(move => move.Destination);
        foreach (var bypass in Movements.Where(move => move.Bypass))
        {
            if (circulating.TryGetValue(bypass.Destination, out var regular))
                circulating[bypass.Destination] = regular with
                {
                    Passenger = regular.Passenger + bypass.Passenger,
                    Heavy = regular.Heavy + bypass.Heavy,
                };
            else
                circulating.Add(bypass.Destination, bypass with { Bypass = false });
        }
        return circulating.Values.ToArray();
    }
}
public sealed record RoundaboutInput
{
    public string Name { get; init; } = "";
    public RoundaboutForm Form { get; init; } = RoundaboutForm.OneLane;
    public double Diameter { get; init; } = 30;
    public int? CirculatingLanes { get; init; }
    public double PeakHourFactor { get; init; } = 1;
    public double HeavyEquivalent { get; init; } = 1.8;
    public double Period { get; init; } = .25;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? SurveyDate { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TimeOnly? SurveyTime { get; init; }
    public IReadOnlyList<RoundaboutApproach> Approaches { get; init; } = [];
}
public sealed record RoundaboutLaneResult(string Lane, double Vehicles, double Demand, double Capacity, double CapacityVehicles,
    double Saturation, double Delay, string Los)
{
    public double InitialCapacity { get; init; }
    public double CapacityCoefficientA { get; init; }
    public double CapacityCoefficientB { get; init; }
    public string CapacityEquation { get; init; } = "";
}
public sealed record RoundaboutApproachResult(string Name, double Conflict, double PedestrianFactor,
    IReadOnlyList<RoundaboutLaneResult> Lanes, RoundaboutLaneResult? Bypass, double Saturation, double Delay, string Los)
{
    public double InitialConflict { get; init; }
    public double? InitialBypassConflict { get; init; }
    public double? CapacityConflict { get; init; }
    public double? BypassConflict { get; init; }
    public double? BypassCapacityConflict { get; init; }
    public double? BypassPedestrianFactor { get; init; }
}
public sealed record RoundaboutResult(double Volume, double Delay, string Los, double MaximumSaturation,
    IReadOnlyList<RoundaboutApproachResult> Approaches, IReadOnlyList<string> Notices)
{
    [JsonIgnore]
    public IReadOnlyList<(string Summary, string Detail, int? Origin, int? Destination)> CalculationNotices { get; init; } = [];

    // Lane-entry iteration of 3.4.6.4: whether the returned state is consistent, the passes used and the largest
    // difference (pcph) between an applied entry flow and min(demand, capacity) recomputed from that same state.
    public bool Converged { get; init; } = true;
    public int Iterations { get; init; }
    public int? HandbookWholeCapacityPass { get; init; }
    public double EntryResidual { get; init; }
}

public static class RoundaboutAnalysis
{
    // Convergence of the lane-entry iteration (사용자 승인 2026-12-05, RB-11·RB-19 검토). The iteration stops when, in
    // the state it returns, every lane's applied entry flow equals min(demand, capacity) recomputed from the conflicting
    // flows of that same state within 0.001 pcph: below the display units (capacity 1 pcph, delay 0.01 s/veh) and
    // within 0.0002 s/veh of the converged delay in the 24 KHCS scenarios. A period-two alternation (RB-19) is damped by
    // averaging the previous and new entry shares from the pass it is detected; the fixed point is the same for any
    // damping weight or starting share. 200 passes is more than six times the most the 24 scenarios need (30).
    public const int MaximumPasses = 200;
    public const double EntryResidualTolerance = .001;

    // The service level as shown: a result whose iteration did not converge carries "(미수렴)" after its grade.
    public static string LosText(RoundaboutResult result) => result.Converged ? result.Los : $"{result.Los} (미수렴)";

    // Chapter 11 pedestrian adjustment tables. Rows are conflicts in 100 pce/h increments.
    // Columns are crossings in 100 people/h increments. The zero-pedestrian column is 1.
    private static readonly double[][] OneLane =
    [
        [.88,.77,.66,.60], [.88,.78,.68,.63], [.89,.79,.70,.65], [.89,.81,.73,.68],
        [.90,.83,.76,.71], [.92,.86,.80,.76], [.94,.89,.84,.81], [.96,.92,.89,.87],
        [.98,.96,.95,.93], [1,1,1,1],
    ];
    private static readonly double[][] TwoLanes =
    [
        [.88,.76,.65,.59], [.88,.76,.65,.59], [.88,.76,.66,.59], [.88,.77,.67,.60],
        [.89,.78,.68,.61], [.89,.79,.70,.62], [.90,.81,.72,.64], [.92,.83,.75,.66],
        [.94,.86,.78,.68], [.97,.89,.81,.71], [1,.92,.85,.74], [1,.96,.88,.78],
        [1,1,.92,.81], [1,1,.96,.85], [1,1,1,.89], [1,1,1,.93], [1,1,1,.97], [1,1,1,1],
    ];
    private static bool Between(double n, double low, double high) => double.IsFinite(n) && n >= low && n <= high;

    public static RoundaboutResult Calculate(RoundaboutInput input) => Calculate(input, betaComparison: false);

    public static RoundaboutResult CalculateBetaComparison(RoundaboutInput input)
    {
        if (RoundaboutFiles.KhcsDisabledBypassNotice(input, "베타 비교를") is { } notice)
            throw new InvalidDataException(notice);
        return Calculate(input, betaComparison: true);
    }

    internal static RoundaboutResult Calculate(RoundaboutInput input, int maximumPasses)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPasses);
        return Calculate(input, betaComparison: false, maximumPasses);
    }

    private static RoundaboutResult Calculate(RoundaboutInput input, bool betaComparison, int maximumPasses = MaximumPasses)
    {
        var count = input.Approaches.Count;
        if (count is < 3 or > 6 || !Enum.IsDefined(input.Form) || !Between(input.Diameter, 1, 200) ||
            !Between(input.PeakHourFactor, .01, 1) || !Between(input.HeavyEquivalent, 1, 10) || !Between(input.Period, .1, 1))
            throw new InvalidDataException("회전교차로 유형, 갈래수(3~6), 직경, PHF 및 분석기간을 확인하세요.");
        double Vehicles(RoundaboutMovement movement) => (movement.Passenger + movement.Heavy) / input.PeakHourFactor;
        double Pce(RoundaboutMovement movement)
        {
            if (!betaComparison)
                return (movement.Passenger + movement.Heavy * input.HeavyEquivalent) / input.PeakHourFactor;
            var volume = movement.Passenger + movement.Heavy;
            var heavyRatio = volume > 0 ? movement.Heavy / volume : 0;
            return Vehicles(movement) * (1 + heavyRatio * (input.HeavyEquivalent - 1));
        }
        var notices = new List<string>();
        var calculationNotices = new List<(string Summary, string Detail, int? Origin, int? Destination)>();
        void CalculationNotice(string summary, string detail, int? origin = null, int? destination = null)
        {
            calculationNotices.Add((summary, detail, origin, destination));
            notices.Add(detail);
        }
        if (betaComparison)
            notices.Add("KHCS 베타 비교 · 기본 이동 방향에 따라 차로를 배정하고 전체 접근로 단위로 용량을 반복 계산했습니다. 진입·진출 전용 및 사용자 차로별 허용 이동은 편람 기준 분석에 적용됩니다.");
        for (var i = 0; i < count; i++)
        {
            var road = input.Approaches[i];
            if (road.EntryLanes is < 1 or > 2 || road.ConflictLanes is < 1 or > 2 ||
                !Between(road.Pedestrians, 0, 99999) || !Enum.IsDefined(road.Bypass) || !Enum.IsDefined(road.Operation) ||
                road.Movements.Any(m => m.Destination < 0 || m.Destination >= count || !Between(m.Passenger, 0, 99999) ||
                    !Between(m.Heavy, 0, 99999) ||
                    m.Bypass && road.Bypass != RoundaboutBypass.None && m.Destination != (i + count - 1) % count) ||
                road.Movements.Select(m => (m.Destination, m.Bypass)).Distinct().Count() != road.Movements.Count)
                throw new InvalidDataException($"접근로 {i + 1}의 차로수, 우회로, 보행자 및 방향별 교통량을 확인하세요.");
            if (road.Operation != RoundaboutApproachOperation.ExitOnly &&
                (input.Form != RoundaboutForm.TwoLanes && (road.EntryLanes != 1 || road.ConflictLanes != 1) ||
                    input.Form == RoundaboutForm.TwoLanes && road.ConflictLanes == 1 &&
                        (road.EntryLanes == 1 || road.Bypass == RoundaboutBypass.Yield)))
                notices.Add($"접근로 {i + 1}의 차로 또는 우회로 구성이 편람 표 11-3의 표준 조합과 다릅니다.");
        }

        var ringMovements = new List<RoundaboutMovement>[count];
        var bypassMovements = new RoundaboutMovement?[count];
        var excludedCount = 0;
        double observed = 0, excludedVolume = 0;
        for (var i = 0; i < count; i++)
        {
            var road = input.Approaches[i];
            ringMovements[i] = [];
            if (road.Bypass == RoundaboutBypass.None)
            {
                var diverted = road.Movements.Where(move => move.Bypass).Sum(move => move.Passenger + move.Heavy);
                if (diverted > 0)
                    CalculationNotice("우회로 교통량 합산",
                        $"접근로 {i + 1}의 우회로가 꺼져 있어 우회로 교통량 {diverted:N1}대/시를 회전부 우회전 교통량에 합산했습니다.");
            }
            foreach (var move in road.AnalysisMovements())
            {
                var volume = move.Passenger + move.Heavy;
                if (!betaComparison && (road.Operation == RoundaboutApproachOperation.ExitOnly ||
                    input.Approaches[move.Destination].Operation == RoundaboutApproachOperation.EntryOnly))
                {
                    if (volume > 0) excludedCount++;
                    excludedVolume += volume;
                    continue;
                }
                observed += volume;
                if (move.Bypass) bypassMovements[i] = move;
                else ringMovements[i].Add(move);
            }
        }
        if (excludedCount > 0)
            CalculationNotice("진입·진출 전용 이동 제외",
                $"진입·진출 전용 설정으로 이동 {excludedCount}건({excludedVolume:N1}대/시)을 분석에서 제외했습니다. 원래 교통량은 기종점 교통량 표에 보존됩니다.");
        List<RoundaboutMovement>[] AllocateLanes(int i)
        {
            var road = input.Approaches[i];
            if (!betaComparison && road.Operation == RoundaboutApproachOperation.ExitOnly) return [];
            if (road.EntryLanes == 1) return [ringMovements[i]];

            var left = new List<RoundaboutMovement>();
            var right = new List<RoundaboutMovement>();
            var shared = new List<RoundaboutMovement>();
            foreach (var move in ringMovements[i])
            {
                if (!betaComparison && road.Lanes is { Count: 2 } permitted)
                {
                    var usesLeft = move.Destination == i ? permitted[0].UTurn : permitted[0].Destinations.Contains(move.Destination);
                    var usesRight = move.Destination == i ? permitted[1].UTurn : permitted[1].Destinations.Contains(move.Destination);
                    if (usesLeft || usesRight)
                    {
                        (usesLeft && usesRight ? shared : usesLeft ? left : right).Add(move);
                        continue;
                    }
                    if (move.Passenger + move.Heavy > 0)
                        CalculationNotice("기본 차로 배분",
                            $"접근로 {i + 1} → {move.Destination + 1} 이동에 지정된 차로가 없어 기본 차로 배분을 적용했습니다.",
                            i, move.Destination);
                }
                var offset = (move.Destination - i + count) % count;
                var assigned = offset != 0 && Math.Abs(offset - count / 2d) < .5 ? shared :
                    offset < count / 2d ? left : right;
                assigned.Add(move);
            }

            var sharedPassenger = shared.Sum(move => move.Passenger) / input.PeakHourFactor;
            var sharedHeavy = shared.Sum(move => move.Heavy) / input.PeakHourFactor;
            var leftBase = left.Sum(Pce);
            var rightBase = right.Sum(Pce) + sharedHeavy * input.HeavyEquivalent;
            var passengerLeft = Math.Clamp((rightBase + sharedPassenger - leftBase) / 2, 0, sharedPassenger);
            // Preserve the shared passenger OD proportions when applying the lane-level capacity limits.
            var share = sharedPassenger > 0 ? passengerLeft / sharedPassenger : 0;
            foreach (var move in shared)
            {
                var split = move.Passenger * share;
                left.Add(move with { Passenger = split, Heavy = 0 });
                right.Add(move with { Passenger = move.Passenger - split });
            }
            return [left, right];
        }

        var laneMovements = Enumerable.Range(0, count).Select(AllocateLanes).ToArray();
        var laneDemands = laneMovements.Select(approach => approach.Select(moves => moves.Sum(Pce)).ToArray()).ToArray();

        (double[] Conflicts, double[] Exits) CrossingFlows(double[][] admitted)
        {
            var conflicts = new double[count];
            var exits = new double[count];
            void Add(int source, RoundaboutMovement move, double share)
            {
                var flow = share * Pce(move);
                var turns = (source - move.Destination + count) % count;
                if (turns == 0) turns = count;
                for (var leg = 1; leg < turns; leg++) conflicts[(source - leg + count) % count] += flow;
                exits[move.Destination] += flow;
            }
            for (var i = 0; i < count; i++)
            {
                if (betaComparison)
                {
                    foreach (var move in ringMovements[i]) Add(i, move, admitted[i][0]);
                    continue;
                }
                for (var lane = 0; lane < laneMovements[i].Length; lane++)
                    foreach (var move in laneMovements[i][lane]) Add(i, move, admitted[i][lane]);
            }
            return (conflicts, exits);
        }

        (double A, double B, string Equation) Coefficients(RoundaboutApproach road, int lane) => input.Form switch
            {
                RoundaboutForm.Mini => (1055d, .0011, "11-21"),
                RoundaboutForm.OneLane when road.EntryLanes == 1 => (1225d, .0012, "11-24"),
                RoundaboutForm.TwoLanes when road.EntryLanes == 1 => (1410d, .0006, "11-27"),
                // Equations 11-30 and 11-31 use the same capacity for both lanes.
                RoundaboutForm.TwoLanes when road.ConflictLanes == 1 => betaComparison
                    ? (lane == 0 ? 1320d : 1430d, .0012, "") : (1430d, .0007, lane == 0 ? "11-30" : "11-31"),
                RoundaboutForm.OneLane => (lane == 0 ? 1320d : 1430d, .0012, ""),
                _ => lane == 0 ? (1320d, .0009, "11-28") : (1430d, .0007, "11-29"),
            };

        double Capacity(RoundaboutApproach road, int lane, double conflict)
        {
            var (baseRate, coefficient, _) = Coefficients(road, lane);
            return Math.Max(1, baseRate * Math.Exp(-coefficient * conflict) * PedestrianFactor(road.EntryLanes, conflict, road.Pedestrians));
        }
        var admission = laneDemands.Select(lanes => Enumerable.Repeat(1d, lanes.Length).ToArray()).ToArray();
        var (rawConflicts, rawExits) = CrossingFlows(admission);
        var entryDemand = betaComparison ? ringMovements.Select(moves => moves.Sum(Pce)).ToArray() : [];
        var converged = false;
        var iterations = 0;
        var residual = 0d;
        int? handbookWholeCapacityPass = null;
        if (!betaComparison)
        {
            double[][]? before = null;
            var relax = false;
            // Track the handbook display precision without changing the admission update or its stop rule.
            var lastWholeCapacity = laneDemands.Select(lanes => new double[lanes.Length]).ToArray();
            for (var pass = 0; pass < maximumPasses; pass++)
            {
                iterations = pass + 1;
                var (conflicts, _) = CrossingFlows(admission);
                var target = new double[count][];
                residual = 0;
                var sameWholeCapacity = pass > 0;
                for (var i = 0; i < count; i++)
                {
                    var road = input.Approaches[i];
                    target[i] = new double[laneDemands[i].Length];
                    for (var lane = 0; lane < laneDemands[i].Length; lane++)
                    {
                        var capacity = Capacity(road, lane, conflicts[i]);
                        if (!handbookWholeCapacityPass.HasValue)
                        {
                            var whole = Math.Round(capacity, MidpointRounding.AwayFromZero);
                            sameWholeCapacity &= lastWholeCapacity[i][lane] == whole;
                            lastWholeCapacity[i][lane] = whole;
                        }
                        var demand = laneDemands[i][lane];
                        target[i][lane] = demand > Math.BitIncrement(capacity) ? capacity / demand : 1;
                        residual = Math.Max(residual, Math.Abs(admission[i][lane] - target[i][lane]) * demand);
                    }
                }
                if (sameWholeCapacity) handbookWholeCapacityPass ??= iterations;
                // The state applied in this pass is kept: its conflicts, capacities and entry flows agree.
                if (residual <= EntryResidualTolerance)
                {
                    converged = true;
                    break;
                }
                // At the limit, return the last evaluated state with the residual measured for it.
                if (iterations == maximumPasses) break;

                var next = admission.Select((lanes, i) => lanes.Select((share, lane) =>
                    relax ? (share + target[i][lane]) / 2 : target[i][lane]).ToArray()).ToArray();
                if (!relax && before is not null)
                {
                    var step = Distance(next, admission);
                    relax = step > 1e-9 && Distance(next, before) < step / 2;
                }
                before = pass == 0 ? null : admission;
                admission = next;
            }
        }
        var previousCapacity = laneDemands.Select(lanes => Enumerable.Repeat(double.NaN, lanes.Length).ToArray()).ToArray();
        for (var pass = 0; betaComparison && pass < 60; pass++)
        {
            iterations = pass + 1;
            var (conflicts, _) = CrossingFlows(admission);
            var sameAdmission = true;
            var sameWholeCapacity = true;
            for (var i = 0; i < count; i++)
            {
                var road = input.Approaches[i];
                if (betaComparison)
                {
                    var capacity = Enumerable.Range(0, road.EntryLanes).Sum(lane => Capacity(road, lane, conflicts[i]));
                    var share = entryDemand[i] > capacity ? capacity / entryDemand[i] : 1;
                    sameAdmission &= Math.Abs(admission[i][0] - share) <= 1e-5;
                    admission[i][0] = share;
                    continue;
                }
                for (var lane = 0; lane < laneDemands[i].Length; lane++)
                {
                    var capacity = Capacity(road, lane, conflicts[i]);
                    var demand = laneDemands[i][lane];
                    var share = demand > Math.BitIncrement(capacity) ? capacity / demand : 1;
                    sameAdmission &= admission[i][lane] == share;
                    var rounded = Math.Round(capacity, MidpointRounding.AwayFromZero);
                    sameWholeCapacity &= previousCapacity[i][lane] == rounded;
                    previousCapacity[i][lane] = rounded;
                    admission[i][lane] = share;
                }
            }
            converged = sameAdmission || !betaComparison && sameWholeCapacity;
            if (converged) break;
        }
        if (!converged)
            CalculationNotice("상충교통류율 반복 미수렴", betaComparison ? "상충교통류율의 반복 계산이 60회 안에 수렴하지 않았습니다. 교통량을 확인하세요." :
                $"상충교통류율의 반복 계산이 {iterations}회 안에 수렴하지 않았습니다(최대 진입량 잔차 {residual:N3}승용차/시). " +
                "서비스수준은 참고값이며 교통량과 기하구조를 확인하세요.");
        var (finalConflicts, finalExits) = CrossingFlows(admission);
        if (admission.Any(lanes => lanes.Any(share => share < 1)))
            notices.Add(betaComparison ? "용량 산정에는 접근로 용량으로 제한한 진입량을 적용했습니다. 베타 화면의 상충교통량은 제한 전 수요입니다." :
                "용량 산정에는 과포화 차로의 실제 진입 가능량을, 지체 산정에는 제한 전 수요를 적용했습니다.");

        RoundaboutLaneResult Lane(string name, double vehicles, double demand, double capacity)
        {
            var vc = demand / capacity;
            // A single representable step above capacity can come from the passenger-car conversion.
            if (!betaComparison && demand > capacity && demand <= Math.BitIncrement(capacity))
                vc = 1;
            var motorCapacity = capacity * (demand > 0 && vehicles > 0 ? Math.Min(1, vehicles / demand) : 1);
            var meanHeadway = 3600 / motorCapacity;
            var excess = vc - 1;
            var queueTerm = meanHeadway * vc / (450 * input.Period);
            var root = Math.Sqrt(excess * excess + queueTerm);
            // Rationalize the sum below capacity to avoid subtracting two nearly equal numbers.
            var residual = !betaComparison && excess < 0 ? queueTerm / (root - excess) : excess + root;
            var delay = meanHeadway + 900 * input.Period * residual + 5 * Math.Min(vc, 1);
            return new(name, vehicles, demand, capacity, motorCapacity, vc, delay, Los(delay, vc, betaComparison));
        }

        var results = new List<RoundaboutApproachResult>();
        for (var i = 0; i < count; i++)
        {
            var road = input.Approaches[i];
            if (!betaComparison && road.Operation == RoundaboutApproachOperation.ExitOnly)
            {
                results.Add(new(road.Name, 0, 1, [], null, 0, 0, "—"));
                continue;
            }
            var conflict = finalConflicts[i];
            var displayedConflict = betaComparison ? rawConflicts[i] : conflict;
            var lanes = laneMovements[i].Select((moves, lane) =>
            {
                var coefficients = Coefficients(road, lane);
                return Lane(road.EntryLanes == 1 ? "진입" : lane == 0 ? "왼쪽" : "오른쪽",
                    moves.Sum(Vehicles), laneDemands[i][lane], Capacity(road, lane, conflict)) with
                {
                    InitialCapacity = Capacity(road, lane, rawConflicts[i]),
                    CapacityCoefficientA = coefficients.A,
                    CapacityCoefficientB = -coefficients.B,
                    CapacityEquation = coefficients.Equation,
                };
            }).ToArray();

            RoundaboutLaneResult? bypass = null;
            double? bypassConflict = null, bypassCapacityConflict = null, bypassPedestrianFactor = null, initialBypassConflict = null;
            if (road.Bypass != RoundaboutBypass.None &&
                (betaComparison || input.Approaches[(i + count - 1) % count].Operation != RoundaboutApproachOperation.EntryOnly))
            {
                var diversion = bypassMovements[i];
                var conflictingExit = road.Bypass == RoundaboutBypass.Yield ? finalExits[(i + count - 1) % count] : 0;
                var factor = PedestrianFactor(road.EntryLanes, conflictingExit, road.Pedestrians);
                var capacity = 1430 * Math.Exp(-.0007 * conflictingExit) * factor;
                var yields = road.Bypass == RoundaboutBypass.Yield;
                var initialConflict = yields ? rawExits[(i + count - 1) % count] : 0;
                initialBypassConflict = initialConflict;
                var equation = input.Form switch { RoundaboutForm.Mini => 22, RoundaboutForm.OneLane => 25, _ => 32 };
                bypass = Lane("우회로", diversion is null ? 0 : Vehicles(diversion),
                    diversion is null ? 0 : Pce(diversion), Math.Max(1, capacity)) with
                {
                    InitialCapacity = Math.Max(1, 1430 * Math.Exp(-.0007 * initialConflict) *
                        PedestrianFactor(road.EntryLanes, initialConflict, road.Pedestrians)),
                    CapacityCoefficientA = 1430,
                    CapacityCoefficientB = yields ? -.0007 : 0,
                    CapacityEquation = $"11-{equation + (yields ? 0 : 1)}",
                };
                bypassCapacityConflict = conflictingExit;
                bypassConflict = betaComparison && road.Bypass == RoundaboutBypass.Yield ? rawExits[(i + count - 1) % count] : conflictingExit;
                bypassPedestrianFactor = PedestrianFactor(road.EntryLanes, bypassConflict.Value, road.Pedestrians);
            }
            var vehicles = lanes.Sum(lane => lane.Vehicles) + (bypass?.Vehicles ?? 0);
            var weighted = lanes.Sum(lane => lane.Vehicles * lane.Delay) + (bypass is null ? 0 : bypass.Vehicles * bypass.Delay);
            var delay = vehicles > 0 ? weighted / vehicles : 0;
            var entrySaturation = lanes.Max(lane => lane.Saturation);
            var saturation = betaComparison ? entrySaturation : Math.Max(entrySaturation, bypass?.Saturation ?? 0);
            results.Add(new(road.Name, displayedConflict, PedestrianFactor(road.EntryLanes, displayedConflict, road.Pedestrians), lanes,
                bypass, saturation, delay, Los(delay, saturation, betaComparison))
            {
                InitialConflict = rawConflicts[i],
                InitialBypassConflict = initialBypassConflict,
                CapacityConflict = conflict,
                BypassConflict = bypassConflict,
                BypassCapacityConflict = bypassCapacityConflict,
                BypassPedestrianFactor = bypassPedestrianFactor,
            });
        }
        double Weight(RoundaboutApproachResult a) => a.Lanes.Sum(lane => lane.Vehicles) + (a.Bypass?.Vehicles ?? 0);
        var total = results.Sum(Weight);
        var average = total > 0 ? results.Sum(a => a.Delay * Weight(a)) / total : 0;
        var evaluated = total > 0 || excludedCount == 0 && results.Any(a => a.Lanes.Count > 0);
        return new(observed, average, evaluated ? Los(average, betaComparison: betaComparison) : "—",
            results.Max(a => Math.Max(a.Saturation, a.Bypass?.Saturation ?? 0)), results, notices)
        {
            CalculationNotices = calculationNotices,
            Converged = converged,
            Iterations = iterations,
            HandbookWholeCapacityPass = handbookWholeCapacityPass,
            EntryResidual = residual,
        };
    }

    private static double Distance(double[][] a, double[][] b) =>
        a.Select((lanes, i) => lanes.Select((share, lane) => Math.Abs(share - b[i][lane])).DefaultIfEmpty(0).Max()).DefaultIfEmpty(0).Max();

    private static double PedestrianFactor(int lanes, double conflict, double pedestrians)
    {
        var table = lanes == 1 ? OneLane : TwoLanes;
        var row = Math.Clamp(conflict / 100, 0, table.Length - 1);
        var column = Math.Clamp(pedestrians / 100, 0, 4);
        var low = (int)row;
        var high = Math.Min(low + 1, table.Length - 1);
        var lo = (int)column;
        var hi = Math.Min(lo + 1, 4);
        double Value(int r, int c) => c == 0 ? 1 : table[r][c - 1];
        double Across(int r) => Value(r, lo) + (column - lo) * (Value(r, hi) - Value(r, lo));
        return Across(low) + (row - low) * (Across(high) - Across(low));
    }

    private static string Los(double delay, double saturation = 0, bool betaComparison = false)
    {
        if ((betaComparison ? saturation : ResultNumber.Judgment(saturation)) > 1) return "F";
        var judged = betaComparison ? delay : ResultNumber.Judgment(delay);
        bool Within(double limit) => judged <= limit;
        return Within(10) ? "A" : Within(15) ? "B" : Within(25) ? "C" : Within(35) ? "D" : Within(50) ? "E" : "F";
    }
}

public static class RoundaboutExamples
{
    public static RoundaboutInput Blank() => new() { Approaches = Enumerable.Range(1, 4)
        .Select(i => new RoundaboutApproach($"접근로 {i}", 1, 1, 0, RoundaboutBypass.None, [])).ToArray() };

    public static RoundaboutInput Load(int example)
    {
        if (example is < 1 or > 2) throw new ArgumentOutOfRangeException(nameof(example));
        int[,] totals = example == 1 ? new[,] { { 20,175,95,90 }, { 130,20,260,195 }, { 200,0,10,60 }, { 150,180,85,50 } } :
            new[,] { { 20,200,350,100 }, { 100,11,200,300 }, { 500,0,91,150 }, { 251,250,180,0 } };
        int[,] heavy = example == 1 ? new[,] { { 2,17,9,9 }, { 13,2,26,20 }, { 20,0,1,6 }, { 15,18,8,5 } } :
            new[,] { { 2,5,10,2 }, { 6,1,5,20 }, { 40,0,5,10 }, { 7,20,15,0 } };
        var approaches = new List<RoundaboutApproach>();
        string[] directions = ["북", "동", "남", "서"];
        for (var i = 0; i < 4; i++)
        {
            var moves = Enumerable.Range(0, 4).Select(destination =>
                new RoundaboutMovement(destination, totals[i, destination] - heavy[i, destination], heavy[i, destination])).ToList();
            if (i == 2) moves.Add(example == 1 ? new(1, 90, 10, true) : new(1, 185, 15, true));
            var pedestrians = i == 1 ? example == 1 ? 80 : 140 : i == 2 ? example == 1 ? 150 : 180 : 0;
            var bypass = i != 2 ? RoundaboutBypass.None : example == 1 ? RoundaboutBypass.Yield : RoundaboutBypass.Free;
            approaches.Add(new($"접근로 {i + 1} ({directions[i]})", example, example, pedestrians, bypass, moves));
        }
        return new()
        {
            Name = $"제11장 예제 {example}", Form = example == 1 ? RoundaboutForm.OneLane : RoundaboutForm.TwoLanes,
            Diameter = example == 1 ? 30 : 45, PeakHourFactor = .95, Approaches = approaches,
        };
    }
}
