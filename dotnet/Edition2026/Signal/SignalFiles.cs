using System.Text.Json;
using System.Text.Json.Serialization;

namespace Khcm.Edition2026;

public static partial class SignalFiles
{
    internal const string Facility = "signal-intersection";
    private const string OfficialHeader = "[2026KHCS-SignalIntersection-v1]";
    private sealed record Project(int StandardEdition, int Version, string Facility, SignalInput Input);
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static bool IsSignal(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.IsFacility(path, Facility);
        if (!Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase)) return false;
        using var reader = File.OpenText(path);
        return reader.ReadLine()?.Trim() == OfficialHeader;
    }

    public static SignalInput Read(string path)
    {
        if (Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase))
            return ReadOfficial(path);
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException(".khcm26 신호교차로 프로젝트를 선택하세요.");
        using var stream = File.OpenRead(path);
        var project = JsonSerializer.Deserialize<Project>(stream, Options);
        if (project is not { StandardEdition: 2026, Version: 1, Facility: Facility, Input: not null })
            throw new InvalidDataException("2026 신호교차로 파일인지 확인하세요.");
        CheckStructure(project.Input);
        return project.Input;
    }

    public static SignalInput ReadForAnalysis(string path)
    {
        var input = Read(path);
        return Path.GetExtension(path).Equals(".khcs", StringComparison.OrdinalIgnoreCase) &&
            input.FiveLegGeometry is { HasExplicitProtectedPlan: false } geometry && geometry.HasRecordedBranchDemand()
            ? input with { FiveLegGeometry = geometry with { IncludeCommonRecordedBranches = true } } : input;
    }

    public static void Write(string path, SignalInput input)
    {
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException(".khcm26 확장자로 저장하세요.");
        CheckStructure(input);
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

    internal static void CheckStructure(SignalInput input)
    {
        static bool ValidDate(DateOnly value) => value.Year is >= 1753 and <= 9998;
        bool ValidRecordedDirections(IReadOnlyList<SignalDirection>? directions) => directions is null ||
            directions.Count == directions.Distinct().Count() && directions.All(direction =>
                input.Approaches.Any(approach => approach.Direction == direction));
        if (input.Approaches is null || input.Approaches.Count > (input.FiveLegGeometry?.Legs.Count ?? 4) || input.Stages is null || input.Stages.Count > 12 ||
            input.Hour is < 0 or > 23 || input.HourMinute is < 0 or > 59 || !ValidDate(input.SurveyDate) || !ValidDate(input.AnalysisDate) || input.Approaches.Select(a => a?.Direction).Distinct().Count() != input.Approaches.Count ||
            input.Approaches.Any(a => a is null || !Enum.IsDefined(a.Direction) ||
                (input.FiveLegGeometry is null && ((int)a.Direction >= 4 || a.BranchDemand is not null)) ||
                a.Lanes is null || a.Lanes.Count > 8 ||
                a.Lanes.Any(l => l is null || (input.FiveLegGeometry is not null ? l.ThroughQueue.HasValue : l.BranchQueue is not null)) ||
                a.Left is null || a.Through is null || a.Right is null || a.UTurn is null) ||
            input.Stages.Any(s => s is null || s.Permissions is null ||
                (input.FiveLegGeometry is null && s.HasBranchWindows) ||
                !ValidRecordedDirections(s.RedDuringYellow) || !ValidRecordedDirections(s.ImplicitCombinedLeft) ||
                s.Permissions.Any(p => p is null || !input.Approaches.Any(a => a.Direction == p.Direction)) ||
                s.Permissions.Select(p => p.Direction).Distinct().Count() != s.Permissions.Count))
            throw new InvalidDataException("접근로·현시 데이터 구조를 확인하세요.");
        input.FiveLegGeometry?.Validate(input);
    }
}
