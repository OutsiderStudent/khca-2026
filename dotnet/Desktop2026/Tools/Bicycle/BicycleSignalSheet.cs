using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class BicycleSignalSheet
{
    internal static AnalysisSheet Build(BicycleInput input, BicycleSignalResult result, DateTime? analyzedAt = null, bool table = false)
    {
        var (_, lower) = OtherFacilityReports.Measures(table);
        var signal = result.AdjustedInput ?? input.Signals[0];
        var (width, bikes, pmd) = BicycleAnalysis.SignalInputs(input, signal);
        var form = new BicycleFieldForm(input, "자전거도로 신호교차로 운영 분석", "신호교차로", analyzedAt);
        var cycle = signal.Cycle.GetValueOrDefault();
        var greenRatio = result.EffectiveGreen / cycle;
        double? ratio = result.Capacity > 0 ? result.Demand / result.Capacity : null;
        var capacity = Measure(result.Capacity, 0, ResultMeasure.Supply);
        var delay = Measure(result.Delay, 1, lower);
        var widthFactor = new SheetCell(result.SaturationFactor, Format: "0.000");
        var widthFactorText = Value(result.SaturationFactor, "0.00");
        var summary = $"제어지체 {delay} 초/대   ·   서비스수준 (LOS) {result.Los}";
        form.Heading("분석 조건");
        form.Fields("자전거도로 폭", $"{Value(width)} m", "신호 방식",
            signal.Pedestrian ? "횡단보도 횡단신호에 따라 통행" : "차량 직진신호에 따라 통행");
        form.Fields(signal.Pedestrian ? "횡단보도 보행자 횡단신호 녹색시간  ĝ" : "차량 직진신호 유효 녹색시간  g",
            $"{Value(signal.Green, "0.##")} 초", "주기  C", $"{Value(cycle, "0.##")} 초");
        if (signal.Pedestrian) form.Single("자전거횡단도의 길이", $"{Value(signal.Crossing, "0.0")} m");
        form.Fields("일반 자전거 교통량", $"{Value(bikes, "0")} 대/h",
            "전동PMD 교통량", $"{Value(pmd, "0")} 대/h");
        form.Single("자전거등의 교통량", $"{Value(result.Demand, "0")} 대/h");

        if (result.CrossingTiming is { } crossingTiming)
        {
            form.Heading("유효녹색시간 계산");
            var crossingSpeed = $"{Value(crossingTiming.WeightedSpeed)} (m/s)";
            var (bicycleSpeed, pmdSpeed) = BicycleAnalysis.SignalFreeSpeeds;
            form.Equation("u = (V1/3.6 × q1 + V2/3.6 × q2) ÷ (q1 + q2)");
            form.Equation(result.Demand > 0
                ? $"  = ({Value(bicycleSpeed, "0.##")}/3.6 × {Value(bikes, "0.##")} + {Value(pmdSpeed, "0.##")}/3.6 × {Value(pmd, "0.##")})" +
                    $" ÷ ({Value(bikes, "0.##")} + {Value(pmd, "0.##")}) = {crossingSpeed}"
                : $"교통량이 0일 때 일반 자전거 자유속도 적용 → {crossingSpeed}");
            var effective = Value(result.EffectiveGreen, "0.0");
            var substitution = $"{Value(signal.Green, "0.##")} − {Value(crossingTiming.StartupLoss, "0.0")} − " +
                $"{Value(signal.Crossing, "0.0")}/{Value(crossingTiming.WeightedSpeed)}";
            form.Equation(result.EffectiveGreen > 0
                ? $"g = ĝ − t_{{s}} − d/u = {substitution} = {effective} (초)"
                : $"g = max(0, ĝ − ts − d/u) = max(0, {substitution}) = {effective} (초)");
            form.Equation($"· t_{{s}} = {Value(crossingTiming.StartupLoss, "0.0")} 초 (출발 지연시간)", FieldSheetStyle.Note);
        }

        form.Heading("신호교차로 용량 산정");
        form.Equation($"c_{{bike}} = 3000 × f_{{w}} × g/C = 3000 × {Value(result.SaturationFactor, "0.00")} × " +
            $"{Value(result.EffectiveGreen, "0.0")}/{Value(cycle, "0.##")} = {capacity} (대/h)");
        form.Fields("폭 보정계수  f_{w}", widthFactor, "용량  c_{bike}", $"{capacity} 대/h");

        form.Heading("제어지체(균일지체) 산정");
        form.Equation("d = 0.5 × C × (1 − g/C)^{2} ÷ (1 − [g/C × Min(Q/c_{bike,} 1)])");
        var cycleText = Value(cycle, "0.##");
        var greenOverCycle = $"{Value(result.EffectiveGreen, "0.##")}/{cycleText}";
        form.Equation(ratio switch
        {
            null => $"용량 0 · 포화도 해당 없음 · d = C ÷ 2 = {cycleText} ÷ 2 초/대",
            _ when greenRatio >= 1 => "전 주기 유효녹색 · d = 0 초/대",
            { } saturation => $"  = 0.5 × {cycleText} × (1 − {greenOverCycle})^{{2}} ÷ (1 − [{greenOverCycle} × Min(" +
                (result.Capacity >= 1 ? $"{Value(result.Demand, "0.##")}/{capacity}" : Value(saturation, "0.000")) + ", 1)])",
        });
        form.Equation($"  = {delay} (초)");
        form.Fields("g/C", new SheetCell(greenRatio, Format: "0.000"), "포화도  Q/c_{bike}",
            ratio is double q ? new SheetCell(Math.Round(q, 3, MidpointRounding.AwayFromZero), Format: "0.000") : "—");

        form.Heading("서비스수준 판정");
        form.GradeNote(BicycleMode.Signal, result.Los);
        form.Heading("안내", numbered: false);
        var capacityInEquation = ResultNumber.Format(result.Capacity, 0, ResultMeasure.Supply, grouped: false);
        form.Equation($"· 유효녹색 g={Value(result.EffectiveGreen, "0.0")}초, fw={widthFactorText}" +
            $", 용량={capacityInEquation}대/h, 제어지체={delay}초", FieldSheetStyle.Note);
        return form.Finish(summary, [12.710625, .. Enumerable.Repeat(7.710625, 5)]);
    }

    internal static string GreenSubstitution(BicycleSignal signal, BicycleCrossingTiming timing) =>
        $"max(0, {Value(signal.Green, "0.0")} − {Value(timing.StartupLoss, "0.0")} − {Value(timing.CrossingTime)})";
}
