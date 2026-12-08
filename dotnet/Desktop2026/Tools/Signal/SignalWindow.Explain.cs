using Khcm.Edition2026;
using static Khcm.Desktop.CalculationDialog;

namespace Khcm.Desktop;

// Calculation steps behind the numbers of the result tables (user request 2026-11-30, 32번): lane group
// capacity and delays (제8장 식 8-2~8-7, 표 8-3), approach and intersection averages. Values are those of the
// analysis; where a formula is shown with numbers put in, the result is computed again from them, and a special
// procedure (shared lanes, right turns, U-turns, initial queues…) is named instead when the plain formula does
// not give the analysed value.
internal sealed partial class SignalWindow
{
    private const string LosRule = "A ≤15, B ≤30, C ≤50, D ≤70, E ≤100, F ≤220, FF >220 (초/대)";
    private SignalInput? explainedInput;
    private SignalResult? explainedResult;

    private static string N(double value, string format = "0.0") => double.IsFinite(value) ? value.ToString(format) : "—";
    private static bool Same(double a, double b) => Math.Abs(a - b) <= Math.Max(.05, Math.Abs(b) * .002);

    private Explanation IntersectionExplanation(SignalResult result, string? clicked)
    {
        var steps = new List<Step>();
        var approaches = result.Approaches.Where(a => a.Delay.HasValue).ToArray();
        var weighted = approaches.Sum(a => a.Demand * a.Delay!.Value);
        var demand = approaches.Sum(a => a.Demand);
        steps.Add(new("교통량 V", "접근로 교통량의 합", string.Join(" + ", result.Approaches.Select(a => N(a.Volume, "N0"))), $"{N(result.Volume, "N0")} 대/시"));
        steps.Add(new("보정교통량 v", "접근로 승용차환산 교통류율의 합", string.Join(" + ", result.Approaches.Select(a => N(a.Demand, "N0"))), $"{N(demand, "N0")} pcph"));
        foreach (var approach in approaches)
            steps.Add(new($"{ApproachName(approach)} 평균접근지체", "접근로 결과", "", $"{ResultNumber.Format(approach.Delay!.Value, 1, ResultMeasure.LowerInclusive)} 초/대",
                () => ApproachExplanation(approach, null)));
        var average = demand > 0 ? weighted / demand : double.NaN;
        steps.Add(new("평균접근지체 d", "교통량 가중평균 Σ(vᵢ·dᵢ) / Σvᵢ (2.1.2)",
            $"{N(weighted, "0")} / {N(demand)}", $"{ResultNumber.Format(result.Delay ?? double.NaN, 1, ResultMeasure.LowerInclusive)} 초/대"));
        steps.Add(new("서비스수준", "표 8-3 · " + LosRule, $"d = {ResultNumber.Format(result.Delay ?? double.NaN, 1, ResultMeasure.LowerInclusive)}", result.Los ?? "—"));
        steps.Add(new("신호 주기 C", "현시별 녹색 + 황색 + 전적색의 합", string.Join(" + ", (explainedInput?.Stages ?? []).Select(s => N(s.Green + s.Yellow + s.AllRed))), $"{N(result.Cycle)} 초"));
        var note = result.Delay is double delay && Same(average, delay) ? null
            : "교차로 평균접근지체는 이동류 단위로 산정한 지체를 교차로 수준으로 집계한 값입니다(2.1.2). 접근로 값의 단순 가중평균과 차이가 있으면 이동류 집계를 따른 것입니다.";
        return new("교차로 평균접근지체와 서비스수준", "신호교차로 운영분석 · 2026 도로용량편람 제8장", steps, Highlight(steps, clicked), note);
    }

    private Explanation ApproachExplanation(SignalApproachResult approach, string? clicked)
    {
        var steps = new List<Step>();
        var groups = approach.Groups.Where(g => double.IsFinite(g.Delay)).ToArray();
        steps.Add(new("교통량", "차로군 교통량의 합", string.Join(" + ", approach.Groups.Select(g => N(g.Volume, "N0"))), $"{N(approach.Volume, "N0")} 대/시"));
        steps.Add(new("보정교통량 v", "차로군 승용차환산 교통류율의 합", string.Join(" + ", approach.Groups.Select(g => N(g.Demand, "N0"))), $"{N(approach.Demand, "N0")} pcph"));
        steps.Add(new("승용차환산 용량", "차로군 용량의 합 (식 8-2)", string.Join(" + ", approach.Groups.Select(g => ResultNumber.Format(g.Capacity, 1, ResultMeasure.Supply))), $"{ResultNumber.Format(approach.Capacity, 1, ResultMeasure.Supply)} pcph"));
        foreach (var group in groups)
            steps.Add(new($"{SignalAnalysis.TurnName(group.Turns)} 차로군 ({string.Join(",", group.Lanes)}차로)", "차로군 결과",
                $"v = {N(group.Demand)}", $"{ResultNumber.Format(group.Delay, 1, ResultMeasure.LowerInclusive)} 초/대", () => GroupExplanation(approach, group, null)));
        var weighted = groups.Sum(g => g.Demand * g.Delay);
        var demand = groups.Sum(g => g.Demand);
        steps.Add(new("평균접근지체", "교통량 가중평균 Σ(vᵢ·dᵢ) / Σvᵢ", $"{N(weighted, "0")} / {N(demand)}", $"{ResultNumber.Format(approach.Delay ?? double.NaN, 1, ResultMeasure.LowerInclusive)} 초/대"));
        steps.Add(new("서비스수준", "표 8-3 · " + LosRule, $"d = {ResultNumber.Format(approach.Delay ?? double.NaN, 1, ResultMeasure.LowerInclusive)}", approach.Los ?? "—"));
        var note = approach.Delay is double delay && demand > 0 && Same(weighted / demand, delay) ? null
            : "이 접근로는 이동류별 지체(공용차로·우회전·유턴 등)를 접근로 수준으로 집계했습니다. 차로군 값의 단순 가중평균과 다를 수 있습니다.";
        return new($"{ApproachName(approach)} 접근로", "평균접근지체는 차로의 이동류 단위로 산정해 접근로 수준으로 집계합니다(2.1.2).",
            steps, Highlight(steps, clicked), note);
    }

    private Explanation GroupExplanation(SignalApproachResult approach, SignalLaneGroup group, string? clicked)
    {
        var input = explainedInput;
        var cycle = explainedResult?.Cycle ?? input?.Cycle ?? double.NaN;
        var loss = input?.StartupLoss ?? 2.3;
        var extension = input?.Extension ?? 2;
        var period = input?.AnalysisPeriod ?? SignalAnalysis.DefaultAnalysisPeriod;
        var steps = new List<Step>();
        var special = new List<string>();
        steps.Add(new("교통량 V", "입력 교통량", "", $"{N(group.Volume, "N0")} 대/시"));
        steps.Add(new("보정교통량 v", "PHF·중차량 환산을 반영한 승용차환산 교통류율", "", $"{N(group.Demand, "N0")} pcph"));
        steps.Add(new("유효녹색 g", "식 8-3 · g = G − l + e (G: 진입신호시간)", $"{N(group.Green + loss - extension)} − {N(loss, "0.0#")} + {N(extension, "0.0#")}", $"{N(group.Green)} 초"));
        steps.Add(new("포화교통류율 s", "식 8-4 · 기본포화교통류율 × 보정계수", "2,200 × f(차로폭·경사·좌회전 곡선반경·방향)", $"{N(group.SaturationFlow)} 대/시"));
        var capacity = group.SaturationFlow * group.Green / cycle;
        var capacityShown = Same(capacity, group.Capacity);
        if (!capacityShown) special.Add("용량");
        steps.Add(new("용량 c", "식 8-2 · c = s · g / C",
            capacityShown ? $"{N(group.SaturationFlow)} × {N(group.Green)} / {N(cycle)}" : "공용차로·우회전 등 이동류별 용량의 합", $"{ResultNumber.Format(group.Capacity, 1, ResultMeasure.Supply)} pcph"));
        steps.Add(new("포화도 X", "X = v / c", $"{N(group.Demand)} / {ResultNumber.Format(group.Capacity, 1, ResultMeasure.Supply)}",
            double.IsPositiveInfinity(group.Saturation) ? "—" : ResultNumber.Format(group.Saturation, 3, ResultMeasure.LowerInclusive)));
        var ratio = group.Green / cycle;
        var x = Math.Min(1, group.Saturation);
        var uniform = .5 * cycle * Math.Pow(1 - ratio, 2) / (1 - x * ratio);
        var uniformShown = Same(uniform, group.UniformDelay);
        if (!uniformShown) special.Add("균일지체");
        steps.Add(new("균일지체 d₁", "식 8-5 · d₁ = 0.5·C·(1 − g/C)² / (1 − min(1, X)·g/C)",
            uniformShown ? $"0.5 × {N(cycle)} × (1 − {N(ratio, "0.000")})² / (1 − {N(x, "0.000")} × {N(ratio, "0.000")})" : "이동류별 진입시간 구간을 반영한 균일지체", $"{N(group.UniformDelay)} 초/대"));
        if (Math.Abs(group.ProgressionFactor - 1) > 1e-9)
            steps.Add(new("연동보정계수 PF", "식 8-9·8-10 · 녹색신호 도착률로 산정", "", N(group.ProgressionFactor, "0.000")));
        var difference = group.Saturation - 1;
        var variation = double.NaN;
        if (group.IncrementalDelay > 0 && double.IsFinite(group.Saturation) && group.Capacity > 0)
        {
            // Variation coefficient I of 식 8-7 as it was applied, from the incremental delay of 식 8-6.
            var root = group.IncrementalDelay / (900 * period) - difference;
            variation = (root * root - difference * difference) * group.Capacity * period / (4 * Math.Max(1, group.Lanes.Length) * Math.Max(1e-9, group.Saturation));
        }
        steps.Add(new("증분지체 d₂", "식 8-6 · d₂ = 900·T·[(X−1) + √((X−1)² + 4·I·X / (c·T))] · 식 8-7 I = 1 − 0.91·Xᵤ^2.68",
            $"T = {N(period, "0.00")} 시, X = {ResultNumber.Format(group.Saturation, 3, ResultMeasure.LowerInclusive)}, c = {ResultNumber.Format(group.Capacity, 1, ResultMeasure.Supply)}" + (double.IsFinite(variation) && variation is > 0 and <= 1 ? $", I = {N(variation, "0.000")}" : ""),
            $"{N(group.IncrementalDelay)} 초/대"));
        steps.Add(new("대기행렬지체 d₃", "초기대기행렬이 있을 때의 대기행렬지체 (표 8-7)", "", $"{N(group.QueueDelay)} 초/대"));
        var total = group.ProgressionFactor * group.UniformDelay + group.IncrementalDelay + group.QueueDelay;
        var totalShown = Same(total, group.Delay);
        if (!totalShown) special.Add("평균접근지체");
        steps.Add(new("평균접근지체 d", "d = PF·d₁ + d₂ + d₃",
            totalShown ? $"{N(group.ProgressionFactor, "0.000")} × {N(group.UniformDelay)} + {N(group.IncrementalDelay)} + {N(group.QueueDelay)}" : "이동류별 지체를 교통량으로 가중평균", $"{ResultNumber.Format(group.Delay, 1, ResultMeasure.LowerInclusive)} 초/대"));
        steps.Add(new("서비스수준", "표 8-3 · " + LosRule, $"d = {ResultNumber.Format(group.Delay, 1, ResultMeasure.LowerInclusive)}", group.Los ?? "—"));
        var note = special.Count == 0 ? null
            : $"{string.Join("·", special)}은(는) 이 차로군의 이동류별 산정(공용차로 배분, 우회전·유턴, 분리 녹색 등)을 따른 값입니다. 해당 절차는 결과 탭의 다른 표에 있습니다.";
        return new($"{ApproachName(approach)} {SignalAnalysis.TurnName(group.Turns)} 차로군 ({string.Join(",", group.Lanes)}차로)",
            $"주기 C = {N(cycle)}초 · 출발손실 l = {N(loss, "0.0#")}초 · 진입연장 e = {N(extension, "0.0#")}초 · 분석기간 T = {N(period, "0.00")}시간",
            steps, Highlight(steps, clicked), note);
    }

    // The step of the column that was clicked ("평균접근지체 (초/대)" → the 평균접근지체 step...).
    private static int Highlight(List<Step> steps, string? clicked)
    {
        if (clicked is null) return -1;
        var name = clicked.Split(" (")[0].Replace(" ", "");
        string Key(string quantity) => quantity.Split(' ')[0].Replace(" ", "");
        var keys = new Dictionary<string, string>
        {
            ["교통량"] = "교통량", ["평균접근지체"] = "평균접근지체", ["서비스수준"] = "서비스수준", ["용량"] = "용량",
            ["승용차환산용량"] = "승용차환산", ["포화도"] = "포화도", ["균일지체"] = "균일지체", ["증분지체"] = "증분지체",
            ["대기행렬지체"] = "대기행렬지체", ["신호주기"] = "신호", ["보정교통량"] = "보정교통량",
        };
        var key = keys.GetValueOrDefault(name, name);
        for (var i = steps.Count - 1; i >= 0; i--)
            if (Key(steps[i].Quantity).StartsWith(key, StringComparison.Ordinal)) return i;
        return -1;
    }
}
