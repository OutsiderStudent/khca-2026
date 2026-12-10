using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class HighwayFiles
{
    private const string Facility = "freeway-basic";
    private const string OfficialHeader = "2026KHCS-HIGHWAY|v1";
    private sealed record Project(int StandardEdition, int Version, string Facility, HighwayInput Input);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public const string ProjectExtension = ".khca26";
    public const string LegacyProjectExtension = ".khcm26";

    public static bool IsProjectPath(string path) =>
        Path.GetExtension(path).Equals(ProjectExtension, StringComparison.OrdinalIgnoreCase) ||
        IsLegacyProjectPath(path);

    public static bool IsLegacyProjectPath(string path) =>
        Path.GetExtension(path).Equals(LegacyProjectExtension, StringComparison.OrdinalIgnoreCase);

    public static bool IsHighway(string path)
    {
        if (IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("facility", out var facility) &&
                facility.ValueKind == JsonValueKind.String && facility.GetString() == Facility;
        }
        using var reader = OpenOfficial(path);
        return string.Equals(reader.ReadLine()?.Trim(), OfficialHeader, StringComparison.OrdinalIgnoreCase);
    }

    public static HighwayInput Read(string path)
    {
        HighwayInput input;
        if (IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 고속도로 기본구간 프로젝트인지 확인하세요.");
            input = project.Input;
        }
        else if (Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = OpenOfficial(path);
            input = ReadOfficial(reader);
        }
        else throw new InvalidDataException(".khcm26 또는 공식 .khcs 파일을 선택하세요.");
        input.Validate();
        return input;
    }

    public static void Write(string path, HighwayInput input)
    {
        if (!IsProjectPath(path)) throw new InvalidDataException(".khcm26 확장자로 저장하세요.");
        input.Validate();
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, new Project(2026, 1, Facility, input), Options);
            File.Move(temporary, destination, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public static void WriteOfficial(string path, HighwayInput input)
    {
        input.Validate();
        if (input.SpeedLimit is { } limit && limit != input.DesignSpeed)
            throw new InvalidDataException("KHCS 형식에는 별도 제한속도 항목이 없습니다. 현재 조건은 .khcm26으로 저장하세요.");
        if (input.Mode == HighwayMode.Planning && input.ExpansionLevel < HighwayServiceLevel.C)
            throw new InvalidDataException("KHCS 형식의 확장 기준은 C~E입니다. 현재 조건은 .khcm26으로 저장하세요.");
        if (input.Mode == HighwayMode.Planning && input.ForecastYears > 30)
            throw new InvalidDataException("KHCS 형식의 예측 기간은 최대 30년입니다. 현재 조건은 .khcm26으로 저장하세요.");
        if (input.Tunnel && input.TunnelLengthM <= 0)
            throw new InvalidDataException("터널 길이를 입력하세요.");
        static string N(decimal number) => number.ToString(CultureInfo.InvariantCulture);
        static string Choice(decimal value, decimal first, decimal step, string label)
        {
            var index = (first - value) / step;
            if (index is < 0 or > 3 || index != decimal.Truncate(index))
                throw new InvalidDataException($"KHCS에서 선택할 수 있는 {label} 값으로 변경하거나 .khcm26으로 저장하세요.");
            return N(index);
        }
        var work = input.UsesWorkZone;
        var rain = input.Weather <= HighwayWeather.RainHeavy ? (int)input.Weather : 0;
        var snow = input.Weather > HighwayWeather.RainHeavy ? (int)input.Weather - 3 : 0;
        var special = work || input.Night || rain > 0 || snow > 0;
        var fields = new Dictionary<string, string>
        {
            ["SectionName"] = input.Name, ["RouteName"] = input.RouteName, ["RouteNo"] = input.RouteNumber,
            ["Direction"] = input.Direction, ["StartKm"] = input.StartKm, ["EndKm"] = input.EndKm,
            ["Mode"] = N((int)input.Mode), ["DesignSpeed"] = N((input.DesignSpeed - 80) / 20), ["LaneCount"] = N(input.Lanes),
            ["LaneWidth"] = Choice(input.LaneWidth, 3.5m, .25m, "차로폭"),
            ["ClearMedian"] = Choice(input.MedianClearance, 1.5m, .5m, "중앙분리대측 여유폭"),
            ["ClearShoulder"] = Choice(input.ShoulderClearance, 1.5m, .5m, "길어깨측 여유폭"),
            ["Obstacle"] = input.Obstacle == HighwayObstacle.Both ? "1" : "0",
            ["ObstacleSide"] = input.Obstacle == HighwayObstacle.Median ? "1" : "0",
            ["Terrain"] = input.IsKhcsSlope ? "1" : "0", ["Grade"] = N(input.GradePercent), ["GradeLength"] = N(input.GradeLengthM),
            ["Facility"] = input.Tunnel ? "1" : input.Bridge ? "2" : "0",
            ["TunnelLength"] = N(input.TunnelLengthM < 1000 ? 0 : input.TunnelLengthM < 2000 ? 1 : 2),
            ["Volume"] = N(input.Volume), ["PHF"] = N(input.Phf), ["RatioLight"] = N(input.LightPercent),
            ["RatioMiddle"] = N(input.MiddlePercent), ["RatioHeavy"] = N(input.HeavyPercent),
            ["AADT"] = N(input.Mode == HighwayMode.Design && input.DesignDemand == HighwayDesignDemand.Aadt ? input.Aadt : 0),
            ["FactorK"] = N(input.K), ["FactorD"] = N(input.D), ["TargetLOS"] = N((int)input.TargetLevel),
            ["Growth"] = N(input.AnnualGrowthPercent), ["PlanYears"] = N(input.ForecastYears),
            ["ExpansionLOS"] = N(Math.Max(0, (int)input.ExpansionLevel - 2)), ["WorkZone"] = special ? "1" : "0",
            ["WZOpen"] = N(work ? input.OpenLanes - 1 : 3), ["WZLength"] = work ? N(input.WorkLengthKm) : "0",
            ["Rain"] = N(rain), ["Snow"] = N(snow), ["DayNight"] = input.Night ? "1" : "0",
        };
        FacilityProject.WriteOfficial(path, OfficialHeader, fields);
    }

    private static StreamReader OpenOfficial(string path) => new(path, new UTF8Encoding(false, true), true);

    private static HighwayInput ReadOfficial(TextReader reader)
    {
        if (!string.Equals(reader.ReadLine()?.Trim(), OfficialHeader, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("공식 2026KHCS 고속도로 기본구간 v1 파일인지 확인하세요.");

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && !values.TryAdd(line[..separator].Trim(), line[(separator + 1)..].Trim()))
                throw new InvalidDataException("공식 파일에 중복 항목이 있습니다.");
        }
        string Entry(string key) => values.GetValueOrDefault(key, "");
        int Index(string key, int minimum, int maximum, int? fallback = null)
        {
            var entry = Entry(key);
            if (entry.Length == 0 && fallback is { } value) return value;
            if (int.TryParse(entry, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) &&
                number >= minimum && number <= maximum) return number;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }
        decimal Number(string key, decimal fallback = 0)
        {
            var entry = Entry(key);
            if (entry.Length == 0) return fallback;
            if (decimal.TryParse(entry, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)) return number;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }
        var mode = (HighwayMode)Index("Mode", 0, 2);
        var facility = Index("Facility", 0, 2);

        var lanes = Index("LaneCount", 2, 5);
        var special = Index("WorkZone", 0, 1, 0) == 1;
        var open = special ? Index("WZOpen", -1, 3, 3) + 1 : 0;
        var work = mode != HighwayMode.Design && open > 0 && open < lanes && open <= 3;
        var snow = special ? Index("Snow", 0, 3, 0) : 0;
        var isTunnel = facility == 1;
        var terrain = Index("Terrain", 0, 1);
        var grade = Number("Grade");
        var gradeLength = Number("GradeLength");
        decimal[] tunnelRepresentatives = [500, 1500, 2000];
        var aadt = mode == HighwayMode.Design ? Number("AADT") : 0;
        var k = Number("FactorK", .14m);
        var d = Number("FactorD", .65m);
        return new HighwayInput
        {
            Mode = mode, ForecastYears = Index("PlanYears", 0, 100, 3), AnnualGrowthPercent = Number("Growth"),
            ExpansionLevel = (HighwayServiceLevel)(2 + Index("ExpansionLOS", 0, 2, 1)),
            TargetLevel = (HighwayServiceLevel)Index("TargetLOS", 0, 4, 2),
            DesignDemand = aadt > 0 ? HighwayDesignDemand.Aadt : HighwayDesignDemand.Ddhv,
            Aadt = aadt, K = k == 0 ? .14m : k, D = d == 0 ? .65m : d,
            Name = Entry("SectionName"), RouteName = Entry("RouteName"), RouteNumber = Entry("RouteNo"),
            Direction = Entry("Direction"), StartKm = Entry("StartKm"), EndKm = Entry("EndKm"),
            DesignSpeed = 80 + 20 * Index("DesignSpeed", 0, 2), Lanes = lanes,
            LaneWidth = 3.5m - .25m * Index("LaneWidth", 0, 3),
            MedianClearance = 1.5m - .5m * Index("ClearMedian", 0, 3),
            ShoulderClearance = 1.5m - .5m * Index("ClearShoulder", 0, 3),
            Obstacle = Index("Obstacle", 0, 1) == 1 ? HighwayObstacle.Both : (HighwayObstacle)Index("ObstacleSide", 0, 1, 0),
            GradePercent = grade, GradeLengthM = gradeLength,
            KhcsSlopingTerrain = (terrain == 1) == (grade >= 2) ? null : terrain == 1,
            Bridge = facility == 2, Tunnel = isTunnel, TunnelLengthM = isTunnel ? tunnelRepresentatives[Index("TunnelLength", 0, 2)] : 0,
            Volume = Number("Volume"), Phf = Number("PHF", .95m),
            LightPercent = Number("RatioLight"), MiddlePercent = Number("RatioMiddle"), HeavyPercent = Number("RatioHeavy"),
            WorkZone = work, OpenLanes = work ? open : 1, WorkLengthKm = work ? Number("WZLength") : 0,
            Weather = snow > 0 ? (HighwayWeather)(snow + 3) : (HighwayWeather)(special ? Index("Rain", 0, 3, 0) : 0),
            Night = special && Index("DayNight", 0, 1, 0) == 1,
        };
    }
}
