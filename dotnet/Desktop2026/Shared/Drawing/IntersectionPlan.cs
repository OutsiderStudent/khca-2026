using Khcm.Edition2026;

namespace Khcm.Desktop;

// 비신호교차로 plan in the KHCM 2013 drawing style, drawn by the signal plan (SignalPlanSketch) with this
// analysis's legs: lanes come from each approach's lane plan, the two-lane major road option and the major
// right-turn lane option. The road drawing shows a line at each approach entrance in either control mode.
// Approach mapping: the 북측 approach (traffic from the north) is the 2026 Southbound leg at 12 o'clock, and so on.
internal sealed class IntersectionPlan : IntersectionDrawing
{
    private static readonly Dictionary<Approach, SignalDirection> Legs = new()
    {
        [Approach.North] = SignalDirection.Southbound, [Approach.East] = SignalDirection.Westbound,
        [Approach.South] = SignalDirection.Northbound, [Approach.West] = SignalDirection.Eastbound,
    };

    private readonly Func<Approach?> missing;
    private readonly Func<MajorAxis> axis;
    private readonly Func<bool> stopped;
    private readonly SignalPlanSketch sketch;

    internal event Action<Approach>? ApproachSelected;
    internal event Action<Approach, LanePlan>? LanePlanChanged;
    internal event Action<bool>? MajorLaneCountChanged;
    internal event Action<Approach, int>? AdditionalLanesChanged;
    internal event Action<Approach, SignalTurn[]>? MarkingsChanged;
    internal event Action<MajorAxis>? MajorAxisChanged;
    internal Func<MajorAxis?>? AnalyzedMajorAxis { get; set; }
    internal event Action<Approach?>? MissingApproachChanged;
    internal Func<Approach?>? ActiveApproach { get; set; }
    internal Func<(Approach Origin, Turn Turn)?>? SelectedTrafficMovement { get; set; }
    // Lane plan of an approach (UnsignalizedWindow.LaneLabels order) and the road options; null = 공용.
    internal Func<Approach, LanePlan>? LanePlanOf { get; set; }
    internal Func<Approach, int>? AdditionalLanesOf { get; set; }
    internal Func<Approach, SignalTurn[]?>? CustomLaneMarkingsOf { get; set; }
    internal Func<bool>? TwoLaneMajor { get; set; }
    internal Func<bool>? MajorRightTurnLane { get; set; }

    internal IntersectionPlan(Func<Approach?> missing, Func<MajorAxis> axis, Func<bool> stopped)
    {
        this.missing = missing;
        this.axis = axis;
        this.stopped = stopped;
        sketch = new SignalPlanSketch(Geometry)
        {
            Dock = DockStyle.Fill,
            Caption = "접근로를 누르면 그 접근로의 교통량 입력으로 이동합니다.",
            SelectedApproach = direction => ActiveApproach?.Invoke() == Of(direction),
            SelectedTrafficMovement = () => SelectedTrafficMovement?.Invoke() is { } movement
                ? new(Legs[movement.Origin], DrawingTurn(movement.Turn), Legs[UnsignalizedInput.Exit(movement.Origin, movement.Turn)])
                : null,
        };
        sketch.ApproachSelected += direction => ApproachSelected?.Invoke(Of(direction));
        Controls.Add(sketch);
    }

    internal void TransitionMajorAxis(MajorAxis previous, MajorAxis current) => sketch.TransitionMajorAxis(previous, current);

    internal void TransitionMajorAxisVisibility(MajorAxis? previous, MajorAxis? current) =>
        sketch.TransitionMajorAxisVisibility(previous, current);

    internal SignalPlanSketch.ApproachFrame? CaptureDepartingApproach(Approach approach) =>
        sketch.CaptureDepartingApproach(SignalDrawingMap.CardinalClock(Legs[approach]));

    internal void DisplayApproachChange(Approach approach, bool restored, SignalPlanSketch.ApproachFrame? departure) =>
        sketch.DisplayApproachChange(SignalDrawingMap.CardinalClock(Legs[approach]), restored, departure);

    internal void EnableEditing(IReadOnlyList<string> laneLabels)
    {
        sketch.Caption = "중앙 화살표 · 주도로 / 우클릭 · 접근로 삭제";
        sketch.DisplayedMajorAxis = () => stopped() ? axis() : AnalyzedMajorAxis?.Invoke();
        sketch.CanToggleMajorAxis = stopped;
        sketch.MajorAxisToggleRequested += () =>
            MajorAxisChanged?.Invoke(axis() == MajorAxis.EastWest ? MajorAxis.NorthSouth : MajorAxis.EastWest);
        sketch.AccessibleName = "비신호교차로 도면 편집";
        sketch.AccessibleDescription = "스페이스 또는 Enter로 주도로와 접근로 편집 메뉴를 엽니다.";
        sketch.TabStop = true;
        sketch.ShowLaneCountControls = stopped;
        sketch.LaneCountChangeAllowed = (direction, delta) =>
            CanChangeLaneCount(Of(direction), delta);
        sketch.LaneAddRequested += direction => ChangeLaneCount(Of(direction), 1);
        sketch.LaneRemoveRequested += (direction, _) => ChangeLaneCount(Of(direction), -1);
        sketch.ApproachRemoveRequested += direction => MissingApproachChanged?.Invoke(Of(direction));
        sketch.MissingApproachRestoreRequested += _ => MissingApproachChanged?.Invoke(null);
        sketch.EditApproachMenu = (menu, direction) => AddApproachCommands(menu.Items, Of(direction));
        sketch.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Enter or Keys.Space or Keys.Apps) e.IsInputKey = true;
        };
        sketch.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Space or Keys.Apps)) return;
            e.SuppressKeyPress = true;
            var menu = MenuRenderer.Context();
            if (stopped())
            {
                menu.Items.Add(new ToolStripMenuItem("주도로 · 동서축", null,
                    (_, _) => MajorAxisChanged?.Invoke(MajorAxis.EastWest)) { Checked = axis() == MajorAxis.EastWest });
                menu.Items.Add(new ToolStripMenuItem("주도로 · 남북축", null,
                    (_, _) => MajorAxisChanged?.Invoke(MajorAxis.NorthSouth)) { Checked = axis() == MajorAxis.NorthSouth });
                menu.Items.Add(new ToolStripSeparator());
            }
            foreach (var approach in Legs.Keys)
            {
                var item = new ToolStripMenuItem(ApproachLabel(approach));
                AddApproachCommands(item.DropDownItems, approach);
                menu.Items.Add(item);
            }
            DesktopTheme.Apply(menu);
            menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
            menu.Show(sketch, new Point(8, 24));
        };

        void AddApproachCommands(ToolStripItemCollection items, Approach approach)
        {
            var name = ApproachLabel(approach);
            if (approach == missing())
            {
                items.Add($"{name} 접근로 복원 (4지)", null, (_, _) => MissingApproachChanged?.Invoke(null));
                return;
            }
            if (stopped())
            {
                var current = LanePlanOf?.Invoke(approach) ?? LanePlan.Shared;
                var layouts = new ToolStripMenuItem("차로 구성");
                var options = Enum.GetValues<LanePlan>();
                foreach (var option in options)
                {
                    var count = ApproachLanes(approach, option).Length;
                    var item = new ToolStripMenuItem($"{laneLabels[(int)option]} ({count}차로)", null,
                        (_, _) => LanePlanChanged?.Invoke(approach, option)) { Checked = option == current && CustomLaneMarkingsOf?.Invoke(approach) is null };
                    layouts.DropDownItems.Add(item);
                }
                items.Add(layouts);
                if (UnsignalizedAnalysis.IsMajor(approach, axis()))
                {
                    var twoLanes = TwoLaneMajor?.Invoke() == true;
                    var main = new ToolStripMenuItem("주도로 편도 기본 차로");
                    main.DropDownItems.Add(new ToolStripMenuItem("1차로 (1×1)", null,
                        (_, _) => MajorLaneCountChanged?.Invoke(false)) { Checked = !twoLanes });
                    main.DropDownItems.Add(new ToolStripMenuItem("2차로 (2×1)", null,
                        (_, _) => MajorLaneCountChanged?.Invoke(true)) { Checked = twoLanes });
                    items.Add(main);
                }
                items.Add(new ToolStripSeparator());
            }
            items.Add(new ToolStripMenuItem(SignalPlanSketch.ApproachRemoveText(name), null,
                (_, _) => MissingApproachChanged?.Invoke(approach)) { Enabled = missing() is null });
        }
    }

    internal void ChangeLaneCount(Approach approach, int delta)
    {
        if (!CanChangeLaneCount(approach, delta)) return;
        if (CustomLaneMarkingsOf?.Invoke(approach) is not null)
        {
            var current = LaneMarkings(approach);
            if (delta < 0)
            {
                var next = current.Length == 2 ? new[] { current[0] | current[1] }
                    : (current[^1] & SignalTurn.Right) != 0 ? [.. current[..^2], current[^1]] : current[..^1];
                MarkingsChanged?.Invoke(approach, next);
            }
            else
            {
                var outward = (current[^1] & SignalTurn.Right) != 0;
                var insert = outward ? current.Length - 1 : current.Length;
                var marking = (AllowedMarkings(approach) & SignalTurn.Through) != 0 ? SignalTurn.Through :
                    insert > 0 ? current[insert - 1] : current[0];
                if (current.Length == 1 && (current[0] & SignalTurn.Right) != 0)
                {
                    var inner = current[0] & ~SignalTurn.Right;
                    MarkingsChanged?.Invoke(approach, [inner == SignalTurn.None ? marking : inner, current[0] & (SignalTurn.Through | SignalTurn.Right)]);
                }
                else
                    MarkingsChanged?.Invoke(approach, [.. current[..insert], marking, .. current[insert..]]);
            }
            return;
        }
        var additional = AdditionalLaneCount(approach);
        if (additional == 0 && NextLanePlan(approach, delta) is { } layout)
            LanePlanChanged?.Invoke(approach, layout);
        else if (additional == 0 && CanStepMajorLaneCount(approach, delta))
            MajorLaneCountChanged?.Invoke(delta > 0);
        else
        {
            var current = LaneMarkings(approach).Length;
            var basic = ApproachLanes(approach, LanePlanOf?.Invoke(approach) ?? LanePlan.Shared).Length;
            AdditionalLanesChanged?.Invoke(approach, current + delta - basic);
        }
    }

    internal bool CanChangeLaneCount(Approach approach, int delta) =>
        stopped() && approach != missing() && (delta > 0
            ? LaneMarkings(approach).Length < UnsignalizedInput.MaxApproachLanes
            : CustomLaneMarkingsOf?.Invoke(approach) is not null ? LaneMarkings(approach).Length > 1
                : AdditionalLaneCount(approach) > 0 || NextLanePlan(approach, delta).HasValue || CanStepMajorLaneCount(approach, delta));

    private int AdditionalLaneCount(Approach approach) => stopped() ? AdditionalLanesOf?.Invoke(approach) ?? 0 : 0;

    private LanePlan? NextLanePlan(Approach approach, int delta)
    {
        if (!stopped() || approach == missing()) return null;
        var current = LanePlanOf?.Invoke(approach) ?? LanePlan.Shared;
        var count = ApproachLanes(approach, current).Length + delta;
        foreach (var option in Enum.GetValues<LanePlan>())
            if (ApproachLanes(approach, option).Length == count) return option;
        return null;
    }

    private bool CanStepMajorLaneCount(Approach approach, int delta)
    {
        var nextTwoLaneMajor = delta > 0;
        if (!stopped() || approach == missing() || !UnsignalizedAnalysis.IsMajor(approach, axis()) ||
            nextTwoLaneMajor == (TwoLaneMajor?.Invoke() == true)) return false;
        var layout = LanePlanOf?.Invoke(approach) ?? LanePlan.Shared;
        return ApproachLanes(approach, layout, nextTwoLaneMajor).Length == ApproachLanes(approach, layout).Length + delta;
    }

    protected override void DrawIntersection(PaintEventArgs e) { } // The child sketch draws the plan.

    protected override void OnInvalidated(InvalidateEventArgs e)
    {
        base.OnInvalidated(e);
        if (sketch is not { } drawing) return;
        if (drawing.DisplayedMajorAxis is not null)
        {
            drawing.Caption = stopped() ? "중앙 화살표 클릭 · 주도로 변경 / 우클릭 · 접근로 삭제"
                : AnalyzedMajorAxis?.Invoke() is not null ? "중앙 화살표 · 판정된 주도로 / 우클릭 · 접근로 삭제"
                : "분석 실행 후 주도로 표시 / 우클릭 · 접근로 삭제";
        }
        drawing.Invalidate();
    }

    internal static string ApproachLabel(Approach approach) => SignalDrawingMap.DirectionLabel(Legs[approach]);

    private static Approach Of(SignalDirection direction) => Legs.Single(pair => pair.Value == direction).Key;

    private static SignalTurn DrawingTurn(Turn turn) => turn switch
    {
        Turn.Left => SignalTurn.Left, Turn.Right => SignalTurn.Right, _ => SignalTurn.Through,
    };

    private Dictionary<SignalDirection, SignalTurn[]> Geometry()
    {
        var result = new Dictionary<SignalDirection, SignalTurn[]>();
        foreach (var approach in Enum.GetValues<Approach>())
        {
            if (approach == missing()) continue;
            result[Legs[approach]] = LaneMarkings(approach);
        }
        return result;
    }

    internal SignalTurn[] LaneMarkings(Approach approach, LanePlan? layout = null)
    {
        if (stopped() && layout is null && CustomLaneMarkingsOf?.Invoke(approach) is { } custom)
            return (SignalTurn[])custom.Clone();
        var markings = ApproachLanes(approach, layout ?? LanePlanOf?.Invoke(approach) ?? LanePlan.Shared);
        var additional = Math.Min(AdditionalLaneCount(approach), UnsignalizedInput.MaxApproachLanes - markings.Length);
        if (additional == 0) return markings;
        var position = Array.FindIndex(markings, marking => marking.HasFlag(SignalTurn.Through));
        var marking = position < 0 ? markings[0] : SignalTurn.Through;
        position = Math.Max(0, position);
        return [.. markings[..position], .. Enumerable.Repeat(marking, additional), .. markings[position..]];
    }

    private SignalTurn[] ApproachLanes(Approach approach, LanePlan layout, bool? twoLaneMajor = null)
    {
        var major = UnsignalizedAnalysis.IsMajor(approach, axis());
        var twoThrough = twoLaneMajor ?? (TwoLaneMajor?.Invoke() == true);
        var lanes = Lanes(layout, major && twoThrough, major && MajorRightTurnLane?.Invoke() == true);
        return AvailableLanes(lanes, AllowedMarkings(approach));
    }

    internal SignalTurn AllowedMarkings(Approach approach)
    {
        var allowed = SignalTurn.None;
        foreach (var (turn, flag) in new[] { (Turn.Left, SignalTurn.Left), (Turn.Through, SignalTurn.Through), (Turn.Right, SignalTurn.Right) })
            if (UnsignalizedInput.Exit(approach, turn) != missing()) allowed |= flag;
        return allowed;
    }

    private static SignalTurn[] AvailableLanes(SignalTurn[] lanes, SignalTurn allowed)
    {
        var kept = lanes.Select(lane => lane & allowed).Where(lane => lane != SignalTurn.None).ToArray();
        return kept.Length > 0 ? kept : [allowed];
    }

    // Lanes from the left of the direction of travel.
    internal static SignalTurn[] Lanes(LanePlan plan, bool twoThrough, bool rightTurnLane)
    {
        const SignalTurn L = SignalTurn.Left, T = SignalTurn.Through, R = SignalTurn.Right;
        SignalTurn[] lanes = (plan, twoThrough) switch
        {
            (LanePlan.LeftExclusive, false) => [L, T | R],
            (LanePlan.LeftExclusive, true) => [L, T, T | R],
            (LanePlan.RightExclusive, false) => [L | T, R],
            (LanePlan.RightExclusive, true) => [L | T, T, R],
            (LanePlan.AllExclusive, false) => [L, T, R],
            (LanePlan.AllExclusive, true) => [L, T, T, R],
            (_, true) => [L | T, T | R],
            _ => [L | T | R],
        };
        if (rightTurnLane && lanes[^1] != R) lanes = [.. lanes[..^1], lanes[^1] & ~R, R];
        return lanes.Where(lane => lane != SignalTurn.None).ToArray();
    }
}
