using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class ConnectorSketch : Control
{
    private readonly Func<ConnectorInput> readInput;
    private readonly DiagramCrossfade<ConnectorInput, (ConnectorType Type, ConnectorSide Side, bool Major, bool LaneChange)> shape;
    private readonly MotionClock laneMotion;
    private ConnectorInput? lastInput, firstLaneInput;

    public ConnectorSketch(Func<ConnectorInput> readInput)
    {
        this.readInput = readInput;
        shape = new(this);
        laneMotion = new(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        AccessibleName = "연결로 접속부 개념도";
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var input = readInput();
        if (Width < 300 || Height < 140 || input.MainLanes < 2) return;
        var kind = Kind(input);
        if (lastInput is { } previous && Kind(previous) != kind) firstLaneInput = null;
        else if (lastInput is { } preceding && Lanes(preceding) != Lanes(input))
        {
            firstLaneInput = MotionClock.Allowed && Visible && MotionClock.IsOwnerActive(this) ? preceding : null;
            if (firstLaneInput is not null) laneMotion.Start(MotionClock.Normal);
        }
        lastInput = input;
        var fraction = firstLaneInput is null ? 1 : (float)laneMotion.At(MotionClock.Normal, 0, MotionClock.Out);
        if (fraction >= 1) firstLaneInput = null;
        shape.Draw(e.Graphics, input, kind, (graphics, state) =>
        {
            var active = ReferenceEquals(state, input);
            DrawDiagram(graphics, state, active ? firstLaneInput ?? state : state, active ? fraction : 1);
        }, stable: firstLaneInput == null);
    }

    internal bool LaneMotionActive => firstLaneInput is not null;

    private static (ConnectorType, ConnectorSide, bool, bool) Kind(ConnectorInput input) =>
        (input.Type, input.Side, input.Major is not null, input.ChangesMainlineLanes);

    private static (int, int, int) Lanes(ConnectorInput input) => input.Major is { } major
        ? (major.Main.Lanes, major.Branch.Lanes, major.Through.Lanes) : (input.MainLanes, input.RampLanes, 0);

    protected override void OnVisibleChanged(EventArgs e)
    {
        if (!Visible) lastInput = firstLaneInput = null;
        base.OnVisibleChanged(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            shape.Dispose();
            laneMotion.Dispose();
        }
        base.Dispose(disposing);
    }

    private static float Between(float first, float last, float fraction) => first + (last - first) * fraction;

    private void DrawDiagram(Graphics g, ConnectorInput input, ConnectorInput first, float fraction)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var merge = input.Type == ConnectorType.Merge;
        var leftSide = input.Side == ConnectorSide.Left;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Theme.Tone(Color.FromArgb(240, 246, 248)), Theme.Tone(Color.FromArgb(203, 216, 226)));
        if (input.Major is { } major)
        {
            DrawMajor(g, major, first.Major ?? major, merge, leftSide, fraction);
            return;
        }

        const int left = 18;
        // Reserve a caption line on each edge, then divide the drawing band between mainline and ramp.
        var band = Math.Max(1, Height - 2 * (Font.Height + DesktopTheme.Px(this, 18)));
        var rampSpace = band * .39f;
        var mainSpace = band - rampSpace;
        var top = (Height - band) / 2f + (leftSide ? rampSpace : 0);
        var roadWidth = Width - left * 2;
        float LaneEdge(int index, int count) => Math.Min(index, count) * mainSpace / count;
        float Edge(int index) => Between(LaneEdge(index, first.MainLanes), LaneEdge(index, input.MainLanes), fraction);
        var originalHeight = mainSpace / first.MainLanes;
        var laneHeight = Edge(1);
        var shownLanes = Math.Max(input.MainLanes, first.MainLanes);
        var bottom = top + Edge(shownLanes);
        var split = left + roadWidth * .50f;
        var rampEnd = left + roadWidth * (merge ? .20f : .80f);
        var nominal = merge ? "가속차로" : "감속차로";
        var caption = $"{(leftSide ? "좌측" : "우측")} {(merge ? "합류" : "분류")} · 분석 방향 →    |    본선 {input.MainLanes}차로 · 연결로 {input.RampLanes}차로";
        if (input.ChangesMainlineLanes) caption += merge ? "    |    차로 추가" : "    |    차로 축소";
        else if (input.HasAdjacentRamp) caption += $"    |    {(merge ? "상류 분류" : "하류 합류")} 연결로까지 {input.Distance:0.##}m";
        using var text = new SolidBrush(Theme.Tone(Color.FromArgb(26, 53, 75)));
        using var surface = new SolidBrush(Color.FromArgb(37, 55, 68));
        using var area = new SolidBrush(Color.FromArgb(50, 66, 166, 215));
        using var divider = new Pen(Color.White, 1.2f) { DashStyle = DashStyle.Dash };
        using var edge = new Pen(Color.FromArgb(151, 201, 219), 1.5f);
        using var cap = new AdjustableArrowCap(3, 4);
        using var arrow = new Pen(Color.White, 1.6f) { CustomEndCap = cap };
        g.DrawString(caption, Font, text, left, 10);
        var right = Width - left;
        var dropped = input.ChangesMainlineLanes && !merge;
        g.FillRectangle(surface, left, top, split - left, bottom - top);
        var downstreamTop = top + (dropped && leftSide ? laneHeight : 0);
        var downstreamBottom = bottom - (dropped && !leftSide ? laneHeight : 0);
        g.FillRectangle(surface, split, downstreamTop, right - split, downstreamBottom - downstreamTop);
        var from = split - roadWidth * (merge ? .10f : .28f);
        var to = split + roadWidth * (merge ? .28f : .10f);
        if (!input.ChangesMainlineLanes)
            g.FillRectangle(area, from, leftSide ? top : bottom - 2 * laneHeight, to - from, 2 * laneHeight);
        else if (merge)
        {
            g.FillRectangle(surface, split, leftSide ? top - laneHeight : bottom, right - split, laneHeight);
            g.DrawLine(divider, split, leftSide ? top : bottom, right, leftSide ? top : bottom);
        }
        for (var i = 1; i < shownLanes; i++)
        {
            var height = Edge(i + 1) - Edge(i);
            if (height < 1) continue;
            var visibility = Math.Min(1, height / Between(originalHeight, mainSpace / input.MainLanes, fraction));
            divider.Color = Color.FromArgb((int)Math.Round(255 * visibility), Color.White);
            var y = top + Edge(i);
            g.DrawLine(divider, left, y, dropped && i == (leftSide ? 1 : input.MainLanes - 1) ? split : right, y);
        }
        for (var x = left + 20; x + 30 < Width - left; x += 105)
        {
            var y = (dropped && x + 30 >= split ? downstreamTop : top) + laneHeight / 2f;
            g.DrawLine(arrow, x, y, x + 30, y);
        }

        var roadEdge = leftSide ? top : bottom;
        var sideSign = leftSide ? -1 : 1;
        var rampEdge = roadEdge + sideSign * rampSpace * .58f;
        var rampWidth = Between(first.RampLanes == 2 ? 17 : 10, input.RampLanes == 2 ? 17 : 10, fraction) * rampSpace / 44;
        PointF[] ramp = [new(rampEnd, rampEdge), new(split, roadEdge - sideSign * 4),
            new(split + (merge ? 32 : -32), roadEdge - sideSign), new(rampEnd, rampEdge + sideSign * rampWidth)];
        g.FillPolygon(surface, ramp);
        g.DrawLine(edge, ramp[0], ramp[1]);
        g.DrawLine(edge, ramp[2], ramp[3]);
        var start = new PointF((rampEnd * 3 + split) / 4, rampEdge + sideSign * (rampWidth / 2f - 5));
        var end = new PointF((rampEnd + split * 3) / 4, roadEdge + sideSign * 7);
        g.DrawLine(arrow, merge ? start : end, merge ? end : start);

        var lengths = input.RampLanes == 2 ? $"L1 {input.Length:0.##}m · L2 {input.SecondLength:0.##}m" : $"{input.Length:0.##}m";
        var footer = input.ChangesMainlineLanes
            ? input.PairedJunctionDistance > 0 ? $"연계 지점까지 {input.PairedJunctionDistance:0.##}m" : "연계 지점 없음"
            : $"{nominal} {lengths}    ·    파란 영역은 본선 영향권 개념도";
        g.DrawString(footer, Font, text, left, Height - Font.Height - DesktopTheme.Px(this, 8));
    }

    private void DrawMajor(Graphics graphics, ConnectorMajorJunction geometry, ConnectorMajorJunction first,
        bool merge, bool leftSide, float fraction)
    {
        var west = new PointF(27, Height / 2f);
        var east = new PointF(Width - 28, west.Y);
        var junction = new PointF(Width / 2f, west.Y);
        var branch = new PointF(merge ? west.X : east.X, Height * (leftSide ? .30f : .70f));
        var roadColor = Color.FromArgb(37, 55, 68);
        using var text = new SolidBrush(Theme.Tone(Color.FromArgb(26, 53, 75)));
        using var upstream = new Pen(roadColor, 3 * Between(first.Main.Lanes, geometry.Main.Lanes, fraction) + 3);
        using var downstream = new Pen(roadColor, 3 * Between(first.Through.Lanes, geometry.Through.Lanes, fraction) + 3);
        using var branchRoad = new Pen(roadColor, 3 * Between(first.Branch.Lanes, geometry.Branch.Lanes, fraction) + 3);
        foreach (var pen in new[] { upstream, downstream, branchRoad }) pen.Width *= Height / 160f;
        graphics.DrawLine(upstream, west, junction);
        graphics.DrawLine(downstream, junction, east);
        graphics.DrawLine(branchRoad, junction, branch);
        graphics.DrawString($"고속도로 간 {(merge ? "합류" : "분류")} · 분석 방향 →", Font, text, 18, 10);
        graphics.DrawString($"접속 전 본선 {geometry.Main.Lanes}차로   ·   {(merge ? "유입" : "유출")} 고속도로 {geometry.Branch.Lanes}차로   ·   접속 후 본선 {geometry.Through.Lanes}차로",
            Font, text, 18, Height - Font.Height - DesktopTheme.Px(this, 6));
    }
}
