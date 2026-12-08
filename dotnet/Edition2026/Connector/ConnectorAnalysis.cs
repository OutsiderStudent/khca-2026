namespace Khcm.Edition2026;

public enum ConnectorType { Merge, Diverge }
public enum ConnectorSide { Right, Left }
public enum ConnectorProcedure { InfluenceArea, DownstreamBasic, RampCapacity, Weaving, MajorMerge, MajorDiverge }

public sealed record ConnectorMajorRoad(int Lanes, int DesignSpeed = 100, decimal Capacity = 0)
{
    internal bool IsValid => Lanes is >= 1 and <= 10 && DesignSpeed is 80 or 100 or 120 && Capacity is >= 0 and <= 100000;
}

public sealed record ConnectorMajorJunction(ConnectorMajorRoad Main, ConnectorMajorRoad Branch, ConnectorMajorRoad Through);

public sealed record ConnectorGrade(decimal Percent, decimal Length)
{
    internal bool IsValid => Percent is >= 0 and <= 100 && Length is >= 0 and <= 100000;
}

public sealed record ConnectorTraffic(decimal Volume = 0, decimal Middle = 0, decimal Light = 0, decimal Heavy = 0)
{
    public ConnectorGrade? Grade { get; init; }

    internal bool IsValid => Volume is >= 0 and <= 10000000 && Middle is >= 0 and <= 100 &&
        Light is >= 0 and <= 100 && Heavy is >= 0 and <= 100 && Middle + Light + Heavy <= 100;
}

public sealed record ConnectorInput
{
    public const decimal AdjacentDistanceLimit = 500;
    public string Name { get; init; } = "";
    public string Route { get; init; } = "";
    public HighwayMode Mode { get; init; }
    public ConnectorType Type { get; init; }
    public ConnectorSide Side { get; init; }
    public bool ChangesMainlineLanes { get; init; }
    public decimal PairedJunctionDistance { get; init; }
    public ConnectorMajorJunction? Major { get; init; }
    public bool HasAdjacentRamp { get; init; }
    public int MainLanes { get; init; } = 3;
    public int RampLanes { get; init; } = 1;
    public decimal MainSpeed { get; init; } = 100;
    public decimal RampSpeed { get; init; } = 60;
    public decimal Length { get; init; } = 200;
    public decimal SecondLength { get; init; }
    public bool SecondLengthMissing { get; init; }
    public decimal Distance { get; init; } = 300;
    public decimal Slope { get; init; }
    public decimal SlopeLength { get; init; }
    public bool? KhcsSlopingTerrain { get; init; }
    public decimal Phf { get; init; } = .95m;
    public HighwayServiceLevel Target { get; init; } = HighwayServiceLevel.C;
    public HighwayDesignDemand Demand { get; init; }
    public decimal K { get; init; } = .14m;
    public decimal D { get; init; } = .65m;
    public ConnectorTraffic Main { get; init; } = new();
    public ConnectorTraffic Ramp { get; init; } = new();
    public ConnectorTraffic Adjacent { get; init; } = new();

    public bool UsesAadt => Mode != HighwayMode.Operation && Demand == HighwayDesignDemand.Aadt;
    internal bool UsesAdjacentRamp => HasAdjacentRamp && Distance <= AdjacentDistanceLimit;
    internal ConnectorGrade GradeFor(ConnectorTraffic traffic) => traffic.Grade ?? new(Slope, SlopeLength);
    internal bool IsKhcsSlope => KhcsSlopingTerrain ?? GradeFor(Main).Percent >= 2;

    internal void Validate()
    {
        if (Name is null || Route is null || !Enum.IsDefined(Mode) || !Enum.IsDefined(Type) || !Enum.IsDefined(Side) ||
            !Enum.IsDefined(Demand) ||
            Target is < HighwayServiceLevel.A or > HighwayServiceLevel.D || MainLanes is < 2 or > 5 || RampLanes is < 1 or > 2)
            throw new InvalidDataException("접속 형태, 편도 본선 2~5차로, 연결로 1~2차로 및 목표 LOS를 확인하세요.");
        if (MainSpeed is < 90 or > 120 || RampSpeed is <= 0 or > 120 || Length is < 0 or > 10000 ||
            SecondLength is < 0 or > 10000 || Distance is < 0 or > 10000 || PairedJunctionDistance is < 0 or > 10000 || Slope is < 0 or > 100 ||
            SlopeLength is < 0 or > 100000)
            throw new InvalidDataException("속도·경사·길이를 확인하세요. 본선은 90~120km/h, 거리 입력은 최대 10,000m입니다.");
        if (Phf is <= 0 or > 1 || K is <= 0 or > 1 || D is <= 0 or > 1 ||
            Main is not { IsValid: true } || Ramp is not { IsValid: true } || Adjacent is not { IsValid: true })
            throw new InvalidDataException("PHF·K·D는 0 초과 1 이하이며, 각 교통류의 중차량 비율 합은 100% 이하여야 합니다.");
        if (Main.Grade is { IsValid: false } || Ramp.Grade is { IsValid: false } || Adjacent.Grade is { IsValid: false })
            throw new InvalidDataException("교통류별 경사도는 0~100%, 경사구간 길이는 0~100,000m로 입력하세요.");
        if (Major is not null && Major is not { Main.IsValid: true, Branch.IsValid: true, Through.IsValid: true })
            throw new InvalidDataException("고속도로 간 접속부의 도로별 차로 수, 설계속도와 용량을 확인하세요.");
    }
}

public sealed record ConnectorFlow(double Hourly, double Peak, double HeavyVehicleFactor);
public sealed record ConnectorCapacity(string Name, double Flow, double Capacity)
{
    public bool Pass => Flow < Capacity;
}

public sealed record ConnectorDesignResult(double? MinimumLength, double? RecommendedLength);
public sealed record ConnectorResult(ConnectorInput Input, ConnectorFlow Main, ConnectorFlow Ramp,
    ConnectorFlow? Adjacent, double InfluenceRatio, double OuterLaneFlow, double EffectiveLength,
    ConnectorCapacity[] Checks, double? Density, string Los, ConnectorDesignResult? Design = null)
{
    public double Observed => Input.Type == ConnectorType.Merge ? Main.Hourly + Ramp.Hourly : Main.Hourly;
    public double FifthLaneFlow { get; init; }
    public double EffectiveMainFlow => Main.Peak - FifthLaneFlow;
    public ConnectorProcedure Procedure { get; init; }
    public bool IsBetaComparison { get; init; }
}

public static class ConnectorAnalysis
{
    private static readonly double[] DensityLimit = [6, 12, 17, 22];
    private static readonly double[] TwoLaneMerge = [1, .600, .386];
    private static readonly double[] TwoLaneDiverge = [1, .450, .268];

    public static bool CanCompareWithBeta(ConnectorInput input)
    {
        if (input is not { Side: ConnectorSide.Right, MainLanes: >= 2 and <= 4, RampLanes: 1,
            Major: null, ChangesMainlineLanes: false, PairedJunctionDistance: 0, UsesAadt: false } ||
            input.Mode == HighwayMode.Design && input.Target is not (HighwayServiceLevel.C or HighwayServiceLevel.D))
            return false;
        var grade = input.GradeFor(input.Main);
        return input.GradeFor(input.Ramp) == grade && (!input.HasAdjacentRamp || input.GradeFor(input.Adjacent) == grade);
    }

    public static ConnectorResult Calculate(ConnectorInput input) => Calculate(input, betaComparison: false);

    public static ConnectorResult CalculateBetaComparison(ConnectorInput input)
    {
        if (!CanCompareWithBeta(input))
            throw new InvalidDataException("KHCS 베타 비교는 공통 경사를 사용하는 편도 본선 2~4차로·우측 연결로 1차로 합류부와 분류부에서 사용할 수 있습니다.");
        if (input.Ramp.Volume <= 0)
            throw new InvalidDataException("KHCS 베타 비교에서 연결로 교통량은 0보다 커야 합니다.");
        return Calculate(input, betaComparison: true);
    }

    internal static void ValidateOrdinaryGeometry(ConnectorInput input)
    {
        if (input.Side == ConnectorSide.Left && input.MainLanes > 4)
            throw new InvalidDataException("편람 표 3B-5의 좌측 접속 분석은 편도 본선 2~4차로에 적용됩니다.");
        if (input.RampLanes == 2 && input.SecondLengthMissing && input.SecondLength == 0)
            throw new InvalidDataException("KHCS 파일에 2차로 연결로의 L2가 기록되어 있지 않습니다. 편람 제3장 부록의 추가 길이 L2를 입력하세요.");
        if (input.Mode == HighwayMode.Design && input.Length > 1000)
            throw new InvalidDataException("길이 설계의 최소 검토 길이는 1,000m 이하여야 합니다.");
    }

    private static ConnectorResult Calculate(ConnectorInput input, bool betaComparison)
    {
        input.Validate();
        if (!input.ChangesMainlineLanes && input.Major is null)
        {
            ValidateOrdinaryGeometry(input);
            if (!betaComparison && input.HasAdjacentRamp && !input.UsesAdjacentRamp)
                input = input with { HasAdjacentRamp = false };
            if (input.Main.Volume <= 0 || input.HasAdjacentRamp && input.Distance <= 0)
                throw new InvalidDataException("본선 교통량과 적용되는 인접 거리를 0보다 크게 입력하세요.");
            if (!betaComparison && input.Type == ConnectorType.Diverge && input.Ramp.Volume > input.Main.Volume)
                throw new InvalidDataException("분류 연결로 교통량은 분류 전 본선 교통량에 포함됩니다. 두 입력을 확인하세요.");
        }

        var main = ConvertTraffic(input, input.Main, "본선", betaComparison);
        var ramp = ConvertTraffic(input, input.Ramp, "연결로", betaComparison);
        if (input.Major is { } geometry &&
            !(input.ChangesMainlineLanes && input.PairedJunctionDistance is > 0 and <= 750))
            return EvaluateMajor(input, geometry, main, ramp);
        if (input.ChangesMainlineLanes)
        {
            // Appendix B.4 directs a paired junction within 750 m to the weaving procedure.
            var procedure = input.PairedJunctionDistance is > 0 and <= 750 ? ConnectorProcedure.Weaving
                : (input.Type, input.RampLanes) switch
                {
                    (ConnectorType.Merge, 1) => ConnectorProcedure.DownstreamBasic,
                    (ConnectorType.Diverge, 1) => ConnectorProcedure.RampCapacity,
                    (ConnectorType.Merge, _) => ConnectorProcedure.MajorMerge,
                    _ => ConnectorProcedure.MajorDiverge,
                };
            ConnectorCapacity[] checks = (procedure is ConnectorProcedure.DownstreamBasic or ConnectorProcedure.RampCapacity)
                ? [CheckCapacity(input.Type == ConnectorType.Merge ? "유입 연결로" : "유출 연결로", ramp.Peak, RampCapacity(input))]
                : [];
            return new(input, main, ramp, null, 0, 0, 0, checks, null, "")
            {
                Procedure = procedure,
            };
        }
        var adjacent = input.HasAdjacentRamp ? ConvertTraffic(input, input.Adjacent, "인접 연결로", betaComparison) : null;
        if (!betaComparison && input.Type == ConnectorType.Diverge && ramp.Peak > main.Peak)
            throw new InvalidDataException("보정 후 유출 수요가 분류 전 본선 수요보다 큽니다. 교통량과 중차량 비율을 확인하세요.");

        var fifthLaneFlow = input.MainLanes == 5 ? EstimateFifthLaneFlow(input.Type, main.Peak) : 0;
        if (!betaComparison && input.Type == ConnectorType.Diverge && ramp.Peak > main.Peak - fifthLaneFlow)
            throw new InvalidDataException("유출 수요가 편람 부록 B.2의 유효 4차로 교통량을 초과합니다. 차로별 교통량을 확인하세요.");
        ConnectorResult At(double length) => Evaluate(input, main, ramp, adjacent, fifthLaneFlow, length, betaComparison);
        var initial = At((double)input.Length);
        if (input.Mode != HighwayMode.Design) return initial;

        if (betaComparison && initial.Los == "F") return initial with { Design = new(null, null) };
        var minimum = betaComparison ? input.Length > 0 ? (double)input.Length : 50 : Math.Max(1, Math.Ceiling((double)input.Length));
        var limit = DensityLimit[(int)input.Target];
        bool Meets(ConnectorResult candidate) => candidate.Density is { } density && density <= limit;
        double? exact = null;
        for (var meters = minimum; meters <= 1000; meters++)
        {
            if (!Meets(At(meters))) continue;
            exact = meters;
            break;
        }
        var firstRecommended = betaComparison ? minimum : exact;
        if (firstRecommended is null) return initial with { Design = new(null, null) };

        for (var meters = Math.Ceiling(firstRecommended.Value / 50) * 50; meters <= 1000; meters += 50)
        {
            var candidate = At(meters);
            if (Meets(candidate)) return candidate with { Design = new(exact, meters) };
        }
        var fallback = betaComparison ? At(minimum) : initial;
        return fallback with { Design = new(exact, null) };
    }

    internal static ConnectorFlow ConvertTraffic(ConnectorInput input, ConnectorTraffic traffic, string label, bool betaComparison = false)
    {
        var grade = input.GradeFor(traffic);
        var slope = betaComparison ? input.IsKhcsSlope : grade.Percent >= 2;
        if (slope && grade.Length <= 0)
            throw new InvalidDataException($"{label}을 경사지로 분석하려면 경사구간 길이를 0보다 크게 입력하세요.");
        var demandScale = input.UsesAadt ? input.K * input.D : 1;
        var percent = slope ? Math.Max(2, grade.Percent) : 0;
        var factor = HighwayAnalysis.HeavyVehicles(percent, grade.Length, traffic.Light, traffic.Middle, traffic.Heavy,
            capComposition: betaComparison).Factor;
        var hourly = (double)(traffic.Volume * demandScale);
        return new(hourly, hourly / ((double)input.Phf * factor), factor);
    }

    private static ConnectorResult EvaluateMajor(ConnectorInput input, ConnectorMajorJunction geometry,
        ConnectorFlow main, ConnectorFlow branch)
    {
        static double Capacity(ConnectorMajorRoad road) => road.Capacity > 0
            ? (double)road.Capacity : road.Lanes * HighwayAnalysis.BasicLaneCapacity(road.DesignSpeed);
        if (main.Hourly <= 0 || input.Type == ConnectorType.Diverge && (branch.Hourly > main.Hourly || branch.Peak > main.Peak))
            throw new InvalidDataException("본선 교통량을 입력하고 분류부의 유출 교통량이 분류 전 본선 교통량 이하인지 확인하세요.");

        var merge = input.Type == ConnectorType.Merge;
        var laneSum = merge ? geometry.Main.Lanes + geometry.Branch.Lanes : geometry.Through.Lanes + geometry.Branch.Lanes;
        if (merge ? geometry.Through.Lanes != laneSum && geometry.Through.Lanes != laneSum - 1
            : laneSum < geometry.Main.Lanes)
            throw new InvalidDataException("부록 B.5의 합류 전후 또는 분류 전후 차로 수를 확인하세요.");

        ConnectorCapacity[] checks = merge
            ? [CheckCapacity("합류 전 본선", main.Peak, Capacity(geometry.Main)),
                CheckCapacity("합류 전 유입 고속도로", branch.Peak, Capacity(geometry.Branch)),
                CheckCapacity("합류 후 본선", main.Peak + branch.Peak, Capacity(geometry.Through))]
            : [CheckCapacity("분류 전 본선", main.Peak, Capacity(geometry.Main)),
                CheckCapacity("분류 후 본선", main.Peak - branch.Peak, Capacity(geometry.Through)),
                CheckCapacity("분류 후 유출 고속도로", branch.Peak, Capacity(geometry.Branch))];
        return new(input, main, branch, null, 0, 0, 0, checks, merge ? null : .0109 * main.Peak / geometry.Main.Lanes, "")
        {
            Procedure = merge ? ConnectorProcedure.MajorMerge : ConnectorProcedure.MajorDiverge,
        };
    }

    private static double EstimateFifthLaneFlow(ConnectorType type, double flow) =>
        // Appendix B.2, Tables 3B-3 and 3B-4. The thresholds are passenger-car flows after conversion.
        type == ConnectorType.Merge
            ? flow switch { < 5500 => .220 * flow, < 6500 => .240 * flow, < 7500 => .270 * flow, < 8500 => .285 * flow, _ => 2500 }
            : flow switch { < 4000 => 0, < 6000 => .100 * flow, < 7000 => .150 * flow, _ => .200 * flow };

    private static double RampCapacity(ConnectorInput input) => input.RampLanes * RampLaneCapacity(input.RampSpeed);

    private static ConnectorCapacity CheckCapacity(string name, double flow, double capacity, bool betaComparison = false)
    {
        // Equations 3-19 through 3-24 require demand strictly below capacity.
        if (!betaComparison && flow > 0 && flow < capacity && HighwayAnalysis.CapacityRatio(capacity, flow) == 1)
            flow = capacity;
        return new(name, flow, capacity);
    }

    internal static int RampLaneCapacity(decimal speed) =>
        speed switch { <= 40 => 1600, <= 50 => 1700, <= 60 => 1800, <= 70 => 1900, _ => 2000 };

    internal static int MainlineLaneCapacity(decimal speed) => speed switch { <= 90 => 2100, <= 100 => 2200, <= 110 => 2250, _ => 2300 };

    private static ConnectorResult Evaluate(ConnectorInput input, ConnectorFlow main, ConnectorFlow ramp,
        ConnectorFlow? adjacent, double fifthLaneFlow, double length, bool betaComparison)
    {
        var merge = input.Type == ConnectorType.Merge;
        var vf = main.Peak - fifthLaneFlow;
        var vr = ramp.Peak;
        var mainLanes = Math.Min(input.MainLanes, 4);
        var neighbor = adjacent is null ? 0 : adjacent.Peak / (double)input.Distance;
        var effectiveLength = input.RampLanes == 2 ? 2 * length + (double)input.SecondLength : length;
        var proportion = input.RampLanes == 2
            ? (merge ? TwoLaneMerge : TwoLaneDiverge)[mainLanes - 2]
            : (mainLanes, merge, input.HasAdjacentRamp) switch
            {
                (2, _, _) => 1,
                (3, true, false) => .667 - .000064 * vr + .000020 * length,
                (3, true, true) => .726 - .000032 * (vr + vf) - .0291 * neighbor,
                (4, true, _) => .498 - .000139 * vr + .0126 * length / (double)input.RampSpeed,
                (3, false, false) => .730 - .000033 * vf - .000175 * vr,
                (3, false, true) => .861 - .000085 * vf + .00985 * neighbor,
                // Equation 3-10 uses 4.00e-6. The KHCS beta uses 4.30e-6.
                (4, false, _) => .535 - (betaComparison ? .0000043 : .000004) * vf - .000111 * vr + .000013 * length,
                _ => throw new InvalidDataException("지원하는 본선 차로 수를 선택하세요."),
            };
        // The regression estimates a share of traffic.
        if (input.Side == ConnectorSide.Left)
        {
            // Table 3B-5 converts the two right lanes to the two left lanes.
            proportion *= (mainLanes, merge) switch
            {
                (3, true) => 1.12, (3, false) => 1.05,
                (4, true) => 1.20, (4, false) => 1.10,
                _ => 1,
            };
        }
        if (!betaComparison) proportion = Math.Clamp(proportion, 0, 1);
        var outer = merge ? vf * proportion : vr + (vf - vr) * proportion;
        var influence = merge ? outer + vr : outer;
        var mainCapacity = mainLanes * MainlineLaneCapacity(input.MainSpeed);
        var rampCapacity = RampCapacity(input);
        var mainLabel = input.MainLanes == 5 ? "본선 (유효 4차로)" : "본선";
        ConnectorCapacity[] checks = merge
            ? [CheckCapacity("합류 직후 " + mainLabel, vf + vr, mainCapacity, betaComparison),
                CheckCapacity("합류 영향권", influence, 4600, betaComparison), CheckCapacity("유입 연결로", vr, rampCapacity, betaComparison)]
            : [CheckCapacity("분류 직전 " + mainLabel, vf, mainCapacity, betaComparison),
                CheckCapacity("분류 직후 " + mainLabel, vf - vr, mainCapacity, betaComparison),
                CheckCapacity("분류 영향권", influence, 4400, betaComparison), CheckCapacity("유출 연결로", vr, rampCapacity, betaComparison)];
        if (checks.Any(check => !check.Pass))
            return new(input, main, ramp, adjacent, proportion, outer, effectiveLength, checks, null, "F")
                { FifthLaneFlow = fifthLaneFlow, IsBetaComparison = betaComparison };
        var density = merge ? .2048 + .003185 * vr + .005989 * outer - .00101 * effectiveLength
            : .5108 + .00589 * outer - .0043 * effectiveLength;
        if (!betaComparison) density = Math.Max(0, density);
        return new(input, main, ramp, adjacent, proportion, outer, effectiveLength, checks, density, DensityLos(density, betaComparison))
        {
            FifthLaneFlow = fifthLaneFlow,
            IsBetaComparison = betaComparison,
        };
    }

    internal static string DensityLos(double density, bool betaComparison = false)
    {
        var judged = betaComparison ? density : ResultNumber.Judgment(density);
        var band = Array.FindIndex(DensityLimit, max => judged <= max);
        return band < 0 ? "E" : "ABCD"[band].ToString();
    }
}

public static class ConnectorExamples
{
    public static ConnectorInput Load(int number) => number switch
    {
        1 => new() { Name = "예제 1 · 연속 구간 분류부", Type = ConnectorType.Diverge, HasAdjacentRamp = true,
            Length = 220, Distance = 360, Phf = .90m, Main = new(3900, 12), Ramp = new(900, 8), Adjacent = new(1250, 3) },
        2 => new() { Name = "예제 2 · 연속 구간 합류부", HasAdjacentRamp = true, Length = 350, Distance = 300,
            RampSpeed = 70, Phf = .93m, Main = new(4500, 13), Ramp = new(850, 6), Adjacent = new(580, 4) },
        3 => new() { Name = "예제 3 · 본선 2차로 독립 합류부", MainLanes = 2, Length = 225, RampSpeed = 70,
            Phf = .90m, Main = new(2900, 10), Ramp = new(550, 4) },
        4 => new() { Name = "예제 4 · 본선 4차로 독립 분류부", MainLanes = 4, Type = ConnectorType.Diverge,
            Length = 190, Phf = .91m, Main = new(6900, 9), Ramp = new(800, 5) },
        5 => new() { Name = "예제 5 · 가속차로 길이 설계", Mode = HighwayMode.Design, HasAdjacentRamp = true,
            RampSpeed = 70, Phf = .94m, Main = new(4500, 12), Ramp = new(780, 5), Adjacent = new(600, 5) },
        _ => throw new ArgumentOutOfRangeException(nameof(number)),
    };
}
