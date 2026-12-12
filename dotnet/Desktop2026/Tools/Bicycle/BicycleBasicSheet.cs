using Khcm.Edition2026;
using static Khcm.Desktop.FacilityReport;

namespace Khcm.Desktop;

internal static class BicycleBasicSheet
{
    internal static AnalysisSheet Build(BicycleInput input, BicycleResult result, DateTime? analyzedAt = null)
    {
        var form = new BicycleFieldForm(input, "자전거도로 기본구간 운영 분석", "기본구간", analyzedAt);
        var passing = result.Passing ?? [];
        var forward = passing.Where(row => row.Direction == 1).ToArray();
        var reverse = passing.Where(row => row.Direction == 2).ToArray();
        var width = result.Width.GetValueOrDefault();
        var widthFactor = result.PassingWidthFactor;
        var effect = Measure(result.Ratio, 2, ResultMeasure.HigherExclusive);
        var ordinaryPassingUnimpeded = width >= 2;

        form.Heading("분석 조건");
        form.Fields("통행 방식", input.TwoWay ? "양방통행" : "일방통행", "자전거 통행로 폭  w0", Metres(input.Width));
        form.Fields("측방여유 (왼쪽)  LW_{L}", Metres(input.LeftClearance), "측방여유 (오른쪽)  LW_{R}", Metres(input.RightClearance));
        form.Fields("측방 장애물 거리 (왼쪽)  sw_{L}", Offset(input.LeftObstacleDistance), "측방 장애물 거리 (오른쪽)  sw_{R}", Offset(input.RightObstacleDistance));
        form.Table(["교통조건", "항목", "일반자전거", "전동PMD", "보행자", "합계"],
            Traffic("분석방향", input.Forward).Concat(input.TwoWay ? Traffic("반대방향", input.Reverse) : []));
        form.Equation("※ 보행자는 전체 보행자가 아니라 자전거 통행로를 침범하여 통행하는 보행자만을 대상으로 한다.", FieldSheetStyle.Note);

        form.Heading("실질 유효폭(w) 산정");
        var pavement = input.Width + input.LeftClearance + input.RightClearance;
        var widthTerms = input.LeftClearance == 0 && input.RightClearance == 0 ? "w0" : "(w0 + LWL + LWR)";
        form.Equation($"w = {widthTerms} − max(0.25 − sw_{{L,}} 0) − max(0.25 − sw_{{R,}} 0)");
        form.Equation($"  = ({Value(input.Width)} + {Value(input.LeftClearance)} + {Value(input.RightClearance)})" +
            $" − {ObstacleDeduction(input.LeftObstacleDistance)} − {ObstacleDeduction(input.RightObstacleDistance)}");
        form.Equation($"  = {Value(pavement)} − {Value(ObstacleWidth(input.LeftObstacleDistance))} − {Value(ObstacleWidth(input.RightObstacleDistance))}");
        form.Equation($"  = {Value(width)}");
        form.Fields("실질 유효폭  w", Metres(width), "도로폭 영향 보정값  F_{w}", new SheetCell(widthFactor, Format: "0.000"));

        form.Heading("분석 대상 시설 여부 판단", startsPdfPage: input.TwoWay);
        var applicableWidth = input.TwoWay ? "양방통행 분석 범위 1.2 m ≤ w ≤ 3.5 m" : "일방통행 분석 범위 0.7 m ≤ w ≤ 2.0 m";
        form.Equation($"· {applicableWidth} 안이므로 분석 대상 시설이다.", FieldSheetStyle.Note);

        form.Heading("전체 추월 횟수(PN) 산정");
        form.Table(InteractionHeader, Interactions("전체추월횟수 (회/시간)", item => item.Total, "0.0"));
        if (input.TwoWay)
        {
            form.Heading("지연 추월 횟수(DPN) 산정 (양방통행일 경우만)");
            form.Table(InteractionHeader, Interactions("지연추월횟수 (회/시간)", item => item.Delayed, "0.0"));
        }
        form.Heading("일반 추월 횟수(GPN) 산정");
        form.Equation((input.TwoWay ? "· 양방통행 : " : "") + "일반 추월 횟수 = 전체 추월 횟수 − 지연 추월 횟수", FieldSheetStyle.Note);
        form.Table(InteractionHeader, Interactions("일반추월횟수 (회/시간)", item => item.Ordinary, "0.0"));
        form.Heading("일반 추월의 영향 산정");
        form.Equation(ordinaryPassingUnimpeded
            ? $"· 실질 유효폭(w) {(width > 2 ? "〉" : "≥")} W_{{f1}} = 2.0 m 이므로 감속 없이 추월하며, 일반추월의 영향은 0이 된다."
            : $"실질 유효폭 {Metres(width)}에 따른 감속 및 가속 손실을 적용합니다.", FieldSheetStyle.Note);
        form.Table(InteractionHeader, Interactions("1회 평균 손실시간 (초)", item => item.OrdinarySeconds, "0.00", total: false)
            .Concat(Interactions("일반추월영향 (초/시간)", item => item.OrdinaryLoss, "0.0")));
        if (input.TwoWay)
        {
            form.Heading("지연 추월의 영향 산정 (양방통행일 경우만)", startsPdfPage: true);
            form.Equation("· 대향 교통을 기다리며 감속 → 추월 대기 → 가속 주행하는 동안의 1회 평균 손실시간에 지연 추월 횟수를 곱한다.",
                FieldSheetStyle.Note);
            form.Table(InteractionHeader, Interactions("1회 평균 손실시간 (초)", item => item.DelayedSeconds, "0.00", total: false)
                .Concat(Interactions("지연추월영향 (초/시간)", item => item.DelayedLoss, "0.0")));
        }

        form.Heading("서비스척도 산정 및 서비스수준 판정");
        var demand = forward.Sum(actor => actor.Demand);
        var freeSpeed = demand > 0 ? forward.Sum(actor => actor.Demand * actor.FreeSpeed) / demand : (double?)null;
        form.Table(SpeedHeader, [.. Speeds("통행속도 및 서비스척도", forward, forward.Length + 1),
            ["종합", new SheetCell(result.Speed, Format: "0.0").AsResult(ResultMeasure.HigherExclusive),
                new(freeSpeed, Format: "0.0"), new SheetCell(result.Ratio, Format: "0.00").AsResult(ResultMeasure.HigherExclusive)]]);
        form.GradeNote(BicycleMode.Basic, effect, result.Los);

        if (input.TwoWay)
        {
            form.Section("[참고] 반대방향 산정값");
            form.Equation("편람은 분석방향만으로 서비스수준을 판정한다. 반대방향 값은 지연 추월의 대향류 근거로만 쓴다.", FieldSheetStyle.Note);
            form.Table(SpeedHeader, Speeds("반대방향", reverse, reverse.Length));
        }
        form.Heading("안내", numbered: false, startsPdfPage: input.TwoWay);
        form.Equation($"· 실질 유효폭 w={Metres(width)}, F_{{w}}={Value(widthFactor, "0.000")}", FieldSheetStyle.Note);
        var freeSpeedText = freeSpeed is double speed ? $" · 자유속도 {Value(speed, "0.0")} km/h" : "";
        form.Equation($"평균 통행속도 {Measure(result.Speed, 1, ResultMeasure.HigherExclusive)} km/h{freeSpeedText} · 통행속도비 {effect}", FieldSheetStyle.Note);
        var acceleration = BicycleAnalysis.PassingAccelerations;
        form.Equation($"· 가·감속도 : 가속 일반 {Value(acceleration.Bicycle)} · 전동 {Value(acceleration.Pmd)}  /  " +
            $"감속 {Value(BicycleAnalysis.PassingDeceleration)} (m/s²)", FieldSheetStyle.Note);
        form.Equation(ordinaryPassingUnimpeded
            ? $"· 실질 유효폭 w={Value(width, "0.00")}m 가 W_{{f1}}(2.0m) 이상이므로 감속 없이 추월합니다 → 일반 추월의 영향 = 0"
            : $"실질 유효폭 {Metres(width)}가 Wf1 (2.0 m) 미만이므로 일반 추월의 감속·가속 영향을 계산합니다.",
            FieldSheetStyle.Note);
        return form.Finish($"서비스척도 {effect}   ·   서비스수준 (LOS) {result.Los}",
            [24.710625, 22.710625, 12.710625, 17.710625, 17.710625, 12.710625]);

        IEnumerable<IReadOnlyList<SheetCell>> Interactions(string title, Func<BicyclePassingInteraction, double> value, string format, bool total = true) =>
            forward.Select((actor, index) =>
            {
                var targets = actor.Interactions.ToDictionary(item => item.PassedMode);
                var items = input.Forward.Select((flow, mode) => targets.TryGetValue(mode, out var interaction)
                    ? new SheetCell(value(interaction), Format: format)
                    : flow.Volume.GetValueOrDefault() > 0 ? new SheetCell(0d, Format: format) : new SheetCell("-"));
                SheetCell[] data = [ActorLabel(actor.Mode), .. items,
                    total ? new SheetCell(actor.Interactions.Sum(value), Format: format)
                    { FieldStyle = format == "0.0" ? FieldSheetStyle.TableDecimal : FieldSheetStyle.Default }
                    : new SheetCell((object?)null)];
                return (IReadOnlyList<SheetCell>)(index == 0 ? [new SheetCell(title, RowSpan: forward.Length), .. data] : data);
            });
    }

    private static IReadOnlyList<SheetCell> InteractionHeader =>
        ["항목", "추월주체", "i=1(일반)", "i=2(전동)", "i=3(보행)", "합계"];
    private static IReadOnlyList<SheetCell> SpeedHeader =>
        [new SheetCell("", ColumnSpan: 2), "", "통행속도 (km/h)", "자유속도 (km/h)", "서비스척도"];

    private static IEnumerable<IReadOnlyList<SheetCell>> Traffic(string direction, IReadOnlyList<BicycleFlow> flows)
    {
        yield return [new SheetCell(direction, RowSpan: 3), "교통량 (대/h · 인/h)",
            .. flows.Select(flow => new SheetCell(flow.Volume, Format: "0")), new SheetCell(flows.Sum(flow => flow.Volume), Format: "0")];
        yield return ["속도 평균 (km/h)", .. flows.Select(flow => Observed(flow, flow.Mean)), ""];
        yield return ["표준편차 (km/h)", .. flows.Select(flow => Observed(flow, flow.Deviation)), ""];
        static SheetCell Observed(BicycleFlow flow, double? value) => flow.Volume > 0 ? new SheetCell(value, Format: value is { } number && Math.Abs(number * 10 - Math.Round(number * 10)) > 1e-9 ? "0.##" : "0.0") : new SheetCell("-");
    }

    private static IEnumerable<IReadOnlyList<SheetCell>> Speeds(string name, IReadOnlyList<BicyclePassing> actors, int span) =>
        actors.Select((actor, index) =>
        {
            SheetCell[] values = actor.Demand > 0
                ? [ActorLabel(actor.Mode), new SheetCell(actor.Speed, Format: "0.0").AsResult(ResultMeasure.HigherExclusive),
                    new(actor.FreeSpeed, Format: "0.0"), new SheetCell(actor.Speed / actor.FreeSpeed, Format: "0.00").AsResult(ResultMeasure.HigherExclusive)]
                : [ActorLabel(actor.Mode), "-", "-", "-"];
            return (IReadOnlyList<SheetCell>)(index == 0 ? [new SheetCell(name, ColumnSpan: 2, RowSpan: span), .. values] : values);
        });

    private static string Metres(double value) => $"{Value(value)} m";
    private static string Offset(double? value) => value is { } distance ? Metres(distance) : "장애물 없음";
    private static string ObstacleDeduction(double? value) =>
        value is { } distance ? $"max(0.25 − {Value(distance)}, 0)" : "0";
    private static double ObstacleWidth(double? value) => value is { } distance ? Math.Max(.25 - distance, 0) : 0;
    private static string ActorLabel(int mode) => mode == 0 ? "l=1(일반)" : "l=2(전동)";
}
