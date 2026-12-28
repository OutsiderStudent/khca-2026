using System.Text;
using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void RunWeavingHandbookChecks(string[] args)
    {
        FacilityTableChecks.Run(new WeavingTable());
        var weaveDesignInput = WeavingExamples.Load(1);
        var weaveDesign = WeavingAnalysis.Calculate(weaveDesignInput);
        var betaLength = weaveDesign.Trials.Single(trial => trial.Length == 200);
        Near(betaLength.Density, 19.602863980941024, 1e-9, "제4장 내보낸 동일 파일의 베타 목표 LOS 최소 길이 밀도");
        Near(betaLength.Capacity, 6366.666666666667, 1e-9, "제4장 내보낸 동일 파일의 베타 200m 용량");
        Check(weaveDesign.Input.TypeLabel == "A1-c" && weaveDesign.DensityOnlyLength == 200 && weaveDesign.RecommendedLength == 300,
            "제4장 예제 1 밀도 기준 공식 결과와 용량을 함께 적용한 편람 길이");
        var trial200 = weaveDesign.Trials.Single(row => row.Length == 200);
        Near(trial200.Density, 19.602863980941024, 1e-10, "공식 KHCS 예제 1의 200m 밀도");
        Near(trial200.Capacity, 6366.666666666667, 1e-8, "공식 KHCS 예제 1의 200m 용량");
        Check(trial200.Capacity < weaveDesign.PeakVolume && weaveDesign.Selected.Capacity >= weaveDesign.PeakVolume &&
            weaveDesign.Selected.Los == "D", "표 4-1 용량과 목표 D");
        Check(weaveDesign.DesignCandidateStatus(trial200) == "용량 초과 · 채택 제외" &&
            weaveDesign.DesignCandidateStatus(weaveDesign.Selected) == "권장" && weaveDesign.Selected.Length == 300 &&
            weaveDesign.Warnings.Any(note => note.Contains("200m") && note.Contains("용량 초과") && note.Contains("채택 제외")),
            "엇갈림 예제 1의 공용 표 판정과 화면·분석지 안내");
        Check(WeavingAnalysis.Calculate(weaveDesignInput with { Maximum = 200, Minimum = 200 }).RecommendedLength is null,
            "밀도만 충족할 때 권장하지 않음");
        Check(WeavingAnalysis.Calculate(weaveDesignInput with { Entry = 3000, Exit = 1000 }).RecommendedLength is null,
            "적용 한계 초과 설계안 제외");
        var weave120 = WeavingAnalysis.Calculate(weaveDesignInput with { DesignSpeed = 120 });
        var weave100 = WeavingAnalysis.Calculate(weaveDesignInput with { DesignSpeed = 100 });
        Near(weave120.Trials[0].Capacity, weave100.Trials[0].Capacity!.Value * 2300 / 2200, 1e-8, "120 km/h 적용 비율");
        Check(WeavingAnalysis.Calculate(weaveDesignInput with { LaneWidth = 2.75m }).Trials[0].Capacity <
            weaveDesign.Trials[0].Capacity, "좁은 차로 용량 보정");
        foreach (var (mainUp, mainDown, rampUp, rampDown, label) in new[]
            { (2,2,1,1,"A1-a"), (4,4,2,2,"A2-b"), (5,4,1,2,"B1-c"), (4,5,2,1,"B2-c") })
        {
            var candidate = weaveDesignInput with { MainUp = mainUp, MainDown = mainDown, RampUp = rampUp, RampDown = rampDown };
            Check(candidate.TypeLabel == label && WeavingAnalysis.Calculate(candidate).Trials[0].Capacity > 0, $"형상 분류·용량표 {label}");
        }

        var weaveOperating = WeavingAnalysis.Calculate(WeavingExamples.Load(2));
        Check(weaveOperating.Input.TypeLabel == "B1-b" && weaveOperating.Selected.Los == "D", "공식 KHCS 예제 2 LOS");
        Near(weaveOperating.Selected.Density, 20.56742825008912, 1e-10, "공식 KHCS 예제 2 밀도");
        Near(weaveOperating.Selected.Speed, 76.17221986224158, 1e-10, "공식 KHCS 예제 2 평균속도");
        var mainObserved = WeavingAnalysis.Calculate(WeavingExamples.Load(2) with { ObservedWeaving = 50, ObservedNonweaving = 50 });
        Near(mainObserved.Selected.Density, mainObserved.PerLane / 50, 1e-10, "본선–연결로 관측속도 경로");

        var weaveRamp = WeavingExamples.Load(3);
        var withSpeed = WeavingAnalysis.Calculate(weaveRamp);
        var withoutSpeed = WeavingAnalysis.Calculate(weaveRamp with { ObservedSpeed = null });
        Near(withSpeed.PeakVolume, 2321.0526315789475, 1e-10, "공식 KHCS 예제 3 환산교통량");
        Near(withSpeed.Selected.Density, 21.100478468899524, 1e-10, "공식 KHCS 예제 3 관측속도 밀도");
        Check(withSpeed.Selected.Los == "D" && withoutSpeed.Selected is { Los: "D", Density: null }, "연결로 예제 3의 두 판정 경로");
        Check(WeavingAnalysis.Calculate(weaveRamp with { RampTwo = 3000 }).Selected is { Los: "F", Density: null }, "3,000 초과");
        Check(WeavingAnalysis.Calculate(weaveRamp with { Phf = 1, Middle = 0, RampOne = 1500, RampTwo = 1500,
            ObservedSpeed = null }).Selected.Los == "E", "3,000 경계");

        var weavingFolder = Directory.CreateTempSubdirectory("khcm26-weaving-");
        try
        {
            var official = Path.Combine(weavingFolder.FullName, "설계.khcs");
            var saved = Path.Combine(weavingFolder.FullName, "설계.khca26");
            string[] entries =
            [
                "2026KHCS-WEAVING|v1", "SectionName=공식 예제 1", "Facility=0", "Mode=1", "DesignSpeed=0", "TargetLOS=1",
                "NMU=4", "NMD=4", "NRU=1", "NRD=1", "WeavingLength=300", "MinLength=150", "MaxLength=400",
                "DesignStep=100", "LaneWidth=3.5", "Lateral=1.5", "VMT=5500", "VMI=600", "VMO=700", "VRT=0", "PHF=0.92",
            ];
            File.WriteAllLines(official, entries, new UTF8Encoding(true));
            var imported = WeavingFiles.Read(official);
            Check(WeavingFiles.IsWeaving(official) && imported.Mode == WeavingMode.Design &&
                WeavingAnalysis.Calculate(imported).RecommendedLength == 300, "공식 엇갈림 파일 형식");
            WeavingFiles.Write(saved, imported);
            Check(WeavingFiles.IsWeaving(saved) && WeavingFiles.Read(saved) == imported, "엇갈림 프로젝트 저장 및 재열기");
            var exported = Path.Combine(weavingFolder.FullName, "weaving-export.khcs");
            WeavingFiles.WriteOfficial(exported, imported with { PassengerPercent = 100m });
            Check(WeavingFiles.Read(exported) == (imported with { PassengerPercent = 100m }), "엇갈림 KHCS 형식 내보내기·재열기");
            var rampDraft = weaveRamp with { RampOneLanes = 2, PassengerPercent = 90 };
            WeavingFiles.WriteOfficial(saved = Path.Combine(weavingFolder.FullName, "two-ramp.khcs"), rampDraft);
            var rampInput = WeavingFiles.Read(saved);
            Check(rampInput.RampOneLanes == 2 && rampInput.PassengerPercent == 90, "엇갈림 전체 입력 보존");
            try
            {
                WeavingAnalysis.Calculate(rampInput);
                throw new Exception("편람 제4장의 2차로를 초과한 조합에서 밀도 계산");
            }
            catch (InvalidDataException error) when (error.Message.Contains("전체 2차로")) { }
            if (args.Length == 1)
            {
                File.Copy(exported, Path.Combine(args[0], "weaving-export.khcs"), true);
                File.Copy(official, Path.Combine(args[0], "weaving-example-1.khcs"), true);
                for (var number = 1; number <= 3; number++)
                    WeavingFiles.Write(Path.Combine(args[0], $"weaving-example-{number}.khca26"), WeavingExamples.Load(number));
                WeavingFiles.Write(Path.Combine(args[0], "weaving-example-3-no-speed.khca26"), weaveRamp with
                    { Name = "예제 3 · 관측속도 미입력", ObservedSpeed = null });
            }
        }
        finally { weavingFolder.Delete(true); }
        WeavingChecks.Run(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Weaving"));
        Console.WriteLine($"제4장 검증 통과 · 예제 1 권장 {weaveDesign.RecommendedLength}m / 밀도 {weaveDesign.Selected.Density:F4} / 용량 {weaveDesign.Selected.Capacity:F2} · 예제 2 밀도 {weaveOperating.Selected.Density:F4} · 예제 3 밀도 {withSpeed.Selected.Density:F4}");

        Near(DensityUsingPrintedSpeeds(1413, 5978, 5, 53.61, 77.85), 20.63, .01, "편람 예제 1 300m 인쇄 풀이");
    }
    private static double DensityUsingPrintedSpeeds(double weaving, double nonweaving, int lanes, double sw, double snw) =>
            (weaving / sw + nonweaving / snw) / lanes;
}
