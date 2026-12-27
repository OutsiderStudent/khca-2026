using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 자전거도로 기본구간, chapter 14. The second line of a section holds the opposing direction.
public sealed class BicycleTable : FacilityTable
{
    private const string TwoWay = "양방";
    private static readonly string[] Modes = ["bike", "pmd", "walker"];
    internal const string Name = "bicycle-table";
    public override string Facility => Name;
    public override string Title => "자전거도로";
    public override string Unit => "구간";
    public override int Lines => 2;
    public override int Limit => 50;
    public override string Hint => "첫 구간의 조사 속도가 아래 구간과 반대방향으로 이어집니다.";
    public override string Form => "transit-pedestrian-bicycle.xlsx";
    public override string Sheet => "자전거도로";
    public override int FirstRow => 10;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "구간"), ("B7", "통행방식"), ("D7", "장애물거리"), ("P7", "보행자표준편차")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("구간", 1), ("① 도로 조건", 5), ("② 교통량 (시간당)", 4), ("③ 조사 속도 (km/h)", 6), ("④ 분석 결과", 3)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("name", "구간", 120, "A") with { Shared = true },
        Choice("way", "통행방식", 58, "B", TwoWay, "일방") with { Shared = true },
        Number("width", "노면폭\n(m)", 48, "C", .1, 10) with { Shared = true },
        Number("left", "왼쪽\n장애물(m)", 60, "E", 0, 10) with { Shared = true },
        Number("right", "오른쪽\n장애물(m)", 60, "E", 0, 10) with { Shared = true, Offset = 1 },
        Result("effective", "실질유효폭\n(m)", 66) with { Shared = true },
        Fixed("direction", "방향", 44),
        Number("bike", "일반자전거\n(대)", 66, "H", 0, 9999),
        Number("pmd", "PMD\n(대)", 46, "I", 0, 9999),
        Number("walker", "보행자\n(인)", 46, "J", 0, 9999),
        Number("bikeMean", "자전거\n평균", 46, "K", 1, 25),
        Number("bikeDeviation", "자전거\n편차", 46, "L", 0, 25),
        Number("pmdMean", "PMD\n평균", 46, "M", 1, 25),
        Number("pmdDeviation", "PMD\n편차", 46, "N", 0, 25),
        Number("walkerMean", "보행자\n평균", 46, "O", 1, 25),
        Number("walkerDeviation", "보행자\n편차", 46, "P", 0, 25),
        Result("speed", "통행속도\n(km/h)", 60) with { Shared = true },
        Result("ratio", "통행\n속도비", 50) with { Shared = true },
        Result("los", "서비스\n수준", 50) with { Shared = true },
    ];

    protected override void Resolve(TableLine[] lines)
    {
        for (var i = 0; i < lines.Length; i += 2)
        {
            TableLine line = lines[i], reverse = lines[i + 1];
            var above = i > 0 ? lines[i - 2] : null;
            if (line.Has("width"))
            {
                line.Inherit("way", above?.T("way"));
                foreach (var mode in Modes)
                    foreach (var key in new[] { mode + "Mean", mode + "Deviation" }) line.Inherit(key, above?.T(key));
            }
            foreach (var mode in Modes)
                if (reverse.N(mode) > 0)
                    foreach (var key in new[] { mode + "Mean", mode + "Deviation" }) reverse.Inherit(key, line.T(key));
            reverse.Inherit("way", line.T("way"));
            line.Name = reverse.Name = line.T("name");
            line.Group = reverse.Group = $"{i}";
            if (line.T("way") == "일방")
                reverse.Unused.UnionWith(Modes.SelectMany(mode => new[] { mode, mode + "Mean", mode + "Deviation" }));
            Analyze(line, reverse);
        }
    }

    private static void Analyze(TableLine line, TableLine reverse)
    {
        if (!Modes.Any(line.Has))
        {
            if (line.Applied.Count > 0) line.Needed.UnionWith(new[] { "way", "width", "bike" }.Where(key => !line.Has(key)));
            return;
        }
        if (!line.Has("way")) { line.Fail("통행방식을 고르세요.", "way"); return; }
        if (!line.Has("width")) { line.Fail("노면폭을 넣으세요.", "width"); return; }
        if (line.N("bike") + line.N("pmd") <= 0) { line.Fail("분석방향 자전거 교통량을 넣으세요.", "bike"); return; }
        var both = line.T("way") == TwoWay;
        foreach (var part in both ? new[] { line, reverse } : [line])
        {
            var missing = Modes.Where(mode => part.N(mode) > 0).SelectMany(mode => new[] { mode + "Mean", mode + "Deviation" }).Where(key => !part.Has(key)).ToArray();
            if (missing.Length == 0) continue;
            line.Fail("교통량이 있는 수단의 평균속도와 표준편차를 넣으세요.");
            part.Needed.UnionWith(missing);
            return;
        }
        double Blocked(string key) => line.Has(key) ? Math.Max(.25 - line.N(key), 0) : 0;
        var effective = Round9(line.N("width") - Blocked("left") - Blocked("right"));
        if (both ? effective is < 1.2 or > 3.5 : effective is < .7 or > 2)
        {
            line.Fail("실질유효폭이 편람 범위 밖입니다(양방 1.2~3.5m, 일방 0.7~2.0m).", "width");
            return;
        }
        BicycleFlow[] Flows(TableLine part, bool used) => Modes.Select(mode => used && part.N(mode) > 0
            ? new BicycleFlow(part.N(mode + "Mean"), part.N(mode + "Deviation"), part.N(mode)) : new BicycleFlow(line.N(mode + "Mean"), 0, 0)).ToArray();
        var input = new BicycleInput
        {
            Name = line.T("name"),
            // The obstructed width is already taken off, so rounding cannot move it past the limits.
            TwoWay = both, Width = effective, Forward = Flows(line, true), Reverse = Flows(reverse, both),
        };
        var result = BicycleAnalysis.Calculate(input);
        // The sheet and the exchange file show the width and the obstacles as they were entered.
        var entered = input with
        {
            Width = line.N("width"), LeftObstacleDistance = line.Has("left") ? line.N("left") : null, RightObstacleDistance = line.Has("right") ? line.N("right") : null,
        };
        line.Source = reverse.Source = Try(() => BicycleAnalysis.Calculate(entered)) is { } same && same.Los == result.Los &&
            Round9(same.Speed ?? 0) == Round9(result.Speed ?? 0) && Round9(same.Ratio ?? 0) == Round9(result.Ratio ?? 0) ? (entered, same) : (input, result);
        line.Calculated = reverse.Calculated = true;
        line.Grade = reverse.Grade = result.Los;
        line.Results["effective"] = Down(effective, 2);
        line.Results["speed"] = Down(result.Speed!.Value, 1);
        line.Results["ratio"] = Down(result.Ratio!.Value, 2);
        line.Results["los"] = result.Los;
        line.Metrics = reverse.Metrics = [("통행속도비", line.Results["ratio"]), ("통행속도", line.Results["speed"] + " km/h"), ("실질유효폭", line.Results["effective"] + " m")];
    }

    public override string Graded => Unit;
    public override string[] LineMarks => ["분석", "반대"];
    public override bool NamesLines => false;
    public override (object Input, object Result)? Detail(TableLine line) => line.Source is (BicycleInput input, BicycleResult result) ? (input, result) : null;

    public static TableRow[]? FromDetail(BicycleInput input)
    {
        if (input.Mode != BicycleMode.Basic || input.TimePeriod >= 0 || input.BikeType >= 0 || input.InstallType >= 0 ||
            new[] { input.SegmentName, input.Manager, input.SurveyDate }.Any(text => text.Length > 0) || Try(() => BicycleAnalysis.Calculate(input)) is not { } expected) return null;
        var table = new BicycleTable();
        TableRow row = new(), reverse = new();
        var kept = table.Put(row, "name", input.Name) && table.Put(row, "way", input.TwoWay ? TwoWay : "일방") &&
            table.Put(row, "width", Round9(input.Width + input.LeftClearance + input.RightClearance)) &&
            (input.LeftObstacleDistance is null || table.Put(row, "left", input.LeftObstacleDistance)) &&
            (input.RightObstacleDistance is null || table.Put(row, "right", input.RightObstacleDistance));
        foreach (var (flows, part) in new[] { (input.Forward, row), (input.Reverse, reverse) })
            for (var i = 0; i < Modes.Length && (part == row || input.TwoWay); i++)
                if (flows[i].Volume > 0)
                    kept &= table.Put(part, Modes[i], flows[i].Volume!) && table.Put(part, Modes[i] + "Mean", flows[i].Mean ?? 0) &&
                        table.Put(part, Modes[i] + "Deviation", flows[i].Deviation ?? 0);
        return kept && table.Analyze([row, reverse])[0] is { Calculated: true } line && line.Grade == expected.Los &&
            line.Results["speed"] == Down(expected.Speed ?? 0, 1) && line.Results["ratio"] == Down(expected.Ratio ?? 0, 2) ? [row, reverse] : null;
    }
}

// 자전거도로 신호교차로·도시가로, chapter 14.
public sealed class BicycleStreetTable : FacilityTable
{
    private const string Vehicle = "차량신호", Crossing = "횡단보도신호", NoSignal = "없음";
    private static readonly double[] DelayLimits = [8, 12, 25, 40, 55], SpeedLimits = [12, 10, 8, 7, 6];
    private static readonly string[] Entries = ["bike", "pmd", "cycle", "green", "crossing"];
    public override string Facility => "bicycle-street-table";
    public override string Title => "자전거 신호·도시가로";
    public override string Unit => "구간";
    public override int Lines => 2;
    public override int Limit => 60;
    public override string Hint => "신호교차로 하나만 볼 때는 구간 길이를 비웁니다.";
    public override string Form => "transit-pedestrian-bicycle.xlsx";
    public override string Sheet => "자전거_신호가로";
    public override int FirstRow => 10;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "노선"), ("C7", "방향"), ("J7", "신호유형"), ("M7", "횡단도길이(m)")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("구간", 5), ("① 도로·교통량", 4), ("② 방향 끝 신호", 4), ("③ 신호 결과", 2), ("④ 노선 전체", 2)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("route", "노선", 60, "A") with { Shared = true },
        Text("from", "앞 지점", 84, "B") with { Shared = true, Heading = "구간" },
        Fixed("direction", "방향", 38) with { Heading = "구간" },
        Text("to", "뒤 지점", 84, "D") with { Shared = true, Heading = "구간" },
        Number("length", "길이\n(m)", 48, "E", 1, 50000) with { Shared = true },
        Number("speed", "통행속도\n(km/h)", 58, "F", 1, 40),
        Number("width", "도로 폭\n(m)", 52, "G", .1, 3.5),
        Number("bike", "일반자전거\n(대/시)", 68, "H", 0, 9999),
        Number("pmd", "PMD\n(대/시)", 52, "I", 0, 9999),
        Choice("signal", "신호 유형", 92, "J", Vehicle, Crossing, NoSignal),
        Number("cycle", "주기\n(초)", 48, "K", 1, 300),
        Number("green", "녹색\n(초)", 48, "L", 0, 300),
        Number("crossing", "횡단 길이\n(m)", 60, "M", 0, 200),
        Result("delay", "제어지체\n(초/대)", 60),
        Result("signalLos", "신호\nLOS", 50),
        Result("routeSpeed", "평균통행속도\n(km/h)", 80),
        Result("los", "서비스\n수준", 50),
    ];

    internal override string? OldForm(Func<string, string> title) => title("C7") == "구간·교차로"
        ? "이전 양식의 자전거_신호가로 시트입니다. 새 양식을 내려받아 옮겨 넣으세요." : null;

    protected override void Resolve(TableLine[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var first = lines[i - i % 2];
            var above = i >= 2 ? lines[i - 2] : null;
            var starts = first.Has("route") && !first.Inherited.Contains("route");
            if (!starts && (first.Has("to") || first.Has("length"))) line.Inherit("from", above?.T("to"));
            if (line.Has("length")) line.Inherit("speed", i % 2 == 1 ? first.T("speed") : above?.T("speed"));
            if (i % 2 == 1) line.Inherit("width", first.T("width"));
        }
        var routes = Routes(lines, "route", 2);
        // The ← line ends at the signal where the → line of the previous section ended.
        for (var i = 3; i < lines.Length; i += 2)
            if (lines[i].Has("length") && routes[i].Length > 0 && routes[i] == routes[i - 2]) lines[i].Inherit("signal", lines[i - 3].T("signal"));

        var groups = new string[lines.Length];
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var named = lines[i - i % 2].Has("route");
            var entered = Entries.Any(line.Has);
            groups[i] = !line.Has("length") && !entered ? ""
                : routes[i].Length == 0 || !line.Has("length") && !named ? $"행{i}" : $"{routes[i]} {Arrow(i)}";
        }
        for (var i = 0; i < lines.Length; i++)
        {
            lines[i].Inherit("route", routes[i]);
            lines[i].Name = $"{routes[i]} {Arrow(i)}".Trim();
            if (groups[i].Length > 0) lines[i].Group = groups[i];
        }
        foreach (var group in Enumerable.Range(0, lines.Length).Where(i => groups[i].Length > 0)
            .GroupBy(i => groups[i], i => lines[i], StringComparer.OrdinalIgnoreCase)) Analyze(group.ToArray());
    }

    private static void Analyze(TableLine[] group)
    {
        var entered = group.Any(line => Entries.Any(line.Has));
        var signals = group.Any(line => line.Has("length") && line.T("signal") != NoSignal);
        var delays = new Dictionary<TableLine, double>();
        foreach (var line in group)
        {
            var signal = line.T("signal");
            if (signal == NoSignal) line.Unused.UnionWith(["width", .. Entries]);
            if (signal == Vehicle) line.Unused.Add("crossing");
            if (line.Has("length") && !entered && signals) { line.Note = "이 방향은 입력이 없습니다."; continue; }
            Check(line, signal);
            if (line.Error.Length == 0) delays[line] = signal == NoSignal ? 0 : Delay(line, signal);
        }
        double length = delays.Keys.Sum(line => line.N("length"));
        double time = delays.Sum(item => (item.Key.Has("length") ? 3.6 * item.Key.N("length") / item.Key.N("speed") : 0) + item.Value);
        var held = group.Any(line => line.Error.Length > 0);
        var source = Source(delays.Keys.ToArray());
        foreach (var (line, delay) in delays)
        {
            var signal = line.T("signal") != NoSignal;
            var graded = !held && length > 0;
            var speed = graded ? 3.6 * length / time : 0;
            line.Calculated = true;
            line.Source = held ? null : source;
            line.Results["delay"] = signal ? Up(delay, 1) : None;
            line.Results["signalLos"] = signal ? "ABCDEF"[ResultNumber.Band(delay, DelayLimits, ResultMeasure.LowerExclusive)].ToString() : None;
            line.Results["routeSpeed"] = graded ? Down(speed, 1) : None;
            line.Results["los"] = graded ? Letter(speed, SpeedLimits, ResultMeasure.HigherExclusive) : None;
            line.Grade = graded ? line.Results["los"] : length > 0 || !signal ? null : line.Results["signalLos"];
            var signalMetric = ("신호 지체", signal ? $"{line.Results["delay"]} 초 · {line.Results["signalLos"]}" : None);
            line.KeyMetrics = 3;
            line.Metrics = length > 0
                ? [("평균통행속도", graded ? line.Results["routeSpeed"] + " km/h" : None), ("전체 길이", $"{length / 1000:0.00#} km"),
                    ("신호 지체 합", Up(delays.Values.Sum(), 1) + " 초")]
                : [signalMetric];
            var notes = line.Note;
            line.Note = "";
            line.AddNote(held && length > 0, "노선 등급 보류. 같은 노선의 빈칸을 채우세요.");
            line.AddNote(notes.Length > 0, notes);
        }
    }

    private static void Check(TableLine line, string signal)
    {
        if (signal.Length == 0) { line.Fail("신호 유형을 고르세요.", "signal"); return; }
        if (line.Has("length") && !line.Has("speed")) { line.Fail("통행속도를 넣으세요.", "speed"); return; }
        if (signal == NoSignal)
        {
            if (!line.Has("length")) line.Fail("구간 길이를 넣으세요.", "length");
            return;
        }
        var missing = new[] { "cycle", "green" }.Where(key => !line.Has(key)).ToArray();
        if (missing.Length > 0) line.Fail("주기와 녹색시간을 넣으세요.", missing);
        else if (line.N("green") > line.N("cycle")) line.Fail("녹색시간이 주기보다 깁니다.", "green");
        else if (!line.Has("width")) line.Fail("자전거도로 폭을 넣으세요.", "width");
        else if (!line.Has("bike") && !line.Has("pmd")) line.Fail("자전거 교통량을 넣으세요.", "bike");
        else if (signal == Crossing && !line.Has("crossing")) line.Fail("횡단도 길이를 넣으세요.", "crossing");
    }

    // Control delay with the uniform term only. The effective green allows for start-up and, on a crosswalk, for the crossing itself.
    private static double Delay(TableLine line, string signal)
    {
        double bike = line.N("bike"), pmd = line.N("pmd"), volume = bike + pmd, cycle = line.N("cycle"), width = line.N("width");
        var speed = (volume > 0 ? (bike * 18.5 + pmd * 22) / volume : 18.5) / 3.6;
        var green = Math.Max(0, signal == Crossing ? line.N("green") - 2.3 - line.N("crossing") / speed : Math.Round(line.N("green") - .3, 6));
        var widthFactor = width <= 1 ? .8 : width <= 1.5 ? .8 + .07 * (width - 1) / .5 : width <= 2 ? .87 + .05 * (width - 1.5) / .5
            : width < 2.5 ? .92 + .08 * (width - 2) / .5 : 1;
        double ratio = green / cycle, capacity = 3000 * widthFactor * ratio, load = capacity > 0 ? Math.Min(1, volume / capacity) : 1;
        line.AddNote(green <= 0, "건널 수 있는 녹색시간이 없습니다.");
        line.AddNote(volume > capacity, "용량을 넘습니다. 지체는 균일지체만 계산했습니다.");
        return ratio >= 1 ? 0 : .5 * cycle * Math.Pow(1 - ratio, 2) / (1 - ratio * load);
    }

    public override string Graded => "노선·방향";

    // A route needs the length of every section. A signal without a length is analysed by itself.
    private static BicycleInput? Source(TableLine[] group)
    {
        var measured = group.Where(line => line.Has("length")).ToArray();
        if (group.Length == 0 || measured.Length > 0 && measured.Length < group.Length || measured.Length == 0 && group.Length > 1) return null;
        var signals = group.Where(line => line.T("signal") != NoSignal).ToArray();
        var first = signals.FirstOrDefault();
        return new()
        {
            Name = group[0].Name, Mode = measured.Length > 0 ? BicycleMode.Urban : BicycleMode.Signal, TwoWay = false,
            Width = first?.N("width") ?? 1.5, Bikes = first?.N("bike") ?? 0, Pmd = first?.N("pmd") ?? 0,
            Segments = measured.Select(line => new BicycleSegment(line.N("length") / 1000, line.N("speed"))).ToArray(),
            Signals = signals.Select(line => new BicycleSignal(Round9(line.N("green") - (line.T("signal") == Crossing ? 0 : .3)), line.N("cycle"),
                line.T("signal") == Crossing, line.N("crossing"), line.N("width"), line.N("bike"), line.N("pmd"))).ToArray(),
        };
    }

    public override (object Input, object Result)? Detail(TableLine line) => line.Source is BicycleInput input &&
        Try(() => BicycleAnalysis.Calculate(input)) is { } result && result.Los == line.Grade &&
        (input.Mode == BicycleMode.Urban ? Down(result.Speed ?? 0, 1) == line.Results["routeSpeed"] : Up(result.Signals![0].Delay, 1) == line.Results["delay"])
        ? (input, result) : null;

    // Signals of the detail page take the effective green of a vehicle signal. The table takes the green that is shown.
    public static TableRow[]? FromDetail(BicycleInput input)
    {
        if (input.Mode is not (BicycleMode.Signal or BicycleMode.Urban) || input.Signals.Count > 60 || input.Segments.Count > 60 || input.TimePeriod >= 0 ||
            new[] { input.SegmentName, input.Manager, input.SurveyDate }.Any(text => text.Length > 0) || Try(() => BicycleAnalysis.Calculate(input)) is not { } expected) return null;
        var urban = input.Mode == BicycleMode.Urban;
        if (!urban && input.Signals.Count != 1 || urban && input.Signals.Count > input.Segments.Count) return null;
        var table = new BicycleStreetTable();
        var rows = new List<TableRow>();
        for (var i = 0; i < (urban ? input.Segments.Count : 1); i++)
        {
            TableRow row = new(), other = new();
            var signal = i < input.Signals.Count ? input.Signals[i] : null;
            var kept = (i > 0 || table.Put(row, "route", input.Name.Trim().Length > 0 ? input.Name : "자전거도로")) &&
                (!urban || table.Put(row, "length", Round9((input.Segments[i].Length ?? 0) * 1000)) && table.Put(row, "speed", input.Segments[i].Speed ?? 0)) &&
                table.Put(row, "signal", signal is null ? NoSignal : signal.Pedestrian ? Crossing : Vehicle);
            if (signal is not null)
                kept &= table.Put(row, "width", signal.Width ?? input.Width) && table.Put(row, "bike", signal.Bikes ?? input.Bikes) && table.Put(row, "pmd", signal.Pmd ?? input.Pmd) &&
                    table.Put(row, "cycle", signal.Cycle ?? 0) && table.Put(row, "green", Round9((signal.Green ?? 0) + (signal.Pedestrian ? 0 : .3))) &&
                    (!signal.Pedestrian || table.Put(row, "crossing", signal.Crossing ?? 0));
            if (!kept) return null;
            rows.AddRange([row, other]);
        }
        var line = table.Analyze(rows)[0];
        return line.Grade == expected.Los && (urban ? line.Results["routeSpeed"] == Down(expected.Speed ?? 0, 1)
            : line.Results["delay"] == Up(expected.Signals![0].Delay, 1)) ? rows.ToArray() : null;
    }
}
