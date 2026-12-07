using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunUnsignalizedHandbookChecks(string[] args)
    {
        UnsignalizedBetaChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Unsignalized"));
        UnsignalizedBetaChecks.VerifyRoadGeometry(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Unsignalized", "RoadGeometry"));
        UnsignalizedBetaChecks.VerifyInputExchange(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Unsignalized", "InputExchange"));
        var one = UnsignalizedAnalysis.Calculate(UnsignalizedExamples.Load(1));
        Check(one.Observed == 900 && one.Grade == "B", "예제 1 교통량·LOS");
        Near(one.Adjusted, 929.6, 1e-8, "공식 1.0 보정교통량");
        Near(one.WorstDelay, 10.1, 0.05, "편람 597쪽 최대 운영지체");
        Near(one.WorstDelay, 10.0834047348, 1e-8, "제10장 예제 1 그림 10-9 최대 지체");
        Near(one.WeightedDelay, 9.4207571445, 1e-8, "제10장 예제 1 그림 10-9 참고 지체");
        Check(one.Movements.Length == 6 && one.Movements.All(m => m.Source != Approach.North), "3지 비활성 이동류");

        var two = UnsignalizedAnalysis.Calculate(UnsignalizedExamples.Load(2));
        var critical = two.LaneGroups.MaxBy(group => group.Delay)!;
        Check(two.Grade == "C" && critical.Source == Approach.South && critical.Turns.SequenceEqual([Turn.Left]), "예제 2 최대 차로군");
        Near(two.Adjusted, 1222.2, 1e-8, "공식 1.0 예제 2 보정교통량");
        Near(two.WorstDelay, 15.4841035197, 1e-8, "제10장 예제 2 그림 10-5 및 10-9 최대 지체");
        Near(two.WeightedDelay, 13.0485108724, 1e-8, "제10장 예제 2 그림 10-5 및 10-9 참고 지체");
        var criticalMovement = two.Movements.Single(m => m.Source == Approach.South && m.Turn == Turn.Left);
        Near(criticalMovement.Delay, critical.Delay, 1e-10, "전용 차로군과 해당 이동류 운영지체 일치");
        Check(criticalMovement.Grade == critical.Grade && two.Movements.Single(m => m.Source == Approach.East && m.Turn == Turn.Through).Delay is null,
            "이동류 서비스수준 및 우선통행 이동류의 지체 미산정");
        Near(UnsignalizedAnalysis.OperatingDelay(611, 205, 1), 13.86, 0.02, "편람 604쪽 V8–V9 식");
        Near(UnsignalizedAnalysis.OperatingDelay(564, 164, 1), 13.99, 0.02, "편람 604쪽 V10–V12 식");

        var three = UnsignalizedAnalysis.Calculate(UnsignalizedExamples.Load(3));
        Check(three.Grade == "C" && three.ConflictGrade == "B" && three.Major == MajorAxis.EastWest, "무통제 교통량 기준 우선");
        Near(three.Adjusted, 775.8, 1e-8, "공식 1.0 예제 3 보정교통량");
        Near(three.MajorShare * 100, 50.8, 0.05, "공식 1.0 예제 3 주도로 비율");
        Near(three.Conflicts, 116.99063999999998, 1e-9, "제10장 예제 3 교환 파일 베타 상충횟수");
        var rounded = three.Movements.Sum(movement => Math.Ceiling(movement.Demand.Adjusted));
        Check(rounded == 780, "편람 605~606쪽 이동류 올림 합계");
        Check(UnsignalizedAnalysis.Calculate(UnsignalizedInput.Empty()).Grade is null, "무수요 등급 판정");

        var conflictInput = UnsignalizedInput.Empty() with
        {
            Approaches =
            [
                new ApproachInput(LanePlan.Shared, new Traffic(10), new Traffic(10), new Traffic(10)),
                new ApproachInput(LanePlan.Shared, new Traffic(10), new Traffic(200), new Traffic(40)),
                new ApproachInput(LanePlan.Shared, new Traffic(), new Traffic(50), new Traffic(70)),
                new ApproachInput(LanePlan.Shared, new Traffic(30), new Traffic(400), new Traffic(60)),
            ],
        };
        foreach (var (twoLanes, majorRightLane, wide, right, majorLeft, through, left) in
            new (bool TwoLanes, bool Dedicated, bool Wide, int Right, int MajorLeft, int Through, int Left)[]
            {
                (false, false, false, 220, 460, 720, 840),
                (false, false, true,  220, 400, 720, 760),
                (false, true,  false, 200, 460, 700, 820),
                (false, true,  true,  200, 400, 700, 760),
                (true,  false, false, 120, 460, 720, 780),
                (true,  false, true,  120, 400, 720, 760),
                (true,  true,  false, 100, 460, 700, 760),
                (true,  true,  true,  100, 400, 700, 760),
            })
        {
            var result = UnsignalizedAnalysis.Calculate(conflictInput with
            {
                TwoLaneMajor = twoLanes, MajorRightTurnLane = majorRightLane, MinorExemptRightTurn = wide,
            });
            double? Conflict(Approach direction, Turn turn) =>
                result.Movements.Single(m => m.Source == direction && m.Turn == turn).Conflict;
            Near(Conflict(Approach.North, Turn.Right), right, 1e-12, "그림 10-5 유형 1 부도로 우회전");
            Near(Conflict(Approach.East, Turn.Left), majorLeft, 1e-12, "그림 10-5 유형 2 주도로 좌회전");
            Near(Conflict(Approach.North, Turn.Through), through, 1e-12, "그림 10-5 유형 3 부도로 직진");
            Near(Conflict(Approach.North, Turn.Left), left, 1e-12, "그림 10-5 유형 4 부도로 좌회전");
        }

        Near(one.Movements.Single(m => m.Source == Approach.South && m.Turn == Turn.Right).Conflict,
            270, 1e-8, "그림 10-5 예제 1 부도로 우회전");
        Near(two.Movements.Single(m => m.Source == Approach.North && m.Turn == Turn.Left).Conflict,
            912.4, 1e-8, "그림 10-5 예제 2 북측 좌회전 원정밀도");
        Near(two.Movements.Single(m => m.Source == Approach.South && m.Turn == Turn.Left).Conflict,
            833.6, 1e-8, "그림 10-5 예제 2 남측 좌회전 원정밀도");

        var observedLaneRows = (ApproachInput[])conflictInput.Approaches.Clone();
        observedLaneRows[(int)Approach.East] = observedLaneRows[(int)Approach.East] with
        {
            Through = new Traffic(200, 20), RightmostThrough = new Traffic(60, 10),
        };
        observedLaneRows[(int)Approach.West] = observedLaneRows[(int)Approach.West] with { RightmostThrough = new Traffic() };
        var observedLanes = conflictInput with { TwoLaneMajor = true, Approaches = observedLaneRows };
        var observedResults = UnsignalizedAnalysis.Calculate(observedLanes);
        var unobservedLanes = observedLanes with
        {
            Approaches = observedLaneRows.Select(row => row with { RightmostThrough = null }).ToArray(),
        };
        var unobservedResults = UnsignalizedAnalysis.Calculate(unobservedLanes);
        double? RightConflict(UnsignalizedResult result, Approach approach) =>
            result.Movements.Single(m => m.Source == approach && m.Turn == Turn.Right).Conflict;
        Near(RightConflict(observedResults, Approach.North), 138, 1e-12, "차종 환산 후 전체 직진의 절반과 우회전 상충을 합산");
        Near(RightConflict(observedResults, Approach.South), 230, 1e-12, "기존 관측값 0이 있어도 전체 직진의 절반");
        Check(observedResults.Movements.SequenceEqual(unobservedResults.Movements) &&
            observedResults.Grade == unobservedResults.Grade && observedResults.WorstDelay == unobservedResults.WorstDelay &&
            observedResults.Adjusted == unobservedResults.Adjusted, "기존 오른쪽 차로 관측값은 계산에 영향 없음");
        Check(observedResults.Notices.SequenceEqual(unobservedResults.Notices) &&
            observedResults.Notices.Any(note => note.Contains("전체 직진 교통량의 절반")), "절반 배분 안내");
        Near(RightConflict(UnsignalizedAnalysis.Calculate(observedLanes with { TwoLaneMajor = false }), Approach.North),
            256, 1e-12, "1×1형에서 전체 주도로 직진 교통량 적용");

        var resistanceCases = new (int Volume, double Coefficient)[]
        {
            (0, 1), (144, .94), (360, .82), (720, .58), (1080, .31), (1296, .14),
            (1404, .035), (1439, .07 / 72), (1440, 0), (1441, 0), (1728, 0),
        };
        foreach (var (volume, coefficient) in resistanceCases)
        {
            var result = UnsignalizedAnalysis.Calculate(UnsignalizedInput.Empty() with
            {
                Approaches =
                [
                    ApproachInput.Empty with { Through = new Traffic(100), Right = new Traffic(100) },
                    ApproachInput.Empty with { Left = new Traffic(volume) },
                    ApproachInput.Empty, ApproachInput.Empty,
                ],
            });
            var majorLeft = result.Movements.Single(m => m.Source == Approach.East && m.Turn == Turn.Left);
            var group = result.LaneGroups.Single(m => m.Source == Approach.North);
            Near(majorLeft.Potential, 1440, 1e-8, "식 10-1의 무상충 잠재용량");
            Near(majorLeft.Impedance, coefficient, 1e-12, "그림 10-9 저항계수 및 사이값");
            Check(group.Demand == 200, "공용 차로군의 직진·우회전 수요 유지");
            if (volume >= 1440)
            {
                var blocked = result.Movements.Single(m => m.Source == Approach.North && m.Turn == Turn.Through);
                Check(group.Capacity == 0 && group.Grade == "F" && result.Grade == "F" &&
                      double.IsPositiveInfinity(group.Delay) && double.IsPositiveInfinity(result.WeightedDelay!.Value),
                    "용량 0인 공용 차로군의 수요·지체·서비스수준");
                Check(blocked.Capacity == 0 && blocked.Delay is double delay && double.IsPositiveInfinity(delay) && blocked.Grade == "F",
                    "용량 0인 이동류의 지체와 서비스수준");
            }
            else
                Check(group.Capacity > 0 && double.IsFinite(group.Delay), "포화 직전에도 운영지체 산정");
        }
        var separatedArms = new[]
        {
            ApproachInput.Empty with { Lanes = LanePlan.RightExclusive, Through = new Traffic(100), Right = new Traffic(100) },
            ApproachInput.Empty with { Left = new Traffic(1440) },
            ApproachInput.Empty, ApproachInput.Empty,
        };
        var separatedInput = UnsignalizedInput.Empty() with { Approaches = separatedArms };
        var separateLaneResult = UnsignalizedAnalysis.Calculate(separatedInput);
        Check(separateLaneResult.LaneGroups.Single(g => g.Source == Approach.North && g.Turns.Contains(Turn.Right)).Capacity > 0,
            "직진이 막혀도 전용 우회전 차로군의 용량 유지");
        separatedArms[0] = separatedArms[0] with { Lanes = LanePlan.Shared, Through = new Traffic() };
        var zeroDemandResult = UnsignalizedAnalysis.Calculate(separatedInput);
        Check(zeroDemandResult.LaneGroups.Single(g => g.Source == Approach.North).Capacity > 0,
            "교통량 0인 무용량 이동류는 공용차로를 막지 않음");
        Check(zeroDemandResult.Movements.Single(m => m.Source == Approach.North && m.Turn == Turn.Through) is { Delay: null, Grade: null },
            "수요가 없는 이동류의 지체와 서비스수준 미산정");

        var uncontrolled = UnsignalizedInput.Empty() with { Control = ControlType.Uncontrolled };
        foreach (var (share, step, slope) in new[] { (55, 320, 0.1508), (65, 360, 0.1487), (75, 400, 0.1326) })
            for (var gradeIndex = 0; gradeIndex < 5; gradeIndex++)
                foreach (var offset in new[] { -1, 0, 1 })
                {
                    var total = step * (gradeIndex + 1) + offset;
                    var northVolume = total * share / 100;
                    var result = UnsignalizedAnalysis.Calculate(uncontrolled with
                    {
                        Approaches =
                        [
                            ApproachInput.Empty with { Through = new Traffic(northVolume) },
                            ApproachInput.Empty with { Through = new Traffic(total - northVolume) },
                            ApproachInput.Empty,
                            ApproachInput.Empty,
                        ],
                    });
                    var expected = ((char)('A' + gradeIndex + (offset > 0 ? 1 : 0))).ToString();
                    Check(result.Grade == expected, $"표 10-4 교통량 등급 · {share}% · {total}대/시");
                    Near(result.Conflicts, total * slope, 1e-9, "표 10-3 상충횟수");
                }

        foreach (var (ratio, slope, demand) in new (double Ratio, double Slope, Traffic[] Demand)[]
        {
            (0.60, 0.1487, [new(3, 9), new(10, 4), new(6, 8), new(2, 4)]),
            (0.70, 0.1326, [new(22, 8), new(11, 6), new(18, 11), new(10, 0)]),
        })
        {
            var result = UnsignalizedAnalysis.Calculate(uncontrolled with
            {
                Approaches = demand.Select(traffic => ApproachInput.Empty with { Through = traffic }).ToArray(),
            });
            Near(result.MajorShare, ratio, 1e-12, "환산교통량 기준 주도로 비율");
            Near(result.Conflicts, result.Adjusted * slope, 1e-12, "중차량 포함 시 정확한 60%·70% 계수 경계");
        }

        var temporary = Directory.CreateTempSubdirectory("khcm26-verify-");
        try
        {
            var input = UnsignalizedExamples.Load(1);
            var official = Path.Combine(temporary.FullName, "공식예제.khcs");
            var saved = Path.Combine(temporary.FullName, "사본.khcm26");
            var lines = new List<string>
            {
                "2026KHCS-UNSIGNAL|v1", "SectionName=" + input.Name, "Type=1", "Leg=3", "MissingAp=0",
                "MajorAxis=1", "LaneFormat=0", "MajRtLane=0", "MinWideRt=0", "Period=1.0",
            };
            for (var index = 0; index < 4; index++)
            {
                var row = input.Approaches[index];
                var prefix = $"AP{index + 1}_";
                lines.AddRange([$"{prefix}LL={row.Left.Light}", $"{prefix}LT={row.Through.Light}", $"{prefix}LR={row.Right.Light}",
                    $"{prefix}HL={row.Left.Heavy}", $"{prefix}HT={row.Through.Heavy}", $"{prefix}HR={row.Right.Heavy}", $"{prefix}CFG={(int)row.Lanes}"]);
            }
            File.WriteAllLines(official, lines, new UTF8Encoding(true));
            var original = File.ReadAllBytes(official);
            var imported = UnsignalizedFiles.Read(official);
            var expectedWithBlankGeometry = input with { KhcsGeometry = new("", "", "", "", "", "") };
            Check(imported with { Approaches = input.Approaches } == expectedWithBlankGeometry && imported.Approaches.SequenceEqual(input.Approaches),
                "공식 형식 입력 복원");
            UnsignalizedFiles.Write(saved, imported);
            var reopened = UnsignalizedFiles.Read(saved);
            Check(reopened with { Approaches = input.Approaches } == expectedWithBlankGeometry && reopened.Approaches.SequenceEqual(input.Approaches), "저장 후 입력 복원");
            Near(UnsignalizedAnalysis.Calculate(reopened).WorstDelay, one.WorstDelay!.Value, 1e-12, "다시 연 파일 재계산");
            try
            {
                UnsignalizedFiles.Write(official, input);
                throw new Exception("공식 파일 덮어쓰기 허용");
            }
            catch (InvalidDataException) { }
            Check(original.SequenceEqual(File.ReadAllBytes(official)), "공식 원본 변경");
            var extended = imported with { KhcsGeometry = new UnsignalizedKhcsGeometry(MajorWidth: "3.75") };
            UnsignalizedFiles.Write(saved, extended);
            var exchange = Path.Combine(temporary.FullName, "교환.khcs");
            UnsignalizedFiles.WriteOfficial(exchange, UnsignalizedFiles.Read(saved));
            var exchanged = UnsignalizedFiles.Read(exchange);
            Check(exchanged with { Approaches = input.Approaches } == extended with { Approaches = input.Approaches } &&
                exchanged.Approaches.SequenceEqual(extended.Approaches), "비신호교차로 KHCS 교환과 비활성 도로 제원 보존");

            var missingWestbound = UnsignalizedExamples.Load(2) with { Missing = Approach.East };
            var hidden = (int)Approach.East;
            var hiddenBase = missingWestbound.Approaches[hidden] with { Lanes = LanePlan.AllExclusive };
            foreach (var hiddenLanes in new[] { hiddenBase with { AdditionalLanes = 1 },
                hiddenBase with { CustomLaneMarkings = [SignalTurn.Left, SignalTurn.Left | SignalTurn.Through] } })
            {
                var approaches = (ApproachInput[])missingWestbound.Approaches.Clone();
                approaches[hidden] = hiddenLanes;
                var withHidden = missingWestbound with { Approaches = approaches };
                UnsignalizedFiles.Write(saved, withHidden);
                var loaded = UnsignalizedFiles.Read(saved);
                UnsignalizedFiles.WriteOfficial(exchange, loaded);
                var roundTrip = UnsignalizedFiles.Read(exchange);
                Check(roundTrip.Missing == Approach.East && roundTrip.Approaches[hidden] == ApproachInput.Empty &&
                    UnsignalizedAnalysis.Calculate(loaded).Adjusted == UnsignalizedAnalysis.Calculate(missingWestbound).Adjusted &&
                    UnsignalizedAnalysis.Calculate(roundTrip).Adjusted == UnsignalizedAnalysis.Calculate(missingWestbound).Adjusted,
                    "삭제된 접근로의 추가 차로·사용자 지정 표시가 3지 분석 및 KHCS 변환을 막지 않음");
                Check(loaded.Approaches[hidden].Lanes == hiddenLanes.Lanes &&
                    loaded.Approaches[hidden].AdditionalLanes == hiddenLanes.AdditionalLanes &&
                    (loaded.Approaches[hidden].CustomLaneMarkings ?? []).SequenceEqual(hiddenLanes.CustomLaneMarkings ?? []),
                    "KHCS 변환 뒤 자체 파일에서 WB 복원용 차로 정보 유지");
                try
                {
                    UnsignalizedFiles.CheckKhcsLaneCounts(loaded with { Missing = null });
                    throw new InvalidOperationException("WB 복원 뒤 활성 사용자 지정 차로의 KHCS 변환 허용");
                }
                catch (InvalidDataException) { }
            }

            UnsignalizedFiles.Write(saved, observedLanes);
            var observedReopened = UnsignalizedFiles.Read(saved);
            Check(observedReopened.Approaches.SequenceEqual(observedLanes.Approaches), "자체 프로젝트의 오른쪽 차로 관측값 저장·재열기");
            Near(RightConflict(UnsignalizedAnalysis.Calculate(observedReopened), Approach.North), 138, 1e-12,
                "기존 관측값을 재열기해도 절반 배분");
            UnsignalizedFiles.WriteOfficial(exchange, observedReopened);
            var observedExchange = UnsignalizedFiles.Read(exchange);
            Check(observedExchange.Approaches.SequenceEqual(unobservedLanes.Approaches),
                "관측값 제외 KHCS 교환에서 전체 직진 교통량 유지");
            Near(RightConflict(UnsignalizedAnalysis.Calculate(observedExchange), Approach.North), 138, 1e-12,
                "KHCS 재열기에서 절반 배분 적용");

            var threeArmBase = UnsignalizedExamples.Load(2);
            var threeArmCases = new (Approach Missing, MajorAxis Major, double Adjusted, double Delay, double Conflict, string StopGrade)[]
            {
                (Approach.North, MajorAxis.EastWest, 779.4, 11.6999102392, 103.34844, "B"),
                (Approach.East, MajorAxis.NorthSouth, 428.2, 9.5038821287, 56.779320000000006, "A"),
                (Approach.South, MajorAxis.EastWest, 727.6, 9.2551164691, 96.479759999999985, "A"),
                (Approach.West, MajorAxis.NorthSouth, 509.2, 9.5264659885, 75.71804, "A"),
            };
            foreach (var (missing, major, adjusted, delay, conflict, stopGrade) in threeArmCases)
                foreach (var kind in Enum.GetValues<ControlType>())
                {
                    var project = threeArmBase with { Missing = missing, Major = major, Control = kind };
                    UnsignalizedFiles.Write(saved, project);
                    var restored = UnsignalizedFiles.Read(saved);
                    Check(restored.Approaches.SequenceEqual(threeArmBase.Approaches), "자체 프로젝트의 비활성 조사값 복원");
                    UnsignalizedFiles.WriteOfficial(exchange, restored);
                    var normalized = UnsignalizedFiles.Read(exchange);
                    Check(normalized.Missing == missing && normalized.Major == major && normalized.Control == kind,
                        "3지 교차로의 형상·주도로·제어 방식 보존");
                    foreach (var approach in Enum.GetValues<Approach>())
                    {
                        var row = normalized.Approaches[(int)approach];
                        var expectedLanes = approach == missing ? LanePlan.Shared : project.Approaches[(int)approach].Lanes;
                        Check(row.Lanes == expectedLanes, "KHCS에서 활성 접근로 차로 구성만 보존");
                        foreach (var turn in Enum.GetValues<Turn>())
                        {
                            var expected = project.Exists(approach, turn) ? project.Approaches[(int)approach].For(turn) : new Traffic();
                            Check(row.For(turn) == expected, "KHCS에 활성 이동류 교통량만 내보내기");
                        }
                    }

                    var result = UnsignalizedAnalysis.Calculate(normalized);
                    Check(result.Movements.Length == 6, "3지 교차로의 활성 이동류 수");
                    Near(result.Adjusted, adjusted, 1e-8, "3지 교차로 보정교통량 베타 비교");
                    if (kind == ControlType.TwoWayStop)
                    {
                        Near(result.WorstDelay, delay, 1e-8, "3지 양방향 정지 그림 10-9 최대 지체");
                        Check(result.Grade == stopGrade, "3지 양방향 정지 서비스수준 베타 비교");
                    }
                    else
                    {
                        Near(result.Conflicts, conflict, 1e-8, "3지 무통제 상충횟수 베타 비교");
                        Check(result.Grade == "B", "3지 무통제 서비스수준 베타 비교");
                    }
                }

            File.WriteAllText(official, "2026KHCS-SIGNAL|v1");
            try
            {
                UnsignalizedFiles.Read(official);
                throw new Exception("지원하지 않는 시설이 열림");
            }
            catch (InvalidDataException) { }
            if (args.Length == 1)
            {
                Directory.CreateDirectory(args[0]);
                File.WriteAllLines(Path.Combine(args[0], "unsignalized-example.khcs"), lines, new UTF8Encoding(true));
                UnsignalizedFiles.Write(Path.Combine(args[0], "unsignalized-example.khcm26"), imported);
                for (var number = 1; number <= 3; number++)
                    UnsignalizedFiles.WriteOfficial(Path.Combine(args[0], $"unsignalized-export-{number}.khcs"),
                        number == 1 ? extended : UnsignalizedExamples.Load(number));
            }
        }
        finally { temporary.Delete(true); }

        Console.WriteLine("제10장 예제 3건 · 그림 10-5 상충 및 오른쪽 차로 직진 절반 배분 · 그림 10-9와 용량 0 · 표 10-3·10-4 경계 · 3지 방위별 8건 · 파일 왕복 검증 통과");
    }
}
