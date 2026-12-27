using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 보행자시설, chapter 13: walkways, stairways and waiting areas.
public sealed class PedestrianTable : FacilityTable
{
    private const string Walkway = "보행자도로", Stairway = "계단", Waiting = "대기공간";
    private static readonly double[] WalkwayLimits = [15, 25, 35, 50, 75], StairwayLimits = [15, 21, 30, 40, 50], WaitingLimits = [1.2, .96, .72, .48, .24];
    internal const string Name = "pedestrian-table";
    public override string Facility => Name;
    public override string Title => "보행자시설";
    public override string Unit => "지점";
    public override int Limit => 100;
    public override string Hint => "시설 방해폭원은 상세(+)에서 시설을 골라 더할 수 있습니다. 대기공간에는 최대 대기자 수를 넣습니다.";
    public override string Form => "transit-pedestrian-bicycle.xlsx";
    public override string Sheet => "보행";
    public override int FirstRow => 9;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "조사지점"), ("B7", "시설유형"), ("D7", "보행교통량(인/15분)"), ("Q7", "보행속도(m/분)")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("지점", 2), ("① 폭·면적", 4), ("② 보행자", 2), ("③ 분석 결과", 5)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("point", "조사지점", 150, "A"),
        Choice("kind", "시설 유형", 84, "B", Walkway, Stairway, Waiting),
        Number("width", "전체 폭\n(m)", 58, "E", .1, 200),
        Number("curb", "연석\n(m)", 50, "F", 0, 10),
        Number("obstruction", "시설 방해\n폭원(m)", 64, "G", 0, 50),
        Number("waiting", "대기공간\n면적(㎡)", 66, "I", .1, 100000),
        Number("people", "교통량(인/15분)\n· 대기자(인)", 104, "D", 0, 200000),
        Choice("target", "목표\n서비스수준", 70, "M", "A", "B", "C", "D", "E"),
        Result("effective", "유효폭\n(m)", 56),
        Result("flow", "보행교통류율\n(인/분/m)", 86),
        Result("space", "점유공간\n(㎡/인)", 66),
        Result("required", "필요 폭(m)\n· 면적(㎡)", 76),
        Result("los", "서비스\n수준", 50),
        Choice("minutes", "조사시간 (분)", 0, "P", "5", "10", "15") with { Detail = true },
        Number("walkingSpeed", "보행속도 (m/분)", 0, "Q", 1, 200) with { Detail = true },
        Number("hourly", "보행교통량 (인/시, 참고)", 0, "C", 0, 200000) with { Detail = true },
    ];

    protected override void Resolve(TableLine[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Applied.Count == 0) continue;
            if (i > 0 && line.Has("people"))
            {
                line.Inherit("kind", lines[i - 1].T("kind"));
                line.Inherit("target", lines[i - 1].T("target"));
            }
            line.Name = line.T("point");
            if (line.T("kind") == Waiting) line.Unused.UnionWith(["width", "curb", "obstruction", "minutes", "walkingSpeed"]);
            else if (line.Has("kind")) line.Unused.Add("waiting");
            if (line.T("kind") == Stairway) line.Unused.Add("walkingSpeed");
            Analyze(line);
        }
    }

    private static void Analyze(TableLine line)
    {
        if (!line.Has("people") && !line.Has("width") && !line.Has("waiting"))
        {
            line.Needed.UnionWith(line.Has("kind") ? ["people", line.T("kind") == Waiting ? "waiting" : "width"] : ["kind", "people"]);
            return;
        }
        if (!line.Has("kind")) { line.Fail("시설 유형을 고르세요.", "kind"); return; }
        if (!line.Has("people")) { line.Fail("보행교통량을 넣으세요.", "people"); return; }
        var people = line.N("people");
        var target = line.Has("target") ? line.T("target")[0] - 'A' : -1;
        if (line.T("kind") == Waiting)
        {
            if (!line.Has("waiting")) { line.Fail("대기공간 면적을 넣으세요.", "waiting"); return; }
            if (people <= 0) { line.Fail("최대 대기자 수를 넣으세요.", "people"); return; }
            double area = line.N("waiting"), space = area / people;
            line.Source = new PedestrianInput { Name = line.Name, Facility = PedestrianFacility.WaitingArea, Direct = true, Width = area, People = people };
            Show(line, Letter(space, WaitingLimits, ResultMeasure.HigherInclusive), None, None, Down(space, 2),
                target < 0 ? null : people * WaitingLimits[target], area, "면적", "㎡");
            return;
        }
        if (!line.Has("width")) { line.Fail("전체 폭을 넣으세요.", "width"); return; }
        double width = line.N("width"), blocked = line.N("curb") + line.N("obstruction"), effective = Round9(width - blocked);
        if (effective <= 0) { line.Fail("방해폭원이 전체 폭보다 큽니다.", "obstruction"); return; }
        var limits = line.T("kind") == Walkway ? WalkwayLimits : StairwayLimits;
        double minutes = line.Default("minutes", 15), flow = people / minutes / effective;
        line.Source = new PedestrianInput
        {
            Name = line.Name, Facility = line.T("kind") == Walkway ? PedestrianFacility.Walkway : PedestrianFacility.Stairway, Width = width,
            Obstruction = blocked, People = people, PeakMinutes = (int)minutes, WalkingSpeed = line.T("kind") == Walkway ? line.N("walkingSpeed") : 0,
        };
        var occupied = line.T("kind") == Walkway && line.Has("walkingSpeed") && flow > 0 ? Down(line.N("walkingSpeed") / flow, 2) : None;
        // The clear width is rounded up to 0.1 m before the obstructions are added.
        double? required = target < 0 ? null : ResultNumber.Quantize(people / minutes / limits[target], 1, ResultMeasure.LowerInclusive) + blocked;
        Show(line, Letter(flow, limits), Down(effective, 2), Up(flow, 1), occupied, required, width, "폭", "m");
        line.AddNote(minutes != 15, $"{minutes:0}분 조사값을 썼습니다.");
    }

    private static void Show(TableLine line, string grade, string effective, string flow, string space, double? required, double available, string what, string unit)
    {
        line.Calculated = true;
        line.Grade = line.Results["los"] = grade;
        line.Results["effective"] = effective;
        line.Results["flow"] = flow;
        line.Results["space"] = space;
        var needed = required is { } value ? ResultNumber.Quantize(value, 1, ResultMeasure.LowerInclusive) : (double?)null;
        line.Results["required"] = needed is { } shown ? Up(shown, 1) : None;
        var shortage = needed > available;
        var need = ($"필요 {what}" + (needed is null ? "" : $" ({line.T("target")})"), needed is null ? None : line.Results["required"] + " " + unit + (shortage ? " · 부족" : ""));
        line.Metrics = what == "면적" ? [("점유공간", space + " ㎡/인"), need] : [("보행교통류율", flow + " 인/분/m"), need, ("유효폭", effective + " m")];
        line.AddNote(shortage, $"목표 서비스수준 {line.T("target")}에 {what}이 부족합니다. {line.Results["required"]}{(unit == "m" ? "m" : "㎡")}가 필요합니다.");
    }

    public override (object Input, object Result)? Detail(TableLine line) => line.Source is PedestrianInput input &&
        Try(() => PedestrianAnalysis.Calculate(input)) is { } result && result.Los == line.Grade ? (input, result) : null;

    public static TableRow[]? FromDetail(PedestrianInput input)
    {
        if (input.Mode != PedestrianMode.Operation || input.Obstacles is { Count: > 0 } || Try(() => PedestrianAnalysis.Calculate(input)) is not { } expected) return null;
        var table = new PedestrianTable();
        var row = new TableRow();
        var waiting = input.Facility == PedestrianFacility.WaitingArea;
        var kept = table.Put(row, "point", input.Name) && table.Put(row, "people", input.People) &&
            table.Put(row, "kind", waiting ? Waiting : input.Facility == PedestrianFacility.Stairway ? Stairway : Walkway);
        if (waiting) kept &= table.Put(row, "waiting", input.Direct ? input.Width : input.Width * input.AreaLength);
        else kept &= table.Put(row, "width", input.Width) && (input.Direct || input.Obstruction == 0 || table.Put(row, "obstruction", input.Obstruction)) &&
            (input.PeakMinutes == 15 || table.Put(row, "minutes", input.PeakMinutes)) && (input.WalkingSpeed == 0 || table.Put(row, "walkingSpeed", input.WalkingSpeed));
        return kept && table.Analyze([row])[0] is { } line && line.Grade == expected.Los &&
            (expected.Flow is not { } flow || line.Results["flow"] == Up(flow, 1)) ? [row] : null;
    }
}
