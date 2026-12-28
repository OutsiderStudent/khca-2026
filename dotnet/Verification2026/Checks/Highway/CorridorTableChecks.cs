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
        var held = Enumerable.Range(1, 3).Where(n => CorridorTable.FromDetail(CorridorExamples.Load(n)) is not null).ToArray();
        Require(held.SequenceEqual([1, 3]), Corridor, $"표로 여는 편람 예제 {string.Join(",", held)}");
        foreach (var n in held)
            Require(Levels(Corridor.Analyze(CorridorTable.FromDetail(CorridorExamples.Load(n))!)) == string.Join(" ", CorridorAnalysis.Calculate(CorridorExamples.Load(n)).Rows.Select(row => row.Los)), Corridor, $"편람 예제 {n}");
        var example = CorridorExamples.Load(2);
        var input = example with { Segments = example.Segments.Select(segment => segment with { IndependentDensity = null, IndependentLos = null, WaveDensity = null, DischargeDensity = null }).ToArray() };
        var lines = Corridor.Analyze(CorridorTable.FromDetail(input) ?? throw new InvalidDataException("고속도로 종합분석 분석표 · 편람 예제 2 도로 조건"));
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
        var basic = CorridorTable.FromSection(section);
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
        var taken = Corridor.Analyze(CorridorTable.FromPoints(connector));
        Require(taken.Length == 3 && taken[1].T("type") == CorridorTable.Basic && taken[1].T("length") == "650" && taken[0].Results["ownLos"] == connector[0].Grade && taken[2].Results["ownLos"] == connector[1].Grade, Corridor, "접속부 가져오기");

        var row = new TableRow
        {
            ["region"] = "지방", ["shape"] = WeavingTable.MainRamp, ["up"] = "3", ["down"] = "3", ["rampIn"] = "1", ["rampOut"] = "1", ["speed"] = "100", ["length"] = "520",
            ["main"] = "3850", ["exit"] = "600", ["entry"] = "170", ["through"] = "40", ["middle"] = "9",
        };
        var weaving = new WeavingTable().Analyze([row])[0];
        var brought = CorridorTable.FromWeaving(weaving);
        var shown = Corridor.Analyze([brought])[0];
        Require(weaving.Calculated && shown.T("main") == "4450" && shown.T("entry") == "210" && shown.T("exit") == "640" && shown.Results["ownLos"] == weaving.Grade &&
            shown.Results["ownDensity"] == weaving.Results["density"] && shown.Results["ratio"] == weaving.Results["ratio"], Corridor, "엇갈림 가져오기");

        // Values that the sections above give are left out, and one that differs stays with a note.
        var joined = CorridorTable.Continue([], [basic, .. CorridorTable.FromPoints(connector)]);
        Require(!joined[1].Has("main") && !joined[1].Has("lanes") && !joined[3].Has("main") && Levels(Corridor.Analyze(joined)) == Levels(lines.Take(4)), Corridor, "이어지는 값");
        points[0]["main"] = "3900";
        var broken = CorridorTable.Continue([], [basic, .. CorridorTable.FromPoints(new ConnectorTable().Analyze(points))]);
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
}
