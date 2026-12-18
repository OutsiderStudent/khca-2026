using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunRoundaboutHandbookChecks(string[] args)
    {
        RoundaboutBetaChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Roundabout"));
        RoundaboutBetaChecks.VerifyGeometryInput(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Roundabout", "GeometryInput"));
        RoundaboutBetaChecks.VerifyInputExchange(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Roundabout", "InputExchange"));
        var rotaryOne = RoundaboutAnalysis.Calculate(RoundaboutExamples.Load(1));
        var rotaryTwo = RoundaboutAnalysis.Calculate(RoundaboutExamples.Load(2));
        Near(rotaryOne.Delay, 59.03, .012, "제11장 예제 1 교차로 평균제어지체");
        Near(rotaryTwo.Delay, 17.46, .012, "제11장 예제 2 교차로 평균제어지체");
        Near(rotaryOne.Delay, 59.02843963559225, 1e-9, "제11장 1차로 교환 파일 베타 평균제어지체");
        Near(rotaryTwo.Delay, 17.4584107640454, 1e-9, "제11장 2차로 교환 파일 베타 평균제어지체");
        Check(rotaryOne.Los == "F" && rotaryTwo.Los == "C" && rotaryTwo.Approaches.All(a => a.Lanes.Count == 2),
            "제11장 예제 1·2 서비스수준 및 두 진입차로");
        Near(rotaryOne.MaximumSaturation, 1.160, .001, "제11장 예제 1 최대 포화도");
        Near(rotaryTwo.MaximumSaturation, .734, .001, "제11장 예제 2 최대 포화도");
        Check(rotaryOne.Approaches[2].Bypass is not null && rotaryTwo.Approaches[2].Bypass is not null, "제11장 양보·비양보 우회용량");
        var pedestrianRoundabout = new RoundaboutInput
        {
            PeakHourFactor = 1,
            Approaches =
            [
                new("북측", 1, 1, 0, RoundaboutBypass.None, [new(1, 200, 0)]),
                new("동측", 1, 1, 0, RoundaboutBypass.None, []),
                new("남측", 1, 1, 150, RoundaboutBypass.Yield, [new(0, 150, 0), new(1, 100, 0, true)]),
                new("서측", 1, 1, 0, RoundaboutBypass.None, [new(0, 270, 0)]),
            ],
        };
        foreach (var form in Enum.GetValues<RoundaboutForm>())
        {
            var laneCount = form == RoundaboutForm.TwoLanes ? 2 : 1;
            var roads = pedestrianRoundabout.Approaches.Select(a => a with { EntryLanes = laneCount, ConflictLanes = laneCount }).ToArray();
            var expectedEntryFactor = laneCount == 1 ? .8825 : .8385;
            var immediate = RoundaboutAnalysis.Calculate(pedestrianRoundabout with { Form = form, Approaches = roads }).Approaches[2];
            Near(immediate.Conflict, 470, 1e-9, "제11장 진입 상충교통류율");
            Near(immediate.PedestrianFactor, expectedEntryFactor, 1e-12, "제11장 표 11-9와 식 11-20 양선형 보간");
            Near(immediate.BypassConflict, 200, 1e-9, "제11장 식 11-19 양보형 우회 상충교통류율");
            var expectedYieldFactor = laneCount == 1 ? .84 : .82;
            Near(immediate.BypassPedestrianFactor, expectedYieldFactor, 1e-12, "제11장 우회 보행 보정");
            Near(immediate.Bypass?.Capacity, 1430 * Math.Exp(-.0007 * 200) * expectedYieldFactor, 1e-9,
                "제11장 양보형 우회용량");
            roads[2] = roads[2] with { Bypass = RoundaboutBypass.Free, Pedestrians = 300 };
            var freeBypass = RoundaboutAnalysis.Calculate(pedestrianRoundabout with { Form = form, Approaches = roads }).Approaches[2];
            var expectedFreeFactor = laneCount == 1 ? .66 : .65;
            Near(freeBypass.BypassConflict, 0, 1e-9, "제11장 비양보형의 우회 상충 없음");
            Near(freeBypass.BypassPedestrianFactor, expectedFreeFactor, 1e-12, "제11장 비양보형 보행계수");
            Near(freeBypass.Bypass?.Capacity, 1430 * expectedFreeFactor, 1e-9, "제11장 비양보형 우회용량");
            roads[2] = roads[2] with { Pedestrians = 400 };
            var atTableLimit = RoundaboutAnalysis.Calculate(pedestrianRoundabout with { Form = form, Approaches = roads }).Approaches[2];
            roads[2] = roads[2] with { Pedestrians = 401 };
            var overTableLimit = RoundaboutAnalysis.Calculate(pedestrianRoundabout with { Form = form, Approaches = roads }).Approaches[2];
            Near(overTableLimit.Bypass?.Capacity, atTableLimit.Bypass!.Capacity, 1e-9, "제11장 표 11-9 보행 상한 열");
            if (laneCount == 2)
            {
                roads[2] = roads[2] with { Pedestrians = 150, ConflictLanes = 1 };
                var singleConflictLane = RoundaboutAnalysis.Calculate(pedestrianRoundabout with { Form = form, Approaches = roads }).Approaches[2];
                var expectedCapacity = 1430 * Math.Exp(-.0007 * 470) * expectedEntryFactor;
                Near(singleConflictLane.Lanes[0].Capacity, expectedCapacity, 1e-9, "제11장 식 11-30 상충 1차로 왼쪽 용량");
                Near(singleConflictLane.Lanes[1].Capacity, expectedCapacity, 1e-9, "제11장 식 11-31 상충 1차로 오른쪽 용량");
            }
        }
        var rotaryShapes = new (int Count, RoundaboutForm Form, double Delay, string Los)[]
        {
            (3, RoundaboutForm.Mini, 4.356323051789909, "A"),
            (3, RoundaboutForm.OneLane, 3.725552538606224, "A"),
            (3, RoundaboutForm.TwoLanes, 3.006331074031714, "A"),
            (5, RoundaboutForm.Mini, 8.112420357674042, "A"),
            (5, RoundaboutForm.OneLane, 6.914328827980858, "A"),
            (5, RoundaboutForm.TwoLanes, 4.316307609377607, "A"),
            (6, RoundaboutForm.Mini, 14.970913464214568, "B"),
            (6, RoundaboutForm.OneLane, 12.534213101608866, "B"),
            (6, RoundaboutForm.TwoLanes, 5.936285401188262, "A"),
        };
        foreach (var (count, form, delay, los) in rotaryShapes)
        {
            var laneCount = form == RoundaboutForm.TwoLanes ? 2 : 1;
            var result = RoundaboutAnalysis.Calculate(new RoundaboutInput
            {
                Form = form,
                PeakHourFactor = .95,
                Approaches = Enumerable.Range(0, count).Select(i => new RoundaboutApproach(
                    $"접근로 {i + 1}", laneCount, laneCount, i * 25, RoundaboutBypass.None,
                    Enumerable.Range(1, count - 1).Select(offset =>
                        new RoundaboutMovement((i + offset) % count, 20 + i * 5 + offset * 7, 0)).ToArray())).ToArray(),
            });
            Near(result.Delay, delay, 1e-9, $"제11장 {count}지 {form} 베타 평균제어지체");
            Check(result.Los == los && result.Approaches.Count == count, "제11장 갈래와 서비스수준");
        }

        var losBoundaryApproaches = RoundaboutExamples.Blank().Approaches.ToArray();
        var losBoundaryInput = new RoundaboutInput { PeakHourFactor = 1, Approaches = losBoundaryApproaches };
        foreach (var (volume, overallLos, laneLos) in new (int Volume, string Overall, string Lane)[]
        {
            (721, "A", "A"), (722, "B", "B"), (921, "B", "B"), (922, "C", "C"),
            (1090, "C", "C"), (1091, "D", "D"), (1172, "D", "D"), (1173, "E", "E"),
            (1252, "E", "F"), (1253, "F", "F"),
            (1224, "E", "E"), (1225, "E", "E"), (1226, "E", "F"), (1400, "F", "F"),
        })
        {
            losBoundaryApproaches[0] = losBoundaryApproaches[0] with { Movements = [new(3, volume, 0)] };
            var result = RoundaboutAnalysis.Calculate(losBoundaryInput);
            Check(result.Los == overallLos && result.Approaches[0].Lanes[0].Los == laneLos && result.Approaches[0].Los == laneLos,
                $"제11장 표 11-4 지체·용량비 경계 {volume}대/시");
            Near(result.Approaches[0].Lanes[0].Demand, volume, 1e-9, "지체에 원래 진입 수요 사용");
        }
        var saturatedLaneRows = losBoundaryApproaches.Select(a => a with { EntryLanes = 2, ConflictLanes = 2, Movements = [] }).ToArray();
        var saturatedLaneInput = losBoundaryInput with { Form = RoundaboutForm.TwoLanes, Approaches = saturatedLaneRows };
        saturatedLaneRows[0] = saturatedLaneRows[0] with { Movements = [new(1, 1500, 0)] };
        saturatedLaneRows[2] = saturatedLaneRows[2] with { Movements = [new(1, 150, 0)] };
        var saturatedLaneResult = RoundaboutAnalysis.Calculate(saturatedLaneInput);
        Near(saturatedLaneResult.Approaches[2].Conflict, 1320, 1e-8, "혼자 과포화된 진입차로만 진입용량으로 제한");
        Near(saturatedLaneResult.Approaches[0].Lanes[0].Demand, 1500, 1e-8, "과포화 진입차로 지체에는 제한 전 수요 적용");
        Check(saturatedLaneResult.Approaches[0].Lanes[0].Los == "F" &&
            saturatedLaneResult.Approaches[0].Lanes[1].Demand == 0, "빈 차로로 과포화 전용 이동을 잘못 배분하지 않음");

        var iterativeRows = RoundaboutExamples.Blank().Approaches.ToArray();
        iterativeRows[0] = iterativeRows[0] with { Movements = [new(0, 900, 0)] };
        iterativeRows[2] = iterativeRows[2] with { Movements = [new(2, 900, 0)] };
        var iterativeResult = RoundaboutAnalysis.Calculate(losBoundaryInput with { Approaches = iterativeRows });
        foreach (var index in new[] { 0, 2 })
        {
            var approachResult = iterativeResult.Approaches[index];
            Near(approachResult.Lanes[0].Capacity, 1225 * Math.Exp(-.0012 * approachResult.Conflict), 1e-9,
                "반복 후 상충교통류율과 용량식 일치");
            Near(approachResult.Conflict, approachResult.Lanes[0].Capacity, 1, "서로 상충하는 두 과포화 접근로 수렴");
        }
        Check(iterativeResult.Notices.All(notice => !notice.Contains("수렴하지")), "정수 자릿수 수렴");

        var saturatedBypassRows = RoundaboutExamples.Blank().Approaches.ToArray();
        saturatedBypassRows[0] = saturatedBypassRows[0] with { Bypass = RoundaboutBypass.Free, Movements = [new(3, 1431, 0, true)] };
        var saturatedBypassResult = RoundaboutAnalysis.Calculate(losBoundaryInput with { Approaches = saturatedBypassRows });
        Check(saturatedBypassResult.MaximumSaturation > 1 && saturatedBypassResult.Approaches[0].Los == "F" &&
            saturatedBypassResult.Approaches[0].Bypass?.Los == "F", "우회로 포화도와 F 판정");

        var oneWayRoundabout = new RoundaboutInput
        {
            PeakHourFactor = 1,
            Approaches =
            [
                new("진입 전용", 1, 1, 0, RoundaboutBypass.None, [new(1, 100, 0), new(0, 29, 0)])
                    { Operation = RoundaboutApproachOperation.EntryOnly },
                new("진출 전용", 1, 1, 0, RoundaboutBypass.Free, [new(2, 110, 0), new(0, 7, 0, true)])
                    { Operation = RoundaboutApproachOperation.ExitOnly },
                new("양보 우회", 1, 1, 0, RoundaboutBypass.Yield, [new(0, 130, 0), new(1, 40, 0, true), new(3, 50, 0)]),
                new("양방향", 1, 1, 0, RoundaboutBypass.None, [new(1, 45, 0)]),
            ],
        };
        var oneWayResult = RoundaboutAnalysis.Calculate(oneWayRoundabout);
        Check(oneWayResult.Volume == 235 && oneWayResult.Notices.Any(notice => notice.Contains("4건") && notice.Contains("276")),
            "제11장 진입·진출 제한 및 제외 교통량");
        Check(oneWayResult.Approaches[1].Lanes.Count == 0 && oneWayResult.Approaches[1].Bypass is null &&
            oneWayResult.Approaches[1].Los == "—", "제11장 진출 전용은 진입 용량·지체 평가 대상에서 제외");
        Near(oneWayResult.Approaches[0].Conflict, 50, 1e-9, "제11장 진출 전용 접근로를 지나 계속 순환");
        Near(oneWayResult.Approaches[2].Conflict, 145, 1e-9, "제11장 진입 전용 출발과 진출 전용 도착 허용");
        Near(oneWayResult.Approaches[2].Bypass?.Capacity, 1430 * Math.Exp(-.0007 * 145), 1e-9,
            "제11장 진출 전용 접속부의 우회 합류 용량");
        var blockedBypass = oneWayRoundabout.Approaches.ToArray();
        blockedBypass[1] = blockedBypass[1] with { Operation = RoundaboutApproachOperation.EntryOnly };
        Check(RoundaboutAnalysis.Calculate(oneWayRoundabout with { Approaches = blockedBypass }).Approaches[2].Bypass is null,
            "제11장 진입 전용 접근로로 끝나는 우회로 제외");
        var noAllowedRoute = oneWayRoundabout.Approaches.Select(a => a with { Operation = RoundaboutApproachOperation.EntryOnly }).ToArray();
        var noAllowedResult = RoundaboutAnalysis.Calculate(oneWayRoundabout with { Approaches = noAllowedRoute });
        Check(noAllowedResult.Volume == 0 && noAllowedResult.Los == "—", "유효 동선이 없을 때 교차로 서비스수준 생략");

        var sharedTurnApproaches = Enumerable.Range(0, 6).Select(i => new RoundaboutApproach(
            $"접근로 {i + 1}", 2, 2, 0, RoundaboutBypass.None, [])).ToArray();
        sharedTurnApproaches[0] = sharedTurnApproaches[0] with
        {
            Movements = [new(0, 27, 3), new(1, 27, 0), new(2, 56, 14), new(3, 41, 0), new(4, 48, 0), new(5, 55, 0)],
            Lanes = [new(3.5, true, [1, 2, 3]), new(3.5, false, [2, 3, 4, 5])],
        };
        var sharedTurnInput = new RoundaboutInput { PeakHourFactor = .95, Form = RoundaboutForm.TwoLanes, Diameter = 45, Approaches = sharedTurnApproaches };
        var sharedTurnLanes = RoundaboutAnalysis.Calculate(sharedTurnInput).Approaches[0].Lanes;
        Near(sharedTurnLanes[0].Demand, 142.3 / .95, 1e-9, "제11장 복수 공용 방향의 환산교통량 평형");
        Near(sharedTurnLanes[1].Demand, 142.3 / .95, 1e-9, "제11장 복수 공용 방향의 환산교통량 평형");
        Near(sharedTurnLanes[0].Vehicles, 139.9 / .95, 1e-9, "제11장 왼쪽은 전용 유턴 중차량만 유지");
        Near(sharedTurnLanes[1].Vehicles, 131.1 / .95, 1e-9, "제11장 공용 방향의 중차량을 오른쪽에 배정");

        var rotaryExchangeFolder = Directory.CreateTempSubdirectory("khcm26-rotary-");
        try
        {
            var operationsFile = Path.Combine(rotaryExchangeFolder.FullName, "operations.khcs");
            var operationsProject = Path.ChangeExtension(operationsFile, ".khcm26");
            RoundaboutFiles.WriteOfficial(operationsFile, oneWayRoundabout);
            RoundaboutFiles.Write(operationsProject, RoundaboutFiles.Read(operationsFile));
            var operationReopened = RoundaboutFiles.Read(operationsProject);
            Check(operationReopened.Approaches.Select(a => a.Operation).SequenceEqual(oneWayRoundabout.Approaches.Select(a => a.Operation)),
                "제11장 운영 방식의 KHCS·자체 프로젝트 파일 교환");
            Near(operationReopened.Approaches.Sum(a => a.Movements.Sum(m => m.Passenger + m.Heavy)), 511, 1e-9,
                "제11장 분석 제외 교통량도 프로젝트 원입력에 보존");
            Near(RoundaboutAnalysis.Calculate(operationReopened).Delay, oneWayResult.Delay, 1e-9, "제11장 운영 방식 재열기 후 지체");
            for (var number = 1; number <= 2; number++)
            {
                var input = RoundaboutExamples.Load(number);
                if (number == 2)
                {
                    var roads = input.Approaches.ToArray();
                    roads[0] = roads[0] with
                    {
                        FromName = "북측 출발", ToName = "북측 도착", Operation = RoundaboutApproachOperation.EntryOnly,
                        Lanes = [new(3.6, true, [1]), new(3.7, false, [1, 2, 3])],
                    };
                    input = input with { Approaches = roads };
                }
                var exchange = Path.Combine(rotaryExchangeFolder.FullName, $"roundabout-export-{number}.khcs");
                var project = Path.ChangeExtension(exchange, ".khcm26");
                RoundaboutFiles.WriteOfficial(exchange, input);
                RoundaboutFiles.Write(project, RoundaboutFiles.Read(exchange));
                var reopened = RoundaboutFiles.Read(project);
                var approach = reopened.Approaches[0];
                Check(approach.Lanes?.Count == number, "제11장 진입 차로별 설정 보존");
                if (number == 2)
                    Check(approach.Operation == RoundaboutApproachOperation.EntryOnly && approach.FromName == "북측 출발" &&
                        approach.ToName == "북측 도착" && approach.Lanes![0] is { Width: 3.6, UTurn: true } &&
                        approach.Lanes[0].Destinations.SequenceEqual([1]), "제11장 차로 폭·유턴·목적지·운영 방식 재열기");
                var reopenedResult = RoundaboutAnalysis.Calculate(reopened);
                if (number == 1)
                    Near(reopenedResult.Delay, rotaryOne.Delay, 1e-9, "제11장 교환 파일 재열기와 계산");
                else
                {
                    var entryLanes = reopenedResult.Approaches[0].Lanes;
                    Near(entryLanes[0].Demand, 195 / .95, 1e-10, "제11장 진입 전용 유턴 제외 및 공용 승용차 배정");
                    Near(entryLanes[1].Demand, (9 + 358 + 101.6) / .95, 1e-10, "제11장 전용 진출 방향과 공용 중차량 배정");
                    Check(reopenedResult.Delay != rotaryTwo.Delay, "제11장 진출 방향 입력이 지체에 반영됨");
                    var unspecified = reopened.Approaches.ToArray();
                    unspecified[0] = approach with { Lanes = [new(3.6, false, []), new(3.7, false, [])] };
                    var fallback = RoundaboutAnalysis.Calculate(reopened with { Approaches = unspecified });
                    unspecified[0] = approach with { Lanes = null };
                    Near(fallback.Delay, RoundaboutAnalysis.Calculate(reopened with { Approaches = unspecified }).Delay, 1e-9,
                        "허용 차로가 없는 기존 이동의 기본 배분");
                    Check(fallback.Notices.Any(notice => notice.Contains("기본 차로 배분")), "기본 배분 안내");
                }
                if (args.Length == 1) File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
            }
        }
        finally { rotaryExchangeFolder.Delete(true); }
        if (args.Length == 1)
            for (var i = 1; i <= 2; i++)
            {
                var file = Path.Combine(args[0], $"roundabout-example-{i}.khcm26");
                RoundaboutFiles.Write(file, RoundaboutExamples.Load(i));
                Check(RoundaboutFiles.IsRoundabout(file), "제11장 프로젝트 형식");
                Near(RoundaboutAnalysis.Calculate(RoundaboutFiles.Read(file)).Delay, i == 1 ? rotaryOne.Delay : rotaryTwo.Delay, 1e-9,
                    "제11장 프로젝트 저장 및 재열기");
            }
        Console.WriteLine($"제11장 회전교차로 예제 1·2 · {rotaryOne.Delay:F4}초/대 {rotaryOne.Los} · {rotaryTwo.Delay:F4}초/대 {rotaryTwo.Los} · 3·5·6지와 차로별 허용 동선·진입 및 진출 전용 검증 통과");
    }
}
