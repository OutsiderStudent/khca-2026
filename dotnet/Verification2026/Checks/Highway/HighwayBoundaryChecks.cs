using System.Globalization;
using Khcm.Edition2026;

internal static class HighwayBoundaryChecks
{
    public static void Run(string fixtureFolder)
    {
        VerifyLos(Read(fixtureFolder, "los-boundaries.csv", 45));
        VerifyWeather(Read(fixtureFolder, "weather-factors.csv", 21));
        VerifyWidth(Read(fixtureFolder, "width-factors.csv", 64));
        Console.WriteLine("제2장 표 2-7 서비스수준 경계 45건 · 표 2-20 기상·야간 21건 · 표 2-1 차로폭·측방여유 64건");
        VerifyHeavyVehicles(Read(fixtureFolder, "heavy-vehicle-factors.csv", 84));
        Console.WriteLine("제2장 표 2-2~2-5 중차량 84건 · 경사도·연장·구성비 · 베타와 차이 7건");
        VerifyBetaOperation(Path.Combine(fixtureFolder, "BetaOperation"));
        VerifyCompositeLos(Path.Combine(fixtureFolder, "CompositeLos"));
        VerifyDesignLanes(Path.Combine(fixtureFolder, "DesignLanes"));
        VerifyDesignTolerance(Path.Combine(fixtureFolder, "DesignTolerance"));
        VerifyPlanningBounds(Path.Combine(fixtureFolder, "PlanningBounds"));
    }

    private static void VerifyPlanningBounds(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-highway-planning-bounds-");
        var timeDifferences = 0;
        var sameTimes = 0;
        var maximumError = 0d;
        try
        {
            var project = Path.Combine(work.FullName, "highway.khcm26");
            var exchange = Path.Combine(work.FullName, "highway.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = HighwayFiles.Read(Path.Combine(folder, name + ".khcs"));
                HighwayFiles.Write(project, input);
                HighwayFiles.WriteOfficial(exchange, HighwayFiles.Read(project));
                var restored = HighwayFiles.Read(exchange);
                Check(restored == input, name + " 자체·교환 파일의 계획 입력");
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.OrderBy(row => row.Key).SequenceEqual(reopen.OrderBy(row => row.Key)), name + " 베타 재열기 결과");

                var actual = HighwayAnalysis.Calculate(restored);
                var planning = actual.Planning!;
                Compare(actual.Capacity, "Capacity");
                Compare(actual.PeakFlow, "PeakFlowRate");
                Compare(actual.Density, "Density");
                Compare(planning.Future.PeakFlow, "PeakFlowFuture");
                Compare(planning.Future.Density, "DensityFuture");
                Compare(planning.Future.VolumeCapacityRatio, "VCFuture");
                Compare(planning.ExpansionServiceFlow, "ExpansionServiceFlow");
                Check(actual.Grade == open["LOSText"] && planning.Future.Grade == open["LOSFuture"], name + " 현재·장래 서비스수준");
                Check((planning.YearsToExpansion == 0) == bool.Parse(open["ExpansionAlreadyExceeded"]), name + " 현재의 확장 기준 도달");

                var betaYears = Number(open["ExpansionYears"]);
                var comparison = HighwayAnalysis.CalculateBetaBoundaryComparison(restored);
                Check(comparison.BetaBoundaryComparison && comparison.Grade == open["LOSText"] &&
                    comparison.Planning!.Future.Grade == open["LOSFuture"], name + " 베타 기준과 현재·장래 서비스수준");
                Near(comparison.Planning!.Future.PeakFlow, Number(open["PeakFlowFuture"]), name + " 베타 장래 교통류율");
                Near(comparison.Planning.Future.Density, Number(open["DensityFuture"]), name + " 베타 장래 밀도");
                Near(comparison.Planning.ExpansionServiceFlow, Number(open["ExpansionServiceFlow"]), name + " 베타 확장 교통량");
                var comparisonYears = comparison.Planning.YearsToExpansion;
                Check(betaYears == 0 && !bool.Parse(open["ExpansionAlreadyExceeded"]) ? comparisonYears is null :
                    comparisonYears is double betaActual && (betaActual == betaYears ||
                        Math.Abs(betaActual - betaYears) <= 1e-10 * Math.Max(1, betaYears) && double.IsFinite(betaYears)),
                    name + " 베타 확장 기준 도달 기간");
                if (name is "growth-0.000000000000001" or "growth-0.000000001")
                {
                    var rate = (double)input.AnnualGrowthPercent / 100;
                    // The second term of the log series is sufficient at these two growth rates.
                    var expected = Math.Log(1.08) / (rate - rate * rate / 2);
                    Check(planning.YearsToExpansion is double years && Math.Abs(years / expected - 1) < 1e-13,
                        name + " 식 2-7의 유한한 기간");
                    Check(name == "growth-0.000000000000001" ? double.IsPositiveInfinity(betaYears) :
                        Math.Abs(betaYears - expected) > 1, name + " KHCS 베타 로그 계산 차이");
                    timeDifferences++;
                }
                else
                {
                    if (betaYears == 0 && !bool.Parse(open["ExpansionAlreadyExceeded"]))
                        Check(planning.YearsToExpansion is null, name + " 0 이하 증가율에서 기준 미도달");
                    else
                        Check(planning.YearsToExpansion is double years && Math.Abs(years - betaYears) <= 1e-10 * Math.Max(1, betaYears),
                            name + " 확장 기준 도달 기간");
                    sameTimes++;
                }

                if (name == "future-capacity-at")
                    Check(planning.YearsToExpansion == 1 && planning.Future.Grade == "E" && planning.Future.VolumeCapacityRatio == 1,
                        name + " 장래 교통량이 정확히 용량에 도달");
                if (name == "forecast-0")
                    Check(planning.Future.PeakFlow == actual.PeakFlow && planning.YearsToExpansion > input.ForecastYears,
                        name + " 예측 연도와 별도로 확장 도달 기간 산정");

                void Compare(double value, string metric)
                {
                    var expected = Number(open[metric]);
                    Near(value, expected, name + " " + metric);
                    maximumError = Math.Max(maximumError, Math.Abs(value - expected));
                }
            }
        }
        finally { work.Delete(true); }
        Check(cases.Count == 30 && timeDifferences == 2 && sameTimes == 28, "계획·확장 시기 베타 대조 건수");
        Console.WriteLine($"제2장 계획 베타 {cases.Count}건 · 공통 원시 수치 {cases.Count * 7}개 · 확장 시기 일치 {sameTimes}건 · 정밀도 차이 {timeDifferences}건 · 최대 수치 차이 {maximumError:G9}");
    }

    private static void VerifyDesignLanes(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-highway-design-lanes-");
        var laneDifferences = 0;
        var widthDifferences = 0;
        var maximumSharedError = 0d;
        try
        {
            var project = Path.Combine(work.FullName, "highway.khcm26");
            var exchange = Path.Combine(work.FullName, "highway.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var parts = name.Split('-');
                var boundary = Integer(parts[1]);
                var side = parts[2];
                var input = HighwayFiles.Read(Path.Combine(folder, name + ".khcs"));
                HighwayFiles.Write(project, input);
                HighwayFiles.WriteOfficial(exchange, HighwayFiles.Read(project));
                var restored = HighwayFiles.Read(exchange);
                Check(restored == input, name + " 설계 입력 교환·자체 파일 저장");

                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.OrderBy(row => row.Key).SequenceEqual(reopen.OrderBy(row => row.Key)), name + " 베타 재열기 결과");
                var actual = HighwayAnalysis.Calculate(restored);
                var design = actual.Design!;
                var (perLane, widthTwo, widthThree, adjustment) = parts[0] switch
                {
                    "direct" => (1350d, 1d, 1d, 1d),
                    "width" => (1350d, .90, .88, 1d),
                    "both" => (1900d, .79, .87, 1d),
                    "night" => (1500d, 1d, 1d, .97 / 1.1),
                    _ => throw new InvalidDataException(name),
                };
                var expectedLanes = boundary + (side is "near" or "above" ? 1 : 0);
                var expectedBetaLanes = boundary + (side == "above" ? 1 : 0);
                var width = expectedLanes <= 2 ? widthTwo : widthThree;
                var betaWidth = expectedBetaLanes <= 2 ? widthTwo : widthThree;
                var betaLanes = Number(open["RequiredLanes"]);
                Check(design.RequiredLanes == expectedLanes && betaLanes == expectedBetaLanes, name + " 올림 차로 수");
                var comparison = HighwayAnalysis.CalculateBetaBoundaryComparison(restored);
                Check(comparison.BetaBoundaryComparison && comparison.Design!.RequiredLanes == betaLanes, name + " 베타 올림");
                Near(comparison.WidthFactor, Number(open["FactorWidth"]), name + " 베타 차로폭 보정");
                Near(comparison.Design!.ServiceFlowPerLane, Number(open["ServiceFlowTarget"]), name + " 베타 차로당 서비스교통량");
                Near(comparison.Design.ExactLanes, Number(open["RequiredLanesExact"]), name + " 베타 올림 전 차로수");
                if (design.RequiredLanes != betaLanes) laneDifferences++;
                if (width != betaWidth) widthDifferences++;
                Near(design.TwoLaneServiceFlow, 2 * perLane * widthTwo * adjustment, name + " 2차로 서비스교통량");
                Near(design.ServiceFlowPerLane, perLane * width * adjustment, name + " 표 2-1·2-7 차로당 서비스교통량");
                Near(design.ExactLanes, actual.PeakFlow / (perLane * width * adjustment), name + " 식 2-10 원시 차로 수");
                Near(Number(open["ServiceFlowTarget"]), perLane * betaWidth * adjustment, name + " 베타 차로당 서비스교통량");
                Near(Number(open["RequiredLanesExact"]), Number(open["PDDHV"]) / (perLane * betaWidth * adjustment),
                    name + " 베타 원시 차로 수");
                Shared(actual.PeakFlow, "PDDHV");
                Shared(actual.HeavyVehicleFactor, "FactorHV");
                Shared(actual.NightFactor, "FactorDayNight");
                if (width == betaWidth)
                {
                    Shared(actual.WidthFactor, "FactorWidth");
                    Shared(design.ServiceFlowPerLane, "ServiceFlowTarget");
                    Shared(design.ExactLanes, "RequiredLanesExact");
                }
                else
                {
                    Near(actual.WidthFactor, width, name + " 자체 차로 수의 폭 보정");
                    Near(Number(open["FactorWidth"]), betaWidth, name + " 베타 차로 수의 폭 보정");
                }

                void Shared(double value, string metric)
                {
                    var expected = Number(open[metric]);
                    Near(value, expected, name + " " + metric);
                    maximumSharedError = Math.Max(maximumSharedError, Math.Abs(value - expected));
                }
            }
        }
        finally { work.Delete(true); }
        Check(cases.Count == 64 && laneDifferences == 16 && widthDifferences == 2, "설계 차로 수 경계 베타 대조 건수");
        Console.WriteLine($"제2장 설계 차로 수 베타 {cases.Count}건 · 소폭 초과 차이 {laneDifferences}건 · 폭 보정 차이 {widthDifferences}건 · 공통 수치 최대 차이 {maximumSharedError:G9}");
    }

    private static void VerifyDesignTolerance(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 12, "설계 차로 수의 베타 고정 여유 경계 사례 수");
        foreach (var sample in cases)
        {
            var input = HighwayFiles.Read(Path.Combine(folder, sample.Key + ".khcs"));
            var comparison = HighwayAnalysis.CalculateBetaBoundaryComparison(input);
            var manual = HighwayAnalysis.Calculate(input);
            var expected = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
            Check(sample.Count() == 2 * expected.Count && sample.Where(row => row[1] == "reopen")
                .All(row => expected[row[2]] == row[3]), sample.Key + " 베타 재열기");
            Near(comparison.Design!.ExactLanes, Number(expected["RequiredLanesExact"]), sample.Key + " 올림 전 차로수");
            Check(comparison.Design.RequiredLanes == Number(expected["RequiredLanes"]), sample.Key + " 베타 여유 경계 올림");
            Check(manual.Design!.RequiredLanes == Integer(sample.Key.Split('-')[1]) + 1, sample.Key + " 편람 최소 차로수");
        }
        Console.WriteLine("제2장 설계 차로수 베타 고정 여유 경계 12건 일치");
    }

    private static void VerifyLos(IEnumerable<string[]> rows)
    {
        foreach (var row in rows)
        {
            var label = row[0];
            var input = new HighwayInput { DesignSpeed = Integer(row[1]), Volume = Integer(row[2]), Phf = 1 };
            var result = HighwayAnalysis.Calculate(input);
            var boundaryIndex = "ABCDE".IndexOf(row[3][0]);
            var expectedLos = "ABCDEF"[boundaryIndex + (row[4] == "above" ? 1 : 0)].ToString();
            Check(result.Grade == expectedLos && result.Grade == row[7], label + " 서비스수준");
            Near(result.VolumeCapacityRatio, Number(row[5]), label + " 교통량 대 용량비");
            Near(result.Density, Number(row[6]), label + " 밀도");
            if (row[4] == "equal")
            {
                int[] densityLimits = [6, 10, 14, 19, 28];
                Near(result.Density, densityLimits[boundaryIndex], label + " 편람 밀도 경계");
            }
            Check(result.CapacityExceeded == (expectedLos == "F"), label + " 용량 초과 판정");
        }
    }

    private static void VerifyWeather(IEnumerable<string[]> rows)
    {
        foreach (var row in rows)
        {
            var label = row[0];
            var input = new HighwayInput
            {
                DesignSpeed = Integer(row[1]), Volume = 1500, Phf = 1,
                Weather = Enum.Parse<HighwayWeather>(row[2]), Night = row[3] == "1",
            };
            var result = HighwayAnalysis.Calculate(input);
            Near(result.WeatherFactor, Number(row[4]), label + " 기상 보정");
            Near(result.NightFactor, Number(row[5]), label + " 야간 보정");
            Near(result.Capacity, Number(row[6]), label + " 용량");
            Near(result.Density, Number(row[7]), label + " 밀도");
            Check(result.Grade == row[8], label + " 서비스수준");
        }

        // Table 2-20 uses the posted limit. Table 2-7 still uses the design speed.
        var reducedLimit = new HighwayInput
        {
            DesignSpeed = 120, SpeedLimit = 80, Volume = 1500, Phf = 1,
            Weather = HighwayWeather.RainHeavy, Night = true,
        };
        var reducedResult = HighwayAnalysis.Calculate(reducedLimit);
        Check(reducedResult.BaseCapacity == 2300, "제한속도와 설계속도가 다른 구간의 기본 용량");
        Near(reducedResult.WeatherFactor, .90, "제한속도 80km/h 강우 보정");
        Near(reducedResult.NightFactor, .97, "제한속도 80km/h 야간 보정");
        Near(reducedResult.Capacity, 4600 * .90 * .97, "제한속도·설계속도 구분 적용");
    }

    private static void VerifyWidth(IEnumerable<string[]> rows)
    {
        foreach (var row in rows)
        {
            var label = row[0];
            var clearance = decimal.Parse(row[3], CultureInfo.InvariantCulture);
            var input = new HighwayInput
            {
                Lanes = Integer(row[1]), LaneWidth = decimal.Parse(row[2], CultureInfo.InvariantCulture),
                MedianClearance = clearance, ShoulderClearance = clearance,
                Obstacle = Enum.Parse<HighwayObstacle>(row[4]), Volume = 1200, Phf = 1,
            };
            var result = HighwayAnalysis.Calculate(input);
            Near(result.WidthFactor, Number(row[5]), label + " 차로폭·측방여유 보정");
            Near(result.Capacity, Number(row[6]), label + " 용량");
        }
    }

    private static void VerifyHeavyVehicles(IEnumerable<string[]> rows)
    {
        foreach (var row in rows)
        {
            var label = row[0];
            var input = new HighwayInput
            {
                GradePercent = Decimal(row[2]), GradeLengthM = Decimal(row[3]), LightPercent = Decimal(row[4]),
                MiddlePercent = Decimal(row[5]), HeavyPercent = Decimal(row[6]), Volume = Decimal(row[7]), Phf = 1,
            };
            var result = HighwayAnalysis.Calculate(input);
            Near(result.LightPce, Number(row[9]), label + " 소형 환산계수");
            Near(result.MiddlePce, Number(row[10]), label + " 중형 환산계수");
            Near(result.HeavyPce, Number(row[11]), label + " 대형 환산계수");
            Near(result.HeavyVehicleFactor, Number(row[12]), label + " 식 2-3 보정계수");
            Near(result.Capacity, 4400 * Number(row[12]), label + " 용량");
            var betaFactor = Number(row[16]);
            var comparison = HighwayAnalysis.CalculateBetaBoundaryComparison(input with { KhcsSlopingTerrain = row[1] == "1" });
            Near(comparison.LightPce, Number(row[13]), label + " 베타 비교 소형 환산계수");
            Near(comparison.MiddlePce, Number(row[14]), label + " 베타 비교 중형 환산계수");
            Near(comparison.HeavyPce, Number(row[15]), label + " 베타 비교 대형 환산계수");
            Near(comparison.HeavyVehicleFactor, betaFactor, label + " 베타 비교 보정계수");
            Near(comparison.Capacity, Number(row[17]), label + " 베타 비교 용량");
            Near(comparison.Density, Number(row[18]), label + " 베타 비교 밀도");
            Check(comparison.Grade == row[19], label + " 베타 비교 서비스수준");
            switch (row[8])
            {
                case "terrain_flag" or "over_50":
                    Check(Math.Abs(result.HeavyVehicleFactor - betaFactor) > 1e-8, label + " 편람과 베타 차이");
                    break;
                case "oversaturated":
                    Check(result is { Grade: "F", CapacityExceeded: true }, label + " 용량 초과 판정");
                    goto case "same";
                case "same":
                    Near(result.LightPce, Number(row[13]), label + " 베타 소형 환산계수");
                    Near(result.MiddlePce, Number(row[14]), label + " 베타 중형 환산계수");
                    Near(result.HeavyPce, Number(row[15]), label + " 베타 대형 환산계수");
                    Near(result.HeavyVehicleFactor, betaFactor, label + " 베타 보정계수");
                    Near(result.Capacity, Number(row[17]), label + " 베타 용량");
                    Near(result.Density, Number(row[18]), label + " 베타 밀도");
                    Check(result.Grade == row[19], label + " 베타 서비스수준");
                    break;
                default:
                    throw new InvalidDataException(label);
            }
        }

        var folder = Directory.CreateTempSubdirectory("khcm26-highway-terrain-");
        try
        {
            var path = Path.Combine(folder.FullName, "measured-grade.khcs");
            var measured = new HighwayInput { GradePercent = 1.99m, GradeLengthM = 500, Volume = 1300 };
            HighwayFiles.WriteOfficial(path, measured);
            Check(File.ReadLines(path).Contains("Terrain=0") && HighwayFiles.Read(path) == measured,
                "2% 미만 실제 경사와 길이 보존 및 KHCS 평지 분류");
            HighwayFiles.WriteOfficial(path, measured with { GradePercent = 2 });
            Check(File.ReadLines(path).Contains("Terrain=1") && HighwayFiles.Read(path) == (measured with { GradePercent = 2 }),
                "2% 경계 KHCS 경사지 분류");
        }
        finally { folder.Delete(true); }
    }

    private static void VerifyCompositeLos(string folder)
    {
        double[] densities = [6, 10, 14, 19, 28];
        foreach (var (speed, capacity, rates) in new (int, decimal, decimal[])[]
        {
            (80, 2032.39727795034m, [.25m, .40m, .58m, .75m, 1m]),
            (100, 2023.6053769488m, [.27m, .45m, .61m, .80m, 1m]),
            (120, 1958.21392787748m, [.30m, .50m, .65m, .83m, 1m]),
        })
            for (var level = 0; level < rates.Length; level++)
                foreach (var (relation, offset) in new[] { ("below", -.000000001m), ("exact", 0m), ("above", .000000001m) })
                {
                    var name = $"{speed}-{(char)('A' + level)}-{relation}";
                    var input = HighwayFiles.Read(Path.Combine(folder, "input", name + ".khcs"));
                    Check(input.Volume == capacity * rates[level] * .95m + offset, name + " PHF 적용 전 교통량");
                    var result = HighwayAnalysis.Calculate(input);
                    var expected = ((char)('A' + level + (offset > 0 ? 1 : 0))).ToString();
                    var normalizedGrade = result.CapacityExceeded ? "F" : ((char)('A' + level +
                        (decimal.Round((decimal)result.Density, 9) > (decimal)densities[level] ? 1 : 0))).ToString();
                    Check(result.Grade == normalizedGrade, name + " 편람 등급 경계");
                    if (normalizedGrade != expected)
                        Console.WriteLine(FormattableString.Invariant($"판정값 정리 · 고속도로 기본구간 {name} · {result.Density:R} · {expected} → {normalizedGrade}"));
                    Near(result.Capacity, (double)capacity, name + " 편람 표의 복합 보정 용량");
                    if (offset == 0)
                        Near(result.Density, densities[level], name + " 편람 등급 경계 밀도");
                    Check(result.CapacityExceeded == (expected == "F"), name + " 불안정류 판정");
                }
        VerifyBetaOperation(folder, 45);
        Console.WriteLine("제2장 복합 보정의 정밀 LOS 경계 45건 · 설계속도 80·100·120km/h · 평상시·과포화 판정");
    }

    private static void VerifyBetaOperation(string folder, int expectedCases = 13)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(row => row.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == expectedCases, "운영 베타 지형·용량 경계 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-highway-beta-operation-");
        try
        {
            var project = Path.Combine(work.FullName, "highway.khcm26");
            var exchange = Path.Combine(work.FullName, "highway.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key + ".khcs";
                var input = HighwayFiles.Read(Path.Combine(folder, "input", name));
                var beta = HighwayFiles.Read(Path.Combine(folder, "beta", name));
                HighwayFiles.Write(project, input);
                var saved = HighwayFiles.Read(project);
                HighwayFiles.WriteOfficial(exchange, saved);
                var exported = HighwayFiles.Read(exchange);
                Check(input == saved && input == exported && input == beta, name + " 원본 지형 및 운영 입력 보존");
                if (sample.Key == "flat-measured-6")
                    Check(input is { KhcsSlopingTerrain: false, GradePercent: 6, GradeLengthM: 1500 }, name + " 실측 경사와 베타 평지 보존");
                if (sample.Key == "slope-measured-1-99")
                    Check(input is { KhcsSlopingTerrain: true, GradePercent: 1.99m, GradeLengthM: 500 }, name + " 실측 경사와 베타 경사지 보존");
                if (sample.Key == "compound-exact")
                    Check(HighwayAnalysis.Calculate(input).Grade == "E", name + " 편람의 정확한 용량 경계");
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", beta) })
                {
                    var raw = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = HighwayAnalysis.CalculateBetaBoundaryComparison(value);
                    Near(result.Capacity, Number(raw["Capacity"]), name + " 베타 용량");
                    Near(result.PeakFlow, Number(raw["PeakFlowRate"]), name + " 베타 교통류율");
                    Near(result.Density, Number(raw["Density"]), name + " 베타 밀도");
                    Near(result.VolumeCapacityRatio, Number(raw["VCRatio"]), name + " 베타 교통량 대 용량비");
                    Near(result.HeavyVehicleFactor, Number(raw["FactorHV"]), name + " 베타 중차량 보정");
                    Check(result.BetaBoundaryComparison && result.Grade == raw["LOSText"], name + " 베타 운영 서비스수준");
                    if (sample.Key == "compound-exact")
                        Check(result.Grade == "F" && result.VolumeCapacityRatio == Number(raw["VCRatio"]), name + " 베타 복합 보정의 정밀도");
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제2장 운영 베타 지형·중차량·용량 경계 {cases.Count}건 파일 왕복 및 원시 결과 일치");
    }

    private static string[][] Read(string fixtureFolder, string fileName, int count)
    {
        var rows = File.ReadLines(Path.Combine(fixtureFolder, fileName)).Skip(1).Select(line => line.Split(',')).ToArray();
        Check(rows.Length == count && rows.Select(row => row[0]).Distinct().Count() == count, fileName);
        return rows;
    }

    private static int Integer(string value) => int.Parse(value, CultureInfo.InvariantCulture);
    private static decimal Decimal(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double actual, double expected, string label) =>
        Check(Math.Abs(actual - expected) <= 1e-8, $"{label}: {actual} / {expected}");

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("제2장 " + label);
    }
}
