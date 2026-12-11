namespace Khcm.Edition2026;

public enum BicycleMode { Basic = 1, Signal, Urban }
public sealed record BicycleFlow(double? Mean = 0, double? Deviation = 0, double? Volume = 0);
public sealed record BicycleSignal(double? Green, double? Cycle, bool Pedestrian = false, double? Crossing = 0,
    double? Width = null, double? Bikes = null, double? Pmd = null)
{
    public string? KhcsSignalLabel { get; init; }
}
public sealed record BicycleSegment(double? Length, double? Speed);
public sealed record BicycleInput
{
    public string Name { get; init; } = "";
    public string SegmentName { get; init; } = "";
    public string Manager { get; init; } = "";
    public string SurveyDate { get; init; } = "";
    public int TimePeriod { get; init; } = -1;
    public int BikeType { get; init; } = -1;
    public int InstallType { get; init; } = -1;
    public BicycleMode Mode { get; init; } = BicycleMode.Basic;
    public bool TwoWay { get; init; } = true;
    public double Width { get; init; } = 2.4;
    public double LeftClearance { get; init; }
    public double RightClearance { get; init; }
    public double? LeftObstacleDistance { get; init; }
    public double? RightObstacleDistance { get; init; }
    public IReadOnlyList<BicycleFlow> Forward { get; init; } = [new(), new(), new()];
    public IReadOnlyList<BicycleFlow> Reverse { get; init; } = [new(), new(), new()];
    public double Bikes { get; init; }
    public double Pmd { get; init; }
    public IReadOnlyList<BicycleSignal> Signals { get; init; } = [];
    public IReadOnlyList<BicycleSegment> Segments { get; init; } = [];
}
public sealed record BicyclePassingInteraction(int PassedMode, double Total, double Ordinary, double Delayed,
    double OrdinarySeconds, double DelayedSeconds, double OrdinaryLoss, double DelayedLoss);
public sealed record BicyclePassing(int Direction, int Mode, double Demand, double FreeSpeed, double Speed,
    double OrdinaryPasses, double DelayedPasses, double OrdinaryLoss, double DelayedLoss)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<BicyclePassingInteraction> Interactions { get; init; } = [];
}
public sealed record BicycleCrossingTiming(double WeightedSpeed, double StartupLoss, double CrossingTime);

public sealed record BicycleSignalResult(double EffectiveGreen, double Demand, double Capacity, double Delay, string Los)
{
    public BicycleSignal? AdjustedInput { get; init; }
    public double SaturationFactor { get; init; }
    public BicycleCrossingTiming? CrossingTiming { get; init; }
}
public sealed record BicycleResult(string Los, double? Speed = null, double? Ratio = null, double? Width = null,
    double? TravelTime = null, IReadOnlyList<BicyclePassing>? Passing = null, IReadOnlyList<BicycleSignalResult>? Signals = null)
{
    public bool UsesDefaultSpeedRatio { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public double? PassingWidthFactor { get; init; }
}

public static class BicycleAnalysis
{
    private readonly record struct PassingFlow(double Mean, double Deviation, double Volume)
    {
        public PassingFlow(BicycleFlow input) : this(input.Mean ?? 0, input.Deviation ?? 0, input.Volume ?? 0) { }
    }

    private static readonly double[] FreeSpeeds = [18.5, 22];
    private static readonly double[] Accelerations = [.25, .5];
    public const double PassingDeceleration = .85;

    public static (double Bicycle, double Pmd) PassingAccelerations => (Accelerations[0], Accelerations[1]);
    public static (double Bicycle, double Pmd) SignalFreeSpeeds => (FreeSpeeds[0], FreeSpeeds[1]);

    private static readonly double[,] PassingLengths = { { 35, 70, 25 }, { 30, 70, 20 } };
    private static readonly double[] BasicLevels = [.83, .77, .71, .67, .63];
    private static readonly double[] SignalLevels = [8, 12, 25, 40, 55];
    private static readonly double[] UrbanLevels = [12, 10, 8, 7, 6];
    private static bool InRange(double n, double lower, double upper) => double.IsFinite(n) && n >= lower && n <= upper;

    public static (double? Previous, double? Current) ServiceBand(BicycleMode mode, string grade)
    {
        if (grade.Length != 1 || grade[0] is < 'A' or > 'F')
            throw new ArgumentException("자전거도로 서비스수준은 A~F입니다.", nameof(grade));
        var levels = mode switch
        {
            BicycleMode.Basic => BasicLevels,
            BicycleMode.Signal => SignalLevels,
            BicycleMode.Urban => UrbanLevels,
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        var index = grade[0] - 'A';
        return (index > 0 ? levels[index - 1] : null, index < levels.Length ? levels[index] : null);
    }

    public static BicycleResult Calculate(BicycleInput input) => Calculate(input, betaComparison: false);

    public static BicycleResult CalculateBetaComparison(BicycleInput input) => Calculate(input, betaComparison: true);

    public static BicycleInput BetaBasicGeometry(BicycleInput input) => input with
    {
        Width = Limit(input.Width, 10),
        LeftClearance = Limit(input.LeftClearance, 2),
        RightClearance = Limit(input.RightClearance, 2),
        LeftObstacleDistance = input.LeftObstacleDistance is double left ? Limit(left, 2) : null,
        RightObstacleDistance = input.RightObstacleDistance is double right ? Limit(right, 2) : null,
    };

    private static double Limit(double value, double maximum) => double.IsFinite(value) ? Math.Clamp(value, 0, maximum) : value;

    public static BicycleInput BetaUrbanDefaults(BicycleInput input) => input with
    {
        Width = Limit(input.Width, 3.5),
        Bikes = Limit(input.Bikes, 9999),
        Pmd = Limit(input.Pmd, 9999),
    };

    private static BicycleResult Calculate(BicycleInput input, bool betaComparison)
    {
        if (betaComparison && input.Mode == BicycleMode.Basic)
            input = BetaBasicGeometry(input);
        if (betaComparison && input.Mode == BicycleMode.Urban)
            input = BetaUrbanDefaults(input);
        var basic = input.Mode == BicycleMode.Basic;
        var maximumWidth = basic ? double.MaxValue : 3.5;
        if (!(betaComparison && input.Mode == BicycleMode.Signal) &&
            (!InRange(input.Width, 0, maximumWidth) || !InRange(input.Bikes, 0, 9999) || !InRange(input.Pmd, 0, 9999)))
            throw new InvalidDataException("자전거도로 폭과 교통량의 범위를 확인하세요.");
        if (basic) return Basic(input, betaComparison);
        if (input.Mode == BicycleMode.Signal && input.Signals.Count != 1)
            throw new InvalidDataException("신호교차로 분석에는 신호조건 한 행을 입력하세요.");
        if (betaComparison && input.Mode == BicycleMode.Urban && input.Signals.Count == 0)
            throw new InvalidDataException("KHCS 베타의 도시가로 분석은 신호교차로가 한 곳 이상 필요합니다.");
        var signals = input.Signals.Select(signal => Signal(input, signal, betaComparison)).ToArray();
        if (input.Mode == BicycleMode.Signal) return new(signals[0].Los, Signals: signals);
        if (input.Mode != BicycleMode.Urban || input.Segments.Count == 0)
            throw new InvalidDataException("도시가로 분석에는 부분 구간이 하나 이상 필요합니다.");
        var segments = input.Segments.Select(segment => (Length: segment.Length ?? 0, Speed: segment.Speed ?? 0)).ToArray();
        for (var i = 0; i < segments.Length; i++)
        {
            var (length, segmentSpeed) = segments[i];
            if (!double.IsFinite(length) || !double.IsFinite(segmentSpeed) ||
                !betaComparison && (!InRange(length, 0, 9999) || !InRange(segmentSpeed, 0, 9999)))
                throw new InvalidDataException($"부분 구간 {i + 1}의 길이와 평균 통행속도를 확인하세요.");
            if (length > 0 && segmentSpeed <= 0)
                throw new InvalidDataException($"부분 구간 {i + 1}의 평균 통행속도는 0km/h보다 커야 합니다.");
        }
        var distance = betaComparison ? segments.Sum(segment => segment.Length) :
            AnalysisMath.CompensatedSum(segments, segment => segment.Length);
        if (distance <= 0 && !betaComparison) throw new InvalidDataException("총 분석구간 길이를 확인하세요.");
        if (betaComparison)
        {
            var hours = segments.Where(segment => segment.Speed > 0).Sum(segment => segment.Length / segment.Speed) +
                signals.Sum(signal => signal.Delay) / 3600;
            var betaSpeed = hours > 0 ? distance / hours : 0;
            return new(Grade(betaSpeed, UrbanLevels, betaComparison: true), Speed: betaSpeed, TravelTime: hours * 3600, Signals: signals);
        }
        var runningTime = AnalysisMath.CompensatedSum(segments.Where(segment => segment.Length > 0),
            segment => 3600 * segment.Length / segment.Speed);
        var seconds = runningTime + AnalysisMath.CompensatedSum(signals, signal => signal.Delay);
        var scaledDistance = distance * 3600;
        var speed = scaledDistance / seconds;
        // Table 14-25 uses strict speed thresholds.
        var gradeIndex = ResultNumber.Band(speed, UrbanLevels, ResultMeasure.HigherExclusive);
        return new("ABCDEF"[gradeIndex].ToString(), Speed: speed, TravelTime: seconds, Signals: signals);
    }

    private static BicycleResult Basic(BicycleInput input, bool betaComparison)
    {
        var forwardFlows = input.Forward.Select(flow => new PassingFlow(flow)).ToArray();
        var reverseFlows = input.TwoWay ? input.Reverse.Select(flow => new PassingFlow(flow)).ToArray() : [];
        if (input.Forward.Count != 3 || input.Reverse.Count != 3 || forwardFlows.Concat(reverseFlows).Any(row =>
                !double.IsFinite(row.Mean) || !double.IsFinite(row.Deviation) || !double.IsFinite(row.Volume) ||
                !betaComparison && (!InRange(row.Mean, 0, 25) || !InRange(row.Deviation, 0, 25) || !InRange(row.Volume, 0, 9999) ||
                    row.Mean == 0 && row.Volume > 0)) ||
            !InRange(input.LeftClearance, 0, double.MaxValue) || !InRange(input.RightClearance, 0, double.MaxValue) ||
            input.LeftObstacleDistance is double left && !InRange(left, 0, double.MaxValue) ||
            input.RightObstacleDistance is double right && !InRange(right, 0, double.MaxValue))
            throw new InvalidDataException("두 방향의 통행수단별 속도·교통량과 측방여유를 확인하세요.");
        if (!betaComparison && forwardFlows[0].Volume == 0 && forwardFlows[1].Volume == 0)
            throw new InvalidDataException("분석 방향의 일반자전거 또는 전동PMD 교통량을 입력해야 통행속도비를 산정할 수 있습니다.");
        static double Reduction(double? distance) => distance.HasValue ? Math.Max(.25 - distance.Value, 0) : 0;
        var width = input.Width + input.LeftClearance + input.RightClearance -
            Reduction(input.LeftObstacleDistance) - Reduction(input.RightObstacleDistance);
        if (!InRange(width, input.TwoWay ? 1.2 : .7, input.TwoWay ? 3.5 : 2))
            throw new InvalidDataException("실질 유효폭은 양방 1.2~3.5m, 일방 0.7~2.0m입니다.");
        var factor = Math.Clamp(1 - .5 * (width - 1.2) / 2.3, 0, 1);
        var forward = Direction(1, forwardFlows, reverseFlows, width, factor, betaComparison);
        var reverse = input.TwoWay ? Direction(2, reverseFlows, forwardFlows, width, factor, betaComparison) : [];
        var demand = forward.Sum(row => row.Demand);
        var speed = forward.Sum(row => row.Demand * row.Speed);
        var free = forward.Sum(row => row.Demand * row.FreeSpeed);
        var usesDefaultRatio = demand <= 0 || free <= 0;
        var ratio = usesDefaultRatio ? 1 : speed / free;
        var averageSpeed = demand > 0 ? speed / demand : 0;
        return new(Grade(ratio, BasicLevels, betaComparison: betaComparison), averageSpeed, ratio, width, Passing: [.. forward, .. reverse])
            { UsesDefaultSpeedRatio = usesDefaultRatio, PassingWidthFactor = factor };
    }

    private static BicyclePassing[] Direction(int direction, IReadOnlyList<PassingFlow> same,
        IReadOnlyList<PassingFlow> opposite, double width, double factor, bool betaComparison)
    {
        static double Density(PassingFlow flow) => flow.Mean > 0 ? flow.Volume / flow.Mean : 0;
        var opposingVolume = opposite.Sum(flow => flow.Volume);
        var opposingSpeed = opposingVolume > 0 ? opposite.Sum(flow => flow.Mean * flow.Volume) / opposingVolume : 0;
        var opposingDensity = opposite.Sum(Density);
        var result = new BicyclePassing[2];
        for (var mode = 0; mode < result.Length; mode++)
        {
            var free = FreeSpeeds[mode];
            var accel = Accelerations[mode];
            const double decel = PassingDeceleration;
            var ordinary = 0d;
            var delayed = 0d;
            var ordinaryLoss = 0d;
            var delayedLoss = 0d;
            var interactions = new List<BicyclePassingInteraction>(same.Count);
            for (var kind = 0; kind < same.Count; kind++)
            {
                var flow = same[kind];
                var density = Density(flow);
                if (density == 0 || same[mode].Volume == 0) continue;
                var totalPasses = 0d;
                double speedReduction;
                if (flow.Deviation <= 0)
                {
                    if (betaComparison)
                    {
                        if (flow.Mean > free) continue;
                        totalPasses = BetaZeroDeviationPasses(flow.Mean, free);
                        // The beta evaluates the step CDF and returns zero density for its speed moment.
                        speedReduction = free / 3.6;
                    }
                    else
                    {
                        // With zero dispersion all observed speeds are concentrated at their mean.
                        if (flow.Mean >= free) continue;
                        totalPasses = free - flow.Mean;
                        speedReduction = totalPasses / 3.6;
                    }
                }
                else
                {
                    var speedMoment = 0d;
                    var step = free / 100;
                    for (var bin = 1; bin <= 100; bin++)
                    {
                        var low = (bin - 1) * step;
                        var high = bin * step;
                        totalPasses += .5 * (Cdf(low, flow) + Cdf(high, flow)) * step;
                        speedMoment += .5 * (Pdf(low, flow) + Pdf(high, flow)) * high * step;
                    }
                    var probability = Cdf(free, flow);
                    speedReduction = probability > 0 ? Math.Max(0, free - speedMoment / probability) / 3.6 : 0;
                }
                totalPasses *= density;
                var passLength = PassingLengths[mode, kind] / 1000;
                var conflictDistance = (passLength / free + 1d / 720) * (free + opposingSpeed) * factor;
                var gapDemand = conflictDistance * opposingDensity;
                var gapProbability = 1 - Math.Exp(-gapDemand);
                var blocked = totalPasses * (1 - Math.Exp(-passLength * density)) * gapProbability;
                var clear = totalPasses - blocked;

                var freeMps = free / 3.6;
                var loss = width >= 2 ? 0 : width >= 1.2 ? speedReduction * (2 - width) / .8 :
                    freeMps - (1.25 + (freeMps - speedReduction - 1.25) * (width - .7) / .5);
                double Maneuver(double difference) => difference * difference * (1 / decel + 1 / accel) / (2 * freeMps);
                ordinary += clear;
                delayed += blocked;
                var ordinarySeconds = Maneuver(loss);
                var ordinaryImpact = clear * ordinarySeconds;
                ordinaryLoss += ordinaryImpact;
                if (blocked == 0 || !betaComparison && (blocked < 0 || gapProbability <= 1e-10))
                {
                    interactions.Add(new(kind, totalPasses, clear, blocked, ordinarySeconds, 0, ordinaryImpact, 0));
                    continue;
                }
                var waitingLoss = 0d;
                var closingSpeed = flow.Mean + opposingSpeed;
                if (gapProbability > 1e-10 && closingSpeed > 0)
                {
                    var rejectedGaps = Math.Ceiling(Math.Exp(Math.Min(gapDemand, 600))) - 1;
                    var averageOccupied = (1 / opposingDensity - (conflictDistance + 1 / opposingDensity) * Math.Exp(-gapDemand)) / gapProbability;
                    var waiting = 3600 * averageOccupied * (rejectedGaps - .5) / closingSpeed;
                    waitingLoss = waiting * speedReduction / freeMps;
                }
                var delayedSeconds = Maneuver(speedReduction) + waitingLoss;
                var delayedImpact = blocked * delayedSeconds;
                delayedLoss += delayedImpact;
                interactions.Add(new(kind, totalPasses, clear, blocked, ordinarySeconds, delayedSeconds, ordinaryImpact, delayedImpact));
            }
            var speed = free / (1 + (ordinaryLoss + delayedLoss) / 3600);
            result[mode] = new(direction, mode, same[mode].Volume, free, speed, ordinary, delayed, ordinaryLoss, delayedLoss)
                { Interactions = interactions };
        }
        return result;
    }

    private static double BetaZeroDeviationPasses(double mean, double freeSpeed)
    {
        var fraction = 0d;
        var previous = 1d;
        for (var bin = 1; bin <= 100; bin++)
        {
            var atSpeed = freeSpeed * (1 - bin * .01) >= mean ? 1d : 0d;
            fraction += .01 * (previous + atSpeed) / 2;
            previous = atSpeed;
        }
        return fraction * freeSpeed;
    }

    private static double Cdf(double speed, PassingFlow flow)
    {
        var z = (speed - flow.Mean) / (flow.Deviation * Math.Sqrt(2));
        var t = 1 / (1 + .3275911 * Math.Abs(z));
        var approximation = 1 - (((((1.061405429 * t - 1.453152027) * t + 1.421413741) * t - .284496736) * t +
            .254829592) * t * Math.Exp(-z * z));
        return .5 * (1 + (z < 0 ? -approximation : approximation));
    }
    private static double Pdf(double speed, PassingFlow flow)
    {
        var z = (speed - flow.Mean) / flow.Deviation;
        return Math.Exp(-.5 * z * z) / (flow.Deviation * Math.Sqrt(2 * Math.PI));
    }

    public static (double Width, double Bikes, double Pmd) SignalInputs(BicycleInput input, BicycleSignal signal)
    {
        var width = signal.Width is null or 0 ? input.Width : signal.Width.Value;
        var usesLocal = (signal.Bikes ?? 0) > 0 || (signal.Pmd ?? 0) > 0;
        return (width, usesLocal ? signal.Bikes ?? 0 : input.Bikes, usesLocal ? signal.Pmd ?? 0 : input.Pmd);
    }

    private static BicycleSignal BetaSignalSettings(BicycleSignal signal) => signal with
    {
        Cycle = Math.Clamp(signal.Cycle.GetValueOrDefault(), 1, 300),
        Green = Math.Clamp(signal.Green.GetValueOrDefault(), 0, 100),
        Crossing = signal.Pedestrian ? Math.Clamp(signal.Crossing.GetValueOrDefault(), 0, 100) : 0,
    };

    private static BicycleSignalResult Signal(BicycleInput input, BicycleSignal original, bool betaComparison)
    {
        if (!double.IsFinite(original.Cycle.GetValueOrDefault()) || !double.IsFinite(original.Green.GetValueOrDefault()) ||
            !double.IsFinite(original.Crossing.GetValueOrDefault()) ||
            !double.IsFinite(original.Bikes.GetValueOrDefault()) || !double.IsFinite(original.Pmd.GetValueOrDefault()))
            throw new InvalidDataException("자전거도로의 신호시간, 횡단도 길이와 교통량은 유한한 수로 입력하세요.");
        var urbanBeta = betaComparison && input.Mode == BicycleMode.Urban;
        var singleBeta = betaComparison && input.Mode == BicycleMode.Signal;
        var signal = singleBeta ? BetaSignalSettings(original) : original;
        if (urbanBeta && signal.Width < 0) signal = signal with { Width = input.Width };
        var (width, bikes, pmd) = SignalInputs(input, signal);
        if (singleBeta)
        {
            var applied = (Width: Limit(width, 3.5), Bikes: Limit(bikes, 9999), Pmd: Limit(pmd, 9999));
            signal = signal with
            {
                Width = applied.Width == width ? signal.Width : applied.Width,
                Bikes = applied.Bikes == bikes ? signal.Bikes : applied.Bikes,
                Pmd = applied.Pmd == pmd ? signal.Pmd : applied.Pmd,
            };
            (width, bikes, pmd) = applied;
        }
        var cycle = signal.Cycle.GetValueOrDefault();
        var green = signal.Green.GetValueOrDefault();
        var crossing = signal.Crossing.GetValueOrDefault();
        if (cycle <= 0) throw new InvalidDataException("자전거도로 교차로의 신호주기는 0초보다 커야 합니다.");
        if (green > cycle) throw new InvalidDataException("자전거도로 교차로의 녹색시간은 신호주기 이하여야 합니다.");
        if (!InRange(width, 0, 3.5) || !double.IsFinite(bikes) || !double.IsFinite(pmd) ||
            !betaComparison && (cycle > 9999 || green < 0 || crossing < 0 ||
                !InRange(signal.Bikes.GetValueOrDefault(), 0, 9999) || !InRange(signal.Pmd.GetValueOrDefault(), 0, 9999)) ||
            input.Mode == BicycleMode.Signal && crossing > 9999)
            throw new InvalidDataException("자전거도로의 교차로 폭, 교통량과 신호시간을 확인하세요.");
        var demand = bikes + pmd;
        var speed = demand > 0 ? (bikes * FreeSpeeds[0] + pmd * FreeSpeeds[1]) / demand / 3.6 : FreeSpeeds[0] / 3.6;
        BicycleCrossingTiming? crossingTiming = null;
        if (signal.Pedestrian)
        {
            const double startupLoss = 2.3;
            if (betaComparison)
            {
                // KHCS stores the mode-specific free speeds in m/s before weighting them.
                const double bicycleSpeed = 5.138888888888888, pmdSpeed = 6.111111111111111;
                speed = demand > 0 ? (bikes * bicycleSpeed + pmd * pmdSpeed) / demand : bicycleSpeed;
            }
            var crossingTime = crossing / speed;
            crossingTiming = new(speed, startupLoss, crossingTime);
            green = betaComparison ? Math.Max(0, green - startupLoss - crossingTime) : Math.Max(0, green - (startupLoss + crossingTime));
        }
        else if (urbanBeta) green = Math.Max(0, green);
        var factor = width switch
        {
            <= 1 => .8, <= 1.5 => .8 + (.87 - .8) * (width - 1) / .5,
            <= 2 => .87 + (.92 - .87) * (width - 1.5) / .5,
            < 2.5 => .92 + (1 - .92) * (width - 2) / .5, _ => 1,
        };
        var greenRatio = green / cycle;
        var capacity = betaComparison ? 3000 * factor * green / cycle : 3000 * factor * greenRatio;
        var saturation = capacity > 0 ? Math.Min(1, demand / capacity) : 1;
        var redRatio = 1 - greenRatio;
        var delay = 0d;
        if (greenRatio < 1)
        {
            var denominator = 1 - greenRatio * saturation;
            if (betaComparison)
                delay = denominator < 1e-10 ? 9999 : .5 * cycle * redRatio * redRatio / denominator;
            else
                // At saturation equation 14-26 reduces to half of the cycle's effective red time.
                delay = saturation == 1 ? .5 * (cycle - green) : .5 * cycle * redRatio * redRatio / denominator;
        }
        return new(green, demand, capacity, delay, Grade(delay, SignalLevels, true, betaComparison))
            { AdjustedInput = signal == original ? null : signal, SaturationFactor = factor, CrossingTiming = crossingTiming };
    }

    private static string Grade(double value, double[] levels, bool lowerIsBetter = false, bool betaComparison = false)
    {
        if (!betaComparison) value = ResultNumber.Judgment(value);
        var index = Array.FindIndex(levels, boundary => lowerIsBetter ? value < boundary : value > boundary);
        return "ABCDEF"[index < 0 ? 5 : index].ToString();
    }
}

public static class BicycleExamples
{
    public static BicycleInput Load(int example)
    {
        if (example is < 1 or > 6) throw new ArgumentOutOfRangeException(nameof(example));
        BicycleInput model = example switch
        {
            1 => new()
            {
                Width = 2.4, LeftClearance = .15, RightClearance = .2, LeftObstacleDistance = .1, RightObstacleDistance = .05,
                Forward = [new(15, 3.6, 600), new(), new()], Reverse = [new(17, 3.6, 300), new(), new()],
            },
            2 => new()
            {
                Forward = [new(15, 3.6, 600), new(), new(4.5, 1.5, 60)],
                Reverse = [new(17, 3.6, 300), new(), new(4.5, 1.5, 30)],
            },
            3 => new()
            {
                Forward = [new(15, 3.6, 400), new(20, 2.2, 200), new(4.5, 1.5, 60)],
                Reverse = [new(17, 3.6, 200), new(21, 2.2, 100), new(4.5, 1.5, 30)],
            },
            4 => new() { Mode = BicycleMode.Signal, Width = 2, Bikes = 200, Signals = [new(40, 100)] },
            5 => new() { Mode = BicycleMode.Signal, Width = 2, Bikes = 150, Pmd = 50, Signals = [new(40, 100, true, 35)] },
            _ => new()
            {
                Mode = BicycleMode.Urban, Width = 1.5, Bikes = 250, Signals = [new(30, 100), new(40, 100), new(50, 100)],
                Segments = [new(.25, 14), new(.2, 14), new(.25, 14), new(.3, 14)],
            },
        };
        return model with { Name = $"제14장 예제 {example}" };
    }
}
