using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public enum WeavingFacility { MainlineRamp, RampRamp }
public enum WeavingMode { Operation, Design }

public sealed record WeavingKhcsSpeed(bool Enabled, decimal? Value);

public sealed record WeavingInput
{
    public string Name { get; init; } = "";
    public WeavingFacility Facility { get; init; }
    public WeavingMode Mode { get; init; }
    public int MainUp { get; init; } = 4;
    public int MainDown { get; init; } = 3;
    public int RampUp { get; init; } = 1;
    public int RampDown { get; init; } = 2;
    public int RampOneLanes { get; init; } = 1;
    public int RampTwoLanes { get; init; } = 1;
    public int DesignSpeed { get; init; } = 100;
    public decimal Length { get; init; } = 150;
    public decimal Minimum { get; init; } = 150;
    public decimal Maximum { get; init; } = 400;
    public decimal Step { get; init; } = 100;
    public HighwayServiceLevel Target { get; init; } = HighwayServiceLevel.D;
    public decimal LaneWidth { get; init; } = 3.5m;
    public decimal Shoulder { get; init; } = 1.5m;
    public decimal Grade { get; init; }
    public decimal GradeLength { get; init; }
    public decimal Phf { get; init; } = 1m;
    [JsonIgnore]
    public bool HasManualPhf => Phf is > 0 and <= 1;
    public decimal? PassengerPercent { get; init; }
    public decimal Light { get; init; }
    public decimal Middle { get; init; }
    public decimal Heavy { get; init; }
    public decimal MainThrough { get; init; }
    public decimal Entry { get; init; }
    public decimal Exit { get; init; }
    public decimal RampThrough { get; init; }
    public decimal RampOne { get; init; }
    public decimal RampTwo { get; init; }
    public decimal? ObservedSpeed { get; init; }
    public decimal? InactiveRampSpeed { get; init; }
    public bool RampSpeedBlank { get; init; }
    public decimal? ObservedWeaving { get; init; }
    public decimal? ObservedNonweaving { get; init; }
    public WeavingKhcsSpeed? MainKhcsSpeed { get; init; }

    internal int TypeIndex => (MainUp, MainDown - MainUp, RampUp, RampDown) switch
    {
        (>= 2 and <= 4, 0, 1, 1) => 0,
        (>= 3 and <= 4, 0, 2, 2) => 1,
        (>= 3 and <= 5, -1, 1, 2) => 2,
        (>= 2 and <= 4, 1, 2, 1) => 3,
        _ => -1,
    };

    [JsonIgnore]
    public bool HasStandardGeometry => TypeIndex >= 0;
    internal int Subtype => MainUp - (TypeIndex is 1 or 2 ? 3 : 2);
    [JsonIgnore]
    public bool IsRampRamp => Facility == WeavingFacility.RampRamp;
    [JsonIgnore]
    public bool HasManualRampGeometry => IsRampRamp && RampOneLanes + RampTwoLanes == 2;
    internal decimal? ManualRampSpeed => !RampSpeedBlank && ObservedSpeed is > 0 ? ObservedSpeed : null;
    [JsonIgnore]
    public bool IsDesign => !IsRampRamp && Mode == WeavingMode.Design;
    [JsonIgnore]
    public int Lanes => IsRampRamp ? 2 : MainUp + RampUp;
    [JsonIgnore]
    public string TypeLabel => IsRampRamp ? "연결로–연결로" : TypeIndex < 0 ? "유형 확인 필요"
        : $"{new[] { "A1", "A2", "B1", "B2" }[TypeIndex]}-{"abc"[Subtype]}";

    internal void Validate()
    {
        if (Name is null || !Enum.IsDefined(Facility) || !Enum.IsDefined(Mode) || !Enum.IsDefined(Target) ||
            MainUp is < 2 or > 5 || MainDown is < 2 or > 5 || RampUp is < 1 or > 2 || RampDown is < 1 or > 2 ||
            RampOneLanes is < 1 or > 2 || RampTwoLanes is < 1 or > 2 || PassengerPercent is < 0 or > 100 ||
            DesignSpeed is not (80 or 100 or 120))
            throw new InvalidDataException("시설 유형, 차로 수, 설계속도 또는 목표 서비스수준을 확인하세요.");
        if (Length is < 0 or > 5000 ||
            Grade is < 0 or > 100 || GradeLength is < 0 or > 100000 || LaneWidth is < 2.75m or > 10 ||
            Shoulder is < 0 or > 100 || ObservedSpeed is < 0 or > 150 || (!IsRampRamp && ObservedSpeed == 0) ||
            InactiveRampSpeed is < 0 or > 150 ||
            ObservedWeaving is <= 0 or > 150 || ObservedNonweaving is <= 0 or > 150 || MainKhcsSpeed?.Value is < 0)
            throw new InvalidDataException("길이·검토 간격·경사·측방여유폭·관측속도의 입력 범위를 확인하세요.");
        if (Phf < 0 || Light is < 0 or > 100 || Middle is < 0 or > 100 || Heavy is < 0 or > 100 ||
            Light + Middle + Heavy > 100 || new[] { MainThrough, Entry, Exit, RampThrough, RampOne, RampTwo }.Any(v => v is < 0 or > 1000000))
            throw new InvalidDataException("PHF와 교통량을 확인하세요. 중차량 구성비의 합은 100% 이하여야 합니다.");
    }
}

public sealed record WeavingTrial(double Length, double? Density, string Los, double? Speed,
    double? WeavingSpeed = null, double? NonweavingSpeed = null, double? Capacity = null)
{
    public double? WeavingStrength { get; init; }
    public double? NonweavingStrength { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public (WeavingStrengthFactors Weaving, WeavingStrengthFactors Nonweaving)? StrengthFactors { get; init; }
}

public readonly record struct WeavingStrengthFactors(double Alpha, double Beta1, double Beta2, double Beta3);

public readonly record struct WeavingDesignRange(decimal Minimum, decimal Maximum, decimal Step)
{
    internal static WeavingDesignRange From(WeavingInput input)
    {
        var lower = input.Minimum <= 0 ? 150 : Math.Clamp(input.Minimum, 150, 750);
        var upper = input.Maximum <= 0 ? 400 : Math.Clamp(input.Maximum, 150, 750);
        var step = input.Step <= 0 ? 100 : Math.Clamp(input.Step, 5, 100);
        return new(Math.Min(lower, upper), Math.Max(lower, upper), step);
    }
}

public sealed record WeavingBetaDesign(double? MinimumLength, WeavingTrial EvaluatedAt,
    double PeakVolume, double WeavingVolume, double HeavyVehicleFactor, int TrialsEvaluated);

public readonly record struct WeavingDemandLimits(bool VolumeOk, bool RatioOk, bool PerLaneOk)
{
    internal bool AllMet => VolumeOk && RatioOk && PerLaneOk;
}

public sealed record WeavingBetaDemand(double WeavingVolume, double NonweavingVolume,
    double HeavyVehicleFactor, WeavingDemandLimits Limits)
{
    public double PeakVolume => WeavingVolume + NonweavingVolume;
    public double Ratio => PeakVolume > 0 ? WeavingVolume / PeakVolume : 0;
}

public sealed record WeavingRampBeta(double RampOneFlow, double RampTwoFlow, double HeavyVehicleFactor,
    WeavingTrial Evaluated, bool CapacityOk)
{
    public double PeakVolume => RampOneFlow + RampTwoFlow;
}

public sealed record WeavingResult(WeavingInput Input, double ObservedVolume, double PeakVolume, double WeavingVolume,
    double HeavyVehicleFactor, double? RatioLimit, WeavingTrial Selected, IReadOnlyList<WeavingTrial> Trials,
    double? DensityOnlyLength, double? RecommendedLength, IReadOnlyList<string> Warnings)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public (double Light, double Middle, double Heavy)? PassengerCarEquivalents { get; init; }
    public WeavingDesignRange? DesignRange { get; init; }
    public WeavingDemandLimits? DemandLimits { get; init; }
    public WeavingBetaDemand? BetaDemand { get; init; }
    public WeavingTrial? BetaOperation { get; init; }
    public WeavingBetaDesign? BetaDesign { get; init; }
    public WeavingRampBeta? RampBeta { get; init; }
    public bool RampBetaOnly { get; init; }
    public bool MainlineBetaOnly { get; init; }
    public bool IsBetaOnly => RampBetaOnly || MainlineBetaOnly;
    public bool? RampCapacityOk { get; init; }
    public double Ratio => PeakVolume > 0 ? WeavingVolume / PeakVolume : 0;
    public double PerLane => PeakVolume / Input.Lanes;

    public bool IsOverDesignCapacity(WeavingTrial trial) =>
        trial.Capacity is { } capacity && !WeavingAnalysis.MeetsDesignCapacity(capacity, PeakVolume);

    public string DesignCandidateStatus(WeavingTrial trial)
    {
        var meetsDensity = trial.Los.Length == 1 && trial.Los[0] <= (char)('A' + (int)Input.Target);
        var exceedsCapacity = IsOverDesignCapacity(trial);
        if (trial.Length == RecommendedLength) return "권장";
        if (exceedsCapacity) return meetsDensity ? "용량 초과 · 채택 제외" : "밀도 미달 · 용량 초과";
        return meetsDensity ? "밀도·용량 충족" : "밀도 미달";
    }
}

public static class WeavingAnalysis
{
    // Keep binary floating-point error from moving exact values across inclusive manual limits.
    private const double BoundaryTolerance = 1e-9;
    public const int WeavingVolumeLimit = 2800, PerLaneVolumeLimit = 2000;
    private static readonly double[] MainDensity = [6, 12, 17, 22, 27];
    internal static string MainlineLos(double density) => Classify(density, MainDensity);
    private static readonly double[] RampDensity = [7.5, 12.5, 17.5, 25, 37.5];
    internal const int RampRampCapacity = 3000;
    private static readonly double[] RampVolume = [1000, 1500, 2000, 2500, RampRampCapacity];

    // Table 4-5, ordered by A1, A2, B1, B2 and by 80, 100 km/h within each type.
    internal static readonly double[][] Strength =
    [
        [.100417, 1.054168, 1.016235, .949440, 7.77e-7, 1.100172, 1.908808, .368664],
        [.100222, .238104, 1.119286, 1.000871, .000217, .010919, 1.347818, .500919],
        [.100436, .100436, .892643, 1.000026, .000560, .010435, .943960, .500435],
        [.027769, .260637, 1.131854, 1.000215, .000353, .034196, 1.198308, .499738],
        [.100551, .155833, 1.062704, .999826, 6.01e-5, .021086, 1.478364, .500510],
        [.034489, .101376, 1.205072, 1.000780, 1.25e-6, .082950, 2.045966, .465994],
        [.100967, .100967, 1.133090, 1.000547, .000983, .010715, .918873, .500715],
        [.100873, .100876, 1.223816, 1.000968, .000879, .010531, 1.054079, .466698],
    ];

    internal static void ValidateApplicability(WeavingInput input) => ValidateApplicability(input, betaOnly: false);

    private static void ValidateApplicability(WeavingInput input, bool betaOnly)
    {
        input.Validate();
        if (!betaOnly && !input.HasManualPhf)
            throw new InvalidDataException("편람 계산의 첨두시간계수(PHF)는 0 초과 1 이하여야 합니다.");
        if (input.PassengerPercent is { } passenger && Math.Abs(passenger + input.Light + input.Middle + input.Heavy - 100) > .05m)
            throw new InvalidDataException("승용차와 중차량 구성비의 합은 100%여야 합니다.");
        if (input.IsRampRamp && !input.HasManualRampGeometry)
            throw new InvalidDataException("편람 제4장 연결로–연결로 방법은 전체 2차로를 대상으로 합니다.");
        if (!input.IsRampRamp && input.TypeIndex < 0)
            throw new InvalidDataException("편람 표 4-1~4에 있는 A1·A2·B1·B2 차로 조합을 선택하세요.");
        if (input.Grade >= 2 && input.GradeLength <= 0)
            throw new InvalidDataException("경사구간 길이를 입력하세요.");
        if (!input.IsDesign && input.Length <= 0)
            throw new InvalidDataException("엇갈림 길이를 확인하세요.");
    }

    internal static bool MeetsDesignCapacity(double? capacity, double demand) => capacity >= demand - BoundaryTolerance;

    public static WeavingResult Calculate(WeavingInput input) => Calculate(input, betaOnly: false);

    public static WeavingResult CalculateOutsideManualPhf(WeavingInput input)
    {
        if (input.HasManualPhf)
            throw new ArgumentException("편람 범위의 PHF는 일반 분석으로 계산하세요.", nameof(input));
        return input.IsRampRamp ? CalculateRampBeta(input) : Calculate(input, betaOnly: true);
    }

    private static WeavingResult Calculate(WeavingInput input, bool betaOnly)
    {
        ValidateApplicability(input, betaOnly);
        var observedW = input.IsRampRamp ? input.RampOne + input.RampTwo : input.Entry + input.Exit;
        var observedNw = input.IsRampRamp ? 0 : input.MainThrough + input.RampThrough;
        var observed = observedW + observedNw;
        if (observed == 0 && !betaOnly) throw new InvalidDataException("해당 이동류의 교통량을 입력하세요.");
        var canCompareMainline = WeavingFiles.CanCompareMainline(input);
        if (betaOnly && !canCompareMainline)
            throw new InvalidDataException("KHCS 베타 비교에는 베타 파일에서 보존되는 입력값을 사용하세요.");
        var useMainObservation = !input.IsRampRamp && !input.IsDesign &&
            (input.ObservedWeaving.HasValue || input.ObservedNonweaving.HasValue);
        if (useMainObservation && (observedW > 0 && !input.ObservedWeaving.HasValue ||
            observedNw > 0 && !input.ObservedNonweaving.HasValue))
            throw new InvalidDataException("교통량이 있는 엇갈림·비엇갈림 교통류의 관측속도를 모두 입력하세요.");

        var (fhv, lightPce, middlePce, heavyPce) =
            HighwayAnalysis.HeavyVehicles(input.Grade, input.GradeLength, input.Light, input.Middle, input.Heavy);
        var equivalents = (lightPce, middlePce, heavyPce);
        var scale = betaOnly ? 0 : 1 / ((double)input.Phf * fhv);
        var weaving = (double)observedW * scale;
        var nonweaving = (double)observedNw * scale;
        var total = (double)observed * scale;
        var warnings = new List<string>();
        if (input.IsRampRamp)
        {
            // At level grade the passenger-car equivalents are exact decimal constants.
            var useDecimalLimits = input.Grade < 2 || fhv == 1;
            var adjustedObserved = useDecimalLimits
                ? observed * (input.Grade < 2 ? LevelTrafficAdjustment(input) : 1) : 0;
            if (useDecimalLimits ? adjustedObserved > WeavingVolumeLimit * input.Phf : total > WeavingVolumeLimit + BoundaryTolerance)
                warnings.Add("절차의 변수 점검값 2,800승용차/시를 초과했습니다(3.1.2절).");
            var overCapacity = useDecimalLimits
                ? adjustedObserved > RampRampCapacity * input.Phf : total > Math.BitIncrement((double)RampRampCapacity);
            var observedSpeed = input.ManualRampSpeed;
            var speed = (double?)observedSpeed;
            var density = !overCapacity && speed is { } measured ? total / (2 * measured) : (double?)null;
            var los = overCapacity ? "F" : useDecimalLimits
                ? ClassifyRampBoundary(adjustedObserved, input.Phf, observedSpeed)
                : density is { } estimated ? Classify(estimated, RampDensity) : Classify(total, RampVolume);
            return new(input, (double)observed, total, weaving, fhv, null,
                new((double)input.Length, density, los, speed, Capacity: RampRampCapacity), [], null, null, warnings)
            {
                RampCapacityOk = !overCapacity,
                PassengerCarEquivalents = equivalents,
                RampBeta = WeavingFiles.CanCompareRamp(input) ? CompareRamp(input) : null,
            };
        }

        var ratio = observed > 0 ? (double)(observedW / observed) : 0;
        var perLane = total / input.Lanes;
        var ratioLimit = input.Lanes switch { 3 => .50m, 4 => .45m, _ => .40m };
        var volumeOk = weaving <= WeavingVolumeLimit + BoundaryTolerance;
        var perLaneOk = perLane <= PerLaneVolumeLimit + BoundaryTolerance;
        if (input.Grade < 2)
        {
            // Multiply before comparing to keep the inclusive boundary in decimal arithmetic.
            var adjustment = LevelTrafficAdjustment(input);
            volumeOk = observedW * adjustment <= WeavingVolumeLimit * input.Phf;
            perLaneOk = observed * adjustment <= PerLaneVolumeLimit * input.Lanes * input.Phf;
        }
        var limits = new WeavingDemandLimits(volumeOk, observedW <= observed * ratioLimit, perLaneOk);
        if (!betaOnly)
        {
            if (!limits.VolumeOk) warnings.Add("엇갈림 교통량 2,800승용차/시 초과");
            if (!limits.RatioOk) warnings.Add("차로 수에 따른 엇갈림 교통량비 적용 한계 초과");
            if (!limits.PerLaneOk) warnings.Add("차로당 교통량 2,000승용차/시/차로 초과");
        }
        if (!input.IsDesign && input.Length is < 150 or > 750) warnings.Add("엇갈림 길이가 150~750m 범위 밖입니다.");

        var coefficients = Strength[input.TypeIndex * 2 + (input.DesignSpeed == 80 ? 0 : 1)];
        WeavingStrengthFactors ReportFactors(int offset) => new(coefficients[offset],
            coefficients[offset + 1], coefficients[offset + 2], coefficients[offset + 3]);
        var strengthFactors = (ReportFactors(0), ReportFactors(4));
        var widthFactor = HighwayAnalysis.WidthFactor(new HighwayInput
        {
            LaneWidth = input.LaneWidth, ShoulderClearance = input.Shoulder,
        }, input.Lanes);
        WeavingTrial Evaluate(double length, double weavingFlow, double nonweavingFlow, double flow, bool beta = false)
        {
            if (beta && flow == 0)
            {
                var defaultSpeed = input.DesignSpeed + 10;
                return new(length, 0, "A", 0, defaultSpeed, defaultSpeed,
                    input.IsDesign ? Capacity(input, 0, length) : null);
            }
            var flowPerLane = flow / input.Lanes;
            var weavingRatio = beta ? weavingFlow / flow : ratio;
            double StrengthAt(int offset) => coefficients[offset] *
                Math.Pow(1 + weavingRatio, coefficients[offset + 1]) * Math.Pow(flowPerLane, coefficients[offset + 2]) /
                Math.Pow(length, coefficients[offset + 3]);
            double? w = useMainObservation ? null : StrengthAt(0);
            double? nw = useMainObservation ? null : StrengthAt(4);
            double? Speed(double? strength) => 30 + (input.DesignSpeed - 20) / (1 + strength);
            var sw = useMainObservation ? (double?)input.ObservedWeaving : Speed(w);
            var snw = useMainObservation ? (double?)input.ObservedNonweaving : Speed(nw);
            // Equation 4-5 has zero contribution from a traffic stream with no flow.
            var travel = (observedW > 0 ? weavingFlow / sw!.Value : 0) +
                (observedNw > 0 ? nonweavingFlow / snw!.Value : 0);
            var speed = flow / travel;
            var density = flowPerLane / speed;
            double? capacity = input.IsDesign ? Capacity(input, weavingRatio, length) * (beta ? 1 : widthFactor) : null;
            return new(length, density, beta ? Classify(density, MainDensity, 0) : MainlineLos(density), speed, sw, snw, capacity)
            {
                WeavingStrength = w,
                NonweavingStrength = nw,
                StrengthFactors = useMainObservation ? null : strengthFactors,
            };
        }

        var betaDemand = canCompareMainline ? CompareBetaDemand(input, (double)ratioLimit) : null;
        WeavingTrial EvaluateBeta(double length, WeavingBetaDemand demand) =>
            Evaluate(length, demand.WeavingVolume, demand.NonweavingVolume, demand.PeakVolume, beta: true);
        var range = input.IsDesign ? WeavingDesignRange.From(input) : (WeavingDesignRange?)null;
        WeavingBetaDesign DesignBeta(WeavingDesignRange bounds, WeavingBetaDemand demand)
        {
            var longest = EvaluateBeta((double)bounds.Maximum, demand);
            var limit = MainDensity[(int)input.Target];
            WeavingTrial? accepted = null;
            var count = 0;
            for (var length = (double)bounds.Maximum; length >= (double)bounds.Minimum; length -= (double)bounds.Step)
            {
                var candidate = count++ == 0 ? longest : EvaluateBeta(length, demand);
                if (candidate.Density > limit) break;
                accepted = candidate;
            }
            return new(accepted?.Length, accepted ?? longest, demand.PeakVolume, demand.WeavingVolume, demand.HeavyVehicleFactor, count);
        }
        if (betaOnly)
        {
            var comparison = betaDemand!;
            warnings.Add(PhfOutsideManualNotice);
            var design = range is { } bounds ? DesignBeta(bounds, comparison) : null;
            var evaluated = design?.EvaluatedAt ?? EvaluateBeta((double)input.Length, comparison);
            return new(input, (double)observed, comparison.PeakVolume, comparison.WeavingVolume, comparison.HeavyVehicleFactor,
                (double)ratioLimit, evaluated, [], null, null, warnings)
            {
                MainlineBetaOnly = true, BetaDemand = comparison, DesignRange = range, BetaDesign = design,
                BetaOperation = design is null ? evaluated : null,
            };
        }

        if (!input.IsDesign)
            return new(input, (double)observed, total, weaving, fhv, (double)ratioLimit,
                Evaluate((double)input.Length, weaving, nonweaving, total), [], null, null, warnings)
            {
                DemandLimits = limits, BetaDemand = betaDemand, PassengerCarEquivalents = equivalents,
                BetaOperation = betaDemand is null ? null : EvaluateBeta((double)input.Length, betaDemand),
            };

        var search = range!.Value;
        if (search != new WeavingDesignRange(input.Minimum, input.Maximum, input.Step))
            warnings.Add($"설계 검토에는 보정된 범위 {search.Minimum:G}~{search.Maximum:G}m와 간격 {search.Step:G}m를 적용했습니다.");
        var trials = new List<WeavingTrial>();
        for (var length = search.Maximum; length >= search.Minimum; length -= search.Step)
            trials.Add(Evaluate((double)length, weaving, nonweaving, total));
        var limit = MainDensity[(int)input.Target];
        var densityOnly = trials.LastOrDefault(row => row.Density <= limit + BoundaryTolerance);
        var recommended = limits.AllMet
            ? trials.LastOrDefault(row => row.Density <= limit + BoundaryTolerance && MeetsDesignCapacity(row.Capacity, total))
            : null;
        if (recommended is null) warnings.Add("검토 후보 중 목표 밀도·용량·교통량 적용 한계를 모두 만족하는 길이가 없습니다.");
        foreach (var trial in trials.Where(row => row.Density <= limit + BoundaryTolerance && !MeetsDesignCapacity(row.Capacity, total)))
            if (trial.Capacity is > 0 and var capacity)
                warnings.Add($"{trial.Length:G}m는 밀도 {trial.Los}이나 Vp/c {ResultNumber.Format(total / capacity, 2, ResultMeasure.LowerInclusive, grouped: false)}으로 용량 초과 · 채택 제외.");
        var selected = recommended ?? densityOnly ?? trials[0];
        var betaDesign = betaDemand is { } demand ? DesignBeta(search, demand) : null;
        return new(input, (double)observed, total, weaving, fhv, (double)ratioLimit, selected,
            trials, densityOnly?.Length, recommended?.Length, warnings)
        {
            DesignRange = range, DemandLimits = limits, BetaDemand = betaDemand, BetaDesign = betaDesign,
            PassengerCarEquivalents = equivalents,
        };
    }

    public static WeavingResult CalculateRampBeta(WeavingInput input)
    {
        input.Validate();
        if (!WeavingFiles.CanCompareRamp(input))
            throw new InvalidDataException("KHCS 베타 연결로–연결로 비교에는 베타 파일에서 보존되는 입력값을 사용하세요.");
        if (input.PassengerPercent is { } passenger && Math.Abs(passenger + input.Light + input.Middle + input.Heavy - 100) > .05m)
            throw new InvalidDataException("승용차와 중차량 구성비의 합은 100%여야 합니다.");
        var beta = CompareRamp(input);
        var warnings = new List<string>();
        if (!input.HasManualPhf) warnings.Add(PhfOutsideManualNotice);
        if (!input.HasManualRampGeometry)
            warnings.Add("편람 적용 범위는 전체 2차로입니다. KHCS 베타는 입력 차로 수와 관계없이 전체 2차로를 적용합니다.");
        if (!beta.CapacityOk) warnings.Add("KHCS 베타의 2차로 용량을 초과했습니다.");
        return new(input, (double)(input.RampOne + input.RampTwo), beta.PeakVolume, beta.PeakVolume, beta.HeavyVehicleFactor,
            null, beta.Evaluated, [], null, null, warnings)
        {
            RampBeta = beta, RampBetaOnly = true, RampCapacityOk = beta.CapacityOk,
        };
    }

    private const string PhfOutsideManualNotice =
        "편람의 PHF 범위는 0 초과 1 이하입니다. 이 입력의 결과에는 KHCS 베타 계산 기준을 적용했습니다.";

    internal static decimal LevelTrafficAdjustment(WeavingInput input) => 1 + (input.Middle * .5m + input.Heavy) / 100;

    private static string ClassifyRampBoundary(decimal adjustedObserved, decimal phf, decimal? speed)
    {
        var limits = speed.HasValue ? RampDensity : RampVolume;
        var index = Array.FindIndex(limits, limit => adjustedObserved <=
            (decimal)limit * phf * (speed.HasValue ? 2 * speed.Value : 1));
        return index < 0 ? "F" : "ABCDE"[index].ToString();
    }

    private static WeavingRampBeta CompareRamp(WeavingInput input)
    {
        var fhv = HighwayAnalysis.HeavyVehicles(input.Grade, input.GradeLength,
            input.Light, input.Middle, input.Heavy, capComposition: true).Factor;
        var divisor = (double)input.Phf * fhv;
        var one = divisor == 0 ? 0 : (double)input.RampOne / divisor;
        var two = divisor == 0 ? 0 : (double)input.RampTwo / divisor;
        var total = one + two;
        var speed = input.ObservedSpeed is > 0 ? (double?)input.ObservedSpeed : null;
        var capacityOk = total <= RampRampCapacity;
        var density = capacityOk && speed is { } measured ? total / measured / 2 : (double?)null;
        var los = !capacityOk ? "F" : density is { } value ? Classify(value, RampDensity, 0) : Classify(total, RampVolume, 0);
        return new(one, two, fhv, new(0, density, los, speed, Capacity: RampRampCapacity), capacityOk);
    }

    private static WeavingBetaDemand CompareBetaDemand(WeavingInput input, double ratioLimit)
    {
        var fhv = HighwayAnalysis.HeavyVehicles(input.Grade, input.GradeLength,
            input.Light, input.Middle, input.Heavy, capComposition: true).Factor;
        var divisor = (double)input.Phf * fhv;
        var weaving = divisor == 0 ? 0 : (double)input.Entry / divisor + (double)input.Exit / divisor;
        var nonweaving = divisor == 0 ? 0 : (double)input.MainThrough / divisor + (double)input.RampThrough / divisor;
        var total = weaving + nonweaving;
        return new(weaving, nonweaving, fhv, new(weaving <= WeavingVolumeLimit,
            (total > 0 ? weaving / total : 0) <= ratioLimit, total / input.Lanes <= PerLaneVolumeLimit));
    }

    private static string Classify(double value, double[] limits, double tolerance = BoundaryTolerance)
    {
        var judged = tolerance == 0 ? value : ResultNumber.Judgment(value);
        var index = Array.FindIndex(limits, limit => judged <= limit);
        return index < 0 ? "F" : "ABCDE"[index].ToString();
    }

    internal static double Capacity(WeavingInput input, double ratio, double length)
    {
        var type = input.TypeIndex;
        var subtypeCount = type == 1 ? 2 : 3;
        var values = CapacityTable[type];
        var index = ((input.DesignSpeed == 80 ? 0 : subtypeCount) + input.Subtype) * 16;
        var row = Math.Clamp((ratio - .1) / .1, 0, 3);
        var column = Math.Clamp((length - 150) / 150, 0, 3);
        var r = Math.Min((int)row, 2);
        var c = Math.Min((int)column, 2);
        double At(int i) => values[index + i * 4 + c] +
            (column - c) * (values[index + i * 4 + c + 1] - values[index + i * 4 + c]);
        var result = At(r) + (row - r) * (At(r + 1) - At(r));
        return input.DesignSpeed == 120 ? result * 2300 / 2200 : result;
    }

    // Tables 4-1 through 4-4. Each line is one geometry at one design speed.
    private static readonly int[][] CapacityTable =
    [
        [
            4900, 5500, 5700, 5900, 4400, 5200, 5600, 5800, 4000, 4900, 5500, 5700, 3800, 4700, 5400, 5600,
            6100, 7300, 8000, 8300, 5300, 6700, 7600, 8100, 4900, 6400, 7400, 8000, 4700, 6100, 7300, 7900,
            6800, 8600, 9800, 10400, 5600, 7600, 9000, 10200, 5000, 7100, 8600, 10000, 4800, 6600, 8200, 9800,
            5200, 5700, 5900, 6100, 4700, 5400, 5800, 6000, 4300, 5100, 5700, 5900, 3900, 4900, 5600, 5800,
            6400, 7600, 8300, 8600, 5500, 6900, 7900, 8400, 5000, 6600, 7700, 8200, 4800, 6200, 7500, 8100,
            7100, 9000, 10200, 10800, 5700, 7800, 9400, 10600, 5100, 7300, 9000, 10200, 4900, 6700, 8400, 10000,
        ],
        [
            7200, 8200, 8700, 9000, 6700, 7700, 8200, 8600, 6200, 7400, 8000, 8400, 6000, 7100, 7800, 8300,
            8500, 9900, 10600, 11000, 7700, 9200, 10000, 10500, 7100, 8700, 9600, 10200, 6700, 8400, 9300, 10000,
            7400, 8500, 9100, 9500, 6900, 8000, 8600, 9100, 6400, 7700, 8400, 8800, 6200, 7400, 8100, 8600,
            8800, 10300, 11100, 11600, 8000, 9500, 10400, 11000, 7200, 8900, 9800, 10500, 6800, 8500, 9500, 10200,
        ],
        [
            3900, 4500, 5000, 5500, 3800, 4400, 4900, 5400, 3700, 4300, 4800, 5300, 3600, 4200, 4700, 5200,
            5600, 6500, 7200, 7700, 4900, 5900, 6800, 7600, 4400, 5600, 6600, 7500, 4100, 5500, 6500, 7400,
            6100, 7500, 8600, 9500, 5000, 6500, 7900, 9200, 4300, 6200, 7700, 8900, 4000, 5900, 7400, 8600,
            5000, 5600, 6100, 6600, 4800, 5400, 6000, 6500, 4600, 5300, 5900, 6400, 4400, 5200, 5800, 6300,
            6900, 7500, 8000, 8300, 6000, 7000, 7800, 8200, 5300, 6700, 7600, 8100, 4800, 6400, 7400, 8000,
            8200, 9100, 9900, 10600, 6900, 8300, 9500, 10300, 6000, 7600, 8900, 10000, 5500, 7100, 8500, 9700,
        ],
        [
            4300, 4800, 5200, 5600, 3900, 4500, 5000, 5500, 3600, 4200, 4700, 5200, 3100, 3800, 4400, 5000,
            6000, 6800, 7400, 7800, 5000, 6000, 6900, 7700, 4300, 5500, 6500, 7400, 3600, 5100, 6200, 7200,
            6500, 7800, 8800, 9600, 5100, 6600, 8000, 9300, 4200, 6100, 7600, 8800, 3500, 5500, 7100, 8400,
            5400, 5900, 6300, 6700, 4900, 5500, 6100, 6600, 4500, 5200, 5800, 6300, 3900, 4800, 5500, 6100,
            7300, 7800, 8200, 8400, 6100, 7100, 7900, 8300, 5200, 6600, 7500, 8000, 4300, 6000, 7100, 7800,
            8600, 9400, 10100, 10700, 7000, 8400, 9600, 10400, 5900, 7500, 8800, 9900, 5000, 6700, 8200, 9500,
        ],
    ];
}

public static class WeavingExamples
{
    public static WeavingInput Load(int number) => number switch
    {
        1 => new() { Name = "예제 1 · A1 길이 설계", Mode = WeavingMode.Design, DesignSpeed = 80, MainDown = 4,
            RampDown = 1, Length = 300, Phf = .92m, MainThrough = 5500, Entry = 600, Exit = 700 },
        2 => new() { Name = "예제 2 · B1 운영분석", Phf = .90m, MainThrough = 4000, Entry = 700, Exit = 1100, RampThrough = 200,
            Grade = 1.5m, GradeLength = 3000, Light = 25, Middle = 15, Heavy = 10 },
        3 => new() { Name = "예제 3 · 연결로–연결로", Facility = WeavingFacility.RampRamp, Length = 200,
            RampOne = 900, RampTwo = 1200, ObservedSpeed = 55, Middle = 10, Phf = .95m },
        _ => throw new ArgumentOutOfRangeException(nameof(number)),
    };
}
