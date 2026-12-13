using System.Collections.Immutable;

namespace Khcm.Edition2026.GradeSeparation;

// 같은 군은 허용 현시 집합을 공유한다. q는 PHF 적용 전, s는 보정 완료 대/녹색시간.
public sealed class Movement(Bearing from, Bearing to, SignalTurn? turn, double hourly, double saturation,
    double phf = 1, bool protectedLeft = false)
{
    public Bearing From { get; } = Check.Direction(from);
    public Bearing To { get; } = Check.Direction(to);
    public SignalTurn? Turn { get; } = (turn is null || (Enum.IsDefined(turn.Value) && turn != SignalTurn.None)) &&
        (!protectedLeft || turn == SignalTurn.Left) ? turn : throw new ArgumentException("이동류 오류");
    public bool ProtectedLeft { get; } = protectedLeft;
    public double Q { get; } = Check.Number(hourly, nameof(hourly), true);
    public double S { get; } = Check.Number(saturation, nameof(saturation));
    public double Phf { get; } = Check.Number(phf, nameof(phf), false, 1);
    public double Ratio => Q / Phf / S;
}

public sealed class LaneGroup
{
    public string Id { get; }
    public ImmutableArray<Movement> Flows { get; }
    public ImmutableArray<int> Phases { get; }

    public LaneGroup(string id, IEnumerable<Movement> flows, IEnumerable<int> phases)
    {
        Id = Check.Source(id);
        Flows = flows.ToImmutableArray();
        Phases = phases.Distinct().Order().ToImmutableArray();
        if (Flows.IsEmpty || Flows.Any(m => m is null || m.From != Flows[0].From || !double.IsFinite(m.Ratio))
            || Phases.IsEmpty || Phases[0] < 0)
            throw new ArgumentException("차로군의 진입 방위, 이동류 및 허용 현시를 확인하십시오.");
    }
}

public enum CapacityStatus { Fits, CurrentShortage, LowerBoundExceeded }
public sealed record GroupTime(string Id, double Required, double Available)
{
    public double Shortage => Math.Max(0, Required - Available);
    public string DisplayShortage => Screening.Up(Shortage, 2);
}
public sealed record PlanReview(CapacityStatus Status, ImmutableArray<GroupTime> Groups, double LowerBound, double Budget);

public readonly record struct Route(Bearing From, Bearing To);
public readonly record struct Conflict(Route First, Route Second);

public sealed class SignalPlan
{
    public ImmutableArray<double> Greens { get; }
    public ImmutableArray<LaneGroup> Groups { get; }
    public double Cycle { get; }
    public string Source { get; }
    public ImmutableArray<Conflict> Conflicts { get; }
    public string? ConcurrentEvidence { get; }

    public SignalPlan(double cycle, IEnumerable<double> greens, IEnumerable<LaneGroup> groups,
        string source, string? concurrentEvidence = null, IEnumerable<Conflict>? conflicts = null)
    {
        Cycle = Check.Number(cycle, nameof(cycle));
        Greens = greens.Select(g => Check.Number(g, "유효녹색")).ToImmutableArray();
        Groups = groups.ToImmutableArray();
        Source = Check.Source(source);
        ConcurrentEvidence = concurrentEvidence;
        Conflicts = conflicts?.ToImmutableArray() ?? [];
        if (Greens.IsEmpty || Greens.Sum() > Cycle || Groups.IsEmpty ||
            Groups.Any(g => g == null || g.Phases[^1] >= Greens.Length || !double.IsFinite(Cycle * g.Flows.Sum(m => m.Ratio))) ||
            Groups.DistinctBy(g => g.Id).Count() != Groups.Length)
            throw new ArgumentException("현시 시간, 차로군 식별자 및 허용 현시를 확인하십시오.");
        var routes = Groups.SelectMany(g => g.Flows).Select(m => new Route(m.From, m.To)).ToHashSet();
        if (Conflicts.Any(x => x.First == x.Second || !routes.Contains(x.First) || !routes.Contains(x.Second)))
            throw new ArgumentException("상충 이동류의 진입·진출 방위를 확인하십시오.");
    }

    // Eight clockwise bearings, independent of which legs are absent.
    internal static bool Crosses(Route a, Route b)
    {
        if (a.From == a.To || b.From == b.To || a.From == b.From || a.From == b.To ||
            a.To == b.From || a.To == b.To) return false;
        var lo = Math.Min((int)a.From, (int)a.To);
        var hi = Math.Max((int)a.From, (int)a.To);
        bool Inside(Bearing x) => (int)x > lo && (int)x < hi;
        return Inside(b.From) != Inside(b.To);
    }

    internal string? HoldReason()
    {
        var undocumented = string.IsNullOrWhiteSpace(ConcurrentEvidence);
        foreach (var phase in Groups.SelectMany(g => g.Phases).Distinct())
        {
            var flows = Groups.Where(g => g.Phases.Contains(phase)).SelectMany(g => g.Flows).ToArray();
            var active = flows.Select(m => new Route(m.From, m.To)).ToHashSet();
            foreach (var a in active)
            foreach (var b in active)
            {
                if (Crosses(a, b)) return $"현시 {phase + 1} 교차 이동류 시간 분리 필요";
                if (a.From != b.From && a.To == b.To && undocumented)
                    return $"현시 {phase + 1} {a.To} 합류 허용 근거 미확인";
            }
            if (Conflicts.Any(x => active.Contains(x.First) && active.Contains(x.Second)))
                return $"현시 {phase + 1} 상충 이동류의 시간 분리 확인 필요";
            if (flows.Any(a => a.ProtectedLeft && flows.Any(b => b.Turn == SignalTurn.Through &&
                Math.Abs((int)a.From - (int)b.From) == 4)))
                return $"현시 {phase + 1} 보호좌회전과 대향 직진의 시간 분리 확인 필요";
        }
        return undocumented ? "동시 통행 근거 미확인" : null;
    }

    internal PlanReview Review()
    {
        // 편람 331쪽 식 8-2 역산. 고정 현시 군만으로 구한 하한은 충분조건이 아니다.
        // 공통 분모를 먼저 묶는다. 예를 들어 90×580/1740은 정확히 30초다.
        double Required(LaneGroup group) => group.Flows.GroupBy(m => (m.S, m.Phf))
            .Sum(part => Cycle * part.Sum(m => m.Q) / part.Key.Phf / part.Key.S);
        var times = Groups.Select(g => new GroupTime(g.Id, Required(g),
            g.Phases.Sum(i => Greens[i]))).ToImmutableArray();
        var lower = Groups.Zip(times).Where(p => p.First.Phases.Length == 1)
            .GroupBy(p => p.First.Phases[0]).Sum(p => p.Max(x => x.Second.Required));
        var budget = Greens.Sum();
        var status = lower > budget ? CapacityStatus.LowerBoundExceeded :
            times.Any(t => t.Shortage > 0) ? CapacityStatus.CurrentShortage : CapacityStatus.Fits;
        return new(status, times, lower, budget);
    }
}
