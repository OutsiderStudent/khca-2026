using System.Globalization;
using Khcm.Edition2026;

internal static class SignalArrivalParityChecks
{
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    public static void Verify(string fixtures)
    {
        Verify(fixtures, "arrival-results-beta.csv", "직진");
        VerifyManualGreenArrivalDischargeBoundary(fixtures);
        Verify(fixtures, "left-arrival-results-beta.csv", "직진·보호 좌회전");
        Verify(fixtures, "split-arrival-results-beta.csv", "분리 직진");
        Verify(fixtures, "shared-arrival-results-beta.csv", "좌·직 공용차로");
        Verify(fixtures, "single-shared-arrival-results-beta.csv", "단일 좌·직 공용차로");
        Verify(fixtures, "unequal-arrival-results-beta.csv", "이동별 녹색이 다른 좌·직 공용차로");
        Verify(fixtures, "split-common-arrival-results-beta.csv", "분리된 공통 녹색의 좌·직 공용차로");
        Verify(fixtures, "split-common-right-results-beta.csv", "분리된 공통 녹색과 우회전 전용신호");
        Verify(fixtures, "dedicated-arrival-results-beta.csv", "우회전 전용신호");
        Verify(fixtures, "exclusive-red-arrival-results-beta.csv", "우회전 전용차로의 적색 우회전");
        Verify(fixtures, "shared-red-arrival-results-beta.csv", "직·우 공용차로의 적색 우회전");
        Verify(fixtures, "channelized-arrival-results-beta.csv", "대기공간·도류화가 있는 직·우 공용차로");
        Verify(fixtures, "left-shared-red-results-beta.csv", "좌·직 공용차로와 적색 우회전 전용차로");
        Verify(fixtures, "mixed-arrival-results-beta.csv", "좌·직과 직·우 공용차로의 결합");
        VerifySplitQueueAreas(fixtures);
        VerifySplitSharedQueueAreas(fixtures);
        VerifyExclusiveRightArrivalIndependence(fixtures, "dedicated-arrival");
        VerifyExclusiveRightArrivalIndependence(fixtures, "exclusive-red-arrival");
        VerifyExclusiveRightArrivalIndependence(fixtures, "left-shared-red", "equal");
        foreach (var plan in new[] { "joint", "isolated", "split", "single-shared" })
            VerifyExclusiveRightArrivalIndependence(fixtures, "split-common-right", plan, SignalDirection.Westbound);
        VerifyArrivalEndpoints(Path.Combine(Path.GetDirectoryName(fixtures)!, "SignalArrivalEndpoints"));
        VerifyApproachPrecision(Path.Combine(Path.GetDirectoryName(fixtures)!, "SignalApproachPrecision"));
        VerifyTimingPrecision(Path.Combine(Path.GetDirectoryName(fixtures)!, "SignalTimingPrecision"));
        VerifyVehiclePrecision(Path.Combine(Path.GetDirectoryName(fixtures)!, "SignalVehiclePrecision"));
    }

    private static void VerifyManualGreenArrivalDischargeBoundary(string fixtures)
    {
        var source = SignalFiles.Read(Path.Combine(fixtures, "arrival-four-green-over.khcs"));
        var west = source.Approaches.Single(approach => approach.Direction == SignalDirection.Westbound);
        const double cycle = 100, displayedGreen = 40, saturation = 4400;
        var demand = west.Through.Equivalent(west.Phf);
        var atCapacity = saturation * displayedGreen / (cycle * demand);
        SignalInput WithArrival(double rate) => source with
        {
            Approaches = source.Approaches.Select(approach => approach == west ? approach with { GreenArrival = rate } : approach).ToArray(),
        };
        SignalLaneGroup ThroughResult(SignalInput plan) => SignalAnalysis.Calculate(plan).Approaches
            .Single(approach => approach.Direction == west.Direction).Groups.Single();

        const double below = .91;
        var greenArrivalFlow = demand * cycle / displayedGreen * below;
        var red = cycle - displayedGreen;
        var factor = (1 - below) * (red + demand * cycle * (1 - below) / (saturation - greenArrivalFlow)) /
            ((1 - displayedGreen / cycle) * (red + demand * red / (saturation - demand)));
        var belowResult = ThroughResult(WithArrival(below));
        if (Math.Abs(belowResult.ProgressionFactor - factor) > 1e-12 || belowResult.Saturation >= 1)
            throw new InvalidOperationException("식 8-10의 녹색 잔여 포화교통류율이 양수인 조건");

        var folder = Directory.CreateTempSubdirectory("khca-arrival-boundary-");
        try
        {
            var own = Path.Combine(folder.FullName, "arrival.khcm26");
            var exchange = Path.Combine(folder.FullName, "arrival.khcs");
            SignalFiles.Write(own, source);
            SignalFiles.WriteOfficial(exchange, SignalFiles.Read(own));
            foreach (var plan in new[] { WithArrival(atCapacity), source, SignalFiles.Read(own), SignalFiles.Read(exchange) })
            {
                try
                {
                    _ = ThroughResult(plan);
                    throw new InvalidOperationException("식 8-10의 녹색 잔여 포화교통류율이 0 이하인 조건");
                }
                catch (InvalidDataException error) when (error.Message.Contains("식 8-10", StringComparison.Ordinal)) { }
            }
            var beta = SignalAnalysis.CalculateKhcsBetaComparison(SignalFiles.Read(exchange));
            if (beta.Delay is not double delay || Math.Abs(delay - 14.332290864212858) > 1e-9 || beta.Los != "A")
                throw new InvalidOperationException("녹색시간 도착류율 경계의 베타 결과와 파일 교환");
        }
        finally { folder.Delete(true); }

        // A 3-second extension moves the same demand above the cycle capacity.
        var over = ThroughResult(source with { Extension = 3 });
        var overFactor = (1 - west.GreenArrival!.Value) / (1 - displayedGreen / cycle);
        if (over.Saturation <= 1 || Math.Abs(over.ProgressionFactor - overFactor) > 1e-12)
            throw new InvalidOperationException("포화도 1을 넘는 조건의 식 8-13");
        Console.WriteLine("제8장 식 8-10의 녹색 잔여류율 양수·0·음수, 식 8-13 과포화와 KHCS 왕복 검증");
    }

    private static void VerifyVehiclePrecision(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        if (samples.Count != 12) throw new InvalidOperationException("3·4지 차종별 교통량 정밀도 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-signal-vehicle-precision-");
        var movements = 0;
        try
        {
            var project = Path.Combine(scratch.FullName, "vehicle.khcm26");
            var exchange = Path.Combine(scratch.FullName, "vehicle.khcs");
            foreach (var sample in samples)
            {
                var file = sample.Key + ".khcs";
                var input = SignalFiles.Read(Path.Combine(directory, file));
                var betaSaved = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
                SignalFiles.Write(project, input);
                var restored = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, restored);
                var exported = SignalFiles.Read(exchange);
                var volumes = Volumes(input).ToArray();
                if (!volumes.SequenceEqual(Volumes(restored)) || !volumes.SequenceEqual(Volumes(exported)))
                    throw new InvalidOperationException($"{sample.Key} 차종별 교통량 자체·교환 파일 보존");
                var rounded = volumes.Select(volume => new SignalVolume(
                    Math.Round(volume.Cars, 2, MidpointRounding.AwayFromZero),
                    Math.Round(volume.Heavy, 2, MidpointRounding.AwayFromZero),
                    Math.Round(volume.Buses, 2, MidpointRounding.AwayFromZero))).ToArray();
                if (!rounded.SequenceEqual(Volumes(betaSaved)) ||
                    SignalFiles.KhcsRoundsTrafficVolume(exported) != !volumes.SequenceEqual(rounded))
                    throw new InvalidOperationException($"{sample.Key} 차종별 베타 재저장 및 반올림 안내");
                movements += VerifyReportedMovements(exported, sample.Key, "0", sample.Where(row => row[1] == "0"));
                movements += VerifyReportedMovements(betaSaved, sample.Key, "2", sample.Where(row => row[1] == "2"));
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제8장 3·4지 차종별 교통량 정밀도 {samples.Count}건 · 베타 열기·재열기 이동류 {movements}행 일치");

        static IEnumerable<SignalVolume> Volumes(SignalInput input) =>
            input.Approaches.SelectMany(approach => new[] { approach.UTurn, approach.Left, approach.Through, approach.Right });
    }

    private static void VerifyTimingPrecision(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        if (samples.Count != 17) throw new InvalidOperationException("3·4지 현시 정밀도 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-signal-timing-precision-");
        var movements = 0;
        try
        {
            var project = Path.Combine(scratch.FullName, "timing.khcm26");
            var exchange = Path.Combine(scratch.FullName, "timing.khcs");
            foreach (var sample in samples)
            {
                var file = sample.Key + ".khcs";
                var input = SignalFiles.Read(Path.Combine(directory, file));
                var betaSaved = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
                SignalFiles.Write(project, input);
                var restored = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, restored);
                var exported = SignalFiles.Read(exchange);
                if (!Times(input).SequenceEqual(Times(restored)) || !Times(input).SequenceEqual(Times(exported)))
                    throw new InvalidOperationException($"{sample.Key} 현시와 출발손실·진행연장시간 보존");
                var changes = !Times(input).SequenceEqual(Times(betaSaved));
                var notice = SignalFiles.KhcsTimingPrecisionNotice(exported);
                if ((notice is not null) != changes ||
                    (sample.Key.EndsWith("-low-all-red", StringComparison.Ordinal) &&
                     (betaSaved.Stages[0].AllRed != 0 || notice?.Contains("0초로 저장", StringComparison.Ordinal) != true)))
                    throw new InvalidOperationException($"{sample.Key} 베타 재저장 시간 변경 안내");
                movements += VerifyReportedMovements(exported, sample.Key, "0", sample.Where(row => row[1] == "0"));
                movements += VerifyReportedMovements(betaSaved, sample.Key, "2", sample.Where(row => row[1] == "2"));
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제8장 3·4지 현시 정밀도 {samples.Count}건 · 베타 열기·재열기 이동류 {movements}행 일치");

        static IEnumerable<double> Times(SignalInput input) => new[] { input.StartupLoss, input.Extension }
            .Concat(input.Stages.SelectMany(stage => new[] { stage.Green, stage.Yellow, stage.AllRed }));
    }

    private static void VerifyApproachPrecision(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        if (samples.Count != 16) throw new InvalidOperationException("3·4지 접근로 정밀도 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-signal-approach-precision-");
        var movements = 0;
        try
        {
            var project = Path.Combine(scratch.FullName, "precision.khcm26");
            var exchange = Path.Combine(scratch.FullName, "precision.khcs");
            foreach (var sample in samples)
            {
                var file = sample.Key + ".khcs";
                var input = SignalFiles.Read(Path.Combine(directory, file));
                var betaSaved = SignalFiles.Read(Path.Combine(directory, "BetaSaved", file));
                SignalFiles.Write(project, input);
                var restored = SignalFiles.Read(project);
                SignalFiles.WriteOfficial(exchange, restored);
                var exported = SignalFiles.Read(exchange);
                if (!ApproachValues(input).SequenceEqual(ApproachValues(restored)) ||
                    !ApproachValues(input).SequenceEqual(ApproachValues(exported)))
                    throw new InvalidOperationException($"{sample.Key} PHF·경사·차로폭·초기대기 입력 보존");
                var expectedNotice = sample.Key.EndsWith("-phf-detail", StringComparison.Ordinal) ? "PHF" :
                    sample.Key.Contains("-grade-", StringComparison.Ordinal) ? "접근로 경사" :
                    sample.Key.Contains("-width-", StringComparison.Ordinal) ? "차로폭" : null;
                var notice = SignalFiles.KhcsApproachPrecisionNotice(exported);
                if (expectedNotice is null ? notice is not null : notice?.Contains(expectedNotice, StringComparison.Ordinal) != true)
                    throw new InvalidOperationException($"{sample.Key} 베타 재저장 정밀도 안내");
                var queueChanges = sample.Key.EndsWith("-queue-detail", StringComparison.Ordinal);
                if (SignalFiles.KhcsRoundsInitialQueue(exported) != queueChanges ||
                    ApproachValues(input).SequenceEqual(ApproachValues(betaSaved)) != (expectedNotice is null && !queueChanges))
                    throw new InvalidOperationException($"{sample.Key} 베타 재저장 입력값 차이");
                movements += VerifyReportedMovements(exported, sample.Key, "0", sample.Where(row => row[1] == "0"));
                movements += VerifyReportedMovements(betaSaved, sample.Key, "2", sample.Where(row => row[1] == "2"));
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제8장 3·4지 접근로 정밀도 {samples.Count}건 · 베타 열기·재열기 이동류 {movements}행 일치");

        static IEnumerable<double> ApproachValues(SignalInput input) => input.Approaches.SelectMany(approach =>
            new[] { approach.Phf, approach.Grade }.Concat(approach.Lanes.SelectMany(lane => new[] { lane.Width, lane.Queue })));
    }

    private static void VerifyArrivalEndpoints(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        if (samples.Count != 27) throw new InvalidOperationException("제8장 도착률 경계 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-signal-arrival-edges-");
        var blocked = 0;
        var movements = 0;
        try
        {
            var project = Path.Combine(scratch.FullName, "arrival.khcm26");
            var exchange = Path.Combine(scratch.FullName, "arrival.khcs");
            foreach (var sample in samples)
            {
                var filename = sample.Key + ".khcs";
                var input = SignalFiles.Read(Path.Combine(directory, filename));
                var savedByBeta = SignalFiles.Read(Path.Combine(directory, "BetaSaved", filename));
                SignalFiles.Write(project, input);
                var restored = SignalFiles.Read(project);
                if (!Arrivals(restored).SequenceEqual(Arrivals(input)))
                    throw new InvalidOperationException($"{sample.Key} 자체 프로젝트 도착률 보존");
                var precisionLost = !Arrivals(input).SequenceEqual(Arrivals(savedByBeta));
                if (precisionLost)
                {
                    var previous = File.Exists(exchange) ? File.ReadAllBytes(exchange) : null;
                    try
                    {
                        SignalFiles.WriteOfficial(exchange, restored);
                        throw new InvalidOperationException($"{sample.Key} 재저장 과정에서 반올림되는 입력을 내보냈습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("소수 셋째 자리", StringComparison.Ordinal)) { }
                    if (previous is not null && !File.ReadAllBytes(exchange).SequenceEqual(previous))
                        throw new InvalidOperationException($"{sample.Key} 기존 KHCS 파일 보존");
                    blocked++;
                }
                else
                {
                    SignalFiles.WriteOfficial(exchange, restored);
                    restored = SignalFiles.Read(exchange);
                    if (!Arrivals(restored).SequenceEqual(Arrivals(input)))
                        throw new InvalidOperationException($"{sample.Key} KHCS 파일 도착률 보존");
                }
                if (sample.Key.EndsWith("-zero-both", StringComparison.Ordinal) &&
                    (!Arrivals(restored).Contains(0) || SignalAnalysis.Calculate(restored).Delay <= SignalAnalysis.CalculateKhcsBetaComparison(restored).Delay))
                    throw new InvalidOperationException($"{sample.Key} 명시적 0의 기본 분석과 베타 비교");
                movements += VerifyReportedMovements(restored, sample.Key, "0", sample.Where(row => row[1] == "0"));
                movements += VerifyReportedMovements(savedByBeta, sample.Key, "2", sample.Where(row => row[1] == "2"));
            }
        }
        finally { scratch.Delete(true); }
        if (blocked != 9) throw new InvalidOperationException("제8장 도착률 정밀도 손실 사례 수");
        Console.WriteLine($"제8장 3·4지 도착률 0과 정밀도 경계 {samples.Count}건 · 열기·재열기 이동류 {movements}행 일치");

        static IEnumerable<double?> Arrivals(SignalInput input) => input.Approaches.Select(approach => approach.GreenArrival);
    }

    private static int VerifyReportedMovements(SignalInput input, string name, string stage, IEnumerable<string[]> rows)
    {
        var result = SignalAnalysis.CalculateKhcsBetaComparison(input);
        var movements = 0;
        var approaches = result.Approaches.OrderBy(approach => approach.Direction switch
        {
            SignalDirection.Southbound => 0, SignalDirection.Westbound => 3,
            SignalDirection.Northbound => 6, SignalDirection.Eastbound => 9,
            _ => throw new InvalidOperationException("동·서·남·북 접근로 방위"),
        }).ToArray();
        foreach (var row in rows)
        {
            var label = $"{name} {stage} {row[2]} {row[3]}";
            if (row[2] == "intersection")
            {
                Near(approaches.Sum(approach => approach.Demand), 4);
                Near(result.Delay, 5);
                if (row.Length > 13) Near(result.Cycle, 13);
                Grade(result.Los);
            }
            else
            {
                var approach = approaches[int.Parse(row[3], CultureInfo.InvariantCulture) - 1];
                if (row[2] == "approach")
                {
                    Near(approach.Demand, 4);
                    Near(approach.Delay, 5);
                    Grade(approach.Los);
                }
                else
                {
                    var turn = row[2] switch
                    {
                        "LTOG" => SignalTurn.Left,
                        "THOG" => SignalTurn.Through,
                        _ => throw new InvalidOperationException($"{label} 이동류"),
                    };
                    var group = approach.Groups.Single(group => group.Turns == turn);
                    Near(group.Demand, 4);
                    Near(group.Delay, 5);
                    Grade(group.Los);
                    Near(group.Capacity, 7);
                    Near(group.Green, 8);
                    Near(group.UniformDelay, 9);
                    Near(group.IncrementalDelay, 10);
                    Near(group.QueueDelay, 11);
                    Near(group.ProgressionFactor, 12);
                    movements++;
                }
            }
            void Grade(string? los)
            {
                if (los != row[6]) throw new InvalidOperationException($"{label} LOS {los} / {row[6]}");
            }
            void Near(double? actual, int column)
            {
                var expected = Number(row[column]);
                if (actual is not double metric || !(Math.Abs(metric - expected) <= 1e-8))
                    throw new InvalidOperationException($"{label} {column}열 {actual:R} / {expected:R}");
            }
        }
        return movements;
    }

    private static void Verify(string fixtures, string file, string label)
    {
        var cases = File.ReadLines(Path.Combine(fixtures, file)).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
        var splitCommon = file is "split-common-arrival-results-beta.csv" or "split-common-right-results-beta.csv";
        var laneFile = file switch
        {
            "unequal-arrival-results-beta.csv" => "unequal-arrival-lanes-beta.csv",
            "split-common-arrival-results-beta.csv" => "split-common-arrival-lanes-beta.csv",
            "split-common-right-results-beta.csv" => "split-common-right-lanes-beta.csv",
            "mixed-arrival-results-beta.csv" => "mixed-arrival-lanes-beta.csv",
            _ => null,
        };
        var laneCases = laneFile is null ? null : File.ReadLines(Path.Combine(fixtures, laneFile)).Skip(1)
            .Select(line => line.Split(',')).ToLookup(row => row[0]);
        var temp = Directory.CreateTempSubdirectory("khcm-signal-arrival-");
        var numericFields = 0;
        var maxError = 0d;
        try
        {
            foreach (var sample in cases)
            {
                var input = SignalFiles.Read(Path.Combine(fixtures, sample.Key + ".khcs"));
                var unequalRight = sample.Key.StartsWith("unequal-right-", StringComparison.Ordinal);
                var source = input.Approaches.SingleOrDefault(a => a.GreenArrival.HasValue) ??
                    input.Approaches.Single(a => a.Direction == (unequalRight ? SignalDirection.Eastbound : SignalDirection.Westbound));
                var arrival = sample.Single(row => row[1] == "intersection")[2];
                double? expectedArrival = arrival.Length == 0 ? null : Number(arrival);
                if (sample.Key == "arrival-three-band")
                {
                    var manual = SignalAnalysis.Calculate(input).Approaches.Single(a => a.Direction == source.Direction).Groups.Single();
                    if (manual.ProgressionFactor <= 1)
                        throw new InvalidOperationException("식 8-10에서 녹색시간비 0.4005보다 낮은 도착률 0.400의 보정계수가 1을 초과해야 합니다.");
                }
                var local = Path.Combine(temp.FullName, "arrival.khcm26");
                var exchange = Path.Combine(temp.FullName, "arrival.khcs");
                SignalFiles.Write(local, input);
                var localInput = SignalFiles.Read(local);
                SignalFiles.WriteOfficial(exchange, localInput);
                var exchanged = SignalFiles.Read(exchange);
                foreach (var project in new[] { input, localInput, exchanged })
                {
                    var reopenedApproach = project.Approaches.Single(a => a.Direction == source.Direction);
                    if (reopenedApproach.GreenArrival != expectedArrival)
                        throw new InvalidOperationException($"{sample.Key} 녹색신호 도착률 보존 실패");
                    if (source.RightTiming is not null && reopenedApproach.RightTiming != source.RightTiming)
                        throw new InvalidOperationException($"{sample.Key} 우회전 보행녹색 시각·길이 보존 실패");
                    if ((unequalRight || splitCommon || file is "left-shared-red-results-beta.csv" or "unequal-arrival-results-beta.csv") &&
                        !reopenedApproach.Lanes.SequenceEqual(source.Lanes))
                        throw new InvalidOperationException($"{sample.Key} 차로와 초기대기 보존 실패");
                    if (!project.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))
                            .SequenceEqual(input.Stages.Select(stage => (stage.Green, stage.Yellow, stage.AllRed))) ||
                        input.Approaches.Any(approach => !project.Stages.Select(stage => stage.For(approach.Direction))
                            .SequenceEqual(input.Stages.Select(stage => stage.For(approach.Direction)))))
                        throw new InvalidOperationException($"{sample.Key} 현시 순서 또는 이동 허용 보존 실패");
                    if (file == "split-arrival-results-beta.csv")
                    {
                        var manual = SignalAnalysis.Calculate(project);
                        if (!SignalAnalysis.HasSplitThroughArrival(project) || manual.Delay is not double delay || !double.IsFinite(delay))
                            throw new InvalidOperationException($"{sample.Key} 분리 직진 기본 분석 실패");
                    }
                    if (splitCommon)
                    {
                        var manual = SignalAnalysis.Calculate(project);
                        var approach = manual.Approaches.Single(a => a.Direction == source.Direction);
                        var expectedDemand = source.Left.Equivalent(source.Phf) + source.Through.Equivalent(source.Phf) +
                            source.Right.Equivalent(source.Phf);
                        if (!SignalAnalysis.HasSplitProtectedGreen(project) || manual.Delay is not double delay ||
                            !double.IsFinite(delay) || Math.Abs(approach.Demand - expectedDemand) > 1e-8 ||
                            approach.Directions is { } manualDirections &&
                            Math.Abs(manualDirections.Sum(direction => direction.Capacity) - approach.Capacity) > 1e-8)
                            throw new InvalidOperationException($"{sample.Key} 분리 공통 녹색의 기본 분석 또는 수요·용량 보존 실패");
                    }
                    if (file == "single-shared-arrival-results-beta.csv")
                    {
                        var manual = SignalAnalysis.Calculate(project);
                        var approach = manual.Approaches.Single(a => a.Direction == source.Direction);
                        var demand = source.Left.Equivalent(source.Phf) + source.Through.Equivalent(source.Phf);
                        if (manual.Delay is not double delay || !double.IsFinite(delay) || Math.Abs(approach.Demand - demand) > 1e-8)
                            throw new InvalidOperationException($"{sample.Key} 단일 좌·직 공용차로 기본 분석 또는 수요 보존 실패");
                    }
                    if (file == "dedicated-arrival-results-beta.csv" && !SignalAnalysis.HasUnequalLeftThroughGreen(project))
                    {
                        var manual = SignalAnalysis.Calculate(project);
                        var approach = manual.Approaches.Single(a => a.Direction == source.Direction);
                        var right = approach.Groups.Single(group => group.Turns == SignalTurn.Right);
                        if (manual.Delay is not double delay || !double.IsFinite(delay) || right.ProgressionFactor != 1 ||
                            Math.Abs(right.Demand - source.Right.Equivalent(source.Phf)) > 1e-8)
                            throw new InvalidOperationException($"{sample.Key} 기본 분석의 우회전 수요 또는 연동 보정 불일치");
                    }
                    if ((file is "left-shared-red-results-beta.csv" or "mixed-arrival-results-beta.csv") &&
                        !SignalAnalysis.HasUnequalLeftThroughGreen(project))
                    {
                        var manual = SignalAnalysis.Calculate(project).Approaches.Single(a => a.Direction == source.Direction);
                        var directions = manual.Directions!.ToDictionary(direction => direction.Turn);
                        foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through, SignalTurn.Right })
                            if (Math.Abs((directions.GetValueOrDefault(turn)?.Demand ?? 0) - source.Volume(turn).Equivalent(source.Phf)) > 1e-8)
                                throw new InvalidOperationException($"{sample.Key} 기본 분석의 {turn} 방향 수요 보존 실패");
                    }
                    if (file == "shared-arrival-results-beta.csv")
                    {
                        var manual = SignalAnalysis.Calculate(project);
                        var approach = manual.Approaches.Single(a => a.Direction == source.Direction);
                        if (manual.Delay is not double delay || !double.IsFinite(delay) ||
                            approach.LaneAllocation is not { } lanes ||
                            Math.Abs(lanes.Sum(lane => lane.Left) - source.Left.Equivalent(source.Phf)) > 1e-8 ||
                            Math.Abs(lanes.Sum(lane => lane.Through) - source.Through.Equivalent(source.Phf)) > 1e-8)
                            throw new InvalidOperationException($"{sample.Key} 좌·직 공용차로 기본 분석 또는 방향별 수요 보존 실패");
                        if (sample.Key == "shared-arrival-LXX-high")
                        {
                            const double displayedRatio = .4;
                            const double redRatio = 1 - displayedRatio;
                            const double redArrival = .2;
                            foreach (var direction in approach.Directions!)
                            {
                                var saturation = direction.Capacity * 100 / 39.7;
                                var flow = direction.Demand / saturation;
                                var greenFlow = flow * (1 - redArrival) / displayedRatio;
                                var expectedFactor = redArrival * (redRatio + flow * redArrival / (1 - greenFlow)) /
                                    (redRatio * redRatio / (1 - flow));
                                if (direction.ProgressionFactor is not double factor || Math.Abs(factor - expectedFactor) > 1e-12)
                                    throw new InvalidOperationException("좌·직 공용차로 기본 분석의 이동류별 식 8-10 보정 불일치");
                            }
                        }
                    }
                    var result = SignalAnalysis.CalculateKhcsBetaComparison(project);
                    if (laneCases is not null && sample.Key != "split-common-arrival-single-uniform")
                    {
                        var output = result.Approaches.Single(a => a.Direction == source.Direction);
                        var lanes = output.LaneAllocation!.Where(lane => !lane.Auxiliary).ToDictionary(lane => lane.Lane);
                        var expectedLanes = laneCases[sample.Key].ToArray();
                        if (lanes.Count != expectedLanes.Length)
                            throw new InvalidOperationException($"{sample.Key} 접근로 차로 수 불일치");
                        foreach (var expectedLane in expectedLanes)
                        {
                            var lane = lanes[int.Parse(expectedLane[1], CultureInfo.InvariantCulture)];
                            var error = Math.Max(Math.Abs(lane.Left - Number(expectedLane[2])),
                                Math.Abs(lane.Through - Number(expectedLane[3])));
                            if (!double.IsFinite(error) || error > 1e-8)
                                throw new InvalidOperationException($"{sample.Key} {lane.Lane}차로 좌·직 수요 불일치 ({error:R})");
                            maxError = Math.Max(maxError, error);
                            if (ReferenceEquals(project, input)) numericFields += 2;
                        }
                    }
                    var approaches = result.Approaches.OrderBy(a => a.Direction switch
                    {
                        SignalDirection.Southbound => 0, SignalDirection.Westbound => 3,
                        SignalDirection.Northbound => 6, SignalDirection.Eastbound => 9,
                        _ => throw new InvalidOperationException("교차로 방향을 확인하세요."),
                    }).ToArray();
                    var movementCount = approaches.Sum(a => a.Directions is { } directions
                        ? directions.Count + a.Groups.Count(group => group.RightTurn is { Dedicated: false })
                        :
                        a.Groups.Sum(group => group.Turns == (SignalTurn.Through | SignalTurn.Right) ? 3 :
                            group.Turns == (SignalTurn.Left | SignalTurn.Through) ||
                            group.RightTurn is { Dedicated: false } ? 2 : 1));
                    if (sample.Count() != movementCount + approaches.Length + 1)
                        throw new InvalidOperationException($"{sample.Key} 결과 행 개수가 다릅니다.");

                    foreach (var row in sample)
                    {
                        var fieldLabel = $"{sample.Key} {row[1]} {row[2]}";
                        void Near(double? actual, int column)
                        {
                            var expected = Number(row[column]);
                            if (actual is not double value || !double.IsFinite(value) || Math.Abs(value - expected) > 1e-8)
                                throw new InvalidOperationException($"{fieldLabel} {column}열 {actual:R} / {expected:R}");
                            maxError = Math.Max(maxError, Math.Abs(value - expected));
                            if (ReferenceEquals(project, input)) numericFields++;
                        }
                        string? los;
                        if (row[1] == "intersection")
                        {
                            Near(approaches.Sum(a => a.Demand), 3);
                            Near(result.Delay, 5);
                            Near(result.Cycle, 6);
                            los = result.Los;
                        }
                        else
                        {
                            var approach = approaches[int.Parse(row[2], CultureInfo.InvariantCulture) - 1];
                            if (row[1] == "approach")
                            {
                                Near(approach.Demand, 3);
                                Near(approach.Delay, 5);
                                los = approach.Los;
                            }
                            else
                            {
                                var turn = row[1] switch
                                {
                                    "THOG" => SignalTurn.Through,
                                    "LTOG" => SignalTurn.Left,
                                    "RTOG" or "RTOR" => SignalTurn.Right,
                                    _ => throw new InvalidOperationException($"{sample.Key} 이동류 {row[1]}"),
                                };
                                var redRight = turn == SignalTurn.Right
                                    ? approach.Groups.SingleOrDefault(group => group.RightTurn is { Dedicated: false })?.RightTurn
                                    : null;
                                if (redRight is not null)
                                {
                                    var rightTurns = redRight.Movements.Where(period => period.Turn == SignalTurn.Right).ToArray();
                                    var periods = row[1] == "RTOG" ? [rightTurns[^1]] : rightTurns[..^1];
                                    var demand = periods.Sum(period => period.Demand);
                                    var delay = demand > 0
                                        ? periods.Sum(period => period.Demand * period.AccessDelay!.Value) / demand
                                        : periods[0].AccessDelay!.Value;
                                    Near(demand, 3);
                                    Near(periods.Sum(period => period.KhcsDisplayedCapacity ?? period.Capacity), 4);
                                    Near(delay, 5);
                                    Near(periods[0].ProgressionFactor, 10);
                                    los = SignalAnalysis.Los(delay);
                                }
                                else if (approach.Directions is { } directions)
                                {
                                    var movement = directions.Single(direction => direction.Turn == turn);
                                    Near(movement.Demand, 3);
                                    Near(movement.Capacity, 4);
                                    Near(movement.Delay, 5);
                                    Near(movement.ProgressionFactor ?? 1, 10);
                                    if (file == "split-common-right-results-beta.csv" && turn == SignalTurn.Right)
                                    {
                                        var dedicated = approach.Groups.Single(group => group.RightTurn is { Dedicated: true });
                                        Near(dedicated.Green, 6);
                                        Near(dedicated.UniformDelay, 7);
                                        Near(dedicated.IncrementalDelay, 8);
                                        Near(dedicated.QueueDelay, 9);
                                    }
                                    if (sample.Key.StartsWith("unequal-right-queue-mixed-right-", StringComparison.Ordinal) &&
                                        approach.Direction == source.Direction && turn is SignalTurn.Left or SignalTurn.Through)
                                    {
                                        var group = approach.Groups.Single(group => group.Turns == turn);
                                        Near(group.Green, 6);
                                        Near(group.IncrementalDelay, 8);
                                        Near(group.QueueDelay, 9);
                                    }
                                    los = SignalAnalysis.Los(movement.Delay!.Value);
                                }
                                else
                                {
                                    var movement = approach.Groups.Single(group => group.Turns.HasFlag(turn));
                                    if (turn == SignalTurn.Through && movement.RightTurn is { Dedicated: false } sharedRight)
                                    {
                                        var rightTurns = sharedRight.Movements.Where(period => period.Turn == SignalTurn.Right).ToArray();
                                        var demand = movement.Demand - rightTurns.Sum(period => period.Demand);
                                        var delay = (movement.Delay * movement.Demand -
                                            rightTurns.Sum(period => period.AccessDelay!.Value * period.Demand)) / demand;
                                        Near(demand, 3);
                                        Near(movement.Capacity - rightTurns.Sum(period => period.Capacity), 4);
                                        Near(delay, 5);
                                        Near(movement.ProgressionFactor, 10);
                                        if (SignalAnalysis.Los(delay) != row[11])
                                            throw new InvalidOperationException($"{fieldLabel} 직진 서비스수준 불일치");
                                        continue;
                                    }
                                    var plan = project.Approaches.Single(item => item.Direction == approach.Direction);
                                    var directionalDemand = movement.Turns == turn ? movement.Demand : plan.Volume(turn).Equivalent(plan.Phf);
                                    Near(directionalDemand, 3);
                                    Near(movement.Turns == turn ? movement.Capacity :
                                        movement.Capacity * directionalDemand / movement.Demand, 4);
                                    Near(movement.Delay, 5);
                                    Near(movement.Green, 6);
                                    Near(movement.UniformDelay, 7);
                                    Near(movement.IncrementalDelay, 8);
                                    Near(movement.QueueDelay, 9);
                                    Near(movement.ProgressionFactor, 10);
                                    los = movement.Los;
                                }
                            }
                        }
                        if (los != row[11])
                            throw new InvalidOperationException($"{fieldLabel} 서비스수준 {los} / {row[11]}");
                    }
                }
            }
        }
        finally
        {
            temp.Delete(recursive: true);
        }
        Console.WriteLine($"신호교차로 {label} 녹색신호 도착률 KHCS 베타 {cases.Length}건, 수치 {numericFields}개 일치 · 최대 오차 {maxError:G3}");
    }

    private static void VerifySplitSharedQueueAreas(string fixtures)
    {
        var input = SignalFiles.Read(Path.Combine(fixtures, "split-common-arrival-single-high.khcs")) with
        {
            StartupLoss = 0, Extension = 0,
        };
        SignalLaneGroup Evaluate(double? arrival)
        {
            var plan = input with
            {
                Approaches = input.Approaches.Select(approach => approach.Direction == SignalDirection.Westbound
                    ? approach with { GreenArrival = arrival } : approach).ToArray(),
            };
            return SignalAnalysis.Calculate(plan).Approaches.Single(a => a.Direction == SignalDirection.Westbound).Groups.Single();
        }
        foreach (var (arrival, expected) in new (double?, double)[] { (null, 11.25), (.4, 11.25), (.6, 50d / 7), (0, 20), (1, 0) })
        {
            var group = Evaluate(arrival);
            if (Math.Abs(group.Capacity - 880) > 1e-9 ||
                Math.Abs(group.Delay - group.IncrementalDelay - expected) > 1e-9)
                throw new InvalidOperationException($"분리 공통 녹색의 차로군 용량·대기행렬 면적 수계산 불일치 (도착률 {arrival})");
        }
        SignalApproachResult Triple(string suffix) => SignalAnalysis.Calculate(
                SignalFiles.Read(Path.Combine(fixtures, $"split-common-arrival-triple{suffix}.khcs")))
            .Approaches.Single(approach => approach.Direction == SignalDirection.Westbound);
        var original = Triple("");
        var rotated = Triple("-start");
        const double capacity = 4400 * (28 + 8 + 12 - 3 * (2.3 - 2)) / 128;
        if (Math.Abs(original.Capacity - capacity) > 1e-9 || Math.Abs(rotated.Capacity - capacity) > 1e-9 ||
            original.Delay is not double originalDelay || rotated.Delay is not double rotatedDelay ||
            Math.Abs(originalDelay - rotatedDelay) > 1e-9)
            throw new InvalidOperationException("분리된 세 공통 녹색의 용량 또는 주기 시작점 변경 검증 실패");
    }

    private static void VerifyExclusiveRightArrivalIndependence(string fixtures, string prefix, string plan = "three",
        SignalDirection direction = SignalDirection.Eastbound)
    {
        var low = SignalFiles.Read(Path.Combine(fixtures, $"{prefix}-{plan}-low.khcs"));
        var high = SignalFiles.Read(Path.Combine(fixtures, $"{prefix}-{plan}-high.khcs"));
        static double ThroughDelay(SignalApproachResult result) =>
            result.Directions?.Single(movement => movement.Turn == SignalTurn.Through).Delay ??
            result.Groups.Single(group => group.Turns.HasFlag(SignalTurn.Through)).Delay;
        foreach (var calculate in new Func<SignalInput, SignalResult>[] { SignalAnalysis.Calculate, SignalAnalysis.CalculateKhcsBetaComparison })
        {
            var lowApproach = calculate(low).Approaches.Single(a => a.Direction == direction);
            var highApproach = calculate(high).Approaches.Single(a => a.Direction == direction);
            var lowRight = lowApproach.Groups.Single(group => group.Turns == SignalTurn.Right);
            var highRight = highApproach.Groups.Single(group => group.Turns == SignalTurn.Right);
            if (lowRight.Demand != highRight.Demand || lowRight.Capacity != highRight.Capacity ||
                lowRight.Delay != highRight.Delay || lowRight.ProgressionFactor != 1 || highRight.ProgressionFactor != 1 ||
                !lowRight.RightTurn!.Movements.SequenceEqual(highRight.RightTurn!.Movements) ||
                ThroughDelay(lowApproach) <= ThroughDelay(highApproach))
                throw new InvalidOperationException("전용 우회전과 직진의 녹색 도착률 독립성 확인 실패");
        }
    }

    private static void VerifySplitQueueAreas(string fixtures)
    {
        var input = SignalFiles.Read(Path.Combine(fixtures, "split-arrival-short-high.khcs")) with { StartupLoss = 0, Extension = 0 };
        SignalLaneGroup Evaluate(SignalInput plan, double demand, double? arrival, double queue = 0)
        {
            plan = plan with
            {
                Approaches = plan.Approaches.Select(a => a.Direction == SignalDirection.Westbound
                    ? a with { Through = new(demand), Phf = 1, GreenArrival = arrival, Lanes = [a.Lanes.Single() with { Queue = queue }] }
                    : a).ToArray(),
            };
            return SignalAnalysis.Calculate(plan).Approaches.Single(a => a.Direction == SignalDirection.Westbound).Groups.Single();
        }

        static void Near(double actual, double expected, string label)
        {
            if (!double.IsFinite(actual) || Math.Abs(actual - expected) > 1e-9)
                throw new InvalidOperationException($"{label}: {actual:R} / {expected:R}");
        }

        // Two 30-second red periods, separated by 28- and 12-second greens.
        var uniform = Evaluate(input, 440, null);
        Near(uniform.UniformDelay, 11.25, "균일도착 대기행렬 면적 / 도착 대수");
        Near(Evaluate(input, 440, .4).Delay, uniform.Delay, "녹색시간비와 도착률 일치");
        var early = Evaluate(input, 440, .6);
        Near(early.Capacity, 880, "분리 직진 용량");
        Near(early.Delay - early.IncrementalDelay, 50d / 7, "각 녹색에서 대기행렬 소거");
        Near(Evaluate(input, 440, 0).ProgressionFactor * uniform.UniformDelay, 20, "적색 시간에만 도착");
        Near(Evaluate(input, 440, 1).ProgressionFactor, 0, "녹색 시간에만 도착");
        var shifted = Evaluate(input with { StartupLoss = 2, Extension = 2 }, 440, 1);
        Near(shifted.Delay - shifted.IncrementalDelay, .2, "표시 녹색에서 2초 동안 출발 대기");

        // At capacity, the 12-second green leaves a residual of 14,080 / 3,600 pc.
        var carry = Evaluate(input, 880, .2);
        Near(carry.Delay - carry.IncrementalDelay, 28, "다음 녹색으로 잔류하는 대기행렬");
        var rotated = input with { Stages = [..input.Stages.Skip(2), ..input.Stages.Take(2)] };
        Near(Evaluate(rotated, 880, .2).Delay, carry.Delay, "순환 시작점 변경");
        var over = Evaluate(input, 1100, .2);
        Near(over.Delay - over.IncrementalDelay, carry.UniformDelay + 1.25 * (28 - carry.UniformDelay),
            "식 8-12의 과포화 보정");
        var queued = Evaluate(input, 440, .6, 20);
        var fraction = 20 / 440d / .25;
        var expected = fraction * (carry.UniformDelay + 50d / 7 - uniform.UniformDelay) +
            (1 - fraction) * (50d / 7 + early.IncrementalDelay) + queued.QueueDelay;
        Near(queued.Delay, expected, "초기대기 소거 전후 지체");
        Console.WriteLine("신호교차로 분리 직진 기본 분석 · 대기행렬 수계산, 과포화, 초기대기, 주기 시작점 통과");
    }
}
