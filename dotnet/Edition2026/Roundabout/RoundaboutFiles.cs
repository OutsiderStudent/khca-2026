using System.Text.Json;
using System.Globalization;

namespace Khcm.Edition2026;

public static class RoundaboutFiles
{
    internal const string Facility = "roundabout";
    private static readonly JsonSerializerOptions ReadOptions = FacilityProject.WithFileDefaults(
        () => new RoundaboutInput { PeakHourFactor = .95 });
    private const string Header = "2026KHCS-ROUNDABOUT|v1";
    public static bool IsRoundabout(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.IsFacility(path, Facility);
        using var reader = File.OpenText(path);
        return reader.ReadLine()?.Trim() == Header;
    }

    public static RoundaboutInput Read(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.Read<RoundaboutInput>(path, Facility, "회전교차로", ReadOptions);
        using var reader = File.OpenText(path);
        if (reader.ReadLine()?.Trim() != Header) throw new InvalidDataException("공식 2026 KHCS 회전교차로 v1 파일인지 확인하세요.");
        var fields = new Dictionary<string, string>();
        var approaches = new Dictionary<int, RoundaboutApproach>();
        var conflicts = new Dictionary<int, int>();
        var moves = new Dictionary<int, List<RoundaboutMovement>>();
        var geometry = new Dictionary<int, (RoundaboutApproachOperation Operation, bool Splitter)>();
        var lanes = new Dictionary<int, SortedDictionary<int, RoundaboutLane>>();
        static double Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n)
            ? n : throw new InvalidDataException($"공식 회전교차로 파일의 숫자를 확인하세요. ({text})");
        static int Integer(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n :
            throw new InvalidDataException("공식 회전교차로 파일의 차로 또는 접근로 번호를 확인하세요.");
        while (reader.ReadLine() is { } line)
        {
            var columns = line.Split('|');
            switch (columns[0])
            {
                case "AP" when columns.Length >= 7:
                    var index = Integer(columns[1]);
                    if (!approaches.TryAdd(index, new(columns[6], Integer(columns[2]), 1, Number(columns[4]),
                        (RoundaboutBypass)Integer(columns[3]), []) { ApproachWidth = Number(columns[5]) }))
                        throw new InvalidDataException("접근로 번호가 중복됩니다.");
                    break;
                case "APC" when columns.Length >= 3:
                    if (!conflicts.TryAdd(Integer(columns[1]), Integer(columns[2])))
                        throw new InvalidDataException("접근로의 상충지점 자료가 중복됩니다.");
                    break;
                case "MV" when columns.Length >= 6:
                    var from = Integer(columns[1]);
                    if (!moves.TryGetValue(from, out var list)) moves.Add(from, list = []);
                    var volume = string.IsNullOrWhiteSpace(columns[4]) ? 0 : Number(columns[4]);
                    var heavy = columns.Length > 6 && !string.IsNullOrWhiteSpace(columns[6]) ? Number(columns[6]) :
                        string.IsNullOrWhiteSpace(columns[5]) ? 0 : volume * Number(columns[5]);
                    list.Add(new(Integer(columns[2]) - 1, volume - heavy, heavy, Integer(columns[3]) == 1));
                    break;
                case "APX" when columns.Length >= 4:
                    if (!geometry.TryAdd(Integer(columns[1]), ((RoundaboutApproachOperation)Integer(columns[2]), Integer(columns[3]) == 1)))
                        throw new InvalidDataException("접근로 운영 방식이 중복됩니다.");
                    break;
                case "LN" when columns.Length >= 6:
                    var source = Integer(columns[1]);
                    if (!lanes.TryGetValue(source, out var rows)) lanes.Add(source, rows = []);
                    var destinations = columns[5].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(i => Integer(i) - 1).ToArray();
                    if (!rows.TryAdd(Integer(columns[2]), new(Number(columns[3]), Integer(columns[4]) == 1, destinations)))
                        throw new InvalidDataException("접근로의 차로 번호가 중복됩니다.");
                    break;
                case "AP" or "APC" or "APX" or "LN" or "MV":
                    throw new InvalidDataException("공식 회전교차로 파일의 접근로 또는 동선 행을 확인하세요.");
                default:
                    var equals = line.IndexOf('=');
                    if (equals > 0 && !fields.TryAdd(line[..equals], line[(equals + 1)..]))
                        throw new InvalidDataException("공식 회전교차로 파일의 항목이 중복됩니다.");
                    break;
            }
        }
        double Field(string key, double fallback) => fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? Number(value) : fallback;
        var size = (int)Field("LegCount", approaches.Count);
        if (size is < 3 or > 6 || approaches.Count != size || Enumerable.Range(1, size).Any(i => !approaches.ContainsKey(i)) ||
            moves.Keys.Concat(conflicts.Keys).Concat(geometry.Keys).Concat(lanes.Keys).Any(i => i < 1 || i > size))
            throw new InvalidDataException("공식 회전교차로 파일의 접근로를 확인하세요.");
        var form = (RoundaboutForm)Field("RType", 1);
        foreach (var (source, rows) in lanes)
            if (!rows.Keys.SequenceEqual(Enumerable.Range(1, approaches[source].EntryLanes)) ||
                rows.Values.Any(lane => lane.Destinations.Any(destination => destination < 0 || destination >= size || destination == source - 1)))
                throw new InvalidDataException("차로 번호와 진출 접근로를 확인하세요.");
        return new()
        {
            Name = fields.GetValueOrDefault("Name", "회전교차로"), Form = form, Diameter = Field("Diameter", 30),
            CirculatingLanes = fields.TryGetValue("CircLanes", out var circulation) ? Integer(circulation) : null,
            PeakHourFactor = Field("PHF", .95), HeavyEquivalent = Field("Ehv", 1.8), Period = Field("Period", .25),
            Approaches = Enumerable.Range(1, size).Select(i => approaches[i] with
            {
                ConflictLanes = conflicts.GetValueOrDefault(i, form == RoundaboutForm.TwoLanes ? 2 : 1),
                Movements = moves.GetValueOrDefault(i, []),
                Operation = geometry.GetValueOrDefault(i).Operation,
                HasSplitterIsland = geometry.GetValueOrDefault(i, (Operation: RoundaboutApproachOperation.Both, Splitter: true)).Splitter,
                FromName = fields.GetValueOrDefault($"APFrom.{i}", ""),
                ToName = fields.GetValueOrDefault($"APTo.{i}", ""),
                Lanes = lanes.GetValueOrDefault(i)?.Values.ToArray(),
            }).ToArray(),
        };
    }
    public static void Write(string path, RoundaboutInput input) => FacilityProject.Write(path, Facility, input);

    public static string? KhcsNameNotice(RoundaboutInput input)
    {
        if (input.Name != input.Name.Trim() || input.Approaches.Any(approach =>
            approach.Name != approach.Name.TrimEnd() || approach.FromName != approach.FromName.Trim() ||
            approach.ToName != approach.ToName.Trim()))
            return "KHCS 베타에서 재저장하면 명칭의 가장자리 공백 일부가 제거됩니다. 원래 명칭은 .khcm26에 저장할 수 있습니다.";
        return null;
    }

    public static string? KhcsLaneWidthNotice(RoundaboutInput input)
    {
        var changes = new List<string>();
        for (var approach = 0; approach < input.Approaches.Count; approach++)
        {
            var lanes = input.Approaches[approach].Lanes;
            if (lanes is null) continue;
            for (var lane = 0; lane < lanes.Count; lane++)
            {
                var width = lanes[lane].Width;
                if (!double.IsFinite(width) || width <= 0) continue;
                var rounded = Math.Round(width, 1, MidpointRounding.AwayFromZero);
                if (rounded != width)
                    changes.Add(FormattableString.Invariant($"AP{approach + 1} {lane + 1}차로  {width:R} → {rounded:0.00} m"));
            }
        }
        return changes.Count == 0 ? null :
            "KHCS에서 다시 저장하면 다음 차로폭이 소수 첫째 자리로 바뀔 수 있습니다. " +
            "기존 정밀도는 KHCA(.khcm26) 파일에 보존할 수 있습니다.\n" + string.Join("\n", changes);
    }

    public static IReadOnlyList<RoundaboutLane> DefaultLanes(int index, int count, RoundaboutApproach approach)
    {
        if (approach.EntryLanes is < 1 or > 2 || count is < 3 or > 6)
            throw new InvalidDataException("진입 차로수와 접근로 수를 확인하세요.");
        return Enumerable.Range(0, approach.EntryLanes).Select(lane => new RoundaboutLane(3.5, lane == 0,
            Enumerable.Range(0, count).Where(destination =>
            {
                var offset = (destination - index + count) % count;
                return offset != 0 && (approach.Bypass == RoundaboutBypass.None || offset != count - 1) &&
                    (approach.EntryLanes == 1 || (lane == 0 ? offset <= count / 2d : offset >= count / 2d));
            }).ToArray())).ToArray();
    }

    public static string? KhcsDisabledBypassNotice(RoundaboutInput input, string action, Func<int, string>? approachLabel = null)
    {
        var approaches = input.Approaches.Select((road, i) => (Road: road, Number: i + 1))
            .Where(item => item.Road.Bypass == RoundaboutBypass.None && item.Road.Movements.Any(move => move.Bypass))
            .Select(item => item.Number).ToArray();
        var labels = approachLabel is null ? $"접근로 {string.Join(", ", approaches)}"
            : string.Join(", ", approaches.Select(number => approachLabel(number - 1)));
        return approaches.Length == 0 ? null : $"우회로가 꺼진 {labels}에 우회로 교통량이 있어 " +
            $"KHCS {action} 할 수 없습니다. 우회로 행을 지우거나 우회로를 켜세요.";
    }

    public static string? KhcsPhfNotice(RoundaboutInput input) =>
        input.PeakHourFactor is >= .25 and <= 1 ? null :
            "첨두시간계수 (PHF)는 0.25 이상 1 이하여야 합니다. 현재 값으로는 KHCS 파일로 변환할 수 없습니다.";

    public static void WriteOfficial(string path, RoundaboutInput input)
    {
        if (!string.Equals(Path.GetExtension(path), ".khcs", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("KHCS 파일은 .khcs 확장자로 저장하세요.");
        if (KhcsDisabledBypassNotice(input, "변환을") is { } notice)
            throw new InvalidDataException(notice);
        if (KhcsPhfNotice(input) is { } phfNotice)
            throw new InvalidDataException(phfNotice);
        static string Format(FormattableString line) => line.ToString(CultureInfo.InvariantCulture);
        static string SingleLine(string value) => value.Contains('\r') || value.Contains('\n')
            ? throw new InvalidDataException("명칭을 한 줄로 입력하세요.") : value;
        var count = input.Approaches.Count;
        if (count is < 3 or > 6 || !Enum.IsDefined(input.Form))
            throw new InvalidDataException("회전교차로 유형과 접근로 수를 확인하세요.");
        static bool InRange(double number, double min, double max) => double.IsFinite(number) && number >= min && number <= max;
        if (!InRange(input.Diameter, 12, 65) ||
            !InRange(input.HeavyEquivalent, 1, 5) || !InRange(input.Period, .1, 1) ||
            input.CirculatingLanes is < 1 or > 2)
            throw new InvalidDataException("KHCS에서 열 수 있는 내접원 직경은 12~65m, 중차량 환산계수는 1~5입니다. 분석기간(0.1~1시간)과 회전차로수도 확인하세요.");
        var lines = new List<string>
        {
            Header, $"Name={SingleLine(input.Name)}", $"RType={(int)input.Form}", Format($"Diameter={input.Diameter}"),
            $"CircLanes={input.CirculatingLanes ?? (input.Form == RoundaboutForm.TwoLanes ? 2 : 1)}", $"LegCount={count}",
            Format($"PHF={input.PeakHourFactor}"), Format($"Ehv={input.HeavyEquivalent}"), Format($"Period={input.Period}"),
        };
        for (var i = 0; i < count; i++)
        {
            var a = input.Approaches[i];
            var id = i + 1;
            if (a.EntryLanes is < 1 or > 2 || a.ConflictLanes is < 1 or > 2 || !InRange(a.Pedestrians, 0, 9999) ||
                !Enum.IsDefined(a.Operation) || !Enum.IsDefined(a.Bypass))
                throw new InvalidDataException($"접근로 {id}의 진입 차로수와 운영 방식을 확인하세요.");
            if (a.Name.Contains('|'))
                throw new InvalidDataException($"접근로 {id}의 이름에서 KHCS 행 구분 문자인 세로줄(|)을 지우세요.");
            lines.Add(Format($"AP|{id}|{a.EntryLanes}|{(int)a.Bypass}|{a.Pedestrians}|{a.ApproachWidth}|{SingleLine(a.Name)}"));
            lines.Add($"APC|{id}|{a.ConflictLanes}");
            lines.Add($"APX|{id}|{(int)a.Operation}|{(a.HasSplitterIsland ? 1 : 0)}");
            lines.Add($"APFrom.{id}={SingleLine(a.FromName)}");
            lines.Add($"APTo.{id}={SingleLine(a.ToName)}");
            var laneRows = a.Lanes ?? DefaultLanes(i, count, a);
            if (laneRows.Count != a.EntryLanes || laneRows.Any(lane => !double.IsFinite(lane.Width) || lane.Width <= 0 ||
                lane.Destinations.Any(destination =>
                    destination < 0 || destination >= count || destination == i)))
                throw new InvalidDataException($"접근로 {id}의 차로별 진출 접근로를 확인하세요.");
            for (var lane = 0; lane < laneRows.Count; lane++)
            {
                var row = laneRows[lane];
                lines.Add(Format($"LN|{id}|{lane + 1}|{row.Width}|{(row.UTurn ? 1 : 0)}|{string.Join(",", row.Destinations.Select(d => d + 1))}"));
            }
            if (a.Movements.Any(movement => !InRange(movement.Passenger, 0, 99999) || !InRange(movement.Heavy, 0, 99999)) ||
                a.Movements.Select(movement => (movement.Destination, movement.Bypass)).Distinct().Count() != a.Movements.Count)
                throw new InvalidDataException($"접근로 {id}의 중복 동선과 교통량 범위(0~99,999대/시)를 확인하세요.");
            var flows = a.Movements.ToDictionary(movement => (movement.Destination, movement.Bypass));
            for (var step = 0; step < count; step++)
            {
                var destination = (i + step) % count;
                AddMovement(destination, false);
            }
            if (a.Bypass != RoundaboutBypass.None) AddMovement((i + count - 1) % count, true);
            if (flows.Count != 0)
                throw new InvalidDataException($"접근로 {id}의 진출 방향과 우회로 교통량을 확인하세요.");
            void AddMovement(int destination, bool bypass)
            {
                var volume = flows.Remove((destination, bypass), out var move) ? move : new(destination, 0, 0, bypass);
                var total = volume.Passenger + volume.Heavy;
                lines.Add(Format($"MV|{id}|{destination + 1}|{(bypass ? 1 : 0)}|{total}|{(total > 0 ? volume.Heavy / total : 0)}|{volume.Heavy}"));
            }
        }
        FacilityProject.WriteOfficial(path, lines);
    }
}
