using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private Control BuildTraffic()
    {
        Column(traffic, "접근로", true);
        foreach (var title in new[] { "접근로 도로명", "좌 승용차", "좌 화물차", "직 승용차", "직 화물차",
            "PHF", "경사 (%)", "좌회전 반경 (m)", "좌회전 수용 차로 수", "상류 포화도", "녹색신호 도착률" }) Column(traffic, title);
        ComboColumn(traffic, "좌회전 운영", [ProtectedLeft, PermissiveLeft, CombinedLeft]);
        traffic.Columns[LeftModeColumn].DisplayIndex = 2;
        Column(traffic, "좌 버스");
        Column(traffic, "직 버스");
        traffic.Columns[LeftBusColumn].DisplayIndex = traffic.Columns[3].DisplayIndex + 1;
        traffic.Columns[ThroughBusColumn].DisplayIndex = traffic.Columns[5].DisplayIndex + 1;
        foreach (var direction in Directions)
        {
            var index = traffic.Rows.Add(SignalDrawingMap.DirectionLabel(direction));
            traffic[LeftModeColumn, index].Value = ProtectedLeft;
            traffic.Rows[index].Tag = direction;
        }
        Column(rightTraffic, "접근로", true);
        foreach (var title in new[] { "우회전 승용차", "우회전 화물차", "보행녹색 시작 (초)", "보행녹색 지속시간 (초)", "우회전 부가차로 (m)" }) Column(rightTraffic, title);
        ComboColumn(rightTraffic, "우회전 운영", [RedRight, RedRightWithoutCrosswalk, NoRedRight, DedicatedRight]);
        rightTraffic.Columns[RightModeColumn].DisplayIndex = 1;
        Column(rightTraffic, "우회전 버스");
        rightTraffic.Columns[RightBusColumn].DisplayIndex = rightTraffic.Columns[2].DisplayIndex + 1;
        Column(rightTraffic, "교통섬 대기공간 (m)");
        Column(rightTraffic, RightSignalGreenLabel);
        rightTraffic.Columns[KhcsRightGreenColumn].HeaderCell.ToolTipText =
            "KHCS 파일 교환용 값입니다. 공란이면 현시의 우회전 녹색을 사용합니다.";
        Column(rightTraffic, "부가차로 초기대기 (대)");
        rightTraffic.Columns[RightAuxiliaryQueueColumn].DisplayIndex = rightTraffic.Columns[5].DisplayIndex + 1;
        Column(rightTraffic, "부가차로 폭 (m)");
        rightTraffic.Columns[RightAuxiliaryWidthColumn].DisplayIndex = rightTraffic.Columns[5].DisplayIndex + 1;
        rightTraffic.Columns[RightAuxiliaryWidthColumn].HeaderCell.ToolTipText = "공란이면 바로 왼쪽 차로와 같은 폭을 적용합니다.";
        ComboColumn(rightTraffic, "우회전 도류화", [NotChannelized, Channelized]);
        rightTraffic.Columns[RightChannelizedColumn].HeaderCell.ToolTipText =
            "평면도에만 쓰입니다. 도류화이면 우회전 전용 회전로와 교통섬을 그립니다. 계산에는 영향이 없습니다.";
        Column(rightTraffic, "진출 가속차로 (m)");
        rightTraffic.Columns[ExitAccelerationColumn].HeaderCell.ToolTipText =
            "이 접근로 방향으로 나가는 차로의 가속차로 길이입니다. 평면도에만 쓰이며 계산에는 영향이 없습니다.";
        Column(rightTraffic, "감속차로 (m)");
        rightTraffic.Columns[DecelerationDrawingColumn].HeaderCell.ToolTipText =
            "우회전 전용차로 앞 감속차로 길이입니다. 평면도에만 쓰이며 계산에는 영향이 없습니다. 직·우 공용차로의 우회전 부가차로는 ‘우회전 부가차로 길이’에 입력합니다.";
        Column(rightTraffic, "횡단보도 길이 (m)");
        rightTraffic.Columns[CrosswalkColumn].HeaderCell.ToolTipText =
            "이 접근로 갈래를 가로지르는 횡단보도 길이입니다. 평면도에 횡단보도를 그리고, 보행신호 조사값이 없을 때 우회전 보행녹색(7초 + 길이/보행속도)을 정합니다.";
        foreach (var direction in Directions)
            rightTraffic.Rows.Add(SignalDrawingMap.DirectionLabel(direction), 0, 0, "", "", "", RedRight, 0, "", "", "", "", NotChannelized, "", "", "");
        Column(uTurnTraffic, "접근로", true);
        Column(uTurnTraffic, "유턴 승용차 (대/시)");
        Column(uTurnTraffic, "유턴 화물차 (대/시)");
        ComboColumn(uTurnTraffic, "유턴 허용 신호", [UTurnLeftGreen, UTurnPedestrianGreen, UTurnBothGreens, UTurnDedicated]);
        uTurnTraffic.Columns[UTurnModeColumn].DisplayIndex = 1;
        Column(uTurnTraffic, "보행녹색 시작 (초)");
        Column(uTurnTraffic, "보행녹색 지속시간 (초)");
        Column(uTurnTraffic, "유턴 허용구간 (m)");
        uTurnTraffic.Columns[UTurnZoneColumn].ToolTipText = "정지선에서 중앙선 점선 구간 끝까지의 거리";
        Column(uTurnTraffic, "유턴 부가차로 (m)");
        uTurnTraffic.Columns[UTurnAuxColumn].ToolTipText = "공용차로 왼쪽에 연결된 유턴 부가차로의 길이. 없으면 공란 또는 0";
        Column(uTurnTraffic, "유턴 버스 (대/시)");
        uTurnTraffic.Columns[UTurnBusColumn].DisplayIndex = uTurnTraffic.Columns[2].DisplayIndex + 1;
        foreach (var direction in Directions)
            uTurnTraffic.Rows.Add(SignalDrawingMap.DirectionLabel(direction), 0, 0, UTurnLeftGreen, "", "", "", "", 0);
        // The three tables hold the values; the direction tabs edit one approach at a time (SignalWindow.Directions.cs).
        var plan = new SignalPlanSketch(Geometry, storage: StorageForSketch, uTurnAuxiliary: UTurnAuxiliaryForSketch)
        {
            SelectedTrafficMovement = CardinalTrafficMovement,
        };
        ConfigureSketch(plan, editCrosswalk: false);
        return TrafficGuideView(plan, BuildTrafficDirections(), volumeMatrix);
    }

    // The junction as it stands, for 결합부. Null while a value is being typed or is wrong.
    internal SignalInput ReadForPair() => ReadInput();
    internal SignalInput? TryReadForPair()
    {
        try { return ReadInput(); }
        catch (Exception error) when (error is InvalidDataException or FacilityInputError or FormatException) { return null; }
    }

    private SignalInput ReadInput()
    {
        if (!(fiveLegTemplate is null ? volumeMatrix.FinishVolume() : fiveVolumeMatrix?.EndEdit() != false))
            throw new InvalidDataException("편집 중인 교통량을 확인하세요.");
        if (fiveLegTemplate is not null) return ReadFiveLegInput();
        foreach (var grid in new[] { lanes, traffic, phases, rightTraffic, uTurnTraffic }) grid.EndEdit();
        var approaches = new List<SignalApproach>();
        foreach (DataGridViewRow row in traffic.Rows)
        {
            var direction = (SignalDirection)row.Tag!;
            var approachLanes = lanes.Rows.Cast<DataGridViewRow>().Where(r => Equals(r.Tag, direction))
                .Select(r => new SignalLane(Turn(r, 2), Value(r, 3), Value(r, 4))
                {
                    ThroughQueue = Cell(r, ThroughQueueColumn).Length == 0 ? null : Value(r, ThroughQueueColumn),
                }).ToArray();
            if (approachLanes.Length == 0 && !emptyLegs.Contains(direction)) continue;
            var usesRight = approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.Right));
            var rightRow = rightTraffic.Rows[(int)direction];
            var right = new SignalVolume(Value(rightRow, 1), Value(rightRow, 2), Value(rightRow, RightBusColumn));
            var uTurnRow = uTurnTraffic.Rows[(int)direction];
            var uTurn = new SignalVolume(Value(uTurnRow, 1), Value(uTurnRow, 2), Value(uTurnRow, UTurnBusColumn));
            if (approachLanes.Length == 0 && right.IsEmpty() && uTurn.IsEmpty()) continue;
            var uTurnMode = Cell(uTurnRow, UTurnModeColumn);
            var sharedU = approachLanes.Any(l => l.Turns == (SignalTurn.UTurn | SignalTurn.Left));
            SignalRightTiming? timing = null;
            var dedicated = usesRight && UsesDedicatedRight(direction);
            var prohibitRightOnRed = usesRight && !dedicated && Cell(rightRow, RightModeColumn) == NoRedRight;
            var crosswalkSignalized = rightRow.Cells[CrosswalkColumn].Tag as bool?;
            var noPedestrianConflict = usesRight && !dedicated && !prohibitRightOnRed &&
                UsesNoPedestrianConflict(rightRow, five: false);
            var hasCrosswalk = !noPedestrianConflict && (Cell(rightRow, 3).Length > 0 || Cell(rightRow, 4).Length > 0);
            if (usesRight && !dedicated)
            {
                SignalRightGeometry? geometry = null;
                if (approachLanes.Any(l => l.Turns == (SignalTurn.Through | SignalTurn.Right)))
                {
                    var auxiliary = Cell(rightRow, 5).Length == 0 ? 0 : Value(rightRow, 5);
                    var island = Cell(rightRow, RightIslandColumn).Length == 0 ? 0 : Value(rightRow, RightIslandColumn);
                    var original = rightGeometries.GetValueOrDefault(direction);
                    if (auxiliary != 0 || island != 0)
                    {
                        var laneLength = original is not null && auxiliary == original.AuxiliaryMetres
                            ? original.AuxiliaryLaneMetres : auxiliary > 0 ? auxiliary : null;
                        var throughMarking = (laneLength.HasValue || island > 0) &&
                            (original?.ThroughMarking ?? laneLength.HasValue);
                        var auxiliaryQueue = laneLength.HasValue && Cell(rightRow, RightAuxiliaryQueueColumn).Length > 0
                            ? Value(rightRow, RightAuxiliaryQueueColumn) : 0;
                        double? auxiliaryWidth = laneLength.HasValue && Cell(rightRow, RightAuxiliaryWidthColumn).Length > 0
                            ? Value(rightRow, RightAuxiliaryWidthColumn) : null;
                        if (auxiliaryWidth is double width && Math.Abs(width - approachLanes[^1].Width) <= 1e-8)
                            auxiliaryWidth = null;
                        geometry = new(auxiliary, island, laneLength, throughMarking, auxiliaryQueue, auxiliaryWidth);
                    }
                }
                if (hasCrosswalk || geometry is not null || noPedestrianConflict)
                    timing = new(hasCrosswalk ? Value(rightRow, 3) : 0, hasCrosswalk ? Value(rightRow, 4) : 0,
                        geometry?.StorageMetres ?? 0, geometry) { NoPedestrianConflict = noPedestrianConflict };
            }
            approaches.Add(new()
            {
                Drawing = DrawingFor(direction),
                CrosswalkMetres = RightLength(direction, CrosswalkColumn), CrosswalkSignalized = crosswalkSignalized,
                SurveyedCrosswalkTiming = ReadSurveyedCrosswalk(rightRow),
                PedestrianPhasesUnassigned = PedestrianPhasesAreUnassigned(rightRow),
                Direction = direction, Name = Cell(row, 1), Lanes = approachLanes, Right = right, RightTiming = timing, DedicatedRightSignal = dedicated,
                ProhibitRightOnRed = prohibitRightOnRed,
                KhcsRightSignalGreen = dedicated && Cell(rightRow, KhcsRightGreenColumn).Length > 0 ? Value(rightRow, KhcsRightGreenColumn) : null,
                UnassignedInitialQueue = RemainingQueue(direction, approachLanes, timing?.Geometry?.AuxiliaryInitialQueue ?? 0),
                LegacyRightBusLane = legacyBusApproaches.Contains(direction),
                PermissiveLeft = LeftMode(direction) == PermissiveLeft && approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.Left)),
                CombinedLeft = LeftMode(direction) == CombinedLeft && approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.Left)),
                UTurn = uTurn,
                DedicatedUTurnSignal = approachLanes.Any(l => l.Turns == SignalTurn.UTurn) && uTurnMode == UTurnDedicated,
                UTurnTiming = approachLanes.Any(l => l.Turns.HasFlag(SignalTurn.UTurn)) && uTurnMode is UTurnPedestrianGreen or UTurnBothGreens
                    ? new(Value(uTurnRow, 4), Value(uTurnRow, 5), uTurnMode == UTurnBothGreens,
                        sharedU ? Value(uTurnRow, UTurnZoneColumn) : 0,
                        sharedU && Cell(uTurnRow, UTurnAuxColumn).Length > 0 ? Value(uTurnRow, UTurnAuxColumn) : 0)
                    : null,
                Left = new(Value(row, 2), Value(row, 3), Value(row, LeftBusColumn)),
                Through = new(Value(row, 4), Value(row, 5), Value(row, ThroughBusColumn)),
                Phf = Value(row, 6), Grade = Value(row, 7), LeftRadius = ReadLeftRadius(row, 8), OpposingLanes = ReadOpposingLanes(row, 9, sketch, direction, 2),
                AutomaticOpposingLanes = Cell(row, 9).Length == 0,
                UpstreamSaturation = Cell(row, 10).Length == 0 ? null : Value(row, 10),
                GreenArrival = Cell(row, 11).Length == 0 ? null : Value(row, 11),
            });
        }
        CheckPhaseTimes(ranges: false);
        var stages = phases.Rows.Cast<DataGridViewRow>().Select(row => new SignalStage
        {
            Green = Value(row, 1), Yellow = Value(row, 2), AllRed = Value(row, 3), MinimumGreen = Value(row, 4),
            RedDuringYellow = row.Tag is SignalStage { RedDuringYellow: { } red } && Value(row, 2) > 0
                ? red.Where(direction => approaches.Any(approach => approach.Direction == direction) &&
                    (PhaseTurn(row, 5 + (int)direction) & (SignalTurn.Left | SignalTurn.Through)) != SignalTurn.None).ToArray() : null,
            ImplicitCombinedLeft = row.Tag is SignalStage { ImplicitCombinedLeft: { } implicitLeft }
                ? implicitLeft.Where(direction => approaches.Any(approach => approach.Direction == direction && approach.CombinedLeft) &&
                    (PhaseTurn(row, 5 + (int)direction) & (SignalTurn.Left | SignalTurn.Through)) ==
                    (SignalTurn.Left | SignalTurn.Through)).ToArray() : null,
            HighlightedConditionalRights = ReadConditionalRights(row, approaches),
            PedestrianCrossings = ReadPhaseCrossings(row, false)?.Where(direction =>
                approaches.Any(approach => approach.Direction == direction &&
                    CrosswalkEnabled(rightTraffic[CrosswalkColumn, (int)direction]) && approach.CrosswalkSignalized != false)).ToArray(),
            Permissions = approaches.Select(a => new SignalPermission(a.Direction, PhaseTurn(row, 5 + (int)a.Direction)))
                .Where(p => p.Turns != SignalTurn.None).ToArray(),
        }).ToArray();
        return ReadBasic(approaches) with { Stages = stages };
    }

    private double? RemainingQueue(SignalDirection direction, IReadOnlyList<SignalLane> approachLanes, double auxiliaryQueue = 0) =>
        unassignedQueues.TryGetValue(direction, out var imported) &&
        Math.Abs(approachLanes.Sum(lane => lane.Queue) + auxiliaryQueue - imported) > 1e-9 ? imported : null;

    private static string QueueImportMessage(SignalInput input)
    {
        var totals = input.Approaches.Where(a => a.UnassignedInitialQueue.HasValue).Select(a =>
            $"{(string.IsNullOrWhiteSpace(a.Name) ? SignalDrawingMap.DirectionLabel(a.Direction) : a.Name)} {a.UnassignedInitialQueue:G}");
        var message = string.Join(" · ", totals);
        var comparisonNote = "";
        return message.Length == 0 ? "" :
            $"가져온 초기대기 합계 (승용차 환산 대수) · {message}\n편람 기준 분석은 차로별 초기대기의 합을 맞춰 주세요.{comparisonNote}";
    }
}
