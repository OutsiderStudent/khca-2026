using Khcm.Edition2026;

namespace Khcm.Desktop;

// The selected section on a plan. The lanes follow the table, and ← is the mirror of →.
internal sealed class WeavingDrawing(FacilityTableView view) : RoadDrawing(view)
{
    private const float Upper = 70, Drop = 150;
    private int up = 2, down = 2, rampIn = 1, rampOut = 1;
    private bool ramps, back;

    internal override int LogicalHeight => 368;
    private float W => LogicalWidth;
    private float K => W / 1326;
    private int Lanes => Math.Max(up + rampIn, down + rampOut);
    private float Lane => Math.Min(24, 120f / Lanes);
    private float Lower => Upper + Lanes * Lane;
    private float Start => 403 * K;
    private float End => W - Start;
    private float Reach => 230 * K;
    private float Center(int lane) => Upper + lane * Lane + Lane / 2;
    private RectangleF Turn(RectangleF box) => back ? new(W - box.Right, box.Y, box.Width, box.Height) : box;

    protected override void Arrange()
    {
        var row = View.CurrentRow;
        var line = View.Lines[row];
        ramps = line.T("shape") == WeavingTable.RampRamp;
        back = line.T("direction") == "←";
        int Count(string key, int missing) => !ramps && line.N(key) is > 0 and var lanes ? (int)lanes : missing;
        up = Count("up", ramps ? 1 : 2);
        down = Count("down", ramps ? 1 : 2);
        rampIn = Count("rampIn", 1);
        rampOut = Count("rampOut", 1);
        void Value(float x, float y, string key, string missing, Color? ink = null, string unit = "", float width = 88) =>
            AddValue(Turn(new(x, y, width, 32)), row, key, unit, missing, ink);
        Value(24, 18, "main", "교통량");
        Value(Start - 157 * K, 300, "entry", "교통량", JoiningInk);
        Value(W / 2 - 44, 300, "through", "교통량");
        Value(End + 77 * K, 300, "exit", "교통량", LeavingInk);
        Value(W / 2 - 50, Lower + 14, "length", "길이", null, " m", 100);
        if (ramps) return;
        void Label(float x, float y, float width, string text, string key)
        {
            if (line.Has(key)) AddLabel(Turn(new(x, y, width, 28)), text);
        }
        Label(24, Upper + up * Lane + 10, 72, $"{up}차로", "up");
        Label(W - 96, Upper + down * Lane + 10, 72, $"{down}차로", "down");
        Label(Math.Max(16, Start - Reach - 113 * K), 290, 92, $"진입 {rampIn}차로", "rampIn");
        Label(Math.Min(W - 108, End + Reach + 27 * K), 290, 92, $"진출 {rampOut}차로", "rampOut");
        if (line.Has("up") && line.Has("rampIn") || line.Has("down") && line.Has("rampOut")) AddLabel(Turn(new(W / 2 - 50, 20, 100, 28)), $"엇갈림 {Lanes}차로");
    }

    protected override void DrawRoads(Graphics g)
    {
        if (back)
        {
            g.TranslateTransform(W, 0);
            g.ScaleTransform(-1, 1);
        }
        using var road = new SolidBrush(Road);
        if (!ramps)
        {
            g.FillRectangle(road, 0, Upper, Start + 1, up * Lane);
            g.FillRectangle(road, End - 1, Upper, W - End + 1, down * Lane);
        }
        else
        {
            // Both ends of a collector road are ramps.
            g.FillPolygon(road, (PointF[])[new(Start, Upper), new(Start, Upper + up * Lane), new(Start - Reach, Upper + up * Lane - 40), new(Start - Reach, Upper - 40)]);
            g.FillPolygon(road, (PointF[])[new(End, Upper), new(End, Upper + down * Lane), new(End + Reach, Upper + down * Lane - 40), new(End + Reach, Upper - 40)]);
        }
        g.FillRectangle(road, Start, Upper, End - Start, Lanes * Lane);
        g.FillPolygon(road, (PointF[])[new(Start, Upper + up * Lane), new(Start, Lower), new(Start - Reach, Lower + Drop), new(Start - Reach, Upper + up * Lane + Drop)]);
        g.FillPolygon(road, (PointF[])[new(End, Upper + down * Lane), new(End, Lower), new(End + Reach, Lower + Drop), new(End + Reach, Upper + down * Lane + Drop)]);
        for (var lane = 1; lane < Lanes; lane++)
        {
            var y = Upper + lane * Lane;
            if (lane < up && !ramps) Dashes(g, 0, y, Start, y);
            Dashes(g, Start, y, End, y);
            if (lane < down && !ramps) Dashes(g, End, y, W, y);
            if (lane > up) Dashes(g, Start - Reach, y + Drop, Start, y);
            if (lane > down) Dashes(g, End, y, End + Reach, y + Drop);
        }
        PointF P(float x, float y) => new(x, y);
        float inner = 184 * K, fall = Drop * 184 / 230, near = 120 * K, far = W - 116 * K, last = Center(Lanes - 1), first = Center(up), kept = Center(Math.Max(0, down - 1));
        if (!ramps) Flow(g, [P(near, Center(0)), P(far, Center(0))], Color.White, 2.5f);
        var from = ramps ? P(Start - inner, Center(up - 1) - 40 * .8f) : P(near, Center(up - 1));
        Flow(g, [from, P(ramps ? Start : Start + 60 * K, Center(up - 1)),
            ..Curve(P(Start + 60 * K, Center(up - 1)), P(Start + 250 * K, Center(up - 1)), P(End - 250 * K, last), P(End, last)), P(End + inner, last + fall)], Leaving, 3);
        Flow(g, [P(Start - inner, first + fall), P(Start, first),
            ..Curve(P(Start, first), P(Start + 200 * K, first), P(End - 300 * K, kept), P(End, kept)), ramps ? P(End + inner, kept - 40 * .8f) : P(far, kept)], Joining, 3);
        using var measure = new Pen(DesktopTheme.Muted, 1.5f);
        g.DrawLine(measure, Start, Lower + 30, End, Lower + 30);
        g.DrawLine(measure, Start, Lower + 22, Start, Lower + 38);
        g.DrawLine(measure, End, Lower + 22, End, Lower + 38);
    }

    protected override void DrawText(Graphics g)
    {
        void Note(string text, float x, float y, float width, TextFormatFlags align = TextFormatFlags.Left)
        {
            var box = Turn(new(x, y, width, 24));
            Write(g, text, box, DesktopTheme.Muted, align == TextFormatFlags.HorizontalCenter ? align : back ? align == TextFormatFlags.Left ? TextFormatFlags.Right : TextFormatFlags.Left : align);
        }
        string Pair(string a, string b) => back ? $"{b} ← {a}" : $"{a} → {b}";
        if (!ramps) Note(Pair("본선", "본선") + " (대/시)", 120, 22, 180);
        Note(Pair("연결로", "본선") + " (유입)", Start - 157 * K + 96, 304, 150);
        if (!ramps) Note(Pair("연결로", "연결로"), W / 2 - 70, 334, 140, TextFormatFlags.HorizontalCenter);
        Note(Pair("본선", "연결로") + " (유출)", End + 77 * K - 158, 304, 150, TextFormatFlags.Right);
        Write(g, $"{View.CurrentPlace} {View.Lines[View.CurrentRow].Name}".Trim(), new(W / 2 + 60, 22, W / 2 - 76, 24), DesktopTheme.Muted, TextFormatFlags.Right);
    }
}
