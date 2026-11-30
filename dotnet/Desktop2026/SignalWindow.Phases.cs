using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Phase input in the manner of the KHCM 2013 editor (dotnet/Desktop/SignalLayoutEditor.cs, SignalPhaseTiming.cs,
// SignalPhaseOverview.cs, PhaseMovementPlan.cs), on top of the 2026 phase table:
//  - "편집할 현시" drop-down, the phase cards of all phases, the count of phases in use and the cycle;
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

    private Control BuildPhaseHeader(FlowLayoutPanel actions)
    {
        var caption = new Label { Text = "편집할 현시", AutoSize = true, Margin = new Padding(3, 8, 4, 3) };
        actions.Controls.Add(caption);
        actions.Controls.Add(phasePicker);
        actions.Controls.SetChildIndex(caption, 0);
        actions.Controls.SetChildIndex(phasePicker, 1);
        phasePicker.Margin = new Padding(0, 4, 12, 3);
        phasePicker.SelectedIndexChanged += (_, _) =>
        {
            if (!syncingPhase && phasePicker.SelectedIndex >= 0) SelectPhase(phasePicker.SelectedIndex);
        };
        phaseCards = new PhaseCardStrip(() => phases.Rows.Count, PhaseCard, () => SelectedPhase) { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        phaseCards.PhaseSelected += SelectPhase;
        return phaseCards;
    }

    private Control BuildMovementPanel()
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label
        {
            Text = "선택 현시의 이동 · 행은 진입, 열은 진출 접근로(SB>NB 직진). 눌러서 허용(녹색)/정지, 좌회전 오른쪽 클릭으로 비보호(주황)", AutoSize = true, MaximumSize = new Size(284, 0),
            Margin = new Padding(8, 0, 8, 4), ForeColor = SystemColors.GrayText,
        }, 0, 0);
        panel.Controls.Add(movementTable, 0, 1);
        return panel;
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
        string Time(int column) => TryTime(row, column, out var value) && value >= 0 ? F(value) : "?";
        var valid = TryTime(row, 1, out var green) && green is >= .1 and <= 600 && TryTime(row, 2, out var yellow) && yellow is >= 0 and <= 20 &&
            TryTime(row, 3, out var red) && red is >= 0 and <= 30 && TryTime(row, 4, out var minimum) && minimum >= 0 && minimum <= green;
        return new($"{index + 1}현시", $"녹색 {Time(1)} · 황색 {Time(2)}", $"전적색 {Time(3)} · 최소 {Time(4)}",
            (graphics, box) => DrawPhaseArrows(graphics, box, row), valid);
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
            var permissive = LeftMode(direction) == PermissiveLeft || LeftMode(direction) == CombinedLeft && turns.HasFlag(SignalTurn.Through);
            foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.UTurn })
            {
                if (!turns.HasFlag(turn)) continue;
                DrawMove(graphics, center, radius, direction, turn,
                    turn == SignalTurn.Left && permissive ? Color.FromArgb(0xB4, 0x6A, 0x00) : turn == SignalTurn.UTurn ? Color.FromArgb(0x6C, 0x47, 0xE8)
                        : Color.FromArgb(0x13, 0x72, 0x56), dashed: turn == SignalTurn.Left && permissive);
            }
            // Right turns that move with the through traffic (no dedicated right signal).
            if (turns.HasFlag(SignalTurn.Through) && !turns.HasFlag(SignalTurn.Right) && !UsesDedicatedRight(direction) &&
                geometry[direction].Any(t => t.HasFlag(SignalTurn.Right)))
                DrawMove(graphics, center, radius, direction, SignalTurn.Right, Color.FromArgb(0x13, 0x72, 0x56), dashed: false, faint: true);
        }
    }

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
            var middle = new PointF(center.X + right.X * lane, center.Y + right.Y * lane);
            var end = new PointF(center.X + exitHeading.X * radius + exitRight.X * lane, center.Y + exitHeading.Y * radius + exitRight.Y * lane);
            graphics.DrawLines(pen, [start, middle, end]);
        }
        graphics.SmoothingMode = smoothing;
    }

    // 2013 approach order of the movement table (SignalTopology: SB, WB, NB, EB) and its short names.
    private static readonly SignalDirection[] TableOrder =
        [SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound, SignalDirection.Eastbound];

    private static string Short(SignalDirection direction) => direction switch
    {
        SignalDirection.Northbound => "NB", SignalDirection.Southbound => "SB", SignalDirection.Eastbound => "EB", _ => "WB",
    };

    // The 2013 "현시를 선택해주십시오" table for the selected phase: rows are the approaches the traffic enters by,
    // columns the leg it leaves by (named after that leg's approach, as in 2013: SB>NB is straight ahead), the
    // approach names on the diagonal. Clicking a tile toggles that movement in the phase's permission cell.
    private void RefreshMovementTable()
    {
        var geometry = Geometry();
        var legs = TableOrder.Where(geometry.ContainsKey).ToArray();
        var index = SelectedPhase;
        movementTable.SuspendLayout();
        while (movementTable.Controls.Count > 0) movementTable.Controls[0].Dispose();
        movementTable.ColumnStyles.Clear();
        movementTable.RowStyles.Clear();
        var count = Math.Max(1, legs.Length);
        movementTable.ColumnCount = count;
        movementTable.RowCount = count;
        for (var i = 0; i < count; i++)
        {
            movementTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / count));
            movementTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / count));
        }
        if (index >= 0)
        {
            var row = phases.Rows[index];
            for (var r = 0; r < legs.Length; r++)
                for (var c = 0; c < legs.Length; c++)
                {
                    var source = legs[r];
                    // Leaving by the leg of approach legs[c] means heading the opposite way to that approach.
                    var turn = r == c ? SignalTurn.UTurn : MovementInto(source, Opposite(legs[c]));
                    movementTable.Controls.Add(MovementCell(row, source, legs[c], turn, geometry[source]), c, r);
                }
        }
        movementTable.ResumeLayout();
    }

    private Control MovementCell(DataGridViewRow row, SignalDirection source, SignalDirection exitLeg, SignalTurn turn, SignalTurn[] lanes)
    {
        var column = 5 + (int)source;
        var cell = (DataGridViewComboBoxCell)row.Cells[column];
        var current = PhaseTurn(row, column);
        var exists = lanes.Any(lane => lane.HasFlag(turn));
        string? Choice(SignalTurn turns) => cell.Items.Cast<string>().FirstOrDefault(item => ParseTurn(item) == turns);
        var target = current ^ turn;
        var togglable = exists && Choice(target) is not null;
        var allowed = current.HasFlag(turn);
        var withThrough = turn == SignalTurn.Right && !allowed && exists && current.HasFlag(SignalTurn.Through) && !UsesDedicatedRight(source);
        var permissive = turn == SignalTurn.Left && (LeftMode(source) == PermissiveLeft || LeftMode(source) == CombinedLeft && current.HasFlag(SignalTurn.Through));
        var state = !exists ? MovementTile.State.None : allowed ? (permissive ? MovementTile.State.Permissive : MovementTile.State.Allowed)
            : withThrough ? MovementTile.State.WithThrough : MovementTile.State.Stopped;
        var name = turn switch { SignalTurn.Left => "좌", SignalTurn.Through => "직", SignalTurn.Right => "우", _ => "유턴" };
        var label = source == exitLeg ? Short(source) : $"{Short(source)}>{Short(exitLeg)}";
        var tile = new MovementTile(source, turn, state, label, togglable, diagonal: source == exitLeg)
        {
            AccessibleName = $"{Short(source)} → {Short(exitLeg)} ({name})",
            AccessibleDescription = state switch
            {
                MovementTile.State.None => "차로 없음", MovementTile.State.Allowed => "허용", MovementTile.State.Permissive => "비보호 허용",
                MovementTile.State.WithThrough => "직진과 함께 이동", _ => "정지",
            },
        };
        var tips = new ToolTip();
        tile.Disposed += (_, _) => tips.Dispose();
        tips.SetToolTip(tile, !exists ? "이 이동의 차로가 없습니다." :
            withThrough ? "전용신호가 아닌 우회전은 직진과 함께 이동합니다." :
            !togglable ? "이 접근로의 허용 이동 목록에 없는 조합입니다." : "눌러서 허용/정지");
        tile.Click += (_, _) =>
        {
            if (!togglable || Choice(target) is not { } choice) return;
            if (!phases.EndEdit()) return;
            cell.Value = choice;
            SetStatus($"{row.Index + 1}현시 · {SignalAnalysis.DirectionName(source)} {name} {(target.HasFlag(turn) ? "허용" : "정지")}");
        };
        if (turn == SignalTurn.Left && exists && !traffic[LeftModeColumn, (int)source].ReadOnly)
        {
            var menu = new ContextMenuStrip();
            foreach (var mode in new[] { ProtectedLeft, PermissiveLeft, CombinedLeft })
            {
                var item = new ToolStripMenuItem(mode == ProtectedLeft ? "보호 좌회전" : mode == PermissiveLeft ? "비보호 좌회전" : "보호·비보호 겸용")
                    { Checked = LeftMode(source) == mode };
                item.Click += (_, _) =>
                {
                    traffic[LeftModeColumn, (int)source].Value = mode;
                    SetStatus($"{SignalAnalysis.DirectionName(source)} 좌회전 방식: {mode} (모든 현시에 적용)");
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
            tabs.SelectedTab = importedPage;
            if (DescendantsOf(importedPage).OfType<TabControl>().FirstOrDefault() is { } sections &&
                sections.TabPages.Cast<TabPage>().FirstOrDefault(page => page.Text == "현시 시간·이동") is { } phasePageOfFive)
                sections.SelectedTab = phasePageOfFive;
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

    // One tile of the 2013 movement table: a light square with a dark icon of the movement and its "SB>WB"
    // label; green when permitted, amber for a permissive left turn, pale green for a right turn that moves
    // with the through traffic, grey when the approach has no lane for it. Diagonal tiles carry the approach name
    // and, where there is a U-turn lane, toggle the U-turn.
    private sealed class MovementTile : Control
    {
        internal enum State { None, Stopped, Allowed, Permissive, WithThrough }

        private readonly SignalDirection source;
        private readonly SignalTurn turn;
        private readonly State state;
        private readonly string label;
        private readonly bool diagonal;
        private bool hovered;

        internal MovementTile(SignalDirection source, SignalTurn turn, State state, string label, bool enabled, bool diagonal)
        {
            this.source = source;
            this.turn = turn;
            this.state = state;
            this.label = label;
            this.diagonal = diagonal;
            Enabled = enabled;
            Dock = DockStyle.Fill;
            Margin = new Padding(3);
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
            graphics.Clear(Parent?.BackColor ?? SystemColors.Control);
            var contrast = SystemInformation.HighContrast;
            var side = Math.Min(Width, Height) - 1;
            var tile = new Rectangle((Width - side) / 2, (Height - side) / 2, side, side);
            var (fill, icon) = state switch
            {
                State.Allowed => (Color.FromArgb(0xE3, 0xF4, 0xEC), Color.FromArgb(0x13, 0x72, 0x56)),
                State.Permissive => (Color.FromArgb(0xFF, 0xF4, 0xE0), Color.FromArgb(0xB4, 0x6A, 0x00)),
                State.WithThrough => (Color.FromArgb(0xF1, 0xF8, 0xF4), Color.FromArgb(0x7A, 0xA8, 0x95)),
                State.Stopped => (Color.FromArgb(0xF7, 0xF7, 0xF7), Color.FromArgb(0x6E, 0x6E, 0x6E)),
                _ => (Color.FromArgb(0xD0, 0xD0, 0xD0), Color.FromArgb(0xD0, 0xD0, 0xD0)),
            };
            if (diagonal && state is State.None) fill = Color.FromArgb(0xFB, 0xFB, 0xFB);
            if (contrast) (fill, icon) = (SystemColors.Window, SystemColors.WindowText);
            var edge = Focused ? Color.FromArgb(0x6C, 0x47, 0xE8) : hovered && Enabled ? icon : Color.FromArgb(0xBD, 0xBD, 0xBD);
            using (var brush = new SolidBrush(fill)) graphics.FillRectangle(brush, tile);
            using (var pen = new Pen(edge, Focused ? 2 : 1)) graphics.DrawRectangle(pen, tile);
            var small = new Font(Font.FontFamily, Math.Max(6.5f, Font.Size - 1.5f));
            try
            {
                if (diagonal)
                {
                    using var big = new Font(Font.FontFamily, Math.Max(9, side / 5f), FontStyle.Bold, GraphicsUnit.Pixel);
                    var name = new Rectangle(tile.X, tile.Y, tile.Width, state == State.None ? tile.Height : tile.Height * 2 / 3);
                    TextRenderer.DrawText(graphics, label, big, name, contrast ? SystemColors.GrayText : Color.FromArgb(0xC8, 0xC8, 0xC8),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    if (state == State.None) return;
                }
                if (state == State.None) return;
                var labelHeight = small.Height + 2;
                var box = Math.Min(side * 0.5f, side - labelHeight - 10);
                if (diagonal) box = Math.Min(box, side * 0.36f);
                var square = new RectangleF(tile.X + (side - box) / 2, diagonal ? tile.Y + side * 0.5f : tile.Y + (side - labelHeight - box) / 2 + 2, box, box);
                if (box > 10)
                {
                    using (var brush = new SolidBrush(icon)) graphics.FillRectangle(brush, square);
                    SignalWindow.DrawMove(graphics, new PointF(square.X + box / 2, square.Y + box / 2), box * 0.36f, source, turn,
                        Color.White, dashed: state == State.Permissive);
                }
                if (!diagonal)
                    TextRenderer.DrawText(graphics, label, small, new Rectangle(tile.X, tile.Bottom - labelHeight - 2, tile.Width, labelHeight),
                        contrast ? SystemColors.WindowText : Color.FromArgb(0x33, 0x33, 0x33),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            finally { small.Dispose(); }
        }
    }
}
