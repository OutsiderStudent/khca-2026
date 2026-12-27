using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class GeneralRoadReports
{
    internal static FacilityReport Multilane(MultilaneResult value, DateTime? analyzedAt = null)
    {
        var input = value.Input;
        var report = new FacilityReport("다차로도로 용량 및 서비스수준", input.Name);
        report.SheetLayout = () => MultilaneFieldSheet.Build(value, analyzedAt);
        report.Section("도로 및 교통 조건",
            ("설계속도", input.DesignSpeed, "km/h", "0"), ("제한속도", input.LimitSpeed, "km/h", "0"),
            ("차로폭", (double)input.LaneWidth, "m", "0.00"), ("측방여유", (double)input.Shoulder, "m", "0.00"),
            ("첨두시간계수", (double)input.Phf, "", "0.00"), ("중차량", (double)input.Heavy, "%", "0.00"));
        if (value.Design is { } design)
        {
            report.Step("첨두 설계 교통량", "제6장 계획·설계 조건",
                $"중방향 설계시간 교통량 {Value(design.Ddhv, "0")} 대/시 · PHF {Value((double)input.Phf)}",
                $"{Value(design.Peak, "0")} 대/시");
            report.Measures("첨두 교통량과 소요 차로",
                ("설계시간 교통량", design.Ddhv, "대/시", "0", null), ("첨두 설계 교통량", design.Peak, "대/시", "0", null),
                ("단로부 서비스 교통량", design.LinkService, "대/시/차로", "0", ResultMeasure.Supply), ("임계교차로 서비스 교통량", design.SignalService, "대/시/차로", "0", ResultMeasure.Supply),
                ("단로부 소요 차로", design.LinkLanes, "차로/방향", "0", null), ("임계교차로 소요 차로", design.SignalLanes, "차로/방향", "0", null));
            report.Step("소요 차로", "표 6-8·6-9", $"{Value(design.Peak, "0")} ÷ {Measure(design.LinkService, 0, ResultMeasure.Supply)}",
                $"{Value(design.LinkLanes, "0")} 차로/방향");
            if (design.Speed.HasValue || design.Density.HasValue)
                report.Measures("설계안 용량과 효과척도",
                    ("단로부 용량", design.LinkCapacity, "대/시", "0", ResultMeasure.Supply), ("임계교차로 용량", design.SignalCapacity, "대/시", "0", ResultMeasure.Supply),
                    ("V/c", design.Ratio, "", "0.00", ResultMeasure.LowerInclusive), ("최대 통행속도", design.MaximumSpeed, "km/h", "0.0", null),
                    ("평균 통행속도", design.Speed, "km/h", "0.0", ResultMeasure.HigherInclusive), ("밀도", design.Density, "승용차/km/차로", "0.0", ResultMeasure.LowerInclusive));
        }
        else
        {
            report.Table("소구간 용량과 효과척도", [
                new SheetCell[] { "소구간", "길이 (km)", "첨두 교통량 (대/시)", "용량 (대/시)", "V/c", "밀도 (승용차/km/차로)", "평균속도 (km/h)", "LOS" },
                .. value.Rows.Select(row => (IReadOnlyList<SheetCell>)[row.Segment.Name, new((double)row.Segment.LengthKm),
                    new(row.Peak, Format: "0"), new SheetCell(row.Capacity, Format: "0").AsResult(ResultMeasure.Supply), new SheetCell(row.Ratio, Format: "0.00").AsResult(ResultMeasure.LowerInclusive),
                    new SheetCell(row.Density, Format: "0.0").AsResult(ResultMeasure.LowerInclusive), new SheetCell(row.Speed, Format: "0.0").AsResult(ResultMeasure.HigherInclusive), row.Los]),
            ]);
            foreach (var row in value.Rows)
            {
                report.Step($"{row.Segment.Name} 수요·용량", "제6장 소구간 분석",
                    $"첨두 교통량 {Value(row.Peak, "0")} ÷ 용량 {Measure(row.Capacity, 0, ResultMeasure.Supply)} 대/시",
                    $"V/c {Measure(row.Ratio, 2, ResultMeasure.LowerInclusive)}");
                var effect = row.Density is { } segmentDensity
                    ? $"{Measure(segmentDensity, 1, ResultMeasure.LowerInclusive)} 승용차/km/차로"
                    : $"{Measure(row.Speed, 1, ResultMeasure.HigherInclusive)} km/h";
                report.Step($"{row.Segment.Name} 효과척도", value.Type == MultilaneType.TypeI ? "표 2-7" : "식 6-4~6-10",
                    $"길이 {Value((double)row.Segment.LengthKm)} km · LOS {row.Los}", effect);
            }
            report.Step("전체 효과척도", value.Type == MultilaneType.TypeI ? "제2장 · 표 2-7" : "식 6-4~6-10",
                value.Type == MultilaneType.TypeI ? "차로당 환산류율과 최대 통행속도" : "총연장 ÷ 소구간 통행시간 합계",
                value.Density is double density ? $"{Measure(density, 1, ResultMeasure.LowerInclusive)} 승용차/km/차로" : $"{Measure(value.Speed, 1, ResultMeasure.HigherInclusive)} km/h");
        }
        var summary = value.Los is { } los
            ? value.Density is { } evaluatedDensity
                ? $"밀도 {Measure(evaluatedDensity, 1, ResultMeasure.LowerInclusive)} 승용차/km/차로 · 서비스수준 {los}"
                : $"평균 통행속도 {Measure(value.Speed, 1, ResultMeasure.HigherInclusive)} km/h · 서비스수준 {los}"
            : $"필요 편도 차로 {Value(value.Design?.LinkLanes, "0")} · 목표 서비스수준 {input.Target}";
        report.Finish(summary, string.Join(Environment.NewLine, value.Warnings));
        return report;
    }

    internal static string TwoLaneUphillSpeed(TwoLaneResult result) => result.Los switch
    {
        "A" => "≥ 60",
        "F" => "< 40",
        _ => ResultNumber.Format(result.UphillSpeed, 1, ResultMeasure.HigherInclusive),
    };

    internal static string TwoLanePceFormat(bool grade) => grade ? "0.000" : "0.0";

    internal static FacilityReport TwoLane(TwoLaneInput input, TwoLaneResult value, DateTime? analyzedAt = null, bool table = false)
    {
        var planning = input.Mode == TwoLaneMode.Planning;
        var pceFormat = TwoLanePceFormat(input.Grade);
        var report = new FacilityReport("2차로도로 용량 및 서비스수준", input.Name);
        report.SheetLayout = () => TwoLaneFieldSheet.Build(input, value, analyzedAt, table);
        report.Section("교통 조건",
            ("일방향 교통량", input.Volume > 0 ? input.Volume : null, "대/시", "0"), ("PHF", value.Phf, "", "0.00"));
        report.Section("보정 계수",
            ("차로폭·측방여유 보정", value.WidthFactor, input.Grade ? "식 7-7" : "식 7-5", "0.000"),
            ("중차량 보정", value.HeavyFactor, input.Grade ? "식 7-7" : "식 7-5", "0.000"),
            ("소형 환산계수", value.SmallPce, input.Grade ? "표 7-8" : "표 7-4", pceFormat),
            ("중형 환산계수", value.MediumPce, input.Grade ? "표 7-9" : "표 7-4", pceFormat),
            ("대형 환산계수", value.LargePce, input.Grade ? "표 7-10" : "표 7-4", pceFormat));
        if (planning)
            report.Table("서비스수준별 소요 차로수", [
                ["등급", "서비스 교통량 (대/시/차로)", "첨두 설계 교통량 (대/시)", "편도 소요 차로"],
                ..value.Rows.Select(row => (IReadOnlyList<SheetCell>)[row.Los, new SheetCell(row.Flow, Format: "0").AsResult(ResultMeasure.Supply),
                    new(row.DesignFlow, Format: "0"), new(row.Lanes, Format: "0.00")]),
            ]);
        else
            report.Table("서비스수준별 교통량", [
                ["등급", "서비스 교통량 (대/시/차로)", "기준 V/c", "양방향 시간교통량 (대/시)"],
                ..value.Rows.Select(row => (IReadOnlyList<SheetCell>)[row.Los, new SheetCell(row.Flow, Format: "0").AsResult(ResultMeasure.Supply),
                    new(row.Vc, Format: "0.000"), new(row.Hourly, Format: "0")]),
            ]);
        var flowLimits = value.Rows.Select(row => row.Flow).ToArray();
        var flow = value.PeakFlow is double peak
            ? ResultNumber.PreserveBand(peak, 0, flowLimits, ResultMeasure.LowerInclusive)
            : (Value: double.NaN, Digits: 0);
        var flowFormat = flow.Digits > 0 ? "0." + new string('0', flow.Digits) : "0";
        report.ApplicableMeasures("분석 결과", ("용량", value.Capacity, "대/시/차로", "0", ResultMeasure.Supply), ("첨두 환산 교통류율", double.IsFinite(flow.Value) ? flow.Value : null, "대/시/차로", flowFormat, null),
            ("평균 오르막속도", value.UphillSpeed, "km/h", "0.0", null), ("추정 지체차량비율", value.DelayedPercent, "%", "0.0", null),
            ("필요 편도 차로", value.Lanes, "차로", "0", null));
        report.Step("서비스 교통량", input.Grade ? "제7장 경사지 · 표 7-6" : "제7장 평지 · 표 7-4",
            $"폭 보정 {Value(value.WidthFactor, "0.000")} · 중차량 보정 {Value(value.HeavyFactor, "0.000")}", $"{Measure(value.Capacity, 0, ResultMeasure.Supply)} 대/시/차로");
        if (value.PeakFlow.HasValue)
            report.Step("첨두 환산 교통류율", "제7장 운영 분석", $"{Value(input.Volume, "0")} ÷ {Value(value.Phf)}", $"{Measure(flow.Value, flow.Digits, ResultMeasure.LowerInclusive)} 대/시/차로");
        if (input.Grade && value.Los is not null)
            report.Step("추정 평균 오르막속도", "그림 7-4", "첨두 환산 교통류율에 해당하는 속도",
                $"{TwoLaneUphillSpeed(value)} km/h");
        if (flow.Digits > 0 && value.Los is { } flowLos)
        {
            var band = flowLos[0] - 'A';
            var overCapacity = band == flowLimits.Length;
            var boundary = Measure(flowLimits[overCapacity ? band - 1 : band], flow.Digits, ResultMeasure.Supply);
            report.Table("표시 자릿수의 서비스수준 기준", [
                ["LOS", "경계 (대/시/차로)"], [flowLos, $"{(overCapacity ? ">" : "≤")} {boundary}"],
            ]);
        }
        if (value.ExpansionYears.HasValue)
        {
            report.Section("확장 시기", ("한계 도달", value.ExpansionYears, "년", "0.00"),
                ("공사 착수까지", value.ConstructionStartYears, "년", "0.00"));
            report.Step("확장 시기", "제7장 확장 검토", $"목표 서비스수준 {value.Rows[input.Target].Los}의 서비스 교통량과 장래 수요 비교",
                $"한계 도달 {Value(value.ExpansionYears)} 년 · 공사 착수 {Value(value.ConstructionStartYears)} 년");
        }
        if (value.Climbing is { } climb)
        {
            report.Section("오르막차로 검토", ("표준트럭 속도 감소", climb.SpeedLoss, "km/h", "0.0"),
                ("설치 길이", climb.InstallationLength, "m", "0.0"));
            report.Step("표준트럭 속도 감소", "제7장 오르막차로 검토",
                $"{Value(climb.EntrySpeed, "0.0")} − {Value(climb.MinimumSpeed, "0.0")} km/h",
                $"{Value(climb.SpeedLoss, "0.0")} km/h");
            if (climb.InstallationLength.HasValue)
                report.Step("설치 길이", "제7장 오르막차로 설계",
                    $"시점 {Value(climb.StartOffset, "0.0")} m · 종점 {Value(climb.EndOffset, "0.0")} m",
                    $"{Value(climb.InstallationLength, "0.0")} m");
        }
        var summary = value.Los is { } los
            ? $"첨두 환산 교통류율 {Measure(flow.Value, flow.Digits, ResultMeasure.LowerInclusive)} 대/시/차로 · 서비스수준 {los}"
            : planning
                ? $"필요 편도 {value.Lanes} 차로 · 목표 서비스수준 {value.Rows[input.Target].Los}"
                : $"용량 {Measure(value.Capacity, 0, ResultMeasure.Supply)} 대/시/차로 · 서비스수준 —";
        report.Finish(summary);
        return report;
    }

    internal static FacilityReport Arterial(ArterialInput input, ArterialResult value, DateTime? analyzedAt = null)
    {
        var survey = input.Method == ArterialMethod.TravelTimeSurvey;
        var report = new FacilityReport("도시부 간선도로 서비스수준", input.Name);
        report.SheetLayout = () => ArterialFieldSheet.Build(input, value, analyzedAt);
        report.Table("소구간 순행시간 및 접근지체", [
            new SheetCell[] { "소구간", "길이 (m)", "제한속도 (km/h)", "순행시간 (초)", "접근지체 (초/대)" },
            .. input.Segments.Select((segment, index) => (IReadOnlyList<SheetCell>)[$"{segment.Start} → {segment.End}",
                ArterialFieldSheet.DimensionCell(segment.Length), ArterialFieldSheet.DimensionCell(segment.SpeedLimit),
                new(segment.RunningTime), new(value.AppliedSegmentDelays?[index])]),
        ]);
        report.Table("서비스수준 기준", [
            new SheetCell[] { "LOS", "최소 통행속도 (km/h)" },
            .. value.Thresholds.Select(item => (IReadOnlyList<SheetCell>)[item.Los, item.Los == "F" ? new SheetCell("E 기준 미만") : new SheetCell(item.MinimumSpeed)]),
        ]);
        var speed = ResultNumber.PreserveBand(value.Speed, 1, value.SpeedBoundaries, ResultMeasure.HigherInclusive);
        var speedFormat = "0." + new string('0', speed.Digits);
        var speedText = Measure(speed.Value, speed.Digits, ResultMeasure.HigherInclusive);
        report.Table("평균 통행속도", [
            ["산정 항목", "값", "단위·근거"],
            ["총연장", ArterialFieldSheet.DimensionCell(value.Length), "m"],
            ["순행시간", new SheetCell(value.RunningTime), "초"],
            [survey ? "추정 총지체" : "접근지체 합계", new SheetCell(value.Delay), "초"],
            ["사용 표본 수", value.SurveySampleCount is { } count ? new SheetCell(count, Format: "0") : new SheetCell("해당 없음"), "대"],
            ["평균 통행시간", new SheetCell(value.TravelTime), "초"],
            ["평균 통행속도", new SheetCell(double.IsFinite(speed.Value) ? speed.Value : null, Format: speedFormat), "km/h"],
        ]);
        if (speed.Digits > 1)
        {
            var index = value.Los[0] - 'A';
            var upperOnly = index == value.SpeedBoundaries.Count;
            var threshold = value.SpeedBoundaries[upperOnly ? index - 1 : index];
            var boundary = Measure(threshold, speed.Digits, ResultMeasure.HigherExclusive);
            report.Table("표시 자릿수의 서비스수준 기준", [
                ["LOS", "경계 (km/h)"], [value.Los, $"{(upperOnly ? "<" : "≥")} {boundary}"],
            ]);
        }
        report.Step("평균 통행시간", survey ? "식 12-2" : "식 12-3", survey ? "유효 표본 평균" :
            $"{Value(value.RunningTime, "0.0")} + {Value(value.Delay, "0.0")}", $"{Value(value.TravelTime, "0.0")} 초");
        report.Step("평균 통행속도", survey ? "식 12-2" : "식 12-3", $"3.6 × {ArterialFieldSheet.LinearDimension(value.Length)} ÷ {Value(value.TravelTime, "0.0")}", $"{speedText} km/h");
        report.Step("서비스수준", "식 12-1 · 표 12-4", "평균 통행속도와 등급 기준 비교", value.Los);
        report.Finish($"평균 통행속도 {speedText} km/h · 서비스수준 {value.Los}", string.Join(Environment.NewLine, value.Notices));
        return report;
    }
}
