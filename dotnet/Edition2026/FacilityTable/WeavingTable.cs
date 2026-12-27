using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 엇갈림구간, chapter 4. The lane counts decide the type in tables 4-1 to 4-4.
public sealed class WeavingTable : FacilityTable
{
    public const string MainRamp = "본선–연결로", RampRamp = "연결로–연결로";
    private const string FormRampRamp = "연결로-연결로";
    internal const string Name = "weaving-table";
    public override string Facility => Name;
    public override string Title => "엇갈림구간";
    public override string Unit => "지점";
    public override int Limit => 30;
    public override string Hint => "차로수를 넣으면 유형이 정해지고 도면이 바뀝니다.";
    public override string Form => "interchange.xlsx";
    public override string Sheet => "IC분석";
    public override int FirstRow => 8;
    public override int SheetRows => 4;
    public override IReadOnlyList<(string, string)> Marks => InterchangeForm.Marks;
    public override IReadOnlyList<(string, int)> Groups { get; } = [("지점", 4), ("① 도로 조건", 8), ("② 교통량 (대/시)", 6), ("③ 분석 결과", 5)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("ic", "IC(JC)", 60, "A"),
        Text("point", "지점", 92, "D"),
        Choice("direction", "방향", 38, "C", "→", "←"),
        Choice("region", "지역", 44, "F", "도시", "지방", "관광"),
        Choice("shape", "형태", 96, "", MainRamp, RampRamp),
        Number("up", "본선\n앞", 38, "", 2, 5) with { Whole = true },
        Number("down", "본선\n뒤", 38, "", 2, 5) with { Whole = true },
        Number("rampIn", "진입\n연결로", 44, "", 1, 2) with { Whole = true },
        Number("rampOut", "진출\n연결로", 44, "", 1, 2) with { Whole = true },
        Result("type", "유형", 48),
        Number("speed", "설계속도\n(km/h)", 56, "G", 80, 120),
        Number("length", "길이\n(m)", 44, "H", 1, 3000),
        Number("main", "본선→\n본선", 52, "L", 0, 20000),
        Number("exit", "본선→\n연결로", 52, "L", 0, 20000) with { Offset = 1 },
        Number("entry", "연결로→\n본선", 54, "L", 0, 20000) with { Offset = 2 },
        Number("through", "연결로→\n연결로", 54, "L", 0, 20000) with { Offset = 3 },
        Number("phf", "PHF", 42, "T", .25, 1),
        Number("middle", "중차량\n(%)", 46, "M", 0, 100) with { OneDecimal = true },
        Result("ratio", "V/c", 42),
        Result("weavingRatio", "엇갈림\n교통량비", 56),
        Result("meanSpeed", "평균속도\n(km/h)", 56),
        Result("density", "밀도\n(pc/km/차로)", 78),
        Result("los", "서비스\n수준", 50),
        Number("light", "소형 중차량 (%)", 0, "U", 0, 100) with { Detail = true },
        Number("heavy", "대형 중차량 (%)", 0, "V", 0, 100) with { Detail = true },
        Number("grade", "경사 (%)", 0, "W", 0, 30) with { Detail = true },
        Number("gradeLength", "경사 길이 (m)", 0, "X", 0, 20000) with { Detail = true },
        Number("weavingSpeed", "조사속도 엇갈림 (km/h)", 0, "AA", 1, 150) with { Detail = true },
        Number("nonweavingSpeed", "조사속도 비엇갈림 (km/h)", 0, "AB", 1, 150) with { Detail = true },
        Number("width", "차로폭 (m)", 0, "AC", 2.75, 10) with { Detail = true },
        Number("clearance", "측방여유 (m)", 0, "AD", 0, 20) with { Detail = true },
    ];

    private static readonly (string Name, int Up, int Down, int In, int Out)[] Types =
    [
        ("A1-a", 2, 2, 1, 1), ("A1-b", 3, 3, 1, 1), ("A1-c", 4, 4, 1, 1), ("A2-a", 3, 3, 2, 2), ("A2-b", 4, 4, 2, 2),
        ("B1-a", 3, 2, 1, 2), ("B1-b", 4, 3, 1, 2), ("B1-c", 5, 4, 1, 2), ("B2-a", 2, 3, 2, 1), ("B2-b", 3, 4, 2, 1), ("B2-c", 4, 5, 2, 1),
    ];

    private static string? TypeOf(TableLine line) => Types.FirstOrDefault(type =>
        (type.Up, type.Down, type.In, type.Out) == ((int)line.N("up"), (int)line.N("down"), (int)line.N("rampIn"), (int)line.N("rampOut"))).Name;

    internal override IEnumerable<(string, int, string)> FormExtras(TableLine line)
    {
        if ((line.T("shape") == RampRamp ? FormRampRamp : TypeOf(line)) is { } type) yield return ("B", 0, type);
    }

    // Empty rows are left out of the form.
    internal override int[] FormOrder(TableLine[] lines) => Enumerable.Range(0, lines.Length).Where(i => lines[i].Applied.Count > 0).ToArray();

    internal override bool ReadForm(TableRow row, Func<string, int, string> cell)
    {
        var type = cell("B", 0);
        if (type == FormRampRamp) { row["shape"] = RampRamp; return true; }
        var known = Types.FirstOrDefault(item => item.Name == type);
        if (known.Name is null) return false;
        row["shape"] = MainRamp;
        row["up"] = $"{known.Up}";
        row["down"] = $"{known.Down}";
        row["rampIn"] = $"{known.In}";
        row["rampOut"] = $"{known.Out}";
        return true;
    }

    protected override void Resolve(TableLine[] lines)
    {
        TableLine? above = null;
        foreach (var line in lines)
        {
            if (line.Applied.Count == 0) continue;
            if (above is not null && !line.Has("ic"))
                foreach (var key in new[] { "ic", "direction", "region", "speed" }) line.Inherit(key, above.T(key));
            above = line;
            if (line.Applied.TryAdd("shape", MainRamp)) line.Defaults.Add("shape");
            var ramps = line.T("shape") == RampRamp;
            if (ramps) line.Unused.UnionWith(["up", "down", "rampIn", "rampOut", "speed", "main", "through", "nonweavingSpeed", "width", "clearance"]);
            var type = ramps ? null : TypeOf(line);
            line.Results["type"] = ramps ? None : type ?? "";
            line.Name = $"{line.T("ic")} {line.T("direction")} · {(ramps ? RampRamp : type ?? "유형 미정")}".Trim();
            Analyze(line, type, ramps);
        }
    }

    private static void Analyze(TableLine line, string? type, bool ramps)
    {
        double exit = line.N("exit"), entry = line.N("entry"), main = ramps ? 0 : line.N("main"), through = ramps ? 0 : line.N("through");
        string[] required = ramps ? ["length", "exit", "entry", "middle"] : ["up", "down", "rampIn", "rampOut", "speed", "length", "main", "exit", "entry", "middle"];
        var missing = required.Where(key => !line.Has(key)).ToArray();
        if (exit + entry + main + through <= 0) { line.Needed.UnionWith(missing); return; }
        // The region only chooses the handbook PHF. A surveyed PHF needs no region.
        if (!line.Has("region") && !line.Has("phf")) { line.Fail("지역(도시·지방·관광)을 고르세요.", "region"); return; }
        if (missing.Length > 0) { line.Fail(missing.Length == 1 && missing[0] == "length" ? "엇갈림 길이를 넣으세요." : "차로수·속도·길이·교통량·중차량을 넣으세요(없으면 0).", missing); return; }
        if (!ramps && type is null) { line.Fail("편람 4장에 없는 차로 구성입니다. 차로수를 확인하세요.", "up", "down", "rampIn", "rampOut"); return; }
        if (!ramps && line.Has("weavingSpeed") != line.Has("nonweavingSpeed")) { line.Fail("조사속도는 두 칸 모두 넣으세요.", "weavingSpeed", "nonweavingSpeed"); return; }
        if (line.N("grade") >= 2 && line.N("gradeLength") <= 0) { line.Fail("경사 길이를 넣으세요.", "gradeLength"); return; }
        if (line.N("light") + line.N("middle") + line.N("heavy") > 100) { line.Fail("소형·중형·대형 합은 100% 이하여야 합니다."); return; }

        var phf = line.Default("phf", line.T("region") == "도시" ? .9 : .95);
        var heavy = HighwayAnalysis.HeavyVehicles((decimal)line.N("grade"), (decimal)line.N("gradeLength"),
            (decimal)line.N("light"), (decimal)line.N("middle"), (decimal)line.N("heavy")).Factor;
        double scale = 1 / (heavy * phf), weaving = (exit + entry) * scale, total = weaving + (main + through) * scale, length = line.N("length");
        line.Calculated = true;
        if (ramps) RampRampResult(line, total, length);
        else MainRampResult(line, Types.First(item => item.Name == type), scale, weaving, total, length);
        line.Results["los"] = line.Grade!;
        decimal N(string key) => (decimal)line.N(key);
        decimal? Speed(string key) => line.Has(key) ? N(key) : null;
        line.Source = new WeavingInput
        {
            Name = line.Name, Facility = ramps ? WeavingFacility.RampRamp : WeavingFacility.MainlineRamp, MainUp = ramps ? 4 : (int)N("up"), MainDown = ramps ? 3 : (int)N("down"),
            RampUp = ramps ? 1 : (int)N("rampIn"), RampDown = ramps ? 2 : (int)N("rampOut"), DesignSpeed = ramps ? 100 : (int)N("speed"), Length = N("length"),
            LaneWidth = line.Has("width") ? N("width") : 3.5m, Shoulder = line.Has("clearance") ? N("clearance") : 1.5m, Grade = N("grade"), GradeLength = N("gradeLength"),
            Phf = N("phf"), Light = N("light"), Middle = N("middle"), Heavy = N("heavy"), MainThrough = ramps ? 0 : N("main"), Entry = ramps ? 0 : N("entry"), Exit = ramps ? 0 : N("exit"),
            RampThrough = ramps ? 0 : N("through"), RampOne = ramps ? N("exit") : 0, RampTwo = ramps ? N("entry") : 0, ObservedSpeed = ramps ? Speed("weavingSpeed") : null,
            ObservedWeaving = ramps ? null : Speed("weavingSpeed"), ObservedNonweaving = ramps ? null : Speed("nonweavingSpeed"),
        };
    }

    private static void RampRampResult(TableLine line, double total, double length)
    {
        var survey = line.N("weavingSpeed");
        var density = survey > 0 ? total / 2 / survey : 0;
        line.Grade = Round9(total) > 3000 ? "F" : survey > 0 ? Letter(density, [7.5, 12.5, 17.5, 25, 37.5]) : Letter(total, [1000, 1500, 2000, 2500, 3000]);
        line.Results["ratio"] = Up(total / 3000, 2);
        line.Results["weavingRatio"] = None;
        line.Results["meanSpeed"] = survey > 0 ? Down(survey, 1) : None;
        line.Results["density"] = survey > 0 ? Up(density, 1) : None;
        line.Metrics = [("교통류율", Up(total, 0) + " pc/h"), ("V/c", line.Results["ratio"])];
        line.AddNote(Round9(total) > 3000, "용량을 넘습니다. 차로 추가나 교통량 분산을 검토하세요.");
        line.AddNote(length < 150, "길이가 150m보다 짧습니다.");
        line.AddNote(Round9(total) is > 2800 and <= 3000, "편람 점검값 2,800을 넘습니다.");
    }

    private static void MainRampResult(TableLine line, (string Name, int Up, int Down, int In, int Out) type, double scale, double weaving, double total, double length)
    {
        int lanes = type.Up + type.In;
        double speed = line.N("speed"), ratio = weaving / total, perLane = total / lanes;
        var table = speed >= 120 ? 120 : speed >= 100 ? 100 : 80;
        var free = speed >= 100 ? speed : 80;
        var input = new WeavingInput { MainUp = type.Up, MainDown = type.Down, RampUp = type.In, RampDown = type.Out, DesignSpeed = table };
        var factors = WeavingAnalysis.Strength[input.TypeIndex * 2 + (table == 80 ? 0 : 1)];
        double Speed(int offset) => 30 + (free - 20) / (1 + factors[offset] * Math.Pow(1 + ratio, factors[offset + 1]) *
            Math.Pow(perLane, factors[offset + 2]) / Math.Pow(length, factors[offset + 3]));
        double sw = line.Has("weavingSpeed") ? line.N("weavingSpeed") : Speed(0), snw = line.Has("nonweavingSpeed") ? line.N("nonweavingSpeed") : Speed(4);
        var mean = total / (weaving / sw + (total - weaving) / snw);
        var density = perLane / mean;
        var width = HighwayAnalysis.WidthFactor(new HighwayInput
        {
            LaneWidth = (decimal)line.Default("width", 3.5), ShoulderClearance = (decimal)line.Default("clearance", 1.5),
        }, lanes);
        var capacityRatio = total / (width * WeavingAnalysis.Capacity(input, ratio, length));
        // The basic segments before and after must carry their own volume, or the weaving speed does not apply.
        double main = line.N("main"), basic = table switch { 80 => 2000, 100 => 2200, _ => 2300 };
        var basicRatio = Math.Max((main + line.N("exit")) / type.Up, (main + line.N("entry")) / type.Down) * scale / (basic * width);
        var over = Round9(basicRatio) > 1;
        line.Grade = over ? "F" : Letter(density, [6, 12, 17, 22, 27]);
        line.Results["ratio"] = Up(capacityRatio, 2);
        line.Results["weavingRatio"] = Up(ratio, 2);
        line.Results["meanSpeed"] = over ? None : Down(mean, 1);
        line.Results["density"] = over ? None : Up(density, 1);
        line.Metrics =
        [
            ("밀도", line.Results["density"] + (over ? "" : " pc/km/차로")), ("평균속도", line.Results["meanSpeed"] + (over ? "" : " km/h")),
            ("엇갈림 V/c", line.Results["ratio"]), ("기본구간 V/c", Up(basicRatio, 2)), ("엇갈림 교통량비", line.Results["weavingRatio"]),
            ("총 교통류율", Up(total, 0) + " pc/h"),
        ];
        line.AddNote(speed != table && speed > 100, $"속도식은 {speed:0}, 용량은 {table} 기준을 썼습니다.");
        line.AddNote(speed != table && speed < 100, $"설계속도 {speed:0}에 {table} 기준을 썼습니다.");
        line.AddNote(over, "기본구간 용량을 넘어 F입니다.");
        line.AddNote(!over && Round9(capacityRatio) > 1, "엇갈림 용량을 넘습니다. 길이나 차로 추가를 검토하세요. 등급은 밀도 기준입니다.");
        line.AddNote(length > 750, "엇갈림 길이가 750m를 넘습니다. 합류와 분류로 나누어 분석하세요.");
        line.AddNote(length < 200, "길이가 200m보다 짧습니다.");
        line.AddNote(Round9(weaving) > 2800, "엇갈림 교통류율이 2,800을 넘습니다.");
        line.AddNote(Round9(ratio) > (lanes == 3 ? .5 : lanes == 4 ? .45 : .4), "엇갈림비 한계를 넘습니다.");
        line.AddNote(Round9(perLane) > 2000, "차로당 2,000을 넘습니다.");
        line.AddNote(length < 150 || length is > 600 and <= 750 || Round9(ratio) > .4, "용량표 범위 밖이라 V/c에 끝값을 썼습니다.");
    }

    public override (object Input, object Result)? Detail(TableLine line) => line.Source is WeavingInput input &&
        Try(() => WeavingAnalysis.Calculate(input)) is { } result && result.Selected.Los == line.Grade &&
        (line.Results["density"] == None || line.Results["density"] == Up(result.Selected.Density ?? 0, 1)) ? (input, result) : null;

    public static TableRow[]? FromDetail(WeavingInput input)
    {
        if (input.Mode != WeavingMode.Operation || input.PassengerPercent is not null || input.MainKhcsSpeed is not null ||
            Try(() => WeavingAnalysis.Calculate(input)) is not { } expected) return null;
        var table = new WeavingTable();
        var row = new TableRow();
        var ramps = input.IsRampRamp;
        if (ramps && !input.HasManualRampGeometry) return null;
        var kept = table.Put(row, "ic", input.Name) && table.Put(row, "shape", ramps ? RampRamp : MainRamp) && table.Put(row, "length", input.Length) && table.Put(row, "phf", input.Phf) &&
            table.Put(row, "middle", input.Middle) && (input.Light == 0 || table.Put(row, "light", input.Light)) && (input.Heavy == 0 || table.Put(row, "heavy", input.Heavy)) &&
            (input.Grade == 0 || table.Put(row, "grade", input.Grade) && table.Put(row, "gradeLength", input.GradeLength));
        if (ramps) kept &= table.Put(row, "exit", input.RampOne) && table.Put(row, "entry", input.RampTwo) && (input.ObservedSpeed is null || table.Put(row, "weavingSpeed", input.ObservedSpeed));
        else kept &= table.Put(row, "up", input.MainUp) && table.Put(row, "down", input.MainDown) && table.Put(row, "rampIn", input.RampUp) && table.Put(row, "rampOut", input.RampDown) &&
            table.Put(row, "speed", input.DesignSpeed) && table.Put(row, "main", input.MainThrough) && table.Put(row, "exit", input.Exit) && table.Put(row, "entry", input.Entry) &&
            table.Put(row, "through", input.RampThrough) && (input.LaneWidth == 3.5m || table.Put(row, "width", input.LaneWidth)) && (input.Shoulder == 1.5m || table.Put(row, "clearance", input.Shoulder)) &&
            (input.ObservedWeaving is null || table.Put(row, "weavingSpeed", input.ObservedWeaving)) && (input.ObservedNonweaving is null || table.Put(row, "nonweavingSpeed", input.ObservedNonweaving));
        return kept && table.Analyze([row])[0] is { Calculated: true } line && line.Grade == expected.Selected.Los &&
            (line.Results["density"] == None || line.Results["density"] == Up(expected.Selected.Density ?? 0, 1)) ? [row] : null;
    }

    // A section over 750 m is analysed as a merge and a diverge.
    internal static bool Splits(TableLine line) => line.T("shape") == MainRamp && line.N("length") > 750;

    // The two points of a long section for the connector table. The ramp speed and the auxiliary lanes are not known here.
    internal static TableRow[] Split(TableLine line)
    {
        var table = new ConnectorTable();
        TableRow merge = new(), diverge = new();
        double main = line.N("main"), exit = line.N("exit"), entry = line.N("entry"), through = line.N("through");
        table.Put(merge, "ic", line.Has("ic") ? line.T("ic") : "IC 1");
        table.Put(merge, "type", ConnectorTable.Merge);
        table.Put(diverge, "type", ConnectorTable.Diverge);
        foreach (var key in new[] { "region", "speed" }) table.Put(merge, key, line.T(key));
        table.Put(merge, "lanes", line.T("up"));
        table.Put(merge, "main", main + exit);
        foreach (var (row, lanes, ramp, name) in new[] { (merge, "rampIn", entry + through, "유입"), (diverge, "rampOut", exit + through, "유출") })
        {
            table.Put(row, "direction", line.Has("direction") ? line.T("direction") : "→");
            table.Put(row, "point", $"{line.T("point")} {name}".Trim());
            table.Put(row, "rampLanes", line.T(lanes));
            table.Put(row, "ramp", ramp);
            foreach (var key in new[] { "middle", "light", "heavy", "grade", "gradeLength" }) if (line.Has(key)) table.Put(row, key, line.T(key));
            if (line.Has("phf") && !line.Defaults.Contains("phf")) table.Put(row, "phf", line.T("phf"));
        }
        table.Put(diverge, "distance", line.T("length"));
        return [merge, diverge];
    }
}
