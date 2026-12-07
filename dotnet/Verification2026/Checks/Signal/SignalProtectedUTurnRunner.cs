using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalProtectedUTurn(string[] args)
    {
        var uTurnPlan = SignalExamples.SharedUTurn();
        var uTurnResult = SignalAnalysis.Calculate(uTurnPlan);
        var uTurnGroup = uTurnResult.Approaches.Single().Groups.Single(g => g.Turns.HasFlag(SignalTurn.UTurn));
        Check(uTurnResult.Volume == 545 && uTurnGroup.Volume == 245 &&
            uTurnGroup.Lanes.SequenceEqual(new[] { 1 }), "유·좌 관측 교통량 및 차로군 보존");
        Near(uTurnGroup.Demand, 273, 1e-9, "유턴·좌회전 중차량 환산");
        Near(uTurnGroup.Green, 16.7, 1e-9, "유·좌 보호녹색 공유");
        Near(uTurnGroup.Capacity, 306.1666666666667, 1e-9, "유·좌 편람식 및 베타 차로군 용량");
        Near(uTurnGroup.UniformDelay, 40.76468169194616, 1e-9, "유·좌 베타 균일지체");
        Near(uTurnGroup.Delay, 62.98704975839932, 1e-8, "유·좌 베타 평균접근지체");
        Near(uTurnResult.Delay, 47.214468770646356, 1e-8, "유·좌 베타 교차로 지체");
        var uTurnApproach = uTurnPlan.Approaches.Single();
        var noUFlow = SignalAnalysis.Calculate(uTurnPlan with { Approaches = [uTurnApproach with { UTurn = new() }] });
        Near(noUFlow.Approaches[0].Groups[0].Capacity, 2200 / 1.08 * 16.7 / 100, 1e-9, "유턴 수요가 없으면 보호 좌회전 용량");
        foreach (var invalidU in new[]
        {
            uTurnApproach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through)] },
            uTurnApproach with { Lanes = [new(SignalTurn.Through), .. uTurnApproach.Lanes.Take(1)] },
            uTurnApproach with { CombinedLeft = true },
            uTurnApproach with { UTurn = new(-1) },
        })
        {
            try
            {
                SignalAnalysis.Calculate(uTurnPlan with { Approaches = [invalidU] });
                throw new Exception("지원 범위 밖 유턴 조건을 허용함");
            }
            catch (InvalidDataException) { }
        }
        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-shared-uturn.khcm26");
            SignalFiles.Write(native, uTurnPlan);
            Near(SignalAnalysis.Calculate(SignalFiles.Read(native)).Delay, uTurnResult.Delay!.Value, 1e-9, "유·좌 저장 및 다시 열기");
            var official = Path.Combine(args[0], "signal-shared-uturn-import.khcs");
            File.WriteAllText(official, """
                [2026KHCS-SignalIntersection-v1]
                # 보호 좌회전 녹색에서만 유턴하는 공용차로 검증 입력
                [Intersection]
                IntersectionName|유·좌 공용차로 · 공식 규격 검증
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|동향||동향|2|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|2|1|1|0|-1|0|0|0|2|1|2|0
                [Lanes]
                1|1|1|3|0|1|1|0|0|0|0|0|0
                1|2|4|3|0|0|0|1|0|0|0|0|0
                [Volumes]
                1|60|10|0|150|25|0|250|50|0|0|0|0
                [Phases]
                1|17|3|0|보호 좌회전 및 유턴
                2|27|3|0|직진
                3|47|3|0|대향 신호
                [PhaseMovements]
                1|1|1|1|0|0|0|0|Protected
                2|1|0|0|1|0|0|0|
                [PhaseSegments]
                0|0|0|17|1:8||0
                0|1|1|3|1:2||0
                1|0|0|27|1:4||0
                1|1|1|3|1:2||0
                2|0|0|47|1:1||0
                2|1|1|3|1:1||0
                [SegmentMovements]
                *|1
                0|0|1|0|L|Protected
                0|0|1|0|U|
                1|0|1|0|T|
                [Movements]
                1|0|U|1|60|10|1||
                1|0|L|1|150|25|1|Protected|
                1|0|T|1|250|50|2||
                """, new UTF8Encoding(true));
            var imported = SignalFiles.Read(official);
            Check(imported.Approaches[0].UTurn == new SignalVolume(60, 10), "공식 규격의 유턴 수요를 불러옴");
            Near(SignalAnalysis.Calculate(imported).Delay, uTurnResult.Delay!.Value, 1e-9, "공식 유·좌 입력의 재계산");
        }
        Console.WriteLine($"제8장 유·좌 공용차로 · 용량 {uTurnGroup.Capacity:F6} · 평균접근지체 {uTurnGroup.Delay:F6} · 베타 대조 통과");
        var mergingRight = new SignalApproach
        {
            Direction = SignalDirection.Southbound, Lanes = [new(SignalTurn.Right)], Right = new(10), DedicatedRightSignal = true,
        };
        try
        {
            SignalAnalysis.Calculate(uTurnPlan with
            {
                Approaches = [uTurnApproach, mergingRight],
                Stages = [uTurnPlan.Stages[0] with
                    { Permissions = [.. uTurnPlan.Stages[0].Permissions, new(mergingRight.Direction, SignalTurn.Right)] },
                    .. uTurnPlan.Stages.Skip(1)],
            });
            throw new Exception("유턴과 전용 우회전이 같은 진출 방향을 쓰는 현시를 허용함");
        }
        catch (InvalidDataException error) when (error.Message.Contains("진출 방향", StringComparison.Ordinal)) { }

        var exclusiveUPlan = SignalExamples.ExclusiveUTurn();
        var exclusiveUApproach = exclusiveUPlan.Approaches.Single();
        var exclusiveUResult = SignalAnalysis.Calculate(exclusiveUPlan);
        SignalResult AnalyzeExclusiveU(SignalApproach approach) =>
            SignalAnalysis.Calculate(exclusiveUPlan with { Approaches = [approach] });
        var exclusiveU = ExclusiveU(exclusiveUResult);
        var separateLeft = exclusiveUResult.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Left);
        Check(exclusiveUResult.Volume == 545 && exclusiveU.Volume == 70 && exclusiveU.Lanes.SequenceEqual(new[] { 1 }) &&
            separateLeft.Volume == 175 && separateLeft.Lanes.SequenceEqual(new[] { 2 }), "유턴과 좌회전 전용차로의 실측 교통량 분리");
        Near(exclusiveU.Demand, 78, 1e-9, "유턴 전용 보정교통량");
        Near(exclusiveU.Green, 16.7, 1e-9, "유턴 전용 보호 좌회전 유효녹색");
        Near(exclusiveU.Capacity, 244.93333333333328, 1e-9, "유턴 전용 베타 용량");
        Near(separateLeft.Capacity, 349.9047619047618, 1e-9, "분리된 좌회전의 차로 위치별 환산 용량");
        Near(exclusiveU.Delay, 36.643202112337974, 1e-9, "유턴 전용 베타 평균접근지체");
        Near(exclusiveUResult.Delay, 38.08273655089966, 1e-8, "유턴 전용 베타 교차로 지체");
        var saturatedU = AnalyzeExclusiveU(exclusiveUApproach with { UTurn = new(400, 10) });
        Near(ExclusiveU(saturatedU).IncrementalDelay, 317.96407185628766, 1e-8, "유턴 전용 베타 과포화 증분지체");
        Near(saturatedU.Delay, 178.26172478777664, 1e-8, "유턴 과포화 시 베타 교차로 지체");
        var queuedU = AnalyzeExclusiveU(exclusiveUApproach with
        {
            Lanes = [exclusiveUApproach.Lanes[0] with { Queue = 20 }, .. exclusiveUApproach.Lanes.Skip(1)],
        });
        Near(ExclusiveU(queuedU).Delay, 109.47973611597513, 1e-8, "유턴 전용 베타 초기 대기행렬 지체");
        Near(queuedU.Delay, 47.350680518736034, 1e-8, "유턴 초기 대기행렬 베타 교차로 지체");
        var coordinatedU = AnalyzeExclusiveU(exclusiveUApproach with { GreenArrival = .6 });
        Near(ExclusiveU(coordinatedU).Delay, exclusiveU.Delay, 1e-9, "유턴 전용차로 지체는 직진 연동의 영향을 받지 않음");
        foreach (var invalid in new[]
        {
            exclusiveUApproach with { Lanes = [new(SignalTurn.UTurn), new(SignalTurn.Through)] },
            exclusiveUApproach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.UTurn), new(SignalTurn.Through)] },
            exclusiveUApproach with { Lanes = [new(SignalTurn.UTurn), new(SignalTurn.UTurn), .. exclusiveUApproach.Lanes.Skip(1)] },
        })
        {
            try
            {
                AnalyzeExclusiveU(invalid);
                throw new Exception("지원 범위 밖 유턴 전용차로 배치를 허용함");
            }
            catch (InvalidDataException) { }
        }
        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-exclusive-uturn.khcm26");
            SignalFiles.Write(native, exclusiveUPlan);
            var official = Path.Combine(args[0], "signal-exclusive-uturn-import.khcs");
            var spec = File.ReadAllText(Path.Combine(args[0], "signal-shared-uturn-import.khcs")).ReplaceLineEndings("\n")
                .Replace("공용차로 검증 입력", "전용차로 검증 입력")
                .Replace("유·좌 공용차로 · 공식 규격 검증", "유턴 전용차로 · 공식 규격 검증")
                .Replace("동향|2|1|0|1", "동향|3|1|0|1")
                .Replace("1|1|1|3|0|1|1|0|0|0|0|0|0\n1|2|4|3|0|0|0|1|0|0|0|0|0",
                    "1|1|0|3|0|1|0|0|0|0|0|0|0\n1|2|2|3|0|0|1|0|0|0|0|0|0\n1|3|4|3|0|0|0|1|0|0|0|0|0");
            File.WriteAllText(official, spec, new UTF8Encoding(true));
            foreach (var file in new[] { native, official })
            {
                var reopened = SignalFiles.Read(file);
                Check(reopened.Approaches[0].Lanes.SequenceEqual(exclusiveUApproach.Lanes) &&
                    reopened.Approaches[0].UTurn == exclusiveUApproach.UTurn, "유턴 전용차로와 유턴 교통량 다시 열기");
                Near(SignalAnalysis.Calculate(reopened).Delay, exclusiveUResult.Delay!.Value, 1e-9, "유턴 전용 파일 재계산");
            }
        }
        Console.WriteLine($"제8장 부록 C · 유턴 전용차로 용량 {exclusiveU.Capacity:F6} · 평균접근지체 {exclusiveU.Delay:F6} · 과포화 {ExclusiveU(saturatedU).Delay:F6} · 초기대기 {ExclusiveU(queuedU).Delay:F6} · 베타 대조 통과");
    }
    private static SignalLaneGroup ExclusiveU(SignalResult signalResult) =>
            signalResult.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.UTurn);
}
