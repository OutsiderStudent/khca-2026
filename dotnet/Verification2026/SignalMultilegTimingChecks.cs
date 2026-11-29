using System.Globalization;
using Khcm.Edition2026;

internal static class SignalMultilegTimingChecks
{
    public static void Verify()
    {
        Verify("khcs-fixed-cycle-multileg.csv", useRecordedBranches: false);
        Verify("khcs-fixed-cycle-multileg-recorded.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-green-only.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-overlap.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-island.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-concurrent.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-dual-green-right.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-many-lanes.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-three-concurrent.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-right.csv", useRecordedBranches: true, allowAggregateFallback: true);
        Verify("khcs-fixed-cycle-multileg-unserved.csv", useRecordedBranches: true, allowAggregateFallback: true);
        Verify("khcs-fixed-cycle-multileg-closed-host.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-closed-branch.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-closed-right.csv", useRecordedBranches: true, allowAggregateFallback: true);
        Verify("khcs-fixed-cycle-multileg-closed-shared-right.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-closed-shared-main.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-closed-shared-dual.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-omitted-main.csv", useRecordedBranches: true);
        Verify("khcs-fixed-cycle-multileg-unequal-right-bay.csv", useRecordedBranches: true);
        VerifyBranchContinuation();
        VerifyFiveLegPhaseExchange("ClosedPhaseHost");
        VerifyFiveLegPhaseExchange("ClosedBranchPhase");
        VerifyFiveLegPhaseExchange("ClosedDedicatedRight");
        VerifyFiveLegPhaseExchange("ClosedSharedRight");
        VerifyFiveLegPhaseExchange("ClosedSharedMain");
        VerifyFiveLegPhaseExchange("ClosedSharedDual");
        VerifyFiveLegPhaseExchange("OmittedMainPhase");
        VerifyFiveLegPhaseExchange("UnequalRightBayTiming");
        VerifyFiveLegPhaseExchange("UnequalRightBayFlow");
    }

    private static void VerifyFiveLegPhaseExchange(string fixture)
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "FiveLeg", fixture);
        var folder = Directory.CreateTempSubdirectory("khca26-closed-phase-");
        try
        {
            var local = Path.Combine(folder.FullName, "case.khcm26");
            var exchange = Path.ChangeExtension(local, "khcs");
            foreach (var line in File.ReadLines(Path.Combine(fixtures, "summary.csv")).Skip(1))
            {
                var fields = line.Split(',');
                var source = Path.Combine(fixtures, fields[0]);
                var beta = Path.Combine(fixtures, "Beta", fields[0]);
                var original = SignalFiles.Read(source);
                var reopened = SignalFiles.Read(beta);
                SignalFiles.Write(local, reopened);
                SignalFiles.WriteOfficial(exchange, reopened);
                if (fixture == "OmittedMainPhase")
                    Require(!File.ReadLines(exchange).SkipWhile(line => line != "[PhaseMovements]").Skip(1)
                        .TakeWhile(line => !line.StartsWith('[')).Any(line => line.StartsWith("1|1|", StringComparison.Ordinal)),
                        fields[0] + " 닫힌 본 현시의 허용 이동 요약 생략");
                CheckBranchWindows(ReadBranchWindows(source).ToArray(), ReadBranchWindows(exchange).ToArray(),
                    fields[0] + " 닫힌 접근로 현시의 분기 녹색");
                var geometry = original.FiveLegGeometry!;
                foreach (var project in new[] { original, reopened, SignalFiles.Read(local), SignalFiles.Read(exchange) })
                {
                    var reloaded = project.FiveLegGeometry!;
                    Require(reloaded.Legs.Select(leg => (leg.Id, leg.HasEntry, leg.HasExit)).SequenceEqual(
                        geometry.Legs.Select(leg => (leg.Id, leg.HasEntry, leg.HasExit))), fields[0] + " 진입·진출 설정");
                    static (int, int, bool) PhaseRole(SignalFilePhase phase) =>
                        (phase.Number, phase.BranchOnly == SignalThroughRoutes.None ? phase.From : 0, phase.RightOnly);
                    Require(reloaded.Phases.Select(PhaseRole).SequenceEqual(geometry.Phases.Select(PhaseRole)) &&
                        project.Stages.Zip(original.Stages).All(pair => pair.First.Permissions.SequenceEqual(pair.Second.Permissions)),
                        fields[0] + " 본 현시 주체, 전용 현시와 허용 이동 보존");
                    Require(project.Approaches.Select(approach => approach.DedicatedRightSignal)
                        .SequenceEqual(original.Approaches.Select(approach => approach.DedicatedRightSignal)), fields[0] + " 우회전 전용신호");
                    if (fixture is "UnequalRightBayTiming" or "UnequalRightBayFlow")
                    {
                        var bay = project.Approaches[0].RightTiming!.Geometry!;
                        var originalBay = original.Approaches[0].RightTiming!.Geometry!;
                        Near(bay.AuxiliaryLaneWidth!.Value, originalBay.AuxiliaryLaneWidth!.Value, fields[0] + " 우회전 부가차로 폭");
                        Near(bay.AuxiliaryLaneMetres!.Value, originalBay.AuxiliaryLaneMetres!.Value, fields[0] + " 우회전 부가차로 길이");
                        Near(bay.AuxiliaryInitialQueue, originalBay.AuxiliaryInitialQueue, fields[0] + " 우회전 부가차로 초기대기");
                    }
                    foreach (var (before, after) in original.Stages.Zip(project.Stages))
                    {
                        Near(after.Green, before.Green, fields[0] + " 녹색");
                        Near(after.Yellow, before.Yellow, fields[0] + " 황색");
                        Near(after.AllRed, before.AllRed, fields[0] + " 전적색");
                    }
                    var result = reloaded.HasRecordedDemand(project.Approaches)
                        ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(project)
                        : SignalAnalysis.CalculateKhcsBetaComparison(project);
                    Near(result.Delay, Number(fields[1]), fields[0] + " 교차로 지체");
                    Require(result.Los == fields[2], fields[0] + " 서비스수준");
                    Require(result.ImportedMovementResults!.Count == Entries(fields[3]).Length, fields[0] + " 이동류 수");
                    CheckMovements(result, fields[3], fields[0] + " 이동류 결과");
                }
            }
        }
        finally { folder.Delete(recursive: true); }
    }

    private static void VerifyBranchContinuation()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var folder = Directory.CreateTempSubdirectory("khcm26-branch-continuation-");
        try
        {
            var local = Path.Combine(folder.FullName, "case.khcm26");
            var exchange = Path.ChangeExtension(local, "khcs");
            var rows = File.ReadLines(Path.Combine(fixtures, "SignalTiming", "khcs-multileg-branch-continuation.csv")).Skip(1);
            foreach (var row in rows)
            {
                var fields = row.Split(',');
                var source = Path.Combine(fixtures, "FiveLeg", "OverlappingBranchGreen", fields[0]);
                var original = SignalFiles.Read(source);
                SignalFiles.Write(local, original);
                SignalFiles.WriteOfficial(exchange, original);
                CheckBranchWindows(ReadBranchWindows(source).ToArray(), ReadBranchWindows(exchange).ToArray(), fields[0] + " 원본 KHCS 교환");
                foreach (var input in new[] { original, SignalFiles.Read(local), SignalFiles.Read(exchange) })
                {
                    var geometry = original.FiveLegGeometry!;
                    var reopened = input.FiveLegGeometry!;
                    Require(geometry.Legs.Select(leg => (leg.Id, leg.HasEntry, leg.HasExit)).SequenceEqual(
                        reopened.Legs.Select(leg => (leg.Id, leg.HasEntry, leg.HasExit))) &&
                        geometry.Movements.ToHashSet().SetEquals(reopened.Movements), fields[0] + " 진입·진출 허용과 기종점 기록");
                    var result = SignalAnalysis.CalculateKhcsRecordedBranchComparison(input);
                    Near(result.Delay, Number(fields[1]), fields[0] + " 기종점 반영 교차로 지체");
                    Require(result.Los == fields[2], fields[0] + " 서비스수준");
                    CheckMovements(result, fields[4], fields[0] + " 기종점 반영 이동류");
                    try
                    {
                        _ = SignalAnalysis.Calculate(input);
                        throw new InvalidOperationException(fields[0] + " 편람의 갈래 공유 진단");
                    }
                    catch (InvalidDataException error) when (
                        error.Message.Contains(fields[3], StringComparison.Ordinal)) { }
                }
            }
        }
        finally { folder.Delete(recursive: true); }
    }

    public static void VerifyDirect(string sample, SignalInput project) =>
        Verify("khcs-fixed-cycle-multileg-direct.csv", useRecordedBranches: true, project, sample + ".khcs");

    private static void Verify(string referenceFile, bool useRecordedBranches, SignalInput? direct = null, string? sample = null,
        bool allowAggregateFallback = false)
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var folder = Directory.CreateTempSubdirectory("khcm26-multileg-timing-");
        try
        {
            var exchange = Path.Combine(folder.FullName, "candidate.khcs");
            foreach (var line in File.ReadLines(Path.Combine(fixtures, "SignalTiming", referenceFile)).Skip(1))
            {
                var fields = line.Split(',');
                if (sample is not null && fields[0] != sample) continue;
                var original = direct ?? SignalFiles.Read(Path.Combine(fixtures, "FiveLeg", fields[0]));
                var useRecordedDemand = useRecordedBranches &&
                    (!allowAggregateFallback || original.FiveLegGeometry!.HasRecordedDemand(original.Approaches));
                var comparison = SignalAnalysis.CompareKhcsFixedTiming(original, bool.Parse(fields[1]), useRecordedBranches: useRecordedDemand);
                var label = $"{fields[0]} 최소녹색 우선 {fields[1]}";
                Require(comparison.AnalysisError is null, label + " " + comparison.AnalysisError);
                Require(comparison.Allocation.Feasible == bool.Parse(fields[2]) &&
                    comparison.Allocation.Greens.SequenceEqual(Entries(fields[3]).Select(int.Parse)), label + " 녹색 배분");
                var legs = original.FiveLegGeometry!.Legs.ToDictionary(leg => leg.Id, leg => leg.Direction);
                CheckDelay(comparison.Original, fields[4], fields[5], legs, label + " 기존");
                if (useRecordedBranches)
                {
                    var ratios = Entries(fields[11]);
                    Require(ratios.Length == comparison.PhaseInputs.Count, label + " 현시별 교통량비 수");
                    foreach (var (phase, ratio) in comparison.PhaseInputs.Zip(ratios))
                        Near(phase.CriticalFlowRatio, Number(ratio), label + " 현시별 교통량비");
                }
                if (fields.Length > 13)
                {
                    var minimums = Entries(fields[13]);
                    Require(minimums.Length == comparison.PhaseInputs.Count, label + " 현시별 최소녹색 수");
                    foreach (var (phase, minimum) in comparison.PhaseInputs.Zip(minimums))
                        Near(phase.MinimumGreen, Number(minimum), label + " 현시별 최소녹색");
                }
                if (!comparison.Allocation.Feasible)
                {
                    Require(comparison.Candidate is null, label + " 최소녹색 미충족");
                    continue;
                }

                CheckDelay(comparison.Candidate!, fields[6], fields[7], legs, label + " 후보");
                SignalFiles.WriteOfficial(exchange, comparison.CandidateInput!);
                var reopened = SignalFiles.Read(exchange);
                var reopenedResult = SignalAnalysis.CompareKhcsFixedTiming(reopened,
                    prioritizeMinimumGreen: true, useRecordedBranches: useRecordedDemand).Original;
                CheckDelay(reopenedResult, fields[6], fields[7], legs, label + " 내보내기 재열기");
                if (useRecordedBranches)
                {
                    CheckMovements(comparison.Candidate!, fields[12], label);
                    CheckMovements(reopenedResult, fields[12], label + " 내보내기 재열기");
                    if (direct is null)
                        Require(original.FiveLegGeometry.Movements.ToHashSet().SetEquals(reopened.FiveLegGeometry!.Movements),
                            label + " 기종점 조사값 보존");
                    else
                    {
                        var projectPath = Path.ChangeExtension(exchange, "khcm26");
                        SignalFiles.Write(projectPath, comparison.CandidateInput!);
                        var stored = SignalFiles.Read(projectPath);
                        Require(stored.Approaches.Select(approach => approach.BranchDemand)
                            .SequenceEqual(original.Approaches.Select(approach => approach.BranchDemand)) &&
                            stored.FiveLegGeometry!.Movements.SequenceEqual(original.FiveLegGeometry.Movements) &&
                            stored.FiveLegGeometry.Branches.SequenceEqual(original.FiveLegGeometry.Branches), label + " 분기 수요·기종점·차로 표기 보존");
                        CheckDelay(SignalAnalysis.CompareKhcsFixedTiming(stored, useRecordedBranches: true).Original,
                            fields[6], fields[7], legs, label + " 자체 프로젝트 재열기");
                    }
                }
                if (fields.Length > 15 && fields[14].Length > 0)
                {
                    var projectPath = Path.ChangeExtension(exchange, "khcm26");
                    SignalFiles.Write(projectPath, comparison.CandidateInput!);
                    foreach (var applied in new[] { reopened, SignalFiles.Read(projectPath) })
                    {
                        var result = useRecordedDemand ? SignalAnalysis.CalculateKhcsRecordedBranchComparison(applied) :
                            SignalAnalysis.CalculateKhcsBetaComparison(applied);
                        Near(result.Delay, Number(fields[14]), label + " 적용 후 교차로 지체");
                        Require(result.Los == fields[15], label + " 적용 후 서비스수준");
                        CheckMovements(result, fields[12], label + " 적용 후 이동류");
                    }
                }
                var clearance = Entries(fields[8]).Select(row => row.Split(':')).ToArray();
                Require(reopened.Stages.Count == clearance.Length, label + " 현시 수");
                foreach (var (stage, seconds) in reopened.Stages.Zip(clearance))
                {
                    Near(stage.Yellow, Number(seconds[0]), label + " 황색");
                    Near(stage.AllRed, Number(seconds[1]), label + " 전적색");
                }
                foreach (var row in Entries(fields[9]))
                {
                    var values = row.Split(':');
                    var direction = legs[int.Parse(values[0])];
                    var crossing = reopened.Approaches.Single(approach => approach.Direction == direction).RightTiming!;
                    Near(crossing.PedestrianGreenStart, Number(values[1]), label + " 횡단보도 녹색 시작");
                    Near(crossing.PedestrianGreenDuration, Number(values[2]), label + " 횡단보도 녹색 지속");
                }
                var expected = Entries(fields[10]).Select(row => row.Split(':')).Select(values =>
                    (Phase: int.Parse(values[0]), Leg: int.Parse(values[1]), Route: values[2],
                        Start: Number(values[3]), Green: Number(values[4]))).ToArray();
                var actual = ReadBranchWindows(exchange).ToArray();
                CheckBranchWindows(expected, actual, label);
            }
        }
        finally { folder.Delete(recursive: true); }
    }

    private static void CheckBranchWindows(
        (int Phase, int Leg, string Route, double Start, double Green)[] expected,
        (int Phase, int Leg, string Route, double Start, double Green)[] actual, string label)
    {
        Require(expected.Length == actual.Length, label + " 분기녹색 구간 수");
        foreach (var (want, found) in expected.Zip(actual))
        {
            Require((found.Phase, found.Leg, found.Route) == (want.Phase, want.Leg, want.Route), label + " 분기 이동");
            Near(found.Start, want.Start, label + " 분기녹색 시작");
            Near(found.Green, want.Green, label + " 분기녹색 지속");
        }
    }

    private static IEnumerable<(int Phase, int Leg, string Route, double Start, double Green)> ReadBranchWindows(string path)
    {
        var windows = new Dictionary<(int Phase, int Segment), (double Start, double Green)>();
        var branches = new SortedDictionary<(int Phase, int Leg, string Route), List<(double Start, double Green)>>();
        var elapsed = new Dictionary<int, double>();
        var section = "";
        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith('[')) section = line;
            var fields = line.Split('|');
            if (!int.TryParse(fields[0], out var phase)) continue;
            if (section == "[PhaseSegments]" && fields[2] == "0")
            {
                var duration = Number(fields[3]);
                var start = elapsed.GetValueOrDefault(phase);
                windows.Add((phase, int.Parse(fields[1])), (start, duration));
                elapsed[phase] = start + duration;
            }
            if (section != "[SegmentMovements]" || fields[4] is not ("TL" or "TR")) continue;
            var window = windows[(phase, int.Parse(fields[1]))];
            if (window.Green == 0) continue;
            var key = (phase + 1, int.Parse(fields[2]), fields[4][1..]);
            if (!branches.TryGetValue(key, out var timeline)) branches.Add(key, timeline = []);
            if (timeline.Count > 0 && Math.Abs(timeline[^1].Start + timeline[^1].Green - window.Start) < 1e-8)
                timeline[^1] = (timeline[^1].Start, timeline[^1].Green + window.Green);
            else timeline.Add(window);
        }
        return branches.SelectMany(pair => pair.Value.Select(window => (pair.Key.Phase, pair.Key.Leg, pair.Key.Route, window.Start, window.Green)));
    }

    private static void CheckDelay(SignalResult result, string intersection, string approaches,
        IReadOnlyDictionary<int, SignalDirection> legs, string label)
    {
        Near(result.Delay, Number(intersection), label + " 교차로 지체");
        var rows = Entries(approaches);
        Require(rows.Length == result.Approaches.Count, label + " 접근로 수");
        foreach (var row in rows)
        {
            var values = row.Split(':');
            var direction = legs[int.Parse(values[0])];
            Near(result.Approaches.Single(approach => approach.Direction == direction).Delay, Number(values[1]), label + " 접근로 지체");
        }
    }

    private static void CheckMovements(SignalResult result, string movements, string label)
    {
        var expected = Entries(movements).Select(row => row.Split(':')).ToArray();
        var actual = result.ImportedMovementResults!.ToDictionary(row => (row.ApproachId, row.Code));
        Require(expected.Count(values => Number(values[2]) > 0) == actual.Values.Count(row => row.Demand > 0), label + " 수요가 있는 이동류 수");
        foreach (var values in expected)
        {
            Require(actual.TryGetValue((int.Parse(values[0]), values[1]), out var resultRow), label + " 이동류");
            Near(resultRow!.Demand, Number(values[2]), label + " 이동류 교통량");
            Near(resultRow.Capacity, Number(values[3]), label + " 이동류 용량");
            Near(resultRow.Delay, Number(values[4]), label + " 이동류 지체");
        }
    }

    private static string[] Entries(string value) => value.Split(';', StringSplitOptions.RemoveEmptyEntries);
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double? found, double expected, string label) =>
        Require(found is double value && Math.Abs(value - expected) <= 1e-9, $"{label}: {found} / {expected}");
    private static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }
}
