using System.Globalization;

namespace Khcm.Edition2026;

public enum PedestrianFacility { Walkway = 1, Stairway, WaitingArea }
public enum PedestrianMode { Operation = 1, Design }
public enum PedestrianObstacleSide { Left, Center, Right, Unspecified = 99 }
public sealed record PedestrianObstacle(string Name, PedestrianObstacleSide Side, double Width, int CatalogIndex = -1);

public static class PedestrianObstacleCatalog
{
    // Tables 13-6 and 13-7 in KHCS file index order.
    private static readonly (string Name, double Width)[] Standards =
    [
        ("가로수 보호대", 1.3), ("가로수", 1.3), ("볼라드", .2), ("연석", .2), ("소화전", 1),
        ("자전거 주차장", 1.8), ("PM 주차장", 1.8), ("신호등 및 기둥", .6), ("신호제어기 및 기둥", 1),
        ("표지판", .9), ("공중전화", .9), ("단속용 무인 장비", .8), ("변압기", 1.4),
        ("지상배전함", 1.4), ("분전반", 1.1), ("통신장비", 1.2), ("지하철 출입구", 3.9),
        ("가로등", 1), ("화분", 1.1), ("햇빛 가림막", .4), ("쓰레기통", .7), ("벤치", .7),
        ("실내 일반 벽", .15), ("실내 출입문이 있는 벽", .15), ("실내 난간", .1),
        ("실외 낮은 담장", .4), ("실외 일반 벽", .45), ("실외 쇼윈도가 있는 벽", .5),
    ];

    public static IReadOnlyList<PedestrianObstacle> Entries { get; } = Array.AsReadOnly(Standards
        .Select((item, index) => new PedestrianObstacle(item.Name, PedestrianObstacleSide.Unspecified, item.Width, index))
        .ToArray());
}

public sealed record PedestrianInput
{
    public string Name { get; init; } = "";
    public PedestrianFacility Facility { get; init; } = PedestrianFacility.Walkway;
    public PedestrianMode Mode { get; init; } = PedestrianMode.Operation;
    public bool Direct { get; init; }
    public double Width { get; init; }
    public double Obstruction { get; init; }
    public IReadOnlyList<PedestrianObstacle>? Obstacles { get; init; }
    public double People { get; init; }
    public int PeakMinutes { get; init; } = 15;
    public double WalkingSpeed { get; init; }
    public double AreaLength { get; init; }
    public string TargetLos { get; init; } = "C";
}

public sealed record PedestrianResult(string Los, double? EffectiveWidth = null, double? Flow = null,
    double? Density = null, double? SpacePerPerson = null, double? Area = null, double? RequiredWidth = null,
    double? RequiredArea = null, double? ServiceFlow = null, string? StandardDensity = null, string? StandardSpace = null,
    double? RecommendedArea = null, double? RoundedEffectiveWidth = null, double? ActualWidthBeforeRounding = null);

public static class PedestrianAnalysis
{
    private static readonly double[] Walkway = [15, 25, 35, 50, 75];
    private static readonly double[] Stairway = [15, 21, 30, 40, 50];
    private static readonly double[] Waiting = [1.2, .96, .72, .48, .24];
    public static IReadOnlyList<double> WaitingSpaceLimits { get; } = Array.AsReadOnly(Waiting);
    private static readonly string[] WalkwayDensity = ["≤0.25", "≤0.42", "≤0.60", "≤0.89", "≤1.48", ">1.48"];
    private static readonly string[] WalkwaySpace = ["≥4.0", "≥2.4", "≥1.7", "≥1.1", "≥0.7", "<0.7"];
    private const string Grades = "ABCDEF";
    private static double RoundUp(double value)
    {
        if (value == 0) return 0;
        if (value <= .1) return .1;
        var tenths = value * 10;
        if (tenths >= (1L << 53)) return value;
        // Ignore a single binary floating-point step at an exact tenth.
        return Math.Ceiling(Math.BitDecrement(tenths)) / 10;
    }
    private static bool Valid(double value) => double.IsFinite(value) && value >= 0;
    internal static bool ValidPeakMinutes(int minutes) => minutes is 5 or 10 or 15;

    private static bool TryDimension(double value, out decimal dimension) =>
        decimal.TryParse(value.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture,
            out dimension) && (double)dimension == value;

    private static double OperatingWidth(PedestrianInput input, double obstruction)
    {
        if (input.Facility == PedestrianFacility.Stairway && input.Direct) return input.Width;

        // Subtract survey dimensions in decimal so cancellation cannot move an exact flow boundary into the next grade.
        var fallback = input.Width - obstruction;
        if (!TryDimension(input.Width, out var effective)) return fallback;
        if (input.Facility != PedestrianFacility.Walkway || input.Obstacles is null)
            return TryDimension(obstruction, out var single) ? (double)(effective - single) : fallback;

        foreach (var obstacle in input.Obstacles)
        {
            if (!TryDimension(obstacle.Width, out var width)) return fallback;
            effective -= width;
            if (effective <= 0) break;
        }
        return (double)effective;
    }

    public static PedestrianResult Calculate(PedestrianInput input) => Calculate(input, RoundUp);

    public static PedestrianResult CalculateBetaOperation(PedestrianInput input)
    {
        if (input.Mode != PedestrianMode.Operation)
            throw new InvalidDataException("KHCS 베타 운영 비교는 운영분석에서 사용할 수 있습니다.");
        if (input.Facility == PedestrianFacility.WaitingArea)
        {
            if (!Valid(input.People) || input.People != Math.Truncate(input.People))
                throw new InvalidDataException("KHCS 베타 운영 비교에는 정수인 최대 대기자 수가 필요합니다.");
            return Calculate(input, RoundUp, betaOperation: true);
        }
        if (!ValidPeakMinutes(input.PeakMinutes)) throw new InvalidDataException("첨두 조사 시간은 5·10·15분 중 선택하세요.");
        var equivalent = input.People * (15d / input.PeakMinutes);
        if (!Valid(equivalent))
            throw new InvalidDataException("KHCS 베타 운영 비교에는 정수로 환산되는 15분 보행량이 필요합니다.");
        if (equivalent != Math.Truncate(equivalent))
            throw new InvalidDataException($"15분 환산 결과는 {equivalent:G}명입니다. KHCS 베타는 정수만 입력할 수 있습니다.");
        return Calculate(input with { People = equivalent, PeakMinutes = 15 }, RoundUp, betaOperation: true);
    }

    public static PedestrianResult CalculateBetaDesign(PedestrianInput input)
    {
        if (input.Mode != PedestrianMode.Design)
            throw new InvalidDataException("KHCS 베타 설계 비교는 계획·설계에서 사용할 수 있습니다.");
        // The beta applies a fixed tolerance to dimensions before rounding up to a tenth.
        return Calculate(input, value => Math.Ceiling(value * 10 - 1e-7) / 10, betaDesign: true);
    }

    private static PedestrianResult Calculate(PedestrianInput input, Func<double, double> roundDesignDimension,
        bool betaOperation = false, bool betaDesign = false)
    {
        if (!Enum.IsDefined(input.Facility) || !Enum.IsDefined(input.Mode) ||
            new[] { input.Width, input.Obstruction, input.People, input.WalkingSpeed, input.AreaLength }.Any(value => !Valid(value)))
            throw new InvalidDataException("보행시설 유형과 0 이상의 분석 입력값을 확인하세요.");
        var waiting = input.Facility == PedestrianFacility.WaitingArea;
        var walkway = input.Facility == PedestrianFacility.Walkway;
        var obstruction = input.Obstruction;
        if (walkway && input.Obstacles is { } obstacles)
        {
            if (obstacles.Any(item => item is null || !Valid(item.Width) || !Enum.IsDefined(item.Side)))
                throw new InvalidDataException("보행지장시설의 위치와 방해폭원을 확인하세요.");
            obstruction = obstacles.Sum(item => item.Width);
            if (!Valid(obstruction)) throw new InvalidDataException("총 방해폭원을 확인하세요.");
        }

        if (input.Mode == PedestrianMode.Operation)
        {
            if (waiting)
            {
                var area = input.Direct ? input.Width : input.Width * input.AreaLength;
                if (area <= 0 || input.People <= 0 || !double.IsFinite(area))
                    throw new InvalidDataException("대기공간 면적과 최대 대기자 수는 0보다 커야 합니다.");
                var space = area / input.People;
                var length = 1m;
                if (!betaOperation && TryDimension(input.Width, out var measuredWidth) && TryDimension(input.People, out var count) &&
                    (input.Direct || TryDimension(input.AreaLength, out length)))
                {
                    // Keep the measured area and occupied space in decimal until both results are available.
                    try
                    {
                        var preciseArea = measuredWidth * length;
                        var preciseSpace = preciseArea / count;
                        if (preciseSpace > 0)
                            (area, space) = ((double)preciseArea, (double)preciseSpace);
                    }
                    catch (OverflowException) { } // Extreme magnitudes still use the binary calculation above.
                }
                var grade = Array.FindIndex(Waiting, min => (betaOperation ? space : ResultNumber.Judgment(space)) >= min);
                return new(Grades[grade < 0 ? 5 : grade].ToString(), Density: input.People / area, SpacePerPerson: space, Area: area);
            }

            var effective = betaOperation && !(input.Facility == PedestrianFacility.Stairway && input.Direct)
                ? input.Width - obstruction : OperatingWidth(input, obstruction);
            if (effective <= 0) throw new InvalidDataException("유효폭이 0보다 커야 합니다.");
            if (!ValidPeakMinutes(input.PeakMinutes)) throw new InvalidDataException("첨두 조사 시간은 5·10·15분 중 선택하세요.");
            // Chapter 13 §3.2 permits 5- and 10-minute peaks for short bursts at walkways and stairs.
            var flow = betaOperation ? input.People / (input.PeakMinutes * effective)
                : (input.People / input.PeakMinutes) / effective;
            var gradeIndex = Array.FindIndex(walkway ? Walkway : Stairway, max => (betaOperation ? flow : ResultNumber.Judgment(flow)) <= max);
            if (gradeIndex < 0) gradeIndex = 5;
            double? density = walkway && input.WalkingSpeed > 0 ? flow / input.WalkingSpeed : null;
            var showStandard = walkway && density is null;
            return new(Grades[gradeIndex].ToString(), effective, flow, density,
                density is > 0 ? 1 / density : null, StandardDensity: showStandard ? WalkwayDensity[gradeIndex] : null,
                StandardSpace: showStandard ? WalkwaySpace[gradeIndex] : null);
        }

        var target = (input.TargetLos ?? "").Trim().ToUpperInvariant();
        var index = target.Length == 1 ? Grades.IndexOf(target[0]) : -1;
        if (index is < 0 or > 4)
            throw new InvalidDataException("목표 서비스수준 A~E를 선택하세요.");
        if (waiting)
        {
            if (input.People <= 0) throw new InvalidDataException("목표 대기자 수는 0보다 커야 합니다.");
            var area = input.People * Waiting[index];
            return new(target, SpacePerPerson: Waiting[index], RequiredArea: area, RecommendedArea: roundDesignDimension(area));
        }
        var perMinute = input.Direct ? input.People : input.People / 15;
        var service = (walkway ? Walkway : Stairway)[index];
        var width = perMinute / service;
        var roundedWidth = roundDesignDimension(width);
        var actualWidth = roundedWidth + obstruction;
        var requiredWidth = roundDesignDimension(actualWidth);
        if (!betaDesign && TryDesignActualWidth(input, roundedWidth, obstruction, out var combinedWidth))
        {
            actualWidth = (double)combinedWidth;
            requiredWidth = (double)(decimal.Ceiling(combinedWidth * 10) / 10);
        }
        return new(target, EffectiveWidth: width, RequiredWidth: requiredWidth, ServiceFlow: service,
            RoundedEffectiveWidth: roundedWidth, ActualWidthBeforeRounding: actualWidth);
    }

    private static bool TryDesignActualWidth(PedestrianInput input, double roundedWidth, double obstruction, out decimal actualWidth)
    {
        // Sum the measured widths before rounding to a tenth to avoid accumulating binary error.
        const decimal maximumWidth = decimal.MaxValue / 10;
        if (!TryDimension(roundedWidth, out actualWidth) || actualWidth > maximumWidth) return false;
        if (input.Facility != PedestrianFacility.Walkway || input.Obstacles is null)
        {
            if (!TryDimension(obstruction, out var measured) || measured > maximumWidth - actualWidth) return false;
            actualWidth += measured;
            return true;
        }
        foreach (var obstacle in input.Obstacles)
        {
            if (!TryDimension(obstacle.Width, out var measured) || measured > maximumWidth - actualWidth) return false;
            actualWidth += measured;
        }
        return true;
    }
}

public static class PedestrianFiles
{
    private const string OfficialHeader = "KHCS_PEDESTRIAN_V2";
    internal const string Facility = "pedestrian";
    public static bool IsPedestrian(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.ReadFacility(path) is Facility or PedestrianTable.Name;
        using var reader = File.OpenText(path);
        return reader.ReadLine()?.Trim() == OfficialHeader;
    }

    public static PedestrianInput Read(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.Read<PedestrianInput>(path, Facility, "보행자시설");
        using var reader = File.OpenText(path);
        if (reader.ReadLine()?.Trim() != OfficialHeader) throw new InvalidDataException("공식 2026 KHCS 보행자시설 파일인지 확인하세요.");
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var obstructions = new List<PedestrianObstacle>();
        static double Number(string entry) => string.IsNullOrWhiteSpace(entry) ? 0 :
            double.TryParse(entry, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n)
                ? n : throw new InvalidDataException($"보행자시설 파일의 숫자를 확인하세요. ({entry})");
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator <= 0) continue;
            var key = line[..separator];
            var value = line[(separator + 1)..];
            if (key == "OBS")
            {
                var parts = value.Split(',', 4);
                if (parts.Length < 3 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var catalogIndex) ||
                    !Enum.TryParse<PedestrianObstacleSide>(parts[1], out var side))
                    throw new InvalidDataException("보행지장시설의 위치와 방해폭원을 확인하세요.");
                if (!Enum.IsDefined(side)) side = PedestrianObstacleSide.Unspecified;
                var catalog = PedestrianObstacleCatalog.Entries;
                if (catalogIndex >= 0)
                {
                    // The beta looks up width by the catalogue number. Unrecognised numbers contribute zero.
                    var item = catalogIndex < catalog.Count ? catalog[catalogIndex] : new("", side, 0, catalogIndex);
                    obstructions.Add(item with { Side = side });
                }
                else obstructions.Add(new(parts.Length == 4 ? parts[3] : "", side, Number(parts[2])));
            }
            else if (!fields.TryAdd(key, value)) throw new InvalidDataException("보행자시설 파일의 중복 항목을 확인하세요.");
        }
        double Input(string key) => Number(fields.GetValueOrDefault($"IN.{key}", ""));
        var facility = (PedestrianFacility)Number(fields.GetValueOrDefault("Facility", "1"));
        var mode = (PedestrianMode)Number(fields.GetValueOrDefault("Mode", "1"));
        var direct = Number(fields.GetValueOrDefault("Variant", "0")) == 1;
        var waiting = facility == PedestrianFacility.WaitingArea;
        return new()
        {
            Name = fields.GetValueOrDefault("Analyst", ""), Facility = facility, Mode = mode, Direct = direct,
            Width = waiting ? Input(direct ? "AreaDirect" : "Wx") : Input(direct && facility == PedestrianFacility.Stairway ? "WeDirect" : "Wt"),
            Obstruction = facility == PedestrianFacility.Walkway ? obstructions.Sum(item => item.Width) : Input("Handrail"),
            Obstacles = facility == PedestrianFacility.Walkway ? obstructions : null,
            People = waiting ? Input("N") : mode == PedestrianMode.Operation ? Input("V15") : Input(direct ? "VDirect" : "V15est"),
            WalkingSpeed = Input("S"), AreaLength = Input("Wy"), TargetLos = fields.GetValueOrDefault("IN.TLOS", "C"),
        };
    }

    public static void Write(string path, PedestrianInput input) => FacilityProject.Write(path, Facility, input);

    private static IReadOnlyList<PedestrianObstacle> ExportObstacles(PedestrianInput input) =>
        input.Obstacles ?? (input.Obstruction == 0 ? [] : [new("실측", PedestrianObstacleSide.Unspecified, input.Obstruction)]);

    private static int ExchangeCatalogIndex(PedestrianObstacle obstacle) =>
        obstacle.CatalogIndex >= 0 && obstacle.CatalogIndex < PedestrianObstacleCatalog.Entries.Count &&
        obstacle.Width == PedestrianObstacleCatalog.Entries[obstacle.CatalogIndex].Width ? obstacle.CatalogIndex : -1;

    public static string? KhcsObstaclePrecisionNotice(PedestrianInput input)
    {
        if (input.Facility != PedestrianFacility.Walkway) return null;
        var original = ExportObstacles(input);
        var metadata = new List<string>();
        if (original.Any(obstacle => ExchangeCatalogIndex(obstacle) < 0 &&
            (obstacle.CatalogIndex >= 0 || obstacle.Name != "실측" || obstacle.Side != PedestrianObstacleSide.Unspecified)))
            metadata.Add("KHCS에서는 사용자 지정 지장시설을 이름·위치가 없는 실측값으로 엽니다.");
        if (original.Any(obstacle =>
        {
            var index = ExchangeCatalogIndex(obstacle);
            return index >= 0 && obstacle.Name != PedestrianObstacleCatalog.Entries[index].Name;
        }))
            metadata.Add("KHCS에서는 표준 지장시설의 명칭을 카탈로그 명칭으로 복원합니다.");
        var metadataNotice = metadata.Count == 0 ? null : string.Join(" ", metadata);
        var rounded = original.Select(item => item with { Width = RoundKhcsObstacleWidth(item.Width) }).ToArray();
        if (original.SequenceEqual(rounded)) return metadataNotice;

        var notice = (metadataNotice is null ? "" : metadataNotice + " ") + "KHCS에서 재저장하면 방해폭원을 0.01m 단위로 반올림합니다.";
        if (input.Mode == PedestrianMode.Design)
        {
            var beforeWidth = PedestrianAnalysis.CalculateBetaDesign(input).RequiredWidth;
            var afterWidth = PedestrianAnalysis.CalculateBetaDesign(input with { Obstacles = rounded }).RequiredWidth;
            return beforeWidth == afterWidth ? notice
                : notice + $" 베타 재열기 후 최소 실제폭이 {beforeWidth:0.0}m → {afterWidth:0.0}m로 바뀝니다.";
        }
        var beforeWidthAtOpen = input.Width - original.Sum(item => item.Width);
        var afterWidthAtOpen = input.Width - rounded.Sum(item => item.Width);
        if (afterWidthAtOpen <= 0)
            return beforeWidthAtOpen <= 0 ? notice : notice + " 베타 재열기 후 유효폭이 0 이하가 됩니다.";
        if (beforeWidthAtOpen <= 0)
            return notice + " 베타 재열기 후 유효폭이 0보다 커집니다.";
        var before = PedestrianAnalysis.CalculateBetaOperation(input).Los;
        var after = PedestrianAnalysis.CalculateBetaOperation(input with { Obstacles = rounded }).Los;
        return before == after ? notice : notice + $" 베타 재열기 후 서비스수준이 {before} → {after}로 바뀝니다.";
    }

    private static double RoundKhcsObstacleWidth(double width)
    {
        // The beta's .NET Framework formatter rounds the 15-significant-digit value to two decimals.
        var text = width.ToString("G15", CultureInfo.InvariantCulture);
        return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? (double)decimal.Round(value, 2, MidpointRounding.AwayFromZero) : width;
    }

    public static void WriteOfficial(string path, PedestrianInput input)
    {
        if (!Enum.IsDefined(input.Facility) || !Enum.IsDefined(input.Mode))
            throw new InvalidDataException("보행시설 유형과 분석 모드를 확인하세요.");
        var fields = new List<KeyValuePair<string, string>>
        {
            new("Facility", ((int)input.Facility).ToString(CultureInfo.InvariantCulture)),
            new("Mode", ((int)input.Mode).ToString(CultureInfo.InvariantCulture)),
            new("Variant", input.Direct ? "1" : "0"), new("Analyst", input.Name),
        };
        void NumberField(string key, double value)
        {
            if (!double.IsFinite(value) || value < 0) throw new InvalidDataException($"{key} 값을 확인하세요.");
            fields.Add(new($"IN.{key}", FacilityProject.KhcsDecimal(value)));
        }
        void CountField(string key, double value, string description)
        {
            if (!double.IsFinite(value) || value < 0 || value != Math.Truncate(value))
                throw new InvalidDataException($"KHCS의 {description} 항목은 정수만 저장합니다. 원래 값을 보존하려면 .khca26으로 저장하세요.");
            fields.Add(new($"IN.{key}", value == 0 ? "0" : value.ToString("F0", CultureInfo.InvariantCulture)));
        }
        if (input.Mode == PedestrianMode.Design)
        {
            if (input.Facility == PedestrianFacility.WaitingArea) CountField("N", input.People, "목표 대기자 수");
            else if (input.Direct)
            {
                if (!double.IsFinite(input.People) || input.People < 0)
                    throw new InvalidDataException("분당 목표 보행량을 확인하세요.");
                fields.Add(new("IN.VDirect", FacilityProject.KhcsDecimal(input.People)));
            }
            else CountField("V15est", input.People, "첨두 15분 추정 보행량");
            fields.Add(new("IN.TLOS", input.TargetLos));
            if (input.Facility == PedestrianFacility.Stairway) NumberField("Handrail", input.Obstruction);
        }
        else if (input.Facility == PedestrianFacility.WaitingArea)
        {
            NumberField(input.Direct ? "AreaDirect" : "Wx", input.Width);
            if (!input.Direct) NumberField("Wy", input.AreaLength);
            CountField("N", input.People, "최대 대기자 수");
        }
        else
        {
            if (!PedestrianAnalysis.ValidPeakMinutes(input.PeakMinutes))
                throw new InvalidDataException("첨두 조사 시간은 5·10·15분 중 선택하세요.");
            var equivalentPeople = input.People * (15d / input.PeakMinutes);
            NumberField(input.Facility == PedestrianFacility.Stairway && input.Direct ? "WeDirect" : "Wt", input.Width);
            if (input.PeakMinutes != 15 && double.IsFinite(equivalentPeople) && equivalentPeople >= 0 &&
                equivalentPeople != Math.Truncate(equivalentPeople))
                throw new InvalidDataException($"15분 환산 결과는 {equivalentPeople:G}명입니다. KHCS는 정수만 저장합니다. 원래 관측값은 .khca26에 저장할 수 있습니다.");
            CountField("V15", equivalentPeople, "15분 보행량 또는 환산 인원");
            if (input.Facility == PedestrianFacility.Walkway) NumberField("S", input.WalkingSpeed);
            else if (!input.Direct) NumberField("Handrail", input.Obstruction);
        }
        if (input.Facility == PedestrianFacility.Walkway)
        {
            foreach (var item in ExportObstacles(input))
            {
                if (!double.IsFinite(item.Width) || item.Width < 0 || !Enum.IsDefined(item.Side))
                    throw new InvalidDataException("보행지장시설의 위치와 방해폭원을 확인하세요.");
                fields.Add(new("OBS", FormattableString.Invariant($"{ExchangeCatalogIndex(item)},{(int)item.Side},{FacilityProject.KhcsDecimal(item.Width)},{item.Name}")));
            }
        }
        FacilityProject.WriteOfficial(path, OfficialHeader, fields);
    }
}

public static class PedestrianExamples
{
    public static PedestrianInput Load(int example)
    {
        var input = example switch
        {
            1 => new PedestrianInput { Width = 4.3, Obstruction = .7, People = 1827 },
            2 => new PedestrianInput { Facility = PedestrianFacility.Stairway, Direct = true, Width = 3, People = 1011 },
            3 => new PedestrianInput { Facility = PedestrianFacility.WaitingArea, Width = 2, AreaLength = 4, People = 30 },
            4 => new PedestrianInput { Mode = PedestrianMode.Design, People = 3000 },
            5 => new PedestrianInput { Mode = PedestrianMode.Design, Facility = PedestrianFacility.Stairway, Obstruction = .2, People = 2580, TargetLos = "D" },
            6 => new PedestrianInput { Mode = PedestrianMode.Design, Facility = PedestrianFacility.WaitingArea, People = 60, TargetLos = "D" },
            _ => throw new ArgumentOutOfRangeException(nameof(example)),
        };
        return input with { Name = $"제13장 예제 {example}" };
    }
}
