using System.Globalization;
using Khcm.Edition2026;

internal static class ArterialChecks
{
    public static void Run(string folder)
    {
        VerifyManual();
        var boundary = Rows(folder, "beta-boundaries.csv");
        var exchanges = Rows(folder, "beta-exchanges.csv");
        Check(boundary.Length == 90 && exchanges.Length == 10, "베타 사례 수");
        var geometries = Enumerable.Range(0, 3)
            .Select(index => ArterialFiles.Read(Path.Combine(folder, $"geometry-{index}.khcs"))).ToArray();
        var work = Directory.CreateTempSubdirectory("khcm26-arterial-beta-");
        try
        {
            var exchange = Path.Combine(work.FullName, "arterial.khcs");
            var project = Path.Combine(work.FullName, "arterial.khcm26");
            void RoundTrip(ArterialInput input, string[] metrics)
            {
                ArterialFiles.WriteOfficial(exchange, input);
                var imported = ArterialFiles.Read(exchange);
                ArterialFiles.Write(project, imported);
                var reopened = ArterialFiles.Read(project);
                Check(reopened with { Segments = input.Segments, Samples = input.Samples, UnmatchedDelays = input.UnmatchedDelays } == input
                    && reopened.Segments.SequenceEqual(input.Segments) && reopened.Samples.SequenceEqual(input.Samples)
                    && reopened.UnmatchedDelays.SequenceEqual(input.UnmatchedDelays),
                    input.Name + " 파일 교환·자체 프로젝트 저장");
                var result = ArterialAnalysis.Calculate(reopened);
                Near(result.Speed, Number(metrics[0]), input.Name + " 평균통행속도");
                Near(result.Delay, Number(metrics[1]), input.Name + " 총지체");
                Near(result.Length, Number(metrics[2]), input.Name + " 구간 길이");
                Check(result.Los == metrics[3], input.Name + " 서비스수준");
            }

            foreach (var row in boundary)
            {
                var geometry = geometries[(int)Number(row[1])];
                var travel = row[2] == "travel";
                var input = geometry with
                {
                    Name = row[0], Method = travel ? ArterialMethod.TravelTimeSurvey : ArterialMethod.SignalDelay,
                    Samples = travel ? row[3..6].Select((value, index) => new ArterialSample($"차량 {index + 1}", Number(value))).ToArray() : [],
                    Segments = geometry.Segments.Select((segment, index) => segment with
                    {
                        Delay = travel || !segment.IsSignal ? null : index == 0 ? Number(row[6]) : 0,
                    }).ToArray(),
                };
                RoundTrip(input, row[7..]);
            }
            foreach (var row in exchanges)
            {
                var name = row[0];
                var file = Path.Combine(folder, name + ".khcs");
                var input = ArterialFiles.Read(file);
                if (name == "orphan-delay")
                {
                    Check(input.UnmatchedDelays.SequenceEqual(new[] { new ArterialDelayEntry("임의 이름", "신호교차로", 11) { BetaDelayRow = 0 } }) &&
                        input.Segments[0].Delay is null, "연결되지 않은 지체행과 소구간 지체의 구분");
                    Rejected(() => ArterialAnalysis.Calculate(input with { Method = ArterialMethod.SignalDelay }), "미연결 지체행 분석 보류");
                }
                if (name is "sample-blank" or "sample-zero")
                    Check(input.Samples.Count == 3 && input.Samples[2] == new ArterialSample("차량 보류", name == "sample-blank" ? null : 0),
                        name + " 차량 ID와 미측정 통행시간");
                if (name == "delays-reordered")
                    Check(input.Segments.Select(segment => segment.Delay).SequenceEqual(new double?[] { 11, null, 12, 13 }),
                        "접근지체를 올바른 종점으로 배정");
                RoundTrip(input, row[1..]);
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine("제12장 베타 파일 왕복 100건 · 두 방법의 LOS 경계 90건 · 미측정 통행시간·지체행 순서");
        VerifySurveyMatrix(Path.Combine(folder, "SurveyMatrix"));
        VerifyDelayMatrix(Path.Combine(folder, "DelayMatrix"));
        VerifyCloseLosBoundaries(folder);
        VerifyAggregateLosBoundaries(folder);
        VerifyGeometryBounds(folder);
        VerifyGroupedNumbers(Path.Combine(folder, "GroupedNumbers"));
        VerifyMetadata();
        VerifyUnmatchedDelays(Path.Combine(folder, "Unmatched"));
        VerifySignalCountBounds(folder);
        VerifyRowOrder(Path.Combine(folder, "RowOrder"));
    }

    private static void VerifyGroupedNumbers(string folder)
    {
        var samples = Rows(folder, "beta-results.csv").ToLookup(row => row[0]);
        Check(samples.Count == 24, "천 단위 구분 표기 사례 수");
        var scratch = Directory.CreateTempSubdirectory("khcm-arterial-grouped-numbers-");
        try
        {
            var project = Path.Combine(scratch.FullName, "arterial.khcm26");
            var exchange = Path.Combine(scratch.FullName, "arterial.khcs");
            foreach (var mode in new[] { "survey", "delay" })
                for (var i = 0; i < 6; i++)
                {
                    var key = $"{mode}-{i}";
                    var plainName = key + "-plain";
                    var groupedName = key + "-grouped";
                    var plain = ArterialFiles.Read(Path.Combine(folder, "input", plainName + ".khcs"));
                    var grouped = ArterialFiles.Read(Path.Combine(folder, "input", groupedName + ".khcs"));
                    VerifyFields(grouped, plain, key);
                    ArterialFiles.Write(project, grouped);
                    var reopened = ArterialFiles.Read(project);
                    VerifyFields(reopened, grouped, key + " 자체 저장·재열기");
                    ArterialFiles.WriteOfficial(exchange, reopened);
                    var exported = ArterialFiles.Read(exchange);
                    VerifyFields(exported, grouped, key + " KHCS 내보내기");
                    foreach (var name in new[] { plainName, groupedName })
                    {
                        var betaSaved = ArterialFiles.Read(Path.Combine(folder, "beta", name + ".khcs"));
                        VerifyFields(betaSaved, plain, key + " 베타 재저장");
                        foreach (var (stage, input) in new[] { ("open", exported), ("reopen", betaSaved) })
                        {
                            var raw = samples[name].Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                            var beta = ArterialAnalysis.CalculateBetaComparison(input);
                            Near(beta.Length, Number(raw["TotalLengthM"]), key + " 총 길이");
                            Near(beta.RunningTime, Number(raw["RunningTimeSumSec"]), key + " 순행시간");
                            Near(beta.Delay, Number(raw["TotalDelaySec"]), key + " 지체");
                            Near(beta.TravelTime, Number(raw["AverageTravelTimeSec"]), key + " 평균통행시간");
                            Near(beta.Speed, Number(raw["AverageSpeedKmh"]), key + " 평균통행속도");
                            Check(beta.Los == raw["LOS"], key + " 베타 서비스수준");
                        }
                    }
                    var manual = ArterialAnalysis.Calculate(exported);
                    Check(manual.Notices.Any(notice => notice.Contains("1.5km 미만")) == (i == 1) &&
                        manual.Notices.Any(notice => notice.Contains("3km를 초과")) == (i == 3), key + " 편람 적용 범위");
                }
        }
        finally { scratch.Delete(true); }
        Console.WriteLine("제12장 천 단위 구분 표기와 입력 범위 24건 · 조사자료법·신호 접근지체법 교환 및 베타 결과");

        static void VerifyFields(ArterialInput actual, ArterialInput expected, string label)
        {
            Check(actual.Method == expected.Method && actual.Segments.SequenceEqual(expected.Segments) &&
                actual.Samples.SequenceEqual(expected.Samples), label + " 길이·제한속도·통행시간·접근지체 보존");
        }
    }

    private static void VerifyRowOrder(string folder)
    {
        var rows = Rows(folder, "beta-results.csv");
        var work = Directory.CreateTempSubdirectory("khcm-arterial-row-order-");
        try
        {
            foreach (var row in rows)
            {
                var name = row[0];
                var input = ArterialFiles.Read(Path.Combine(folder, name + ".khcs"));
                var project = Path.Combine(work.FullName, "arterial.khcm26");
                var exchange = Path.Combine(work.FullName, "arterial.khcs");
                ArterialFiles.Write(project, input);
                ArterialFiles.WriteOfficial(exchange, ArterialFiles.Read(project));
                var reopened = ArterialFiles.Read(exchange);
                Check(reopened.Segments.SequenceEqual(input.Segments) && reopened.Samples.SequenceEqual(input.Samples), name + " 행 순서 왕복");
                Check(reopened.Segments.Select(segment => segment.End).SequenceEqual(row[1].Split('|')), name + " 베타 소구간 순서");
                var samples = row[2].Split(';').Select(sample => sample.Split('|'));
                Check(reopened.Samples.SequenceEqual(samples.Select(sample => new ArterialSample(sample[0], Number(sample[1])))),
                    name + " 베타 통행시간 표본 순서");
                var result = ArterialAnalysis.CalculateBetaComparison(reopened);
                double[] values = [result.Length, result.RunningTime, result.Delay, result.TravelTime, result.Speed];
                for (var i = 0; i < values.Length; i++) Near(values[i], Number(row[3 + i]), name + " 베타 계산");
                Check(result.Los == row[8], name + " 베타 서비스수준");
                if (result.AppliedSegmentDelays is { } delays)
                {
                    var segments = row[9].Split(';').Select(segment => segment.Split('|'));
                    foreach (var (delay, segment) in delays.Zip(segments))
                        Check(delay == (bool.Parse(segment[5]) ? Number(segment[4]) : (double?)null), name + " 베타 소구간별 지체");
                }
            }
        }
        finally { work.Delete(true); }
        Check(rows.Length == 6, "간선도로 행 순서 사례 수");
        Console.WriteLine("제12장 소구간·차량 표본 행 순서 6건 · 베타 원시 결과와 파일 왕복 일치");
    }

    private static void VerifySignalCountBounds(string folder)
    {
        var rows = Rows(folder, "beta-signal-count-bounds.csv");
        var work = Directory.CreateTempSubdirectory("khcm-arterial-signal-count-");
        try
        {
            foreach (var row in rows)
            {
                var survey = row[0] == "TravelTime";
                var count = int.Parse(row[1], CultureInfo.InvariantCulture);
                var length = Number(row[2]);
                var name = string.Join("-", row[..3]);
                var input = new ArterialInput
                {
                    Name = name, Method = survey ? ArterialMethod.TravelTimeSurvey : ArterialMethod.SignalDelay,
                    Samples = [new("T1", 150)],
                    Segments = Enumerable.Range(0, 3).Select(i =>
                    {
                        var end = i >= count ? ArterialEnd.SpeedChange : i == 1 ? ArterialEnd.Crosswalk : ArterialEnd.Intersection;
                        return new ArterialSegment(((char)('A' + i)).ToString(), ((char)('B' + i)).ToString(),
                            i == 0 ? length - 1000 : 500, 50, end, i >= count ? null : i == 1 ? 5 : 15);
                    }).ToArray(),
                };
                var exchange = Path.Combine(work.FullName, name + ".khcs");
                ArterialFiles.WriteOfficial(exchange, input);
                var reopened = ArterialFiles.Read(exchange);
                Check(reopened.Segments.SequenceEqual(input.Segments), name + " 기본 구간과 신호 저장");
                if (!bool.Parse(row[3]))
                {
                    Rejected(() => ArterialAnalysis.Calculate(reopened), name + " 기본 분석의 신호 수");
                    Rejected(() => ArterialAnalysis.CalculateBetaComparison(reopened), name + " 베타 비교의 신호 수");
                    continue;
                }
                var result = ArterialAnalysis.CalculateBetaComparison(reopened);
                double[] values = [result.RunningTime, result.Delay, result.TravelTime, result.Speed];
                for (var i = 0; i < values.Length; i++) Near(values[i], Number(row[4 + i]), name + " 베타 계산");
                Check(result.Los == row[8], name + " 베타 서비스수준");
                foreach (var (criterion, beta) in result.Thresholds.Zip(row[9].Split(';')))
                {
                    var reference = beta.Split('|');
                    Check(criterion.Los == reference[0], name + " 베타 기준 등급");
                    Near(criterion.MinimumSpeed, Number(reference[1]), name + " 베타 기준 속도");
                }
                var notices = ArterialAnalysis.Calculate(reopened).Notices;
                Check(notices.Any(note => note.Contains("1.5km 미만")) == (length < 1500) &&
                    notices.Any(note => note.Contains("3개 미만")) == (count < 3) &&
                    notices.Any(note => note.Contains("3km를 초과")) == (count > 0 && length > count * 3000),
                    name + " 편람 3.1절 적용 조건");
            }
        }
        finally { work.Delete(true); }
        Check(rows.Length == 20 && rows.Count(row => bool.Parse(row[3])) == 19, "간선도로 신호 수 경계 사례 수");
        Console.WriteLine("제12장 신호 수·평균 간격·분석 길이 경계 · 베타 계산 19건 및 보류 1건 대조");
    }

    private static void VerifyUnmatchedDelays(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-arterial-unmatched-");
        try
        {
            foreach (var sample in cases)
            {
                var file = Path.Combine(folder, sample.Key + ".khcs");
                var input = ArterialFiles.Read(file);
                var project = Path.Combine(work.FullName, "arterial.khcm26");
                var exchange = Path.Combine(work.FullName, "arterial.khcs");
                ArterialFiles.Write(project, input);
                ArterialFiles.WriteOfficial(exchange, ArterialFiles.Read(project));
                var reopened = ArterialFiles.Read(exchange);
                Check(reopened.Segments.SequenceEqual(input.Segments) && reopened.UnmatchedDelays.SequenceEqual(input.UnmatchedDelays),
                    sample.Key + " 지체행 순서·값 교환");
                Rejected(() => ArterialAnalysis.Calculate(reopened), sample.Key + " 기본 분석의 연결·누락 검증");
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                if (open.ContainsKey("Rejected"))
                {
                    Rejected(() => ArterialAnalysis.CalculateBetaComparison(reopened), sample.Key + " 베타의 빈 지체행 검증");
                    continue;
                }
                var result = ArterialAnalysis.CalculateBetaComparison(reopened);
                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    Near(result.Delay, Number(expected["TotalDelaySec"]), sample.Key + " 베타 총지체");
                    Near(result.Speed, Number(expected["AverageSpeedKmh"]), sample.Key + " 베타 평균통행속도");
                    Check(result.Los == expected["LOS"], sample.Key + " 베타 서비스수준");
                    var segments = expected["Segments"].Split(';').Select(row => row.Split('|'));
                    foreach (var (actual, row) in result.AppliedSegmentDelays!.Zip(segments))
                        Check(actual == (bool.Parse(row[5]) ? Number(row[4]) : (double?)null), sample.Key + " 베타 적용 지체");
                }
            }
        }
        finally { work.Delete(true); }
        Check(cases.Count == 7, "미연결·빈 지체행 사례 수");
        Console.WriteLine("제12장 미연결·빈 접근지체행 · 베타 계산 5건 및 보류 2건 대조");
    }

    private static void VerifyMetadata()
    {
        var baseline = ArterialExamples.Load(2) with
        {
            Name = "  시청대로 (동측) 🚍  ", StartPoint = "\t상류 교차로 ② ", EndPoint = " 종점·역 앞\t",
        };
        var work = Directory.CreateTempSubdirectory("khcm-arterial-metadata-");
        try
        {
            var project = Path.Combine(work.FullName, "metadata.khcm26");
            var exchange = Path.Combine(work.FullName, "metadata.khcs");
            foreach (var (direction, expected) in new[]
            {
                (ArterialFiles.ForwardDirection, ArterialFiles.ForwardDirection),
                (ArterialFiles.ReverseDirection, ArterialFiles.ReverseDirection),
                ("", ""),
                ("동행 → 서행", ArterialFiles.ForwardDirection),
                (" 종점 → 시점 ", ArterialFiles.ForwardDirection),
                ("종점→시점", ArterialFiles.ForwardDirection),
            })
            {
                ArterialFiles.Write(project, baseline with { Direction = direction });
                var saved = ArterialFiles.Read(project);
                Check(saved.Direction == direction, "자체 프로젝트의 원래 진행방향");
                ArterialFiles.WriteOfficial(exchange, saved);
                var reopened = ArterialFiles.Read(exchange);
                Check(reopened.Name == baseline.Name && reopened.StartPoint == baseline.StartPoint &&
                    reopened.EndPoint == baseline.EndPoint && reopened.Direction == expected,
                    "KHCS 도로명·시점·종점·진행방향 왕복");
                Check(ArterialAnalysis.CalculateBetaComparison(reopened).Speed ==
                    ArterialAnalysis.CalculateBetaComparison(baseline).Speed, "기본정보 편집 후 베타 속도 유지");
            }
            ArterialFiles.Write(project, baseline with { Lanes = 4 });
            Check(ArterialFiles.Read(project).Lanes == 4, "자체 프로젝트의 기본차로수 보존");
            Rejected(() => ArterialFiles.WriteOfficial(exchange, baseline with { Lanes = 4 }), "KHCS 기본차로수 교환 제약");
            var labels = baseline with
            {
                Segments = baseline.Segments.Select((segment, index) => segment with
                {
                    Start = " " + segment.Start,
                    End = index == 1 ? "  " : segment.End + "\t",
                }).ToArray(),
                Samples = [new(" 차량 ①", 175), new("차량 ① ", 195)],
            };
            ArterialFiles.Write(project, labels);
            ArterialFiles.WriteOfficial(exchange, ArterialFiles.Read(project));
            var reopenedLabels = ArterialFiles.Read(exchange);
            Check(reopenedLabels.Segments.SequenceEqual(labels.Segments) && reopenedLabels.Samples.SequenceEqual(labels.Samples),
                "소구간 및 차량 표본의 공백·유니코드 보존");
            foreach (var separator in new[] { "|", "\r", "\n" })
                Rejected(() => ArterialFiles.WriteOfficial(exchange, baseline with { Name = "도로" + separator + "이름" }),
                    "KHCS 기본정보의 구분 문자 검증");
        }
        finally { work.Delete(true); }
        Console.WriteLine("제12장 기본정보 · 진행 방향 6건 · 한글·유니코드·공백·기본차로수 보존");
    }

    private static void VerifyGeometryBounds(string folder)
    {
        var rows = Rows(folder, "beta-geometry-bounds.csv");
        var work = Directory.CreateTempSubdirectory("khcm-arterial-geometry-bounds-");
        var accepted = 0;
        try
        {
            foreach (var row in rows)
            {
                var survey = row[0] == "traveltime";
                var name = string.Join("-", row[..3]);
                var value = Number(row[2]);
                var input = new ArterialInput
                {
                    Name = name, Method = survey ? ArterialMethod.TravelTimeSurvey : ArterialMethod.SignalDelay,
                    Samples = survey ? [new("T1", 143)] : [],
                    Segments =
                    [
                        new("A", "B", row[1] == "length" ? value : 500, row[1] == "speed" ? value : 50,
                            ArterialEnd.Intersection, survey ? null : 15),
                        new("B", "C", 600, 60, ArterialEnd.Crosswalk, survey ? null : 5),
                        new("C", "D", 700, 70, ArterialEnd.Intersection, survey ? null : 15),
                    ],
                };
                if (!bool.Parse(row[3]))
                {
                    Rejected(() => ArterialAnalysis.Calculate(input), name + " 기본 분석의 길이·속도 검증");
                    Rejected(() => ArterialAnalysis.CalculateBetaComparison(input), name + " 베타 비교의 길이·속도 검증");
                    continue;
                }
                accepted++;
                var project = Path.Combine(work.FullName, "geometry.khcm26");
                var exchange = Path.Combine(work.FullName, "geometry.khcs");
                ArterialFiles.Write(project, input);
                ArterialFiles.WriteOfficial(exchange, ArterialFiles.Read(project));
                var reopened = ArterialFiles.Read(exchange);
                Check(reopened.Segments.SequenceEqual(input.Segments), name + " 소구간 길이와 제한속도 보존");
                var result = ArterialAnalysis.CalculateBetaComparison(reopened);
                double[] metrics = [result.Length, result.RunningTime, result.Delay, result.TravelTime, result.Speed];
                for (var i = 0; i < metrics.Length; i++) Near(metrics[i], Number(row[4 + i]), name + " 베타 원시 수치");
                Check(result.Los == row[9], name + " 베타 서비스수준");
                foreach (var (threshold, beta) in result.Thresholds.Zip(row[10].Split(';')))
                {
                    var reference = beta.Split('|');
                    Check(threshold.Los == reference[0], name + " 베타 등급 기준");
                    Near(threshold.MinimumSpeed, Number(reference[1]), name + " 베타 기준 속도");
                }
                Near(ArterialAnalysis.Calculate(reopened).RunningTime, result.RunningTime, name + " 편람 순행시간");
            }
        }
        finally { work.Delete(true); }
        Check(rows.Length == 28 && accepted == 20, "간선도로 소구간 입력 경계 사례 수");
        Console.WriteLine("제12장 소구간 길이·제한속도 경계 · 베타 허용 20건 원시 결과 일치 · 거부 8건 일치");
    }

    private static void VerifyCloseLosBoundaries(string folder)
    {
        var rows = Rows(folder, "beta-close-los.csv");
        var geometries = new (double Length, double Speed)[][]
        {
            [(500, 50), (600, 60), (700, 70)],
            [(999, 50), (707, 60), (707, 70)],
        };
        var differences = new List<string>();
        var work = Directory.CreateTempSubdirectory("khcm-arterial-close-los-");
        try
        {
            foreach (var row in rows)
            {
                var name = row[0];
                var survey = row[2] == "traveltime";
                var input = new ArterialInput
                {
                    Name = name, StartPoint = "A", EndPoint = "D", Direction = "시점 → 종점",
                    Method = survey ? ArterialMethod.TravelTimeSurvey : ArterialMethod.SignalDelay,
                    Samples = survey ? [new("T1", Number(row[3]))] : [],
                    Segments = geometries[int.Parse(row[1], CultureInfo.InvariantCulture)]
                        .Select((segment, index) => new ArterialSegment(((char)('A' + index)).ToString(),
                            ((char)('B' + index)).ToString(), segment.Length, segment.Speed,
                            index == 1 ? ArterialEnd.Crosswalk : ArterialEnd.Intersection,
                            survey ? null : Number(row[4 + index]))).ToArray(),
                };
                var project = Path.Combine(work.FullName, "arterial.khcm26");
                var exchange = Path.Combine(work.FullName, "arterial.khcs");
                ArterialFiles.Write(project, input);
                ArterialFiles.WriteOfficial(exchange, ArterialFiles.Read(project));
                var reopened = ArterialFiles.Read(exchange);
                var result = ArterialAnalysis.Calculate(reopened);
                var comparison = ArterialAnalysis.CalculateBetaComparison(reopened);
                Check(comparison.Los == row[12], name + " KHCS 베타 속도 경계 판정");
                double[] values = [result.Length, result.RunningTime, result.Delay, result.TravelTime, result.Speed];
                for (var i = 0; i < values.Length; i++)
                {
                    var expected = Number(row[7 + i]);
                    var ulp = Math.BitIncrement(expected) - expected;
                    Check(Math.Abs(values[i] - expected) <= 4 * ulp, name + " 베타 원시 수치");
                }
                foreach (var (threshold, beta) in result.Thresholds.Zip(row[13].Split(';')))
                {
                    var reference = beta.Split('|');
                    var expected = Number(reference[1]);
                    Check(threshold.Los == reference[0] &&
                        Math.Abs(threshold.MinimumSpeed - expected) <= 4 * (Math.BitIncrement(expected) - expected),
                        name + " 베타 원시 기준 속도");
                }

                var parts = name.Split('-');
                var grade = parts[2][0];
                var expectedLos = (parts[3] == "over" ? (char)(grade + 1) : grade).ToString();
                var normalizedLos = NormalizedBoundaryGrade(result, grade);
                Check(result.Los == normalizedLos, name + " 식 12-1 정리된 경계 판정");
                if (result.Los != expectedLos)
                    Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 간선도로 {name} · {result.Speed:R} · {expectedLos} → {result.Los}"));
                if (result.Los != row[12]) differences.Add(name);
            }
        }
        finally { work.Delete(true); }
        Check(rows.Length == 60, "식 12-1 경계 대조 건수");
        Console.WriteLine("제12장 초근접 LOS 경계 원시 수치 60건 · 베타 비교 60건 일치 · 기본 분석과 베타의 판정 차이 " + differences.Count + "건");
    }

    private static string NormalizedBoundaryGrade(ArterialResult result, char boundaryGrade)
    {
        var cutoff = result.Thresholds[boundaryGrade - 'A'].MinimumSpeed;
        return (decimal.Round((decimal)result.Speed, 9) >= decimal.Round((decimal)cutoff, 9)
            ? boundaryGrade : (char)(boundaryGrade + 1)).ToString();
    }

    private static void VerifyAggregateLosBoundaries(string folder)
    {
        var capture = Rows(folder, "beta-aggregate-los.csv").GroupBy(row => row[0]).ToDictionary(group => group.Key);
        var work = Directory.CreateTempSubdirectory("khcm-arterial-aggregate-los-");
        var cases = 0;
        var segmentCount = 0;
        var betaDifferences = 0;
        try
        {
            int[] intersectionLimits = [15, 30, 50, 70, 100];
            int[] crosswalkLimits = [5, 10, 17, 23, 33];
            for (var grade = 0; grade < intersectionLimits.Length; grade++)
            {
                var intersection = intersectionLimits[grade];
                var crosswalk = crosswalkLimits[grade];
                foreach (var (variant, offset) in new[] { ("under", -.0000000005m), ("equal", 0m), ("over", .0000000005m) })
                {
                    var surveyTime = 150.708m + 2 * intersection + crosswalk;
                    var samples = Enumerable.Range(0, 120).Select(i =>
                        new ArterialSample($"T{i + 1}", (double)(surveyTime + offset + (i < 60 ? -.37m : .37m)))).ToArray();
                    ArterialSegment Section(int i, double length, double speed, ArterialEnd type, double? delay = null) =>
                        new($"P{i}", $"P{i + 1}", length, speed, type, delay);
                    ArterialSegment[] surveySections =
                    [
                        Section(0, 999, 50, ArterialEnd.Intersection),
                        Section(1, 707, 60, ArterialEnd.Crosswalk),
                        Section(2, 707, 70, ArterialEnd.Intersection),
                    ];
                    var delaySections = Enumerable.Range(0, 24)
                        .Select(i => Section(i, 450, 50, ArterialEnd.Intersection, i < 12 ? .11 : (double)(2 * intersection - .11m)))
                        .Append(Section(24, 500, 50, ArterialEnd.Crosswalk, crosswalk))
                        .Append(Section(25, 500, 40, ArterialEnd.Crosswalk, (double)(crosswalk + offset))).ToArray();
                    var delayTime = 24 * 32.4m + 36m + 45m + 24 * intersection + 2 * crosswalk;
                    var expected = ((char)('A' + grade + (offset > 0 ? 1 : 0))).ToString();
                    foreach (var (prefix, method, sections, observations, travelTime) in new[]
                    {
                        ("survey", ArterialMethod.TravelTimeSurvey, surveySections, samples, surveyTime + offset),
                        ("delay", ArterialMethod.SignalDelay, delaySections, Array.Empty<ArterialSample>(), delayTime + offset),
                    })
                    {
                        var name = $"{prefix}-{(char)('A' + grade)}-{variant}";
                        var input = new ArterialInput
                        {
                            Name = name, StartPoint = "P0", EndPoint = $"P{sections.Length}",
                            Method = method, Segments = sections, Samples = observations,
                        };
                        var project = Path.Combine(work.FullName, name + ".khcm26");
                        var exchange = Path.Combine(work.FullName, name + ".khcs");
                        ArterialFiles.Write(project, input);
                        ArterialFiles.WriteOfficial(exchange, ArterialFiles.Read(project));
                        var reopened = ArterialFiles.Read(exchange);
                        var result = ArterialAnalysis.Calculate(reopened);
                        var normalizedExpected = NormalizedBoundaryGrade(result, (char)('A' + grade));
                        Check(result.Los == normalizedExpected, name + " 편람 정리된 합산 LOS");
                        if (result.Los != expected)
                            Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 간선도로 {name} · {result.Speed:R} · {expected} → {result.Los}"));
                        Near(result.TravelTime, (double)travelTime, name + " 편람 평균통행시간");
                        var reordered = ArterialAnalysis.Calculate(reopened with
                        {
                            Segments = reopened.Segments.Reverse().Select((segment, i) => segment with
                            {
                                Start = $"P{i}", End = $"P{i + 1}",
                            }).ToArray(),
                            Samples = reopened.Samples.Reverse().ToArray(),
                        });
                        Check(reordered.Los == normalizedExpected, name + " 입력 순서와 무관한 편람 LOS");

                        var open = capture[name].Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                        var nativeReopen = capture[name].Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                        Check(open.OrderBy(pair => pair.Key).SequenceEqual(nativeReopen.OrderBy(pair => pair.Key)), name + " KHCS 베타 재열기");
                        var comparison = ArterialAnalysis.CalculateBetaComparison(reopened);
                        Check(comparison.Los == open["LOS"], name + " KHCS 베타 합산 LOS");
                        Near(comparison.Length, Number(open["TotalLengthM"]), name + " KHCS 구간 길이");
                        Near(comparison.RunningTime, Number(open["RunningTimeSumSec"]), name + " KHCS 순행시간");
                        Near(comparison.Delay, Number(open["TotalDelaySec"]), name + " KHCS 총지체");
                        Near(comparison.TravelTime, Number(open["AverageTravelTimeSec"]), name + " KHCS 평균통행시간");
                        Near(comparison.Speed, Number(open["AverageSpeedKmh"]), name + " KHCS 평균통행속도");
                        Near(comparison.SurveySampleCount ?? 0, Number(open["TravelTimeSampleCount"]), name + " KHCS 차량 표본 수");
                        var betaThresholds = open["Criteria"].Split(';');
                        Check(comparison.Thresholds.Count == betaThresholds.Length, name + " KHCS 등급 경계 수");
                        foreach (var (threshold, reference) in comparison.Thresholds.Zip(betaThresholds))
                        {
                            var fields = reference.Split('|');
                            Check(threshold.Los == fields[0], name + " KHCS 등급 경계");
                            Near(threshold.MinimumSpeed, Number(fields[1]), name + " KHCS 등급 기준속도");
                        }
                        var betaSections = open["Segments"].Split(';');
                        Check(betaSections.Length == reopened.Segments.Count, name + " KHCS 소구간 수");
                        for (var i = 0; i < betaSections.Length; i++)
                        {
                            var segment = reopened.Segments[i];
                            var fields = betaSections[i].Split('|');
                            Near(segment.Length, Number(fields[1]), name + " KHCS 소구간 길이");
                            Near(segment.SpeedLimit, Number(fields[2]), name + " KHCS 소구간 제한속도");
                            Near(segment.RunningTime, Number(fields[3]), name + " KHCS 소구간 순행시간");
                            Near(comparison.AppliedSegmentDelays?[i] ?? 0, Number(fields[4]), name + " KHCS 적용 접근지체");
                            Check(segment.IsSignal == bool.Parse(fields[5]), name + " KHCS 소구간 종점");
                        }
                        segmentCount += betaSections.Length;
                        cases++;
                        if (comparison.Los != result.Los) betaDifferences++;
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Check(cases == 30 && capture.Count == cases && segmentCount == 435, "제12장 합산 경계 검증 사례 수와 판정 차이");
        Console.WriteLine($"제12장 120개 차량 표본·26개 신호 합산 경계 {cases}건 · 베타 원시 결과와 소구간 {segmentCount}행 일치 · 편람과 베타 LOS 차이 {betaDifferences}건");
    }

    private static void VerifyDelayMatrix(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-arterial-delay-");
        var segmentCount = 0;
        var maximumSpeedError = 0d;
        try
        {
            foreach (var sample in cases)
            {
                var input = ArterialFiles.Read(Path.Combine(folder, sample.Key + ".khcs"));
                var project = Path.Combine(work.FullName, "signal.khcm26");
                var export = Path.Combine(work.FullName, "signal.khcs");
                ArterialFiles.Write(project, input);
                var restored = ArterialFiles.Read(project);
                ArterialFiles.WriteOfficial(export, restored);
                Check(restored.Segments.SequenceEqual(input.Segments) &&
                    ArterialFiles.Read(export).Segments.SequenceEqual(input.Segments), sample.Key + " 소구간과 지체 입력 왕복");
                var result = ArterialAnalysis.Calculate(restored);
                var beta = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopened = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(beta.OrderBy(row => row.Key).SequenceEqual(reopened.OrderBy(row => row.Key)), sample.Key + " 베타 재열기 원시 결과");
                Check(result.Los == beta["LOS"] && result.SurveySampleCount is null, sample.Key + " LOS와 분석 유형");
                Check(ArterialAnalysis.CalculateBetaComparison(restored).Los == beta["LOS"], sample.Key + " 베타 비교 LOS");
                foreach (var (metric, value) in new (string, double)[]
                {
                    ("TotalLengthM", result.Length), ("RunningTimeSumSec", result.RunningTime), ("TotalDelaySec", result.Delay),
                    ("AverageTravelTimeSec", result.TravelTime), ("AverageSpeedKmh", result.Speed),
                    ("SignalIntersectionCount", input.Segments.Count(segment => segment.EndType == ArterialEnd.Intersection)),
                    ("SignalCrosswalkCount", input.Segments.Count(segment => segment.EndType == ArterialEnd.Crosswalk)),
                })
                    Near(value, Number(beta[metric]), sample.Key + " " + metric);
                var segments = beta["Segments"].Split(';').Select(row => row.Split('|')).ToArray();
                Check(segments.Length == restored.Segments.Count, sample.Key + " 소구간 수");
                foreach (var (segment, row) in restored.Segments.Zip(segments))
                {
                    Near(segment.Length, Number(row[1]), sample.Key + " 소구간 길이");
                    Near(segment.SpeedLimit, Number(row[2]), sample.Key + " 소구간 제한속도");
                    Near(segment.RunningTime, Number(row[3]), sample.Key + " 소구간 순행시간");
                    Near(segment.Delay.GetValueOrDefault(), Number(row[4]), sample.Key + " 신호 접근지체");
                    Check(segment.IsSignal == bool.Parse(row[5]), sample.Key + " 종점 유형");
                }
                var limits = beta["Criteria"].Split(';').Select(row => row.Split('|')).ToArray();
                Check(limits.Length == result.Thresholds.Count, sample.Key + " 기준 수");
                foreach (var (threshold, row) in result.Thresholds.Zip(limits))
                {
                    Check(threshold.Los == row[0], sample.Key + " 기준 LOS");
                    Near(threshold.MinimumSpeed, Number(row[1]), sample.Key + " 기준 속도");
                }
                segmentCount += segments.Length;
                maximumSpeedError = Math.Max(maximumSpeedError, Math.Abs(result.Speed - Number(beta["AverageSpeedKmh"])));
            }

            var legacy = ArterialFiles.Read(Path.Combine(folder, "unnamed-legacy.khcs"));
            var betaSaved = ArterialFiles.Read(Path.Combine(folder, "unnamed-beta-saved.khcs"));
            Check(legacy.Segments.SequenceEqual(betaSaved.Segments) && betaSaved.UnmatchedDelays.Count == 0 &&
                betaSaved.Segments[0] is { End: "", Delay: 29.7 } &&
                betaSaved.Segments[1] is { End: "신호 1", Delay: 68.6 } &&
                betaSaved.Segments[3] is { End: "", Delay: not null }, "실제 신호명과 베타 자동 신호명 구분");

            var reordered = ArterialFiles.Read(Path.Combine(folder, "named-reordered.khcs"));
            var betaReordered = File.ReadLines(Path.Combine(folder, "named-reordered-beta.csv")).Skip(1)
                .Select(line => line.Split(',', 4)).Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
            var firstSignal = reordered.Segments.First(segment => segment.IsSignal);
            var betaFirstSignal = betaReordered["Segments"].Split(';').Select(row => row.Split('|')).First(row => bool.Parse(row[5]));
            Near(firstSignal.Delay!.Value, 29.7, "이름이 있는 재정렬 지체의 자체판 소구간 배정");
            Near(Number(betaFirstSignal[4]), 137.2, "베타가 파일 순서대로 재배정한 지체");
            var reorderedProject = Path.Combine(work.FullName, "reordered.khcm26");
            ArterialFiles.Write(reorderedProject, reordered);
            var restoredReordered = ArterialFiles.Read(reorderedProject);
            Near(ArterialAnalysis.Calculate(restoredReordered).Delay, Number(betaReordered["TotalDelaySec"]), "지체 재정렬 시 합계");
            var comparison = ArterialAnalysis.CalculateBetaComparison(restoredReordered);
            var betaSegments = betaReordered["Segments"].Split(';').Select(row => row.Split('|'));
            foreach (var (actual, expected) in comparison.AppliedSegmentDelays!.Zip(betaSegments))
                if (bool.Parse(expected[5]))
                    Near(actual ?? double.NaN, Number(expected[4]), "베타의 재정렬된 소구간 지체 복원");
                else
                    Check(actual is null, "제한속도 변경 종점은 소구간 지체 없음");
            Check(comparison.Los == betaReordered["LOS"], "지체 재정렬 시 베타 LOS");
            var reorderedExchange = Path.Combine(work.FullName, "reordered.khcs");
            ArterialFiles.WriteOfficial(reorderedExchange, restoredReordered);
            var reimported = ArterialFiles.Read(reorderedExchange);
            Check(reimported.Segments.SequenceEqual(reordered.Segments) &&
                ArterialAnalysis.CalculateBetaComparison(reimported).AppliedSegmentDelays!.SequenceEqual(comparison.AppliedSegmentDelays!),
                "KHCS 내보내기와 재열기에서 지체행 순서 및 소구간 배정 보존");

            var tiny = reordered with { Segments = reordered.Segments.Select(segment => segment.IsSignal ? segment with { Delay = 1e-18 } : segment).ToArray() };
            Check(ArterialAnalysis.Calculate(tiny).Delay == 4e-18, "순행시간과의 상쇄 없이 작은 접근지체 합계 보존");
            var invalid = ArterialFiles.Read(Path.Combine(folder, "negative-delay.khcs"));
            var negativeBeta = File.ReadLines(Path.Combine(folder, "negative-delay-beta.csv")).Skip(1)
                .Select(line => line.Split(',', 4)).ToDictionary(row => (row[0], row[1], row[2]), row => row[3]);
            foreach (var (name, delay) in new[] { ("negative-delay", -29.7), ("negative-total-delay", -320d), ("negative-total-time", -1000d) })
            {
                var segmentsWithNegativeDelay = invalid.Segments.ToArray();
                segmentsWithNegativeDelay[1] = segmentsWithNegativeDelay[1] with { Delay = delay };
                var input = invalid with { Segments = segmentsWithNegativeDelay };
                Rejected(() => ArterialAnalysis.Calculate(input), "음수 접근지체 기본 분석");
                var export = Path.Combine(work.FullName, name + ".khcs");
                ArterialFiles.WriteOfficial(export, input);
                var imported = ArterialFiles.Read(export);
                Check(imported.Segments.SequenceEqual(input.Segments), name + " 음수 접근지체 교환");
                var result = ArterialAnalysis.CalculateBetaComparison(imported);
                Check(result.AppliedSegmentDelays![1] == delay, name + " 베타 소구간 적용 지체");
                foreach (var stage in new[] { "open", "reopen" })
                {
                    Near(result.Delay, Number(negativeBeta[(name, stage, "TotalDelaySec")]), name + " 베타 총지체");
                    Near(result.TravelTime, Number(negativeBeta[(name, stage, "AverageTravelTimeSec")]), name + " 베타 평균통행시간");
                    Near(result.Speed, Number(negativeBeta[(name, stage, "AverageSpeedKmh")]), name + " 베타 평균통행속도");
                    Check(result.Los == negativeBeta[(name, stage, "LOS")], name + " 베타 서비스수준");
                }
            }
            var blank = invalid.Segments.ToArray();
            blank[1] = blank[1] with { Delay = null };
            Rejected(() => ArterialAnalysis.CalculateBetaComparison(invalid with { Segments = blank }), "지체가 빈 신호 종점의 베타 비교");
        }
        finally { work.Delete(true); }
        Check(cases.Count == 30 && segmentCount == 120, "신호 접근지체 베타 대조 건수");
        Console.WriteLine($"제12장 신호 접근지체 베타 원시 결과 {cases.Count}건 · 소구간 {segmentCount}행 · 최대 속도 차이 {maximumSpeedError:G9}km/h");
    }

    private static void VerifySurveyMatrix(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var projectFolder = Directory.CreateTempSubdirectory("khcm-arterial-survey-");
        var maximumSpeedError = 0d;
        var validSamples = 0;
        var excludedSamples = 0;
        try
        {
            foreach (var sample in cases)
            {
                var file = Path.Combine(folder, sample.Key + ".khcs");
                var input = ArterialFiles.Read(file);
                var nativeSamples = input.Samples.ToArray();
                // Recover the original mixed or speed-only survey rows that were converted for KHCS exchange.
                if (sample.Key.EndsWith("-mixed", StringComparison.Ordinal))
                {
                    nativeSamples[1] = nativeSamples[1] with { TravelTime = null, TravelSpeed = 52.3 };
                    nativeSamples[3] = nativeSamples[3] with { TravelTime = null, TravelSpeed = 13.9 };
                }
                if (sample.Key.EndsWith("-speeds", StringComparison.Ordinal))
                {
                    double[] measuredSpeeds = [15.7, 33.2, 50.6];
                    nativeSamples = nativeSamples.Select((row, i) =>
                        row with { TravelTime = i == 1 ? 0 : null, TravelSpeed = measuredSpeeds[i] }).ToArray();
                }
                var local = Path.Combine(projectFolder.FullName, "survey.khcm26");
                ArterialFiles.Write(local, input with { Samples = nativeSamples });
                var restored = ArterialFiles.Read(local);
                Check(restored.Samples.SequenceEqual(nativeSamples), sample.Key + " 원본 차량 ID·통행시간·통행속도 보존");
                var exchange = Path.Combine(projectFolder.FullName, "survey.khcs");
                ArterialFiles.WriteOfficial(exchange, restored);
                Check(ArterialFiles.Read(exchange).Samples.SequenceEqual(input.Samples), sample.Key + " KHCS용 등가 통행시간과 차량 ID");
                var result = ArterialAnalysis.Calculate(restored);
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.OrderBy(row => row.Key).SequenceEqual(reopen.OrderBy(row => row.Key)), sample.Key + " 베타 재열기");
                Check(result.Los == open["LOS"], sample.Key + " LOS");
                Check(ArterialAnalysis.CalculateBetaComparison(restored).Los == open["LOS"], sample.Key + " 베타 비교 LOS");
                Near(result.Length, Number(open["TotalLengthM"]), sample.Key + " 길이");
                Near(result.RunningTime, Number(open["RunningTimeSumSec"]), sample.Key + " 순행시간");
                Near(result.Delay, Number(open["TotalDelaySec"]), sample.Key + " 총지체");
                Near(result.TravelTime, Number(open["AverageTravelTimeSec"]), sample.Key + " 평균통행시간");
                Near(result.Speed, Number(open["AverageSpeedKmh"]), sample.Key + " 평균통행속도");
                Near(result.SurveySampleCount ?? -1, Number(open["TravelTimeSampleCount"]), sample.Key + " 유효표본 수");
                Near(input.Segments.Count(segment => segment.EndType == ArterialEnd.Intersection),
                    Number(open["SignalIntersectionCount"]), sample.Key + " 신호교차로 수");
                Near(input.Segments.Count(segment => segment.EndType == ArterialEnd.Crosswalk),
                    Number(open["SignalCrosswalkCount"]), sample.Key + " 신호횡단보도 수");
                var thresholdRows = open["Criteria"].Split(';').Select(row => row.Split('|')).ToArray();
                Check(thresholdRows.Length == result.Thresholds.Count, sample.Key + " 기준 수");
                foreach (var (actual, expected) in result.Thresholds.Zip(thresholdRows))
                {
                    Check(actual.Los == expected[0], sample.Key + " 기준 LOS");
                    Near(actual.MinimumSpeed, Number(expected[1]), sample.Key + " 기준 속도");
                }
                validSamples += result.SurveySampleCount!.Value;
                excludedSamples += input.Samples.Count - result.SurveySampleCount.Value;
                maximumSpeedError = Math.Max(maximumSpeedError, Math.Abs(result.Speed - Number(open["AverageSpeedKmh"])));

                if (sample.Key.EndsWith("-zero-blank", StringComparison.Ordinal))
                    Check(result.SurveySampleCount == 2 && input.Samples[1].TravelTime is null && input.Samples[2].TravelTime == 0 &&
                        input.Samples[3].Vehicle == "", sample.Key + " 빈 행과 0초 제외, 차량 ID가 빈 유효시간 포함");
                if (sample.Key.EndsWith("-faster", StringComparison.Ordinal))
                    Check(result.Delay == 0 && result.Notices.Any(notice => notice.Contains("순행시간보다 짧습니다")),
                        sample.Key + " 순행시간보다 빠른 표본과 총지체 0");
                if (sample.Key.EndsWith("-speeds", StringComparison.Ordinal))
                    Near(result.Speed, 3 / (1 / 15.7 + 1 / 33.2 + 1 / 50.6), sample.Key + " 식 12-2 조화평균");
            }
            var invalid = ArterialFiles.Read(Path.Combine(folder, "negative-time.khcs"));
            var negativeBeta = File.ReadLines(Path.Combine(folder, "negative-time-beta.csv")).Skip(1)
                .Select(line => line.Split(',', 4)).ToDictionary(row => (row[1], row[2]), row => row[3]);
            Check(invalid.Samples.Count == 3 && invalid.Samples[1].TravelTime == -194.1, "음수 표본의 재현 입력");
            Rejected(() => ArterialAnalysis.Calculate(invalid), "음수 통행시간 기본 분석");
            var filePath = Path.Combine(projectFolder.FullName, "negative-time.khcs");
            ArterialFiles.WriteOfficial(filePath, invalid);
            var imported = ArterialFiles.Read(filePath);
            Check(imported.Samples.SequenceEqual(invalid.Samples), "음수 통행시간 교환");
            var comparison = ArterialAnalysis.CalculateBetaComparison(imported);
            foreach (var stage in new[] { "open", "reopen" })
            {
                Near(comparison.SurveySampleCount ?? -1, Number(negativeBeta[(stage, "TravelTimeSampleCount")]), "베타의 음수 표본 제외");
                Near(comparison.TravelTime, Number(negativeBeta[(stage, "AverageTravelTimeSec")]), "베타의 양수 표본만 사용한 평균");
                Near(comparison.Speed, Number(negativeBeta[(stage, "AverageSpeedKmh")]), "음수 표본 제외 시 베타 평균통행속도");
                Check(comparison.Los == negativeBeta[(stage, "LOS")], "음수 표본 제외 시 베타 서비스수준");
            }
            Rejected(() => ArterialAnalysis.CalculateBetaComparison(invalid with { Samples = [invalid.Samples[1]] }),
                "양수 통행시간 표본이 없는 베타 비교");
        }
        finally { projectFolder.Delete(true); }
        Check(cases.Count == 40 && validSamples == 190 && excludedSamples == 15, "조사자료 베타 대조 표본 수");
        Console.WriteLine($"제12장 통행 조사자료 베타 원시 결과 {cases.Count}건 · 사용 표본 {validSamples}개 · 제외 {excludedSamples}개 · 최대 속도 차이 {maximumSpeedError:G9}km/h");
    }

    private static void VerifyManual()
    {
        foreach (var (speed, length, expected) in new (int, int, double[])[]
        {
            (50, 400, [32.9, 24.5, 18.3, 14.6, 11.2]), (50, 500, [35.3, 27.3, 20.9, 17.0, 13.2]),
            (60, 400, [36.9, 26.7, 19.5, 15.3, 11.6]), (60, 500, [40.0, 30.0, 22.5, 18.0, 13.8]),
        })
        {
            var result = ArterialAnalysis.Calculate(new()
            {
                Method = ArterialMethod.SignalDelay,
                Segments = Enumerable.Range(0, 4).Select(index =>
                    new ArterialSegment($"{index}", $"{index + 1}", length, speed, ArterialEnd.Intersection, 0)).ToArray(),
            });
            for (var i = 0; i < expected.Length; i++)
                Near(Math.Round(result.Thresholds[i].MinimumSpeed, 1), expected[i], "표 12-2 평균통행속도 경계");
        }

        var exact = new ArterialInput
        {
            Segments = [new("A", "B", 999, 50, ArterialEnd.Intersection), new("B", "C", 707, 60, ArterialEnd.Crosswalk),
                new("C", "D", 707, 70, ArterialEnd.Intersection)],
            Samples = [new("측정", 267.708), new("미측정", null), new("0초", 0)],
        };
        Check(ArterialAnalysis.Calculate(exact).Los == "C", "식 12-1 경계의 부동소수점 오차");
        Check(ArterialAnalysis.Calculate(exact with { Samples = [new("측정", 267.718)] }).Los == "D", "식 12-1 경계 초과");
        Rejected(() => ArterialAnalysis.Calculate(exact with { Samples = [new("미측정", null), new("0초", 0)] }), "유효 통행시간이 없음");

        var mixed = new ArterialInput
        {
            Segments = [new("A", "B", 600, 50, ArterialEnd.Intersection), new("B", "C", 600, 50, ArterialEnd.Crosswalk),
                new("C", "D", 600, 50, ArterialEnd.Intersection)],
            Samples = [new("시간 조사", 216), new("속도 조사", null, 60), new("미측정", null, 0)],
        };
        var mixedResult = ArterialAnalysis.Calculate(mixed);
        Near(mixedResult.TravelTime, 162, "식 12-2 등가 통행시간");
        Near(mixedResult.Speed, 40, "식 12-2 개별 속도의 조화평균");
        Check(mixedResult.Los == "A" && mixedResult.Notices.Count == 1, "혼합 표본 LOS와 미측정 안내");
        foreach (var invalid in new ArterialSample[] { new("중복", 216, 60), new("음수", null, -60), new("무한대", null, double.PositiveInfinity) })
            Rejected(() => ArterialAnalysis.Calculate(mixed with { Samples = [invalid] }), invalid.Vehicle);

        var folder = Directory.CreateTempSubdirectory("khcm-arterial-speed-");
        try
        {
            var native = Path.Combine(folder.FullName, "samples.khcm26");
            var official = Path.Combine(folder.FullName, "samples.khcs");
            ArterialFiles.Write(native, mixed);
            Check(ArterialFiles.Read(native).Samples.SequenceEqual(mixed.Samples), "자체판 원본 시간·속도 표본 보존");
            ArterialFiles.WriteOfficial(official, mixed);
            var exchanged = ArterialFiles.Read(official);
            Check(exchanged.Samples[1] == new ArterialSample("속도 조사", 108), "KHCS 교환 파일 등가 통행시간");
            var result = ArterialAnalysis.Calculate(exchanged);
            Near(result.Speed, mixedResult.Speed, "KHCS 재열기 속도");
            Check(result.Los == mixedResult.Los, "KHCS 재열기 LOS");
        }
        finally { folder.Delete(true); }

        VerifyCrosswalkGroups();
    }

    private static void VerifyCrosswalkGroups()
    {
        const ArterialEnd intersection = ArterialEnd.Intersection, crosswalk = ArterialEnd.Crosswalk;
        var basis = new ArterialInput
        {
            Method = ArterialMethod.SignalDelay,
            Segments = [new("A", "B", 450, 50, intersection, 40), new("B", "횡단1", 550, 50, crosswalk, 0),
                new("횡단1", "횡단2", 50, 50, crosswalk, 45), new("횡단2", "E", 750, 50, intersection, 35)],
        };
        var grouped = basis with
        {
            Segments = [basis.Segments[0], basis.Segments[1] with { CombineWithNextCrosswalk = true }, basis.Segments[2], basis.Segments[3]],
        };
        var result = ArterialAnalysis.Calculate(grouped);
        Near(result.Length, 1800, "횡단보도 묶음의 거리 보존");
        Near(result.Delay, 120, "하류 횡단보도의 묶음 전체 지체 적용");
        Near(result.Speed, 6480 / (129.6 + 120), "식 12-3 인접 횡단보도 평균통행속도");
        Near(result.Thresholds[2].MinimumSpeed, 6480 / (129.6 + 50 * 2 + 17), "식 12-1 묶인 신호횡단보도 한 곳 적용");
        Check(result.Los == "D" && ArterialAnalysis.Calculate(basis).Los == "C", "묶음의 서비스수준 경계");
        var survey = grouped with { Method = ArterialMethod.TravelTimeSurvey, Samples = [new("조사", 249.6)] };
        Check(ArterialAnalysis.Calculate(survey).Los == "D", "통행 조사자료법의 신호횡단보도 묶음");

        var folder = Directory.CreateTempSubdirectory("khcm-arterial-crosswalks-");
        try
        {
            var native = Path.Combine(folder.FullName, "crosswalks.khcm26");
            var official = Path.Combine(folder.FullName, "crosswalks.khcs");
            var original = grouped with { Segments = [grouped.Segments[0], grouped.Segments[1] with { Delay = 8 }, .. grouped.Segments.Skip(2)] };
            ArterialFiles.Write(native, original);
            var copy = ArterialFiles.Read(native);
            Check(copy.Segments.SequenceEqual(original.Segments), "횡단보도의 개별 위치·지체와 묶음 여부 보존");
            Near(ArterialAnalysis.Calculate(copy).Delay, 120, "상류 횡단보도 개별 지체는 묶음에 중복 산입되지 않음");
            ArterialFiles.WriteOfficial(official, copy);
            var exported = ArterialFiles.Read(official);
            Check(exported.Segments.Count == 3 && exported.Segments[1] == new ArterialSegment("B", "횡단2", 600, 50, crosswalk, 45),
                "같은 제한속도의 횡단보도 묶음을 하류 종점으로 내보내기");
            Near(ArterialAnalysis.Calculate(exported).Speed, result.Speed, "KHCS 합친 소구간의 평균통행속도");

            var mixedSpeed = copy with { Segments = [.. copy.Segments.Take(2), copy.Segments[2] with { SpeedLimit = 30 }, copy.Segments[3]] };
            ArterialFiles.WriteOfficial(official, mixedSpeed);
            exported = ArterialFiles.Read(official);
            Check(exported.Segments[1] is { End: "횡단1", EndType: ArterialEnd.SpeedChange, Delay: null } &&
                exported.Segments[2].SpeedLimit == 30, "묶음 내 제한속도 변경을 KHCS에 보존");
            Near(ArterialAnalysis.Calculate(exported).Speed, ArterialAnalysis.Calculate(mixedSpeed).Speed, "제한속도 변경 후 평균통행속도");
            Near(ArterialAnalysis.Calculate(exported).RunningTime, 132, "제한속도 변경 후 순행시간");

            var threeCrosswalks = copy with
            {
                Segments = [.. copy.Segments.Take(2), new("횡단1", "속도 변경", 10, 50, ArterialEnd.SpeedChange),
                    new("속도 변경", "횡단2", 20, 30, crosswalk, 6, true), new("횡단2", "횡단3", 20, 30, crosswalk, 45),
                    copy.Segments[3] with { Start = "횡단3" }],
            };
            ArterialFiles.WriteOfficial(official, threeCrosswalks);
            exported = ArterialFiles.Read(official);
            Check(exported.Segments[1] == new ArterialSegment("B", "속도 변경", 560, 50, ArterialEnd.SpeedChange) &&
                exported.Segments[2] == new ArterialSegment("속도 변경", "횡단3", 40, 30, crosswalk, 45),
                "제한속도 변경을 포함한 횡단보도 세 곳을 한 신호로 내보내기");
            Near(ArterialAnalysis.Calculate(exported).Speed, ArterialAnalysis.Calculate(threeCrosswalks).Speed,
                "횡단보도 세 곳을 묶은 구간의 재계산");

            var missingGroupDelay = copy with { Segments = [.. copy.Segments.Take(2), copy.Segments[2] with { Delay = null }, copy.Segments[3]] };
            Rejected(() => ArterialAnalysis.Calculate(missingGroupDelay), "묶음 전체 지체가 빠진 입력");
            var invalid = copy with { Segments = [.. copy.Segments.Take(2), copy.Segments[3]] };
            Rejected(() => ArterialAnalysis.Calculate(invalid), "교차로를 가로지르는 횡단보도 묶음");
            Rejected(() => ArterialFiles.WriteOfficial(official, invalid), "제대로 지정되지 않은 횡단보도 묶음 내보내기");
        }
        finally { folder.Delete(true); }
        Console.WriteLine($"제12장 인접 횡단보도 묶음 · {result.Speed:F8}km/h · 지체 {result.Delay}초 · LOS {result.Los}");
    }

    private static string[][] Rows(string directory, string name) =>
        File.ReadLines(Path.Combine(directory, name)).Skip(1).Select(line => line.Split(',')).ToArray();
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double actual, double expected, string label) =>
        Check(Math.Abs(actual - expected) <= 1e-8, $"{label}: {actual} / {expected}");
    private static void Rejected(Action action, string label)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("제12장 " + label);
    }
    private static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException("제12장 " + label);
    }
}
