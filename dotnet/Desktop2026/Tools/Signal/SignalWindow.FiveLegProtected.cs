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

    private SignalTurn FiveExplicitPhaseTurns(DataGridViewRow phase, DataGridViewRow road)
    {
        if (Cell(phase, 9) == FiveProtectedMode) return FiveProtectedTurns(phase).GetValueOrDefault(LegId(road));
        if (Cell(road, 0) != Cell(phase, 1) || FiveBranchOnly(phase) != SignalThroughRoutes.None) return SignalTurn.None;
        return Cell(phase, 9) switch
        {
            FiveRightOnlyMode => SignalTurn.Right,
            FiveMainWithRightMode => SignalTurn.Left | SignalTurn.Through | SignalTurn.Right,
            _ => SignalTurn.Left | SignalTurn.Through,
        };
    }

    private SignalTurn FivePhaseTurns(DataGridViewRow phase, DataGridViewRow road)
    {
        var turns = FiveExplicitPhaseTurns(phase, road);
        return Cell(phase, 9) != FiveProtectedMode && turns.HasFlag(SignalTurn.Through) &&
            Cell(road, FiveRightModeColumn) == DedicatedRight &&
            !fivePhases.Rows.Cast<DataGridViewRow>().Any(row => Cell(row, 1) == Cell(phase, 1) && Cell(row, 9) == FiveRightOnlyMode)
            ? turns | SignalTurn.Right : turns;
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
        using var movementPen = new Pen(highContrast ? SystemColors.WindowText : ProtectedLine, Math.Max(1.2f, radius * .075f))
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
        var table = new TableLayoutPanel { ColumnCount = roads.Length + 1, RowCount = roads.Length + 1 };
        var viewport = new Panel { AutoScroll = true, Dock = DockStyle.Top, Controls = { table } };
        StyleMovementMatrix(table);
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopTheme.Px(table, 80)));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(table, 24)));
        table.Controls.Add(MovementHeading("진입 → 진출", row: true, column: true), 0, 0);
        var labels = new List<(DataGridViewRow Road, Label Label)>();
        var choices = new List<(DataGridViewRow Origin, DataGridViewRow Exit, FiveMovementTile Tile)>();
        var updating = false;
        int? selectedOrigin = null;
        var heading = Note("");
        heading.Dock = DockStyle.Top;
        var tools = Bar();
        var restriction = CreateRightRestrictionSwitch();
        var restrictionTips = new MotionToolTip();
        table.Disposed += (_, _) => restrictionTips.Dispose();
        var editLanes = Button(tools, "차로별 이동류", () => Guard(() => EditFiveLaneMovements(selectedOrigin ??
            (fivePhases.CurrentRow is { } row && FivePhaseOwner(row) is { } owner ? LegId(owner) : null))));
        var leftMode = new ToggleSwitch
        {
            Boxed = true, Text = "비보호 좌회전 설정", AutoSize = true, Enabled = false, Margin = new Padding(8, 0, 0, 0),
            AccessibleDescription = "5·6지 현시의 좌회전은 보호 이동으로 지정합니다.",
        };
        for (var index = 0; index < roads.Length; index++)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / roads.Length));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(table, 56)));
            var road = roads[index];
            var entry = MovementHeading("", row: true);
            var exit = MovementHeading("", column: true);
            labels.Add((road, entry));
            labels.Add((road, exit));
            table.Controls.Add(entry, 0, index + 1);
            table.Controls.Add(exit, index + 1, 0);
            for (var dest = 0; dest < roads.Length; dest++)
            {
                var destination = roads[dest];
                if (road == destination)
                {
                    table.Controls.Add(MovementDiagonal(), dest + 1, index + 1);
                    continue;
                }
                var tile = new FiveMovementTile();
                choices.Add((road, destination, tile));
                table.Controls.Add(tile, dest + 1, index + 1);
                tile.CheckedChanged += (_, _) =>
                {
                    if (updating || tile.Turn == SignalTurn.None || tile.Conditional || !fivePhases.EndEdit() ||
                        fivePhases.CurrentRow is not { Tag: ValueTuple<int, SignalStage> key } phase) return;
                    var selected = choices.Where(choice => choice.Tile.Checked && choice.Tile.Enabled &&
                            !choice.Tile.Conditional && choice.Tile.Turn != SignalTurn.None)
                        .GroupBy(choice => LegId(choice.Origin))
                        .ToDictionary(group => group.Key, group => group.Aggregate(SignalTurn.None, (value, choice) => value | choice.Tile.Turn));
                    selectedOrigin = LegId(road);
                    fiveProtected[key.Item1] = selected;
                    phase.Cells[9].Value = FiveProtectedMode;
                    Changed();
                };
                tile.Click += (_, _) =>
                {
                    if (fivePhases.CurrentRow is not { Tag: ValueTuple<int, SignalStage> key } phase) return;
                    if (restriction.Checked && tile.Turn == SignalTurn.Right && tile.Branch == SignalThroughRoutes.None)
                    {
                        if (fivePhases.EndEdit()) ToggleRightOnRed(road, five: true, Cell(road, 2));
                        return;
                    }
                    if (tile.Conditional)
                    {
                        var direction = SignalFiveLegGeometry.DirectionAt(FiveClock(road));
                        var selected = (key.Item2.HighlightedConditionalRights ?? []).ToList();
                        if (!selected.Remove(direction)) selected.Add(direction);
                        phase.Tag = (key.Item1, key.Item2 with { HighlightedConditionalRights = selected.Count == 0 ? null : selected.ToArray() });
                        Changed();
                    }
                    else if (tile.Branch != SignalThroughRoutes.None)
                    {
                        selectedOrigin = LegId(road);
                        var name = Cell(road, 0);
                        var column = tile.Branch == SignalThroughRoutes.Left ? 5 : 7;
                        if (name != Cell(phase, 1))
                        {
                            var slots = Enumerable.Range(0, (fivePhases.ColumnCount - 10) / 6).Select(slot => 10 + 6 * slot).ToArray();
                            var assigned = slots.FirstOrDefault(slot => Cell(phase, slot) == name);
                            if (assigned > 0) column = assigned + (tile.Branch == SignalThroughRoutes.Left ? 2 : 4);
                            else column = slots.FirstOrDefault(slot => Cell(phase, slot) is "" or NoConcurrentBranch, 10);
                        }
                        fivePhases.CurrentCell = phase.Cells[column];
                        fivePhases.Focus();
                    }
                };
            }
        }
        var help = WrappedNote("이동 카드를 눌러 녹색을 지정하세요. 직진 분기 카드는 아래 상세 입력으로 이동합니다.");
        void FitMatrix()
        {
            var width = Math.Max(viewport.ClientSize.Width, DesktopTheme.Px(table, 80 + 72 * roads.Length));
            var height = DesktopTheme.Px(table, 24 + 56 * roads.Length);
            if (table.Size != new Size(width, height)) table.Size = new Size(width, height);
            var needed = height + (width > viewport.ClientSize.Width ? SystemInformation.HorizontalScrollBarHeight : 0);
            if (viewport.Height != needed) viewport.Height = needed;
        }
        viewport.ClientSizeChanged += (_, _) => FitMatrix();
        FitMatrix();

        var details = new Panel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top };
        details.Controls.AddRange([help, heading]);
        var card = BuildMovementCard(viewport, leftMode, restriction, details, tools);
        fivePhaseSketch.ApproachSelected += direction => Guard(() =>
        {
            var road = roads.FirstOrDefault(item => FiveClock(item) == FiveSketchClock(direction) && item.Cells[19].Value is true);
            if (road is null) return;
            selectedOrigin = LegId(road);
            EditFiveLaneMovements(selectedOrigin);
        });
        fivePhaseSketch.Caption = "선택 현시 · 녹색 허용 차로";
        fivePhaseSketch.AccessibleDescription = "접근로를 누르면 그 접근로의 차로별 이동류를 편집합니다.";
        var panel = PairMovementCard(card, fivePhaseSketch);
        panel.Dock = DockStyle.Top;

        void FitMovementPanel()
        {
            if (card.DisplayRectangle.Width <= 0) return;
            var body = card.Controls[0];
            var inset = card.DisplayRectangle.Top + card.Padding.Bottom;
            var height = Math.Max(inset + viewport.Height + DesktopTheme.Px(card, 104),
                inset + body.GetPreferredSize(new Size(card.DisplayRectangle.Width, 0)).Height);
            if (panel.Height != height) panel.Height = height;
        }
        panel.ClientSizeChanged += (_, _) => FitMovementPanel();
        card.Layout += (_, _) => FitMovementPanel();
        viewport.SizeChanged += (_, _) => FitMovementPanel();
        FitMovementPanel();

        DataGridViewRow? previous = null;
        void Refresh()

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
                foreach (var (road, label) in labels) label.Text = Cell(road, 2);
                foreach (var (origin, exit, tile) in choices)
                {
                    var from = FiveClock(origin);
                    var to = FiveClock(exit);
                    var label = $"{Cell(origin, 2)} → {Cell(exit, 2)}";
                    if (from < 0 || to < 0 || origin.Cells[19].Value is not true || exit.Cells[20].Value is not true)
                    {
                        tile.SetRoute(label, from, to, SignalTurn.None, SignalThroughRoutes.None, false, false, false, "", false, false);
                        restrictionTips.SetToolTip(tile, null);
                        continue;
                    }
                    var source = SignalFiveLegGeometry.DirectionAt(from);
                    var destination = SignalFiveLegGeometry.DirectionAt(to);
                    var turn = new[] { SignalTurn.Through, SignalTurn.Left, SignalTurn.Right }
                        .FirstOrDefault(t => fivePhaseDestinations.TryGetValue((source, t), out var target) && target == destination);
                    var branch = new[] { SignalThroughRoutes.Left, SignalThroughRoutes.Right }
                        .FirstOrDefault(route => fiveBranchDestinations.TryGetValue((source, route), out var target) && target == destination);
                    var permissions = phase is null ? SignalTurn.None : FivePhaseTurns(phase, origin);
                    var conditional = turn == SignalTurn.Right && !UsesDedicatedRight(origin, five: true);
                    var possible = LaneRowsForRoute(origin).Any(lane => FiveMainLaneTurns(lane).HasFlag(turn));
                    var checkedRoute = branch != SignalThroughRoutes.None
                        ? phase is not null && FiveBranchGuidePaths(phase, source).Any(path => path.Exit == destination)
                        : conditional ? phase is not null && FiveRightHighlighted(phase, source)
                        : turn != SignalTurn.None && permissions.HasFlag(turn);
                    var enabled = branch != SignalThroughRoutes.None ? phase is not null :
                        canEdit && turn != SignalTurn.None && (!conditional || possible &&
                            (Cell(origin, FiveRightModeColumn) is FiveRedRight or RedRightWithoutCrosswalk || permissions.HasFlag(SignalTurn.Through)));
                    var detail = branch != SignalThroughRoutes.None ? (branch == SignalThroughRoutes.Left ? "직진(좌) 분기" : "직진(우) 분기") :
                        turn switch { SignalTurn.Through => "주 직진", SignalTurn.Left => "보호 좌회전",
                            SignalTurn.Right when conditional => "조건부 우회전 표시", SignalTurn.Right => "전용 우회전", _ => "" };
                    var right = turn == SignalTurn.Right && branch == SignalThroughRoutes.None && possible;
                    var editsRight = restriction.Checked && right;
                    var prohibited = right && IsRightOnRedProhibited(origin, five: true);
                    tile.SetRoute(label, from, to, turn, branch, conditional, checkedRoute, editsRight || enabled,
                        branch == SignalThroughRoutes.None && turn != SignalTurn.None ? $"{Cell(origin, 2)} {detail}" : $"{label} {detail}",
                        editsRight, prohibited);
                    var description = right ? DescribeRightOperation(origin, five: true) : "";
                    tile.AccessibleDescription = description;
                    restrictionTips.SetToolTip(tile, description);
                }

            }
            finally { updating = false; }
        }
        refresh = Refresh;
        restriction.CheckedChanged += (_, _) => Refresh();
        return panel;

        IEnumerable<DataGridViewRow> LaneRowsForRoute(DataGridViewRow road) =>
            fiveLanes.Rows.Cast<DataGridViewRow>().Where(lane => Equals(lane.Tag, LegId(road)));
    }

    private bool FiveRightHighlighted(DataGridViewRow phase, SignalDirection direction) =>
        phase.Tag is ValueTuple<int, SignalStage> key && key.Item2.HighlightedConditionalRights?.Contains(direction) == true &&
        FiveRoadRow(direction) is { } road && !UsesDedicatedRight(road, five: true) &&
        (Cell(road, FiveRightModeColumn) is FiveRedRight or RedRightWithoutCrosswalk || FivePhaseTurns(phase, road).HasFlag(SignalTurn.Through));

    private sealed class FiveMovementTile : CheckBox
    {
        private int from, to;
        private bool prohibited;
        private bool hasRoute;
        private MotionClock? transition;
        private (Color Fill, Color Ink) previous, last;
        internal SignalTurn Turn { get; private set; }
        internal SignalThroughRoutes Branch { get; private set; }
        internal bool Conditional { get; private set; }

        internal FiveMovementTile()
        {
            Dock = DockStyle.Fill;
            Margin = new Padding(4);
            AccessibleRole = AccessibleRole.CheckButton;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        internal void SetRoute(string label, int from, int to, SignalTurn turn, SignalThroughRoutes branch, bool conditional,
            bool selected, bool enabled, string accessibleName, bool editsRight, bool prohibitsRight)
        {
            this.from = from;
            this.to = to;
            Turn = turn;
            Branch = branch;
            Conditional = conditional;
            prohibited = prohibitsRight;
            AutoCheck = !editsRight && !conditional && branch == SignalThroughRoutes.None;
            Enabled = TabStop = enabled;
            Cursor = enabled ? Cursors.Hand : Cursors.Default;
            Text = label;
            AccessibleName = accessibleName;
            Checked = selected;
            UpdatePalette();
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            UpdatePalette();
            base.OnCheckedChanged(e);
        }

        private (Color Fill, Color Ink) RoutePalette()
        {
            var available = Turn != SignalTurn.None || Branch != SignalThroughRoutes.None;
            var fill = !available ? DesktopTheme.Background : !Checked ? DesktopTheme.Surface :
                Conditional ? Theme.Tone(Color.FromArgb(0xFF, 0xF1, 0xD6)) : ProtectedInk;
            var ink = Conditional ? Theme.Tone(Color.FromArgb(0x9A, 0x5B, 0x00)) : Checked ? Color.White : DesktopTheme.Text;
            if (prohibited && !Checked) (fill, ink) = (RightProhibitionFill, RightProhibitionInk);
            return DesktopTheme.CustomColors ? (fill, ink)
                : Checked ? (SystemColors.Highlight, SystemColors.HighlightText) : (SystemColors.Window, SystemColors.WindowText);
        }

        private void UpdatePalette()
        {
            var palette = RoutePalette();
            if (hasRoute && Visible && IsHandleCreated && last != palette && MotionClock.Allowed)
            {
                previous = last;
                transition ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
                transition.Start(MotionClock.Short);
            }
            hasRoute = true;
            last = palette;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) transition?.Dispose();
            base.Dispose(disposing);
        }

        protected override bool IsInputKey(Keys keyData) => keyData == Keys.Enter || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode != Keys.Enter) return;
            OnClick(EventArgs.Empty);
            e.SuppressKeyPress = true;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? DesktopTheme.Background);
            var available = Turn != SignalTurn.None || Branch != SignalThroughRoutes.None;
            var (fill, ink) = RoutePalette();
            var progress = transition?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1;
            if (progress < 1 && DesktopTheme.CustomColors)
            {
                fill = DesktopTheme.Blend(previous.Fill, fill, progress);
                ink = DesktopTheme.Blend(previous.Ink, ink, progress);
            }
            RoundedChrome.Draw(graphics, new Rectangle(0, 0, Width - 1, Height - 1), DeviceDpi, fill,
                Focused ? DesktopTheme.Accent : DesktopTheme.Border);
            if (!available) return;
            var height = Font.Height + 2;
            var radius = Math.Max(0, Math.Min(Width - 10, Height - height - 6)) * .44f;
            var center = new PointF(Width / 2f, (Height - height) / 2f);
            var start = SignalDrawingMap.Outward(from);
            var finish = SignalDrawingMap.Outward(to);
            PointF At(PointF p, float r) => new(center.X + p.X * r, center.Y + p.Y * r);
            using var cap = new System.Drawing.Drawing2D.AdjustableArrowCap(2.5f, 3);
            using var pen = new Pen(ink, Math.Max(1.2f, DesktopTheme.Px(this, 2))) { CustomEndCap = cap }; // grid-exempt: 도면·아이콘 내부 선 및 선택 영역
            if (Conditional) pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
            graphics.DrawBezier(pen, At(start, radius), At(start, radius * .15f), At(finish, radius * .15f), At(finish, radius));
            if (prohibited) DrawRightProhibition(graphics, new PointF(Width - 9, 9), 10, ink);
            CenteredText.Draw(graphics, Text, Font, new Rectangle(1, Height - height - 2, Width - 2, height), ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
