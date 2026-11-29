using System.Drawing.Drawing2D;

namespace Khcm.Desktop;

internal sealed class PhaseMovementPlan : UserControl
{
    private static readonly PointF[] Bearings =
    [
        new(0, 1), new(-0.707f, 0.707f), new(-1, 0), new(-0.707f, -0.707f),
        new(0, -1), new(0.707f, -0.707f), new(1, 0), new(0.707f, 0.707f),
    ];
    private static readonly string[] States = ["정지", "통행", "비보호 좌회전"];
    private readonly CheckBox permissive = new() { Appearance = Appearance.Button, Text = "비보호 좌회전 설정", AutoSize = true };
    private readonly TabControl vehicleTabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage generalPage = new("일반차량");
    private readonly TabPage busPage = new("중앙버스");
    private readonly MovementTile?[,] generalTiles = new MovementTile?[8, 8];
    private readonly MovementTile?[,] busTiles = new MovementTile?[8, 4];
    private readonly Func<int, bool> active;
    private readonly Func<int, int, bool> isLeftTurn;
    private int selectedPhase;

    internal int[][,] General { get; }
    internal bool[][,] Bus { get; }
    internal event EventHandler? MovementsChanged;

    internal PhaseMovementPlan(int[][,] general, bool[][,] bus, Func<int, bool> active, Func<int, int, bool> isLeftTurn)
    {
        this.active = active;
        this.isLeftTurn = isLeftTurn;
        General = general.Select(value => (int[,])value.Clone()).ToArray();
        Bus = bus.Select(value => (bool[,])value.Clone()).ToArray();

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(3) };
        bar.Controls.AddRange([
            new Label { Text = "화살표를 눌러 이동을 설정하세요.", AutoSize = true, Margin = new Padding(3, 6, 6, 0) },
            Legend("정지", Color.WhiteSmoke), Legend("통행", Color.Honeydew),
            Legend("비보호 좌회전", Color.LemonChiffon), permissive,
        ]);
        vehicleTabs.TabPages.AddRange([generalPage, busPage]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(bar, 0, 0);
        layout.Controls.Add(vehicleTabs, 0, 1);
        Controls.Add(layout);
        permissive.CheckedChanged += (_, _) => RefreshTiles();
        vehicleTabs.SelectedIndexChanged += (_, _) => permissive.Visible = vehicleTabs.SelectedTab == generalPage;
        RefreshTopology();
    }

    internal void SelectPhase(int index)
    {
        selectedPhase = index;
        RefreshTiles();
    }

    internal void RefreshTopology()
    {
        Array.Clear(generalTiles);
        Array.Clear(busTiles);
        var directions = Enumerable.Range(0, SignalTopology.Directions.Length).Where(active).ToArray();
        ReplaceGrid(generalPage, BuildGrid(false, directions));
        ReplaceGrid(busPage, BuildGrid(true, directions));
        RefreshTiles();
    }

    private static void ReplaceGrid(TabPage page, Control grid)
    {
        if (page.Controls.Count > 0) page.Controls[0].Dispose();
        page.Controls.Add(grid);
    }

    private void RefreshTiles()
    {
        if (selectedPhase < 0) return;
        for (var row = 0; row < 8; row++)
        {
            for (var col = 0; col < 8; col++)
                generalTiles[row, col]?.UpdateState(General[selectedPhase][row, col],
                    !permissive.Checked || isLeftTurn(row, col));
            for (var col = 0; col < 4; col++)
                busTiles[row, col]?.UpdateState(Bus[selectedPhase][row, col] ? 1 : 0, true);
        }
        MovementsChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void DrawPhasePreview(Graphics graphics, int phase, PointF center, float radius)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var allowed = new Pen(Color.DarkGreen, 1.5f);
        using var permissiveTurn = new Pen(Color.SaddleBrown, 1.5f) { DashStyle = DashStyle.Dash };
        using var transit = new Pen(Color.RoyalBlue, 1.35f);
        using var arrow = new AdjustableArrowCap(3, 4);
        allowed.CustomEndCap = permissiveTurn.CustomEndCap = transit.CustomEndCap = arrow;
        for (var source = 0; source < Bearings.Length; source++)
        {
            if (!active(source)) continue;
            for (var destination = 0; destination < Bearings.Length; destination++)
            {
                var state = General[phase][source, destination];
                if (source != destination && active(destination) && state != 0)
                    DrawPath(graphics, state == SignalTopology.PermissiveLeft ? permissiveTurn : allowed, center, radius, source, destination);
            }
            for (var column = 0; column < 4; column++)
            {
                var destination = SignalTopology.BusDestination(source, column);
                if (Bus[phase][source, column] && active(destination))
                    DrawPath(graphics, transit, center, radius * 0.75f, source, destination);
            }
        }
    }

    private static void DrawPath(Graphics graphics, Pen pen, PointF center, float radius, int source, int destination)
    {
        var start = Bearings[source];
        var end = Bearings[destination];
        graphics.DrawLines(pen,
        [
            new PointF(center.X - start.X * radius, center.Y - start.Y * radius),
            center,
            new PointF(center.X - end.X * radius, center.Y - end.Y * radius),
        ]);
    }

    private Control BuildGrid(bool transit, int[] directions)
    {
        if (directions.Length < 2)
            return new Label { Text = "접근로·차로 설정 탭에서 접근로를 추가하세요.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        var count = directions.Length;
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = count + 1, RowCount = count + 1, Padding = new Padding(4) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(Header("진입 → 진출"), 0, 0);
        for (var col = 0; col < count; col++)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / count));
            table.Controls.Add(Header(SignalTopology.Directions[directions[col]]), col + 1, 0);
        }
        for (var row = 0; row < count; row++)
        {
            var source = directions[row];
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / count));
            table.Controls.Add(Header(SignalTopology.Directions[source]), 0, row + 1);
            for (var col = 0; col < count; col++)
            {
                var destination = directions[col];
                var column = transit
                    ? Enumerable.Range(0, 4).FirstOrDefault(candidate => SignalTopology.BusDestination(source, candidate) == destination, -1)
                    : destination;
                if (destination == source || column < 0)
                {
                    table.Controls.Add(Header("—"), col + 1, row + 1);
                    continue;
                }

                var cell = new MovementTile(source, destination);
                if (transit)
                {
                    busTiles[source, column] = cell;
                    cell.Click += (_, _) =>
                    {
                        Bus[selectedPhase][source, column] = !Bus[selectedPhase][source, column];
                        RefreshTiles();
                    };
                }
                else
                {
                    generalTiles[source, column] = cell;
                    BindGeneralTile(cell, source, destination);
                }
                table.Controls.Add(cell, col + 1, row + 1);
            }
        }
        return table;
    }

    private void BindGeneralTile(MovementTile cell, int source, int destination)
    {
        void SetState(int state)
        {
            General[selectedPhase][source, destination] = state;
            RefreshTiles();
        }
        cell.Click += (_, _) =>
        {
            var current = General[selectedPhase][source, destination];
            var next = permissive.Checked
                ? (current == SignalTopology.PermissiveLeft ? 0 : SignalTopology.PermissiveLeft)
                : (current == 0 ? 1 : 0);
            SetState(next);
        };

        var options = new ContextMenuStrip();
        for (var i = 0; i < States.Length; i++)
        {
            var state = i;
            options.Items.Add(States[i], null, (_, _) => SetState(state));
        }
        options.Opening += (_, _) =>
            options.Items[SignalTopology.PermissiveLeft].Enabled = isLeftTurn(source, destination);
        cell.ContextMenuStrip = options;
        cell.Disposed += (_, _) => options.Dispose();
    }

    private static Label Legend(string title, Color color) => new()
    {
        Text = title, BackColor = color, Padding = new Padding(7, 3, 7, 3),
        Margin = new Padding(5, 1, 0, 0), AutoSize = true,
    };

    private static Label Header(string title) => new()
    {
        Text = title, Dock = DockStyle.Fill, AutoSize = true, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.DimGray,
    };

    private sealed class MovementTile : RoundedButton
    {
        private readonly int source;
        private readonly int destination;
        private int state;

        internal MovementTile(int source, int destination)
        {
            this.source = source;
            this.destination = destination;
            AccessibleName = $"{SignalTopology.Directions[source]} → {SignalTopology.Directions[destination]}";
            Dock = DockStyle.Fill;
            Margin = new Padding(2);
            UseVisualStyleBackColor = false;
        }

        internal void UpdateState(int state, bool editable)
        {
            Enabled = editable;
            this.state = state;
            BackColor = state switch
            {
                1 => Color.Honeydew, 2 => Color.LemonChiffon, _ => Color.WhiteSmoke,
            };
            AccessibleDescription = States[Math.Clamp(state, 0, States.Length - 1)];
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var radius = Math.Min(ClientSize.Width - 10, ClientSize.Height - 8) * 0.37f;
            if (radius < 3) return;
            var center = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var arrow = new AdjustableArrowCap(3, 4);
            var color = !Enabled ? Color.Gray : state switch
            {
                1 => Color.DarkGreen,
                2 => Color.SaddleBrown,
                _ => Color.FromArgb(73, 84, 96),
            };
            using var pen = new Pen(color, 2)
                { CustomEndCap = arrow, LineJoin = LineJoin.Round };
            DrawPath(e.Graphics, pen, center, radius, source, destination);
        }
    }
}
