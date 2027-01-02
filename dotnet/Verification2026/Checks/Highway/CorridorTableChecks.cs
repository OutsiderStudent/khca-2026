using System.Globalization;
using Khcm.Edition2026;

// The table of 고속도로 종합분석. It has no Excel form, so its figures are held against the tables of the chapters it uses.
internal static partial class FacilityTableChecks
{
    private static readonly CorridorTable Corridor = new();

    private static TableRow[] CorridorRows(params string[] lines) => lines.Select(text =>
    {
        var row = new TableRow();
        foreach (var cell in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = cell.Split('=');
            Require(Corridor.Column(parts[0]).Normalize(parts[1], out var value), Corridor, "대조 자료 " + cell);
            row[parts[0]] = value;
        }
        return row;
    }).ToArray();

    private static string Levels(IEnumerable<TableLine> lines) => string.Join(" ", lines.Select(line => line.Results.GetValueOrDefault("los")));

    internal static void RunCorridor()
    {
        var culture = CultureInfo.CurrentCulture;
        var folder = Directory.CreateTempSubdirectory("khca-corridor-table-");
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Require(Corridor.Groups.Sum(group => group.Item2) == Corridor.Columns.Count(column => !column.Detail) &&
                Corridor.Columns.Select(column => column.Key).Distinct().Count() == Corridor.Columns.Count, Corridor, "열 구성");
            CheckLimits(Corridor);
            CheckHandbook();
            var rows = CorridorRows("route=가선;type=기본구간;region=지방;length=2000;speed=100;lanes=3;main=4150;middle=9", "type=분류;rampLanes=1;rampSpeed=50;aux=180;exit=420",
                "type=기본구간;length=650", "type=합류;aux=250;entry=760", "type=기본구간;length=1800", "type=엇갈림;length=520;rampLanes=1;entry=210;exit=640", "type=기본구간;length=2100",
                "route=나선;type=기본구간;region=도시;length=900;speed=120;lanes=2;main=1500;middle=5");
            CheckEditing(Corridor, rows);
            CheckSources(rows);
            CheckRoute(rows);
            CheckArrange(rows);
            CheckMembership();
            CheckTypedVolumes();
            CheckKept();
            CheckBottleneck();
            var project = Path.Combine(folder.FullName, "corridor.khca26");
            FacilityTableProject.Save(project, (Corridor, rows));
            Require(FacilityTableProject.IsTable(project, Corridor) && CorridorFiles.IsCorridor(project) &&
                FacilityTableProject.Open(project, Corridor)[0].Zip(rows).All(pair => pair.First.OrderBy(cell => cell.Key).SequenceEqual(pair.Second.OrderBy(cell => cell.Key))), Corridor, "저장 후 열기");
            CorridorFiles.Write(project, CorridorExamples.Load(2));
            Require(!FacilityTableProject.IsTable(project, Corridor) && CorridorFiles.IsCorridor(project), Corridor, "상세 입력 파일 구분");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            folder.Delete(true);
        }
    }

    // The examples of chapter 5. Example 2 is entered without the printed results of its sections.
    private static void CheckHandbook()
    {
        // The design examples ask for the lanes of a target level, which the table does not answer. Their roads and volumes open in it.
        Require(Enumerable.Range(1, 3).All(n => CorridorTable.FromDetail(CorridorExamples.Load(n)) is null), Corridor, "상세 입력에만 있는 편람 예제");
        foreach (var n in new[] { 1, 3 })
        {
            var road = CorridorExamples.Load(n) with { Mode = CorridorMode.Operation };
            var expected = CorridorAnalysis.Calculate(road);
            var found = Corridor.Analyze(CorridorTable.FromDetail(road) ?? throw new InvalidDataException($"고속도로 종합분석 분석표 · 편람 예제 {n}"));
            Require(Levels(found) == string.Join(" ", expected.Rows.Select(row => row.Los)), Corridor, $"편람 예제 {n}");
            Require(found.Zip(road.Segments).All(pair => pair.First.T("name") == pair.Second.Name && (decimal)pair.First.N("length") == pair.Second.LengthM &&
                (pair.Second.Kind == CorridorKind.RampRamp || (decimal)pair.First.N("main") == pair.Second.Main)), Corridor, $"편람 예제 {n} 입력값");
            // One condition that has no cell keeps the file on the detail page.
            CorridorInput With(int index, Func<CorridorSegment, CorridorSegment> change) => road with { Segments = road.Segments.Select((segment, i) => i == index ? change(segment) : segment).ToArray() };
            foreach (var (name, changed) in new (string, CorridorInput)[]
            {
                ("목표 서비스수준", road with { Target = HighwayServiceLevel.D }), ("설계", road with { Mode = CorridorMode.Design }), ("병목 위치", road with { Bottleneck = 3 }),
                ("첨두 4개 시간대", road with { PeakQuarterRates = [3000, 3100, 3000, 2900] }), ("접속부 본선속도", With(1, segment => segment with { ConnectorMainSpeed = 99 })),
                ("인접 연결로 교통량", With(1, segment => segment with { NeighborDemand = 200 })), ("인접 연결로", With(1, segment => segment with { NeighborDistance = 400, NeighborDemand = 200 })),
                ("기본구간에 남은 유입", With(0, segment => segment with { Entry = 100 })), ("분류 실질 용량", With(5, segment => segment with { EffectiveExitRampCapacity = 1000 })),
                ("역류 용량", With(5, segment => segment with { EffectiveExitRampCapacity = 1000, SpillbackNodeCapacity = 4000 })), ("본선 용량", With(0, segment => segment with { MainCapacity = 6000 })),
                ("표 범위를 넘는 교통량", With(0, segment => segment with { Main = 25000 })),
            })
                Require(CorridorTable.FromDetail(changed) is null, Corridor, $"편람 예제 {n} 상세 입력 유지 · {name}");
        }
        var example = CorridorExamples.Load(2);
        var input = example with { Segments = example.Segments.Select(segment => segment with { IndependentDensity = null, IndependentLos = null, WaveDensity = null, DischargeDensity = null }).ToArray() };
        var lines = Corridor.Analyze(CorridorTable.FromDetail(input) ?? throw new InvalidDataException("고속도로 종합분석 분석표 · 편람 예제 2 도로 조건"));
        foreach (var (n, levels, notice) in new[] { (1, "C C C B C C C", "서비스수준 C"), (2, "E E E F F F E", "6번이 병목"), (3, "C C C B B C C C C", "서비스수준 C") })
        {
            var opened = TableExample.Corridor(n);
            Require(Levels(Corridor.Analyze(opened.Tables[0])) == levels && opened.Notice.Contains(notice), Corridor, $"편람 예제 {n} 메뉴 · {opened.Notice}");
        }
        Require(Levels(lines) == "E E E F F F E" && lines[0].Grade == "F" && lines[0].Metrics.Contains(("병목", "6번")), Corridor, "편람 예제 2 " + Levels(lines));
    }

    // Each section has the figures of the table of its own chapter, and an analysed section comes over with its result.
    private static void CheckSources(TableRow[] rows)
    {
        var lines = Corridor.Analyze(rows);
        Require(lines.All(line => line.Calculated), Corridor, "대조 구간 계산");

        var section = new SectionAnalysis(new SectionRow
        {
            [SectionField.Road] = "고속국도", [SectionField.Area] = "지방", [SectionField.Flow] = "연속류", [SectionField.Lanes] = "6", [SectionField.Design] = "100",
            [SectionField.Hour] = "4150", [SectionField.Middle] = "9",
        }, null, SectionLayout.Freeway);
        var basic = Taken(CorridorTable.FromSection(section))[0];
        basic["length"] = "2000";
        Require(section.Result!.Los == lines[0].T("ownLos") || section.Result.Los == lines[0].Results["ownLos"], Corridor, "기본구간 등급");
        Require(Corridor.Analyze([basic])[0].Results["ownDensity"] == lines[0].Results["ownDensity"], Corridor, "기본구간 가져오기");

        TableRow[] points =
        [
            new() { ["ic"] = "가IC", ["region"] = "지방", ["speed"] = "100", ["type"] = ConnectorTable.Diverge, ["direction"] = "→", ["lanes"] = "3", ["rampLanes"] = "1", ["rampSpeed"] = "50", ["length"] = "180", ["main"] = "4150", ["ramp"] = "420", ["middle"] = "9" },
            new() { ["type"] = ConnectorTable.Merge, ["direction"] = "→", ["rampLanes"] = "1", ["length"] = "250", ["ramp"] = "760", ["middle"] = "9", ["distance"] = "850" },
        ];
        var connector = new ConnectorTable().Analyze(points);
        Require(connector.All(line => line.Calculated), Corridor, "접속부 대조 계산");
        foreach (var (line, point) in new[] { (lines[1], connector[0]), (lines[3], connector[1]) })
            Require(line.Results["ownLos"] == point.Grade && line.Results["ownDensity"] == point.Results["density"], Corridor, $"접속부 {line.Results["ownDensity"]} / {point.Results["density"]}");
        var taken = Corridor.Analyze(Taken(CorridorTable.FromPoints(connector)));
        Require(taken.Length == 3 && taken[1].T("type") == CorridorTable.Basic && taken[1].T("length") == "650" && taken[0].Results["ownLos"] == connector[0].Grade && taken[2].Results["ownLos"] == connector[1].Grade, Corridor, "접속부 가져오기");

        var row = new TableRow
        {
            ["region"] = "지방", ["shape"] = WeavingTable.MainRamp, ["up"] = "3", ["down"] = "3", ["rampIn"] = "1", ["rampOut"] = "1", ["speed"] = "100", ["length"] = "520",
            ["main"] = "3850", ["exit"] = "600", ["entry"] = "170", ["through"] = "40", ["middle"] = "9",
        };
        var weaving = new WeavingTable().Analyze([row])[0];
        var brought = Taken(CorridorTable.FromWeaving(weaving))[0];
        var shown = Corridor.Analyze([brought])[0];
        Require(weaving.Calculated && shown.T("main") == "4450" && shown.T("entry") == "210" && shown.T("exit") == "640" && shown.Results["ownLos"] == weaving.Grade &&
            shown.Results["ownDensity"] == weaving.Results["density"] && shown.Results["ratio"] == weaving.Results["ratio"], Corridor, "엇갈림 가져오기");

        // Values that the sections above give are left out, and one that differs stays with a note.
        var joined = CorridorTable.Continue([], [basic, .. Taken(CorridorTable.FromPoints(connector))]);
        Require(!joined[1].Has("main") && !joined[1].Has("lanes") && !joined[3].Has("main") && Levels(Corridor.Analyze(joined)) == Levels(lines.Take(4)), Corridor, "이어지는 값");
        points[0]["main"] = "3900";
        var broken = CorridorTable.Continue([], [basic, .. Taken(CorridorTable.FromPoints(new ConnectorTable().Analyze(points)))]);
        Require(broken[1].Text("main") == "3900" && Corridor.Analyze(broken)[1].Note.Contains("앞 소구간에서 나오는 4,150대/시", StringComparison.Ordinal), Corridor, "이어지지 않는 교통량");
    }

    // Blocks on the drawing: every order keeps the roads of the sections and carries the volume from the start of the route.
    private static void CheckArrange(TableRow[] source)
    {
        var route = Enumerable.Range(0, 7).ToArray();
        var before = Corridor.Analyze(source);
        for (var from = 0; from < 7; from++)
            for (var gap = 0; gap <= 7; gap++)
            {
                var rows = CorridorTable.Arrange(source, route, from, "", gap);
                var lines = Corridor.Analyze(rows);
                var order = route.Where(i => i != from).ToList();
                order.Insert(gap > from ? gap - 1 : gap, from);
                Corridor.Validate(rows);
                Require(rows.Length == source.Length && rows[7].SequenceEqual(source[7]) && lines.Take(7).All(line => line.Name == before[0].Name), Corridor, $"블록 {from + 1}→{gap} 노선");
                var volume = 4150d;
                for (var i = 0; i < 7; i++)
                {
                    var (line, old) = (lines[i], before[order[i]]);
                    Require(new[] { "type", "length", "region", "speed", "lanes", "rampLanes", "rampSpeed", "aux", "entry", "exit", "middle", "phf" }.All(key =>
                        line.Unused.Contains(key) || line.T(key) == old.T(key)) && Math.Abs(line.N("main") - volume) < .01, Corridor, $"블록 {from + 1}→{gap} 뒤 {i + 1}번 {line.T("main")}/{volume}");
                    volume += (line.Unused.Contains("entry") ? 0 : line.N("entry")) - (line.Unused.Contains("exit") ? 0 : line.N("exit"));
                }
            }
        for (var gap = 0; gap <= 7; gap++)
        {
            var rows = CorridorTable.Arrange(source, route, -1, CorridorTable.Basic, gap);
            var lines = Corridor.Analyze(rows);
            Require(rows.Length == source.Length + 1 && lines.Take(8).All(line => line.Name == before[0].Name) && lines[8].Name == before[7].Name && lines[gap].T("type") == CorridorTable.Basic &&
                lines[gap].Needed.SetEquals(["length"]) && lines[0].T("main") == "4150" && rows.Count(row => row.Has("main")) == 2, Corridor, $"새 블록 {gap}");
        }
        Require(CorridorTable.Arrange([new()], [], -1, CorridorTable.Merge, 0) is [var only] && only.Text("type") == CorridorTable.Merge, Corridor, "첫 블록");
        // The same road in the other direction is another route.
        var ways = Corridor.Analyze(CorridorRows("route=가선;direction=상행;type=기본구간", "type=기본구간", "direction=하행;type=기본구간", "route=나선;type=기본구간"));
        Require(string.Join("|", ways.Select(line => line.Name)) == "가선 상행|가선 상행|가선 하행|나선", Corridor, "상행과 하행 " + string.Join("|", ways.Select(line => line.Name)));
    }

    private static void CheckRoute(TableRow[] source)
    {
        TableRow[] Copy() => source.Select(row => new TableRow(row)).ToArray();
        var lines = Corridor.Analyze(source);
        Require(lines[2].T("main") == "3730" && lines[4].T("main") == "4490" && lines[6].T("main") == "4060" && lines[6].T("lanes") == "3", Corridor, "본선 교통량 이어받기");
        Require(lines[..7].All(line => line.Grade == lines[..7].Max(item => item.Results["los"])) && lines[7].Grade == lines[7].Results["los"], Corridor, "노선별 등급");
        // One missing value holds the level of its route only.
        var held = Copy();
        held[4].Remove("length");
        var waiting = Corridor.Analyze(held);
        Require(waiting[4].Error.Length > 0 && waiting[..7].All(line => line.Grade is null) && waiting[7].Grade is not null, Corridor, "노선 등급 보류");
        // The congestion of a bottleneck reaches the sections above it unless it is turned off.
        var jammed = CorridorRows("route=다선;type=기본구간;region=지방;length=3000;speed=100;lanes=3;main=5050;middle=6;phf=0.95", "type=합류;rampLanes=1;rampSpeed=60;aux=250;entry=380",
            "type=기본구간;length=1500", "type=분류;aux=250;exit=390", "type=기본구간;length=700", "type=합류;aux=180;entry=1150", "type=기본구간;length=3000");
        var queued = Corridor.Analyze(jammed);
        Require(queued[5].Results["ownLos"] == "F" && queued[4].Queue > 0 && queued[4].Results["los"] == "F" && queued[4].Results["ownLos"] != "F", Corridor, "혼잡 반영 " + Levels(queued));
        // Two bottlenecks do not meet the method. The note names the row of the table.
        var twice = Corridor.Analyze([.. source, .. jammed.Select(row => new TableRow(row)), .. jammed.Skip(3).Select(row => new TableRow(row))]);
        var refused = twice.FirstOrDefault(line => line.Note.Contains("반영하지 못했습니다", StringComparison.Ordinal));
        Require(refused is not null && refused.Note.Contains("번", StringComparison.Ordinal) && !refused.Note.Contains("소구간 1", StringComparison.Ordinal), Corridor, "두 병목 안내 " + refused?.Note);
        jammed[0]["link"] = "안 함";
        Require(Corridor.Analyze(jammed).All(line => line.Queue == 0 && line.Results["los"] == line.Results["ownLos"]), Corridor, "혼잡 반영 안 함");
    }

    private static TableRow[] Taken(CorridorTable.Import import)
    {
        Require(import.Problem.Length == 0 && import.Rows.Length > 0, Corridor, "가져오기 " + import.Problem);
        return import.Rows;
    }

    private static readonly string[] Conditions = ["type", "length", "region", "speed", "lanes", "rampLanes", "rampSpeed", "aux", "main", "entry", "exit", "phf", "middle", "light", "heavy"];
    private static string Figures(TableLine line) => string.Join("|", new[] { "ratio", "ownDensity", "ownLos", "queue", "density", "los" }.Select(key => line.Results.GetValueOrDefault(key))
        .Concat(Conditions.Select(line.T)).Append($"{line.Capacity:0.######}"));

    // A block moves inside its route, whatever stands between the rows of it.
    private static void CheckMembership()
    {
        const string road = "type=기본구간;region=지방;length=1000;speed=100;lanes=2;phf=1;middle=0;main=";
        foreach (var (name, source, route) in new[]
        {
            ("가·나·가", CorridorRows($"route=가;{road}1000", $"route=나;{road}5000", $"route=가;{road}1100"), new[] { 0, 2 }),
            ("상행·하행 교차", CorridorRows($"route=가;direction=상행;{road}1000", $"direction=하행;{road}5000", $"direction=상행;{road}1100", $"direction=하행;{road}900"), new[] { 0, 2 }),
            ("노선 이름만 되풀이", CorridorRows($"route=가;direction=상행;{road}1000", $"route=가;{road}5000", $"route=가;direction=상행;{road}1100"), new[] { 0, 2 }),
            ("중간 빈 행", CorridorRows($"route=가;{road}1000", "", $"{road}1100", $"route=나;{road}5000"), new[] { 0, 2 }),
            ("이름 없는 노선", CorridorRows($"{road}1000", $"{road}1100", $"route=나;{road}5000", $"{road}4000"), new[] { 0, 1 }),
        })
        {
            var before = Corridor.Analyze(source);
            string Group(TableLine[] lines, int i) => source[i].Count == 0 ? "" : lines[i].Group;
            Require(route.All(i => before[i].Group == before[route[0]].Group) && Enumerable.Range(0, source.Length).Where(i => source[i].Count > 0).Except(route).All(i => before[i].Group != before[route[0]].Group), Corridor, name + " 노선 구분");
            foreach (var (from, gap) in new[] { (1, 0), (0, 2) })
            {
                var rows = CorridorTable.Arrange(source, route, from, "", gap);
                var lines = Corridor.Analyze(rows);
                Corridor.Validate(rows);
                Require(rows.Length == source.Length && Enumerable.Range(0, rows.Length).All(i => Group(lines, i) == Group(before, i)), Corridor, name + " 이동 뒤 소속");
                foreach (var i in Enumerable.Range(0, rows.Length).Except(route))
                    Require(rows[i].OrderBy(cell => cell.Key).SequenceEqual(source[i].OrderBy(cell => cell.Key)) && Figures(lines[i]) == Figures(before[i]), Corridor, name + " 다른 노선");
                Require(lines[route[0]].T("main") == "1100" && lines[route[1]].T("main") == "1000", Corridor, name + " 교통량");
            }
            for (var gap = 0; gap <= route.Length; gap++)
            {
                var rows = CorridorTable.Arrange(source, route, -1, CorridorTable.Basic, gap);
                var lines = Corridor.Analyze(rows);
                var place = gap < route.Length ? route[gap] : route[^1] + 1;
                Require(rows.Length == source.Length + 1 && lines[place].Group == before[route[0]].Group && rows[place].Text("type") == CorridorTable.Basic, Corridor, $"{name} 새 블록 {gap}");
                foreach (var i in Enumerable.Range(0, source.Length).Where(i => source[i].Count > 0))
                    Require(lines[i < place ? i : i + 1].Group == before[i].Group && (route.Contains(i) || Figures(lines[i < place ? i : i + 1]) == Figures(before[i])), Corridor, $"{name} 새 블록 {gap} 뒤 {i + 1}번");
            }
        }
        // A name that ends with a direction, and one that reads like the mark of a road without a name.
        var alike = Corridor.Analyze(CorridorRows($"route=가;direction=상행;{road}1000", $"route=가 상행;{road}5000", $"route=이름 없는 노선;{road}900"));
        Require(alike.Select(line => line.Group).Distinct().Count() == 3 && alike[1].T("main") == "5000" && CorridorTable.RouteKey("가", "상행") == alike[0].Group &&
            CorridorTable.RouteKey(" 가 상행", "") == alike[1].Group && CorridorTable.RouteKey("", "") != alike[2].Group, Corridor, "노선 이름과 방향");
    }

    // A volume that was typed on a section goes with it. The one at the start stays there unless another typed one comes first.
    private static void CheckTypedVolumes()
    {
        const string road = "type=기본구간;length=1000";
        var source = CorridorRows($"route=가;region=지방;speed=100;lanes=2;phf=1;middle=0;main=1000;{road}", $"{road};main=2000", road, $"{road};main=1500", road);
        int[] route = [0, 1, 2, 3, 4];
        string Main(int from, int gap) => string.Join(" ", Corridor.Analyze(CorridorTable.Arrange(source, route, from, "", gap)).Select(line => line.T("main")));
        foreach (var (from, gap, expected) in new[] { (1, 0, "2000 1000 1000 1500 1500"), (3, 0, "1500 1000 2000 2000 2000"), (2, 0, "1000 1000 2000 1500 1500"), (0, 5, "2000 2000 1500 1500 1000"), (1, 5, "1000 1000 1500 1500 2000"), (0, 3, "2000 2000 1000 1500 1500") })
            Require(Main(from, gap) == expected, Corridor, $"직접 넣은 본선 {from + 1}→{gap}: {Main(from, gap)}");
        var added = Corridor.Analyze(CorridorTable.Arrange(source, route, -1, CorridorTable.Basic, 0));
        Require(string.Join(" ", added.Select(line => line.T("main"))) == "1000 1000 2000 2000 1500 1500", Corridor, "맨 앞 새 블록 본선");

        // A collector road at the start has no mainline to give.
        var side = CorridorRows("route=가;type=측도 엇갈림;region=지방;length=500;entry=300;exit=300;middle=5;speed=80;lanes=5;main=9000", "type=기본구간;length=1000;speed=100;lanes=3;main=3000");
        var front = Corridor.Analyze(CorridorTable.Arrange(side, [0, 1], -1, CorridorTable.Basic, 0));
        Require(front[0].T("speed") == "100" && front[0].T("lanes") == "3" && front[0].T("main") == "3000" && front[2].T("main") == "3000" && front[1].T("main") == "9000", Corridor, "측도 앞 새 블록");
        // An empty PHF is that of the region, also below a typed one. No share of light vehicles stays none.
        var mixed = CorridorRows("route=가;type=기본구간;region=도시;length=1000;speed=100;lanes=3;main=3000;middle=5", "type=기본구간;length=1000;phf=1;light=10");
        var turned = Corridor.Analyze(CorridorTable.Arrange(mixed, [0, 1], 1, "", 0));
        Require(turned[0].N("phf") == 1 && turned[1].N("phf") == .9 && turned[0].N("light") == 10 && turned[1].N("light") == 0, Corridor, "이동 뒤 PHF와 소형");
        var full = Enumerable.Range(0, 151).Select(i => CorridorRows(i == 0 ? $"route=가;region=지방;speed=100;lanes=2;phf=1;middle=0;main=1000;{road}" : road)[0]).ToArray();
        foreach (var count in new[] { 149, 150 })
        {
            Corridor.Validate(full[..count]);
            Require(Corridor.Analyze(full[..count]).All(line => line.Calculated && line.T("main") == "1000"), Corridor, $"소구간 {count}개");
        }
        var refused = false;
        try { Corridor.Validate(full); } catch (InvalidDataException) { refused = true; }
        Require(refused, Corridor, "소구간 151개");
    }

    // A section of another tool keeps its figures, or is refused with the reason.
    private static void CheckKept()
    {
        SectionAnalysis Section(params (SectionField Field, string Value)[] more)
        {
            var row = new SectionRow { [SectionField.Road] = "고속국도", [SectionField.Area] = "지방", [SectionField.Flow] = "연속류", [SectionField.Lanes] = "4", [SectionField.Design] = "100",
                [SectionField.Hour] = "4000", [SectionField.Phf] = "1", [SectionField.Middle] = "0" };
            foreach (var (field, value) in more) if (value.Length > 0) row[field] = value; else row.Remove(field);
            return new(row, null, SectionLayout.Freeway);
        }
        foreach (var (name, section) in new[]
        {
            ("기타 보정계수", Section((SectionField.Other, "0.8"))), ("터널", Section((SectionField.Hour, "3000"), (SectionField.Tunnel, "1500"))),
            ("장애물", Section((SectionField.Hour, "3000"), (SectionField.Obstacle, "양쪽"), (SectionField.Clearance, "0.5"), (SectionField.Width, "3.25"))),
            ("소수 교통량", Section((SectionField.Hour, ""), (SectionField.Daily, "31234"), (SectionField.K, "0.1234"), (SectionField.D, "0.567"))),
            ("기본 PHF", Section((SectionField.Hour, "3000"), (SectionField.Phf, ""), (SectionField.Area, "도시"))), ("경사와 구성비", Section((SectionField.Hour, "2500"), (SectionField.Light, "3"), (SectionField.Heavy, "4"), (SectionField.Slope, "4"), (SectionField.SlopeLength, "800"))),
        })
        {
            var expected = section.Result!;
            // Below a row with other shares and a typed PHF.
            var above = CorridorRows("route=가;type=기본구간;region=지방;length=1000;speed=120;lanes=3;main=2000;phf=0.8;middle=12;light=7;heavy=6")[0];
            var row = Taken(CorridorTable.FromSection(section))[0];
            row["length"] = "1000";
            foreach (var line in new[] { Corridor.Analyze([row])[0], Corridor.Analyze([above, .. CorridorTable.Continue([above], [row])])[1] })
                Require(line.Calculated && Math.Abs(line.Capacity * expected.Fhv - expected.Capacity) < 1e-6 && line.Results["ownLos"] == expected.Los && line.N("phf") == (double)section.Applied.Value(SectionField.Phf) &&
                    line.Results["ownDensity"] == (expected.DensityValue is null ? "–" : expected.Display[4]) && Math.Abs(line.N("main") - (double)section.Volume!.Value) < 1e-9, Corridor, "기본구간 가져오기 " + name);
        }
        Require(Math.Round(Section((SectionField.Other, "0.8")).Result!.Capacity) == 3520 && Section((SectionField.Other, "0.8")).Result!.Los == "F", Corridor, "기타 보정계수 기준");
        Require(CorridorTable.FromSection(Section((SectionField.Hour, "25000"))) is { Rows.Length: 0 } large && large.Problem.Contains("본선", StringComparison.Ordinal), Corridor, "범위를 넘는 교통량");

        TableRow Weave(string shape, params (string, string)[] more)
        {
            var row = new TableRow { ["shape"] = shape, ["region"] = "도시", ["length"] = "500", ["entry"] = "800", ["exit"] = "800", ["middle"] = "0" };
            if (shape == WeavingTable.MainRamp) foreach (var (key, value) in new[] { ("up", "3"), ("down", "3"), ("rampIn", "1"), ("rampOut", "1"), ("speed", "100"), ("main", "2400") }) row[key] = value;
            foreach (var (key, value) in more) row[key] = value;
            return row;
        }
        foreach (var (name, source) in new[]
        {
            ("측도 조사속도", Weave(WeavingTable.RampRamp, ("phf", "1"), ("weavingSpeed", "80"))), ("측도", Weave(WeavingTable.RampRamp)),
            ("본선 조사속도", Weave(WeavingTable.MainRamp, ("weavingSpeed", "62"), ("nonweavingSpeed", "85"))), ("본선 기본 PHF", Weave(WeavingTable.MainRamp, ("through", "50"))),
        })
        {
            var expected = new WeavingTable().Analyze([source])[0];
            var above = CorridorRows("route=가;type=기본구간;region=지방;length=1000;speed=120;lanes=3;main=2000;phf=1;middle=12;light=7;heavy=6")[0];
            var row = Taken(CorridorTable.FromWeaving(expected))[0];
            foreach (var line in new[] { Corridor.Analyze([row])[0], Corridor.Analyze([above, .. CorridorTable.Continue([above], [row])])[1] })
                Require(line.Calculated && line.Results["ownLos"] == expected.Grade && line.Results["ownDensity"] == expected.Results["density"] && line.Results["ratio"] == expected.Results["ratio"] &&
                    line.T("phf") == expected.T("phf") && line.T("weavingSpeed") == expected.T("weavingSpeed") && line.T("nonweavingSpeed") == expected.T("nonweavingSpeed"), Corridor, "엇갈림 가져오기 " + name);
        }
        var surveyed = Corridor.Analyze(Taken(CorridorTable.FromWeaving(new WeavingTable().Analyze([Weave(WeavingTable.RampRamp, ("phf", "1"), ("weavingSpeed", "80"))])[0])))[0];
        Require(surveyed.Results["ownDensity"] == "10.0" && surveyed.Results["ownLos"] == "B", Corridor, "측도 조사속도 기준");

        // Ramp conditions of the connector table, and an adjacent ramp that no point of the sheet shows.
        var points = Points("300", ("rampGrade", "4"), ("rampGradeLength", "600"), ("rampMiddle", "20"));
        foreach (var distance in new[] { "150", "300", "499", "500", "501", "900" })
        {
            var expected = new ConnectorTable().Analyze(Points(distance, ("rampGrade", "4"), ("rampGradeLength", "600"), ("rampMiddle", "20")));
            var lines = Corridor.Analyze(CorridorTable.Continue([], Taken(CorridorTable.FromPoints(expected))));
            Require(lines[0].T("phf") == expected[0].T("phf") && lines[0].T("rampGrade") == "4" && lines[^1].T("main") == expected[1].T("main") && (lines[0].N("distance") is > 0 and <= 500) == (double.Parse(distance, CultureInfo.InvariantCulture) <= 500) &&
                (distance == "150" ? lines.Length == 2 : lines.Length == 3 && lines[1].N("length") == double.Parse(distance, CultureInfo.InvariantCulture) - 200), Corridor, $"접속부 가져오기 {distance}m");
        }
        points[0]["distance"] = "300";
        points[0]["adjacent"] = "900";
        var lone = CorridorTable.FromPoints(new ConnectorTable().Analyze([points[0]]));
        Require(lone is { Rows.Length: 0 } && lone.Problem.Contains("인접 연결로", StringComparison.Ordinal), Corridor, "인접 연결로만 넣은 지점");
    }

    private static TableRow[] Points(string distance, params (string Key, string Value)[] first)
    {
        TableRow[] points =
        [
            new() { ["ic"] = "가IC", ["region"] = "도시", ["speed"] = "100", ["type"] = ConnectorTable.Diverge, ["direction"] = "→", ["lanes"] = "3", ["rampLanes"] = "1", ["rampSpeed"] = "50", ["length"] = "180", ["main"] = "4150", ["ramp"] = "420", ["middle"] = "9" },
            new() { ["type"] = ConnectorTable.Merge, ["direction"] = "→", ["rampLanes"] = "1", ["length"] = "250", ["ramp"] = "760", ["middle"] = "9", ["distance"] = distance },
        ];
        foreach (var (key, value) in first) points[0][key] = value;
        return points;
    }

    private static void CheckBottleneck()
    {
        TableLine[] Route(params int[] lanes) => Corridor.Analyze(lanes.Select((count, i) => CorridorRows($"type=기본구간;region=지방;length=10000;speed=100;lanes={count};phf=1;middle=0;main={(i == 0 ? 14000 : 9000)}{(i == 0 ? ";route=가" : "")}")[0]).ToArray());
        var five = Route(5)[0];
        Require(five.Queue > 0 && five.Note.Contains("15분이 한 번뿐인지", StringComparison.Ordinal), Corridor, "편도 5차로 병목 " + five.Note);
        foreach (var lines in new[] { Route(6), Route(6, 5), Route(5, 6) })
            Require(lines[0].Results["ownLos"] == "F" && lines.All(line => line.Queue == 0 && line.Results["queue"] == "–" && line.Results["los"] == line.Results["ownLos"]) &&
                lines[0].Note.Contains("편도 6차로", StringComparison.Ordinal) && lines[0].Note.Contains("반영하지 못했습니다", StringComparison.Ordinal), Corridor, "편도 6차로 병목 " + lines[0].Note);

        // The ramp beside an entrance counts up to 500 m. A section below the bottleneck keeps that condition.
        foreach (var between in new[] { 299, 300, 301 })
        {
            var lines = Corridor.Analyze(CorridorRows("route=가;type=분류;region=지방;speed=100;lanes=3;main=4600;phf=1;middle=0;rampLanes=1;rampSpeed=50;aux=180;exit=900", $"type=기본구간;length={between}", "type=합류;aux=250;entry=700"));
            Require(lines[0].Has("distance") == between <= 300 && lines[2].T("distance") == (between <= 300 ? $"{between + 200}" : ""), Corridor, $"인접 거리 {between + 200}m");
            ConnectorTable table = new();
            TableRow Point(bool paired)
            {
                var row = new TableRow { ["ic"] = "1", ["type"] = ConnectorTable.Merge, ["direction"] = "→", ["region"] = "지방", ["speed"] = "100", ["lanes"] = "3", ["rampLanes"] = "1", ["rampSpeed"] = "50", ["length"] = "250", ["main"] = "3700", ["ramp"] = "700", ["phf"] = "1", ["middle"] = "0" };
                if (paired) (row["distance"], row["adjacent"]) = ($"{between + 200}", "900");
                return row;
            }
            var alone = table.Analyze([Point(false)])[0];
            var beside = table.Analyze([Point(true)])[0];
            var density = between <= 300 ? new[] { alone, beside }.Max(line => double.Parse(line.Results["density"], CultureInfo.InvariantCulture)) : double.Parse(alone.Results["density"], CultureInfo.InvariantCulture);
            Require(double.Parse(lines[2].Results["ownDensity"], CultureInfo.InvariantCulture) == density, Corridor, $"인접 거리 {between + 200}m 밀도");
        }

        // Below the bottleneck only the volume changes: 93% of 0.2 * 3 * 2,200 arrives and 100 of it leaves before the entrance.
        var below = Corridor.Analyze(CorridorRows("route=가;type=기본구간;region=지방;length=2000;speed=100;lanes=3;main=1500;phf=1;middle=0;other=0.2", "type=분류;rampLanes=1;rampSpeed=50;aux=180;exit=100", "type=기본구간;length=150", "type=합류;aux=250;entry=1500", "type=기본구간;length=3000"));
        double Entrance(decimal distance) => ConnectorAnalysis.Calculate(new ConnectorInput { Type = ConnectorType.Merge, MainLanes = 3, MainSpeed = 100, RampLanes = 1, RampSpeed = 50, Length = 250, Phf = 1,
            Main = new(1320 * .93m - 100), Ramp = new(1500), HasAdjacentRamp = distance > 0, Distance = distance, Adjacent = new(100) }).Density!.Value;
        Require(below[0].Note.Contains("병목입니다", StringComparison.Ordinal) && below[3].Note.Contains("350m 앞 분류", StringComparison.Ordinal) && Math.Abs(Entrance(350) - Entrance(0)) > .2 &&
            below[3].Results["density"] == ResultNumber.Format(Entrance(350), 1, ResultMeasure.LowerInclusive), Corridor, $"하류 인접 연결로 {below[3].Results["density"]} / {Entrance(350)} / {Entrance(0)} {below[0].Note} {below[3].Note}");

        // Values of an earlier type stay in the row without any effect.
        const string weave = "route=가;type=엇갈림;region=지방;length=500;speed=100;lanes=3;rampLanes=1;main=3500;entry=600;exit=300;phf=0.95;middle=5";
        const string side = "route=가;type=측도 엇갈림;region=지방;length=500;entry=400;exit=300;phf=0.95;middle=5";
        const string basic = "route=가;type=기본구간;region=지방;length=500;speed=100;lanes=3;main=3800;phf=0.95;middle=5";
        foreach (var (clean, left) in new[] { (weave, "rampMiddle=60;rampGrade=6;rampGradeLength=900;other=0.5;distance=300"), (side, "through=200;nonweavingSpeed=40;rampMiddle=60;tunnel=3000"), (basic, "rampMiddle=60;through=100;weavingSpeed=30;secondLength=100") })
        {
            // The bottleneck below needs the flows of the section as passenger cars.
            TableRow[] Rows(string first) => CorridorRows(first, "type=기본구간;length=3000;speed=100;lanes=3;main=3800;other=0.6");
            string Shown(TableLine[] lines) => string.Join("/", lines.Select(line => string.Join("|", new[] { "ratio", "ownDensity", "ownLos", "queue", "density", "los" }.Select(key => line.Results[key]))));
            Require(Corridor.Analyze(Rows(clean))[^1].Results["ownLos"] == "F" && (clean == side || Corridor.Analyze(Rows(clean))[0].Queue > 0), Corridor, "쓰지 않는 값의 병목");
            Require(Shown(Corridor.Analyze(Rows(clean))) == Shown(Corridor.Analyze(Rows($"{clean};{left}"))), Corridor, "쓰지 않는 값 " + left);
        }
    }
}
