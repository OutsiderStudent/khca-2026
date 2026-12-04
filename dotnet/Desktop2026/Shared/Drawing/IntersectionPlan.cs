using Khcm.Edition2026;

namespace Khcm.Desktop;

// 비신호교차로 plan in the KHCM 2013 drawing style, drawn by the signal plan (SignalPlanSketch) with this
// analysis's legs: lanes come from each approach's lane plan, the two-lane major road option and the major
// right-turn lane option; stop-controlled approaches get a stop line and "정지" on their name tag.
// Approach mapping: the 북측 approach (traffic from the north) is the 2026 Southbound leg at 12 o'clock, and so on.
internal sealed class IntersectionPlan : Control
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
    internal event Action<Approach>? LanePlanSelected;
    internal event Action<Approach?>? MissingApproachChanged;
    internal Func<Approach?>? ActiveApproach { get; set; }
    // Lane plan of an approach (UnsignalizedWindow.LaneLabels order) and the road options; null = 공용.
    internal Func<Approach, LanePlan>? LanePlanOf { get; set; }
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
            LegLabel = direction => SignalDrawingMap.DirectionLabel(direction) + (IsStop(Of(direction)) ? " · 정지" : ""),
            StopLine = direction => IsStop(Of(direction)),
            SelectedApproach = direction => ActiveApproach?.Invoke() == Of(direction),
        };
        sketch.ApproachSelected += direction => ApproachSelected?.Invoke(Of(direction));
        sketch.LaneSelected += (direction, _) =>
        {
            var approach = Of(direction);
            ApproachSelected?.Invoke(approach);
            LanePlanSelected?.Invoke(approach);
        };
        Controls.Add(sketch);
    }

    internal void EnableEditing()
    {
        sketch.Caption = "차로 클릭 · 차로 구성 / 접근로 우클릭 · 3지 전환";
        sketch.AccessibleName = "접근로 도면. 차로를 눌러 차로 구성을 선택하고 접근로를 오른쪽 버튼으로 눌러 3지로 전환합니다.";
        sketch.ApproachCanRemove = _ => missing() is null;
        sketch.ApproachRemoveLabel = name => $"{name.Split(' ')[0]} 접근로 숨기기 (3지)";
        sketch.ApproachRemoveRequested += direction => MissingApproachChanged?.Invoke(Of(direction));
        sketch.MissingApproachRestoreRequested += _ => MissingApproachChanged?.Invoke(null);
    }

    protected override void OnInvalidated(InvalidateEventArgs e)
    {
        base.OnInvalidated(e);
        sketch?.Invalidate();
    }

    internal static string ApproachLabel(Approach approach) => SignalDrawingMap.DirectionLabel(Legs[approach]);

    private static Approach Of(SignalDirection direction) => Legs.Single(pair => pair.Value == direction).Key;

    private bool IsStop(Approach approach) => stopped() && !UnsignalizedAnalysis.IsMajor(approach, axis());

    private Dictionary<SignalDirection, SignalTurn[]> Geometry()
    {
        var result = new Dictionary<SignalDirection, SignalTurn[]>();
        foreach (var approach in Enum.GetValues<Approach>())
        {
            if (approach == missing()) continue;
            var major = UnsignalizedAnalysis.IsMajor(approach, axis());
            var lanes = Lanes(LanePlanOf?.Invoke(approach) ?? LanePlan.Shared, major && TwoLaneMajor?.Invoke() == true,
                major && MajorRightTurnLane?.Invoke() == true);
            // Turns into the missing leg of a 3-leg intersection do not exist.
            var allowed = SignalTurn.None;
            foreach (var (turn, flag) in new[] { (Turn.Left, SignalTurn.Left), (Turn.Through, SignalTurn.Through), (Turn.Right, SignalTurn.Right) })
                if (UnsignalizedInput.Exit(approach, turn) != missing()) allowed |= flag;
            var kept = lanes.Select(lane => lane & allowed).Where(lane => lane != SignalTurn.None).ToArray();
            result[Legs[approach]] = kept.Length > 0 ? kept : [allowed];
        }
        return result;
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
