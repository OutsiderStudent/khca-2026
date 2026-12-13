using System.Collections.Immutable;

namespace Khcm.Edition2026.GradeSeparation;

public enum Bearing { SB, SWB, WB, NWB, NB, NEB, EB, SEB }
public enum Decision { Chart, SignalPlan, Deferred }
public enum RightMode { Green, Red, Mixed }

internal static class Check
{
    internal static double Number(double x, string name, bool zero = false, double max = double.MaxValue)
    {
        if (!double.IsFinite(x) || x > max || (zero ? x < 0 : x <= 0))
            throw new ArgumentOutOfRangeException(name);
        return x;
    }

    internal static string Source(string value) =>
        !string.IsNullOrWhiteSpace(value) ? value : throw new ArgumentException("출처가 필요합니다.");

    internal static Bearing Direction(Bearing code) =>
        Enum.IsDefined(code) ? code : throw new ArgumentOutOfRangeException(nameof(code));
}

// 실제 설계시간 대/시. 중차량은 전체에 포함한다.
public sealed class Flow(double vehicles, double heavy = 0)
{
    public double Vehicles { get; } = Check.Number(vehicles, nameof(vehicles), true);
    public double Heavy { get; } = Check.Number(heavy, nameof(heavy), true, vehicles);
    internal double CarsEquivalent => new SignalVolume(Vehicles - Heavy, Heavy).Equivalent(1);
}

public sealed class Turns(Flow left, Flow through, Flow right)
{
    public Flow Left { get; } = left ?? throw new ArgumentNullException(nameof(left));
    public Flow Through { get; } = through ?? throw new ArgumentNullException(nameof(through));
    public Flow Right { get; } = right ?? throw new ArgumentNullException(nameof(right));
    public double Q { get; } = Check.Number(left.Vehicles + through.Vehicles + right.Vehicles, "q", true);
    public double Heavy => Left.Heavy + Through.Heavy + Right.Heavy;
}

public sealed class Correction
{
    public string Source { get; }
    public double? DirectProduct { get; }
    public double Road { get; }
    public double Left { get; }
    public double? Right { get; }

    private Correction(string source, double? direct, double road, double left, double? right)
    {
        Source = Check.Source(source);
        DirectProduct = direct;
        Road = road;
        Left = left;
        Right = right;
    }

    internal static Correction Restore(string source, double? direct, double road, double left, double? right)
    {
        if (direct.HasValue)
        {
            if (road != 1 || left != 1 || right != 1) throw new ArgumentException("보정 경로 중복");
            return Direct(direct.Value, 1, source);
        }
        return new(source, null, Check.Number(road, nameof(road), false, 1), Check.Number(left, nameof(left)),
            right is double r ? Check.Number(r, nameof(right)) : null);
    }

    public static Correction Direct(double turn, double heavy, string source) =>
        new(source, Check.Number(Check.Number(turn, nameof(turn)) * Check.Number(heavy, nameof(heavy)), "보정곱"), 1, 1, 1);

    // 편람 332쪽 표 8-4, 353~355쪽 표 8-12~14
    public static double ProtectedLeft(double radius, double angle = 90)
    {
        Check.Number(radius, nameof(radius));
        Check.Number(angle, nameof(angle), false, 180);
        return angle >= 120 ? 1 : radius switch { <= 13 => 1.11, <= 16 => 1.08, <= 19 => 1.05, _ => 1 };
    }

    public static Correction Automatic(string source, double width = 3, double grade = 0,
        double leftEquivalent = 1.08, RightMode right = RightMode.Green, double? redShare = null)
    {
        if (!double.IsFinite(grade) || !Enum.IsDefined(right)) throw new ArgumentException("경사 또는 우회전 방식 오류");
        Check.Number(width, nameof(width));
        if (redShare is double fraction) Check.Number(fraction, nameof(redShare), true, 1);
        double? er = right switch
        {
            RightMode.Mixed => 1.2 + .8 * redShare,
            RightMode.Red => 2,
            _ => 1.2
        };
        var fw = Check.Number(SignalAnalysis.SaturationWidthFactor(width), "차로폭 보정");
        var fg = Check.Number(SignalAnalysis.SaturationGradeFactor(grade), "경사 보정");
        return new(source, null, fw * fg, Check.Number(leftEquivalent, nameof(leftEquivalent)), er);
    }

    internal double Factor(Turns v, bool byLane)
    {
        if (DirectProduct is double full) return full;
        if (v.Q == 0) return Road;
        // 집계는 전체 중차량률, 차로별은 식 8-54의 이동류별 승용차환산량을 적용한다.
        double Weighted(Flow f) => byLane ? f.CarsEquivalent : f.Vehicles;
        double demand = Weighted(v.Left) * Left + Weighted(v.Through) + Weighted(v.Right) * Right!.Value;
        double heavy = byLane ? 1 : v.Q / new SignalVolume(v.Q - v.Heavy, v.Heavy).Equivalent(1);
        return Road * heavy * (v.Q / demand);
    }
}

public sealed class Approach
{
    public Bearing Code { get; }
    public int Lanes { get; }
    public Turns Traffic { get; }
    public Correction Factors { get; }
    public ImmutableArray<Turns> LaneFlows { get; }

    public Approach(Bearing code, int lanes, Turns traffic, Correction factors, IEnumerable<Turns>? laneFlows = null)
    {
        Code = Check.Direction(code);
        Lanes = lanes > 0 ? lanes : throw new ArgumentOutOfRangeException(nameof(lanes));
        Traffic = traffic ?? throw new ArgumentNullException(nameof(traffic));
        Factors = factors ?? throw new ArgumentNullException(nameof(factors));
        LaneFlows = laneFlows?.ToImmutableArray() ?? [];
        if (laneFlows is null) return;
        if (factors.DirectProduct.HasValue || LaneFlows.Length != lanes || LaneFlows.Any(x => x == null))
            throw new ArgumentException("자동 보정에는 차로별 자료를 빠짐없이 입력하십시오.");
        foreach (Func<Turns, Flow> get in new Func<Turns, Flow>[] { t => t.Left, t => t.Through, t => t.Right })
        {
            if (Math.Abs(LaneFlows.Sum(x => get(x).Vehicles) - get(traffic).Vehicles) > 1e-8)
                throw new ArgumentException("차로별 이동류 합계가 접근로와 다릅니다.");
        }
        if (Math.Abs(LaneFlows.Sum(x => x.Heavy) - traffic.Heavy) > 1e-8)
            throw new ArgumentException("차로별 중차량 합계가 접근로와 다릅니다.");
    }
}

public sealed class Assumptions
{
    public static Assumptions Example { get; } = new("지침 예제 가정 · 교차로 설계 지침 235~238쪽", 80, 36, 36, 1800, 600, 2, .9);
    public string Source { get; }
    public double Cycle { get; }
    public double FirstGreen { get; }
    public double SecondGreen { get; }
    public double PerLane { get; }
    public double RightPerGreenHour { get; }
    public double LeftPerCycle { get; }
    public double Use { get; }

    public Assumptions(string source, double cycle, double firstGreen, double secondGreen,
        double perLane, double rightPerGreenHour, double leftPerCycle, double use)
    {
        Source = Check.Source(source);
        Cycle = Check.Number(cycle, nameof(cycle));
        FirstGreen = Check.Number(firstGreen, nameof(firstGreen), false, cycle);
        SecondGreen = Check.Number(secondGreen, nameof(secondGreen), false, cycle);
        PerLane = Check.Number(perLane, nameof(perLane));
        RightPerGreenHour = Check.Number(rightPerGreenHour, nameof(rightPerGreenHour), true);
        LeftPerCycle = Check.Number(leftPerCycle, nameof(leftPerCycle), true);
        Use = Check.Number(use, nameof(use), false, 1);
    }

    public static double FromHourlyRight(double hourly, double cycle, double green) =>
        Check.Number(Check.Number(hourly, nameof(hourly), true) * Check.Number(cycle, nameof(cycle))
            / Check.Number(green, nameof(green), false, cycle), "대/녹색시간·접근로", true);
}

// 편람 식 8-2·8-51. s는 도표의 C와 독립이고, v에만 PHF를 적용한다.
public sealed record LaneCheck(double Saturation, double Capacity, double Demand, double Ratio)
{
    public static LaneCheck Calculate(Turns turns, Correction automatic, double cycle, double green, double phf)
    {
        if (automatic.Right is null || turns.Q == 0)
            throw new ArgumentException("차로 수요와 자동 보정 조건을 확인하십시오.");
        var s = Check.Number(2200 * automatic.Factor(turns, true), "차로 포화교통류율");
        var c = Check.Number(s * Check.Number(green, nameof(green), false, cycle) /
            Check.Number(cycle, nameof(cycle)), "차로 용량");
        var v = Check.Number(turns.Q / Check.Number(phf, nameof(phf), false, 1), "차로 수요");
        return new(s, c, v, Check.Number(v / c, "차로 포화도"));
    }
}
