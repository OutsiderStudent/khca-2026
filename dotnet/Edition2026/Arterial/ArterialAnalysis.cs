namespace Khcm.Edition2026;

public enum ArterialMethod { TravelTimeSurvey, SignalDelay }
public enum ArterialEnd { Intersection, Crosswalk, SpeedChange }
public sealed record ArterialSegment(string Start, string End, double Length, double SpeedLimit, ArterialEnd EndType,
    double? Delay = null, bool CombineWithNextCrosswalk = false)
{
    public int? BetaDelayRow { get; init; }
    public bool IsSignal => EndType == ArterialEnd.Intersection || EndType == ArterialEnd.Crosswalk && !CombineWithNextCrosswalk;
    public double RunningTime => 3.6 * Length / SpeedLimit;
}
public sealed record ArterialSample(string Vehicle, double? TravelTime, double? TravelSpeed = null);
public sealed record ArterialDelayEntry(string End, string EndType, double? Delay)
{
    public int? BetaDelayRow { get; init; }
}
public sealed record ArterialInput
{
    public string Name { get; init; } = "";
    public string StartPoint { get; init; } = "";
    public string EndPoint { get; init; } = "";
    public string Direction { get; init; } = ArterialFiles.ForwardDirection;
    public int Lanes { get; init; } = 2;
    public ArterialMethod Method { get; init; }
    public IReadOnlyList<ArterialSegment> Segments { get; init; } = [];
    public IReadOnlyList<ArterialSample> Samples { get; init; } = [];
    public IReadOnlyList<ArterialDelayEntry> UnmatchedDelays { get; init; } = [];
}
public sealed record ArterialThreshold(string Los, double MinimumSpeed);
public sealed record ArterialResult(double Length, double RunningTime, double Delay, double TravelTime, double Speed, string Los,
    IReadOnlyList<ArterialThreshold> Thresholds, IReadOnlyList<string> Notices, int? SurveySampleCount = null,
    IReadOnlyList<double?>? AppliedSegmentDelays = null)
{
    public IReadOnlyList<double> SpeedBoundaries => Thresholds.Take(5).Select(threshold => threshold.MinimumSpeed).ToArray();
}

public static class ArterialAnalysis
{
    private static readonly double[] IntersectionDelay = [15, 30, 50, 70, 100];
    private static readonly double[] CrosswalkDelay = [5, 10, 17, 23, 33];
    public static (double Intersection, double Crosswalk) ApproachDelayLimits(int gradeIndex) =>
        (IntersectionDelay[gradeIndex], CrosswalkDelay[gradeIndex]);

    public static string EndName(ArterialEnd end) => end switch
    {
        ArterialEnd.Intersection => "신호교차로", ArterialEnd.Crosswalk => "신호횡단보도",
        ArterialEnd.SpeedChange => "제한속도 변경지점", _ => "",
    };

    internal static void ValidateCrosswalkGroups(IReadOnlyList<ArterialSegment> segments)
    {
        // Chapter 12 §3.3.1.2: a group of adjacent crosswalks has one boundary at its downstream crosswalk.
        ArterialEnd? nextSignal = null;
        for (var i = segments.Count - 1; i >= 0; i--)
        {
            var segment = segments[i];
            if (segment.CombineWithNextCrosswalk && (segment.EndType != ArterialEnd.Crosswalk || nextSignal != ArterialEnd.Crosswalk))
                throw new InvalidDataException($"소구간 {i + 1}은 다음 신호가 횡단보도일 때만 묶을 수 있습니다.");
            if (segment.EndType != ArterialEnd.SpeedChange) nextSignal = segment.EndType;
        }
    }

    internal static double? SampleTime(ArterialSample sample, double length, int row, bool allowNegativeTime = false)
    {
        if (sample.TravelTime is double time && (!double.IsFinite(time) || time < 0 && !allowNegativeTime) ||
            sample.TravelSpeed is double speed && (!double.IsFinite(speed) || speed < 0))
            throw new InvalidDataException($"조사 표본 {row}행의 통행시간과 통행속도는 0 이상이어야 합니다.");
        if (sample.TravelSpeed is not > 0) return sample.TravelTime;
        if (sample.TravelTime.GetValueOrDefault() != 0)
            throw new InvalidDataException($"조사 표본 {row}행에는 통행시간과 통행속도 중 하나를 입력하세요.");
        // KHCM 2026, Chapter 12, Equation 12-2: mean travel time yields the harmonic mean of vehicle speeds.
        var equivalentTime = 3.6 * length / sample.TravelSpeed.Value;
        if (!double.IsFinite(equivalentTime) || equivalentTime <= 0)
            throw new InvalidDataException($"조사 표본 {row}행의 통행속도와 분석구간 길이를 확인하세요.");
        return equivalentTime;
    }

    public static ArterialResult Calculate(ArterialInput input) => Calculate(input, betaComparison: false);

    public static ArterialResult CalculateBetaComparison(ArterialInput input) => Calculate(input, betaComparison: true);

    private static ArterialResult Calculate(ArterialInput input, bool betaComparison)
    {
        if (!Enum.IsDefined(input.Method) || input.Lanes < 1)
            throw new InvalidDataException("분석 방법과 기본차로수를 확인하세요.");
        if (input.Segments.Count == 0)
            throw new InvalidDataException("소구간을 하나 이상 입력하세요.");
        for (var i = 0; i < input.Segments.Count; i++)
        {
            var segment = input.Segments[i];
            if (!double.IsFinite(segment.Length) || segment.Length <= 0)
                throw new InvalidDataException($"소구간 {i + 1}의 길이는 0m보다 커야 합니다.");
            if (!double.IsFinite(segment.SpeedLimit) || segment.SpeedLimit <= 0)
                throw new InvalidDataException($"소구간 {i + 1}의 제한속도는 0km/h보다 커야 합니다.");
            if (!Enum.IsDefined(segment.EndType))
                throw new InvalidDataException($"소구간 {i + 1}의 종점 유형을 확인하세요.");
        }
        ValidateCrosswalkGroups(input.Segments);

        var length = betaComparison ? input.Segments.Sum(s => s.Length) : AnalysisMath.CompensatedSum(input.Segments, s => s.Length);
        var running = betaComparison ? input.Segments.Sum(s => s.RunningTime) : AnalysisMath.CompensatedSum(input.Segments, s => s.RunningTime);
        var intersections = input.Segments.Count(s => s.EndType == ArterialEnd.Intersection);
        var crosswalks = input.Segments.Count(s => s.EndType == ArterialEnd.Crosswalk && s.IsSignal);
        var signals = intersections + crosswalks;
        var notices = new List<string>();
        if (input.Lanes < 2) notices.Add("한 방향 기본차로가 2개 미만입니다.");
        if (length < 1500) notices.Add("분석구간 길이가 1.5km 미만입니다.");
        if (signals < 3) notices.Add("신호교차로와 신호횡단보도의 합이 3개 미만입니다.");
        if (signals > 0 && length / signals > 3000) notices.Add("신호기 평균 간격이 3km를 초과합니다.");

        double travelTime;
        double delay;
        int? surveySampleCount = null;
        double?[]? appliedSegmentDelays = null;
        if (input.Method == ArterialMethod.TravelTimeSurvey)
        {
            var measured = input.Samples.Select((sample, index) => SampleTime(sample, length, index + 1, allowNegativeTime: betaComparison))
                .Where(time => time > 0).Select(time => time!.Value).ToArray();
            if (measured.Length == 0)
                throw new InvalidDataException("유효한 구간통행시간 표본을 하나 이상 입력하세요.");
            surveySampleCount = measured.Length;
            travelTime = betaComparison ? measured.Average() : AnalysisMath.CompensatedSum(measured, time => time) / measured.Length;
            delay = Math.Max(0, travelTime - running);
            if (measured.Length < input.Samples.Count)
                notices.Add(betaComparison
                    ? "통행시간이 비어 있거나 0 이하인 표본은 베타 기준에 따라 평균에서 제외했습니다."
                    : "통행시간과 통행속도가 모두 비어 있거나 0인 표본은 평균에서 제외했습니다.");
            if (travelTime < running) notices.Add("조사 평균통행시간이 순행시간보다 짧습니다. 입력을 확인하세요.");
        }
        else
        {
            if (signals == 0)
                throw new InvalidDataException("신호 접근지체법은 신호교차로 또는 신호횡단보도가 하나 이상 필요합니다.");
            var signalSegments = input.Segments.Where(s => s.IsSignal).ToArray();
            var originalRows = betaComparison ? ArterialFiles.OriginalDelayRows(signalSegments, input.UnmatchedDelays) : null;
            if (originalRows is null && input.UnmatchedDelays.Count > 0)
                throw new InvalidDataException("소구간과 연결되지 않은 접근지체가 있습니다. 종점을 확인하고 해당 지체를 소구간에 입력하세요.");
            var signalDelays = originalRows is null
                ? signalSegments.Select(segment => segment.Delay).ToArray()
                : originalRows.Take(signals).Select(row => row.Delay).ToArray();
            if (signalDelays.Length != signals || signalDelays.Any(value =>
                value is not double seconds || !double.IsFinite(seconds) || seconds < 0 && !betaComparison))
                throw new InvalidDataException("모든 신호 종점의 평균접근지체를 입력하세요.");
            if (originalRows is not null)
                notices.Add("KHCS 파일의 접근지체행 순서대로 소구간에 지체를 적용했습니다.");
            if (originalRows?.Length > signals)
                notices.Add("신호 수를 초과한 접근지체행은 베타 기준에 따라 제외했습니다.");
            appliedSegmentDelays = new double?[input.Segments.Count];
            for (int segmentIndex = 0, signalIndex = 0; segmentIndex < input.Segments.Count; segmentIndex++)
                if (input.Segments[segmentIndex].IsSignal)
                    appliedSegmentDelays[segmentIndex] = signalDelays[signalIndex++];
            delay = betaComparison ? signalDelays.Sum(value => value!.Value) : AnalysisMath.CompensatedSum(signalDelays, value => value!.Value);
            travelTime = running + delay;
            if (betaComparison && signalDelays.Any(value => value < 0))
                notices.Add("베타 기준에 따라 음수 접근지체를 합계에 포함했습니다.");
            if (input.Segments.Any(s => s.CombineWithNextCrosswalk))
                notices.Add("묶은 횡단보도는 하류 횡단보도에 입력한 묶음 전체의 평균접근지체를 적용했습니다.");
        }

        // Equation 12-1 includes the boundary. Compare the same normalized speed used for display.
        var timeLimits = Enumerable.Range(0, 5)
            .Select(i => running + intersections * IntersectionDelay[i] + crosswalks * CrosswalkDelay[i]).ToArray();
        var thresholds = timeLimits.Select((seconds, i) => new ArterialThreshold(((char)('A' + i)).ToString(),
            3.6 * length / seconds))
            .Append(new ArterialThreshold("F", 0)).ToArray();
        var speed = travelTime > 0 ? 3.6 * length / travelTime : 0;
        // The beta compares the calculated speeds directly, including representation error at the boundary.
        var level = betaComparison
            ? Array.FindIndex(thresholds, threshold => speed >= threshold.MinimumSpeed)
            : Array.FindIndex(thresholds, 0, 5, threshold => ResultNumber.Judgment(speed) >= ResultNumber.Judgment(threshold.MinimumSpeed));
        return new(length, running, delay, travelTime, speed,
            level < 0 ? "F" : thresholds[level].Los, thresholds, notices, surveySampleCount, appliedSegmentDelays);
    }
}

public static class ArterialExamples
{
    public static ArterialInput Load(int example)
    {
        if (example is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(example));
        const ArterialEnd intersection = ArterialEnd.Intersection, crosswalk = ArterialEnd.Crosswalk, change = ArterialEnd.SpeedChange;
        var segments = new List<ArterialSegment>
        {
            new("교차로 A", "교차로 B", 500, 50, intersection, example == 1 ? null : 44.5),
            new("교차로 B", "보호구역 시점", 200, 50, change),
            new("보호구역 시점", "횡단보도 1", 300, 30, crosswalk, example == 1 ? null : 7.2),
            new("횡단보도 1", "교차로 C", 450, 50, intersection, example == 1 ? null : 45.3),
        };
        if (example == 3) segments.Add(new("교차로 C", "교차로 E", 750, 60, intersection, 40));
        else
        {
            segments.Add(new("교차로 C", "교차로 D", 400, 50, intersection, example == 1 ? null : 85));
            segments.Add(new("교차로 D", "교차로 E", 350, 50, intersection, example == 1 ? null : 40));
        }
        double[] times = [398, 396, 379, 413, 403, 426, 394, 388, 375, 380];
        return new()
        {
            Name = $"제12장 예제 {example}", Segments = segments,
            Method = example == 1 ? ArterialMethod.TravelTimeSurvey : ArterialMethod.SignalDelay,
            Samples = example == 1 ? times.Select((time, i) => new ArterialSample($"차량 {i + 1}", time)).ToArray() : [],
        };
    }
}
