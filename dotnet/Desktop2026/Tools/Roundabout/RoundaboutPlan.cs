using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 회전교차로 plan in the style of the signal plan (Shared/Drawing/RoadPlanGeometry.cs):
// asphalt legs with entry and exit lanes, lane lines, splitter islands, yield lines, the 2013 lane-marking
// vectors (from each lane's permitted exits), the circulatory roadway with its lanes, the central island with
// a truck apron (a traversable island for 소형) and right-turn bypass lanes with their islands, using the
// 2013 RoadPlanGeometry. Legs are spaced evenly clockwise from north in row order, as before. Traffic
// circulates anticlockwise (right-hand traffic). Clicking a lane reports the lane; a leg or its name, the approach.
internal sealed class RoundaboutPlan : Control
{
    private readonly PlanMarkingHints markingHints = new();
    private static readonly Color Asphalt = Color.FromArgb(52, 63, 72);
    private static readonly Color SelectedRoad = Color.FromArgb(65, 82, 94);
    private static readonly Color Island = Color.FromArgb(162, 182, 158);
    private static readonly Color Apron = Color.FromArgb(126, 136, 142);

    internal sealed record Leg(string Name, int EntryLanes, int ExitLanes, RoundaboutBypass Bypass, bool Splitter,
        IReadOnlyList<RoundaboutLane> Lanes);

    private readonly Func<Leg[]> legs;
    private readonly Func<int> circulatingLanes;
    private readonly Func<bool> mini;
    private readonly Func<int?> selected;
    private (RoadArm Entry, RoadArm Exit, Leg Leg)[] arms = [];

    internal event Action<int>? ApproachSelected;
    internal event Action<int>? BypassSelected;
    private readonly List<(int Index, PointF[] Polygon)> bypassPaths = [];
    internal event Action<int, int>? LaneSelected;
    internal event Action<int?, Point>? LegMenuRequested;
    internal string PlanHint { get; set; } = "접근로 선택 · 차로 클릭 시 노면표시 · 우클릭으로 편집";
    internal Func<int, string?>? BadgeValue { get; set; }
    internal Func<int, Color?>? BadgeFill { get; set; }
    internal bool Stale { get; set; }
    internal Func<int, string>? TrafficSource { get; set; }
    internal Func<(int Origin, int Destination, bool Bypass, double Volume)?>? TrafficMovement { get; set; }
    internal Func<int, int, bool>? SelectedLane { get; set; }

    internal RoundaboutPlan(Func<Leg[]> legs, Func<int> circulatingLanes, Func<bool> mini, Func<int?> selected)
    {
        this.legs = legs;
        this.circulatingLanes = circulatingLanes;
        this.mini = mini;
        this.selected = selected;
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = Color.FromArgb(233, 239, 235);
    }

    private static PointF Outward(int index, int count)
    {
        var angle = MathF.Tau * index / count;
        return new PointF(MathF.Sin(angle), -MathF.Cos(angle));
    }

    internal static string DirectionLabel(int index, int count)
    {
        string[] bearings = ["북", "북동", "동", "남동", "남", "남서", "서", "북서"];
        return bearings[(int)Math.Round(index * 8d / count, MidpointRounding.AwayFromZero) % bearings.Length];
    }

    // Moves a centre point sideways along a leg (positive = towards the exit lanes).
    private static PointF Beside(PointF center, PointF outward, float across) =>
        new(center.X - across * outward.Y, center.Y + across * outward.X);

    private (float Lane, float Ring, float Inner, float Reach, float Gap, PointF Center) Layout(Leg[] rows)
    {
        var top = DesktopTheme.Px(this, 26);
        var side = Math.Min(ClientSize.Width, ClientSize.Height - top);
        var center = new PointF(ClientSize.Width / 2f, top + (ClientSize.Height - top) / 2f);
        var circulating = Math.Clamp(circulatingLanes(), 1, 2);
        var widest = rows.Select(leg => leg.EntryLanes + leg.ExitLanes + (leg.Bypass != RoundaboutBypass.None ? 1 : 0)).DefaultIfEmpty(2).Max();
        var singleLaneFourLeg = rows.Length == 4 && circulating == 1 &&
            rows.All(leg => leg.EntryLanes <= 1 && leg.ExitLanes <= 1);
        var upToTwoLanes = rows.All(leg => leg.EntryLanes <= 2 && leg.ExitLanes <= 2);
        // Give these approaches more of the available diagram width without widening the markings within a lane.
        var laneWidthShare = upToTwoLanes ? .54f : .46f;
        var lane = singleLaneFourLeg ? side / 16f : Math.Min(side / 16f, side * laneWidthShare / (widest + 2 * circulating + 5));
        var ring = mini() ? Math.Max(lane * (circulating + 1.6f), side * 0.12f) : Math.Max(lane * (circulating + 2.4f), side * 0.17f);
        // Legs must not overlap at the ring (many legs, wide legs): grow the ring to fit them.
        var perimeter = rows.Sum(leg => (leg.EntryLanes + leg.ExitLanes + 2.2f) * lane);
        ring = Math.Max(ring, perimeter / MathF.Tau * 1.15f);
        var inner = ring - circulating * lane - lane * 0.3f;
        return (lane, ring, inner, side * 0.45f, lane * 0.9f, center);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        markingHints.Clear();
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var ink = SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(35, 56, 58);
        var rows = legs();
        var movement = TrafficMovement?.Invoke();
        var hint = movement is { } move
            ? $"출발: {TrafficSource?.Invoke(move.Origin) ?? DirectionLabel(move.Origin, rows.Length)} → " +
                $"{DirectionLabel(move.Destination, rows.Length)}{(move.Bypass ? " (우회로)" : "")} · {move.Volume:N1} 대/시"
            : PlanHint;
        var textBounds = new Rectangle(DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 4),
            Math.Max(0, ClientSize.Width - DesktopTheme.Px(this, 16)), Font.Height + 2);
        TextRenderer.DrawText(graphics, hint, Font, textBounds, ink, TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(graphics, ClientRectangle);
        arms = [];
        bypassPaths.Clear();
        if (rows.Length < 2 || ClientSize.Width < 120 || ClientSize.Height < 120) return;
        var (w, ring, inner, reach, gap, center) = Layout(rows);
        if (w < 1 || reach <= ring + w) return;
        var horizontal = Math.Max(reach, ClientSize.Width / 2f - DesktopTheme.Px(this, 42));
        var vertical = Math.Max(reach, (ClientSize.Height - DesktopTheme.Px(this, 26)) / 2f - Font.Height);
        var length = Math.Min(horizontal, vertical);
        arms = rows.Select((leg, i) =>
        {
            var outward = Outward(i, rows.Length);
            var half = leg.Splitter ? gap / 2 : 0;
            return (new RoadArm(i, leg.EntryLanes, leg.ExitLanes, Beside(center, outward, -half), w, ring, length, outward),
                new RoadArm(i, leg.EntryLanes, leg.ExitLanes, Beside(center, outward, half), w, ring, length, outward), leg);
        }).ToArray();
        var outwards = arms.Select(arm => arm.Entry.Outward).ToArray();
        var yieldMarkings = new List<ChannelizedTurn>();

        // Right-turn bypass lanes (2013 RightTurn slip lane and island); a free bypass merges with an added lane.
        using (var pavement = new SolidBrush(Asphalt))
        using (var kerb = new Pen(Color.WhiteSmoke, 1.15f) { LineJoin = LineJoin.Round })
        using (var islandFill = new SolidBrush(Island))
        {
            for (var i = 0; i < arms.Length; i++)
            {
                if (arms[i].Leg.Bypass == RoundaboutBypass.None || arms[i].Leg.EntryLanes == 0 ||
                    SignalDrawingMap.RightTurnDestination(outwards, i) is not int destination) continue;
                var free = arms[i].Leg.Bypass == RoundaboutBypass.Free;
                var plan = RoadPlanGeometry.RightTurn(arms[i].Entry, arms[destination].Exit, 0, free ? 40 : 0);
                PointF[] polygon = [.. plan.OuterKerb, .. plan.InnerKerb.Reverse()];
                graphics.FillPolygon(pavement, polygon);
                bypassPaths.Add((i, polygon));
                graphics.DrawLines(kerb, plan.OuterKerb);
                graphics.FillPolygon(islandFill, plan.Island);
                graphics.DrawLines(kerb, [plan.Island[^2], plan.Island[^1], plan.Island[0]]);
                if (free)
                {
                    var added = RoadPlanGeometry.AuxiliaryLaneOutline(arms[destination].Exit, false, 40, plan.ExitJoin);
                    graphics.FillPolygon(pavement, added);
                    bypassPaths.Add((i, added));
                    graphics.DrawLines(kerb, added[1..]);
                }
                else yieldMarkings.Add(plan);
            }
        }

        foreach (var (entry, exit, leg) in arms) DrawLeg(graphics, entry, exit, leg, gap);

        // Circulatory roadway, its lanes, the truck apron and the central island.
        using (var road = new SolidBrush(Asphalt))
            graphics.FillEllipse(road, center.X - ring, center.Y - ring, ring * 2, ring * 2);
        var circulating = Math.Clamp(circulatingLanes(), 1, 2);
        using var dashed = new Pen(Color.WhiteSmoke, 1) { DashStyle = DashStyle.Dash, DashPattern = [5, 4] };
        for (var lane = 1; lane < circulating; lane++)
        {
            var radius = ring - lane * w;
            graphics.DrawEllipse(dashed, center.X - radius, center.Y - radius, radius * 2, radius * 2);
        }
        using (var kerb = new Pen(Color.WhiteSmoke, 1.2f))
        {
            if (mini())
            {
                // 소형: a traversable painted island.
                using var paint = new SolidBrush(Color.FromArgb(205, 211, 214));
                graphics.FillEllipse(paint, center.X - inner, center.Y - inner, inner * 2, inner * 2);
                graphics.DrawEllipse(dashed, center.X - inner, center.Y - inner, inner * 2, inner * 2);
            }
            else
            {
                using var apron = new SolidBrush(Apron);
                using var island = new SolidBrush(Island);
                var core = inner - w * 0.55f;
                graphics.FillEllipse(apron, center.X - inner, center.Y - inner, inner * 2, inner * 2);
                graphics.FillEllipse(island, center.X - core, center.Y - core, core * 2, core * 2);
                graphics.DrawEllipse(kerb, center.X - inner, center.Y - inner, inner * 2, inner * 2);
            }
        }
        // Paint the bypass markings after the approach pavement, which covers the end of the slip lane.
        foreach (var marking in yieldMarkings) DrawBypassYield(graphics, marking, w);
        // Anticlockwise circulation arrows on the roadway.
        using (var tip = new AdjustableArrowCap(2.6f, 2.6f))
        using (var arrow = new Pen(Color.WhiteSmoke, Math.Max(1.2f, w * 0.12f)) { CustomEndCap = tip })
        {
            var radius = ring - circulating * w / 2;
            var box = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
            for (var i = 0; i < arms.Length; i++)
            {
                // Midway between legs i and i+1 (GDI angles run clockwise from east).
                var middle = (360f * (i + 0.5f) / arms.Length) - 90;
                graphics.DrawArc(arrow, box, middle + 10, -20);
            }
        }
        if (movement is { } highlighted) DrawMovement(graphics, highlighted, center, ring - circulating * w / 2);
        for (var i = 0; i < arms.Length; i++) DrawBadge(graphics, i);
        if (Stale && DesktopTheme.CustomColors)
        {
            using var fade = new SolidBrush(Color.FromArgb(155, BackColor));
            graphics.FillRectangle(fade, ClientRectangle);
        }
    }

    private static void DrawBypassYield(Graphics graphics, ChannelizedTurn turn, float laneWidth)
    {
        PointF Across(int sample, float fraction)
        {
            var a = turn.InnerKerb[sample];
            var b = turn.OuterKerb[sample];
            return new PointF(a.X + (b.X - a.X) * fraction, a.Y + (b.Y - a.Y) * fraction);
        }
        var end = turn.InnerKerb.Length - 1;
        RoadMarkings.DrawYieldLine(graphics, Across(end - 3, 0), Across(end - 3, 1), laneWidth);
        var baseCenter = Across(end - 8, .5f);
        var upstream = Across(end - 13, .5f);
        RoadMarkings.DrawYieldTriangle(graphics, baseCenter,
            new PointF(upstream.X - baseCenter.X, upstream.Y - baseCenter.Y), laneWidth);
    }

    private void DrawMovement(Graphics graphics, (int Origin, int Destination, bool Bypass, double Volume) move,
        PointF center, float radius)
    {
        if (move.Origin >= arms.Length || move.Destination >= arms.Length) return;
        var entry = arms[move.Origin].Entry;
        var exit = arms[move.Destination].Exit;
        var laneWidth = entry.LaneWidth;
        using var tip = new AdjustableArrowCap(3, 4);
        using var line = new Pen(Color.FromArgb(255, 179, 79), Math.Max(2f, laneWidth * .21f)) { CustomEndCap = tip };
        var start = entry.Map(-laneWidth / 2, entry.End);
        var end = exit.Map(exit.LaneWidth / 2, exit.End);
        if (move.Bypass && arms[move.Origin].Leg.Bypass != RoundaboutBypass.None && move.Origin != move.Destination)
        {
            var slip = RoadPlanGeometry.RightTurn(entry, exit, 0, 0);
            PointF[] points = [start, .. slip.Curve, end];
            graphics.DrawLines(line, points);
            return;
        }
        var from = move.Origin * 360f / arms.Length - 90;
        var to = move.Destination * 360f / arms.Length - 90;
        var sweep = -((from - to + 360) % 360);
        if (sweep == 0) sweep = -360;
        PointF At(float angle)
        {
            var radians = angle * MathF.PI / 180;
            return new PointF(center.X + radius * MathF.Cos(radians), center.Y + radius * MathF.Sin(radians));
        }
        using var path = new GraphicsPath();
        path.AddLine(start, At(from));
        if (sweep == -360)
        {
            path.AddArc(center.X - radius, center.Y - radius, 2 * radius, 2 * radius, from, -180);
            path.AddArc(center.X - radius, center.Y - radius, 2 * radius, 2 * radius, from - 180, -180);
        }
        else
            path.AddArc(center.X - radius, center.Y - radius, 2 * radius, 2 * radius, from, sweep);
        path.AddLine(At(from + sweep), end);
        graphics.DrawPath(line, path);
    }

    private void DrawLeg(Graphics graphics, RoadArm entry, RoadArm exit, Leg leg, float gap)
    {
        var w = entry.LaneWidth;
        var half = leg.Splitter ? gap / 2 : 0;
        var far = -entry.End;
        var near = -entry.Junction * 0.6f;
        var left = -half - leg.EntryLanes * w;
        var right = half + leg.ExitLanes * w;
        var isSelected = selected() == entry.Index;
        var state = graphics.Save();
        using var transform = new Matrix(-entry.Outward.Y, entry.Outward.X, -entry.Outward.X, -entry.Outward.Y,
            (entry.Center.X + exit.Center.X) / 2, (entry.Center.Y + exit.Center.Y) / 2);
        graphics.MultiplyTransform(transform);
        using (var background = new SolidBrush(isSelected ? SelectedRoad : Asphalt))
            graphics.FillRectangle(background, left, far, right - left, near - far);
        using var edge = new Pen(isSelected ? Color.LightSkyBlue : Color.FromArgb(222, 227, 231), 1.2f);
        graphics.DrawLine(edge, left, far, left, near);
        graphics.DrawLine(edge, right, far, right, near);

        var ring = -entry.Junction;
        var yieldAt = ring - Math.Max(2, w * 0.35f);
        if (SelectedLane is { } lanePicked)
        {
            using var fill = new SolidBrush(Color.FromArgb(37, 108, 137));
            for (var lane = 0; lane < leg.EntryLanes; lane++)
                if (lanePicked(entry.Index, lane)) graphics.FillRectangle(fill, -half - w * (lane + 1), far, w, yieldAt - far);
        }
        using var dashed = new Pen(Color.WhiteSmoke, 1) { DashStyle = DashStyle.Dash, DashPattern = [5, 4] };
        for (var lane = 1; lane < leg.EntryLanes; lane++) graphics.DrawLine(dashed, -half - lane * w, far, -half - lane * w, yieldAt);
        for (var lane = 1; lane < leg.ExitLanes; lane++) graphics.DrawLine(dashed, half + lane * w, far, half + lane * w, ring);

        // Splitter island between entry and exit, otherwise a centre line.
        using var centre = new Pen(Color.FromArgb(245, 192, 54), 1.35f);
        var islandEnd = Math.Max(far, ring - w * 4.2f);
        if (leg.Splitter && leg.EntryLanes > 0 && leg.ExitLanes > 0)
        {
            using var islandFill = new SolidBrush(Island);
            using var kerb = new Pen(Color.WhiteSmoke, 1.1f);
            PointF[] island = [new(-half, ring - w * 0.55f), new(half, ring - w * 0.55f), new(half * 0.55f, islandEnd + w * 0.6f),
                new(0, islandEnd), new(-half * 0.55f, islandEnd + w * 0.6f)];
            graphics.FillPolygon(islandFill, island);
            graphics.DrawPolygon(kerb, island);
            graphics.DrawLine(centre, 0, far, 0, islandEnd);
        }
        else if (leg.EntryLanes > 0 && leg.ExitLanes > 0)
            graphics.DrawLine(centre, 0, far, 0, ring);

        if (leg.EntryLanes > 0)
        {
            RoadMarkings.DrawYieldLine(graphics, new PointF(left, yieldAt), new PointF(-half, yieldAt), w);
            for (var lane = 0; lane < leg.EntryLanes; lane++)
            {
                var turns = lane < leg.Lanes.Count ? Turns(entry.Index, leg.Lanes[lane]) : SignalTurn.None;
                var box = RoadMarkings.PlanBox(-half - w * (lane + .5f), far, yieldAt, w, RoadMarkings.ApproachClearance(w));
                RoadMarkings.Draw(graphics, DiagramMarking(turns), box, RoadMarkingStyle.Roundabout, plan: true);
                markingHints.Add(entry, new RectangleF(-w * (lane + 1), far, w, yieldAt - far), turns);
            }
        }
        graphics.Restore(state);
    }

    // Figure 3-57 shows the other exits without a U-turn hook on shared lanes.
    internal static SignalTurn DiagramMarking(SignalTurn turns) =>
        turns == SignalTurn.UTurn ? turns : turns & ~SignalTurn.UTurn;

    // Lane marking from the exits a lane may use, by the angle between the legs.
    internal static SignalTurn TurnForExit(int source, int destination, int count) => source == destination
        ? SignalTurn.UTurn
        : SignalDrawingMap.Movement(Outward(source, count), Outward(destination, count)) switch
        {
            RoadMovement.Straight => SignalTurn.Through,
            RoadMovement.Right => SignalTurn.Right,
            _ => SignalTurn.Left,
        };

    private SignalTurn Turns(int source, RoundaboutLane lane)
    {
        var turns = lane.UTurn ? SignalTurn.UTurn : SignalTurn.None;
        foreach (var destination in lane.Destinations)
            if (destination >= 0 && destination < arms.Length)
                turns |= TurnForExit(source, destination, arms.Length);
        return turns;
    }

    private RectangleF BadgeBounds(int index)
    {
        var (entry, exit, _) = arms[index];
        var distance = entry.End + entry.LaneWidth * 1.8f;
        var a = entry.Map(0, distance);
        var b = exit.Map(0, distance);
        var point = new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        var text = BadgeText(index);
        var width = Math.Min(ClientSize.Width, Math.Max(DesktopTheme.Px(this, 40),
            TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + 12));
        var height = Font.Height + 6;
        var left = Math.Clamp(point.X - width / 2, 0, Math.Max(0, ClientSize.Width - width));
        var top = Math.Clamp(point.Y - height / 2, DesktopTheme.Px(this, 22), Math.Max(0, ClientSize.Height - height));
        return new RectangleF(left, top, width, height);
    }

    private string BadgeText(int index) => BadgeValue?.Invoke(index) is { Length: > 0 } value
        ? $"{arms[index].Leg.Name} · {value}" : arms[index].Leg.Name;

    private void DrawBadge(Graphics graphics, int index)
    {
        var bounds = Rectangle.Round(BadgeBounds(index));
        var picked = selected() == index;
        var grade = DesktopTheme.CustomColors ? BadgeFill?.Invoke(index) : null;
        var fill = grade ?? (picked ? Color.FromArgb(29, 83, 114) : Color.White);
        RoundedChrome.Draw(graphics, bounds, DeviceDpi, fill,
            picked && grade.HasValue ? DesktopTheme.Accent : Color.FromArgb(115, 134, 127));
        TextRenderer.DrawText(graphics, BadgeText(index), Font, bounds, picked && !grade.HasValue ? Color.White : Color.FromArgb(35, 56, 58),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    private (int Approach, int? Lane)? HitTest(Point point)
    {
        if (BypassSelected is not null)
            foreach (var (index, polygon) in bypassPaths)
            {
                using var path = new GraphicsPath();
                path.AddPolygon(polygon);
                if (path.IsVisible(point)) return (index, -1);
            }
        for (var i = 0; i < arms.Length; i++)
            if (BadgeBounds(i).Contains(point)) return (i, null);
        for (var i = 0; i < arms.Length; i++)
        {
            var (entry, exit, _) = arms[i];
            if (entry.LaneAt(point) is int lane) return (i, lane);
            if (exit.ContainsRoad(point) || entry.ContainsRoad(point)) return (i, null);
        }
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        markingHints.Update(this, e.Location);
        Cursor = HitTest(e.Location) is null ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var target = HitTest(e.Location);
        if (e.Button == MouseButtons.Right)
        {
            LegMenuRequested?.Invoke(target?.Approach, e.Location);
            return;
        }
        if (e.Button != MouseButtons.Left || target is not { } hit) return;
        Focus();
        if (hit.Lane == -1 && BypassSelected is { } bypass) bypass(hit.Approach);
        else if (hit.Lane is int lane && LaneSelected is not null) LaneSelected(hit.Approach, lane);
        else ApproachSelected?.Invoke(hit.Approach);
    }
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (arms.Length == 0) return;
        var index = selected() ?? 0;
        switch (e.KeyCode)
        {
            case Keys.Left:
            case Keys.Up:
                ApproachSelected?.Invoke((index + arms.Length - 1) % arms.Length);
                break;
            case Keys.Right:
            case Keys.Down:
                ApproachSelected?.Invoke((index + 1) % arms.Length);
                break;
            case Keys.Enter when LegMenuRequested is not null:
            case Keys.Apps when LegMenuRequested is not null:
                var badge = BadgeBounds(index);
                LegMenuRequested.Invoke(index, Point.Round(new PointF(badge.Left, badge.Bottom)));
                break;
            default:
                return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) markingHints.Dispose();
        base.Dispose(disposing);
    }
}
