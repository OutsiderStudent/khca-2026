using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

internal static class TransitTableRules
{
    internal static readonly string[] Buses = ["입석", "순환", "좌석"];

    internal static TransitBus Bus(string name) => name switch { "좌석" => TransitBus.Seated, "순환" => TransitBus.Circular, _ => TransitBus.Standing };

    internal static double BoardingRate(TableLine line, bool standing)
    {
        double card = line.Default("card", 100), exact = line.Default("exact", 0), change = line.Default("change", 0), sum = card + exact + change;
        return (sum <= 0 ? 3.2 : (3.2 * card + 3 * exact + 5 * change) / sum) + (standing ? 1 : 0);
    }

    internal static bool FaresOff(TableLine line) => Math.Abs(line.N("card") + line.N("exact") + line.N("change") - 100) > 1e-6;

    internal static readonly TableColumn[] Fares =
    [
        Number("card", "교통카드 (%)", 0, "", 0, 100) with { Detail = true },
        Number("exact", "맞춤 현금 (%)", 0, "", 0, 100) with { Detail = true },
        Number("change", "거스름 현금 (%)", 0, "", 0, 100) with { Detail = true },
    ];
}

// 대중교통, chapter 15: crowding, headway and operating hours of a bus at a survey point.
public sealed class TransitTable : FacilityTable
{
    internal const string Name = "transit-table";
    public override string Facility => Name;
    public override string Title => "대중교통";
    public override string Unit => "조사";
    public override string Counter => "건";
    public override int Limit => 150;
    public override string Hint => "같은 노선이 다시 나오면 버스유형, 배차간격, 운행시간이 이어집니다.";
    public override string Form => "transit-pedestrian-bicycle.xlsx";
    public override string Sheet => "대중교통";
    public override int FirstRow => 9;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "조사지점"), ("B7", "노선번호"), ("K7", "배차간격(분)"), ("V7", "거스름현금(%)")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("조사", 2), ("① 버스", 1), ("② 승객 (인/대)", 3), ("③ 운행", 3), ("④ 분석 결과", 7)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("stop", "정류장", 120, "A"),
        Text("route", "노선", 70, "B"),
        Choice("bus", "버스유형", 62, "C", TransitTableRules.Buses),
        Number("onboard", "도착 전\n재차인원", 62, "D", 0, 300),
        Number("boarding", "승차", 46, "E", 0, 300),
        Number("alighting", "하차", 46, "F", 0, 300),
        Number("headway", "배차간격\n(분)", 60, "K", .1, 1440),
        Choice("city", "도시 규모", 72, "L", "대도시", "중소도시"),
        Number("hours", "운행시간\n(시간)", 60, "N", 0, 24),
        Result("persons", "출발 후\n재차인원", 62),
        Result("perSeat", "인/좌석", 56),
        Result("area", "점유면적\n(㎡/인)", 62),
        Result("dwell", "정차시간\n(초)", 60),
        Result("headwayLos", "운행간격\nLOS", 62),
        Result("hoursLos", "운행시간\nLOS", 62),
        Result("los", "차내\n서비스수준", 72),
        Number("seats", "좌석수", 0, "R", 1, 100) with { Detail = true, Whole = true },
        Number("vehicleArea", "차량면적 (㎡)", 0, "S", 1, 60) with { Detail = true },
        TransitTableRules.Fares[0] with { Cell = "T" }, TransitTableRules.Fares[1] with { Cell = "U" }, TransitTableRules.Fares[2] with { Cell = "V" },
    ];

    protected override void Resolve(TableLine[] lines)
    {
        var seen = new Dictionary<string, TableLine>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Applied.Count == 0) continue;
            var route = line.T("route");
            if (route.Length > 0)
            {
                if (seen.TryGetValue(route, out var first))
                {
                    foreach (var key in new[] { "bus", "headway", "hours" }) line.Inherit(key, first.T(key));
                }
                line.Inherit("city", i > 0 && lines[i - 1].Has("city") ? lines[i - 1].T("city") : first?.T("city"));
                seen.TryAdd(route, line);
            }
            if (i > 0) line.Inherit("stop", lines[i - 1].T("stop"));
            line.Name = string.Join(" · ", new[] { line.T("stop"), route }.Where(text => text.Length > 0));
            Analyze(line);
        }
    }

    private void Analyze(TableLine line)
    {
        string[] people = ["onboard", "boarding", "alighting"];
        var missing = people.Where(key => !line.Has(key)).ToArray();
        if (line.Has("headway") && !line.Has("city")) { line.Fail("도시 규모를 고르세요.", "city"); return; }
        if (missing.Length == people.Length) { line.Needed.UnionWith(missing); return; }
        if (!line.Has("bus")) { line.Fail("버스유형을 고르세요.", "bus"); return; }
        if (missing.Length > 0) { line.Fail("재차·승차·하차 인원을 모두 넣으세요(없으면 0).", missing); return; }
        double boarding = line.N("boarding"), alighting = line.N("alighting"), persons = line.N("onboard") + boarding - alighting;
        if (persons < 0) { line.Fail("하차인원이 탑승인원보다 많습니다.", "alighting"); return; }
        var bus = TransitTableRules.Bus(line.T("bus"));
        var standard = TransitAnalysis.StandardVehicle(bus);
        double seats = line.Default("seats", standard.Seats), vehicle = line.Default("vehicleArea", standard.Area);
        double perSeat = persons / seats, area = persons > 0 ? vehicle / persons : 9999;
        line.Calculated = true;
        line.Grade = persons == 0 ? "A" : bus == TransitBus.Seated ? Letter(perSeat, TransitAnalysis.OccupancyLimits.ToArray())
            : Letter(area, TransitAnalysis.SpaceLimits(bus).ToArray(), ResultMeasure.HigherExclusive);
        var dwell = standard.DoorTime + Math.Max(boarding * TransitTableRules.BoardingRate(line, persons > seats), alighting * 1.5);
        line.Results["persons"] = persons.ToString("#,0.####");
        line.Results["perSeat"] = Up(perSeat, 2);
        line.Results["area"] = persons > 0 ? Down(area, 2) : None;
        line.Results["dwell"] = Up(dwell, 1);
        line.Results["headwayLos"] = line.Has("headway")
            ? Letter(line.N("headway"), line.T("city") == "대도시" ? [3, 6, 10, 15, 25] : [10, 20, 40, 60, 100]) : None;
        line.Results["hoursLos"] = line.Has("hours") ? Letter(line.N("hours"), [20, 18, 16, 14, 13], ResultMeasure.HigherExclusive) : None;
        line.Results["los"] = line.Grade;
        line.Metrics =
        [
            ("출발 후 재차인원", line.Results["persons"] + " 인"),
            bus == TransitBus.Seated ? ("인/좌석", line.Results["perSeat"]) : ("점유면적", line.Results["area"] + (persons > 0 ? " ㎡/인" : "")),
            ("배차간격", line.Has("headway") ? $"{line.T("headway")} 분 · {line.Results["headwayLos"]}" : None),
            ("운행시간", line.Has("hours") ? $"{line.T("hours")} 시간 · {line.Results["hoursLos"]}" : None),
            ("정차시간", line.Results["dwell"] + " 초"),
        ];
        var bySeat = Letter(perSeat, [.5, 1, 1.3, 1.6, 2]);
        line.AddNote(bus != TransitBus.Seated && persons > 0 && bySeat != line.Grade, $"편람 표의 인/좌석 기준으로는 {bySeat}입니다.");
        line.AddNote(persons > seats, $"입석 {persons - seats:0.##}명입니다.");
        line.AddNote(line.Has("hours") && line.N("hours") <= 13, "운행시간이 13시간 이하입니다.");
        line.AddNote(TransitTableRules.FaresOff(line), "요금 비율 합계가 100%가 아닙니다.");
    }
}

// 대중교통, chapter 15: capacity of a bus stop.
public sealed class TransitStopTable : FacilityTable
{
    private const string Interrupted = "단속류";
    public override string Facility => "transit-stop-table";
    public override string Title => "정류장 용량";
    public override string Unit => "정류장";
    public override int Limit => 60;
    public override string Hint => "정차면수나 정류장 길이 가운데 하나만 넣습니다.";
    public override string Form => "transit-pedestrian-bicycle.xlsx";
    public override string Sheet => "버스정류장";
    public override int FirstRow => 9;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "정류장"), ("C7", "도로유형"), ("M7", "정류장길이(m)"), ("Y7", "거스름현금(%)")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("정류장", 1), ("① 정류장 조건", 5), ("② 승하차 (버스 1대)", 3), ("③ 신호", 2), ("④ 분석 결과", 4)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("stop", "정류장", 160, "A"),
        Choice("bus", "버스유형", 62, "B", TransitTableRules.Buses),
        Choice("flow", "도로 유형", 66, "C", Interrupted, "연속류"),
        Choice("bay", "버스베이", 62, "K", "있음", "없음"),
        Number("berths", "정차면수", 62, "L", 1, 30) with { Whole = true },
        Number("length", "길이\n(m)", 52, "M", 1, 500),
        Number("boarding", "승차\n(인)", 50, "D", 0, 300),
        Number("alighting", "하차\n(인)", 50, "E", 0, 300),
        Choice("standing", "입석승객", 62, "F", "있음", "없음"),
        Number("cycle", "주기\n(초)", 52, "H", 20, 400),
        Number("green", "직진 녹색\n(초)", 62, "I", 1, 400),
        Result("dwell", "정차시간\n(초)", 62),
        Result("applied", "적용\n정차면수", 62),
        Result("berthCapacity", "정차면 용량\n(대/시)", 80),
        Result("capacity", "정류장 용량\n(대/시)", 84),
        Number("queue", "버스대기 비율 (%)", 0, "S", 0, 100) with { Detail = true },
        Number("passengers", "버스 1대당 승객수", 0, "T", 0, 300) with { Detail = true },
        Number("observed", "정차시간 직접입력 (초)", 0, "U", 1, 600) with { Detail = true },
        Number("clearance", "소거시간 직접입력 (초)", 0, "V", 1, 300) with { Detail = true },
        TransitTableRules.Fares[0] with { Cell = "W" }, TransitTableRules.Fares[1] with { Cell = "X" }, TransitTableRules.Fares[2] with { Cell = "Y" },
    ];

    protected override void Resolve(TableLine[] lines)
    {
        foreach (var line in lines)
        {
            if (line.Applied.Count == 0) continue;
            line.Name = line.T("stop");
            line.KeyMetrics = 2;
            if (line.T("flow") == "연속류") line.Unused.UnionWith(["cycle", "green"]);
            if (line.Has("berths")) line.Unused.Add("length");
            Analyze(line);
        }
    }

    private static void Analyze(TableLine line)
    {
        var observed = line.Has("observed");
        if (!line.Has("boarding") && !line.Has("alighting") && !observed)
        {
            line.Needed.UnionWith(new[] { "bus", "flow", "bay", "boarding", "alighting" }.Where(key => !line.Has(key)));
            return;
        }
        if (!line.Has("bus")) { line.Fail("버스유형을 고르세요.", "bus"); return; }
        if (!line.Has("flow")) { line.Fail("도로 유형을 고르세요.", "flow"); return; }
        if (!line.Has("bay") && !line.Has("clearance")) { line.Fail("버스베이 유무를 고르세요.", "bay"); return; }
        var interrupted = line.T("flow") == Interrupted;
        if (interrupted && line.Has("cycle") && line.N("green") > line.N("cycle")) { line.Fail("녹색시간이 주기보다 깁니다.", "green"); return; }
        if (!observed && (!line.Has("boarding") || !line.Has("alighting")))
        {
            line.Fail("승차·하차 인원 또는 정차시간을 넣으세요.", new[] { "boarding", "alighting" }.Where(key => !line.Has(key)).ToArray());
            return;
        }
        if (interrupted && (!line.Has("cycle") || !line.Has("green")))
        {
            line.Fail("주기와 직진 녹색시간을 넣으세요.", new[] { "cycle", "green" }.Where(key => !line.Has(key)).ToArray());
            return;
        }
        var bus = TransitTableRules.Bus(line.T("bus"));
        if (line.Applied.TryAdd("standing", "없음")) line.Defaults.Add("standing");
        var rate = TransitTableRules.BoardingRate(line, line.T("standing") == "있음");
        var bay = line.T("bay") == "있음";
        var ratio = interrupted ? Math.Round(line.N("green") - .3, 6) / line.N("cycle") : 1;
        var result = TransitAnalysis.Calculate(new()
        {
            Bus = bus, Interrupted = interrupted, GreenRatio = ratio, DwellMode = TransitDwell.Observed,
            ObservedDwell = observed ? line.N("observed")
                : TransitAnalysis.StandardVehicle(bus).DoorTime + Math.Max(line.N("boarding") * rate, line.N("alighting") * 1.5),
            TableClearance = !line.Has("clearance"), Clearance = line.N("clearance"), BusBay = bay, QueuePercentage = line.Default("queue", 10),
            Berths = line.Has("berths") ? (int)line.N("berths") : line.Has("length") ? Math.Max(1, (int)Round9(line.N("length") / 12)) : 1,
            PassengersPerBus = line.N("passengers"),
        });
        line.Calculated = true;
        line.Results["dwell"] = Up(result.Dwell, 1);
        line.Results["applied"] = $"{result.Berths}";
        line.Results["berthCapacity"] = Down(result.BerthCapacity!.Value, 0);
        line.Results["capacity"] = Down(result.StopCapacity!.Value, 0);
        line.Metrics =
        [
            ("정류장 용량", line.Results["capacity"] + " 대/시"), ("정차면 용량", line.Results["berthCapacity"] + " 대/시"),
            ("적용 정차면수", line.Results["applied"] + " 면"), ("정차시간", line.Results["dwell"] + " 초"),
            ("g/C", Down(ratio, 2)), ("승객 용량", line.Has("passengers") ? Down(result.StopCapacity.Value * line.N("passengers"), 0) + " 인/시" : None),
        ];
        line.AddNote(result.Berths > 5, "정차면이 5면을 넘어 효율 2.65를 썼습니다.");
        line.AddNote(line.N("queue") > 25, "대기비율이 편람의 현실적 최대값 25%를 넘습니다.");
        line.AddNote(!observed && TransitTableRules.FaresOff(line), "요금 비율 합계가 100%가 아닙니다.");
    }
}
