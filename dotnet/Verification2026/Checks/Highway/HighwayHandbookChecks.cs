using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunHighwayHandbookChecks(string[] args)
    {
        var highwayCases = new (int Number, double OfficialCapacity, double OfficialDensity, string Los, double ManualCapacity, double RoundedFactor)[]
        {
            (1, 3920, 12.176423200859292, "C", 3924, .91),
            (2, 3722.1825914741707, 12.986037360487533, "C", 3717, .88),
            (5, 3831.52, 12.065970727874399, "C", 3822, .95),
            (6, 3223.0909090909086, 15.136353656808163, "D", 3226, .91),
        };
        foreach (var example in highwayCases)
        {
            var highway = HighwayAnalysis.Calculate(HighwayExamples.Load(example.Number));
            Near(highway.Capacity, example.OfficialCapacity, 1e-8, $"공식 KHCS 제2장 예제 {example.Number} 용량");
            Near(highway.Density, example.OfficialDensity, 1e-8, $"공식 KHCS 제2장 예제 {example.Number} 밀도");
            Check(highway.Grade == example.Los, $"공식 KHCS 제2장 예제 {example.Number} LOS");
            // The printed worked solution carries a two-decimal heavy vehicle factor through the capacity equation.
            var printedCapacity = highway.Capacity / highway.HeavyVehicleFactor * example.RoundedFactor;
            Near(printedCapacity, example.ManualCapacity, .5, $"편람 제2장 예제 {example.Number} 용량");
            Console.WriteLine($"제2장 예제 {example.Number} · {highway.Capacity:F4} 대/시 · 밀도 {highway.Density:F4} · LOS {highway.Grade}");
        }
        var flatExample = HighwayAnalysis.Calculate(HighwayExamples.Load(1));
        Near(flatExample.WidthFactor, .98, 1e-12, "제2장 예제 1 표 2-1 보정계수");
        Near(flatExample.PeakFlow, 2000 / .95, 1e-9, "제2장 예제 1 첨두 교통류율");
        var tunnelExample = HighwayAnalysis.Calculate(HighwayExamples.Load(5));
        Near(tunnelExample.TunnelFactor, .933, 1e-12, "제2장 예제 5 식 2-4 터널 보정");
        var workExample = HighwayAnalysis.Calculate(HighwayExamples.Load(6));
        Near(workExample.ClosureFactor, .933, 1e-12, "제2장 예제 6 표 2-14 차로 폐쇄 보정");
        Near(workExample.WorkLengthFactor, .95, 1e-12, "제2장 예제 6 공사 길이 보정");
        var basic = new HighwayInput { Volume = 2300, Phf = 1, DesignSpeed = 80 };
        Near(HighwayAnalysis.Calculate(basic).Capacity, 4000, 1e-9, "표 2-7 설계속도 80");
        Near(HighwayAnalysis.Calculate(basic with { Volume = 4000 }).Density, 28, 1e-9, "용량 경계 밀도");
        Check(HighwayAnalysis.Calculate(basic with { Volume = 4000 }).Grade == "E", "용량 경계 LOS E");
        Check(HighwayAnalysis.Calculate(basic with { Volume = 4001 }) is { Grade: "F", CapacityExceeded: true }, "용량 초과 LOS F");
        var combined = HighwayAnalysis.Calculate(basic with { Tunnel = true, TunnelLengthM = 1000, WorkZone = true,
            Lanes = 3, OpenLanes = 2, WorkLengthKm = 3, Weather = HighwayWeather.RainHeavy, Night = true, SpeedLimit = 100 });
        Near(combined.Capacity, 1850 * 2 * .933 * .933 * .945 * .86 * .93, 1e-9, "복합 조건과 제한속도 적용");
        const decimal compoundDemand = 1850m * .95m * .80m * 2 * .939m * .933m * .945m * .90m * .97m * .95m;
        var compoundAtCapacity = basic with
        {
            Volume = compoundDemand, Phf = .95m, Lanes = 3, HeavyPercent = 25, LaneWidth = 3.25m,
            Tunnel = true, TunnelLengthM = 999, WorkZone = true, OpenLanes = 2, WorkLengthKm = 3,
            Weather = HighwayWeather.RainHeavy, Night = true,
        };
        var compoundAt = HighwayAnalysis.Calculate(compoundAtCapacity);
        Check(compoundAt is { Grade: "E", VolumeCapacityRatio: 1, EstimatedDensity: 28 },
            "복합 용량 보정 후 정확히 용량에 도달하면 LOS E");
        var compoundBelow = HighwayAnalysis.Calculate(compoundAtCapacity with { Volume = compoundDemand - .000001m });
        var compoundAbove = HighwayAnalysis.Calculate(compoundAtCapacity with { Volume = compoundDemand + .000001m });
        Check(compoundBelow is { Grade: "E", EstimatedDensity: < 28 } &&
            compoundAbove is { Grade: "F", CapacityExceeded: true, EstimatedDensity: null },
            "검출 가능한 실제 용량 초과는 LOS F이며 밀도 수치 없음");
        Near(compoundAbove.HeavyVehicleFactor, .8, 1e-9, "과포화 판정에도 용량 산정의 중차량 보정계수 유지");
        var slopePlanning = HighwayAnalysis.Calculate(HighwayExamples.Load(2) with
        {
            Mode = HighwayMode.Planning, ForecastYears = 15, AnnualGrowthPercent = 5,
        });
        Check(slopePlanning is { EstimatedDensity: not null, Planning.Future: { Grade: "F", EstimatedDensity: null } },
            "경사지 장래 LOS F는 안정류 보간 밀도가 없음");

        Near(HighwayAnalysis.Calculate(basic with { Tunnel = true, TunnelLengthM = 2000 }).TunnelFactor, .932, 1e-9, "터널 2 km 경계");
        Near(HighwayAnalysis.Calculate(basic with { WorkZone = true, WorkLengthKm = 2.99m }).WorkLengthFactor, 1, 1e-9, "공사 3 km 미만");
        Near(HighwayAnalysis.Calculate(basic with { GradePercent = 6, GradeLengthM = 1500, HeavyPercent = 51 }).HeavyPce,
            2, 1e-9, "편람 표 2-5의 50% 초과 환산계수");
        Near(HighwayAnalysis.Calculate(basic with { LaneWidth = 3.375m, MedianClearance = 1, ShoulderClearance = 1.5m,
            Obstacle = HighwayObstacle.Both }).WidthFactor, .96, 1e-9, "표 2-1 양쪽·폭·여유 보간");
        try
        {
            HighwayAnalysis.Calculate(basic with { WorkZone = true, Lanes = 5, WorkLengthKm = 5 });
            throw new Exception("표 2-14 미지원 5차로 계산 허용");
        }
        catch (InvalidDataException) { }

        var highwayFolder = Directory.CreateTempSubdirectory("khcm26-highway-");
        try
        {
            FreewaySectionChecks.Run(highwayFolder.FullName);
            var official = Path.Combine(highwayFolder.FullName, "고속도로.khcs");
            var saved = Path.Combine(highwayFolder.FullName, "고속도로.khcm26");
            string[] lines =
            [
                "2026KHCS-HIGHWAY|v1", "SectionName=공식 공사구간 예제", "RouteName=노선명", "RouteNo=1", "Direction=상행",
                "StartKm=1.0", "EndKm=7.0", "Mode=0", "DesignSpeed=1", "LaneCount=3", "LaneWidth=0", "ClearMedian=0",
                "ClearShoulder=0", "Obstacle=0", "ObstacleSide=0", "Terrain=0", "Facility=0", "Volume=2000", "PHF=0.95",
                "RatioMiddle=20", "WorkZone=1", "WZOpen=1", "WZLength=6", "Rain=0", "Snow=0", "DayNight=0",
            ];
            File.WriteAllLines(official, lines, new UTF8Encoding(true));
            var before = File.ReadAllBytes(official);
            var imported = HighwayFiles.Read(official);
            Near(HighwayAnalysis.Calculate(imported).Capacity, highwayCases[^1].OfficialCapacity, 1e-8, "공식 공사구간 형식");
            HighwayFiles.Write(saved, imported);
            Check(HighwayFiles.IsHighway(official) && HighwayFiles.IsHighway(saved), "고속도로 파일 형식 식별");
            Check(imported == HighwayFiles.Read(saved), "고속도로 입력 전체 저장·재열기");
            try
            {
                HighwayFiles.Write(official, imported);
                throw new Exception("공식 파일 덮어쓰기 허용");
            }
            catch (InvalidDataException) { }
            Check(before.SequenceEqual(File.ReadAllBytes(official)), "고속도로 공식 원본 변경");
            var bridgePath = Path.Combine(highwayFolder.FullName, "highway-bridge.khcs");
            File.WriteAllLines(bridgePath, lines.Select(line => line switch { "Facility=0" => "Facility=2", "WorkZone=1" => "WorkZone=0", _ => line }));
            var bridge = HighwayFiles.Read(bridgePath);
            Check(bridge.Bridge && !bridge.Tunnel, "KHCS 교량 유형 읽기");
            HighwayFiles.Write(saved, bridge);
            Check(HighwayFiles.Read(saved).Bridge, "교량 유형 내부 저장·재열기");
            var bridgeResult = HighwayAnalysis.Calculate(bridge);
            Near(bridgeResult.Capacity, 6000, 1e-9, "KHCS 베타 교량 용량");
            Near(bridgeResult.Density, 7.7972709551656925, 1e-9, "KHCS 베타 교량 밀도");
            var normalResult = HighwayAnalysis.Calculate(bridge with { Bridge = false });
            Near(bridgeResult.Capacity, normalResult.Capacity, 1e-9, "교량은 일반구간과 같은 용량식");
            var exportPath = Path.Combine(highwayFolder.FullName, "highway-bridge-export.khcs");
            var nightBridge = bridge with { Night = true, Weather = HighwayWeather.RainLight };
            HighwayFiles.WriteOfficial(exportPath, nightBridge);
            Check(HighwayFiles.Read(exportPath) == nightBridge, "교량 KHCS 형식 왕복 및 공사 없는 기상·야간 조건");
            if (args.Length == 1)
            {
                File.Copy(exportPath, Path.Combine(args[0], "highway-bridge.khcs"), true);
                File.Copy(official, Path.Combine(args[0], "highway-example.khcs"), true);
                foreach (var example in highwayCases)
                    HighwayFiles.Write(Path.Combine(args[0], $"highway-example-{example.Number}.khcm26"), HighwayExamples.Load(example.Number));
            }
        }
        finally { highwayFolder.Delete(true); }
        Console.WriteLine("제2장 운영 예제 4건 · 용량 경계 · 복합 보정 · 공식 가져오기 · 저장/재열기 검증 통과");

        var example3 = HighwayExamples.Load(3);
        var planningCheck = HighwayAnalysis.Calculate(example3);
        var plan = planningCheck.Planning!;
        Near(planningCheck.Capacity, 5161.65163557179, 1e-8, "공식 KHCS 예제 3 용량");
        Near(planningCheck.PeakFlow, 2947.3684210526317, 1e-8, "공식 KHCS 예제 3 현재 환산교통류율");
        Near(planningCheck.Density, 13.800281292999271, 1e-8, "공식 KHCS 예제 3 현재 밀도");
        Near(plan.Future.PeakFlow, 3411.9473684210534, 1e-8, "공식 KHCS 예제 3 장래 환산교통류율");
        Near(plan.Future.Density, 16.382897895040376, 1e-8, "공식 KHCS 예제 3 장래 밀도");
        Near(plan.ExpansionServiceFlow, 3871.2387266788423, 1e-8, "공식 KHCS 예제 3 확장 기준 교통량");
        Near(plan.YearsToExpansion, 5.588458930434587, 1e-8, "공식 KHCS 예제 3 확장 시기");
        Check(planningCheck.Grade == "C" && plan.Future.Grade == "D", "편람과 공식 KHCS의 예제 3 LOS");
        Near(planningCheck.Capacity / planningCheck.HeavyVehicleFactor * .86, 5160, .01, "편람 예제 3 용량");
        Near(plan.ExpansionServiceFlow / planningCheck.HeavyVehicleFactor * .86, 3870, .01, "편람 예제 3 LOS D 기준");
        Near(plan.YearsToExpansion, 5.6, .05, "편람 예제 3 확장 시기");
        Check(HighwayAnalysis.Calculate(example3 with { AnnualGrowthPercent = 0 }).Planning!.YearsToExpansion is null, "증가율 0 미도달");
        Check(HighwayAnalysis.Calculate(example3 with { AnnualGrowthPercent = -5, Volume = 3900 }).Planning!.YearsToExpansion == 0, "현재 기준 도달");
        Check(HighwayAnalysis.Calculate(example3 with { ForecastYears = 30 }).Planning!.Future.Grade == "F", "장래 수요 용량 초과");
        Check(HighwayAnalysis.Calculate(example3 with { ForecastYears = 0 }).Planning!.Future.Grade == planningCheck.Grade, "현재 연도 예측");

        var example4 = HighwayExamples.Load(4);
        var designCheck = HighwayAnalysis.Calculate(example4);
        var design = designCheck.Design!;
        Near(designCheck.PeakFlow, 3888.8888888888887, 1e-8, "공식 KHCS 예제 4 PDDHV");
        Near(design.ServiceFlowPerLane, 1189.4273127753304, 1e-8, "공식 KHCS 예제 4 차로당 서비스교통량");
        Near(design.ExactLanes, 3.2695473251028804, 1e-8, "공식 KHCS 예제 4 올림 전 차로 수");
        Near(design.ServiceFlowPerLane / designCheck.HeavyVehicleFactor * .88, 1188, .01, "편람 예제 4 차로당 서비스교통량");
        Check(design.RequiredLanes == 4, "편람과 공식 KHCS의 예제 4 차로 수");
        var derived = HighwayAnalysis.Calculate(example4 with { DesignDemand = HighwayDesignDemand.Aadt,
            Volume = 0, Aadt = 50000, K = .1m, D = .7m }).Design!;
        Check(derived == design, "AADT에서 DDHV 환산");
        var narrow = HighwayAnalysis.Calculate(example4 with { Phf = 1, Volume = 2600, LaneWidth = 3, MiddlePercent = 0, HeavyPercent = 0 });
        Check(narrow.Design!.RequiredLanes == 3 && narrow.WidthFactor == .88, "차로 수 후보에 맞는 차로폭 보정");

        var newModesFolder = Directory.CreateTempSubdirectory("khcm26-highway-modes-");
        try
        {
            var official = Path.Combine(newModesFolder.FullName, "공식 계획설계.khcs");
            var project = Path.Combine(newModesFolder.FullName, "계획설계.khcm26");
            var oldProject = Path.Combine(newModesFolder.FullName, "구버전.khcm26");
            File.WriteAllText(oldProject, """{"standardEdition":2026,"version":1,"facility":"freeway-basic","input":{"volume":2000}}""");
            Check(HighwayFiles.Read(oldProject).Mode == HighwayMode.Operation, "구버전 기본 운영분석");
            string[] common = ["2026KHCS-HIGHWAY|v1", "LaneWidth=0", "ClearMedian=0", "ClearShoulder=0", "Obstacle=0", "Facility=0"];
            foreach (var (number, sample, settings) in new (int, HighwayInput, string[])[]
            {
                (3, example3, ["Mode=1", "DesignSpeed=0", "LaneCount=3", "Terrain=1", "Grade=3", "GradeLength=450",
                    "Volume=2800", "PHF=0.95", "RatioMiddle=10", "RatioHeavy=10", "Growth=5", "PlanYears=3", "ExpansionLOS=1"]),
                (4, example4, ["Mode=2", "DesignSpeed=1", "LaneCount=2", "Terrain=0", "Volume=0", "PHF=0.90",
                    "RatioMiddle=23", "RatioHeavy=2", "AADT=50000", "FactorK=0.10", "FactorD=0.70", "TargetLOS=2"]),
            })
            {
                var officialLines = common.Concat(settings).Append($"SectionName={sample.Name}");
                File.WriteAllLines(official, officialLines, new UTF8Encoding(true));
                var imported = HighwayFiles.Read(official);
                Check(imported.Mode == sample.Mode && (number == 3 ? HighwayAnalysis.Calculate(imported).Planning == plan :
                    HighwayAnalysis.Calculate(imported).Design == design), $"공식 예제 {number} 형식 가져오기");
                HighwayFiles.Write(project, imported);
                Check(HighwayFiles.Read(project) == imported, $"예제 {number} 모드 저장·재열기");
                if (args.Length == 1)
                {
                    HighwayFiles.Write(Path.Combine(args[0], $"highway-example-{number}.khcm26"), sample);
                    File.Copy(official, Path.Combine(args[0], $"highway-example-{number}.khcs"), true);
                }
            }
        }
        finally { newModesFolder.Delete(true); }
        Console.WriteLine("제2장 계획·설계 예제 3·4 · AADT 환산 · 확장 경계 · 공식 파일 및 구버전 호환 검증 통과");

        var highwayFixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Highway");
        var highwayBetaCases = File.ReadLines(Path.Combine(highwayFixtureFolder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
        Check(highwayBetaCases.Length == 23, "제2장 베타 파일 대조 사례 수");
        var highwayBetaTemp = Directory.CreateTempSubdirectory("khcm26-highway-beta-");
        try
        {
            foreach (var fixture in highwayBetaCases)
            {
                var highwayInput = HighwayFiles.Read(Path.Combine(highwayFixtureFolder, fixture.Key + ".khcs"));
                var exchange = Path.Combine(highwayBetaTemp.FullName, fixture.Key + ".khcs");
                var local = Path.ChangeExtension(exchange, ".khcm26");
                HighwayFiles.WriteOfficial(exchange, highwayInput);
                HighwayFiles.Write(local, HighwayFiles.Read(exchange));
                var reread = HighwayFiles.Read(local);
                Check(reread == highwayInput, $"제2장 {fixture.Key} 교환 파일·자체 프로젝트 왕복");
                var computed = HighwayAnalysis.Calculate(reread);
                var metrics = fixture.ToDictionary(row => (row[1], row[2]), row => row[3]);
                Check(metrics.Count == 44, $"제2장 {fixture.Key} 베타 계산 지표 수");
                foreach (var stage in new[] { "open", "reopen" })
                {
                    string Expected(string metric) => metrics[(stage, metric)];
                    void Compare(string metric, double? value) => Near(value,
                        double.Parse(Expected(metric), System.Globalization.CultureInfo.InvariantCulture), 1e-8,
                        $"제2장 {fixture.Key} {stage} {metric}");
                    Check(reread.Mode.ToString() == Expected("Mode"), $"제2장 {fixture.Key} {stage} 분석 모드");
                    Compare("FactorWidth", computed.WidthFactor);
                    Compare("FactorHV", computed.HeavyVehicleFactor);
                    Compare("FactorTunnel", computed.TunnelFactor);
                    Compare("FactorWorkLaneClose", computed.ClosureFactor);
                    Compare("FactorWorkLength", computed.WorkLengthFactor);
                    Compare("FactorWeather", computed.WeatherFactor);
                    Compare("FactorDayNight", computed.NightFactor);
                    if (computed.Design is { } designResult)
                    {
                        Compare("PDDHV", computed.PeakFlow);
                        Compare("ServiceFlowTarget", designResult.ServiceFlowPerLane);
                        Compare("RequiredLanesExact", designResult.ExactLanes);
                        Compare("RequiredLanes", designResult.RequiredLanes);
                    }
                    else
                    {
                        Compare("Capacity", computed.Capacity);
                        Compare("PeakFlowRate", computed.PeakFlow);
                        Compare("Density", computed.Density);
                        Compare("VCRatio", computed.VolumeCapacityRatio);
                        Check(computed.Grade == Expected("LOSText"), $"제2장 {fixture.Key} {stage} 서비스수준");
                    }
                    if (computed.Planning is { } planningResult)
                    {
                        Compare("PeakFlowFuture", planningResult.Future.PeakFlow);
                        Compare("DensityFuture", planningResult.Future.Density);
                        Compare("ExpansionServiceFlow", planningResult.ExpansionServiceFlow);
                        Compare("ExpansionYears", planningResult.YearsToExpansion);
                        Check(planningResult.Future.Grade == Expected("LOSFuture"), $"제2장 {fixture.Key} {stage} 장래 서비스수준");
                    }
                }
            }
        }
        finally { highwayBetaTemp.Delete(true); }
        Console.WriteLine("제2장 운영·계획·설계 베타 23건 재저장 전후 대조 · 공사 차로폐쇄 6조합·길이 경계 · 터널 길이 3등급");
        HighwayBoundaryChecks.Run(highwayFixtureFolder);
    }
}
