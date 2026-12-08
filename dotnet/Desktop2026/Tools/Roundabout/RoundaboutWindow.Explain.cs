using Khcm.Edition2026;
using System.Globalization;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private static string Show(double? value, string format = "N1") => value?.ToString(format) ?? "";
    private static string Delay(double value) => ResultNumber.Format(value, 2, ResultMeasure.LowerInclusive);

    internal static CalculationDialog.Explanation Explain(RoundaboutInput input, RoundaboutResult result,
        int? index, RoundaboutLaneResult? lane, string metric)
    {
        var steps = new List<CalculationDialog.Step>();
        if (index is not { } arm)
        {
            var weights = result.Approaches.Select(Weight).ToArray();
            steps.Add(new("교차로 교통량", "제11장 3.4.1", "분석에 적용한 진입로·우회로 관측량 합계", $"{Show(result.Volume)} 대/시"));
            steps.Add(new("평균제어지체", "식 11-45·11-50",
                $"{string.Join(" + ", result.Approaches.Select((a, i) => $"{Show(weights[i])} × {Delay(a.Delay)}"))} / {Show(weights.Sum())}",
                $"{Delay(result.Delay)} 초/대"));
            steps.Add(new("상충교통류율 반복", "제11장 3.4.6.4",
                $"{RoundaboutAnalysisSheet.IterationPassNotice(result)} · 최대 진입량 잔차 {result.EntryResidual.ToString("N4", CultureInfo.InvariantCulture)} 승용차/시 " +
                $"(허용 {RoundaboutAnalysis.EntryResidualTolerance.ToString("0.###", CultureInfo.InvariantCulture)})",
                result.Converged ? "수렴" : "미수렴"));
            steps.Add(new("서비스수준", "표 11-4", $"교차로 평균제어지체 {Delay(result.Delay)} 초/대", RoundaboutAnalysis.LosText(result)));
        }
        else
        {
            var road = input.Approaches[arm];
            var approach = result.Approaches[arm];
            var bypass = lane is not null && ReferenceEquals(lane, approach.Bypass);
            var before = bypass ? approach.InitialBypassConflict : approach.InitialConflict;
            var applied = bypass ? approach.BypassCapacityConflict : approach.CapacityConflict;
            var pedestrian = bypass ? approach.BypassPedestrianFactor : approach.PedestrianFactor;
            steps.Add(new("제한 전 상충교통류율", "식 11-18·11-19", "회전부 또는 우회로 합류 지점에 상충하는 교통류율의 합", $"{Show(before)} 승용차/시"));
            steps.Add(new("용량에 적용한 상충량", "3.4.6.4절", "과포화 차로의 진입량을 진입용량으로 제한한 뒤 상충량을 다시 합산", $"{Show(applied)} 승용차/시"));
            steps.Add(new("보행상충계수", "표 11-9", $"진입 {road.EntryLanes}차로 · 보행 {Show(road.Pedestrians)}인/시 · 상충 {Show(applied)}승용차/시", Show(pedestrian, "N3")));
            if (lane is not null)
            {
                steps.Add(new("진입 또는 우회 수요", "식 11-9~17", $"{Show(lane.Vehicles)} 대/시 · PHF {Show(input.PeakHourFactor, "0.00")} · EHV {Show(input.HeavyEquivalent)}", $"{Show(lane.Demand)} 승용차/시"));
                steps.Add(new("진입 또는 우회 용량", lane.CapacityEquation.Length > 0 ? $"식 {lane.CapacityEquation}" : "3.4.6절",
                    $"{Show(lane.CapacityCoefficientA, "0")} × exp({Show(lane.CapacityCoefficientB, "0.0000")} × {Show(applied)}) × {Show(pedestrian, "0.000")}",
                    $"{ResultNumber.Format(lane.Capacity, 1, ResultMeasure.Supply)} 승용차/시"));
                steps.Add(new("용량 (대/시)", "식 11-38~11-40", $"환산계수 적용 후 {ResultNumber.Format(lane.Capacity, 1, ResultMeasure.Supply)} → {ResultNumber.Format(lane.CapacityVehicles, 1, ResultMeasure.Supply)}", $"{ResultNumber.Format(lane.CapacityVehicles, 1, ResultMeasure.Supply)} 대/시"));
                steps.Add(new("포화도", "식 11-34·11-35", $"{Show(lane.Vehicles)} / {ResultNumber.Format(lane.CapacityVehicles, 1, ResultMeasure.Supply)}", ResultNumber.Format(lane.Saturation, 3, ResultMeasure.LowerInclusive)));
                steps.Add(new("평균제어지체", "식 11-41~11-48", $"용량 {ResultNumber.Format(lane.CapacityVehicles, 1, ResultMeasure.Supply)} 대/시 · v/c {ResultNumber.Format(lane.Saturation, 3, ResultMeasure.LowerInclusive)} · T {Show(input.Period, "0.00")} 시간", $"{Delay(lane.Delay)} 초/대"));
                steps.Add(new("서비스수준", "표 11-4", $"지체 {Delay(lane.Delay)} 초/대 · v/c {ResultNumber.Format(lane.Saturation, 3, ResultMeasure.LowerInclusive)}", lane.Los));
            }
            else
            {
                steps.Add(new("접근로 교통량", "제11장 3.4.1", "진입차로와 우회로 교통량 합계", $"{Show(Weight(approach))} 대/시"));
                steps.Add(new("최대 포화도", "식 11-34·11-35", "접근로의 진입차로·우회로 포화도 중 최대값", ResultNumber.Format(approach.Saturation, 3, ResultMeasure.LowerInclusive)));
                steps.Add(new("평균제어지체", "식 11-44·11-49", $"진입과 우회에 {Show(Weight(approach))} 대/시의 수요를 가중 적용", $"{Delay(approach.Delay)} 초/대"));
                steps.Add(new("서비스수준", "표 11-4", $"지체 {Delay(approach.Delay)} 초/대 · 최대 v/c {ResultNumber.Format(approach.Saturation, 3, ResultMeasure.LowerInclusive)}", approach.Los));
            }
        }
        if (input.Approaches.Any(road => road.Operation != RoundaboutApproachOperation.Both))
            steps.Add(new("진입·진출 전용 적용 범위", "KHCS 파일 교환", RoundaboutAnalysisSheet.KhcsOperationNotice, "허용 이동 적용"));
        var highlight = steps.FindIndex(step => step.Quantity == metric);
        if (highlight < 0) highlight = steps.FindIndex(step => metric.StartsWith(step.Quantity) || step.Quantity.StartsWith(metric.Split(" (")[0]));
        var subtitle = index is { } i ? $"{RoundaboutPlan.DirectionLabel(input.Approaches[i].Bearing ?? RoundaboutPlan.DefaultBearings(input.Approaches.Count)[i])} · {lane?.Lane ?? "접근로"}" : input.Name;
        return new("회전교차로 계산 과정", subtitle, steps, highlight);
    }

    private static double Weight(RoundaboutApproachResult approach) =>
        approach.Lanes.Sum(lane => lane.Vehicles) + (approach.Bypass?.Vehicles ?? 0);
}
