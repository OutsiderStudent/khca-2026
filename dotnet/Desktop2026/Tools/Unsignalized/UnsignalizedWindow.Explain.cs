using Khcm.Edition2026;
using static Khcm.Desktop.CalculationDialog;
using static Khcm.Desktop.AnalysisResultDisplay;

namespace Khcm.Desktop;

internal sealed partial class UnsignalizedWindow
{
    private const string Chapter = "비신호교차로 · 2026 도로용량편람 제10장";

    private void AddExplainedResult(string title, string[] headers, string[][] rows, Func<int, string, Explanation> explain,
        int? wrapColumn = null)
    {
        var card = AnalysisResultTable.Card(title, headers, rows, wrapColumn, hideIdleSelection: true);
        var grid = card.Controls.OfType<PresentationGrid>().Single();
        CalculationDialog.Bind(grid, (row, column) => CalculationDialog.Show(this, explain(row, column)));
        resultOverview.Controls.Add(card);
        if (resultTableValues.TryGetValue(title, out var previous))
        {
            // The result page stays hidden while the other tables are being populated.
            // Start the highlight when the user can see the new rows.
            grid.VisibleChanged += HighlightWhenVisible;
            HighlightWhenVisible(grid, EventArgs.Empty);

            void HighlightWhenVisible(object? sender, EventArgs args)
            {
                if (!grid.Visible) return;
                grid.VisibleChanged -= HighlightWhenVisible;
                grid.TrackRebuiltRows(previous.Headers, previous.Rows, keyColumns: title == "교차로 요약" ? 0 : 2);
            }
        }
        resultTableValues[title] = (headers, rows);
    }

    private static Explanation IntersectionExplanation(UnsignalizedInput input, UnsignalizedResult analysis, string column)
    {
        var approaches = analysis.Movements.GroupBy(movement => movement.Source).ToArray();
        var steps = new List<Step>
        {
            new("교통량", "접근로별 관측 교통량의 합", Sum(approaches.Select(arm => arm.Sum(m => (double)m.Demand.Observed))), $"{analysis.Observed:N0} 대/시"),
            new("보정교통량", "제10장 2.1 · 소형 + 1.8 × 대형의 합", Sum(approaches.Select(arm => arm.Sum(m => m.Demand.Adjusted))), Quantity(analysis.Adjusted, "pcph")),
        };
        if (input.Control == ControlType.TwoWayStop)
        {
            var worst = analysis.LaneGroups.MaxBy(group => group.Delay);
            if (worst is not null)
            {
                steps.Add(new("지체가 가장 큰 차로", "배분된 차로별 평균운영지체 비교",
                    GroupLabel(worst), GroupLabel(worst), () => GroupExplanation(input, analysis, worst, "평균운영지체 d")));
                steps.Add(new("평균운영지체 d", "배분된 차로별 평균운영지체 중 최대값",
                    $"{GroupLabel(worst)} · max({string.Join(", ", analysis.LaneGroups.Select(group => UnsignalizedAnalysisSheet.DelayDisplay(group.Delay, group.Grade)))})",
                    DelayValue(analysis.WorstDelay, analysis.Grade), () => GroupExplanation(input, analysis, worst, "평균운영지체 d")));
                steps.Add(new("교통량 가중 운영지체", "Σ(차로 수요 × 지체) / Σ(차로 수요)",
                    $"({string.Join(" + ", analysis.LaneGroups.Select(group => $"{N(group.Demand)} × {Number(group.Delay)}"))}) / {N(analysis.LaneGroups.Sum(group => group.Demand))}",
                    Quantity(analysis.WeightedDelay, "초/대")));
            }
            steps.Add(DelayGrade(analysis.WorstDelay, analysis.Grade));
        }
        else if (analysis.VolumeBand is int band)
        {
            var northSouth = analysis.Movements.Where(m => UnsignalizedAnalysis.IsMajor(m.Source, MajorAxis.NorthSouth)).Sum(m => m.Demand.Adjusted);
            var eastWest = analysis.Movements.Where(m => UnsignalizedAnalysis.IsMajor(m.Source, MajorAxis.EastWest)).Sum(m => m.Demand.Adjusted);
            steps.Add(new("주도로 비율", "그림 10-11 · 교통량이 더 큰 축의 보정교통량 / 전체 보정교통량 × 100",
                $"max(남북 {N(northSouth)}, 동서 {N(eastWest)}) / {N(analysis.Adjusted)} × 100", Quantity(analysis.MajorShare * 100, "%")));
            steps.Add(new("상충횟수", "식 10-6 · 회귀계수 a × 교차로 총보정교통량 (a는 표 10-3)",
                $"{analysis.ConflictCoefficient:0.0000} × {N(analysis.Adjusted)}", ResultNumber.Format(analysis.Conflicts, 1, ResultMeasure.LowerInclusive) + " 회/시"));
            steps.Add(new("교통량 기준 서비스수준", $"표 10-4 · {Thresholds(UnsignalizedAnalysis.UncontrolledVolumeLimits(band))}",
                $"적용 구간 {UnsignalizedAnalysisSheet.VolumeBandLabel(band)} · 보정교통량 {N(analysis.Adjusted)} pcph", analysis.Grade ?? NotCalculated));
            steps.Add(new("상충횟수 기준 서비스수준 (참고)", $"표 10-4 · {Thresholds(UnsignalizedAnalysis.UncontrolledConflictLimits)}",
                ResultNumber.Format(analysis.Conflicts, 1, ResultMeasure.LowerInclusive) + " 회/시", analysis.ConflictGrade ?? NotCalculated));
        }
        else
        {
            steps.Add(new("교통량 기준 서비스수준", "표 10-4 · 주도로 비율별 교통량 기준",
                "관측 교통량을 입력하면 주도로 비율과 서비스수준을 산정합니다.", NotCalculated));
        }
        return Explain("교차로 요약", steps, column);
    }

    private static Explanation GroupExplanation(UnsignalizedInput input, UnsignalizedResult analysis, LaneGroup group, string column)
    {
        var movements = analysis.Movements.Where(m => m.Source == group.Source && group.Turns.Contains(m.Turn) && m.Demand.Observed > 0).ToArray();
        var steps = new List<Step>
        {
            new("수요", "배분된 차로 내 분석 대상 이동류의 보정교통량 합", Sum(movements.Select(m => m.Demand.Adjusted)), Quantity(group.Demand, "pcph")),
        };
        foreach (var movement in movements)
            steps.Add(new(MovementLabel(movement), "그림 10-8 · 이동류별 용량", $"보정교통량 {N(movement.Demand.Adjusted)} pcph",
                Quantity(movement.Capacity, "pcph"), () => MovementExplanation(input, analysis, movement, "이동용량")));
        steps.Add(new("cSH", "식 10-4 · cSH = ΣVᵢ / Σ(Vᵢ / cᵢ)",
            group.Capacity == 0 ? $"용량이 0인 이동류: {string.Join("·", movements.Where(m => m.Capacity == 0).Select(MovementLabel))}."
                : $"{N(group.Demand)} / ({string.Join(" + ", movements.Select(m => $"{N(m.Demand.Adjusted)} / {N(m.Capacity)}"))})",
            Quantity(group.Capacity, "pcph")));
        steps.Add(new("cR = cSH − V", "차로 용량 − 보정교통량", $"{N(group.Capacity)} − {N(group.Demand)}", Quantity(group.ReserveCapacity, "pcph")));
        steps.Add(DelayStep("평균운영지체 d", input, group.Capacity, group.Demand, group.Delay, group.Grade));
        steps.Add(DelayGrade(group.Delay, group.Grade));
        return Explain(GroupLabel(group), steps, column);
    }

    private static Explanation MovementExplanation(UnsignalizedInput input, UnsignalizedResult analysis, Movement movement, string column)
    {
        var demand = movement.Demand;
        var steps = new List<Step>
        {
            new("관측", "소형 + 대형", $"{demand.Light:N0} + {demand.Heavy:N0}", $"{demand.Observed:N0} 대/시"),
            new("보정", "제10장 2.1 · 소형 + 1.8 × 대형", $"{demand.Light:N0} + 1.8 × {demand.Heavy:N0}", Quantity(demand.Adjusted, "pcph")),
        };
        if (movement.PriorityType is not { } priority)
            return Explain(MovementLabel(movement), steps, column, input.Control == ControlType.Uncontrolled
                ? "무통제의 서비스수준은 교차로 전체 보정교통량과 주도로 보정교통량 비율로 판정합니다."
                : "이 이동류에는 임계간격을 이용한 이동용량·운영지체 산정을 적용하지 않습니다.");

        var flows = analysis.ConflictingFlows(movement.Source, movement.Turn);
        var factors = analysis.AppliedFactors(movement.Source, movement.Turn);
        steps.Add(new("우선순위 유형", "그림 10-5 · 주도로/부도로 및 이동방향별 상충 관계",
            $"{(UnsignalizedAnalysis.IsMajor(movement.Source, input.Major) ? "주도로" : "부도로")} {UnsignalizedAnalysis.TurnName(movement.Turn)}", priority.ToString()));
        steps.Add(new("상충", "그림 10-5 · 상충 이동류의 보정교통량에 반영 비율을 곱해 합산",
            flows.Count == 0 ? "적용되는 상충 이동류 없음" : string.Join(" + ", flows.Select(flow =>
                $"{IntersectionPlan.ApproachLabel(flow.Source)} {UnsignalizedAnalysis.TurnName(flow.Turn)} {N(flow.Adjusted)} × {flow.Weight:0.#}")),
            Quantity(movement.Conflict, "pcph")));
        var lanes = input.TwoLaneMajor ? "2×1" : "1×1";
        steps.Add(new("임계간격", "표 10-1 · 임계간격 t₍c₎", $"유형 {priority} · {lanes}", Quantity(movement.Critical, "초")));
        steps.Add(new("추종시간", "표 10-1 · 추종시간 t₍f₎", $"유형 {priority} · {lanes}", Quantity(movement.FollowUp, "초")));
        steps.Add(new("잠재용량", "식 10-1 · cₚ = Vc × exp(−Vc × tc / 3600) / (1 − exp(−Vc × tf / 3600))",
            movement.Conflict == 0 ? $"상충이 0인 경우 3600 / {N(movement.FollowUp)}"
                : $"Vc = {N(movement.Conflict)}, tc = {N(movement.Critical)}, tf = {N(movement.FollowUp)}",
            Quantity(movement.Potential, "pcph")));
        steps.Add(new("수요/잠재용량", "x = V / cₚ", $"{N(demand.Adjusted)} / {N(movement.Potential)}", N(movement.PotentialDemandRatio)));
        steps.Add(new("저항계수", "그림 10-9 · x 지점의 p를 선형 보간 (x ≥ 1이면 0)",
            $"x = {N(movement.PotentialDemandRatio)}", N(movement.Impedance)));
        var factorNames = UnsignalizedAnalysisSheet.ResistanceText(analysis, movement);
        steps.Add(new("적용 저항계수", "그림 10-8 · 상위 우선순위 이동류의 저항계수 곱", factorNames,
            N(factors.Aggregate(1d, (product, factor) => product * factor.Factor))));
        steps.Add(new("이동용량", "그림 10-8 · cₘ = cₚ × 적용 저항계수",
            $"{N(movement.Potential)} × {string.Join(" × ", factors.Select(factor => N(factor.Factor)).DefaultIfEmpty("1"))}", Quantity(movement.Capacity, "pcph")));
        steps.Add(DelayStep("이동류 지체", input, movement.Capacity, demand.Adjusted, movement.Delay, movement.Grade));
        steps.Add(DelayGrade(movement.Delay, movement.Grade));
        return Explain(MovementLabel(movement), steps, column);
    }

    private static Step DelayStep(string label, UnsignalizedInput input, double? capacity, double volume, double? delay, string? grade) =>
        new(label, "식 10-5 · d = 3600/c + 900T × [(V/c − 1) + √((V/c − 1)² + 8V/(T·c²))] + 5",
            delay is null ? "관측 교통량이 0으로 운영지체 산정 대상에서 제외합니다."
                : capacity == 0 ? "수요가 있지만 용량이 0이므로 유한한 지체를 산정할 수 없습니다."
                : $"V = {N(volume)} pcph, c = {N(capacity)} pcph, T = {N(input.Hours > 0 ? input.Hours : 1)}시간",
            DelayValue(delay, grade));

    private static Step DelayGrade(double? delay, string? grade) =>
        new("서비스수준", $"표 10-2 · {Thresholds(UnsignalizedAnalysis.TwoWayStopDelayLimits)} (초/대)",
            delay == double.PositiveInfinity ? "용량이 0이고 수요가 있는 차로 또는 이동류를 KHCA에서 F로 판정"
                : $"d = {DelayValue(delay, grade)}", grade ?? NotCalculated);

    private static Explanation Explain(string title, List<Step> steps, string column, string? note = null)
    {
        var label = column.Split(" (", 2)[0].Replace("전체 관측 교통량", "교통량", StringComparison.Ordinal);
        var highlight = steps.FindIndex(step => step.Quantity == label);
        if (highlight < 0 && label == "교통량") highlight = steps.FindIndex(step => step.Quantity == "관측");
        return new(title, Chapter, steps, highlight, note);
    }

    private static string GroupLabel(LaneGroup group) =>
        $"{IntersectionPlan.ApproachLabel(group.Source)} {string.Join("·", group.Turns.Select(UnsignalizedAnalysis.TurnName))}";
    private static string MovementLabel(Movement movement) =>
        $"{IntersectionPlan.ApproachLabel(movement.Source)} {UnsignalizedAnalysis.TurnName(movement.Turn)}";
    private static string N(double? value) => value is { } number && double.IsFinite(number) ? number.ToString("0.######") : Number(value);
    private static string Quantity(double? value, string unit) => value is { } number && double.IsFinite(number) ? $"{Number(value)} {unit}" : Number(value);
    private static string DelayValue(double? value, string? grade) => value is double delay && double.IsFinite(delay)
        ? $"{UnsignalizedAnalysisSheet.DelayDisplay(value, grade)} 초/대" : Number(value);
    private static string Sum(IEnumerable<double> items) => string.Join(" + ", items.Select(value => N(value)));
    private static string Thresholds(IReadOnlyList<double> limits) =>
        string.Join(", ", limits.Select((limit, index) => $"{(char)('A' + index)} ≤ {limit:N0}")) + $", F > {limits[^1]:N0}";
}
