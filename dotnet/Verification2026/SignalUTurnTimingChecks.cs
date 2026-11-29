using System.Globalization;
using Khcm.Edition2026;

internal static class SignalUTurnTimingChecks
{
    public static void Verify()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalTiming");
        var folder = Directory.CreateTempSubdirectory("khcm-uturn-timing-");
        try
        {
            VerifyManualPedestrianTiming(folder.FullName);
            VerifyGreenOnlyRight(Path.Combine(fixtures, "UTurn"), folder.FullName);
            VerifyAdjacentLeftAndSharedRight(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal", "SharedUTurnAdjacent"),
                folder.FullName);
            foreach (var line in File.ReadLines(Path.Combine(fixtures, "khcs-fixed-cycle-uturn.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var label = $"{fields[0]} 최소녹색 우선 {fields[1]}";
                var input = SignalFiles.Read(Path.Combine(fixtures, "UTurn", fields[0]));
                var comparison = SignalAnalysis.CompareKhcsFixedTiming(input, bool.Parse(fields[1]));
                Check(comparison.Allocation.Feasible == bool.Parse(fields[2]) &&
                    comparison.Allocation.Greens.SequenceEqual(Entries(fields[3]).Select(int.Parse)), label + " 녹색 배분");
                var phases = Entries(fields[4]).Select(row => row.Split(':')).ToArray();
                Check(comparison.PhaseInputs.Count == phases.Length, label + " 현시 수");
                foreach (var (phase, expected) in comparison.PhaseInputs.Zip(phases))
                {
                    Near(phase.CriticalFlowRatio, Number(expected[0]), label + " 교통량비");
                    Near(phase.MinimumGreen, Number(expected[1]), label + " 최소녹색");
                }
                CheckSummary(comparison.Original, fields[5], fields[6], label + " 기존");
                if (!comparison.Allocation.Feasible)
                {
                    Check(comparison.Candidate is null, label + " 최소녹색 미충족 후보 제외");
                    continue;
                }
                Check(comparison.Candidate is not null && comparison.AnalysisError is null, label + " " + comparison.AnalysisError);
                CheckSummary(comparison.Candidate!, fields[7], fields[8], label + " 후보");
                CheckGroups(comparison.Candidate!, fields[9], label);

                var candidate = comparison.CandidateInput!;
                var crossings = Entries(fields[10]);
                Check(crossings.Length == candidate.Approaches.Count(approach => approach.UTurnTiming is not null), label + " 보행녹색 유턴 수");
                foreach (var row in crossings)
                {
                    var values = row.Split(':');
                    var direction = SignalFiveLegGeometry.DirectionAt(int.Parse(values[0]));
                    var crossing = candidate.Approaches.Single(approach => approach.Direction == direction).UTurnTiming!;
                    Near(crossing.PedestrianGreenStart, Number(values[1]), label + " 후보 보행녹색 시작");
                    Near(crossing.PedestrianGreenDuration, Number(values[2]), label + " 후보 보행녹색 지속시간");
                }
                var projectPath = Path.Combine(folder.FullName, "candidate.khcm26");
                SignalFiles.Write(projectPath, candidate);
                CheckRoundTrip(SignalFiles.Read(projectPath), "자체 프로젝트");
                if (candidate.Approaches.Count >= 3)
                {
                    var exchangePath = Path.ChangeExtension(projectPath, "khcs");
                    SignalFiles.WriteOfficial(exchangePath, candidate);
                    CheckRoundTrip(SignalFiles.Read(exchangePath), "KHCS");
                }

                void CheckRoundTrip(SignalInput reopened, string format)
                {
                    var east = candidate.Approaches.Single(approach => approach.UTurnTiming is not null || !approach.UTurn.IsEmpty());
                    var stored = reopened.Approaches.Single(approach => approach.Direction == east.Direction);
                    Check(stored.UTurn == east.UTurn && stored.DedicatedUTurnSignal == east.DedicatedUTurnSignal &&
                        stored.UTurnTiming == east.UTurnTiming && stored.GreenArrival == east.GreenArrival &&
                        stored.Through == east.Through && stored.Right == east.Right && stored.RightTiming == east.RightTiming &&
                        stored.DedicatedRightSignal == east.DedicatedRightSignal &&
                        stored.Lanes.SequenceEqual(east.Lanes), label + $" {format} 유턴 모드·교통량·차로 보존");
                    if (east.DedicatedRightSignal)
                    {
                        double RightGreen(SignalInput plan, SignalApproach approach) => approach.KhcsRightSignalGreen ??
                            plan.Stages.Where(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Right)).Sum(stage => stage.Green);
                        Near(RightGreen(reopened, stored), RightGreen(candidate, east), label + $" {format} 우회전 전용녹색 보존");
                    }
                    Check(reopened.Stages.Zip(candidate.Stages).All(pair => pair.First.Green == pair.Second.Green &&
                        pair.First.Yellow == pair.Second.Yellow && pair.First.AllRed == pair.Second.AllRed &&
                        pair.First.For(east.Direction) == pair.Second.For(east.Direction)), label + $" {format} 유턴 현시 보존");
                    CheckSummary(SignalAnalysis.CalculateKhcsBetaComparison(reopened), fields[7], fields[8], label + $" {format} 재열기");
                }
            }
        }
        finally { folder.Delete(recursive: true); }
    }

    private static void VerifyManualPedestrianTiming(string folder)
    {
        var exclusive = SignalExamples.PedestrianUTurn();
        var simultaneous = exclusive.Approaches.Single() with
        {
            Right = new(50),
            RightTiming = new(50, 25),
            Lanes = [.. exclusive.Approaches[0].Lanes, new(SignalTurn.Right)],
        };
        foreach (var example in new[]
        {
            exclusive, SignalExamples.SharedPedestrianUTurn(), SignalExamples.AuxiliaryUTurnLane(),
            exclusive with { Name = "보행녹색 단독 유턴", Approaches =
                [exclusive.Approaches[0] with { UTurnTiming = new(50, 25, false) }] },
            exclusive with { Name = "같은 횡단보도를 쓰는 우회전과 유턴", Approaches = [simultaneous] },
        })
        {
            var plan = example with { Stages = example.Stages.Select(stage => stage with { MinimumGreen = 5 }).ToArray() };
            var fixedTiming = SignalAnalysis.Optimize(plan);
            Check(!fixedTiming.Input.Stages.Select(stage => stage.Green).SequenceEqual(plan.Stages.Select(stage => stage.Green)),
                plan.Name + " 고정 주기에서 보행녹색을 유지한 배분");
            CheckCandidate(fixedTiming, 100);
            var range = SignalAnalysis.OptimizeRange(plan, 90, 100, 5);
            Check(range.All(trial => trial.Timing.RequestedCycleFound), plan.Name + " 90~100초 보행녹색 유지");
            foreach (var trial in range) CheckCandidate(trial.Timing, (double)trial.Cycle);
            var impossible = SignalAnalysis.Optimize(plan, null, null, 24);
            Check(impossible is { RequestedCycleFound: false, UnavailableReason: not null } && ReferenceEquals(impossible.Input, plan),
                plan.Name + " 25초 보행녹색을 유지할 수 없는 24초 주기 제외");

            var path = Path.Combine(folder, "manual-pedestrian-uturn.khcm26");
            SignalFiles.Write(path, range[0].Timing.Input);
            var reopened = SignalFiles.Read(path);
            Check(reopened.Approaches[0].UTurnTiming == range[0].Timing.Input.Approaches[0].UTurnTiming &&
                reopened.Approaches[0].RightTiming == range[0].Timing.Input.Approaches[0].RightTiming,
                plan.Name + " 유턴과 우회전 보행녹색 저장");
            Near(SignalAnalysis.Calculate(reopened).Delay, range[0].Timing.Candidate.Delay!.Value,
                plan.Name + " 보행녹색 최적화의 자체 프로젝트 재열기");

            void CheckCandidate(SignalTimingResult timing, double cycle)
            {
                var approach = timing.Input.Approaches.Single();
                var crossing = approach.UTurnTiming!;
                var first = timing.Input.Stages[0];
                var second = timing.Input.Stages[1];
                var start = first.Green + first.Yellow + first.AllRed + second.Green + second.Yellow + second.AllRed;
                Near(crossing.PedestrianGreenStart, start, plan.Name + " 보행녹색 시작 현시");
                Check((crossing with { PedestrianGreenStart = 50 }) == example.Approaches[0].UTurnTiming,
                    plan.Name + " 지속시간·유턴 허용 방식·대기공간 보존");
                if (approach.RightTiming is { } right)
                    Near(right.PedestrianGreenStart, crossing.PedestrianGreenStart, plan.Name + " 동일 횡단보도 시작");
                Near(timing.Candidate.Cycle, cycle, plan.Name + " 후보 주기");
                var repeated = SignalAnalysis.Calculate(timing.Input);
                Near(repeated.Delay, timing.Candidate.Delay!.Value, plan.Name + " 후보 재계산 지체");
                var pedestrian = repeated.Approaches.Single().Groups.SelectMany(group => group.UTurnMovements ?? [])
                    .Single(movement => movement.Name == "보행녹색 유턴");
                Near(pedestrian.EffectiveGreen, 24.7, plan.Name + " 보행녹색 유턴 유효녹색");
                Near(pedestrian.AnalysisCycle, crossing.IncludesProtectedLeft ? start + 25 - first.Green : cycle,
                    plan.Name + " 표 8C-1 유턴 분석주기");
            }
        }
        Console.WriteLine("제8장 보행녹색 유턴 편람 최적화 · 전용·공용·부가 차로와 우회전 공통 보행녹색 검증");
    }

    private static void VerifyAdjacentLeftAndSharedRight(string fixtures, string folder)
    {
        VerifyManualGreenOnlySharedRight(fixtures);
        VerifyManualGreenOnlySharedRightWithoutUTurn(fixtures, folder);
        VerifyMultipleExclusiveLanes(fixtures, folder);
        VerifyBetaMultipleExclusiveLanes(Path.Combine(fixtures, "NoUTurn"), "two-through-beta.csv");
        VerifyBetaMultipleExclusiveLanes(Path.Combine(fixtures, "NoUTurn"), "two-right-beta.csv");
        VerifySharedRightArrival(Path.Combine(fixtures, "NoUTurn"), folder);
        VerifySharedRightInitialQueue(Path.Combine(fixtures, "NoUTurn"), folder);
        VerifyBetaGreenOnlySharedRightWithoutUTurn(Path.Combine(fixtures, "NoUTurn"), folder);
        VerifyBetaRedRightTail(Path.Combine(fixtures, "NoUTurn", "RedRightTail"), folder);
        var projects = File.ReadLines(Path.Combine(fixtures, "adjacent-left-through-right-beta.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]);
        foreach (var project in projects)
        {
            var source = SignalFiles.Read(Path.Combine(fixtures, project.Key));
            var ownFile = Path.Combine(folder, "adjacent-left-through-right.khcm26");
            var exchange = Path.ChangeExtension(ownFile, "khcs");
            SignalFiles.Write(ownFile, source);
            var own = SignalFiles.Read(ownFile);
            SignalFiles.WriteOfficial(exchange, own);
            var plans = new List<SignalInput> { source, own, SignalFiles.Read(exchange) };
            var betaSaved = Path.Combine(fixtures, "beta", project.Key);
            var redTail = project.Key.StartsWith("red-tail-ut-", StringComparison.Ordinal);
            var greenTail = project.Key.StartsWith("green-tail-ut-", StringComparison.Ordinal);
            if (redTail || greenTail)
                plans.Add(SignalFiles.Read(betaSaved));
            foreach (var plan in plans)
            {
                if (redTail) CheckManualRedRightTailScope(plan);
                if (greenTail) VerifyManualQueuedGreenRightTail(plan, project.Key);
                var original = source.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                var reopened = plan.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(original.Lanes.SequenceEqual(reopened.Lanes) && original.Right == reopened.Right &&
                    original.UTurn == reopened.UTurn && original.DedicatedRightSignal == reopened.DedicatedRightSignal &&
                    original.ProhibitRightOnRed == reopened.ProhibitRightOnRed && original.GreenArrival == reopened.GreenArrival,
                    project.Key + " 차로·초기대기·도착률·회전 수요·우회전 신호 보존");
                var result = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                var summary = project.Single(row => row[1] == "summary");
                Near(result.Cycle, Number(summary[4]), project.Key + " 주기");
                Near(result.Approaches.Sum(approach => approach.Demand), Number(summary[5]), project.Key + " 보정교통량");
                Near(result.Delay, Number(summary[6]), project.Key + " 교차로 지체");
                Check(result.Los == summary[7], project.Key + " 서비스수준");
                var east = result.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                foreach (var row in project.Where(row => row[1] == "lane"))
                {
                    var lane = east.LaneAllocation!.Single(candidate => candidate.Lane == int.Parse(row[2]));
                    var demand = row[3] switch
                    {
                        "THOG" => lane.Through,
                        "RTOG" => lane.SharedGreenRight ?? lane.Right,
                        "RTOR" => lane.Right - (lane.SharedGreenRight ?? 0),
                        _ => lane.Left,
                    };
                    Near(demand, Number(row[4]), project.Key + " 차로별 배분 " + row[2]);
                }
                foreach (var row in project.Where(row => row[1] == "movement"))
                {
                    var direction = SignalFiveLegGeometry.DirectionAt((int.Parse(row[2]) - 1) * 3);
                    var access = result.Approaches.Single(approach => approach.Direction == direction);
                    var actual = ReadAdjacentLeftAndSharedRightMovement(access, row[3]);
                    var label = project.Key + " " + direction + " " + row[3];
                    Near(actual.Demand, Number(row[4]), label + " 보정교통량");
                    Near(actual.Capacity, Number(row[5]), label + " 용량");
                    Near(actual.Delay, Number(row[6]), label + " 지체");
                }
            }
        }
        Console.WriteLine("제8장 유·좌, 좌회전 전용, 직진 전용, 직·우 배치의 베타 원시 결과와 파일 왕복");
    }

    private static void VerifyManualQueuedGreenRightTail(SignalInput plan, string label)
    {
        var entry = plan.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
        var result = SignalAnalysis.Calculate(plan).Approaches.Single(approach => approach.Direction == entry.Direction);
        var allocation = result.LaneAllocation!;
        var shared = allocation.Single(lane => lane.Lane == 4);
        Check(shared.Turns == SignalTurn.Through, label + " 편람 직진 전용 재분류");
        Near(shared.Through, 175, label + " 편람 직진 배정");
        Near(shared.Right, 0, label + " 편람 공용차로 우회전 배정");
        Near(allocation.Single(lane => lane.Lane == 5).Right, 120, label + " 편람 우회전 전용차로 배정");
        foreach (var (turn, demand, supply, queue) in new[]
        {
            (SignalTurn.Through, 350d, 4400d, entry.Lanes[2].Queue + entry.Lanes[3].Queue),
            (SignalTurn.Right, 120d, 2200d / 1.2, entry.Lanes[4].Queue),
        })
        {
            const double period = .25;
            var capacity = supply * 41.7 / plan.Cycle;
            var clearFraction = Math.Min(1, queue / (capacity - demand) / period);
            var expected = 1800 * (queue / capacity * clearFraction +
                Math.Max(0, queue / capacity + (demand / capacity - 1) * period));
            var group = result.Groups.Single(group => group.Turns == turn);
            Near(group.Capacity, capacity, label + " 편람 차로군 용량");
            Near(group.QueueDelay, expected, label + " 편람 차로군 대기행렬 지체");
        }
    }

    private static void VerifyBetaRedRightTail(string fixtures, string folder)
    {
        var samples = File.ReadLines(Path.Combine(fixtures, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]);
        foreach (var sample in samples)
        {
            var original = SignalFiles.Read(Path.Combine(fixtures, sample.Key));
            var ownFile = Path.Combine(folder, "red-right-tail.khcm26");
            var exchange = Path.ChangeExtension(ownFile, "khcs");
            SignalFiles.Write(ownFile, original);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(ownFile));
            var betaReopen = SignalFiles.Read(Path.Combine(fixtures, "beta", sample.Key));
            var originalEast = original.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
            foreach (var plan in new[] { original, betaReopen, SignalFiles.Read(exchange) })
            {
                var east = plan.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(!east.ProhibitRightOnRed && east.Lanes.SequenceEqual(originalEast.Lanes) &&
                    east.Through == originalEast.Through && east.Right == originalEast.Right &&
                    east.Left == originalEast.Left && east.RightTiming == originalEast.RightTiming &&
                    east.GreenArrival == originalEast.GreenArrival,
                    sample.Key + " 노면표시·초기대기·교통량·도착률·적색 우회전 현시 보존");
                CheckManualRedRightTailScope(plan);

                var result = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                var summary = sample.Single(row => row[1] == "summary");
                Near(result.Cycle, Number(summary[4]), sample.Key + " 주기");
                Near(result.Approaches.Sum(approach => approach.Demand), Number(summary[5]), sample.Key + " 보정교통량");
                Near(result.Delay, Number(summary[6]), sample.Key + " 교차로 지체");
                Check(result.Los == summary[7], sample.Key + " 서비스수준");
                foreach (var row in sample.Where(row => row[1] == "movement"))
                {
                    var direction = SignalFiveLegGeometry.DirectionAt((int.Parse(row[2]) - 1) * 3);
                    var approach = result.Approaches.Single(candidate => candidate.Direction == direction);
                    var actual = ReadAdjacentLeftAndSharedRightMovement(approach, row[3]);
                    var label = sample.Key + " " + direction + " " + row[3];
                    Near(actual.Demand, Number(row[4]), label + " 보정교통량");
                    Near(actual.Capacity, Number(row[5]), label + " 용량");
                    Near(actual.Delay, Number(row[6]), label + " 지체");
                }

                var allocation = result.Approaches.Single(approach => approach.Direction == east.Direction).LaneAllocation!;
                foreach (var row in sample.Where(row => row[1] == "lane"))
                {
                    var lane = allocation.Single(item => item.Lane == int.Parse(row[2]));
                    var demand = row[3] switch
                    {
                        "THOG" => lane.Through,
                        "RTOG" => lane.SharedGreenRight ?? 0,
                        "RTOR" => lane.Right - (lane.SharedGreenRight ?? 0),
                        _ => lane.Left,
                    };
                    Near(demand, Number(row[4]), sample.Key + " 차로 " + row[2] + " " + row[3]);
                }
            }
        }
        Console.WriteLine("제8장 직·우 공용차로와 우회전 전용차로 병설 · 유턴 없는 적색 허용 109건, 이동류 684행, 차로 배정 596행 검증");
    }

    private static void CheckManualRedRightTailScope(SignalInput input)
    {
        try
        {
            SignalAnalysis.Calculate(input);
            throw new InvalidOperationException("편람 371쪽의 적색 허용 배치 적용 범위를 확인해야 합니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("2.6.3.3", StringComparison.Ordinal)) { }
    }

    private static void VerifyBetaGreenOnlySharedRightWithoutUTurn(string fixtures, string folder)
    {
        var rows = File.ReadLines(Path.Combine(fixtures, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]);
        foreach (var sample in rows)
        {
            var original = SignalFiles.Read(Path.Combine(fixtures, sample.Key));
            var beta = SignalFiles.Read(Path.Combine(fixtures, "beta", sample.Key));
            if (sample.Key == "four-350-120.khcs")
            {
                // For three equally wide lanes, the potential equilibrium puts negative right-turn demand in the shared lane.
                const decimal trialSharedRight = 120m - (350m + 1.2m * 120m) / (3m * 1.2m);
                Check(trialSharedRight < 0, "편람 평형의 공용차로 우회전 배분 음수");
                var manual = SignalAnalysis.Calculate(original);
                var lane = manual.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).LaneAllocation![2];
                Check(lane.Turns == SignalTurn.Through, "편람 평형에 따른 직진 전용 재분류");
                Near(lane.Through, 175, "편람 공용차로의 직진 전용 배정");
                Near(lane.Right, 0, "편람 공용차로의 우회전 배정");
                Near(manual.Delay, 38.23522829063045, "편람 모드의 교차로 지체");
                var sharedRight = sample.Single(row => row[1] == "lane" && row[2] == "3" && row[3] == "RTOG");
                Near(Number(sharedRight[4]), 120, "KHCS 원시값의 공용차로 우회전 배정");
            }
            var project = Path.Combine(folder, "green-only-beta-without-uturn.khcm26");
            var exchange = Path.ChangeExtension(project, "khcs");
            SignalFiles.Write(project, original);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
            foreach (var input in new[] { original, beta, SignalFiles.Read(exchange) })
            {
                var east = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                var originalEast = original.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(east.ProhibitRightOnRed && east.Lanes.SequenceEqual(originalEast.Lanes) &&
                    east.Phf == originalEast.Phf && east.Grade == originalEast.Grade && east.Left == originalEast.Left &&
                    east.Through == originalEast.Through && east.Right == originalEast.Right,
                    sample.Key + " 차로·적색 우회전 금지·PHF·경사·차종별 교통량 유지");
                var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
                var summary = sample.Single(row => row[1] == "summary");
                Near(result.Cycle, Number(summary[4]), sample.Key + " 주기");
                Near(result.Approaches.Sum(approach => approach.Demand), Number(summary[5]), sample.Key + " 보정교통량");
                Near(result.Delay, Number(summary[6]), sample.Key + " 교차로 지체");
                Check(result.Los == summary[7], sample.Key + " 서비스수준");
                foreach (var row in sample.Where(row => row[1] == "movement"))
                {
                    var direction = SignalFiveLegGeometry.DirectionAt((int.Parse(row[2]) - 1) * 3);
                    var approach = result.Approaches.Single(item => item.Direction == direction);
                    var actual = direction == SignalDirection.Eastbound
                        ? DisplayedMovement(approach, row[3])
                        : ReadAdjacentLeftAndSharedRightMovement(approach, row[3]);
                    var label = sample.Key + " " + direction + " " + row[3];
                    Near(actual.Demand, Number(row[4]), label + " 보정교통량");
                    Near(actual.Capacity, Number(row[5]), label + " 용량");
                    Near(actual.Delay, Number(row[6]), label + " 지체");
                }
                var allocation = result.Approaches.Single(approach => approach.Direction == east.Direction).LaneAllocation!;
                foreach (var row in sample.Where(row => row[1] == "lane"))
                {
                    var lane = allocation.Single(item => item.Lane == int.Parse(row[2]));
                    var demand = row[3] switch { "THOG" => lane.Through, "RTOG" => lane.Right, _ => lane.Left };
                    Near(demand, Number(row[4]), sample.Key + " 차로 " + row[2] + " " + row[3]);
                }
                if (east.Lanes.Any(lane => lane.Queue > 0))
                {
                    var manual = SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.Direction == east.Direction);
                    foreach (var group in manual.Groups)
                    {
                        var queue = group.Lanes.Sum(lane => east.Lanes[lane - 1].Queue);
                        const double analysisHours = .25;
                        var clearance = group.Capacity > group.Demand
                            ? Math.Min(1, queue / ((group.Capacity - group.Demand) * analysisHours)) : 1;
                        var expected = 1800 * (queue / group.Capacity * clearance +
                            Math.Max(0, queue / group.Capacity + (group.Demand / group.Capacity - 1) * analysisHours));
                        Near(group.QueueDelay, expected, sample.Key + " 편람 차로군 초기대기 지체");
                    }
                }
            }
        }
        Console.WriteLine("제8장 유턴 없는 직·우 공용차로 · KHCS 24건, 이동류 132행, 차로 배정 108행 및 편람 초기대기 지체 검증");

        static (double Demand, double Capacity, double? Delay) DisplayedMovement(SignalApproachResult approach, string code)
        {
            var turn = code switch
            {
                "LTOG" => SignalTurn.Left, "THOG" => SignalTurn.Through, "RTOG" => SignalTurn.Right,
                _ => throw new InvalidDataException($"알 수 없는 이동류 {code}"),
            };
            var displayed = approach.Directions!.Single(movement => movement.Turn == turn);
            return (displayed.Demand, displayed.Capacity, displayed.Delay);
        }
    }

    private static void VerifyManualGreenOnlySharedRight(string fixtures)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "adjacent-two-right-mixed-stop.khcs"));
        var east = source.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
        const SignalTurn shared = SignalTurn.Through | SignalTurn.Right;
        foreach (var (through, right, marking, sharedThrough, sharedRight) in new[]
        {
            (350d, 200d, shared, 350 - 590d / 3, 200 - 590d / 3 / 1.2),
            (350d, 120d, SignalTurn.Through, 175d, 0d),
            (20d, 120d, SignalTurn.Right, 0d, 60d),
        })
        {
            var plan = source with { Approaches = source.Approaches.Select(approach => approach != east ? approach :
                approach with { Through = new(through), Right = new(right) }).ToArray() };
            var result = SignalAnalysis.Calculate(plan).Approaches.Single(approach => approach.Direction == east.Direction);
            var lanes = result.LaneAllocation!;
            Check(lanes[3].Turns == marking, "표 8-19 직·우 공용차로의 실질적 이용");
            Near(lanes[3].Through, sharedThrough, "표 8-19 공용차로 직진 배정");
            Near(lanes[3].Right, sharedRight, "표 8-19 공용차로 우회전 배정");
            Near(lanes.Sum(lane => lane.Through), through, "직진 수요 보존");
            Near(lanes.Sum(lane => lane.Right), right, "우회전 수요 보존");
            Near(result.Volume, through + right + east.Left.Total + east.UTurn.Total, "접근로 실측 교통량 보존");
            if (marking == shared)
            {
                var throughRight = result.Groups.Single(group => group.Turns == shared);
                Check(throughRight.Lanes.SequenceEqual(new[] { 3, 4, 5 }), "표 8-28 직진·우회전 차로군");
                var load = (through + 1.2 * right) / 6600;
                Near(throughRight.Capacity, (through + right) * 41.7 / 123 / load, "표 8-19 평형 기반 차로군 용량");
            }
        }

        // Width factors for 3.0, 2.6 and 2.8 m are 1, 0.86 and 0.93, respectively.
        var throughBoundary = 1.2 * 106 / (0.86 + 0.93);
        const double rightBoundary = 244.8; // 1.2 × 102 × (1 + 0.86) / 0.93
        var unequalLanes = east.Lanes.Select((lane, index) => index switch
        {
            3 => lane with { Width = 2.6 },
            4 => lane with { Width = 2.8 },
            _ => lane,
        }).ToArray();
        foreach (var (boundary, right, atBoundary, below, above) in new[]
        {
            (throughBoundary, 106d, SignalTurn.Right, SignalTurn.Right, shared),
            (rightBoundary, 102d, SignalTurn.Through, shared, SignalTurn.Through),
        })
        foreach (var (offset, expected) in new[] { (-.01, below), (0, atBoundary), (.01, above) })
        {
            var through = boundary + offset;
            var plan = source with { Approaches = source.Approaches.Select(approach => approach != east ? approach :
                approach with { Lanes = unequalLanes, Through = new(through), Right = new(right) }).ToArray() };
            var lanes = SignalAnalysis.Calculate(plan).Approaches.Single(approach => approach.Direction == east.Direction).LaneAllocation!;
            Check(lanes[3].Turns == expected, $"폭이 다른 직·우 공용차로의 재분류 경계 {boundary:R} {offset:+0.00;-0.00;0}");
            Near(lanes.Sum(lane => lane.Through), through, "재분류 경계 직진 수요 보존");
            Near(lanes.Sum(lane => lane.Right), right, "재분류 경계 우회전 수요 보존");
        }
        Console.WriteLine("제8장 직·우 공용차로 · 폭이 다른 전용·공용차로 재분류 경계 6건 검증");
        CheckManualRedRightTailScope(SignalFiles.Read(Path.Combine(fixtures, "adjacent-two-right-mixed.khcs")));
    }

    private static void VerifyManualGreenOnlySharedRightWithoutUTurn(string fixtures, string folder)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "adjacent-two-right-mixed-stop.khcs"));
        var east = source.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
        const SignalTurn shared = SignalTurn.Through | SignalTurn.Right;
        foreach (var leftLane in new[] { false, true })
        foreach (var (through, right, marking, expectedThrough, expectedRight) in new[]
        {
            (350d, 200d, shared, 350 - 590d / 3, 200 - 590d / 3 / 1.2),
            (350d, 120d, SignalTurn.Through, 175d, 0d),
            (20d, 120d, SignalTurn.Right, 0d, 60d),
        })
        {
            var eastInput = east with
            {
                Lanes = east.Lanes.Skip(leftLane ? 1 : 2).ToArray(),
                Left = leftLane ? east.Left : new(),
                Through = new(through), Right = new(right), UTurn = new(), UTurnTiming = null, RightTiming = null,
            };
            var plan = source with
            {
                Approaches = source.Approaches.Select(approach => approach == east ? eastInput : approach).ToArray(),
                Stages = leftLane ? source.Stages : source.Stages.Skip(1).ToArray(),
            };
            var project = Path.Combine(folder, "green-only-without-uturn.khcm26");
            var exchange = Path.ChangeExtension(project, "khcs");
            SignalFiles.Write(project, plan);
            SignalFiles.WriteOfficial(exchange, plan);
            foreach (var input in new[] { plan, SignalFiles.Read(project), SignalFiles.Read(exchange) })
            {
                var result = SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.Direction == east.Direction);
                var lanes = result.LaneAllocation!;
                var common = lanes[^2];
                Check(common.Turns == marking, "유턴 없는 직·우 공용차로의 분류");
                Near(common.Through, expectedThrough, "유턴 없는 공용차로 직진 배정");
                Near(common.Right, expectedRight, "유턴 없는 공용차로 우회전 배정");
                Near(lanes.Sum(lane => lane.Through), through, "유턴 없는 직진 수요 보존");
                Near(lanes.Sum(lane => lane.Right), right, "유턴 없는 우회전 수요 보존");
                Near(lanes.Sum(lane => lane.Left), eastInput.Left.Equivalent(eastInput.Phf), "전용차로 좌회전 환산수요 보존");
                Near(result.Volume, eastInput.Left.Total + through + right, "유턴 없는 접근로 실측 교통량");
                if (marking == shared)
                    Near(result.Groups.Single(group => group.Turns == shared).Capacity,
                        (through + right) * 41.7 / input.Cycle / ((through + 1.2 * right) / 6600),
                        "유턴 없는 직진·우회전 차로군 용량");
            }
        }
        Console.WriteLine("제8장 유턴 없는 적색 우회전 금지 · 직·우 공용차로 6건의 배분·용량·파일 왕복 검증");
    }

    private static void VerifyMultipleExclusiveLanes(string fixtures, string folder)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "adjacent-two-right-mixed-stop.khcs"));
        var east = source.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
        const SignalTurn shared = SignalTurn.Through | SignalTurn.Right;
        // Table 8-19 with footnote 4, applying lane width factors to five different widths.
        const double straight = 2200, secondStraight = 2046, sharedFlow = 1892, firstRight = 2123, secondRight = 1969;
        const double green = 41.7;
        foreach (var twoRightLanes in new[] { false, true })
        {
            var rightFlow = firstRight + (twoRightLanes ? secondRight : 0);
            var mixedRight = twoRightLanes ? 260d : 200d;
            var load = (350 + 1.2 * mixedRight) / (straight + secondStraight + sharedFlow + rightFlow);
            foreach (var left in new[] { false, true })
            foreach (var (through, right, use, sharedThrough, sharedRight, firstThrough) in new[]
            {
                (350d, mixedRight, shared, 350 - load * (straight + secondStraight), mixedRight - load * rightFlow / 1.2, load * straight),
                (350d, 100d, SignalTurn.Through, 350 * sharedFlow / (straight + secondStraight + sharedFlow), 0d,
                    350 * straight / (straight + secondStraight + sharedFlow)),
                (20d, 120d, SignalTurn.Right, 0d, 120 * sharedFlow / (sharedFlow + rightFlow),
                    20 * straight / (straight + secondStraight)),
            })
            {
                SignalLane[] lanes = [new(SignalTurn.Through, 3), new(SignalTurn.Through, 2.8),
                    new(shared, 2.6), new(SignalTurn.Right, 2.9)];
                if (twoRightLanes) lanes = [.. lanes, new(SignalTurn.Right, 2.7)];
                var entry = east with
                {
                    Lanes = left ? [new(SignalTurn.Left), .. lanes] : lanes,
                    Left = left ? east.Left : new(), Through = new(through), Right = new(right), UTurn = new(),
                    UTurnTiming = null, RightTiming = null,
                };
                var plan = source with
                {
                    Approaches = source.Approaches.Select(approach => approach == east ? entry : approach).ToArray(),
                    Stages = left ? source.Stages : source.Stages.Skip(1).ToArray(),
                };
                var project = Path.Combine(folder, "green-only-two-through.khcm26");
                var exchange = Path.ChangeExtension(project, "khcs");
                SignalFiles.Write(project, plan);
                SignalFiles.WriteOfficial(exchange, plan);
                foreach (var input in new[] { plan, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    var result = SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.Direction == east.Direction);
                    var allocation = result.LaneAllocation!;
                    var first = left ? 1 : 0;
                    Check(allocation[first + 2].Turns == use, "복수 전용차로가 있는 직·우 공용차로 분류");
                    Near(allocation[first + 2].Through, sharedThrough, "공용차로 직진 수요");
                    Near(allocation[first + 2].Right, sharedRight, "공용차로 우회전 수요");
                    Near(allocation[first].Through, firstThrough, "첫 번째 직진 전용차로 배분");
                    Near(allocation[first + 1].Through, firstThrough * secondStraight / straight, "두 번째 직진 전용차로 배분");
                    Near(allocation[first + 3].Right, (right - sharedRight) * firstRight / rightFlow, "첫 번째 우회전 전용차로 배분");
                    if (twoRightLanes)
                        Near(allocation[first + 4].Right, (right - sharedRight) * secondRight / rightFlow, "두 번째 우회전 전용차로 배분");
                    Near(allocation.Sum(lane => lane.Through), through, "직진 방향의 총수요 보존");
                    Near(allocation.Sum(lane => lane.Right), right, "우회전 방향의 총수요 보존");
                    Near(result.Volume, entry.Left.Total + through + right, "접근로 관측 교통량");
                    var capacity = use == shared ? (through + right) * green / input.Cycle / load
                        : (straight + secondStraight + (use == SignalTurn.Through ? sharedFlow : 0) +
                            (rightFlow + (use == SignalTurn.Right ? sharedFlow : 0)) / 1.2) * green / input.Cycle;
                    Near(result.Groups.Where(group => !group.Turns.HasFlag(SignalTurn.Left)).Sum(group => group.Capacity),
                        capacity, "직진·우회전 총용량");
                }
            }
        }
        Console.WriteLine("제8장 복수 직진·우회전 전용차로와 직·우 공용차로 · 배분·재분류·용량 및 파일 왕복 검증");
    }

    private static void VerifyBetaMultipleExclusiveLanes(string fixtures, string csv)
    {
        foreach (var row in File.ReadLines(Path.Combine(fixtures, csv)).Skip(1))
        {
            var fields = row.Split(',');
            var input = SignalFiles.Read(Path.Combine(fixtures, fields[0]));
            var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
            Near(result.Cycle, Number(fields[1]), fields[0] + " 주기");
            Near(result.Delay, Number(fields[2]), fields[0] + " 교차로 평균지체");
            Check(result.Los == fields[3], fields[0] + " 서비스수준");
            Near(result.Approaches.Sum(approach => approach.Demand), Number(fields[4]), fields[0] + " 교차로 교통류율");
            var east = result.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
            var lanes = east.LaneAllocation!;
            var first = lanes[0].Turns == SignalTurn.Left ? 1 : 0;
            Near(lanes[first].Through, Number(fields[5]), fields[0] + " 직진 1차로");
            Near(lanes[first + 1].Through, Number(fields[6]), fields[0] + " 직진 2차로");
            Near(lanes[first + 2].Through, Number(fields[7]), fields[0] + " 공용차로 직진");
            for (var i = 8; i < fields.Length; i++)
                Near(lanes[first + i - 6].Right, Number(fields[i]), fields[0] + " 우회전 수요");
        }
    }

    private static void VerifySharedRightArrival(string fixtures, string folder)
    {
        const string csv = "two-right-arrival-beta.csv";
        VerifyBetaMultipleExclusiveLanes(fixtures, csv);
        const SignalTurn shared = SignalTurn.Through | SignalTurn.Right;
        const SignalDirection east = SignalDirection.Eastbound;
        foreach (var row in File.ReadLines(Path.Combine(fixtures, csv)).Skip(1))
        {
            var name = row.Split(',')[0];
            var input = SignalFiles.Read(Path.Combine(fixtures, name));
            var entry = input.Approaches.Single(approach => approach.Direction == east);
            var arrival = entry.GreenArrival!.Value;
            var uncoordinated = input with
            {
                Approaches = input.Approaches.Select(approach => approach.Direction == east
                    ? approach with { GreenArrival = null } : approach).ToArray(),
            };
            var reference = SignalAnalysis.Calculate(uncoordinated).Approaches.Single(approach => approach.Direction == east);

            // Independent Table 8-19 load and Eq. 8-10. The displayed through green is 42 s in these cases.
            var turn = entry.Through.Total == 20 ? SignalTurn.Through : entry.Right.Total == 100 ? SignalTurn.Through : shared;
            var load = entry.Through.Total == 20 ? 20d / 4246 :
                entry.Right.Total == 100 ? 350d / 6138 : (350 + 1.2 * 260) / 10230;
            var greenRatio = 42 / input.Cycle;
            var red = 1 - greenRatio;
            var remaining = 1 - arrival;
            var factor = remaining * (red + load * remaining / (1 - load * arrival / greenRatio)) /
                (red * red / (1 - load));
            var project = Path.Combine(folder, "green-only-coordinated.khcm26");
            var exchange = Path.ChangeExtension(project, "khcs");
            SignalFiles.Write(project, input);
            SignalFiles.WriteOfficial(exchange, input);
            foreach (var restored in new[] { input, SignalFiles.Read(project), SignalFiles.Read(exchange) })
            {
                Near(restored.Approaches.Single(approach => approach.Direction == east).GreenArrival, arrival, name + " 도착률 보존");
                var result = SignalAnalysis.Calculate(restored).Approaches.Single(approach => approach.Direction == east);
                Check(result.LaneAllocation!.SequenceEqual(reference.LaneAllocation!), name + " 차로별 수요 및 실질 이용 유지");
                var group = result.Groups.Single(group => group.Turns == turn);
                var baseline = reference.Groups.Single(group => group.Turns == turn);
                Near(group.Capacity, baseline.Capacity, name + " 차로군 용량 유지");
                Near(group.ProgressionFactor, factor, name + " 식 8-10의 연동보정계수");
                Near(group.Delay, baseline.Delay + (factor - 1) * baseline.UniformDelay, name + " 표 8-63·8-64의 지체 보정");
                if (turn == shared)
                    foreach (var movement in group.RightTurn!.Movements)
                        Near(movement.ProgressionFactor, factor, name + " 공용차로 방향별 연동보정");
                else
                {
                    var right = result.Groups.Single(group => group.Turns == SignalTurn.Right);
                    Near(right.Delay, reference.Groups.Single(group => group.Turns == SignalTurn.Right).Delay, name + " 별도 우회전 차로군 지체");
                }
            }
        }
        Console.WriteLine("제8장 직·우 공용차로 녹색신호 도착률 · 편람 식 8-10, 파일 왕복 및 베타 12건 대조");
    }

    private static void VerifySharedRightInitialQueue(string fixtures, string folder)
    {
        const string csv = "two-right-queue-beta.csv";
        VerifyBetaMultipleExclusiveLanes(fixtures, csv);
        const SignalTurn shared = SignalTurn.Through | SignalTurn.Right;
        const SignalDirection east = SignalDirection.Eastbound;
        const double period = .25;
        static SignalApproachResult East(SignalInput input) =>
            SignalAnalysis.Calculate(input).Approaches.Single(approach => approach.Direction == east);

        static void CheckQueue(SignalLaneGroup group, SignalLaneGroup baseline, double queue, double cycle, string label)
        {
            Near(group.Capacity, baseline.Capacity, label + " 초기대기 입력 전후 용량");
            Near(group.Demand, baseline.Demand, label + " 초기대기 입력 전후 수요");
            // Table 8-6 and Tables 8-63 and 8-64, keeping the queue delay separate from arrival adjustment.
            var occupied = queue / baseline.Capacity;
            var spare = baseline.Capacity - baseline.Demand;
            var clearance = spare > 0 ? queue / spare : double.PositiveInfinity;
            var fraction = Math.Min(1, clearance / period);
            var queueDelay = clearance < period ? 1800 * occupied * fraction :
                1800 * (2 * occupied - spare * period / baseline.Capacity);
            var uniform = baseline.UniformDelay;
            var factor = baseline.ProgressionFactor;
            var expected = baseline.Saturation < 1
                ? fraction * ((cycle - baseline.Green) / 2 - (1 - factor) * uniform) +
                    (1 - fraction) * (factor * uniform + baseline.IncrementalDelay) + queueDelay
                : uniform - (1 - factor) * uniform * baseline.Saturation + queueDelay;
            Near(group.QueueDelay, queueDelay, label + " 평균대기행렬지체");
            Near(group.Delay, Math.Max(0, expected), label + " 차로군 평균접근지체");
        }

        foreach (var row in File.ReadLines(Path.Combine(fixtures, csv)).Skip(1))
        {
            var name = row.Split(',')[0];
            var input = SignalFiles.Read(Path.Combine(fixtures, name));
            var entry = input.Approaches.Single(approach => approach.Direction == east);
            var queueFree = input with { Approaches = input.Approaches.Select(approach => approach.Direction == east
                ? approach with { Lanes = approach.Lanes.Select(lane => lane with { Queue = 0 }).ToArray() }
                : approach).ToArray() };
            var baseline = East(queueFree);
            var queueByGroup = entry.Through.Total == 20 ? new[] { (SignalTurn.Through, 5d), (SignalTurn.Right, 17d) }
                : entry.Right.Total == 100 ? new[] { (SignalTurn.Through, 12d), (SignalTurn.Right, 10d) }
                : new[] { (shared, 22d) };

            var project = Path.Combine(folder, "green-only-queue.khcm26");
            var exchange = Path.ChangeExtension(project, "khcs");
            SignalFiles.Write(project, input);
            SignalFiles.WriteOfficial(exchange, input);
            foreach (var restored in new[] { input, SignalFiles.Read(project), SignalFiles.Read(exchange) })
            {
                var queues = restored.Approaches.Single(approach => approach.Direction == east).Lanes;
                Check(queues.Select(lane => lane.Queue).SequenceEqual(entry.Lanes.Select(lane => lane.Queue)), name + " 차로별 초기대기 보존");
                var result = East(restored);
                Check(result.LaneAllocation!.SequenceEqual(baseline.LaneAllocation!), name + " 초기대기 입력 전후 배정");
                foreach (var (turn, queue) in queueByGroup)
                    CheckQueue(result.Groups.Single(group => group.Turns == turn),
                        baseline.Groups.Single(group => group.Turns == turn), queue, input.Cycle, name);
            }
        }

        var sample = SignalFiles.Read(Path.Combine(fixtures, "two-right-queue-without-left-350-260-65.khcs"));
        SignalInput WithQueue(double demandScale, double queue) => sample with
        {
            Approaches = sample.Approaches.Select(approach => approach.Direction != east ? approach : approach with
            {
                Through = new(350 * demandScale), Right = new(260 * demandScale),
                Lanes = approach.Lanes.Select((lane, index) => lane with { Queue = index == 2 ? queue : 0 }).ToArray(),
            }).ToArray(),
        };
        foreach (var demandScale in new[] { 1d, 8d })
        {
            var baseline = East(WithQueue(demandScale, 0)).Groups.Single(group => group.Turns == shared);
            var cutoff = (baseline.Capacity - baseline.Demand) * period;
            foreach (var queue in cutoff > 0 ? new[] { cutoff - .01, cutoff, cutoff + .01 } : new[] { 20d })
            {
                var group = East(WithQueue(demandScale, queue)).Groups.Single(group => group.Turns == shared);
                CheckQueue(group, baseline, queue, sample.Cycle, $"편람 초과수요 또는 초기대기 해소 경계 {queue:R}");
            }
        }
        Console.WriteLine("제8장 직·우 공용차로 초기대기 · 분류별 대기행렬, 해소 경계 및 베타 12건 대조");
    }

    private static (double Demand, double Capacity, double? Delay) ReadAdjacentLeftAndSharedRightMovement(
        SignalApproachResult approach, string code)
    {
        if (approach.Direction != SignalDirection.Eastbound)
        {
            var group = approach.Groups.Single();
            return (group.Demand, group.Capacity, group.Delay);
        }
        if (code == "LTOG" && approach.Groups.All(group => group.UTurnMovements is null))
        {
            var left = approach.Groups.Single(group => group.Turns == SignalTurn.Left);
            return (left.Demand, left.Capacity, left.Delay);
        }
        if (code is "UTOG" or "UTOR" or "LTOG")
        {
            var turn = approach.Groups.SelectMany(group => group.UTurnMovements ?? []).Single(move =>
                code == "LTOG" ? move.Turn == SignalTurn.Left :
                    move.Turn == SignalTurn.UTurn && (move.Name == "보행녹색 유턴") == (code == "UTOR"));
            return (turn.Demand, turn.Capacity, turn.ControlDelay);
        }
        if (code == "THOG")
        {
            var through = approach.Directions!.Single(move => move.Turn == SignalTurn.Through);
            return (through.Demand, through.Capacity, through.Delay);
        }
        var right = approach.Groups.Single(group => group.RightTurn is not null).RightTurn!.Movements
            .Where(move => move.Turn == SignalTurn.Right).ToArray();
        if (code == "RTOG")
        {
            var green = right.Single(move => move.Name is "녹색 우회전" or "전용신호 녹색 우회전");
            return (green.Demand, green.KhcsDisplayedCapacity ?? green.Capacity, green.AccessDelay);
        }
        var red = right.Where(move => move.Name.Contains("적색")).ToArray();
        var demand = red.Sum(move => move.Demand);
        return (demand, red.Sum(move => move.KhcsDisplayedCapacity ?? move.Capacity),
            demand == 0 ? red[0].AccessDelay : red.Sum(move => move.Demand * move.AccessDelay!.Value) / demand);
    }

    private static void VerifyGreenOnlyRight(string fixtures, string folder)
    {
        var movements = File.ReadLines(Path.Combine(fixtures, "green-only-beta-movements.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        var laneDemands = File.ReadLines(Path.Combine(fixtures, "green-only-beta-lanes.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        foreach (var fields in File.ReadLines(Path.Combine(fixtures, "green-only-beta-summary.csv")).Skip(1)
                     .Select(line => line.Split(',')))
        {
            var label = "녹색 우회전 " + fields[0];
            var input = SignalFiles.Read(Path.Combine(fixtures, "green-only-" + fields[0]));
            var originalEast = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
            var ownFile = Path.Combine(folder, "green-only.khcm26");
            var officialFile = Path.ChangeExtension(ownFile, "khcs");
            SignalFiles.Write(ownFile, input);
            SignalFiles.WriteOfficial(officialFile, input);
            foreach (var plan in new[] { input, SignalFiles.Read(ownFile), SignalFiles.Read(officialFile) })
            {
                var east = plan.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(east.ProhibitRightOnRed && east.UTurnTiming is not null, label + " 적색 금지와 보행녹색 입력 보존");
                Check(east.Lanes.SequenceEqual(originalEast.Lanes) && east.GreenArrival == originalEast.GreenArrival &&
                    east.RightTiming?.Geometry?.AuxiliaryLaneWidth == originalEast.RightTiming?.Geometry?.AuxiliaryLaneWidth &&
                    east.RightTiming?.Geometry?.AuxiliaryInitialQueue == originalEast.RightTiming?.Geometry?.AuxiliaryInitialQueue,
                    label + " 차로폭·초기대기·녹색신호 도착률 보존");
                var result = SignalAnalysis.CalculateKhcsBetaComparison(plan);
                Near(result.Cycle, Number(fields[1]), label + " 주기");
                Near(result.Delay, Number(fields[2]), label + " 교차로 지체");
                Check(result.Los == fields[3], label + " 서비스수준");
                Near(result.Approaches.Sum(approach => approach.Demand), Number(fields[4]), label + " 교차로 보정교통량");
                CheckGreenOnlyMovements(result, movements[fields[0]], label);
                foreach (var row in laneDemands[fields[0]])
                {
                    var access = result.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                    var lane = access.LaneAllocation!.Single(candidate => candidate.Lane == int.Parse(row[1]));
                    Near(lane.Through, Number(row[2]), label + " 차로 " + row[1] + " 직진 배분");
                }
            }
        }
        VerifyGreenOnlyTiming(fixtures, folder);
        Console.WriteLine("제8장 유·좌 공용 및 직·우 공용차로의 녹색 우회전 베타 원시 결과와 파일 왕복");
    }

    private static void VerifyGreenOnlyTiming(string fixtures, string folder)
    {
        var movements = File.ReadLines(Path.Combine(fixtures, "green-only-timing-movements.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]));
        foreach (var fields in File.ReadLines(Path.Combine(fixtures, "green-only-fixed-timing.csv")).Skip(1)
                     .Select(line => line.Split(',')))
        {
            var label = $"{fields[0]} 고정 주기 {fields[1]}";
            var input = SignalFiles.Read(Path.Combine(fixtures, fields[0]));
            var timing = SignalAnalysis.CompareKhcsFixedTiming(input, bool.Parse(fields[1]));
            Check((timing.Candidate is not null) == bool.Parse(fields[2]), label + " 최소녹색 충족");
            Check(timing.Allocation.Greens.SequenceEqual(Entries(fields[3]).Select(int.Parse)), label + " 녹색 배분");
            var phases = Entries(fields[4]).Select(row => row.Split(':')).ToArray();
            Check(timing.PhaseInputs.Count == phases.Length, label + " 현시 수");
            foreach (var (phase, expected) in timing.PhaseInputs.Zip(phases))
            {
                Near(phase.CriticalFlowRatio, Number(expected[0]), label + " 교통량비");
                Near(phase.MinimumGreen, Number(expected[1]), label + " 최소녹색");
            }
            Near(timing.Original.Delay, Number(fields[5]), label + " 기존 지체");
            if (timing.Candidate is { } result && timing.CandidateInput is { } candidate)
            {
                Near(result.Delay, Number(fields[6]), label + " 후보 지체");
                CheckCandidate(candidate, result, movements[(fields[0], fields[1])], label);
            }
        }
        foreach (var group in movements.Where(group => group.Key.Item2 is "default" or "minimum" or "bounded" or "capped"))
        {
            var (project, mode) = group.Key;
            var input = SignalFiles.Read(Path.Combine(fixtures, project));
            var search = SignalAnalysis.CompareKhcsAutomaticTiming(input, prioritizeMinimumGreen: mode == "minimum",
                maximumCycle: mode == "bounded" ? 75 : mode == "capped" ? 25 : null, cycleStep: mode == "bounded" ? 5 : 10);
            CheckCandidate(search.Selected!.Timing.CandidateInput!, search.Selected.Timing.Candidate!, group, $"{project} 자동 주기 {mode}");
        }

        void CheckCandidate(SignalInput candidate, SignalResult result, IEnumerable<string[]> raw, string label)
        {
            var rows = raw.Select(row => new[] { row[0], row[2], row[3], row[4], row[5], row[6] }).ToArray();
            Check(rows.Length > 0, label + " 이동류 대조 자료");
            CheckGreenOnlyMovements(result, rows, label);
            var own = Path.Combine(folder, "green-only-timing.khcm26");
            var official = Path.ChangeExtension(own, "khcs");
            SignalFiles.Write(own, candidate);
            SignalFiles.WriteOfficial(official, candidate);
            foreach (var path in new[] { own, official })
            {
                var reopened = SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(path));
                Near(reopened.Delay, result.Delay!.Value, label + " 후보 재열기 지체");
                Check(reopened.Los == result.Los, label + " 후보 재열기 서비스수준");
                CheckGreenOnlyMovements(reopened, rows, label + " 후보 재열기");
            }
        }
    }

    private static void CheckGreenOnlyMovements(SignalResult result, IEnumerable<string[]> rows, string label)
    {
        foreach (var row in rows)
        {
            var direction = SignalFiveLegGeometry.DirectionAt((int.Parse(row[1]) - 1) * 3);
            var access = result.Approaches.Single(approach => approach.Direction == direction);
            var groups = access.Groups;
            var code = row[2];
            var expected = (Demand: Number(row[3]), Capacity: Number(row[4]), Delay: Number(row[5]));
            var turns = groups.SelectMany(group => group.UTurnMovements ?? []);
            var right = groups.SelectMany(group => group.RightTurn?.Movements ?? [])
                .SingleOrDefault(move => move.Turn == SignalTurn.Right);
            (double Demand, double Capacity, double? Delay) actual;
            if (code is "UTOG" or "UTOR" || code == "LTOG" && direction == SignalDirection.Eastbound)
            {
                var selected = turns.Where(move => code == "LTOG" ? move.Turn == SignalTurn.Left :
                    move.Turn == SignalTurn.UTurn && (move.Name == "보행녹색 유턴") == (code == "UTOR")).ToArray();
                actual = (selected.Sum(move => move.Demand), selected.Sum(move => move.Capacity), selected.First().ControlDelay);
            }
            else if (code == "RTOG")
                actual = (right!.Demand, right.KhcsDisplayedCapacity ?? right.Capacity, right.AccessDelay);
            else
            {
                var turn = code == "THOG" ? SignalTurn.Through : SignalTurn.Left;
                var group = groups.SingleOrDefault(item => item.Turns.HasFlag(turn));
                if (group is null)
                {
                    var movement = access.Directions!.Single(row => row.Turn == turn);
                    actual = (movement.Demand, movement.Capacity, movement.Delay);
                }
                else
                {
                    var sharedRight = group.RightTurn is null ? null : right;
                    var demand = group.Demand - (sharedRight?.Demand ?? 0);
                    var delay = sharedRight is null || demand == 0 ? group.Delay :
                        (group.Demand * group.Delay - sharedRight.Demand * sharedRight.AccessDelay!.Value) / demand;
                    actual = (demand, group.Capacity - (sharedRight?.Capacity ?? 0), delay);
                }
            }
            Near(actual.Demand, expected.Demand, label + " " + code + " 보정교통량");
            Near(actual.Capacity, expected.Capacity, label + " " + code + " 용량");
            Near(actual.Delay, expected.Delay, label + " " + code + " 지체");
        }
    }

    private static void CheckGroups(SignalResult result, string rows, string label)
    {
        var movements = Entries(rows).Select(row => row.Split(':')).Select(row =>
            (Direction: SignalFiveLegGeometry.DirectionAt(int.Parse(row[0])),
                Turn: row[1] switch
                {
                    "LTOG" => SignalTurn.Left, "THOG" => SignalTurn.Through, "UTOG" or "UTOR" => SignalTurn.UTurn,
                    "RTOG" or "RTOR" => SignalTurn.Right,
                    _ => throw new InvalidDataException(row[1]),
                }, Code: row[1], Demand: Number(row[2]), Capacity: Number(row[3]), Green: Number(row[4]), Delay: Number(row[5]))).ToArray();
        foreach (var approach in result.Approaches)
        {
            var recorded = movements.Where(row => row.Direction == approach.Direction).ToArray();
            foreach (var turn in recorded.Select(row => row.Turn).Distinct())
                Check(approach.Groups.Any(group => group.Turns.HasFlag(turn)), label + " 이동류 결과 보존");
            foreach (var group in approach.Groups)
            {
                var laneMovements = recorded.Where(row => group.Turns.HasFlag(row.Turn)).ToArray();
                if (group.RightTurn is { Dedicated: false } rightOnRed && laneMovements.Any(row => row.Code == "RTOR"))
                {
                    var red = laneMovements.Single(row => row.Code == "RTOR");
                    var green = laneMovements.Single(row => row.Code == "RTOG");
                    var sharedThrough = rightOnRed.Movements.FirstOrDefault(movement => movement.Turn == SignalTurn.Through);
                    var redWindows = rightOnRed.Movements.Skip(sharedThrough is null ? 0 : 1).SkipLast(1).ToArray();
                    var greenWindow = rightOnRed.Movements[^1];
                    Near(redWindows.Sum(movement => movement.Demand), red.Demand, label + " 적색 우회전 교통량");
                    Near(redWindows.Sum(movement => movement.KhcsDisplayedCapacity ?? movement.Capacity), red.Capacity, label + " 적색 우회전 용량");
                    Near(redWindows.Take(2).Sum(movement => movement.EffectiveGreen), red.Green, label + " 적색 우회전 유효시간");
                    var redDelay = red.Demand == 0 ? redWindows[0].AccessDelay :
                        redWindows.Sum(movement => movement.Demand * movement.AccessDelay.GetValueOrDefault()) / red.Demand;
                    Near(redDelay, red.Delay, label + " 적색 우회전 제어지체");
                    Near(greenWindow.Demand, green.Demand, label + " 녹색 우회전 교통량");
                    Near(greenWindow.KhcsDisplayedCapacity ?? greenWindow.Capacity, green.Capacity, label + " 녹색 우회전 용량");
                    Near(greenWindow.EffectiveGreen, green.Green, label + " 녹색 우회전 유효시간");
                    Near(greenWindow.AccessDelay, green.Delay, label + " 녹색 우회전 제어지체");
                    if (sharedThrough is not null)
                    {
                        var straight = laneMovements.Single(row => row.Code == "THOG");
                        var rightWindows = rightOnRed.Movements.Where(movement => movement.Turn == SignalTurn.Right).ToArray();
                        Near(group.Demand - rightWindows.Sum(movement => movement.Demand), straight.Demand, label + " 직진 교통량");
                        Near(group.Capacity - rightWindows.Sum(movement => movement.Capacity), straight.Capacity, label + " 직진 용량");
                        Near(sharedThrough.EffectiveGreen, straight.Green, label + " 직진 유효시간");
                        if (group.Lanes.Length == 1)
                            Near(sharedThrough.AccessDelay, straight.Delay, label + " 공용차로 직진 제어지체");
                        else if (straight.Demand > 0)
                        {
                            var rightDelay = rightWindows.Sum(movement => movement.Demand * movement.AccessDelay.GetValueOrDefault());
                            Near((group.Demand * group.Delay - rightDelay) / straight.Demand, straight.Delay, label + " 직진 제어지체");
                        }
                    }
                    continue;
                }
                if (group.Demand == 0)
                {
                    if (group.Turns == SignalTurn.Through && laneMovements.SingleOrDefault().Code == "THOG")
                    {
                        var straight = laneMovements.Single();
                        Near(group.Capacity, straight.Capacity, label + " 수요 0 직진 용량");
                        Near(group.Green, straight.Green, label + " 수요 0 직진 유효녹색");
                        Near(group.Delay, straight.Delay, label + " 수요 0 직진 지체");
                    }
                    if (laneMovements.Any(row => row.Turn == SignalTurn.UTurn))
                    {
                        Check(group.UTurnMovements is { Count: 3 }, label + " 수요 0인 세 이동류 결과 보존");
                        CheckEmptyWindows(group.UTurnMovements!, ["UTOR", "UTOG", "LTOG"]);
                    }
                    if (group.RightTurn is { Dedicated: true } && laneMovements.Length > 0)
                    {
                        var right = laneMovements.Single();
                        Near(group.Demand, right.Demand, label + " 수요 0 우회전 교통량");
                        Near(group.Capacity, right.Capacity, label + " 수요 0 우회전 용량");
                        Near(group.Green, right.Green, label + " 수요 0 우회전 유효녹색");
                        Near(group.Delay, right.Delay, label + " 수요 0 우회전 지체");
                    }
                    continue;
                }
                var selected = laneMovements.Where(row => row.Demand > 0).ToArray();
                Near(group.Demand, selected.Sum(row => row.Demand), label + " 차로군 교통량");
                Near(group.Capacity, (group.SharedUTurn is null ? selected : laneMovements).Sum(row => row.Capacity), label + " 차로군 용량");
                if (group.Turns == (SignalTurn.UTurn | SignalTurn.Left) && group.SharedUTurn is null &&
                    group.UTurnMovements is { Count: 2 } unused)
                {
                    CheckEmptyWindows(unused, ["UTOR", "UTOG"]);
                    Near(group.Green, selected.Single().Green, label + " 차로군 유효녹색");
                }
                else if (group.SharedUTurn is { } shared)
                {
                    var windowsForLane = group.UTurnMovements!;
                    var expectedWalk = selected.Single(row => row.Code == "UTOR");
                    var expectedProtected = selected.Single(row => row.Code == "UTOG");
                    var expectedLeft = laneMovements.Single(row => row.Code == "LTOG");
                    var walk = windowsForLane[0];
                    var greenUTurns = windowsForLane.Skip(1).Where(window => window.Turn == SignalTurn.UTurn).ToArray();
                    Near(walk.Demand, expectedWalk.Demand, label + " 보행 유턴 교통량");
                    Near(walk.Capacity, expectedWalk.Capacity, label + " 보행 유턴 용량");
                    Near(walk.EffectiveGreen, expectedWalk.Green, label + " 보행 유턴 유효녹색");
                    Near(greenUTurns.Sum(window => window.Demand), expectedProtected.Demand, label + " 보호 유턴 교통량");
                    Near(greenUTurns.Sum(window => window.Capacity), expectedProtected.Capacity, label + " 보호 유턴 용량");
                    Near(greenUTurns[^1].EffectiveGreen, expectedProtected.Green, label + " 보호 유턴 유효녹색");
                    Near(shared.UTurn.Delay, expectedWalk.Delay, label + " 보행 유턴 지체");
                    Near(shared.UTurn.Delay, expectedProtected.Delay, label + " 보호 유턴 지체");
                    Near(shared.Left.Delay, expectedLeft.Delay, label + " 공용차로 좌회전 지체");
                    Near(shared.Left.Capacity, expectedLeft.Capacity, label + " 공용차로 좌회전 용량");
                }
                else if (group.UTurnMovements is { Count: 2 } windows && group.Turns == SignalTurn.UTurn)
                {
                    foreach (var (window, code) in windows.Zip(new[] { "UTOR", "UTOG" }))
                    {
                        var expected = selected.Single(row => row.Code == code);
                        Near(window.Demand, expected.Demand, label + " 유턴 이동류 교통량");
                        Near(window.Capacity, expected.Capacity, label + " 유턴 이동류 용량");
                        Near(window.EffectiveGreen, expected.Green, label + " 유턴 이동류 유효녹색");
                    }
                }
                else
                    foreach (var row in selected) Near(group.Green, row.Green, label + " 차로군 유효녹색");
                Near(group.Delay, selected.Sum(row => row.Delay * row.Demand) / group.Demand, label + " 차로군 지체");

                void CheckEmptyWindows(IReadOnlyList<SignalUTurnMovement> windows, string[] codes)
                {
                    foreach (var (window, code) in windows.Zip(codes))
                    {
                        var expected = laneMovements.Single(row => row.Code == code);
                        Near(window.Demand, expected.Demand, label + " 수요 0 이동류 교통량");
                        Near(window.Capacity, expected.Capacity, label + " 수요 0 이동류 용량");
                        Near(window.EffectiveGreen, expected.Green, label + " 수요 0 이동류 유효녹색");
                        Near(window.ControlDelay, expected.Delay, label + " 수요 0 이동류 제어지체");
                    }
                }
            }
        }
    }

    private static void CheckSummary(SignalResult result, string delay, string approaches, string label)
    {
        Near(result.Delay, Number(delay), label + " 교차로 지체");
        var rows = Entries(approaches);
        Check(rows.Length == result.Approaches.Count, label + " 접근로 수");
        foreach (var row in rows)
        {
            var values = row.Split(':');
            var direction = SignalFiveLegGeometry.DirectionAt(int.Parse(values[0]));
            Near(result.Approaches.Single(approach => approach.Direction == direction).Delay,
                Number(values[1]), label + " 접근로 지체");
        }
    }

    private static string[] Entries(string field) => field.Split(';', StringSplitOptions.RemoveEmptyEntries);
    private static double Number(string field) => double.Parse(field, CultureInfo.InvariantCulture);
    private static void Near(double? actual, double expected, string label) =>
        Check(actual is double value && Math.Abs(value - expected) < 1e-9, $"{label}: {actual} / {expected}");
    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }
}
