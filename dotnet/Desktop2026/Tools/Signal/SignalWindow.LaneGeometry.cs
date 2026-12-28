using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private Control BuildLanes()
    {
        Column(lanes, "진행 방향", true);
        Column(lanes, "차로", true);
        ComboColumn(lanes, "노면 방향", LaneChoices);
        Column(lanes, "폭 (m)");
        Column(lanes, "초기대기행렬 (승용차)");
        Column(lanes, "직진 초기대기 (선택)");
        lanes.Columns[ThroughQueueColumn].HeaderCell.ToolTipText =
            "직·우 공용차로의 초기대기 합계에 포함된 직진 승용차환산 대수입니다. 미조사는 공란, 조사값이 0이면 0을 입력하세요.";
        addDirection.SelectedIndex = 0;
        // Plan on the left, the approach tabs on the right (user request 2026-11-30), in a narrow window as well
        // (user request 2026-12-01: no longer one above the other).
        return ApproachView(sketch, BuildLaneDirections());
    }

    private static Control ApproachView(SignalPlanSketch plan, Control directions)
    {
        var view = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, Padding = new Padding(16) };
        var removeNote = WrappedNote("삭제할 접근로를 도면에서 오른쪽 클릭한 뒤 ‘접근로 삭제’를 선택하세요.");
        removeNote.Dock = DockStyle.Bottom;
        view.Panel1.Controls.Add(plan);
        view.Panel1.Controls.Add(removeNote);
        view.Panel2.Controls.Add(directions);
        void Arrange()
        {
            var distance = (int)(view.Width * (view.Width < DesktopTheme.Px(view, 900) ? .42 : .46));
            if (distance > view.Panel1MinSize && view.Width - distance > view.Panel2MinSize && view.SplitterDistance != distance)
                view.SplitterDistance = distance;
        }
        view.SizeChanged += (_, _) => Arrange();
        return view;
    }

    private void RefreshLaneStrip()
    {
        var direction = LaneTabDirection ?? lanes.CurrentRow?.Tag as SignalDirection? ??
            lanes.Rows.Cast<DataGridViewRow>().Select(row => row.Tag).OfType<SignalDirection>().Select(value => (SignalDirection?)value).FirstOrDefault();
        var rows = lanes.Rows.Cast<DataGridViewRow>().Where(row => direction.HasValue && Equals(row.Tag, direction.Value)).ToArray();
        laneStrip.SetLanes(rows.Select(row => Turn(row, 2)).ToArray(), Array.IndexOf(rows, lanes.CurrentRow),
            direction.HasValue ? SignalDrawingMap.DirectionLabel(direction.Value) : "",
            rows, 4, 3, -1);
        laneStrip.Visible = rows.Length > 0;
        laneCountEditor?.SetCount(rows.Length, minimum: 0, available: direction.HasValue);
    }

    // A lane of the road strip: its marking picker (after the click, the strip is redrawn).
    private void OpenStripLane(int index)
    {
        if (LaneTabDirection is not { } direction || !lanes.EndEdit()) return;
        var rows = lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray();
        if (index >= rows.Length) return;
        FocusLane(rows[index]);
        BeginInvoke(() => EditLaneMarkings(direction, index, batch: false));
    }

    private void AddLane()
    {
        var direction = (SignalDirection)addDirection.SelectedIndex;
        if (lanes.Rows.Cast<DataGridViewRow>().Count(r => Equals(r.Tag, direction)) >= 8) return;
        loading = true;
        int index;
        try { index = AddLane(direction, new()); }
        finally { loading = false; }
        var added = lanes.Rows[index];
        lanes.CurrentCell = added.Cells[2];
        Changed();
        FocusLane(added);
    }

    private int AddLane(SignalDirection direction, SignalLane lane)
    {
        var index = lanes.Rows.Add(SignalDrawingMap.DirectionLabel(direction), "", SignalAnalysis.TurnName(lane.Turns), F(lane.Width), lane.Queue,
            lane.ThroughQueue is double throughQueue ? F(throughQueue) : "");
        lanes.Rows[index].Tag = direction;
        return index;
    }

    // "+ SEB" on a four-leg plan: the same intersection with a diagonal leg as a 5-leg plan. The four legs keep
    // their names, lanes (as the 5-leg lane choices: 좌, 직, 우, 직·우) and volumes; the phases become one
    // phase per approach, which is what the 5-leg analysis supports.
    // Removes every lane of an approach (plan right-click menu). An intersection keeps at least three legs.
    private void RemoveApproach(SignalDirection direction)
    {
        if (fiveLegTemplate is not null || !lanes.EndEdit() || !volumeMatrix.EndEdit()) return;
        var legs = Geometry();
        if (!legs.ContainsKey(direction)) return;
        var name = SignalDrawingMap.DirectionLabel(direction);
        if (legs.Count <= 3)
        {
            AppMessage.Show(this, "교차로는 접근로가 3개 이상이어야 합니다. 다른 접근로를 먼저 추가하세요.", "접근로 삭제",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var lost = CardinalVolumeRestrictions(legs.Keys.Where(other => other != direction).ToHashSet(), direction)
            .Append(UTurnVolumeRestriction(direction)).Where(item => item.Description is not null).ToArray();
        var details = lost.Length == 0 ? "" : $"\n\n삭제로 영향을 받는 다음 교통량을 0으로 바꿉니다.\n{string.Join(", ", lost.Select(item => item.Description))}";
        if (AppMessage.Show(this, $"{name} 접근로의 차로 {legs[direction].Length}개를 모두 지웁니다. 이 접근로의 교통량과 현시 이동은 계산에서 빠집니다.{details}",
                "접근로 삭제", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        var clock = SignalDrawingMap.CardinalClock(direction);
        using var departure = sketch.CaptureDepartingApproach(clock);
        loading = true;
        try
        {
            lanes.CurrentCell = null;
            emptyLegs.Remove(direction);
            foreach (var row in lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray())
                lanes.Rows.Remove(row);
            foreach (var item in lost) item.Clear();
        }
        finally { loading = false; }
        Changed();
        sketch.DisplayApproachChange(clock, added: false, departure);
        SetStatus($"{name} 접근로 삭제 · {legs.Count - 1}지 교차로");
    }

    private void AddDiagonalLeg(int clock)
    {
        if (fiveLegTemplate is not null || !lanes.EndEdit()) return;
        // The four legs of the plan, with or without lanes (user request 2026-12-01: empty legs may stay empty).
        var legs = Geometry().Keys.ToArray();
        if (legs.Length != 4 || !volumeMatrix.EndEdit()) return;
        var current = ReadInput();
        if (!ConfirmUTurnVolumeClear(legs.Select(UTurnVolumeRestriction))) return;
        current = current with { Approaches = current.Approaches.Select(approach => approach with { UTurn = new() }).ToArray() };
        var label = SignalPlanSketch.DiagonalLabel(clock);
        // No confirmation (user request 2026-12-01: legs are switched on and off on the plan like any other edit). The
        // 4-leg input is kept, so removing the leg again restores its phases (RemoveFiveLegApproach).
        fourLegBeforeDiagonal = current;
        var clocks = legs.Select(SignalDrawingMap.CardinalClock).Append(clock).Order().ToArray();
        var plan = SignalFiveLegGeometry.NewSingleApproachPlan(clocks);
        static SignalTurn FiveLegTurn(SignalTurn turns) =>
            turns is SignalTurn.None or SignalTurn.Left or SignalTurn.Through or SignalTurn.Right or (SignalTurn.Through | SignalTurn.Right) ? turns :
            turns.HasFlag(SignalTurn.Through) ? turns.HasFlag(SignalTurn.Right) ? SignalTurn.Through | SignalTurn.Right : SignalTurn.Through :
            turns.HasFlag(SignalTurn.Left) ? SignalTurn.Left : turns.HasFlag(SignalTurn.Right) ? SignalTurn.Right : SignalTurn.None;
        var approaches = plan.Approaches.Select(approach =>
            current.Approaches.FirstOrDefault(old => old.Direction == approach.Direction) is { } old
                ? approach with
                {
                    Name = string.IsNullOrWhiteSpace(old.Name) ? SignalDrawingMap.DirectionLabel(old.Direction) : old.Name,
                    Lanes = old.Lanes.Count == 0 ? approach.Lanes : old.Lanes.Select(lane =>
                        new SignalLane(FiveLegTurn(lane.Turns), lane.Width, lane.Queue)).ToArray(),
                    Left = old.Left, Through = old.Through, Right = old.Right, Phf = old.Phf, Grade = old.Grade,
                    LeftRadius = old.LeftRadius, OpposingLanes = old.OpposingLanes, AutomaticOpposingLanes = old.AutomaticOpposingLanes,
                    CrosswalkMetres = old.CrosswalkMetres, CrosswalkSignalized = old.CrosswalkSignalized,
                    RightTiming = old.RightTiming,
                    SurveyedCrosswalkTiming = old.SurveyedCrosswalkTiming,
                    GreenArrival = old.GreenArrival, UpstreamSaturation = old.UpstreamSaturation,
                }
                // Legs without lanes and the new leg: one lane without a marking (user decision 2026-12-01).
                : approach with
                {
                    Name = legs.Contains(approach.Direction) ? SignalDrawingMap.DirectionLabel(approach.Direction) : label,
                    AutomaticOpposingLanes = true,
                    RightTiming = null,
                    Lanes = [new SignalLane(SignalTurn.None)],
                }).ToArray();
        var haveGreen = current.Stages.Any(stage => stage.Green > 0);
        var stages = plan.Stages.Select(stage =>
        {
            var direction = stage.Permissions[0].Direction;
            var existing = current.Stages.Where(old => old.Permissions.Count == 1 && old.For(direction).HasFlag(SignalTurn.Through)).ToArray();
            return stage with { Green = haveGreen ? stage.Green : 0,
                Yellow = existing.Length == 1 ? existing[0].Yellow : SignalStage.DefaultYellowSeconds };
        }).ToArray();
        var converted = current with { Approaches = approaches, Stages = stages, FiveLegGeometry = plan.FiveLegGeometry };
        LoadTopology(converted, clock, added: true);
        untouchedDiagonal = DiagonalDraft();
        Changed();
        SetStatus($"{label} 접근로 추가 · 5지 교차로는 편람 5·6지 절차(접근로별 단독현시)로 분석합니다. 현시를 확인하세요. " +
            "이 접근로를 삭제하면 4지 현시로 돌아갑니다.");
    }

    // Marking picker for one lane, or for every lane of the approach in turn (LaneMarkingDialog).
    private void EditLaneMarkings(SignalDirection direction, int start, bool batch)
    {
        using var dialog = CreateLaneMarkingDialog(direction, start, batch);
        if (dialog is null) return;
        dialog.ShowDialog(this);
    }

    private LaneMarkingDialog? CreateLaneMarkingDialog(SignalDirection direction, int start, bool batch)
    {
        if (fiveLegTemplate is not null || !lanes.EndEdit()) return null;
        DataGridViewRow[] Rows() => lanes.Rows.Cast<DataGridViewRow>().Where(row => Equals(row.Tag, direction)).ToArray();
        var count = Rows().Length;
        if (count == 0) return null;
        SignalTurn Current(int lane)
        {
            var rows = Rows();
            var rank = lane < rows.Length ? Array.IndexOf(LaneChoices, Cell(rows[lane], 2)) : -1;
            return rank >= 0 ? LaneMarkings[rank] : SignalTurn.None;
        }
        void Apply(int lane, SignalTurn turns)
        {
            var rows = Rows();
            if (lane >= rows.Length) return;
            rows[lane].Cells[2].Value = SignalAnalysis.TurnName(turns);
            FocusLane(rows[lane]);
            SetStatus($"{SignalDrawingMap.DirectionLabel(direction)} {lane + 1}차로 노면표시: {(turns == SignalTurn.None ? "미지정" : SignalAnalysis.TurnName(turns))}");
        }
        return new LaneMarkingDialog(SignalDrawingMap.DirectionLabel(direction), count, start, batch, AllowedMarkings(direction), Current, Apply,
            canApply: (lane, turns) => Rows().ElementAtOrDefault(lane) is { } row && ConfirmLastUTurnLaneChange(row, turns));
    }

    // Markings whose movements have somewhere to go (user request 2026-11-30): on a 3-leg intersection an approach
    // without an opposite leg has no through markings, one without a leg on its left no left-turn markings.
    // U-turns always have a way back.
    private SignalTurn[] AllowedMarkings(SignalDirection direction)
    {
        var legs = Geometry().Keys.ToHashSet();
        // Leg of an approach = where its traffic comes from; the leg reached by each movement of `direction`.
        var (left, through, right) = direction switch
        {
            SignalDirection.Northbound => (SignalDirection.Eastbound, SignalDirection.Southbound, SignalDirection.Westbound),
            SignalDirection.Southbound => (SignalDirection.Westbound, SignalDirection.Northbound, SignalDirection.Eastbound),
            SignalDirection.Eastbound => (SignalDirection.Southbound, SignalDirection.Westbound, SignalDirection.Northbound),
            _ => (SignalDirection.Northbound, SignalDirection.Eastbound, SignalDirection.Southbound),
        };
        // With fewer than three legs nothing is filtered: the plan is still being drawn.
        if (legs.Count < 3) return LaneMarkings;
        return LaneMarkings.Where(turns =>
            (!turns.HasFlag(SignalTurn.Left) || legs.Contains(left)) &&
            (!turns.HasFlag(SignalTurn.Through) || legs.Contains(through)) &&
            (!turns.HasFlag(SignalTurn.Right) || legs.Contains(right))).ToArray();
    }

    private bool RemoveLane()
    {
        if (lanes.CurrentRow is not { } row || !ConfirmLastUTurnLaneChange(row, SignalTurn.None)) return false;
        lanes.Rows.Remove(row);
        Changed();
        return true;
    }

    private Dictionary<SignalDirection, SignalTurn[]> Geometry()
    {
        var geometry = lanes.Rows.Cast<DataGridViewRow>()
            .Where(r => r.Tag is SignalDirection).GroupBy(r => (SignalDirection)r.Tag!)
            .ToDictionary(g => g.Key, g => g.Select(r => Turn(r, 2)).ToArray());
        foreach (var direction in emptyLegs) geometry.TryAdd(direction, []);
        return geometry;
    }

    private double StorageForSketch(SignalDirection direction)
    {
        if (UsesDedicatedRight(direction)) return 0;
        var row = rightTraffic.Rows[(int)direction];
        double DrawLength(int column) => double.TryParse(Cell(row, column), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var length) && double.IsFinite(length) ? length : 0;
        return Math.Max(DrawLength(5), DrawLength(RightIslandColumn));
    }

    private double RightLength(SignalDirection direction, int column) =>
        double.TryParse(Cell(rightTraffic.Rows[(int)direction], column), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.CurrentCulture, out var length) && double.IsFinite(length) && length > 0 ? length : 0;

    private bool ChannelizedForSketch(SignalDirection direction) =>
        Cell(rightTraffic.Rows[(int)direction], RightChannelizedColumn) == Channelized;

    // The visible field edits the applicable length. Keep legacy drawing-only lengths out of operational analysis.
    private DataGridViewCell RightAuxiliaryLengthCell(SignalDirection direction) =>
        rightTraffic[!UsesDedicatedRight(direction) &&
            Geometry().GetValueOrDefault(direction)?.Contains(SignalTurn.Through | SignalTurn.Right) == true
                ? 5 : DecelerationDrawingColumn, (int)direction];

    private double DecelerationForSketch(SignalDirection direction)
    {
        var row = rightTraffic.Rows[(int)direction];
        return Cell(row, 5).Length > 0 && RightAuxiliaryLengthCell(direction).ColumnIndex == 5
            ? RightLength(direction, 5)
            : RightLength(direction, DecelerationDrawingColumn);
    }

    // Saved only when it differs from what a file without it implies (no acceleration lane, channelised
    // exactly when there is an island wait space), so existing projects save byte for byte as before.
    private SignalApproachDrawing? DrawingFor(SignalDirection direction)
    {
        var channelized = ChannelizedForSketch(direction);
        var acceleration = RightLength(direction, ExitAccelerationColumn);
        var implied = RightLength(direction, RightIslandColumn) > 0;
        var deceleration = RightLength(direction, DecelerationDrawingColumn);
        return channelized == implied && acceleration == 0 && deceleration == 0 ? null : new SignalApproachDrawing(channelized, acceleration, deceleration);
    }

    private double CrosswalkForSketch(SignalDirection direction) => RightLength(direction, CrosswalkColumn);

    private void ConfigureSketch(SignalPlanSketch plan, bool editCrosswalk = true)
    {
        plan.Crosswalk = CrosswalkForSketch;
        plan.HasCrosswalk = direction => CrosswalkEnabled(rightTraffic[CrosswalkColumn, (int)direction]);
        if (editCrosswalk) plan.CrosswalkEditRequested += direction => Guard(() => EditCrosswalk(direction));
        plan.Channelized = ChannelizedForSketch;
        plan.Deceleration = DecelerationForSketch;
        plan.OppositeExitLaneOverride = direction => ManualOpposingLanes(traffic.Rows[(int)direction], 9);
    }

    private static int? ManualOpposingLanes(DataGridViewRow row, int column) =>
        double.TryParse(Cell(row, column), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) &&
        value is >= 1 and <= 8 && value == Math.Truncate(value) ? (int)value : null;

    private static int ReadOpposingLanes(DataGridViewRow row, int column, SignalPlanSketch sketch, SignalDirection direction, int fallback)
    {
        if (Cell(row, column).Length == 0) return sketch.OppositeExitLaneCount(direction) ?? fallback;
        var manual = Whole(row, column);
        if (manual is < 1 or > 8) throw new InvalidDataException("대향진출로 차로 수를 1~8로 입력하거나 비워 두세요.");
        return manual;
    }

    private double UTurnAuxiliaryForSketch(SignalDirection direction)
    {
        var row = uTurnTraffic.Rows[(int)direction];
        return Cell(row, UTurnModeColumn) == UTurnBothGreens &&
            double.TryParse(Cell(row, UTurnAuxColumn), out var length) && double.IsFinite(length) ? length : 0;
    }
}
