using System.Globalization;
using Khcm.Edition2026;

internal static class UnsignalizedBetaChecks
{
    public static void Run(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).GroupBy(row => row[0]).ToArray();
        Check(cases.Length == 56, "양방향 정지 베타 사례 수");
        var working = Directory.CreateTempSubdirectory("khcm26-stop-beta-");
        var comparedMovements = 0;
        var comparedGroups = 0;
        try
        {
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var expected = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                Check(sample.Count() == expected.Count * 2 &&
                    sample.Where(row => row[1] == "reopen").All(row => expected[row[2]] == row[3]),
                    name + " 베타 파일 재열기");
                var input = UnsignalizedFiles.Read(Path.Combine(folder, name + ".khcs"));
                var project = Path.Combine(working.FullName, "stop.khcm26");
                var exchange = Path.Combine(working.FullName, "stop.khcs");
                UnsignalizedFiles.Write(project, input);
                UnsignalizedFiles.WriteOfficial(exchange, UnsignalizedFiles.Read(project));
                var imported = UnsignalizedFiles.Read(exchange);
                Check(imported.Hours == input.Hours, name + " 분석시간 왕복");
                var result = UnsignalizedAnalysis.CalculateBetaComparison(imported);
                Near(result.Adjusted, expected["TotalVolume"], name + " 보정교통량");
                Near(result.WorstDelay ?? 0, expected["WorstDelay"], name + " 최대 운영지체");
                Near(result.WeightedDelay ?? 0, expected["WeightedDelay"], name + " 수요 가중 지체");
                Check(result.Grade == Grade(expected["OverallLos"]), name + " 교차로 서비스수준");

                var movementRows = Records(expected["Movements"]);
                Check(result.Movements.Length == movementRows.Length, name + " 이동류 수");
                foreach (var row in movementRows)
                {
                    var arm = (Approach)(int.Parse(row[0], CultureInfo.InvariantCulture) - 1);
                    var turn = Enum.Parse<Turn>(row[1]);
                    var movement = result.Movements.Single(candidate => candidate.Source == arm && candidate.Turn == turn);
                    var label = $"{name} {arm} {turn}";
                    var analyzed = bool.Parse(row[2]);
                    Near(movement.Demand.Adjusted, row[3], label + " 보정교통량");
                    Check(movement.Conflict.HasValue == analyzed, label + " 평가 대상 여부");
                    if (!analyzed) continue;
                    Near(movement.Conflict!.Value, row[4], label + " 상충교통량");
                    Near(movement.Critical!.Value, row[5], label + " 임계간격");
                    Near(movement.FollowUp!.Value, row[6], label + " 추종시간");
                    Near(movement.Potential!.Value, row[7], label + " 잠재용량");
                    Near(movement.Impedance!.Value, row[8], label + " 저항계수");
                    Near(movement.Capacity!.Value, row[9], label + " 실제용량");
                    if (movement.Capacity > 0)
                    {
                        Near(movement.Delay ?? double.NaN, row[10], label + " 운영지체");
                        Check(movement.Grade == Grade(row[11]), label + " 서비스수준");
                    }
                    comparedMovements++;
                }

                var laneRows = Records(expected["LaneGroups"]);
                Check(result.LaneGroups.Length == laneRows.Length, name + " 차로군 수");
                foreach (var row in laneRows)
                {
                    var arm = (Approach)(int.Parse(row[0], CultureInfo.InvariantCulture) - 1);
                    var turns = row[1].Split('+').Select(Enum.Parse<Turn>);
                    var lane = result.LaneGroups.Single(candidate => candidate.Source == arm && candidate.Turns.SequenceEqual(turns));
                    var label = $"{name} {arm} {row[1]}";
                    Near(lane.Demand, row[2], label + " 차로군 수요");
                    Near(lane.Capacity, row[3], label + " 차로군 용량");
                    Near(lane.Delay, row[4], label + " 차로군 운영지체");
                    Check(lane.Grade == Grade(row[5]), label + " 차로군 서비스수준");
                    comparedGroups++;
                }
            }

            foreach (var (limit, lower, upper) in new[] { (10, "A", "B"), (15, "B", "C"), (25, "C", "D"), (35, "D", "E"), (50, "E", "F") })
            foreach (var side in new[] { "below", "near", "above" })
            {
                var name = $"delay-{limit}-{side}";
                var boundary = UnsignalizedFiles.Read(Path.Combine(folder, name + ".khcs"));
                var manual = UnsignalizedAnalysis.Calculate(boundary);
                var beta = UnsignalizedAnalysis.CalculateBetaComparison(boundary);
                var manualGrade = side == "above" ? upper : lower;
                var betaGrade = side == "below" ? lower : upper;
                Check(manual.Grade == manualGrade && manual.LaneGroups.Single().Grade == manualGrade &&
                    manual.Movements.Single(m => m.Source == Approach.East && m.Turn == Turn.Left).Grade == manualGrade,
                    name + " 편람 표 10-2 이동류·차로군·교차로 판정");
                Check(beta.Grade == betaGrade && beta.LaneGroups.Single().Grade == betaGrade &&
                    beta.Movements.Single(m => m.Source == Approach.East && m.Turn == Turn.Left).Grade == betaGrade,
                    name + " 베타 이동류·차로군·교차로 판정");
                if (side == "near")
                    Check(manual.WorstDelay <= limit && beta.WorstDelay > limit &&
                        Math.Abs(beta.WorstDelay!.Value - manual.WorstDelay!.Value) < 1e-12,
                        name + " 운영지체 산술 경계");
            }

            var saturation = UnsignalizedFiles.Read(Path.Combine(folder, "impedance-1440.khcs"));
            var stopped = UnsignalizedAnalysis.Calculate(saturation);
            Check(double.IsPositiveInfinity(stopped.WorstDelay!.Value) &&
                double.IsFinite(UnsignalizedAnalysis.CalculateBetaComparison(saturation).WorstDelay!.Value),
                "그림 10-9 기본값과 식 10-3 베타 비교의 용량 0 경계");
            Check(stopped.Notices.Any(notice => notice.Contains("동측 좌회전의 저항계수가 0", StringComparison.Ordinal)),
                "용량 0을 만든 상위 우선 이동류를 안내");
            var observedInput = UnsignalizedFiles.Read(Path.Combine(folder, "observed-exchange.khcs"));
            var approaches = observedInput.Approaches.ToArray();
            approaches[(int)Approach.East] = approaches[(int)Approach.East] with { RightmostThrough = new Traffic(120) };
            var comparison = UnsignalizedAnalysis.CalculateBetaComparison(observedInput with { Approaches = approaches });
            Check(comparison.Notices.Any(notice => notice.Contains("절반")) &&
                comparison.WorstDelay == UnsignalizedAnalysis.CalculateBetaComparison(observedInput).WorstDelay,
                "베타 비교는 별도 오른쪽 차로 관측값의 미적용을 표시");
        }
        finally { working.Delete(true); }
        Console.WriteLine($"제10장 양방향 정지 베타 대조 {cases.Length}건 · 분석 대상 이동류 {comparedMovements}개 · 차로군 {comparedGroups}개");
        VerifyUncontrolled(Path.Combine(folder, "Uncontrolled"));
        VerifyPrecisionBoundaries(Path.Combine(folder, "Precision"));
        foreach (var boundary in new[] { 60, 70 })
        {
            var input = UnsignalizedFiles.Read(Path.Combine(folder, "Uncontrolled", $"heavy-grade-{boundary}.khcs"));
            var actual = UnsignalizedAnalysis.Calculate(input);
            Check(actual.Notices.Any(notice => notice.Contains($"정확히 {boundary}%", StringComparison.Ordinal)),
                $"주도로 교통량 비율 {boundary}%에서 표에 따라 적용한 구간을 안내");
        }
    }

    private static void VerifyPrecisionBoundaries(string folder)
    {
        int[] delayLimits = [10, 15, 25, 35, 50];
        int[] volumeSteps = [320, 360, 400];
        var samples = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(row => row.Split(',', 4)).ToLookup(row => row[0]);
        Check(samples.Count == 30, "운영지체·보정교통량 정밀 경계 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm26-unsignal-precise-los-");
        try
        {
            foreach (var sample in samples)
            {
                var key = sample.Key.Split('-');
                var level = int.Parse(key[1], CultureInfo.InvariantCulture);
                var upper = key[2] == "above";
                var expected = ((char)('A' + level + (upper ? 1 : 0))).ToString();
                var file = sample.Key + ".khcs";
                var input = UnsignalizedFiles.Read(Path.Combine(folder, "input", file));
                var project = Path.Combine(scratch.FullName, "precision.khcm26");
                var exchange = Path.Combine(scratch.FullName, "precision.khcs");
                UnsignalizedFiles.Write(project, input);
                UnsignalizedFiles.WriteOfficial(exchange, UnsignalizedFiles.Read(project));
                var exported = UnsignalizedFiles.Read(exchange);
                Check(exported.Hours == input.Hours && exported.Approaches.SequenceEqual(input.Approaches),
                    sample.Key + " 분석시간과 이동류별 교통량의 자체·KHCS 교환");
                var manual = UnsignalizedAnalysis.Calculate(exported);
                if (key[0] == "stop")
                {
                    var delay = manual.WorstDelay!.Value;
                    var normalizedExpected = ((char)('A' + level + (decimal.Round((decimal)delay, 9) > delayLimits[level] ? 1 : 0))).ToString();
                    Check(Math.Abs(delay - delayLimits[level]) < 1e-7 && manual.Grade == normalizedExpected &&
                        manual.LaneGroups.Single().Grade == normalizedExpected &&
                        manual.Movements.Single(movement => movement.Demand.Observed > 0).Grade == normalizedExpected,
                        sample.Key + " 편람 표 10-2 차로군·이동류");
                    if (normalizedExpected != expected)
                        Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 비신호교차로 {sample.Key} · {delay:R} · {expected} → {normalizedExpected}"));
                }
                else
                    Check(manual.Grade == expected && manual.Adjusted == volumeSteps[level % 3] * (level + 1) +
                        (upper ? .2 : key[2] == "below" ? -.2 : 0) &&
                        manual.ConflictGrade == ((char)('A' + level)).ToString(),
                        sample.Key + " 편람 표 10-4 보정교통량 우선 판정");

                foreach (var (stage, value) in new[]
                {
                    ("open", exported), ("reopen", UnsignalizedFiles.Read(Path.Combine(folder, "beta", file))),
                })
                {
                    var raw = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var comparison = UnsignalizedAnalysis.CalculateBetaComparison(value);
                    var label = $"{sample.Key} {stage}";
                    Near(comparison.Adjusted, raw["TotalVolume"], label + " KHCS 보정교통량");
                    Check(comparison.Grade == Grade(raw["OverallLos"]), label + " KHCS 서비스수준");
                    if (key[0] == "stop")
                    {
                        Near(comparison.WorstDelay!.Value, raw["WorstDelay"], label + " KHCS 운영지체");
                        Near(comparison.WeightedDelay!.Value, raw["WeightedDelay"], label + " KHCS 가중평균 지체");
                        var group = Records(raw["LaneGroups"]).Single();
                        Check(comparison.LaneGroups.Single().Grade == Grade(group[5]), label + " KHCS 차로군 등급");
                    }
                    else
                    {
                        Near(comparison.Conflicts!.Value, raw["ConflictPerHour"], label + " KHCS 상충횟수");
                        Check(comparison.ConflictGrade == Grade(raw["LosByConflict"]), label + " KHCS 상충횟수 등급");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine("제10장 양방향 정지 운영지체 및 무통제 보정교통량 정밀 경계 30건 대조");
    }

    public static void VerifyRoadGeometry(string folder)
    {
        var samples = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(samples.Count == 8, "주·부도로 제원 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-stop-road-geometry-");
        try
        {
            var project = Path.Combine(scratch.FullName, "roads.khcm26");
            var exchange = Path.Combine(scratch.FullName, "roads.khcs");
            foreach (var sample in samples)
            {
                var name = sample.Key + ".khcs";
                var input = UnsignalizedFiles.Read(Path.Combine(folder, name));
                var betaSaved = UnsignalizedFiles.Read(Path.Combine(folder, "BetaSaved", name));
                UnsignalizedFiles.Write(project, input);
                var restored = UnsignalizedFiles.Read(project);
                UnsignalizedFiles.WriteOfficial(exchange, restored);
                var exported = UnsignalizedFiles.Read(exchange);
                Check(input.KhcsGeometry == restored.KhcsGeometry && input.KhcsGeometry == exported.KhcsGeometry,
                    sample.Key + " 도로 제원 자체·교환 파일 보존");
                var fractionalSpeed = sample.Key.EndsWith("-fractional", StringComparison.Ordinal);
                Check((UnsignalizedFiles.KhcsGeometryNotice(exported) is not null) == fractionalSpeed,
                    sample.Key + " 베타 속도 저장 안내");
                if (fractionalSpeed)
                    Check(betaSaved.KhcsGeometry == (input.KhcsGeometry! with { MajorSpeed = "", MinorSpeed = "" }),
                        sample.Key + " 베타의 소수 속도 빈칸과 폭원 보존");
                else
                    Check(betaSaved.KhcsGeometry == input.KhcsGeometry, sample.Key + " 베타의 도로 제원 보존");

                var manual = UnsignalizedAnalysis.Calculate(exported);
                var baseline = UnsignalizedAnalysis.Calculate(exported with { KhcsGeometry = null });
                Check(manual.Grade == baseline.Grade && manual.Conflicts == baseline.Conflicts && manual.WorstDelay == baseline.WorstDelay &&
                    manual.Movements.SequenceEqual(baseline.Movements), sample.Key + " 편람 분석식과 도로 제원 기록");

                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", betaSaved) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = UnsignalizedAnalysis.CalculateBetaComparison(value);
                    var label = $"{sample.Key} {stage}";
                    Near(result.Adjusted, expected["TotalVolume"], label + " 보정교통량");
                    Near(result.WorstDelay.GetValueOrDefault(), expected["WorstDelay"], label + " 최대지체");
                    Near(result.WeightedDelay.GetValueOrDefault(), expected["WeightedDelay"], label + " 평균지체");
                    Near(result.Conflicts.GetValueOrDefault(), expected["ConflictPerHour"], label + " 상충횟수");
                    Check(result.Grade == Grade(expected["OverallLos"]), label + " 서비스수준");
                    if (value.Control != ControlType.TwoWayStop) continue;
                    foreach (var row in Records(expected["Movements"]).Where(row => bool.Parse(row[2])))
                    {
                        var source = (Approach)(int.Parse(row[0], CultureInfo.InvariantCulture) - 1);
                        var turn = Enum.Parse<Turn>(row[1]);
                        var movement = result.Movements.Single(item => item.Source == source && item.Turn == turn);
                        Near(movement.Conflict!.Value, row[4], $"{label} {source} {turn} 상충교통량");
                        Near(movement.Capacity!.Value, row[9], $"{label} {source} {turn} 실제용량");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제10장 주·부도로 제원 {samples.Count}건 · 자체·KHCS 파일 왕복 및 베타 결과 대조 통과");
    }

    public static void VerifyInputExchange(string folder)
    {
        var samples = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(samples.Count == 14, "비신호교차로 분석시간·이름·공란 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-unsignalized-input-");
        try
        {
            var project = Path.Combine(scratch.FullName, "stop.khcm26");
            var exchange = Path.Combine(scratch.FullName, "stop.khcs");
            foreach (var sample in samples)
            {
                var name = sample.Key + ".khcs";
                var input = UnsignalizedFiles.Read(Path.Combine(folder, "input", name));
                var betaSaved = UnsignalizedFiles.Read(Path.Combine(folder, "beta", name));
                Check(input with { Approaches = betaSaved.Approaches } == betaSaved && input.Approaches.SequenceEqual(betaSaved.Approaches),
                    $"{name} 베타 재저장 분석시간·명칭·교통량·제원");
                UnsignalizedFiles.Write(project, input);
                var reopened = UnsignalizedFiles.Read(project);
                UnsignalizedFiles.WriteOfficial(exchange, reopened);
                var exported = UnsignalizedFiles.Read(exchange);
                foreach (var roundTrip in new[] { reopened, exported })
                    Check(roundTrip with { Approaches = input.Approaches } == input && roundTrip.Approaches.SequenceEqual(input.Approaches),
                        $"{name} 자체 프로젝트·KHCS 교환 파일의 입력 보존");
                var period = File.ReadLines(exchange).Single(line => line.StartsWith("Period=", StringComparison.Ordinal));
                Check((period == "Period=") == input.HoursBlank && !period.Contains('E'), $"{name} 분석시간 공란·십진수 표기");
                if (input.Hours == 0)
                {
                    var result = UnsignalizedAnalysis.Calculate(exported);
                    Check(result.WorstDelay == UnsignalizedAnalysis.Calculate(exported with { Hours = 1, HoursBlank = false }).WorstDelay &&
                        result.Notices.Any(notice => notice.Contains("1시간")), $"{name} 운영지체의 적용 시간과 안내");
                }
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", betaSaved) })
                {
                    var raw = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var comparison = UnsignalizedAnalysis.CalculateBetaComparison(value);
                    var label = $"{name} {stage}";
                    Near(comparison.Adjusted, raw["TotalVolume"], label + " 교통량");
                    Near(comparison.WorstDelay!.Value, raw["WorstDelay"], label + " 최대지체");
                    Near(comparison.WeightedDelay!.Value, raw["WeightedDelay"], label + " 평균지체");
                    Check(comparison.Grade == Grade(raw["OverallLos"]), label + " 서비스수준");
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제10장 분석시간·교차로명·공란의 베타 파일 교환 {samples.Count}건 일치");
    }

    private static void VerifyUncontrolled(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).GroupBy(row => row[0]).ToArray();
        Check(cases.Length == 67, "무통제 교차로 베타 사례 수");
        var working = Directory.CreateTempSubdirectory("khcm26-uncontrolled-beta-");
        var differentConflicts = 0;
        var differentGrades = 0;
        try
        {
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var expected = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                Check(sample.Count() == expected.Count * 2 &&
                    sample.Where(row => row[1] == "reopen").All(row => expected[row[2]] == row[3]), name + " 베타 결과 재열기");
                var input = UnsignalizedFiles.Read(Path.Combine(folder, name + ".khcs"));
                var project = Path.Combine(working.FullName, "uncontrolled.khcm26");
                UnsignalizedFiles.Write(project, input);
                var reopened = UnsignalizedFiles.Read(project);
                var comparison = UnsignalizedAnalysis.CalculateBetaComparison(reopened);
                Near(comparison.Adjusted, expected["TotalVolume"], name + " 보정교통량");
                Check(comparison.Major == Enum.Parse<MajorAxis>(expected["ActualMajorAxis"]), name + " 주도로 방향");
                Near(comparison.MajorShare ?? 0, expected["MainFlowRatio"], name + " 주도로 비율");
                Near(comparison.ConflictCoefficient ?? 0, expected["RegressionCoeffA"], name + " 상충계수");
                Near(comparison.Conflicts ?? 0, expected["ConflictPerHour"], name + " 상충횟수");
                Check(comparison.Grade == Grade(expected["OverallLos"]) && comparison.ConflictGrade == Grade(expected["LosByConflict"]),
                    name + " 교통량 및 상충횟수 서비스수준");
                Check(comparison.Notices.Any(message => message.Contains("KHCS 베타 비교")), name + " 비교 기준 표시");
                if (name == "zero-traffic")
                    Check(comparison.Grade is null && comparison.Conflicts is null && comparison.ConflictCoefficient is null,
                        "무수요 무통제 교차로는 판정하지 않음");

                var manual = UnsignalizedAnalysis.Calculate(reopened);
                if (manual.ConflictCoefficient != comparison.ConflictCoefficient) differentConflicts++;
                if (manual.Grade != comparison.Grade) differentGrades++;
                if (name == "heavy-grade-60")
                    Check(manual is { ConflictCoefficient: .1487, Grade: "C" } && comparison is { ConflictCoefficient: .1508, Grade: "D" },
                        "60% 경계의 교통량 등급 차이");
                if (name == "heavy-grade-70")
                    Check(manual is { ConflictCoefficient: .1326, Grade: "A" } && comparison is { ConflictCoefficient: .1487, Grade: "B" },
                        "70% 경계의 교통량 등급 차이");
            }
        }
        finally { working.Delete(true); }
        Check(differentConflicts == 4 && differentGrades == 2, "확인된 무통제 경계 차이 건수");
        Console.WriteLine($"제10장 무통제 베타 대조 {cases.Length}건 · 편람 기준 상충계수 차이 {differentConflicts}건 · 서비스수준 차이 {differentGrades}건");
    }

    private static string[][] Records(string value) => value.Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(row => row.Split('|')).ToArray();

    private static string? Grade(string value) => value == "Unknown" ? null : value[3..];

    private static void Near(double actual, string reference, string label)
    {
        var expected = double.Parse(reference, CultureInfo.InvariantCulture);
        Check(Math.Abs(actual - expected) <= Math.Max(1e-9, Math.Abs(expected) * 1e-12),
            $"{label} · 자체판 {actual:R}, 베타 {expected:R}");
    }

    private static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException("제10장 " + label);
    }
}
