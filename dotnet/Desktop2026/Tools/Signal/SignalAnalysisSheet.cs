using System.Text.RegularExpressions;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Chapter 8 report arranged as a matrix by approach, lane and movement. The report reads the input and
// the completed KHCA analysis. A group result is only written to a movement cell when it represents that movement.
internal static class SignalAnalysisSheet
{
    private static readonly SignalTurn[] BasicTurns = [SignalTurn.Left, SignalTurn.Through, SignalTurn.Right];
    private static readonly SignalTurn[] AllTurns = [SignalTurn.UTurn, .. BasicTurns];
    private static readonly Regex FormulaSubscripts = new(@"\b(?:[pE]HV|[vc]pce|fG|fw|EM|d[UIQ]|ΣD)\b");
    private static readonly Regex FormulaSuperscripts = new(@"\b(?:[Vvc]D)\b");

    internal static AnalysisSheet Build(SignalInput input, SignalResult result, DateTime? analyzedAt = null)
    {
        var approaches = result.Approaches.OrderBy(a => ReportOrder(a.Direction))
            .Select(a => new Approach(input.Approaches.Single(i => i.Direction == a.Direction), a, result.Cycle, input.FiveLegGeometry is not null)).ToArray();
        var turns = approaches.Any(a => a.Input.UTurn.Total > 0 || a.Lanes.Any(l => l.Turns.HasFlag(SignalTurn.UTurn)))
            ? AllTurns : BasicTurns;
        var codes = new List<Movement>();
        if (turns.Contains(SignalTurn.UTurn)) codes.Add(new(SignalTurn.UTurn, "UT"));
        if (approaches.Any(a => a.Input.PermissiveLeft || a.Input.CombinedLeft)) codes.Add(new(SignalTurn.Left, "LTPM"));
        var protectedLeft = new Movement(SignalTurn.Left, "LTOG");
        if (approaches.Any(approach => approach.HasMovement(protectedLeft)))
            codes.Add(protectedLeft);
        codes.Add(new(SignalTurn.Through, "THOG"));
        foreach (var (route, code) in new[] { (SignalThroughRoutes.Left, "THLOG"), (SignalThroughRoutes.Right, "THROG") })
            if (approaches.Any(a => a.HasMovement(new(SignalTurn.Through, code, route))))
                codes.Add(new(SignalTurn.Through, code, route));
        if (approaches.Any(a => !a.Input.ProhibitRightOnRed && !a.Input.DedicatedRightSignal))
            codes.AddRange([new(SignalTurn.Right, "RTOR1"), new(SignalTurn.Right, "RTOR2")]);
        if (approaches.Any(a => a.HasBypass)) codes.Add(new(SignalTurn.Right, "RTOG-"));
        codes.Add(new(SignalTurn.Right, "RTOG"));

        var blocks = new List<SheetBlock>();
        var timestamp = (analyzedAt ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        void Heading(string title, int level = 1) =>
            blocks.Add(new SheetHeading(title, level) { Formula = ReportLabel(title) as SheetFormula });
        void Table(IEnumerable<IReadOnlyList<SheetCell>> rows, int headerRows = 0) =>
            blocks.Add(new SheetTable(rows.ToArray(), headerRows));
        SheetCell[] LaneRow(SheetCell label, Func<Approach, Lane, SheetCell> value) =>
            [label, .. approaches.SelectMany(a => a.Lanes.Select(lane => value(a, lane)))];
        SheetCell[] DirectionRow(string label, Func<Approach, SignalTurn, SheetCell> value) =>
            [new SheetCell(ReportLabel(label)), .. approaches.SelectMany(a => turns.Select(turn => value(a, turn)))];
        SheetCell DirectionValue(Approach a, SignalTurn t, Func<Measures, double?> field, string format = "0.0",
            bool blankZero = false, ResultMeasure? measure = null) =>
            a.HasTurn(t) ? N(a.Direction(t) is { } direction ? field(direction) : null, format, blankZero, measure)
                : Status(NotApplicable);
        SheetCell LaneMovementValue(Approach a, Lane lane, Movement movement, double? value, string format = "0.0") =>
            Metric(value, a.Assigned(lane, movement), format,
                blankZero: movement.Code is "RTOR2" or "RTOG-");
        SheetCell[] DirectionHead(string label) => Header(label, approaches, _ => turns.Length);
        SheetCell[] DirectionLabels(string label = "진행방향", bool blankInExcel = false) =>
            [new SheetCell(label) { BlankInExcel = blankInExcel }, .. approaches.SelectMany(_ => turns.Select(t =>
                (SheetCell)SignalAnalysis.TurnName(t)))];
        SheetCell[] LaneHead(string label, int offset = 1) => Header(label, approaches, a => a.Lanes.Length, offset);
        SheetCell[] LaneNumbers(int offset = 1) => LaneRow(new("차로", offset), (_, lane) => lane.Label);
        SheetCell RowHeading(string label, int span = 1) => new(ReportLabel(label), span)
        {
            FieldStyle = span > 1 ? FieldSheetStyle.TableMergedHeader : FieldSheetStyle.TableHeader,
        };
        SheetCell[] LaneMarkings(int offset = 1, bool highlightTurns = false) => LaneRow(RowHeading("진행방향", offset),
            (approach, lane) => new SheetCell(SignalAnalysis.TurnName(approach.AnalyzedLaneTurns(lane)))
            {
                FieldStyle = highlightTurns ? FieldSheetStyle.TableHeader : FieldSheetStyle.TableStatus,
            });
        SheetCell[] ApproachRow(string label, Func<Approach, SheetCell> value, Func<Approach, int> span, int offset = 1,
            bool highlightLabel = false, bool separateApproaches = false) =>
            [highlightLabel ? RowHeading(label, offset) : new(ReportLabel(label), offset), .. approaches.Select(a => value(a) with
            { ColumnSpan = span(a), EndSignalColumnGroup = separateApproaches })];
        IEnumerable<SheetCell[]> MovementRows(Func<Approach, Movement, IEnumerable<SheetCell>> cells)
        {
            foreach (var group in codes.GroupBy(m => m.Turn))
            {
                var first = true;
                foreach (var movement in group)
                {
                    var values = approaches.SelectMany(a => cells(a, movement));
                    var code = new SheetCell(movement.Code);
                    yield return first
                        ? [new(SignalAnalysis.TurnName(movement.Turn), RowSpan: group.Count()), code, .. values]
                        : [code, .. values];
                    first = false;
                }
            }
        }
        void MovementTable(string title, Func<Approach, Lane, Movement, SheetCell> value)
        {
            Heading(title, 2);
            Table([LaneHead("접근로", 2), LaneNumbers(2), LaneMarkings(2),
                .. MovementRows((a, m) => a.Lanes.Select(l => value(a, l, m)))], 3);
        }

        Heading("1. 일반사항", 0);
        blocks.Add(new SheetFields([
            ("교차로명", Entered(input.Name)), ("교차로도로", IntersectionRoads(input)),
            ("조사원", Entered(input.Surveyor)), ("조사일시", Survey(input)),
            ("분석가", Entered(input.Analyst)), ("분석일시", timestamp),
            ("주기 C(초)", $"{result.Cycle:0.##}"),
        ]));

        var phfFormat = approaches.All(approach => FitsDecimals(approach.Input.Phf, 1)) ? "0.0" : "0.00";
        Heading("[1단계] 입력자료 보정", 0);
        Heading("1.1 교통량 보정");
        Table([
            DirectionHead("방향"), DirectionLabels(blankInExcel: true),
            DirectionRow("교통량 VD\n승용차", (a, t) => N(a.Input.Volume(t).Cars, "0", blankZero: true)),
            DirectionRow("교통량 VD\n중차량", (a, t) => N(Heavy(a.Input.Volume(t)), "0", blankZero: true)),
            DirectionRow("첨두시간계수\nPHF", (a, _) => N(a.Input.Phf, phfFormat)),
            DirectionRow("교통류율 vD\n승용차", (a, t) => N(a.Input.Volume(t).Cars / a.Input.Phf, blankZero: true)),
            DirectionRow("교통류율 vD\n중차량", (a, t) => N(Heavy(a.Input.Volume(t)) / a.Input.Phf, blankZero: true)),
            DirectionRow("중차량비율\npHV", (a, t) => N(HeavyRatio(a.Input.Volume(t)), "0.000", blankZero: true)),
            DirectionRow("중차량 승용차환산계수\nEHV", (_, _) => N(1.8)),
            DirectionRow("승용차환산\nvpce", (a, t) => N(a.Input.Volume(t).Equivalent(a.Input.Phf), blankZero: true)),
        ], 2);
        Heading("1.2 차로구성 보정 및 도류화시설 대기공간 산정");
        var geometryColumns = 2 + approaches.Sum(a => a.ConfiguredLaneCount);
        SheetCell[] ConfiguredNumbers(bool adjusted) => [new("차로", 2, Header: true), .. approaches.SelectMany(a =>
            Enumerable.Range(1, a.ConfiguredLaneCount).Select(number => adjusted && number > a.Input.Lanes.Count
                ? Status(NotApplicable) with { Header = true } : new SheetCell(number, Header: true)))];
        IEnumerable<SheetCell[]> MarkingRows(string title, bool adjusted)
        {
            for (var i = 0; i < AllTurns.Length; i++)
            {
                var turn = AllTurns[i];
                var lanes = approaches.SelectMany(a => Enumerable.Range(1, a.ConfiguredLaneCount).Select(number =>
                    (SheetCell)(adjusted && number > a.Input.Lanes.Count ? "☒"
                        : a.ConfiguredMarking(number, adjusted).HasFlag(turn) ? "■" : "□")));
                var label = new SheetCell(SignalAnalysis.TurnName(turn), Header: true);
                yield return i == 0 ? [new(title, RowSpan: AllTurns.Length), label, .. lanes] : [label, .. lanes];
            }
        }
        Table([
            Header("구분", approaches, a => a.ConfiguredLaneCount, 2), ConfiguredNumbers(false), .. MarkingRows("입력 차로구성", false),
            ApproachRow("도류화시설", a => a.Channelization, a => a.ConfiguredLaneCount, 2),
            ConfiguredNumbers(true), .. MarkingRows("보정 차로구성", true),
            ApproachRow("대기공간 (승용차 기준)", a => a.Storage, a => a.ConfiguredLaneCount, 2),
        ], 2);

        Heading("[2단계] 이동류 분석", 0);
        Heading("2.1 접근로 이동류 조합");
        Table([Header("접근로", approaches, _ => 2), .. turns.Select(t =>
            ApproachRow(LongTurn(t), a =>
            {
                var labels = codes.Where(m => m.Turn == t && a.HasMovement(m))
                    .Select(m => m.Code.StartsWith("RTOR", StringComparison.Ordinal) ? "RTOR" : m.Code).Distinct().ToArray();
                return labels.Length > 0 ? string.Join("\n", labels) : Status(NotApplicable);
            }, _ => 2))], 1);
        Heading("2.2 이동류 유효신호시간");
        Table([(SheetCell[])["진행방향", "이동류", .. approaches.Select(a => new SheetCell(a.Name, 2))],
            (SheetCell[])[new SheetCell("") { BlankInExcel = true }, new SheetCell("") { BlankInExcel = true },
                .. approaches.SelectMany(_ => new SheetCell[] { "진입", "분석주기" })],
            .. MovementRows((a, m) =>
            {
                var move = a.ApproachMovement(m);
                return [Metric(move?.Green, a.HasMovement(m)), Metric(move?.Cycle, a.HasMovement(m))];
            })], 2);
        Heading("2.3 차로 이동류 조합 (■=배정)");
        Table([LaneHead("접근로", 2), LaneRow(new("차로 / 진행방향", 2), (_, l) => $"{l.Label}\n{SignalAnalysis.TurnName(l.ConfiguredSharedLeftThrough)}"),
            .. MovementRows((a, m) => a.Lanes.Select(l => (SheetCell)(a.Assigned(l, m) ||
                m.Code == "LTOG" && l.ConfiguredSharedLeftThrough == (SignalTurn.Left | SignalTurn.Through) &&
                a.HasMovement(m) ? "■" : "□")))], 2);

        Heading("[3단계] 차로 수요교통량 추정", 0);
        Heading("3.1 차로 방향별 수요교통량 추정");
        blocks.Add(new SheetHeading("○ 차로·방향별 승용차환산 수요교통량 추정", 2) { PlainCaption = true });
        Movement[] redRight = [new(SignalTurn.Right, "RTOR1"), new(SignalTurn.Right, "RTOR2")];
        var greenRight = new Movement(SignalTurn.Right, "RTOG");
        bool ReportsRed(Approach approach) => redRight.Any(approach.HasMovement);
        bool UsesSharedLeftRightRow(Approach approach) => ReportsRed(approach) && approach.Lanes.Any(l =>
            l.Turns.HasFlag(SignalTurn.Left | SignalTurn.Right));
        bool SplitsRight(Approach approach, Lane lane) => lane.Turns.HasFlag(SignalTurn.Right) && ReportsRed(approach) &&
            (approach.Result.ReportDelayGroups is not null || lane.Turns != SignalTurn.Right);
        var sharedLeftRightWorksheet = approaches.Any(UsesSharedLeftRightRow);
        var splitRight = approaches.Any(a => a.Lanes.Any(lane => SplitsRight(a, lane)));
        SheetCell MergeRightDemand(SheetCell cell) => cell with
        {
            RowSpan = 2,
            FieldStyle = cell.BlankInExcel || cell.Value is not double demand ? FieldSheetStyle.SignalVerticalGroupLabel
                : demand >= 1000 ? FieldSheetStyle.SignalGroupDemandGroupedDecimal : FieldSheetStyle.SignalGroupDemandDecimal,
        };
        IEnumerable<SheetCell[]> DemandRows()
        {
            foreach (var turn in turns)
            {
                if (turn != SignalTurn.Right || !splitRight)
                {
                    yield return [SignalAnalysis.TurnName(turn), .. approaches.SelectMany(a =>
                        (SheetCell[])[N(a.DemandTotal(turn), blankZero: true), .. a.Lanes.Select(l => Metric(a.AllocatedDemand(l, turn), l.Turns.HasFlag(turn), blankZero: true))])];
                    continue;
                }
                yield return ["우 (RTOG)", .. approaches.SelectMany(a => (SheetCell[])[
                    MergeRightDemand(N(a.DemandTotal(turn), blankZero: true)),
                    .. a.Lanes.Select(l =>
                    {
                        var demand = a.AllocatedDemand(l, turn);
                        var includesRed = SplitsRight(a, l);
                        var flow = includesRed
                            ? (a.HasBypass ? l.Allocation?.SharedGreenRight : a.LaneMovement(l, greenRight)?.Demand) ?? demand
                            : demand;
                        var merged = l.Turns.HasFlag(turn) && !includesRed;
                        var metric = Metric(flow, l.Turns.HasFlag(turn), blankZero: true);
                        return merged ? MergeRightDemand(metric) : metric;
                    })])];
                yield return ["우 (RTOR)", .. approaches.SelectMany(a => a.Lanes
                    .Where(l => !l.Turns.HasFlag(turn) || SplitsRight(a, l))
                    .Select(l =>
                    {
                        if (!l.Turns.HasFlag(turn)) return Status(NotApplicable);
                        var red = a.HasBypass && l.Allocation?.SharedGreenRight is double green && l.Allocation.Right >= green
                            ? l.Allocation.Right - green
                            : redRight.Sum(movement => a.LaneMovement(l, movement)?.Demand ?? 0);
                        return Metric(red, true, blankZero: true);
                    }))];
            }
        }
        Table([Header("접근로", approaches, a => 1 + a.Lanes.Length),
            (SheetCell[])["차로", .. approaches.SelectMany(a => (SheetCell[])["수요", .. a.Lanes.Select(l => (SheetCell)l.Label)])],
            (SheetCell[])["진행방향", .. approaches.SelectMany(a => (SheetCell[])[new SheetCell(ReportLabel("vpce")),
                .. a.Lanes.Select(l => (SheetCell)SignalAnalysis.TurnName(l.ConfiguredSharedLeftThrough))])],
            .. DemandRows()], 3);
        Heading("3.2 차로이용 판단 및 차로군 분류");
        Table([LaneHead("접근로"), LaneRow("차로", (_, l) => new SheetCell(l.Number)),
            LaneRow("실질적 차로이용", (a, l) => SignalAnalysis.TurnName(a.AnalyzedLaneTurns(l))),
            GroupRow("차로군", approaches, (_, g) => SignalAnalysis.TurnName(g.Turns))], 2);

        // A reported zero-length window has no operating value. Keep its numeric
        // slot and format in the three-leg exclusive-right schedule.
        bool HasTrailingRedOnly(Approach approach, Lane lane) => approaches.Length == 3 &&
            lane.Turns == SignalTurn.Right && !approach.HasMovement(new(SignalTurn.Right, "RTOG")) &&
            approach.HasMovement(new(SignalTurn.Right, "RTOR2"));
        bool HasEmptyLeadingRed(Approach approach, Lane lane, Movement movement) =>
            approaches.Length == 3 && lane.Turns == SignalTurn.Right && movement.Code == "RTOR1" &&
            (HasTrailingRedOnly(approach, lane) ||
                approach.LaneMovement(lane, movement) is { Green: 0, Demand: 0 });
        SheetCell NumericBlank(FieldSheetStyle fieldStyle) => new((object?)null) { FieldStyle = fieldStyle };
        bool HasInactiveTurnSlot(Approach approach, Lane lane, Movement movement) =>
            HasTrailingRedOnly(approach, lane) && movement.Code is "RTOR1" or "RTOG";

        Heading("[4단계] 차로 용량, 균일지체 산정", 0);
        Heading("4.1 이동류 잠재용량, 교통량 산정");
        if (sharedLeftRightWorksheet)
        {
            // Retain the styled position of the reference's program-marked caption.
            blocks.Add(new SheetHeading("", 2) { PlainCaption = true });
        }
        Heading("○ 승용차환산 포화교통류율", 2);
        var width = 2 + approaches.Sum(a => a.Lanes.Length);
        var gradeFormat = approaches.All(a => FitsDecimals(a.Input.Grade, 1)) ? "0.0" : "0.00";
        var gradeFactorFormat = approaches.All(a => FitsDecimals(SignalAnalysis.SaturationGradeFactor(a.Input.Grade), 2))
            ? "0.00" : "0.000";
        var widthFactorFormat = approaches.All(a => a.Lanes.All(l => a.LaneWidth(l) is not double laneWidth ||
            FitsDecimals(SignalAnalysis.SaturationWidthFactor(laneWidth), 2))) ? "0.00" : "0.000";
        Table([LaneHead("접근로", 2),
            ApproachRow("접근경사 (%)", a => N(a.Input.Grade, gradeFormat), a => a.Lanes.Length, 2, highlightLabel: true, separateApproaches: true),
            ApproachRow("경사 보정계수 fG", a => N(SignalAnalysis.SaturationGradeFactor(a.Input.Grade), gradeFactorFormat), a => a.Lanes.Length,
                2, highlightLabel: true, separateApproaches: true),
            LaneRow(RowHeading("차로", 2), (_, lane) => RowHeading(lane.Label)), LaneRow(RowHeading("차로폭 (m)", 2), (a, l) => N(a.LaneWidth(l))),
            LaneRow(RowHeading("차로폭 보정계수 fw", 2), (a, l) => N(a.LaneWidth(l) is double laneWidth
                ? SignalAnalysis.SaturationWidthFactor(laneWidth) : null, widthFactorFormat)),
            LaneMarkings(2), new SheetCell[] { new(ReportLabel("이동류 직진환산계수 EM"), width, Header: true) },
            .. MovementRows((a, m) => a.Lanes.Select(l => HasInactiveTurnSlot(a, l, m)
                ? NumericBlank(FieldSheetStyle.TableCenteredHundredths)
                : LaneMovementValue(a, l, m, a.Equivalent(l, m), "0.00"))),
            new SheetCell[] { new("이동류 승용차환산 포화교통류율 (승용차/시/차로)", width, Header: true) },
            .. MovementRows((a, m) => a.Lanes.Select(l => HasInactiveTurnSlot(a, l, m)
                ? NumericBlank(FieldSheetStyle.SignalCellGroupedDecimal)
                : LaneMovementValue(a, l, m, a.MovementSaturation(l, m))))], 1);
        MovementTable("○ 이동류 승용차환산 잠재 용량 cpce (승용차/시)", (a, l, m) => LaneMovementValue(a, l, m, a.LaneMovement(l, m)?.Potential));
        MovementTable("○ 이동류 승용차환산 교통량 vpce (승용차/시)", (a, l, m) =>
            HasTrailingRedOnly(a, l) && m.Code == "RTOR1"
                ? NumericBlank(FieldSheetStyle.TableCenteredDecimal)
                : LaneMovementValue(a, l, m, a.LaneMovement(l, m)?.Demand));
        SheetCell ActiveMovementValue(Approach approach, Lane lane, Movement movement, Func<Measures, double?> read)
        {
            var measures = approach.LaneMovement(lane, movement);
            return measures is { NominalOnly: true } ? Status(NotApplicable) :
                LaneMovementValue(approach, lane, movement, measures is { } value ? read(value) : null);
        }
        MovementTable("○ 이동류 승용차환산 용량 cpce (승용차/시)", (a, l, m) => ActiveMovementValue(a, l, m, v => v.Capacity));
        Heading("4.2 이동류 평균균일지체 산정");
        MovementTable("○ 이동류 포화도 X", (a, l, m) =>
        {
            var v = a.LaneMovement(l, m);
            if (v is { Capacity: 0, Demand: 0 } && HasEmptyLeadingRed(a, l, m))
                return NumericBlank(FieldSheetStyle.TableCenteredHundredths);
            if (v is { Capacity: 0, Demand: 0 } or { NominalOnly: true }) return Status(NotApplicable);
            return LaneMovementValue(a, l, m,
                v?.Capacity is > 0 && v.Demand is { } demand ? demand / v.Capacity.Value : null, "0.00");
        });
        MovementTable("○ 이동류 평균균일지체 dU (초/대)", (a, l, m) => HasEmptyLeadingRed(a, l, m)
            ? NumericBlank(FieldSheetStyle.TableCenteredDecimal)
            : ActiveMovementValue(a, l, m, v =>
            // The analysis retains a nominal delay for some red turns with zero-length windows.
            m.Code is "RTOR1" or "RTOR2" && v is { Green: 0, Demand: 0 } ? null : v.Uniform));
        void DirectionByLane(string section, string item, Func<Approach, Lane, SignalTurn, SheetCell> value)
        {
            Heading(section);
            Heading(item, 2);
            Table([LaneHead("접근로"), LaneNumbers(), LaneMarkings(highlightTurns: true),
                .. turns.Select(t => LaneRow(SignalAnalysis.TurnName(t), (a, l) => value(a, l, t)))], 3);
        }
        DirectionByLane("4.3 차로 방향별 용량 산정", "○ 방향별 승용차환산 용량 cpce (승용차/시)",
            (a, l, t) => Metric(a.LaneDirection(l, t)?.Capacity, l.Turns.HasFlag(t)));
        DirectionByLane("4.4 차로 방향별 평균균일지체 산정", "○ 방향별 평균균일지체 (초/대)",
            (a, l, t) => Metric(a.LaneDirection(l, t)?.Uniform, l.Turns.HasFlag(t)));

        Heading("[5단계] 접근로 용량·접근지체 산정", 0);
        Heading("5.1 방향별 용량, 평균균일지체");
        blocks.Add(new SheetHeading("○ 방향별 승용차환산 용량", 2) { PlainCaption = true });
        Table([DirectionHead("접근로"), DirectionLabels("진행방향"),
            DirectionRow("승용차환산 용량", (a, t) => DirectionValue(a, t, d => d.Capacity, measure: ResultMeasure.Supply))], 2);
        blocks.Add(new SheetHeading("○ 방향별 평균균일지체", 2) { PlainCaption = true });
        Table([DirectionHead("접근로"), DirectionLabels("방향"),
            DirectionRow("평균균일지체", (a, t) => DirectionValue(a, t, d => d.Uniform))], 2);

        Heading("5.2 차로군 증분지체, 대기행렬지체 산정");
        SheetCell[] GroupValue(string label, Func<Approach, SignalLaneGroup, SheetCell> f, int rows = 1) =>
            GroupRow(new SheetCell(label, RowSpan: rows), approaches, f, separateGroups: true);
        SheetCell[] LaneTotal(Func<Approach, SheetCell> f) =>
            approaches.Select(a => f(a) with { ColumnSpan = a.Lanes.Length, EndSignalColumnGroup = true }).ToArray();
        Table([LaneHead("접근로"), GroupValue("차로", (_, g) =>
                g.Lanes.Length == 1 ? $"{g.Lanes[0]}차로" : $"{g.Lanes.Min()}-{g.Lanes.Max()}차로"),
            GroupRow(RowHeading("차로군"), approaches, (_, g) => new SheetCell(SignalAnalysis.TurnName(g.Turns))
                { FieldStyle = FieldSheetStyle.TableMergedHeader }),
            GroupValue("승용차환산 교통량", (_, g) => N(g.Demand), 2),
            LaneTotal(a => N(a.Result.Demand)),
            GroupValue("승용차환산 용량", (_, g) => N(g.Capacity, measure: ResultMeasure.Supply), 2),
            LaneTotal(a => N(a.Result.Capacity, measure: ResultMeasure.Supply)),
            GroupValue("포화도", (_, g) => N(g.Saturation, "0.00", measure: ResultMeasure.LowerInclusive)),
            ApproachRow("접근로 포화도", a => N(a.Result.Capacity > 0 ? a.Result.Demand / a.Result.Capacity : null, "0.00", measure: ResultMeasure.LowerInclusive), a => a.Lanes.Length, separateApproaches: true),
            GroupValue("평균증분지체", (_, g) => N(g.IncrementalDelay, blankZero: true)),
            GroupValue("초기대기행렬", (a, g) =>
            {
                var queue = a.QueuePerLane(g);
                return N(queue, queue == Math.Truncate(queue) ? "0" : "0.0", blankZero: true);
            }),
            GroupValue("평균대기행렬지체", (_, g) => N(g.QueueDelay, blankZero: true)),
        ], 2);
        Heading("5.3 방향/접근로/교차로 용량 산정");
        SheetCell[] DirectionTotal(string label, Func<Approach, SheetCell> f) => ApproachRow(label, f, _ => turns.Length, separateApproaches: true);
        double? VehicleCapacity(Approach a, SignalTurn t) =>
            a.HasTurn(t) ? a.Direction(t)?.Capacity / (1 + .8 * HeavyRatio(a.Input.Volume(t))) : null;
        Table([DirectionHead("접근로/진행방향"), DirectionLabels(blankInExcel: true),
            DirectionRow("승용차환산 용량\ncpce", (a, t) => DirectionValue(a, t, d => d.Capacity, measure: ResultMeasure.Supply)),
            DirectionTotal("접근로 승용차환산 용량\ncDpce = ΣD cpce", a => N(a.Result.Capacity, measure: ResultMeasure.Supply)),
            DirectionRow("중차량비율\npHV", (a, t) => N(HeavyRatio(a.Input.Volume(t)), "0.000", blankZero: true)),
            DirectionRow("용량(대/시)", (a, t) => Metric(VehicleCapacity(a, t), a.HasTurn(t), measure: ResultMeasure.Supply)),
            DirectionTotal("접근로 용량(대/시)\nc = ΣD cD", a =>
                N(turns.All(t => !a.Input.Volume(t).IsEmpty() ? VehicleCapacity(a, t).HasValue : true)
                    ? turns.Sum(t => VehicleCapacity(a, t) ?? 0) : null, measure: ResultMeasure.Supply)),
        ], 2);
        Heading("5.4 방향/접근로/교차로 평균접근지체 산정, 서비스수준 판정");
        Table([DirectionHead("구분"), DirectionLabels(blankInExcel: true),
            DirectionRow("교통류율\nvpce", (a, t) => N(a.Direction(t)?.Demand ?? a.Input.Volume(t).Equivalent(a.Input.Phf), blankZero: !a.HasTurn(t))),
            DirectionRow("평균균일지체\ndU", (a, t) => DirectionValue(a, t, d => d.Uniform)),
            DirectionRow("연동보정계수\nPF", (a, t) => a.HasTurn(t)
                ? N(a.Input.GreenArrival.HasValue && a.Direction(t)?.Progression is double factor && factor != 1
                    ? factor : null, "0.000")
                : Status(NotApplicable)),
            DirectionRow("평균증분지체\ndI", (a, t) => DirectionValue(a, t, d => d.Incremental, blankZero: true)),
            DirectionRow("평균대기행렬지체\ndQ", (a, t) =>
                DirectionValue(a, t, d => d.Queue, blankZero: true)),
            DirectionRow("평균접근지체\nd", (a, t) => DirectionValue(a, t, d => d.Delay, measure: ResultMeasure.LowerInclusive)),
            DirectionRow("서비스수준", (a, t) => a.Direction(t)?.Delay is double delay
                ? SignalAnalysis.Los(delay) : Status(a.HasTurn(t) ? NotCalculated : NotApplicable)),
            DirectionTotal("접근로\n평균접근지체 d", a => a.Result.Delay is double delay
                ? $"{N(delay, measure: ResultMeasure.LowerInclusive).Text} ({a.Result.Los})" : Status(NotCalculated)),
            new SheetCell[] { "교차로 전체\n평균접근지체 d", result.Volume == 0 ? new("미산정", approaches.Length * turns.Length) : result.Delay is double total
                ? new($"{N(total, measure: ResultMeasure.LowerInclusive).Text} 초/대 (LOS {result.Los})", approaches.Length * turns.Length)
                : Status(NotCalculated) with { ColumnSpan = approaches.Length * turns.Length } },
        ], 2);
        Heading("결과", 0);
        blocks.Add(new SheetResult(result.Volume == 0 ? "교차로 평균접근지체 미산정   ·   서비스수준 (LOS) 미산정" : result.Delay is double average
            ? $"교차로 평균접근지체 {N(average, measure: ResultMeasure.LowerInclusive).Text} 초/대   ·   서비스수준 (LOS) {result.Los}"
            : "교차로 평균접근지체를 산정할 수 없습니다") { BlankInExcel = result.Volume != 0 && result.Delay is null });
        var columns = Math.Max(blocks.OfType<SheetTable>().Max(t => t.Columns), geometryColumns - 1 + approaches.Length);
        var standardLaneColumns = 2 + approaches.Sum(a => a.Input.Lanes.Count);
        var columnWidths = Enumerable.Range(1, columns).Select(i => i switch
        {
            1 => 24.710625,
            2 when approaches.Length > 3 => 8.710625,
            _ when i > standardLaneColumns => 7.710625,
            _ when i >= 4 && i <= 2 + 2 * approaches.Length && i % 2 == 0 => 10.710625,
            _ => 9.710625,
        }).ToArray();
        return new("신호교차로 용량·서비스수준 분석",
            $"한국도로용량편람 2026 · {Program.ProductName}   ·   {input.Name}   ·   분석 일시 {timestamp}", blocks)
        { SignalReport = true, KhcsExcelPrint = columns <= 32, Timestamp = timestamp, ColumnWidths = columnWidths };
    }

    private static object ReportLabel(string text)
    {
        var formula = text.Replace("cDpce", "c^{D}_{pce}", StringComparison.Ordinal);
        formula = FormulaSubscripts.Replace(formula, match => $"{match.Value[0]}_{{{match.Value[1..]}}}");
        formula = FormulaSuperscripts.Replace(formula, match => $"{match.Value[0]}^{{D}}");
        return SheetFormula.WithScripts(formula);
    }

    private static SheetCell[] Header(string label, Approach[] approaches, Func<Approach, int> width, int offset = 1) =>
        [new(label, offset), .. approaches.Select(a => new SheetCell(a.Name, width(a)))];

    private static SheetCell[] GroupRow(SheetCell label, Approach[] approaches, Func<Approach, SignalLaneGroup, SheetCell> value,
        bool separateGroups = false)
    {
        var cells = new List<SheetCell> { label };
        foreach (var approach in approaches)
        {
            var seen = new HashSet<SignalLaneGroup>(ReferenceEqualityComparer.Instance);
            SignalLaneGroup? DelayGroup(Lane lane) => approach.Result.ReportDelayGroups is { } groups
                ? groups.FirstOrDefault(group => group.Lanes.Contains(lane.Number)) : lane.Group;
            for (var i = 0; i < approach.Lanes.Length;)
            {
                var group = DelayGroup(approach.Lanes[i]);
                var span = group is null ? 1 : approach.Lanes.Skip(i).TakeWhile(l => ReferenceEquals(DelayGroup(l), group)).Count();
                var cell = group is null ? Status(NotApplicable)
                    : seen.Add(group) ? value(approach, group) : Status("차로군 참조");
                cells.Add(cell with
                {
                    ColumnSpan = span,
                    EndSignalColumnGroup = separateGroups && span > 1,
                    FieldStyle = span == 1 && cell.FieldStyle == FieldSheetStyle.TableMergedHeader
                        ? FieldSheetStyle.TableHeader : cell.FieldStyle,
                });
                i += span;
            }
        }
        return cells.ToArray();
    }

    private static int ReportOrder(SignalDirection direction) => direction switch
    {
        SignalDirection.ExitClock8 => 0, SignalDirection.Eastbound => 1, SignalDirection.ExitClock10 => 2,
        SignalDirection.ExitClock2 => 3, SignalDirection.Westbound => 4, SignalDirection.ExitClock4 => 5,
        SignalDirection.ExitClock11 => 6, SignalDirection.Southbound => 7, SignalDirection.ExitClock1 => 8,
        SignalDirection.ExitClock5 => 9, SignalDirection.Northbound => 10, _ => 11,
    };

    private static string LongTurn(SignalTurn turn) => turn switch
    {
        SignalTurn.UTurn => "유턴", SignalTurn.Left => "좌회전", SignalTurn.Through => "직진", _ => "우회전",
    };

    private static string Survey(SignalInput input)
    {
        var date = input.SurveyDateOmitted ? "" : input.SurveyDate.ToString("yyyy-MM-dd");
        var time = input.SurveyWindow is { } window
            ? string.Join("~", new[] { window.Start, window.End }.Where(value => !string.IsNullOrWhiteSpace(value)))
            : input.SinglePointSurveyTime;
        return string.IsNullOrWhiteSpace(time) ? date : date.Length == 0 ? time : $"{date} {time}";
    }

    private static double Heavy(SignalVolume volume) => volume.Heavy + volume.Buses;
    private static double HeavyRatio(SignalVolume volume) => volume.Total > 0 ? Heavy(volume) / volume.Total : 0;
    private static bool FitsDecimals(double value, int digits) => Math.Abs(value - Math.Round(value, digits)) < 1e-9;
    private const string NotApplicable = "해당 없음";
    private const string NotCalculated = "미산정";

    private static string Entered(string value) => string.IsNullOrWhiteSpace(value) ? "" : value;

    private static string IntersectionRoads(SignalInput input)
    {
        string?[] officialRoads = [input.CrossRoadA, input.CrossRoadB, input.CrossRoadC];
        var blankOfficialRoads = officialRoads is ["", "", ""];
        var roads = input.Approaches.Select(approach =>
        {
            var name = approach.Name?.Trim() ?? "";
            if (name == SignalAnalysis.DirectionName(approach.Direction) ||
                name == SignalDrawingMap.DirectionLabel(approach.Direction)) return "";
            var leg = input.FiveLegGeometry?.Legs.FirstOrDefault(leg => leg.Direction == approach.Direction);
            if (leg is not null && (name == $"접근로 {leg.Id}" || name == $"갈래 {leg.Id}" ||
                name == SignalDrawingMap.LegDirectionLabel(leg.Clock) || name == $"{(leg.Clock == 0 ? 12 : leg.Clock)}시" ||
                blankOfficialRoads && IsDuplicateDirectionLabel(name))) return "";
            return name;
        }).Where(road => road.Length > 0).Distinct(StringComparer.Ordinal).ToArray();
        if (roads.Length > 0) return string.Join(" · ", roads);
        return string.Join(" · ", officialRoads.Where(road => !string.IsNullOrWhiteSpace(road))
            .Select(road => road!.Trim()).Distinct(StringComparer.Ordinal));
    }

    // A multi-leg KHCS file uses this notation to distinguish two legs with the same bearing.
    private static bool IsDuplicateDirectionLabel(string name) =>
        name.Length == 5 && name[0] == '(' && name[2] == ')' && name[4] == '향' &&
        "동서남북".Contains(name[1]) && "동서남북".Contains(name[3]);

    private static SheetCell Status(string value) => new((object)value)
        { FitText = true, BlankInExcel = value is NotApplicable or NotCalculated or "차로군 참조" };
    private static SheetCell Metric(double? value, bool applies, string format = "0.0", bool blankZero = false, ResultMeasure? measure = null) =>
        value.HasValue || applies ? N(value, format, blankZero, measure) : Status(NotApplicable);

    private static SheetCell N(double? value, string format = "0.0", bool blankZero = false, ResultMeasure? measure = null) => value switch
    {
        double n when double.IsFinite(n) && measure is { } rule =>
            new SheetCell(n, Format: format) { BlankInExcel = blankZero && n == 0 }.AsResult(rule),
        double n when double.IsFinite(n) =>
            new SheetCell(Math.Round(n, format == "0" ? 0 : format.Length - 2, MidpointRounding.AwayFromZero), Format: format)
                { BlankInExcel = blankZero && n == 0 },
        double n when double.IsPositiveInfinity(n) => Status("처리 불가"),
        _ => Status(NotCalculated),
    };

    private sealed record Movement(SignalTurn Turn, string Code, SignalThroughRoutes Route = SignalThroughRoutes.None)
    {
        internal bool MatchesThrough(SignalLaneGroup group) => Route != SignalThroughRoutes.None
            ? group.ThroughRoutes == Route : group.ThroughRoutes is not (SignalThroughRoutes.Left or SignalThroughRoutes.Right);
    }
    private sealed record Measures(double? Green = null, double? Cycle = null, double? Demand = null,
        double? Potential = null, double? Capacity = null, double? Uniform = null, double? Delay = null,
        double? Progression = null, double? Incremental = null, double? Queue = null, double? Flow = null,
        bool NominalOnly = false);

    private sealed record Lane(int Number, SignalLane? Input, SignalLaneDemand? Allocation, SignalLaneGroup? Group)
    {
        // The one-lane left/right calculation uses a through movement with zero demand internally.
        internal SignalTurn Turns => Input?.Turns == (SignalTurn.Left | SignalTurn.Right)
            ? Input.Turns : Allocation?.Turns ?? Input?.Turns ?? SignalTurn.None;
        internal SignalTurn ConfiguredSharedLeftThrough =>
            Input?.Turns == (SignalTurn.Left | SignalTurn.Through) ? Input.Turns : Turns;
        internal string Label => Allocation?.Auxiliary == true ? "부가차로" : $"{Number}차로";
        internal SignalLaneGroup? Supply => Group?.SupplyRows is { } components
            ? components.Where(g => g.Lanes.Contains(Number)).Take(2).ToArray() is [var only] ? only : null
            : Group;
    }

    private sealed class Approach
    {
        private readonly double cycle;
        private readonly bool multiLeg;

        internal Approach(SignalApproach input, SignalApproachResult result, double cycle, bool multiLeg)
        {
            Input = input;
            Result = result;
            this.cycle = cycle;
            this.multiLeg = multiLeg;
            var allocations = result.LaneAllocation ?? [];
            var numbers = Enumerable.Range(1, input.Lanes.Count).Concat(allocations.Select(l => l.Lane))
                .Concat(result.Groups.SelectMany(g => g.Lanes)).Distinct().Order().ToArray();
            Lanes = numbers.Select(number => new Lane(number,
                number >= 1 && number <= input.Lanes.Count ? input.Lanes[number - 1] : null,
                allocations.FirstOrDefault(l => l.Lane == number),
                Unique(result.Groups.Where(g => g.Lanes.Contains(number))))).ToArray();
        }

        internal SignalApproach Input { get; }
        internal SignalApproachResult Result { get; }
        internal Lane[] Lanes { get; }
        internal bool HasBypass => Input.RightTiming is { StorageMetres: > 0 } ||
            Result.Groups.SelectMany(g => g.RightTurn?.Movements ?? []).Any(m => m.Name == "도류화 녹색 우회전");
        internal int ConfiguredLaneCount => Input.Lanes.Count + (HasPhysicalAuxiliaryLane ? 1 : 0);
        private bool HasPhysicalAuxiliaryLane => Input.RightTiming?.Geometry is { AuxiliaryMetres: > 0 } &&
            Input.Lanes.LastOrDefault()?.Turns == (SignalTurn.Through | SignalTurn.Right);

        internal SignalTurn ConfiguredMarking(int number, bool adjusted)
        {
            if (number > Input.Lanes.Count) return SignalTurn.Right;
            var turns = Input.Lanes[number - 1].Turns;
            return !adjusted && HasPhysicalAuxiliaryLane && number == Input.Lanes.Count
                ? turns & ~SignalTurn.Right : turns;
        }
        internal string Name => SignalAnalysis.DirectionName(Input.Direction) is "접근로" && !string.IsNullOrWhiteSpace(Result.Name)
            ? Result.Name : SignalAnalysis.DirectionName(Input.Direction);

        internal string Channelization
        {
            get
            {
                if (Input.RightTiming?.Geometry is not { } geometry) return "없음";
                var island = geometry.IslandMetres > 0 && Input.Lanes.Any(lane =>
                    lane.Turns == (SignalTurn.Through | SignalTurn.Right))
                    ? $"교통섬 {N(geometry.IslandMetres).Text}m" : "";
                if (HasPhysicalAuxiliaryLane)
                    return $"{island}\n우회전부가차로 {N(geometry.AuxiliaryMetres, "0").Text}m";
                return island.Length > 0 ? island : "없음";
            }
        }

        internal SheetCell Storage
        {
            get
            {
                if (Input.RightTiming is not { StorageMetres: > 0 } timing) return "없음";
                var value = $"{N(SignalAnalysis.RightTurnStorageVehicles(timing.StorageMetres)).Text} 승용차";
                if (timing.Geometry is not { } geometry) return value;
                var formula = geometry.AuxiliaryMetres >= geometry.IslandMetres ? "S_{SR}^{TH}" : "S_{SR}^{T}";
                var prefix = HasPhysicalAuxiliaryLane && geometry.IslandMetres <= 0 ? "\n" : "";
                return new SheetCell(SheetFormula.WithScripts($"{prefix}{formula}={value}"));
            }
        }

        internal bool HasMovement(Movement movement)
        {
            if (movement.Route != SignalThroughRoutes.None)
                return SupplyRows.Any(movement.MatchesThrough);
            if (movement.Code == "RTOG-") return HasBypass && !Input.ProhibitRightOnRed && !Input.DedicatedRightSignal;
            if (movement.Code is "RTOR1" or "RTOG" && SupplyRows
                .SelectMany(group => group.RightTurn?.Movements ?? []).Where(move => move.Turn == SignalTurn.Right)
                .ToArray() is [{ Name: "후행 적색 우회전" }]) return false;
            if (movement.Code == "LTPM") return Input.PermissiveLeft || Input.CombinedLeft;
            if (movement.Code == "LTOG" && Input.PermissiveLeft && !Input.CombinedLeft) return false;
            if (movement.Code.StartsWith("RTOR", StringComparison.Ordinal))
                return !Input.ProhibitRightOnRed && !Input.DedicatedRightSignal &&
                    (Input.Right.Total > 0 || Lanes.Any(l => l.Turns.HasFlag(SignalTurn.Right)));
            return Input.Volume(movement.Turn).Total > 0 || Lanes.Any(l => l.Turns.HasFlag(movement.Turn));
        }

        internal bool Assigned(Lane lane, Movement movement) =>
            lane.Turns.HasFlag(movement.Turn) && HasMovement(movement) &&
            (movement.Turn != SignalTurn.Through || !multiLeg ||
                SupplyRows.Any(group => group.Lanes.Contains(lane.Number) && movement.MatchesThrough(group))) &&
            (movement.Code != "RTOG-" || lane.Number == Input.Lanes.Count || lane.Allocation?.Auxiliary == true);

        internal bool HasTurn(SignalTurn turn) => Lanes.Any(lane => lane.Turns.HasFlag(turn)) || Input.Volume(turn).Total > 0;

        internal double? LaneWidth(Lane lane) => lane.Input?.Width ?? (lane.Allocation?.Auxiliary == true
            ? Input.RightTiming?.Geometry?.AuxiliaryLaneWidth ?? Input.Lanes.LastOrDefault()?.Width : null);

        internal double QueuePerLane(SignalLaneGroup group) =>
            group.Lanes.Length == 0 ? 0 : Lanes.Where(l => group.Lanes.Contains(l.Number)).Sum(l =>
                l.Input?.Queue ?? (l.Allocation?.Auxiliary == true ? Input.RightTiming?.Geometry?.AuxiliaryInitialQueue ?? 0 : 0)) /
                group.Lanes.Length;

        internal double DemandTotal(SignalTurn turn)
        {
            if (turn == SignalTurn.Through && multiLeg && Direction(turn)?.Demand is double demand)
                return demand;
            return Input.Volume(turn).Equivalent(Input.Phf);
        }

        internal SignalTurn AnalyzedLaneTurns(Lane lane) =>
            lane.Turns == (SignalTurn.Left | SignalTurn.Through) &&
            lane.Allocation is { Left: > 0, Through: 0 } &&
            Result.ReportDelayGroups?.Any(group => group.Turns == SignalTurn.Left &&
                group.Lanes is [var member] && member == lane.Number) == true ? SignalTurn.Left : lane.Turns;

        internal double? AllocatedDemand(Lane lane, SignalTurn turn)
        {
            if (!lane.Turns.HasFlag(turn)) return null;
            if (lane.Allocation is { } allocation)
                return turn switch
                {
                    SignalTurn.Left => allocation.Left, SignalTurn.Through => allocation.Through,
                    SignalTurn.Right => allocation.Right, _ => SingleLaneDemand(),
                };
            if (turn == SignalTurn.Left && ExclusiveProtectedLeftLane(lane) is { } left) return left.Demand;
            if (turn == SignalTurn.Through)
            {
                if (lane.Supply is { Turns: SignalTurn.Through, Lanes.Length: 1 } through) return through.Demand;
                return ExclusiveThroughLane(lane)?.Demand ?? SingleLaneDemand();
            }
            return SingleLaneDemand();

            double? SingleLaneDemand() => Lanes.Count(l => l.Turns.HasFlag(turn)) == 1
                ? Direction(turn)?.Demand ?? Input.Volume(turn).Equivalent(Input.Phf) : null;
        }

        internal Measures? ApproachMovement(Movement movement)
        {
            var measures = Combine(SupplyRows.Select(g => GroupMovement(g, movement)), countSingleSupply: true);
            return measures ?? (movement.Code == "RTOG-"
                ? Combine(Lanes.Select(lane => NominalBypass(lane)), countSingleSupply: true) : null);
        }

        private IEnumerable<SignalLaneGroup> SupplyRows => Result.Groups.SelectMany(g => g.SupplyRows ?? [g]);

        internal Measures? LaneMovement(Lane lane, Movement movement)
        {
            if (!Assigned(lane, movement)) return null;
            if (movement.Code == "THOG" && PermissiveSharedLeftThroughLane(lane) is { } leftThrough) return leftThrough;
            if (movement.Code == "THOG" && SharedThroughLane(lane) is { } shared) return shared;
            if (movement.Code == "THOG" && ExclusiveThroughLane(lane) is { } through) return through;
            if (movement.Code == "LTOG" && ExclusiveProtectedLeftLane(lane) is { } left) return left;
            if (Result.ReportDelayGroups is not null && movement.Turn is SignalTurn.Left or SignalTurn.Right)
            {
                // The pooled delay group overlaps the movement supply rows. The single-lane
                // left/right supply remains uniquely assigned even where the lane serves straight traffic.
                var supply = Unique(SupplyRows.Where(group => group.Turns == movement.Turn && group.Lanes is [var number] && number == lane.Number));
                if (supply is not null) return GroupMovement(supply, movement);
            }
            if (lane.Supply is { } group)
            {
                var data = GroupMovement(group, movement);
                if (group.Lanes.Length == 1) return data ?? (movement.Code == "RTOG-" ? NominalBypass(lane) : null);
                // The lane allocation is resolved even when supply and delay are only available for the group.
                if (movement.Code is "THOG" || movement.Code == "LTOG" && !Input.CombinedLeft)
                    return new(Demand: AllocatedDemand(lane, movement.Turn));
            }
            return null;
        }

        // The auxiliary lane beside the shared through/right lane has a nominal green supply
        // even when no arrivals are diverted to it. Its demand is zero; it has no separate operating result.
        private Measures? NominalBypass(Lane lane)
        {
            if (!HasPhysicalAuxiliaryLane || Input.DedicatedRightSignal || Input.ProhibitRightOnRed ||
                lane.Number != Input.Lanes.Count || lane.Supply is not { } group ||
                GroupMovement(group, new(SignalTurn.Right, "RTOG"))?.Green is not double green ||
                Input.RightTiming?.Geometry is not { } geometry || lane.Input is not { } markedLane || cycle <= 0) return null;
            var width = geometry.AuxiliaryLaneWidth ?? markedLane.Width;
            var saturation = SignalAnalysis.ThroughLaneBaseSaturation(width, Input.Grade) / 1.2;
            return new(green, green, Demand: 0, Potential: saturation * green / cycle, Flow: saturation, NominalOnly: true);
        }

        internal double? Equivalent(Lane lane, Movement movement)
        {
            if (!Assigned(lane, movement)) return null;
            if (movement.Turn == SignalTurn.Through) return 1;
            if (movement.Code is "LTOG" && lane.Input is not null)
                return SignalAnalysis.LeftTurnEquivalent(Input, lane.Number);
            if (movement.Code == "LTPM" && lane.Input is { } left && LaneMovement(lane, movement)?.Flow is double leftFlow && leftFlow > 0)
                return SignalAnalysis.ThroughLaneBaseSaturation(left.Width, Input.Grade) / leftFlow;
            if (movement.Turn == SignalTurn.Right && lane.Input is { } input && LaneMovement(lane, movement)?.Flow is double flow && flow > 0)
            {
                var width = movement.Code == "RTOG-" ? Input.RightTiming?.Geometry?.AuxiliaryLaneWidth ?? input.Width : input.Width;
                return SignalAnalysis.ThroughLaneBaseSaturation(width, Input.Grade) / flow;
            }
            return null;
        }

        internal double? MovementSaturation(Lane lane, Movement movement)
        {
            var measured = LaneMovement(lane, movement);
            if (measured?.Flow is double flow) return flow;
            if (measured is { Green: > 0, Potential: { } potential } && (movement.Turn == SignalTurn.Through || movement.Code == "LTOG"))
            {
                // The reported movement capacity of a shared lane is only a share of the lane's supply.
                if (movement.Code == "LTOG" && lane.Input is { } shared &&
                    (lane.Supply?.Turns == (SignalTurn.Left | SignalTurn.Through) ||
                     shared.Turns == (SignalTurn.Left | SignalTurn.Right)) &&
                    Equivalent(lane, movement) is > 0 and var equivalent)
                    return SignalAnalysis.ThroughLaneBaseSaturation(shared.Width, Input.Grade) / equivalent;
                if (lane.Supply?.Turns == movement.Turn) return potential * cycle / measured.Green.Value;
            }
            return movement.Code is "THOG" && Assigned(lane, movement) && lane.Input is { } input
                ? SignalAnalysis.ThroughLaneBaseSaturation(input.Width, Input.Grade) : null;
        }

        internal Measures? LaneDirection(Lane lane, SignalTurn turn)
        {
            if (turn == SignalTurn.Through && PermissiveSharedLeftThroughLane(lane) is { } leftThrough) return leftThrough;
            if (turn == SignalTurn.Through && SharedThroughLane(lane) is { } shared) return shared;
            if (turn == SignalTurn.Through && ExclusiveThroughLane(lane) is { } through) return through;
            if (turn == SignalTurn.Left && ExclusiveProtectedLeftLane(lane) is { } left) return left;
            if (Result.ReportDelayGroups is not null && turn is SignalTurn.Left or SignalTurn.Right &&
                Unique(SupplyRows.Where(group => group.Turns == turn && group.Lanes is [var number] && number == lane.Number)) is { } supply)
                return GroupDirection(supply, turn);
            if (lane.Supply is not { Lanes.Length: 1 } group) return null;
            return GroupDirection(group, turn);
        }

        private Measures? PermissiveSharedLeftThroughLane(Lane lane)
        {
            if (!Input.PermissiveLeft || Input.CombinedLeft || Input.Lanes.Count != 2 ||
                lane.Number != 1 || lane.Turns != (SignalTurn.Left | SignalTurn.Through) ||
                lane.Allocation is not { } allocation || Result.ReportDelayGroups is null ||
                Result.ReportSharedThrough is not { } rightThrough ||
                Unique(Result.Groups.Where(group => group.Turns == SignalTurn.Through &&
                    group.Lanes is [1, 2])) is not { } through) return null;

            // In this two-lane layout the only other straight supply is the recorded
            // share of the straight/right lane. Recover the first lane's share from the group.
            var capacity = through.Capacity - rightThrough.Capacity;
            if (capacity <= 0 || Math.Abs(through.Demand - rightThrough.Demand - allocation.Through) > 1e-8)
                return null;
            var demand = allocation.Through;
            var uniform = demand > 0
                ? (through.UniformDelay * through.Demand - rightThrough.UniformDelay * rightThrough.Demand) / demand
                : (double?)null;
            return new(through.Green, cycle, demand > 0 ? demand : null, capacity, capacity, uniform);
        }

        private Measures? SharedThroughLane(Lane lane)
        {
            if (lane.Number != Input.Lanes.Count || lane.Input is not { Turns: SignalTurn.Through | SignalTurn.Right } rightLane ||
                Result.ReportSharedThrough is not { } straight) return null;
            return new(straight.EffectiveGreen, straight.AnalysisWindow ?? cycle, straight.Demand,
                straight.PotentialCapacity ?? straight.Capacity, straight.Capacity, straight.UniformDelay, straight.AccessDelay,
                Flow: straight.NominalSaturationFlow ?? SignalAnalysis.ThroughLaneBaseSaturation(rightLane.Width, Input.Grade));
        }

        // A protected left group without separate supply rows uses the same green and
        // demand-to-capacity ratio on every lane. Verify that its supply matches the lane factors.
        private Measures? ExclusiveProtectedLeftLane(Lane lane)
        {
            if (Input.PermissiveLeft || Input.CombinedLeft ||
                lane.Supply is not { Turns: SignalTurn.Left, Lanes.Length: > 1, SaturationFlow: > 0 } group ||
                lane.Turns != SignalTurn.Left || lane.Input is null) return null;
            var peers = Lanes.Where(item => group.Lanes.Contains(item.Number)).ToArray();
            if (peers.Length != group.Lanes.Length ||
                peers.Any(item => item.Turns != SignalTurn.Left || item.Input is null)) return null;
            double Flow(Lane item) => SignalAnalysis.ThroughLaneBaseSaturation(item.Input!.Width, Input.Grade) /
                SignalAnalysis.LeftTurnEquivalent(Input, item.Number);
            if (Math.Abs(peers.Sum(Flow) - group.SaturationFlow) > 1e-8) return null;
            var flow = Flow(lane);
            var share = flow / group.SaturationFlow;
            var capacity = group.Capacity * share;
            var demand = lane.Allocation?.Left ?? group.Demand * share;
            return new(group.Green, cycle, demand, capacity, capacity,
                Math.Abs(demand - group.Demand * share) < 1e-8 ? group.UniformDelay : null, Flow: flow);
        }

        private Measures? ExclusiveThroughLane(Lane lane)
        {
            if (lane.Supply is not { Turns: SignalTurn.Through, Lanes.Length: > 1, ThroughRoutes: SignalThroughRoutes.None,
                RightTurn: null, SaturationFlow: > 0 } group || lane.Turns != SignalTurn.Through || lane.Input is not { } input) return null;
            var peers = Lanes.Where(l => group.Lanes.Contains(l.Number)).ToArray();
            if (peers.Length != group.Lanes.Length || peers.Any(l => l.Turns != SignalTurn.Through || l.Input is null)) return null;
            double Flow(SignalLane value) => SignalAnalysis.ThroughLaneBaseSaturation(value.Width, Input.Grade);
            if (Math.Abs(peers.Sum(l => Flow(l.Input!)) - group.SaturationFlow) > 1e-8) return null;
            var share = Flow(input) / group.SaturationFlow;
            var demand = lane.Allocation?.Through ?? group.Demand * share;
            var capacity = group.Capacity * share;
            return new(group.Green, cycle, demand, capacity, capacity,
                Math.Abs(demand - group.Demand * share) < 1e-8 ? group.UniformDelay : null);
        }

        internal Measures? Direction(SignalTurn turn)
        {
            var measures = Combine(SupplyRows.Select(g => GroupDirection(g, turn)));
            var result = Result.Directions?.FirstOrDefault(d => d.Turn == turn);
            if (measures is null && result is null && !HasTurn(turn)) return null;
            return (measures ?? new()) with
            {
                Demand = result?.Demand ?? measures?.Demand,
                Capacity = result?.Capacity ?? measures?.Capacity,
                Delay = result?.Delay ?? measures?.Delay,
                Uniform = measures?.Uniform ?? SignalAnalysis.ReadMovementDetails(Result, turn).UniformDelay,
                Progression = result?.ProgressionFactor ?? measures?.Progression,
            };
        }

        private Measures? GroupDirection(SignalLaneGroup group, SignalTurn turn)
        {
            if (!group.Turns.HasFlag(turn)) return null;
            if (group.DirectionComponents?.FirstOrDefault(m => m.Turn == turn) is { } detail)
                return new(group.Green, cycle, detail.Demand, Capacity: detail.Capacity, Uniform: detail.UniformDelay,
                    Delay: detail.Delay, Progression: detail.ProgressionFactor, Incremental: detail.IncrementalDelay, Queue: detail.QueueDelay);
            var right = group.RightTurn?.Movements.Where(m => m.Turn == turn).ToArray();
            if (group.Turns == turn)
            {
                var calculated = new Measures(group.Green, cycle, Demand: group.Demand, Capacity: group.Capacity,
                    Uniform: group.UniformDelay, Delay: group.Delay, Progression: group.ProgressionFactor,
                    Incremental: group.IncrementalDelay, Queue: group.QueueDelay);
                return calculated;
            }
            if (right is { Length: > 0 })
            {
                var movement = Combine(right.Select(m => new Measures(m.EffectiveGreen, Demand: m.Demand, Capacity: m.Capacity,
                    Uniform: m.UniformDelay, Delay: m.AccessDelay)));
                // The direction rows report the common group terms for a single shared
                // lane. Its operating delay still uses each movement's own signal windows.
                var sharedLeftRight = group.Lanes is [1] && Input.Lanes is [var only] &&
                    only.Turns.HasFlag(SignalTurn.Left | SignalTurn.Right);
                var sharedThroughRight = group.Lanes is [_] && group.Turns == (SignalTurn.Through | SignalTurn.Right);
                return movement is { Demand: > 0 } && (sharedLeftRight || sharedThroughRight)
                    ? movement with { Incremental = group.IncrementalDelay, Queue = group.QueueDelay }
                    : movement;
            }
            // Tables 8-37 to 8-39 use a common green and common delay for a
            // protected left/through lane. Section 2.7.3 distributes its capacity
            // by movement demand. Use the existing group result when both demands
            // belong solely to this lane.
            if (group.Turns == (SignalTurn.Left | SignalTurn.Through) &&
                group.Lanes is [var member] && !Input.PermissiveLeft && !Input.CombinedLeft &&
                Lanes.All(lane => lane.Number == member || (lane.Turns & group.Turns) == SignalTurn.None))
            {
                var leftDemand = Input.Left.Equivalent(Input.Phf);
                var throughDemand = Input.Through.Equivalent(Input.Phf);
                if (group.Demand > 0 && Math.Abs(leftDemand + throughDemand - group.Demand) < 1e-8)
                {
                    var demand = turn == SignalTurn.Left ? leftDemand : throughDemand;
                    return new(group.Green, cycle, demand, Capacity: group.Capacity * demand / group.Demand,
                        Uniform: group.UniformDelay, Delay: group.Delay, Progression: group.ProgressionFactor,
                        Incremental: group.IncrementalDelay, Queue: group.QueueDelay);
                }
            }

            if (group.SharedUTurn is { } shared && turn is SignalTurn.Left or SignalTurn.UTurn)
            {
                var value = turn == SignalTurn.Left ? shared.Left : shared.UTurn;
                return new(Demand: value.Demand, Capacity: value.Capacity, Delay: value.Delay,
                    Progression: value.ProgressionFactor);
            }
            return null;
        }

        private Measures? GroupMovement(SignalLaneGroup group, Movement movement)
        {
            if (!group.Turns.HasFlag(movement.Turn) ||
                (movement.Turn == SignalTurn.Through && !movement.MatchesThrough(group)) || !HasMovement(movement)) return null;
            if (movement.Code == "UT")
            {
                var windows = (group.UTurnMovements ?? []).Where(m => m.Turn == SignalTurn.UTurn).ToArray();
                var measures = Combine(windows.Select(m => new Measures(m.EffectiveGreen, m.AnalysisCycle, m.Demand, m.Capacity,
                    m.Capacity, m.UniformDelay, m.ControlDelay)), countSingleSupply: true);
                return group.SharedUTurn is not { } shared ? measures : (measures ?? new()) with
                {
                    Green = windows.Length > 0 ? windows.Sum(window => window.EffectiveGreen) : null,
                    Demand = shared.UTurn.Demand,
                    Capacity = shared.UTurn.Capacity,
                    Delay = shared.UTurn.Delay,
                };
            }
            if (movement.Turn == SignalTurn.Left && Result.PermissiveLeft is { } left)
            {
                if (left.Combined is { } combined)
                {
                    var m = movement.Code == "LTPM" ? combined.Permissive : combined.Protected;
                    return new(m.EffectiveGreen, m.AnalysisCycle, m.Demand, m.Capacity, m.Capacity, m.UniformDelay,
                        m.ControlDelay, Incremental: m.IncrementalDelay, Queue: m.QueueDelay,
                        Flow: movement.Code == "LTPM" && group.Lanes.Length == 1 ? left.SaturationFlow : null);
                }
                if (movement.Code == "LTPM")
                    return new(left.EffectiveGreen, cycle, Demand: group.Turns == SignalTurn.Left ? group.Demand : null,
                        Potential: left.Capacity, Capacity: left.Capacity,
                        Uniform: group.Turns == SignalTurn.Left ? group.UniformDelay : null,
                        Flow: group.Lanes.Length == 1 ? left.SaturationFlow : null);
            }
            if (movement.Code == "LTPM") return null;
            var rightRows = group.RightTurn?.Movements.Where(m => m.Turn == movement.Turn && movement.Code switch
            {
                "RTOR1" => m.Name.StartsWith("선행 적색", StringComparison.Ordinal),
                "RTOR2" => m.Name.StartsWith("후행 적색", StringComparison.Ordinal),
                "RTOG-" => m.Name == "도류화 녹색 우회전",
                "RTOG" => m.Name.Contains("녹색", StringComparison.Ordinal) && m.Name != "도류화 녹색 우회전",
                _ => true,
            }).ToArray();
            if (rightRows is { Length: > 0 })
            {
                double? AnalysisCycle(SignalRightMovement m) => m.AnalysisWindow ??
                    (group.RightTurn!.Dedicated || movement.Turn != SignalTurn.Right ? cycle
                        : movement.Code is "RTOR1" or "RTOG" or "RTOG-" ? m.EffectiveGreen : null);
                // When red turns are prohibited, an exclusive right-turn lane uses its full green supply.
                var exclusiveGreenOnly = movement.Code == "RTOG" && group.Turns == SignalTurn.Right &&
                    group.RightTurn!.GreenOnly && rightRows.Length == 1;
                var allocatedSharedLeftOnly = movement.Code == "LTOG" && rightRows.Length == 1 &&
                    Input.Lanes is [{ Turns: SignalTurn.Left | SignalTurn.Right }];
                return Combine(rightRows.Select(m => new Measures(m.EffectiveGreen, AnalysisCycle(m), m.Demand,
                    m.PotentialCapacity ?? (exclusiveGreenOnly || allocatedSharedLeftOnly ? m.Capacity : null), m.Capacity, m.UniformDelay, m.AccessDelay,
                    Flow: m.NominalSaturationFlow ?? (exclusiveGreenOnly ? group.SaturationFlow : null))),
                    countSingleSupply: true);
            }
            if (movement.Code.StartsWith("RTOR", StringComparison.Ordinal) ||
                movement.Code == "RTOG-" || movement.Code == "RTOG" && group.RightTurn is not null) return null;
            var direction = GroupDirection(group, movement.Turn);
            if (direction is null) return null;
            if (group.Turns == movement.Turn) return direction with { Potential = group.Capacity };
            // For the allocated protected left/through lane, there is no second supply restriction:
            // its directional share of the shared capacity is the resulting potential supply.
            return group.Turns == (SignalTurn.Left | SignalTurn.Through)
                ? direction with { Potential = direction.Capacity } : direction;
        }

        private static SignalLaneGroup? Unique(IEnumerable<SignalLaneGroup> groups)
        {
            var firstTwo = groups.Take(2).ToArray();
            return firstTwo.Length == 1 ? firstTwo[0] : null;
        }
    }

    private static Measures? Combine(IEnumerable<Measures?> values, bool countSingleSupply = false)
    {
        var items = values.OfType<Measures>().ToArray();
        if (items.Length <= 1) return items.FirstOrDefault();
        double? Sum(Func<Measures, double?> read) => items.All(item => read(item).HasValue)
            ? items.Sum(item => read(item)!.Value) : null;
        double? Common(Func<Measures, double?> read) => items.All(item => read(item) == read(items[0])) ? read(items[0]) : null;
        double? Weighted(Func<Measures, double?> read)
        {
            var used = items.Where(item => item.Demand is > 0).ToArray();
            return used.Length > 0 && used.All(item => read(item).HasValue)
                ? used.Sum(item => item.Demand!.Value * read(item)!.Value) / used.Sum(item => item.Demand!.Value)
                : Common(read);
        }
        return new(Common(m => m.Green), Common(m => m.Cycle),
            countSingleSupply ? null : Sum(m => m.Demand), countSingleSupply ? null : Sum(m => m.Potential),
            countSingleSupply ? null : Sum(m => m.Capacity), Weighted(m => m.Uniform), Weighted(m => m.Delay),
            Weighted(m => m.Progression), Weighted(m => m.Incremental), Weighted(m => m.Queue),
            countSingleSupply ? null : Sum(m => m.Flow));
    }
}
