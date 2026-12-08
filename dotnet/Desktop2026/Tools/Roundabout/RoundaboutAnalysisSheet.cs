using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static class RoundaboutAnalysisSheet
{
    internal const string KhcsOperationNotice =
        "진입·진출 전용은 허용 이동만 반영합니다. KHCS v1.0과 적용 범위가 다를 수 있습니다(RB-22: KHCA B, KHCS D).";

    internal static string IterationPassNotice(RoundaboutResult result)
    {
        var whole = result.HandbookWholeCapacityPass is { } pass ? $"{pass}회" :
            result.Iterations == 1 && result.Converged ? "반복 불필요" : "미충족";
        var end = result.Converged ? $"잔차 종료: {result.Iterations}회" : $"반복 상한: {result.Iterations}회";
        return $"편람 3.4.6.4 일의 자리 일치 충족: {whole} / {end}";
    }

    internal static AnalysisSheet Build(RoundaboutInput input, RoundaboutResult result, DateTime analyzedAt)
    {
        const string title = "회전교차로 서비스수준 계산을 위한 분석지";
        var roads = input.Approaches;
        var approaches = result.Approaches;
        var count = roads.Count;
        var columns = count + 2;
        var hasBypass = roads.Any(road => road.Bypass != RoundaboutBypass.None);
        var twoLanes = approaches.Any(road => road.Lanes.Count == 2);
        var name = input.Name;
        var timestamp = analyzedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        var subtitle = $"한국도로용량편람 2026 · {Program.ProductName}   ·   {name}   ·   분석 일시 {timestamp}";
        var summary = $"회전교차로 평균제어지체 {ResultNumber.Format(result.Delay, 2, ResultMeasure.LowerInclusive, grouped: false)} 초/대   ·   서비스수준 (LOS) {RoundaboutAnalysis.LosText(result)}";

        List<IReadOnlyList<SheetCell>> rows = [[new(title)], [new(subtitle)], []];
        var pageStarts = new List<int>();
        var notes = new HashSet<int>();
        var indices = Enumerable.Range(0, count).ToArray();
        var movements = roads.Select(road => road.Movements.ToDictionary(move => (move.Destination, move.Bypass))).ToArray();
        var appliedMovements = roads.Select(road => road.AnalysisMovements().ToDictionary(move => (move.Destination, move.Bypass))).ToArray();
        var zero = new RoundaboutMovement(0, 0, 0);
        var phf = input.PeakHourFactor;
        double Vehicles(RoundaboutMovement m) => (m.Passenger + m.Heavy) / phf;
        double HeavyShare(RoundaboutMovement m) => m.Passenger + m.Heavy > 0 ? m.Heavy / (m.Passenger + m.Heavy) : 0;
        double HeavyFactor(RoundaboutMovement m) => 1 / (1 + HeavyShare(m) * (input.HeavyEquivalent - 1));
        double PassengerCars(RoundaboutMovement m) => (m.Passenger + m.Heavy * input.HeavyEquivalent) / phf;

        void NextPage() => pageStarts.Add(rows.Count + 1);
        void Section(string label) => rows.Add([new(label, columns, Header: true)]);
        void Gap() => rows.Add([]);
        void Note(string label)
        {
            notes.Add(rows.Count + 1);
            rows.Add([new(label) { FitText = true }]);
        }
        SheetCell Cell(object? value, string format, ResultMeasure? measure) =>
            measure is { } rule ? new SheetCell(value, Format: format).AsResult(rule) : new SheetCell(value, Format: format);
        SheetCell[] Across(Func<int, object?> value, string format = "0", ResultMeasure? measure = null) =>
            indices.Select(i => Cell(value(i), format, measure)).ToArray();
        void Row(string label, Func<int, object?> value, string format = "0", ResultMeasure? measure = null) =>
            rows.Add([new(label, 2), .. Across(value, format, measure)]);
        void Field(string label, object? value, string format = "0", ResultMeasure? measure = null) =>
            rows.Add([new(label, 2), Cell(value, format, measure) with { ColumnSpan = count }]);
        void Numbers() => rows.Add([new("접근로 번호", 2, Header: true), .. indices.Select(i => new SheetCell(i + 1, Header: true))]);
        void Group(string label, params (string Sub, Func<int, object?> Value, string Format)[] group) => GroupResults(label, null, group);
        void GroupResults(string label, ResultMeasure? measure, (string Sub, Func<int, object?> Value, string Format)[] group)
        {
            for (var row = 0; row < group.Length; row++)
            {
                var (sub, value, format) = group[row];
                var values = Across(value, format, measure);
                if (row == 0) rows.Add([new(label, RowSpan: group.Length), new(sub), .. values]);
                else rows.Add([new(sub), .. values]);
            }
        }
        void Matrix(string label, Func<RoundaboutMovement, double> value, bool applied, string format = "0")
        {
            rows.Add([new(label, RowSpan: count + 1), new("진입\n＼진출", Header: true),
                .. indices.Select(i => new SheetCell($"진출{i + 1}", Header: true))]);
            for (var origin = 0; origin < count; origin++)
            {
                var i = origin;
                rows.Add([new($"진입{i + 1}"), .. Across(destination =>
                    applied && !HasMovement(i, destination) ? null :
                        value((applied ? appliedMovements : movements)[i].GetValueOrDefault((destination, false), zero)), format)]);
            }
        }
        bool HasMovement(int origin, int destination) => roads[origin].Operation != RoundaboutApproachOperation.ExitOnly &&
            roads[destination].Operation != RoundaboutApproachOperation.EntryOnly;
        void BypassInput(string label, Func<RoundaboutMovement, double> value, bool applied, string format = "0")
        {
            if (!hasBypass) return;
            Row($"　└ {label}", i =>
            {
                var destination = BypassDestination(i);
                return roads[i].Bypass == RoundaboutBypass.None || applied && !HasMovement(i, destination)
                    ? null : value(movements[i].GetValueOrDefault((destination, true), zero));
            }, format);
        }

        int BypassDestination(int origin) => (origin + count - 1) % count;
        string ApproachName(int i)
        {
            var places = new[] { roads[i].FromName, roads[i].ToName }.Where(place => !string.IsNullOrWhiteSpace(place));
            var text = string.Join(" → ", places);
            if (text.Length > 0) return text;
            return string.IsNullOrWhiteSpace(roads[i].Name) ? "–" : roads[i].Name;
        }

        object? Entry(int i, int lane, Func<RoundaboutLaneResult, object?> value) =>
            approaches[i].Lanes.Count > lane ? value(approaches[i].Lanes[lane]) : null;
        object? Bypass(int i, Func<RoundaboutLaneResult, object?> value) =>
            approaches[i].Bypass is { } bypass ? value(bypass) : null;
        object? Approach(int i, Func<RoundaboutApproachResult, object?> value) =>
            approaches[i].Lanes.Count > 0 ? value(approaches[i]) : null;
        (string Sub, Func<int, object?> Value, string Format)[] EntryRows(string label,
            Func<RoundaboutLaneResult, object?> value, string format) => twoLanes
                ? [(label + " L", i => Entry(i, 0, value), format), (label + " R", i => Entry(i, 1, value), format)]
                : [(label, i => Entry(i, 0, value), format)];
        void Entries(string label, Func<RoundaboutLaneResult, object?> value, string format = "0", ResultMeasure? measure = null)
        {
            if (twoLanes) GroupResults(label, measure, EntryRows("", value, format));
            else Row(label, i => Entry(i, 0, value), format, measure);
        }
        double LaneFactor(RoundaboutLaneResult lane) => lane.Demand > 0 ? lane.Vehicles / lane.Demand : 1;

        Section("1. 일반사항");
        Field("교차로명", name);
        var type = input.Form switch { RoundaboutForm.Mini => "소형", RoundaboutForm.OneLane => "1차로형", _ => "2차로형" };
        Field("회전교차로 유형", FormattableString.Invariant($"{type} (내접원 {input.Diameter:0.##} m · {count}갈래)"));
        Field("분석일시", timestamp);
        Numbers();
        Row("연결로 (접근지명)", i => ApproachName(i));
        Gap();
        Section("2. 입력 자료");
        Numbers();
        Row("진입로 차로수 〈표 11-3〉", i => roads[i].EntryLanes);
        Row("회전부 상충지점 차로수 〈표 11-3〉", i => roads[i].ConflictLanes);
        Group("우회로\n유무", ("양보형", i => roads[i].Bypass == RoundaboutBypass.Yield ? "O" : null, "0"),
            ("비양보형", i => roads[i].Bypass == RoundaboutBypass.Free ? "O" : null, "0"));
        Row("횡단보행자 수 (인/시)", i => roads[i].Pedestrians);
        Matrix("방향별 승용차 교통량\n(대/시)", m => m.Passenger, false);
        BypassInput("우회로 승용차 교통량 (대/시)", m => m.Passenger, false);
        NextPage();
        Matrix("방향별 중차량 교통량\n(대/시)", m => m.Heavy, false);
        BypassInput("우회로 중차량 교통량 (대/시)", m => m.Heavy, false);
        Field("첨두시간계수 (PHF)", phf, "0.00");
        Field("분석기간 T (시간)", input.Period, "0.00");
        Gap();
        Section("3. 입력자료 보정");
        Matrix("첨두교통류율\n(대/시)", Vehicles, true);
        BypassInput("우회로 (대/시)", Vehicles, true);
        Matrix("중차량 비율 (%)", m => 100 * HeavyShare(m), true, "0.0");
        BypassInput("우회로 (%)", m => 100 * HeavyShare(m), true, "0.0");
        NextPage();
        Matrix($"중차량환산계수,\n중차량의 승용차 환산계수\n(EHV = {input.HeavyEquivalent.ToString("0.##", CultureInfo.InvariantCulture)})",
            HeavyFactor, true, "0.000");
        BypassInput("우회로", HeavyFactor, true, "0.000");
        Matrix("승용차환산교통류율\n(승용차/시)", PassengerCars, true);
        BypassInput("우회로 (승용차/시)", PassengerCars, true);
        Gap();
        Section("4. 진입교통류율 및 우회교통류율");
        Numbers();
        Entries(twoLanes ? "진입교통류율(승용차/시),\n〈식 11-13〉·〈식 11-15〉·〈식 11-16〉 참조"
            : "진입교통류율(승용차/시), 〈식 11-12〉·〈식 11-13〉 참조", lane => lane.Demand);
        Row("우회교통류율(승용차/시), 〈식 11-17〉 참조", i => Bypass(i, lane => lane.Demand));
        Gap();
        Section("5. 진입상충교통류율 및 우회상충교통류율");
        Numbers();
        Row("진입상충교통류율(승용차/시), 〈식 11-18〉 참조", i => Approach(i, road => road.InitialConflict));
        Row("우회상충교통류율(승용차/시), 〈식 11-19〉 참조", i => approaches[i].InitialBypassConflict);
        Note("용량에 적용한 상충량(승용차/시)  " + string.Join("   ", indices.Where(i => approaches[i].CapacityConflict.HasValue)
            .Select(i => FormattableString.Invariant($"AP{i + 1} {approaches[i].CapacityConflict:0.00}") +
                (approaches[i].BypassCapacityConflict is { } bypass
                    ? FormattableString.Invariant($" · 우회 {bypass:0.00}") : ""))));
        NextPage();
        Section("6. 보행상충계수 산정");
        Numbers();
        Group("보행상충계수\n〈표 11-9〉 참조", ("진입로", i => Approach(i, road => road.PedestrianFactor), "0.00"),
            ("우회로", i => approaches[i].BypassPedestrianFactor, "0.00"));
        Gap();
        Section("7. 진입용량 및 우회용량 산정");
        Numbers();
        GroupResults("초기 용량\n(승용차/시)", ResultMeasure.Supply, [.. EntryRows("진입용량", lane => lane.InitialCapacity, "0"),
            ("우회용량", i => Bypass(i, lane => lane.InitialCapacity), "0")]);
        GroupResults("반복수렴을 통한\n최종 용량(승용차/시)", ResultMeasure.Supply, [.. EntryRows("진입용량", lane => lane.Capacity, "0"),
            ("우회용량", i => Bypass(i, lane => lane.Capacity), "0")]);
        Gap();
        Section("8. 교통류율 대 용량비");
        Numbers();
        Group("진입교통류율 및\n우회교통류율(대/시)", [.. EntryRows("진입교통류율", lane => lane.Vehicles, "0"),
            ("우회교통류율", i => Bypass(i, lane => lane.Vehicles), "0")]);
        GroupResults("최종 진입용량 및\n우회용량(대/시)", ResultMeasure.Supply, [.. EntryRows("진입용량", lane => lane.CapacityVehicles, "0"),
            ("우회용량", i => Bypass(i, lane => lane.CapacityVehicles), "0")]);
        Entries("진입교통류율 대 진입용량비, 〈식 11-34〉 참조", lane => lane.Saturation, "0.00", ResultMeasure.LowerInclusive);
        Row("우회교통류율 대 우회용량비, 〈식 11-35〉 참조", i => Bypass(i, lane => lane.Saturation), "0.00", ResultMeasure.LowerInclusive);
        Gap();
        if (twoLanes) NextPage();
        Section("9. 평균제어지체 산정");
        Numbers();
        GroupResults("평균제어지체(초/대),\n〈식 11-41〉 참조", ResultMeasure.LowerInclusive, [.. EntryRows("진입로", lane => lane.Delay, "0.0"),
            ("우회로", i => Bypass(i, lane => lane.Delay), "0.00"), ("접근로", i => Approach(i, road => road.Delay), "0.0")]);
        Field($"교차로 전체 평균제어지체, 〈식 11-{(twoLanes ? 50 : 45)}〉 참조", result.Delay, "0.00", ResultMeasure.LowerInclusive);
        Gap();
        if (!twoLanes) NextPage();
        Section("10. 서비스수준");
        Numbers();
        Group("서비스수준,\n〈표 11-4〉 참조", [.. EntryRows("진입로", lane => lane.Los, "0"),
            ("우회로", i => Bypass(i, lane => lane.Los), "0"), ("접근로", i => Approach(i, road => road.Los), "0")]);
        Field("교차로 서비스수준", RoundaboutAnalysis.LosText(result));
        // Only for an iteration that did not converge, so a converged sheet keeps the KHCS layout.
        if (!result.Converged)
            Field("상충교통류율 반복", $"{RoundaboutAnalysis.MaximumPasses}회 미수렴 · 최대 진입량 잔차 " +
                $"{result.EntryResidual.ToString("N3", CultureInfo.InvariantCulture)} 승용차/시 · 서비스수준은 참고값");
        Note(IterationPassNotice(result));
        Section("[참고] 적용 회귀식 · 계수 · 차로별 중차량환산계수");
        Numbers();
        Entries("적용 회귀식 (〈식 11-xx〉)", lane => lane.CapacityEquation);
        Entries("회귀계수 A", lane => lane.CapacityCoefficientA, "#,##0");
        Entries("회귀계수 B", lane => lane.CapacityCoefficientB, "0.0000");
        Entries(twoLanes ? "차로 중차량환산계수\nfHV" : "중차량환산계수 fHV", lane => LaneFactor(lane), "0.000");
        Row("우회 적용 회귀식 (〈식 11-xx〉)", i => Bypass(i, lane => lane.CapacityEquation));
        if (twoLanes) NextPage();
        Row("우회 회귀계수 A", i => Bypass(i, lane => lane.CapacityCoefficientA), "#,##0");
        Row("우회 회귀계수 B", i => Bypass(i, lane => roads[i].Bypass == RoundaboutBypass.Free ? "(없음)" : lane.CapacityCoefficientB), "0.0000");
        Row("우회 중차량환산계수 fHV", i => Bypass(i, lane => LaneFactor(lane)), "0.000");
        Gap();
        Section("[산출 원칙]");
        Note("1. 계산 중 변수와 계수는 반올림하지 않고 표시 자릿수에서만 반올림합니다.");
        Note("2. 승용차/시를 대/시로 바꿀 때 차로별 중차량환산계수를 적용합니다 (〈식 11-38〉·〈식 11-39〉·〈식 11-40〉).");
        Note("3. 접근로와 교차로 평균제어지체는 대/시 교통류율로 가중합니다 (〈식 11-44〉·〈식 11-49〉·〈식 11-50〉).");
        Note("4. 편람 원고의 예제 분석 결과와 다를 수 있습니다.");
        if (result.Volume == 0)
            Note("⚠ 분석에 적용된 교통량이 0대/시입니다. 교차로 전체 평균제어지체는 0초/대입니다.");
        foreach (var i in indices)
        {
            var destination = BypassDestination(i);
            if (roads[i].Bypass == RoundaboutBypass.None || !HasMovement(i, destination) ||
                !movements[i].TryGetValue((destination, true), out var bypass) ||
                !movements[i].TryGetValue((destination, false), out var circulating))
                continue;
            var bypassVolume = bypass.Passenger + bypass.Heavy;
            var circulatingVolume = circulating.Passenger + circulating.Heavy;
            if (bypassVolume > 0 && circulatingVolume > 0)
                Note(FormattableString.Invariant(
                    $"⚠ 접근로 {i + 1}({ApproachName(i)})에서 {KoreanParticle.Direction($"AP{destination + 1}")} 진출하는 교통량은 우회로 {bypassVolume:0.##}대/시, 회전부 {circulatingVolume:0.##}대/시입니다. 두 경로를 각각 분석합니다."));
        }
        if (roads.Any(road => road.Operation != RoundaboutApproachOperation.Both))
            Note(KhcsOperationNotice);
        else
            Gap();
        if (RoundaboutFiles.KhcsDisabledBypassNotice(input, "베타 비교를") is { } betaNotice)
        {
            // This input has no equivalent KHCS workbook. Explain its changed movements without shifting the KHCS layout for exchangeable inputs.
            foreach (var notice in result.CalculationNotices)
                Note(notice.Detail);
            Note(betaNotice);
        }
        Section("결과");
        rows.Add([new(summary, columns, Header: true)]);

        var blocks = new List<SheetBlock>();
        var tableRows = new List<IReadOnlyList<SheetCell>>();
        void Flush()
        {
            if (tableRows.Count == 0) return;
            blocks.Add(new SheetTable(tableRows.ToArray(), 0));
            tableRows.Clear();
        }
        for (var i = 3; i < rows.Count - 1; i++)
        {
            if (pageStarts.Contains(i + 1))
            {
                Flush();
                blocks.Add(new SheetPageBreak());
            }
            if (rows[i].Count == 0) continue;
            if (notes.Contains(i + 1))
            {
                Flush();
                blocks.Add(new SheetNote(rows[i][0].Text));
            }
            else if (rows[i] is [{ Header: true } heading])
            {
                Flush();
                blocks.Add(new SheetHeading(heading.Text, 1));
            }
            else
                tableRows.Add(rows[i]);
        }
        Flush();
        blocks.Add(new SheetResult(summary));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(rows, 0),
            ColumnWidths = [twoLanes ? 40.710625 : 26.710625, twoLanes ? 16.710625 : 14.710625, .. indices.Select(_ => 9.710625)],
            Timestamp = timestamp,
            CompactPdfTables = true,
        };
    }
}
