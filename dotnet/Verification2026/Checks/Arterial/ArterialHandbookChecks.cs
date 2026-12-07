using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunArterialHandbookChecks(string[] args)
    {
        ArterialChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Arterial"));
        for (var i = 1; i <= 3; i++)
        {
            var arterialInput = ArterialExamples.Load(i);
            var arterial = ArterialAnalysis.Calculate(arterialInput);
            var expectedTime = new[] { 395.2, 394.8, 300.8 }[i - 1];
            Near(arterial.Length, 2200, 1e-9, "제12장 예제 길이");
            Near(arterial.TravelTime, expectedTime, 1e-9, "제12장 편람 예제 평균통행시간");
            Near(arterial.Speed, 7920 / expectedTime, 1e-9, "제12장 편람 예제 평균통행속도");
            Check(arterial.Los == (i == 3 ? "C" : "D") && arterial.Thresholds.Count == 6, "제12장 서비스수준과 등급 기준");
            if (args.Length == 1)
            {
                var file = Path.Combine(args[0], $"arterial-example-{i}.khcm26");
                ArterialFiles.Write(file, arterialInput);
                Check(ArterialFiles.IsArterial(file), "제12장 프로젝트 형식");
                Near(ArterialAnalysis.Calculate(ArterialFiles.Read(file)).Speed, arterial.Speed, 1e-9, "제12장 저장 및 재열기");
            }
            Console.WriteLine($"제12장 예제 {i} · {arterial.TravelTime:F1}초 · {arterial.Speed:F4}km/h · LOS {arterial.Los}");
        }
    }
}
