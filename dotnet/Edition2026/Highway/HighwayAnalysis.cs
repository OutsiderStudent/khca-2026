using System.Globalization;

namespace Khcm.Edition2026;

public enum HighwayMode { Operation, Planning, Design }
public enum HighwayDesignDemand { Ddhv, Aadt }
public enum HighwayServiceLevel { A, B, C, D, E }

public enum HighwayObstacle { Shoulder, Median, Both }
public enum HighwayWeather { Clear, RainLight, RainModerate, RainHeavy, SnowLight, SnowModerate, SnowHeavy }

public sealed record HighwayInput
{
    public HighwayMode Mode { get; init; }
    public int ForecastYears { get; init; } = 3;
    public decimal AnnualGrowthPercent { get; init; }
    public HighwayServiceLevel ExpansionLevel { get; init; } = HighwayServiceLevel.D;
    public HighwayServiceLevel TargetLevel { get; init; } = HighwayServiceLevel.C;
    public HighwayDesignDemand DesignDemand { get; init; }
    public decimal Aadt { get; init; }
    public decimal K { get; init; } = .14m;
    public decimal D { get; init; } = .65m;

    public bool UsesWorkZone => WorkZone && Mode != HighwayMode.Design;

    public string Name { get; init; } = "";
    public string RouteName { get; init; } = "";
    public string RouteNumber { get; init; } = "";
    public string Direction { get; init; } = "";
    public string StartKm { get; init; } = "";
    public string EndKm { get; init; } = "";
    public int DesignSpeed { get; init; } = 100;
    public int? SpeedLimit { get; init; }
    public int Lanes { get; init; } = 2;
    public decimal LaneWidth { get; init; } = 3.5m;
    public decimal MedianClearance { get; init; } = 1.5m;
    public decimal ShoulderClearance { get; init; } = 1.5m;
    public HighwayObstacle Obstacle { get; init; }
    public decimal GradePercent { get; init; }
    public decimal GradeLengthM { get; init; }
    public bool? KhcsSlopingTerrain { get; init; }
    internal bool IsKhcsSlope => KhcsSlopingTerrain ?? GradePercent >= 2;
    public bool Tunnel { get; init; }
    public bool Bridge { get; init; }
    public decimal TunnelLengthM { get; init; }
    public bool WorkZone { get; init; }
    public int OpenLanes { get; init; } = 1;
    public decimal WorkLengthKm { get; init; }
    public HighwayWeather Weather { get; init; }
    public bool Night { get; init; }
    public decimal Volume { get; init; }
    public decimal Phf { get; init; } = 1m;
    public decimal LightPercent { get; init; }
    public decimal MiddlePercent { get; init; }
    public decimal HeavyPercent { get; init; }

    /// <summary>The section table's extra capacity factor. Reports use it; files do not store it.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public decimal OtherFactor { get; init; } = 1;

    internal void Validate()
    {
        if (Name is null || RouteName is null || RouteNumber is null || Direction is null || StartKm is null || EndKm is null ||
            DesignSpeed is not (80 or 100 or 120) || SpeedLimit is not (null or 80 or 100 or 120) || Lanes is < 2 or > 5 ||
            LaneWidth is < 2.75m or > 10 || !Enum.IsDefined(Obstacle) || !Enum.IsDefined(Weather) || Tunnel && Bridge)
            throw new InvalidDataException("구간명, 설계속도, 차로 수, 차로폭, 장애물 위치와 기상 항목을 확인하세요.");
        if (MedianClearance is < 0 or > 100 || ShoulderClearance is < 0 or > 100 ||
            GradePercent is < 0 or > 100 || GradeLengthM is < 0 or > 100000 ||
            TunnelLengthM is < 0 or > 100000 || WorkLengthKm is < 0 or > 100)
            throw new InvalidDataException("측방여유폭, 종단경사와 구간 길이 값을 확인하세요.");
        if (Volume is < 0 or > 1000000 || Phf is <= 0 or > 1)
            throw new InvalidDataException("교통량은 0~1,000,000대/시, PHF는 0 초과 1 이하여야 합니다.");
        if (LightPercent is < 0 or > 100 || MiddlePercent is < 0 or > 100 || HeavyPercent is < 0 or > 100 || LightPercent + MiddlePercent + HeavyPercent > 100)
            throw new InvalidDataException("중차량 구성비는 모두 0 이상이고 합계는 100% 이하여야 합니다.");
        if (!Enum.IsDefined(Mode) || !Enum.IsDefined(DesignDemand) ||
            !Enum.IsDefined(ExpansionLevel) || !Enum.IsDefined(TargetLevel) ||
            ForecastYears is < 0 or > 100 || AnnualGrowthPercent is < -99.99m or > 100 ||
            Aadt is < 0 or > 10000000 || K is <= 0 or > 1 || D is <= 0 or > 1)
            throw new InvalidDataException("계획 기간·증가율, 목표 서비스수준과 설계교통량 계수를 확인하세요.");
        if (OpenLanes is < 1 or > 3 || UsesWorkZone && (Lanes > 4 || OpenLanes >= Lanes))
            throw new InvalidDataException("공사구간은 편도 2~4차로이며 개방 차로 수는 전체 차로 수보다 작아야 합니다(표 2-14).");
    }
}

public sealed record HighwayForecast(double Volume, double PeakFlow, double VolumeCapacityRatio, double Density, string Grade)
{
    public bool CapacityExceeded => VolumeCapacityRatio > 1;
    public double? EstimatedDensity => CapacityExceeded ? null : Density;
}

public sealed record HighwayPlanningResult(HighwayForecast Future, double ExpansionServiceFlow, double? YearsToExpansion);
public sealed record HighwayDesignResult(double Ddhv, double ServiceFlowPerLane, double ExactLanes, double RequiredLanes)
{
    public double TwoLaneServiceFlow { get; init; }
}

public sealed record HighwayResult(HighwayInput Input, double Density, string Grade,
    double Capacity, double PeakFlow, double VolumeCapacityRatio, int BaseCapacity, double WidthFactor,
    double HeavyVehicleFactor, double TunnelFactor, double ClosureFactor, double WorkLengthFactor,
    double WeatherFactor, double NightFactor, double LightPce, double MiddlePce, double HeavyPce)
{
    public bool CapacityExceeded => VolumeCapacityRatio > 1;
    public double? EstimatedDensity => CapacityExceeded ? null : Density;
    public HighwayPlanningResult? Planning { get; init; }
    public HighwayDesignResult? Design { get; init; }
    public bool BetaBoundaryComparison { get; init; }
}

public static class HighwayAnalysis
{
    private static readonly double[,] Width =
    {
        {1.00, .96, .90, .80, .99, .96, .90, .80},
        { .98, .95, .89, .79, .96, .93, .87, .77},
        { .97, .94, .88, .79, .94, .91, .86, .76},
        { .90, .87, .82, .73, .81, .79, .74, .66},
        {1.00, .95, .88, .77, .99, .95, .88, .77},
        { .98, .94, .87, .76, .97, .93, .86, .76},
        { .97, .93, .87, .76, .96, .92, .85, .75},
        { .94, .91, .85, .74, .91, .87, .81, .70},
    };
    private static readonly int[] NormalCapacity = [2000, 2200, 2300];
    internal static int BasicLaneCapacity(int designSpeed) => NormalCapacity[(designSpeed - 80) / 20];
    private static readonly int[] WorkCapacity = [1850, 2000, 2100];
    internal static int WorkLaneCapacity(int designSpeed) => WorkCapacity[(designSpeed - 80) / 20];

    internal static double TunnelLengthFactor(decimal meters) => meters switch
    {
        < 1000 => .939, < 2000 => .933, _ => .932,
    };

    internal static double WorkClosureFactor(int lanes, int openLanes) => (lanes, openLanes) switch
    {
        (4, 3) => .953, (4, 2) => .904, (4, 1) => .810, (3, 2) => .933, (3, 1) => .836, (2, 1) => .873,
        _ => throw new InvalidDataException("표 2-14에 없는 차로폐쇄 조합입니다."),
    };

    internal static double WorkLengthFactor(int designSpeed, decimal kilometers) => designSpeed < 100
        ? kilometers < 3 ? 1 : .945
        : kilometers < 5 ? 1 : .950;
    private static readonly int[][] MaxServiceFlow =
    [
        [500, 800, 1150, 1500, 2000], [600, 1000, 1350, 1750, 2200], [700, 1150, 1500, 1900, 2300],
    ];
    private static readonly double[][] RatioLimits =
    [
        [.25, .40, .58, .75, 1], [.27, .45, .61, .80, 1], [.30, .50, .65, .83, 1],
    ];
    private static readonly double[] DensityLimits = [6, 10, 14, 19, 28];
    private static readonly double[][] Rain =
    [
        [.97, .94, .92], [.92, .90, .86], [.90, .86, .81],
    ];
    private static readonly double[] Snow = [.87, .75, .67];
    private static readonly double[] Night = [.97, .93, .91];

    // Tables 2-3 through 2-5. Each row contains a, b for each of the three size classes.
    private static readonly double[,] GradeModel =
    {
        { -0.022, 1.103, -0.022, 1.6025, -0.022, 2.103 },
        { -0.029, 1.172, -0.029, 1.6715, -0.029, 2.172 },
        { -0.035, 1.232, -0.035, 1.7319, -0.035, 2.232 },
        { -0.246, 2.316, -0.246, 2.8161, -0.246, 3.316 },
        { -0.283, 2.844, -0.283, 3.3435, -0.283, 3.844 },
        { -0.022, 1.113, -0.022, 1.6125, -0.022, 2.113 },
        { -0.028, 1.183, -0.028, 1.6829, -0.028, 2.183 },
        { -0.325, 2.404, -0.325, 2.9044, -0.325, 3.404 },
        { -0.57, 3.480, -0.57, 3.9798, -0.570, 4.480 },
        { -0.745, 4.487, -0.745, 4.987, -0.745, 5.487 },
        { -0.085, 1.631, -0.085, 2.1307, -0.085, 2.631 },
        { -0.092, 1.944, -0.092, 2.4437, -0.092, 2.944 },
        { -0.411, 3.298, -0.411, 3.7983, -0.411, 4.298 },
        { -0.712, 4.575, -0.712, 5.0746, -0.712, 5.575 },
        { -0.085, 1.731, -0.085, 2.2307, -0.085, 2.731 },
        { -0.165, 2.341, -0.165, 2.8409, -0.165, 3.341 },
        { -0.628, 4.300, -0.628, 4.8003, -0.628, 5.300 },
        { -1.079, 6.356, -1.079, 6.8559, -1.079, 7.356 },
        { -0.085, 2.031, -0.085, 2.5307, -0.085, 3.031 },
        { -0.607, 4.207, -0.607, 4.7072, -0.607, 5.207 },
        { -1.037, 6.283, -1.037, 6.7827, -1.037, 7.283 },
        { -1.22, 7.609, -1.22, 8.1092, -1.220, 8.609 },
        { -0.165, 2.641, -0.165, 3.1409, -0.165, 3.641 },
        { -1.15, 6.804, -1.15, 7.3041, -1.150, 7.804 },
        { -1.267, 7.952, -1.267, 8.4515, -1.267, 8.952 },
        { -0.323, 3.962, -0.323, 4.4615, -0.323, 4.962 },
        { -1.309, 8.546, -1.309, 9.0463, -1.309, 9.546 },
        { -1.437, 9.793, -1.437, 10.293, -1.437, 10.793 },
    };

    public static HighwayResult Calculate(HighwayInput input) => Calculate(input, betaBoundary: false);

    public static HighwayResult CalculateBetaBoundaryComparison(HighwayInput input) => Calculate(input, betaBoundary: true);

    private static HighwayResult Calculate(HighwayInput input, bool betaBoundary)
    {
        input.Validate();
        var designMode = input.Mode == HighwayMode.Design;
        var workZone = input.UsesWorkZone;
        var demand = designMode && input.DesignDemand == HighwayDesignDemand.Aadt
            ? input.Aadt * input.K * input.D : input.Volume;
        if (demand <= 0 || !betaBoundary && input.GradePercent >= 2 && input.GradeLengthM <= 0 ||
            input.Tunnel && input.TunnelLengthM <= 0 || workZone && input.WorkLengthKm <= 0)
            throw new InvalidDataException("교통량과 적용 구간의 길이를 0보다 크게 입력하세요.");

        var speedIndex = (input.DesignSpeed - 80) / 20;
        var limitIndex = ((input.SpeedLimit ?? input.DesignSpeed) - 80) / 20;
        var gradeForHeavyVehicles = input.GradePercent;
        if (betaBoundary) gradeForHeavyVehicles = input.IsKhcsSlope ? Math.Max(2, gradeForHeavyVehicles) : 0;
        var (vehicles, light, middle, heavy) = HeavyVehicles(gradeForHeavyVehicles, input.GradeLengthM,
            input.LightPercent, input.MiddlePercent, input.HeavyPercent, capComposition: betaBoundary);
        var tunnel = input.Tunnel ? TunnelLengthFactor(input.TunnelLengthM) : 1;
        var closure = workZone ? WorkClosureFactor(input.Lanes, input.OpenLanes) : 1;
        var workLength = workZone ? WorkLengthFactor(input.DesignSpeed, input.WorkLengthKm) : 1;
        var weather = input.Weather switch
        {
            HighwayWeather.Clear => 1,
            <= HighwayWeather.RainHeavy => Rain[(int)input.Weather - 1][limitIndex],
            _ => Snow[(int)input.Weather - (int)HighwayWeather.SnowLight],
        };
        var night = input.Night ? Night[limitIndex] : 1;
        var basis = workZone ? WorkLaneCapacity(input.DesignSpeed) : NormalCapacity[speedIndex];
        double lanes = workZone ? input.OpenLanes : input.Lanes;
        var width = WidthFactor(input, input.Lanes);
        // KHCS parses the input text as a double. A decimal-to-double cast can differ at a lane boundary.
        double Numeric(decimal value) => betaBoundary
            ? double.Parse(value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) : (double)value;
        var rawVolume = betaBoundary && designMode && input.DesignDemand == HighwayDesignDemand.Aadt
            ? Numeric(input.Aadt) * Numeric(input.K) * Numeric(input.D) : Numeric(demand);
        var phf = Numeric(input.Phf);
        var peak = rawVolume / phf;
        HighwayDesignResult? design = null;
        if (designMode)
        {
            var maxServiceFlow = MaxServiceFlow[speedIndex][(int)input.TargetLevel];
            var adjustment = vehicles * tunnel * weather * night;
            // Table 2-1 has two width categories. Check the candidate under each applicable category.
            width = WidthFactor(input, 2);
            var perLane = maxServiceFlow * width * adjustment;
            var twoLaneServiceFlow = 2 * perLane;
            var exact = peak / perLane;
            double BeforeCeiling(double count) => betaBoundary ? count - 1e-7 : Math.BitDecrement(count);
            if (BeforeCeiling(exact) > 2)
            {
                width = WidthFactor(input, 3);
                perLane = maxServiceFlow * width * adjustment;
                exact = peak / perLane;
                lanes = Math.Max(3, Math.Ceiling(BeforeCeiling(exact)));
            }
            else
            {
                lanes = Math.Max(1, Math.Ceiling(BeforeCeiling(exact)));
            }
            design = new(rawVolume, perLane, exact, lanes) { TwoLaneServiceFlow = twoLaneServiceFlow };
        }

        var environmentFactor = tunnel * weather * night * closure * workLength;
        double BetaServiceFlow(double perLane) => perLane * lanes * width * vehicles * environmentFactor;
        var capacity = betaBoundary ? BetaServiceFlow(basis) :
            basis * width * vehicles * lanes * tunnel * closure * workLength * weather * night * (double)input.OtherFactor;
        var current = EvaluateTraffic(rawVolume, peak, capacity, speedIndex, betaDensity: betaBoundary);
        HighwayPlanningResult? planning = null;
        if (input.Mode == HighwayMode.Planning)
        {
            var growthRate = Numeric(input.AnnualGrowthPercent) / 100;
            var growth = betaBoundary ? 1 + growthRate : (double)(1 + input.AnnualGrowthPercent / 100);
            var forecastVolume = current.Volume * Math.Pow(growth, input.ForecastYears);
            var future = EvaluateTraffic(forecastVolume, forecastVolume / phf, capacity, speedIndex, betaDensity: betaBoundary);
            var grade = (int)input.ExpansionLevel;
            var serviceFlow = betaBoundary
                ? BetaServiceFlow(workZone ? basis * RatioLimits[speedIndex][grade] : MaxServiceFlow[speedIndex][grade])
                : workZone ? capacity * RatioLimits[speedIndex][grade] : capacity * MaxServiceFlow[speedIndex][grade] / basis;
            double? years = null;
            if (peak >= serviceFlow) years = 0;
            else if (growthRate > 0)
            {
                years = betaBoundary ? Math.Log(serviceFlow / peak) / Math.Log(growth) :
                    LogOnePlus((serviceFlow - peak) / peak) / LogOnePlus(growthRate);
            }
            planning = new(future, serviceFlow, years);
        }
        return new(input, current.Density, current.Grade, capacity, current.PeakFlow, current.VolumeCapacityRatio,
            basis, width, vehicles, tunnel, closure, workLength, weather, night, light, middle, heavy)
        {
            Planning = planning,
            Design = design,
            BetaBoundaryComparison = betaBoundary,
        };
    }

    private static double LogOnePlus(double increment)
    {
        var sum = 1 + increment;
        // Correct the loss of the increment when 1 + increment rounds close to or exactly to 1.
        return sum == 1 ? increment : Math.Log(sum) * (increment / (sum - 1));
    }

    internal static double CapacityRatio(double flow, double capacity)
    {
        var ratio = flow / capacity;
        // Multiplying the capacity factors can put an exactly equal demand a few floating-point steps above 1.
        return ratio > 1 && ratio <= 1 + 1e-15 ? 1 : ratio;
    }

    internal static HighwayForecast EvaluateTraffic(double volume, double peak, double capacity, int speedIndex, bool betaDensity = false)
    {
        var ratio = betaDensity ? peak / capacity : CapacityRatio(peak, capacity);
        var limits = RatioLimits[speedIndex];
        // Inclusive intermediate LOS cutoffs also need room for rounding in the capacity factors.
        var band = Array.FindIndex(limits, limit => ratio <= limit ||
            !betaDensity && limit < 1 && ratio <= limit + 4 * (Math.BitIncrement(limit) - limit));
        if (band < 0) return new(volume, peak, ratio, DensityLimits[^1], "F");

        var previousRatio = band == 0 ? 0 : limits[band - 1];
        var previousDensity = band == 0 ? 0 : DensityLimits[band - 1];
        if (betaDensity)
        {
            var betaValue = DensityLimits[band] - (DensityLimits[band] - previousDensity) /
                (limits[band] - previousRatio) * (limits[band] - ratio);
            return new(volume, peak, ratio, betaValue, "ABCDE"[Array.FindIndex(DensityLimits, limit => betaValue <= limit)].ToString());
        }
        ratio = Math.Min(ratio, limits[band]);
        var density = previousDensity + (ratio - previousRatio) / (limits[band] - previousRatio) *
            (DensityLimits[band] - previousDensity);
        return new(volume, peak, ratio, density,
            "ABCDEF"[ResultNumber.Band(density, DensityLimits, ResultMeasure.LowerInclusive)].ToString());
    }

    internal static double WidthFactor(HighwayInput input, int lanes)
    {
        var clearance = input.Obstacle switch
        {
            HighwayObstacle.Median => input.MedianClearance,
            HighwayObstacle.Both => (input.MedianClearance + input.ShoulderClearance) / 2,
            _ => input.ShoulderClearance,
        };
        var position = (double)((1.5m - Math.Min(clearance, 1.5m)) / .5m);
        var lower = (int)position;
        var upper = Math.Min(lower + 1, 3);
        var row = lanes > 2 ? 4 : 0;
        var widthPosition = (double)((3.5m - Math.Min(input.LaneWidth, 3.5m)) / .25m);
        var near = (int)widthPosition;
        var far = Math.Min(near + 1, 3);
        var offset = input.Obstacle == HighwayObstacle.Both ? 4 : 0;
        double At(int column) => Width[row + lower, offset + column] +
            (position - lower) * (Width[row + upper, offset + column] - Width[row + lower, offset + column]);
        return At(near) + (widthPosition - near) * (At(far) - At(near));
    }

    internal static (double Factor, double Light, double Middle, double Heavy) HeavyVehicles(
        decimal grade, decimal length, decimal lightPercent, decimal middlePercent, decimal heavyPercent,
        bool capComposition = false)
    {
        decimal Composition(decimal ratio) => capComposition ? Math.Min(ratio, 50) : ratio;
        var light = Pce(grade, length, Composition(lightPercent), 0, 1);
        var middle = Pce(grade, length, Composition(middlePercent), 2, 1.5);
        var heavy = Pce(grade, length, Composition(heavyPercent), 4, 2);
        var factor = capComposition
            ? 1 / (1 + (double)lightPercent / 100 * (light - 1) + (double)middlePercent / 100 * (middle - 1) +
                (double)heavyPercent / 100 * (heavy - 1))
            : 1 / (1 + ((double)lightPercent * (light - 1) + (double)middlePercent * (middle - 1) +
                (double)heavyPercent * (heavy - 1)) / 100);
        return (factor, light, middle, heavy);
    }

    private static double Pce(decimal grade, decimal length, decimal percent, int column, double level)
    {
        if (grade < 2 || percent is 0 or > 50) return level;
        var lengthBand = (int)(length / 500);
        var row = grade switch
        {
            < 3 => Math.Min(lengthBand, 4),
            < 4 => 5 + Math.Min(lengthBand, 4),
            < 5 => 10 + Math.Min(lengthBand, 3),
            < 6 => 14 + Math.Min(lengthBand, 3),
            < 7 => 18 + Math.Min(lengthBand, 3),
            < 8 => 22 + Math.Min(lengthBand, 2),
            _ => 25 + Math.Min(lengthBand, 2),
        };
        return GradeModel[row, column] * Math.Log((double)Math.Max(percent, 1)) + GradeModel[row, column + 1];
    }
}

public static class HighwayExamples
{
    public static HighwayInput Load(int number) => number switch
    {
        1 => new() { Name = "예제 1 · 일반 평지", Phf = .95m, Volume = 2000, MiddlePercent = 20, MedianClearance = 1, ShoulderClearance = 1 },
        2 => new() { Name = "예제 2 · 일반 경사지", Volume = 1950, Phf = .92m, MiddlePercent = 15, HeavyPercent = 5,
            LaneWidth = 3.25m, MedianClearance = 1, GradePercent = 2, GradeLengthM = 450 },
        3 => new() { Name = "예제 3 · 확장 시기", Phf = .95m, Mode = HighwayMode.Planning, DesignSpeed = 80, Lanes = 3,
            Volume = 2800, AnnualGrowthPercent = 5, ForecastYears = 3, GradePercent = 3, GradeLengthM = 450,
            MiddlePercent = 10, HeavyPercent = 10 },
        4 => new() { Name = "예제 4 · 설계 차로 수", Mode = HighwayMode.Design,
            Volume = 3500, Phf = .90m, MiddlePercent = 23, HeavyPercent = 2 },
        5 => new() { Name = "예제 5 · 터널", Volume = 2000, Phf = .98m, MiddlePercent = 10,
            LaneWidth = 3.6m, MedianClearance = 1, ShoulderClearance = 2, Obstacle = HighwayObstacle.Median, Tunnel = true, TunnelLengthM = 1200 },
        6 => new() { Name = "예제 6 · 공사", Phf = .95m, Volume = 2000, MiddlePercent = 20, Lanes = 3, LaneWidth = 3.6m, ShoulderClearance = 2.5m,
            WorkZone = true, OpenLanes = 2, WorkLengthKm = 6 },
        _ => throw new ArgumentOutOfRangeException(nameof(number)),
    };
}
