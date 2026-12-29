using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class HighwayPlan : Control
{
    private readonly Func<HighwayInput> readInput;

    private readonly Func<double?>? readDesignedLanes;
    private readonly MotionClock laneMotion;
    private float[] startingEdges = [];
    private int shownLaneCount;

    public HighwayPlan(Func<HighwayInput> readInput, Func<double?>? readDesignedLanes = null)
    {
        this.readInput = readInput;
        this.readDesignedLanes = readDesignedLanes;
        laneMotion = new MotionClock(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        AccessibleName = "고속도로 차로 운영도";
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (ClientSize.Width < 300 || ClientSize.Height < 110) return;
        var input = readInput();
        var designLanes = readDesignedLanes?.Invoke();
        var laneCount = designLanes is >= 1 and <= 8 ? (int)designLanes.Value : input.Lanes;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Theme.Tone(Color.FromArgb(240, 246, 248)), Theme.Tone(Color.FromArgb(203, 216, 226)));
        const int inset = 20;
        var road = new Rectangle(inset, 46, ClientSize.Width - inset * 2, ClientSize.Height - 77);
        var edgesAtFrame = LaneEdges(laneCount);
        using var text = new SolidBrush(Theme.Tone(Color.FromArgb(28, 56, 77)));
        using var roadFill = new SolidBrush(Color.FromArgb(35, 54, 68));
        using var edges = new Pen(Color.FromArgb(223, 235, 242), 1.5f);
        using var middle = new Pen(edges.Color, 1.2f) { DashStyle = DashStyle.Dash };
        using var medianEdge = new Pen(Color.FromArgb(241, 199, 97), 2);
        using var closedFill = new HatchBrush(HatchStyle.ForwardDiagonal, Color.FromArgb(155, 71, 12), Color.FromArgb(255, 219, 156));
        using var closedText = new SolidBrush(Color.FromArgb(100, 38, 5));
        using var workDivider = new Pen(Color.FromArgb(245, 167, 51), 2);
        using var arrowHead = new AdjustableArrowCap(3, 4);
        using var arrow = new Pen(Color.White, 1.7f) { CustomEndCap = arrowHead };

        var title = input.Tunnel ? "터널 내부 · 분석 방향 →" : "편도 차로 운영도 · 분석 방향 →";
        if (designLanes.HasValue) title = $"설계 차로 배치 · 편도 {laneCount}차로 · 분석 방향 →";
        if (input.UsesWorkZone) title += $"   |   공사구간 개방 {input.OpenLanes} / {input.Lanes}차로 · 우측 폐쇄 예시";
        g.DrawString(title, Font, text, inset, 13);
        g.FillRectangle(roadFill, road);
        if (input.Tunnel)
        {
            g.FillRectangle(roadFill, road.Left, road.Top - 6, road.Width, 4);
            g.FillRectangle(roadFill, road.Left, road.Bottom + 2, road.Width, 4);
        }
        g.DrawLine(medianEdge, road.Left, road.Top, road.Right, road.Top);
        g.DrawLine(edges, road.Left, road.Bottom, road.Right, road.Bottom);
        var workStart = road.Left + road.Width * .58f;
        for (var index = 0; index < edgesAtFrame.Length - 1; index++)
        {
            var top = road.Top + road.Height * edgesAtFrame[index];
            var laneHeight = road.Height * (edgesAtFrame[index + 1] - edgesAtFrame[index]);
            if (laneHeight < 1) continue;
            var y = top + laneHeight / 2;
            var alpha = LaneMotionActive ? (int)Math.Round(255 * Math.Min(1, laneHeight * laneCount / road.Height)) : 255;
            middle.Color = Color.FromArgb(alpha, edges.Color);
            arrow.Color = Color.FromArgb(alpha, Color.White);
            if (index > 0) g.DrawLine(middle, road.Left, top, road.Right, top);
            if (input.UsesWorkZone && index >= input.OpenLanes && laneHeight >= 3)
            {
                g.FillRectangle(closedFill, workStart, top + 1, road.Right - workStart, laneHeight - 2);
                var label = $"폐쇄 {index + 1}차로";
                var size = g.MeasureString(label, Font);
                var labelBox = new RectangleF(workStart + 9, y - size.Height / 2, size.Width + 4, size.Height);
                using (var plate = new SolidBrush(DesktopTheme.Surface)) g.FillRectangle(plate, labelBox);
                g.DrawString(label, Font, closedText, labelBox.X + 2, labelBox.Y);
            }
            var endX = input.UsesWorkZone && index >= input.OpenLanes ? workStart - 14 : road.Right - 14;
            if (laneHeight >= 3)
                for (var x = road.Left + 24; x + 24 < endX; x += 85)
                    g.DrawLine(arrow, x, y, x + 24, y);
        }
        if (input.UsesWorkZone)
            g.DrawLine(workDivider, workStart, road.Top, workStart, road.Bottom);
        g.DrawString($"중앙분리대측 {input.MedianClearance:0.##} m  ·  길어깨측 {input.ShoulderClearance:0.##} m  ·  차로폭 {input.LaneWidth:0.##} m",
            Font, text, inset, ClientSize.Height - 22);
    }

    internal bool LaneMotionActive => startingEdges.Length != 0;

    private float[] LaneEdges(int laneCount)
    {
        if (shownLaneCount == 0) shownLaneCount = laneCount;
        if (shownLaneCount != laneCount)
        {
            startingEdges = MotionClock.Allowed && Visible && MotionClock.IsOwnerActive(this) ? CurrentEdges() : [];
            shownLaneCount = laneCount;
            if (startingEdges.Length > 0) laneMotion.Start(MotionClock.Normal);
        }
        return CurrentEdges();
    }

    private float[] CurrentEdges()
    {
        var progress = startingEdges.Length == 0 ? 1 : (float)laneMotion.At(MotionClock.Normal, 0, MotionClock.Out);
        if (progress >= 1) startingEdges = [];
        var edges = new float[Math.Max(shownLaneCount + 1, startingEdges.Length)];
        for (var index = 0; index < edges.Length; index++)
        {
            var target = Math.Min(index / (float)shownLaneCount, 1);
            var start = startingEdges.Length == 0 ? target : startingEdges[Math.Min(index, startingEdges.Length - 1)];
            edges[index] = start + (target - start) * progress;
        }
        return edges;
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        // Showing an input or result tab displays the current configuration immediately.
        if (!Visible)
        {
            startingEdges = [];
            shownLaneCount = 0;
        }
        base.OnVisibleChanged(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) laneMotion.Dispose();
        base.Dispose(disposing);
    }
}
