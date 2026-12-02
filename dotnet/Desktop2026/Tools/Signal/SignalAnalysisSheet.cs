using Khcm.Edition2026;

namespace Khcm.Desktop;

// 신호교차로 분석지 (user request 2026-11-30 #33, samples received 2026-12-01). The handbook has no 서비스수준 분석
// 양식 for chapter 8 (부록 B gives forms for other chapters), so the sheet follows the order of 3.4 분석 과정 and the
// 〈분석과정〉 of the chapter's worked examples: 입력자료 보정 → 이동류 분석 → 차로 수요교통량 → 차로군 용량·균일지체 →
// 접근지체·서비스수준. Every number comes from SignalAnalysis.Calculate (the values the result tab shows), rounded
// the same way as the screen.
internal static class SignalAnalysisSheet
{
    private static readonly (SignalTurn Turn, string Label)[] Turns =
        [(SignalTurn.UTurn, "유"), (SignalTurn.Left, "좌"), (SignalTurn.Through, "직"), (SignalTurn.Right, "우")];

    internal static AnalysisSheet Build(SignalInput input, SignalResult result, Func<SignalApproachResult, string> name,
        IReadOnlyList<SignalDirection> order)
    {
        var approaches = result.Approaches
            .OrderBy(a => order.Contains(a.Direction) ? order.ToList().IndexOf(a.Direction) : 100 + result.Approaches.ToList().IndexOf(a))
            .Select(a => (Result: a, Input: input.Approaches.Single(i => i.Direction == a.Direction), Name: name(a))).ToArray();
        var uTurns = approaches.Any(a => a.Input.UTurn.Total > 0);
        var blocks = new List<SheetBlock>();

        blocks.Add(new SheetHeading("1. 일반사항", 0));
        blocks.Add(new SheetFields([
            ("교차로명", input.Name), ("접근로", $"{approaches.Length}지 · {string.Join(" · ", approaches.Select(a => a.Name))}"),
            ("조사원", input.Surveyor), ("조사일시", Survey(input)),
            ("분석가", input.Analyst), ("분석일", input.AnalysisDate.ToString("yyyy-MM-dd")),
            ("신호 주기 C", $"{Tenths(result.Cycle):0.0}초 · {input.Stages.Count}현시"), ("분석기간 T", $"{input.AnalysisPeriod:0.00}시간"),
        ]));

        // [1단계] 입력자료 보정 (3.4.1)
        blocks.Add(new SheetHeading("[1단계] 입력자료 보정", 0));
        blocks.Add(new SheetHeading("1.1 교통량 보정", 1));
        blocks.Add(VolumeTable(approaches, uTurns));
        blocks.Add(new SheetNote("승용차환산 교통류율 vpce = (승용차 + 1.8 × 중차량) / PHF. 중차량은 버스와 화물차의 합입니다."));
        blocks.Add(new SheetHeading("1.2 차로구성 및 대기공간", 1));
        blocks.Add(LaneTable(approaches));
        if (SignalWindow.PedestrianShortfallText(input) is { } shortfall) blocks.Add(new SheetNote(shortfall));

        // [2단계] 이동류 분석 (3.4.2)
        blocks.Add(new SheetHeading("[2단계] 이동류 분석", 0));
        blocks.Add(new SheetHeading("2.1 접근로 이동류 조합", 1));
        blocks.Add(MovementTable(approaches, uTurns));
        blocks.Add(new SheetHeading("2.2 신호 현시와 유효녹색시간", 1));
        blocks.Add(PhaseTable(input, result, approaches));
        blocks.Add(new SheetNote($"유효녹색시간 g = G − l + e (식 8-3), 출발손실시간 l = {input.StartupLoss:0.0}초, 진입연장시간 e = {input.Extension:0.0}초."));
        blocks.Add(new SheetHeading("2.3 차로 이동류 조합 (■ = 배정)", 1));
        blocks.Add(AssignmentTable(approaches, uTurns));

        // [3단계] 차로 수요교통량 추정 (3.4.3)
        blocks.Add(new SheetHeading("[3단계] 차로 수요교통량 추정", 0));
        blocks.Add(new SheetHeading("3.1 차로별 방향 수요교통량 (승용차/시)", 1));
        var allocation = AllocationTable(approaches);
        blocks.Add(allocation is null ? new SheetNote("차로별로 나누어 배분하는 공용차로가 없어 차로군 수요를 그대로 씁니다.") : allocation);
        blocks.Add(new SheetHeading("3.2 차로이용 판단 및 차로군 분류", 1));
        blocks.Add(GroupTable(approaches));

        // [4단계] 차로군 용량·균일지체 (3.4.4)
        blocks.Add(new SheetHeading("[4단계] 차로군 용량, 균일지체 산정", 0));
        blocks.Add(new SheetHeading("4.1 포화교통류율, 용량, 포화도, 평균균일지체", 1));
        blocks.Add(CapacityTable(approaches));
        blocks.Add(new SheetNote("용량 c = s × g / C (식 8-2), 포화도 X = v / c. 균일지체 dU는 식 8-5를 적용합니다."));
        // 이동류별 표 (user decision 2026-12-01: 편람 〈분석과정〉처럼 이동류마다 직진환산계수와 용량·포화도·지체).
        blocks.Add(new SheetHeading("4.2 이동류별 직진환산계수, 용량, 포화도, 균일지체", 1));
        blocks.Add(MovementCapacityTable(approaches));
        blocks.Add(new SheetNote("좌회전 직진환산계수 E_L은 좌회전 곡선반경(없으면 대향진출로 차로 수와 차로 위치)으로 정합니다. " +
            "방향별 용량이 산정되지 않은 공용 차로군은 차로군 용량을 이동류 수요 비율로 나누어 표시합니다. " +
            "잠재용량은 비보호 좌회전의 차로·녹색 보정 전 값(식 8-18)이며, 이동류별 균일지체를 산정하지 않은 칸은 비워 둡니다."));
        if (RightTable(approaches) is { } right)
        {
            blocks.Add(new SheetHeading("4.3 우회전 이동류", 1));
            blocks.Add(right);
        }

        // [5단계] 접근지체·서비스수준 (3.4.5)
        blocks.Add(new SheetHeading("[5단계] 접근로 용량·접근지체 산정", 0));
        blocks.Add(new SheetHeading("5.1 차로군 증분지체, 대기행렬지체, 평균접근지체", 1));
        blocks.Add(DelayTable(approaches));
        if (DirectionTable(approaches) is { } directions)
        {
            blocks.Add(new SheetHeading("5.2 방향별 용량과 평균접근지체", 1));
            blocks.Add(directions);
        }
        blocks.Add(new SheetHeading("5.3 접근로·교차로 평균접근지체, 서비스수준 판정", 1));
        blocks.Add(ApproachTable(result, approaches));
        blocks.Add(new SheetNote("평균접근지체는 교통량 가중평균이며 서비스수준은 표 8-3(A ≤ 15, B ≤ 30, C ≤ 50, D ≤ 70, E ≤ 100, F ≤ 220, FF > 220초/대)으로 판정합니다."));
        if (result.LeftRightLanes.Count > 0)
            blocks.Add(new SheetNote("편람 확장 적용: 좌·우 공용차로는 편람에 산정 절차가 없어 좌·직·우 공용차로 계산식에 직진 0대를 적용했습니다."));

        blocks.Add(new SheetResult(result.Delay is double delay
            ? $"교차로 평균접근지체 {Tenths(delay):0.0} 초/대  ·  서비스수준 (LOS) {result.Los}"
            : "교차로 평균접근지체를 산정할 수 없습니다"));
        return new AnalysisSheet("신호교차로 용량·서비스수준 분석",
            $"2026 도로용량편람 제8장 신호교차로  ·  {Program.ProductName}  ·  {(input.Name.Length > 0 ? input.Name + "  ·  " : "")}출력 {DateTime.Now:yyyy-MM-dd HH:mm}",
            blocks);
    }

    private static string Survey(SignalInput input)
    {
        var date = input.SurveyDate.ToString("yyyy-MM-dd");
        return input.SurveyWindow is { } window ? $"{date} {window.Start}~{window.End}"
            : input.SinglePointSurveyTime is { Length: > 0 } time ? $"{date} {time}" : date;
    }

    // Results as the screen shows them (truncated to 0.1).
    private static double Tenths(double value) => double.IsFinite(value) ? Math.Floor(Math.Round(value * 10, 9)) / 10 : value;
    private static SheetCell Number(double? value, string format = "0.0") =>
        value is double n ? new SheetCell(format == "0.0" ? Tenths(n) : n, Format: format) : new SheetCell("—");
    private static SheetCell Whole(double value) => new(Math.Round(value), Format: "0");

    private static string TurnName(SignalTurn turns) => SignalAnalysis.TurnName(turns);

    private static IEnumerable<(SignalTurn Turn, string Label)> TurnsOf(bool uTurns) => uTurns ? Turns : Turns.Skip(1);

    private static List<SheetCell> ApproachHeader(string label, IEnumerable<(string Name, int Span)> approaches, int rowSpan = 2) =>
        [new SheetCell(label, RowSpan: rowSpan), .. approaches.Select(a => new SheetCell(a.Name, a.Span))];

    private static SheetTable VolumeTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches, bool uTurns)
    {
        var turns = TurnsOf(uTurns).ToArray();
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            ApproachHeader("구분", approaches.Select(a => (a.Name, turns.Length))),
            approaches.SelectMany(_ => turns.Select(t => (SheetCell)t.Label)).ToList(),
        };
        void Row(string label, Func<SignalApproach, SignalVolume, SheetCell> value) =>
            rows.Add([label, .. approaches.SelectMany(a => turns.Select(t => value(a.Input, a.Input.Volume(t.Turn))))]);
        void PerApproach(string label, Func<SignalApproach, SheetCell> value) =>
            rows.Add([label, .. approaches.Select(a => value(a.Input) with { ColumnSpan = turns.Length })]);
        Row("교통량 V (대/시)\n승용차", (_, v) => Whole(v.Cars));
        Row("교통량 V (대/시)\n버스", (_, v) => Whole(v.Buses));
        Row("교통량 V (대/시)\n화물차", (_, v) => Whole(v.Heavy));
        PerApproach("첨두시간계수\nPHF", a => Number(a.Phf, "0.00"));
        Row("교통류율 (대/시)\n승용차", (a, v) => Number(v.Cars / a.Phf));
        Row("교통류율 (대/시)\n중차량", (a, v) => Number((v.Heavy + v.Buses) / a.Phf));
        Row("중차량 비율\npHV", (_, v) => v.Total > 0 ? Number((v.Heavy + v.Buses) / v.Total, "0.000") : "—");
        PerApproach("중차량 승용차환산계수\nEHV", _ => Number(1.8));
        Row("승용차환산 교통류율\nvpce (승용차/시)", (a, v) => Number(v.Equivalent(a.Phf)));
        return new SheetTable(rows, 2);
    }

    private static SheetTable LaneTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var spans = approaches.Select(a => Math.Max(1, a.Input.Lanes.Count)).ToArray();
        var rows = new List<IReadOnlyList<SheetCell>> { ApproachHeader("구분", approaches.Select((a, i) => (a.Name, spans[i])), 1) };
        void Row(string label, Func<SignalApproach, int, SheetCell> value) =>
            rows.Add([label, .. approaches.SelectMany(a => a.Input.Lanes.Count == 0 ? new SheetCell[] { "—" } : a.Input.Lanes.Select((_, i) => value(a.Input, i)))]);
        void PerApproach(string label, Func<SignalApproach, SheetCell> value) =>
            rows.Add([label, .. approaches.Select((a, i) => value(a.Input) with { ColumnSpan = spans[i] })]);
        Row("차로", (_, i) => new SheetCell(i + 1));
        Row("진행방향", (a, i) => TurnName(a.Lanes[i].Turns));
        Row("차로폭 (m)", (a, i) => Number(a.Lanes[i].Width));
        Row("초기대기차량 (승용차)", (a, i) => Whole(a.Lanes[i].Queue));
        PerApproach("접근경사 (%)", a => Number(a.Grade));
        PerApproach("우회전 부가차로 (m)", a => a.RightTiming?.Geometry is { AuxiliaryMetres: > 0 } g ? Number(g.AuxiliaryMetres) : "없음");
        PerApproach("교통섬 대기공간 (m)", a => a.RightTiming?.Geometry is { IslandMetres: > 0 } g ? Number(g.IslandMetres) : "없음");
        PerApproach("횡단보도 길이 (m)", a => a.CrosswalkMetres > 0 ? Number(a.CrosswalkMetres) : "—");
        PerApproach("우회전 보행녹색\n시작·지속 (초)", a => a.RightTiming is { PedestrianGreenDuration: > 0 } t
            ? $"{Tenths(t.PedestrianGreenStart):0.0} · {Tenths(t.PedestrianGreenDuration):0.0}" : "—");
        return new SheetTable(rows, 1);
    }

    private static SheetTable MovementTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches, bool uTurns)
    {
        // As wide as the approach in the volume table, so movement names stay on one line.
        var span = TurnsOf(uTurns).Count();
        var rows = new List<IReadOnlyList<SheetCell>> { ApproachHeader("이동류", approaches.Select(a => (a.Name, span)), 1) };
        void Row(string label, Func<(SignalApproachResult Result, SignalApproach Input, string Name), string> text) =>
            rows.Add([label, .. approaches.Select(a => new SheetCell(text(a), span))]);
        if (uTurns)
            Row("유턴", a => a.Input.UTurn.Total <= 0 ? "—" : a.Input.DedicatedUTurnSignal ? "유턴 전용신호" : "유턴");
        Row("좌회전", a => a.Input.Left.Total <= 0 && !a.Input.Lanes.Any(l => l.Turns.HasFlag(SignalTurn.Left)) ? "—"
            : a.Input.CombinedLeft ? "보호·비보호 겸용" : a.Input.PermissiveLeft ? "비보호" : "녹색 보호");
        Row("직진", a => a.Input.Through.Total <= 0 && !a.Input.Lanes.Any(l => l.Turns.HasFlag(SignalTurn.Through)) ? "—" : "녹색 직진");
        Row("우회전", a =>
        {
            var right = a.Result.Groups.Select(g => g.RightTurn).FirstOrDefault(r => r is not null);
            if (right is null) return a.Input.Right.Total > 0 ? "녹색 우회전" : "—";
            var names = right.Movements.Where(m => m.Turn == SignalTurn.Right).Select(m => m.Name).Distinct();
            return $"{(right.Dedicated ? "전용신호" : right.GreenOnly ? "적색 우회전 금지" : $"조건 {right.ConditionLabel}")}\n{string.Join("\n", names)}";
        });
        return new SheetTable(rows, 1);
    }

    private static SheetTable PhaseTable(SignalInput input, SignalResult result,
        (SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "현시", "녹색 G (초)", "황색 (초)", "전적색 (초)", new("진행 이동류", Math.Max(1, approaches.Length)) },
        };
        for (var i = 0; i < input.Stages.Count; i++)
        {
            var stage = input.Stages[i];
            var moving = approaches.Where(a => stage.For(a.Input.Direction) != SignalTurn.None)
                .Select(a => $"{a.Name} {TurnName(stage.For(a.Input.Direction))}");
            rows.Add([$"{i + 1}현시", Number(stage.Green), Number(stage.Yellow), Number(stage.AllRed),
                new SheetCell(string.Join(" · ", moving), Math.Max(1, approaches.Length))]);
        }
        rows.Add(["주기 C (초)", new SheetCell(Tenths(result.Cycle), 3), new SheetCell("", Math.Max(1, approaches.Length))]);
        rows.Add(new List<SheetCell> { "접근로·차로군", "유효녹색 g (초)", new("", 2), new("", Math.Max(1, approaches.Length)) });
        foreach (var (approach, _, name) in approaches)
            foreach (var group in approach.Groups)
                rows.Add([$"{name} {GroupLabel(approach, group)}", Number(group.Green), new SheetCell("", 2),
                    new SheetCell($"{string.Join(",", group.Lanes)}차로", Math.Max(1, approaches.Length))]);
        return new SheetTable(rows, 1);
    }

    private static SheetTable AssignmentTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches, bool uTurns)
    {
        var spans = approaches.Select(a => Math.Max(1, a.Input.Lanes.Count)).ToArray();
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            ApproachHeader("이동류 / 차로", approaches.Select((a, i) => (a.Name, spans[i]))),
            approaches.SelectMany(a => a.Input.Lanes.Count == 0 ? new SheetCell[] { "—" }
                : a.Input.Lanes.Select((lane, i) => (SheetCell)$"{i + 1}차로\n{TurnName(lane.Turns)}")).ToList(),
        };
        foreach (var (turn, label) in TurnsOf(uTurns))
            rows.Add([label, .. approaches.SelectMany(a => a.Input.Lanes.Count == 0 ? new SheetCell[] { "" }
                : a.Input.Lanes.Select(lane => (SheetCell)(lane.Turns.HasFlag(turn) ? "■" : "□")))]);
        return new SheetTable(rows, 2);
    }

    private static SheetTable? AllocationTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var lanes = approaches.SelectMany(a => (a.Result.LaneAllocation ?? []).Select(lane => (a.Name, Lane: lane))).ToArray();
        if (lanes.Length == 0) return null;
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "차로", "실질적 차로이용", "좌회전", "직진", "우회전", "공용 녹색 우회전" },
        };
        rows.AddRange(lanes.Select(item => (IReadOnlyList<SheetCell>)new List<SheetCell>
        {
            item.Name, item.Lane.Auxiliary ? "우회전 부가차로" : $"{item.Lane.Lane}차로", TurnName(item.Lane.Turns),
            Number(item.Lane.Left), Number(item.Lane.Through), Number(item.Lane.Right), Number(item.Lane.SharedGreenRight),
        }));
        return new SheetTable(rows, 1);
    }

    private static SheetTable GroupTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "차로군", "차로", "교통량 (대/시)", "승용차환산 교통량 v (승용차/시)" },
        };
        foreach (var (approach, _, name) in approaches)
            foreach (var group in approach.Groups)
                rows.Add([name, GroupLabel(approach, group), LaneNames(approach, group), Whole(group.Volume), Number(group.Demand)]);
        return new SheetTable(rows, 1);
    }

    private static SheetTable CapacityTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "차로군", "교통량 v\n(승용차/시)", "포화교통류율 s\n(승용차/시)", "유효녹색 g\n(초)",
                "용량 c\n(승용차/시)", "포화도\nX", "균일지체 dU\n(초/대)" },
        };
        foreach (var (approach, _, name) in approaches)
            foreach (var group in approach.Groups)
                rows.Add([name, GroupLabel(approach, group), Number(group.Demand), Number(group.SaturationFlow), Number(group.Green),
                    Number(group.Capacity), double.IsFinite(group.Saturation) ? Number(group.Saturation, "0.00") : "—", Number(group.UniformDelay)]);
        return new SheetTable(rows, 1);
    }

    private static SheetTable? RightTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", new("이동류", 2), "산정 조건", "유효 진입시간\n(초)", "교통량 v\n(승용차/시)", "용량 c\n(승용차/시)",
                "균일지체 dU\n(초/대)", "접근지체\n(초/대)" },
        };
        foreach (var (approach, _, name) in approaches)
            foreach (var group in approach.Groups.Where(g => g.RightTurn is not null))
                foreach (var move in group.RightTurn!.Movements)
                    rows.Add([name, new SheetCell(move.Name, 2), group.RightTurn.ConditionLabel, Number(move.EffectiveGreen), Number(move.Demand),
                        Number(move.Capacity), move.Demand > 0 ? Number(move.UniformDelay) : "—", move.Demand > 0 ? Number(move.AccessDelay) : "—"]);
        return rows.Count > 1 ? new SheetTable(rows, 1) : null;
    }

    private static SheetTable MovementCapacityTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "이동류", "수요 v\n(승용차/시)", "직진환산계수\nE", "직진환산 수요\nv×E", "차로군",
                "잠재용량\n(승용차/시)", "용량 c\n(승용차/시)", "포화도\nX",
                "균일지체 dU\n(초/대)", "평균접근지체 d\n(초/대)" },
        };
        foreach (var (approach, input, name) in approaches)
            foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.UTurn })
            {
                var groups = approach.Groups.Where(group => group.Turns.HasFlag(turn)).ToArray();
                var direction = approach.Directions?.FirstOrDefault(item => item.Turn == turn);
                var demand = direction?.Demand ?? input.Volume(turn).Equivalent(input.Phf);
                if (demand <= 0 && groups.Length == 0) continue;
                var leftLane = input.Lanes.Select((lane, index) => (lane, index)).FirstOrDefault(item => item.lane.Turns.HasFlag(SignalTurn.Left)).index + 1;
                double? factor = turn switch
                {
                    SignalTurn.Left => SignalAnalysis.LeftTurnEquivalent(input, leftLane),
                    SignalTurn.Through => 1,
                    _ => null,
                };
                double? capacity = direction?.Capacity;
                double? delay = direction?.Delay;
                if (capacity is null && groups.Length > 0)
                {
                    capacity = groups.Sum(group => group.Demand > 0 ? group.Capacity * Math.Min(1, demand / group.Demand) : group.Turns == turn ? group.Capacity : 0);
                    var weighted = groups.Where(group => group.Demand > 0).ToArray();
                    delay = weighted.Length == 0 ? null : weighted.Sum(group => group.Delay * group.Demand) / weighted.Sum(group => group.Demand);
                }
                var details = SignalAnalysis.ReadMovementDetails(approach, turn);
                rows.Add([name, TurnName(turn), Number(demand), factor is double e ? Number(e, "0.00") : "—",
                    factor is double f ? Number(demand * f) : "—", string.Join(", ", groups.Select(group => GroupLabel(approach, group))),
                    Number(details.PotentialCapacity), capacity is double c ? Number(c) : "—",
                    capacity is double cap && cap > 0 ? Number(demand / cap, "0.00") : "—", Number(details.UniformDelay),
                    delay is double d ? Number(d) : "—"]);
            }
        return new SheetTable(rows, 1);
    }

    private static SheetTable DelayTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "차로군", "균일지체 dU\n(초/대)", "연동보정계수\nPF", "증분지체 dI\n(초/대)",
                "대기행렬지체 dQ\n(초/대)", "평균접근지체 d\n(초/대)", "서비스수준" },
        };
        foreach (var (approach, _, name) in approaches)
            foreach (var group in approach.Groups)
                rows.Add([name, GroupLabel(approach, group), Number(group.UniformDelay), Number(group.ProgressionFactor, "0.000"),
                    Number(group.IncrementalDelay), Number(group.QueueDelay), Number(group.Delay), group.Los ?? "—"]);
        return new SheetTable(rows, 1);
    }

    private static SheetTable? DirectionTable((SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "방향", "교통량 v\n(승용차/시)", "용량 c\n(승용차/시)", "연동보정계수\nPF",
                "평균접근지체 d\n(초/대)", "서비스수준" },
        };
        foreach (var (approach, _, name) in approaches)
            foreach (var direction in approach.Directions ?? [])
                rows.Add([name, direction.Turn switch { SignalTurn.Left => "좌회전", SignalTurn.Through => "직진", SignalTurn.UTurn => "유턴", _ => "우회전" },
                    Number(direction.Demand), Number(direction.Capacity), direction.ProgressionFactor is double pf ? Number(pf, "0.000") : "—",
                    Number(direction.Delay), direction.Delay is double delay ? SignalAnalysis.Los(delay) : "—"]);
        return rows.Count > 1 ? new SheetTable(rows, 1) : null;
    }

    private static SheetTable ApproachTable(SignalResult result, (SignalApproachResult Result, SignalApproach Input, string Name)[] approaches)
    {
        var rows = new List<IReadOnlyList<SheetCell>>
        {
            new List<SheetCell> { "접근로", "교통량\n(대/시)", "승용차환산 교통량\n(승용차/시)", "승용차환산 용량\n(승용차/시)",
                "평균접근지체 d\n(초/대)", "서비스수준" },
        };
        foreach (var (approach, _, name) in approaches)
            rows.Add([name, Whole(approach.Volume), Number(approach.Demand), Number(approach.Capacity), Number(approach.Delay), approach.Los ?? "—"]);
        rows.Add(["교차로 전체", Whole(result.Volume), Number(result.Approaches.Sum(a => a.Demand)), Number(result.Approaches.Sum(a => a.Capacity)),
            Number(result.Delay), result.Los ?? "—"]);
        return new SheetTable(rows, 1);
    }

    private static string GroupLabel(SignalApproachResult approach, SignalLaneGroup group)
    {
        if (group.ThroughRoutes != SignalThroughRoutes.None)
            return string.Join("·", new[] { (SignalThroughRoutes.Main, "직진"), (SignalThroughRoutes.Left, "직진(좌)"),
                (SignalThroughRoutes.Right, "직진(우)") }.Where(item => group.ThroughRoutes.HasFlag(item.Item1)).Select(item => item.Item2));
        if (group.Turns == SignalTurn.Left && approach.PermissiveLeft is { } left)
            return left.Combined is null ? "좌(비보호)" : "좌(겸용)";
        return TurnName(group.Turns);
    }

    private static string LaneNames(SignalApproachResult approach, SignalLaneGroup group) =>
        string.Join(", ", group.Lanes.Select(lane => approach.LaneAllocation?.Any(a => a.Lane == lane && a.Auxiliary) == true
            ? "부가차로" : $"{lane}"));
}
