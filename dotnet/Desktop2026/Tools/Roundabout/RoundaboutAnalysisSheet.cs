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
        const string subtitle = "";
        var empty = result.Volume == 0;
        var summary = empty ? "회전교차로 평균제어지체 미산정   ·   서비스수준 (LOS) 미산정" : $"회전교차로 평균제어지체 {ResultNumber.Format(result.Delay, 2, ResultMeasure.LowerInclusive, grouped: false)} 초/대   ·   서비스수준 (LOS) {RoundaboutAnalysis.LosText(result)}";

        List<IReadOnlyList<SheetCell>> rows = [[Styled(title, FieldSheetStyle.Title)], [Styled(subtitle, FieldSheetStyle.Subtitle)], []];
        var pageStarts = new List<int>();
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
        void Section(string label) => rows.Add([Styled(label, FieldSheetStyle.Band, columns) with { Header = true }]);
        void Gap() => rows.Add([]);
        SheetCell Cell(object? value, string format, ResultMeasure? measure)
        {
            var cell = new SheetCell(value, Format: format);
            if (measure is { } rule) cell = cell.AsResult(rule);
            return cell with { FieldStyle = ValueStyle(cell) };
        }
        SheetCell[] Across(Func<int, object?> value, string format = "0", ResultMeasure? measure = null) =>
            indices.Select(i => Cell(value(i), format, measure)).ToArray();
        void Row(string label, Func<int, object?> value, string format = "0", ResultMeasure? measure = null) =>
            rows.Add([Styled(FormulaCaption(label), FieldSheetStyle.TableGroupRightBorder, 2), .. Across(value, format, measure)]);
        void Field(string label, object? value, string format = "0", ResultMeasure? measure = null)
        {
            var cell = Cell(value, format, measure);
            var style = measure == ResultMeasure.LowerInclusive ? FieldSheetStyle.TableSelectedMergedHundredths
                : cell.IsNumber ? FieldSheetStyle.SignalGroupHundredths
                : label == "교차로 서비스수준" ? FieldSheetStyle.TableSelectedMergedStatus : FieldSheetStyle.TableMergedStatus;
            rows.Add([Styled(label, FieldSheetStyle.RoundaboutFieldLabel, 2),
                cell with { ColumnSpan = count, FieldStyle = style }]);
        }
        void Numbers() => rows.Add([Styled("접근로 번호", FieldSheetStyle.TableMergedHeader, 2),
            .. indices.Select(i => Styled(i + 1, FieldSheetStyle.SignalHeaderInteger))]);
        void Group(string label, params (string Sub, Func<int, object?> Value, string Format)[] group) => GroupResults(label, null, group);
        void GroupResults(string label, ResultMeasure? measure, (string Sub, Func<int, object?> Value, string Format)[] group)
        {
            for (var row = 0; row < group.Length; row++)
            {
                var (sub, value, format) = group[row];
                var values = Across(value, format, measure);
                var subheading = Styled(sub, FieldSheetStyle.TableText);
                if (row == 0) rows.Add([GroupLabel(label, group.Length), subheading, .. values]);
                else rows.Add([subheading, .. values]);
            }
        }
        void Matrix(string label, Func<RoundaboutMovement, double> value, bool applied, string format = "0")
        {
            rows.Add([GroupLabel(label, count + 1), Styled("진입\n＼진출", FieldSheetStyle.TableHeader),
                .. indices.Select(i => Styled($"진출{i + 1}", FieldSheetStyle.TableHeader))]);
            for (var origin = 0; origin < count; origin++)
            {
                var i = origin;
                rows.Add([Styled($"진입{i + 1}", FieldSheetStyle.TableHeader), .. Across(destination =>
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
                ? [(label.Length == 0 ? "L" : label + " L", i => Entry(i, 0, value), format), (label.Length == 0 ? "R" : label + " R", i => Entry(i, 1, value), format)]
                : [(label, i => Entry(i, 0, value), format)];
        void Entries(string label, Func<RoundaboutLaneResult, object?> value, string format = "0", ResultMeasure? measure = null)
        {
            if (twoLanes) GroupResults(label, measure, EntryRows("", value, format));
            else Row(label, i => Entry(i, 0, value), format, measure);
        }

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
        Gap();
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
        Entries(twoLanes ? "진입교통류율 대 진입용량비,\n〈식 11-34〉 참조"
            : "진입교통류율 대 진입용량비, 〈식 11-34〉 참조", lane => lane.Saturation, "0.00", ResultMeasure.LowerInclusive);
        Row("우회교통류율 대 우회용량비, 〈식 11-35〉 참조", i => Bypass(i, lane => lane.Saturation), "0.00", ResultMeasure.LowerInclusive);
        Gap();
        if (twoLanes) NextPage();
        Section("9. 평균제어지체 산정");
        Numbers();
        GroupResults("평균제어지체(초/대),\n〈식 11-41〉 참조", ResultMeasure.LowerInclusive, [.. EntryRows("진입로", lane => empty ? "미산정" : lane.Delay, "0.0"),
            ("우회로", i => Bypass(i, lane => empty ? "미산정" : lane.Delay), "0.00"), ("접근로", i => Approach(i, road => empty ? "미산정" : road.Delay), "0.0")]);
        Field($"교차로 전체 평균제어지체, 〈식 11-{(twoLanes ? 50 : 45)}〉 참조", empty ? "미산정" : result.Delay, "0.00", ResultMeasure.LowerInclusive);
        Gap();
        if (!twoLanes) NextPage();
        Section("10. 서비스수준");
        Numbers();
        Group("서비스수준,\n〈표 11-4〉 참조", [.. EntryRows("진입로", lane => empty ? "미산정" : lane.Los, "0"),
            ("우회로", i => Bypass(i, lane => empty ? "미산정" : lane.Los), "0"), ("접근로", i => Approach(i, road => empty ? "미산정" : road.Los), "0")]);
        Field("교차로 서비스수준", empty ? "미산정" : RoundaboutAnalysis.LosText(result));
        Gap();
        Section("[참고] 적용 회귀식 · 계수 · 차로별 중차량환산계수");
        Numbers();
        double LaneFactor(RoundaboutLaneResult lane) => lane.Demand > 0 ? lane.Vehicles / lane.Demand : 1;
        Entries("적용 회귀식 (〈식 11-xx〉)", lane => lane.CapacityEquation);
        Entries("회귀계수 A", lane => lane.CapacityCoefficientA);
        Entries("회귀계수 B", lane => lane.CapacityCoefficientB, "0.0000");
        Entries(twoLanes ? "차로 중차량환산계수\nfHV" : "중차량환산계수 fHV", lane => LaneFactor(lane), "0.000");
        Row("우회 적용 회귀식 (〈식 11-xx〉)", i => Bypass(i, lane => lane.CapacityEquation));
        Row("우회 회귀계수 A", i => Bypass(i, lane => lane.CapacityCoefficientA));
        Row("우회 회귀계수 B", i => Bypass(i, lane => roads[i].Bypass == RoundaboutBypass.Free ? "(없음)" : lane.CapacityCoefficientB), "0.0000");
        Row("우회 중차량환산계수 fHV", i => Bypass(i, lane => LaneFactor(lane)), "0.000");
        Gap();
        Section("[산출 원칙]");
        rows.Add([Styled("1. 분석 과정 중에 계산된 변수나 계수의 값은 반올림이나 올림 처리를 하지 않음", FieldSheetStyle.Note)]);
        rows.Add([Styled("2. 승용차/시 → 대/시 환산은 편람 제11장 3.4.7〈진입교통류율 대 진입용량비 및 우회교통류율 대 우회용량비 산정〉의 「방향별 중차량환산계수를 적용하여 단위를 시간당 차량대수로 환산한다」 규정에 따라 진입차로별로 따로 적용 (〈식 11-38〉·〈식 11-39〉·〈식 11-40〉)", FieldSheetStyle.Note)]);
        rows.Add([Styled("3. 접근로·교차로 평균제어지체의 가중치는 대/시 교통류율 (〈식 11-44〉·〈식 11-49〉·〈식 11-50〉)", FieldSheetStyle.Note)]);
        rows.Add([Styled("4. 편람 원고의 예제 분석 결과와 상이할 수 있음", FieldSheetStyle.Note)]);
        Gap();
        Section("결과");
        rows.Add([Styled(summary, FieldSheetStyle.Result, columns) with { Header = true }]);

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
            if (rows[i] is [{ Header: true } heading])
            {
                Flush();
                blocks.Add(new SheetHeading(heading.Text, 1));
            }
            else if (rows[i] is [{ FieldStyle: FieldSheetStyle.Note } note])
            {
                Flush();
                blocks.Add(new SheetNote(note.Text));
            }
            else
                tableRows.Add(rows[i]);
        }
        Flush();
        blocks.Add(new SheetResult(summary));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(rows, 0),
            FieldWorksheet = true,
            KhcsExcelPrint = true,
            ColumnWidths = [twoLanes ? 40.710625 : 26.710625, twoLanes ? 16.710625 : 14.710625, .. indices.Select(_ => 9.710625)],
            Timestamp = timestamp,
            CompactPdfTables = true,
        };
    }
    private static SheetCell Styled(object? value, FieldSheetStyle style, int span = 1) =>
        new(value, ColumnSpan: span) { FieldStyle = style };

    private static SheetCell GroupLabel(string label, int count) =>
        new(FormulaCaption(label), RowSpan: count)
        {
            FieldStyle = FieldSheetStyle.TableGroupBottomBorder,
        };

    private static object FormulaCaption(string label)
    {
        if (!label.EndsWith("fHV", StringComparison.Ordinal))
            return SheetFormula.WithScripts(label.Replace("EHV", "E_{HV}", StringComparison.Ordinal));
        return new SheetFormula([new(label[..^2]), new("HV", SheetScript.Subscript)]) { ExplicitNormalWeight = true };
    }

    private static FieldSheetStyle ValueStyle(SheetCell cell)
    {
        if (!cell.IsNumber) return FieldSheetStyle.TableStatus;
        return cell.Format switch
        {
            "0" when Convert.ToDouble(cell.Value, CultureInfo.InvariantCulture) >= 1000 =>
                FieldSheetStyle.TableCenteredGroupedInteger,
            "0" => FieldSheetStyle.TableCenteredInteger,
            "0.0" => FieldSheetStyle.TableCenteredDecimal,
            "0.00" => FieldSheetStyle.TableCenteredHundredths,
            "0.000" => FieldSheetStyle.TableCenteredThousandths,
            "0.0000" => FieldSheetStyle.SignalCellFourDecimals,
            _ => FieldSheetStyle.TableStatus,
        };
    }

}
