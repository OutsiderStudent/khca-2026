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
            Correction External(J v)
            {
                var total = v.EnumerateArray().Sum(x => x.GetDouble());
                var weighted = v[0].GetDouble() * auto.Left + v[1].GetDouble() + v[2].GetDouble() * auto.Right!.Value;
                return Correction.Direct(auto.Road * total / weighted, 1 / (1 + hv / 100 * (d.N("E_hv") - 1)),
                    current + " 외부 EHV 2.1");
            }
            bool external = d.N("E_hv", 1.8) != 1.8;
            if (external) factor = External(row.Get("volume"));
            arms.Add(new(row.Code(), row.Get("lanes").GetInt32(), Volumes(row.Get("volume"), hv), factor));
            if (d.Get("physical_lanes").ValueKind != JsonValueKind.Array) continue;
            foreach (var lane in d.Get("physical_lanes").EnumerateArray())
            {
                var green = signal.Get("phases").EnumerateArray().Single(x => x.Get("id").ToString() == lane.Get("phase").ToString()).N("effective_s");
                var check = LaneCheck.Calculate(Volumes(lane.Get("volume"), hv), external ? External(lane.Get("volume")) : auto, cycle, green, d.N("phf"));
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
                if (s.Q == 0) Require(s.DisplayP == "—", "무수요 P");
                else Near(s.P, r.N("P"));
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

        foreach (var c in Read("s1").Get("cases").EnumerateArray())
        {
            current = c.Get("id").ToString();

            var a = c.Get("input");
            if (a.Get("movements").ValueKind == JsonValueKind.Array)
            {
                groups += ComplexCase(a, c.Get("expected")).Groups.Length;
                flows += a.Get("movements").GetArrayLength();
                complex++;
            }
            else { lanes += RegularCase(a, c.Get("expected")); regular++; }
        }
        Require((regular, complex, groups, flows) == (87, 18, 75, 177), "S1 집계");
        Console.WriteLine($"S1 일반 {regular}, 상세 차로 {lanes}, 복잡형 {complex} ({groups}군 {flows}이동류), 보류 0");
        CheckReview();
        CheckProjects();
        Near(Detail.DirectionalDemand(44000, .1, .5), 2200);
        Near(Detail.PermissiveEquivalent(0, 2), 1.53);
        Near(Detail.Observed(Straight(400), new Flow(100), Basic, 80, 38, 3, 1, .8).Capacity, 900);
        foreach (var radius in new[] { 13, 16, 19, 20 })
            Near(Correction.ProtectedLeft(radius), Khcm.Edition2026.SignalAnalysis.LeftTurnEquivalent(new() { LeftRadius = radius }, 1));
        var rt = Khcm.Edition2026.SignalRightTurn.EvaluateBetaEmptyRight(80, new(10, 10, 40, 20), 1800);
        Near(rt.Movements[2].Capacity, 1800 / Basic.Right!.Value * .5);
        Near(rt.Movements[0].Capacity, 1800 / Correction.Automatic(current, right: RightMode.Red).Right!.Value / 8);
        foreach (var n in new[] { 5, 6 })
        {
            var legs = new[] { Bearing.SB, Bearing.SWB, Bearing.NWB, Bearing.NB, Bearing.NEB, Bearing.SEB }.Take(n).ToArray();
            Outcome Test(Bearing exit, string? evidence)
            {
                var plan = new SignalPlan(80, [30], [
                    new("A", [new(legs[0], legs[2], null, 100, 1600)], [0]),
                    new("B", [new(legs[1], exit, null, 100, 1600)], [0])], current, evidence, []);
                return Screening.Calculate(new(legs, legs.Select((b,i) => new Approach(b, 1, Straight(i < 2 ? 100 : 0), Basic)), Other, plan: plan));
            }
            Require(Test(legs[^1], current).Value!.Kind == Decision.Deferred, "자동 교차");
            Require(Test(legs[2], null).Value!.Reason.Contains("합류"), "합류 근거");
            Require(Test(legs[2], current).Value!.Kind == Decision.SignalPlan, "합류 검토");
        }
        return 0;
    }
}
