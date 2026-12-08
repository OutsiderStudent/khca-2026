using System.Globalization;
using Khcm.Edition2026;

internal static class RoundaboutBetaChecks
{
    public static void VerifyGeometryInput(string folder)
    {
        var samples = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(samples.Count == 12, "회전교차로 도로 조건 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-roundabout-geometry-");
        try
        {
            var project = Path.Combine(scratch.FullName, "geometry.khcm26");
            var exchange = Path.Combine(scratch.FullName, "geometry.khcs");
            foreach (var sample in samples)
            {
                var file = sample.Key + ".khcs";
                var input = RoundaboutFiles.Read(Path.Combine(folder, file));
                var betaSaved = RoundaboutFiles.Read(Path.Combine(folder, "BetaSaved", file));
                RoundaboutFiles.Write(project, input);
                var restored = RoundaboutFiles.Read(project);
                RoundaboutFiles.WriteOfficial(exchange, restored);
                var exported = RoundaboutFiles.Read(exchange);
                foreach (var snapshot in new[] { restored, exported, betaSaved })
                {
                    Check(snapshot.CirculatingLanes == input.CirculatingLanes &&
                        snapshot.Approaches.Select(Fields).SequenceEqual(input.Approaches.Select(Fields)),
                        sample.Key + " 회전차로 수·접근로 폭·분리섬 보존");
                }
                if (sample.Key.EndsWith("-no-lane-rows", StringComparison.Ordinal))
                {
                    var defaultWidth = betaSaved.Approaches[0].Lanes!.Select(lane => lane.Width);
                    Check(input.Approaches[0].Lanes is null && defaultWidth.All(width => width == 3.5) &&
                        exported.Approaches[0].Lanes!.Select(lane => lane.Width).SequenceEqual(defaultWidth),
                        sample.Key + " 접근로 폭과 기본 진입차로 폭 구분");
                }
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", betaSaved) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = RoundaboutAnalysis.CalculateBetaComparison(value);
                    var label = $"{sample.Key} {stage}";
                    Near(result.Delay, expected["OverallDelay"], label + " 교차로 평균제어지체");
                    Check(result.Los == expected["OverallLOS"], label + " 교차로 서비스수준");
                    foreach (var row in Records(expected["ApproachResults"]))
                    {
                        var approach = result.Approaches[int.Parse(row[0], CultureInfo.InvariantCulture) - 1];
                        Near(approach.Conflict, row[3], $"{label} 접근로 {row[0]} 상충교통량");
                        Near(approach.Lanes.Sum(lane => lane.Capacity), row[4], $"{label} 접근로 {row[0]} 진입용량");
                        Near(approach.Delay, row[9], $"{label} 접근로 {row[0]} 지체");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제11장 회전교차로 도로 조건 {samples.Count}건 · 자체·KHCS 파일 왕복 및 베타 결과 대조 통과");

        static (double Width, bool Splitter) Fields(RoundaboutApproach approach) => (approach.ApproachWidth, approach.HasSplitterIsland);
    }

    public static void VerifyInputExchange(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 17, "명칭·교통량·기본 수치 입력 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-roundabout-input-");
        try
        {
            var project = Path.Combine(scratch.FullName, "roundabout.khcm26");
            var exchange = Path.Combine(scratch.FullName, "roundabout.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key + ".khcs";
                var input = RoundaboutFiles.Read(Path.Combine(folder, "input", name));
                var beta = RoundaboutFiles.Read(Path.Combine(folder, "beta", name));
                RoundaboutFiles.Write(project, input);
                var restored = RoundaboutFiles.Read(project);
                RoundaboutFiles.WriteOfficial(exchange, restored);
                var exported = RoundaboutFiles.Read(exchange);
                foreach (var value in new[] { restored, exported })
                    Check(value with { Approaches = input.Approaches } == input &&
                        value.Approaches.Select(Names).SequenceEqual(input.Approaches.Select(Names)),
                        $"{name} 자체 프로젝트·KHCS 파일의 명칭과 기본 수치");
                Check(beta.Diameter == input.Diameter && beta.PeakHourFactor == input.PeakHourFactor &&
                    beta.HeavyEquivalent == input.HeavyEquivalent && beta.Period == input.Period, $"{name} 베타의 기본 수치");
                Check(beta.Name == input.Name.Trim() && beta.Approaches.Select(Names).SequenceEqual(
                    input.Approaches.Select(approach => (approach.Name.TrimEnd(), approach.FromName.Trim(), approach.ToName.Trim()))),
                    $"{name} 베타의 명칭 보존·공백 처리");
                Check((RoundaboutFiles.KhcsNameNotice(exported) is not null) == (sample.Key == "names-space"), $"{name} 명칭 안내");
                var movements = input.Approaches[0].Movements;
                if (sample.Key.StartsWith("mv-", StringComparison.Ordinal))
                {
                    var movement = movements.Single(move => move.Destination == 1 && !move.Bypass);
                    var betaMovement = beta.Approaches[0].Movements.Single(move => move.Destination == 1 && !move.Bypass);
                    Check(movement == betaMovement && exported.Approaches[0].Movements.Contains(movement),
                        $"{name} 이동류별 승용차와 중차량 보존");
                }
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", beta) })
                {
                    var raw = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = RoundaboutAnalysis.CalculateBetaComparison(value);
                    Near(result.Delay, raw["OverallDelay"], $"{name} {stage} 교차로 지체");
                    Check(result.Los == raw["OverallLOS"], $"{name} {stage} 교차로 서비스수준");
                    foreach (var row in Records(raw["ApproachResults"]))
                    {
                        var approach = result.Approaches[int.Parse(row[0], CultureInfo.InvariantCulture) - 1];
                        Near(approach.Conflict, row[3], $"{name} {stage} 진입로 상충교통량");
                        Near(approach.Lanes.Sum(lane => lane.Capacity), row[4], $"{name} {stage} 진입로 용량");
                        Near(approach.Delay, row[9], $"{name} {stage} 진입로 지체");
                    }
                    foreach (var row in Records(raw["RoundaboutLanes"]))
                    {
                        var laneName = row[1] == "Left" ? "왼쪽" : "오른쪽";
                        var lane = result.Approaches[int.Parse(row[0], CultureInfo.InvariantCulture) - 1].Lanes.Single(item => item.Lane == laneName);
                        Near(lane.Demand, row[2], $"{name} {stage} 진입차로 보정교통량");
                        Near(lane.Delay, row[7], $"{name} {stage} 진입차로 지체");
                        Check(lane.Los == row[8], $"{name} {stage} 진입차로 서비스수준");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제11장 회전교차로 명칭·교통량·기본 수치의 베타 교환 {cases.Count}건 일치");
        static (string, string, string) Names(RoundaboutApproach approach) => (approach.Name, approach.FromName, approach.ToName);
    }

    public static void Run(string folder)
    {
        VerifyBetaCorpus(folder, 94);
        VerifySaturationBoundaries(folder);
        VerifyPreciseDelayBoundaries(Path.Combine(folder, "PreciseDelay"));
        VerifyConvergence(Path.Combine(folder, "Convergence"));
        VerifyDisabledBypass();
        VerifyUTurnMarkings(folder);
    }

    private static void VerifyUTurnMarkings(string folder)
    {
        var input = RoundaboutFiles.Read(Path.Combine(folder, "synthetic-uturn-markings.khcm26"));
        var scratch = Directory.CreateTempSubdirectory("khcm-roundabout-uturn-markings-");
        try
        {
            var own = Path.Combine(scratch.FullName, "uturn.khcm26");
            var khcs = Path.Combine(scratch.FullName, "uturn.khcs");
            RoundaboutFiles.Write(own, input);
            RoundaboutFiles.WriteOfficial(khcs, RoundaboutFiles.Read(own));
            foreach (var snapshot in new[] { input, RoundaboutFiles.Read(own), RoundaboutFiles.Read(khcs) })
            {
                var result = RoundaboutAnalysis.Calculate(snapshot);
                Check(result.Volume == 311 && Math.Abs(result.Delay - 4.266171079311161) < 1e-10 && result.Los == "A",
                    "유턴 포함 합성 교차로의 beta.49 계산값");
                Check(input.Approaches.Zip(snapshot.Approaches).All(pair =>
                    pair.First.Lanes![0].UTurn == pair.Second.Lanes![0].UTurn &&
                    pair.First.Lanes[0].Destinations.SequenceEqual(pair.Second.Lanes[0].Destinations)),
                    "유턴 포함 합성 차로의 두 형식 저장 왕복");
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine("회전교차로 유턴 포함 합성 파일 · .khcm26 및 .khcs · 311대/시 · 4.2661710793초/대 A");
    }

    private static void VerifyDisabledBypass()
    {
        var scratch = Directory.CreateTempSubdirectory("khcm-roundabout-disabled-bypass-");
        try
        {
            var path = Path.Combine(scratch.FullName, "roundabout.khcm26");
            for (var example = 1; example <= 2; example++)
            {
                var input = RoundaboutExamples.Load(example);
                var approaches = input.Approaches.ToArray();
                var index = Array.FindIndex(approaches, road => road.Bypass != RoundaboutBypass.None);
                var original = approaches[index];
                approaches[index] = original with { Bypass = RoundaboutBypass.None };
                RoundaboutFiles.Write(path, input with { Approaches = approaches });
                var restored = RoundaboutFiles.Read(path);
                Check(restored.Approaches[index].Movements.SequenceEqual(original.Movements), "꺼진 우회로 교통량 자체 파일 보존");

                var bypass = original.Movements.Single(move => move.Bypass);
                var regular = original.Movements.Single(move => !move.Bypass && move.Destination == bypass.Destination);
                approaches[index] = approaches[index] with
                {
                    Movements = original.Movements.Where(move => !move.Bypass).Select(move => move == regular
                        ? new RoundaboutMovement(move.Destination, move.Passenger + bypass.Passenger, move.Heavy + bypass.Heavy)
                        : move).ToArray(),
                };
                var manual = input with { Approaches = approaches };
                var off = RoundaboutAnalysis.Calculate(restored);
                var baseline = RoundaboutAnalysis.Calculate(manual);
                Check(off.Volume == baseline.Volume && off.Delay == baseline.Delay && off.Los == baseline.Los &&
                    off.MaximumSaturation == baseline.MaximumSaturation && off.Approaches[index].Bypass is null &&
                    off.Approaches.Zip(baseline.Approaches).All(pair => pair.First.Conflict == pair.Second.Conflict &&
                        pair.First.Lanes.SequenceEqual(pair.Second.Lanes)) &&
                    off.CalculationNotices.Any(notice => notice.Detail.Contains("회전부 우회전 교통량에 합산했습니다", StringComparison.Ordinal)),
                    "꺼진 우회로의 승용차·중차량 합산 결과가 수동 합산 입력과 일치");

                var noRegular = restored.Approaches.ToArray();
                noRegular[index] = noRegular[index] with { Movements = original.Movements.Where(move => move != regular).ToArray() };
                var added = noRegular[index].AnalysisMovements().Single(move => move.Destination == bypass.Destination);
                Check(added == bypass with { Bypass = false }, "같은 진출로의 일반 이동이 없으면 회전부 이동으로 추가");

                noRegular[bypass.Destination] = noRegular[bypass.Destination] with { Operation = RoundaboutApproachOperation.EntryOnly };
                var restricted = RoundaboutAnalysis.Calculate(restored with { Approaches = noRegular });
                Check(restricted.CalculationNotices.Any(notice => notice.Summary == "진입·진출 전용 이동 제외") &&
                    restricted.Volume < off.Volume, "회전부 합산 뒤에 진입·진출 전용 이동을 제외");

                CheckBlocked(() => RoundaboutAnalysis.CalculateBetaComparison(restored),
                    $"우회로가 꺼진 접근로 {index + 1}에 우회로 교통량이 있어 KHCS 베타 비교를 할 수 없습니다. 우회로 행을 지우거나 우회로를 켜세요.");
                CheckBlocked(() => RoundaboutFiles.WriteOfficial(Path.ChangeExtension(path, ".khcs"), restored),
                    $"우회로가 꺼진 접근로 {index + 1}에 우회로 교통량이 있어 KHCS 변환을 할 수 없습니다. 우회로 행을 지우거나 우회로를 켜세요.");

                var reenabled = restored.Approaches.ToArray();
                reenabled[index] = reenabled[index] with { Bypass = original.Bypass };
                var on = RoundaboutAnalysis.Calculate(restored with { Approaches = reenabled });
                var expectedOn = RoundaboutAnalysis.Calculate(input);
                Check(on.Volume == off.Volume && on.Volume == expectedOn.Volume && on.Delay == expectedOn.Delay &&
                    on.Approaches[index].Bypass == expectedOn.Approaches[index].Bypass,
                    "우회로를 다시 켜면 저장한 우회로 교통량이 원래와 동일하게 반영");
                Console.WriteLine($"제11장 예제 {example} · 합산 {off.Volume:R}대/시, {off.Delay:F8}초/대 {off.Los} · 복원 {on.Delay:F8}초/대 {on.Los}");
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine("제11장 양보형·비양보형 우회로 끄기·저장·다시 켜기 검증 통과");

        static void CheckBlocked(Action action, string expected)
        {
            try { action(); }
            catch (InvalidDataException error)
            {
                Check(error.Message == expected, "KHCS 변환·베타 비교 중단 사유와 해결 방법");
                return;
            }
            throw new InvalidOperationException("꺼진 우회로의 교통량이 있는데 KHCS 기능을 실행했습니다.");
        }
    }

    // RB-11 (slowly damped alternation, stopped at 60 passes) and RB-19 (period-two alternation) from the KHCS 24
    // comparison (synthetic inputs). The lane-entry iteration must return a consistent state: the fixed point, the same
    // for any damping weight or starting share in the independent review of 2026-12-05.
    private static void VerifyConvergence(string folder)
    {
        foreach (var (name, delay, wholePass, residualPass) in new[] { ("RB-11", 222.1516, 12, 28), ("RB-19", 354.2357, 17, 31) })
        {
            var result = RoundaboutAnalysis.Calculate(RoundaboutFiles.Read(Path.Combine(folder, name + ".khcm26")));
            Check(result.Converged && result.EntryResidual <= RoundaboutAnalysis.EntryResidualTolerance &&
                result.Iterations <= 40, $"{name} 차로별 진입 반복 수렴 · {result.Iterations}회 · 잔차 {result.EntryResidual:R}");
            Check(Math.Abs(result.Delay - delay) <= .005 && result.Los == "F" && RoundaboutAnalysis.LosText(result) == "F",
                $"{name} 고정점 평균제어지체 · 자체판 {result.Delay:R}, 기준 {delay}");
            Check(result.HandbookWholeCapacityPass == wholePass && result.Iterations == residualPass,
                $"{name} 편람 일의 자리 일치 {result.HandbookWholeCapacityPass}회 · 잔차 종료 {result.Iterations}회");
            Check(!result.Notices.Any(notice => notice.Contains("수렴하지", StringComparison.Ordinal)), $"{name} 미수렴 안내 없음");
        }
        var input = RoundaboutFiles.Read(Path.Combine(folder, "RB-19.khcm26"));
        var beta = RoundaboutAnalysis.CalculateBetaComparison(input);
        var ap4 = beta.Approaches[3];
        Check(beta.Iterations == 60 && !beta.Converged && beta.Los == "F" &&
            Math.Abs(beta.Delay - 1313.34) <= .01 &&
            Math.Abs(ap4.Lanes[0].Capacity - 122.60) <= .01 &&
            Math.Abs(ap4.Lanes[1].Capacity - 225.21) <= .01,
            $"RB-19 베타 비교 상한 · {beta.Iterations}회 · 지체 {beta.Delay:R} · AP4 용량 {ap4.Lanes[0].Capacity:R}/{ap4.Lanes[1].Capacity:R}");
        VerifyLaneWidthNotice(input);
        var first = RoundaboutAnalysis.Calculate(input, maximumPasses: 1);
        var limited = RoundaboutAnalysis.Calculate(input, maximumPasses: 2);
        var lanes = limited.Approaches.SelectMany(approach => approach.Lanes);
        var expectedResidual = first.Approaches.SelectMany(approach => approach.Lanes)
            .Zip(lanes, (before, current) => Math.Abs(
                Math.Min(before.Demand, before.Capacity) - Math.Min(current.Demand, current.Capacity)))
            .Max();
        Check(!first.Converged && first.Iterations == 1 &&
            first.Approaches.All(approach => approach.Conflict == approach.InitialConflict),
            "RB-19 첫 회에서 상한에 도달하면 제한 전의 평가 상태를 반환");
        Check(!limited.Converged && limited.Iterations == 2 && RoundaboutAnalysis.LosText(limited).EndsWith("(미수렴)") &&
            expectedResidual > RoundaboutAnalysis.EntryResidualTolerance &&
            Math.Abs(limited.EntryResidual - expectedResidual) <= 1e-9,
            $"RB-19 상한 도달 시 반환 상태의 잔차 표시 · 실제 {limited.EntryResidual:R} · 기대 {expectedResidual:R}");
        Console.WriteLine("제11장 차로별 진입 반복 고정점 · RB-11 222.15 F · RB-19 354.24 F · 상한 도달 잔차 확인");
    }

    private static void VerifyLaneWidthNotice(RoundaboutInput input)
    {
        var approaches = input.Approaches.ToArray();
        var lanes = (approaches[0].Lanes ?? RoundaboutFiles.DefaultLanes(0, approaches.Length, approaches[0])).ToArray();
        lanes[0] = lanes[0] with { Width = 3.25 };
        lanes[1] = lanes[1] with { Width = 3.55 };
        approaches[0] = approaches[0] with { Lanes = lanes };
        var fractional = input with { Approaches = approaches };

        var scratch = Directory.CreateTempSubdirectory("khcm-roundabout-width-");
        try
        {
            var project = Path.Combine(scratch.FullName, "width.khcm26");
            var exchange = Path.Combine(scratch.FullName, "width.khcs");
            RoundaboutFiles.Write(project, fractional);
            var saved = RoundaboutFiles.Read(project);
            RoundaboutFiles.WriteOfficial(exchange, saved);
            var converted = RoundaboutFiles.Read(exchange);
            foreach (var value in new[] { saved, converted })
            {
                var notice = RoundaboutFiles.KhcsLaneWidthNotice(value);
                Check(value.Approaches[0].Lanes!.Select(lane => lane.Width).SequenceEqual([3.25, 3.55]) &&
                    notice?.Contains("AP1 1차로  3.25 → 3.30 m", StringComparison.Ordinal) == true &&
                    notice.Contains("AP1 2차로  3.55 → 3.60 m", StringComparison.Ordinal),
                    "KHCS 차로폭 교환 경고와 두 형식의 저장 정밀도 보존");
            }
            Check(RoundaboutFiles.KhcsLaneWidthNotice(input) is null, "소수 첫째 자리 차로폭의 경우 변환 경고 없음");
        }
        finally { scratch.Delete(true); }
    }

    private static void VerifyBetaCorpus(string folder, int expectedCases, string? betaSavedFolder = null)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).GroupBy(row => row[0]).ToArray();
        Check(cases.Length == expectedCases, "베타 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-roundabout-beta-");
        var approaches = 0;
        var lanes = 0;
        var bypasses = 0;
        try
        {
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var expected = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopened = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(expected.Count == 4 && reopened.Count == 4 &&
                    (betaSavedFolder is not null || reopened.All(row => expected[row.Key] == row.Value)),
                    name + " 베타 재저장·재열기 결과");
                var input = RoundaboutFiles.Read(Path.Combine(folder, name + ".khcs"));
                var project = Path.Combine(work.FullName, "roundabout.khcm26");
                var exchange = Path.Combine(work.FullName, "roundabout.khcs");
                RoundaboutFiles.Write(project, input);
                RoundaboutFiles.WriteOfficial(exchange, RoundaboutFiles.Read(project));
                Compare(RoundaboutFiles.Read(exchange), expected);
                if (betaSavedFolder is not null)
                    Compare(RoundaboutFiles.Read(Path.Combine(betaSavedFolder, name + ".khcs")), reopened);

                void Compare(RoundaboutInput value, Dictionary<string, string> raw)
                {
                    var result = RoundaboutAnalysis.CalculateBetaComparison(value);
                    Near(result.Delay, raw["OverallDelay"], name + " 교차로 평균제어지체");
                    Check(result.Los == raw["OverallLOS"], name + " 교차로 서비스수준");

                    var expectedApproaches = Records(raw["ApproachResults"]);
                    Check(result.Approaches.Count == expectedApproaches.Length, name + " 접근로 수");
                    foreach (var row in expectedApproaches)
                    {
                        var index = int.Parse(row[0], CultureInfo.InvariantCulture) - 1;
                        var approach = result.Approaches[index];
                        var label = $"{name} 접근로 {index + 1}";
                        var entryVehicles = approach.Lanes.Sum(lane => lane.Vehicles);
                        var entryDelay = approach.Lanes.Count == 1 ? approach.Lanes[0].Delay
                            : entryVehicles == 0 ? 0 : approach.Lanes.Sum(lane => lane.Delay * lane.Vehicles) / entryVehicles;
                        double[] entryValues = [approach.Lanes.Sum(lane => lane.Demand), entryVehicles, approach.Conflict,
                            approach.Lanes.Sum(lane => lane.Capacity), approach.PedestrianFactor, approach.Saturation, entryDelay];
                        for (var i = 0; i < entryValues.Length; i++)
                            Near(entryValues[i], row[i + 1], label + $" 진입 항목 {i + 1}");
                        Near(approach.Delay, row[9], label + " 우회로 포함 지체");
                        Check(approach.Los == row[10], label + " 우회로 포함 서비스수준");
                        Check((approach.Bypass is not null) == bool.Parse(row[11]), label + " 우회로 여부");
                        approaches++;
                        if (approach.Bypass is not { } bypass) continue;
                        double[] bypassValues = [bypass.Demand, bypass.Vehicles, approach.BypassConflict!.Value,
                            approach.BypassPedestrianFactor!.Value, bypass.Capacity, bypass.CapacityVehicles, bypass.Delay];
                        for (var i = 0; i < bypassValues.Length; i++)
                            Near(bypassValues[i], row[i + 12], label + $" 우회로 항목 {i + 1}");
                        Check(bypass.Los == row[19], label + " 우회로 서비스수준");
                        bypasses++;
                    }

                    var expectedLanes = Records(raw["RoundaboutLanes"]);
                    Check(result.Approaches.Sum(approach => approach.Lanes.Count) == expectedLanes.Length, name + " 진입차로 수");
                    foreach (var row in expectedLanes)
                    {
                        var index = int.Parse(row[0], CultureInfo.InvariantCulture) - 1;
                        var laneName = row[1] switch { "Left" => "왼쪽", "Right" => "오른쪽", _ => "진입" };
                        var lane = result.Approaches[index].Lanes.Single(candidate => candidate.Lane == laneName);
                        var label = $"{name} 접근로 {index + 1} {laneName}";
                        double[] values = [lane.Demand, lane.Vehicles, lane.Capacity, lane.CapacityVehicles, lane.Saturation, lane.Delay];
                        for (var i = 0; i < values.Length; i++) Near(values[i], row[i + 2], label + $" 차로 항목 {i + 1}");
                        Check(lane.Los == row[8], label + " 차로 서비스수준");
                        lanes++;
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제11장 KHCS 베타 비교 {cases.Length}건 · 접근로 {approaches}개 · 진입차로 {lanes}개 · 우회로 {bypasses}개");
    }

    private static void VerifySaturationBoundaries(string folder)
    {
        var manualExample = RoundaboutFiles.Read(Path.Combine(folder, "manual-example-1.khcs"));
        var example = RoundaboutAnalysis.CalculateBetaComparison(manualExample).Approaches[0];
        Near(example.Conflict, "676.84210526315792", "예제 1 베타 표시 상충량");
        Near(example.CapacityConflict!.Value, "602.3589108651681", "예제 1 용량 계산에 적용한 상충량");
        var saturated = RoundaboutFiles.Read(Path.Combine(folder, "lane-1500.khcs"));
        Near(RoundaboutAnalysis.CalculateBetaComparison(saturated).Approaches[2].CapacityConflict!.Value, "1500",
            "베타의 접근로 단위 과포화 반복");
        Near(RoundaboutAnalysis.Calculate(saturated).Approaches[2].CapacityConflict!.Value, "1320",
            "편람의 차로 단위 과포화 반복");
        foreach (var (facility, capacity) in new[] { ("mini", 1055), ("left", 1320), ("bypass", 1430) })
        foreach (var position in new[] { "below", "exact", "above" })
        {
            var name = $"capacity-{facility}-{position}";
            var input = RoundaboutFiles.Read(Path.Combine(folder, name + ".khcs"));
            var result = RoundaboutAnalysis.Calculate(input);
            var approach = result.Approaches[0];
            var lane = approach.Bypass ?? approach.Lanes[0];
            var beta = RoundaboutAnalysis.CalculateBetaComparison(input);
            var betaApproach = beta.Approaches[0];
            var betaLane = betaApproach.Bypass ?? betaApproach.Lanes[0];
            Check(lane.Capacity == capacity, name + " 편람 용량");
            Check(position switch
            {
                "below" => lane.Saturation < 1,
                "exact" => lane.Saturation == 1,
                _ => lane.Saturation > 1
            }, name + " 편람 포화도 경계");
            Check(lane.Los == (position == "above" ? "F" : "E") && approach.Los == lane.Los,
                name + " 편람 차로 및 접근로 서비스수준");
            Near(lane.Delay, betaLane.Delay.ToString("R", CultureInfo.InvariantCulture), name + " 대상 차로 지체");
            Near(result.Delay, beta.Delay.ToString("R", CultureInfo.InvariantCulture), name + " 교차로 지체");
            Check(result.Los == beta.Los && lane.Los == betaLane.Los, name + " 교차로 및 차로 서비스수준 비교");
            Check(betaApproach.Los == (facility == "bypass" && position == "above" ? "E" : approach.Los),
                name + " 베타 접근로 서비스수준");
        }
    }

    private static void VerifyPreciseDelayBoundaries(string folder)
    {
        var directory = Path.Combine(folder, "input");
        int[] thresholds = [10, 15, 25, 35, 50];
        foreach (var (facility, capacity) in new[] { ("mini", 1055), ("left", 1320), ("bypass", 1430) })
            for (var level = 0; level < thresholds.Length; level++)
                foreach (var relation in new[] { "below", "exact", "above" })
                {
                    var grade = (char)('A' + level);
                    var name = $"{facility}-{grade}-{relation}";
                    var input = RoundaboutFiles.Read(Path.Combine(directory, name + ".khcs"));
                    var result = RoundaboutAnalysis.Calculate(input);
                    var approach = result.Approaches[0];
                    var lane = approach.Bypass ?? approach.Lanes[0];
                    var expected = (relation == "above" ? (char)(grade + 1) : grade).ToString();
                    Check(lane.Capacity == capacity && lane.Saturation < 1, name + " 대상 차로 수용 한도");
                    Check(Math.Abs(lane.Delay - thresholds[level]) < 1e-8, name + " 식 11-6 지체 경계");
                    var normalizedExpected = ((char)(grade + (decimal.Round((decimal)lane.Delay, 9) > thresholds[level] ? 1 : 0))).ToString();
                    Check(lane.Los == normalizedExpected && approach.Los == normalizedExpected && result.Los == normalizedExpected,
                        name + " 차로·접근로·교차로 서비스수준");
                    if (normalizedExpected != expected)
                        Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 회전교차로 {name} · {lane.Delay:R} · {expected} → {normalizedExpected}"));
                }
        VerifyBetaCorpus(directory, 45, Path.Combine(folder, "beta"));
        var grades = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).Where(row => row[2] == "OverallLOS").ToLookup(row => row[0]);
        var changedOnSave = grades.Count(group => group.Select(row => row[3]).Distinct().Count() > 1);
        Check(changedOnSave == 8, "KHCS 재저장 시 입력 자릿수에 따른 교차로 등급 변경");
        Console.WriteLine("제11장 진입차로·우회로의 지체 정밀 경계 45건 · 표 11-4의 A~E");
    }

    private static string[][] Records(string rows) => rows.Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(row => row.Split('|')).ToArray();

    private static void Near(double actual, string reference, string label)
    {
        var expected = double.Parse(reference, CultureInfo.InvariantCulture);
        Check(Math.Abs(actual - expected) <= Math.Max(1e-9, Math.Abs(expected) * 1e-12),
            $"{label} · 자체판 {actual:R}, 베타 {expected:R}");
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("제11장 " + label);
    }
}
