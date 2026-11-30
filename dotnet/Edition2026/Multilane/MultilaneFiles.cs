using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class MultilaneFiles
{
    private const string Facility = "multilane-road";
    private const string OfficialHeader = "2026KHCS";
    private const string OfficialFacility = "다차로도로";
    private sealed record Project(int StandardEdition, int Version, string Facility, MultilaneInput Input);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };


    public static bool IsMultilane(string path)
    {
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("facility", out var facility) &&
                facility.ValueKind == JsonValueKind.String && facility.GetString() == Facility;
        }
        if (!Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase)) return false;
        using var reader = OpenOfficial(path);
        return CheckHeader(reader);
    }

    public static MultilaneInput Read(string path)
    {
        MultilaneInput input;
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 다차로도로 프로젝트인지 확인하세요.");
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

    public static void Write(string path, MultilaneInput input)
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

    private static StreamReader OpenOfficial(string path) => new(path, new UTF8Encoding(false, true), true);

    private static bool CheckHeader(TextReader reader) => reader.ReadLine()?.Trim() == OfficialHeader &&
        reader.ReadLine()?.Trim() == OfficialFacility;

    public static void WriteOfficial(string path, MultilaneInput input)
    {
        input.Validate();
        if (input.Mode == MultilaneMode.Design) MultilaneAnalysis.ValidateKhcsDesign(input);
        if (input.LimitSpeed != (input.DesignSpeed == 100 ? 90 : input.DesignSpeed) || input.SaturationFlow != 2200 ||
            input.Segments.Any(segment => segment.ObservedCarMaximum.HasValue || segment.Name.Contains('|') ||
                segment.TunnelLengthM > 0 || segment.WorkLengthKm > 0))
            throw new InvalidDataException("현재 제한속도·설계 수요·신호 또는 소구간 자료를 보존하려면 .khcm26으로 저장하세요.");

        var operation = input.Mode == MultilaneMode.Operation;
        var signalDensity = operation ? MultilaneAnalysis.KhcsOperationSignalDensity(input) : input.SignalDensity;
        var betaUsesRepresentative = operation && MultilaneAnalysis.KhcsUsesRepresentative(input, signalDensity);
        var segment = betaUsesRepresentative && input.Segments.Length == 1 ? input.Segments[0] : null;
        var representative = operation ? input.KhcsRepresentative : null;
        if (betaUsesRepresentative && segment is null && representative is null)
            throw new InvalidDataException("KHCS 교환에 사용할 대표 교통량과 편도 차로 수를 입력하세요.");
        var laneCount = representative?.Lanes ?? segment?.Lanes ?? input.PlanLanes;
        var oddLaneTotal = representative?.KhcsOddLaneTotal ?? segment?.KhcsOddLaneTotal ?? input.KhcsOddPlanLaneTotal;
        var volume = representative?.Volume ?? segment?.Volume ?? 0;
        static string N(decimal value) => value.ToString(CultureInfo.InvariantCulture);
        var fields = new List<string>
        {
            OfficialHeader, OfficialFacility, "Name=" + input.Name, "Mode=" + N((int)input.Mode),
            "DesignSpeed=" + N(input.DesignSpeed), "LaneWidthIdx=" + N((3.5m - input.LaneWidth) / .25m),
            "SideWidthIdx=" + N((1.5m - input.Shoulder) / .5m), "PHF=" + N(input.Phf), "Heavy=" + N(input.Heavy),
            "FullGrade=" + (input.GradeSeparated ? "1" : "0"), "LaneNoI=" + N(2 * laneCount + (oddLaneTotal ? 1 : 0)),
            "Volume=" + N(volume), "SignalDensity=" + N(signalDensity), "InOutDensity=" + N(input.AccessDensity),
            "DDHV=" + N(input.Ddhv), "TargetLOSIdx=" + N((int)input.Target), "CriticalGC=" + N(input.CriticalGreen),
        };
        // A representative-only file can regenerate this single standard row on import.
        if (!betaUsesRepresentative || input.DesignSpeed == 70 ||
            segment != new MultilaneSegment(input.Name, 1, laneCount, volume) { KhcsOddLaneTotal = oddLaneTotal })
            foreach (var part in input.Segments)
                fields.Add("SEG=" + string.Join('|', part.Name, N(part.LengthKm), N(2 * part.Lanes + (part.KhcsOddLaneTotal ? 1 : 0)), N(part.Volume),
                    N(part.Accesses), N(part.Bendiness), N(part.Hilliness), N(part.Signals), N(part.Cycle), N(part.GreenRatio)));
        FacilityProject.WriteOfficial(path, fields);
    }

    private static MultilaneInput ReadOfficial(TextReader reader)
    {
        if (!CheckHeader(reader)) throw new InvalidDataException("공식 2026KHCS 다차로도로 파일인지 확인하세요.");
        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var segments = new List<MultilaneSegment>();
        decimal Number(string value, string key, decimal fallback = 0)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result)) return result;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }
        int Whole(decimal number, string key)
        {
            if (number == decimal.Truncate(number) && number >= 0 && number <= int.MaxValue) return (int)number;
            throw new InvalidDataException($"공식 파일의 {key}에는 정수가 필요합니다.");
        }
        int LaneTotal(decimal value, string key, bool optional = false)
        {
            var number = Whole(value, key);
            if (number is >= 4 and <= 16 || optional && number == 0) return number;
            throw new InvalidDataException($"공식 파일의 {key} 양방향 차로 수는 4~16 범위입니다.");
        }

        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator <= 0) continue;
            var key = line[..separator].Trim();
            var value = line[(separator + 1)..];
            if (!key.Equals("SEG", StringComparison.OrdinalIgnoreCase))
            {
                if (!entries.TryAdd(key, value)) throw new InvalidDataException("공식 파일에 중복 항목이 있습니다.");
                continue;
            }
            var parts = value.Split('|');
            if (parts.Length != 10) throw new InvalidDataException("공식 파일 소구간 항목 수를 확인하세요.");
            decimal Cell(int index) => Number(parts[index], $"SEG[{segments.Count + 1}, {index + 1}]");
            var total = LaneTotal(Cell(2), "소구간 차로 수");
            segments.Add(new(parts[0], Cell(1), total / 2, Cell(3),
                Whole(Cell(4), "유출입 지점 수"), Cell(5), Cell(6), Whole(Cell(7), "신호등 수"), Cell(9), Cell(8))
                { KhcsOddLaneTotal = total % 2 != 0 });
        }

        string Entry(string key) => entries.GetValueOrDefault(key, "");
        decimal Value(string key, decimal fallback = 0) => Number(Entry(key), key, fallback);
        int Index(string key, int max, int fallback = 0)
        {
            var result = Whole(Value(key, fallback), key);
            if (result <= max) return result;
            throw new InvalidDataException($"공식 파일의 {key} 범위를 확인하세요.");
        }
        var mode = (MultilaneMode)Index("Mode", 1);
        var design = Whole(Value("DesignSpeed", 80), "DesignSpeed");
        var headerLaneTotal = LaneTotal(Value("LaneNoI"), "LaneNoI", optional: true);
        var full = Index("FullGrade", 1) == 1;
        var signalDensity = Value("SignalDensity");
        var roadName = Entry("Name");
        var representative = mode == MultilaneMode.Operation && headerLaneTotal > 0
            ? new MultilaneKhcsRepresentative(headerLaneTotal / 2, Value("Volume")) { KhcsOddLaneTotal = headerLaneTotal % 2 != 0 } : null;
        // Official type I writes the demand and lane count outside the optional segment grid.
        if (segments.Count == 0 && (design == 100 || full || signalDensity == 0) && representative is not null)
            segments = [new(roadName, 1, representative.Lanes, representative.Volume) { KhcsOddLaneTotal = representative.KhcsOddLaneTotal }];
        return new()
        {
            Name = roadName, Mode = mode, DesignSpeed = design, LimitSpeed = design == 100 ? 90 : design,
            GradeSeparated = full, LaneWidth = 3.5m - .25m * Index("LaneWidthIdx", 2), Shoulder = 1.5m - .5m * Index("SideWidthIdx", 3),
            Phf = Value("PHF", .95m), Heavy = Value("Heavy"), PlanLanes = mode == MultilaneMode.Design ? headerLaneTotal / 2 : 0,
            KhcsOddPlanLaneTotal = mode == MultilaneMode.Design && headerLaneTotal % 2 != 0,
            Ddhv = Value("DDHV"), SignalDensity = signalDensity, AccessDensity = Value("InOutDensity"),
            Target = (HighwayServiceLevel)Index("TargetLOSIdx", 4, 3), CriticalGreen = Value("CriticalGC", .70m),
            Segments = mode == MultilaneMode.Operation ? segments.ToArray() : [],
            KhcsRepresentative = representative,
            KhcsUsesExplicitSignalDensity = mode == MultilaneMode.Operation,
        };
    }
}
