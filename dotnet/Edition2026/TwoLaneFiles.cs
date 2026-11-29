using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class TwoLaneFiles
{
    private const string Facility = "two-lane-road";
    private const string OfficialHeader = "2026KHCS-TWOLANE|v1";
    private sealed record Project(int StandardEdition, int Version, string Facility, TwoLaneInput Input);
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static bool IsTwoLane(string path)
    {
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            using var json = JsonDocument.Parse(stream);
            return json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("facility", out var facility) &&
                facility.ValueKind == JsonValueKind.String && facility.GetString() == Facility;
        }
        if (!Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase)) return false;
        using var reader = File.OpenText(path);
        return reader.ReadLine()?.Trim() == OfficialHeader;
    }

    public static TwoLaneInput Read(string path)
    {
        TwoLaneInput input;
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 2차로도로 프로젝트인지 확인하세요.");
            input = project.Input;
        }
        else if (Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = File.OpenText(path);
            if (reader.ReadLine()?.Trim() != OfficialHeader) throw new InvalidDataException("공식 2026KHCS 2차로도로 파일인지 확인하세요.");
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            while (reader.ReadLine() is { } line)
            {
                var split = line.IndexOf('=');
                if (split > 0) fields[line[..split].Trim()] = line[(split + 1)..];
            }
            string Field(string key) => fields.GetValueOrDefault(key, "");
            double Number(string key, double fallback = 0) => string.IsNullOrWhiteSpace(Field(key)) ? fallback :
                double.TryParse(Field(key), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var value)
                    ? value : throw new InvalidDataException($"공식 파일의 {key} 항목이 올바른 수가 아닙니다.");
            int Index(string key, int max, int fallback = 0)
            {
                var number = Number(key, fallback);
                if (number < 0 || number > max || number != Math.Truncate(number))
                    throw new InvalidDataException($"공식 파일의 {key} 선택값을 확인하세요.");
                return (int)number;
            }

            var grade = Index("Terrain", 1) == 1;
            input = new()
            {
                Name = Field("SectionName"), Route = Field("RouteName"), Direction = Field("Direction"),
                StartKm = Number("StartKm"), EndKm = Number("EndKm"), Mode = (TwoLaneMode)Index("Mode", 1),
                Grade = grade, DesignSpeed = Number("DesignSpeed", 60), Width = Index("LaneWidth", 3), Clearance = Index("SideClear", 3),
                Passing = Index("Passing", 5), Slope = Number("Grade", grade ? 0 : 4), Length = Number("GradeLength", grade ? 0 : 900),
                Volume = Number("Volume"), Phf = Number("PHF"), Small = Number("RatioLight"), Medium = Number("RatioMiddle"),
                Large = Number("RatioHeavy"), ReferenceSpeed = Number("Uphill", 45), Aadt = Number("AADT"),
                K = Number("FactorK", .13), D = Number("FactorD", .60), Target = Index("TargetLOS", 4, 3),
                ExpansionTarget = Index("ExpansionLOS", 4, 3), CurrentVolume = Number("CurVol"), GrowthPercent = Number("Growth"),
                ConstructionYears = Number("Constr"),
            };
        }
        else throw new InvalidDataException(".khcm26 또는 공식 .khcs 파일을 선택하세요.");
        input.Validate();
        return input;
    }

    public static void Write(string path, TwoLaneInput input)
    {
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException(".khcm26 확장자로 저장하세요.");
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

    public static void WriteKhcsClimbingOperation(string path, TwoLaneInput input)
    {
        var operation = input.ToKhcsClimbingOperation();
        WriteOfficial(path, operation.WithEquivalentGrade(operation.ValidateAndGetEquivalentGrade()));
    }

    public static void WriteKhcsEquivalentGrade(string path, TwoLaneInput input)
    {
        var equivalent = input.ValidateAndGetEquivalentGrade()
            ?? throw new InvalidDataException("복합 상향 경사를 입력한 프로젝트를 선택하세요.");
        WriteOfficial(path, input.WithEquivalentGrade(equivalent));
    }

    public static void WriteOfficial(string path, TwoLaneInput input)
    {
        input.Validate();
        if (input.Mode == TwoLaneMode.ClimbingLane)
            throw new InvalidDataException("오르막차로 개량시설 검토 결과와 입력은 .khcm26으로 저장하세요.");
        if (input.HasImprovementInputs())
            throw new InvalidDataException("턴아웃·짧은 4차로 구간 검토 입력을 보존하려면 .khcm26으로 저장하세요.");
        if (input.GradeSegments is { Count: > 0 })
            throw new InvalidDataException("복합 경사 구간은 .khcm26에 저장하고 KHCS에는 환산 조건을 내보내세요.");
        static string N(double value) => value.ToString("G", CultureInfo.InvariantCulture);
        FacilityProject.WriteOfficial(path, OfficialHeader, new Dictionary<string, string>
        {
            ["SectionName"] = input.Name, ["RouteName"] = input.Route, ["Direction"] = input.Direction,
            ["StartKm"] = N(input.StartKm), ["EndKm"] = N(input.EndKm), ["Mode"] = N((int)input.Mode),
            ["Terrain"] = input.Grade ? "1" : "0", ["DesignSpeed"] = N(input.DesignSpeed),
            ["LaneWidth"] = N(input.Width), ["SideClear"] = N(input.Clearance), ["Passing"] = N(input.Passing),
            ["Grade"] = N(input.Slope), ["GradeLength"] = N(input.Length),
            ["Volume"] = N(input.Volume), ["PHF"] = N(input.Phf), ["RatioLight"] = N(input.Small),
            ["RatioMiddle"] = N(input.Medium), ["RatioHeavy"] = N(input.Large), ["Uphill"] = N(input.ReferenceSpeed),
            ["AADT"] = N(input.Aadt), ["FactorK"] = N(input.K), ["FactorD"] = N(input.D),
            ["TargetLOS"] = N(input.Target), ["CurVol"] = N(input.CurrentVolume), ["Growth"] = N(input.GrowthPercent),
            ["Constr"] = N(input.ConstructionYears), ["ExpansionLOS"] = N(input.ExpansionTarget),
        });
    }
}
