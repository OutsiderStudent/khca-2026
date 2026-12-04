using System.Globalization;
using Khcm.Edition2026;
using static Khcm.Desktop.AnalysisResultDisplay;

namespace Khcm.Desktop;

internal static class UnsignalizedAnalysisSheet
{
    internal static AnalysisSheet Build(UnsignalizedInput input, UnsignalizedResult result)
    {
        var stop = input.Control == ControlType.TwoWayStop;
        var axis = result.Major == MajorAxis.NorthSouth ? "남북축 (SB·NB)" : "동서축 (WB·EB)";
        var conditions = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "항목", "값", "단위" },
            new SheetCell[] { "운영 유형", stop ? "양방향정지" : "무통제", "" },
            new SheetCell[] { "접근로 수", new(input.Missing is null ? 4 : 3), "지" },
            new SheetCell[] { "없는 접근로", new(input.Missing is { } arm ? IntersectionPlan.ApproachLabel(arm) : null), "" },
            new SheetCell[] { stop ? "지정 주도로" : "자동 판정 주도로", new(stop || result.MajorShare is not null ? axis : null), "" },
        };
        if (stop)
        {
            conditions.Add(["주·부도로 편도 차로", input.TwoLaneMajor ? "2×1" : "1×1", ""]);
            conditions.Add(["분석시간 입력", new(input.HoursBlank ? null : (double?)input.Hours, Format: "0.#########"), "시간"]);
            conditions.Add(["적용 분석시간", new(input.Hours > 0 ? input.Hours : 1d, Format: "0.#########"), "시간"]);
            conditions.Add(["주도로 우회전 전용차로", input.MajorRightTurnLane ? "있음" : "없음", ""]);
            conditions.Add(["부도로 우회전 광폭·양보 조건", input.MinorExemptRightTurn ? "해당" : "해당 없음", ""]);
        }

        var geometry = input.KhcsGeometry ?? new UnsignalizedKhcsGeometry();
        var blocks = new List<SheetBlock>
        {
            new SheetHeading("기본 조건", 0),
            new SheetTable(conditions, 1),
            new SheetTable(
            [
                new SheetCell[] { "도로 제원", "차로폭 (m)", "길어깨 폭 (m)", "속도 (km/h)" },
                ["주도로", Geometry(geometry.MajorWidth), Geometry(geometry.MajorShoulder), Geometry(geometry.MajorSpeed)],
                ["부도로", Geometry(geometry.MinorWidth), Geometry(geometry.MinorShoulder), Geometry(geometry.MinorSpeed)],
            ], 1),
        };
        AddTable("보정교통량", ["접근로", "이동류", "소형 (대/시)", "대형 (대/시)", "관측 합계 (대/시)", "보정 (pcph)"],
            result.Movements.Select(m => new SheetCell[] { Arm(m.Source), UnsignalizedAnalysis.TurnName(m.Turn),
                new(m.Demand.Light), new(m.Demand.Heavy), Whole(m.Demand.Observed), Measure(m.Demand.Adjusted) }));
        if (stop && input.TwoLaneMajor)
            AddTable("주도로 오른쪽 차로 직진 관측값", ["접근로", "소형 (대/시)", "대형 (대/시)"],
                Enum.GetValues<Approach>().Where(arm => UnsignalizedAnalysis.IsMajor(arm, input.Major) && input.Exists(arm, Turn.Through))
                    .Select(arm =>
                    {
                        var traffic = input.Approaches[(int)arm].RightmostThrough;
                        return new SheetCell[] { Arm(arm), new(traffic?.Light), new(traffic?.Heavy) };
                    }));
        if (stop)
        {
            AddTable("상충교통량과 잠재용량", ["접근로", "이동류", "상충교통량 (pcph)", "임계간격 (초)", "추종시간 (초)", "잠재용량 (pcph)"],
                result.Movements.Select(m => new SheetCell[] { Arm(m.Source), UnsignalizedAnalysis.TurnName(m.Turn),
                    Measure(m.Conflict), Measure(m.Critical), Measure(m.FollowUp), Measure(m.Potential) }));
            AddTable("이동류 용량과 운영지체", ["접근로", "이동류", "저항계수", "이동용량 (pcph)", "운영지체 (초/대)", "서비스수준"],
                result.Movements.Select(m => new SheetCell[] { Arm(m.Source), UnsignalizedAnalysis.TurnName(m.Turn),
                    new(m.Impedance is { } factor ? Math.Round(factor, 3) : null, Format: "0.000"),
                    Measure(m.Capacity), Measure(m.Delay), new(m.Grade) }));
            AddTable("차로군 용량과 운영지체", ["접근로", "차로군", "수요 (pcph)", "차로군 용량 (pcph)", "운영지체 (초/대)", "서비스수준"],
                result.LaneGroups.Select(group => new SheetCell[] { Arm(group.Source),
                    string.Join("·", group.Turns.Select(UnsignalizedAnalysis.TurnName)) +
                        (group.Delay == result.WorstDelay ? " (판정 기준)" : ""),
                    Measure(group.Demand), Measure(group.Capacity), Measure(group.Delay), group.Grade }));
        }

        var summary = new List<IReadOnlyList<SheetCell>>
        {
            new SheetCell[] { "항목", "값", "단위" },
            new SheetCell[] { "전체 관측 교통량", Whole(result.Observed), "대/시" },
            new SheetCell[] { "보정교통량", Measure(result.Adjusted), "pcph" },
        };
        if (stop)
        {
            summary.Add(["최대 운영지체", Measure(result.WorstDelay), "초/대"]);
            summary.Add(["수요 가중 평균 운영지체 (참고)", Measure(result.WeightedDelay), "초/대"]);
            summary.Add(["최대 운영지체 기준 서비스수준", new(result.Grade), ""]);
        }
        else
        {
            summary.Add(["주도로 비율", Measure(result.MajorShare * 100), "%"]);
            summary.Add(["교통량 기준 서비스수준 (표 10-4)", new(result.Grade), ""]);
            summary.Add(["상충계수", new(result.ConflictCoefficient, Format: "0.0000"), ""]);
            summary.Add(["상충횟수", Measure(result.Conflicts), "회/시"]);
            summary.Add(["상충횟수 기준 서비스수준 (표 10-3, 참고)", new(result.ConflictGrade), ""]);
        }
        blocks.Add(new SheetHeading("서비스수준 판정", 0));
        blocks.Add(new SheetTable(summary, 1));
        if (result.Notices.Length > 0)
        {
            blocks.Add(new SheetHeading("분석 참고사항", 0));
            blocks.Add(new SheetFields(result.Notices.Select((text, index) => ($"안내 {index + 1}", text)).ToArray()));
        }
        return new("비신호교차로 분석", $"2026 도로용량편람 제10장 · {input.Name}", blocks)
        {
            ColumnWidths = [18, 21, 16, 16, 17, 17],
        };

        void AddTable(string title, string[] headers, IEnumerable<SheetCell[]> rows)
        {
            blocks.Add(new SheetHeading(title, 0));
            blocks.Add(new SheetTable([headers.Select(header => (SheetCell)header).ToArray(), .. rows], 1));
        }
    }

    private static string Arm(Approach arm) => IntersectionPlan.ApproachLabel(arm);
    private static SheetCell Whole(long value) => new((double)value, Format: "0");
    private static SheetCell Measure(double? value) =>
        new(value is { } number && double.IsFinite(number) ? RoundDown(number, 1) : value);
    private static SheetCell Geometry(string value) => new(double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
        ? number : null, Format: "0.#########");
}
