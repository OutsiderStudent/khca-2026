using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunTwoLaneHandbookChecks(string[] args)
    {
        FacilityTableChecks.Run(new TwoLaneTable());
        double[][] twoLaneReference =
        [
            [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
            [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
            [204.704021, 367.932064, 496.373803, 766.636629, 1081.051302],
            [204.704021, 367.932064, 496.373803, 766.636629, 1081.051302],
            [140.432422, 250.437819, 339.378352, 523.110771, 737.270214],
            [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
            [304.716981, 545.283019, 737.735849, 1138.679245, 1603.773585],
        ];
        TwoLaneChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "TwoLane"));
        var twoLane = Enumerable.Range(1, 7).Select(n => TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(n))).ToArray();
        for (var i = 0; i < twoLane.Length; i++)
            for (var j = 0; j < 5; j++)
                Near(twoLane[i].Rows[j].Flow, twoLaneReference[i][j], 1e-6, $"제7장 예제 {i + 1}의 {twoLane[i].Rows[j].Los} 서비스 교통량");
        Check(twoLane[0].Los is null && twoLane[1].Los == "C" && twoLane[3].Los == "D", "평지·경사지 서비스수준");
        Near(twoLane[1].Phf, .90, 1e-12, "예제 2 PHF");
        Near(twoLane[1].PeakFlow, 555.5555555555555, 1e-10, "예제 2 첨두 환산 교통류율");
        Near(twoLane[2].BothDirectionsHourly, 1086.068558, 1e-5, "예제 3 양방향 교통량");
        Near(twoLane[3].UphillSpeed, 48.30051560519374, 1e-10, "예제 4 평균 오르막속도");
        Check(twoLane[4].Los == "F" && twoLane[4].UphillSpeed is null && twoLane[4].Climbing is { Needed: true, InstallationLength: 925 },
            "예제 5 공식 KHCS F 판정 및 편람 오르막차로 길이");
        Check(twoLane[5].Lanes == 1 && TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(6) with { Target = 2 }).Lanes == 2, "예제 6 C·D 목표별 차로수");
        Near(twoLane[5].Rows[3].Lanes, .8744733734068997, 1e-10, "예제 6 D 목표 계산 차로수");
        Near(twoLane[6].ExpansionYears, 8.833217393544937, 1e-10, "예제 7 확장 완료");
        Near(twoLane[6].ConstructionStartYears, 4.8332173935449365, 1e-10, "예제 7 착수");
        Check(TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(5) with { TruckEndSpeed = null }).Climbing?.Needed is null, "표준트럭 자료 없이 확정 방지");
        Check(TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(5) with { TruckEndSpeed = 40 }).Climbing?.Needed == false, "유지 기준 속도 경계");
        Check(TwoLaneAnalysis.Calculate(TwoLaneExamples.Load(7) with { CurrentVolume = 1200, GrowthPercent = 0 }).ExpansionYears == 0, "이미 기준 도달");
        var widthCase = TwoLaneAnalysis.Calculate(new() { Width = 1, Clearance = 2, Passing = 2 });
        Near(widthCase.WidthFactor, .76, 1e-12, "차로폭·측방여유폭 교차표");
        Near(widthCase.Rows[1].Flow, 1700 * .38 * .76, 1e-9, "앞지르기 가능 구간별 서비스 교통량");
        var folderTwoLane = Directory.CreateTempSubdirectory("khcm26-two-lane-");
        try
        {
            var official = Path.Combine(folderTwoLane.FullName, "two-lane-example-4.khcs");
            File.WriteAllLines(official,
            [
                "2026KHCS-TWOLANE|v1", "SectionName=공식 형식 예제 4", "RouteName=일반국도", "Direction=상행",
                "StartKm=2.1", "EndKm=3", "Mode=0", "Terrain=1", "DesignSpeed=60", "LaneWidth=0", "SideClear=0", "Passing=0",
                "Grade=4", "GradeLength=900", "Volume=500", "PHF=0.85", "RatioLight=10", "RatioMiddle=5", "RatioHeavy=0.5",
                "Uphill=45", "AADT=", "FactorK=0.13", "FactorD=0.6", "TargetLOS=3", "CurVol=", "Growth=", "Constr=", "ExpansionLOS=3",
            ], new UTF8Encoding(true));
            var imported = TwoLaneFiles.Read(official);
            Check(TwoLaneFiles.IsTwoLane(official) && imported.Name == "공식 형식 예제 4" && imported.Route == "일반국도" &&
                imported.StartKm == 2.1 && TwoLaneAnalysis.Calculate(imported).Los == "D", "공식 형식 파일 헤더·구간 정보·재계산");
            var project = Path.Combine(folderTwoLane.FullName, "two-lane-example-5.khca26");
            TwoLaneFiles.Write(project, TwoLaneExamples.Load(5));
            Check(TwoLaneFiles.IsTwoLane(project) && TwoLaneFiles.Read(project) == TwoLaneExamples.Load(5), "2차로도로 저장 및 재열기");
            foreach (var (fileName, example) in new[] { ("two-lane-operation-export.khcs", imported), ("two-lane-planning-export.khcs", TwoLaneExamples.Load(7)) })
            {
                var exported = Path.Combine(folderTwoLane.FullName, fileName);
                TwoLaneFiles.WriteOfficial(exported, example);
                Check(TwoLaneFiles.Read(exported) == example, "2차로도로 운영·계획 KHCS 형식 저장 및 재열기");
                var result = TwoLaneAnalysis.Calculate(TwoLaneFiles.Read(exported));
                Near(result.Capacity, example.Mode == TwoLaneMode.Operation ? 1081.0513019285938 : 1603.7735849056603,
                    1e-9, "제7장 내보낸 동일 파일의 베타 용량");
                if (example.Mode == TwoLaneMode.Operation)
                    Check(result.Los == "D", "제7장 내보낸 동일 파일의 베타 운영 서비스수준");
                else
                {
                    Check(result.Rows[example.Target].Los == "D" && result.Lanes == 1,
                        "제7장 내보낸 동일 파일의 베타 계획 목표 서비스수준·필요 차로 수");
                    Near(result.Rows[example.Target].Lanes, 0.87447337340689968, 1e-9,
                        "제7장 내보낸 동일 파일의 베타 계획 필요 차로 수 산정값");
                }
                if (args.Length == 1) File.Copy(exported, Path.Combine(args[0], fileName), true);
            }
            if (args.Length == 1)
            {
                File.Copy(official, Path.Combine(args[0], Path.GetFileName(official)), true);
                for (var n = 1; n <= 7; n++)
                    TwoLaneFiles.Write(Path.Combine(args[0], $"two-lane-example-{n}.khca26"), TwoLaneExamples.Load(n));
            }
        }
        finally { folderTwoLane.Delete(true); }
        Console.WriteLine($"제7장 예제 7건 공식 계산 대조 · C/D/F · 오르막속도 {twoLane[3].UphillSpeed:F4} · 오르막차로 {twoLane[4].Climbing?.InstallationLength} m");
    }
}
