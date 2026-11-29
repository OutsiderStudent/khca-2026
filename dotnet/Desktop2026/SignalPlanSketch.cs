using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed class SignalPlanSketch : Control
{
    private readonly Func<Dictionary<SignalDirection, SignalTurn[]>> geometry;
    private readonly Func<SignalDirection, SignalTurn>? preview;
    private readonly Func<SignalDirection, double>? storage, uTurnAuxiliary;
    private readonly Func<SignalDirection, bool>? dedicatedRight, permissiveLeft;
    private readonly Func<SignalDirection, int>? legClock;
    private readonly Func<SignalDirection, int, bool>? branchPreview;
    private readonly List<(SignalDirection Direction, PointF Forward, float Reach, float Entry, float LaneWidth, int LaneCount)> hitAreas = [];
    internal event Action<SignalDirection, int>? LaneSelected;
    internal Func<SignalDirection, int, bool>? SelectedLane { get; set; }

    public SignalPlanSketch(Func<Dictionary<SignalDirection, SignalTurn[]>> geometry, Func<SignalDirection, SignalTurn>? preview = null, Func<SignalDirection, double>? storage = null,
        Func<SignalDirection, bool>? dedicatedRight = null, Func<SignalDirection, bool>? permissiveLeft = null,
        Func<SignalDirection, double>? uTurnAuxiliary = null, Func<SignalDirection, int>? legClock = null,
        Func<SignalDirection, int, bool>? branchPreview = null)
    {
        this.geometry = geometry;
        this.preview = preview;
        this.storage = storage;
        this.dedicatedRight = dedicatedRight;
        this.permissiveLeft = permissiveLeft;
        this.legClock = legClock;
        this.branchPreview = branchPreview;
        this.uTurnAuxiliary = uTurnAuxiliary;
        AccessibleName = "우측통행 교차로 차로·노면 방향 개념도";
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        hitAreas.Clear();
        if (Width < 410 || Height < 170) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var highContrast = SystemInformation.HighContrast;
        RoundedChrome.Draw(g, ClientRectangle, DeviceDpi, highContrast ? SystemColors.Window : Color.FromArgb(239, 246, 246),
            highContrast ? SystemColors.WindowFrame : Color.FromArgb(202, 220, 223));
        using var road = new SolidBrush(highContrast ? SystemColors.WindowText : Color.FromArgb(47, 63, 73));
        using var green = new SolidBrush(highContrast ? SystemColors.Highlight : Color.FromArgb(19, 114, 86));
        using var yield = new SolidBrush(highContrast ? SystemColors.Highlight : Color.FromArgb(164, 91, 18));
        using var selected = new SolidBrush(highContrast ? SystemColors.Highlight : Color.FromArgb(37, 108, 137));
        using var ink = new SolidBrush(highContrast ? SystemColors.WindowText : Color.FromArgb(35, 60, 75));
        using var marking = new Pen(highContrast ? SystemColors.Window : Color.WhiteSmoke, .9f) { DashStyle = DashStyle.Dash };
        using var stop = new Pen(marking.Color, 1.2f);
        using var centerLine = new Pen(highContrast ? SystemColors.Window : Color.FromArgb(250, 201, 92), 1);
        using var tip = new AdjustableArrowCap(2.6f, 3);
        using var arrow = new Pen(marking.Color, 1.2f) { CustomEndCap = tip };

        var roads = geometry();
        var center = new PointF(Width / 2f, Height / 2f + 1);
        var entry = legClock is null ? 50f : 63f;
        var outbound = legClock is null ? 12f : 9f;
        var laneWidth = Math.Min(10, (legClock is null ? 45f : 22f) / Math.Max(1, roads.Values.Select(l => l.Length).DefaultIfEmpty().Max()));
        // Shape the approach bands from the actual marked lanes. One outbound lane is symbolic.
        if (legClock is null) g.FillRectangle(road, center.X - entry, center.Y - entry, entry * 2, entry * 2);
        else g.FillEllipse(road, center.X - entry - 6, center.Y - entry - 6, (entry + 6) * 2, (entry + 6) * 2);
        foreach (var (direction, lanes) in roads)
        {
            var clock = legClock?.Invoke(direction);
            var (fx, fy) = clock is int position
                ? (-MathF.Sin(position * MathF.PI / 6), MathF.Cos(position * MathF.PI / 6)) : direction switch
            {
                SignalDirection.Northbound => (0, -1), SignalDirection.Southbound => (0, 1),
                SignalDirection.Eastbound => (1, 0), _ => (-1, 0),
            };
            PointF At(float upstream, float lateral) => new(center.X - fx * upstream - fy * lateral, center.Y - fy * upstream + fx * lateral);
            var reach = clock.HasValue ? Height / 2f - 24 :
                fx != 0 ? Math.Min(245, Width / 2f - 90) : Height / 2f - 20;
            if (reach <= entry + 22 || lanes.Length == 0) continue;
            if (LaneSelected is not null) hitAreas.Add((direction, new(fx, fy), reach, entry, laneWidth, lanes.Length));
            float lanesWidth = lanes.Length * laneWidth;
            g.FillPolygon(road, [At(entry - 1, -outbound), At(reach, -outbound), At(reach, lanesWidth), At(entry - 1, lanesWidth)]);
            var storageMetres = storage?.Invoke(direction) ?? 0;
            if (lanes[^1] == (SignalTurn.Through | SignalTurn.Right) && storageMetres > 0)
            {
                var bayWidth = laneWidth * .85f;
                var bayEnd = entry + Math.Min(reach - entry - 2, 21 + (float)Math.Min(40, storageMetres / 2));
                g.FillPolygon(road, [At(entry + 1, lanesWidth - 1), At(bayEnd, lanesWidth - 1),
                    At(bayEnd - 7, lanesWidth + bayWidth), At(entry + 1, lanesWidth + bayWidth)]);
                g.DrawLine(marking, At(entry + 1, lanesWidth), At(bayEnd - 3, lanesWidth));
                g.DrawLine(arrow, At(entry + 16, lanesWidth + bayWidth * .5f), At(entry + 6, lanesWidth + bayWidth * .7f));
            }
            var allowed = preview?.Invoke(direction) ?? SignalTurn.None;
            var uTurnMetres = lanes[0] == (SignalTurn.UTurn | SignalTurn.Left) ? uTurnAuxiliary?.Invoke(direction) ?? 0 : 0;
            var uTurnWidth = uTurnMetres > 0 ? laneWidth : 0;
            if (uTurnWidth > 0)
            {
                var bayEnd = entry + Math.Min(reach - entry - 2, 21 + (float)Math.Min(40, uTurnMetres / 2));
                var taper = bayEnd - 7;
                g.FillPolygon(road, [At(entry, -12 - uTurnWidth), At(taper, -12 - uTurnWidth), At(bayEnd, -12), At(entry, 0)]);
                g.DrawLines(centerLine, [At(entry, -uTurnWidth), At(taper, -uTurnWidth), At(bayEnd, 0), At(reach, 0)]);
                g.DrawLine(marking, At(entry + 1, 0), At(taper, 0));
                if (allowed.HasFlag(SignalTurn.Left))
                    g.FillPolygon(green, [At(entry + 4, -.9f), At(bayEnd - 2, -.9f),
                        At(taper, -uTurnWidth + 1), At(entry + 4, -uTurnWidth + 1)]);
                var offset = -uTurnWidth / 2;
                g.DrawLines(arrow, [At(entry + 20, offset + 2), At(entry + 14, offset + 2),
                    At(entry + 14, offset - 2), At(entry + 20, offset - 2)]);
            }
            else g.DrawLine(centerLine, At(entry, 0), At(reach, 0));
            g.DrawLine(stop, At(entry, -uTurnWidth), At(entry, lanesWidth));
            for (var i = 0; i < lanes.Length; i++)
            {
                var offset = i * laneWidth + laneWidth / 2;
                var turns = lanes[i];
                if (i > 0) g.DrawLine(marking, At(entry + 1, i * laneWidth), At(reach, i * laneWidth));
                var phaseTurns = turns switch
                {
                    SignalTurn.Right when dedicatedRight?.Invoke(direction) != true => SignalTurn.Through,
                    _ => turns,
                };
                if (SelectedLane?.Invoke(direction, i) == true)
                {
                    g.FillPolygon(selected, [At(entry + 2, i * laneWidth), At(reach, i * laneWidth),
                        At(reach, (i + 1) * laneWidth), At(entry + 2, (i + 1) * laneWidth)]);
                }
                if ((allowed & phaseTurns) != 0 || branchPreview?.Invoke(direction, i) == true)
                    g.FillPolygon(turns == SignalTurn.Left && permissiveLeft?.Invoke(direction) == true ? yield : green, [At(entry + 4, offset - laneWidth * .43f), At(reach - 1, offset - laneWidth * .43f), At(reach - 1, offset + laneWidth * .43f), At(entry + 4, offset + laneWidth * .43f)]);
                if (turns.HasFlag(SignalTurn.Through)) g.DrawLine(arrow, At(entry + 28, offset), At(entry + 8, offset));
                if (turns.HasFlag(SignalTurn.Right)) g.DrawLine(arrow, At(entry + 26, offset - 2.5f), At(entry + 14, offset + 2.5f));
                if (turns.HasFlag(SignalTurn.UTurn) && !(i == 0 && uTurnWidth > 0 && preview is null))
                    g.DrawLines(arrow, [At(entry + 23, offset + 3f), At(entry + 18, offset + 3f),
                        At(entry + 18, offset), At(entry + 23, offset)]);
                var uTurnOnlyInSharedLane = turns.HasFlag(SignalTurn.UTurn) && allowed.HasFlag(SignalTurn.UTurn) &&
                    !allowed.HasFlag(SignalTurn.Left);
                if (turns.HasFlag(SignalTurn.Left) && !uTurnOnlyInSharedLane)
                {
                    var start = turns.HasFlag(SignalTurn.UTurn) ? offset - .5f : offset + 2.5f;
                    g.DrawLine(arrow, At(entry + 26, start), At(entry + 12, offset - 3f));
                }
            }
            var point = At(reach + 8, lanesWidth / 2);
            var label = clock is int angle ? $"{(angle == 0 ? 12 : angle)}시" : SignalAnalysis.DirectionName(direction);
            var size = g.MeasureString(label, Font);
            g.DrawString(label, Font, ink, point.X - size.Width / 2, point.Y - size.Height / 2);
        }
        var text = LaneSelected is not null ? "차로를 클릭하면 노면 방향 입력으로 이동" :
            preview is null ? "접근로·차로 개념도" : roads.Keys.Any(d => permissiveLeft?.Invoke(d) == true)
            ? "선택 현시 · 녹색 허용 차로 / 주황색 비보호 좌회전"
            : roads.Values.Any(lanes => lanes.Any(turn => turn.HasFlag(SignalTurn.UTurn)))
                ? "선택 현시 · 녹색 허용 차로 (보행녹색 유턴은 허용 시간만)"
                : "선택 현시 · 녹색 허용 차로";
        g.DrawString(text, Font, ink, 12, 8);
    }

    private (SignalDirection Direction, int Lane)? LaneAt(Point point)
    {
        var x = point.X - Width / 2f;
        var y = point.Y - Height / 2f - 1;
        foreach (var area in hitAreas)
        {
            var (fx, fy) = (area.Forward.X, area.Forward.Y);
            var upstream = -fx * x - fy * y;
            var lateral = -fy * x + fx * y;
            if (upstream < area.Entry || upstream > area.Reach + 18) continue;
            if (lateral < 0 || lateral >= area.LaneWidth * area.LaneCount) continue;
            return (area.Direction, Math.Clamp((int)(lateral / area.LaneWidth), 0, area.LaneCount - 1));
        }
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = LaneAt(e.Location) is null ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && LaneAt(e.Location) is { } lane)
            LaneSelected?.Invoke(lane.Direction, lane.Lane);
    }
}
