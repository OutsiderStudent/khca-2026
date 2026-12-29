using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// The points of one interchange on a plan: → below, ← above. Each direction is laid out as →, and ← is the same turned by half a circle.
internal sealed class InterchangeDrawing(FacilityTableView view) : RoadDrawing(view)
{
    private const int High = 456, Short = 368;
    private float Depth => LogicalHeight;
    private float Middle => Depth / 2;
    private float Upper => Middle + 28;

    private sealed class Way(string direction)
    {
        internal string Direction => direction;
        internal bool Back => direction == "←";
        internal int[] Points = [];
        internal int Total, Lanes = 2;
    }

    private readonly Way[] ways = [new("→"), new("←")];
    internal override int HeightFor(bool low) => low ? Short : High;
    private float LaneHeight(Way way) => Low ? way.Lanes > 3 ? 14 : way.Lanes > 2 ? 17 : 20 : way.Lanes > 3 ? 18 : 20;
    private float Edge(Way way) => Upper + way.Lanes * LaneHeight(way);
    private float W => LogicalWidth;
    private float K => Math.Clamp(W / 1326, .6f, 1.2f);
    private bool Compact => W < 1150;
    private float CardWidth => Compact ? 232 : 368;
    private float CardHeight => Low ? 80 : Compact ? 112 : 88;
    // The line of values in a wide card.
    private float Line => Low ? 41 : 47;
    private float Gutter => Low ? 8 : 16;
    // Where a ramp leaves or meets the road on the upstream half. A ramp that turns back meets it a little earlier.
    private float Gore => Math.Max(CardWidth + 40, 403 * W / 1326);
    private float Loop => Gore - 30 * K;

    private RectangleF Turn(Way way, RectangleF box) => way.Back ? new(W - box.Right, Depth - box.Bottom, box.Width, box.Height) : box;
    private static bool Merges(TableLine line) => line.T("type") == ConnectorTable.Merge;

    // The half of the drawing for a point: the first of two upstream, a single one by its type.
    private static bool Downstream(Way way, int index, TableLine line) => way.Points.Length > 1 ? index == 1 : Merges(line);
    private float Meeting(bool downstream, bool merge) => downstream == merge ? downstream ? W - Gore : Gore : downstream ? W - Loop : Loop;

    protected override void Arrange()
    {
        foreach (var way in ways)
        {
            var all = Enumerable.Range(0, View.RowCount).Where(row => View.Lines[row].T("direction") == way.Direction && View.Lines[row].Has("type")).ToArray();
            var current = Math.Max(0, Array.IndexOf(all, View.CurrentRow));
            way.Total = all.Length;
            way.Points = all.Skip(current / 2 * 2).Take(2).ToArray();
            way.Lanes = way.Points.Select(row => (int)View.Lines[row].N("lanes")).Where(lanes => lanes > 0).DefaultIfEmpty(2).First();
            var y = (Upper + Edge(way)) / 2 - 16;
            Areas.Add((Turn(way, new(W - 48, y, 32, 32)), () => Offer(way)));
            if (way.Points.Length == 0) continue;
            int first = way.Points[0], last = way.Points[^1];
            AddValue(Turn(way, new(24, y, 80, 32)), first, "main", missing: "본선");
            if (first != last) AddValue(Turn(way, new(W / 2 - 40, y, 80, 32)), last, "main", missing: "본선");
            if (ConnectorTable.After(View.Lines[last]) is { Length: > 0 } after)
                AddLabel(Turn(way, new(W - 146, y, 80, 32)), View.Table.Column("main").Display(after), derived: true);
            for (var i = 0; i < way.Points.Length; i++) AddCard(way, i);
            if (first == last) continue;
            var from = Meeting(false, Merges(View.Lines[first]));
            var names = way.Back ? $"{View.Table.RowName(first)}–{View.Table.RowName(last)}" : $"{View.Table.RowName(first)}–{View.Table.RowName(last)}";
            var distance = View.Lines[last].T("distance");
            AddValue(Turn(way, new(from + 72 * K, Middle + 2, 112, 24)), last, "distance", " m", $"{names} 거리");
            if (distance.Length > 0) Boxes[^1] = Boxes[^1] with { Text = $"{names} {Boxes[^1].Text}" };
        }
    }

    private RectangleF Card(Way way, int index)
    {
        var box = new RectangleF(Downstream(way, index, View.Lines[way.Points[index]]) ? W - 16 - CardWidth : 16, Depth - Gutter - CardHeight, CardWidth, CardHeight);
        return Turn(way, box);
    }

    private void AddCard(Way way, int index)
    {
        var row = way.Points[index];
        var card = Card(way, index);
        if (Low && Compact)
        {
            AddValue(new(card.X + 54, card.Y + 42, 60, 30), row, "ramp", missing: "–");
            AddValue(new(card.Right - 72, card.Y + 42, 60, 30), row, "length", missing: "–");
        }
        else if (Compact)
        {
            AddValue(new(card.Right - 128, card.Y + 44, 72, 28), row, "ramp", missing: "–");
            AddValue(new(card.Right - 128, card.Y + 76, 72, 28), row, "length", missing: "–");
        }
        else
        {
            AddValue(new(card.X + 54, card.Y + Line, 64, 32), row, "ramp", missing: "–");
            AddValue(new(card.Right - 96, card.Y + Line, 64, 32), row, "length", missing: "–");
        }
        Areas.Add((card, () => View.Select(row)));
    }

    // The letters go exits first, then entrances. An exit is put in after the last exit.
    private int Place(string type)
    {
        var used = View.Snapshot().Length;
        var last = Enumerable.Range(0, used).Where(row => View.Lines[row].T("type") == ConnectorTable.Diverge).DefaultIfEmpty(-1).Last();
        return type == ConnectorTable.Diverge ? last + 1 : used;
    }

    private void Offer(Way way)
    {
        var menu = MenuRenderer.Context();
        foreach (var (type, text) in new[] { (ConnectorTable.Diverge, "유출 (분류) 추가"), (ConnectorTable.Merge, "유입 (합류) 추가") })
            menu.Items.Add(new ToolStripMenuItem($"{way.Direction} {text}", null, (_, _) => View.Insert(Place(type), ("type", type), ("direction", way.Direction))));
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        var button = Device(Turn(way, new(W - 48, (Upper + Edge(way)) / 2 - 16, 32, 32)));
        menu.Show(this, button.Left, button.Bottom);
    }

    protected override void DrawRoads(Graphics g)
    {
        using (var crossing = new SolidBrush(Theme.Tone(Color.FromArgb(0xD3, 0xDE, 0xE8)))) g.FillRectangle(crossing, W / 2 - 20, 0, 40, Depth);
        foreach (var way in ways)
        {
            var state = g.Save();
            if (way.Back)
            {
                g.TranslateTransform(W, Depth);
                g.RotateTransform(180);
            }
            DrawWay(g, way);
            g.Restore(state);
            var plus = Turn(way, new(W - 48, (Upper + Edge(way)) / 2 - 16, 32, 32));
            using var fill = new SolidBrush(Color.White);
            using var line = new Pen(DesktopTheme.Accent, 1.5f);
            g.FillEllipse(fill, plus);
            g.DrawEllipse(line, plus);
            g.DrawLine(line, plus.X + 11, plus.Y + 16, plus.X + 21, plus.Y + 16);
            g.DrawLine(line, plus.X + 16, plus.Y + 11, plus.X + 16, plus.Y + 21);
        }
    }

    private void DrawWay(Graphics g, Way way)
    {
        using var road = new SolidBrush(Road);
        var edge = Edge(way);
        for (var i = 0; i < way.Points.Length; i++) DrawRamp(g, way, i, road);
        g.FillRectangle(road, 0, Upper, W, edge - Upper);
        if (Array.IndexOf(way.Points, View.CurrentRow) is >= 0 and var active)
        {
            var merge = Merges(View.Lines[View.CurrentRow]);
            var at = Meeting(Downstream(way, active, View.Lines[View.CurrentRow]), merge);
            using var influence = new SolidBrush(Color.FromArgb(0x2F, 0x62, 0x80));
            g.FillRectangle(influence, merge ? at : at - 283 * K, edge - 2 * LaneHeight(way), 283 * K, 2 * LaneHeight(way));
        }
        for (var lane = 1; lane < way.Lanes; lane++) Dashes(g, 0, Upper + lane * LaneHeight(way), W, Upper + lane * LaneHeight(way));
        for (var i = 0; i < way.Points.Length; i++)
        {
            var merge = Merges(View.Lines[way.Points[i]]);
            var at = Meeting(Downstream(way, i, View.Lines[way.Points[i]]), merge);
            Dashes(g, merge ? at : at - 200 * K, edge, merge ? at + 200 * K : at, edge);
        }
        foreach (var x in new[] { .145f, .38f, .63f, .8f })
            Flow(g, [new(x * W - 20, Upper + 10), new(x * W + 20, Upper + 10)], Color.White, 2);
        if (way.Points.Length < 2) return;
        float a = Meeting(false, Merges(View.Lines[way.Points[0]])), b = Meeting(true, Merges(View.Lines[way.Points[1]]));
        using var measure = new Pen(DesktopTheme.Muted, 1.5f);
        g.DrawLine(measure, a, Middle + 14, b, Middle + 14);
        g.DrawLine(measure, a, Middle + 8, a, Middle + 20);
        g.DrawLine(measure, b, Middle + 8, b, Middle + 20);
    }

    // The auxiliary lane and the ramp to the crossing road. The downstream half mirrors the upstream one.
    private void DrawRamp(Graphics g, Way way, int index, Brush road)
    {
        var line = View.Lines[way.Points[index]];
        var merge = Merges(line);
        var downstream = Downstream(way, index, line);
        var edge = Edge(way);
        float X(float x) => downstream ? W - x : x;
        PointF P(float x, float y) => new(X(x), y);
        float axis = edge + 10, center = W / 2 - 16;
        PointF[] lane, track, whole;
        if (merge == downstream)
        {
            lane = [P(Gore - 220 * K, edge), P(Gore - 180 * K, edge + 20), P(Gore + 1, edge + 20), P(Gore + 1, edge)];
            PointF[] curve = [P(Gore, axis), P(Gore + 115 * K, axis), P(Gore + 125 * K, Depth - 36), P(center, Depth - 18)];
            whole = Curve(curve[0], curve[1], curve[2], curve[3]);
            track = [P(Gore - 120 * K, axis), ..Curve(curve[0], curve[1], curve[2], curve[3], .9f)];
        }
        else
        {
            lane = [P(Loop + 220 * K, edge), P(Loop + 180 * K, edge + 20), P(Loop - 1, edge + 20), P(Loop - 1, edge)];
            PointF[] curve = [P(Loop, axis), P(Loop - 90 * K, axis), P(center - 150 * K, Depth - 14), P(center, Depth - 18)];
            whole = Curve(curve[0], curve[1], curve[2], curve[3]);
            track = [P(Loop + 120 * K, axis), ..Curve(curve[0], curve[1], curve[2], curve[3], .9f)];
        }
        g.FillPolygon(road, lane);
        using (var ramp = new Pen(Road, line.N("rampLanes") >= 2 ? 30 : 20) { LineJoin = LineJoin.Round }) g.DrawLines(ramp, whole);
        Flow(g, merge ? track.Reverse().ToArray() : track, merge ? Joining : Leaving, 2.5f);
    }

    protected override void DrawText(Graphics g)
    {
        foreach (var way in ways)
        {
            if (way.Total > 2)
                Write(g, $"{way.Direction} 지점 {way.Total}개 중 표에서 고른 곳을 표시합니다.", Turn(way, new(W - 330, Middle + 2, 314, 24)), DesktopTheme.Muted, TextFormatFlags.Right);
            for (var i = 0; i < way.Points.Length; i++) DrawCard(g, way.Points[i], Card(way, i));
        }
        if (ways.All(way => way.Points.Length == 0))
            Write(g, "＋를 눌러 유출·유입 지점을 추가하세요.", new(W / 2 - 200, Middle - 12, 400, 24), DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
    }

    private void DrawCard(Graphics g, int row, RectangleF card)
    {
        var line = View.Lines[row];
        var active = row == View.CurrentRow;
        var merge = Merges(line);
        DesktopTheme.Round(g, Device(card), DesktopTheme.Px(this, 10), DesktopTheme.Surface, active ? DesktopTheme.Accent : DesktopTheme.Border, active ? 2 : 1);
        var letter = new RectangleF(card.X + 12, card.Y + 11, 24, 24);
        DesktopTheme.Round(g, Device(letter), DesktopTheme.Px(this, 12), active ? DesktopTheme.Accent : DesktopTheme.Text, active ? DesktopTheme.Accent : DesktopTheme.Text);
        Write(g, View.Table.RowName(row), letter, Color.White, TextFormatFlags.HorizontalCenter);
        Write(g, merge ? "유입 (합류)" : "유출 (분류)", new(card.X + 44, card.Y + 11, 84, 24), DesktopTheme.Text);
        if (line.Grade is { } grade)
        {
            var chip = new RectangleF(card.Right - 44, card.Y + 11, 32, 24);
            var color = DesktopTheme.GradeColor(grade) ?? DesktopTheme.DisabledFill;
            DesktopTheme.Round(g, Device(chip), DesktopTheme.Px(this, 6), color, color);
            Write(g, grade, chip, DesktopTheme.Text, TextFormatFlags.HorizontalCenter);
            if (!Compact) Write(g, $"밀도 {line.Results.GetValueOrDefault("density")}", new(card.Right - 152, card.Y + 11, 100, 24), DesktopTheme.Text, TextFormatFlags.Right);
        }
        var lane = merge ? "가속차로" : "감속차로";
        if (Low && Compact)
        {
            Write(g, "연결로", new(card.X + 12, card.Y + 42, 42, 30), DesktopTheme.Muted);
            Write(g, merge ? "가속" : "감속", new(card.X + 124, card.Y + 42, 34, 30), DesktopTheme.Muted, TextFormatFlags.Right);
            return;
        }
        if (Compact)
        {
            Write(g, "연결로", new(card.X + 12, card.Y + 44, 80, 28), DesktopTheme.Muted);
            Write(g, "대/시", new(card.Right - 50, card.Y + 44, 44, 28), DesktopTheme.Muted);
            Write(g, lane, new(card.X + 12, card.Y + 76, 80, 28), DesktopTheme.Muted);
            Write(g, "m", new(card.Right - 50, card.Y + 76, 44, 28), DesktopTheme.Muted);
            return;
        }
        Write(g, "연결로", new(card.X + 12, card.Y + Line, 42, 32), DesktopTheme.Muted);
        Write(g, "대/시", new(card.X + 126, card.Y + Line, 44, 32), DesktopTheme.Muted);
        Write(g, lane, new(card.Right - 156, card.Y + Line, 54, 32), DesktopTheme.Muted, TextFormatFlags.Right);
        Write(g, "m", new(card.Right - 24, card.Y + Line, 16, 32), DesktopTheme.Muted);
    }
}
