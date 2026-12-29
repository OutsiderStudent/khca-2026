using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// The route of the selected row in the direction of travel, with the level of each section under it.
// 상행 is drawn from right to left, so the two directions of a road are told apart.
internal sealed class CorridorDrawing(FacilityTableView view) : RoadDrawing(view)
{
    private const float Edge = 24, Roof = 66, Floor = 114, Middle = 90, Least = 96;
    private static readonly Color Ahead = Color.FromArgb(0xF2, 0xC1, 0x4E);
    private sealed record Part(int Row, float X, float Width)
    {
        public float Center => X + Width / 2;
    }

    // In the order of travel from the left. Turn gives the place on the screen.
    private readonly List<Part> parts = [];
    private bool back;
    private RectangleF Turn(RectangleF box) => back ? new(LogicalWidth - box.Right, box.Y, box.Width, box.Height) : box;

    private static readonly (string Type, Color Ink, float Width)[] Blocks =
        [(CorridorTable.Basic, Road, 82), (CorridorTable.Merge, Joining, 58), (CorridorTable.Diverge, Leaving, 58), (CorridorTable.Weaving, Color.FromArgb(0xB7, 0x9B, 0xF2), 70), (CorridorTable.Side, Color.FromArgb(0xB9, 0xC3, 0xCC), 96)];
    // A block is a new section of a type, or the section at a place of the route.
    private (string Type, int From)? held;
    private bool dragging;
    private Point pressed;
    private PointF pointer;

    internal override int HeightFor(bool low) => 236;

    private IEnumerable<(string Type, Color Ink, RectangleF Bounds)> Palette()
    {
        var x = LogicalWidth - Edge - Blocks.Sum(block => block.Width) - 6 * (Blocks.Length - 1);
        foreach (var (type, ink, width) in Blocks)
        {
            yield return (type, ink, new(x, 7, width, 26));
            x += width + 6;
        }
    }

    protected override void Arrange()
    {
        parts.Clear();
        // An empty row below a route goes on with it.
        var group = Enumerable.Range(0, View.CurrentRow + 1).Reverse().Select(i => View.Lines[i]).FirstOrDefault(line => line.Applied.Count > 0)?.Group ??
            View.Lines.FirstOrDefault(line => line.Applied.Count > 0)?.Group;
        var rows = Enumerable.Range(0, View.Lines.Length).Where(i => View.Lines[i].Applied.Count > 0 && View.Lines[i].Group == group).ToArray();
        back = rows.Length > 0 && View.Lines[rows[0]].T("direction") == CorridorTable.Upward;
        if (rows.Length == 0) return;
        Areas.Add((new(Edge, 7, 92, 26), ChooseDirection));
        double Length(int row) => View.Lines[row].Has("length") ? View.Lines[row].N("length") : 500;
        // Every section keeps room for its values. A longer one takes more of the rest.
        float all = LogicalWidth - 2 * Edge, least = Math.Min(Least, all / rows.Length), x = Edge;
        var total = rows.Sum(Length);
        foreach (var row in rows)
        {
            var width = least + (float)((all - least * rows.Length) * Length(row) / total);
            var part = new Part(row, x, width);
            parts.Add(part);
            x += width;
            Areas.Add((Turn(new(part.X, 36, width, 192)), () => View.Select(row)));
            if (width < 60) continue;
            void Value(string key, float center, float size, string missing, Color? ink = null, string unit = "") =>
                AddValue(Turn(new(center - size / 2, 158, size, 28)), row, key, unit, missing, ink);
            var box = Math.Min(80, width - 8);
            switch (View.Lines[row].T("type"))
            {
                case CorridorTable.Merge: Value("entry", part.Center, box, "유입", JoiningInk); break;
                case CorridorTable.Diverge: Value("exit", part.Center, box, "유출", LeavingInk); break;
                case CorridorTable.Weaving or CorridorTable.Side:
                    var half = Math.Min(64, width / 2 - 4);
                    Value("entry", part.Center - half / 2 - 2, half, "유입", JoiningInk);
                    Value("exit", part.Center + half / 2 + 2, half, "유출", LeavingInk);
                    break;
                case CorridorTable.Basic: Value("length", part.Center, box, "길이", null, " m"); break;
            }
        }
    }

    protected override void DrawRoads(Graphics g)
    {
        if (back)
        {
            g.TranslateTransform(LogicalWidth, 0);
            g.ScaleTransform(-1, 1);
        }
        using var road = new SolidBrush(Road);
        g.FillRectangle(road, 0, Roof, LogicalWidth, Floor - Roof);
        using var queue = new HatchBrush(HatchStyle.WideUpwardDiagonal, Color.FromArgb(0xE9, 0x70, 0x7F), Road);
        using var edge = new Pen(Color.White, 2);
        PointF P(float x, float y) => new(x, y);
        foreach (var part in parts)
        {
            var line = View.Lines[part.Row];
            // The queue stands at the downstream end of a section.
            var length = part.Width * (float)Math.Clamp(line.Queue, 0, 1);
            if (length > 0) g.FillRectangle(queue, part.X + part.Width - length, Roof, length, Floor - Roof);
            // A ramp keeps its slope in a narrow section.
            var k = Math.Min(1, part.Width / Least);
            switch (line.T("type"))
            {
                case CorridorTable.Merge: Ramp(part.X + part.Width * .2f, 1, k, Joining); break;
                case CorridorTable.Diverge: Ramp(part.X + part.Width * .8f, -1, k, Leaving); break;
                case CorridorTable.Weaving:
                    float a = part.X + 30 * k, b = part.X + part.Width - 30 * k;
                    g.FillPolygon(road, (PointF[])[P(a - 24 * k, 146), P(a + 8 * k, Floor - 1), P(b - 8 * k, Floor - 1), P(b + 24 * k, 146), P(b + 10 * k, 153), P(b - 14 * k, 128), P(a + 14 * k, 128), P(a - 10 * k, 153)]);
                    if (k > .6f)
                    {
                        Flow(g, [P(a - 16 * k, 148), P(a + 12 * k, 121), P(part.Center - 6, 121)], Joining, 2.5f);
                        Flow(g, [P(part.Center + 4, 121), P(b - 12 * k, 121), P(b + 14 * k, 147)], Leaving, 2.5f);
                    }
                    break;
                // A collector road runs beside the mainline.
                case CorridorTable.Side: g.FillRectangle(road, part.X + 4 * k, 122, part.Width - 8 * k, 26); break;
            }
        }
        foreach (var part in parts.Skip(1)) g.DrawLine(edge, part.X, Roof - 6, part.X, Floor + 6);
        // The direction of travel, on both sides of the volume where a section has the room and at both ends of the road.
        foreach (var part in parts.Where(part => part.Width >= 170))
            foreach (var side in new[] { -1, 1 })
                Flow(g, [P(part.Center + side * (part.Width / 4 + 14) - 17, Middle), P(part.Center + side * (part.Width / 4 + 14) + 17, Middle)], Color.White, 2.5f);
        foreach (var x in new[] { 6f, LogicalWidth - Edge + 5 }) Flow(g, [P(x - 2, Middle), P(x + 12, Middle)], Ahead, 3);

        void Ramp(float nose, int side, float k, Color color)
        {
            g.FillPolygon(road, (PointF[])[P(nose - side * 52 * k, 146), P(nose, Floor - 1), P(nose + side * 46 * k, Floor - 1), P(nose + side * 46 * k, 126), P(nose + side * 4 * k, 126), P(nose - side * 36 * k, 153)]);
            if (k <= .6f) return;
            PointF[] path = [P(nose - side * 42 * k, 147), P(nose, 119), P(nose + side * 40 * k, 119)];
            if (side < 0) Array.Reverse(path);
            Flow(g, path, color, 2.5f);
        }
    }

    protected override void DrawText(Graphics g)
    {
        var palette = Palette().ToArray();
        var left = palette[0].Bounds.X - Edge;
        if (left > 560) Write(g, "블록을 도로로 끌어 넣기", new(palette[0].Bounds.X - 158, 8, 150, 24), DesktopTheme.Muted, TextFormatFlags.Right);
        foreach (var (type, ink, bounds) in palette) DrawBlock(g, type, ink, bounds, false);
        if (parts.Count == 0)
        {
            Write(g, "위의 블록을 여기로 끌어 놓아 노선을 시작하세요. 첫 블록이 가장 상류입니다.", new(Edge, 78, LogicalWidth - 2 * Edge, 24), Color.White, TextFormatFlags.HorizontalCenter);
            Write(g, "분석한 구간이 있으면 '분석한 구간으로 노선 만들기'를 누르세요.", new(Edge, 132, LogicalWidth - 2 * Edge, 24), DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
            return;
        }
        var queued = parts.Any(part => View.Lines[part.Row].Queue > 0);
        var first = View.Lines[parts[0].Row];
        var way = first.T("direction");
        var chip = Device(new(Edge, 7, 92, 26));
        DesktopTheme.Round(g, chip, chip.Height / 2, way.Length > 0 ? DesktopTheme.Accent : DesktopTheme.Surface, way.Length > 0 ? DesktopTheme.Accent : DesktopTheme.InputBorder);
        Write(g, way.Length == 0 ? "방향 선택 →" : back ? $"← {way}" : $"{way} →", new(Edge, 7, 92, 26), way.Length > 0 ? Color.White : DesktopTheme.Text, TextFormatFlags.HorizontalCenter, true);
        Write(g, first.T("route").Length > 0 ? first.T("route") : first.Name, new(Edge + 100, 8, Math.Min(left - 100, 160), 24), DesktopTheme.Text, bold: true);
        if (left > 820) Write(g, (queued ? "빗금은 15분 뒤 대기행렬 · " : "") + "도로 위 숫자는 본선(대/시)", new(Edge + 264, 8, left - 440, 24), DesktopTheme.Muted);
        foreach (var part in parts)
        {
            var line = View.Lines[part.Row];
            var wide = part.Width >= 60;
            if (part.Width >= 22) Write(g, wide ? $"{part.Row + 1} {(line.Has("name") ? line.T("name") : line.T("type"))}" : $"{part.Row + 1}",
                Turn(new(part.X + 2, 38, part.Width - 4, 24)), DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
            if (wide && line.Has("main") && !line.Unused.Contains("main"))
            {
                var label = Turn(new RectangleF(part.Center - 28, Middle - 12, 56, 24));
                if (line.Queue > 0) DesktopTheme.Round(g, Device(label), Device(new(0, 0, 4, 4)).Width, Road, Road);
                Write(g, View.Table.Column("main").Display(line.T("main")), label, Color.White, TextFormatFlags.HorizontalCenter, true);
            }
            var grade = line.Results.GetValueOrDefault("los") ?? "";
            var band = Device(Turn(new(part.X + 1, 196, Math.Max(2, part.Width - 2), 28)));
            var chosen = part.Row == View.CurrentRow;
            var fill = DesktopTheme.GradeColor(grade) ?? DesktopTheme.Surface;
            var radius = Device(new(0, 0, Math.Min(6, part.Width / 3), 0)).Width;
            DesktopTheme.Round(g, band, radius, fill, chosen ? DesktopTheme.Accent : DesktopTheme.Border, chosen ? 2 : 1);
            if (grade.Length == 0 || part.Width < 16) continue;
            var own = line.Results.GetValueOrDefault("ownLos") ?? "";
            Write(g, wide && own != grade ? $"{own} → {grade}" : grade, Turn(new(part.X + 1, 196, part.Width - 2, 28)),
                DesktopTheme.GradeColor(grade) is null ? DesktopTheme.Muted : DesktopTheme.Text, TextFormatFlags.HorizontalCenter, true);
        }
    }

    private void DrawBlock(Graphics g, string text, Color ink, RectangleF bounds, bool lifted)
    {
        DesktopTheme.Round(g, Device(bounds), Device(new(0, 0, 7, 0)).Width, DesktopTheme.Surface, lifted ? DesktopTheme.Accent : DesktopTheme.InputBorder, lifted ? 2 : 1);
        DesktopTheme.Round(g, Device(new(bounds.X + 8, bounds.Y + bounds.Height / 2 - 4, 8, 8)), Device(new(0, 0, 2, 0)).Width, ink, ink);
        Write(g, text, new(bounds.X + 18, bounds.Y, bounds.Width - 20, bounds.Height), lifted ? DesktopTheme.AccentText : DesktopTheme.Text, bold: lifted);
    }

    private float Along(float x) => back ? LogicalWidth - x : x;

    // The gap between sections that is nearest to the pointer. -1 away from the road.
    private int Gap()
    {
        if (pointer.Y is < 36 or > 228 || pointer.X < 0 || pointer.X > LogicalWidth) return -1;
        return parts.Count(part => part.Center < Along(pointer.X));
    }

    private string Block(int from) => View.Lines[parts[from].Row] is var line && line.Has("name") ? $"{parts[from].Row + 1} {line.T("name")}" : $"{parts[from].Row + 1} {line.T("type")}";

    protected override void DrawOver(Graphics g)
    {
        if (!dragging || held is not var (type, from)) return;
        var gap = Gap();
        var stays = from >= 0 && (gap == from || gap == from + 1);
        if (gap >= 0 && !stays)
        {
            var x = parts.Count == 0 ? Edge : gap < parts.Count ? parts[gap].X : parts[^1].X + parts[^1].Width;
            using var mark = new SolidBrush(DesktopTheme.Accent);
            g.FillRectangle(mark, Device(Turn(new(x - 2, 58, 4, 64))));
            var tip = Device(Turn(new(x - 9, 48, 18, 11)));
            g.FillPolygon(mark, (Point[])[new(tip.Left, tip.Top), new(tip.Right, tip.Top), new(tip.Left + tip.Width / 2, tip.Bottom)]);
        }
        var text = from >= 0 ? Block(from) : type;
        var width = Math.Min(180, 40 + text.Length * 13f);
        var box = new RectangleF(Math.Clamp(pointer.X + 10, 0, Math.Max(0, LogicalWidth - width)), Math.Clamp(pointer.Y - 16, 0, 200), width, 34);
        DrawBlock(g, text, Blocks.First(block => block.Type == type).Ink, box, true);
        var hint = gap < 0 ? "도로 위에 놓으세요" : stays ? "제자리" : parts.Count == 0 ? "노선을 시작합니다" : gap == 0 ? "맨 앞(상류)에 넣습니다"
            : gap == parts.Count ? "맨 뒤(하류)에 넣습니다" : $"{parts[gap - 1].Row + 1}번과 {parts[gap].Row + 1}번 사이에 넣습니다";
        var note = new RectangleF(Math.Clamp(box.X, 0, Math.Max(0, LogicalWidth - 180)), box.Bottom + 2 > 212 ? box.Y - 26 : box.Bottom + 2, 180, 24);
        DesktopTheme.Round(g, Device(note), Device(new(0, 0, 6, 0)).Width, DesktopTheme.Text, DesktopTheme.Text);
        Write(g, hint, note, Color.White, TextFormatFlags.HorizontalCenter);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var at = Logical(e.Location);
        var chip = Palette().FirstOrDefault(block => block.Bounds.Contains(at));
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || OnValue(e.Location)) return;
        if (chip.Type is not null) held = (chip.Type, -1);
        else if (at.Y is >= 36 and <= 228 && parts.FindIndex(part => Along(at.X) >= part.X && Along(at.X) < part.X + part.Width) is >= 0 and var index &&
            View.Lines[parts[index].Row].Has("type")) held = (View.Lines[parts[index].Row].T("type"), index);
        else return;
        pressed = e.Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (held is null)
        {
            if (Palette().Any(block => block.Bounds.Contains(Logical(e.Location)))) Cursor = Cursors.Hand;
            return;
        }
        if (!dragging && Math.Abs(e.X - pressed.X) + Math.Abs(e.Y - pressed.Y) < LogicalToDeviceUnits(6)) return;
        dragging = true;
        pointer = Logical(e.Location);
        Cursor = Gap() < 0 ? Cursors.No : Cursors.SizeAll;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (held is not var (type, from) || e.Button != MouseButtons.Left) return;
        var gap = dragging ? Gap() : -1;
        var clicked = !dragging && from < 0;
        Release();
        // A click on a block puts it after the selected section.
        if (clicked) gap = parts.FindIndex(part => part.Row == View.CurrentRow) is >= 0 and var current ? current + 1 : parts.Count;
        if (gap < 0 || from >= 0 && (gap == from || gap == from + 1)) return;
        Drop(type, from, gap);
    }

    private void ChooseDirection()
    {
        var row = parts[0].Row;
        var menu = MenuRenderer.Context();
        foreach (var (way, text) in new[] { (CorridorTable.Downward, "하행 (왼쪽에서 오른쪽 →)"), (CorridorTable.Upward, "상행 (← 오른쪽에서 왼쪽)") })
            menu.Items.Add(new ToolStripMenuItem(text, null, (_, _) => View.Type(row, "direction", way)) { Checked = View.Lines[row].T("direction") == way });
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, Device(new(Edge, 34, 1, 1)).Location);
    }

    internal void Drop(string type, int from, int gap)
    {
        var route = parts.Select(part => part.Row).ToArray();
        var rows = CorridorTable.Arrange(View.Snapshot(), route, from, type, gap);
        View.Rearrange(rows, route.Length == 0 ? 0 : gap == route.Length ? route[^1] + (from < 0 ? 1 : 0) : from >= 0 && gap > from ? route[gap - 1] : route[gap]);
    }

    private void Release()
    {
        held = null;
        dragging = false;
        Capture = false;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && held is not null) Release();
    }

    // Esc puts the block back. The table keeps the focus during a drag.
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Application.AddMessageFilter(filter ??= new(this));
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (filter is not null) Application.RemoveMessageFilter(filter);
        base.OnHandleDestroyed(e);
    }

    private EscapeFilter? filter;

    private sealed class EscapeFilter(CorridorDrawing owner) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x100 || (Keys)(int)m.WParam != Keys.Escape || owner.held is null) return false; // WM_KEYDOWN
            owner.Release();
            return true;
        }
    }
}
