using Khcm.Edition2026;

namespace Khcm.Desktop;

internal interface IAnalysisSheetSource
{
    AnalysisSheet BuildAnalysisSheet();
}

internal static class FacilityAnalysisSheets
{
    internal static AnalysisSheet Connector(ConnectorResult value)
    {
        if (value.Procedure == ConnectorProcedure.InfluenceArea) return ConnectorFieldSheet.Build(value);
        var input = value.Input;
        var demand = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "교통류", "시간 교통량 (대/시)", "보정교통량 (pcph)", "중차량 보정계수" },
            Flow("본선", value.Main),
            Flow("연결로", value.Ramp),
        };
        if (value.Adjacent is { } adjacent) demand.Add(Flow("인접 연결로", adjacent));

        var checks = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "검토 대상", "교통량", "용량", "판정" },
        };
        foreach (var check in value.Checks)
            checks.Add([check.Name, new(check.Flow), new SheetCell(check.Capacity).AsResult(ResultMeasure.Supply), check.Pass ? "충족" : "미충족"]);

        var outcome = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "영향권 분석", "값", "단위" },
            new SheetCell[] { "영향권 차로 이용률", new(value.InfluenceRatio, Format: "0.000"), "" },
            new SheetCell[] { "영향권 차로 교통량", new(value.OuterLaneFlow, Format: "0"), "pcph" },
            new SheetCell[] { "유효 길이", new(value.EffectiveLength), "m" },
        };
        if (value.Density is double density) outcome.Add(["밀도", new SheetCell(density, Format: "0.00").AsResult(ResultMeasure.LowerInclusive), "승용차/km/차로"]);
        if (value.Design is { } design)
        {
            outcome.Add(["최소 길이", new(design.MinimumLength), "m"]);
            outcome.Add(["권장 길이", new(design.RecommendedLength), "m"]);
        }

        var geometry = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "시설 및 분석 조건", "값", "단위" },
            new SheetCell[] { "본선 / 연결로 차로 수", $"{input.MainLanes} / {input.RampLanes}", "차로" },
            new SheetCell[] { "본선 자유속도", new((double)input.MainSpeed), "km/h" },
            new SheetCell[] { "연결로 자유속도", new((double)input.RampSpeed), "km/h" },
            new SheetCell[] { "가·감속차로 길이", new((double)input.Length), "m" },
            new SheetCell[] { "인접 연결로", input.HasAdjacentRamp ? "있음" : "없음", "" },
            new SheetCell[] { "PHF", new((double)input.Phf, Format: "0.00"), "" },
        };
        if (input.HasAdjacentRamp) geometry.Add(["인접 연결로 거리", new((double)input.Distance), "m"]);
        if (input.UsesAadt)
        {
            geometry.Add(["계획 교통량 (본선 / 연결로)", $"{input.Main.Volume:N0} / {input.Ramp.Volume:N0}", "대/일"]);
            geometry.Add(["설계시간계수 K", new((double)input.K, Format: "0.00"), ""]);
            geometry.Add(["방향계수 D", new((double)input.D, Format: "0.00"), ""]);
        }

        return new("연결로 접속부 분석지", input.Name,
        [
            new SheetResult($"결과 요약 · 밀도 {FacilityReport.Measure(value.Density, 1, ResultMeasure.LowerInclusive)} 승용차/km/차로 · 서비스수준 {value.Los}"),
            new SheetFields([("가로명", input.Route), ("접속 형태", input.Type == ConnectorType.Merge ? "합류" : "분류"),
                ("분석 유형", input.Mode switch { HighwayMode.Operation => "운영분석", HighwayMode.Planning => "계획분석", _ => "설계" })]),
            new SheetHeading("시설 및 분석 조건", 0),
            new SheetTable(geometry, 1),
            new SheetHeading("교통류 보정", 0),
            new SheetTable(demand, 1),
            new SheetHeading("접속부 용량 검토", 0),
            new SheetTable(checks, 1),
            new SheetHeading("밀도 및 설계 길이", 0),
            new SheetTable(outcome, 1),
            CalculationSteps(HighwayReports.Explain(value)),
        ]) { GroupNumbers = true, KhcsExcelPrint = true };

        static SheetCell[] Flow(string label, ConnectorFlow flow) =>
            [label, new(flow.Hourly, Format: "0"), new(flow.Peak, Format: "0"), new(flow.HeavyVehicleFactor, Format: "0.000")];
    }

    internal static AnalysisSheet Weaving(WeavingResult value) => WeavingFieldSheet.Build(value);

    private static SheetTable CalculationSteps(CalculationDialog.Explanation explanation) => new(
    [
        new SheetCell[] { "계산 항목", "근거", "대입", "결과" },
        .. explanation.Steps.Select(step => (IReadOnlyList<SheetCell>)[step.Quantity, step.Basis, step.Substitution, step.Result]),
    ], 1);

    internal static AnalysisSheet Pedestrian(PedestrianInput input, PedestrianResult value) =>
        OtherFacilityReports.Pedestrian(input, value).Sheet();
}
