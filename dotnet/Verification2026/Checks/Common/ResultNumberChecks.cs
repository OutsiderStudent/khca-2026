using System.Globalization;
using Khcm.Edition2026;
using static Khcm.Edition2026.ResultMeasure;

internal static partial class VerificationRunner
{
    private static void RunResultNumberChecks()
    {
        var comparisons = 0;
        void Verify(string metric, ResultMeasure direction, int digits, IReadOnlyList<double> limits, Func<double, string>? engine = null)
        {
            foreach (var limit in limits)
            foreach (var offset in new[] { 0, -.001, .001, -.01, .01, -.04, .04, -.06, .06, -1e-12, 1e-12 })
            {
                var value = limit + offset;
                var text = ResultNumber.FormatBand(value, digits, limits, direction, grouped: false);
                var parsed = double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var displayed);
                Check(parsed && ResultNumber.Band(value, limits, direction) == ResultNumber.Band(displayed, limits, direction) &&
                    (engine is null || engine(value) == engine(displayed)),
                    $"결과 표시 경계 {metric}: {value:R} → {text}");
                comparisons++;
            }
        }

        Verify("신호 · 제8장", LowerInclusive, 1, [15, 30, 50, 70, 100, 220], SignalAnalysis.Los);
        Verify("연결로-일반도로 결합부 · 제9장", LowerInclusive, 1, [22, 45, 75, 105, 150, 330, 510], DiamondAnalysis.Los);
        Verify("양방향정지 · 표 10-2", LowerInclusive, 1, UnsignalizedAnalysis.TwoWayStopDelayLimits);
        for (var band = 0; band < 3; band++)
            Verify("무제어 교통량 · 표 10-4", LowerInclusive, 1, UnsignalizedAnalysis.UncontrolledVolumeLimits(band));
        Verify("무제어 상충횟수 · 표 10-4", LowerInclusive, 1, UnsignalizedAnalysis.UncontrolledConflictLimits);
        Verify("회전교차로 · 제11장", LowerInclusive, 2, [10, 15, 25, 35, 50]);
        Verify("용량 초과 판정", LowerInclusive, 2, [1]);
        Verify("고속도로 기본·종합 · 표 2-7", LowerInclusive, 1, [6, 10, 14, 19, 28]);
        Verify("연결로 접속부 · 표 3-3", LowerInclusive, 2, [6, 12, 17, 22]);
        Verify("엇갈림 본선 · 표 4-5", LowerInclusive, 2, [6, 12, 17, 22, 27]);
        Verify("엇갈림 연결로 밀도 · 제4장", LowerInclusive, 2, [7.5, 12.5, 17.5, 25, 37.5]);
        Verify("엇갈림 연결로 교통량 · 제4장", LowerInclusive, 0, [1000, 1500, 2000, 2500, 3000]);
        Verify("다차로 설계속도 70 · 제6장", HigherInclusive, 1, [70, 68, 61, 54, 46]);
        Verify("다차로 설계속도 80 · 제6장", HigherInclusive, 1, [86, 84, 76, 68, 58]);
        Verify("2차로 서비스교통량 · 제7장", LowerInclusive, 0, [280.13, 515.33, 682.5678, 1081.79, 1633.44]);
        Verify("간선 가변 속도 · 표 12-4", HigherInclusive, 1, [31.2, 24.16, 20.33, 18.15, 15.1234]);
        Verify("보행 도로 · 표 13-1", LowerInclusive, 1, [15, 25, 35, 50, 75]);
        Verify("보행 계단 · 표 13-2", LowerInclusive, 1, [15, 21, 30, 40, 50]);
        Verify("대기공간 · 표 13-3", HigherInclusive, 1, PedestrianAnalysis.WaitingSpaceLimits);
        Verify("자전거 기본구간 · 제14장", HigherExclusive, 3, [.83, .77, .71, .67, .63]);
        Verify("자전거 신호교차로 · 제14장", LowerExclusive, 2, [8, 12, 25, 40, 55]);
        Verify("자전거 도시가로 · 표 14-25", HigherExclusive, 1, [12, 10, 8, 7, 6]);
        Verify("대중교통 좌석당 탑승 · 제15장", LowerInclusive, 1, TransitAnalysis.OccupancyLimits);
        Verify("대중교통 일반 점유공간 · 제15장", HigherExclusive, 1, TransitAnalysis.SpaceLimits(TransitBus.Standing));
        Verify("대중교통 순환 점유공간 · 제15장", HigherExclusive, 1, TransitAnalysis.SpaceLimits(TransitBus.Circular));
        Verify("대중교통 배차 · 표 15-5", LowerInclusive, 1, [3, 6, 10, 15, 25]);
        Verify("대중교통 지방 배차 · 표 15-5", LowerInclusive, 1, [10, 20, 40, 60, 100]);
        Verify("대중교통 일 운행시간 · 표 15-6", HigherExclusive, 1, [20, 18, 16, 14, 13]);

        Check(SignalAnalysis.Los(50.000000000001) == "C" &&
            ResultNumber.Quantize(50.000000000001, 1, LowerInclusive) == 50 &&
            ResultNumber.Quantize(28.799999999999997, 1, HigherInclusive) == 28.8, "부동소수점 오차 정리");
        Check(ResultNumber.PreserveBand(20.35, 1, [20.33], HigherInclusive) == (20.35, 2),
            "가변 기준의 자릿수 확장");
        Check(ResultNumber.Quantize(1234.999, 0, Supply) == 1234, "용량 과대 표시 방지");
        Console.WriteLine($"결과 표시 · LOS 경계 {comparisons}건 · 부동소수점 오차·가변 기준·용량 버림 통과");
    }
}
