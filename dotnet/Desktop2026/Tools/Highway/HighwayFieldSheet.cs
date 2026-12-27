using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class HighwayFieldSheet
{
    internal static AnalysisSheet Build(HighwayResult result, DateTime? analyzedAt = null)
    {
        var input = result.Input;
        var title = "고속도로 기본 구간" + (input.Mode switch
        {
            HighwayMode.Operation when input.UsesWorkZone => " 공사구간 용량 산정",
            HighwayMode.Operation when input.Tunnel => " 터널구간 용량 산정",
            HighwayMode.Operation => "의 운영 상태 분석",
            _ => " 계획 및 설계 분석",
        });
        const string subtitle = "2026 도로용량편람 제2장";
        const string densityUnit = "승용차/km/차로";
        var grade = result.Grade;
        var capacity = Quantity(result.Capacity, "대/시", ResultMeasure.Supply);
        var ratio = Quantity(result.VolumeCapacityRatio, "", ResultMeasure.LowerInclusive, 2);
        var density = Quantity(result.EstimatedDensity, densityUnit, ResultMeasure.LowerInclusive, 1);
        var peak = Quantity(result.PeakFlow, "대/시");
        List<IReadOnlyList<SheetCell>> grid = [[Styled(title, FieldSheetStyle.Title)], [Styled(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var cells = new List<IReadOnlyList<SheetCell>>();
        var section = 0;

        Heading("일반사항");
        Fields("대상구간", input.Name, "분석일시", (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm"));
        Fields("노선", string.Join(" · ", new[] { input.RouteName, input.RouteNumber }.Where(text => text.Length > 0)), "방향", input.Direction);

        Heading("도로 조건");
        Fields("설계속도", $"{input.DesignSpeed} km/시", "차로수(일방향)", $"{input.Lanes} 차로");
        var slopingTerrain = input.KhcsSlopingTerrain ?? input.GradePercent >= 2;
        var terrain = slopingTerrain
            ? $"경사지 {Value((double)input.GradePercent, "0.##")}% ({Value((double)input.GradeLengthM, "0.##")}m)"
            : input.GradePercent < 2 ? "평지 (2% 미만)" : "평지로 분류";
        Fields("차로폭", Limit(input.LaneWidth, 3.5m), "경사도", terrain);
        Fields("중앙분리대측 여유", Limit(input.MedianClearance, 1.5m), "길어깨측 여유", Limit(input.ShoulderClearance, 1.5m));
        Single("장애물 위치", input.Obstacle switch
        {
            HighwayObstacle.Both => "양쪽 — 양측 측방여유폭 적용 (표 2-1)",
            HighwayObstacle.Median => "한쪽 — 중앙분리대측 측방여유폭 적용   〈표 2-1〉 주 1)",
            _ => "한쪽 — 길어깨측 측방여유폭 적용   〈표 2-1〉 주 1)",
        });

        Heading("교통 조건");
        FieldNumber("첨두시간계수 PHF", Number((double)input.Phf, "0.00"), result.Design is null ? "첨두시간대 교통량" : "중방향 설계시간 교통량 DDHV",
            Quantity(result.Design?.Ddhv ?? (double)input.Volume, result.Design is null ? "대/시(일방향)" : "대/시"));
        if (result.Design is not null && input.DesignDemand == HighwayDesignDemand.Aadt)
            Fields("연평균 일교통량 AADT", Quantity((double)input.Aadt, "대/일"), "설계시간계수 K · 중방향계수 D",
                $"{Value((double)input.K)} · {Value((double)input.D)}");
        Line("▪ 차량 구성 비율(%)", FieldSheetStyle.Subheading);
        Line($"- 소형 중차량 {Percent(input.LightPercent)}    - 중형 중차량 {Percent(input.MiddlePercent)}    - 대형 중차량 {Percent(input.HeavyPercent)}", FieldSheetStyle.IndentedNote);
        Line(input.Weather == HighwayWeather.Clear && !input.Night
            ? "(가정) 포장 상태와 기후 조건은 양호한 상태로 가정"
            : $"기상 조건 {(input.Weather == HighwayWeather.Clear ? "맑음" : "기상 보정 적용")} · {(input.Night ? "야간" : "주간")}", FieldSheetStyle.Note);

        Heading("보정계수");
        Fields("차로폭 및 측방여유폭 보정계수 f_{W}", $"{Value(result.WidthFactor, "0.000")}   〈표 2-1〉",
            "중차량 보정계수 f_{HV}", $"{Value(result.HeavyVehicleFactor, "0.000")}   〈식 2-3〉");
        Line("▪ 승용차 환산계수   〈표 2-2~2-5〉", FieldSheetStyle.Subheading);
        Line($"- 소형 {Value(result.LightPce, "0.0#")}    - 중형 {Value(result.MiddlePce)}    - 대형 {Value(result.HeavyPce)}", FieldSheetStyle.IndentedNote);
        Line("※ 계산은 반올림 없이(full precision) 수행하고 표기만 편람 자리수에서 LOS 기준에 맞춰 올리거나 버립니다.", FieldSheetStyle.Note);
        if (input.OtherFactor != 1) Single("기타 보정계수 (직접 입력)", Value((double)input.OtherFactor, "0.0##"));
        if (input.Weather != HighwayWeather.Clear || input.Night)
            Fields("기상 보정 (표 2-20)", Value(result.WeatherFactor, "0.000"), "야간 보정 (표 2-20)", Value(result.NightFactor, "0.000"));

        if (input.Tunnel)
        {
            Heading(input.UsesWorkZone ? "터널연장 보정 · 표 2-6" : "터널구간 용량 산정   〈식 2-4〉");
            var lengthClass = input.TunnelLengthM switch
            {
                < 1000 => "1,000m 미만",
                < 2000 => "1,000m 이상 2,000m 미만",
                _ => "2,000m 이상",
            };
            FieldNumber("터널연장 구분", $"{lengthClass}   〈표 2-6〉", "터널연장 보정계수 f_{LT}",
                Number(result.TunnelFactor, "0.000"));
            if (input.UsesWorkZone)
            {
                Line("터널연장 보정계수 fLT를 공사구간 용량 산정에 적용합니다.");
                Line($"fLT = {Value(result.TunnelFactor, "0.000")} (표 2-6)");
            }
            else
            {
                var lanes = result.Design?.RequiredLanes ?? input.Lanes;
                var beforeTunnel = result.BaseCapacity * result.WidthFactor * result.HeavyVehicleFactor * lanes;
                var beforeTunnelDisplay = Measure(beforeTunnel, 0, ResultMeasure.Supply);
                var tunnelEnvironment = EnvironmentSymbols();
                Line($"c   = c_{{j}} × N × f_{{W}} × f_{{HV}} = {BaseProduct(lanes)} = {beforeTunnelDisplay} 대/시");
                Line(tunnelEnvironment.Length > 0
                    ? $"c_{{T}} = c × f_{{LT}}{tunnelEnvironment} = {beforeTunnelDisplay} × {Value(result.TunnelFactor, "0.000")}{EnvironmentValues()} = {capacity}"
                    : $"c_{{T}} = {beforeTunnelDisplay} × {Value(result.TunnelFactor, "0.000")} = {capacity}");
            }
        }
        if (input.UsesWorkZone)
        {
            Heading("공사구간 용량 산정   〈식 2-11〉");
            Fields("전체 차로수", $"{input.Lanes} 차로", "개방 차로수 N_{open}", $"{input.OpenLanes} 차로");
            Single("공사구간 연장", $"{Value((double)input.WorkLengthKm, "0.##")} km");
            var basicCapacity = HighwayAnalysis.BasicLaneCapacity(input.DesignSpeed);
            var adjustedBasic = basicCapacity * result.WidthFactor * result.HeavyVehicleFactor;
            var adjustedPerLane = result.BaseCapacity * result.WidthFactor * result.HeavyVehicleFactor;
            Line($"c = c_{{j}} × f_{{W}} × f_{{HV}} = {Value(basicCapacity, "0")} × {Value(result.WidthFactor)} × {Value(result.HeavyVehicleFactor)} = {Quantity(adjustedBasic, "대/시", ResultMeasure.Supply)}");
            var adjustedPerLaneDisplay = Measure(adjustedPerLane, 0, ResultMeasure.Supply);
            Line($"c_{{WZ0}} = {Value(result.BaseCapacity, "0")} × {Value(result.WidthFactor, "0.00")} × {Value(result.HeavyVehicleFactor, "0.00")} = {adjustedPerLaneDisplay} 대/시/차로");
            Line($"f_{{LC}} = {Value(result.ClosureFactor, "0.000")}     f_{{LW}} = {Value(result.WorkLengthFactor, "0.000")}");
            Line($"c_{{WZ}} = {adjustedPerLaneDisplay} × {input.OpenLanes} × {Value(result.ClosureFactor, "0.000")} × {Value(result.WorkLengthFactor, "0.000")}{(input.Tunnel ? $" × {Value(result.TunnelFactor, "0.000")}" : "")}{EnvironmentValues()} = {capacity}");
        }

        string summary;
        if (result.Design is { } design)
        {
            Heading("서비스 교통량 산정");
            Single("목표 서비스수준", input.TargetLevel.ToString());
            Fields("첨두설계시간 교통량 PDDHV", $"{peak}   〈식 2-6〉", "서비스 교통량 SF",
                $"{Quantity(design.ServiceFlowPerLane, "대/시/차로", ResultMeasure.Supply)}   〈식 2-8〉");
            Heading("차로수 결정");
            Fields("필요 차로수(계산값)", $"{Value(design.ExactLanes)} 차로/방향", "차로수 결정",
                $"편도 {Value(design.RequiredLanes, "0")} 차로 이상");
            summary = $"필요 차로수 편도 {Value(design.RequiredLanes, "0")} 차로   ·   서비스수준 (LOS) {input.TargetLevel}";
        }
        else
        {
            Heading("서비스수준 분석");
            if (result.Planning is { } plan)
            {
                var future = plan.Future;
                var horizon = $"{input.ForecastYears}년 후";
                Fields("첨두환산교통류율 V_{p} (현재)", $"{peak}   〈식 2-5〉", $"V_{{p}} ({horizon})", Quantity(future.PeakFlow, "대/시"));
                Fields("용량 c", $"{capacity}   〈표 2-7〉 · 〈식 2-1〉", "교통량 대 용량비 V_{p}/c",
                    $"{ratio} (현재) / {Quantity(future.VolumeCapacityRatio, "", ResultMeasure.LowerInclusive, 2)} ({horizon})");
                Fields("밀도", $"{Measure(result.EstimatedDensity, 1, ResultMeasure.LowerInclusive)} (현재) / " +
                    $"{Measure(future.EstimatedDensity, 1, ResultMeasure.LowerInclusive)} ({horizon}) {densityUnit}",
                    "서비스수준", $"{grade} (현재) / {future.Grade} ({horizon})");
                Heading("차로수 확장 시기 결정");
                Fields("연평균 교통량 증가율", Percent(input.AnnualGrowthPercent), "확장 기준 서비스수준", input.ExpansionLevel.ToString());
                var expansion = Quantity(plan.YearsToExpansion, "년", digits: 1);
                Single("확장 필요 시점", plan.YearsToExpansion.HasValue ? $"{expansion} 후" : expansion);
                Line("※ 확장 기준 LOS 의 서비스 교통량을 첨두환산교통류율이 초과하는 시점 기준", FieldSheetStyle.Note);
                var expansionPeriod = plan.YearsToExpansion.HasValue ? $"{expansion} 뒤" : expansion;
                summary = $"확장 필요 시점 {expansionPeriod}   ·   서비스수준 (LOS) {grade}";
            }
            else if (input.Tunnel || input.UsesWorkZone)
            {
                var (zone, capacitySymbol) = input.UsesWorkZone ? ("공사구간", "c_{WZ}") : ("터널구간", "c_{T}");
                Line($"V_{{p}} = {Value((double)input.Volume, "0")} / {Value((double)input.Phf)} = {peak}");
                Line($"V_{{p}}/{capacitySymbol} = {Value(result.PeakFlow, "0")} / {Measure(result.Capacity, 0, ResultMeasure.Supply)} = {ratio}");
                Single("밀도", DensityWithMethod());
                summary = $"{zone} 용량 {capacitySymbol} {capacity}   ·   서비스수준 (LOS) {grade}";
            }
            else
            {
                Fields("첨두환산교통류율 V_{p}", $"{peak}   〈식 2-5〉", "용량 c", $"{capacity}   〈표 2-7〉 · 〈식 2-1〉");
                FieldNumber("교통량 대 용량비 V_{p}/c",
                    Number(ResultNumber.Quantize(result.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive), "0.00"),
                    "밀도", DensityWithMethod());
                summary = $"밀도 {density}   ·   서비스수준 (LOS) {grade}";
            }
        }

        Heading("결과", numbered: false);
        var resultCaption = Styled(summary, FieldSheetStyle.Result, 4) with { Header = true };
        grid.Add([resultCaption]);
        blocks.Add(new SheetResult(resultCaption.Text));
        var normalOperation = input.Mode == HighwayMode.Operation && !input.Tunnel && !input.UsesWorkZone;
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true, ColumnWidths = [12.710625, 7.710625, 7.710625, 7.710625],
            KhcsExcelPrint = true, GroupNumbers = true, FitNotes = true,
            FieldPdfSideMargin = 48.52f,
            FieldPdfColumnFractions = [.22f, .315f, .14f, .325f],
            FieldPdfTableInsets = (6, 0),
            FieldPdfBodySize = 9,
            FieldPdfSectionGap = normalOperation ? 11 : null,
            CompactPdfTables = normalOperation && slopingTerrain,
            CompactPdfSections = normalOperation,
        };

        string DensityWithMethod() => result.EstimatedDensity.HasValue ? $"{density}  (〈표 2-7〉 보간)" : density;

        void Heading(string text, bool numbered = true)
        {
            Flush();
            grid.Add([]);
            var label = numbered ? $"{++section}. {text}" : text;
            grid.Add([Styled(label, FieldSheetStyle.Band, 4) with { Header = true }]);
            blocks.Add(new SheetHeading(label, 0));
        }
        void Fields(string firstLabel, string firstValue, string secondLabel, string secondValue) =>
            FieldNumber(firstLabel, firstValue, secondLabel, secondValue);
        void FieldNumber(string firstLabel, SheetCell firstValue, string secondLabel, SheetCell secondValue) =>
            AddFields(Styled(firstLabel, FieldSheetStyle.Label), Field(firstValue), Styled(secondLabel, FieldSheetStyle.Label), Field(secondValue));
        void Single(string label, string value) => AddFields(Styled(label, FieldSheetStyle.Label), Styled(value, FieldSheetStyle.Value, 3));
        void AddFields(params SheetCell[] row) { grid.Add(row); cells.Add(row); }
        void Flush()
        {
            if (cells.Count == 0) return;
            // The workbook has four compact columns. The printable pair fields share the available page width.
            var pairs = cells.SelectMany(row => row.Chunk(2)).Select(pair => (pair[0].Text, pair[1].DisplayText(grouped: true))).ToArray();
            blocks.Add(new SheetFields(pairs));
            cells.Clear();
        }
        void Line(string text, FieldSheetStyle style = FieldSheetStyle.Equation)
        {
            Flush();
            var cell = Styled(text, style);
            grid.Add([cell]);
            blocks.Add(new SheetNote(cell.Text));
        }

        string BaseProduct(double lanes) => $"{Value(result.BaseCapacity, "0")} × {Value(lanes, "0")} × {Value(result.WidthFactor, "0.00")} × {Value(result.HeavyVehicleFactor, "0.00")}";

        string EnvironmentSymbols() => (input.Weather == HighwayWeather.Clear ? "" : " × 기상 보정") + (input.Night ? " × 야간 보정" : "") +
            (input.OtherFactor == 1 ? "" : " × 기타 보정");

        string EnvironmentValues() => (input.Weather == HighwayWeather.Clear ? "" : $" × {Value(result.WeatherFactor, "0.000")}") +
            (input.Night ? $" × {Value(result.NightFactor, "0.000")}" : "") +
            (input.OtherFactor == 1 ? "" : $" × {Value((double)input.OtherFactor, "0.0##")}");
    }

    private static string Percent(decimal value) => $"{Value((double)value, "0.##")} %";
    private static string Limit(decimal value, decimal upper) =>
        $"{Value((double)value, "0.0#")} m{(value == upper ? " 이상" : "")}";
    private static string Quantity(double? value, string unit, ResultMeasure? measure = null, int digits = 0) =>
        !value.HasValue ? "—" : string.Join(" ", new[]
        {
            measure is { } rule ? Measure(value, digits, rule) : Value(value, digits == 0 ? "0" : "0." + new string('0', digits)),
            unit,
        }.Where(text => text.Length > 0));
    private static SheetCell Styled(string text, FieldSheetStyle style, int span = 1) => new(SheetFormula.WithScripts(text), ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Field(SheetCell cell) => cell.FieldStyle == FieldSheetStyle.Default ? cell with { FieldStyle = FieldSheetStyle.Value } : cell;
    private static SheetCell Number(double value, string format) =>
        new(value, Format: format) { FieldStyle = format == "0.00" ? FieldSheetStyle.FieldHundredths : FieldSheetStyle.Ratio };
}
