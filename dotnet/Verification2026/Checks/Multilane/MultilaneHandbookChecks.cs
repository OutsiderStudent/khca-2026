using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunMultilaneHandbookChecks(string[] args)
    {
        MultilaneChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Multilane"));
        var multilaneOne = MultilaneAnalysis.Calculate(MultilaneExamples.Load(1));
        Check(multilaneOne.Type == MultilaneType.TypeI && multilaneOne.Los == "C", "제6장 예제 1 유형과 LOS");
        Near(multilaneOne.Density, 12.874235396921424, 1e-10, "공식 예제 1 밀도");
        Near(multilaneOne.Rows[0].Capacity, 4971.428571428572, 1e-8, "공식 예제 1 용량");
        Near(2000 * 3 * .87 * .95, 4959, .5, "편람 예제 1 인쇄 용량");
        var multilaneTwo = MultilaneAnalysis.Calculate(MultilaneExamples.Load(2));
        Check(multilaneTwo.Type == MultilaneType.TypeII && multilaneTwo.Los == "D", "제6장 예제 2 전체 LOS");
        Near(multilaneTwo.Speed, 74.63984871705385, 1e-10, "공식 예제 2 전체 조화평균 속도");
        Near(multilaneTwo.Rows[0].Speed, 75.65, 1e-8, "공식 예제 2 구간 1 속도");
        Near(multilaneTwo.Rows[1].Speed, 73.33421052631577, 1e-8, "공식 예제 2 구간 2 속도");
        Near(7 / (4 / 75.7 + 3 / 73.4), 74.7, .05, "편람 예제 2 인쇄 속도");
        var multilaneThree = MultilaneAnalysis.Calculate(MultilaneExamples.Load(3));
        Check(multilaneThree.Design is { LinkLanes: 3, SignalLanes: 4, Los: null }, "제6장 예제 3 필요 편도 차로 수");
        var multilaneFour = MultilaneAnalysis.Calculate(MultilaneExamples.Load(4));
        Check(multilaneFour.Design is { Los: "D" }, "제6장 예제 4 설계 LOS");
        Near(multilaneFour.Speed, 70.64632296707204, 1e-10, "공식 예제 4 평균 통행속도");
        Near(multilaneFour.Design!.MaximumSpeed, 87.379925, 1e-10, "공식 예제 4 최대 통행속도");
        Near(multilaneFour.Design.LinkCapacity, 3902.4390243902444, 1e-8, "공식 예제 4 단로부 용량");
        Near(multilaneFour.Design.SignalCapacity, 3004.878048780488, 1e-8, "공식 예제 4 교차로 용량");
        Near(87.4 / (1 + .51 * Math.Pow(2421d / 3018, 3.55)), 70.9, .08, "편람 예제 4 인쇄 통행속도");
        var sides = MultilaneAnalysis.Calculate(MultilaneExamples.Load(4) with { PlanSignalLanes = 3 });
        Check(sides.Design!.SignalCapacity > multilaneFour.Design.SignalCapacity && sides.Design.LinkCapacity == multilaneFour.Design.LinkCapacity,
            "직진 접근 차로 독립");
        var fromAadt = MultilaneAnalysis.Calculate(MultilaneExamples.Load(4) with { DemandSource = HighwayDesignDemand.Aadt, Aadt = 46000, K = .1m, D = .5m });
        Check(fromAadt.Design == multilaneFour.Design, "AADT·K·D 환산");
        var roadTwo = MultilaneExamples.Load(2);
        var first = roadTwo.Segments[0];
        var at500 = MultilaneAnalysis.Calculate(roadTwo with { Segments = [first with { Volume = 950 }] });
        Check(at500.Rows[0].CarVolumeLoss == 0 && at500.Rows[0].TruckVolumeLoss == 0, "500대/시/차로 경계");
        Check(MultilaneAnalysis.Classify(roadTwo with { Segments = [first with { LengthKm = 2.99m }] }) == MultilaneType.Arterial, "제12장 분류 경계");
        Check(MultilaneAnalysis.Classify(roadTwo with { DesignSpeed = 100 }) == MultilaneType.Incompatible, "설계속도·신호 충돌");
        try
        {
            MultilaneAnalysis.Calculate(roadTwo with { Segments = [first with { GreenRatio = .55m }] });
            throw new Exception("제8장 별도 평가 신호 포함");
        }
        catch (InvalidDataException) { }

        var lanesFolder = Directory.CreateTempSubdirectory("khcm26-multilane-");
        try
        {
            var official = Path.Combine(lanesFolder.FullName, "유형2.khcs");
            string[] entries =
            [
                "2026KHCS", "다차로도로", "Name=공식 예제 2", "Mode=0", "DesignSpeed=80", "LaneWidthIdx=0", "SideWidthIdx=0",
                "PHF=0.95", "Heavy=5", "FullGrade=0", "LaneNoI=", "SignalDensity=0.33", "CriticalGC=",
                "SEG=구간 1|4.0|4|1900|2|6|2|1|140|0.75", "SEG=구간 2|3.0|4|2500|3|6|2|1|120|0.80",
            ];
            File.WriteAllLines(official, entries, new UTF8Encoding(false));
            var imported = MultilaneFiles.Read(official);
            Check(MultilaneFiles.IsMultilane(official) && imported.Segments.SequenceEqual(roadTwo.Segments), "공식 다차로도로 두 줄 헤더 및 소구간");
            Near(MultilaneAnalysis.Calculate(imported).Speed, multilaneTwo.Speed!.Value, 1e-12, "공식 파일 재계산");
            var project = Path.Combine(lanesFolder.FullName, "유형2.khcm26");
            MultilaneFiles.Write(project, imported);
            Check(MultilaneFiles.IsMultilane(project) && MultilaneFiles.Read(project).Segments.SequenceEqual(imported.Segments), "다차로도로 저장 및 재열기");
            var exported = Path.Combine(lanesFolder.FullName, "multilane-export.khcs");
            MultilaneFiles.WriteOfficial(exported, imported);
            var exportedInput = MultilaneFiles.Read(exported);
            Check(exportedInput.Segments.SequenceEqual(imported.Segments) &&
                exportedInput with { Segments = imported.Segments } == imported, "다차로도로 KHCS 형식 저장 및 재열기");
            if (args.Length == 1)
            {
                File.Copy(exported, Path.Combine(args[0], Path.GetFileName(exported)), true);
                File.Copy(official, Path.Combine(args[0], "multilane-example-2.khcs"), true);
                for (var number = 1; number <= 4; number++)
                    MultilaneFiles.Write(Path.Combine(args[0], $"multilane-example-{number}.khcm26"), MultilaneExamples.Load(number));
            }
        }
        finally { lanesFolder.Delete(true); }
        Console.WriteLine($"제6장 공식·편람 예제 4건 검증 · 유형 I 밀도 {multilaneOne.Density:F4} · 유형 II 속도 {multilaneTwo.Speed:F4} · 설계 {multilaneFour.Speed:F4}km/h");

        // Official KHCS beta engine results, independently exercised from the installer.
    }
}
