using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// 회전교차로 plan in the style of the signal plan (Shared/Drawing/RoadPlanGeometry.cs):
// asphalt legs with entry and exit lanes, lane lines, splitter islands, yield lines, the 2013 lane-marking
// vectors (from each lane's permitted exits), the circulatory roadway with its lanes, the central island with
// a truck apron (a traversable island for 소형) and right-turn bypass lanes with their islands. Traffic
// circulates anticlockwise (right-hand traffic). Clicking a lane reports the lane; a leg or its name, the approach.
internal sealed class RoundaboutPlan : IntersectionDrawing
{
    private readonly PlanMarkingHints markingHints = new();
    private readonly DiagramCrossfade<Geometry, (int Lanes, bool Mini, int BypassMask, int LegCount)> geometryFade;
    private readonly MotionClock approachMotion;
    private RoundaboutBearing? enteringApproach;
    private static readonly Color Asphalt = Color.FromArgb(52, 63, 72);
    private static readonly Color SelectedRoad = Color.FromArgb(65, 82, 94);
    private static readonly Color Island = Color.FromArgb(162, 182, 158);
    private static readonly Color Apron = Color.FromArgb(126, 136, 142);

    internal sealed record Leg(string Name, int EntryLanes, int ExitLanes, RoundaboutBypass Bypass, bool Splitter,
        IReadOnlyList<RoundaboutLane> Lanes, RoundaboutBearing? Bearing = null);
    private sealed record Geometry(Leg[] Legs, int CirculatingLanes, bool Mini);

    private readonly Func<Leg[]> legs;
    private readonly Func<int> circulatingLanes;
    private readonly Func<bool> mini;
    private readonly Func<int?> selected;
    private (RoadArm Entry, RoadArm Exit, Leg Leg)[] arms = [];

    internal event Action<int>? ApproachSelected;
    internal event Action<int>? BypassSelected;
    private readonly List<(int Index, PointF[] Polygon)> bypassPaths = [];
    private RectangleF[]? bypassBadgeSlots;
    internal RectangleF BypassBounds { get; private set; }

    internal bool ApproachEndsClear { get; private set; }
    internal IReadOnlyList<float> BypassEndErrors { get; private set; } = [];

    private sealed record BypassDrawing(int Approach, ChannelizedTurn Turn, PointF[] Pavement, PointF[]? Merge);

    internal event Action<int, int>? LaneSelected;
    internal event Action<int, int>? LaneCountRequested;
    internal Func<int, int, bool>? CanChangeLanes { get; set; }
    internal Func<IEnumerable<RoundaboutBearing>>? AddableBearings { get; set; }
    internal event Action<RoundaboutBearing>? BearingRequested;
    internal event Action<int?, Point>? LegMenuRequested;
    internal Func<int, int, string>? MovementTitle { get; set; }
    internal string PlanHint { get; set; } = "접근로 선택 · 차로 클릭 시 노면표시 · 우클릭으로 편집";
    internal Func<int, string?>? BadgeValue { get; set; }
    internal Func<int, Color?>? BadgeFill { get; set; }
    private (string Text, Color? Grade)[]? precedingBadges;
    private MotionClock? badgeMotion;
    internal bool Stale { get; set; }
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
        BackColor = Theme.Tone(Color.FromArgb(233, 239, 235));
        geometryFade = new(this, sampleInCapture: true);
        approachMotion = new(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        Disposed += (_, _) => badgeMotion?.Dispose();
    }

    internal void AnimateAddedApproach(RoundaboutBearing bearing)
    {
        if (!MotionClock.Allowed || !Visible) return;
        enteringApproach = bearing;
        approachMotion.Start(MotionClock.Normal);
    }

    internal void TransitionBadgeValues(Action select)
    {
        precedingBadges = MotionClock.Allowed && Visible
            ? Enumerable.Range(0, arms.Length).Select(index => (BadgeText(index), BadgeFill?.Invoke(index))).ToArray() : null;
        select();
        if (precedingBadges is { Length: > 0 })
        {
            badgeMotion ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
            badgeMotion.Start(MotionClock.Short);
        }
        Invalidate();
    }

    internal static RoundaboutBearing[] DefaultBearings(int count) => count switch
    {
        3 => [RoundaboutBearing.North, RoundaboutBearing.East, RoundaboutBearing.South],
        4 => [RoundaboutBearing.North, RoundaboutBearing.East, RoundaboutBearing.South, RoundaboutBearing.West],
        5 => [RoundaboutBearing.North, RoundaboutBearing.Northeast, RoundaboutBearing.East, RoundaboutBearing.South, RoundaboutBearing.West],
        6 => [RoundaboutBearing.North, RoundaboutBearing.Northeast, RoundaboutBearing.East, RoundaboutBearing.South, RoundaboutBearing.Southwest, RoundaboutBearing.West],
        _ => [],
    };

    internal static RoundaboutBearing[] ResolveBearings(IReadOnlyList<RoundaboutApproach> approaches)
    {
        var defaults = DefaultBearings(approaches.Count);
        if (defaults.Length == 0) throw new InvalidDataException("접근로는 3~6개까지 입력할 수 있습니다.");
        var remaining = Enum.GetValues<RoundaboutBearing>().ToHashSet();
        foreach (var approach in approaches)
            if (approach.Bearing is { } bearing && !remaining.Remove(bearing))
                throw new InvalidDataException("접근로 방위는 서로 달라야 합니다.");
        return approaches.Select((approach, index) =>
        {
            if (approach.Bearing is { } selected) return selected;
            var available = defaults.Concat(Enum.GetValues<RoundaboutBearing>()).Where(remaining.Contains);
            var bearing = remaining.Contains(defaults[index]) ? defaults[index] : available.First();
            remaining.Remove(bearing);
            return bearing;
        }).ToArray();
    }

    internal static string DirectionLabel(int index, int count) => DirectionLabel(DefaultBearings(count)[index]);
    internal static string DirectionLabel(RoundaboutBearing bearing) => SignalDrawingMap.LegDirectionLabel((int)bearing);

    private static RoundaboutBearing BearingAt(Leg[] rows, int index) =>
        rows[index].Bearing ?? DefaultBearings(rows.Length)[index];

    // Moves a centre point sideways along a leg (positive = towards the exit lanes).
    private static PointF Beside(PointF center, PointF outward, float across) =>
        new(center.X - across * outward.Y, center.Y + across * outward.X);

    private (float Lane, float Ring, float Inner, float Reach, float Gap, PointF Center) PlanGeometry(Geometry shape)
    {
        var rows = shape.Legs;
        var top = DesktopTheme.Px(this, 26); // grid-exempt: 회전교차로 도면 내부
        var side = Math.Min(ClientSize.Width, ClientSize.Height - top);
        var center = new PointF(ClientSize.Width / 2f, top + (ClientSize.Height - top) / 2f);
        var circulating = shape.CirculatingLanes;
        var widest = rows.Select(leg => leg.EntryLanes + leg.ExitLanes + (leg.Bypass != RoundaboutBypass.None ? 1 : 0)).DefaultIfEmpty(2).Max();
        var singleLaneFourLeg = rows.Length == 4 && circulating == 1 &&
            rows.All(leg => leg.EntryLanes <= 1 && leg.ExitLanes <= 1);
        var upToTwoLanes = rows.All(leg => leg.EntryLanes <= 2 && leg.ExitLanes <= 2);
        // Give these approaches more of the available diagram width without widening the markings within a lane.
        var laneWidthShare = upToTwoLanes ? .54f : .46f;
        var lane = singleLaneFourLeg ? side / 16f : Math.Min(side / 16f, side * laneWidthShare / (widest + 2 * circulating + 5));
        var ring = shape.Mini ? Math.Max(lane * (circulating + 1.6f), side * 0.12f) : Math.Max(lane * (circulating + 2.4f), side * 0.17f);
        // Legs must not overlap at the ring (many legs, wide legs): grow the ring to fit them.
        var perimeter = rows.Sum(leg => (leg.EntryLanes + leg.ExitLanes + 2.2f) * lane);
        ring = Math.Max(ring, perimeter / MathF.Tau * 1.15f);
        var inner = ring - circulating * lane - lane * 0.3f;
        return (lane, ring, inner, side * 0.45f, lane * 0.9f, center);
    }

    internal void RefreshLegs()
    {
        arms = [];
        bypassPaths.Clear();
        bypassBadgeSlots = null;
        BypassBounds = RectangleF.Empty;
        BypassEndErrors = [];
        Invalidate();
    }

    protected override void DrawIntersection(PaintEventArgs e)
    {
        var rows = legs();
        var shape = new Geometry(rows, Math.Clamp(circulatingLanes(), 1, 2), mini());
        var bypassMask = 0;
        for (var index = 0; index < rows.Length; index++)
            bypassMask |= (int)rows[index].Bypass << (2 * index);
        geometryFade.Draw(e.Graphics, shape, (shape.CirculatingLanes, shape.Mini, bypassMask, rows.Length),
            (graphics, state) => Draw(graphics, state, interactive: ReferenceEquals(state, shape)));
        if (arms.Length == 0) return;
        for (var i = 0; i < arms.Length; i++) DrawBadge(e.Graphics, i);
        DrawPlanButtons(e.Graphics);
        if (Stale && DesktopTheme.CustomColors)
        {
            using var fade = new SolidBrush(Color.FromArgb(155, BackColor));
            e.Graphics.FillRectangle(fade, ClientRectangle);
        }
    }

    private void Draw(Graphics graphics, Geometry shape, bool interactive)
    {
        markingHints.Clear();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var ink = SystemInformation.HighContrast ? SystemColors.WindowText : Theme.Tone(Color.FromArgb(35, 56, 58));
        var rows = shape.Legs;
        var movement = interactive ? TrafficMovement?.Invoke() : null;
        var hint = movement is { } move
            ? $"{DirectionLabel(BearingAt(rows, move.Origin))} " +
                $"{(move.Bypass ? "우회로" : MovementTitle?.Invoke(move.Origin, move.Destination))} · {move.Volume:#,0.##} 대/시"
            : PlanHint;
        var textBounds = new Rectangle(DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 4),
            Math.Max(0, ClientSize.Width - DesktopTheme.Px(this, 16)), Font.Height + 2);
        CenteredText.Draw(graphics, hint, Font, textBounds, ink, TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(graphics, ClientRectangle);
        arms = [];
        bypassPaths.Clear();
        bypassBadgeSlots = null;
        BypassBounds = RectangleF.Empty;
        BypassEndErrors = [];
        if (rows.Length < 2 || ClientSize.Width < 120 || ClientSize.Height < 120) return;
        var (w, ring, inner, reach, gap, center) = PlanGeometry(shape);
        if (w < 1 || reach <= ring + w) return;
        var horizontal = Math.Max(reach, ClientSize.Width / 2f - DesktopTheme.Px(this, 42)); // grid-exempt: 회전교차로 도면 내부
        var vertical = Math.Max(reach, (ClientSize.Height - DesktopTheme.Px(this, 26)) / 2f - Font.Height); // grid-exempt: 회전교차로 도면 내부
        var length = Math.Min(horizontal, vertical);
        (RoadArm Entry, RoadArm Exit, Leg Leg)[] BuildArms(float scale) => rows.Select((leg, i) =>
        {
            var outward = SignalDrawingMap.Outward((int)BearingAt(rows, i));
            var half = leg.Splitter ? gap * scale / 2 : 0;
            leg = leg with { Bearing = BearingAt(rows, i) };
            var end = length;
            if (CanChangeLanes is not null && IsCardinal(outward))
            {
                var badge = InputBadgeSize(leg.Name);
                var room = Math.Abs(outward.X) > .5f ? Math.Min(center.X, ClientSize.Width - center.X) - badge.Width :
                    Math.Min(center.Y - DesktopTheme.Px(this, 22), ClientSize.Height - center.Y) - 2 * badge.Height; // grid-exempt: 회전교차로 도면 내부
                end = Math.Min(length, room - DesktopTheme.Px(this, 10)); // grid-exempt: 회전교차로 도면 내부
            }
            return (new RoadArm(i, leg.EntryLanes, leg.ExitLanes, Beside(center, outward, -half), w * scale, ring * scale, end * scale, outward),
                new RoadArm(i, leg.EntryLanes, leg.ExitLanes, Beside(center, outward, half), w * scale, ring * scale, end * scale, outward), leg);
        }).ToArray();

        arms = BuildArms(1);
        var scale = 1f;
        var originalSlots = rows.Any(row => row.Bypass != RoundaboutBypass.None)
            ? Enumerable.Range(0, arms.Length).Select(BadgeBounds).ToArray() : null;
        var originalEnds = originalSlots is null ? null : arms.Select(arm => arm.Entry.End).ToArray();
        var bypasses = BuildBypasses(scale);
        if (bypasses.Count > 0)
        {
            // Keep end labels and their hit rectangles in the original space reserved for them.
            bypassBadgeSlots = originalSlots!;
            var labels = new List<RectangleF>(bypassBadgeSlots);
            if (CanChangeLanes is not null)
                for (var i = 0; i < arms.Length; i++)
                {
                    var (minus, plus) = StepperBounds(i);
                    labels.Add(minus);
                    labels.Add(plus);
                }

            var available = RectangleF.FromLTRB(0, textBounds.Bottom, ClientSize.Width, ClientSize.Height);
            while (true)
            {
                using var pavement = BypassPavement(bypasses);
                var inkMargin = Math.Max(3.4f, w * scale * .31f) / 2 + 1;
                var bounds = RectangleF.Inflate(pavement.GetBounds(graphics), inkMargin, inkMargin);
                BypassBounds = bounds;
                ApproachEndsClear = true;
                var freeEndsClear = true;
                foreach (var bypass in bypasses)
                {
                    var index = (bypass.Approach + arms.Length - 1) % arms.Length;
                    var (entry, exit, _) = arms[index];
                    // Include both sides of the road and the outer half of each shoulder.
                    // Result badges can already cover the original end at small heights.
                    var start = CanChangeLanes is null ? originalEnds![index] : entry.Junction;
                    if (entry.End <= start) continue;
                    var left = -entry.InboundWidth - inkMargin;
                    var right = exit.OutboundWidth + inkMargin;
                    using var road = new GraphicsPath();
                    road.AddPolygon([entry.Map(left, start), entry.Map(left, entry.End),
                        exit.Map(right, exit.End), exit.Map(right, start)]);
                    using var footprint = new Region(road);
                    if (!available.Contains(road.GetBounds()) || labels.Any(label => footprint.IsVisible(label)))
                    {
                        ApproachEndsClear = false;
                        if (bypass.Merge != null) freeEndsClear = false;
                    }
                }
                if (freeEndsClear && available.Contains(bounds) && labels.All(label => !pavement.IsVisible(RectangleF.Inflate(label, inkMargin, inkMargin))))
                    break;
                // Do not reduce a lane below one drawable pixel in a collapsed control.
                if (w * scale * .92f < 1) break;
                scale *= .92f;
                arms = BuildArms(scale);
                bypasses = BuildBypasses(scale);
            }
        }
        BypassEndErrors = bypasses.Select(b =>
        {
            var target = arms[(b.Approach + arms.Length - 1) % arms.Length].Exit;
            return Math.Abs((b.Merge ?? b.Pavement).Max(point => target.Unmap(point).Distance) - target.End);
        }).ToArray();
        w *= scale;
        ring *= scale;
        inner *= scale;
        length *= scale;
        gap *= scale;

        using var strip = Shoulder(w);
        graphics.DrawEllipse(strip, center.X - ring, center.Y - ring, ring * 2, ring * 2);
        using var bypassPavement = bypasses.Count > 0 ? BypassPavement(bypasses) : null;

        if (bypassPavement is not null)
        {
            using var pavement = new SolidBrush(Asphalt);
            using var kerb = new Pen(Color.WhiteSmoke, 1.15f) { LineJoin = LineJoin.Round };
            using var islandFill = new SolidBrush(Island);
            foreach (var bypass in bypasses)
            {
                graphics.DrawLines(strip, bypass.Turn.OuterKerb);
                bypassPaths.Add((bypass.Approach, bypass.Pavement));
                if (bypass.Merge is { } merge)
                {
                    graphics.DrawLines(strip, merge[1..]);
                    bypassPaths.Add((bypass.Approach, merge));
                }
            }
            graphics.FillRegion(pavement, bypassPavement);
            // Draw only the exposed kerb. The overlap between the slip lane and
            // its merge taper is paved continuously.
            var state = graphics.Save();
            graphics.ExcludeClip(bypassPavement);
            foreach (var bypass in bypasses)
            {
                graphics.DrawLines(kerb, bypass.Turn.OuterKerb);
                if (bypass.Merge is { } merge)
                {
                    // Clip the slanted stroke at the transverse end line instead of
                    // leaving a diagonal pen cap. Keep the taper polygon unchanged.
                    var exit = arms[(bypass.Approach + arms.Length - 1) % arms.Length].Exit;
                    var edge = exit.OutboundWidth;
                    var pad = exit.LaneWidth + strip.Width;
                    using var clip = new GraphicsPath();
                    clip.AddPolygon([exit.Map(edge - pad, 0), exit.Map(edge + pad, 0),
                        exit.Map(edge + pad, exit.End), exit.Map(edge - pad, exit.End)]);
                    var saved = graphics.Save();
                    graphics.SetClip(clip, CombineMode.Intersect);
                    using var line = (Pen)kerb.Clone();
                    line.EndCap = LineCap.Square;
                    graphics.DrawLines(line, merge[1..]);
                    graphics.Restore(saved);
                }
            }
            graphics.Restore(state);
            foreach (var bypass in bypasses)
            {
                var island = bypass.Turn.Island;
                if (bypass.Merge is null)
                {
                    // Omit slivers when the inner curve nearly touches the road corner.
                    if (island.Length < 4) continue;
                    var corner = island[^1];
                    var middle = island[(island.Length - 1) / 2];
                    if (MathF.Abs(corner.X - middle.X) + MathF.Abs(corner.Y - middle.Y) < w * .6f) continue;
                    graphics.FillPolygon(islandFill, island);
                    graphics.DrawPolygon(kerb, island);
                }
                else graphics.FillPolygon(islandFill, island);
            }
        }

        using var approachEdges = bypassPavement?.Clone();
        if (approachEdges is not null)
            foreach (var bypass in bypasses)
            {
                if (bypass.Merge is not { } merge) continue;
                var exit = arms[(bypass.Approach + arms.Length - 1) % arms.Length].Exit;
                var edge = exit.OutboundWidth;
                var start = exit.Unmap(merge[0]).Distance;
                var end = exit.Unmap(merge[^1]).Distance;
                // The common seam lies on the approach edge; cover the inboard half of its stroke as well.
                var overlap = strip.Width / 2 + 1;
                using var seam = new GraphicsPath();
                seam.AddPolygon([merge[0], merge[^1], exit.Map(edge - overlap, end), exit.Map(edge - overlap, start)]);
                approachEdges.Union(seam);
            }

        var approachProgress = interactive && enteringApproach is not null
            ? approachMotion.At(MotionClock.Normal, 0, MotionClock.Out)
            : 1;
        foreach (var (entry, exit, leg) in arms)
        {
            var offset = leg.Bearing == enteringApproach ? (float)(1 - approachProgress) * (length - ring) : 0;
            DrawLeg(graphics, entry, exit, leg, gap, offset, approachEdges);
        }
        if (interactive && approachProgress >= 1) enteringApproach = null;

        // Circulatory roadway, its lanes, the truck apron and the central island.
        using (var road = new SolidBrush(Asphalt))
            graphics.FillEllipse(road, center.X - ring, center.Y - ring, ring * 2, ring * 2);
        var circulating = shape.CirculatingLanes;
        using var dashed = new Pen(Color.WhiteSmoke, 1) { DashStyle = DashStyle.Dash, DashPattern = [5, 4] };
        for (var lane = 1; lane < circulating; lane++)
        {
            var radius = ring - lane * w;
            graphics.DrawEllipse(dashed, center.X - radius, center.Y - radius, radius * 2, radius * 2);
        }
        using (var kerb = new Pen(Color.WhiteSmoke, 1.2f))
        {
            graphics.DrawEllipse(strip, center.X - inner, center.Y - inner, inner * 2, inner * 2);
            if (shape.Mini)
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
        foreach (var bypass in bypasses)
            if (bypass.Merge is null)
            {
                var clip = graphics.Save();
                using var lane = new GraphicsPath();
                lane.AddPolygon(bypass.Pavement);
                graphics.SetClip(lane, CombineMode.Intersect);
                DrawBypassYield(graphics, bypass.Turn, w);
                graphics.Restore(clip);
            }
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
        if (movement is { } highlighted) DrawMovement(graphics, highlighted, center, ring - circulating * w / 2, bypasses);
    }

    private List<BypassDrawing> BuildBypasses(float scale)
    {
        var bypasses = new List<BypassDrawing>();
        if (arms.All(arm => arm.Leg.Bypass == RoundaboutBypass.None)) return bypasses;
        var incoming = arms.Select(arm => arm.Entry).ToArray();
        for (var i = 0; i < arms.Length; i++)
        {
            if (arms[i].Leg.Bypass == RoundaboutBypass.None || arms[i].Leg.EntryLanes == 0) continue;
            var destination = (i + arms.Length - 1) % arms.Length;
            var exit = arms[destination].Exit;
            var free = arms[i].Leg.Bypass == RoundaboutBypass.Free;
            var mergeLength = (int)MathF.Round(40 * scale);
            var entry = incoming[i];
            var turn = RoadPlanGeometry.RightTurn(entry, exit, 0, free ? mergeLength : 0);
            turn = turn with { Island = BypassIsland(entry, exit, turn, free) };
            // The curve uses the incoming arm's length. The outgoing arm may be
            // shorter because its labels reserve a different amount of space.
            // Extend the straight pavement, never rescale the curve or its island.
            var end = Math.Max(exit.End, turn.ExitJoin + (free ? exit.LaneWidth : 0));
            exit = exit with { End = end };
            arms[destination].Exit = exit;
            arms[destination].Entry = arms[destination].Entry with { End = end };
            PointF[] polygon = [.. turn.OuterKerb, .. turn.InnerKerb.Reverse()];
            if (!free && end > turn.ExitJoin)
                polygon = [.. turn.OuterKerb, exit.Map(exit.OutboundWidth, end),
                    exit.Map(exit.OutboundWidth - exit.LaneWidth, end), .. turn.InnerKerb.Reverse()];
            var merge = free ? RoadPlanGeometry.AuxiliaryLaneOutline(exit, false, mergeLength, turn.ExitJoin) : null;
            if (merge is not null)
            {
                merge[2] = exit.Map(exit.OutboundWidth + exit.LaneWidth, turn.ExitJoin + (end - turn.ExitJoin) * .65f);
                merge[3] = exit.Map(exit.OutboundWidth, end);
            }
            bypasses.Add(new BypassDrawing(i, turn, polygon, merge));
        }
        return bypasses;
    }

    private static PointF[] BypassIsland(RoadArm entry, RoadArm exit, ChannelizedTurn turn, bool free)
    {
        // Close the island against the adjoining road edges instead of inset points along the curve.
        static float Cross(PointF a, PointF b) => a.X * b.Y - a.Y * b.X;
        var determinant = Cross(entry.Outward, exit.Outward);
        if (Math.Abs(determinant) < .001f) return free ? turn.Island : [];
        var entryEdge = entry.Map(-entry.InboundWidth, 0);
        var exitEdge = exit.Map(exit.OutboundWidth, 0);
        var difference = new PointF(exitEdge.X - entryEdge.X, exitEdge.Y - entryEdge.Y);
        var corner = entry.Map(-entry.InboundWidth, Cross(difference, exit.Outward) / determinant);
        return [.. turn.InnerKerb, corner];
    }

    private static Region BypassPavement(List<BypassDrawing> bypasses)
    {
        using var path = new GraphicsPath(FillMode.Winding);
        var pavement = new Region();
        pavement.MakeEmpty();
        foreach (var bypass in bypasses)
        {
            path.AddPolygon(bypass.Pavement);
            pavement.Union(path);
            path.Reset();
            if (bypass.Merge is not { } merge) continue;
            path.AddPolygon(merge);
            pavement.Union(path);
            path.Reset();
        }
        return pavement;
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
        PointF center, float radius, List<BypassDrawing> bypasses)
    {
        if (move.Origin >= arms.Length || move.Destination >= arms.Length) return;
        var entry = arms[move.Origin].Entry;
        var exit = arms[move.Destination].Exit;
        var laneWidth = entry.LaneWidth;
        using var tip = new AdjustableArrowCap(3, 4);
        using var line = new Pen(Color.FromArgb(255, 179, 79), Math.Max(2f, laneWidth * .21f)) { CustomEndCap = tip };
        var settings = arms[move.Origin].Leg.Lanes;
        var availableLane = Enumerable.Range(0, settings.Count).FirstOrDefault(index =>
            move.Origin == move.Destination ? settings[index].UTurn : settings[index].Destinations.Contains(move.Destination));
        var entryLane = move.Bypass ? Math.Max(0, entry.LaneCount - 1) : availableLane;
        // Leave a gap over the pavement arrows. A continuous centreline through the
        // white branches would obscure the permitted turns while editing a volume.
        var across = -(entryLane + .5f) * laneWidth;
        var start = entry.Map(across, entry.End);
        var box = RoadMarkings.PlanBox(across, -entry.End, -entry.Junction - Math.Max(2, laneWidth * .35f),
            laneWidth, RoadMarkings.ApproachClearance(laneWidth));
        var saved = graphics.Save();
        try
        {
            using var keepClear = new GraphicsPath();
            keepClear.AddPolygon([entry.Map(box.Left, -box.Top), entry.Map(box.Right, -box.Top),
                entry.Map(box.Right, -box.Bottom), entry.Map(box.Left, -box.Bottom)]);
            graphics.SetClip(keepClear, CombineMode.Exclude);
            DrawRoute();
        }
        finally { graphics.Restore(saved); }

        void DrawRoute()
        {
            var end = exit.Map(exit.LaneWidth / 2, exit.End);
            if (move.Bypass && arms[move.Origin].Leg.Bypass != RoundaboutBypass.None && move.Origin != move.Destination)
            {
                var slip = bypasses.Find(b => b.Approach == move.Origin);
                if (slip is null) return;
                var finish = exit.Map(exit.OutboundWidth - laneWidth / 2, exit.End);
                using var route = new GraphicsPath();
                route.AddLine(start, slip.Turn.Curve[0]);
                route.AddBeziers(slip.Turn.Curve);
                if (slip.Turn.Curve[^1] != finish) route.AddLine(slip.Turn.Curve[^1], finish);
                graphics.DrawPath(line, route);
                return;
            }
            static float Angle(PointF direction) => MathF.Atan2(direction.Y, direction.X) * 180 / MathF.PI;
            var entryPoint = entry.Map(-(entryLane + .5f) * laneWidth, entry.Junction);
            var exitPoint = exit.Map(exit.LaneWidth / 2, exit.Junction);
            var from = Angle(new PointF(entryPoint.X - center.X, entryPoint.Y - center.Y));
            var to = Angle(new PointF(exitPoint.X - center.X, exitPoint.Y - center.Y));
            var sweep = -((from - to + 360) % 360);
            if (sweep == 0) sweep = -360;
            PointF At(float angle)
            {
                var radians = angle * MathF.PI / 180;
                return new PointF(center.X + radius * MathF.Cos(radians), center.Y + radius * MathF.Sin(radians));
            }
            using var path = new GraphicsPath();
            path.AddLines([start, entryPoint, At(from)]);
            if (move.Origin == move.Destination && sweep > -180) sweep -= 360;
            if (sweep <= -359.99f)
            {
                path.AddArc(center.X - radius, center.Y - radius, 2 * radius, 2 * radius, from, -180);
                path.AddArc(center.X - radius, center.Y - radius, 2 * radius, 2 * radius, from - 180, sweep + 180);
            }
            else
                path.AddArc(center.X - radius, center.Y - radius, 2 * radius, 2 * radius, from, sweep);
            path.AddLines([At(from + sweep), exitPoint, end]);
            graphics.DrawPath(line, path);
        }
    }

    private static Pen Shoulder(float width) =>
        new(Color.FromArgb(127, 142, 146), Math.Max(3.4f, width * .31f)) { LineJoin = LineJoin.Round };

    private void DrawLeg(Graphics graphics, RoadArm entry, RoadArm exit, Leg leg, float gap, float offset, Region? bypassPavement)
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
            (entry.Center.X + exit.Center.X) / 2 - entry.Outward.X * offset,
            (entry.Center.Y + exit.Center.Y) / 2 - entry.Outward.Y * offset);
        using var mergePavement = bypassPavement?.Clone();
        if (mergePavement is not null)
        {
            using var inverse = transform.Clone();
            inverse.Invert();
            mergePavement.Transform(inverse);
        }
        graphics.MultiplyTransform(transform);
        using var strip = Shoulder(w);
        using var background = new SolidBrush(isSelected ? SelectedRoad : Asphalt);
        foreach (var x in new[] { left, right })
        {
            // Tangent fillet between the straight edge and the outside of the ring.
            var r = w * .45f;
            var radius = entry.Junction + r;
            var cx = Math.Abs(x) + r;
            if (cx >= radius) continue;
            var cy = -MathF.Sqrt(radius * radius - cx * cx);
            using var path = new GraphicsPath();
            path.AddLine(Math.Abs(x), far, Math.Abs(x), cy);
            path.AddArc(cx - r, cy - r, 2 * r, 2 * r, 180, -MathF.Atan2(-cy, cx) * 180 / MathF.PI);
            if (x < 0)
            {
                using var mirror = new Matrix(-1, 0, 0, 1, 0, 0);
                path.Transform(mirror);
            }
            var saved = graphics.Save();
            if (mergePavement is not null) graphics.ExcludeClip(mergePavement);
            graphics.DrawPath(strip, path);
            graphics.Restore(saved);
            path.AddLine(path.GetLastPoint(), new PointF(x, near));
            graphics.FillPath(background, path);
        }
        graphics.FillRectangle(background, left, far, right - left, near - far);
        using var edge = new Pen(isSelected ? Color.LightSkyBlue : Color.FromArgb(222, 227, 231), 1.2f);
        var edgeState = graphics.Save();
        if (mergePavement is not null) graphics.ExcludeClip(mergePavement);
        graphics.DrawLine(edge, left, far, left, near);
        graphics.DrawLine(edge, right, far, right, near);
        graphics.Restore(edgeState);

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
            var markings = Enumerable.Range(0, leg.EntryLanes).Select(lane =>
            {
                var stored = lane < leg.Lanes.Count ? Turns(entry.Index, leg.Lanes[lane]) : SignalTurn.None;
                var turns = DiagramMarking(stored);
                var box = RoadMarkings.PlanBox(-half - w * (lane + .5f), far, yieldAt, w, RoadMarkings.ApproachClearance(w));
                return (Stored: stored, Mark: new PlanMarking.Lane(turns, box,
                    new RectangleF(-half - w * (lane + 1), far, w, yieldAt - far)));
            }).ToArray();
            var scale = PlanMarking.DeviceScale(graphics);
            var choice = PlanMarking.Choose(markings.Select(mark => mark.Mark).ToArray(), RoadMarkingStyle.Roundabout, scale);
            for (var lane = 0; lane < markings.Length; lane++)
            {
                var mark = markings[lane];
                var (drawn, head) = PlanMarking.Draw(graphics, mark.Mark, RoadMarkingStyle.Roundabout, scale, choice);
                var standard = RoadMarkings.MeasureHead(mark.Mark.Turns, mark.Mark.Box, RoadMarkingStyle.Roundabout) * scale;
                LaneMeasure.RecordRoundabout(entry.Index, lane, leg.Bearing, w, yieldAt - far, mark.Mark.Box,
                    mark.Stored, mark.Mark.Turns, head, drawn, standard, choice);
                markingHints.Add(entry, mark.Mark.Surface, mark.Stored);
            }
        }
        graphics.Restore(state);
    }

    // Figure 3-57 shows the other exits without a U-turn hook on shared lanes.
    internal static SignalTurn DiagramMarking(SignalTurn turns) =>
        turns & ~SignalTurn.UTurn;

    // Lane marking from the exits a lane may use, by the angle between the legs.
    internal static SignalTurn TurnForExit(int source, int destination, int count)
    {
        var bearings = DefaultBearings(count);
        return TurnForExit(bearings[source], bearings[destination]);
    }

    internal static SignalTurn TurnForExit(RoundaboutBearing source, RoundaboutBearing destination) => source == destination
        ? SignalTurn.UTurn
        : SignalDrawingMap.Movement(SignalDrawingMap.Outward((int)source), SignalDrawingMap.Outward((int)destination)) switch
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
                turns |= TurnForExit(arms[source].Leg.Bearing!.Value, arms[destination].Leg.Bearing!.Value);
        return turns;
    }

    private static bool IsCardinal(PointF outward) => Math.Abs(outward.X) < .001f || Math.Abs(outward.Y) < .001f;

    private SizeF InputBadgeSize(string text)
    {
        var height = Font.Height + DesktopTheme.Px(this, 6); // grid-exempt: 회전교차로 도면 내부
        var width = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + DesktopTheme.Px(this, 12); // grid-exempt: 회전교차로 도면 내부
        return new SizeF(Math.Clamp(width, 2 * height + DesktopTheme.Px(this, 4), DesktopTheme.Px(this, 130)), height); // grid-exempt: 회전교차로 도면 내부
    }

    private RectangleF BadgeBounds(int index)
    {
        if (bypassBadgeSlots is { } slots) return slots[index];
        var (entry, exit, leg) = arms[index];
        if (CanChangeLanes is not null && IsCardinal(entry.Outward))
        {
            var entryEnd = entry.Map(0, entry.End);
            var exitEnd = exit.Map(0, exit.End);
            return ApproachPlanButtons.OutsideEnd(this,
                new PointF((entryEnd.X + exitEnd.X) / 2, (entryEnd.Y + exitEnd.Y) / 2), entry.Outward, InputBadgeSize(leg.Name));
        }
        var distance = entry.End + entry.LaneWidth * 1.8f;
        var a = entry.Map(0, distance);
        var b = exit.Map(0, distance);
        var point = new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        var text = BadgeText(index);
        var width = Math.Min(ClientSize.Width, Math.Max(DesktopTheme.Px(this, 40),
            TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + 12));
        var height = Font.Height + 6;
        var left = Math.Clamp(point.X - width / 2, 0, Math.Max(0, ClientSize.Width - width));
        var top = Math.Clamp(point.Y - height / 2, DesktopTheme.Px(this, 22), Math.Max(0, ClientSize.Height - height)); // grid-exempt: 회전교차로 도면 내부
        return new RectangleF(left, top, width, height);
    }

    private string BadgeText(int index) => BadgeValue?.Invoke(index) is { Length: > 0 } value
        ? $"{arms[index].Leg.Name} · {value}" : arms[index].Leg.Name;

    private void DrawBadge(Graphics graphics, int index)
    {
        var grade = DesktopTheme.CustomColors ? BadgeFill?.Invoke(index) : null;
        var progress = badgeMotion?.At(MotionClock.Short, 0, MotionClock.InOut) ?? 1;
        if (progress >= 1) precedingBadges = null;
        (string, Color?, double)? previous = progress < 1 && precedingBadges is { } old && index < old.Length
            ? (old[index].Text, old[index].Grade, progress) : null;
        ApproachPlanButtons.DrawBadge(this, graphics, BadgeBounds(index), BadgeText(index), selected() == index,
            grade, TextFormatFlags.EndEllipsis, previous);
    }

    private IEnumerable<(RoundaboutBearing Bearing, RectangleF Bounds)> AddButtons()
    {
        if (arms.Length is < 3 or >= 6 || AddableBearings is null) yield break;
        foreach (var bearing in AddableBearings())
        {
            var clock = (int)bearing;
            var text = $"+ {DirectionLabel(bearing)}";
            if (clock is 2 or 4 or 8 or 10)
            {
                yield return (bearing, ApproachPlanButtons.DiagonalBounds(this, clock, text));
                continue;
            }
            var point = SignalDrawingMap.Outward(clock);
            var width = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + DesktopTheme.Px(this, 18); // grid-exempt: 회전교차로 도면 내부
            var height = Font.Height + DesktopTheme.Px(this, 10); // grid-exempt: 회전교차로 도면 내부
            var offset = Math.Min(ClientSize.Width, ClientSize.Height - 26) * .4f;
            var x = ClientSize.Width / 2f + offset * point.X - width / 2f;
            var y = (ClientSize.Height + 26) / 2f + offset * point.Y - height / 2f;
            yield return (bearing, new RectangleF(Math.Clamp(x, 0, Math.Max(0, ClientSize.Width - width)),
                Math.Clamp(y, 24, Math.Max(24, ClientSize.Height - height)), width, height));
        }
    }

    private (RectangleF Minus, RectangleF Plus) StepperBounds(int index) =>
        ApproachPlanButtons.LaneBounds(this, BadgeBounds(index), arms[index].Entry.Outward, pair: true);

    private (int Index, int Delta)? StepperAt(Point point)
    {
        if (CanChangeLanes is null) return null;
        for (var i = 0; i < arms.Length; i++)
        {
            var bounds = StepperBounds(i);
            if (CanChangeLanes(i, -1) && bounds.Minus.Contains(point)) return (i, -1);
            if (CanChangeLanes(i, 1) && bounds.Plus.Contains(point)) return (i, 1);
        }
        return null;
    }

    private void DrawPlanButtons(Graphics graphics)
    {
        if (CanChangeLanes is not null)
            for (var i = 0; i < arms.Length; i++)
            {
                var bounds = StepperBounds(i);
                ApproachPlanButtons.DrawLaneStepper(this, graphics, bounds.Minus, "−", CanChangeLanes(i, -1));
                ApproachPlanButtons.DrawLaneStepper(this, graphics, bounds.Plus, "+", CanChangeLanes(i, 1));
            }
        foreach (var (bearing, bounds) in AddButtons())
            ApproachPlanButtons.DrawAddPill(this, graphics, bounds, $"+ {DirectionLabel(bearing)}", ghost: true);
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
        Cursor = HitTest(e.Location) is not null || StepperAt(e.Location) is not null ||
            AddButtons().Any(button => button.Bounds.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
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
        if (e.Button != MouseButtons.Left) return;
        if (StepperAt(e.Location) is { } step)
        {
            Focus();
            LaneCountRequested?.Invoke(step.Index, step.Delta);
            return;
        }
        foreach (var (bearing, bounds) in AddButtons())
            if (bounds.Contains(e.Location))
            {
                Focus();
                BearingRequested?.Invoke(bearing);
                return;
            }
        if (target is not { } hit) return;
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
        if (disposing)
        {
            geometryFade.Dispose();
            approachMotion.Dispose();
            markingHints.Dispose();
        }
        base.Dispose(disposing);
    }
}
