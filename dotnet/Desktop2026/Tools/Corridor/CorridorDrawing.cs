using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// The route of the selected row in the direction of travel, with the level of each section under it.
internal sealed class CorridorDrawing(FacilityTableView view) : RoadDrawing(view)
{
    private const float Edge = 24, Roof = 66, Floor = 114, Middle = 90, Least = 96;
    private sealed record Part(int Row, float X, float Width)
    {
        public float Center => X + Width / 2;
    }

    private readonly List<Part> parts = [];

    internal override int HeightFor(bool low) => 236;

    protected override void Arrange()
    {
        parts.Clear();
        var name = View.Lines[View.CurrentRow].Name;
        var rows = Enumerable.Range(0, View.Lines.Length).Where(i => View.Lines[i].Applied.Count > 0 && View.Lines[i].Name == name).ToArray();
        if (rows.Length == 0) return;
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
            Areas.Add((new(part.X, 36, width, 192), () => View.Select(row)));
            if (width < 60) continue;
            void Value(string key, float center, float size, string missing, Color? ink = null, string unit = "") =>
                AddValue(new(center - size / 2, 158, size, 28), row, key, unit, missing, ink);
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
        using var road = new SolidBrush(Road);
        if (parts.Count == 0) return;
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
        if (parts.Count == 0)
        {
            Write(g, "첫 소구간의 유형을 고르거나 '분석한 구간으로 노선 만들기'를 누르세요.", new(Edge, 100, LogicalWidth - 2 * Edge, 28), DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
            return;
        }
        Write(g, $"{View.Lines[parts[0].Row].Name} · 진행 방향 →", new(Edge, 8, LogicalWidth / 2 - Edge, 24), DesktopTheme.Text, bold: true);
        var queued = parts.Any(part => View.Lines[part.Row].Queue > 0);
        Write(g, (queued ? "빗금은 15분 뒤 대기행렬 · " : "") + "도로 위 숫자는 본선 교통량(대/시)", new(LogicalWidth / 2, 8, LogicalWidth / 2 - Edge, 24), DesktopTheme.Muted, TextFormatFlags.Right);
        foreach (var part in parts)
        {
            var line = View.Lines[part.Row];
            var wide = part.Width >= 60;
            if (part.Width >= 22) Write(g, wide ? $"{part.Row + 1} {(line.Has("name") ? line.T("name") : line.T("type"))}" : $"{part.Row + 1}",
                new(part.X + 2, 38, part.Width - 4, 24), DesktopTheme.Muted, TextFormatFlags.HorizontalCenter);
            if (wide && line.Has("main") && !line.Unused.Contains("main"))
            {
                var label = new RectangleF(part.Center - 28, Middle - 12, 56, 24);
                if (line.Queue > 0) DesktopTheme.Round(g, Device(label), Device(new(0, 0, 4, 4)).Width, Road, Road);
                Write(g, View.Table.Column("main").Display(line.T("main")), label, Color.White, TextFormatFlags.HorizontalCenter, true);
            }
            var grade = line.Results.GetValueOrDefault("los") ?? "";
            var band = Device(new(part.X + 1, 196, Math.Max(2, part.Width - 2), 28));
            var chosen = part.Row == View.CurrentRow;
            var fill = DesktopTheme.GradeColor(grade) ?? DesktopTheme.Surface;
            var radius = Device(new(0, 0, Math.Min(6, part.Width / 3), 0)).Width;
            DesktopTheme.Round(g, band, radius, fill, chosen ? DesktopTheme.Accent : DesktopTheme.Border, chosen ? 2 : 1);
            if (grade.Length == 0 || part.Width < 16) continue;
            var own = line.Results.GetValueOrDefault("ownLos") ?? "";
            Write(g, wide && own != grade ? $"{own} → {grade}" : grade, new(part.X + 1, 196, part.Width - 2, 28),
                DesktopTheme.GradeColor(grade) is null ? DesktopTheme.Muted : Color.FromArgb(0x1B, 0x24, 0x30), TextFormatFlags.HorizontalCenter, true);
        }
    }
}
