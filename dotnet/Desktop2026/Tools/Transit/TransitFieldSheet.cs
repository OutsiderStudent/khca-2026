using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class TransitFieldSheet
{
    internal const string PassengerCapacityLabel = "정류장 승객 용량";

    internal static AnalysisSheet Build(TransitInput input, TransitResult result, DateTime? analyzedAt = null)
    {
        const string title = "대중교통시설 용량 및 서비스수준 분석";
        const string subtitle = "2026 도로용량편람 제15장";
        var load = result.Load;
        var occupancy = Band(load.PersonsPerSeat, TransitAnalysis.OccupancyLimits, ResultMeasure.LowerInclusive, 2);
        var space = Band(load.AreaPerPerson, TransitAnalysis.SpaceLimits(input.Bus), ResultMeasure.HigherExclusive);
        var headway = Outcome(result.EffectiveHeadway, 2, ResultMeasure.LowerInclusive);
        var hours = Outcome(result.Hours, 2, ResultMeasure.HigherExclusive);
        List<IReadOnlyList<SheetCell>> grid = [[Cell(title, FieldSheetStyle.Title)], [Cell(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var fields = new List<IReadOnlyList<SheetCell>>();

        Heading("1. 일반사항");
        Field("노선명", input.Name, "분석일시", (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm"));
        Field("버스 형태", input.Bus switch { TransitBus.Seated => "좌석형", TransitBus.Circular => "순환형", _ => "입석형 도시형버스" },
            "통행로", input.Interrupted ? "단속류" : "연속류");
        Field("정류장 수", $"{input.Stops.Count} 개", TargetStopLabel(input, result), result.TargetStop is { } target ? $"{target} 번" : "직접 입력");

        Heading("2. 차내용량   〈표 15-3〉 · 〈표 15-4〉");
        Field("좌석당 탑승인원 (인/좌석)", occupancy, "1인당 점유면적 (㎡/인)", space);
        Field("입석승객", input.Seats > 0 ? load.Persons > input.Seats ? "있음" : "없음" : "해당 없음",
            "서비스수준", result.Load.Los ?? "—");
        Line(result.Stops.Count == 0 ? "" : StopResultsReference);

        Heading("3. 운행간격 및 운행시간   〈표 15-5〉 · 〈표 15-6〉");
        Field("노선별 배차간격 (분)", Number(input.Headway, "0"), "중복 운행 노선수 (개)", Number(input.RouteCount, "0"));
        Field("유효 배차간격 (분)", headway, "서비스수준", result.HeadwayLos ?? "—");
        Field("일 운행시간 (시간)", hours, "서비스수준", result.HoursLos ?? "—");

        Heading("4. 정차시간 산정   〈표 15-7〉");
        if (result.DwellBreakdown is { } dwell)
        {
            Field("승차 요율 (초/인)", Number(dwell.BoardingRate, "0.00"), "입석승객", dwell.Standing ? "있음" : "없음");
            Field("승차시간 (초)", Number(dwell.BoardingTime, "0.00"), "하차시간 (초)", Number(dwell.AlightingTime, "0.00"));
            Field("출입문 개폐시간 (초)", Number(input.DoorTime, "0.00"), "정차시간 t_{D} (초)", Outcome(result.Dwell, 2, ResultMeasure.Supply));
            Line(input.DwellMode == TransitDwell.PeakAverage ? "※ 첨두시 평균 승하차 인원을 별도로 적용했습니다(편람 예제4 방식)." : "대상 정류장의 승하차 인원을 사용했습니다.");
            Line(result.Stops.Count == 0 ? "" : StopResultsReference);
        }
        else
        {
            Single("정차시간 t_{D} (초)", Outcome(result.Dwell, 1, ResultMeasure.Supply));
            Line("관측 정차시간을 적용했습니다.");
        }

        Heading("5. 정차면 용량   〈식 15-1〉 · 〈식 15-2〉");
        Field("소거시간 t_{c} (초)", Outcome(result.Clearance, 1, ResultMeasure.Supply), input.TableClearance ? "감속 + 가속" : "산출 근거",
            input.TableClearance ? $"7 + {Value(result.Clearance - 7, "0.##")}  〈표 15-8〉" : "직접 입력");
        Field("정류장 버스대기 비율 t_{R} (%)", Number(input.QueuePercentage, "0.##"), "정차면 용량 보정계수 R", Number(result.Adjustment, "0.000"));
        if (input.Interrupted) Single("유효녹색시간 비율 g/C", Number(input.GreenRatio, "0.00"));
        Single("정차면 용량 c_{b} (대-버스/h)", Outcome(result.BerthCapacity, 0, ResultMeasure.Supply));

        Heading("6. 정류장 용량   〈식 15-3〉 ~ 〈식 15-6〉");
        Field("정차면 수 (면)", Number(result.Berths, "0"), "산출 근거",
            input.BerthsFromLength && input.StopLength > 0 && input.BerthLength > 0
                ? $"정류장 {Value(input.StopLength, "0.##")}m ÷ {Value(input.BerthLength, "0.##")}m" : "직접 입력");
        Field("이용효율계수 N", Number(result.Efficiency, "0.00"), "정류장 용량 c_{B} (대-버스/h)", Outcome(result.StopCapacity, 0, ResultMeasure.Supply));
        Field("차량당 승객수 P (명/대)", Number(input.PassengersPerBus, "0.##"), "정차면의 사람용량 c_{p}.b (명/h)", Outcome(result.PersonCapacity, 0, ResultMeasure.Supply));

        Heading("주의");
        Line("· 입석승객 판정은 출발 재차(승하차 반영 후 차내 인원) > 좌석수 기준입니다. 편람 제15장 예제1 풀이 ①의 「정류장 7-12」를 재현하는 기준입니다.");
        Line("· 표 15-7 「입석승객 있음 · 거스름 있음」은 인쇄값 5.0초 대신 본문 「+1초/인」 규칙을 준용해 6.0초를 적용했습니다.");
        Line("· 정차시간 t_{D} 는 편람 부록 A 정의(출입문 개폐시간 + 승객 승하차시간)대로 산정합니다. 편람 예제4·5·6 의 인쇄값은 개폐시간을 뺀 값으로 계산되어 있어 결과가 다를 수 있습니다.");
        Line("· 분석 과정의 중간값은 반올림·올림하지 않습니다(표출만 편람 자리수).");
        Line(result.Stops.Count == 0 ? "" : "· 전 정류장 표(편람 예제1·2 대응)는 [분석결과 내보내기] 파일에 담겨 있습니다.");

        Heading("결과");
        Summary($"차내용량 {space.DisplayText(grouped: true)} ㎡/인   ·   서비스수준 (LOS) {load.Los ?? "—"}");
        var operationSummary = result.HeadwayLos is { } intervalGrade && result.HoursLos is { } durationGrade
            ? (string.CompareOrdinal(intervalGrade, durationGrade) >= 0 ? intervalGrade : durationGrade)
            : "—";
        Summary($"유효 배차간격 {headway.DisplayText(grouped: true)} 분 · " +
            $"운행시간 {hours.DisplayText(grouped: true)} 시간   ·   서비스수준 (LOS) {operationSummary}");
        blocks.AddRange(result.Notices.Select(notice => new SheetNote(notice)));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true, ColumnWidths = [12.710625, 7.710625, 7.710625, 7.710625],
            KhcsExcelPrint = true, GroupNumbers = true, CompactPdfTables = true, FitNotes = true,
            FieldPdfSideMargin = 48.52f,
            FieldPdfColumnFractions = [.185f, .307f, .192f, .316f],
            FieldPdfTableInsets = (6, 0),
            FieldPdfBodySize = 9,
            StopResultsSupplement = result.Stops.Count == 0 ? null : BuildStops(input, result),
        };

        void Heading(string text)
        {
            Flush();
            grid.Add([]);
            grid.Add([Cell(text, FieldSheetStyle.Band, 4) with { Header = true }]);
            blocks.Add(new SheetHeading(text, 0));
        }
        void Field(string a, SheetCell b, string c, SheetCell d) => AddFields(Cell(a, FieldSheetStyle.Label), Data(b), Cell(c, FieldSheetStyle.Label), Data(d));
        void Single(string a, SheetCell b) => AddFields(Cell(a, FieldSheetStyle.Label), Data(b) with { ColumnSpan = 3 });
        void AddFields(params SheetCell[] cells) { grid.Add(cells); fields.Add(cells); }
        void Flush()
        {
            if (fields.Count == 0) return;
            blocks.Add(new SheetFields(fields.SelectMany(row => row.Chunk(2)).Select(pair =>
                (pair[0].Text, pair[1].DisplayText(grouped: true))).ToArray()));
            fields.Clear();
        }
        void Line(string text)
        {
            Flush();
            var cell = Cell(text, FieldSheetStyle.Note);
            grid.Add([cell]);
            blocks.Add(new SheetNote(cell.Text));
        }
        void Summary(string text)
        {
            grid.Add([Cell(text, FieldSheetStyle.Result, 4) with { Header = true }]);
            blocks.Add(new SheetResult(text));
        }
    }

    private const string StopResultsReference = "※ 전 정류장 표는 [분석결과 내보내기] 파일을 참조하세요.";
    internal static readonly string[] StopHeaders =
        ["번호", "정류장명", "승차", "하차", "탑승 인원", "정차 (초)", "점유면적 (㎡/인)", "서비스수준"];

    private static AnalysisSheet BuildStops(TransitInput input, TransitResult result)
    {
        const string title = "대중교통 정류장별 결과";
        var headers = StopHeaders.Select(text => Cell(text, FieldSheetStyle.TableHeader)).ToArray();
        var rows = result.Stops.Select(stop => (IReadOnlyList<SheetCell>)[
            StopNumber(stop.Number), Cell(stop.Stop.Name, FieldSheetStyle.TableMergedText),
            StopNumber(stop.Stop.Boarding), StopNumber(stop.Stop.Alighting), StopNumber(stop.Load.Persons),
            new SheetCell(ResultNumber.Quantize(stop.Dwell, 1, ResultMeasure.Supply)) { FieldStyle = FieldSheetStyle.TableCenteredDecimal },
            stop.Load.AreaPerPerson is double area
                ? StopArea(area, input.Bus)
                : Cell("—", FieldSheetStyle.TableStatus),
            Cell(stop.Load.Los ?? "—", FieldSheetStyle.TableStatus),
        ]).ToArray();
        var table = new SheetTable([headers, .. rows], 1);
        return new(title, "", [table])
        {
            Worksheet = new SheetTable([[Cell(title, FieldSheetStyle.Title)], [Cell("", FieldSheetStyle.Subtitle)],
                [Cell("노선명", FieldSheetStyle.Label), Cell(input.Name, FieldSheetStyle.Value, 7)],
                [Cell("정류장별 결과", FieldSheetStyle.Band, 8) with { Header = true }],
                headers.Select(cell => cell with { Header = true }).ToArray(), .. rows], 0),
            FieldWorksheet = true, KhcsExcelPrint = true, CompactPdfTables = true,
            ColumnWidths = [8, 21, 9, 9, 12, 11, 16, 12],
        };
    }

    private static SheetCell StopNumber(int value) => new(value)
    {
        FieldStyle = value >= 1000 ? FieldSheetStyle.TableCenteredGroupedInteger : FieldSheetStyle.TableCenteredInteger,
    };

    private static SheetCell StopArea(double area, TransitBus bus)
    {
        var display = ResultNumber.PreserveBand(area, 1, TransitAnalysis.SpaceLimits(bus), ResultMeasure.HigherExclusive);
        return new(display.Value, Format: "0." + new string('0', display.Digits))
        {
            FieldStyle = display.Digits switch
            {
                1 => FieldSheetStyle.TableCenteredDecimal,
                2 => FieldSheetStyle.TableCenteredHundredths,
                _ => FieldSheetStyle.TableCenteredThousandths,
            },
        };
    }

    internal static string TargetStopLabel(TransitInput input, TransitResult result) =>
        result.TargetStop is int stop && stop != input.TargetStop ? "최대부하 정류장" : "대상 정류장";

    private static SheetCell Band(double? value, IReadOnlyList<double> limits, ResultMeasure rule, int digits = 1)
    {
        if (value is not { } number) return "—";
        var band = ResultNumber.PreserveBand(number, digits, limits, rule);
        return Number(band.Value, "0." + new string('0', band.Digits));
    }

    private static SheetCell Outcome(double? value, int digits, ResultMeasure rule) => value.HasValue
        ? Number(ResultNumber.Quantize(value.Value, digits, rule), digits == 0 ? "0" : "0." + new string('0', digits)) : "—";
    private static SheetCell Cell(string text, FieldSheetStyle style, int span = 1) =>
        new(SheetFormula.WithScripts(text), ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Data(SheetCell value) =>
        value.FieldStyle == FieldSheetStyle.Default ? value with { FieldStyle = FieldSheetStyle.Value } : value;
    private static SheetCell Number(double? value, string format) => new(value, Format: format)
    {
        FieldStyle = format switch
        {
            "0.0" => FieldSheetStyle.FieldDecimal,
            "0.00" => FieldSheetStyle.FieldHundredths,
            "0.000" => FieldSheetStyle.Ratio,
            _ => value >= 1000 ? FieldSheetStyle.FieldGroupedInteger : FieldSheetStyle.FieldInteger,
        },
    };
}
