using System.Text.RegularExpressions;
using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class ConnectorFieldSheet
{
    private static readonly Regex FormulaSymbols = new(@"\b(?:V(?:R12|12|FI|FO|F|R|d|u)|L(?:A|D|d|u)|S(?:FF|FR)|P(?:FM|FD)|D(?:DR|MR)|fHV)\b");

    internal static AnalysisSheet Build(ConnectorResult result, DateTime? analyzedAt = null)
    {
        var input = result.Input;
        var merge = input.Type == ConnectorType.Merge;
        var nearby = result.Adjacent;
        var type = merge ? "합류부" : "분류부";
        var speedType = result.Design is null ? "자유속도" : "설계속도";
        var lengthType = merge ? "가속차로 길이 LA" : "감속차로 길이 LD";
        var density = Measure(result.Density, 1, ResultMeasure.LowerInclusive);
        const string densityUnit = "승용차/km/차로";
        const string title = "연결로 접속부 분석표";
        const string subtitle = "2026 도로용량편람 제3장";
        List<IReadOnlyList<SheetCell>> grid = [[Styled(title, FieldSheetStyle.Title)], [Styled(subtitle, FieldSheetStyle.Subtitle)]];
        var blocks = new List<SheetBlock>();
        var fields = new List<IReadOnlyList<SheetCell>>();

        Heading("1. 일반사항");
        Fields("조사지점", input.Name, "조사일시", (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        Fields("노선명 · 접속부", string.IsNullOrWhiteSpace(input.Route) ? "-" : input.Route,
            "분석 구분", input.Mode switch
            {
                HighwayMode.Operation => "운영(LOS)",
                HighwayMode.Planning => "계획",
                _ => new SheetCell(SheetFormula.WithScripts("설계(L_{A} 결정)")),
            });

        Heading("2. 대상지 현황");
        Fields("고속도로 본선 / 형태", $"편도 {input.MainLanes}차로", "접속로 구간", type);
        Fields("연결로 차로수", $"{input.RampLanes}차로", "500m 이내 인접 연결로", nearby is null ? "없음" : "있음");
        if (nearby is not null)
            Fields(merge ? "인접 상류 연결로 Vu" : "인접 하류 연결로 Vd", $"{Value(nearby.Hourly, "0")} 대/시",
                $"인접 연결로까지 거리 {(merge ? "Lu" : "Ld")}", $"{Value((double)input.Distance, "0.##")} m");
        var length = $"{Value((double)input.Length, "0.##")} m";
        if (result.Design?.RecommendedLength is { } recommendation)
            length = $"입력(하한) {length}  →  채택 {Value(recommendation, "0")} m";
        Fields(lengthType, length, "지형", (input.KhcsSlopingTerrain ?? (input.Main.Grade?.Percent ?? input.Slope) >= 2) ? "경사지" : "평지");
        Fields("본선 자유속도 SFF", $"{Value((double)input.MainSpeed, "0.##")} km/시",
            $"연결로 {speedType} SFR", $"{Value((double)input.RampSpeed, "0.##")} km/시");
        Single("첨두시간계수 PHF", Number((double)input.Phf, "0.00", FieldSheetStyle.FieldHundredths));
        if (input.UsesAadt)
        {
            Fields("설계시간계수 K", Value((double)input.K), "중방향계수 D", Value((double)input.D));
            Fields("연평균 일교통량 (본선)", $"{Value((double)input.Main.Volume, "0")} 대/일",
                "연평균 일교통량 (연결로)", $"{Value((double)input.Ramp.Volume, "0")} 대/일");
        }

        Heading("3. 기본 조건에서 승용차 교통량으로 환산  〈식 3-1〉 · 〈식 3-2〉");
        List<IReadOnlyList<SheetCell>> flows =
        [
            [Header("교통량", 2), Header("V (대/시)", 2), Header("fHV", 2), Header("V (승용차/시)", 2)],
            Flow("본선 VF", result.Main), Flow("연결로 VR", result.Ramp),
        ];
        if (nearby is not null) flows.Add(Flow(merge ? "인접 연결로 Vu" : "인접 연결로 Vd", nearby));
        Table(flows);

        Heading($"4. 영향권 비율 · 영향권 교통량  〈표 {(merge ? "3-5" : "3-6")}〉");
        var ratioName = merge ? "PFM" : "PFD";
        var ratioBasis = input.RampLanes == 2 ? merge ? "표 3B-1" : "표 3B-2" :
            $"식 {(Math.Min(input.MainLanes, 4), merge, input.HasAdjacentRamp) switch
            {
                (2, true, _) => "3-3", (3, true, false) => "3-4", (3, true, true) => "3-5", (4, true, _) => "3-6",
                (2, false, _) => "3-7", (3, false, false) => "3-8", (3, false, true) => "3-9", _ => "3-10",
            }}";
        if (input.Side == ConnectorSide.Left) ratioBasis += " · 표 3B-5";
        var junctionType = nearby is null ? "독립" : "분류 후 합류";
        var ratioReference = ratioBasis.Contains(" · ", StringComparison.Ordinal) ? ratioBasis : $"〈{ratioBasis}〉";
        Line($"① 유형 : 편도 {input.MainLanes}차로 · {junctionType} → {ratioReference}", FieldSheetStyle.Subheading);
        var ratio = Value(result.InfluenceRatio, "0.000");
        var main = Value(result.EffectiveMainFlow, "0");
        var ramp = Value(result.Ramp.Peak, "0");
        var outer = Value(result.OuterLaneFlow, "0");
        var adjustedMain = input.MainLanes == 5
            ? $" · 유효 4차로 VF ≈ {Value(result.Main.Peak, "0")} − {Value(result.FifthLaneFlow, "0")} → {main} 승용차/시"
            : "";
        Line($"{ratioName} = {ratio}{adjustedMain}");
        var side = input.Side == ConnectorSide.Left ? "좌측" : "외측";
        Line($"② 본선 {side} 2개 차로 교통량  〈식 {(merge ? "3-11" : "3-12 · 3-17")}〉", FieldSheetStyle.Subheading);
        Line(merge
            ? $"V12 = VF × PFM = {main} × {ratio} = {outer} 승용차/시"
            : $"V12 = VR + (VF − VR) × PFD = {ramp} + ({main} − {ramp}) × {ratio} = {outer} 승용차/시");
        if (merge)
        {
            Line("③ 합류부 영향권 교통량  〈식 3-16〉", FieldSheetStyle.Subheading);
            Line($"VR12 = V12 + VR = {outer} + {ramp} = {Value(result.OuterLaneFlow + result.Ramp.Peak, "0")} 승용차/시");
        }

        Heading("5. 용량 초과 검증  〈표 3-1〉 · 〈표 3-2〉 · 〈식 3-19〉 ~ 〈식 3-24〉");
        Table([
            [Header("검증 항목", 3), Header("실제값", 2), Header("용량", 2), Header("LOS F ?")],
            .. result.Checks.Select(check => (IReadOnlyList<SheetCell>)[Styled(ReportCapacityName(check.Name), FieldSheetStyle.TableMergedLabel, 3),
                Count(check.Flow, 2), Count(check.Capacity, 2).AsResult(ResultMeasure.Supply),
                Styled(check.Pass ? "No" : "Yes", FieldSheetStyle.TableSelectedStatus)]),
        ]);
        Line(result.Checks.All(check => check.Pass) ? "→ 용량 초과 없음. 밀도 예측 단계로 진행" :
            "용량을 초과하여 서비스수준은 F입니다.", FieldSheetStyle.Subheading);

        var densityFormula = merge ? "식 3-25" : "식 3-26";
        Heading($"6. 서비스수준 판정  〈{densityFormula}〉 · 〈표 3-3〉");
        var densityExpression = merge ? "0.2048 + 0.003185 × VR + 0.005989 × V12 − 0.00101 × LA"
            : "0.5108 + 0.00589 × V12 − 0.0043 × LD";
        if (result.Density == 0)
            densityExpression = $"max(0, {densityExpression})";
        Line($"{(merge ? "DMR" : "DDR")} = {densityExpression}");
        if (result.Density.HasValue)
        {
            var effectiveLength = Value(result.EffectiveLength, "0.##");
            var substitution = densityExpression.Replace("VR", ramp, StringComparison.Ordinal)
                .Replace("V12", outer, StringComparison.Ordinal)
                .Replace(merge ? "LA" : "LD", effectiveLength, StringComparison.Ordinal);
            Line($"     = {substitution} = {density} {densityUnit}");
        }
        else Line("용량을 초과하여 영향권 밀도를 산정하지 않습니다.");
        Single("영향권 밀도", result.Density.HasValue ? $"{density} {densityUnit}" : "해당 없음");

        if (result.Design is { } design)
        {
            Heading("7. 가속차로 길이 결정  〈편람 3.5〉");
            Fields("목표 서비스수준", input.Target.ToString(), "탐색 하한(최소 설치 길이)", $"{Value((double)input.Length, "0.##")} m");
            Line("① 목표 LOS 를 만족하는 이론 최소 길이 (1m 단위 탐색)", FieldSheetStyle.Subheading);
            Line($"LA(min) = {Value(design.MinimumLength, "0")} m");
            Line("② 채택 길이 (편람 예제5 절차와 같이 50m 단위)", FieldSheetStyle.Subheading);
            Line(design.RecommendedLength is { } adopted
                ? $"LA = {Value(adopted, "0")} m  →  밀도 {density} {densityUnit}  →  LOS {result.Los}"
                : "탐색 범위에서 채택 길이를 찾지 못했습니다.");
        }

        Heading("결과");
        var summary = result.Design?.RecommendedLength is { } chosen ? $"적정 가속차로 길이 {Value(chosen, "0")} m"
            : result.Density.HasValue ? $"영향권 밀도 {density} {densityUnit}" : "접속부 용량 초과";
        summary += $"   ·   서비스수준 (LOS) {result.Los}";
        grid.Add([Styled(summary, FieldSheetStyle.Result, 8) with { Header = true }]);
        blocks.Add(new SheetResult(summary));
        return new(title, subtitle, blocks)
        {
            Worksheet = new SheetTable(grid, 0), FieldWorksheet = true,
            ColumnWidths = [12.710625, 7.710625, 7.710625, 7.710625, 7.710625, 7.710625, 7.710625, 9.710625],
            KhcsExcelPrint = true, CompactPdfTables = true, GroupNumbers = true, FitNotes = true,
        };

        void Heading(string text)
        {
            Flush();
            grid.Add([]);
            grid.Add([Styled(text, FieldSheetStyle.Band, 8) with { Header = true }]);
            blocks.Add(new SheetHeading(text, 1));
        }
        void Fields(string firstLabel, string firstValue, string secondLabel, SheetCell secondValue) =>
            AddFields(Styled(firstLabel, FieldSheetStyle.Label), Styled(firstValue, FieldSheetStyle.Value, 2),
                Styled(secondLabel, FieldSheetStyle.Label, 2), secondValue with { ColumnSpan = 3, FieldStyle = FieldSheetStyle.Value });
        void Single(string label, SheetCell value) => AddFields(Styled(label, FieldSheetStyle.Label), value with
        {
            ColumnSpan = 7, FieldStyle = value.FieldStyle == FieldSheetStyle.Default ? FieldSheetStyle.Value : value.FieldStyle,
        });
        void AddFields(params SheetCell[] row) { fields.Add(row); grid.Add(row); }
        void Flush()
        {
            if (fields.Count == 0) return;
            blocks.Add(new SheetTable(fields.ToArray(), 0));
            fields.Clear();
        }
        void Line(string text, FieldSheetStyle style = FieldSheetStyle.Equation)
        {
            Flush();
            var cell = Styled(text, style);
            grid.Add([cell]);
            blocks.Add(style == FieldSheetStyle.Subheading ? new SheetHeading(cell.Text, 2) : new SheetNote(cell.Text));
        }
        void Table(List<IReadOnlyList<SheetCell>> rows)
        {
            Flush();
            grid.AddRange(rows);
            blocks.Add(new SheetTable(rows, 1));
        }
    }

    private static string ReportCapacityName(string name) => name switch
    {
        "합류 직후 본선" => "합류부 하류 VFO",
        "합류 영향권" => "영향권 VR12",
        "분류 직전 본선" => "분류부 상류 VFI",
        "분류 직후 본선" => "분류부 하류 VFO",
        "분류 영향권" => "영향권 V12",
        "유입 연결로" or "유출 연결로" => "연결로 VR",
        _ => name,
    };

    private static IReadOnlyList<SheetCell> Flow(string label, ConnectorFlow flow) =>
        [Styled(label, FieldSheetStyle.TableMergedLabel, 2), Count(flow.Hourly, 2),
            Number(flow.HeavyVehicleFactor, "0.000", FieldSheetStyle.TableMergedThousandths, 2), Count(flow.Peak, 2, emphasized: true)];
    private static SheetCell Styled(string text, FieldSheetStyle style, int span = 1)
    {
        var value = style is FieldSheetStyle.Label or FieldSheetStyle.Equation or FieldSheetStyle.TableMergedLabel
            or FieldSheetStyle.TableMergedHeader
            ? SheetFormula.WithScripts(FormulaSymbols.Replace(text, match => $"{match.Value[0]}_{{{match.Value[1..]}}}"))
            : text;
        return new(value, ColumnSpan: span) { FieldStyle = style };
    }
    private static SheetCell Header(string text, int span = 1) =>
        Styled(text, span > 1 ? FieldSheetStyle.TableMergedHeader : FieldSheetStyle.TableHeader, span) with { Header = true };
    private static SheetCell Number(double? value, string format, FieldSheetStyle style, int span = 1) =>
        new(value, Format: format, ColumnSpan: span) { FieldStyle = style };
    private static SheetCell Count(double value, int span, bool emphasized = false)
    {
        var style = (emphasized, value >= 1000) switch
        {
            (true, true) => FieldSheetStyle.TableSelectedMergedGroupedInteger,
            (true, false) => FieldSheetStyle.TableSelectedMergedInteger,
            (false, true) => FieldSheetStyle.TableMergedGroupedInteger,
            _ => FieldSheetStyle.TableMergedInteger,
        };
        return Number(value, "0", style, span);
    }
}
