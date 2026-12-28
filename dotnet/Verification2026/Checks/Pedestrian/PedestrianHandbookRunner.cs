using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static PedestrianResult[] RunPedestrianChecks(string[] args)
    {
        FacilityTableChecks.Run(new PedestrianTable());
        var pedestrianCases = Enumerable.Range(1, 6).Select(i => PedestrianAnalysis.Calculate(PedestrianExamples.Load(i))).ToArray();
        Check(pedestrianCases.Select(p => p.Los).SequenceEqual(["C", "C", "E", "C", "D", "D"]), "제13장 편람 예제 6건 서비스수준");
        Near(pedestrianCases[0].Flow, 1827 / 54d, 1e-9, "제13장 보도폭과 보행교통류율");
        Check(pedestrianCases[0].Density is null && pedestrianCases[0].StandardDensity == "≤0.60" &&
            pedestrianCases[0].StandardSpace == "≥1.7", "제13장 보행속도 미입력 시 표 13-1 기준값");
        Near(pedestrianCases[1].Flow, 1011 / 45d, 1e-9, "제13장 계단 보행교통류율");
        Near(pedestrianCases[2].Density, 3.75, 1e-9, "제13장 대기공간 밀도");
        Near(pedestrianCases[3].RequiredWidth, 5.8, 1e-9, "제13장 설계 최소 보도폭");
        Near(pedestrianCases[4].RequiredWidth, 4.5, 1e-9, "제13장 설계 계단폭");
        Near(pedestrianCases[5].RequiredArea, 28.8, 1e-9, "제13장 설계 대기공간 면적");
        var pedestrianBetaFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Pedestrian");
        var pedestrianBetaCases = File.ReadLines(Path.Combine(pedestrianBetaFolder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',')).Where(row => row[1] == "reopen").GroupBy(row => row[0]).ToArray();
        Check(pedestrianBetaCases.Length == 14, "제13장 베타 파일 왕복 검증 14건");
        foreach (var sample in pedestrianBetaCases)
        {
            var input = PedestrianFiles.Read(Path.Combine(pedestrianBetaFolder, sample.Key + ".khcs"));
            var result = PedestrianAnalysis.Calculate(input);
            var expected = sample.ToDictionary(row => row[2], row => row[3]);
            Check(result.Los == expected["LOS"], $"제13장 {sample.Key} 베타 서비스수준");
            var pedestrianDesign = input.Mode == PedestrianMode.Design;
            foreach (var (metric, actual) in new (string, double?)[]
            {
                ("FlowRate", result.Flow), ("EffectiveWidth", pedestrianDesign ? null : result.EffectiveWidth),
                ("Density", result.Density), ("Area", result.Area), ("OccupiedSpace", pedestrianDesign ? null : result.SpacePerPerson),
                ("RequiredEffectiveWidth", pedestrianDesign ? result.EffectiveWidth : null),
                ("RoundedEffectiveWidth", result.RoundedEffectiveWidth), ("SuggestedActualWidth", result.ActualWidthBeforeRounding),
                ("RequiredArea", result.RequiredArea), ("DesignOccSpace", pedestrianDesign ? result.SpacePerPerson : null),
                ("ServiceFlowRate", result.ServiceFlow),
            })
                if (actual.HasValue)
                    Near(actual, double.Parse(expected[metric], System.Globalization.CultureInfo.InvariantCulture), 1e-9,
                        $"제13장 {sample.Key} 베타 {metric}");
            if (sample.Key == "small-wait-design")
            {
                Near(result.RequiredArea, 29.28, 1e-9, "편람 식 13-11 대기공간 설계 면적 원값");
                Near(result.RecommendedArea, 29.3, 1e-9, "대기공간 설계 면적 0.1㎡ 단위 표시값");
            }
        }
        Console.WriteLine("제13장 보행자시설 베타 재저장 14건 주요 지표 대조");
        PedestrianChecks.Verify(Path.Combine(pedestrianBetaFolder, "Matrix"));
        var pedestrianBoundaries = File.ReadLines(Path.Combine(pedestrianBetaFolder, "los-boundaries.csv")).Skip(1).ToArray();
        Check(pedestrianBoundaries.Length == 30, "제13장 표 13-1~13-3 서비스수준 경계 30건");
        foreach (var line in pedestrianBoundaries)
        {
            var row = line.Split(',');
            var facility = (PedestrianFacility)int.Parse(row[1]);
            var boundaryResult = PedestrianAnalysis.Calculate(new()
            {
                Facility = facility, Direct = facility != PedestrianFacility.Walkway,
                Width = double.Parse(row[2], System.Globalization.CultureInfo.InvariantCulture),
                People = double.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture),
            });
            Check(boundaryResult.Los == row[4], $"제13장 {row[0]} 서비스수준 경계");
        }
        if (args.Length == 1)
        {
            for (var i = 1; i <= 6; i++)
            {
                var file = Path.Combine(args[0], $"pedestrian-example-{i}.khca26");
                var input = PedestrianExamples.Load(i);
                PedestrianFiles.Write(file, input);
                Check(PedestrianFiles.IsPedestrian(file) && PedestrianFiles.Read(file) == input, "제13장 프로젝트 저장 및 재열기");
            }
        }
        Console.WriteLine("제13장 보행자시설 운영·계획설계 6개 예제 검증");
        return pedestrianCases;
    }
}
