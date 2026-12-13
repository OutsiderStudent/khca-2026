namespace Khcm.Edition2026.GradeSeparation;

// 설계시간 수요와 관측 차로의 단위 변환은 입력 단계에서만 한다.
public static class Detail
{
    public static double DirectionalDemand(double daily, double k, double directionalShare) =>
        Check.Number(daily, nameof(daily), true) * Check.Number(k, nameof(k), false, 1) *
        Check.Number(directionalShare, nameof(directionalShare), false, 1);

    // 편람 식 8-18. 매우 작은 수요도 유효숫자를 잃지 않게 분모의 1차항을 묶는다.
    public static double PermissiveEquivalent(double opposing, int lanes, double? protectedEquivalent = null)
    {
        Check.Number(opposing, nameof(opposing), true);
        if (lanes < 1) throw new ArgumentOutOfRangeException(nameof(lanes));
        var headway = opposing * 2.5 / 3600;
        var gap = lanes == 1 ? 4.2 : 4.9;
        var denominator = headway < 1e-5 ? 1 - headway / 2 + headway * headway / 6 :
            (1 - Math.Exp(-headway)) / headway;
        var value = opposing == 0 ? 1.53 : 2200 * 2.5 / 3600 * denominator * Math.Exp(opposing * gap / 3600);
        return Math.Max(Check.Number(protectedEquivalent ?? 1, "보호좌회전"), Check.Number(value, "비보호좌회전"));
    }

    public static LaneCheck Observed(Turns traffic, Flow uturn, Correction factors, double cycle, double green,
        double loss, double extension, double phf, bool dedicatedRight = false)
    {
        if (cycle is < 10 or > 600 || phf < .25 || green >= cycle || factors.DirectProduct.HasValue ||
            factors.Right == null || traffic.Right.Vehicles > 0 &&
            (factors.Right != 1.2 || dedicatedRight && traffic.Right.Vehicles != traffic.Q + uturn.Vehicles))
            throw new ArgumentException("차로별 주기·PHF 또는 우회전 신호 운영을 확인하십시오.");
        var effective = Check.Number(Check.Number(green, nameof(green)) - Check.Number(loss, nameof(loss), true)
            + Check.Number(extension, nameof(extension), true), "유효녹색", false, Check.Number(cycle, nameof(cycle)));
        var q = Check.Number(traffic.Q + uturn.Vehicles, "차로별 교통량");
        var weighted = traffic.Left.CarsEquivalent * factors.Left + traffic.Through.CarsEquivalent +
            traffic.Right.CarsEquivalent * factors.Right.Value + 1.5 * uturn.CarsEquivalent;
        var saturation = Check.Number(2200 * factors.Road * (q / weighted), "차로별 포화교통류율");
        var capacity = Check.Number(saturation * effective / cycle, "용량");
        var demand = Check.Number(q / Check.Number(phf, nameof(phf), false, 1), "수요");
        return new(saturation, capacity, demand, Check.Number(demand / capacity, "포화도"));
    }
}
