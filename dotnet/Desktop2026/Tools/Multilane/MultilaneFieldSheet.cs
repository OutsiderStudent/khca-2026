using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class MultilaneFieldSheet
{
    internal static AnalysisSheet Build(MultilaneResult result, DateTime? analyzedAt = null)
    {
        var input = result.Input;
        var typeOne = result.Type == MultilaneType.TypeI;
        var planning = result.Design is not null;
        var wide = !planning && !typeOne;
        var columns = wide ? 10 : 4;
        var title = $"다차로도로 유형 {(typeOne ? "I" : "II")}의 {(planning ? "계획 및 설계 분석" : "운영 상태 분석")}";
        const string subtitle = "2026 도로용량편람 제6장";
        const string densityUnit = "승용차/km/차로";
        var analysisTime = (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm");
        var site = input.Name;
        var width = $"{Value((double)input.LaneWidth, "0.##")} m · {Value((double)input.Shoulder, "0.##")} m";
        var heavy = $"{Value((double)input.Heavy, "0.##")} %";
        var phf = Value((double)input.Phf);
        List<IReadOnlyList<SheetCell>> grid = [[Cell(title, FieldSheetStyle.Title)], [Cell(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var fields = new List<(string Label, string Value)>();
        string summary;

        Heading("1. 일반사항");
        Fields("대상구간", site, "분석일시", analysisTime);
        Heading(planning ? "2·3. 도로 · 교통 조건" : "2. 도로 조건 · 3. 교통 조건");
        if (result.Design is { } design)
        {
            Fields("설계속도", $"{input.DesignSpeed} km/시", "차로폭 · 측방여유폭", width);
            Fields("중방향 설계시간 교통량 DDHV", $"{Value(design.Ddhv, "0")} 대", "PHF · 중형 중차량", $"{phf} · {heavy}");
            Heading("4. 첨두설계시간 교통량");
            Line($"PDDHV = DDHV / PHF = {Value(design.Ddhv, "0")} / {phf} = {Volume(design.Peak)}   〈식2-6〉");
            Heading(typeOne ? "5. 서비스 교통량·차로수 결정" : "5. 서비스 교통량 · 차로수 결정 〈표 6-8〉 · 〈표 6-9〉");
            var serviceReference = typeOne ? "" : "  〈표6-8〉";
            Line($"▪ 구간 공급 서비스 교통량 SF_{{i}} = MSF_{{i}} × f_{{W}} × f_{{HV}} = {Supply(design.LinkService, "대/시/차로")}{serviceReference}", FieldSheetStyle.Subheading);
            Line($"→ 구간 소요 차로수 N = ⌈PDDHV / SF⌉ = {Value(design.LinkLanes, "0")} 차로/방향");
            if (design.SignalService is { } signalService)
            {
                Line($"▪ 임계 신호교차로 서비스 교통량 = {Supply(signalService, "대/시/차로")}  〈표6-9〉", FieldSheetStyle.Subheading);
                Line($"→ 임계 신호교차로 소요 차로수 N = {Value(design.SignalLanes, "0")} 차로/방향");
            }
            summary = $"구간 소요 차로수 {Value(design.LinkLanes, "0")} 차로";
            if (design.SignalLanes.HasValue)
                summary += $" · 임계 신호교차로 {Value(design.SignalLanes, "0")} 차로";
            var planLanes = $"※ 차로수 : 구간 {Value(design.LinkLanes, "0")}차로/방향";
            if (design.SignalLanes is { } plannedSignalLanes)
                planLanes += $", 임계 신호교차로 {Value(plannedSignalLanes, "0")}차로/방향";
            planLanes += $" (목표 LOS {input.Target}).  ";
            if (design.Ratio.HasValue)
            {
                Heading(typeOne ? "6. 설계안 검토 · 표 2-7, 식 2-1"
                    : "6. 설계(안) 검토 — 최대 통행속도 · 용량 · 평균 통행속도 〈식 6-13〉 ~ 〈식 6-16〉");
                var averageSpeed = Speed(design.Speed, los: true);
                Fields("설계(안) 차로수", $"편도 {input.PlanLanes} 차로", "임계 신호교차로 g/C", FieldRatio((double)input.CriticalGreen));
                Fields("신호등 밀도 DS", $"{Value((double)input.SignalDensity, "0.###")} 개/km", "유출입 밀도 DA", $"{Value((double)input.AccessDensity, "0.###")} 개/km");
                if (design.MaximumSpeedIntercept is double alpha)
                {
                    var signalDensity = Value((double)input.SignalDensity, "0.###");
                    Line("S_{f} = α − 0.1094·DA − 54.37·DS + 59.06·(g/C)·DS");
                    Line($"    = {Value(alpha, "0.##")} − 0.1094×{Value((double)input.AccessDensity, "0.###")} − 54.37×{signalDensity}" +
                        $" + 59.06×{Value((double)input.CriticalGreen, "0.00")}×{signalDensity} = {Speed(design.MaximumSpeed)}   〈식6-13〉");
                    Line(design.SignalCapacity.HasValue
                        ? $"교차로 용량 = S × N × f_{{HV}} × (g/C) = {Supply(design.SignalCapacity)}   〈식6-14〉"
                        : "임계 신호교차로 용량 해당 없음");
                    Line($"단로부 용량 = 2,000 × N × f_{{HV}} = {Supply(design.LinkCapacity)}   〈식6-15〉");
                    var analysisCapacity = design.SignalCapacity ?? design.LinkCapacity;
                    Line(design.AppliesSpeedReduction
                        ? $"S = S_{{f}} / [1 + 0.51(V_{{P}}/c)^{{3}}.55] = {Value(design.MaximumSpeed, "0.0")} / [1 + 0.51×({Value(design.Peak, "0")}/{Measure(analysisCapacity, 0, ResultMeasure.Supply)})^{{3}}.55] = {averageSpeed}   〈식6-16〉"
                        : $"저교통량 조건 · S = Sf = {averageSpeed}");
                }
                else Line($"기본구간 용량 = {Supply(design.LinkCapacity)}   〈식 2-1〉");
                Fields(typeOne ? "기본구간 용량" : "최대 통행속도 S_{f}", typeOne ? Supply(design.LinkCapacity) : Speed(design.MaximumSpeed),
                    design.SignalCapacity.HasValue ? "교통량 대 용량비(임계 교차로)" : "교통량 대 용량비", FieldRatio(design.Ratio, quantize: true));
                Fields(design.Density.HasValue ? "밀도" : "평균 통행속도 S",
                    design.Density.HasValue ? Density(design.Density) : averageSpeed, "서비스수준",
                    design.Los is null ? "—" : typeOne ? design.Los : $"{design.Los}   〈표 6-9〉");
                var planFinding = design.Speed.HasValue
                    ? $"최대 통행속도 {Speed(design.MaximumSpeed)}, 평균 통행속도 {averageSpeed}"
                    : $"밀도 {Density(design.Density)}";
                var planLos = design.Los is { } grade ? $", 서비스수준 {grade}" : "";
                Line($"{planLanes}설계(안) 편도 {input.PlanLanes}차로 검토 → {planFinding}{planLos}.", FieldSheetStyle.Note);
                if (design.Los is { } los) summary += $"   ·   서비스수준 (LOS) {los}";
            }
            else Line($"{planLanes}[도로조건]의 차로수(양방향)를 입력하면 식6-13~6-16으로 용량·평균 통행속도까지 검토합니다.", FieldSheetStyle.Note);
        }
        else if (typeOne)
        {
            var row = result.Rows.MaxBy(item => item.Ratio)!;
            Fields("설계속도", $"{input.DesignSpeed} km/시", "차로수(일방향)", $"{row.Segment.Lanes} 차로");
            Fields("차로폭 · 측방여유폭", width, "PHF", Number((double)input.Phf, "0.00", FieldSheetStyle.FieldHundredths));
            Fields("첨두시간대 교통량(일방향)", Volume((double)row.Segment.Volume), "중형 중차량", heavy);
            if (input.Table is { } terms)
            {
                Fields("장애물 위치 〈표 2-1〉", terms.Obstacle == HighwayObstacle.Both ? "양쪽" : "한쪽",
                    "소형 · 대형 중차량", $"{Value((double)terms.Light, "0.##")} % · {Value((double)terms.Heavy, "0.##")} %");
                if (terms.Slope > 0 || terms.Other != 1)
                    Fields("종단경사 · 경사 길이", $"{Value((double)terms.Slope, "0.##")} % · {Value((double)terms.SlopeLength, "0")} m",
                        "기타 보정계수 (직접 입력)", Value((double)terms.Other, "0.0##"));
            }
            Line("(가정) 포장·기후 양호, 신호교차로 없는 유형 I 로 가정", FieldSheetStyle.Note);
            Heading("4. 보정계수 산정");
            if (input.Table is { } mix && (mix.Light > 0 || mix.Heavy > 0 || mix.Slope >= 2))
            {
                var (_, light, middle, large) = HighwayAnalysis.HeavyVehicles(mix.Slope, mix.SlopeLength, mix.Light, input.Heavy, mix.Heavy);
                Fields("차로폭·측방여유폭 f_{W}", $"{Value(row.WidthFactor)}   〈표 2-1〉", "승용차 환산계수 소형·중형·대형",
                    $"{Value(light)} · {Value(middle)} · {Value(large)}   〈표 2-2~2-5〉");
                Line("f_{HV} = 1 / (1 + Σ P·(E − 1))");
                Line($"     = 1 / (1 + {Share(mix.Light)}·({Value(light)} − 1) + {Share(input.Heavy)}·({Value(middle)} − 1)" +
                    $" + {Share(mix.Heavy)}·({Value(large)} − 1)) = {Value(row.HeavyVehicleFactor, "0.000")}   〈식2-3〉");
            }
            else
            {
                Fields("차로폭·측방여유폭 f_{W}", $"{Value(row.WidthFactor)}   〈표 2-1〉", "중형 중차량 승용차 환산계수 E_{HVM}", "1.5   〈표 2-2〉");
                Line("f_{HV} = 1 / (1 + P_{HVM}·(E_{HVM} − 1))");
                Line($"     = 1 / (1 + {Value((double)(input.Heavy / 100), "0.###")}·(1.5 − 1)) = {Value(row.HeavyVehicleFactor, "0.000")}   〈식2-3〉");
            }
            Heading("5. 용량 및 서비스수준 분석");
            Line($"V_{{P}} = V / PHF = {Value((double)row.Segment.Volume, "0")} / {phf} = {Volume(row.Peak)}   〈식2-5〉");
            if (row.UnadjustedLaneCapacity is { } basic)
            {
                var other = input.Table is { } extra && extra.Other != 1 ? (double)extra.Other : (double?)null;
                Line("c = c_{j} × N × f_{W} × f_{HV}" + (other.HasValue ? " × 기타 보정" : ""));
                Line($"  = {Value(basic, "0")} × {row.Segment.Lanes} × {Value(row.WidthFactor, "0.###")}" +
                    $" × {Value(row.HeavyVehicleFactor, "0.000")}{(other.HasValue ? $" × {Value(other, "0.0##")}" : "")} = {Supply(row.Capacity)}   〈표2-7·식2-1〉");
            }
            else
            {
                Line("해당 소구간의 터널·공사 등 조건을 용량에 반영합니다.");
                Line($"c = {Supply(row.Capacity)}");
            }
            Fields("첨두환산교통류율 V_{P}", Volume(row.Peak), "용량 c", Supply(row.Capacity));
            Fields("교통량 대 용량비(보조)", FieldRatio(row.Ratio, quantize: true), "밀도(주 서비스척도)",
                row.Density.HasValue ? $"{Density(row.Density)}  (〈표 2-7〉 보간)" : Density(row.Density));
            Line(row.Density.HasValue
                ? "※ 유형 I은 고속도로 기본구간(제2장) 방식으로 밀도를 산정하여 서비스수준을 판정했습니다(V/c는 보조 지표)."
                : "유형 I의 수요가 용량을 초과하면 밀도 보간 없이 서비스수준 F로 판정합니다.", FieldSheetStyle.Note);
            if (result.Rows.Count > 1)
                Table([[Header("소구간"), Header("용량 (대/시)"), Header("밀도"), Header("LOS")],
                    .. result.Rows.Select((item, index) => (IReadOnlyList<SheetCell>)[Label(Name(item.Segment, index)), Label(Supply(item.Capacity)), Label(Density(item.Density)), Label(item.Los)])]);
            summary = $"밀도 {Density(row.Density)}   ·   서비스수준 (LOS) {result.Los}";
        }
        else
        {
            Fields("설계속도", $"{input.DesignSpeed} km/시", "차로폭 · 측방여유폭", width);
            var basic = input.DesignSpeed switch { 70 => 70, 100 => 97, _ => 87 };
            Fields("기본 조건 최대 통행속도 B_{SP}", $"{basic} km/시", "PHF · 중형 중차량", $"{phf} · {heavy}");
            if (input.Table is { } mix && (mix.Light > 0 || mix.Heavy > 0))
                Fields("소형 중차량", $"{Value((double)mix.Light, "0.##")} %", "대형 중차량", $"{Value((double)mix.Heavy, "0.##")} %");
            grid.Add([Cell("소구간 수", FieldSheetStyle.Label), Cell($"{input.Segments.Length} 개", FieldSheetStyle.Value, 3)]);
            fields.Add(("소구간 수", $"{input.Segments.Length} 개"));
            Table([
                new[] { "구간", "길이 (km)", "차로수 (양방향)", "일방향 교통량 (대/시)", "유출입 (개)",
                 "굴곡도 B (°/km)", "경사도 H (m/km)", "신호 (개)", "신호주기 C (초)", "g/C" }.Select(Header).ToArray(),
                .. result.Rows.Select((row, index) => (IReadOnlyList<SheetCell>)[Cell(Name(row.Segment, index), FieldSheetStyle.TableCenteredLabel),
                    TableNumber((double)row.Segment.LengthKm, "0.0"), TableNumber(row.Segment.Lanes * 2 + (row.Segment.KhcsOddLaneTotal ? 1 : 0)),
                    TableNumber((double)row.Segment.Volume), TableNumber(row.Segment.Accesses), TableNumber((double)row.Segment.Bendiness),
                    TableNumber((double)row.Segment.Hilliness), TableNumber(row.Segment.Signals), TableNumber((double)row.Segment.Cycle),
                    TableNumber((double)row.Segment.GreenRatio, "0.00")]),
            ]);
            Heading("4. 승용차 최대 통행속도 S_{P1} 산출  〈표 6-2〉 ~ 〈표 6-5〉 · 〈식 6-4〉",
                startsPdfPage: result.Rows.Count >= 2);
            foreach (var (row, index) in result.Rows.Select((row, index) => (row, index)))
            {
                Line($"▶ {Name(row.Segment, index)} ({Value((double)row.Segment.LengthKm, "0.0")} km)", FieldSheetStyle.Subheading);
                var geometry = row.GeometryTerms;
                Line(row.Segment.ObservedCarMaximum.HasValue ? $"관측 최대속도 SP1 = {Speed(row.MaxCar)}" :
                    $"{basic} − {Loss(geometry.Width)} − {geometry.Bend} − {geometry.CarHill} − {geometry.Access} = {Speed(row.MaxCar)}");
            }
            Heading("5. 구간별 평균 통행속도 S 산출  〈표 6-6〉 · 〈표 6-7〉 · 〈식 6-5〉 ~ 〈식 6-10〉");
            var heavyShare = (double)((input.Heavy + (input.Table?.Heavy ?? 0)) / 100);
            foreach (var (row, index) in result.Rows.Select((row, index) => (row, index)))
            {
                var laneDemand = row.Peak / (row.Segment.WorkOpenLanes > 0 ? row.Segment.WorkOpenLanes : row.Segment.Lanes);
                var signalDensity = row.Segment.Signals / row.Segment.LengthKm;
                Line($"▶ {Name(row.Segment, index)}   (차로당 {Value(laneDemand, "0")} 대/시/차로" +
                    $" · 신호등 밀도 {Value((double)signalDensity, "0.00")} 개/km)", FieldSheetStyle.Subheading);
                var geometry = row.GeometryTerms;
                Line($"승용차   {Value(row.MaxCar, "0.0")} − {Loss(row.CarSignalLoss)} − {Value(row.CarVolumeLoss, "0.#")} = {Speed(row.Car)}");
                Line($"중차량   {MultilaneGeometryLoss.BasicTruckSpeed} − {Loss(geometry.Width)} − {geometry.TruckHill} − {geometry.Access}" +
                    $" − {Loss(row.TruckSignalLoss)} − {Value(row.TruckVolumeLoss, "0.#")} = {Speed(row.Truck)}");
                Line($"전체     (1 − {Value(heavyShare, "0.####")}) × {Value(row.Car, "0.0")}" +
                    $" + {Value(heavyShare, "0.####")} × {Value(row.Truck, "0.0")} = {Speed(row.Speed, los: true)}   →  LOS {row.Los}");
            }
            Heading("6. 전체 구간 종합");
            Table([
                [Header("구간"), Header("연장 (km)"), Header("평균 통행속도 S (km/시)"), Header("LOS")],
                .. result.Rows.Select((row, index) => (IReadOnlyList<SheetCell>)[Cell(Name(row.Segment, index), FieldSheetStyle.TableRowTitle),
                    TableNumber((double)row.Segment.LengthKm, "0.0"), TableNumber(row.Speed, "0.0").AsResult(ResultMeasure.HigherInclusive), Label(row.Los)]),
            ]);
            Line("▪ 전체 평균 통행속도 (길이가중 조화평균)   〈식6-12〉", FieldSheetStyle.Subheading);
            var routeLength = Value((double)input.Segments.Sum(segment => segment.LengthKm), "0.0");
            var terms = result.Rows.Select(row => $"{Value((double)row.Segment.LengthKm, "0.0")}/" +
                Measure(row.Speed, 1, ResultMeasure.HigherInclusive));
            var travelTime = result.Rows.Count <= 4
                ? $"( {string.Join(" + ", terms)} )"
                : "Σ(소구간 길이 / 소구간 평균 통행속도)";
            Line($"{routeLength} / {travelTime} = {Speed(result.Speed, los: true)}");
            Line("▪ 전체 구간 서비스수준 경계값 (소구간 경계값의 길이가중 조화평균)   〈식6-11〉", FieldSheetStyle.Subheading);
            Line(string.Join("   ", MultilaneAnalysis.SpeedThresholds(input.DesignSpeed).Select((bound, index) => $"{(char)('A' + index)} ≥ {Value(bound, "0.0")}")) + "   ");
            Fields("전체 연장", $"{Value((double)input.Segments.Sum(segment => segment.LengthKm), "0.0")} km", "전체 평균 통행속도", Speed(result.Speed, los: true));
            summary = $"전체 평균 통행속도 {Speed(result.Speed, los: true)}   ·   서비스수준 (LOS) {result.Los}";
        }

        Heading("결과");
        grid.Add([Cell(summary, FieldSheetStyle.Result, columns) with { Header = true }]);
        blocks.Add(new SheetResult(summary));
        blocks.AddRange(result.Warnings.Select(warning => new SheetNote(warning)));
        var report = new AnalysisSheet(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true,
            ColumnWidths = wide ? [12.710625, 11.710625, 24.710625, 23.710625, 13.710625, 17.710625, 17.710625, 11.710625, 17.710625, 7.710625]
                : [12.710625, 7.710625, 7.710625, 7.710625],
            KhcsExcelPrint = true, GroupNumbers = true, CompactPdfTables = true, FitNotes = true,
            CompactPdfSections = typeOne && !planning && result.Rows.Count == 1,
            FieldPdfHandbookFooter = true, Timestamp = analysisTime,
        };
        if (planning && result.Design?.Ratio is null) return report;
        return report with
        {
            FieldPdfSideMargin = 48.52f, FieldPdfTopMargin = 37.4f, FieldPdfBodySize = 9,
            FieldPdfTableInsets = (7.2f, 2.8f),
            FieldPdfInfoColumnFractions = [.187f, .337f, .13f, .346f],
        };

        void Heading(string text, bool startsPdfPage = false)
        {
            Flush();
            grid.Add([]);
            var heading = Cell(text, FieldSheetStyle.Band, columns) with { Header = true };
            grid.Add([heading]);
            blocks.Add(new SheetHeading(heading.Text, 0) { StartsPdfPage = startsPdfPage });
        }
        void Fields(string a, SheetCell b, string c, SheetCell d)
        {
            var left = Cell(a, FieldSheetStyle.Label);
            var right = Cell(c, FieldSheetStyle.Label);
            grid.Add([left, FieldData(b), right, FieldData(d)]);
            fields.AddRange([(left.Text, b.DisplayText(grouped: true)), (right.Text, d.DisplayText(grouped: true))]);
        }
        void Flush()
        {
            if (fields.Count == 0) return;
            blocks.Add(new SheetFields(fields.ToArray()));
            fields.Clear();
        }
        void Line(string text, FieldSheetStyle style = FieldSheetStyle.Equation)
        {
            Flush();
            var cell = Cell(text, style);
            grid.Add([cell]);
            blocks.Add(style == FieldSheetStyle.Subheading ? new SheetHeading(cell.Text, 2) : new SheetNote(cell.Text));
        }
        void Table(List<IReadOnlyList<SheetCell>> rows)
        {
            Flush();
            grid.AddRange(rows);
            blocks.Add(new SheetTable(rows, 1));
        }
        static string Density(double? value) => value.HasValue ? $"{Measure(value, 1, ResultMeasure.LowerInclusive)} {densityUnit}" : "—";
    }

    private static string Share(decimal percent) => Value((double)(percent / 100), "0.###");

    private static string Name(MultilaneSegment segment, int index) => segment.Name.Length > 0 ? segment.Name : $"구간 {index + 1}";
    private static string Volume(double? value) => value.HasValue ? $"{Value(value, "0")} 대/시" : "—";
    private static string Loss(double value) => Value(value, "0.##");
    private static string Supply(double? value, string unit = "대/시") => value.HasValue ? $"{Measure(value, 0, ResultMeasure.Supply)} {unit}" : "—";
    private static SheetCell FieldRatio(double? value, bool quantize = false)
    {
        var cell = Number(value, "0.00", FieldSheetStyle.FieldHundredths);
        return quantize ? cell.AsResult(ResultMeasure.LowerInclusive) : cell;
    }
    private static SheetCell FieldData(SheetCell cell) =>
        cell.FieldStyle == FieldSheetStyle.Default ? cell with { FieldStyle = FieldSheetStyle.Value } : cell;
    private static string Speed(double? value, bool los = false) => !value.HasValue ? "—" :
        $"{(los ? Measure(value, 1, ResultMeasure.HigherInclusive) : Value(value, "0.0"))} km/시";
    private static SheetCell Cell(string text, FieldSheetStyle style, int span = 1) => new(SheetFormula.WithScripts(text), ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Header(string text) => Cell(text, FieldSheetStyle.TableHeader) with { Header = true };
    private static SheetCell Label(string text) => Cell(text, FieldSheetStyle.TableStatus);
    private static SheetCell Number(double? value, string format, FieldSheetStyle style) => new(value, Format: format) { FieldStyle = style };
    private static SheetCell TableNumber(double? value, string format = "0") => Number(value, format, format switch
    {
        "0.0" => FieldSheetStyle.TableCenteredDecimal,
        "0.00" => FieldSheetStyle.TableCenteredHundredths,
        _ => value >= 1000 ? FieldSheetStyle.TableCenteredGroupedInteger : FieldSheetStyle.TableCenteredInteger,
    });
}
