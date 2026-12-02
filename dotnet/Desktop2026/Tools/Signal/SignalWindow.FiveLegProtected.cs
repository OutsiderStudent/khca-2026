using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private void RefreshFivePhaseDestinations()
    {
        fivePhaseDestinations.Clear();
        fiveBranchDestinations.Clear();
        if (fiveLegTemplate?.FiveLegGeometry is not { } original) return;
        var roads = fiveRoads.Rows.Cast<DataGridViewRow>().ToDictionary(LegId);
        SignalFileLeg[] legs;
        try { legs = ReadFiveLegs(original, roads); }
        catch (InvalidDataException) { return; }
        var geometry = original with { Legs = legs };
        foreach (var leg in legs)
            foreach (var move in geometry.GuideDestinations(leg.Id, 1))
            {
                var turn = move.Kind switch { "L" => SignalTurn.Left, "T" => SignalTurn.Through, "R" => SignalTurn.Right, _ => SignalTurn.None };
                var exit = SignalFiveLegGeometry.DirectionAt(move.ToClock);
                if (turn != SignalTurn.None) fivePhaseDestinations[(leg.Direction, turn)] = exit;
                if (move.Kind is "TL" or "TR")
                    fiveBranchDestinations[(leg.Direction, move.Kind == "TL" ? SignalThroughRoutes.Left : SignalThroughRoutes.Right)] = exit;
            }
    }

    private IReadOnlyDictionary<int, SignalTurn> FiveProtectedTurns(DataGridViewRow phase) =>
        phase.Tag is ValueTuple<int, SignalStage> key && fiveProtected.TryGetValue(key.Item1, out var turns)
            ? turns : new Dictionary<int, SignalTurn>();

    private DataGridViewRow? FivePhaseOwner(DataGridViewRow phase) =>
        fiveRoads.Rows.Cast<DataGridViewRow>().FirstOrDefault(road => Cell(road, 0) == Cell(phase, 1));

    private SignalTurn FivePhaseTurns(DataGridViewRow phase, DataGridViewRow road)
    {
        if (Cell(phase, 9) == FiveProtectedMode) return FiveProtectedTurns(phase).GetValueOrDefault(LegId(road));
        if (Cell(road, 0) != Cell(phase, 1) || FiveBranchOnly(phase) != SignalThroughRoutes.None) return SignalTurn.None;
        if (Cell(phase, 9) == FiveRightOnlyMode) return SignalTurn.Right;
        var right = Cell(phase, 9) == FiveMainWithRightMode || Cell(road, 11) == "우회전 전용신호" &&
            !fivePhases.Rows.Cast<DataGridViewRow>().Any(row => Cell(row, 1) == Cell(phase, 1) && Cell(row, 9) == FiveRightOnlyMode);
        return SignalTurn.Left | SignalTurn.Through | (right ? SignalTurn.Right : SignalTurn.None);
    }

    private static SignalTurn FiveMainLaneTurns(DataGridViewRow lane)
    {
        var turns = FiveLaneTurn(lane);
        return (lane.Cells[4].Value is true || lane.Cells[5].Value is true) && lane.Cells[6].Value is not true
            ? turns & ~SignalTurn.Through : turns;
    }

    private void DrawFivePhaseArrows(Graphics graphics, RectangleF box, DataGridViewRow phase)
    {
        var roads = fiveRoads.Rows.Cast<DataGridViewRow>().Where(road => FiveClock(road) >= 0).ToArray();
        var radius = Math.Min(box.Width, box.Height) / 2 - 3;
        if (radius < 2) return;
        var center = new PointF(box.X + box.Width / 2, box.Y + box.Height / 2);
        var highContrast = !DesktopTheme.CustomColors;
        using var roadPen = new Pen(highContrast ? SystemColors.WindowText : DesktopTheme.Divider, Math.Max(3, radius * .39f));
        foreach (var road in roads)
            graphics.DrawLine(roadPen, center, Anchor(FiveClock(road), radius, 0));
        using var arrow = new System.Drawing.Drawing2D.AdjustableArrowCap(2.6f, 3.1f);
        using var movementPen = new Pen(highContrast ? SystemColors.WindowText : ProtectedInk, Math.Max(1.2f, radius * .075f))
            { CustomEndCap = arrow };
        foreach (var road in roads.Where(road => road.Cells[19].Value is true))
        {
            var clock = FiveClock(road);
            var direction = SignalFiveLegGeometry.DirectionAt(clock);
            var turns = FivePhaseTurns(phase, road);
            var exits = new HashSet<SignalDirection>();
            foreach (var turn in new[] { SignalTurn.Through, SignalTurn.Left, SignalTurn.Right })
                if (turns.HasFlag(turn) && fiveLanes.Rows.Cast<DataGridViewRow>().Any(lane => Equals(lane.Tag, LegId(road)) && FiveMainLaneTurns(lane).HasFlag(turn)) &&
                    fivePhaseDestinations.TryGetValue((direction, turn), out var exit))
                    exits.Add(exit);
            foreach (var (_, exit) in FiveBranchGuidePaths(phase, direction)) exits.Add(exit);
            foreach (var exit in exits)
            {
                var destination = FiveSketchClock(exit);
                if (destination < 0) continue;
                graphics.DrawBezier(movementPen, Anchor(clock, radius, -radius * .13f), Anchor(clock, radius * .10f, -radius * .13f),
                    Anchor(destination, radius * .10f, radius * .13f), Anchor(destination, radius, radius * .13f));
            }
        }

        PointF Anchor(int clock, float distance, float lateral)
        {
            var heading = SignalDrawingMap.Outward(clock);
            return new PointF(center.X + heading.X * distance - heading.Y * lateral, center.Y + heading.Y * distance + heading.X * lateral);
        }
    }

    private void MoveFivePhase(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= fivePhases.Rows.Count || to >= fivePhases.Rows.Count || !fivePhases.EndEdit()) return;
        var row = fivePhases.Rows[from];
        loading = true;
        try
        {
            fivePhases.Rows.Remove(row);
            fivePhases.Rows.Insert(to, row);
            foreach (DataGridViewRow item in fivePhases.Rows) item.Cells[0].Value = item.Index + 1;
            fivePhases.CurrentCell = row.Cells[2];
        }
        finally { loading = false; }
        Changed();
    }

    private Control BuildFivePhaseMovements(out Action refresh)
    {
        var roads = fiveRoads.Rows.Cast<DataGridViewRow>().OrderBy(FiveClock).ToArray();
        var table = new TableLayoutPanel { ColumnCount = 4, Dock = DockStyle.Top, AutoSize = true };
        foreach (var width in new[] { 22f, 26f, 26f, 26f }) table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        string[] headers = ["접근로", "주 직진", "보호 좌회전", "전용 우회전"];
        for (var col = 0; col < headers.Length; col++)
        {
            var label = WrappedNote(headers[col]);
            if (col > 0) label.TextAlign = ContentAlignment.MiddleCenter;
            table.Controls.Add(label, col, 0);
        }
        var choices = new List<(DataGridViewRow Road, SignalTurn Turn, CheckBox Box)>();
        var labels = new List<Label>();
        var updating = false;
        int? selectedOrigin = null;
        var heading = Note("");
        heading.Dock = DockStyle.Top;
        var tools = Bar();
        var editLanes = Button(tools, "차로별 이동류", () => Guard(() => EditFiveLaneMovements(selectedOrigin ??
            (fivePhases.CurrentRow is { } row && FivePhaseOwner(row) is { } owner ? LegId(owner) : null))));
        for (var index = 0; index < roads.Length; index++)
        {
            var road = roads[index];
            var label = WrappedNote("");
            labels.Add(label);
            table.Controls.Add(label, 0, index + 1);
            var turns = new[] { SignalTurn.Through, SignalTurn.Left, SignalTurn.Right };
            for (var col = 0; col < turns.Length; col++)
            {
                var turn = turns[col];
                var box = new CheckBox { AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(3, 6, 3, 6) };
                choices.Add((road, turn, box));
                table.Controls.Add(box, col + 1, index + 1);
                box.CheckedChanged += (_, _) =>
                {
                    if (updating || !fivePhases.EndEdit() || fivePhases.CurrentRow is not { Tag: ValueTuple<int, SignalStage> key } phase) return;
                    var selected = choices.Where(choice => choice.Box.Checked && choice.Box.Enabled).GroupBy(choice => LegId(choice.Road))
                        .ToDictionary(group => group.Key, group => group.Aggregate(SignalTurn.None, (value, choice) => value | choice.Turn));
                    selectedOrigin = LegId(road);
                    fiveProtected[key.Item1] = selected;
                    phase.Cells[9].Value = FiveProtectedMode;
                    Changed();
                };
            }
        }
        var help = WrappedNote("녹색을 받는 이동을 선택하세요. 도면의 접근로를 누르면 차로별 이동류를 편집합니다. 직진(좌·우) 분기와 녹색 구간은 아래 표에서 설정합니다.");
        var editor = new RoundedGroupBox { Text = "선택 현시 이동류", Dock = DockStyle.Fill, Controls = { tools, table, help, heading } };
        fivePhaseSketch.Dock = DockStyle.Fill;
        fivePhaseSketch.ApproachSelected += direction => Guard(() =>
        {
            var road = roads.FirstOrDefault(item => FiveClock(item) == FiveSketchClock(direction) && item.Cells[19].Value is true);
            if (road is null) return;
            selectedOrigin = LegId(road);
            EditFiveLaneMovements(selectedOrigin);
        });
        fivePhaseSketch.Caption = "선택 현시 도면";
        fivePhaseSketch.AccessibleDescription = "접근로를 누르면 그 접근로의 차로별 이동류를 편집합니다.";
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 350, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty,
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(fivePhaseSketch, 0, 0);
        panel.Controls.Add(editor, 1, 0);

        void FitMovementPanel()
        {
            var height = Math.Max(DesktopTheme.Px(panel, 320),
                editor.DisplayRectangle.Top + editor.Padding.Bottom + heading.Height + help.Height + table.Height + tools.Height +
                editor.Margin.Vertical + DesktopTheme.Px(panel, 8));
            if (panel.Height != height) panel.Height = height;
        }
        foreach (var control in new Control[] { heading, help, table, tools })
            control.SizeChanged += (_, _) => FitMovementPanel();
        editor.SizeChanged += (_, _) => FitMovementPanel();
        FitMovementPanel();

        DataGridViewRow? previous = null;
        refresh = () =>
        {
            var phase = fivePhases.CurrentRow;
            if (previous != phase) selectedOrigin = null;
            previous = phase;
            var canEdit = phase is not null && FiveBranchOnly(phase) == SignalThroughRoutes.None;
            heading.Text = phase is null ? "현시를 선택하세요." : canEdit ? $"{phase.Index + 1}현시" : $"{phase.Index + 1}현시 · 직진 분기 전용";
            editLanes.Enabled = phase is not null;
            updating = true;
            try
            {
                for (var i = 0; i < roads.Length; i++)
                {
                    var text = Cell(roads[i], 2);
                    if (labels[i].Text != text) labels[i].Text = text;
                }
                foreach (var (road, turn, box) in choices)
                {
                    var column = turn == SignalTurn.Through ? 1 : turn == SignalTurn.Left ? 2 : 3;
                    box.AccessibleName = $"{Cell(road, 2)} {headers[column]}";
                    box.Enabled = canEdit && road.Cells[19].Value is true &&
                        (turn != SignalTurn.Right || Cell(road, 11) == "우회전 전용신호");
                    box.Checked = phase is not null && FivePhaseTurns(phase, road).HasFlag(turn);
                }
            }
            finally { updating = false; }
        };
        return panel;
    }
}
