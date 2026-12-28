using System.Globalization;

namespace Khcm.Edition2026;

public static class ArterialFiles
{
    internal const string Facility = "urban-arterial";
    private const string OfficialType = "도시및교외간선도로";

    public const string ForwardDirection = "시점 → 종점";
    public const string ReverseDirection = "종점 → 시점";

    public static string OfficialDirection(string direction) =>
        direction is "" or ForwardDirection or ReverseDirection ? direction : ForwardDirection;

    public static bool IsArterial(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.ReadFacility(path) is Facility or ArterialTable.Name;
        using var reader = File.OpenText(path);
        return reader.ReadLine()?.Trim() == "2026KHCS" && reader.ReadLine()?.Trim() == OfficialType;
    }

    public static ArterialInput Read(string path)
    {
        if (HighwayFiles.IsProjectPath(path)) return FacilityProject.Read<ArterialInput>(path, Facility, "도시부 간선도로");
        using var reader = File.OpenText(path);
        if (reader.ReadLine()?.Trim() != "2026KHCS" || reader.ReadLine()?.Trim() != OfficialType)
            throw new InvalidDataException("공식 2026 KHCS 간선도로 파일인지 확인하세요.");
        var values = new Dictionary<string, (string[] Columns, int Position)>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = line.Split('|');
            if (cols.Length < 2 || !values.TryAdd(cols[0], (cols[1..], values.Count)))
                throw new InvalidDataException("공식 간선도로 파일에 잘못되거나 중복된 행이 있습니다.");
        }
        string[] Row(string key, int columns) => values.TryGetValue(key, out var row) && row.Columns.Length >= columns
            ? row.Columns : throw new InvalidDataException($"공식 간선도로 파일의 {key} 행을 확인하세요.");
        string Text(string key) => values.TryGetValue(key, out var row) ? row.Columns[0] : "";
        static double Number(string entry) => double.TryParse(entry, NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.InvariantCulture, out var n) && double.IsFinite(n)
            ? n : throw new InvalidDataException($"공식 간선도로 파일의 숫자를 확인하세요. ({entry})");
        int Count(string key) => int.TryParse(Row(key, 1)[0], NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count <= values.Count
            ? count : throw new InvalidDataException($"공식 간선도로 파일의 {key} 값을 확인하세요.");
        IEnumerable<string[]> OrderedRows(string prefix, int columns) =>
            Enumerable.Range(1, Count(prefix + "수")).Select(i => prefix + i.ToString(CultureInfo.InvariantCulture))
                .Select(key => (Columns: Row(key, columns), values[key].Position))
                .OrderBy(row => row.Position).Select(row => row.Columns);
        var method = Row("산정방법", 1)[0] switch
        {
            "TravelTime" => ArterialMethod.TravelTimeSurvey, "SignalDelay" => ArterialMethod.SignalDelay,
            _ => throw new InvalidDataException("공식 간선도로 파일의 산정방법을 확인하세요."),
        };
        var segments = new List<ArterialSegment>();
        double? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : Number(value);
        var delays = OrderedRows("접근지체", 3)
            .Select(row => new ArterialDelayEntry(row[0], row[1], Optional(row[2]))).ToArray();
        var available = delays.Select((row, index) => (row, index))
            .GroupBy(entry => (entry.row.End, entry.row.EndType))
            .ToDictionary(rows => rows.Key, rows => new Queue<int>(rows.Select(entry => entry.index)));
        var assigned = new HashSet<int>();
        var signalNumber = 0;
        foreach (var row in OrderedRows("소구간", 5))
        {
            var end = row[4] switch
            {
                "신호교차로" => ArterialEnd.Intersection, "신호횡단보도" => ArterialEnd.Crosswalk,
                "제한속도 변경지점" => ArterialEnd.SpeedChange,
                _ => throw new InvalidDataException($"소구간 {segments.Count + 1}의 종점 유형을 확인하세요."),
            };
            double? delay = null;
            int? betaDelayRow = null;
            if (end != ArterialEnd.SpeedChange)
            {
                signalNumber++;
                var index = -1;
                if (available.TryGetValue((row[1], row[4]), out var matching) && matching.TryDequeue(out var exact))
                    index = exact;
                // KHCS names blank endpoints by signal order when it synchronizes its delay grid.
                else if (row[1].Length == 0 &&
                    available.TryGetValue((UnnamedSignal(signalNumber), row[4]), out var fallback) &&
                    fallback.TryPeek(out var candidate) && candidate == signalNumber - 1)
                    index = fallback.Dequeue();
                if (index >= 0)
                {
                    delay = delays[index].Delay;
                    betaDelayRow = index;
                    assigned.Add(index);
                }
            }
            segments.Add(new(row[0], row[1], Number(row[2]), Number(row[3]), end, delay) { BetaDelayRow = betaDelayRow });
        }
        // Keep the file row indexes when positional and name-based assignment can differ.
        var order = segments.Where(segment => segment.IsSignal).Select(segment => segment.BetaDelayRow).ToArray();
        if (order.Length == delays.Length && assigned.Count == delays.Length &&
            order.SequenceEqual(Enumerable.Range(0, order.Length).Select(index => (int?)index)))
        {
            for (var i = 0; i < segments.Count; i++)
                if (segments[i].BetaDelayRow.HasValue)
                    segments[i] = segments[i] with { BetaDelayRow = null };
        }
        var samples = OrderedRows("통행시간", 2)
            .Select(row => new ArterialSample(row[0], Optional(row[1]))).ToArray();
        return new()
        {
            Name = Row("간선도로명", 1)[0], Direction = Row("진행방향", 1)[0], Method = method, Segments = segments, Samples = samples,
            StartPoint = Text("시점"), EndPoint = Text("종점"),
            UnmatchedDelays = Enumerable.Range(0, delays.Length).Where(index => !assigned.Contains(index))
                .Select(index => delays[index] with { BetaDelayRow = index }).ToArray(),
        };
    }

    public static void Write(string path, ArterialInput input) => FacilityProject.Write(path, Facility, input);

    public static void WriteOfficial(string path, ArterialInput input)
    {
        if (input.Lanes != 2)
            throw new InvalidDataException("KHCS 간선도로 형식에는 기본차로수 항목이 없습니다. 현재 프로젝트는 .khca26으로 저장하세요.");
        if (!Enum.IsDefined(input.Method)) throw new InvalidDataException("분석 방법을 확인하세요.");
        ArterialAnalysis.ValidateCrosswalkGroups(input.Segments);
        var segments = OfficialSegments(input.Segments);
        static string Field(string value)
        {
            if (value.AsSpan().IndexOfAny('|', '\r', '\n') >= 0)
                throw new InvalidDataException("KHCS 형식으로 내보낼 때는 입력값에서 | 문자와 줄바꿈을 제거하세요.");
            return value;
        }
        static string N(double? number) => number switch
        {
            null => "",
            double value when double.IsFinite(value) => value.ToString("G", CultureInfo.InvariantCulture),
            _ => throw new InvalidDataException("간선도로의 길이, 제한속도와 통행시간을 확인하세요."),
        };
        var lines = new List<string>
        {
            "2026KHCS", OfficialType, $"간선도로명|{Field(input.Name)}", $"시점|{Field(input.StartPoint)}", $"종점|{Field(input.EndPoint)}",
            $"진행방향|{OfficialDirection(Field(input.Direction))}", $"산정방법|{(input.Method == ArterialMethod.TravelTimeSurvey ? "TravelTime" : "SignalDelay")}",
            $"소구간수|{segments.Count}",
        };
        for (var i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            if (!Enum.IsDefined(segment.EndType)) throw new InvalidDataException($"소구간 {i + 1}의 종점 유형을 확인하세요.");
            if (!segment.IsSignal && segment.Delay.HasValue)
                throw new InvalidDataException($"소구간 {i + 1}의 제한속도 변경지점 지체값을 보존하려면 .khca26으로 저장하세요.");
            lines.Add($"소구간{i + 1}|{Field(segment.Start)}|{Field(segment.End)}|{N(segment.Length)}|{N(segment.SpeedLimit)}|{ArterialAnalysis.EndName(segment.EndType)}");
        }
        lines.Add($"통행시간수|{input.Samples.Count}");
        var length = input.Segments.Sum(segment => segment.Length);
        for (var i = 0; i < input.Samples.Count; i++)
        {
            var sample = input.Samples[i];
            var time = ArterialAnalysis.SampleTime(sample, length, i + 1, allowNegativeTime: true);
            lines.Add($"통행시간{i + 1}|{Field(sample.Vehicle)}|{N(time)}");
        }
        var signaled = segments.Where(segment => segment.IsSignal).ToArray();
        var delayRows = OriginalDelayRows(signaled, input.UnmatchedDelays)
            ?? signaled.Select((signal, index) => SignalDelayRow(signal, index, index)).Concat(input.UnmatchedDelays).ToArray();
        lines.Add($"접근지체수|{delayRows.Length}");
        for (var i = 0; i < delayRows.Length; i++)
        {
            var delay = delayRows[i];
            lines.Add($"접근지체{i + 1}|{Field(delay.End)}|{Field(delay.EndType)}|{N(delay.Delay)}");
        }
        FacilityProject.WriteOfficial(path, lines);
    }

    internal static ArterialDelayEntry[]? OriginalDelayRows(IReadOnlyList<ArterialSegment> signals,
        IReadOnlyList<ArterialDelayEntry> unmatched)
    {
        if (signals.Any(signal => signal.BetaDelayRow is null && signal.Delay.HasValue) ||
            unmatched.Any(row => row.BetaDelayRow is null))
            return null;
        var rows = signals.Select((signal, index) => (signal, index))
            .Where(entry => entry.signal.BetaDelayRow.HasValue)
            .Select(entry => SignalDelayRow(entry.signal, entry.index, entry.signal.BetaDelayRow!.Value))
            .Concat(unmatched).OrderBy(row => row.BetaDelayRow).ToArray();
        return rows.Length > 0 && rows.Select(row => row.BetaDelayRow)
            .SequenceEqual(Enumerable.Range(0, rows.Length).Select(index => (int?)index)) ? rows : null;
    }

    private static ArterialDelayEntry SignalDelayRow(ArterialSegment signal, int signalIndex, int rowIndex)
    {
        var name = signal.End.Length == 0 && signalIndex == rowIndex ? UnnamedSignal(rowIndex + 1) : signal.End;
        return new(name, ArterialAnalysis.EndName(signal.EndType), signal.Delay) { BetaDelayRow = rowIndex };
    }

    private static string UnnamedSignal(int index) => $"신호 {index.ToString(CultureInfo.InvariantCulture)}";

    private static IReadOnlyList<ArterialSegment> OfficialSegments(IReadOnlyList<ArterialSegment> source)
    {
        var working = source.ToArray();
        var segments = new List<ArterialSegment>(working.Length);
        for (var i = 0; i < working.Length; i++)
        {
            var row = working[i];
            if (!row.CombineWithNextCrosswalk)
            {
                segments.Add(row);
                continue;
            }

            var next = working[i + 1];
            if (next.SpeedLimit == row.SpeedLimit)
                working[i + 1] = next with { Start = row.Start, Length = row.Length + next.Length };
            else
                segments.Add(row with { EndType = ArterialEnd.SpeedChange, Delay = null, CombineWithNextCrosswalk = false });
        }
        return segments;
    }
}
