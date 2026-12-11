using System.Globalization;

namespace Khcm.Edition2026;

public enum TwoLaneMode { Operation, Planning, ClimbingLane }
public sealed record TwoLaneTruckSpeedPoint(double Distance, double Speed);
public sealed record TwoLaneGradeSegment(decimal LengthM, decimal SlopePercent)
{
    public static TwoLaneGradeSegment? Equivalent(IReadOnlyList<TwoLaneGradeSegment>? segments)
    {
        if (segments is not { Count: > 0 }) return null;
        decimal totalLength = 0, weightedSlope = 0;
        foreach (var segment in segments)
        {
            if (segment is null || segment.LengthM is <= 0 or > 100000 || segment.SlopePercent is < 0 or > 100)
                throw new InvalidDataException("복합 상향 경사의 길이는 0m 초과, 경사도는 0~100%로 입력하세요.");
            totalLength += segment.LengthM;
            if (totalLength > 100000)
                throw new InvalidDataException("복합 상향 경사의 총길이는 100,000m 이하로 입력하세요.");
            weightedSlope += segment.LengthM * segment.SlopePercent;
        }
        return new(totalLength, weightedSlope / totalLength);
    }
}

public sealed record TwoLaneInput
{
    public string Name { get; init; } = "";
    public string Route { get; init; } = "";
    public string Direction { get; init; } = "";
    public double StartKm { get; init; }
    public double EndKm { get; init; }
    public TwoLaneMode Mode { get; init; }
    public bool Grade { get; init; }
    public double DesignSpeed { get; init; } = 60;
    public int Width { get; init; }
    public int Clearance { get; init; }
    public int Passing { get; init; }
    public double Slope { get; init; } = 4;
    public double Length { get; init; } = 900;
    public IReadOnlyList<TwoLaneGradeSegment>? GradeSegments { get; init; }
    public double ReferenceSpeed { get; init; } = 45;
    public double Volume { get; init; }
    public double Phf { get; init; }
    public double Small { get; init; }
    public double Medium { get; init; }
    public double Large { get; init; }
    public double Aadt { get; init; }
    public double K { get; init; } = .13;
    public double D { get; init; } = .60;
    public int Target { get; init; } = 3;
    public int ExpansionTarget { get; init; } = 3;
    public double CurrentVolume { get; init; }
    public double GrowthPercent { get; init; }
    public double ConstructionYears { get; init; }
    public double? TruckEndSpeed { get; init; }
    public double? StartOffset { get; init; }
    public double? EndOffset { get; init; }
    public bool UseAppendixTruckCurves { get; init; }
    public double TruckDownstreamGrade { get; init; }
    public IReadOnlyList<TwoLaneTruckSpeedPoint>? TruckSpeedProfile { get; init; }
    public decimal? TurnoutApproachSpeed { get; init; }
    public decimal? TurnoutLengthM { get; init; }
    public decimal? ShortFourLaneLengthKm { get; init; }

    internal bool HasImprovementInputs() =>
        TurnoutApproachSpeed.HasValue || TurnoutLengthM.HasValue || ShortFourLaneLengthKm.HasValue;

    internal TwoLaneInput ToKhcsClimbingOperation()
    {
        Validate();
        if (Mode != TwoLaneMode.ClimbingLane)
            throw new InvalidDataException("오르막차로 검토 프로젝트에서 KHCS 운영 조건을 내보낼 수 있습니다.");
        return this with
        {
            Mode = TwoLaneMode.Operation,
            TruckEndSpeed = null, StartOffset = null, EndOffset = null,
            UseAppendixTruckCurves = false, TruckDownstreamGrade = 0, TruckSpeedProfile = null,
            TurnoutApproachSpeed = null, TurnoutLengthM = null, ShortFourLaneLengthKm = null,
        };
    }

    internal TwoLaneInput WithEquivalentGrade(TwoLaneGradeSegment? equivalent) => equivalent is null ? this : this with
    {
        Slope = (double)equivalent.SlopePercent, Length = (double)equivalent.LengthM, GradeSegments = null,
    };

    public void Validate() => ValidateAndGetEquivalentGrade();

    internal TwoLaneGradeSegment? ValidateAndGetEquivalentGrade()
    {
        static bool Within(double value, double min, double max) => double.IsFinite(value) && value >= min && value <= max;
        if (!Enum.IsDefined(Mode) || Width is < 0 or > 3 || Clearance is < 0 or > 3 || Passing is < 0 or > 5 ||
            Target is < 0 or > 4 || ExpansionTarget is < 0 or > 4 ||
            !Within(StartKm, 0, 100000) || !Within(EndKm, 0, 100000) || !Within(DesignSpeed, 1, 150) ||
            !Within(Volume, 0, 100000) || !Within(Phf, 0, 1) ||
            !Within(Small, 0, 100) || !Within(Medium, 0, 100) || !Within(Large, 0, 100) ||
            !Within(Aadt, 0, 10000000) || !Within(K, 0, 1) || !Within(D, 0, 1) ||
            !Within(CurrentVolume, 0, 100000) || !Within(GrowthPercent, 0, 100) || !Within(ConstructionYears, 0, 100) ||
            !Within(Slope, 0, 100) || !Within(Length, 0, 100000) || !Within(ReferenceSpeed, 0, 150))
            throw new InvalidDataException("도로·교통 입력 범위와 중차량 구성비 합계(100% 이하)를 확인하세요.");
        // Validate the decimal percentages as entered, including at a 100% total.
        static decimal AsPercent(double value) => decimal.Parse(value.ToString("R", CultureInfo.InvariantCulture),
            NumberStyles.Float, CultureInfo.InvariantCulture);
        if (AsPercent(Small) + AsPercent(Medium) + AsPercent(Large) > 100m)
            throw new InvalidDataException("소형·중형·대형 중차량 구성비 합계는 100% 이하여야 합니다.");
        var equivalent = TwoLaneGradeSegment.Equivalent(GradeSegments);
        if (equivalent is not null && !Grade)
            throw new InvalidDataException("복합 상향 경사는 경사지에서 입력하세요.");
        var analysisLength = equivalent is null ? Length : (double)equivalent.LengthM;
        if (Mode == TwoLaneMode.Planning && (Aadt <= 0 || K <= 0 || D is < .5 or > 1))
            throw new InvalidDataException("계획·설계에는 AADT, 설계시간계수 K, 중방향계수 D(0.50~1.00)가 필요합니다.");
        if (Mode == TwoLaneMode.ClimbingLane && (!Grade || Volume <= 0))
            throw new InvalidDataException("오르막차로 검토에는 경사지 조건과 일방향 교통량이 필요합니다.");
        if (Mode == TwoLaneMode.ClimbingLane && !Within(TruckDownstreamGrade, -100, 100))
            throw new InvalidDataException("경사 종점 이후 경사도는 -100~+100%로 입력하세요.");
        if (Mode == TwoLaneMode.ClimbingLane && UseAppendixTruckCurves &&
            TruckSpeedProfile is not { Count: > 0 } && !Within(TruckDownstreamGrade, -5, 9))
            throw new InvalidDataException("표준트럭 가속곡선은 경사 종점 이후의 경사도 -5%~+9%에 적용합니다.");
        if (Mode == TwoLaneMode.ClimbingLane && !UseAppendixTruckCurves && TruckSpeedProfile is not { Count: > 0 })
        {
            if (TruckEndSpeed is double speed && !Within(speed, 0, 150))
                throw InvalidClimbingInput(nameof(TruckEndSpeed), 0, 150);
            if (StartOffset is double start && !Within(start, 0, analysisLength))
                throw InvalidClimbingInput(nameof(StartOffset), 0, analysisLength);
            if (EndOffset is double end && !Within(end, analysisLength, 100000))
                throw InvalidClimbingInput(nameof(EndOffset), analysisLength, 100000);
        }
        if (TurnoutApproachSpeed is <= 0 or > 150 || TurnoutLengthM is <= 0 or > 100000 ||
            ShortFourLaneLengthKm is <= 0 or > 100)
            throw new InvalidDataException("개량시설 검토에 입력한 접근속도 또는 길이의 범위를 확인하세요.");
        return equivalent;
    }

    private static InvalidDataException InvalidClimbingInput(string field, double minimum, double maximum)
    {
        var error = new InvalidDataException("표준트럭 종점 속도와 차로 설치 시·종점 거리를 확인하세요.");
        error.Data[nameof(TwoLaneInput)] = field;
        error.Data["Minimum"] = minimum;
        error.Data["Maximum"] = maximum;
        return error;
    }
}

public sealed record TwoLaneRow(string Los, double Speed, double Vc, double Flow, double? Hourly,
    double? DesignPhf, double? DesignFlow, double? Lanes, double? MaximumAadt);
public sealed record TwoLaneClimbing(double EntrySpeed, double MinimumSpeed, double? SpeedLoss, bool Review,
    bool? Needed, double? InstallationLength, double? StartOffset = null, double? EndOffset = null, bool MultipleLowSpeedIntervals = false)
{
    public int? CurveLimitSegment { get; init; }
    public IReadOnlyList<TwoLaneTruckSpeedPoint>? SegmentEndSpeeds { get; init; }
    public bool UsedSpeedProfileFallback { get; init; }
}
public sealed record TwoLaneImprovement(int? TurnoutMinimumM, bool? TurnoutMeetsMinimum,
    bool? ShortFourLaneInReferenceRange, bool ShortFourLaneAtOrAboveUpperReference);
public sealed record TwoLaneResult(IReadOnlyList<TwoLaneRow> Rows, double WidthFactor, double HeavyFactor,
    double SmallPce, double MediumPce, double LargePce, double Capacity, double? Phf, double? PeakFlow,
    string? Los, double? DelayedPercent, double? UphillSpeed, double? BothDirectionsHourly, int? Lanes,
    double? ExpansionYears, double? ConstructionStartYears, TwoLaneClimbing? Climbing)
{
    public bool BeyondGradeCapacityTable { get; init; }
    public double? ReferenceSpeedForPce { get; init; }
    public bool NeedsFourLaneReview { get; init; }
    public bool ClimbingLaneReview { get; init; }
    public TwoLaneGradeSegment? EquivalentGrade { get; init; }
    public TwoLaneImprovement? Improvement { get; init; }
}

public static partial class TwoLaneAnalysis
{
    private static readonly double[,] WidthFactors =
    {
        { 1.00, .92, .84, .71 }, { .88, .82, .74, .62 },
        { .82, .76, .68, .58 }, { .76, .71, .63, .53 },
    };
    private static readonly double[] FlatA = [.19, .21, .23, .24, .25, .26];
    private static readonly double[] FlatB = [.34, .35, .38, .40, .42, .44];
    private static readonly double[] DesignPhfs = [.86, .90, .92, .94, 1];
    private static readonly int[] GradeStarts = [0, 5, 10, 14, 18, 22, 25, 28];

    public static TwoLaneResult Calculate(TwoLaneInput input) => Calculate(input, betaComparison: false);

    public static TwoLaneResult CalculateBetaComparison(TwoLaneInput input)
    {
        if (input.Mode == TwoLaneMode.ClimbingLane) input = input.ToKhcsClimbingOperation();
        if (input.HasImprovementInputs())
            throw new InvalidDataException("개량시설의 설정은 편람 분석에서 검토하세요.");
        return Calculate(input, betaComparison: true);
    }

    private static TwoLaneResult Calculate(TwoLaneInput input, bool betaComparison)
    {
        var gradeSegments = input.GradeSegments;
        var equivalent = input.ValidateAndGetEquivalentGrade();
        input = input.WithEquivalentGrade(equivalent);
        if (betaComparison && input.Small + input.Medium + input.Large > 100)
            throw new InvalidDataException("KHCS 베타는 부동소수점으로 합산한 중차량 구성비를 100% 초과로 판정합니다. 편람 분석은 입력한 소수값을 기준으로 계산합니다.");
        if (!betaComparison && input.Grade && (input.Slope < 2 || input.Length <= 0))
            throw new InvalidDataException("경사지 분석에는 경사도 2% 이상과 0보다 큰 경사 길이가 필요합니다.");
        if (betaComparison && input.Mode == TwoLaneMode.Operation && input.Grade && input.ReferenceSpeed <= 0)
            throw new InvalidDataException("KHCS 베타 대조에 사용할 평균 오르막 기준속도를 입력하세요.");
        if (!betaComparison && input.Grade && input.ReferenceSpeed < 40)
            throw new InvalidDataException("평균 오르막 기준속도 40km/h 미만은 불안정류로, 표 7-8~7-10의 적용 범위를 벗어납니다.");

        var width = WidthFactors[input.Clearance, input.Width];
        var gradeGroup = (int)Math.Clamp(Math.Floor(input.Slope) - 2, 0, 6);
        var gradeIndex = GradeStarts[gradeGroup] + Math.Min((int)(input.Length / 500),
            GradeStarts[gradeGroup + 1] - GradeStarts[gradeGroup] - 1);
        var referenceSpeed = Math.Clamp(input.ReferenceSpeed, 40, 60);
        double Pce(double[,] values, double flat)
        {
            if (!input.Grade) return flat;
            var column = (60 - referenceSpeed) / 5;
            var lower = (int)column;
            var first = values[gradeIndex, lower];
            return lower == 4 ? first : first * Math.Pow(values[gradeIndex, lower + 1] / first, column - lower);
        }

        var small = Pce(SmallPce, 1);
        var medium = Pce(MediumPce, 2);
        var large = Pce(LargePce, 3);
        var heavy = betaComparison
            ? 1 / (1 + input.Small / 100 * (small - 1) + input.Medium / 100 * (medium - 1) + input.Large / 100 * (large - 1))
            : 1 / (1 + (input.Small * (small - 1) + input.Medium * (medium - 1) + input.Large * (large - 1)) / 100);
        var planning = input.Mode == TwoLaneMode.Planning;
        var phf = input.Phf > 0 ? input.Phf : input.Volume switch
        {
            <= 0 => betaComparison ? 0d : (double?)null, <= 350 => .86, <= 600 => .90, <= 800 => .92, <= 1200 => .94, _ => 1,
        };
        var peak = !planning && input.Volume > 0 ? input.Volume / phf : null;
        double[] flatVc = [FlatA[input.Passing], FlatB[input.Passing], .46, .71, 1];
        var rows = new TwoLaneRow[5];
        for (var i = 0; i < rows.Length; i++)
        {
            var vc = input.Grade ? GradeVc[gradeIndex, i] : flatVc[i];
            var flow = 1700 * vc * width * heavy;
            var designFlow = planning ? input.Aadt * input.K * input.D / DesignPhfs[i] : (double?)null;
            rows[i] = new(((char)('A' + i)).ToString(), 60 - 5 * i, vc, flow, !planning && phf > 0 ? flow * phf : null,
                planning ? DesignPhfs[i] : null, designFlow, designFlow / flow,
                planning ? flow * DesignPhfs[i] / (input.K * input.D) : null);
        }

        // The upper service-flow thresholds include equality, including after PHF conversion.
        var index = Array.FindIndex(rows, row => peak <= row.Flow + (betaComparison ? 0 : RoundoffAllowance(row.Flow)));
        var los = peak is double peakFlow
            ? betaComparison ? index < 0 ? "F" : rows[index].Los
                : "ABCDEF"[ResultNumber.Band(peakFlow, rows.Select(row => row.Flow).ToArray(), ResultMeasure.LowerInclusive)].ToString()
            : betaComparison && planning ? rows[input.Target].Los : null;
        var climbingReview = input.Grade && !planning && peak.HasValue && index is -1 or 4;
        double? speed = null;
        if (input.Grade && peak is double flowRate)
        {
            if (index < 0) speed = betaComparison ? 40 : null;
            else if (index == 0) speed = 60;
            else
            {
                var previous = rows[index - 1];
                var abovePrevious = flowRate - previous.Flow;
                var bandWidth = rows[index].Flow - previous.Flow;
                speed = previous.Speed - (betaComparison ? 5 * abovePrevious / bandWidth : 5 * Math.Clamp(abovePrevious / bandWidth, 0, 1));
            }
        }
        var delayed = !betaComparison && !input.Grade && peak is double flatFlow
            ? 100 * (1 - Math.Exp(-.0017 * flatFlow / heavy))
            : (double?)null;
        var lanesExact = rows[input.Target].Lanes;
        var lanes = lanesExact is double exact
            ? betaComparison ? (int)Math.Ceiling(exact - 1e-7) : RequiredLanes(exact)
            : (int?)null;
        var expansionFlow = rows[input.ExpansionTarget].Flow;
        double? expansion = null;
        if (planning && input.CurrentVolume > 0)
        {
            if (input.CurrentVolume < expansionFlow && input.GrowthPercent > 0)
            {
                var growth = input.GrowthPercent / 100;
                if (betaComparison)
                    expansion = Math.Log(expansionFlow / input.CurrentVolume) / Math.Log(1 + growth);
                else
                {
                    var gap = (expansionFlow - input.CurrentVolume) / input.CurrentVolume;
                    var logRatio = double.IsFinite(gap) ? LogOnePlus(gap) : Math.Log(expansionFlow) - Math.Log(input.CurrentVolume);
                    expansion = logRatio / LogOnePlus(growth);
                }
            }
            else if (!betaComparison && input.CurrentVolume >= expansionFlow)
                expansion = 0;
        }

        TwoLaneClimbing? climbing = null;
        if (input.Mode == TwoLaneMode.ClimbingLane)
        {
            var entry = Math.Min(80, input.DesignSpeed);
            var hasProfile = input.TruckSpeedProfile is { Count: > 0 };
            var (endSpeed, startOffset, endOffset) = (input.TruckEndSpeed, input.StartOffset, input.EndOffset);
            var multipleIntervals = false;
            var usedProfileFallback = false;
            int? curveLimit = null;
            TwoLaneTruckSpeedPoint[]? segmentEnds = null;
            if (input.UseAppendixTruckCurves)
            {
                if (gradeSegments is { Count: > 0 })
                    (endSpeed, startOffset, endOffset, multipleIntervals, curveLimit, segmentEnds) = EstimateCompositeTruckCurve(input, gradeSegments);
                else
                    (endSpeed, startOffset, endOffset) = EstimateTruckCurve(input, hasProfile);
                if (hasProfile && (endSpeed is null || startOffset.HasValue && endOffset is null && !multipleIntervals))
                {
                    (endSpeed, startOffset, endOffset, multipleIntervals) = EvaluateTruckProfile(input.TruckSpeedProfile!, input.Length, entry);
                    usedProfileFallback = true;
                }
            }
            else if (hasProfile)
                (endSpeed, startOffset, endOffset, multipleIntervals) = EvaluateTruckProfile(input.TruckSpeedProfile!, input.Length, entry);
            var loss = entry - endSpeed;
            bool? needed = false;
            if (climbingReview)
                needed = loss is null ? null : input.UseAppendixTruckCurves || hasProfile ? startOffset.HasValue : loss > 20;
            double? length = needed == true ? endOffset - startOffset + 45 + 60 : null;
            climbing = new(entry, entry - 20, loss, climbingReview, needed, length, startOffset, endOffset, multipleIntervals)
                { CurveLimitSegment = curveLimit, SegmentEndSpeeds = segmentEnds, UsedSpeedProfileFallback = usedProfileFallback };
        }

        var construction = expansion - input.ConstructionYears;
        if (!betaComparison && construction < 0) construction = 0;
        return new(rows, width, heavy, small, medium, large, rows[^1].Flow, planning ? null : phf, peak, los,
            delayed, speed, !planning && input.D >= .5 ? rows[input.Target].Hourly / input.D : null, lanes,
            expansion, construction, climbing)
        {
            BeyondGradeCapacityTable = input.Grade && input.Slope >= 4 && input.Length >= (input.Slope >= 7 ? 1500 : 2000),
            ReferenceSpeedForPce = input.Grade ? referenceSpeed : null,
            NeedsFourLaneReview = betaComparison ? lanesExact > 1 : lanes > 1,
            ClimbingLaneReview = climbingReview,
            EquivalentGrade = equivalent,
            Improvement = input.HasImprovementInputs() ? EvaluateImprovement(input) : null,
        };
    }

    private static int RequiredLanes(double exact)
    {
        // Absorb rounding from conversion to the design-hour flow while retaining real excess demand.
        return Math.Max(1, (int)Math.Ceiling(exact - RoundoffAllowance(exact)));
    }

    private static double RoundoffAllowance(double value) => 4 * (Math.BitIncrement(value) - value);

    private static double LogOnePlus(double increment)
    {
        // Correct for rounding in 1 + increment when the growth rate or flow gap is small.
        var sum = 1 + increment;
        return sum == 1 ? increment : Math.Log(sum) * (increment / (sum - 1));
    }

    private static TwoLaneImprovement EvaluateImprovement(TwoLaneInput input)
    {
        // Table 7B-1 uses strict lower bounds. Read the highest applicable speed band.
        int? turnoutMinimum = input.TurnoutApproachSpeed switch
        {
            > 96 => 160, > 88 => 130, > 80 => 115, > 64 => 75, > 40 => 60, _ => null,
        };
        bool? meetsMinimum = turnoutMinimum is { } minimum && input.TurnoutLengthM is { } proposed
            ? proposed >= minimum : null;
        var shortSection = input.ShortFourLaneLengthKm;
        bool? withinReference = shortSection is { } km ? km is >= 1.6m and <= 2.4m : null;
        return new(turnoutMinimum, meetsMinimum, withinReference, shortSection >= 2.4m);
    }
}

public static class TwoLaneExamples
{
    public static TwoLaneInput Load(int number)
    {
        var flat = new TwoLaneInput { Small = 10, Medium = 5, Large = .5 };
        var grade = flat with { Grade = true, Phf = .85 };
        var plan = flat with { Mode = TwoLaneMode.Planning, Aadt = 12000 };
        return number switch
        {
            1 => flat with { Name = "예제 1 · 평지 서비스 교통량" },
            2 => flat with { Name = "예제 2 · 평지 서비스수준", Volume = 500 },
            3 => grade with { Name = "예제 3 · 경사지 서비스 교통량" },
            4 => grade with { Name = "예제 4 · 경사지 서비스수준", Volume = 500 },
            5 => grade with { Name = "예제 5 · 오르막차로 설치", Mode = TwoLaneMode.ClimbingLane, Volume = 1000,
                Slope = 7, Length = 1200, Small = 5, Medium = 2, Large = .1, TruckEndSpeed = 34, StartOffset = 400, EndOffset = 1220 },
            6 => plan with { Name = "예제 6 · 계획 차로 수" },
            7 => plan with { Name = "예제 7 · 도로 확장 시기", CurrentVolume = 740, GrowthPercent = 5, ConstructionYears = 4 },
            _ => throw new ArgumentOutOfRangeException(nameof(number)),
        };
    }
}
