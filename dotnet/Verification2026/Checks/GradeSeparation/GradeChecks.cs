using System.Text.Json;
using Khcm.Edition2026.GradeSeparation;
using J = System.Text.Json.JsonElement;

internal static partial class GradeChecks
{
    static readonly Bearing[] Cardinal = [Bearing.SB, Bearing.WB, Bearing.NB, Bearing.EB];
    static readonly Preconditions Regular = new(true, true, true, true);
    static readonly Preconditions Other = new(false, false, false, false);
    static readonly Correction Basic = Correction.Automatic("합성 기본조건");
    static string current = "";

    static J Read(string name) => JsonSerializer.Deserialize<J>(File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Checks", "GradeSeparation", "Fixtures", name + ".json")));
    static J Get(this J row, string name) => row.ValueKind == JsonValueKind.Object &&
        row.TryGetProperty(name, out var field) ? field : default;
    static double N(this J row, string name, double? fallback = null) =>
        row.Get(name).ValueKind == JsonValueKind.Undefined && fallback.HasValue
            ? fallback.Value : row.GetProperty(name).GetDouble();
    static Bearing Code(this J row, string name = "direction") => Enum.Parse<Bearing>(row.GetProperty(name).ToString());
    static void Require(bool ok, string field)
    {
        if (!ok) throw new InvalidOperationException($"{current} {field}");
    }
    static void Near(double actual, double expected) => Require(double.IsFinite(actual) &&
        Math.Abs(actual - expected) <= Math.Max(1e-8, Math.Abs(expected) * 1e-9), $"{actual:R} != {expected:R}");
    static Turns Straight(double q) => new(new(0), new(q), new(0));
    static Turns Volumes(J v, double h)
    {
        Flow At(int i) => new(v[i].GetDouble(), v[i].GetDouble() * h / 100);
        return new(At(0), At(1), At(2));
    }

    static int RegularCase(J input, J expected)
    {
        var signal = input.Get("signal");
        var meta = input.Get("analysis");
        var factors = meta.Get("G_factors_L_R_HV");
        var cycle = signal.N("cycle_s", 80);
        double Green(int i) => meta.Get("mode").ToString() == "G_example"
            ? signal.Get("phases")[i].N("effective_s") : 36;
        var settings = new Assumptions(current, cycle, Green(0), Green(1), 1800,
            meta.N("added_right_per_green_hour", 600), meta.N("added_left_per_cycle", 2), .9);
        var arms = new List<Approach>();
        int count = 0;
        foreach (var row in input.Get("approaches").EnumerateArray())
        {
            int axis = arms.Count % 2;
            var d = row.Get("detail");
            var hv = row.N("hv_pct");
            var auto = Correction.Automatic(current, d.N("width_m", 3), d.N("grade_pct", 0),
                Correction.ProtectedLeft(d.N("left_radius_m", 16), d.N("angle_deg", 90)));
            var factor = factors.ValueKind == JsonValueKind.Array
                ? Correction.Direct(factors[axis][0].GetDouble() * factors[axis][1].GetDouble(), factors[axis][2].GetDouble(), current)
                : d.Get("f_external").ValueKind == JsonValueKind.Number ? Correction.Direct(d.N("f_external"), 1, current) : auto;
            arms.Add(new(row.Code(), row.Get("lanes").GetInt32(), Volumes(row.Get("volume"), hv), factor));
            if (d.Get("physical_lanes").ValueKind != JsonValueKind.Array) continue;
            foreach (var lane in d.Get("physical_lanes").EnumerateArray())
            {
                var green = signal.Get("phases").EnumerateArray().Single(x => x.Get("id").ToString() == lane.Get("phase").ToString()).N("effective_s");
                var check = LaneCheck.Calculate(Volumes(lane.Get("volume"), hv), auto, cycle, green, d.N("phf"));
                var reference = expected.Get("lanes")[count++];
                Require(row.Code() == reference.Code(), "차로 방위");
                Near(green, reference.N("g"));
                Near(check.Saturation, reference.N("s"));
                Near(check.Capacity, reference.N("c"));
                Near(check.Demand, reference.N("v"));
                Near(check.Ratio, reference.N("vc"));
            }
        }
        Require(count == expected.Get("lanes").GetArrayLength(), "차로 수");
        var chart = Screening.Calculate(new(Cardinal, arms, Regular, settings)).Value!.Aggregate!;
        Require(chart.Grade.ToString() == expected.Get("area").ToString(), $"영역 {chart.Grade}");
        Require(chart.Pairs.Length == 4, "축 쌍");
        foreach (var p in chart.Pairs)
        {
            var id = $"{p.First.Code}-{p.Second.Code}";
            Require(p.Grade.ToString() == expected.Get("pairs").Get(id).ToString(), id);
            foreach (var s in new[] { p.First, p.Second })
            {
                var r = expected.Get("rows").Get(s.Code.ToString());
                Near(s.Q, r.N("q"));
                Near(s.C, r.N("C"));
                Near(s.P, r.N("P"));
                Near(s.PPrime, r.N("PP"));
            }
        }
        return count;
    }

    static PlanReview ComplexCase(J input, J expected)
    {
        var sig = input.Get("signal");
        var phases = sig.Get("phases").EnumerateArray().ToArray();
        var rows = input.Get("movements").EnumerateArray().ToArray();
        var arms = input.Get("approaches").EnumerateArray().Select(a => new Approach(a.Code(), a.Get("lanes").GetInt32(),
            Straight(rows.Where(r => r.Code("from") == a.Code()).Sum(r => r.N("volume"))), Basic)).ToArray();
        int[] Allowed(J r) => r.Get("phases").EnumerateArray().Select(x =>
            Array.FindIndex(phases, y => y.Get("id").ToString() == x.ToString())).ToArray();
        var conflicts = new List<Conflict>();
        foreach (var conflict in input.Get("conflicts").EnumerateArray())
        {
            Route PathFor(int i)
            {
                var row = rows.Single(r => r.Get("id").ToString() == conflict[i].ToString());
                return new(row.Code("from"), row.Code("to"));
            }
            conflicts.Add(new(PathFor(0), PathFor(1)));
            int[] Window(int i) => Allowed(rows.Single(r => r.Get("id").ToString() == conflict[i].ToString()));
            Require(!Window(0).Intersect(Window(1)).Any(), "상충 현시");
        }
        var groups = rows.GroupBy(r => r.Get("group").ToString()).Select(g =>
        {
            var allowed = Allowed(g.First());
            Require(g.All(x => Allowed(x).SequenceEqual(allowed)), "시간창");
            return new LaneGroup(g.Key, g.Select(r => new Movement(r.Code("from"), r.Code("to"),
                null, r.N("volume"), r.N("s"))), allowed);
        });
        var plan = new SignalPlan(sig.N("cycle_s"), phases.Select(p => p.N("effective_s")), groups, current, "S1 상충쌍 확인", conflicts);
        var review = Screening.Calculate(new(arms.Select(a => a.Code), arms, Other, plan: plan)).Value!.Plan!;
        Near(review.LowerBound, expected.N("lower"));
        Near(review.Budget, expected.N("budget"));
        var status = expected.Get("ok").GetBoolean() ? CapacityStatus.Fits :
            expected.N("lower") > expected.N("budget") ? CapacityStatus.LowerBoundExceeded : CapacityStatus.CurrentShortage;
        Require(review.Status == status, $"처리 {review.Status}");
        foreach (var g in review.Groups)
        {
            var r = expected.Get("groups").Get(g.Id);
            Near(g.Required, r.N("required"));
            Near(g.Available, r.N("available"));
            Near(g.Shortage, r.N("short"));
        }
        return review;
    }

    internal static int Run()
    {
        int regular = 0, lanes = 0, groups = 0, flows = 0, complex = 0;
        var held = new List<string>();
        foreach (var c in Read("s1").Get("cases").EnumerateArray())
        {
            current = c.Get("id").ToString();
            if (c.Get("held").GetBoolean()) { held.Add(current); continue; }
            var a = c.Get("input");
            if (a.Get("movements").ValueKind == JsonValueKind.Array)
            {
                groups += ComplexCase(a, c.Get("expected")).Groups.Length;
                flows += a.Get("movements").GetArrayLength();
                complex++;
            }
            else { lanes += RegularCase(a, c.Get("expected")); regular++; }
        }
        Require((regular, complex, groups, flows) == (83, 18, 75, 177) &&
            held.SequenceEqual(["S1-G14", "S1-G15", "S1-X05", "S1-V4"]), "S1 집계");
        Console.WriteLine($"S1 일반 {regular}, 상세 차로 {lanes}, 복잡형 {complex} ({groups}군 {flows}이동류), 보류 {string.Join(", ", held)}");
        CheckReview();
        return 0;
    }
}
