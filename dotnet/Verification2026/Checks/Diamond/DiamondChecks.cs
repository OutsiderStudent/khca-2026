using System.Globalization;
using Khcm.Edition2026;

internal static class DiamondChecks
{
    public static void Run(string folder)
    {
        var cases = Rows(folder, "beta-results.csv");
        Check(cases.Length == 26, "베타 비교 사례 수");
        var laneGroups = Rows(folder, "lane-groups.csv").ToLookup(row => row[0]);
        var routes = Rows(folder, "routes.csv");
        Check(laneGroups.Count == 5 && laneGroups.Sum(group => group.Count()) == 55 && routes.Length == 14, "베타 차로군·기종점 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-diamond-beta-");
        try
        {
            var exchange = Path.Combine(work.FullName, "diamond.khcs");
            var project = Path.Combine(work.FullName, "diamond.khcm26");
            foreach (var row in cases)
            {
                var name = row[0];
                var input = DiamondFiles.Read(Path.Combine(folder, name + ".khcs"));
                if (name == "route-invalid")
                {
                    Reject(() => DiamondAnalysis.Calculate(input), "기종점 I");
                    continue;
                }
                if (name == "length-199.99")
                {
                    var previous = File.ReadAllBytes(exchange);
                    Reject(() => DiamondFiles.WriteOfficial(exchange, input), "소수 길이");
                    Check(previous.SequenceEqual(File.ReadAllBytes(exchange)), "소수 길이 내보내기 중 기존 파일 보존");
                    DiamondFiles.Write(project, input);
                    var local = DiamondFiles.Read(project);
                    Near(local.LinkLength, 199.99, "내부링크 소수 길이 보존");
                    var localResult = DiamondAnalysis.Calculate(local);
                    Check(localResult.Groups.Any(group => group.GreenLoss > 0), "실제 길이가 200m 미만인 구간의 추가 손실");
                    Near(localResult.Delay, 59.39540746756174, "199.99m의 추가녹색손실");
                    Near(Number(row[1]), 47.029265611001165, "베타에 저장된 200m의 추가녹색손실");
                    continue;
                }
                DiamondFiles.WriteOfficial(exchange, input);
                var copy = DiamondFiles.Read(exchange);
                Check(copy.Approaches.SequenceEqual(input.Approaches) && copy.Signals.SequenceEqual(input.Signals)
                    && copy with { Approaches = input.Approaches, Signals = input.Signals } == input, name + " 파일 왕복");
                var result = DiamondAnalysis.RequiresIndependentAnalysis(copy.LinkLength)
                    ? DiamondAnalysis.CalculateBetaComparison(copy) : DiamondAnalysis.Calculate(copy);
                if (name is "shared-right-1" or "shared-right-10")
                {
                    var group = result.Groups.Single(row => row.Group.Leg == DiamondLeg.WestRoad).Group;
                    Check(group.Code == "TR" && !group.EffectiveExclusive, name + " 수요를 초과하는 여과 교통량");
                    var approach = input.Approaches.Single(candidate => candidate.Leg == DiamondLeg.WestRoad);
                    Near(group.Demand, (approach.Through * approach.ThroughUse + approach.Right) / input.PeakHourFactor,
                        name + " 직진·우회전 수요 보존");
                    continue;
                }
                Near(result.Delay, Number(row[1]), name + " 평균제어지체");
                Check(result.Los == row[2], name + " 서비스수준");
                foreach (var expected in laneGroups[name])
                {
                    var group = result.Groups.Single(candidate => GroupName(candidate.Group) == $"{expected[1]}:{expected[2]}").Group;
                    Check(group.Lanes == Number(expected[3]), name + " 차로군 차로수");
                    Near(group.Demand, Number(expected[4]), name + " 차로군 보정교통량");
                    Near(group.SaturationFlow, Number(expected[5]), name + " 차로군 포화교통류율");
                }
                if (name == "route-all")
                    foreach (var expected in routes)
                    {
                        var od = result.Routes.Single(route => route.Code == expected[0]);
                        Near(od.Demand, Number(expected[1]), "표 9-3 기종점 " + od.Code);
                        Check(string.Join(';', od.Path.Select(GroupName)) == expected[2], "식 9-11 통과 차로군 " + od.Code);
                    }
            }
        }
        finally { work.Delete(true); }

        var queueBase = DiamondFiles.Read(Path.Combine(folder, "initial-0.khcs"));
        foreach (var (initialQueue, uniform, extra) in new[]
        {
            (68.82, 37.649702204495171, 80.145235770954073),
            (68.84, 37.65, 80.191823325887427),
        })
        {
            var input = queueBase with { Signals = queueBase.Signals.Select(signal => signal is { Leg: DiamondLeg.WestRoad, Group: "TR" }
                ? signal with { InitialQueue = initialQueue } : signal).ToArray() };
            var group = DiamondAnalysis.Calculate(input).Groups.Single(row => row.Group.Leg == DiamondLeg.WestRoad);
            Near(group.UniformDelay, uniform, "초기 대기행렬 해소 경계의 균일지체");
            Near(group.QueueDelay, extra, "초기 대기행렬 해소 경계의 추가지체");
        }
        foreach (var (extension, initialQueue, green, delay) in new[]
        {
            (2.3, 0d, 100d, .13720079814675823),
            (2.3, 30d, 100d, 1.8188668447688345),
            (3.7, 30d, 101.4, 1.7650591847285426),
        })
        {
            var input = queueBase with { GreenExtension = extension, Signals = queueBase.Signals.Select(signal =>
                signal is { Leg: DiamondLeg.WestLink, Group: "LT" } ? signal with { Green = 100, InitialQueue = initialQueue } : signal).ToArray() };
            var group = DiamondAnalysis.Calculate(input).Groups.Single(row => row.Group is { Leg: DiamondLeg.WestLink, Code: "LT" });
            Near(group.EffectiveGreen, green, "식 9-7 진행연장 반영 유효녹색");
            Near(group.UniformDelay, 0, "적색시간 0일 때 균일지체 0");
            Near(group.Delay, delay, "전 주기 녹색과 초기 대기행렬의 베타 차로군 지체");
        }

        var singlePoint = Path.Combine(folder, "kind-1.khcs");
        Reject(() => DiamondFiles.Read(singlePoint), "제8장 신호교차로");
        var signalDraft = DiamondFiles.ReadSinglePointSignalDraft(singlePoint);
        Check(signalDraft is { Name: "kind-1", StartupLoss: 2.3, Extension: 2, Stages.Count: 0, Approaches.Count: 0 },
            "1점 교차형 기본정보 및 내부 링크 자료의 미변환");
        Check(DiamondFiles.ReadSinglePointSignalDraft(Path.Combine(folder, "length-200.khcs")) is null,
            "2점 교차형은 제9장에 남음");
        var freshSinglePoint = Path.Combine(folder, "kind-1-fresh.khcs");
        var freshDraft = DiamondFiles.ReadSinglePointSignalDraft(freshSinglePoint);
        Check(freshDraft is { Name: "1점 교차형 시험", Surveyor: "조사 담당자", SinglePointSurveyTime: "07:00~08:00",
            Hour: 7, StartupLoss: 2.3, Extension: 2, Stages.Count: 0, Approaches.Count: 0 },
            "베타 1점 신규 저장에서 조사시간과 공통정보 이관");
        var draftFolder = Directory.CreateTempSubdirectory("khcm26-diamond-single-point-");
        try
        {
            var source = Path.Combine(draftFolder.FullName, "single-point.khcs");
            File.Copy(singlePoint, source);
            var sourceBytes = File.ReadAllBytes(source);
            var destination = Path.Combine(draftFolder.FullName, "signal-draft.khcm26");
            SignalFiles.Write(destination, DiamondFiles.ReadSinglePointSignalDraft(source)!);
            var reopened = SignalFiles.Read(destination);
            Check(reopened.Name == signalDraft!.Name && reopened.Stages.Count == 0 && reopened.Approaches.Count == 0 &&
                File.ReadAllBytes(source).SequenceEqual(sourceBytes), "1점 파일을 보존하며 별도 신호교차로 초안 저장·재열기");
            Reject(() => SignalAnalysis.Calculate(reopened), "접근로");
            File.WriteAllLines(source, File.ReadLines(singlePoint).Select(line => line switch
            {
                "Surveyor=" => "Surveyor=조사 담당자",
                "eG=2" => "eG=1.8",
                "ls=2.3" => "ls=2.1",
                _ => line,
            }));
            Check(DiamondFiles.ReadSinglePointSignalDraft(source) is { Surveyor: "조사 담당자", Extension: 1.8, StartupLoss: 2.1 },
                "공통 조사자·신호시간 입력을 그대로 가져오기");
            var freshContent = File.ReadAllText(freshSinglePoint);
            foreach (var (sourceTime, expectedHour) in new[] { ("23:00～24:00", 23), ("7:00 - 8:00", 7), ("07:20~08:10", 0) })
            {
                File.WriteAllText(source, freshContent.Replace("07:00~08:00", sourceTime));
                var draft = DiamondFiles.ReadSinglePointSignalDraft(source)!;
                SignalFiles.Write(destination, draft);
                Check(SignalFiles.Read(destination) is { SurveyWindow: not null } saved && saved.Hour == expectedHour &&
                    saved.SinglePointSurveyTime == sourceTime, "일반·자정·비정규 조사시간 자체판 보존");
            }

            var signal = SignalFiles.Read(Path.Combine(folder, "..", "Cardinal", "four-separate.khcs"));
            var completed = freshDraft! with { Stages = signal.Stages, Approaches = signal.Approaches };
            SignalFiles.Write(destination, completed);
            var completedResult = SignalAnalysis.Calculate(SignalFiles.Read(destination));
            Near(completedResult.Delay!.Value, 56.571914759179954, "1점 결합부 초안 제8장 지체");
            var exchange = Path.Combine(draftFolder.FullName, "completed.khcs");
            SignalFiles.WriteOfficial(exchange, completed);
            Check(File.ReadAllLines(exchange).Contains("SurveyTimeFrom|07:00") &&
                File.ReadAllLines(exchange).Contains("SurveyTimeTo|08:00") &&
                SignalFiles.Read(exchange).Hour == 7, "1점 완료 프로젝트 KHCS 교환 분석시간대");
            Near(SignalAnalysis.Calculate(SignalFiles.Read(exchange)).Delay!.Value, completedResult.Delay.Value,
                "1점 제8장 프로젝트 교환 지체");
            File.WriteAllText(source, freshContent.Replace("07:00~08:00", "07:20~08:10"));
            var irregular = DiamondFiles.ReadSinglePointSignalDraft(source)! with { Stages = signal.Stages, Approaches = signal.Approaches };
            SignalFiles.WriteOfficial(exchange, irregular);
            Check(SignalFiles.Read(exchange).SurveyWindow == new SignalSurveyWindow("07:20", "08:10"),
                "1점 비정규 조사시간 제8장 교환 보존");
        }
        finally { draftFolder.Delete(true); }
        var noPath = DiamondExamples.Blank() with
        {
            Approaches = DiamondExamples.Blank().Approaches.Select(approach =>
                approach.Leg == DiamondLeg.SouthRamp ? approach with { LeftLanes = 1, Left = 20 } : approach).ToArray(),
            Signals = [new(DiamondLeg.SouthRamp, "LT", 30)],
        };
        Reject(() => DiamondAnalysis.Calculate(noPath), "기종점 A의 통과 경로");
        var example = DiamondExamples.Load(2);
        var bothShared = example with
        {
            PeakHourFactor = 1,
            Approaches = example.Approaches.Select(approach => approach.Leg == DiamondLeg.WestRoad
                ? approach with { Left = 24, Right = 24, ThroughUse = 1 } : approach).ToArray(),
        };
        var shared = DiamondAnalysis.LaneGroups(bothShared).Single(group => group.Leg == DiamondLeg.WestRoad);
        Check(shared.Turns == (SignalTurn.Left | SignalTurn.Through | SignalTurn.Right) && !shared.EffectiveExclusive,
            "양쪽 공용차로의 여과 후보가 직진 수요를 모두 소진하는 경우");
        Near(shared.Demand, 1148, "양쪽 공용차로 수요 합계");

        foreach (var (delay, at, above) in new[]
        {
            (22, "A", "B"), (45, "B", "C"), (75, "C", "D"), (105, "D", "E"),
            (150, "E", "F"), (330, "F", "FF"), (510, "FF", "FFF"),
        })
            Check(DiamondAnalysis.Los(delay) == at && DiamondAnalysis.Los(delay + .01) == above, "표 9-1 지체 경계");
        VerifyIndependent();
        VerifyBetaComparison(Path.Combine(folder, "BetaComparison"));
        VerifyResidualAndShared(Path.Combine(folder, "ResidualAndShared"));
        VerifyOriginDestination(folder);
        VerifyInputExchange(Path.Combine(folder, "InputExchange"));
        VerifySinglePointExchange(Path.Combine(folder, "SinglePoint"), Path.Combine(folder, "..", "Cardinal", "four-separate.khcs"));
        Console.WriteLine("제9장 베타 대조 26건·1점 교차형 · 차로군 55개 · 기종점 14개 · 표 9-1 경계");
    }

    private static void VerifyBetaComparison(string folder)
    {
        var cases = Rows(folder, "beta-results.csv").GroupBy(row => row[0]).ToArray();
        Check(cases.Length == 48, "두 교차로 베타 비교 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-diamond-comparison-");
        var laneCount = 0;
        var routeCount = 0;
        try
        {
            var project = Path.Combine(work.FullName, "diamond.khcm26");
            var exchange = Path.Combine(work.FullName, "diamond.khcs");
            foreach (var sample in cases)
            {
                var expected = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                Check(sample.Count() == expected.Count * 2 && sample.Where(row => row[1] == "reopen")
                    .All(row => expected[row[2]] == row[3]), sample.Key + " 베타 결과 재열기");
                var input = DiamondFiles.Read(Path.Combine(folder, sample.Key + ".khcs"));
                DiamondFiles.Write(project, input);
                var reopened = DiamondFiles.Read(project);
                if (sample.Key.StartsWith("precision-", StringComparison.Ordinal))
                {
                    var normalized = DiamondFiles.Read(Path.Combine(folder, "PrecisionNormalized", sample.Key + ".khcs"));
                    DiamondFiles.WriteOfficial(exchange, normalized);
                    var before = File.ReadAllBytes(exchange);
                    Reject(() => DiamondFiles.WriteOfficial(exchange, reopened), "소수 입력");
                    Check(before.SequenceEqual(File.ReadAllBytes(exchange)), sample.Key + " 기존 교환 파일 보존");
                    DiamondFiles.WriteOfficial(exchange, reopened, useBetaPrecision: true);
                    Check(before.SequenceEqual(File.ReadAllBytes(exchange)), sample.Key + " 베타 정밀도에 맞춘 파일 필드");
                    var manual = DiamondAnalysis.Calculate(reopened);
                    var normalizedManual = DiamondAnalysis.Calculate(DiamondFiles.Read(exchange));
                    Check(manual.Delay != normalizedManual.Delay, sample.Key + " 편람 기준 원래 소수 입력 적용");
                    if (sample.Key == "precision-los")
                        Check(manual is { Delay: < 150, Los: "E" } && normalizedManual is { Delay: > 150, Los: "F" },
                            "40.92초와 KHCS 교환값 40.9초의 표 9-1 경계");
                    if (sample.Key == "precision-inactive")
                    {
                        var inactive = DiamondFiles.Read(exchange).Signals.Single(signal =>
                            signal.Leg == DiamondLeg.WestRoad && signal.Group == "LT");
                        Check(inactive.Green == 13.738 && inactive.InitialQueue == 1.0044,
                            "비활성 차로군의 원래 신호조건 정밀도 보존");
                    }
                }
                else
                {
                    DiamondFiles.WriteOfficial(exchange, reopened);
                    reopened = DiamondFiles.Read(exchange);
                }
                var result = DiamondAnalysis.CalculateBetaComparison(reopened);
                if (sample.Key.StartsWith("precision-", StringComparison.Ordinal))
                {
                    var exported = DiamondAnalysis.CalculateBetaComparison(DiamondFiles.Read(exchange));
                    Near(result.Delay, exported.Delay, sample.Key + " 베타 정밀도 교환 파일 지체");
                    Check(result.Los == exported.Los && result.Notices.Any(notice => notice.Contains("입력 정밀도")),
                        sample.Key + " 베타 정밀도 적용 안내와 서비스수준");
                }
                Near(result.Delay, Number(expected["IntersectionDelay"]), sample.Key + " 교차로 지체");
                Check(result.Los == expected["LOS"], sample.Key + " 교차로 서비스수준");
                CompareGroupsAndRoutes(result, expected, sample.Key);
                laneCount += result.Groups.Count;
                routeCount += result.Routes.Count;
                if (sample.Key == "route-invalid")
                    Check(result.Notices.Any(message => message.Contains("기종점 I의 음수")), "음수 기종점 0 적용 안내");
            }

            var lengthBase = DiamondFiles.Read(Path.Combine(folder, "length-199.khcs"));
            foreach (var row in Rows(folder, "rounded-length-beta.csv"))
            {
                var input = lengthBase with { LinkLength = Number(row[0]) };
                var comparison = DiamondAnalysis.CalculateBetaComparison(input);
                Near(comparison.Delay, Number(row[2]), row[0] + "m 베타 왕복 지체");
                Check(comparison.Los == row[3], row[0] + "m 베타 왕복 서비스수준");
                if (row[0] != row[1])
                    Reject(() => DiamondFiles.WriteOfficial(exchange, input), "소수 길이");
            }

            var rightBase = DiamondFiles.Read(Path.Combine(folder, "right-11.6.khcs"));
            var fineRight = rightBase with { Approaches = rightBase.Approaches.Select(approach => approach.Leg == DiamondLeg.WestRoad
                ? approach with { Right = 11.63 } : approach).ToArray() };
            var rightComparison = DiamondAnalysis.CalculateBetaComparison(fineRight);
            Near(rightComparison.Delay, 47.324451566384653, "베타 재열기에서 11.63대/시를 11.6대/시로 적용");
            Check(rightComparison.Notices.Any(notice => notice.Contains("이동류 교통량")), "베타 교통량 정밀도 안내");
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제9장 KHCS 베타 비교 {cases.Length}건 · 차로군 {laneCount}개 · 기종점 {routeCount}개 · 0.1m 파일 정밀도");
    }

    private static void VerifyResidualAndShared(string folder)
    {
        var cases = Rows(folder, "beta-results.csv").GroupBy(row => row[0]).ToArray();
        Check(cases.Length == 8, "양방향 기종점과 공용차로 대조 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-diamond-residual-");
        string[] residuals = ["E", "H", "I", "J"];
        try
        {
            var project = Path.Combine(work.FullName, "diamond.khcm26");
            var exchange = Path.Combine(work.FullName, "diamond.khcs");
            foreach (var sample in cases)
            {
                var file = sample.Key + ".khcs";
                var input = DiamondFiles.Read(Path.Combine(folder, file));
                DiamondFiles.Write(project, input);
                DiamondFiles.WriteOfficial(exchange, DiamondFiles.Read(project));
                var reopened = DiamondFiles.Read(exchange);
                var betaSaved = DiamondFiles.Read(Path.Combine(folder, "beta-saved", file));
                Check(input.Approaches.SequenceEqual(reopened.Approaches) && input.Approaches.SequenceEqual(betaSaved.Approaches),
                    sample.Key + " 접근로 입력 교환");
                Compare("open", reopened);
                var beta = Compare("reopen", betaSaved);
                if (sample.Key.StartsWith("od-", StringComparison.Ordinal))
                {
                    var negative = sample.Key == "od-negative";
                    var expectedDemand = sample.Key == "od-positive" ? .1 : 0;
                    foreach (var code in residuals)
                    {
                        Near(beta.Routes.Single(route => route.Code == code).Demand, expectedDemand, sample.Key + " 기종점 " + code);
                        Check(beta.Notices.Any(notice => notice.Contains($"기종점 {code}의 음수", StringComparison.Ordinal)) == negative,
                            sample.Key + " 기종점 음수 안내 " + code);
                    }
                    if (negative)
                    {
                        foreach (var code in residuals)
                            Reject(() => DiamondAnalysis.Calculate(reopened), $"기종점 {code}의");
                    }
                    else
                    {
                        var manual = DiamondAnalysis.Calculate(reopened);
                        foreach (var code in residuals)
                            Near(manual.Routes.Single(route => route.Code == code).Demand, expectedDemand, sample.Key + " 편람 기종점 " + code);
                    }
                }
                else
                {
                    var groups = DiamondAnalysis.LaneGroups(reopened).Where(group => group.Leg == DiamondLeg.WestRoad).ToArray();
                    var approach = input.Approaches.Single(a => a.Leg == DiamondLeg.WestRoad);
                    Near(groups.Sum(group => group.Demand),
                        (approach.Left * approach.LeftUse + approach.Through * approach.ThroughUse +
                            approach.Right * approach.RightUse * approach.RedRightFactor) / input.PeakHourFactor,
                        sample.Key + " 편람 차로군 수요 보존");
                    var expected = sample.Key == "shared-three-overlap" ? new[] { "LT", "RT", "TH" } : new[] { "TR" };
                    Check(groups.Select(group => group.Code).SequenceEqual(expected) && groups.Sum(group => group.Lanes) == approach.ThroughLanes,
                        sample.Key + " 편람 차로군과 차로수");
                }

                DiamondResult Compare(string stage, DiamondInput value)
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = DiamondAnalysis.CalculateBetaComparison(value);
                    Near(result.Delay, Number(expected["IntersectionDelay"]), sample.Key + " 베타 평균제어지체");
                    Check(result.Los == expected["LOS"], sample.Key + " 베타 서비스수준");
                    CompareGroupsAndRoutes(result, expected, sample.Key);
                    return result;
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제9장 양방향 기종점과 양쪽 공용차로 베타 비교 {cases.Length}건");
    }

    private static void VerifyOriginDestination(string root)
    {
        var directory = Path.Combine(root, "OriginDestination");
        var template = DiamondFiles.Read(Path.Combine(root, "BetaComparison", "route-all.khcs"));
        var rawResults = Rows(directory, "beta-results.csv").ToLookup(row => row[0]);
        (string Name, double[] Demand)[] cases =
        [
            ("all-routes", [130, 80, 90, 140, 160, 65, 62, 170, 220, 210, 40, 50, 20, 25]),
            ("one-direction", [0, 80, 90, 0, 160, 65, 0, 0, 220, 0, 0, 0, 0, 25]),
            ("fractional", [130.25, 80, 90, 140.25, 160.75, 65.25, 62.75, 170.75, 220.25, 210.25, 40.25, 50.75, 20.25, 25.75]),
        ];
        Check(rawResults.Count == cases.Length, "표 9-4 베타 대조 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-diamond-od-");
        try
        {
            var project = Path.Combine(work.FullName, "od.khcm26");
            var exchange = Path.Combine(work.FullName, "od.khcs");
            foreach (var (name, demand) in cases)
            {
                var input = template with { Name = name, OriginDestinationDemand = demand };
                DiamondFiles.Write(project, input);
                var reopened = DiamondFiles.Read(project);
                Check(reopened.OriginDestinationDemand!.SequenceEqual(demand), name + " 원래 기종점 교통량 보존");
                if (name == "all-routes")
                    Check(DiamondAnalysis.ResolveOriginDestination(reopened).Approaches.SequenceEqual(template.Approaches),
                        "표 9-4의 여섯 접근로·네 이동류 변환");
                var manual = DiamondAnalysis.Calculate(reopened);
                for (var i = 0; i < demand.Length; i++)
                    Near(manual.Routes.Single(row => row.Code == DiamondAnalysis.OriginDestinationCodes[i].ToString()).Demand,
                        demand[i] / template.PeakHourFactor, name + " 표 9-4에서 표 9-3으로 돌아온 기종점 교통량");
                var fractional = name == "fractional";
                Check(DiamondFiles.KhcsPrecisionChanges(reopened).Any() == fractional, name + " 베타 정밀도 변경 안내");
                DiamondFiles.WriteOfficial(exchange, reopened, useBetaPrecision: fractional);
                var exchanged = DiamondFiles.Read(exchange);
                var reference = DiamondFiles.Read(Path.Combine(directory, name + ".khcs"));
                var betaSaved = DiamondFiles.Read(Path.Combine(directory, "beta-saved", name + ".khcs"));
                Check(exchanged.OriginDestinationDemand is null && exchanged.Approaches.SequenceEqual(reference.Approaches) &&
                    exchanged.Approaches.SequenceEqual(betaSaved.Approaches), name + " KHCS 회전교통량 교환");
                var open = rawResults[name].Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var saved = rawResults[name].Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Compare(DiamondAnalysis.CalculateBetaComparison(reopened), open);
                Compare(DiamondAnalysis.CalculateBetaComparison(exchanged), open);
                Compare(DiamondAnalysis.CalculateBetaComparison(betaSaved), saved);

                void Compare(DiamondResult result, IReadOnlyDictionary<string, string> expected)
                {
                    Near(result.Delay, Number(expected["IntersectionDelay"]), name + " 베타 평균제어지체");
                    Check(result.Los == expected["LOS"], name + " 베타 서비스수준");
                    CompareGroupsAndRoutes(result, expected, name);
                }
            }

            var tenths = new double[14];
            tenths['E' - 'A'] = .1;
            tenths['I' - 'A'] = .2;
            var tenthsInput = template with { OriginDestinationDemand = tenths };
            Check(DiamondAnalysis.ResolveOriginDestination(tenthsInput).Approaches.Single(a => a.Leg == DiamondLeg.WestRoad).Through == .3 &&
                DiamondFiles.KhcsPrecisionChanges(tenthsInput).Count == 0, "0.1 + 0.2의 KHCS 호환 정밀도");
            Reject(() => DiamondFiles.Write(project, template with { OriginDestinationDemand = [0] }), "A~N");
            tenths[0] = -1;
            Reject(() => DiamondFiles.Write(project, tenthsInput), "기종점 A");
            tenths[0] = double.NaN;
            Reject(() => DiamondAnalysis.Calculate(tenthsInput), "기종점 A");
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제9장 표 9-4 기종점 직접 입력·회전교통량 교환 {cases.Length}건");
    }

    private static void VerifyInputExchange(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 22, "결합부 공란·명칭·입력 범위 베타 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-diamond-input-");
        try
        {
            var project = Path.Combine(scratch.FullName, "diamond.khcm26");
            var exchange = Path.Combine(scratch.FullName, "diamond.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key + ".khcs";
                var input = DiamondFiles.Read(Path.Combine(folder, "input", name));
                var beta = DiamondFiles.Read(Path.Combine(folder, "beta", name));
                DiamondFiles.Write(project, input);
                var restored = DiamondFiles.Read(project);
                DiamondFiles.WriteOfficial(exchange, restored);
                var exported = DiamondFiles.Read(exchange);
                Same(exported, input, name);
                Same(restored, input, name);
                Check(DiamondFiles.KhcsTrimsMetadata(input) == (sample.Key == "metadata"), $"{name} 명칭과 조사 정보 안내");
                var normalized = input with { Name = input.Name.Trim(), SurveyTime = input.SurveyTime.Trim(), Surveyor = input.Surveyor.Trim() };
                Same(beta, normalized, name);
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", beta) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = DiamondAnalysis.CalculateBetaComparison(value);
                    Near(result.Delay, Number(expected["IntersectionDelay"]), $"{name} {stage} 교차로 지체");
                    Check(result.Los == expected["LOS"], $"{name} {stage} 서비스수준");
                    CompareGroupsAndRoutes(result, expected, $"{name} {stage}");
                }
            }

            var blankGreen = DiamondFiles.Read(Path.Combine(folder, "input", "blank-signal-green.khcs"));
            var betaGreen = DiamondFiles.Read(Path.Combine(folder, "beta", "blank-signal-green.khcs"));
            Same(blankGreen, betaGreen, "공란 녹색의 베타 0초 저장");
            DiamondFiles.Write(project, blankGreen);
            Reject(() => DiamondAnalysis.CalculateBetaComparison(DiamondFiles.Read(project)), "신호조건");
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제9장 결합부 공란·명칭·입력 범위 베타 교환 {cases.Count}건 일치 · 공란 녹색 계산 보류");

        static void Same(DiamondInput first, DiamondInput second, string label) =>
            Check(first with { Approaches = second.Approaches, Signals = second.Signals } == second &&
                first.Approaches.OrderBy(row => row.Leg).SequenceEqual(second.Approaches.OrderBy(row => row.Leg)) &&
                first.Signals.OrderBy(row => (row.Leg, row.Group)).SequenceEqual(second.Signals.OrderBy(row => (row.Leg, row.Group))),
                $"{label} 기본 조건·접근로·신호 입력");
    }

    private static void VerifySinglePointExchange(string folder, string templatePath)
    {
        var native = Rows(folder, "beta-open.csv");
        Check(native.Length == 8 && native.Count(row => row[1] == "1") == 6, "1점 교차형 베타 열기 기록");
        var template = SignalFiles.Read(templatePath);
        var scratch = Directory.CreateTempSubdirectory("khcm-diamond-single-point-");
        try
        {
            var project = Path.Combine(scratch.FullName, "draft.khcm26");
            var exchange = Path.Combine(scratch.FullName, "completed.khcs");
            var chapter8 = Rows(folder, "chapter8-results.csv").ToDictionary(row => row[0]);
            foreach (var row in native)
            {
                var name = row[0] + ".khcs";
                var source = Path.Combine(folder, "input", name);
                var original = File.ReadAllBytes(source);
                var draft = DiamondFiles.ReadSinglePointSignalDraft(source);
                Check(draft is { Approaches.Count: 0, Stages.Count: 0 }, $"{name} 제8장 자료 입력 전 상태");
                var beta = DiamondFiles.ReadSinglePointSignalDraft(Path.Combine(folder, "beta", name));
                if (row[1] == "1")
                    Check(beta == draft && row[3].Contains("제8장 신호교차로"), $"{name} 베타의 기본정보 유지와 분석 안내");
                else
                    Check(beta is null && row[2].Contains("빈 입력"), $"{name} 무수요 파일을 여는 베타의 동작");
                SignalFiles.Write(project, draft!);
                var reopened = SignalFiles.Read(project);
                Check(reopened.SinglePointSurveyTime == draft!.SinglePointSurveyTime && reopened.SurveyWindow == draft.SurveyWindow &&
                    reopened.Name == draft.Name && File.ReadAllBytes(source).SequenceEqual(original), $"{name} 초안과 원본 보존");
                if (!chapter8.TryGetValue(row[0], out var result)) continue;
                if (row[0] == "midnight")
                    Check(reopened is { SurveyWindow: { Start: "22:30", End: "24:00" }, SinglePointSurveyTime: "22:30～24:00",
                        StartupLoss: 2.1, Extension: 1.8 }, "비정각 자정 종료와 소수 신호시간 이관");
                else
                    Check(reopened is { StartupLoss: 2.3, Extension: 2.0 }, $"{name} 공란·0 공통 신호시간 기본값");
                SignalFiles.WriteOfficial(exchange, reopened with { Approaches = template.Approaches, Stages = template.Stages });
                foreach (var path in new[] { exchange, Path.Combine(folder, "chapter8-beta", name) })
                {
                    var signal = SignalFiles.Read(path);
                    Check(signal is { SurveyWindow: not null } && signal.SurveyWindow.Start == result[1] &&
                        signal.SurveyWindow.End == result[2] && signal.StartupLoss == reopened.StartupLoss &&
                        signal.Extension == reopened.Extension, $"{name} 제8장 교환 후 메타데이터");
                    var calculation = SignalAnalysis.Calculate(signal);
                    Near(signal.Cycle, Number(result[3]), $"{name} 제8장 신호주기");
                    Near(calculation.Delay!.Value, Number(result[4]), $"{name} 제8장 평균제어지체");
                    Check(calculation.Los == result[5], $"{name} 제8장 서비스수준");
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine("제9장 1점 교차형 베타 열기 8건 · 제8장 교환과 분석 결과 3건 일치");
    }

    private static void CompareGroupsAndRoutes(DiamondResult result, IReadOnlyDictionary<string, string> expected, string sampleName)
    {
        var groups = result.Groups.ToDictionary(row => GroupName(row.Group));
        var groupsInSample = 0;
        foreach (var (field, prefix) in new[] { ("Up.LaneGroups", "1:"), ("Down.LaneGroups", "2:") })
        {
            foreach (var row in BetaRows(expected[field]))
            {
                var label = prefix + row[0];
                var group = groups[label];
                double[] values = [group.Group.Demand, group.Group.SaturationFlow, group.GreenLoss, group.EffectiveGreen,
                    group.Capacity, group.Saturation, group.UniformDelay, group.IncrementalDelay, group.QueueDelay, group.Delay];
                for (var index = 0; index < values.Length; index++)
                    Near(values[index], Number(row[index + 1]), $"{sampleName} {label} 차로군 항목 {index + 1}");
                groupsInSample++;
            }
        }
        Check(groupsInSample == groups.Count, sampleName + " 차로군 수");

        var routeRows = BetaRows(expected["ODResults"]);
        Check(result.Routes.Count == routeRows.Length, sampleName + " 기종점 수");
        foreach (var row in routeRows)
        {
            var route = result.Routes.Single(candidate => candidate.Code == row[0]);
            Near(route.Demand, Number(row[1]), sampleName + " 기종점 " + row[0] + " 교통량");
            Near(route.Delay ?? 0, Number(row[2]), sampleName + " 기종점 " + row[0] + " 지체");
            Check((route.Los ?? "-") == row[3], sampleName + " 기종점 " + row[0] + " 서비스수준");
        }
    }

    private static string[][] BetaRows(string rows) => rows.Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(row => row.Split('|')).ToArray();

    private static void VerifyIndependent()
    {
        var west = SignalExamples.ManualApproach(false) with { Name = "서측 신호 프로젝트" };
        var east = SignalExamples.Coordinated() with { Name = "동측 신호 프로젝트" };
        var input = DiamondExamples.Blank() with { LinkLength = 200, WestName = "서쪽", WestSignal = west, EastSignal = east };
        var pair = DiamondAnalysis.CalculateIndependent(input);
        Check(pair.Count == 2 && pair[0].Name == "서쪽" && pair[1].Name == east.Name, "두 개별 교차로 명칭");
        Compare(pair[0], SignalAnalysis.Calculate(west));
        Compare(pair[1], SignalAnalysis.Calculate(east));
        Check(pair[0].Result!.Volume != pair[1].Result!.Volume, "교차로별 원교통량");
        var partial = DiamondAnalysis.CalculateIndependent(input with { EastSignal = null });
        Check(partial[0].Result is not null && partial[1] is { Result: null, Issue: not null }, "교차로 하나만 연결");
        var invalid = DiamondAnalysis.CalculateIndependent(input with { EastSignal = east with { Stages = [] } });
        Check(invalid[0].Result is not null && invalid[1] is { Result: null, Issue: not null }, "한 교차로만 현시 누락");
        Reject(() => DiamondAnalysis.Calculate(input), "제8장 신호교차로");
        Reject(() => DiamondAnalysis.CalculateIndependent(input with { LinkLength = 199.99 }), "200~10,000m");
        Compare(DiamondAnalysis.CalculateIndependent(input with { LinkLength = 200.01 })[0], SignalAnalysis.Calculate(west));

        var folder = Directory.CreateTempSubdirectory("khcm26-diamond-independent-");
        try
        {
            var project = Path.Combine(folder.FullName, "pair.khcm26");
            DiamondFiles.Write(project, input);
            var reopened = DiamondAnalysis.CalculateIndependent(DiamondFiles.Read(project));
            Compare(reopened[0], SignalAnalysis.Calculate(west));
            Compare(reopened[1], SignalAnalysis.Calculate(east));
            var official = Path.Combine(folder.FullName, "unlinked.khcs");
            DiamondFiles.WriteOfficial(official, DiamondExamples.Load(1));
            var original = File.ReadAllBytes(official);
            Reject(() => DiamondFiles.WriteOfficial(official, input), ".khcm26");
            Check(original.SequenceEqual(File.ReadAllBytes(official)), "개별 교차로를 보존할 수 없는 내보내기 차단");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제9장 200m 이상 제8장 교차로별 지체·LOS·주기 및 프로젝트 재열기");

        static void Compare(DiamondIndependentIntersection item, SignalResult expected)
        {
            Check(item is { Issue: null, Result: not null }, "제8장 개별 교차로 계산 상태");
            var result = item.Result!;
            Near(result.Delay!.Value, expected.Delay!.Value, "제8장 제어지체");
            Near(result.Cycle, expected.Cycle, "제8장 주기");
            Check(result.Volume == expected.Volume && result.Los == expected.Los &&
                result.Approaches.Count == expected.Approaches.Count, "제8장 교차로 교통량·LOS·접근로");
        }
    }

    private static string GroupName(DiamondGroup group)
    {
        var location = group.Leg switch
        {
            DiamondLeg.WestRoad => "1:EB", DiamondLeg.WestLink => "1:WB", DiamondLeg.NorthRamp => "1:SB",
            DiamondLeg.EastLink => "2:EB", DiamondLeg.EastRoad => "2:WB", DiamondLeg.SouthRamp => "2:NB",
            _ => throw new InvalidOperationException("제9장 접근로"),
        };
        return $"{location}-{group.Code}";
    }
    private static string[][] Rows(string directory, string name) =>
        File.ReadLines(Path.Combine(directory, name)).Skip(1).Select(line => line.Split(',')).ToArray();
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double actual, double expected, string label) =>
        Check(Math.Abs(actual - expected) <= 1e-8, $"{label}: {actual} / {expected}");
    private static void Reject(Action action, string label)
    {
        try { action(); }
        catch (InvalidDataException e) when (e.Message.Contains(label, StringComparison.Ordinal)) { return; }
        throw new InvalidOperationException("제9장 예상한 검증 오류: " + label);
    }
    private static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException("제9장 " + label);
    }
}
