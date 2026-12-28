using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunBicycleHandbookChecks(string[] args)
    {
        FacilityTableChecks.Run(new BicycleTable(), new BicycleStreetTable());
        var bicycleCases = Enumerable.Range(1, 6).Select(i => BicycleAnalysis.Calculate(BicycleExamples.Load(i))).ToArray();
        Check(bicycleCases.Select(result => result.Los).SequenceEqual(["A", "D", "C", "C", "D", "B"]), "제14장 편람 예제 서비스수준");
        Near(bicycleCases[0].Ratio, .912, .001, "제14장 기본구간 예제 1 속도비");
        Near(bicycleCases[1].Ratio, .695, .001, "제14장 기본구간 예제 2 속도비");
        Near(bicycleCases[2].Ratio, .728, .001, "제14장 기본구간 예제 3 속도비");
        Near(bicycleCases[3].Signals!.Single().Delay, 19.41, .01, "제14장 신호교차로 차량신호 제어지체");
        Near(bicycleCases[4].Signals!.Single().Delay, 25.52, .01, "제14장 신호교차로 보행신호 제어지체");
        Near(bicycleCases[5].Speed, 11.3, .06, "제14장 도시가로 평균 통행속도");
        if (args.Length == 1)
            for (var i = 1; i <= 6; i++)
            {
                var file = Path.Combine(args[0], $"bicycle-example-{i}.khca26");
                BicycleFiles.Write(file, BicycleExamples.Load(i));
                Check(BicycleFiles.IsBicycle(file) && BicycleAnalysis.Calculate(BicycleFiles.Read(file)).Los == bicycleCases[i - 1].Los,
                    "제14장 프로젝트 저장 및 재열기");
            }
        Console.WriteLine("제14장 자전거도로 기본구간·신호교차로·도시가로 6개 예제 검증");

        var bicycleFixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Bicycle");
        BicycleBasicChecks.Verify(Path.Combine(bicycleFixtureFolder, "BasicMatrix"));
        BicycleBasicChecks.VerifyGeometryBounds(Path.Combine(bicycleFixtureFolder, "BasicGeometry"));
        BicycleBasicChecks.VerifyFlowBounds(Path.Combine(bicycleFixtureFolder, "BasicFlowBounds"), 16, 128);
        BicycleBasicChecks.VerifyFlowBounds(Path.Combine(bicycleFixtureFolder, "BasicDemandBounds"), 17, 124);
        BicycleSignalChecks.Verify(Path.Combine(bicycleFixtureFolder, "SignalLimits"));
        BicycleSignalChecks.VerifyUrban(Path.Combine(bicycleFixtureFolder, "UrbanMatrix"));
        BicycleSignalChecks.VerifyUrbanCompositeLos(Path.Combine(bicycleFixtureFolder, "UrbanCompositeLos"));
        BicycleSignalChecks.VerifyUrbanInputBounds(Path.Combine(bicycleFixtureFolder, "UrbanInputBounds"));
        BicycleSignalChecks.VerifyUrbanSegmentBounds(Path.Combine(bicycleFixtureFolder, "UrbanSegmentBounds"));
        BicycleSignalChecks.VerifyUrbanTimingBounds(Path.Combine(bicycleFixtureFolder, "UrbanTimingBounds"));
        BicycleSignalChecks.VerifyUrbanRowOrder(Path.Combine(bicycleFixtureFolder, "UrbanRowOrder"));
        BicycleSignalChecks.VerifySignalTypeExchange(Path.Combine(bicycleFixtureFolder, "SignalTypeExchange"));
        BicycleSignalChecks.VerifyStandaloneInputs(Path.Combine(bicycleFixtureFolder, "SignalInputBounds"));
        var bicycleBetaCases = File.ReadLines(Path.Combine(bicycleFixtureFolder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).GroupBy(row => row[0]).ToArray();
        Check(bicycleBetaCases.Length == 12, "제14장 베타 대조 사례 수");
        foreach (var fixture in bicycleBetaCases)
        {
            var bikeInput = BicycleFiles.Read(Path.Combine(bicycleFixtureFolder, fixture.Key + ".khcs"));
            var bikeResult = BicycleAnalysis.Calculate(bikeInput);
            var metrics = fixture.ToDictionary(row => (row[1], row[2]), row => row[3]);
            Check(metrics.Count == 8, $"제14장 {fixture.Key} 베타 계산 지표 수");
            foreach (var stage in new[] { "open", "reopen" })
            {
                double Expected(string metric) => double.Parse(metrics[(stage, metric)], System.Globalization.CultureInfo.InvariantCulture);
                var label = $"제14장 {fixture.Key} {stage}";
                Check(bikeResult.Los == metrics[(stage, "OverallLOS")], label + " 서비스수준");
                switch (bikeInput.Mode)
                {
                    case BicycleMode.Basic:
                        Near(bikeResult.Ratio, Expected("ServiceMeasure"), 1e-9, label + " 속도비");
                        Near(bikeResult.Speed, Expected("AvgTravelSpeed_kmph"), 1e-9, label + " 평균속도");
                        break;
                    case BicycleMode.Signal:
                        Near(bikeResult.Signals!.Single().Delay, Expected("ControlDelay_s"), 1e-9, label + " 제어지체");
                        break;
                    case BicycleMode.Urban:
                        Near(bikeResult.Speed, Expected("ServiceMeasure"), 1e-9, label + " 평균통행속도");
                        break;
                }
            }
        }
        var constantBicycleSpeed = new BicycleInput
        {
            TwoWay = false, Width = 1.2, Forward = [new(15, 0, 400), new(), new()],
        };
        var constantSpeedResult = BicycleAnalysis.Calculate(constantBicycleSpeed);
        var constantSpeedPassing = constantSpeedResult.Passing![0];
        Near(constantSpeedPassing.OrdinaryPasses, (18.5 - 15) * 400 / 15, 1e-9, "식 14-2의 표준편차 0 추월 횟수");
        Near(constantSpeedPassing.OrdinaryLoss, 44.43266796207973, 1e-9, "식 14-7~14-9의 표준편차 0 감속 손실");
        Near(constantSpeedResult.Ratio, .9878080700042332, 1e-12, "피추월차 평균속도로 수렴한 통행속도비");
        var sameBicycleSpeed = BicycleAnalysis.Calculate(constantBicycleSpeed with { Forward = [new(18.5, 0, 400), new(), new()] });
        Check(sameBicycleSpeed.Ratio == 1 && sameBicycleSpeed.Passing![0].OrdinaryPasses == 0,
            "기준 통행자와 같은 속도에서는 추월 없음");

        var bicycleSignalFolder = Directory.CreateTempSubdirectory("khcm26-bicycle-signal-");
        try
        {
            var bikeSignalPath = Path.Combine(bicycleSignalFolder.FullName, "signal.khcs");
            var bikeSignalExample = BicycleExamples.Load(5);
            foreach (var row in new BicycleSignal[]
            {
                new(40, 100, true, 35, Width: 0, Bikes: 0, Pmd: 0),
                new(43, 105, true, 28, Width: 1.75, Bikes: 190),
            })
            {
                var bikeSignalInput = bikeSignalExample with { Signals = [row] };
                BicycleFiles.WriteOfficial(bikeSignalPath, bikeSignalInput);
                var originalSignal = BicycleAnalysis.Calculate(bikeSignalInput).Signals!.Single();
                var exportedSignal = BicycleAnalysis.Calculate(BicycleFiles.Read(bikeSignalPath)).Signals!.Single();
                Near(exportedSignal.Demand, originalSignal.Demand, 1e-9, "제14장 행별 교통량 내보내기와 분석 일치");
                Near(exportedSignal.Capacity, originalSignal.Capacity, 1e-9, "제14장 행별 도로폭 내보내기와 분석 일치");
                Near(exportedSignal.Delay, originalSignal.Delay, 1e-9, "제14장 행별 기본값·부분 입력 제어지체");
            }
            var maximumGreen = bikeSignalExample with { Signals = [new(100, 222)] };
            BicycleFiles.WriteOfficial(bikeSignalPath, maximumGreen);
            Check(BicycleFiles.Read(bikeSignalPath).Signals.Single().Green == 100, "제14장 KHCS 녹색시간 저장 상한");
            var extendedGreen = maximumGreen with { Signals = [new(111, 222)] };
            var accepted = true;
            try { BicycleFiles.WriteOfficial(bikeSignalPath, extendedGreen); }
            catch (InvalidDataException) { accepted = false; }
            Check(!accepted && BicycleFiles.Read(bikeSignalPath).Signals.Single().Green == 100, "제14장 KHCS 녹색시간 상한 초과 시 기존 파일 보존");
            var bikeProjectPath = Path.ChangeExtension(bikeSignalPath, ".khca26");
            BicycleFiles.Write(bikeProjectPath, extendedGreen);
            var savedGreen = BicycleFiles.Read(bikeProjectPath);
            Check(savedGreen.Signals.Single().Green == 111, "제14장 자체 프로젝트 녹색시간 111초 보존");
            Near(BicycleAnalysis.Calculate(savedGreen).Signals?.Single().Delay,
                BicycleAnalysis.Calculate(extendedGreen).Signals!.Single().Delay, 1e-9, "제14장 자체 프로젝트 장주기 재계산");
            foreach (var (width, factor) in new[]
            {
                (.99, .8), (1d, .8), (1.25, .835), (1.5, .87), (1.75, .895), (2d, .92), (2.25, .96), (2.5, 1d), (2.51, 1d),
            })
            {
                var candidate = BicycleExamples.Load(4) with { Width = width };
                Near(BicycleAnalysis.Calculate(candidate).Signals!.Single().Capacity, 3000 * factor * .4, 1e-9, "표 14-21 폭 구간과 내삽 용량");
            }
            var pedestrianBike = BicycleExamples.Load(4) with { Signals = [new(6.18, 100, true, 20)] };
            Check(BicycleAnalysis.Calculate(pedestrianBike).Signals!.Single() is { EffectiveGreen: 0, Capacity: 0, Delay: 50 },
                "식 14-24의 차감 시간이 횡단보도 녹색보다 길 때");
            Near(BicycleAnalysis.Calculate(pedestrianBike with { Signals = [new(6.2, 100, true, 20)] }).Signals!.Single().EffectiveGreen,
                6.2 - 2.3 - 20 * 3.6 / 18.5, 1e-10, "식 14-24의 양의 유효녹색 경계");
            var maximumCycle = BicycleExamples.Load(4) with { Signals = [new(70, 300)] };
            BicycleFiles.WriteOfficial(bikeSignalPath, maximumCycle);
            var maximumCycleResult = BicycleAnalysis.Calculate(BicycleFiles.Read(bikeSignalPath));
            Near(maximumCycleResult.Signals!.Single().Delay, 95.0546875, 1e-9, "단독 교차로 베타 주기 300초");
            var longerCycle = maximumCycle with { Signals = [new(70, 301)] };
            accepted = true;
            try { BicycleFiles.WriteOfficial(bikeSignalPath, longerCycle); }
            catch (InvalidDataException) { accepted = false; }
            Check(!accepted && BicycleFiles.Read(bikeSignalPath).Signals.Single().Cycle == 300, "단독 교차로 주기 상한 초과 시 기존 파일 보존");
            BicycleFiles.Write(bikeProjectPath, longerCycle);
            Check(BicycleFiles.Read(bikeProjectPath).Signals.Single().Cycle == 301 &&
                BicycleAnalysis.Calculate(BicycleFiles.Read(bikeProjectPath)).Signals!.Single().Delay > maximumCycleResult.Signals!.Single().Delay,
                "자체판에서 301초 주기와 해당 지체 보존");
            var longerUrban = BicycleExamples.Load(6) with { Signals = [new(101, 301)] };
            BicycleFiles.WriteOfficial(bikeSignalPath, longerUrban);
            Check(BicycleFiles.Read(bikeSignalPath).Signals.Single() == longerUrban.Signals.Single(),
                "도시가로 표 행에서 300초·100초 초과 보존");
            var urbanLinks = BicycleExamples.Load(6) with
            {
                Width = 0, Signals = [], Segments = [new(0, 0), new(.25, 18), new(.75, 9), new(0, 21)],
            };
            BicycleFiles.Write(bikeProjectPath, urbanLinks);
            BicycleFiles.WriteOfficial(bikeSignalPath, BicycleFiles.Read(bikeProjectPath));
            var savedLinks = BicycleFiles.Read(bikeSignalPath);
            Check(savedLinks.Signals.Count == 0 && savedLinks.Width == 0 && savedLinks.Segments.SequenceEqual(urbanLinks.Segments),
                "신호 0개와 부분 구간을 두 파일 형식에 보존");
            var linksResult = BicycleAnalysis.Calculate(savedLinks);
            Near(linksResult.TravelTime, 350, 1e-9, "식 14-27의 부분 구간 순행시간 합");
            Near(linksResult.Speed, 3600d / 350, 1e-9, "식 14-27의 신호가 없는 도시가로 속도");
            Check(linksResult is { Los: "B", Signals.Count: 0 }, "표 14-25 서비스수준과 신호 결과 0개");
            var comparison = urbanLinks with { Width = 1.8, Signals = [new(60, 60)] };
            Near(BicycleAnalysis.Calculate(comparison).Speed, 3600d / 350, 1e-9, "지체 0초 교차로 대조군");
            foreach (var invalid in new[]
            {
                urbanLinks with { Segments = [new(.25, 0)] }, urbanLinks with { Segments = [new(0, 18)] },
                urbanLinks with { Width = 2, Mode = BicycleMode.Signal },
            })
            {
                var rejected = false;
                try { BicycleAnalysis.Calculate(invalid); }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected, "부분 구간의 유효 거리·속도와 단독 교차로의 신호 필요 조건");
            }
            Console.WriteLine($"제14장 도시가로 자전거도로 · 신호 0개 · {linksResult.TravelTime}초 · {linksResult.Speed:F8}km/h · LOS {linksResult.Los}");
        }
        finally { bicycleSignalFolder.Delete(true); }
        Console.WriteLine("제14장 베타 12건 열기·재열기 대조와 신호 입력 기본값 검증");

        var bicycleBoundaries = File.ReadLines(Path.Combine(bicycleFixtureFolder, "los-boundaries.csv")).Skip(1)
            .Select(line => line.Split(',')).ToArray();
        Check(bicycleBoundaries.Length == 40 && bicycleBoundaries.Select(row => row[0]).Distinct().Count() == 40,
            "제14장 서비스수준 경계 대조 사례 수");
        foreach (var row in bicycleBoundaries)
        {
            double Number(int i) => double.Parse(row[i], System.Globalization.CultureInfo.InvariantCulture);
            var label = $"제14장 {row[0]}";
            var demand = Number(3);
            var mode = row[0].Split('-')[0];
            var bikeInput = mode switch
            {
                "basic" => new BicycleInput { TwoWay = false, Width = 1.2, Forward = [new(9, 3.6, demand), new(), new()] },
                "signal" => new BicycleInput { Mode = BicycleMode.Signal, Width = 2, Bikes = demand, Signals = [new(Number(4), Number(5))] },
                "urban" => new BicycleInput
                {
                    Mode = BicycleMode.Urban, Width = 2, Bikes = demand, Signals = [new(Number(4), Number(5))],
                    Segments = [new(.5, Number(6)), new(.5, Number(6))],
                },
                _ => throw new InvalidDataException(label),
            };
            var bikeResult = BicycleAnalysis.Calculate(bikeInput);
            var measure = bikeInput.Mode switch
            {
                BicycleMode.Basic => bikeResult.Ratio!.Value,
                BicycleMode.Signal => bikeResult.Signals!.Single().Delay,
                _ => bikeResult.Speed!.Value,
            };
            Near(measure, Number(7), 1e-9, label + " 베타 서비스척도");
            Check(bikeResult.Los == row[8], label + " 베타 서비스수준");
            var boundary = Number(1);
            Check(row[2] switch
            {
                "below" => measure < boundary - 1e-9,
                "equal" => Math.Abs(measure - boundary) <= 1e-9,
                "above" => measure > boundary + 1e-9,
                _ => false,
            }, label + " 편람 경계 상대 위치");
        }
        Console.WriteLine("제14장 표 14-18·14-22·14-25 서비스수준 경계 40건 대조");

        var bicyclePmdOnly = new BicycleInput
        {
            TwoWay = false, Width = 1.2, Forward = [new(), new(20, 2.2, 200), new()],
        };
        var bicyclePmdResult = BicycleAnalysis.Calculate(bicyclePmdOnly);
        Near(bicyclePmdResult.Ratio, .9991616835238013, 1e-9, "제14장 전동PMD만 있는 기본구간 속도비");
        Near(bicyclePmdResult.Speed, 21.981557037523629, 1e-9, "제14장 전동PMD만 있는 기본구간 평균속도");
        Check(bicyclePmdResult.Los == "A", "제14장 전동PMD만 있는 기본구간 서비스수준");
        try
        {
            BicycleAnalysis.Calculate(bicyclePmdOnly with { Forward = [new(), new(), new(4.5, 1.5, 90)] });
            throw new InvalidOperationException("제14장 분석 방향에 자전거와 전동PMD가 없으면 식 14-23의 속도비를 산정할 수 없음");
        }
        catch (InvalidDataException) { }
    }
}
