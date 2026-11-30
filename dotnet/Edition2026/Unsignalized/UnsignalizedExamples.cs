namespace Khcm.Edition2026;

public static class UnsignalizedExamples
{
    private static ApproachInput Row(int l, int t, int r, int hl = 0, int ht = 0, int hr = 0, LanePlan lane = LanePlan.Shared) =>
        new(lane, new(l, hl), new(t, ht), new(r, hr));

    public static UnsignalizedInput Load(int number)
    {
        var empty = UnsignalizedInput.Empty();
        const LanePlan exclusive = LanePlan.AllExclusive;
        return number switch
        {
            // 2026 편람 제10장 595, 598, 605쪽. 접근로 순서는 공식 파일과 동일하게 북, 동, 남, 서다.
            1 => empty with { Name = "편람 예제 1 · 3지 양방향정지", Missing = Approach.North,
                Approaches = [ApproachInput.Empty, Row(132, 300, 0, 18, lane: exclusive),
                    Row(36, 0, 105, 4, 0, 15), Row(0, 250, 40, lane: exclusive)] },
            2 => empty with { Name = "편람 예제 2 · 4지 양방향정지", TwoLaneMajor = true,
                Approaches = [Row(10, 97, 25, 1, 13, 3), Row(58, 300, 100, 8, lane: exclusive),
                    Row(40, 116, 49, 4, 16, 6, LanePlan.LeftExclusive), Row(30, 250, 50, 3, lane: exclusive)] },
            3 => empty with { Name = "편람 예제 3 · 4지 무통제", Control = ControlType.Uncontrolled,
                Approaches = [Row(21, 91, 27, 2, 5, 3), Row(32, 86, 41, 3, 6), Row(46, 114, 41, 3, 8, 2), Row(43, 92, 50, 3, 16)] },
            _ => throw new ArgumentOutOfRangeException(nameof(number)),
        };
    }

    public static string? Comparison(UnsignalizedInput input)
    {
        for (var number = 1; number <= 3; number++)
        {
            var example = Load(number);
            if (input with { Name = example.Name, Approaches = example.Approaches } != example ||
                !input.Approaches.SequenceEqual(example.Approaches)) continue;
            return number switch
            {
                1 => "편람 597쪽 풀이 · 최대 운영지체 10.1초/대(반올림), B. 자체판은 그림 10-9로 저항계수를 산정합니다.",
                2 => "편람 604쪽 풀이 · 직진·우회전 등 공용차로군 B. 자체판은 그림 10-5 주석과 그림 10-9를 적용하고 남측 좌회전 전용차로군까지 포함해 판정합니다.",
                _ => "편람 605~606쪽 · 이동류별 보정교통량을 올린 표의 합계 780pcph, C. 공식 1.0 원정밀도 합계 775.8pcph, C.",
            };
        }
        return null;
    }
}
