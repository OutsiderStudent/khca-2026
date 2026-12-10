using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalMultileg(string[] args)
    {
        var fiveLegFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "FiveLeg");
        RunSignalImportedMultileg(fiveLegFolder, args);
        var (fiveLegDraft, six) = RunSignalFiveLegDraft(fiveLegFolder, args);
        RunSignalBranchExchange(fiveLegFolder, fiveLegDraft, six, args);
        RunSignalSixLegChecks(fiveLegFolder, fiveLegDraft, six, args);
    }
    private static void RunSignalImportedMultileg(string fiveLegFolder, string[] args)
    {
        var phaseInputFixtures = new[] { ("multileg", "FiveLeg"), ("cardinal", "Cardinal") }.SelectMany(source =>
            File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalTiming", $"khcs-{source.Item1}-phase-inputs.csv")).Skip(1)
                .Select(line => (Folder: source.Item2, Values: line.Split(','))));
        foreach (var cases in phaseInputFixtures.GroupBy(row => (row.Folder, File: row.Values[0], Rule: row.Values[1]), row => row.Values))
        {
            var optimizationInput = SignalFiles.Read(Path.Combine(AppContext.BaseDirectory, "Fixtures", cases.Key.Folder, cases.Key.File));
            SignalKhcsMinimumGreenOptions options = cases.Key.Rule switch
            {
                "recorded" => new(),
                "estimated" => new(UseCrossingDistance: true),
                "measured" => new(UseCrossingDistance: true, PedestrianStartup: 6.5, WalkingSpeed: 1.2, VehicleMinimum: 12,
                    CrossingDistances: new Dictionary<SignalDirection, double> { [optimizationInput.Approaches[0].Direction] = 24.5 }),
                _ => throw new InvalidDataException(cases.Key.Rule),
            };
            var actualPhases = SignalAnalysis.PrepareKhcsFixedCycle(optimizationInput, options);
            foreach (var (expected, actual) in cases.Zip(actualPhases))
            {
                var label = $"{cases.Key.File} {cases.Key.Rule} {expected[2]}현시";
                Near(actual.CriticalFlowRatio, double.Parse(expected[3], System.Globalization.CultureInfo.InvariantCulture), 1e-12, label + " KHCS 교통량비");
                Near(actual.MinimumGreen, double.Parse(expected[4], System.Globalization.CultureInfo.InvariantCulture), 1e-9, label + " KHCS 최소녹색");
            }
            Check(actualPhases.Count == cases.Count(), cases.Key.File + " KHCS 현시 수");
        }

        SignalSurveyChecks.Verify();
        SignalInputLimitChecks.Verify();
        SignalCrosswalkTimingChecks.Verify();
        SignalMultilegTimingChecks.Verify();
        SignalMultilegProtectedChecks.Verify();
        SignalUTurnTimingChecks.Verify();
        SignalThreeMovementChecks.Verify();
        SignalPermissiveUTurnChecks.Verify();
        var adjacentSharedUTurnFixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal", "SharedUTurnAdjacent");
        var adjacentBetaMovements = File.ReadLines(Path.Combine(adjacentSharedUTurnFixtures, "beta-movements.csv")).Skip(1).Select(line => line.Split(',')).ToArray();
        var adjacentBetaSummary = File.ReadLines(Path.Combine(adjacentSharedUTurnFixtures, "beta-summary.csv")).Skip(1).Select(line => line.Split(',')).ToArray();
        var adjacentBetaAllocation = File.ReadLines(Path.Combine(adjacentSharedUTurnFixtures, "beta-lane-allocation.csv")).Skip(1).Select(line => line.Split(',')).ToArray();
        var adjacentSharedUTurnOutput = Directory.CreateTempSubdirectory("khca26-uturn-adjacent-");
        try
        {
            foreach (var (file, exclusiveWidth) in new[] { ("narrower-left", 2.75), ("same-width", 3.0), ("wider-left", 3.5) })
            {
                var source = SignalFiles.Read(Path.Combine(adjacentSharedUTurnFixtures, file + ".khcs"));
                var eastApproach = source.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Check(eastApproach.Lanes.Select(lane => lane.Turns).SequenceEqual(new[]
                {
                    SignalTurn.UTurn | SignalTurn.Left, SignalTurn.Left, SignalTurn.Through,
                }), file + " KHCS 유·좌 공용과 별도 좌회전 전용 차로");
                Near(eastApproach.Lanes[1].Width, exclusiveWidth, 1e-9, file + " KHCS 좌회전 전용차로 폭");
                var manual = SignalAnalysis.Calculate(source);
                var eastResult = manual.Approaches.Single(approach => approach.Direction == eastApproach.Direction);
                var mixed = eastResult.Groups.Single(group => group.Turns == (SignalTurn.UTurn | SignalTurn.Left));
                var shared = mixed.SharedUTurn!;
                const double cycle = 123, left = 195, uTurn = 78, sharedLeftFlow = 2200 / 1.08, uTurnFlow = 2200 / 1.5;
                var exclusiveFlow = 2200 * Math.Min(1, 1 - .35 * (3 - exclusiveWidth)) / 1.05;
                const double block = 2 * 3600 / cycle;
                // Solve the quadratic from Eq. 8-27 and Eq. 8-34 independently of the engine's iteration.
                var a = 1 / sharedLeftFlow + 1 / exclusiveFlow;
                var b = uTurn / uTurnFlow - left / exclusiveFlow;
                var c = -uTurn * block / uTurnFlow;
                var share = (-b + Math.Sqrt(b * b - 4 * a * c)) / (2 * a);
                Near(shared.Left.Demand, share, 1e-9, file + " 편람식 공용차로 좌회전 수요");
                Near(shared.UTurn.Demand, uTurn, 1e-9, file + " 유턴 교통량 보존");
                Near(mixed.Demand, left + uTurn, 1e-9, file + " 차로군 교통량 보존");
                var directions = eastResult.Directions!;
                Near(directions.Single(turn => turn.Turn == SignalTurn.Left).Demand, left, 1e-9, file + " 좌회전 방향 수요 합산");
                Near(directions.Sum(turn => turn.Demand * turn.Delay.GetValueOrDefault()) / eastResult.Demand,
                    eastResult.Delay!.Value, 1e-9, file + " 방향별 지체와 접근로 지체 일치");
                Near(eastResult.Volume, eastApproach.Left.Total + eastApproach.UTurn.Total + eastApproach.Through.Total,
                    1e-9, file + " 관측 교통량 보존");
                var pedestrianFlow = Math.Min(uTurn * 99 / cycle, Math.Min(uTurnFlow * 15.7 / cycle, uTurn * block / share));
                var protectedUTurn = uTurn - pedestrianFlow;
                var protectedCapacity = (share + protectedUTurn) / (share / sharedLeftFlow + protectedUTurn / uTurnFlow) * 16.7 / cycle;
                var expectedCapacity = pedestrianFlow + protectedCapacity + exclusiveFlow * 16.7 / cycle;
                Near(mixed.Capacity, expectedCapacity, 1e-9, file + " 부록 C.2 차로군 용량");
                var ratio = (left + uTurn) / expectedCapacity;
                var difference = ratio - 1;
                var variation = 1 - .91 * Math.Pow(Math.Min(1, ratio), 2.68);
                Near(mixed.IncrementalDelay, 225 * (difference + Math.Sqrt(difference * difference +
                    8 * variation * ratio / (expectedCapacity * .25))), 1e-9, file + " 공용·전용 두 차로 차로군 증분지체");
                var project = Path.Combine(adjacentSharedUTurnOutput.FullName, file + ".khcm26");
                var exchange = Path.ChangeExtension(project, ".khcs");
                SignalFiles.Write(project, source);
                SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
                foreach (var path in new[] { project, exchange })
                {
                    var reopened = SignalFiles.Read(path);
                    var compared = reopened.Approaches.Single(approach => approach.Direction == eastApproach.Direction);
                    Check(eastApproach.Lanes.SequenceEqual(compared.Lanes) && eastApproach.Left == compared.Left && eastApproach.UTurn == compared.UTurn &&
                        eastApproach.Through == compared.Through && eastApproach.UTurnTiming == compared.UTurnTiming,
                        file + " 유·좌·좌회전 차로와 교통량·유턴 설정 보존");
                    Check(source.Stages.Count == reopened.Stages.Count && source.Stages.Zip(reopened.Stages).All(pair =>
                        (pair.First.Green, pair.First.Yellow, pair.First.AllRed, pair.First.For(eastApproach.Direction)) ==
                        (pair.Second.Green, pair.Second.Yellow, pair.Second.AllRed, pair.Second.For(eastApproach.Direction))),
                        file + " 현시 시간과 허용 이동 보존");
                    Near(SignalAnalysis.Calculate(reopened).Delay, manual.Delay!.Value, 1e-9, file + " 편람 프로젝트 재열기 지체");
                    VerifyAdjacentBeta(file, reopened);
                }
                VerifyAdjacentBeta(file, source);

                if (file != "same-width") continue;
                SignalApproachResult TurnCase(SignalApproach configured) => SignalAnalysis.Calculate(source with
                {
                    Approaches = source.Approaches.Select(approach => approach.Direction == configured.Direction ? configured : approach).ToArray(),
                }).Approaches.Single(approach => approach.Direction == configured.Direction);
                var greenOnly = TurnCase(eastApproach with { UTurnTiming = null });
                var greenShare = -b / a;
                var greenCapacity = (greenShare + uTurn) / (greenShare / sharedLeftFlow + uTurn / uTurnFlow) * 16.7 / cycle;
                Near(greenOnly.Groups.Single(group => group.Turns.HasFlag(SignalTurn.UTurn)).Capacity,
                    greenCapacity + exclusiveFlow * 16.7 / cycle, 1e-9, "보호 좌회전 녹색에서만 유턴하는 두 차로 용량");
                var noUTurn = TurnCase(eastApproach with { UTurn = new() });
                Near(noUTurn.Groups.Single(group => group.Turns == SignalTurn.Left).Capacity,
                    (sharedLeftFlow + exclusiveFlow) * 16.7 / cycle, 1e-9, "유턴 수요 0인 좌회전 차로군 용량");
                var allLeftOnExclusive = TurnCase(eastApproach with { UTurnTiming = null, Left = new SignalVolume(60) });
                Check(allLeftOnExclusive.Groups.Any(group => group.Turns == SignalTurn.UTurn && group.Lanes.SequenceEqual(new[] { 1 })) &&
                    allLeftOnExclusive.Groups.Any(group => group.Turns == SignalTurn.Left && group.Lanes.SequenceEqual(new[] { 2 })),
                    "유턴 부하로 공용차로의 좌회전 배분이 0일 때 차로군 분리");
            }
            foreach (var expected in adjacentBetaSummary.Where(row => row[0].StartsWith("zero-", StringComparison.Ordinal) ||
                row[0].StartsWith("arrival-", StringComparison.Ordinal) || row[0].StartsWith("aux-", StringComparison.Ordinal) ||
                row[0].StartsWith("protected-", StringComparison.Ordinal) || row[0].StartsWith("reclassified-", StringComparison.Ordinal) ||
                row[0].StartsWith("zone-edge-", StringComparison.Ordinal) || row[0].StartsWith("no-block-", StringComparison.Ordinal) ||
                row[0].StartsWith("adjacent-shared-", StringComparison.Ordinal) || row[0].StartsWith("adjacent-bay-", StringComparison.Ordinal) ||
                row[0].StartsWith("adjacent-concurrent-", StringComparison.Ordinal) || row[0].StartsWith("adjacent-phase-", StringComparison.Ordinal) ||
                row[0].StartsWith("adjacent-zero-", StringComparison.Ordinal) || row[0].StartsWith("adjacent-latent-", StringComparison.Ordinal) ||
                row[0].StartsWith("adjacent-noblock-", StringComparison.Ordinal)))
            {
                var file = Path.GetFileNameWithoutExtension(expected[0]);
                var source = SignalFiles.Read(Path.Combine(adjacentSharedUTurnFixtures, expected[0]));
                VerifyAdjacentBeta(file, source);
                var project = Path.Combine(adjacentSharedUTurnOutput.FullName, file + ".khcm26");
                var exchange = Path.ChangeExtension(project, ".khcs");
                SignalFiles.Write(project, source);
                var reopened = SignalFiles.Read(project);
                VerifyAdjacentBeta(file, reopened);
                SignalFiles.WriteOfficial(exchange, reopened);
                VerifyAdjacentBeta(file, SignalFiles.Read(exchange));
                File.Delete(project);
                File.Delete(exchange);
            }
            VerifyManualAdjacentShared();
        }
        finally { adjacentSharedUTurnOutput.Delete(recursive: true); }

        void VerifyManualAdjacentShared()
        {
            const SignalDirection east = SignalDirection.Eastbound;
            var source = SignalFiles.Read(Path.Combine(adjacentSharedUTurnFixtures, "adjacent-shared-left-195.khcs"));
            var simultaneous = source.Stages.Select(stage => stage with
            {
                Permissions = stage.Permissions.Where(permission => permission.Direction != east || permission.Turns.HasFlag(SignalTurn.Left))
                    .Select(permission => permission.Direction == east ? permission with { Turns = permission.Turns | SignalTurn.Through } : permission)
                    .ToArray(),
            }).ToArray();
            // Independent closed-form solution of the equivalent workload equations, followed by tables 8-38, 8-39 and Appendix C.2.
            var cases = new[]
            {
                (Left: 60d, Through: 340d, Mark: SignalTurn.Through, Queue: new[] {0d, 0, 0}, Arrival: (double?)null, Auxiliary: 0d, AuxiliaryDemand: 0d,
                    InnerLeft: 60d, OuterThrough: 170d, Capacity: 916.5772955124341, Delay: 51.9558413844605,
                    TurnDelay: 33.86438998036906, LeftDelay: 51.09270803143279, ThroughDelay: 56.25855082769813, Incremental: 3.5629455468927125, QueueDelay: 0d),
                (Left: 195d, Through: 340d, Mark: SignalTurn.Left | SignalTurn.Through, Queue: new[] {0d, 0, 0}, Arrival: (double?)null, Auxiliary: 0d, AuxiliaryDemand: 0d,
                    InnerLeft: 129.70560804763647, OuterThrough: 204.27955577499085, Capacity: 880.0629730244011, Delay: 57.74382033572272,
                    TurnDelay: 48.24788136136956, LeftDelay: 58.81786281641972, ThroughDelay: 59.30630550120398, Incremental: 8.670887848495568, QueueDelay: 0d),
                (Left: 195d, Through: 0d, Mark: SignalTurn.Left, Queue: new[] {0d, 0, 0}, Arrival: (double?)null, Auxiliary: 0d, AuxiliaryDemand: 0d,
                    InnerLeft: 80.92845044348346, OuterThrough: 0d, Capacity: 895.2359697099837, Delay: 48.44940646848233,
                    TurnDelay: 36.68791557154274, LeftDelay: 53.154002827258175, ThroughDelay: 0d, Incremental: 4.805407992322605, QueueDelay: 0d),
                (Left: 195d, Through: 30d, Mark: SignalTurn.Left, Queue: new[] {0d, 0, 0}, Arrival: (double?)null, Auxiliary: 0d, AuxiliaryDemand: 0d,
                    InnerLeft: 80.92845044348346, OuterThrough: 30d, Capacity: 895.2359697099837, Delay: 48.272681043040585,
                    TurnDelay: 36.62830256283051, LeftDelay: 53.09438981854594, ThroughDelay: 47.2069580508019, Incremental: 4.745794983610377, QueueDelay: 0d),
                (Left: 195d, Through: 340d, Mark: SignalTurn.Left | SignalTurn.Through, Queue: new[] {4d, 2, 3}, Arrival: (double?)0.65, Auxiliary: 0d, AuxiliaryDemand: 0d,
                    InnerLeft: 129.70560804763647, OuterThrough: 204.27955577499085, Capacity: 880.0629730244011, Delay: 29.8228400635409,
                    TurnDelay: 27.3701778771551, LeftDelay: 30.100249531534768, ThroughDelay: 30.22640713495057, Incremental: 8.670887848495568, QueueDelay: 2.4813617690371084),
                (Left: 60d, Through: 340d, Mark: SignalTurn.Through, Queue: new[] {0d, 0, 0}, Arrival: (double?)null, Auxiliary: 7d, AuxiliaryDemand: 13.317073170731703,
                    InnerLeft: 60d, OuterThrough: 170d, Capacity: 946.8027835372447, Delay: 51.71758136630909,
                    TurnDelay: 32.63434377445867, LeftDelay: 50.2341754177005, ThroughDelay: 56.357278098899826, Incremental: 2.8431225449156052, QueueDelay: 0d),
                (Left: 195d, Through: 340d, Mark: SignalTurn.Left | SignalTurn.Through, Queue: new[] {4d, 2, 3}, Arrival: (double?)0.65, Auxiliary: 21d, AuxiliaryDemand: 0d,
                    InnerLeft: 152.69723115637478, OuterThrough: 192.20895364290323, Capacity: 919.4899320355248, Delay: 28.31805082961208,
                    TurnDelay: 23.828503489789398, LeftDelay: 28.90611177825281, ThroughDelay: 29.010735557615686, Incremental: 7.740614617155455, QueueDelay: 2.0694470757190837),
            };
            foreach (var item in cases)
            {
                var scenario = source with
                {
                    Stages = simultaneous,
                    Approaches = source.Approaches.Select(approach => approach.Direction != east ? approach : approach with
                    {
                        Left = new SignalVolume(item.Left), Through = new SignalVolume(item.Through), GreenArrival = item.Arrival,
                        UTurnTiming = approach.UTurnTiming! with { AuxiliaryMetres = item.Auxiliary },
                        Lanes = approach.Lanes.Select((lane, index) => lane with { Queue = item.Queue[index] }).ToArray(),
                    }).ToArray(),
                };
                var project = Path.Combine(adjacentSharedUTurnOutput.FullName, "manual-adjacent.khcm26");
                var exchange = Path.ChangeExtension(project, ".khcs");
                SignalFiles.Write(project, scenario);
                SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
                foreach (var reopened in new[] { scenario, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    var result = SignalAnalysis.Calculate(reopened).Approaches.Single(approach => approach.Direction == east);
                    var allocation = result.LaneAllocation!;
                    Check(allocation[1].Turns == item.Mark, "편람 인접 공용차로의 실질 이용");
                    Near(allocation[0].Left, item.InnerLeft, 1e-9, "편람 인접 공용차로 안쪽 좌회전 배분");
                    Near(allocation[2].Through, item.OuterThrough, 1e-9, "편람 인접 공용차로 바깥쪽 직진 배분");
                    Near(result.Capacity, item.Capacity, 1e-9, "편람 인접 공용차로 접근로 용량");
                    Near(result.Delay, item.Delay, 1e-9, "편람 인접 공용차로 접근로 지체");
                    var group = result.Groups.Single(group => group.Turns.HasFlag(SignalTurn.UTurn));
                    if (item.Auxiliary > 0)
                    {
                        Near(reopened.Approaches.Single(approach => approach.Direction == east).UTurnTiming?.AuxiliaryMetres,
                            item.Auxiliary, 1e-9, "편람 인접 공용차로 부가차로 길이 보존");
                        Near(group.UTurnMovements![1].Demand, item.AuxiliaryDemand, 1e-9, "편람 인접 공용차로 부가차로 수요");
                    }
                    Near(group.IncrementalDelay, item.Incremental, 1e-9, "편람 인접 공용차로 차로군 증분지체");
                    Near(group.QueueDelay, item.QueueDelay, 1e-9, "편람 인접 공용차로 초기대기 지체");
                    var directions = result.Directions!;
                    Near(directions.Single(direction => direction.Turn == SignalTurn.UTurn).Delay, item.TurnDelay, 1e-9, "편람 인접 차로 유턴 지체");
                    Near(directions.Single(direction => direction.Turn == SignalTurn.Left).Delay, item.LeftDelay, 1e-9, "편람 인접 차로 좌회전 지체");
                    Near(directions.Single(direction => direction.Turn == SignalTurn.Through).Delay, item.ThroughDelay, 1e-9, "편람 인접 차로 직진 지체");
                }
            }
            // Independent equal-workload solution for zero U-turns, and Appendix C.1 for an unblocked U-turn lane.
            var zeroCases = new[]
            {
                (Left: 195d, Through: 340d, UTurn: 0d, Queues: new[] { 0d, 0, 0 }, Arrival: (double?)null, Bay: 0d,
                    Mark: SignalTurn.Left, InnerLeft: 169.70404984423675, OuterThrough: 183.2803738317757,
                    Capacity: 871.9104053515675, Delay: (double?)57.23361154353242, UTurnDelay: 0d, ThroughDelay: 57.23361154353242, QueueDelay: 0d),
                (Left: 0d, Through: 340d, UTurn: 78d, Queues: new[] { 3d, 1, 0 }, Arrival: (double?)0.65, Bay: 7d,
                    Mark: SignalTurn.UTurn, InnerLeft: 0d, OuterThrough: 170d,
                    Capacity: 983.739837398374, Delay: (double?)27.324443971620664, UTurnDelay: 30.728033486371228, ThroughDelay: 26.543620494707298,
                    QueueDelay: 0.543966000776632),
                (Left: 0d, Through: 0d, UTurn: 0d, Queues: new[] { 0d, 0, 0 }, Arrival: (double?)null, Bay: 0d,
                    Mark: SignalTurn.Left, InnerLeft: 0d, OuterThrough: 0d,
                    Capacity: 873.9716952725082, Delay: (double?)null, UTurnDelay: 0d, ThroughDelay: 0d, QueueDelay: 0d),
            };
            foreach (var item in zeroCases)
            {
                var scenario = source with
                {
                    Stages = simultaneous,
                    Approaches = source.Approaches.Select(approach => approach.Direction != east ? approach : approach with
                    {
                        Left = new SignalVolume(item.Left), Through = new SignalVolume(item.Through), UTurn = new SignalVolume(item.UTurn),
                        GreenArrival = item.Arrival, UTurnTiming = approach.UTurnTiming! with { AuxiliaryMetres = item.Bay },
                        Lanes = approach.Lanes.Select((lane, index) => lane with { Queue = item.Queues[index] }).ToArray(),
                    }).ToArray(),
                };
                var project = Path.Combine(adjacentSharedUTurnOutput.FullName, "manual-adjacent-zero.khcm26");
                var exchange = Path.ChangeExtension(project, ".khcs");
                SignalFiles.Write(project, scenario);
                SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
                foreach (var reopened in new[] { scenario, SignalFiles.Read(project), SignalFiles.Read(exchange) })
                {
                    var result = SignalAnalysis.Calculate(reopened).Approaches.Single(approach => approach.Direction == east);
                    Check(result.LaneAllocation![0].Turns == item.Mark, "편람 무수요 접근로 안쪽 차로 이용");
                    Near(result.LaneAllocation[0].Left, item.InnerLeft, 1e-9, "편람 무수요 접근로 안쪽 좌회전 배분");
                    Near(result.LaneAllocation[2].Through, item.OuterThrough, 1e-9, "편람 무수요 접근로 바깥쪽 직진 배분");
                    Near(result.Capacity, item.Capacity, 1e-9, "편람 무수요 접근로 용량");
                    if (item.Delay is double expectedDelay)
                        Near(result.Delay, expectedDelay, 1e-9, "편람 무수요 접근로 지체");
                    else
                        Check(result.Delay is null && result.Los is null, "편람 교통량이 0인 접근로 지체와 서비스수준");
                    Near(result.Directions!.Single(d => d.Turn == SignalTurn.UTurn).Delay, item.UTurnDelay, 1e-9, "편람 무수요 접근로 유턴 지체");
                    Near(result.Directions!.Single(d => d.Turn == SignalTurn.Through).Delay, item.ThroughDelay, 1e-9, "편람 무수요 접근로 직진 지체");
                    Near(result.Groups.Single(group => group.Lanes.Contains(1)).QueueDelay, item.QueueDelay, 1e-9, "편람 무수요 접근로 초기대기 지체");
                }
            }
        }

        void VerifyAdjacentBeta(string file, SignalInput scenario)
        {
            var beta = SignalAnalysis.CalculateKhcsBetaComparison(scenario);
            var expected = adjacentBetaSummary.Single(row => row[0] == file + ".khcs");
            double Raw(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
            Near(beta.Delay, Raw(expected[1]), 1e-9, file + " 베타 교차로 지체");
            Check(beta.Los == expected[2], file + " 베타 교차로 LOS");
            var betaEast = beta.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
            if (file.StartsWith("protected-", StringComparison.Ordinal) || file.Contains("-protected-", StringComparison.Ordinal))
                Check(scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).UTurnTiming is null,
                    file + " 보호 좌회전 녹색 단독 유턴 보존");
            var zoneEdge = file.StartsWith("zone-edge-", StringComparison.Ordinal);
            var noBlock = file.StartsWith("no-block-", StringComparison.Ordinal);
            var auxiliaryReform = file.StartsWith("aux-reform-", StringComparison.Ordinal);
            var adjacentBay = file.StartsWith("adjacent-bay-", StringComparison.Ordinal);
            var adjacentConcurrent = file.StartsWith("adjacent-concurrent-", StringComparison.Ordinal);
            var adjacentPhase = file.StartsWith("adjacent-phase-", StringComparison.Ordinal);
            var adjacentZero = file.StartsWith("adjacent-zero-", StringComparison.Ordinal);
            var adjacentNoBlock = file.StartsWith("adjacent-noblock-", StringComparison.Ordinal);
            var adjacentReclassified = adjacentNoBlock || file.StartsWith("adjacent-latent-", StringComparison.Ordinal);
            var adjacentShared = adjacentReclassified || adjacentBay || adjacentConcurrent || adjacentPhase || adjacentZero || file.StartsWith("adjacent-shared-", StringComparison.Ordinal);
            var adjacentSharedQueue = adjacentShared && file.Contains("-queue-", StringComparison.Ordinal);
            if (adjacentNoBlock)
            {
                var fields = file.Split('-');
                var east = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Near(scenario.StartupLoss, .3, 1e-9, file + " 출발손실 보존");
                Near(scenario.Extension, Raw(fields[Array.IndexOf(fields, "extension") + 1]), 1e-9, file + " 진행연장 보존");
                Near(east.UTurnTiming?.ZoneMetres, Raw(fields[2]), 1e-9, file + " 유턴 구간 길이 보존");
            }
            if (adjacentConcurrent)
            {
                const SignalDirection east = SignalDirection.Eastbound;
                const SignalTurn leftThrough = SignalTurn.Left | SignalTurn.Through;
                Check(scenario.Stages.Count(stage => (stage.For(east) & leftThrough) == leftThrough) == 1 &&
                    scenario.Stages.Count(stage => (stage.For(east) & leftThrough) != 0) == 1,
                    file + " 좌·직 동시현시 보존");
            }
            if (zoneEdge || (file.StartsWith("reclassified-dual-", StringComparison.Ordinal) && file.Contains("-zone-", StringComparison.Ordinal)))
            {
                var inputs = file.Split('-');
                var east = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Near(east.UTurnTiming?.ZoneMetres, Raw(inputs[4]), 1e-9, file + " 유턴 구간 길이 보존");
                Near(east.Lanes[0].Queue, zoneEdge ? 0 : Raw(inputs[6]), 1e-9, file + " 공용차로 초기대기 보존");
                Near(east.Lanes[1].Queue, zoneEdge ? 0 : Raw(inputs[7]), 1e-9, file + " 좌회전 전용차로 초기대기 보존");
            }
            if (noBlock)
            {
                var fields = file.Split('-');
                var east = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                var extension = Raw(fields[4]);
                Near(scenario.StartupLoss, .3, 1e-9, file + " 출발손실 보존");
                Near(scenario.Extension, extension, 1e-9, file + " 진행연장 보존");
                Near(east.UTurnTiming?.ZoneMetres, 35, 1e-9, file + " 유턴 구간 길이 보존");
                Near(east.Lanes[0].Queue, fields.Length > 5 ? Raw(fields[6]) : 0, 1e-9, file + " 공용차로 초기대기 보존");
                if (extension >= 9)
                {
                    try
                    {
                        _ = SignalAnalysis.Calculate(scenario);
                        Check(false, file + " 편람 분석의 유효녹색 검사가 누락됨");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("두 유턴 녹색", StringComparison.Ordinal)) { }
                }
            }
            if (auxiliaryReform && file.Contains("-queue-", StringComparison.Ordinal))
            {
                var fields = file.Split('-');
                var east = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                Near(east.Lanes[0].Queue, Raw(fields[6]), 1e-9, file + " 공용차로 초기대기 보존");
                Near(east.Lanes[1].Queue, Raw(fields[7]), 1e-9, file + " 좌회전 전용차로 초기대기 보존");
            }
            if (adjacentSharedQueue)
            {
                var fields = file.Split('-');
                var east = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                var firstQueue = Array.IndexOf(fields, "queue") + 1;
                for (var lane = 0; lane < east.Lanes.Count; lane++)
                    Near(east.Lanes[lane].Queue, Raw(fields[firstQueue + lane]), 1e-9, file + " 차로별 초기대기 보존");
                foreach (var group in betaEast.Groups)
                {
                    var movement = group.Turns switch
                    {
                        SignalTurn.Through => "ThroughOnly",
                        SignalTurn.UTurn => "UTurnOnly",
                        SignalTurn.Left => "LeftOnly",
                        SignalTurn.Left | SignalTurn.Through => "LeftThrough",
                        _ => group.Turns.HasFlag(SignalTurn.Through) ? "UTurnLeftThrough" : "UTurnLeft",
                    };
                    var queueReference = adjacentBetaAllocation.Single(row => row[0] == file + ".khcs" &&
                        row[1] == "LaneGroupQueueDelay" && row[2] == movement);
                    Near(group.QueueDelay, Raw(queueReference[3]), 1e-9, file + " 베타 차로군 초기대기 지체");
                }
            }
            if (expected[7].Length > 0)
            {
                var inputEast = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                var arrival = file[(file.IndexOf("arrival-", StringComparison.Ordinal) + "arrival-".Length)..].Split('-')[0];
                Near(inputEast.GreenArrival, Raw(arrival), 1e-9, file + " KHCS 도착률 보존");
                var directions = betaEast.Directions!;
                Near(directions.Single(result => result.Turn == SignalTurn.Left).ProgressionFactor, Raw(expected[7]), 1e-9, file + " 좌회전 연동보정계수");
                Near(directions.Single(result => result.Turn == SignalTurn.UTurn).ProgressionFactor,
                    Raw(expected[9].Length > 0 ? expected[9] : expected[7]), 1e-9, file + " 유턴 연동보정계수");
                Near(directions.Single(result => result.Turn == SignalTurn.Through).ProgressionFactor, Raw(expected[8]), 1e-9, file + " 직진 연동보정계수");
            }
            var turningGroups = betaEast.Groups.Where(group => adjacentShared || group.Turns != SignalTurn.Through).ToArray();
            SignalTurn ExpectedLaneUse(int lane)
            {
                var effective = adjacentBetaAllocation.SingleOrDefault(row => row[0] == file + ".khcs" &&
                    row[1] == "EffectiveLaneTypes" && row[2] == lane.ToString());
                return effective?[3] switch
                {
                    null when adjacentZero => SignalTurn.None,
                    "유" => SignalTurn.UTurn,
                    "유·좌" => SignalTurn.UTurn | SignalTurn.Left,
                    "좌" => SignalTurn.Left,
                    "좌·직" => SignalTurn.Left | SignalTurn.Through,
                    "직" => SignalTurn.Through,
                    _ => throw new InvalidDataException(file + " 베타 실질 차로 이용 자료 누락"),
                };
            }
            int[] ExpectedGroupLanes(SignalTurn turns) =>
                Enumerable.Range(1, 3).Where(lane => (ExpectedLaneUse(lane) & turns) != 0).ToArray();
            var expectedTurns = expected[5] switch
            {
                "Shared" => SignalTurn.UTurn | SignalTurn.Left,
                "LeftThrough" => SignalTurn.Left | SignalTurn.Through,
                "SharedThrough" => SignalTurn.UTurn | SignalTurn.Left | SignalTurn.Through,
                _ => Enum.Parse<SignalTurn>(expected[5]),
            };
            var separateTurns = expected[13].Length > 0;
            var threeGroups = adjacentConcurrent && expectedTurns == SignalTurn.UTurn || adjacentReclassified && expected[17].Length > 0;
            Check(turningGroups.Length == (threeGroups ? 3 : separateTurns ? 2 : expectedTurns == SignalTurn.None ? 0 : 1), file + " 베타 회전 차로군 수");
            var betaLeft = turningGroups.SingleOrDefault(group => group.Turns == expectedTurns);
            Check((betaLeft?.Turns ?? SignalTurn.None) == expectedTurns, file + " 베타 유·좌 차로군 분류");
            if (betaLeft is not null)
            {
                var uTurnOnlyWithAuxiliary = auxiliaryReform && adjacentBetaAllocation.Any(row =>
                    row[0] == file + ".khcs" && row[1] == "EffectiveLaneTypes" && row[2] == "1" && row[3] == "유");
                int[] expectedLanes = adjacentZero || adjacentReclassified ? ExpectedGroupLanes(expectedTurns) :
                    adjacentShared ? (separateTurns ? [1] : [1, 2, 3]) :
                    expectedTurns == SignalTurn.UTurn ? [1] : uTurnOnlyWithAuxiliary ? [2] : [1, 2];
                Check(betaLeft.Lanes.SequenceEqual(expectedLanes), file + " 베타 유·좌 차로군 번호");
                Near(betaLeft.Capacity, Raw(expected[3]), 1e-9, file + " 베타 회전 차로군 용량");
                Near(betaLeft.IncrementalDelay, Raw(expected[4]), 1e-9, file + " 베타 회전 차로군 증분지체");
                Near(betaLeft.Demand, Raw(expected[6]), 1e-9, file + " 베타 회전 차로군 수요");
            }
            if (separateTurns)
            {
                var secondTurns = expected[13] == "LeftThrough" ? SignalTurn.Left | SignalTurn.Through : Enum.Parse<SignalTurn>(expected[13]);
                var second = turningGroups.Single(group => group.Turns == secondTurns);
                int[] expectedLanes = adjacentZero || adjacentReclassified ? ExpectedGroupLanes(second.Turns) : adjacentShared && !threeGroups ? [2, 3] : [2];
                Check(second.Lanes.SequenceEqual(expectedLanes), file + " 베타 분리 차로군 번호");
                Near(second.Demand, Raw(expected[14]), 1e-9, file + " 별도 차로군 수요");
                Near(second.Capacity, Raw(expected[15]), 1e-9, file + " 별도 차로군 용량");
                Near(second.IncrementalDelay, Raw(expected[16]), 1e-9, file + " 별도 차로군 증분지체");
            }
            if (threeGroups)
            {
                var straight = turningGroups.Single(group => group.Turns == SignalTurn.Through);
                Check(straight.Lanes.SequenceEqual(new[] { 3 }), file + " 베타 직진 전용 차로군 번호");
                var incremental = adjacentBetaAllocation.Single(row => row[0] == file + ".khcs" &&
                    row[1] == "LaneGroupIncrementalDelay" && row[2] == "ThroughOnly");
                Near(straight.IncrementalDelay, Raw(incremental[3]), 1e-9, file + " 베타 직진 전용 차로군 증분지체");
                if (adjacentReclassified)
                {
                    Near(straight.Demand, Raw(expected[18]), 1e-9, file + " 베타 직진 전용 차로군 수요");
                    Near(straight.Capacity, Raw(expected[19]), 1e-9, file + " 베타 직진 전용 차로군 용량");
                }
            }
            var uTurnMovements = betaLeft?.UTurnMovements ?? betaEast.UngroupedUTurnMovements ?? [];
            var greenUTurn = uTurnMovements.Count > 0 ? uTurnMovements[^2] : null;
            if (expected[10].Length > 0)
            {
                var inputEast = scenario.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound);
                var fields = file.Split('-');
                var auxiliaryIndex = adjacentZero ? Array.IndexOf(fields, "bay") + 1 :
                    auxiliaryReform || adjacentBay || adjacentConcurrent || adjacentPhase ? 2 : 1;
                Near(inputEast.UTurnTiming?.AuxiliaryMetres, Raw(fields[auxiliaryIndex]),
                    1e-9, file + " 유턴 부가차로 길이 보존");
                var aux = uTurnMovements[1];
                Near(aux.Demand, Raw(expected[10]), 1e-9, file + " 유턴 부가차로 수요");
                Near(aux.Capacity, Raw(expected[11]), 1e-9, file + " 유턴 부가차로 용량");
                Near(aux.UniformDelay, Raw(expected[12]), 1e-9, file + " 유턴 부가차로 균일지체");
                greenUTurn = greenUTurn! with { Demand = greenUTurn!.Demand + aux.Demand, Capacity = greenUTurn.Capacity + aux.Capacity };
            }
            if (adjacentPhase)
            {
                foreach (var (code, movement) in new[] { ("UTOR", uTurnMovements[0]), ("UTOG", uTurnMovements[^2]) })
                {
                    double Timing(string measure) => Raw(adjacentBetaAllocation.Single(row => row[0] == file + ".khcs" &&
                        row[1] == measure && row[2] == code)[3]);
                    Near(movement.EffectiveGreen, Timing("MovementEffectiveGreen"), 1e-9, file + " 베타 이동류 유효녹색");
                    Near(movement.AnalysisCycle, Timing("MovementAnalysisCycle"), 1e-9, file + " 베타 이동류 분석주기");
                }
            }
            foreach (var reference in adjacentBetaMovements.Where(row => row[0] == file + ".khcs"))
            {
                var direction = SignalFiveLegGeometry.DirectionAt((int.Parse(reference[1]) - 1) * 3);
                var approach = beta.Approaches.Single(approach => approach.Direction == direction);
                var turn = reference[2] switch { "LTOG" => SignalTurn.Left, "THOG" => SignalTurn.Through, _ => SignalTurn.UTurn };
                var measured = approach.Direction != SignalDirection.Eastbound || uTurnMovements.Count == 0 ? null : reference[2] switch
                {
                    "UTOR" => uTurnMovements[0],
                    "UTOG" => greenUTurn,
                    "LTOG" => uTurnMovements[^1],
                    _ => null,
                };
                if (adjacentShared && approach.Direction == SignalDirection.Eastbound && turn == SignalTurn.Through)
                {
                    var straight = approach.Directions!.Single(result => result.Turn == SignalTurn.Through);
                    Near(straight.Demand, Raw(reference[3]), 1e-9, file + " 베타 직진 수요");
                    Near(straight.Capacity, Raw(reference[4]), 1e-9, file + " 베타 직진 용량");
                    Near(straight.Delay, Raw(reference[5]), 1e-9, file + " 베타 직진 지체");
                    continue;
                }
                var group = measured is null ? approach.Groups.SingleOrDefault(group => group.Turns == turn) : null;
                Check(measured is not null || group is not null, $"{file} {direction} {reference[2]} 베타 이동류 누락");
                Near(measured?.Demand ?? group!.Demand, Raw(reference[3]), 1e-9, file + " " + reference[2] + " 베타 이동류 수요");
                Near(measured?.Capacity ?? group!.Capacity, Raw(reference[4]), 1e-9, file + " " + reference[2] + " 베타 이동류 용량");
                Near(measured is not null ? measured.ControlDelay : group!.Delay, Raw(reference[5]), 1e-9, file + " " + reference[2] + " 베타 이동류 지체");
            }
            foreach (var lane in betaEast.LaneAllocation!)
            {
                var name = lane.Turns == SignalTurn.Through ? "THOG" : "LTOG";
                var reference = adjacentBetaAllocation.SingleOrDefault(row => row[0] == file + ".khcs" && row[1] == "LaneFlowsFinal" && row[2] == $"{lane.Lane}_{name}");
                if (adjacentShared)
                {
                    double Assigned(string movement)
                    {
                        var row = adjacentBetaAllocation.SingleOrDefault(row => row[0] == file + ".khcs" &&
                            row[1] == "LaneFlowsFinal" && row[2] == $"{lane.Lane}_{movement}");
                        return row is null ? 0 : Raw(row[3]);
                    }
                    Near(lane.Left, Assigned("LTOG"), 1e-9, file + " 베타 차로별 좌회전 배분");
                    Near(lane.Through, Assigned("THOG"), 1e-9, file + " 베타 차로별 직진 배분");
                }
                else
                    Near(lane.Through + lane.Left, reference is null ? 0 : Raw(reference[3]), 1e-9, file + " 베타 차로별 수요 배분");
                if (zoneEdge || noBlock || auxiliaryReform || adjacentShared || file.StartsWith("reclassified-dual-", StringComparison.Ordinal))
                    Check(lane.Turns == ExpectedLaneUse(lane.Lane), file + " 베타 실질 차로 이용");
            }
        }

        SignalVehicleClassChecks.Verify();
        SignalQueueChecks.Verify();
        SignalDrawingChecks.Verify();
        SignalDedicatedRightParityChecks.Verify(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal"));
        SignalPermissiveLeftBetaChecks.Verify(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal"));
        SignalSharedPermissiveChecks.Verify();
        SignalArrivalParityChecks.Verify(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal"));
        foreach (var (fixture, delay, demand) in new[] { ("embedded", 45.564612717827977, 2686d), ("beta-saved", 45.064545467171136, 2539d) })
        {
            var source = Path.Combine(fiveLegFolder, fixture + ".khcs");
            var input = SignalFiles.Read(source);
            var result = SignalAnalysis.Calculate(input);
            Check(input.FiveLegGeometry is { Legs.Count: 5 } geometry && geometry.HasRecordedBranchDemand(),
                $"{fixture} 사선 접근로와 분기 기종점");
            Check(result is { Cycle: 140, Los: "C", Approaches.Count: 5 }, $"{fixture} 주기 및 서비스수준");
            Near(result.Delay, delay, 1e-9, $"{fixture} 교차로 평균지체");
            Near(result.Approaches.Sum(approach => approach.Demand), demand, 1e-9, $"{fixture} 접근로 보정교통량 합계");
            var movementCount = CheckFiveLegMovements(result, Path.Combine(fiveLegFolder, fixture + ".csv"), fixture);
            if (args.Length == 1)
            {
                Directory.CreateDirectory(args[0]);
                var destination = Path.Combine(args[0], $"signal-five-leg-{fixture}.khcm26");
                SignalFiles.Write(destination, input);
                var reopened = SignalFiles.Read(destination);
                Check(reopened.FiveLegGeometry!.Movements.SequenceEqual(input.FiveLegGeometry!.Movements) &&
                    reopened.FiveLegGeometry.Phases.SequenceEqual(input.FiveLegGeometry.Phases), $"{fixture} 분기·현시 저장·재열기");
                Near(SignalAnalysis.Calculate(reopened).Delay, delay, 1e-9, $"{fixture} 재열기 평균지체");
            }
            Console.WriteLine($"제8장 5지교차로 {fixture} · 이동류 {movementCount}건 · 보정수요 {demand:N0} · {result.Delay:F8}초/대 · LOS {result.Los}");
        }

        var ordinaryOd = SignalFiles.Read(Path.Combine(fiveLegFolder, "five-ordinary-od.khcs"));
        Check(ordinaryOd.FiveLegGeometry!.HasRecordedDemand(ordinaryOd.Approaches) && !ordinaryOd.FiveLegGeometry.HasRecordedBranchDemand(),
            "별도 분기 수요가 없는 5지 기종점 기록을 반영할 수 있음");
        Near(SignalAnalysis.CalculateKhcsBetaComparison(ordinaryOd).Delay, 57.72925193852717, 1e-9, "5지 집계 교통량 지체");
        Near(SignalAnalysis.CalculateKhcsRecordedBranchComparison(ordinaryOd).Delay, 63.976416687185662, 1e-9, "5지 기종점 교통량 지체");
        var ordinaryTiming = SignalAnalysis.CompareKhcsFixedTiming(ordinaryOd, useRecordedBranches: true);
        Near(ordinaryTiming.Candidate?.Delay, 27.210866546601157, 1e-9, "5지 기종점 교통량 최적화 지체");
        var ordinaryExchange = Directory.CreateTempSubdirectory("khca-ordinary-od-");
        try
        {
            var edited = ordinaryOd with
            {
                Approaches = ordinaryOd.Approaches.Select((approach, i) => i == 0 ? approach with { Through = new(95, 3) } : approach).ToArray(),
            };
            foreach (var extension in new[] { "khcm26", "khcs" })
            {
                var path = Path.Combine(ordinaryExchange.FullName, "edited." + extension);
                if (extension == "khcs") SignalFiles.WriteOfficial(path, edited);
                else SignalFiles.Write(path, edited);
                var reopened = SignalFiles.Read(path);
                Check(reopened.Approaches[0].Through == new SignalVolume(95, 3) && reopened.FiveLegGeometry!.Movements.Contains(
                    new SignalFileMovement(1, 3, "T", true, 210, 6)), "집계 직진과 기종점 직진 교통량을 각각 보존");
                Near(SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened).Delay, 63.976416687185662, 1e-9, "기종점 교통량 독립 적용");
            }
        }
        finally { ordinaryExchange.Delete(recursive: true); }

        foreach (var (caseName, kind, cars, heavy) in new[] { ("straight", "T", 210d, 6d), ("branch", "TR", 120d, 9d) })
        {
            var input = SignalFiles.Read(Path.Combine(fiveLegFolder, $"five-od-inactive-{caseName}.khcs"));
            var movement = input.FiveLegGeometry!.Movements.Single(move => move.From == 1 && move.Kind == kind);
            Check(movement.Active && movement.Cars == cars && movement.Heavy == heavy, "허용 기종점 사용 상태 복원과 교통량 보존");
            var compared = SignalAnalysis.CalculateKhcsRecordedBranchComparison(input);
            Near(compared.Delay, 60.859316300428155, 1e-9, "기종점 사용 상태 복원 후 교차로 지체");
            Near(compared.ImportedMovementResults!.Single(row => row is { ApproachId: 1, Code: "THOG" }).Demand, 220.8, 1e-9,
                "기종점 사용 상태 복원 후 주 직진 수요");
            Near(compared.ImportedMovementResults!.Single(row => row is { ApproachId: 1, Code: "THROG" }).Demand, 136.2, 1e-9,
                "기종점 사용 상태 복원 후 분기 수요");
        }

        foreach (var legCount in new[] { 5, 6 })
        {
            var draft = SignalFiveLegGeometry.NewSingleApproachPlan(legCount);
            var source = draft with
            {
                Approaches = draft.Approaches.Select((approach, i) => i == 0
                    ? approach with { Through = new(90, 5), Left = new(40) } : approach).ToArray(),
            };
            var generated = SignalFiles.AddMissingFiveLegMovements(source);
            var geometry = generated.FiveLegGeometry!;
            Check(geometry.Movements.Count == (legCount == 5 ? 20 : 30) &&
                geometry.Movements.Any(move => move is { From: 1, Kind: "T", Cars: 90, Heavy: 5 }), "새 기종점 행과 집계 초기값");
            var edited = generated with
            {
                FiveLegGeometry = geometry with { Movements = geometry.Movements.Select(move => move is { From: 1, Kind: "T" }
                    ? move with { Cars = 0, Heavy = 0 } : move).ToArray() },
            };
            var repeated = SignalFiles.AddMissingFiveLegMovements(edited);
            Check(repeated.FiveLegGeometry!.Movements.SequenceEqual(edited.FiveLegGeometry.Movements) &&
                repeated.Approaches[0].Through == new SignalVolume(90, 5), "기종점 반복 추가와 명시한 수요 0 보존");
            var folder = Directory.CreateTempSubdirectory("khca-new-od-");
            try
            {
                var path = Path.Combine(folder.FullName, "new-od.khcs");
                SignalFiles.WriteOfficial(path, repeated);
                var reopened = SignalFiles.Read(path);
                Check(reopened.Approaches[0].Through == new SignalVolume(90, 5) &&
                    reopened.FiveLegGeometry!.HasRecordedDemand(reopened.Approaches), "새 기종점과 집계 독립 교환");
                Near(SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened).Approaches[0].Demand, 40, 1e-9,
                    "기종점의 직진 0과 좌회전 40을 적용");
            }
            finally { folder.Delete(recursive: true); }
        }
    }
    private static (SignalInput Draft, SignalInput Six) RunSignalFiveLegDraft(string fiveLegFolder, string[] args)
    {
        var fiveLegDraft = SignalFiveLegGeometry.NewSingleApproachPlan();
        Check(fiveLegDraft.Approaches.Count == 5 && fiveLegDraft.Cycle == 165, "5지 새 분석 기본 현시와 주기");
        var fiveLegCustom = fiveLegDraft with
        {
            Name = "5지 자체 입력",
            Approaches = fiveLegDraft.Approaches.Select((road, index) => road with
                { Through = new(90 + index * 12, 5), Left = new(40, 2), Right = new(20, 1) }).ToArray(),
        };
        var fiveLegCustomResult = SignalAnalysis.Calculate(fiveLegCustom);
        Check(fiveLegCustomResult.Approaches.Count == 5 && fiveLegCustomResult.ImportedMovementResults?.Count == 20 &&
            fiveLegCustomResult.Volume == 910 && fiveLegCustomResult.Delay > 0, "5지 신규 자료의 교통량 및 이동류 계산");
        var fiveStraightBranch = fiveLegCustom with
        {
            Approaches = [fiveLegCustom.Approaches[0] with
            {
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
                BranchDemand = new(new(), new(65)),
            }, .. fiveLegCustom.Approaches.Skip(1)],
            FiveLegGeometry = fiveLegCustom.FiveLegGeometry! with { Branches = [new(1, 3, false, true)] },
        };
        SignalBranchQueueChecks.Verify(fiveStraightBranch, SignalThroughRoutes.Right, "5지 단일 녹색", 1.8);
        var fiveSave = Directory.CreateTempSubdirectory("khcm26-five-leg-");
        try
        {
            var file = Path.Combine(fiveSave.FullName, "new-five-leg.khcm26");
            SignalFiles.Write(file, fiveLegCustom);
            var reopened = SignalFiles.Read(file);
            Check(reopened.FiveLegGeometry!.Legs.SequenceEqual(fiveLegCustom.FiveLegGeometry!.Legs) &&
                reopened.FiveLegGeometry.Phases.SequenceEqual(fiveLegCustom.FiveLegGeometry.Phases), "5지 신설 교차로의 방위와 현시 보존");
            Near(SignalAnalysis.Calculate(reopened).Delay, fiveLegCustomResult.Delay!.Value, 1e-9, "5지 신설 교차로 저장 후 분석");
            var fiveCoGreen = fiveStraightBranch with
            {
                Approaches = [fiveStraightBranch.Approaches[0] with { Lanes = fiveLegDraft.Approaches[0].Lanes }, .. fiveStraightBranch.Approaches.Skip(1)],
                FiveLegGeometry = fiveStraightBranch.FiveLegGeometry! with { Branches = [new(1, 2, false, true, Main: true)] },
                Stages = [fiveStraightBranch.Stages[0] with { ThroughRightWindow = new(0, 30) }, .. fiveStraightBranch.Stages.Skip(1)],
            };
            SignalFiles.Write(file, fiveCoGreen);
            var fiveCoGreenResult = SignalAnalysis.Calculate(SignalFiles.Read(file));
            var fiveCoGreenLane = fiveCoGreenResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == (SignalThroughRoutes.Main | SignalThroughRoutes.Right));
            Near(fiveCoGreenLane.Capacity, 2200 * 29.7 / 165, 1e-9, "5지 주 직진과 분기가 본 현시를 공유할 때 한 차로의 용량");
            Near(fiveCoGreenResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THROG").Sum(row => row.Capacity),
                fiveCoGreenLane.Capacity, 1e-9, "5지 이동류에 배분한 공용차로 용량 합계");
            var savedTemplate = SignalFiles.Read(Path.Combine(fiveLegFolder, "beta-saved.khcs"));
            var editedTemplate = savedTemplate with
            {
                Name = "5지 교환 검증 · 교통량 수정",
                Approaches = savedTemplate.Approaches.Select((approach, index) => index == 0
                    ? approach with { Left = approach.Left with { Cars = approach.Left.Cars + 25 } } : approach).ToArray(),
            };
            var retimedGeometry = editedTemplate.FiveLegGeometry!;
            var newDirection = SignalFiveLegGeometry.DirectionAt(11);
            var updatedLegs = retimedGeometry.Legs.Select((leg, index) => index == 4 ? leg with { Clock = 11, Direction = newDirection } : leg).ToArray();
            var phaseOrder = new[] { 1, 0, 2, 3, 4 };
            var retimedStages = editedTemplate.Stages.Select((stage, index) => stage with
            {
                Green = index == 0 ? 37 : stage.Green,
                AllRed = index == 0 ? 1.5 : stage.AllRed,
                Permissions = [new(updatedLegs[phaseOrder[index]].Direction, SignalTurn.Left | SignalTurn.Through)],
            }).ToArray();
            double[] newPedestrianStarts = [68.5, 41.5, 100.5, 125.5, 0];
            var retimed = editedTemplate with
            {
                Stages = retimedStages,
                Approaches = editedTemplate.Approaches.Select((approach, index) => approach with
                {
                    Direction = updatedLegs[index].Direction,
                    Lanes = approach.Lanes.Select((lane, number) => index == 0 && number == 0 ? lane with { Width = 3.25 } : lane).ToArray(),
                    RightTiming = new(newPedestrianStarts[index], 10),
                }).ToArray(),
                FiveLegGeometry = retimedGeometry with
                {
                    Legs = updatedLegs,
                    Phases = phaseOrder.Select((index, position) => retimedGeometry.Phases[index] with
                        { Number = retimedGeometry.Phases[position].Number }).ToArray(),
                },
            };
            try
            {
                SignalFiles.WriteOfficialFiveLeg(Path.Combine(fiveSave.FullName, "retimed-stale-od.khcs"), retimed);
                throw new InvalidOperationException("갈래 변경으로 진출로가 달라진 5지 분기 기종점 수요를 확인해야 합니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("분기 수요", StringComparison.Ordinal)) { }
            // This timing fixture benchmarks aggregate demand. Its original OD records refer to the old geometry.
            retimed = retimed with { FiveLegGeometry = retimed.FiveLegGeometry! with { Movements = [] } };
            foreach (var (sample, testInput, delay, demand, los) in new[]
            {
                ("new", fiveLegCustom, 53.668291714698334, 942d, "D"),
                ("edited", editedTemplate, 45.153196949460217, 2564d, "C"),
                ("retimed", retimed, 52.675141067956361, 2564d, "D"),
            })
            {
                var exchange = Path.Combine(fiveSave.FullName, $"five-export-{sample}.khcs");
                SignalFiles.WriteOfficialFiveLeg(exchange, testInput);
                var roundTrip = SignalFiles.Read(exchange);
                Check(roundTrip.Name == testInput.Name && roundTrip.Approaches.Select(a => a.Left).SequenceEqual(testInput.Approaches.Select(a => a.Left)),
                    $"5지 {sample} 교환 파일 교차로명과 교통량 보존");
                var result = SignalAnalysis.Calculate(roundTrip);
                Near(result.Delay, SignalAnalysis.Calculate(testInput).Delay!.Value, 1e-9, $"5지 {sample} 교환 파일 결과");
                Near(result.Delay, delay, 1e-9, $"5지 {sample} 교환 파일 베타 평균지체");
                Near(result.Approaches.Sum(approach => approach.Demand), demand, 1e-9, $"5지 {sample} 교환 파일 베타 보정교통량");
                Check(result.Los == los, $"5지 {sample} 교환 파일 베타 서비스수준");
                CheckFiveLegMovements(result, Path.Combine(fiveLegFolder, $"five-export-{sample}.csv"), sample);
                if (args.Length == 1) File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
            }
            try
            {
                SignalFiles.WriteOfficialFiveLeg(Path.Combine(fiveSave.FullName, "invalid-label.khcs"), fiveLegCustom with { Name = "서측 | 동측" });
                throw new Exception("KHCS 저장 시 구분 문자가 허용되었습니다.");
            }
            catch (InvalidDataException) { }
        }
        finally { fiveSave.Delete(true); }

        var six = SignalFiles.Read(Path.Combine(fiveLegFolder, "six.khcs"));
        return (fiveLegDraft, six);
    }
}
