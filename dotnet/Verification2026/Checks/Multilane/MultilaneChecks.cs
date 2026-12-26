using System.Globalization;
using Khcm.Edition2026;

internal static class MultilaneChecks
{
    public static void Run(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
        Check(cases.Length == 34, "베타 왕복 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-multilane-beta-");
        try
        {
            SectionTableChecks.Run(work.FullName);
            var exchange = Path.Combine(work.FullName, "exchange.khcs");
            for (var number = 1; number <= 4; number++)
            {
                var example = MultilaneExamples.Load(number);
                MultilaneFiles.WriteOfficial(exchange, example);
                Check(MultilaneFiles.Read(exchange).Segments.SequenceEqual(example.Segments), "편람 예제 KHCS 내보내기");
            }
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.Count == 13 && open.OrderBy(pair => pair.Key).SequenceEqual(reopen.OrderBy(pair => pair.Key)),
                    name + " 베타 열기·재열기 결과");
                double Metric(string key) => double.Parse(open[key], CultureInfo.InvariantCulture);
                void Match(double? value, string key) => Near(value, Metric(key), name + " " + key);

                var input = MultilaneFiles.Read(Path.Combine(folder, name + ".khcs"));
                MultilaneFiles.WriteOfficial(exchange, input);
                var copy = MultilaneFiles.Read(exchange);
                Check(copy.Segments.SequenceEqual(input.Segments) &&
                    copy with { Segments = input.Segments } == input, name + " KHCS 교환 입력");
                if (name is "ii-11" or "design-10")
                {
                    Check(MultilaneAnalysis.Classify(copy) == MultilaneType.Arterial, name + " 3km 적용 한계");
                    Rejected(() => MultilaneAnalysis.Calculate(copy), name + " 제12장 적용 대상");
                    continue;
                }

                var result = MultilaneAnalysis.Calculate(copy);
                if (result.Design is { } design)
                {
                    Check((design.Los ?? "") == open["PlanLOS"], name + " 계획 LOS");
                    Match(design.LinkLanes, "SegmentLaneNo");
                    Match(design.SignalLanes ?? 0, "CriticalLaneNo");
                    Match(design.LinkService, "SegmentServiceFlow");
                    Match(design.SignalService ?? 0, "CriticalServiceFlow");
                    Match(design.LinkCapacity ?? 0, result.Type == MultilaneType.TypeI ? "Capacity" : "LinkCapacity");
                    Match(design.SignalCapacity ?? 0, "IntersectionCapacity");
                    Match(design.MaximumSpeed ?? 0, "MaxSpeed");
                    Match(design.Speed ?? 0, "PlanSpeed");
                    Match(design.Density ?? 0, "Density");
                }
                else
                {
                    Check(result.Los == open["OverallLOS"], name + " 운영 LOS");
                    if (result.Type == MultilaneType.TypeII)
                        Match(result.Speed, "OverallSpeed");
                    else
                    {
                        Match(result.Rows.Single().Capacity, "Capacity");
                        if (name == "i-80-4300")
                            Check(result.Density is null && Metric("Density") == 28, name + " 과포화 밀도 표시");
                        else
                            Match(result.Density, "Density");
                    }
                }
            }

            var original = File.ReadAllBytes(exchange);
            var operating = MultilaneFiles.Read(Path.Combine(folder, "ii-03.khcs"));
            var custom = operating with { SaturationFlow = 1900 };
            Rejected(() => MultilaneFiles.WriteOfficial(exchange, custom), "사용자 지정 운영 포화교통류율 손실 차단");
            Check(original.SequenceEqual(File.ReadAllBytes(exchange)), "KHCS 기존 파일 보존");
            var local = Path.Combine(work.FullName, "operating.khcm26");
            MultilaneFiles.Write(local, custom);
            var persisted = MultilaneFiles.Read(local);
            Check(persisted.SaturationFlow == 1900, "운영 포화교통류율 저장");
            Near(MultilaneAnalysis.Calculate(persisted).Rows.Single().Capacity, 2850, "식 6-3 변경 용량");
        }
        finally { work.Delete(true); }
        VerifyGeometryTables();
        VerifySignalAndServiceTables();
        VerifyAggregateSpeedBoundaries(Path.Combine(folder, "BetaAggregateSpeed"));
        VerifySpecialSections();
        VerifyMeasuredWorkGeometry(folder);
        VerifyBetaOperation(folder, "Beta70", "70km/h", 33);
        VerifyBetaOperation(folder, "Beta80-100", "80·100km/h", 45);
        VerifyBetaOperation(folder, "BetaLaneOperation", "차로 수 경계", 65, expectedMetrics: 21);
        VerifyBetaOperation(folder, "BetaInputBoundaries", "소구간 입력 경계", 91, expectedMetrics: 21);
        VerifyBetaOperation(folder, "BetaAggregateSpeed", "전체 구간 속도 경계", 6, expectedMetrics: 21);
        var accessBoundary = MultilaneFiles.Read(Path.Combine(folder, "BetaInputBoundaries", "precision-near.khcs"));
        Near(MultilaneAnalysis.Calculate(accessBoundary).Rows[0].MaxCar, 85, "유출입 밀도의 편람 경계 초과");
        Near(MultilaneAnalysis.CalculateBetaComparison(accessBoundary).Rows[0].MaxCar, 86, "베타 자료형에서의 유출입 밀도 경계");
        VerifyBetaDesign(folder, "BetaDesign", 52);
        VerifyBetaDesign(folder, "BetaLaneDesign", 13);
        VerifySignalLimit(Path.Combine(folder, "BetaSignalLimit"));
        Console.WriteLine("제6장 다차로도로 · 유형 I 운영 11건 · 유형 II 운영 12건 · 계획·설계 11건 베타 왕복");
    }

    private static void VerifySignalLimit(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm26-multilane-signal-limit-");
        var betaArterials = 0;
        var manualArterialsCalculatedByBeta = 0;
        var rowCount = 0;
        var maximumError = 0d;
        try
        {
            var local = Path.Combine(work.FullName, "road.khcm26");
            var official = Path.Combine(work.FullName, "road.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = MultilaneFiles.Read(Path.Combine(folder, name + ".khcs"));
                MultilaneFiles.Write(local, input);
                var saved = MultilaneFiles.Read(local);
                MultilaneFiles.WriteOfficial(official, saved);
                var reopened = MultilaneFiles.Read(official);
                Check(saved.Segments.SequenceEqual(input.Segments) && reopened.Segments.SequenceEqual(input.Segments) &&
                    reopened with { Segments = input.Segments } == input, name + " 신호 밀도·구간 입력 보존");

                var fields = name.Split('-');
                var expectedManual = name switch
                {
                    "operate-70-zero" => MultilaneType.TypeII,
                    "operate-80-zero" => MultilaneType.TypeI,
                    "two-6" => MultilaneType.TypeII,
                    _ when fields[0] is "two" or "override" || int.Parse(fields[2], CultureInfo.InvariantCulture) >= 2
                        => MultilaneType.Arterial,
                    _ => MultilaneType.TypeII,
                };
                Check(MultilaneAnalysis.Classify(reopened) == expectedManual, name + " 표 6-1·6-6으로 유형 결정");
                if (expectedManual == MultilaneType.Arterial)
                    Rejected(() => MultilaneAnalysis.Calculate(reopened), name + " 제12장 적용 범위");

                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var resaved = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.OrderBy(row => row.Key).SequenceEqual(resaved.OrderBy(row => row.Key)), name + " 베타 재열기");
                if (!bool.Parse(open["IsValid"]))
                {
                    Check(open["RoadType"] == "UrbanArterial", name + " 베타 분석 분기");
                    Rejected(() => MultilaneAnalysis.CalculateBetaComparison(reopened), name + " 베타 상한 초과");
                    betaArterials++;
                    continue;
                }

                var beta = MultilaneAnalysis.CalculateBetaComparison(reopened);
                Check(beta.Type.ToString() == open["RoadType"], name + " 베타 분기");
                if (expectedManual == MultilaneType.Arterial)
                {
                    manualArterialsCalculatedByBeta++;
                    Check(beta.Warnings.Any(warning => warning.Contains("제12장", StringComparison.Ordinal)), name + " 베타와 편람의 분기 차이 안내");
                }
                if (beta.Design is { } plan)
                {
                    Check((plan.Los ?? "") == open["PlanLOS"], name + " 베타 설계 서비스수준");
                    Match(plan.Peak, "Vp");
                    Match(plan.LinkService, "SegmentServiceFlow");
                    Match(plan.SignalService, "CriticalServiceFlow");
                    Match(plan.LinkCapacity, beta.Type == MultilaneType.TypeI ? "Capacity" : "LinkCapacity");
                    Match(plan.SignalCapacity, "IntersectionCapacity");
                    Match(plan.Speed, "PlanSpeed");
                    Match(plan.Density, "Density");
                }
                else
                {
                    Check(beta.Los == open["OverallLOS"], name + " 베타 구간 서비스수준");
                    Match(beta.OverallRatio, "OverallVC");
                    Match(beta.Speed, "OverallSpeed");
                    Match(beta.Density, "Density");
                    if (beta.Type == MultilaneType.TypeI)
                    {
                        Match(beta.Rows.Single().Capacity, "Capacity");
                        continue;
                    }
                    var rows = open["MultilaneSegments"].Split(';');
                    Check(rows.Length == beta.Rows.Count, name + " 베타 소구간 수");
                    foreach (var (row, raw) in beta.Rows.Zip(rows))
                    {
                        var values = raw.Split('|');
                        MatchValue(row.Speed, values[12], "소구간 속도");
                        MatchValue(row.Capacity / row.Segment.Lanes, values[13], "차로당 용량");
                        Check(row.Los == values[15], name + " 베타 소구간 서비스수준");
                        rowCount++;
                    }
                }

                void Match(double? actual, string metric) => MatchValue(actual, open[metric], metric);
                void MatchValue(double? actual, string raw, string metric)
                {
                    var expected = double.Parse(raw, CultureInfo.InvariantCulture);
                    var value = actual ?? 0;
                    Near(value, expected, name + " " + metric);
                    maximumError = Math.Max(maximumError, Math.Abs(value - expected));
                }
            }
        }
        finally { work.Delete(true); }
        Check(cases.Count == 33 && betaArterials == 9 && manualArterialsCalculatedByBeta == 13 && rowCount == 12,
            "신호 밀도 경계 시험 건수");
        Console.WriteLine($"제6장 신호 밀도 경계 베타 {cases.Count}건 · 베타 제12장 분기 {betaArterials}건 · 편람에서만 제12장 {manualArterialsCalculatedByBeta}건 · 소구간 {rowCount}행 · 최대 수치 차이 {maximumError:G9}");
    }

    private static void VerifyBetaDesign(string fixtureRoot, string subfolder, int expectedCases)
    {
        var folder = Path.Combine(fixtureRoot, subfolder);
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
        Check(cases.Length == expectedCases, "KHCS 계획·설계 사례 수");
        var maximumDifference = 0d;
        var work = Directory.CreateTempSubdirectory("khcm26-multilane-design-");
        try
        {
            var local = Path.Combine(work.FullName, "design.khcm26");
            var official = Path.Combine(work.FullName, "design.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var file = Path.Combine(folder, name + ".khcs");
                if (!File.Exists(file)) file = Path.Combine(fixtureRoot, name + ".khcs");
                var input = MultilaneFiles.Read(file);
                MultilaneFiles.Write(local, input);
                MultilaneFiles.WriteOfficial(official, MultilaneFiles.Read(local));
                VerifyWireLaneCounts(file, official, name);
                var exchanged = MultilaneFiles.Read(official);
                Check(exchanged.Segments.SequenceEqual(input.Segments) &&
                    exchanged with { Segments = input.Segments } == input, name + " 계획·설계 입력 왕복");

                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.Count == 21 && open.OrderBy(pair => pair.Key).SequenceEqual(reopen.OrderBy(pair => pair.Key)),
                    name + " 베타 계산 재열기");
                void Match(double? actual, string metric)
                {
                    var expected = double.Parse(open[metric], CultureInfo.InvariantCulture);
                    var value = actual ?? 0;
                    Near(value, expected, name + " " + metric);
                    maximumDifference = Math.Max(maximumDifference, Math.Abs(value - expected));
                }

                var result = MultilaneAnalysis.CalculateBetaComparison(exchanged);
                var plan = result.Design ?? throw new InvalidOperationException(name);
                Check(result.IsBetaComparison && result.Type.ToString() == open["RoadType"] &&
                    (plan.Los ?? "") == open["PlanLOS"], name + " 유형과 LOS");
                var designCheck = bool.Parse(open["HasDesignCheck"]);
                Check(plan.LinkCapacity.HasValue == designCheck && plan.Ratio.HasValue == designCheck &&
                    (plan.Los is not null) == designCheck, name + " 설계안 검토 여부");
                Match(designCheck ? exchanged.PlanLanes : 0, "PlanDirLaneNo");
                Match(plan.Peak, "Vp");
                Match(plan.LinkLanes, "SegmentLaneNo");
                Match(plan.SignalLanes, "CriticalLaneNo");
                Match(plan.LinkService, "SegmentServiceFlow");
                Match(plan.SignalService, "CriticalServiceFlow");
                Match(plan.LinkCapacity, result.Type == MultilaneType.TypeI ? "Capacity" : "LinkCapacity");
                Match(plan.SignalCapacity, "IntersectionCapacity");
                Match(plan.Ratio, "PlanVC");
                Match(plan.MaximumSpeed, "MaxSpeed");
                Match(plan.Speed, "PlanSpeed");
                Match(plan.Density, "Density");
            }

            var sampleInput = MultilaneFiles.Read(Path.Combine(fixtureRoot, "BetaDesign", "p80-limit-at.khcs"));
            var manual = MultilaneAnalysis.Calculate(sampleInput);
            var beta = MultilaneAnalysis.CalculateBetaComparison(sampleInput);
            Check(manual.Speed == manual.Design!.MaximumSpeed && beta.Speed < beta.Design!.MaximumSpeed,
                "차로당 500대/시의 기본 분석과 베타 결과 차이");
            var fractional = sampleInput with { Ddhv = 250.00001m };
            Rejected(() => MultilaneAnalysis.CalculateBetaComparison(fractional), "베타 DDHV 정수 범위");
            Rejected(() => MultilaneFiles.WriteOfficial(official, fractional), "베타가 지우는 DDHV의 내보내기 차단");
            MultilaneFiles.Write(local, fractional);
            Check(MultilaneFiles.Read(local).Ddhv == fractional.Ddhv, "자체 프로젝트 DDHV 정밀도 보존");
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제6장 계획·설계 KHCS 베타 대조 · {cases.Length}건 · 최대 절대 차이 {maximumDifference:E3}");
    }

    private static void VerifyWireLaneCounts(string source, string exported, string name)
    {
        var originalLines = File.ReadAllLines(source);
        var exportedLines = File.ReadAllLines(exported);
        Check(originalLines.Single(line => line.StartsWith("LaneNoI=")) ==
            exportedLines.Single(line => line.StartsWith("LaneNoI=")), name + " KHCS 대표·설계 양방향 차로 수");
        static IEnumerable<string> GridLanes(IEnumerable<string> lines) =>
            lines.Where(line => line.StartsWith("SEG=")).Select(line => line.Split('|')[2]);
        var originalGrid = GridLanes(originalLines).ToArray();
        if (originalGrid.Length > 0)
            Check(originalGrid.SequenceEqual(GridLanes(exportedLines)), name + " KHCS 소구간 양방향 차로 수");
    }

    private static void VerifyBetaOperation(string fixtureRoot, string subfolder, string speedLabel, int expectedCases, int expectedMetrics = 18)
    {
        var folder = Path.Combine(fixtureRoot, subfolder);
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
        Check(cases.Length == expectedCases, "KHCS " + speedLabel + " 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-multilane-operation-");
        var count = 0;
        var maximumDifference = 0d;
        void Compare(double? actual, double expected, string key)
        {
            Near(actual, expected, key);
            maximumDifference = Math.Max(maximumDifference, Math.Abs(actual!.Value - expected));
        }
        try
        {
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var file = Path.Combine(folder, name + ".khcs");
                if (!File.Exists(file)) file = Path.Combine(fixtureRoot, name + ".khcs");
                var input = MultilaneFiles.Read(file);
                var local = Path.Combine(work.FullName, name + ".khcm26");
                var official = Path.Combine(work.FullName, name + ".khcs");
                MultilaneFiles.Write(local, input);
                MultilaneFiles.WriteOfficial(official, MultilaneFiles.Read(local));
                VerifyWireLaneCounts(file, official, name);
                var reopenedInput = MultilaneFiles.Read(official);
                Check(input.Segments.SequenceEqual(reopenedInput.Segments) &&
                    reopenedInput with { Segments = input.Segments } == input, name + " 입력 전체 왕복");

                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.Count == expectedMetrics && open.OrderBy(pair => pair.Key).SequenceEqual(reopen.OrderBy(pair => pair.Key)),
                    name + " 베타 재열기");
                double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
                void Match(double? actual, string metric) => Compare(actual, Number(open[metric]), name + " " + metric);

                var result = MultilaneAnalysis.CalculateBetaComparison(reopenedInput);
                Check(result.IsBetaComparison && result.Type.ToString() == open["RoadType"] && result.Los == open["OverallLOS"],
                    name + " KHCS 유형 및 LOS");
                Match(result.OverallRatio, "OverallVC");
                if (result.Type == MultilaneType.TypeI)
                {
                    Match(result.Density, "Density");
                    var row = result.Rows.Single();
                    Match(row.Peak, "Vp");
                    Match(row.Capacity, "Capacity");
                    Match(row.Segment.Lanes, "DirLaneCount");
                    continue;
                }

                Match(result.Speed, "OverallSpeed");
                var sections = open["MultilaneSegments"].Split(';');
                Check(result.Rows.Count == sections.Length, name + " 소구간 수");
                for (var i = 0; i < sections.Length; i++)
                {
                    var fields = sections[i].Split('|');
                    var row = result.Rows[i];
                    var segment = row.Segment;
                    double?[] values = [(double)segment.LengthKm, segment.Lanes,
                        (double)segment.Volume / (segment.Lanes * (double)input.Phf),
                        segment.Signals / (double)segment.LengthKm, segment.Accesses / (double)segment.LengthKm,
                        row.MaxCar, row.CarSignalLoss, row.TruckSignalLoss, row.CarVolumeLoss, row.TruckVolumeLoss,
                        row.Car, row.Truck, row.Speed, row.Capacity / segment.Lanes, row.Ratio];
                    Check(fields.Length == values.Length + 1 && row.Los == fields[^1], name + " 소구간 LOS");
                    for (var column = 0; column < values.Length; column++)
                        Compare(values[column], Number(fields[column]), $"{name} 소구간 {i + 1} 항목 {column + 1}");
                    count++;
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제6장 {speedLabel} 운영 KHCS 베타 대조 · {cases.Length}건 · 유형 II 소구간 {count}개 · 최대 절대 차이 {maximumDifference:E3}");
    }

    private static void VerifyAggregateSpeedBoundaries(string folder)
    {
        foreach (var (designSpeed, thresholds) in new (int, int[])[]
        {
            (70, [70, 68, 61, 54, 46]), (80, [86, 84, 76, 68, 58]),
        })
        {
            for (var i = 0; i < thresholds.Length; i++)
            {
                var threshold = thresholds[i];
                var slow = threshold - 2;
                var fast = threshold + 1;
                // 20% trucks at 79 km/h, with a 1 km/h signal loss for cars.
                MultilaneSegment Section(string name, int speed, decimal hours) =>
                    new(name, speed * hours, 2, 1000, Signals: 1, GreenRatio: .8m,
                        ObservedCarMaximum: (speed - .2m * 79) / .8m + 1);
                var first = Section("느린 구간", slow, .2m);
                var second = Section("빠른 구간", fast, .4m);
                var input = new MultilaneInput { DesignSpeed = designSpeed, Phf = 1, Heavy = 20, Segments = [first, second] };

                foreach (var offset in new[] { -.0000000001m, 0m, .0000000001m })
                {
                    var modified = second with { ObservedCarMaximum = second.ObservedCarMaximum + offset };
                    var result = MultilaneAnalysis.Calculate(input with { Segments = [first, modified] });
                    var expected = (offset < 0 ? "BCDEF" : "ABCDE")[i].ToString();
                    var normalizedExpected = "ABCDE"[i].ToString();
                    Check(result.Los == normalizedExpected, $"식 6-11·6-12 전체 구간 LOS {designSpeed}/{threshold}/{offset}");
                    if (result.Los != expected)
                        Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 다차로도로 {designSpeed}/{threshold}/{offset} · {result.Speed:R} · {expected} → {result.Los}"));
                    if (offset == 0)
                    {
                        Near(result.Rows[0].Speed, slow, "느린 소구간 평균 통행속도");
                        Near(result.Rows[1].Speed, fast, "빠른 소구간 평균 통행속도");
                        Near(result.Speed, threshold, "편람 식 6-12 통행시간 가중 속도");
                    }
                }
                var sections = Enumerable.Repeat(first, 500).Concat(Enumerable.Repeat(second, 500))
                    .Append(Section("경계 속도 구간", threshold, .3m)).ToArray();
                var ordered = MultilaneAnalysis.Calculate(input with { Segments = sections });
                Array.Reverse(sections);
                var reversed = MultilaneAnalysis.Calculate(input with { Segments = sections });
                Check(ordered.Los == "ABCDE"[i].ToString() && reversed.Los == ordered.Los,
                    $"소구간 1,001개 종합 LOS와 입력 순서 {designSpeed}/{threshold}");
            }
        }
        foreach (var (designSpeed, threshold) in new[] { (70, 61), (80, 76) })
        {
            foreach (var (variant, offset, los) in new[] { ("below", -.01m, "D"), ("equal", 0m, "C"), ("above", .01m, "C") })
            {
                var input = MultilaneFiles.Read(Path.Combine(folder, $"{designSpeed}-{variant}.khcs"));
                var result = MultilaneAnalysis.Calculate(input);
                var extraTime = offset / (threshold + 1);
                var expectedSpeed = threshold + extraTime / (.6m + extraTime);
                Near(result.Speed, (double)expectedSpeed, "같은 KHCS 입력의 편람 전체 통행속도");
                Check(result.Los == los, "같은 KHCS 입력의 편람 전체 서비스수준");
            }
        }
        Console.WriteLine("제6장 유형 II 소구간 종합 속도 · 70·80km/h LOS A~E 경계 50건");
    }

    private static void VerifySignalAndServiceTables()
    {
        var input = new MultilaneInput { Phf = 1 };
        var section = new MultilaneSegment("구간", 100, 2, 1000, Signals: 17);
        MultilaneRow Row(MultilaneSegment segment) => MultilaneAnalysis.Calculate(input with { Segments = [segment] }).Rows.Single();
        (decimal Green, int LowCar, int LowTruck, int HighCar, int HighTruck)[] signals =
            [(.60m, 4, 3, 9, 8), (.65m, 3, 2, 7, 6), (.70m, 2, 2, 5, 5), (.75m, 1, 1, 4, 3), (.80m, 1, 1, 2, 2)];
        foreach (var (green, lowCar, lowTruck, highCar, highTruck) in signals)
        {
            var low = Row(section with { GreenRatio = green });
            var high = Row(section with { GreenRatio = green, Signals = 18 });
            Near(low.CarSignalLoss, lowCar, "표 6-6 하위 밀도 승용차");
            Near(low.TruckSignalLoss, lowTruck, "표 6-6 하위 밀도 중차량");
            Near(high.CarSignalLoss, highCar, "표 6-6 상위 밀도 승용차");
            Near(high.TruckSignalLoss, highTruck, "표 6-6 상위 밀도 중차량");
        }

        int[][] carLoss =
            [[1, 1, 1], [1, 1, 2], [1, 2, 3], [2, 2, 4], [2, 3, 5], [3, 4, 6], [4, 5, 7],
             [4, 6, 8], [6, 8, 10], [8, 10, 12], [9, 11, 16], [12, 14, 19], [16, 19, 22], [20, 23, 24]];
        int[][] truckLoss =
            [[1, 1, 3], [1, 2, 4], [2, 2, 4], [2, 3, 5], [2, 3, 6], [3, 4, 7], [3, 4, 8],
             [4, 5, 9], [4, 6, 10], [5, 7, 12], [6, 8, 14], [7, 9, 17], [9, 12, 20], [10, 15, 24]];
        var counts = new[] { 11, 17, 18 };
        foreach (var (count, band) in counts.Select((count, band) => (count, band)))
        {
            for (var i = 1; i < carLoss.Length; i++)
            {
                var row = Row(section with { Signals = count, Volume = 1000 + 200 * i });
                Near(row.CarVolumeLoss, carLoss[i][band], "표 6-7 승용차");
                Near(row.TruckVolumeLoss, truckLoss[i][band], "표 6-7 중차량");
                var middle = Row(section with { Signals = count, Volume = 900 + 200 * i });
                Near(middle.CarVolumeLoss, (carLoss[i - 1][band] + carLoss[i][band]) / 2d, "표 6-7 승용차 보간");
                Near(middle.TruckVolumeLoss, (truckLoss[i - 1][band] + truckLoss[i][band]) / 2d, "표 6-7 중차량 보간");
            }
            var at500 = Row(section with { Signals = count });
            Near(at500.CarVolumeLoss, 0, "500대/시/차로에서 승용차 추가 감소 없음");
            Near(at500.TruckVolumeLoss, 0, "500대/시/차로에서 중차량 추가 감소 없음");
        }

        foreach (var (speed, capacity, thresholds, services) in new (int, int, decimal[], int[])[]
        {
            (80, 4000, [.25m, .40m, .58m, .75m, 1], [500, 800, 1150, 1500, 2000]),
            (100, 4400, [.27m, .45m, .61m, .80m, 1], [600, 1000, 1350, 1750, 2200]),
        })
            for (var i = 0; i < thresholds.Length; i++)
            {
                var basis = input with { DesignSpeed = speed };
                var segment = section with { Signals = 0, Volume = thresholds[i] * capacity };
                Check(MultilaneAnalysis.Calculate(basis with { Segments = [segment] }).Los == "ABCDE"[i].ToString(), "표 6-8 경계");
                Check(MultilaneAnalysis.Calculate(basis with { Segments = [segment with { Volume = segment.Volume + .01m }] }).Los ==
                    "BCDEF"[i].ToString(), "표 6-8 경계 초과");
                var plan = MultilaneAnalysis.Calculate(basis with { Mode = MultilaneMode.Design, Ddhv = 300, Target = (HighwayServiceLevel)i });
                Near(plan.Design?.LinkService, services[i], "표 6-8 유형 I 서비스 교통량");
            }

        foreach (var (speed, thresholds) in new (int, int[])[] { (70, [70, 68, 61, 54, 46]), (80, [86, 84, 76, 68, 58]) })
            for (var i = 0; i < thresholds.Length; i++)
            {
                var basis = input with { DesignSpeed = speed };
                var segment = section with { GreenRatio = .80m, ObservedCarMaximum = thresholds[i] + 1 };
                Check(MultilaneAnalysis.Calculate(basis with { Segments = [segment] }).Los == "ABCDE"[i].ToString(), "표 6-9 속도 경계");
                Check(MultilaneAnalysis.Calculate(basis with { Segments = [segment with { ObservedCarMaximum = segment.ObservedCarMaximum - .01m }] }).Los ==
                    "BCDEF"[i].ToString(), "표 6-9 속도 경계 미달");
            }

        (decimal Green, int[] Flows)[] designService =
            [(.50m, [200, 500, 800, 950, 1100]), (.60m, [250, 600, 900, 1100, 1500]), (.80m, [350, 800, 1250, 1500, 1750])];
        foreach (var (green, flows) in designService)
            for (var i = 0; i < flows.Length; i++)
            {
                var result = MultilaneAnalysis.Calculate(input with
                {
                    Mode = MultilaneMode.Design, Ddhv = 300, SignalDensity = .25m,
                    CriticalGreen = green, Target = (HighwayServiceLevel)i,
                });
                Near(result.Design?.SignalService, flows[i], "표 6-9 신호 서비스 교통량");
            }
        Console.WriteLine("제6장 표 6-6~6-9 신호·교통량 보정, 선형 보간, 서비스수준과 설계 서비스교통량 경계");
    }

    private static void VerifyMeasuredWorkGeometry(string fixtureRoot)
    {
        const string fixture = "BetaMeasuredWorkGeometry";
        VerifyBetaOperation(fixtureRoot, fixture, "공사구간 교환 한계", 8, expectedMetrics: 21);
        var folder = Path.Combine(fixtureRoot, fixture);
        var records = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToDictionary(group => group.Key);
        var work = Directory.CreateTempSubdirectory("khcm26-multilane-measured-work-");
        try
        {
            foreach (var (speed, lanes, open, expectedSpeed) in new (int, int, int, double?)[]
            {
                (70, 5, 4, 69), (70, 8, 8, 66), (80, 6, 4, 81), (100, 8, 6, null),
            })
            {
                var name = $"{speed}-{lanes}-{open}";
                var baseline = records[name + "-baseline"].Select(row => (row[1], row[2], row[3]));
                var probe = records[name + "-probe"].Select(row => (row[1], row[2], row[3]));
                Check(baseline.SequenceEqual(probe), name + " 베타는 공사 조건 키 없이 계산");
                var original = MultilaneFiles.Read(Path.Combine(folder, name + "-baseline.khcs"));
                var reopenedBeta = Path.Combine(folder, name + "-probe.resaved.khcs");
                Check(!File.ReadLines(reopenedBeta).Any(line => line.StartsWith("Work") || line.StartsWith("ObservedWorkCapacity")),
                    name + " 베타 재저장 시 공사 조건 키 삭제");
                var segment = original.Segments.Single() with { WorkLengthKm = 3, WorkOpenLanes = open };
                var file = Path.Combine(work.FullName, name + ".khcm26");
                var unfinished = original with { Segments = [segment] };
                MultilaneFiles.Write(file, unfinished);
                Check(MultilaneFiles.Read(file).Segments.Single() == segment, name + " 실측 전 공사 입력 보존");
                Rejected(() => MultilaneAnalysis.Calculate(unfinished), name + " 편람 표에 없는 공사 용량 계산 보류");
                var measured = segment with { ObservedWorkCapacity = 2500.125m };
                Rejected(() => (measured with { WorkOpenLanes = 0 }).Validate(), name + " 개방 차로 없는 실측 용량");
                Rejected(() => (measured with { WorkOpenLanes = lanes + 1 }).Validate(), name + " 전체 차로 수를 초과하는 개방 차로");
                MultilaneFiles.Write(file, original with { Segments = [measured] });
                var reopened = MultilaneFiles.Read(file);
                Check(reopened.Segments.Single() == measured, name + " 실측 용량과 개방 차로 수 보존");
                var result = MultilaneAnalysis.Calculate(reopened).Rows.Single();
                Near(result.Capacity, 2500.125, name + " 실측 공사 최종 용량");
                if (expectedSpeed is { } value) Near(result.Speed, value, name + " 개방 차로당 수요를 반영한 속도");
                else Check(result.Speed is null && result.Density is not null, name + " 유형 I 밀도 기준");
                Rejected(() => MultilaneAnalysis.CalculateBetaComparison(reopened), name + " 베타 대조의 공사 자료 유실 방지");
                Rejected(() => MultilaneFiles.WriteOfficial(Path.Combine(work.FullName, name + ".khcs"), reopened),
                    name + " KHCS 내보내기의 공사 자료 유실 방지");
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine("제6장 실측 공사 용량 · 개방 4~8차로와 전 차로 개방 · 베타 특수조건 보존 한계 8건");
    }

    private static void VerifySpecialSections()
    {
        const decimal demand = 1500;
        var input = new MultilaneInput { Name = "구간", Phf = 1 };
        var section = new MultilaneSegment(input.Name, 4, 3, demand);
        MultilaneRow Row(MultilaneSegment segment, int speed = 80) =>
            MultilaneAnalysis.Calculate(input with { DesignSpeed = speed, Segments = [segment] }).Rows.Single();
        foreach (var (meters, factor) in new[] { (999.99m, .939), (1000m, .933), (1999.99m, .933), (2000m, .932) })
        {
            var row = Row(section with { TunnelLengthM = meters });
            Near(row.Capacity, 6000 * factor, "표 2-6 터널 연장");
            Near(row.MaxCar, 87, "터널 적용 전 식 6-4 최대 통행속도");
            var typeTwo = Row(section with { TunnelLengthM = meters }, 70);
            Near(typeTwo.Capacity, 6000 * factor, "70km/h 터널의 단로부 용량 및 표 2-6 보정");
            Near(typeTwo.Speed, 70, "70km/h 터널의 식 6-4 및 차로당 교통량 500대/시");
        }
        var atTunnelCapacity = Row(section with { TunnelLengthM = 1000, Volume = 5598 });
        Check(atTunnelCapacity is { Ratio: 1, Los: "E", Density: 28 }, "유형 I 터널 E/F 용량 경계");
        var overTunnelCapacity = MultilaneAnalysis.Calculate(input with
        {
            DesignSpeed = 70, LimitSpeed = 70, Segments = [section with { TunnelLengthM = 1000, Volume = 5600 }],
        });
        Check(overTunnelCapacity is { Type: MultilaneType.TypeII, Speed: not null } &&
            overTunnelCapacity.Rows[0].Ratio > 1 && overTunnelCapacity.Warnings.Any(note => note.Contains("보정 용량을 초과")),
            "유형 II 터널에서 속도 기준 LOS와 용량 초과 검토 구분");
        foreach (var (lanes, open, factor) in new[] { (4, 3, .953), (4, 2, .904), (4, 1, .810), (3, 2, .933), (3, 1, .836), (2, 1, .873) })
            Near(Row(section with { Lanes = lanes, WorkOpenLanes = open, WorkLengthKm = 2.999m }).Capacity,
                1850 * open * factor, "표 2-14 개방 차로");
        var work = section with { WorkOpenLanes = 2, WorkLengthKm = 3 };
        Near(Row(work).Capacity, 1850 * 2 * .933 * .945, "80km/h·3km 공사");
        Near(Row(work with { WorkLengthKm = 4.999m }, 100).Capacity, 2000 * 2 * .933, "100km/h·5km 미만 공사");
        var combined = work with { TunnelLengthM = 1000, WorkLengthKm = 5, Bendiness = 25, Hilliness = 35 };
        Near(Row(combined, 100).Capacity, 2000 * 2 * .933 * .950 * .933, "100km/h 터널·공사 병행");
        Near(Row(combined, 100).MaxCar, 97 - 2 - 9, "100km/h 식 6-4 굴곡·경사 적용");
        Near(Row(work with { Signals = 1, GreenRatio = .75m }).Capacity, 1850 * 2 * .933 * .945, "공사가 유형 II 병목");
        Near(Row(work with { Signals = 1, GreenRatio = .60m, Lanes = 4, WorkOpenLanes = 3, WorkLengthKm = 2.999m }).Capacity,
            5280, "신호가 유형 II 병목");
        Rejected(() => Row(work, 70), "70km/h 공사 기본 용량 적용 범위");
        Rejected(() => Row(work with { WorkOpenLanes = 3 }), "지원하지 않는 차로폐쇄 조합");

        const decimal measuredCapacity = 2500.125m;
        var measured = work with { ObservedWorkCapacity = measuredCapacity };
        foreach (var speed in new[] { 70, 80, 100 })
            Near(Row(measured, speed).Capacity, (double)measuredCapacity, "실측 공사 최종 용량");
        var measured70 = input with
        {
            DesignSpeed = 70, LimitSpeed = 70, Heavy = 20, LaneWidth = 3.25m, Shoulder = .5m,
            Segments = [measured with { TunnelLengthM = 1000, Signals = 1, GreenRatio = .60m }],
        };
        var measuredResult = MultilaneAnalysis.Calculate(measured70);
        Near(measuredResult.Rows.Single().Capacity, (double)measuredCapacity, "실측 용량의 중차량·차로폭·터널 이중 보정 방지");
        Check(measuredResult.Warnings.Any(note => note.Contains("현장 공사 용량")), "실측 공사 용량 사용 표시");
        var highWorkCapacity = measured70.Segments[0] with { ObservedWorkCapacity = 5000 };
        Near(MultilaneAnalysis.Calculate(measured70 with { Segments = [highWorkCapacity] }).Rows.Single().Capacity,
            3960 / 1.1 * .933, "실측 용량과 별도로 신호가 병목인 경우");
        foreach (var offset in new[] { 0m, .01m })
        {
            var result = MultilaneAnalysis.Calculate(measured70 with
            {
                Segments = [measured with { Volume = measuredCapacity + offset }],
            });
            Check(result.Rows.Single().Ratio > 1 == (offset > 0) &&
                result.Warnings.Any(note => note.Contains("보정 용량을 초과")) == (offset > 0), "실측 공사 용량 초과 경계");
        }
        Rejected(() => Row(section with { ObservedWorkCapacity = measuredCapacity }, 70), "공사 조건 없는 실측 공사 용량");
        Rejected(() => Row(work with { ObservedWorkCapacity = 0 }, 70), "실측 공사 용량의 0 입력");

        var folder = Directory.CreateTempSubdirectory("khcm26-multilane-special-");
        try
        {
            var native = Path.Combine(folder.FullName, "special.khcm26");
            var beta = Path.Combine(folder.FullName, "existing.khcs");
            MultilaneFiles.WriteOfficial(beta, input with { Segments = [section with { LengthKm = 1 }] });
            var previous = File.ReadAllBytes(beta);
            var project = input with { Segments = [combined] };
            MultilaneFiles.Write(native, project);
            Check(MultilaneFiles.Read(native).Segments.Single() == combined, "자체 프로젝트의 터널·공사 입력");
            Rejected(() => MultilaneFiles.WriteOfficial(beta, project), "터널·공사 조건 손실 차단");
            Check(File.ReadAllBytes(beta).SequenceEqual(previous), "터널·공사 내보내기 차단 시 기존 파일 보존");
            var tunnel70 = input with { DesignSpeed = 70, LimitSpeed = 70, Segments = [section with { TunnelLengthM = 1000 }] };
            MultilaneFiles.Write(native, tunnel70);
            Near(MultilaneAnalysis.Calculate(MultilaneFiles.Read(native)).Rows.Single().Capacity, 5598, "70km/h 터널 저장·재열기");
            MultilaneFiles.Write(native, tunnel70 with { Segments = [work] });
            var savedUnsupported = MultilaneFiles.Read(native);
            Check(savedUnsupported.Segments.Single() == work, "70km/h 공사 조건 저장·재열기");
            Rejected(() => MultilaneAnalysis.Calculate(savedUnsupported), "70km/h 공사 계산 보류");
            MultilaneFiles.Write(native, measured70);
            var measuredReopened = MultilaneFiles.Read(native);
            Check(measuredReopened.Segments.Single().ObservedWorkCapacity == measuredCapacity, "실측 공사 용량 저장·재열기");
            Near(MultilaneAnalysis.Calculate(measuredReopened).Rows.Single().Capacity, (double)measuredCapacity,
                "실측 공사 용량 재계산");
            Rejected(() => MultilaneFiles.WriteOfficial(beta, measuredReopened), "실측 공사 용량 베타 손실 차단");
            Check(File.ReadAllBytes(beta).SequenceEqual(previous), "실측 공사 용량 내보내기 제한 시 기존 파일 보존");
            var link70 = tunnel70 with { Segments = [section] };
            MultilaneFiles.WriteOfficial(beta, link70);
            var exchangedLines = File.ReadAllLines(beta);
            Check(exchangedLines.Contains("Volume=1500") && exchangedLines.Contains("LaneNoI=6") &&
                exchangedLines.Any(line => line.StartsWith("SEG=")), "무신호 70km/h 베타 대표값과 유형 II 소구간 동시 보존");
            var exchanged70 = MultilaneFiles.Read(beta);
            Check(exchanged70.Segments.Single() == section && MultilaneAnalysis.Classify(exchanged70) == MultilaneType.TypeII,
                "70km/h 교환 파일 재열기에 편람 표 6-1 적용");
            File.WriteAllLines(beta, exchangedLines.Where(line => !line.StartsWith("SEG=")));
            Check(MultilaneFiles.Read(beta).Segments.Single() is { Lanes: 3, Volume: 1500 }, "베타 대표값만 있는 70km/h 파일 가져오기");
            Rejected(() => MultilaneFiles.WriteOfficial(beta, link70 with { Segments = [section, section] }),
                "70km/h 복수 소구간의 대표값을 임의로 선택하지 않음");

            var second = new MultilaneSegment("구간 2", 2, 2, 2500, Accesses: 1, Bendiness: 6, Hilliness: 2);
            var multi = link70 with { Segments = [section, second], KhcsRepresentative = new(2, 2500) };
            MultilaneFiles.WriteOfficial(beta, multi);
            var imported = MultilaneFiles.Read(beta);
            Check(imported.Segments.SequenceEqual(multi.Segments) && imported.KhcsRepresentative == multi.KhcsRepresentative,
                "70km/h KHCS 복수 소구간과 대표값 교환");
            MultilaneFiles.Write(native, imported);
            var reopened = MultilaneFiles.Read(native);
            Check(reopened.Segments.SequenceEqual(multi.Segments) && reopened.KhcsRepresentative == multi.KhcsRepresentative,
                "70km/h KHCS 복수 소구간과 대표값 자체 저장·재열기");
            var analysed = MultilaneAnalysis.Calculate(reopened);
            Near(analysed.Rows[0].Speed, 70, "첫 소구간의 분할 교통량 적용");
            Near(analysed.Rows[1].Speed, 64, "두 번째 소구간의 표 6-5·6-7 보정");
            Near(analysed.Speed, 6 / (4d / 70 + 2d / 64), "길이·통행시간으로 전체 평균 통행속도 산정");
            Check(analysed.Los == "C", "70km/h 복수 소구간의 편람 표 6-8 서비스수준");
            Near(MultilaneAnalysis.Calculate(reopened with { KhcsRepresentative = new(3, 1500) }).Speed,
                analysed.Speed!.Value, "베타 대표값 변경은 편람 소구간 계산에 영향 없음");
            Console.WriteLine($"제6장 무신호 70km/h 복수 소구간 · 70/64km/h · 전체 {analysed.Speed:F8}km/h · LOS {analysed.Los}");

            var withSignal = multi with { Segments = [section, second with { LengthKm = 4, Signals = 1, Cycle = 100 }] };
            MultilaneFiles.WriteOfficial(beta, withSignal);
            var importedSignal = MultilaneFiles.Read(beta);
            Check(importedSignal.SignalDensity == .25m && importedSignal.Segments.SequenceEqual(withSignal.Segments) &&
                importedSignal.KhcsRepresentative == withSignal.KhcsRepresentative, "70km/h 신호 소구간의 베타 적용 조건과 대표값 보존");
            var signalResult = MultilaneAnalysis.Calculate(importedSignal);
            Near(signalResult.Rows[1].Speed, 56, "신호 밀도 0.25에서 표 6-6·6-7 보정");
            Near(signalResult.Speed, 8 / (4d / 70 + 4d / 56), "신호가 있는 전체 구간의 편람 식 6-12");
            foreach (var greenRatio in new[] { .60m, .65m, .70m, .75m, .80m })
            {
                var mixed = importedSignal with { Segments = [section with { GreenRatio = greenRatio }, importedSignal.Segments[1]] };
                var result = MultilaneAnalysis.Calculate(mixed);
                Near(result.Rows[0].CarSignalLoss, 0, "신호가 없는 소구간의 녹색시간비 비적용");
                Near(result.Speed, signalResult.Speed!.Value, "신호가 없는 소구간의 녹색시간비와 무관한 전체 속도");
            }
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제6장 3.3.3절 터널·공사 길이와 차로폐쇄 경계, 자체 프로젝트 저장");
    }

    private static void VerifyGeometryTables()
    {
        var baseline = new MultilaneInput { DesignSpeed = 70, LimitSpeed = 70, Phf = 1, Heavy = 50 };
        var section = new MultilaneSegment("구간", 100, 2, 1000);
        MultilaneRow Row(MultilaneSegment segment) =>
            MultilaneAnalysis.Calculate(baseline with { Segments = [segment] }).Rows.Single();
        foreach (var (shoulder, values) in new (decimal, int[])[]
        {
            (1.5m, [0, 1, 3]), (1m, [1, 2, 4]), (.5m, [2, 3, 5]), (0, [3, 4, 6]),
        })
            foreach (var (width, index) in new[] { 3.5m, 3.25m, 3m }.Select((value, index) => (value, index)))
            {
                var row = MultilaneAnalysis.Calculate(baseline with { Shoulder = shoulder, LaneWidth = width, Segments = [section] }).Rows.Single();
                Near(row.Car, 70 - values[index], "표 6-2 승용차");
                Near(row.Truck, 80 - values[index], "표 6-2 중차량");
            }

        foreach (var (value, at, above) in new[] { (10, 0, 1), (40, 1, 2), (60, 2, 3) })
        {
            Near(Row(section with { Bendiness = value }).Car, 70 - at, "표 6-3 경계");
            Near(Row(section with { Bendiness = value + .01m }).Car, 70 - above, "표 6-3 경계 초과");
        }
        (int Value, int Car, int Truck)[] slopes =
            [(2, 0, 0), (5, 1, 3), (10, 2, 5), (20, 4, 10), (30, 6, 15), (40, 8, 19),
             (50, 10, 22), (60, 12, 25), (70, 14, 27), (80, 16, 28), (90, 18, 30)];
        for (var i = 0; i < slopes.Length; i++)
        {
            var (value, car, truck) = slopes[i];
            var at = Row(section with { Hilliness = value });
            Near(at.Car, 70 - car, "표 6-4 승용차 경계");
            Near(at.Truck, 80 - truck, "표 6-4 중차량 경계");
            if (i == slopes.Length - 1) continue;
            var above = Row(section with { Hilliness = value + .01m });
            Near(above.Car, 70 - slopes[i + 1].Car, "표 6-4 승용차 경계 초과");
            Near(above.Truck, 80 - slopes[i + 1].Truck, "표 6-4 중차량 경계 초과");
        }
        foreach (var (value, at, above) in new[] { (0, 0, 1), (4, 1, 2), (8, 2, 3), (12, 3, 4), (16, 4, 6), (20, 6, 8) })
        {
            Near(Row(section with { Accesses = value * 100 }).Car, 70 - at, "표 6-5 경계");
            Near(Row(section with { Accesses = value * 100 + 1 }).Car, 70 - above, "표 6-5 경계 초과");
        }
    }

    private static void Rejected(Action action, string label)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("제6장 " + label);
    }

    private static void Near(double? value, double expected, string label) =>
        Check(value.HasValue && Math.Abs(value.Value - expected) <= 1e-8, $"{label}: {value} / {expected}");

    private static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException("제6장 " + label);
    }
}
