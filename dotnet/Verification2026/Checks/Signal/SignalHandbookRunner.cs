using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalManual(string[] args)
    {
        CheckRecordedClearance();
        // Manual chapter 8, example 1, supported protected through/left excerpts.
        var eastSignal = SignalExamples.ManualApproach(false);
        var eastResponse = SignalAnalysis.Calculate(eastSignal);
        var eastLeft = eastResponse.Approaches[0].Groups[0];
        var eastThrough = eastResponse.Approaches[0].Groups[1];
        Check(eastResponse.Volume == 475 && eastResponse.Cycle == 100 && eastResponse.Los == "C", "신호교차로 원교통량 · 주기 · LOS");
        Near(eastLeft.Capacity, 340.1851851851851, 1e-10, "보호좌회전 용량 · 공식 대조");
        Near(eastLeft.UniformDelay, 38.36724137931034, 1e-10, "보호좌회전 균일지체 · 공식 대조");
        Near(eastLeft.Delay, 44.7, .05, "편람 8장 예제 1 동향 좌회전 접근지체");
        Near(eastThrough.Green, 26.7, 1e-10, "직진 유효 녹색 · 공식 대조");
        Near(eastThrough.Demand, 340, 1e-10, "직진 승용차환산 교통량 · 공식 대조");
        Near(eastThrough.Capacity, 587.4, 1e-10, "직진 용량 · 편람·공식 대조");
        Near(eastThrough.Delay, 35.6, .05, "편람 8장 예제 1 동향 직진 접근지체");
        var betaInput = eastSignal with { Approaches = [eastSignal.Approaches[0] with { UpstreamSaturation = null }] };
        var betaResponse = SignalAnalysis.Calculate(betaInput);
        Near(betaResponse.Delay, 38.25507761614939, 1e-8, "보호좌회전·직진 단독 구성 공식 KHCS 평균 접근지체");
        Near(betaResponse.Approaches[0].Groups[0].Delay, 43.83834800648249, 1e-8, "공식 KHCS 보호좌회전 접근지체");
        Near(betaResponse.Approaches[0].Groups[1].Delay, 35.05290783345834, 1e-8, "공식 KHCS 직진 접근지체");

        var southResponse = SignalAnalysis.Calculate(SignalExamples.ManualApproach(true));
        var southGroup = southResponse.Approaches.Single().Groups.Single();
        Near(southGroup.Capacity, 463.9, .05, "편람 8장 예제 1 남향 좌·직 공용차로 용량");
        Near(southGroup.Delay, 127.3, .05, "편람 8장 예제 1 남향 좌·직 공용차로 접근지체");
        Check(southGroup.Los == "F" && SignalAnalysis.Los(220.001) == "FF" && SignalAnalysis.Los(15.001) == "B" &&
            SignalAnalysis.Los(15) == "A" && SignalAnalysis.Los(220) == "F", "2026 서비스수준 경계");
        var queueApproach = eastSignal.Approaches[0] with { Lanes = [new(SignalTurn.Left, Queue: 8), new(SignalTurn.Through)] };
        var queueResult = SignalAnalysis.Calculate(eastSignal with { Approaches = [queueApproach] });
        Check(queueResult.Approaches[0].Groups[0].QueueDelay > 0 && queueResult.Delay > eastResponse.Delay, "초기 대기행렬");
        var sharedSignal = SignalExamples.ManualApproach(true);
        var badLane = sharedSignal.Approaches[0] with
            { Lanes = [new(SignalTurn.Left), new(SignalTurn.Left | SignalTurn.Through), new(SignalTurn.Left | SignalTurn.Through)] };
        try
        {
            SignalAnalysis.Calculate(sharedSignal with { Approaches = [badLane] });
            throw new Exception("복수 좌·직 공용차로를 전용차로와 함께 허용함");
        }
        catch (InvalidDataException) { }
        var splitStages = sharedSignal.Stages.ToArray();
        splitStages[0] = splitStages[0] with { Permissions = [new(SignalDirection.Southbound, SignalTurn.Left)] };
        splitStages[1] = splitStages[1] with { Permissions = [new(SignalDirection.Southbound, SignalTurn.Through)] };
        try
        {
            SignalAnalysis.Calculate(sharedSignal with { Stages = splitStages });
            throw new Exception("공용차로의 분리 현시를 지원 범위로 처리함");
        }
        catch (InvalidDataException) { }

        var optimizable = SignalExamples.Protected();
        var timingCheck = SignalAnalysis.Optimize(optimizable);
        Check(timingCheck.Candidate.Delay < timingCheck.Original.Delay && timingCheck.Candidate.Cycle == timingCheck.Original.Cycle &&
            optimizable.Stages.All(s => s.Green == 30), "고정주기 녹색 배분 및 원본 보존");
        Check(timingCheck.Input.Stages.Zip(optimizable.Stages).All(x =>
            x.First.Yellow == x.Second.Yellow && x.First.AllRed == x.Second.AllRed &&
            x.First.Green >= x.Second.MinimumGreen && x.First.Permissions.SequenceEqual(x.Second.Permissions)),
            "신호 최적화 제약 유지");
        var planWithoutWalkSignal = optimizable with
        {
            Approaches = optimizable.Approaches.Select((approach, index) => index == 0 ? approach with
            {
                Lanes = [new(SignalTurn.Through), new(SignalTurn.Right)], Right = new(45),
                CrosswalkSignalized = false, RightTiming = new SignalRightTiming(0, 0) { NoPedestrianConflict = true },
            } : approach).ToArray(),
        };
        var noWalkTrial = SignalAnalysis.Optimize(planWithoutWalkSignal, null, null, 70);
        Check(noWalkTrial.RequestedCycleFound && noWalkTrial.Input.Approaches[0].RightTiming is
            { NoPedestrianConflict: true, PedestrianGreenDuration: 0 }, "무신호 횡단보도를 유지한 신호 최적화");
        Near(noWalkTrial.Candidate.Cycle, 70, 1e-9, "무신호 횡단보도의 검토 주기");
        Near(SignalAnalysis.Calculate(noWalkTrial.Input).Delay, noWalkTrial.Candidate.Delay!.Value, 1e-9, "무신호 횡단보도 최적화안의 재계산");

        var manualWalkStages = planWithoutWalkSignal.Stages.ToArray();
        manualWalkStages[1] = manualWalkStages[1] with { PedestrianCrossings = [SignalDirection.Eastbound] };
        var manualWalkPlan = planWithoutWalkSignal with
        {
            Stages = manualWalkStages,
            Approaches = [planWithoutWalkSignal.Approaches[0] with { CrosswalkSignalized = true, RightTiming = new(33, 30) },
                planWithoutWalkSignal.Approaches[1]],
        };
        var manualWalkTrial = SignalAnalysis.Optimize(manualWalkPlan, null, null, 70);
        Check(manualWalkTrial.RequestedCycleFound && manualWalkTrial.Input.Stages[1].PedestrianCrossings!.Contains(SignalDirection.Eastbound),
            "수동 보행현시를 유지한 신호 최적화");
        Near(manualWalkTrial.Input.Approaches[0].RightTiming!.PedestrianGreenStart,
            manualWalkTrial.Input.Stages[0].Green + manualWalkTrial.Input.Stages[0].Yellow, 1e-9, "선택 보행현시 시작 재산정");
        Near(manualWalkTrial.Input.Approaches[0].RightTiming!.PedestrianGreenDuration,
            manualWalkTrial.Input.Stages[1].Green, 1e-9, "선택 보행현시 지속시간 재산정");

        var limitedTiming = SignalAnalysis.Optimize(optimizable, 5);
        Check(limitedTiming.Input.Stages.Select(s => s.Green).SequenceEqual(new[] { 36d, 24d }) &&
            limitedTiming.Candidate.Cycle == timingCheck.Original.Cycle, "접근로별 5초/대 한도로 녹색 배분");
        Near(limitedTiming.Candidate.Delay, 13.436087534647633, 1e-9, "접근로별 한도를 적용한 교차로 평균접근지체");
        var northLimit = new Dictionary<SignalDirection, double> { [SignalDirection.Northbound] = 10 };
        var individualTiming = SignalAnalysis.Optimize(optimizable, 5, northLimit);
        Check(individualTiming.Input.Stages.Select(s => s.Green).SequenceEqual(new[] { 41d, 19d }),
            "북향 개별 한도가 공통 한도보다 우선");
        Near(individualTiming.Candidate.Delay, 11.78816586218401, 1e-9, "공통·개별 한도를 적용한 평균접근지체");
        foreach (var before in individualTiming.Original.Approaches)
        {
            var after = individualTiming.Candidate.Approaches.Single(a => a.Direction == before.Direction);
            Check(after.Delay - before.Delay <= northLimit.GetValueOrDefault(before.Direction, 5) + 1e-8, "방향별 실제 지체 증가량이 적용 한도 이내");
        }
        var reorderedTiming = SignalAnalysis.Optimize(optimizable with { Approaches = optimizable.Approaches.Reverse().ToArray() }, 5, northLimit);
        Near(reorderedTiming.Candidate.Delay, individualTiming.Candidate.Delay!.Value, 1e-9, "접근로 표시 순서와 상관없이 방향별 한도 적용");
        var zeroNorth = SignalAnalysis.Optimize(optimizable, 5, new Dictionary<SignalDirection, double> { [SignalDirection.Northbound] = 0 });
        Check(ReferenceEquals(zeroNorth.Input, optimizable), "개별 0은 공란과 다르게 지체 증가 금지");
        foreach (var (direction, ceiling) in new[] { (SignalDirection.Southbound, 5d), (SignalDirection.Northbound, -1d) })
        {
            try
            {
                _ = SignalAnalysis.Optimize(optimizable, 5, new Dictionary<SignalDirection, double> { [direction] = ceiling });
                throw new Exception("유효하지 않은 개별 한도를 허용함");
            }
            catch (InvalidDataException) { }
        }
        foreach (var (cycle, stageOne, expectedDelay) in new[] { (54d, 35d, 10.042026535050875), (80d, 47d, 14.38722288860426) })
        {
            var resized = SignalAnalysis.Optimize(optimizable, 5, northLimit, cycle);
            Check(resized.RequestedCycleFound && resized.Input.Stages[0].Green == stageOne, "검토 주기에 맞춰 녹색시간 조정");
            Near(resized.Input.Cycle, cycle, 1e-8, "검토 주기 도달");
            Near(resized.Candidate.Delay, expectedDelay, 1e-9, "검토 주기의 교차로 평균접근지체");
            Check(resized.Input.Stages.Zip(optimizable.Stages).All(pair =>
                pair.First.Green >= pair.Second.MinimumGreen && pair.First.Yellow == pair.Second.Yellow &&
                pair.First.AllRed == pair.Second.AllRed && pair.First.Permissions.SequenceEqual(pair.Second.Permissions)),
                "검토 주기의 현시 조건 유지");
            Check(resized.Candidate.Approaches.Zip(resized.Original.Approaches).All(pair =>
                pair.First.Delay - pair.Second.Delay <= northLimit.GetValueOrDefault(pair.Second.Direction, 5) + 1e-8),
                "검토 주기의 접근로별 한도를 원래 주기에 대해 적용");
        }
        var shorterMinimum = SignalAnalysis.Optimize(optimizable, null, null, 30);
        Check(shorterMinimum.RequestedCycleFound && shorterMinimum.Input.Stages.All(s => s.Green == s.MinimumGreen),
            "황색 및 최소 녹색 합계와 같은 검토 주기");
        var failedCycle = SignalAnalysis.Optimize(optimizable, 0, null, 120);
        Check(!failedCycle.RequestedCycleFound && ReferenceEquals(failedCycle.Input, optimizable),
            "신호 주기는 가능하지만 지체 한도를 만족하지 못하는 경우");
        var trials = SignalAnalysis.OptimizeRange(optimizable, 39m, 71.5m, 5m, 5, northLimit);
        Check(trials.Select(trial => trial.Cycle).SequenceEqual(new[] { 39m, 44m, 49m, 54m, 59m, 64m, 69m, 71.5m }),
            "검색 간격과 일치하지 않는 끝 주기도 포함");
        Check(trials.All(trial => ReferenceEquals(trial.Timing.Original, trials[0].Timing.Original)),
            "모든 주기의 지체 증감을 하나의 현재안과 비교");
        foreach (var trial in trials.Where(trial => trial.Timing.RequestedCycleFound))
        {
            Near(trial.Timing.Candidate.Cycle, (double)trial.Cycle, 1e-8, "범위 검색에서 각 검토 주기에 도달");
            Check(trial.Timing.Candidate.Approaches.Zip(trial.Timing.Original.Approaches).All(pair =>
                pair.First.Delay - pair.Second.Delay <= northLimit.GetValueOrDefault(pair.Second.Direction, 5) + 1e-8),
                "모든 후보에 동일한 공통·개별 지체 증가 한도 적용");
        }
        var rangeTrial = trials.Single(trial => trial.Cycle == 54m).Timing;
        Check(rangeTrial.RequestedCycleFound, "범위 검색에서 54초 선택 가능");
        Near(rangeTrial.Candidate.Delay, 10.042026535050875, 1e-9, "단일 주기와 범위 검색의 계산 일치");
        Check(SignalAnalysis.OptimizeRange(optimizable, 120, 121, 1, 0).All(trial => !trial.Timing.RequestedCycleFound),
            "지체 증가 한도를 만족하지 못한 주기는 비교에서 제외");
        foreach (var (rangeStart, rangeEnd, interval) in new[] { (75m, 35m, 5m), (35m, 75m, 0m), (29m, 75m, 5m), (30m, 150m, 1m) })
        {
            try
            {
                _ = SignalAnalysis.OptimizeRange(optimizable, rangeStart, rangeEnd, interval);
                throw new Exception("유효하지 않은 주기 범위나 간격을 허용함");
            }
            catch (InvalidDataException) { }
        }
        try
        {
            _ = SignalAnalysis.OptimizeRange(optimizable, 39m, 71.5m, 5m, cancellationToken: new CancellationToken(true));
            throw new Exception("취소된 주기 범위 검색을 허용함");
        }
        catch (OperationCanceledException) { }
        foreach (var invalidCycle in new[] { 29d, 1207d, double.NaN })
        {
            try
            {
                _ = SignalAnalysis.Optimize(optimizable, null, null, invalidCycle);
                throw new Exception("유효하지 않은 검토 주기를 허용함");
            }
            catch (InvalidDataException) { }
        }
        foreach (var cap in new[] { 4.45, 5, 100 })
        {
            var limited = SignalAnalysis.Optimize(optimizable, cap);
            Check(limited.Candidate.Approaches.Zip(limited.Original.Approaches).All(pair =>
                pair.First.Delay <= pair.Second.Delay + cap + 1e-8), "보정 전 정밀도로 모든 접근로의 증가 한도 확인");
        }
        var unchangedTiming = SignalAnalysis.Optimize(optimizable, 0);
        Check(ReferenceEquals(unchangedTiming.Input, optimizable) && unchangedTiming.Original == unchangedTiming.Candidate,
            "접근로 지체 증가를 0으로 제한할 때 개선안이 없으면 현재안 반환");
        foreach (var invalidLimit in new[] { -1, double.NaN, double.PositiveInfinity })
        {
            try
            {
                _ = SignalAnalysis.Optimize(optimizable, invalidLimit);
                throw new Exception("잘못된 지체 증가 한도를 허용함");
            }
            catch (InvalidDataException) { }
        }
        var signalFolder = Directory.CreateTempSubdirectory("khcm26-signal-");
        try
        {
            var signalProject = Path.Combine(signalFolder.FullName, "signal-protected.khcm26");
            SignalFiles.Write(signalProject, optimizable);
            var opened = SignalFiles.Read(signalProject);
            Check(SignalFiles.IsSignal(signalProject) && opened.Name == optimizable.Name && opened.Cycle == optimizable.Cycle,
                "신호교차로 저장·재열기");
            Near(SignalAnalysis.Calculate(opened).Delay, timingCheck.Original.Delay!.Value, 1e-12, "신호 프로젝트 재계산");
            SignalFiles.Write(signalProject, SignalExamples.Protected(false));
            Check(SignalFiles.Read(signalProject).Approaches.All(a => a.Through.Total == 0), "미완성 입력 저장");
            var official = Path.Combine(signalFolder.FullName, "beta.khcs");
            File.WriteAllText(official, "[2026KHCS-SignalIntersection-v1]\n");
            Check(SignalFiles.IsSignal(official), "공식 신호교차로 형식 감지");
            try
            {
                SignalFiles.Read(official);
                throw new Exception("공식 신호 파일에서 분석 범위 외 조건을 누락함");
            }
            catch (InvalidDataException) { }
            if (args.Length == 1)
            {
                SignalFiles.Write(Path.Combine(args[0], "signal-manual-east.khcm26"), eastSignal);
                SignalFiles.Write(Path.Combine(args[0], "signal-manual-south.khcm26"), sharedSignal);
                SignalFiles.Write(Path.Combine(args[0], "signal-protected.khcm26"), optimizable);
            }
        }
        finally { signalFolder.Delete(true); }
        Console.WriteLine($"제8장 보호신호 검증 · 편람 동향 좌회전 {eastLeft.Delay:F4}, 직진 {eastThrough.Delay:F4}, 남향 좌·직 {southGroup.Delay:F4} · 공식 가중 지체 {betaResponse.Delay:F4}");
        Console.WriteLine($"신호 최적화 · {timingCheck.Original.Delay:F4} → {timingCheck.Candidate.Delay:F4}초/대 · 주기 {timingCheck.Candidate.Cycle:F1}초");
        var conflictingStages = optimizable.Stages.ToArray();
        conflictingStages[0] = conflictingStages[0] with { Permissions = [.. conflictingStages.SelectMany(s => s.Permissions)] };
        try
        {
            SignalAnalysis.Calculate(optimizable with { Stages = conflictingStages });
            throw new Exception("직교 접근로의 상충 현시 승인");
        }
        catch (InvalidDataException) { }

        var coordinated = SignalExamples.Coordinated();
        var coordinatedResult = SignalAnalysis.Calculate(coordinated);
        var coordinatedWest = coordinatedResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
        var westLeft = coordinatedWest.Groups.Single(g => g.Turns == SignalTurn.Left);
        var westThrough = coordinatedWest.Groups.Single(g => g.Turns == SignalTurn.Through);
        Near(westLeft.ProgressionFactor, 1.1681532850291412, 1e-10, "공식 KHCS 선행 보호좌회전 보정계수");
        Near(westThrough.ProgressionFactor, .8093727304685552, 1e-10, "공식 KHCS 직진 보정계수");
        Near(westLeft.Delay, 51.0, .20, "편람 예제 1 서향 좌회전 접근지체");
        Near(westThrough.Delay, 29.5, .10, "편람 예제 1 서향 직진 접근지체");
        var westOnly = coordinated with
        {
            Approaches = [coordinated.Approaches[1] with { UpstreamSaturation = null }],
            Stages = coordinated.Stages.Select(s => s with
                { Permissions = s.Permissions.Where(p => p.Direction == SignalDirection.Westbound).ToArray() }).ToArray(),
        };
        var westBeta = SignalAnalysis.Calculate(westOnly);
        Near(westBeta.Delay, 36.75714459751802, 1e-9, "공식 KHCS 서향 보호좌회전·직진만 독립 실행");
        Near(westBeta.Approaches[0].Groups[0].Delay, 50.28992568191952, 1e-9, "공식 KHCS 서향 선행좌회전");
        Near(westBeta.Approaches[0].Groups[1].Delay, 28.995696622640686, 1e-9, "공식 KHCS 서향 직진");
        var uniformArrival = westOnly with { Approaches = [westOnly.Approaches[0] with { GreenArrival = .27 }] };
        Check(SignalAnalysis.Calculate(uniformArrival).Approaches[0].Groups.All(g => g.ProgressionFactor == 1), "표시 녹색비에서 균일도착");
        var lagging = westOnly with { Stages = [westOnly.Stages[1], westOnly.Stages[0], westOnly.Stages[2]] };
        var laggingGroup = SignalAnalysis.Calculate(lagging).Approaches[0].Groups[0];
        Check(laggingGroup.ProgressionFactor < westLeft.ProgressionFactor, "후행 좌회전의 현시 순서 보정");
        var overlapping = westOnly with
        {
            Stages =
            [
                westOnly.Stages[0] with { Permissions = [new(SignalDirection.Westbound, SignalTurn.Left | SignalTurn.Through)] },
                westOnly.Stages[1],
                westOnly.Stages[2],
            ],
        };
        var overlapGroup = SignalAnalysis.Calculate(overlapping).Approaches[0].Groups[0];
        Check(overlapGroup.ProgressionFactor < 1 && double.IsFinite(overlapGroup.Delay), "중복선행 좌회전");
        var saturatedShared = SignalExamples.ManualApproach(true);
        var saturatedCoordinated = SignalAnalysis.Calculate(saturatedShared with { Approaches = [saturatedShared.Approaches[0] with { GreenArrival = .40 }] });
        var saturatedGroup = saturatedCoordinated.Approaches.Single().Groups.Single();
        Near(saturatedGroup.ProgressionFactor, .60 / .78, 1e-12, "과포화 좌·직 동시신호 보정");
        Check(saturatedGroup.Delay < southGroup.Delay && saturatedGroup.Saturation == southGroup.Saturation, "과포화 보정 및 용량 불변");
        var zeroArrivals = SignalAnalysis.Calculate(westOnly with { Approaches = [westOnly.Approaches[0] with { GreenArrival = 0 }] });
        Check(zeroArrivals.Approaches[0].Groups[1].Delay > betaResponse.Approaches[0].Groups[1].Delay, "도착률 0과 공란 구별");
        try
        {
            SignalAnalysis.Optimize(coordinated);
            throw new Exception("실측 도착률을 변경된 현시에도 재사용함");
        }
        catch (InvalidDataException) { }

        var progressionFolder = Directory.CreateTempSubdirectory("khcm26-signal-coordination-");
        try
        {
            var source = Path.Combine(progressionFolder.FullName, "signal-coordinated.khcs");
            const string officialSource = """
                [2026KHCS-SignalIntersection-v1]
                # 공식 베타 저장 규격으로 구성한 검증 입력
                [Intersection]
                IntersectionName|서향 \| 보호신호 검증
                SurveyorName|현장조사
                SurveyDate|2026-11-26
                SurveyTimeFrom|08:00
                SurveyTimeTo|09:00
                AnalyzedAt|2026-11-27 08:00:00
                CycleLength|100
                StartupLostTime|2.3
                ExtensionGreenTime|2
                [Approaches]
                7|서향||서향|2|1|0|1|0|0|0|0|0|0.4|3|1|0|0|1|0|0|0|0|1|0|-1|0|0|0|2|2|2|0|0|0|1|0|0|0|0|0|0|0|0|1|4|0|0
                [Legs]
                4|3||1|1
                [Lanes]
                7|1|2|3|0|0|1|0|0|0|0|0|0
                7|2|4|3|0|0|0|1|0|0|0|0|0
                [Volumes]
                7|0|0|0|150|25|0|250|50|0|0|0|0
                [Phases]
                3|17|3|0|보호 좌회전
                5|27|3|0|직진
                8|47|3|0|대향 신호
                [PhaseMovements]
                3|7|0|1|0|0|0|0|Protected
                5|7|0|0|1|0|0|0|
                [PhaseSegments]
                0|0|0|17|7:8||0
                0|1|1|3|7:2||0
                1|0|0|20|7:4||0
                1|1|0|7|7:4||0
                1|2|1|3|7:2||0
                2|0|0|47|7:1||0
                2|1|1|3|7:1||0
                [SegmentMovements]
                *|1
                0|0|7|0|L|Protected
                1|0|7|0|T|
                1|1|7|0|T|
                [Movements]
                7|0|L|1|150|25|3|Protected|
                7|0|T|1|250|50|5||
                """;
            File.WriteAllText(source, officialSource, new UTF8Encoding(true));
            var imported = SignalFiles.Read(source);
            Check(imported.Name == "서향 | 보호신호 검증" && imported.SurveyDate == new DateOnly(2026, 11, 26) &&
                imported.AnalysisDate == new DateOnly(2026, 11, 27) && imported.Hour == 8 && imported.Stages.All(s => s.MinimumGreen == 0),
                "공식 메타데이터·구분자·입력값 가져오기");
            Check(imported.Approaches[0].GreenArrival == .4 && imported.Approaches[0].Direction == SignalDirection.Westbound,
                "공식 접근로와 실측 도착률 가져오기");
            Near(SignalAnalysis.Calculate(imported).Delay, westBeta.Delay!.Value, 1e-12, "공식 파일 가져오기 결과");
            var native = Path.Combine(progressionFolder.FullName, "signal-coordinated.khcm26");
            SignalFiles.Write(native, imported);
            Near(SignalAnalysis.Calculate(SignalFiles.Read(native)).Delay, westBeta.Delay!.Value, 1e-12, "가져온 신호교차로 저장 후 재계산");

            foreach (var invalid in new[]
            {
                officialSource.Replace("1|1|0|7|7:4", "1|1|0|7|7:8"),
                officialSource.Replace("1|1|7|0|T|", "1|1|7|0|R|"),
                officialSource.Replace("7|0|0|0|150|25|0|250|50|0|0|0|0", "7|0|0|0|150|25|0|250|50|0|10|0|0"),
                officialSource.Replace("CycleLength|100", "CycleLength|102"),
                officialSource.Replace("3|7|0|1|0|0|0|0|Protected", "3|7|0|1|0|0|0|0|Permissive"),
            })
            {
                var blocked = Path.Combine(progressionFolder.FullName, "unsupported.khcs");
                File.WriteAllText(blocked, invalid);
                try
                {
                    SignalFiles.Read(blocked);
                    throw new Exception("지원 범위 밖의 공식 신호교차로 파일을 가져옴");
                }
                catch (InvalidDataException) { }
            }

            var rightOfficial = Path.Combine(progressionFolder.FullName, "signal-rtor.khcs");
            var approachRow = officialSource.Split('\n').Single(line => line.StartsWith("7|서향")).Split('|');
            approachRow[4] = "3";
            approachRow[6] = "1";
            approachRow[18] = "0";
            approachRow[24] = "20";
            approachRow[25] = "50";
            approachRow[26] = "1";
            approachRow[28] = "5";
            approachRow[32] = "1";
            var officialRightSource = officialSource
                .Replace(officialSource.Split('\n').Single(line => line.StartsWith("7|서향")), string.Join('|', approachRow))
                .Replace("[Volumes]", "7|3|6|3|0|0|0|0|1|0|0|0|0\n[Volumes]")
                .Replace("7|0|0|0|150|25|0|250|50|0|0|0|0", "7|0|0|0|150|25|0|250|50|0|200|30|0")
                .Replace("5|7|0|0|1|0|0|0|", "5|7|0|0|1|1|0|0|")
                .Replace("2|0|0|47|7:1||0\n2|1|1|3|7:1||0", "2|0|0|20|7:1|7|0\n2|1|0|27|7:1||0\n2|2|1|3|7:1||0")
                .Replace("1|1|7|0|T|", "1|1|7|0|T|\n1|1|7|0|R|")
                .Replace("7|0|T|1|250|50|5||", "7|0|T|1|250|50|5||\n7|0|R|1|200|30|0||RTOR");
            File.WriteAllText(rightOfficial, officialRightSource, new UTF8Encoding(true));
            var rightImported = SignalFiles.Read(rightOfficial);
            Check(rightImported.Approaches[0].Right == new SignalVolume(200, 30) &&
                rightImported.Approaches[0].RightTiming == new SignalRightTiming(50, 20) &&
                rightImported.Approaches[0].Lanes.Count == 3, "공식 우회전 전용차로 파일 가져오기");
            Near(SignalAnalysis.Calculate(rightImported).Approaches[0].Groups[2].Capacity, 1075.8, 1e-9, "가져온 서향 우회전 용량");
            foreach (var invalid in new[]
            {
                officialRightSource.Replace("2|0|0|20|7:1|7|0", "2|0|0|19|7:1|7|0").Replace("2|1|0|27", "2|1|0|28"),
                officialRightSource.Replace("7|0|R|1|200|30|0||RTOR", "7|0|R|1|200|30|0||RightTurnSignal"),
            })
            {
                var blocked = Path.Combine(progressionFolder.FullName, "invalid-rtor.khcs");
                File.WriteAllText(blocked, invalid);
                try
                {
                    SignalFiles.Read(blocked);
                    throw new Exception("보행녹색 불일치 또는 다른 우회전 방식이 있는 공식 파일을 허용함");
                }
                catch (InvalidDataException) { }
            }
            var sharedOfficial = Path.Combine(progressionFolder.FullName, "signal-shared-right.khcs");
            var sharedApproachRow = (string[])approachRow.Clone();
            sharedApproachRow[4] = "2";
            var sharedOfficialSource = officialRightSource.Replace(string.Join('|', approachRow), string.Join('|', sharedApproachRow))
                .Replace("7|2|4|3|0|0|0|1|0|0|0|0|0\n7|3|6|3|0|0|0|0|1|0|0|0|0", "7|2|5|3|0|0|0|1|1|0|0|0|0");
            File.WriteAllText(sharedOfficial, sharedOfficialSource, new UTF8Encoding(true));
            var sharedImported = SignalFiles.Read(sharedOfficial);
            var importedGroup = SignalAnalysis.Calculate(sharedImported).Approaches.Single().Groups[^1];
            Check(sharedImported.Approaches[0].Lanes[1].Turns == (SignalTurn.Through | SignalTurn.Right) &&
                importedGroup.RightTurn?.ConditionLabel == "2-2" && importedGroup.SharedDelay is not null, "공식 직·우 공용차로 가져오기");
            var storageOfficial = Path.Combine(progressionFolder.FullName, "signal-shared-storage.khcs");
            var storageApproachRow = (string[])approachRow.Clone();
            storageApproachRow[11] = "7";
            storageApproachRow[20] = "3";
            storageApproachRow[34] = "1";
            storageApproachRow[36] = "1";
            var storageSource = officialRightSource.Replace(string.Join('|', approachRow), string.Join('|', storageApproachRow))
                .Replace("7|3|6|3|0|0|0|0|1|0|0|0|0", "7|3|6|3|1|0|0|0|1|0|0|0|7");
            File.WriteAllText(storageOfficial, storageSource, new UTF8Encoding(true));
            var storageImported = SignalFiles.Read(storageOfficial);
            Check(storageImported.Approaches[0].RightTiming?.StorageMetres == 7 &&
                storageImported.Approaches[0].Lanes.Count == 2 &&
                storageImported.Approaches[0].Lanes[1].Turns == (SignalTurn.Through | SignalTurn.Right), "공식 부가차로·교통섬의 대기공간 및 차로 통합");
            var storageResult = SignalAnalysis.Calculate(storageImported).Approaches[0].Groups[^1];
            Near(storageResult.RightTurn!.Movements[1].Demand + storageResult.RightTurn.Movements[2].Demand,
                2 * 26.894117647058806, 1e-9, "공식 도류화 길이가 녹색·적색 배분에 반영됨");
            var allocationOfficial = Path.Combine(progressionFolder.FullName, "signal-lane-allocation-import.khcs");
            var allocationApproachRow = (string[])storageApproachRow.Clone();
            allocationApproachRow[4] = "4";
            var allocationSource = storageSource.Replace(string.Join('|', storageApproachRow), string.Join('|', allocationApproachRow))
                .Replace("7|3|6|3|1|0|0|0|1|0|0|0|7", "7|3|4|3|0|0|0|1|0|0|0|0|0\n7|4|6|3|1|0|0|0|1|0|0|0|7");
            File.WriteAllText(allocationOfficial, allocationSource, new UTF8Encoding(true));
            var allocationImported = SignalFiles.Read(allocationOfficial);
            var importedAllocation = SignalAnalysis.Calculate(allocationImported).Approaches.Single();
            Check(allocationImported.Approaches[0].Lanes.Count == 3 && importedAllocation.LaneAllocation is { Count: >= 2 },
                "별도 직진 차로가 있는 공식 규격 파일의 도류화 조건 가져오기 및 계산");
            Near(importedAllocation.LaneAllocation!.Sum(l => l.Through), allocationImported.Approaches[0].Through.Equivalent(
                allocationImported.Approaches[0].Phf), 1e-9, "공식 규격 파일 교통량 보존");
            if (args.Length == 1)
                File.Copy(allocationOfficial, Path.Combine(args[0], Path.GetFileName(allocationOfficial)), true);
            if (args.Length == 1)
                File.Copy(storageOfficial, Path.Combine(args[0], Path.GetFileName(storageOfficial)), true);
            if (args.Length == 1)
                File.Copy(sharedOfficial, Path.Combine(args[0], Path.GetFileName(sharedOfficial)), true);
            if (args.Length == 1)
                File.Copy(rightOfficial, Path.Combine(args[0], Path.GetFileName(rightOfficial)), true);

            if (args.Length == 1)
            {
                File.Copy(source, Path.Combine(args[0], Path.GetFileName(source)), true);
                SignalFiles.Write(Path.Combine(args[0], Path.GetFileName(native)), coordinated);
            }
        }
        finally { progressionFolder.Delete(true); }
        Console.WriteLine($"제8장 연동 · 편람 서향 좌회전 {westLeft.Delay:F4}, 직진 {westThrough.Delay:F4} · 공식 대조 평균 {westBeta.Delay:F4} · .khcs 읽기·재계산");

        var exclusiveRight = SignalExamples.ExclusiveRight();
        var rtorFull = SignalAnalysis.Calculate(exclusiveRight);
        var rightEastApproach = exclusiveRight.Approaches.Single(a => a.Direction == SignalDirection.Eastbound);
        var eastOnlyRtor = exclusiveRight with
        {
            Approaches = [rightEastApproach],
            Stages = exclusiveRight.Stages.Select(s => s with
                { Permissions = s.Permissions.Where(p => p.Direction == rightEastApproach.Direction).ToArray() }).ToArray(),
        };
        var rightEast = rtorFull.Approaches.Single(a => a.Direction == SignalDirection.Eastbound).Groups.Single(g => g.Turns == SignalTurn.Right);
        var rightWest = rtorFull.Approaches.Single(a => a.Direction == SignalDirection.Westbound).Groups.Single(g => g.Turns == SignalTurn.Right);
        Check(rightEast.Volume == 230 && rightEast.Demand == 254 && rightEast.Los == "A", "실측 우회전 교통량 및 환산 교통량 분리");
        Near(rightEast.Capacity, 1075.8, 1e-10, "동향 우회전 공식 KHCS 용량");
        Near(rightWest.Capacity, 1075.8, 1e-10, "서향 우회전 편람 용량");
        var allRedRtor = SignalAnalysis.Calculate(eastOnlyRtor with
        {
            Stages = eastOnlyRtor.Stages.Select((stage, i) => i == 1 ? stage with { AllRed = 2 } : stage).ToArray(),
        });
        var rightAfterAllRed = allRedRtor.Approaches.Single().Groups.Single(g => g.Turns == SignalTurn.Right);
        Near(rightAfterAllRed.Capacity, 1076.2745098039215, 1e-9, "전적색 2초 적색 우회전 공식 베타 용량");
        Near(rightAfterAllRed.RightTurn!.Movements[2].EffectiveGreen, 26.7, 1e-9, "전적색이 녹색 우회전 시간에 포함되지 않음");
        Check(rightEast.RightTurn is { Condition: 1 } && rightWest.RightTurn is { Condition: 1 }, "편람 동향·서향 조건 1");
        var eastRightDetail = rightEast.RightTurn!.Movements;
        var westRightDetail = rightWest.RightTurn!.Movements;
        double[] eastTime = [26, 27.3, 26.7];
        double[] westTime = [1, 52.3, 26.7];
        for (var i = 0; i < eastTime.Length; i++)
        {
            Near(eastRightDetail[i].EffectiveGreen, eastTime[i], 1e-10, "동향 유효진입시간");
            Near(westRightDetail[i].EffectiveGreen, westTime[i], 1e-10, "서향 유효진입시간");
        }
        Near(eastRightDetail[0].Demand, 66.04, 1e-10, "선행 적색 이동류 배분");
        Near(eastRightDetail[1].Demand, 120.142, 1e-10, "후행 적색 이동류 배분");
        Near(eastRightDetail[2].Demand, 67.818, 1e-10, "녹색 이동류 배분");
        Near(rightEast.Delay, 6.4, .05, "편람 동향 우회전 평균 접근지체");
        Near(rightWest.Delay, 6.3, .05, "편람 서향 우회전 평균 접근지체");
        var officialRtorDelays = new[] { (200, 1, 28.443782892984448), (760, 2, 19.71383328595482), (1200, 3, 72.90909247429325) };
        foreach (var (volume, condition, expected) in officialRtorDelays)
        {
            var pressureInput = eastOnlyRtor with { Approaches = [rightEastApproach with { Right = new(volume, 30) }] };
            var values = SignalAnalysis.Calculate(pressureInput);
            Check(values.Approaches[0].Groups[^1].RightTurn?.Condition == condition, $"적색우회전 조건 {condition}");
            Near(values.Delay, expected, 1e-8, $"공식 KHCS 조건 {condition} 교차로 접근지체");
        }
        var queuedRight = SignalAnalysis.Calculate(eastOnlyRtor with { Approaches = [rightEastApproach with
            { Lanes = [.. rightEastApproach.Lanes.Take(2), new(SignalTurn.Right, Queue: 12)] }] }).Approaches[0].Groups[^1];
        Check(queuedRight.QueueDelay > 0 && queuedRight.Delay > rightEast.Delay && queuedRight.IncrementalDelay == 0, "우회전 초기 대기행렬 반영");
        foreach (var invalid in new[]
        {
            rightEastApproach with { RightTiming = new(31, 20) },
            rightEastApproach with { RightTiming = new(95, 30) },
            rightEastApproach with { Lanes = [new(SignalTurn.Left | SignalTurn.Right), new(SignalTurn.Through)] },
        })
        {
            try
            {
                SignalAnalysis.Calculate(eastOnlyRtor with { Approaches = [invalid] });
                throw new Exception("직진 차로 선택 또는 보행녹색 중첩을 허용함");
            }
            catch (InvalidDataException) { }
        }
        if (args.Length == 1)
            SignalFiles.Write(Path.Combine(args[0], "signal-rtor.khcm26"), exclusiveRight);
        Console.WriteLine($"제8장 적색 우회전 전용차로 · 동향 {rightEast.Delay:F4}, 서향 {rightWest.Delay:F4}초/대 · 공식 베타 조건 1~3 및 가져오기");
    }
}
