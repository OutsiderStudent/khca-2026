using System.Globalization;

namespace Khcm.Edition2026;

public enum TransitBus { Standing, Seated, Circular }
public enum TransitDwell { FromStops, PeakAverage, Observed }
public enum TransitStandee { Automatic, Present, Absent }
public sealed record TransitStop(string Name, int Boarding, int Alighting, bool Included = true)
{
    public bool BoardingBlank { get; init; }
    public bool AlightingBlank { get; init; }
}
public sealed record TransitInput
{
    public string Name { get; init; } = "";
    public TransitBus Bus { get; init; }
    public bool Interrupted { get; init; } = true;
    public bool Metro { get; init; } = true;
    public int Seats { get; init; } = 31;
    public int Onboard { get; init; }
    public double Area { get; init; } = 26.37;
    public double? StandingArea { get; init; }
    public double DoorTime { get; init; } = 3;
    public double AlightRate { get; init; } = 1.5;
    public double Card { get; init; } = 70;
    public double ExactCash { get; init; } = 20;
    public double ChangeCash { get; init; } = 10;
    public double Headway { get; init; } = 6;
    public int RouteCount { get; init; } = 1;
    public string FirstBus { get; init; } = "";
    public string LastBus { get; init; } = "";
    public double OperatingHours { get; init; } = 18;
    public bool OperatingHoursBlank { get; init; }
    public TransitDwell DwellMode { get; init; }
    public TransitStandee Standees { get; init; }
    public int PeakBoarding { get; init; }
    public int PeakAlighting { get; init; }
    public double ObservedDwell { get; init; } = 30;
    public bool TableClearance { get; init; } = true;
    public bool BusBay { get; init; }
    public double Clearance { get; init; } = 16;
    public double GreenRatio { get; init; } = .5;
    public double QueuePercentage { get; init; } = 10;
    public int Berths { get; init; } = 1;
    public bool BerthsFromLength { get; init; }
    public double StopLength { get; init; }
    public double BerthLength { get; init; } = 12;
    public double PassengersPerBus { get; init; }
    public int TargetStop { get; init; }
    public IReadOnlyList<TransitStop> Stops { get; init; } = [];
}
public sealed record TransitLoad(int Persons, double? PersonsPerSeat, double? AreaPerPerson, string? Los);
public sealed record TransitStopResult(int Number, TransitStop Stop, TransitLoad Load, double BoardingRate, double Dwell);
public sealed record TransitDwellBreakdown(bool Standing, double BoardingRate, double BoardingTime, double AlightingTime);
public sealed record TransitResult(IReadOnlyList<TransitStopResult> Stops, int? TargetStop, TransitLoad Load,
    double? EffectiveHeadway, string? HeadwayLos, double? Hours, string? HoursLos,
    double Dwell, double Clearance, double Adjustment, int Berths, double Efficiency,
    double? BerthCapacity, double? StopCapacity, double? PersonCapacity, IReadOnlyList<string> Notices)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public TransitDwellBreakdown? DwellBreakdown { get; init; }

    public bool HoursFromClock { get; init; }
    public string? CombinedOperationLos { get; init; }
}

public static class TransitAnalysis
{
    private static readonly double[] QueuePercentages = [1, 2.5, 5, 7.5, 10, 15, 20, 25, 30, 50];
    private static readonly double[] QueueFactors = [.682, .718, .752, .776, .81, .84, .87, .89, .91, .95];
    private static readonly double[] BerthEfficiencies = [1, 1.75, 2.25, 2.55, 2.65];
    private static readonly double[] SeatLimits = [.5, .75, 1, 1.2, 1.37];
    private static readonly double[] StandingLimits = [1.7, .84, .65, .52, .43];
    private static readonly double[] CircularLimits = [1.34, .66, .52, .41, .33];
    private static readonly double[] MetroHeadway = [3, 6, 10, 15, 25];
    private static readonly double[] TownHeadway = [10, 20, 40, 60, 100];
    private static readonly double[] HoursLimits = [20, 18, 16, 14, 13];
    private const string Grades = "ABCDEF";

    public static IReadOnlyList<double> OccupancyLimits { get; } = Array.AsReadOnly(SeatLimits);
    public static IReadOnlyList<double> SpaceLimits(TransitBus bus) =>
        Array.AsReadOnly(bus == TransitBus.Circular ? CircularLimits : StandingLimits);

    public static (double Area, double StandingArea, int Seats, double DoorTime) StandardVehicle(TransitBus bus) => bus switch
    {
        TransitBus.Seated => (23.3, 3.77, 45, 3.2),
        TransitBus.Circular => (16.05, 3.48, 24, 3),
        _ => (26.37, 7.5, 31, 3),
    };

    public static TransitResult Calculate(TransitInput input) => Calculate(input, betaComparison: false);

    public static TransitResult CalculateBetaComparison(TransitInput input) => Calculate(input, betaComparison: true);

    private static TransitResult Calculate(TransitInput input, bool betaComparison)
    {
        if (input.Stops.Count > 60 || input.Seats < 0 || input.Onboard < 0 || input.RouteCount < 0 || input.Berths < 0 ||
            input.PeakBoarding < 0 || input.PeakAlighting < 0 || input.TargetStop < 0 ||
            input.Stops.Any(s => s.Boarding < 0 || s.Alighting < 0) || !Enum.IsDefined(input.Bus) ||
            !Enum.IsDefined(input.DwellMode) || !Enum.IsDefined(input.Standees) ||
            new[] { input.Area, input.DoorTime, input.AlightRate, input.Card, input.ExactCash, input.ChangeCash, input.Headway,
                input.OperatingHours, input.ObservedDwell, input.Clearance, input.GreenRatio, input.QueuePercentage,
                input.StopLength, input.BerthLength, input.PassengersPerBus }.Any(n => !double.IsFinite(n) || n < 0) ||
            input.StandingArea is double standingArea && (!double.IsFinite(standingArea) || standingArea < 0) ||
            input.GreenRatio > 1 || input.QueuePercentage > 100)
            throw new InvalidDataException("대중교통 분석 입력의 범위를 확인하세요.");

        var notices = new List<string>();
        var fareTotal = input.Card + input.ExactCash + input.ChangeCash;
        if (Math.Abs(fareTotal - 100) > .05)
            notices.Add(fareTotal == 0 ? "요금 비율이 모두 0이므로 교통카드 100%를 적용했습니다." : "요금 비율은 입력 합계로 정규화했습니다.");
        // Chapter 15 Appendix A applies the standing surcharge to all three fare types.
        double BoardRate(bool standing) => (fareTotal == 0 ? 3.2 :
            (3.2 * input.Card + 3 * input.ExactCash + 5 * input.ChangeCash) / fareTotal) + (standing ? 1 : 0);
        double Dwell(int boarding, int alighting, double boardingRate) =>
            input.DoorTime + Math.Max(boarding * boardingRate, alighting * input.AlightRate);

        TransitLoad Load(int people)
        {
            if (betaComparison && input.Seats == 0) return new(people, null, null, null);
            double? perSeat = people > 0 && input.Seats > 0 ? (double)people / input.Seats : null;
            double? area = people > 0 && (input.Area > 0 || betaComparison) ? input.Area / people : null;
            var los = input.Bus == TransitBus.Seated ? Grade(perSeat, SeatLimits, true, betaComparison) :
                input.Seats > 0 ? Grade(area, input.Bus == TransitBus.Circular ? CircularLimits : StandingLimits, false, betaComparison) : null;
            return new(people, perSeat, area, los);
        }

        var onboard = 0;
        var stops = new List<TransitStopResult>();
        for (var i = 0; i < input.Stops.Count; i++)
        {
            var stop = input.Stops[i];
            if (!stop.Included) continue;
            var boarding = stop.BoardingBlank ? 0 : stop.Boarding;
            var alighting = stop.AlightingBlank ? 0 : stop.Alighting;
            if (alighting > (long)onboard + boarding)
                notices.Add($"{i + 1}번 정류장의 하차 인원이 탑승 가능 인원을 초과합니다.");
            var departure = Math.Max(0, (long)onboard + boarding - alighting);
            if (departure > int.MaxValue) throw new InvalidDataException("정류장의 탑승 인원 합계를 확인하세요.");
            onboard = (int)departure;
            var rate = BoardRate((input.Seats > 0 || betaComparison) && onboard > input.Seats);
            stops.Add(new(i + 1, stop with { Boarding = boarding, Alighting = alighting }, Load(onboard), rate, Dwell(boarding, alighting, rate)));
        }
        if (onboard > 0) notices.Add($"마지막 정류장 출발 후 {onboard}명이 남습니다.");
        var target = stops.FirstOrDefault(stop => stop.Number == input.TargetStop) ?? stops.MaxBy(stop => stop.Load.Persons);
        if (input.TargetStop > 0 && target?.Number != input.TargetStop)
            notices.Add(target is null ? $"대상으로 지정한 {input.TargetStop}번 정류장을 분석할 자료가 없어 직접 입력한 차내 인원을 적용했습니다."
                : $"대상으로 지정한 {input.TargetStop}번 정류장을 분석할 자료가 없어 최대부하인 {target.Number}번 정류장을 적용했습니다.");
        var load = target?.Load ?? Load(input.Onboard);
        var peakStandee = input.Standees == TransitStandee.Present ||
            input.Standees == TransitStandee.Automatic && target is not null && target.Load.Persons > input.Seats;
        if (input.DwellMode == TransitDwell.PeakAverage && input.Standees == TransitStandee.Automatic &&
            target is null && input.Onboard > input.Seats)
            notices.Add("첨두 입석 자동 판정에 사용할 정류장 자료가 없습니다. 첨두시에 입석이 확인되면 ‘있음’을 선택하세요.");
        var peakRate = input.DwellMode == TransitDwell.PeakAverage ? BoardRate(peakStandee) : 0;
        var dwell = input.DwellMode switch
        {
            TransitDwell.FromStops when target is not null => target.Dwell,
            TransitDwell.PeakAverage => Dwell(input.PeakBoarding, input.PeakAlighting, peakRate),
            _ => input.ObservedDwell,
        };
        TransitDwellBreakdown? dwellBreakdown = input.DwellMode switch
        {
            TransitDwell.FromStops when target is not null => new((input.Seats > 0 || betaComparison) && load.Persons > input.Seats,
                target.BoardingRate, target.Stop.Boarding * target.BoardingRate, target.Stop.Alighting * input.AlightRate),
            TransitDwell.PeakAverage => new(peakStandee, peakRate, input.PeakBoarding * peakRate, input.PeakAlighting * input.AlightRate),
            _ => null,
        };
        if (input.DwellMode == TransitDwell.FromStops && target is null)
            notices.Add("정류장 자료가 없어 직접 입력한 정차시간을 적용했습니다.");

        var clearance = input.TableClearance
            ? 7 + (input.Bus == TransitBus.Seated ? input.BusBay ? 9 : 8 : input.BusBay ? 9.5 : 9)
            : input.Clearance;
        var berths = Math.Max(1, input.Berths);
        if (input.BerthsFromLength && input.StopLength > 0 && input.BerthLength > 0)
        {
            var ratioByLength = input.StopLength / input.BerthLength;
            // Count complete berths using the recorded decimal lengths, including exact multiples.
            var inferredBerths = !betaComparison && ratioByLength <= int.MaxValue + 1d &&
                DecimalLength(input.StopLength, out var stopLength) && DecimalLength(input.BerthLength, out var berthLength)
                ? (double)decimal.Floor(stopLength / berthLength)
                : Math.Floor(ratioByLength);
            if (inferredBerths > int.MaxValue) throw new InvalidDataException("정류장 및 정차면 길이를 확인하세요.");
            berths = Math.Max(1, (int)inferredBerths);
        }
        else if (input.BerthsFromLength)
            notices.Add($"정류장 또는 정차면 길이가 0이어서 직접 입력 항목을 기준으로 정차면 {berths}면을 적용했습니다.");
        else if (input.Berths == 0)
            notices.Add("정차면 수가 0이어서 용량 계산에 정차면 1면을 적용했습니다.");
        var efficiency = BerthEfficiencies[Math.Min(berths, 5) - 1];
        var adjustment = BerthAdjustment(input.QueuePercentage);
        var ratio = input.Interrupted ? input.GreenRatio : 1;
        var denominator = clearance + dwell * ratio;
        double? capacity = denominator > 0 ? 3600 * adjustment * ratio / denominator :
            ratio == 0 && (!betaComparison || dwell > 0) ? 0 : null;
        if (!capacity.HasValue) notices.Add("정차시간과 소거시간을 확인하세요.");
        else if (ratio == 0) notices.Add("유효녹색시간이 0이므로 정차면과 정류장 용량이 0입니다.");

        double? headway = input.Headway > 0 ? input.Headway / Math.Max(1, input.RouteCount) : null;
        if (headway.HasValue && input.RouteCount == 0)
            notices.Add("노선 수가 0이어서 유효 배차간격 계산에 노선 1개를 적용했습니다.");
        var headwayLos = Grade(headway, input.Metro ? MetroHeadway : TownHeadway, true, betaComparison);
        double? hours = null;
        var fromClock = false;
        if (!betaComparison || headway.HasValue)
        {
            if (Clock(input.FirstBus, betaComparison) is int first && Clock(input.LastBus, betaComparison) is int last)
            {
                var minutes = last >= first ? last - first : last - first + 1440;
                if (minutes >= 0 && (betaComparison || minutes <= 1440))
                {
                    hours = minutes / 60d;
                    fromClock = true;
                }
            }
            if (!fromClock)
            {
                if (!betaComparison && input.OperatingHours > 24)
                    notices.Add("직접 입력한 일 운행시간이 24시간을 초과해 편람 기준 일 운행시간 서비스수준을 산정하지 않았습니다.");
                else
                {
                    hours = input.OperatingHours;
                    if (!string.IsNullOrWhiteSpace(input.FirstBus) || !string.IsNullOrWhiteSpace(input.LastBus))
                        notices.Add("첫차·막차 시각을 확인할 수 없어 직접 입력한 운행시간을 사용했습니다.");
                }
            }
        }
        else
            notices.Add("KHCS 베타 비교 · 배차간격이 0이므로 운행간격과 일 운행시간을 평가하지 않았습니다.");

        var hoursLos = Grade(hours, HoursLimits, false, betaComparison);
        var stopCapacity = capacity * efficiency;
        var passengers = input.PassengersPerBus;
        if (betaComparison && passengers != Math.Truncate(passengers))
        {
            passengers = 0;
            notices.Add("KHCS 베타 비교 · 차량당 승객 수의 소수 입력을 적용하지 않았습니다.");
        }
        return new(stops, target?.Number, load, headway, headwayLos, hours, hoursLos, dwell, clearance, adjustment,
            berths, efficiency, capacity, stopCapacity, passengers > 0 || betaComparison ? stopCapacity * passengers : null, notices)
        {
            DwellBreakdown = dwellBreakdown,
            HoursFromClock = fromClock,
            CombinedOperationLos = betaComparison && headwayLos is not null && hoursLos is not null
                ? (string.CompareOrdinal(headwayLos, hoursLos) >= 0 ? headwayLos : hoursLos) : null,
        };
    }

    private static bool DecimalLength(double length, out decimal result) =>
        decimal.TryParse(length.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out result) &&
        result > 0;

    private static int? Clock(string text, bool betaComparison)
    {
        var parts = text.Replace('.', ':').Split(':');
        return (parts.Length == 2 || betaComparison && parts.Length > 2) &&
            int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var hour) &&
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var minute) &&
            hour is >= 0 and <= 47 && minute is >= 0 and <= 59 ? hour * 60 + minute : null;
    }

    private static string? Grade(double? measure, double[] limits, bool ascending, bool betaComparison)
    {
        if (measure is not double value) return null;
        if (!betaComparison) return Grades[ResultNumber.Band(value, limits,
            ascending ? ResultMeasure.LowerInclusive : ResultMeasure.HigherExclusive)].ToString();
        var index = Array.FindIndex(limits, limit => ascending ? value <= limit : value > limit);
        return Grades[index < 0 ? 5 : index].ToString();
    }

    private static double BerthAdjustment(double percentage)
    {
        var high = Array.FindIndex(QueuePercentages, limit => percentage <= limit);
        if (high == 0) return QueueFactors[0];
        if (high < 0) return QueueFactors[^1];
        var fraction = (percentage - QueuePercentages[high - 1]) / (QueuePercentages[high] - QueuePercentages[high - 1]);
        return QueueFactors[high - 1] + fraction * (QueueFactors[high] - QueueFactors[high - 1]);
    }
}

public static class TransitExamples
{
    public static TransitInput Load()
    {
        int[] boarding = [5, 6, 10, 7, 9, 7, 14, 10, 9, 16, 3, 0, 1, 0, 0];
        int[] alighting = [0, 0, 1, 5, 4, 3, 7, 1, 5, 4, 18, 15, 14, 9, 11];
        return new()
        {
            Name = "제15장 예제 1~6 · 도시부 15개 정류장 노선",
            Stops = boarding.Zip(alighting, (b, a) => new TransitStop("", b, a)).ToArray(),
            Headway = 20, RouteCount = 6, FirstBus = "05:40", LastBus = "23:30", DwellMode = TransitDwell.PeakAverage,
            PeakBoarding = 10, PeakAlighting = 5, Standees = TransitStandee.Present,
            GreenRatio = .55, QueuePercentage = 30, BerthsFromLength = true, StopLength = 50, PassengersPerBus = 55,
        };
    }
}
