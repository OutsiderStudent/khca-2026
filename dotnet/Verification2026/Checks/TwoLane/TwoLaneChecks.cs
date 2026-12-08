using System.Globalization;
using Khcm.Edition2026;

internal static class TwoLaneChecks
{
    public static void Run(string folder)
    {
        VerifyTables(folder);
        VerifyBeta(folder);
        VerifyBetaResultSet(Path.Combine(folder, "BetaGradeOperation"), "경사지 운영", 40);
        VerifyBetaResultSet(Path.Combine(folder, "BetaLevelOperation"), "평지 운영", 51);
        VerifyBetaResultSet(Path.Combine(folder, "BetaPhfRange"), "작은 PHF와 경사 입력 범위", 4);
        VerifyBetaResultSet(Path.Combine(folder, "BetaPlanning"), "계획·설계", 41, TwoLaneMode.Planning);
        VerifyPlanningPrecision(Path.Combine(folder, "BetaPlanningPrecision"));
        VerifyBetaResultSet(Path.Combine(folder, "BetaClimbingReview"), "오르막차로 검토용 운영", 21, TwoLaneMode.ClimbingLane);
        VerifyCompositeGrades(Path.Combine(folder, "BetaCompositeGrade"));
        VerifyBetaOperationThresholds(folder);
        VerifyOperatingPrecision(Path.Combine(folder, "BetaOperatingPrecision"));
        VerifyVehicleCompositionBoundary(Path.Combine(folder, "BetaVehicleComposition"));
        VerifyBetaPlanningThresholds(Path.Combine(folder, "BetaPlanning"));
        VerifyServiceThresholds();
        VerifyImprovementFacilities(folder);
        VerifyTruckCurveEstimates();
        VerifyTruckSpeedProfile();
        VerifyCompositeTruckCurves();
    }

    private static void VerifyTables(string folder)
    {
        var rows = Rows(folder, "manual-grade.csv");
        Check(rows.Length == 28, "편람 경사 구간 수");
        foreach (var row in rows)
            for (var i = 0; i < 5; i++)
            {
                var result = TwoLaneAnalysis.Calculate(new()
                {
                    Grade = true, Slope = Number(row[0]), Length = Number(row[1]),
                    ReferenceSpeed = 60 - 5 * i, Small = 10, Medium = 5, Large = .5,
                });
                Near(result.Rows[i].Vc, Number(row[2 + i]), "표 7-6");
                Near(result.SmallPce, Number(row[7 + i]), "표 7-8");
                Near(result.MediumPce, Number(row[12 + i]), "표 7-9");
                Near(result.LargePce, Number(row[17 + i]), "표 7-10");
            }
        Console.WriteLine("제7장 표 7-6·7-8~7-10 경사지 교통량 대 용량비와 차종별 환산계수 560칸");
    }

    private static void VerifyBeta(string folder)
    {
        var rows = Rows(folder, "beta-results.csv");
        Check(rows.Length == 174 && rows.Select(row => row[0]).Distinct().Count() == 174, "베타 사례 수");
        var baselines = new[] { TwoLaneFiles.Read(Path.Combine(folder, "base-0.khcs")), TwoLaneFiles.Read(Path.Combine(folder, "base-1.khcs")) };
        var work = Directory.CreateTempSubdirectory("khcm26-two-lane-beta-");
        try
        {
            var exchange = Path.Combine(work.FullName, "two-lane.khcs");
            var project = Path.Combine(work.FullName, "two-lane.khcm26");
            foreach (var row in rows)
            {
                var name = row[0];
                double Value(int column) => Number(row[column]);
                void Match(double? actual, int column, string metric) => Near(actual, Value(column), name + " " + metric);
                var input = baselines[(int)Value(1)] with
                {
                    Name = name, Grade = row[2] == "1", Slope = Value(3), Length = Value(4),
                    Volume = Value(5), Phf = Value(6), ReferenceSpeed = Value(7), Target = (int)Value(8), ExpansionTarget = (int)Value(9),
                };
                TwoLaneFiles.WriteOfficial(exchange, input);
                var copy = TwoLaneFiles.Read(exchange);
                Check(copy == input, name + " KHCS 내보내기·재열기");
                if (copy.Mode == TwoLaneMode.Operation)
                {
                    var beta = TwoLaneAnalysis.CalculateBetaComparison(copy);
                    Check((beta.Los ?? "-") == row[11], name + " 베타 대조 서비스수준");
                    Match(beta.Capacity, 10, "베타 대조 용량");
                    Match(beta.HeavyFactor, 15, "베타 대조 중차량 보정");
                    Match(beta.SmallPce, 16, "베타 대조 소형 중차량 환산계수");
                    Match(beta.MediumPce, 17, "베타 대조 중형 중차량 환산계수");
                    Match(beta.LargePce, 18, "베타 대조 대형 중차량 환산계수");
                    Match(beta.Phf ?? 0, 19, "베타 대조 PHF");
                    Match(beta.PeakFlow ?? 0, 20, "베타 대조 첨두 교통류율");
                    Match(beta.UphillSpeed ?? 0, 21, "베타 대조 오르막 속도");
                }
                if (name is "e09" or "e10" or "e11")
                {
                    TwoLaneFiles.Write(project, copy);
                    Check(TwoLaneFiles.Read(project) == input, name + " 편람 적용 범위 밖 입력의 보존");
                    RejectCalculation(copy, name);
                    continue;
                }
                var result = TwoLaneAnalysis.Calculate(copy);
                Check(result.BeyondGradeCapacityTable == (name is "e04" or "e05" or "e06"), name + " 표 7-6 길이 초과");
                Match(result.Capacity, 10, "용량");
                var grade = result.Los ?? result.Rows[copy.Target].Los;
                Check(grade == row[11], name + " 서비스수준");
                Match(result.Lanes ?? 0, 12, "필요 차로 수");
                Match(result.Rows[copy.Target].Lanes ?? 0, 13, "필요 차로 수 원값");
                Match(result.WidthFactor, 14, "폭 보정");
                Match(result.HeavyFactor, 15, "중차량 보정");
                Match(result.SmallPce, 16, "소형 중차량 환산계수");
                Match(result.MediumPce, 17, "중형 중차량 환산계수");
                Match(result.LargePce, 18, "대형 중차량 환산계수");
                Match(result.Phf ?? 0, 19, "PHF");
                Match(result.PeakFlow ?? 0, 20, "첨두 교통류율");
                if (result.Los == "F" && copy.Grade)
                    Check(result.UphillSpeed is null && Value(21) == 40, name + " 불안정류 오르막 속도 표시");
                else
                    Match(result.UphillSpeed ?? 0, 21, "평균 오르막 속도");
                Match(result.ExpansionYears ?? 0, 22, "확장까지 기간");
                Match(result.ConstructionStartYears ?? 0, 23, "착수까지 기간");
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine("제7장 베타 파일 왕복 174건 · 보정·PHF·오르막 속도·계획 차로 수와 확장 시기");
    }

    private static void VerifyBetaResultSet(string folder, string scope, int expectedCases, TwoLaneMode mode = TwoLaneMode.Operation)
    {
        var planning = mode == TwoLaneMode.Planning;
        var climbing = mode == TwoLaneMode.ClimbingLane;
        var cases = Rows(folder, "beta-results.csv").GroupBy(row => row[0]).ToArray();
        Check(cases.Length == expectedCases, scope + " 원시 결과 사례 수");
        var difference = 0d;
        var work = Directory.CreateTempSubdirectory("khcm26-two-lane-comparison-");
        try
        {
            var local = Path.Combine(work.FullName, "grade.khcm26");
            var exchange = Path.Combine(work.FullName, "grade.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.Count == (planning ? 22 : climbing || open.ContainsKey("ClimbingReview") ? 19 : 18) &&
                    open.OrderBy(entry => entry.Key).SequenceEqual(reopen.OrderBy(entry => entry.Key)),
                    name + " 베타 결과 재열기");
                var original = TwoLaneFiles.Read(Path.Combine(folder, name + ".khcs"));
                var betaSaved = Path.Combine(folder, "beta", name + ".khcs");
                if (File.Exists(betaSaved)) Check(TwoLaneFiles.Read(betaSaved) == original, name + " 베타 입력 재열기");
                var localInput = climbing ? SaveClimbingReview(original, local, exchange) : original;
                if (!climbing)
                {
                    TwoLaneFiles.Write(local, original);
                    TwoLaneFiles.WriteOfficial(exchange, TwoLaneFiles.Read(local));
                }
                var input = TwoLaneFiles.Read(exchange);
                Check(input == original, name + " 입력 왕복");
                var result = TwoLaneAnalysis.CalculateBetaComparison(climbing ? localInput : input);

                void Match(double actual, double expected, string label)
                {
                    Near(actual, expected, name + " " + label);
                    difference = Math.Max(difference, Math.Abs(actual - expected));
                }
                void Metric(double? value, string key) => Match(value ?? 0, Number(open[key]), key);
                double[] Values(string key) => open[key].Split('|').Select(Number).ToArray();
                Check((input.Mode == TwoLaneMode.Planning) == planning, name + " 분석 방식");
                if (climbing)
                    Check(result.ClimbingLaneReview == bool.Parse(open["ClimbingReview"]) && result.Climbing is null,
                        name + " 베타 오르막차로 검토 여부");
                else if (open.TryGetValue("ClimbingReview", out var climbingReview))
                    Check(result.ClimbingLaneReview == bool.Parse(climbingReview), name + " 베타 오르막차로 검토 여부");
                Check((result.Los ?? "-") == open["LOSText"], name + " 원시 서비스수준");
                Metric(result.Capacity, "CapacityResult");
                Metric(result.WidthFactor, "FactorWidth");
                Metric(result.HeavyFactor, "FactorHV");
                Metric(result.SmallPce, "LightPCE");
                Metric(result.MediumPce, "MiddlePCE");
                Metric(result.LargePce, "HeavyPCE");
                Metric(result.Phf, "PHFUsed");
                Metric(result.PeakFlow, "PeakFlowRate");
                Metric(result.UphillSpeed, "UphillSpeedInterp");
                Metric(result.ReferenceSpeedForPce, "UphillSpeedForPce");
                Metric(input.Grade && !planning ? input.ReferenceSpeed : null, "UphillSpeedResult");
                Metric(result.ExpansionYears, "ExpansionYears");
                Metric(result.ConstructionStartYears, "ConstructionStartYears");
                Metric(result.Lanes, "TargetLanes");
                Metric(result.Rows[input.Target].Lanes, "TargetLanesExact");
                var vc = Values("VCByLOS");
                var service = Values("ServiceFlow");
                Check(vc.Length == result.Rows.Count && service.Length == result.Rows.Count, name + " 서비스수준별 배열 길이");
                for (var row = 0; row < result.Rows.Count; row++)
                {
                    Match(result.Rows[row].Vc, vc[row], "서비스수준별 V/c");
                    Match(result.Rows[row].Flow, service[row], "서비스수준별 교통량");
                }

                if (planning)
                {
                    Check(result.NeedsFourLaneReview == bool.Parse(open["NeedFourLane"]), name + " 4차로 확장 검토");
                    var phfByLos = Values("PHFByLOS");
                    var pddhvByLos = Values("PDDHVByLOS");
                    var lanesByLos = Values("LanesByLOS");
                    for (var row = 0; row < result.Rows.Count; row++)
                    {
                        var resultRow = result.Rows[row];
                        Match(resultRow.DesignPhf!.Value, phfByLos[row], "서비스수준별 설계 PHF");
                        Match(resultRow.DesignFlow!.Value, pddhvByLos[row], "서비스수준별 PDDHV");
                        Match(resultRow.Lanes!.Value, lanesByLos[row], "서비스수준별 필요 차로 수");
                        Match(resultRow.MaximumAadt!.Value, service[row] * phfByLos[row] / (input.K * input.D), "식 7-14 참고 AADT 한계");
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제7장 {scope} KHCS 원시 결과 · {cases.Length}건 · 최대 절대 차이 {difference:E3}");
    }

    private static TwoLaneInput SaveClimbingReview(TwoLaneInput operation, string local, string exchange)
    {
        var input = operation with
        {
            Mode = TwoLaneMode.ClimbingLane,
            TruckEndSpeed = 34, StartOffset = 400, EndOffset = 1220,
            UseAppendixTruckCurves = operation.DesignSpeed == 70,
            TruckDownstreamGrade = operation.DesignSpeed == 70 ? 2.5 : 0,
            TruckSpeedProfile = operation.DesignSpeed == 80 ? [new(350, 65), new(450, 55), new(1200, 48), new(1280, 64)] : null,
        };
        TwoLaneFiles.Write(local, input);
        var before = File.ReadAllBytes(local);
        var saved = TwoLaneFiles.Read(local);
        Check(saved with { TruckSpeedProfile = input.TruckSpeedProfile } == input &&
            (saved.TruckSpeedProfile ?? []).SequenceEqual(input.TruckSpeedProfile ?? []), input.Name + " 표준트럭 입력 저장");
        TwoLaneFiles.WriteKhcsClimbingOperation(exchange, saved);
        Check(File.ReadAllBytes(local).SequenceEqual(before), input.Name + " 자체 프로젝트 보존");
        return saved;
    }

    private static void VerifyBetaPlanningThresholds(string folder)
    {
        var laneLimit = TwoLaneFiles.Read(Path.Combine(folder, "lane-limit-4085.khcs"));
        var beta = TwoLaneAnalysis.CalculateBetaComparison(laneLimit);
        var baseline = TwoLaneAnalysis.Calculate(laneLimit);
        Check(beta.Lanes == 1 && beta.NeedsFourLaneReview && baseline.Lanes == 1 && !baseline.NeedsFourLaneReview,
            "계획·설계 필요 차로 수의 베타 부동소수점 경계");
        var earlyStart = TwoLaneFiles.Read(Path.Combine(folder, "expansion-1206-5.khcs"));
        Check(TwoLaneAnalysis.Calculate(earlyStart).ConstructionStartYears == 0 &&
            TwoLaneAnalysis.CalculateBetaComparison(earlyStart).ConstructionStartYears is < 0, "착수 시기 음수 베타 원시값");
        var reachedLimit = TwoLaneFiles.Read(Path.Combine(folder, "expansion-1207-5.khcs"));
        Check(TwoLaneAnalysis.Calculate(reachedLimit).ExpansionYears == 0 &&
            TwoLaneAnalysis.CalculateBetaComparison(reachedLimit).ExpansionYears is null, "이미 도달한 확장 기준");
    }

    private static void VerifyCompositeGrades(string folder)
    {
        var cases = Rows(folder, "cases.csv");
        var beta = Rows(folder, "beta-results.csv").GroupBy(row => row[0]).ToDictionary(rows => rows.Key);
        Check(cases.Length == 27 && beta.Count == 27, "복합경사 대조 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-two-lane-composite-");
        var maximumDifference = 0d;
        try
        {
            var project = Path.Combine(work.FullName, "composite.khcm26");
            var export = Path.Combine(work.FullName, "equivalent.khcs");
            foreach (var test in cases)
            {
                var name = test[0];
                var mode = Enum.Parse<TwoLaneMode>(test[1]);
                var segments = test[2].Split('|').Select(item => item.Split(':')).Select(pair => new TwoLaneGradeSegment(
                    decimal.Parse(pair[0], CultureInfo.InvariantCulture), decimal.Parse(pair[1], CultureInfo.InvariantCulture))).ToArray();
                var expected = TwoLaneFiles.Read(Path.Combine(folder, name + ".khcs"));
                var input = expected with { Mode = mode, Slope = 7, Length = 30, GradeSegments = segments };
                if (mode == TwoLaneMode.ClimbingLane)
                    input = input with { TruckEndSpeed = 34, StartOffset = expected.Length / 3, EndOffset = expected.Length + 20 };
                TwoLaneFiles.Write(project, input);
                var saved = TwoLaneFiles.Read(project);
                Check(saved with { GradeSegments = input.GradeSegments } == input && saved.GradeSegments!.SequenceEqual(segments),
                    name + " 복합경사 저장·재열기");
                if (mode == TwoLaneMode.ClimbingLane) TwoLaneFiles.WriteKhcsClimbingOperation(export, saved);
                else TwoLaneFiles.WriteKhcsEquivalentGrade(export, saved);
                Check(TwoLaneFiles.Read(export) == expected, name + " KHCS 가중평균 경사와 합계 길이 내보내기");

                var result = TwoLaneAnalysis.CalculateBetaComparison(saved);
                var used = result.EquivalentGrade ?? throw new InvalidOperationException(name);
                Check(used.LengthM == decimal.Parse(test[3], CultureInfo.InvariantCulture), name + " 합계 길이");
                Near((double)used.SlopePercent, Number(test[4]), name + " 길이 가중평균");
                var raw = beta[name];
                var open = raw.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = raw.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.Count == (mode == TwoLaneMode.Planning ? 22 : 19) &&
                    open.OrderBy(pair => pair.Key).SequenceEqual(reopen.OrderBy(pair => pair.Key)), name + " 베타 재열기");
                void Match(double actual, double expectedValue, string label)
                {
                    Near(actual, expectedValue, name + " " + label);
                    maximumDifference = Math.Max(maximumDifference, Math.Abs(actual - expectedValue));
                }
                void Scalar(double? value, string key) => Match(value ?? 0, Number(open[key]), key);
                void Array(IEnumerable<double> values, string key)
                {
                    var expectedValues = open[key].Split('|').Select(Number).ToArray();
                    var actualValues = values.ToArray();
                    Check(actualValues.Length == expectedValues.Length, name + " " + key + " 개수");
                    for (var i = 0; i < actualValues.Length; i++) Match(actualValues[i], expectedValues[i], key);
                }
                Check(result.Los == open["LOSText"], name + " 서비스수준");
                Scalar(result.Capacity, "CapacityResult");
                Scalar(result.WidthFactor, "FactorWidth");
                Scalar(result.HeavyFactor, "FactorHV");
                Scalar(result.SmallPce, "LightPCE");
                Scalar(result.MediumPce, "MiddlePCE");
                Scalar(result.LargePce, "HeavyPCE");
                Scalar(result.Phf, "PHFUsed");
                Scalar(result.PeakFlow, "PeakFlowRate");
                Scalar(result.ReferenceSpeedForPce, "UphillSpeedForPce");
                Scalar(result.UphillSpeed, "UphillSpeedInterp");
                Array(result.Rows.Select(row => row.Vc), "VCByLOS");
                Array(result.Rows.Select(row => row.Flow), "ServiceFlow");
                if (mode == TwoLaneMode.Planning)
                {
                    Scalar(result.Lanes, "TargetLanes");
                    Scalar(result.ExpansionYears, "ExpansionYears");
                    Scalar(result.ConstructionStartYears, "ConstructionStartYears");
                    Array(result.Rows.Select(row => row.DesignFlow!.Value), "PDDHVByLOS");
                }
                else
                    Check(result.ClimbingLaneReview == bool.Parse(open["ClimbingReview"]), name + " 오르막차로 검토");
                if (used.SlopePercent >= 2)
                    Near(TwoLaneAnalysis.Calculate(saved).Capacity, TwoLaneAnalysis.Calculate(expected).Capacity, name + " 편람 단일 환산 경사");
                else
                    RejectCalculation(saved, "복합경사 가중평균 2% 미만");
            }

            var profile = TwoLaneExamples.Load(5) with
            {
                Length = 30, GradeSegments = [new(400, 4), new(800, 8.5m)],
                TruckSpeedProfile = [new(350, 43), new(450, 37), new(1000, 33), new(1200, 34), new(1240, 46)],
            };
            Near(TwoLaneAnalysis.Calculate(profile).Climbing?.InstallationLength, 925, "복합경사의 종점 1,200m와 거리별 속도 적용");
            RejectCalculation(profile with { GradeSegments = [new(0, 5)] }, "복합경사 길이 0m");
            RejectCalculation(profile with { GradeSegments = [new(100000, 4), new(1, 8)] }, "복합경사 총길이 초과");
            var previousExport = File.ReadAllBytes(export);
            try
            {
                TwoLaneFiles.WriteOfficial(export, profile with { Mode = TwoLaneMode.Operation });
                throw new InvalidOperationException("명시적인 환산 내보내기가 필요한 복합경사");
            }
            catch (InvalidDataException) { }
            Check(File.ReadAllBytes(export).SequenceEqual(previousExport), "복합경사 일반 내보내기 보류 시 기존 파일 보존");
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제7장 복합경사 KHCS 원시 결과 · {cases.Length}건 · 최대 절대 차이 {maximumDifference:E3}");
    }

    private static void VerifyBetaOperationThresholds(string folder)
    {
        var grade = TwoLaneFiles.Read(Path.Combine(folder, "BetaGradeOperation", "exact-391.khcs"));
        Check(TwoLaneAnalysis.Calculate(grade).Los == "D" && TwoLaneAnalysis.CalculateBetaComparison(grade).Los == "E",
            "경사지의 편람 동등 경계와 베타 부동소수점 비교 차이");
        var level = TwoLaneFiles.Read(Path.Combine(folder, "BetaLevelOperation", "threshold-493.khcs"));
        var manual = TwoLaneAnalysis.Calculate(level);
        var beta = TwoLaneAnalysis.CalculateBetaComparison(level);
        Check(manual.Los == "E" && beta.Los == "F", "평지의 편람 동등 경계와 베타 부동소수점 비교 차이");
        Check(manual.DelayedPercent is > 0 && beta.DelayedPercent is null, "평지 편람 지체차량비율과 베타 결과");
    }

    private static void VerifyOperatingPrecision(string folder)
    {
        VerifyBetaResultSet(Path.Combine(folder, "Level"), "평지 서비스 교통량 정밀 경계", 15);
        VerifyBetaResultSet(Path.Combine(folder, "Grade"), "경사지 서비스 교통량 정밀 경계", 15);
        foreach (var (family, rates, phf) in new (string, decimal[], decimal)[]
        {
            ("Level", [.19m, .34m, .46m, .71m, 1m], .29m),
            ("Grade", [.154m, .275m, .373m, .575m, .81m], .4m),
        })
            for (var band = 0; band < rates.Length; band++)
                foreach (var (variant, offset) in new[] { ("below", -.0000000002m), ("exact", 0m), ("above", .0000000002m) })
                {
                    var grade = (char)('A' + band);
                    var name = $"{family.ToLowerInvariant()}-{grade}-{variant}";
                    var input = TwoLaneFiles.Read(Path.Combine(folder, family, name + ".khcs"));
                    Check(input.Volume == (double)(1700m * rates[band] * phf + offset), name + " PHF 적용 전 교통량");
                    var result = TwoLaneAnalysis.Calculate(input);
                    var expected = offset > 0 ? (char)(grade + 1) : grade;
                    var flow = result.PeakFlow!.Value;
                    var normalizedExpected = (decimal.Round((decimal)flow, 9) <= decimal.Round((decimal)result.Rows[band].Flow, 9)
                        ? grade : (char)(grade + 1)).ToString();
                    Check(result.Los == normalizedExpected, name + " 편람 서비스수준");
                    var differs = name is "grade-D-exact" or "level-C-exact" or "level-E-exact";
                    Check((expected.ToString() != TwoLaneAnalysis.CalculateBetaComparison(input).Los) == differs,
                        name + " 기존 편람 경계와 KHCS 베타 판정 차이");
                    if (result.Los != expected.ToString())
                        Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 2차로도로 {name} · {flow:R} · {expected} → {result.Los}"));
                    Near(result.Rows[band].Flow, (double)(1700m * rates[band]), name + " 서비스 교통량");
                    Check(result.ClimbingLaneReview == (input.Grade && expected is 'E' or 'F'), name + " 오르막차로 검토");
                    if (input.Grade && expected != 'F')
                        Near(result.UphillSpeed, 60 - 5 * band, name + " 경계 오르막 속도");
                    else
                        Check(result.UphillSpeed is null, name + " 편람 오르막 속도 공란");
                }
        Console.WriteLine("제7장 운영 교통류율 정밀 경계 30건 · 평지·경사지 A~E 및 오르막차로 검토");
    }

    private static void VerifyPlanningPrecision(string folder)
    {
        VerifyBetaResultSet(folder, "계획 차로 수·확장 착수 정밀 경계", 14, TwoLaneMode.Planning);
        foreach (var lanes in new[] { 1, 2 })
            foreach (var variant in new[] { "under", "at", "over" })
            {
                var input = TwoLaneFiles.Read(Path.Combine(folder, $"lanes-{lanes}-{variant}.khcs"));
                var result = TwoLaneAnalysis.Calculate(input);
                var expected = variant == "over" ? lanes + 1 : lanes;
                Check(result.Lanes == expected && result.NeedsFourLaneReview == (expected > 1),
                    $"식 7-12 차로 수 경계 {lanes}/{variant}");
            }
        foreach (var (file, review) in new[] { ("below-lead", true), ("equal-lead", false), ("above-lead", false) })
        {
            var input = TwoLaneFiles.Read(Path.Combine(folder, file + ".khcs"));
            var result = TwoLaneAnalysis.Calculate(input);
            Check(result.ExpansionYears is > 0 && (result.ConstructionStartYears is > 0) == review,
                file + " 4년 공사기간을 고려한 착수 경계");
            if (!review) Near(result.ConstructionStartYears, 0, "즉시 착수");
        }
        foreach (var file in new[] { "equal-limit", "above-limit" })
        {
            var result = TwoLaneAnalysis.Calculate(TwoLaneFiles.Read(Path.Combine(folder, file + ".khcs")));
            Check(result.ExpansionYears == 0 && result.ConstructionStartYears == 0, file + " 즉시 확장 검토");
        }
        var none = TwoLaneAnalysis.Calculate(TwoLaneFiles.Read(Path.Combine(folder, "no-growth.khcs")));
        Check(none.ExpansionYears is null && none.ConstructionStartYears is null, "증가율 0%에서 미도달");
        foreach (var file in new[] { "below-limit", "small-growth" })
        {
            var input = TwoLaneFiles.Read(Path.Combine(folder, file + ".khcs"));
            var result = TwoLaneAnalysis.Calculate(input);
            var gap = (1700 - input.CurrentVolume) / input.CurrentVolume;
            var expected = (gap - gap * gap / 2) / (file == "small-growth" ? 9.99999999995e-12 : Math.Log(1.05));
            Check(result.ExpansionYears is { } years && Math.Abs(years / expected - 1) < 1e-10, file + " 예제 7 로그 정밀도");
        }
        Console.WriteLine("제7장 계획·설계 차로 수·착수·증가율 경계 14건 · 편람과 KHCS 베타 대조");
    }

    private static void VerifyVehicleCompositionBoundary(string folder)
    {
        VerifyBetaResultSet(Path.Combine(folder, "Level"), "평지 중차량 구성비 경계", 4);
        VerifyBetaResultSet(Path.Combine(folder, "Grade"), "경사지 중차량 구성비 경계", 4);
        VerifyBetaResultSet(Path.Combine(folder, "Planning"), "계획·설계 중차량 구성비 경계", 8, TwoLaneMode.Planning);
        var cases = Rows(folder, "beta-rejected.csv").GroupBy(row => row[0]).ToArray();
        Check(cases.Length == 12, "베타 중차량 구성비 거부 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-two-lane-composition-");
        try
        {
            var local = Path.Combine(work.FullName, "composition.khcm26");
            var exchange = Path.Combine(work.FullName, "composition.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                Check(sample.Select(row => row[1]).SequenceEqual(new[] { "open", "reopen" }) &&
                    sample.All(row => row[2] == "composition-rejected"), name + " 베타 구성비 검증 재현");
                var method = name.Split('-');
                var currentMode = method[1] == "1" ? TwoLaneMode.Planning : TwoLaneMode.Operation;
                var grade = method[2] == "1";
                var templateFolder = currentMode == TwoLaneMode.Planning ? "Planning" : grade ? "Grade" : "Level";
                var basis = TwoLaneFiles.Read(Path.Combine(folder, templateFolder, $"composition-{method[1]}-{method[2]}-below.khcs"));
                var input = method[3] switch
                {
                    "equal" => basis with { Name = name, Small = 66.4, Large = 1.4 },
                    "micro" => basis with { Name = name, Large = 66.4000000001 },
                    _ => basis with { Name = name, Large = 66.5 },
                };
                if (method[3] != "equal")
                {
                    RejectCalculation(input, name + " 편람 중차량 구성비 100% 초과");
                    continue;
                }
                var result = TwoLaneAnalysis.Calculate(input);
                var expected = 1 / (1 + .664 * (result.SmallPce - 1) + .322 * (result.MediumPce - 1) + .014 * (result.LargePce - 1));
                Near(result.HeavyFactor, expected, name + " 편람 식 7-5·7-7 중차량 보정");
                TwoLaneFiles.Write(local, input);
                TwoLaneFiles.WriteOfficial(exchange, TwoLaneFiles.Read(local));
                var reopened = TwoLaneFiles.Read(exchange);
                Check(reopened == input, name + " 정확히 100%인 구성비 보존");
                try
                {
                    TwoLaneAnalysis.CalculateBetaComparison(reopened);
                }
                catch (InvalidDataException error) when (error.Message.Contains("중차량 구성비"))
                {
                    continue;
                }
                throw new InvalidOperationException(name + " KHCS 베타의 구성비 거부 재현");
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine("제7장 중차량 구성비 · 베타 계산 16건 및 계산 보류 12건 · 정확히 100%인 편람 경계 차이 4건");
    }

    private static void VerifyServiceThresholds()
    {
        var input = TwoLaneExamples.Load(4);
        var baseline = TwoLaneAnalysis.Calculate(input);
        foreach (var (row, i) in baseline.Rows.Select((row, i) => (row, i)))
            foreach (var phf in new[] { .85, .86, .90, .95 })
            {
                var volume = row.Flow * phf;
                var result = TwoLaneAnalysis.Calculate(input with { Volume = volume, Phf = phf });
                Check(result.Los == row.Los, "PHF 환산 후 서비스 교통량과 같은 값");
                Near(result.UphillSpeed, row.Speed, "PHF 환산 후 기준 오르막 속도");
                Check(TwoLaneAnalysis.Calculate(input with { Volume = volume + .01, Phf = phf }).Los == "BCDEF"[i].ToString(),
                    "서비스 교통량 경계 초과");
            }
    }

    private static void VerifyImprovementFacilities(string folder)
    {
        foreach (var (speed, at, above) in new (decimal, int?, int)[]
        {
            (40, null, 60), (48, 60, 60), (64, 60, 75), (80, 75, 115), (88, 115, 130), (96, 130, 160),
        })
        {
            var input = new TwoLaneInput { TurnoutApproachSpeed = speed };
            Check(TwoLaneAnalysis.Calculate(input).Improvement?.TurnoutMinimumM == at, $"표 7B-1 {speed}km/h 경계");
            input = input with { TurnoutApproachSpeed = speed + .01m, TurnoutLengthM = above };
            Check(TwoLaneAnalysis.Calculate(input).Improvement is { TurnoutMinimumM: int minimum, TurnoutMeetsMinimum: true }
                && minimum == above, $"표 7B-1 {speed}km/h 초과 및 최소 길이");
            Check(TwoLaneAnalysis.Calculate(input with { TurnoutLengthM = above - .01m }).Improvement?.TurnoutMeetsMinimum == false,
                $"표 7B-1 {speed}km/h 구간 길이 미달");
        }
        foreach (var (length, inRange, upper) in new[]
        {
            (1.599m, false, false), (1.6m, true, false), (2.399m, true, false), (2.4m, true, true), (2.401m, false, true),
        })
        {
            var result = TwoLaneAnalysis.Calculate(new() { ShortFourLaneLengthKm = length }).Improvement;
            Check(result is not null && result.ShortFourLaneInReferenceRange == inRange &&
                result.ShortFourLaneAtOrAboveUpperReference == upper, $"부록 B.7 {length}km");
        }

        var work = Directory.CreateTempSubdirectory("khcm26-two-lane-improvement-");
        try
        {
            var input = TwoLaneFiles.Read(Path.Combine(folder, "base-0.khcs"));
            Check(TwoLaneAnalysis.Calculate(input).Improvement is null, "기존 KHCS 파일의 개량시설 기본값");
            var project = Path.Combine(work.FullName, "improvement.khcm26");
            var exchange = Path.Combine(work.FullName, "existing.khcs");
            TwoLaneFiles.WriteOfficial(exchange, input);
            var original = File.ReadAllBytes(exchange);
            var alternative = input with { TurnoutApproachSpeed = 81, TurnoutLengthM = 105, ShortFourLaneLengthKm = 2.4m };
            TwoLaneFiles.Write(project, alternative);
            var reopened = TwoLaneFiles.Read(project);
            Check(reopened == alternative, "개량시설 입력의 자체 프로젝트 왕복");
            Check(TwoLaneAnalysis.Calculate(reopened).Improvement is
                { TurnoutMinimumM: 115, TurnoutMeetsMinimum: false, ShortFourLaneInReferenceRange: true }, "개량시설 재계산");
            try
            {
                TwoLaneFiles.WriteOfficial(exchange, alternative);
                throw new InvalidOperationException("제7장 개량시설 입력이 손실되는 KHCS 내보내기를 허용함");
            }
            catch (InvalidDataException) { }
            Check(original.SequenceEqual(File.ReadAllBytes(exchange)), "개량시설 내보내기 제한 시 기존 파일 보존");
        }
        finally { work.Delete(true); }
        Console.WriteLine("제7장 부록 B.6 턴아웃 6개 속도 기준 · B.7 짧은 4차로구간 경계 · 저장·재열기");
    }

    private static void VerifyTruckCurveEstimates()
    {
        var example = TwoLaneExamples.Load(5);
        Near(TwoLaneAnalysis.Calculate(example).Climbing?.InstallationLength, 925, "예제 5의 그림 판독값");
        var input = example with { UseAppendixTruckCurves = true };
        var estimate = TwoLaneAnalysis.Calculate(input).Climbing!;
        Near(estimate.SpeedLoss, 25.5, "그림 7B-1의 7%·1,200m 감속");
        Near(estimate.StartOffset, 333.3333333333333, "40km/h 감속 지점의 구간 내삽");
        Near(estimate.EndOffset, 1212.8333333333333, "그림 7B-2의 평지 회복 지점");
        Near(estimate.InstallationLength, 984.5, "부록 판독 및 양단 테이퍼");
        Check(TwoLaneAnalysis.Calculate(input with { Length = 300, Volume = 1700 }).Climbing is { Review: true, Needed: false },
            "기준속도 이상이면 오르막차로 설치 기준에 해당하지 않음");
        Check(TwoLaneAnalysis.Calculate(input with { Length = 350, Volume = 1700 }).Climbing is { Review: true, Needed: true },
            "기준속도 미만이면 오르막차로 설치 검토");
        Check(TwoLaneAnalysis.Calculate(input with { Volume = 1 }).Climbing is { Review: false, Needed: false, InstallationLength: null },
            "속도가 감소해도 교통량 기준을 먼저 적용");
        foreach (var grade in Enumerable.Range(2, 8))
            Check(TwoLaneAnalysis.Calculate(input with { Slope = grade, Length = 3000 }).Climbing!.Needed == (grade >= 7),
                $"그림 7B-1 {grade}% 경사 곡선의 범위");
        foreach (var unsupported in new[] { input with { Slope = 9.01 },
            input with { DesignSpeed = 20 }, input with { Length = 3000.01 },
            input with { DesignSpeed = 50, Slope = 8, Length = 2950 },
            input with { DesignSpeed = 80, Length = 2000.01 }, input with { DesignSpeed = 70, Length = 1900 },
            input with { TruckDownstreamGrade = -6 }, input with { TruckDownstreamGrade = 10 } })
            RejectCalculation(unsupported, "부록 곡선의 적용 범위");

        var seventy = TwoLaneAnalysis.Calculate(input with { DesignSpeed = 70 }).Climbing!;
        Near(seventy.MinimumSpeed, 50, "70km/h 진입속도에 해당하는 유지속도");
        Near(seventy.StartOffset, 524 - (100 + (74d - 70) / (74 - 65.6) * 100), "그림 7-8에서 진입속도에 해당하는 시작점 보정");
        Near(seventy.EndOffset, 1233.3666666666667, "그림 7B-2의 50km/h 회복 지점");
        var eightyInput = input with { DesignSpeed = 80 };
        var eighty = TwoLaneAnalysis.Calculate(eightyInput).Climbing!;
        Near(eighty.StartOffset, 344, "그림 7-8 80km/h 진입·60km/h 여유속도");
        Near(eighty.InstallationLength, 1015.3666666666667, "80km/h의 평지 회복 및 테이퍼 포함 길이");
        Check(TwoLaneAnalysis.Calculate(eightyInput with { DesignSpeed = 100 }).Climbing == eighty, "설계속도 80km/h 이상의 진입속도 상한");
        Check(TwoLaneAnalysis.Calculate(eightyInput with { Length = 2000 }).Climbing?.Needed == true, "그림 7-8 거리 상한 포함");
        Check(TwoLaneAnalysis.Calculate(input with { DesignSpeed = 65, Slope = 3, Volume = 3000 }).Climbing is
            { Review: true, Needed: null, SpeedLoss: null, StartOffset: null }, "진입속도가 감속곡선의 수렴속도보다 낮으면 설치 판정 보류");
        Check(TwoLaneAnalysis.Calculate(eightyInput with { TruckDownstreamGrade = 4 }).Climbing is
            { Needed: true, MinimumSpeed: 60, StartOffset: not null, EndOffset: null, InstallationLength: null },
            "하류 +4%에서 60km/h 회복 불가");
        Check(TwoLaneAnalysis.Calculate(eightyInput with { TruckDownstreamGrade = 3 }).Climbing is
            { Needed: true, EndOffset: > 1300 }, "하류 +3%에서 60km/h 회복 가능");

        var previousRecovery = input.Length;
        foreach (var grade in Enumerable.Range(-5, 12))
        {
            var recovered = TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = grade }).Climbing!;
            Check(recovered.Needed == true && recovered.EndOffset >= previousRecovery - 1e-9,
                $"그림 7B-2 {grade}% 회복 거리가 평탄하거나 완만한 조건보다 짧아지지 않음");
            previousRecovery = recovered.EndOffset!.Value;
        }
        Near(TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = -5 }).Climbing!.InstallationLength, 979, "하류 -5% 회복과 테이퍼");
        Near(TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = 6 }).Climbing!.InstallationLength, 1161.4166666666667, "하류 +6% 회복과 테이퍼");
        foreach (var grade in Enumerable.Range(7, 3))
        {
            var unavailable = TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = grade }).Climbing!;
            Check(unavailable is { Needed: true, StartOffset: not null, EndOffset: null, InstallationLength: null },
                $"그림 7B-2 {grade}%에서 40km/h 미회복");
        }
        Check(TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = 9, Length = 300, Volume = 1700 }).Climbing is
            { Needed: false, StartOffset: null, EndOffset: null }, "경사 끝에서 기준속도 이상인 경우의 적용 범위");

        var fractional = input with { Slope = 7.5, TruckDownstreamGrade = 2.5 };
        var combined = TwoLaneAnalysis.Calculate(fractional).Climbing!;
        Near(combined.SpeedLoss, 60 - (34.5 + 29) / 2, "7%와 8%의 같은 거리 속도 내삽");
        Near(combined.StartOffset, 200 + (43 - 40) / (43 - 39.75) * 50, "내삽 후 40km/h 감속 위치");
        Near(combined.EndOffset, 1200 + (21.0625 + 23.625) / 2, "2%와 3%에서 모두 판독 가능한 회복 거리 내삽");
        Near(combined.InstallationLength, 1081.1899038461538, "상류·하류 비정수 경사의 오르막차로 길이");
        var fractionalNegative = TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = -4.5 }).Climbing!;
        var negativeFour = TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = -4 }).Climbing!;
        var negativeFive = TwoLaneAnalysis.Calculate(input with { TruckDownstreamGrade = -5 }).Climbing!;
        Near(fractionalNegative.EndOffset, (negativeFour.EndOffset!.Value + negativeFive.EndOffset!.Value) / 2,
            "음수 하류 경사의 두 곡선 선택");
        Check(TwoLaneAnalysis.Calculate(fractional with { TruckDownstreamGrade = 6.5 }).Climbing is
            { Needed: true, StartOffset: not null, EndOffset: null, InstallationLength: null }, "하류 6%·7%의 공통 범위를 벗어나는 40km/h 회복");
        Check(TwoLaneAnalysis.Calculate(eightyInput with { TruckDownstreamGrade = 3.5 }).Climbing?.EndOffset is null,
            "하류 3%·4%의 공통 범위를 벗어나는 60km/h 회복");
        Check(TwoLaneAnalysis.Calculate(fractional with { DesignSpeed = 70 }).Climbing is { Needed: true, EndOffset: > 1200 },
            "상류 비정수 경사에서 그림 7-8을 이동해 계산");

        var fiftyInput = input with { DesignSpeed = 50, Slope = 8 };
        var fifty = TwoLaneAnalysis.Calculate(fiftyInput with { TruckDownstreamGrade = 7 }).Climbing!;
        Near(fifty.MinimumSpeed, 30, "50km/h 진입 시 유지속도");
        Near(fifty.SpeedLoss, 21, "그림 7B-1의 단일 경사 끝 속도");
        Near(fifty.StartOffset, 400 - (50 + (51d - 50) / (51 - 48.5) * 50), "60km/h 미만 진입과 유지속도 지점의 거리 차이");
        Near(fifty.EndOffset, 1214.2857142857142, "그림 7B-2의 하류 +7%에서 30km/h 회복");
        Near(fifty.InstallationLength, 989.2857142857142, "그림 7B-2의 하류 +7% 설치 검토 길이");
        Check(TwoLaneAnalysis.Calculate(fiftyInput with { TruckDownstreamGrade = 8 }).Climbing is
            { Needed: true, StartOffset: not null, EndOffset: null, InstallationLength: null }, "하류 +8%의 30km/h 회복 판독 한계");

        var fortyEightInput = input with { DesignSpeed = 48, Slope = 9 };
        var fortyEight = TwoLaneAnalysis.Calculate(fortyEightInput with { TruckDownstreamGrade = 8 }).Climbing!;
        Near(fortyEight.EndOffset, 1342, "하류 +8%에서는 28km/h 회복 거리 산정");
        Near(fortyEight.InstallationLength, 1342 - (200 + (28.3 - 28) / (28.3 - 25.7) * 50 - (50 + (49d - 48) / (49 - 40.5) * 50)) + 105,
            "하류 +8%의 저속 회복과 테이퍼");
        Near(TwoLaneAnalysis.Calculate(fortyEightInput with { TruckDownstreamGrade = 7.5 }).Climbing!.EndOffset, 1289.5,
            "저속 회복이 가능한 인접 급경사 곡선 보간");
        Check(TwoLaneAnalysis.Calculate(input with { DesignSpeed = 40, Slope = 9 }).Climbing is { Needed: false, StartOffset: null },
            "유지 기준이 감속곡선 수렴 속도보다 낮은 경우");
        Check(TwoLaneAnalysis.Calculate(input with { DesignSpeed = 40, Slope = 4 }).Climbing is { Review: true, Needed: null, SpeedLoss: null },
            "검토 대상이지만 진입속도가 감속곡선 수렴속도보다 낮으면 설치 판정 보류");

        var folder = Directory.CreateTempSubdirectory("khcm26-truck-curve-");
        try
        {
            var native = Path.Combine(folder.FullName, "curves.khcm26");
            var downstream = fractional with { DesignSpeed = 70 };
            TwoLaneFiles.Write(native, downstream);
            var reopened = TwoLaneFiles.Read(native);
            Check(reopened == downstream && TwoLaneAnalysis.Calculate(reopened).Climbing == TwoLaneAnalysis.Calculate(downstream).Climbing,
                "자동 추정 선택·하류 경사·직접 판독값 저장·재열기");
            var official = Path.Combine(folder.FullName, "existing.khcs");
            TwoLaneFiles.WriteOfficial(official, new());
            var existing = File.ReadAllBytes(official);
            try
            {
                TwoLaneFiles.WriteOfficial(official, reopened);
                throw new InvalidOperationException("제7장 KHCS 파일로 하류 경사가 누락되는 내보내기를 허용함");
            }
            catch (InvalidDataException) { }
            Check(File.ReadAllBytes(official).SequenceEqual(existing), "개량시설의 KHCS 내보내기 제한 시 기존 파일 보존");
        }
        finally { folder.Delete(true); }
        Console.WriteLine($"제7장 부록 B.5 추정 · 시점 {estimate.StartOffset:F1}m · 종점 {estimate.EndOffset:F1}m · 길이 {estimate.InstallationLength:F1}m");
        Console.WriteLine("제7장 그림 7B-2 하류 경사 -5~+6% 40km/h 회복 · +7~+9% 미회복 · 저장·재열기");
        Console.WriteLine($"제7장 그림 7-8 진입속도 검증 · 70km/h 시점 {seventy.StartOffset:F1}m · 80km/h 길이 {eighty.InstallationLength:F1}m");
        Console.WriteLine($"제7장 비정수 경사 내삽 · 상류 7.5% · 하류 2.5% · 길이 {combined.InstallationLength:F1}m");
        Console.WriteLine($"제7장 저속 진입 · 50km/h 및 하류 +7% 길이 {fifty.InstallationLength:F1}m · 48km/h 및 하류 +8% 길이 {fortyEight.InstallationLength:F1}m");
    }

    private static void VerifyTruckSpeedProfile()
    {
        var input = TwoLaneExamples.Load(5) with
        {
            TruckSpeedProfile = [new(350, 43), new(450, 37), new(1000, 33), new(1200, 34), new(1240, 46)],
        };
        var result = TwoLaneAnalysis.Calculate(input).Climbing!;
        Near(result.StartOffset, 400, "거리별 표준트럭 자료에서 감속 시점 보간");
        Near(result.EndOffset, 1220, "거리별 표준트럭 자료에서 회복 시점 보간");
        Near(result.InstallationLength, 925, "예제 5와 같은 시점·종점의 테이퍼 포함 길이");
        var repeated = input with { TruckSpeedProfile = [.. input.TruckSpeedProfile, new(1300, 35)] };
        Check(TwoLaneAnalysis.Calculate(repeated).Climbing is
            { Needed: true, MultipleLowSpeedIntervals: true, InstallationLength: null }, "여러 저속 구간을 하나의 설치 길이로 처리하지 않음");
        var noRecovery = input with { TruckSpeedProfile = input.TruckSpeedProfile.Take(4).ToArray() };
        Check(TwoLaneAnalysis.Calculate(noRecovery).Climbing is
            { Needed: true, MultipleLowSpeedIntervals: false, EndOffset: null, InstallationLength: null }, "관측 종료 시점까지 미회복");
        RejectCalculation(input with { TruckSpeedProfile = [new(400, 40)] }, "경사 종점 속도 미확인");
        RejectCalculation(input with { TruckSpeedProfile = [new(400, 40), new(400, 39), new(1200, 35)] }, "중복 거리");
        var temporary = Directory.CreateTempSubdirectory("khcm-truck-profile-");
        try
        {
            var file = Path.Combine(temporary.FullName, "profile.khcm26");
            TwoLaneFiles.Write(file, input);
            var reopened = TwoLaneFiles.Read(file);
            Check(reopened.TruckSpeedProfile!.SequenceEqual(input.TruckSpeedProfile) &&
                TwoLaneAnalysis.Calculate(reopened).Climbing == result, "거리별 속도 프로젝트 저장·재열기");
        }
        finally { temporary.Delete(true); }
        Console.WriteLine("제7장 거리별 표준트럭 속도 · 400~1220m · 설치 검토 925m · 복수 저속 및 미회복 경계");
    }

    private static void VerifyCompositeTruckCurves()
    {
        var single = TwoLaneExamples.Load(5) with { UseAppendixTruckCurves = true };
        foreach (var entry in new[] { 60, 80 })
        {
            var original = single with { DesignSpeed = entry };
            var split = original with { GradeSegments = [new(600, 7), new(600, 7)] };
            var baseline = TwoLaneAnalysis.Calculate(original).Climbing!;
            var result = TwoLaneAnalysis.Calculate(split).Climbing!;
            Near(result.SpeedLoss, baseline.SpeedLoss!.Value, "같은 경사의 분할 전후 종점 속도");
            Near(result.StartOffset, baseline.StartOffset!.Value, "같은 경사의 분할 전후 하락 위치");
            Near(result.EndOffset, baseline.EndOffset!.Value, "같은 경사의 분할 전후 회복 위치");
            Near(result.InstallationLength, baseline.InstallationLength!.Value, "같은 경사의 분할 전후 테이퍼 포함 길이");
        }

        var input = single with { GradeSegments = [new(400, 7), new(800, 8)] };
        var estimate = TwoLaneAnalysis.Calculate(input).Climbing!;
        Check(estimate.SegmentEndSpeeds is { Count: 2 }, "구간 경계 속도");
        Near(estimate.SegmentEndSpeeds![0].Speed, 37.7, "7% 400m 종점 속도");
        Near(estimate.SegmentEndSpeeds![1].Speed, 29, "이어지는 8% 종점 속도");
        Near(estimate.StartOffset, 300 + 50 * (41.4 - 40) / (41.4 - 39.3), "7%의 40km/h 하락 위치");
        Near(estimate.EndOffset, 1200 + (88 - (51 + 13 * (29 - 24) / 6d)), "하류 평지 40km/h 회복");
        Near(estimate.InstallationLength, 997.8333333333334, "복합 상향 경사 테이퍼 포함 길이");

        var first = TwoLaneAnalysis.Calculate(input with { GradeSegments = [new(200, 7), new(200, 8)] }).Climbing!;
        var reverse = TwoLaneAnalysis.Calculate(input with { GradeSegments = [new(200, 8), new(200, 7)] }).Climbing!;
        Near(first.SegmentEndSpeeds![1].Speed, 32 - 1.4 * (13.6363636363636 / 50), "7% 다음 8% 종점");
        Near(reverse.SegmentEndSpeeds![1].Speed, 35.8 - .9 * (59.375 / 100), "8% 다음 7% 종점");

        var flat = input with { GradeSegments = [new(400, 7), new(100, 0)] };
        var internalRecovery = TwoLaneAnalysis.Calculate(flat).Climbing!;
        Near(internalRecovery.EndOffset, 400 + (88 - (74 + 14 * (37.7 - 34) / 6)), "상류 구간 안에서 회복");
        Near(internalRecovery.SegmentEndSpeeds![1].Speed, 60, "그림 범위에서 초기 진입속도까지 회복");
        var fractionalRecovery = TwoLaneAnalysis.Calculate(input with { GradeSegments = [new(400, 7), new(100, 2.5m)] }).Climbing!;
        Near(fractionalRecovery.EndOffset, 400 + (40 - 37.7) * 17 / 6, "인접한 2%·3% 가속곡선 사이의 회복 위치");
        Near(fractionalRecovery.SegmentEndSpeeds![1].Speed, 60, "비정수 경사에서 처음 진입속도까지 회복");
        var repeated = input with { GradeSegments = [new(400, 7), new(40, 0), new(400, 8)] };
        Check(TwoLaneAnalysis.Calculate(repeated).Climbing is { MultipleLowSpeedIntervals: true, InstallationLength: null },
            "복합경사 감속·회복·재감속");

        var unavailable = input with { GradeSegments = [new(800, 8), new(400, 7)] };
        Check(TwoLaneAnalysis.Calculate(unavailable).Climbing is
            { CurveLimitSegment: 2, SegmentEndSpeeds.Count: 1, Needed: null, InstallationLength: null },
            "다음 구간의 가속곡선 범위 밖에서 판정 보류");
        var fallbackInput = unavailable with
        {
            TruckSpeedProfile = [new(350, 43), new(450, 37), new(800, 28), new(1200, 32), new(1250, 42)],
        };
        var fallback = TwoLaneAnalysis.Calculate(fallbackInput).Climbing!;
        Check(fallback is { UsedSpeedProfileFallback: true, CurveLimitSegment: 2, Needed: true }, "판독 범위 밖 속도 자료 적용");
        Near(fallback.StartOffset, 400, "거리별 자료의 40km/h 하락");
        Near(fallback.EndOffset, 1240, "거리별 자료의 40km/h 회복");
        Near(fallback.InstallationLength, 945, "거리별 자료의 테이퍼 포함 길이");
        var downstreamFallback = TwoLaneAnalysis.Calculate(fallbackInput with
        {
            GradeSegments = input.GradeSegments, TruckDownstreamGrade = 10,
        }).Climbing!;
        Check(downstreamFallback is { UsedSpeedProfileFallback: true, CurveLimitSegment: null, Needed: true },
            "하류 자동 곡선의 경사 범위 밖에서 거리별 속도 사용");
        Near(downstreamFallback.InstallationLength, 945, "하류 10% 관측값으로 회복 계산");
        Check(TwoLaneAnalysis.Calculate(fallbackInput with
        {
            GradeSegments = input.GradeSegments,
        }).Climbing is { UsedSpeedProfileFallback: false }, "판독 가능한 자동 곡선 우선");
        Check(TwoLaneAnalysis.Calculate(fallbackInput with
        {
            TruckSpeedProfile = fallbackInput.TruckSpeedProfile.Take(4).ToArray(),
        }).Climbing is { UsedSpeedProfileFallback: true, Needed: true, EndOffset: null, InstallationLength: null }, "거리별 자료가 미회복이면 길이 보류");
        RejectCalculation(fallbackInput with { TruckSpeedProfile = [new(400, 40)] }, "판독 자료는 경사 종점까지 필요");

        var work = Directory.CreateTempSubdirectory("khcm26-composite-truck-");
        try
        {
            var file = Path.Combine(work.FullName, "curve.khcm26");
            var export = Path.Combine(work.FullName, "curve.khcs");
            TwoLaneFiles.Write(file, input);
            var reopened = TwoLaneFiles.Read(file);
            var recalculated = TwoLaneAnalysis.Calculate(reopened).Climbing!;
            Check(reopened.UseAppendixTruckCurves && recalculated.SegmentEndSpeeds!.SequenceEqual(estimate.SegmentEndSpeeds!),
                "복합경사 곡선 선택 저장·재열기");
            TwoLaneFiles.WriteKhcsClimbingOperation(export, reopened);
            var comparison = TwoLaneAnalysis.CalculateBetaComparison(reopened);
            Check(comparison.Climbing is null && comparison.Los == TwoLaneAnalysis.CalculateBetaComparison(TwoLaneFiles.Read(export)).Los,
                "복합경사 곡선 선택과 무관한 KHCS 공통 운영 교환");
            TwoLaneFiles.Write(file, fallbackInput);
            var savedFallback = TwoLaneFiles.Read(file);
            Check(savedFallback.UseAppendixTruckCurves && savedFallback.TruckSpeedProfile!.SequenceEqual(fallbackInput.TruckSpeedProfile!) &&
                TwoLaneAnalysis.Calculate(savedFallback).Climbing is { UsedSpeedProfileFallback: true, InstallationLength: 945 },
                "자동 추정과 거리별 자료를 함께 저장·재열기");
            TwoLaneFiles.WriteKhcsClimbingOperation(export, savedFallback);
            var exported = TwoLaneFiles.Read(export);
            Check(exported.Mode == TwoLaneMode.Operation && exported.TruckSpeedProfile is null && exported.GradeSegments is null &&
                exported.Length == 1200, "거리별 자료와 복합 구간은 자체 프로젝트에 보존");
            Near(TwoLaneAnalysis.CalculateBetaComparison(exported).Capacity, TwoLaneAnalysis.CalculateBetaComparison(savedFallback).Capacity,
                "거리별 자료를 적용한 복합경사의 KHCS 공통 운영 용량");
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제7장 복합경사 곡선 추정 · 400m 속도 {estimate.SegmentEndSpeeds[0].Speed:F1}km/h · 설치 길이 {estimate.InstallationLength:F1}m");
    }

    private static void RejectCalculation(TwoLaneInput input, string label)
    {
        try { TwoLaneAnalysis.Calculate(input); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("제7장 " + label + " 편람 적용 한계");
    }

    private static string[][] Rows(string folder, string file) =>
        File.ReadLines(Path.Combine(folder, file)).Skip(1).Select(line => line.Split(',')).ToArray();
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double? value, double expected, string label) =>
        Check(value.HasValue && Math.Abs(value.Value - expected) <= 1e-8, $"{label}: {value} / {expected}");
    private static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException("제7장 " + label);
    }
}
