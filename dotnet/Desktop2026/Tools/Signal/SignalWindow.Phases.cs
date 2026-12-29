using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Phase input on top of the 2026 phase table (layout familiar from earlier analysis programs, written anew here):
//  - the phase cards of all phases at the top (2013 overview);
//  - "편집할 현시" drop-down with the green, yellow, all-red and minimum green of that phase, the count of phases
//    in use and the cycle (2013 SignalPhaseTiming); the boxes write the same cells of the phase table;
//  - "비보호 좌회전 설정": while it is on, a click on a left turn makes it permissive or protected (2013 toggle);
//  - an entry → exit movement table for the selected phase (2013 PhaseMovementPlan), which writes the same
//    permission cell of the phase table; right turns and U-turns follow the choices the table already offers;
//    "비보호 좌회전" is the approach's left-turn mode in 2026 (it applies to every phase of that approach);
//  - the cards, movement table and plan show the same phase;
//  - an input error moves to the matching card or movement.
// 2013's median bus signal has no 2026 counterpart (bus volumes are entered with the lane groups).
internal sealed partial class SignalWindow
{
    private readonly ComboBox phasePicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 96, AccessibleName = "편집할 현시" };
    private PhaseCardStrip phaseCards = null!;
    private readonly TableLayoutPanel movementTable = new()
    {
        Dock = DockStyle.Fill, AutoSize = false, Margin = new Padding(8, 0, 8, 0), AccessibleName = "진입 → 진출 이동 허용",
    };
    private bool syncingPhase;
    private readonly FlowLayoutPanel permissiveNotice = new()
    {
        AutoSize = true, Dock = DockStyle.Top, WrapContents = true, Visible = false, Margin = Padding.Empty,
    };
    private SignalDirection? permissiveNoticeDirection;
    private readonly ToggleSwitch cardinalRightRestriction = CreateRightRestrictionSwitch();
    private readonly ToggleSwitch permissiveMode = new()
    {
        Boxed = true, Text = "비보호 좌회전 설정", AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(8, 0, 0, 0),
        AccessibleDescription = "켜면 좌회전 칸을 눌러 비보호/보호 좌회전을 바꿉니다.",
    };

    private int SelectedPhase => phases.CurrentRow?.Index ?? (phases.Rows.Count > 0 ? 0 : -1);
    private DataGridViewRow? SelectedPhaseRow => SelectedPhase is >= 0 and var index ? phases.Rows[index] : null;

    private static readonly Dictionary<SignalDirection, PointF> FromSide = new()
    {
        // The side of the plan traffic of each direction comes from (screen coordinates, y down).
        [SignalDirection.Northbound] = new(0, 1), [SignalDirection.Southbound] = new(0, -1),
        [SignalDirection.Eastbound] = new(-1, 0), [SignalDirection.Westbound] = new(1, 0),
    };

    private static SignalDirection Opposite(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => SignalDirection.Southbound, SignalDirection.Southbound => SignalDirection.Northbound,
        SignalDirection.Eastbound => SignalDirection.Westbound, _ => SignalDirection.Eastbound,
    };

    // Heading after a left turn (right-hand traffic): northbound turns into westbound, and so on.
    private static SignalDirection LeftOf(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => SignalDirection.Westbound, SignalDirection.Southbound => SignalDirection.Eastbound,
        SignalDirection.Eastbound => SignalDirection.Northbound, _ => SignalDirection.Southbound,
    };

    // The movement from a heading into another heading (2013 entry → exit cell).
    private static SignalTurn MovementInto(SignalDirection from, SignalDirection to) =>
        to == from ? SignalTurn.Through : to == Opposite(from) ? SignalTurn.UTurn :
        to == LeftOf(from) ? SignalTurn.Left : SignalTurn.Right;

    // Phase cards with their times (user requests 2026-11-30): each card carries its green, yellow, all-red and
    // minimum green; "+" adds a phase, right-click or the bin removes one, dragging reorders. The drop-down of
    // the phase to edit is gone from the page (cards select the phase); it stays as a hidden mirror of the selection.
    private static RoundedGroupBox PhaseSection(DockStyle dock) => new()
    {
        Dock = dock,
        AutoSize = dock == DockStyle.Top,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Window,
        Padding = new Padding(16, 8, 16, 4),
        Margin = Padding.Empty,
    };

    private Control BuildPhaseHeader()
    {
        phasePicker.SelectedIndexChanged += (_, _) =>
        {
            if (!syncingPhase && phasePicker.SelectedIndex >= 0) SelectPhase(phasePicker.SelectedIndex);
        };
        phaseCards = new PhaseCardStrip(() => phases.Rows.Count, PhaseCard, () => SelectedPhase,
            (index, field) => index < phases.Rows.Count ? Convert.ToString(phases[field + 1, index].Value) ?? "" : "",
            (index, field, text) =>
            {
                if (syncingPhase || index >= phases.Rows.Count) return;
                var cell = phases[field + 1, index];
                if (Convert.ToString(cell.Value) != text) cell.Value = text;
            }) { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        phaseCards.ReadTimeError = (index, field) => PhaseTimeProblem(phases.Rows[index], field, ranges: true);
        phaseCards.ReadPedestrianGreens = () => PhasePedestrianGreens(false);
        phaseCards.ReadPedestrianWarning = () => PhasePedestrianWarning(false);
        phaseCards.PedestrianEdgeAt = (index, box, position) => PhasePedestrianEdgeAt(index, box, position, false);
        phaseCards.PhaseSelected += SelectPhase;
        phaseCards.TimeEntryStarted += BeginTimingEntry;
        phaseCards.TimeEntryEnded += () => timingEntry = null;
        phaseCards.AddRequested += () => Guard(AddPhase);
        phaseCards.RemoveRequested += index => Guard(() => RemovePhase(index));
        phaseCards.MoveRequested += (from, to) => Guard(() => MovePhase(from, to));
        return phaseCards.CreatePanel();
    }

    private void AddPhase()
    {
        if (phases.Rows.Count >= 12 || !phases.EndEdit()) return;
        var row = AddStage(new() { Green = 0 });
        phases.CurrentCell = phases[1, row];
        Changed();
        SetStatus($"{row + 1}현시 추가");
    }

    private void RemovePhase(int index)
    {
        if (phases.Rows.Count <= 1 || index < 0 || index >= phases.Rows.Count || !phases.EndEdit()) return;
        phases.Rows.RemoveAt(index);
        Changed();
        SetStatus($"{index + 1}현시 삭제 · 사용 {phases.Rows.Count}현시");
    }

    // Moves a phase by rotating the cell values between the two places; the choices of each cell are set again
    // by the refresh. The pedestrian greens follow the phases (MoveCrossingGreens).
    private void MovePhase(int from, int to)
    {
        var count = phases.Rows.Count;
        if (from == to || from < 0 || to < 0 || from >= count || to >= count || !phases.EndEdit()) return;
        var rows = phases.Rows.Cast<DataGridViewRow>()
            .Select(row => (Values: row.Cells.Cast<DataGridViewCell>().Select(cell => cell.Value).ToArray(), row.Tag)).ToList();
        var moved = rows[from];
        rows.RemoveAt(from);
        rows.Insert(to, moved);
        loading = true;
        try
        {
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
            {
                for (var column = 1; column < phases.ColumnCount; column++)
                    phases[column, i].Value = rows[i].Values[column];
                phases.Rows[i].Tag = rows[i].Tag;
            }
        }
        finally { loading = false; }
        phases.CurrentCell = phases[1, to];
        Changed();
        SetStatus($"{from + 1}현시를 {to + 1}번째로 이동");
    }

    private RoundedGroupBox BuildMovementPanel()
    {
        movementTable.AccessibleDescription = "전용신호 없는 우회전은 도면에 표시합니다.";
        movementTable.Margin = Padding.Empty;
        StyleMovementMatrix(movementTable);
        cardinalRightRestriction.CheckedChanged += (_, _) => RefreshMovementTable();
        permissiveMode.CheckedChanged += (_, _) => RefreshMovementTable();
        var unlink = new RoundedButton { Text = "비보호 해제", AutoSize = true };
        unlink.Click += (_, _) =>
        {
            if (permissiveNoticeDirection is not { } direction || !phases.EndEdit()) return;
            traffic[LeftModeColumn, (int)direction].Value = ProtectedLeft;
            var name = $"{Short(direction)} 좌회전";
            movementTable.Controls.Cast<Control>().FirstOrDefault(control => control.AccessibleName == name)?.Focus();
        };
        permissiveNotice.Controls.AddRange([new Label
        {
            AutoSize = true, Text = "비보호 좌회전은 직진과 함께 켜고 꺼집니다", Margin = new Padding(0, 8, 8, 4),
        }, unlink]);
        return BuildMovementCard(movementTable, permissiveMode, cardinalRightRestriction, notice: permissiveNotice);
    }

    private void SelectPhase(int index)
    {
        if (index < 0 || index >= phases.Rows.Count || !phases.EndEdit()) return;
        var column = phases.CurrentCell?.ColumnIndex is int current && current >= 1 && phases.Columns[current].Visible ? current : 1;
        if (phases.CurrentCell?.RowIndex != index) phases.CurrentCell = phases[column, index];
        RefreshPhaseBoard();
    }

    // Keeps the drop-down, the cards and the movement table on the phase the table has selected.
    private void RefreshPhaseBoard()
    {
        if (phaseCards is null) return;
        syncingPhase = true;
        try
        {
            var count = phases.Rows.Count;
            if (phasePicker.Items.Count != count)
            {
                phasePicker.Items.Clear();
                for (var i = 0; i < count; i++) phasePicker.Items.Add($"{i + 1}현시");
            }
            if (phasePicker.SelectedIndex != SelectedPhase) phasePicker.SelectedIndex = SelectedPhase;
        }
        finally { syncingPhase = false; }
        phaseCards.RefreshCards();
        RefreshMovementTable();
    }

    private PhaseCardStrip.Content PhaseCard(int index)
    {
        var row = phases.Rows[index];
        var valid = Enumerable.Range(0, PhaseCardStrip.TimeNames.Length).All(field => PhaseTimeProblem(row, field, ranges: true) is null);
        var pending = IsUnenteredPhase(row, 1, 4);
        return new($"{index + 1}현시", (graphics, box) =>
            DrawPhaseCardDiagram(graphics, box, row.Index, five: false,
                (canvas, vehicleBox) => DrawPhaseArrows(canvas, vehicleBox, row)), valid, pending);
    }

    private static bool IsUnenteredPhase(DataGridViewRow row, int first, int count) =>
        Enumerable.Range(first, count).All(column => TryTime(row, column, out var time) &&
            (time == 0 || column == first + 1 && time == SignalStage.DefaultYellowSeconds));

    // Arrows of the permitted movements of a phase on a small cross, like the 2013 phase preview.
    private void DrawPhaseArrows(Graphics graphics, RectangleF box, DataGridViewRow row)
    {
        var geometry = Geometry();
        var center = new PointF(box.X + box.Width / 2, box.Y + box.Height / 2);
        var radius = box.Width / 2 - 2;
        using (var road = new SolidBrush(Theme.Tone(Color.FromArgb(0xEE, 0xF0, 0xF3))))
        {
            var half = radius * 0.32f;
            foreach (var direction in geometry.Keys)
            {
                var side = FromSide[direction];
                graphics.FillRectangle(road, side.X == 0
                    ? new RectangleF(center.X - half, side.Y > 0 ? center.Y : center.Y - radius, half * 2, radius)
                    : new RectangleF(side.X > 0 ? center.X : center.X - radius, center.Y - half, radius, half * 2));
            }
        }
        foreach (var direction in geometry.Keys)
        {
            var turns = PhaseTurn(row, 5 + (int)direction);
            if (geometry[direction].Any(t => t.HasFlag(SignalTurn.Right)) && ShowConditionalRight(row, direction))
                turns |= SignalTurn.Right;
            if (turns == SignalTurn.None) continue;
            var permissive = LeftMode(direction) == PermissiveLeft;
            var combined = LeftMode(direction) == CombinedLeft && turns.HasFlag(SignalTurn.Through);
            foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.UTurn })
            {
                if (!turns.HasFlag(turn)) continue;
                var rightWithoutSignal = turn == SignalTurn.Right && !UsesDedicatedRight(direction);
                var color = turn == SignalTurn.Left && permissive || rightWithoutSignal ? PermissiveInk
                    : turn == SignalTurn.Left && combined ? CombinedInk
                    : turn == SignalTurn.UTurn ? Theme.Tone(Color.FromArgb(0x6C, 0x47, 0xE8)) : ProtectedLine;
                DrawMove(graphics, center, radius, direction, turn, color,
                    dashed: turn == SignalTurn.Left && (permissive || combined) || rightWithoutSignal);
            }
            // Without a right-turn signal the right turn is permissive (user decision 2026-11-30): same colour as
            // the permissive left turn.
            if (turns.HasFlag(SignalTurn.Through) && !turns.HasFlag(SignalTurn.Right) && !UsesDedicatedRight(direction) &&
                geometry[direction].Any(t => t.HasFlag(SignalTurn.Right)))
                DrawMove(graphics, center, radius, direction, SignalTurn.Right, PermissiveInk, dashed: true);
        }
    }

    // Movement colours (user requests 2026-11-30): protected green, permissive left and right turns without a
    // right-turn signal amber, the permissive part of a protected/permissive left turn teal.
    private static readonly Color ProtectedInk = Color.FromArgb(0x13, 0x72, 0x56);
    // The same green as a line. On the dark screen it is lighter; as a fill under white text it stays.
    private static Color ProtectedLine => Theme.Tone(ProtectedInk);
    private static Color PermissiveInk => Theme.Tone(Color.FromArgb(0xB4, 0x6A, 0x00));
    private static Color CombinedInk => Theme.Tone(Color.FromArgb(0x0E, 0x7C, 0x86));

    private static void DrawMove(Graphics graphics, PointF center, float radius, SignalDirection direction, SignalTurn turn, Color color,
        bool dashed, bool faint = false)
    {
        var from = FromSide[direction];
        var heading = new PointF(-from.X, -from.Y);
        PointF RightOf(PointF h) => new(-h.Y, h.X);
        var lane = radius * 0.16f;
        var right = RightOf(heading);
        var start = new PointF(center.X + from.X * radius + right.X * lane, center.Y + from.Y * radius + right.Y * lane);
        using var cap = new AdjustableArrowCap(3, 3.5f);
        using var pen = new Pen(faint ? Color.FromArgb(110, color) : color, Math.Max(1.4f, radius * 0.07f))
        {
            CustomEndCap = cap, LineJoin = LineJoin.Round, DashStyle = dashed ? DashStyle.Dash : DashStyle.Solid,
        };
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (turn == SignalTurn.UTurn)
        {
            var turnPoint = new PointF(center.X + right.X * lane + heading.X * radius * 0.2f, center.Y + right.Y * lane + heading.Y * radius * 0.2f);
            var back = new PointF(turnPoint.X - right.X * lane * 2.4f, turnPoint.Y - right.Y * lane * 2.4f);
            var end = new PointF(center.X + from.X * radius * 0.75f - right.X * lane * 1.2f, center.Y + from.Y * radius * 0.75f - right.Y * lane * 1.2f);
            graphics.DrawLines(pen, [start, turnPoint, back, end]);
        }
        else
        {
            var exitHeading = turn switch
            {
                SignalTurn.Through => heading,
                SignalTurn.Left => new PointF(heading.Y, -heading.X),
                _ => new PointF(-heading.Y, heading.X),
            };
            var exitRight = RightOf(exitHeading);
            var end = new PointF(center.X + exitHeading.X * radius + exitRight.X * lane, center.Y + exitHeading.Y * radius + exitRight.Y * lane);
            if (turn == SignalTurn.Through)
                graphics.DrawLine(pen, start, end);
            else
            {
                // A broad left arc keeps opposing protected arrows on separate sides of the center.
                var corner = new PointF(center.X + (right.X + exitRight.X) * lane, center.Y + (right.Y + exitRight.Y) * lane);
                var round = radius * (turn == SignalTurn.Left ? .72f : .28f);
                const float quarterCircle = .55228475f;
                PointF Move(PointF point, PointF axis, float length) => new(point.X + axis.X * length, point.Y + axis.Y * length);
                var bendStart = Move(corner, heading, -round);
                var bendEnd = Move(corner, exitHeading, round);
                using var path = new GraphicsPath();
                path.AddLine(start, bendStart);
                path.AddBezier(bendStart, Move(bendStart, heading, round * quarterCircle),
                    Move(bendEnd, exitHeading, -round * quarterCircle), bendEnd);
                path.AddLine(bendEnd, end);
                graphics.DrawPath(pen, path);
            }
        }
        graphics.SmoothingMode = smoothing;
    }

    private static string Short(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => "NB", SignalDirection.Southbound => "SB", SignalDirection.Eastbound => "EB", _ => "WB",
    };

    private DataGridViewRow? displayedMovementPhase;

    // Both axes name physical legs clockwise from the north. U-turns keep their editor in a separate row.
    private void RefreshMovementTable()
    {
        if (!movementEditorBuilt) return;
        var geometry = Geometry();
        var sources = Directions.Where(geometry.ContainsKey).OrderBy(SignalDrawingMap.CardinalClock).ToArray();
        var index = SelectedPhase;
        var hasUTurn = index >= 0 && sources.Any(source => geometry[source].Any(lane => lane.HasFlag(SignalTurn.UTurn)));
        var selectedRow = index >= 0 ? phases.Rows[index] : null;
        var previousTiles = selectedRow is not null && ReferenceEquals(selectedRow, displayedMovementPhase) &&
            movementTable.Visible && MotionClock.Allowed
            ? movementTable.Controls.OfType<MovementTile>().ToDictionary(tile => tile.Identity, tile => tile.Visual)
            : null;
        displayedMovementPhase = selectedRow;
        movementTable.SuspendLayout();
        while (movementTable.Controls.Count > 0) movementTable.Controls[0].Dispose();
        movementTable.ColumnStyles.Clear();
        movementTable.RowStyles.Clear();
        movementTable.ColumnCount = sources.Length + 1;
        movementTable.RowCount = sources.Length + 1 + (hasUTurn ? 1 : 0);
        movementTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopTheme.Px(movementTable, 80)));
        foreach (var _ in sources) movementTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / sources.Length));
        movementTable.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(movementTable, 32)));
        foreach (var _ in sources) movementTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / Math.Max(1, sources.Length)));
        if (hasUTurn) movementTable.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(movementTable, 72)));
        movementTable.Controls.Add(MovementHeading("진입 → 진출", row: true, column: true), 0, 0);
        for (var column = 0; column < sources.Length; column++)
            movementTable.Controls.Add(MovementHeading(Short(sources[column]), column: true), column + 1, 0);
        if (index >= 0)
        {
            var row = phases.Rows[index];
            for (var r = 0; r < sources.Length; r++)
            {
                var source = sources[r];
                movementTable.Controls.Add(MovementHeading(Short(source), row: true), 0, r + 1);
                for (var column = 0; column < sources.Length; column++)
                {
                    var exit = sources[column];
                    var turn = MovementInto(source, Opposite(exit));
                    var route = source == exit ? MovementDiagonal() : MovementCell(row, source, exit, turn, geometry[source]);
                    movementTable.Controls.Add(route, column + 1, r + 1);
                }
            }
        }
        if (hasUTurn)
        {
            var uTurnRow = sources.Length + 1;
            movementTable.Controls.Add(MovementHeading("유턴", row: true), 0, uTurnRow);
            for (var column = 0; column < sources.Length; column++)
            {
                var source = sources[column];
                var tile = geometry[source].Any(lane => lane.HasFlag(SignalTurn.UTurn))
                    ? MovementCell(phases.Rows[index], source, source, SignalTurn.UTurn, geometry[source])
                    : MovementDiagonal();
                movementTable.Controls.Add(tile, column + 1, uTurnRow);
            }
        }
        movementTable.ResumeLayout();
        if (previousTiles is not null)
            foreach (var tile in movementTable.Controls.OfType<MovementTile>())
                if (previousTiles.TryGetValue(tile.Identity, out var visual)) tile.AnimateFrom(visual);
        UpdatePhaseScrollHeight();
    }

    private static string MovementName(SignalTurn turn) => turn switch
    {
        SignalTurn.Left => "좌회전", SignalTurn.Through => "직진", SignalTurn.Right => "우회전", _ => "유턴",
    };

    private Control MovementCell(DataGridViewRow row, SignalDirection source, SignalDirection exit, SignalTurn turn, SignalTurn[] lanes)
    {
        var column = 5 + (int)source;
        var cell = (DataGridViewComboBoxCell)row.Cells[column];
        var current = PhaseTurn(row, column);
        var exists = lanes.Any(lane => lane.HasFlag(turn));
        string? Choice(SignalTurn turns) => cell.Items.Cast<string>().FirstOrDefault(item => ParseTurn(item) == turns);
        var paired = turn is SignalTurn.Left or SignalTurn.Through && LeftMode(source) == PermissiveLeft &&
            lanes.Any(lane => lane.HasFlag(SignalTurn.Left)) && lanes.Any(lane => lane.HasFlag(SignalTurn.Through));
        var pair = SignalTurn.Left | SignalTurn.Through;
        var target = paired ? (current.HasFlag(turn) ? current & ~pair : current | pair) : current ^ turn;
        var leftModeEditable = turn == SignalTurn.Left && exists && !traffic[LeftModeColumn, (int)source].ReadOnly;
        // With "비보호 좌회전 설정" on, a left turn switches between permissive and protected and stays permitted.
        var switchesMode = permissiveMode.Checked && leftModeEditable;
        var allowed = current.HasFlag(turn);
        var automaticRight = turn == SignalTurn.Right && !allowed && exists && !UsesDedicatedRight(source);
        var withThrough = automaticRight && current.HasFlag(SignalTurn.Through);
        var onRed = automaticRight && !withThrough && AllowsRightOnRed(source);
        var conditionalRight = withThrough || onRed;
        var highlightedRight = conditionalRight && ShowConditionalRight(row, source);
        var rightRoad = rightTraffic.Rows[(int)source];
        var prohibited = turn == SignalTurn.Right && exists && IsRightOnRedProhibited(rightRoad, five: false);
        var editsRightRestriction = cardinalRightRestriction.Checked && turn == SignalTurn.Right && exists;
        var togglable = editsRightRestriction || switchesMode || conditionalRight || exists && Choice(target) is not null;
        var permissive = turn == SignalTurn.Left && LeftMode(source) == PermissiveLeft || turn == SignalTurn.Right && !UsesDedicatedRight(source);
        var combined = turn == SignalTurn.Left && LeftMode(source) == CombinedLeft && current.HasFlag(SignalTurn.Through);
        var state = !exists ? MovementTile.State.None
            : allowed ? (permissive ? MovementTile.State.Permissive : combined ? MovementTile.State.Combined : MovementTile.State.Allowed)
            : withThrough ? MovementTile.State.WithThrough : onRed ? MovementTile.State.OnRed : MovementTile.State.Stopped;
        var name = turn switch { SignalTurn.Left => "좌", SignalTurn.Through => "직", SignalTurn.Right => "우", _ => "유턴" };
        var tile = new MovementTile(source, turn, state, $"{Short(source)} → {Short(exit)}", togglable, highlightedRight, prohibited)
        {
            AccessibleName = $"{Short(source)} {MovementName(turn)}",
            AccessibleDescription = state switch
            {
                MovementTile.State.None => "차로 없음", MovementTile.State.Allowed => "허용", MovementTile.State.Permissive => "비보호 허용",
                MovementTile.State.Combined => "보호·비보호 겸용 허용",
                MovementTile.State.WithThrough when highlightedRight => "비보호 우회전 (직진과 함께) · 도면 표시 선택",
                MovementTile.State.WithThrough => "비보호 우회전 (직진과 함께)",
                MovementTile.State.OnRed when highlightedRight => "적색 우회전 (조건부) · 도면 표시 선택",
                MovementTile.State.OnRed => "적색 우회전 (조건부)", _ => "정지",
            },
        };
        var tips = new MotionToolTip();
        tile.Disposed += (_, _) => tips.Dispose();
        var help = !exists ? "이 이동의 차로가 없습니다." :
            withThrough ? "직진 녹색에 우회전합니다. 누르면 현시 카드에서 이 우회전을 표시 대상으로 선택하거나 해제합니다. 오른쪽 클릭으로 우회전 녹색을 지정합니다." :
            onRed ? "누르면 도면의 적색 우회전 표시를 켜거나 끕니다. 오른쪽 클릭으로 우회전 녹색을 지정합니다." :
            switchesMode ? "눌러서 비보호/보호 좌회전 (모든 현시에 적용)" :
            paired && !switchesMode ? "비보호 좌회전은 직진과 함께 켜고 꺼집니다." :
            !togglable ? "이 접근로의 허용 이동 목록에 없는 조합입니다." : "눌러서 허용/정지 · 오른쪽 클릭으로 좌회전 방식";
        if (turn == SignalTurn.Right && exists)
            help = DescribeRightOperation(rightRoad, five: false) + "\n" + (editsRightRestriction
                ? "클릭, Space 또는 Enter로 적신호시 우회전 금지를 지정하거나 해제합니다." : help);
        tile.AccessibleDescription += turn == SignalTurn.Right && exists ? "\n" + help : "";
        tips.SetToolTip(tile, help);
        tile.Click += (_, _) =>
        {
            if (editsRightRestriction)
            {
                if (!phases.EndEdit()) return;
                ToggleRightOnRed(rightRoad, five: false, Short(source));
                movementTable.Controls.Cast<Control>().FirstOrDefault(control => control.AccessibleName == tile.AccessibleName)?.Focus();
                return;
            }
            if (conditionalRight)
            {
                var accessibleName = tile.AccessibleName;
                var stage = (SignalStage)row.Tag!;
                var selected = (stage.HighlightedConditionalRights ?? []).ToList();
                if (!selected.Remove(source)) selected.Add(source);
                row.Tag = stage with { HighlightedConditionalRights = selected.Count == 0 ? null : selected.ToArray() };
                Changed();
                SetStatus($"{row.Index + 1}현시 · {Short(source)} 조건부 우회전 표시 {(highlightedRight ? "선택 해제" : "선택")}");
                movementTable.Controls.Cast<Control>().FirstOrDefault(control => control.AccessibleName == accessibleName)?.Focus();
                return;
            }
            if (switchesMode)
            {
                if (!phases.EndEdit()) return;
                var mode = LeftMode(source) == PermissiveLeft ? ProtectedLeft : PermissiveLeft;
                if (!current.HasFlag(SignalTurn.Left) && Choice(current | SignalTurn.Left) is { } withLeft) cell.Value = withLeft;
                traffic[LeftModeColumn, (int)source].Value = mode;
                SetStatus($"{SignalDrawingMap.DirectionLabel(source)} 좌회전 방식: {mode} (모든 현시에 적용)");
                return;
            }
            if (!togglable || Choice(target) is not { } choice) return;
            if (!phases.EndEdit()) return;
            var movementName = tile.AccessibleName;
            cell.Value = choice;
            if (paired)
            {
                permissiveNoticeDirection = source;
                permissiveNotice.Show();
            }
            movementTable.Controls.Cast<Control>().FirstOrDefault(control => control.AccessibleName == movementName)?.Focus();
            SetStatus($"{row.Index + 1}현시 · {SignalDrawingMap.DirectionLabel(source)} {(paired ? "좌·직" : name)} {(target.HasFlag(turn) ? "허용" : "정지")}");
        };
        if (turn == SignalTurn.Right && exists && Choice(target) is { } rightChoice)
        {
            var menu = MenuRenderer.Context();
            var item = new ToolStripMenuItem(allowed ? "우회전 녹색 해제" : "우회전 녹색 지정");
            item.Click += (_, _) => { if (phases.EndEdit()) cell.Value = rightChoice; };
            menu.Items.Add(item);
            tile.ContextMenuStrip = menu;
            tile.Disposed += (_, _) => menu.Dispose();
        }
        if (leftModeEditable)
        {
            var menu = MenuRenderer.Context();
            foreach (var mode in new[] { ProtectedLeft, PermissiveLeft, CombinedLeft })
            {
                var item = new ToolStripMenuItem(mode == ProtectedLeft ? "보호 좌회전" : mode == PermissiveLeft ? "비보호 좌회전" : "보호·비보호 겸용")
                    { Checked = LeftMode(source) == mode };
                item.Click += (_, _) =>
                {
                    traffic[LeftModeColumn, (int)source].Value = mode;
                    SetStatus($"{SignalDrawingMap.DirectionLabel(source)} 좌회전 방식: {mode} (모든 현시에 적용)");
                };
                menu.Items.Add(item);
            }
            tile.ContextMenuStrip = menu;
            tile.Disposed += (_, _) => menu.Dispose();
        }
        return tile;
    }

    private bool AllowsRightOnRed(SignalDirection direction) =>
        Cell(rightTraffic.Rows[(int)direction], RightModeColumn) is RedRight or RedRightWithoutCrosswalk;

    private bool ShowConditionalRight(DataGridViewRow row, SignalDirection direction) =>
        row.Tag is SignalStage { HighlightedConditionalRights: { } selected } && selected.Contains(direction) && !UsesDedicatedRight(direction) &&
        (AllowsRightOnRed(direction) || PhaseTurn(row, 5 + (int)direction).HasFlag(SignalTurn.Through));

    private static IReadOnlyList<SignalDirection>? ReadConditionalRights(DataGridViewRow row, List<SignalApproach> approaches)
    {
        if (row.Tag is not SignalStage { HighlightedConditionalRights: { } selected }) return null;
        var saved = approaches.Where(approach => selected.Contains(approach.Direction) &&
            approach.Lanes.Any(lane => lane.Turns.HasFlag(SignalTurn.Right))).Select(approach => approach.Direction).ToArray();
        return saved.Length == 0 ? null : saved;
    }

    private static SignalTurn ParseTurn(string item)
    {
        var value = item.Replace("(비보호)", "");
        return value == SignalAnalysis.TurnName(UTurnThrough) ? UTurnThrough : (SignalTurn)Math.Max(0, Array.IndexOf(TurnChoices, value));
    }

    // Checks the time cells of every phase and moves to the first wrong one. Reading (saving included) checks
    // only that they are numbers, as before; running the analysis also checks the ranges the engine requires.
    private void CheckPhaseTimes(bool ranges)
    {
        if (fiveLegTemplate is not null) return;
        foreach (DataGridViewRow row in phases.Rows)
            for (var field = 0; field < PhaseCardStrip.TimeNames.Length; field++)
            {
                if (PhaseTimeProblem(row, field, ranges) is not { } message) continue;
                FocusPhaseCell(row.Index, field + 1);
                throw new InvalidDataException(message);
            }
    }

    private static string? PhaseTimeProblem(DataGridViewRow row, int field, bool ranges, int firstColumn = 1)
    {
        if (!TryTime(row, field + firstColumn, out var value)) return Message("숫자");
        if (!ranges) return null;
        var problem = field switch
        {
            0 when value is < .1 or > 600 => "0.1 이상 600 이하",
            1 when value is < 0 or > 20 => "0 이상 20 이하",
            2 when value is < 0 or > 30 => "0 이상 30 이하",
            3 when value < 0 || TryTime(row, firstColumn, out var green) && value > green => "0 이상이고 해당 현시 녹색 이하",
            _ => null,
        };
        return problem is null ? null : Message(problem);

        string Message(string rule) => $"{row.Index + 1}현시 {PhaseCardStrip.TimeNames[field]} (초)은 {rule}여야 합니다.";
    }

    private void FocusPhaseCell(int index, int column)
    {
        if (index < 0) return;
        if (fiveLegTemplate is not null)
        {
            if (index >= fivePhases.Rows.Count) return;
            tabs.SelectedTab = phasePage;
            fivePhases.CurrentCell = fivePhases[Math.Min(column, fivePhases.ColumnCount - 1), index];
            fivePhases.Focus();
            return;
        }
        if (index >= phases.Rows.Count) return;
        tabs.SelectedTab = phasePage;
        if (!phases.Columns[column].Visible) column = 1;
        phases.CurrentCell = phases[column, index];
        RefreshPhaseBoard();
        if (column >= 5)
        {
            var prefix = Short((SignalDirection)(column - 5)) + " ";
            var tile = movementTable.Controls.OfType<MovementTile>().FirstOrDefault(tile =>
                tile.Enabled && tile.AccessibleName?.StartsWith(prefix, StringComparison.Ordinal) == true);
            if (tile?.Focus() == true) return;
        }
        phaseCards.FocusTime(index, column is >= 1 and <= 4 ? column - 1 : 0);
    }

    private static IEnumerable<Control> DescendantsOf(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var inner in DescendantsOf(child)) yield return inner;
        }
    }

    // After a calculation error, moves to the phase it is about: "N현시" in the message, or the first phase in
    // which the two named approaches move together (conflicts the engine reports by approach).
    private void LocatePhaseError(string message)
    {
        if (Regex.Match(message, @"(\d+)현시") is { Success: true } numbered && int.TryParse(numbered.Groups[1].Value, out var number))
        {
            if (fiveLegTemplate is null && message.Contains("현시 황색·전적색 합은", StringComparison.Ordinal))
            {
                FocusPhaseCell(number - 1, 2);
                return;
            }
            // CheckPhaseTimes already put the cursor on the wrong cell of that phase.
            var grid = fiveLegTemplate is null ? phases : fivePhases;
            if (grid.CurrentCell?.RowIndex == number - 1) return;
            FocusPhaseCell(number - 1, fiveLegTemplate is null ? 1 : 2);
            return;
        }
        if (fiveLegTemplate is not null || !message.Contains("현시", StringComparison.Ordinal)) return;
        var named = Directions.Where(direction => message.Contains(SignalAnalysis.DirectionName(direction), StringComparison.Ordinal)).ToArray();
        foreach (DataGridViewRow row in phases.Rows)
        {
            var moving = Directions.Where(direction => PhaseTurn(row, 5 + (int)direction) != SignalTurn.None).ToArray();
            var suspect = named.Length > 0 ? named.All(moving.Contains)
                : message.Contains("유턴", StringComparison.Ordinal) && moving.Any(direction => PhaseTurn(row, 5 + (int)direction).HasFlag(SignalTurn.UTurn));
            if (!suspect) continue;
            FocusPhaseCell(row.Index, 5 + (int)(named.Length > 0 ? named[0] : moving[0]));
            return;
        }
    }

    // One card of the movement table: rounded card with the movement drawn as an arrow and its name. Green with a
    // tick when permitted, amber for permissive or conditional movement, white when stopped,
    // and a dashed outline when the approach has no lane for it.
    private sealed class MovementTile : Control
    {
        internal enum State { None, Stopped, Allowed, Permissive, Combined, WithThrough, OnRed }

        private readonly SignalDirection source;
        private readonly SignalTurn turn;
        private readonly State state;
        private readonly string name;
        private readonly bool highlightedRight;
        private readonly bool prohibited;
        private bool hovered;
        private MotionClock? transition;
        private Appearance previous;
        internal (SignalDirection Source, SignalTurn Turn) Identity => (source, turn);
        internal Appearance Visual => new(state, highlightedRight, prohibited);

        internal readonly record struct Appearance(State State, bool HighlightedRight, bool Prohibited)
        {
            internal bool Ticked => !Prohibited && (HighlightedRight || State is State.Allowed or State.Permissive or State.Combined);

            internal (Color Fill, Color Ink) Palette => (State, HighlightedRight, Prohibited) switch
            {
                (State.Allowed, _, _) => (Color.FromArgb(0x13, 0x72, 0x56), Color.White),
                (State.Permissive, _, _) => (Theme.Tone(Color.FromArgb(0xFF, 0xF1, 0xD6)), Theme.Tone(Color.FromArgb(0x9A, 0x5B, 0x00))),
                (State.Combined, _, _) => (Theme.Tone(Color.FromArgb(0xDF, 0xF3, 0xF4)), Theme.Tone(Color.FromArgb(0x0B, 0x62, 0x6A))),
                (State.WithThrough or State.OnRed, true, _) => (Theme.Tone(Color.FromArgb(0xFF, 0xF1, 0xD6)), Theme.Tone(Color.FromArgb(0x9A, 0x5B, 0x00))),
                (State.WithThrough or State.OnRed, false, _) => (DesktopTheme.Surface, Theme.Tone(Color.FromArgb(0x9A, 0x5B, 0x00))),
                (State.Stopped, _, true) => (RightProhibitionFill, RightProhibitionInk),
                _ => (DesktopTheme.Surface, Theme.Tone(Color.FromArgb(0x5B, 0x66, 0x75))),
            };
        }

        internal void AnimateFrom(Appearance appearance)
        {
            if (appearance.State == State.None || state == State.None || appearance == Visual) return;
            previous = appearance;
            transition = new MotionClock(Invalidate, animateTabs: true, owner: this);
            transition.Start(MotionClock.Short);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) transition?.Dispose();
            base.Dispose(disposing);
        }

        internal MovementTile(SignalDirection source, SignalTurn turn, State state, string name, bool enabled, bool highlightedRight, bool prohibited)
        {
            this.source = source;
            this.turn = turn;
            this.state = state;
            this.name = name;
            this.highlightedRight = highlightedRight;
            this.prohibited = prohibited;
            Enabled = enabled;
            Dock = DockStyle.Fill;
            Margin = new Padding(4);
            TabStop = enabled;
            Cursor = enabled ? Cursors.Hand : Cursors.Default;
            AccessibleRole = AccessibleRole.CheckButton;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys keyData) => keyData == Keys.Enter || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            var card = new Rectangle(0, 0, Width - 1, Height - 1);
            var contrast = SystemInformation.HighContrast;
            if (state == State.None)
            {
                using var dashed = new Pen(Theme.Tone(Color.FromArgb(0xC5, 0xCB, 0xD4))) { DashStyle = DashStyle.Dash };
                using var path = RoundedPath(card, LogicalToDeviceUnits(8));
                graphics.DrawPath(dashed, path);
                return;
            }
            var (fill, ink) = Visual.Palette;
            var progress = transition?.At(MotionClock.Short, 0, MotionClock.Out) ?? 1;
            if (progress < 1)
            {
                var (beforeFill, beforeInk) = previous.Palette;
                fill = DesktopTheme.Blend(beforeFill, fill, progress);
                ink = DesktopTheme.Blend(beforeInk, ink, progress);
            }
            if (contrast) (fill, ink) = (state == State.Allowed ? SystemColors.Highlight : SystemColors.Window,
                state == State.Allowed ? SystemColors.HighlightText : SystemColors.WindowText);
            var border = Focused || hovered && Enabled ? Theme.Tone(Color.FromArgb(0x6C, 0x47, 0xE8)) : state == State.Stopped ? Theme.Tone(Color.FromArgb(0xD5, 0xD9, 0xE0))
                : state is State.WithThrough or State.OnRed ? Theme.Tone(Color.FromArgb(0xE6, 0xB8, 0x6A)) : fill;
            RoundedChrome.Draw(graphics, card, DeviceDpi, fill, border);
            var textHeight = Font.Height;
            var art = Math.Min(Width - 8, Height - textHeight - 8);
            if (art > 10)
                // DrawMove reaches its radius on both sides of the centre: keep the arrow above the name.
                SignalWindow.DrawMove(graphics, new PointF(Width / 2f, 4 + art / 2f), art * 0.47f, source, turn, ink,
                    dashed: state is State.Permissive or State.Combined or State.WithThrough or State.OnRed);
            CenteredText.Draw(graphics, name, Font, new Rectangle(2, Height - textHeight - 3, Width - 4, textHeight), ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (prohibited)
            {
                var size = Math.Max(8, Font.Height * .65f);
                DrawRightProhibition(graphics, new PointF(Width - size / 2 - 4, size / 2 + 4), size,
                    contrast || state == State.Allowed ? ink : RightProhibitionInk);
            }
            else if (highlightedRight || state is State.Allowed or State.Permissive or State.Combined)
            {
                // Tick in the top-right corner.
                var size = Math.Max(8, Font.Height * 0.6f);
                if (progress < 1 && !previous.Ticked) size *= .65f + .35f * (float)progress;
                var x = Width - size - 4;
                using var tick = new Pen(ink, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                graphics.DrawLines(tick, [new PointF(x, 4 + size * .55f), new PointF(x + size * .38f, 4 + size * .9f), new PointF(x + size, 4 + size * .15f)]);
            }
        }

        private static GraphicsPath RoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            var d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
