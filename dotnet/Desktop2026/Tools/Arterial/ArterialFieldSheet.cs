using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class ArterialFieldSheet
{
    internal static AnalysisSheet Build(ArterialInput input, ArterialResult result, DateTime? analyzedAt = null)
    {
        var survey = input.Method == ArterialMethod.TravelTimeSurvey;
        var method = survey ? "구간통행시간 조사자료" : "교통신호 접근지체";
        var equation = survey ? "식 12-2" : "식 12-3";
        var measure = ResultMeasure.HigherInclusive;
        var speed = ResultNumber.PreserveBand(result.Speed, 1, result.SpeedBoundaries, measure);
        var speedText = Measure(speed.Value, speed.Digits, measure);
        var intersections = input.Segments.Count(segment => segment.EndType == ArterialEnd.Intersection);
        var crosswalks = input.Segments.Count(segment => segment.EndType == ArterialEnd.Crosswalk && segment.IsSignal);
        const string title = "도시부 간선도로 서비스수준 분석";
        const string subtitle = "2026 도로용량편람 제12장";
        var analysisTime = (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm");
        List<IReadOnlyList<SheetCell>> grid = [[Cell(title, FieldSheetStyle.Title)], [Cell(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();

        Heading("1. 일반사항");
        Field("도로명", input.Name, "분석일시", analysisTime);
        Field("분석구간 시점", input.StartPoint, "종점", input.EndPoint);
        Field("진행방향", input.Direction, "산정방법", $"{method} 〈{equation}〉");
        Single("적용범위 (편람 1.1 · 3.1)", "한 방향 기본차로수 2차로 이상 · 신호기 평균간격 3 km 이하 · 분석구간 1.5 km 이상 · 신호 3개 이상");

        Heading("2. 입력자료 · 소구간 순행시간");
        Table([
            [Header("소구간 i"), Header("길이 l_{i} (m)"), Header("제한속도 S_{i}^{L} (km/h)"), Header("종점 유형"),
                Header("순행시간 T_{i}^{R} (초)"), Header("평균접근지체 d_{i}^{TH} (초)")],
            .. input.Segments.Select((segment, index) => (IReadOnlyList<SheetCell>)[Count(index + 1), DimensionCell(segment.Length),
                DimensionCell(segment.SpeedLimit), Label(segment.CombineWithNextCrosswalk ? "하류 횡단보도에 포함" : ArterialAnalysis.EndName(segment.EndType)),
                Decimal(segment.RunningTime), Decimal(result.AppliedSegmentDelays?[index])]),
            [Cell("구간 Σ", FieldSheetStyle.TableCenteredLabel), DimensionCell(result.Length, emphasized: true),
                Label("–"), Cell("구간순행시간", FieldSheetStyle.TableCenteredLabel), Decimal(result.RunningTime, emphasized: true),
                Decimal(survey ? null : result.Delay, emphasized: true)],
        ]);
        Line("T_{i}^{R} = 3.6 · l_{i} / S_{i}^{L}");

        Heading("3. 서비스수준 등급 기준표 〈식 12-1〉 · 〈표 12-4〉");
        Single("종점 유형 개수", $"신호교차로 n_{{SI}} = {intersections} 개   ·   신호횡단보도 n_{{SC}} = {crosswalks} 개");
        Table([
            [Header("서비스수준"), Header("신호교차로 d^{a,X}_{max,SI} (초)"), Header("신호횡단보도 d^{a,X}_{max,SC} (초)"),
                Header("평균통행시간 T^{T} (초)"), Header("평균통행속도 S^{T} (km/h)", 2)],
            .. result.Thresholds.Take(5).Select((threshold, index) =>
            {
                var limits = ArterialAnalysis.ApproachDelayLimits(index);
                var maximumTime = result.RunningTime + intersections * limits.Intersection + crosswalks * limits.Crosswalk;
                var selected = threshold.Los == result.Los;
                var boundaryDigits = selected ? speed.Digits : 1;
                var boundary = Measure(threshold.MinimumSpeed, boundaryDigits, ResultMeasure.HigherExclusive);
                return (IReadOnlyList<SheetCell>)[Cell(threshold.Los, selected ? FieldSheetStyle.TableSelectedStatus : FieldSheetStyle.TableStatus),
                    Count(limits.Intersection, right: true), Count(limits.Crosswalk, right: true),
                    RightText($"≦ {Value(maximumTime, "0.0")}", selected), RightText($"≧ {boundary}", selected, 2)];
            }),
            [Cell("F", result.Los == "F" ? FieldSheetStyle.TableSelectedStatus : FieldSheetStyle.TableStatus),
                RightText("–"), RightText("–"), RightText($"> {Value(3.6 * result.Length / result.Thresholds[4].MinimumSpeed, "0.0")}", result.Los == "F"),
                RightText($"< {Measure(result.Thresholds[4].MinimumSpeed, result.Los == "F" ? speed.Digits : 1, ResultMeasure.HigherExclusive)}", result.Los == "F", 2)],
        ]);
        Line("S_{min}^{X} = 3.6 · Σl_{i} / ( ΣT_{i}^{R} + n_{SI} · d^{a,X}_{max,SI} + n_{SC} · d^{a,X}_{max,SC} )");
        var approachLimits = Enumerable.Range(0, 5).Select(ArterialAnalysis.ApproachDelayLimits).ToArray();
        Line($"d^{{a,X}}_{{max,SI}} = 표 12-1 ({Limits(approachLimits.Select(limit => limit.Intersection))})   ·   d^{{a,X}}_{{max,SC}} = 표 12-1 ({Limits(approachLimits.Select(limit => limit.Crosswalk))}) — 신호교차로의 약 1/3");

        Heading($"4. 평균통행속도 산정 〈{equation}〉");
        Line(survey ? $"T^{{T}} = (1/n) · Σ T_{{i}}^{{T}} = (1/{Value(result.SurveySampleCount, "0")}) · {Value(result.TravelTime * result.SurveySampleCount, "0.#")} = {Value(result.TravelTime, "0.0")} 초" :
            $"T^{{T}} = Σ T_{{i}}^{{R}} + Σ d_{{i}}^{{TH}} = {Value(result.RunningTime, "0.0")} + {Value(result.Delay, "0.0")} = {Value(result.TravelTime, "0.0")} 초");
        Line($"S^{{T}} = 3.6 · Σl_{{i}} / T^{{T}} = 3.6 × {LinearDimension(result.Length)} / {Value(result.TravelTime, "0.0")} = {speedText} km/h");

        Heading("5. 서비스수준 판정");
        var band = result.Los[0] - 'A';
        var lower = band < 5;
        var thresholdText = Measure(result.Thresholds[lower ? band : 4].MinimumSpeed, speed.Digits, ResultMeasure.HigherExclusive);
        var condition = lower ? $"{result.Los} 최소 {thresholdText} ≤ {speedText}" : $"{speedText} < E 최소 {thresholdText}";
        if (band is > 0 and < 5)
            condition += $" < {(char)('A' + band - 1)} 최소 {Measure(result.Thresholds[band - 1].MinimumSpeed, speed.Digits, ResultMeasure.HigherExclusive)}";
        Line($"S^{{T}} {speedText} km/h : {condition} → 서비스수준 {result.Los}");

        Heading("결과");
        var summary = $"구간평균통행시간 T^{{T}} {Value(result.TravelTime, "0.0")} 초   ·   구간평균통행속도 S^{{T}} {speedText} km/h   ·   서비스수준 (LOS) {result.Los}";
        var resultCaption = Cell(summary, FieldSheetStyle.Result, 6) with { Header = true };
        grid.Add([resultCaption]);
        blocks.Add(new SheetResult(resultCaption.Text));
        blocks.AddRange(result.Notices.Select(notice => new SheetNote(notice)));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true,
            ColumnWidths = [12.710625, 24.710625, 24.710625, 24.410625, 19.110625, 23.810625],
            KhcsExcelPrint = true, GroupNumbers = true, CompactPdfTables = true, FitNotes = true,
            FieldPdfHandbookFooter = true, Timestamp = analysisTime,
            FieldPdfSideMargin = 48.52f, FieldPdfBodySize = 9, FieldPdfTableInsets = (7.5f, 4.6f),
        };

        void Heading(string text)
        {
            grid.Add([]);
            grid.Add([Cell(text, FieldSheetStyle.Band, 6) with { Header = true }]);
            blocks.Add(new SheetHeading(text, 0));
        }
        void Field(string a, string b, string c, string d)
        {
            grid.Add([Cell(a, FieldSheetStyle.Label), Cell(b, FieldSheetStyle.Value), Cell(c, FieldSheetStyle.Label, 2), Cell(d, FieldSheetStyle.Value, 2)]);
            if (blocks.LastOrDefault() is SheetFields existing)
                blocks[^1] = new SheetFields([.. existing.Items, (a, b), (c, d)]);
            else
                blocks.Add(new SheetFields([(a, b), (c, d)]));
        }
        void Single(string a, string b)
        {
            grid.Add([Cell(a, FieldSheetStyle.Label), Cell(b, FieldSheetStyle.Value, 5)]);
            blocks.Add(new SheetFields([(a, b)]) { SingleColumn = true });
        }
        void Line(string text, FieldSheetStyle style = FieldSheetStyle.Equation)
        {
            var cell = Cell(text, style);
            grid.Add([cell]);
            blocks.Add(new SheetNote(cell.Text));
        }
        void Table(List<IReadOnlyList<SheetCell>> rows)
        {
            grid.AddRange(rows);
            blocks.Add(new SheetTable(rows, 1));
        }
    }

    internal static string LinearDimension(double value) => DimensionCell(value).DisplayText(grouped: true);

    internal static SheetCell DimensionCell(double value, bool emphasized = false)
    {
        var shown = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        if (shown == Math.Truncate(shown))
            return Count(shown, right: true, emphasized: emphasized);
        var style = (emphasized, shown >= 1000) switch
        {
            (true, true) => FieldSheetStyle.TableMeasureGroupedDecimal,
            (true, false) => FieldSheetStyle.TableMeasureDecimal,
            (false, true) => FieldSheetStyle.TableGroupedDecimal,
            _ => FieldSheetStyle.TableDecimal,
        };
        return new SheetCell(shown, Format: "0.0") { FieldStyle = style };
    }

    private static string Limits(IEnumerable<double> values) => string.Join(" · ", values.Select(value => Value(value, "0")));
    private static SheetCell Cell(string value, FieldSheetStyle style, int span = 1) => new(SheetFormula.WithScripts(value), ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Label(string value, int span = 1) => Cell(value, FieldSheetStyle.TableStatus, span);
    private static SheetCell Header(string value, int span = 1) =>
        Cell(value, span > 1 ? FieldSheetStyle.TableMergedHeader : FieldSheetStyle.TableHeader, span) with { Header = true };
    private static SheetCell RightText(string value, bool emphasized = false, int span = 1)
    {
        var style = (emphasized, span > 1) switch
        {
            (true, true) => FieldSheetStyle.TableSelectedMergedNumberText,
            (false, true) => FieldSheetStyle.TableMergedNumberText,
            (true, false) => FieldSheetStyle.TableMeasureText,
            _ => FieldSheetStyle.TableMissing,
        };
        return Cell(value, style, span);
    }
    private static SheetCell Decimal(double? value, bool emphasized = false) => value is null ? RightText("", emphasized) :
        new SheetCell(value, Format: "0.0") { FieldStyle = emphasized ? FieldSheetStyle.TableMeasureDecimal : FieldSheetStyle.TableDecimal };
    private static SheetCell Count(double value, bool right = false, bool emphasized = false)
    {
        var style = (right, emphasized, value >= 1000) switch
        {
            (true, true, true) => FieldSheetStyle.TableMeasureGroupedInteger,
            (true, true, false) => FieldSheetStyle.TableMeasureInteger,
            (true, false, true) => FieldSheetStyle.TableGroupedInteger,
            (true, false, false) => FieldSheetStyle.TableInteger,
            (false, _, true) => FieldSheetStyle.TableCenteredGroupedInteger,
            _ => FieldSheetStyle.TableCenteredInteger,
        };
        return new SheetCell(value, Format: "0") { FieldStyle = style };
    }
}
