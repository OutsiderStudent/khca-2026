using System.Globalization;

namespace Khcm.Edition2026;

// Handbook examples that ask for something other than the level of one section, such as a length, a year or a number of lanes.
// The table answers them by comparing rows, or by a row that already has the answer. The notice says what the handbook asks.
// Rows are given for each table of the tool.
internal sealed record TableExample(TableRow[][] Tables, string Notice)
{
    private static TableExample Of(IEnumerable<TableRow> rows, string notice) => new([rows.ToArray()], notice);

    private static TableRow[] Held(TableRow[]? rows, string example) =>
        rows ?? throw new InvalidDataException($"{example}을 분석표로 열 수 없습니다.");

    private static void Put(FacilityTable table, TableRow row, string key, object value)
    {
        if (!table.Put(row, key, value)) throw new InvalidDataException($"{table.Title} 편람 예제 · {table.Column(key).Label} {value}");
    }

    private static string Whole(double value) => Math.Floor(value).ToString("#,0", CultureInfo.InvariantCulture);

    internal static TableExample? TwoLane(int number)
    {
        var example = TwoLaneExamples.Load(number);
        var result = TwoLaneAnalysis.Calculate(example);
        var road = example with { Mode = TwoLaneMode.Operation, TruckEndSpeed = null, StartOffset = null, EndOffset = null };
        // Every row names its route, so that a row does not start at the place where the row above ends.
        TableRow[] Row(string name, double volume, double phf) =>
            Held(TwoLaneTable.FromDetail(road with { Route = $"예제 {number}", Name = name, Volume = volume, Phf = phf }), example.Name);
        switch (number)
        {
            case 1 or 3:
                var factor = example.Phf > 0 ? example.Phf : 1;
                var target = result.Rows[example.Target];
                return Of(result.Rows.SelectMany(level => Row($"서비스수준 {level.Los}까지", Math.Floor(level.Flow * factor), factor)),
                    "서비스수준마다 받을 수 있는 가장 많은 교통량을 넣었습니다. " + (result.BothDirectionsHourly is { } both
                        ? $"목표 {target.Los}의 양방향 교통량은 {Whole(both)}대/시입니다." : $"목표 {target.Los}의 서비스 교통량은 {Whole(target.Flow)}대/시입니다."));
            case 6:
                var table = new TwoLaneTable();
                var plan = Row("계획 구간", 1, result.Rows[example.Target].DesignPhf!.Value);
                plan[0].Remove("hour");
                foreach (var (key, value) in new[] { ("daily", example.Aadt), ("k", example.K), ("d", example.D) }) Put(table, plan[0], key, value);
                return Of(plan, $"목표 {result.Rows[example.Target].Los}를 만족하면 편도 {result.Lanes}차로로 충분합니다.");
            case 7:
                // The handbook gives the present volume as a peak flow rate.
                var years = (int)Math.Ceiling(result.ExpansionYears!.Value);
                return Of(Enumerable.Range(0, years + 1).SelectMany(year =>
                        Row(year == 0 ? "현재" : $"{year}년 후", Math.Round(example.CurrentVolume * Math.Pow(1 + example.GrowthPercent / 100, year)), 1)),
                    $"연도별 교통량을 구간으로 넣었습니다. {result.ExpansionYears:0.0}년 뒤 서비스수준 {result.Rows[example.ExpansionTarget].Los}를 넘으므로 공사기간 {example.ConstructionYears:0}년을 빼면 {result.ConstructionStartYears:0.0}년 뒤 착수합니다.");
            default:
                return null;
        }
    }

    internal static TableExample? Pedestrian(int number)
    {
        var example = PedestrianExamples.Load(number);
        if (example.Mode != PedestrianMode.Design) return null;
        var result = PedestrianAnalysis.Calculate(example);
        var waiting = example.Facility == PedestrianFacility.WaitingArea;
        var size = waiting ? result.RecommendedArea!.Value : result.RequiredWidth!.Value;
        var rows = Held(PedestrianTable.FromDetail(example with { Mode = PedestrianMode.Operation, Direct = waiting, Width = size }), example.Name);
        rows[0]["target"] = example.TargetLos;
        var (what, unit) = waiting ? ("면적", "㎡") : ("폭", "m");
        return Of(rows, $"목표 서비스수준 {example.TargetLos}에 필요한 {what} {size.ToString("0.0", CultureInfo.InvariantCulture)}{unit}를 넣었습니다.");
    }

    internal static TableExample? Connector(int number)
    {
        var example = ConnectorExamples.Load(number);
        if (example.Mode != HighwayMode.Design) return null;
        var design = ConnectorAnalysis.Calculate(example).Design!;
        var length = (decimal)design.RecommendedLength!.Value;
        return Of(Held(ConnectorTable.FromDetail(example with { Mode = HighwayMode.Operation, Length = length }), example.Name),
            $"목표 서비스수준 {example.Target}에 필요한 가속차로는 {design.MinimumLength:0}m이며, 50m 단위로 올린 {length:0}m를 넣었습니다.");
    }

    internal static TableExample? Weaving(int number)
    {
        var example = WeavingExamples.Load(number);
        if (example.Mode != WeavingMode.Design) return null;
        var table = new WeavingTable();
        var result = WeavingAnalysis.Calculate(example);
        var rows = result.Trials.Select(trial => trial.Length).Order().Select(length =>
        {
            var row = Held(WeavingTable.FromDetail(example with { Mode = WeavingMode.Operation, Length = (decimal)length }), example.Name)[0];
            Put(table, row, "point", $"길이 {length:0}m");
            return row;
        }).ToArray();
        foreach (var row in rows[1..]) row.Remove("ic");
        return Of(rows, $"길이별로 비교합니다. 서비스수준 {example.Target}이고 V/c가 1 이하인 가장 짧은 길이는 {result.RecommendedLength:0}m입니다.");
    }

    internal static TableExample Corridor(int number)
    {
        var example = CorridorExamples.Load(number);
        var result = CorridorAnalysis.Calculate(example);
        if (example.Mode == CorridorMode.Design)
            return Of(Held(CorridorTable.FromDetail(example with { Mode = CorridorMode.Operation, Target = new CorridorInput().Target }), example.Name),
                $"모든 소구간이 목표 서비스수준 {example.Target} 안에 드는지 확인하세요. 교통량은 승용차로 환산한 첨두 값입니다.");
        // The handbook prints the density of each section. The table calculates it.
        var road = example with { Segments = example.Segments.Select(segment =>
            segment with { IndependentDensity = null, IndependentLos = null, WaveDensity = null, DischargeDensity = null }).ToArray() };
        return Of(Held(CorridorTable.FromDetail(road), example.Name),
            $"{example.Bottleneck}번이 병목입니다. 소구간 밀도를 직접 계산하므로 편람의 밀도를 쓴 대기행렬 {ResultNumber.Format(result.QueueLengthM, 0, ResultMeasure.LowerInclusive)}m와 조금 다릅니다.");
    }

    // Examples 1 to 6 follow one bus along 15 stops, then ask for the capacity of one stop.
    internal static TableExample Transit()
    {
        var example = TransitExamples.Load();
        var result = TransitAnalysis.Calculate(example);
        FacilityTable route = new TransitTable(), stop = new TransitStopTable();
        void Fares(FacilityTable table, TableRow row)
        {
            Put(table, row, "card", example.Card);
            Put(table, row, "exact", example.ExactCash);
            Put(table, row, "change", example.ChangeCash);
        }
        var before = 0;
        var stops = result.Stops.Select(item =>
        {
            var row = new TableRow { ["stop"] = $"정류장 {item.Number}", ["route"] = "예제 노선" };
            Put(route, row, "onboard", before);
            Put(route, row, "boarding", item.Stop.Boarding);
            Put(route, row, "alighting", item.Stop.Alighting);
            Fares(route, row);
            before = item.Load.Persons;
            return row;
        }).ToArray();
        Put(route, stops[0], "bus", TransitTableRules.Buses[0]);
        Put(route, stops[0], "city", "대도시");
        Put(route, stops[0], "headway", Math.Round(result.EffectiveHeadway!.Value, 2));
        Put(route, stops[0], "hours", Math.Round(result.Hours!.Value, 2));
        // The handbook gives g/C only. The cycle does not change the capacity.
        const double Cycle = 100;
        var capacity = new TableRow { ["stop"] = "예제 정류장", ["bus"] = TransitTableRules.Buses[0], ["flow"] = "단속류", ["bay"] = "없음", ["standing"] = "있음" };
        foreach (var (key, value) in new[] { ("length", example.StopLength), ("boarding", example.PeakBoarding), ("alighting", example.PeakAlighting),
            ("cycle", Cycle), ("green", Math.Round(example.GreenRatio * Cycle + .3, 4)), ("queue", example.QueuePercentage), ("passengers", example.PassengersPerBus) })
            Put(stop, capacity, key, value);
        Fares(stop, capacity);
        return new([stops, [capacity]],
            $"예제 1~3은 정류장 15곳, 예제 4~6은 '정류장 용량' 탭에 있습니다. 배차간격은 {example.Headway:0}분을 노선 {example.RouteCount}개로 나눈 값입니다.");
    }
}
