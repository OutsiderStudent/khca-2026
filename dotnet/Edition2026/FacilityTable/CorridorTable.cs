using System.Globalization;
using System.Text.RegularExpressions;
using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 고속도로 종합분석, chapter 5. The sections of one direction in the order a vehicle passes them.
// Each section is calculated by the table of its own chapter. The lowest level of the sections is the level of the route,
// and a single bottleneck is carried to the sections beside it by the simplified method of 5.5.
public sealed class CorridorTable : FacilityTable
{
    public const string Basic = "기본구간", Merge = "합류", Diverge = "분류", Weaving = "엇갈림", Side = "측도 엇갈림";
    public const string Downward = "하행", Upward = "상행";
    private const string Skip = "안 함", Unnamed = "이름 없는 노선";
    // 5.2: from 100 m before the nose of an entrance to 400 m after it, and the reverse for an exit.
    private const double Influence = 500, ShortSide = .2, AdjacentLimit = 500;
    internal const string Name = "corridor-table";
    public override string Facility => Name;
    public override string Title => "고속도로 종합분석";
    public override string Unit => "소구간";
    public override string Graded => "노선";
    public override int Limit => 150;
    public override string Hint => "진행 방향 순서로 넣습니다. 본선 교통량은 첫 소구간에만 넣으면 이어집니다.";
    // There is no Excel form of this chapter.
    public override string Form => "";
    public override string Sheet => "";
    public override int FirstRow => 0;
    public override IReadOnlyList<(string, string)> Marks => [];
    public override IReadOnlyList<string> RouteColumns { get; } = ["route", "direction"];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("소구간", 6), ("① 도로 조건", 5), ("② 교통량", 5), ("③ 개별 분석", 3), ("④ 혼잡 반영 (첨두 15분)", 3)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("route", "노선", 64, ""),
        Choice("direction", "방향", 44, "", Downward, Upward),
        Text("name", "소구간", 80, ""),
        Choice("type", "유형", 64, "", Basic, Merge, Diverge, Weaving, Side),
        Choice("region", "지역", 44, "", "도시", "지방", "관광"),
        Number("length", "길이\n(m)", 52, "", 1, 100000),
        Number("speed", "설계속도\n(km/h)", 58, "", 80, 120),
        Number("lanes", "본선\n차로수", 46, "", 2, 6) with { Whole = true },
        Number("rampLanes", "연결로\n차로수", 46, "", 1, 2) with { Whole = true },
        Number("rampSpeed", "연결로 속도\n(km/h)", 70, "", 20, 120),
        Number("aux", "가·감속차로\n(m)", 72, "", 1, 3000),
        Number("main", "본선\n(대/시)", 58, "", 0, 20000) with { Rounded = true },
        Number("entry", "유입\n(대/시)", 54, "", 0, 20000) with { Rounded = true },
        Number("exit", "유출\n(대/시)", 54, "", 0, 20000) with { Rounded = true },
        Number("phf", "PHF", 42, "", .25, 1),
        Number("middle", "중차량\n(%)", 46, "", 0, 100) with { OneDecimal = true },
        Result("ratio", "V/c", 42),
        Result("ownDensity", "밀도\n(pc/km/차로)", 78),
        Result("ownLos", "개별\nLOS", 46),
        Result("queue", "대기행렬\n(m)", 58),
        Result("density", "밀도\n(pc/km/차로)", 78),
        Result("los", "서비스\n수준", 50),
        Number("light", "소형 중차량 (%)", 0, "", 0, 100) with { Detail = true },
        Number("heavy", "대형 중차량 (%)", 0, "", 0, 100) with { Detail = true },
        Number("rampMiddle", "연결로 중형 중차량 (%)", 0, "", 0, 100) with { Detail = true },
        Number("rampGrade", "연결로 경사 (%)", 0, "", 0, 30) with { Detail = true },
        Number("rampGradeLength", "연결로 경사 길이 (m)", 0, "", 0, 20000) with { Detail = true },
        Number("grade", "본선 경사 (%)", 0, "", 0, 30) with { Detail = true },
        Number("gradeLength", "본선 경사 길이 (m)", 0, "", 0, 20000) with { Detail = true },
        Number("width", "차로폭 (m)", 0, "", 2.75, 10) with { Detail = true },
        Number("clearance", "측방여유 (m)", 0, "", 0, 20) with { Detail = true },
        Choice("obstacle", "장애물", 0, "", "한쪽", "양쪽") with { Detail = true },
        Number("tunnel", "터널 연장 (m)", 0, "", 0, 30000) with { Detail = true },
        Number("other", "기타 보정계수", 0, "", .1, 1) with { Detail = true },
        Number("secondLength", "2차로 연결로 추가길이 L2 (m)", 0, "", 0, 3000) with { Detail = true },
        Choice("decelerationLanes", "2차로 분류의 감속차로 수", 0, "", "1개", "2개") with { Detail = true },
        Number("distance", "인접 연결로 거리 (m, 0은 독립)", 0, "", 0, 10000) with { Detail = true },
        Number("rampOut", "엇갈림 진출 연결로 차로수", 0, "", 1, 2) with { Detail = true, Whole = true },
        Number("through", "연결로→연결로 교통량 (대/시)", 0, "", 0, 20000) with { Detail = true },
        Number("weavingSpeed", "조사속도 엇갈림 (km/h)", 0, "", 1, 150) with { Detail = true },
        Number("nonweavingSpeed", "조사속도 비엇갈림 (km/h)", 0, "", 1, 150) with { Detail = true },
        Choice("link", "노선 혼잡 반영", 0, "", "함", Skip) with { Detail = true },
        Number("drop", "혼잡 시 용량 감소율 (%)", 0, "", 0, 30) with { Detail = true },
        Number("jam", "정지밀도 (pc/km/차로)", 0, "", 29, 300) with { Detail = true },
    ];

    private static readonly string[] RampOnly = ["rampLanes", "rampSpeed", "aux", "rampMiddle", "rampGrade", "rampGradeLength", "secondLength", "decelerationLanes", "distance"];
    private static readonly string[] WeavingOnly = ["rampOut", "through", "nonweavingSpeed"], BasicOnly = ["obstacle", "tunnel", "other"];

    private static string Type(TableLine line) => line.T("type");
    private static bool Ramp(TableLine line) => Type(line) is Merge or Diverge;

    protected override void Resolve(TableLine[] lines)
    {
        // A route is a road in one direction. Another direction under it starts a route of the same road.
        string[] roads = Routes(lines, "route", 1), ways = new string[lines.Length];
        for (var i = 0; i < lines.Length; i++) ways[i] = lines[i].T("direction") is { Length: > 0 } way ? way : i > 0 && !lines[i].Has("route") ? ways[i - 1] : "";
        foreach (var route in Enumerable.Range(0, lines.Length).Where(i => lines[i].Applied.Count > 0).GroupBy(i => RouteKey(roads[i], ways[i])))
            Resolve(route.Key, roads[route.First()], ways[route.First()], route.Select(i => lines[i]).ToArray(), route.Select(i => i + 1).ToArray());
    }

    // The road and the direction stay apart: "가" in 상행 is not the road "가 상행". The name is for the screen only.
    public static string RouteKey(string road, string way) => $"{road.Trim().ToUpperInvariant()}\n{way}";
    private static string RouteName(string road, string way) => $"{(road.Length > 0 ? road : Unnamed)} {way}".TrimEnd();

    // Only what the sections take from each other, without the results.
    private bool Bare { get; init; }

    // The numbers are those of the rows in the table.
    private void Resolve(string key, string road, string way, TableLine[] route, int[] numbers)
    {
        var main = new List<TableLine>();
        TableLine? above = null, ramp = null;
        for (var i = 0; i < route.Length; i++)
        {
            var line = route[i];
            line.Inherit("route", road);
            line.Inherit("direction", way);
            line.Name = RouteName(road, way);
            line.Group = key;
            if (i > 0) line.Unused.UnionWith(["link", "drop", "jam"]);
            foreach (var shared in new[] { "region", "phf", "middle", "light", "heavy" })
                if (above is not null && !above.Defaults.Contains(shared)) line.Inherit(shared, above.T(shared));
            above = line;
            var type = Type(line);
            if (type.Length == 0) continue;
            if (type != Side)
            {
                if (main.Count > 0)
                {
                    line.Inherit("speed", main[^1].T("speed"));
                    line.Inherit("lanes", LanesAfter(main[^1]));
                    line.Inherit("main", After(main[^1]));
                }
                main.Add(line);
            }
            if (Ramp(line))
            {
                if (ramp is not null) foreach (var shared in new[] { "rampLanes", "rampSpeed" }) line.Inherit(shared, ramp.T(shared));
                ramp = line;
                line.Default("length", Influence);
            }
        }
        // A collector road takes what leaves at the exit above it and gives back what joins at the entrance below it.
        for (var i = 0; i < route.Length; i++)
        {
            if (Type(route[i]) != Side) continue;
            if (route.Take(i).LastOrDefault(line => Type(line) != Side) is { } before && Type(before) == Diverge) route[i].Inherit("exit", before.T("exit"));
            if (route.Skip(i + 1).FirstOrDefault(line => Type(line) != Side) is { } after && Type(after) == Merge) route[i].Inherit("entry", after.T("entry"));
        }
        if (Bare) return;
        for (var i = 0; i < main.Count; i++) if (Ramp(main[i])) Neighbour(main, i);
        var sections = route.Select((line, i) => new Section(line, numbers[i])).ToArray();
        foreach (var section in sections) Analyze(section);
        for (var i = 1; i < main.Count; i++)
            if (main[i].Calculated && After(main[i - 1]) is { Length: > 0 } flow && Math.Abs(Parse(flow) - main[i].N("main")) >= 1)
                main[i].AddNote(true, $"앞 소구간에서 나오는 {Parse(flow):#,0}대/시와 본선 교통량이 다릅니다.");
        Conclude(route[0], sections);
    }

    private static double Parse(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

    // The mainline volume and lanes that go on past a section.
    private static string After(TableLine line)
    {
        if (!line.Has("main")) return "";
        var type = Type(line);
        if (type is Merge or Weaving && !line.Has("entry") || type is Diverge or Weaving && !line.Has("exit")) return "";
        var flow = (decimal)line.N("main") + (type is Merge or Weaving ? (decimal)line.N("entry") : 0) - (type is Diverge or Weaving ? (decimal)line.N("exit") : 0);
        return flow < 0 ? "" : flow.ToString("0.##########", CultureInfo.InvariantCulture);
    }

    private static string LanesAfter(TableLine line) => Type(line) != Weaving ? line.T("lanes")
        : line.Has("lanes") && line.Has("rampLanes") && Down(line) is >= 2 and <= 5 and var lanes ? $"{lanes}" : "";
    // Tables 4-1 to 4-4 keep the number of lanes through the section.
    private static int Down(TableLine line) => (int)line.N("lanes") + (int)line.N("rampLanes") - (line.Has("rampOut") ? (int)line.N("rampOut") : 1);

    // The distance from an entrance to the exit above it, or from an exit to the entrance below it, along the sections between.
    private static void Neighbour(List<TableLine> main, int index)
    {
        var line = main[index];
        var step = Type(line) == Merge ? -1 : 1;
        var distance = line.N("length") * ShortSide;
        for (var i = index + step; i >= 0 && i < main.Count; i += step)
        {
            var other = main[i];
            if (!other.Has("length")) return;
            if (Type(other) == Basic) { distance += other.N("length"); continue; }
            if (Type(other) != (step < 0 ? Diverge : Merge)) return;
            distance += other.N("length") * ShortSide;
            line.Neighbour = other;
            if (distance <= AdjacentLimit) line.Default("distance", distance);
            return;
        }
    }

    // One section with the figures that the congestion method needs, in passenger cars per hour.
    private sealed class Section(TableLine line, int number)
    {
        public TableLine Line { get; } = line;
        public int Number { get; } = number;
        public double Factor, RampFactor, Capacity, BesideFlow, BesideDistance;
        public double? Density;
        public string Los = "";
    }

    private static void Analyze(Section section)
    {
        var line = section.Line;
        var type = Type(line);
        foreach (var key in new[] { "ratio", "ownDensity", "ownLos", "queue", "density", "los" }) line.Results[key] = "";
        if (type.Length == 0) { line.Fail("유형을 고르세요.", "type"); return; }
        if (type is not (Merge or Diverge)) line.Unused.UnionWith(RampOnly.Where(key => key != "rampLanes" || type != Weaving));
        if (type != Weaving) line.Unused.UnionWith(WeavingOnly);
        if (type is not (Weaving or Side)) line.Unused.Add("weavingSpeed");
        if (type != Basic) line.Unused.UnionWith(BasicOnly);
        if (type == Side) line.Unused.UnionWith(["speed", "lanes", "main", "width", "clearance"]);
        if (type is Merge or Diverge) line.Unused.UnionWith(["width", "clearance"]);
        if (type is Basic or Diverge) line.Unused.Add("entry");
        if (type is Basic or Merge) line.Unused.Add("exit");
        if (line.N("rampLanes") != 2) line.Unused.UnionWith(["secondLength", "decelerationLanes"]);
        else if (type == Merge) line.Unused.Add("decelerationLanes");

        string[] required = type switch
        {
            Basic => ["length", "speed", "lanes", "main", "middle"],
            Merge => ["length", "speed", "lanes", "rampLanes", "rampSpeed", "aux", "main", "entry", "middle"],
            Diverge => ["length", "speed", "lanes", "rampLanes", "rampSpeed", "aux", "main", "exit", "middle"],
            Weaving => ["length", "speed", "lanes", "rampLanes", "main", "entry", "exit", "middle"],
            _ => ["length", "entry", "exit", "middle"],
        };
        var missing = required.Where(key => !line.Has(key)).ToArray();
        // The region only chooses the handbook PHF. A surveyed PHF needs no region.
        if (!line.Has("region") && !line.Has("phf")) { line.Fail("지역(도시·지방·관광)을 고르세요.", ["region", .. missing]); return; }
        if (missing.Length > 0) { line.FailEmpty(missing); return; }
        if (type == Diverge && line.N("exit") > line.N("main")) { line.Fail("유출 교통량이 본선보다 큽니다.", "exit"); return; }
        if (type == Weaving && line.N("through") > Math.Min(line.N("entry"), line.N("exit"))) { line.Fail("연결로→연결로 교통량은 유입과 유출보다 클 수 없습니다.", "through"); return; }
        if (type == Weaving && line.N("exit") - line.N("through") > line.N("main")) { line.Fail("유출 교통량이 본선보다 큽니다.", "exit"); return; }
        if (type is Merge or Diverge && line.N("lanes") > 4) { line.Fail("합류·분류는 본선 2~4차로만 분석합니다.", "lanes"); return; }
        if (type == Weaving && line.N("lanes") > 5) { line.Fail("엇갈림은 본선 2~5차로만 분석합니다.", "lanes"); return; }
        if (line.N("grade") >= 2 && line.N("gradeLength") <= 0) { line.Fail("경사 길이를 넣으세요.", "gradeLength"); return; }
        if (line.N("light") + line.N("middle") + line.N("heavy") > 100) { line.Fail("소형·중형·대형 합은 100% 이하여야 합니다."); return; }
        var phf = line.Default("phf", line.T("region") == "도시" ? .9 : .95);
        section.Factor = Factor(line, phf, "middle", "grade");
        section.RampFactor = Ramp(line) ? Factor(line, phf, "rampMiddle", "rampGrade") : section.Factor;
        switch (type)
        {
            case Basic: BasicResult(section); break;
            case Merge or Diverge: RampResult(section); break;
            default: WeavingResult(section); break;
        }
        if (!line.Calculated) return;
        line.Capacity = section.Capacity;
        line.Results["ownLos"] = section.Los;
        line.Results["ownDensity"] = section.Density is { } density ? density.ToString("0.0", CultureInfo.InvariantCulture) : None;
        line.Results["queue"] = None;
        line.Results["density"] = line.Results["ownDensity"];
        line.Results["los"] = section.Los;
    }

    // A ramp without its own share of heavy vehicles or its own grade has those of the mainline.
    private static double Factor(TableLine line, double phf, string middle, string grade)
    {
        if (!line.Has(middle)) middle = "middle";
        if (!line.Has(grade)) grade = "grade";
        return phf * HighwayAnalysis.HeavyVehicles((decimal)line.N(grade), (decimal)line.N(grade + "Length"),
            (decimal)line.N("light"), (decimal)line.N(middle), (decimal)line.N("heavy")).Factor;
    }

    private static readonly (string Own, SectionField Field)[] SectionKeys = [("phf", SectionField.Phf), ("middle", SectionField.Middle), ("light", SectionField.Light),
        ("heavy", SectionField.Heavy), ("grade", SectionField.Slope), ("gradeLength", SectionField.SlopeLength), ("width", SectionField.Width),
        ("clearance", SectionField.Clearance), ("obstacle", SectionField.Obstacle), ("tunnel", SectionField.Tunnel), ("other", SectionField.Other)];

    private static void BasicResult(Section section)
    {
        var line = section.Line;
        var row = new SectionRow
        {
            [SectionField.Road] = "고속국도", [SectionField.Area] = line.Has("region") ? line.T("region") : "지방", [SectionField.Flow] = "연속류",
            [SectionField.Lanes] = $"{2 * (int)line.N("lanes")}", [SectionField.Design] = line.T("speed"), [SectionField.Hour] = line.T("main"),
        };
        foreach (var (key, field) in SectionKeys) if (line.Has(key)) row[field] = line.T(key);
        var analysis = new SectionAnalysis(row, null, SectionLayout.Freeway);
        if (analysis.Result is not { } result) { line.Fail(analysis.Message); return; }
        line.Calculated = true;
        section.Capacity = result.Capacity / result.Fhv;
        section.Los = result.Los;
        section.Density = result.DensityValue is { } density ? Parse(Up(density, 1)) : null;
        line.Results["ratio"] = Up(result.Vc, 2);
        line.AddNote(analysis.Message.Length > 0, analysis.Message.Trim() is { Length: > 0 } text ? text.EndsWith('.') ? text : text + "." : "");
    }

    private static readonly (string Own, string Point)[] PointKeys = [("region", "region"), ("speed", "speed"), ("lanes", "lanes"), ("rampLanes", "rampLanes"),
        ("rampSpeed", "rampSpeed"), ("aux", "length"), ("main", "main"), ("phf", "phf"), ("middle", "middle"), ("light", "light"), ("heavy", "heavy"),
        ("rampMiddle", "rampMiddle"), ("rampGrade", "rampGrade"), ("rampGradeLength", "rampGradeLength"), ("grade", "grade"), ("gradeLength", "gradeLength"), ("secondLength", "secondLength"), ("decelerationLanes", "decelerationLanes")];

    // 5.4: an entrance or an exit is analysed alone and with the ramp beside it, and the lower level counts.
    private static void RampResult(Section section)
    {
        var line = section.Line;
        var merge = Type(line) == Merge;
        var row = new TableRow { ["ic"] = "1", ["type"] = merge ? ConnectorTable.Merge : ConnectorTable.Diverge, ["direction"] = "→", ["ramp"] = line.T(merge ? "entry" : "exit") };
        foreach (var (own, point) in PointKeys) if (line.Has(own) && !line.Unused.Contains(own)) row[point] = line.T(own);
        var table = new ConnectorTable();
        var used = table.Analyze([row])[0];
        if (!used.Calculated)
        {
            line.Fail(used.Error, used.Needed.Select(key => key == "ramp" ? merge ? "entry" : "exit" : PointKeys.FirstOrDefault(pair => pair.Point == key).Own ?? key).ToArray());
            return;
        }
        var beside = line.Neighbour;
        if (line.N("distance") is > 0 and <= AdjacentLimit and var distance && beside is not null && beside.Has(merge ? "exit" : "entry"))
        {
            row["distance"] = distance.ToString("0.####", CultureInfo.InvariantCulture);
            row["adjacent"] = beside.T(merge ? "exit" : "entry");
            if (beside.Has("rampMiddle")) row["adjacentMiddle"] = beside.T("rampMiddle");
            if (beside.Has("rampGrade")) (row["adjacentGrade"], row["adjacentGradeLength"]) = (beside.T("rampGrade"), beside.Has("rampGradeLength") ? beside.T("rampGradeLength") : "0");
            var paired = table.Analyze([row])[0];
            if (Worse(paired, used))
            {
                used = paired;
                section.BesideDistance = distance;
                section.BesideFlow = paired.N("adjacent") / Factor(paired, line.N("phf"), paired.Has("adjacentMiddle") ? "adjacentMiddle" : "rampMiddle", "adjacentGrade");
                line.AddNote(true, $"{distance:0}m {(merge ? "앞 분류" : "뒤 합류")}와 연계한 결과가 더 낮아 적용했습니다.");
            }
        }
        if (used.Grade is null) { line.Fail(used.Note); return; }
        line.Calculated = true;
        section.Capacity = line.N("lanes") * ConnectorAnalysis.MainlineLaneCapacity((decimal)line.N("speed"));
        section.Los = used.Grade;
        section.Density = used.Results["density"] == None ? null : Parse(used.Results["density"]);
        line.Results["ratio"] = Highest(used);
        line.AddNote(used.Note.Length > 0, used.Note);
    }

    private static bool Worse(TableLine line, TableLine other)
    {
        if (line.Grade is null || other.Grade is null) return false;
        var order = string.CompareOrdinal(line.Grade, other.Grade);
        return order > 0 || order == 0 && line.Results["density"] != None && Parse(line.Results["density"]) > Parse(other.Results["density"]);
    }

    private static void WeavingResult(Section section)
    {
        var line = section.Line;
        var side = Type(line) == Side;
        var table = new WeavingTable();
        var row = new TableRow { ["shape"] = side ? WeavingTable.RampRamp : WeavingTable.MainRamp };
        foreach (var key in new[] { "region", "length", "phf", "middle", "light", "heavy", "grade", "gradeLength" }) if (line.Has(key)) row[key] = line.T(key);
        foreach (var key in new[] { "weavingSpeed", "nonweavingSpeed" }) if (line.Has(key) && !line.Unused.Contains(key)) row[key] = line.T(key);
        double through = side ? 0 : line.N("through"), entry = line.N("entry") - through, exit = line.N("exit") - through;
        var kept = table.Put(row, "entry", entry) && table.Put(row, "exit", exit);
        if (!side)
            kept &= table.Put(row, "up", line.N("lanes")) && table.Put(row, "down", Down(line)) && table.Put(row, "rampIn", line.N("rampLanes")) &&
                table.Put(row, "rampOut", line.Default("rampOut", 1)) && table.Put(row, "speed", line.N("speed")) && table.Put(row, "main", line.N("main") - exit) &&
                table.Put(row, "through", through) && (!line.Has("width") || table.Put(row, "width", line.N("width"))) &&
                (!line.Has("clearance") || table.Put(row, "clearance", line.N("clearance")));
        if (!kept) { line.Fail("편람 4장의 범위를 넘습니다. 차로수, 길이, 교통량을 확인하세요."); return; }
        var used = table.Analyze([row])[0];
        if (!used.Calculated) { line.Fail(used.Error.Length > 0 ? used.Error : "유입·유출 교통량을 넣으세요.", used.Needed.Where(key => key.EndsWith("weavingSpeed", StringComparison.Ordinal)).ToArray()); return; }
        line.Calculated = true;
        section.Capacity = side ? WeavingAnalysis.RampRampCapacity : line.N("lanes") * HighwayAnalysis.BasicLaneCapacity(SpeedClass(line));
        section.Los = used.Grade!;
        section.Density = used.Results["density"] == None ? null : Parse(used.Results["density"]);
        line.Results["ratio"] = used.Results["ratio"];
        line.AddNote(used.Note.Length > 0, used.Note);
    }

    private static int SpeedClass(TableLine line) => line.N("speed") >= 120 ? 120 : line.N("speed") >= 100 ? 100 : 80;

    private static void Conclude(TableLine first, Section[] sections)
    {
        var measured = sections.Where(section => section.Line.Calculated).ToArray();
        if (measured.Length == 0) return;
        var held = measured.Length < sections.Length;
        var linked = held ? null : Link(first, sections);
        var worst = measured.Max(section => section.Line.Results["los"])!;
        var lowest = measured.Where(section => section.Line.Results["los"] == worst).Select(section => section.Number).ToArray();
        var densities = measured.Select(section => section.Line.Results["density"]).Where(text => text != None).Select(Parse).ToArray();
        var length = sections.Where(section => Type(section.Line) != Side).Sum(section => section.Line.N("length"));
        List<(string, string)> metrics =
        [
            ("가장 높은 밀도", densities.Length > 0 ? $"{densities.Max():0.0} pc/km/차로" : None),
            ("가장 낮은 소구간", string.Join(", ", lowest.Take(6)) + "번" + (lowest.Length > 6 ? $" 외 {lowest.Length - 6}곳" : "")),
            ("노선 길이", $"{length / 1000:0.00#} km"), ("소구간", $"{sections.Length}개"),
        ];
        if (linked is { } result)
        {
            metrics.Add(("병목", $"{result.Bottleneck}번"));
            metrics.Add(("병목 통과 교통량", $"{result.Discharge:#,0} pc/h"));
            metrics.Add(("15분 뒤 대기행렬", $"{Up(result.Queue, 0)} m"));
        }
        foreach (var section in measured)
        {
            section.Line.Grade = held ? null : worst;
            section.Line.KeyMetrics = 2;
            section.Line.Metrics = metrics;
        }
        if (held) measured[0].Line.AddNote(true, "노선 등급 보류. 같은 노선의 빈칸을 채우세요.");
        // 5.3.1: the congestion has to start and end inside the route.
        else foreach (var (section, place) in new[] { (sections[0], "첫"), (sections[^1], "마지막") }.DistinctBy(item => item.Item1))
            section.Line.AddNote(section.Line.Results["los"] == "F" && sections.Length > 1, $"{place} 소구간이 F입니다. 혼잡이 노선 안에서 끝나도록 구간을 넓히세요.");
    }

    // 5.5: the section where the demand first passes the capacity is the bottleneck.
    private static (int Bottleneck, double Discharge, double Queue)? Link(TableLine first, Section[] sections)
    {
        var index = Array.FindIndex(sections, section => section.Los == "F");
        if (index < 0 || first.T("link") == Skip) return null;
        var origin = sections[index].Line;
        try
        {
            if (sections.FirstOrDefault(section => Type(section.Line) != Side && section.Line.N("lanes") > 5) is { } wide)
                throw new InvalidDataException($"{wide.Number}번이 편도 {wide.Line.N("lanes"):0}차로입니다. 혼잡 연계는 편도 2~5차로만 계산합니다.");
            var input = new CorridorInput
            {
                Mode = CorridorMode.Congestion, Bottleneck = index + 1, CapacityDrop = (decimal)first.Default("drop", 7), JamDensity = (decimal)first.Default("jam", 120),
                Segments = sections.Select(Segment).ToArray(),
            };
            var result = CorridorAnalysis.Calculate(input);
            for (var i = 0; i < sections.Length; i++)
            {
                var (line, row) = (sections[i].Line, result.Rows[i]);
                if (row.QueueLengthM <= 0 && i <= index) continue;
                line.Results["queue"] = row.QueueLengthM > 0 ? Up(row.QueueLengthM, 0) : None;
                line.Results["density"] = row.Density is { } density ? Up(density, 1) : None;
                line.Results["los"] = row.Los;
                line.Queue = row.QueueLengthM / (double)row.Segment.LengthM;
            }
            origin.AddNote(true, "병목입니다. 용량을 넘는 15분이 한 번일 때 쓰는 편람 5.5절 방법으로 앞뒤 소구간에 혼잡을 반영했습니다.");
            origin.AddNote(result.Warnings.Any(text => text.StartsWith("첨두 4개", StringComparison.Ordinal)), "용량을 넘는 15분이 한 번뿐인지는 이 표로 알 수 없으니 따로 확인하세요.");
            origin.AddNote(result.Warnings.Any(text => text.StartsWith("충격파", StringComparison.Ordinal)), "대기행렬이 노선 상류 끝에 닿았습니다. 표시한 길이는 노선 안의 길이입니다.");
            return (sections[index].Number, result.BottleneckDischarge ?? 0, result.QueueLengthM);
        }
        catch (InvalidDataException error)
        {
            // The method counts the sections of the route. The table counts its rows.
            var reason = Regex.Replace(error.Message, @"소구간 (\d+)", match =>
                int.Parse(match.Groups[1].Value) is var number && number >= 1 && number <= sections.Length ? $"{sections[number - 1].Number}번" : match.Value);
            origin.AddNote(true, "혼잡을 앞뒤 소구간에 반영하지 못했습니다. " + reason);
            return null;
        }
    }

    private static CorridorSegment Segment(Section section)
    {
        var line = section.Line;
        var type = Type(line);
        decimal Flow(string key, double factor) => (decimal)(line.N(key) / factor);
        decimal? Speed(string key) => line.Has(key) ? (decimal)line.N(key) : null;
        var used = !line.Unused.Contains("main");
        var main = used ? Flow("main", section.Factor) : 0;
        var entry = line.Unused.Contains("entry") ? 0 : Flow("entry", section.RampFactor);
        var exit = line.Unused.Contains("exit") ? 0 : Flow("exit", section.RampFactor);
        // The lane beside the mainline carries a part of the flow of a weaving section, so only its own chapter judges its capacity.
        var capacity = type == Weaving ? Math.Max(section.Capacity, (double)(main + entry)) : section.Capacity;
        return new()
        {
            Name = line.T("name"), LengthM = (decimal)line.N("length"), Main = main, Entry = entry, Exit = exit, MainCapacity = type == Side ? null : (decimal)capacity,
            Kind = type switch { Merge => CorridorKind.Merge, Diverge => CorridorKind.Diverge, Weaving => CorridorKind.Weaving, Side => CorridorKind.RampRamp, _ => CorridorKind.Basic },
            Lanes = used ? (int)line.N("lanes") : 3, MainDown = type == Weaving ? Down(line) : used ? (int)line.N("lanes") : 3,
            Speed = used ? SpeedClass(line) : 100, ConnectorMainSpeed = type is Merge or Diverge ? (decimal)Math.Max(90, line.N("speed")) : null,
            RampUp = type == Weaving || type == Merge ? (int)line.N("rampLanes") : 1,
            RampDown = type == Diverge ? (int)line.N("rampLanes") : type == Weaving ? (int)line.N("rampOut") : 1,
            RampSpeed = type is Merge or Diverge ? (decimal)line.N("rampSpeed") : 60, AuxiliaryLength = type is Merge or Diverge ? (decimal)line.N("aux") : 200,
            SecondAuxiliaryLength = line.Unused.Contains("secondLength") ? 0 : (decimal)line.N("secondLength"),
            NeighborDistance = (decimal)section.BesideDistance, NeighborDemand = (decimal)section.BesideFlow,
            ObservedSpeed = type == Side ? Speed("weavingSpeed") : null, ObservedWeaving = type == Weaving ? Speed("weavingSpeed") : null,
            ObservedNonweaving = type == Weaving ? Speed("nonweavingSpeed") : null, RampThrough = type == Weaving ? Flow("through", section.RampFactor) : 0,
            Width = line.Has("width") ? (decimal)line.N("width") : 3.5m, Shoulder = line.Has("clearance") ? (decimal)line.N("clearance") : 1.5m,
            IndependentDensity = section.Los == "F" && section.Density is null ? null : (decimal?)section.Density, IndependentLos = section.Los,
        };
    }

    // The sections of an input of the detail page, whose volumes are already passenger cars at the peak rate.
    // Null when a condition or a result of the page would be lost, because a save after that writes the table over the file.
    public static TableRow[]? FromDetail(CorridorInput input)
    {
        if (input.Segments.Length is 0 or > 150 || input.Mode == CorridorMode.Design || input.Target != new CorridorInput().Target || input.PeakQuarterRates.Length > 0 ||
            Try(() => CorridorAnalysis.Calculate(input)) is not { } expected) return null;
        var table = new CorridorTable();
        var rows = new List<TableRow>();
        CorridorSegment? before = null;
        foreach (var segment in input.Segments)
        {
            var type = segment.Kind switch { CorridorKind.Merge => Merge, CorridorKind.Diverge => Diverge, CorridorKind.Weaving => Weaving, CorridorKind.RampRamp => Side, _ => Basic };
            if (!Holds(segment)) return null;
            var row = new TableRow();
            var first = rows.Count == 0;
            var mainline = type != Side;
            var kept = (!first || table.Put(row, "route", input.Name) && table.Put(row, "phf", 1) && table.Put(row, "middle", 0) &&
                    table.Put(row, "drop", input.CapacityDrop) && table.Put(row, "jam", input.JamDensity) && (input.Mode == CorridorMode.Congestion || table.Put(row, "link", Skip))) &&
                table.Put(row, "name", segment.Name) && table.Put(row, "type", type) && table.Put(row, "length", segment.LengthM) &&
                (!mainline || table.Put(row, "speed", segment.Speed) && table.Put(row, "lanes", segment.Lanes) &&
                    (before is not null && Outflow(before) == segment.Main || table.Put(row, "main", segment.Main))) &&
                (type is not (Merge or Weaving or Side) || table.Put(row, "entry", segment.Entry)) && (type is not (Diverge or Weaving or Side) || table.Put(row, "exit", segment.Exit)) &&
                (type is not (Merge or Diverge) || table.Put(row, "rampLanes", type == Merge ? segment.RampUp : segment.RampDown) && table.Put(row, "rampSpeed", segment.RampSpeed) &&
                    table.Put(row, "aux", segment.AuxiliaryLength) && table.Put(row, "distance", segment.NeighborDistance) &&
                    (segment.SecondAuxiliaryLength == 0 || table.Put(row, "secondLength", segment.SecondAuxiliaryLength))) &&
                (type != Weaving || table.Put(row, "rampLanes", segment.RampUp) && table.Put(row, "rampOut", segment.RampDown) && table.Put(row, "through", segment.RampThrough) &&
                    (segment.ObservedWeaving is null || table.Put(row, "weavingSpeed", segment.ObservedWeaving)) && (segment.ObservedNonweaving is null || table.Put(row, "nonweavingSpeed", segment.ObservedNonweaving))) &&
                (mainline || segment.ObservedSpeed is null || table.Put(row, "weavingSpeed", segment.ObservedSpeed)) &&
                (type is not (Basic or Weaving) || (segment.Width == 3.5m || table.Put(row, "width", segment.Width)) && (segment.Shoulder == 1.5m || table.Put(row, "clearance", segment.Shoulder)));
            if (!kept) return null;
            rows.Add(row);
            if (mainline) before = segment;
        }
        var lines = table.Analyze(rows);
        // The page names its bottleneck. The table takes the first section over its capacity.
        if ((input.Mode == CorridorMode.Congestion ? Array.FindIndex(lines, line => line.Results.GetValueOrDefault("ownLos") == "F") + 1 : 1) != input.Bottleneck) return null;
        return lines.Zip(expected.Rows).All(pair => Same(pair.First, pair.Second)) ? rows.ToArray() : null;

        // A table has no density over the capacity.
        static bool Shown(string text, double? density, string los) => text == (density is { } value ? Up(value, 1) : None) || los == "F" && text == None;
        static bool Same(TableLine line, CorridorRow row) => line.Calculated && line.Results["los"] == row.Los && line.Results["ownLos"] == row.IndependentLos &&
            Shown(line.Results["ownDensity"], row.IndependentDensity, row.IndependentLos) && Shown(line.Results["density"], row.Density, row.Los) &&
            line.Results["queue"] == (row.QueueLengthM > 0 ? Up(row.QueueLengthM, 0) : None) &&
            (row.Segment.NeighborDemand == 0 || line.Neighbour is { } beside && (decimal)beside.N(Type(beside) == Merge ? "entry" : "exit") == row.Segment.NeighborDemand);
    }

    // Every value of a segment that has no cell in the table is still the one of a new segment.
    private static bool Holds(CorridorSegment segment)
    {
        CorridorSegment plain = new(), known = plain with { Name = segment.Name, Kind = segment.Kind, LengthM = segment.LengthM, Entry = segment.Entry, Exit = segment.Exit };
        var through = segment.Kind == CorridorKind.Weaving ? segment.Lanes + segment.RampUp - segment.RampDown : segment.Lanes;
        if (segment.Kind is CorridorKind.Basic or CorridorKind.Diverge && segment.Entry != 0 || segment.Kind is CorridorKind.Basic or CorridorKind.Merge && segment.Exit != 0) return false;
        if (segment.Kind != CorridorKind.RampRamp) known = known with { Main = segment.Main, Lanes = segment.Lanes, Speed = segment.Speed, MainDown = through };
        known = segment.Kind switch
        {
            CorridorKind.Basic => known with { Width = segment.Width, Shoulder = segment.Shoulder },
            CorridorKind.Weaving => known with { Width = segment.Width, Shoulder = segment.Shoulder, RampUp = segment.RampUp, RampDown = segment.RampDown, RampThrough = segment.RampThrough,
                ObservedWeaving = segment.ObservedWeaving, ObservedNonweaving = segment.ObservedNonweaving },
            CorridorKind.RampRamp => known with { ObservedSpeed = segment.ObservedSpeed },
            CorridorKind.Merge => Junction(known) with { RampUp = segment.RampUp },
            _ => Junction(known) with { RampDown = segment.RampDown },
        };
        // The lanes below a section without a lane change are not an input.
        return (segment.Kind == CorridorKind.Weaving ? segment : segment with { MainDown = known.MainDown }) == known;

        CorridorSegment Junction(CorridorSegment value) => value with { RampSpeed = segment.RampSpeed, AuxiliaryLength = segment.AuxiliaryLength,
            SecondAuxiliaryLength = segment.SecondAuxiliaryLength, NeighborDistance = segment.NeighborDistance, NeighborDemand = segment.NeighborDemand };
    }

    private static decimal Outflow(CorridorSegment segment) => segment.Main + (segment.Kind is CorridorKind.Merge or CorridorKind.Weaving ? segment.Entry : 0) -
        (segment.Kind is CorridorKind.Diverge or CorridorKind.Weaving ? segment.Exit : 0);

    // Sections from the tables of the other freeway tools, with every condition as it was applied there.
    // Rows are empty and the problem says why when this table cannot give the same result.
    internal sealed record Import(TableRow[] Rows, string Problem);
    private const string Differs = "이 표에 없는 조건이 있어 원래 결과와 같게 계산할 수 없습니다";

    private sealed class Writer
    {
        public CorridorTable Table { get; } = new();
        public string Problem { get; private set; } = "";
        public void Put(TableRow row, string key, object value)
        {
            var column = Table.Column(key);
            if (!Table.Put(row, key, value) && Problem.Length == 0)
                Problem = $"{column.Caption} 값 {Convert.ToString(value, CultureInfo.InvariantCulture)}이(가) 종합분석의 입력 범위({column.Accepted})를 벗어납니다";
        }
        // What was not entered there counted as none. It must not be taken from the section above here.
        public void Mix(TableRow row, Func<string, string> applied)
        {
            foreach (var key in new[] { "phf", "middle", "light", "heavy" }) Put(row, key, applied(key) is { Length: > 0 } text ? text : "0");
        }
        public Import Close(TableRow[] rows, Func<TableLine[], bool> same)
        {
            if (Problem.Length > 0) return new([], Problem);
            // The length of a basic section comes later and has no part in its own result.
            var trial = rows.Select(row => new TableRow(row)).ToArray();
            foreach (var row in trial) if (row.Text("type") == Basic) row.TryAdd("length", "1000");
            return same(Table.Analyze(trial)) ? new(rows, "") : new([], Differs);
        }
    }

    internal static Import FromSection(SectionAnalysis source)
    {
        if (source.Result is not { } result || source.Volume is not { } volume) return new([], "분석되지 않은 구간입니다");
        var writer = new Writer();
        TableRow row = new() { ["type"] = Basic };
        var applied = source.Applied;
        writer.Put(row, "name", applied.Text(SectionField.Segment));
        writer.Put(row, "region", applied.Text(SectionField.Area));
        writer.Put(row, "speed", applied.Text(SectionField.Design));
        writer.Put(row, "lanes", applied.Value(SectionField.Lanes) / 2);
        writer.Put(row, "main", volume);
        writer.Mix(row, key => applied.Text(SectionKeys.First(pair => pair.Own == key).Field));
        foreach (var (key, field) in SectionKeys)
            if (!row.Has(key) && applied.ContainsKey(field) && applied.Text(field) != key switch { "width" => "3.5", "clearance" => "1.5", "obstacle" => "한쪽", "other" => "1", _ => "0" })
                writer.Put(row, key, applied.Text(field));
        return writer.Close([row], lines => lines[0] is { Calculated: true } line && line.Results["ownLos"] == result.Los && line.Results["ratio"] == Up(result.Vc, 2) &&
            Math.Abs(line.Capacity * result.Fhv - result.Capacity) < 1e-6 && line.Results["ownDensity"] == (result.DensityValue is { } density ? Up(density, 1) : None));
    }

    // The name of a place, without the interchange when the place already names it.
    internal static string Place(string interchange, string point) =>
        point.Contains(interchange, StringComparison.Ordinal) ? point : point.Length == 0 ? interchange : $"{interchange} {point}";

    // The points of one direction of an interchange, with the mainline between them.
    internal static Import FromPoints(IReadOnlyList<TableLine> points)
    {
        var writer = new Writer();
        var rows = new List<TableRow>();
        var places = new List<int>();
        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            // The distance is measured between the noses. The influence areas take 100 m of it at each end.
            var merge = point.T("type") == ConnectorTable.Merge;
            var distance = point.N("distance");
            var overlaps = point.Has("distance") && distance <= 2 * Influence * ShortSide;
            if (rows.Count > 0 && !(merge && overlaps))
            {
                var between = new TableRow { ["type"] = Basic };
                if (point.Has("ic")) writer.Put(between, "name", point.T("ic") + " 안");
                if (merge && point.Has("distance")) writer.Put(between, "length", distance - 2 * Influence * ShortSide);
                rows.Add(between);
            }
            var row = new TableRow { ["type"] = merge ? Merge : Diverge };
            writer.Put(row, "name", Place(point.T("ic"), point.T("point").Length > 0 ? point.T("point") : point.T("type")));
            writer.Put(row, merge ? "entry" : "exit", point.T("ramp"));
            writer.Mix(row, point.T);
            foreach (var (own, key) in PointKeys)
                if (!row.Has(own) && point.Has(key) && !point.Unused.Contains(key)) writer.Put(row, own, point.T(key));
            // The length between them cannot tell a distance that the influence areas already cover.
            if (overlaps) writer.Put(row, "distance", point.T("distance"));
            places.Add(rows.Count);
            rows.Add(row);
        }
        var result = writer.Close(rows.ToArray(), lines => points.Zip(places.Select(place => lines[place])).All(pair => Same(pair.First, pair.Second)));
        return result.Problem == Differs && points.Any(Paired)
            ? new([], "인접 연결로를 직접 넣은 지점이라 원래 결과와 같게 계산할 수 없습니다. 접속부 분석에 앞뒤 두 지점을 함께 넣으세요") : result;

        static bool Paired(TableLine point) => point.N("distance") is > 0 and <= AdjacentLimit;
        // 5.4: this table takes the lower of the point alone and with the ramp beside it.
        static bool Same(TableLine point, TableLine line)
        {
            var expected = point;
            if (Paired(point))
            {
                var alone = new TableRow(point.Applied);
                foreach (var key in new[] { "distance", "adjacent" }) alone.Remove(key);
                if (new ConnectorTable().Analyze([alone])[0] is { Calculated: true } single && Worse(single, point)) expected = single;
            }
            return line.Calculated && line.Results["ownLos"] == expected.Grade && line.Results["ownDensity"] == expected.Results["density"] &&
                line.Results["ratio"] == Highest(expected);
        }
    }

    private static string Highest(TableLine point) => new[] { "mainRatio", "rampRatio", "areaRatio" }.Select(key => point.Results[key]).MaxBy(Parse)!;

    internal static Import FromWeaving(TableLine source)
    {
        var writer = new Writer();
        var side = source.T("shape") == WeavingTable.RampRamp;
        TableRow row = new() { ["type"] = side ? Side : Weaving };
        decimal N(string key) => (decimal)source.N(key);
        var through = side ? 0 : N("through");
        writer.Put(row, "name", Place(source.T("ic"), source.T("point")));
        writer.Put(row, "entry", N("entry") + through);
        writer.Put(row, "exit", N("exit") + through);
        writer.Mix(row, source.T);
        string[] shared = ["region", "length", "grade", "gradeLength", "weavingSpeed"];
        foreach (var key in shared) if (source.Has(key)) writer.Put(row, key, source.T(key));
        if (!side)
        {
            writer.Put(row, "main", N("main") + N("exit"));
            foreach (var (own, key) in new[] { ("speed", "speed"), ("lanes", "up"), ("rampLanes", "rampIn"), ("rampOut", "rampOut"), ("width", "width"), ("clearance", "clearance"), ("nonweavingSpeed", "nonweavingSpeed") })
                if (source.Has(key) && !source.Defaults.Contains(key)) writer.Put(row, own, source.T(key));
            if (through > 0) writer.Put(row, "through", through);
        }
        return writer.Close([row], lines => lines[0] is { Calculated: true } line && line.Results["ownLos"] == source.Grade &&
            line.Results["ownDensity"] == source.Results["density"] && line.Results["ratio"] == source.Results["ratio"]);
    }

    private static readonly string[] Continued = ["region", "speed", "lanes", "rampLanes", "rampSpeed", "main", "phf", "middle", "light", "heavy"];

    // Moves a section of a route to a gap between the others, or puts a new one there, and lets the volumes run on along the new order.
    // Every section keeps its own road and the volume that was typed on it. The volume at the start of the route stays at the start,
    // unless the section that comes there has a typed volume of its own.
    // The names of the routes stay in their rows, so a route between the rows of another one keeps its sections.
    internal static TableRow[] Arrange(IReadOnlyList<TableRow> source, int[] route, int from, string type, int gap)
    {
        var rows = source.Select(row => new TableRow(row)).ToList();
        if (route.Length == 0) return [new() { ["type"] = type }, .. rows.Where(row => row.Count > 0)];
        var before = new CorridorTable().Analyze(source);
        string[] naming = ["route", "direction"];
        var names = route.Select(i => naming.Where(rows[i].Has).Select(key => (Key: key, Value: rows[i][key])).ToArray()).ToList();
        var start = Array.FindIndex(route, i => Type(before[i]) is { Length: > 0 } and not Side);
        var derived = new Dictionary<TableRow, HashSet<string>>();
        var order = new List<TableRow>();
        foreach (var i in route)
        {
            var (row, old) = (rows[i], before[i]);
            foreach (var key in naming) row.Remove(key);
            var kept = derived[row] = [];
            foreach (var key in Continued)
            {
                if (key == "main" || row.Has(key) || old.Unused.Contains(key)) continue;
                // An empty share of heavy vehicles counted as none, and an empty PHF as that of the region.
                if (old.Has(key) ? !old.Inherited.Contains(key) && !(key == "phf" && old.Defaults.Contains(key)) : !old.Calculated || key is not ("light" or "heavy")) continue;
                row[key] = old.Has(key) ? old.T(key) : "0";
                kept.Add(key);
            }
            order.Add(row);
        }
        // What belongs to the route stays with its first section.
        var settings = new[] { "link", "drop", "jam" }.Select(key => (Key: key, Value: order[0].Remove(key, out var value) ? value : "")).Where(item => item.Value.Length > 0).ToArray();
        var origin = start < 0 ? null : order[start];
        if (from >= 0)
        {
            var moved = order[from];
            order.RemoveAt(from);
            order.Insert(gap > from ? gap - 1 : gap, moved);
        }
        else
        {
            var added = new TableRow { ["type"] = type };
            // A new first section has the conditions of the one below it. A collector road says nothing about the mainline.
            if (gap == 0)
                foreach (var key in new[] { "region", "speed", "lanes", "phf", "middle", "light", "heavy" })
                {
                    var next = key is not ("speed" or "lanes") ? before[route[0]] : type != Side && start >= 0 ? before[route[start]] : null;
                    if (next is not null && next.Has(key) && !next.Defaults.Contains(key) && !next.Unused.Contains(key)) added[key] = next.T(key);
                }
            order.Insert(gap, added);
            var place = gap < route.Length ? route[gap] : route[^1] + 1;
            rows.Insert(place, []);
            // The new row takes the names of the row that it pushes down, which goes on with them.
            if (gap < route.Length) names.Insert(gap + 1, []); else names.Add([]);
            route = [.. route.Take(gap), place, .. route.Skip(gap).Select(i => i + 1)];
        }
        foreach (var (key, value) in settings) order[0][key] = value;
        if (origin is not null && order.First(row => row.Text("type") is { Length: > 0 } and not Side) is var head && head != origin && !head.Has("main") && origin.Remove("main", out var volume))
            head["main"] = volume;
        for (var i = 0; i < route.Length; i++)
        {
            rows[route[i]] = order[i];
            foreach (var (key, value) in names[i]) order[i][key] = value;
        }
        LeaveOut(rows, route, derived);
        return rows.ToArray();
    }

    // Leaves out what the sections above give, so that a later change above is followed.
    internal static TableRow[] Continue(IReadOnlyList<TableRow> above, IReadOnlyList<TableRow> added)
    {
        var rows = above.Concat(added).Select(row => new TableRow(row)).ToList();
        LeaveOut(rows, Enumerable.Range(above.Count, added.Count), []);
        return rows.Skip(above.Count).ToArray();
    }

    // A derived value was not typed. It is written only where the row would get another one.
    private static void LeaveOut(List<TableRow> rows, IEnumerable<int> places, Dictionary<TableRow, HashSet<string>> derived)
    {
        var table = new CorridorTable { Bare = true };
        foreach (var i in places)
        {
            var row = rows[i];
            var own = Continued.Where(row.ContainsKey).Select(key => (Key: key, Value: row[key])).ToArray();
            foreach (var (key, _) in own) row.Remove(key);
            var line = table.Analyze(rows.GetRange(0, i + 1))[i];
            foreach (var (key, value) in own)
            {
                var given = line.Has(key) ? line.T(key) : key is "light" or "heavy" ? "0" : key == "phf" ? line.T("region") == "도시" ? "0.9" : "0.95" : "";
                if (given != value || !line.Inherited.Contains(key) && !(derived.GetValueOrDefault(row)?.Contains(key) ?? false)) row[key] = value;
            }
        }
    }
}
