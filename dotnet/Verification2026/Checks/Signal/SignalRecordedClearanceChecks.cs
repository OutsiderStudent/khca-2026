using Khcm.Edition2026;

internal static partial class VerificationRunner
{
    private static void CheckRecordedClearance()
    {
        var baseline = SignalExamples.ManualCombinedLeft(full: true);
        const SignalDirection west = SignalDirection.Westbound;
        var arrival = baseline.Stages.Where(stage => stage.For(west).HasFlag(SignalTurn.Through)).Sum(stage => stage.Green) / baseline.Cycle;
        var input = baseline with
        {
            Name = "합성 적색 종료 및 원형녹색 비보호",
            CrossRoadA = "", CrossRoadB = "", CrossRoadC = "",
            SurveyDateOmitted = true, SurveyWindow = new("", ""),
            Approaches = baseline.Approaches.Select(approach => approach.Direction == west
                ? approach with { GreenArrival = arrival } : approach).ToArray(),
            Stages = baseline.Stages.Select((stage, i) => stage with
            {
                RedDuringYellow = stage.Permissions.Select(permission => permission.Direction).Order().ToArray(),
                ImplicitCombinedLeft = i == 1 ? [west] : null,
            }).ToArray(),
        };
        var output = Directory.CreateTempSubdirectory("khca-signal-clearance-");
        try
        {
            var exchange = Path.Combine(output.FullName, "synthetic.khcs");
            var project = Path.Combine(output.FullName, "synthetic.khca26");
            SignalFiles.WriteOfficial(exchange, input);
            var imported = SignalFiles.Read(exchange);
            Check(imported.Stages[1].ImplicitCombinedLeft?.SequenceEqual([west]) == true &&
                imported.Stages[1].For(west).HasFlag(SignalTurn.Left) &&
                imported.Approaches.Single(approach => approach.Direction == west).GreenArrival == arrival,
                "원형녹색 비보호 좌회전과 균일 도착률 가져오기");
            SignalFiles.Write(project, imported);
            var reopened = SignalFiles.Read(project);
            var exported = Path.Combine(output.FullName, "reopened.khcs");
            SignalFiles.WriteOfficial(exported, reopened);
            var roundtrip = SignalFiles.Read(exported);
            Check(reopened.SurveyDateOmitted && roundtrip.SurveyDateOmitted &&
                roundtrip.SurveyWindow is { Start: "", End: "" } &&
                roundtrip.CrossRoadA == "" && roundtrip.CrossRoadB == "" && roundtrip.CrossRoadC == "" &&
                File.ReadLines(exported).Contains("SurveyDate|"),
                "원본 조사일시와 도로명 공란을 자체 파일과 KHCS에 보존");
            Check(roundtrip.Cycle == input.Cycle && roundtrip.Stages.Zip(input.Stages).All(pair =>
                pair.First.RedDuringYellow?.SequenceEqual(pair.Second.RedDuringYellow!) == true),
                "황색 구간의 원본 적색 표시 저장 및 KHCS 왕복");
            Near(SignalAnalysis.Calculate(roundtrip).Delay, SignalAnalysis.Calculate(baseline).Delay!.Value,
                1e-10, "표 8-12 및 부록 D 균일도착 유효시간");
            var through = new SignalStage { Permissions = [new(west, SignalTurn.Through)] };
            Check(SignalAnalysis.ThroughGreenContinues([through, through], west, 0) &&
                !SignalAnalysis.ThroughGreenContinues([through with { RedDuringYellow = [west] }, through], west, 0),
                "별도 적색 표시가 계속 녹색을 끊음");
        }
        finally { output.Delete(recursive: true); }
    }
}
