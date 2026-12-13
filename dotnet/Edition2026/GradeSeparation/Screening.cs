using System.Collections.Immutable;

namespace Khcm.Edition2026.GradeSeparation;

public sealed record Preconditions(bool Regular, bool TwoAxes, bool OpposingTraffic, bool SeparateTurns);

public sealed class Intersection
{
    public ImmutableArray<Approach> Arms { get; }
    public Preconditions Conditions { get; }
    public Assumptions Settings { get; }
    public SignalPlan? Plan { get; }

    public Intersection(IEnumerable<Bearing> directions, IEnumerable<Approach> arms,
        Preconditions conditions, Assumptions? settings = null, SignalPlan? plan = null)
    {
        var keys = directions.Select(Check.Direction).ToArray();
        Arms = arms.ToImmutableArray();
        if (keys.Length is < 3 or > 6 || keys.Distinct().Count() != keys.Length || Arms.Any(a => a == null)
            || !keys.Order().SequenceEqual(Arms.Select(a => a.Code).Order()))
            throw new ArgumentException("3~6개 방위와 각 방위의 교통량 행이 일대일로 필요합니다.");
        Conditions = conditions ?? throw new ArgumentNullException(nameof(conditions));
        Settings = settings ?? Assumptions.Example;
        Plan = plan;
        if (plan is null) return;
        var movements = plan.Groups.SelectMany(g => g.Flows).ToArray();
        if (movements.Any(m => !keys.Contains(m.From) || !keys.Contains(m.To)))
            throw new ArgumentException("현시 이동류 방위가 교차로에 없습니다.");
        foreach (var arm in Arms)
        {
            var demand = movements.Where(m => m.From == arm.Code).ToArray();
            if (Math.Abs(demand.Sum(m => m.Q) - arm.Traffic.Q) > 1e-8)
                throw new ArgumentException($"{arm.Code} 현시별 수요와 접근로 합계가 다릅니다.");
        }
    }
}

public sealed record Supply(Bearing Code, double Q, double C, double P, double PPrime)
{
    public string DisplayP => Q == 0 ? "—" : Math.Floor(P).ToString("N0");
}
public sealed record Pair(Supply First, Supply Second)
{
    public double F => First.Q / First.P + Second.Q / Second.P;
    public double H => First.Q / First.PPrime + Second.Q / Second.PPrime;
    public char Grade => First.Q > First.C || Second.Q > Second.C ? 'D' : F <= 1 ? 'A' : H <= 1 ? 'B' : 'C';
}

public sealed record Chart(ImmutableArray<Pair> Pairs)
{
    public char Grade => Pairs.Max(p => p.Grade);
    public double F => Pairs.Max(p => p.F);
    public double H => Pairs.Max(p => p.H);
    public IEnumerable<Pair> WorstF => Pairs.Where(p => p.F == F);
    public IEnumerable<Pair> WorstH => Pairs.Where(p => p.H == H);
    public IEnumerable<Pair> Governing => Pairs.Where(p => p.Grade == Grade);
}

public sealed record Result(Decision Kind, string Reason, Chart? Aggregate, Chart? ByLane, PlanReview? Plan,
    Assumptions? Applied, ImmutableArray<string> Sources, ImmutableArray<string> Warnings)
{
    public string Version => "교차로 설계 지침 2025.06 / 도로용량편람 2026";
}
public sealed record Outcome(Result? Value, ImmutableArray<Bearing> Failed, string? Error);

public static class Screening
{
    public static string Up(double value, int digits)
    {
        var rounded = ResultNumber.Quantize(value, digits, ResultMeasure.LowerInclusive);
        // 도표는 원값 판정이므로 공용 정규화가 지운 미세 초과도 보인다.
        if (rounded < value) rounded += Math.Pow(10, -digits);
        return rounded.ToString($"F{digits}");
    }

    public static Outcome Calculate(Intersection input)
    {
        var arms = input.Arms;
        var failed = arms.Where(a => a.Factors.Right is null).Select(a => a.Code).ToImmutableArray();
        if (!failed.IsEmpty) return new(null, failed, "혼합 우회전의 적색 비율을 입력하십시오.");
        var first = arms[0].Code;
        bool OnFirst(Approach a) => ((int)a.Code - (int)first) % 4 == 0;
        var opposite = arms.All(a => arms.Any(b => Math.Abs((int)b.Code - (int)a.Code) == 4));
        if (arms.Length != 4 || !opposite || input.Conditions != new Preconditions(true, true, true, true))
        {
            var plan = input.Plan;
            var hold = plan == null ? "신호계획 미입력" : plan.HoldReason();
            var review = hold == null ? plan!.Review() : null;
            var reason = review?.Status switch
            {
                CapacityStatus.CurrentShortage => "현재 신호계획에서 부족(재배분 해소 여부 미확정)",
                CapacityStatus.LowerBoundExceeded => "현 현시 구조의 하한 초과",
                CapacityStatus.Fits => "입력한 신호계획에서 필요시간 확보",
                _ => hold
            };
            return new(new(review == null ? Decision.Deferred : Decision.SignalPlan,
                "정형 4지 도표 전제 미충족 · " + reason, null, null, review, null,
                plan == null ? [] : [plan.Source, plan.ConcurrentEvidence ?? "근거 미확인"], []), [], null);
        }

        var s = input.Settings;
        // 지침 235~238쪽 그림 1-2·1-3. 첫 행 축과 나머지 축의 녹색을 각각 사용한다.
        Supply Capacity(Approach a, bool lane)
        {
            double green = OnFirst(a) ? s.FirstGreen : s.SecondGreen;
            double c = s.PerLane * a.Lanes;
            double factor = lane && !a.LaneFlows.IsEmpty
                ? a.LaneFlows.Average(v => a.Factors.Factor(v, true)) : a.Factors.Factor(a.Traffic, false);
            double p = c * factor * s.Use;
            double improved = (c + s.RightPerGreenHour) * s.Use + s.LeftPerCycle * 3600 / green;
            return new(a.Code, a.Traffic.Q, Check.Number(c, "C"), Check.Number(p, "P"), Check.Number(improved, "P′"));
        }
        Chart Build(bool lane) => new((from x in arms.Where(OnFirst)
                                       from y in arms.Where(a => !OnFirst(a))
                                       select new Pair(Capacity(x, lane), Capacity(y, lane))).ToImmutableArray());
        var main = Build(false);
        var alternative = arms.Any(a => !a.LaneFlows.IsEmpty) ? Build(true) : null;
        var warnings = ImmutableArray.CreateBuilder<string>();
        if (alternative != null && !main.Pairs.SequenceEqual(alternative.Pairs))
            warnings.Add("접근로 집계와 차로별 보정 결과가 다릅니다.");
        var guidance = main.Grade switch
        {
            'A' => "회전차로 부가 없이 신호처리가 가능합니다.",
            'B' => "회전차로를 부가하면 평면 신호처리가 가능합니다.",
            'C' => "직진 부가차로 설치 또는 입체교차 처리가 필요합니다.",
            'D' => "단로부 용량 초과 — 단로부 확폭 또는 추가 도로계획이 필요합니다.",
            _ => throw new InvalidOperationException("도표 영역을 확인하세요.")
        };
        warnings.Add(guidance + " 기본계획 단계 개략 판정 · 상세설계는 신호교차로 분석(KHCA 신호교차로)으로 확인 (지침 235·239쪽)");
        return new(new(Decision.Chart, "정형 4지 도표 전제 확인", main, alternative, null, s,
            [s.Source, .. arms.Select(a => $"{a.Code} {a.Factors.Source}")], warnings.ToImmutable()), [], null);
    }
}
