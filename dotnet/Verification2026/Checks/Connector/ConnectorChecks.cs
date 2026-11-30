using System.Globalization;
using Khcm.Edition2026;

internal static class ConnectorChecks
{
    public static void Run(string fixtureFolder)
    {
        var cases = File.ReadLines(Path.Combine(fixtureFolder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).ToDictionary(row => row[0]);
        Check(cases.Count == 30, "베타 파일 대조 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm26-connector-beta-");
        try
        {
            foreach (var (name, row) in cases)
            {
                var input = ConnectorFiles.Read(Path.Combine(fixtureFolder, name + ".khcs"));
                var actual = ConnectorAnalysis.Calculate(input);
                Near(actual.Checks[0].Capacity, Number(row[5]), name + " 본선 용량");
                Check(actual.Los == row[3], name + " 서비스수준");
                Near(actual.Design?.RecommendedLength ?? 0, Number(row[4]), name + " 설계 길이");
                var expected = row[1] switch
                {
                    "manual_distance" => cases[name["legacy-".Length..]],
                    "manual_slope" => cases["slope-below-2-flat"],
                    _ => row,
                };
                var adjustment = row[1] == "manual_3_10" ? .0000003 * actual.Main.Peak : 0;
                Near(actual.InfluenceRatio, Number(expected[6]) + adjustment, name + " 영향권 비율");
                Near(actual.Density, Number(expected[2]) + .00589 * (actual.Main.Peak - actual.Ramp.Peak) * adjustment,
                    name + " 영향권 밀도");
                var exchange = Path.Combine(work.FullName, name + ".khcs");
                ConnectorFiles.WriteOfficial(exchange, input);
                var roundTrip = ConnectorFiles.Read(exchange);
                Check(roundTrip == input, name + " KHCS 원본 지정 및 입력값 보존");
                var project = Path.ChangeExtension(exchange, ".khcm26");
                ConnectorFiles.Write(project, input);
                Check(ConnectorFiles.Read(project) == input, name + " 자체 프로젝트 원본 입력 보존");
                if (name.StartsWith("slope-below-2-", StringComparison.Ordinal))
                    Check(File.ReadLines(exchange).Contains($"Terrain={(input.KhcsSlopingTerrain == true ? 1 : 0)}") &&
                        roundTrip is { Slope: 1.99m, SlopeLength: 500 }, name + " 2% 미만 실측값과 지형 지정");
            }
        }
        finally { work.Delete(true); }
        VerifyTwoLaneRamps();
        VerifyGrades();
        VerifyFiveLaneMainline();
        VerifyLeftSide();
        VerifyLaneChanges();
        VerifyMajorJunctions();
        VerifyMajorBetaFormat(Path.Combine(fixtureFolder, "MajorComposite"));
        VerifyFourLaneDiverge(Path.Combine(fixtureFolder, "FourLaneDiverge"));
        VerifyStandardBeta(Path.Combine(fixtureFolder, "StandardBeta"));
        Console.WriteLine("제3장 KHCS 베타 30건 파일 왕복 · 25건 수치 일치 · 편람과 차이 5건 · 부록 B.1 합류·분류 6조합");
    }

    private static void VerifyStandardBeta(string folder)
    {
        static void Reject(Action action, string message)
        {
            try { action(); }
            catch (InvalidDataException error) when (error.Message.Contains(message, StringComparison.Ordinal)) { return; }
            throw new InvalidOperationException("제3장 예상한 검증 오류: " + message);
        }
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 40, "일반 우측 연결로 베타 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-connector-standard-beta-");
        try
        {
            var project = Path.Combine(work.FullName, "connector.khcm26");
            var exchange = Path.Combine(work.FullName, "connector.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key + ".khcs";
                var input = ConnectorFiles.Read(Path.Combine(folder, "input", name));
                var beta = ConnectorFiles.Read(Path.Combine(folder, "beta", name));
                ConnectorFiles.Write(project, input);
                var restored = ConnectorFiles.Read(project);
                ConnectorFiles.WriteOfficial(exchange, restored);
                var exported = ConnectorFiles.Read(exchange);
                Check(input == beta && input == restored && input == exported, name + " 연속 지정·지형·교통량 보존");
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", beta) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = ConnectorAnalysis.CalculateBetaComparison(value);
                    var merge = input.Type == ConnectorType.Merge;
                    var influence = result.Checks[^2];
                    Check(result.IsBetaComparison && result.Los == expected["LOS"], name + " 베타 서비스수준");
                    Metric(result.Density ?? 0, "Density");
                    Metric(result.InfluenceRatio, "InfluenceRatio");
                    Metric(influence.Flow, "InfluenceVolume");
                    Metric(influence.Capacity, "InfluenceCapacity");
                    Metric(result.Main.Peak, "PeakMain");
                    Metric(result.Ramp.Peak, "PeakRamp");
                    Metric(result.Adjacent?.Peak ?? 0, "PeakAdjacent");
                    Metric(result.Main.HeavyVehicleFactor, "FhvMain");
                    Metric(result.Ramp.HeavyVehicleFactor, "FhvRamp");
                    Metric(result.Adjacent?.HeavyVehicleFactor ?? 1, "FhvAdjacent");
                    Metric(result.Main.Peak, "VfUpstream");
                    Metric(merge ? result.Checks[0].Flow : result.Checks[1].Flow, "VfDownstream");
                    Metric(result.Checks[0].Capacity, "MainCapacity");
                    Metric(result.Checks[^1].Capacity, "RampCapacity");
                    Metric(result.Design?.MinimumLength ?? 0, "DesignMinLength");
                    Metric(input.Mode == HighwayMode.Design && result.Los != "F" ? result.EffectiveLength : 0, "DesignLength");
                    Check((result.Design?.RecommendedLength is not null) == bool.Parse(expected["DesignFound"]), name + " 베타 설계 가능 여부");
                    Check(influence.Pass == bool.Parse(expected["InfluenceOk"]) &&
                        result.Checks[0].Pass == bool.Parse(expected["MainOk"]) &&
                        (merge || result.Checks[1].Pass) == bool.Parse(expected["MainDownOk"]) &&
                        result.Checks[^1].Pass == bool.Parse(expected["RampOk"]), name + " 베타 용량 충족 여부");

                    void Metric(double actual, string key) => Near(actual, Number(expected[key]), $"{name} {stage} {key}");
                }
                if (sample.Key == "matrix-0-1-3-1")
                    Check(ConnectorAnalysis.Calculate(input).Adjacent is null && ConnectorAnalysis.CalculateBetaComparison(input).Adjacent is not null,
                        name + " 500m 초과 편람과 베타 분류");
                if (sample.Key == "diverge-inconsistent-flow")
                    Reject(() => ConnectorAnalysis.Calculate(input), "분류 연결로 교통량");
            }
            var invalid = ConnectorFiles.Read(Path.Combine(folder, "input", "slope-zero-length.khcs"));
            Reject(() => ConnectorAnalysis.CalculateBetaComparison(invalid), "경사구간 길이");
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제3장 일반 우측 합류·분류 베타 파일 교환 {cases.Count}건 · 원시 결과 일치");
    }

    private static void VerifyFourLaneDiverge(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm26-connector-four-lane-");
        var maximumError = 0d;
        var metricCount = 0;
        try
        {
            var project = Path.Combine(work.FullName, "connector.khcm26");
            var exchange = Path.Combine(work.FullName, "connector.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var input = ConnectorFiles.Read(Path.Combine(folder, name + ".khcs"));
                ConnectorFiles.Write(project, input);
                ConnectorFiles.WriteOfficial(exchange, ConnectorFiles.Read(project));
                var reopened = ConnectorFiles.Read(exchange);
                Check(reopened == input, name + " 교환 파일·자체 프로젝트 입력 보존");
                var beta = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var savedBeta = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(beta.OrderBy(row => row.Key).SequenceEqual(savedBeta.OrderBy(row => row.Key)), name + " 베타 재열기 결과");
                var actual = ConnectorAnalysis.CalculateBetaComparison(reopened);
                Check(actual.IsBetaComparison && actual.Los == beta["LOS"], name + " 베타 결과 서비스수준");
                Check(actual.Density.HasValue == (actual.Los != "F"), name + " 용량 초과 시 밀도 보류");
                Flag(actual.Design?.RecommendedLength is not null, "DesignFound");
                Value(actual.Design?.MinimumLength ?? 0, "DesignMinLength");
                Value(input.Mode == HighwayMode.Design && actual.Los != "F" ? actual.EffectiveLength : 0, "DesignLength");
                Value(actual.Density ?? 0, "Density");
                Value(actual.Main.Peak, "PeakMain");
                Value(actual.Ramp.Peak, "PeakRamp");
                Value(actual.Adjacent?.Peak ?? 0, "PeakAdjacent");
                Value(actual.Main.HeavyVehicleFactor, "FhvMain");
                Value(actual.Ramp.HeavyVehicleFactor, "FhvRamp");
                // KHCS reports the neutral factor when the adjacent ramp is inactive.
                Value(actual.Adjacent?.HeavyVehicleFactor ?? 1, "FhvAdjacent");
                Value(actual.InfluenceRatio, "InfluenceRatio");
                Value(actual.OuterLaneFlow, "InfluenceVolume");
                Value(actual.Checks[0].Flow, "VfUpstream");
                Value(actual.Checks[1].Flow, "VfDownstream");
                Value(actual.Checks[0].Capacity, "MainCapacity");
                Value(actual.Checks[2].Capacity, "InfluenceCapacity");
                Value(actual.Checks[3].Capacity, "RampCapacity");
                Flag(actual.Checks[0].Pass, "MainOk");
                Flag(actual.Checks[1].Pass, "MainDownOk");
                Flag(actual.Checks[2].Pass, "InfluenceOk");
                Flag(actual.Checks[3].Pass, "RampOk");

                var manual = ConnectorAnalysis.Calculate(reopened);
                if (name.StartsWith("los-", StringComparison.Ordinal) && name.Contains("-cross-", StringComparison.Ordinal))
                {
                    var expected = name[4];
                    Check(actual.Los == expected.ToString() && manual.Los == ((char)(expected + 1)).ToString(),
                        name + " 식 3-10 계수에 따른 등급 차이");
                }
                if (name == "influence-over")
                    Check(manual.Los == "F" && actual.Los == "E", name + " 영향권 용량 경계 차이");
                if (name == "design-c")
                    Check(manual.Design == new ConnectorDesignResult(86, 100) && actual.Design == new ConnectorDesignResult(75, 100),
                        name + " 목표 C의 최소 설계 길이 차이");
                if (name == "design-d")
                    Check(manual.Design == new ConnectorDesignResult(120, 150) && actual.Design == new ConnectorDesignResult(94, 100),
                        name + " 목표 D의 최소·권장 길이 차이");
                if (name == "negative-density")
                    Check(manual.Density == 0 && actual.Density < 0, name + " 음수 밀도 처리 차이");
                if (name == "example-4")
                    Check(!ConnectorAnalysis.CanCompareWithBeta(input with { RampLanes = 2 }) &&
                        !ConnectorAnalysis.CanCompareWithBeta(input with { Side = ConnectorSide.Left }),
                        "베타에서 지원하는 분류부 형상");

                void Flag(bool value, string metric)
                {
                    Check(value == bool.Parse(beta[metric]), name + " " + metric);
                    metricCount++;
                }

                void Value(double value, string metric)
                {
                    var expected = Number(beta[metric]);
                    Near(value, expected, name + " " + metric);
                    maximumError = Math.Max(maximumError, Math.Abs(value - expected));
                    metricCount++;
                }
            }
        }
        finally { work.Delete(true); }
        Check(cases.Count == 39 && metricCount == 819, "4차로 분류부 대조 건수");
        Console.WriteLine($"제3장 4차로 분류부 KHCS 베타 {cases.Count}건 · 수치·용량·설계 검사 {metricCount}개 · LOS {cases.Count}개 · 최대 수치 차이 {maximumError:G9}");
    }

    private static void VerifyGrades()
    {
        var input = new ConnectorInput
        {
            Phf = .95m, Slope = 3, SlopeLength = 1000, HasAdjacentRamp = true, Distance = 300,
            Main = new(2700, 20) { Grade = new(2, 500) },
            Ramp = new(500, 20) { Grade = new(4, 1000) },
            Adjacent = new(600, 20),
        };
        // Coefficients for the three selected rows of Table 2-4 (percentage on a 0–100 scale).
        static double Factor(double a, double b) => 1 / (1 + .2 * (a * Math.Log(20) + b - 1));
        var mainFactor = Factor(-.029, 1.6715);
        var rampFactor = Factor(-.411, 3.7983);
        var adjacentFactor = Factor(-.325, 2.9044);
        var main = 2700 / (.95 * mainFactor);
        var ramp = 500 / (.95 * rampFactor);
        var adjacent = 600 / (.95 * adjacentFactor);
        var result = ConnectorAnalysis.Calculate(input);
        Near(result.Main.HeavyVehicleFactor, mainFactor, "본선 개별 경사 보정");
        Near(result.Ramp.HeavyVehicleFactor, rampFactor, "연결로 개별 경사 보정");
        Near(result.Adjacent?.HeavyVehicleFactor, adjacentFactor, "인접 연결로 공통 경사 보정");
        Near(result.Main.Peak, main, "본선 교통류 환산");
        Near(result.Ramp.Peak, ramp, "연결로 교통류 환산");
        Near(result.Adjacent?.Peak, adjacent, "인접 연결로 교통류 환산");
        var ratio = .726 - .000032 * (main + ramp) - .0291 * adjacent / 300;
        Near(result.Density, .2048 + .003185 * ramp + .005989 * main * ratio - .00101 * 200, "개별 경사 적용 밀도");
        var flatAdjacent = input with { Adjacent = input.Adjacent with { Grade = new(1.99m, 500) } };
        Near(ConnectorAnalysis.Calculate(flatAdjacent).Adjacent?.HeavyVehicleFactor, 1 / 1.1, "1.99% 인접 연결로 평지 분류");
        var noLength = input with { Adjacent = input.Adjacent with { Grade = new(4, 0) } };
        try
        {
            ConnectorAnalysis.Calculate(noLength);
            throw new InvalidOperationException("인접 연결로 경사 길이 누락 허용");
        }
        catch (InvalidDataException error) when (error.Message.Contains("인접 연결로", StringComparison.Ordinal)) { }
        Check(ConnectorAnalysis.Calculate(noLength with { Distance = 501 }).Adjacent is null, "독립 모형의 미사용 경사");
        var aadt = input with
        {
            Mode = HighwayMode.Planning, Demand = HighwayDesignDemand.Aadt, K = .1m, D = .5m,
            Main = input.Main with { Volume = 54000 }, Ramp = input.Ramp with { Volume = 10000 },
            Adjacent = input.Adjacent with { Volume = 12000 },
        };
        Near(ConnectorAnalysis.Calculate(aadt).Density, result.Density!.Value, "AADT 계획분석 개별 경사");

        var directory = Directory.CreateTempSubdirectory("khcm26-connector-grades-");
        try
        {
            var project = Path.Combine(directory.FullName, "grades.khcm26");
            ConnectorFiles.Write(project, flatAdjacent);
            using (var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(project)))
                Check(json.RootElement.GetProperty("version").GetInt32() == 2, "교통류별 경사를 지원하는 파일 버전");
            Check(ConnectorFiles.Read(project) == flatAdjacent, "교통류별 실측 경사와 길이 자체 파일 왕복");
            var oldProject = Path.Combine(directory.FullName, "legacy.khcm26");
            File.WriteAllText(oldProject, """
                {"standardEdition":2026,"version":1,"facility":"freeway-connector","input":{
                  "slope":3,"slopeLength":1000,"main":{"volume":2700,"middle":20},"ramp":{"volume":500,"middle":20}}}
                """);
            var old = ConnectorFiles.Read(oldProject);
            Check(old.Main.Grade is null && old.Ramp.Grade is null, "구버전 공통 경사 형식 열기");
            var legacy = ConnectorAnalysis.Calculate(old);
            Near(legacy.Main.HeavyVehicleFactor, adjacentFactor, "구버전 본선 공통 경사");
            Near(legacy.Ramp.HeavyVehicleFactor, adjacentFactor, "구버전 연결로 공통 경사");

            var exchange = Path.Combine(directory.FullName, "common.khcs");
            var equalGrade = input with
            {
                Main = input.Main with { Grade = new(3, 1000) }, Ramp = input.Ramp with { Grade = new(3, 1000) },
            };
            ConnectorFiles.WriteOfficial(exchange, equalGrade);
            var exported = ConnectorFiles.Read(exchange);
            Check(exported is { Slope: 3, SlopeLength: 1000 } && exported.Main.Grade is null, "동일 개별 경사의 KHCS 공통값");
            Near(ConnectorAnalysis.Calculate(exported).Density, ConnectorAnalysis.Calculate(equalGrade).Density!.Value,
                "동일 개별 경사의 KHCS 결과");
            var previous = File.ReadAllBytes(exchange);
            try
            {
                ConnectorFiles.WriteOfficial(exchange, flatAdjacent);
                throw new InvalidOperationException("서로 다른 경사를 KHCS로 내보냄");
            }
            catch (InvalidDataException error) when (error.Message.Contains("교통류별 경사", StringComparison.Ordinal)) { }
            Check(File.ReadAllBytes(exchange).SequenceEqual(previous), "KHCS 내보내기 제한 시 기존 파일 보존");
        }
        finally { directory.Delete(true); }
        Console.WriteLine("제3장 표 3-4 교통류별 경사 · 식 3-1·3-2 · 구버전 및 KHCS 파일 검증");
    }

    private static void VerifyTwoLaneRamps()
    {
        double[] mergeRatios = [1, .600, .386];
        double[] divergeRatios = [1, .450, .268];
        foreach (var type in new[] { ConnectorType.Merge, ConnectorType.Diverge })
        {
            for (var lanes = 2; lanes <= 4; lanes++)
            {
                var input = new ConnectorInput
                {
                    MainLanes = lanes, RampLanes = 2, Type = type, Main = new(2700), Ramp = new(500),
                    Phf = 1, Length = 200, SecondLength = 70,
                };
                var result = ConnectorAnalysis.Calculate(input);
                var label = $"{type} 본선 {lanes}차로·연결로 2차로";
                Near(result.EffectiveLength, 470, label + " 식 3B-1·3B-2 유효 길이");
                var merge = type == ConnectorType.Merge;
                var ratio = (merge ? mergeRatios : divergeRatios)[lanes - 2];
                var outer = merge ? 2700 * ratio : 500 + (2700 - 500) * ratio;
                Near(result.InfluenceRatio, ratio, label + " 표 3B-1·3B-2 영향권 비율");
                Near(result.Density, merge ? .2048 + .003185 * 500 + .005989 * outer - .00101 * 470
                    : .5108 + .00589 * outer - .0043 * 470, label + " 영향권 밀도");
                Near(result.Checks[^1].Capacity, 3600, label + " 표 3-2 연결로 용량");
            }
        }
    }

    private static void VerifyFiveLaneMainline()
    {
        var input = new ConnectorInput { MainLanes = 5, Ramp = new(500), Phf = 1 };
        foreach (var (type, threshold, below, at, above) in new[]
        {
            (ConnectorType.Merge, 5500, 1209.78, 1320d, 1320.24),
            (ConnectorType.Merge, 6500, 1559.76, 1755d, 1755.27),
            (ConnectorType.Merge, 7500, 2024.73, 2137.5, 2137.785),
            (ConnectorType.Merge, 8500, 2422.215, 2500d, 2500d),
            (ConnectorType.Diverge, 4000, 0d, 400d, 400.1),
            (ConnectorType.Diverge, 6000, 599.9, 900d, 900.15),
            (ConnectorType.Diverge, 7000, 1049.85, 1400d, 1400.2),
        })
        {
            foreach (var (offset, laneFlow) in new[] { (-1, below), (0, at), (1, above) })
            {
                var volume = threshold + offset;
                var label = $"{type} 본선 5차로 {volume}대/시";
                var result = ConnectorAnalysis.Calculate(input with { Type = type, Main = new(volume) });
                var effective = volume - laneFlow;
                var merge = type == ConnectorType.Merge;
                Near(result.FifthLaneFlow, laneFlow, label + " 제5차로 추정값");
                Near(result.Main.Peak, volume, label + " 5차로 총교통량");
                Near(result.EffectiveMainFlow, effective, label + " 유효 4차로 수요");
                Near(result.Checks[0].Flow, effective + (merge ? 500 : 0), label + " 본선 용량 검토 수요");
                Near(result.Checks[0].Capacity, 8800, label + " 4차로 기준 용량");
                var ratio = merge ? .498 - .000139 * 500 + .0126 * 200 / 60
                    : .535 - .000004 * effective - .000111 * 500 + .000013 * 200;
                var outer = merge ? effective * ratio : 500 + (effective - 500) * ratio;
                Near(result.OuterLaneFlow, outer, label + " 영향권 산정 수요");
                Near(result.Density, merge ? .2048 + .003185 * 500 + .005989 * outer - .00101 * 200
                    : .5108 + .00589 * outer - .0043 * 200, label + " 영향권 밀도");
            }
        }
        var example = input with { Main = new(6000) };
        Near(ConnectorAnalysis.Calculate(example).Density, 14.44457972, "베타 입력 변경에 대응하는 부록 B.2 합류 사례");
        var converted = example with
        {
            Mode = HighwayMode.Planning, Demand = HighwayDesignDemand.Aadt, K = .12m, D = .5m,
            Main = new(100000), Ramp = new(8000), Phf = .8m,
        };
        Near(ConnectorAnalysis.Calculate(converted).FifthLaneFlow, 2137.5, "환산 후 7500 수요에 표 3B-3 적용");
        var design = example with
        {
            Mode = HighwayMode.Design, Type = ConnectorType.Diverge, RampLanes = 2, SecondLength = 70,
        };
        var designed = ConnectorAnalysis.Calculate(design);
        var reference = ConnectorAnalysis.Calculate(design with { MainLanes = 4, Main = new(5100) });
        Check(designed.Design is { RecommendedLength: not null } && designed.Design == reference.Design,
            "부록 B.1·B.2 적용 설계 길이");
        Near(designed.Density, reference.Density!.Value, "부록 B.1·B.2 적용 설계 밀도");

        var atCapacity = ConnectorAnalysis.Calculate(input with { Main = new(10000), Ramp = new(1300) });
        Check(atCapacity is { Los: "F", Density: null } && atCapacity.Checks[0].Flow == 8800,
            "유효 4차로 용량에서 서비스수준 F");
        try
        {
            ConnectorAnalysis.Calculate(input with { Type = ConnectorType.Diverge, Main = new(4000), Ramp = new(3700), RampLanes = 2 });
            throw new InvalidOperationException("유효 4차로 수요보다 큰 유출량을 허용함");
        }
        catch (InvalidDataException error) when (error.Message.Contains("유효 4차로", StringComparison.Ordinal)) { }

        var folder = Directory.CreateTempSubdirectory("khcm26-connector-five-");
        try
        {
            var project = Path.Combine(folder.FullName, "five-lane.khcm26");
            ConnectorFiles.Write(project, design);
            Check(ConnectorFiles.Read(project) == design, "편도 본선 5차로와 2차로 연결로 저장·재열기");
            var exchange = Path.Combine(folder.FullName, "connector.khcs");
            ConnectorFiles.WriteOfficial(exchange, example with { MainLanes = 4 });
            var previous = File.ReadAllBytes(exchange);
            try
            {
                ConnectorFiles.WriteOfficial(exchange, example);
                throw new InvalidOperationException("5차로를 베타 교환 형식으로 내보냄");
            }
            catch (InvalidDataException error) when (error.Message.Contains("5차로", StringComparison.Ordinal)) { }
            Check(previous.SequenceEqual(File.ReadAllBytes(exchange)), "5차로 내보내기 제한 시 기존 파일 보존");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제3장 부록 B.2 편도 본선 5차로 · 합류·분류 경계 21건 · 계획·설계·저장");
    }

    private static void VerifyLeftSide()
    {
        var input = new ConnectorInput { Side = ConnectorSide.Left, Phf = 1, Main = new(2700), Ramp = new(500) };
        foreach (var (lanes, type, rightRatio, multiplier) in new[]
        {
            (2, ConnectorType.Merge, 1d, 1d),
            (2, ConnectorType.Diverge, 1d, 1d),
            (3, ConnectorType.Merge, .639, 1.12),
            (3, ConnectorType.Diverge, .5534, 1.05),
            (4, ConnectorType.Merge, .4705, 1.20),
            (4, ConnectorType.Diverge, .4713, 1.10),
        })
        {
            var label = $"표 3B-5 {type} 본선 {lanes}차로";
            var sample = input with { Type = type, MainLanes = lanes };
            var result = ConnectorAnalysis.Calculate(sample);
            var right = ConnectorAnalysis.Calculate(sample with { Side = ConnectorSide.Right });
            Near(right.InfluenceRatio, rightRatio, label + " 우측 기준");
            Near(result.InfluenceRatio, rightRatio * multiplier, label + " 좌측 영향권 비율");
            var merge = type == ConnectorType.Merge;
            var expectedOuter = merge ? 2700 * rightRatio * multiplier : 500 + 2200 * rightRatio * multiplier;
            Near(result.OuterLaneFlow, expectedOuter, label + " 좌측 두 차로 교통량");
            Near(result.Density, merge ? .2048 + .003185 * 500 + .005989 * expectedOuter - .00101 * 200
                : .5108 + .00589 * expectedOuter - .0043 * 200, label + " 영향권 밀도");
            Near(result.Checks[0].Capacity, right.Checks[0].Capacity, label + " 기본 본선 용량");
        }
        var mergeExample = ConnectorAnalysis.Calculate(input);
        Near(mergeExample.Density, 13.168060304, "좌측 접속 예제 밀도");
        Check(mergeExample.Los == "C", "좌측 접속 예제 서비스수준");
        var tandem = input with { Type = ConnectorType.Diverge, MainLanes = 4, RampLanes = 2, SecondLength = 70 };
        var tandemResult = ConnectorAnalysis.Calculate(tandem);
        Near(tandemResult.InfluenceRatio, .268 * 1.10, "부록 B.1과 B.3 복합 비율");
        Near(tandemResult.EffectiveLength, 470, "좌측 2차로 유효 길이");
        var capped = ConnectorAnalysis.Calculate(input with { MainLanes = 4, RampSpeed = 1 });
        Near(capped.InfluenceRatio, 1, "좌측 영향권 비율 상한");
        try
        {
            ConnectorAnalysis.Calculate(input with { MainLanes = 5 });
            throw new InvalidOperationException("표 3B-5에 없는 본선 5차로 좌측 접속을 계산함");
        }
        catch (InvalidDataException error) when (error.Message.Contains("3B-5", StringComparison.Ordinal)) { }

        var folder = Directory.CreateTempSubdirectory("khcm26-connector-left-");
        try
        {
            var project = Path.Combine(folder.FullName, "left.khcm26");
            ConnectorFiles.Write(project, tandem);
            using (var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(project)))
                Check(json.RootElement.GetProperty("version").GetInt32() == 3, "접속 위치가 있는 자체 프로젝트 버전");
            Check(ConnectorFiles.Read(project) == tandem, "좌측 접속 위치 저장·재열기");
            var exchange = Path.Combine(folder.FullName, "right.khcs");
            ConnectorFiles.WriteOfficial(exchange, input with { Side = ConnectorSide.Right });
            var previous = File.ReadAllBytes(exchange);
            Check(ConnectorFiles.Read(exchange).Side == ConnectorSide.Right, "기존 KHCS 형식의 우측 접속");
            try
            {
                ConnectorFiles.WriteOfficial(exchange, input);
                throw new InvalidOperationException("좌측 접속이 KHCS로 내보내짐");
            }
            catch (InvalidDataException error) when (error.Message.Contains("좌측 접속", StringComparison.Ordinal)) { }
            Check(previous.SequenceEqual(File.ReadAllBytes(exchange)), "좌측 KHCS 내보내기 제한 시 기존 파일 보존");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제3장 부록 B.3 좌측 합류·분류 6조합 · 2차로 연결로·상한·저장");
    }

    private static void VerifyLaneChanges()
    {
        var input = new ConnectorInput
        {
            ChangesMainlineLanes = true, Main = new(2700), Ramp = new(500),
            Phf = 1, HasAdjacentRamp = true, Distance = 300,
        };
        foreach (var (type, lanes, dedicated) in new[]
        {
            (ConnectorType.Merge, 1, ConnectorProcedure.DownstreamBasic),
            (ConnectorType.Diverge, 1, ConnectorProcedure.RampCapacity),
            (ConnectorType.Merge, 2, ConnectorProcedure.MajorMerge),
            (ConnectorType.Diverge, 2, ConnectorProcedure.MajorDiverge),
        })
        {
            foreach (var distance in new[] { 0m, 749m, 750m, 751m })
            {
                var result = ConnectorAnalysis.Calculate(input with
                {
                    Type = type, RampLanes = lanes, PairedJunctionDistance = distance, SecondLengthMissing = lanes == 2,
                });
                var expected = distance is 749 or 750 ? ConnectorProcedure.Weaving : dedicated;
                Check(result.Procedure == expected, $"{type} 연결로 {lanes}차로 연계 거리 {distance}m 적용 절차");
                Check(result.Adjacent is null && result.Density is null && result.Los.Length == 0 && result.Design is null,
                    "차로 추가·축소에 영향권 모형을 적용하지 않음");
                Check(result.Checks.Length == (expected is ConnectorProcedure.DownstreamBasic or ConnectorProcedure.RampCapacity ? 1 : 0),
                    "차로 추가·축소 용량 검토 범위");
            }
        }
        foreach (var volume in new[] { 1799, 1800, 1801 })
        {
            var result = ConnectorAnalysis.Calculate(input with { Type = ConnectorType.Diverge, Ramp = new(volume) });
            var check = result.Checks.Single();
            Near(check.Flow, volume, "차로 축소 유출 수요");
            Near(check.Capacity, 1800, "표 3-2 단일 연결로 용량");
            Check(check.Pass == (volume < 1800), "단일 연결로 용량 경계");
        }
        Check(ConnectorAnalysis.Calculate(input with { ChangesMainlineLanes = false, PairedJunctionDistance = 750 }).Procedure ==
            ConnectorProcedure.InfluenceArea, "미사용 연계 거리를 가진 기본 모형");

        var folder = Directory.CreateTempSubdirectory("khcm26-connector-lane-change-");
        try
        {
            var project = Path.Combine(folder.FullName, "lane-change.khcm26");
            var paired = input with { PairedJunctionDistance = 750 };
            ConnectorFiles.Write(project, paired);
            var reopened = ConnectorFiles.Read(project);
            Check(reopened == paired && ConnectorAnalysis.Calculate(reopened).Procedure == ConnectorProcedure.Weaving,
                "차로 추가·축소 및 750m 연계 거리 자체 프로젝트 왕복");
            var exchange = Path.Combine(folder.FullName, "connector.khcs");
            ConnectorFiles.WriteOfficial(exchange, input with { ChangesMainlineLanes = false });
            var previous = File.ReadAllBytes(exchange);
            try
            {
                ConnectorFiles.WriteOfficial(exchange, paired);
                throw new InvalidOperationException("차로 추가·축소를 KHCS로 내보냄");
            }
            catch (InvalidDataException error) when (error.Message.Contains("차로 추가·축소", StringComparison.Ordinal)) { }
            Check(previous.SequenceEqual(File.ReadAllBytes(exchange)), "차로 추가·축소 내보내기 제한 시 기존 파일 보존");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제3장 부록 B.4 차로 추가·축소 16조합 · 750m 분기·연결로 용량 경계 · 저장");
    }

    private static void VerifyMajorJunctions()
    {
        var geometry = new ConnectorMajorJunction(new(3, 120), new(2, 80), new(5));
        var merge = new ConnectorInput { Major = geometry, Main = new(5700), Ramp = new(2000), Phf = 1 };
        var merged = ConnectorAnalysis.Calculate(merge);
        Check(merged is { Procedure: ConnectorProcedure.MajorMerge, Density: null, Los.Length: 0 } &&
            merged.Checks.Select(road => road.Capacity).SequenceEqual([6900d, 4000d, 11000d]),
            "부록 B.5 독립 도로 세 곳의 기본 용량");
        Check(merged.Checks.Select(road => road.Flow).SequenceEqual([5700d, 2000d, 7700d]) &&
            merged.Checks.All(road => road.Pass), "차로 수 유지 합류의 용량 검토와 교통량 보존");

        var narrowed = merge with { Major = geometry with { Through = new(4, 100, 7700) } };
        var limit = ConnectorAnalysis.Calculate(narrowed).Checks[2];
        Check(limit is { Capacity: 7700, Flow: 7700, Pass: false }, "합류 차로 하나 감소와 하류 용량 경계");
        var shortfall = ConnectorAnalysis.Calculate(narrowed with
        {
            Major = narrowed.Major! with { Main = new(3, 120, 5699), Branch = new(2, 80, 1999), Through = new(4, 100, 7701) },
        });
        Check(!shortfall.Checks[0].Pass && !shortfall.Checks[1].Pass && shortfall.Checks[2].Pass, "도로별 직접 입력 용량 검토");

        var diverge = new ConnectorInput
        {
            Type = ConnectorType.Diverge, Major = new(new(4), new(2, 80), new(2, 120)),
            Main = new(6000), Ramp = new(1500), Phf = .9m,
        };
        var diverged = ConnectorAnalysis.Calculate(diverge);
        Check(diverged.Procedure == ConnectorProcedure.MajorDiverge && diverged.Los.Length == 0 &&
            diverged.Checks.Select(road => road.Capacity).SequenceEqual([8800d, 4600d, 4000d]), "분류 전후 각각의 용량");
        Near(diverged.Checks[0].Flow, 6000 / .9, "분류 전 첨두환산교통량");
        Near(diverged.Checks[1].Flow, 4500 / .9, "분류 후 유지 본선 교통량");
        Near(diverged.Checks[2].Flow, 1500 / .9, "분류 후 유출 교통량");
        Near(diverged.Density, .0109 * (6000 / .9) / 4, "식 3B-5 상류 400m 밀도");
        var wider = ConnectorAnalysis.Calculate(diverge with { Major = diverge.Major! with { Through = new(3, 120) } });
        Near(wider.Checks[1].Capacity, 6900, "분류 후 총 차로 증가");
        Near(wider.Density, diverged.Density!.Value, "분류 전 차로 수 기준의 밀도");

        var compound = merge with
        {
            Phf = .9m, Main = new(6000, 7), Ramp = new(1440, 50),
            Major = new(new(3, 120), new(2, 80, 2000), new(5, 100, 8900)),
        };
        foreach (var delta in new[] { -.000001m, 0m, .000001m })
        {
            var input = compound with
            {
                Main = compound.Main with { Volume = compound.Main.Volume + delta },
                Ramp = compound.Ramp with { Volume = compound.Ramp.Volume + delta },
            };
            var value = ConnectorAnalysis.Calculate(input);
            Check(value.Checks.All(road => road.Pass == (delta < 0)), "부록 B.5 중차량·PHF 복합 조건의 용량 경계");
            var split = ConnectorAnalysis.Calculate(input with
            {
                Type = ConnectorType.Diverge, Major = compound.Major! with { Through = new(2, 100, 4900) },
            });
            Check(split.Checks.Select(road => road.Pass).SequenceEqual([delta < 0, delta > 0, delta < 0]),
                "부록 B.5 분류 후 유지 본선·유출 도로의 용량 경계");
        }
        var equalAadt = compound with
        {
            Mode = HighwayMode.Planning, Demand = HighwayDesignDemand.Aadt, K = .2m, D = .5m,
            Main = compound.Main with { Volume = 60000 }, Ramp = compound.Ramp with { Volume = 14400 },
        };
        var planned = ConnectorAnalysis.Calculate(equalAadt);
        Check(planned.Checks.All(road => !road.Pass), "부록 B.5 AADT 환산 후 용량과 동일");
        Check(planned.Checks.Select(road => road.Capacity).SequenceEqual([6900d, 2000d, 8900d]), "부록 B.5 AADT 도로별 용량");

        foreach (var invalid in new[]
        {
            merge with { Major = geometry with { Through = new(3) } },
            diverge with { Major = diverge.Major! with { Through = new(1) } },
            diverge with { Ramp = new(6001) },
        })
        {
            try
            {
                ConnectorAnalysis.Calculate(invalid);
                throw new InvalidOperationException("부록 B.5에서 잘못된 교통량 또는 차로 수 허용");
            }
            catch (InvalidDataException) { }
        }
        var fromLaneAddition = merge with { ChangesMainlineLanes = true, RampLanes = 2, PairedJunctionDistance = 751 };
        Check(ConnectorAnalysis.Calculate(fromLaneAddition).Checks.Length == 3, "부록 B.4에서 도로별 용량 검토로 연결");
        Check(ConnectorAnalysis.Calculate(fromLaneAddition with { PairedJunctionDistance = 750 }).Procedure == ConnectorProcedure.Weaving,
            "부록 B.4 750m 이내 엇갈림 우선 적용");

        var folder = Directory.CreateTempSubdirectory("khcm26-connector-major-");
        try
        {
            var path = Path.Combine(folder.FullName, "major.khcm26");
            ConnectorFiles.Write(path, narrowed);
            var reopened = ConnectorFiles.Read(path);
            Check(reopened == narrowed && ConnectorAnalysis.Calculate(reopened).Checks[2] == limit,
                "도로별 차로 수·설계속도·용량 저장·재열기");
            ConnectorFiles.Write(path, equalAadt);
            var aadtReopened = ConnectorFiles.Read(path);
            Check(aadtReopened == equalAadt && ConnectorAnalysis.Calculate(aadtReopened).Checks.SequenceEqual(planned.Checks),
                "부록 B.5 AADT·중차량과 용량 판정 저장·재열기");
            var exchange = Path.Combine(folder.FullName, "connector.khcs");
            ConnectorFiles.WriteOfficial(exchange, merge with { Major = null });
            var previous = File.ReadAllBytes(exchange);
            try
            {
                ConnectorFiles.WriteOfficial(exchange, narrowed);
                throw new InvalidOperationException("고속도로 간 접속부를 KHCS 형식으로 내보냄");
            }
            catch (InvalidDataException error) when (error.Message.Contains("도로별 입력", StringComparison.Ordinal)) { }
            Check(previous.SequenceEqual(File.ReadAllBytes(exchange)), "내보내기 제한 시 기존 파일 보존");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제3장 부록 B.5 고속도로 간 합류·분류 용량 · 상류 400m 밀도 · 저장");
    }

    private static void VerifyMajorBetaFormat(string folder)
    {
        var metrics = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(metrics.Count == 4, "부록 B.5 베타 파일 대조 사례 수");
        foreach (var kind in new[] { "merge", "diverge" })
        {
            var ordinary = kind + "-ordinary";
            var appendix = kind + "-appendix";
            var expected = metrics[ordinary].Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
            var input = ConnectorFiles.Read(Path.Combine(folder, "input", ordinary + ".khcs"));
            foreach (var name in new[] { ordinary, appendix })
            {
                Check(metrics[name].Count() == expected.Count * 2 && metrics[name].All(row => expected[row[2]] == row[3]),
                    name + " 부록 B.5 시험 필드와 베타 재열기 전후 원시 결과");
                var saved = Path.Combine(folder, "beta", name + ".khcs");
                Check(File.ReadLines(saved).All(line => !line.StartsWith("Major", StringComparison.Ordinal)) &&
                    ConnectorFiles.Read(saved) == input, name + " 베타가 저장하는 일반 연결로 입력");
            }
            var comparison = ConnectorAnalysis.CalculateBetaComparison(input);
            Near(comparison.Density, Number(expected["Density"]), kind + " 베타 일반 영향권 밀도");
            Near(comparison.Ramp.Peak, Number(expected["PeakRamp"]), kind + " 베타 연결로 첨두환산교통량");
            Check(comparison.Los == expected["LOS"] && comparison.Checks[^1].Pass == bool.Parse(expected["RampOk"]),
                kind + " 베타 서비스수준과 연결로 용량 검토");
            var manual = ConnectorAnalysis.Calculate(input);
            Check(manual.Los == "F" && manual.Checks[^1] is { Pass: false, Flow: 2000, Capacity: 2000 } && comparison.Checks[^1].Pass,
                kind + " 편람의 용량 동일 경계와 베타 연산 차이");
        }
        Console.WriteLine("제3장 부록 B.5 베타 파일 교환 제약 · 일반 합류·분류 4건과 원시 결과");
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double? actual, double expected, string message) =>
        Check(actual.HasValue && Math.Abs(actual.Value - expected) <= 1e-8, $"{message}: {actual} / {expected}");
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("제3장 " + message);
    }
}
