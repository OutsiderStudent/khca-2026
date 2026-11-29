using System.Globalization;
using Khcm.Edition2026;

internal static class PedestrianChecks
{
    public static void Verify(string directory)
    {
        var beta = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var folder = Directory.CreateTempSubdirectory("khcm-pedestrian-matrix-");
        var maximumError = 0d;
        try
        {
            foreach (var sample in beta)
            {
                var source = Path.Combine(directory, sample.Key + ".khcs");
                var input = PedestrianFiles.Read(source);
                var project = Path.Combine(folder.FullName, "project.khcm26");
                PedestrianFiles.Write(project, input);
                var saved = PedestrianFiles.Read(project);
                if (saved with { Obstacles = input.Obstacles } != input ||
                    !(saved.Obstacles ?? []).SequenceEqual(input.Obstacles ?? []))
                    throw new InvalidOperationException($"{sample.Key} 자체 프로젝트 입력 왕복");
                var result = PedestrianAnalysis.Calculate(saved);
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                if (!open.OrderBy(row => row.Key).SequenceEqual(reopen.OrderBy(row => row.Key)) || result.Los != open["LOS"])
                    throw new InvalidOperationException($"{sample.Key} 베타 재열기 결과 또는 자체판 서비스수준");
                var design = input.Mode == PedestrianMode.Design;
                foreach (var (metric, actual) in new (string, double?)[]
                {
                    ("FlowRate", result.Flow), ("EffectiveWidth", design ? null : result.EffectiveWidth),
                    ("Density", result.Density), ("OccupiedSpace", design ? null : result.SpacePerPerson), ("Area", result.Area),
                    ("RequiredEffectiveWidth", design ? result.EffectiveWidth : null),
                    ("RoundedEffectiveWidth", result.RoundedEffectiveWidth), ("SuggestedActualWidth", result.ActualWidthBeforeRounding),
                    ("RequiredArea", result.RequiredArea), ("DesignOccSpace", design ? result.SpacePerPerson : null),
                    ("ServiceFlowRate", result.ServiceFlow), ("RecommendedDimension", result.RequiredWidth ?? result.RecommendedArea),
                })
                {
                    if (!actual.HasValue) continue;
                    var expected = double.Parse(open[metric], CultureInfo.InvariantCulture);
                    var difference = Math.Abs(actual.Value - expected);
                    if (!(difference <= 1e-9))
                        throw new InvalidOperationException($"{sample.Key} {metric} ({actual.Value:R} / {expected:R})");
                    maximumError = Math.Max(maximumError, difference);
                }
            }

            var destination = Path.Combine(folder.FullName, "export.khcs");
            var measured = PedestrianFiles.Read(Path.Combine(directory, "walkway-measured-catalog-grade.khcs"));
            var known = measured with { Obstacles = [new("벤치", PedestrianObstacleSide.Left, .7, 21)] };
            PedestrianFiles.WriteOfficial(destination, known);
            if (PedestrianFiles.Read(destination).Obstacles!.Single().CatalogIndex != 21)
                throw new InvalidOperationException("표준 방해폭원의 KHCS 카탈로그 번호");
            var custom = measured with { Obstacles = [new("실측 벤치", PedestrianObstacleSide.Left, .73, 21)] };
            PedestrianFiles.WriteOfficial(destination, custom);
            var item = PedestrianFiles.Read(destination).Obstacles!.Single();
            if (item.CatalogIndex != -1 || item.Width != .73 || item.Side != PedestrianObstacleSide.Left ||
                PedestrianAnalysis.Calculate(custom).Los != "D" || PedestrianAnalysis.Calculate(known).Los != "C" ||
                PedestrianFiles.KhcsObstaclePrecisionNotice(custom) is null)
                throw new InvalidOperationException("카탈로그 수정 폭원과 위치, 베타 교환 안내 및 LOS 경계");
            foreach (var (sample, field) in new[]
            {
                ("stair-epsilon-handrail", "Handrail"), ("waiting-epsilon-area", "AreaDirect"), ("walkway-epsilon-speed", "S"),
            })
            {
                var input = PedestrianFiles.Read(Path.Combine(directory, sample + ".khcs"));
                PedestrianFiles.WriteOfficial(destination, input);
                if (!File.ReadLines(destination).Contains($"IN.{field}=0.00001"))
                    throw new InvalidOperationException($"{sample} KHCS 십진수 표기");
            }
        }
        finally { folder.Delete(true); }
        if (beta.Count != 44) throw new InvalidOperationException($"제13장 베타 대조 건수 {beta.Count}");
        Console.WriteLine($"제13장 보행시설 운영·설계 베타 원시 결과 {beta.Count}건 일치 · 최대 수치 차이 {maximumError:G9}");
        VerifyDesignBoundaries(Path.Combine(Path.GetDirectoryName(directory)!, "DesignBoundaries"));
        VerifyOperatingWidthBoundaries(Path.Combine(Path.GetDirectoryName(directory)!, "OperatingWidthEdges"));
        VerifyWaitingAreaBoundaries(Path.Combine(Path.GetDirectoryName(directory)!, "WaitingAreaEdges"));
        VerifyBetaOperationCorpus(Path.GetDirectoryName(directory)!);
        VerifyObstacleRounding(Path.Combine(Path.GetDirectoryName(directory)!, "ObstacleRounding"));
        VerifyObstacleZeroWidth(Path.Combine(Path.GetDirectoryName(directory)!, "ObstacleZeroWidth"));
        VerifyObstacleCatalog(Path.Combine(Path.GetDirectoryName(directory)!, "ObstacleCatalog"));
        VerifyShortPeaks(Path.Combine(Path.GetDirectoryName(directory)!, "ShortPeaks"));
        VerifyPeaksWithObstacles(Path.Combine(Path.GetDirectoryName(directory)!, "ShortPeakObstacles"));
        VerifyDesignPairs(Path.Combine(Path.GetDirectoryName(directory)!, "DesignPairs"));
    }

    private static void VerifyPeaksWithObstacles(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 12) throw new InvalidOperationException("제13장 보행관측과 지장시설 교차 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-pedestrian-peaks-with-obstacles-");
        try
        {
            var project = Path.Combine(scratch.FullName, "pedestrian.khcm26");
            var exchange = Path.Combine(scratch.FullName, "pedestrian.khcs");
            foreach (var sample in samples)
            {
                var parts = sample.Key.Split('-');
                var file = sample.Key + ".khcs";
                var minutes = int.Parse(parts[1], CultureInfo.InvariantCulture);
                var hasRenamedStandard = parts[0] is "both" or "standard";
                var hasCustom = parts[0] is "both" or "custom";
                var source = PedestrianFiles.Read(Path.Combine(directory, "input", file));
                var obstacles = source.Obstacles!.ToArray();
                if (hasRenamedStandard) obstacles[0] = obstacles[0] with { Name = "현장 볼라드" };
                var input = source with { Obstacles = obstacles, PeakMinutes = minutes, People = minutes * 5 };
                PedestrianFiles.Write(project, input);
                var reopened = PedestrianFiles.Read(project);
                Check(reopened with { Obstacles = input.Obstacles } == input &&
                    reopened.Obstacles!.SequenceEqual(obstacles), "원래 관측 시간·인원·지장시설 정보");
                PedestrianFiles.WriteOfficial(exchange, reopened);
                var exported = PedestrianFiles.Read(exchange);
                Check(exported.People == 75 && exported.PeakMinutes == 15, "15분 보행인원 환산");
                var notice = PedestrianFiles.KhcsObstaclePrecisionNotice(reopened);
                Check((notice?.Contains("표준 지장시설의 명칭") == true) == hasRenamedStandard &&
                    (notice?.Contains("사용자 지정 지장시설") == true) == hasCustom,
                    "베타로 보낼 때 변경되는 명칭·위치 안내");
                var saved = PedestrianFiles.Read(Path.Combine(directory, "beta", file));
                Check(saved.Obstacles![0] is { Name: "볼라드", CatalogIndex: 2, Side: PedestrianObstacleSide.Left },
                    "베타의 카탈로그 이름·번호·위치");
                if (hasCustom)
                    Check(saved.Obstacles![1] is { Name: "실측", Side: PedestrianObstacleSide.Unspecified, Width: .9 },
                        "베타 재저장의 사용자 지정 이름·위치·폭원");
                var open = PedestrianAnalysis.CalculateBetaOperation(exported);
                var after = PedestrianAnalysis.CalculateBetaOperation(saved);
                Check((notice?.Contains($"{open.Los} → {after.Los}") == true) == (open.Los != after.Los),
                    "베타 재저장 전후 등급 변화 안내");
                foreach (var (stage, result) in new[] { ("open", open), ("reopen", after) })
                {
                    var raw = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    Check(result.Los == raw["LOS"] &&
                        Near(result.EffectiveWidth, raw["EffectiveWidth"]) && Near(result.Flow, raw["FlowRate"]) &&
                        Near(result.Density, raw["Density"]) && Near(result.SpacePerPerson, raw["OccupiedSpace"]),
                        stage + " 베타 계산 결과");
                }
                Check(PedestrianAnalysis.Calculate(reopened) == PedestrianAnalysis.Calculate(exported),
                    "환산 전후 편람 계산값");

                void Check(bool condition, string label)
                {
                    if (!condition) throw new InvalidOperationException($"{sample.Key} {label}");
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine("제13장 5·10·15분 첨두와 지장시설 명칭·폭원 교차 검증 12건");

        static bool Near(double? actual, string expected) => actual is { } value &&
            Math.Abs(value - double.Parse(expected, CultureInfo.InvariantCulture)) <= 1e-9;
    }

    private static void VerifyObstacleCatalog(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (cases.Count != 14) throw new InvalidOperationException("제13장 표준 지장시설 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-obstacle-catalog-");
        try
        {
            var project = Path.Combine(scratch.FullName, "catalog.khcm26");
            var exchange = Path.Combine(scratch.FullName, "catalog.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key + ".khcs";
                var input = PedestrianFiles.Read(Path.Combine(directory, "input", name));
                var betaPath = Path.Combine(directory, "beta", name);
                var beta = PedestrianFiles.Read(betaPath);
                // Read the saved labels and widths independently of the application's catalogue.
                var betaRows = File.ReadLines(betaPath).Where(line => line.StartsWith("OBS=", StringComparison.Ordinal))
                    .Select(line => line[4..].Split(',', 4)).ToArray();
                var obstacles = input.Obstacles!;
                if (betaRows.Length != obstacles.Count) throw new InvalidOperationException($"{name} 지장시설 개수");
                for (var index = 0; index < obstacles.Count; index++)
                {
                    var obstacle = obstacles[index];
                    var row = betaRows[index];
                    if (obstacle.CatalogIndex != int.Parse(row[0], CultureInfo.InvariantCulture) ||
                        obstacle.Width != double.Parse(row[2], CultureInfo.InvariantCulture) ||
                        (obstacle.CatalogIndex >= 0 && obstacle.Name != row[3]))
                        throw new InvalidOperationException($"{name} 지장시설 {index + 1}행의 번호·명칭·폭원");
                }
                PedestrianFiles.Write(project, input);
                var reopened = PedestrianFiles.Read(project);
                if (!reopened.Obstacles!.SequenceEqual(obstacles))
                    throw new InvalidOperationException($"{name} 자체 프로젝트 지장시설 보존");
                PedestrianFiles.WriteOfficial(exchange, reopened);
                var exported = PedestrianFiles.Read(exchange);
                if (!exported.Obstacles!.Where(item => item.CatalogIndex >= 0).SequenceEqual(
                    obstacles.Where(item => item.CatalogIndex is >= 0 && item.CatalogIndex < PedestrianObstacleCatalog.Entries.Count)))
                    throw new InvalidOperationException($"{name} 표준 지장시설 번호 교환");
                Check(reopened, "open");
                Check(exported, "open");
                Check(beta, "reopen");

                void Check(PedestrianInput actualInput, string stage)
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var design = input.Mode == PedestrianMode.Design;
                    var result = design ? PedestrianAnalysis.CalculateBetaDesign(actualInput) :
                        PedestrianAnalysis.CalculateBetaOperation(actualInput);
                    if (result.Los != expected["LOS"]) throw new InvalidOperationException($"{name} {stage} 서비스수준");
                    foreach (var (metric, value) in new (string, double?)[]
                    {
                        (design ? "RequiredEffectiveWidth" : "EffectiveWidth", result.EffectiveWidth),
                        ("FlowRate", result.Flow), ("Density", result.Density),
                        ("OccupiedSpace", design ? null : result.SpacePerPerson),
                        ("RecommendedDimension", result.RequiredWidth),
                    })
                    {
                        if (value is double actual && Math.Abs(actual - double.Parse(expected[metric],
                            CultureInfo.InvariantCulture)) > 1e-9)
                            throw new InvalidOperationException($"{name} {stage} {metric}");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제13장 표준 지장시설 {PedestrianObstacleCatalog.Entries.Count}항목 · 베타 교환 {cases.Count}건 일치");
    }

    private static void VerifyDesignPairs(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 20) throw new InvalidOperationException("제13장 설계 입력 방식 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-pedestrian-design-pairs-");
        try
        {
            var project = Path.Combine(scratch.FullName, "pedestrian.khcm26");
            var exchange = Path.Combine(scratch.FullName, "pedestrian.khcs");
            foreach (var sample in samples)
            {
                var input = Read(sample.Key);
                PedestrianFiles.Write(project, input);
                PedestrianFiles.WriteOfficial(exchange, PedestrianFiles.Read(project));
                var reopened = PedestrianFiles.Read(exchange);
                if (reopened with { Obstacles = input.Obstacles } != input ||
                    !(reopened.Obstacles ?? []).SequenceEqual(input.Obstacles ?? []))
                    throw new InvalidOperationException($"{sample.Key} 설계 입력 방식과 입력값 저장");
                var paired = Read(sample.Key[..sample.Key.LastIndexOf('-')] + (input.Direct ? "-count" : "-rate"));
                var manual = PedestrianAnalysis.Calculate(reopened);
                var pairedManual = PedestrianAnalysis.Calculate(paired);
                var expectedWidth = input.Facility == PedestrianFacility.Walkway ? 5d : 2.4;
                if (manual.RequiredWidth != expectedWidth || pairedManual.RequiredWidth != expectedWidth ||
                    manual.ActualWidthBeforeRounding != expectedWidth || pairedManual.ActualWidthBeforeRounding != expectedWidth ||
                    Math.Abs(manual.EffectiveWidth.GetValueOrDefault() - pairedManual.EffectiveWidth.GetValueOrDefault()) > 1e-12)
                    throw new InvalidOperationException($"{sample.Key} 설계 입력 방식 및 십진 폭원 합산");
                if (input.Obstacles is { } obstacles)
                {
                    var wider = obstacles.ToArray();
                    wider[^1] = wider[^1] with { Width = .100000001 };
                    if (PedestrianAnalysis.Calculate(input with { Obstacles = wider }).RequiredWidth != 5.1)
                        throw new InvalidOperationException($"{sample.Key} 실제 폭원 증가를 올림에 반영");
                }

                var beta = PedestrianAnalysis.CalculateBetaDesign(reopened);
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    if (beta.Los != expected["LOS"]) throw new InvalidOperationException($"{sample.Key} {stage} 목표 서비스수준");
                    foreach (var (metric, value) in new (string, double?)[]
                    {
                        ("RequiredEffectiveWidth", beta.EffectiveWidth), ("RoundedEffectiveWidth", beta.RoundedEffectiveWidth),
                        ("SuggestedActualWidth", beta.ActualWidthBeforeRounding), ("ServiceFlowRate", beta.ServiceFlow),
                        ("RecommendedDimension", beta.RequiredWidth),
                    })
                    {
                        var reference = double.Parse(expected[metric], CultureInfo.InvariantCulture);
                        if (value is not double actual || !(Math.Abs(actual - reference) <= 1e-12))
                            throw new InvalidOperationException($"{sample.Key} {stage} {metric} ({value:R} / {reference:R})");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제13장 설계 입력 방식 {samples.Count}건 · 베타 열기·재열기 및 십진 폭원 합산 통과");

        PedestrianInput Read(string name) => PedestrianFiles.Read(Path.Combine(directory, name + ".khcs"));
    }

    private static void VerifyShortPeaks(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var survey = File.ReadLines(Path.Combine(directory, "survey.csv")).Skip(1)
            .Select(line => line.Split(',')).ToDictionary(row => row[0]);
        if (samples.Count != 60 || survey.Count != samples.Count) throw new InvalidOperationException("제13장 단시간 첨두 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-pedestrian-short-peaks-");
        try
        {
            var project = Path.Combine(scratch.FullName, "pedestrian.khcm26");
            var exchange = Path.Combine(scratch.FullName, "pedestrian.khcs");
            foreach (var sample in samples)
            {
                var row = survey[sample.Key];
                var minutes = int.Parse(row[2], CultureInfo.InvariantCulture);
                var people = int.Parse(row[3], CultureInfo.InvariantCulture);
                var facility = (PedestrianFacility)int.Parse(row[1], CultureInfo.InvariantCulture);
                var original = new PedestrianInput
                {
                    Name = sample.Key, Facility = facility, Width = 2, Direct = facility == PedestrianFacility.Stairway,
                    PeakMinutes = minutes, People = people, WalkingSpeed = facility == PedestrianFacility.Walkway ? 70 : 0,
                };
                PedestrianFiles.Write(project, original);
                var restored = PedestrianFiles.Read(project);
                if (restored != original) throw new InvalidOperationException($"{sample.Key} 관측 시간과 인원 보존");
                PedestrianFiles.WriteOfficial(exchange, restored);
                var exported = PedestrianFiles.Read(exchange);
                if (exported.PeakMinutes != 15 || exported.People != people * 15 / minutes)
                    throw new InvalidOperationException($"{sample.Key} 15분 보행량 환산");

                var manual = PedestrianAnalysis.Calculate(restored);
                var beta = PedestrianAnalysis.CalculateBetaOperation(restored);
                if (beta != PedestrianAnalysis.CalculateBetaOperation(exported) || manual != beta)
                    throw new InvalidOperationException($"{sample.Key} 자체 파일·교환 파일 분석값");
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(entry => entry[1] == stage).ToDictionary(entry => entry[2], entry => entry[3]);
                    if (beta.Los != expected["LOS"] || beta.Flow != Number(expected["FlowRate"]) ||
                        beta.EffectiveWidth != Number(expected["EffectiveWidth"]) ||
                        beta.Density.GetValueOrDefault() != Number(expected["Density"]) ||
                        beta.SpacePerPerson.GetValueOrDefault() != Number(expected["OccupiedSpace"]))
                        throw new InvalidOperationException($"{sample.Key} {stage} 베타 첨두 분석값");
                }

                if (minutes == 10)
                {
                    var odd = original with { People = people + 1 };
                    var equivalent = odd.People * 1.5;
                    var message = $"{equivalent:G}명";
                    var previous = File.ReadAllBytes(exchange);
                    CheckRejected(() => PedestrianFiles.WriteOfficial(exchange, odd));
                    CheckRejected(() => _ = PedestrianAnalysis.CalculateBetaOperation(odd));
                    if (!File.ReadAllBytes(exchange).SequenceEqual(previous) || !PedestrianAnalysis.Calculate(odd).Flow.HasValue)
                        throw new InvalidOperationException($"{sample.Key} 소수 환산 시 파일 보존과 기본 분석");

                    void CheckRejected(Action action)
                    {
                        try { action(); }
                        catch (InvalidDataException error) when (error.Message.Contains(message, StringComparison.Ordinal)) { return; }
                        throw new InvalidOperationException($"{sample.Key} 소수 환산값 안내");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제13장 5·10분 첨두 {samples.Count}건 · 베타 15분 환산 및 저장·재열기 일치");

        static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    }

    private static void VerifyObstacleZeroWidth(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 8) throw new InvalidOperationException("제13장 지장시설 유효폭 0 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-pedestrian-zero-width-");
        try
        {
            var project = Path.Combine(scratch.FullName, "pedestrian.khcm26");
            var exchange = Path.Combine(scratch.FullName, "pedestrian.khcs");
            foreach (var sample in samples)
            {
                var file = sample.Key + ".khcs";
                var input = PedestrianFiles.Read(Path.Combine(directory, file));
                PedestrianFiles.Write(project, input);
                PedestrianFiles.WriteOfficial(exchange, PedestrianFiles.Read(project));
                var original = PedestrianFiles.Read(exchange);
                var reopened = PedestrianFiles.Read(Path.Combine(directory, "BetaSaved", file));
                if (original.Width != input.Width || !original.Obstacles!.SequenceEqual(input.Obstacles!))
                    throw new InvalidOperationException($"{file} 실측폭과 방해폭원 교환");

                var openValid = CheckStage(original, "open");
                var reopenValid = CheckStage(reopened, "reopen");
                var notice = PedestrianFiles.KhcsObstaclePrecisionNotice(original) ?? "";
                if (notice.Contains("유효폭이 0 이하", StringComparison.Ordinal) != (openValid && !reopenValid) ||
                    notice.Contains("유효폭이 0보다", StringComparison.Ordinal) != (!openValid && reopenValid))
                    throw new InvalidOperationException($"{file} 베타 재열기 유효폭 안내");
                if (sample.Key == "binary-positive")
                    CheckBlocked(PedestrianAnalysis.Calculate, original, file + " 편람 기준");

                bool CheckStage(PedestrianInput value, string stage)
                {
                    var reference = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var valid = bool.Parse(reference["IsValid"]);
                    if (!valid)
                    {
                        CheckBlocked(PedestrianAnalysis.CalculateBetaOperation, value, file + " " + stage);
                        return false;
                    }
                    var calculated = PedestrianAnalysis.CalculateBetaOperation(value);
                    if (calculated.Los != reference["LOS"] ||
                        calculated.EffectiveWidth != double.Parse(reference["EffectiveWidth"], CultureInfo.InvariantCulture) ||
                        calculated.Flow != double.Parse(reference["FlowRate"], CultureInfo.InvariantCulture))
                        throw new InvalidOperationException($"{file} {stage} 베타 유효폭·보행교통류율·LOS");
                    return true;
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제13장 지장시설 유효폭 0 경계 {samples.Count}건 · 베타 열기·재열기 계산 허용과 결과 일치");

        static void CheckBlocked(Func<PedestrianInput, PedestrianResult> calculate, PedestrianInput value, string name)
        {
            try { _ = calculate(value); }
            catch (InvalidDataException error) when (error.Message.Contains("유효폭이 0", StringComparison.Ordinal)) { return; }
            throw new InvalidOperationException($"{name} 양수 유효폭 조건");
        }
    }

    private static void VerifyObstacleRounding(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 8) throw new InvalidOperationException("제13장 지장시설 반올림 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-obstacles-");
        try
        {
            var project = Path.Combine(scratch.FullName, "pedestrian.khcm26");
            var exchange = Path.Combine(scratch.FullName, "pedestrian.khcs");
            foreach (var sample in samples)
            {
                var name = sample.Key + ".khcs";
                var input = PedestrianFiles.Read(Path.Combine(directory, name));
                PedestrianFiles.Write(project, input);
                PedestrianFiles.WriteOfficial(exchange, PedestrianFiles.Read(project));
                var exported = PedestrianFiles.Read(exchange);
                var savedByBeta = PedestrianFiles.Read(Path.Combine(directory, "BetaSaved", name));
                if (!exported.Obstacles!.SequenceEqual(input.Obstacles!))
                    throw new InvalidOperationException($"{name} 방해폭원 내보내기");
                var open = PedestrianAnalysis.CalculateBetaOperation(exported);
                var reopen = PedestrianAnalysis.CalculateBetaOperation(savedByBeta);
                var notice = PedestrianFiles.KhcsObstaclePrecisionNotice(exported);
                if (notice is null || !notice.Contains("0.01m", StringComparison.Ordinal) ||
                    (open.Los != reopen.Los && !notice.Contains($"{open.Los} → {reopen.Los}", StringComparison.Ordinal)) ||
                    (open.Los == reopen.Los && notice.Contains('→')))
                    throw new InvalidOperationException($"{name} 베타 재열기 안내");
                if (sample.Key == "grade-beta-only" && PedestrianAnalysis.Calculate(savedByBeta).Los != "D")
                    throw new InvalidOperationException("편람의 서비스수준 경계와 베타 비교를 구분");
                Check(open, "open");
                Check(reopen, "reopen");

                void Check(PedestrianResult result, string stage)
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    if (result.Los != expected["LOS"]) throw new InvalidOperationException($"{name} {stage} 베타 서비스수준");
                    foreach (var (metric, value) in new (string, double?)[]
                    {
                        ("EffectiveWidth", result.EffectiveWidth), ("FlowRate", result.Flow),
                        ("Density", result.Density), ("OccupiedSpace", result.SpacePerPerson),
                    })
                    {
                        var reference = double.Parse(expected[metric], CultureInfo.InvariantCulture);
                        if (value is not double actual || !(Math.Abs(actual - reference) <= 1e-9))
                            throw new InvalidOperationException($"{name} {stage} {metric} ({value:R} / {reference:R})");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제13장 지장시설 반올림 {samples.Count}건 · 베타 열기·재열기 원시 결과와 LOS 안내 통과");
    }

    private static void VerifyBetaOperationCorpus(string directory)
    {
        var projects = 0;
        var metrics = 0;
        var maximumError = 0d;
        var workspace = Directory.CreateTempSubdirectory("khcm-pedestrian-operation-");
        try
        {
            var project = Path.Combine(workspace.FullName, "project.khcm26");
            var exchange = Path.Combine(workspace.FullName, "exchange.khcs");
            foreach (var folder in new[] { directory, Path.Combine(directory, "Matrix") })
            {
                var samples = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
                    .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
                foreach (var sample in samples)
                {
                    var input = PedestrianFiles.Read(Path.Combine(folder, sample.Key + ".khcs"));
                    if (input.Mode != PedestrianMode.Operation) continue;

                    projects++;
                    var result = PedestrianAnalysis.CalculateBetaOperation(input);
                    PedestrianFiles.Write(project, input);
                    PedestrianFiles.WriteOfficial(exchange, input);
                    if (PedestrianAnalysis.CalculateBetaOperation(PedestrianFiles.Read(project)) != result ||
                        PedestrianAnalysis.CalculateBetaOperation(PedestrianFiles.Read(exchange)) != result)
                        throw new InvalidOperationException($"{sample.Key} 베타 운영 자체 프로젝트·교환 파일 왕복");

                    foreach (var stage in new[] { "open", "reopen" })
                    {
                        var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                        if (result.Los != expected["LOS"])
                            throw new InvalidOperationException($"{sample.Key} {stage} 베타 운영 LOS ({result.Los} / {expected["LOS"]})");
                        foreach (var (metric, actual) in new (string, double?)[]
                        {
                            ("EffectiveWidth", result.EffectiveWidth), ("FlowRate", result.Flow), ("Density", result.Density),
                            ("OccupiedSpace", result.SpacePerPerson), ("Area", result.Area),
                        })
                        {
                            var difference = Math.Abs(actual.GetValueOrDefault() - double.Parse(expected[metric], CultureInfo.InvariantCulture));
                            if (!(difference <= 1e-9)) throw new InvalidOperationException($"{sample.Key} {stage} 베타 운영 {metric} 차이 {difference:R}");
                            maximumError = Math.Max(maximumError, difference);
                            metrics++;
                        }
                    }
                }
            }
        }
        finally { workspace.Delete(true); }
        var boundaries = File.ReadLines(Path.Combine(directory, "los-boundaries.csv")).Skip(1).ToArray();
        foreach (var row in boundaries.Select(line => line.Split(',')))
        {
            var facility = (PedestrianFacility)int.Parse(row[1], CultureInfo.InvariantCulture);
            var result = PedestrianAnalysis.CalculateBetaOperation(new()
            {
                Facility = facility, Direct = facility != PedestrianFacility.Walkway,
                Width = double.Parse(row[2], CultureInfo.InvariantCulture), People = double.Parse(row[3], CultureInfo.InvariantCulture),
            });
            if (result.Los != row[4]) throw new InvalidOperationException($"{row[0]} 베타 운영 LOS 경계 ({result.Los} / {row[4]})");
        }
        Console.WriteLine($"제13장 베타 운영 비교 · {projects}개 파일의 열기·재열기 수치 {metrics}개 및 LOS, 등급 경계 {boundaries.Length}건 · 최대 수치 차이 {maximumError:G9}");
    }

    private static void VerifyWaitingAreaBoundaries(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 10) throw new InvalidOperationException("표 13-3 대기공간의 베타 경계 수");
        foreach (var standardGrade in "ABCDE")
        {
            var suffix = char.ToLowerInvariant(standardGrade);
            PedestrianInput Input(string mode) => PedestrianFiles.Read(Path.Combine(directory, $"waiting-{mode}-{suffix}.khcs"));
            var dimensions = Input("dimensions");
            var direct = Input("area");
            var result = PedestrianAnalysis.Calculate(dimensions);
            var worseGrade = ((char)(standardGrade + 1)).ToString();
            if (result != PedestrianAnalysis.Calculate(direct) || result.Los != standardGrade.ToString() ||
                PedestrianAnalysis.Calculate(dimensions with { People = dimensions.People - .000001 }).Los != result.Los ||
                PedestrianAnalysis.Calculate(dimensions with { People = dimensions.People + .000001 }).Los != worseGrade)
                throw new InvalidOperationException($"표 13-3 LOS {standardGrade} 경계와 입력 방식 일치");

            foreach (var (mode, input, grade) in new[] { ("dimensions", dimensions, worseGrade), ("area", direct, result.Los) })
            {
                var name = $"waiting-{mode}-{suffix}";
                var calculated = PedestrianAnalysis.CalculateBetaOperation(input);
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = samples[name].Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    if (calculated.Los != expected["LOS"] || calculated.Los != grade ||
                        calculated.Area != double.Parse(expected["Area"], CultureInfo.InvariantCulture) ||
                        calculated.SpacePerPerson != double.Parse(expected["OccupiedSpace"], CultureInfo.InvariantCulture))
                        throw new InvalidOperationException($"{name} {stage} 대기공간 베타 원시 결과");
                }
            }
        }
    }

    private static void VerifyOperatingWidthBoundaries(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 2) throw new InvalidOperationException("제13장 운영 유효폭 베타 경계 수");
        foreach (var sample in samples)
        {
            var input = PedestrianFiles.Read(Path.Combine(directory, sample.Key + ".khcs"));
            var basic = PedestrianAnalysis.Calculate(input);
            var beta = PedestrianAnalysis.CalculateBetaOperation(input);
            var expected = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
            if (beta.Los != expected["LOS"] || basic.Los == beta.Los || basic.EffectiveWidth != .1 ||
                beta.EffectiveWidth != double.Parse(expected["EffectiveWidth"], CultureInfo.InvariantCulture) ||
                beta.Flow != double.Parse(expected["FlowRate"], CultureInfo.InvariantCulture))
                throw new InvalidOperationException($"{sample.Key} 제13장 운영 유효폭 경계와 KHCS 원시 결과");
        }
    }

    private static void VerifyDesignBoundaries(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var ruleDifferences = 0;
        var saveDifferences = 0;
        var count = 0;
        var maximumError = 0d;
        var work = Directory.CreateTempSubdirectory("khcm-pedestrian-design-");
        try
        {
            var project = Path.Combine(work.FullName, "design.khcm26");
            var exchange = Path.Combine(work.FullName, "design.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = PedestrianFiles.Read(Path.Combine(directory, name + ".khcs"));
                PedestrianFiles.Write(project, input);
                PedestrianFiles.WriteOfficial(exchange, PedestrianFiles.Read(project));
                var reopened = PedestrianFiles.Read(exchange);
                Require(reopened with { Obstacles = input.Obstacles } == input &&
                    (reopened.Obstacles ?? []).SequenceEqual(input.Obstacles ?? []), name + " 자체·교환 파일 입력 보존");
                var manual = PedestrianAnalysis.Calculate(reopened);
                var comparison = PedestrianAnalysis.CalculateBetaDesign(reopened);
                var open = ReadStage("open");
                var resaved = ReadStage("reopen");
                CheckResult(comparison, open);

                var file = Path.Combine(directory, "resaved", name + ".khcs");
                if (File.Exists(file))
                {
                    var betaReopened = PedestrianAnalysis.CalculateBetaDesign(PedestrianFiles.Read(file));
                    CheckResult(betaReopened, resaved);
                    var notice = PedestrianFiles.KhcsObstaclePrecisionNotice(reopened);
                    Require(notice?.Contains("0.01m", StringComparison.Ordinal) == true, name + " 방해폭원 정밀도 안내");
                    if (comparison.RequiredWidth != betaReopened.RequiredWidth)
                    {
                        saveDifferences++;
                        Require(notice!.Contains(FormattableString.CurrentCulture(
                            $"{comparison.RequiredWidth:0.0}m → {betaReopened.RequiredWidth:0.0}m"), StringComparison.Ordinal),
                            name + " 베타 저장 후 최소 실제폭 변화 안내");
                    }
                    else Require(!notice!.Contains("최소 실제폭", StringComparison.Ordinal), name + " 동일한 권장폭");
                }
                else
                {
                    Require(open.OrderBy(row => row.Key).SequenceEqual(resaved.OrderBy(row => row.Key)), name + " 베타 왕복 결과 유지");
                }

                var expectedDifference = name.EndsWith("-near-plus", StringComparison.Ordinal) || name == "handrail-close";
                var manualDimension = manual.RequiredWidth ?? manual.RecommendedArea;
                var betaDimension = comparison.RequiredWidth ?? comparison.RecommendedArea;
                if (expectedDifference)
                {
                    ruleDifferences++;
                    Require(Math.Abs(manualDimension.GetValueOrDefault() - betaDimension.GetValueOrDefault() - .1) < 1e-12,
                        name + " 편람 기준 0.1 단위 올림");
                }
                else Require(manualDimension == betaDimension, name + " 편람과 베타의 권장 치수");

                Dictionary<string, string> ReadStage(string stage) =>
                    sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);

                void CheckResult(PedestrianResult result, Dictionary<string, string> values)
                {
                    Require(result.Los == values["LOS"], name + " 베타 목표 서비스수준");
                    foreach (var (metric, actual) in new (string, double?)[]
                    {
                        ("RequiredEffectiveWidth", result.EffectiveWidth), ("RoundedEffectiveWidth", result.RoundedEffectiveWidth),
                        ("SuggestedActualWidth", result.ActualWidthBeforeRounding), ("ServiceFlowRate", result.ServiceFlow),
                        ("RequiredArea", result.RequiredArea), ("DesignOccSpace", result.SpacePerPerson),
                        ("RecommendedDimension", result.RequiredWidth ?? result.RecommendedArea),
                    })
                    {
                        if (actual is not double value) continue;
                        var expected = double.Parse(values[metric], CultureInfo.InvariantCulture);
                        var error = Math.Abs(value - expected);
                        Require(error <= 1e-12, $"{name} {metric} ({value:R} / {expected:R})");
                        maximumError = Math.Max(maximumError, error);
                        count++;
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Require(cases.Count == 28 && ruleDifferences == 5 && saveDifferences == 2 && count == 145, "보행자시설 설계 경계 검증 건수");
        Console.WriteLine($"제13장 보행시설 설계 베타 원시 결과 {cases.Count}건 · 수치 {count}개 · 올림 기준 차이 {ruleDifferences}건 · 베타 재저장 설계폭 변경 {saveDifferences}건 · 최대 수치 차이 {maximumError:G9}");

        static void Require(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException(detail);
        }
    }
}
