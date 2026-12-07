using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunDiamondHandbookChecks(string[] args)
    {
        DiamondChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Diamond"));
        var diamondOneInput = DiamondExamples.Load(1);
        var diamondOne = DiamondAnalysis.Calculate(diamondOneInput);
        var diamondTwo = DiamondAnalysis.Calculate(DiamondExamples.Load(2));
        Near(diamondOne.Delay, 142.70150739678644, 1e-9, "제9장 예제 1 공식 베타 평균제어지체");
        Near(diamondOne.Delay, 142.7, .05, "제9장 예제 1 편람 평균제어지체");
        Check(diamondOne.Los == "E" && diamondOne.Groups.Count == 12, "제9장 예제 1 결합부 LOS와 전용 회전차로");
        Near(diamondOne.MaximumSaturation, 1.8574294974974095, 1e-9, "제9장 예제 1 최대 포화도");
        Near(diamondOne.Groups.Single(g => g.Group is { Leg: DiamondLeg.NorthRamp, Code: "LT" }).GreenLoss,
            2.6010797840431907, 1e-9, "제9장 예제 1 상류 대기행렬 손실");
        Near(diamondOne.Routes.Single(r => r.Code == "E").Delay, 515.9009689807871, 1e-9, "제9장 예제 1 두 교차로 통과 지체");
        Near(diamondTwo.Delay, 59.39540746756174, 1e-9, "제9장 예제 2 공식 베타 평균제어지체");
        Near(diamondTwo.Delay, 59.4, .05, "제9장 예제 2 편람 평균제어지체");
        Check(diamondTwo.Los == "C" && diamondTwo.Groups.Count(g => g.Group.Code == "TR") == 2, "제9장 예제 2 공용 우회전차로");
        Near(diamondTwo.Groups.Single(g => g.Group is { Leg: DiamondLeg.EastLink, Code: "TH" }).GreenLoss,
            29.08, 1e-9, "제9장 예제 2 하류 미사용 녹색시간");
        Check(DiamondAnalysis.CalculateBetaComparison(diamondOneInput with { LinkLength = 200 }).Groups.All(g => g.GreenLoss == 0),
            "제9장 200m 경계에서 두 교차로 독립 분석");
        var diamondChanged = DiamondAnalysis.Calculate(diamondOneInput with
            { BasicSaturationFlow = 2000, GreenExtension = 2.4, StartupLoss = 1.8 });
        Near(diamondChanged.Delay, 173.22210474893191, 1e-9, "제9장 조사조건 변경 파일 베타 평균제어지체");
        Check(diamondChanged.Los == "F", "제9장 조사조건 변경 파일 베타 서비스수준");
        for (var index = 0; index < diamondChanged.Groups.Count; index++)
        {
            Near(diamondChanged.Groups[index].Group.SaturationFlow, diamondOne.Groups[index].Group.SaturationFlow * 2000 / 2200,
                1e-9, "제9장 기본포화교통류율 설정 반영");
            Near(diamondChanged.Groups[index].EffectiveGreen, diamondOne.Groups[index].EffectiveGreen + .9,
                1e-9, "제9장 식 9-9 진행연장시간·출발손실시간 설정 반영");
        }
        var diamondExchangeFolder = Directory.CreateTempSubdirectory("khcm26-diamond-");
        try
        {
            var diamondSurvey = diamondOneInput with
            {
                SurveyTime = "15:45 ~ 16:00", Surveyor = "김조사", WestName = "서측", EastName = "동측",
                BasicSaturationFlow = 2000, GreenExtension = 2.4, StartupLoss = 1.8,
                Approaches = diamondOneInput.Approaches.Select(a => a.Leg == DiamondLeg.WestRoad
                    ? a with { UpstreamLinkLength = 280, CruiseSpeed = 75, KhcsDetails = new(BusStopDistance: 42, Pedestrians: 130) }
                    : a).ToArray(),
            };
            var official = Path.Combine(diamondExchangeFolder.FullName, "diamond-survey-export.khcs");
            var project = Path.ChangeExtension(official, ".khcm26");
            DiamondFiles.WriteOfficial(official, diamondSurvey);
            DiamondFiles.Write(project, DiamondFiles.Read(official));
            var reopened = DiamondFiles.Read(project);
            Check(reopened with { Approaches = diamondSurvey.Approaches, Signals = diamondSurvey.Signals } == diamondSurvey &&
                reopened.Approaches.SequenceEqual(diamondSurvey.Approaches) && reopened.Signals.SequenceEqual(diamondSurvey.Signals),
                "제9장 KHCS 교환과 조사 정보, 기하구조, 호환 자료의 저장·재열기");
            Near(DiamondAnalysis.Calculate(reopened).Delay, diamondChanged.Delay, 1e-9, "제9장 조사 정보 교환 후 지체");
            if (args.Length == 1)
            {
                Directory.CreateDirectory(args[0]);
                File.Copy(official, Path.Combine(args[0], Path.GetFileName(official)), overwrite: true);
                for (var number = 1; number <= 2; number++)
                    DiamondFiles.WriteOfficial(Path.Combine(args[0], $"diamond-export-{number}.khcs"), DiamondExamples.Load(number));
            }
        }
        finally { diamondExchangeFolder.Delete(true); }
        if (args.Length == 1)
        {
            Directory.CreateDirectory(args[0]);
            for (var i = 1; i <= 2; i++)
            {
                var file = Path.Combine(args[0], $"diamond-example-{i}.khcm26");
                var input = DiamondExamples.Load(i);
                DiamondFiles.Write(file, input);
                Check(DiamondFiles.IsDiamond(file), "제9장 프로젝트 종류 확인");
                Near(DiamondAnalysis.Calculate(DiamondFiles.Read(file)).Delay, DiamondAnalysis.Calculate(input).Delay, 1e-9,
                    "제9장 저장 및 다시 열기");
            }
        }
        Console.WriteLine($"제9장 예제 1·2 공식 베타 및 편람 검증 · {diamondOne.Delay:F4}초/대 {diamondOne.Los} · {diamondTwo.Delay:F4}초/대 {diamondTwo.Los}");
    }
}
