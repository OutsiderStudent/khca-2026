using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void CheckFiveLegArrivalEndpoints(string directory)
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

    private static void CheckFiveLegApproachPrecision(string directory)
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

    private static void CheckFiveLegTimingPrecision(string directory)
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

    private static void CheckFiveLegClearanceSettings(string directory)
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

    private static void CheckFiveLegOpposingLanes(string directory)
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

    private static void CheckFiveLegExclusiveRightStorage(string directory)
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

    private static void CheckFiveLegSharedRightStorage(string directory, int caseCount)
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

    private static void CheckFiveLegManualPooledBranch(string directory)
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

    private static void CheckFiveLegManualRestrictedBranch(string directory)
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

    private static void CheckSixLegBetaCommonAndTimedBranch(string directory)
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

    private static void CheckSixLegManualCommonAndTimedBranch(string directory)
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

    private static void CheckFiveLegManualTimedSharedThrough(string directory)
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

    private static void CheckFiveLegManualSeparatedBranch(string directory)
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

    private static int CheckFiveLegExchangeStages(IGrouping<string, string[]> sample, ILookup<(string, string), string[]> movements,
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

    private static void CheckFiveLegComparisonCases(string group, string[] exchangeCases, string fiveLegFolder, string[] args)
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
    private static int CheckFiveLegMovements(SignalResult result, string csv, string fixture) =>
        CheckFiveLegMovementRows(result, File.ReadLines(csv).Skip(1).Select(row => row.Split(',')).ToArray(), fixture);

    private static int CheckFiveLegMovementRows(SignalResult result, string[][] expected, string fixture)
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
}
