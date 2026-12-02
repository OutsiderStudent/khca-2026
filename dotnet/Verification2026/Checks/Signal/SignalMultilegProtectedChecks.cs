using Khcm.Edition2026;

internal static class SignalMultilegProtectedChecks
{
    public static void Verify()
    {
        var directory = Directory.CreateTempSubdirectory("khca-protected-");
        try
        {
            foreach (var count in new[] { 5, 6 })
                VerifyPlan(count, directory.FullName);
        }
        finally { directory.Delete(true); }
    }

    private static void VerifyPlan(int count, string directory)
    {
        int[] clocks = count == 5 ? [0, 2, 4, 6, 9] : [0, 2, 4, 6, 8, 10];
        var source = SignalFiveLegGeometry.NewSingleApproachPlan(clocks);
        var geometry = source.FiveLegGeometry!;
        var first = geometry.Legs.Single(leg => leg.Clock == 0);
        var second = geometry.Legs.Single(leg => leg.Clock == 6);
        SignalStage Stage(SignalTurn turn, double green) => new()
        {
            Green = green, Yellow = 3, MinimumGreen = 5,
            Permissions = [new(first.Direction, turn), new(second.Direction, turn)],
        };
        var additional = geometry.Phases.Zip(source.Stages).Where(pair => pair.First.From != first.Id && pair.First.From != second.Id).ToArray();
        SignalFilePhase Phase(int number) => new(number, first.Id, false, false) { ExplicitProtected = true };
        var plan = source with
        {
            Approaches = source.Approaches.Select(approach => approach with
            {
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through)], LeftRadius = 20, ProhibitRightOnRed = false,
                Left = new(approach.Direction == first.Direction ? 80 : approach.Direction == second.Direction ? 60 : 0),
                Through = new(approach.Direction == first.Direction ? 270 : approach.Direction == second.Direction ? 210 : 0),
                UpstreamSaturation = 0,
            }).ToArray(),
            Stages = [Stage(SignalTurn.Through, 12), Stage(SignalTurn.Through, 15), Stage(SignalTurn.Left, 10), .. additional.Select(p => p.Second)],
            FiveLegGeometry = geometry with { Phases = [Phase(6), Phase(7), Phase(8), .. additional.Select(p => p.First)] },
        };
        var result = SignalAnalysis.Calculate(plan);
        const double throughGreen = 29.7, leftGreen = 9.7;
        var cycle = 46 + (count - 2) * 33;
        Near(result.Cycle, cycle, "동시 현시의 주기를 한 번만 합산");
        var manualDelay = 0d;
        foreach (var approach in result.Approaches.Where(approach => approach.Direction == first.Direction || approach.Direction == second.Direction))
            foreach (var lane in approach.Groups)
            {
                var green = lane.Turns == SignalTurn.Through ? throughGreen : leftGreen;
                var capacity = 2200 * green / cycle;
                var ratio = green / cycle;
                var x = lane.Demand / capacity;
                var uniform = .5 * cycle * Math.Pow(1 - ratio, 2) / (1 - Math.Min(1, x) * ratio);
                var incremental = 225 * (x - 1 + Math.Sqrt((x - 1) * (x - 1) + 16 * x / capacity));
                Near(lane.Green, green, $"{count}지 {approach.Direction} {lane.Turns} 유효녹색");
                Near(lane.Capacity, capacity, "식 8-2 용량");
                Near(lane.UniformDelay, uniform, "식 8-5 균일지체");
                Near(lane.Delay, uniform + incremental, "식 8-6 증분지체 합산");
                manualDelay += lane.Demand * (uniform + incremental);
            }
        manualDelay /= 620;
        Near(result.Delay, manualDelay, "수요 가중 평균접근지체");
        var expectedLos = manualDelay <= 50 ? "C" : manualDelay <= 70 ? "D" : manualDelay <= 100 ? "E" : "F";
        Check(result.Los == expectedLos, "표 8-3 서비스수준");

        var file = Path.Combine(directory, $"{count}-protected.khcm26");
        SignalFiles.Write(file, plan);
        var reopened = SignalFiles.Read(file);
        Check(reopened.FiveLegGeometry!.HasExplicitProtectedPlan &&
            reopened.Stages.Zip(plan.Stages).All(pair => pair.First.Permissions.SequenceEqual(pair.Second.Permissions)),
            "저장·재열기 후 동시에 허용된 접근로별 이동 보존");
        Near(SignalAnalysis.Calculate(reopened).Delay, manualDelay, "재열기 결과");
        Throws(() => SignalFiles.WriteOfficialFiveLeg(Path.Combine(directory, "not-representable.khcs"), plan), "교환 형식");
        Throws(() => SignalAnalysis.CalculateKhcsBetaComparison(plan), "베타 비교");
        Throws(() => SignalAnalysis.CalculateKhcsRecordedBranchComparison(plan), "베타 비교");

        var alongside = plan.Stages.ToArray();
        var third = geometry.Legs.Single(leg => leg.Clock == 2);
        alongside[0] = alongside[0] with { Permissions = [.. alongside[0].Permissions, new(third.Direction, SignalTurn.Left)] };
        var alongsideResult = SignalAnalysis.Calculate(plan with { Stages = alongside });
        Near(alongsideResult.Delay, manualDelay, "다른 경로의 보호좌회전과 대향 직진 동시 진행");
        var crossing = plan.Stages.ToArray();
        crossing[0] = crossing[0] with
        {
            Permissions = [new(first.Direction, SignalTurn.Left | SignalTurn.Through), new(second.Direction, SignalTurn.Through)],
        };
        Throws(() => SignalAnalysis.Calculate(plan with { Stages = crossing }), "보호 이동이");
        Throws(() => SignalAnalysis.Calculate(plan with
        {
            Approaches = [plan.Approaches[0] with { PermissiveLeft = true }, .. plan.Approaches.Skip(1)],
        }), "보호현시");
        if (count == 6)
        {
            var reduced = SignalFiveLegGeometry.RemoveSixthLeg(plan, first.Direction);
            Check(reduced.FiveLegGeometry is { Legs.Count: 5 } && reduced.Stages[0].Green == 12 &&
                reduced.Stages[0].For(second.Direction) == SignalTurn.Through && reduced.Stages[0].For(first.Direction) == SignalTurn.None,
                "6지에서 공유 보호현시의 기준 접근로를 지워도 남은 접근로 녹색 유지");
        }
        Console.WriteLine($"{count}지 대향 주 직진·보호좌회전 · 수계산/LOS, 자체 파일 저장, 상충 및 KHCS 교환 범위 확인");
    }

    private static void Near(double? actual, double expected, string name) =>
        Check(actual is { } value && Math.Abs(value - expected) < 1e-8, $"{name}: {actual} / {expected}");

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Throws(Action action, string fragment)
    {
        try { action(); }
        catch (InvalidDataException error) when (error.Message.Contains(fragment, StringComparison.Ordinal)) { return; }
        throw new InvalidOperationException($"예상 검증 오류: {fragment}");
    }
}
