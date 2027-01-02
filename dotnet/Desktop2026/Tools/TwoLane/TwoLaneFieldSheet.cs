using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class TwoLaneFieldSheet
{
    private static readonly double[] LaneWidths = [3.5, 3.25, 3, 2.75];
    private static readonly double[] Clearances = [1.5, 1, .5, 0];

    internal static AnalysisSheet Build(TwoLaneInput input, TwoLaneResult result, DateTime? analyzedAt = null, bool fromTable = false)
    {
        var planning = input.Mode == TwoLaneMode.Planning;
        var isGrade = input.Grade;
        var hasLos = result.Los is not null;
        var columns = planning || isGrade ? 6 : 5;
        var title = "2차로도로 " + (isGrade ? "경사지" : "평지") + "의 " + (input.Mode switch
        {
            TwoLaneMode.ClimbingLane => "오르막차로 검토",
            TwoLaneMode.Planning => "계획 · 설계 분석",
            _ => "운영 상태 분석",
        });
        const string subtitle = "2026 도로용량편람 제7장";
        var target = result.Rows[input.Target];
        var suffix = isGrade ? "^{G}" : "";
        var pceFormat = GeneralRoadReports.TwoLanePceFormat(isGrade);
        var rules = result.Rows.Select(row => row.Flow).ToArray();
        string? peak = result.PeakFlow is { } flow
            ? ResultNumber.FormatBand(flow, 0, rules, ResultMeasure.LowerInclusive) + " 대/시/차로" : null;
        var capacity = Measure(result.Capacity, 0, ResultMeasure.Supply) + " 대/시/차로";
        var blocks = new List<SheetBlock>();
        List<IReadOnlyList<SheetCell>> grid = [[Styled(title, FieldSheetStyle.Title)], [Styled(subtitle, FieldSheetStyle.Subtitle)]];
        var fields = new List<IReadOnlyList<SheetCell>>();

        Heading("1. 일반사항");
        Fields("조사지점", input.Name, "조사일시", (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        Fields("방향", input.Direction.Length > 0 ? input.Direction : "-", "분석 구분",
            planning ? "계획 · 설계" : input.Mode == TwoLaneMode.ClimbingLane ? "오르막차로 검토" : "운영 상태");

        Heading("2. 도로조건");
        // The analysis table takes a design speed only for a climbing lane.
        Fields("설계속도", planning || fromTable && input.Mode != TwoLaneMode.ClimbingLane ? "—" : $"{Value(input.DesignSpeed, "0.##")} km/시", "지형", isGrade ? "경사지" : "평지");
        Fields("차로폭", $"{Value(LaneWidths[input.Width], "0.##")} m", "측방여유폭", $"{Value(Clearances[input.Clearance], "0.##")} m");
        if (isGrade)
        {
            var grade = result.EquivalentGrade?.SlopePercent is { } adjustedSlope ? (double)adjustedSlope : input.Slope;
            var length = result.EquivalentGrade?.LengthM is { } adjustedLength ? (double)adjustedLength : input.Length;
            Fields("경사도", Percent(grade), "경사구간 길이", $"{Value(length, "0.##")} m ({Value(length / 1000, "0.###")} km)");
        }
        else Single("앞지르기 가능구간 백분율", Percent(input.Passing * 20));

        Heading("3. 교통조건");
        if (planning)
        {
            Fields("연평균 일교통량 AADT", $"{Value(input.Aadt, "0")} 대/일", "설계시간계수 K", FieldNumber(input.K));
            Fields("중방향비율 D", FieldNumber(input.D, "0.0"), "설계 서비스수준", target.Los);
            Single("첨두시간계수 PHF_{D} 〈표 7-12〉", FieldNumber(target.DesignPhf));
        }
        else
        {
            Fields("일방향 교통량", input.Volume > 0 ? $"{Value(input.Volume, "0")} 대/시/차로" : "- (서비스 교통량 산정)",
                "첨두시간계수 PHF", result.Phf.HasValue ? FieldNumber(result.Phf) : new SheetCell("-"));
            Single($"첨두 환산 교통류율 V_{{P}}{suffix}", peak ?? "-");
        }
        Fields($"소형 중차량 P_{{HVS}}{suffix}", Percent(input.Small), $"중형 중차량 P_{{HVM}}{suffix}", Percent(input.Medium));
        Single($"대형 중차량 P_{{HVL}}{suffix}", Percent(input.Large));

        Heading("4. 보정 · 환산계수");
        Fields("기본용량", "1,700 승용차/시/차로", $"차로폭 · 측방여유폭 f_{{W}}{suffix}",
            $"{Value(result.WidthFactor, "0.000")}  〈표 {(isGrade ? "7-7" : "7-3")}〉");
        Fields($"승용차 환산계수 E_{{HVS}}{suffix}", $"{Value(result.SmallPce, pceFormat)}  〈표 {(isGrade ? "7-8" : "7-4")}〉",
            $"E_{{HVM}}{suffix}", $"{Value(result.MediumPce, pceFormat)}  〈표 {(isGrade ? "7-9" : "7-4")}〉");
        Fields($"E_{{HVL}}{suffix}", $"{Value(result.LargePce, pceFormat)}  〈표 {(isGrade ? "7-10" : "7-4")}〉",
            $"중차량 보정계수 f_{{HV}}{suffix}", $"{Value(result.HeavyFactor, "0.000")}  〈식 {(isGrade ? "7-7" : "7-5")}〉");
        if (isGrade)
        {
            FlushFields();
            var note = Styled($"※ 환산계수는 평균 오르막속도 S^{{G}} = {Value(result.ReferenceSpeedForPce, "0.##")} km/시 에서 " +
                "〈표 7-8〉~〈표 7-10〉 열 사이를 보간한 값 (〈식 7-8〉 · 60 초과는 60, 40 미만은 40)", FieldSheetStyle.Note);
            grid.Add([note]);
            blocks.Add(new SheetNote(note.Text));
        }

        Heading(planning ? "5. 서비스수준별 소요 차로수" : "5. 서비스수준 분석");
        var table = new List<IReadOnlyList<SheetCell>>();
        if (planning)
        {
            table.Add([Header("서비스수준"), Header("SF_{i} (대/시/차로)", 2), Header("PHF_{i}"), Header("PDDHV (대/시)"), Header("차로수 N")]);
            table.AddRange(result.Rows.Select(row =>
            {
                var selected = row == target;
                var precision = selected ? FieldSheetStyle.TableSelectedHundredths : FieldSheetStyle.TableCenteredHundredths;
                return (IReadOnlyList<SheetCell>)[Status(selected ? $"{row.Los} ◀" : row.Los, selected), Supply(row.Flow, selected),
                    Number(row.DesignPhf, "0.00", precision), Integer(row.DesignFlow, selected, merged: false),
                    Number(row.Lanes, "0.00", precision)];
            }));
        }
        else
        {
            var limit = isGrade ? "표 7-6" : "표 7-2";
            List<SheetCell> headers = [Header("서비스수준")];
            if (isGrade) headers.Add(Header("평균 오르막속도 (km/시)"));
            headers.AddRange([Header($"(V/c)_{{i}}{suffix}  〈{limit}〉"), Header($"SF_{{i}}{suffix} (대/시/차로)", 2), Header("판정")]);
            table.Add(headers);
            table.AddRange(result.Rows.Select(row =>
            {
                var selected = row.Los == result.Los;
                List<SheetCell> cells = [Status(row.Los, selected)];
                if (isGrade) cells.Add(Status($"≥ {Value(row.Speed, "0")}", selected));
                cells.AddRange([Number(row.Vc, "0.000", selected ? FieldSheetStyle.TableSelectedThousandths : FieldSheetStyle.TableCenteredThousandths),
                    Supply(row.Flow, selected), Status(selected ? "◀ 판정" : hasLos && row.Los[0] > result.Los![0] ? "V_{P} ≤ SF" : "", selected)]);
                return (IReadOnlyList<SheetCell>)cells;
            }));
        }
        grid.AddRange(table);
        blocks.Add(new SheetTable(table, 1));

        if (planning)
        {
            AddFields(Styled($"설계 {target.Los} 필요 차로수(편도)", FieldSheetStyle.Label),
                Styled($"{Value(target.Lanes)} → {result.Lanes} 차로", FieldSheetStyle.Value),
                Styled("4차로(방향별 2차로) 검토", FieldSheetStyle.Label, 2),
                Styled(result.NeedsFourLaneReview ? "필요" : "불필요", FieldSheetStyle.Value, 2));
            if (result.ExpansionYears is { } expansionYears)
            {
                Heading("6. 확장 시기 검토");
                Fields("현재 교통량", $"{Value(input.CurrentVolume, "0")} 대/시", "연평균 증가율", Percent(input.GrowthPercent));
                Fields("확장 기준 서비스수준", result.Rows[input.ExpansionTarget].Los, "공사 소요기간", $"{Value(input.ConstructionYears, "0.##")} 년");
                var start = result.ConstructionStartYears switch
                {
                    null => "—",
                    <= 0 => "즉시 착수 검토 (0.00 년)",
                    { } years => $"{PlanningDuration(years)} 이내",
                };
                Fields("도달 연수", PlanningDuration(expansionYears), "공사 착수 시기", start);
            }
        }
        else if (isGrade && hasLos)
        {
            Heading("6. 서비스수준 판정");
            Fields("현장조사 교통량", $"{Value(input.Volume, "0")} 대/시/차로", $"첨두 환산 교통류율 V_{{P}}{suffix}", peak ?? "—");
            Fields("용량", capacity, "평균 오르막속도 〈그림 7-4 보간〉", $"{GeneralRoadReports.TwoLaneUphillSpeed(result)} km/시");
            Single("서비스수준 판정", result.Los!);
        }

        if (result.Climbing is { } climb)
        {
            Heading("7. 오르막차로 검토");
            Fields("표준트럭 속도 감소", $"{Value(climb.SpeedLoss, "0.0")} km/h",
                "설치 길이", climb.InstallationLength is { } metres ? $"{Value(metres, "0.##")} m" : "—");
            if (climb.StartOffset.HasValue && climb.EndOffset.HasValue)
                Fields("설치 시점", $"{Value(climb.StartOffset, "0.##")} m", "설치 종점", $"{Value(climb.EndOffset, "0.##")} m");
        }
        if (result.Improvement is { } improvement)
        {
            Heading("개량시설 검토");
            if (improvement.TurnoutMinimumM is { } minimum)
                Fields("대피차로 최소 길이", $"{Value(minimum, "0")} m", "판정", improvement.TurnoutMeetsMinimum == true ? "충족" : "미충족");
            if (input.ShortFourLaneLengthKm.HasValue)
                Single("짧은 4차로 길이", $"{input.ShortFourLaneLengthKm:0.##} km");
        }

        Heading("결과");
        if (planning)
            Fields("설계 서비스수준", target.Los, "소요 차로수(편도)", $"{Value(target.Lanes)} 차로");
        else if (!hasLos)
            Single("서비스수준 판정", "교통량 입력 시 수행");
        else if (!isGrade)
            Single("용량 (SF_{E})", capacity);
        FlushFields();
        var summary = planning ? $"필요 차로수 편도 {result.Lanes} 차로   ·   서비스수준 (LOS) {target.Los}"
            : hasLos ? $"첨두 환산 교통류율 V_{{P}}{suffix} {peak}   ·   서비스수준 (LOS) {result.Los}" : $"용량 {capacity}";
        var resultCaption = Styled(summary, FieldSheetStyle.Result, columns) with { Header = true };
        grid.Add([resultCaption]);
        blocks.Add(new SheetResult(resultCaption.Text));

        var last = hasLos && result.Los != "F" ? 10.410625 : 7.710625;
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true,
            ColumnWidths = planning ? [12.710625, 7.710625, 7.710625, 7.710625, 15.710625, 10.710625]
                : isGrade ? [12.710625, 24.710625, 21.110625, 7.710625, 7.710625, last]
                : [12.710625, 20.410625, 7.710625, 7.710625, last],
            KhcsExcelPrint = true, CompactPdfTables = true, FitNotes = true, GroupNumbers = true,
        };

        void Heading(string text)
        {
            FlushFields();
            grid.Add([]);
            grid.Add([Styled(text, FieldSheetStyle.Band, columns) with { Header = true }]);
            blocks.Add(new SheetHeading(text, 1));
        }

        void Fields(string label, SheetCell first, string otherLabel, SheetCell second) =>
            AddFields(Styled(label, FieldSheetStyle.Label), Field(first, 1),
                Styled(otherLabel, FieldSheetStyle.Label, columns == 6 ? 2 : 1), Field(second, 2));

        void Single(string label, SheetCell value) =>
            AddFields(Styled(label, FieldSheetStyle.Label), Field(value, columns - 1));

        void AddFields(params SheetCell[] cells)
        {
            grid.Add(cells);
            fields.Add(cells);
        }

        void FlushFields()
        {
            if (fields.Count == 0) return;
            blocks.Add(new SheetTable(fields.ToArray(), 0));
            fields.Clear();
        }
    }

    private static string Percent(double value) => $"{Value(value, "0.##")} %";
    private static string PlanningDuration(double years)
    {
        if (!double.IsFinite(years)) return $"{Value(years)} 년";
        var months = Math.Round(years % 1 * 12, MidpointRounding.AwayFromZero);
        var wholeYears = Math.Floor(years) + Math.Floor(months / 12);
        return $"{Value(years)} 년 ({Value(wholeYears, "0")}년 {Value(months % 12, "0")}개월)";
    }
    private static SheetCell Styled(string value, FieldSheetStyle style, int span = 1) =>
        new(SheetFormula.WithScripts(value), ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Header(string value, int span = 1) =>
        Styled(value, span == 1 ? FieldSheetStyle.TableHeader : FieldSheetStyle.TableMergedHeader, span) with { Header = true };
    private static SheetCell Number(double? value, string format, FieldSheetStyle style, int span = 1) =>
        new(value, Format: format, ColumnSpan: span) { FieldStyle = style };
    private static SheetCell FieldNumber(double? value, string format = "0.00") =>
        Number(value, format, format == "0.0" ? FieldSheetStyle.FieldDecimal : FieldSheetStyle.FieldHundredths);
    private static SheetCell Field(SheetCell value, int span) => value with
    {
        ColumnSpan = span,
        FieldStyle = value.FieldStyle == FieldSheetStyle.Default ? FieldSheetStyle.Value : value.FieldStyle,
    };
    private static SheetCell Status(string text, bool selected) =>
        Styled(text, selected ? FieldSheetStyle.TableSelectedStatus : FieldSheetStyle.TableStatus);
    private static SheetCell Integer(double? value, bool selected, bool merged)
    {
        var grouped = value >= 1000;
        var style = (selected, merged, grouped) switch
        {
            (false, false, false) => FieldSheetStyle.TableCenteredInteger,
            (false, false, true) => FieldSheetStyle.TableCenteredGroupedInteger,
            (false, true, false) => FieldSheetStyle.TableMergedInteger,
            (false, true, true) => FieldSheetStyle.TableMergedGroupedInteger,
            (true, false, false) => FieldSheetStyle.TableSelectedInteger,
            (true, false, true) => FieldSheetStyle.TableSelectedGroupedInteger,
            (true, true, false) => FieldSheetStyle.TableSelectedMergedInteger,
            _ => FieldSheetStyle.TableSelectedMergedGroupedInteger,
        };
        return Number(value, "0", style, merged ? 2 : 1);
    }
    private static SheetCell Supply(double value, bool selected) => Integer(value, selected, merged: true).AsResult(ResultMeasure.Supply);
}
