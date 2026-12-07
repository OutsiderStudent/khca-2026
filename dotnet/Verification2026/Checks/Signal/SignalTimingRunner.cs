using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunSignalTiming(string[] args)
    {
        var timingFixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalTiming", "khcs-fixed-cycle.csv");
        foreach (var definition in File.ReadLines(timingFixtures).Skip(1))
        {
            var fields = definition.Split(',');
            double Number(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
            double[] Values(int column) => fields[column].Split(';').Select(Number).ToArray();

            var ratios = Values(3);
            var minimums = Values(4);
            var yellows = Values(5);
            var firstAllRed = Number(fields[2]);
            var phases = ratios.Select((ratio, index) =>
                new SignalPhaseAllocationInput(ratio, minimums[index], yellows[index], index == 0 ? firstAllRed : 0)).ToArray();
            var actual = SignalAnalysis.AllocateKhcsFixedCycle(Number(fields[1]), phases, bool.Parse(fields[6]));
            var expected = fields[8].Split(';').Select(int.Parse).ToArray();
            Check(actual.Feasible == bool.Parse(fields[7]) && actual.Greens.SequenceEqual(expected),
                $"KHCS 고정 주기 {fields[0]}, 최소녹색 우선 {fields[6]} ({string.Join(",", actual.Greens)} / {string.Join(",", expected)})");
        }

        var timingDelayFixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalTiming", "khcs-fixed-cycle-delay.csv");
        foreach (var definition in File.ReadLines(timingDelayFixtures).Skip(1))
        {
            var fields = definition.Split(',');
            var signal = SignalFiles.Read(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal", fields[0]));
            var expectedGreens = fields[3].Split(';').Select(int.Parse).ToArray();
            var scenario = fields[0] + " 최소녹색 우선 " + fields[1];
            var actual = SignalAnalysis.CompareKhcsFixedTiming(signal, bool.Parse(fields[1]));
            Check(actual.Allocation.Feasible == bool.Parse(fields[2]) && actual.Allocation.Greens.SequenceEqual(expectedGreens),
                scenario + " 현시 녹색과 가능 여부");
            CheckTimingDelay(actual.Original, fields[4], fields[6], "현재안");
            if (fields[5].Length == 0)
            {
                Check(actual.Candidate is null && actual.CandidateInput is null, scenario + " 불가능한 후보를 적용하지 않음");
                continue;
            }
            var candidatePlan = actual.CandidateInput!;
            Near(candidatePlan.Cycle, signal.Cycle, 1e-9, scenario + " 고정 주기");
            Check(candidatePlan.Stages.Zip(signal.Stages, (after, before) => after == before with { Green = after.Green }).All(value => value),
                scenario + " 녹색 외 현시 입력 보존");
            CheckTimingDelay(actual.Candidate!, fields[5], fields[7], "후보안");

            void CheckTimingDelay(SignalResult result, string intersection, string approaches, string label)
            {
                double ReadDelay(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                Near(result.Delay, ReadDelay(intersection), 1e-9, $"{scenario} {label} 교차로 지체");
                foreach (var value in approaches.Split(';'))
                {
                    var pair = value.Split(':');
                    var direction = SignalFiveLegGeometry.DirectionAt(int.Parse(pair[0]));
                    Near(result.Approaches.Single(approach => approach.Direction == direction).Delay, ReadDelay(pair[1]), 1e-9,
                        $"{scenario} {label} {direction} 접근로 지체");
                }
            }
        }

        var appliedTiming = SignalFiles.Read(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Cardinal", "dedicated-timing-applied-beta.khcs"));
        var appliedRight = appliedTiming.Approaches.Single(approach => approach.DedicatedRightSignal);
        Check(appliedTiming.Stages[^1].Green == 5 && appliedRight.KhcsRightSignalGreen == 19, "베타 적용 파일의 두 우회전 녹색 보존");
        Near(SignalAnalysis.CalculateKhcsBetaComparison(appliedTiming).Delay, 17.318945367312296, 1e-9, "베타 적용 파일 재분석");
        Near(SignalAnalysis.Calculate(appliedTiming).Approaches.Single(approach => approach.Direction == appliedRight.Direction)
            .Groups.Single(group => group.Turns == SignalTurn.Right).Green, 4.7, 1e-9, "편람 분석의 실제 우회전 현시");
        var appliedFolder = Directory.CreateTempSubdirectory("khcm26-applied-right-");
        try
        {
            var projectFile = Path.Combine(appliedFolder.FullName, "applied.khcm26");
            var officialFile = Path.Combine(appliedFolder.FullName, "applied.khcs");
            SignalFiles.Write(projectFile, appliedTiming);
            SignalFiles.WriteOfficial(officialFile, SignalFiles.Read(projectFile));
            var exchanged = SignalFiles.Read(officialFile);
            Check(exchanged.Approaches.Single(approach => approach.DedicatedRightSignal).KhcsRightSignalGreen == 19 &&
                exchanged.Stages[^1].Green == 5, "자체 프로젝트와 KHCS 파일 교환 후 두 우회전 녹색 보존");
            Near(SignalAnalysis.CalculateKhcsBetaComparison(exchanged).Delay, 17.318945367312296, 1e-9, "왕복 파일 베타 지체");
            if (args.Length == 1)
                File.Copy(officialFile, Path.Combine(args[0], "dedicated-timing-applied-export.khcs"), overwrite: true);
        }
        finally { appliedFolder.Delete(true); }

        VerifyAutomaticTiming("khcs-automatic-cycle.csv", useRecordedBranches: false);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-recorded.csv", useRecordedBranches: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-green-only.csv", useRecordedBranches: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-overlap.csv", useRecordedBranches: true, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-branch-green-right.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "OverlappingBranchGreen"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-island.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "OverlappingBranchGreen"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-concurrent.csv", useRecordedBranches: true, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-dual-green-right.csv", useRecordedBranches: true, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-many-lanes.csv", useRecordedBranches: true, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "EntryFlags"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-unserved.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "OverlappingBranchGreen"), verifyExchange: true, allowAggregateFallback: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed-host.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "ClosedPhaseHost"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed-branch.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "ClosedBranchPhase"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed-right.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "ClosedDedicatedRight"), verifyExchange: true, allowAggregateFallback: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed-shared-right.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "ClosedSharedRight"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed-shared-main.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "ClosedSharedMain"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-closed-shared-dual.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "ClosedSharedDual"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-omitted-main.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "OmittedMainPhase"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-multileg-unequal-right-bay.csv", useRecordedBranches: true,
            inputFolder: Path.Combine("FiveLeg", "UnequalRightBayTiming"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-uturn-mixed.csv", useRecordedBranches: false,
            inputFolder: Path.Combine("SignalTiming", "UTurn"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-uturn-zero-demand.csv", useRecordedBranches: false,
            inputFolder: Path.Combine("SignalTiming", "UTurn"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-uturn-green-only.csv", useRecordedBranches: false,
            inputFolder: Path.Combine("SignalTiming", "UTurn"), verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-shared-arrival.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-shared-two-markings.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-shared-three-markings.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-mixed-two-shared.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-mixed-more-layouts.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-exclusive-left-right.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-shared-left-right.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-left-and-right-shared-lanes.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-active-shared-right.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-queue.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-arrival.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-island.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-bay.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-bay-width.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-bay-queue-arrival.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-permissive-shared-right-island-queue-arrival.csv", useRecordedBranches: false, verifyExchange: true);
        VerifyAutomaticTiming("khcs-automatic-cycle-pure-multi-reformed.csv", useRecordedBranches: false, verifyExchange: true);

        static void VerifyAutomaticTiming(string fixture, bool useRecordedBranches, string? inputFolder = null,
            bool verifyExchange = false, bool allowAggregateFallback = false)
        {
            var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
            var timingSearchFixtures = Path.Combine(fixtures, "SignalTiming", fixture);
            var projects = Path.Combine(fixtures, inputFolder ?? (useRecordedBranches ? "FiveLeg" : "Cardinal"));
            var exchangeFolder = Directory.CreateTempSubdirectory("khcm26-automatic-timing-");
            var exchange = Path.Combine(exchangeFolder.FullName, "candidate.khcs");
            try
            {
                foreach (var scenarios in File.ReadLines(timingSearchFixtures).Skip(1).Select(line => line.Split(',')).GroupBy(row => (File: row[0], Mode: row[1])))
                {
                    var signal = SignalFiles.Read(Path.Combine(projects, scenarios.Key.File));
                    var useRecordedDemand = useRecordedBranches &&
                        (!allowAggregateFallback || signal.FiveLegGeometry!.HasRecordedDemand(signal.Approaches));
                    var mode = scenarios.Key.Mode;
                    var search = SignalAnalysis.CompareKhcsAutomaticTiming(signal, prioritizeMinimumGreen: mode == "minimum",
                        maximumCycle: mode == "bounded" ? 75 : mode == "capped" ? 25 : null, cycleStep: mode == "bounded" ? 5 : 10,
                        useRecordedBranches: useRecordedDemand);
                    var label = scenarios.Key.File + " " + mode;
                    var summary = scenarios.First();
                    double Seconds(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    if (summary[2] == "NaN")
                        Check(search.FormulaCycle is null, label + " 교통량비 합계가 1 이상이면 산정 주기 없음");
                    else
                        Near(search.FormulaCycle, Seconds(summary[2]), 1e-9, label + " 식으로 산정한 주기");
                    if (summary[3].Length == 0)
                        Check(search.Selected is null, label + " 적용 가능한 주기 없음");
                    else
                        Near(search.Selected?.Cycle, Seconds(summary[3]), 1e-9, label + " 선택 주기");
                    if ((useRecordedDemand || verifyExchange) && search.Selected?.Timing.CandidateInput is { } applied)
                    {
                        SignalFiles.WriteOfficial(exchange, applied);
                        var restored = SignalFiles.Read(exchange);
                        var compared = useRecordedDemand ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(restored) :
                            SignalAnalysis.CalculateKhcsBetaComparison(restored);
                        var expected = search.Selected.Timing.Candidate!;
                        var appliedDelay = summary.Length > 9 && summary[9].Length > 0 ? Seconds(summary[9]) : expected.Delay!.Value;
                        var appliedLos = summary.Length > 10 && summary[10].Length > 0 ? summary[10] : expected.Los;
                        Near(compared.Delay, appliedDelay, 1e-9, label + " 선택 후보 KHCS 왕복 지체");
                        Check(compared.Los == appliedLos, label + " 선택 후보 KHCS 왕복 등급");
                        var selectedMovements = summary.Length > 8 && summary[8].Length > 0
                            ? summary[8].Split(';').Select(row => row.Split(':')).ToArray() : null;
                        if (selectedMovements is not null)
                            CheckFiveLegMovementRows(expected, selectedMovements, label + " 선택 후보 베타 이동류");
                        if (verifyExchange && applied.FiveLegGeometry is { } geometry)
                        {
                            var local = Path.ChangeExtension(exchange, "khcm26");
                            SignalFiles.Write(local, applied);
                            foreach (var roundTrip in new[] { restored, SignalFiles.Read(local) })
                            {
                                var reopenedGeometry = roundTrip.FiveLegGeometry!;
                                Check(geometry.Legs.Select(leg => (leg.Id, leg.HasEntry, leg.HasExit)).SequenceEqual(
                                    reopenedGeometry.Legs.Select(leg => (leg.Id, leg.HasEntry, leg.HasExit))) &&
                                    geometry.Movements.ToHashSet().SetEquals(reopenedGeometry.Movements) &&
                                    geometry.Phases.Select(phase => phase.KhcsUnservedMainBranches).SequenceEqual(
                                        reopenedGeometry.Phases.Select(phase => phase.KhcsUnservedMainBranches)),
                                    label + " 진입·진출, 기종점 및 분기 녹색 보존");
                                var reopened = useRecordedDemand ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(roundTrip) :
                                    SignalAnalysis.CalculateKhcsBetaComparison(roundTrip);
                                Near(reopened.Cycle, search.Selected.Cycle, 1e-9, label + " 선택 후보 재열기 주기");
                                Near(reopened.Delay, appliedDelay, 1e-9, label + " 선택 후보 재열기 지체");
                                Check(reopened.Los == appliedLos, label + " 선택 후보 재열기 등급");
                                if (selectedMovements is not null)
                                    CheckFiveLegMovementRows(reopened, selectedMovements, label + " 선택 후보 재열기 이동류");
                            }
                        }
                    }
                    var trialRows = scenarios.Where(row => row[4].Length > 0).ToArray();
                    Check(search.Candidates.Count == trialRows.Length, label + " 주기 후보 수");
                    foreach (var (expected, candidate) in trialRows.Zip(search.Candidates))
                    {
                        Near(candidate.Cycle, Seconds(expected[4]), 1e-9, label + " 후보 주기");
                        Check(candidate.Timing.Allocation.Feasible == bool.Parse(expected[5]) &&
                            candidate.Timing.Allocation.Greens.SequenceEqual(expected[6].Split(';').Select(int.Parse)), label + " 후보 녹색");
                        if (expected[7].Length == 0)
                            Check(candidate.Timing.Candidate is null, label + " 분석할 후보 없음");
                        else
                            Near(candidate.Timing.Candidate?.Delay, Seconds(expected[7]), 1e-9, label + " 후보 교차로 지체");
                    }
                }
            }
            finally { exchangeFolder.Delete(recursive: true); }
        }

        var pedestrianTiming = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalTiming", "khcs-fixed-cycle-pedestrians.csv");
        var unservedBeta = SignalFiles.Read(Path.Combine(AppContext.BaseDirectory, "Fixtures", "FiveLeg",
            "OverlappingBranchGreen", "five-branch-green-right-rear-green-beta-applied.khcs"));
        Check(unservedBeta.Stages[0].ThroughRightWindow is null &&
            unservedBeta.FiveLegGeometry!.Phases[0].KhcsUnservedMainBranches == SignalThroughRoutes.Right,
            "베타가 저장한 0초 분기 녹색 읽기");
        var unservedResult = SignalAnalysis.CalculateKhcsRecordedBranchComparison(unservedBeta);
        var unservedMovement = unservedResult.ImportedMovementResults!.Single(row => row is { ApproachId: 1, Code: "THROG" });
        Near(unservedMovement.Demand, 55, 1e-9, "0초 분기의 기록된 기종점 수요");
        Near(unservedMovement.Capacity, 0, 1e-9, "0초 분기의 용량");
        Near(unservedResult.Delay, 33.425281839968008, 1e-9, "0초 분기가 저장된 베타 파일의 교차로 지체");
        try
        {
            SignalAnalysis.Calculate(unservedBeta);
            throw new InvalidOperationException("편람 분석에 녹색이 없는 분기가 적용됐습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("직진 분기에 진입 녹색이 없습니다", StringComparison.Ordinal)) { }

        var unservedFixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "FiveLeg", "OverlappingBranchGreen");
        var unservedExchange = Directory.CreateTempSubdirectory("khca26-unserved-");
        try
        {
            var local = Path.Combine(unservedExchange.FullName, "unserved.khcm26");
            var exchange = Path.ChangeExtension(local, "khcs");
            foreach (var row in File.ReadLines(Path.Combine(unservedFixtures, "five-unserved-branch-summary.csv")).Skip(1))
            {
                var fields = row.Split(',');
                var source = Path.Combine(unservedFixtures, fields[0]);
                var original = SignalFiles.Read(source);
                SignalFiles.Write(local, original);
                SignalFiles.WriteOfficial(exchange, original);
                var useRecordedDemand = bool.Parse(fields[1]);
                var expectedDelay = double.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture);
                foreach (var project in new[] { original, SignalFiles.Read(local), SignalFiles.Read(exchange) })
                {
                    var geometry = project.FiveLegGeometry!;
                    Check(geometry.Phases[0].KhcsUnservedMainBranches == SignalThroughRoutes.Right &&
                        geometry.HasRecordedDemand(project.Approaches) == useRecordedDemand, fields[0] + " 0초 분기 녹색과 기종점 입력 보존");
                    var result = useRecordedDemand
                        ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(project)
                        : SignalAnalysis.CalculateKhcsBetaComparison(project);
                    Near(result.Delay, expectedDelay, 1e-9, fields[0] + " 교차로 지체");
                    Check(result.Los == fields[3], fields[0] + " 서비스수준");
                    CheckFiveLegMovements(result, Path.ChangeExtension(source, "csv"), fields[0]);
                    if (!geometry.Legs.Single(leg => leg.Id == 1).HasEntry)
                    {
                        var manual = SignalAnalysis.Calculate(project);
                        Check(manual.Los == "C" && manual.ImportedMovementResults!.All(movement => movement.ApproachId != 1),
                            "편람 분석에서 진입 금지 접근로 제외");
                    }
                }
            }
        }
        finally { unservedExchange.Delete(recursive: true); }

        foreach (var definition in File.ReadLines(pedestrianTiming).Skip(1))
        {
            var fields = definition.Split(',');
            var signal = SignalFiles.Read(Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalTiming", fields[0]));
            var comparison = SignalAnalysis.CompareKhcsFixedTiming(signal, bool.Parse(fields[1]));
            var label = fields[0] + " 보행녹색 최소 우선 " + fields[1];
            Check(comparison.Allocation.Feasible == bool.Parse(fields[2]) &&
                comparison.Allocation.Greens.SequenceEqual(fields[3].Split(';').Select(int.Parse)), label + " 현시 배분");
            double Seconds(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
            CheckSummary(comparison.Original, fields[6], fields[7], "기존");
            if (fields[4].Length == 0)
            {
                Check(comparison.Candidate is null, label + " 최소녹색 미충족");
                continue;
            }
            foreach (var crossing in fields[5].Split(';'))
            {
                var row = crossing.Split(':');
                var direction = SignalFiveLegGeometry.DirectionAt(int.Parse(row[0]));
                var timing = comparison.CandidateInput!.Approaches.Single(approach => approach.Direction == direction).RightTiming!;
                Near(timing.PedestrianGreenStart, Seconds(row[1]), 1e-9, label + " 보행녹색 시작");
                Near(timing.PedestrianGreenDuration, Seconds(row[2]), 1e-9, label + " 보행녹색 지속시간");
            }
            CheckSummary(comparison.Candidate!, fields[4], fields[8], "후보");

            void CheckSummary(SignalResult summary, string delay, string approaches, string kind)
            {
                Near(summary.Delay, Seconds(delay), 1e-9, label + $" {kind} 교차로 지체");
                var rows = approaches.Split(';');
                Check(summary.Approaches.Count == rows.Length, label + $" {kind} 접근로 수");
                foreach (var row in rows)
                {
                    var pair = row.Split(':');
                    var direction = SignalFiveLegGeometry.DirectionAt(int.Parse(pair[0]));
                    Near(summary.Approaches.Single(approach => approach.Direction == direction).Delay,
                        Seconds(pair[1]), 1e-9, label + $" {kind} {direction} 접근로 지체");
                }
            }
        }
    }
}
