using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 도시부 간선도로, chapter 12. The segments of one route and direction give one grade.
public sealed class ArterialTable : FacilityTable
{
    private const string Junction = "신호교차로", Crosswalk = "신호횡단보도", Change = "제한속도 변경";
    private static readonly double[] JunctionLimits = [15, 30, 50, 70, 100], CrosswalkLimits = [5, 10, 17, 23, 33];

    internal const string Name = "arterial-table";
    public override string Facility => Name;
    public override string Title => "도시부 간선도로";
    public override string Unit => "구간";
    public override int Lines => 2;
    public override int Limit => 60;
    public override string Hint => "같은 노선·방향의 구간을 모두 합쳐 서비스수준을 냅니다.";
    public override string Form => "arterial.xlsx";
    public override string Sheet => "간선도로";
    public override int FirstRow => 10;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "노선"), ("C7", "방향"), ("O7", "KHCA직진지체(초)"), ("AC7", "조사통행시간(초)")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("구간", 5), ("① 도로 조건", 2), ("② 방향 끝 교차로", 7), ("③ 구간", 3), ("④ 노선 전체", 2)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("route", "노선", 60, "A") with { Shared = true },
        Text("from", "앞 지점", 84, "B") with { Shared = true, Heading = "구간" },
        Fixed("direction", "방향", 38) with { Heading = "구간" },
        Text("to", "뒤 지점", 84, "D") with { Shared = true, Heading = "구간" },
        Number("length", "길이\n(m)", 50, "E", 1, 50000) with { Shared = true },
        Number("limit", "제한속도\n(km/h)", 56, "F", 20, 100),
        Choice("end", "끝 신호", 84, "G", Junction, Crosswalk, Change),
        Number("volume", "직진교통량\n(대/시)", 68, "H", 0, 30000),
        Number("lanes", "직진\n차로수", 46, "I", 1, 10) with { Whole = true },
        Number("heavy", "중차량\n(%)", 48, "J", 0, 100) with { OneDecimal = true },
        Number("cycle", "주기\n(초)", 42, "K", 20, 400),
        Number("green", "직진 녹색\n(초)", 58, "L", 1, 400),
        Number("delay", "직진 지체\n(초/대)", 66, "O", 0, 2000),
        Result("source", "지체 출처", 58),
        Result("signalLos", "신호\nLOS", 46),
        Result("time", "통행시간\n(초)", 56),
        Result("speed", "구간속도\n(km/h)", 58),
        Result("routeSpeed", "평균통행속도\n(km/h)", 78),
        Result("los", "서비스\n수준", 50),
        Number("phf", "PHF", 0, "Z", .25, 1) with { Detail = true },
        Number("approachRatio", "접근로 포화도", 0, "AA", 0, 1) with { Detail = true },
        Number("arrival", "녹색신호 도착률", 0, "AB", 0, 1) with { Detail = true },
        Number("survey", "조사 통행시간 (초)", 0, "AC", 0, 100000) with { Detail = true },
    ];

    private sealed class Segment(TableLine line, string group)
    {
        internal readonly TableLine Line = line;
        internal readonly string Group = group;
        internal bool SurveyOnly, Applies;
        internal double Running, Delay, Ratio, GreenRatio;
        internal string End => Line.T("end");
        internal bool Signal => End != Change;
        internal bool HasSurvey => Line.N("survey") > 0;
        internal bool NoSignalData => !Line.Has("volume") && !Line.Has("lanes") && !Line.Has("cycle") && !Line.Has("green") && !Line.Has("delay");
    }

    protected override void Resolve(TableLine[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var first = lines[i - i % 2];
            var above = i >= 2 ? lines[i - 2] : null;
            var starts = first.Has("route") && !first.Inherited.Contains("route");
            if (!starts && (first.Has("to") || first.Has("length"))) line.Inherit("from", above?.T("to"));
            if (i % 2 == 1) line.Inherit("limit", first.T("limit"));
            else if (!starts && line.Has("length")) line.Inherit("limit", above?.T("limit"));
            if (line.Has("volume"))
                line.Inherit("lanes", i % 2 == 1 ? first.T("lanes") : starts ? null : above?.T("lanes"));
        }
        var routes = Routes(lines, "route", 2);
        var segments = lines.Select((line, i) => new Segment(line, routes[i].Length == 0 ? "" : routes[i] + " " + Arrow(i))).ToArray();
        for (var i = 0; i < lines.Length; i++)
        {
            lines[i].Inherit("route", routes[i]);
            lines[i].Name = $"{routes[i]} {Arrow(i)}".Trim();
            if (routes[i].Length > 0 && (lines[i].Has("length") || lines[i].Has("survey"))) lines[i].Group = lines[i].Name;
            if (lines[i].Has("length") && lines[i].Applied.TryAdd("end", Junction)) lines[i].Defaults.Add("end");
        }
        var groups = segments.Where(segment => segment.Group.Length > 0 && (segment.Line.Has("length") || segment.Line.Has("survey")))
            .GroupBy(segment => segment.Group, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            Check(segment, i % 2 == 0, groups.GetValueOrDefault(segment.Group) ?? []);
            if (segment.Applies) Measure(segment);
        }
        foreach (var group in segments.Where(segment => segment.Applies || segment.Line.Error.Length > 0)
            .GroupBy(segment => segment.Group, StringComparer.OrdinalIgnoreCase)) Grade(group.ToArray());
    }

    private static void Check(Segment segment, bool forward, Segment[] group)
    {
        var line = segment.Line;
        var surveys = group.Count(other => other.HasSurvey);
        var entered = group.Any(other => !other.NoSignalData || other.HasSurvey);
        if (!line.Has("length"))
        {
            if (line.Has("volume") || line.Has("delay") || segment.HasSurvey) line.Fail("길이를 넣으세요.", "length");
            return;
        }
        if (line.Has("delay")) line.Unused.UnionWith(["volume", "lanes", "heavy", "cycle", "green"]);
        if (!segment.Signal) line.Unused.UnionWith(["volume", "lanes", "heavy", "cycle", "green", "delay"]);
        if (segment.HasSurvey && surveys > 1 && group.First(other => other.HasSurvey) != segment)
        {
            line.Fail("조사 통행시간은 그 방향의 첫 구간 한 칸에만 넣으세요.", "survey");
            return;
        }
        if (segment.Signal && segment.NoSignalData && surveys == 0)
        {
            if (forward || entered) line.Fail("교통량·신호 또는 직진 지체를 넣으세요.", line.Has("heavy") ? ["volume", "lanes", "cycle", "green"] : ["volume", "lanes", "heavy", "cycle", "green"]);
            else line.Note = "이 방향은 입력이 없습니다.";
            return;
        }
        if (segment.Group.Length == 0) { line.Fail("노선 이름을 넣으세요.", "route"); return; }
        if (!line.Has("limit")) { line.Fail("제한속도를 넣으세요.", "limit"); return; }
        segment.SurveyOnly = segment.Signal && !line.Has("volume") && !line.Has("cycle") && !line.Has("green") && !line.Has("delay") && surveys > 0;
        if (segment.Signal && !line.Has("delay") && !segment.SurveyOnly)
        {
            string[] missing = new[] { "volume", "lanes", "cycle", "green" }.Where(key => !line.Has(key)).ToArray();
            if (missing.Length > 0) { line.Fail("직진 지체 또는 교통량·차로수·주기·녹색을 넣으세요.", line.Has("heavy") ? missing : [.. missing, "heavy"]); return; }
            if (line.N("green") >= line.N("cycle")) { line.Fail("녹색시간은 주기보다 짧아야 합니다.", "green"); return; }
            if (!line.Has("heavy")) { line.Fail("중차량 비율을 넣으세요.", "heavy"); return; }
        }
        // A direction with nothing but speed-change points has no input of its own.
        segment.Applies = segment.Signal || forward || entered || !group.Any(other => other.Signal && other.NoSignalData);
        if (!segment.Applies) line.Note = "이 방향은 입력이 없습니다.";
    }

    private static void Measure(Segment segment)
    {
        var line = segment.Line;
        segment.Running = 3.6 * line.N("length") / line.N("limit");
        var simple = segment.Signal && !line.Has("delay") && !segment.SurveyOnly;
        if (simple) segment.Delay = SimpleDelay(segment);
        else if (segment.Signal) segment.Delay = line.N("delay");
        line.Calculated = true;
        var travel = segment.Running + segment.Delay;
        var shown = !segment.SurveyOnly;
        line.Results["source"] = !shown || !segment.Signal ? None : simple ? "간이" : "입력";
        if (simple || !shown || !segment.Signal) line.Results["delay"] = shown && segment.Signal ? Up(segment.Delay, 1) : None;
        line.Results["signalLos"] = !shown || !segment.Signal ? None
            : Letter(segment.Delay, segment.End == Crosswalk ? CrosswalkLimits : JunctionLimits);
        line.Results["running"] = Up(segment.Running, 1);
        line.Results["time"] = shown ? Up(travel, 1) : None;
        line.Results["speed"] = shown ? Down(3.6 * line.N("length") / travel, 1) : None;
        if (simple)
        {
            line.Results["greenRatio"] = Down(segment.GreenRatio, 2);
            line.Results["saturation"] = Up(segment.Ratio, 2);
        }
        line.AddNote(simple && segment.Ratio > 1, "용량을 넘습니다. 차로 추가나 교통량 분산을 검토하세요.");
        line.AddNote(segment.Signal && line.N("lanes") == 1, "편람은 한 방향 2차로 이상만 다루므로 참고 등급입니다.");
        line.AddNote(segment.End == Junction && segment.Delay > 220, "지체가 220초를 넘습니다(FF). 신호시간 조정을 검토하세요.");
    }

    // Approach delay without a signal analysis: chapter 8 uniform and incremental delay for one through lane group.
    private static double SimpleDelay(Segment segment)
    {
        var line = segment.Line;
        double cycle = line.N("cycle"), lanes = line.N("lanes"), green = Math.Round(line.N("green") - .3, 6);
        var flow = line.N("volume") / line.Default("phf", .9) * (1 + .8 * line.N("heavy") / 100);
        double g = segment.GreenRatio = green / cycle, capacity = 2200 * lanes * g, x = segment.Ratio = flow / capacity;
        var uniform = .5 * cycle * Math.Pow(1 - g, 2) / (1 - Math.Min(1, x) * g);
        var k = 1 - .91 * Math.Pow(Math.Min(1, line.Has("approachRatio") ? line.N("approachRatio") : x), 2.68);
        var incremental = 225 * (x - 1 + Math.Sqrt(Math.Pow(x - 1, 2) + 4 * k * x * lanes / (capacity * .25)));
        double progression = 1;
        if (line.Has("arrival"))
        {
            double arrival = line.N("arrival"), load = x * g, shown = Math.Min((green + .3) / cycle, .999);
            progression = x >= 1 || load * arrival / shown >= 1 ? (1 - arrival) / (1 - shown)
                : (1 - arrival) * (1 - shown + load * (1 - arrival) / (1 - load * arrival / shown)) / (Math.Pow(1 - shown, 2) / (1 - load));
        }
        return Math.Max(0, uniform * (x < 1 ? progression : 1 - (1 - progression) * x) + incremental);
    }

    private static void Grade(Segment[] group)
    {
        var measured = group.Where(segment => segment.Applies).ToArray();
        if (measured.Length == 0) return;
        double length = measured.Sum(segment => segment.Line.N("length")), running = measured.Sum(segment => segment.Running);
        double survey = measured.Sum(segment => segment.Line.N("survey")), delay = measured.Sum(segment => segment.Delay);
        int junctions = measured.Count(segment => segment.End == Junction), crosswalks = measured.Count(segment => segment.End == Crosswalk);
        var speed = 3.6 * length / (survey > 0 ? survey : running + delay);
        var limits = JunctionLimits.Select((limit, i) => 3.6 * length / (running + junctions * limit + crosswalks * CrosswalkLimits[i])).ToArray();
        var held = group.Any(segment => segment.Line.Error.Length > 0);
        var source = held ? null : Source(measured, survey);
        var doubled = group.Count(segment => segment.HasSurvey) > 1;
        foreach (var segment in measured)
        {
            var line = segment.Line;
            var signalNote = line.Note;
            line.Note = "";
            line.Results["routeLength"] = (length / 1000).ToString("0.###");
            line.Results["routeSpeed"] = held ? None : Down(speed, 1);
            line.Results["los"] = held ? None : Letter(speed, limits, ResultMeasure.HigherInclusive);
            line.Grade = held ? null : line.Results["los"];
            line.Source = source;
            line.KeyMetrics = 3;
            line.Metrics =
            [
                ("평균통행속도", line.Results["routeSpeed"] + (held ? "" : " km/h")), ("전체 길이", $"{length / 1000:0.00#} km"),
                ("신호", $"{junctions + crosswalks}개"), ("순행시간 합", Up(running, 1) + " 초"),
                survey > 0 ? ("조사 통행시간", $"{survey:0.#} 초") : ("신호 지체 합", Up(delay, 1) + " 초"),
            ];
            line.AddNote(held, doubled ? "노선 등급 보류. 조사 통행시간은 첫 구간 한 칸에만 넣으세요." : "노선 등급 보류. 같은 노선의 빈칸을 채우세요.");
            line.AddNote(!held && survey > 0 && Round9(survey) < Round9(running), "조사 통행시간이 순행시간보다 짧습니다. 노선 전체 값인지 확인하세요.");
            line.AddNote(signalNote.Length > 0, signalNote);
            line.AddNote(length < 1500 || junctions + crosswalks < 3, "노선이 1.5km 또는 신호 3개보다 적어 참고 등급입니다.");
            line.AddNote(length >= 1500 && junctions + crosswalks >= 3 && length / (junctions + crosswalks) > 3000, "신호 간격이 3km를 넘습니다. 다차로도로 분석을 검토하세요.");
        }
    }

    public override string Graded => "노선·방향";

    // The whole route in one direction, in the order a vehicle passes it.
    private static ArterialInput Source(Segment[] measured, double survey)
    {
        var back = measured[0].Line.Name.EndsWith('←');
        var lanes = measured.Where(segment => segment.Line.Has("lanes")).Select(segment => (int)segment.Line.N("lanes")).DefaultIfEmpty(2).Min();
        ArterialSegment One(Segment segment)
        {
            string from = segment.Line.T("from"), to = segment.Line.T("to");
            var end = segment.End == Junction ? ArterialEnd.Intersection : segment.End == Crosswalk ? ArterialEnd.Crosswalk : ArterialEnd.SpeedChange;
            return new(back ? to : from, back ? from : to, segment.Line.N("length"), segment.Line.N("limit"), end,
                end == ArterialEnd.SpeedChange || survey > 0 ? null : segment.Delay);
        }
        var segments = (back ? measured.Reverse() : measured).Select(One).ToArray();
        return new()
        {
            Name = measured[0].Line.Name, StartPoint = segments[0].Start, EndPoint = segments[^1].End, Lanes = lanes, Segments = segments,
            Method = survey > 0 ? ArterialMethod.TravelTimeSurvey : ArterialMethod.SignalDelay,
            Samples = survey > 0 ? [new("조사 평균", survey)] : [],
        };
    }

    public override (object Input, object Result)? Detail(TableLine line) => line.Source is ArterialInput input &&
        Try(() => ArterialAnalysis.Calculate(input)) is { } result && result.Los == line.Grade && Down(result.Speed, 1) == line.Results["routeSpeed"]
        ? (input, result) : null;

    // One route in the → direction for an input of the detail page.
    public static TableRow[]? FromDetail(ArterialInput input)
    {
        if (input.Segments.Count is 0 or > 60 || input.Lanes < 2 || input.UnmatchedDelays.Count > 0 || input.Segments.Any(segment => segment.CombineWithNextCrosswalk) ||
            Try(() => ArterialAnalysis.Calculate(input)) is not { } expected) return null;
        var table = new ArterialTable();
        var rows = new List<TableRow>();
        var survey = input.Method == ArterialMethod.TravelTimeSurvey;
        foreach (var segment in input.Segments)
        {
            TableRow row = new(), other = new();
            var first = rows.Count == 0;
            if (first && !table.Put(row, "route", input.Name.Trim().Length > 0 ? input.Name : "간선도로")) return null;
            if (!table.Put(row, "from", first || rows[^2].Text("to") != segment.Start.Trim() ? segment.Start : "") || !table.Put(row, "to", segment.End) ||
                !table.Put(row, "length", segment.Length) || !table.Put(row, "limit", segment.SpeedLimit) ||
                !table.Put(row, "end", segment.EndType switch { ArterialEnd.Crosswalk => Crosswalk, ArterialEnd.SpeedChange => Change, _ => Junction }) ||
                !survey && segment.EndType != ArterialEnd.SpeedChange && !table.Put(row, "delay", segment.Delay ?? 0) ||
                survey && first && !table.Put(row, "survey", expected.TravelTime)) return null;
            rows.AddRange([row, other]);
        }
        var line = table.Analyze(rows)[0];
        return line.Grade == expected.Los && line.Results["routeSpeed"] == Down(expected.Speed, 1) ? rows.ToArray() : null;
    }
}
