using System.Globalization;
using Khcm.Edition2026;

internal static class SignalDedicatedRightParityChecks
{
    internal static void Verify(string fixtureDirectory)
    {
        var split = File.ReadLines(Path.Combine(fixtureDirectory, "split-arrow-delay-parity.csv")).Skip(1).ToArray();
        var single = File.ReadLines(Path.Combine(fixtureDirectory, "dedicated-right-delays.csv")).Skip(1).ToArray();
        var reference = SignalFiles.Read(Path.Combine(fixtureDirectory, "split-arrow-0.khcs"));
        var west = reference.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound);
        var maximumInputResidual = 0d;
        foreach (var line in split)
        {
            var fields = line.Split(',');
            double Metric(int column) => double.Parse(fields[column], CultureInfo.InvariantCulture);
            var demand = new SignalVolume(Metric(1), Metric(2)).Equivalent(west.Phf);
            var green = reference.Stages.Where(stage => stage.For(west.Direction) == SignalTurn.Right)
                .Sum(stage => stage.Green) - reference.StartupLoss + reference.Extension;
            var capacity = 2200 / 1.2 * green / reference.Cycle;
            Near(reference.Cycle, Metric(4), 1e-9, fields[0], "주기");
            Near(capacity, Metric(6), 1e-9, fields[0], "베타 용량");
            Near(ReproduceDelay(reference.Cycle, green, capacity, Metric(5), Metric(3)), Metric(7), 1e-9,
                fields[0], "베타 출력 수요를 넣은 우회전 지체");
            maximumInputResidual = Math.Max(maximumInputResidual,
                Math.Abs(ReproduceDelay(reference.Cycle, green, capacity, demand, Metric(3)) - Metric(7)));
        }

        foreach (var line in single)
        {
            var fields = line.Split(',');
            double Metric(int column) => double.Parse(fields[column], CultureInfo.InvariantCulture);
            Near(ReproduceDelay(Metric(4), Metric(8), Metric(6), Metric(5), Metric(2)), Metric(7), 1e-9,
                fields[0], "단일 녹색 베타 출력 수요를 넣은 우회전 지체");
        }
        if (maximumInputResidual > .001)
            throw new InvalidOperationException($"원래 입력으로 재구성한 우회전 지체 오차가 0.001초/대를 초과했습니다. {maximumInputResidual:G17}");
        Console.WriteLine($"제8장 베타 우회전 전용 지체 · 단일 {single.Length}건 · 분리 {split.Length}건 · 원래 입력의 최대 차이 {maximumInputResidual:F9}초/대");
        VerifyIntersection(fixtureDirectory, reference, split);
    }

    private static void VerifyIntersection(string fixtureDirectory, SignalInput reference, string[] split)
    {
        var recorded = File.ReadLines(Path.Combine(fixtureDirectory, "split-arrow-movements-beta.csv")).Skip(1)
            .Select(line => line.Split(','))
            .ToLookup(row => row[0], row => new Movement(int.Parse(row[1], CultureInfo.InvariantCulture), row[2],
                Parse(row[3]), Parse(row[4]), Parse(row[5])));
        var maximumIntersectionError = 0d;
        var maximumMovementError = 0d;
        foreach (var line in split)
        {
            var fields = line.Split(',');
            var sample = fields[0];
            var input = reference with
            {
                Approaches = reference.Approaches.Select(approach => approach.Direction == SignalDirection.Westbound
                    ? approach with { Right = new(Parse(fields[1]), Parse(fields[2])),
                        Lanes = [..approach.Lanes.SkipLast(1), approach.Lanes[^1] with { Queue = Parse(fields[3]) }] }
                    : approach).ToArray(),
            };
            VerifyCase(sample, input, Parse(fields[8]), fields[9]);
        }
        foreach (var (sample, delay, los) in new[]
        {
            ("independent-3", 91.381588129913851, "E"),
            ("independent-4", 150.72063966270679, "F"),
        })
            VerifyCase(sample, SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs")), delay, los);
        Console.WriteLine($"제8장 베타 이동류 {recorded.Sum(rows => rows.Count())}건 · 지체 차이 최대 {maximumMovementError:F9}초/대 · 교차로 차이 최대 {maximumIntersectionError:F9}초/대");
        VerifyProtectedCases(fixtureDirectory, "protected", "우회전 없는 보호현시");
        VerifySeparatedProtectedDelay(fixtureDirectory);
        VerifyProtectedCases(fixtureDirectory, "exclusive-rtor", "우회전 전용차로의 적색 우회전");
        VerifyProtectedCases(fixtureDirectory, "multiple-exclusive-right", "3·4지의 연속 우회전 전용차로");
        VerifyProtectedCases(fixtureDirectory, "lane-width-boundaries", "일반·부가차로 폭 보정");
        VerifyProtectedCases(fixtureDirectory, "approach-grade-boundaries", "접근로 경사 보정");
        var saturationFolder = Directory.CreateTempSubdirectory("khcm26-saturation-");
        try
        {
            foreach (var sample in new[] { "lane-width-nonpositive-factor", "approach-grade-nonpositive-factor" })
            {
                var original = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var project = Path.Combine(saturationFolder.FullName, sample + ".khcm26");
                SignalFiles.Write(project, original);
                var restored = SignalFiles.Read(project);
                if (!restored.Approaches.Zip(original.Approaches).All(pair =>
                    pair.First.Grade == pair.Second.Grade && pair.First.Lanes.SequenceEqual(pair.Second.Lanes)))
                    throw new InvalidDataException("보정계수가 음수인 차로폭과 경사 원본 입력을 보존해야 합니다.");
                try
                {
                    SignalAnalysis.Calculate(restored);
                    throw new InvalidOperationException("보정계수가 양수가 아닌 차로폭과 경사 입력의 분석을 보류해야 합니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains("표 8-4", StringComparison.Ordinal)) { }
            }
        }
        finally { saturationFolder.Delete(true); }
        VerifyProtectedCases(fixtureDirectory, "green-only-right", "적색 우회전 금지");
        VerifyGreenOnlyRightExchange(fixtureDirectory);
        VerifyLaneDemand(fixtureDirectory, "green-only-mixed", SignalDirection.Eastbound);
        VerifyProtectedCases(fixtureDirectory, "green-only-unequal", "좌·직 녹색이 다른 공용차로의 적색 우회전 금지",
            "표 8-37", "연동 보정은 좌회전과 직진이 동시 또는 선행·후행");
        VerifyLaneDemand(fixtureDirectory, "green-only-unequal", SignalDirection.Eastbound);
        VerifyExclusiveRightQueue(fixtureDirectory);
        VerifyProtectedCases(fixtureDirectory, "split-rtor-order", "분리 직진 녹색의 적색 우회전", manualBlockingTable: "표 8-40");
        VerifyProtectedCases(fixtureDirectory, "shared-rtor", "직·우 공용차로의 적색 우회전");
        VerifyProtectedCases(fixtureDirectory, "shared-allocation", "직진 전용·직우 공용차로의 수요 배분");
        VerifyRightStorageExchange(fixtureDirectory);
        VerifyLaneDemand(fixtureDirectory, "mixed-bypass", SignalDirection.Eastbound);
        VerifyProtectedCases(fixtureDirectory, "mixed-lrt", "좌·직 및 직·우 공용차로 혼합");
        VerifyLaneDemand(fixtureDirectory, "mixed-lrt", SignalDirection.Eastbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-lt", "녹색이 다른 좌·직 공용차로", "표 8-37");
        VerifyProtectedCases(fixtureDirectory, "unequal-lrt", "녹색이 다른 좌·직과 직·우 공용차로 혼합", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-lt", SignalDirection.Westbound);
        VerifyLaneDemand(fixtureDirectory, "unequal-lrt", SignalDirection.Eastbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-multi", "이동별 녹색이 다른 복수 좌·직 공용차로", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-multi", SignalDirection.Westbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-fallback", "공용차로와 전용차로의 다양한 배치", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-fallback", SignalDirection.Westbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-zero", "좌회전 또는 직진 수요 0", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-zero", SignalDirection.Westbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-zero-boundary", "수요 0·유휴 접근로·소량 및 과포화 경계", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-zero-boundary", SignalDirection.Westbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-residual", "좌회전 수요 0에서 발생하는 수치 잔차", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-residual", SignalDirection.Westbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-right-multi", "복수 좌·직 공용차로와 우회전", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-right-multi", SignalDirection.Eastbound);
        VerifyProtectedCases(fixtureDirectory, "unequal-right-multi-bay", "복수 좌·직 공용차로와 우회전 대기공간", "표 8-37");
        VerifyLaneDemand(fixtureDirectory, "unequal-right-multi-bay", SignalDirection.Eastbound);
        VerifyProtectedCases(fixtureDirectory, "equal-multi", "좌·직 동시녹색의 복수 공용차로");
        VerifyLaneDemand(fixtureDirectory, "equal-multi", SignalDirection.Westbound);
        VerifyManualSharedEquilibrium(fixtureDirectory);
        VerifyProtectedCases(fixtureDirectory, "equal-right-multi", "좌·직 동시녹색의 복수 공용차로와 우회전");
        VerifyLaneDemand(fixtureDirectory, "equal-right-multi", SignalDirection.Eastbound);
        VerifyManualEquilibriumWithExclusiveRight(fixtureDirectory);
        VerifyManualMixedLaneEquilibrium(fixtureDirectory);

        void VerifyCase(string sample, SignalInput input, double betaDelay, string betaLos)
        {
            var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
            var movements = ReadMovements(input, result).ToArray();
            var expected = recorded[sample].ToDictionary(row => (row.ApproachId, row.Code));
            if (expected.Count != movements.Length)
                throw new InvalidOperationException($"{sample} 이동류 개수가 다릅니다.");
            foreach (var movement in movements)
            {
                var beta = expected[(movement.ApproachId, movement.Code)];
                Near(movement.Demand, beta.Demand, .001, sample, movement.Code + " 보정수요");
                Near(movement.Capacity, beta.Capacity, 1e-8, sample, movement.Code + " 용량");
                Near(movement.Delay, beta.Delay, .001, sample, movement.Code + " 지체");
                maximumMovementError = Math.Max(maximumMovementError, Math.Abs(movement.Delay - beta.Delay));
            }
            var delay = movements.Sum(row => row.Demand * row.Delay) / movements.Sum(row => row.Demand);
            Near(result.Delay ?? double.NaN, delay, 1e-9, sample, "엔진 교차로 평균접근지체");
            Near(delay, betaDelay, .001, sample, "원래 입력의 교차로 평균접근지체");
            if (SignalAnalysis.Los(delay) != betaLos)
                throw new InvalidOperationException($"{sample} 교차로 서비스수준이 다릅니다.");
            maximumIntersectionError = Math.Max(maximumIntersectionError, Math.Abs(delay - betaDelay));
        }
    }

    private static void VerifySeparatedProtectedDelay(string fixtureDirectory)
    {
        const string sample = "queue-shared-4-11";
        var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
        var manual = WestGroup(SignalAnalysis.Calculate(input));
        var beta = WestGroup(SignalAnalysis.CalculateKhcsBetaComparison(input));
        const double period = .25;
        const double queue = 11;
        const double firstGreen = 39.7, secondGreen = 21.7;
        const double firstRed = 61.8, secondRed = 36.3;
        const double combinedGreen = 61.7;
        Near(manual.Demand, beta.Demand, 1e-9, sample, "공용차로 수요");
        Near(manual.SaturationFlow, beta.SaturationFlow, 1e-9, sample, "공용차로 포화교통류율");
        Near(manual.Green, firstGreen + secondGreen, 1e-9, sample, "분리 구간의 유효녹색 합");
        Near(beta.Green, combinedGreen, 1e-9, sample, "합산 녹색의 유효녹색");

        var splitCapacity = manual.SaturationFlow * (firstGreen + secondGreen) / input.Cycle;
        var combinedCapacity = manual.SaturationFlow * combinedGreen / input.Cycle;
        Near(manual.Capacity, splitCapacity, 1e-9, sample, "분리 용량");
        Near(beta.Capacity, combinedCapacity, 1e-9, sample, "합산 용량");
        var splitUniform = UniformWithTwoGreens(manual.Demand);
        var combinedRatio = combinedGreen / input.Cycle;
        var combinedUniform = .5 * input.Cycle * Math.Pow(1 - combinedRatio, 2) /
            (1 - manual.Demand / manual.SaturationFlow);
        Near(manual.UniformDelay, splitUniform, 1e-9, sample, "두 적색의 대기 면적");
        Near(beta.UniformDelay, combinedUniform, 1e-9, sample, "한 적색의 대기 면적");
        CheckDelay(manual, splitCapacity, splitUniform, UniformWithTwoGreens(splitCapacity));
        CheckDelay(beta, combinedCapacity, combinedUniform, (input.Cycle - combinedGreen) / 2);

        double UniformWithTwoGreens(double demand)
        {
            var drain = manual.SaturationFlow - demand;
            // The queue entering either green can include residual traffic from the previous red.
            var firstQueue = demand * secondRed + Math.Max(0, demand * firstRed - drain * secondGreen);
            var secondQueue = demand * firstRed + Math.Max(0, demand * secondRed - drain * firstGreen);
            var firstClear = Math.Min(firstGreen, firstQueue / drain);
            var secondClear = Math.Min(secondGreen, secondQueue / drain);
            var area = firstClear * (firstQueue - .5 * drain * firstClear) +
                       secondClear * (secondQueue - .5 * drain * secondClear) +
                       firstRed * (Math.Max(0, firstQueue - drain * firstGreen) + .5 * demand * firstRed) +
                       secondRed * (Math.Max(0, secondQueue - drain * secondGreen) + .5 * demand * secondRed);
            return area / (demand * input.Cycle);
        }

        void CheckDelay(SignalLaneGroup group, double capacity, double uniform, double fullQueueUniform)
        {
            var fraction = queue / (capacity - manual.Demand) / period;
            var queueDelay = 1800 * queue / capacity * fraction;
            var x = manual.Demand / capacity;
            var variation = 1 - .91 * Math.Pow(x, 2.68);
            var incremental = 900 * period * (x - 1 + Math.Sqrt(
                Math.Pow(1 - x, 2) + 4 * variation * x * group.Lanes.Length / (capacity * period)));
            Near(group.IncrementalDelay, incremental, 1e-9, sample, "차로군 평균증분지체");
            Near(group.QueueDelay, queueDelay, 1e-9, sample, "표 8-6 대기행렬지체");
            Near(group.Delay, fraction * fullQueueUniform + (1 - fraction) * (uniform + incremental) + queueDelay,
                1e-9, sample, "표 8-7 평균접근지체");
        }

        static SignalLaneGroup WestGroup(SignalResult result) =>
            result.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound).Groups.Single();
    }

    private static void VerifyLaneDemand(string fixtureDirectory, string fixturePrefix, SignalDirection direction)
    {
        var lanes = File.ReadLines(Path.Combine(fixtureDirectory, fixturePrefix + "-lanes-beta.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        var folder = Directory.CreateTempSubdirectory("khcm-signal-lanes-");
        try
        {
            foreach (var sample in lanes)
            {
                var source = SignalFiles.Read(Path.Combine(fixtureDirectory, sample.Key + ".khcs"));
                var path = Path.Combine(folder.FullName, "roundtrip.khcm26");
                SignalFiles.Write(path, source);
                var reopened = SignalFiles.Read(path);
                var exchange = Path.Combine(folder.FullName, "roundtrip.khcs");
                SignalFiles.WriteOfficial(exchange, reopened);
                var before = SignalAnalysis.CalculateKhcsBetaComparison(source);
                var roundTrip = SignalFiles.Read(exchange);
                var original = source.Approaches.Single(a => a.Direction == direction);
                var imported = roundTrip.Approaches.Single(a => a.Direction == direction);
                if (imported.Left != original.Left || imported.Through != original.Through || imported.Right != original.Right ||
                    imported.RightTiming != original.RightTiming || imported.ProhibitRightOnRed != original.ProhibitRightOnRed ||
                    imported.GreenArrival != original.GreenArrival || !imported.Lanes.SequenceEqual(original.Lanes) || !source.Stages.Select(s => s.For(direction))
                        .SequenceEqual(roundTrip.Stages.Select(s => s.For(direction))))
                    throw new InvalidOperationException($"{sample.Key} 재열기 후 현시·차로·수요가 달라졌습니다.");
                var after = SignalAnalysis.CalculateKhcsBetaComparison(roundTrip);
                Near(after.Delay ?? double.NaN, before.Delay ?? double.NaN, 1e-9, sample.Key, "교환 후 교차로 평균접근지체");
                var approach = after.Approaches.Single(a => a.Direction == direction);
                if (fixturePrefix == "unequal-right-multi-bay")
                    Near(approach.Volume, original.Left.Total + original.Through.Total + original.Right.Total,
                        1e-9, sample.Key, "원래 접근로 교통량");
                var allocation = approach.LaneAllocation!.ToDictionary(lane => lane.Lane);
                foreach (var row in sample.Where(row => row[2] is "THOG" or "LTOG"))
                {
                    var lane = allocation[int.Parse(row[1], CultureInfo.InvariantCulture)];
                    Near(row[2] == "THOG" ? lane.Through : lane.Left, Parse(row[3]), 1e-9, sample.Key,
                        $"{row[1]}차로 {row[2]} 보정수요");
                }
                foreach (var lane in allocation.Values.Where(lane => lane.SharedGreenRight.HasValue))
                {
                    var reference = sample.Single(row => row[2] == "RTOG" && int.Parse(row[1], CultureInfo.InvariantCulture) == lane.Lane);
                    Near(lane.SharedGreenRight!.Value, Parse(reference[3]), 1e-9, sample.Key, $"{lane.Lane}차로 녹색 우회전 수요");
                }
            }
        }
        finally { folder.Delete(true); }
    }

    private static void VerifyManualSharedEquilibrium(string fixtureDirectory)
    {
        const SignalDirection direction = SignalDirection.Westbound;
        var files = File.ReadLines(Path.Combine(fixtureDirectory, "equal-multi-results-beta.csv")).Skip(1).ToArray();
        var betaLanes = File.ReadLines(Path.Combine(fixtureDirectory, "equal-multi-lanes-beta.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        var betaMovements = File.ReadLines(Path.Combine(fixtureDirectory, "equal-multi-movements-beta.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0], row =>
                new Movement(int.Parse(row[1], CultureInfo.InvariantCulture), row[2], Parse(row[3]), Parse(row[4]), Parse(row[5])));
        var betaUnequalLoads = 0;
        var allocationDifferences = 0;
        var unequalLoadDifferences = 0;
        var noDemandDifferences = 0;
        foreach (var line in files)
        {
            var fields = line.Split(',');
            var sample = fields[0];
            var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
            var source = input.Approaches.Single(a => a.Direction == direction);
            var manual = SignalAnalysis.Calculate(input);
            var result = manual.Approaches.Single(a => a.Direction == direction);
            var allocations = result.LaneAllocation ?? throw new InvalidOperationException($"{sample} 차로별 배분이 없습니다.");
            var betaFlows = betaLanes[sample].ToDictionary(row => (int.Parse(row[1], CultureInfo.InvariantCulture), row[2]),
                row => Parse(row[3]));
            var referenceAllocations = source.Lanes.Select((lane, i) => new SignalLaneDemand(i + 1, lane.Turns,
                betaFlows.GetValueOrDefault((i + 1, "THOG")), 0, null,
                Left: betaFlows.GetValueOrDefault((i + 1, "LTOG")))).ToArray();
            Near(EquilibriumResidual(source, allocations, sample), 0, 1e-12, sample, "기본 분석의 허용 차로 간 평형");
            var betaHasUnequalLoads = EquilibriumResidual(source, referenceAllocations, sample) > 1e-9;
            if (betaHasUnequalLoads) betaUnequalLoads++;
            Near(result.Volume, source.Left.Total + source.Through.Total, 1e-9, sample, "접근로 입력 교통량 보존");
            Near(result.Directions!.Sum(movement => movement.Capacity), result.Capacity, 1e-9, sample, "이동류 용량 합계");

            var movements = ReadMovements(input, manual).ToDictionary(m => (m.ApproachId, m.Code));
            var matchesIntersection = Matches(manual.Delay ?? double.NaN, Parse(fields[2])) && manual.Los == fields[3];
            var matchesMovements = movements.Count == betaMovements[sample].Count() &&
                betaMovements[sample].All(expected => movements.TryGetValue((expected.ApproachId, expected.Code), out var actual)
                    && MatchesMovement(actual, expected));
            if (matchesIntersection && matchesMovements) continue;
            if (allocations.Zip(referenceAllocations).Any(pair =>
                !Matches(pair.First.Left, pair.Second.Left) || !Matches(pair.First.Through, pair.Second.Through)))
            {
                allocationDifferences++;
                if (betaHasUnequalLoads) unequalLoadDifferences++;
                continue;
            }

            // With the same lane loads, a difference can concern only an unused movement in this fixture set.
            if (!matchesIntersection || betaMovements[sample].Where(movement => movement.Demand > 1e-9)
                .Any(expected => !movements.TryGetValue((expected.ApproachId, expected.Code), out var actual)
                    || !MatchesMovement(actual, expected)))
                throw new InvalidOperationException($"{sample} 차로별 수요가 같지만 이용 중인 이동류 또는 교차로 수치가 다릅니다.");
            noDemandDifferences++;
        }

        Console.WriteLine($"제8장 동시녹색 복수 공용차로 · 베타 수요 보존 {files.Length}건 · 허용 차로 간 부하 차이 {betaUnequalLoads}건");
        Console.WriteLine($"제8장 기본 분석 차이 원인 · 차로 배분 {allocationDifferences}건(베타 허용 차로 간 부하 차이 {unequalLoadDifferences}건) · 수요 0 이동류 {noDemandDifferences}건");

        static bool Matches(double actual, double expected) => Math.Abs(actual - expected) <= 1e-9;
        static bool MatchesMovement(Movement actual, Movement expected) => Matches(actual.Demand, expected.Demand) &&
            Matches(actual.Capacity, expected.Capacity) && Matches(actual.Delay, expected.Delay);

        var reference = SignalFiles.Read(Path.Combine(fixtureDirectory, "equal-multi-LXXT-high.khcs"));
        foreach (var (left, through, sharedLeft, sharedThrough) in new[]
        {
            (200d, 800d, 0d, 800d / 3), (500d, 500d, 125d, 125d), (800d, 200d, 800d / 3, 0d),
        })
        {
            var input = reference with { Approaches = reference.Approaches.Select(a => a.Direction == direction
                ? a with { Left = new(left), Through = new(through), Phf = 1, Grade = 0, LeftRadius = 20,
                    Lanes = a.Lanes.Select(lane => lane with { Width = 3, Queue = 0 }).ToArray() } : a).ToArray() };
            var allocation = SignalAnalysis.Calculate(input).Approaches.Single(a => a.Direction == direction).LaneAllocation!;
            foreach (var lane in allocation.Skip(1).Take(2))
            {
                Near(lane.Left, sharedLeft, 1e-9, "좌·직 공용차로 2개", "공용차로 좌회전 수요");
                Near(lane.Through, sharedThrough, 1e-9, "좌·직 공용차로 2개", "공용차로 직진 수요");
            }
        }
        const SignalTurn shared = SignalTurn.Left | SignalTurn.Through;
        SignalTurn[] eightLanes =
            [SignalTurn.Left, SignalTurn.Left, shared, shared, shared, shared, SignalTurn.Through, SignalTurn.Through];
        foreach (var (left, through, sharedLeft, sharedThrough) in new[]
        {
            (299d, 901d, 0d, 901d / 6), (300d, 900d, 0d, 150d), (301d, 899d, .25, 149.75),
            (899d, 301d, 149.75, .25), (900d, 300d, 150d, 0d), (901d, 299d, 901d / 6, 0d),
        })
        {
            var input = reference with { Approaches = reference.Approaches.Select(a => a.Direction == direction
                ? a with { Left = new(left), Through = new(through), Phf = 1, Grade = 0, LeftRadius = 20,
                    Lanes = eightLanes.Select(turn => new SignalLane(turn)).ToArray() } : a).ToArray() };
            var allocation = SignalAnalysis.Calculate(input).Approaches.Single(a => a.Direction == direction).LaneAllocation!;
            foreach (var lane in allocation.Skip(2).Take(4))
            {
                Near(lane.Left, sharedLeft, 1e-9, "차로 8개", "공용차로 좌회전 경계수요");
                Near(lane.Through, sharedThrough, 1e-9, "차로 8개", "공용차로 직진 경계수요");
            }
        }
        Console.WriteLine($"제8장 복수 좌·직 공용차로 기본 분석 · {files.Length}건 수요 보존·차로 평형 · 기준 배분 9건");
    }

    private static void VerifyManualEquilibriumWithExclusiveRight(string fixtureDirectory)
    {
        const SignalDirection direction = SignalDirection.Eastbound;
        var betaLanes = File.ReadLines(Path.Combine(fixtureDirectory, "equal-right-multi-lanes-beta.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        var processed = 0;
        var betaUnequalLoads = 0;
        foreach (var sample in betaLanes.Select(group => group.Key))
        {
            var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
            var source = input.Approaches.Single(a => a.Direction == direction);
            if (source.Lanes[^1].Turns != SignalTurn.Right) continue;
            var result = SignalAnalysis.Calculate(input).Approaches.Single(a => a.Direction == direction);
            var allocations = result.LaneAllocation!;
            Near(EquilibriumResidual(source, allocations, sample), 0, 1e-12, sample, "좌회전·직진 차로의 환산부하 평형");
            Near(result.Volume, source.Left.Total + source.Through.Total + source.Right.Total, 1e-9, sample, "관측 교통량 보존");
            Near(result.Demand, source.Left.Equivalent(source.Phf) + source.Through.Equivalent(source.Phf) +
                source.Right.Equivalent(source.Phf), 1e-9, sample, "접근로 보정교통량 보존");
            Near(result.Directions!.Sum(movement => movement.Capacity), result.Capacity, 1e-9, sample, "이동류별 용량 합계");
            Near(allocations[^1].Right, source.Right.Equivalent(source.Phf), 1e-9, sample, "우회전 전용차로 보정교통량");
            Near(allocations.Take(allocations.Count - 1).Sum(lane => lane.Right), 0, 1e-9, sample, "다른 차로의 우회전 배정");
            if (source.DedicatedRightSignal)
            {
                var movement = result.Groups.Single(group => group.RightTurn is not null).RightTurn!.Movements.Single();
                var directionResult = result.Directions!.Single(item => item.Turn == SignalTurn.Right);
                Near(movement.AccessDelay ?? double.NaN, directionResult.Delay ?? double.NaN, 1e-9, sample,
                    "우회전 전용신호 이동류와 방향별 지체 일치");
            }

            var withoutRightDemand = input with { Approaches = input.Approaches.Select(a => a.Direction == direction
                ? a with { Right = new(0) } : a).ToArray() };
            var zero = SignalAnalysis.Calculate(withoutRightDemand).Approaches.Single(a => a.Direction == direction);
            if (!allocations.Take(allocations.Count - 1).SequenceEqual(zero.LaneAllocation!.Take(allocations.Count - 1)))
                throw new InvalidOperationException($"{sample} 우회전 전용차로 수요를 바꾸면 좌회전·직진의 배분이 달라집니다.");

            var betaFlows = betaLanes[sample].ToDictionary(row => (int.Parse(row[1], CultureInfo.InvariantCulture), row[2]),
                row => Parse(row[3]));
            var betaAllocations = source.Lanes.Select((lane, index) => new SignalLaneDemand(index + 1, lane.Turns,
                betaFlows.GetValueOrDefault((index + 1, "THOG")), 0, null,
                Left: betaFlows.GetValueOrDefault((index + 1, "LTOG")))).ToArray();
            if (EquilibriumResidual(source, betaAllocations, sample) > 1e-9) betaUnequalLoads++;
            processed++;
        }
        Console.WriteLine($"제8장 우회전 전용차로 · 기본 순수요 보존·독립 배분 {processed}건 · 베타 허용 차로 간 부하 차이 {betaUnequalLoads}건");

        const string rightOnlySample = "equal-right-multi-LXXR-signal";
        var reference = SignalFiles.Read(Path.Combine(fixtureDirectory, rightOnlySample + ".khcs"));
        var rightOnly = reference with { Approaches = reference.Approaches.Select(a => a.Direction == direction
            ? a with { Left = new(0), Through = new(0) } : a).ToArray() };
        var approach = rightOnly.Approaches.Single(a => a.Direction == direction);
        var rightOnlyResult = SignalAnalysis.Calculate(rightOnly).Approaches.Single(a => a.Direction == direction);
        Near(rightOnlyResult.Volume, approach.Right.Total, 1e-9, rightOnlySample, "우회전만 관측된 경우 교통량");
        Near(rightOnlyResult.LaneAllocation![^1].Right, approach.Right.Equivalent(approach.Phf), 1e-9, rightOnlySample,
            "우회전만 관측된 경우 전용차로 배정");
    }

    private static void VerifyManualMixedLaneEquilibrium(string fixtureDirectory)
    {
        const SignalDirection direction = SignalDirection.Eastbound;
        const SignalTurn mixedRight = SignalTurn.Through | SignalTurn.Right;
        var samples = File.ReadLines(Path.Combine(fixtureDirectory, "equal-right-multi-results-beta.csv")).Skip(1)
            .Select(line => line.Split(',')[0]).ToArray();
        var processed = 0;
        foreach (var sample in samples)
        {
            var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
            if (input.Approaches.Single(a => a.Direction == direction).Lanes[^1].Turns != mixedRight) continue;
            Verify(input, sample);
            processed++;
        }
        const string basis = "equal-right-multi-XXY-moderate";
        var reference = SignalFiles.Read(Path.Combine(fixtureDirectory, basis + ".khcs"));
        foreach (var (through, right, storage, use, separate) in new[]
        {
            (900d, 180d, 0d, mixedRight, false),
            (900d, 180d, 140d, SignalTurn.Through, true),
            (100d, 700d, 0d, SignalTurn.Right, false),
            (900d, 0d, 0d, SignalTurn.Through, false),
            (0d, 180d, 0d, SignalTurn.Right, false),
        })
        {
            var input = reference with { Approaches = reference.Approaches.Select(a => a.Direction == direction ? a with
            {
                Left = new(300), Through = new(through), Right = new(right), Phf = 1, Grade = 0, LeftRadius = 20,
                Lanes = a.Lanes.Select(lane => lane with { Width = 3, Queue = 0 }).ToArray(),
                RightTiming = a.RightTiming! with { StorageMetres = storage, Geometry = null },
            } : a).ToArray() };
            var allocations = Verify(input, $"{basis}-{use}-{storage}");
            if (allocations[2].Turns != use || allocations.Any(lane => lane.Auxiliary) != separate)
                throw new InvalidOperationException($"{basis} 직진 {through}, 우회전 {right}, 대기공간 {storage}m. 차로 이용 {allocations[2].Turns} / 예상 {use}.");
            if (use == mixedRight)
            {
                // Equal-width lanes with unit left-turn equivalent give one quadratic in right-lane straight demand.
                var blockage = 3600 / input.Cycle;
                var linear = 2 * 1.2 * right - (through + 300);
                var expected = (-linear + Math.Sqrt(linear * linear + 4 * 3 * 2 * 1.2 * right * blockage)) / 6;
                Near(allocations[2].Through, expected, 1e-9, basis, "독립 계산한 직·우 공용차로 직진 수요");
            }
        }
        Console.WriteLine($"제8장 좌·직 및 직·우 공용차로 · 기본 분석 {processed}건 수요 보존·평형 · 차로 전환 및 수계산 5건");

        static IReadOnlyList<SignalLaneDemand> Verify(SignalInput input, string sample)
        {
            var source = input.Approaches.Single(a => a.Direction == direction);
            var result = SignalAnalysis.Calculate(input).Approaches.Single(a => a.Direction == direction);
            var allocations = result.LaneAllocation!;
            Near(EquilibriumResidual(source, allocations, sample), 0, 1e-12, sample, "복수 공용차로의 환산부하 평형");
            Near(result.Volume, source.Left.Total + source.Through.Total + source.Right.Total, 1e-9, sample, "관측 교통량 보존");
            Near(allocations.Sum(lane => lane.Right), source.Right.Equivalent(source.Phf), 1e-9, sample, "우회전 보정교통량 보존");
            Near(result.Demand, source.Left.Equivalent(source.Phf) + source.Through.Equivalent(source.Phf) +
                source.Right.Equivalent(source.Phf), 1e-9, sample, "접근로 보정교통량 보존");
            Near(result.Directions!.Sum(movement => movement.Capacity), result.Capacity, 1e-9, sample, "이동류별 용량 합계");
            var shared = allocations.SingleOrDefault(lane => lane.Turns == mixedRight);
            if (shared is not null)
            {
                var storageRate = 3600 / input.Cycle * (source.RightTiming!.StorageMetres / 7 + 1);
                var expected = shared.Right * Math.Max(0, 1 - storageRate / shared.Through);
                Near(shared.SharedGreenRight ?? double.NaN, expected, 1e-9, sample, "식 8-33 녹색 우회전 수요");
            }
            return allocations;
        }
    }

    private static double EquilibriumResidual(SignalApproach source, IReadOnlyList<SignalLaneDemand> allocations, string sample)
    {
        var lanes = source.Lanes.Select((lane, i) =>
        {
            var baseFlow = 2200 * Math.Min(1, 1 - .35 * (3 - lane.Width)) * Math.Min(1, 1 - .012 * source.Grade);
            var leftEquivalent = source.LeftRadius > 0
                ? source.LeftRadius <= 13 ? 1.11 : source.LeftRadius <= 16 ? 1.08 : source.LeftRadius <= 19 ? 1.05 : 1
                : (source.OpposingLanes + i + 1) switch { <= 2 => 1.11, 3 => 1.08, 4 => 1.05, _ => 1 };
            var assigned = allocations.Single(a => a.Lane == i + 1);
            var turns = lane.Turns == (SignalTurn.Through | SignalTurn.Right) && assigned.Turns == SignalTurn.Right
                ? SignalTurn.Right : lane.Turns;
            return (Turns: turns, Assigned: assigned,
                Load: (assigned.Left * leftEquivalent + assigned.Through + 1.2 * assigned.SharedGreenRight.GetValueOrDefault()) / baseFlow);
        }).ToArray();
        Near(allocations.Sum(lane => lane.Left), source.Left.Equivalent(source.Phf), 1e-9, sample, "좌회전 수요 보존");
        Near(allocations.Sum(lane => lane.Through), source.Through.Equivalent(source.Phf), 1e-9, sample, "직진 수요 보존");
        var residual = 0d;
        foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through })
        {
            var minimum = lanes.Where(lane => lane.Turns.HasFlag(turn)).Min(lane => lane.Load);
            foreach (var lane in lanes)
            {
                var demand = turn == SignalTurn.Left ? lane.Assigned.Left : lane.Assigned.Through;
                if (demand < 0 || (demand > 1e-9 && !lane.Turns.HasFlag(turn)))
                    throw new InvalidOperationException($"{sample} 허용 차로 또는 수요 비음조건을 위반했습니다.");
                if (demand > 1e-9) residual = Math.Max(residual, lane.Load - minimum);
            }
        }
        return residual;
    }

    private static void VerifyRightStorageExchange(string fixtureDirectory)
    {
        var folder = Directory.CreateTempSubdirectory("khcm-right-storage-");
        var cases = File.ReadLines(Path.Combine(fixtureDirectory, "right-storage-results-beta.csv")).Skip(1).ToArray();
        var referenceMovements = File.ReadLines(Path.Combine(fixtureDirectory, "right-storage-movements-beta.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0],
                row => new Movement(int.Parse(row[1], CultureInfo.InvariantCulture), row[2], Parse(row[3]), Parse(row[4]), Parse(row[5])));
        var matchedCases = 0;
        var matchedMovements = 0;
        try
        {
            foreach (var line in cases)
            {
                var fields = line.Split(',');
                var sample = fields[0];
                var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var expected = new SignalRightGeometry(Parse(fields[1]), Parse(fields[2]),
                    fields[3].Length > 0 ? Parse(fields[3]) : null, bool.Parse(fields[4]),
                    fields[9].Length > 0 ? Parse(fields[9]) : 0, fields[11].Length > 0 ? Parse(fields[11]) : null);
                var arrival = input.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                if (arrival.RightTiming?.Geometry != expected || arrival.RightTiming.StorageMetres != expected.StorageMetres)
                    throw new InvalidOperationException($"{sample} 우회전 부가차로·교통섬 입력이 베타 파일과 다릅니다.");
                if (fields[10].Length > 0)
                    Near(arrival.GreenArrival ?? double.NaN, Parse(fields[10]), 1e-9, sample, "베타 녹색 도착률");

                var betaDelay = Parse(fields[6]);
                var reference = referenceMovements[sample].ToDictionary(m => (m.ApproachId, m.Code));
                var comparison = VerifyComparison(input, sample);
                var project = Path.Combine(folder.FullName, "project.khcm26");
                var exchange = Path.Combine(folder.FullName, "exchange.khcs");
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
                foreach (var path in new[] { project, exchange })
                {
                    var roundTrip = SignalFiles.Read(path);
                    var departure = roundTrip.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                    if (departure.RightTiming != arrival.RightTiming || departure.Right != arrival.Right ||
                        departure.GreenArrival != arrival.GreenArrival ||
                        departure.UnassignedInitialQueue != arrival.UnassignedInitialQueue ||
                        !departure.Lanes.SequenceEqual(arrival.Lanes))
                        throw new InvalidOperationException($"{sample} 재열기 후 우회전 시설 또는 교통량이 달라졌습니다.");
                    VerifyComparison(roundTrip, sample + Path.GetExtension(path));
                }

                var basic = SignalAnalysis.Calculate(input);
                if (basic.Los != fields[7] || Math.Abs(basic.Delay.GetValueOrDefault() - betaDelay) > 1e-9)
                {
                    Console.WriteLine($"제8장 {sample} 기본 분석 동등성 미충족 · 교차로 지체 {basic.Delay:F6} / {betaDelay:F6}초/대 · LOS {basic.Los} / {fields[7]}");
                    ExplainDifference(basic, comparison);
                }
                if (expected.AuxiliaryLaneMetres is null && reference[(3, "RTOG")] is { Demand: 0, Capacity: 0 })
                {
                    var east = comparison.Approaches.Single(a => a.Direction == SignalDirection.Eastbound);
                    if (east.LaneAllocation is null || east.LaneAllocation.Any(lane => lane.Auxiliary) ||
                        east.Groups.Single(group => group.RightTurn is not null).Lanes.Single() != arrival.Lanes.Count)
                        throw new InvalidOperationException($"{sample} 적색 우회전은 교통섬에 인접한 실제 차로에 배정해야 합니다.");
                }
                matchedCases++;
                matchedMovements += reference.Count;

                SignalResult VerifyComparison(SignalInput candidate, string label)
                {
                    var result = SignalAnalysis.CalculateKhcsBetaComparison(candidate);
                    Near(result.Cycle, Parse(fields[5]), 1e-9, label, "베타 비교 주기");
                    Near(result.Delay ?? double.NaN, betaDelay, 1e-9, label, "베타 교차로 평균접근지체");
                    Near(result.Approaches.Sum(a => a.Demand), Parse(fields[8]), 1e-9, label, "베타 교차로 보정수요");
                    var movements = ReadMovements(candidate, result).ToArray();
                    if (result.Los != fields[7] || movements.Length != reference.Count)
                        throw new InvalidOperationException($"{label} 교차로 서비스수준 또는 이동류 개수가 다릅니다.");
                    foreach (var movement in movements)
                    {
                        var beta = reference[(movement.ApproachId, movement.Code)];
                        Near(movement.Demand, beta.Demand, 1e-9, label, movement.Code + " 베타 보정수요");
                        Near(movement.Capacity, beta.Capacity, 1e-9, label, movement.Code + " 베타 표시 용량");
                        Near(movement.Delay, beta.Delay, 1e-9, label, movement.Code + " 베타 지체");
                    }
                    return result;
                }
            }
            Console.WriteLine($"제8장 우회전 부가차로·교통섬 입력 왕복 {cases.Length}건 · 베타 비교 일치 {matchedCases}건·이동류 {matchedMovements}개 · 보류 {cases.Length - matchedCases}건");
        }
        finally { folder.Delete(true); }
    }

    private static void VerifyGreenOnlyRightExchange(string fixtureDirectory)
    {
        var folder = Directory.CreateTempSubdirectory("khcm-green-right-");
        try
        {
            foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "green-only-right-results-beta.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var sample = fields[0];
                var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
                var original = input.Approaches.Single(approach => approach.ProhibitRightOnRed);
                var project = Path.Combine(folder.FullName, "project.khcm26");
                var exchange = Path.Combine(folder.FullName, "exchange.khcs");
                SignalFiles.Write(project, input);
                SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
                foreach (var path in new[] { project, exchange })
                {
                    var roundTrip = SignalFiles.Read(path);
                    var stored = roundTrip.Approaches.Single(approach => approach.Direction == original.Direction);
                    if (!stored.ProhibitRightOnRed || stored.DedicatedRightSignal || stored.RightTiming != original.RightTiming ||
                        stored.Right != original.Right || !stored.Lanes.SequenceEqual(original.Lanes))
                        throw new InvalidOperationException($"{sample} 재열기 후 적색 우회전 금지 설정 또는 입력이 달라졌습니다.");
                    var comparison = SignalAnalysis.CalculateKhcsBetaComparison(roundTrip);
                    Near(comparison.Delay ?? double.NaN, Parse(fields[2]), 1e-9, sample, "적색 우회전 금지 파일 왕복 후 베타 지체");
                    foreach (var result in new[] { SignalAnalysis.Calculate(roundTrip), comparison })
                    {
                        var right = result.Approaches.Single(approach => approach.Direction == original.Direction)
                            .Groups.Select(group => group.RightTurn).OfType<SignalRightResult>().ToArray();
                        if ((!stored.Right.IsEmpty() && right.Length != 1) || right.Any(item =>
                            !item.GreenOnly || item.Movements.Count(movement => movement.Turn == SignalTurn.Right) != 1))
                            throw new InvalidOperationException($"{sample} 우회전은 직진 녹색 중에만 배정해야 합니다.");
                    }
                }
            }
        }
        finally { folder.Delete(true); }
    }

    private static void VerifyProtectedCases(string fixtureDirectory, string fixturePrefix, string scope,
        string? manualBlockingTable = null, string? alternateManualBlockingReason = null)
    {
        var referenceMovements = File.ReadLines(Path.Combine(fixtureDirectory, fixturePrefix + "-movements-beta.csv")).Skip(1)
            .Select(line => line.Split(','))
            .ToLookup(row => row[0], row => new Movement(int.Parse(row[1], CultureInfo.InvariantCulture), row[2],
                Parse(row[3]), Parse(row[4]), Parse(row[5])));
        var comparisonCount = 0;
        var manualMismatchCount = 0;
        var manualBlockedCount = 0;
        var maximumDelayError = 0d;
        var maximumMovementDemandError = 0d;
        var maximumMovementCapacityError = 0d;
        var maximumMovementDelayError = 0d;
        foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, fixturePrefix + "-results-beta.csv")).Skip(1))
        {
            var fields = line.Split(',');
            var sample = fields[0];
            var beta = referenceMovements[sample].ToDictionary(row => (row.ApproachId, row.Code));
            var betaDelay = Parse(fields[2]);
            var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
            var comparison = SignalAnalysis.CalculateKhcsBetaComparison(input);
            Near(comparison.Cycle, Parse(fields[1]), 1e-9, sample, "베타 주기");
            Near(comparison.Approaches.Sum(approach => approach.Demand), Parse(fields[4]), 1e-9, sample, "베타 교차로 보정수요");
            const double parityTolerance = 1e-9;
            Near(comparison.Delay ?? double.NaN, betaDelay, parityTolerance, sample, "베타 교차로 평균접근지체");
            if (comparison.Los != fields[3])
                throw new InvalidOperationException($"{sample} 베타 교차로 서비스수준이 다릅니다.");
            var movements = ReadMovements(input, comparison).ToArray();
            if (movements.Length != beta.Count)
                throw new InvalidOperationException($"{sample} 베타 이동류 개수가 다릅니다.");
            var delayError = Math.Abs(comparison.Delay!.Value - betaDelay);
            maximumDelayError = Math.Max(maximumDelayError, delayError);
            foreach (var movement in movements)
            {
                var expected = beta[(movement.ApproachId, movement.Code)];
                Near(movement.Demand, expected.Demand, parityTolerance, sample, movement.Code + " 베타 보정수요");
                Near(movement.Capacity, expected.Capacity, parityTolerance, sample, movement.Code + " 베타 용량");
                Near(movement.Delay, expected.Delay, parityTolerance, sample, movement.Code + " 베타 지체");
                var demandError = Math.Abs(movement.Demand - expected.Demand);
                var capacityError = Math.Abs(movement.Capacity - expected.Capacity);
                var movementDelayError = Math.Abs(movement.Delay - expected.Delay);
                maximumMovementDemandError = Math.Max(maximumMovementDemandError, demandError);
                maximumMovementCapacityError = Math.Max(maximumMovementCapacityError, capacityError);
                maximumMovementDelayError = Math.Max(maximumMovementDelayError, movementDelayError);
            }
            comparisonCount++;

            var expectedBlockingTable = manualBlockingTable == "표 8-37" && SignalAnalysis.UsesUnequalSharedLaneGreens(input) &&
                !SignalAnalysis.HasUnsupportedUnequalSharedLaneGreens(input) ? null : manualBlockingTable;
            var blockingReason = expectedBlockingTable ??
                (SignalAnalysis.HasRightOnRedWithSeparateThroughGreens(input) ? "표 8-40" : null);
            if (blockingReason is not null)
            {
                try
                {
                    SignalAnalysis.Calculate(input);
                    throw new InvalidOperationException($"{sample} 편람 기준 기본 분석을 보류해야 합니다.");
                }
                catch (InvalidDataException error) when (error.Message.Contains(blockingReason) ||
                    alternateManualBlockingReason is not null && error.Message.Contains(alternateManualBlockingReason)) { }
                manualBlockedCount++;
                continue;
            }

            var manual = SignalAnalysis.Calculate(input);
            var manualMovements = ReadMovements(input, manual).ToArray();
            if (manual.Los != fields[3] || manual.Delay is not double delay || Math.Abs(delay - betaDelay) > 1e-9 ||
                manualMovements.Length != beta.Count || manualMovements.Any(movement =>
                    !beta.TryGetValue((movement.ApproachId, movement.Code), out var expected) ||
                    !double.IsFinite(movement.Demand) || !double.IsFinite(movement.Capacity) ||
                    !double.IsFinite(movement.Delay) || Math.Abs(movement.Demand - expected.Demand) > 1e-9 ||
                    Math.Abs(movement.Capacity - expected.Capacity) > 1e-9 ||
                    Math.Abs(movement.Delay - expected.Delay) > 1e-9))
            {
                manualMismatchCount++;
                Console.WriteLine($"제8장 {sample} 기본 분석 동등성 미충족 · 교차로 지체 {manual.Delay:F6} / {betaDelay:F6}초/대 · LOS {manual.Los} / {fields[3]}");
                ExplainDifference(manual, comparison);
            }
        }
        Console.WriteLine($"제8장 {scope} · 베타 비교 일치 {comparisonCount}건 · 이동류 {referenceMovements.Sum(rows => rows.Count())}건 · 기본 분석 불일치 {manualMismatchCount}건·보류 {manualBlockedCount}건");
        Console.WriteLine($"  최대 절대 차이 · 교차로 지체 {maximumDelayError:G9}초/대 · 이동류 수요 {maximumMovementDemandError:G9}pcph · 용량 {maximumMovementCapacityError:G9}pcph · 지체 {maximumMovementDelayError:G9}초/대");
    }

    // Where the handbook analysis and the KHCS beta part ways (2026-11-30 KHCS 동등성 검토): lane groups that differ
    // in saturation flow, green, capacity or delay terms, basic / beta.
    private static void ExplainDifference(SignalResult manual, SignalResult beta)
    {
        static string N(double? value) => value is double v ? v.ToString("0.###", CultureInfo.InvariantCulture) : "-";
        foreach (var approach in manual.Approaches)
        {
            var other = beta.Approaches.FirstOrDefault(a => a.Direction == approach.Direction);
            if (other is null) { Console.WriteLine($"    차이 {approach.Direction}: 베타에 접근로 없음"); continue; }
            var groups = approach.Groups.Select(g => g.Turns).Union(other.Groups.Select(g => g.Turns));
            foreach (var turns in groups)
            {
                var m = approach.Groups.Where(g => g.Turns == turns).ToArray();
                var b = other.Groups.Where(g => g.Turns == turns).ToArray();
                string Row(SignalLaneGroup[] list) => list.Length == 0 ? "없음" : string.Join(" + ", list.Select(g =>
                    $"차로[{string.Join(",", g.Lanes)}] s {N(g.SaturationFlow)} g {N(g.Green)} v {N(g.Demand)} c {N(g.Capacity)} X {N(g.Saturation)} dU {N(g.UniformDelay)} dI {N(g.IncrementalDelay)} dQ {N(g.QueueDelay)} PF {N(g.ProgressionFactor)} d {N(g.Delay)}"));
                var mine = Row(m);
                var theirs = Row(b);
                if (mine != theirs)
                    Console.WriteLine($"    차이 {approach.Direction} {SignalAnalysis.TurnName(turns)} · 편람 {mine} | 베타 {theirs}");
            }
        }
    }

    private static IEnumerable<Movement> ReadMovements(SignalInput input, SignalResult result)
    {
        var orderedDirections = new[] { SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound, SignalDirection.Eastbound }
            .Where(direction => input.Approaches.Any(approach => approach.Direction == direction)).ToArray();
        foreach (var approach in result.Approaches)
        {
            // Separate right lanes reporting a single movement are already aggregated in the result group.
            var plan = input.Approaches.Single(item => item.Direction == approach.Direction);
            var approachId = Array.IndexOf(orderedDirections, approach.Direction) + 1;
            var redRight = approach.Groups.SingleOrDefault(group => group.Turns.HasFlag(SignalTurn.Right) &&
                group.RightTurn is { Dedicated: false });
            if (redRight?.RightTurn is { } rightTurn)
            {
                var right = rightTurn.Movements.Where(movement => movement.Turn == SignalTurn.Right).ToArray();
                var green = right[^1];
                var red = right.SkipLast(1).ToArray();
                var demand = red.Sum(movement => movement.Demand);
                yield return new(approachId, "RTOG", green.Demand, green.KhcsDisplayedCapacity ?? green.Capacity, green.AccessDelay ?? double.NaN);
                if (red.Length > 0)
                    yield return new(approachId, "RTOR", demand, red.Sum(movement => movement.KhcsDisplayedCapacity ?? movement.Capacity),
                        demand > 0 ? red.Sum(movement => movement.Demand * (movement.AccessDelay ?? double.NaN)) / demand
                            : red[0].AccessDelay ?? double.NaN);
                if (redRight.Turns.HasFlag(SignalTurn.Through) && approach.Directions is null)
                {
                    var throughDemand = redRight.Demand - demand - green.Demand;
                    var throughDelay = (redRight.Demand * redRight.Delay - right.Sum(movement =>
                        movement.Demand * (movement.AccessDelay ?? double.NaN))) / throughDemand;
                    yield return new(approachId, "THOG", throughDemand, redRight.Capacity - right.Sum(movement => movement.Capacity), throughDelay);
                }
            }
            if (approach.Directions is { } directionResults)
            {
                foreach (var direction in directionResults.Where(direction => redRight is null || direction.Turn != SignalTurn.Right))
                    yield return new(approachId, MovementCode(direction.Turn), direction.Demand, direction.Capacity,
                        direction.Delay ?? double.NaN);
                continue;
            }
            foreach (var group in approach.Groups)
            {
                if (group == redRight) continue;
                if (group.Turns == SignalTurn.Right)
                {
                    yield return new(approachId, "RTOG", group.Demand, group.Capacity, group.Delay);
                    continue;
                }
                foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through }.Where(turn => group.Turns.HasFlag(turn)))
                {
                    var demand = plan.Volume(turn).Equivalent(plan.Phf);
                    var capacity = group.Turns == turn ? group.Capacity : group.Capacity * demand / group.Demand;
                    yield return new(approachId, MovementCode(turn), demand, capacity, group.Delay);
                }
            }
        }
    }

    private static string MovementCode(SignalTurn turn) => turn switch
    {
        SignalTurn.Left => "LTOG",
        SignalTurn.Through => "THOG",
        SignalTurn.Right => "RTOG",
        _ => throw new ArgumentOutOfRangeException(nameof(turn)),
    };

    private sealed record Movement(int ApproachId, string Code, double Demand, double Capacity, double Delay);

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    // Observed beta behavior, checked against single and split greens.
    // This comparison formula is independent of the manual-based production calculation.
    private static void VerifyExclusiveRightQueue(string fixtureDirectory)
    {
        const double period = .25;
        var count = 0;
        foreach (var line in File.ReadLines(Path.Combine(fixtureDirectory, "exclusive-rtor-results-beta.csv")).Skip(1))
        {
            var sample = line.Split(',')[0];
            var input = SignalFiles.Read(Path.Combine(fixtureDirectory, sample + ".khcs"));
            var manual = RightLane(SignalAnalysis.Calculate(input));
            var beta = RightLane(SignalAnalysis.CalculateKhcsBetaComparison(input));
            var queue = input.Approaches.Single(approach => approach.Direction == manual.Direction).Lanes[manual.Group.Lanes.Single() - 1].Queue;
            var queueAtPeriodEnd = queue - (manual.Group.Capacity - manual.Group.Demand) * period;
            if ((sample == "rtor-4-092-clears" && (queue != 264.56 || queueAtPeriodEnd >= 0)) ||
                (sample == "rtor-4-092-persists" && (queue != 264.57 || queueAtPeriodEnd <= 0)))
                throw new InvalidOperationException($"{sample} 표 8-45의 대기행렬 해소 경계를 확인하세요.");
            Verify(manual.Group, beta.Group, input.Cycle, queue, sample);
            count++;
        }
        Console.WriteLine($"제8장 표 8-45 · 우회전 전용차로 {count}건 · 차로 단위 대기행렬과 베타 녹색 이동류 보정 대조");

        static (SignalDirection Direction, SignalLaneGroup Group) RightLane(SignalResult result) =>
            result.Approaches.SelectMany(approach => approach.Groups
                .Where(group => group.Turns == SignalTurn.Right && group.RightTurn is { Dedicated: false })
                .Select(group => (approach.Direction, group))).Single();

        static void Verify(SignalLaneGroup manual, SignalLaneGroup beta, double cycle, double queue, string sample)
        {
            const double tolerance = 1e-9;
            var movements = manual.RightTurn!.Movements;
            var demand = movements.Sum(move => move.Demand);
            var capacity = movements.Sum(move => move.Capacity);
            var uniform = movements.Sum(move => move.Demand * move.UniformDelay) / demand;
            Near(manual.Demand, demand, tolerance, sample, "우회전 보정수요 합");
            Near(manual.Capacity, capacity, tolerance, sample, "우회전 용량 합");
            Near(manual.UniformDelay, uniform, tolerance, sample, "식 8-35 차로 평균균일지체");
            var x = demand / capacity;
            var overCapacity = 1800 * period * Math.Max(0, x - 1);
            var queueShare = queue == 0 ? 0 : x >= 1 ? 1 : Math.Min(1, queue / ((capacity - demand) * period));
            var startWait = queue / capacity;
            var endWait = Math.Max(0, startWait + (x - 1) * period);
            var queueDelay = queue > 0 ? 1800 * (startWait * queueShare + endWait) : 0;
            Near(manual.IncrementalDelay, overCapacity, tolerance, sample, "표 8-45 과포화지체");
            Near(manual.QueueDelay, queueDelay, tolerance, sample, "표 8-6 대기행렬지체");
            Near(beta.QueueDelay, queueDelay, tolerance, sample, "베타 차로 대기행렬지체");
            var useKhcs11Queue = queue > 0 && x < 1 && queueShare < 1 &&
                movements is [_, _, { Name: "녹색 우회전" }];
            var greenForQueue = useKhcs11Queue ? movements[^1].EffectiveGreen : movements.Sum(move => move.EffectiveGreen);
            var stoppedUniform = (cycle - greenForQueue) / 2;
            var directionalQueue = useKhcs11Queue ? queueDelay * movements[^1].Demand / demand : queueDelay;
            var manualDelay = queue == 0 ? uniform + overCapacity : x >= 1 ? uniform + directionalQueue :
                queueShare * stoppedUniform + (1 - queueShare) * uniform + directionalQueue;
            Near(manual.Delay, manualDelay, tolerance, sample, "표 8-45 및 KHCS 1.1 준용 우회전 평균접근지체");
            if (useKhcs11Queue)
                Near(manual.DirectionComponents!.Single().QueueDelay, directionalQueue, tolerance, sample,
                    "RTOG 교통량으로 가중한 방향 초기대기지체");

            var betaMovements = beta.RightTurn!.Movements;
            for (var i = 0; i < movements.Count; i++)
            {
                var move = movements[i];
                var betaMove = betaMovements[i];
                Near(betaMove.Demand, move.Demand, tolerance, sample, move.Name + " 보정수요");
                Near(betaMove.Capacity, move.Capacity, tolerance, sample, move.Name + " 용량");
                Near(betaMove.UniformDelay, move.UniformDelay, tolerance, sample, move.Name + " 균일지체");
                var betaDelay = i < movements.Count - 1 || queue == 0 ? move.UniformDelay + overCapacity :
                    x >= 1 ? move.UniformDelay + queueDelay :
                    queueShare * (cycle - move.EffectiveGreen) / 2 + (1 - queueShare) * move.UniformDelay + queueDelay;
                Near(betaMove.AccessDelay ?? double.NaN, betaDelay, tolerance, sample, move.Name + " 베타 접근지체");
            }
            Near(beta.Delay, betaMovements.Sum(move => move.Demand * move.AccessDelay!.Value) / demand,
                tolerance, sample, "베타 차로 평균접근지체");
        }
    }

    private static double ReproduceDelay(double cycle, double green, double capacity, double demand, double queue)
    {
        const double analysisHours = .25;
        const double basicDelay = 4;
        var initialQueueHours = queue / capacity;
        var excessRatio = demand / capacity - 1;
        if (queue == 0)
            return basicDelay + 1800 * analysisHours * Math.Max(0, excessRatio);

        var queueFraction = demand >= capacity ? 1 : Math.Min(1, queue / (capacity - demand) / analysisHours);
        var queueDelay = 1800 * (initialQueueHours * queueFraction +
            Math.Max(0, initialQueueHours + excessRatio * analysisHours));
        if (demand >= capacity) return basicDelay + queueDelay;
        return queueFraction * (cycle - green) / 2 + (1 - queueFraction) * basicDelay + queueDelay;
    }

    private static void Near(double actual, double expected, double tolerance, string sample, string metric)
    {
        if (!double.IsFinite(actual) || Math.Abs(actual - expected) > tolerance)
            throw new InvalidOperationException($"{sample} {metric}: {actual:G17} / {expected:G17}");
    }
}
