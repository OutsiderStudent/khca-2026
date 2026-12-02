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
//  - the drop-down, the cards, the table, the movement table, the timeline and the plan all show the same phase;
//  - an input error moves to its phase and cell.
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
    private static readonly string[] PhaseTimeNames = ["녹색", "황색", "전적색", "최소 녹색"];
    private readonly TextBox[] phaseTimes = new TextBox[4];
    private readonly CheckBox permissiveMode = new() { Text = "비보호 좌회전 설정", AutoSize = true, Margin = new Padding(12, 3, 3, 3),
        AccessibleDescription = "켜면 좌회전 칸을 눌러 비보호/보호 좌회전을 바꿉니다." };

    private int SelectedPhase => phases.CurrentRow?.Index ?? (phases.Rows.Count > 0 ? 0 : -1);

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
        phaseCards.PhaseSelected += SelectPhase;
        phaseCards.AddRequested += () => Guard(AddPhase);
        phaseCards.RemoveRequested += index => Guard(() => RemovePhase(index));
        phaseCards.MoveRequested += (from, to) => Guard(() => MovePhase(from, to));
        return phaseCards.CreatePanel();
    }

    private void AddPhase()
    {
        if (phases.Rows.Count >= 12 || !phases.EndEdit()) return;
        var row = AddStage(new());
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
        var rows = Enumerable.Range(0, count).Select(i => phases.Rows[i].Cells.Cast<DataGridViewCell>().Select(cell => cell.Value).ToArray()).ToList();
        var moved = rows[from];
        rows.RemoveAt(from);
        rows.Insert(to, moved);
        loading = true;
        try
        {
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
                for (var column = 1; column < phases.ColumnCount; column++)
                    phases[column, i].Value = rows[i][column];
        }
        finally { loading = false; }
        phases.CurrentCell = phases[1, to];
        Changed();
        SetStatus($"{from + 1}현시를 {to + 1}번째로 이동");
    }

    // 2013 PhaseMovementPlan: a hint with the legend of the tile colours and the permissive toggle above the
    // movement table of the selected phase, which takes the free space of the page.
    private Control BuildMovementPanel()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var bar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(4, 2, 4, 4) };
        bar.Controls.Add(new Label { Text = "선택 현시의 이동 칸을 눌러 통행/정지를 바꾸세요.", AutoSize = true, Margin = new Padding(3, 6, 8, 3) });
        bar.Controls.Add(Legend("정지", Color.FromArgb(0xEE, 0xF0, 0xF3), Color.FromArgb(0x5B, 0x66, 0x75), null));
        bar.Controls.Add(Legend("통행", Color.FromArgb(0x13, 0x72, 0x56), Color.White, null));
        bar.Controls.Add(Legend("비보호 좌회전·우회전", Color.FromArgb(0xFF, 0xF1, 0xD6), Color.FromArgb(0x9A, 0x5B, 0x00), null));
        bar.Controls.Add(Legend("보호·비보호 겸용 좌회전", Color.FromArgb(0xDF, 0xF3, 0xF4), Color.FromArgb(0x0B, 0x62, 0x6A), null));
        bar.Controls.Add(permissiveMode);
        permissiveMode.CheckedChanged += (_, _) => RefreshMovementTable();
        panel.Controls.Add(bar, 0, 0);
        panel.Controls.Add(movementTable, 0, 1);
        movementTable.Margin = new Padding(4, 0, 4, 0);
        return panel;

        static Control Legend(string text, Color fill, Color ink, Color? border)
        {
            var chip = new Label
            {
                Text = text, AutoSize = true, BackColor = fill, ForeColor = ink, Padding = new Padding(8, 3, 8, 3),
                Margin = new Padding(4, 3, 0, 3), BorderStyle = border is null ? BorderStyle.None : BorderStyle.FixedSingle,
            };
            return chip;
        }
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
            for (var field = 0; field < phaseTimes.Length; field++)
            {
                var box = phaseTimes[field];
                if (box is null) continue;
                box.Enabled = SelectedPhase >= 0;
                var text = SelectedPhase >= 0 ? Convert.ToString(phases[field + 1, SelectedPhase].Value) ?? "" : "";
                if (box.Text != text) box.Text = text;
            }
        }
        finally { syncingPhase = false; }
        phaseCards.RefreshCards();
        RefreshMovementTable();
    }

    private PhaseCardStrip.Content PhaseCard(int index)
    {
        var row = phases.Rows[index];
        string Time(int column) => TryTime(row, column, out var value) && value >= 0 ? F(value) : "?";
        var valid = TryTime(row, 1, out var green) && green is >= .1 and <= 600 && TryTime(row, 2, out var yellow) && yellow is >= 0 and <= 20 &&
            TryTime(row, 3, out var red) && red is >= 0 and <= 30 && TryTime(row, 4, out var minimum) && minimum >= 0 && minimum <= green;
        return new($"{index + 1}현시", (graphics, box) => DrawPhaseArrows(graphics, box, row), valid);
    }

    // Arrows of the permitted movements of a phase on a small cross, like the 2013 phase preview.
    private void DrawPhaseArrows(Graphics graphics, RectangleF box, DataGridViewRow row)
    {
        var geometry = Geometry();
        var center = new PointF(box.X + box.Width / 2, box.Y + box.Height / 2);
        var radius = box.Width / 2 - 2;
        using (var road = new SolidBrush(Color.FromArgb(0xEE, 0xF0, 0xF3)))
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
            if (turns == SignalTurn.None) continue;
            var permissive = LeftMode(direction) == PermissiveLeft;
            var combined = LeftMode(direction) == CombinedLeft && turns.HasFlag(SignalTurn.Through);
            foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.UTurn })
            {
                if (!turns.HasFlag(turn)) continue;
                var rightWithoutSignal = turn == SignalTurn.Right && !UsesDedicatedRight(direction);
                var color = turn == SignalTurn.Left && permissive || rightWithoutSignal ? PermissiveInk
                    : turn == SignalTurn.Left && combined ? CombinedInk
                    : turn == SignalTurn.UTurn ? Color.FromArgb(0x6C, 0x47, 0xE8) : ProtectedInk;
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
    private static readonly Color PermissiveInk = Color.FromArgb(0xB4, 0x6A, 0x00);
    private static readonly Color CombinedInk = Color.FromArgb(0x0E, 0x7C, 0x86);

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

    // Movement table of the selected phase (the idea of the 2013 entry → exit table, in the KHCA 2026 look):
    // rows are the approaches (entry), columns the direction of travel after the move, so the through movements
    // run down the diagonal. Clicking a card toggles that movement in the phase's permission cell.
    private void RefreshMovementTable()
    {
        var geometry = Geometry();
        var sources = Directions.Where(geometry.ContainsKey).ToArray();
        var index = SelectedPhase;
        movementTable.SuspendLayout();
        while (movementTable.Controls.Count > 0) movementTable.Controls[0].Dispose();
        movementTable.ColumnStyles.Clear();
        movementTable.RowStyles.Clear();
        movementTable.ColumnCount = Directions.Length + 1;
        movementTable.RowCount = sources.Length + 1;
        movementTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, DesktopTheme.Px(movementTable, 76)));
        foreach (var _ in Directions) movementTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        movementTable.RowStyles.Add(new RowStyle(SizeType.Absolute, DesktopTheme.Px(movementTable, 26)));
        foreach (var _ in sources) movementTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / Math.Max(1, sources.Length)));
        movementTable.Controls.Add(Header("진입 → 진출", small: true), 0, 0);
        for (var column = 0; column < Directions.Length; column++)
            movementTable.Controls.Add(Header($"{Short(Directions[column])}로"), column + 1, 0);
        if (index >= 0)
        {
            var row = phases.Rows[index];
            for (var r = 0; r < sources.Length; r++)
            {
                var source = sources[r];
                movementTable.Controls.Add(Header(Short(source)), 0, r + 1);
                for (var column = 0; column < Directions.Length; column++)
                    movementTable.Controls.Add(MovementCell(row, source, Directions[column], MovementInto(source, Directions[column]), geometry[source]),
                        column + 1, r + 1);
            }
        }
        movementTable.ResumeLayout();

        static Label Header(string text, bool small = false) => new()
        {
            Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Margin = Padding.Empty,
            ForeColor = Color.FromArgb(0x5B, 0x66, 0x75), Font = small ? new Font(Control.DefaultFont.FontFamily, 7.5f) : Control.DefaultFont,
        };
    }

    private static string MovementName(SignalTurn turn) => turn switch
    {
        SignalTurn.Left => "좌회전", SignalTurn.Through => "직진", SignalTurn.Right => "우회전", _ => "유턴",
    };

    private Control MovementCell(DataGridViewRow row, SignalDirection source, SignalDirection heading, SignalTurn turn, SignalTurn[] lanes)
    {
        var column = 5 + (int)source;
        var cell = (DataGridViewComboBoxCell)row.Cells[column];
        var current = PhaseTurn(row, column);
        var exists = lanes.Any(lane => lane.HasFlag(turn));
        string? Choice(SignalTurn turns) => cell.Items.Cast<string>().FirstOrDefault(item => ParseTurn(item) == turns);
        var target = current ^ turn;
        var leftModeEditable = turn == SignalTurn.Left && exists && !traffic[LeftModeColumn, (int)source].ReadOnly;
        // With "비보호 좌회전 설정" on, a left turn switches between permissive and protected and stays permitted.
        var switchesMode = permissiveMode.Checked && leftModeEditable;
        var togglable = switchesMode || exists && Choice(target) is not null;
        var allowed = current.HasFlag(turn);
        var withThrough = turn == SignalTurn.Right && !allowed && exists && current.HasFlag(SignalTurn.Through) && !UsesDedicatedRight(source);
        var permissive = turn == SignalTurn.Left && LeftMode(source) == PermissiveLeft || turn == SignalTurn.Right && !UsesDedicatedRight(source);
        var combined = turn == SignalTurn.Left && LeftMode(source) == CombinedLeft && current.HasFlag(SignalTurn.Through);
        var state = !exists ? MovementTile.State.None
            : allowed ? (permissive ? MovementTile.State.Permissive : combined ? MovementTile.State.Combined : MovementTile.State.Allowed)
            : withThrough ? MovementTile.State.WithThrough : MovementTile.State.Stopped;
        var name = turn switch { SignalTurn.Left => "좌", SignalTurn.Through => "직", SignalTurn.Right => "우", _ => "유턴" };
        var tile = new MovementTile(source, turn, state, MovementName(turn), togglable)
        {
            AccessibleName = $"{Short(source)} {MovementName(turn)}",
            AccessibleDescription = state switch
            {
                MovementTile.State.None => "차로 없음", MovementTile.State.Allowed => "허용", MovementTile.State.Permissive => "비보호 허용",
                MovementTile.State.Combined => "보호·비보호 겸용 허용", MovementTile.State.WithThrough => "비보호 우회전 (직진과 함께)", _ => "정지",
            },
        };
        var tips = new ToolTip();
        tile.Disposed += (_, _) => tips.Dispose();
        tips.SetToolTip(tile, !exists ? "이 이동의 차로가 없습니다." :
            withThrough ? "우회전 신호가 없어 직진 녹색에 비보호로 우회전합니다. 우회전 신호는 교통량·기타 탭의 ‘우회전 운영’에서 전용신호로 지정합니다." :
            switchesMode ? "눌러서 비보호/보호 좌회전 (모든 현시에 적용)" :
            !togglable ? "이 접근로의 허용 이동 목록에 없는 조합입니다." : "눌러서 허용/정지 · 오른쪽 클릭으로 좌회전 방식");
        tile.Click += (_, _) =>
        {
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
            cell.Value = choice;
            SetStatus($"{row.Index + 1}현시 · {SignalDrawingMap.DirectionLabel(source)} {name} {(target.HasFlag(turn) ? "허용" : "정지")}");
        };
        if (leftModeEditable)
        {
            var menu = new ContextMenuStrip();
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
        {
            (int Column, string Rule, Func<double, bool> Ok)[] checks =
            [
                (1, "0.1~600초", value => value is >= .1 and <= 600),
                (2, "0~20초", value => value is >= 0 and <= 20),
                (3, "0~30초", value => value is >= 0 and <= 30),
                (4, "0 이상, 녹색 이하", value => value >= 0 && (!TryTime(row, 1, out var green) || value <= green)),
            ];
            foreach (var (column, rule, ok) in checks)
            {
                if (TryTime(row, column, out var value) && (!ranges || ok(value))) continue;
                FocusPhaseCell(row.Index, column);
                throw new InvalidDataException(ranges
                    ? $"{row.Index + 1}현시의 {phases.Columns[column].HeaderText.Replace(" (초)", "")} 시간을 확인하세요 ({rule})."
                    : $"{row.Index + 1}현시의 {phases.Columns[column].HeaderText.Replace(" (초)", "")} 시간을 숫자로 입력하세요.");
            }
        }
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
        phases.Focus();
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
    // tick when permitted, amber (dashed arrow) for a permissive left turn, pale green for a right turn that moves
    // with the through traffic, white when stopped, a dashed outline when the approach has no lane for it.
    private sealed class MovementTile : Control
    {
        internal enum State { None, Stopped, Allowed, Permissive, Combined, WithThrough }

        private readonly SignalDirection source;
        private readonly SignalTurn turn;
        private readonly State state;
        private readonly string name;
        private bool hovered;

        internal MovementTile(SignalDirection source, SignalTurn turn, State state, string name, bool enabled)
        {
            this.source = source;
            this.turn = turn;
            this.state = state;
            this.name = name;
            Enabled = enabled;
            Dock = DockStyle.Fill;
            Margin = new Padding(2);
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
                using var dashed = new Pen(Color.FromArgb(0xC5, 0xCB, 0xD4)) { DashStyle = DashStyle.Dash };
                using var path = RoundedPath(card, LogicalToDeviceUnits(8));
                graphics.DrawPath(dashed, path);
                return;
            }
            var (fill, ink) = state switch
            {
                State.Allowed => (Color.FromArgb(0x13, 0x72, 0x56), Color.White),
                State.Permissive => (Color.FromArgb(0xFF, 0xF1, 0xD6), Color.FromArgb(0x9A, 0x5B, 0x00)),
                State.Combined => (Color.FromArgb(0xDF, 0xF3, 0xF4), Color.FromArgb(0x0B, 0x62, 0x6A)),
                // A right turn without its own signal is permissive: the permissive colour, outlined, not ticked.
                State.WithThrough => (Color.White, Color.FromArgb(0x9A, 0x5B, 0x00)),
                _ => (Color.White, Color.FromArgb(0x5B, 0x66, 0x75)),
            };
            if (contrast) (fill, ink) = (state == State.Allowed ? SystemColors.Highlight : SystemColors.Window,
                state == State.Allowed ? SystemColors.HighlightText : SystemColors.WindowText);
            var border = Focused || hovered && Enabled ? Color.FromArgb(0x6C, 0x47, 0xE8) : state == State.Stopped ? Color.FromArgb(0xD5, 0xD9, 0xE0)
                : state == State.WithThrough ? Color.FromArgb(0xE6, 0xB8, 0x6A) : fill;
            RoundedChrome.Draw(graphics, card, DeviceDpi, fill, border);
            var textHeight = Font.Height;
            var art = Math.Min(Width - 8, Height - textHeight - 8);
            if (art > 10)
                // DrawMove reaches its radius on both sides of the centre: keep the arrow above the name.
                SignalWindow.DrawMove(graphics, new PointF(Width / 2f, 4 + art / 2f), art * 0.42f, source, turn, ink,
                    dashed: state is State.Permissive or State.Combined or State.WithThrough);
            TextRenderer.DrawText(graphics, name, Font, new Rectangle(2, Height - textHeight - 3, Width - 4, textHeight), ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (state is State.Allowed or State.Permissive or State.Combined)
            {
                // Tick in the top-right corner.
                var size = Math.Max(8, Font.Height * 0.6f);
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
