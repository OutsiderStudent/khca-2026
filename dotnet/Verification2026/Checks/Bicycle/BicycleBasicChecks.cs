using System.Globalization;
using Khcm.Edition2026;

internal static class BicycleBasicChecks
{
    public static void Verify(string directory)
    {
        var beta = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var folder = Directory.CreateTempSubdirectory("khcm-bicycle-basic-");
        var matched = 0;
        var differs = 0;
        var gradeDifferences = 0;
        var comparedRows = 0;
        var compatibilityRows = 0;
        var maximumSpeedError = 0d;
        var maximumRatioError = 0d;
        var maximumLossError = 0d;
        try
        {
            foreach (var sample in beta)
            {
                var source = Path.Combine(directory, sample.Key + ".khcs");
                var input = BicycleFiles.Read(source);
                var path = Path.Combine(folder.FullName, "basic.khcm26");
                BicycleFiles.Write(path, input);
                var reopened = BicycleFiles.Read(path);
                if (reopened with { Forward = input.Forward, Reverse = input.Reverse, Signals = input.Signals, Segments = input.Segments } != input ||
                    !reopened.Forward.SequenceEqual(input.Forward) || !reopened.Reverse.SequenceEqual(input.Reverse))
                    throw new InvalidOperationException($"{sample.Key} 양방향 입력 저장·재열기");
                var result = BicycleAnalysis.Calculate(reopened);
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var saved = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                if (!open.OrderBy(row => row.Key).SequenceEqual(saved.OrderBy(row => row.Key)))
                    throw new InvalidOperationException($"{sample.Key} KHCS 저장 전후 원시 결과");

                var speedError = Math.Abs(result.Speed!.Value - Parse(open["AvgTravelSpeed_kmph"]));
                var ratioError = Math.Abs(result.Ratio!.Value - Parse(open["ServiceMeasure"]));
                var sameGrade = result.Los == open["OverallLOS"];
                var same = speedError <= 1e-9 && ratioError <= 1e-9 && sameGrade &&
                    Close(result.Width!.Value, Parse(open["EffectiveWidth_m"]));
                var rows = open["BasicCells"].Split(';').Select(row => row.Split('|').Select(Parse).ToArray()).ToArray();
                compatibilityRows += VerifyBetaComparison(reopened, open, rows, sample.Key);
                if (rows.Length != result.Passing!.Count)
                    throw new InvalidOperationException($"{sample.Key} 방향별 추월 결과 개수");
                var lossError = 0d;
                foreach (var (actual, expected) in result.Passing.Zip(rows))
                {
                    if (actual.Direction != expected[0] || actual.Mode + 1 != expected[1] ||
                        !Close(actual.Demand, expected[2]) || !Close(actual.FreeSpeed, expected[3]))
                        throw new InvalidOperationException($"{sample.Key} 방향, 수단, 교통량 또는 자유속도");
                    var metrics = new[] { actual.Speed, actual.OrdinaryPasses, actual.DelayedPasses, actual.OrdinaryLoss, actual.DelayedLoss };
                    same &= metrics.Zip(expected.Skip(4)).All(pair => Close(pair.First, pair.Second));
                    lossError = Math.Max(lossError,
                        Math.Max(Math.Abs(actual.OrdinaryLoss - expected[7]), Math.Abs(actual.DelayedLoss - expected[8])));
                    comparedRows++;
                }
                if (!same)
                {
                    if (!sample.Key.StartsWith("constant-", StringComparison.Ordinal))
                        throw new InvalidOperationException($"{sample.Key} 베타 추월·속도 결과 ({result.Speed:R} / {open["AvgTravelSpeed_kmph"]})");
                    differs++;
                    if (!sameGrade) gradeDifferences++;
                    Console.WriteLine($"제14장 {sample.Key} 기본 분석 동등성 미충족 · 속도비 {result.Ratio:F6} / {open["ServiceMeasure"]} · LOS {result.Los} / {open["OverallLOS"]}");
                }
                else
                {
                    matched++;
                    maximumSpeedError = Math.Max(maximumSpeedError, speedError);
                    maximumRatioError = Math.Max(maximumRatioError, ratioError);
                    maximumLossError = Math.Max(maximumLossError, lossError);
                }
            }

            var samplePath = Path.Combine(directory, "geometry-wide-raw.khcs");
            var wide = BicycleFiles.Read(samplePath);
            var model = BicycleAnalysis.Calculate(wide);
            if (wide.Width != 4 || model.Width != 3.5)
                throw new InvalidOperationException("노면폭과 실질 유효폭의 구분");
            var outside = wide with { Width = 4.01 };
            ExpectInvalid(() => BicycleAnalysis.Calculate(outside), "실질 유효폭");
            var beyondBeta = wide with { LeftObstacleDistance = 2.01 };
            if (BicycleAnalysis.Calculate(beyondBeta with { Width = 3.5 }).Width != 3.25)
                throw new InvalidOperationException("장애물 거리 0.25m 이상에서는 차감하지 않음");
            var export = Path.Combine(folder.FullName, "exchange.khcs");
            ExpectInvalid(() => BicycleFiles.WriteOfficial(export, beyondBeta), "0~2m");
            var clearance = BicycleFiles.Read(Path.Combine(directory, "geometry-max-clearance.khcs")) with { LeftClearance = 2.1 };
            var local = Path.ChangeExtension(export, ".khcm26");
            BicycleFiles.Write(local, clearance);
            var restored = BicycleFiles.Read(local);
            if (restored.LeftClearance != 2.1 || !Close(BicycleAnalysis.Calculate(restored).Width!.Value, 3.35))
                throw new InvalidOperationException("자체 프로젝트의 측방여유 2.1m 보존");
            ExpectInvalid(() => BicycleFiles.WriteOfficial(export, clearance), "0~2m");
            if (File.Exists(export)) throw new InvalidOperationException("KHCS 범위 초과 입력 파일이 기록됐습니다.");

            var boundaries = Path.Combine(directory, "ZeroDeviation");
            var boundaryCases = File.ReadLines(Path.Combine(boundaries, "beta-results.csv")).Skip(1)
                .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
            if (boundaryCases.Count != 7) throw new InvalidOperationException("표준편차 0의 자유속도·표본격자 경계 사례 수");
            foreach (var sample in boundaryCases)
            {
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var saved = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                if (!open.OrderBy(row => row.Key).SequenceEqual(saved.OrderBy(row => row.Key)))
                    throw new InvalidOperationException($"{sample.Key} KHCS 저장 전후 원시 결과");
                var input = BicycleFiles.Read(Path.Combine(boundaries, sample.Key + ".khcs"));
                BicycleFiles.Write(local, input);
                BicycleFiles.WriteOfficial(export, BicycleFiles.Read(local));
                var reopened = BicycleFiles.Read(export);
                var cells = open["BasicCells"].Split(';').Select(row => row.Split('|').Select(Parse).ToArray()).ToArray();
                compatibilityRows += VerifyBetaComparison(reopened, open, cells, sample.Key);
            }
            Console.WriteLine($"제14장 기본구간 KHCS 베타 비교 {beta.Count + boundaryCases.Count}건 · 방향·수단 {compatibilityRows}행");
        }
        finally { folder.Delete(true); }
        if (matched != 33 || differs != 10 || gradeDifferences != 2)
            throw new InvalidOperationException($"제14장 베타 대조 건수 {matched}/{differs}/{gradeDifferences}");
        Console.WriteLine($"제14장 기본구간 베타 대조 · 일치 {matched}건 · 차이 {differs}건(LOS {gradeDifferences}건) · 방향·수단 {comparedRows}행");
        Console.WriteLine($"제14장 일치 사례 최대 수치 차이 · 평균속도 {maximumSpeedError:G9}km/h · 속도비 {maximumRatioError:G9} · 추월 손실 {maximumLossError:G9}초");
    }

    public static void VerifyGeometryBounds(string directory)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-basic-geometry-");
        var rejected = 0;
        try
        {
            var project = Path.Combine(work.FullName, "basic.khcm26");
            var exchange = Path.Combine(work.FullName, "basic.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                var betaSaved = BicycleFiles.Read(Path.Combine(directory, "resaved", name + ".khcs"));
                BicycleFiles.Write(project, input);
                var restored = BicycleFiles.Read(project);
                if (Geometry(input) != Geometry(restored) || Geometry(BicycleAnalysis.BetaBasicGeometry(restored)) != Geometry(betaSaved))
                    throw new InvalidOperationException(name + " 원래 형상 및 KHCS 적용 형상");

                if (Geometry(input) != Geometry(betaSaved))
                    ExpectInvalid(() => BicycleFiles.WriteOfficial(exchange, restored), "원래 값");
                else
                {
                    BicycleFiles.WriteOfficial(exchange, restored);
                    if (Geometry(BicycleFiles.Read(exchange)) != Geometry(input))
                        throw new InvalidOperationException(name + " KHCS 형상 교환");
                }

                if (sample.Any(row => row[2] == "Rejected"))
                {
                    ExpectInvalid(() => BicycleAnalysis.CalculateBetaComparison(restored), "실질 유효폭");
                    rejected++;
                    continue;
                }
                foreach (var (stage, shown) in new[] { ("open", restored), ("reopen", betaSaved) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var rows = expected["BasicCells"].Split(';').Select(row => row.Split('|').Select(Parse).ToArray()).ToArray();
                    VerifyBetaComparison(shown, expected, rows, name + " " + stage);
                }
            }
        }
        finally { work.Delete(true); }
        if (cases.Count != 16 || rejected != 6) throw new InvalidOperationException("자전거도로 기본구간 폭 경계 사례 수");
        Console.WriteLine("제14장 기본구간 폭·측방여유·장애물 경계 · 베타 계산 10건 및 보류 6건 대조");

        static (double, double, double, double?, double?) Geometry(BicycleInput input) =>
            (input.Width, input.LeftClearance, input.RightClearance, input.LeftObstacleDistance, input.RightObstacleDistance);
    }

    public static void VerifyFlowBounds(string directory, int expectedCases, int expectedRows)
    {
        var cases = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-bicycle-basic-flow-");
        var compared = 0;
        try
        {
            var project = Path.Combine(work.FullName, "basic.khcm26");
            var exchange = Path.Combine(work.FullName, "basic.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = BicycleFiles.Read(Path.Combine(directory, name + ".khcs"));
                BicycleFiles.Write(project, input);
                BicycleFiles.WriteOfficial(exchange, BicycleFiles.Read(project));
                var reopened = BicycleFiles.Read(exchange);
                if (!reopened.Forward.SequenceEqual(input.Forward) || !reopened.Reverse.SequenceEqual(input.Reverse))
                    throw new InvalidOperationException(name + " 앞뒤 방향 교통조건 저장·재열기");
                if (name == "mean-blank" && reopened.Forward[0].Mean is not null ||
                    name == "deviation-blank" && reopened.Forward[0].Deviation is not null ||
                    name == "volume-blank" && reopened.Forward[0].Volume is not null)
                    throw new InvalidOperationException(name + " 교통자료 공란 보존");
                if (name == "empty-all")
                {
                    ExpectInvalid(() => BicycleAnalysis.Calculate(reopened), "통행속도비");
                    if (!BicycleAnalysis.CalculateBetaComparison(reopened).UsesDefaultSpeedRatio)
                        throw new InvalidOperationException("무수요 베타 속도비 기본값");
                }
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var rows = expected["BasicCells"].Split(';').Select(row => row.Split('|').Select(Parse).ToArray()).ToArray();
                    compared += VerifyBetaComparison(reopened, expected, rows, name + " " + stage);
                }
            }
        }
        finally { work.Delete(true); }
        if (cases.Count != expectedCases || compared != expectedRows)
            throw new InvalidOperationException("자전거도로 기본구간 통행 입력 경계 사례 수");
        Console.WriteLine($"제14장 기본구간 교통자료 {cases.Count}건 · 베타 열기·재열기 방향·수단 결과 {compared}행 일치");
    }

    private static int VerifyBetaComparison(BicycleInput input, IReadOnlyDictionary<string, string> expected, double[][] rows, string name)
    {
        var result = BicycleAnalysis.CalculateBetaComparison(input);
        if (result.Los != expected["OverallLOS"] || !(Math.Abs(result.Speed!.Value - Parse(expected["AvgTravelSpeed_kmph"])) <= 1e-9) ||
            !(Math.Abs(result.Ratio!.Value - Parse(expected["ServiceMeasure"])) <= 1e-9) ||
            !Close(result.Width!.Value, Parse(expected["EffectiveWidth_m"])) || result.Passing!.Count != rows.Length)
            throw new InvalidOperationException($"{name} KHCS 베타 비교 요약 ({result.Ratio:R} / {expected["ServiceMeasure"]})");
        foreach (var (actual, row) in result.Passing.Zip(rows))
        {
            double[] values = [actual.Direction, actual.Mode + 1, actual.Demand, actual.FreeSpeed, actual.Speed,
                actual.OrdinaryPasses, actual.DelayedPasses, actual.OrdinaryLoss, actual.DelayedLoss];
            if (!values.Zip(row).All(pair => Close(pair.First, pair.Second)))
                throw new InvalidOperationException($"{name} KHCS 베타 비교 방향 {actual.Direction} 수단 {actual.Mode + 1} 추월 결과");
        }
        return rows.Length;
    }

    private static void ExpectInvalid(Action action, string expectedMessage)
    {
        try { action(); }
        catch (InvalidDataException error) when (error.Message.Contains(expectedMessage, StringComparison.Ordinal)) { return; }
        throw new InvalidOperationException($"제14장 범위 초과 오류: {expectedMessage}");
    }

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    // The loss aggregates can be tens of thousands of seconds. Headline speed and ratio use absolute 1e-9.
    private static bool Close(double actual, double expected) => Math.Abs(actual - expected) <= 1e-9 + Math.Abs(expected) * 1e-10;
}
