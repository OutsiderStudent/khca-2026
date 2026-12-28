using System.Globalization;

namespace Khcm.Edition2026;

public enum DiamondLeg { WestRoad, WestLink, NorthRamp, EastLink, EastRoad, SouthRamp }
public enum DiamondLinkRole { Unrelated, Upstream, Downstream }

public sealed record DiamondKhcsApproachDetails(double BusStopDistance = 0, double LeftRadius = 0,
    double EnteringVolume = 0, double ExitingVolume = 0, double BusStops = 0, bool HasParking = false,
    double ParkingActivity = 0, double Pedestrians = 0, double PedestrianGreen = 0);

public sealed record DiamondApproach(DiamondLeg Leg, int LeftLanes, int ThroughLanes, int RightLanes,
    double Left, double Through, double Right, double UTurn = 0, double Width = 3.5, double Grade = 0,
    double LeftUse = 1, double ThroughUse = 1, double RightUse = 1, double UTurnUse = 1,
    double LeftGeometry = 1, double LeftPedestrians = 1, double LeftUTurns = 1,
    double RightEquivalent = 1.16, double RedRightFactor = 1, bool Enabled = true)
{
    public double UpstreamLinkLength { get; init; }
    public double CruiseSpeed { get; init; } = 60;
    public DiamondKhcsApproachDetails? KhcsDetails { get; init; }
    // Set only when the two junctions come from Chapter 8 analyses, whose approaches have their own values.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double? PeakHourFactor { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double? HeavyShare { get; init; }
}
public sealed record DiamondSignal(DiamondLeg Leg, string Group, double Green, DiamondLinkRole Role = DiamondLinkRole.Unrelated,
    double LinkQueue = 0, double OverlapGreen = 0, double InitialQueue = 0);
public sealed record DiamondInput
{
    public string Name { get; init; } = "";
    public string SurveyTime { get; init; } = "";
    public string Surveyor { get; init; } = "";
    public string WestName { get; init; } = "";
    public string EastName { get; init; } = "";
    public double LinkLength { get; init; } = 90;
    public double PeakHourFactor { get; init; } = 1;
    public double HeavyShare { get; init; } = .05;
    public double BasicSaturationFlow { get; init; } = 2200;
    public double GreenExtension { get; init; } = 2;
    public double StartupLoss { get; init; } = 2.3;
    public double WestCycle { get; init; } = 100;
    public double EastCycle { get; init; } = 100;
    public double Period { get; init; } = .25;
    public double QueueSpacing { get; init; } = 7.6;
    public double SaturationHeadway { get; init; } = 2;
    public double UpstreamSpeed { get; init; } = 16.67;
    public double DownstreamSpeed { get; init; } = 16.67;
    public double? UpstreamFlow { get; init; }
    public double? DownstreamFlow { get; init; }
    public SignalInput? WestSignal { get; init; }
    public SignalInput? EastSignal { get; init; }
    public IReadOnlyList<double>? OriginDestinationDemand { get; init; }
    public IReadOnlyList<DiamondApproach> Approaches { get; init; } = [];
    public IReadOnlyList<DiamondSignal> Signals { get; init; } = [];
}
public sealed record DiamondGroup(DiamondLeg Leg, string Code, int Lanes, double Demand, double SaturationFlow,
    SignalTurn Turns, bool EffectiveExclusive)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public DiamondSaturationFactors? SaturationFactors { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public DiamondSharedLaneFactors? SharedLaneFactors { get; init; }
}
public readonly record struct DiamondSaturationFactors(double Turn, double Width, double Grade, double HeavyVehicles);
public readonly record struct DiamondSharedLaneFactors(double LeftFiltered, double LeftRemaining,
    double RightFiltered, double RightRemaining);
public sealed record DiamondLinkQueue(double Length, double BackWaveSpeed, double FrontWaveSpeed,
    double FreeTravelTime, double BackWaveTravelTime, double QueueAtArrival);

public sealed record DiamondGroupResult(DiamondGroup Group, double GreenLoss, double EffectiveGreen,
    double Capacity, double Saturation, double UniformDelay, double IncrementalDelay, double QueueDelay)
{
    public double Delay => UniformDelay + IncrementalDelay + QueueDelay;

    [System.Text.Json.Serialization.JsonIgnore]
    public DiamondLinkQueue? LinkQueue { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool? InitialQueueClears { get; init; }
}
public sealed record DiamondRoute(string Code, double Demand, double? Delay, string? Los, IReadOnlyList<DiamondGroup> Path);
public sealed record DiamondResult(double Demand, double Delay, string Los, double MaximumSaturation,
    IReadOnlyList<DiamondGroupResult> Groups, IReadOnlyList<DiamondRoute> Routes, IReadOnlyList<string> Notices);
public sealed record DiamondIndependentIntersection(int Number, string Name, SignalResult? Result, string? Issue);

public static class DiamondAnalysis
{
    public const string OriginDestinationCodes = "ABCDEFGHIJKLMN";
    private const double HeavyVehicleEquivalentIncrease = .8;
    public const double HeavyVehicleEquivalent = 1 + HeavyVehicleEquivalentIncrease;

    public static DiamondInput ResolveOriginDestination(DiamondInput input)
    {
        if (input.OriginDestinationDemand is not { } volumes) return input;
        if (volumes.Count != OriginDestinationCodes.Length)
            throw new InvalidDataException("기종점 A~N의 교통량을 입력하세요.");
        for (var i = 0; i < volumes.Count; i++)
            if (!double.IsFinite(volumes[i]) || volumes[i] < 0)
                throw new InvalidDataException($"기종점 {OriginDestinationCodes[i]}의 교통량에 0 이상의 수를 입력하세요.");

        double DemandOf(char code) => volumes[code - 'A'];
        double Sum(char first, char second)
        {
            var a = DemandOf(first);
            var b = DemandOf(second);
            var total = a + b;
            if (!double.IsFinite(total))
                throw new InvalidDataException($"기종점 {first}·{second}의 교통량 합계를 확인하세요.");
            // Preserve KHCS's one-decimal precision when both inputs already have it.
            return Math.Round(a, 1) == a && Math.Round(b, 1) == b ? Math.Round(total, 1) : total;
        }
        // Tables 9-3 and 9-4 form the inverse mapping. Left and U-turn are stored separately.
        var approaches = input.Approaches.Select(approach =>
        {
            var (left, through, right, uTurn) = approach.Leg switch
            {
                DiamondLeg.WestRoad => (0d, Sum('I', 'E'), DemandOf('F'), 0d),
                DiamondLeg.WestLink => (Sum('H', 'M'), Sum('J', 'A'), 0d, 0d),
                DiamondLeg.NorthRamp => (DemandOf('D'), DemandOf('L'), DemandOf('C'), DemandOf('N')),
                DiamondLeg.EastLink => (Sum('E', 'N'), Sum('I', 'D'), 0d, 0d),
                DiamondLeg.EastRoad => (0d, Sum('J', 'H'), DemandOf('G'), 0d),
                DiamondLeg.SouthRamp => (DemandOf('A'), DemandOf('K'), DemandOf('B'), DemandOf('M')),
                _ => throw new InvalidDataException("결합부의 접근로 방향을 확인하세요."),
            };
            return approach with { Left = left, Through = through, Right = right, UTurn = uTurn };
        }).ToArray();
        return input with { Approaches = approaches, OriginDestinationDemand = null };
    }

    private static bool Between(double value, double min, double max) => double.IsFinite(value) && value >= min && value <= max;
    private static double LaneWidthFactor(double width) => Math.Min(1, 1 - .35 * (3 - width));
    private static double Cycle(DiamondInput input, DiamondLeg leg) =>
        leg is DiamondLeg.WestRoad or DiamondLeg.WestLink or DiamondLeg.NorthRamp ? input.WestCycle : input.EastCycle;

    public static string LegName(DiamondLeg leg) => leg switch
    {
        DiamondLeg.WestRoad => "교차로1 EB", DiamondLeg.WestLink => "교차로1 WB", DiamondLeg.NorthRamp => "교차로1 SB",
        DiamondLeg.EastLink => "교차로2 EB", DiamondLeg.EastRoad => "교차로2 WB", DiamondLeg.SouthRamp => "교차로2 NB", _ => "",
    };

    private static void Validate(DiamondInput input)
    {
        if (!Between(input.LinkLength, .1, 10000) || !Between(input.PeakHourFactor, .25, 1) || !Between(input.HeavyShare, 0, 1) ||
            !Between(input.BasicSaturationFlow, 1, 3000) || !Between(input.GreenExtension, .1, 10) || !Between(input.StartupLoss, .1, 10) ||
            !Between(input.WestCycle, .1, 300) || !Between(input.EastCycle, .1, 300) || !Between(input.Period, .01, 1) ||
            !Between(input.QueueSpacing, .1, 30) || !Between(input.SaturationHeadway, .01, 10) ||
            !Between(input.UpstreamSpeed, .01, 50) || !Between(input.DownstreamSpeed, .01, 50) ||
            input.UpstreamFlow is double up && !Between(up, .001, 5) || input.DownstreamFlow is double down && !Between(down, .001, 5))
            throw new InvalidDataException("내부링크, 주기 및 분석 조건의 입력 범위를 확인하세요.");
        if (input.Approaches.Count != 6 || input.Approaches.Select(a => a.Leg).Distinct().Count() != 6 ||
            input.Approaches.Any(a => !Enum.IsDefined(a.Leg)))
            throw new InvalidDataException("결합부의 접근로 6개를 확인하세요.");
        foreach (var a in input.Approaches.Where(a => a.Enabled))
        {
            if (a.LeftLanes < 0 || a.ThroughLanes < 0 || a.RightLanes < 0 ||
                !Between(a.UpstreamLinkLength, 0, 10000) || !Between(a.CruiseSpeed, 1, 150) ||
                !double.IsFinite(a.Width) || LaneWidthFactor(a.Width) <= 0 ||
                !Between(a.PeakHourFactor ?? 1, .25, 1) || !Between(a.HeavyShare ?? 0, 0, 1) || !Between(a.Grade, -10, 10) || !Between(a.RedRightFactor, 0, 1) ||
                new[] { a.Left, a.Through, a.Right, a.UTurn }.Any(value => !double.IsFinite(value) || value < 0) ||
                new[] { a.LeftUse, a.ThroughUse, a.RightUse, a.UTurnUse, a.LeftGeometry, a.LeftPedestrians,
                    a.LeftUTurns, a.RightEquivalent }.Any(value => !Between(value, .001, 10)))
                throw new InvalidDataException($"{LegName(a.Leg)}의 차로 및 교통조건을 확인하세요.");
        }
    }

    public static (double L, double T, double R, double U) AdjustedDemand(DiamondApproach a, double phf) => a.PeakHourFactor is { } own && own != phf
        ? AdjustedDemand(a with { PeakHourFactor = null }, own) : a.Enabled
        ? (a.Left * a.LeftUse / phf, a.Through * a.ThroughUse / phf, a.Right * a.RightUse * a.RedRightFactor / phf, a.UTurn * a.UTurnUse / phf)
        : (0, 0, 0, 0);

    // Chapter 9 classifies dedicated, shared and effectively exclusive turning lanes before capacity calculation.
    public static IReadOnlyList<DiamondGroup> LaneGroups(DiamondInput input) =>
        LaneGroups(ResolveOriginDestination(input), betaComparison: false);

    public static IReadOnlyList<DiamondGroup> BetaComparisonLaneGroups(DiamondInput input) =>
        LaneGroups(PrepareBetaInput(ResolveOriginDestination(input)), betaComparison: true);

    private static IReadOnlyList<DiamondGroup> LaneGroups(DiamondInput input, bool betaComparison)
    {
        Validate(input);
        var groups = new List<DiamondGroup>();
        foreach (var approach in input.Approaches)
        {
            var (left, through, right, uTurn) = AdjustedDemand(approach, input.PeakHourFactor);
            left += uTurn;
            var leftEquivalent = approach.LeftGeometry * approach.LeftPedestrians * approach.LeftUTurns;
            var rightEquivalent = approach.RightEquivalent;
            var widthFactor = LaneWidthFactor(approach.Width);
            var gradeFactor = Math.Min(1, 1 - .013 * approach.Grade);
            var heavyVehicleDivisor = 1 + HeavyVehicleEquivalentIncrease * (approach.HeavyShare ?? input.HeavyShare);
            var adjustedBase = input.BasicSaturationFlow * widthFactor * gradeFactor / heavyVehicleDivisor;
            var count = approach.ThroughLanes;
            var sharedLeft = left > 0 && approach.LeftLanes == 0;
            var sharedRight = right > 0 && approach.RightLanes == 0;

            (bool Exclusive, double Filtered, double Remaining) Classify(double turn, double equivalent)
            {
                if (count < 2 || turn <= 0) return (false, 0, 0);
                var filtered = 3600 * through / (Cycle(input, approach.Leg) * count * turn);
                var remaining = through / (count - 1) - equivalent * turn;
                // The filtered stream must leave enough through demand to form a separate group.
                return ((betaComparison || filtered < through) && remaining < filtered, filtered, remaining);
            }

            var (exclusiveLeft, leftFiltered, leftRemaining) = sharedLeft ? Classify(left, leftEquivalent) : (false, 0d, 0d);
            var (exclusiveRight, rightFiltered, rightRemaining) = sharedRight ? Classify(right, rightEquivalent) : (false, 0d, 0d);
            var leftFilter = exclusiveLeft ? leftFiltered : 0;
            var rightFilter = exclusiveRight ? rightFiltered : 0;
            var sharedFactors = sharedLeft || sharedRight
                ? new DiamondSharedLaneFactors(leftFiltered, leftRemaining, rightFiltered, rightRemaining) : (DiamondSharedLaneFactors?)null;
            void Add(string code, int lanes, double volume, double turnFactor, SignalTurn turns, bool exclusive = false) =>
                groups.Add(new(approach.Leg, code, lanes, volume, adjustedBase * lanes * turnFactor, turns, exclusive)
                {
                    SaturationFactors = new(turnFactor, widthFactor, gradeFactor, 1 / heavyVehicleDivisor),
                    SharedLaneFactors = sharedFactors,
                });
            if (!betaComparison && exclusiveLeft && exclusiveRight && (count == 2 || leftFilter + rightFilter >= through))
            {
                (exclusiveLeft, leftFilter) = (false, 0);
                (exclusiveRight, rightFilter) = (false, 0);
            }
            if (left > 0 && (!sharedLeft || exclusiveLeft))
                Add("LT", sharedLeft ? 1 : approach.LeftLanes, left + leftFilter, 1 / leftEquivalent, SignalTurn.Left, sharedLeft);
            if (right > 0 && (!sharedRight || exclusiveRight))
                Add("RT", sharedRight ? 1 : approach.RightLanes, right + rightFilter, 1 / rightEquivalent, SignalTurn.Right, sharedRight);
            count -= (exclusiveLeft ? 1 : 0) + (exclusiveRight ? 1 : 0);
            sharedLeft &= !exclusiveLeft;
            sharedRight &= !exclusiveRight;
            var remaining = through - leftFilter - rightFilter + (sharedLeft ? left : 0) + (sharedRight ? right : 0);
            if (remaining <= 0 || betaComparison && count <= 0) continue;
            if (count <= 0) throw new InvalidDataException($"{LegName(approach.Leg)}의 교통량에 대응하는 차로가 없습니다.");
            var equivalentDemand = remaining + (sharedLeft ? left * (leftEquivalent - 1) : 0) +
                (sharedRight ? right * (rightEquivalent - 1) : 0);
            Add(sharedRight ? "TR" : sharedLeft ? "LT" : "TH", count, remaining, remaining / equivalentDemand,
                SignalTurn.Through | (sharedLeft ? SignalTurn.Left : 0) | (sharedRight ? SignalTurn.Right : 0));
        }
        return groups;
    }

    public static DiamondResult Calculate(DiamondInput input)
    {
        if (RequiresIndependentAnalysis(input.LinkLength))
            throw new InvalidDataException("내부링크가 200m 이상입니다. 제8장 신호교차로 입력을 연결해 교차로별로 분석하세요.");
        return CalculateCombined(ResolveOriginDestination(input), betaComparison: false);
    }

    public static bool RequiresIndependentAnalysis(double linkLength) => linkLength >= 200;

    public static IReadOnlyList<DiamondIndependentIntersection> CalculateIndependent(DiamondInput input)
    {
        if (!Between(input.LinkLength, 200, 10000))
            throw new InvalidDataException("제8장 독립 분석에는 200~10,000m의 교차로 간 거리를 입력하세요.");

        static DiamondIndependentIntersection Evaluate(int number, string name, SignalInput? signal)
        {
            var label = !string.IsNullOrWhiteSpace(name) ? name : signal?.Name ?? "";
            if (string.IsNullOrWhiteSpace(label)) label = $"교차로{number}";
            if (signal is null) return new(number, label, null, "제8장 신호교차로 파일을 연결하세요.");
            try { return new(number, label, SignalAnalysis.Calculate(signal), null); }
            catch (InvalidDataException error) { return new(number, label, null, error.Message); }
        }

        return [Evaluate(1, input.WestName, input.WestSignal), Evaluate(2, input.EastName, input.EastSignal)];
    }

    public static DiamondResult CalculateBetaComparison(DiamondInput input)
    {
        input = ResolveOriginDestination(input);
        var betaInput = PrepareBetaInput(input);
        var result = CalculateCombined(betaInput, betaComparison: true);
        var notices = result.Notices.ToList();
        if (betaInput.LinkLength != input.LinkLength)
            notices.Add($"내부링크 길이 {input.LinkLength:G}m를 베타 화면의 {betaInput.LinkLength:G}m로 적용했습니다.");
        var changed = BetaPrecisionChanges(input with { LinkLength = betaInput.LinkLength }, betaInput);
        if (changed.Count > 0)
            notices.Add($"베타 화면의 입력 정밀도를 적용한 항목 · {string.Join(", ", changed)}");
        return result with { Notices = notices.ToArray() };
    }

    // The beta opens file values into formatted text boxes and grid cells before it calculates.
    internal static DiamondInput PrepareBetaInput(DiamondInput input)
    {
        var activeSignals = LaneGroups(input, betaComparison: true).Select(group => (group.Leg, group.Code)).ToHashSet();
        static double Fixed(double value, string pattern) =>
            double.Parse(value.ToString(pattern, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return input with
        {
            LinkLength = Fixed(input.LinkLength, "0.#"),
            BasicSaturationFlow = Fixed(input.BasicSaturationFlow, "0"),
            PeakHourFactor = Fixed(input.PeakHourFactor, "0.###"),
            HeavyShare = Fixed(input.HeavyShare, "0.####"),
            WestCycle = Fixed(input.WestCycle, "0.#"),
            EastCycle = Fixed(input.EastCycle, "0.#"),
            Period = Fixed(input.Period, "0.###"),
            GreenExtension = Fixed(input.GreenExtension, "0.#"),
            StartupLoss = Fixed(input.StartupLoss, "0.#"),
            QueueSpacing = Fixed(input.QueueSpacing, "0.##"),
            SaturationHeadway = Fixed(input.SaturationHeadway, "0.##"),
            UpstreamSpeed = Fixed(input.UpstreamSpeed, "0.##"),
            DownstreamSpeed = Fixed(input.DownstreamSpeed, "0.##"),
            UpstreamFlow = input.UpstreamFlow is double up ? Fixed(up, "0.###") : null,
            DownstreamFlow = input.DownstreamFlow is double down ? Fixed(down, "0.###") : null,
            Approaches = input.Approaches.Select(approach => approach with
            {
                Left = Fixed(approach.Left, "0.#"), Through = Fixed(approach.Through, "0.#"),
                Right = Fixed(approach.Right, "0.#"), UTurn = Fixed(approach.UTurn, "0.#"),
                Width = Fixed(approach.Width, "0.##"), Grade = Fixed(approach.Grade, "0.##"),
                LeftUse = Fixed(approach.LeftUse, "0.###"), ThroughUse = Fixed(approach.ThroughUse, "0.###"),
                RightUse = Fixed(approach.RightUse, "0.###"), RedRightFactor = Fixed(approach.RedRightFactor, "0.###"),
                LeftGeometry = Fixed(approach.LeftGeometry, "0.###"), LeftPedestrians = Fixed(approach.LeftPedestrians, "0.###"),
                LeftUTurns = Fixed(approach.LeftUTurns, "0.###"), RightEquivalent = Fixed(approach.RightEquivalent, "0.###"),
                UpstreamLinkLength = Fixed(approach.UpstreamLinkLength, "0.#"),
                CruiseSpeed = Fixed(approach.CruiseSpeed, "0.#"),
            }).ToArray(),
            Signals = input.Signals.Select(signal => activeSignals.Contains((signal.Leg, signal.Group)) ? signal with
            {
                Green = Fixed(signal.Green, "0.#"), OverlapGreen = Fixed(signal.OverlapGreen, "0.#"),
                LinkQueue = Fixed(signal.LinkQueue, "0.##"), InitialQueue = Fixed(signal.InitialQueue, "0.##"),
            } : signal).ToArray(),
        };
    }

    internal static IReadOnlyList<string> BetaPrecisionChanges(DiamondInput input, DiamondInput normalized)
    {
        var changes = new List<string>();
        if ((normalized with { Approaches = input.Approaches, Signals = input.Signals }) != input)
            changes.Add("기본 분석·내부링크 조건");
        if (!normalized.Approaches.SequenceEqual(input.Approaches))
            changes.Add("접근로 제원·이동류 교통량·보정계수");
        if (!normalized.Signals.SequenceEqual(input.Signals))
            changes.Add("차로군 신호·대기행렬");
        return changes;
    }

    private static DiamondResult CalculateCombined(DiamondInput input, bool betaComparison)
    {
        var groups = LaneGroups(input, betaComparison);
        if (groups.Count == 0) throw new InvalidDataException("한 개 이상의 이동류에 교통량을 입력하세요.");
        if (input.Signals.Select(s => (s.Leg, s.Group)).Distinct().Count() != input.Signals.Count)
            throw new InvalidDataException("차로군의 신호 입력이 중복됩니다.");
        var timings = input.Signals.ToDictionary(signal => (signal.Leg, signal.Group));
        var results = groups.Select(group => AnalyzeGroup(input, group, timings.GetValueOrDefault((group.Leg, group.Code)))).ToArray();
        var demand = input.Approaches.ToDictionary(a => a.Leg, a => AdjustedDemand(a, input.PeakHourFactor));
        var w = demand[DiamondLeg.WestRoad];
        var wl = demand[DiamondLeg.WestLink];
        var n = demand[DiamondLeg.NorthRamp];
        var el = demand[DiamondLeg.EastLink];
        var e = demand[DiamondLeg.EastRoad];
        var s = demand[DiamondLeg.SouthRamp];
        var eastboundLeft = el.L - n.U;
        var westboundLeft = wl.L - s.U;
        var eastboundThrough = el.T - n.L;
        var westboundThrough = wl.T - s.L;
        (string Code, double Volume)[] residuals =
            [("E", eastboundLeft), ("H", westboundLeft), ("I", eastboundThrough), ("J", westboundThrough)];
        const double volumeTolerance = 1e-9;
        var negativeResiduals = residuals.Where(route => route.Volume < -volumeTolerance).ToArray();

        var notices = new List<string>();
        if (betaComparison)
        {
            notices.Add("KHCS 베타 비교 · 베타의 차로군 분류와 기종점 집계 기준을 적용했습니다.");
            notices.AddRange(negativeResiduals.Select(route => $"기종점 {route.Code}의 음수 보정교통량을 0으로 적용했습니다."));
        }
        if (RequiresIndependentAnalysis(input.LinkLength)) notices.Add("제8장 개별 교차로 분석 대상입니다.");

        DiamondGroupResult? Resolve((DiamondLeg Leg, SignalTurn Turn) step)
        {
            if (!betaComparison)
                return results.FirstOrDefault(row => row.Group.Leg == step.Leg && row.Group.Turns.HasFlag(step.Turn));
            var code = step.Turn switch { SignalTurn.Left => "LT", SignalTurn.Right => "RT", _ => "TH" };
            return results.FirstOrDefault(row => row.Group.Leg == step.Leg && row.Group.Code == code) ??
                results.FirstOrDefault(row => row.Group.Leg == step.Leg && row.Group.Turns.HasFlag(SignalTurn.Through));
        }

        DiamondRoute Route(string code, double volume, params (DiamondLeg Leg, SignalTurn Turn)[] path)
        {
            if (!betaComparison && volume < -volumeTolerance)
            {
                var issues = string.Join(" ", negativeResiduals.Select(route => $"기종점 {route.Code}의 보정교통량이 음수입니다."));
                throw new InvalidDataException($"{issues} 해당 두 교차로의 이동류 교통량과 보정계수를 확인하세요.");
            }
            var matched = path.Select(Resolve).OfType<DiamondGroupResult>().ToArray();
            if (volume > volumeTolerance && matched.Length < path.Length)
            {
                if (!betaComparison)
                    throw new InvalidDataException($"기종점 {code}의 통과 경로에 대응하는 차로군이 없습니다. 접근로와 이동류 교통량을 확인하세요.");
                notices.Add($"기종점 {code}의 경로에서 차로군 {matched.Length}/{path.Length}개의 지체를 확인했습니다.");
            }
            var hasDelay = betaComparison ? matched.Length > 0 : matched.Length == path.Length;
            double? delay = hasDelay ? matched.Sum(r => r.Delay) : null;
            return new(code, Math.Max(0, volume), delay, delay is double d ? Los(d) : null, matched.Select(r => r.Group).ToArray());
        }

        // The fourteen origin-destination movements are defined by Table 9-3.
        const SignalTurn left = SignalTurn.Left, through = SignalTurn.Through, right = SignalTurn.Right;
        const DiamondLeg westRoad = DiamondLeg.WestRoad, westLink = DiamondLeg.WestLink, north = DiamondLeg.NorthRamp;
        const DiamondLeg eastRoad = DiamondLeg.EastRoad, eastLink = DiamondLeg.EastLink, south = DiamondLeg.SouthRamp;
        DiamondRoute[] routes =
        [
            Route("A", s.L, (south, left), (westLink, through)), Route("B", s.R, (south, right)),
            Route("C", n.R, (north, right)), Route("D", n.L, (north, left), (eastLink, through)),
            Route("E", eastboundLeft, (westRoad, through), (eastLink, left)), Route("F", w.R, (westRoad, right)),
            Route("G", e.R, (eastRoad, right)), Route("H", westboundLeft, (eastRoad, through), (westLink, left)),
            Route("I", eastboundThrough, (westRoad, through), (eastLink, through)),
            Route("J", westboundThrough, (eastRoad, through), (westLink, through)),
            Route("K", s.T, (south, through)), Route("L", n.T, (north, through)),
            Route("M", s.U, (south, left), (westLink, left)), Route("N", n.U, (north, left), (eastLink, left)),
        ];
        var evaluated = routes.Where(route => route.Demand > 0 && route.Delay.HasValue).ToArray();
        var total = evaluated.Sum(route => route.Demand);
        if (total <= 0 && !betaComparison) throw new InvalidDataException("지체를 산정할 기종점 이동류가 없습니다.");
        var average = total > 0 ? evaluated.Sum(route => route.Demand * route.Delay!.Value) / total : 0;
        return new(total, average, Los(average), results.Max(result => result.Saturation), results, routes, notices);
    }

    private static DiamondGroupResult AnalyzeGroup(DiamondInput input, DiamondGroup group, DiamondSignal? signal)
    {
        var cycle = Cycle(input, group.Leg);
        var label = $"{LegName(group.Leg)}-{group.Code}";
        if (signal is null || !Between(signal.Green, .1, cycle) || !Between(signal.LinkQueue, 0, 500) ||
            !Between(signal.OverlapGreen, 0, 300) || !Between(signal.InitialQueue, 0, 500) || !Enum.IsDefined(signal.Role))
            throw new InvalidDataException($"{label} 차로군의 신호조건을 확인하세요.");

        DiamondLinkQueue? linkQueue = null;
        var loss = RequiresIndependentAnalysis(input.LinkLength) ? 0 : signal.Role switch
        {
            DiamondLinkRole.Upstream => QueueGreenLoss(input, signal.LinkQueue, out linkQueue),
            DiamondLinkRole.Downstream => Math.Max(0, signal.OverlapGreen - signal.LinkQueue * input.SaturationHeadway),
            _ => 0,
        };
        var green = signal.Green + input.GreenExtension - input.StartupLoss - loss;
        if (green <= 0) throw new InvalidDataException($"{label} 차로군의 유효녹색시간이 0초 이하입니다.");
        var greenRatio = green / cycle;
        var capacity = group.SaturationFlow * greenRatio;
        var saturation = group.Demand / capacity;
        var period = input.Period;
        var queue = signal.InitialQueue;
        var red = Math.Max(0, cycle - green);
        var spare = capacity - group.Demand;
        var uniform = greenRatio >= .9999 ? 0 : .5 * cycle * Math.Pow(1 - greenRatio, 2) / (1 - Math.Min(1, saturation) * greenRatio);
        var oversaturation = saturation - 1;
        var incremental = 900 * period * (oversaturation + Math.Sqrt(oversaturation * oversaturation + 4 * saturation / (capacity * period)));
        var added = 0d;
        bool? initialQueueClears = null;
        if (queue > 0)
        {
            var clears = spare > 0 && queue <= spare * period;
            initialQueueClears = clears;
            if (clears)
            {
                var reserve = 1 - group.Demand / group.SaturationFlow;
                uniform = red * red / (2 * cycle * reserve) + queue * red / (2 * period * group.SaturationFlow * reserve);
                added = 1800 * queue * queue / (capacity * period * spare);
            }
            else
            {
                uniform = red / 2;
                added = 3600 * queue / capacity - 1800 * period * Math.Max(0, 1 - saturation);
            }
        }
        return new(group, loss, green, capacity, saturation, uniform, incremental, Math.Max(0, added))
            { LinkQueue = linkQueue, InitialQueueClears = initialQueueClears };
    }

    private static double QueueGreenLoss(DiamondInput input, double queued, out DiamondLinkQueue details)
    {
        var length = queued * input.QueueSpacing;
        var free = input.LinkLength - length;
        double Wave(double flow, double speed) => flow / (1 / input.QueueSpacing - flow / speed);
        var back = Wave(input.UpstreamFlow ?? 1 / input.SaturationHeadway, input.UpstreamSpeed);
        var front = Wave(input.DownstreamFlow ?? 1 / input.SaturationHeadway, input.DownstreamSpeed);
        if (!double.IsFinite(back) || !double.IsFinite(front) || back <= 0 || front <= 0)
            throw new InvalidDataException("내부링크 포화교통류율, 차간거리 및 순행속도의 조합을 확인하세요.");
        var remaining = length - front * free / input.UpstreamSpeed;
        details = new(length, -back, -front, free / input.UpstreamSpeed, free / back, remaining);
        return remaining < 0 ? 0 : Math.Max(0, (remaining + (back - front) * free / back) / front);
    }

    public static string Los(double delay) => ResultNumber.Judgment(delay) switch
    {
        <= 22 => "A", <= 45 => "B", <= 75 => "C", <= 105 => "D", <= 150 => "E",
        <= 330 => "F", <= 510 => "FF", _ => "FFF",
    };
}
