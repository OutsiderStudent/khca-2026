using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static class WeavingFiles
{
    private const string Facility = "freeway-weaving";
    private const string OfficialHeader = "2026KHCS-WEAVING|v1";
    private sealed record Project(int StandardEdition, int Version, string Facility, WeavingInput Input);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };


    public static bool IsWeaving(string path)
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

    public static WeavingInput Read(string path)
    {
        WeavingInput input;
        if (HighwayFiles.IsProjectPath(path))
        {
            using var stream = File.OpenRead(path);
            var project = JsonSerializer.Deserialize<Project>(stream, Options);
            if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
                throw new InvalidDataException("2026 엇갈림구간 프로젝트인지 확인하세요.");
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

    public static void Write(string path, WeavingInput input)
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

    internal static bool CanCompareMainline(WeavingInput input) =>
        !input.IsRampRamp && input.DesignSpeed is 80 or 100 &&
        (!input.IsDesign || input.Target is HighwayServiceLevel.C or HighwayServiceLevel.D) &&
        input.LaneWidth == 3.5m && input.Shoulder == 1.5m &&
        !input.ObservedSpeed.HasValue && !input.ObservedWeaving.HasValue &&
        !input.ObservedNonweaving.HasValue && HasExchangeVolumes(input) && HasExchangeDesignRange(input) &&
        HasExchangeMeasuredLengths(input);

    internal static bool CanCompareRamp(WeavingInput input) =>
        input.IsRampRamp &&
        HasExchangeVolumes(input) && HasExchangeMeasuredLengths(input) &&
        !input.ObservedWeaving.HasValue && !input.ObservedNonweaving.HasValue;

    private static bool IsWholeNonnegative(decimal value) => value >= 0 && value == decimal.Truncate(value);

    private static bool HasExchangeDesignRange(WeavingInput input) =>
        IsWholeNonnegative(input.Minimum) && IsWholeNonnegative(input.Maximum) && IsWholeNonnegative(input.Step);

    private static bool HasExchangeMeasuredLengths(WeavingInput input) =>
        IsWholeNonnegative(input.Length) && IsWholeNonnegative(input.GradeLength);

    private static bool HasExchangeVolumes(WeavingInput input) =>
        new[] { input.MainThrough, input.Entry, input.Exit, input.RampThrough, input.RampOne, input.RampTwo }
            .All(volume => volume <= 20000 && volume == decimal.Truncate(volume));

    public static void WriteOfficial(string path, WeavingInput input)
    {
        input.Validate();
        if (input.ObservedWeaving.HasValue || input.ObservedNonweaving.HasValue)
            throw new InvalidDataException("본선 관측속도 두 항목은 .khcm26으로 저장하세요. KHCS 베타 교환 형식에서는 이 두 값을 보존할 수 없습니다.");
        if (input.DesignSpeed > 100 || !input.IsRampRamp && input.ObservedSpeed.HasValue ||
            input.LaneWidth != 3.5m || input.Shoulder != 1.5m || input.IsDesign && input.Target is not (HighwayServiceLevel.C or HighwayServiceLevel.D))
            throw new InvalidDataException("이 설계속도·기하구조·관측속도 또는 목표 LOS를 보존하려면 .khcm26으로 저장하세요.");
        if (!HasExchangeVolumes(input))
            throw new InvalidDataException("KHCS 엇갈림구간 파일은 이동류별 0~20,000대/시의 정수 교통량을 저장합니다. 원래 교통량은 .khcm26으로 저장하세요.");
        if (!HasExchangeDesignRange(input))
            throw new InvalidDataException("KHCS 베타는 음수 또는 소수인 설계 검토 길이·간격을 보존하지 않습니다. 입력값은 .khcm26으로 저장하세요.");
        if (!HasExchangeMeasuredLengths(input))
            throw new InvalidDataException("KHCS 베타는 엇갈림 길이와 경사구간 길이를 정수 m로 저장합니다. 원래 값은 .khcm26으로 저장하세요.");
        var speed = input.IsRampRamp
            ? new WeavingKhcsSpeed(input.ObservedSpeed.HasValue,
                input.RampSpeedBlank ? null : input.ObservedSpeed ?? input.InactiveRampSpeed ?? 55)
            : input.MainKhcsSpeed ?? new(false, 55);
        // The beta clears integer-only fields containing a decimal separator, even when the fraction is zero.
        static string N(decimal n) => n.ToString("0.############################", CultureInfo.InvariantCulture);
        FacilityProject.WriteOfficial(path, OfficialHeader, new Dictionary<string, string>
        {
            ["SectionName"] = input.Name, ["Facility"] = N((int)input.Facility), ["Mode"] = N((int)input.Mode),
            ["DesignSpeed"] = N((input.DesignSpeed - 80) / 20), ["TargetLOS"] = input.Target == HighwayServiceLevel.D ? "1" : "0",
            ["NMU"] = N(input.MainUp), ["NMD"] = N(input.MainDown), ["NRU"] = N(input.RampUp), ["NRD"] = N(input.RampDown),
            ["NR1"] = N(input.RampOneLanes), ["NR2"] = N(input.RampTwoLanes),
            ["WeavingLength"] = N(input.Length), ["MinLength"] = N(input.Minimum), ["MaxLength"] = N(input.Maximum),
            ["DesignStep"] = N(input.Step), ["LaneWidth"] = N(input.LaneWidth), ["Lateral"] = N(input.Shoulder),
            ["Grade"] = N(input.Grade), ["GradeLength"] = N(input.GradeLength),
            ["VMT"] = N(input.MainThrough), ["VMI"] = N(input.Entry), ["VMO"] = N(input.Exit), ["VRT"] = N(input.RampThrough),
            ["VR1"] = N(input.RampOne), ["VR2"] = N(input.RampTwo),
            ["ObsSpeedUse"] = speed.Enabled ? "1" : "0", ["ObsSpeed"] = speed.Value is decimal recorded ? N(recorded) : "",
            ["RCar"] = N(input.PassengerPercent ?? 100 - input.Light - input.Middle - input.Heavy),
            ["RLight"] = N(input.Light), ["RMid"] = N(input.Middle), ["RHeavy"] = N(input.Heavy), ["PHF"] = N(input.Phf),
        });
    }

    private static WeavingInput ReadOfficial(TextReader reader)
    {
        if (!string.Equals(reader.ReadLine()?.Trim(), OfficialHeader, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("공식 2026KHCS 엇갈림구간 v1 파일인지 확인하세요.");
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && !values.TryAdd(line[..separator].Trim(), line[(separator + 1)..].Trim()))
                throw new InvalidDataException("공식 파일에 중복 항목이 있습니다.");
        }
        decimal Number(string key, decimal fallback = 0)
        {
            var value = values.GetValueOrDefault(key, "");
            if (value.Length == 0) return fallback;
            if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)) return number;
            throw new InvalidDataException($"공식 파일의 {key} 값을 확인하세요.");
        }
        int Integer(string key, int fallback) =>
            int.TryParse(values.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                ? number : fallback;
        int Index(string key, int min, int max, int fallback) => Math.Clamp(Integer(key, fallback), min, max);

        var facility = Integer("Facility", 0) == 1 ? WeavingFacility.RampRamp : WeavingFacility.MainlineRamp;
        var hasSpeed = !string.IsNullOrWhiteSpace(values.GetValueOrDefault("ObsSpeed"));
        var ramp = facility == WeavingFacility.RampRamp;
        var useSpeed = Integer("ObsSpeedUse", !ramp || hasSpeed ? 1 : 0) == 1;
        var speed = ramp ? Number("ObsSpeed", 55) : 55;
        var phf = Number("PHF", .90m);
        decimal? mainSpeed = !ramp && decimal.TryParse(values.GetValueOrDefault("ObsSpeed"),
            NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var recorded) ? recorded : null;
        return new WeavingInput
        {
            Name = values.GetValueOrDefault("SectionName", ""), Facility = facility,
            Mode = Integer("Mode", 0) == 1 ? WeavingMode.Design : WeavingMode.Operation,
            MainUp = Index("NMU", 2, 5, 4), MainDown = Index("NMD", 2, 5, 3),
            RampUp = Index("NRU", 1, 2, 1), RampDown = Index("NRD", 1, 2, 2),
            RampOneLanes = Index("NR1", 1, 2, 1), RampTwoLanes = Index("NR2", 1, 2, 1),
            DesignSpeed = 80 + 20 * Index("DesignSpeed", 0, 1, 0),
            Length = Number("WeavingLength", 150), Minimum = Number("MinLength", 150),
            Maximum = Number("MaxLength", 400), Step = Number("DesignStep", 100),
            Target = (HighwayServiceLevel)(2 + Index("TargetLOS", 0, 1, 0)),
            LaneWidth = Number("LaneWidth", 3.5m), Shoulder = Number("Lateral", 1.5m),
            Grade = Number("Grade"), GradeLength = Number("GradeLength"), Phf = phf < 0 ? .90m : phf,
            PassengerPercent = string.IsNullOrWhiteSpace(values.GetValueOrDefault("RCar")) ? null : Number("RCar"),
            Light = Number("RLight"), Middle = Number("RMid"), Heavy = Number("RHeavy"),
            MainThrough = Number("VMT"), Entry = Number("VMI"), Exit = Number("VMO"), RampThrough = Number("VRT"),
            RampOne = Number("VR1"), RampTwo = Number("VR2"),
            ObservedSpeed = ramp && useSpeed ? speed : null,
            InactiveRampSpeed = ramp && !useSpeed && speed != 55 ? speed : null,
            RampSpeedBlank = ramp && !hasSpeed && (values.ContainsKey("ObsSpeed") || useSpeed),
            // The beta preserves its single speed field for mainline files but omits it from their density calculation.
            MainKhcsSpeed = !ramp && (useSpeed || mainSpeed != 55) ? new(useSpeed, mainSpeed) : null,
        };
    }
}
