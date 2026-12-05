using System.Text;
using Khcm.Edition2026;

static void Check(bool condition, string details)
{
    if (!condition) throw new InvalidOperationException(details);
}
static void Near(double? actual, double expected, double tolerance, string label) =>
    Check(actual is { } value && Math.Abs(value - expected) <= tolerance, $"{label}: {actual} / {expected}");

static int CheckFiveLegMovements(SignalResult result, string csv, string fixture) =>
    CheckFiveLegMovementRows(result, File.ReadLines(csv).Skip(1).Select(row => row.Split(',')).ToArray(), fixture);

static int CheckFiveLegMovementRows(SignalResult result, string[][] expected, string fixture)
{
    var movements = result.ImportedMovementResults!.ToDictionary(row => (row.ApproachId, row.Code));
    Check(movements.Count == expected.Length, $"{fixture} 이동류 개수");
    foreach (var row in expected)
    {
        var description = $"{fixture} 접근로 {row[0]} {row[1]}";
        var comparison = movements[(int.Parse(row[0], System.Globalization.CultureInfo.InvariantCulture), row[1])];
        double ParseExpected(int column) => double.Parse(row[column], System.Globalization.CultureInfo.InvariantCulture);
        Near(comparison.Demand, ParseExpected(2), 1e-9, description + " 교통량");
        Near(comparison.Capacity, ParseExpected(3), 1e-9, description + " 용량");
        Near(comparison.Delay, ParseExpected(4), 1e-9, description + " 지체");
    }
    return movements.Count;
}

var reportFixtureRoot = Path.Combine(AppContext.BaseDirectory, "Fixtures");
var reportFivePath = Path.Combine(reportFixtureRoot, "FiveLeg", "ArrivalEndpoints", "five-unset.khcs");
var reportFive = SignalFiles.ReadForAnalysis(reportFivePath);
var reportFiveResult = SignalAnalysis.Calculate(reportFive);
Near(reportFiveResult.Approaches.Sum(approach => approach.Demand), 2966, 1e-9, "분석지 5지 공통 녹색 기종점 수요");
Near(reportFiveResult.Approaches.Single(approach => approach.Direction == SignalDirection.Southbound)
    .Groups.Single(group => group.Turns == SignalTurn.Through).Demand, 588, 1e-9, "별도 녹색의 분기를 주 직진에 합산하지 않음");
Near(SignalAnalysis.Calculate(SignalFiles.Read(reportFivePath)).Approaches.Sum(approach => approach.Demand),
    2539, 1e-9, "기존 5지 파일의 집계 수요 보존");

var reportFolder = Directory.CreateTempSubdirectory("khcm26-report-");
try
{
    var project = Path.Combine(reportFolder.FullName, "report.khcm26");
    SignalFiles.Write(project, reportFive);
    Near(SignalAnalysis.Calculate(SignalFiles.Read(project)).Delay, reportFiveResult.Delay!.Value, 1e-9, "분기 수요 저장 후 분석");
    var reportThree = SignalFiles.Read(Path.Combine(reportFixtureRoot, "Cardinal", "three-separate.khcs"));
    var withoutCrossing = reportThree with
    {
        CrossRoadA = "검증대로",
        CrossRoadB = "교차로길",
        Approaches = reportThree.Approaches.Select(approach => approach.Direction != SignalDirection.Eastbound ? approach : approach with
        {
            CrosswalkMetres = 0,
            RightTiming = new SignalRightTiming(0, 0) { NoPedestrianConflict = true },
        }).ToArray(),
    };
    var right = SignalAnalysis.Calculate(withoutCrossing).Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound)
        .Groups.Single(group => group.RightTurn is not null).RightTurn!;
    Near(right.Movements.Where(move => move.Name.Contains("적색", StringComparison.Ordinal)).Sum(move => move.EffectiveGreen),
        withoutCrossing.Cycle - right.Movements.Single(move => move.Name == "녹색 우회전").EffectiveGreen,
        1e-9, "횡단보도가 없는 우회전 적색 구간");
    var queuedRightWithoutCrossing = withoutCrossing with
    {
        Approaches = withoutCrossing.Approaches.Select(approach => approach.Direction != SignalDirection.Eastbound ? approach : approach with
        {
            Lanes = approach.Lanes.Select(lane => lane.Turns == SignalTurn.Right ? lane with { Queue = 7 } : lane).ToArray(),
        }).ToArray(),
    };
    SignalLaneGroup EastRight(SignalResult result) => result.Approaches.Single(a => a.Direction == SignalDirection.Eastbound)
        .Groups.Single(group => group.Turns == SignalTurn.Right);
    var bySignal = EastRight(SignalAnalysis.Calculate(queuedRightWithoutCrossing));
    var exchangeRight = EastRight(SignalAnalysis.CalculateKhcsBetaComparison(queuedRightWithoutCrossing));
    Near(bySignal.Delay, exchangeRight.Delay, 1e-9, "보행녹색 차단 없는 전용 우회전의 녹색·적색 이동류 가중 접근지체");
    Check(bySignal.RightTurn!.Movements.Where(move => move.Demand > 0).All(move => move.AccessDelay.HasValue),
        "녹색·적색 우회전의 상세 접근지체 보존");
    var withoutPedestrianSignal = withoutCrossing with
    {
        Approaches = withoutCrossing.Approaches.Select(approach => approach.Direction == SignalDirection.Eastbound
            ? approach with { CrosswalkMetres = 24, CrosswalkSignalized = false } : approach).ToArray(),
    };
    SignalFiles.Write(project, withoutPedestrianSignal);
    var savedUnsignalized = SignalFiles.Read(project);
    Check(savedUnsignalized.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound)
        is { CrosswalkMetres: 24, CrosswalkSignalized: false, RightTiming.NoPedestrianConflict: true },
        "무신호 횡단보도 길이와 토글 자체 파일 왕복");
    Near(EastRight(SignalAnalysis.Calculate(savedUnsignalized)).Delay,
        EastRight(SignalAnalysis.Calculate(withoutCrossing)).Delay, 1e-9, "3지 무신호 횡단보도는 보행녹색 차단 없이 분석");
    SignalFiles.Write(project, withoutCrossing);
    var exchange = Path.Combine(reportFolder.FullName, "report.khcs");
    SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
    var roundTrip = SignalFiles.Read(exchange);
    Check(roundTrip.CrossRoadA == withoutCrossing.CrossRoadA && roundTrip.CrossRoadB == withoutCrossing.CrossRoadB &&
        roundTrip.Approaches.Single(approach => approach.Direction == SignalDirection.Eastbound).RightTiming?.NoPedestrianConflict == true,
        "교차로도로명과 횡단보도 없는 우회전의 파일 왕복");
}
finally { reportFolder.Delete(true); }
Console.WriteLine("신호교차로 분석지 · 5지 기종점 수요와 3지 횡단보도 없는 우회전·교차로도로명 왕복");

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

var fiveLegFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "FiveLeg");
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
CheckFiveLegComparisonCases("beta-queue", ["through", "unassigned"]);
CheckFiveLegComparisonCases("beta-arrival", ["middle", "zero"]);
CheckFiveLegComparisonCases("beta-od", ["combined-both", "combined-unassigned"]);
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

void CheckFiveLegArrivalEndpoints(string directory)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == 18, "5·6지 도착률 경계 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-five-arrival-edges-");
    var changed = 0;
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "arrival.khcm26");
        var exchange = Path.Combine(scratch.FullName, "arrival.khcs");
        SignalFiles.WriteOfficial(exchange, SignalFiles.Read(Path.Combine(directory, "five-unset.khcs")));
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var savedByBeta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            var originalArrival = input.Approaches[0].GreenArrival;
            SignalFiles.Write(project, input);
            var restored = SignalFiles.Read(project);
            Check(restored.Approaches[0].GreenArrival == originalArrival, sample.Key + " 자체 프로젝트 도착률 보존");
            if (originalArrival != savedByBeta.Approaches[0].GreenArrival)
            {
                var previous = File.ReadAllBytes(exchange);
                try
                {
                    SignalFiles.WriteOfficial(exchange, restored);
                    throw new InvalidOperationException(sample.Key + " KHCS 재저장 정밀도 손실");
                }
                catch (InvalidDataException error) when (error.Message.Contains("소수 셋째 자리", StringComparison.Ordinal)) { }
                Check(File.ReadAllBytes(exchange).SequenceEqual(previous), sample.Key + " 기존 교환 파일 보존");
                changed++;
            }
            else
            {
                SignalFiles.WriteOfficial(exchange, restored);
                restored = SignalFiles.Read(exchange);
                Check(restored.Approaches[0].GreenArrival == originalArrival, sample.Key + " 교환 파일 도착률 보존");
            }
            compared += CheckFiveLegExchangeStages(sample, movements, restored, savedByBeta);
        }
    }
    finally { scratch.Delete(true); }
    Check(changed == 8, "5·6지 도착률 재저장 정밀도 손실 건수");
    Console.WriteLine($"제8장 5·6지 도착률 경계 {summary.Count}건 · 베타 열기·재열기·기종점 적용 이동류 {compared}행 일치");
}

void CheckFiveLegApproachPrecision(string directory)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == 14, "5·6지 접근로 정밀도 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-five-approach-precision-");
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "precision.khcm26");
        var exchange = Path.Combine(scratch.FullName, "precision.khcs");
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var savedByBeta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            SignalFiles.Write(project, input);
            var restored = SignalFiles.Read(project);
            SignalFiles.WriteOfficial(exchange, restored);
            var exported = SignalFiles.Read(exchange);
            Check(Inputs(input).SequenceEqual(Inputs(restored)) && Inputs(input).SequenceEqual(Inputs(exported)),
                sample.Key + " 접근로 정밀도 자체·교환 파일 보존");
            var field = sample.Key.EndsWith("-phf", StringComparison.Ordinal) ? "PHF" :
                sample.Key.Contains("-grade-", StringComparison.Ordinal) ? "접근로 경사" :
                sample.Key.Contains("-width", StringComparison.Ordinal) ? "차로폭" : null;
            var notice = SignalFiles.KhcsApproachPrecisionNotice(exported);
            Check(field is null ? notice is null : notice?.Contains(field, StringComparison.Ordinal) == true,
                sample.Key + " KHCS 재저장 정밀도 안내");
            var queue = sample.Key.EndsWith("-queue", StringComparison.Ordinal);
            Check(SignalFiles.KhcsRoundsInitialQueue(exported) == queue &&
                Inputs(input).SequenceEqual(Inputs(savedByBeta)) == (field is null && !queue), sample.Key + " 베타 재저장 변경");
            compared += CheckFiveLegExchangeStages(sample, movements, exported, savedByBeta);
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine($"제8장 5·6지 접근로 정밀도 {summary.Count}건 · 베타 열기·재열기·기종점 적용 이동류 {compared}행 일치");

    static IEnumerable<double> Inputs(SignalInput input) => input.Approaches.SelectMany(approach =>
        new[] { approach.Phf, approach.Grade }.Concat(approach.Lanes.SelectMany(lane => new[] { lane.Width, lane.Queue })));
}

void CheckFiveLegTimingPrecision(string directory)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == 16, "5·6지 현시 정밀도 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-five-timing-precision-");
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "timing.khcm26");
        var exchange = Path.Combine(scratch.FullName, "timing.khcs");
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var savedByBeta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            SignalFiles.Write(project, input);
            var restored = SignalFiles.Read(project);
            SignalFiles.WriteOfficial(exchange, restored);
            var exported = SignalFiles.Read(exchange);
            Check(Times(input).SequenceEqual(Times(restored)) && Times(input).SequenceEqual(Times(exported)),
                sample.Key + " 현시·분기 녹색과 손실·연장시간 보존");
            var notice = SignalFiles.KhcsTimingPrecisionNotice(exported);
            var field = sample.Key.EndsWith("-branch-slice", StringComparison.Ordinal) ? "분기 녹색 시간" :
                sample.Key.EndsWith("-loss", StringComparison.Ordinal) ? "출발손실시간" :
                sample.Key.EndsWith("-extension", StringComparison.Ordinal) ? "진행연장시간" : "현시 시간";
            Check(sample.Key.EndsWith("-unchanged", StringComparison.Ordinal) ? notice is null :
                notice?.Contains(field, StringComparison.Ordinal) == true, sample.Key + " 베타 재저장 정밀도 안내");
            if (sample.Key.EndsWith("-all-red-zero", StringComparison.Ordinal))
                Check(savedByBeta.Stages[0].AllRed == 0 && notice!.Contains("0초로 저장", StringComparison.Ordinal),
                    sample.Key + " 베타 재저장 전적색 0");
            compared += CheckFiveLegExchangeStages(sample, movements, exported, savedByBeta);
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine($"제8장 5·6지 현시 정밀도 {summary.Count}건 · 베타 열기·재열기·기종점 적용 이동류 {compared}행 일치");

    static IEnumerable<double> Times(SignalInput input) => new[] { input.StartupLoss, input.Extension }.Concat(input.Stages.SelectMany(stage =>
        new[] { stage.Green, stage.Yellow, stage.AllRed }
            .Concat(Windows(stage.ThroughLeftWindow, stage.AdditionalThroughLeftWindows))
            .Concat(Windows(stage.ThroughRightWindow, stage.AdditionalThroughRightWindows))));

    static IEnumerable<double> Windows(SignalBranchWindow? first, IReadOnlyList<SignalBranchWindow>? additional) =>
        first is null ? [] : new[] { first }.Concat(additional ?? []).SelectMany(window => new[] { window.Start, window.Green });
}

void CheckFiveLegClearanceSettings(string directory)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == 7, "5·6지 출발손실·진행연장 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-clearance-");
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "clearance.khcm26");
        var exchange = Path.Combine(scratch.FullName, "clearance.khcs");
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var beta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            SignalFiles.Write(project, input);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
            var exchanged = SignalFiles.Read(exchange);
            Check(Settings(input) == Settings(exchanged), sample.Key + " 진행연장·출발손실과 KHCS 원래 값 보존");
            compared += CheckFiveLegExchangeStages(sample, movements, exchanged, beta, input.Approaches.Count == 5 ? 3 : 2);
            if (sample.Key == "six-subcent")
                Check(SignalFiles.KhcsTimingPrecisionNotice(input)?.Contains("기본값을 적용합니다", StringComparison.Ordinal) == true &&
                    Settings(beta) == (2.3, 2d, 0d, 0d), sample.Key + " 베타 재열기 기본값");
            if (sample.Key == "six-zeros")
            {
                Check(Settings(exchanged) == (2.3, 2d, 0d, 0d), sample.Key + " 계산 기본값과 파일의 0 보존");
                SignalFiles.WriteOfficial(exchange, exchanged with { StartupLoss = 2.1, Extension = 1.9 });
                Check(Settings(SignalFiles.Read(exchange)) == (2.1, 1.9, null, null), sample.Key + " 변경한 값을 저장");
            }
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine($"제8장 5·6지 손실·연장시간 {summary.Count}건 · 베타 이동류 {compared}행 일치");

    static (double, double, double?, double?) Settings(SignalInput input) =>
        (input.StartupLoss, input.Extension, input.FiveLegGeometry!.KhcsDefaultStartupLossMarker,
            input.FiveLegGeometry.KhcsDefaultExtensionMarker);
}

void CheckFiveLegOpposingLanes(string directory)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == 12, "5·6지 대향 차로수 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-opposing-lanes-");
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "opposing.khcm26");
        var exchange = Path.Combine(scratch.FullName, "opposing.khcs");
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var beta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            SignalFiles.Write(project, input);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
            var exchanged = SignalFiles.Read(exchange);
            var fields = sample.Key.Split('-');
            var total = int.Parse(fields[^2]);
            var through = int.Parse(fields[^1]);
            var expected = total == 0 ? Math.Max(1, through) : total;
            foreach (var approach in new[] { exchanged.Approaches[0], beta.Approaches[0] })
                Check(approach.OpposingLanes == expected &&
                    (approach.KhcsOpposingLaneCounts ?? new(approach.OpposingLanes, 0)) == new SignalKhcsOpposingLaneCounts(total, through),
                    sample.Key + " 대향 전체·직진 차로수 보존");
            compared += CheckFiveLegExchangeStages(sample, movements, exchanged, beta, input.Approaches.Count == 5 ? 3 : 2);
            if (sample.Key == "five-opposing-0-4")
            {
                SignalFiles.WriteOfficial(exchange, exchanged with
                {
                    Approaches = [exchanged.Approaches[0] with { OpposingLanes = 3 }, .. exchanged.Approaches.Skip(1)],
                });
                Check(SignalFiles.Read(exchange).Approaches[0] is { OpposingLanes: 3, KhcsOpposingLaneCounts: null },
                    "5지 편집한 대향 차로수 보존");
            }
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine($"제8장 5·6지 대향 차로수 {summary.Count}건 · 베타 이동류 {compared}행 일치");
}

void CheckFiveLegExclusiveRightStorage(string directory)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == 18, "5·6지 우회전 전용차로 대기공간 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-exclusive-right-storage-");
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "storage.khcm26");
        var exchange = Path.Combine(scratch.FullName, "storage.khcs");
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var beta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            SignalFiles.Write(project, input);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
            var exchanged = SignalFiles.Read(exchange);
            var expected = sample.Key[(sample.Key.IndexOf('-') + 1)..] switch
            {
                "island-right" => new SignalKhcsExclusiveRightStorage(0, 20, true),
                "island-unchecked" => new(0, 20, false),
                "island-empty" => new(0, 0, true),
                "stored-unchanged" or "stored-high" or "stored-medium" or "stored-zero" => new(24, 0, false),
                _ => null,
            };
            Check(exchanged.Approaches[0].KhcsExclusiveRightStorage == expected &&
                beta.Approaches[0].KhcsExclusiveRightStorage == expected, sample.Key + " 대기공간과 교통섬의 원래 입력값 보존");
            compared += CheckFiveLegExchangeStages(sample, movements, exchanged, beta, input.Approaches.Count == 5 ? 3 : 2);
            if (sample.Key == "six-stored-medium")
            {
                var noStorage = input with
                {
                    Approaches = [input.Approaches[0] with { KhcsExclusiveRightStorage = null }, .. input.Approaches.Skip(1)],
                };
                var manual = SignalAnalysis.Calculate(input);
                var manualWithoutStorage = SignalAnalysis.Calculate(noStorage);
                Check(manual.Delay == manualWithoutStorage.Delay &&
                    manual.ImportedMovementResults!.SequenceEqual(manualWithoutStorage.ImportedMovementResults!),
                    "6지 편람 전용차로 수요 보존");
            }
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine($"제8장 5·6지 우회전 전용차로 대기공간 {summary.Count}건 · 베타 이동류 {compared}행 일치");
}

void CheckFiveLegSharedRightStorage(string directory, int caseCount)
{
    var summary = File.ReadLines(Path.Combine(directory, "summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0]);
    var movements = File.ReadLines(Path.Combine(directory, "movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => (row[0], row[1]), row => row[2..]);
    Check(summary.Count == caseCount, "5·6지 부가차로·교통섬 사례 수");
    var scratch = Directory.CreateTempSubdirectory("khcm-shared-right-storage-");
    var compared = 0;
    try
    {
        var project = Path.Combine(scratch.FullName, "shared.khcm26");
        var exchange = Path.Combine(scratch.FullName, "shared.khcs");
        foreach (var sample in summary)
        {
            var file = sample.Key + ".khcs";
            var input = SignalFiles.Read(Path.Combine(directory, file));
            var beta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
            SignalFiles.Write(project, input);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(project));
            var exchanged = SignalFiles.Read(exchange);
            var sharedMarking = sample.Key.EndsWith("-shared", StringComparison.Ordinal);
            var island = sample.Key.Contains("-island", StringComparison.Ordinal);
            var both = sample.Key.EndsWith("-both", StringComparison.Ordinal);
            var timedBranch = sample.Key.Contains("-timed-right-", StringComparison.Ordinal);
            var expected = new SignalRightGeometry(island ? 0 : both ? 18 : 24, island || both ? 20 : 0,
                island ? null : both ? 18 : 24, !sharedMarking);
            expected = sample.Key switch
            {
                "six-recorded-timed-right-auxiliary-queue" => expected with { AuxiliaryInitialQueue = 2 },
                "six-recorded-timed-right-ordinary-width" => expected with { AuxiliaryLaneWidth = 3.15 },
                "six-recorded-timed-right-busy-width" => expected with { AuxiliaryLaneWidth = 3.05 },
                "six-recorded-timed-right-combined-width-arrival" => expected with { AuxiliaryLaneWidth = 3.2 },
                "five-recorded-timed-right-width" => expected with { AuxiliaryLaneWidth = 3.15 },
                _ => expected,
            };
            Check(exchanged.Approaches[0].RightTiming?.Geometry == expected && beta.Approaches[0].RightTiming?.Geometry == expected &&
                exchanged.Approaches[0].Lanes[^1].Turns == (SignalTurn.Through | SignalTurn.Right),
                sample.Key + " 노면표시·부가차로·교통섬 파일 왕복");
            if (sample.Key.EndsWith("-parallel-queue", StringComparison.Ordinal) ||
                sample.Key.EndsWith("-branch-queue", StringComparison.Ordinal) ||
                sample.Key.EndsWith("-timed-right-queue", StringComparison.Ordinal))
            {
                var approachRow = File.ReadLines(exchange).SkipWhile(line => line != "[Approaches]").Skip(1)
                    .First(line => line.StartsWith("1|", StringComparison.Ordinal)).Split('|');
                Check(approachRow[12] == "4" &&
                    exchanged.Approaches[0] is { UnassignedInitialQueue: null } && exchanged.Approaches[0].Lanes[1].Queue == 4,
                    sample.Key + " 접근로 초기대기 합계와 차로별 배정 보존");
            }
            if (timedBranch)
            {
                var leftBranch = input.Approaches.Count == 6;
                SignalBranchWindow? Window(SignalInput value) =>
                    leftBranch ? value.Stages[0].ThroughLeftWindow : value.Stages[0].ThroughRightWindow;
                Check(Window(exchanged) == new SignalBranchWindow(0, 15) && Window(beta) == Window(exchanged),
                    sample.Key + " 직진 분기 녹색 보존");
            }
            var recordedStage = timedBranch || input.Approaches.Count == 5;
            compared += CheckFiveLegExchangeStages(sample, movements, exchanged, beta, recordedStage ? 3 : 2);
            if (sample.Key == "six-aux" || sample.Key.Contains("-parallel-", StringComparison.Ordinal))
            {
                var manual = SignalAnalysis.Calculate(exchanged);
                var first = manual.ImportedMovementResults!.Where(move => move.ApproachId == 1).ToArray();
                var approach = input.Approaches[0];
                Near(first.Single(move => move.Code == "THOG").Demand, approach.Through.Equivalent(approach.Phf), 1e-9,
                    sample.Key + " 공용차로 편람 직진 수요 보존");
                Near(first.Where(move => move.Code is "RTOG" or "RTOR").Sum(move => move.Demand), approach.Right.Equivalent(approach.Phf), 1e-9,
                    sample.Key + " 공용차로 편람 우회전 수요 보존");
            }
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine($"제8장 5·6지 직·우 공용차로 대기공간 {summary.Count}건 · 베타 이동류 {compared}행 일치");
}

void CheckFiveLegManualPooledBranch(string directory)
{
    foreach (var legs in new[] { "five", "six" })
    {
        var source = SignalFiles.Read(Path.Combine(directory, legs + "-branch-ordinary.khcs"));
        var approach = source.Approaches[0];
        var geometry = source.FiveLegGeometry!;
        var branchVolume = new SignalVolume(88 * approach.Phf);
        var branch = legs == "five" ? new SignalBranchDemand(new(), branchVolume) : new(branchVolume, new());
        foreach (var (mainDemand, rightDemand, storage) in new[]
        {
            (600d, 100d, 0d), (40d, 100d, 0d), (40d, 140d, 0d), (40d, 0d, 0d), (600d, 100d, 24d),
        })
        {
            var entered = approach with
            {
                BranchDemand = branch, ProhibitRightOnRed = storage == 0, GreenArrival = null,
                Through = new(mainDemand * approach.Phf), Right = new(rightDemand * approach.Phf),
                Lanes = approach.Lanes.Select(lane => lane with { Width = 3, Queue = 0 }).ToArray(),
            };
            var input = source with
            {
                Approaches = [entered, ..source.Approaches.Skip(1)],
                FiveLegGeometry = geometry with
                {
                    Branches = geometry.Branches.Select(mark => mark.From == 1 ? mark with { Main = true } : mark).ToArray(),
                },
            };
            var result = SignalAnalysis.Calculate(input);
            var first = result.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToArray();
            var through = first.Single(row => row.Code == "THOG");
            var secondary = first.Single(row => row.Code == (legs == "five" ? "THROG" : "THLOG"));
            var mixedDemand = Math.Clamp((mainDemand + 88 - 1.2 * rightDemand) / 2, 0, mainDemand);
            var greenRight = rightDemand;
            if (storage > 0)
            {
                var discharge = 3600 * (storage / 7 + 1) / input.Cycle;
                var residual = mainDemand + 88 - 1.2 * rightDemand;
                mixedDemand = (residual + Math.Sqrt(residual * residual + 8 * 1.2 * rightDemand * discharge)) / 4;
                greenRight = rightDemand * (1 - discharge / mixedDemand);
            }
            var poolDemand = mainDemand + 88 - mixedDemand;
            var baseCapacity = 2200 * (legs == "five" ? 31.7 : 29.7) / input.Cycle;
            var mixedCapacity = mixedDemand > 0 ? baseCapacity * mixedDemand / (mixedDemand + 1.2 * greenRight) : 0;
            Near(through.Demand, mainDemand, 1e-9, legs + " 주직진 수요 합계");
            Near(secondary.Demand, 88, 1e-9, legs + " 분기 수요");
            Near(secondary.Capacity, baseCapacity * 88 / poolDemand, 1e-7, legs + " 분기 배분 용량");
            Near(through.Capacity, mixedCapacity + baseCapacity * (poolDemand - 88) / poolDemand,
                1e-7, legs + " 주직진 합산 용량");
        }
    }
    Console.WriteLine("제8장 5·6지 공통 녹색 직진 분기 · 적색 우회전 허용 및 금지 수계산 10건 일치");
}

void CheckFiveLegManualRestrictedBranch(string directory)
{
    var scratch = Directory.CreateTempSubdirectory("khca-restricted-branch-");
    try
    {
        foreach (var legs in new[] { "five", "six" })
        {
            var source = SignalFiles.Read(Path.Combine(directory, legs + "-branch-ordinary.khcs"));
            var approach = source.Approaches[0];
            var geometry = source.FiveLegGeometry!;
            SignalBranchDemand Branch(double demand) => legs == "five" ? new(new(), new(demand)) : new(new(demand), new());
            var lanes = approach.Lanes.Select(lane => lane with { Width = 3, Queue = 0 }).ToArray();
            var entered = approach with
            {
                BranchDemand = Branch(88), ProhibitRightOnRed = true, GreenArrival = null,
                Through = new(600), Right = new(100),
                Lanes = [..lanes.Take(2), new(SignalTurn.Through, 2.9), ..lanes.Skip(2)],
            };
            var input = source with
            {
                Approaches = [entered, ..source.Approaches.Skip(1)],
                FiveLegGeometry = geometry with
                {
                    Branches = geometry.Branches.Select(mark => mark.From == 1 ? mark with { Main = true } : mark).ToArray(),
                },
            };
            var project = Path.Combine(scratch.FullName, legs + ".khcm26");
            SignalFiles.Write(project, input);
            var saved = SignalFiles.Read(project);
            Check(saved.Approaches[0].Lanes.SequenceEqual(entered.Lanes) && saved.Approaches[0].BranchDemand == entered.BranchDemand &&
                saved.FiveLegGeometry!.Branches.SequenceEqual(input.FiveLegGeometry.Branches), legs + " 방향별 차로 설정 왕복");

            var result = SignalAnalysis.Calculate(saved);
            var first = result.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToArray();
            var main = first.Single(row => row.Code == "THOG");
            var branch = first.Single(row => row.Code == (legs == "five" ? "THROG" : "THLOG"));
            const double poolRatio = 2 - .35 * (3 - 2.9);
            var onSharedLane = (600 + 88 - poolRatio * 120) / (1 + poolRatio);
            var inPool = 600 + 88 - onSharedLane;
            var perLane = 2200 * (legs == "five" ? 31.7 : 29.7) / source.Cycle;
            var branchCapacity = poolRatio * perLane * 88 / inPool;
            Near(main.Demand, 600, 1e-9, legs + " 주 직진 수요");
            Near(branch.Demand, 88, 1e-9, legs + " 분기 수요");
            Near(branch.Capacity, branchCapacity, 1e-9, legs + " 좁은 직진차로를 포함한 분기 용량");
            Near(main.Capacity, poolRatio * perLane - branchCapacity + perLane * onSharedLane / (onSharedLane + 120),
                1e-9, legs + " 좁은 직진차로를 포함한 주 직진 용량");
            foreach (var (mainFlow, rightFlow, bothBranchLanes) in new[]
            {
                (100d, 100d, false), (600d, 100d, false), (600d, 0d, false), (600d, 100d, true),
            })
            {
                var branchFlow = bothBranchLanes ? 1800 : 1000;
                var resultWithBottleneck = SignalAnalysis.Calculate(input with
                {
                    Approaches = [entered with { Through = new(mainFlow), Right = new(rightFlow), BranchDemand = Branch(branchFlow) },
                        ..source.Approaches.Skip(1)],
                    FiveLegGeometry = bothBranchLanes ? input.FiveLegGeometry with
                    {
                        Branches = [..input.FiveLegGeometry.Branches,
                            new(1, 3, Left: legs == "six", Right: legs == "five")],
                    } : input.FiveLegGeometry,
                });
                var moves = resultWithBottleneck.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToArray();
                var mainResult = moves.Single(row => row.Code == "THOG");
                var branchResult = moves.Single(row => row.Code == (legs == "five" ? "THROG" : "THLOG"));
                var mainOnlyRatio = bothBranchLanes ? 0 : poolRatio - 1;
                var sharedMain = Math.Max(0, (mainFlow - mainOnlyRatio * 1.2 * rightFlow) / (1 + mainOnlyRatio));
                var sharedCapacity = sharedMain > 0 ? perLane * sharedMain / (sharedMain + 1.2 * rightFlow) : 0;
                Near(mainResult.Demand, mainFlow, 1e-9, legs + " 과포화 분기와 주 직진의 수요 보존");
                Near(branchResult.Demand, branchFlow, 1e-9, legs + " 과포화 분기의 수요 보존");
                Near(mainResult.Capacity, mainOnlyRatio * perLane + sharedCapacity, 1e-9, legs + " 분기 제약 적용 후 주 직진 용량");
                Near(branchResult.Capacity, (poolRatio - mainOnlyRatio) * perLane, 1e-9, legs + " 분기 이용차로 용량");
            }
            foreach (var (mainFlow, storage, separates) in new[] { (600d, 24d, false), (600d, 0d, false), (100d, 24d, true) })
            {
                var rtorInput = input with
                {
                    Approaches = [entered with
                    {
                        Through = new(mainFlow), BranchDemand = Branch(1000), ProhibitRightOnRed = false,
                        RightTiming = storage > 0 ? entered.RightTiming : entered.RightTiming! with { StorageMetres = 0, Geometry = null },
                    }, ..source.Approaches.Skip(1)],
                };
                SignalFiles.Write(project, rtorInput);
                var rtor = SignalAnalysis.Calculate(SignalFiles.Read(project));
                var moves = rtor.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToArray();
                var mainResult = moves.Single(row => row.Code == "THOG");
                var branchResult = moves.Single(row => row.Code == (legs == "five" ? "THROG" : "THLOG"));
                const double mainOnlyRatio = .965;
                var sharedThrough = mainFlow / (1 + mainOnlyRatio);
                var greenRight = 0d;
                if (!separates)
                {
                    var storageDischarge = 3600 * (storage / 7 + 1) / source.Cycle;
                    var residual = mainFlow - mainOnlyRatio * 120;
                    sharedThrough = (residual + Math.Sqrt(residual * residual +
                        4 * (1 + mainOnlyRatio) * mainOnlyRatio * 120 * storageDischarge)) / (2 * (1 + mainOnlyRatio));
                    greenRight = 100 * (1 - storageDischarge / sharedThrough);
                }
                var firstApproach = rtor.Approaches.Single(row => row.Direction == entered.Direction);
                var lanewise = firstApproach.LaneAllocation!;
                var rightLane = lanewise.Single(row => row.Turns.HasFlag(SignalTurn.Right));
                Check(rightLane.Auxiliary == separates, legs + " 대기공간에 따른 우회전 차로 분리");
                Near(separates ? lanewise.Single(row => row.Turns == SignalTurn.Through).Through : rightLane.Through,
                    sharedThrough, 1e-7, legs + " 적색 우회전 허용 주 직진 배정량");
                if (!separates) Near(rightLane.SharedGreenRight, greenRight, 1e-7, legs + " 녹색 우회전 배정량");
                Near(mainResult.Demand, mainFlow, 1e-9, legs + " 적색 우회전 허용 주 직진 수요");
                Near(branchResult.Demand, 1000, 1e-9, legs + " 적색 우회전 허용 분기 수요");
                Near(mainResult.Capacity, perLane * (mainOnlyRatio + sharedThrough / (sharedThrough + 1.2 * greenRight)),
                    1e-7, legs + " 적색 우회전 허용 주 직진 용량");
                Near(branchResult.Capacity, perLane, 1e-9, legs + " 적색 우회전 허용 분기 용량");
            }
        }
        Console.WriteLine("제8장 5·6지 공통 녹색 · 방향별 직진차로가 다른 배치 적색 우회전 허용·금지 수계산 16건 및 자체 파일 왕복");
    }
    finally
    {
        scratch.Delete(true);
    }
}

void CheckSixLegBetaCommonAndTimedBranch(string directory)
{
    var scratch = Directory.CreateTempSubdirectory("khca-beta-common-timed-");
    try
    {
        foreach (var (name, cycle, openDelay, openLos, recordedDelay, recordedLos) in new[]
        {
            ("six-parallel", 198d, 77.099691201634229, "E", 100.38775352741717, "F"),
            ("six-parallel-low", 198d, 66.228858293767971, "D", 79.169531329907684, "E"),
            ("six-parallel-busy", 198d, 133.11830874806569, "F", 402.55070829389638, "FF"),
            ("six-separate", 220d, 92.864119120868281, "E", 128.98802518419308, "F"),
            ("six-separate-low", 220d, 77.695270728668021, "E", 92.767206284443489, "E"),
            ("six-separate-busy", 220d, 245.50005453002152, "FF", 481.37677840038941, "FF"),
            ("six-parallel-both-mark", 198d, 123.42904062876664, "F", 270.60145395103251, "FF"),
            ("six-parallel-narrow", 198d, 77.64947322468575, "E", 79.023743715968251, "E"),
            ("six-parallel-timed-only", 198d, 73.55376201016054, "E", 76.058860207670435, "E"),
            ("six-separate-both-mark", 220d, 160.4507387295624, "F", 331.977127779616, "FF"),
            ("six-separate-narrow", 220d, 94.390902050026426, "E", 92.280371907427138, "E"),
            ("six-separate-timed-only", 220d, 85.816324331293387, "E", 88.036663265284631, "E"),
            ("six-parallel-arrival", 198d, 65.56653862143196, "D", 89.722975598719373, "E"),
            ("six-parallel-both", 198d, 65.6655141130304, "D", 85.4267060282152, "E"),
            ("six-parallel-left", 198d, 77.190102436741583, "E", 100.46785368979853, "F"),
            ("six-parallel-shared", 198d, 77.395740849441367, "E", 101.7721957885972, "F"),
            ("six-parallel-through", 198d, 77.198666693232667, "E", 96.091483956912981, "E"),
            ("six-parallel-unassigned", 198d, 79.443032323842672, "E", 126.3886137258955, "F"),
            ("six-separate-arrival", 220d, 79.18484612506542, "E", 115.11807144092217, "F"),
            ("six-separate-both", 220d, 78.99359290375925, "E", 119.10485602493057, "F"),
            ("six-separate-left", 220d, 92.9748216312957, "E", 129.08626765897404, "F"),
            ("six-separate-shared", 220d, 93.07646700510746, "E", 139.28671180340615, "F"),
            ("six-separate-through", 220d, 92.672865899562112, "E", 132.97480976820145, "F"),
            ("six-separate-unassigned", 220d, 99.317798127989064, "E", 166.63828728929309, "F"),
        })
        {
            var source = SignalFiles.Read(Path.Combine(directory, name + ".khcs"));
            var path = Path.Combine(scratch.FullName, name + ".khcs");
            SignalFiles.WriteOfficial(path, source);
            foreach (var input in new[] { source, SignalFiles.Read(path) })
            {
                Match(SignalAnalysis.CalculateKhcsBetaComparison(input), "open", openDelay, openLos);
                Match(SignalAnalysis.CalculateKhcsRecordedBranchComparison(input), "recorded", recordedDelay, recordedLos);
            }

            void Match(SignalResult result, string stage, double expectedDelay, string los)
            {
                Check(result.Cycle == cycle && result.Los == los, name + " 베타 주기와 등급");
                Near(result.Delay, expectedDelay, 1e-9, name + " 베타 교차로 지체");
                CheckFiveLegMovements(result, Path.Combine(directory, name + "-" + stage + ".csv"), name);
            }
        }
        Console.WriteLine("제8장 6지 공통·별도 녹색 혼합 · 베타 열기·기종점 반영·교환 이동류 2,400행 일치");
    }
    finally
    {
        scratch.Delete(true);
    }
}

void CheckSixLegManualCommonAndTimedBranch(string directory)
{
    var source = SignalFiles.Read(Path.Combine(directory, "six-timed-right-ordinary.khcs"));
    var a = source.Approaches[0];
    var geometry = source.FiveLegGeometry!;
    foreach (var overlaps in new[] { false, true })
    {
        var firstStage = source.Stages[0] with
        {
            ThroughLeftWindow = new(0, source.Stages[0].Green), ThroughRightWindow = overlaps ? new(5, 18) : null,
            AdditionalThroughLeftWindows = null, AdditionalThroughRightWindows = null,
        };
        var entered = a with
        {
            ProhibitRightOnRed = true, GreenArrival = null,
            Through = new(600 * a.Phf), Right = new(100 * a.Phf),
            BranchDemand = new(new(88 * a.Phf), new(150 * a.Phf)),
            Lanes = [a.Lanes[0], a.Lanes[1] with { Width = 3 }, new(SignalTurn.Through, 2.9), a.Lanes[^1] with { Width = 3 }],
        };
        var marks = geometry.Branches.Where(row => row.From != 1).Append(
            new(1, 2, Left: true, Right: !overlaps, Main: true));
        if (overlaps) marks = marks.Append(new(1, 3, Left: false, Right: true));
        var phases = geometry.Phases.ToArray();
        phases[0] = phases[0] with { LeftBranch = true, RightBranch = overlaps };
        var stages = source.Stages.ToArray();
        stages[0] = firstStage;
        var input = source with
        {
            Approaches = [entered, ..source.Approaches.Skip(1)],
            Stages = overlaps ? stages : [..stages, new() { Green = 18, Yellow = 3, AllRed = 1 }],
            FiveLegGeometry = geometry with
            {
                Branches = marks.ToArray(),
                Phases = overlaps ? phases : [..phases, new(phases.Length + 1, 1, false, false, SignalThroughRoutes.Right)],
            },
        };
        var result = SignalAnalysis.Calculate(input);
        var moves = result.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToArray();
        var main = moves.Single(row => row.Code == "THOG");
        var common = moves.Single(row => row.Code == "THLOG");
        var timed = moves.Single(row => row.Code == "THROG");
        var mainOnlySupplyRatio = overlaps ? 0 : .965;
        var pureLaneRatio = 1 + mainOnlySupplyRatio;
        var mainOnShared = (600 + 88 - pureLaneRatio * 120) / (1 + pureLaneRatio);
        var pureLaneDemand = 600 + 88 - mainOnShared;
        var perLaneCapacity = 2200 * (firstStage.Green - 2.3 + 2) / input.Cycle;
        var commonCapacity = perLaneCapacity * pureLaneRatio * 88 / pureLaneDemand;
        var mixedCapacity = perLaneCapacity * mainOnShared / (mainOnShared + 120);
        Near(main.Demand, 600, 1e-9, "6지 녹색이 다른 분기의 주 직진 수요");
        Near(common.Demand, 88, 1e-9, "6지 공통 녹색 분기의 수요");
        Near(timed.Demand, 150, 1e-9, "6지 별도 녹색 분기의 수요");
        Near(main.Capacity, perLaneCapacity * pureLaneRatio - commonCapacity + mixedCapacity, 1e-9,
            "6지 공통 녹색 분기가 포함된 주 직진 용량");
        Near(common.Capacity, commonCapacity, 1e-9, "6지 공통 녹색 분기의 용량");
        Near(timed.Capacity, 2200 * (overlaps ? .965 : 1) * 17.7 / input.Cycle, 1e-9,
            "6지 별도 녹색 분기의 용량");

        if (overlaps)
        {
            try
            {
                _ = SignalAnalysis.Calculate(input with
                {
                    FiveLegGeometry = input.FiveLegGeometry with
                    {
                        Branches = [..geometry.Branches.Where(row => row.From != 1),
                            new(1, 2, Left: true, Right: true, Main: true)],
                    },
                });
                throw new InvalidOperationException("서로 다른 녹색이 겹치는 같은 차로의 분기 계산을 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("서로 다른 유효녹색이 겹칩니다", StringComparison.Ordinal)) { }
        }
    }
    Console.WriteLine("제8장 6지 공통·별도 녹색 혼합 · 전용 현시와 별도 차로 부분 중첩 수계산 2건");
}

void CheckFiveLegManualTimedSharedThrough(string directory)
{
    var scratch = Directory.CreateTempSubdirectory("khca-timed-shared-through-");
    try
    {
        foreach (var legs in new[] { "five", "six" })
        {
            var source = SignalFiles.Read(Path.Combine(directory, legs + "-timed-right-ordinary.khcs"));
            var approach = source.Approaches[0];
            var geometry = source.FiveLegGeometry!;
            var isSix = legs == "six";
            var route = isSix ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
            var branchVolume = new SignalVolume(88 * approach.Phf);
            var branch = isSix ? new SignalBranchDemand(branchVolume, new()) : new(new(), branchVolume);
            var timedLane = approach.Lanes[1] with { Width = 3, Queue = 4,
                BranchQueue = isSix ? new(0, 4, 0) : new(0, 0, 4) };
            var firstStage = source.Stages[0] with
            {
                ThroughLeftWindow = null, ThroughRightWindow = null,
                AdditionalThroughLeftWindows = null, AdditionalThroughRightWindows = null,
            };
            foreach (var prohibitRight in new[] { true, false })
            {
                var entered = approach with
                {
                    BranchDemand = branch, ProhibitRightOnRed = prohibitRight, GreenArrival = null,
                    Through = new(600 * approach.Phf), Right = new(100 * approach.Phf),
                    Lanes = [approach.Lanes[0], timedLane, approach.Lanes[2] with { Width = 3, Queue = 0 }],
                };
                var input = source with
                {
                    Approaches = [entered, ..source.Approaches.Skip(1)],
                    Stages = [firstStage, ..source.Stages.Skip(1), new() { Green = 18, Yellow = 3, AllRed = 1 }],
                    FiveLegGeometry = geometry with
                    {
                        Branches = geometry.Branches.Select(mark => mark.From == 1 ? mark with { Main = true } : mark).ToArray(),
                        Phases = [geometry.Phases[0] with { LeftBranch = false, RightBranch = false }, ..geometry.Phases.Skip(1),
                            new(geometry.Phases.Count + 1, 1, false, false, route)],
                    },
                };
                var project = Path.Combine(scratch.FullName, legs + ".khcm26");
                SignalFiles.Write(project, input);
                var saved = SignalFiles.Read(project);
                var result = SignalAnalysis.Calculate(saved);
                var first = result.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToArray();
                var main = first.Single(row => row.Code == "THOG");
                var branchResult = first.Single(row => row.Code == (isSix ? "THLOG" : "THROG"));
                var movementGroup = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == route);
                var mixedFlow = (600 - 120) / 2d;
                var greenRight = 100d;
                if (!prohibitRight)
                {
                    var discharge = 3600 * (entered.RightTiming!.StorageMetres / 7 + 1) / input.Cycle;
                    mixedFlow = (480 + Math.Sqrt(480 * 480 + 8 * 120 * discharge)) / 4;
                    greenRight = 100 * (1 - discharge / mixedFlow);
                }
                var mainCap = 2200 * (firstStage.Green - 2.3 + 2) / input.Cycle;
                Near(main.Demand, 600, 1e-9, legs + " 분리 녹색 주 직진 수요");
                Near(main.Capacity, mainCap * (1 + mixedFlow / (mixedFlow + 1.2 * greenRight)), 1e-7, legs + " 분리 녹색 주 직진 용량");
                Near(branchResult.Demand, 88, 1e-9, legs + " 분리 녹색 분기 수요");
                Near(branchResult.Capacity, 2200 * 17.7 / input.Cycle, 1e-9, legs + " 분리 녹색 분기 용량");
                Check(saved.Approaches[0].Lanes[1].BranchQueue == timedLane.BranchQueue &&
                    movementGroup.QueueDelay > 0, legs + " 방향별 초기대기 저장과 분기 대기행렬지체");
                Near(result.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).QueueDelay,
                    0, 1e-9, legs + " 초기대기를 주 직진에 중복 적용하지 않음");
            }
        }
        Console.WriteLine("제8장 5·6지 분리 녹색 · 분기 겸용 직진차로와 직·우 공용차로 수계산 4건 및 자체 파일 왕복");
    }
    finally
    {
        scratch.Delete(true);
    }
}

void CheckFiveLegManualSeparatedBranch(string directory)
{
    var scratch = Directory.CreateTempSubdirectory("khcm-manual-right-branch-");
    try
    {
        foreach (var (file, width, branchVolume, rightOverride) in new[]
        {
            ("five-timed-right-ordinary", 3d, new SignalVolume(70, 10), (double?)null),
            ("five-timed-right-queue", 3d, new SignalVolume(70, 10), null),
            ("six-timed-right-ordinary", 2.9, new SignalVolume(70, 10), null),
            ("six-timed-right-busy", 3d, new SignalVolume(280, 40), null),
            ("six-timed-right-ordinary", 3d, new SignalVolume(70, 10), 10d),
        })
        {
            var source = SignalFiles.Read(Path.Combine(directory, file + ".khcs"));
            var isSixLeg = source.Approaches.Count == 6;
            var approach = source.Approaches[0];
            var branch = isSixLeg ? new SignalBranchDemand(branchVolume, new()) : new(new(), branchVolume);
            var branchLane = approach.Lanes[1] with { Width = width };
            var input = source with
            {
                Approaches = [approach with { BranchDemand = branch, UpstreamSaturation = .6,
                    Lanes = [approach.Lanes[0], branchLane, ..approach.Lanes.Skip(2)],
                    Through = rightOverride.HasValue ? new(50) : approach.Through,
                    Right = rightOverride is double right ? new(right) : approach.Right }, ..source.Approaches.Skip(1)],
            };
            var project = Path.Combine(scratch.FullName, "manual.khcm26");
            SignalFiles.Write(project, input);
            var saved = SignalFiles.Read(project);
            Check(saved.Approaches[0].BranchDemand == branch, file + " 분기별 직접 교통량 보존");
            var result = SignalAnalysis.Calculate(saved);
            var first = result.ImportedMovementResults!.Where(move => move.ApproachId == 1).ToArray();
            var branchResult = first.Single(move => move.Code == (isSixLeg ? "THLOG" : "THROG"));
            var capacity = 2200 * (1 - .35 * (3 - width)) * 14.7 / source.Cycle;
            var demand = branchVolume.Equivalent(approach.Phf);
            var saturation = demand / capacity;
            var greenRatio = 14.7 / source.Cycle;
            var uniform = .5 * source.Cycle * Math.Pow(1 - greenRatio, 2) / (1 - Math.Min(1, saturation) * greenRatio);
            var variation = 1 - .91 * Math.Pow(.6, 2.68);
            const double period = .25;
            var incremental = 900 * period * (saturation - 1 +
                Math.Sqrt(Math.Pow(saturation - 1, 2) + 4 * variation * saturation / (capacity * period)));
            var queueFraction = branchLane.Queue == 0 ? 0 : Math.Min(1, branchLane.Queue / (capacity - demand) / period);
            var queueDelay = 1800 * (branchLane.Queue / capacity * queueFraction +
                Math.Max(0, branchLane.Queue / capacity + (saturation - 1) * period));
            var expectedDelay = saturation >= 1 ? uniform + incremental :
                (source.Cycle - 14.7) / 2 * queueFraction + (1 - queueFraction) * (uniform + incremental) + queueDelay;
            Near(branchResult.Demand, demand, 1e-9, file + " 분기 보정교통량");
            Near(branchResult.Capacity, capacity, 1e-9, file + " 분기 전용차로 용량");
            Near(branchResult.Delay, expectedDelay, 1e-9, file + " 분기 전용차로 지체");
            Near(first.Single(move => move.Code == "THOG").Demand, saved.Approaches[0].Through.Equivalent(approach.Phf), 1e-9, file + " 주 직진 수요");
            Near(first.Where(move => move.Code is "RTOG" or "RTOR").Sum(move => move.Demand),
                saved.Approaches[0].Right.Equivalent(approach.Phf), 1e-9, file + " 우회전 수요");
            if (rightOverride.HasValue)
                Near(first.Single(move => move.Code == "THOG").Capacity, 330, 1e-9, "6지 분기 전용차로와 분리된 주 직진 용량");
            if (file == "five-timed-right-ordinary")
            {
                var exchange = Path.Combine(scratch.FullName, "manual.khcs");
                SignalFiles.WriteOfficial(exchange, saved with
                {
                    Approaches = [saved.Approaches[0] with { UpstreamSaturation = null }, ..saved.Approaches.Skip(1)],
                });
                var restored = SignalFiles.Read(exchange);
                var reference = SignalAnalysis.CalculateKhcsRecordedBranchComparison(source);
                var exported = SignalAnalysis.CalculateKhcsRecordedBranchComparison(restored);
                Check(reference.ImportedMovementResults!.SequenceEqual(exported.ImportedMovementResults!),
                    "5지 직접 분기 입력 KHCS 기종점 교환");
            }
        }
    }
    finally { scratch.Delete(true); }
    Console.WriteLine("제8장 5·6지 직·우 공용차로와 분기 전용차로 5건 · 수요·용량·균일·증분·대기 지체 수계산");
}

int CheckFiveLegExchangeStages(IGrouping<string, string[]> sample, ILookup<(string, string), string[]> movements,
    SignalInput original, SignalInput savedByBeta, int stageCount = 4)
{
    Check(sample.Count() == stageCount, sample.Key + " 베타 계산 단계 수");
    var compared = 0;
    foreach (var row in sample)
    {
        var stagedInput = row[1] is "open" or "od" ? original : savedByBeta;
        var result = row[1] is "od" or "reopened-od"
            ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(stagedInput)
            : SignalAnalysis.CalculateKhcsBetaComparison(stagedInput);
        double Number(int index) => double.Parse(row[index], System.Globalization.CultureInfo.InvariantCulture);
        var label = $"{sample.Key} {row[1]}";
        Check(result.Los == row[4], label + " 서비스수준");
        Near(result.Cycle, Number(2), 1e-9, label + " 주기");
        Near(result.Delay, Number(3), 1e-9, label + " 교차로 지체");
        Near(result.Approaches.Sum(approach => approach.Demand), Number(5), 1e-9, label + " 교차로 보정교통량");
        compared += CheckFiveLegMovementRows(result, movements[(sample.Key, row[1])].ToArray(), label);
    }
    return compared;
}

void CheckFiveLegComparisonCases(string group, string[] exchangeCases)
{
    var movements = File.ReadLines(Path.Combine(fiveLegFolder, group + "-movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(row => row[0], row => row[1..]);
    SignalResult Compare(SignalInput input) => group == "beta-od" ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(input)
        : SignalAnalysis.CalculateKhcsBetaComparison(input);
    foreach (var line in File.ReadLines(Path.Combine(fiveLegFolder, group + "-summary.csv")).Skip(1))
    {
        var expected = line.Split(',');
        var fixture = group + "-" + expected[0];
        var project = SignalFiles.Read(Path.Combine(fiveLegFolder, fixture + ".khcs"));
        var compared = Compare(project);
        double Number(int index) => double.Parse(expected[index], System.Globalization.CultureInfo.InvariantCulture);
        if (group == "beta-arrival")
            Near(project.Approaches[0].GreenArrival, Number(5), 1e-9, fixture + " 수록 도착률");
        Check(compared.Los == expected[3] && compared.Cycle == Number(1), fixture + " 서비스수준과 주기");
        Near(compared.Delay, Number(2), 1e-9, fixture + " 교차로 지체");
        Near(compared.Approaches.Sum(approach => approach.Demand), Number(4), 1e-9, fixture + " 교차로 보정교통량");
        CheckFiveLegMovementRows(compared, movements[expected[0]].ToArray(), fixture);
        if (args.Length != 1 || !exchangeCases.Contains(expected[0])) continue;
        var ownProject = Path.Combine(args[0], fixture + ".khcm26");
        SignalFiles.Write(ownProject, project);
        var exchange = Path.Combine(args[0], fixture + "-export.khcs");
        SignalFiles.WriteOfficial(exchange, SignalFiles.Read(ownProject));
        var reopened = SignalFiles.Read(exchange).Approaches[0];
        var original = project.Approaches[0];
        Check(reopened.GreenArrival == original.GreenArrival && reopened.UnassignedInitialQueue == original.UnassignedInitialQueue &&
            reopened.Lanes.Select(lane => lane.Queue).SequenceEqual(original.Lanes.Select(lane => lane.Queue)),
            fixture + " 도착률·초기대기 자체·KHCS 저장과 재열기");
        CheckFiveLegMovementRows(Compare(SignalFiles.Read(exchange)), movements[expected[0]].ToArray(), fixture);
    }
}
var sixGeometry = six.FiveLegGeometry!;
Check(sixGeometry.Legs.Count == 6 && sixGeometry.Phases.All(phase => phase is { LeftBranch: true, RightBranch: true }) &&
    sixGeometry.Movements.Count == 30 && !sixGeometry.HasRecordedBranchDemand(), "6지 갈래와 양쪽 직진 분기");
var newSix = SignalFiveLegGeometry.NewSingleApproachPlan(6);
Check(newSix is { Cycle: 198, Approaches.Count: 6 }, "6지 새 분석 기본 현시와 주기");
var sixEdited = six with
{
    Approaches = six.Approaches.Select((approach, index) => index == 1 ? approach with
    {
        Through = new(210, 19), Phf = .92, Grade = 2,
        Lanes = approach.Lanes.Select((lane, laneIndex) => laneIndex == 1 ? lane with { Width = 2.9 } : lane).ToArray(),
    } : approach).ToArray(),
};
var sixSave = Directory.CreateTempSubdirectory("khcm26-six-leg-");
try
{
    var sixTimed = SignalFiles.Read(Path.Combine(fiveLegFolder, "six-timed.khcs"));
    Check(sixTimed.Stages[0] is { ThroughLeftWindow: { Start: 0, Green: 15 }, ThroughRightWindow: { Start: 15, Green: 15 } } &&
        sixTimed.Stages.Skip(1).All(stage => stage.ThroughLeftWindow is null && stage.ThroughRightWindow is null),
        "6지 KHCS 분기 신호의 서로 다른 녹색 시작과 종료");
    var sixTimedResult = SignalAnalysis.Calculate(sixTimed);
    Near(sixTimedResult.Delay, 70.07039816743071, 1e-9, "6지 분기 시간 입력의 베타 평균지체");
    CheckFiveLegMovements(sixTimedResult, Path.Combine(fiveLegFolder, "six.csv"), "6지 분기 시간 입력 베타 결과");

    var modified = sixTimed with
    {
        Stages = [sixTimed.Stages[0] with { ThroughLeftWindow = new(5.5, 13), ThroughRightWindow = new(16.5, 12) },
            .. sixTimed.Stages.Skip(1)],
    };
    var timedProject = Path.Combine(sixSave.FullName, "six-timed.khcm26");
    var timedExchange = Path.Combine(sixSave.FullName, "six-timed-export.khcs");
    SignalFiles.Write(timedProject, modified);
    SignalFiles.WriteOfficial(timedExchange, SignalFiles.Read(timedProject));
    var timedExchangeCopy = SignalFiles.Read(timedExchange);
    Check(timedExchangeCopy.Stages[0] is { ThroughLeftWindow: { Start: 5.5, Green: 13 }, ThroughRightWindow: { Start: 16.5, Green: 12 } } &&
        timedExchangeCopy.Approaches.Zip(modified.Approaches).All(pair => pair.First.RightTiming == pair.Second.RightTiming),
        "6지 분기 신호 편집 후 자체 및 KHCS 교환, 횡단보도 시간 유지");
    CheckFiveLegMovements(SignalAnalysis.Calculate(timedExchangeCopy), Path.Combine(fiveLegFolder, "six.csv"), "6지 분기 시간 편집 베타 결과");
    if (args.Length == 1)
        File.Copy(timedExchange, Path.Combine(args[0], "signal-six-timed-export.khcs"), overwrite: true);

    var repeated = SignalFiles.Read(Path.Combine(fiveLegFolder, "six-repeat.khcs"));
    Check(repeated.Stages[0].ThroughLeftWindow == new SignalBranchWindow(0, 5.5) &&
        repeated.Stages[0].AdditionalThroughLeftWindows?.SequenceEqual([new(15, 3.5)]) == true,
        "6지 본 현시에서 분리된 같은 분기 녹색 읽기");
    SignalFiles.Write(timedProject, repeated);
    SignalFiles.WriteOfficial(timedExchange, SignalFiles.Read(timedProject));
    var repeatedCopy = SignalFiles.Read(timedExchange);
    Check(repeatedCopy.Stages[0].ThroughLeftWindow == repeated.Stages[0].ThroughLeftWindow &&
        repeatedCopy.Stages[0].AdditionalThroughLeftWindows?.SequenceEqual([new(15, 3.5)]) == true &&
        repeatedCopy.Stages[0].ThroughRightWindow == new SignalBranchWindow(16.5, 12), "6지 본 현시 여러 녹색의 교환 왕복");
    CheckFiveLegMovements(SignalAnalysis.Calculate(repeatedCopy), Path.Combine(fiveLegFolder, "six.csv"), "6지 반복 분기 통합 베타 결과");
    if (args.Length == 1)
        File.Copy(timedExchange, Path.Combine(args[0], "signal-six-repeat-export.khcs"), overwrite: true);

    var recordedBranches = SignalFiles.Read(Path.Combine(fiveLegFolder, "six-od-unmarked.khcs"));
    Check(recordedBranches.FiveLegGeometry!.HasRecordedBranchDemand() &&
        recordedBranches.Approaches.All(approach => approach.BranchDemand is null), "6지 기종점 기록과 분석 교통량 구분");
    SignalFiles.Write(timedProject, recordedBranches);
    SignalFiles.WriteOfficial(timedExchange, SignalFiles.Read(timedProject));
    var recordedCopy = SignalFiles.Read(timedExchange);
    Check(recordedCopy.FiveLegGeometry!.Movements.Where(move => move.From == 1 && move.Kind is "TL" or "TR")
        .SequenceEqual([new(1, 3, "TL", true, 87, 13), new(1, 5, "TR", true, 46, 4)]), "6지 KHCS 기종점 교통량 왕복");
    Check(recordedCopy.Approaches[0].Through == new SignalVolume(90, 5), "6지 KHCS 접근로 직진 입력 유지");
    CheckFiveLegMovements(SignalAnalysis.Calculate(recordedCopy), Path.Combine(fiveLegFolder, "six.csv"), "6지 기종점 기록이 있는 베타 재열기 결과");
    if (args.Length == 1)
        File.Copy(timedExchange, Path.Combine(args[0], "signal-six-od-export.khcs"), overwrite: true);

    foreach (var (sample, input, delay, demand) in new[]
    {
        ("six", six, 70.07039816743071, 1166.4),
        ("six-edited", sixEdited, 76.610824911313614, 1326.5217391304348),
    })
    {
        var project = Path.Combine(sixSave.FullName, sample + ".khcm26");
        SignalFiles.Write(project, input);
        var ownCopy = SignalFiles.Read(project);
        Check(ownCopy.FiveLegGeometry!.Movements.SequenceEqual(sixGeometry.Movements), "6지 기종점 자체 프로젝트 왕복");
        var exchange = Path.Combine(sixSave.FullName, sample + ".khcs");
        SignalFiles.WriteOfficial(exchange, ownCopy);
        var officialCopy = SignalFiles.Read(exchange);
        Check(officialCopy.FiveLegGeometry!.Legs.SequenceEqual(sixGeometry.Legs) &&
            officialCopy.FiveLegGeometry.Phases.SequenceEqual(sixGeometry.Phases) &&
            officialCopy.FiveLegGeometry.Movements.Count == 30, "6지 KHCS 갈래와 분기 입출력");
        foreach (var (original, reopened) in input.Approaches.Zip(officialCopy.Approaches))
            Check(original == reopened with { Lanes = original.Lanes } && original.Lanes.SequenceEqual(reopened.Lanes),
                "6지 KHCS 차로폭·경사·PHF·교통량");
        var result = SignalAnalysis.Calculate(officialCopy);
        Check(result is { Cycle: 198, Los: "E" }, "6지 베타 신호주기와 서비스수준");
        Near(result.Delay, delay, 1e-9, "6지 베타 평균지체");
        Near(result.Approaches.Sum(approach => approach.Demand), demand, 1e-9, "6지 베타 보정교통량 합계");
        var count = CheckFiveLegMovements(result, Path.Combine(fiveLegFolder, sample + ".csv"), sample);
        Console.WriteLine($"제8장 6지 {sample} · 이동류 {count}건 · {result.Delay:F8}초/대 · LOS {result.Los}");
    }
    var entryCases = Path.Combine(fiveLegFolder, "EntryFlags");
    foreach (var (file, baseline, legCount, closedClock, cycle, delay, demand, los) in new[]
    {
        ("five-no-entry", "embedded.csv", 5, 3, 140d, 46.10017029958167, 2244d, "C"),
        ("six-no-entry", "six.csv", 6, 2, 198d, 70.4403260035339, 990d, "E"),
    })
    {
        var noEntry = SignalFiles.Read(Path.Combine(entryCases, file + ".khcs"));
        var entryProjectPath = Path.Combine(sixSave.FullName, file + ".khcm26");
        var entryExchangePath = Path.Combine(sixSave.FullName, file + ".khcs");
        SignalFiles.Write(entryProjectPath, noEntry);
        var entrySaved = SignalFiles.Read(entryProjectPath);
        SignalFiles.WriteOfficial(entryExchangePath, entrySaved);
        var noEntryRows = File.ReadLines(Path.Combine(fiveLegFolder, baseline)).Skip(1)
            .Where(row => !row.StartsWith("2,", StringComparison.Ordinal)).Select(row => row.Split(',')).ToArray();
        foreach (var project in new[] { noEntry, entrySaved, SignalFiles.Read(entryExchangePath),
            SignalFiles.Read(Path.Combine(entryCases, file + "-beta-resaved.khcs")) })
        {
            Check(!project.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2).HasEntry &&
                project.FiveLegGeometry.Phases[1].From == 2 && project.Stages[1].Green == noEntry.Stages[1].Green,
                file + " 진입이 닫힌 갈래의 기하와 현시 유지");
            var result = SignalAnalysis.CalculateKhcsBetaComparison(project);
            Check(result.Approaches.Count == legCount - 1 && result.Approaches.All(approach =>
                approach.Direction != SignalFiveLegGeometry.DirectionAt(closedClock)) &&
                result.Cycle == cycle && result.Los == los, file + " 진입 금지와 주기·서비스수준");
            Near(result.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 교차로 보정교통량");
            Near(result.Delay, delay, 1e-9, file + " 베타 교차로 지체");
            CheckFiveLegMovementRows(result, noEntryRows, file + " 베타 이동류");
            Near(SignalAnalysis.Calculate(project).Delay, result.Delay!.Value, 1e-9, file + " 편람 교차로 지체");
        }
    }
    foreach (var (file, baseline, entryAllowed, cycle, delay, demand, approachCount, los) in new[]
    {
        ("six-no-exit", "six.csv", true, 198d, 70.07039816743071, 1166.4, 6, "E"),
        ("six-closed", "six.csv", false, 198d, 70.4403260035339, 990d, 5, "E"),
        ("five-closed", "embedded.csv", false, 140d, 46.10017029958167, 2244d, 4, "C"),
    })
    {
        var closedExitInput = SignalFiles.Read(Path.Combine(entryCases, file + ".khcs"));
        var project = Path.Combine(sixSave.FullName, file + ".khcm26");
        var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
        SignalFiles.Write(project, closedExitInput);
        var saved = SignalFiles.Read(project);
        SignalFiles.WriteOfficial(exchange, saved);
        var reopened = SignalFiles.Read(exchange);
        var rows = File.ReadLines(Path.Combine(fiveLegFolder, baseline)).Skip(1)
            .Where(row => entryAllowed || !row.StartsWith("2,", StringComparison.Ordinal)).Select(row => row.Split(',')).ToArray();
        foreach (var input in new[] { closedExitInput, saved, reopened })
        {
            Check(input.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2) is { HasExit: false } leg && leg.HasEntry == entryAllowed,
                file + " 진입·진출 허용 두 속성의 왕복");
            Check(input.Approaches.Select(approach => (approach.Left, approach.Through, approach.Right)).SequenceEqual(
                closedExitInput.Approaches.Select(approach => (approach.Left, approach.Through, approach.Right))),
                file + " 원본 집계 교통량 보존");
            var beta = SignalAnalysis.CalculateKhcsBetaComparison(input);
            Check(beta.Approaches.Count == approachCount && beta.Cycle == cycle && beta.Los == los, file + " 베타 주기와 서비스수준");
            Near(beta.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 베타 보정교통량");
            Near(beta.Delay, delay, 1e-9, file + " 베타 평균접근지체");
            CheckFiveLegMovementRows(beta, rows, file + " 베타 이동류");
            try
            {
                SignalAnalysis.Calculate(input);
                throw new InvalidOperationException("진출 금지 조건의 편람 배분을 검증 없이 계산했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("진출이 금지되어", StringComparison.Ordinal)) { }
        }
    }
    foreach (var (file, demand, delay, los, odDemand, odDelay, cycle) in new[]
    {
        ("six-no-exit", 954d, 69.699811008965483, "D", 954d, 69.699811008965483, 198d),
        ("six-closed", 777.6, 70.08671556527834, "E", 777.6, 70.08671556527834, 198d),
        ("five-closed", 1673d, 46.670886654249095, "C", 1972d, 49.843686768858056, 140d),
    })
    {
        var timingReference = File.ReadLines(Path.Combine(entryCases, "od-optimization.csv")).Skip(1)
            .Select(line => line.Split(',')).Single(fields => fields[0] == file);
        var reopened = SignalFiles.Read(Path.Combine(entryCases, file + "-beta-resaved.khcs"));
        var native = Path.Combine(sixSave.FullName, file + "-resaved.khcm26");
        var official = Path.Combine(sixSave.FullName, file + "-resaved.khcs");
        SignalFiles.Write(native, reopened);
        var copied = SignalFiles.Read(native);
        SignalFiles.WriteOfficial(official, copied);
        foreach (var project in new[] { reopened, copied, SignalFiles.Read(official) })
        {
            Check(!project.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2).HasExit &&
                project.FiveLegGeometry.Legs.Single(leg => leg.Id == 1).KhcsFilteredExitTurns.HasFlag(SignalTurn.Left),
                file + " 베타에서 제거된 좌회전과 진출 금지 설정 보존");
            var compared = SignalAnalysis.CalculateKhcsBetaComparison(project);
            CheckFiveLegMovements(compared, Path.Combine(entryCases, file + "-beta-resaved.csv"), file + " 베타 재저장 이동류");
            Near(compared.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 베타 재저장 교통량");
            Near(compared.Delay, delay, 1e-9, file + " 베타 재저장 지체");
            Check(compared.Los == los, file + " 베타 재저장 서비스수준");
            CheckRecordedClosure(project);
        }
        CheckRecordedClosure(SignalFiles.Read(Path.Combine(entryCases, file + ".khcs")));

        void CheckRecordedClosure(SignalInput project)
        {
            var recorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(project);
            CheckFiveLegMovements(recorded, Path.Combine(entryCases, file + "-od.csv"), file + " 폐쇄 진출로 기종점 반영 이동류");
            Near(recorded.Approaches.Sum(approach => approach.Demand), odDemand, 1e-9, file + " 기종점 반영 교통량");
            Near(recorded.Delay, odDelay, 1e-9, file + " 기종점 반영 지체");
            Near(recorded.Cycle, cycle, 1e-9, file + " 기종점 반영 주기");
            Check(recorded.Los == los, file + " 기종점 반영 서비스수준");
            foreach (var minimumFirst in new[] { false, true })
            {
                var timing = SignalAnalysis.CompareKhcsFixedTiming(project, minimumFirst, useRecordedBranches: true);
                var expectedGreens = timingReference[minimumFirst ? 4 : 3].Split(';').Select(int.Parse);
                Check(timing.AnalysisError is null && timing.Allocation.Feasible == minimumFirst &&
                    timing.Allocation.Greens.SequenceEqual(expectedGreens), file + " 기종점 반영 고정 주기 녹색 배분 " + timing.AnalysisError);
                Near(timing.Original.Delay, odDelay, 1e-9, file + " 기종점 반영 기존 현시 지체");
                foreach (var (phase, ratio) in timing.PhaseInputs.Zip(timingReference[1].Split(';').Select(Parse)))
                    Near(phase.CriticalFlowRatio, ratio, 1e-9, file + " 기종점 반영 현시별 교통량비");
                foreach (var (phase, minimum) in timing.PhaseInputs.Zip(timingReference[2].Split(';').Select(Parse)))
                    Near(phase.MinimumGreen, minimum, 1e-9, file + " 기종점 반영 현시별 최소 녹색");
                if (!minimumFirst)
                {
                    Check(timing.Candidate is null, file + " 최소 녹색 미달 후보 제외");
                    continue;
                }
                var applied = timing.CandidateInput!;
                Check(applied.FiveLegGeometry!.Legs.SequenceEqual(project.FiveLegGeometry!.Legs) &&
                    applied.FiveLegGeometry.Movements.SequenceEqual(project.FiveLegGeometry.Movements), file + " 현시 적용 후 진출 설정과 기종점 보존");
                CheckOptimized(timing.Candidate!);
                foreach (var extension in new[] { "khcm26", "khcs" })
                {
                    var appliedPath = Path.Combine(sixSave.FullName, $"{file}-applied.{extension}");
                    if (extension == "khcs") SignalFiles.WriteOfficial(appliedPath, applied);
                    else SignalFiles.Write(appliedPath, applied);
                    var exchanged = SignalFiles.Read(appliedPath);
                    Check(!exchanged.FiveLegGeometry!.Legs.Single(leg => leg.Id == 2).HasExit &&
                        exchanged.FiveLegGeometry.Movements.ToHashSet().SetEquals(applied.FiveLegGeometry.Movements),
                        file + " 현시 적용 파일의 진출 설정과 기종점 보존");
                    CheckOptimized(SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchanged));
                }
            }

            void CheckOptimized(SignalResult optimized)
            {
                Near(optimized.Delay, Parse(timingReference[5]), 1e-9, file + " 기종점 반영 최적화 교차로 지체");
                Near(optimized.Cycle, cycle, 1e-9, file + " 최적화 주기 유지");
                Check(optimized.Los == timingReference[6], file + " 최적화 서비스수준");
                CheckFiveLegMovements(optimized, Path.Combine(entryCases, file + "-od-optimized.csv"), file + " 기종점 반영 최적화 이동류");
            }

            static double Parse(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        var manual = SignalAnalysis.Calculate(reopened);
        Check(manual.ImportedMovementResults!.All(row => !(row.ApproachId == 1 && row.Code == "LTOG") &&
            !(row.ApproachId == 3 && row.Code is "RTOG" or "RTOR")), file + " 편람 분석에서 진출이 닫힌 좌·우회전 제외");
        Near(manual.Approaches.Sum(approach => approach.Demand), demand, 1e-9, file + " 편람 분석의 허용 이동 보정교통량");
        var geometry = reopened.FiveLegGeometry!;
        var throughLeg = geometry.Legs.Single(leg => leg.Id == 5);
        var approachFive = manual.Approaches.Single(approach => approach.Direction == throughLeg.Direction);
        Check(approachFive.Groups.All(group => !group.Turns.HasFlag(SignalTurn.Through)),
            file + " 진출이 닫힌 직진은 수요와 차로 용량을 함께 제외");
        if (file == "six-no-exit")
        {
            var firstPermittedThrough = manual.Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
            Near(firstPermittedThrough.Capacity, 330, 1e-9, "허용 직진 용량");
            var factor = 1 - .91 * Math.Pow(120.8 / (330 + 275 + 851.6666666666666), 2.68);
            var uniform = 99 * Math.Pow(1 - .15, 2) / (1 - .3 * .15);
            Near(firstPermittedThrough.Delay, uniform + 225 * (-.7 + Math.Sqrt(.49 + 4 * factor * .3 / (330 * .25))),
                1e-9, "진출이 닫힌 좌회전의 용량을 제외한 직진 지체 수계산");
            var approachThree = reopened.Approaches[2];
            var restrictedSharedLane = reopened with
            {
                Approaches = [.. reopened.Approaches.Take(2), approachThree with
                {
                    Lanes = [.. approachThree.Lanes.Take(2), approachThree.Lanes[2] with { Turns = SignalTurn.Through | SignalTurn.Right }],
                }, .. reopened.Approaches.Skip(3)],
            };
            var restrictedSharedResult = SignalAnalysis.Calculate(restrictedSharedLane).Approaches[2];
            var permittedThrough = restrictedSharedResult.Groups.Single(group => group.Turns == SignalTurn.Through);
            Check(permittedThrough.Lanes.SequenceEqual(new[] { 2, 3 }) &&
                restrictedSharedResult.Groups.All(group => !group.Turns.HasFlag(SignalTurn.Right)),
                "진출이 닫힌 우회전과 직진 공용차로의 허용 직진 차로 공급");
            Near(permittedThrough.Capacity, 660, 1e-9, "차로 2개의 직진 용량");
        }
        var withOpenExit = reopened with
        {
            FiveLegGeometry = reopened.FiveLegGeometry! with
            {
                Legs = reopened.FiveLegGeometry!.Legs.Select(leg => leg.Id == 2 ? leg with { HasExit = true } : leg).ToArray(),
            },
        };
        SignalFiles.WriteOfficial(official, withOpenExit);
        var restored = SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(official));
        Check(restored.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "LTOG")
            is { Demand: 0, Capacity: > 0 }, file + " 진출 재개 시 허용 이동 복구 및 재저장 교통량 유지");
    }
    Console.WriteLine("제8장 진출 금지 조건의 베타 재저장 · 현시 표와 세부 구간 및 이동류 원시 결과 검증");
    Console.WriteLine("제8장 진출이 닫힌 5·6지 갈래 · 입력 저장·교환과 베타 원본 열기의 이동류 검증");
    Console.WriteLine("제8장 진입이 닫힌 5·6지 갈래 · 자체·KHCS 교환과 베타 재저장 원시 결과 검증");
    var branched = six with
    {
        Approaches = [six.Approaches[0] with
        {
            BranchDemand = new(new(50, 5), new(75)),
            Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through, 2.9),
                new(SignalTurn.Through), new(SignalTurn.Right)],
        }, .. six.Approaches.Skip(1)],
        FiveLegGeometry = sixGeometry with { Branches = [new(1, 3, true, false), new(1, 4, false, true)] },
    };
    var branchProject = Path.Combine(sixSave.FullName, "six-dedicated-through.khcm26");
    SignalFiles.Write(branchProject, branched);
    var branchCopy = SignalFiles.Read(branchProject);
    Check(branchCopy.Approaches[0].BranchDemand == branched.Approaches[0].BranchDemand &&
        branchCopy.FiveLegGeometry!.Branches.SequenceEqual(branched.FiveLegGeometry.Branches) &&
        branchCopy.FiveLegGeometry.Movements.SequenceEqual(sixGeometry.Movements), "6지 분기 수요·전용차로·원본 기종점의 저장과 재열기");
    var branchResult = SignalAnalysis.Calculate(branchCopy);
    var branchRows = branchResult.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToDictionary(row => row.Code);
    Near(branchRows["THOG"].Demand, 99, 1e-9, "6지 주 직진 보정수요");
    Near(branchRows["THLOG"].Demand, 59, 1e-9, "6지 직진(좌) 보정수요");
    Near(branchRows["THROG"].Demand, 75, 1e-9, "6지 직진(우) 보정수요");
    Near(branchRows["THOG"].Capacity, 330, 1e-9, "6지 주 직진 용량");
    Near(branchRows["THLOG"].Capacity, 318.45, 1e-9, "6지 직진(좌) 차로폭 보정 용량");
    Near(branchRows["THROG"].Capacity, 330, 1e-9, "6지 직진(우) 용량");
    var branchedApproach = branchResult.Approaches[0];
    Near(branchedApproach.Demand, 298.4, 1e-9, "6지 분기 포함 접근로 보정수요");
    Near(branchedApproach.Delay, branchRows.Values.Sum(row => row.Demand * row.Delay) / branchedApproach.Demand, 1e-9, "6지 이동류 지체 가중 집계");
    Check(branchResult.Volume == SignalAnalysis.Calculate(six).Volume + 130, "6지 분기 교통량 중복 또는 누락 방지");
    var leftBranch = branchedApproach.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Near(leftBranch.Green, 29.7, 1e-9, "6지 분기 직진 유효녹색");
    Near(leftBranch.UniformDelay, .5 * 198 * Math.Pow(1 - .15, 2) / (1 - 59 / 318.45 * .15),
        1e-9, "6지 직진(좌) 균일지체");
    Check(leftBranch.Lanes.SequenceEqual(new[] { 3 }), "6지 직진(좌) 전용차로");
    var overloadedBranch = SignalAnalysis.Calculate(branched with
    {
        Approaches = [branched.Approaches[0] with { BranchDemand = new(new(400), new(75)) }, .. branched.Approaches.Skip(1)],
    }).Approaches[0];
    Check(overloadedBranch.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left) is
        { Saturation: > 1, IncrementalDelay: > 50 }, "6지 직진(좌) 과포화는 해당 전용차로군에 반영");
    Near(overloadedBranch.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
        branchRows["THROG"].Capacity, 1e-9, "6지 직진(좌) 과포화 시 직진(우)의 전용차로 용량 유지");
    void CheckDirectBranchExchange(string sample, SignalInput project)
    {
        var exportPath = Path.Combine(sixSave.FullName, sample + ".khcs");
        SignalFiles.WriteOfficial(exportPath, project);
        var reopened = SignalFiles.Read(exportPath);
        var expected = project.Approaches[0].BranchDemand!;
        Check(reopened.Approaches[0].Through == project.Approaches[0].Through &&
            reopened.Approaches[0].BranchDemand is null, sample + " 베타 열기 집계 교통량");
        var recorded = reopened.FiveLegGeometry!.Movements.Where(move => move.From == 1).ToDictionary(move => move.Kind);
        Check(recorded["TL"] is { Active: true } left && left.Cars == expected.Left.Cars && left.Heavy == expected.Left.Heavy &&
            recorded["TR"] is { Active: true } right && right.Cars == expected.Right.Cars && right.Heavy == expected.Right.Heavy,
            sample + " 직접 입력한 분기별 승용차·중차량 기종점 보존");
        Check(reopened.Stages[0].ThroughLeftWindow == project.Stages[0].ThroughLeftWindow &&
            reopened.Stages[0].ThroughRightWindow == project.Stages[0].ThroughRightWindow,
            sample + " 분기별 녹색시간 보존");
        var recordedResult = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reopened);
        Near(recordedResult.Approaches.Sum(approach => approach.Demand),
            SignalAnalysis.Calculate(project).Approaches.Sum(approach => approach.Demand), 1e-9, sample + " 기종점 반영 교통량 총합");
        CheckFiveLegMovements(SignalAnalysis.CalculateKhcsBetaComparison(reopened), Path.Combine(fiveLegFolder, sample + "-open.csv"), sample);
        CheckFiveLegMovements(recordedResult, Path.Combine(fiveLegFolder, sample + "-recorded.csv"), sample);
        SignalMultilegTimingChecks.VerifyDirect(sample, project);
        if (args.Length == 1)
            File.Copy(exportPath, Path.Combine(args[0], Path.GetFileName(exportPath)), overwrite: true);
    }
    CheckDirectBranchExchange("six-direct-branch", branchCopy);
    SignalMultilegTimingChecks.VerifyDirect("six-direct-branch", branchCopy with
    {
        FiveLegGeometry = branchCopy.FiveLegGeometry! with
        {
            Movements = branchCopy.FiveLegGeometry.Movements.Select(move =>
                move.From == 1 && move.Kind is "TL" or "TR" ? move with { Cars = 900 } : move).ToArray(),
        },
    });
    var busBranch = branchCopy with
    {
        Approaches = [branchCopy.Approaches[0] with { BranchDemand = new(new(50, 5, 1), new(75)) }, .. branchCopy.Approaches.Skip(1)],
    };
    try
    {
        SignalFiles.WriteOfficial(Path.Combine(sixSave.FullName, "branch-bus.khcs"), busBranch);
        throw new InvalidOperationException("분기 버스 수요를 유실하는 KHCS 내보내기가 허용되었습니다.");
    }
    catch (InvalidDataException) { }
    try
    {
        SignalAnalysis.Calculate(branched with { FiveLegGeometry = branched.FiveLegGeometry with { Branches = [new(1, 3, true, false)] } });
        throw new Exception("6지 수요가 있는 분기에 이용 가능한 차로가 누락된 구성 허용");
    }
    catch (InvalidDataException) { }
    var shared = branched with
    {
        Approaches = [branched.Approaches[0] with
        {
            Lanes = [new(SignalTurn.Left), new(SignalTurn.Through, 2.9), new(SignalTurn.Right)],
        }, .. branched.Approaches.Skip(1)],
        FiveLegGeometry = sixGeometry with { Branches = [new(1, 2, true, true, Main: true)] },
    };
    SignalFiles.Write(branchProject, shared);
    var sharedCopy = SignalFiles.Read(branchProject);
    Check(sharedCopy.FiveLegGeometry!.Branches.SequenceEqual(shared.FiveLegGeometry.Branches), "6지 공용 직진 차로 저장과 재열기");
    var sharedResult = SignalAnalysis.Calculate(sharedCopy);
    var sharedGroup = sharedResult.Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
    var sharedRows = sharedResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 &&
        row.Code is "THOG" or "THLOG" or "THROG").ToArray();
    Check(sharedRows.Length == 3 && sharedGroup.Lanes.SequenceEqual(new[] { 2 }) &&
        branchResult.Volume == sharedResult.Volume, "6지 공용차로의 이동류·차로군 구분과 교통량 보존");
    Near(sharedGroup.Capacity, 318.45, 1e-9, "6지 공용차로 공급 용량");
    Near(sharedGroup.Demand, 233, 1e-9, "6지 공용차로 보정교통량");
    Near(sharedGroup.UniformDelay, .5 * 198 * Math.Pow(1 - .15, 2) / (1 - 233 / 318.45 * .15),
        1e-9, "6지 공용차로의 같은 녹색 균일지체");
    Near(sharedRows.Sum(row => row.Capacity), sharedGroup.Capacity, 1e-9, "6지 공용차로 용량 중복 방지");
    foreach (var row in sharedRows)
    {
        Near(row.Capacity, 318.45 * branchRows[row.Code].Demand / 233, 1e-9, "6지 공용차로 이동류별 용량");
        Near(row.Delay, sharedGroup.Delay, 1e-9, "6지 공용차로 이동류별 공동 지체");
    }
    foreach (var (leftWindow, rightWindow) in new (SignalBranchWindow?, SignalBranchWindow?)[]
    {
        (new(0, 30), new(0, 30)), (new(0, 30), null), (null, new(0, 30)),
    })
    {
        var sameMain = shared with { Stages = [shared.Stages[0] with { ThroughLeftWindow = leftWindow, ThroughRightWindow = rightWindow }, .. shared.Stages.Skip(1)] };
        SignalFiles.Write(branchProject, sameMain);
        var result = SignalAnalysis.Calculate(SignalFiles.Read(branchProject));
        var group = result.Approaches[0].Groups.Single(item => item.Turns == SignalTurn.Through);
        Near(group.Capacity, sharedGroup.Capacity, 1e-9, "6지 본 현시 전체와 명시한 분기 녹색의 공용차로 용량");
        Near(group.UniformDelay, sharedGroup.UniformDelay, 1e-9, "6지 본 현시 전체와 명시한 분기 녹색의 균일지체");
        Near(result.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THLOG" or "THROG").Sum(row => row.Capacity),
            group.Capacity, 1e-9, "6지 세 이동류에 배분한 한 차로의 용량");
    }
    try
    {
        SignalAnalysis.Calculate(shared with { Stages = [shared.Stages[0] with { ThroughLeftWindow = new(1, 29) }, .. shared.Stages.Skip(1)] });
        throw new Exception("본 현시 전체와 일치하지 않는 공용차로 녹색을 허용함");
    }
    catch (InvalidDataException) { }
    Console.WriteLine($"제8장 5·6지 주 직진·분기 공용 본 현시 · 용량 {sharedGroup.Capacity:F2}pcph");
    var zeroFlow = SignalAnalysis.Calculate(shared with
    {
        Approaches = [shared.Approaches[0] with { Through = new(), BranchDemand = new(new(), new()) }, .. shared.Approaches.Skip(1)],
    });
    foreach (var row in zeroFlow.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THLOG" or "THROG"))
        Near(row.Capacity, 318.45 / 3, 1e-9, "6지 공용차로 수요가 없는 때의 용량 배분");
    var mixed = branched with
    {
        FiveLegGeometry = sixGeometry with { Branches = [new(1, 3, true, false, Main: true), new(1, 4, false, true)] },
    };
    SignalFiles.Write(branchProject, mixed);
    var mixedResult = SignalAnalysis.Calculate(SignalFiles.Read(branchProject));
    var equalizedApproach = mixedResult.Approaches[0];
    var equalized = equalizedApproach.Groups.Single(group => group.ThroughRoutes == (SignalThroughRoutes.Main | SignalThroughRoutes.Left));
    Check(equalized.Lanes.SequenceEqual(new[] { 2, 3 }), "6지 주 직진 전용차로와 공용차로 차로군");
    Near(equalized.Capacity, 648.45, 1e-9, "6지 주 직진 전용차로와 공용차로 실제 용량");
    Near(equalized.Demand, 158, 1e-9, "6지 주 직진 전용차로와 공용차로 수요 보존");
    Near(equalized.Saturation, 158 / 648.45, 1e-9, "6지 전용·공용 평형 포화도");
    var mixedRows = mixedResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 &&
        row.Code is "THOG" or "THLOG" or "THROG").ToDictionary(row => row.Code);
    Near(mixedRows["THOG"].Capacity, 648.45 * 99 / 158, 1e-9, "6지 중복 없이 주 직진 용량 배분");
    Near(mixedRows["THLOG"].Capacity, 648.45 * 59 / 158, 1e-9, "6지 중복 없이 분기 용량 배분");
    Near(mixedRows.Values.Sum(row => row.Capacity), 978.45, 1e-9, "6지 분기 용량 합계 보존");
    Check(mixedResult.Volume == branchResult.Volume, "6지 주 직진의 차로군 간 수요 중복 방지");

    var restricted = SignalAnalysis.Calculate(mixed with
    {
        Approaches = [mixed.Approaches[0] with { BranchDemand = new(new(400), new(75)) }, .. mixed.Approaches.Skip(1)],
    }).Approaches[0];
    var forced = restricted.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Check(forced.Lanes.SequenceEqual(new[] { 3 }) && forced.Saturation > 1, "6지 분기 과포화로 공용차로가 실질 전용차로가 되는 경우");
    Near(forced.Demand, 400, 1e-9, "6지 과포화 이동류 수요 보존");
    Near(restricted.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Capacity,
        330, 1e-9, "6지 과포화 분기에서 주 직진은 전용차로 사용");
    var boundaryInput = mixed.Approaches[0];
    var boundary = SignalAnalysis.Calculate(mixed with
    {
        Approaches = [boundaryInput with
        {
            Through = new(100), BranchDemand = new(new(100), new(75)),
            Lanes = boundaryInput.Lanes.Select((lane, i) => i == 2 ? lane with { Width = 3 } : lane).ToArray(),
        }, .. mixed.Approaches.Skip(1)],
    }).Approaches[0];
    Check(boundary.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Lanes.SequenceEqual(new[] { 3 }) &&
        boundary.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Lanes.SequenceEqual(new[] { 2 }),
        "6지 균형 배분 경계에서 공용차로의 주 직진 잔여 수요 0");

    var chained = mixed with
    {
        Approaches = [mixed.Approaches[0] with
        {
            Through = new(110), BranchDemand = new(new(125), new(175)),
            Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
        }, .. mixed.Approaches.Skip(1)],
        FiveLegGeometry = sixGeometry with { Branches = [new(1, 2, true, false, Main: true), new(1, 3, true, true)] },
    };
    var connected = SignalAnalysis.Calculate(chained).Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
    Check(connected.Lanes.SequenceEqual(new[] { 2, 3 }) &&
        connected.ThroughRoutes == (SignalThroughRoutes.Main | SignalThroughRoutes.Left | SignalThroughRoutes.Right),
        "6지 교차하는 두 공용차로의 연쇄 교통량 배분");
    Near(connected.Saturation, 410d / 660, 1e-9, "6지 연쇄 공용차로 균형 포화도");
    var timed = branched with
    {
        Stages = [branched.Stages[0] with { ThroughLeftWindow = new(6, 18), ThroughRightWindow = new(0, 24) },
            .. branched.Stages.Skip(1)],
    };
    CheckDirectBranchExchange("six-direct-branch-timed", timed);
    SignalFiles.Write(branchProject, timed);
    var timedCopy = SignalFiles.Read(branchProject);
    Check(timedCopy.Stages[0].ThroughLeftWindow == new SignalBranchWindow(6, 18) &&
        timedCopy.Stages[0].ThroughRightWindow == new SignalBranchWindow(0, 24), "6지 분기별 녹색 구간 저장과 재열기");
    var timedResult = SignalAnalysis.Calculate(timedCopy);
    var timedGroups = timedResult.Approaches[0].Groups;
    var timedLeft = timedGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    var timedRight = timedGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right);
    Near(timedLeft.Green, 17.7, 1e-9, "6지 직진(좌) 별도 유효 녹색");
    Near(timedRight.Green, 23.7, 1e-9, "6지 직진(우) 별도 유효 녹색");
    var expectedLeftCapacity = 2200 * .965 * 17.7 / 198;
    Near(timedLeft.Capacity, expectedLeftCapacity, 1e-9, "6지 직진(좌) 별도 녹색 용량");
    Near(timedRight.Capacity, 2200 * 23.7 / 198, 1e-9, "6지 직진(우) 별도 녹색 용량");
    Near(timedLeft.UniformDelay, .5 * 198 * Math.Pow(1 - 17.7 / 198, 2) / (1 - 59 / expectedLeftCapacity * 17.7 / 198),
        1e-9, "6지 직진(좌) 별도 녹색 균일지체");
    Near(timedGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Capacity, 330, 1e-9,
        "6지 별도 분기 녹색 입력 후 주 직진 용량");
    var repeatedDedicated = timed with
    {
        Stages = [timed.Stages[0] with { ThroughLeftWindow = new(0, 5.5), AdditionalThroughLeftWindows = [new(15, 3.5)] },
            .. timed.Stages.Skip(1)],
    };
    var repeatedLeft = SignalAnalysis.Calculate(repeatedDedicated).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Near(repeatedLeft.Green, 8.4, 1e-9, "6지 분기 전용차로의 본 현시 녹색 두 구간에 각각 손실·연장 적용");
    Near(repeatedLeft.Capacity, 2200 * .965 * 8.4 / 198, 1e-9, "6지 분기 전용차로의 본 현시 분리 녹색 용량");
    try
    {
        SignalAnalysis.Calculate(repeatedDedicated with
        {
            Stages = [repeatedDedicated.Stages[0] with { AdditionalThroughLeftWindows = [new(5, 4)] },
                .. repeatedDedicated.Stages.Skip(1)],
        });
        throw new InvalidOperationException("같은 분기의 겹친 본 현시 녹색을 허용했습니다.");
    }
    catch (InvalidDataException) { }
    Check(timedResult.Cycle == branchResult.Cycle && timedResult.Volume == branchResult.Volume,
        "6지 별도 분기 녹색 입력 후 교차로 주기와 수요");
    foreach (var invalid in new[]
    {
        timed with { Stages = [timed.Stages[0] with { ThroughLeftWindow = new(16, 15) }, .. timed.Stages.Skip(1)] },
        timed with { Stages = [timed.Stages[0] with { ThroughLeftWindow = new(0, .2) }, .. timed.Stages.Skip(1)] },
        mixed with { Stages = timed.Stages },
    })
    {
        try
        {
            SignalAnalysis.Calculate(invalid);
            throw new Exception("본 현시 밖 분기 녹색, 유효 녹색 0 이하 또는 별도 녹색 공용차로 허용");
        }
        catch (InvalidDataException) { }
    }
    Console.WriteLine($"제8장 6지 별도 분기 녹색 · 유효녹색 {timedLeft.Green:F1}/{timedRight.Green:F1}초 · 용량 {timedLeft.Capacity:F2}/{timedRight.Capacity:F2}pcph");
    var sharedTimed = timed with
    {
        Stages = [timed.Stages[0] with { ThroughRightWindow = timed.Stages[0].ThroughLeftWindow }, .. timed.Stages.Skip(1)],
        Approaches = [branched.Approaches[0] with
        {
            Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
        }, .. branched.Approaches.Skip(1)],
        FiveLegGeometry = sixGeometry with { Branches = [new(1, 3, true, true)] },
    };
    var closedBranchApproach = sharedTimed.Approaches[0] with
    {
        Left = new(), Right = new(), BranchDemand = new(new(), new(75)),
    };
    var closedBranch = sharedTimed with
    {
        Stages = [sharedTimed.Stages[0] with { ThroughRightWindow = new(5, 18) }, .. sharedTimed.Stages.Skip(1)],
        FiveLegGeometry = sharedTimed.FiveLegGeometry! with
        {
            Legs = sharedTimed.FiveLegGeometry!.Legs.Select(leg => leg.Id == 3 ? leg with { HasExit = false } : leg).ToArray(),
        },
        Approaches = [closedBranchApproach, .. sharedTimed.Approaches.Skip(1).Select(approach =>
            approach with { Left = new(), Through = new(), Right = new() })],
    };
    var allowedBranch = SignalAnalysis.Calculate(closedBranch);
    Check(allowedBranch.ImportedMovementResults!.All(row => row.ApproachId != 1 || row.Code != "THLOG"),
        "닫힌 갈래로 향하는 직진 분기는 공용차로의 이동류 결과에서 제외");
    var branchCapacity = allowedBranch.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right);
    Near(branchCapacity.Capacity, 2200 * 17.7 / 198, 1e-9, "남은 분기의 공용차로 용량");
    foreach (var unassigned in new[] { false, true })
    {
        var queued = closedBranchApproach with
        {
            Lanes = closedBranchApproach.Lanes.Select((lane, index) => index == 2
                ? lane with { Queue = 1, BranchQueue = unassigned ? null : new SignalBranchQueue(0, 1, 0) }
                : lane).ToArray(),
        };
        try
        {
            SignalAnalysis.Calculate(closedBranch with { Approaches = [queued, .. closedBranch.Approaches.Skip(1)] });
            throw new InvalidOperationException("닫힌 분기의 초기대기 입력을 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("진출이 금지된 이동의 초기대기", StringComparison.Ordinal)) { }
    }
    var knownOpenQueue = closedBranchApproach.Lanes.Select((lane, index) => index == 2
        ? lane with { Queue = 1, BranchQueue = new SignalBranchQueue(0, 0, 1) } : lane).ToArray();
    var openQueueInput = closedBranch with
    {
        Approaches = [closedBranchApproach with { Lanes = knownOpenQueue }, .. closedBranch.Approaches.Skip(1)],
    };
    var queuedOpenBranch = SignalAnalysis.Calculate(openQueueInput);
    Check(queuedOpenBranch.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).QueueDelay > 0,
        "허용된 분기 방향의 관측 초기대기 보존");
    // A shortened KHCS plan can retain a branch with no displayed green.
    var closedWithoutGreen = openQueueInput with
    {
        FiveLegGeometry = openQueueInput.FiveLegGeometry! with
        {
            Phases = [openQueueInput.FiveLegGeometry!.Phases[0] with
            {
                LeftBranch = true,
                KhcsUnservedMainBranches = SignalThroughRoutes.Left,
            }, .. openQueueInput.FiveLegGeometry.Phases.Skip(1)],
        },
        Stages = [openQueueInput.Stages[0] with { ThroughLeftWindow = null }, .. openQueueInput.Stages.Skip(1)],
    };
    SignalFiles.Write(branchProject, closedWithoutGreen);
    var reopenedWithoutGreen = SignalFiles.Read(branchProject);
    var closedWithoutGreenResult = SignalAnalysis.Calculate(reopenedWithoutGreen);
    Check(reopenedWithoutGreen.FiveLegGeometry!.Phases[0].KhcsUnservedMainBranches == SignalThroughRoutes.Left &&
        closedWithoutGreenResult.ImportedMovementResults!.SequenceEqual(queuedOpenBranch.ImportedMovementResults!),
        "녹색 없는 진출 금지 분기의 설정을 저장하고 열린 분기의 교통량·용량·지체를 유지");
    Near(closedWithoutGreenResult.Delay, queuedOpenBranch.Delay!.Value, 1e-9, "녹색 없는 진출 금지 분기와 교차로 지체");
    try
    {
        SignalAnalysis.Calculate(reopenedWithoutGreen with
        {
            FiveLegGeometry = reopenedWithoutGreen.FiveLegGeometry with { Legs = sixGeometry.Legs },
        });
        throw new InvalidOperationException("열린 분기에 진입 녹색이 없는 상태에서 편람 분석을 허용했습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("직진 분기에 진입 녹색이 없습니다", StringComparison.Ordinal)) { }
    foreach (var (exit, allowRightBranch, keepMain, keepLeft, keepRight, green) in new[]
    {
        (3, false, true, false, false, 0d),
        (3, true, true, false, true, 17.7),
        (4, false, false, true, false, 17.7),
    })
    {
        var zeroAggregate = closedBranch with
        {
            FiveLegGeometry = closedBranch.FiveLegGeometry! with
            {
                Legs = closedBranch.FiveLegGeometry.Legs.Select(leg => leg with { HasExit = leg.Id != exit }).ToArray(),
                Branches = [new(1, 3, true, allowRightBranch)],
            },
            Stages = [closedBranch.Stages[0] with { ThroughRightWindow = allowRightBranch ? new(5, 18) : null },
                .. closedBranch.Stages.Skip(1)],
            Approaches = [closedBranchApproach with { Left = new(10), Through = new(), BranchDemand = null },
                .. closedBranch.Approaches.Skip(1)],
        };
        SignalFiles.Write(branchProject, zeroAggregate);
        var aggregateCopy = SignalFiles.Read(branchProject);
        Check(aggregateCopy.Approaches[0].BranchDemand is null, "집계 입력에서 사용자가 설정한 분기 분석 상태 보존");
        var throughRows = SignalAnalysis.Calculate(aggregateCopy).ImportedMovementResults!
            .Where(row => row.ApproachId == 1 && row.Code is "THOG" or "THLOG" or "THROG").ToArray();
        Check(throughRows.Any(row => row.Code == "THOG") == keepMain &&
            throughRows.Any(row => row.Code == "THLOG") == keepLeft &&
            throughRows.Any(row => row.Code == "THROG") == keepRight &&
            throughRows.All(row => row.Demand == 0), "교통량 0에서 통행 가능한 직진 방향의 결과만 유지");
        Near(throughRows.Sum(row => row.Capacity), (keepMain ? 330 : 0) + 2200 * green / 198, 1e-9,
            "교통량 0에서 열린 방향에만 실제 차로 용량 반영");
    }
    Console.WriteLine("제8장 편람 진출 금지 · 전용·공용차로 용량과 분기 방향별 초기대기 검증");
    var bothRoutes = SignalThroughRoutes.Left | SignalThroughRoutes.Right;
    SignalFiles.Write(branchProject, sharedTimed);
    var sharedTimedCopy = SignalFiles.Read(branchProject);
    var sharedTimedResult = SignalAnalysis.Calculate(sharedTimedCopy);
    var timedSharedLane = sharedTimedResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == bothRoutes);
    var timedSharedCapacity = 2200 * 17.7 / 198;
    Near(timedSharedLane.Demand, 134, 1e-9, "두 분기 공용차로 수요 보존");
    Near(timedSharedLane.Green, 17.7, 1e-9, "두 분기 공용차로의 동일 유효녹색");
    Near(timedSharedLane.Capacity, timedSharedCapacity, 1e-9, "동일 녹색을 쓰는 분기 공용차로 용량");
    Near(timedSharedLane.UniformDelay, .5 * 198 * Math.Pow(1 - 17.7 / 198, 2) / (1 - 134 / timedSharedCapacity * 17.7 / 198),
        1e-9, "두 분기 공용차로의 균일지체");
    Near(sharedTimedResult.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THLOG" or "THROG").Sum(row => row.Capacity),
        timedSharedLane.Capacity, 1e-9, "공용차로 이동류 용량 합계 보존");
    var expandedOverlap = Path.Combine(fiveLegFolder, "OverlappingBranchGreen");
    var expandedMovements = File.ReadLines(Path.Combine(expandedOverlap, "beta-expanded-movements.csv")).Skip(1)
        .Select(line => line.Split(',')).ToLookup(fields => (fields[0], fields[1]));
    foreach (var project in File.ReadLines(Path.Combine(expandedOverlap, "beta-expanded-summary.csv")).Skip(1)
        .Select(line => line.Split(',')).GroupBy(fields => fields[0]))
    {
        var source = SignalFiles.Read(Path.Combine(expandedOverlap, project.Key));
        var exchange = Path.Combine(sixSave.FullName, "expanded-overlap.khcs");
        SignalFiles.Write(branchProject, source);
        var stored = SignalFiles.Read(branchProject);
        SignalFiles.WriteOfficial(exchange, stored);
        foreach (var input in new[] { source, stored, SignalFiles.Read(exchange) })
        {
            var from = source.FiveLegGeometry!.Legs.Single(leg => leg.Id == 1).Direction;
            var original = source.Approaches.Single(approach => approach.Direction == from);
            var reopened = input.Approaches.Single(approach => approach.Direction == from);
            Check(original.Lanes.SequenceEqual(reopened.Lanes) && original.Through == reopened.Through && original.Right == reopened.Right &&
                original.RightTiming == reopened.RightTiming && original.ProhibitRightOnRed == reopened.ProhibitRightOnRed &&
                original.UnassignedInitialQueue == reopened.UnassignedInitialQueue && original.GreenArrival == reopened.GreenArrival &&
                source.FiveLegGeometry.Branches.SequenceEqual(input.FiveLegGeometry!.Branches) &&
                source.FiveLegGeometry.Movements.ToHashSet().SetEquals(input.FiveLegGeometry.Movements) &&
                input.Stages[0].ThroughLeftWindow == source.Stages[0].ThroughLeftWindow &&
                input.Stages[0].ThroughRightWindow == source.Stages[0].ThroughRightWindow, project.Key + " 공용차로·초기대기·분기 녹색 교환");
            foreach (var fields in project)
            {
                var mode = fields[1];
                var result = mode == "open" ? SignalAnalysis.CalculateKhcsBetaComparison(input) :
                    SignalAnalysis.CalculateKhcsRecordedBranchComparison(input);
                var label = project.Key + " " + mode;
                double Raw(string value) => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                Near(result.Delay, Raw(fields[2]), 1e-9, label + " 교차로 지체");
                Check(result.Los == fields[3], label + " 서비스수준");
                var reference = expandedMovements[(project.Key, mode)].ToArray();
                var actual = result.ImportedMovementResults!;
                Check(actual.Count == reference.Length, label + " 이동류 수");
                foreach (var row in reference)
                {
                    var movement = actual.Single(item => item.ApproachId == int.Parse(row[2]) && item.Code == row[3]);
                    Near(movement.Demand, Raw(row[4]), 1e-9, label + " " + row[3] + " 수요");
                    Near(movement.Capacity, Raw(row[5]), 1e-9, label + " " + row[3] + " 용량");
                    Near(movement.Delay, Raw(row[6]), 1e-9, label + " " + row[3] + " 지체");
                }
            }
        }
    }
    foreach (var (file, differentWindow, openDelay, recordedDelay, leftOnlyDelay, rightOnlyDelay) in
        new (string, SignalBranchWindow?, double, double, double, double)[]
    {
        ("overlap-shared-offset", new(5, 18), 69.757483557109182, 71.219456048769388, 70.430032337146812, 70.625489722376855),
        ("overlap-shared-nested", new(6, 17), 69.758160555658918, 71.275971725113791, 70.431066942657381, 70.684183792928152),
        ("overlap-shared-main", null, 69.8088407890637, 70.884408187121153, 70.572205894391786, 70.267010231265431),
    })
    {
        var overlap = sharedTimed with
        {
            Stages = [sharedTimed.Stages[0] with { ThroughRightWindow = differentWindow }, .. sharedTimed.Stages.Skip(1)],
        };
        SignalFiles.Write(branchProject, overlap);
        var saved = SignalFiles.Read(branchProject);
        Check(saved.Stages[0].ThroughLeftWindow == overlap.Stages[0].ThroughLeftWindow &&
            saved.Stages[0].ThroughRightWindow == differentWindow &&
            saved.Approaches[0].BranchDemand == overlap.Approaches[0].BranchDemand &&
            saved.FiveLegGeometry!.Branches.SequenceEqual(overlap.FiveLegGeometry!.Branches), file + " 겹친 녹색 프로젝트 저장");
        try
        {
            SignalAnalysis.Calculate(saved);
            throw new InvalidOperationException("일부만 겹치는 녹색을 편람 기준으로 계산했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("유효녹색이 겹칩니다", StringComparison.Ordinal)) { }
        var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
        SignalFiles.WriteOfficial(exchange, saved);
        var reimported = SignalFiles.Read(exchange);
        Check(reimported.Stages[0].ThroughLeftWindow == saved.Stages[0].ThroughLeftWindow &&
            reimported.Stages[0].ThroughRightWindow == differentWindow &&
            reimported.FiveLegGeometry!.Branches.SequenceEqual(saved.FiveLegGeometry!.Branches), file + " 겹친 녹색 KHCS 왕복");
        var beforeExport = SignalAnalysis.CalculateKhcsRecordedBranchComparison(saved);
        var afterExport = SignalAnalysis.CalculateKhcsRecordedBranchComparison(reimported);
        Check(beforeExport.ImportedMovementResults!.SequenceEqual(afterExport.ImportedMovementResults!) &&
            beforeExport.Delay == afterExport.Delay && beforeExport.Los == afterExport.Los, file + " KHCS 교환 전후 기종점 결과");
        var betaFolder = Path.Combine(fiveLegFolder, "OverlappingBranchGreen");
        var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, "beta", file + ".khcs"));
        Check(betaSaved.Stages[0].ThroughLeftWindow == saved.Stages[0].ThroughLeftWindow &&
            betaSaved.Stages[0].ThroughRightWindow == differentWindow &&
            betaSaved.FiveLegGeometry!.Branches.SequenceEqual(reimported.FiveLegGeometry.Branches), file + " 베타 재저장 녹색·차로 허용");
        CheckResult(SignalAnalysis.CalculateKhcsBetaComparison(reimported), "open", openDelay, "D");
        CheckResult(afterExport, "recorded", recordedDelay, "E");
        CheckResult(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen", openDelay, "D");
        var busyApproach = overlap.Approaches[0];
        var unknownQueue = busyApproach.Lanes.Select((lane, i) => i == 2 ? lane with { Queue = 1 } : lane).ToArray();
        try
        {
            SignalAnalysis.Calculate(overlap with
            {
                Approaches = [busyApproach with { Lanes = unknownQueue }, .. overlap.Approaches.Skip(1)],
            });
            throw new InvalidOperationException(file + " 두 분기 수요와 초기대기가 있는 겹친 녹색을 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("서로 다른 유효녹색이 겹칩니다", StringComparison.Ordinal)) { }

        var idleApproach = overlap.Approaches[0] with { BranchDemand = new(new(0), new(0)) };
        var idleInput = overlap with { Approaches = [idleApproach, .. overlap.Approaches.Skip(1)] };
        var idlePath = Path.Combine(sixSave.FullName, file + "-idle.khcm26");
        SignalFiles.Write(idlePath, idleInput);
        var idleSaved = SignalFiles.Read(idlePath);
        var idleResult = SignalAnalysis.Calculate(idleSaved);
        Check(idleSaved.Stages[0] == idleInput.Stages[0] with { Permissions = idleSaved.Stages[0].Permissions } &&
            idleSaved.FiveLegGeometry!.Branches.SequenceEqual(idleInput.FiveLegGeometry!.Branches), file + " 미사용 차로의 녹색과 방향 저장");
        var reference = SignalAnalysis.Calculate(idleInput with
        {
            FiveLegGeometry = idleInput.FiveLegGeometry! with { Branches = [] },
            Stages = [idleInput.Stages[0] with { ThroughLeftWindow = null, ThroughRightWindow = null }, .. idleInput.Stages.Skip(1)],
            Approaches = [idleApproach with { Lanes = idleApproach.Lanes.Where((_, index) => index != 2).ToArray() },
                .. idleInput.Approaches.Skip(1)],
        });
        Near(idleResult.Delay, reference.Delay!.Value, 1e-9, file + " 미사용 공용차로는 교차로 평균지체에 영향을 주지 않음");
        Check(idleResult.Los == reference.Los && idleResult.ImportedMovementResults!
            .Count(row => row.ApproachId == 1 && row.Code is "THLOG" or "THROG" && row is { Demand: 0, Capacity: 0, Delay: 0 }) == 2,
            file + " 미사용 두 분기의 원시 결과와 서비스수준");

        var idleExchange = Path.ChangeExtension(idlePath, ".khcs");
        SignalFiles.WriteOfficial(idleExchange, idleSaved);
        var idleReopened = SignalFiles.Read(idleExchange);
        Check(idleReopened.Stages[0].ThroughLeftWindow == idleSaved.Stages[0].ThroughLeftWindow &&
            idleReopened.Stages[0].ThroughRightWindow == differentWindow &&
            idleReopened.FiveLegGeometry!.Movements.Where(move => move.From == 1 && move.Kind is "TL" or "TR")
                .Count(move => move is { Cars: 0, Heavy: 0 }) == 2, file + " 미사용 두 분기의 KHCS 녹색 및 0 수요 왕복");
        var idleBeta = SignalAnalysis.CalculateKhcsBetaComparison(idleReopened);
        CheckFiveLegMovements(idleBeta, Path.Combine(betaFolder, file + "-idle-open.csv"), file + " 미사용 두 분기의 베타 결과");
        Near(idleBeta.Delay, openDelay, 1e-9, file + " 미사용 두 분기의 베타 교차로 지체");
        Check(idleBeta.Los == "D", file + " 미사용 두 분기의 베타 서비스수준");

        var idleLanes = idleApproach.Lanes.Select((lane, i) => i == 2
            ? lane with { Queue = 1, BranchQueue = new SignalBranchQueue(0, 1, 0) } : lane).ToArray();
        var observed = SignalAnalysis.Calculate(idleInput with
        {
            Approaches = [idleApproach with { Lanes = idleLanes }, .. idleInput.Approaches.Skip(1)],
        });
        Check(observed.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left)
            is { Demand: 0, Capacity: > 0, QueueDelay: > 0 }, file + " 도착 수요 0에서 방향별 초기대기 계산");

        foreach (var route in new[] { SignalThroughRoutes.Left, SignalThroughRoutes.Right })
        {
            var approach = overlap.Approaches[0];
            var branchDemand = approach.BranchDemand!;
            var single = overlap with
            {
                Approaches = [approach with
                {
                    BranchDemand = route == SignalThroughRoutes.Left ? branchDemand with { Right = new(0) } : branchDemand with { Left = new(0) },
                }, .. overlap.Approaches.Skip(1)],
            };
            var result = SignalAnalysis.Calculate(single);
            var active = result.Approaches[0].Groups.Single(group => group.Lanes.SequenceEqual(new[] { 3 }));
            var green = route == SignalThroughRoutes.Left ? 17.7 : (differentWindow?.Green ?? overlap.Stages[0].Green) - .3;
            var demand = route == SignalThroughRoutes.Left ? 59d : 75d;
            var capacity = 2200 * green / 198;
            Check(active.ThroughRoutes == route, file + " 겹친 녹색 공용차로의 실제 이용 방향");
            Near(active.Green, green, 1e-9, file + " 겹친 녹색의 유효녹색");
            Near(active.Capacity, capacity, 1e-9, file + " 겹친 녹색의 단독 방향 용량");
            Near(active.UniformDelay, 99 * Math.Pow(1 - green / 198, 2) / (1 - demand / 2200),
                1e-9, file + " 겹친 녹색의 단독 방향 균일지체");
            var idle = route == SignalThroughRoutes.Left ? "THROG" : "THLOG";
            Check(result.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == idle)
                is { Demand: 0, Capacity: 0 }, file + " 미사용 분기의 용량 중복 배정 방지");
            SignalBranchQueueChecks.Verify(single, route, file + " 단독 수요", 6, directional: true);
            var singleExchange = Path.Combine(sixSave.FullName, $"{file}-{route}.khcs");
            SignalFiles.WriteOfficial(singleExchange, single);
            var exchanged = SignalFiles.Read(singleExchange);
            Check(exchanged.Stages[0].ThroughLeftWindow == single.Stages[0].ThroughLeftWindow &&
                exchanged.Stages[0].ThroughRightWindow == single.Stages[0].ThroughRightWindow,
                file + " 단독 수요 KHCS 파일의 두 녹색 보존");
            var betaSingle = SignalAnalysis.CalculateKhcsRecordedBranchComparison(exchanged);
            Near(betaSingle.Delay, route == SignalThroughRoutes.Left ? leftOnlyDelay : rightOnlyDelay, 1e-9,
                file + " 단독 수요의 베타 기종점 반영 지체");
            Check(betaSingle.Los == "E", file + " 단독 수요의 베타 서비스수준");

            var singleApproach = single.Approaches[0];
            var unassignedQueues = singleApproach.Lanes.Select((lane, i) => i == 2 ? lane with { Queue = 1 } : lane).ToArray();
            try
            {
                SignalAnalysis.Calculate(single with { Approaches = [singleApproach with { Lanes = unassignedQueues }, .. single.Approaches.Skip(1)] });
                throw new InvalidOperationException("방향을 모르는 초기대기를 도착 수요가 있는 분기에 배정했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("이동 방향별 초기대기", StringComparison.Ordinal)) { }

            var oppositeQueue = route == SignalThroughRoutes.Left ? new SignalBranchQueue(0, 0, 1) : new SignalBranchQueue(0, 1, 0);
            var queues = singleApproach.Lanes.Select((lane, i) => i == 2 ? lane with { Queue = 1, BranchQueue = oppositeQueue } : lane).ToArray();
            try
            {
                SignalAnalysis.Calculate(single with { Approaches = [singleApproach with { Lanes = queues }, .. single.Approaches.Skip(1)] });
                throw new InvalidOperationException("겹친 녹색의 분기 초기대기를 무시했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("유효녹색이 겹칩니다", StringComparison.Ordinal)) { }
        }
        if (args.Length == 1)
        {
            File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
            File.Copy(branchProject, Path.Combine(args[0], file + ".khcm26"), overwrite: true);
        }

        void CheckResult(SignalResult result, string stage, double delay, string los)
        {
            CheckFiveLegMovements(result, Path.Combine(betaFolder, file + "-" + stage + ".csv"), file);
            Near(result.Delay, delay, 1e-9, file + " " + stage + " 베타 교차로 지체");
            Check(result.Cycle == 198 && result.Los == los, file + " " + stage + " 베타 주기 및 서비스수준");
        }
    }
    foreach (var (route, green, activeCode, idleCode, demand, file) in new[]
    {
        (SignalThroughRoutes.Left, 17.7, "THLOG", "THROG", 59d, "unused-right-different-green"),
        (SignalThroughRoutes.Right, 23.7, "THROG", "THLOG", 75d, "unused-left-different-green"),
    })
    {
        var firstApproach = sharedTimed.Approaches[0];
        var active = firstApproach.BranchDemand!;
        var scenario = sharedTimed with
        {
            Stages = timed.Stages,
            Approaches = [firstApproach with
            {
                BranchDemand = route == SignalThroughRoutes.Left ? active with { Right = new(0) } : active with { Left = new(0) },
            }, .. sharedTimed.Approaches.Skip(1)],
        };
        SignalFiles.Write(branchProject, scenario);
        var saved = SignalFiles.Read(branchProject);
        Check(saved.Approaches[0].BranchDemand == scenario.Approaches[0].BranchDemand &&
            saved.FiveLegGeometry!.Branches.Single() is { Left: true, Right: true, Main: false }, file + " 분기 허용 및 0 수요 보존");
        var result = SignalAnalysis.Calculate(saved);
        var lane = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == route);
        var capacity = 2200 * green / 198;
        Check(result.Cycle == 198 && lane.Lanes.SequenceEqual(new[] { 3 }), file + " 공용차로와 주기");
        Near(lane.Demand, demand, 1e-9, file + " 주행 방향 수요");
        Near(lane.Green, green, 1e-9, file + " 주행 방향 유효녹색");
        Near(lane.Capacity, capacity, 1e-9, file + " 공용차로 용량 보존");
        Near(lane.UniformDelay, .5 * 198 * Math.Pow(1 - green / 198, 2) / (1 - demand / capacity * green / 198),
            1e-9, file + " 식 8-4 균일지체");
        var rows = result.ImportedMovementResults!.Where(row => row.ApproachId == 1).ToDictionary(row => row.Code);
        Near(rows[activeCode].Capacity, capacity, 1e-9, file + " 사용 방향 용량");
        Check(rows[idleCode] is { Demand: 0, Capacity: 0 }, file + " 미사용 방향에 중복 용량 배정 방지");
        SignalBranchQueueChecks.Verify(saved, route, file, 6, directional: true);
        var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
        SignalFiles.WriteOfficial(exchange, saved);
        var khcs = SignalFiles.Read(exchange);
        Check(khcs.FiveLegGeometry!.Branches.Single() is { Left: true, Right: true, Main: false } &&
            khcs.Stages[0].ThroughRightWindow == new SignalBranchWindow(0, 24),
            file + " KHCS의 원래 공용차로와 현시 보존");
        var betaFolder = Path.Combine(fiveLegFolder, "UnusedBranchGreen");
        var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, "beta", file + ".khcs"));
        var betaOpen = SignalAnalysis.CalculateKhcsBetaComparison(khcs);
        var betaRecorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(khcs);
        var betaReopened = SignalAnalysis.CalculateKhcsBetaComparison(betaSaved);
        CheckFiveLegMovements(betaOpen, Path.Combine(betaFolder, file + "-open.csv"), file);
        CheckFiveLegMovements(betaRecorded, Path.Combine(betaFolder, file + "-recorded.csv"), file);
        CheckFiveLegMovements(betaReopened, Path.Combine(betaFolder, file + "-reopen.csv"), file);
        Near(betaOpen.Delay, 69.75385503497553, 1e-9, file + " 베타 열기 교차로 지체");
        Near(betaReopened.Delay, 69.75385503497553, 1e-9, file + " 베타 재열기 교차로 지체");
        Near(betaRecorded.Delay, route == SignalThroughRoutes.Left ? 70.424400627573718 : 70.282528057197055, 1e-9,
            file + " 베타 기종점 반영 교차로 지체");
        Check(betaOpen.Los == "D" && betaRecorded.Los == "E" && betaReopened.Los == "D", file + " 베타 교차로 서비스수준");
        if (args.Length == 1)
            File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
    }
    var sharedPhase = new SignalFilePhase(7, 1, false, false, bothRoutes);
    var disjointInPhase = sharedTimed with
    {
        Stages = [sharedTimed.Stages[0] with { ThroughLeftWindow = new(0, 10), ThroughRightWindow = new(14, 12) },
            .. sharedTimed.Stages.Skip(1)],
    };
    var disjointPhases = sharedTimed with
    {
        Stages = [sharedTimed.Stages[0] with { ThroughLeftWindow = null, ThroughRightWindow = new(0, 24) },
            .. sharedTimed.Stages.Skip(1), new SignalStage { Green = 18, Yellow = 3, AllRed = 1 }],
        FiveLegGeometry = sharedTimed.FiveLegGeometry with
        {
            Phases = [sixGeometry.Phases[0] with { LeftBranch = false }, .. sixGeometry.Phases.Skip(1),
                sharedPhase with { BranchOnly = SignalThroughRoutes.Left }],
        },
    };
    foreach (var (scenario, file, cycle, leftGreen, rightGreen) in new[]
    {
        (disjointInPhase, "shared-branch-disjoint-windows", 198d, 9.7, 11.7),
        (disjointPhases, "shared-branch-disjoint-phases", 220d, 17.7, 23.7),
    })
    {
        SignalFiles.Write(branchProject, scenario);
        var saved = SignalFiles.Read(branchProject);
        var result = SignalAnalysis.Calculate(saved);
        Near(result.Cycle, cycle, 1e-9, file + " 주기");
        var groups = result.Approaches[0].Groups;
        Check(groups.Count(group => group.Lanes.SequenceEqual(new[] { 3 })) == 2 &&
            groups.All(group => group.ThroughRoutes != bothRoutes), file + " 차로 3의 유효녹색 분리");
        CheckSplitRoute(SignalThroughRoutes.Left, leftGreen, 59);
        CheckSplitRoute(SignalThroughRoutes.Right, rightGreen, 75);
        var branchMovements = result.ImportedMovementResults!.Where(row => row.ApproachId == 1 && row.Code is "THLOG" or "THROG").ToArray();
        Near(branchMovements.Sum(row => row.Demand), 134, 1e-9, file + " 분기 수요 합계");
        Near(branchMovements.Sum(row => row.Capacity), 2200 * (leftGreen + rightGreen) / cycle, 1e-9, file + " 시간대별 용량 합계");

        var queued = saved.Approaches[0];
        try
        {
            SignalAnalysis.Calculate(saved with
            {
                Approaches = [queued with { Lanes = queued.Lanes.Select((lane, index) => index == 2 ? lane with { Queue = 1 } : lane).ToArray() },
                    .. saved.Approaches.Skip(1)],
            });
            throw new InvalidOperationException("공용차로의 분리 녹색에 방향을 모르는 초기대기를 배정했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("초기대기", StringComparison.Ordinal)) { }

        var splitQueues = new SignalBranchQueue(0, 2.5, 3.5);
        var queueInput = SetQueue(splitQueues);
        SignalFiles.Write(branchProject, queueInput);
        var queueSaved = SignalFiles.Read(branchProject);
        Check(queueSaved.Approaches[0].Lanes[2] is { Queue: 6, BranchQueue: var stored } && stored == splitQueues,
            file + " 방향별 초기대기 저장 및 재열기");
        var queuedGroups = SignalAnalysis.Calculate(queueSaved).Approaches[0].Groups;
        foreach (var (route, initial) in new[] { (SignalThroughRoutes.Left, splitQueues.Left), (SignalThroughRoutes.Right, splitQueues.Right) })
        {
            var original = groups.Single(item => item.ThroughRoutes == route);
            var calculated = queuedGroups.Single(item => item.ThroughRoutes == route);
            var spare = original.Capacity - original.Demand;
            var fraction = Math.Min(1, initial / (.25 * spare));
            var remainingQueue = Math.Max(0, initial - .25 * spare);
            var queueDelay = 1800 / original.Capacity * (fraction * initial + remainingQueue);
            Near(calculated.QueueDelay, queueDelay, 1e-9, file + " 표 8-6 방향별 대기행렬지체");
            Near(calculated.Delay, fraction * (cycle - original.Green) / 2 +
                (1 - fraction) * (original.UniformDelay + original.IncrementalDelay) + queueDelay,
                1e-9, file + " 표 8-7 방향별 접근지체");
            Near(calculated.Capacity, original.Capacity, 1e-9, file + " 초기대기 입력 전후 용량");
        }
        var queuedApproach = queueInput.Approaches[0];
        var noNewRightTraffic = SignalAnalysis.Calculate(queueInput with
        {
            Approaches = [queuedApproach with { BranchDemand = queuedApproach.BranchDemand! with { Right = new(0) } },
                .. queueInput.Approaches.Skip(1)],
        }).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right);
        Check(noNewRightTraffic.Demand == 0 && noNewRightTraffic.QueueDelay > 0,
            file + " 도착 수요가 0이어도 관측한 방향별 초기대기를 유지");
        foreach (var bad in new[] { new SignalBranchQueue(1, 2, 3), new SignalBranchQueue(0, 2, 3), new SignalBranchQueue(0, -1, 7) })
        {
            try
            {
                SignalAnalysis.Calculate(SetQueue(bad));
                throw new InvalidOperationException("허용 방향이나 차로 합계와 맞지 않는 초기대기를 사용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("초기대기", StringComparison.Ordinal)) { }
        }
        if (args.Length == 1)
            File.Copy(branchProject, Path.Combine(args[0], file + "-queue.khcm26"), overwrite: true);

        SignalInput SetQueue(SignalBranchQueue queue) => saved with
        {
            Approaches = [queued with
            {
                Lanes = queued.Lanes.Select((lane, index) => index == 2 ? lane with { Queue = 6, BranchQueue = queue } : lane).ToArray(),
            }, .. saved.Approaches.Skip(1)],
        };

        var exchange = Path.Combine(sixSave.FullName, file + ".khcs");
        SignalFiles.WriteOfficial(exchange, saved);
        var khcs = SignalFiles.Read(exchange);
        Check(khcs.FiveLegGeometry!.Branches.SequenceEqual(scenario.FiveLegGeometry!.Branches) &&
            khcs.FiveLegGeometry.Phases.SequenceEqual(scenario.FiveLegGeometry.Phases) &&
            khcs.Stages[0].ThroughLeftWindow == scenario.Stages[0].ThroughLeftWindow &&
            khcs.Stages[0].ThroughRightWindow == scenario.Stages[0].ThroughRightWindow, file + " KHCS 차로·현시 교환");
        var betaFolder = Path.Combine(fiveLegFolder, "DisjointBranchGreen");
        var betaSaved = SignalFiles.Read(Path.Combine(betaFolder, "beta", file + ".khcs"));
        CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(khcs), "open");
        CheckBeta(SignalAnalysis.CalculateKhcsRecordedBranchComparison(khcs), "recorded");
        CheckBeta(SignalAnalysis.CalculateKhcsBetaComparison(betaSaved), "reopen");
        var originalExchange = File.ReadAllBytes(exchange);
        try
        {
            SignalFiles.WriteOfficial(exchange, queueSaved);
            throw new InvalidOperationException("방향별 초기대기 입력을 잃는 KHCS 내보내기를 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("방향별 직진 초기대기", StringComparison.Ordinal)) { }
        Check(File.ReadAllBytes(exchange).SequenceEqual(originalExchange), file + " 기존 KHCS 파일 보존");
        if (args.Length == 1)
            File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);

        void CheckBeta(SignalResult beta, string stage)
        {
            var recorded = stage == "recorded";
            var withinPhase = cycle == 198;
            CheckFiveLegMovements(beta, Path.Combine(betaFolder, file + "-" + stage + ".csv"), file);
            Near(beta.Cycle, cycle, 1e-9, file + " 베타 주기");
            var expectedDelay = (withinPhase, recorded) switch
            {
                (true, true) => 71.948375773283288,
                (true, false) => 69.769531482513131,
                (false, true) => 81.784680011443342,
                _ => 80.617010987776979,
            };
            Near(beta.Delay, expectedDelay, 1e-9, file + " 베타 교차로 지체");
            Check(beta.Los == (withinPhase && !recorded ? "D" : "E"), file + " 베타 서비스수준");
        }

        void CheckSplitRoute(SignalThroughRoutes route, double green, double demand)
        {
            var group = groups.Single(item => item.ThroughRoutes == route);
            var capacity = 2200 * green / cycle;
            Near(group.Green, green, 1e-9, file + " 방향별 유효녹색");
            Near(group.Demand, demand, 1e-9, file + " 방향별 보정교통량");
            Near(group.Capacity, capacity, 1e-9, file + " 방향별 용량");
            Near(group.UniformDelay, .5 * cycle * Math.Pow(1 - green / cycle, 2) / (1 - demand / capacity * green / cycle),
                1e-9, file + " 방향별 균일지체");
        }
    }
    var sharedMultiWindow = sharedTimed with
    {
        Stages = [.. sharedTimed.Stages, new SignalStage { Green = 18, Yellow = 3, AllRed = 1 }],
        FiveLegGeometry = sharedTimed.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, sharedPhase] },
    };
    var sharedTwoWindows = SignalAnalysis.Calculate(sharedMultiWindow).Approaches[0].Groups.Single(group => group.ThroughRoutes == bothRoutes);
    Near(sharedTwoWindows.Green, 35.4, 1e-9, "공용차로의 두 공통 녹색을 합산");
    Near(sharedTwoWindows.Capacity, 2200 * 35.4 / 220, 1e-9, "공용차로의 복수 녹색 용량");
    var sharedUniform = (174.3 * 174.3 + 10.3 * 10.3) / (2 * 220) * 2200 / (2200 - 134);
    Near(sharedTwoWindows.UniformDelay, sharedUniform, 1e-9, "공동 녹색마다 대기열이 해소되는 경우의 균일지체");
    Near(sharedTwoWindows.Demand, timedSharedLane.Demand, 1e-9, "복수 공동 녹색의 수요 보존");
    Console.WriteLine($"제8장 동일 녹색 분기 공용차로 · 수요 {timedSharedLane.Demand:F0} · 녹색 {timedSharedLane.Green:F1}/{sharedTwoWindows.Green:F1}초 · 용량 {timedSharedLane.Capacity:F2}/{sharedTwoWindows.Capacity:F2}pcph");
    var branchPhase = new SignalFilePhase(7, 1, false, false, SignalThroughRoutes.Left);
    var branchStage = new SignalStage { Green = 18, Yellow = 3, AllRed = 1 };
    var standalone = branched with
    {
        Stages = [.. branched.Stages, branchStage],
        FiveLegGeometry = branched.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, branchPhase] },
    };
    SignalFiles.Write(branchProject, standalone);
    var standaloneCopy = SignalFiles.Read(branchProject);
    var standaloneExchange = Path.Combine(sixSave.FullName, "branch-separate-phase.khcs");
    SignalFiles.WriteOfficial(standaloneExchange, standaloneCopy);
    var standaloneReopened = SignalFiles.Read(standaloneExchange);
    Check(standaloneReopened.FiveLegGeometry!.Phases[^1] == branchPhase && standaloneReopened.Stages[^1].Green == 18,
        "6지 분기 전용 현시 KHCS 교환");
    Check(standaloneCopy.FiveLegGeometry!.Phases[^1] == branchPhase && standaloneCopy.Stages[^1].Permissions.Count == 0,
        "6지 분기 전용 현시와 허용 이동 저장·재열기");
    var standaloneResult = SignalAnalysis.Calculate(standaloneCopy);
    var standaloneGroups = standaloneResult.Approaches[0].Groups;
    var standaloneLeft = standaloneGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    var standaloneCapacity = 2200 * .965 * 17.7 / 220;
    Check(standaloneResult.Cycle == 220 && standaloneResult.Volume == branchResult.Volume, "6지 분기 전용 현시 주기 합산과 수요 보존");
    Near(standaloneLeft.Green, 17.7, 1e-9, "6지 왼쪽 분기 전용 현시 유효녹색");
    Near(standaloneLeft.Capacity, standaloneCapacity, 1e-9, "6지 왼쪽 분기 전용 현시 용량");
    Near(standaloneLeft.UniformDelay, .5 * 220 * Math.Pow(1 - 17.7 / 220, 2) / (1 - 59 / standaloneCapacity * 17.7 / 220),
        1e-9, "6지 왼쪽 분기 전용 현시 균일지체");
    Near(standaloneGroups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main).Capacity, 2200 * 29.7 / 220,
        1e-9, "6지 주 직진의 본 현시 용량");
    var standaloneBoth = standaloneCopy with
    {
        FiveLegGeometry = standaloneCopy.FiveLegGeometry with
        {
            Phases = [.. sixGeometry.Phases, branchPhase with { BranchOnly = SignalThroughRoutes.Left | SignalThroughRoutes.Right }],
        },
    };
    Near(SignalAnalysis.Calculate(standaloneBoth).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Green,
        17.7, 1e-9, "6지 두 분기에 같은 전용 현시");
    var concurrent = standaloneCopy with
    {
        Approaches = standaloneCopy.Approaches.Select((approach, index) => index switch
        {
            1 or 3 => approach with
            {
                BranchDemand = new(new(80), new()),
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
            },
            4 => approach with
            {
                BranchDemand = new(new(), new(80)),
                Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)],
            },
            _ => approach,
        }).ToArray(),
        FiveLegGeometry = standaloneCopy.FiveLegGeometry with
        {
            Branches = [..standaloneCopy.FiveLegGeometry.Branches, new(2, 3, true, false), new(4, 3, true, false), new(5, 3, false, true)],
            Phases = [..sixGeometry.Phases, branchPhase with { ConcurrentBranch = new(4, SignalThroughRoutes.Left) }],
        },
    };
    SignalFiles.Write(branchProject, concurrent);
    var concurrentCopy = SignalFiles.Read(branchProject);
    Check(concurrentCopy.FiveLegGeometry!.Phases[^1].ConcurrentBranch == new SignalBranchPhasePermission(4, SignalThroughRoutes.Left),
        "6지 동시 분기 접근로·허용 이동의 저장·재열기");
    var concurrentResult = SignalAnalysis.Calculate(concurrentCopy);
    var concurrentlyServed = concurrentResult.Approaches[3].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Check(concurrentResult.Cycle == 220 && concurrentlyServed.Lanes.SequenceEqual(new[] { 3 }), "6지 분기 두 곳의 공통 현시와 전용차로");
    Near(concurrentResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Capacity,
        standaloneCapacity, 1e-9, "6지 기존 분기 용량 유지");
    var concurrentCapacity = 2200 * 17.7 / 220;
    Near(concurrentlyServed.Capacity, concurrentCapacity, 1e-9, "6지 동시 분기의 유효녹색 용량");
    Near(concurrentlyServed.Demand, 80, 1e-9, "6지 동시 분기 수요");
    Near(concurrentlyServed.UniformDelay, .5 * 220 * Math.Pow(1 - 17.7 / 220, 2) / (1 - 80 / concurrentCapacity * 17.7 / 220),
        1e-9, "6지 동시 분기의 균일지체");
    var mixedCrossing = concurrent with
    {
        FiveLegGeometry = concurrent.FiveLegGeometry! with
        {
            Phases = [sixGeometry.Phases[0] with { ConcurrentBranch = new(5, SignalThroughRoutes.Right) },
                .. sixGeometry.Phases.Skip(1), branchPhase],
        },
    };
    try
    {
        SignalAnalysis.Calculate(mixedCrossing);
        throw new InvalidOperationException("6지 본 현시 직진과 교차하는 분기의 편람 계산을 허용했습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("직진(1→4)", StringComparison.Ordinal) &&
        error.Message.Contains("직진(우)(5→3)가 교차합니다", StringComparison.Ordinal)) { }
    var mixedWithClosedExit = mixedCrossing with
    {
        FiveLegGeometry = mixedCrossing.FiveLegGeometry! with
        {
            Legs = sixGeometry.Legs.Select(leg => leg.Id == 3 ? leg with { HasExit = false } : leg).ToArray(),
        },
        Stages = [mixedCrossing.Stages[0] with { ConcurrentRightWindows = [new(6, 12)] }, .. mixedCrossing.Stages.Skip(1)],
        Approaches = mixedCrossing.Approaches.Select((approach, index) => index switch
        {
            0 => approach with { BranchDemand = approach.BranchDemand! with { Left = new() } },
            1 => approach with { Left = new() },
            3 => approach with { Right = new() },
            4 => approach with { BranchDemand = approach.BranchDemand! with { Right = new() } },
            5 => approach with { Through = new() },
            _ => approach,
        }).ToArray(),
    };
    var noConcurrentPath = mixedWithClosedExit with
    {
        FiveLegGeometry = mixedWithClosedExit.FiveLegGeometry with
        {
            Phases = [sixGeometry.Phases[0], .. mixedWithClosedExit.FiveLegGeometry.Phases.Skip(1)],
        },
        Stages = [mixedWithClosedExit.Stages[0] with { ConcurrentRightWindows = null }, .. mixedWithClosedExit.Stages.Skip(1)],
    };
    SignalFiles.Write(branchProject, mixedWithClosedExit);
    var closedConcurrentReopened = SignalFiles.Read(branchProject);
    var closedConcurrentResult = SignalAnalysis.Calculate(closedConcurrentReopened);
    var noConcurrentResult = SignalAnalysis.Calculate(noConcurrentPath);
    Near(closedConcurrentResult.Delay, noConcurrentResult.Delay!.Value, 1e-9, "닫힌 진출로의 동시 분기를 제외한 지체");
    Check(closedConcurrentResult.ImportedMovementResults!.SequenceEqual(noConcurrentResult.ImportedMovementResults!) &&
        closedConcurrentResult.Cycle == noConcurrentResult.Cycle && closedConcurrentResult.Los == noConcurrentResult.Los,
        "닫힌 진출로의 동시 분기를 제외한 이동류 원시값, 주기와 서비스수준");
    var closedConcurrentExchange = Path.Combine(sixSave.FullName, "closed-concurrent-branch.khcs");
    SignalFiles.WriteOfficial(closedConcurrentExchange, closedConcurrentReopened);
    var exchangedClosedConcurrent = SignalFiles.Read(closedConcurrentExchange);
    Check(exchangedClosedConcurrent.FiveLegGeometry!.Legs.Any(leg => leg is { Id: 3, HasExit: false }) &&
        exchangedClosedConcurrent.FiveLegGeometry.Phases[0].ConcurrentBranch == new SignalBranchPhasePermission(5, SignalThroughRoutes.Right) &&
        exchangedClosedConcurrent.Stages[0].ConcurrentRightWindows?.SequenceEqual([new(6, 12)]) == true,
        "닫힌 진출로의 동시 분기 설정과 녹색의 KHCS 교환");
    try
    {
        SignalAnalysis.Calculate(closedConcurrentReopened with
        {
            FiveLegGeometry = closedConcurrentReopened.FiveLegGeometry! with { Legs = sixGeometry.Legs },
        });
        throw new InvalidOperationException("갈래를 다시 열었을 때 동시 분기의 상충을 확인하지 않았습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("직진(우)(5→3)가 교차합니다", StringComparison.Ordinal)) { }
    var closedAndOpenBranches = closedConcurrentReopened with
    {
        FiveLegGeometry = closedConcurrentReopened.FiveLegGeometry! with
        {
            Phases = [closedConcurrentReopened.FiveLegGeometry.Phases[0] with
            {
                AdditionalConcurrentBranches = [new(4, SignalThroughRoutes.Left)],
            }, .. closedConcurrentReopened.FiveLegGeometry.Phases.Skip(1)],
        },
    };
    try
    {
        SignalAnalysis.Calculate(closedAndOpenBranches);
        throw new InvalidOperationException("닫힌 분기와 함께 설정된 열린 분기의 상충을 확인하지 않았습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("직진(좌)(4→6)가 갈래를 공유합니다", StringComparison.Ordinal)) { }
    var separateMixedPaths = six with
    {
        Approaches = six.Approaches.Select((approach, index) => approach with
        {
            ProhibitRightOnRed = true, RightTiming = null,
            Left = index == 0 ? new(40) : new(),
            Through = new(),
            Right = index == 0 ? new(20) : new(),
            BranchDemand = index == 2 ? new(new(80), new()) : null,
            Lanes = index == 2 ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)] : approach.Lanes,
        }).ToArray(),
        FiveLegGeometry = sixGeometry with
        {
            Legs = sixGeometry.Legs.Select(leg => leg.Id == 4 ? leg with { HasExit = false } : leg).ToArray(),
            Branches = [new(3, 3, true, false)],
            Phases = [sixGeometry.Phases[0] with { ConcurrentBranch = new(3, SignalThroughRoutes.Left) }, .. sixGeometry.Phases.Skip(1)],
        },
        Stages = [six.Stages[0] with { ConcurrentLeftWindows = [new(5, 18)] }, .. six.Stages.Skip(1)],
    };
    SignalFiles.Write(branchProject, separateMixedPaths);
    var reopenedMixedPaths = SignalFiles.Read(branchProject);
    var separateMixedResult = SignalAnalysis.Calculate(reopenedMixedPaths);
    var separateBranch = separateMixedResult.Approaches[2].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Check(separateMixedResult.Cycle == 198 && separateBranch.Lanes.SequenceEqual(new[] { 3 }),
        "상충 없는 동시 분기의 차로와 주기");
    Near(separateBranch.Demand, 80, 1e-9, "상충 없는 동시 분기 수요");
    Near(separateBranch.Green, 17.7, 1e-9, "상충 없는 동시 분기 유효녹색");
    Near(separateBranch.Capacity, 2200 * 17.7 / 198, 1e-9, "상충 없는 동시 분기의 차로 용량");
    Near(separateBranch.UniformDelay, 99 * Math.Pow(1 - 17.7 / 198, 2) / (1 - 80d / 2200), 1e-9,
        "상충 없는 동시 분기의 균일지체");
    Check(separateMixedResult.Approaches[0].Groups.Any(group => group.Turns == SignalTurn.Left && group.Demand == 40) &&
        separateMixedResult.Approaches[0].Groups.Any(group => group.Turns == SignalTurn.Right && group.Demand == 20),
        "본 현시의 보호 좌회전·녹색 우회전 수요 유지");
    var openExitMixedPaths = separateMixedPaths with
    {
        FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with { Legs = sixGeometry.Legs },
        Approaches = [separateMixedPaths.Approaches[0] with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Right)] },
            .. separateMixedPaths.Approaches.Skip(1)],
    };
    SignalFiles.Write(branchProject, openExitMixedPaths);
    var openExitSaved = SignalFiles.Read(branchProject);
    var openExitExchange = Path.Combine(sixSave.FullName, "mixed-without-main-through-lane.khcs");
    SignalFiles.WriteOfficial(openExitExchange, openExitSaved);
    var openExitReopened = SignalFiles.Read(openExitExchange);
    var openExitBranch = SignalAnalysis.Calculate(openExitSaved).Approaches[2].Groups
        .Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Check(openExitReopened.FiveLegGeometry!.Legs.All(leg => leg.HasExit) &&
        openExitReopened.Stages[0].For(openExitReopened.Approaches[0].Direction).HasFlag(SignalTurn.Through) &&
        openExitReopened.Approaches[0].Lanes.All(lane => !lane.Turns.HasFlag(SignalTurn.Through)),
        "직진 노면표시가 없는 본 현시의 KHCS 진출로·현시·차로 입력 왕복");
    Near(openExitBranch.Capacity, 2200 * 17.7 / 198, 1e-9, "실제 진입 차로가 있는 동시 분기 용량");
    try
    {
        SignalAnalysis.Calculate(openExitReopened with { Approaches = separateMixedPaths.Approaches });
        throw new InvalidOperationException("수요가 0인 직진 차로의 동시 현시 상충 검사를 건너뛰었습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("직진(1→4)", StringComparison.Ordinal) &&
        error.Message.Contains("직진(좌)(3→5)가 교차합니다", StringComparison.Ordinal)) { }
    var reopenedMixedExchange = Path.Combine(sixSave.FullName, "separate-mixed-paths.khcs");
    SignalFiles.WriteOfficial(reopenedMixedExchange, reopenedMixedPaths);
    var importedMixedPaths = SignalFiles.Read(reopenedMixedExchange);
    Check(importedMixedPaths.Stages[0].ConcurrentLeftWindows?.SequenceEqual([new(5, 18)]) == true &&
        importedMixedPaths.FiveLegGeometry!.Legs.Single(leg => leg.Id == 4).HasExit == false,
        "상충 없는 동시 분기의 KHCS 녹색과 진출 제한 왕복");
    var branchOnlyThrough = separateMixedPaths with
    {
        Approaches = separateMixedPaths.Approaches.Select((approach, index) => index == 0
            ? approach with { BranchDemand = new(new(50), new()) } : approach).ToArray(),
        Stages = [separateMixedPaths.Stages[0] with
        {
            ThroughLeftWindow = new(0, 6),
            ConcurrentLeftWindows = [new(8, 18)],
        }, .. separateMixedPaths.Stages.Skip(1)],
        FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with
        {
            Legs = sixGeometry.Legs, Branches = [new(1, 2, true, false), new(3, 3, true, false)], Movements = [],
        },
    };
    SignalFiles.Write(branchProject, branchOnlyThrough);
    var branchOnlyReopened = SignalFiles.Read(branchProject);
    SignalFiles.WriteOfficial(reopenedMixedExchange, branchOnlyReopened);
    var branchOnlyImported = SignalFiles.Read(reopenedMixedExchange);
    var timingFromExchange = branchOnlyImported with { Approaches = branchOnlyReopened.Approaches };
    Check(branchOnlyImported.FiveLegGeometry!.Movements.Any(row => row is { From: 1, To: 3, Kind: "TL", Cars: 50 }) &&
        branchOnlyImported.FiveLegGeometry.Movements.Any(row => row is { From: 3, To: 5, Kind: "TL", Cars: 80 }),
        "두 분기의 기종점 교통량 저장");
    foreach (var reopened in new[] { branchOnlyReopened, timingFromExchange })
    {
        var result = SignalAnalysis.Calculate(reopened);
        var movements = result.ImportedMovementResults!;
        Check(!movements.Any(row => row is { ApproachId: 1, Code: "THOG", Capacity: > 0 }),
            "허용 차로 없는 주 직진에는 용량이 없음");
        Near(movements.Single(row => row is { ApproachId: 1, Code: "THLOG" }).Capacity,
            2200 * 5.7 / 198, 1e-9, "본 접근로의 직진 분기 용량");
        Near(movements.Single(row => row is { ApproachId: 3, Code: "THLOG" }).Capacity,
            2200 * 17.7 / 198, 1e-9, "다른 접근로의 동시 직진 분기 용량");
    }
    try
    {
        SignalAnalysis.Calculate(branchOnlyThrough with
        {
            Stages = [branchOnlyThrough.Stages[0] with { ConcurrentLeftWindows = [new(7.9, 18)] },
                .. branchOnlyThrough.Stages.Skip(1)],
        });
        throw new InvalidOperationException("주 직진이 없어도 배정된 두 직진 분기의 상충을 검사해야 합니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("같은 갈래를 진입과 진출에 사용합니다", StringComparison.Ordinal) &&
        error.Message.Contains("(1→3)", StringComparison.Ordinal) && error.Message.Contains("(3→5)", StringComparison.Ordinal)) { }
    var mainLaneOptions = new[]
    {
        branchOnlyThrough with { FiveLegGeometry = branchOnlyThrough.FiveLegGeometry! with
        {
            Branches = [new(1, 2, true, false, Main: true), new(3, 3, true, false)],
        } },
        branchOnlyThrough with { Approaches = branchOnlyThrough.Approaches.Select((approach, index) => index == 0
            ? approach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)] }
            : approach).ToArray() },
        branchOnlyThrough with { Approaches = branchOnlyThrough.Approaches.Select((approach, index) => index == 0
            ? approach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)] }
            : approach).ToArray() },
    };
    foreach (var withMainLane in mainLaneOptions)
    {
        try
        {
            SignalAnalysis.Calculate(withMainLane);
            throw new InvalidOperationException("주 직진 차로에 현재 수요가 0인 경우에도 열린 이동 경로를 검사해야 합니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("직진(1→4)", StringComparison.Ordinal) &&
            error.Message.Contains("직진(좌)(3→5)가 교차합니다", StringComparison.Ordinal)) { }
    }
    try
    {
        SignalAnalysis.Calculate(separateMixedPaths with { FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with { Legs = sixGeometry.Legs } });
        throw new InvalidOperationException("본 현시의 직진을 다시 열었을 때 교차하는 분기를 허용했습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("직진(좌)(3→5)가 교차합니다", StringComparison.Ordinal)) { }
    var rightOnRedApproaches = reopenedMixedPaths.Approaches.Select((approach, index) => index == 0
        ? approach with { ProhibitRightOnRed = false, RightTiming = new(33, 15) } : approach).ToArray();
    var rightOnRedPlan = reopenedMixedPaths with { Approaches = rightOnRedApproaches };
    var separateRightOnRed = SignalAnalysis.Calculate(rightOnRedPlan);
    var rightOnRedMovement = separateRightOnRed.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "RTOR");
    Check(rightOnRedMovement.Demand > 0 && rightOnRedMovement.Capacity > 0, "상충 없는 본 현시 접근로의 적색 우회전 계산");
    Near(separateRightOnRed.Approaches[2].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Capacity,
        separateBranch.Capacity, 1e-9, "비상충 우회전 조건에서 분기 용량 보존");

    foreach (var (pedestrianGreen, expectedConflict) in new[] { (33d, false), (32.9, true) })
    {
        var crossingPlan = reopenedMixedPaths with
        {
            Approaches = reopenedMixedPaths.Approaches.Select((approach, index) => index == 2
                ? approach with { ProhibitRightOnRed = false, RightTiming = new(197, pedestrianGreen), Right = new(20) } : approach).ToArray(),
        };
        try
        {
            var crossingResult = SignalAnalysis.Calculate(crossingPlan);
            Check(!expectedConflict && crossingResult.ImportedMovementResults!.Any(row =>
                row is { ApproachId: 3, Code: "RTOR", Demand: > 0 }),
                "주기 경계를 넘는 보행녹색이 겹치는 우회전을 막는 경우의 계산");
        }
        catch (InvalidDataException error) when (expectedConflict && error.Message.Contains("우회전(3→2)", StringComparison.Ordinal) &&
            error.Message.Contains("보호 좌회전(1→2)가 갈래를 공유합니다", StringComparison.Ordinal)) { }
    }
    var optimizableCrosswalk = rightOnRedPlan with
    {
        Stages = rightOnRedPlan.Stages.Select(stage => stage with { MinimumGreen = 5 }).ToArray(),
    };
    var fixedCrosswalk = SignalAnalysis.Optimize(optimizableCrosswalk);
    Check(!fixedCrosswalk.Input.Stages.Select(stage => stage.Green).SequenceEqual(optimizableCrosswalk.Stages.Select(stage => stage.Green)),
        "보행녹색을 포함한 고정 주기에서 적용 가능한 배분");
    CheckCrosswalkTiming(fixedCrosswalk, 198);
    var crosswalkCycles = SignalAnalysis.OptimizeRange(optimizableCrosswalk, 188, 198, 5);
    Check(crosswalkCycles.All(trial => trial.Timing.RequestedCycleFound), "보행녹색을 보존한 188~198초 주기 탐색");
    foreach (var trial in crosswalkCycles) CheckCrosswalkTiming(trial.Timing, (double)trial.Cycle);
    var insufficientCrosswalkCycle = SignalAnalysis.Optimize(optimizableCrosswalk, null, null, 66);
    Check(insufficientCrosswalkCycle is { RequestedCycleFound: false, UnavailableReason: not null } &&
        ReferenceEquals(insufficientCrosswalkCycle.Input, optimizableCrosswalk),
        "보행녹색을 유지할 수 없는 주기는 원안을 보존하고 제외");

    void CheckCrosswalkTiming(SignalTimingResult timing, double expectedCycle)
    {
        var crossing = timing.Input.Approaches[0].RightTiming!;
        var nextGreen = timing.Input.Stages[0].Green + timing.Input.Stages[0].Yellow + timing.Input.Stages[0].AllRed;
        Near(crossing.PedestrianGreenStart, nextGreen, 1e-9, "원래 신호 구간에 맞춰 이동한 보행녹색 시작");
        Near(crossing.PedestrianGreenDuration, 15, 1e-9, "최적화에서 입력 보행녹색 시간 보존");
        Check(timing.Input.Stages[1].Green >= 15, "보행녹색이 같은 현시 녹색에 포함");
        var result = SignalAnalysis.Calculate(timing.Input);
        Near(result.Cycle, expectedCycle, 1e-9, "보행녹색 포함 검토 주기");
        Near(result.Delay, timing.Candidate.Delay!.Value, 1e-9, "보행녹색 포함 최적화 후보 재계산");
    }
    var wrapCrosswalkPlan = optimizableCrosswalk with
    {
        Approaches = optimizableCrosswalk.Approaches.Select((approach, index) => index == 2
            ? approach with { ProhibitRightOnRed = false, RightTiming = new(197, 33), Right = new(20) } : approach).ToArray(),
    };
    var wrapCrosswalkTiming = SignalAnalysis.Optimize(wrapCrosswalkPlan, null, null, 193);
    Check(wrapCrosswalkTiming.RequestedCycleFound, "주기 경계를 넘는 보행녹색으로 193초 주기 탐색");
    SignalFiles.Write(branchProject, wrapCrosswalkTiming.Input);
    var savedWrapCrosswalk = SignalFiles.Read(branchProject);
    Near(savedWrapCrosswalk.Approaches[2].RightTiming!.PedestrianGreenStart, 192, 1e-9,
        "주기 경계를 넘는 보행녹색 시작");
    Near(savedWrapCrosswalk.Approaches[2].RightTiming!.PedestrianGreenDuration, 33, 1e-9,
        "주기 경계를 넘는 보행녹색 지속시간");
    Near(SignalAnalysis.Calculate(savedWrapCrosswalk).Delay, wrapCrosswalkTiming.Candidate.Delay!.Value, 1e-9,
        "주기 경계를 넘는 보행녹색 최적화 후보의 저장·재열기");
    Console.WriteLine("제8장 보행녹색 포함 편람 최적화 · 지속시간·동시 현시·후보 재계산 검증");
    Console.WriteLine("제8장 동시 분기의 적색 우회전 · 별개 경로와 보행녹색의 주기 경계 검증");
    Console.WriteLine("제8장 6지 비상충 본 현시와 동시 분기 · 수계산·파일 교환과 재개방 상충 검증");
    Console.WriteLine("제8장 닫힌 진출로의 동시 분기 · 편람 계산·KHCS 교환·진출 재개 상충 검증");
    foreach (var conflicting in new[] { new SignalBranchPhasePermission(2, SignalThroughRoutes.Left),
        new SignalBranchPhasePermission(5, SignalThroughRoutes.Right), new SignalBranchPhasePermission(1, SignalThroughRoutes.Left) })
    {
        try
        {
            SignalAnalysis.Calculate(concurrent with
            {
                FiveLegGeometry = concurrent.FiveLegGeometry with { Phases = [..sixGeometry.Phases, branchPhase with { ConcurrentBranch = conflicting }] },
            });
            throw new Exception("6지 경로 교차·공유 진출로·같은 접근로의 중복 사용 허용");
        }
        catch (InvalidDataException) { }
    }
    foreach (var (origin, route) in new[] { (2, SignalThroughRoutes.Left), (5, SignalThroughRoutes.Right) })
    {
        var phase = branchPhase with { ConcurrentBranch = new(origin, route) };
        var clearanceBoundary = branchStage with
        {
            ThroughLeftWindow = new(0, 6),
            ConcurrentLeftWindows = route == SignalThroughRoutes.Left ? [new(8, 10)] : null,
            ConcurrentRightWindows = route == SignalThroughRoutes.Right ? [new(8, 10)] : null,
        };
        var separated = concurrent with
        {
            FiveLegGeometry = concurrent.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, phase] },
            Stages = [.. six.Stages, clearanceBoundary],
        };
        SignalFiles.Write(branchProject, separated);
        var before = SignalFiles.Read(branchProject);
        var result = SignalAnalysis.Calculate(before);
        Check(result.Cycle == 220, "시간이 분리된 두 분기의 신호 주기");
        var ownerGroup = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
        var concurrentGroup = result.Approaches[origin - 1].Groups.Single(group => group.ThroughRoutes == route);
        Near(ownerGroup.Green, 5.7, 1e-9, "교차 또는 공통 진출로 기준 접근로 유효녹색");
        Near(ownerGroup.Capacity, 2200 * .965 * 5.7 / 220, 1e-9, "교차 또는 공통 진출로 기준 접근로 용량");
        Near(concurrentGroup.Green, 9.7, 1e-9, "시간이 분리된 다른 접근로의 유효녹색");
        Near(concurrentGroup.Capacity, 2200 * 9.7 / 220, 1e-9, "시간이 분리된 다른 접근로의 용량");
        Near(concurrentGroup.UniformDelay, .5 * 220 * Math.Pow(1 - 9.7 / 220, 2) / (1 - 80d / 2200),
            1e-9, "시간이 분리된 다른 접근로의 균일지체");

        var tooEarly = clearanceBoundary with
        {
            ConcurrentLeftWindows = route == SignalThroughRoutes.Left ? [new(7.9, 10)] : null,
            ConcurrentRightWindows = route == SignalThroughRoutes.Right ? [new(7.9, 10)] : null,
        };
        try
        {
            SignalAnalysis.Calculate(before with { Stages = [.. six.Stages, tooEarly] });
            throw new InvalidOperationException("진입연장과 겹치는 분기 경로를 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains(route == SignalThroughRoutes.Left
            ? "분기 경로가 교차합니다" : "두 이동의 진출로는 3번입니다", StringComparison.Ordinal)) { }
    }
    var sharedExit = concurrent.FiveLegGeometry! with
    {
        Phases = [.. sixGeometry.Phases, branchPhase with { ConcurrentBranch = new(5, SignalThroughRoutes.Right) }],
    };
    var guideMoves = sharedExit.GuideMovements(concurrent);
    var firstGuideMove = guideMoves.Single(move => move.From == 1 && move.Kind == "TL");
    var secondGuideMove = guideMoves.Single(move => move.From == 5 && move.Kind == "TR");
    Check(firstGuideMove.To == 3 && secondGuideMove.To == 3, "유도선 후보의 실제 분기 진출로");
    var firstGuide = new SignalGuidePath(firstGuideMove, 1, []);
    var endpoints = firstGuide.Points().ToArray();
    firstGuide = firstGuide with { Bends = [new((endpoints[0].X + endpoints[1].X) / 2, (endpoints[0].Y + endpoints[1].Y) / 2)] };
    var secondGuide = new SignalGuidePath(secondGuideMove, 2, []);
    var guides = concurrent with { FiveLegGeometry = sharedExit with { GuidePaths = [firstGuide, secondGuide] } };
    SignalFiles.Write(branchProject, guides);
    var recoveredGuides = SignalFiles.Read(branchProject);
    var reopenedGuides = recoveredGuides.FiveLegGeometry!.GuidePaths!;
    Check(reopenedGuides.Count == 2 && reopenedGuides[0].Movement == firstGuideMove &&
        reopenedGuides[0].Bends.SequenceEqual(firstGuide.Bends) && reopenedGuides[1].ToLane == 2, "유도선 경로와 차로 연결 저장·재열기");
    var guideResult = SignalAnalysis.Calculate(recoveredGuides);
    Near(guideResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Capacity,
        2200 * .965 * 17.7 / 220, 1e-9, "유도선으로 분리된 첫 분기의 용량");
    Near(guideResult.Approaches[4].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
        2200 * 17.7 / 220, 1e-9, "유도선으로 분리된 두 번째 분기의 용량");

    foreach (var (paths, reason) in new (SignalGuidePath[], string)[]
    {
        ([firstGuide], "두 이동의 진출로는 3번입니다"),
        ([firstGuide, secondGuide with { ToLane = 1 }], "입력한 유도선"),
        ([firstGuide with { ToLane = 2, Bends = [] }, secondGuide with { ToLane = 1 }], "입력한 유도선"),
        ([firstGuide with { Movement = firstGuideMove with { FromClock = 1 } }, secondGuide], "현재 방위·노면표시"),
    })
    {
        try
        {
            _ = SignalAnalysis.Calculate(guides with { FiveLegGeometry = sharedExit with { GuidePaths = paths } });
            throw new InvalidOperationException("유도선 미입력·교차·합류 또는 변경된 방위의 상충 판정 실패");
        }
        catch (InvalidDataException error) when (error.Message.Contains(reason, StringComparison.Ordinal)) { }
    }
    try
    {
        SignalFiles.WriteOfficial(standaloneExchange, guides);
        throw new InvalidOperationException("차로별 유도선이 누락되는 KHCS 내보내기를 허용했습니다.");
    }
    catch (InvalidDataException error) when (error.Message.Contains("차로별 유도선 저장 항목", StringComparison.Ordinal)) { }
    Console.WriteLine("제8장 공통 진출로 수동 유도선 · 저장·재열기, 분리 용량, 교차·합류·미입력 검증");

    var newFive = SignalFiveLegGeometry.NewSingleApproachPlan();
    newFive = newFive with { Approaches = newFive.Approaches.Select(approach => approach with { Through = new(200) }).ToArray() };
    foreach (var basePlan in new[] { newFive, six })
    foreach (var (firstIndex, nextIndex) in new[] { (0, 1), (basePlan.Stages.Count - 1, 0) })
    {
        var geometry = basePlan.FiveLegGeometry!;
        var firstPhase = geometry.Phases[firstIndex];
        var nextPhase = geometry.Phases[nextIndex];
        var mainMoves = geometry.GuideMovements(basePlan);
        var firstMain = mainMoves.First(move => move.From == firstPhase.From && move.Kind == "T");
        var nextMain = mainMoves.First(move => move.From == nextPhase.From && move.Kind == "T");
        var protectedGuides = basePlan with
        {
            FiveLegGeometry = geometry with { GuidePaths = [new(firstMain, 1, [new(0, 0)]), new(nextMain, 1, [new(0, 0)])] },
            Approaches = basePlan.Approaches.Select(approach => approach.RightTiming is not null && !approach.DedicatedRightSignal
                ? approach with { RightTiming = null, ProhibitRightOnRed = true } : approach).ToArray(),
            Stages = basePlan.Stages.Select((stage, index) => index == firstIndex ? stage with { Yellow = basePlan.Extension, AllRed = 0 } : stage).ToArray(),
        };
        SignalFiles.Write(branchProject, protectedGuides);
        var reopened = SignalFiles.Read(branchProject);
        Check(SignalAnalysis.Calculate(reopened).Delay.HasValue, "유도선이 교차해도 현시가 분리된 본 현시 계산");
        try
        {
            _ = SignalAnalysis.Calculate(reopened with
            {
                Stages = reopened.Stages.Select((stage, index) => index == firstIndex ? stage with { Yellow = basePlan.Extension - .1 } : stage).ToArray(),
            });
            throw new InvalidOperationException("현시 경계의 보호 이동류 유도선 교차를 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("보호 이동 직진", StringComparison.Ordinal) &&
            error.Message.Contains("입력한 유도선", StringComparison.Ordinal) &&
            error.Message.Contains($"{firstIndex + 1}현시", StringComparison.Ordinal) &&
            error.Message.Contains($"{nextIndex + 1}현시", StringComparison.Ordinal)) { }
    }
    Console.WriteLine("제8장 보호 이동류 수동 유도선 · 인접 현시와 주기 경계의 진입연장 상충 검증");

    foreach (var legCount in new[] { 5, 6 })
    {
        var basePlan = SignalFiveLegGeometry.NewSingleApproachPlan(legCount);
        var geometry = basePlan.FiveLegGeometry!;
        var input = basePlan with
        {
            Approaches = basePlan.Approaches.Select((approach, index) => approach with
            {
                Through = new(200), ProhibitRightOnRed = true, RightTiming = null,
                Lanes = index == 0 ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right)]
                    : approach.Lanes,
            }).ToArray(),
        };
        var candidates = geometry.GuideMovements(input).Where(move => move.From == 1).ToArray();
        var inner = new SignalGuidePath(candidates.Single(move => move is { FromLane: 2, Kind: "T" }), 1, []);
        var outer = new SignalGuidePath(candidates.Single(move => move is { FromLane: 3, Kind: "T" }), 2, []);
        var outerRightGuide = new SignalGuidePath(candidates.Single(move => move is { FromLane: 3, Kind: "R" }), 1, [new(0, 0)]);
        SignalInput WithPaths(params SignalGuidePath[] paths) => input with { FiveLegGeometry = geometry with { GuidePaths = paths } };

        SignalFiles.Write(branchProject, WithPaths(inner, outer));
        Check(SignalAnalysis.Calculate(SignalFiles.Read(branchProject)).Delay.HasValue, "같은 접근로 직진 차로의 평행 유도선 계산");
        Check(SignalAnalysis.Calculate(WithPaths(outer with { Bends = [new(0, 0)] }, outerRightGuide)).Delay.HasValue,
            "같은 진입 차로의 직진과 우회전 유도선은 함께 지정 가능");
        foreach (var conflict in new[]
        {
            WithPaths(inner with { ToLane = 2 }, outer with { ToLane = 1 }),
            WithPaths(inner, outer with { ToLane = 1 }),
            WithPaths(inner with { Bends = [new(0, 0)] }, outerRightGuide),
        })
        {
            try
            {
                _ = SignalAnalysis.Calculate(conflict);
                throw new InvalidOperationException("같은 접근로의 다른 진입 차로가 연결된 유도선 상충을 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("2차로", StringComparison.Ordinal) &&
                error.Message.Contains("3차로", StringComparison.Ordinal) && error.Message.Contains("입력한 유도선", StringComparison.Ordinal)) { }
        }
    }
    Console.WriteLine("제8장 5·6지 같은 접근로 수동 유도선 · 평행·공용 진입 차로와 차로 간 교차·합류 검증");

    foreach (var wraps in new[] { false, true })
    {
        var withClearance = AdjacentBranchPhases(2);
        SignalFiles.Write(branchProject, withClearance);
        var recovered = SignalFiles.Read(branchProject);
        var result = SignalAnalysis.Calculate(recovered);
        Check(result.Cycle == 222, "연속 분기 현시의 주기");
        var approach1 = result.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
        var approach2 = result.Approaches[1].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
        Near(approach1.Capacity, 2200 * .965 * 7.7 / 222, 1e-9, "앞 분기 유효녹색 7.7초의 용량");
        Near(approach2.Capacity, 2200 * 9.7 / 222, 1e-9, "뒤 분기 유효녹색 9.7초의 용량");
        try
        {
            SignalAnalysis.Calculate(AdjacentBranchPhases(1.9));
            throw new InvalidOperationException("별도 현시의 진입연장이 겹치는 교차 분기를 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("분기 경로가 교차합니다", StringComparison.Ordinal) &&
            error.Message.Contains("(1→3)", StringComparison.Ordinal) && error.Message.Contains("(2→4)", StringComparison.Ordinal)) { }

        SignalInput AdjacentBranchPhases(double yellow)
        {
            var outgoing = new SignalStage { Green = 8, Yellow = yellow };
            var incoming = new SignalStage { Green = 10, Yellow = 3, AllRed = 1 };
            var nextPhase = new SignalFilePhase(8, 2, false, false, SignalThroughRoutes.Left);
            SignalStage[] stages = wraps ? [incoming, .. six.Stages, outgoing] : [.. six.Stages, outgoing, incoming];
            SignalFilePhase[] phases = wraps ? [nextPhase, .. sixGeometry.Phases, branchPhase] : [.. sixGeometry.Phases, branchPhase, nextPhase];
            var cycle = stages.Sum(stage => stage.Green + stage.Yellow + stage.AllRed);
            return concurrent with
            {
                FiveLegGeometry = concurrent.FiveLegGeometry with { Phases = phases },
                Stages = stages,
                Approaches = concurrent.Approaches.Select(approach =>
                {
                    var throughStage = Array.FindIndex(stages, stage => stage.For(approach.Direction).HasFlag(SignalTurn.Through));
                    var start = (stages.Take(throughStage + 1).Sum(stage => stage.Green + stage.Yellow + stage.AllRed) + 3) % cycle;
                    return approach with { RightTiming = new(start, 12) };
                }).ToArray(),
            };
        }
    }
    foreach (var wraps in new[] { false, true })
    foreach (var branchFirst in new[] { false, true })
    {
        var safe = BranchAndMainAtBoundary(2);
        SignalFiles.Write(branchProject, safe);
        var accepted = SignalAnalysis.Calculate(SignalFiles.Read(branchProject));
        var branch = accepted.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
        Near(branch.Capacity, 2200 * .965 * 17.7 / safe.Cycle, 1e-9, "분기와 보호 현시 사이의 진입연장 경계");
        try
        {
            SignalAnalysis.Calculate(BranchAndMainAtBoundary(1.9));
            throw new InvalidOperationException("분기와 보호 현시 진입연장이 겹치는 조건을 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("현시 경계에서", StringComparison.Ordinal) &&
            error.Message.Contains("진입연장과 황색·전적색", StringComparison.Ordinal)) { }

        SignalInput BranchAndMainAtBoundary(double clearance)
        {
            var order = Enumerable.Range(0, sixGeometry.Phases.Count).ToList();
            if (wraps)
            {
                var rotation = branchFirst ? 1 : 2;
                order = order.Skip(rotation).Concat(order.Take(rotation)).ToList();
            }
            var stages = order.Select(index => six.Stages[index]).ToList();
            var phases = order.Select(index => sixGeometry.Phases[index]).ToList();
            var insertAt = wraps ? branchFirst ? stages.Count : 0 : branchFirst ? 1 : 2;
            stages.Insert(insertAt, branchStage);
            phases.Insert(insertAt, branchPhase);
            var outgoing = branchFirst ? insertAt : (insertAt + stages.Count - 1) % stages.Count;
            stages[outgoing] = stages[outgoing] with { Yellow = clearance, AllRed = 0 };
            return standaloneCopy with
            {
                FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Phases = phases },
                Stages = stages,
                Approaches = standaloneCopy.Approaches.Select(approach => approach with
                {
                    ProhibitRightOnRed = true,
                    RightTiming = null,
                }).ToArray(),
            };
        }
    }
    foreach (var wraps in new[] { false, true })
    foreach (var branchFirst in new[] { false, true })
    foreach (var clearance in new[] { 2d, 1.9 })
    {
        // Closing exit 4 removes the through path from leg 1 while keeping entry 4 active.
        // The branch from 4 and the green-only turn from 1 both enter exit 6.
        var phases = new List<SignalFilePhase> { sixGeometry.Phases[0], new(7, 4, false, false, SignalThroughRoutes.Left) };
        var stages = new List<SignalStage> { six.Stages[0], branchStage };
        if (branchFirst)
        {
            phases.Reverse();
            stages.Reverse();
        }
        stages[0] = stages[0] with { Yellow = clearance, AllRed = 0 };
        phases.AddRange(sixGeometry.Phases.Skip(1));
        stages.AddRange(six.Stages.Skip(1));
        if (wraps)
        {
            phases.Add(phases[0]);
            phases.RemoveAt(0);
            stages.Add(stages[0]);
            stages.RemoveAt(0);
        }
        var input = separateMixedPaths with
        {
            Approaches = separateMixedPaths.Approaches.Select((approach, index) => approach with
            {
                BranchDemand = index == 3 ? new(new(80), new()) : null,
                Lanes = index == 3
                    ? [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through), new(SignalTurn.Right)]
                    : six.Approaches[index].Lanes,
            }).ToArray(),
            Stages = stages,
            FiveLegGeometry = separateMixedPaths.FiveLegGeometry! with
            {
                Phases = phases, Branches = [new(4, 3, true, false)], Movements = [],
            },
        };
        var name = $"green-right-branch-{(branchFirst ? "branch-first" : "right-first")}-{(wraps ? "cycle" : "adjacent")}-{(clearance == 2 ? "clear" : "overlap")}.khcs";
        var exchange = Path.Combine(sixSave.FullName, name);
        SignalFiles.Write(branchProject, input);
        var project = SignalFiles.Read(branchProject);
        SignalFiles.WriteOfficial(exchange, project);
        if (args.Length == 1) File.Copy(exchange, Path.Combine(args[0], name), overwrite: true);
        var imported = SignalFiles.Read(exchange);
        var recorded = imported.FiveLegGeometry!.Movements.Single(movement => movement is { From: 4, To: 6, Kind: "TL", Active: true });
        Check(recorded.Cars == 80 && recorded.Heavy == 0, "직진 분기 기종점 수요의 KHCS 교환");
        var importedWithDirectionalDemand = imported with
        {
            Approaches = imported.Approaches.Select((approach, index) => index == 3
                ? approach with { BranchDemand = new(new(recorded.Cars, recorded.Heavy), new()) } : approach).ToArray(),
        };
        foreach (var reopened in new[] { project, importedWithDirectionalDemand })
        {
            try
            {
                var result = SignalAnalysis.Calculate(reopened);
                Check(clearance == 2, "녹색 우회전과 분기가 같은 진출로에 동시에 진입하는 조건을 허용했습니다.");
                var movements = result.ImportedMovementResults!;
                double Capacity(int approachId, string code) =>
                    movements.Single(movement => movement.ApproachId == approachId && movement.Code == code).Capacity;
                Near(Capacity(1, "RTOG"), 2200 / 1.2 * 29.7 / input.Cycle, 1e-9, "녹색 우회전 용량");
                Near(Capacity(4, "THLOG"), 2200 * 17.7 / input.Cycle, 1e-9, "앞뒤가 분리된 직진 분기 용량");
            }
            catch (InvalidDataException error) when (clearance < 2 &&
                error.Message.Contains("녹색 우회전(1→6)가 현시 경계에서 갈래를 공유합니다", StringComparison.Ordinal)) { }
        }
    }
    foreach (var wraps in new[] { false, true })
    foreach (var explicitGreen in new[] { false, true })
    {
        var safe = MainBranchAtBoundary(2);
        SignalFiles.Write(branchProject, safe);
        var exchange = Path.Combine(sixSave.FullName, $"main-branch-boundary-{wraps}-{explicitGreen}.khcs");
        var saved = SignalFiles.Read(branchProject);
        SignalFiles.WriteOfficial(exchange, saved);
        var reopened = SignalFiles.Read(exchange);
        var stageIndex = wraps ? reopened.Stages.Count - 1 : 0;
        Check(reopened.Stages[stageIndex].ThroughLeftWindow == (explicitGreen ? new SignalBranchWindow(0, 30) : null) &&
            reopened.FiveLegGeometry!.Branches.Any(mark => mark is { From: 1, Lane: 3, Left: true }),
            "본 현시 안 분기의 KHCS 녹색 입력 왕복");
        SignalAnalysis.Calculate(reopened);
        var movement = SignalAnalysis.Calculate(saved).Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
        Near(movement.Green, 29.7, 1e-9, "본 현시 안 분기 유효녹색");
        Near(movement.Capacity, 2200 * .965 * 29.7 / safe.Cycle, 1e-9, "본 현시 안 분기 용량");
        var tooShort = MainBranchAtBoundary(1.9);
        SignalFiles.WriteOfficial(exchange, tooShort);
        foreach (var input in new[] { tooShort, SignalFiles.Read(exchange) })
        {
            try
            {
                SignalAnalysis.Calculate(input);
                throw new InvalidOperationException("본 현시 안 분기와 다음 보호 이동의 시간 중첩을 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("접근로 1의 분기와 접근로 2의", StringComparison.Ordinal) &&
                error.Message.Contains("현시 경계에서 갈래를 공유합니다", StringComparison.Ordinal)) { }
        }

        SignalInput MainBranchAtBoundary(double clearance)
        {
            var stage = branched.Stages[0] with { Yellow = clearance, AllRed = 0, ThroughLeftWindow = explicitGreen ? new(0, 30) : null };
            return branched with
            {
                Stages = wraps ? [.. branched.Stages.Skip(1), stage] : [stage, .. branched.Stages.Skip(1)],
                FiveLegGeometry = branched.FiveLegGeometry with
                {
                    Phases = wraps ? [.. sixGeometry.Phases.Skip(1), sixGeometry.Phases[0]] : sixGeometry.Phases,
                },
                Approaches = branched.Approaches.Select(approach => approach with
                {
                    ProhibitRightOnRed = true,
                    RightTiming = null,
                }).ToArray(),
            };
        }
    }
    var optimizableBranch = branched with
    {
        Stages = branched.Stages.Select((stage, index) => index == 0
            ? stage with { MinimumGreen = 5, Yellow = 0, AllRed = 0, ThroughLeftWindow = new(0, 28) }
            : stage with { MinimumGreen = 5 }).ToArray(),
        Approaches = branched.Approaches.Select((approach, index) => approach with
        {
            ProhibitRightOnRed = true, RightTiming = null,
            Through = index == 0 ? new(15) : new(400),
            BranchDemand = index == 0 ? new(new(15), new()) : null,
        }).ToArray(),
        FiveLegGeometry = branched.FiveLegGeometry! with { Branches = [new(1, 3, true, false)] },
    };
    var fixedBranchTiming = SignalAnalysis.Optimize(optimizableBranch);
    Check(fixedBranchTiming.Input.Stages[0].Green >= 30 - 1e-8, "최적화 후보가 분기 녹색 끝과 진입연장까지 보존");
    Check(fixedBranchTiming.Input.Stages[0].ThroughLeftWindow == new SignalBranchWindow(0, 28),
        "최적화 후보가 분기 녹색 입력 보존");
    var fixedBranchRechecked = SignalAnalysis.Calculate(fixedBranchTiming.Input);
    Near(fixedBranchRechecked.Delay, fixedBranchTiming.Candidate.Delay!.Value, 1e-9, "최적화 후보의 분석 결과 재현");
    Check(fixedBranchRechecked.ImportedMovementResults!.SequenceEqual(fixedBranchTiming.Candidate.ImportedMovementResults!),
        "편람 최적화 후보의 이동류 원시 결과 재현");
    var branchBounds = SignalAnalysis.OptimizationCycleBounds(optimizableBranch);
    Near(branchBounds.Minimum, 68, 1e-8, "주기 입력의 분기 녹색 종료 시각과 일반 최소 녹색 반영");
    var branchCycles = SignalAnalysis.OptimizeRange(optimizableBranch, 193, 197, 2);
    Check(branchCycles.All(trial => trial.Timing.RequestedCycleFound),
        "분기와 보호 이동이 겹치는 초기 배분에서 다른 현시로 주기 차이를 재배분");
    var tooShortForClearance = SignalAnalysis.OptimizeRange(optimizableBranch, 68, 70, 2);
    Check(tooShortForClearance[0].Timing is { RequestedCycleFound: false, UnavailableReason: not null } &&
        tooShortForClearance[1].Timing.RequestedCycleFound, "현시 조건을 충족하지 못한 주기만 비교에서 제외");
    foreach (var trial in branchCycles.Concat(tooShortForClearance).Where(trial => trial.Timing.RequestedCycleFound))
    {
        var checkedTrial = SignalAnalysis.Calculate(trial.Timing.Input);
        Near(checkedTrial.Cycle, (double)trial.Cycle, 1e-8, "검토 주기의 분석 가능 후보");
        Near(checkedTrial.Delay, trial.Timing.Candidate.Delay!.Value, 1e-9, "검토 주기 후보의 지체 재현");
    }
    Console.WriteLine("제8장 6지 분기 신호 최적화 · 현시 경계와 분기 녹색 하한 검증");
    var standaloneWithoutMainBranch = standaloneCopy with
    {
        Stages = [standaloneCopy.Stages[0] with { Yellow = 1.9, AllRed = 0 }, .. standaloneCopy.Stages.Skip(1)],
        FiveLegGeometry = standaloneCopy.FiveLegGeometry! with
        {
            Branches = standaloneCopy.FiveLegGeometry.Branches.Where(mark => !mark.Right).ToArray(),
        },
        Approaches = [standaloneCopy.Approaches[0] with { BranchDemand = new(new(50, 5), new()) },
            .. standaloneCopy.Approaches.Skip(1)],
    };
    var standaloneOnlyGreen = SignalAnalysis.Calculate(standaloneWithoutMainBranch).Approaches[0].Groups
        .Single(group => group.ThroughRoutes == SignalThroughRoutes.Left).Green;
    Near(standaloneOnlyGreen, 17.7, 1e-9, "분기 전용 현시가 있으면 본 현시의 녹색을 추가하지 않음");
    Console.WriteLine("제8장 6지 본 현시 안 분기 · 직접 지정 및 공통 녹색의 KHCS 교환과 진입연장 경계 검증");
    Console.WriteLine("제8장 6지 분기·보호 현시 진입연장 · 주기 경계 포함 4개 배치의 허용·상충 경계 검증");
    Console.WriteLine($"제8장 6지 동시 분기 · {concurrentResult.Cycle:F0}초 주기 · 유효녹색 {concurrentlyServed.Green:F1}초 · 용량 {standaloneCapacity:F2}/{concurrentCapacity:F2}pcph");
    var splitMain = SignalAnalysis.Calculate(standaloneCopy with
    {
        FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Branches = mixed.FiveLegGeometry!.Branches },
    }).Approaches[0];
    var mainUsesSharedLane = splitMain.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Main);
    var leftUsesSharedLane = splitMain.Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    Check(mainUsesSharedLane.Lanes.Contains(3) && leftUsesSharedLane.Lanes.SequenceEqual(new[] { 3 }),
        "주 직진과 분기가 같은 물리적 차로를 별도 현시에 사용");
    Near(leftUsesSharedLane.Capacity, standaloneCapacity, 1e-9, "분기 현시의 독립 용량");
    Near(mainUsesSharedLane.Capacity, 2200 * (1 + .965) * 29.7 / 220, 1e-9, "본 현시에서 공용차로와 전용차로의 용량 합계");
    foreach (var invalid in new[]
    {
        standaloneCopy with
        {
            Stages = [branched.Stages[0] with { ThroughLeftWindow = new(0, 18) }, ..branched.Stages.Skip(1),
                branchStage with { Yellow = 0, AllRed = 0 }],
        },
        standaloneCopy with
        {
            Stages = [.. branched.Stages, branchStage with { Yellow = 0, AllRed = 0 }, branchStage],
            FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Phases = [.. standaloneCopy.FiveLegGeometry.Phases, branchPhase with { Number = 8 }] },
        },
        standaloneCopy with { Stages = [.. branched.Stages, branchStage with { Permissions = [new(six.Approaches[1].Direction, SignalTurn.Through)] }] },
    })
    {
        try
        {
            SignalAnalysis.Calculate(invalid);
            throw new Exception("분기 전용 현시의 중복 녹색 또는 허용 범위 밖 동시 이동");
        }
        catch (InvalidDataException) { }
    }
    var splitGreen = branchStage with { Green = 9.15 };
    var secondPhase = branchPhase with { Number = 8 };
    var clustered = standaloneCopy with
    {
        Stages = [.. branched.Stages, splitGreen, splitGreen],
        FiveLegGeometry = standaloneCopy.FiveLegGeometry with { Phases = [.. sixGeometry.Phases, branchPhase, secondPhase] },
    };
    var spread = clustered with
    {
        Stages = [..branched.Stages.Take(3), splitGreen, ..branched.Stages.Skip(3), splitGreen],
        FiveLegGeometry = standaloneCopy.FiveLegGeometry with
        {
            Phases = [..sixGeometry.Phases.Take(3), branchPhase, ..sixGeometry.Phases.Skip(3), secondPhase],
        },
        Approaches = clustered.Approaches.Select((approach, index) => approach with
        {
            RightTiming = approach.RightTiming! with { PedestrianGreenStart = (index + 1) * 33 + (index >= 3 ? 13.15 : 0) },
        }).ToArray(),
    };
    SignalFiles.Write(branchProject, spread);
    var spreadCopy = SignalFiles.Read(branchProject);
    Check(spreadCopy.FiveLegGeometry!.Phases[3] == branchPhase && spreadCopy.FiveLegGeometry.Phases[^1] == secondPhase,
        "6지 분기 전용 현시 두 개의 배치 저장·재열기");
    static SignalLaneGroup LeftSplit(SignalInput plan) => SignalAnalysis.Calculate(plan).Approaches[0].Groups
        .Single(group => group.ThroughRoutes == SignalThroughRoutes.Left);
    var combinedGreen = standaloneCopy with { Stages = [.. timed.Stages, branchStage] };
    SignalFiles.Write(branchProject, combinedGreen);
    var combinedGreenCopy = SignalFiles.Read(branchProject);
    Check(combinedGreenCopy.Stages[0].ThroughLeftWindow == new SignalBranchWindow(6, 18) &&
        combinedGreenCopy.FiveLegGeometry!.Phases[^1] == branchPhase, "6지 본 현시 안 분기 녹색과 전용 현시 저장·재열기");
    var combinedGreenLeft = LeftSplit(combinedGreenCopy);
    Near(combinedGreenLeft.Green, 35.4, 1e-9, "6지 본 현시 안 녹색과 전용 현시의 유효녹색 합산");
    Near(combinedGreenLeft.Capacity, 2123 * 35.4 / 220, 1e-9, "6지 두 분기 녹색의 합산 용량");
    Near(combinedGreenLeft.UniformDelay, (174.3 * 174.3 + 10.3 * 10.3) / (2 * 220) * 2123 / (2123 - 59),
        1e-9, "6지 두 분기 녹색 사이와 주기의 마지막 적색 구간을 반영한 균일지체");
    var combinedGreenResult = SignalAnalysis.Calculate(combinedGreenCopy);
    Check(combinedGreenResult.Cycle == 220 && combinedGreenResult.Volume == standaloneResult.Volume, "6지 본 현시 안 녹색 추가 후 주기·수요 보존");
    Near(combinedGreenResult.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Green,
        23.7, 1e-9, "6지 별도 현시 없는 우측 분기 녹색");
    Console.WriteLine($"제8장 6지 분기 녹색 병용 · 유효녹색 {combinedGreenLeft.Green:F1}초 · 용량 {combinedGreenLeft.Capacity:F2}pcph · 균일지체 {combinedGreenLeft.UniformDelay:F2}초/대");
    var clusteredResult = LeftSplit(clustered);
    var spreadResult = LeftSplit(spreadCopy);
    Near(clusteredResult.Green, 17.7, 1e-9, "6지 반복 녹색 유효시간 합계");
    Near(clusteredResult.Capacity, 2123 * 17.7 / 224.3, 1e-9, "6지 반복 녹색 차로군 용량");
    Near(spreadResult.Capacity, clusteredResult.Capacity, 1e-9, "6지 배치가 다른 반복 녹색의 동일 용량");
    Near(clusteredResult.UniformDelay, (202.3 * 202.3 + 4.3 * 4.3) / (2 * 224.3) * 2123 / (2123 - 59),
        1e-9, "6지 연속 배치 반복 녹색의 대기행렬 면적");
    Near(spreadResult.UniformDelay, 103.3 * 103.3 / 224.3 * 2123 / (2123 - 59),
        1e-9, "6지 균등 배치 반복 녹색의 대기행렬 면적");
    var splitOverload = spreadCopy with
    {
        Approaches = [spreadCopy.Approaches[0] with { BranchDemand = new(new(500), new(75)) }, .. spreadCopy.Approaches.Skip(1)],
    };
    var splitSaturation = LeftSplit(splitOverload);
    Near(splitSaturation.UniformDelay, 51.65, 1e-9, "6지 포화상태 균등 배치 반복 녹색의 균일지체");
    Check(splitSaturation.Saturation > 1 && splitSaturation.IncrementalDelay > 0, "6지 반복 녹색 과포화 증분지체");
    var residual = LeftSplit(clustered with { Approaches = splitOverload.Approaches.Select((approach, index) =>
        approach with { RightTiming = clustered.Approaches[index].RightTiming }).ToArray() });
    Near(residual.UniformDelay, (8.85 * 150.65 + 4.3 * 101.15 + 8.85 * 51.65 + 202.3 * 202.3 / 2) / 224.3,
        1e-9, "6지 첫 녹색에서 남은 대기행렬의 다음 녹색 이월");
    SignalBranchQueueChecks.Verify(timed, SignalThroughRoutes.Left, "6지 본 현시 안 단일 녹색", 2.8);
    SignalBranchQueueChecks.Verify(chained, connected.ThroughRoutes, "6지 두 공용 직진차로", .8, 1.7);
    SignalBranchQueueChecks.Verify(spread, SignalThroughRoutes.Left, "6지 두 녹색 균등 배치", 2.8, saturatedUniform: 51.65);
    SignalBranchQueueChecks.Verify(clustered, SignalThroughRoutes.Left, "6지 두 녹색 연속 배치", 2.8,
        saturatedUniform: (8.85 * 150.65 + 4.3 * 101.15 + 8.85 * 51.65 + 202.3 * 202.3 / 2) / 224.3);
    var exactlyAtCapacity = spread with
    {
        Approaches = [spread.Approaches[0] with { BranchDemand = new(new(spreadResult.Capacity * spread.Approaches[0].Phf), new(75)) },
            .. spread.Approaches.Skip(1)],
    };
    SignalBranchQueueChecks.Verify(exactlyAtCapacity, SignalThroughRoutes.Left, "6지 반복 녹색 포화도 1", 2.8, saturatedUniform: 51.65);
    SignalBranchQueueChecks.Verify(splitOverload, SignalThroughRoutes.Left, "6지 반복 녹색 과포화", 2.8, saturatedUniform: 51.65);
    Console.WriteLine($"제8장 6지 반복 분기 녹색 · 용량 {spreadResult.Capacity:F2}pcph · 균일지체 {clusteredResult.UniformDelay:F2}/{spreadResult.UniformDelay:F2}초/대");
    Console.WriteLine($"제8장 6지 분기 전용 현시 · {standaloneResult.Cycle:F0}초 주기 · 유효녹색 {standaloneLeft.Green:F1}초 · 용량 {standaloneLeft.Capacity:F2}pcph");
    Console.WriteLine($"제8장 6지 전용·공용 평형 · 용량 {equalized.Capacity:F2}pcph · 수요 {equalized.Demand:F2}pcph · 포화도 {equalized.Saturation:F6}");
    Console.WriteLine($"제8장 6지 공용 분기 · {sharedGroup.Capacity:F2}pcph · {sharedGroup.Delay:F6}초/대 · {sharedRows.Length} 이동류");
    Console.WriteLine($"제8장 6지 전용 분기 · 좌 {branchRows["THLOG"].Capacity:F2}pcph, {branchRows["THLOG"].Delay:F6}초/대 · 우 {branchRows["THROG"].Capacity:F2}pcph, {branchRows["THROG"].Delay:F6}초/대");
}
finally { sixSave.Delete(true); }

var branchOnly = fiveLegDraft with
{
    Approaches = [fiveLegDraft.Approaches[0] with { BranchDemand = new(new(), new(25)) }, .. fiveLegDraft.Approaches.Skip(1)],
    FiveLegGeometry = fiveLegDraft.FiveLegGeometry! with { Branches = [new(1, 2, false, true)] },
};
var branchOnlyResult = SignalAnalysis.Calculate(branchOnly);
Check(branchOnlyResult.Volume == 25 && branchOnlyResult.ImportedMovementResults!
    .Where(row => row.ApproachId == 1).All(row => row.Code != "THOG"), "5지 주 직진 없이 분기 교통량만 있는 경우");
var timedFiveInput = branchOnly with
{
    Stages = [branchOnly.Stages[0] with { ThroughRightWindow = new(20, 10) }, .. branchOnly.Stages.Skip(1)],
};
var timedFive = SignalAnalysis.Calculate(timedFiveInput);
Near(timedFive.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
    2200 * 9.7 / 165, 1e-9, "5지 주 직진 수요 없이 본 현시 끝까지 분기 녹색");
var fiveDirectFolder = Directory.CreateTempSubdirectory("khcm26-five-leg-direct-");
try
{
    var fiveDirectFile = Path.Combine(fiveDirectFolder.FullName, "five-direct-branch-timed.khcs");
    SignalFiles.WriteOfficial(fiveDirectFile, timedFiveInput);
    var directCopy = SignalFiles.Read(fiveDirectFile);
    var directResult = SignalAnalysis.CalculateKhcsRecordedBranchComparison(directCopy);
    Near(directResult.Approaches[0].Demand, 25, 1e-9, "전체 교차로 수요가 분기에만 있는 5지 KHCS 기종점 계산");
    var withOtherDemand = timedFiveInput with
    {
        Approaches = [timedFiveInput.Approaches[0], timedFiveInput.Approaches[1] with { Left = new(50) },
            .. timedFiveInput.Approaches.Skip(2)],
    };
    SignalFiles.WriteOfficial(fiveDirectFile, withOtherDemand);
    var fiveExchange = SignalFiles.Read(fiveDirectFile);
    var betaOpen = SignalAnalysis.CalculateKhcsBetaComparison(fiveExchange);
    var betaRecorded = SignalAnalysis.CalculateKhcsRecordedBranchComparison(fiveExchange);
    Near(betaOpen.Delay, 57.72925193852717, 1e-9, "5지 직접 분기 KHCS 열기 평균지체");
    Near(betaRecorded.Delay, 63.184940021450068, 1e-9, "5지 직접 분기 기종점 반영 평균지체");
    CheckFiveLegMovements(betaOpen, Path.Combine(fiveLegFolder, "five-direct-branch-timed-open.csv"), "5지 직접 분기 KHCS 열기");
    CheckFiveLegMovements(betaRecorded, Path.Combine(fiveLegFolder, "five-direct-branch-timed-recorded.csv"), "5지 직접 분기 기종점 반영");
    SignalMultilegTimingChecks.VerifyDirect("five-direct-branch-timed", withOtherDemand);
    if (args.Length == 1)
        File.Copy(fiveDirectFile, Path.Combine(args[0], Path.GetFileName(fiveDirectFile)), overwrite: true);
}
finally { fiveDirectFolder.Delete(true); }
var independentFive = SignalAnalysis.Calculate(branchOnly with
{
    Stages = [.. branchOnly.Stages, new SignalStage { Green = 10, Yellow = 3, AllRed = 1 }],
    FiveLegGeometry = branchOnly.FiveLegGeometry with
    {
        Phases = [.. branchOnly.FiveLegGeometry.Phases, new SignalFilePhase(5, 1, false, false, SignalThroughRoutes.Right)],
    },
});
Check(independentFive is { Cycle: 179, Volume: 25 }, "5지 우측 분기 전용 현시와 주 직진 무수요");
Near(independentFive.Approaches[0].Groups.Single(group => group.ThroughRoutes == SignalThroughRoutes.Right).Capacity,
    2200 * 9.7 / 179, 1e-9, "5지 우측 분기 전용 현시 용량");
var sharedFive = branchOnly with
{
    Approaches = [branchOnly.Approaches[0] with
    {
        Through = new(75),
        Lanes = [new(SignalTurn.Left), new(SignalTurn.Through), new(SignalTurn.Through, 2.9), new(SignalTurn.Right)],
    }, .. branchOnly.Approaches.Skip(1)],
    FiveLegGeometry = branchOnly.FiveLegGeometry! with
    {
        Branches = [new(1, 2, false, true, Main: true), new(1, 3, false, true, Main: true)],
    },
};
var sharedFiveResult = SignalAnalysis.Calculate(sharedFive);
var sharedFiveGroup = sharedFiveResult.Approaches[0].Groups.Single(group => group.Turns == SignalTurn.Through);
Near(sharedFiveGroup.Capacity, 778.14, 1e-9, "5지 동일 이동류를 허용하는 두 공용차로의 용량");
Near(sharedFiveResult.ImportedMovementResults!.Single(row => row.ApproachId == 1 && row.Code == "THROG").Capacity,
    778.14 / 4, 1e-9, "5지 두 공용차로의 우측 분기 용량 배분");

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

DiamondChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Diamond"));
var diamondOneInput = DiamondExamples.Load(1);
var diamondOne = DiamondAnalysis.Calculate(diamondOneInput);
var diamondTwo = DiamondAnalysis.Calculate(DiamondExamples.Load(2));
Near(diamondOne.Delay, 142.70150739678644, 1e-9, "제9장 예제 1 공식 베타 평균제어지체");
Near(diamondOne.Delay, 142.7, .05, "제9장 예제 1 편람 평균제어지체");
Check(diamondOne.Los == "E" && diamondOne.Groups.Count == 12, "제9장 예제 1 결합부 LOS와 전용 회전차로");
Near(diamondOne.MaximumSaturation, 1.8574294974974095, 1e-9, "제9장 예제 1 최대 포화도");
Near(diamondOne.Groups.Single(g => g.Group is { Leg: DiamondLeg.NorthRamp, Code: "LT" }).GreenLoss,
    2.6010797840431907, 1e-9, "제9장 예제 1 상류 대기행렬 손실");
Near(diamondOne.Routes.Single(r => r.Code == "E").Delay, 515.9009689807871, 1e-9, "제9장 예제 1 두 교차로 통과 지체");
Near(diamondTwo.Delay, 59.39540746756174, 1e-9, "제9장 예제 2 공식 베타 평균제어지체");
Near(diamondTwo.Delay, 59.4, .05, "제9장 예제 2 편람 평균제어지체");
Check(diamondTwo.Los == "C" && diamondTwo.Groups.Count(g => g.Group.Code == "TR") == 2, "제9장 예제 2 공용 우회전차로");
Near(diamondTwo.Groups.Single(g => g.Group is { Leg: DiamondLeg.EastLink, Code: "TH" }).GreenLoss,
    29.08, 1e-9, "제9장 예제 2 하류 미사용 녹색시간");
Check(DiamondAnalysis.CalculateBetaComparison(diamondOneInput with { LinkLength = 200 }).Groups.All(g => g.GreenLoss == 0),
    "제9장 200m 경계에서 두 교차로 독립 분석");
var diamondChanged = DiamondAnalysis.Calculate(diamondOneInput with
    { BasicSaturationFlow = 2000, GreenExtension = 2.4, StartupLoss = 1.8 });
Near(diamondChanged.Delay, 173.22210474893191, 1e-9, "제9장 조사조건 변경 파일 베타 평균제어지체");
Check(diamondChanged.Los == "F", "제9장 조사조건 변경 파일 베타 서비스수준");
for (var index = 0; index < diamondChanged.Groups.Count; index++)
{
    Near(diamondChanged.Groups[index].Group.SaturationFlow, diamondOne.Groups[index].Group.SaturationFlow * 2000 / 2200,
        1e-9, "제9장 기본포화교통류율 설정 반영");
    Near(diamondChanged.Groups[index].EffectiveGreen, diamondOne.Groups[index].EffectiveGreen + .9,
        1e-9, "제9장 식 9-9 진행연장시간·출발손실시간 설정 반영");
}
var diamondExchangeFolder = Directory.CreateTempSubdirectory("khcm26-diamond-");
try
{
    var diamondSurvey = diamondOneInput with
    {
        SurveyTime = "15:45 ~ 16:00", Surveyor = "김조사", WestName = "서측", EastName = "동측",
        BasicSaturationFlow = 2000, GreenExtension = 2.4, StartupLoss = 1.8,
        Approaches = diamondOneInput.Approaches.Select(a => a.Leg == DiamondLeg.WestRoad
            ? a with { UpstreamLinkLength = 280, CruiseSpeed = 75, KhcsDetails = new(BusStopDistance: 42, Pedestrians: 130) }
            : a).ToArray(),
    };
    var official = Path.Combine(diamondExchangeFolder.FullName, "diamond-survey-export.khcs");
    var project = Path.ChangeExtension(official, ".khcm26");
    DiamondFiles.WriteOfficial(official, diamondSurvey);
    DiamondFiles.Write(project, DiamondFiles.Read(official));
    var reopened = DiamondFiles.Read(project);
    Check(reopened with { Approaches = diamondSurvey.Approaches, Signals = diamondSurvey.Signals } == diamondSurvey &&
        reopened.Approaches.SequenceEqual(diamondSurvey.Approaches) && reopened.Signals.SequenceEqual(diamondSurvey.Signals),
        "제9장 KHCS 교환과 조사 정보, 기하구조, 호환 자료의 저장·재열기");
    Near(DiamondAnalysis.Calculate(reopened).Delay, diamondChanged.Delay, 1e-9, "제9장 조사 정보 교환 후 지체");
    if (args.Length == 1)
    {
        Directory.CreateDirectory(args[0]);
        File.Copy(official, Path.Combine(args[0], Path.GetFileName(official)), overwrite: true);
        for (var number = 1; number <= 2; number++)
            DiamondFiles.WriteOfficial(Path.Combine(args[0], $"diamond-export-{number}.khcs"), DiamondExamples.Load(number));
    }
}
finally { diamondExchangeFolder.Delete(true); }
if (args.Length == 1)
{
    Directory.CreateDirectory(args[0]);
    for (var i = 1; i <= 2; i++)
    {
        var file = Path.Combine(args[0], $"diamond-example-{i}.khcm26");
        var input = DiamondExamples.Load(i);
        DiamondFiles.Write(file, input);
        Check(DiamondFiles.IsDiamond(file), "제9장 프로젝트 종류 확인");
        Near(DiamondAnalysis.Calculate(DiamondFiles.Read(file)).Delay, DiamondAnalysis.Calculate(input).Delay, 1e-9,
            "제9장 저장 및 다시 열기");
    }
}
Console.WriteLine($"제9장 예제 1·2 공식 베타 및 편람 검증 · {diamondOne.Delay:F4}초/대 {diamondOne.Los} · {diamondTwo.Delay:F4}초/대 {diamondTwo.Los}");

ArterialChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Arterial"));
for (var i = 1; i <= 3; i++)
{
    var arterialInput = ArterialExamples.Load(i);
    var arterial = ArterialAnalysis.Calculate(arterialInput);
    var expectedTime = new[] { 395.2, 394.8, 300.8 }[i - 1];
    Near(arterial.Length, 2200, 1e-9, "제12장 예제 길이");
    Near(arterial.TravelTime, expectedTime, 1e-9, "제12장 편람 예제 평균통행시간");
    Near(arterial.Speed, 7920 / expectedTime, 1e-9, "제12장 편람 예제 평균통행속도");
    Check(arterial.Los == (i == 3 ? "C" : "D") && arterial.Thresholds.Count == 6, "제12장 서비스수준과 등급 기준");
    if (args.Length == 1)
    {
        var file = Path.Combine(args[0], $"arterial-example-{i}.khcm26");
        ArterialFiles.Write(file, arterialInput);
        Check(ArterialFiles.IsArterial(file), "제12장 프로젝트 형식");
        Near(ArterialAnalysis.Calculate(ArterialFiles.Read(file)).Speed, arterial.Speed, 1e-9, "제12장 저장 및 재열기");
    }
    Console.WriteLine($"제12장 예제 {i} · {arterial.TravelTime:F1}초 · {arterial.Speed:F4}km/h · LOS {arterial.Los}");
}

var pedestrianCases = Enumerable.Range(1, 6).Select(i => PedestrianAnalysis.Calculate(PedestrianExamples.Load(i))).ToArray();
Check(pedestrianCases.Select(p => p.Los).SequenceEqual(["C", "C", "E", "C", "D", "D"]), "제13장 편람 예제 6건 서비스수준");
Near(pedestrianCases[0].Flow, 1827 / 54d, 1e-9, "제13장 보도폭과 보행교통류율");
Check(pedestrianCases[0].Density is null && pedestrianCases[0].StandardDensity == "≤0.60" &&
    pedestrianCases[0].StandardSpace == "≥1.7", "제13장 보행속도 미입력 시 표 13-1 기준값");
Near(pedestrianCases[1].Flow, 1011 / 45d, 1e-9, "제13장 계단 보행교통류율");
Near(pedestrianCases[2].Density, 3.75, 1e-9, "제13장 대기공간 밀도");
Near(pedestrianCases[3].RequiredWidth, 5.8, 1e-9, "제13장 설계 최소 보도폭");
Near(pedestrianCases[4].RequiredWidth, 4.5, 1e-9, "제13장 설계 계단폭");
Near(pedestrianCases[5].RequiredArea, 28.8, 1e-9, "제13장 설계 대기공간 면적");
var pedestrianBetaFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Pedestrian");
var pedestrianBetaCases = File.ReadLines(Path.Combine(pedestrianBetaFolder, "beta-results.csv")).Skip(1)
    .Select(line => line.Split(',')).Where(row => row[1] == "reopen").GroupBy(row => row[0]).ToArray();
Check(pedestrianBetaCases.Length == 14, "제13장 베타 파일 왕복 검증 14건");
foreach (var sample in pedestrianBetaCases)
{
    var input = PedestrianFiles.Read(Path.Combine(pedestrianBetaFolder, sample.Key + ".khcs"));
    var result = PedestrianAnalysis.Calculate(input);
    var expected = sample.ToDictionary(row => row[2], row => row[3]);
    Check(result.Los == expected["LOS"], $"제13장 {sample.Key} 베타 서비스수준");
    var pedestrianDesign = input.Mode == PedestrianMode.Design;
    foreach (var (metric, actual) in new (string, double?)[]
    {
        ("FlowRate", result.Flow), ("EffectiveWidth", pedestrianDesign ? null : result.EffectiveWidth),
        ("Density", result.Density), ("Area", result.Area), ("OccupiedSpace", pedestrianDesign ? null : result.SpacePerPerson),
        ("RequiredEffectiveWidth", pedestrianDesign ? result.EffectiveWidth : null),
        ("RoundedEffectiveWidth", result.RoundedEffectiveWidth), ("SuggestedActualWidth", result.ActualWidthBeforeRounding),
        ("RequiredArea", result.RequiredArea), ("DesignOccSpace", pedestrianDesign ? result.SpacePerPerson : null),
        ("ServiceFlowRate", result.ServiceFlow),
    })
        if (actual.HasValue)
            Near(actual, double.Parse(expected[metric], System.Globalization.CultureInfo.InvariantCulture), 1e-9,
                $"제13장 {sample.Key} 베타 {metric}");
    if (sample.Key == "small-wait-design")
    {
        Near(result.RequiredArea, 29.28, 1e-9, "편람 식 13-11 대기공간 설계 면적 원값");
        Near(result.RecommendedArea, 29.3, 1e-9, "대기공간 설계 면적 0.1㎡ 단위 표시값");
    }
}
Console.WriteLine("제13장 보행자시설 베타 재저장 14건 주요 지표 대조");
PedestrianChecks.Verify(Path.Combine(pedestrianBetaFolder, "Matrix"));
var pedestrianBoundaries = File.ReadLines(Path.Combine(pedestrianBetaFolder, "los-boundaries.csv")).Skip(1).ToArray();
Check(pedestrianBoundaries.Length == 30, "제13장 표 13-1~13-3 서비스수준 경계 30건");
foreach (var line in pedestrianBoundaries)
{
    var row = line.Split(',');
    var facility = (PedestrianFacility)int.Parse(row[1]);
    var boundaryResult = PedestrianAnalysis.Calculate(new()
    {
        Facility = facility, Direct = facility != PedestrianFacility.Walkway,
        Width = double.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture),
        People = double.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture),
    });
    Check(boundaryResult.Los == row[4], $"제13장 {row[0]} 서비스수준 경계");
}
if (args.Length == 1)
{
    for (var i = 1; i <= 6; i++)
    {
        var file = Path.Combine(args[0], $"pedestrian-example-{i}.khcm26");
        var input = PedestrianExamples.Load(i);
        PedestrianFiles.Write(file, input);
        Check(PedestrianFiles.IsPedestrian(file) && PedestrianFiles.Read(file) == input, "제13장 프로젝트 저장 및 재열기");
    }
}
Console.WriteLine("제13장 보행자시설 운영·계획설계 6개 예제 검증");

var formatFolder = Directory.CreateTempSubdirectory("khcm26-format-");
try
{
    var arterialFile = Path.Combine(formatFolder.FullName, "arterial-endpoints.khcs");
    for (var i = 1; i <= 3; i++)
    {
        var arterial = ArterialExamples.Load(i) with { StartPoint = "서쪽 시작점", EndPoint = "동쪽 종점" };
        ArterialFiles.WriteOfficial(arterialFile, arterial);
        var reopened = ArterialFiles.Read(arterialFile);
        Check(reopened.StartPoint == arterial.StartPoint && reopened.EndPoint == arterial.EndPoint &&
            reopened.Segments.SequenceEqual(arterial.Segments) && reopened.Samples.SequenceEqual(arterial.Samples),
            "간선도로 KHCS 시종점·구간·통행시간 저장·재열기");
        Near(ArterialAnalysis.Calculate(reopened).Speed, ArterialAnalysis.Calculate(arterial).Speed, 1e-9, "간선도로 KHCS 형식 왕복");
        if (i == 3)
        {
            var result = ArterialAnalysis.Calculate(reopened);
            Near(result.Speed, 26.329787234042552, 1e-9, "제12장 시종점 교환 파일 베타 평균통행속도");
            Near(result.Delay, 137, 1e-9, "제12장 시종점 교환 파일 베타 총지체");
            Check(result.Los == "C", "제12장 시종점 교환 파일 베타 서비스수준");
        }
    }
    var pedestrianFile = Path.Combine(formatFolder.FullName, "pedestrian-obstacles.khcs");
    var pedestrian = PedestrianExamples.Load(1) with
    {
        Obstacles = [new("벤치", PedestrianObstacleSide.Left, .7, 21), new("실측", PedestrianObstacleSide.Unspecified, .2)],
    };
    PedestrianFiles.WriteOfficial(pedestrianFile, pedestrian);
    var imported = PedestrianFiles.Read(pedestrianFile);
    Check(imported.Obstacles!.SequenceEqual(pedestrian.Obstacles!), "공식 보행지장시설의 이름·위치·폭원");
    Near(PedestrianAnalysis.Calculate(imported).EffectiveWidth, 3.4, 1e-9, "보행지장시설 폭원 합산 우선");
    var walkwayResult = PedestrianAnalysis.Calculate(imported);
    Near(walkwayResult.Flow, 35.8235294117647, 1e-9, "제13장 지장시설 교환 파일 베타 보행교통류율");
    Check(walkwayResult.Los == "D", "제13장 지장시설 교환 파일 베타 서비스수준");
    var localProject = Path.ChangeExtension(pedestrianFile, "khcm26");
    PedestrianFiles.Write(localProject, imported);
    Check(PedestrianFiles.Read(localProject).Obstacles!.SequenceEqual(pedestrian.Obstacles!), "지장시설 프로젝트 저장·재열기");
    var fractionalObstacle = pedestrian with
    {
        People = 2132, Obstacles = [new("실측", PedestrianObstacleSide.Unspecified, .237)],
    };
    PedestrianFiles.WriteOfficial(pedestrianFile, fractionalObstacle);
    var fractionalImported = PedestrianFiles.Read(pedestrianFile);
    Near(fractionalImported.Obstacles!.Single().Width, .237, 1e-12, "KHCS 내보내기 원본 방해폭원 정밀도");
    Check(PedestrianAnalysis.Calculate(fractionalImported).Los == "C" &&
        PedestrianFiles.KhcsObstaclePrecisionNotice(fractionalImported)!.Contains("C → D"), "KHCS 재저장 정밀도에 의한 서비스수준 변경");
    PedestrianFiles.Write(localProject, fractionalImported);
    Check(PedestrianFiles.Read(localProject).Obstacles!.SequenceEqual(fractionalObstacle.Obstacles!), "자체 프로젝트 0.237m 보존");
    var exactWidth = fractionalObstacle with
    {
        Width = 1.13, People = 588, Obstacles = [new("실측", PedestrianObstacleSide.Unspecified, .01)],
    };
    Check(PedestrianFiles.KhcsObstaclePrecisionNotice(exactWidth) is null &&
        PedestrianAnalysis.Calculate(exactWidth).Los == "C", "식 13-8 유효폭 1.12m, 정확히 35인/분/m의 경계");
    Check(PedestrianAnalysis.Calculate(exactWidth with { People = 588.000001 }).Los == "D",
        "실제로 기준 교통류율을 초과하면 다음 등급");
    foreach (var (narrowPedestrian, limit, grade, higherGrade) in new (PedestrianInput, double, string, string)[]
    {
        (new() { Width = 1.2, Obstacles = [new("실측", PedestrianObstacleSide.Unspecified, 1.1)], People = 75 }, 50, "D", "E"),
        (new() { Width = 4.1, Obstacles = [new("실측 1", PedestrianObstacleSide.Left, 2.1),
            new("실측 2", PedestrianObstacleSide.Right, 1.9)], People = 50, PeakMinutes = 10 }, 50, "D", "E"),
        (new() { Facility = PedestrianFacility.Stairway, Width = 1.2, Obstruction = 1.1, People = 45 }, 30, "C", "D"),
    })
    {
        PedestrianFiles.Write(localProject, narrowPedestrian);
        var reopenedNarrow = PedestrianFiles.Read(localProject);
        var result = PedestrianAnalysis.Calculate(reopenedNarrow);
        Near(result.EffectiveWidth, .1, 1e-15, "차감 후 유효폭 0.1m");
        Near(result.Flow, limit, 1e-12, "유효폭 경계의 보행교통류율");
        Check(result.Los == grade && PedestrianAnalysis.Calculate(reopenedNarrow with { People = narrowPedestrian.People - .000001 }).Los == grade &&
            PedestrianAnalysis.Calculate(reopenedNarrow with { People = narrowPedestrian.People + .000001 }).Los == higherGrade,
            "유효폭 차감 뒤 표 13-1·13-2의 LOS 경계와 전후 판정");
    }
    var shortPeakWalkway = new PedestrianInput { Width = 2, PeakMinutes = 5, People = 350, WalkingSpeed = 70 };
    var shortPeakStairs = new PedestrianInput
        { Facility = PedestrianFacility.Stairway, Direct = true, Width = 2, PeakMinutes = 10, People = 420 };
    foreach (var (survey, expectedFlow, equivalentCount) in new[]
    {
        (shortPeakWalkway, 35d, 1050d), (shortPeakStairs, 21d, 630d),
    })
    {
        var result = PedestrianAnalysis.Calculate(survey);
        Near(result.Flow, expectedFlow, 1e-10, "제13장 단시간 관측 보행교통류율");
        Check(result.Los == (survey.Facility == PedestrianFacility.Walkway ? "C" : "B"), "제13장 단시간 관측 LOS 경계");
        PedestrianFiles.Write(localProject, survey);
        Check(PedestrianFiles.Read(localProject) == survey, "제13장 관측 시간·원본 인원 보존");
        PedestrianFiles.WriteOfficial(pedestrianFile, survey);
        var exchanged = PedestrianFiles.Read(pedestrianFile);
        Check(exchanged is { PeakMinutes: 15 } && exchanged.People == equivalentCount &&
            PedestrianAnalysis.Calculate(exchanged) == result, "제13장 KHCS 15분 환산 파일 재계산");
    }
    var oddTenMinuteCount = shortPeakWalkway with { People = 701, PeakMinutes = 10 };
    Check(PedestrianAnalysis.Calculate(oddTenMinuteCount).Los == "D", "제13장 홀수 관측 인원 계산");
    try
    {
        PedestrianFiles.WriteOfficial(pedestrianFile, oddTenMinuteCount);
        throw new InvalidOperationException("제13장 베타에서 소수 보행량이 누락되는 파일을 내보낼 수 없음");
    }
    catch (InvalidDataException error) { Check(error.Message.Contains("정수"), "제13장 KHCS 환산 인원 정수 제약 안내"); }
    foreach (var invalidCount in new[]
    {
        PedestrianExamples.Load(3) with { People = 30.25 }, PedestrianExamples.Load(6) with { People = 61.25 },
        PedestrianExamples.Load(4) with { People = 1575.01 }, PedestrianExamples.Load(5) with { People = 2580.25 },
    })
    {
        PedestrianFiles.Write(localProject, invalidCount);
        Check(PedestrianFiles.Read(localProject) == invalidCount, "제13장 자체 파일에 소수 인원 보존");
        var existing = File.ReadAllBytes(pedestrianFile);
        try
        {
            PedestrianFiles.WriteOfficial(pedestrianFile, invalidCount);
            throw new InvalidOperationException("제13장 KHCS 정수 입력란의 소수 인원 손실 차단");
        }
        catch (InvalidDataException error) { Check(error.Message.Contains("정수"), "제13장 KHCS 인원 정수 제약 안내"); }
        Check(File.ReadAllBytes(pedestrianFile).SequenceEqual(existing), "제13장 거부 시 기존 KHCS 파일 보존");
    }
    foreach (var (sample, key, value, field) in new[]
    {
        (PedestrianExamples.Load(4), "V15est", 2147483648d, "2147483648"),
        (PedestrianExamples.Load(6), "N", 1e17, "100000000000000000"),
        (PedestrianExamples.Load(4) with { Direct = true }, "VDirect", 105.01, "105.01"),
        (PedestrianExamples.Load(5) with { Direct = true }, "VDirect", 1e17, "100000000000000000"),
        (PedestrianExamples.Load(4) with { Direct = true }, "VDirect", 1e-8, "0.00000001"),
    })
    {
        PedestrianFiles.WriteOfficial(pedestrianFile, sample with { People = value });
        Check(File.ReadLines(pedestrianFile).Contains($"IN.{key}={field}") && PedestrianFiles.Read(pedestrianFile).People == value,
            "제13장 KHCS 인원 및 분당 보행량의 유효 숫자 표기");
    }
    var designWidth = PedestrianExamples.Load(4) with { Direct = true };
    foreach (var (rate, expectedWidth) in new[] { (1e-8, .1), (104.999999999, 3d), (105d, 3d), (105.000000001, 3.1) })
        Near(PedestrianAnalysis.Calculate(designWidth with { People = rate }).RequiredWidth, expectedWidth, 1e-12,
            "제13장 보도 설계 최소폭의 0.1m 올림 경계");
    var designArea = PedestrianExamples.Load(6);
    Near(PedestrianAnalysis.Calculate(designArea with { People = 5 }).RecommendedArea, 2.4, 1e-12,
        "제13장 대기공간 0.1㎡의 정확한 경계");
    Near(PedestrianAnalysis.Calculate(designArea with { People = 5.000000001 }).RecommendedArea, 2.5, 1e-12,
        "제13장 양의 면적 초과분을 다음 0.1㎡로 올림");
    for (var i = 1; i <= 6; i++)
    {
        PedestrianFiles.WriteOfficial(pedestrianFile, PedestrianExamples.Load(i));
        Check(PedestrianAnalysis.Calculate(PedestrianFiles.Read(pedestrianFile)) == pedestrianCases[i - 1],
            $"보행자시설 KHCS 내보내기·다시 열기 예제 {i}");
    }
    PedestrianFiles.WriteOfficial(pedestrianFile, pedestrian);

    var bicycleFile = Path.Combine(formatFolder.FullName, "bicycle-crosswalk.khcs");
    for (var i = 1; i <= 6; i++)
    {
        var example = BicycleExamples.Load(i);
        BicycleFiles.WriteOfficial(bicycleFile, example);
        var reopenedResult = BicycleAnalysis.Calculate(BicycleFiles.Read(bicycleFile));
        var expectedResult = BicycleAnalysis.Calculate(example);
        Check(reopenedResult.Los == expectedResult.Los && reopenedResult.Speed == expectedResult.Speed &&
            reopenedResult.TravelTime == expectedResult.TravelTime &&
            (reopenedResult.Signals ?? []).SequenceEqual(expectedResult.Signals ?? []), $"자전거도로 KHCS 내보내기·다시 열기 예제 {i}");
    }
    File.WriteAllLines(bicycleFile, ["2026KHCS-BIKE|v2", "Mode=3", "FacilityName=도시가로", "SegmentName=동쪽 구간",
        "Manager=김조사", "SurveyDate=2026-11-27", "TimePeriod=2", "BikeType=1", "InstallType=1", "Direction=0",
        "U_Width=2", "U_Vol1=200", "U_Vol2=0", "ISX0=횡단보도신호 이용|25|100|15|||", "SEG0=250|14", "SEG1=300|14"], new UTF8Encoding(true));
    var bicycle = BicycleFiles.Read(bicycleFile);
    Check(bicycle.Signals.Single().Pedestrian && bicycle.Segments.Select(s => s.Length).SequenceEqual([.25, .3]),
        "KHCS 자전거도시가로 횡단보도 신호와 이전 형식 구간길이 단위");
    var bicycleProject = Path.ChangeExtension(bicycleFile, "khcm26");
    BicycleFiles.Write(bicycleProject, bicycle);
    var reopenedBicycle = BicycleFiles.Read(bicycleProject);
    Check(reopenedBicycle is { SegmentName: "동쪽 구간", Manager: "김조사", SurveyDate: "2026-11-27",
        TimePeriod: 2, BikeType: 1, InstallType: 1, TwoWay: false }, "자전거도로 기본 정보 저장·재열기");
    BicycleFiles.WriteOfficial(bicycleFile, reopenedBicycle);
    Check(BicycleFiles.Read(bicycleFile).Signals.Single().Pedestrian, "내보낸 도시가로 파일의 횡단보도 신호");
    var urbanBicycle = BicycleAnalysis.Calculate(BicycleFiles.Read(bicycleFile));
    Near(urbanBicycle.Speed, 11.242484951703696, 1e-9, "제14장 횡단보도 교환 파일 베타 평균통행속도");
    Check(urbanBicycle.Los == "B", "제14장 횡단보도 교환 파일 베타 서비스수준");
    if (args.Length == 1)
    {
        File.Copy(arterialFile, Path.Combine(args[0], Path.GetFileName(arterialFile)), true);
        File.Copy(pedestrianFile, Path.Combine(args[0], Path.GetFileName(pedestrianFile)), true);
        File.Copy(bicycleFile, Path.Combine(args[0], Path.GetFileName(bicycleFile)), true);
    }
}
finally { formatFolder.Delete(true); }
Console.WriteLine("제13·14장 KHCS 형식 왕복 · 지장시설 개별 정보 · 자전거 기본 정보·횡단보도 신호·길이 단위");

TransitChecks.Verify(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Transit"));
var busInput = TransitExamples.Load();
var busResult = TransitAnalysis.Calculate(busInput);
Check(busResult.Stops.Count == 15 && busResult.TargetStop == 10 && busResult.Load.Persons == 63 && busResult.Load.Los == "F",
    "제15장 예제 1·2 정류장별 승하차와 최대부하");
Near(busResult.Stops[0].Dwell, 19.7, 1e-9, "제15장 첫 정류장 정차시간");
Near(busResult.EffectiveHeadway, 20 / 6d, 1e-9, "제15장 예제 3 배차간격");
Near(busResult.Hours, 17 + 50 / 60d, 1e-9, "제15장 예제 3 운행시간");
Check(busResult.HeadwayLos == "B" && busResult.HoursLos == "C", "제15장 예제 3 배차·운행 서비스수준");
Near(busResult.Dwell, 46.4, 1e-9, "제15장 예제 4 부록 A 정차시간");
Near(busResult.BerthCapacity, .55 * 3600 * .91 / (16 + 46.4 * .55), 1e-9, "제15장 식 15-2");
Check(busResult.Berths == 4 && busResult.Efficiency == 2.55, "제15장 예제 5 정차면 수·이용효율");
Near(busResult.PersonCapacity, busResult.BerthCapacity!.Value * 2.55 * 55, 1e-8, "제15장 예제 6 사람용량");
Near(busResult.Stops[6].Dwell, 63.76, 1e-9, "제15장 예제 1 7번 정류장 승차요율 및 베타 대조");
Near(busResult.Stops[9].Dwell, 72.44, 1e-9, "제15장 예제 1 10번 정류장 승차요율 및 베타 대조");
Near(busResult.Stops[11].Dwell, 25.5, 1e-9, "제15장 예제 1 12번 정류장 하차시간 및 베타 대조");
var peakTransit = new TransitInput
{
    DwellMode = TransitDwell.PeakAverage, PeakBoarding = 10, PeakAlighting = 5,
    Seats = 31, Onboard = 32, GreenRatio = 0, PassengersPerBus = 55,
};
var noGreenTransit = TransitAnalysis.Calculate(peakTransit);
Near(noGreenTransit.Dwell, 36.4, 1e-9, "정류장 없는 직접 최대부하에 대한 베타의 첨두 자동 입석 판정");
Check(noGreenTransit.Notices.Any(note => note.Contains("첨두 입석 자동 판정")), "정류장 자료 없는 첨두 입석 안내");
Check(noGreenTransit is { BerthCapacity: 0, StopCapacity: 0, PersonCapacity: 0 } &&
    noGreenTransit.Notices.Any(note => note.Contains("유효녹색시간이 0")), "식 15-2·15-4·15-6 유효녹색 0 경계");
Near(TransitAnalysis.Calculate(peakTransit with { Onboard = 31 }).Dwell, 36.4, 1e-9, "좌석 수와 탑승인원이 같을 때의 첨두 자동 판정");
Near(TransitAnalysis.Calculate(peakTransit with { Standees = TransitStandee.Absent }).Dwell, 36.4, 1e-9, "첨두 입석 없음 직접 입력 우선");
Near(TransitAnalysis.Calculate(peakTransit with { Onboard = 0, Standees = TransitStandee.Present }).Dwell, 46.4, 1e-9,
    "첨두 입석 있음 직접 입력 우선");
Check(TransitAnalysis.Calculate(peakTransit with { Interrupted = false }).BerthCapacity > 0, "연속류에서 신호 녹색비 미적용");
var noPassengers = TransitAnalysis.Calculate(peakTransit with
{
    Bus = TransitBus.Seated, DwellMode = TransitDwell.FromStops, Onboard = 0,
    Stops = [new("무수요", 0, 0)], GreenRatio = 1,
});
Check(noPassengers.Load is { Persons: 0, PersonsPerSeat: null, AreaPerPerson: null, Los: null } &&
    noPassengers.Stops[0].Dwell == peakTransit.DoorTime, "좌석형 무수요 부하 및 문 개폐시간");
var emptyPeak = TransitAnalysis.Calculate(peakTransit with { PeakBoarding = 0, PeakAlighting = 0, GreenRatio = 1 });
Near(emptyPeak.Dwell, peakTransit.DoorTime, 1e-9, "첨두 평균에서 승하차가 없을 때");
var emptyObserved = TransitAnalysis.Calculate(peakTransit with { DwellMode = TransitDwell.Observed, ObservedDwell = 0, Onboard = 0, GreenRatio = 1 });
Check(emptyObserved.Dwell == 0 && emptyObserved.BerthCapacity > 0, "정차시간 관측값 0과 양의 소거시간");
var maximumTransit = TransitAnalysis.Calculate(peakTransit with
{
    PeakBoarding = int.MaxValue, PeakAlighting = int.MaxValue, GreenRatio = 1, Berths = int.MaxValue,
    Stops = Enumerable.Range(1, 60).Select(i => new TransitStop(i.ToString(),
        i % 2 == 1 ? int.MaxValue : 0, i % 2 == 0 ? int.MaxValue : 0)).ToArray(),
});
Check(maximumTransit is { Efficiency: 2.65, Load.Persons: int.MaxValue, Stops.Count: 60 } &&
    double.IsFinite(maximumTransit.Dwell) && maximumTransit.StopCapacity > 0, "60개 정류장·Int32 인원 경계 및 표 15-10 효율");
try
{
    TransitAnalysis.Calculate(peakTransit with { Stops = [new("앞", int.MaxValue, 0), new("뒤", 1, 0)] });
    throw new Exception("정류장 승차 합계 범위 초과를 허용함");
}
catch (InvalidDataException error) { Check(error.Message.Contains("탑승 인원 합계"), "정류장 탑승 인원 범위 초과 안내"); }

var transitExchangeFolder = Directory.CreateTempSubdirectory("khcm26-transit-");
try
{
    var exchange = Path.Combine(transitExchangeFolder.FullName, "transit-export.khcs");
    var custom = new TransitInput
    {
        Name = "검증 노선", Bus = TransitBus.Circular, Metro = false, Interrupted = false,
        Seats = 24, Area = 16.05, StandingArea = 3.65, FirstBus = "22:30", LastBus = "01:15",
        Headway = 10, DwellMode = TransitDwell.Observed, ObservedDwell = 38, TargetStop = 3,
        BusBay = true, Berths = 2, PassengersPerBus = 30,
        Stops = [new("학교, 정문", 4, 0) { AlightingBlank = true }, new("자료 미입력", 0, 0, Included: false),
            new("구청", 1, 2)],
    };
    TransitFiles.WriteOfficial(exchange, custom);
    Check(TransitFiles.IsTransit(exchange) && File.ReadLines(exchange).Contains("DwellMode=D"), "대중교통 KHCS 분석 종류와 직접 정차시간");
    var imported = TransitFiles.Read(exchange);
    var local = Path.ChangeExtension(exchange, ".khcm26");
    TransitFiles.Write(local, imported);
    var reopened = TransitFiles.Read(local);
    Check(reopened with { Stops = custom.Stops } == custom && reopened.Stops.SequenceEqual(custom.Stops),
        "대중교통 파일 왕복에서 입석 면적, 대상 정류장, 정류장별 미입력 보존");
    var customResult = TransitAnalysis.Calculate(reopened);
    Check(customResult.Stops.Select(s => s.Number).SequenceEqual([1, 3]) && customResult.TargetStop == 3 &&
        customResult.HeadwayLos == "A", "빈 정류장 번호와 중소도시 10분 경계");
    Near(customResult.Hours, 2.75, 1e-9, "대중교통 자정을 넘는 운행시간");
    Near(customResult.BerthCapacity, 3600 * .81 / (16.5 + 38), 1e-9, "제15장 식 15-1 연속류 정차면 용량");
    Near(customResult.PersonCapacity, 3600 * .81 * 1.75 * 30 / (16.5 + 38), 1e-9, "제15장 식 15-5 연속류 사람용량");
    Check(TransitAnalysis.Calculate(reopened with { Headway = 10.01 }).HeadwayLos == "B", "중소도시 10분 초과 경계");
    Check(TransitAnalysis.Calculate(reopened with { LastBus = "", FirstBus = "", OperatingHours = 20 }).HoursLos == "B" &&
        TransitAnalysis.Calculate(reopened with { LastBus = "", FirstBus = "", OperatingHours = 20.01 }).HoursLos == "A",
        "제15장 표 15-6 운행시간 20시간 경계");
    var seatVehicle = TransitAnalysis.StandardVehicle(TransitBus.Seated);
    var seated = custom with
    {
        Bus = TransitBus.Seated, Seats = seatVehicle.Seats, Area = seatVehicle.Area, StandingArea = seatVehicle.StandingArea,
        DoorTime = seatVehicle.DoorTime, DwellMode = TransitDwell.FromStops, TargetStop = 1,
        FirstBus = "", LastBus = "", OperatingHours = 14, QueuePercentage = 30, Berths = 1,
        Stops = [new("출발", 24, 0), new("도착", 0, 24)],
    };
    var seatResult = TransitAnalysis.Calculate(seated);
    Check(seatResult.Load.Persons == 24 && seatResult.Load.Los == "B" && seatResult.HoursLos == "E",
        "제15장 좌석형·정류장 자료 산정 베타 서비스수준");
    Near(seatResult.Dwell, 83.36, 1e-9, "제15장 좌석형 정류장 자료 산정 베타 정차시간");
    Near(seatResult.Clearance, 16, 1e-9, "제15장 표 15-8 좌석형 버스베이 소거시간");
    Near(seatResult.BerthCapacity, 3600 * .91 / (16 + 83.36), 1e-9, "제15장 좌석형 연속류 식 15-1");
    if (args.Length == 1)
    {
        File.Copy(exchange, Path.Combine(args[0], Path.GetFileName(exchange)), overwrite: true);
        TransitFiles.WriteOfficial(Path.Combine(args[0], "transit-manual-export.khcs"), busInput);
    }
}
finally { transitExchangeFolder.Delete(true); }
if (args.Length == 1)
{
    var file = Path.Combine(args[0], "transit-example.khcm26");
    TransitFiles.Write(file, busInput);
    Check(TransitFiles.IsTransit(file), "제15장 프로젝트 형식");
    Near(TransitAnalysis.Calculate(TransitFiles.Read(file)).PersonCapacity, busResult.PersonCapacity!.Value, 1e-9, "제15장 저장 및 재열기");
}
Console.WriteLine($"제15장 예제 1~6 · 최대부하 {busResult.Load.Persons}인 · 정차 {busResult.Dwell:F2}초 · 정류장 {busResult.StopCapacity:F4}대/시");

var bicycleCases = Enumerable.Range(1, 6).Select(i => BicycleAnalysis.Calculate(BicycleExamples.Load(i))).ToArray();
Check(bicycleCases.Select(result => result.Los).SequenceEqual(["A", "D", "C", "C", "D", "B"]), "제14장 편람 예제 서비스수준");
Near(bicycleCases[0].Ratio, .912, .001, "제14장 기본구간 예제 1 속도비");
Near(bicycleCases[1].Ratio, .695, .001, "제14장 기본구간 예제 2 속도비");
Near(bicycleCases[2].Ratio, .728, .001, "제14장 기본구간 예제 3 속도비");
Near(bicycleCases[3].Signals!.Single().Delay, 19.41, .01, "제14장 신호교차로 차량신호 제어지체");
Near(bicycleCases[4].Signals!.Single().Delay, 25.52, .01, "제14장 신호교차로 보행신호 제어지체");
Near(bicycleCases[5].Speed, 11.3, .06, "제14장 도시가로 평균 통행속도");
if (args.Length == 1)
    for (var i = 1; i <= 6; i++)
    {
        var file = Path.Combine(args[0], $"bicycle-example-{i}.khcm26");
        BicycleFiles.Write(file, BicycleExamples.Load(i));
        Check(BicycleFiles.IsBicycle(file) && BicycleAnalysis.Calculate(BicycleFiles.Read(file)).Los == bicycleCases[i - 1].Los,
            "제14장 프로젝트 저장 및 재열기");
    }
Console.WriteLine("제14장 자전거도로 기본구간·신호교차로·도시가로 6개 예제 검증");

var bicycleFixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Bicycle");
BicycleBasicChecks.Verify(Path.Combine(bicycleFixtureFolder, "BasicMatrix"));
BicycleBasicChecks.VerifyGeometryBounds(Path.Combine(bicycleFixtureFolder, "BasicGeometry"));
BicycleBasicChecks.VerifyFlowBounds(Path.Combine(bicycleFixtureFolder, "BasicFlowBounds"), 16, 128);
BicycleBasicChecks.VerifyFlowBounds(Path.Combine(bicycleFixtureFolder, "BasicDemandBounds"), 17, 124);
BicycleSignalChecks.Verify(Path.Combine(bicycleFixtureFolder, "SignalLimits"));
BicycleSignalChecks.VerifyUrban(Path.Combine(bicycleFixtureFolder, "UrbanMatrix"));
BicycleSignalChecks.VerifyUrbanCompositeLos(Path.Combine(bicycleFixtureFolder, "UrbanCompositeLos"));
BicycleSignalChecks.VerifyUrbanInputBounds(Path.Combine(bicycleFixtureFolder, "UrbanInputBounds"));
BicycleSignalChecks.VerifyUrbanSegmentBounds(Path.Combine(bicycleFixtureFolder, "UrbanSegmentBounds"));
BicycleSignalChecks.VerifyUrbanTimingBounds(Path.Combine(bicycleFixtureFolder, "UrbanTimingBounds"));
BicycleSignalChecks.VerifyUrbanRowOrder(Path.Combine(bicycleFixtureFolder, "UrbanRowOrder"));
BicycleSignalChecks.VerifySignalTypeExchange(Path.Combine(bicycleFixtureFolder, "SignalTypeExchange"));
BicycleSignalChecks.VerifyStandaloneInputs(Path.Combine(bicycleFixtureFolder, "SignalInputBounds"));
var bicycleBetaCases = File.ReadLines(Path.Combine(bicycleFixtureFolder, "beta-results.csv")).Skip(1)
    .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
Check(bicycleBetaCases.Length == 12, "제14장 베타 대조 사례 수");
foreach (var fixture in bicycleBetaCases)
{
    var bikeInput = BicycleFiles.Read(Path.Combine(bicycleFixtureFolder, fixture.Key + ".khcs"));
    var bikeResult = BicycleAnalysis.Calculate(bikeInput);
    var metrics = fixture.ToDictionary(row => (row[1], row[2]), row => row[3]);
    Check(metrics.Count == 8, $"제14장 {fixture.Key} 베타 계산 지표 수");
    foreach (var stage in new[] { "open", "reopen" })
    {
        double Expected(string metric) => double.Parse(metrics[(stage, metric)], System.Globalization.CultureInfo.InvariantCulture);
        var label = $"제14장 {fixture.Key} {stage}";
        Check(bikeResult.Los == metrics[(stage, "OverallLOS")], label + " 서비스수준");
        switch (bikeInput.Mode)
        {
            case BicycleMode.Basic:
                Near(bikeResult.Ratio, Expected("ServiceMeasure"), 1e-9, label + " 속도비");
                Near(bikeResult.Speed, Expected("AvgTravelSpeed_kmph"), 1e-9, label + " 평균속도");
                break;
            case BicycleMode.Signal:
                Near(bikeResult.Signals!.Single().Delay, Expected("ControlDelay_s"), 1e-9, label + " 제어지체");
                break;
            case BicycleMode.Urban:
                Near(bikeResult.Speed, Expected("ServiceMeasure"), 1e-9, label + " 평균통행속도");
                break;
        }
    }
}
var constantBicycleSpeed = new BicycleInput
{
    TwoWay = false, Width = 1.2, Forward = [new(15, 0, 400), new(), new()],
};
var constantSpeedResult = BicycleAnalysis.Calculate(constantBicycleSpeed);
var constantSpeedPassing = constantSpeedResult.Passing![0];
Near(constantSpeedPassing.OrdinaryPasses, (18.5 - 15) * 400 / 15, 1e-9, "식 14-2의 표준편차 0 추월 횟수");
Near(constantSpeedPassing.OrdinaryLoss, 44.43266796207973, 1e-9, "식 14-7~14-9의 표준편차 0 감속 손실");
Near(constantSpeedResult.Ratio, .9878080700042332, 1e-12, "피추월차 평균속도로 수렴한 통행속도비");
var sameBicycleSpeed = BicycleAnalysis.Calculate(constantBicycleSpeed with { Forward = [new(18.5, 0, 400), new(), new()] });
Check(sameBicycleSpeed.Ratio == 1 && sameBicycleSpeed.Passing![0].OrdinaryPasses == 0,
    "기준 통행자와 같은 속도에서는 추월 없음");

var bicycleSignalFolder = Directory.CreateTempSubdirectory("khcm26-bicycle-signal-");
try
{
    var bikeSignalPath = Path.Combine(bicycleSignalFolder.FullName, "signal.khcs");
    var bikeSignalExample = BicycleExamples.Load(5);
    foreach (var row in new BicycleSignal[]
    {
        new(40, 100, true, 35, Width: 0, Bikes: 0, Pmd: 0),
        new(43, 105, true, 28, Width: 1.75, Bikes: 190),
    })
    {
        var bikeSignalInput = bikeSignalExample with { Signals = [row] };
        BicycleFiles.WriteOfficial(bikeSignalPath, bikeSignalInput);
        var originalSignal = BicycleAnalysis.Calculate(bikeSignalInput).Signals!.Single();
        var exportedSignal = BicycleAnalysis.Calculate(BicycleFiles.Read(bikeSignalPath)).Signals!.Single();
        Near(exportedSignal.Demand, originalSignal.Demand, 1e-9, "제14장 행별 교통량 내보내기와 분석 일치");
        Near(exportedSignal.Capacity, originalSignal.Capacity, 1e-9, "제14장 행별 도로폭 내보내기와 분석 일치");
        Near(exportedSignal.Delay, originalSignal.Delay, 1e-9, "제14장 행별 기본값·부분 입력 제어지체");
    }
    var maximumGreen = bikeSignalExample with { Signals = [new(100, 222)] };
    BicycleFiles.WriteOfficial(bikeSignalPath, maximumGreen);
    Check(BicycleFiles.Read(bikeSignalPath).Signals.Single().Green == 100, "제14장 KHCS 녹색시간 저장 상한");
    var extendedGreen = maximumGreen with { Signals = [new(111, 222)] };
    var accepted = true;
    try { BicycleFiles.WriteOfficial(bikeSignalPath, extendedGreen); }
    catch (InvalidDataException) { accepted = false; }
    Check(!accepted && BicycleFiles.Read(bikeSignalPath).Signals.Single().Green == 100, "제14장 KHCS 녹색시간 상한 초과 시 기존 파일 보존");
    var bikeProjectPath = Path.ChangeExtension(bikeSignalPath, ".khcm26");
    BicycleFiles.Write(bikeProjectPath, extendedGreen);
    var savedGreen = BicycleFiles.Read(bikeProjectPath);
    Check(savedGreen.Signals.Single().Green == 111, "제14장 자체 프로젝트 녹색시간 111초 보존");
    Near(BicycleAnalysis.Calculate(savedGreen).Signals?.Single().Delay,
        BicycleAnalysis.Calculate(extendedGreen).Signals!.Single().Delay, 1e-9, "제14장 자체 프로젝트 장주기 재계산");
    foreach (var (width, factor) in new[]
    {
        (.99, .8), (1d, .8), (1.25, .835), (1.5, .87), (1.75, .895), (2d, .92), (2.25, .96), (2.5, 1d), (2.51, 1d),
    })
    {
        var candidate = BicycleExamples.Load(4) with { Width = width };
        Near(BicycleAnalysis.Calculate(candidate).Signals!.Single().Capacity, 3000 * factor * .4, 1e-9, "표 14-21 폭 구간과 내삽 용량");
    }
    var pedestrianBike = BicycleExamples.Load(4) with { Signals = [new(6.18, 100, true, 20)] };
    Check(BicycleAnalysis.Calculate(pedestrianBike).Signals!.Single() is { EffectiveGreen: 0, Capacity: 0, Delay: 50 },
        "식 14-24의 차감 시간이 횡단보도 녹색보다 길 때");
    Near(BicycleAnalysis.Calculate(pedestrianBike with { Signals = [new(6.2, 100, true, 20)] }).Signals!.Single().EffectiveGreen,
        6.2 - 2.3 - 20 * 3.6 / 18.5, 1e-10, "식 14-24의 양의 유효녹색 경계");
    var maximumCycle = BicycleExamples.Load(4) with { Signals = [new(70, 300)] };
    BicycleFiles.WriteOfficial(bikeSignalPath, maximumCycle);
    var maximumCycleResult = BicycleAnalysis.Calculate(BicycleFiles.Read(bikeSignalPath));
    Near(maximumCycleResult.Signals!.Single().Delay, 95.0546875, 1e-9, "단독 교차로 베타 주기 300초");
    var longerCycle = maximumCycle with { Signals = [new(70, 301)] };
    accepted = true;
    try { BicycleFiles.WriteOfficial(bikeSignalPath, longerCycle); }
    catch (InvalidDataException) { accepted = false; }
    Check(!accepted && BicycleFiles.Read(bikeSignalPath).Signals.Single().Cycle == 300, "단독 교차로 주기 상한 초과 시 기존 파일 보존");
    BicycleFiles.Write(bikeProjectPath, longerCycle);
    Check(BicycleFiles.Read(bikeProjectPath).Signals.Single().Cycle == 301 &&
        BicycleAnalysis.Calculate(BicycleFiles.Read(bikeProjectPath)).Signals!.Single().Delay > maximumCycleResult.Signals!.Single().Delay,
        "자체판에서 301초 주기와 해당 지체 보존");
    var longerUrban = BicycleExamples.Load(6) with { Signals = [new(101, 301)] };
    BicycleFiles.WriteOfficial(bikeSignalPath, longerUrban);
    Check(BicycleFiles.Read(bikeSignalPath).Signals.Single() == longerUrban.Signals.Single(),
        "도시가로 표 행에서 300초·100초 초과 보존");
    var urbanLinks = BicycleExamples.Load(6) with
    {
        Width = 0, Signals = [], Segments = [new(0, 0), new(.25, 18), new(.75, 9), new(0, 21)],
    };
    BicycleFiles.Write(bikeProjectPath, urbanLinks);
    BicycleFiles.WriteOfficial(bikeSignalPath, BicycleFiles.Read(bikeProjectPath));
    var savedLinks = BicycleFiles.Read(bikeSignalPath);
    Check(savedLinks.Signals.Count == 0 && savedLinks.Width == 0 && savedLinks.Segments.SequenceEqual(urbanLinks.Segments),
        "신호 0개와 부분 구간을 두 파일 형식에 보존");
    var linksResult = BicycleAnalysis.Calculate(savedLinks);
    Near(linksResult.TravelTime, 350, 1e-9, "식 14-27의 부분 구간 순행시간 합");
    Near(linksResult.Speed, 3600d / 350, 1e-9, "식 14-27의 신호가 없는 도시가로 속도");
    Check(linksResult is { Los: "B", Signals.Count: 0 }, "표 14-25 서비스수준과 신호 결과 0개");
    var comparison = urbanLinks with { Width = 1.8, Signals = [new(60, 60)] };
    Near(BicycleAnalysis.Calculate(comparison).Speed, 3600d / 350, 1e-9, "지체 0초 교차로 대조군");
    foreach (var invalid in new[]
    {
        urbanLinks with { Segments = [new(.25, 0)] }, urbanLinks with { Segments = [new(0, 18)] },
        urbanLinks with { Width = 2, Mode = BicycleMode.Signal },
    })
    {
        var rejected = false;
        try { BicycleAnalysis.Calculate(invalid); }
        catch (InvalidDataException) { rejected = true; }
        Check(rejected, "부분 구간의 유효 거리·속도와 단독 교차로의 신호 필요 조건");
    }
    Console.WriteLine($"제14장 도시가로 자전거도로 · 신호 0개 · {linksResult.TravelTime}초 · {linksResult.Speed:F8}km/h · LOS {linksResult.Los}");
}
finally { bicycleSignalFolder.Delete(true); }
Console.WriteLine("제14장 베타 12건 열기·재열기 대조와 신호 입력 기본값 검증");

var bicycleBoundaries = File.ReadLines(Path.Combine(bicycleFixtureFolder, "los-boundaries.csv")).Skip(1)
    .Select(line => line.Split(',')).ToArray();
Check(bicycleBoundaries.Length == 40 && bicycleBoundaries.Select(row => row[0]).Distinct().Count() == 40,
    "제14장 서비스수준 경계 대조 사례 수");
foreach (var row in bicycleBoundaries)
{
    double Number(int i) => double.Parse(row[i], System.Globalization.CultureInfo.InvariantCulture);
    var label = $"제14장 {row[0]}";
    var demand = Number(3);
    var mode = row[0].Split('-')[0];
    var bikeInput = mode switch
    {
        "basic" => new BicycleInput { TwoWay = false, Width = 1.2, Forward = [new(9, 3.6, demand), new(), new()] },
        "signal" => new BicycleInput { Mode = BicycleMode.Signal, Width = 2, Bikes = demand, Signals = [new(Number(4), Number(5))] },
        "urban" => new BicycleInput
        {
            Mode = BicycleMode.Urban, Width = 2, Bikes = demand, Signals = [new(Number(4), Number(5))],
            Segments = [new(.5, Number(6)), new(.5, Number(6))],
        },
        _ => throw new InvalidDataException(label),
    };
    var bikeResult = BicycleAnalysis.Calculate(bikeInput);
    var measure = bikeInput.Mode switch
    {
        BicycleMode.Basic => bikeResult.Ratio!.Value,
        BicycleMode.Signal => bikeResult.Signals!.Single().Delay,
        _ => bikeResult.Speed!.Value,
    };
    Near(measure, Number(7), 1e-9, label + " 베타 서비스척도");
    Check(bikeResult.Los == row[8], label + " 베타 서비스수준");
    var boundary = Number(1);
    Check(row[2] switch
    {
        "below" => measure < boundary - 1e-9,
        "equal" => Math.Abs(measure - boundary) <= 1e-9,
        "above" => measure > boundary + 1e-9,
        _ => false,
    }, label + " 편람 경계 상대 위치");
}
Console.WriteLine("제14장 표 14-18·14-22·14-25 서비스수준 경계 40건 대조");

var bicyclePmdOnly = new BicycleInput
{
    TwoWay = false, Width = 1.2, Forward = [new(), new(20, 2.2, 200), new()],
};
var bicyclePmdResult = BicycleAnalysis.Calculate(bicyclePmdOnly);
Near(bicyclePmdResult.Ratio, .9991616835238013, 1e-9, "제14장 전동PMD만 있는 기본구간 속도비");
Near(bicyclePmdResult.Speed, 21.981557037523629, 1e-9, "제14장 전동PMD만 있는 기본구간 평균속도");
Check(bicyclePmdResult.Los == "A", "제14장 전동PMD만 있는 기본구간 서비스수준");
try
{
    BicycleAnalysis.Calculate(bicyclePmdOnly with { Forward = [new(), new(), new(4.5, 1.5, 90)] });
    throw new InvalidOperationException("제14장 분석 방향에 자전거와 전동PMD가 없으면 식 14-23의 속도비를 산정할 수 없음");
}
catch (InvalidDataException) { }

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
var sharedTurnInput = new RoundaboutInput { Form = RoundaboutForm.TwoLanes, Diameter = 45, Approaches = sharedTurnApproaches };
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

var highwayCases = new (int Number, double OfficialCapacity, double OfficialDensity, string Los, double ManualCapacity, double RoundedFactor)[]
{
    (1, 3920, 12.176423200859292, "C", 3924, .91),
    (2, 3722.1825914741707, 12.986037360487533, "C", 3717, .88),
    (5, 3831.52, 12.065970727874399, "C", 3822, .95),
    (6, 3223.0909090909086, 15.136353656808163, "D", 3226, .91),
};
foreach (var example in highwayCases)
{
    var highway = HighwayAnalysis.Calculate(HighwayExamples.Load(example.Number));
    Near(highway.Capacity, example.OfficialCapacity, 1e-8, $"공식 KHCS 제2장 예제 {example.Number} 용량");
    Near(highway.Density, example.OfficialDensity, 1e-8, $"공식 KHCS 제2장 예제 {example.Number} 밀도");
    Check(highway.Grade == example.Los, $"공식 KHCS 제2장 예제 {example.Number} LOS");
    // The printed worked solution carries a two-decimal heavy vehicle factor through the capacity equation.
    var printedCapacity = highway.Capacity / highway.HeavyVehicleFactor * example.RoundedFactor;
    Near(printedCapacity, example.ManualCapacity, .5, $"편람 제2장 예제 {example.Number} 용량");
    Console.WriteLine($"제2장 예제 {example.Number} · {highway.Capacity:F4} 대/시 · 밀도 {highway.Density:F4} · LOS {highway.Grade}");
}
var basic = new HighwayInput { Volume = 2300, Phf = 1, DesignSpeed = 80 };
Near(HighwayAnalysis.Calculate(basic).Capacity, 4000, 1e-9, "표 2-7 설계속도 80");
Near(HighwayAnalysis.Calculate(basic with { Volume = 4000 }).Density, 28, 1e-9, "용량 경계 밀도");
Check(HighwayAnalysis.Calculate(basic with { Volume = 4000 }).Grade == "E", "용량 경계 LOS E");
Check(HighwayAnalysis.Calculate(basic with { Volume = 4001 }) is { Grade: "F", CapacityExceeded: true }, "용량 초과 LOS F");
var combined = HighwayAnalysis.Calculate(basic with { Tunnel = true, TunnelLengthM = 1000, WorkZone = true,
    Lanes = 3, OpenLanes = 2, WorkLengthKm = 3, Weather = HighwayWeather.RainHeavy, Night = true, SpeedLimit = 100 });
Near(combined.Capacity, 1850 * 2 * .933 * .933 * .945 * .86 * .93, 1e-9, "복합 조건과 제한속도 적용");
const decimal compoundDemand = 1850m * .95m * .80m * 2 * .939m * .933m * .945m * .90m * .97m * .95m;
var compoundAtCapacity = basic with
{
    Volume = compoundDemand, Phf = .95m, Lanes = 3, HeavyPercent = 25, LaneWidth = 3.25m,
    Tunnel = true, TunnelLengthM = 999, WorkZone = true, OpenLanes = 2, WorkLengthKm = 3,
    Weather = HighwayWeather.RainHeavy, Night = true,
};
var compoundAt = HighwayAnalysis.Calculate(compoundAtCapacity);
Check(compoundAt is { Grade: "E", VolumeCapacityRatio: 1, EstimatedDensity: 28 },
    "복합 용량 보정 후 정확히 용량에 도달하면 LOS E");
var compoundBelow = HighwayAnalysis.Calculate(compoundAtCapacity with { Volume = compoundDemand - .000001m });
var compoundAbove = HighwayAnalysis.Calculate(compoundAtCapacity with { Volume = compoundDemand + .000001m });
Check(compoundBelow is { Grade: "E", EstimatedDensity: < 28 } &&
    compoundAbove is { Grade: "F", CapacityExceeded: true, EstimatedDensity: null },
    "검출 가능한 실제 용량 초과는 LOS F이며 밀도 수치 없음");
Near(compoundAbove.HeavyVehicleFactor, .8, 1e-9, "과포화 판정에도 용량 산정의 중차량 보정계수 유지");
var slopePlanning = HighwayAnalysis.Calculate(HighwayExamples.Load(2) with
{
    Mode = HighwayMode.Planning, ForecastYears = 15, AnnualGrowthPercent = 5,
});
Check(slopePlanning is { EstimatedDensity: not null, Planning.Future: { Grade: "F", EstimatedDensity: null } },
    "경사지 장래 LOS F는 안정류 보간 밀도가 없음");

Near(HighwayAnalysis.Calculate(basic with { Tunnel = true, TunnelLengthM = 2000 }).TunnelFactor, .932, 1e-9, "터널 2 km 경계");
Near(HighwayAnalysis.Calculate(basic with { WorkZone = true, WorkLengthKm = 2.99m }).WorkLengthFactor, 1, 1e-9, "공사 3 km 미만");
Near(HighwayAnalysis.Calculate(basic with { GradePercent = 6, GradeLengthM = 1500, HeavyPercent = 51 }).HeavyPce,
    2, 1e-9, "편람 표 2-5의 50% 초과 환산계수");
Near(HighwayAnalysis.Calculate(basic with { LaneWidth = 3.375m, MedianClearance = 1, ShoulderClearance = 1.5m,
    Obstacle = HighwayObstacle.Both }).WidthFactor, .96, 1e-9, "표 2-1 양쪽·폭·여유 보간");
try
{
    HighwayAnalysis.Calculate(basic with { WorkZone = true, Lanes = 5, WorkLengthKm = 5 });
    throw new Exception("표 2-14 미지원 5차로 계산 허용");
}
catch (InvalidDataException) { }

var highwayFolder = Directory.CreateTempSubdirectory("khcm26-highway-");
try
{
    var official = Path.Combine(highwayFolder.FullName, "고속도로.khcs");
    var saved = Path.Combine(highwayFolder.FullName, "고속도로.khcm26");
    string[] lines =
    [
        "2026KHCS-HIGHWAY|v1", "SectionName=공식 공사구간 예제", "RouteName=노선명", "RouteNo=1", "Direction=상행",
        "StartKm=1.0", "EndKm=7.0", "Mode=0", "DesignSpeed=1", "LaneCount=3", "LaneWidth=0", "ClearMedian=0",
        "ClearShoulder=0", "Obstacle=0", "ObstacleSide=0", "Terrain=0", "Facility=0", "Volume=2000", "PHF=0.95",
        "RatioMiddle=20", "WorkZone=1", "WZOpen=1", "WZLength=6", "Rain=0", "Snow=0", "DayNight=0",
    ];
    File.WriteAllLines(official, lines, new UTF8Encoding(true));
    var before = File.ReadAllBytes(official);
    var imported = HighwayFiles.Read(official);
    Near(HighwayAnalysis.Calculate(imported).Capacity, highwayCases[^1].OfficialCapacity, 1e-8, "공식 공사구간 형식");
    HighwayFiles.Write(saved, imported);
    Check(HighwayFiles.IsHighway(official) && HighwayFiles.IsHighway(saved), "고속도로 파일 형식 식별");
    Check(imported == HighwayFiles.Read(saved), "고속도로 입력 전체 저장·재열기");
    try
    {
        HighwayFiles.Write(official, imported);
        throw new Exception("공식 파일 덮어쓰기 허용");
    }
    catch (InvalidDataException) { }
    Check(before.SequenceEqual(File.ReadAllBytes(official)), "고속도로 공식 원본 변경");
    var bridgePath = Path.Combine(highwayFolder.FullName, "highway-bridge.khcs");
    File.WriteAllLines(bridgePath, lines.Select(line => line switch { "Facility=0" => "Facility=2", "WorkZone=1" => "WorkZone=0", _ => line }));
    var bridge = HighwayFiles.Read(bridgePath);
    Check(bridge.Bridge && !bridge.Tunnel, "KHCS 교량 유형 읽기");
    HighwayFiles.Write(saved, bridge);
    Check(HighwayFiles.Read(saved).Bridge, "교량 유형 내부 저장·재열기");
    var bridgeResult = HighwayAnalysis.Calculate(bridge);
    Near(bridgeResult.Capacity, 6000, 1e-9, "KHCS 베타 교량 용량");
    Near(bridgeResult.Density, 7.7972709551656925, 1e-9, "KHCS 베타 교량 밀도");
    var normalResult = HighwayAnalysis.Calculate(bridge with { Bridge = false });
    Near(bridgeResult.Capacity, normalResult.Capacity, 1e-9, "교량은 일반구간과 같은 용량식");
    var exportPath = Path.Combine(highwayFolder.FullName, "highway-bridge-export.khcs");
    var nightBridge = bridge with { Night = true, Weather = HighwayWeather.RainLight };
    HighwayFiles.WriteOfficial(exportPath, nightBridge);
    Check(HighwayFiles.Read(exportPath) == nightBridge, "교량 KHCS 형식 왕복 및 공사 없는 기상·야간 조건");
    if (args.Length == 1)
    {
        File.Copy(exportPath, Path.Combine(args[0], "highway-bridge.khcs"), true);
        File.Copy(official, Path.Combine(args[0], "highway-example.khcs"), true);
        foreach (var example in highwayCases)
            HighwayFiles.Write(Path.Combine(args[0], $"highway-example-{example.Number}.khcm26"), HighwayExamples.Load(example.Number));
    }
}
finally { highwayFolder.Delete(true); }
Console.WriteLine("제2장 운영 예제 4건 · 용량 경계 · 복합 보정 · 공식 가져오기 · 저장/재열기 검증 통과");

var example3 = HighwayExamples.Load(3);
var planningCheck = HighwayAnalysis.Calculate(example3);
var plan = planningCheck.Planning!;
Near(planningCheck.Capacity, 5161.65163557179, 1e-8, "공식 KHCS 예제 3 용량");
Near(planningCheck.PeakFlow, 2947.3684210526317, 1e-8, "공식 KHCS 예제 3 현재 환산교통류율");
Near(planningCheck.Density, 13.800281292999271, 1e-8, "공식 KHCS 예제 3 현재 밀도");
Near(plan.Future.PeakFlow, 3411.9473684210534, 1e-8, "공식 KHCS 예제 3 장래 환산교통류율");
Near(plan.Future.Density, 16.382897895040376, 1e-8, "공식 KHCS 예제 3 장래 밀도");
Near(plan.ExpansionServiceFlow, 3871.2387266788423, 1e-8, "공식 KHCS 예제 3 확장 기준 교통량");
Near(plan.YearsToExpansion, 5.588458930434587, 1e-8, "공식 KHCS 예제 3 확장 시기");
Check(planningCheck.Grade == "C" && plan.Future.Grade == "D", "편람과 공식 KHCS의 예제 3 LOS");
Near(planningCheck.Capacity / planningCheck.HeavyVehicleFactor * .86, 5160, .01, "편람 예제 3 용량");
Near(plan.ExpansionServiceFlow / planningCheck.HeavyVehicleFactor * .86, 3870, .01, "편람 예제 3 LOS D 기준");
Near(plan.YearsToExpansion, 5.6, .05, "편람 예제 3 확장 시기");
Check(HighwayAnalysis.Calculate(example3 with { AnnualGrowthPercent = 0 }).Planning!.YearsToExpansion is null, "증가율 0 미도달");
Check(HighwayAnalysis.Calculate(example3 with { AnnualGrowthPercent = -5, Volume = 3900 }).Planning!.YearsToExpansion == 0, "현재 기준 도달");
Check(HighwayAnalysis.Calculate(example3 with { ForecastYears = 30 }).Planning!.Future.Grade == "F", "장래 수요 용량 초과");
Check(HighwayAnalysis.Calculate(example3 with { ForecastYears = 0 }).Planning!.Future.Grade == planningCheck.Grade, "현재 연도 예측");

var example4 = HighwayExamples.Load(4);
var designCheck = HighwayAnalysis.Calculate(example4);
var design = designCheck.Design!;
Near(designCheck.PeakFlow, 3888.8888888888887, 1e-8, "공식 KHCS 예제 4 PDDHV");
Near(design.ServiceFlowPerLane, 1189.4273127753304, 1e-8, "공식 KHCS 예제 4 차로당 서비스교통량");
Near(design.ExactLanes, 3.2695473251028804, 1e-8, "공식 KHCS 예제 4 올림 전 차로 수");
Near(design.ServiceFlowPerLane / designCheck.HeavyVehicleFactor * .88, 1188, .01, "편람 예제 4 차로당 서비스교통량");
Check(design.RequiredLanes == 4, "편람과 공식 KHCS의 예제 4 차로 수");
var derived = HighwayAnalysis.Calculate(example4 with { DesignDemand = HighwayDesignDemand.Aadt,
    Volume = 0, Aadt = 50000, K = .1m, D = .7m }).Design!;
Check(derived == design, "AADT에서 DDHV 환산");
var narrow = HighwayAnalysis.Calculate(example4 with { Phf = 1, Volume = 2600, LaneWidth = 3, MiddlePercent = 0, HeavyPercent = 0 });
Check(narrow.Design!.RequiredLanes == 3 && narrow.WidthFactor == .88, "차로 수 후보에 맞는 차로폭 보정");

var newModesFolder = Directory.CreateTempSubdirectory("khcm26-highway-modes-");
try
{
    var official = Path.Combine(newModesFolder.FullName, "공식 계획설계.khcs");
    var project = Path.Combine(newModesFolder.FullName, "계획설계.khcm26");
    var oldProject = Path.Combine(newModesFolder.FullName, "구버전.khcm26");
    File.WriteAllText(oldProject, """{"standardEdition":2026,"version":1,"facility":"freeway-basic","input":{"volume":2000}}""");
    Check(HighwayFiles.Read(oldProject).Mode == HighwayMode.Operation, "구버전 기본 운영분석");
    string[] common = ["2026KHCS-HIGHWAY|v1", "LaneWidth=0", "ClearMedian=0", "ClearShoulder=0", "Obstacle=0", "Facility=0"];
    foreach (var (number, sample, settings) in new (int, HighwayInput, string[])[]
    {
        (3, example3, ["Mode=1", "DesignSpeed=0", "LaneCount=3", "Terrain=1", "Grade=3", "GradeLength=450",
            "Volume=2800", "PHF=0.95", "RatioMiddle=10", "RatioHeavy=10", "Growth=5", "PlanYears=3", "ExpansionLOS=1"]),
        (4, example4, ["Mode=2", "DesignSpeed=1", "LaneCount=2", "Terrain=0", "Volume=0", "PHF=0.90",
            "RatioMiddle=23", "RatioHeavy=2", "AADT=50000", "FactorK=0.10", "FactorD=0.70", "TargetLOS=2"]),
    })
    {
        var officialLines = common.Concat(settings).Append($"SectionName={sample.Name}");
        File.WriteAllLines(official, officialLines, new UTF8Encoding(true));
        var imported = HighwayFiles.Read(official);
        Check(imported.Mode == sample.Mode && (number == 3 ? HighwayAnalysis.Calculate(imported).Planning == plan :
            HighwayAnalysis.Calculate(imported).Design == design), $"공식 예제 {number} 형식 가져오기");
        HighwayFiles.Write(project, imported);
        Check(HighwayFiles.Read(project) == imported, $"예제 {number} 모드 저장·재열기");
        if (args.Length == 1)
        {
            HighwayFiles.Write(Path.Combine(args[0], $"highway-example-{number}.khcm26"), sample);
            File.Copy(official, Path.Combine(args[0], $"highway-example-{number}.khcs"), true);
        }
    }
}
finally { newModesFolder.Delete(true); }
Console.WriteLine("제2장 계획·설계 예제 3·4 · AADT 환산 · 확장 경계 · 공식 파일 및 구버전 호환 검증 통과");

var highwayFixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Highway");
var highwayBetaCases = File.ReadLines(Path.Combine(highwayFixtureFolder, "beta-results.csv")).Skip(1)
    .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
Check(highwayBetaCases.Length == 23, "제2장 베타 파일 대조 사례 수");
var highwayBetaTemp = Directory.CreateTempSubdirectory("khcm26-highway-beta-");
try
{
    foreach (var fixture in highwayBetaCases)
    {
        var highwayInput = HighwayFiles.Read(Path.Combine(highwayFixtureFolder, fixture.Key + ".khcs"));
        var exchange = Path.Combine(highwayBetaTemp.FullName, fixture.Key + ".khcs");
        var local = Path.ChangeExtension(exchange, ".khcm26");
        HighwayFiles.WriteOfficial(exchange, highwayInput);
        HighwayFiles.Write(local, HighwayFiles.Read(exchange));
        var reread = HighwayFiles.Read(local);
        Check(reread == highwayInput, $"제2장 {fixture.Key} 교환 파일·자체 프로젝트 왕복");
        var computed = HighwayAnalysis.Calculate(reread);
        var metrics = fixture.ToDictionary(row => (row[1], row[2]), row => row[3]);
        Check(metrics.Count == 44, $"제2장 {fixture.Key} 베타 계산 지표 수");
        foreach (var stage in new[] { "open", "reopen" })
        {
            string Expected(string metric) => metrics[(stage, metric)];
            void Compare(string metric, double? value) => Near(value,
                double.Parse(Expected(metric), System.Globalization.CultureInfo.InvariantCulture), 1e-8,
                $"제2장 {fixture.Key} {stage} {metric}");
            Check(reread.Mode.ToString() == Expected("Mode"), $"제2장 {fixture.Key} {stage} 분석 모드");
            Compare("FactorWidth", computed.WidthFactor);
            Compare("FactorHV", computed.HeavyVehicleFactor);
            Compare("FactorTunnel", computed.TunnelFactor);
            Compare("FactorWorkLaneClose", computed.ClosureFactor);
            Compare("FactorWorkLength", computed.WorkLengthFactor);
            Compare("FactorWeather", computed.WeatherFactor);
            Compare("FactorDayNight", computed.NightFactor);
            if (computed.Design is { } designResult)
            {
                Compare("PDDHV", computed.PeakFlow);
                Compare("ServiceFlowTarget", designResult.ServiceFlowPerLane);
                Compare("RequiredLanesExact", designResult.ExactLanes);
                Compare("RequiredLanes", designResult.RequiredLanes);
            }
            else
            {
                Compare("Capacity", computed.Capacity);
                Compare("PeakFlowRate", computed.PeakFlow);
                Compare("Density", computed.Density);
                Compare("VCRatio", computed.VolumeCapacityRatio);
                Check(computed.Grade == Expected("LOSText"), $"제2장 {fixture.Key} {stage} 서비스수준");
            }
            if (computed.Planning is { } planningResult)
            {
                Compare("PeakFlowFuture", planningResult.Future.PeakFlow);
                Compare("DensityFuture", planningResult.Future.Density);
                Compare("ExpansionServiceFlow", planningResult.ExpansionServiceFlow);
                Compare("ExpansionYears", planningResult.YearsToExpansion);
                Check(planningResult.Future.Grade == Expected("LOSFuture"), $"제2장 {fixture.Key} {stage} 장래 서비스수준");
            }
        }
    }
}
finally { highwayBetaTemp.Delete(true); }
Console.WriteLine("제2장 운영·계획·설계 베타 23건 재저장 전후 대조 · 공사 차로폐쇄 6조합·길이 경계 · 터널 길이 3등급");
HighwayBoundaryChecks.Run(highwayFixtureFolder);

var connectorOfficial = new[] { 16.346221964071503, 17.332500671651058, 22.22565, 21.68600541029435, 16.983774597476238 };
var connectorGrades = new[] { "C", "D", "E", "D", "C" };
for (var number = 1; number <= 5; number++)
{
    var sample = ConnectorExamples.Load(number);
    var computed = ConnectorAnalysis.Calculate(sample);
    var expectedDensity = connectorOfficial[number - 1];
    if (number == 4)
    {
        // Printed Eq. 3-10 uses 4.00e-6 instead of KHCS 1.0's 4.30e-6.
        expectedDensity += .00589 * (computed.Main.Peak - computed.Ramp.Peak) * .0000003 * computed.Main.Peak;
    }
    Near(computed.Density, expectedDensity, 1e-10, $"제3장 예제 {number} 밀도 대조");
    Check(computed.Los == connectorGrades[number - 1], $"제3장 예제 {number} LOS");
    if (number == 5)
    {
        Check(computed.Design is { MinimumLength: 284, RecommendedLength: 300 }, "공식 KHCS 예제 5 가속차로 길이");
        var at250 = ConnectorAnalysis.Calculate(sample with { Mode = HighwayMode.Operation, Length = 250 });
        Check(at250.Los == "D" && at250.Density > 17, "정밀 계산에서 250m는 C 미달");
        Near(.2048 + .003185 * 847 + .005989 * 2394 - .00101 * 250, 16.99, .01,
            "편람 예제 5에 인쇄된 중간값으로 250m 결과 재현");
    }
    Console.WriteLine($"제3장 예제 {number} · 밀도 {computed.Density:F4} · LOS {computed.Los} · 권장 길이 {computed.Design?.RecommendedLength}");
    if (args.Length == 1)
        ConnectorFiles.Write(Path.Combine(args[0], $"connector-example-{number}.khcm26"), sample);
}

var twoRamp = ConnectorAnalysis.Calculate(ConnectorExamples.Load(1) with { RampLanes = 2, SecondLength = 70 });
Near(twoRamp.EffectiveLength, 510, 1e-12, "식 3B-2 유효 감속차로 길이");
Near(twoRamp.InfluenceRatio, .450, 1e-12, "표 3B-2 2차로 연결로");
Check(twoRamp.Checks[^1].Capacity == 3600, "표 3-2 2차로 연결로 용량");
var twoRampMerge = ConnectorAnalysis.Calculate(ConnectorExamples.Load(2) with { RampLanes = 2, SecondLength = 60 });
Near(twoRampMerge.InfluenceRatio, .600, 1e-12, "표 3B-1 2차로 연결로");
Near(twoRampMerge.EffectiveLength, 760, 1e-12, "식 3B-1 유효 가속차로 길이");

var atCapacity = ConnectorAnalysis.Calculate(ConnectorExamples.Load(3) with
    { Main = new(2600), Ramp = new(1800), Phf = 1 });
Check(atCapacity is { Los: "F", Density: null } && !atCapacity.Checks[0].Pass, "용량 경계 LOS F");
var noFit = ConnectorAnalysis.Calculate(ConnectorExamples.Load(3) with
    { Mode = HighwayMode.Design, Main = new(5000), Ramp = new(1000), Target = HighwayServiceLevel.C });
Check(noFit is { Design.RecommendedLength: null, Los: "F" }, "길이 탐색 용량 초과");
var directPlanning = ConnectorExamples.Load(3) with { Mode = HighwayMode.Planning, Main = new(2800, 10), Ramp = new(560, 4) };
var aadtPlanning = directPlanning with { Demand = HighwayDesignDemand.Aadt, K = .1m, D = .7m, Main = new(40000, 10), Ramp = new(8000, 4) };
Near(ConnectorAnalysis.Calculate(aadtPlanning).Density, ConnectorAnalysis.Calculate(directPlanning).Density!.Value, 1e-10,
    "식 3-27 AADT 환산과 DDHV 일치");

var connectorDirectory = Directory.CreateTempSubdirectory("khcm26-connector-");
try
{
    var importedPath = Path.Combine(connectorDirectory.FullName, "설계.khcs");
    string[] lines =
    [
        "2026KHCS-CONNECTOR|v2", "SectionName=공식 예제 5", "RouteName=검증 노선", "Mode=2",
        "Type=0", "Arrange=1", "MainLane=1", "RampLane=0", "MainSpeed=100", "RampSpeed=70",
        "Accel=200", "AdjDist=300", "TargetLos=0", "Terrain=0", "Grade=", "GradeLen=", "PHF=0.94",
        "MainVol=4,500", "MainHv=,12,", "RampVol=780", "RampHv=0,5,0", "AdjVol=600", "AdjHv=0,5,0",
    ];
    File.WriteAllLines(importedPath, lines, new UTF8Encoding(true));
    var input = ConnectorFiles.Read(importedPath);
    Check(ConnectorFiles.IsConnector(importedPath) && input.Route == "검증 노선", "연결로 공식 형식과 메타데이터");
    Check(ConnectorAnalysis.Calculate(input).Design?.RecommendedLength == 300, "공식 입력에서 설계 검증");
    var saved = Path.Combine(connectorDirectory.FullName, "설계.khcm26");
    ConnectorFiles.Write(saved, input);
    Check(ConnectorFiles.IsConnector(saved) && ConnectorFiles.Read(saved) == input, "연결로 저장·재열기");
    var exported = Path.Combine(connectorDirectory.FullName, "connector-export.khcs");
    ConnectorFiles.WriteOfficial(exported, input);
    Check(ConnectorFiles.Read(exported) == input, "연결로 KHCS 형식 내보내기·재열기");
    var twoLaneImport = Path.Combine(connectorDirectory.FullName, "connector-two-lane.khcs");
    File.WriteAllLines(twoLaneImport, lines.Select(line => line == "RampLane=0" ? "RampLane=1" : line));
    var twoLaneDraft = ConnectorFiles.Read(twoLaneImport);
    Check(twoLaneDraft is { RampLanes: 2, SecondLengthMissing: true, Length: 200 }, "KHCS 2차로 연결로 보존");
    try
    {
        ConnectorAnalysis.Calculate(twoLaneDraft);
        throw new Exception("KHCS에 없는 L2를 추정하여 분석함");
    }
    catch (InvalidDataException error) when (error.Message.Contains("L2")) { }
    var boundary = ConnectorExamples.Load(2) with { Distance = 500 };
    Check(ConnectorAnalysis.Calculate(boundary).Adjacent is not null &&
        ConnectorAnalysis.Calculate(boundary with { Distance = 501 }).Adjacent is null, "편람 제3장 인접 연결로 500m 경계");
    if (args.Length == 1)
    {
        File.Copy(importedPath, Path.Combine(args[0], "connector-example-5.khcs"), true);
        File.Copy(exported, Path.Combine(args[0], "connector-export.khcs"), true);
    }
}
finally { connectorDirectory.Delete(true); }
Console.WriteLine("제3장 예제 5건 · 2차로 연결로 부록 · AADT 환산 · 공식 가져오기 · 저장/재열기 검증 통과");
ConnectorChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Connector"));

var weaveDesignInput = WeavingExamples.Load(1);
var weaveDesign = WeavingAnalysis.Calculate(weaveDesignInput);
var betaLength = weaveDesign.Trials.Single(trial => trial.Length == 200);
Near(betaLength.Density, 19.602863980941024, 1e-9, "제4장 내보낸 동일 파일의 베타 목표 LOS 최소 길이 밀도");
Near(betaLength.Capacity, 6366.666666666667, 1e-9, "제4장 내보낸 동일 파일의 베타 200m 용량");
Check(weaveDesign.Input.TypeLabel == "A1-c" && weaveDesign.DensityOnlyLength == 200 && weaveDesign.RecommendedLength == 300,
    "제4장 예제 1 밀도 기준 공식 결과와 용량을 함께 적용한 편람 길이");
var trial200 = weaveDesign.Trials.Single(row => row.Length == 200);
Near(trial200.Density, 19.602863980941024, 1e-10, "공식 KHCS 예제 1의 200m 밀도");
Near(trial200.Capacity, 6366.666666666667, 1e-8, "공식 KHCS 예제 1의 200m 용량");
Check(trial200.Capacity < weaveDesign.PeakVolume && weaveDesign.Selected.Capacity >= weaveDesign.PeakVolume &&
    weaveDesign.Selected.Los == "D", "표 4-1 용량과 목표 D");
Check(WeavingAnalysis.Calculate(weaveDesignInput with { Maximum = 200, Minimum = 200 }).RecommendedLength is null,
    "밀도만 충족할 때 권장하지 않음");
Check(WeavingAnalysis.Calculate(weaveDesignInput with { Entry = 3000, Exit = 1000 }).RecommendedLength is null,
    "적용 한계 초과 설계안 제외");
var weave120 = WeavingAnalysis.Calculate(weaveDesignInput with { DesignSpeed = 120 });
var weave100 = WeavingAnalysis.Calculate(weaveDesignInput with { DesignSpeed = 100 });
Near(weave120.Trials[0].Capacity, weave100.Trials[0].Capacity!.Value * 2300 / 2200, 1e-8, "120 km/h 적용 비율");
Check(WeavingAnalysis.Calculate(weaveDesignInput with { LaneWidth = 2.75m }).Trials[0].Capacity <
    weaveDesign.Trials[0].Capacity, "좁은 차로 용량 보정");
foreach (var (mainUp, mainDown, rampUp, rampDown, label) in new[]
    { (2,2,1,1,"A1-a"), (4,4,2,2,"A2-b"), (5,4,1,2,"B1-c"), (4,5,2,1,"B2-c") })
{
    var candidate = weaveDesignInput with { MainUp = mainUp, MainDown = mainDown, RampUp = rampUp, RampDown = rampDown };
    Check(candidate.TypeLabel == label && WeavingAnalysis.Calculate(candidate).Trials[0].Capacity > 0, $"형상 분류·용량표 {label}");
}

var weaveOperating = WeavingAnalysis.Calculate(WeavingExamples.Load(2));
Check(weaveOperating.Input.TypeLabel == "B1-b" && weaveOperating.Selected.Los == "D", "공식 KHCS 예제 2 LOS");
Near(weaveOperating.Selected.Density, 20.56742825008912, 1e-10, "공식 KHCS 예제 2 밀도");
Near(weaveOperating.Selected.Speed, 76.17221986224158, 1e-10, "공식 KHCS 예제 2 평균속도");
var mainObserved = WeavingAnalysis.Calculate(WeavingExamples.Load(2) with { ObservedWeaving = 50, ObservedNonweaving = 50 });
Near(mainObserved.Selected.Density, mainObserved.PerLane / 50, 1e-10, "본선–연결로 관측속도 경로");

var weaveRamp = WeavingExamples.Load(3);
var withSpeed = WeavingAnalysis.Calculate(weaveRamp);
var withoutSpeed = WeavingAnalysis.Calculate(weaveRamp with { ObservedSpeed = null });
Near(withSpeed.PeakVolume, 2321.0526315789475, 1e-10, "공식 KHCS 예제 3 환산교통량");
Near(withSpeed.Selected.Density, 21.100478468899524, 1e-10, "공식 KHCS 예제 3 관측속도 밀도");
Check(withSpeed.Selected.Los == "D" && withoutSpeed.Selected is { Los: "D", Density: null }, "연결로 예제 3의 두 판정 경로");
Check(WeavingAnalysis.Calculate(weaveRamp with { RampTwo = 3000 }).Selected is { Los: "F", Density: null }, "3,000 초과");
Check(WeavingAnalysis.Calculate(weaveRamp with { Phf = 1, Middle = 0, RampOne = 1500, RampTwo = 1500,
    ObservedSpeed = null }).Selected.Los == "E", "3,000 경계");

var weavingFolder = Directory.CreateTempSubdirectory("khcm26-weaving-");
try
{
    var official = Path.Combine(weavingFolder.FullName, "설계.khcs");
    var saved = Path.Combine(weavingFolder.FullName, "설계.khcm26");
    string[] entries =
    [
        "2026KHCS-WEAVING|v1", "SectionName=공식 예제 1", "Facility=0", "Mode=1", "DesignSpeed=0", "TargetLOS=1",
        "NMU=4", "NMD=4", "NRU=1", "NRD=1", "WeavingLength=300", "MinLength=150", "MaxLength=400",
        "DesignStep=100", "LaneWidth=3.5", "Lateral=1.5", "VMT=5500", "VMI=600", "VMO=700", "VRT=0", "PHF=0.92",
    ];
    File.WriteAllLines(official, entries, new UTF8Encoding(true));
    var imported = WeavingFiles.Read(official);
    Check(WeavingFiles.IsWeaving(official) && imported.Mode == WeavingMode.Design &&
        WeavingAnalysis.Calculate(imported).RecommendedLength == 300, "공식 엇갈림 파일 형식");
    WeavingFiles.Write(saved, imported);
    Check(WeavingFiles.IsWeaving(saved) && WeavingFiles.Read(saved) == imported, "엇갈림 프로젝트 저장 및 재열기");
    var exported = Path.Combine(weavingFolder.FullName, "weaving-export.khcs");
    WeavingFiles.WriteOfficial(exported, imported with { PassengerPercent = 100m });
    Check(WeavingFiles.Read(exported) == (imported with { PassengerPercent = 100m }), "엇갈림 KHCS 형식 내보내기·재열기");
    var rampDraft = weaveRamp with { RampOneLanes = 2, PassengerPercent = 90 };
    WeavingFiles.WriteOfficial(saved = Path.Combine(weavingFolder.FullName, "two-ramp.khcs"), rampDraft);
    var rampInput = WeavingFiles.Read(saved);
    Check(rampInput.RampOneLanes == 2 && rampInput.PassengerPercent == 90, "엇갈림 전체 입력 보존");
    try
    {
        WeavingAnalysis.Calculate(rampInput);
        throw new Exception("편람 제4장의 2차로를 초과한 조합에서 밀도 계산");
    }
    catch (InvalidDataException error) when (error.Message.Contains("전체 2차로")) { }
    if (args.Length == 1)
    {
        File.Copy(exported, Path.Combine(args[0], "weaving-export.khcs"), true);
        File.Copy(official, Path.Combine(args[0], "weaving-example-1.khcs"), true);
        for (var number = 1; number <= 3; number++)
            WeavingFiles.Write(Path.Combine(args[0], $"weaving-example-{number}.khcm26"), WeavingExamples.Load(number));
        WeavingFiles.Write(Path.Combine(args[0], "weaving-example-3-no-speed.khcm26"), weaveRamp with
            { Name = "예제 3 · 관측속도 미입력", ObservedSpeed = null });
    }
}
finally { weavingFolder.Delete(true); }
WeavingChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Weaving"));
Console.WriteLine($"제4장 검증 통과 · 예제 1 권장 {weaveDesign.RecommendedLength}m / 밀도 {weaveDesign.Selected.Density:F4} / 용량 {weaveDesign.Selected.Capacity:F2} · 예제 2 밀도 {weaveOperating.Selected.Density:F4} · 예제 3 밀도 {withSpeed.Selected.Density:F4}");

static double DensityUsingPrintedSpeeds(double weaving, double nonweaving, int lanes, double sw, double snw) =>
    (weaving / sw + nonweaving / snw) / lanes;
Near(DensityUsingPrintedSpeeds(1413, 5978, 5, 53.61, 77.85), 20.63, .01, "편람 예제 1 300m 인쇄 풀이");
Near(DensityUsingPrintedSpeeds(2350, 5483, 5, 36.49, 92.02), 24.80, .01, "편람 예제 2 인쇄 풀이");
Near(2322d / (55 * 2), 21.11, .01, "편람 예제 3 인쇄 풀이");

foreach (var distance in new[] { 499, 500, 501 })
{
    var diverge = new CorridorSegment
    {
        Kind = CorridorKind.Diverge, Main = 4800, Exit = 800, NeighborDistance = distance, NeighborDemand = 650,
    };
    var merge = new CorridorSegment
    {
        Kind = CorridorKind.Merge, Main = 4000, Entry = 650, NeighborDistance = distance, NeighborDemand = 800,
    };
    var normal = new CorridorInput { Segments = [diverge, merge] };
    var result = CorridorAnalysis.Calculate(normal);
    for (var i = 0; i < 2; i++)
    {
        var segment = normal.Segments[i];
        var isMerge = segment.Kind == CorridorKind.Merge;
        var connector = new ConnectorInput
        {
            Type = isMerge ? ConnectorType.Merge : ConnectorType.Diverge, Phf = 1,
            Main = new(segment.Main), Ramp = new(isMerge ? segment.Entry : segment.Exit), Distance = distance,
            Adjacent = new(segment.NeighborDemand),
        };
        var independent = ConnectorAnalysis.Calculate(connector);
        var adjacent = ConnectorAnalysis.Calculate(connector with { HasAdjacentRamp = true });
        var row = result.Rows[i];
        if (distance <= 500)
        {
            Check(row.ConnectorComparison is { } comparison && comparison.UseAdjacent == !isMerge &&
                comparison.Adjacent.Name == (isMerge ? "상류 분류 연계" : "하류 합류 연계"), "노면 표시 500m 포함 및 연결로 방향");
            Near(row.ConnectorComparison!.Isolated.Density, independent.Density!.Value, 1e-8, "독립 접속부 원식 계산");
            Near(row.ConnectorComparison.Adjacent.Density, adjacent.Density!.Value, 1e-8, "인접 접속부 원식 계산");
            Near(row.Density, Math.Max(independent.Density.Value, adjacent.Density.Value), 1e-8, "정상류 접속부의 열악 조건 적용");
            var connectorDesignComparison = CorridorAnalysis.Calculate(normal with { Mode = CorridorMode.Design });
            Check(connectorDesignComparison.Rows[i].ConnectorComparison == row.ConnectorComparison && connectorDesignComparison.Rows[i].RequiredLanes.HasValue,
                "설계에서도 독립·인접 조건 비교");
        }
        else
        {
            Check(row.ConnectorComparison is null && result.Warnings.Any(note => note.Contains("500m 초과")),
                "501m 독립 접속부 분류");
            Near(row.Density, independent.Density!.Value, 1e-8, "500m 초과에서 독립 밀도");
        }
    }
}

var mixedGrades = CorridorAnalysis.Calculate(new()
{
    Segments = [new CorridorSegment
    {
        Kind = CorridorKind.Diverge, Main = 4800, Exit = 800, NeighborDistance = 150, NeighborDemand = 1700,
        IndependentDensity = 10, IndependentLos = "B",
    }],
});
Check(mixedGrades.Rows[0].ConnectorComparison is { Isolated.Los: "C", Adjacent.Los: "D", UseAdjacent: true } &&
    mixedGrades.Los == "D", "더 열악한 인접 조건이 기존 참고값과 독립 조건보다 우선");
var corridorDesign = CorridorAnalysis.Calculate(CorridorExamples.Load(1));
Near(corridorDesign.Rows[1].Density, 13.0, .08, "편람 3.3절 독립 합류 A");
Near(corridorDesign.Rows[3].Density, 11.16, .03, "편람 3.3절 엇갈림 B–C");
Near(corridorDesign.Rows[5].Density, 12.1, .08, "편람 3.3절 독립 분류 D");
Check(corridorDesign.Rows[1].Los == "C" && corridorDesign.Rows[3].Los == "B" && corridorDesign.Rows[5].Los == "C",
    "편람 3.3절 접속부·엇갈림 서비스수준");
Check(corridorDesign.Rows.All(row => row.RequiredLanes == 3), "표 5-2 목표 LOS C 최소 본선 차로");
var sideRoadDesign = CorridorExamples.Load(3);
var sideRoadResult = CorridorAnalysis.Calculate(sideRoadDesign);
var sideRoadRows = sideRoadResult.Rows.Skip(3).Take(3).ToArray();
Check(sideRoadRows.Select(row => row.Los).SequenceEqual(["B", "B", "C"]),
    "편람 3.3절 그림 5-4(b) 측도 진입부·엇갈림부·진출부 서비스수준");
Near(sideRoadRows[0].Density, 11.4, .06, "측도 진입 분류부 밀도");
Check(sideRoadRows[1] is { Demand: 1100, Density: null, Capacity: 3000 },
    "측도–연결로의 관측속도 없는 교통량 기준 분석");
Near(sideRoadRows[2].Density, 12.7, .06, "측도 진출 합류부 밀도");
Check(sideRoadRows[2].Demand == 3500 && sideRoadResult.Los == corridorDesign.Los &&
    !sideRoadResult.Warnings.Any(note => note.Contains("진입 수요가 다릅니다")), "측도 설계안의 본선 교통량 보존 및 두 대안 비교");
var inconsistentSideRoad = sideRoadDesign.Segments.ToArray();
inconsistentSideRoad[5] = inconsistentSideRoad[5] with { Main = 2910 };
Check(CorridorAnalysis.Calculate(sideRoadDesign with { Segments = inconsistentSideRoad }).Warnings.Any(
    note => note.StartsWith("소구간 4 → 6") && note.Contains("진입 수요가 다릅니다")),
    "측도 엇갈림 행을 건너뛰어 본선 유출입 불일치 확인");
var noSideDemand = CorridorAnalysis.Calculate(new() { Segments = [sideRoadRows[1].Segment with { Entry = 0, Exit = 0 }] });
Check(noSideDemand.Rows[0] is { Demand: 0, Capacity: 3000, Los: "A" }, "측도 교통량 0에서 연결로 용량 보존");
var emptyWeave = new CorridorSegment { Kind = CorridorKind.Weaving, LengthM = 250 };
var emptyConnector = new CorridorSegment { Kind = CorridorKind.Diverge, ConnectorSide = ConnectorSide.Left };
foreach (var (segment, message) in new (CorridorSegment, string)[]
{
    (emptyWeave with { MainDown = 2 }, "A1·A2·B1·B2"),
    (emptyConnector with { Lanes = 5 }, "좌측 접속"),
    (emptyConnector with { Speed = 80 }, "본선은 90~120km/h"),
})
{
    try
    {
        CorridorAnalysis.Calculate(new() { Segments = [segment] });
        throw new Exception("무수요 소구간의 편람 적용 기준을 누락했습니다.");
    }
    catch (InvalidDataException error) when (error.Message.StartsWith("소구간 1") && error.Message.Contains(message)) { }
}
var noTrafficWithReference = CorridorAnalysis.Calculate(new()
{
    Segments = [emptyConnector with { IndependentDensity = 19, IndependentLos = "D" }, emptyWeave],
});
Check(noTrafficWithReference.Rows.All(row => row is { Demand: 0, Density: 0, Los: "A" }) && noTrafficWithReference.Los == "A",
    "정상 형상의 교통량 0 소구간은 과거 참고값과 관계없이 밀도 0과 LOS A");
foreach (var (kind, length, warns) in new (CorridorKind, decimal, bool)[]
{
    (CorridorKind.Weaving, 199.99m, true), (CorridorKind.Weaving, 200, false),
    (CorridorKind.Weaving, 750, false), (CorridorKind.Weaving, 750.01m, true),
    (CorridorKind.RampRamp, 149.99m, true), (CorridorKind.RampRamp, 150, false),
})
{
    var result = CorridorAnalysis.Calculate(new() { Segments = [emptyWeave with { Kind = kind, LengthM = length }] });
    Check(result.Warnings.Any(message => message.Contains("제5장") && message.Contains("영향권")) == warns,
        $"제5장 {kind} 영향권 {length}m 경계 확인");
}
var congestion = CorridorExamples.Load(2);
var corridorCongestion = CorridorAnalysis.Calculate(congestion);
Near(corridorCongestion.BottleneckDischarge, 6138, 1e-9, "편람 5.5절 7% 용량 감소");
Near(corridorCongestion.Rows[5].WaveSpeed, -23.9, .05, "초기 후진 충격파");
Near(corridorCongestion.Rows[4].AdjustedFlow, 5115, 1e-9, "1대1 합류 본선 통과량 조정");
Near(corridorCongestion.Rows[4].WaveSpeed, -4.63, .025, "추가 감소 후 충격파");
Near(corridorCongestion.Rows[2].WaveSpeed, -10.54, .02, "상류 수요 변화에 따른 충격파");
Check(corridorCongestion.Rows.Select(row => row.IndependentLos).SequenceEqual(["E","E","E","C","E","F","F"]), "표 5-5 개별 분석 LOS");
Check(corridorCongestion.Rows.Select(row => row.Los).SequenceEqual(["E","E","E","F","F","F","E"]), "표 5-4 연계 분석 LOS");
var referenceDensities = new[] { 19.9, 21.8, 26.7, 35.8, 44.9, 34.2, 24.5 };
for (var i = 0; i < referenceDensities.Length; i++)
    Near(corridorCongestion.Rows[i].Density, referenceDensities[i], .16, $"표 5-3 소구간 {i + 1} 보정 밀도");
Check(corridorCongestion.CriticalSegments.SequenceEqual([4, 5, 6]), "최저 서비스수준 구간");
Near(corridorCongestion.Rows[2].QueueLengthM, 1005, 10, "15분에서 상류 소구간 3의 충격파 침투 길이");
try
{
    CorridorAnalysis.Calculate(congestion with { PeakQuarterRates = [6500, 6701, 6650, 5700] });
    throw new Exception("복수 과포화 시간대 허용");
}
catch (InvalidDataException) { }
var thresholdCheck = CorridorAnalysis.Calculate(congestion with { PeakQuarterRates = [6500, 6701, 6300, 5700] });
Check(thresholdCheck.Rows[2].Density == corridorCongestion.Rows[2].Density, "첨두 15분 용량 초과 1회");
var peakBoundary = new CorridorInput
{
    Mode = CorridorMode.Congestion,
    Segments = [new CorridorSegment { Main = 6600.01m, MainCapacity = 6600 }],
    PeakQuarterRates = [6500, 6600.01m, 6600, 6500],
};
Near(CorridorAnalysis.Calculate(peakBoundary).BottleneckDischarge, 6138, 1e-9, "병목 용량과 같은 기간은 초과에서 제외");
foreach (var (rates, message) in new (decimal[], string)[]
{
    ([6500, 6600, 6599.99m, 6500], "모두 병목 용량 이하"),
    ([6500, 6600.01m, 6600.01m, 6500], "둘 이상이 용량"),
    ([6500, 6701, 6600, 6500], "최대값과 선택 병목의 수요"),
})
{
    try
    {
        CorridorAnalysis.Calculate(peakBoundary with { PeakQuarterRates = rates });
        throw new Exception("간소화 혼잡류 적용 범위 밖의 첨두 입력을 계산했습니다.");
    }
    catch (InvalidDataException ex) when (ex.Message.Contains(message, StringComparison.Ordinal)) { }
}

const decimal quarterEpsilon = .00000000000001m;
foreach (var (capacity, inputCapacity, kind, spillback) in new[]
{
    (6600m, (decimal?)null, CorridorKind.Basic, false),
    (4100.00000000000001m, (decimal?)4100.00000000000001m, CorridorKind.Basic, false),
    (4500.00000000000001m, (decimal?)4500.00000000000001m, CorridorKind.Merge, false),
    (3600.00000000000001m, (decimal?)4000m, CorridorKind.Basic, true),
})
{
    var below = capacity - quarterEpsilon;
    var above = capacity + quarterEpsilon;
    foreach (var (demand, rates, rejection) in new (decimal, decimal[], string?)[]
    {
        (above, [below, capacity, above, capacity], null),
        (above, [below, above, above, capacity], "둘 이상이 용량"),
        (above, [below, capacity, below, capacity], "모두 병목 용량 이하"),
        (capacity, [below, capacity, above, below], "병목을 대상으로"),
        (below, [below, capacity, above, below], "병목을 대상으로"),
    })
    {
        var entry = kind == CorridorKind.Merge ? 600 : 0;
        var selected = new CorridorSegment { Main = demand - entry, Entry = entry, Kind = kind, MainCapacity = inputCapacity };
        var input = new CorridorInput
        {
            Mode = CorridorMode.Congestion, PeakQuarterRates = rates,
            Segments = spillback
                ? [selected, new() { Kind = CorridorKind.Diverge, Main = demand, Exit = 800,
                    EffectiveExitRampCapacity = 820, SpillbackNodeCapacity = capacity }]
                : [selected],
        };
        if (rejection is null)
        {
            var result = CorridorAnalysis.Calculate(input);
            var discharge = spillback ? capacity : capacity * .93m;
            Near(result.BottleneckDischarge, (double)discharge, 1e-10, "첨두 경계의 병목 유출량");
            Check(result.Rows[0].QueueLengthM > 0, "병목 수요가 정밀하게 초과하는 경우 분석");
        }
        else
        {
            try
            {
                CorridorAnalysis.Calculate(input);
                throw new Exception("첨두 시간대 용량 경계의 적용 범위를 벗어난 입력을 허용했습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains(rejection, StringComparison.Ordinal)) { }
        }
    }
}
foreach (var difference in new[] { 1 - quarterEpsilon, 1m, 1 + quarterEpsilon })
{
    var quarters = peakBoundary with { PeakQuarterRates = [6500, 6600.01m + difference, 6600, 6500] };
    if (difference < 1)
        Check(CorridorAnalysis.Calculate(quarters).BottleneckDischarge == 6138, "최대 15분 수요 차이 1 미만");
    else
    {
        try
        {
            CorridorAnalysis.Calculate(quarters);
            throw new Exception("최대 15분 수요 차이 1 이상을 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("최대값과 선택 병목의 수요", StringComparison.Ordinal)) { }
    }
}
Console.WriteLine("제5장 첨두 15분 수요 23건 · 산정·직접 입력·역류 용량 경계와 초과 기간 집계");

var editedMainline = new CorridorSegment { Main = 6600, MainCapacity = 6600, IndependentDensity = 21, IndependentLos = "E" };
var revisedMainlineResult = CorridorAnalysis.Calculate(new()
{
    Segments = [editedMainline, editedMainline with { Main = 6600.01m }],
});
Check(revisedMainlineResult.Rows[0] is { Los: "E", Density: 21 } && revisedMainlineResult.Rows[1] is { Los: "F", Density: null } &&
    revisedMainlineResult is { Los: "F" } && revisedMainlineResult.CriticalSegments.SequenceEqual([2]),
    "용량 초과가 개별 참고 LOS보다 우선하며 노선 최저 등급과 지배 구간에 반영");

var spillbackUpstream = new CorridorSegment { Main = 4200, MainCapacity = 6600, IndependentDensity = 10, IndependentLos = "C" };
var spillbackDiverge = new CorridorSegment
{
    Kind = CorridorKind.Diverge, Main = 4200, Exit = 1000,
    EffectiveExitRampCapacity = 1000, SpillbackNodeCapacity = 4000,
};
foreach (var (demand, capacity, message) in new (int Demand, int Capacity, string Message)[]
{
    (949, 6600, "여유 구간"), (950, 4000, "간헐적 본선 침해"), (1000, 4000, "간헐적 본선 침해"),
    (1001, 4000, "역류 가능성"),
})
{
    var model = new CorridorInput { Segments = [spillbackUpstream, spillbackDiverge with { Exit = demand }] };
    var result = CorridorAnalysis.Calculate(model);
    Near(result.Rows[0].Capacity, capacity, 1e-9, "그림 5-10 분류 수요/용량 경계의 상류 용량");
    Check(result.Rows[0].IndependentDensity == 10 && result.Rows[0].IndependentLos == "C",
        "역류 보정 전 개별 분석을 비교 기준으로 유지");
    Check(result.Warnings.Any(note => note.Contains(message)) &&
        result.Rows[0].Los == (capacity == 4000 ? "F" : "C"), "역류 검토 구간과 상류 등급");
    Near(result.Rows[1].Capacity, 6600, 1e-9, "분류 노드 용량이 분류 구간 하류 용량을 변경하지 않음");
}
var noNodeCapacity = CorridorAnalysis.Calculate(new CorridorInput
{
    Segments = [spillbackUpstream, spillbackDiverge with { SpillbackNodeCapacity = null }],
});
Check(noNodeCapacity.Rows[0].Capacity == 6600 && noNodeCapacity.Warnings.Any(note => note.Contains("역류 시 본선 용량")),
    "조사 용량이 없으면 역류 검토 결과만 표시");
var firstDiverge = CorridorAnalysis.Calculate(new CorridorInput { Segments = [spillbackDiverge] });
Check(firstDiverge.Rows[0].Capacity == 6600 && firstDiverge.Warnings.Any(note => note.Contains("상류 본선 노드")),
    "분석 범위 밖의 역류 노드 용량 제외");
var transferAfterExit = CorridorAnalysis.Calculate(new CorridorInput
{
    Segments =
    [
        spillbackUpstream with { Kind = CorridorKind.Diverge, Main = 5000, Exit = 800 },
        spillbackDiverge,
    ],
});
Near(transferAfterExit.Rows[0].Capacity, 4800, 1e-9, "상류 노드 전달량의 분류 수요 차감 환산");
var separatedSpillback = CorridorAnalysis.Calculate(new()
{
    Segments = [spillbackUpstream, sideRoadRows[1].Segment, spillbackDiverge],
});
Check(separatedSpillback.Rows[0].Capacity == 4000 && separatedSpillback.Rows[1].Capacity == 3000 &&
    separatedSpillback.Warnings.Any(note => note.StartsWith("소구간 1 → 3")),
    "측도와 별개로 본선 상류 노드에 역류 보정 적용");
var spillbackCongestion = new CorridorInput
{
    Mode = CorridorMode.Congestion, PeakQuarterRates = [3900, 4200, 3950, 3800],
    Segments = [spillbackUpstream, spillbackDiverge],
};
var spillbackResult = CorridorAnalysis.Calculate(spillbackCongestion);
Near(spillbackResult.BottleneckDischarge, 4000, 1e-9, "역류 상류 노드 용량에 감소율 중복 적용 방지");
Near(spillbackResult.Rows[1].AdjustedFlow, 4000, 1e-9, "분류부 하류 연계분석으로 실질 유출량 전달");
Check(spillbackResult.Rows[0].QueueLengthM > 0 && spillbackResult.Rows[0].Los == "F", "역류 노드 병목과 상류 대기행렬");

var downstreamRoute = new CorridorInput
{
    Mode = CorridorMode.Congestion, PeakQuarterRates = [3900, 4200, 3950, 3800],
    Segments =
    [
        new() { Main = 4200, MainCapacity = 4000 },
        new() { Main = 4200, Kind = CorridorKind.Diverge, Exit = 600 },
        new() { Main = 3600, Kind = CorridorKind.Weaving, LengthM = 250, Entry = 400, Exit = 500, RampThrough = 150 },
        new() { Main = 3500 },
    ],
};
var linkedDownstream = CorridorAnalysis.Calculate(downstreamRoute);
Near(linkedDownstream.BottleneckDischarge, 3720, 1e-9, "하류 연계 병목 유출");
var downstreamFlows = new[] { 3720d, 3720, 3520, 3020 };
for (var i = 0; i < downstreamFlows.Length; i++)
    Near(linkedDownstream.Rows[i].AdjustedFlow, downstreamFlows[i], 1e-9, $"하류 분류·엇갈림 소구간 {i + 1} 조정 교통량");
var linkedWeave = WeavingAnalysis.Calculate(new WeavingInput
{
    MainUp = 3, MainDown = 3, RampUp = 1, RampDown = 1, Length = 250, Phf = 1,
    MainThrough = 2770, Entry = 250, Exit = 350, RampThrough = 150,
});
Near(linkedDownstream.Rows[2].Density, linkedWeave.Selected.Density!.Value, 1e-9, "하류 엇갈림 이동류별 조정 교통량과 밀도");
Check(linkedDownstream.Rows[2].AdjustedWeavingMovements == new CorridorWeavingMovements(2770, 250, 350, 150),
    "하류 엇갈림과 다음 구간에 전달되는 본선 진출량");
foreach (var rampThrough in new[] { 0m, 150m, 275m })
foreach (var rampEntry in new[] { 0m, 150m })
foreach (var offset in new[] { -.01m, 0m, .01m })
{
    const decimal arriving = 3120;
    var rampExit = arriving + offset;
    var weave = downstreamRoute.Segments[2] with
    {
        Entry = rampEntry + rampThrough, Exit = rampExit + rampThrough, RampThrough = rampThrough,
        ObservedWeaving = 45, ObservedNonweaving = 80,
    };
    var route = downstreamRoute with
    {
        Segments = [downstreamRoute.Segments[0], downstreamRoute.Segments[1], weave,
            downstreamRoute.Segments[3] with { Main = weave.Main + rampEntry - rampExit }],
    };
    if (offset > 0)
    {
        try
        {
            CorridorAnalysis.Calculate(route);
            throw new Exception("하류 본선 진입량보다 큰 유출 수요를 허용했습니다.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("하류 소구간 3") &&
            error.Message.Contains("본선 유출 이동류")) { }
        continue;
    }
    var linked = CorridorAnalysis.Calculate(route);
    var movements = new CorridorWeavingMovements(arriving - rampExit, rampEntry, rampExit, rampThrough);
    Check(linked.Rows[2].AdjustedWeavingMovements == movements, "하류 엇갈림 이동류 보존");
    Near(linked.Rows[2].AdjustedFlow, (double)(arriving + rampEntry + rampThrough), 1e-9, "하류 엇갈림 전체 조정 수요");
    Near(linked.Rows[3].AdjustedFlow, (double)movements.MainLeaving, 1e-9, "연결로 통과량을 제외한 하류 본선 진입");
    var direct = WeavingAnalysis.Calculate(new()
    {
        MainUp = 3, MainDown = 3, RampUp = 1, RampDown = 1, Phf = 1, Length = 250,
        MainThrough = movements.MainThrough, Entry = movements.RampEntry, Exit = movements.RampExit, RampThrough = movements.RampThrough,
        ObservedWeaving = 45, ObservedNonweaving = 80,
    });
    Near(linked.Rows[2].Density, direct.Selected.Density!.Value, 1e-9, "하류 엇갈림 제4장 이동류 직접 대조");
    Check(linked.Rows[2].Los == direct.Selected.Los, "하류 엇갈림 제4장 LOS 직접 대조");
}
foreach (var (referenceDensity, expectedLos) in new[] { (15m, "C"), (22m, "D"), (22.01m, "E"), (27m, "E") })
{
    var segments = downstreamRoute.Segments.ToArray();
    segments[1] = segments[1] with { DischargeDensity = referenceDensity };
    segments[2] = segments[2] with { DischargeDensity = referenceDensity };
    var linked = CorridorAnalysis.Calculate(downstreamRoute with { Segments = segments });
    Check(linked.Rows[1].Los == expectedLos && linked.Rows[2].Los == expectedLos &&
        linked.Rows[1].Density == (double)referenceDensity && linked.Rows[2].Density == (double)referenceDensity,
        "하류 참고밀도를 소구간별 서비스수준 표로 판정");
}
try
{
    var segments = downstreamRoute.Segments.ToArray();
    segments[2] = segments[2] with { DischargeDensity = 27.01m };
    CorridorAnalysis.Calculate(downstreamRoute with { Segments = segments });
    throw new Exception("하류 엇갈림 기준 밀도 초과를 허용했습니다.");
}
catch (InvalidDataException error) when (error.Message.Contains("소구간 3") &&
    error.Message.Contains("병목 유출량을 적용해도 F")) { }
Console.WriteLine("제5장 하류 엇갈림 이동류 경계 18건 및 시설별 하류 참고밀도 5건 대조");
var overloadedExit = downstreamRoute with
{
    Segments = [downstreamRoute.Segments[0], downstreamRoute.Segments[1] with { Exit = 1800, DischargeDensity = 10 }],
};
try
{
    CorridorAnalysis.Calculate(overloadedExit);
    throw new Exception("하류 분류 연결로의 용량 도달 판정을 참고 밀도가 덮어썼습니다.");
}
catch (InvalidDataException error) when (error.Message.Contains("병목 유출량을 적용해도 F")) { }

// Equal entry and exit on the weave leave the downstream mainline rate equal to its upstream entry rate.
var upstreamWeave = new CorridorSegment
{
    Kind = CorridorKind.Weaving, LengthM = 250, Entry = 500, Exit = 500, RampThrough = 150,
    WaveDensity = 20, IndependentDensity = 20, IndependentLos = "D",
};
CorridorResult AnalyzeUpstreamWeave(decimal outflow) => CorridorAnalysis.Calculate(new()
{
    Mode = CorridorMode.Congestion, Bottleneck = 2, PeakQuarterRates = [3500, 4200, 3600, 3400],
    Segments =
    [
        upstreamWeave with { Main = outflow },
        new() { Kind = CorridorKind.Merge, Main = outflow, Entry = 4200 - outflow, MainCapacity = 4000 },
    ],
});
// The queue fills the merge, so the 1:1 merge rule leaves 3720 - 3720 / (2 * 3) = 3100 for the upstream lanes.
foreach (var outflow in new[] { 3099.99m, 3100m })
{
    var upstream = AnalyzeUpstreamWeave(outflow).Rows[0];
    Check(upstream is { QueueLengthM: 0, WaveSpeed: null, Los: "D" }, "엇갈림 본선 유출이 병목 통과량 이하이면 충격파가 진입하지 않음");
}
var queuedWeave = AnalyzeUpstreamWeave(3180).Rows[0];
var congestedDensityAtWeave = 120 - 3100d / 6600 * (120 - 28);
var upstreamWeaveSpeed = (3180 - 3100d) / 3 / (congestedDensityAtWeave - 20);
var remainingWeaveMinutes = 15 - 500 * .06 / (4000d / 3 / (120 - 28));
Near(queuedWeave.WaveSpeed, -upstreamWeaveSpeed, 1e-9, "엇갈림 종점 본선 유출량을 사용한 충격파 속도");
Near(queuedWeave.QueueLengthM, remainingWeaveMinutes * upstreamWeaveSpeed / .06, 1e-9, "첨두 15분 종료의 엇갈림 대기행렬 길이");
var nextUpstreamResult = CorridorAnalysis.Calculate(new()
{
    Mode = CorridorMode.Congestion, Bottleneck = 3, PeakQuarterRates = [3500, 4200, 3600, 3400],
    Segments =
    [
        new() { Main = 3320, WaveDensity = 20 },
        upstreamWeave with { Main = 3320 },
        new() { Kind = CorridorKind.Merge, Main = 3320, Entry = 880, MainCapacity = 4000 },
    ],
});
var nextUpstreamSpeed = (3320 - 3100d) / 3 / (congestedDensityAtWeave - 20);
var nextUpstreamArrival = 15 - remainingWeaveMinutes + 250 * .06 / nextUpstreamSpeed;
Near(nextUpstreamResult.Rows[1].QueueLengthM, 250, 1e-9, "충격파가 엇갈림 구간 전체에 도달");
Near(nextUpstreamResult.Rows[0].ArrivalMinute, nextUpstreamArrival, 1e-9, "엇갈림 통과 후 상류 기본구간 진입시간");
Near(nextUpstreamResult.Rows[0].QueueLengthM, (15 - nextUpstreamArrival) * nextUpstreamSpeed / .06, 1e-9,
    "엇갈림 통과 후 상류 기본구간 대기행렬 길이");

foreach (var (capacity, exactLength) in new[] { (4920m, 8200m), (4980m, 8300m) })
foreach (var difference in new[] { -.0001m, 0m, .0001m })
{
    const double jamDensity = 103;
    var length = exactLength + difference;
    var origin = new CorridorSegment { Main = 5100, MainCapacity = capacity, LengthM = length, Lanes = 2, MainDown = 2 };
    var upstream = new CorridorSegment
    {
        Main = 4200, MainCapacity = 4400, IndependentDensity = 25, IndependentLos = "E", WaveDensity = 25,
        Lanes = 2, MainDown = 2,
    };
    var single = new CorridorInput
    {
        Mode = CorridorMode.Congestion, CapacityDrop = 20, JamDensity = (decimal)jamDensity,
        PeakQuarterRates = [3900, 5100, 4000, 3950], Segments = [origin],
    };
    var linked = CorridorAnalysis.Calculate(single with { Bottleneck = 2, Segments = [upstream, origin] });
    var isolated = CorridorAnalysis.Calculate(single);
    var traversal = 15 * (double)(length / exactLength);
    var filled = Math.Min(traversal, 15);
    var waveSpeed = (double)capacity / (2 * (jamDensity - 28));
    var share = (15 * filled - filled * filled / 2) / (15 * traversal);
    var queueDensity = jamDensity - .8 * (jamDensity - 28);
    Near(linked.Rows[1].WaveSpeed, -waveSpeed, 1e-12, "충격파 속도");
    Near(linked.Rows[1].QueueLengthM, (double)Math.Min(length, exactLength), 1e-9, "15분 종료 대기행렬");
    Near(linked.Rows[1].Share, share, 1e-12, "충격파 시공간 점유율");
    Near(linked.Rows[1].Density, 28 * (1 - share) + queueDensity * share, 1e-10, "충격파 시공간 가중 밀도");
    Check(isolated.Warnings.Any(note => note.StartsWith("충격파가 노선 상류 경계까지 도달")) == (difference <= 0),
        "노선 상류 경계 도달 안내");
    if (difference >= 0)
        Check(linked.Rows[0] is { WaveSpeed: null, ArrivalMinute: null, QueueLengthM: 0, Density: 25, Los: "E" },
            "15분에 도달하거나 늦으면 다음 소구간에는 충격파가 진입하지 않음");
    else
    {
        var discharge = (double)capacity * .8;
        var upstreamQueueDensity = jamDensity - discharge / 4400 * (jamDensity - 28);
        var upstreamWave = (4200 - discharge) / 2 / (upstreamQueueDensity - 25);
        Near(linked.Rows[0].ArrivalMinute, traversal, 1e-12, "15분 직전 상류 진입 시점");
        Near(linked.Rows[0].QueueLengthM, (15 - traversal) * upstreamWave / .06, 1e-10, "15분 직전 상류 침투 길이");
        Check(linked.Rows[0].QueueLengthM > 0, "실제로 발생한 작은 대기행렬은 유지");
    }
}
foreach (var difference in new[] { -.001m, 0m, .001m })
{
    var upstream = new CorridorSegment
    {
        Main = 3200, MainCapacity = 4000, Lanes = 2, MainDown = 2,
        IndependentDensity = 18, IndependentLos = "D", WaveDensity = 18,
    };
    var middle = upstream with { LengthM = 2000 + difference };
    var origin = upstream with { MainCapacity = 3000, LengthM = 1000, IndependentDensity = null, IndependentLos = null };
    var linked = CorridorAnalysis.Calculate(new()
    {
        Mode = CorridorMode.Congestion, CapacityDrop = 20, JamDensity = 103, Bottleneck = 3,
        PeakQuarterRates = [2750, 3200, 2700, 2650], Segments = [upstream, middle, origin],
    });
    Near(linked.Rows[1].ArrivalMinute, 3, 1e-12, "중간 소구간 경계 진입");
    Near(linked.Rows[1].QueueLengthM, (double)Math.Min(middle.LengthM, 2000), 1e-9, "두 구간 누적 종료 대기행렬");
    Near(linked.Rows[0].QueueLengthM, (double)Math.Max(0, -difference), 1e-9, "두 구간 도달 시간 누적");
    Check(linked.Rows[0].ArrivalMinute.HasValue == (difference < 0), "세 번째 소구간 진입 여부");
    if (difference == 0)
        Near(linked.Rows[1].Density, 34, 1e-10, "시공간 점유율 40%의 밀도");
}
Console.WriteLine("제5장 충격파 15분 경계 15건 · 상류 도달 표시, 진입 시간, 대기행렬 및 가중 밀도");

foreach (var lanes in new[] { 2, 3 })
foreach (var ramp in new[] { 0m, 599.99m, 600m, 600.01m })
foreach (var length in new[] { 4999m, 5000m, 5001m })
{
    const double jam = 103;
    var capacity = 1500 * lanes;
    var demand = capacity + 200;
    var upstreamDemand = demand - ramp;
    var isolated = new CorridorSegment
    {
        Main = upstreamDemand, MainCapacity = 6000, Lanes = lanes, MainDown = lanes,
        WaveDensity = 25, IndependentDensity = 25, IndependentLos = "E",
    };
    var result = CorridorAnalysis.Calculate(new()
    {
        Mode = CorridorMode.Congestion, Bottleneck = 2, CapacityDrop = 20, JamDensity = (decimal)jam,
        PeakQuarterRates = [capacity - 100, demand, capacity - 50, capacity - 150],
        Segments = [isolated, new() { Kind = CorridorKind.Merge, Main = upstreamDemand, Entry = ramp,
            MainCapacity = capacity, Lanes = lanes, MainDown = lanes, LengthM = length }],
    });
    var downstream = capacity * .8;
    var time = (double)length * 3 / 1000;
    Near(result.BottleneckDischarge, downstream, 1e-9, "합류 병목 하류 통과량");
    Near(result.Rows[1].QueueLengthM, (double)Math.Min(length, 5000), 1e-9, "합류부 내 대기행렬");
    if (length >= 5000)
    {
        Check(result.Rows[0] is { ArrivalMinute: null, WaveSpeed: null, QueueLengthM: 0, Density: 25 },
            "합류부 전체가 15분 전에 혼잡해지지 않으면 상류 진입 없음");
        continue;
    }
    var upstream = downstream - (double)Math.Min(ramp, 600);
    var queuedDensity = jam - upstream / 6000 * (jam - 28);
    var wave = ((double)upstreamDemand - upstream) / lanes / (queuedDensity - 25);
    var queue = (15 - time) * wave / .06;
    var share = queue / (double)isolated.LengthM * (15 - time) / 30;
    Near(result.Rows[0].AdjustedFlow, upstream, 1e-9, "일대일 합류 수용량과 상류 통과량");
    Near(result.Rows[0].ArrivalMinute, time, 1e-12, "합류부 시점 도달 시간");
    Near(result.Rows[0].WaveSpeed, -wave, 1e-10, "일대일 합류 이후 충격파 속도");
    Near(result.Rows[0].QueueLengthM, queue, 1e-9, "일대일 합류 이후 대기행렬");
    Near(result.Rows[0].Density, 25 * (1 - share) + queuedDensity * share, 1e-10, "일대일 합류 이후 가중 밀도");
}
var consecutiveMerges = CorridorAnalysis.Calculate(new()
{
    Mode = CorridorMode.Congestion, Bottleneck = 3, CapacityDrop = 20, JamDensity = 103,
    PeakQuarterRates = [3900, 4800, 4050, 4000],
    Segments =
    [
        new() { Main = 3900, MainCapacity = 6000, WaveDensity = 25 },
        new() { Kind = CorridorKind.Merge, Main = 3900, Entry = 300, MainCapacity = 6000,
            LengthM = 200, WaveDensity = 25 },
        new() { Kind = CorridorKind.Merge, Main = 4200, Entry = 600, MainCapacity = 4500, LengthM = 500 },
    ],
});
Near(consecutiveMerges.BottleneckDischarge, 3600, 1e-9, "연속 합류의 병목 유출");
Near(consecutiveMerges.Rows[1].AdjustedFlow, 3000, 1e-9, "첫 합류에서 600 수용");
Near(consecutiveMerges.Rows[0].AdjustedFlow, 2700, 1e-9, "둘째 합류에서 실제 수요 300 수용");
Near(consecutiveMerges.Rows[0].ArrivalMinute, 1.5 + 200 * .06 / (400d / 40.5), 1e-12, "연속 합류의 충격파 도달");
Console.WriteLine("제5장 일대일 합류 25건 · 수용량 경계, 소구간 전체 혼잡 시점 및 연속 합류 대조");

foreach (var mergeOrigin in new[] { false, true })
foreach (var kind in new[] { CorridorKind.Basic, CorridorKind.Merge, CorridorKind.Diverge, CorridorKind.Weaving })
foreach (var difference in new[] { -.01m, -.00000000000001m, 0m, .00000000000001m, .01m })
{
    const decimal transferred = 3000;
    var outflow = transferred + difference;
    var rampEntry = kind switch { CorridorKind.Merge => 250, CorridorKind.Weaving => 400, _ => 0 };
    var rampExit = kind switch { CorridorKind.Diverge => 200, CorridorKind.Weaving => 500, _ => 0 };
    var upstream = new CorridorSegment
    {
        Kind = kind, Main = outflow - rampEntry + rampExit, Entry = rampEntry, Exit = rampExit,
        RampThrough = kind == CorridorKind.Weaving ? 150 : 0, MainCapacity = 6600,
        WaveDensity = 20, IndependentDensity = 20, IndependentLos = kind == CorridorKind.Basic ? "E" : "D",
    };
    var origin = new CorridorSegment
    {
        Kind = mergeOrigin ? CorridorKind.Merge : CorridorKind.Basic,
        Main = mergeOrigin ? 3100 : 4200, Entry = mergeOrigin ? 1600 : 0,
        MainCapacity = mergeOrigin ? 4500 : 3750, LengthM = 250,
    };
    var linked = CorridorAnalysis.Calculate(new()
    {
        Mode = CorridorMode.Congestion, Bottleneck = 2, CapacityDrop = 20, JamDensity = 103,
        Segments = [upstream, origin],
    });
    var row = linked.Rows[0];
    if (difference <= 0)
    {
        Check(row is { WaveSpeed: null, ArrivalMinute: null, QueueLengthM: 0, Density: 20 },
            "종점 수요가 상류 전달량 이하이면 충격파 정지");
        continue;
    }
    var expectedDensity = 103 - 3000d / 6600 * 75;
    var wave = (double)difference / 3 / (expectedDensity - 20);
    var arrival = origin.MainCapacity == 4500 ? .75 : .9;
    var queue = (15 - arrival) * wave / .06;
    Check(row.QueueLengthM > 0 && row.WaveSpeed < 0, "입력된 실제 초과량만큼 상류 전파");
    Near(row.AdjustedFlow, (double)transferred, 1e-12, "본선 상류 전달량");
    Near(row.ArrivalMinute, arrival, 1e-12, "본선 상류 도달 시각");
    Near(row.QueueLengthM, queue, Math.Max(queue * 1e-10, 1e-20), "상류 전파 길이");
}
foreach (var difference in new[] { -.00000000000001m, 0m, .00000000000001m })
{
    var linked = CorridorAnalysis.Calculate(new()
    {
        Mode = CorridorMode.Congestion, Bottleneck = 2,
        Segments =
        [
            new() { Main = 3600 + difference, WaveDensity = 20 },
            new() { Main = 4100, MainCapacity = 4200, LengthM = 250 },
            new() { Kind = CorridorKind.Diverge, Main = 4100, Exit = 800,
                EffectiveExitRampCapacity = 820, SpillbackNodeCapacity = 3600 },
        ],
    });
    Check(linked.BottleneckDischarge == 3600 && (linked.Rows[0].QueueLengthM > 0) == (difference > 0),
        "역류 시 정밀한 상류 노드 상한에 따른 전파 경계");
}
Console.WriteLine("제5장 병목 통과량과 상류 종점 수요 43건 · 동률·미세 초과와 충격파 전파");

var corridorImportFolder = Directory.CreateTempSubdirectory("khcm26-corridor-import-");
try
{
    var connectorPath = Path.Combine(corridorImportFolder.FullName, "connector.khcm26");
    var overCapacityPath = Path.Combine(corridorImportFolder.FullName, "slope-over-capacity.khcm26");
    HighwayFiles.Write(overCapacityPath, HighwayExamples.Load(2) with { Volume = 5000 });
    var overCapacitySegment = CorridorFiles.ImportSegment(overCapacityPath);
    var overCapacityCorridor = CorridorAnalysis.Calculate(new() { Segments = [overCapacitySegment] });
    Check(overCapacitySegment is { IndependentLos: "F", IndependentDensity: null } &&
        overCapacityCorridor.Rows[0] is { Los: "F", Density: null }, "제2장 LOS F 가져오기에서 28을 측정 밀도로 전달하지 않음");
    var directOverCapacity = CorridorAnalysis.Calculate(new() { Segments = [new CorridorSegment { Main = 7000 }] });
    Check(directOverCapacity.Rows[0] is { Los: "F", Density: null }, "제5장 기본구간 직접 입력 과포화 밀도");
    var weavingPath = Path.Combine(corridorImportFolder.FullName, "weaving.khcm26");
    var corridorPath = Path.Combine(corridorImportFolder.FullName, "corridor.khcm26");
    CorridorFiles.Write(corridorPath, spillbackCongestion);
    var loadedSpillback = CorridorFiles.Read(corridorPath);
    Check(loadedSpillback.Segments.SequenceEqual(spillbackCongestion.Segments), "제5장 분류 실질 용량과 역류 노드 용량 보존");
    Near(CorridorAnalysis.Calculate(loadedSpillback).BottleneckDischarge, 4000, 1e-9, "제5장 역류 노드 재열기 및 재계산");

    var workZone = HighwayExamples.Load(6) with { Phf = .85m, LaneWidth = 3.5m, ShoulderClearance = 1.5m };
    var workZoneCapacity = HighwayAnalysis.Calculate(workZone with { MiddlePercent = 0 }).Capacity;
    var workZonePath = Path.Combine(corridorImportFolder.FullName, "work-zone.khcm26");
    var officialWorkZonePath = Path.Combine(corridorImportFolder.FullName, "work-zone.khcs");
    HighwayFiles.Write(workZonePath, workZone);
    HighwayFiles.WriteOfficial(officialWorkZonePath, workZone);
    var importedCapacity = CorridorFiles.ImportSpillbackCapacity(workZonePath);
    Near((double)importedCapacity, workZoneCapacity, 1e-8, "제2장 공사구간 용량의 승용차 환산");
    Check(importedCapacity == CorridorFiles.ImportSpillbackCapacity(officialWorkZonePath), "KHCS와 자체 파일의 공사구간 용량 일치");
    var peak = decimal.Ceiling(importedCapacity) + 100;
    CorridorFiles.Write(corridorPath, spillbackCongestion with
    {
        PeakQuarterRates = [peak - 200, peak, peak - 170, peak - 250],
        Segments = [
            spillbackUpstream with { Main = peak },
            spillbackDiverge with { Main = peak, SpillbackNodeCapacity = importedCapacity },
        ],
    });
    var savedWorkZone = CorridorFiles.Read(corridorPath);
    Check(savedWorkZone.Segments[1].SpillbackNodeCapacity == importedCapacity, "재열기 후 공사구간 용량 원정밀도 보존");
    var workZoneSpillback = CorridorAnalysis.Calculate(savedWorkZone);
    Near(workZoneSpillback.BottleneckDischarge, workZoneCapacity, 1e-8, "공사구간 용량을 역류 병목 통과량으로 적용");
    Near(workZoneSpillback.Rows[1].AdjustedFlow, workZoneCapacity, 1e-8, "공사구간 용량이 하류 분류 수요에 반영");
    HighwayFiles.Write(workZonePath, workZone with { WorkZone = false });
    try
    {
        CorridorFiles.ImportSpillbackCapacity(workZonePath);
        throw new Exception("일반 기본구간의 용량을 공사구간 용량으로 가져옴");
    }
    catch (InvalidDataException error) { Check(error.Message.Contains("공사구간 조건"), "일반 기본구간 선택 안내"); }

    var leftConnector = ConnectorExamples.Load(2) with
    {
        Side = ConnectorSide.Left, Distance = 600, Main = new(2600, 13), Ramp = new(450, 6),
    };
    ConnectorFiles.Write(connectorPath, leftConnector);
    var leftSegment = CorridorFiles.ImportSegment(connectorPath);
    Check(leftSegment.ConnectorSide == ConnectorSide.Left && leftSegment.NeighborDistance == 600 &&
        leftSegment.NeighborDemand > 0, "제5장 좌측 접속과 500m 초과 거리 및 인접 수요 보존");
    var leftConnectorResult = ConnectorAnalysis.Calculate(leftConnector);
    var recomputedLeft = CorridorAnalysis.Calculate(new CorridorInput
    {
        Segments = [leftSegment with { IndependentDensity = null, IndependentLos = null }],
    });
    Near(recomputedLeft.Rows[0].Density, leftConnectorResult.Density!.Value, 1e-8, "제3장의 좌측 접속 보정을 제5장 재계산에 유지");
    Check(recomputedLeft.Rows[0].ConnectorComparison is null && recomputedLeft.Warnings.Any(note => note.Contains("500m 초과")),
        "500m 초과 보존값은 제5장 밀도에 미적용");
    var linkedLeft = CorridorAnalysis.Calculate(new CorridorInput
    {
        Mode = CorridorMode.Congestion,
        Segments = [new CorridorSegment { Main = 3600, MainCapacity = 3500 }, leftSegment],
    });
    var directDownstream = ConnectorAnalysis.Calculate(leftConnector with
    {
        HasAdjacentRamp = false, Phf = 1, Main = new(3255), Ramp = new(leftSegment.Entry),
    });
    Near(linkedLeft.Rows[1].AdjustedFlow, 3255 + (double)leftSegment.Entry, 1e-8, "제5장 병목 유출을 하류 좌측 합류 수요에 적용");
    Near(linkedLeft.Rows[1].Density, directDownstream.Density!.Value, 1e-8, "하류 연계계산과 제3장 좌측 합류 직접 계산 대조");

    var fiveLaneConnector = ConnectorExamples.Load(2) with { MainLanes = 5 };
    ConnectorFiles.Write(connectorPath, fiveLaneConnector);
    var fiveLaneResult = ConnectorAnalysis.Calculate(fiveLaneConnector);
    Check(fiveLaneResult.Checks[0].Capacity == 8800 && CorridorFiles.ImportSegment(connectorPath).MainCapacity == 11000,
        "제5장 물리적 본선 5차로 용량과 제3장 유효 4차로 용량 구분");

    var measuredWeaving = WeavingExamples.Load(2) with { ObservedWeaving = 45, ObservedNonweaving = 80 };
    WeavingFiles.Write(weavingPath, measuredWeaving);
    var measuredSegment = CorridorFiles.ImportSegment(weavingPath);
    Check(measuredSegment.ObservedWeaving == 45 && measuredSegment.ObservedNonweaving == 80,
        "제5장 엇갈림·비엇갈림 관측속도 가져오기");
    CorridorFiles.Write(corridorPath, new CorridorInput
    {
        Segments = [leftSegment, measuredSegment with { IndependentDensity = null, IndependentLos = null }],
    });
    var reopenedCorridor = CorridorFiles.Read(corridorPath);
    Check(reopenedCorridor.Segments[0].ConnectorSide == ConnectorSide.Left &&
        reopenedCorridor.Segments[1].ObservedWeaving == 45 && reopenedCorridor.Segments[1].ObservedNonweaving == 80,
        "제5장 가져온 조건의 프로젝트 저장·재열기");
    var reopenedCorridorResult = CorridorAnalysis.Calculate(reopenedCorridor);
    Near(reopenedCorridorResult.Rows[1].Density, WeavingAnalysis.Calculate(measuredWeaving).Selected.Density!.Value, 1e-8,
        "제4장 관측속도 적용 결과의 제5장 재계산");

    var laneAddition = leftConnector with
    {
        ChangesMainlineLanes = true, PairedJunctionDistance = 751, MainLanes = 3, RampLanes = 1,
        Phf = 1, MainSpeed = 100, RampSpeed = 60, Main = new(2600), Ramp = new(500),
    };
    ConnectorFiles.Write(connectorPath, laneAddition);
    var addedLane = CorridorFiles.ImportSegment(connectorPath);
    Check(addedLane is { ChangesMainlineLanes: true, Kind: CorridorKind.Merge, Lanes: 3, MainDown: 4 },
        "부록 B.4 1차로 추가 형상 보존");
    var addedLaneResult = CorridorAnalysis.Calculate(new() { Segments = [addedLane] });
    var basicAfterAddition = HighwayAnalysis.Calculate(new() { Volume = 3100, Phf = 1, Lanes = 4 });
    Near(addedLaneResult.Rows[0].Capacity, basicAfterAddition.Capacity, 1e-8, "차로 추가 후 기본구간 용량");
    Near(addedLaneResult.Rows[0].Density, basicAfterAddition.Density, 1e-8, "차로 추가 후 기본구간 밀도");
    var designAfterAddition = CorridorAnalysis.Calculate(new() { Mode = CorridorMode.Design, Segments = [addedLane] });
    Check(designAfterAddition.Rows[0].RequiredLanes.HasValue, "차로 추가 후 기본구간 최소 차로 수");

    ConnectorFiles.Write(connectorPath, laneAddition with { Type = ConnectorType.Diverge, MainLanes = 2, Ramp = new(1800) });
    var droppedLane = CorridorFiles.ImportSegment(connectorPath);
    Check(droppedLane is { ChangesMainlineLanes: true, Kind: CorridorKind.Diverge, Lanes: 2, MainDown: 1 },
        "부록 B.4 1차로 축소 형상 보존");
    CorridorFiles.Write(corridorPath, new CorridorInput { Segments = [addedLane, droppedLane] });
    var savedLaneChanges = CorridorFiles.Read(corridorPath);
    Check(savedLaneChanges.Segments.SequenceEqual([addedLane, droppedLane]), "제5장 차로 추가·축소 저장 및 재열기");
    var laneChanges = CorridorAnalysis.Calculate(savedLaneChanges);
    Near(laneChanges.Rows[1].Density, HighwayAnalysis.Calculate(new() { Volume = 2600, Phf = 1, Lanes = 2 }).Density, 1e-8,
        "차로 축소 전 본선 기본구간 밀도");
    Check(laneChanges is { Los: "F" } && laneChanges.Rows[1].Los == "F" &&
        laneChanges.Warnings.Any(x => x.Contains("하류 차로 수")), "연결로 용량 도달 판정과 이웃 구간 차로 수 불일치");
    var gradeBeforeDrop = HighwayAnalysis.Calculate(new() { Volume = 2600, Phf = 1, Lanes = 2 }).Grade;
    foreach (var (rampFlow, expected) in new (decimal Flow, string Grade)[] { (1799, gradeBeforeDrop), (1801, "F") })
    {
        var laneDropBoundary = CorridorAnalysis.Calculate(new() { Segments = [droppedLane with { Exit = rampFlow }] });
        Check(laneDropBoundary.Los == expected, "차로 축소의 연결로 용량 바로 아래·위");
    }
    try
    {
        CorridorAnalysis.Calculate(new() { Mode = CorridorMode.Congestion, Segments = [
            new CorridorSegment { Main = 4000, MainCapacity = 3500 }, addedLane,
        ] });
        throw new Exception("본선 차로 변경이 있는 노선에서 간소화 연계분석을 실행함");
    }
    catch (InvalidDataException error) { Check(error.Message.Contains("차로 수가 일정"), "차로 변경의 혼잡 연계 적용 범위"); }
    var majorInput = new ConnectorInput
    {
        Type = ConnectorType.Merge, Phf = .8m, Main = new(2400, 20), Ramp = new(800, 10),
        Major = new(new(3, 100, 6000), new(2, 80), new(4, 120, 4200)),
    };
    ConnectorFiles.Write(connectorPath, majorInput);
    var majorMerge = CorridorFiles.ImportSegment(connectorPath);
    var chapterThreeMajorMerge = ConnectorAnalysis.Calculate(majorInput);
    Check(majorMerge.Major == majorInput.Major && majorMerge.Main == (decimal)chapterThreeMajorMerge.Main.Peak,
        "부록 B.5 도로별 형상과 첨두환산승용차교통류율 가져오기");
    var majorMergeResult = CorridorAnalysis.Calculate(new() { Mode = CorridorMode.Design, Segments = [majorMerge] });
    Check(majorMergeResult is { Los: "", CriticalSegments.Count: 0 } &&
        majorMergeResult.Rows[0] is { Density: null, RequiredLanes: null } && majorMergeResult.Rows[0].RoadChecks.Count == 3,
        "부록 B.5 합류는 도로별 용량 검사만 제공");
    for (var i = 0; i < 3; i++)
    {
        var actual = majorMergeResult.Rows[0].RoadChecks[i];
        var reference = chapterThreeMajorMerge.Checks[i];
        Near(actual.Flow, reference.Flow, 1e-8, "부록 B.5 합류 도로별 환산 수요");
        Near(actual.Capacity, reference.Capacity, 1e-8, "부록 B.5 합류 도로별 용량");
    }
    var mergeAtCapacity = CorridorAnalysis.Calculate(new() { Segments = [majorMerge with { Main = 3000, Entry = 1200 }] });
    Check(!mergeAtCapacity.Rows[0].RoadChecks[2].Pass && mergeAtCapacity.Rows[0].RoadChecks[2].Capacity == 4200,
        "부록 B.5 합류 후 본선 용량 도달 경계");

    var majorDivergeInput = majorInput with
    {
        Type = ConnectorType.Diverge, Main = new(3600), Ramp = new(1200), Phf = 1,
        Major = new(new(4, 100), new(2, 80, 1199), new(3, 100)),
    };
    ConnectorFiles.Write(connectorPath, majorDivergeInput);
    var majorDiverge = CorridorFiles.ImportSegment(connectorPath);
    CorridorFiles.Write(corridorPath, new()
    {
        Segments = [majorDiverge, new CorridorSegment { Main = 2400, Lanes = 3 }],
    });
    var savedMajor = CorridorFiles.Read(corridorPath);
    Check(savedMajor.Segments[0] == majorDiverge, "부록 B.5 자체 프로젝트 저장 및 재열기");
    var divergeChecks = CorridorAnalysis.Calculate(savedMajor);
    Near(divergeChecks.Rows[0].Density, .0109 * 3600 / 4, 1e-8, "부록 B.5 식 3B-5 분류 상류 400m 밀도");
    Check(divergeChecks.CriticalSegments.SequenceEqual([2]) && !divergeChecks.Rows[0].RoadChecks[2].Pass &&
        divergeChecks.Rows[0].RoadChecks[1].Flow == 2400 && divergeChecks.Rows[0].RoadChecks[0].Capacity == 8800,
        "부록 B.5 분류 후 본선 수요·도로 용량 검사와 노선 LOS 분리");
    Check(!divergeChecks.Warnings.Any(note => note.Contains("차로 수가 다릅니다") || note.Contains("진입 수요가 다릅니다")),
        "부록 B.5 분류 본선 하류 노드 연결");
    var majorSpillback = CorridorAnalysis.Calculate(new()
    {
        Segments = [majorDiverge, spillbackDiverge with { Main = 2400, SpillbackNodeCapacity = 2000 }],
    });
    Check(majorSpillback.Rows[0].RoadChecks[1] is { Capacity: 2000, Flow: 2400, Pass: false } &&
        majorSpillback.Rows[0].RoadChecks[0].Capacity == 8800 && majorSpillback.Rows[0].Capacity == 3200,
        "후속 분류부 역류 상한을 고속도로 간 분류의 본선 하류 도로에 적용");
    try
    {
        CorridorAnalysis.Calculate(savedMajor with { Mode = CorridorMode.Congestion });
        throw new Exception("고속도로 간 접속부에 간소화 혼잡 연계분석 적용");
    }
    catch (InvalidDataException error) { Check(error.Message.Contains("적용 범위 밖"), "부록 B.5 간소화 혼잡 범위 확인"); }

    ConnectorFiles.Write(connectorPath, laneAddition with { PairedJunctionDistance = 750 });
    try
    {
        CorridorFiles.ImportSegment(connectorPath);
        throw new Exception("연계 엇갈림 절차를 일반 합류부로 가져옴");
    }
    catch (InvalidDataException error) { Check(error.Message.Contains("엇갈림"), "제5장 750m 포함 경계의 엇갈림 분석 안내"); }
}
finally { corridorImportFolder.Delete(true); }
if (args.Length == 1)
{
    for (var i = 1; i <= 3; i++)
    {
        var path = Path.Combine(args[0], $"corridor-example-{i}.khcm26");
        var model = CorridorExamples.Load(i);
        CorridorFiles.Write(path, model);
        var loaded = CorridorFiles.Read(path);
        Check(CorridorFiles.IsCorridor(path) && model.Segments.SequenceEqual(loaded.Segments) &&
            CorridorAnalysis.Calculate(model).Los == CorridorAnalysis.Calculate(loaded).Los, "종합분석 프로젝트 재열기");
    }
}
Console.WriteLine($"제5장 설계·혼잡 검증 통과 · 설계 {corridorDesign.Los} · 연계 {string.Join(",", corridorCongestion.Rows.Select(row => row.Los))} · 대기행렬 {corridorCongestion.QueueLengthM:F1}m");

if (args.Length == 1)
{
    var importedBasic = CorridorFiles.ImportSegment(Path.Combine(args[0], "highway-example-1.khcm26"));
    Near((double)importedBasic.Main, 2000 / .95 * 1.1, 1e-8, "기본구간 환산 단위 재사용");
    var importedConnector = CorridorFiles.ImportSegment(Path.Combine(args[0], "connector-example-1.khcm26"));
    var importedWeaving = CorridorFiles.ImportSegment(Path.Combine(args[0], "weaving-example-2.khcm26"));
    var mergedInputs = CorridorAnalysis.Calculate(new() { Segments = [importedBasic, importedConnector, importedWeaving] });
    Near(mergedInputs.Rows[1].ConnectorComparison?.Adjacent.Density, 16.3462219641, 1e-8, "연결로 파일의 인접 조건 밀도 유지");
    Near(mergedInputs.Rows[2].Demand, 7833.333333333334, 1e-8, "엇갈림 시간 교통량 재구성");
    Near(mergedInputs.Rows[2].Density, 20.56742825008912, 1e-8, "엇갈림 개별 밀도 유지");
}

MultilaneChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Multilane"));
var multilaneOne = MultilaneAnalysis.Calculate(MultilaneExamples.Load(1));
Check(multilaneOne.Type == MultilaneType.TypeI && multilaneOne.Los == "C", "제6장 예제 1 유형과 LOS");
Near(multilaneOne.Density, 12.874235396921424, 1e-10, "공식 예제 1 밀도");
Near(multilaneOne.Rows[0].Capacity, 4971.428571428572, 1e-8, "공식 예제 1 용량");
Near(2000 * 3 * .87 * .95, 4959, .5, "편람 예제 1 인쇄 용량");
var multilaneTwo = MultilaneAnalysis.Calculate(MultilaneExamples.Load(2));
Check(multilaneTwo.Type == MultilaneType.TypeII && multilaneTwo.Los == "D", "제6장 예제 2 전체 LOS");
Near(multilaneTwo.Speed, 74.63984871705385, 1e-10, "공식 예제 2 전체 조화평균 속도");
Near(multilaneTwo.Rows[0].Speed, 75.65, 1e-8, "공식 예제 2 구간 1 속도");
Near(multilaneTwo.Rows[1].Speed, 73.33421052631577, 1e-8, "공식 예제 2 구간 2 속도");
Near(7 / (4 / 75.7 + 3 / 73.4), 74.7, .05, "편람 예제 2 인쇄 속도");
var multilaneThree = MultilaneAnalysis.Calculate(MultilaneExamples.Load(3));
Check(multilaneThree.Design is { LinkLanes: 3, SignalLanes: 4, Los: null }, "제6장 예제 3 필요 편도 차로 수");
var multilaneFour = MultilaneAnalysis.Calculate(MultilaneExamples.Load(4));
Check(multilaneFour.Design is { Los: "D" }, "제6장 예제 4 설계 LOS");
Near(multilaneFour.Speed, 70.64632296707204, 1e-10, "공식 예제 4 평균 통행속도");
Near(multilaneFour.Design!.MaximumSpeed, 87.379925, 1e-10, "공식 예제 4 최대 통행속도");
Near(multilaneFour.Design.LinkCapacity, 3902.4390243902444, 1e-8, "공식 예제 4 단로부 용량");
Near(multilaneFour.Design.SignalCapacity, 3004.878048780488, 1e-8, "공식 예제 4 교차로 용량");
Near(87.4 / (1 + .51 * Math.Pow(2421d / 3018, 3.55)), 70.9, .08, "편람 예제 4 인쇄 통행속도");
var sides = MultilaneAnalysis.Calculate(MultilaneExamples.Load(4) with { PlanSignalLanes = 3 });
Check(sides.Design!.SignalCapacity > multilaneFour.Design.SignalCapacity && sides.Design.LinkCapacity == multilaneFour.Design.LinkCapacity,
    "직진 접근 차로 독립");
var fromAadt = MultilaneAnalysis.Calculate(MultilaneExamples.Load(4) with { DemandSource = HighwayDesignDemand.Aadt, Aadt = 46000, K = .1m, D = .5m });
Check(fromAadt.Design == multilaneFour.Design, "AADT·K·D 환산");
var roadTwo = MultilaneExamples.Load(2);
var first = roadTwo.Segments[0];
var at500 = MultilaneAnalysis.Calculate(roadTwo with { Segments = [first with { Volume = 950 }] });
Check(at500.Rows[0].CarVolumeLoss == 0 && at500.Rows[0].TruckVolumeLoss == 0, "500대/시/차로 경계");
Check(MultilaneAnalysis.Classify(roadTwo with { Segments = [first with { LengthKm = 2.99m }] }) == MultilaneType.Arterial, "제12장 분류 경계");
Check(MultilaneAnalysis.Classify(roadTwo with { DesignSpeed = 100 }) == MultilaneType.Incompatible, "설계속도·신호 충돌");
try
{
    MultilaneAnalysis.Calculate(roadTwo with { Segments = [first with { GreenRatio = .55m }] });
    throw new Exception("제8장 별도 평가 신호 포함");
}
catch (InvalidDataException) { }

var lanesFolder = Directory.CreateTempSubdirectory("khcm26-multilane-");
try
{
    var official = Path.Combine(lanesFolder.FullName, "유형2.khcs");
    string[] entries =
    [
        "2026KHCS", "다차로도로", "Name=공식 예제 2", "Mode=0", "DesignSpeed=80", "LaneWidthIdx=0", "SideWidthIdx=0",
        "PHF=0.95", "Heavy=5", "FullGrade=0", "LaneNoI=", "SignalDensity=0.33", "CriticalGC=",
        "SEG=구간 1|4.0|4|1900|2|6|2|1|140|0.75", "SEG=구간 2|3.0|4|2500|3|6|2|1|120|0.80",
    ];
    File.WriteAllLines(official, entries, new UTF8Encoding(false));
    var imported = MultilaneFiles.Read(official);
    Check(MultilaneFiles.IsMultilane(official) && imported.Segments.SequenceEqual(roadTwo.Segments), "공식 다차로도로 두 줄 헤더 및 소구간");
    Near(MultilaneAnalysis.Calculate(imported).Speed, multilaneTwo.Speed!.Value, 1e-12, "공식 파일 재계산");
    var project = Path.Combine(lanesFolder.FullName, "유형2.khcm26");
    MultilaneFiles.Write(project, imported);
    Check(MultilaneFiles.IsMultilane(project) && MultilaneFiles.Read(project).Segments.SequenceEqual(imported.Segments), "다차로도로 저장 및 재열기");
    var exported = Path.Combine(lanesFolder.FullName, "multilane-export.khcs");
    MultilaneFiles.WriteOfficial(exported, imported);
    var exportedInput = MultilaneFiles.Read(exported);
    Check(exportedInput.Segments.SequenceEqual(imported.Segments) &&
        exportedInput with { Segments = imported.Segments } == imported, "다차로도로 KHCS 형식 저장 및 재열기");
    if (args.Length == 1)
    {
        File.Copy(exported, Path.Combine(args[0], Path.GetFileName(exported)), true);
        File.Copy(official, Path.Combine(args[0], "multilane-example-2.khcs"), true);
        for (var number = 1; number <= 4; number++)
            MultilaneFiles.Write(Path.Combine(args[0], $"multilane-example-{number}.khcm26"), MultilaneExamples.Load(number));
    }
}
finally { lanesFolder.Delete(true); }
Console.WriteLine($"제6장 공식·편람 예제 4건 검증 · 유형 I 밀도 {multilaneOne.Density:F4} · 유형 II 속도 {multilaneTwo.Speed:F4} · 설계 {multilaneFour.Speed:F4}km/h");

// Official KHCS beta engine results, independently exercised from the installer.
double[][] twoLaneReference =
[
    [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
    [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
    [204.704021, 367.932064, 496.373803, 766.636629, 1081.051302],
    [204.704021, 367.932064, 496.373803, 766.636629, 1081.051302],
    [140.432422, 250.437819, 339.378352, 523.110771, 737.270214],
    [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
    [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
];
TwoLaneChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "TwoLane"));
var twoLane = Enumerable.Range(1, 7).Select(n => TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(n))).ToArray();
for (var i = 0; i < twoLane.Length; i++)
    for (var j = 0; j < 5; j++)
        Near(twoLane[i].Rows[j].Flow, twoLaneReference[i][j], 1e-6, $"제7장 예제 {i + 1}의 {twoLane[i].Rows[j].Los} 서비스 교통량");
Check(twoLane[0].Los is null && twoLane[1].Los == "C" && twoLane[3].Los == "D", "평지·경사지 서비스수준");
Near(twoLane[1].Phf, .90, 1e-12, "예제 2 PHF");
Near(twoLane[1].PeakFlow, 555.5555555555555, 1e-10, "예제 2 첨두 환산 교통류율");
Near(twoLane[2].BothDirectionsHourly, 1086.068558, 1e-5, "예제 3 양방향 교통량");
Near(twoLane[3].UphillSpeed, 48.30051560519374, 1e-10, "예제 4 평균 오르막속도");
Check(twoLane[4].Los == "F" && twoLane[4].UphillSpeed is null && twoLane[4].Climbing is { Needed: true, InstallationLength: 925 },
    "예제 5 공식 KHCS F 판정 및 편람 오르막차로 길이");
Check(twoLane[5].Lanes == 1 && TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(6) with { Target = 2 }).Lanes == 2, "예제 6 C·D 목표별 차로수");
Near(twoLane[5].Rows[3].Lanes, .8744733734068997, 1e-10, "예제 6 D 목표 계산 차로수");
Near(twoLane[6].ExpansionYears, 8.833217393544937, 1e-10, "예제 7 확장 완료");
Near(twoLane[6].ConstructionStartYears, 4.8332173935449365, 1e-10, "예제 7 착수");
Check(TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(5) with { TruckEndSpeed = null }).Climbing?.Needed is null, "표준트럭 자료 없이 확정 방지");
Check(TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(5) with { TruckEndSpeed = 40 }).Climbing?.Needed == false, "유지 기준 속도 경계");
Check(TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(7) with { CurrentVolume = 1200, GrowthPercent = 0 }).ExpansionYears == 0, "이미 기준 도달");
var widthCase = TwoLaneAnalysis.Calculate(new() { Width = 1, Clearance = 2, Passing = 2 });
Near(widthCase.WidthFactor, .76, 1e-12, "차로폭·측방여유폭 교차표");
Near(widthCase.Rows[1].Flow, 1700 * .38 * .76, 1e-9, "앞지르기 가능 구간별 서비스 교통량");
var folderTwoLane = Directory.CreateTempSubdirectory("khcm26-two-lane-");
try
{
    var official = Path.Combine(folderTwoLane.FullName, "two-lane-example-4.khcs");
    File.WriteAllLines(official,
    [
        "2026KHCS-TWOLANE|v1", "SectionName=공식 형식 예제 4", "RouteName=일반국도", "Direction=상행",
        "StartKm=2.1", "EndKm=3", "Mode=0", "Terrain=1", "DesignSpeed=60", "LaneWidth=0", "SideClear=0", "Passing=0",
        "Grade=4", "GradeLength=900", "Volume=500", "PHF=0.85", "RatioLight=10", "RatioMiddle=5", "RatioHeavy=0.5",
        "Uphill=45", "AADT=", "FactorK=0.13", "FactorD=0.6", "TargetLOS=3", "CurVol=", "Growth=", "Constr=", "ExpansionLOS=3",
    ], new UTF8Encoding(true));
    var imported = TwoLaneFiles.Read(official);
    Check(TwoLaneFiles.IsTwoLane(official) && imported.Name == "공식 형식 예제 4" && imported.Route == "일반국도" &&
        imported.StartKm == 2.1 && TwoLaneAnalysis.Calculate(imported).Los == "D", "공식 형식 파일 헤더·구간 정보·재계산");
    var project = Path.Combine(folderTwoLane.FullName, "two-lane-example-5.khcm26");
    TwoLaneFiles.Write(project, TwoLaneExamples.Load(5));
    Check(TwoLaneFiles.IsTwoLane(project) && TwoLaneFiles.Read(project) == TwoLaneExamples.Load(5), "2차로도로 저장 및 재열기");
    foreach (var (fileName, example) in new[] { ("two-lane-operation-export.khcs", imported), ("two-lane-planning-export.khcs", TwoLaneExamples.Load(7)) })
    {
        var exported = Path.Combine(folderTwoLane.FullName, fileName);
        TwoLaneFiles.WriteOfficial(exported, example);
        Check(TwoLaneFiles.Read(exported) == example, "2차로도로 운영·계획 KHCS 형식 저장 및 재열기");
        var result = TwoLaneAnalysis.Calculate(TwoLaneFiles.Read(exported));
        Near(result.Capacity, example.Mode == TwoLaneMode.Operation ? 1081.0513019285938 : 1603.7735849056603,
            1e-9, "제7장 내보낸 동일 파일의 베타 용량");
        if (example.Mode == TwoLaneMode.Operation)
            Check(result.Los == "D", "제7장 내보낸 동일 파일의 베타 운영 서비스수준");
        else
        {
            Check(result.Rows[example.Target].Los == "D" && result.Lanes == 1,
                "제7장 내보낸 동일 파일의 베타 계획 목표 서비스수준·필요 차로 수");
            Near(result.Rows[example.Target].Lanes, 0.87447337340689968, 1e-9,
                "제7장 내보낸 동일 파일의 베타 계획 필요 차로 수 산정값");
        }
        if (args.Length == 1) File.Copy(exported, Path.Combine(args[0], fileName), true);
    }
    if (args.Length == 1)
    {
        File.Copy(official, Path.Combine(args[0], Path.GetFileName(official)), true);
        for (var n = 1; n <= 7; n++)
            TwoLaneFiles.Write(Path.Combine(args[0], $"two-lane-example-{n}.khcm26"), TwoLaneExamples.Load(n));
    }
}
finally { folderTwoLane.Delete(true); }
Console.WriteLine($"제7장 예제 7건 공식 계산 대조 · C/D/F · 오르막속도 {twoLane[3].UphillSpeed:F4} · 오르막차로 {twoLane[4].Climbing?.InstallationLength} m");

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

var sharedRightInput = SignalExamples.SharedRight();
var sharedRight = SignalAnalysis.Calculate(sharedRightInput).Approaches[0].Groups[^1];
Check(sharedRight.RightTurn?.ConditionLabel == "1" && sharedRight.Los == "FF" && sharedRight.Demand == 594 &&
    sharedRight.Volume == 530, "북향 직·우 공용차로 조건 1, 교통량과 LOS");
Near(sharedRight.Capacity, 468.89311889166186, 1e-9, "북향 직·우 공용차로 공식 용량");
Near(sharedRight.QueueDelay, 212.19781756221784, 1e-9, "북향 직·우 공용차로 공식 대기행렬지체");
Near(sharedRight.IncrementalDelay, 126.64700928486138, 1e-9, "북향 직·우 공식 증분지체");
Near(sharedRight.SharedDelay?.Through, 250.80130608061984, 1e-9, "북향 직진 공식 접근지체");
Near(sharedRight.SharedDelay?.Right, 243.7, .05, "북향 우회전 편람 표 8-64 및 예제 1 접근지체");
var splitRight = sharedRight.RightTurn!.Movements;
Near(splitRight[0].Capacity, 264.99400746761734, 1e-9, "북향 녹색직진 용량");
Near(splitRight[1].Demand, 26.894117647058806, 1e-9, "북향 선행 적색 실제 통과율");
Near(splitRight[1].Capacity, splitRight[1].Demand, 1e-12, "대기행렬에 막히는 적색 우회전 용량 제한");
Near(splitRight[2].Demand, 0, 1e-12, "북향 후행 적색 통과율");
Near(splitRight[3].UniformDelay, 34.674064171123, 1e-9, "북향 녹색 우회전 공식 균일지체");

var noQueueRight = sharedRightInput.Approaches[0] with { Lanes = [.. sharedRightInput.Approaches[0].Lanes.Select(l => l with { Queue = 0 })] };
foreach (var (straight, label, capacity, greenDelay) in new[]
{
    (48, "2-1", 619.083735909823, .6159596823306999),
    (70, "2-2", 554.0054779750362, 10.311377414594453),
})
{
    var demandVariant = SignalAnalysis.Calculate(sharedRightInput with
        { Approaches = [noQueueRight with { Through = new(straight) }] }).Approaches[0].Groups[^1];
    Check(demandVariant.RightTurn!.ConditionLabel == label, $"직·우 공용차로 조건 {label}");
    Near(demandVariant.Capacity, capacity, 1e-9, $"조건 {label} 공식 차로군 용량");
    Near(demandVariant.RightTurn.Movements[^1].UniformDelay, greenDelay, 1e-9, $"조건 {label} 공식 녹색 우회전 균일지체");
    Console.WriteLine($"직·우 조건 {label} · 용량 {demandVariant.Capacity:F6} · 이동류 지체 {string.Join("/", demandVariant.RightTurn.Movements.Select(m => m.UniformDelay.ToString("F6")))}");
}

var sparseThrough = SignalAnalysis.Calculate(sharedRightInput with { Approaches = [noQueueRight with { Through = new(35) }] })
    .Approaches[0].Groups[^1];
Check(sparseThrough.RightTurn?.ConditionLabel == "3-1", "대기공간 0m에서도 녹색 이후 방해가 발생하는 조건");
Near(sparseThrough.Capacity, 731.4, 1e-9, "대기공간 0m 조건 3-1 용량");

var fourLeg = SignalExamples.ManualIntersection();
var fullSignal = SignalAnalysis.Calculate(fourLeg);
Check(fullSignal.Approaches.Count == 4 && fullSignal.Volume == 2820 && fullSignal.Los == "E", "편람 제8장 예제 1 전체 교차로");
Near(fullSignal.Delay, 84.8, .11, "편람 예제 1 교차로 평균접근지체");
var northFull = fullSignal.Approaches.Single(a => a.Direction == SignalDirection.Northbound);
Near(northFull.Delay, 195.2, .05, "편람 예제 1 북향 접근로 지체");
if (args.Length == 1)
{
    SignalFiles.Write(Path.Combine(args[0], "signal-shared-right.khcm26"), sharedRightInput);
    SignalFiles.Write(Path.Combine(args[0], "signal-manual-full-1.khcm26"), fourLeg);
}
Console.WriteLine($"제8장 예제 1 전체 · {fullSignal.Volume}대/시 · {fullSignal.Delay:F6}초/대 · {fullSignal.Los} · 북향 직진 {sharedRight.SharedDelay!.Through:F6}, 우회전 {sharedRight.SharedDelay.Right:F6}");

var storageSamples = new[]
{
    (Subcondition: 1, ThroughCapacity: 284.61844197138316, Late: 82.042, Bypass: 4.318, GreenDemand: 50.8, TotalCapacity: 648.4697403285638),
    (Subcondition: 2, ThroughCapacity: 116.28806789815278, Late: 135.3, Bypass: 25.00545454545454, GreenDemand: 284.6545454545454, TotalCapacity: 956.56013252848),
    (Subcondition: 3, ThroughCapacity: 79.35505319148938, Late: 135.3, Bypass: 111.1, GreenDemand: 501.6, TotalCapacity: 1163.459175531915),
};
foreach (var item in storageSamples)
{
    var data = SignalExamples.SharedRightStorage(item.Subcondition);
    var result = SignalAnalysis.Calculate(data).Approaches.Single().Groups[^1];
    var movements = result.RightTurn!.Movements;
    Check(result.RightTurn.ConditionLabel == $"3-{item.Subcondition}" && movements.Count == 5, "도류화 녹색 이동류 분류");
    Near(movements.Sum(m => m.Demand), result.Demand, 1e-8, "이동류 교통량 보존");
    Near(movements[0].Capacity, item.ThroughCapacity, 1e-8, $"3-{item.Subcondition} 공식 베타 직진 용량");
    Near(movements[2].Demand, item.Late, 1e-8, $"3-{item.Subcondition} 편람 후행 적색교통량");
    Near(movements[3].Demand, item.Bypass, 1e-8, $"3-{item.Subcondition} 편람 도류화 녹색교통량");
    Near(movements[4].Demand, item.GreenDemand, 1e-8, $"3-{item.Subcondition} 공식 베타 공용 녹색우회전 교통량");
    Near(result.Capacity, item.TotalCapacity, 1e-8, $"3-{item.Subcondition} 편람 차로 용량");
    Check(movements.All(m => double.IsFinite(m.UniformDelay) && m.UniformDelay >= 0), "조건 3 이동류 지체");
    if (args.Length == 1)
        SignalFiles.Write(Path.Combine(args[0], $"signal-shared-storage-3-{item.Subcondition}.khcm26"), data);
    Console.WriteLine($"제8장 직·우 조건 3-{item.Subcondition} · 도류화 녹색 {movements[3].Demand:F6} · 용량 {result.Capacity:F6} · 접근지체 {result.Delay:F6}");
}
var storageLimit = SignalExamples.SharedRightStorage();
var longStorage = storageLimit.Approaches[0] with { RightTiming = new(20, 20, 70) };
var singleShared = SignalAnalysis.Calculate(storageLimit with { Approaches = [longStorage] }).Approaches.Single();
Check(singleShared.Groups.Count == 3 && singleShared.LaneAllocation!.Any(l => l.Auxiliary), "별도 직진 차로가 없는 경우에도 부가차로 분리");

// Beta references use the input geometry for shared lanes and the manual's final geometry for reclassified lanes.
foreach (var (storage, right, pure, shared, green, mode, betaCapacity, betaDelay) in new[]
{
    (7, 600, 500d, 0d, 0d, "right", 2990.098765432, 32.53148000394359),
    (7, 300, 412.3, 175.4, 197.4, "shared", 2539.238313775, 36.40121106661268),
    (70, 300, 333.3, 333.3, 0d, "separate", 3626.265432099, 32.39499670785376),
    (0, 300, 428.2, 143.5, 237.3, "shared", 2489.760628056, 38.27231345742154),
    (14, 300, 399.6, 200.9, 165.6, "shared", 2579.234146907, 35.1849272144642),
    (35, 300, 370.2, 259.7, 92.1, "shared", 2673.842787130, 33.49514325659153),
})
{
    var data = SignalExamples.LaneAllocation(storage, right);
    var result = SignalAnalysis.Calculate(data);
    var approach = result.Approaches.Single();
    var lanes = approach.LaneAllocation!;
    Near(lanes[0].Through, pure, .15, "편람 직진 전용 2차로 배분");
    Near(lanes[1].Through, pure, .15, "편람 직진 전용 3차로 배분");
    Near(lanes[2].Through, shared, .15, "편람 직·우 4차로 직진 배분");
    Near(lanes[2].SharedGreenRight.GetValueOrDefault(), green, .15, "편람 직·우 4차로 녹색 우회전 배분");
    Near(lanes.Sum(l => l.Through), 1000, 1e-9, "직진 수요 보존");
    Near(lanes.Sum(l => l.Right), right, 1e-9, "우회전 수요 보존");
    Check(result.Volume == 1300 + right && approach.Groups.Sum(g => g.Volume) == result.Volume, "실측 교통량 보존");
    Near(approach.Capacity, betaCapacity, .0001, "베타 차로군 합산 용량");
    Near(result.Delay!.Value, betaDelay, .00001, "베타 교차로 평균접근지체");
    Check(result.Los == "C", "베타 서비스수준");
    if (mode == "shared")
    {
        var group = approach.Groups.Single(g => g.Turns == (SignalTurn.Through | SignalTurn.Right));
        Check(group.Lanes.SequenceEqual(new[] { 2, 3, 4 }), "편람 표 8-28 직진·공용차로군 통합");
        Near(group.Saturation, group.Demand / group.Capacity, 1e-9, "통합 포화도");
        var laneThrough = group.RightTurn!.Movements.Single(m => m.Turn == SignalTurn.Through);
        Near(laneThrough.Demand, lanes[2].Through, 1e-9, "배분 결과를 공용차로 용량·지체 산정에 적용");
    }
    else if (mode == "separate")
    {
        Check(lanes[2].Turns == SignalTurn.Through && lanes[3].Auxiliary && lanes[3].Right == right, "도류화 부가차로 우회전 전용 판정");
        Check(approach.Groups.Single(g => g.Turns == SignalTurn.Through).Lanes.SequenceEqual(new[] { 2, 3, 4 }), "기존 공용차로 직진 차로군에 포함");
    }
    else
    {
        Check(lanes[2].Turns == SignalTurn.Right && lanes[2].Right == right && lanes.Count == 3, "직진 평형 불성립 시 공용차로 우회전 전용 판정");
    }
    if (args.Length == 1)
    {
        var path = Path.Combine(args[0], $"signal-lane-allocation-{storage}m-{right}vph.khcm26");
        SignalFiles.Write(path, data);
        var reopened = SignalAnalysis.Calculate(SignalFiles.Read(path));
        Near(reopened.Delay!.Value, result.Delay!.Value, 1e-9, "배분 예제 저장·열기");
    }
    Console.WriteLine($"차로 수요 배분 · {storage}m/우회전 {right} · 직진 {lanes[0].Through:F3}/{lanes[1].Through:F3}/{lanes[2].Through:F3} · 공용 녹색 우회전 {lanes[2].SharedGreenRight:F3} · {mode} · 용량 {approach.Capacity:F4} · 지체 {result.Delay:F6} · {result.Los}");
}
var unequal = SignalExamples.LaneAllocation();
var narrower = unequal.Approaches[0] with { Phf = .92, Through = new(930, 70),
    Lanes = [new(SignalTurn.Left), new(SignalTurn.Through, 2.7, 5), new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right, Queue: 3)] };
var uneven = SignalAnalysis.Calculate(unequal with { Approaches = [narrower] }).Approaches.Single();
var split = uneven.LaneAllocation!;
Near(split[0].Through / split[1].Through, 1 - .35 * .3, 1e-9, "차로폭 보정계수 반영");
Near(split.Sum(l => l.Through), narrower.Through.Equivalent(.92), 1e-9, "PHF·중차량 반영 후 수요 보존");
Check(uneven.Volume == 1600 && uneven.Groups.Any(g => g.Turns.HasFlag(SignalTurn.Right) && g.QueueDelay > 0), "초기대기행렬 및 실측 교통량");
var noRightDemand = SignalAnalysis.Calculate(SignalExamples.LaneAllocation(70, 0)).Approaches.Single();
Check(noRightDemand.Groups.All(g => !g.Turns.HasFlag(SignalTurn.Right)), "우회전 수요가 0이면 부가차로 분리 생략");
Near(noRightDemand.LaneAllocation!.Sum(l => l.Through), 1000, 1e-9, "우회전 수요 0일 때 직진 수요 보존");


foreach (var improved in new[] { false, true })
{
    var model = SignalExamples.ManualMixedLanes(improved);
    var result = SignalAnalysis.Calculate(model);
    var approach = result.Approaches.Single();
    var lanes = approach.LaneAllocation!;
    var directions = approach.Directions!;
    Check(approach.Volume == 1582 && approach.Groups.Sum(g => g.Volume) == 1582, "예제 3 실측 교통량 보존");
    Near(lanes.Sum(l => l.Left), 397.8, 1e-7, "예제 3 좌회전 수요 보존");
    Near(lanes.Sum(l => l.Through), 1047, 1e-7, "예제 3 직진 수요 보존");
    Near(lanes.Sum(l => l.Right), 358, 1e-7, "예제 3 우회전 수요 보존");
    Near(directions.Sum(d => d.Capacity), approach.Capacity, 1e-7, "방향별 용량의 차로군 합계");
    Near(directions.Sum(d => d.Delay.GetValueOrDefault() * d.Demand) / approach.Demand,
        approach.Delay!.Value, 1e-7, "방향별 지체의 접근로 수요 가중평균");
    if (improved)
    {
        Check(approach.Groups.Single().Turns == (SignalTurn.Left | SignalTurn.Through | SignalTurn.Right), "예제 3 좌·직·우 통합 차로군");
        Near(lanes[0].Left, 373.6, .08, "예제 3 1차로 좌회전");
        Near(lanes[1].Left, 24.2, .08, "예제 3 2차로 좌회전");
        Near(lanes[1].Through, 368.1, .08, "예제 3 2차로 직진");
        Near(lanes[2].Through, 392.3, .08, "예제 3 3차로 직진");
        Near(lanes[3].Through, 286.6, .08, "예제 3 4차로 직진");
        Near(lanes[3].SharedGreenRight, 88.1, .08, "예제 3 4차로 녹색 우회전");
        Near(approach.Capacity, 2135.3, .2, "예제 3 개선안 용량");
        Near(approach.Delay, 38.1, .05, "예제 3 개선안 지체");
        Near(approach.Capacity, 2135.2779997064026, .0001, "예제 3 개선안 베타 용량");
        Near(approach.Delay, 38.126781414949164, .00001, "예제 3 개선안 베타 지체");
        Near(directions[0].Delay, 44.318515337101516, .00001, "예제 3 개선안 베타 좌회전 지체");
        Near(directions[1].Delay, 43.91166585755094, .00001, "예제 3 개선안 베타 직진 지체");
        Check(approach.Los == "C", "예제 3 개선안 서비스수준");
    }
    else
    {
        Check(approach.Groups.Count == 3 && lanes[1].Turns == SignalTurn.Through, "예제 3 기존안 좌·직 차로의 직진 전용 재분류");
        Near(lanes[1].Through, 523.5, 1e-8, "예제 3 기존안 직진 배분");
        Near(approach.Capacity, 2448.6, .2, "예제 3 기존안 용량");
        Near(approach.Delay, 71.1, .05, "예제 3 기존안 지체");
        Near(approach.Delay, 71.14274251426082, .00001, "예제 3 기존안 베타 지체");
        Check(approach.Los == "E", "예제 3 기존안 서비스수준");
    }
    if (args.Length == 1)
    {
        var path = Path.Combine(args[0], improved ? "signal-mixed-lanes-improved.khcm26" : "signal-mixed-lanes-existing.khcm26");
        SignalFiles.Write(path, model);
        Near(SignalAnalysis.Calculate(SignalFiles.Read(path)).Delay, approach.Delay!.Value, 1e-9, "예제 3 저장 및 재열기");
    }
    Console.WriteLine($"제8장 예제 3 · {(improved ? "개선" : "기존")} · 교통량 {approach.Volume}대/시 · 용량 {approach.Capacity:F5} · 지체 {approach.Delay:F5} · {approach.Los}");
}


var table20 = SignalExamples.ManualMixedLanes(false);
foreach (var (left, expectedTurns, sharedLeft, sharedThrough) in new[]
{
    (200, SignalTurn.Through, 0d, 233.3),
    (400, SignalTurn.Left | SignalTurn.Through, 134.9, 143.3),
    (700, SignalTurn.Left, 358.5, 0d),
})
{
    var approach = table20.Approaches[0] with { Left = new(left), Through = new(700), Right = new(200),
        Lanes = [.. table20.Approaches[0].Lanes.Take(3), new(SignalTurn.Through), new(SignalTurn.Right)] };
    var staged = table20 with { Approaches = [approach] };
    var results = SignalAnalysis.Calculate(staged).Approaches[0];
    var shared = results.LaneAllocation![1];
    Check(shared.Turns == expectedTurns, "표 8-20·8-21 좌·직 공용차로 실질적 이용 방향");
    Near(shared.Left, sharedLeft, .08, "표 8-20·8-21 좌회전 배분");
    Near(shared.Through, sharedThrough, .08, "표 8-20·8-21 직진 배분");
}
var mixedBase = SignalExamples.ManualMixedLanes();
var mixedApproach = mixedBase.Approaches[0] with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Left | SignalTurn.Through, 2.8, 4),
    new(SignalTurn.Through), new(SignalTurn.Through | SignalTurn.Right, Queue: 3)], GreenArrival = .35 };
var mixedAdjusted = SignalAnalysis.Calculate(mixedBase with { Approaches = [mixedApproach] }).Approaches.Single();
Check(mixedAdjusted.Groups.Single().QueueDelay > 0 && mixedAdjusted.Groups.Single().ProgressionFactor > 0 &&
    mixedAdjusted.Groups.Single().ProgressionFactor < 1, "복합 차로군 폭·초기 대기행렬·연동 보정");
var noThroughMixed = SignalAnalysis.Calculate(mixedBase with { Approaches = [mixedApproach with { Through = new() }] }).Approaches.Single();
Check(noThroughMixed.LaneAllocation!.All(l => l.Through == 0) && noThroughMixed.Volume == 667 &&
    double.IsFinite(noThroughMixed.Delay!.Value), "직진 수요가 0인 복합 차로군");

if (args.Length == 1)
{
    var importedPath = Path.Combine(args[0], "signal-mixed-lanes-import.khcs");
    File.WriteAllText(importedPath, """
        [2026KHCS-SignalIntersection-v1]
        # 편람 예제 3을 공식 베타 저장 규격으로 구성한 검증 입력
        [Intersection]
        IntersectionName|편람 예제 3 · 북향 개선안 · 35m 부가차로
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|북향||북향|5|1|1|1|0|0|0|35|0|0|6|0|0|0|0|0|0|0|0|1|20|70|1|0|1|3|3|2|1|0|1
        [Lanes]
        1|1|2|3|0|0|1|0|0|0|0|0|0
        1|2|3|3|0|0|1|1|0|0|0|0|0
        1|3|4|3|0|0|0|1|0|0|0|0|0
        1|4|4|3|0|0|0|1|0|0|0|0|0
        1|5|6|3|1|0|0|0|1|0|0|0|35
        [Volumes]
        1|0|0|0|306|51|0|750|165|0|250|60|0
        [Phases]
        1|22|3|0|좌직 동시
        2|72|3|0|대향 신호
        [PhaseMovements]
        1|1|0|1|1|1|0|0|Protected
        [PhaseSegments]
        0|0|0|22|1:12||0
        0|1|1|3|1:2||0
        1|0|0|45|1:1||0
        1|1|0|20|1:1|1|0
        1|2|0|7|1:1||0
        1|3|1|3|1:1||0
        """, new UTF8Encoding(true));
    var imported = SignalFiles.Read(importedPath);
    Check(imported.Approaches.Single().Lanes.Count == 4 && imported.Approaches[0].RightTiming?.StorageMetres == 35,
        "공식 규격에서 좌·직과 직·우 및 부가차로 가져오기");
    Near(SignalAnalysis.Calculate(imported).Delay, SignalAnalysis.Calculate(mixedBase).Delay!.Value, 1e-9, "복합 차로군 공식 규격 재계산");
}

var baseMixedApproach = mixedBase.Approaches.Single();
var unblockedMixed = SignalAnalysis.Calculate(mixedBase with
    { Approaches = [baseMixedApproach with { RightTiming = new(70, 20, 105) }] }).Approaches.Single();
Check(unblockedMixed.LaneAllocation!.Last().Auxiliary && unblockedMixed.LaneAllocation[3].Turns == SignalTurn.Through &&
    unblockedMixed.Groups.Any(g => g.Turns == SignalTurn.Right), "복합차로의 긴 대기공간에서 우회전 부가차로 분리");
var fullRightMixed = SignalAnalysis.Calculate(mixedBase with
    { Approaches = [baseMixedApproach with { Right = new(2500), RightTiming = new(70, 20, 7) }] }).Approaches.Single();
Check(fullRightMixed.LaneAllocation![3].Turns == SignalTurn.Right && fullRightMixed.LaneAllocation[3].Right == 2500 &&
    fullRightMixed.Groups.Any(g => g.Turns == SignalTurn.Right), "복합차로에서 우회전 수요가 높을 때 공용차로 전용 판정");

var dedicated = SignalExamples.DedicatedRight();
var dedicatedApproach = dedicated.Approaches.Single();
SignalLaneGroup RightGroup(SignalInput data) => SignalAnalysis.Calculate(data).Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Right);
var rightSignal = RightGroup(dedicated);
Check(rightSignal.RightTurn is { Dedicated: true, Movements.Count: 1 } && rightSignal.Volume == 180, "전용신호는 한 개 녹색 이동류");
Near(rightSignal.Green, 19.7, 1e-9, "전용신호 유효녹색");
Near(rightSignal.Capacity, 361.16666666666674, 1e-9, "전용신호 편람 및 베타 용량");
Near(rightSignal.UniformDelay, 35.75049899193549, 1e-9, "전체 적색과 주기 적용 균일지체");
Near(rightSignal.Delay, 39.68018272279528, 1e-9, "전용신호 포화 미만 접근지체");
var overloaded = RightGroup(dedicated with { Approaches = [dedicatedApproach with { Right = new(500) }] });
Near(overloaded.Delay, 220.3830734187018, 1e-9, "전용신호 과포화 접근지체");
var dedicatedQueued = RightGroup(dedicated with
    { Approaches = [dedicatedApproach with { Lanes = [new(SignalTurn.Through), new(SignalTurn.Right, Queue: 12)] }] });
Check(dedicatedQueued.QueueDelay > 0 && dedicatedQueued.Delay > rightSignal.Delay, "전용신호 초기대기행렬");
var dedicatedOptimized = SignalAnalysis.Optimize(dedicated);
Near(dedicatedOptimized.Input.Cycle, dedicated.Cycle, 1e-9, "전용신호 최적화 주기 보존");
Check(dedicatedOptimized.Candidate.Delay < dedicatedOptimized.Original.Delay &&
    dedicatedOptimized.Input.Stages[1].For(dedicatedApproach.Direction) == SignalTurn.Right,
    "전용신호 최적화의 허용방향 유지");
var rightAlone = dedicated with
{
    Approaches = [dedicatedApproach with { Through = new(), Lanes = [new(SignalTurn.Right)] }],
    Stages = [dedicated.Stages[0] with { Permissions = [] }, dedicated.Stages[1], dedicated.Stages[2]],
};
Near(RightGroup(rightAlone).Capacity, rightSignal.Capacity, 1e-9, "직진이 없는 접근로의 전용신호 용량");
var eastbound = new SignalApproach { Direction = SignalDirection.Eastbound, Lanes = [new(SignalTurn.Through)], Through = new(300) };
var southbound = eastbound with { Direction = SignalDirection.Southbound };
SignalInput WithOtherDuringRight(SignalApproach other, SignalTurn turns) => dedicated with
{
    Approaches = [dedicatedApproach, other],
    Stages = [dedicated.Stages[0], dedicated.Stages[1] with
        { Permissions = [.. dedicated.Stages[1].Permissions, new(other.Direction, turns)] }, dedicated.Stages[2]],
};
Check(SignalAnalysis.Calculate(WithOtherDuringRight(southbound, SignalTurn.Through)).Approaches.Count == 2,
    "진출 방향이 다른 전용 우회전과 직진의 동시 운영");
var oppositeLeft = southbound with { Lanes = [new(SignalTurn.Left)], Left = new(200), Through = new() };
foreach (var invalid in new[]
{
    WithOtherDuringRight(eastbound, SignalTurn.Through),
    WithOtherDuringRight(oppositeLeft, SignalTurn.Left),
    dedicated with { Approaches = [dedicatedApproach with { DedicatedRightSignal = false }] },
    dedicated with { Approaches = [dedicatedApproach with { RightTiming = new(65, 10) }] },
    dedicated with { Approaches = [dedicatedApproach with { Lanes = [new(SignalTurn.Through | SignalTurn.Right)] }] },
    dedicated with { Stages = [dedicated.Stages[0], dedicated.Stages[1] with { Permissions = [] }, dedicated.Stages[2]] },
    dedicated with { Stages =
        [dedicated.Stages[0], dedicated.Stages[1], dedicated.Stages[2], dedicated.Stages[1] with { Green = .2, MinimumGreen = 0 }] },
})
{
    try
    {
        SignalAnalysis.Calculate(invalid);
        throw new Exception("상충·누락되거나 지원 범위를 벗어나는 우회전 전용신호 구성 허용");
    }
    catch (InvalidDataException) { }
}

if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-dedicated-right.khcm26");
    SignalFiles.Write(native, dedicated);
    SignalFiles.Write(Path.Combine(args[0], "signal-dedicated-right-oversaturated.khcm26"),
        dedicated with { Name = "우회전 전용신호 · 과포화 검증", Approaches = [dedicatedApproach with { Right = new(500) }] });
    Near(RightGroup(SignalFiles.Read(native)).Delay, rightSignal.Delay, 1e-9, "전용신호 저장 및 다시 열기");
    var official = Path.Combine(args[0], "signal-dedicated-right-import.khcs");
    var fixture = """
        [2026KHCS-SignalIntersection-v1]
        # 우회전이 허용되는 현시를 별도로 지정한 공식 규격 검증 입력
        [Intersection]
        IntersectionName|우회전 전용신호 · 공식 규격 검증
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|북향||북향|2|1|0|1|0|0|0|0|0|0|6|0|0|0|0|0|0|0|0|0|0|-1|0|1|2|2|2|0|2|0|0|1|0|0|0|0|20|0|1
        [Lanes]
        1|1|4|3|0|0|0|1|0|0|0|0|0
        1|2|6|3|0|0|0|0|1|0|0|0|0
        [Volumes]
        1|0|0|0|0|0|0|450|0|0|180|0|0
        [Phases]
        1|35|3|0|직진
        2|20|3|0|우회전
        3|36|3|0|대향 신호
        [PhaseMovements]
        1|1|0|0|1|0|0|0|
        2|1|0|0|0|1|0|0|
        [PhaseSegments]
        0|0|0|35|1:4||0
        0|1|1|3|1:2||0
        1|0|0|20|1:1||0
        1|1|1|3|1:1||0
        2|0|0|36|1:1||0
        2|1|1|3|1:1||0
        [SegmentMovements]
        *|1
        0|0|1|0|T|
        1|0|1|0|R|
        [Movements]
        1|0|T|1|450|0|1||
        1|0|R|1|180|0|2||RightTurnSignal
        """;
    File.WriteAllText(official, fixture, new UTF8Encoding(true));
    var importedDedicated = SignalFiles.Read(official);
    Check(importedDedicated.Approaches.Single().DedicatedRightSignal &&
        importedDedicated.Stages[1].For(dedicatedApproach.Direction) == SignalTurn.Right, "공식 규격의 전용신호 현시 가져오기");
    Near(RightGroup(importedDedicated).Delay, rightSignal.Delay, 1e-9, "전용신호 공식 규격 파일 재계산");
    var distinctFile = Path.Combine(args[0], "signal-dedicated-right-distinct.tmp.khcs");
    try
    {
        File.WriteAllText(distinctFile, fixture.Replace("|20|0|1", "|21|0|1"), new UTF8Encoding(true));
        var distinctDurations = SignalFiles.Read(distinctFile);
        Check(distinctDurations.Approaches.Single().KhcsRightSignalGreen == 21 && distinctDurations.Stages[1].Green == 20,
            "접근로 우회전 녹색과 현시 녹색을 각각 보존");
    }
    finally { File.Delete(distinctFile); }
}
Console.WriteLine($"제8장 우회전 전용신호 · 유효 녹색 {rightSignal.Green:F1}초 · 용량 {rightSignal.Capacity:F6} · 지체 {rightSignal.Delay:F6}초/대 · 과포화 {overloaded.Delay:F6}초/대");

var permissive = SignalExamples.PermissiveLeft();
var yieldResult = SignalAnalysis.Calculate(permissive);
var yielding = yieldResult.Approaches[0];
var yieldDetails = yielding.PermissiveLeft!;
var yieldGroup = yielding.Groups.Single(g => g.Turns == SignalTurn.Left);
Check(yieldResult.Volume == 640 && yieldGroup.Volume == 140 && yieldResult.Los == "C", "비보호 좌회전 실측 수요와 서비스수준");
Near(yieldDetails.OpposingDemand, 290, 1e-9, "비보호 좌회전 대향 보정교통량");
Near(yieldDetails.QueueClearance, 11.12931937172775, 1e-9, "편람 표 8-12 대향 대기행렬 해소시간");
Near(yieldDetails.EffectiveGreen, 15.87068062827225, 1e-9, "편람 예제 2의 비보호 이동류 유효녹색 및 베타");
Near(yieldDetails.SaturationFlow, 1133.5053380324414, 1e-9, "편람 식 8-18 대향 차두간격");
Near(yieldGroup.Capacity, 179.89501210354658, 1e-9, "편람 예제 2의 비보호 이동류 및 베타 용량");
Near(yieldGroup.Delay, 63.40503713677075, 1e-8, "베타 비보호 좌회전 지체");
Near(yieldResult.Delay, 39.24366366165256, 1e-8, "베타 평균 교차로 지체");

var samePlanOpposite = permissive.Approaches[1];
SignalApproachResult PermissiveOpposing(SignalApproach opposite) =>
    SignalAnalysis.Calculate(permissive with { Approaches = [permissive.Approaches[0], opposite] }).Approaches[0];
var twoOpposing = PermissiveOpposing(samePlanOpposite with { Lanes = [new(SignalTurn.Through), new(SignalTurn.Through)] }).PermissiveLeft!;
Check(twoOpposing.OpposingLanes == 2 && twoOpposing.CriticalGap == 4.9 && twoOpposing.QueueClearance < yieldDetails.QueueClearance,
    "대향 2차로의 임계간격 및 대기행렬");
var noOpposingFlow = PermissiveOpposing(samePlanOpposite with { Through = new() }).PermissiveLeft!;
Near(noOpposingFlow.SaturationFlow, 2200 / 1.53, 1e-9, "대향 수요 0일 때의 직진환산계수");
Near(noOpposingFlow.EffectiveGreen, 27, 1e-9, "대향 수요 0일 때의 유효녹색");
var queuedOpposing = PermissiveOpposing(samePlanOpposite with { Lanes = [new(SignalTurn.Through, Queue: 3)] }).PermissiveLeft!;
Near(queuedOpposing.QueueClearance - yieldDetails.QueueClearance, 3 * 3600d / (2200 - 290), 1e-9, "대향 초기대기행렬이 해소시간에 추가");
var blockedLeft = SignalAnalysis.Calculate(SignalExamples.PermissiveLeft(900));
Check(blockedLeft.Approaches[0].PermissiveLeft is { EffectiveGreen: 0, Capacity: 0 } &&
    blockedLeft.Approaches[0].Groups[0].Los == "FF" && double.IsPositiveInfinity(blockedLeft.Delay!.Value),
    "대향 대기행렬 미해소 시 용량 0 및 처리 불가");
var own = permissive.Approaches[0];
var revised = permissive.Stages.ToArray();
revised[1] = revised[1] with { Permissions = [new(own.Direction, SignalTurn.Left)] };
foreach (var invalid in new[]
{
    permissive with { Approaches = [own with { PermissiveLeft = false }, samePlanOpposite] },
    permissive with { Approaches = [own with { Lanes = [new(SignalTurn.Left | SignalTurn.Through)] }, samePlanOpposite] },
    permissive with { Approaches = [own], Stages = [permissive.Stages[0] with { Permissions = [permissive.Stages[0].Permissions[0]] }, permissive.Stages[1]] },
    permissive with { Stages = revised },
})
{
    try
    {
        SignalAnalysis.Calculate(invalid);
        throw new Exception("지원 범위를 벗어나는 비보호 좌회전 현시·차로 허용");
    }
    catch (InvalidDataException) { }
}
if (args.Length == 1)
{
    var nativeLeft = Path.Combine(args[0], "signal-permissive-left.khcm26");
    SignalFiles.Write(nativeLeft, permissive);
    SignalFiles.Write(Path.Combine(args[0], "signal-permissive-left-blocked.khcm26"), SignalExamples.PermissiveLeft(900));
    Near(SignalAnalysis.Calculate(SignalFiles.Read(nativeLeft)).Delay, yieldResult.Delay!.Value, 1e-9, "비보호 좌회전 저장 및 다시 열기");
    var officialLeft = Path.Combine(args[0], "signal-permissive-left-import.khcs");
    File.WriteAllText(officialLeft, """
        [2026KHCS-SignalIntersection-v1]
        # 단독 비보호 좌회전의 공식 저장 규격 검증 입력
        [Intersection]
        IntersectionName|비보호 좌회전 · 공식 규격 검증
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|서향||서향|2|1|0|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|0|1|0|-1|0|0|0|1|1|1|0
        2|동향||동향|1|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|0|0|0|0|-1|0|0|0|1|1|0|0
        [Lanes]
        1|1|2|3|0|0|1|0|0|0|0|0|0
        1|2|4|3|0|0|0|1|0|0|0|0|0
        2|1|4|3|0|0|0|1|0|0|0|0|0
        [Volumes]
        1|0|0|0|140|0|0|200|50|0|0|0|0
        2|0|0|0|0|0|0|200|50|0|0|0|0
        [Phases]
        1|27|3|0|양방향 직진 및 서향 비보호 좌회전
        2|67|3|0|교차 방향
        [PhaseMovements]
        1|1|0|1|1|0|0|0|Permissive
        1|2|0|0|1|0|0|0|
        [PhaseSegments]
        0|0|0|27|1:4;2:4||0
        0|1|1|3|1:2;2:2||0
        1|0|0|67|1:1;2:1||0
        1|1|1|3|1:1;2:1||0
        [SegmentMovements]
        *|1
        0|0|1|0|L|Permissive
        0|0|1|0|T|
        0|0|2|0|T|
        [Movements]
        1|0|L|1|140|0|1|Permissive|
        1|0|T|1|200|50|1||
        2|0|T|1|200|50|1||
        """, new UTF8Encoding(true));
    var imported = SignalFiles.Read(officialLeft);
    Check(imported.Approaches[0].PermissiveLeft, "공식 규격 비보호 통행 설정 가져오기");
    Near(SignalAnalysis.Calculate(imported).Delay, yieldResult.Delay!.Value, 1e-9, "비보호 공식 규격 재계산");
}
Console.WriteLine($"제8장 비보호 좌회전 · 대향 {yieldDetails.OpposingDemand:F1} pcph · 유효녹색 {yieldDetails.EffectiveGreen:F6}초 · 용량 {yieldGroup.Capacity:F6} · 접근지체 {yieldGroup.Delay:F6}초/대 · 베타 대조 통과");

var combinedPlan = SignalExamples.ManualCombinedLeft();
var combinedResult = SignalAnalysis.Calculate(combinedPlan);
var combinedWest = combinedResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
var combinedLeft = combinedWest.PermissiveLeft!.Combined!;
var combinedGroup = combinedWest.Groups.Single(g => g.Turns == SignalTurn.Left);
Check(combinedResult.Volume == 1500 && combinedWest.Volume == 750 && combinedGroup.Volume == 250,
    "겸용 좌회전 실측 교통량 보존");
Near(combinedLeft.Protected.AnalysisCycle, 72, 1e-9, "편람 예제 2 보호 분석주기");
Near(combinedLeft.Permissive.AnalysisCycle, 28, 1e-9, "편람 예제 2 비보호 분석주기");
Near(combinedLeft.Protected.Capacity, 340.1851851851851, 1e-9, "편람·베타 보호 용량");
Near(combinedLeft.Permissive.Capacity, 179.89501210354658, 1e-9, "편람·베타 비보호 용량");
Near(combinedLeft.Protected.Demand, 208.8, 1e-9, "편람·베타 보호 수요 배분");
Near(combinedLeft.Permissive.Demand, 81.2, 1e-9, "편람·베타 비보호 수요 배분");
Near(combinedLeft.Protected.UniformDelay, 24.76193525781453, 1e-9, "편람·베타 보호 균일지체");
Near(combinedLeft.Permissive.UniformDelay, 3.5303728147034183, 1e-9, "편람·베타 비보호 균일지체");
Near(combinedGroup.Capacity, 520.0801972887317, 1e-9, "겸용 좌회전 차로군 합산 용량");
Near(combinedGroup.Delay, 22.764021061329416, 1e-8, "베타 겸용 좌회전 평균접근지체");
Near(combinedWest.Delay, 20.9, .1, "편람 예제 2 서향 접근로 평균지체");
Near(combinedResult.Delay, 27.380715654994297, 1e-8, "공식 베타 동향·서향 부분 모델");

var westPlan = combinedPlan.Approaches.Single(a => a.CombinedLeft);
var eastPlan = combinedPlan.Approaches.Single(a => !a.CombinedLeft);
var noGapWest = SignalAnalysis.Calculate(combinedPlan with { Approaches = [westPlan, eastPlan with { Through = new(990) }] })
    .Approaches[0];
Check(noGapWest.PermissiveLeft?.Combined?.Permissive is { Capacity: 0, Demand: 0 } &&
    noGapWest.PermissiveLeft.Combined.Protected.Demand == 290 && double.IsFinite(noGapWest.Delay!.Value),
    "비보호 용량이 0일 때 보호 좌회전으로 수요 이월");
var capped = SignalAnalysis.Calculate(combinedPlan with { Approaches = [westPlan with { Left = new(900) }, eastPlan] })
    .Approaches[0].PermissiveLeft!.Combined!;
Near(capped.Permissive.Demand, capped.Permissive.Capacity, 1e-9, "비보호 배정은 용량 이내");
Near(capped.Protected.Demand + capped.Permissive.Demand, 900, 1e-9, "과포화 수요 보존");
foreach (var badCombined in new[]
{
    combinedPlan with { Stages = [combinedPlan.Stages[0], new() { Green = 5 }, combinedPlan.Stages[1], combinedPlan.Stages[2]] },
    combinedPlan with { Approaches = [westPlan with { GreenArrival = .4 }, eastPlan] },
    combinedPlan with { Approaches = [westPlan with { PermissiveLeft = true }, eastPlan] },
})
{
    try
    {
        SignalAnalysis.Calculate(badCombined);
        throw new Exception("지원 범위가 다른 겸용 좌회전 설정을 허용함");
    }
    catch (InvalidDataException) { }
}

if (args.Length == 1)
{
    var nativeCombined = Path.Combine(args[0], "signal-combined-left.khcm26");
    SignalFiles.Write(nativeCombined, combinedPlan);
    Near(SignalAnalysis.Calculate(SignalFiles.Read(nativeCombined)).Delay, combinedResult.Delay!.Value, 1e-9,
        "겸용 좌회전 저장 및 다시 열기");
    var combinedFile = Path.Combine(args[0], "signal-combined-left-import.khcs");
    File.WriteAllText(combinedFile, """
        [2026KHCS-SignalIntersection-v1]
        # 편람 예제 2 동향·서향을 공식 규격으로 구성한 검증 입력
        [Intersection]
        IntersectionName|편람 예제 2 · 보호·비보호 겸용 좌회전
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|서향||서향|3|1|1|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|0|1|20|50|1|0|2|2|1|3|1
        2|동향||동향|3|1|1|1|0|0|0|0|0|0|9|0|0|0|0|0|0|0|0|1|20|75|1|0|2|2|1|2|1
        [Lanes]
        1|1|2|3|0|0|1|0|0|0|0|0|0
        1|2|4|3|0|0|0|1|0|0|0|0|0
        1|3|6|3|0|0|0|0|1|0|0|0|0
        2|1|2|3|0|0|1|0|0|0|0|0|0
        2|2|4|3|0|0|0|1|0|0|0|0|0
        2|3|6|3|0|0|0|0|1|0|0|0|0
        [Volumes]
        1|0|0|0|200|50|0|200|50|0|200|50|0
        2|0|0|0|200|50|0|200|50|0|200|50|0
        [Phases]
        1|17|3|0|선행 보호 좌회전
        2|27|3|0|양방향 직진 및 서향 비보호 좌회전
        3|47|3|0|교차 방향
        [PhaseMovements]
        1|1|0|1|0|0|0|0|Protected
        1|2|0|1|0|0|0|0|Protected
        2|1|0|1|1|1|0|0|Permissive
        2|2|0|0|1|1|0|0|
        [PhaseSegments]
        0|0|0|17|1:8;2:8||0
        0|1|1|3|1:2;2:2||0
        1|0|0|27|1:4;2:4||0
        1|1|1|3|1:2;2:2||0
        2|0|0|20|1:1;2:1|1|0
        2|1|0|5|1:1;2:1||0
        2|2|0|20|1:1;2:1|2|0
        2|3|0|2|1:1;2:1||0
        2|4|1|3|1:1;2:1||0
        [SegmentMovements]
        *|1
        0|0|1|0|L|Protected
        0|0|2|0|L|Protected
        1|0|1|0|L|Permissive
        1|0|1|0|T|
        1|0|2|0|T|
        [Movements]
        1|0|L|1|200|50|1|ProtectedPermissive|
        1|0|T|1|200|50|2||
        1|0|R|1|200|50|0||RTOR
        2|0|L|1|200|50|1|Protected|
        2|0|T|1|200|50|2||
        2|0|R|1|200|50|0||RTOR
        """, new UTF8Encoding(true));
    var imported = SignalFiles.Read(combinedFile);
    Check(imported.Approaches.Single(a => a.Direction == SignalDirection.Westbound).CombinedLeft,
        "공식 규격 겸용 좌회전의 두 이동류 가져오기");
    Near(SignalAnalysis.Calculate(imported).Delay, combinedResult.Delay!.Value, 1e-9, "공식 파일 겸용 좌회전 재계산");
}
Console.WriteLine($"제8장 예제 2 서향 겸용 좌회전 · 용량 {combinedGroup.Capacity:F6} · 지체 {combinedGroup.Delay:F6} · 서향 {combinedWest.Delay:F6} · 동서향 {combinedResult.Delay:F6}");
var fullCombinedInput = SignalExamples.ManualCombinedLeft(true);
var fullCombined = SignalAnalysis.Calculate(fullCombinedInput);
Check(fullCombined.Approaches.Count == 4 && fullCombined.Volume == 3760 && fullCombined.Los == "C",
    "편람 예제 2 네갈래 교차로 실측 교통량 및 서비스수준");
Near(fullCombined.Delay, 30.4, .12, "편람 예제 2 네갈래 교차로 평균지체");
Near(fullCombined.Delay, 30.398352770593643, 1e-8, "편람 예제 2 네갈래 교차로 베타 평균지체");
if (args.Length == 1)
    SignalFiles.Write(Path.Combine(args[0], "signal-combined-left-full.khcm26"), fullCombinedInput);
Console.WriteLine($"제8장 예제 2 네갈래 교차로 · {fullCombined.Volume}대/시 · {fullCombined.Delay:F6}초/대 · {fullCombined.Los}");

var manualExampleFiles = Directory.CreateTempSubdirectory("khcm26-chapter8-examples-");
try
{
    var examples = new List<(string File, SignalInput Input, SignalResult Expected)>
    {
        ("example-1.khcs", fourLeg, fullSignal), ("example-2.khcs", fullCombinedInput, fullCombined),
    };
    foreach (var improved in new[] { false, true })
    {
        // Example 3 changes the northbound approach in Example 2, where its pedestrian green starts at second 20.
        var northCase = SignalExamples.ManualMixedLanes(improved);
        var changedNorth = northCase.Approaches.Single();
        var scenario = fullCombinedInput with
        {
            Name = northCase.Name,
            Approaches = fullCombinedInput.Approaches.Select(approach => approach.Direction == changedNorth.Direction
                ? changedNorth with { RightTiming = changedNorth.RightTiming! with { PedestrianGreenStart = approach.RightTiming!.PedestrianGreenStart } }
                : approach).ToArray(),
        };
        var calculated = SignalAnalysis.Calculate(scenario);
        var northResult = calculated.Approaches.Single(approach => approach.Direction == changedNorth.Direction);
        Check(calculated.Volume == 4212 && calculated.Los == "C", "예제 3 예제 2 신호조건과 교통량을 결합한 전체 교차로");
        Near(northResult.Delay, improved ? 38.1 : 71.1, .05, "예제 3 전체 파일의 북향 지체");
        Near(calculated.Delay, improved ? 32.63324804131465 : 44.94933286700457, 1e-8, "예제 3 전체 교차로 지체");
        Near(SignalAnalysis.Calculate(SignalExamples.ManualExample3(improved)).Delay, calculated.Delay!.Value, 1e-12, "화면 편람 예제 3 목록과 같은 입력");
        examples.Add((improved ? "improved.khcs" : "existing.khcs", scenario, calculated));
    }

    var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "SignalManualExamples");
    var betaSummary = File.ReadLines(Path.Combine(fixtures, "beta-summary.csv")).Skip(1)
        .Select(line => line.Split(',')).ToDictionary(row => row[0]);
    foreach (var (file, input, expected) in examples)
    {
        var project = Path.Combine(manualExampleFiles.FullName, "manual.khcm26");
        var exchange = Path.ChangeExtension(project, "khcs");
        SignalFiles.Write(project, input);
        var restored = SignalFiles.Read(project);
        SignalFiles.WriteOfficial(exchange, restored);
        var restoredExchange = SignalFiles.Read(exchange);
        foreach (var reopened in new[] { restored, restoredExchange })
        {
            var actual = SignalAnalysis.Calculate(reopened);
            Check(actual.Los == expected.Los && actual.Volume == expected.Volume, input.Name + " 교통량·서비스수준 유지");
            Near(actual.Cycle, expected.Cycle, 1e-9, input.Name + " 주기 보존");
            Near(actual.Delay, expected.Delay!.Value, 1e-9, input.Name + " 저장·재열기 후 편람 지체");
            foreach (var approach in expected.Approaches)
            {
                var restoredApproach = actual.Approaches.Single(item => item.Direction == approach.Direction);
                Near(restoredApproach.Delay, approach.Delay!.Value, 1e-9, input.Name + " 접근로 지체 보존");
                Near(restoredApproach.Capacity, approach.Capacity, 1e-9, input.Name + " 접근로 용량 보존");
            }
        }
        var reference = betaSummary[file];
        foreach (var exampleBetaInput in new[] { restoredExchange, SignalFiles.Read(Path.Combine(fixtures, "beta", file)) })
        {
            var beta = SignalAnalysis.CalculateKhcsBetaComparison(exampleBetaInput);
            Check(beta.Los == reference[3], input.Name + " KHCS 서비스수준");
            Near(beta.Cycle, double.Parse(reference[1], System.Globalization.CultureInfo.InvariantCulture), 1e-9, input.Name + " KHCS 주기");
            Near(beta.Delay, double.Parse(reference[2], System.Globalization.CultureInfo.InvariantCulture), 1e-9, input.Name + " KHCS 지체");
            Near(beta.Approaches.Sum(approach => approach.Demand), double.Parse(reference[4], System.Globalization.CultureInfo.InvariantCulture),
                1e-9, input.Name + " KHCS 보정교통량");
        }
    }
}
finally { manualExampleFiles.Delete(true); }
Console.WriteLine("제8장 편람 예제 1~3 전체 교차로 · 자체·KHCS 파일 왕복 및 편람 계산 검증");

var laggingPlan = SignalExamples.LaggingCombinedLeft();
var laggingResult = SignalAnalysis.Calculate(laggingPlan);
var laggingWest = laggingResult.Approaches.Single(a => a.Direction == SignalDirection.Westbound);
var laggingPair = laggingWest.PermissiveLeft!.Combined!;
Check(!laggingPair.ProtectedLeads, "순서 판정 · 후행 보호");
Near(laggingPair.Permissive.AnalysisCycle, 78, 1e-9, "표 8D-1 후행 보호 시 비보호 주기");
Near(laggingPair.Protected.AnalysisCycle, 22, 1e-9, "표 8D-1 후행 보호 주기");
Near(laggingPair.Protected.Demand, 30.8, 1e-9, "후행 보호 교통량");
Near(laggingPair.Permissive.Demand, 109.2, 1e-9, "비보호 교통량");
Near(laggingPair.Capacity, 520.0801972887317, 1e-9, "후행 보호·비보호 베타 용량");
Near(laggingPair.Protected.UniformDelay, .6855232331120659, 1e-9, "표 8D-3 후행 보호 균일지체");
Near(laggingPair.Permissive.UniformDelay, 28.23072024241819, 1e-9, "표 8D-3 비보호 균일지체");
Near(laggingResult.Delay, 39.167365255767706, 1e-8, "후행 보호 베타 교차로 지체");
var laggedOverflowInput = SignalExamples.LaggingCombinedLeft(750);
var laggedOverflow = SignalAnalysis.Calculate(laggedOverflowInput).Approaches.Single(a => a.PermissiveLeft is not null);
var laggedMovements = laggedOverflow.PermissiveLeft!.Combined!;
Near(laggedMovements.Permissive.Demand, 179.89501210354658, 1e-9, "초과 비보호 수요는 용량까지 처리");
Near(laggedMovements.Protected.Demand, 570.1049878964534, 1e-9, "초과 수요의 보호 현시 이월");
Near(laggedMovements.Protected.AnalysisCycle, 76.01399838619379, 1e-9, "표 8D-4 후행 보호 보정주기");
Near(laggedMovements.Permissive.UniformDelay, 58.07165887896077, 1e-9, "표 8D-4 비보호 초과 시 균일지체");
Near(laggedMovements.Protected.UniformDelay, 29.656999193096894, 1e-9, "표 8D-4 보호 이월 균일지체");
Near(laggedOverflow.Groups.Single(g => g.Turns == SignalTurn.Left).Delay, 237.98663799195364, 1e-8, "표 8D-4 초과 수요 차로군 지체");
Near(capped.Protected.AnalysisCycle, 80.01166532182815, 1e-9, "선행 보호에서도 비보호 용량 초과 시 보호 주기 보정");

var wrappedLag = SignalAnalysis.Calculate(laggingPlan with { Stages = [laggingPlan.Stages[1], laggingPlan.Stages[2], laggingPlan.Stages[0]] });
Near(wrappedLag.Delay, laggingResult.Delay!.Value, 1e-9, "주기 경계를 넘는 후행 보호의 계산");
var twoStageLag = SignalAnalysis.Calculate(laggingPlan with { Stages = laggingPlan.Stages.Take(2).ToArray() });
Check(twoStageLag.Approaches.Single(a => a.PermissiveLeft is not null).PermissiveLeft?.Combined?.ProtectedLeads == false,
    "두 현시에서는 입력 순서로 후행 보호 판정");

if (args.Length == 1)
{
    var nativeLag = Path.Combine(args[0], "signal-lagging-left.khcm26");
    SignalFiles.Write(nativeLag, laggingPlan);
    SignalFiles.Write(Path.Combine(args[0], "signal-lagging-left-overflow.khcm26"), laggedOverflowInput);
    Near(SignalAnalysis.Calculate(SignalFiles.Read(nativeLag)).Delay, laggingResult.Delay!.Value, 1e-9, "후행 보호 저장 후 재열기");
    var officialLag = Path.Combine(args[0], "signal-lagging-left-import.khcs");
    File.WriteAllText(officialLag, """
        [2026KHCS-SignalIntersection-v1]
        # 부록 D 후행 보호의 공식 규격 검증 입력
        [Intersection]
        IntersectionName|후행 보호·비보호 겸용 좌회전
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|서향||서향|2|1|0|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|0|1|0|-1|0|0|0|2|1|3|0
        2|동향||동향|2|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|0|0|1|0|-1|0|0|0|2|1|2|0
        [Lanes]
        1|1|2|3|0|0|1|0|0|0|0|0|0
        1|2|4|3|0|0|0|1|0|0|0|0|0
        2|1|2|3|0|0|1|0|0|0|0|0|0
        2|2|4|3|0|0|0|1|0|0|0|0|0
        [Volumes]
        1|0|0|0|140|0|0|200|50|0|0|0|0
        2|0|0|0|200|50|0|200|50|0|0|0|0
        [Phases]
        1|27|3|0|양방향 직진 및 서향 비보호 좌회전
        2|17|3|0|후행 보호 좌회전
        3|47|3|0|교차 방향
        [PhaseMovements]
        1|1|0|1|1|0|0|0|Permissive
        1|2|0|0|1|0|0|0|
        2|1|0|1|0|0|0|0|Protected
        2|2|0|1|0|0|0|0|Protected
        [PhaseSegments]
        0|0|0|27|1:4;2:4||0
        0|1|1|3|1:2;2:2||0
        1|0|0|17|1:8;2:8||0
        1|1|1|3|1:2;2:2||0
        2|0|0|47|1:1;2:1||0
        2|1|1|3|1:1;2:1||0
        [SegmentMovements]
        *|1
        0|0|1|0|L|Permissive
        0|0|1|0|T|
        0|0|2|0|T|
        1|0|1|0|L|Protected
        1|0|2|0|L|Protected
        [Movements]
        1|0|L|1|140|0|2|ProtectedPermissive|
        1|0|T|1|200|50|1||
        2|0|L|1|200|50|2|Protected|
        2|0|T|1|200|50|1||
        """, new UTF8Encoding(true));
    Near(SignalAnalysis.Calculate(SignalFiles.Read(officialLag)).Delay, laggingResult.Delay!.Value, 1e-9, "공식 후행 보호 규격 재계산");
}
Console.WriteLine($"제8장 부록 D · 후행 보호 용량 {laggingPair.Capacity:F6} · 좌회전 지체 {laggingWest.Groups.Single(g => g.Turns == SignalTurn.Left).Delay:F6} · 초과 좌회전 지체 {laggedOverflow.Groups.Single(g => g.Turns == SignalTurn.Left).Delay:F6}");

var uTurnPlan = SignalExamples.SharedUTurn();
var uTurnResult = SignalAnalysis.Calculate(uTurnPlan);
var uTurnGroup = uTurnResult.Approaches.Single().Groups.Single(g => g.Turns.HasFlag(SignalTurn.UTurn));
Check(uTurnResult.Volume == 545 && uTurnGroup.Volume == 245 &&
    uTurnGroup.Lanes.SequenceEqual(new[] { 1 }), "유·좌 관측 교통량 및 차로군 보존");
Near(uTurnGroup.Demand, 273, 1e-9, "유턴·좌회전 중차량 환산");
Near(uTurnGroup.Green, 16.7, 1e-9, "유·좌 보호녹색 공유");
Near(uTurnGroup.Capacity, 306.1666666666667, 1e-9, "유·좌 편람식 및 베타 차로군 용량");
Near(uTurnGroup.UniformDelay, 40.76468169194616, 1e-9, "유·좌 베타 균일지체");
Near(uTurnGroup.Delay, 62.98704975839932, 1e-8, "유·좌 베타 평균접근지체");
Near(uTurnResult.Delay, 47.214468770646356, 1e-8, "유·좌 베타 교차로 지체");
var uTurnApproach = uTurnPlan.Approaches.Single();
var noUFlow = SignalAnalysis.Calculate(uTurnPlan with { Approaches = [uTurnApproach with { UTurn = new() }] });
Near(noUFlow.Approaches[0].Groups[0].Capacity, 2200 / 1.08 * 16.7 / 100, 1e-9, "유턴 수요가 없으면 보호 좌회전 용량");
foreach (var invalidU in new[]
{
    uTurnApproach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.Through)] },
    uTurnApproach with { Lanes = [new(SignalTurn.Through), .. uTurnApproach.Lanes.Take(1)] },
    uTurnApproach with { CombinedLeft = true },
    uTurnApproach with { UTurn = new(-1) },
})
{
    try
    {
        SignalAnalysis.Calculate(uTurnPlan with { Approaches = [invalidU] });
        throw new Exception("지원 범위 밖 유턴 조건을 허용함");
    }
    catch (InvalidDataException) { }
}
if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-shared-uturn.khcm26");
    SignalFiles.Write(native, uTurnPlan);
    Near(SignalAnalysis.Calculate(SignalFiles.Read(native)).Delay, uTurnResult.Delay!.Value, 1e-9, "유·좌 저장 및 다시 열기");
    var official = Path.Combine(args[0], "signal-shared-uturn-import.khcs");
    File.WriteAllText(official, """
        [2026KHCS-SignalIntersection-v1]
        # 보호 좌회전 녹색에서만 유턴하는 공용차로 검증 입력
        [Intersection]
        IntersectionName|유·좌 공용차로 · 공식 규격 검증
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|동향||동향|2|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|2|1|1|0|-1|0|0|0|2|1|2|0
        [Lanes]
        1|1|1|3|0|1|1|0|0|0|0|0|0
        1|2|4|3|0|0|0|1|0|0|0|0|0
        [Volumes]
        1|60|10|0|150|25|0|250|50|0|0|0|0
        [Phases]
        1|17|3|0|보호 좌회전 및 유턴
        2|27|3|0|직진
        3|47|3|0|대향 신호
        [PhaseMovements]
        1|1|1|1|0|0|0|0|Protected
        2|1|0|0|1|0|0|0|
        [PhaseSegments]
        0|0|0|17|1:8||0
        0|1|1|3|1:2||0
        1|0|0|27|1:4||0
        1|1|1|3|1:2||0
        2|0|0|47|1:1||0
        2|1|1|3|1:1||0
        [SegmentMovements]
        *|1
        0|0|1|0|L|Protected
        0|0|1|0|U|
        1|0|1|0|T|
        [Movements]
        1|0|U|1|60|10|1||
        1|0|L|1|150|25|1|Protected|
        1|0|T|1|250|50|2||
        """, new UTF8Encoding(true));
    var imported = SignalFiles.Read(official);
    Check(imported.Approaches[0].UTurn == new SignalVolume(60, 10), "공식 규격의 유턴 수요를 불러옴");
    Near(SignalAnalysis.Calculate(imported).Delay, uTurnResult.Delay!.Value, 1e-9, "공식 유·좌 입력의 재계산");
}
Console.WriteLine($"제8장 유·좌 공용차로 · 용량 {uTurnGroup.Capacity:F6} · 평균접근지체 {uTurnGroup.Delay:F6} · 베타 대조 통과");
var mergingRight = new SignalApproach
{
    Direction = SignalDirection.Southbound, Lanes = [new(SignalTurn.Right)], Right = new(10), DedicatedRightSignal = true,
};
try
{
    SignalAnalysis.Calculate(uTurnPlan with
    {
        Approaches = [uTurnApproach, mergingRight],
        Stages = [uTurnPlan.Stages[0] with
            { Permissions = [.. uTurnPlan.Stages[0].Permissions, new(mergingRight.Direction, SignalTurn.Right)] },
            .. uTurnPlan.Stages.Skip(1)],
    });
    throw new Exception("유턴과 전용 우회전이 같은 진출 방향을 쓰는 현시를 허용함");
}
catch (InvalidDataException error) when (error.Message.Contains("진출 방향", StringComparison.Ordinal)) { }

var exclusiveUPlan = SignalExamples.ExclusiveUTurn();
var exclusiveUApproach = exclusiveUPlan.Approaches.Single();
var exclusiveUResult = SignalAnalysis.Calculate(exclusiveUPlan);
SignalLaneGroup ExclusiveU(SignalResult signalResult) =>
    signalResult.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.UTurn);
SignalResult AnalyzeExclusiveU(SignalApproach approach) =>
    SignalAnalysis.Calculate(exclusiveUPlan with { Approaches = [approach] });
var exclusiveU = ExclusiveU(exclusiveUResult);
var separateLeft = exclusiveUResult.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Left);
Check(exclusiveUResult.Volume == 545 && exclusiveU.Volume == 70 && exclusiveU.Lanes.SequenceEqual(new[] { 1 }) &&
    separateLeft.Volume == 175 && separateLeft.Lanes.SequenceEqual(new[] { 2 }), "유턴과 좌회전 전용차로의 실측 교통량 분리");
Near(exclusiveU.Demand, 78, 1e-9, "유턴 전용 보정교통량");
Near(exclusiveU.Green, 16.7, 1e-9, "유턴 전용 보호 좌회전 유효녹색");
Near(exclusiveU.Capacity, 244.93333333333328, 1e-9, "유턴 전용 베타 용량");
Near(separateLeft.Capacity, 349.9047619047618, 1e-9, "분리된 좌회전의 차로 위치별 환산 용량");
Near(exclusiveU.Delay, 36.643202112337974, 1e-9, "유턴 전용 베타 평균접근지체");
Near(exclusiveUResult.Delay, 38.08273655089966, 1e-8, "유턴 전용 베타 교차로 지체");
var saturatedU = AnalyzeExclusiveU(exclusiveUApproach with { UTurn = new(400, 10) });
Near(ExclusiveU(saturatedU).IncrementalDelay, 317.96407185628766, 1e-8, "유턴 전용 베타 과포화 증분지체");
Near(saturatedU.Delay, 178.26172478777664, 1e-8, "유턴 과포화 시 베타 교차로 지체");
var queuedU = AnalyzeExclusiveU(exclusiveUApproach with
{
    Lanes = [exclusiveUApproach.Lanes[0] with { Queue = 20 }, .. exclusiveUApproach.Lanes.Skip(1)],
});
Near(ExclusiveU(queuedU).Delay, 109.47973611597513, 1e-8, "유턴 전용 베타 초기 대기행렬 지체");
Near(queuedU.Delay, 47.350680518736034, 1e-8, "유턴 초기 대기행렬 베타 교차로 지체");
var coordinatedU = AnalyzeExclusiveU(exclusiveUApproach with { GreenArrival = .6 });
Near(ExclusiveU(coordinatedU).Delay, exclusiveU.Delay, 1e-9, "유턴 전용차로 지체는 직진 연동의 영향을 받지 않음");
foreach (var invalid in new[]
{
    exclusiveUApproach with { Lanes = [new(SignalTurn.UTurn), new(SignalTurn.Through)] },
    exclusiveUApproach with { Lanes = [new(SignalTurn.Left), new(SignalTurn.UTurn), new(SignalTurn.Through)] },
    exclusiveUApproach with { Lanes = [new(SignalTurn.UTurn), new(SignalTurn.UTurn), .. exclusiveUApproach.Lanes.Skip(1)] },
})
{
    try
    {
        AnalyzeExclusiveU(invalid);
        throw new Exception("지원 범위 밖 유턴 전용차로 배치를 허용함");
    }
    catch (InvalidDataException) { }
}
if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-exclusive-uturn.khcm26");
    SignalFiles.Write(native, exclusiveUPlan);
    var official = Path.Combine(args[0], "signal-exclusive-uturn-import.khcs");
    var spec = File.ReadAllText(Path.Combine(args[0], "signal-shared-uturn-import.khcs")).ReplaceLineEndings("\n")
        .Replace("공용차로 검증 입력", "전용차로 검증 입력")
        .Replace("유·좌 공용차로 · 공식 규격 검증", "유턴 전용차로 · 공식 규격 검증")
        .Replace("동향|2|1|0|1", "동향|3|1|0|1")
        .Replace("1|1|1|3|0|1|1|0|0|0|0|0|0\n1|2|4|3|0|0|0|1|0|0|0|0|0",
            "1|1|0|3|0|1|0|0|0|0|0|0|0\n1|2|2|3|0|0|1|0|0|0|0|0|0\n1|3|4|3|0|0|0|1|0|0|0|0|0");
    File.WriteAllText(official, spec, new UTF8Encoding(true));
    foreach (var file in new[] { native, official })
    {
        var reopened = SignalFiles.Read(file);
        Check(reopened.Approaches[0].Lanes.SequenceEqual(exclusiveUApproach.Lanes) &&
            reopened.Approaches[0].UTurn == exclusiveUApproach.UTurn, "유턴 전용차로와 유턴 교통량 다시 열기");
        Near(SignalAnalysis.Calculate(reopened).Delay, exclusiveUResult.Delay!.Value, 1e-9, "유턴 전용 파일 재계산");
    }
}
Console.WriteLine($"제8장 부록 C · 유턴 전용차로 용량 {exclusiveU.Capacity:F6} · 평균접근지체 {exclusiveU.Delay:F6} · 과포화 {ExclusiveU(saturatedU).Delay:F6} · 초기대기 {ExclusiveU(queuedU).Delay:F6} · 베타 대조 통과");

var pedestrianUPlan = SignalExamples.PedestrianUTurn();
var pedestrianUApproach = pedestrianUPlan.Approaches.Single();
SignalResult AnalyzePedestrianU(SignalApproach approach) =>
    SignalAnalysis.Calculate(pedestrianUPlan with { Approaches = [approach] });
var pedestrianUResult = AnalyzePedestrianU(pedestrianUApproach);
var pedestrianU = ExclusiveU(pedestrianUResult);
Check(pedestrianUResult.Volume == 545 && pedestrianU.Volume == 70 && pedestrianU.UTurnMovements?.Count == 2,
    "보행녹색과 보호 좌회전 유턴을 같은 차량 수요에서 나눠 계산");
Near(pedestrianU.Capacity, 607.2, 1e-9, "유턴 전용차로 보행·좌회전 베타 합산 용량");
Near(pedestrianU.Delay, 9.236092174747961, 1e-9, "유턴 전용차로 보행·좌회전 베타 접근지체");
// Aggregate delay uses the Appendix C lane capacity (607.2); beta retains 978.2667 in its group calculation.
Near(pedestrianUResult.Delay, 34.93162691846702, 1e-8, "편람 유턴 합산 용량을 적용한 교차로 지체");
var pedestrianWindows = pedestrianU.UTurnMovements!;
Near(pedestrianWindows[0].AnalysisCycle, 58, 1e-9, "보행녹색 유턴 분석주기");
Near(pedestrianWindows[0].Capacity, 362.26666666666665, 1e-9, "보행녹색 유턴 베타 용량");
Near(pedestrianWindows[0].Demand, 45.24, 1e-9, "보행녹색 유턴 베타 수요 배정");
Near(pedestrianWindows[1].UniformDelay, 8.048133415632218, 1e-9, "보호 좌회전 녹색 유턴 베타 균일지체");
var shortPedestrianGreen = pedestrianUApproach with { UTurnTiming = new(50, 10) };
Near(ExclusiveU(AnalyzePedestrianU(shortPedestrianGreen)).Delay, 14.432443590974554, 1e-9,
    "보행녹색의 서비스 비율이 낮은 경우 베타 지체");
Near(ExclusiveU(AnalyzePedestrianU(shortPedestrianGreen with { UTurn = new(480, 10) })).Delay, 155.13699315167014, 1e-8,
    "보행녹색의 서비스 비율이 낮고 과포화인 경우 베타 지체");
var congestedPedestrianU = AnalyzePedestrianU(pedestrianUApproach with { UTurn = new(660, 10) });
Near(ExclusiveU(congestedPedestrianU).Delay, 70.61239112945539, 1e-8, "두 녹색 과포화 유턴 베타 지체");
Near(ExclusiveU(congestedPedestrianU).UTurnMovements![0].Demand, 433.0666666666666, 1e-8, "초과 유턴 교통량을 후행 녹색에 배정");
var queuedPedestrianU = AnalyzePedestrianU(pedestrianUApproach with
{
    Lanes = [pedestrianUApproach.Lanes[0] with { Queue = 20 }, .. pedestrianUApproach.Lanes.Skip(1)],
});
Near(ExclusiveU(queuedPedestrianU).Delay, 19.06563796078865, 1e-8, "두 녹색 초기 대기열의 베타 지체");
var onlyPedestrianU = ExclusiveU(AnalyzePedestrianU(pedestrianUApproach with { UTurnTiming = new(50, 25, false) }));
Near(onlyPedestrianU.Capacity, 362.26666666666665, 1e-9, "보행녹색 단독 유턴 베타 용량");
Near(onlyPedestrianU.Delay, .5 * 100 * Math.Pow(1 - .247, 2) / (1 - 78 / onlyPedestrianU.Capacity * .247),
    1e-9, "보행녹색 단독 유턴은 한 주기를 적용한 균일지체");
Check(onlyPedestrianU.UTurnMovements?.Count == 1, "보행녹색 단독 허용");
try
{
    AnalyzePedestrianU(pedestrianUApproach with { UTurnTiming = new(40, 25) });
    throw new Exception("차량 녹색과 겹친 보행녹색 유턴을 허용함");
}
catch (InvalidDataException error) when (error.Message.Contains("적색 구간", StringComparison.Ordinal)) { }
if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-pedestrian-uturn.khcm26");
    SignalFiles.Write(native, pedestrianUPlan);
    var officialSource = File.ReadAllLines(Path.Combine(args[0], "signal-exclusive-uturn-import.khcs"));
    var approachIndex = Array.IndexOf(officialSource, "[Approaches]") + 1;
    var fields = officialSource[approachIndex].Split('|');
    fields[6] = "1";
    fields[21] = "1";
    fields[24] = "25";
    fields[25] = "50";
    fields[26] = "1";
    officialSource[approachIndex] = string.Join('|', fields);
    var official = Path.Combine(args[0], "signal-pedestrian-uturn-import.khcs");
    var spec = string.Join("\n", officialSource).Replace("유턴 전용차로 · 공식 규격 검증", "보행녹색 유턴 전용차로 · 공식 규격 검증")
        .Replace("2|0|0|47|1:1||0\n2|1|1|3|1:1||0", "2|0|0|25|1:1|1|0\n2|1|0|22|1:1||0\n2|2|1|3|1:1||0");
    File.WriteAllText(official, spec, new UTF8Encoding(true));
    fields[21] = "4";
    var pedestrianOnlySpec = spec.Replace(officialSource[approachIndex], string.Join('|', fields))
        .Replace("1|1|1|1|0|0|0|0|Protected", "1|1|0|1|0|0|0|0|Protected")
        .Replace("\n0|0|1|0|U|", "");
    var pedestrianOnlyFile = Path.Combine(args[0], "signal-pedestrian-only-uturn-import.khcs");
    File.WriteAllText(pedestrianOnlyFile, pedestrianOnlySpec, new UTF8Encoding(true));
    Near(ExclusiveU(SignalAnalysis.Calculate(SignalFiles.Read(pedestrianOnlyFile))).Delay, onlyPedestrianU.Delay, 1e-9,
        "보행녹색 단독 유턴 공식 규격 재계산");
    foreach (var file in new[] { native, official })
    {
        var imported = SignalFiles.Read(file);
        Check(imported.Approaches[0].UTurnTiming == new SignalUTurnTiming(50, 25), "보행녹색 유턴 운영 파일 호환");
        Near(SignalAnalysis.Calculate(imported).Delay, pedestrianUResult.Delay!.Value, 1e-9, "보행녹색 유턴 파일 재계산");
    }
}
Console.WriteLine($"제8장 부록 C · 두 녹색 유턴 용량 {pedestrianU.Capacity:F6} · 지체 {pedestrianU.Delay:F6} · 과포화 {ExclusiveU(congestedPedestrianU).Delay:F6} · 초기대기 {ExclusiveU(queuedPedestrianU).Delay:F6} · 단독 보행녹색 {onlyPedestrianU.Delay:F6}");

var sharedPedestrianPlan = SignalExamples.SharedPedestrianUTurn();
var sharedPedestrianApproach = sharedPedestrianPlan.Approaches.Single();
SignalResult AnalyzeSharedPedestrianU(SignalApproach approach) =>
    SignalAnalysis.Calculate(sharedPedestrianPlan with { Approaches = [approach] });
SignalLaneGroup SharedPedestrianGroup(SignalResult result) =>
    result.Approaches[0].Groups.Single(g => g.Turns == (SignalTurn.UTurn | SignalTurn.Left));

// Use the beta Appendix C function with conserved left-turn demand and the manual saturation flows.
var blockedSharedResult = AnalyzeSharedPedestrianU(sharedPedestrianApproach);
var blockedShared = SharedPedestrianGroup(blockedSharedResult);
var blockedSharedDetails = blockedShared.SharedUTurn!;
Check(blockedSharedResult.Volume == 545 && blockedShared.Volume == 245 && blockedShared.UTurnMovements?.Count == 3,
    "유·좌 실측 교통량은 신호별 배정 후에도 유지");
Near(blockedSharedDetails.LeftStorage, 1, 1e-9, "정지선에서 허용구간 끝까지 14m일 때 대기공간");
Check(blockedSharedDetails.LimitingFactor == "좌회전 대기행렬", "표 8C-13 조건 3");
Near(blockedShared.UTurnMovements![0].Demand, 28.8, 1e-9, "좌회전 대기행렬이 제한한 보행녹색 유턴 수요");
Near(blockedSharedDetails.UTurn.Capacity, 92.35864978902954, 1e-9, "공용차로 유턴 베타 방향별 용량");
Near(blockedSharedDetails.Left.Capacity, 251.90928270042193, 1e-9, "공용차로 좌회전 베타 방향별 용량");
Near(blockedSharedDetails.UTurn.Delay, 30.006796151922828, 1e-8, "공용차로 유턴 베타 지체");
Near(blockedSharedDetails.Left.Delay, 48.6228695047798, 1e-8, "공용차로 좌회전 베타 지체");

var queuedShared = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with
{
    Lanes = [sharedPedestrianApproach.Lanes[0] with { Queue = 12 }, sharedPedestrianApproach.Lanes[1]],
}));
Near(queuedShared.SharedUTurn!.UTurn.Delay, 80.10620954562359, 1e-8, "초기 대기행렬이 있는 공용차로 유턴 베타 접근지체");
Near(queuedShared.SharedUTurn.Left.Delay, 86.18408388352536, 1e-8, "초기 대기행렬이 있는 공용차로 좌회전 베타 접근지체");

var arrivalsLimited = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with { UTurnTiming = new(50, 25, ZoneMetres: 35) }));
Check(arrivalsLimited.SharedUTurn!.LimitingFactor == "보행녹색 종료까지 도착한 수요", "표 8C-9 조건 1");
Near(arrivalsLimited.UTurnMovements![0].Demand, 45.24, 1e-9, "도착 수요가 제한한 보행녹색 유턴 교통량");
Near(arrivalsLimited.SharedUTurn.UTurn.Delay, 19.53644447365842, 1e-8, "도착 수요가 제한한 공용차로 유턴 베타 접근지체");
Near(arrivalsLimited.SharedUTurn.Left.Delay, 46.59818251753329, 1e-8, "도착 수요가 제한한 공용차로 좌회전 베타 접근지체");
Check(arrivalsLimited.SharedUTurn.Left.Demand == 195, "차로군과 방향별 결과에 좌회전 보정교통량 보존");

var greenLimited = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with
{
    UTurn = new(800, 10), UTurnTiming = new(50, 25, ZoneMetres: 70),
}));
Check(greenLimited.SharedUTurn!.LimitingFactor == "보행녹색 중 통과 용량", "표 8C-11 조건 2");
Near(greenLimited.UTurnMovements![0].Demand, 362.26666666666665, 1e-9, "녹색 통과 용량이 제한한 보행녹색 유턴 교통량");
Near(greenLimited.SharedUTurn.UTurn.Delay, 297.129793091943, 1e-8, "과포화 공용차로 유턴 베타 접근지체");
Near(greenLimited.SharedUTurn.Left.Delay, 311.3667781394579, 1e-8, "과포화 공용차로 좌회전 베타 접근지체");

var noSharedLeft = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with { Left = new() }));
Near(noSharedLeft.Capacity, 607.2, 1e-9, "좌회전 수요 0이면 유턴 단독 통과 용량");
Near(noSharedLeft.Delay, pedestrianU.Delay, 1e-9, "좌회전 수요 0이면 유턴 단독 지체");
var noSharedU = SharedPedestrianGroup(AnalyzeSharedPedestrianU(sharedPedestrianApproach with { UTurn = new() }));
Near(noSharedU.Capacity, 2200 / 1.08 * .167, 1e-9, "유턴 수요 0이면 좌회전 용량");
Check(double.IsFinite(noSharedU.Delay), "유턴 수요 0에서 지체 유한");
if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-shared-pedestrian-uturn.khcm26");
    SignalFiles.Write(native, sharedPedestrianPlan);
    var lines = File.ReadAllLines(Path.Combine(args[0], "signal-pedestrian-uturn-import.khcs")).ToList();
    var approachIndex = lines.IndexOf("[Approaches]") + 1;
    var original = lines[approachIndex].Split('|');
    var fields = new string[38];
    original.CopyTo(fields, 0);
    fields[4] = "2";
    fields[33] = "0";
    fields[36] = "0";
    fields[37] = "14";
    lines[approachIndex] = string.Join('|', fields);
    var laneIndex = lines.IndexOf("[Lanes]") + 1;
    lines[laneIndex] = "1|1|1|3|0|1|1|0|0|0|0|0|0";
    lines[laneIndex + 1] = "1|2|4|3|0|0|0|1|0|0|0|0|0";
    lines.RemoveAt(laneIndex + 2);
    var official = Path.Combine(args[0], "signal-shared-pedestrian-uturn-import.khcs");
    File.WriteAllText(official, string.Join("\n", lines).Replace("보행녹색 유턴 전용차로 · 공식 규격 검증",
        "유·좌 공용차로 보행녹색 유턴 · 공식 규격 검증"), new UTF8Encoding(true));
    foreach (var file in new[] { native, official })
    {
        var reopened = SignalFiles.Read(file);
        Check(reopened.Approaches[0].UTurnTiming == sharedPedestrianApproach.UTurnTiming, "공용차로 유턴 허용구간 저장·불러오기");
        Near(SharedPedestrianGroup(SignalAnalysis.Calculate(reopened)).Delay, blockedShared.Delay, 1e-9,
            "보행녹색 공용차로 파일의 지체 재계산");
    }
}
Console.WriteLine($"제8장 부록 C.2 · 유턴 용량 {blockedSharedDetails.UTurn.Capacity:F6} · 유턴 지체 {blockedSharedDetails.UTurn.Delay:F6} · 좌회전 지체 {blockedSharedDetails.Left.Delay:F6} · 베타 3조건 및 초기대기 통과");

var auxiliaryUPlan = SignalExamples.AuxiliaryUTurnLane();
var auxiliaryUApproach = auxiliaryUPlan.Approaches.Single();
var auxiliaryUTiming = auxiliaryUApproach.UTurnTiming!;
SignalLaneGroup AnalyzeAuxiliaryU(SignalApproach approach) =>
    SharedPedestrianGroup(SignalAnalysis.Calculate(auxiliaryUPlan with { Approaches = [approach] }));
var auxiliaryU = AnalyzeAuxiliaryU(auxiliaryUApproach);
var auxiliaryUDirections = auxiliaryU.SharedUTurn!;
var auxiliaryUMovements = auxiliaryU.UTurnMovements!;
Check(auxiliaryU.Volume == 245 && auxiliaryU.Lanes.SequenceEqual(new[] { 1 }) && auxiliaryUMovements.Count == 4,
    "유턴 부가차로는 기존 공용차로군에 포함");
Near(auxiliaryUDirections.LeftStorage, 3, 1e-9, "표 8-27 부가차로 21m의 좌회전 대기공간");
Near(auxiliaryUMovements[0].Demand, 45.24, 1e-9, "보행녹색 유턴 수요");
Near(auxiliaryUMovements[1].Demand, 12.36, 1e-9, "식 8C-4 부가차로 수요");
Near(auxiliaryUMovements[2].Demand, 20.4, 1e-9, "보호녹색 공용차로 유턴 수요");
Near(auxiliaryUMovements[1].UniformDelay, 17.498286713286717, 1e-9, "부록 C 베타 함수의 부가차로 균일지체");
Near(auxiliaryUDirections.UTurn.Capacity, 88.67363184079602, 1e-9, "부록 C 베타 함수의 유턴 방향 용량");
Near(auxiliaryUDirections.Left.Capacity, 297.0273631840796, 1e-9, "부록 C 베타 함수의 좌회전 방향 용량");
Near(auxiliaryUDirections.UTurn.Delay, 17.30012122143154, 1e-8, "부록 C 베타 함수의 유턴 방향 접근지체");
Near(auxiliaryUDirections.Left.Delay, 45.42545949536872, 1e-8, "부록 C 베타 함수의 좌회전 방향 접근지체");

var capacityLimitedAux = AnalyzeAuxiliaryU(auxiliaryUApproach with
    { UTurn = new(800, 10), UTurnTiming = auxiliaryUTiming with { AuxiliaryMetres = 35 } });
Near(capacityLimitedAux.UTurnMovements![1].Demand, 455.73333333333335, 1e-8, "보행녹색 통과 용량 초과 시 부가차로 수요");
Near(capacityLimitedAux.UTurnMovements![1].UniformDelay, 26.392924353560055, 1e-8, "표 8C-12 부가차로 균일지체");
Near(capacityLimitedAux.SharedUTurn!.UTurn.Delay, 28.822898255972035, 1e-8, "녹색 통과 용량 조건의 유턴 베타 함수 접근지체");
var blockedAux = AnalyzeAuxiliaryU(auxiliaryUApproach with { UTurnTiming = auxiliaryUTiming with { AuxiliaryMetres = 7 } });
Near(blockedAux.UTurnMovements![1].Demand, 0, 1e-9, "대기행렬이 막으면 부가차로 배정 수요가 없음");
Near(blockedAux.Delay, blockedShared.Delay, 1e-9, "짧은 부가차로 조건의 공용차로군 지체");
var queuedAux = AnalyzeAuxiliaryU(auxiliaryUApproach with
{
    Lanes = [auxiliaryUApproach.Lanes[0] with { Queue = 12 }, auxiliaryUApproach.Lanes[1]],
});
Near(queuedAux.SharedUTurn!.UTurn.Delay, 51.522417174092254, 1e-8, "초기 대기행렬 조건의 유턴 베타 함수 접근지체");
Near(queuedAux.SharedUTurn.Left.Delay, 67.66901260861611, 1e-8, "초기 대기행렬 조건의 좌회전 베타 함수 접근지체");
var longerZone = AnalyzeAuxiliaryU(auxiliaryUApproach with { UTurnTiming = auxiliaryUTiming with { ZoneMetres = 42 } });
Near(longerZone.SharedUTurn!.LeftStorage, 5, 1e-9, "허용구간이 길 때 표 8-27에서 더 큰 유효 길이 적용");
var onlyAuxU = AnalyzeAuxiliaryU(auxiliaryUApproach with { Left = new() });
Near(onlyAuxU.Capacity, 607.2, 1e-9, "좌회전 수요가 없는 경우 유턴만 처리");
Check(onlyAuxU.UTurnMovements![1].Name.Contains("부가차로", StringComparison.Ordinal), "유턴 단독 이용 시 부가차로 표시");
if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-auxiliary-uturn.khcm26");
    SignalFiles.Write(native, auxiliaryUPlan);
    var lines = File.ReadAllLines(Path.Combine(args[0], "signal-shared-pedestrian-uturn-import.khcs")).ToList();
    var approachIndex = lines.IndexOf("[Approaches]") + 1;
    var fields = lines[approachIndex].Split('|');
    fields[10] = "21";
    fields[33] = "1";
    lines[approachIndex] = string.Join('|', fields);
    lines[lines.IndexOf("[Lanes]") + 1] = "1|1|2|3|0|0|1|0|0|0|0|0|0";
    var official = Path.Combine(args[0], "signal-auxiliary-uturn-import.khcs");
    File.WriteAllText(official, string.Join("\n", lines).Replace("유·좌 공용차로 보행녹색 유턴 · 공식 규격 검증",
        "유턴 부가차로 · 공식 규격 검증"), new UTF8Encoding(true));
    foreach (var file in new[] { native, official })
    {
        var reopened = SignalFiles.Read(file);
        Check(reopened.Approaches[0].UTurnTiming == auxiliaryUTiming &&
            reopened.Approaches[0].Lanes.SequenceEqual(auxiliaryUApproach.Lanes), "부가차로 저장 및 좌회전 본차로의 공용차로 해석");
        Near(SharedPedestrianGroup(SignalAnalysis.Calculate(reopened)).Delay, auxiliaryU.Delay, 1e-9, "부가차로 파일 재계산");
    }
}
Console.WriteLine($"제8장 부록 C.2 · 부가차로 배정 {auxiliaryUMovements[1].Demand:F6} · 유턴 지체 {auxiliaryUDirections.UTurn.Delay:F6} · 좌회전 지체 {auxiliaryUDirections.Left.Delay:F6} · 베타 부록 C 함수 대조 통과");

var dedicatedUPlan = SignalExamples.DedicatedUTurn();
var dedicatedUApproach = dedicatedUPlan.Approaches[0];
SignalResult AnalyzeDedicatedU(SignalApproach approach) =>
    SignalAnalysis.Calculate(dedicatedUPlan with { Approaches = [approach, .. dedicatedUPlan.Approaches.Skip(1)] });
var dedicatedUResult = AnalyzeDedicatedU(dedicatedUApproach);
var dedicatedU = ExclusiveU(dedicatedUResult);
Check(dedicatedUResult.Volume == 675 && dedicatedU.UTurnMovements?.Single().Name == "유턴 전용신호",
    "세갈래 교차로의 실측 교통량과 유턴 전용신호 결과");
Near(dedicatedU.Green, 16.7, 1e-9, "별도로 입력한 유턴 전용현시 유효녹색");
Near(dedicatedU.Capacity, 244.93333333333328, 1e-9, "유턴 전용신호 베타 용량");
Near(dedicatedU.Delay, 36.643202112337974, 1e-9, "유턴 전용신호 베타 지체");
Near(dedicatedUResult.Delay, 22.830372765680956, 1e-8, "유턴 전용신호 기본 베타 교차로 지체");
var queuedDedicatedU = AnalyzeDedicatedU(dedicatedUApproach with { Lanes = [dedicatedUApproach.Lanes[0] with { Queue = 20 }, dedicatedUApproach.Lanes[1]] });
Near(ExclusiveU(queuedDedicatedU).Delay, 109.47973611597513, 1e-8, "유턴 전용신호 베타 초기대기 지체");
Near(queuedDedicatedU.Delay, 30.559964129332243, 1e-8, "유턴 전용신호 초기대기 베타 교차로 지체");
var congestedDedicatedU = AnalyzeDedicatedU(dedicatedUApproach with { UTurn = new(400, 10) });
Near(ExclusiveU(congestedDedicatedU).Delay, 359.61407185628764, 1e-8, "유턴 전용신호 베타 과포화 지체");
Near(congestedDedicatedU.Delay, 152.6984450270621, 1e-8, "유턴 전용신호 과포화 베타 교차로 지체");
var optimizedDedicatedU = SignalAnalysis.Optimize(dedicatedUPlan);
Check(optimizedDedicatedU.Candidate.Delay < dedicatedUResult.Delay &&
    optimizedDedicatedU.Input.Stages.Select(s => s.Permissions).SequenceEqual(dedicatedUPlan.Stages.Select(s => s.Permissions)),
    "전용신호 최적화는 녹색만 변경하고 이동 배치를 유지");
Near(optimizedDedicatedU.Input.Cycle, dedicatedUPlan.Cycle, 1e-9, "전용신호 최적화 주기 유지");

foreach (var invalid in new[]
{
    dedicatedUPlan with { Approaches = [dedicatedUApproach with { DedicatedUTurnSignal = false }, .. dedicatedUPlan.Approaches.Skip(1)] },
    dedicatedUPlan with { Stages = [dedicatedUPlan.Stages[0] with { Permissions = [] }, .. dedicatedUPlan.Stages.Skip(1)] },
    dedicatedUPlan with { Stages = [dedicatedUPlan.Stages[0] with
        { Permissions = [.. dedicatedUPlan.Stages[0].Permissions, new(SignalDirection.Westbound, SignalTurn.Through)] }, .. dedicatedUPlan.Stages.Skip(1)] },
    dedicatedUPlan with { Approaches = [.. dedicatedUPlan.Approaches,
        new SignalApproach { Direction = SignalDirection.Southbound, Lanes = [new(SignalTurn.Through)] }] },
})
{
    try
    {
        _ = SignalAnalysis.Calculate(invalid);
        throw new Exception("유턴 전용신호의 잘못된 지점·이동 조건을 허용함");
    }
    catch (InvalidDataException) { }
}

if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-dedicated-uturn.khcm26");
    SignalFiles.Write(native, dedicatedUPlan);
    var official = Path.Combine(args[0], "signal-dedicated-uturn-import.khcs");
    File.WriteAllText(official, """
        [2026KHCS-SignalIntersection-v1]
        # 좌회전이 없는 세갈래 교차로 접근로의 유턴 전용신호
        [Intersection]
        IntersectionName|세갈래 교차로 유턴 전용신호 · 공식 규격 검증
        CycleLength|100
        StartupLostTime|2.3
        ExtensionGreenTime|2
        [Approaches]
        1|동향||동향|2|1|0|1|0|0|0|0|0|0|9|0|0|0|0|0|0|3|1|1|0|-1|0|0|0|2|1|0|0
        2|서향||서향|1|1|0|1|0|0|0|0|0|0|3|0|0|0|0|0|0|0|1|1|0|-1|0|0|0|2|1|0|0
        3|북향||북향|1|1|0|1|0|0|0|0|0|0|6|0|0|0|0|0|0|0|1|1|0|-1|0|0|0|2|1|2|0
        [Lanes]
        1|1|0|3|0|1|0|0|0|0|0|0|0
        1|2|4|3|0|0|0|1|0|0|0|0|0
        2|1|4|3|0|0|0|1|0|0|0|0|0
        3|1|2|3|0|0|1|0|0|0|0|0|0
        [Volumes]
        1|60|10|0|0|0|0|250|50|0|0|0|0
        2|0|0|0|0|0|0|200|10|0|0|0|0
        3|0|0|0|90|5|0|0|0|0|0|0|0
        [Phases]
        1|17|3|0|유턴 전용신호
        2|42|3|0|동·서향 직진
        3|32|3|0|북향 보호 좌회전
        [PhaseMovements]
        1|1|1|0|0|0|0|0|
        2|1|0|0|1|0|0|0|
        2|2|0|0|1|0|0|0|
        3|3|0|1|0|0|0|0|Protected
        [PhaseSegments]
        0|0|0|17|1:8;2:1;3:1||0
        0|1|1|3|1:2;2:1;3:1||0
        1|0|0|42|1:4;2:4;3:1||0
        1|1|1|3|1:2;2:2;3:1||0
        2|0|0|32|1:1;2:1;3:8||0
        2|1|1|3|1:1;2:1;3:2||0
        [SegmentMovements]
        *|1
        0|0|1|1|U|
        1|0|1|2|T|
        1|0|2|1|T|
        2|0|3|1|L|Protected
        [Movements]
        1|1|U|1|60|10|1||
        1|2|T|1|250|50|2||
        2|1|T|1|200|10|2||
        3|1|L|1|90|5|3|Protected|
        """, new UTF8Encoding(true));
    foreach (var file in new[] { native, official })
    {
        var reopened = SignalFiles.Read(file);
        Check(reopened.Approaches[0].DedicatedUTurnSignal &&
            reopened.Stages[0].For(SignalDirection.Eastbound) == SignalTurn.UTurn, "유턴 단독현시 파일에서 복원");
        Near(SignalAnalysis.Calculate(reopened).Delay, dedicatedUResult.Delay!.Value, 1e-9, "유턴 전용신호 파일 재계산");
    }
}
Console.WriteLine($"제8장 표 8-74 · 유턴 전용신호 용량 {dedicatedU.Capacity:F6} · 지체 {dedicatedU.Delay:F6} · 교차로 {dedicatedUResult.Delay:F6} · 베타 대조 통과");

var overlapUPlan = SignalExamples.DedicatedUTurnWithThrough();
var overlapUR = SignalAnalysis.Calculate(overlapUPlan);
var overlapU = ExclusiveU(overlapUR);
var overlapThrough = overlapUR.Approaches[0].Groups.Single(g => g.Turns == SignalTurn.Through);
Check(overlapUR.Volume == dedicatedUResult.Volume && overlapU.Lanes.SequenceEqual(new[] { 1 }) &&
    overlapThrough.Lanes.SequenceEqual(new[] { 2 }), "유턴·직진 동시현시는 독립 차로의 교통량을 유지");
Near(overlapU.Green, 16.7, 1e-9, "전환 중 유턴 황색은 유턴 녹색에 포함되지 않음");
Near(overlapThrough.Green, 61.7, 1e-9, "직진 녹색이 이어지는 현시 전환 시간을 직진에 포함");
Near(overlapThrough.Capacity, 1357.4, 1e-9, "동시현시 베타 직진 용량");
Near(overlapThrough.Delay, 9.106749299791232, 1e-8, "동시현시 베타 직진 지체");
Near(overlapU.Delay, 36.643202112337974, 1e-9, "동시현시 베타 유턴 지체");
Near(overlapUR.Delay, 17.24345811603269, 1e-8, "동시현시 베타 교차로 지체");
var overlapApproach = overlapUPlan.Approaches[0];
SignalResult AnalyzeOverlapU(SignalApproach approach) => SignalAnalysis.Calculate(overlapUPlan with
    { Approaches = [approach, .. overlapUPlan.Approaches.Skip(1)] });
var overlapQueued = AnalyzeOverlapU(overlapApproach with { Lanes = [overlapApproach.Lanes[0] with { Queue = 20 }, overlapApproach.Lanes[1]] });
Near(overlapQueued.Delay, 24.973049479683983, 1e-8, "유턴 초기 대기행렬이 있는 베타 교차로 지체");
var overlapCongested = AnalyzeOverlapU(overlapApproach with { UTurn = new(400, 10) });
Near(overlapCongested.Delay, 148.94863981771783, 1e-8, "유턴 과포화 베타 교차로 지체");
var rotatedOverlap = SignalAnalysis.Calculate(overlapUPlan with { Stages = [.. overlapUPlan.Stages.Skip(1), overlapUPlan.Stages[0]] });
Near(rotatedOverlap.Delay, overlapUR.Delay!.Value, 1e-9, "주기 경계에서도 직진 녹색이 이어짐");
foreach (var invalidOverlap in new[]
{
    overlapUPlan.Stages[0] with { AllRed = 1 },
    overlapUPlan.Stages[0] with { Permissions = [.. overlapUPlan.Stages[0].Permissions, new(SignalDirection.Westbound, SignalTurn.Through)] },
})
{
    try
    {
        _ = SignalAnalysis.Calculate(overlapUPlan with { Stages = [invalidOverlap, .. overlapUPlan.Stages.Skip(1)] });
        throw new Exception("연속 녹색에서 전적색이나 상충 차량 이동을 허용함");
    }
    catch (InvalidDataException) { }
}

if (args.Length == 1)
{
    var native = Path.Combine(args[0], "signal-uturn-through.khcm26");
    SignalFiles.Write(native, overlapUPlan);
    var official = Path.Combine(args[0], "signal-uturn-through-import.khcs");
    var officialFixture = File.ReadAllText(Path.Combine(args[0], "signal-dedicated-uturn-import.khcs")).ReplaceLineEndings("\n")
        .Replace("세갈래 교차로 유턴 전용신호 · 공식 규격 검증", "세갈래 교차로 유턴·직진 동시현시 · 공식 규격 검증")
        .Replace("1|17|3|0|유턴 전용신호", "1|17|3|0|동향 유턴과 직진")
        .Replace("1|1|1|0|0|0|0|0|", "1|1|1|0|1|0|0|0|")
        .Replace("0|0|0|17|1:8;2:1;3:1", "0|0|0|17|1:4;2:1;3:1")
        .Replace("0|0|1|1|U|\n", "0|0|1|1|U|\n0|0|1|2|T|\n");
    File.WriteAllText(official, officialFixture, new UTF8Encoding(true));
    foreach (var file in new[] { native, official })
    {
        var reopened = SignalFiles.Read(file);
        Check(reopened.Approaches[0].DedicatedUTurnSignal &&
            reopened.Stages[0].For(SignalDirection.Eastbound) == (SignalTurn.UTurn | SignalTurn.Through),
            "유·직 지정 현시 파일에서 복원");
        Near(SignalAnalysis.Calculate(reopened).Delay, overlapUR.Delay!.Value, 1e-9, "유·직 동시현시 파일 재계산");
    }
}
Console.WriteLine($"동향 유턴·직진 동시현시 · 유턴 {overlapU.Green:F1}초 · 직진 {overlapThrough.Green:F1}초 · 교차로 지체 {overlapUR.Delay:F6} · 베타 대조 통과");
