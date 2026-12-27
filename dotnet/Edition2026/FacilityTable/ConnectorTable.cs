using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 연결로 접속부, chapter 3. The points of one interchange share the region and the mainline speed.
// Values pass from point to point in the direction of travel: every → point in table order, then every ← point.
public sealed class ConnectorTable : FacilityTable
{
    public const string Diverge = "유출", Merge = "유입";
    internal const string Name = "connector-table";
    public override string Facility => Name;
    public override string Title => "연결로 접속부";
    // The name, region and mainline speed of the one interchange that the table shows. Null when the rows carry their own.
    private readonly TableRow? shared;
    public override bool Letters => shared is not null;
    public override string RowName(int section) => shared is null ? base.RowName(section) : section < 26 ? $"{(char)('A' + section)}" : $"{section + 1}";

    public ConnectorTable() : this(null) { }

    internal ConnectorTable(TableRow? shared)
    {
        this.shared = shared;
        if (shared is null) return;
        Groups = [("지점", 2), ..Groups.Skip(1)];
        Columns = Columns.Select(column => column.Key switch
        {
            "ic" => column with { Hidden = true },
            "region" or "speed" => column with { Detail = true },
            "point" => column with { Detail = true, Title = "지점 이름" },
            _ => column,
        }).ToArray();
    }

    public override string Unit => "지점";
    public override int Limit => 30;
    public override string Hint => "도면과 표는 같은 값입니다. 어느 쪽에서 고쳐도 됩니다.";
    public override string Form => "interchange.xlsx";
    public override string Sheet => "IC분석";
    public override int FirstRow => 8;
    public override int SheetRows => 4;
    public override IReadOnlyList<(string, string)> Marks => InterchangeForm.Marks;
    public override IReadOnlyList<(string, int)> Groups { get; } = [("지점", 6), ("① 도로 조건", 5), ("② 교통량", 5), ("③ 분석 결과", 6)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("ic", "IC(JC)", 80, "A"),
        Choice("region", "지역", 48, "F", "도시", "지방", "관광"),
        Number("speed", "본선 속도\n(km/h)", 60, "G", 40, 120),
        Text("point", "지점", 70, "D"),
        Choice("type", "유형", 50, "", Diverge, Merge),
        Choice("direction", "방향", 40, "C", "→", "←"),
        Number("lanes", "본선\n차로수", 50, "J", 2, 4) with { Whole = true },
        Number("rampLanes", "연결로\n차로수", 50, "J", 1, 2) with { Whole = true, Offset = 1 },
        Number("rampSpeed", "연결로 속도\n(km/h)", 70, "J", 20, 120) with { Offset = 2 },
        Number("length", "가·감속차로\n(m)", 72, "H", 1, 3000),
        Number("distance", "인접 거리\n(m)", 60, "J", 0, 10000) with { Offset = 3 },
        Number("main", "본선\n(대/시)", 62, "L", 0, 20000),
        Number("ramp", "연결로\n(대/시)", 62, "L", 0, 20000) with { Offset = 1 },
        Number("adjacent", "인접 연결로\n(대/시)", 72, "L", 0, 20000) with { Offset = 2 },
        Number("phf", "PHF", 42, "T", .25, 1),
        Number("middle", "중차량\n(%)", 48, "M", 0, 100) with { OneDecimal = true },
        Result("influence", "영향권\n(pc/h)", 62),
        Result("mainRatio", "본선\nV/c", 50),
        Result("rampRatio", "연결로\nV/c", 50),
        Result("areaRatio", "영향권\nV/c", 50),
        Result("density", "밀도\n(pc/km/차로)", 80),
        Result("los", "서비스\n수준", 50),
        Number("light", "소형 중차량 (%)", 0, "U", 0, 100) with { Detail = true },
        Number("heavy", "대형 중차량 (%)", 0, "V", 0, 100) with { Detail = true },
        Number("rampMiddle", "연결로 중형 중차량 (%)", 0, "M", 0, 100) with { Detail = true, Offset = 1 },
        Number("adjacentMiddle", "인접 연결로 중형 중차량 (%)", 0, "M", 0, 100) with { Detail = true, Offset = 2 },
        Number("grade", "본선 경사 (%)", 0, "W", 0, 30) with { Detail = true },
        Number("gradeLength", "본선 경사 길이 (m)", 0, "X", 0, 20000) with { Detail = true },
        Number("rampGrade", "연결로 경사 (%)", 0, "W", 0, 30) with { Detail = true, Offset = 1 },
        Number("rampGradeLength", "연결로 경사 길이 (m)", 0, "X", 0, 20000) with { Detail = true, Offset = 1 },
        Number("adjacentGrade", "인접 연결로 경사 (%)", 0, "W", 0, 30) with { Detail = true, Offset = 2 },
        Number("adjacentGradeLength", "인접 연결로 경사 길이 (m)", 0, "X", 0, 20000) with { Detail = true, Offset = 2 },
        Number("secondLength", "2차로 연결로 추가길이 L2 (m)", 0, "Y", 0, 3000) with { Detail = true },
        Choice("decelerationLanes", "2차로 분류의 감속차로 수", 0, "Z", "1개", "2개") with { Detail = true },
    ];

    // Table rows in the order a vehicle passes them, interchange by interchange. Empty rows are passed over.
    private static int[] Passing(TableLine[] lines)
    {
        var order = new List<int>();
        for (var start = 0; start < lines.Length;)
        {
            var end = start + 1;
            while (end < lines.Length && !StartsInterchange(lines[end])) end++;
            order.AddRange(Enumerable.Range(start, end - start).Where(i => lines[i].Applied.Count > 0).OrderBy(i => lines[i].T("direction") == "←" ? 1 : 0));
            start = end;
        }
        return order.ToArray();
    }

    private static bool StartsInterchange(TableLine line) => line.Has("ic") && !line.Inherited.Contains("ic");
    internal override int[] FormOrder(TableLine[] lines) => Passing(lines);

    // The form names the interchange on the first point passed, which need not be the first row of the table.
    internal override TableRow FormRow(TableLine[] lines, IReadOnlyList<TableRow> rows, int index)
    {
        var head = index;
        while (head > 0 && !rows[head].Has("ic")) head--;
        var end = head + 1;
        while (end < rows.Count && !rows[end].Has("ic")) end++;
        var first = Enumerable.Range(head, end - head).Where(i => rows[i].Count > 0).OrderBy(i => lines[i].T("direction") == "←" ? 1 : 0).First();
        if (first == head || index != first && index != head) return rows[index];
        var row = new TableRow(rows[index]);
        if (index == head) row.Remove("ic");
        else foreach (var key in new[] { "ic", "region", "speed" }) if (rows[head].TryGetValue(key, out var value)) row.TryAdd(key, value);
        return row;
    }

    internal override IEnumerable<(string, int, string)> FormExtras(TableLine line)
    {
        if (line.Has("type")) yield return ("B", 0, line.T("type") == Merge ? "합류" : "분류");
    }

    internal override bool ReadForm(TableRow row, Func<string, int, string> cell)
    {
        var type = cell("B", 0);
        if (type is not ("합류" or "분류")) return false;
        row["type"] = type == "합류" ? Merge : Diverge;
        return true;
    }

    // The form lists the points as they are passed. The table groups them: exits A and B, then entrances C and D.
    internal override List<TableRow> ArrangeForm(List<TableRow> rows)
    {
        var result = new List<TableRow>();
        for (var start = 0; start < rows.Count;)
        {
            var end = start + 1;
            while (end < rows.Count && !rows[end].Has("ic")) end++;
            var group = rows[start..end];
            for (var i = 1; i < group.Count; i++)
                if (!group[i].Has("direction") && group[i - 1].TryGetValue("direction", out var direction)) group[i]["direction"] = direction;
            var sorted = group.OrderBy(row => row.Text("type") == Diverge ? 0 : 1).ToList();
            static IEnumerable<TableRow> Pass(List<TableRow> rows) => rows.OrderBy(row => row.Text("direction") == "←" ? 1 : 0);
            // Do not let the first point take a region or speed that it did not have on the form.
            var gives = sorted[0] != group[0] && new[] { "region", "speed" }.Any(key => sorted[0].Has(key) && !group[0].Has(key));
            if (!gives && Pass(sorted).SequenceEqual(group))
            {
                if (sorted[0] != group[0])
                    foreach (var key in new[] { "ic", "region", "speed" })
                        if (group[0].TryGetValue(key, out var value) && sorted[0].TryAdd(key, value) && key == "ic") group[0].Remove(key);
                group = sorted;
            }
            result.AddRange(group);
            start = end;
        }
        return result;
    }

    protected override void Resolve(TableLine[] lines)
    {
        var order = Passing(lines);
        if (shared is not null && lines.Length > 0)
            foreach (var key in new[] { "ic", "region", "speed" }) lines[0].Inherit(key, shared.Text(key));
        var heads = new int[lines.Length];
        for (var i = 1; i < lines.Length; i++) heads[i] = StartsInterchange(lines[i]) ? i : heads[i - 1];
        for (var n = 0; n < order.Length; n++)
        {
            var line = lines[order[n]];
            var head = lines[heads[order[n]]];
            if (line != head) line.Inherit("ic", head.T("ic"));
            // The region and the mainline speed pass on like the other values. The first point passed takes them from the interchange.
            var before = n > 0 && heads[order[n - 1]] == heads[order[n]] ? lines[order[n - 1]] : head;
            foreach (var key in new[] { "region", "speed" }) line.Inherit(key, before.T(key));
        }
        for (var n = 0; n < order.Length; n++)
        {
            var line = lines[order[n]];
            if (!line.Has("type")) continue;
            // The form copies from the block right above unless a new interchange starts there.
            var before = n > 0 && heads[order[n - 1]] == heads[order[n]] ? lines[order[n - 1]] : null;
            var after = n + 1 < order.Length && heads[order[n]] == heads[order[n + 1]] ? lines[order[n + 1]] : null;
            var merge = line.T("type") == Merge;
            if (before is not null)
            {
                line.Inherit("rampSpeed", before.T("rampSpeed"));
                if (before.T("direction") == line.T("direction"))
                {
                    line.Inherit("lanes", before.T("lanes"));
                    line.Inherit("main", Continuing(before));
                    if (merge && before.T("type") == Diverge) line.Inherit("adjacent", before.T("ramp"));
                }
            }
            if (!merge && after is { } next && next.T("type") == Merge && next.T("direction") == line.T("direction"))
            {
                line.Inherit("distance", next.T("distance"));
                line.Inherit("adjacent", next.T("ramp"));
            }
        }
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var ic = line.T("ic");
            var letter = i - heads[i];
            line.Name = shared is null ? $"{(char)('A' + letter % 26)} · {ic} {line.T("type")} {line.T("direction")}".Replace("  ", " ").Trim()
                : $"{RowName(i)} · {line.T("type") switch { Diverge => "유출 (분류)", Merge => "유입 (합류)", _ => "지점" }} {line.T("direction")}".Trim();
            if (line.Has("type")) Analyze(line);
            else if (new[] { "lanes", "length", "main", "ramp" }.Any(line.Has)) line.Fail("유형을 고르세요.", "type");
        }
    }

    private static ConnectorInput Source(TableLine line, bool merge, bool paired)
    {
        decimal N(string key, string fallback = "") => (decimal)line.N(fallback.Length == 0 || line.Has(key) ? key : fallback);
        ConnectorTraffic Traffic(string volume, string middle, string grade) => new(N(volume), N(middle, "middle"), N("light"), N("heavy"))
        {
            Grade = new(N(grade, "grade"), N(line.Has(grade) ? grade + "Length" : "gradeLength")),
        };
        return new()
        {
            Name = line.Name, Route = line.T("ic"), Type = merge ? ConnectorType.Merge : ConnectorType.Diverge, HasAdjacentRamp = paired,
            MainLanes = (int)N("lanes"), RampLanes = (int)N("rampLanes"), MainSpeed = N("speed"), RampSpeed = N("rampSpeed"), Length = N("length"),
            SecondLength = N("secondLength"), Distance = N("distance"), Slope = N("grade"), SlopeLength = N("gradeLength"), Phf = N("phf"),
            Main = Traffic("main", "middle", "grade"), Ramp = Traffic("ramp", "rampMiddle", "rampGrade"),
            Adjacent = paired ? Traffic("adjacent", line.Has("adjacentMiddle") ? "adjacentMiddle" : "rampMiddle", "adjacentGrade") : new(),
        };
    }

    public override (object Input, object Result)? Detail(TableLine line) => line.Source is ConnectorInput input &&
        Try(() => ConnectorAnalysis.Calculate(input)) is { } result && result.Los == line.Grade &&
        (result.Density is { } density ? line.Results["density"] == Up(density, 1) : line.Results["density"] == None) ? (input, result) : null;

    // One point for an input of the detail page.
    public static TableRow[]? FromDetail(ConnectorInput input)
    {
        if (input is not { Mode: HighwayMode.Operation, Side: ConnectorSide.Right, ChangesMainlineLanes: false, PairedJunctionDistance: 0, Major: null } ||
            Try(() => ConnectorAnalysis.Calculate(input)) is not { } expected) return null;
        ConnectorTraffic main = input.Main, ramp = input.Ramp, adjacent = input.Adjacent;
        if (ramp.Light != main.Light || ramp.Heavy != main.Heavy || input.HasAdjacentRamp && (adjacent.Light != main.Light || adjacent.Heavy != main.Heavy)) return null;
        var table = new ConnectorTable();
        var row = new TableRow();
        bool Grade(ConnectorTraffic traffic, string key) => traffic.Grade is not { } grade || table.Put(row, key, grade.Percent) && (grade.Length == 0 || table.Put(row, key + "Length", grade.Length));
        var kept = table.Put(row, "ic", input.Route.Trim().Length > 0 ? input.Route : input.Name) && table.Put(row, "type", input.Type == ConnectorType.Merge ? Merge : Diverge) &&
            table.Put(row, "direction", "→") && table.Put(row, "speed", input.MainSpeed) && table.Put(row, "lanes", input.MainLanes) && table.Put(row, "rampLanes", input.RampLanes) &&
            table.Put(row, "rampSpeed", input.RampSpeed) && table.Put(row, "length", input.Length) && table.Put(row, "main", main.Volume) && table.Put(row, "ramp", ramp.Volume) &&
            table.Put(row, "phf", input.Phf) && table.Put(row, "middle", main.Middle) && (ramp.Middle == main.Middle || table.Put(row, "rampMiddle", ramp.Middle)) &&
            (main.Light == 0 || table.Put(row, "light", main.Light)) && (main.Heavy == 0 || table.Put(row, "heavy", main.Heavy)) &&
            (input.Slope == 0 || table.Put(row, "grade", input.Slope) && table.Put(row, "gradeLength", input.SlopeLength)) &&
            Grade(main, "grade") && Grade(ramp, "rampGrade") && (input.RampLanes == 1 || table.Put(row, "secondLength", input.SecondLength));
        if (input.HasAdjacentRamp)
            kept &= table.Put(row, "distance", input.Distance) && table.Put(row, "adjacent", adjacent.Volume) &&
                (adjacent.Middle == ramp.Middle || table.Put(row, "adjacentMiddle", adjacent.Middle)) && Grade(adjacent, "adjacentGrade");
        return kept && table.Analyze([row])[0] is { Calculated: true } line && line.Grade == expected.Los &&
            (expected.Density is not { } density || line.Results["density"] == Up(density, 1)) ? [row] : null;
    }

    // The mainline volume that goes on past a point.
    internal static string After(TableLine line) => Continuing(line);
    private static string Continuing(TableLine line)
    {
        if (!line.Has("main") || !line.Has("ramp")) return "";
        var value = (decimal)line.N("main") + (line.T("type") == Merge ? 1 : -1) * (decimal)line.N("ramp");
        return value < 0 ? "" : value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void Analyze(TableLine line)
    {
        var merge = line.T("type") == Merge;
        double main = line.N("main"), ramp = line.N("ramp");
        var second = line.N("rampLanes") == 2;
        if (!second) line.Unused.UnionWith(["secondLength", "decelerationLanes"]);
        else if (merge) line.Unused.Add("decelerationLanes");
        if (!line.Has("ramp") && !line.Has("length"))
        {
            string[] start = ["lanes", "rampLanes", "rampSpeed", "length", "main", "ramp", "middle"];
            line.Needed.UnionWith(start.Where(key => !line.Has(key)));
            return;
        }
        // The region only chooses the handbook PHF. A surveyed PHF needs no region.
        var missing = new[] { "lanes", "rampLanes", "rampSpeed", "length", "main", "ramp", "middle" }.Where(key => !line.Has(key)).ToArray();
        if (!line.Has("region") && !line.Has("phf")) { line.Fail("지역(도시·지방·관광)을 고르세요.", ["region", .. missing]); return; }
        if (!line.Has("speed")) { line.Fail("본선 속도를 넣으세요.", ["speed", .. missing]); return; }
        if (missing.Length > 0) { line.FailEmpty(missing); return; }
        if (!merge && ramp > main) { line.Fail("유출 교통량이 본선보다 큽니다.", "ramp"); return; }
        var oneDeceleration = !merge && line.T("decelerationLanes") == "1개";
        if (second && !line.Has("secondLength") && !oneDeceleration)
        {
            line.Fail(merge ? "상세값에 추가길이 L2를 넣으세요." : "상세값에 추가길이 L2를 넣거나 감속차로 1개를 고르세요.", "secondLength");
            return;
        }
        var paired = line.N("distance") is > 0 and <= 500;
        if (paired && !line.Has("adjacent")) { line.Fail("인접 연결로 교통량을 넣으세요.", "adjacent"); return; }
        foreach (var part in new[] { "grade", "rampGrade", "adjacentGrade" })
            if (line.N(part) >= 2 && line.N(part + "Length") <= 0) { line.Fail("경사 길이를 넣으세요.", part + "Length"); return; }
        if (line.N("light") + line.N("middle") + line.N("heavy") > 100) { line.Fail("소형·중형·대형 합은 100% 이하여야 합니다."); return; }

        var phf = line.Default("phf", line.T("region") == "도시" ? .9 : .95);
        line.Source = oneDeceleration ? null : Source(line, merge, paired);
        var middleRamp = line.Has("rampMiddle") ? line.N("rampMiddle") : line.N("middle");
        double Heavy(string part, double middle)
        {
            var own = line.Has(part);
            return HighwayAnalysis.HeavyVehicles((decimal)line.N(own ? part : "grade"), (decimal)line.N(own ? part + "Length" : "gradeLength"),
                (decimal)line.N("light"), (decimal)middle, (decimal)line.N("heavy")).Factor;
        }
        double lanes = line.N("lanes"), length = line.N("length"), speed = line.N("speed"), rampSpeed = line.N("rampSpeed");
        var vf = main / (phf * Heavy("grade", line.N("middle")));
        var vr = ramp / (phf * Heavy("rampGrade", middleRamp));
        var va = line.N("adjacent") / (phf * Heavy("adjacentGrade", line.Has("adjacentMiddle") ? line.N("adjacentMiddle") : middleRamp));
        var distance = Math.Max(line.N("distance"), 1);
        // Tables 3-2 and 3-4: the share of the mainline in the two lanes beside the ramp.
        var share = Math.Clamp(second ? lanes switch { 2 => 1, 3 => merge ? .6 : .45, _ => merge ? .386 : .268 }
            : lanes == 2 ? 1
            : merge ? lanes == 3 ? paired ? .726 - .000032 * (vr + vf) - .0291 * va / distance : .667 - .000064 * vr + .00002 * length
                : .498 - .000139 * vr + .0126 * length / rampSpeed
            : lanes == 3 ? paired ? .861 - .000085 * vf + .00985 * va / distance : .73 - .000033 * vf - .000175 * vr
                : .535 - .000004 * vf - .000111 * vr + .000013 * length, 0, 1);
        var beside = merge ? vf * share : vr + (vf - vr) * share;
        var area = merge ? beside + vr : beside;
        var mainRatio = (merge ? vf + vr : vf) / (lanes * (speed <= 90 ? 2100 : speed <= 100 ? 2200 : speed <= 110 ? 2250 : 2300));
        var rampRatio = vr / (line.N("rampLanes") * (rampSpeed <= 40 ? 1600 : rampSpeed <= 50 ? 1700 : rampSpeed <= 60 ? 1800 : rampSpeed <= 70 ? 1900 : 2000));
        var areaRatio = area / (merge ? 4600 : 4400);
        var effective = second && !oneDeceleration ? 2 * length + line.N("secondLength") : length;
        var density = Math.Max(0, merge ? .2048 + .003185 * vr + .005989 * beside - .00101 * effective : .5108 + .00589 * beside - .0043 * effective);
        var over = Round9(Math.Max(mainRatio, Math.Max(rampRatio, areaRatio))) > 1;
        var impossible = !merge && vr > vf;
        line.Calculated = true;
        line.Results["influence"] = Up(area, 0);
        line.Results["mainRatio"] = Up(mainRatio, 2);
        line.Results["rampRatio"] = Up(rampRatio, 2);
        line.Results["areaRatio"] = Up(areaRatio, 2);
        line.Results["density"] = over ? None : Up(density, 1);
        line.Grade = impossible ? null : over ? "F" : Letter(density, [6, 12, 17, 22]);
        line.Results["los"] = line.Grade ?? None;
        line.Metrics =
        [
            ("밀도", line.Results["density"] + (over ? "" : " pc/km/차로")), ("최대 V/c", Up(Math.Max(mainRatio, Math.Max(rampRatio, areaRatio)), 2)),
            ("본선 V/c", line.Results["mainRatio"]), ("연결로 V/c", line.Results["rampRatio"]), ("영향권 V/c", line.Results["areaRatio"]),
            ("영향권 교통류율", line.Results["influence"] + " pc/h"),
        ];
        line.AddNote(impossible, "환산한 유출 교통량이 본선보다 큽니다. 교통량과 중차량을 확인하세요.");
        line.AddNote(Round9(mainRatio) > 1, "본선 용량을 넘습니다. 본선 차로 추가를 검토하세요.");
        line.AddNote(Round9(areaRatio) > 1, "영향권 용량을 넘습니다. 가감속차로와 연결로 위치를 검토하세요.");
        line.AddNote(Round9(rampRatio) > 1, "연결로 용량을 넘습니다. 연결로 차로 추가를 검토하세요.");
    }
}

internal static class InterchangeForm
{
    internal static readonly (string, string)[] Marks = [("A7", "IC(JC)"), ("B7", "유형"), ("L7", "교통량(대/시)"), ("AD7", "측방여유(m)")];
}
