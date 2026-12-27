using static Khcm.Edition2026.TableColumn;

namespace Khcm.Edition2026;

// 2차로도로, chapter 7. Each direction of a section is analysed on its own.
public sealed class TwoLaneTable : FacilityTable
{
    internal const string Name = "two-lane-table";
    public override string Facility => Name;
    public override string Title => "2차로도로";
    public override string Unit => "구간";
    public override int Lines => 2;
    public override int Limit => 60;
    public override string Hint => "한 방향만 볼 때는 ← 줄을 비웁니다.";
    public override string Form => "two-lane.xlsx";
    public override string Sheet => "2차로도로";
    public override int FirstRow => 10;
    public override IReadOnlyList<(string, string)> Marks { get; } = [("A7", "노선"), ("C7", "방향"), ("K7", "시간교통량(대/시·방향)"), ("AI7", "환산기준오르막속도")];
    public override IReadOnlyList<(string, int)> Groups { get; } = [("구간", 5), ("① 도로 조건", 3), ("② 교통량", 6), ("③ 분석 결과", 6)];
    public override IReadOnlyList<TableColumn> Columns { get; } =
    [
        Text("route", "노선", 100, "A") with { Shared = true },
        Text("from", "앞 지점", 84, "B") with { Shared = true, Heading = "구간" },
        Fixed("direction", "방향", 38) with { Heading = "구간" },
        Text("to", "뒤 지점", 84, "D") with { Shared = true, Heading = "구간" },
        Choice("region", "지역", 48, "E", "도시", "지방", "관광") with { Shared = true },
        Number("passing", "앞지르기\n가능(%)", 60, "F", 0, 100),
        Number("slope", "경사\n(%)", 46, "G", 0, 30) with { OneDecimal = true },
        Number("slopeLength", "경사 길이\n(m)", 58, "H", 0, 20000),
        Number("daily", "일교통량\n(양방향)", 66, "L", 0, 500000),
        Number("k", "K", 42, "AC", .01, 1),
        Number("d", "D", 42, "AD", .5, 1),
        Number("hour", "시간교통량\n(대/시)", 70, "K", 0, 30000),
        Number("phf", "PHF", 42, "AB", .25, 1),
        Number("middle", "중차량\n(%)", 48, "M", 0, 100) with { OneDecimal = true },
        Result("peak", "첨두교통류율\n(대/시)", 76),
        Result("capacity", "용량\n(대/시)", 56),
        Result("ratio", "V/c", 44),
        Result("delayed", "지체차량\n비율(%)", 60),
        Result("uphill", "오르막속도\n(km/h)", 66),
        Result("los", "서비스\n수준", 50),
        Number("light", "소형 중차량 (%)", 0, "AE", 0, 100) with { Detail = true },
        Number("heavy", "대형 중차량 (%)", 0, "AF", 0, 100) with { Detail = true },
        Number("width", "차로폭 (m)", 0, "AG", 2, 10) with { Detail = true },
        Number("clearance", "측방여유 (m)", 0, "AH", 0, 20) with { Detail = true },
        Number("uphillBase", "환산 기준 오르막속도 (km/h)", 0, "AI", 40, 120) with { Detail = true },
    ];

    protected override void Resolve(TableLine[] lines)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var first = lines[i - i % 2];
            var above = i >= 2 ? lines[i - 2] : null;
            var continues = !first.Has("route") || first.Inherited.Contains("route");
            if (continues && first.Has("to"))
            {
                line.Inherit("from", above?.T("to"));
                line.Inherit("region", above?.T("region"));
            }
            line.Inherit("route", above?.T("route"));
            line.Name = $"{Span(line)} {Arrow(i)}".Trim();
            var traffic = line.Has("hour") || line.Has("daily");
            if (i % 2 == 1 && traffic) line.Inherit("middle", first.T("middle"));
            var grade = line.N("slope") >= 2;
            line.Unused.Add(grade ? "passing" : "slopeLength");
            if (line.Has("hour")) line.Unused.UnionWith(["k", "d"]);
            if (traffic) Analyze(line, grade);
            else if (first == line && line.Has("to")) line.Needed.UnionWith(grade ? ["hour", "middle"] : ["hour", "middle", "passing"]);
        }
    }

    private static string Span(TableLine line) => string.Join("~", new[] { line.T("from"), line.T("to") }.Where(name => name.Length > 0));

    private static void Analyze(TableLine line, bool grade)
    {
        // The region only chooses K and D for a daily volume. A surveyed value needs no region.
        if (!line.Has("region") && !line.Has("hour") && !(line.Has("k") && line.Has("d"))) { line.Fail("지역(도시·지방·관광)을 고르세요.", "region"); return; }
        if (grade && line.N("slopeLength") <= 0) { line.Fail("경사 길이를 넣으세요.", "slopeLength"); return; }
        if (!line.Has("middle")) { line.Fail("중형 중차량 비율을 넣으세요.", "middle"); return; }
        if (!grade && !line.Has("passing")) { line.Fail("앞지르기 가능구간 비율을 넣으세요(없으면 0).", "passing"); return; }
        var volume = line.N("hour");
        if (!line.Has("hour"))
        {
            // Table 2-11 for K and chapter 7, 3.3.1 for D.
            var k = line.Default("k", line.T("region") switch { "도시" => .12, "관광" => .23, _ => .16 });
            volume = line.N("daily") * k * line.Default("d", .6);
            line.Results["hour"] = Up(volume, 0);
        }
        if (volume <= 0) { line.Fail("교통량이 0입니다.", "hour"); return; }
        if (line.N("light") + line.N("middle") + line.N("heavy") > 100) { line.Fail("소형·중형·대형 합은 100% 이하여야 합니다."); return; }
        double width = line.Default("width", 3.5), clearance = line.Default("clearance", 1.5);
        var input = new TwoLaneInput
        {
            Name = Span(line), Route = line.T("route"), Direction = line.Name[^1..],
            Grade = grade, Slope = grade ? line.N("slope") : 4, Length = grade ? line.N("slopeLength") : 900,
            Width = width >= 3.5 ? 0 : width >= 3.25 ? 1 : width >= 3 ? 2 : 3,
            Clearance = clearance >= 1.5 ? 0 : clearance >= 1 ? 1 : clearance >= .5 ? 2 : 3,
            Passing = (int)Math.Ceiling(line.N("passing") / 20), ReferenceSpeed = line.Default("uphillBase", 45),
            Volume = volume, Phf = line.N("phf"), Small = line.N("light"), Medium = line.N("middle"), Large = line.N("heavy"),
        };
        var result = TwoLaneAnalysis.Calculate(input);
        line.Source = (input, result);
        line.Default("phf", result.Phf!.Value);
        double peak = result.PeakFlow!.Value, ratio = peak / result.Capacity;
        var over = Round9(ratio) > 1;
        line.Calculated = true;
        line.Grade = result.Los;
        line.Results["peak"] = Up(peak, 0);
        line.Results["capacity"] = Down(result.Capacity, 0);
        line.Results["ratio"] = Up(ratio, 2);
        line.Results["delayed"] = grade || over ? None : Up(result.DelayedPercent!.Value, 1);
        line.Results["uphill"] = !grade ? None : over ? "40 미만" : Down(result.UphillSpeed!.Value, 1);
        line.Results["los"] = result.Los!;
        line.Metrics =
        [
            ("V/c", line.Results["ratio"]),
            grade ? ("오르막속도", line.Results["uphill"] + (over ? "" : " km/h")) : ("지체차량비율", line.Results["delayed"] + (over ? "" : " %")),
            ("첨두교통류율", line.Results["peak"] + " 대/시"), ("용량", line.Results["capacity"] + " 대/시"),
            ("중차량 보정계수", Down(result.HeavyFactor, 2)), ("폭 보정계수", result.WidthFactor.ToString("0.00")),
        ];
        line.AddNote(over, "용량을 넘습니다. 차로 추가나 교통량 분산을 검토하세요.");
        line.AddNote(grade && Round9(peak) > Round9(result.Rows[3].Flow), "오르막차로 설치를 검토하세요.");
        line.AddNote(result.BeyondGradeCapacityTable, "경사 길이가 표 7-6 범위 밖이라 마지막 값을 썼습니다.");
        line.AddNote(width < 2.75, "차로폭이 2.75m보다 좁습니다.");
    }

    // The input and result of one line, exactly as the table calculated them.
    public static (TwoLaneInput Input, TwoLaneResult Result)? Detail(TableLine line) => line.Source as (TwoLaneInput, TwoLaneResult)?;

    // One section for an input of the detail page. Null when the table cannot hold every condition of it.
    public static TableRow[]? FromDetail(TwoLaneInput input)
    {
        if (input.Mode != TwoLaneMode.Operation || input.GradeSegments is { Count: > 0 } || input.HasImprovementInputs() || input.Volume <= 0 ||
            input.Grade && (input.Slope < 2 || input.Length <= 0)) return null;
        var table = new TwoLaneTable();
        TableRow row = new(), other = new();
        bool Put(string key, object value) => table.Column(key).Normalize(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!, out var text) &&
            (text.Length == 0 || row.TryAdd(key, text));
        var name = input.Name.Split('~', 2);
        if (!Put("route", input.Route) || !Put("from", name.Length == 2 ? name[0].Trim() : "") || !Put("to", name[^1].Trim()) ||
            !Put("hour", input.Volume) || !Put("middle", input.Medium)) return null;
        if (input.Phf > 0 && !Put("phf", input.Phf) || input.Small > 0 && !Put("light", input.Small) || input.Large > 0 && !Put("heavy", input.Large)) return null;
        if (input.Width > 0 && !Put("width", input.Width == 1 ? 3.25 : input.Width == 2 ? 3 : 2.75)) return null;
        if (input.Clearance > 0 && !Put("clearance", 1.5 - .5 * input.Clearance)) return null;
        if (input.Grade ? !Put("slope", input.Slope) || !Put("slopeLength", input.Length) || input.ReferenceSpeed != 45 && !Put("uphillBase", input.ReferenceSpeed)
            : !Put("passing", 20 * input.Passing)) return null;
        var expected = TwoLaneAnalysis.Calculate(input);
        return Detail(table.Analyze([row, other])[0]) is { } detail && detail.Result.Los == expected.Los && detail.Result.PeakFlow == expected.PeakFlow &&
            detail.Result.Capacity == expected.Capacity ? [row, other] : null;
    }
}
