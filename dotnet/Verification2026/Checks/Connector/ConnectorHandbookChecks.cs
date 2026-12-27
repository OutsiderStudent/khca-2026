using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunConnectorHandbookChecks(string[] args)
    {
        FacilityTableChecks.Run(new ConnectorTable());
        var connectorOfficial = new[] { 16.346221964071503, 17.332500671651058, 22.22565, 21.68600541029435, 16.983774597476238 };
        var connectorGrades = new[] { "C", "D", "E", "D", "C" };
        for (var number = 1; number <= 5; number++)
        {
            var sample = ConnectorExamples.Load(number);
            var computed = ConnectorAnalysis.Calculate(sample);
            var expectedDensity = connectorOfficial[number - 1];
            if (number == 4)
            {
                // Printed Eq. 3-10 uses 4.00e-6 instead of KHCS 1.0's 4.30e-6.
                expectedDensity += .00589 * (computed.Main.Peak - computed.Ramp.Peak) * .0000003 * computed.Main.Peak;
            }
            Near(computed.Density, expectedDensity, 1e-10, $"제3장 예제 {number} 밀도 대조");
            Check(computed.Los == connectorGrades[number - 1], $"제3장 예제 {number} LOS");
            if (number == 5)
            {
                Check(computed.Design is { MinimumLength: 284, RecommendedLength: 300 }, "공식 KHCS 예제 5 가속차로 길이");
                var at250 = ConnectorAnalysis.Calculate(sample with { Mode = HighwayMode.Operation, Length = 250 });
                Check(at250.Los == "D" && at250.Density > 17, "정밀 계산에서 250m는 C 미달");
                Near(.2048 + .003185 * 847 + .005989 * 2394 - .00101 * 250, 16.99, .01,
                    "편람 예제 5에 인쇄된 중간값으로 250m 결과 재현");
            }
            Console.WriteLine($"제3장 예제 {number} · 밀도 {computed.Density:F4} · LOS {computed.Los} · 권장 길이 {computed.Design?.RecommendedLength}");
            if (args.Length == 1)
                ConnectorFiles.Write(Path.Combine(args[0], $"connector-example-{number}.khcm26"), sample);
        }

        // The printed solutions use rounded heavy-vehicle factors. Check the selected
        // lengths and the density equations with the unrounded flows used by the app.
        double[] handbookLengths = [220, 350, 225, 190];
        for (var number = 1; number <= handbookLengths.Length; number++)
        {
            var computed = ConnectorAnalysis.Calculate(ConnectorExamples.Load(number));
            Near(computed.EffectiveLength, handbookLengths[number - 1], 1e-12, $"제3장 예제 {number} 유효 길이");
            var density = computed.Input.Type == ConnectorType.Merge
                ? .2048 + .003185 * computed.Ramp.Peak + .005989 * computed.OuterLaneFlow - .00101 * computed.EffectiveLength
                : .5108 + .00589 * computed.OuterLaneFlow - .0043 * computed.EffectiveLength;
            Near(computed.Density, density, 1e-9, $"제3장 예제 {number} 식 3-25·26 결과");
        }

        var twoRamp = ConnectorAnalysis.Calculate(ConnectorExamples.Load(1) with { RampLanes = 2, SecondLength = 70 });
        Near(twoRamp.EffectiveLength, 510, 1e-12, "식 3B-2 유효 감속차로 길이");
        Near(twoRamp.InfluenceRatio, .450, 1e-12, "표 3B-2 2차로 연결로");
        Check(twoRamp.Checks[^1].Capacity == 3600, "표 3-2 2차로 연결로 용량");
        var twoRampMerge = ConnectorAnalysis.Calculate(ConnectorExamples.Load(2) with { RampLanes = 2, SecondLength = 60 });
        Near(twoRampMerge.InfluenceRatio, .600, 1e-12, "표 3B-1 2차로 연결로");
        Near(twoRampMerge.EffectiveLength, 760, 1e-12, "식 3B-1 유효 가속차로 길이");

        var atCapacity = ConnectorAnalysis.Calculate(ConnectorExamples.Load(3) with
            { Main = new(2600), Ramp = new(1800), Phf = 1 });
        Check(atCapacity is { Los: "F", Density: null } && !atCapacity.Checks[0].Pass, "용량 경계 LOS F");
        var noFit = ConnectorAnalysis.Calculate(ConnectorExamples.Load(3) with
            { Mode = HighwayMode.Design, Main = new(5000), Ramp = new(1000), Target = HighwayServiceLevel.C });
        Check(noFit is { Design.RecommendedLength: null, Los: "F" }, "길이 탐색 용량 초과");
        var directPlanning = ConnectorExamples.Load(3) with { Mode = HighwayMode.Planning, Main = new(2800, 10), Ramp = new(560, 4) };
        var aadtPlanning = directPlanning with { Demand = HighwayDesignDemand.Aadt, K = .1m, D = .7m, Main = new(40000, 10), Ramp = new(8000, 4) };
        Near(ConnectorAnalysis.Calculate(aadtPlanning).Density, ConnectorAnalysis.Calculate(directPlanning).Density!.Value, 1e-10,
            "식 3-27 AADT 환산과 DDHV 일치");

        var connectorDirectory = Directory.CreateTempSubdirectory("khcm26-connector-");
        try
        {
            var importedPath = Path.Combine(connectorDirectory.FullName, "설계.khcs");
            string[] lines =
            [
                "2026KHCS-CONNECTOR|v2", "SectionName=공식 예제 5", "RouteName=검증 노선", "Mode=2",
                "Type=0", "Arrange=1", "MainLane=1", "RampLane=0", "MainSpeed=100", "RampSpeed=70",
                "Accel=200", "AdjDist=300", "TargetLos=0", "Terrain=0", "Grade=", "GradeLen=", "PHF=0.94",
                "MainVol=4,500", "MainHv=,12,", "RampVol=780", "RampHv=0,5,0", "AdjVol=600", "AdjHv=0,5,0",
            ];
            File.WriteAllLines(importedPath, lines, new UTF8Encoding(true));
            var input = ConnectorFiles.Read(importedPath);
            Check(ConnectorFiles.IsConnector(importedPath) && input.Route == "검증 노선", "연결로 공식 형식과 메타데이터");
            Check(ConnectorAnalysis.Calculate(input).Design?.RecommendedLength == 300, "공식 입력에서 설계 검증");
            var saved = Path.Combine(connectorDirectory.FullName, "설계.khcm26");
            ConnectorFiles.Write(saved, input);
            Check(ConnectorFiles.IsConnector(saved) && ConnectorFiles.Read(saved) == input, "연결로 저장·재열기");
            var exported = Path.Combine(connectorDirectory.FullName, "connector-export.khcs");
            ConnectorFiles.WriteOfficial(exported, input);
            Check(ConnectorFiles.Read(exported) == input, "연결로 KHCS 형식 내보내기·재열기");
            var twoLaneImport = Path.Combine(connectorDirectory.FullName, "connector-two-lane.khcs");
            File.WriteAllLines(twoLaneImport, lines.Select(line => line == "RampLane=0" ? "RampLane=1" : line));
            var twoLaneDraft = ConnectorFiles.Read(twoLaneImport);
            Check(twoLaneDraft is { RampLanes: 2, SecondLengthMissing: true, Length: 200 }, "KHCS 2차로 연결로 보존");
            try
            {
                ConnectorAnalysis.Calculate(twoLaneDraft);
                throw new Exception("KHCS에 없는 L2를 추정하여 분석함");
            }
            catch (InvalidDataException error) when (error.Message.Contains("L2")) { }
            var boundary = ConnectorExamples.Load(2) with { Distance = 500 };
            Check(ConnectorAnalysis.Calculate(boundary).Adjacent is not null &&
                ConnectorAnalysis.Calculate(boundary with { Distance = 501 }).Adjacent is null, "편람 제3장 인접 연결로 500m 경계");
            if (args.Length == 1)
            {
                File.Copy(importedPath, Path.Combine(args[0], "connector-example-5.khcs"), true);
                File.Copy(exported, Path.Combine(args[0], "connector-export.khcs"), true);
            }
        }
        finally { connectorDirectory.Delete(true); }
        Console.WriteLine("제3장 예제 5건 · 2차로 연결로 부록 · AADT 환산 · 공식 가져오기 · 저장/재열기 검증 통과");
        ConnectorChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Connector"));
    }
}
