namespace Khcm.Calculations;

public readonly record struct SegmentLevel(string Name, char Level);
public sealed record FacilityLevel(char Level, IReadOnlyList<string> Bottlenecks);
public readonly record struct TrafficPeriod(decimal Hours, decimal ArrivalRate, decimal Capacity);
public readonly record struct QueuePoint(decimal Hours, decimal Queue, decimal? ClearedAtHours);
public sealed record FacilityQueue(IReadOnlyList<QueuePoint> Points, decimal PeakVehicles, decimal PeakLengthKm);

/// <summary>System-level freeway assessment following the 2013 manual, chapter 5.</summary>
public static class FacilityAnalysis
{
    public static FacilityLevel AssessSegments(IReadOnlyList<SegmentLevel> segments)
    {
        if (segments.Count == 0 || segments.Any(segment =>
            string.IsNullOrWhiteSpace(segment.Name) || segment.Level is < 'A' or > 'F'))
        {
            throw new ArgumentException("소구간 이름과 A부터 F까지의 서비스수준을 입력하세요.", nameof(segments));
        }

        var worst = segments.Max(segment => segment.Level);
        var bottlenecks = segments.Where(segment => segment.Level == worst)
            .Select(segment => segment.Name).Distinct().ToArray();
        return new FacilityLevel(worst, bottlenecks);
    }

    public static FacilityQueue AssessQueue(
        IReadOnlyList<TrafficPeriod> periods, int queueLanes, decimal effectiveVehicleLengthM)
    {
        if (periods.Count == 0 || periods.Any(period =>
            period.Hours <= 0 || period.ArrivalRate < 0 || period.Capacity < 0) ||
            queueLanes <= 0 || effectiveVehicleLengthM <= 0)
        {
            throw new ArgumentException("시간·대기 차로·차량 길이와 교통량 입력을 확인하세요.");
        }

        var points = new List<QueuePoint>();
        decimal elapsed = 0, queue = 0, peak = 0;
        foreach (var period in periods)
        {
            var netRate = period.ArrivalRate - period.Capacity;
            var endingQueue = Math.Max(queue + netRate * period.Hours, 0);
            decimal? cleared = queue > 0 && endingQueue == 0 ? elapsed + queue / -netRate : null;
            elapsed += period.Hours;
            points.Add(new QueuePoint(elapsed, endingQueue, cleared));
            peak = Math.Max(peak, endingQueue);
            queue = endingQueue;
        }

        return new FacilityQueue(points, peak, peak * effectiveVehicleLengthM / queueLanes / 1000);
    }
}
