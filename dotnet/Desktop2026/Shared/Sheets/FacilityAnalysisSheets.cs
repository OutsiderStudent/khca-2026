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
            checks.Add([check.Name, new(check.Flow), new(check.Capacity), check.Pass ? "충족" : "미충족"]);

        var outcome = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "영향권 분석", "값", "단위" },
            new SheetCell[] { "영향권 차로 이용률", new(value.InfluenceRatio, Format: "0.000"), "" },
            new SheetCell[] { "영향권 차로 교통량", new(value.OuterLaneFlow), "pcph" },
            new SheetCell[] { "유효 길이", new(value.EffectiveLength), "m" },
        };
        if (value.Density is double density) outcome.Add(["밀도", new(density), "pcpkm/ln"]);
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
            new SheetResult($"서비스수준 {value.Los}"),
        ]);

        static SheetCell[] Flow(string label, ConnectorFlow flow) =>
            [label, new(flow.Hourly), new(flow.Peak), new(flow.HeavyVehicleFactor, Format: "0.000")];
    }

    internal static AnalysisSheet Weaving(WeavingResult value)
    {
        var trials = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "길이 (m)", "엇갈림 속도 (km/h)", "비엇갈림 속도 (km/h)", "평균속도 (km/h)", "밀도 (pcpkm/ln)", "용량", "서비스수준" },
        };
        foreach (var trial in value.Trials)
            trials.Add([new(trial.Length), new(trial.WeavingSpeed), new(trial.NonweavingSpeed), new(trial.Speed),
                new(trial.Density), new(trial.Capacity), trial.Los]);
        var blocks = new List<SheetBlock>
        {
            new SheetHeading("수요 및 교통류 보정", 0),
            new SheetTable(
            [
                ["시간 교통량 (대/시)", "보정교통량 (pcph)", "엇갈림교통량 (pcph)", "엇갈림 비율", "중차량 보정계수"],
                [new(value.ObservedVolume), new(value.PeakVolume), new(value.WeavingVolume),
                 new(value.Ratio, Format: "0.000"), new(value.HeavyVehicleFactor, Format: "0.000")],
            ], 1),
            new SheetHeading("속도·밀도 및 길이 검토", 0),
            new SheetTable(trials, 1),
            new SheetResult($"서비스수준 {value.Selected.Los}"),
        };
        if (value.RecommendedLength is double recommended)
            blocks.Add(new SheetTable([["권장 길이", new(recommended), "m"]], 0));
        blocks.AddRange(value.Warnings.Select(warning => new SheetNote(warning)));
        return new("엇갈림구간 분석지", value.Input.Name, blocks);
    }

    internal static AnalysisSheet Pedestrian(PedestrianInput input, PedestrianResult value)
    {
        var facility = input.Facility switch
        {
            PedestrianFacility.Walkway => "보행자도로",
            PedestrianFacility.Stairway => "계단",
            _ => "대기공간",
        };
        var rows = new List<IReadOnlyList<SheetCell>> { new SheetCell[] { "분석 항목", "값", "단위" } };
        if (input.Facility != PedestrianFacility.WaitingArea)
        {
            if (!input.Direct)
                Add(input.Facility == PedestrianFacility.Stairway ? "손잡이 점유 폭" : "방해물 점유 폭",
                    input.Obstruction, "m");
            Add(input.Mode == PedestrianMode.Design ? "필요 유효폭" : "유효폭", value.EffectiveWidth, "m");
        }
        Add("보행교통류율", value.Flow, "인/분/m");
        if (input.Mode == PedestrianMode.Operation && input.Facility != PedestrianFacility.WaitingArea)
            rows.Insert(1, [input.Direct ? "입력 유효폭" : "실제 폭", new(input.Width, Format: "0.00"), "m"]);
        Add("설계 보행교통류율", value.ServiceFlow, "인/분/m");
        Add("보행자당 점유공간", value.SpacePerPerson, "㎡/인");
        Add("보행밀도", value.Density, "인/㎡");
        Add("대기공간 면적", value.Area, "㎡");
        Add("최소 실제폭", value.RequiredWidth, "m");
        Add("필요 대기공간 면적", value.RequiredArea, "㎡");
        Add("권장 대기공간 면적", value.RecommendedArea, "㎡");

        return new($"{facility} 분석지", input.Name,
        [
            new SheetHeading("조사 및 시설 조건", 0),
            new SheetTable(
            [
                [input.Mode == PedestrianMode.Design ? "계획 보행자 수 (인)" : "관측 보행자 수 (인)", "집계 시간 (분)"],
                [new(input.People), new(input.PeakMinutes)],
            ], 1),
            new SheetHeading("보행 효과척도 및 설계 결과", 0),
            new SheetTable(rows, 1),
            new SheetResult($"{(input.Mode == PedestrianMode.Design ? "목표 서비스수준" : "서비스수준")} {value.Los}"),
        ]);

        void Add(string label, double? number, string unit)
        {
            if (number is double entered) rows.Add([label, new(entered, Format: "0.00"), unit]);
        }
    }
}
