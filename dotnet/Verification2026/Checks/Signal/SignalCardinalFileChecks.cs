using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalCardinalFiles(string[] args)
    {
        var west = new SignalApproach
        {
            Direction = SignalDirection.Westbound, Name = "서향 조사", Phf = .95, Left = new(157, 20), Through = new(390, 40),
            LeftRadius = 15, Lanes = [new(SignalTurn.Left, 3.25, 3), new(SignalTurn.Through), new(SignalTurn.Through, 3.1)],
        };
        var east = new SignalApproach
        {
            Direction = SignalDirection.Eastbound, Name = "동향 조사", Through = new(550, 45), Right = new(92, 6),
            Lanes = [new(SignalTurn.Through), new(SignalTurn.Right, 3.3)], RightTiming = new(43, 19),
        };
        var north = new SignalApproach
        {
            Direction = SignalDirection.Northbound, Name = "북향 조사", Left = new(265, 28), Lanes = [new(SignalTurn.Left)],
        };
        var cardinalThree = new SignalInput
        {
            Name = "3지 보호현시·적색 우회전",
            Approaches = [west, north, east],
            Stages =
            [
                new() { Green = 40, Permissions = [new(west.Direction, SignalTurn.Through), new(east.Direction, SignalTurn.Through)] },
                new() { Green = 18, AllRed = 1.5, Permissions = [new(west.Direction, SignalTurn.Left | SignalTurn.Through)] },
                new() { Green = 33, Permissions = [new(north.Direction, SignalTurn.Left)] },
            ],
        };
        var south = new SignalApproach
        {
            Direction = SignalDirection.Southbound, Name = "남향 조사", Left = new(100, 12), Through = new(270, 17),
            Lanes = [new(SignalTurn.Left | SignalTurn.Through, 3.4, 1)],
        };
        var cardinalFour = cardinalThree with
        {
            Name = "4지 보호현시·우회전 전용신호",
            Approaches = [south, west, north, east with { RightTiming = null, DedicatedRightSignal = true }],
            Stages = [.. cardinalThree.Stages,
                new() { Green = 30, Permissions = [new(south.Direction, SignalTurn.Left | SignalTurn.Through)] },
                new() { Green = 17, Yellow = 3, AllRed = 1, Permissions = [new(east.Direction, SignalTurn.Right)] }],
        };
        DedicatedRightChecks.Verify(cardinalFour);
        var separateLeftStages = cardinalThree.Stages.Select((stage, index) => index == 1
            ? stage with { Permissions = [new(west.Direction, SignalTurn.Left)] } : stage).ToArray();
        var withoutQueue = west with { Lanes = west.Lanes.Select(lane => lane with { Queue = 0 }).ToArray() };
        var cardinalThreeSeparate = cardinalThree with { Stages = separateLeftStages, Approaches = [withoutQueue, north, east] };
        var cardinalFourSeparate = cardinalThreeSeparate with
        {
            Name = "4지 보호현시·적색 우회전",
            Approaches = [south with { Lanes = [new(SignalTurn.Left | SignalTurn.Through, 3.4)] }, withoutQueue, north, east],
            Stages = [.. separateLeftStages, new() { Green = 30, Permissions = [new(south.Direction, SignalTurn.Left | SignalTurn.Through)] }],
        };
        var cardinalExchange = Directory.CreateTempSubdirectory("khcm26-cardinal-");
        try
        {
            foreach (var (sample, input) in new[]
            {
                ("three", cardinalThree), ("four", cardinalFour),
                ("three-separate", cardinalThreeSeparate), ("four-separate", cardinalFourSeparate),
            })
            {
                var file = Path.Combine(cardinalExchange.FullName, $"cardinal-export-{sample}.khcs");
                SignalFiles.WriteOfficial(file, input);
                var reopened = SignalFiles.Read(file);
                var betaFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal");
                var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, sample + ".khcs"));
                var before = SignalAnalysis.Calculate(input);
                var after = SignalAnalysis.Calculate(reopened);
                foreach (var copy in new[] { reopened, betaSaved })
                {
                    Check(copy.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))
                        .SequenceEqual(input.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))), $"3·4지 {sample} 현시 시간");
                    foreach (var stage in input.Stages.Select((stage, index) => (stage, index)))
                        Check(copy.Stages[stage.index].Permissions.ToHashSet().SetEquals(stage.stage.Permissions),
                            $"3·4지 {sample} 현시 이동");
                    foreach (var a in input.Approaches)
                    {
                        var saved = copy.Approaches.Single(approach => approach.Direction == a.Direction);
                        Check(saved with { Lanes = a.Lanes } == a && saved.Lanes.SequenceEqual(a.Lanes), $"3·4지 {sample} 접근로 입력");
                    }
                }
                Check(after.Los == before.Los && after.Volume == before.Volume, $"3·4지 {sample} 파일 교환 서비스수준·교통량");
                Near(after.Delay, before.Delay!.Value, 1e-9, $"3·4지 {sample} 파일 교환 평균지체");
                Near(SignalAnalysis.Calculate(betaSaved).Delay, before.Delay.Value, 1e-9, $"3·4지 {sample} 베타 재저장 파일의 자체판 평균지체");
                if (sample is "three" or "four")
                {
                    var through = WestThrough(after);
                    Near(through.Green, 60.7, 1e-9, $"3·4지 {sample} 서향 직진 유효녹색");
                    Near(through.Capacity, sample == "three" ? 2631.3300492610838 : 1717.5562700964631, 1e-9,
                        $"3·4지 {sample} 서향 직진 베타 용량");
                    Near(through.Delay, sample == "three" ? 9.523533302636862 : 33.2675288125194, 1e-9,
                        $"3·4지 {sample} 서향 직진 베타 지체");
                }
                if (sample == "three")
                    Near(after.Delay, 25.219474, 1e-6, "3지 연속 직진 베타 교차로 평균지체");
                if (sample.EndsWith("-separate", StringComparison.Ordinal))
                {
                    Near(after.Delay, sample == "three-separate" ? 28.556171174611794 : 56.571914759179954, 1e-9,
                        $"3·4지 {sample} 베타 평균지체");
                    var movements = File.ReadLines(Path.Combine(betaFolder, sample + ".csv")).Skip(1).Select(line => line.Split(',')).ToArray();
                    static double Metric(string[] row, int column) => double.Parse(row[column], System.Globalization.CultureInfo.InvariantCulture);
                    foreach (var (approach, index) in after.Approaches.Select((approach, index) => (approach, index)))
                        foreach (var group in approach.Groups)
                        {
                            var rows = movements.Where(row => Metric(row, 0) == index + 1 && row[1] switch
                            {
                                "LTOG" => group.Turns.HasFlag(SignalTurn.Left),
                                "THOG" => group.Turns.HasFlag(SignalTurn.Through),
                                "RTOG" or "RTOR" => group.Turns.HasFlag(SignalTurn.Right),
                                _ => false,
                            }).ToArray();
                            var demand = rows.Sum(row => Metric(row, 2));
                            Near(group.Demand, demand, 1e-9, $"3·4지 {sample} 차로군 보정교통량");
                            Near(group.Capacity, rows.Sum(row => Metric(row, 3)), 1e-9, $"3·4지 {sample} 차로군 용량");
                            Near(group.Delay, rows.Sum(row => Metric(row, 2) * Metric(row, 4)) / demand, 1e-9, $"3·4지 {sample} 차로군 지체");
                        }
                }
                Console.WriteLine($"3·4지 {sample} 교환 · {after.Cycle:G17}초 · {after.Delay:G17}초/대 · LOS {after.Los}");
                if (args.Length == 1) File.Copy(file, Path.Combine(args[0], Path.GetFileName(file)), overwrite: true);
            }
        }
        finally { cardinalExchange.Delete(true); }

        var longerClearance = cardinalThree with
        {
            Stages = [cardinalThree.Stages[0] with { Green = 38, Yellow = 5 }, .. cardinalThree.Stages.Skip(1)],
        };
        var continuousThrough = SignalAnalysis.Calculate(longerClearance);
        Near(continuousThrough.Delay, 26.352249623809314, 1e-9, "황색을 늘린 3지 베타 교차로 평균지체");
        Near(WestThrough(continuousThrough).Green, 60.7, 1e-9, "다른 이동의 황색이 늘어도 서향 연속 직진의 녹색은 유지");
        Near(WestThrough(continuousThrough).Delay, 9.523533302636862, 1e-9, "황색을 늘린 3지 베타 서향 직진 지체");
        Near(continuousThrough.Approaches.Single(a => a.Direction == east.Direction).Groups.Single(g => g.Turns == SignalTurn.Through).Green,
            37.7, 1e-9, "동향 직진이 끝나는 현시에는 황색을 녹색에 포함하지 않음");

        static SignalLaneGroup WestThrough(SignalResult result) => result.Approaches
            .Single(a => a.Direction == SignalDirection.Westbound).Groups.Single(g => g.Turns == SignalTurn.Through);

        var splitThroughPlan = new SignalInput
        {
            Approaches = [new() { Direction = SignalDirection.Westbound, Lanes = [new(SignalTurn.Through)], Through = new(450) },
                new() { Direction = SignalDirection.Northbound, Lanes = [new(SignalTurn.Left)], Left = new(160) },
                new() { Direction = SignalDirection.Southbound, Lanes = [new(SignalTurn.Left)], Left = new(180) }],
            Stages = new[] { SignalDirection.Westbound, SignalDirection.Northbound, SignalDirection.Westbound, SignalDirection.Southbound }
                .Select(direction => new SignalStage { Green = 20, Yellow = 5,
                    Permissions = [new(direction, direction == SignalDirection.Westbound ? SignalTurn.Through : SignalTurn.Left)] }).ToArray(),
        };
        var splitThrough = WestThrough(SignalAnalysis.Calculate(splitThroughPlan));
        const double splitCapacity = 2200 * 39.4 / 100;
        Near(splitThrough.Green, 39.4, 1e-9, "분리 직진의 각 진입 구간에 출발손실과 진입연장을 반영");
        Near(splitThrough.Capacity, splitCapacity, 1e-9, "분리 직진 두 녹색의 용량");
        Near(splitThrough.UniformDelay, .5 * 50 * Math.Pow(1 - 19.7 / 50, 2) / (1 - 450d / 2200),
            1e-9, "두 녹색·적색 구간의 대기행렬 면적");
        var joinAtCycleBoundary = splitThroughPlan with
        {
            Stages = [splitThroughPlan.Stages[0] with { Green = 10 }, .. splitThroughPlan.Stages.Skip(1),
                splitThroughPlan.Stages[0] with { Green = 5 }],
        };
        var boundaryThrough = WestThrough(SignalAnalysis.Calculate(joinAtCycleBoundary));
        Near(boundaryThrough.Capacity, splitCapacity, 1e-9, "주기 경계에서 연결된 직진 녹색에 손실을 한 번 적용");
        Near(WestThrough(SignalAnalysis.Calculate(joinAtCycleBoundary with { Stages = [joinAtCycleBoundary.Stages[^1], ..joinAtCycleBoundary.Stages.SkipLast(1)] })).UniformDelay,
            boundaryThrough.UniformDelay, 1e-9, "현시 시작점 이동에도 분리 직진 균일지체 유지");
        var splitDirectory = Directory.CreateTempSubdirectory("khcm26-split-through-");
        try
        {
            var native = Path.Combine(splitDirectory.FullName, "split-through.khcm26");
            SignalFiles.Write(native, splitThroughPlan);
            Near(WestThrough(SignalAnalysis.Calculate(SignalFiles.Read(native))).UniformDelay, splitThrough.UniformDelay, 1e-9,
                "분리 직진 저장·재열기");
            try
            {
                SignalAnalysis.Calculate(splitThroughPlan with { StartupLoss = 0, Extension = 10,
                    Stages = [.. splitThroughPlan.Stages.Take(3), splitThroughPlan.Stages[3] with { Green = .1, Yellow = 0 },
                        splitThroughPlan.Stages[0] with { Green = 5, Yellow = 0 }] });
                throw new Exception("분리 직진의 유효 적색 겹침 허용");
            }
            catch (InvalidDataException error) when (error.Message.Contains("유효 적색")) { }
            var fixtureDirectory = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal");
            foreach (var (name, originalName, turn, betaWithoutYellow, betaWithYellow, los) in new[]
            {
                ("split-left-3", "split-left-3", SignalTurn.Left, 40.826903921951242, 40.826903921951242, "C"),
                ("split-three-18-shared", "split-three-18-shared", SignalTurn.Left | SignalTurn.Through, 33.950215325191444, 33.950215325191444, "C"),
                ("split-arrow-5", "split-arrow-5", SignalTurn.Right, 114.60181815547845, 114.67117061524451, "F"),
                ("single-left", "single-left-original", SignalTurn.Left, 28.556171174611794, 28.556171174611794, "B"),
                ("single-shared", "single-shared-original", SignalTurn.Left | SignalTurn.Through, 29.231281581560623, 29.231281581560623, "B"),
                ("single-arrow", "single-arrow-original", SignalTurn.Right, 85.17598359198162, 87.060768707958374, "E"),
            })
            {
                SignalLaneGroup WestGroup(SignalResult result) => result.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound)
                    .Groups.Single(group => group.Turns == turn);
                var original = SignalFiles.Read(Path.Combine(fixtureDirectory, originalName + ".khcs"));
                var expected = SignalAnalysis.Calculate(original);
                var expectedGroup = WestGroup(expected);
                foreach (var (yellow, betaDelay) in new[] { (0, betaWithoutYellow), (2, betaWithYellow) })
                {
                    var label = $"{name}-y{yellow}";
                    var input = SignalFiles.Read(Path.Combine(fixtureDirectory, label + ".khcs"));
                    var project = Path.Combine(splitDirectory.FullName, label + ".khcm26");
                    var exchange = Path.ChangeExtension(project, "khcs");
                    SignalFiles.Write(project, input);
                    SignalFiles.WriteOfficial(exchange, input);
                    foreach (var restored in new[] { input, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                    {
                        Check(restored.Stages.Count == original.Stages.Count + 1, label + " 입력 현시 행 보존");
                        var result = SignalAnalysis.Calculate(restored);
                        var group = WestGroup(result);
                        Near(result.Cycle, expected.Cycle, 1e-9, label + " 전체 주기 유지");
                        Near(group.Green, expectedGroup.Green, 1e-9, label + " 구간별 유효녹색 유지");
                        Near(group.Capacity, expectedGroup.Capacity, 1e-9, label + " 차로군 용량 유지");
                        Near(group.UniformDelay, expectedGroup.UniformDelay, 1e-9, label + " 균일지체 유지");
                        Near(result.Delay, expected.Delay!.Value, 1e-9, label + " 교차로 지체 유지");
                        Check(result.Los == expected.Los, label + " 편람 서비스수준 유지");
                        var comparison = SignalAnalysis.CalculateKhcsBetaComparison(restored);
                        Near(comparison.Delay, betaDelay, 1e-9, label + " KHCS 베타 원시 지체");
                        Check(comparison.Los == los, label + " KHCS 베타 서비스수준");
                    }
                }
            }
            Console.WriteLine("제8장 단일·분리 보호녹색의 연속 현시 행 · 구간 계산, 저장·재열기 및 베타 12건 대조");

            var splitLeftSource = File.ReadLines(Path.Combine(fixtureDirectory, "split-left-beta.csv")).Skip(1).First().Split(',')[0];
            var dedicatedRightSplit = splitThroughPlan with
            {
                Approaches = [splitThroughPlan.Approaches[0] with
                {
                    DedicatedRightSignal = true, Through = new(), Right = new(180), Lanes = [new(SignalTurn.Right)],
                }, .. splitThroughPlan.Approaches.Skip(1)],
                Stages = splitThroughPlan.Stages.Select(stage => stage.For(SignalDirection.Westbound) == SignalTurn.Through
                    ? stage with { Permissions = [new(SignalDirection.Westbound, SignalTurn.Right)] } : stage).ToArray(),
            };
            foreach (var (source, turns) in new[]
            {
                (splitThroughPlan, SignalTurn.Through),
                (SignalFiles.Read(Path.Combine(fixtureDirectory, splitLeftSource + ".khcs")), SignalTurn.Left),
                (dedicatedRightSplit, SignalTurn.Right),
            })
            {
                var splitOptimizationInput = source with { Stages = source.Stages.Select(stage => stage with { MinimumGreen = 5 }).ToArray() };
                Check(SignalAnalysis.HasSplitProtectedGreen(splitOptimizationInput), "분리 보호녹색 최적화 입력");
                var fixedTiming = SignalAnalysis.Optimize(splitOptimizationInput);
                Check(!fixedTiming.Input.Stages.Select(stage => stage.Green).SequenceEqual(splitOptimizationInput.Stages.Select(stage => stage.Green)),
                    "분리 보호녹색 고정 주기에서 적용 가능한 배분을 찾음");
                VerifySplitCandidate(fixedTiming, splitOptimizationInput.Cycle);
                var cycleStart = (decimal)splitOptimizationInput.Cycle - 10;
                var range = SignalAnalysis.OptimizeRange(splitOptimizationInput, cycleStart, (decimal)splitOptimizationInput.Cycle, 5);
                Check(range.All(trial => trial.Timing.RequestedCycleFound), "분리 보호녹색을 유지한 주기 탐색");
                foreach (var trial in range) VerifySplitCandidate(trial.Timing, (double)trial.Cycle);
                SignalFiles.Write(native, range[0].Timing.Input);
                Near(SignalAnalysis.Calculate(SignalFiles.Read(native)).Delay, range[0].Timing.Candidate.Delay!.Value, 1e-9,
                    "분리 보호녹색 최적화 후보를 저장·재열기 후 재현");

                void VerifySplitCandidate(SignalTimingResult timing, double cycle)
                {
                    var stageGreens = timing.Input.Stages.Where(stage => stage.For(SignalDirection.Westbound).HasFlag(turns)).ToArray();
                    Check(stageGreens.Length == 2 && SignalAnalysis.HasSplitProtectedGreen(timing.Input) &&
                        timing.Input.Stages.Zip(splitOptimizationInput.Stages).All(pair => pair.First.Permissions.SequenceEqual(pair.Second.Permissions)),
                        "최적화에서 양쪽 보호녹색과 허용 이동을 유지");
                    var repeated = SignalAnalysis.Calculate(timing.Input);
                    Near(repeated.Delay, timing.Candidate.Delay!.Value, 1e-9, "분리 보호녹색 후보의 일반 분석 지체");
                    Near(repeated.Cycle, cycle, 1e-9, "분리 보호녹색 최적화 후보 주기");
                    var group = repeated.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound)
                        .Groups.Single(group => group.Turns == turns);
                    var green = stageGreens.Sum(stage => stage.Green - splitOptimizationInput.StartupLoss + splitOptimizationInput.Extension);
                    Near(group.Green, green, 1e-9, "출발손실과 진입연장을 두 보호녹색에 각각 적용");
                    Near(group.Capacity, group.SaturationFlow * green / cycle, 1e-9, "분리 보호녹색의 유효녹색 비율과 용량");
                }
            }
            var shortRedSearch = splitThroughPlan with
            {
                StartupLoss = 0, Extension = 10,
                Stages = splitThroughPlan.Stages.Select(stage => stage with { Yellow = 0, MinimumGreen = 5 }).ToArray(),
            };
            var redBoundary = SignalAnalysis.OptimizeRange(shortRedSearch, 30, 32, 2);
            Check(redBoundary[0].Timing is { RequestedCycleFound: false, UnavailableReason: not null } && redBoundary[1].Timing.RequestedCycleFound,
                "두 유효 적색을 확보할 수 있는 검토 주기만 유지");
            Near(SignalAnalysis.Calculate(redBoundary[1].Timing.Input).Delay, redBoundary[1].Timing.Candidate.Delay!.Value,
                1e-9, "유효 적색 경계를 고려한 재배분 후보의 재계산");
            Console.WriteLine("제8장 분리 보호녹색 편람 최적화 · 고정·범위 주기와 유효 적색 경계 검증");
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "split-through-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + "-beta-saved.khcs"));
                var exported = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(exported, betaSaved);
                var reopened = SignalFiles.Read(exported);
                var expectedWindows = new[] { Metric(2), Metric(3) };
                foreach (var splitPlan in new[] { betaSaved, reopened })
                {
                    Check(SignalAnalysis.HasSplitProtectedGreen(splitPlan) &&
                        splitPlan.Stages.Where(stage => stage.For(SignalDirection.Westbound).HasFlag(SignalTurn.Through))
                            .Select(stage => stage.Green).SequenceEqual(expectedWindows), $"{sample} 직진 녹색 두 구간의 보존");
                    var value = SignalAnalysis.Calculate(splitPlan);
                    var movement = WestThrough(value);
                    Near(value.Cycle, Metric(1), 1e-9, $"{sample} 주기");
                    Near(movement.Demand, Metric(4), 1e-9, $"{sample} 베타와 서향 직진 보정수요 일치");
                    Near(Metric(5), movement.SaturationFlow * (expectedWindows.Sum() - splitPlan.StartupLoss + splitPlan.Extension) / value.Cycle,
                        1e-9, $"{sample} 베타 용량은 두 녹색 합에 손실·연장을 한 번 반영한 값과 일치");
                    Near(movement.Green, Metric(9), 1e-9, $"{sample} 구간별 손실·연장을 적용한 유효녹색");
                    Near(movement.Capacity, Metric(10), 1e-9, $"{sample} 구간별 계산 용량");
                    Near(movement.UniformDelay, Metric(11), 1e-9, $"{sample} 반복 대기 균일지체");
                    Near(movement.Delay, Metric(12), 1e-9, $"{sample} 서향 직진 접근지체");
                    Near(value.Delay, Metric(13), 1e-9, $"{sample} 교차로 지체");
                    Check(value.Los == fields[8] && value.Los == fields[14], $"{sample} 서비스수준");
                }
            }
            const SignalTurn sharedTurns = SignalTurn.Left | SignalTurn.Through;
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "split-shared-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var exported = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(exported, betaSaved);
                var reopened = SignalFiles.Read(exported);
                var expectedWindows = new[] { Metric(2), Metric(3) };
                foreach (var sharedPlan in new[] { betaSaved, reopened })
                {
                    var stages = sharedPlan.Stages.Where(stage => stage.For(SignalDirection.Westbound) != SignalTurn.None).ToArray();
                    Check(stages.Length == 2 && stages.All(stage => stage.For(SignalDirection.Westbound) == sharedTurns) &&
                        stages.Select(stage => stage.Green).SequenceEqual(expectedWindows), $"{sample} 좌·직 동시 현시의 보존");
                    var value = SignalAnalysis.Calculate(sharedPlan);
                    var laneGroup = value.Approaches.Single(a => a.Direction == SignalDirection.Westbound).Groups.Single();
                    Check(laneGroup.Turns == sharedTurns && laneGroup.Lanes.Length == 2, $"{sample} 공용차로군의 노면표시와 차로 수");
                    Near(value.Cycle, Metric(1), 1e-9, $"{sample} 신호 주기");
                    Near(laneGroup.Demand, Metric(4), 1e-9, $"{sample} 공용차로군 수요 보존");
                    Near(Metric(5) + Metric(6), laneGroup.SaturationFlow *
                        (expectedWindows.Sum() - sharedPlan.StartupLoss + sharedPlan.Extension) / value.Cycle,
                        1e-9, $"{sample} 베타 이동류 용량 합계와 손실·연장 1회 적용이 일치");
                    Near(laneGroup.Green, Metric(10), 1e-9, $"{sample} 구간별 유효녹색");
                    Near(laneGroup.Capacity, Metric(11), 1e-9, $"{sample} 구간별 계산 용량");
                    Near(laneGroup.UniformDelay, Metric(12), 1e-9, $"{sample} 반복 대기 균일지체");
                    Near(laneGroup.Delay, Metric(13), 1e-9, $"{sample} 공용차로군 접근지체");
                    Near(value.Delay, Metric(14), 1e-9, $"{sample} 교차로 평균접근지체");
                    Check(value.Los == fields[15], $"{sample} 자체판 서비스수준");
                }
                var mismatched = reopened with
                {
                    Stages = reopened.Stages.Select((stage, index) => index == 0
                        ? stage with { Permissions = [new(SignalDirection.Westbound, SignalTurn.Through)] } : stage).ToArray(),
                };
                var mismatchedResult = SignalAnalysis.Calculate(mismatched);
                var mismatchedWest = mismatchedResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
                var exchangeWest = SignalAnalysis.CalculateKhcsBetaComparison(mismatched)
                    .Approaches.Single(a => a.Direction == SignalDirection.Westbound);
                Near(mismatchedWest.Delay, exchangeWest.Delay!.Value, 1e-9, $"{sample} 이동별 녹색이 다른 좌·직 공용차로 접근지체");
            }
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "split-allocated-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var ownFile = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(ownFile, betaSaved);
                foreach (var mixedPlan in new[] { betaSaved, SignalFiles.Read(ownFile) })
                {
                    var result = SignalAnalysis.Calculate(mixedPlan);
                    var westResult = result.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
                    var westInput = mixedPlan.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
                    var allocation = westResult.LaneAllocation!;
                    Check(westInput.Lanes.Select(lane => lane.Turns).SequenceEqual([SignalTurn.Left, sharedTurns, SignalTurn.Through]),
                        $"{sample} 좌회전·공용·직진 차로 표기 보존");
                    Check(westResult.Groups.All(group => Math.Abs(group.Green - Metric(9)) < 1e-9), $"{sample} 공통 유효녹색");
                    Near(result.Cycle, Metric(1), 1e-9, $"{sample} 주기");
                    Near(westResult.Demand, Metric(2), 1e-9, $"{sample} 수요 보존");
                    Near(allocation.Sum(lane => lane.Left), westInput.Left.Equivalent(westInput.Phf), 1e-9, $"{sample} 좌회전 차로별 수요");
                    Near(allocation.Sum(lane => lane.Through), westInput.Through.Equivalent(westInput.Phf), 1e-9, $"{sample} 직진 차로별 수요");
                    var left = westResult.Directions!.Single(direction => direction.Turn == SignalTurn.Left);
                    var straight = westResult.Directions!.Single(direction => direction.Turn == SignalTurn.Through);
                    Near(left.Capacity, Metric(10), 1e-9, $"{sample} 자체판 좌회전 용량");
                    Near(straight.Capacity, Metric(11), 1e-9, $"{sample} 자체판 직진 용량");
                    Near(left.Delay, Metric(12), 1e-9, $"{sample} 자체판 좌회전 지체");
                    Near(straight.Delay, Metric(13), 1e-9, $"{sample} 자체판 직진 지체");
                    Near(Metric(3) + Metric(4), westResult.Capacity * (Metric(9) + mixedPlan.StartupLoss - mixedPlan.Extension) / Metric(9),
                        1e-9, $"{sample} 베타의 단일 손실·연장 적용 용량");
                    Near(result.Delay, Metric(14), 1e-9, $"{sample} 자체판 교차로 지체");
                    Check(result.Los == fields[15], $"{sample} 자체판 서비스수준");
                    var sharedLane = allocation.Single(lane => lane.Lane == 2);
                    if (sample == "split-three-18-allocated")
                    {
                        Check(sharedLane.Turns == SignalTurn.Through && sharedLane.Left == 0 && sharedLane.Through > 0,
                            "표 8-20 사실상 직진 전용으로 배정");
                    }
                    else
                    {
                        Check(sharedLane.Turns == sharedTurns && sharedLane.Left > 0 && sharedLane.Through > 0, "표 8-19 공용차로의 두 방향 배정");
                        Near(sharedLane.Left * 1.08 + sharedLane.Through, allocation[0].Left * 1.08, 1e-9, "표 8-19 좌회전 전용과 공용차로 평형");
                        Near(sharedLane.Left * 1.08 + sharedLane.Through, allocation[2].Through, 1e-9, "표 8-19 직진 전용과 공용차로 평형");
                    }
                }
            }
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "split-dedicated-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var ownFile = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(ownFile, betaSaved);
                foreach (var mixedPlan in new[] { betaSaved, SignalFiles.Read(ownFile) })
                {
                    const SignalDirection westbound = SignalDirection.Westbound;
                    var rightStage = mixedPlan.Stages.Single(stage => stage.For(westbound).HasFlag(SignalTurn.Right));
                    Check(rightStage.For(westbound) == (sample == "split-dedicated-concurrent"
                        ? sharedTurns | SignalTurn.Right : SignalTurn.Right), $"{sample} 우회전 허용 현시");
                    var result = SignalAnalysis.Calculate(mixedPlan);
                    var westResult = result.Approaches.Single(a => a.Direction == westbound);
                    var rightGroup = westResult.Groups.Single(group => group.Turns == SignalTurn.Right);
                    var sharedGroup = westResult.Groups.Single(group => group.Turns == sharedTurns);
                    Check(rightGroup.RightTurn?.Dedicated == true && rightGroup.Lanes.SequenceEqual([4]) &&
                        sharedGroup.Lanes.SequenceEqual([1, 2, 3]), $"{sample} 우회전 전용차로의 독립 차로군");
                    Near(result.Cycle, Metric(1), 1e-9, $"{sample} 신호 주기");
                    Near(rightGroup.Green, Metric(2), 1e-9, $"{sample} 우회전 전용 유효녹색");
                    Near(sharedGroup.Green, 61.4, 1e-9, $"{sample} 좌·직 유효녹색 합계");
                    Near(rightGroup.Demand, (75 + 5 * 1.8) / .95, 1e-9, $"{sample} 우회전 수요 보존");
                    Near(westResult.Demand, 960, 1e-9, $"{sample} 접근로 수요 보존");
                    Near(rightGroup.Capacity, Metric(3), 1e-9, $"{sample} 베타 우회전 용량");
                    Near(rightGroup.UniformDelay, Metric(7), 1e-9, $"{sample} 우회전 적색 대기 균일지체");
                    Near(rightGroup.Delay, Metric(8), 1e-9, $"{sample} 자체판 우회전 지체");
                    Near(result.Delay, Metric(9), 1e-9, $"{sample} 자체판 교차로 지체");
                    Check(result.Los == fields[6] && result.Los == fields[10], $"{sample} 서비스수준");
                }
            }
            foreach (var (sample, rightTurns) in new[]
            {
                ("split-rtor-exclusive", SignalTurn.Right),
                ("split-rtor-shared", SignalTurn.Through | SignalTurn.Right),
            })
            {
                const SignalDirection rtorDirection = SignalDirection.Eastbound;
                var loaded = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var nativePath = Path.Combine(splitDirectory.FullName, sample + ".khcm26");
                var officialPath = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.Write(nativePath, loaded);
                SignalFiles.WriteOfficial(officialPath, SignalFiles.Read(nativePath));
                foreach (var rtorPlan in new[] { loaded, SignalFiles.Read(nativePath), SignalFiles.Read(officialPath) })
                {
                    Check(SignalAnalysis.HasRightOnRedWithSeparateThroughGreens(rtorPlan) &&
                        rtorPlan.Stages.Select(stage => stage.For(rtorDirection)).SequenceEqual(
                            [SignalTurn.Through, SignalTurn.None, SignalTurn.Through, SignalTurn.None]), $"{sample} 직진 허용 현시 보존");
                    Near(rtorPlan.Cycle, 122.5, 1e-9, $"{sample} 주기");
                    Near(rtorPlan.Stages[0].Green, 40, 1e-9, $"{sample} 첫 직진 녹색");
                    Near(rtorPlan.Stages[2].Green, 18, 1e-9, $"{sample} 두 번째 직진 녹색");
                    var approach = rtorPlan.Approaches.Single(item => item.Direction == rtorDirection);
                    Check(approach.RightTiming == new SignalRightTiming(43, 19) && approach.Lanes[^1].Turns == rightTurns &&
                        approach.Right == new SignalVolume(92, 6), $"{sample} 보행녹색·우회전 차로 및 교통량 보존");
                    try
                    {
                        SignalAnalysis.Calculate(rtorPlan);
                        throw new Exception($"{sample} 편람 적용 범위를 벗어난 적색 우회전 계산을 허용함");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("표 8-40")) { }
                }
                var overlap = loaded with
                {
                    Approaches = loaded.Approaches.Select(item => item.Direction == rtorDirection
                        ? item with { RightTiming = new(48, 19) } : item).ToArray(),
                };
                try
                {
                    SignalFiles.WriteOfficial(officialPath, overlap);
                    throw new Exception($"{sample} 두 번째 직진 녹색과 겹치는 보행신호 내보내기 허용");
                }
                catch (InvalidDataException error) when (error.Message.Contains("겹칩니다")) { }
            }
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "continuous-rtor-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var officialPath = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(officialPath, betaSaved);
                var reloaded = SignalFiles.Read(officialPath);
                const SignalDirection continuousDirection = SignalDirection.Eastbound;
                var collapsed = reloaded with
                {
                    Stages = [reloaded.Stages[1] with { Green = Metric(2) + Metric(3) + Metric(4) }, ..reloaded.Stages.Skip(2)],
                };
                var rotated = reloaded with
                {
                    Stages = [..reloaded.Stages.Skip(1), reloaded.Stages[0]],
                    Approaches = reloaded.Approaches.Select(approach => approach.Direction == continuousDirection
                        ? approach with { RightTiming = approach.RightTiming! with
                            { PedestrianGreenStart = approach.RightTiming!.PedestrianGreenStart - Metric(2) - Metric(3) } }
                        : approach).ToArray(),
                };
                SignalFiles.WriteOfficial(officialPath, rotated);
                Check(reloaded.Stages[0].Green == Metric(2) && reloaded.Stages[0].Yellow == Metric(3) &&
                    reloaded.Stages[1].Green == Metric(4) && SignalAnalysis.ThroughGreenContinues(reloaded.Stages, continuousDirection, 0),
                    $"{sample} 연속 직진 현시 보존");
                foreach (var continuousPlan in new[] { betaSaved, reloaded, collapsed, SignalFiles.Read(officialPath) })
                {
                    Check(!SignalAnalysis.HasRightOnRedWithSeparateThroughGreens(continuousPlan), $"{sample} 직진 녹색의 연속성");
                    var value = SignalAnalysis.Calculate(continuousPlan);
                    var approach = value.Approaches.Single(item => item.Direction == continuousDirection);
                    var right = approach.Groups.Single(group => group.RightTurn is not null).RightTurn!;
                    var greenMovement = right.Movements[^1];
                    Near(value.Cycle, Metric(1), 1e-9, $"{sample} 신호 주기");
                    Near(greenMovement.EffectiveGreen, Metric(5), 1e-9, $"{sample} 연속 유효녹색");
                    Near(greenMovement.Capacity, Metric(6), 1e-9, $"{sample} 베타 녹색 우회전 용량");
                    Near(right.Movements.Where(move => move.Turn == SignalTurn.Right).SkipLast(1).Sum(move => move.Capacity),
                        Metric(11), 1e-9, $"{sample} 선행·후행 적색 우회전 용량");
                    Near(value.Delay, Metric(12), 1e-9, $"{sample} 주기 원점·현시 행을 바꿔도 같은 지체");
                    Check(value.Los == fields[9] && value.Los == fields[13], $"{sample} 서비스수준");
                }
            }
            var sharedRedPlan = SignalFiles.Read(Path.Combine(fixtureDirectory, "continuous-rtor-shared.khcs"));
            var sharedRedDirection = SignalDirection.Eastbound;
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "shared-rtor-red-capacity-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var volume = new SignalVolume(Metric(0), Metric(1));
                var sharedRedCase = sharedRedPlan with
                {
                    Approaches = sharedRedPlan.Approaches.Select(approach => approach.Direction == sharedRedDirection
                        ? approach with { Right = volume } : approach).ToArray(),
                };
                var value = SignalAnalysis.Calculate(sharedRedCase);
                var right = value.Approaches.Single(approach => approach.Direction == sharedRedDirection)
                    .Groups.Single(group => group.RightTurn is not null).RightTurn!;
                Check(right.Condition == 2, "직·우 공용차로 표 8-51 조건");
                var red = right.Movements.Where(move => move.Turn == SignalTurn.Right).Take(2).ToArray();
                Near(value.Cycle, Metric(2), 1e-9, "베타와 같은 신호 주기");
                var redBeforeBlocking = volume.Equivalent(1) * 3600 / (value.Cycle * 631);
                Near(Metric(4), redBeforeBlocking, 1e-9, "베타의 적색 배정 교통량과 표 8-51 일치");
                Near(Metric(3), 1100 * red.Sum(move => move.EffectiveGreen) / value.Cycle, 1e-9,
                    "베타 표시 용량과 우회전 전용차로식 일치");
                Near(red.Sum(move => move.Capacity), redBeforeBlocking, 1e-9, "표 8-51 적색 우회전 용량");
                foreach (var movement in red)
                    Near(movement.Capacity, movement.Demand, 1e-9, "표 8-51 선행·후행 적색 각각의 용량과 배정량");
            }
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "split-left-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var officialPath = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(officialPath, betaSaved);
                const SignalDirection splitLeftDirection = SignalDirection.Westbound;
                foreach (var splitLeftPlan in new[] { betaSaved, SignalFiles.Read(officialPath) })
                {
                    var leftStages = splitLeftPlan.Stages.Where(stage => stage.For(splitLeftDirection) == SignalTurn.Left).ToArray();
                    Check(SignalAnalysis.HasSplitProtectedGreen(splitLeftPlan) && leftStages.Select(stage => stage.Green).SequenceEqual([18d, 17d]),
                        $"{sample} 좌회전 전용 현시 두 구간 보존");
                    var value = SignalAnalysis.Calculate(splitLeftPlan);
                    var left = value.Approaches.Single(item => item.Direction == splitLeftDirection).Groups.Single(group => group.Turns == SignalTurn.Left);
                    Near(value.Cycle, Metric(1), 1e-9, $"{sample} 주기");
                    Near(left.Demand, Metric(2), 1e-9, $"{sample} 좌회전 수요");
                    Near(left.Green, 34.4, 1e-9, $"{sample} 두 구간에 손실·연장 적용");
                    const double saturation = 2200 / 1.08;
                    Near(left.Capacity, saturation * 34.4 / value.Cycle, 1e-9, $"{sample} 유효녹색 비율과 좌회전 용량");
                    Near(Metric(3), saturation * 34.7 / value.Cycle, 1e-9, $"{sample} 베타의 손실·연장 1회 적용 용량");
                    var firstRed = value.Cycle - 34.4 - 47.3;
                    Near(left.UniformDelay, (firstRed * firstRed + 47.3 * 47.3) / (2 * value.Cycle * (1 - left.Demand / saturation)),
                        1e-9, $"{sample} 두 적색 대기행렬 면적");
                    Near(left.UniformDelay, Metric(7), 1e-9, $"{sample} 좌회전 균일지체");
                    Near(left.Delay, Metric(8), 1e-9, $"{sample} 좌회전 접근지체");
                    Near(value.Delay, Metric(9), 1e-9, $"{sample} 교차로 지체");
                    Check(value.Los == fields[6] && value.Los == fields[10], $"{sample} 서비스수준");
                }
                var tooShort = betaSaved with { Stages = [..betaSaved.Stages.SkipLast(1), betaSaved.Stages[^1] with { Green = .2 }] };
                try
                {
                    SignalAnalysis.Calculate(tooShort);
                    throw new Exception($"{sample} 유효녹색 0초 이하의 좌회전 계산 허용");
                }
                catch (InvalidDataException error) when (error.Message.Contains("유효 녹색과 유효 적색")) { }
            }
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "split-arrow-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                double Metric(int column) => double.Parse(fields[column], System.Globalization.CultureInfo.InvariantCulture);
                var betaSaved = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var officialPath = Path.Combine(splitDirectory.FullName, sample + ".khcs");
                SignalFiles.WriteOfficial(officialPath, betaSaved);
                var reopened = SignalFiles.Read(officialPath);
                const SignalDirection arrowDirection = SignalDirection.Westbound;
                var rotated = reopened with
                {
                    Stages = [..reopened.Stages.Skip(5), ..reopened.Stages.Take(5)],
                };
                foreach (var arrowPlan in new[] { betaSaved, reopened, rotated })
                {
                    var inputs = arrowPlan.Approaches.Single(item => item.Direction == arrowDirection);
                    Check(inputs.DedicatedRightSignal && inputs.RightTiming is null && inputs.Lanes[^1].Queue == Metric(1) &&
                        arrowPlan.Stages.Where(stage => stage.For(arrowDirection) == SignalTurn.Right)
                            .Select(stage => stage.Green).Order().SequenceEqual([14d, 17d]), $"{sample} 우회전 전용 현시·초기대기 보존");
                    var value = SignalAnalysis.Calculate(arrowPlan);
                    var right = value.Approaches.Single(item => item.Direction == arrowDirection).Groups.Single(group => group.Turns == SignalTurn.Right);
                    Check(right.RightTurn?.Dedicated == true && right.Lanes.SequenceEqual([4]), $"{sample} 독립 우회전 차로군");
                    Near(value.Cycle, Metric(2), 1e-9, $"{sample} 주기");
                    Near(right.Green, 30.4, 1e-9, $"{sample} 두 구간에 손실·연장을 각각 적용");
                    const double saturation = 2200 / 1.2;
                    Near(right.Capacity, saturation * 30.4 / value.Cycle, 1e-9, $"{sample} 우회전 용량");
                    Near(Metric(3), saturation * 30.7 / value.Cycle, 1e-9, $"{sample} 베타의 손실·연장 1회 적용 용량");
                    Near(right.UniformDelay, (Math.Pow(62.3, 2) + Math.Pow(105.8, 2)) / (2 * value.Cycle * (1 - right.Demand / saturation)),
                        1e-9, $"{sample} 각 적색 대기행렬 면적");
                    Near(right.UniformDelay, Metric(7), 1e-9, $"{sample} 균일지체");
                    Near(right.Delay, Metric(8), 1e-9, $"{sample} 우회전 접근지체");
                    Near(right.QueueDelay, Metric(9), 1e-9, $"{sample} 초기대기 지체");
                    Near(value.Delay, Metric(10), 1e-9, $"{sample} 교차로 지체");
                    Check(value.Los == fields[6] && value.Los == fields[11], $"{sample} 서비스수준");
                }
            }
            foreach (var (sample, firstTurn, secondTurn) in new[]
            {
                ("shared-lead-left", SignalTurn.Left, sharedTurns),
                ("shared-lead-through", SignalTurn.Through, sharedTurns),
                ("shared-disjoint-left", SignalTurn.Left, SignalTurn.Through),
                ("shared-disjoint-through", SignalTurn.Through, SignalTurn.Left),
            })
            {
                var loaded = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var nativePath = Path.Combine(splitDirectory.FullName, sample + ".khcm26");
                var exchangePath = Path.Combine(splitDirectory.FullName, sample + "-exchange.khcs");
                SignalFiles.Write(nativePath, loaded);
                SignalFiles.WriteOfficial(exchangePath, SignalFiles.Read(nativePath));
                foreach (var offsetPlan in new[] { loaded, SignalFiles.Read(nativePath), SignalFiles.Read(exchangePath) })
                {
                    const SignalDirection westbound = SignalDirection.Westbound;
                    Check(SignalAnalysis.HasUnequalLeftThroughGreen(offsetPlan) &&
                        offsetPlan.Stages.Select(stage => stage.For(westbound)).SequenceEqual([firstTurn, secondTurn, SignalTurn.None, SignalTurn.None]),
                        $"{sample} 현시별 허용 이동 보존");
                    Near(offsetPlan.Stages[0].Green, 40, 1e-9, $"{sample} 첫 녹색");
                    Near(offsetPlan.Stages[1].Green, 18, 1e-9, $"{sample} 두 번째 녹색");
                    Near(offsetPlan.Cycle, 122.5, 1e-9, $"{sample} 신호 주기");
                    var westboundApproach = offsetPlan.Approaches.Single(a => a.Direction == westbound);
                    Check(westboundApproach.Lanes.Select(lane => lane.Turns).SequenceEqual([sharedTurns, sharedTurns]) &&
                        westboundApproach.Left == new SignalVolume(157, 20) && westboundApproach.Through == new SignalVolume(390, 40),
                        $"{sample} 공용차로·교통량 보존");
                    var actual = SignalAnalysis.Calculate(offsetPlan).Approaches.Single(a => a.Direction == westbound);
                    var comparison = SignalAnalysis.CalculateKhcsBetaComparison(offsetPlan).Approaches.Single(a => a.Direction == westbound);
                    Check(SignalAnalysis.UsesUnequalSharedLaneGreens(offsetPlan) &&
                        actual.LaneAllocation!.SequenceEqual(comparison.LaneAllocation!), $"{sample} 좌·직 이동별 차로 배분");
                    Near(actual.Delay, comparison.Delay!.Value, 1e-9, $"{sample} 좌·직 이동별 녹색 접근지체");
                }
            }
        }
        finally { splitDirectory.Delete(true); }
        Console.WriteLine($"제8장 분리 직진 · 용량 {splitThrough.Capacity:F2}pcph · 균일지체 {splitThrough.UniformDelay:F6}초/대");
    }
}
