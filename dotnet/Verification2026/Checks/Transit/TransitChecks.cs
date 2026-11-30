using System.Globalization;
using Khcm.Edition2026;

internal static class TransitChecks
{
    public static void Verify(string directory)
    {
        var beta = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var cases = 0;
        var stopRows = 0;
        var mismatches = 0;
        var comparableSchedules = 0;
        var maximumError = 0d;
        var project = Path.Combine(Path.GetTempPath(), $"transit-{Guid.NewGuid():N}.khcm26");
        try
        {
            foreach (var sample in beta)
            {
                var input = TransitFiles.Read(Path.Combine(directory, sample.Key + ".khcs"));
                TransitFiles.Write(project, input);
                var saved = TransitFiles.Read(project);
                if (saved with { Stops = input.Stops } != input || !saved.Stops.SequenceEqual(input.Stops))
                    throw new InvalidOperationException($"{sample.Key} 자체 프로젝트에서 입력이 달라졌습니다.");
                var result = TransitAnalysis.Calculate(saved);
                var comparison = TransitAnalysis.CalculateBetaComparison(saved);
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Require(open.OrderBy(row => row.Key).SequenceEqual(reopen.OrderBy(row => row.Key)),
                    "베타 저장·재열기 후 결과");
                Exact(result.Load.Persons > 0 && input.Seats > 0, "InVehicle.Evaluated");
                Near(result.TargetStop ?? 0, "InVehicle.StopIndex");
                Near(result.Load.PersonsPerSeat, "InVehicle.PersonsPerSeat");
                Near(result.Load.AreaPerPerson, "InVehicle.AreaPerPerson");
                Grade(result.Load.Los, "InVehicle.Los");
                Exact(comparison.EffectiveHeadway.HasValue, "Headway.Evaluated");
                Exact(comparison.HoursFromClock, "Headway.HoursFromFirstLast");
                Near(comparison.EffectiveHeadway ?? 0, "Headway.EffectiveHeadwayMinutes");
                Near(comparison.Hours ?? 0, "Headway.OperatingHours");
                Grade(comparison.HeadwayLos, "Headway.HeadwayLos");
                Grade(comparison.HoursLos, "Headway.OperatingHoursLos");
                Grade(comparison.CombinedOperationLos, "Headway.CombinedLos");
                Exact(result.EffectiveHeadway.HasValue, "Headway.Evaluated");
                if (sample.Key.StartsWith("schedule-", StringComparison.Ordinal))
                {
                    comparableSchedules++;
                    if (!comparison.EffectiveHeadway.HasValue)
                        Require(comparison.Hours is null && result.Hours.HasValue, "배차간격 0의 두 계산 기준");
                    if (sample.Key is "schedule-earlier-than-day-40" or "schedule-longer-than-day-6" or "schedule-seconds-6")
                        Require(!result.HoursFromClock && result.Hours == 18, "일 운행시간의 시각 범위·형식과 직접 입력 대체");
                }
                else if (result.EffectiveHeadway.HasValue)
                {
                    Near(result.EffectiveHeadway, "Headway.EffectiveHeadwayMinutes");
                    Near(result.Hours, "Headway.OperatingHours");
                    Grade(result.HeadwayLos, "Headway.HeadwayLos");
                    Grade(result.HoursLos, "Headway.OperatingHoursLos");
                }
                else
                {
                    Require(result.Hours == 20.5 && result.HoursLos == "A" &&
                        open["Headway.OperatingHoursLos"] == "Unknown", "배차간격 0에서 독립 운행시간 판정");
                    mismatches++;
                }
                Require(comparison.Load == result.Load && comparison.Stops.SequenceEqual(result.Stops) &&
                    comparison.Dwell == result.Dwell && comparison.StopCapacity == result.StopCapacity &&
                    comparison.PersonCapacity == result.PersonCapacity, "운행 평가 외 대중교통 산정값");
                Exact(result.BerthCapacity.HasValue, "BerthStop.Evaluated");
                Near(result.Dwell, "BerthStop.DwellTime");
                Near(result.Clearance, "BerthStop.ClearanceTime");
                Near(result.Adjustment, "BerthStop.FactorR");
                Near(result.Berths, "BerthStop.BerthCount");
                Near(result.Efficiency, "BerthStop.EfficiencyN");
                Near(result.BerthCapacity, "BerthStop.BerthVehicleCapacity");
                Near(result.StopCapacity, "BerthStop.StopVehicleCapacity");
                Near(result.PersonCapacity, "BerthStop.StopPersonCapacity");

                var stops = open["Route.Stops"].Split(';', StringSplitOptions.RemoveEmptyEntries);
                Require(result.Stops.Count == stops.Length, "산정된 정류장 개수");
                foreach (var (stop, reference) in result.Stops.Zip(stops))
                {
                    var fields = reference.Split('|');
                    Require(stop.Number == Number(fields[0]) && stop.Stop.Boarding == Number(fields[1]) &&
                        stop.Stop.Alighting == Number(fields[2]) && stop.Load.Persons == Number(fields[3]),
                        $"{stop.Number}번 정류장 승차·하차·재차 인원");
                    Close(stop.BoardingRate, Number(fields[4]), $"{stop.Number}번 정류장 승차 요율");
                    Close(stop.Dwell, Number(fields[5]), $"{stop.Number}번 정류장 정차시간");
                    Require(Los(stop.Load.Los) == fields[6], $"{stop.Number}번 정류장 서비스수준");
                    stopRows++;
                }
                cases++;

                void Require(bool condition, string metric)
                {
                    if (!condition) throw new InvalidOperationException($"{sample.Key} {metric} 비교 실패");
                }

                void Exact(bool actual, string metric) => Require(actual == bool.Parse(open[metric]), metric);
                void Grade(string? actual, string metric) => Require(Los(actual) == open[metric], metric);
                void Near(double? actual, string metric) => Close(actual ?? double.NaN, Number(open[metric]), metric);
                void Close(double actual, double expected, string metric)
                {
                    var error = Math.Abs(actual - expected);
                    Require(error <= 1e-9, $"{metric} ({actual:R} / {expected:R})");
                    maximumError = Math.Max(maximumError, error);
                }
            }
        }
        finally { File.Delete(project); }
        if (cases != 91 || comparableSchedules != 16 || stopRows != 120 || mismatches != 1)
            throw new InvalidOperationException($"제15장 베타 증거 건수 {cases}/{stopRows}/{mismatches}를 확인하세요.");
        Console.WriteLine($"제15장 KHCS 베타 비교 {cases}건 · 배차·운행시간 추가 경계 {comparableSchedules}건 · 정류장 {stopRows}행 · 최대 수치 차이 {maximumError:G9}");
        VerifyBerthLengths(directory);
        VerifyPreciseBerthLengths(Path.Combine(directory, "PreciseBerthLengths"));
        VerifyStopEdges(Path.Combine(directory, "StopEdges"));
        VerifyFareAndQueue(Path.Combine(directory, "FareAndQueue"));
        VerifyZeroInputs(Path.Combine(directory, "ZeroInputs"));
        VerifyNames(Path.Combine(directory, "Names"));
        VerifyHoursExchange(Path.Combine(directory, "HoursExchange"));
    }

    private static void VerifyHoursExchange(string directory)
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Require(samples.Count == 18, "일 운행시간 파일 교환 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-transit-hours-");
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var sample in samples)
            {
                var name = sample.Key + ".khcs";
                var input = TransitFiles.Read(Path.Combine(directory, "input", name));
                var beta = TransitFiles.Read(Path.Combine(directory, "beta", name));
                TransitFiles.Write(project, input);
                var reopened = TransitFiles.Read(project);
                TransitFiles.WriteOfficial(exchange, reopened);
                var exported = TransitFiles.Read(exchange);
                Require(reopened with { Stops = input.Stops } == input && exported with { Stops = input.Stops } == input,
                    $"{name} 원래 운행시간과 시각, 공란 보존");
                var hoursLine = File.ReadLines(exchange).Single(line => line.StartsWith("OperHours=", StringComparison.Ordinal));
                Require(!hoursLine.Contains('E') && (hoursLine == "OperHours=") == input.OperatingHoursBlank,
                    $"{name} 공란과 십진수 운행시간 표기");
                Check(TransitAnalysis.CalculateBetaComparison(exported), "open");
                Check(TransitAnalysis.CalculateBetaComparison(beta), "reopen");
                var manual = TransitAnalysis.Calculate(exported);
                if (sample.Key == "clock-with-invalid-fallback")
                    Require(manual.HoursFromClock && manual.Hours == 17, $"{name} 첫차·막차에서 유효한 운행시간을 계산");
                else if (input.OperatingHours > 24)
                    Require(manual.Hours is null && manual.HoursLos is null && manual.Notices.Any(notice => notice.Contains("24시간")) &&
                        manual.HeadwayLos == "B" && manual.StopCapacity is > 0, $"{name} 일 운행시간 외 결과를 표시");

                void Check(TransitResult result, string stage)
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    string Grade(string key) => expected[key] == "Unknown" ? "" : expected[key][3..];
                    double Number(string key) => double.Parse(expected[key], CultureInfo.InvariantCulture);
                    Require(result.HoursFromClock == bool.Parse(expected["Headway.HoursFromFirstLast"]) &&
                        Math.Abs((result.Hours ?? 0) - Number("Headway.OperatingHours")) <= 1e-10 &&
                        Math.Abs((result.EffectiveHeadway ?? 0) - Number("Headway.EffectiveHeadwayMinutes")) <= 1e-10 &&
                        (result.HoursLos ?? "") == Grade("Headway.OperatingHoursLos") &&
                        (result.HeadwayLos ?? "") == Grade("Headway.HeadwayLos") &&
                        (result.CombinedOperationLos ?? "") == Grade("Headway.CombinedLos"), $"{name} {stage} 베타 결과");
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제15장 일 운행시간과 첫차·막차의 베타 교환 {samples.Count}건 · 원시 결과 일치");
    }

    private static void VerifyNames(string directory)
    {
        var files = Directory.GetFiles(directory, "*.khcs");
        if (files.Length != 7) throw new InvalidOperationException("제15장 노선명 및 정류장명 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-transit-names-");
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var file in files)
            {
                var input = TransitFiles.Read(file);
                var beta = TransitFiles.Read(Path.Combine(directory, "BetaSaved", Path.GetFileName(file)));
                TransitFiles.Write(project, input);
                var restored = TransitFiles.Read(project);
                TransitFiles.WriteOfficial(exchange, restored);
                var exported = TransitFiles.Read(exchange);
                if (!NamesMatch(input, beta) || !NamesMatch(input, restored) || !NamesMatch(input, exported))
                    throw new InvalidOperationException($"{Path.GetFileName(file)} 노선명과 정류장명 보존");
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제15장 노선명 및 정류장명 {files.Length}건 · 자체 파일·KHCS 저장명 일치");

        static bool NamesMatch(TransitInput left, TransitInput right) =>
            left.Name == right.Name && left.Stops.Select(stop => stop.Name).SequenceEqual(right.Stops.Select(stop => stop.Name));
    }

    private static void VerifyZeroInputs(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 26) throw new InvalidOperationException("제15장 0 및 소수 입력 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-transit-zero-");
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var sample in samples)
            {
                var input = TransitFiles.Read(Path.Combine(directory, sample.Key + ".khcs"));
                TransitFiles.Write(project, input);
                var restored = TransitFiles.Read(project);
                if (restored with { Stops = input.Stops } != input || !restored.Stops.SequenceEqual(input.Stops))
                    throw new InvalidOperationException($"{sample.Key} 자체 프로젝트 입력");
                if (sample.Key == "fractional-bus-persons")
                {
                    try
                    {
                        TransitFiles.WriteOfficial(exchange, restored);
                        throw new InvalidOperationException("KHCS에 차량당 승객 수의 소수 입력을 내보냈습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("차량당 승객 수")) { }
                    if (TransitAnalysis.Calculate(restored).PersonCapacity is not > 0)
                        throw new InvalidOperationException("편람 용량 계산에서 소수 입력이 누락됐습니다.");
                }
                else
                {
                    TransitFiles.WriteOfficial(exchange, restored);
                    var reopened = TransitFiles.Read(exchange);
                    if (reopened with { Stops = input.Stops } != input || !reopened.Stops.SequenceEqual(input.Stops))
                        throw new InvalidOperationException($"{sample.Key} KHCS 입력 왕복");
                    restored = reopened;
                }

                if (sample.Key == "zero-routes" && (restored.RouteCount != 0 || TransitAnalysis.Calculate(restored).EffectiveHeadway != 12))
                    throw new InvalidOperationException("노선 수 0의 원본 및 계산 기본값");
                if (sample.Key == "zero-berth" && (restored.Berths != 0 || TransitAnalysis.Calculate(restored).Berths != 1))
                    throw new InvalidOperationException("정차면 수 0의 원본 및 계산 기본값");
                if (sample.Key == "sixty-stops" && (restored.Stops.Count != 60 || restored.TargetStop != 60))
                    throw new InvalidOperationException("60개 정류장과 마지막 대상 정류장 보존");
                var beta = TransitAnalysis.CalculateBetaComparison(restored);
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var metrics = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var evaluated = beta.Load.PersonsPerSeat.HasValue;
                    if (evaluated != bool.Parse(metrics["InVehicle.Evaluated"]) ||
                        beta.BerthCapacity.HasValue != bool.Parse(metrics["BerthStop.Evaluated"]) ||
                        Los(beta.Load.Los) != metrics["InVehicle.Los"])
                        throw new InvalidOperationException($"{sample.Key} {stage} 결과 제공 여부와 등급");
                    Near(evaluated ? beta.TargetStop : null, "InVehicle.StopIndex");
                    Near(beta.Load.PersonsPerSeat, "InVehicle.PersonsPerSeat");
                    Near(beta.Load.AreaPerPerson, "InVehicle.AreaPerPerson");
                    Near(beta.EffectiveHeadway, "Headway.EffectiveHeadwayMinutes");
                    Near(beta.Dwell, "BerthStop.DwellTime");
                    Near(beta.Clearance, "BerthStop.ClearanceTime");
                    Near(beta.Berths, "BerthStop.BerthCount");
                    Near(beta.BerthCapacity, "BerthStop.BerthVehicleCapacity");
                    Near(beta.StopCapacity, "BerthStop.StopVehicleCapacity");
                    Near(beta.PersonCapacity, "BerthStop.StopPersonCapacity");
                    var stops = metrics["Route.Stops"].Split(';', StringSplitOptions.RemoveEmptyEntries);
                    if (beta.Stops.Count != stops.Length) throw new InvalidOperationException($"{sample.Key} 정류장 수");
                    foreach (var (stop, reference) in beta.Stops.Zip(stops))
                    {
                        var fields = reference.Split('|');
                        Close(stop.BoardingRate, Number(fields[4]), "정류장 승차시간/인");
                        Close(stop.Dwell, Number(fields[5]), "정류장 정차시간");
                        if (Los(stop.Load.Los) != fields[6]) throw new InvalidOperationException($"{sample.Key} 정류장 서비스수준");
                    }

                    void Near(double? value, string metric) => Close(value ?? 0, Number(metrics[metric]), metric);

                    void Close(double value, double expected, string metric)
                    {
                        if (!double.IsFinite(value) || Math.Abs(value - expected) > Math.Max(1e-9, Math.Abs(expected) * 1e-15))
                            throw new InvalidOperationException($"{sample.Key} {stage} {metric} ({value:R} / {expected:R})");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제15장 0 및 소수 입력 {samples.Count}건 · KHCS 열기·재열기 결과 일치");
    }

    private static void VerifyFareAndQueue(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 33) throw new InvalidOperationException("제15장 요금과 대기비율 베타 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-fare-queue-");
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var sample in samples)
            {
                var input = TransitFiles.Read(Path.Combine(directory, sample.Key + ".khcs"));
                TransitFiles.Write(project, input);
                TransitFiles.WriteOfficial(exchange, TransitFiles.Read(project));
                var reopened = TransitFiles.Read(exchange);
                if (reopened with { Stops = input.Stops } != input || !reopened.Stops.SequenceEqual(input.Stops))
                    throw new InvalidOperationException($"{sample.Key} 요금과 대기비율 입력 왕복");

                var manual = TransitAnalysis.Calculate(reopened);
                var beta = TransitAnalysis.CalculateBetaComparison(reopened);
                Check(manual, "편람 예제 적용");
                Check(beta, "베타 비교");

                void Check(TransitResult result, string method)
                {
                    var metrics = new Dictionary<string, double?>
                    {
                        ["BerthStop.DwellTime"] = result.Dwell,
                        ["BerthStop.FactorR"] = result.Adjustment,
                        ["BerthStop.BerthVehicleCapacity"] = result.BerthCapacity,
                        ["BerthStop.StopVehicleCapacity"] = result.StopCapacity,
                        ["BerthStop.StopPersonCapacity"] = result.PersonCapacity,
                    };
                    foreach (var stage in new[] { "open", "reopen" })
                    {
                        var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                        foreach (var (metric, actual) in metrics)
                            if (actual is not double value || Math.Abs(value - Number(expected[metric])) > 1e-9 || !double.IsFinite(value))
                                throw new InvalidOperationException($"{sample.Key} {method} {stage} {metric} 베타 원시 결과");
                    }
                }
            }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제15장 요금과 대기비율 {samples.Count}건 · 정차시간과 보정계수 및 용량 원시 결과 일치");
    }

    private static void VerifyStopEdges(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        if (samples.Count != 8) throw new InvalidOperationException("제15장 정류장 경계 베타 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-stop-edges-");
        var rows = 0;
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var sample in samples)
            {
                var input = TransitFiles.Read(Path.Combine(directory, sample.Key + ".khcs"));
                TransitFiles.Write(project, input);
                var saved = TransitFiles.Read(project);
                if (saved.TargetStop != input.TargetStop || !saved.Stops.SequenceEqual(input.Stops))
                    throw new InvalidOperationException($"{sample.Key} 대상 정류장 및 승하차 입력 보존");
                if (input.TargetStop <= input.Stops.Count)
                {
                    TransitFiles.WriteOfficial(exchange, saved);
                    var restored = TransitFiles.Read(exchange);
                    if (restored.TargetStop != input.TargetStop || !restored.Stops.SequenceEqual(input.Stops))
                        throw new InvalidOperationException($"{sample.Key} KHCS 대상 정류장 및 승하차 입력 보존");
                }
                else
                {
                    try
                    {
                        TransitFiles.WriteOfficial(exchange, saved);
                        throw new InvalidOperationException("목록 밖 대상 번호를 포함한 KHCS 내보내기를 허용했습니다.");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("정류장 목록에 없습니다")) { }
                }
                var manual = TransitAnalysis.Calculate(saved);
                var beta = TransitAnalysis.CalculateBetaComparison(saved);
                if (manual.TargetStop != beta.TargetStop || manual.Dwell != beta.Dwell || !manual.Stops.SequenceEqual(beta.Stops))
                    throw new InvalidOperationException($"{sample.Key} 편람·베타 정류장 산정값");
                if (input.TargetStop > 0 && input.TargetStop != manual.TargetStop &&
                    !manual.Notices.Any(note => note.Contains($"지정한 {input.TargetStop}번 정류장")))
                    throw new InvalidOperationException($"{sample.Key} 대상 정류장 대체 안내");

                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var stops = expected["Route.Stops"].Split(';', StringSplitOptions.RemoveEmptyEntries);
                    if (beta.Stops.Count != stops.Length || (beta.TargetStop ?? 0) != Number(expected["InVehicle.StopIndex"]) ||
                        Math.Abs(beta.Dwell - Number(expected["BerthStop.DwellTime"])) > 1e-9)
                        throw new InvalidOperationException($"{sample.Key} {stage} 대상 정류장 및 대표 정차시간");
                    foreach (var (stop, record) in beta.Stops.Zip(stops))
                    {
                        var fields = record.Split('|');
                        if (stop.Number != Number(fields[0]) || stop.Stop.Boarding != Number(fields[1]) || stop.Stop.Alighting != Number(fields[2]) ||
                            stop.Load.Persons != Number(fields[3]) || Math.Abs(stop.BoardingRate - Number(fields[4])) > 1e-9 ||
                            Math.Abs(stop.Dwell - Number(fields[5])) > 1e-9 || Los(stop.Load.Los) != fields[6])
                            throw new InvalidOperationException($"{sample.Key} {stage} 정류장 {stop.Number} 베타 원시 결과");
                        rows++;
                    }
                }
            }

            var blank = new TransitStop("미조사", 4, 9) { AlightingBlank = true };
            var draft = new TransitInput { Stops = [blank] };
            TransitFiles.WriteOfficial(exchange, draft);
            var reopened = TransitAnalysis.Calculate(TransitFiles.Read(exchange)).Stops.Single();
            var calculated = TransitAnalysis.Calculate(draft).Stops.Single();
            if (calculated != reopened || calculated.Stop.Alighting != 0 || calculated.Load.Persons != 4)
                throw new InvalidOperationException("미조사 승하차 항목에 남아 있는 값은 산정에서 제외");
        }
        finally { scratch.Delete(true); }
        Console.WriteLine($"제15장 정류장 경계 {samples.Count}건 · KHCS 열기·재열기 정류장 {rows}행 및 대표 정차시간 일치");
    }

    private static void VerifyBerthLengths(string directory)
    {
        var basis = TransitFiles.Read(Path.Combine(directory, "capacity-03.khcs"));
        var cases = File.ReadLines(Path.Combine(directory, "beta-berth-length.csv")).Skip(1)
            .Select(line => line.Split(',')).ToArray();
        var differences = 0;
        var capacityDifferences = 0;
        var maximumError = 0d;
        double[] efficiencies = [1, 1.75, 2.25, 2.55, 2.65];
        var scratch = Directory.CreateTempSubdirectory("khcm-transit-berths-");
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var row in cases)
            {
                var input = basis with
                {
                    Name = row[0], Interrupted = row[1] == "I", BerthsFromLength = true,
                    StopLength = Number(row[2]), BerthLength = Number(row[3]),
                };
                TransitFiles.Write(project, input);
                TransitFiles.WriteOfficial(exchange, TransitFiles.Read(project));
                var reopened = TransitFiles.Read(exchange);
                if (reopened.StopLength != input.StopLength || reopened.BerthLength != input.BerthLength ||
                    !reopened.BerthsFromLength || reopened.Interrupted != input.Interrupted)
                    throw new InvalidOperationException($"{input.Name} 정류장 길이 또는 방식 저장 실패");
                var manual = TransitAnalysis.Calculate(reopened);
                var beta = TransitAnalysis.CalculateBetaComparison(reopened);
                Check(beta.Berths, Number(row[5]), "베타 정차면 수");
                Check(beta.Adjustment, Number(row[6]), "베타 정차면 용량 보정계수");
                Check(beta.Efficiency, Number(row[7]), "베타 이용효율계수");
                Check(beta.BerthCapacity!.Value, Number(row[8]), "베타 정차면 용량");
                Check(beta.StopCapacity!.Value, Number(row[9]), "베타 정류장 버스 용량");
                Check(beta.PersonCapacity!.Value, Number(row[10]), "베타 정류장 승객 용량");

                var expectedBerths = (int)Number(row[4]);
                var expectedEfficiency = efficiencies[Math.Min(expectedBerths, 5) - 1];
                Check(manual.Berths, expectedBerths, "실제 길이에 따른 정차면 수");
                Check(manual.Efficiency, expectedEfficiency, "표 15-10 이용효율계수");
                Check(manual.StopCapacity!.Value, Number(row[8]) * expectedEfficiency, "편람 정류장 버스 용량");
                Check(manual.PersonCapacity!.Value, Number(row[8]) * expectedEfficiency * basis.PassengersPerBus, "편람 정류장 승객 용량");
                if (manual.Berths != beta.Berths) differences++;
                if (manual.StopCapacity != beta.StopCapacity) capacityDifferences++;

                void Check(double actual, double expected, string metric)
                {
                    var error = Math.Abs(actual - expected);
                    if (error > 1e-9 || !double.IsFinite(error))
                        throw new InvalidOperationException($"{input.Name} {metric} ({actual:R} / {expected:R})");
                    maximumError = Math.Max(maximumError, error);
                }
            }
            var justShort = basis with { BerthsFromLength = true, StopLength = 16.1999999999, BerthLength = 5.4 };
            if (TransitAnalysis.Calculate(justShort).Berths != 2)
                throw new InvalidOperationException("정차면 3개에 못 미치는 고정밀 길이");
        }
        finally { scratch.Delete(true); }
        if (cases.Length != 36 || differences != 8 || capacityDifferences != 4)
            throw new InvalidOperationException($"정차면 길이의 대조 및 불일치 건수를 확인하세요. ({cases.Length}/{differences}/{capacityDifferences})");
        Console.WriteLine($"제15장 정차면 길이 경계 베타 원시 결과 {cases.Length}건 · 편람 기준의 정차면 수 차이 {differences}건 · 정류장 용량 차이 {capacityDifferences}건 · 최대 수치 오차 {maximumError:G9}");
    }

    private static void VerifyPreciseBerthLengths(string directory)
    {
        var samples = File.ReadLines(Path.Combine(directory, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var scratch = Directory.CreateTempSubdirectory("khcm-transit-precise-berths-");
        var differences = 0;
        try
        {
            var project = Path.Combine(scratch.FullName, "transit.khcm26");
            var exchange = Path.Combine(scratch.FullName, "transit.khcs");
            foreach (var sample in samples)
            {
                var file = sample.Key + ".khcs";
                var input = TransitFiles.Read(Path.Combine(directory, "input", file));
                var betaSaved = TransitFiles.Read(Path.Combine(directory, "beta", file));
                TransitFiles.Write(project, input);
                TransitFiles.WriteOfficial(exchange, TransitFiles.Read(project));
                var exported = TransitFiles.Read(exchange);
                Require(exported with { Stops = input.Stops } == input &&
                    betaSaved.StopLength == input.StopLength && betaSaved.BerthLength == input.BerthLength,
                    "정류장·정차면 길이의 전체 자릿수 보존");
                var key = sample.Key.Split('-');
                var count = int.Parse(key[1], CultureInfo.InvariantCulture) - (key[2] == "below" ? 1 : 0);
                var manual = TransitAnalysis.Calculate(exported);
                Require(manual.Berths == count, "센티미터·밀리미터 배수의 정차면 수");
                Require(manual.Hours == 20.5 && manual.HoursLos == "A" && manual.HoursFromClock == (key[0] == "C"),
                    "정차면 수와 독립적인 일 운행시간");
                var efficiency = count switch { 2 => 1.75, 3 => 2.25, 4 => 2.55, _ => 2.65 };
                Require(manual.Efficiency == efficiency &&
                    Math.Abs(manual.StopCapacity!.Value - manual.BerthCapacity!.Value * efficiency) < 1e-9,
                    "표 15-10의 이용효율과 정류장 용량");

                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", betaSaved) })
                {
                    var metrics = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var beta = TransitAnalysis.CalculateBetaComparison(value);
                    Require(beta.Berths == Number(metrics["BerthStop.BerthCount"]) &&
                        beta.Efficiency == Number(metrics["BerthStop.EfficiencyN"]), "KHCS 정차면 수와 이용효율");
                    Require(Math.Abs(beta.StopCapacity!.Value - Number(metrics["BerthStop.StopVehicleCapacity"])) < 1e-9 &&
                        Math.Abs(beta.PersonCapacity!.Value - Number(metrics["BerthStop.StopPersonCapacity"])) < 1e-9,
                        "KHCS 정류장 버스·승객 용량");
                    Require((beta.Hours ?? 0) == Number(metrics["Headway.OperatingHours"]) &&
                        Los(beta.HoursLos) == metrics["Headway.OperatingHoursLos"] &&
                        beta.HoursFromClock == bool.Parse(metrics["Headway.HoursFromFirstLast"]), "KHCS 일 운행시간과 등급");
                    if (stage == "open" && beta.Berths != manual.Berths) differences++;
                }

                void Require(bool pass, string label)
                {
                    if (!pass) throw new InvalidOperationException($"{sample.Key} {label}");
                }
            }
        }
        finally { scratch.Delete(true); }
        if (samples.Count != 18 || differences != 6)
            throw new InvalidOperationException($"정밀 정차면 길이의 대조 및 차이 건수 {samples.Count}/{differences}");
        Console.WriteLine("제15장 0.01·0.001m 정차면 길이의 정밀 경계 18건 · 베타 정차면 수 차이 6건 · 일 운행시간 교차 검증");
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static string Los(string? grade) => grade is null ? "Unknown" : "Los" + grade;
}
