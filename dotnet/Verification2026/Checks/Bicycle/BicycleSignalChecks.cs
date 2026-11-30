using System.Globalization;
using Khcm.Edition2026;

internal static class BicycleSignalChecks
{
    public static void Verify(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-signal-limits-");
        var changedInputs = 0;
        var metricCount = 0;
        var maximumError = 0d;
        try
        {
            var project = Path.Combine(work.FullName, "bicycle.khcm26");
            var exchange = Path.Combine(work.FullName, "bicycle.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var original = Path.Combine(directory, name + ".khcs");
                var input = BicycleFiles.Read(original);
                var originalSignal = input.Signals.Single();
                BicycleFiles.Write(project, input);
                var reopened = BicycleFiles.Read(project);
                Require(reopened.Signals.SequenceEqual(input.Signals) && reopened.Width == input.Width &&
                    reopened.Bikes == input.Bikes && reopened.Pmd == input.Pmd, name + " 자체 프로젝트 입력 보존");

                var beta = BicycleAnalysis.CalculateBetaComparison(reopened).Signals!.Single();
                var savedFile = Path.Combine(directory, "resaved", name + ".khcs");
                var betaReopened = BicycleFiles.Read(File.Exists(savedFile) ? savedFile : original);
                var betaSettings = betaReopened.Signals.Single();
                Require((beta.AdjustedInput ?? originalSignal) == betaSettings, name + " 베타 화면 적용값");
                CheckStage(beta, "open");
                CheckStage(BicycleAnalysis.CalculateBetaComparison(betaReopened).Signals!.Single(), "reopen");

                if (beta.AdjustedInput is not null)
                {
                    changedInputs++;
                    File.Copy(original, exchange, overwrite: true);
                    try
                    {
                        BicycleFiles.WriteOfficial(exchange, reopened);
                        throw new InvalidOperationException(name + " 베타에서 바뀌는 입력을 KHCS로 내보냈습니다.");
                    }
                    catch (InvalidDataException) { }
                    Require(File.ReadAllBytes(exchange).SequenceEqual(File.ReadAllBytes(original)), name + " 내보내기 실패 시 기존 파일 보존");
                }
                else
                {
                    BicycleFiles.WriteOfficial(exchange, reopened);
                    var exchangeInput = BicycleFiles.Read(exchange);
                    Require(exchangeInput.Signals.Single() == originalSignal && exchangeInput.Width == input.Width &&
                        exchangeInput.Bikes == input.Bikes && exchangeInput.Pmd == input.Pmd, name + " KHCS 입력 교환");
                }

                var manual = BicycleAnalysis.Calculate(reopened).Signals!.Single();
                if (name == "near-full")
                    Require(manual.Delay > 0 && manual.Delay < 3e-9 && manual.Los == "A" && beta.Delay == 9999 && beta.Los == "F",
                        name + " 과포화 시 식 14-26의 약분과 베타 대체값");
                if (name == "cycle-0.01")
                    Require(manual.Delay < .005 && beta.Delay == .4975, name + " 베타 최저 주기");
                if (name == "width-0")
                    Require(manual.SaturationFactor == .8 && manual.Capacity > 0, name + " 표 14-19의 폭 입력 하한");

                void CheckStage(BicycleSignalResult actual, string stage)
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    Require(actual.Los == expected["OverallLOS"], name + " " + stage + " 서비스수준");
                    foreach (var (metric, value) in new (string, double)[]
                    {
                        ("EffectiveGreen_s", actual.EffectiveGreen), ("SaturationFactor", actual.SaturationFactor),
                        ("Capacity_vph", actual.Capacity), ("ControlDelay_s", actual.Delay),
                    })
                    {
                        var reference = double.Parse(expected[metric], CultureInfo.InvariantCulture);
                        var error = Math.Abs(value - reference);
                        Require(error <= 1e-11, $"{name} {stage} {metric} ({value:R} / {reference:R})");
                        maximumError = Math.Max(maximumError, error);
                        metricCount++;
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Require(cases.Count == 40 && changedInputs == 11 && metricCount == 320, "제14장 자전거도로 신호 원시 대조 건수");
        Console.WriteLine($"제14장 단독 신호교차로 베타 {cases.Count}건 · 원시 수치 {metricCount}개 · 파일 입력 변경 {changedInputs}건 · 최대 수치 차이 {maximumError:G9}");
    }

    public static void VerifyUrban(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-urban-");
        var intersections = 0;
        var maximumError = 0d;
        var gradeDifferences = new List<string>();
        try
        {
            var project = Path.Combine(work.FullName, "urban.khcm26");
            var exchange = Path.Combine(work.FullName, "urban.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                BicycleFiles.Write(project, input);
                var restored = BicycleFiles.Read(project);
                BicycleFiles.WriteOfficial(exchange, restored);
                var reopened = BicycleFiles.Read(exchange);
                Require(restored.Signals.SequenceEqual(input.Signals) && reopened.Signals.SequenceEqual(input.Signals) &&
                    restored.Segments.SequenceEqual(input.Segments) && reopened.Segments.SequenceEqual(input.Segments) &&
                    reopened.Bikes == input.Bikes && reopened.Pmd == input.Pmd && reopened.Width == input.Width,
                    name + " 교차로·부분 구간·기본값 교환");

                var beta = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var betaReopened = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Require(beta.OrderBy(row => row.Key).SequenceEqual(betaReopened.OrderBy(row => row.Key)), name + " 베타 재열기 결과 유지");
                var actual = BicycleAnalysis.CalculateBetaComparison(reopened);
                Require(actual.Los == beta["OverallLOS"], name + " 베타 서비스수준");
                Near(actual.Speed!.Value, Parse(beta["ServiceMeasure"]), "평균 통행속도");
                Near(actual.TravelTime!.Value, Parse(beta["TotalTravelTime_s"]), "총 통행시간");
                Near(reopened.Segments.Sum(segment => segment.Length ?? 0), Parse(beta["TotalLength_km"]), "총 길이");
                var capacities = beta["IntersectionCapacities"].Split('|').Select(Parse).ToArray();
                var delays = beta["IntersectionDelays"].Split('|').Select(Parse).ToArray();
                Require(actual.Signals!.Count == capacities.Length && delays.Length == capacities.Length, name + " 교차로 수");
                for (var i = 0; i < capacities.Length; i++)
                {
                    var signal = actual.Signals[i];
                    Require(signal.AdjustedInput is null, name + " 도시가로 신호시간·횡단도 길이 유지");
                    Near(signal.Capacity, capacities[i], $"{i + 1}번 교차로 용량");
                    Near(signal.Delay, delays[i], $"{i + 1}번 교차로 지체");
                }
                intersections += capacities.Length;

                var manual = BicycleAnalysis.Calculate(reopened);
                if (manual.Los != actual.Los) gradeDifferences.Add(name);
                if (name.StartsWith("los-", StringComparison.Ordinal))
                {
                    var parts = name.Split('-');
                    var boundaryIndex = Array.IndexOf(new[] { 12, 10, 8, 7, 6 }, (int)Parse(parts[1]));
                    var expected = "ABCDEF"[boundaryIndex + (parts[2] == "right" ? 0 : 1)].ToString();
                    Require(manual.Los == expected, name + " 표 14-25 속도 경계");
                }
                if (name == "near-full")
                    Require(manual.Los == "A" && actual.Los == "F" && actual.Signals[0].Delay == 9999,
                        name + " 단독 신호와 같은 과포화 경계의 도시가로 전파");
                if (name == "mixed-local-pmd")
                    Require(actual.Signals[0].Demand == 300 && actual.Signals[1].Demand == 262,
                        name + " 교차로별 자전거·전동PMD 교통량");

                void Near(double value, double reference, string metric)
                {
                    var error = Math.Abs(value - reference);
                    Require(error <= 1e-11, $"{name} {metric} ({value:R} / {reference:R})");
                    maximumError = Math.Max(maximumError, error);
                }
            }
            var unsignalized = new BicycleInput { Mode = BicycleMode.Urban, Segments = [new(.25, 18), new(.75, 9)] };
            Require(BicycleAnalysis.Calculate(unsignalized) is { Los: "B", TravelTime: 350 }, "식 14-27 신호가 없는 구간");
            try
            {
                BicycleAnalysis.CalculateBetaComparison(unsignalized);
                throw new InvalidOperationException("베타는 신호가 없는 도시가로 계산을 보류해야 합니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("한 곳 이상", StringComparison.Ordinal)) { }
        }
        finally { work.Delete(true); }
        Require(cases.Count == 27 && intersections == 60 && gradeDifferences.SequenceEqual(new[] { "los-12-at", "los-6-at", "near-full" }),
            "제14장 도시가로 대조 건수와 등급 차이: " + string.Join(", ", gradeDifferences));
        Console.WriteLine($"제14장 도시가로 베타 {cases.Count}건 · 교차로 {intersections}곳 · 기본 분석 등급 차이 {gradeDifferences.Count}건 · 최대 수치 차이 {maximumError:G9}");

        static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    }

    public static void VerifyUrbanCompositeLos(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var expectedGrades = new Dictionary<string, string>
        {
            ["exact-forward"] = "B",
            ["exact-reverse"] = "B",
            ["just-faster"] = "A",
            ["just-slower"] = "B",
        };
        Require(cases.Count == expectedGrades.Count, "제14장 복합 구간 경계 건수");
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-composite-los-");
        try
        {
            var project = Path.Combine(work.FullName, "urban.khcm26");
            var exchange = Path.Combine(work.FullName, "urban.khcs");
            foreach (var sample in cases)
            {
                var file = sample.Key + ".khcs";
                var original = BicycleFiles.Read(Path.Combine(directory, file));
                var betaSaved = BicycleFiles.Read(Path.Combine(directory, "beta-saved", file));
                BicycleFiles.Write(project, original);
                BicycleFiles.WriteOfficial(exchange, BicycleFiles.Read(project));
                var exchanged = BicycleFiles.Read(exchange);
                Require(original.Segments.SequenceEqual(exchanged.Segments) && original.Signals.SequenceEqual(exchanged.Signals) &&
                    original.Segments.SequenceEqual(betaSaved.Segments) && original.Signals.SequenceEqual(betaSaved.Signals),
                    sample.Key + " 부분 구간 및 신호의 순서와 입력 보존");
                CompareUrban(BicycleAnalysis.CalculateBetaComparison(exchanged), sample, "open");
                CompareUrban(BicycleAnalysis.CalculateBetaComparison(betaSaved), sample, "reopen");
                var manual = BicycleAnalysis.Calculate(exchanged);
                Require(manual.Los == expectedGrades[sample.Key], sample.Key + " 표 14-25 편람 등급");
                if (sample.Key.StartsWith("exact-", StringComparison.Ordinal))
                    Require(Math.Abs(manual.Speed!.Value - 12) <= 1e-12 && Math.Abs(manual.TravelTime!.Value - 150) <= 1e-12,
                        sample.Key + " 식 14-27의 12km/h와 150초 경계");
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제14장 도시가로 복합 구간 순서·속도 경계 베타 비교 {cases.Count}건");
    }

    public static void VerifyUrbanInputBounds(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-urban-input-");
        var restrictedExports = 0;
        try
        {
            var project = Path.Combine(work.FullName, "urban.khcm26");
            var exchange = Path.Combine(work.FullName, "urban.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                BicycleFiles.Write(project, input);
                var restored = BicycleFiles.Read(project);
                Require(restored.Signals.SequenceEqual(input.Signals) && restored.Segments.SequenceEqual(input.Segments) &&
                    restored.Width == input.Width && restored.Bikes == input.Bikes && restored.Pmd == input.Pmd, name + " 원래 입력 보존");

                var saved = Path.Combine(directory, "resaved", name + ".khcs");
                var reopened = restored;
                if (File.Exists(saved))
                {
                    Reject(() => BicycleFiles.WriteOfficial(exchange, restored), name + " 베타 재저장 입력 손실 방지");
                    reopened = BicycleFiles.Read(saved);
                    var applied = BicycleAnalysis.BetaUrbanDefaults(restored);
                    Require(applied.Width == reopened.Width && applied.Bikes == reopened.Bikes && applied.Pmd == reopened.Pmd,
                        name + " 베타 기본값 재저장");
                    restrictedExports++;
                }
                else
                {
                    BicycleFiles.WriteOfficial(exchange, restored);
                    reopened = BicycleFiles.Read(exchange);
                    Require(reopened.Signals.SequenceEqual(input.Signals) && reopened.Segments.SequenceEqual(input.Segments),
                        name + " 도시가로 지역 입력 교환");
                }
                CompareUrban(BicycleAnalysis.CalculateBetaComparison(restored), sample, "open");
                CompareUrban(BicycleAnalysis.CalculateBetaComparison(reopened), sample, "reopen");
                if (name == "high-crossing")
                    Require(BicycleAnalysis.Calculate(restored).Signals![1].EffectiveGreen == 0, "표 14-24의 횡단도 길이");
                else
                    Reject(() => BicycleAnalysis.Calculate(restored), name + " 기본 분석 입력 범위");

            }
        }
        finally { work.Delete(true); }
        Require(cases.Count == 16 && restrictedExports == 6, "제14장 도시가로 입력 경계 건수");
        Console.WriteLine("제14장 도시가로 입력 경계 16건 · 베타 재열기 결과 일치 · 기본값 6건 내보내기 손실 방지");

        static void Reject(Action action, string detail)
        {
            try { action(); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException(detail);
        }
    }

    public static void VerifyUrbanSegmentBounds(string directory)
    {
        var rows = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-urban-segments-");
        var rejected = 0;
        try
        {
            var project = Path.Combine(work.FullName, "urban.khcm26");
            var exchange = Path.Combine(work.FullName, "urban.khcs");
            foreach (var sample in rows)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                BicycleFiles.Write(project, input);
                BicycleFiles.WriteOfficial(exchange, BicycleFiles.Read(project));
                var reopened = BicycleFiles.Read(exchange);
                Require(reopened.Segments.SequenceEqual(input.Segments), name + " 빈 길이와 속도를 포함한 부분 구간 왕복");
                if (name == "blank-row")
                    Require(reopened.Segments[0] == new BicycleSegment(null, null), name + " 빈 행 보존");
                if (name == "zero-distance-row")
                    Require(reopened.Segments[0] == new BicycleSegment(0, 0), name + " 명시적으로 입력한 0 보존");
                if (sample.Any(row => row[2] == "Rejected"))
                {
                    Reject(() => BicycleAnalysis.CalculateBetaComparison(reopened), name);
                    Reject(() => BicycleAnalysis.Calculate(reopened), name);
                    rejected++;
                    continue;
                }
                var comparison = BicycleAnalysis.CalculateBetaComparison(reopened);
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    Require(comparison.Los == expected["OverallLOS"], name + " " + stage + " 서비스수준");
                    Near(reopened.Segments.Sum(segment => segment.Length ?? 0), expected["TotalLength_km"]);
                    Near(comparison.Speed!.Value, expected["ServiceMeasure"]);
                    Near(comparison.TravelTime!.Value, expected["TotalTravelTime_s"]);
                    var delays = expected["IntersectionDelays"].Split('|');
                    Require(comparison.Signals!.Count == delays.Length, name + " 교차로 수");
                    foreach (var (signal, delay) in comparison.Signals.Zip(delays)) Near(signal.Delay, delay);
                }
                if (reopened.Segments.Any(segment => segment.Length is < 0 or > 9999 || segment.Speed is < 0 or > 9999))
                    Reject(() => BicycleAnalysis.Calculate(reopened), name + " 편람 범위");
                else
                    Require(BicycleAnalysis.Calculate(reopened).TravelTime.HasValue, name + " 편람 계산");

                void Near(double actual, string text)
                {
                    var expected = double.Parse(text, CultureInfo.InvariantCulture);
                    Require(Math.Abs(actual - expected) <= Math.Max(1e-11, Math.Abs(expected) * 1e-14),
                        $"{name}: {actual:R} / {expected:R}");
                }
            }
        }
        finally { work.Delete(true); }
        Require(rows.Count == 20 && rejected == 5, "제14장 도시가로 부분 구간 경계 비교 건수");
        Console.WriteLine("제14장 도시가로 부분 구간 경계 · 베타 계산 15건 및 보류 5건 대조");

        static void Reject(Action action, string name)
        {
            try { action(); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException(name + " 계산 보류");
        }
    }

    public static void VerifyUrbanTimingBounds(string directory)
    {
        var rows = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-urban-timing-");
        var rejected = 0;
        try
        {
            var project = Path.Combine(work.FullName, "urban.khcm26");
            var exchange = Path.Combine(work.FullName, "urban.khcs");
            foreach (var sample in rows)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                BicycleFiles.Write(project, input);
                BicycleFiles.WriteOfficial(exchange, BicycleFiles.Read(project));
                var reopened = BicycleFiles.Read(exchange);
                Require(reopened.Signals.SequenceEqual(input.Signals), name + " 빈 신호시간·횡단도 길이와 입력값 보존");
                if (name == "ped-blank-crossing") Require(reopened.Signals[1].Crossing is null, name + " 횡단도 공란");
                if (name == "ped-blank-green") Require(reopened.Signals[1].Green is null, name + " 녹색시간 공란");
                if (name == "vehicle-cycle-blank") Require(reopened.Signals[0].Cycle is null, name + " 주기 공란");
                if (sample.Any(row => row[2] == "Rejected"))
                {
                    try
                    {
                        BicycleAnalysis.CalculateBetaComparison(reopened);
                        throw new InvalidOperationException(name + " 베타가 보류하는 신호 입력");
                    }
                    catch (InvalidDataException) { }
                    rejected++;
                    continue;
                }
                var compared = BicycleAnalysis.CalculateBetaComparison(reopened);
                CompareUrban(compared, sample, "open");
                CompareUrban(compared, sample, "reopen");
                if (name == "v-almost-full")
                    Require(compared.Signals![0].Delay == 9999 && BicycleAnalysis.Calculate(reopened).Signals![0].Delay < 3e-9,
                        name + " 편람과 베타의 과포화 지체 차이");
            }
        }
        finally { work.Delete(true); }
        Require(rows.Count == 15 && rejected == 5, "제14장 도시가로 신호시간 경계 사례 수");
        Console.WriteLine("제14장 도시가로 신호시간 경계 · 베타 계산 10건 및 보류 5건 대조");
    }

    public static void VerifyUrbanRowOrder(string directory)
    {
        var rows = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-urban-rows-");
        try
        {
            var project = Path.Combine(work.FullName, "urban.khcm26");
            var exchange = Path.Combine(work.FullName, "urban.khcs");
            foreach (var sample in rows)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                var betaSaved = BicycleFiles.Read(Path.Combine(directory, "resaved", name + ".khcs"));
                Require(input.Signals.SequenceEqual(betaSaved.Signals) && input.Segments.SequenceEqual(betaSaved.Segments),
                    name + " 베타와 행 순서 및 부분 구간 길이 일치");
                BicycleFiles.Write(project, input);
                BicycleFiles.WriteOfficial(exchange, BicycleFiles.Read(project));
                var reopened = BicycleFiles.Read(exchange);
                Require(reopened.Signals.SequenceEqual(input.Signals) && reopened.Segments.SequenceEqual(input.Segments),
                    name + " 자체 파일과 KHCS 파일의 행 순서 보존");
                var openResult = BicycleAnalysis.CalculateBetaComparison(input);
                var reopenResult = BicycleAnalysis.CalculateBetaComparison(reopened);
                CompareUrban(openResult, sample, "open");
                CompareUrban(reopenResult, sample, "reopen");
                if (name.StartsWith("legacy-precision-", StringComparison.Ordinal))
                {
                    var length = sample.Single(row => row[1] == "open" && row[2] == "TotalLength_km")[3];
                    Require(reopened.Segments.Single().Length == double.Parse(length, CultureInfo.InvariantCulture),
                        name + " m→km 원시 정밀도");
                }
            }
        }
        finally { work.Delete(true); }
        Require(rows.Count == 15, "제14장 도시가로 행 순서와 길이 단위 사례 수");
        Console.WriteLine("제14장 도시가로 교차로·부분 구간 행 순서 및 길이 단위 15건 · 베타 원시 결과 일치");
    }

    public static void VerifySignalTypeExchange(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-signal-types-");
        var urban = 0;
        try
        {
            var project = Path.Combine(work.FullName, "bicycle.khcm26");
            var exchange = Path.Combine(work.FullName, "bicycle.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                var betaSaved = BicycleFiles.Read(Path.Combine(directory, "resaved", name + ".khcs"));
                Require(input.Signals.SequenceEqual(betaSaved.Signals), name + " 베타 신호 유형과 입력 보존");
                BicycleFiles.Write(project, input);
                BicycleFiles.WriteOfficial(exchange, BicycleFiles.Read(project));
                var reopened = BicycleFiles.Read(exchange);
                Require(reopened.Signals.SequenceEqual(input.Signals), name + " 자체 및 KHCS 파일의 신호 유형 교환");
                var result = BicycleAnalysis.CalculateBetaComparison(reopened);
                if (input.Mode == BicycleMode.Urban)
                {
                    urban++;
                    CompareUrban(result, sample, "open");
                    CompareUrban(result, sample, "reopen");
                    continue;
                }
                CompareStandaloneSignal(result, sample, "open");
                CompareStandaloneSignal(result, sample, "reopen");
            }
        }
        finally { work.Delete(true); }
        Require(urban == 20 && cases.Count == 33, "제14장 자전거도로 신호 유형 파일 대조 건수");
        Console.WriteLine("제14장 자전거도로 신호 유형 교환 · 단독 13건·도시가로 20건 베타 결과 일치");
    }

    public static void VerifyStandaloneInputs(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-standalone-inputs-");
        var adjusted = 0;
        try
        {
            var project = Path.Combine(work.FullName, "signal.khcm26");
            var exchange = Path.Combine(work.FullName, "signal.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                var betaSaved = BicycleFiles.Read(Path.Combine(directory, "resaved", name + ".khcs"));
                BicycleFiles.Write(project, input);
                var restored = BicycleFiles.Read(project);
                Require(Controls(input) == Controls(restored) && restored.Signals.SequenceEqual(input.Signals), name + " 자체 프로젝트 입력 보존");
                var result = BicycleAnalysis.CalculateBetaComparison(restored);
                var originalSignal = restored.Signals.Single();
                var applied = result.Signals!.Single().AdjustedInput ?? originalSignal;
                Require((applied.Width ?? restored.Width, applied.Bikes ?? restored.Bikes, applied.Pmd ?? restored.Pmd) == Controls(betaSaved),
                    name + " 베타 폭·일반자전거·전동PMD 적용 입력");
                Require((applied with { Width = null, Bikes = null, Pmd = null }) == betaSaved.Signals.Single(), name + " 베타 적용 신호시간");
                CompareStandaloneSignal(result, sample, "open");
                CompareStandaloneSignal(BicycleAnalysis.CalculateBetaComparison(betaSaved), sample, "reopen");
                if (applied != originalSignal)
                {
                    try
                    {
                        BicycleFiles.WriteOfficial(exchange, input);
                        throw new InvalidOperationException(name + " 베타가 바꾸는 값의 내보내기 보류");
                    }
                    catch (InvalidDataException) { }
                    adjusted++;
                    continue;
                }
                BicycleFiles.WriteOfficial(exchange, restored);
                var reopened = BicycleFiles.Read(exchange);
                Require(Controls(reopened) == Controls(betaSaved) && reopened.Signals.SequenceEqual(betaSaved.Signals),
                    name + " KHCS 내보내기·재열기 값");
            }
        }
        finally { work.Delete(true); }
        Require(cases.Count == 21 && adjusted == 9, "제14장 단독 교차로 폭·교통량 경계 사례 수");
        Console.WriteLine("제14장 단독 교차로 폭·교통량과 공란 기본값 21건 · 베타 조정 입력 9건 대조");

        static (double, double, double) Controls(BicycleInput input) => (input.Width, input.Bikes, input.Pmd);
    }

    private static void CompareStandaloneSignal(BicycleResult result, IGrouping<string, string[]> sample, string stage)
    {
        var signal = result.Signals!.Single();
        var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
        Require(result.Los == expected["OverallLOS"], sample.Key + " 베타 서비스수준");
        Near(signal.EffectiveGreen, expected["EffectiveGreen_s"]);
        Near(signal.SaturationFactor, expected["SaturationFactor"]);
        Near(signal.Capacity, expected["Capacity_vph"]);
        Near(signal.Delay, expected["ControlDelay_s"]);

        void Near(double value, string reference) =>
            Require(Math.Abs(value - double.Parse(reference, CultureInfo.InvariantCulture)) <= 1e-11, sample.Key + " 베타 신호 계산");
    }

    private static void CompareUrban(BicycleResult actual, IGrouping<string, string[]> sample, string stage)
    {
        var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
        Require(actual.Los == expected["OverallLOS"], sample.Key + " " + stage + " 서비스수준");
        Near(actual.Speed!.Value, expected["ServiceMeasure"]);
        Near(actual.TravelTime!.Value, expected["TotalTravelTime_s"]);
        var capacities = expected["IntersectionCapacities"].Split('|');
        var delays = expected["IntersectionDelays"].Split('|');
        Require(actual.Signals!.Count == capacities.Length && delays.Length == capacities.Length, sample.Key + " 교차로 수");
        for (var i = 0; i < capacities.Length; i++)
        {
            Near(actual.Signals[i].Capacity, capacities[i]);
            Near(actual.Signals[i].Delay, delays[i]);
        }

        void Near(double value, string reference) =>
            Require(Math.Abs(value - double.Parse(reference, CultureInfo.InvariantCulture)) <= 1e-11, $"{sample.Key}: {value:R} / {reference}");
    }

    private static void Require(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException(detail);
    }
}
