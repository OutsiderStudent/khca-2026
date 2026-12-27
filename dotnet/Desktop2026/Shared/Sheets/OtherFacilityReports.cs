using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class OtherFacilityReports
{
    internal static FacilityReport Transit(TransitInput input, TransitResult value, DateTime? analyzedAt = null)
    {
        var report = new FacilityReport("대중교통 용량 및 서비스수준", input.Name);
        report.SheetLayout = () => TransitFieldSheet.Build(input, value, analyzedAt);
        report.Measures("차내 용량",
            ("대상 정류장", value.TargetStop, "번", "0", null), ("탑승 인원", value.Load.Persons, "인", "0", null),
            ("좌석당 탑승인원", value.Load.PersonsPerSeat, "인/좌석", "0.0", ResultMeasure.LowerInclusive), ("점유면적", value.Load.AreaPerPerson, "㎡/인", "0.0", ResultMeasure.HigherExclusive));
        report.Measures("운행간격 및 운행시간", ("배차간격", input.Headway, "분", "0.00", null),
            ("운행 노선", input.RouteCount, "개", "0", null), ("유효 배차간격", value.EffectiveHeadway, "분", "0.0", ResultMeasure.LowerInclusive),
            ("일 운행시간", value.Hours, "시간", "0.0", ResultMeasure.HigherExclusive));
        report.Section("정차시간", ("출입문 개폐시간", input.DwellMode == TransitDwell.Observed ? null : input.DoorTime, "초", "0.0"),
            ("정차시간", value.Dwell is { } dwell ? ResultNumber.Quantize(dwell, 1, ResultMeasure.Supply) : null, "초", "0.0"));
        report.Measures("정차면 용량",
            ("소거시간", value.Clearance, "초", "0.0", ResultMeasure.Supply), ("버스 대기 비율", input.QueuePercentage, "%", "0.00", null),
            ("용량 보정계수", value.Adjustment, input.Interrupted ? "식 15-2" : "식 15-1", "0.000", null),
            ("유효녹색비", input.Interrupted ? input.GreenRatio : null, "", "0.00", null),
            ("정차면 용량", value.BerthCapacity, "대/시", "0", ResultMeasure.Supply));
        report.Measures("정류장 및 승객 용량",
            ("정차면 수", value.Berths, "면", "0", null), ("이용효율", value.Efficiency, "", "0.00", null),
            ("정류장 용량", value.StopCapacity, "대/시", "0", ResultMeasure.Supply), ("차량당 승객", input.PassengersPerBus, "인/대", "0.##", null),
            (TransitFieldSheet.PassengerCapacityLabel, value.PersonCapacity, "인/시", "0", ResultMeasure.Supply));
        if (value.Stops.Count > 0)
        {
            var rows = new List<IReadOnlyList<SheetCell>>
            {
                new SheetCell[] { "정류장", "승차 (인)", "하차 (인)", "재차 (인)", "정차 (초)", "LOS" },
            };
            foreach (var stop in value.Stops)
                rows.Add([$"{stop.Number}. {stop.Stop.Name}", new(stop.Stop.BoardingBlank ? null : stop.Stop.Boarding, Format: "0"),
                    new(stop.Stop.AlightingBlank ? null : stop.Stop.Alighting, Format: "0"), new(stop.Load.Persons),
                    new SheetCell(stop.Dwell).AsResult(ResultMeasure.Supply), new(stop.Load.Los)]);
            report.Table("정류장별 결과", rows);
        }
        report.Step("차내 서비스수준", "표 15-3·15-4",
            $"{value.Load.Persons} 인 ÷ {input.Seats} 좌석 / {Value(input.Area)} ㎡ ÷ {value.Load.Persons} 인", value.Load.Los ?? "—");
        report.Step("유효 배차간격", "표 15-5", $"{Value(input.Headway)} ÷ {Math.Max(1, input.RouteCount)}",
            $"{Measure(value.EffectiveHeadway, 1, ResultMeasure.LowerInclusive)} 분 · {value.HeadwayLos ?? "—"}");
        report.Step("일 운행시간", "표 15-6", value.HoursFromClock ? $"{input.FirstBus} → {input.LastBus}" : "직접 입력",
            $"{Measure(value.Hours, 1, ResultMeasure.HigherExclusive)} 시간 · {value.HoursLos ?? "—"}");
        var dwellBasis = value.DwellBreakdown is { } timing
            ? $"개폐시간 + max(승차시간, 하차시간) ≈ {Value(input.DoorTime)} + max({Value(timing.BoardingTime)}, {Value(timing.AlightingTime)}) 초 · 승차요율 {Value(timing.BoardingRate)} 초/인{(timing.Standing ? " (입석 할증 포함)" : "")}"
            : "직접 입력";
        report.Step("정차시간", "표 15-7·제15장 부록 A", dwellBasis, $"{Measure(value.Dwell, 1, ResultMeasure.Supply)} 초");
        var ratio = input.Interrupted ? input.GreenRatio : 1;
        report.Step("정차면 용량", input.Interrupted ? "식 15-2" : "식 15-1",
            $"3600 × {Value(value.Adjustment, "0.000")} × {Value(ratio)} ÷ ({Value(value.Clearance)} + {Value(value.Dwell)} × {Value(ratio)})",
            $"{Measure(value.BerthCapacity, 0, ResultMeasure.Supply)} 대/시");
        report.Step("정류장 용량", "식 15-3·15-4, 표 15-10",
            $"{Measure(value.BerthCapacity, 0, ResultMeasure.Supply)} × {Value(value.Efficiency)}", $"{Measure(value.StopCapacity, 0, ResultMeasure.Supply)} 대/시");
        report.Step(TransitFieldSheet.PassengerCapacityLabel, "식 15-5·15-6", $"{Measure(value.StopCapacity, 0, ResultMeasure.Supply)} × {Value(input.PassengersPerBus, "0.##")}",
            $"{Measure(value.PersonCapacity, 0, ResultMeasure.Supply)} 인/시");
        report.Finish($"정류장 용량 {Measure(value.StopCapacity, 0, ResultMeasure.Supply)} 대/시 · 차내 LOS {value.Load.Los ?? "—"} · 배차 LOS {value.HeadwayLos ?? "—"} · 운행 LOS {value.HoursLos ?? "—"}",
            string.Join(Environment.NewLine, value.Notices));
        return report;
    }

    internal static string WaitingSpace(double? value, bool grouped = true) => value is double area
        ? ResultNumber.FormatBand(area, 2, PedestrianAnalysis.WaitingSpaceLimits, ResultMeasure.HigherInclusive, grouped)
        : "—";

    internal static FacilityReport Pedestrian(PedestrianInput input, PedestrianResult value, DateTime? analyzedAt = null, bool table = false)
    {
        var walkway = input.Facility == PedestrianFacility.Walkway;
        var waiting = input.Facility == PedestrianFacility.WaitingArea;
        var design = input.Mode == PedestrianMode.Design;
        var facility = walkway ? "보행자도로" : waiting ? "대기공간" : "계단";
        var obstruction = walkway && input.Obstacles is { } obstacles ? obstacles.Sum(item => item.Width) : input.Obstruction;
        var last = walkway ? 1 : waiting ? 3 : 2;
        var report = new FacilityReport($"{facility} 서비스수준", input.Name);
        report.SheetLayout = () => PedestrianFieldSheet.Build(input, value, analyzedAt, table);
        if (waiting)
        {
            report.ApplicableMeasures(design ? "대기공간 설계" : "대기공간 운영",
                ("최대 대기자 수", input.People, "인", "0.##", null), ("면적", value.Area, "㎡", "0.0", null),
                ("점유공간", value.SpacePerPerson, "㎡/인", "0.00", design ? null : ResultMeasure.HigherInclusive), ("보행밀도", value.Density, "인/㎡", "0.00", null),
                ("필요 면적", value.RequiredArea, "㎡", "0.00", null), ("권장 면적", value.RecommendedArea, "㎡", "0.0", null));
            report.Step(design ? "필요 면적" : "점유공간", design ? "식 13-11 · 표 13-3" : "식 13-7·13-8",
                design ? $"{Value(input.People, "0.##")} × {Value(value.SpacePerPerson)}" : $"{Value(value.Area)} ÷ {Value(input.People, "0.##")}",
                design ? $"{Value(value.RequiredArea)} ㎡" : $"{WaitingSpace(value.SpacePerPerson)} ㎡/인");
        }
        else
        {
            var directDesign = design && input.Direct;
            var perMinute = directDesign ? input.People : input.People / input.PeakMinutes;
            report.ApplicableMeasures(design ? "계획·설계 분석" : "운영상태 분석",
                ("실제 폭", design || input.Direct ? null : input.Width, "m", "0.0", null),
                (walkway ? "방해폭원" : "손잡이 점유폭", !design && input.Direct ? null : obstruction, "m", "0.00", null),
                ("관측·계획 보행량", input.People, directDesign ? "인/분" : $"인/{input.PeakMinutes} 분", "0.##", null),
                ("유효폭", value.EffectiveWidth, "m", design ? "0.00" : "0.0", null),
                ("보행교통류율", value.Flow, "인/분/m", "0.0", ResultMeasure.LowerInclusive),
                ("설계 서비스 보행교통류율", value.ServiceFlow, "인/분/m", "0.0", ResultMeasure.Supply),
                ("유효폭 (0.1m 올림)", value.RoundedEffectiveWidth, "m", "0.0", null),
                ("최소 실제폭", value.RequiredWidth, "m", "0.0", null), ("점유공간", value.SpacePerPerson, "㎡/인", "0.00", table ? ResultMeasure.Supply : null),
                ("보행밀도", value.Density, "인/㎡", "0.00", null));
            if (design)
            {
                report.Step("필요 유효폭", walkway ? "식 13-9" : "식 13-10",
                    $"{Value(perMinute)} ÷ {Measure(value.ServiceFlow, 1, ResultMeasure.Supply)}", $"{Value(value.EffectiveWidth)} m");
                report.Step("최소 실제폭", walkway ? "3.4.1절 · 예제 4" : "3.4.2절 · 예제 5",
                    $"{Value(value.RoundedEffectiveWidth)} + {Value(obstruction)}", $"{Value(value.RequiredWidth, "0.0")} m");
            }
            else
            {
                report.Step("유효폭", input.Direct ? "직접 입력" : walkway ? "식 13-3" : "식 13-5",
                    input.Direct ? Value(input.Width) : $"{Value(input.Width)} − {Value(obstruction)}", $"{Value(value.EffectiveWidth, "0.0")} m");
                report.Step("보행교통류율", walkway ? "식 13-4" : "식 13-6",
                    $"{Value(input.People, "0.##")} ÷ ({input.PeakMinutes} × {Value(value.EffectiveWidth)})", $"{Measure(value.Flow, 1, ResultMeasure.LowerInclusive)} 인/분/m");
            }
        }
        report.Step(design ? "목표 서비스수준" : "서비스수준", $"표 13-{last}",
            design ? "설계 입력값" : "효과척도별 기준 적용", value.Los);
        var effect = design ? waiting ? $"필요 면적 {Value(value.RequiredArea, "0.0")} ㎡" : $"최소 실제폭 {Value(value.RequiredWidth, "0.0")} m"
            : waiting ? $"점유공간 {WaitingSpace(value.SpacePerPerson)} ㎡/인" : $"보행교통류율 {Measure(value.Flow, 1, ResultMeasure.LowerInclusive)} 인/분/m";
        report.Finish($"{effect} · {(design ? "목표 서비스수준" : "서비스수준")} {value.Los}", value.StandardSpace is null ? null :
            $"보행속도 미입력 · 표 13-1 기준 점유공간 {value.StandardSpace} ㎡/인, 보행밀도 {value.StandardDensity} 인/㎡.");
        return report;
    }

    internal static FacilityReport Bicycle(BicycleInput input, BicycleResult value, DateTime? analyzedAt = null, bool table = false)
    {
        // The analysis table shows speeds rounded down and delays rounded up, like the Excel form.
        var (higher, lower) = Measures(table);
        var report = new FacilityReport("자전거도로 서비스수준", input.Name);
        if (input.Mode == BicycleMode.Signal && value.Signals?.FirstOrDefault() is { } intersection)
            report.SheetLayout = () => BicycleSignalSheet.Build(input, intersection, analyzedAt, table);
        if (input.Mode == BicycleMode.Basic) report.SheetLayout = () => BicycleBasicSheet.Build(input, value, analyzedAt, table);
        if (input.Mode == BicycleMode.Urban) report.SheetLayout = () => BicycleUrbanSheet.Build(input, value, analyzedAt, table);
        if (input.Mode == BicycleMode.Basic)
        {
            report.Section("분석 조건과 실질 유효폭", ("통행로 폭", input.Width, "m", "0.00"),
                ("왼쪽 측방여유", input.LeftClearance, "m", "0.00"), ("오른쪽 측방여유", input.RightClearance, "m", "0.00"),
                ("왼쪽 장애물 거리", input.LeftObstacleDistance, "m", "0.00"), ("오른쪽 장애물 거리", input.RightObstacleDistance, "m", "0.00"),
                ("실질 유효폭", value.Width, "m", "0.00"));
            var rows = new List<IReadOnlyList<SheetCell>>
            {
                new SheetCell[] { "방향·수단", "교통량 (대/시)", "일반 추월 (회/시)", "지연 추월 (회/시)",
                    "일반 손실 (초/시)", "지연 손실 (초/시)", "통행속도 (km/h)" },
            };
            foreach (var passing in value.Passing ?? [])
                rows.Add([$"{(passing.Direction == 1 ? "분석" : "반대")} · {(passing.Mode == 0 ? "자전거" : "전동 PMD")}",
                    new(passing.Demand, Format: "0.0"), new(passing.OrdinaryPasses), new(passing.DelayedPasses),
                    new(passing.OrdinaryLoss), new(passing.DelayedLoss), new(passing.Speed)]);
            report.Table("일반·지연 추월과 통행속도", rows);
            report.Measures("서비스척도", ("평균 통행속도", value.Speed, "km/h", "0.0", higher), ("속도비", value.Ratio, "", "0.00", higher));
            report.Step("실질 유효폭", "3.1.3절", "통행로와 측방여유에서 장애물에 따른 폭 공제", $"{Value(value.Width)} m");
            report.Step("통행속도비", "식 14-23 · 표 14-18", "분석방향 평균 통행속도 ÷ 평균 자유속도", Measure(value.Ratio, 2, higher));
        }
        else
        {
            var rows = new List<IReadOnlyList<SheetCell>>
            {
                new SheetCell[] { "교차로", "주기 (초)", "유효녹색 (초)", "수요 (대/시)", "폭 보정", "용량 (대/시)", "지체 (초/대)" },
            };
            var signals = value.Signals ?? [];
            for (var i = 0; i < signals.Count; i++)
            {
                var result = signals[i];
                var signal = result.AdjustedInput ?? input.Signals[i];
                rows.Add([$"{i + 1}", new(signal.Cycle), new(result.EffectiveGreen), new(result.Demand, Format: "0"),
                    new(result.SaturationFactor, Format: "0.00"), new SheetCell(result.Capacity, Format: "0").AsResult(ResultMeasure.Supply), new SheetCell(result.Delay).AsResult(lower)]);
                if (result.CrossingTiming is { } crossingTiming)
                    report.Step($"교차로 {i + 1} 유효녹색", "식 14-24",
                        $"횡단속도 {Value(crossingTiming.WeightedSpeed)} m/s · {BicycleSignalSheet.GreenSubstitution(signal, crossingTiming)}", $"{Value(result.EffectiveGreen, "0.0")} 초");
                report.Step($"교차로 {i + 1} 용량", "식 14-25 · 표 14-21",
                    $"3,000 × {Value(result.SaturationFactor)} × {Value(result.EffectiveGreen)} ÷ {Value(signal.Cycle)}", $"{Measure(result.Capacity, 0, ResultMeasure.Supply)} 대/시");
                report.Step($"교차로 {i + 1} 제어지체", "식 14-26",
                    $"주기 {Value(signal.Cycle)} 초 · 유효녹색 {Value(result.EffectiveGreen)} 초 · 수요 {Value(result.Demand)} 대/시", $"{Measure(result.Delay, 1, lower)} 초/대");
            }
            report.Table("교차로 신호조건·용량·제어지체", rows);
            if (input.Mode == BicycleMode.Urban)
            {
                report.Table("부분 구간 주행시간", [
                    new SheetCell[] { "구간", "길이 (km)", "평균 속도 (km/h)", "주행시간 (초)" },
                    ..input.Segments.Select((segment, i) => (IReadOnlyList<SheetCell>)[$"{i + 1}",
                        new(segment.Length, Format: "0.000"), new(segment.Speed),
                        new(segment.Speed > 0 ? 3600 * segment.Length / segment.Speed : null)]),
                ]);
                report.Measures("평균 통행속도", ("제어지체 합", signals.Sum(item => item.Delay), "초", "0.00", null),
                    ("총 통행시간", value.TravelTime, "초", "0.0", null), ("평균 통행속도", value.Speed, "km/h", "0.0", higher));
                report.Step("평균 통행속도", "식 14-27 · 표 14-25", $"3600 × 총연장 ÷ {Value(value.TravelTime)}", $"{Measure(value.Speed, 1, higher)} km/h");
            }
        }
        var effect = input.Mode switch
        {
            BicycleMode.Basic => $"통행속도비 {Measure(value.Ratio, 2, higher)}",
            BicycleMode.Signal => $"제어지체 {Measure(value.Signals?.FirstOrDefault()?.Delay, 1, lower)} 초/대",
            _ => $"평균 통행속도 {Measure(value.Speed, 1, higher)} km/h",
        };
        report.Finish($"{effect} · 서비스수준 {value.Los}");
        return report;
    }

    internal static (ResultMeasure Higher, ResultMeasure Lower) Measures(bool table) =>
        table ? (ResultMeasure.Supply, ResultMeasure.LowerInclusive) : (ResultMeasure.HigherExclusive, ResultMeasure.LowerExclusive);
}
