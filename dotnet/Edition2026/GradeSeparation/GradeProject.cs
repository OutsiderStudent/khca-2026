using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Khcm.Edition2026.GradeSeparation;

public sealed record GradeProject(Intersection Input, bool LegacyBasis = false)
{
    public string? Notice => LegacyBasis ? "구판 결과와 다를 수 있음" : null;
}

public static class GradeFiles
{
    public const string Facility = "grade-separation";

    // Separate transport records: computed properties (Q, ratios, verdicts) are never persisted.
    private sealed record Counts(double Vehicles, double Heavy)
    {
        internal static Counts From(Flow f) => new(f.Vehicles, f.Heavy);
        internal Flow Restore() => new(Vehicles, Heavy);
    }
    private sealed record Volumes(Counts Left, Counts Through, Counts Right)
    {
        internal static Volumes From(Turns t) => new(Counts.From(t.Left), Counts.From(t.Through), Counts.From(t.Right));
        internal Turns Restore() => new(Left.Restore(), Through.Restore(), Right.Restore());
    }
    private sealed record Arm(Bearing Code, int Lanes, Volumes Traffic, Volumes[] LaneFlows,
        string Source, double? DirectProduct, double Road, double Left, double? Right)
    {
        internal static Arm From(Approach a) => new(a.Code, a.Lanes, Volumes.From(a.Traffic),
            a.LaneFlows.Select(Volumes.From).ToArray(), a.Factors.Source, a.Factors.DirectProduct,
            a.Factors.Road, a.Factors.Left, a.Factors.Right);
        internal Approach Restore() => new(Code, Lanes, Traffic.Restore(),
            Correction.Restore(Source, DirectProduct, Road, Left, Right),
            LaneFlows.Length == 0 ? null : LaneFlows.Select(t => t.Restore()));
    }
    private sealed record Move(Bearing From, Bearing To, SignalTurn? Turn, double Hourly, double Saturation,
        double Phf, bool ProtectedLeft);
    private sealed record Group(string Id, Move[] Flows, int[] Phases);
    private sealed record Plan(double Cycle, double[] Greens, Group[] Groups, string Source,
        string? ConcurrentEvidence, Conflict[] Conflicts)
    {
        internal static Plan? From(SignalPlan? p) => p == null ? null :
            new(p.Cycle, [.. p.Greens], p.Groups.Select(g => new Group(g.Id, g.Flows.Select(m =>
                new Move(m.From, m.To, m.Turn, m.Q, m.S, m.Phf, m.ProtectedLeft)).ToArray(), [.. g.Phases])).ToArray(),
                p.Source, p.ConcurrentEvidence, [.. p.Conflicts]);
        internal SignalPlan Restore() => new(Cycle, Greens, Groups.Select(g => new LaneGroup(g.Id,
            g.Flows.Select(m => new Movement(m.From, m.To, m.Turn, m.Hourly, m.Saturation, m.Phf, m.ProtectedLeft)),
            g.Phases)), Source, ConcurrentEvidence, Conflicts ?? throw new InvalidDataException("상충 확인 누락"));
    }
    private sealed record Parameters(string Source, double Cycle, double FirstGreen, double SecondGreen,
        double PerLane, double RightPerGreenHour, double LeftPerCycle, double Use)
    {
        internal static Parameters From(Assumptions a) => new(a.Source, a.Cycle, a.FirstGreen, a.SecondGreen,
            a.PerLane, a.RightPerGreenHour, a.LeftPerCycle, a.Use);
        internal Assumptions Restore() => new(Source, Cycle, FirstGreen, SecondGreen, PerLane,
            RightPerGreenHour, LeftPerCycle, Use);
    }
    private sealed record Data(bool LegacyBasis, Arm[] Arms, Preconditions Conditions, Parameters Settings, Plan? Plan);

    private static readonly JsonSerializerOptions Options = CreateOptions();
    private static JsonSerializerOptions CreateOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            if (type.Kind == JsonTypeInfoKind.Object)
                foreach (var property in type.Properties) property.IsRequired = true;
        });
        return new(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = resolver, NumberHandling = JsonNumberHandling.Strict,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
        };
    }
    public static void Write(string path, GradeProject project)
    {
        if (!Path.GetExtension(path).Equals(".khca26", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(".khca26 사본으로 저장하십시오.");
        var i = project.Input;
        var data = new Data(project.LegacyBasis, i.Arms.Select(Arm.From).ToArray(), i.Conditions, Parameters.From(i.Settings), Plan.From(i.Plan));
        FacilityProject.Write(path, Facility, JsonSerializer.SerializeToNode(data, Options)!);
    }

    public static GradeProject Read(string path)
    {
        try
        {
            var node = FacilityProject.Read<JsonObject>(path, Facility, "입체화검토");
            var data = node.Deserialize<Data>(Options) ?? throw new InvalidDataException("입력 누락");
            var arms = data.Arms.Select(a => a.Restore()).ToArray();
            return new(new Intersection(arms.Select(a => a.Code), arms, data.Conditions,
                data.Settings.Restore(), data.Plan?.Restore()), data.LegacyBasis);
        }
        catch (Exception e) when (e is JsonException or ArgumentException or NullReferenceException or InvalidOperationException)
        {
            throw new InvalidDataException("입체화검토 필수 행과 입력값을 확인하십시오.", e);
        }
    }
}
