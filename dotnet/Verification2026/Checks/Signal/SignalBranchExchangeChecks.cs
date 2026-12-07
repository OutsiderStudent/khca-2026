using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalBranchExchange(string fiveLegFolder, SignalInput fiveLegDraft, SignalInput six, string[] args)
    {
        var branchExchangeFolder = Directory.CreateTempSubdirectory("khcm26-branch-phase-");
        try
        {
            foreach (var (legCount, relocate) in new[] { (5, false), (6, false), (6, true) })
            {
                var draft = SignalFiveLegGeometry.NewSingleApproachPlan(legCount);
                var geometry = draft.FiveLegGeometry!;
                if (relocate)
                {
                    var legs = geometry.Legs.ToArray();
                    (legs[3], legs[4]) = (legs[3] with { Clock = legs[4].Clock, Direction = legs[4].Direction },
                        legs[4] with { Clock = legs[3].Clock, Direction = legs[3].Direction });
                    geometry = geometry with { Legs = legs };
                    draft = draft with
                    {
                        Approaches = draft.Approaches.Select((approach, index) => approach with { Direction = legs[index].Direction }).ToArray(),
                        Stages = draft.Stages.Select((stage, index) => stage with
                            { Permissions = [new(legs[index].Direction, SignalTurn.Left | SignalTurn.Through)] }).ToArray(),
                    };
                }
                var movements = geometry.BranchMovementRows().Select(move => move.From == 1 && move.Kind == "TR"
                    ? move with { Cars = 25, Heavy = 5 } : move).ToArray();
                Check(movements.Length == (legCount == 5 ? 5 : 12), "새 교차로의 실제 분기 진출로만 생성");
                var input = draft with
                {
                    FiveLegGeometry = geometry with { Movements = movements },
                    Approaches = [draft.Approaches[0] with { Left = new(50), Through = new(90), Right = new(20) }, .. draft.Approaches.Skip(1)],
                    Stages = [draft.Stages[0] with { ThroughRightWindow = new(5, 15) }, .. draft.Stages.Skip(1)],
                };
                var path = Path.Combine(branchExchangeFolder.FullName, $"{(relocate ? "relocated" : "new")}-{legCount}-od-export.khcs");
                var project = Path.ChangeExtension(path, ".khcm26");
                SignalFiles.Write(project, input);
                var saved = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(path, saved);
                var exchange = SignalFiles.Read(path);
                if (relocate)
                    Check(exchange.FiveLegGeometry!.Movements.Single(move => move is { From: 1, Kind: "TR" }) is { To: 4, Cars: 25, Heavy: 5 },
                        "방위 변경 후 KHCS 분기 진출로와 차량 대수 보존");
                var after = SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchange);
                var before = SignalAnalysis.CalculateKhcsRecordedBranchComparison(saved);
                Check(after.ImportedMovementResults!.SequenceEqual(before.ImportedMovementResults!) &&
                    after.Los == before.Los, "새 프로젝트 기종점 계산의 이동류와 KHCS 왕복 일치");
                Near(before.Delay, after.Delay!.Value, 1e-9, "새 프로젝트 기종점 계산의 KHCS 교차로 지체");
                Near(before.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "THROG").Demand, 34, 1e-9, "새 기종점의 분기 보정교통량");
                Near(before.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "THOG").Demand, 90, 1e-9, "새 기종점의 직진 집계 교통량");
                var betaOpen = SignalAnalysis.CalculateKhcsBetaComparison(exchange);
                // The official beta returned the same movement values after swapping the two destination legs.
                CheckFiveLegMovements(betaOpen, Path.Combine(fiveLegFolder, $"new-{legCount}-od-open.csv"), "새 기종점 KHCS 베타 열기");
                CheckFiveLegMovements(before, Path.Combine(fiveLegFolder, $"new-{legCount}-od-recorded.csv"), "새 기종점 KHCS 베타 적용");
                Near(betaOpen.Delay, legCount == 5 ? 51.965405108084084 : 66.906966914853911, 1e-9, "새 기종점 베타 열기 지체");
                Near(before.Delay, legCount == 5 ? 54.939420245262518 : 70.121129780924349, 1e-9, "새 기종점 베타 적용 지체");
                Check(betaOpen.Los == "D" && before.Los == (legCount == 5 ? "D" : "E"), "기종점 반영 전후 베타 서비스수준");
                if (legCount == 6 && !relocate)
                {
                    var withOrdinaryRows = SignalFiles.AddMissingFiveLegMovements(input);
                    Check(withOrdinaryRows.FiveLegGeometry!.Movements.Any(move => move.Kind == "T"),
                        "기종점 표의 주 직진 행 추가");
                    var withOrdinaryRowsPath = Path.Combine(branchExchangeFolder.FullName, "new-six-all-od-rows.khcm26");
                    SignalFiles.Write(withOrdinaryRowsPath, withOrdinaryRows);
                    var reopened = SignalAnalysis.CalculateKhcsRecordedBranchComparison(SignalFiles.Read(withOrdinaryRowsPath));
                    Check(reopened.ImportedMovementResults!.SequenceEqual(before.ImportedMovementResults!) && reopened.Los == before.Los,
                        "일반 기종점 행이 있는 새 6지 프로젝트의 분기 녹색시간과 이동류 결과 보존");
                }
                if (args.Length == 1)
                    File.Copy(path, Path.Combine(args[0], Path.GetFileName(path)), overwrite: true);
            }

            foreach (var (sample, splitWindow, concurrent, mixedPhase, openedDelay, recordedDelay) in new[]
            {
                ("combined", true, false, -1, 80.55366261172567, 80.912076737348315),
                ("standalone", false, false, -1, 80.560486723370445, 81.657707001103546),
                ("concurrent-combined", true, true, -1, 80.039044268945091, 79.9362714460638),
                ("concurrent-standalone", false, true, -1, 80.16296724031929, 82.51851011187965),
                ("mixed-main1", false, false, 0, 80.560486723370445, 84.280536466798154),
                ("mixed-main4", false, false, 3, 80.173183128908533, 82.781513171244214),
                ("partial-middle", false, false, 0, 80.16296724031929, 82.51851011187965),
                ("partial-repeated", false, false, 0, 80.192515434269723, 82.783549115824428),
            })
            {
                var fixture = "branch-phase-" + sample;
                var project = SignalFiles.Read(Path.Combine(fiveLegFolder, fixture + ".khcs"));
                Check(project.Cycle == 220 && project.FiveLegGeometry!.Phases[^1].BranchOnly == SignalThroughRoutes.Left &&
                    project.Stages[^1] is { Green: 18, Yellow: 3, AllRed: 1 } &&
                    (project.Stages[0].ThroughLeftWindow is not null) == splitWindow, fixture + " 분기 현시 입력");
                if (concurrent)
                    Check(project.FiveLegGeometry!.Phases[^1].ConcurrentBranch == new SignalBranchPhasePermission(4, SignalThroughRoutes.Left) &&
                        (project.Stages[3].ThroughLeftWindow is not null) == splitWindow, fixture + " 동시 분기 접근로와 본 현시 녹색");
                if (mixedPhase >= 0)
                {
                    Check(project.FiveLegGeometry!.Phases[mixedPhase].ConcurrentBranch ==
                        new SignalBranchPhasePermission(mixedPhase == 0 ? 4 : 1, SignalThroughRoutes.Left),
                        fixture + " 본 현시와 다른 접근로 분기의 동시 허용");
                    try
                    {
                        SignalAnalysis.Calculate(project);
                        throw new InvalidOperationException("상충이 확인되지 않은 본 현시와 분기 혼합을 편람 기준으로 계산했습니다.");
                    }
                    catch (InvalidDataException error) when (
                        error.Message.Contains($"접근로 {mixedPhase + 1}의 본 현시", StringComparison.Ordinal) &&
                        error.Message.Contains("갈래를 공유합니다", StringComparison.Ordinal)) { }
                }
                var khcs = Path.Combine(branchExchangeFolder.FullName, fixture + "-export.khcs");
                var nativeProject = Path.Combine(branchExchangeFolder.FullName, fixture + ".khcm26");
                SignalFiles.Write(nativeProject, project);
                SignalFiles.WriteOfficial(khcs, SignalFiles.Read(nativeProject));
                var reopened = SignalFiles.Read(khcs);
                Check(reopened.FiveLegGeometry!.Phases.SequenceEqual(project.FiveLegGeometry!.Phases) &&
                    reopened.Stages[0].ThroughLeftWindow == project.Stages[0].ThroughLeftWindow, fixture + " 분기 현시 KHCS 왕복");
                if (sample.StartsWith("partial-", StringComparison.Ordinal))
                {
                    SignalBranchWindow[] expected = sample == "partial-middle" ? [new(6, 18)] : [new(0, 6), new(15, 9)];
                    Check(project.Stages[0].ConcurrentLeftWindows?.SequenceEqual(expected) == true &&
                        reopened.Stages[0].ConcurrentLeftWindows?.SequenceEqual(expected) == true, fixture + " 동시 분기 세부 시간 왕복");
                }
                var open = SignalAnalysis.CalculateKhcsBetaComparison(reopened);
                var recorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened);
                Near(open.Delay, openedDelay, 1e-9, fixture + " 베타 열기 교차로 지체");
                Near(recorded.Delay, recordedDelay, 1e-9, fixture + " 베타 기종점 반영 교차로 지체");
                CheckFiveLegMovements(open, Path.Combine(fiveLegFolder, fixture + "-open.csv"), fixture);
                CheckFiveLegMovements(recorded, Path.Combine(fiveLegFolder, fixture + "-recorded.csv"), fixture);
                if (args.Length == 1)
                    File.Copy(khcs, Path.Combine(args[0], Path.GetFileName(khcs)), overwrite: true);
            }

            foreach (var (sample, host, overlap, main, cycle, openedDelay, recordedDelay) in new[]
            {
                ("five-partial", 1, new SignalBranchWindow(0, 15), (SignalBranchWindow?)null, 165, 57.72925193852717, 61.61139304616821),
                ("five-combined", 1, (SignalBranchWindow?)null, new SignalBranchWindow(20, 10), 165, 57.72925193852717, 53.784723871755368),
                ("five-wrap-zero", 4, null, new SignalBranchWindow(0, 10), 165, 57.72925193852717, 53.784723871755368),
                ("five-gap-zero", 4, null, new SignalBranchWindow(20, 10), 165, 57.72925193852717, 54.545130927457421),
                ("five-wrap", 4, null, new SignalBranchWindow(0, 10), 167, 58.743918474180482, 55.539900118294405),
                ("five-gap", 4, null, new SignalBranchWindow(20, 10), 167, 58.743918474180482, 55.539900118294405),
                ("five-middle", 1, null, new SignalBranchWindow(20, 10), 167, 58.743918474180482, 55.539900118294405),
            })
            {
                var fixture = "branch-phase-" + sample;
                var input = SignalFiles.Read(Path.Combine(fiveLegFolder, fixture + ".khcs"));
                var khcs = Path.Combine(branchExchangeFolder.FullName, fixture + "-export.khcs");
                SignalFiles.WriteOfficial(khcs, input);
                var reopened = SignalFiles.Read(khcs);
                Check(reopened.FiveLegGeometry is { Legs.Count: 5 } geometry && geometry.Phases[host].From == host + 1 &&
                    geometry.Phases[host].ConcurrentBranch == new SignalBranchPhasePermission(1, SignalThroughRoutes.Right) &&
                    reopened.Stages[0].ThroughRightWindow == main &&
                    (overlap is null ? reopened.Stages[host].ConcurrentRightWindows is null
                        : reopened.Stages[host].ConcurrentRightWindows?.SequenceEqual([overlap]) == true), fixture + " 동시 분기 시간 KHCS 왕복");
                var opened = SignalAnalysis.CalculateKhcsBetaComparison(reopened);
                var recorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened);
                Check(opened.Cycle == cycle && recorded.Cycle == cycle && opened.Los == "D" && recorded.Los == "D", fixture + " 신호 주기와 서비스수준");
                Near(opened.Delay, openedDelay, 1e-9, fixture + " 베타 열기 지체");
                Near(recorded.Delay, recordedDelay, 1e-9, fixture + " 기종점 반영 지체");
                CheckFiveLegMovements(opened, Path.Combine(fiveLegFolder, fixture + "-open.csv"), fixture);
                CheckFiveLegMovements(recorded, Path.Combine(fiveLegFolder, fixture + "-recorded.csv"), fixture);
                if (args.Length == 1)
                    File.Copy(khcs, Path.Combine(args[0], Path.GetFileName(khcs)), overwrite: true);
            }

            var mixedAndStandaloneFolder = Path.Combine(fiveLegFolder, "MixedAndStandaloneBranch");
            foreach (var (sample, windows, yellow, allRed, openDelay, recordedDelay) in new (string, SignalBranchWindow[]?, int, int, double, double)[]
            {
                ("mixed-gap-single", [new(0, 15)], 0, 0, 67.410696733153543, 65.941902734561424),
                ("mixed-gap-repeated", [new(0, 5), new(10, 5)], 0, 0, 67.410696733153543, 67.356198020248073),
                ("zero-transition-partial", [new(15, 15)], 0, 0, 67.410696733153543, 65.941902734561424),
                ("zero-transition-full", null, 0, 0, 67.410696733153543, 61.979501692834113),
                ("yellow-continuous", [new(15, 15)], 3, 0, 68.947371723013376, 66.628186756729974),
                ("all-red-separated", [new(15, 15)], 3, 2, 69.972946054678573, 68.468626014018483),
                ("yellow-separated", [new(0, 15)], 3, 0, 68.947371723013376, 67.457315358146715),
                ("mixed-gap-no-left", [new(0, 15)], 0, 0, 67.410696733153543, 65.941902734561424),
                ("mixed-gap-no-right", [new(0, 15)], 0, 0, 67.410696733153543, 65.941902734561424),
                ("mixed-gap-no-through", [new(0, 15)], 0, 0, 67.410648162031251, 65.941870353813229),
            })
            {
                var basename = sample + ".khcs";
                var input = SignalFiles.Read(Path.Combine(mixedAndStandaloneFolder, basename));
                var project = Path.Combine(branchExchangeFolder.FullName, sample + ".khcm26");
                var exchange = Path.Combine(branchExchangeFolder.FullName, basename);
                SignalFiles.Write(project, input);
                var saved = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, saved);
                var reopened = SignalFiles.Read(exchange);
                var betaSaved = SignalFiles.Read(Path.Combine(mixedAndStandaloneFolder, "beta", basename));
                foreach (var roundTrip in new[] { input, saved, reopened, betaSaved })
                {
                    Check(roundTrip.Approaches.SelectMany(approach => approach.Lanes.Select(lane => lane.Turns))
                        .SequenceEqual(input.Approaches.SelectMany(approach => approach.Lanes.Select(lane => lane.Turns))),
                        sample + " 접근로별 노면 방향 보존");
                    var phases = roundTrip.FiveLegGeometry!.Phases;
                    var stage = roundTrip.Stages[1];
                    var actualWindows = stage.ConcurrentRightWindows;
                    Check(phases[1].ConcurrentBranch == new SignalBranchPhasePermission(1, SignalThroughRoutes.Right) &&
                        phases[2] is { From: 1, BranchOnly: SignalThroughRoutes.Right } &&
                        stage.Green == 30 && stage.Yellow == yellow && stage.AllRed == allRed &&
                        (windows is null ? actualWindows is null : actualWindows?.SequenceEqual(windows) == true) &&
                        roundTrip.Stages[2] is { Green: 18, Yellow: 3, AllRed: 1 }, sample + " 분기 부분 녹색과 전용 현시를 보존");
                }
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(reopened), "open", openDelay);
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen", openDelay);
                CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened), "recorded", recordedDelay);
                CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(betaSaved), "recorded", recordedDelay);

                void CheckBeta(SignalResult result, string stage, double delay)
                {
                    Check(result.Cycle == 184 + yellow + allRed && result.Los == "D", sample + " 혼합 현시 주기와 서비스수준");
                    Near(result.Delay, delay, 1e-9, sample + " " + stage + " 베타 교차로 지체");
                    CheckFiveLegMovements(result, Path.Combine(mixedAndStandaloneFolder, $"{sample}-{stage}.csv"), sample + " " + stage);
                }
            }

            var singleDirectionFolder = Path.Combine(fiveLegFolder, "SingleDirection");
            var singleDirectionCases = File.ReadLines(Path.Combine(singleDirectionFolder, "results-beta.csv")).Skip(1)
                .Select(line => line.Split(',')).ToLookup(row => row[0]);
            var singleDirectionMovementCount = 0;
            foreach (var sample in singleDirectionCases)
            {
                var filename = sample.Key + ".khcs";
                var original = SignalFiles.Read(Path.Combine(singleDirectionFolder, filename));
                var project = Path.Combine(branchExchangeFolder.FullName, sample.Key + ".khcm26");
                var exchange = Path.Combine(branchExchangeFolder.FullName, filename);
                SignalFiles.Write(project, original);
                var saved = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, saved);
                var reopened = SignalFiles.Read(exchange);
                var betaSaved = SignalFiles.Read(Path.Combine(singleDirectionFolder, "beta", filename));
                foreach (var copy in new[] { saved, reopened, betaSaved })
                {
                    Check(copy.Approaches.Zip(original.Approaches).All(pair => pair.First.Lanes.SequenceEqual(pair.Second.Lanes)),
                        sample.Key + " 차로 수·방향·폭·초기대기 보존");
                    Check(copy.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed)).SequenceEqual(
                        original.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))),
                        sample.Key + " 녹색·황색·전적색 보존");
                    Check(copy.Stages.Zip(original.Stages).All(pair => pair.First.Permissions.SequenceEqual(pair.Second.Permissions)),
                        sample.Key + " 본 현시와 분리 우회전 현시의 허용 이동 보존");
                }
                foreach (var row in sample)
                {
                    var stage = row[1];
                    var result = stage switch
                    {
                        "open" => SignalAnalysis.CalculateKhcsBetaComparison(reopened),
                        "recorded" when reopened.FiveLegGeometry!.HasRecordedDemand(reopened.Approaches) =>
                            SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened),
                        "recorded" => SignalAnalysis.CalculateKhcsBetaComparison(reopened),
                        "reopen" => SignalAnalysis.CalculateKhcsBetaComparison(betaSaved),
                        _ => throw new InvalidDataException($"{sample.Key} 저장 단계 {stage}를 확인하세요."),
                    };
                    double Expected(int column) => double.Parse(row[column], System.Globalization.CultureInfo.InvariantCulture);
                    Near(result.Cycle, Expected(2), 1e-9, sample.Key + " 주기");
                    Near(result.Delay, Expected(3), 1e-9, sample.Key + " 평균 지체");
                    Near(result.Approaches.Sum(approach => approach.Demand), Expected(5), 1e-9, sample.Key + " 보정교통량");
                    Check(result.Los == row[4], sample.Key + " 서비스수준");
                    singleDirectionMovementCount += CheckFiveLegMovements(result,
                        Path.Combine(singleDirectionFolder, $"{sample.Key}-{stage}.csv"), sample.Key + " " + stage);
                }
            }
            Console.WriteLine($"제8장 5·6지 한 방향 차로 · KHCS 입력·교환 {singleDirectionCases.Count}건, 베타 이동류 {singleDirectionMovementCount}행 일치");

            var concurrentConflictFolder = Path.Combine(fiveLegFolder, "ConcurrentBranchConflicts");
            foreach (var (sample, origin, route, target, kind, cars, heavy, cycle, openDelay, openLos, recordedDelay) in new[]
            {
                ("crossing", 2, SignalThroughRoutes.Left, 4, "TL", 52, 4, 220, 80.560486723370445, "E", 82.236544087371456),
                ("common-exit", 5, SignalThroughRoutes.Right, 3, "TR", 52, 4, 220, 80.560486723370445, "E", 82.076187119729326),
                ("five-crossing", 2, SignalThroughRoutes.Right, 5, "TR", 38, 3, 188, 69.460046022497821, "D", 75.401101362359952),
                ("five-common-exit", 5, SignalThroughRoutes.Left, 2, "TL", 38, 3, 188, 69.460046022497821, "D", 74.3196367424366),
            })
            {
                var filename = sample + ".khcs";
                var source = SignalFiles.Read(Path.Combine(concurrentConflictFolder, filename));
                var ownProject = Path.Combine(branchExchangeFolder.FullName, sample + ".khcm26");
                var exchange = Path.Combine(branchExchangeFolder.FullName, filename);
                SignalFiles.Write(ownProject, source);
                var saved = SignalFiles.Read(ownProject);
                SignalFiles.WriteOfficial(exchange, saved);
                var exported = SignalFiles.Read(exchange);
                var betaSaved = SignalFiles.Read(Path.Combine(concurrentConflictFolder, "beta", filename));
                foreach (var project in new[] { saved, exported, betaSaved })
                {
                    Check(project.FiveLegGeometry!.Phases[^1] == source.FiveLegGeometry!.Phases[^1] &&
                        project.FiveLegGeometry.Phases[^1] is { BranchOnly: not SignalThroughRoutes.None } phase &&
                        phase.ConcurrentBranch == new SignalBranchPhasePermission(origin, route) &&
                        project.Stages[^1].Green == source.Stages[^1].Green && project.Stages[^1] is { Yellow: 3, AllRed: 1 },
                        sample + " 동시 분기 시간과 허용 이동 보존");
                    Check(project.FiveLegGeometry.Movements.Single(move => move.From == origin && move.Kind == kind) is
                        { Active: true } movement && movement.To == target && movement.Cars == cars && movement.Heavy == heavy,
                        sample + " 동시 분기의 기종점 수요 보존");
                }
                try
                {
                    SignalAnalysis.Calculate(saved);
                    throw new InvalidOperationException(sample + " 분기 경로의 상충을 편람 계산에서 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains($"({origin}→{target})의 분기 경로가", StringComparison.Ordinal) &&
                    error.Message.Contains(sample.EndsWith("common-exit", StringComparison.Ordinal)
                        ? $"두 이동의 진출로는 {target}번입니다"
                        : "분기 경로가 교차합니다", StringComparison.Ordinal)) { }

                if (sample == "five-common-exit")
                    CheckFiveLegGuidePaths(saved, Path.Combine(branchExchangeFolder.FullName, "five-guide-paths.khcm26"));
                CheckConcurrentResult(SignalAnalysis.CalculateKhcsBetaComparison(exported), "open", openDelay, openLos);
                CheckConcurrentResult(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen", openDelay, openLos);
                CheckConcurrentResult(SignalAnalysis.CalculateKhcsRecordedBranchComparison(exported), "recorded", recordedDelay, "E");
                CheckConcurrentResult(SignalAnalysis.CalculateKhcsRecordedBranchComparison(betaSaved), "recorded", recordedDelay, "E");

                void CheckConcurrentResult(SignalResult result, string stage, double delay, string los)
                {
                    Check(result.Cycle == cycle && result.Los == los, sample + " 동시 분기 KHCS 주기와 등급");
                    Near(result.Delay, delay, 1e-9, sample + " 동시 분기 KHCS 교차로 지체");
                    CheckFiveLegMovements(result, Path.Combine(concurrentConflictFolder, $"{sample}-{stage}.csv"), sample + " " + stage);
                }
            }

            static void CheckFiveLegGuidePaths(SignalInput input, string projectFile)
            {
                var approaches = input.Approaches.Select((approach, index) => index switch
                {
                    3 => WithBranchLane(approach, new(new(), new(42))),
                    4 => WithBranchLane(approach, new(new(38), new())),
                    _ => approach,
                }).ToArray();
                var geometry = input.FiveLegGeometry! with
                {
                    Branches = [.. input.FiveLegGeometry!.Branches, new(4, 3, false, true), new(5, 3, true, false)],
                };
                var configured = input with { Approaches = approaches, FiveLegGeometry = geometry };
                var moves = geometry.GuideMovements(configured);
                var first = new SignalGuidePath(moves.Single(move => move is { From: 4, FromLane: 3, Kind: "TR", To: 2 }), 2, []);
                var second = new SignalGuidePath(moves.Single(move => move is { From: 5, FromLane: 3, Kind: "TL", To: 2 }), 1, []);
                SignalFiles.Write(projectFile, configured with { FiveLegGeometry = geometry with { GuidePaths = [first, second] } });
                var reopened = SignalFiles.Read(projectFile);
                Check(reopened.FiveLegGeometry!.GuidePaths!.Select(path => (path.Movement, path.ToLane))
                    .SequenceEqual(new[] { (first.Movement, 2), (second.Movement, 1) }), "5지 유도선 진입·진출 차로 보존");
                var result = SignalAnalysis.Calculate(reopened);
                Check(result.Cycle == 188 && result.Los == "E", "공통 진출로의 유도선이 분리된 5지 계산");
                try
                {
                    _ = SignalAnalysis.Calculate(configured with
                    {
                        FiveLegGeometry = geometry with { GuidePaths = [first with { ToLane = 1 }, second with { ToLane = 2 }] },
                    });
                    throw new InvalidOperationException("진출 차로를 교차해 연결한 5지의 동시 분기를 허용했습니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("입력한 유도선", StringComparison.Ordinal)) { }
                Console.WriteLine("제8장 5지 공통 진출로 수동 유도선 · 저장·재열기, 분리 계산, 교차 판정 검증");

                static SignalApproach WithBranchLane(SignalApproach approach, SignalBranchDemand demand) => approach with
                {
                    BranchDemand = demand,
                    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
                };
            }

            var threeOriginsFolder = Path.Combine(fiveLegFolder, "ThreeConcurrentOrigins");
            foreach (var (sample, phaseIndex, firstConcurrent, addedOrigin, addedExit, cars, heavy, recordedDelay, windows, firstWindows) in
                new (string, int, int, int, int, int, int, double, SignalBranchWindow[]?, SignalBranchWindow[]?)[]
            {
                ("three-branch-origins", 6, 2, 4, 6, 44, 3, 81.394940514336255, null, null),
                ("main-and-two-branches", 0, 4, 2, 4, 45, 2, 83.138352912055623, null, null),
                ("third-single", 0, 4, 2, 4, 45, 2, 83.8243963745679, [new(6, 9)], null),
                ("third-repeat", 0, 4, 2, 4, 45, 2, 83.551041476634936, [new(6, 9), new(24, 6)], null),
                ("pure-one", 6, 2, 4, 6, 44, 3, 82.373107568096955, [new(6, 12)], [new(0, 6)]),
                ("pure-repeated", 6, 2, 4, 6, 44, 3, 81.934613344901422, [new(0, 6), new(12, 6)], [new(0, 12)]),
                ("owner-single", 6, 2, 4, 6, 44, 3, 82.44010570140847, [new(0, 6), new(12, 6)], [new(0, 12)]),
                ("owner-repeated", 6, 2, 4, 6, 44, 3, 82.182034429162329, [new(0, 6), new(12, 6)], [new(0, 12)]),
            })
            {
                var (ownerWindow, additionalOwnerWindow, openDelay) = sample switch
                {
                    "owner-single" => (new SignalBranchWindow(6, 6), (SignalBranchWindow?)null, 80.566899794069272),
                    "owner-repeated" => (new SignalBranchWindow(0, 6), new SignalBranchWindow(12, 6), 80.56345742756524),
                    _ => ((SignalBranchWindow?)null, (SignalBranchWindow?)null, 80.560486723370445),
                };
                var filename = sample + ".khcs";
                var imported = SignalFiles.Read(Path.Combine(threeOriginsFolder, filename));
                var project = Path.Combine(branchExchangeFolder.FullName, sample + ".khcm26");
                var exchange = Path.Combine(branchExchangeFolder.FullName, filename);
                SignalFiles.Write(project, imported);
                var saved = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, saved);
                var reopened = SignalFiles.Read(exchange);
                var betaSaved = SignalFiles.Read(Path.Combine(threeOriginsFolder, "beta", filename));
                foreach (var roundTrip in new[] { imported, saved, reopened, betaSaved })
                {
                    var geometry = roundTrip.FiveLegGeometry!;
                    var phase = geometry.Phases[phaseIndex];
                    var stage = roundTrip.Stages[phaseIndex];
                    if (phaseIndex == 6)
                    {
                        // The beta orders the records by their first green, which can change the phase's listed owner.
                        var permission = new Dictionary<int, (SignalThroughRoutes Routes, IReadOnlyList<SignalBranchWindow> Windows)>
                        {
                            [phase.From] = (phase.BranchOnly, stage.ThroughLeftWindow is { } initialWindow
                                ? [initialWindow, .. stage.AdditionalThroughLeftWindows ?? []] : []),
                            [phase.ConcurrentBranch!.From] = (phase.ConcurrentBranch.Routes, stage.ConcurrentLeftWindows ?? []),
                        };
                        foreach (var added in phase.AdditionalConcurrentBranches ?? [])
                            permission.Add(added.From, (added.Routes, added.LeftWindows ?? []));
                        SignalBranchWindow[] ownerWindows = ownerWindow is null ? [] :
                            additionalOwnerWindow is null ? [ownerWindow] : [ownerWindow, additionalOwnerWindow];
                        Check(permission.Count == 3 &&
                            permission.All(pair => pair.Value.Routes == SignalThroughRoutes.Left) &&
                            permission[1].Windows.SequenceEqual(ownerWindows) &&
                            permission[firstConcurrent].Windows.SequenceEqual(firstWindows ?? []) &&
                            permission[addedOrigin].Windows.SequenceEqual(windows ?? []), sample + " 세 접근로의 분기 녹색 구간 보존");
                    }
                    else
                        Check(phase.From == 1 && phase.ConcurrentBranch == new SignalBranchPhasePermission(firstConcurrent, SignalThroughRoutes.Left) &&
                            stage.ConcurrentLeftWindows is null &&
                            phase.AdditionalConcurrentBranches is [{ Routes: SignalThroughRoutes.Left, RightWindows: null } branch] &&
                            branch.From == addedOrigin && (windows is null ? branch.LeftWindows is null : branch.LeftWindows?.SequenceEqual(windows) == true),
                            sample + " 세 접근로의 허용 이동 보존");
                    var movement = geometry.Movements.Single(move => move.From == addedOrigin && move.Kind == "TL");
                    Check(movement.Active && movement.To == addedExit && movement.Cars == cars && movement.Heavy == heavy,
                        sample + " 추가 분기의 기종점 수요 보존");
                }
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(reopened), "open", openDelay);
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen", openDelay);
                CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened), "recorded", recordedDelay);
                CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(betaSaved), "recorded", recordedDelay);

                void CheckBeta(SignalResult result, string state, double delay)
                {
                    Check(result is { Cycle: 220, Los: "E" }, sample + " 주기와 서비스수준");
                    Near(result.Delay, delay, 1e-9, sample + " 교차로 지체");
                    CheckFiveLegMovements(result, Path.Combine(threeOriginsFolder, $"{sample}-{state}.csv"), sample + " " + state);
                }
            }

            foreach (var (sample, signalCycle, hasCrosswalk, queue, openDelay, openLos, retainedGreen) in
                new (string, int, bool, double, double, string, double?)[]
            {
                ("five-green-right", 165, true, 3.5, 24.958571149383864, "B", null),
                ("six-green-right", 198, true, 0d, 67.456440199897841, "D", null),
                ("six-green-right-no-crosswalk", 198, false, 0d, 67.456440199897841, "D", null),
                ("five-right-signal", 165, false, 3.5, 24.958571149383864, "B", 30),
                ("six-right-signal", 198, false, 0d, 67.456440199897841, "D", 30),
                ("six-right-signal-retained", 198, false, 0d, 67.455243499264327, "D", 20),
                ("five-right-phase", 181, false, 3.5, 107.74575564905737, "F", 12),
                ("six-right-phase", 220, false, 0d, 77.959057639020244, "E", 18),
                ("five-right-combined", 181, false, 3.5, 26.551758216115402, "B", 42),
                ("six-right-combined", 220, false, 0d, 77.963860398777811, "E", 48),
                ("six-right-combined-clears", 219, false, 0d, 77.481291646293329, "E", 48),
                ("six-right-combined-holds", 219, false, 0d, 77.481291646293329, "E", 48),
                ("five-right-combined-zero", 177, false, 3.5, 25.749742513501705, "B", 42),
                ("six-right-combined-zero", 216, false, 0d, 76.036552496501045, "E", 48),
                ("five-dedicated-ped", 165, true, 3.5, 24.958571149383864, "B", 30),
                ("six-right-phase-ped", 220, true, 0d, 77.959057639020244, "E", 18),
            })
            {
                var expectsDedicatedRight = retainedGreen.HasValue;
                var combinedRight = sample.Contains("-right-combined", StringComparison.Ordinal);
                var separateRight = combinedRight || sample.Contains("-right-phase", StringComparison.Ordinal);
                var noRightClearance = sample.EndsWith("-zero", StringComparison.Ordinal);
                var rightAllRed = noRightClearance || signalCycle == 219 ? 0 : 1;
                var betaMovementFixture = sample switch
                {
                    "five-dedicated-ped" => "five-right-signal",
                    "six-right-phase-ped" => "six-right-phase",
                    _ => sample,
                };
                var greenRightFolder = Path.Combine(fiveLegFolder, expectsDedicatedRight ? "DedicatedRight" : "GreenOnlyRight");
                var name = sample + ".khcs";
                var source = SignalFiles.Read(Path.Combine(greenRightFolder, name));
                var project = Path.Combine(branchExchangeFolder.FullName, sample + ".khcm26");
                var exchange = Path.Combine(branchExchangeFolder.FullName, name);
                SignalFiles.Write(project, source);
                var saved = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, saved);
                var reopened = SignalFiles.Read(exchange);
                var betaSaved = SignalFiles.Read(Path.Combine(greenRightFolder, "beta", name));
                foreach (var roundTrip in new[] { saved, reopened, betaSaved })
                {
                    var approach = roundTrip.Approaches[0];
                    Check(approach.ProhibitRightOnRed == !expectsDedicatedRight && approach.DedicatedRightSignal == expectsDedicatedRight &&
                        approach.KhcsRightSignalGreen == retainedGreen &&
                        roundTrip.Stages[0].For(approach.Direction).HasFlag(SignalTurn.Right) == (expectsDedicatedRight && (!separateRight || combinedRight)) &&
                        (approach.RightTiming is not null) == hasCrosswalk &&
                        approach.Right == source.Approaches[0].Right && approach.Lanes[^1].Queue == queue,
                        sample + " 우회전 통행 방법·보행녹색·교통량·초기대기 보존");
                    if (separateRight)
                        Check(roundTrip.FiveLegGeometry!.Phases[^1] is { RightOnly: true, From: 1 } &&
                            roundTrip.Stages[^1].For(approach.Direction) == SignalTurn.Right &&
                            roundTrip.Stages[^1].Green == retainedGreen - (combinedRight ? 30 : 0) &&
                            roundTrip.Stages[^1].Yellow == (noRightClearance ? 0 : 3) &&
                            roundTrip.Stages[^1].AllRed == rightAllRed, sample + " 우회전 별도 현시 보존");
                    if (expectsDedicatedRight && hasCrosswalk)
                        Check(approach.RightTiming == new SignalRightTiming(33, 15), sample + " 우회전 전용신호와 병용하는 보행녹색 보존");
                }
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(reopened), "open", openDelay, openLos);
                CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen", openDelay, openLos);
                if (signalCycle is 165 or 177 or 181)
                    CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened), "recorded",
                        sample switch
                        {
                            "five-right-combined" => 33.682509946810562,
                            "five-right-combined-zero" => 32.710294935949427,
                            "five-right-phase" => 103.49835843512368,
                            _ => 31.182916437228279,
                        }, separateRight && !combinedRight ? "F" : "C");
                else
                {
                    var result = SignalAnalysis.Calculate(saved);
                    var right = result.ImportedMovementResults!.Single(move => move is { ApproachId: 1, Code: "RTOG" });
                    Near(right.Demand, 64 + 3 * 1.8, 1e-9, sample + " 편람 보정교통량");
                    var effectiveRightGreen = noRightClearance ? 47.7 :
                        (separateRight ? 17.7 : 0) + (!separateRight || combinedRight ? 29.7 : 0);
                    Near(right.Capacity, 2200 / 1.2 * effectiveRightGreen / signalCycle, 1e-9, sample + " 편람 녹색 우회전 용량");
                    if (expectsDedicatedRight && hasCrosswalk)
                    {
                        var overlappingPedestrian = saved with { Approaches = [saved.Approaches[0] with { RightTiming = new(205, 4) }, .. saved.Approaches.Skip(1)] };
                        try
                        {
                            SignalAnalysis.Calculate(overlappingPedestrian);
                            throw new InvalidOperationException(sample + " 보행녹색과 겹치는 우회전 전용신호를 허용했습니다.");
                        }
                        catch (InvalidDataException error) when (error.Message.Contains("우회전 전용신호와 보행녹색이 겹칩니다", StringComparison.Ordinal)) { }
                    }
                }

                void CheckBeta(SignalResult result, string state, double delay, string los)
                {
                    Check(result.Cycle == signalCycle && result.Los == los, sample + " 주기와 서비스수준");
                    Check(result.ImportedMovementResults!.All(move => move is not { ApproachId: 1, Code: "RTOR" }), sample + " 적색 우회전 금지 반영");
                    Near(result.Delay, delay, 1e-9, sample + " 교차로 지체");
                    CheckFiveLegMovements(result, Path.Combine(greenRightFolder, $"{betaMovementFixture}-{state}.csv"), sample + " " + state);
                }
            }

            var standaloneBranches = SignalFiles.Read(Path.Combine(fiveLegFolder, "branch-phase-standalone.khcs"));
            foreach (var (sample, zeroKind, expectedDelay) in new[]
            {
                ("left-zero", "TL", 81.065545763648345),
                ("right-zero", "TR", 81.217762389117368),
            })
            {
                var fixture = "branch-phase-standalone-" + sample;
                var geometry = standaloneBranches.FiveLegGeometry!;
                var movements = geometry.Movements.Select(move => move.From == 1 && move.Kind == zeroKind
                    ? move with { Cars = 0, Heavy = 0 } : move).ToArray();
                var input = standaloneBranches with { FiveLegGeometry = geometry with { Movements = movements } };
                var project = Path.Combine(branchExchangeFolder.FullName, fixture + ".khcm26");
                var khcs = Path.Combine(branchExchangeFolder.FullName, fixture + "-export.khcs");
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(khcs, SignalFiles.Read(project));
                var exchanged = SignalFiles.Read(khcs);
                Check(exchanged.FiveLegGeometry!.Movements.Single(move => move.From == 1 && move.Kind == zeroKind) is
                    { Active: true, Cars: 0, Heavy: 0 }, fixture + " 분기 허용과 명시적인 수요 0의 보존");
                var opened = SignalAnalysis.CalculateKhcsBetaComparison(exchanged);
                var recorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchanged);
                Check(opened is { Cycle: 220, Los: "E" } && recorded is { Cycle: 220, Los: "E" }, fixture + " 신호 주기와 서비스수준");
                Near(opened.Delay, 80.560486723370445, 1e-9, fixture + " 베타 열기 지체");
                Near(recorded.Delay, expectedDelay, 1e-9, fixture + " 베타 기종점 반영 지체");
                CheckFiveLegMovements(opened, Path.Combine(fiveLegFolder, "branch-phase-standalone-open.csv"), fixture);
                CheckFiveLegMovements(recorded, Path.Combine(fiveLegFolder, fixture + "-recorded.csv"), fixture);
                if (args.Length == 1)
                    File.Copy(khcs, Path.Combine(args[0], Path.GetFileName(khcs)), overwrite: true);
            }

            var resavedWrap = SignalFiles.Read(Path.Combine(fiveLegFolder, "branch-phase-five-wrap-beta-resaved.khcs"));
            Check(resavedWrap.Cycle == 167 && resavedWrap.Stages[^1] is { Green: 30, Yellow: 3, AllRed: 2 } &&
                resavedWrap.Stages[0].ThroughRightWindow == new SignalBranchWindow(0, 10), "베타 재저장 5지 신호에서 전적색과 녹색 구간 보존");
            CheckFiveLegMovements(SignalAnalysis.CalculateKhcsBetaComparison(resavedWrap),
                Path.Combine(fiveLegFolder, "branch-phase-five-wrap-open.csv"), "베타 재저장 5지 신호 전적색 대조");
            CheckFiveLegMovements(SignalAnalysis.CalculateKhcsRecordedBranchComparison(resavedWrap),
                Path.Combine(fiveLegFolder, "branch-phase-five-wrap-recorded.csv"), "베타 재저장 5지 신호 중복 기종점 수요 대조");

            foreach (var (sample, queue, rightLanes, openDelay, recordedDelay) in new[]
            {
                ("shared", 0d, 1, 80.560886712991476, 81.657707001103546),
                ("shared-queued", 6d, 1, 80.594794635615784, 81.691293902094912),
                ("shared-with-right", 0d, 2, 80.551990154994485, 81.657707001103546),
            })
            {
                var fixture = "different-green-" + sample;
                var input = SignalFiles.Read(Path.Combine(fiveLegFolder, fixture + ".khcs"));
                var native = Path.Combine(branchExchangeFolder.FullName, fixture + ".khcm26");
                var khcs = Path.Combine(branchExchangeFolder.FullName, fixture + "-export.khcs");
                SignalFiles.Write(native, input);
                SignalFiles.WriteOfficial(khcs, SignalFiles.Read(native));
                var reopened = SignalFiles.Read(khcs);
                var lanes = reopened.FiveLegGeometry!.Branches.Where(branch => branch.From == 1).ToArray();
                Check(lanes.Contains(new SignalFileBranch(1, 3, true, true)) && lanes.Count(branch => branch.Right) == rightLanes &&
                    reopened.Approaches[0].Lanes[2].Queue == queue, fixture + " 공용차로 허용 이동과 초기대기 교환");
                var odRows = File.ReadLines(khcs).SkipWhile(line => line != "[Movements]").Skip(1).Select(line => line.Split('|')).ToArray();
                Check(odRows.Single(row => row.Length == 9 && row[0] == "1" && row[2] == "TL")[6] == "7" &&
                    odRows.Single(row => row.Length == 9 && row[0] == "1" && row[2] == "TR")[6] == "1", fixture + " 기종점의 실제 허용 현시");
                var opened = SignalAnalysis.CalculateKhcsBetaComparison(reopened);
                var recorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened);
                Check(opened is { Cycle: 220, Los: "E" } && recorded is { Cycle: 220, Los: "E" }, fixture + " 신호 주기와 서비스수준");
                Near(opened.Delay, openDelay, 1e-9, fixture + " 베타 열기 지체");
                Near(recorded.Delay, recordedDelay, 1e-9, fixture + " 베타 기종점 반영 지체");
                CheckFiveLegMovements(opened, Path.Combine(fiveLegFolder, fixture + "-open.csv"), fixture);
                CheckFiveLegMovements(recorded, Path.Combine(fiveLegFolder, fixture + "-recorded.csv"), fixture);
                if (args.Length == 1)
                    File.Copy(khcs, Path.Combine(args[0], Path.GetFileName(khcs)), overwrite: true);
            }
        }
        finally { branchExchangeFolder.Delete(true); }

        var upstreamProjectFolder = Directory.CreateTempSubdirectory("khcm26-five-leg-upstream-");
        try
        {
            foreach (var project in new[] { six, SignalFiles.Read(Path.Combine(fiveLegFolder, "beta-saved.khcs")) })
            {
                var automatic = SignalAnalysis.Calculate(project).Approaches[0];
                var automaticThrough = automatic.Groups.Single(group => group.Turns == SignalTurn.Through);
                // 식 8-7: Xu ≤ 1. Larger values are refused (user decision 2026-11-30; they used to be clamped to 1).
                try
                {
                    SignalAnalysis.Calculate(project with { Approaches = [project.Approaches[0] with { UpstreamSaturation = 1.4 }, .. project.Approaches.Skip(1)] });
                    Check(false, "상류 포화도 1.4 거절");
                }
                catch (InvalidDataException) { }
                foreach (var entered in new[] { 0d, .75, 1d })
                {
                    var manual = project with { Approaches = [project.Approaches[0] with { UpstreamSaturation = entered }, .. project.Approaches.Skip(1)] };
                    var path = Path.Combine(upstreamProjectFolder.FullName, "upstream.khcm26");
                    SignalFiles.Write(path, manual);
                    var reopened = SignalFiles.Read(path);
                    Check(reopened.Approaches[0].UpstreamSaturation == entered, "5·6지 직접 상류 포화도 저장·재열기");
                    var result = SignalAnalysis.Calculate(reopened).Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
                    var variation = 1 - .91 * Math.Pow(Math.Min(1, entered), 2.68);
                    var excess = automaticThrough.Saturation - 1;
                    var expected = 225 * (excess + Math.Sqrt(excess * excess +
                        16 * variation * automaticThrough.Saturation * automaticThrough.Lanes.Length / automaticThrough.Capacity));
                    Near(result.IncrementalDelay, expected, 1e-9, "5·6지 직접 상류 포화도 식 8-6·8-7");
                    Near(result.UniformDelay, automaticThrough.UniformDelay, 1e-9, "5·6지 직접 상류 포화도 균일지체");
                    Near(result.Capacity, automaticThrough.Capacity, 1e-9, "5·6지 직접 상류 포화도 용량");
                }
            }
            var direct = six with { Approaches = [six.Approaches[0] with { UpstreamSaturation = .75 }, .. six.Approaches.Skip(1)] };
            var khcs = Path.Combine(upstreamProjectFolder.FullName, "upstream.khcs");
            try
            {
                SignalFiles.WriteOfficial(khcs, direct);
                throw new InvalidOperationException("KHCS 내보내기에서 직접 입력한 상류 포화도를 잃었습니다.");
            }
            catch (InvalidDataException) { }
            Check(!File.Exists(khcs), "직접 상류 포화도를 잃는 KHCS 파일 차단");
        }
        finally { upstreamProjectFolder.Delete(true); }

        foreach (var (sample, source, cycle, delay, los) in new[]
        {
            ("both", "six-od-marked", 198, 69.932937431799274, "D"),
            ("zero-main", "six-od-zero-through", 198, 69.407796543572672, "D"),
            ("full", "beta-timed-full", 198, 70.07039816743071, "E"),
            ("left", "beta-timed-left", 198, 69.981388959939153, "D"),
            ("right", "beta-timed-right", 198, 69.96443432479866, "D"),
            ("width", "beta-timed-width", 198, 69.948680880972461, "D"),
            ("multi", "beta-timed-multi", 198, 69.7706581549229, "D"),
            ("multi-both", "beta-timed-multi-both", 198, 69.754187404787118, "D"),
            ("five", "beta-timed-five", 140, 44.542357197978951, "C"),
        })
        {
            var timedBeta = SignalFiles.Read(Path.Combine(fiveLegFolder, source + ".khcs"));
            var betaResult = SignalAnalysis.CalculateKhcsBetaComparison(timedBeta);
            Check(betaResult.Cycle == cycle && betaResult.Los == los, $"다지 분기 베타 비교 {sample} 서비스수준과 주기");
            Near(betaResult.Delay, delay, 1e-9, $"다지 분기 베타 비교 {sample} 교차로 지체");
            CheckFiveLegMovements(betaResult, Path.Combine(fiveLegFolder, "beta-timed-" + sample + ".csv"), sample);
        }
        CheckFiveLegComparisonCases("beta-queue", ["through", "unassigned"], fiveLegFolder, args);
        CheckFiveLegComparisonCases("beta-arrival", ["middle", "zero"], fiveLegFolder, args);
        CheckFiveLegComparisonCases("beta-od", ["combined-both", "combined-unassigned"], fiveLegFolder, args);
        CheckFiveLegArrivalEndpoints(Path.Combine(fiveLegFolder, "ArrivalEndpoints"));
        CheckFiveLegApproachPrecision(Path.Combine(fiveLegFolder, "ApproachPrecision"));
        CheckFiveLegTimingPrecision(Path.Combine(fiveLegFolder, "TimingPrecision"));
        CheckFiveLegClearanceSettings(Path.Combine(fiveLegFolder, "ClearanceSettings"));
        CheckFiveLegOpposingLanes(Path.Combine(fiveLegFolder, "OpposingLanes"));
        CheckFiveLegExclusiveRightStorage(Path.Combine(fiveLegFolder, "ExclusiveRightStorage"));
        CheckFiveLegSharedRightStorage(Path.Combine(fiveLegFolder, "SharedRightStorage"), 8);
        CheckFiveLegSharedRightStorage(Path.Combine(fiveLegFolder, "ParallelRightLanes"), 10);
        CheckFiveLegSharedRightStorage(Path.Combine(fiveLegFolder, "SharedRightCommonBranch"), 8);
        CheckFiveLegManualPooledBranch(Path.Combine(fiveLegFolder, "SharedRightCommonBranch"));
        CheckFiveLegManualRestrictedBranch(Path.Combine(fiveLegFolder, "SharedRightCommonBranch"));
        CheckFiveLegSharedRightStorage(Path.Combine(fiveLegFolder, "SharedRightTimedBranch"), 15);
        CheckFiveLegManualSeparatedBranch(Path.Combine(fiveLegFolder, "SharedRightTimedBranch"));
        CheckFiveLegManualTimedSharedThrough(Path.Combine(fiveLegFolder, "SharedRightTimedBranch"));
        CheckSixLegManualCommonAndTimedBranch(Path.Combine(fiveLegFolder, "SharedRightTimedBranch"));
        CheckSixLegBetaCommonAndTimedBranch(Path.Combine(fiveLegFolder, "CommonAndTimedBranch"));
        SignalSeparatedOverlapChecks.Verify(Path.Combine(fiveLegFolder, "SeparatedOverlap"));
    }
}
