using System.Drawing.Drawing2D;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Signalised intersection plan drawn from Shared/Drawing/RoadPlanGeometry.cs:
// legs with inbound and receiving lanes, a centre line, lane lines, stop lines, vector markings, right-turn channelisation with its island, entry deceleration lanes and exit acceleration lanes.
// Directions and markings are mapped explicitly in SignalDrawingMap. Clicking a lane selects that lane;
// clicking a leg name or an empty part of a leg selects the approach. With a preview function it shows
// the selected phase: green lanes may move, orange is a permissive left turn.
internal sealed partial class SignalPlanSketch : IntersectionDrawing
{
    private static readonly Color Asphalt = Color.FromArgb(52, 63, 72);
    private static readonly Color SelectedRoad = Color.FromArgb(65, 82, 94);
    private static readonly Color EdgeStrip = Color.FromArgb(127, 142, 146);
    private static readonly Color Island = Color.FromArgb(162, 182, 158);
    private readonly PlanMarkingHints markingHints = new();

    private readonly Func<Dictionary<SignalDirection, SignalTurn[]>> geometry;
    private readonly Func<SignalDirection, SignalTurn>? preview;
    private readonly Func<SignalDirection, double>? storage, uTurnAuxiliary;
    private readonly Func<SignalDirection, bool>? dedicatedRight, permissiveLeft;
    private readonly Func<SignalDirection, int>? legClock;
    private readonly Func<SignalDirection, int, bool>? branchPreview;
    private Leg[] legs = [];
    private EntryBay?[] entryBays = [];
    private readonly Dictionary<int, ChannelizedTurn> reusedSlipLanes = new();
    private readonly Dictionary<int, SlipGeometry> slipGeometry = new();
    private readonly record struct SlipKey(RoadArm From, RoadArm To, decimal Deceleration, decimal Acceleration, bool Reuse, bool ExitBay);
    private sealed record SlipGeometry(SlipKey Key, ChannelizedTurn Turn, PointF[] Island);

    internal event Action<SignalDirection, int>? LaneSelected;
    internal event Action<SignalDirection>? ApproachSelected;
    // Lane editing on the plan: "+" beside each leg name and a dashed "+ 접근로" where a cardinal leg is missing
    // add a lane; the right-click menu adds a lane to a leg or removes the lane under the pointer.
    internal event Action<SignalDirection>? LaneAddRequested;
    internal event Action<SignalDirection, int>? LaneRemoveRequested;
    internal Func<bool>? ShowLaneCountControls { get; set; }
    internal Func<SignalDirection, int, bool>? LaneCountChangeAllowed { get; set; }
    internal Action<ContextMenuStrip, SignalDirection>? EditApproachMenu { get; set; }
    // A four-leg plan offers diagonal legs (clock 2, 4, 8, 10) that turn it into a 5-leg intersection.
    internal event Action<int>? DiagonalAddRequested;
    // Right-click on a leg (its name or its road): remove the whole approach (user request 2026-11-30).
    internal event Action<SignalDirection>? ApproachRemoveRequested;
    internal event Action<SignalDirection>? MissingApproachRestoreRequested;
    internal static string ApproachRemoveText(string name) => $"{name} 접근로 삭제";
    internal Func<SignalDirection, bool>? ApproachCanRemove { get; set; }
    // Crosswalk across a leg (user request 2026-12-01): drawn where its length is above 0; edited from the leg's menu.
    internal Func<SignalDirection, double>? Crosswalk { get; set; }
    internal Func<SignalDirection, bool>? HasCrosswalk { get; set; }
    internal Func<SignalDirection, bool>? PedestrianGreenPreview { get; set; }
    internal static readonly Color ThroughGuideInk = Color.FromArgb(62, 209, 123);
    internal static readonly Color TrafficGuideInk = Color.FromArgb(255, 230, 78);
    internal static readonly Color PedestrianGuideInk = Color.FromArgb(248, 83, 192);
    internal static readonly Color PedestrianGuideOutline = Color.FromArgb(84, 28, 72);
    internal event Action<SignalDirection>? CrosswalkEditRequested;
    internal static string DiagonalLabel(int clock) => clock switch { 2 => "SWB", 4 => "NWB", 8 => "NEB", _ => "SEB" };
    private PointF planCenter;
    private float planReach;
    internal Func<SignalDirection, int, bool>? SelectedLane { get; set; }
    internal Func<SignalDirection, bool>? SelectedApproach { get; set; }

    // Right-turn geometry. Channelized draws the slip lane and its island; without it, lanes that have a
    // length are drawn joined to the junction. Lengths in metres; 0 means none.
    internal Func<SignalDirection, bool>? Channelized { get; set; }
    internal Func<SignalDirection, double>? Deceleration { get; set; }
    internal Func<SignalDirection, double>? Acceleration { get; set; }
    internal Func<SignalDirection, int?>? OppositeExitLaneOverride { get; set; }
    internal Func<SignalDirection, bool>? HasExit { get; set; }

    // Other intersection views can supply their own leg names and caption.
    internal Func<SignalDirection, string>? LegLabel { get; set; }
    internal string? Caption { get; set; }
    internal Func<MajorAxis?>? DisplayedMajorAxis { get; set; }
    internal Func<bool>? CanToggleMajorAxis { get; set; }
    internal event Action? MajorAxisToggleRequested;
    private MotionClock? majorAxisMotion, majorAxisVisibility;
    private double majorAxisFrom;
    private MajorAxis majorAxisTarget;
    private MajorAxis? fadingMajorAxis;
    private bool showingMajorAxis;
    private double previousMajorAxisOpacity;
    internal readonly record struct TrafficMovement(SignalDirection Origin, SignalTurn Turn, SignalDirection? Exit = null, int? EntryLane = null);
    internal Func<TrafficMovement?>? SelectedTrafficMovement { get; set; }
    // Phase plan: dashed guide paths of the movements the phase lets go (user request 2026-11-30).
    internal bool ShowGuidePaths { get; set; }
    internal Func<object?>? GuidePhase { get; set; }
    private object? displayedPhase;
    private Size guideViewport;
    private IReadOnlyList<PhaseGuide> displayedGuides = [], fadingGuides = [];
    private MotionClock? phaseTransition, trafficTransition;
    private TrafficMovement? displayedTraffic;
    private bool trafficGuideReady;
    private readonly record struct PhaseGuide(int Source, PointF[] Curve, PathKind Kind, SignalTurn Turn);
    internal Func<SignalDirection, int, SignalTurn, SignalTurn>? MainPhaseTurns { get; set; }
    internal Func<SignalDirection, bool>? ConditionalRightPreview { get; set; }
    internal Func<SignalDirection, bool>? RightProhibitionPreview { get; set; }
    internal Func<SignalDirection, IEnumerable<(int Lane, SignalDirection Exit)>>? BranchGuidePaths { get; set; }
    internal Func<SignalDirection, SignalTurn, SignalDirection?>? GuideDestination { get; set; }

    // Empty: an approach without lanes yet (new analysis, user decision 2026-12-01), drawn as a plain grey road one lane
    // wide each way, without lane lines, stop line or markings, with only its name and "+".
    private sealed record Leg(SignalDirection Direction, int Clock, RoadArm Arm, SignalTurn[] Lanes, bool Empty = false);
    private sealed record EntryBay(PointF[] Outline, float? Join, float TaperEnd, float FullWidthEnd, bool FullLength);
    private sealed record PlanRoad(SignalDirection Direction, int Clock, SignalTurn[] Lanes, bool Empty);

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
        AccessibleName = "신호교차로 평면도";
        AccessibleDescription = "차로를 누르면 그 차로의 입력으로, 접근로 이름을 누르면 그 접근로로 이동합니다.";
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint, true);
        BackColor = Theme.Tone(Color.FromArgb(233, 239, 235));
    }

    private int ClockOf(SignalDirection direction) =>
        legClock?.Invoke(direction) ?? SignalDrawingMap.CardinalClock(direction);

    private double Decel(SignalDirection direction) =>
        Deceleration is { } length ? Math.Max(0, length(direction)) : Math.Max(0, storage?.Invoke(direction) ?? 0);

    private double Accel(SignalDirection direction) => Math.Max(0, Acceleration?.Invoke(direction) ?? 0);

    private static bool ReusesRightLane(Leg leg) => !leg.Empty && leg.Arm.LaneCount < leg.Lanes.Length;

    private bool IsChannelized(SignalDirection direction) => Channelized?.Invoke(direction) == true;

    private PlanRoad[] Roads()
    {
        return geometry()
            .Select(pair => new PlanRoad(pair.Key, SafeClock(pair.Key), pair.Value.Length == 0 ? [SignalTurn.None] : pair.Value,
                pair.Value.Length == 0)).Where(road => road.Clock >= 0).OrderBy(road => road.Clock).ToArray();

        int SafeClock(SignalDirection direction)
        {
            try { return ClockOf(direction); }
            catch (Exception error) when (error is InvalidOperationException or ArgumentOutOfRangeException) { return -1; }
        }
    }

    private static int OppositeRoad(PlanRoad[] roads, int index) =>
        Array.FindIndex(roads, other => other.Clock == (roads[index].Clock + 6) % 12);

    internal int? OppositeExitLaneCount(SignalDirection direction, bool includeOverride = true)
    {
        var roads = Roads();
        var origin = Array.FindIndex(roads, road => road.Direction == direction);
        if (origin < 0) return null;
        var exit = OppositeRoad(roads, origin);
        if (exit < 0 || HasExit?.Invoke(roads[exit].Direction) == false) return null;
        if (includeOverride && OppositeExitLaneOverride?.Invoke(direction) is int manual) return manual;
        var outward = roads.Select(road => SignalDrawingMap.Outward(road.Clock)).ToArray();
        return SignalDrawingMap.ReceivingLaneCounts(outward, roads.Select(road => road.Lanes).ToArray())[exit];
    }

    private int[] ReceivingLaneCounts(PlanRoad[] roads, PointF[] outward)
    {
        var receiving = SignalDrawingMap.ReceivingLaneCounts(outward, roads.Select(road => road.Lanes).ToArray());
        if (OppositeExitLaneOverride is not { } overrideCount) return receiving;
        for (var exit = 0; exit < roads.Length; exit++)
            if (HasExit?.Invoke(roads[exit].Direction) != false && OppositeRoad(roads, exit) is var origin and >= 0 &&
                overrideCount(roads[origin].Direction) is int count)
                receiving[exit] = count;
        return receiving;
    }

    // 2013 RoadPlanGeometry.Layout with the 2026 legs: lane width and junction size follow the widest leg.
    private Leg[] PlaceLegs()
    {
        var roads = Roads();
        var top = DesktopTheme.Px(this, 26); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var area = new RectangleF(0, top, ClientSize.Width, Math.Max(0, ClientSize.Height - top));
        var side = Math.Min(area.Width, area.Height);
        var center = new PointF(area.X + area.Width / 2, area.Y + area.Height / 2);
        planCenter = center;
        planReach = side * 0.405f;
        if (roads.Length == 0) return [];
        var outward = roads.Select(road => SignalDrawingMap.Outward(road.Clock)).ToArray();
        var receiving = ReceivingLaneCounts(roads, outward);
        var largest = roads.Select((road, i) => Math.Max(road.Lanes.Length + (Decel(road.Direction) > 0 ? 1 : 0), receiving[i] + (Accel(road.Direction) > 0 ? 1 : 0))).Max();
        // Wide legs (six lanes and more) get narrower lanes so the whole plan still fits.
        // 2013 used side / 40 on a full-size drawing; the 2026 plan sits beside inputs, so lanes are wider
        // and shrink only as far as the widest leg needs.
        var width = Math.Min(side / 22, side * 0.44f / (largest * 2 + 4));
        var reach = planReach;
        if (LaneAddRequested is not null && ShowLaneCountControls?.Invoke() != false)
        {
            // Keep vertical steppers beyond their badges even on short canvases.
            var clearance = 1.5f * BadgeHeight(width) + 1.8f * width;
            if (outward.Any(direction => direction.Y < -.7f))
                reach = Math.Min(reach, Math.Max(side * .25f, center.Y - DesktopTheme.Px(this, 29) - clearance)); // grid-exempt: 도면 내부 및 렌더 기준 크기
            if (outward.Any(direction => direction.Y > .7f))
                reach = Math.Min(reach, Math.Max(side * .25f, ClientSize.Height - center.Y - DesktopTheme.Px(this, 7) - clearance)); // grid-exempt: 도면 내부 및 렌더 기준 크기
            planReach = reach;
        }
        // Neighbouring legs must not overlap: a leg's receiving side faces its clockwise neighbour's
        // approach side. For an angle θ between them the junction needs (nB + nA·cosθ) / sinθ lane widths.
        var needed = Math.Max(2.7f, largest + 1);
        for (var i = 0; i < roads.Length && roads.Length > 1; i++)
        {
            var next = (i + 1) % roads.Length;
            var gap = ((roads[next].Clock - roads[i].Clock + 12) % 12) * MathF.PI / 6;
            if (gap <= 0 || gap >= MathF.PI * 0.75f) continue;
            var leaving = receiving[i] + (Accel(roads[i].Direction) > 0 ? 1 : 0) + 0.6f;
            var inward = roads[next].Lanes.Length + (Decel(roads[next].Direction) > 0 ? 1 : 0) + 0.6f;
            needed = Math.Max(needed, Math.Max((inward + leaving * MathF.Cos(gap)) / MathF.Sin(gap),
                (leaving + inward * MathF.Cos(gap)) / MathF.Sin(gap)));
        }
        // Keep at least a third of each leg outside the junction; narrower lanes when the junction is large.
        width = Math.Min(width, reach * 0.66f / needed);
        var junction = width * needed;
        return roads.Select((road, i) =>
        {
            var lanes = road.Lanes.Length;
            if (!road.Empty && road.Lanes[^1] == SignalTurn.Right &&
                (Decel(road.Direction) > 0 || IsChannelized(road.Direction) && ChannelizedDestination(outward, i).HasValue))
                lanes--;
            return new Leg(road.Direction, road.Clock,
                new RoadArm(i, lanes, receiving[i], center, width, junction, reach, outward[i]), road.Lanes, road.Empty);
        }).ToArray();

    }

    protected override void DrawIntersection(PaintEventArgs e)
    {
        PaintPlan(e.Graphics);
        PaintApproachTransition(e.Graphics);
    }

    private void PaintPlan(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        markingHints.Clear();
        legs = PlaceLegs();
        entryBays = new EntryBay?[legs.Length];
        reusedSlipLanes.Clear();
        var caption = Caption ?? (LaneSelected is not null ? LaneAddRequested is not null
            ? "차로를 누르면 노면표시 선택 · + 차로 추가 · 오른쪽 클릭 차로 삭제" : "차로를 누르면 그 차로의 노면표시 입력으로 이동합니다." :
            preview is null ? "접근로·차로 평면도" :
            legs.Any(leg => permissiveLeft?.Invoke(leg.Direction) == true) ? "선택 현시 · 녹색 허용 차로 / 주황색 비보호 좌회전" :
            legs.Any(leg => leg.Lanes.Any(turn => turn.HasFlag(SignalTurn.UTurn))) ? "선택 현시 · 녹색 허용 차로 (보행녹색 유턴은 허용 시간만)" :
            "선택 현시 · 녹색 허용 차로");
        if (Caption is null && LaneSelected is not null && LaneAddRequested is not null &&
            TextRenderer.MeasureText(caption, Font).Width > ClientSize.Width - DesktopTheme.Px(this, 16))
            caption = "차로 클릭 노면표시 · + 추가 · 우클릭 삭제";
        TextRenderer.DrawText(graphics, caption, Font, new Point(DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 5)), // grid-exempt: 도면 내부 및 렌더 기준 크기
            SystemInformation.HighContrast ? SystemColors.WindowText : Theme.Tone(Color.FromArgb(35, 56, 58)));
        foreach (var (direction, bounds) in MissingApproaches()) DrawAddPill(graphics, bounds, $"+ {DirectionName(direction)} 접근로", ghost: true);
        foreach (var (clock, bounds) in DiagonalApproaches()) DrawAddPill(graphics, bounds, $"+ {DiagonalLabel(clock)}", ghost: true);
        if (legs.Length == 0 || legs[0].Arm.LaneWidth < 1) return;

        var outward = legs.Select(leg => leg.Arm.Outward).ToArray();
        var entryJoins = new float?[legs.Length];
        var sourceSlips = new ChannelizedTurn?[legs.Length];
        var exitJoins = new float?[legs.Length];
        var slipLanes = new Dictionary<(int Source, int Destination), ChannelizedTurn>();
        for (var i = 0; i < legs.Length; i++)
        {
            if (!IsChannelized(legs[i].Direction) || ChannelizedDestination(outward, i) is not int destination) continue;
            var acceleration = Accel(legs[destination].Direction);
            var key = new SlipKey(legs[i].Arm, legs[destination].Arm, (decimal)Decel(legs[i].Direction),
                (decimal)acceleration, ReusesRightLane(legs[i]), acceleration > 0);
            if (!slipGeometry.TryGetValue(i, out var geometry) || geometry.Key != key)
            {
                var turn = RoadPlanGeometry.RightTurn(key.From, key.To, key.Deceleration, key.Acceleration, key.Reuse);
                geometry = new SlipGeometry(key, turn, RoadPlanGeometry.SignalIsland(key.From, key.To, turn, key.ExitBay));
                slipGeometry[i] = geometry;
            }
            var plan = geometry.Turn;
            if (key.Reuse) reusedSlipLanes.Add(i, plan);
            sourceSlips[i] = plan;
            entryJoins[i] = plan.EntryJoin;
            exitJoins[destination] = Math.Max(exitJoins[destination] ?? 0, plan.ExitJoin);
            slipLanes.Add((i, destination), plan);
        }

        for (var i = 0; i < legs.Length; i++)
            entryBays[i] = BuildEntryBay(legs[i], entryJoins[i]);

        using var strip = new Pen(EdgeStrip, Math.Max(3.4f, legs[0].Arm.LaneWidth * 0.31f)) { LineJoin = LineJoin.Round };
        for (var i = 0; i < legs.Length; i++)
        {
            var arm = legs[i].Arm;
            if (entryBays[i] is { } bay)
            {
                if (bay.FullLength) graphics.DrawLine(strip, bay.Outline[2], bay.Outline[1]);
                else graphics.DrawLines(strip, [arm.Map(-arm.InboundWidth, arm.End), bay.Outline[3], bay.Outline[2], bay.Outline[1]]);
            }
            else graphics.DrawLines(strip, RoadPlanGeometry.OutermostLaneEdge(arm, true, 0, entryJoins[i]));
            var exitLength = (decimal)Accel(legs[i].Direction);
            var exitEdge = RoadPlanGeometry.OutermostLaneEdge(arm, false, exitLength, exitJoins[i]);
            graphics.DrawLines(strip, exitEdge);
            if (exitLength == 0 && !exitJoins[i].HasValue && arm.OutboundLaneCount > 0)
                SignalPlanMeasure.RecordShoulder(exitEdge[0], exitEdge[1], strip.Width, EdgeStrip,
                    IsSelected(legs[i]) ? SelectedRoad : Asphalt, corner: false);
        }
        foreach (var plan in slipLanes.Values) graphics.DrawLines(strip, plan.OuterKerb);

        // Without channelisation, deceleration and acceleration lanes widen the junction mouth itself.
        var widened = new List<PointF>();
        for (var i = 0; i < legs.Length; i++)
        {
            var arm = legs[i].Arm;
            if (entryBays[i] is { Join: null }) widened.Add(arm.Map(-arm.InboundWidth - arm.LaneWidth, arm.Junction));
            if (Accel(legs[i].Direction) > 0 && !exitJoins[i].HasValue) widened.Add(arm.Map(arm.OutboundWidth + arm.LaneWidth, arm.Junction));
        }
        var junction = RoadPlanGeometry.JunctionOutline(legs.Select(leg => leg.Arm), widened);
        if (junction.Length >= 3)
        {
            for (var i = 0; i < junction.Length; i++)
            {
                var from = junction[i];
                var to = junction[(i + 1) % junction.Length];
                if (legs.Any(leg => IsMouth(leg.Arm, from) && IsMouth(leg.Arm, to))) continue;
                var slipCorner = slipLanes.Keys.Any(route =>
                {
                    var entry = legs[route.Source].Arm;
                    var exit = legs[route.Destination].Arm;
                    var a = entry.Map(-entry.InboundWidth, entry.Junction);
                    var b = exit.Map(exit.OutboundWidth, exit.Junction);
                    return from == a && to == b || from == b && to == a;
                });
                if (slipCorner) continue;
                graphics.DrawLine(strip, from, to);
                SignalPlanMeasure.RecordShoulder(from, to, strip.Width, EdgeStrip, Asphalt, corner: true);
            }
            // As with the approach pavement, cover the inner half of the shoulder stroke.
            using var paving = new SolidBrush(Asphalt);
            graphics.FillPolygon(paving, junction);
        }

        static bool IsMouth(RoadArm arm, PointF point) => Math.Abs(
            (point.X - arm.Center.X) * arm.Outward.X + (point.Y - arm.Center.Y) * arm.Outward.Y - arm.Junction) < .25f;

        for (var i = 0; i < legs.Length; i++)
        {
            if (entryBays[i] is { } bay) DrawEntryBay(graphics, legs[i], bay);
            DrawExitAuxiliaryLane(graphics, legs[i], Accel(legs[i].Direction), exitJoins[i]);
        }
        foreach (var route in slipLanes.Keys)
            DrawChannelizedTurn(graphics, legs[route.Source], legs[route.Destination], slipGeometry[route.Source]);
        for (var i = 0; i < legs.Length; i++) DrawRoad(graphics, legs[i], entryBays[i], sourceSlips[i], exitJoins[i]);
        foreach (var leg in legs) DrawCrosswalkLabel(graphics, leg);
        DrawAtGradeTurns(graphics, outward, entryJoins, exitJoins);
        if (ShowGuidePaths && preview is not null) DrawGuidePaths(graphics, outward, slipLanes);
        var publishedAxis = DisplayedMajorAxis?.Invoke();
        var axisOpacity = MajorAxisOpacity();
        if ((publishedAxis ?? fadingMajorAxis) is { } axis && axisOpacity > 0)
            DrawMajorAxis(graphics, axis, axisOpacity);
        var movement = SelectedTrafficMovement?.Invoke();
        if (movement != displayedTraffic)
        {
            displayedTraffic = movement;
            if (movement is not null && trafficGuideReady && MotionClock.Allowed && FindForm()?.Visible == true)
            {
                trafficTransition ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
                trafficTransition.Start(MotionClock.Long);
            }
        }
        trafficGuideReady = true;
        if (movement is { } selected)
            DrawTrafficGuide(graphics, outward, slipLanes, selected,
                trafficTransition?.At(MotionClock.Long, 0, MotionClock.Out) ?? 1);
        foreach (var leg in legs) DrawBadge(graphics, leg);
        if (LaneAddRequested is not null && ShowLaneCountControls?.Invoke() != false)
            foreach (var leg in legs)
            {
                DrawLaneStepper(graphics, PlusBounds(leg), "+", CanChangeLaneCount(leg, 1));
                // "−" beside the "+" removes the last lane; with one lane left it does nothing (user decision 2026-11-30).
                if (LaneRemoveRequested is not null && !leg.Empty) DrawLaneStepper(graphics, MinusBounds(leg), "−", CanChangeLaneCount(leg, -1));
            }
    }

    private static int? ChannelizedDestination(IReadOnlyList<PointF> outward, int source)
    {
        var entry = outward[source];
        // A roadside slip can only leave via the adjacent right-hand corner.
        var adjacent = Enumerable.Range(0, outward.Count)
            .Where(index => index != source && entry.X * outward[index].Y - entry.Y * outward[index].X < -.001f)
            .OrderByDescending(index => entry.X * outward[index].X + entry.Y * outward[index].Y)
            .Select(index => (int?)index).FirstOrDefault();
        return adjacent is int exit && SignalDrawingMap.Movement(entry, outward[exit]) == RoadMovement.Right ? exit : null;
    }

    private RectangleF MajorAxisBounds()
    {
        var radius = DesktopTheme.Px(this, 24);
        return new RectangleF(planCenter.X - radius, planCenter.Y - radius, radius * 2, radius * 2);
    }

    private bool HitMajorAxis(Point location) => planReach > 0 && CanToggleMajorAxis?.Invoke() == true &&
        DisplayedMajorAxis?.Invoke() is not null && MajorAxisBounds().Contains(location);

    internal void TransitionMajorAxis(MajorAxis previous, MajorAxis current)
    {
        if (previous == current || !Visible || !MotionClock.Allowed) return;
        majorAxisFrom = MajorAxisAngle(previous);
        majorAxisTarget = current;
        void PaintArrow() => Invalidate(Rectangle.Ceiling(MajorAxisBounds()));
        majorAxisMotion ??= new MotionClock(PaintArrow, animateTabs: true, owner: this);
        majorAxisMotion.Start(MotionClock.Normal);
        PaintArrow();
    }

    internal void TransitionMajorAxisVisibility(MajorAxis? previous, MajorAxis? current)
    {
        if (previous.HasValue == current.HasValue || !Visible || !MotionClock.Allowed) return;
        var progress = majorAxisVisibility?.At(MotionClock.Normal, 0, MotionClock.Out) ?? 1;
        previousMajorAxisOpacity = progress < 1 ? MajorAxisOpacity() : previous.HasValue ? 1 : 0;
        fadingMajorAxis = current is null ? previous : null;
        showingMajorAxis = current.HasValue;
        void PaintArrow() => Invalidate(Rectangle.Ceiling(MajorAxisBounds()));
        majorAxisVisibility ??= new MotionClock(PaintArrow, animateTabs: true, owner: this);
        majorAxisVisibility.Start(MotionClock.Normal);
        PaintArrow();
    }

    private double MajorAxisOpacity()
    {
        var progress = majorAxisVisibility?.At(MotionClock.Normal, 0, MotionClock.Out) ?? 1;
        if (progress >= 1)
        {
            fadingMajorAxis = null;
            return DisplayedMajorAxis?.Invoke() is null ? 0 : 1;
        }
        var target = showingMajorAxis ? 1 : 0;
        return previousMajorAxisOpacity + (target - previousMajorAxisOpacity) * progress;
    }

    private double MajorAxisAngle(MajorAxis axis)
    {
        var target = axis == MajorAxis.EastWest ? 0d : 90d;
        if (axis != majorAxisTarget) return target;
        var progress = majorAxisMotion?.At(MotionClock.Normal, 0, MotionClock.InOut) ?? 1;
        return progress >= 1 ? target : majorAxisFrom + (target - majorAxisFrom) * progress;
    }

    private void DrawMajorAxis(Graphics graphics, MajorAxis axis, double opacity)
    {
        var ink = SystemInformation.HighContrast ? Color.White : Color.FromArgb(255, 164, 82);
        using var pen = new Pen(Color.FromArgb((int)Math.Round(255 * opacity), ink),
            DesktopTheme.Px(this, 2)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }; // grid-exempt: 도면 내부 및 렌더 기준 크기
        var length = DesktopTheme.Px(this, 17); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var gap = DesktopTheme.Px(this, 6); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var head = DesktopTheme.Px(this, 6); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var height = DesktopTheme.Px(this, 4);
        var angle = MajorAxisAngle(axis);
        var radians = angle * Math.PI / 180;
        var cosine = angle == 90 ? 0f : (float)Math.Cos(radians);
        var sine = angle == 90 ? 1f : (float)Math.Sin(radians);
        PointF Map(float along, float across) =>
            new(planCenter.X + along * cosine - across * sine, planCenter.Y + along * sine + across * cosine);
        foreach (var sign in new[] { -1, 1 })
        {
            var tip = Map(sign * length, sign * gap);
            graphics.DrawLine(pen, Map(-sign * length, sign * gap), tip);
            graphics.DrawLines(pen, [Map(sign * (length - head), sign * gap - height), tip,
                Map(sign * (length - head), sign * gap + height)]);
        }
    }

    private string DirectionName(SignalDirection direction) => LegLabel?.Invoke(direction) ?? SignalDrawingMap.DirectionLabel(direction);

    // The lane buttons sit in one row "− +" centred on the leg's name (user request 2026-12-01): beyond the name for a
    // north or south leg, under the name for an east or west leg, on the other side where the plan's edge is too close.
    private (RectangleF Minus, RectangleF Plus) LaneButtons(Leg leg) =>
        ApproachPlanButtons.LaneBounds(this, BadgeBounds(leg), leg.Arm.Outward, LaneRemoveRequested is not null && !leg.Empty);

    private RectangleF PlusBounds(Leg leg) => LaneButtons(leg).Plus;

    private RectangleF MinusBounds(Leg leg) => LaneButtons(leg).Minus;

    private SignalDirection? MinusTarget(Point point)
    {
        if (LaneAddRequested is null || LaneRemoveRequested is null) return null;
        foreach (var leg in legs)
            if (!leg.Empty && CanChangeLaneCount(leg, -1) && MinusBounds(leg).Contains(point)) return leg.Direction;
        return null;
    }

    // Cardinal legs without lanes, where a dashed pill adds the first lane (not for 5·6-leg clock plans).
    private IEnumerable<(SignalDirection Direction, RectangleF Bounds)> MissingApproaches()
    {
        if ((LaneAddRequested is null && MissingApproachRestoreRequested is null) || legClock is not null || planReach <= 0) yield break;
        foreach (var direction in new[] { SignalDirection.Northbound, SignalDirection.Southbound, SignalDirection.Eastbound, SignalDirection.Westbound })
        {
            if (legs.Any(leg => leg.Direction == direction)) continue;
            var outward = SignalDrawingMap.Outward(SignalDrawingMap.CardinalClock(direction));
            var distance = planReach * (MissingApproachRestoreRequested is null ? .72f : .9f);
            var point = new PointF(planCenter.X + outward.X * distance, planCenter.Y + outward.Y * distance);
            var text = $"+ {DirectionName(direction)} 접근로";
            var width = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding).Width + DesktopTheme.Px(this, 18); // grid-exempt: 도면 내부 및 렌더 기준 크기
            var height = Font.Height + DesktopTheme.Px(this, 10); // grid-exempt: 도면 내부 및 렌더 기준 크기
            var left = Math.Clamp(point.X - width / 2f, 0, Math.Max(0, ClientSize.Width - width));
            var bottom = Math.Max(0, ClientSize.Height - height);
            var top = Math.Clamp(point.Y - height / 2f, Math.Min(DesktopTheme.Px(this, 24), bottom), bottom);
            yield return (direction, new RectangleF(left, top, width, height));
        }
    }

    private IEnumerable<(int Clock, RectangleF Bounds)> DiagonalApproaches()
    {
        // A four-leg plan becomes 5-leg, a 5-leg plan 6-leg (at most 6 legs, user decision 2026-12-01).
        // Legs without lanes count too: a new analysis has four empty legs (user request 2026-12-01).
        var legCount = legClock is null ? geometry().Count : legs.Length;
        if (DiagonalAddRequested is null || planReach <= 0 || legCount != (legClock is null ? 4 : 5)) yield break;
        // In the corners of the plan, far from the "+"/"−" of the four legs (user request 2026-11-30).
        foreach (var clock in new[] { 10, 2, 4, 8 })
        {
            if (legClock is not null && legs.Any(leg => leg.Clock == clock)) continue;
            yield return (clock, ApproachPlanButtons.DiagonalBounds(this, clock, $"+ {DiagonalLabel(clock)}"));
        }
    }

    private int? DiagonalTarget(Point point) =>
        DiagonalApproaches().Where(item => item.Bounds.Contains(point)).Select(item => (int?)item.Clock).FirstOrDefault();

    private void DrawLaneStepper(Graphics graphics, RectangleF bounds, string text, bool enabled) =>
        ApproachPlanButtons.DrawLaneStepper(this, graphics, bounds, text, enabled);

    private void DrawAddPill(Graphics graphics, RectangleF bounds, string text, bool ghost) =>
        ApproachPlanButtons.DrawAddPill(this, graphics, bounds, text, ghost);

    private SignalDirection? AddTarget(Point point)
    {
        foreach (var (direction, bounds) in MissingApproaches())
            if (bounds.Contains(point)) return direction;
        if (LaneAddRequested is null) return null;
        foreach (var leg in legs.Where(leg => CanChangeLaneCount(leg, 1)))
            if (PlusBounds(leg).Contains(point)) return leg.Direction;
        return null;
    }

    private bool CanChangeLaneCount(Leg leg, int delta) =>
        ShowLaneCountControls?.Invoke() != false &&
        (LaneCountChangeAllowed?.Invoke(leg.Direction, delta) ?? (delta > 0 ? leg.Lanes.Length < 8 : leg.Lanes.Length > 1));

    private bool IsSelected(Leg leg) => SelectedApproach?.Invoke(leg.Direction) == true;

    private void DrawAtGradeTurns(Graphics graphics, PointF[] outward, float?[] entryJoins, float?[] exitJoins)
    {
        using var guide = new Pen(Color.FromArgb(195, 218, 227), 1.25f) { DashStyle = DashStyle.Dash };
        for (var i = 0; i < legs.Length; i++)
        {
            if (entryJoins[i].HasValue || SignalDrawingMap.RightTurnDestination(outward, i) is not int destination ||
                exitJoins[destination].HasValue) continue;
            var withDeceleration = Decel(legs[i].Direction) > 0;
            var withAcceleration = Accel(legs[destination].Direction) > 0;
            if (!withDeceleration && !withAcceleration) continue;
            var curve = RoadPlanGeometry.AtGradeRightTurn(legs[i].Arm, legs[destination].Arm, withDeceleration, withAcceleration);
            graphics.DrawBezier(guide, curve[0], curve[1], curve[2], curve[3]);
        }
    }

    private enum PathKind { Protected, Conflict, Permissive }

    // Guide paths of the movements of the previewed phase: blue dashed arrows, red where two protected
    // movements cross or merge, amber for permissive movements (permissive left turns and right turns without
    // their own signal) whether or not they cross (user decisions 2026-11-30).
    private void DrawGuidePaths(Graphics graphics, PointF[] outward,
        IReadOnlyDictionary<(int Source, int Destination), ChannelizedTurn> slipLanes)
    {
        var paths = new List<PhaseGuide>();
        for (var i = 0; i < legs.Length; i++)
        {
            var leg = legs[i];
            var turns = preview!(leg.Direction);
            var dedicated = dedicatedRight?.Invoke(leg.Direction) == true;
            var hasRight = leg.Lanes.Any(lane => lane.HasFlag(SignalTurn.Right));
            foreach (var turn in new[] { SignalTurn.Left, SignalTurn.Through, SignalTurn.Right, SignalTurn.UTurn })
            {
                var moves = turns.HasFlag(turn) ||
                    // Without a right-turn signal the right turn goes with the through traffic.
                    turn == SignalTurn.Right && hasRight && !dedicated &&
                    (turns.HasFlag(SignalTurn.Through) || ConditionalRightPreview?.Invoke(leg.Direction) == true);
                if (!moves || !leg.Lanes.Any(lane => lane.HasFlag(turn))) continue;
                var permissive = turn == SignalTurn.Left && permissiveLeft?.Invoke(leg.Direction) == true ||
                    turn == SignalTurn.Right && !dedicated;
                if (GuideCurve(i, turn, outward, slipLanes) is { } curve)
                    paths.Add(new(i, curve, permissive ? PathKind.Permissive : PathKind.Protected, turn));
            }
            if (BranchGuidePaths is { } branches)
                foreach (var (lane, exit) in branches(leg.Direction))
                    if (GuideCurve(i, SignalTurn.Through, outward, slipLanes, lane, exit) is { } curve)
                        paths.Add(new(i, curve, PathKind.Protected, SignalTurn.Through));
        }
        var flattened = paths.Select(path => Flatten(path.Curve)).ToArray();
        for (var a = 0; a < paths.Count; a++)
        {
            if (paths[a].Kind != PathKind.Protected) continue;
            for (var b = 0; b < paths.Count; b++)
            {
                if (a == b || paths[b].Kind == PathKind.Permissive || paths[a].Source == paths[b].Source) continue;
                if (!Cross(flattened[a], flattened[b])) continue;
                paths[a] = paths[a] with { Kind = PathKind.Conflict };
                break;
            }
        }
        var selectedPhase = GuidePhase?.Invoke();
        if (guideViewport != ClientSize)
        {
            guideViewport = ClientSize;
            displayedGuides = fadingGuides = [];
        }
        if (selectedPhase is not null && displayedPhase is not null && !ReferenceEquals(displayedPhase, selectedPhase)
            && MotionClock.Allowed && FindForm()?.Visible == true && displayedGuides.Count > 0)
        {
            fadingGuides = displayedGuides;
            phaseTransition ??= new MotionClock(Invalidate, animateTabs: true, owner: this);
            phaseTransition.Start(MotionClock.Normal);
        }
        displayedPhase = selectedPhase;
        if (GuidePhase is not null) displayedGuides = paths;

        var width = Math.Max(1.6f, legs[0].Arm.LaneWidth * 0.16f);
        var progress = fadingGuides.Count == 0 ? 1 : phaseTransition?.At(MotionClock.Normal, 0, MotionClock.InOut) ?? 1;
        if (progress < 1) PaintGuides(fadingGuides, 1 - progress);
        else fadingGuides = [];
        PaintGuides(paths, progress);

        void PaintGuides(IReadOnlyList<PhaseGuide> guides, double opacity)
        {
            var alpha = (int)Math.Round(255 * opacity);
            if (alpha == 0) return;
            foreach (var (_, curve, kind, turn) in guides.OrderBy(path => path.Kind == PathKind.Conflict))
            {
                var color = kind switch
                {
                    PathKind.Conflict => Color.FromArgb(0xD6, 0x2C, 0x3A),
                    PathKind.Permissive => Color.FromArgb(0xF0, 0x9A, 0x1A),
                    _ when turn == SignalTurn.Through => ThroughGuideInk,
                    _ => Color.FromArgb(0x2F, 0x7B, 0xE0),
                };
                using var cap = new AdjustableArrowCap(3.2f, 3.6f);
                using var pen = new Pen(Color.FromArgb(alpha, color), width) { DashStyle = DashStyle.Dash, CustomEndCap = cap };
                graphics.DrawBezier(pen, curve[0], curve[1], curve[2], curve[3]);
            }
        }
        if (RightProhibitionPreview is null) return;
        for (var i = 0; i < legs.Length; i++)
        {
            var leg = legs[i];
            if (!RightProhibitionPreview(leg.Direction) || !leg.Lanes.Any(lane => lane.HasFlag(SignalTurn.Right)) ||
                GuideCurve(i, SignalTurn.Right, outward, slipLanes) is not { } curve) continue;
            var center = new PointF((curve[0].X + 3 * curve[1].X + 3 * curve[2].X + curve[3].X) / 8,
                (curve[0].Y + 3 * curve[1].Y + 3 * curve[2].Y + curve[3].Y) / 8);
            var diameter = Math.Max(DesktopTheme.Px(this, 10), leg.Arm.LaneWidth * .7f); // grid-exempt: 도면 내부 및 렌더 기준 크기
            using var background = new SolidBrush(DesktopTheme.CustomColors ? Color.White : SystemColors.Window);
            graphics.FillEllipse(background, center.X - diameter * .6f, center.Y - diameter * .6f, diameter * 1.2f, diameter * 1.2f);
            SignalWindow.DrawRightProhibition(graphics, center, diameter,
                DesktopTheme.CustomColors ? SignalWindow.RightProhibitionInk : SystemColors.WindowText);
        }
    }

    private void DrawTrafficGuide(Graphics graphics, PointF[] outward,
        IReadOnlyDictionary<(int Source, int Destination), ChannelizedTurn> slipLanes, TrafficMovement movement, double progress)
    {
        if (!double.IsFinite(progress) || progress <= 0) return;
        var source = Array.FindIndex(legs, leg => leg.Direction == movement.Origin);
        if (movement.Exit is { } exit && !legs.Any(leg => leg.Direction == exit)) return;
        if (source < 0 || GuideCurve(source, movement.Turn, outward, slipLanes, movement.EntryLane, movement.Exit, traffic: true) is not { } curve)
            return;
        var laneWidth = legs[source].Arm.LaneWidth;
        var inSlipLane = slipLanes.Values.Any(lane => lane.Curve == curve);
        if (curve.Length < 4 || (curve.Length - 1) % 3 != 0) return;
        if (progress < 1) curve = RevealedCurve(curve, (float)progress);
        if (!float.IsFinite(laneWidth) || laneWidth <= 0 ||
            curve.Any(point => !float.IsFinite(point.X) || !float.IsFinite(point.Y)) ||
            curve.All(point => point == curve[0])) return;
        var width = Math.Max(inSlipLane ? 1.2f : DesktopTheme.Px(this, 3), laneWidth * .23f); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var border = inSlipLane ? Math.Max(1, laneWidth * .12f) : DesktopTheme.Px(this, 2); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var edge = DesktopTheme.CustomColors ? Color.FromArgb(47, 38, 18) : SystemColors.Window;
        var ink = DesktopTheme.CustomColors ? TrafficGuideInk : SystemColors.Highlight;
        using var outline = new Pen(edge, width + border) { StartCap = LineCap.Round };
        using var arrow = new Pen(ink, width) { StartCap = LineCap.Round };
        graphics.DrawBeziers(outline, curve);
        graphics.DrawBeziers(arrow, curve);

        if (progress < .13) return;
        var tip = curve[^1];
        var dx = tip.X - curve[^2].X;
        var dy = tip.Y - curve[^2].Y;
        var tangent = MathF.Sqrt(dx * dx + dy * dy);
        if (tangent <= 0) return;
        dx /= tangent;
        dy /= tangent;
        var length = inSlipLane ? laneWidth * .9f : Math.Max(DesktopTheme.Px(this, 17), width * 4.5f); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var half = inSlipLane ? laneWidth * .34f : Math.Max(DesktopTheme.Px(this, 7), width * 1.8f); // grid-exempt: 도면 내부 및 렌더 기준 크기
        var tipInset = inSlipLane ? 0 : Math.Min(width, DesktopTheme.Px(this, 3)); // grid-exempt: 도면 내부 및 렌더 기준 크기
        tip = new PointF(tip.X + dx * tipInset, tip.Y + dy * tipInset);
        var shoulder = new PointF(tip.X - dx * length, tip.Y - dy * length);
        PointF[] head = [tip, new(shoulder.X - dy * half, shoulder.Y + dx * half),
            new(shoulder.X + dy * half, shoulder.Y - dx * half)];
        using var fill = new SolidBrush(ink);
        using var rim = new Pen(edge, border) { LineJoin = LineJoin.Round };
        graphics.DrawPolygon(rim, head);
        graphics.FillPolygon(fill, head);
    }

    private static PointF[] RevealedCurve(PointF[] curve, float progress)
    {
        var segments = (curve.Length - 1) / 3;
        var position = progress * segments;
        var before = Math.Min(segments - 1, (int)position);
        var index = before * 3;
        var part = position - before;
        var visible = new PointF[index + 4];
        Array.Copy(curve, visible, index + 1);

        PointF Between(PointF a, PointF b) => new(a.X + (b.X - a.X) * part, a.Y + (b.Y - a.Y) * part);
        var p01 = Between(curve[index], curve[index + 1]);
        var p12 = Between(curve[index + 1], curve[index + 2]);
        var p23 = Between(curve[index + 2], curve[index + 3]);
        var p012 = Between(p01, p12);
        visible[index + 1] = p01;
        visible[index + 2] = p012;
        visible[index + 3] = Between(p012, Between(p12, p23));
        return visible;
    }

    // A movement's path from the stop line of the lanes that serve it to the leg it leaves by.
    private PointF[]? GuideCurve(int source, SignalTurn turn, PointF[] outward,
        IReadOnlyDictionary<(int Source, int Destination), ChannelizedTurn> slipLanes,
        int? branchLane = null, SignalDirection? branchExit = null, bool traffic = false)
    {
        var leg = legs[source];
        var arm = leg.Arm;
        int[] lanes = branchLane is int lane ? [lane] : leg.Lanes.Select((turns, index) => (turns, index))
            .Where(item => (MainPhaseTurns?.Invoke(leg.Direction, item.index, item.turns) ?? item.turns).HasFlag(turn))
            .Select(item => item.index).ToArray();
        if (lanes.Length == 0 && !traffic) return null;
        // Volumes may be entered before lane markings. Show the movement from the middle of the entry side.
        var across = -(float)(lanes.Length > 0 ? lanes.Average() + .5 : arm.LaneCount * .5) * arm.LaneWidth;
        var startAt = traffic ? Math.Min(arm.End, arm.Junction + 2.5f * arm.LaneWidth) : arm.Junction;
        if (turn == SignalTurn.Right && ReusesRightLane(leg) && entryBays[source] is { } bay)
            startAt = Math.Min(startAt, bay.FullWidthEnd);
        var start = arm.Map(across, startAt);
        int destination;
        float exit;
        if (turn == SignalTurn.UTurn)
        {
            destination = source;
            exit = arm.LaneWidth * 0.5f;
        }
        else
        {
            var wanted = turn switch { SignalTurn.Left => RoadMovement.Left, SignalTurn.Right => RoadMovement.Right, _ => RoadMovement.Straight };
            var mapped = branchExit ?? GuideDestination?.Invoke(leg.Direction, turn);
            if (turn == SignalTurn.Right && mapped is null && ChannelizedDestination(outward, source) is int corner &&
                slipLanes.TryGetValue((source, corner), out var adjacentSlip))
                return adjacentSlip.Curve;
            var candidates = Enumerable.Range(0, legs.Length).Where(d => d != source && (branchExit.HasValue || GuideDestination is not null
                ? legs[d].Direction == mapped : SignalDrawingMap.Movement(outward[source], outward[d]) == wanted)).ToArray();
            if (candidates.Length == 0) return null;
            // Through: the leg most nearly opposite; turns: the one closest to a right angle.
            float Score(int d)
            {
                var dot = -outward[source].X * outward[d].X - outward[source].Y * outward[d].Y;
                return wanted == RoadMovement.Straight ? -dot : Math.Abs(dot);
            }
            destination = candidates.OrderBy(Score).First();
            var target = legs[destination].Arm;
            exit = turn switch
            {
                SignalTurn.Left => target.LaneWidth * 0.5f,
                SignalTurn.Right => target.OutboundWidth - target.LaneWidth * 0.5f,
                _ => target.OutboundWidth / 2,
            };
        }
        // Use the same centreline as the painted slip lane, including its entry and exit lane offsets.
        if (turn == SignalTurn.Right && slipLanes.TryGetValue((source, destination), out var slipLane))
            return slipLane.Curve;
        var to = legs[destination].Arm;
        var endAt = traffic ? Math.Min(to.End, to.Junction + 2.5f * to.LaneWidth) : to.Junction + .6f * to.LaneWidth;
        var end = to.Map(exit, endAt);
        var reach = Math.Max(arm.Junction, to.Junction) * (turn == SignalTurn.UTurn ? 0.9f : 0.55f);
        return [start, arm.Map(across, arm.Junction - reach), to.Map(exit, to.Junction - reach), end];
    }

    private static PointF[] Flatten(PointF[] curve)
    {
        var points = new PointF[17];
        for (var i = 0; i < points.Length; i++)
        {
            var t = i / (points.Length - 1f);
            var u = 1 - t;
            points[i] = new PointF(
                u * u * u * curve[0].X + 3 * u * u * t * curve[1].X + 3 * u * t * t * curve[2].X + t * t * t * curve[3].X,
                u * u * u * curve[0].Y + 3 * u * u * t * curve[1].Y + 3 * u * t * t * curve[2].Y + t * t * t * curve[3].Y);
        }
        return points;
    }

    // Two paths cross (or end together) when any of their segments intersect.
    private static bool Cross(PointF[] a, PointF[] b)
    {
        if (Distance(a[^1], b[^1]) < 3) return true;
        for (var i = 0; i < a.Length - 1; i++)
            for (var j = 0; j < b.Length - 1; j++)
                if (Intersect(a[i], a[i + 1], b[j], b[j + 1])) return true;
        return false;

        static float Distance(PointF p, PointF q) => MathF.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));
        static float Side(PointF p, PointF q, PointF r) => (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X);
        static bool Intersect(PointF p1, PointF p2, PointF q1, PointF q2)
        {
            var d1 = Side(q1, q2, p1);
            var d2 = Side(q1, q2, p2);
            var d3 = Side(p1, p2, q1);
            var d4 = Side(p1, p2, q2);
            return (d1 > 0) != (d2 > 0) && (d3 > 0) != (d4 > 0);
        }
    }

    private EntryBay? BuildEntryBay(Leg leg, float? join)
    {
        var arm = leg.Arm;
        var length = Decel(leg.Direction);
        if (length > 0)
        {
            var startAt = join ?? StopDistance(leg);
            var edge = -arm.InboundWidth;
            var bayEdge = edge - arm.LaneWidth;
            var end = RoadPlanGeometry.AuxiliaryLaneEnd(arm, (decimal)length, startAt);
            var available = Math.Max(0, arm.End - startAt);
            var fullEnd = startAt + Math.Min(available * .9f, Math.Max((end - startAt) * .65f, 4));
            end = Math.Min(arm.End, Math.Max(end, fullEnd + 1));
            var mouth = join ?? arm.Junction;
            return new([arm.Map(edge, mouth), arm.Map(bayEdge, mouth), arm.Map(bayEdge, fullEnd), arm.Map(edge, end)],
                join, end, fullEnd, false);
        }
        if (!ReusesRightLane(leg) || join is not float start) return null;
        var inner = -arm.InboundWidth;
        var outer = inner - arm.LaneWidth;
        return new([arm.Map(inner, start), arm.Map(outer, start), arm.Map(outer, arm.End), arm.Map(inner, arm.End)],
            join, arm.End, arm.End, true);
    }

    private void DrawEntryBay(Graphics graphics, Leg leg, EntryBay bay)
    {
        var selected = ReusesRightLane(leg) && SelectedLane?.Invoke(leg.Direction, leg.Lanes.Length - 1) == true;
        using var pavement = new SolidBrush(selected ? Color.FromArgb(37, 108, 137) : IsSelected(leg) ? SelectedRoad : Asphalt);
        graphics.FillPolygon(pavement, bay.Outline);
        using var kerb = new Pen(IsSelected(leg) ? Color.LightSkyBlue : Color.WhiteSmoke, 1.2f);
        graphics.DrawLines(kerb, bay.Outline[1..]);
        var allowed = preview?.Invoke(leg.Direction) ?? SignalTurn.None;
        if (!selected && ((allowed.HasFlag(SignalTurn.Right) && dedicatedRight?.Invoke(leg.Direction) == true) ||
            ReusesRightLane(leg) && allowed.HasFlag(SignalTurn.Through) && dedicatedRight?.Invoke(leg.Direction) != true))
        {
            using var green = new SolidBrush(Color.FromArgb(150, 19, 114, 86));
            graphics.FillPolygon(green, bay.Outline);
        }
    }

    private void DrawExitAuxiliaryLane(Graphics graphics, Leg leg, double length, float? join)
    {
        var arm = leg.Arm;
        if (length <= 0) return;
        var outline = RoadPlanGeometry.AuxiliaryLaneOutline(arm, false, (decimal)length, join);
        using var pavement = new SolidBrush(IsSelected(leg) ? SelectedRoad : Asphalt);
        graphics.FillPolygon(pavement, outline);
        using var kerb = new Pen(IsSelected(leg) ? Color.LightSkyBlue : Color.WhiteSmoke, 1.2f);
        graphics.DrawLines(kerb, outline[1..]);
        var centre = arm.OutboundWidth + 0.5f * arm.LaneWidth;
        var laneStart = join ?? arm.Junction;
        var usableLength = arm.Unmap(outline[2]).Distance - laneStart;
        if (usableLength < 7) return;
        using var arrow = new Pen(Color.WhiteSmoke, 1.15f) { EndCap = LineCap.ArrowAnchor };
        var start = arm.Map(centre, laneStart + usableLength * 0.24f);
        var end = arm.Map(centre, laneStart + usableLength * 0.85f);
        graphics.DrawLine(arrow, start, end);
    }

    private void DrawChannelizedTurn(Graphics graphics, Leg source, Leg destination, SlipGeometry geometry)
    {
        var plan = geometry.Turn;
        // Pave the corner between both carriageways before drawing the slip and its raised island.
        // Otherwise the small wedges between the chamfer and the island appear as gaps in the pavement.
        using (var connectingPavement = new SolidBrush(Asphalt))
            graphics.FillPolygon(connectingPavement, [.. plan.InnerKerb,
                destination.Arm.Map(destination.Arm.OutboundWidth, destination.Arm.Junction),
                source.Arm.Map(-source.Arm.InboundWidth, source.Arm.Junction)]);
        var selected = ReusesRightLane(source) && SelectedLane?.Invoke(source.Direction, source.Lanes.Length - 1) == true;
        var allowed = preview?.Invoke(source.Direction) ?? SignalTurn.None;
        var lit = ReusesRightLane(source) && allowed.HasFlag(dedicatedRight?.Invoke(source.Direction) == true ? SignalTurn.Right : SignalTurn.Through);
        using var pavement = new SolidBrush(selected ? Color.FromArgb(37, 108, 137) : lit ? Color.FromArgb(19, 114, 86) :
            IsSelected(source) ? SelectedRoad : Asphalt);
        graphics.FillPolygon(pavement, [.. plan.OuterKerb, .. plan.InnerKerb.Reverse()]);
        using var edge = new Pen(IsSelected(source) ? Color.LightSkyBlue : Color.WhiteSmoke, 1.2f) { LineJoin = LineJoin.Round };
        graphics.DrawLines(edge, plan.OuterKerb);
        var island = geometry.Island;
        if (SignalPlanMeasure.MeasuringIslands)
            SignalPlanMeasure.RecordIsland(source.Arm.Index, island, Flatten(plan.Curve));
        if (island.Length < 3) return;
        using var islandFill = new SolidBrush(Island);
        using var kerb = new Pen(Color.WhiteSmoke, 1.05f) { LineJoin = LineJoin.Round };
        graphics.FillPolygon(islandFill, island);
        graphics.DrawPolygon(kerb, island);
    }

    private void DrawRoad(Graphics graphics, Leg leg, EntryBay? bay, ChannelizedTurn? slip, float? exitJoin)
    {
        var arm = leg.Arm;
        var entryJoin = slip?.EntryJoin;
        var far = -arm.End;
        var near = -arm.Junction;
        var left = -arm.InboundWidth;
        var state = graphics.Save();
        using var transform = new Matrix(-arm.Outward.Y, arm.Outward.X, -arm.Outward.X, -arm.Outward.Y, arm.Center.X, arm.Center.Y);
        graphics.MultiplyTransform(transform);
        using var background = new SolidBrush(IsSelected(leg) ? SelectedRoad : Asphalt);
        graphics.FillRectangle(background, left, far, arm.InboundWidth + arm.OutboundWidth, near - far + 0.5f);
        using var dashed = new Pen(Color.WhiteSmoke, 1) { DashStyle = DashStyle.Dash, DashPattern = [5, 4] };
        void DrawExitLines(float end)
        {
            for (var lane = 1; lane < arm.OutboundLaneCount; lane++)
                graphics.DrawLine(dashed, lane * arm.LaneWidth, far, lane * arm.LaneWidth, end);
        }
        if (leg.Empty)
        {
            DrawExitLines(near);
            graphics.Restore(state);
            return;
        }
        using var edge = new Pen(IsSelected(leg) ? Color.LightSkyBlue : Color.FromArgb(222, 227, 231), 1.2f);
        if (bay is null) DrawRoadEdge(left, 0, entryJoin);
        else
        {
            if (!bay.FullLength) graphics.DrawLine(edge, left, far, left, -bay.TaperEnd);
            var boundary = bay.Join is float join ? -join : near;
            using var separator = new Pen(Color.WhiteSmoke, 1.05f) { DashStyle = DashStyle.Dash };
            graphics.DrawLine(separator, left, -bay.TaperEnd, left, boundary);
            if (bay.Join.HasValue) graphics.DrawLine(edge, left, boundary, left, near);
        }
        DrawRoadEdge(arm.OutboundWidth, Accel(leg.Direction), exitJoin);
        void DrawRoadEdge(float across, double length, float? join)
        {
            var laneStart = join ?? arm.Junction;
            if (length <= 0)
            {
                graphics.DrawLine(edge, across, far, across, -laneStart);
                return;
            }
            var boundary = -RoadPlanGeometry.AuxiliaryLaneEnd(arm, (decimal)length, laneStart);
            graphics.DrawLine(edge, across, far, across, boundary);
            using var separator = new Pen(Color.WhiteSmoke, 1.05f) { DashStyle = DashStyle.Dash };
            graphics.DrawLine(separator, across, boundary, across, -laneStart);
            if (join.HasValue) graphics.DrawLine(edge, across, -laneStart, across, near);
        }

        var band = CrosswalkBand(leg);
        var stop = -StopDistance(leg);
        var allowed = preview?.Invoke(leg.Direction) ?? SignalTurn.None;
        using (var selection = new SolidBrush(Color.FromArgb(37, 108, 137)))
        using (var green = new SolidBrush(Color.FromArgb(19, 114, 86)))
        using (var yield = new SolidBrush(Color.FromArgb(164, 91, 18)))
        {
            for (var lane = 0; lane < arm.LaneCount; lane++)
            {
                var laneLeft = -arm.LaneWidth * (lane + 1);
                var turns = leg.Lanes[lane];
                var phaseTurns = turns == SignalTurn.Right && dedicatedRight?.Invoke(leg.Direction) != true ? SignalTurn.Through :
                    MainPhaseTurns?.Invoke(leg.Direction, lane, turns) ?? turns;
                if (SelectedLane?.Invoke(leg.Direction, lane) == true)
                    graphics.FillRectangle(selection, laneLeft, far, arm.LaneWidth, stop - far);
                else if ((allowed & phaseTurns) != 0 || branchPreview?.Invoke(leg.Direction, lane) == true)
                {
                    var brush = turns.HasFlag(SignalTurn.Left) && !turns.HasFlag(SignalTurn.Through) && permissiveLeft?.Invoke(leg.Direction) == true ? yield : green;
                    graphics.FillRectangle(brush, laneLeft + arm.LaneWidth * 0.08f, far, arm.LaneWidth * 0.84f, stop - far);
                }
            }
        }

        // U-turn bay beside the first lane (2026 input; not part of the 2013 drawing).
        var uTurnMetres = leg.Lanes.Length > 0 && leg.Lanes[0].HasFlag(SignalTurn.UTurn) ? uTurnAuxiliary?.Invoke(leg.Direction) ?? 0 : 0;
        using var centerline = new Pen(Color.FromArgb(245, 192, 54), 1.35f);
        if (uTurnMetres > 0)
        {
            var bayEnd = -RoadPlanGeometry.AuxiliaryLaneEnd(arm, (decimal)uTurnMetres, arm.Junction);
            using var bayStripe = new Pen(Color.FromArgb(245, 192, 54), 1.1f) { DashStyle = DashStyle.Dash };
            graphics.DrawLine(centerline, 0, far, 0, bayEnd);
            graphics.DrawLine(bayStripe, 0, bayEnd, 0, stop);
        }
        else graphics.DrawLine(centerline, 0, far, 0, stop);
        var stopLeft = bay is { Join: null } ? left - arm.LaneWidth : left;
        RoadMarkings.DrawStopLine(graphics, stopLeft, 0, stop, arm.LaneWidth);
        DrawExitLines(near - band);
        var markingChoice = DrawEntryMarkings(graphics, leg, bay, slip is not null, far, stop, dashed);
        if (slip is not null) DrawSlipMarking(graphics, arm, slip, markingChoice);
        if (band > 0)
        {
            // Zebra bars along the road across the whole leg, between the stop line and the junction.
            using var zebra = new SolidBrush(Color.FromArgb(238, 240, 242));
            var bar = Math.Max(1.2f, arm.LaneWidth * 0.2f);
            var right = arm.OutboundWidth;
            for (var x = stopLeft + bar * 0.5f; x + bar <= right; x += bar * 2)
                graphics.FillRectangle(zebra, x, near - band * 0.95f, bar, band * 0.85f);
            if (PedestrianGreenPreview?.Invoke(leg.Direction) == true)
            {
                // The casing stays visible on the white zebra stripes while the pink core stands out on asphalt.
                var ink = DesktopTheme.CustomColors ? PedestrianGuideInk : SystemColors.Highlight;
                var casingColor = DesktopTheme.CustomColors ? PedestrianGuideOutline : SystemColors.WindowText;
                var stroke = Math.Max(2.5f, arm.LaneWidth * .38f);
                var dash = Math.Max(5, arm.LaneWidth * .75f);
                var gap = Math.Max(4, arm.LaneWidth * .40f);
                using var casing = Dash(casingColor, stroke + Math.Max(2, arm.LaneWidth * .20f));
                using var pedestrian = Dash(ink, stroke);
                var y = near - band * .5f;
                graphics.DrawLine(casing, left, y, right, y);
                graphics.DrawLine(pedestrian, left, y, right, y);

                Pen Dash(Color color, float width) => new(color, width) { DashPattern = [dash / width, gap / width] };
            }
        }
        graphics.Restore(state);
    }

    // The crosswalk length on a small tag beside the receiving side, after every road is drawn so no leg covers it.
    private float CrosswalkBand(Leg leg) => Crosswalk?.Invoke(leg.Direction) > 0 || HasCrosswalk?.Invoke(leg.Direction) == true
        ? leg.Arm.LaneWidth * 1.15f : 0;

    private float StopDistance(Leg leg) => leg.Arm.Junction + CrosswalkBand(leg) + Math.Max(2, leg.Arm.LaneWidth * .3f);

    private PlanMarking.Choice DrawEntryMarkings(Graphics graphics, Leg leg, EntryBay? bay, bool slip, float far, float stop, Pen separator)
    {
        var arm = leg.Arm;
        var marks = new List<PlanMarking.Lane>();
        for (var lane = 0; lane < arm.LaneCount; lane++)
        {
            var edge = -arm.LaneWidth * (lane + 1);
            if (lane < arm.LaneCount - 1) graphics.DrawLine(separator, edge, far, edge, stop);
            marks.Add(Marking(leg.Lanes[lane], edge, far, stop));
        }
        if (bay is not null)
            marks.Add(Marking(SignalTurn.Right, -arm.InboundWidth - arm.LaneWidth, -bay.FullWidthEnd,
                bay.Join is float join ? -join : stop));

        var scale = PlanMarking.DeviceScale(graphics);
        var style = RoadMarkingStyle.General;
        var slipMark = SlipMarking(arm.LaneWidth);
        var choice = PlanMarking.Choose(slip ? [.. marks, slipMark] : marks, style, scale);
        for (var lane = 0; lane < marks.Count; lane++)
        {
            var mark = marks[lane];
            var (drawn, head) = PlanMarking.Draw(graphics, mark, style, scale, choice);
            markingHints.Add(arm, mark.Surface, mark.Turns);
            SignalPlanMeasure.RecordLane(arm.Index, leg.Direction, lane, mark.Turns, drawn, head, choice);
        }
        SignalPlanMeasure.RecordRoad(arm.Index, leg.Direction, leg.Lanes.Length,
            leg.Lanes.Count(turns => turns != SignalTurn.None) + (bay is not null && !ReusesRightLane(leg) ? 1 : 0),
            arm.LaneCount + (bay is null ? 0 : 1), arm.LaneCount + (bay is { Join: null } ? 1 : 0),
            arm.LaneCount + (bay is { FullLength: true } ? 1 : 0),
            bay is { FullLength: false }, slip);
        return choice;

        PlanMarking.Lane Marking(SignalTurn turns, float edge, float from, float line) =>
            new(turns, RoadMarkings.PlanBox(edge + arm.LaneWidth / 2, from, line, arm.LaneWidth, RoadMarkings.ApproachClearance(arm.LaneWidth)),
                new RectangleF(edge, from, arm.LaneWidth, Math.Max(0, line - from)));
    }

    private static PlanMarking.Lane SlipMarking(float width) =>
        new(SignalTurn.Right, new RectangleF(-width * .4f, -width * .68f, width * .8f, width * 1.36f),
            new RectangleF(-width * .46f, -width * .7f, width * .92f, width * 1.4f));

    private static void DrawSlipMarking(Graphics graphics, RoadArm arm, ChannelizedTurn slip, PlanMarking.Choice choice)
    {
        var points = Flatten(slip.Curve);
        var center = points[8];
        var dx = points[9].X - points[7].X;
        var dy = points[9].Y - points[7].Y;
        var length = MathF.Sqrt(dx * dx + dy * dy);
        if (length <= .001f) return;
        // The curve already uses world coordinates. Keep the caller's device transform, but replace the lane-local rotation.
        var across = arm.Unmap(center);
        var tangentAcross = (dy * arm.Outward.X - dx * arm.Outward.Y) / length;
        var tangentDown = -(dx * arm.Outward.X + dy * arm.Outward.Y) / length;
        var state = graphics.Save();
        using var matrix = new Matrix(tangentDown, -tangentAcross, tangentAcross, tangentDown, across.Across, -across.Distance);
        graphics.MultiplyTransform(matrix);
        PlanMarking.Draw(graphics, SlipMarking(arm.LaneWidth), RoadMarkingStyle.General, PlanMarking.DeviceScale(graphics), choice);
        graphics.Restore(state);
    }

    private void DrawCrosswalkLabel(Graphics graphics, Leg leg)
    {
        var crosswalk = Crosswalk?.Invoke(leg.Direction) ?? 0;
        if (leg.Empty || (crosswalk <= 0 && HasCrosswalk?.Invoke(leg.Direction) != true)) return;
        var arm = leg.Arm;
        var label = crosswalk > 0 ? $"횡단보도 {crosswalk:0.#}m" : "횡단보도";
        using var small = new Font(Font.FontFamily, Math.Max(6.5f, Font.SizeInPoints * 0.82f));
        var size = graphics.MeasureString(label, small);
        var at = arm.Map(arm.OutboundWidth + arm.LaneWidth * 0.4f + size.Height, arm.Junction + arm.LaneWidth * 0.6f);
        var box = new RectangleF(at.X - size.Width / 2 - 3, at.Y - size.Height / 2 - 1, size.Width + 6, size.Height + 2);
        using var fill = new SolidBrush(Color.FromArgb(235, DesktopTheme.Surface));
        graphics.FillRectangle(fill, box);
        using var ink = new SolidBrush(Theme.Tone(Color.FromArgb(60, 64, 72)));
        graphics.DrawString(label, small, ink, box.X + 3, box.Y + 1);
    }

    // 5·6-leg plans name their legs by compass direction too (user request 2026-11-30), with a number when two
    // older clock positions share a bearing.
    private string LegName(Leg leg)
    {
        if (LegLabel?.Invoke(leg.Direction) is { } label) return label;
        if (legClock is null) return SignalDrawingMap.DirectionLabel(leg.Direction);
        var name = SignalDrawingMap.LegDirectionLabel(leg.Clock);
        var same = legs.Where(other => SignalDrawingMap.LegDirectionLabel(other.Clock) == name).OrderBy(other => other.Clock).ToList();
        return same.Count > 1 ? $"{name}-{same.IndexOf(leg) + 1}" : name;
    }

    private void DrawBadge(Graphics graphics, Leg leg) =>
        ApproachPlanButtons.DrawBadge(this, graphics, BadgeBounds(leg), LegName(leg), IsSelected(leg));

    private float BadgeHeight(float laneWidth) => Math.Max(Font.Height + 4, Math.Clamp(laneWidth * 1.5f, 17, 24));

    private RectangleF BadgeBounds(Leg leg)
    {
        var arm = leg.Arm;
        var point = arm.Map(0, arm.End + arm.LaneWidth * 1.8f);
        var width = Math.Max(Math.Clamp(arm.LaneWidth * 3.1f, 22, 48),
            TextRenderer.MeasureText(LegName(leg), Font, Size.Empty, TextFormatFlags.NoPadding).Width + 10);
        var height = BadgeHeight(arm.LaneWidth);
        var left = Math.Clamp(point.X - width / 2, 0, Math.Max(0, ClientSize.Width - width));
        var top = Math.Clamp(point.Y - height / 2, 0, Math.Max(0, ClientSize.Height - height));
        return new RectangleF(left, top, width, height);
    }

    private (SignalDirection Direction, int? Lane)? HitTest(Point point)
    {
        foreach (var leg in legs)
            if (BadgeBounds(leg).Contains(point)) return (leg.Direction, null);
        foreach (var leg in legs.Where(ReusesRightLane))
            if (entryBays[leg.Arm.Index] is { } bay && Contains(bay.Outline) ||
                reusedSlipLanes.TryGetValue(leg.Arm.Index, out var slip) && Contains([..slip.OuterKerb, ..slip.InnerKerb.Reverse()]))
                return (leg.Direction, leg.Lanes.Length - 1);
        foreach (var leg in legs)
        {
            if (!leg.Empty && leg.Arm.LaneAt(point) is int lane) return (leg.Direction, lane);
            if (leg.Arm.ContainsRoad(point)) return (leg.Direction, null);
        }
        return null;

        bool Contains(PointF[] outline)
        {
            using var path = new GraphicsPath();
            path.AddPolygon(outline);
            return path.IsVisible(point);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitTest(e.Location);
        var fallback = hit is { Lane: int lane } && legs.Any(leg => leg.Direction == hit.Value.Direction &&
            ReusesRightLane(leg) && lane == leg.Lanes.Length - 1) ? SignalTurn.Right : SignalTurn.None;
        markingHints.Update(this, e.Location, fallback);
        Cursor = HitMajorAxis(e.Location) || AddTarget(e.Location) is not null || MinusTarget(e.Location) is not null || DiagonalTarget(e.Location) is not null ||
            (LaneSelected is not null || ApproachSelected is not null) && hit is not null ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && DiagonalTarget(e.Location) is { } diagonal)
        {
            DiagonalAddRequested?.Invoke(diagonal);
            return;
        }
        if (e.Button == MouseButtons.Left && AddTarget(e.Location) is { } adding)
        {
            if (MissingApproachRestoreRequested is { } restore && legs.All(leg => leg.Direction != adding))
                restore(adding);
            else
                LaneAddRequested?.Invoke(adding);
            return;
        }
        if (e.Button == MouseButtons.Left && MinusTarget(e.Location) is { } removing)
        {
            if (legs.FirstOrDefault(leg => leg.Direction == removing) is { Lanes.Length: > 1 } leg)
                LaneRemoveRequested?.Invoke(removing, leg.Lanes.Length - 1);
            return;
        }
        if (e.Button == MouseButtons.Left && HitMajorAxis(e.Location))
        {
            MajorAxisToggleRequested?.Invoke();
            return;
        }
        if (e.Button == MouseButtons.Right && (LaneAddRequested is not null || ApproachRemoveRequested is not null))
        {
            ShowLaneMenu(e.Location);
            return;
        }
        if (e.Button != MouseButtons.Left || HitTest(e.Location) is not { } hit) return;
        if (hit.Lane is not null && EditApproachMenu is not null) ShowLaneMenu(e.Location);
        else if (hit.Lane is int lane && LaneSelected is not null) LaneSelected(hit.Direction, lane);
        else ApproachSelected?.Invoke(hit.Direction);
    }

    private void ShowLaneMenu(Point location)
    {
        if (BuildLaneMenu(location) is not { } menu) return;
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, location);
    }

    internal ContextMenuStrip? BuildLaneMenu(Point location)
    {
        var hit = HitTest(location);
        var target = AddTarget(location) ?? hit?.Direction;
        if (target is not { } direction) return null;
        var menu = MenuRenderer.Context();
        var leg = legs.FirstOrDefault(item => item.Direction == direction);
        if (leg is not null && EditApproachMenu is { } edit)
        {
            edit(menu, direction);
            DesktopTheme.Apply(menu);
            return menu;
        }
        var name = leg is null ? DirectionName(direction) : LegName(leg);
        var count = leg?.Lanes.Length ?? 0;
        if (leg is null && MissingApproachRestoreRequested is { } restore)
            menu.Items.Add($"{name} 접근로 복원 (4지)", null, (_, _) => restore(direction));
        if (LaneAddRequested is not null && (leg is not null || EditApproachMenu is null))
        {
            var add = menu.Items.Add($"{name} 차로 추가", null, (_, _) => LaneAddRequested?.Invoke(direction));
            add.Enabled = count < 8;
        }
        if (hit?.Lane is int lane && LaneRemoveRequested is not null)
            menu.Items.Add($"이 차로 삭제 ({name} {lane + 1}차로)", null, (_, _) => LaneRemoveRequested?.Invoke(direction, lane));
        if (count > 0 && CrosswalkEditRequested is not null)
        {
            var length = Crosswalk?.Invoke(direction) ?? 0;
            menu.Items.Add(length > 0 ? $"{name} 횡단보도 길이 수정 ({length:0.#} m)" :
                HasCrosswalk?.Invoke(direction) == true ? $"{name} 횡단보도 길이 입력" : $"{name} 횡단보도 추가",
                null, (_, _) => CrosswalkEditRequested?.Invoke(direction));
        }
        if (leg is not null && ApproachRemoveRequested is not null)
        {
            var remove = menu.Items.Add(ApproachRemoveText(name), null, (_, _) => ApproachRemoveRequested?.Invoke(direction));
            remove.Enabled = ApproachCanRemove?.Invoke(direction) != false;
        }
        DesktopTheme.Apply(menu);
        return menu;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            approachMotion?.Dispose();
            ClearApproachFrame();
            markingHints.Dispose();
            phaseTransition?.Dispose();
            trafficTransition?.Dispose();
            majorAxisMotion?.Dispose();
            majorAxisVisibility?.Dispose();
        }
        base.Dispose(disposing);
    }
}
