using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class WeavingSketch : Control
{
    private readonly Func<WeavingInput> read;
    private readonly DiagramCrossfade<WeavingInput, (bool RampRamp, bool Design)> shape;
    private readonly MotionClock laneMotion;
    private WeavingInput? lastInput, firstLaneInput;

    public WeavingSketch(Func<WeavingInput> read)
    {
        this.read = read;
        shape = new(this);
        laneMotion = new(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        AccessibleName = "엇갈림구간 이동류 개념도";
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 350 || Height < 140) return;
        var input = read();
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
    private static (bool, bool) Kind(WeavingInput input) => (input.IsRampRamp, input.IsDesign);
    private static (int, int, int, int) Lanes(WeavingInput input) => input.IsRampRamp
        ? (0, 0, input.RampOneLanes, input.RampTwoLanes) : (input.MainUp, input.MainDown, input.RampUp, input.RampDown);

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

    private void DrawDiagram(Graphics g, WeavingInput input, WeavingInput first, float fraction)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, Theme.Tone(Color.FromArgb(240, 246, 248)), Theme.Tone(Color.FromArgb(203, 216, 226)));
        using var surface = new SolidBrush(Color.FromArgb(36, 55, 69));
        using var section = new SolidBrush(Color.FromArgb(53, 86, 104));
        using var title = new SolidBrush(Theme.Tone(Color.FromArgb(27, 56, 76)));
        using var cap = new AdjustableArrowCap(3, 4);
        using var straight = new Pen(Color.White, 1.6f) { CustomEndCap = cap };
        using var entry = new Pen(Color.FromArgb(105, 226, 244), 2.4f) { CustomEndCap = cap };
        using var exit = new Pen(Color.FromArgb(255, 199, 94), 2.4f) { CustomEndCap = cap };
        using var dimensions = new Pen(Theme.Tone(Color.FromArgb(48, 107, 136)), 1.1f);

        const int outer = 20;
        var drawing = g.Save();
        g.ScaleTransform(1, Height / 155f);
        const int top = 41;
        const int middle = 65;
        const int bottom = 105;
        var roadWidth = Width - outer * 2;
        var left = outer + roadWidth * .28f;
        var right = outer + roadWidth * .72f;
        float Between(float start, float end) => start + (end - start) * fraction;
        var (mainUp, mainDown, rampUp, rampDown) = Lanes(input);
        var (firstMainUp, firstMainDown, firstRampUp, firstRampDown) = Lanes(first);
        float MainThickness(int before, int after) => input.IsRampRamp ? 23 : 23 + 3 * (Between(before, after) - 4);
        var upstreamEdge = top + MainThickness(firstMainUp, mainUp);
        var downstreamEdge = top + MainThickness(firstMainDown, mainDown);
        var entryWidth = 17 + 6 * (Between(firstRampUp, rampUp) - 1);
        var exitWidth = 17 + 6 * (Between(firstRampDown, rampDown) - 1);
        g.FillPolygon(surface, [new PointF(outer, top), new(Width - outer, top), new(Width - outer, downstreamEdge),
            new(right, downstreamEdge), new(left, upstreamEdge), new(outer, upstreamEdge)]);
        g.FillRectangle(section, left, top, right - left, 48);
        g.FillPolygon(surface, [new PointF(outer, bottom - entryWidth), new(left, middle), new(left, middle + 24), new(outer, bottom)]);
        g.FillPolygon(surface, [new PointF(right, middle), new(Width - outer, bottom - exitWidth), new(Width - outer, bottom), new(right, middle + 24)]);
        var upper = input.IsRampRamp ? $"연결로 1 교통량 {input.RampOne:N0}대/시" :
            $"본선 상류 {input.MainUp}차로  →  하류 {input.MainDown}차로";
        var lower = input.IsRampRamp ? $"연결로 2 교통량 {input.RampTwo:N0}대/시" :
            $"합류 {input.RampUp}차로  →  분류 {input.RampDown}차로";
        g.Restore(drawing);
        g.DrawString(upper, Font, title, outer, 12);
        var lowerLabel = g.MeasureString(lower, Font);
        g.DrawString(lower, Font, title, Width - outer - lowerLabel.Width, 12);

        drawing = g.Save();
        g.ScaleTransform(1, Height / 155f);
        if (!input.IsRampRamp)
        {
            g.DrawLine(straight, outer + 12, top + 9, left - 14, top + 9);
            g.DrawLine(straight, right + 10, top + 9, Width - outer - 13, top + 9);
        }
        g.DrawLines(entry, [new PointF(outer + 12, bottom - 10), new(left, middle + 13), new(right, top + 12)]);
        g.DrawLines(exit, [new PointF(outer + 12, top + 16), new(left, top + 16),
            new(right, middle + 13), new(Width - outer - 12, bottom - 10)]);
        g.DrawLine(dimensions, left, bottom + 8, right, bottom + 8);
        g.DrawLine(dimensions, left, bottom + 3, left, bottom + 13);
        g.DrawLine(dimensions, right, bottom + 3, right, bottom + 13);
        g.Restore(drawing);
        var span = input.IsDesign ? $"검토 범위 {input.Minimum:0.##}~{input.Maximum:0.##}m" : $"엇갈림 길이 {input.Length:0.##}m";
        var label = g.MeasureString(span, Font);
        g.DrawString(span, Font, title, (Width - label.Width) / 2, Height * .78f);
        if (!input.IsRampRamp)
        {
            g.DrawString("MI · 연결로 → 본선", Font, title, outer, Height * .81f);
            const string text = "MO · 본선 → 연결로";
            g.DrawString(text, Font, title, Width - outer - g.MeasureString(text, Font).Width, Height * .81f);
        }
    }
}
