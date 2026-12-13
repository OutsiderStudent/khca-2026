using SignalTurn = Khcm.Edition2026.SignalTurn;
using Khcm.Edition2026.GradeSeparation;

internal static partial class GradeChecks
{
    static void Reject(Action action)
    {
        try { action(); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException($"{current} 잘못된 입력 허용");
    }

    static void CheckReview()
    {
        var data = Read("review");
        foreach (var c in data.Get("charts").EnumerateArray())
        {
            current = c.Get("id").ToString();
            var factors = c.Get("factors");
            var settings = new Assumptions(current, current.StartsWith("R1-G") ? 100 : 80, c.N("green"), c.N("green"), 1800, 600, 2, .9);
            var arms = Cardinal.Select((d, i) => new Approach(d, (int)c.N("lanes"), Straight(c.Get("q")[i].GetDouble()),
                Correction.Direct(factors[i % 2].GetDouble(), 1, current))).ToArray();
            Chart Evaluate(IEnumerable<Approach> rows) => Screening.Calculate(new(Cardinal, rows, Regular, settings)).Value!.Aggregate!;
            var chart = Evaluate(arms);
            Near(chart.F, c.N("F"));
            Near(chart.H, c.N("H"));
            Require(chart.Grade.ToString() == c.Get("grade").ToString(), "검산 등급");
            Near(chart.Pairs[0].First.P, c.Get("P")[0].GetDouble());
            Near(chart.Pairs[0].Second.P, c.Get("P")[1].GetDouble());
            Near(chart.Pairs[0].First.PPrime, c.N("PPrime"));
            foreach (var rotated in new[] { arms.Skip(1).Append(arms[0]), arms.Select(a =>
                new Approach((Bearing)(((int)a.Code + 2) % 8), a.Lanes, a.Traffic, a.Factors)) })
            {
                var other = Evaluate(rotated);
                Require(other.Grade == chart.Grade, "축 교환·회전");
                Near(other.F, chart.F);
                Near(other.H, chart.H);
            }
            foreach (int delta in new[] { -1, 1 })
            {
                var changed = Evaluate(arms.Select((a, i) => i != 0 ? a :
                    new Approach(a.Code, a.Lanes, Straight(a.Traffic.Q + delta), a.Factors)));
                Require((changed.Grade - chart.Grade) * delta >= 0 &&
                    (changed.F - chart.F) * delta >= 0 && (changed.H - chart.H) * delta >= 0, "수요 단조성");
            }
        }

        foreach (var c in data.Get("criticalGroups").EnumerateArray())
        {
            current = c.Get("id").ToString();
            var flows = c.Get("q").EnumerateArray().Select(q => new Movement(Bearing.SB, Bearing.WB,
                SignalTurn.Left, q.GetDouble(), c.N("s")));
            int i = (int)c.N("phase");
            var plan = new SignalPlan(c.N("cycle"), c.Get("greens").EnumerateArray().Select(v => v.GetDouble()),
                [new("검산", flows, [i, i])], current, current);
            var group = plan.Review().Groups.Single();
            Near(group.Required, c.N("required"));
            Near(group.Shortage, c.N("shortage"));
        }

        foreach (var c in data.Get("conflicts").EnumerateArray())
        {
            current = c.Get("id").ToString();
            var left = new Movement(Bearing.SB, Bearing.WB, SignalTurn.Left, 750, c.Get("s")[0].GetDouble(), protectedLeft: true);
            var through = new Movement(Bearing.NB, Bearing.SB, SignalTurn.Through, 1500, 2200);
            var groups = new LaneGroup[] { new("좌", [left], [0]), new("직", [through], [0]) };
            var plan = new SignalPlan(80, [c.N("green")], groups, current, "동시 허용 주장");
            Near(80 * (left.Ratio + through.Ratio), c.N("required"));
            bool four = current == "R1-A";
            var keys = Cardinal.Take(four ? 4 : 3).ToArray();
            if (four)
            {
                // 별도 시간창 없이 보호좌회전을 통과시킬 수 없으므로 도표 A를 보증하지 않는다.
                var complete = Cardinal.Select(d => new Approach(d, 1, d == Bearing.SB ?
                    new(new(750), new(100), new(0)) : Straight(d == Bearing.NB ? 1500 : 100), Basic));
                Require(Screening.Calculate(new(Cardinal, complete, Other)).Value!.Kind == Decision.Deferred, "A 보류");
            }
            var arms = keys.Select(d => new Approach(d, 1, d == Bearing.SB ? new(new(750), new(0), new(0))
                : Straight(d == Bearing.NB ? 1500 : 0), Basic));
            var held = Screening.Calculate(new(keys, arms, Other, plan: plan)).Value!;
            Require(held.Kind == Decision.Deferred && held.Plan == null && held.Reason.Contains("보호좌"), "KGSS-004");
        }

        current = "R1-H";
        var h = data.Get("heavy");
        var lane = new Turns(new(0), new(954), new(318, 318));
        var mixed = Cardinal.Select(d => d == Bearing.SB ? new Approach(d, 1, lane, Basic, [lane])
            : new Approach(d, 1, Straight(d == Bearing.NB ? 30 : 10), Basic));
        var result = Screening.Calculate(new(Cardinal, mixed, Regular)).Value!;
        Near(result.Aggregate!.F, h.N("aggregateF"));
        Near(result.ByLane!.F, h.N("laneF"));
        Require(result.Aggregate.Grade == 'A' && result.ByLane.Grade == 'B' && result.Warnings.Length == 2, "KGSS-008");
        current = "KGSS-001~007";
        Approach[] Rows(double q) => Cardinal.Select(d => new Approach(d, 2, Straight(q), Basic)).ToArray();
        var initial = Rows(500);
        Reject(() => new Intersection(Cardinal, initial.Take(3), Regular));
        Reject(() => new Intersection(Cardinal, initial.Take(3).Append(initial[0]), Regular));
        Reject(() => new Flow(double.NaN));
        Reject(() => new Flow(-1));
        Reject(() => new SignalPlan(80, [0], [], current));
        var first = new Intersection(Cardinal, initial, Regular);
        var before = Screening.Calculate(first).Value!;
        var next = Screening.Calculate(new(Cardinal, Rows(2200), Regular)).Value!;
        Require(before.Aggregate!.Grade == 'A' && before.Aggregate.WorstF.Count() == 4 &&
            next.Aggregate!.Grade == 'C' && Screening.Calculate(first).Value!.Aggregate!.Grade == 'A', "재계산");
        Require(Screening.Calculate(new(Cardinal, initial, Other)).Value!.Kind == Decision.Deferred, "전제 미확인");
        Near(Assumptions.FromHourlyRight(270, 80, 36), 600);
        var b = Cardinal.Select(d => new Approach(d, 1, new(new(0), new(1100, 220), new(0)), Basic));
        Require(Screening.Calculate(new(Cardinal, b, Regular)).Value!.Aggregate!.Grade == 'B', "B 집계");
        Near(80 * 2 * new Khcm.Edition2026.SignalVolume(880, 220).Equivalent(1) / 2200, 92.8);
        var u = Cardinal.Select(d => new Approach(d, 1, new(new(90), new(800), new(210)), Basic));
        Require(Screening.Calculate(new(Cardinal, u, Regular)).Value!.Aggregate!.Grade == 'B', "U 환산");
        var edge = Cardinal.Select((d, i) => new Approach(d, 1, Straight(new[] { 705, 700, 300, 300 }[i]),
            Correction.Direct(.9165, .9463, current)));
        Require(Screening.Calculate(new(Cardinal, edge, Regular)).Value!.Aggregate!.Grade == 'B', "미세 초과");
        var nearPlan = new SignalPlan(90, [30 - 1e-8], [new("임계", [new Movement(Bearing.SB, Bearing.WB,
            SignalTurn.Left, 580, 1740)], [0])], current, current);
        Require(nearPlan.Review().Status == CapacityStatus.LowerBoundExceeded, "1e-8초 부족");
        var failedPlan = new SignalPlan(90, [30], [new("1", [new Movement(Bearing.SB, Bearing.WB, null, 10, 1800)], [0]),
            new("2", [new Movement(Bearing.NB, Bearing.WB, null, 10, 1800)], [0])], current, current,
            [new(new(Bearing.SB, Bearing.WB), new(Bearing.NB, Bearing.WB))]);
        Require(failedPlan.HoldReason() != null, "상충쌍 누락");
        var broken = Rows(500);
        broken[1] = new(Bearing.WB, 2, Straight(500), Correction.Automatic(current, right: RightMode.Mixed));
        var failure = Screening.Calculate(new(Cardinal, broken, Regular));
        Require(failure.Value == null && failure.Failed.SequenceEqual([Bearing.WB]) && failure.Error != null, "보정 실패");
        Require(new GroupTime("경계", 30, 29.99999999999).DisplayShortage == .01.ToString("F2"), "미세 부족");
        Require(Screening.Up(1.00000000001, 2) == 1.01.ToString("F2"), "경계 표시");
        var axes = Screening.Calculate(new(Cardinal, initial, Regular, new(current, 80, 34, 38, 1800, 600, 2, .9)))
            .Value!.Aggregate!.Pairs.First();
        Near(axes.First.PPrime, 3780 + 7200d / 34);
        Near(axes.Second.PPrime, 3780 + 7200d / 38);
        Console.WriteLine("HAND_CHECK 13 · R1 A/B/G/H/T/U · KGSS-001~007 · 경계·축 교환·회전·단조성 통과");
    }
}
