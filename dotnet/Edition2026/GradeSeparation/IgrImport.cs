using System.Text.Json;
using J = System.Text.Json.JsonElement;

namespace Khcm.Edition2026.GradeSeparation;

public sealed record ImportResult(GradeProject? Project, IReadOnlyList<string> Reentry);
public enum RightUnit { PerGreenHour, PerClockHour }

public static class IgrImport
{
    // schema 4 does not reliably identify the time basis of right_addition.
    public static ImportResult Read(string path, Preconditions conditions, RightUnit? confirmedUnit = null)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;
            UniqueKeys(root);
            if (root.GetProperty("schema").GetInt32() != 4) throw new InvalidDataException("지원 스키마 4 확인 필요");
            var s = root.GetProperty("calculation_settings");
            var mode = Text(s, "mode");
            var basis = mode switch { "legacy" => "khcm-2013", "auto" => "khcm-2026", "direct" => "manual",
                _ => throw new InvalidDataException("보정 방식") };
            if (Text(root, "calculation_basis") != "intersection-guideline-2025+" + basis)
                throw new InvalidDataException("계산 기준과 보정 방식 불일치");
            var legs = root.GetProperty("active_codes").EnumerateArray().Select(Code).ToArray();
            if (legs.Length != root.GetProperty("intersection_count").GetInt32() || legs.Length is < 3 or > 6 ||
                legs.Distinct().Count() != legs.Length) throw new InvalidDataException("방위 누락 또는 중복");
            var source = "K-GSS " + Text(root, "app_version");
            var cycle = Number(s, "cycle");
            var green = Number(s, "effective_green");
            var right = Number(s, "right_addition");
            var unit = s.TryGetProperty("right_unit", out var u) ? u.GetString() switch
            {
                "vehicles/green-hour/approach" => RightUnit.PerGreenHour,
                "vehicles/hour/approach" => RightUnit.PerClockHour,
                _ => throw new InvalidDataException("우회전 부가용량 단위 확인")
            } : confirmedUnit;
            if (unit is not (RightUnit.PerGreenHour or RightUnit.PerClockHour))
                throw new InvalidDataException("우회전 부가용량의 녹색시간·실시간 단위를 확인하십시오.");
            if (unit == RightUnit.PerClockHour) right = Assumptions.FromHourlyRight(right, cycle, green);
            var settings = new Assumptions(source + " " + unit, cycle, green, green, 1800,
                right, Number(s, "left_per_cycle"), Number(s, "utilization"));
            var arms = new Dictionary<Bearing, Approach>();
            foreach (var a in root.GetProperty("approaches").EnumerateArray())
            {
                var code = Code(a.GetProperty("code"));
                var lanes = a.GetProperty("lanes").GetInt32();
                if (lanes is < 1 or > 12 || !legs.Contains(code) || arms.ContainsKey(code))
                    throw new InvalidDataException($"{code} 방위 중복 또는 차로 수");
                var hv = Check.Number(Number(a, "heavy_percent"), "중차량 비율", true, 100);
                Flow Volume(string turn)
                {
                    if (!a.GetProperty(turn).TryGetInt32(out var q)) throw new InvalidDataException($"{code} {turn} 정수 교통량");
                    return new(q, q * hv / 100);
                }
                var traffic = new Turns(Volume("left"), Volume("through"), Volume("right"));
                var factors = mode == "direct"
                    ? Correction.Direct(Number(a, "direct_turn_factor"), Number(a, "direct_heavy_factor"), Text(s, "direct_source"))
                    : Auto(s, code, source, mode == "legacy");
                arms.Add(code, new(code, lanes, traffic, factors));
            }
            if (arms.Count != legs.Length) throw new InvalidDataException("접근로 필수 행 누락");
            if (s.TryGetProperty("lane_analysis", out var detail) && detail.EnumerateObject().Any())
                throw new InvalidDataException("차로별 상세 입력의 시간과 배분 재확인 필요");
            var use = root.GetProperty("use_signal_review").GetBoolean();
            var plan = root.GetProperty("signal_plan");
            var signal = plan.ValueKind == JsonValueKind.Null && !use ? null : Plan(plan, arms, source);
            var input = new Intersection(legs, legs.Select(code => arms[code]), use ? conditions with { Regular = false } : conditions,
                settings, signal);
            return new(new(input, mode == "legacy"), []);
        }
        catch (Exception e) when (e is JsonException or InvalidDataException or ArgumentException or InvalidOperationException
            or KeyNotFoundException or FormatException or OverflowException or IOException or UnauthorizedAccessException)
        {
            return new(null, [e.Message]);
        }
    }

    private static Correction Auto(J settings, Bearing code, string source, bool legacy)
    {
        if (legacy) return Correction.Automatic(source + " 구판 계수 제외 · 2026 기본 가정");
        var scope = Text(settings, "detail_scope");
        var d = scope switch
        {
            "common" => settings,
            "approach" => settings.GetProperty("approach_conditions").GetProperty(code.ToString()),
            _ => throw new InvalidDataException("보정 범위")
        };
        if (Number(settings, "heavy_equivalent") != 1.8) throw new InvalidDataException("외부 중차량 보정곱과 출처 필요");
        double left = scope == "common" ? Number(d, "left_equivalent") :
            Number(d, "left_angle") >= 120 ? 1 : Text(d, "left_geometry") switch
            {
                "radius" => Correction.ProtectedLeft(Number(d, "radius_m")),
                "opposing" => SignalAnalysis.LeftTurnEquivalent(new() { OpposingLanes = d.GetProperty("opposing_lanes").GetInt32() },
                    d.GetProperty("lane_order").GetInt32()),
                _ => throw new InvalidDataException("좌회전 기하조건")
            };
        var mode = Text(d, "right_turn_mode") switch
        {
            "green" or "right_signal" => RightMode.Green, "red" => RightMode.Red, "mixed" => RightMode.Mixed,
            _ => throw new InvalidDataException("우회전 방식")
        };
        var correction = Correction.Automatic(source, Number(d, "lane_width_m"), Number(d, "grade_percent"),
            left, mode, mode == RightMode.Mixed ? Number(d, "red_right_percent") / 100 : null);
        if (scope == "common" && mode != RightMode.Mixed && Number(d, "right_equivalent") != correction.Right)
            throw new InvalidDataException("외부 우회전 환산계수 확인 필요");
        return correction;
    }

    private static SignalPlan Plan(J plan, Dictionary<Bearing, Approach> arms, string source)
    {
        var phases = plan.GetProperty("phases").EnumerateArray().ToArray();
        var cycle = Number(plan, "cycle");
        if (Math.Abs(phases.Sum(p => Number(p, "green") + Check.Number(Number(p, "other"), "기타시간", true)) - cycle) > 1e-7)
            throw new InvalidDataException("주기와 현시별 시간 합계");
        var groups = new List<LaneGroup>();
        var rows = plan.GetProperty("movements").EnumerateArray().GroupBy(m =>
            (Code: Code(m.GetProperty("approach")), Group: Text(m, "lane_group").Trim()));
        foreach (var group in rows)
        {
            int[]? allowed = null;
            var flows = new List<Movement>();
            foreach (var m in group)
            {
                var ids = m.GetProperty("phases").EnumerateArray().Select(i => checked(i.GetInt32() - 1)).Order().ToArray();
                if (ids.Distinct().Count() != ids.Length || (allowed != null && !allowed.SequenceEqual(ids)))
                    throw new InvalidDataException($"{group.Key} 중복 현시 또는 공용차로 내 현시 불일치");
                allowed = ids;
                var turn = Text(m, "turn") switch
                {
                    "left" => SignalTurn.Left, "through" => SignalTurn.Through, "right" => SignalTurn.Right,
                    _ => throw new InvalidDataException("유턴 또는 미지원 이동류 별도 입력 필요")
                };
                var exit = Code(m.GetProperty("exit_leg"));
                if (exit == group.Key.Code || flows.Any(f => f.To == exit && f.Turn == turn))
                    throw new InvalidDataException("진출 방향 또는 중복 이동류");
                flows.Add(new(group.Key.Code, exit, turn, Check.Number(m.GetProperty("demand").GetInt32(), "이동류 교통량"),
                    Number(m, "saturation"), protectedLeft: turn == SignalTurn.Left));
            }
            groups.Add(new($"{group.Key.Code}/{group.Key.Group}", flows, allowed!));
        }
        foreach (var arm in arms.Values)
        {
            double Q(SignalTurn t) => groups.SelectMany(g => g.Flows).Where(m => m.From == arm.Code && m.Turn == t).Sum(m => m.Q);
            if (Q(SignalTurn.Left) != arm.Traffic.Left.Vehicles || Q(SignalTurn.Through) != arm.Traffic.Through.Vehicles ||
                Q(SignalTurn.Right) != arm.Traffic.Right.Vehicles) throw new InvalidDataException($"{arm.Code} 이동류 합계");
        }
        return new(cycle, phases.Select(p => Number(p, "green")), groups, source,
            plan.GetProperty("confirmed").GetBoolean() ? source + " 동시통행 확인" : null);
    }

    private static Bearing Code(J value) => Enum.GetNames<Bearing>().Contains(value.GetString())
        ? Enum.Parse<Bearing>(value.GetString()!) : throw new InvalidDataException("방위 코드");
    private static string Text(J item, string field) => Check.Source(item.GetProperty(field).GetString()!);
    private static double Number(J item, string field) => item.GetProperty(field).GetDouble() is var x && double.IsFinite(x)
        ? x : throw new InvalidDataException(field);
    private static void UniqueKeys(J item)
    {
        if (item.ValueKind == JsonValueKind.Array) foreach (var v in item.EnumerateArray()) UniqueKeys(v);
        if (item.ValueKind != JsonValueKind.Object) return;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in item.EnumerateObject())
        {
            if (!seen.Add(property.Name)) throw new InvalidDataException($"중복 {property.Name}");
            UniqueKeys(property.Value);
        }
    }
}
