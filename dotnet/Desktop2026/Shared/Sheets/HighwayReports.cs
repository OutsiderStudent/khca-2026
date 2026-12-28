using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class HighwayReports
{
    internal static FacilityReport Basic(HighwayResult value, DateTime? analyzedAt = null)
    {
        var input = value.Input;
        var report = new FacilityReport("고속도로 기본구간 용량 및 서비스수준", input.Name);
        report.SheetLayout = () => HighwayFieldSheet.Build(value, analyzedAt);
        report.Section("도로 및 교통 조건", ("설계속도", input.DesignSpeed, "km/h", "0"),
            ("편도 차로수", input.Lanes, "차로", "0"), ("교통량", (double)input.Volume, "대/시", "0"),
            ("PHF", (double)input.Phf, "", "0.00"));
        report.ApplicableMeasures("보정계수",
            ("차로폭·측방여유폭 보정", value.WidthFactor, "표 2-1", "0.000", null),
            ("중차량 보정", value.HeavyVehicleFactor, "식 2-3", "0.000", null),
            ("터널 연장 보정", input.Tunnel ? value.TunnelFactor : null, "표 2-6", "0.000", null),
            ("차로폐쇄 보정", input.UsesWorkZone ? value.ClosureFactor : null, "표 2-14", "0.000", null),
            ("공사 연장 보정", input.UsesWorkZone ? value.WorkLengthFactor : null, "표 2-15", "0.000", null),
            ("기상 보정", input.Weather != HighwayWeather.Clear ? value.WeatherFactor : null, "표 2-20", "0.000", null),
            ("야간 보정", input.Night ? value.NightFactor : null, "표 2-20", "0.000", null));
        report.Measures("용량 및 효과척도", ("차로당 기본 용량", value.BaseCapacity, "승용차/시/차로", "0", ResultMeasure.Supply),
            ("보정 용량", value.Capacity, "대/시", "0", ResultMeasure.Supply), ("첨두 교통류율", value.PeakFlow, "대/시", "0", null),
            ("V/c", value.VolumeCapacityRatio, "", "0.00", ResultMeasure.LowerInclusive), ("밀도", value.EstimatedDensity, "승용차/km/차로", "0.0", ResultMeasure.LowerInclusive));
        report.Step("기본 용량", "제2장 2.2.1절", $"설계속도 {input.DesignSpeed:N0} km/h",
            $"{value.BaseCapacity:N0} 승용차/시/차로");
        report.Step("교통류 보정", "식 2-3", $"차로폭·측방여유 {Value(value.WidthFactor, "0.000")} · 중차량 {Value(value.HeavyVehicleFactor, "0.000")}",
            $"첨두 {Value(value.PeakFlow, "0")} 대/시");
        var capacityLanes = value.Design?.RequiredLanes ?? (input.UsesWorkZone ? input.OpenLanes : input.Lanes);
        var laneLabel = input.UsesWorkZone ? "개방" : "편도";
        var capacityBasis = input.UsesWorkZone ? "식 2-11" : input.Tunnel ? "식 2-4" : "제2장 용량 산정";
        report.Step("보정 용량", capacityBasis, $"{value.BaseCapacity:N0} × {laneLabel} {capacityLanes:N0} 차로 × 적용 보정계수",
            $"{Measure(value.Capacity, 0, ResultMeasure.Supply)} 대/시");
        report.Step("교통량 대 용량비", "표 2-7", $"{Value(value.PeakFlow, "0")} ÷ {Measure(value.Capacity, 0, ResultMeasure.Supply)}",
            Measure(value.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive));
        if (value.Design is { } design)
        {
            report.Measures("필요 차로수", ("중방향 설계시간 교통량", design.Ddhv, "대/시", "0", null),
                ("차로당 서비스 교통량", design.ServiceFlowPerLane, "대/시/차로", "0", ResultMeasure.Supply),
                ("산정 차로 수 (올림 전)", design.ExactLanes, "차로", "0.00", null), ("필요 편도 차로", design.RequiredLanes, "차로", "0", null));
            report.Step("필요 편도 차로", "식 2-10", $"{Value(design.Ddhv, "0")} ÷ {Measure(design.ServiceFlowPerLane, 0, ResultMeasure.Supply)}",
                $"{Value(design.ExactLanes)} → {Value(design.RequiredLanes, "0")} 차로");
        }
        if (value.Planning is { } plan)
            report.Measures("장래 운영 및 확장 시기", ("장래 교통량", plan.Future.Volume, "대/시", "0", null),
                ("장래 밀도", plan.Future.EstimatedDensity, "승용차/km/차로", "0.0", ResultMeasure.LowerInclusive),
                ("확장 기준 서비스 교통량", plan.ExpansionServiceFlow, "대/시", "0", ResultMeasure.Supply),
                ("확장 기준 도달", plan.YearsToExpansion, "년", "0.0", null));
        report.Step("밀도 및 등급", "표 2-7", $"V/c {Measure(value.VolumeCapacityRatio, 2, ResultMeasure.LowerInclusive)}", $"{Measure(value.EstimatedDensity, 1, ResultMeasure.LowerInclusive)} · {value.Grade}");
        report.Finish(value.Design is { } planned ? $"필요 편도 {planned.RequiredLanes:N0} 차로 · 목표 서비스수준 {input.TargetLevel}" :
            $"밀도 {Measure(value.EstimatedDensity, 1, ResultMeasure.LowerInclusive)} 승용차/km/차로 · 서비스수준 {value.Grade}");
        return report;
    }

    internal static FacilityReport Corridor(CorridorResult value)
    {
        var report = new FacilityReport("고속도로 종합분석", value.Input.Name);
        report.Table("소구간 수요, 용량 및 서비스수준", [
            new SheetCell[] { "소구간", "수요 (승용차/시)", "용량 (승용차/시)", "독립 밀도", "평가 밀도", "LOS", "필요 차로" },
            .. value.Rows.Select(row => (IReadOnlyList<SheetCell>)[$"{row.Index} · {row.Segment.Name}", new(row.Demand, Format: "0"),
                new SheetCell(row.Capacity, Format: "0").AsResult(ResultMeasure.Supply), new SheetCell(row.IndependentDensity, Format: "0.0").AsResult(ResultMeasure.LowerInclusive), new SheetCell(row.Density, Format: "0.0").AsResult(ResultMeasure.LowerInclusive), row.Los, new(row.RequiredLanes, Format: "0")]),
        ]);
        report.Step("소구간 평가", "제5장 3절 및 4절", "기본구간·접속부·엇갈림의 조건과 밀도 기준", $"평가 {value.Rows.Count}개");
        if (value.BottleneckDischarge.HasValue)
        {
            report.Table("혼잡 연계 및 대기행렬", [
                new SheetCell[] { "구간", "통과량 (승용차/시)", "충격파 속도 (km/h)", "도달 (분)", "대기행렬 (m)" },
                ..value.Rows.Select(row => (IReadOnlyList<SheetCell>)[new(row.Index), new(row.AdjustedFlow, Format: "0"),
                    new(row.WaveSpeed, Format: "0.0"), new(row.ArrivalMinute), new(row.QueueLengthM, Format: "0")]),
            ]);
            report.Step("병목 방출과 혼잡 전이", "제5장 5.5절 · 표 5-3",
                $"방출량 {Value(value.BottleneckDischarge, "0")} 승용차/시", $"대기행렬 {Value(value.QueueLengthM, "0")} m");
        }
        report.Step("노선 평가", "제5장 종합분석", "소구간별 평가 중 최저 서비스수준", value.Los);
        IReadOnlyList<string> notes = value.BottleneckDischarge.HasValue
            ? ["충격파 속도는 진행 방향을 양수, 상류 방향을 음수로 표시합니다.", .. value.Warnings]
            : value.Warnings;
        report.Finish($"최대 평가 밀도 {Measure(value.Rows.Max(row => row.Density), 1, ResultMeasure.LowerInclusive)} 승용차/km/차로 · 노선 최저 서비스수준 {value.Los}",
            string.Join(Environment.NewLine, notes));
        return report;
    }

    internal static FacilityReport Diamond(DiamondInput input, DiamondResult value, DateTime? analyzedAt = null, DiamondPairResult? pair = null)
    {
        var report = new FacilityReport("연결로–일반도로 결합부 서비스수준", input.Name);
        report.UseLandscape();
        report.SheetLayout = () => DiamondFieldSheet.Build(input, value, analyzedAt, pair);
        report.Table("차로군 용량 및 제어지체", [
            new SheetCell[] { "차로군", "교통량 (대/시)", "유효녹색 (초)", "용량 (대/시)", "포화도", "균일지체", "증분지체", "초기대기지체", "지체 (초/대)" },
            ..value.Groups.Select(group => (IReadOnlyList<SheetCell>)[$"{DiamondAnalysis.LegName(group.Group.Leg)}-{group.Group.Code}",
                new(group.Group.Demand, Format: "0"), new(group.EffectiveGreen), new SheetCell(group.Capacity, Format: "0").AsResult(ResultMeasure.Supply),
                new SheetCell(group.Saturation, Format: "0.00").AsResult(ResultMeasure.LowerInclusive), new(group.UniformDelay), new(group.IncrementalDelay), new(group.QueueDelay), new SheetCell(group.Delay, Format: "0.0").AsResult(ResultMeasure.LowerInclusive)]),
        ]);
        report.Table("기종점 이동류",
        [
            new SheetCell[] { "이동류", "보정교통량 (대/시)", "지체 (초/대)", "LOS" },
            ..value.Routes.Select(route => (IReadOnlyList<SheetCell>)(route.Demand > 0
                ? [route.Code, new(route.Demand, Format: "0"), new SheetCell(route.Delay, Format: "0.0").AsResult(ResultMeasure.LowerInclusive), new(route.Los)]
                : new SheetCell[] { route.Code, "—", "—", "—" })),
        ]);
        foreach (var group in value.Groups.Where(group => group.Group.Demand > 0))
        {
            var label = $"{DiamondAnalysis.LegName(group.Group.Leg)}-{group.Group.Code}";
            report.Step($"{label} 유효녹색·용량", "제9장 차로군 용량",
                $"녹색손실 {Value(group.GreenLoss)} 초 · 유효녹색 {Value(group.EffectiveGreen)} 초 · 포화교통류율 {Value(group.Group.SaturationFlow, "0")} 대/시",
                $"{Measure(group.Capacity, 0, ResultMeasure.Supply)} 대/시");
            report.Step($"{label} 제어지체", "제9장 차로군 제어지체",
                $"{Value(group.UniformDelay, "0.0")} + {Value(group.IncrementalDelay, "0.0")} + {Value(group.QueueDelay, "0.0")} 초/대",
                $"{Measure(group.Delay, 1, ResultMeasure.LowerInclusive)} 초/대");
        }
        report.Step("기종점 평균제어지체", "제9장 결합부 분석", "이동류별 지체 × 교통량의 합 ÷ 총교통량",
            $"{Measure(value.Delay, 1, ResultMeasure.LowerInclusive)} 초/대");
        report.Finish($"평균제어지체 {Measure(value.Delay, 1, ResultMeasure.LowerInclusive)} 초/대 · 서비스수준 {value.Los}", string.Join(Environment.NewLine, value.Notices));
        return report;
    }

    internal static CalculationDialog.Explanation Explain(ConnectorResult value) =>
        new("연결로 접속부", value.Input.Name,
        [
            new("보정 교통량", "제3장 승용차 환산", "시간 교통량 ÷ (PHF × 중차량 보정계수)",
                $"본선 {Value(value.Main.Peak, "0")} · 연결로 {Value(value.Ramp.Peak, "0")} 승용차/시"),
            ..value.Checks.Select(check => new CalculationDialog.Step(check.Name + " 용량 검토", "제3장 접속부 용량",
                $"{Value(check.Flow, "0")} ≤ {Measure(check.Capacity, 0, ResultMeasure.Supply)} 승용차/시", check.Pass ? "충족" : "한계 도달")),
            ..(value.Procedure == ConnectorProcedure.InfluenceArea ? new CalculationDialog.Step[]
            {
                new("영향권 교통량", "제3장 합류·분류 모형", $"영향권 이용률 {Value(value.InfluenceRatio, "0.000")}", $"{Value(value.OuterLaneFlow, "0")} 승용차/시"),
                new("밀도와 서비스수준", value.Input.Type == ConnectorType.Merge ? "식 3-25 · 표 3-3" : "식 3-26 · 표 3-3",
                    $"유효 길이 {Value(value.EffectiveLength, "0")} m 및 영향권 교통량", $"{Measure(value.Density, 1, ResultMeasure.LowerInclusive)} · LOS {value.Los}"),
            } : []),
            ..(value.Design is { } design ? new CalculationDialog.Step[]
            {
                new("가속차로 길이 검토", "제3장 가속차로 설계", $"최소 길이 {Value(design.MinimumLength, "0.0")} m",
                    $"{Value(design.RecommendedLength, "0")} m"),
            } : []),
        ]);

    internal static CalculationDialog.Explanation Explain(WeavingResult value) =>
        new("엇갈림구간", value.Input.Name,
        [
            new("수요 보정", "제4장 교통류 보정", $"관측 {Value(value.ObservedVolume, "0")} 대/시, 중차량 보정 {Value(value.HeavyVehicleFactor, "0.000")}",
                $"{Value(value.PeakVolume, "0")} 승용차/시"),
            new("엇갈림 비율", "제4장 교통류 모형",
                $"{Value(value.WeavingVolume, "0")} ÷ {Value(value.PeakVolume, "0")}", Value(value.Ratio, "0.000")),
            new("교통류별 속도", "제4장 속도 모형", $"길이 {Value(value.Selected.Length, "0")} m · 엇갈림 비율 {Value(value.Ratio, "0.000")}",
                $"엇갈림 {Value(value.Selected.WeavingSpeed, "0.0")} · 비엇갈림 {Value(value.Selected.NonweavingSpeed, "0.0")} km/h"),
            new("밀도와 서비스수준", "표 4-5", $"길이 {Value(value.Selected.Length, "0")} m · 속도 {Value(value.Selected.Speed, "0.0")} km/h",
                $"{Measure(value.Selected.Density, 1, ResultMeasure.LowerInclusive)} · LOS {value.Selected.Los}"),
            ..(value.RecommendedLength is double recommend ? new CalculationDialog.Step[]
            {
                new("설계 길이 채택", "제4장 예제 1", "목표 서비스수준과 용량을 동시에 충족하는 최소 길이",
                    $"{Value(recommend, "0")} m"),
            } : []),
        ], Note: string.Join(Environment.NewLine, value.Warnings));
}
