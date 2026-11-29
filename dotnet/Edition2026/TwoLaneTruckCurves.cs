namespace Khcm.Edition2026;

public static partial class TwoLaneAnalysis
{
    // Approximate readings from KHCM 2026 Figure 7B-1 (p. 311), 60 km/h at the foot of the grade.
    // The values sample the published curves, so their interpolation is a graphical estimate.
    private static readonly double[] TruckDistances = [0, 50, 100, 150, 200, 250, 300, 350, 400, 500, 600, 800, 1000, 3000];
    private static readonly double[][] TruckSpeeds =
    [
        [60, 60, 60, 60, 60, 60, 60, 60, 60, 60, 60, 60, 60, 60], // 2% and 3%
        [60, 60, 60, 60, 59.5, 59.2, 59, 58.8, 58.7, 58.4, 58.2, 57.4, 57.4, 57.4], // 4%
        [60, 58, 57, 57, 56, 55.5, 54.8, 53.6, 52.7, 51.2, 49.9, 48.5, 48.3, 48.3], // 5%
        [60, 56, 55, 54, 52, 51, 48.5, 47.3, 46.4, 44.3, 43.2, 41.8, 41, 41], // 6%
        [60, 53.5, 51, 50, 47, 44.5, 41.4, 39.3, 37.7, 35.8, 34.9, 34.5, 34.5, 34.5], // 7%
        [60, 51, 48.5, 43, 39, 35, 32, 30.6, 30, 29, 29, 29, 29, 29], // 8%
        [60, 49, 40.5, 33, 28.3, 25.7, 24.9, 24.2, 24, 24, 24, 24, 24, 24], // 9%
    ];

    // Figure 7-8 (p. 303) starts at 80 km/h. Its example reads a shorter traversal by starting partway along a curve.
    private static readonly double[] HighEntryDistances = [0, 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000, 1100, 1200, 1400, 1600, 2000];
    private static readonly double[][] HighEntrySpeeds =
    [
        [80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80, 80], // 2%
        [80, 79.3, 78.5, 78, 77.3, 76.5, 75.8, 75.3, 74.4, 73.7, 73, 72.2, 71.6, 70, 70, 70], // 3%
        [80, 78, 76.5, 74.4, 72.7, 70.9, 68.9, 67.2, 65.1, 63.4, 61.7, 59.6, 58.2, 57.4, 57.4, 57.4], // 4%
        [80, 76.8, 73.9, 71.1, 67.9, 65.3, 62.5, 59.1, 56.5, 53.1, 50.5, 48.8, 48.3, 48.3, 48.3, 48.3], // 5%
        [80, 75.5, 71.1, 67.4, 62.7, 58.8, 54.1, 50.3, 45.7, 43.3, 42.1, 41.2, 41.2, 41.2, 41.2, 41.2], // 6%
        [80, 74, 65.6, 62.2, 57.2, 51.2, 46.2, 40, 36.8, 35.2, 34.7, 34.7, 34.7, 34.7, 34.7, 34.7], // 7%
        [80, 72, 62.5, 57.9, 50.2, 42.4, 36.5, 31.3, 29.7, 29, 29, 29, 29, 29, 29, 29], // 8%
        [80, 70, 60, 51.2, 41.6, 33.5, 28.3, 25.8, 24.6, 24.2, 24.2, 24.2, 24.2, 24.2, 24.2, 24.2], // 9%
    ];

    // Approximate distances read at each speed on the rest-start curves in Figure 7B-2 (p. 311).
    // Shorter rows end at the highest speed read reliably before their curves level off.
    private static readonly double[] RecoverySpeeds = [24, 30, 34, 40, 40.8, 45, 48, 50, 55, 57, 60];
    private static readonly double[][] RecoveryDistances =
    [
        [34, 43, 49, 57, 59, 65, 69, 72, 79, 82, 86], // -5%
        [38, 49, 55, 65, 67, 72, 77, 82, 89, 93, 98], // -4%
        [41, 53, 60, 70, 72, 78, 83, 88, 95, 99, 104], // -3%
        [44, 56, 65, 75, 77, 84, 90, 94, 102, 106, 112], // -2%
        [48, 60, 70, 81, 82, 90, 95, 100, 109, 114, 120], // -1%
        [51, 64, 74, 88, 89, 97, 104, 109, 118, 123, 130], //  0%
        [56, 71, 80, 94, 95, 105, 112, 117, 127, 133, 143], // +1%
        [62, 77, 86, 102, 104, 114, 121, 127, 141, 154, 172], // +2%
        [71, 90, 100, 118, 120, 133, 143, 152, 180, 198, 230], // +3%
        [85, 108, 120, 144, 149, 176, 200, 226, 346, 500], // +4%
        [102, 129, 145, 195, 204, 268, 463], // +5%
        [120, 151, 193, 400, 500], // +6%
    ];
    private static readonly double[] SteepRecoverySpeeds = [24, 27, 28, 28.6, 30, 32, 34];
    private static readonly double[] SevenPercentRecoveryDistances = [153, 180, 190, 198, 218, 263, 390];
    private static readonly double[] EightPercentRecoveryDistances = [213, 300, 355, 426];

    private static (double? EndSpeed, double? Start, double? End) EstimateTruckCurve(TwoLaneInput input, bool hasProfile)
    {
        var entry = Math.Min(80, input.DesignSpeed);
        if (entry <= 20 || input.Slope is < 2 or > 9)
        {
            if (hasProfile && entry > 20) return (null, null, null);
            throw new InvalidDataException("곡선 자동 추정은 진입속도 20km/h 초과~80km/h 및 경사도 2~9%에 적용합니다. 다른 조건은 판독값을 입력하세요.");
        }

        var (lengths, row) = DecelerationCurve(input.Slope, entry <= 60);
        var entryDistance = entry < row[0] && entry > row[^1] ? FallingSpeedDistance(row, lengths, entry) : 0;
        if (input.Length + entryDistance > lengths[^1])
        {
            if (hasProfile) return (null, null, null);
            throw new InvalidDataException("경사 길이와 진입속도의 곡선상 시작 위치 합계가 그림의 거리 범위를 벗어납니다. 직접 판독값을 입력하세요.");
        }

        // Below the equilibrium speed the deceleration curve cannot supply a crest speed or a threshold crossing.
        if (entry < row[^1]) return (null, null, null);
        if (entry == row[^1]) return (entry, null, null);
        var crestSpeed = InterpolateCurve(lengths, row, input.Length + entryDistance);
        var minimum = entry - 20;
        if (crestSpeed >= minimum) return (crestSpeed, null, null);

        var start = FallingSpeedDistance(row, lengths, minimum) - entryDistance;
        return (crestSpeed, start, input.Length + DownstreamRecovery(input.TruckDownstreamGrade, crestSpeed, minimum));
    }

    private static (double[] Distances, double[] Speeds) DecelerationCurve(double slope, bool onAppendixCurve)
    {
        var lengths = onAppendixCurve ? TruckDistances : HighEntryDistances;
        var curves = onAppendixCurve ? TruckSpeeds : HighEntrySpeeds;
        var firstGrade = onAppendixCurve ? 3 : 2;
        var grade = (int)Math.Floor(slope);
        var lowerIndex = Math.Max(0, grade - firstGrade);
        var row = curves[lowerIndex];
        if (slope > grade)
        {
            var upper = curves[Math.Max(0, grade + 1 - firstGrade)];
            row = row.Select((speed, i) => speed + (upper[i] - speed) * (slope - grade)).ToArray();
        }
        return (lengths, row);
    }

    private static double? DownstreamRecovery(double slope, double crestSpeed, double minimum)
    {
        if (slope is < -5 or > 9) return null;
        var downstreamGrade = (int)Math.Floor(slope);
        var recovery = ReadRecoveryDistance(downstreamGrade, crestSpeed, minimum);
        if (slope > downstreamGrade && recovery is double from)
        {
            var to = ReadRecoveryDistance(downstreamGrade + 1, crestSpeed, minimum);
            recovery = to.HasValue ? from + (to.Value - from) * (slope - downstreamGrade) : null;
        }
        return recovery;
    }

    private static double? ReadRecoveryDistance(int grade, double from, double target)
    {
        // The 9% curve levels off around the lowest crest speed in the deceleration figures (24 km/h).
        if (grade == 9) return null;
        var (speedSamples, distances) = RecoveryCurve(grade);
        var speeds = speedSamples.AsSpan(0, distances.Length);
        return target <= speeds[^1] ? InterpolateCurve(speeds, distances, target) - InterpolateCurve(speeds, distances, from) : null;
    }

    private static (double[] Speeds, double[] Distances) RecoveryCurve(int grade) => grade switch
        {
            7 => (SteepRecoverySpeeds, SevenPercentRecoveryDistances),
            8 => (SteepRecoverySpeeds, EightPercentRecoveryDistances),
            _ => (RecoverySpeeds, RecoveryDistances[grade + 5]),
        };

    private static (double? CrestSpeed, double? Start, double? End, bool Multiple, int? LimitSegment, TwoLaneTruckSpeedPoint[] SegmentEnds) EstimateCompositeTruckCurve(
        TwoLaneInput input, IReadOnlyList<TwoLaneGradeSegment> segments)
    {
        var entry = Math.Min(80, input.DesignSpeed);
        if (entry <= 20)
            throw new InvalidDataException("곡선 자동 추정은 진입속도 20km/h 초과~80km/h에 적용합니다.");
        var minimum = entry - 20;
        var currentSpeed = entry;
        var position = 0d;
        var points = new List<TwoLaneTruckSpeedPoint>();
        var segmentEnds = new List<TwoLaneTruckSpeedPoint>();
        for (var i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            var length = (double)segment.LengthM;
            var slope = (double)segment.SlopePercent;
            var (speed, crossing) = TraverseTruckCurve(slope, length, currentSpeed, entry, minimum);
            if (speed is null) return (null, null, null, false, i + 1, segmentEnds.ToArray());
            if (crossing is > 0 && crossing < length) points.Add(new(position + crossing.Value, minimum));
            position += length;
            currentSpeed = speed.Value;
            var end = new TwoLaneTruckSpeedPoint(position, currentSpeed);
            points.Add(end);
            segmentEnds.Add(end);
        }
        if (currentSpeed < minimum &&
            DownstreamRecovery(input.TruckDownstreamGrade, currentSpeed, minimum) is double recovery && recovery > 0)
            points.Add(new(position + recovery, minimum));
        var profile = EvaluateTruckProfile(points, position, entry);
        return (profile.CrestSpeed, profile.Start, profile.End, profile.MultipleIntervals, null, segmentEnds.ToArray());
    }

    private static (double? Speed, double? Crossing) TraverseTruckCurve(double slope, double length, double speed, double entry, double minimum)
    {
        if (slope > 9) return (null, null);
        if (slope >= 2)
        {
            var (distances, speeds) = DecelerationCurve(slope, entry <= 60);
            if (length > distances[^1]) return (null, null);
            if (speed == speeds[^1]) return (speed, null);
            if (speed > speeds[^1])
            {
                var origin = speed == speeds[0] ? 0 : FallingSpeedDistance(speeds, distances, speed);
                var end = origin + length;
                if (end > distances[^1]) return (null, null);
                var endSpeed = InterpolateCurve(distances, speeds, end);
                var crossing = speed >= minimum && endSpeed < minimum
                    ? FallingSpeedDistance(speeds, distances, minimum) - origin : (double?)null;
                return (endSpeed, crossing);
            }
        }

        if (speed == entry && slope < 2) return (speed, null);
        return TraverseRecoveryCurve(slope, length, speed, entry, minimum);
    }

    private static (double? Speed, double? Crossing) TraverseRecoveryCurve(double slope, double length, double speed, double entry, double minimum)
    {
        var grade = (int)Math.Floor(slope);
        var upperGrade = (int)Math.Ceiling(slope);
        if (upperGrade == 9) return (null, null);
        var (lowerSpeeds, lowerDistances) = RecoveryCurve(grade);
        var (upperSpeeds, upperDistances) = RecoveryCurve(upperGrade);
        var last = Math.Min(lowerSpeeds[lowerDistances.Length - 1], upperSpeeds[upperDistances.Length - 1]);
        var first = Math.Max(lowerSpeeds[0], upperSpeeds[0]);
        if (speed < first || speed > last) return (null, null);
        var upperSpeed = Math.Min(entry, last);
        var speedSamples = lowerSpeeds.Concat(upperSpeeds).Where(value => value > speed && value < upperSpeed)
            .Append(speed).Append(upperSpeed).Distinct().Order().ToArray();
        double CurveDistance(double value)
        {
            var lower = InterpolateCurve(lowerSpeeds.AsSpan(0, lowerDistances.Length), lowerDistances, value);
            var upper = InterpolateCurve(upperSpeeds.AsSpan(0, upperDistances.Length), upperDistances, value);
            return lower + (upper - lower) * (slope - grade);
        }
        var distances = speedSamples.Select(CurveDistance).ToArray();
        var end = distances[0] + length;
        if (end > distances[^1] && upperSpeed < entry) return (null, null);
        var endSpeed = InterpolateCurve(distances, speedSamples, end);
        var crossing = speed < minimum && endSpeed >= minimum ? CurveDistance(minimum) - distances[0] : (double?)null;
        return (endSpeed, crossing);
    }

    private static double FallingSpeedDistance(double[] speeds, double[] distances, double value)
    {
        var right = Array.FindIndex(speeds, speed => speed < value);
        return InterpolateBetween(speeds[right - 1], distances[right - 1], speeds[right], distances[right], value);
    }

    private static double InterpolateCurve(ReadOnlySpan<double> x, double[] y, double value)
    {
        if (value <= x[0]) return y[0];
        for (var i = 1; i < x.Length; i++)
            if (value <= x[i]) return InterpolateBetween(x[i - 1], y[i - 1], x[i], y[i], value);
        return y[^1];
    }

    private static double InterpolateBetween(double x0, double y0, double x1, double y1, double x) =>
        y0 + (y1 - y0) * (x - x0) / (x1 - x0);

    private static (double? CrestSpeed, double? Start, double? End, bool MultipleIntervals) EvaluateTruckProfile(
        IReadOnlyList<TwoLaneTruckSpeedPoint> points, double crestDistance, double entry)
    {
        if (entry <= 20)
            throw new InvalidDataException("거리별 속도로 검토하려면 진입속도가 20km/h를 초과해야 합니다.");
        double? crestSpeed = null;
        double? start = null;
        double? end = null;
        var multiple = false;
        var previous = new TwoLaneTruckSpeedPoint(0, entry);
        var minimum = entry - 20;
        foreach (var point in points)
        {
            if (point is null || !double.IsFinite(point.Distance) || point.Distance <= previous.Distance || point.Distance > 100000 ||
                !double.IsFinite(point.Speed) || point.Speed is < 0 or > 150)
                throw new InvalidDataException("거리별 속도 자료는 거리 0m 초과에서 오름차순으로 입력하고, 속도는 0~150km/h로 입력하세요.");
            if (crestSpeed is null && point.Distance >= crestDistance)
                crestSpeed = InterpolateBetween(previous.Distance, previous.Speed, point.Distance, point.Speed, crestDistance);
            if (previous.Speed >= minimum && point.Speed < minimum)
            {
                var crossing = InterpolateBetween(previous.Speed, previous.Distance, point.Speed, point.Distance, minimum);
                if (start.HasValue) multiple = true;
                else if (crossing <= crestDistance) start = crossing;
            }
            if (start.HasValue && end is null && previous.Speed < minimum && point.Speed >= minimum)
                end = InterpolateBetween(previous.Speed, previous.Distance, point.Speed, point.Distance, minimum);
            previous = point;
        }
        if (crestSpeed is null)
            throw new InvalidDataException("거리별 속도 자료에 경사 종점까지의 판독값을 입력하세요.");
        return (crestSpeed, start, multiple ? null : end, multiple);
    }
}
