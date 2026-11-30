using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class ConnectorFiles
{
    private const string Facility = "freeway-connector";
    private const string OfficialHeader = "2026KHCS-CONNECTOR|v2";
    private sealed record Project(int StandardEdition, int Version, string Facility, ConnectorInput Input);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };


    public static bool IsConnector(string path)
    {
        if (HighwayFiles.IsProjectPath(path))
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

    public static ConnectorInput Read(string path)
    {
        ConnectorInput input;
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: >= 1 and <= 5, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 연결로 접속부 프로젝트인지 확인하세요.");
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

    public static void Write(string path, ConnectorInput input)
    {
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException(".khcm26 확장자로 저장하세요.");
        input.Validate();
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        var version = input.Major is not null ? 5 :
            input.ChangesMainlineLanes || input.PairedJunctionDistance != 0 ? 4 : input.Side == ConnectorSide.Left ? 3 :
            input.Main.Grade is not null || input.Ramp.Grade is not null || input.Adjacent.Grade is not null ? 2 : 1;
        try
        {
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, new Project(2026, version, Facility, input), Options);
            File.Move(temporary, destination, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    private static StreamReader OpenOfficial(string path) => new(path, new UTF8Encoding(false, true), true);

    public static void WriteOfficial(string path, ConnectorInput input)
    {
        input.Validate();
        if (input.Major is not null)
            throw new InvalidDataException("KHCS 연결로 접속부 파일에는 고속도로 간 접속부의 도로별 입력을 저장할 수 없습니다. .khcm26으로 저장하세요.");
        if (input.ChangesMainlineLanes || input.PairedJunctionDistance != 0)
            throw new InvalidDataException("KHCS 연결로 접속부 파일에는 차로 추가·축소와 연계 지점 거리를 저장할 수 없습니다. .khcm26으로 저장하세요.");
        if (input.Side == ConnectorSide.Left)
            throw new InvalidDataException("KHCS 연결로 접속부 파일에는 좌측 접속을 저장할 수 없습니다. .khcm26으로 저장하세요.");
        if (input.MainLanes == 5)
            throw new InvalidDataException("KHCS 연결로 접속부 파일은 편도 본선 2~4차로를 지원합니다. 5차로는 .khcm26으로 저장하세요.");
        if (input.UsesAadt || input.RampLanes == 2 && input.SecondLength != 0)
            throw new InvalidDataException("현재 AADT·K·D 또는 2차로 연결로 L2를 보존하려면 .khcm26으로 저장하세요.");
        if (input.Mode == HighwayMode.Design && input.Target is not (HighwayServiceLevel.C or HighwayServiceLevel.D))
            throw new InvalidDataException("KHCS 연결로 설계의 목표 서비스수준은 C 또는 D입니다.");
        var grade = input.GradeFor(input.Main);
        if (input.GradeFor(input.Ramp) != grade ||
            ((input.HasAdjacentRamp || input.Adjacent.Grade is not null) && input.GradeFor(input.Adjacent) != grade))
            throw new InvalidDataException("KHCS 연결로 접속부 파일은 공통 경사도와 길이만 저장합니다. 교통류별 경사는 .khcm26으로 저장하세요.");
        static string N(decimal n) => n.ToString(CultureInfo.InvariantCulture);
        static string Hv(ConnectorTraffic traffic) => string.Join(',', N(traffic.Light), N(traffic.Middle), N(traffic.Heavy));
        FacilityProject.WriteOfficial(path, OfficialHeader, new Dictionary<string, string>
        {
            ["SectionName"] = input.Name, ["RouteName"] = input.Route,
            ["Mode"] = N((int)input.Mode), ["Type"] = N((int)input.Type), ["Arrange"] = input.HasAdjacentRamp ? "1" : "0",
            ["MainLane"] = N(input.MainLanes - 2), ["RampLane"] = N(input.RampLanes - 1),
            ["MainSpeed"] = N(input.MainSpeed), ["RampSpeed"] = N(input.RampSpeed),
            ["Accel"] = N(input.Length), ["AdjDist"] = N(input.Distance), ["TargetLos"] = input.Target == HighwayServiceLevel.D ? "1" : "0",
            ["Terrain"] = input.IsKhcsSlope ? "1" : "0",
            ["Grade"] = N(grade.Percent), ["GradeLen"] = N(grade.Length), ["PHF"] = N(input.Phf),
            ["MainVol"] = N(input.Main.Volume), ["MainHv"] = Hv(input.Main),
            ["RampVol"] = N(input.Ramp.Volume), ["RampHv"] = Hv(input.Ramp),
            ["AdjVol"] = N(input.Adjacent.Volume), ["AdjHv"] = Hv(input.Adjacent),
        });
    }

    private static ConnectorInput ReadOfficial(TextReader reader)
    {
        if (!string.Equals(reader.ReadLine()?.Trim(), OfficialHeader, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("공식 2026KHCS 연결로 접속부 v2 파일인지 확인하세요.");
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && !values.TryAdd(line[..separator].Trim(), line[(separator + 1)..].Trim()))
                throw new InvalidDataException("공식 파일에 중복 항목이 있습니다.");
        }
        string Entry(string key) => values.GetValueOrDefault(key, "");
        decimal Number(string text, string key, decimal fallback = 0)
        {
            if (text.Length == 0) return fallback;
            if (decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out var number)) return number;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }
        int Index(string key, int max, int fallback = 0)
        {
            var text = Entry(key);
            if (text.Length == 0) return fallback;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) && index >= 0 && index <= max)
                return index;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }
        ConnectorTraffic Leg(string prefix)
        {
            var key = prefix + "Hv";
            var parts = Entry(key).Split(',');
            if (parts.Length == 1 && parts[0].Length == 0) parts = ["", "", ""];
            if (parts.Length != 3) throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
            return new(Number(Entry(prefix + "Vol"), prefix + "Vol"), Number(parts[1].Trim(), key),
                Number(parts[0].Trim(), key), Number(parts[2].Trim(), key));
        }

        var rampLanes = Index("RampLane", 1) + 1;
        var terrain = Index("Terrain", 1);
        var slope = Number(Entry("Grade"), "Grade");
        var slopeLength = Number(Entry("GradeLen"), "GradeLen");
        return new ConnectorInput
        {
            Name = Entry("SectionName"), Route = Entry("RouteName"), Mode = (HighwayMode)Index("Mode", 2),
            Type = (ConnectorType)Index("Type", 1), HasAdjacentRamp = Index("Arrange", 1) == 1,
            MainLanes = Index("MainLane", 2, 1) + 2, RampLanes = rampLanes, SecondLengthMissing = rampLanes == 2,
            MainSpeed = Number(Entry("MainSpeed"), "MainSpeed", 100), RampSpeed = Number(Entry("RampSpeed"), "RampSpeed", 60),
            Length = Number(Entry("Accel"), "Accel"), Distance = Number(Entry("AdjDist"), "AdjDist"),
            Target = (HighwayServiceLevel)(Index("TargetLos", 1) + 2), Phf = Number(Entry("PHF"), "PHF", .95m),
            Slope = slope, SlopeLength = slopeLength,
            KhcsSlopingTerrain = (terrain == 1) == (slope >= 2) ? null : terrain == 1,
            Main = Leg("Main"), Ramp = Leg("Ramp"), Adjacent = Leg("Adj"),
        };
    }
}
