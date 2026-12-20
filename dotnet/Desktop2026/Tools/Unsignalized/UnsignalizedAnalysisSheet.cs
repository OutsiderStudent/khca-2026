using System.Globalization;
using System.Text.RegularExpressions;
using Khcm.Edition2026;
using static Khcm.Desktop.AnalysisResultDisplay;

namespace Khcm.Desktop;

internal static class UnsignalizedAnalysisSheet
{
    private static readonly Regex FormulaSymbols = new(@"\b(?:Vc,x|V[ltri]|t[cf],x|c(?:[pm],[xi]|SH|R))\b");

    private const string DateFormat = "yyyy-MM-dd HH:mm";

    internal static AnalysisSheet Build(UnsignalizedInput input, UnsignalizedResult result, DateTime analyzedAt)
    {
        var stop = input.Control == ControlType.TwoWayStop;
        var heading = stop ? "양방향정지 교차로" : "무통제 교차로";
        var timestamp = analyzedAt.ToString(DateFormat, CultureInfo.InvariantCulture);
        var axis = result.Major == MajorAxis.NorthSouth ? "AP1 · AP3 (남북)" : "AP2 · AP4 (동서)";
        var hours = Quantity(input.Hours > 0 ? input.Hours : 1, "시", "0.##");
        var blocks = new List<SheetBlock>
        {
            Band("1. 일반사항"),
            new SheetFields(
            [
                ("교차로명", input.Name), ("조사일시", input.SurveyedAt?.ToString(DateFormat, CultureInfo.InvariantCulture) ??
                    input.SurveyDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? timestamp),
                ("운영 유형", heading), ("가지 수", input.Missing is null ? "4지" : "3지"),
            ]),
        };
        if (input.Missing is { } absent) blocks.Add(new SheetFields([("부재 접근로", Arm(absent))]));
        if (stop)
        {
            blocks.Add(new SheetFields([("주도로", axis), ("차로 형태 〈표 10-1〉", input.TwoLaneMajor ? "2×1 형태" : "1×1 형태")]));
            blocks.Add(new SheetFields([("분석 시간 주기 T", hours)]));
        }

        var approachRows = result.Movements.GroupBy(movement => movement.Source)
            .Select(group =>
            {
                double? Flow(Turn turn) => group.SingleOrDefault(movement => movement.Turn == turn)?.Demand.Adjusted ?? 0;
                return new SheetCell[] { Arm(group.Key), N(Flow(Turn.Left)), N(Flow(Turn.Through)), N(Flow(Turn.Right)),
                    N(group.Sum(movement => movement.Demand.Adjusted)), LayoutLabel(stop ? input.Approaches[(int)group.Key].Lanes : LanePlan.Shared) };
            });
        blocks.Add(Band("2. 자료입력 과정"));
        blocks.Add(new SheetFields([("승용차 환산계수", "중차량(대형차량) 1.8 일괄 적용  〈편람 §10-2〉")]));
        blocks.Add(Table(["접근로", "좌회전 Vl", "직진 Vt", "우회전 Vr", "합계 (pcph)", "차로 구성"], approachRows));
        var adjusted = Quantity(result.Adjusted, "pcph");
        blocks.Add(new SheetFields([("교차로 총교통량", adjusted)]));

        if (stop) AddTwoWayStop(blocks, result, hours);
        else AddUncontrolled(blocks, result, axis, adjusted);

        if (result.Adjusted == 0 && !blocks.OfType<SheetResult>().Any()) blocks.Add(new SheetResult("서비스수준 (LOS) 미산정"));
        var report = new AnalysisSheet($"{heading} 서비스수준 분석",
            $"한국도로용량편람 2026 · {Program.ProductName}   ·   {input.Name}   ·   분석 일시 {timestamp}", blocks)
        {
            SignalReport = true,
            CompactPdfTables = true,
            Timestamp = timestamp,
            ColumnWidths = stop ? [16.710625, 12.810625, 12.810625, 14.810625, 13.710625, 24.710625] :
                [12.710625, 11.410625, 9.410625, 11.410625, 13.710625, 23.710625],
        };
        return report with
        {
            Worksheet = stop ? TwoWayStopWorksheet(report) : UncontrolledWorksheet(report, result.Grade),
            FieldWorksheet = true,
            KhcsExcelPrint = true,
        };
    }

    private static SheetTable TwoWayStopWorksheet(AnalysisSheet report)
    {
        List<IReadOnlyList<SheetCell>> rows =
            [[Styled(report.Title, FieldSheetStyle.Title)], [Styled("2026 도로용량편람 제10장", FieldSheetStyle.Subtitle)]];
        var section = 0;
        foreach (var block in report.Blocks)
        {
            switch (block)
            {
                case SheetHeading heading:
                    section++;
                    rows.Add([]);
                    rows.Add([new SheetCell(ReportFormula(heading.Text), ColumnSpan: 6, Header: true)
                        { FieldStyle = FieldSheetStyle.Band }]);
                    break;
                case SheetFields fields:
                    foreach (var pair in fields.Items.Chunk(2))
                        rows.Add(pair.Length == 1
                            ? [Styled(pair[0].Label, FieldSheetStyle.Label), Styled(pair[0].Value, FieldSheetStyle.Value, 5)]
                            : [Styled(pair[0].Label, FieldSheetStyle.Label), Styled(pair[0].Value, FieldSheetStyle.Value),
                                Styled(pair[1].Label, FieldSheetStyle.Label, 2), Styled(pair[1].Value, FieldSheetStyle.Value, 2)]);
                    break;
                case SheetTable table:
                    for (var row = 0; row < table.Rows.Count; row++)
                    {
                        var current = table.Rows[row];
                        var header = row < table.HeaderRows;
                        var selected = section == 6 && current[0].Text.EndsWith("◀", StringComparison.Ordinal);
                        rows.Add(current.Select((cell, column) =>
                        {
                            var ordinaryInteger = !header && cell.Format == "0.0" && (section, column) is (2, <= 4) or (3, 1 or 2) or (4, 1)
                                && cell.Value is double value && Math.Abs(value - Math.Truncate(value)) < 1e-9;
                            var display = ordinaryInteger ? cell with { Format = "0" } : cell;
                            return display with
                            {
                                Value = display.Value is string text ? ReportFormula(text) : display.Value,
                                Header = header, FieldStyle = CellStyle(display, section, column, header, selected),
                            };
                        }).ToArray());
                    }
                    break;
                case SheetNote note:
                    rows.Add([Styled(note.Text, FieldSheetStyle.Note)]);
                    break;
                case SheetResult result:
                    rows.Add([Styled(result.Text, FieldSheetStyle.Result, 6) with { Header = true }]);
                    break;
            }
        }
        return new SheetTable(rows, 0);
    }

    private static SheetTable UncontrolledWorksheet(AnalysisSheet report, string? grade)
    {
        List<IReadOnlyList<SheetCell>> rows =
            [[Styled(report.Title, FieldSheetStyle.Title)], [Styled("", FieldSheetStyle.Subtitle)]];
        var section = 0;
        foreach (var block in report.Blocks)
        {
            switch (block)
            {
                case SheetHeading heading:
                    section++;
                    rows.Add([]);
                    rows.Add([Styled(heading.Text, FieldSheetStyle.Band, 6) with { Header = true }]);
                    break;
                case SheetFields fields:
                    foreach (var pair in fields.Items.Chunk(2))
                        rows.Add(pair.Length == 1
                            ? [Styled(pair[0].Label, FieldSheetStyle.Label), Styled(pair[0].Value, FieldSheetStyle.Value, 5)]
                            : [Styled(pair[0].Label, FieldSheetStyle.Label), Styled(pair[0].Value, FieldSheetStyle.Value),
                                Styled(pair[1].Label, FieldSheetStyle.Label, 2), Styled(pair[1].Value, FieldSheetStyle.Value, 2)]);
                    break;
                case SheetTable table when section == 2:
                    rows.Add(table.Rows[0].Select(cell => cell with
                    {
                        Value = ReportFormula(cell.Text),
                        FieldStyle = FieldSheetStyle.TableHeader,
                    }).ToArray());
                    foreach (var cells in table.Rows.Skip(1))
                    {
                        var row = cells.Select((cell, column) => cell with
                        {
                            FieldStyle = UncontrolledApproachStyle(cell, column),
                        }).ToArray();
                        rows.Add(row);
                    }
                    break;
                case SheetTable coefficient when section == 4:
                    rows.Add(coefficient.Rows[0].Select((cell, column) => cell with
                    {
                        FieldStyle = column == 1 ? FieldSheetStyle.FieldFourDecimals
                            : column == 3 ? FieldSheetStyle.Value : FieldSheetStyle.Label,
                    }).ToArray());
                    break;
                case SheetTable criteria:
                    rows.Add(criteria.Rows[0].Select((cell, column) => cell with
                    {
                        FieldStyle = column == 0 ? FieldSheetStyle.TableHeader : FieldSheetStyle.TableMergedHeader,
                    }).ToArray());
                    foreach (var cells in criteria.Rows.Skip(1))
                    {
                        var selected = cells[0].Text == grade + " ◀";
                        rows.Add(cells.Select((cell, column) => cell with
                        {
                            FieldStyle = selected
                                ? column == 0 ? FieldSheetStyle.TableSelectedStatus : FieldSheetStyle.TableSelectedMergedStatus
                                : column == 0 ? FieldSheetStyle.TableStatus : FieldSheetStyle.TableMergedStatus,
                        }).ToArray());
                    }
                    break;
                case SheetNote note:
                    rows.Add([Styled(note.Text, FieldSheetStyle.Note)]);
                    break;
                case SheetResult result:
                    rows.Add([Styled(result.Text, FieldSheetStyle.Result, 6) with { Header = true }]);
                    break;
            }
        }
        return new SheetTable(rows, 0);
    }

    private static FieldSheetStyle UncontrolledApproachStyle(SheetCell cell, int column)
    {
        if (column == 0) return FieldSheetStyle.TableText;
        if (column == 5) return FieldSheetStyle.TableStatus;
        if (cell.Value is double value && value == Math.Truncate(value))
            cell = cell with { Format = "0" };
        return CellStyle(cell, 2, column, false, false);
    }

    private static FieldSheetStyle CellStyle(SheetCell cell, int section, int column, bool header, bool selected)
    {
        if (header) return cell.ColumnSpan > 1 ? FieldSheetStyle.TableMergedHeader : FieldSheetStyle.TableHeader;
        if (column == 0) return FieldSheetStyle.TableCenteredLabel;
        if (section == 5 && column == 2) return FieldSheetStyle.TableMergedText;
        if (!cell.IsNumber) return selected ? FieldSheetStyle.TableSelectedStatus : FieldSheetStyle.TableStatus;
        if (section == 4 && column == 4) return cell.Format.Contains('E')
            ? FieldSheetStyle.TableMergedScientific : FieldSheetStyle.TableSelectedMergedHundredths;
        var emphasis = selected || (section, column) is (2, 4) or (3, 5) or (5, 3);
        if (cell.Format == "0" && cell.Value is double value && value >= 1000)
            return emphasis ? FieldSheetStyle.TableSelectedGroupedInteger : FieldSheetStyle.TableCenteredGroupedInteger;
        return (cell.Format, emphasis) switch
        {
            ("0", true) => FieldSheetStyle.TableSelectedInteger,
            ("0", false) => FieldSheetStyle.TableCenteredInteger,
            ("0.000", _) => FieldSheetStyle.TableCenteredThousandths,
            (_, true) => FieldSheetStyle.TableSelectedDecimal,
            _ => FieldSheetStyle.TableCenteredDecimal,
        };
    }

    private static SheetCell Styled(string value, FieldSheetStyle style, int span = 1) =>
        new(value, ColumnSpan: span) { FieldStyle = style };

    private static object ReportFormula(string text) =>
        SheetFormula.WithScripts(FormulaSymbols.Replace(text, match => $"{match.Value[0]}_{{{match.Value[1..]}}}"));

    private static void AddTwoWayStop(List<SheetBlock> blocks, UnsignalizedResult result, string hours)
    {
        var movements = result.Movements.Where(movement => movement.Potential.HasValue && movement.Demand.Observed > 0).ToArray();
        blocks.Add(Band("3. 상충교통류 Vc,x · 시간간격 · 잠재용량 cp,x  〈그림 10-5〉 · 〈표 10-1〉 · 〈식 10-1〉"));
        blocks.Add(Table(["이동류", "V (pcph)", "Vc,x (pcph)", "tc,x (초)", "tf,x (초)", "cp,x (pcph)"],
            movements.Select(m => new SheetCell[] { $"{MovementName(m.Source, m.Turn)}  (유형{m.PriorityType})",
                N(m.Demand.Adjusted), N(m.Conflict), N(m.Critical), N(m.FollowUp), N(m.Potential, "0") })));

        blocks.Add(Band("4. 저항계수 p  〈식 10-2〉 · 〈식 10-3〉", startsPdfPage: movements.Length > 0));
        blocks.Add(Table(["이동류", "V (pcph)", "cp,x (pcph)", "x = Vi/cp,i", new("p", 2)],
            movements.Select(m => new SheetCell[] { MovementName(m.Source, m.Turn), N(m.Demand.Adjusted),
                N(m.Potential, "0"), N(m.PotentialDemandRatio, "0.000"), new(m.Impedance, 2, Format: ResistanceFormat(m.Impedance)) })));

        blocks.Add(Band("5. 이동용량 cm,x  〈그림 10-8〉"));
        blocks.Add(Table(["이동류", "cp,x (pcph)", new("적용 저항계수", 3), "cm,x (pcph)"],
            movements.Select(m => new SheetCell[] { MovementName(m.Source, m.Turn), N(m.Potential, "0"),
                new(ResistanceText(result, m), 3) { FitText = true }, N(m.Capacity, "0").AsResult(ResultMeasure.Supply) })));

        var worst = result.LaneGroups.MaxBy(group => group.Delay);
        // Allow one page for the resistance and capacity schedules on a full four-leg report.
        blocks.Add(Band("6. 차로배분 용량 cSH · 평균운영지체 d · 서비스수준  〈식 10-4〉 · 〈식 10-5〉 · 〈표 10-2〉",
            startsPdfPage: movements.Length >= 8));
        blocks.Add(Table(["배분된 차로", "V (pcph)", "cSH (pcph)", "cR = cSH − V", "d (초/대)", "LOS"],
            result.LaneGroups.Select(group => new SheetCell[] { GroupName(group) + (ReferenceEquals(group, worst) ? " ◀" : ""),
                N(group.Demand), N(group.Capacity, "0").AsResult(ResultMeasure.Supply), N(group.ReserveCapacity, "0").AsResult(ResultMeasure.Supply), N(group.Delay).AsResult(ResultMeasure.LowerInclusive), group.Grade })));
        blocks.Add(new SheetFields([("분석 시간 주기 T", hours)]));
        blocks.Add(Band("7. 분석 로그"));
        blocks.Add(new SheetNote(hours == "1 시"
            ? "· 분석 시간 주기 T = 1 시 — 편람 예제 1·2 는 T = 1.0 시(60분) 기준으로 풀이되어 있습니다."
            : $"· 분석 시간 주기 T = {hours}"));

        blocks.Add(Band("결과"));
        var delay = result.WorstDelay is double value && double.IsFinite(value)
            ? $"{DelayDisplay(value, result.Grade)} 초/대"
            : Quantity(result.WorstDelay, "초/대");
        blocks.Add(new SheetFields(
        [
            ("지체가 가장 큰 차로", worst is null ? "" : GroupName(worst)), ("평균운영지체 d", delay),
            ("교통량 가중 운영지체 (참고)", Quantity(result.WeightedDelay, "초/대")),
        ]));
        if (result.Grade is { } grade)
            blocks.Add(new SheetResult($"평균운영지체 d {delay}   ·   서비스수준 (LOS) {grade}"));
    }

    private static void AddUncontrolled(List<SheetBlock> blocks, UnsignalizedResult result, string axis, string adjusted)
    {
        var conflicts = result.Conflicts is double count ? ResultNumber.Format(count, 0, ResultMeasure.LowerInclusive) + " 회/h" : NotCalculated;
        adjusted = ResultNumber.Format(result.Adjusted, 1, ResultMeasure.LowerInclusive) + " pcph";
        blocks.Add(Band("3. 주도로의 교통량 비 산정  〈그림 10-11〉"));
        blocks.Add(new SheetFields(
        [
            ("주도로", result.MajorShare.HasValue ? axis : ""), ("주도로 교통량", Quantity(result.MajorVolume, "pcph")),
            ("교차로 총교통량", adjusted), ("주도로 교통량비", Quantity(result.MajorShare * 100, "%")),
        ]));
        blocks.Add(Band("4. 시간당 상충횟수  〈식 10-6〉 · 〈표 10-3〉"));
        blocks.Add(TableWithoutHeader(
            ["회귀식 계수 a 〈표 10-3〉", N(result.ConflictCoefficient, "0.0000"),
                new("시간당 상충횟수", 2), new(conflicts, 2)]));

        blocks.Add(Band("5. 서비스수준 판정  〈표 10-4〉"));
        if (result.VolumeBand is int band)
        {
            var bandLabel = band switch
            {
                0 => "＜ 60%", 1 => "60% 이상 70% 미만", _ => "70% 이상",
            };
            var volumes = UnsignalizedAnalysis.UncontrolledVolumeLimits(band);
            var conflictLimits = UnsignalizedAnalysis.UncontrolledConflictLimits;
            blocks.Add(Table(
                ["서비스수준", new($"교차로 총교통량 (pcph) · 주도로비 {bandLabel}", 3), new("시간당 상충횟수 (회/h)", 2)],
                Enumerable.Range(0, volumes.Count + 1).Select(index =>
                {
                    var grade = ((char)('A' + index)).ToString();
                    var limit = Math.Min(index, volumes.Count - 1);
                    var sign = index < volumes.Count ? "≤" : "＞";
                    return new SheetCell[] { grade == result.Grade ? grade + " ◀" : grade,
                        new($"{sign} {volumes[limit]:N0}", 3), new($"{sign} {conflictLimits[limit]:N0}", 2) };
                })));
        }
        blocks.Add(new SheetFields(
            [("교통량 기준 판정 (편람 우선)", result.Grade ?? ""), ("상충횟수 기준 판정 (참고)", result.ConflictGrade ?? "")]));
        blocks.Add(Band("6. 분석 로그", startsPdfPage: result.Grade is not null));
        if (result.Grade is { } volumeGrade && result.ConflictGrade is { } conflictGrade && volumeGrade != conflictGrade)
            blocks.Add(new SheetNote($"· 교통량 기준 {volumeGrade} · 상충횟수 기준 {conflictGrade} 로 판정이 갈립니다 — 편람 §10-2-2 에 따라 〈표 10-4〉 교통량 기준을 채택했습니다."));
        blocks.Add(Band("결과"));
        blocks.Add(new SheetFields([("교차로 총교통량", adjusted), ("시간당 상충횟수", conflicts)]));
        if (result.Grade is { } gradeResult)
            blocks.Add(new SheetResult($"시간당 상충횟수 {conflicts}   ·   서비스수준 (LOS) {gradeResult}"));
    }

    internal static string VolumeBandLabel(int band) => band switch
    {
        0 => "60% 미만", 1 => "60% 이상 70% 미만", _ => "70% 이상",
    };

    internal static string DelayDisplay(double? delay, string? grade, string missing = NotCalculated) =>
        ResultNumber.Format(delay, 1, ResultMeasure.LowerInclusive, missing: missing);

    internal static string ResistanceText(UnsignalizedResult result, Movement movement)
    {
        var factors = result.AppliedFactors(movement.Source, movement.Turn);
        if (factors.Count > 0)
            return string.Join(" × ", factors.Select(factor =>
                $"P({MovementName(factor.Source, factor.Turn)})={factor.Factor.ToString(ResistanceFormat(factor.Factor))}"));
        return movement.PriorityType == 1 ? "통행우선순위 1 (cm,x = cp,x)" : "저항 없음 (cm,x = cp,x)";
    }

    private static string ResistanceFormat(double? value) => value is > 0 and < .005 ? "0.0000E+0" : "0.00";

    private static SheetHeading Band(string text, bool startsPdfPage = false) => new(text, 0) { StartsPdfPage = startsPdfPage };
    private static SheetTable Table(SheetCell[] header, IEnumerable<SheetCell[]> rows) => new([header, .. rows], 1);
    private static SheetTable TableWithoutHeader(SheetCell[] row) => new([row], 0);
    private static SheetCell N(double? value, string format = "0.0") => new(value, Format: format);
    private static string Quantity(double? value, string unit, string format = "#,##0.#") =>
        value is null ? "" : double.IsFinite(value.Value)
            ? $"{value.Value.ToString(format, CultureInfo.InvariantCulture)} {unit}" : N(value).Text;
    private static string Arm(Approach approach) => $"AP{(int)approach + 1} ({UnsignalizedAnalysis.ApproachName(approach)})";
    private static string ShortTurn(Turn turn) => turn switch { Turn.Left => "좌", Turn.Through => "직", _ => "우" };
    private static string MovementName(Approach approach, Turn turn) => $"{UnsignalizedAnalysis.ApproachName(approach)} {ShortTurn(turn)}";
    private static string GroupName(LaneGroup group) =>
        $"{UnsignalizedAnalysis.ApproachName(group.Source)} {string.Join("·", group.Turns.Select(ShortTurn))}";
    private static string LayoutLabel(LanePlan plan) => plan switch
    {
        LanePlan.LeftExclusive => "좌 전용 | 직·우 공용 (2차로)",
        LanePlan.RightExclusive => "좌·직 공용 | 우 전용 (2차로)",
        LanePlan.AllExclusive => "좌 | 직 | 우 전용 (3차로)",
        _ => "좌·직·우 공용 (1차로)",
    };
}
