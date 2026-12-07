using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalDedicatedUTurn(string[] args)
    {
        var dedicatedUPlan = SignalExamples.DedicatedUTurn();
        var dedicatedUApproach = dedicatedUPlan.Approaches[0];
        SignalResult AnalyzeDedicatedU(SignalApproach approach) =>
            SignalAnalysis.Calculate(dedicatedUPlan with { Approaches = [approach, .. dedicatedUPlan.Approaches.Skip(1)] });
        var dedicatedUResult = AnalyzeDedicatedU(dedicatedUApproach);
        var dedicatedU = ExclusiveU(dedicatedUResult);
        Check(dedicatedUResult.Volume == 675 && dedicatedU.UTurnMovements?.Single().Name == "유턴 전용신호",
            "세갈래 교차로의 실측 교통량과 유턴 전용신호 결과");
        Near(dedicatedU.Green, 16.7, 1e-9, "별도로 입력한 유턴 전용현시 유효녹색");
        Near(dedicatedU.Capacity, 244.93333333333328, 1e-9, "유턴 전용신호 베타 용량");
        Near(dedicatedU.Delay, 36.643202112337974, 1e-9, "유턴 전용신호 베타 지체");
        Near(dedicatedUResult.Delay, 22.830372765680956, 1e-8, "유턴 전용신호 기본 베타 교차로 지체");
        var queuedDedicatedU = AnalyzeDedicatedU(dedicatedUApproach with { Lanes = [dedicatedUApproach.Lanes[0] with { Queue = 20 }, dedicatedUApproach.Lanes[1]] });
        Near(ExclusiveU(queuedDedicatedU).Delay, 109.47973611597513, 1e-8, "유턴 전용신호 베타 초기대기 지체");
        Near(queuedDedicatedU.Delay, 30.559964129332243, 1e-8, "유턴 전용신호 초기대기 베타 교차로 지체");
        var congestedDedicatedU = AnalyzeDedicatedU(dedicatedUApproach with { UTurn = new(400, 10) });
        Near(ExclusiveU(congestedDedicatedU).Delay, 359.61407185628764, 1e-8, "유턴 전용신호 베타 과포화 지체");
        Near(congestedDedicatedU.Delay, 152.6984450270621, 1e-8, "유턴 전용신호 과포화 베타 교차로 지체");
        var optimizedDedicatedU = SignalAnalysis.Optimize(dedicatedUPlan);
        Check(optimizedDedicatedU.Candidate.Delay < dedicatedUResult.Delay &&
            optimizedDedicatedU.Input.Stages.Select(s => s.Permissions).SequenceEqual(dedicatedUPlan.Stages.Select(s => s.Permissions)),
            "전용신호 최적화는 녹색만 변경하고 이동 배치를 유지");
        Near(optimizedDedicatedU.Input.Cycle, dedicatedUPlan.Cycle, 1e-9, "전용신호 최적화 주기 유지");

        foreach (var invalid in new[]
        {
            dedicatedUPlan with { Approaches = [dedicatedUApproach with { DedicatedUTurnSignal = false }, .. dedicatedUPlan.Approaches.Skip(1)] },
            dedicatedUPlan with { Stages = [dedicatedUPlan.Stages[0] with { Permissions = [] }, .. dedicatedUPlan.Stages.Skip(1)] },
            dedicatedUPlan with { Stages = [dedicatedUPlan.Stages[0] with
                { Permissions = [.. dedicatedUPlan.Stages[0].Permissions, new(SignalDirection.Westbound, SignalTurn.Through)] }, .. dedicatedUPlan.Stages.Skip(1)] },
            dedicatedUPlan with { Approaches = [.. dedicatedUPlan.Approaches,
                new SignalApproach { Direction = SignalDirection.Southbound, Lanes = [new(SignalTurn.Through)] }] },
        })
        {
            try
            {
                _ = SignalAnalysis.Calculate(invalid);
                throw new Exception("유턴 전용신호의 잘못된 지점·이동 조건을 허용함");
            }
            catch (InvalidDataException) { }
        }

        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-dedicated-uturn.khcm26");
            SignalFiles.Write(native, dedicatedUPlan);
            var official = Path.Combine(args[0], "signal-dedicated-uturn-import.khcs");
            File.WriteAllText(official, """
                [2026KHCS-SignalIntersection-v1]
                # 좌회전이 없는 세갈래 교차로 접근로의 유턴 전용신호
                [Intersection]
                IntersectionName|세갈래 교차로 유턴 전용신호 · 공식 규격 검증
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|동향||동향|2|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|3|1|1|0|-1|0|0|0|2|1|0|0
                2|서향||서향|1|1|0|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|1|1|0|-1|0|0|0|2|1|0|0
                3|북향||북향|1|1|0|1|0|0|0|0|0|0|6|0|0|0|0|0|0|0|1|1|0|-1|0|0|0|2|1|2|0
                [Lanes]
                1|1|0|3|0|1|0|0|0|0|0|0|0
                1|2|4|3|0|0|0|1|0|0|0|0|0
                2|1|4|3|0|0|0|1|0|0|0|0|0
                3|1|2|3|0|0|1|0|0|0|0|0|0
                [Volumes]
                1|60|10|0|0|0|0|250|50|0|0|0|0
                2|0|0|0|0|0|0|200|10|0|0|0|0
                3|0|0|0|90|5|0|0|0|0|0|0|0
                [Phases]
                1|17|3|0|유턴 전용신호
                2|42|3|0|동·서향 직진
                3|32|3|0|북향 보호 좌회전
                [PhaseMovements]
                1|1|1|0|0|0|0|0|
                2|1|0|0|1|0|0|0|
                2|2|0|0|1|0|0|0|
                3|3|0|1|0|0|0|0|Protected
                [PhaseSegments]
                0|0|0|17|1:8;2:1;3:1||0
                0|1|1|3|1:2;2:1;3:1||0
                1|0|0|42|1:4;2:4;3:1||0
                1|1|1|3|1:2;2:2;3:1||0
                2|0|0|32|1:1;2:1;3:8||0
                2|1|1|3|1:1;2:1;3:2||0
                [SegmentMovements]
                *|1
                0|0|1|1|U|
                1|0|1|2|T|
                1|0|2|1|T|
                2|0|3|1|L|Protected
                [Movements]
                1|1|U|1|60|10|1||
                1|2|T|1|250|50|2||
                2|1|T|1|200|10|2||
                3|1|L|1|90|5|3|Protected|
                """, new UTF8Encoding(true));
            foreach (var file in new[] { native, official })
            {
                var reopened = SignalFiles.Read(file);
                Check(reopened.Approaches[0].DedicatedUTurnSignal &&
                    reopened.Stages[0].For(SignalDirection.Eastbound) == SignalTurn.UTurn, "유턴 단독현시 파일에서 복원");
                Near(SignalAnalysis.Calculate(reopened).Delay, dedicatedUResult.Delay!.Value, 1e-9, "유턴 전용신호 파일 재계산");
            }
        }
        Console.WriteLine($"제8장 표 8-74 · 유턴 전용신호 용량 {dedicatedU.Capacity:F6} · 지체 {dedicatedU.Delay:F6} · 교차로 {dedicatedUResult.Delay:F6} · 베타 대조 통과");

        var overlapUPlan = SignalExamples.DedicatedUTurnWithThrough();
        var overlapUR = SignalAnalysis.Calculate(overlapUPlan);
        var overlapU = ExclusiveU(overlapUR);
        var overlapThrough = overlapUR.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Through);
        Check(overlapUR.Volume == dedicatedUResult.Volume && overlapU.Lanes.SequenceEqual(new[] { 1 }) &&
            overlapThrough.Lanes.SequenceEqual(new[] { 2 }), "유턴·직진 동시현시는 독립 차로의 교통량을 유지");
        Near(overlapU.Green, 16.7, 1e-9, "전환 중 유턴 황색은 유턴 녹색에 포함되지 않음");
        Near(overlapThrough.Green, 61.7, 1e-9, "직진 녹색이 이어지는 현시 전환 시간을 직진에 포함");
        Near(overlapThrough.Capacity, 1357.4, 1e-9, "동시현시 베타 직진 용량");
        Near(overlapThrough.Delay, 9.106749299791232, 1e-8, "동시현시 베타 직진 지체");
        Near(overlapU.Delay, 36.643202112337974, 1e-9, "동시현시 베타 유턴 지체");
        Near(overlapUR.Delay, 17.24345811603269, 1e-8, "동시현시 베타 교차로 지체");
        var overlapApproach = overlapUPlan.Approaches[0];
        SignalResult AnalyzeOverlapU(SignalApproach approach) => SignalAnalysis.Calculate(overlapUPlan with
            { Approaches = [approach, .. overlapUPlan.Approaches.Skip(1)] });
        var overlapQueued = AnalyzeOverlapU(overlapApproach with { Lanes = [overlapApproach.Lanes[0] with { Queue = 20 }, overlapApproach.Lanes[1]] });
        Near(overlapQueued.Delay, 24.973049479683983, 1e-8, "유턴 초기 대기행렬이 있는 베타 교차로 지체");
        var overlapCongested = AnalyzeOverlapU(overlapApproach with { UTurn = new(400, 10) });
        Near(overlapCongested.Delay, 148.94863981771783, 1e-8, "유턴 과포화 베타 교차로 지체");
        var rotatedOverlap = SignalAnalysis.Calculate(overlapUPlan with { Stages = [.. overlapUPlan.Stages.Skip(1), overlapUPlan.Stages[0]] });
        Near(rotatedOverlap.Delay, overlapUR.Delay!.Value, 1e-9, "주기 경계에서도 직진 녹색이 이어짐");
        foreach (var invalidOverlap in new[]
        {
            overlapUPlan.Stages[0] with { AllRed = 1 },
            overlapUPlan.Stages[0] with { Permissions = [.. overlapUPlan.Stages[0].Permissions, new(SignalDirection.Westbound, SignalTurn.Through)] },
        })
        {
            try
            {
                _ = SignalAnalysis.Calculate(overlapUPlan with { Stages = [invalidOverlap, .. overlapUPlan.Stages.Skip(1)] });
                throw new Exception("연속 녹색에서 전적색이나 상충 차량 이동을 허용함");
            }
            catch (InvalidDataException) { }
        }

        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-uturn-through.khcm26");
            SignalFiles.Write(native, overlapUPlan);
            var official = Path.Combine(args[0], "signal-uturn-through-import.khcs");
            var officialFixture = File.ReadAllText(Path.Combine(args[0], "signal-dedicated-uturn-import.khcs")).ReplaceLineEndings("\n")
                .Replace("세갈래 교차로 유턴 전용신호 · 공식 규격 검증", "세갈래 교차로 유턴·직진 동시현시 · 공식 규격 검증")
                .Replace("1|17|3|0|유턴 전용신호", "1|17|3|0|동향 유턴과 직진")
                .Replace("1|1|1|0|0|0|0|0|", "1|1|1|0|1|0|0|0|")
                .Replace("0|0|0|17|1:8;2:1;3:1", "0|0|0|17|1:4;2:1;3:1")
                .Replace("0|0|1|1|U|\n", "0|0|1|1|U|\n0|0|1|2|T|\n");
            File.WriteAllText(official, officialFixture, new UTF8Encoding(true));
            foreach (var file in new[] { native, official })
            {
                var reopened = SignalFiles.Read(file);
                Check(reopened.Approaches[0].DedicatedUTurnSignal &&
                    reopened.Stages[0].For(SignalDirection.Eastbound) == (SignalTurn.UTurn | SignalTurn.Through),
                    "유·직 지정 현시 파일에서 복원");
                Near(SignalAnalysis.Calculate(reopened).Delay, overlapUR.Delay!.Value, 1e-9, "유·직 동시현시 파일 재계산");
            }
        }
        Console.WriteLine($"동향 유턴·직진 동시현시 · 유턴 {overlapU.Green:F1}초 · 직진 {overlapThrough.Green:F1}초 · 교차로 지체 {overlapUR.Delay:F6} · 베타 대조 통과");
    }
}
