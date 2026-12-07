using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private static readonly SignalTurn[] CardinalTrafficTurns =
        [SignalTurn.UTurn, SignalTurn.Left, SignalTurn.Through, SignalTurn.Right];
    private static readonly string[] FiveTrafficKinds = ["L", "T", "R", "TL", "TR"];

    private static Control TrafficGuideView(SignalPlanSketch plan, Control editor, params DataGridView[] grids)
    {
        plan.Dock = DockStyle.Fill;
        plan.TabStop = false;
        plan.Caption = "교통량 입력 방향";
        plan.AccessibleDescription = "교통량 입력칸을 선택하면 해당 이동류의 유도선이 표시됩니다.";
        foreach (var grid in grids)
        {
            grid.ShowCellToolTips = false;
            grid.CurrentCellChanged += (_, _) => plan.Invalidate();
            grid.Enter += (_, _) => plan.Invalidate();
            grid.Leave += (_, _) => plan.Invalidate();
        }
        var view = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8),
        };
        view.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
        view.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 69));
        view.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        view.Controls.Add(plan, 0, 0);
        view.Controls.Add(editor, 1, 0);
        return view;
    }

    private SignalPlanSketch.TrafficMovement? CardinalTrafficMovement() =>
        volumeMatrix.ContainsFocus && volumeMatrix.CurrentCell is { Visible: true, ReadOnly: false, Tag: null } cell &&
        TrafficTabDirection is { } direction && (cell.ColumnIndex != 0 || HasUTurnLane(direction))
            ? new(direction, CardinalTrafficTurns[cell.ColumnIndex]) : null;

    private SignalPlanSketch.TrafficMovement? FiveTrafficMovement(DataGridView matrix)
    {
        if (fiveOd.ContainsFocus && fiveOd.CurrentCell is { ColumnIndex: 3 or 4, ReadOnly: false, OwningRow.Tag: SignalFileMovement move })
            return Direction(move.From, 19) is { } origin && Direction(move.To, 20) is { } exit
                ? MakeMovement(move.From, origin, move.Kind, exit) : null;
        if (!matrix.ContainsFocus || matrix.CurrentCell is not { Visible: true, ReadOnly: false, Tag: null } cell ||
            FiveLegTab(fiveTrafficTabs) is not int id || Direction(id, 19) is not { } from) return null;

        var kind = FiveTrafficKinds[cell.ColumnIndex];
        var turn = Turn(kind);
        if (kind is "TL" or "TR")
        {
            var route = kind == "TL" ? SignalThroughRoutes.Left : SignalThroughRoutes.Right;
            return fiveBranchDestinations.TryGetValue((from, route), out var branch)
                ? MakeMovement(id, from, kind, branch) : null;
        }
        return fivePhaseDestinations.TryGetValue((from, turn), out var destination)
            ? new(from, turn, destination) : null;

        SignalPlanSketch.TrafficMovement MakeMovement(int legId, SignalDirection origin, string kind, SignalDirection exit)
        {
            int? entryLane = kind is "TL" or "TR"
                ? fiveLanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, legId))
                    .Select((row, index) => (row, index))
                    .Where(item => FiveLaneTurn(item.row) == SignalTurn.Through && item.row.Cells[kind == "TL" ? 4 : 5].Value is true)
                    .Select(item => (int?)item.index).FirstOrDefault()
                : null;
            return new(origin, Turn(kind), exit, entryLane);
        }

        SignalDirection? Direction(int legId, int permissionColumn) =>
            LegRow(fiveRoads, legId) is { } road && road.Cells[permissionColumn].Value is true && FiveClock(road) is >= 0 and var clock
                ? SignalFiveLegGeometry.DirectionAt(clock) : null;

        static SignalTurn Turn(string kind) => kind switch
        {
            "L" => SignalTurn.Left, "R" => SignalTurn.Right, _ => SignalTurn.Through,
        };
    }
}
