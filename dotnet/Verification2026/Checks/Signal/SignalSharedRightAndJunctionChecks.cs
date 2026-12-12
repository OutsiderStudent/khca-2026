using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalSharedRightAndJunction(string[] args)
    {
        var sharedRightInput = SignalExamples.SharedRight();
        var sharedRight = SignalAnalysis.Calculate(sharedRightInput).Approaches[0].Groups[^1];
        Check(sharedRight.RightTurn?.ConditionLabel == "1" && sharedRight.Los == "FF" && sharedRight.Demand == 594 &&
            sharedRight.Volume == 530, "북향 직·우 공용차로 조건 1, 교통량과 LOS");
        Near(sharedRight.Capacity, 468.89311889166186, 1e-9, "북향 직·우 공용차로 공식 용량");
        Near(sharedRight.QueueDelay, 212.19781756221784, 1e-9, "북향 직·우 공용차로 공식 대기행렬지체");
        Near(sharedRight.IncrementalDelay, 126.64700928486138, 1e-9, "북향 직·우 공식 증분지체");
        Near(sharedRight.SharedDelay?.Through, 250.80130608061984, 1e-9, "북향 직진 공식 접근지체");
        Near(sharedRight.SharedDelay?.Right, 243.7, .05, "북향 우회전 편람 표 8-64 및 예제 1 접근지체");
        var splitRight = sharedRight.RightTurn!.Movements;
        Near(splitRight[0].Capacity, 264.99400746761734, 1e-9, "북향 녹색직진 용량");
        Near(splitRight[1].Demand, 26.894117647058806, 1e-9, "북향 선행 적색 실제 통과율");
        Near(splitRight[1].Capacity, splitRight[1].Demand, 1e-12, "대기행렬에 막히는 적색 우회전 용량 제한");
        Near(splitRight[2].Demand, 0, 1e-12, "북향 후행 적색 통과율");
        Near(splitRight[3].UniformDelay, 34.674064171123, 1e-9, "북향 녹색 우회전 공식 균일지체");

        var noQueueRight = sharedRightInput.Approaches[0] with { Lanes = [.. sharedRightInput.Approaches[0].Lanes.Select(l => l with { Queue = 0 })] };
        foreach (var (straight, label, capacity, greenDelay) in new[]
        {
            (48, "2-1", 619.083735909823, .6159596823306999),
            (70, "2-2", 554.0054779750362, 10.311377414594453),
        })
        {
            var demandVariant = SignalAnalysis.Calculate(sharedRightInput with
                { Approaches = [noQueueRight with { Through = new(straight) }] }).Approaches[0].Groups[^1];
            Check(demandVariant.RightTurn!.ConditionLabel == label, $"직·우 공용차로 조건 {label}");
            Near(demandVariant.Capacity, capacity, 1e-9, $"조건 {label} 공식 차로군 용량");
            Near(demandVariant.RightTurn.Movements[^1].UniformDelay, greenDelay, 1e-9, $"조건 {label} 공식 녹색 우회전 균일지체");
            Console.WriteLine($"직·우 조건 {label} · 용량 {demandVariant.Capacity:F6} · 이동류 지체 {string.Join("/", demandVariant.RightTurn.Movements.Select(m => m.UniformDelay.ToString("F6")))}");
        }

        var sparseThrough = SignalAnalysis.Calculate(sharedRightInput with { Approaches = [noQueueRight with { Through = new(35) }] })
            .Approaches[0].Groups[^1];
        Check(sparseThrough.RightTurn?.ConditionLabel == "3-1", "대기공간 0m에서도 녹색 이후 방해가 발생하는 조건");
        Near(sparseThrough.Capacity, 731.4, 1e-9, "대기공간 0m 조건 3-1 용량");

        var fourLeg = SignalExamples.ManualIntersection();
        var fullSignal = SignalAnalysis.Calculate(fourLeg);
        Check(fullSignal.Approaches.Count == 4 && fullSignal.Volume == 2820 && fullSignal.Los == "E", "편람 제8장 예제 1 전체 교차로");
        Near(fullSignal.Delay, 84.8, .11, "편람 예제 1 교차로 평균접근지체");
        var northFull = fullSignal.Approaches.Single(a => a.Direction == SignalDirection.Northbound);
        Near(northFull.Delay, 195.2, .05, "편람 예제 1 북향 접근로 지체");
        if (args.Length == 1)
        {
            SignalFiles.Write(Path.Combine(args[0], "signal-shared-right.khcm26"), sharedRightInput);
            SignalFiles.Write(Path.Combine(args[0], "signal-manual-full-1.khcm26"), fourLeg);
        }
        Console.WriteLine($"제8장 예제 1 전체 · {fullSignal.Volume}대/시 · {fullSignal.Delay:F6}초/대 · {fullSignal.Los} · 북향 직진 {sharedRight.SharedDelay!.Through:F6}, 우회전 {sharedRight.SharedDelay.Right:F6}");

        var storageSamples = new[]
        {
            (Subcondition: 1, ThroughCapacity: 284.61844197138316, Late: 82.042, Bypass: 4.318, GreenDemand: 50.8, TotalCapacity: 648.4697403285638),
            (Subcondition: 2, ThroughCapacity: 116.28806789815278, Late: 135.3, Bypass: 25.00545454545454, GreenDemand: 284.6545454545454, TotalCapacity: 956.56013252848),
            (Subcondition: 3, ThroughCapacity: 79.35505319148938, Late: 135.3, Bypass: 111.1, GreenDemand: 501.6, TotalCapacity: 1163.459175531915),
        };
        foreach (var item in storageSamples)
        {
            var data = SignalExamples.SharedRightStorage(item.Subcondition);
            var result = SignalAnalysis.Calculate(data).Approaches.Single().Groups[^1];
            var movements = result.RightTurn!.Movements;
            Check(result.RightTurn.ConditionLabel == $"3-{item.Subcondition}" && movements.Count == 5, "도류화 녹색 이동류 분류");
            Near(movements.Sum(m => m.Demand), result.Demand, 1e-8, "이동류 교통량 보존");
            Near(movements[0].Capacity, item.ThroughCapacity, 1e-8, $"3-{item.Subcondition} 공식 베타 직진 용량");
            Near(movements[2].Demand, item.Late, 1e-8, $"3-{item.Subcondition} 편람 후행 적색교통량");
            Near(movements[3].Demand, item.Bypass, 1e-8, $"3-{item.Subcondition} 편람 도류화 녹색교통량");
            Near(movements[4].Demand, item.GreenDemand, 1e-8, $"3-{item.Subcondition} 공식 베타 공용 녹색우회전 교통량");
            Near(result.Capacity, item.TotalCapacity, 1e-8, $"3-{item.Subcondition} 편람 차로 용량");
            Check(movements.All(m => double.IsFinite(m.UniformDelay) && m.UniformDelay >= 0), "조건 3 이동류 지체");
            if (args.Length == 1)
                SignalFiles.Write(Path.Combine(args[0], $"signal-shared-storage-3-{item.Subcondition}.khcm26"), data);
            Console.WriteLine($"제8장 직·우 조건 3-{item.Subcondition} · 도류화 녹색 {movements[3].Demand:F6} · 용량 {result.Capacity:F6} · 접근지체 {result.Delay:F6}");
        }
        var storageLimit = SignalExamples.SharedRightStorage();
        var longStorage = storageLimit.Approaches[0] with { RightTiming = new(20, 20, 70) };
        var singleShared = SignalAnalysis.Calculate(storageLimit with { Approaches = [longStorage] }).Approaches.Single();
        Check(singleShared.Groups.Count == 3 && singleShared.LaneAllocation!.Any(l => l.Auxiliary), "별도 직진 차로가 없는 경우에도 부가차로 분리");

        // Beta references use the input geometry for shared lanes and the manual's final geometry for reclassified lanes.
        foreach (var (storage, right, pure, shared, green, mode, betaCapacity, betaDelay) in new[]
        {
            (7, 600, 500d, 0d, 0d, "right", 2990.098765432, 32.53148000394359),
            (7, 300, 412.3, 175.4, 197.4, "shared", 2539.238313775, 36.40121106661268),
            (70, 300, 333.3, 333.3, 0d, "separate", 3626.265432099, 32.39499670785376),
            (0, 300, 428.2, 143.5, 237.3, "shared", 2489.760628056, 38.27231345742154),
            (14, 300, 399.6, 200.9, 165.6, "shared", 2579.234146907, 35.1849272144642),
            (35, 300, 370.2, 259.7, 92.1, "shared", 2673.842787130, 33.49514325659153),
        })
        {
            var data = SignalExamples.LaneAllocation(storage, right);
            var result = SignalAnalysis.Calculate(data);
            var approach = result.Approaches.Single();
            var lanes = approach.LaneAllocation!;
            Near(lanes[0].Through, pure, .15, "편람 직진 전용 2차로 배분");
            Near(lanes[1].Through, pure, .15, "편람 직진 전용 3차로 배분");
            Near(lanes[2].Through, shared, .15, "편람 직·우 4차로 직진 배분");
            Near(lanes[2].SharedGreenRight.GetValueOrDefault(), green, .15, "편람 직·우 4차로 녹색 우회전 배분");
            Near(lanes.Sum(l => l.Through), 1000, 1e-9, "직진 수요 보존");
            Near(lanes.Sum(l => l.Right), right, 1e-9, "우회전 수요 보존");
            Check(result.Volume == 1300 + right && approach.Groups.Sum(g => g.Volume) == result.Volume, "실측 교통량 보존");
            Near(approach.Capacity, betaCapacity, .0001, "베타 차로군 합산 용량");
            Near(result.Delay!.Value, betaDelay, .00001, "베타 교차로 평균접근지체");
            Check(result.Los == "C", "베타 서비스수준");
            if (mode == "shared")
            {
                var group = approach.Groups.Single(g => g.Turns == (SignalTurn.Through | SignalTurn.Right));
                Check(group.Lanes.SequenceEqual(new[] { 2, 3, 4 }), "편람 표 8-28 직진·공용차로군 통합");
                Near(group.Saturation, group.Demand / group.Capacity, 1e-9, "통합 포화도");
                var laneThrough = group.RightTurn!.Movements.Single(m => m.Turn == SignalTurn.Through);
                Near(laneThrough.Demand, lanes[2].Through, 1e-9, "배분 결과를 공용차로 용량·지체 산정에 적용");
            }
            else if (mode == "separate")
            {
                Check(lanes[2].Turns == SignalTurn.Through && lanes[3].Auxiliary && lanes[3].Right == right, "도류화 부가차로 우회전 전용 판정");
                Check(approach.Groups.Single(g => g.Turns == SignalTurn.Through).Lanes.SequenceEqual(new[] { 2, 3, 4 }), "기존 공용차로 직진 차로군에 포함");
            }
            else
            {
                Check(lanes[2].Turns == SignalTurn.Right && lanes[2].Right == right && lanes.Count == 3, "직진 평형 불성립 시 공용차로 우회전 전용 판정");
            }
            if (args.Length == 1)
            {
                var path = Path.Combine(args[0], $"signal-lane-allocation-{storage}m-{right}vph.khcm26");
                SignalFiles.Write(path, data);
                var reopened = SignalAnalysis.Calculate(SignalFiles.Read(path));
                Near(reopened.Delay!.Value, result.Delay!.Value, 1e-9, "배분 예제 저장·열기");
            }
            Console.WriteLine($"차로 수요 배분 · {storage}m/우회전 {right} · 직진 {lanes[0].Through:F3}/{lanes[1].Through:F3}/{lanes[2].Through:F3} · 공용 녹색 우회전 {lanes[2].SharedGreenRight:F3} · {mode} · 용량 {approach.Capacity:F4} · 지체 {result.Delay:F6} · {result.Los}");
        }
        var unequal = SignalExamples.LaneAllocation();
        var narrower = unequal.Approaches[0] with { Phf = .92, Through = new(930, 70),
            Lanes = [new(SignalTurn.Left), new(SignalTurn.Through, 2.7, 5), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right, Queue: 3)] };
        var uneven = SignalAnalysis.Calculate(unequal with { Approaches = [narrower] }).Approaches.Single();
        var split = uneven.LaneAllocation!;
        Near(split[0].Through / split[1].Through, 1 - .35 * .3, 1e-9, "차로폭 보정계수 반영");
        Near(split.Sum(l => l.Through), narrower.Through.Equivalent(.92), 1e-9, "PHF·중차량 반영 후 수요 보존");
        Check(uneven.Volume == 1600 && uneven.Groups.Any(g => g.Turns.HasFlag(SignalTurn.Right) && g.QueueDelay > 0), "초기대기행렬 및 실측 교통량");
        var noRightDemand = SignalAnalysis.Calculate(SignalExamples.LaneAllocation(70, 0)).Approaches.Single();
        Check(noRightDemand.Groups.All(g => !g.Turns.HasFlag(SignalTurn.Right)), "우회전 수요가 0이면 부가차로 분리 생략");
        Near(noRightDemand.LaneAllocation!.Sum(l => l.Through), 1000, 1e-9, "우회전 수요 0일 때 직진 수요 보존");


        foreach (var improved in new[] { false, true })
        {
            var model = SignalExamples.ManualMixedLanes(improved);
            var result = SignalAnalysis.Calculate(model);
            var approach = result.Approaches.Single();
            var lanes = approach.LaneAllocation!;
            var directions = approach.Directions!;
            Check(approach.Volume == 1582 && approach.Groups.Sum(g => g.Volume) == 1582, "예제 3 실측 교통량 보존");
            Near(lanes.Sum(l => l.Left), 397.8, 1e-7, "예제 3 좌회전 수요 보존");
            Near(lanes.Sum(l => l.Through), 1047, 1e-7, "예제 3 직진 수요 보존");
            Near(lanes.Sum(l => l.Right), 358, 1e-7, "예제 3 우회전 수요 보존");
            Near(directions.Sum(d => d.Capacity), approach.Capacity, 1e-7, "방향별 용량의 차로군 합계");
            Near(directions.Sum(d => d.Delay.GetValueOrDefault() * d.Demand) / approach.Demand,
                approach.Delay!.Value, 1e-7, "방향별 지체의 접근로 수요 가중평균");
            if (improved)
            {
                Check(approach.Groups.Single().Turns == (SignalTurn.Left | SignalTurn.Through | SignalTurn.Right), "예제 3 좌·직·우 통합 차로군");
                Near(lanes[0].Left, 373.6, .08, "예제 3 1차로 좌회전");
                Near(lanes[1].Left, 24.2, .08, "예제 3 2차로 좌회전");
                Near(lanes[1].Through, 368.1, .08, "예제 3 2차로 직진");
                Near(lanes[2].Through, 392.3, .08, "예제 3 3차로 직진");
                Near(lanes[3].Through, 286.6, .08, "예제 3 4차로 직진");
                Near(lanes[3].SharedGreenRight, 88.1, .08, "예제 3 4차로 녹색 우회전");
                Near(approach.Capacity, 2135.3, .2, "예제 3 개선안 용량");
                Near(approach.Delay, 38.1, .05, "예제 3 개선안 지체");
                Near(approach.Capacity, 2135.2779997064026, .0001, "예제 3 개선안 베타 용량");
                Near(approach.Delay, 38.126781414949164, .00001, "예제 3 개선안 베타 지체");
                Near(directions[0].Delay, 44.318515337101516, .00001, "예제 3 개선안 베타 좌회전 지체");
                Near(directions[1].Delay, 43.91166585755094, .00001, "예제 3 개선안 베타 직진 지체");
                Check(approach.Los == "C", "예제 3 개선안 서비스수준");
            }
            else
            {
                Check(approach.Groups.Count == 3 && lanes[1].Turns == SignalTurn.Through, "예제 3 기존안 좌·직 차로의 직진 전용 재분류");
                Near(lanes[1].Through, 523.5, 1e-8, "예제 3 기존안 직진 배분");
                Near(approach.Capacity, 2448.6, .2, "예제 3 기존안 용량");
                Near(approach.Delay, 71.1, .05, "예제 3 기존안 지체");
                Near(approach.Delay, 71.14274251426082, .00001, "예제 3 기존안 베타 지체");
                Check(approach.Los == "E", "예제 3 기존안 서비스수준");
            }
            if (args.Length == 1)
            {
                var path = Path.Combine(args[0], improved ? "signal-mixed-lanes-improved.khcm26" : "signal-mixed-lanes-existing.khcm26");
                SignalFiles.Write(path, model);
                Near(SignalAnalysis.Calculate(SignalFiles.Read(path)).Delay, approach.Delay!.Value, 1e-9, "예제 3 저장 및 재열기");
            }
            Console.WriteLine($"제8장 예제 3 · {(improved ? "개선" : "기존")} · 교통량 {approach.Volume}대/시 · 용량 {approach.Capacity:F5} · 지체 {approach.Delay:F5} · {approach.Los}");
        }


        var table20 = SignalExamples.ManualMixedLanes(false);
        foreach (var (left, expectedTurns, sharedLeft, sharedThrough) in new[]
        {
            (200, SignalTurn.Through, 0d, 233.3),
            (400, SignalTurn.Left | SignalTurn.Through, 134.9, 143.3),
            (700, SignalTurn.Left, 358.5, 0d),
        })
        {
            var approach = table20.Approaches[0] with { Left = new(left), Through = new(700), Right = new(200),
                Lanes = [.. table20.Approaches[0].Lanes.Take(3), new(SignalTurn.Through), new(SignalTurn.Right)] };
            var staged = table20 with { Approaches = [approach] };
            var results = SignalAnalysis.Calculate(staged).Approaches[0];
            var shared = results.LaneAllocation![1];
            Check(shared.Turns == expectedTurns, "표 8-20·8-21 좌·직 공용차로 실질적 이용 방향");
            Near(shared.Left, sharedLeft, .08, "표 8-20·8-21 좌회전 배분");
            Near(shared.Through, sharedThrough, .08, "표 8-20·8-21 직진 배분");
        }
        var mixedBase = SignalExamples.ManualMixedLanes();
        var mixedApproach = mixedBase.Approaches[0] with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Left | SignalTurn.Through, 2.8, 4),
            new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right, Queue: 3)], GreenArrival = .35 };
        var mixedAdjusted = SignalAnalysis.Calculate(mixedBase with { Approaches = [mixedApproach] }).Approaches.Single();
        Check(mixedAdjusted.Groups.Single().QueueDelay > 0 && mixedAdjusted.Groups.Single().ProgressionFactor > 0 &&
            mixedAdjusted.Groups.Single().ProgressionFactor < 1, "복합 차로군 폭·초기 대기행렬·연동 보정");
        var noThroughMixed = SignalAnalysis.Calculate(mixedBase with { Approaches = [mixedApproach with { Through = new() }] }).Approaches.Single();
        Check(noThroughMixed.LaneAllocation!.All(l => l.Through == 0) && noThroughMixed.Volume == 667 &&
            double.IsFinite(noThroughMixed.Delay!.Value), "직진 수요가 0인 복합 차로군");

        if (args.Length == 1)
        {
            var importedPath = Path.Combine(args[0], "signal-mixed-lanes-import.khcs");
            File.WriteAllText(importedPath, """
                [2026KHCS-SignalIntersection-v1]
                # 편람 예제 3을 공식 베타 저장 규격으로 구성한 검증 입력
                [Intersection]
                IntersectionName|편람 예제 3 · 북향 개선안 · 35m 부가차로
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|북향||북향|5|1|1|1|0|0|0|35|0|0|6|0|0|0|0|0|0|0|0|1|20|70|1|0|1|3|3|2|1|0|1
                [Lanes]
                1|1|2|3|0|0|1|0|0|0|0|0|0
                1|2|3|3|0|0|1|1|0|0|0|0|0
                1|3|4|3|0|0|0|1|0|0|0|0|0
                1|4|4|3|0|0|0|1|0|0|0|0|0
                1|5|6|3|1|0|0|0|1|0|0|0|35
                [Volumes]
                1|0|0|0|306|51|0|750|165|0|250|60|0
                [Phases]
                1|22|3|0|좌직 동시
                2|72|3|0|대향 신호
                [PhaseMovements]
                1|1|0|1|1|1|0|0|Protected
                [PhaseSegments]
                0|0|0|22|1:12||0
                0|1|1|3|1:2||0
                1|0|0|45|1:1||0
                1|1|0|20|1:1|1|0
                1|2|0|7|1:1||0
                1|3|1|3|1:1||0
                """, new UTF8Encoding(true));
            var imported = SignalFiles.Read(importedPath);
            Check(imported.Approaches.Single().Lanes.Count == 4 && imported.Approaches[0].RightTiming?.StorageMetres == 35,
                "공식 규격에서 좌·직과 직·우 및 부가차로 가져오기");
            Near(SignalAnalysis.Calculate(imported).Delay, SignalAnalysis.Calculate(mixedBase).Delay!.Value, 1e-9, "복합 차로군 공식 규격 재계산");
        }

        var baseMixedApproach = mixedBase.Approaches.Single();
        var unblockedMixed = SignalAnalysis.Calculate(mixedBase with
            { Approaches = [baseMixedApproach with { RightTiming = new(70, 20, 105) }] }).Approaches.Single();
        Check(unblockedMixed.LaneAllocation is { Count: > 3 } unblockedLanes &&
            unblockedLanes.Last().Auxiliary && unblockedLanes[3].Turns == SignalTurn.Through &&
            unblockedMixed.Groups.Any(g => g.Turns == SignalTurn.Right), "복합차로의 긴 대기공간에서 우회전 부가차로 분리");
        var fullRightMixed = SignalAnalysis.Calculate(mixedBase with
            { Approaches = [baseMixedApproach with { Right = new(2500), RightTiming = new(70, 20, 7) }] }).Approaches.Single();
        Check(fullRightMixed.LaneAllocation![3].Turns == SignalTurn.Right && fullRightMixed.LaneAllocation[3].Right == 2500 &&
            fullRightMixed.Groups.Any(g => g.Turns == SignalTurn.Right), "복합차로에서 우회전 수요가 높을 때 공용차로 전용 판정");

        var dedicated = SignalExamples.DedicatedRight();
        var dedicatedApproach = dedicated.Approaches.Single();
        SignalLaneGroup RightGroup(SignalInput data) => SignalAnalysis.Calculate(data).Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Right);
        var rightSignal = RightGroup(dedicated);
        Check(rightSignal.RightTurn is { Dedicated: true, Movements.Count: 1 } && rightSignal.Volume == 180, "전용신호는 한 개 녹색 이동류");
        Near(rightSignal.Green, 19.7, 1e-9, "전용신호 유효녹색");
        Near(rightSignal.Capacity, 361.16666666666674, 1e-9, "전용신호 편람 및 베타 용량");
        Near(rightSignal.UniformDelay, 35.75049899193549, 1e-9, "전체 적색과 주기 적용 균일지체");
        Near(rightSignal.Delay, 39.68018272279528, 1e-9, "전용신호 포화 미만 접근지체");
        var overloaded = RightGroup(dedicated with { Approaches = [dedicatedApproach with { Right = new(500) }] });
        Near(overloaded.Delay, 220.3830734187018, 1e-9, "전용신호 과포화 접근지체");
        var dedicatedQueued = RightGroup(dedicated with
            { Approaches = [dedicatedApproach with { Lanes = [new(SignalTurn.Through), new(SignalTurn.Right, Queue: 12)] }] });
        Check(dedicatedQueued.QueueDelay > 0 && dedicatedQueued.Delay > rightSignal.Delay, "전용신호 초기대기행렬");
        var dedicatedOptimized = SignalAnalysis.Optimize(dedicated);
        Near(dedicatedOptimized.Input.Cycle, dedicated.Cycle, 1e-9, "전용신호 최적화 주기 보존");
        Check(dedicatedOptimized.Candidate.Delay < dedicatedOptimized.Original.Delay &&
            dedicatedOptimized.Input.Stages[1].For(dedicatedApproach.Direction) == SignalTurn.Right,
            "전용신호 최적화의 허용방향 유지");
        var rightAlone = dedicated with
        {
            Approaches = [dedicatedApproach with { Through = new(), Lanes = [new(SignalTurn.Right)] }],
            Stages = [dedicated.Stages[0] with { Permissions = [] }, dedicated.Stages[1], dedicated.Stages[2]],
        };
        Near(RightGroup(rightAlone).Capacity, rightSignal.Capacity, 1e-9, "직진이 없는 접근로의 전용신호 용량");
        var eastbound = new SignalApproach { Direction = SignalDirection.Eastbound, Lanes = [new(SignalTurn.Through)], Through = new(300) };
        var southbound = eastbound with { Direction = SignalDirection.Southbound };
        SignalInput WithOtherDuringRight(SignalApproach other, SignalTurn turns) => dedicated with
        {
            Approaches = [dedicatedApproach, other],
            Stages = [dedicated.Stages[0], dedicated.Stages[1] with
                { Permissions = [.. dedicated.Stages[1].Permissions, new(other.Direction, turns)] }, dedicated.Stages[2]],
        };
        Check(SignalAnalysis.Calculate(WithOtherDuringRight(southbound, SignalTurn.Through)).Approaches.Count == 2,
            "진출 방향이 다른 전용 우회전과 직진의 동시 운영");
        var oppositeLeft = southbound with { Lanes = [new(SignalTurn.Left)], Left = new(200), Through = new() };
        foreach (var invalid in new[]
        {
            WithOtherDuringRight(eastbound, SignalTurn.Through),
            WithOtherDuringRight(oppositeLeft, SignalTurn.Left),
            dedicated with { Approaches = [dedicatedApproach with { DedicatedRightSignal = false }] },
            dedicated with { Approaches = [dedicatedApproach with { RightTiming = new(65, 10) }] },
            dedicated with { Approaches = [dedicatedApproach with { Lanes = [new(SignalTurn.Through | SignalTurn.Right)] }] },
            dedicated with { Stages = [dedicated.Stages[0], dedicated.Stages[1] with { Permissions = [] }, dedicated.Stages[2]] },
            dedicated with { Stages =
                [dedicated.Stages[0], dedicated.Stages[1], dedicated.Stages[2], dedicated.Stages[1] with { Green = .2, MinimumGreen = 0 }] },
        })
        {
            try
            {
                SignalAnalysis.Calculate(invalid);
                throw new Exception("상충·누락되거나 지원 범위를 벗어나는 우회전 전용신호 구성 허용");
            }
            catch (InvalidDataException) { }
        }

        if (args.Length == 1)
        {
            var native = Path.Combine(args[0], "signal-dedicated-right.khcm26");
            SignalFiles.Write(native, dedicated);
            SignalFiles.Write(Path.Combine(args[0], "signal-dedicated-right-oversaturated.khcm26"),
                dedicated with { Name = "우회전 전용신호 · 과포화 검증", Approaches = [dedicatedApproach with { Right = new(500) }] });
            Near(RightGroup(SignalFiles.Read(native)).Delay, rightSignal.Delay, 1e-9, "전용신호 저장 및 다시 열기");
            var official = Path.Combine(args[0], "signal-dedicated-right-import.khcs");
            var fixture = """
                [2026KHCS-SignalIntersection-v1]
                # 우회전이 허용되는 현시를 별도로 지정한 공식 규격 검증 입력
                [Intersection]
                IntersectionName|우회전 전용신호 · 공식 규격 검증
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|북향||북향|2|1|0|1|0|0|0|0|0|0|6|0|0|0|0|0|0|0|0|0|0|-1|0|1|2|2|2|0|2|0|0|1|0|0|0|0|20|0|1
                [Lanes]
                1|1|4|3|0|0|0|1|0|0|0|0|0
                1|2|6|3|0|0|0|0|1|0|0|0|0
                [Volumes]
                1|0|0|0|0|0|0|450|0|0|180|0|0
                [Phases]
                1|35|3|0|직진
                2|20|3|0|우회전
                3|36|3|0|대향 신호
                [PhaseMovements]
                1|1|0|0|1|0|0|0|
                2|1|0|0|0|1|0|0|
                [PhaseSegments]
                0|0|0|35|1:4||0
                0|1|1|3|1:2||0
                1|0|0|20|1:1||0
                1|1|1|3|1:1||0
                2|0|0|36|1:1||0
                2|1|1|3|1:1||0
                [SegmentMovements]
                *|1
                0|0|1|0|T|
                1|0|1|0|R|
                [Movements]
                1|0|T|1|450|0|1||
                1|0|R|1|180|0|2||RightTurnSignal
                """;
            File.WriteAllText(official, fixture, new UTF8Encoding(true));
            var importedDedicated = SignalFiles.Read(official);
            Check(importedDedicated.Approaches.Single().DedicatedRightSignal &&
                importedDedicated.Stages[1].For(dedicatedApproach.Direction) == SignalTurn.Right, "공식 규격의 전용신호 현시 가져오기");
            Near(RightGroup(importedDedicated).Delay, rightSignal.Delay, 1e-9, "전용신호 공식 규격 파일 재계산");
            var distinctFile = Path.Combine(args[0], "signal-dedicated-right-distinct.tmp.khcs");
            try
            {
                File.WriteAllText(distinctFile, fixture.Replace("|20|0|1", "|21|0|1"), new UTF8Encoding(true));
                var distinctDurations = SignalFiles.Read(distinctFile);
                Check(distinctDurations.Approaches.Single().KhcsRightSignalGreen == 21 && distinctDurations.Stages[1].Green == 20,
                    "접근로 우회전 녹색과 현시 녹색을 각각 보존");
            }
            finally { File.Delete(distinctFile); }
        }
        Console.WriteLine($"제8장 우회전 전용신호 · 유효 녹색 {rightSignal.Green:F1}초 · 용량 {rightSignal.Capacity:F6} · 지체 {rightSignal.Delay:F6}초/대 · 과포화 {overloaded.Delay:F6}초/대");

        var permissive = SignalExamples.PermissiveLeft();
        var yieldResult = SignalAnalysis.Calculate(permissive);
        var yielding = yieldResult.Approaches[0];
        var yieldDetails = yielding.PermissiveLeft!;
        var yieldGroup = yielding.Groups.Single(g => g.Turns == SignalTurn.Left);
        Check(yieldResult.Volume == 640 && yieldGroup.Volume == 140 && yieldResult.Los == "C", "비보호 좌회전 실측 수요와 서비스수준");
        Near(yieldDetails.OpposingDemand, 290, 1e-9, "비보호 좌회전 대향 보정교통량");
        Near(yieldDetails.QueueClearance, 11.12931937172775, 1e-9, "편람 표 8-12 대향 대기행렬 해소시간");
        Near(yieldDetails.EffectiveGreen, 15.87068062827225, 1e-9, "편람 예제 2의 비보호 이동류 유효녹색 및 베타");
        Near(yieldDetails.SaturationFlow, 1133.5053380324414, 1e-9, "편람 식 8-18 대향 차두간격");
        Near(yieldGroup.Capacity, 179.89501210354658, 1e-9, "편람 예제 2의 비보호 이동류 및 베타 용량");
        Near(yieldGroup.Delay, 63.40503713677075, 1e-8, "베타 비보호 좌회전 지체");
        Near(yieldResult.Delay, 39.24366366165256, 1e-8, "베타 평균 교차로 지체");

        var samePlanOpposite = permissive.Approaches[1];
        SignalApproachResult PermissiveOpposing(SignalApproach opposite) =>
            SignalAnalysis.Calculate(permissive with { Approaches = [permissive.Approaches[0], opposite] }).Approaches[0];
        var twoOpposing = PermissiveOpposing(samePlanOpposite with { Lanes = [new(SignalTurn.Through), new(SignalTurn.Through)] }).PermissiveLeft!;
        Check(twoOpposing.OpposingLanes == 2 && twoOpposing.CriticalGap == 4.9 && twoOpposing.QueueClearance < yieldDetails.QueueClearance,
            "대향 2차로의 임계간격 및 대기행렬");
        var noOpposingFlow = PermissiveOpposing(samePlanOpposite with { Through = new() }).PermissiveLeft!;
        Near(noOpposingFlow.SaturationFlow, 2200 / 1.53, 1e-9, "대향 수요 0일 때의 직진환산계수");
        Near(noOpposingFlow.EffectiveGreen, 27, 1e-9, "대향 수요 0일 때의 유효녹색");
        var queuedOpposing = PermissiveOpposing(samePlanOpposite with { Lanes = [new(SignalTurn.Through, Queue: 3)] }).PermissiveLeft!;
        Near(queuedOpposing.QueueClearance - yieldDetails.QueueClearance, 3 * 3600d / (2200 - 290), 1e-9, "대향 초기대기행렬이 해소시간에 추가");
        var blockedLeft = SignalAnalysis.Calculate(SignalExamples.PermissiveLeft(900));
        Check(blockedLeft.Approaches[0].PermissiveLeft is { EffectiveGreen: 0, Capacity: 0 } &&
            blockedLeft.Approaches[0].Groups[0].Los == "FF" && double.IsPositiveInfinity(blockedLeft.Delay!.Value),
            "대향 대기행렬 미해소 시 용량 0 및 처리 불가");
        var own = permissive.Approaches[0];
        var revised = permissive.Stages.ToArray();
        revised[1] = revised[1] with { Permissions = [new(own.Direction, SignalTurn.Left)] };
        foreach (var invalid in new[]
        {
            permissive with { Approaches = [own with { PermissiveLeft = false }, samePlanOpposite] },
            permissive with { Approaches = [own with { Lanes = [new(SignalTurn.Left | SignalTurn.Through)] }, samePlanOpposite] },
            permissive with { Approaches = [own], Stages = [permissive.Stages[0] with { Permissions = [permissive.Stages[0].Permissions[0]] }, permissive.Stages[1]] },
            permissive with { Stages = revised },
        })
        {
            try
            {
                SignalAnalysis.Calculate(invalid);
                throw new Exception("지원 범위를 벗어나는 비보호 좌회전 현시·차로 허용");
            }
            catch (InvalidDataException) { }
        }
        if (args.Length == 1)
        {
            var nativeLeft = Path.Combine(args[0], "signal-permissive-left.khcm26");
            SignalFiles.Write(nativeLeft, permissive);
            SignalFiles.Write(Path.Combine(args[0], "signal-permissive-left-blocked.khcm26"), SignalExamples.PermissiveLeft(900));
            Near(SignalAnalysis.Calculate(SignalFiles.Read(nativeLeft)).Delay, yieldResult.Delay!.Value, 1e-9, "비보호 좌회전 저장 및 다시 열기");
            var officialLeft = Path.Combine(args[0], "signal-permissive-left-import.khcs");
            File.WriteAllText(officialLeft, """
                [2026KHCS-SignalIntersection-v1]
                # 단독 비보호 좌회전의 공식 저장 규격 검증 입력
                [Intersection]
                IntersectionName|비보호 좌회전 · 공식 규격 검증
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|서향||서향|2|1|0|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|0|1|0|-1|0|0|0|1|1|1|0
                2|동향||동향|1|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|0|0|0|0|-1|0|0|0|1|1|0|0
                [Lanes]
                1|1|2|3|0|0|1|0|0|0|0|0|0
                1|2|4|3|0|0|0|1|0|0|0|0|0
                2|1|4|3|0|0|0|1|0|0|0|0|0
                [Volumes]
                1|0|0|0|140|0|0|200|50|0|0|0|0
                2|0|0|0|0|0|0|200|50|0|0|0|0
                [Phases]
                1|27|3|0|양방향 직진 및 서향 비보호 좌회전
                2|67|3|0|교차 방향
                [PhaseMovements]
                1|1|0|1|1|0|0|0|Permissive
                1|2|0|0|1|0|0|0|
                [PhaseSegments]
                0|0|0|27|1:4;2:4||0
                0|1|1|3|1:2;2:2||0
                1|0|0|67|1:1;2:1||0
                1|1|1|3|1:1;2:1||0
                [SegmentMovements]
                *|1
                0|0|1|0|L|Permissive
                0|0|1|0|T|
                0|0|2|0|T|
                [Movements]
                1|0|L|1|140|0|1|Permissive|
                1|0|T|1|200|50|1||
                2|0|T|1|200|50|1||
                """, new UTF8Encoding(true));
            var imported = SignalFiles.Read(officialLeft);
            Check(imported.Approaches[0].PermissiveLeft, "공식 규격 비보호 통행 설정 가져오기");
            Near(SignalAnalysis.Calculate(imported).Delay, yieldResult.Delay!.Value, 1e-9, "비보호 공식 규격 재계산");
        }
        Console.WriteLine($"제8장 비보호 좌회전 · 대향 {yieldDetails.OpposingDemand:F1} pcph · 유효녹색 {yieldDetails.EffectiveGreen:F6}초 · 용량 {yieldGroup.Capacity:F6} · 접근지체 {yieldGroup.Delay:F6}초/대 · 베타 대조 통과");

        var combinedPlan = SignalExamples.ManualCombinedLeft();
        var combinedResult = SignalAnalysis.Calculate(combinedPlan);
        var combinedWest = combinedResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
        var combinedLeft = combinedWest.PermissiveLeft!.Combined!;
        var combinedGroup = combinedWest.Groups.Single(g => g.Turns == SignalTurn.Left);
        Check(combinedResult.Volume == 1500 && combinedWest.Volume == 750 && combinedGroup.Volume == 250,
            "겸용 좌회전 실측 교통량 보존");
        Near(combinedLeft.Protected.AnalysisCycle, 72, 1e-9, "편람 예제 2 보호 분석주기");
        Near(combinedLeft.Permissive.AnalysisCycle, 28, 1e-9, "편람 예제 2 비보호 분석주기");
        Near(combinedLeft.Protected.Capacity, 340.1851851851851, 1e-9, "편람·베타 보호 용량");
        Near(combinedLeft.Permissive.Capacity, 179.89501210354658, 1e-9, "편람·베타 비보호 용량");
        Near(combinedLeft.Protected.Demand, 208.8, 1e-9, "편람·베타 보호 수요 배분");
        Near(combinedLeft.Permissive.Demand, 81.2, 1e-9, "편람·베타 비보호 수요 배분");
        Near(combinedLeft.Protected.UniformDelay, 24.76193525781453, 1e-9, "편람·베타 보호 균일지체");
        Near(combinedLeft.Permissive.UniformDelay, 3.5303728147034183, 1e-9, "편람·베타 비보호 균일지체");
        Near(combinedGroup.Capacity, 520.0801972887317, 1e-9, "겸용 좌회전 차로군 합산 용량");
        Near(combinedGroup.Delay, 22.764021061329416, 1e-8, "베타 겸용 좌회전 평균접근지체");
        Near(combinedWest.Delay, 20.9, .1, "편람 예제 2 서향 접근로 평균지체");
        Near(combinedResult.Delay, 27.380715654994297, 1e-8, "공식 베타 동향·서향 부분 모델");

        var westPlan = combinedPlan.Approaches.Single(a => a.CombinedLeft);
        var eastPlan = combinedPlan.Approaches.Single(a => !a.CombinedLeft);
        var noGapWest = SignalAnalysis.Calculate(combinedPlan with { Approaches = [westPlan, eastPlan with { Through = new(990) }] })
            .Approaches[0];
        Check(noGapWest.PermissiveLeft?.Combined?.Permissive is { Capacity: 0, Demand: 0 } &&
            noGapWest.PermissiveLeft.Combined.Protected.Demand == 290 && double.IsFinite(noGapWest.Delay!.Value),
            "비보호 용량이 0일 때 보호 좌회전으로 수요 이월");
        var capped = SignalAnalysis.Calculate(combinedPlan with { Approaches = [westPlan with { Left = new(900) }, eastPlan] })
            .Approaches[0].PermissiveLeft!.Combined!;
        Near(capped.Permissive.Demand, capped.Permissive.Capacity, 1e-9, "비보호 배정은 용량 이내");
        Near(capped.Protected.Demand + capped.Permissive.Demand, 900, 1e-9, "과포화 수요 보존");
        foreach (var badCombined in new[]
        {
            combinedPlan with { Stages = [combinedPlan.Stages[0], new() { Green = 5 }, combinedPlan.Stages[1], combinedPlan.Stages[2]] },
            combinedPlan with { Approaches = [westPlan with { GreenArrival = .4 }, eastPlan] },
            combinedPlan with { Approaches = [westPlan with { PermissiveLeft = true }, eastPlan] },
        })
        {
            try
            {
                SignalAnalysis.Calculate(badCombined);
                throw new Exception("지원 범위가 다른 겸용 좌회전 설정을 허용함");
            }
            catch (InvalidDataException) { }
        }

        if (args.Length == 1)
        {
            var nativeCombined = Path.Combine(args[0], "signal-combined-left.khcm26");
            SignalFiles.Write(nativeCombined, combinedPlan);
            Near(SignalAnalysis.Calculate(SignalFiles.Read(nativeCombined)).Delay, combinedResult.Delay!.Value, 1e-9,
                "겸용 좌회전 저장 및 다시 열기");
            var combinedFile = Path.Combine(args[0], "signal-combined-left-import.khcs");
            File.WriteAllText(combinedFile, """
                [2026KHCS-SignalIntersection-v1]
                # 편람 예제 2 동향·서향을 공식 규격으로 구성한 검증 입력
                [Intersection]
                IntersectionName|편람 예제 2 · 보호·비보호 겸용 좌회전
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|서향||서향|3|1|1|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|0|1|20|50|1|0|2|2|1|3|1
                2|동향||동향|3|1|1|1|0|0|0|0|0|0|9|0|0|0|0|0|0|0|0|1|20|75|1|0|2|2|1|2|1
                [Lanes]
                1|1|2|3|0|0|1|0|0|0|0|0|0
                1|2|4|3|0|0|0|1|0|0|0|0|0
                1|3|6|3|0|0|0|0|1|0|0|0|0
                2|1|2|3|0|0|1|0|0|0|0|0|0
                2|2|4|3|0|0|0|1|0|0|0|0|0
                2|3|6|3|0|0|0|0|1|0|0|0|0
                [Volumes]
                1|0|0|0|200|50|0|200|50|0|200|50|0
                2|0|0|0|200|50|0|200|50|0|200|50|0
                [Phases]
                1|17|3|0|선행 보호 좌회전
                2|27|3|0|양방향 직진 및 서향 비보호 좌회전
                3|47|3|0|교차 방향
                [PhaseMovements]
                1|1|0|1|0|0|0|0|Protected
                1|2|0|1|0|0|0|0|Protected
                2|1|0|1|1|1|0|0|Permissive
                2|2|0|0|1|1|0|0|
                [PhaseSegments]
                0|0|0|17|1:8;2:8||0
                0|1|1|3|1:2;2:2||0
                1|0|0|27|1:4;2:4||0
                1|1|1|3|1:2;2:2||0
                2|0|0|20|1:1;2:1|1|0
                2|1|0|5|1:1;2:1||0
                2|2|0|20|1:1;2:1|2|0
                2|3|0|2|1:1;2:1||0
                2|4|1|3|1:1;2:1||0
                [SegmentMovements]
                *|1
                0|0|1|0|L|Protected
                0|0|2|0|L|Protected
                1|0|1|0|L|Permissive
                1|0|1|0|T|
                1|0|2|0|T|
                [Movements]
                1|0|L|1|200|50|1|ProtectedPermissive|
                1|0|T|1|200|50|2||
                1|0|R|1|200|50|0||RTOR
                2|0|L|1|200|50|1|Protected|
                2|0|T|1|200|50|2||
                2|0|R|1|200|50|0||RTOR
                """, new UTF8Encoding(true));
            var imported = SignalFiles.Read(combinedFile);
            Check(imported.Approaches.Single(a => a.Direction == SignalDirection.Westbound).CombinedLeft,
                "공식 규격 겸용 좌회전의 두 이동류 가져오기");
            Near(SignalAnalysis.Calculate(imported).Delay, combinedResult.Delay!.Value, 1e-9, "공식 파일 겸용 좌회전 재계산");
        }
        Console.WriteLine($"제8장 예제 2 서향 겸용 좌회전 · 용량 {combinedGroup.Capacity:F6} · 지체 {combinedGroup.Delay:F6} · 서향 {combinedWest.Delay:F6} · 동서향 {combinedResult.Delay:F6}");
        var fullCombinedInput = SignalExamples.ManualCombinedLeft(true);
        var fullCombined = SignalAnalysis.Calculate(fullCombinedInput);
        Check(fullCombined.Approaches.Count == 4 && fullCombined.Volume == 3760 && fullCombined.Los == "C",
            "편람 예제 2 네갈래 교차로 실측 교통량 및 서비스수준");
        Near(fullCombined.Delay, 30.4, .12, "편람 예제 2 네갈래 교차로 평균지체");
        Near(fullCombined.Delay, 30.398352770593643, 1e-8, "편람 예제 2 네갈래 교차로 베타 평균지체");
        if (args.Length == 1)
            SignalFiles.Write(Path.Combine(args[0], "signal-combined-left-full.khcm26"), fullCombinedInput);
        Console.WriteLine($"제8장 예제 2 네갈래 교차로 · {fullCombined.Volume}대/시 · {fullCombined.Delay:F6}초/대 · {fullCombined.Los}");

        var manualExampleFiles = Directory.CreateTempSubdirectory("khcm26-chapter8-examples-");
        try
        {
            var examples = new List<(string File, SignalInput Input, SignalResult Expected)>
            {
                ("example-1.khcs", fourLeg, fullSignal), ("example-2.khcs", fullCombinedInput, fullCombined),
            };
            foreach (var improved in new[] { false, true })
            {
                // Example 3 changes the northbound approach in Example 2, where its pedestrian green starts at second 20.
                var northCase = SignalExamples.ManualMixedLanes(improved);
                var changedNorth = northCase.Approaches.Single();
                var scenario = fullCombinedInput with
                {
                    Name = northCase.Name,
                    Approaches = fullCombinedInput.Approaches.Select(approach => approach.Direction == changedNorth.Direction
                        ? changedNorth with { RightTiming = changedNorth.RightTiming! with { PedestrianGreenStart = approach.RightTiming!.PedestrianGreenStart } }
                        : approach).ToArray(),
                };
                var calculated = SignalAnalysis.Calculate(scenario);
                var northResult = calculated.Approaches.Single(approach => approach.Direction == changedNorth.Direction);
                Check(calculated.Volume == 4212 && calculated.Los == "C", "예제 3 예제 2 신호조건과 교통량을 결합한 전체 교차로");
                Near(northResult.Delay, improved ? 38.1 : 71.1, .05, "예제 3 전체 파일의 북향 지체");
                Near(calculated.Delay, improved ? 32.63324804131465 : 44.94933286700457, 1e-8, "예제 3 전체 교차로 지체");
                Near(SignalAnalysis.Calculate(SignalExamples.ManualExample3(improved)).Delay, calculated.Delay!.Value, 1e-12, "화면 편람 예제 3 목록과 같은 입력");
                examples.Add((improved ? "improved.khcs" : "existing.khcs", scenario, calculated));
            }

            var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalManualExamples");
            var betaSummary = File.ReadLines(Path.Combine(fixtures, "beta-summary.csv")).Skip(1)
                .Select(line => line.Split(',')).ToDictionary(row => row[0]);
            foreach (var (file, input, expected) in examples)
            {
                var project = Path.Combine(manualExampleFiles.FullName, "manual.khcm26");
                var exchange = Path.ChangeExtension(project, "khcs");
                SignalFiles.Write(project, input);
                var restored = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, restored);
                var restoredExchange = SignalFiles.Read(exchange);
                foreach (var reopened in new[] { restored, restoredExchange })
                {
                    var actual = SignalAnalysis.Calculate(reopened);
                    Check(actual.Los == expected.Los && actual.Volume == expected.Volume, input.Name + " 교통량·서비스수준 유지");
                    Near(actual.Cycle, expected.Cycle, 1e-9, input.Name + " 주기 보존");
                    Near(actual.Delay, expected.Delay!.Value, 1e-9, input.Name + " 저장·재열기 후 편람 지체");
                    foreach (var approach in expected.Approaches)
                    {
                        var restoredApproach = actual.Approaches.Single(item => item.Direction == approach.Direction);
                        Near(restoredApproach.Delay, approach.Delay!.Value, 1e-9, input.Name + " 접근로 지체 보존");
                        Near(restoredApproach.Capacity, approach.Capacity, 1e-9, input.Name + " 접근로 용량 보존");
                    }
                }
                var reference = betaSummary[file];
                foreach (var exampleBetaInput in new[] { restoredExchange, SignalFiles.Read(Path.Combine(fixtures, "beta", file)) })
                {
                    var beta = SignalAnalysis.CalculateKhcsBetaComparison(exampleBetaInput);
                    Check(beta.Los == reference[3], input.Name + " KHCS 서비스수준");
                    Near(beta.Cycle, double.Parse(reference[1], System.Globalization.CultureInfo.InvariantCulture), 1e-9, input.Name + " KHCS 주기");
                    Near(beta.Delay, double.Parse(reference[2], System.Globalization.CultureInfo.InvariantCulture), 1e-9, input.Name + " KHCS 지체");
                    Near(beta.Approaches.Sum(approach => approach.Demand), double.Parse(reference[4], System.Globalization.CultureInfo.InvariantCulture),
                        1e-9, input.Name + " KHCS 보정교통량");
                }
            }
        }
        finally { manualExampleFiles.Delete(true); }
        Console.WriteLine("제8장 편람 예제 1~3 전체 교차로 · 자체·KHCS 파일 왕복 및 편람 계산 검증");

        var laggingPlan = SignalExamples.LaggingCombinedLeft();
        var laggingResult = SignalAnalysis.Calculate(laggingPlan);
        var laggingWest = laggingResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
        var laggingPair = laggingWest.PermissiveLeft!.Combined!;
        Check(!laggingPair.ProtectedLeads, "순서 판정 · 후행 보호");
        Near(laggingPair.Permissive.AnalysisCycle, 78, 1e-9, "표 8D-1 후행 보호 시 비보호 주기");
        Near(laggingPair.Protected.AnalysisCycle, 22, 1e-9, "표 8D-1 후행 보호 주기");
        Near(laggingPair.Protected.Demand, 30.8, 1e-9, "후행 보호 교통량");
        Near(laggingPair.Permissive.Demand, 109.2, 1e-9, "비보호 교통량");
        Near(laggingPair.Capacity, 520.0801972887317, 1e-9, "후행 보호·비보호 베타 용량");
        Near(laggingPair.Protected.UniformDelay, .6855232331120659, 1e-9, "표 8D-3 후행 보호 균일지체");
        Near(laggingPair.Permissive.UniformDelay, 28.23072024241819, 1e-9, "표 8D-3 비보호 균일지체");
        Near(laggingResult.Delay, 39.167365255767706, 1e-8, "후행 보호 베타 교차로 지체");
        var laggedOverflowInput = SignalExamples.LaggingCombinedLeft(750);
        var laggedOverflow = SignalAnalysis.Calculate(laggedOverflowInput).Approaches.Single(a => a.PermissiveLeft is not null);
        var laggedMovements = laggedOverflow.PermissiveLeft!.Combined!;
        Near(laggedMovements.Permissive.Demand, 179.89501210354658, 1e-9, "초과 비보호 수요는 용량까지 처리");
        Near(laggedMovements.Protected.Demand, 570.1049878964534, 1e-9, "초과 수요의 보호 현시 이월");
        Near(laggedMovements.Protected.AnalysisCycle, 76.01399838619379, 1e-9, "표 8D-4 후행 보호 보정주기");
        Near(laggedMovements.Permissive.UniformDelay, 58.07165887896077, 1e-9, "표 8D-4 비보호 초과 시 균일지체");
        Near(laggedMovements.Protected.UniformDelay, 29.656999193096894, 1e-9, "표 8D-4 보호 이월 균일지체");
        Near(laggedOverflow.Groups.Single(g => g.Turns == SignalTurn.Left).Delay, 237.98663799195364, 1e-8, "표 8D-4 초과 수요 차로군 지체");
        Near(capped.Protected.AnalysisCycle, 80.01166532182815, 1e-9, "선행 보호에서도 비보호 용량 초과 시 보호 주기 보정");

        var wrappedLag = SignalAnalysis.Calculate(laggingPlan with { Stages = [laggingPlan.Stages[1], laggingPlan.Stages[2], laggingPlan.Stages[0]] });
        Near(wrappedLag.Delay, laggingResult.Delay!.Value, 1e-9, "주기 경계를 넘는 후행 보호의 계산");
        var twoStageLag = SignalAnalysis.Calculate(laggingPlan with { Stages = laggingPlan.Stages.Take(2).ToArray() });
        Check(twoStageLag.Approaches.Single(a => a.PermissiveLeft is not null).PermissiveLeft?.Combined?.ProtectedLeads == false,
            "두 현시에서는 입력 순서로 후행 보호 판정");

        if (args.Length == 1)
        {
            var nativeLag = Path.Combine(args[0], "signal-lagging-left.khcm26");
            SignalFiles.Write(nativeLag, laggingPlan);
            SignalFiles.Write(Path.Combine(args[0], "signal-lagging-left-overflow.khcm26"), laggedOverflowInput);
            Near(SignalAnalysis.Calculate(SignalFiles.Read(nativeLag)).Delay, laggingResult.Delay!.Value, 1e-9, "후행 보호 저장 후 재열기");
            var officialLag = Path.Combine(args[0], "signal-lagging-left-import.khcs");
            File.WriteAllText(officialLag, """
                [2026KHCS-SignalIntersection-v1]
                # 부록 D 후행 보호의 공식 규격 검증 입력
                [Intersection]
                IntersectionName|후행 보호·비보호 겸용 좌회전
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                1|서향||서향|2|1|0|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|0|1|0|-1|0|0|0|2|1|3|0
                2|동향||동향|2|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|0|0|1|0|-1|0|0|0|2|1|2|0
                [Lanes]
                1|1|2|3|0|0|1|0|0|0|0|0|0
                1|2|4|3|0|0|0|1|0|0|0|0|0
                2|1|2|3|0|0|1|0|0|0|0|0|0
                2|2|4|3|0|0|0|1|0|0|0|0|0
                [Volumes]
                1|0|0|0|140|0|0|200|50|0|0|0|0
                2|0|0|0|200|50|0|200|50|0|0|0|0
                [Phases]
                1|27|3|0|양방향 직진 및 서향 비보호 좌회전
                2|17|3|0|후행 보호 좌회전
                3|47|3|0|교차 방향
                [PhaseMovements]
                1|1|0|1|1|0|0|0|Permissive
                1|2|0|0|1|0|0|0|
                2|1|0|1|0|0|0|0|Protected
                2|2|0|1|0|0|0|0|Protected
                [PhaseSegments]
                0|0|0|27|1:4;2:4||0
                0|1|1|3|1:2;2:2||0
                1|0|0|17|1:8;2:8||0
                1|1|1|3|1:2;2:2||0
                2|0|0|47|1:1;2:1||0
                2|1|1|3|1:1;2:1||0
                [SegmentMovements]
                *|1
                0|0|1|0|L|Permissive
                0|0|1|0|T|
                0|0|2|0|T|
                1|0|1|0|L|Protected
                1|0|2|0|L|Protected
                [Movements]
                1|0|L|1|140|0|2|ProtectedPermissive|
                1|0|T|1|200|50|1||
                2|0|L|1|200|50|2|Protected|
                2|0|T|1|200|50|1||
                """, new UTF8Encoding(true));
            Near(SignalAnalysis.Calculate(SignalFiles.Read(officialLag)).Delay, laggingResult.Delay!.Value, 1e-9, "공식 후행 보호 규격 재계산");
        }
        Console.WriteLine($"제8장 부록 D · 후행 보호 용량 {laggingPair.Capacity:F6} · 좌회전 지체 {laggingWest.Groups.Single(g => g.Turns == SignalTurn.Left).Delay:F6} · 초과 좌회전 지체 {laggedOverflow.Groups.Single(g => g.Turns == SignalTurn.Left).Delay:F6}");
    }
}
