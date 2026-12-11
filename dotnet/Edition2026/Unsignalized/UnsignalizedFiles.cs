using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class UnsignalizedFiles
{
    public static string? KhcsGeometryNotice(UnsignalizedInput input)
    {
        if (input.KhcsGeometry is not { } geometry) return null;
        static bool Fractional(string text) =>
            decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var speed) && speed != Math.Truncate(speed);
        return Fractional(geometry.MajorSpeed) || Fractional(geometry.MinorSpeed)
            ? "베타에서 재저장하면 소수 속도 입력이 빈칸으로 바뀝니다." : null;
    }

    public const string Extension = ".khcm26";

    internal const string Facility = "unsignalized";

    private sealed record Project(int StandardEdition, int Version, string Facility, UnsignalizedInput Input);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static UnsignalizedInput Read(string path)
    {
        UnsignalizedInput input;
        if (string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 비신호교차로 프로젝트인지 확인하세요.");
            input = project.Input;
        }
        else if (string.Equals(Path.GetExtension(path), ".khcs", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(path, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
            input = ReadOfficial(reader);
        }
        else
        {
            throw new InvalidDataException("2026 비신호교차로의 .khcm26 또는 공식 .khcs 파일을 선택하세요.");
        }
        input.Validate();
        return input;
    }

    public static void Write(string path, UnsignalizedInput input)
    {
        if (!string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("2026 프로젝트는 .khcm26 확장자로 저장하세요.");
        input.Validate();
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, new Project(2026, 1, Facility, input), Options);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public static void CheckKhcsLaneCounts(UnsignalizedInput input)
    {
        var active = input.Approaches.Where((_, index) => (Approach)index != input.Missing);
        if (active.Any(approach => approach.CustomLaneMarkings is not null))
            throw new InvalidDataException("KHCS 형식에 사용자 지정 노면표시를 저장할 수 없습니다. KHCA 프로젝트(.khcm26)로 저장하세요.");
        if (active.Any(approach => approach.AdditionalLanes > 0))
            throw new InvalidDataException("KHCS 형식에 추가 차로를 저장할 수 없습니다. 추가한 차로가 있는 도면은 KHCA 프로젝트(.khcm26)로 저장하세요.");
    }

    public static void WriteOfficial(string path, UnsignalizedInput input)
    {
        if (!string.Equals(Path.GetExtension(path), ".khcs", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("KHCS 파일은 .khcs 확장자로 저장하세요.");
        input.Validate();
        CheckKhcsLaneCounts(input);
        var geometry = input.KhcsGeometry ?? new UnsignalizedKhcsGeometry();
        string[] strings = [input.Name, geometry.MajorWidth, geometry.MajorShoulder, geometry.MajorSpeed,
            geometry.MinorWidth, geometry.MinorShoulder, geometry.MinorSpeed];
        if (strings.Any(value => value is null || value.Contains('\r') || value.Contains('\n')))
            throw new InvalidDataException("KHCS 프로젝트의 이름과 도로 제원은 한 줄로 입력하세요.");
        var lines = new List<string>
        {
            "2026KHCS-UNSIGNAL|v1", $"SectionName={input.Name}", $"Type={(int)input.Control + 1}",
            $"Leg={(input.Missing.HasValue ? 3 : 4)}", $"MajorAxis={(int)input.Major}",
            $"MissingAp={(int)(input.Missing ?? Approach.North)}", $"LaneFormat={(input.TwoLaneMajor ? 1 : 0)}",
            $"MajRtLane={(input.MajorRightTurnLane ? 1 : 0)}", $"MinWideRt={(input.MinorExemptRightTurn ? 1 : 0)}",
            "Period=" + (input.HoursBlank && input.Hours == 0 ? "" : FacilityProject.KhcsDecimal(input.Hours)),
            $"MajLaneWidth={geometry.MajorWidth}", $"MajShoulder={geometry.MajorShoulder}", $"MajSpeed={geometry.MajorSpeed}",
            $"MinLaneWidth={geometry.MinorWidth}", $"MinShoulder={geometry.MinorShoulder}", $"MinSpeed={geometry.MinorSpeed}",
        };
        for (var index = 0; index < input.Approaches.Length; index++)
        {
            var approach = (Approach)index;
            var row = approach == input.Missing ? ApproachInput.Empty : input.Approaches[index];
            Traffic ActiveVolume(Turn turn) => input.Exists(approach, turn) ? row.For(turn) : ApproachInput.Empty.For(turn);
            var left = ActiveVolume(Turn.Left);
            var through = ActiveVolume(Turn.Through);
            var right = ActiveVolume(Turn.Right);
            var prefix = $"AP{index + 1}_";
            lines.AddRange([$"{prefix}LL={left.Light}", $"{prefix}LT={through.Light}", $"{prefix}LR={right.Light}",
                $"{prefix}HL={left.Heavy}", $"{prefix}HT={through.Heavy}", $"{prefix}HR={right.Heavy}", $"{prefix}CFG={(int)row.Lanes}"]);
        }
        FacilityProject.WriteOfficial(path, lines);
    }

    public static bool IsUnsignalized(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.IsFacility(path, Facility);
        if (!Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase)) return false;
        using var reader = File.OpenText(path);
        return IsOfficialHeader(reader.ReadLine());
    }

    private static bool IsOfficialHeader(string? header) => header?.Trim().ToUpperInvariant() is
        "2026KHCS-UNSIGNAL|V1" or "2026KHCS-NONSIGNAL|V1" or "2026KHCS-NONCONTROLINTERSECTION|V1";

    private static UnsignalizedInput ReadOfficial(TextReader reader)
    {
        if (!IsOfficialHeader(reader.ReadLine()))
            throw new InvalidDataException("공식 2026KHCS 비신호교차로 v1 파일인지 확인하세요.");

        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && !entries.TryAdd(line[..separator].Trim(), line[(separator + 1)..]))
                throw new InvalidDataException("공식 파일에 중복 항목이 있습니다.");
        }

        int Integer(string key, int minimum, int maximum)
        {
            if (int.TryParse(entries.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) &&
                number >= minimum && number <= maximum)
                return number;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }

        var period = entries.GetValueOrDefault("Period", "");
        var hoursBlank = string.IsNullOrWhiteSpace(period);
        var hours = 0d;
        if (!hoursBlank && !double.TryParse(period, NumberStyles.Float, CultureInfo.InvariantCulture, out hours))
            throw new InvalidDataException("공식 파일의 분석시간(Period)을 확인하세요.");
        var count = Integer("Leg", 3, 4);
        var approaches = new ApproachInput[4];
        for (var index = 0; index < approaches.Length; index++)
        {
            var prefix = $"AP{index + 1}_";
            int Volume(string suffix)
            {
                var key = prefix + suffix;
                return string.IsNullOrWhiteSpace(entries.GetValueOrDefault(key)) ? 0 : Integer(key, 0, int.MaxValue);
            }
            approaches[index] = new ApproachInput((LanePlan)Integer(prefix + "CFG", 0, 3),
                new(Volume("LL"), Volume("HL")), new(Volume("LT"), Volume("HT")), new(Volume("LR"), Volume("HR")));
        }
        var geometry = new UnsignalizedKhcsGeometry();
        string Geometry(string key) => entries.GetValueOrDefault(key, "").Trim();
        var importedGeometry = new UnsignalizedKhcsGeometry(Geometry("MajLaneWidth"), Geometry("MajShoulder"),
            Geometry("MajSpeed"), Geometry("MinLaneWidth"), Geometry("MinShoulder"), Geometry("MinSpeed"));
        return new UnsignalizedInput(entries.GetValueOrDefault("SectionName", ""),
            (ControlType)(Integer("Type", 1, 2) - 1), count == 3 ? (Approach)Integer("MissingAp", 0, 3) : null,
            (MajorAxis)Integer("MajorAxis", 0, 1), Integer("LaneFormat", 0, 1) == 1,
            Integer("MajRtLane", 0, 1) == 1, Integer("MinWideRt", 0, 1) == 1, hours, approaches)
        {
            KhcsGeometry = importedGeometry == geometry ? null : importedGeometry,
            HoursBlank = hoursBlank,
        };
    }
}
