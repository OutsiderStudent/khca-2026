using System.Globalization;
using System.Text.Json;
using J = System.Text.Json.JsonElement;

namespace Khcm.Edition2026;

public static class GradeFiles
{
    // 2026년 12월 베타의 "grade-separation" 파일과 구조가 달라 다른 이름을 쓴다.
    internal const string Facility = "grade-separation-review";
    public const string LegacyExtension = ".igr3";

    public static bool IsLegacy(string path) => Path.GetExtension(path).Equals(LegacyExtension, StringComparison.OrdinalIgnoreCase);

    public static bool IsGrade(string path) =>
        IsLegacy(path) || HighwayFiles.IsProjectPath(path) && FacilityProject.IsFacility(path, Facility);

    public static GradeInput Read(string path)
    {
        if (IsLegacy(path)) return ReadLegacy(path);
        if (!HighwayFiles.IsProjectPath(path)) throw new InvalidDataException("입체화검토 파일(.khca26, .igr3)을 선택하세요.");
        var input = FacilityProject.Read<GradeInput>(path, Facility, "입체화검토");
        GradeAnalysis.Validate(input);
        return input;
    }

    public static void Write(string path, GradeInput input)
    {
        GradeAnalysis.Validate(input);
        FacilityProject.Write(path, Facility, input);
    }

    // 신호교차로 파일의 방향별 교통량과 중차량을 옮긴다. 편도 차로수는 직진이 허용된 차로 수로 추정한다.
    public static GradeInput ReadSignal(string path, GradeInput? previous = null)
    {
        if (!SignalFiles.IsSignal(path)) throw new InvalidDataException("신호교차로 분석 파일(.khca26, .khcs)을 선택하세요.");
        return FromSignal(SignalFiles.ReadForAnalysis(path), path, previous);
    }

    internal static GradeInput FromSignal(SignalInput signal, string path, GradeInput? previous = null)
    {
        if (signal.Approaches.Count is < GradeAnalysis.MinimumLegs or > GradeAnalysis.MaximumLegs)
            throw new InvalidDataException("3지부터 6지까지의 신호교차로 파일을 선택하세요.");
        var approaches = signal.Approaches.Select(source =>
        {
            var direction = DirectionOf(source.Direction);
            var left = source.Left.Total + source.UTurn.Total + (source.BranchDemand?.Left.Total ?? 0);
            var right = source.Right.Total + (source.BranchDemand?.Right.Total ?? 0);
            SignalVolume[] volumes = [source.Left, source.UTurn, source.Through, source.Right,
                source.BranchDemand?.Left ?? new(), source.BranchDemand?.Right ?? new()];
            var total = volumes.Sum(volume => volume.Total);
            var through = source.Lanes.Count(lane => lane.Turns.HasFlag(SignalTurn.Through));
            var old = previous?.Approaches.FirstOrDefault(approach => approach.Direction == direction);
            return (old ?? new()) with
            {
                Direction = direction,
                Lanes = Math.Clamp(through > 0 ? through : source.Lanes.Count, 1, 12),
                Left = Math.Round(left, MidpointRounding.AwayFromZero),
                Through = Math.Round(source.Through.Total, MidpointRounding.AwayFromZero),
                Right = Math.Round(right, MidpointRounding.AwayFromZero),
                HeavyPercent = total == 0 ? 0 : Math.Round(volumes.Sum(volume => volume.Heavy + volume.Buses) / total * 100, 1,
                    MidpointRounding.AwayFromZero),
                LaneLayout = string.Join(" | ", source.Lanes.Select(lane => SignalAnalysis.TurnName(lane.Turns))),
            };
        }).OrderBy(approach => approach.Direction).ToArray();
        if (approaches.Select(approach => approach.Direction).Distinct().Count() != approaches.Length)
            throw new InvalidDataException("45° 간격의 같은 방향에 접근로가 두 개 있습니다. 직접 입력을 사용하세요.");

        SignalResult? result = null;
        try { result = SignalAnalysis.Calculate(signal); }
        catch (Exception error) when (error is InvalidDataException or ArgumentException or InvalidOperationException) { }
        var input = (previous ?? new()) with
        {
            Approaches = approaches, CommonHeavy = false,
            Source = new()
            {
                FileName = Path.GetFileName(path), Path = Path.GetFullPath(path),
                Volume = result?.Volume ?? approaches.Sum(approach => approach.Total), Delay = result?.Delay, Los = result?.Los,
            },
        };
        var sameLegs = previous is { RoadsChosen: true } && previous.Approaches.Select(approach => approach.Direction).Order()
            .SequenceEqual(approaches.Select(approach => approach.Direction));
        return sameLegs ? input : GradeAnalysis.RecommendRoads(input);
    }

    private static GradeDirection DirectionOf(SignalDirection direction) => direction switch
    {
        SignalDirection.Southbound => GradeDirection.SB, SignalDirection.Westbound => GradeDirection.WB,
        SignalDirection.Northbound => GradeDirection.NB, SignalDirection.Eastbound => GradeDirection.EB,
        SignalDirection.ExitClock1 or SignalDirection.ExitClock2 => GradeDirection.SWB,
        SignalDirection.ExitClock4 or SignalDirection.ExitClock5 => GradeDirection.NWB,
        SignalDirection.ExitClock7 or SignalDirection.ExitClock8 => GradeDirection.NEB,
        _ => GradeDirection.SEB,
    };

    // K-GSS 파일 (schema 1~4). 2013년 식으로 저장된 계수는 쓰지 않고 2026 편람의 기본 조건으로 다시 계산한다.
    private static GradeInput ReadLegacy(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            var schema = root.TryGetProperty("schema", out var version) ? version.GetInt32() : 1;
            if (schema is < 1 or > 4) throw new InvalidDataException("지원하지 않는 버전의 입체화검토 파일입니다.");
            var codes = root.GetProperty("active_codes").EnumerateArray().Select(Code).ToArray();
            J? settings = root.TryGetProperty("calculation_settings", out var current) && current.ValueKind == JsonValueKind.Object
                ? current : null;
            J? old = settings is null && root.TryGetProperty("assumptions", out var first) && first.ValueKind == JsonValueKind.Object
                ? first : null;
            double Setting(string name, string oldName, double fallback) =>
                Number(settings, name) ?? Number(old, oldName) ?? fallback;
            var mode = Text(settings, "mode") ?? "auto";
            var converted = schema < 3 && mode == "auto" || mode == "legacy";
            var direct = mode == "direct";

            var items = root.GetProperty("approaches").EnumerateArray().ToArray();
            var approaches = codes.Select(code =>
            {
                var item = items.FirstOrDefault(row => row.GetProperty("code").GetString() == code.ToString());
                if (item.ValueKind != JsonValueKind.Object) return new GradeApproach { Direction = code };
                J? stored = settings?.TryGetProperty("direct_factors", out var factors) == true &&
                    factors.ValueKind == JsonValueKind.Object && factors.TryGetProperty(code.ToString(), out var pair) ? pair : null;
                return new GradeApproach
                {
                    Direction = code, Lanes = (int)(Number(item, "lanes") ?? 2),
                    Left = Number(item, "left") ?? 0, Through = Number(item, "through") ?? 0, Right = Number(item, "right") ?? 0,
                    HeavyPercent = Number(item, "heavy_percent") ?? 0,
                    DirectRoadFactor = direct ? Number(item, "direct_turn_factor") ?? Number(stored, "turn") ?? .85 : null,
                    DirectHeavyFactor = direct ? Number(item, "direct_heavy_factor") ?? Number(stored, "heavy") ?? .85 : null,
                };
            }).OrderBy(approach => approach.Direction).ToArray();

            var separate = !converted && !direct && Text(settings, "detail_scope") == "approach";
            var common = new GradeConditions();
            double? left = null, right = null;
            if (!converted && !direct && !separate)
            {
                left = Number(settings, "left_equivalent");
                right = Number(settings, "right_equivalent");
                common = Conditions(settings, common);
                // 공통 설정은 환산계수 값만 저장했다. 표 8-14의 값이면 같은 조건으로 바꾼다.
                var lanes = left switch { 1.11 => 1, 1.08 or null => 2, 1.05 => 3, 1d => 4, _ => 0 };
                if (lanes > 0) { common = common with { OpposingLanes = lanes, LaneOrder = 1 }; left = null; }
                if (right is null || common.RightTurn == GradeRightTurn.Mixed || Math.Abs(right.Value - common.RightEquivalent) < 1e-9) right = null;
            }
            if (separate)
            {
                J? stored = settings!.Value.TryGetProperty("approach_conditions", out var saved) && saved.ValueKind == JsonValueKind.Object ? saved : null;
                approaches = approaches.Select(approach => stored?.TryGetProperty(approach.Direction.ToString(), out var row) == true
                    ? approach with { Conditions = Conditions(row, new()) } : approach).ToArray();
            }
            var heavy = converted || direct ? 1.8 : Number(settings, "heavy_equivalent") ?? 1.8;
            var input = new GradeInput
            {
                Approaches = approaches,
                CommonHeavy = root.TryGetProperty("same_heavy", out var same) && same.ValueKind is JsonValueKind.True,
                CommonHeavyPercent = Number(root, "global_heavy") ?? 20,
                Settings = new()
                {
                    DirectFactors = direct, SeparateConditions = separate, Common = common,
                    RightLaneCapacity = Setting("right_addition", "", 600), Cycle = Setting("cycle", "", 80),
                    EffectiveGreen = Setting("effective_green", "effective_green_seconds", 36),
                    LeftPerCycle = Setting("left_per_cycle", "left_turn_vehicles_per_cycle", 2),
                    UsePercent = Math.Round(Setting("utilization", "utilization_factor", .9) * 100, 6),
                },
            };
            if (left is not null || right is not null || heavy != 1.8)
            {
                // 편람 표에 없는 환산계수는 같은 결과가 나오도록 보정계수 직접 입력으로 옮긴다.
                input = input with
                {
                    Settings = input.Settings with { DirectFactors = true },
                    Approaches = approaches.Select(approach =>
                    {
                        var conditions = GradeAnalysis.ConditionsOf(input, approach);
                        var (road, _, _) = GradeAnalysis.Factors(input, approach);
                        var movement = approach.Total == 0 ? 1 : approach.Total / (approach.Through +
                            approach.Left * (left ?? conditions.LeftEquivalent) + approach.Right * (right ?? conditions.RightEquivalent));
                        return approach with { DirectRoadFactor = road * movement,
                            DirectHeavyFactor = 1 / (1 + (heavy - 1) * approach.HeavyPercent / 100) };
                    }).ToArray(),
                };
            }
            GradeAnalysis.Validate(input);
            return GradeAnalysis.RecommendRoads(input);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        {
            throw new InvalidDataException("입체화검토 파일(.igr3)의 내용을 읽을 수 없습니다.", error);
        }
    }

    private static GradeConditions Conditions(J? row, GradeConditions value) => value with
    {
        LaneWidth = Number(row, "lane_width_m") ?? value.LaneWidth,
        Grade = Number(row, "grade_percent") ?? value.Grade,
        LeftCondition = Text(row, "left_geometry") == "radius" ? GradeLeftCondition.Radius : GradeLeftCondition.OpposingLanes,
        LeftRadius = Number(row, "radius_m") ?? value.LeftRadius,
        OpposingLanes = (int)(Number(row, "opposing_lanes") ?? value.OpposingLanes),
        LaneOrder = (int)(Number(row, "lane_order") ?? value.LaneOrder),
        LeftAngle = Number(row, "left_angle") ?? value.LeftAngle,
        RightTurn = Text(row, "right_turn_mode") switch
        {
            "red" => GradeRightTurn.Red, "mixed" => GradeRightTurn.Mixed,
            "right_signal" => GradeRightTurn.RightSignal, _ => GradeRightTurn.Green,
        },
        RedRightPercent = Number(row, "red_right_percent") ?? value.RedRightPercent,
    };

    private static GradeDirection Code(J value) =>
        Enum.TryParse<GradeDirection>(value.GetString(), out var code) && code.ToString() == value.GetString()
            ? code : throw new InvalidDataException("입체화검토 파일의 접근로 방향을 확인하세요.");
    private static double? Number(J? row, string name) => row is { ValueKind: JsonValueKind.Object } item && name.Length > 0 &&
        item.TryGetProperty(name, out var value) ? value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.String => double.Parse(value.GetString()!, CultureInfo.InvariantCulture),
            _ => null,
        } : null;
    private static string? Text(J? row, string name) => row is { ValueKind: JsonValueKind.Object } item &&
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
