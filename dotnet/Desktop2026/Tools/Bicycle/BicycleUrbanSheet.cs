using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class BicycleUrbanSheet
{
    internal static AnalysisSheet Build(BicycleInput input, BicycleResult result, DateTime? analyzedAt = null, bool table = false)
    {
        var (higher, lower) = OtherFacilityReports.Measures(table);
        var form = new BicycleFieldForm(input, "도시가로상의 자전거도로 구간 서비스수준 분석", "도시가로상의 자전거도로", analyzedAt);
        var signals = result.Signals ?? [];
        var traversed = input.Segments.Select(segment => (segment.Length.GetValueOrDefault(),
            Speed: segment.Speed.GetValueOrDefault(), Time: segment.Speed > 0 ? 3600 * segment.Length / segment.Speed : null)).ToArray();
        var running = traversed.Sum(segment => segment.Time);
        var distance = traversed.Sum(segment => segment.Item1);
        var delay = signals.Sum(signal => signal.Delay);
        var speed = Measure(result.Speed, 1, higher);
        var delayText = table ? Measure(delay, 1, lower) : Value(delay, "0.0");

        form.Heading("분석 조건");
        form.Fields("자전거도로 폭", $"{Value(input.Width)} m", "자전거등의 교통량", $"{Value(input.Bikes + input.Pmd, "0")} 대/h");
        form.Fields("신호교차로 개수", $"{signals.Count} 개", "부분 구간 개수", $"{traversed.Length} 개");
        form.Table(["신호교차로", "신호 방식", "주기 C (초)", "녹색 (초)", "g/C", "횡단도 (m)"],
            signals.Select((signal, index) =>
            {
                var adjusted = signal.AdjustedInput ?? input.Signals[index];
                return (IReadOnlyList<SheetCell>)[new SheetCell(Intersection(index)) { FieldStyle = FieldSheetStyle.TableGroup }, adjusted.Pedestrian ? "보행신호" : "차량 직진신호",
                    Number(adjusted.Cycle, "0"), Number(adjusted.Green, adjusted.Green.HasValue && adjusted.Green.Value == Math.Truncate(adjusted.Green.Value) ? "0" : "0.##"),
                    Number(GreenRatio(signal, adjusted), "0.00"), adjusted.Pedestrian ? Number(adjusted.Crossing, "0.0") : "-"];
            }));
        form.Table([Span("부분 구간"), "길이 (km)", "평균 통행속도 (km/h)", Span("주행시간 (초)")],
            traversed.Select((segment, index) => (IReadOnlyList<SheetCell>)[Span($"L{index + 1}"),
                Number(segment.Item1, LengthFormat(segment.Item1)), Number(segment.Speed, SurveyFormat(segment.Speed)), Number(segment.Time, "0.0", 2)]));

        form.Heading("각 신호교차로 용량 산정");
        form.Table([Span("신호교차로"), "f_{w}", "g/C", Span("용량 c_{bike} (대/h)")], signals.Select((signal, index) =>
        {
            var adjusted = signal.AdjustedInput ?? input.Signals[index];
            return (IReadOnlyList<SheetCell>)[Span(Intersection(index)), Number(signal.SaturationFactor, "0.00"),
                Number(GreenRatio(signal, adjusted), "0.00"),
                new SheetCell(signal.Capacity, ColumnSpan: 2, Format: "0").AsResult(ResultMeasure.Supply)];
        }));
        if (signals.FirstOrDefault() is { } first)
        {
            var timing = first.AdjustedInput ?? input.Signals[0];
            form.Equation($"교차로 1 : c_{{bike}} = 3000 × f_{{w}} × g/C = 3000 × {Value(first.SaturationFactor, "0.00")}" +
                $" × {Value(GreenRatio(first, timing), "0.00")} = {Measure(first.Capacity, 0, ResultMeasure.Supply)} (대/h)");
        }
        else form.Equation("신호교차로가 없는 구간은 교차로 용량 산정이 해당되지 않습니다.", FieldSheetStyle.Note);

        form.Heading("각 신호교차로 제어지체(균일지체) 산정");
        var delays = signals.Select((signal, index) =>
            (IReadOnlyList<SheetCell>)[Span(Intersection(index)), new SheetCell(signal.Capacity, Format: "0").AsResult(ResultMeasure.Supply),
                signal.Capacity > 0 ? Number(signal.Demand / signal.Capacity, "0.000") : "—",
                new SheetCell(signal.Delay, ColumnSpan: 2, Format: "0.00").AsResult(lower)]);
        form.Table([Span("신호교차로"), "용량 (대/h)", "Q/c_{bike}", Span("제어지체 d (초)")],
            [.. delays, [Span("합계"), "", "", table ? new SheetCell(delay, ColumnSpan: 2, Format: "0.00").AsResult(lower) : Number(delay, "0.00", 2)]]);
        form.Equation("· d = 0.5 × C × (1 − g/C)^{2} ÷ (1 − [g/C × Min(Q/c_{bike,} 1)])", FieldSheetStyle.Note);

        form.Heading("평균 통행속도 산정");
        form.Equation("Ū = ΣL_{i} ÷ ( Σ(L_{i} / S_{i}) + Σ(d_{j} / 3600) )");
        form.Equation($"  = {Value(distance, "0.###")} ÷ ( {Value(running, "0.0")}/3600 + {delayText}/3600 ) = {speed} (km/h)");
        form.Fields("총 연장  ΣL", $"{Value(distance, "0.###")} km", "구간 주행시간 합", $"{Value(running, "0.0")} 초");
        form.Fields("교차로 지체 합", $"{delayText} 초", "총 통행시간", $"{Value(result.TravelTime, "0.0")} 초");

        form.Heading("서비스수준 판정");
        form.GradeNote(BicycleMode.Urban, result.Los);
        form.Heading("안내", numbered: false);
        form.Equation($"· 총 연장 {Value(distance, "0.000")} km, 교차로 {signals.Count}개소, 평균 통행속도 {speed} km/h", FieldSheetStyle.Note);
        return form.Finish($"평균 통행속도 {speed} km/h   ·   서비스수준 (LOS) {result.Los}",
            [12.710625, 15.710625, 13.710625, 22.710625, 7.710625, 12.710625]);

        static string LengthFormat(double value) => Math.Abs(value * 10 - Math.Round(value * 10)) <= 1e-9
            ? "0.0" : Math.Abs(value * 100 - Math.Round(value * 100)) <= 1e-9 ? "0.00" : "0.###";
        static string SurveyFormat(double value) => Math.Abs(value * 10 - Math.Round(value * 10)) <= 1e-9 ? "0.0" : "0.###";
        static double GreenRatio(BicycleSignalResult signal, BicycleSignal adjusted) => signal.EffectiveGreen / adjusted.Cycle.GetValueOrDefault();
        static string Intersection(int index) => $"교차로 {index + 1}";
        static SheetCell Span(string text) => new(text, ColumnSpan: 2);
        static SheetCell Number(double? value, string format, int columns = 1) => new(value, ColumnSpan: columns, Format: format);
    }
}
