using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private bool UsesSurveyedPedestrianGreens => usesSurveyedPedestrianGreens;

    private (int Start, int Duration) PedestrianColumns(DataGridViewRow row) =>
        row.DataGridView == rightTraffic ? (3, 4) : (7, 8);

    private const string PhaseSelectedCrosswalk = "PhaseCrossings", UnassignedCrosswalk = "UnassignedPhaseCrossings";
    private bool HasSurveyedCrosswalk(DataGridViewRow row) =>
        row.Cells[PedestrianColumns(row).Start].Tag is true or PhaseSelectedCrosswalk or UnassignedCrosswalk;

    private bool PedestrianPhasesAreUnassigned(DataGridViewRow row) =>
        row.Cells[PedestrianColumns(row).Start].Tag is UnassignedCrosswalk;

    private SignalCrosswalkTiming? ReadSurveyedCrosswalk(DataGridViewRow row)
    {
        var (start, duration) = PedestrianColumns(row);
        if (row.Cells[start].Tag is not true) return null;
        return new(Value(row, start), Value(row, duration));
    }

    private void LoadSurveyedCrosswalk(DataGridViewRow row, SignalCrosswalkTiming? timing, bool unassigned = false)
    {
        var (start, duration) = PedestrianColumns(row);
        row.Cells[start].Tag = unassigned ? UnassignedCrosswalk : timing is null ? null : (object)true;
        if (unassigned)
        {
            row.Cells[start].Value = row.Cells[duration].Value = "";
            return;
        }
        if (timing is null) return;
        row.Cells[start].Value = F(timing.Start);
        row.Cells[duration].Value = F(timing.Duration);
    }

    private SignalCrosswalkTiming? CurrentCrosswalkTiming(DataGridViewRow row)
    {
        var (start, duration) = PedestrianColumns(row);
        if (Read(row, start, duration) is { } timing) return timing;
        return row.DataGridView == rightTraffic ? Read(uTurnTraffic.Rows[row.Index], 4, 5) : null;

        static SignalCrosswalkTiming? Read(DataGridViewRow source, int startColumn, int durationColumn) =>
            TryTime(source, startColumn, out var begin) && begin >= 0 &&
            TryTime(source, durationColumn, out var seconds) && seconds > 0 ? new(begin, seconds) : null;
    }

    private (double Start, double Green, double End)[] PhaseWindows(bool five)
    {
        var grid = five ? fivePhases : phases;
        if (grid is null) return [];
        var firstColumn = five ? 2 : 1;
        var windows = new (double Start, double Green, double End)[grid.Rows.Count];
        var elapsed = 0d;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (!TryTime(row, firstColumn, out var green) || green <= 0 ||
                !TryTime(row, firstColumn + 1, out var yellow) || yellow < 0 ||
                !TryTime(row, firstColumn + 2, out var allRed) || allRed < 0) return [];
            var end = elapsed + green + yellow + allRed;
            if (!double.IsFinite(end)) return [];
            windows[row.Index] = (elapsed, green, end);
            elapsed = end;
        }
        return windows;
    }

    private static IReadOnlyList<SignalDirection>? ReadPhaseCrossings(DataGridViewRow row, bool five) =>
        (five && row.Tag is ValueTuple<int, SignalStage> phase ? phase.Item2 : row.Tag as SignalStage)?.PedestrianCrossings;

    private int[] SelectedPedestrianPhases(SignalDirection direction, bool five) =>
        (five ? fivePhases : phases).Rows.Cast<DataGridViewRow>()
        .Where(row => ReadPhaseCrossings(row, five)?.Contains(direction) == true).Select(row => row.Index).ToArray();

    private sealed record PedestrianExtensionConflict(SignalDirection Direction, string Label, int ThroughPhase,
        int PedestrianPhase, double GreenEnd, double Start, double Yellow, double Extension, double Overlap)
    {
        private string Through => $"{ThroughPhase + 1}현시";
        private string Pedestrian => $"{PedestrianPhase + 1}현시";
        internal string Inline => $"{Through} 황색이 {Yellow:0.##}초여서 {Label} 진입 연장 {Extension:0.##}초와 " +
            $"{Pedestrian}의 보행녹색이 {Overlap:0.##}초 겹칩니다. {Through}에 황색({SignalStage.DefaultYellowSeconds:0.#}초 권장)을 입력하세요.";
        internal string Analysis => $"{Label} 직진({Through})이 {GreenEnd:0.##}초에 끝나고 진입 연장 {Extension:0.##}초가 이어집니다. " +
            $"{Label} 보행녹색({Pedestrian})이 {Start:0.##}초에 시작해 {Overlap:0.##}초 겹칩니다.\n" +
            $"{KoreanParticle.Direction("‘현시 시간·이동’ 탭")} 이동해 {Through}에 황색을 입력하거나 기본 정보의 진입신호 연장시간을 확인하세요.";
    }

    private IEnumerable<PedestrianExtensionConflict> PedestrianExtensionConflicts(bool five)
    {
        var windows = PhaseWindows(five);
        if (windows.Length == 0 || !double.TryParse(extension.Text, out var extensionSeconds) ||
            !double.IsFinite(extensionSeconds) || extensionSeconds <= 0) yield break;
        var grid = five ? fivePhases : phases;
        foreach (DataGridViewRow sidewalk in (five ? fiveRoads : rightTraffic).Rows)
        {
            var clock = five ? FiveClock(sidewalk) : -1;
            if (five && clock < 0) continue;
            var direction = five ? SignalFiveLegGeometry.DirectionAt(clock) : (SignalDirection)sidewalk.Index;
            var crossing = sidewalk.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
            if (!CrosswalkEnabled(crossing) || crossing.Tag is false || IsSurveyedPedestrianTiming(sidewalk)) continue;
            var label = five ? SignalDrawingMap.LegDirectionLabel(clock) : SignalDrawingMap.DirectionLabel(direction);
            foreach (var next in SelectedPedestrianPhases(direction, five))
            {
                var previous = (next + windows.Length - 1) % windows.Length;
                var before = grid.Rows[previous];
                var through = five ? FivePhaseTurns(before, sidewalk) : PhaseTurn(before, 5 + (int)direction);
                if (!through.HasFlag(SignalTurn.Through) || !TryTime(before, five ? 3 : 2, out var yellow)) continue;
                var greenEnd = windows[previous].Start + windows[previous].Green;
                var overlap = Math.Min(windows[next].Green, extensionSeconds - (windows[previous].End - greenEnd));
                if (overlap <= 1e-8) continue;
                yield return new(direction, label, previous, next, greenEnd, windows[next].Start, yellow, extensionSeconds, overlap);
            }
        }
    }

    private string PhasePedestrianWarning(bool five) => string.Join("\n", PedestrianExtensionConflicts(five).Select(conflict => conflict.Inline));

    private PedestrianExtensionConflict? PhasePedestrianAnalysisError(string message)
    {
        if (!message.Contains("보행녹색은 직진 현시의 황색 종료 뒤부터", StringComparison.Ordinal) &&
            !message.Contains("보행녹색이 직진 녹색 또는 황색과 겹칩니다", StringComparison.Ordinal)) return null;
        return PedestrianExtensionConflicts(fiveLegTemplate is not null).FirstOrDefault(conflict =>
            message.StartsWith($"{SignalAnalysis.DirectionName(conflict.Direction)} 우회전", StringComparison.Ordinal));
    }

    private void GoToPedestrianConflict(PedestrianExtensionConflict conflict) =>
        FocusPedestrianCard(conflict.Direction, conflict.PedestrianPhase);

    private void FocusPedestrianCard(SignalDirection direction, int? preferredPhase = null)
    {
        tabs.SelectedTab = phasePage;
        var five = fiveLegTemplate is not null;
        var name = five ? SignalDrawingMap.LegDirectionLabel(FiveSketchClock(direction)) : SignalDrawingMap.DirectionLabel(direction);
        var index = preferredPhase ?? PhasePedestrianGreens(five)
            .FirstOrDefault(entry => entry.Direction == name || entry.Direction.StartsWith(name + " ", StringComparison.Ordinal))?.Phase ?? 0;
        if (five)
        {
            if (index >= fivePhases.Rows.Count) return;
            fivePhases.CurrentCell = fivePhases[3, index];
            fiveCards?.FocusPedestrian(index, name);
        }
        else
        {
            SelectPhase(index);
            phaseCards.FocusPedestrian(index, name);
        }
    }

    private void SetPedestrianPhases(SignalDirection direction, bool five, IReadOnlyList<int> selected)
    {
        foreach (DataGridViewRow row in (five ? fivePhases : phases).Rows)
        {
            var (number, stage) = five ? ((int, SignalStage))row.Tag! : (0, (SignalStage)row.Tag!);
            var crossings = (stage.PedestrianCrossings ?? []).Where(item => item != direction).ToList();
            if (selected.Contains(row.Index)) crossings.Add(direction);
            stage = stage with { PedestrianCrossings = crossings.Count > 0 ? crossings.ToArray() : null };
            row.Tag = five ? (number, stage) : (object)stage;
        }
    }

    private const string AssignedWithoutLengthHint =
        "횡단보도 길이를 입력하면 최소 보행시간(7초 + 길이/보행속도)으로 계산합니다.";

    private bool IsSurveyedPedestrianTiming(DataGridViewRow row)
    {
        var (start, duration) = PedestrianColumns(row);
        return row.Cells[start].Tag is true || UsesSurveyedPedestrianGreens &&
            row.Cells[start].Tag is not PhaseSelectedCrosswalk && TryTime(row, duration, out var seconds) && seconds > 0;
    }

    private string PedestrianTimingSource(DataGridViewRow row, bool five)
    {
        var crossing = row.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
        var (_, duration) = PedestrianColumns(row);
        if (IsSurveyedPedestrianTiming(row)) return "조사";
        if (NoPedestrianSignal(crossing, Cell(row, duration))) return "차단 없음";
        var clock = five ? FiveClock(row) : -1;
        if (five && clock < 0) return "추정 불가";
        var direction = five ? SignalFiveLegGeometry.DirectionAt(clock) : (SignalDirection)row.Index;
        if (SelectedPedestrianPhases(direction, five).Length > 0)
            return TryTime(row, crossing.ColumnIndex, out var metres) && metres > 0
                ? "현시 지정·최소 보행시간" : "현시 지정·녹색 전체";
        return CurrentCrosswalkTiming(row) is null ? "추정 불가" : "자동 추정";
    }

    private void RefreshSelectedPedestrianTimes(bool five)
    {
        if (loadingFile) return;
        var windows = PhaseWindows(five);
        if (windows.Length == 0) return;
        foreach (DataGridViewRow row in (five ? fiveRoads : rightTraffic).Rows)
        {
            var clock = five ? FiveClock(row) : -1;
            if (five && clock < 0) continue;
            var direction = five ? SignalFiveLegGeometry.DirectionAt(clock) : (SignalDirection)row.Index;
            var crossing = row.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
            var selected = CrosswalkEnabled(crossing) && crossing.Tag is not false ? SelectedPedestrianPhases(direction, five) : [];
            var (start, duration) = PedestrianColumns(row);
            if (IsSurveyedPedestrianTiming(row) || selected.Length == 0 && row.Cells[start].Tag is not PhaseSelectedCrosswalk) continue;
            var length = TryTime(row, crossing.ColumnIndex, out var metres) ? metres : 0;
            var speed = walkingSpeed.SelectedIndex > 0 ? WalkingSpeeds[walkingSpeed.SelectedIndex].Speed : (double?)null;
            var first = selected.FirstOrDefault();
            if (length <= 0 && !five && selected.Length > 1)
            {
                var lastThrough = phases.Rows.Cast<DataGridViewRow>()
                    .LastOrDefault(phase => PhaseTurn(phase, 5 + (int)direction).HasFlag(SignalTurn.Through));
                if (lastThrough is not null) first = selected.FirstOrDefault(index => index > lastThrough.Index, first);
            }
            row.Cells[start].Tag = selected.Length > 0 ? PhaseSelectedCrosswalk : UnassignedCrosswalk;
            var begin = selected.Length > 0 ? F(windows[first].Start) : "";
            var span = selected.Length > 0
                ? F(SignalCrosswalk.AssignedGreenDuration(selected.Sum(index => windows[index].Green), length, speed)) : "";
            if (Cell(row, start) != begin) row.Cells[start].Value = begin;
            if (Cell(row, duration) != span) row.Cells[duration].Value = span;
            if (!five)
            {
                uTurnTraffic[4, row.Index].Value = begin;
                uTurnTraffic[5, row.Index].Value = span;
            }
        }
    }

    private IReadOnlyList<PhaseCardStrip.PedestrianGreen> PhasePedestrianGreens(bool five)
    {
        var windows = PhaseWindows(five);
        if (windows.Length == 0) return [];
        var cycle = windows[^1].End;
        var rows = (five ? fiveRoads : rightTraffic).Rows.Cast<DataGridViewRow>();
        var active = five ? FiveSketchGeometry() : Geometry();
        var entries = new List<PhaseCardStrip.PedestrianGreen>();
        foreach (var row in rows)
        {
            var clock = five ? FiveClock(row) : -1;
            if (five && clock < 0) continue;
            var direction = five ? SignalFiveLegGeometry.DirectionAt(clock) : (SignalDirection)row.Index;
            if (!active.TryGetValue(direction, out var markings)) continue;
            var timing = CurrentCrosswalkTiming(row);

            // A card shows the complete interval under the phase in which it starts.
            var index = timing is { Start: var start } && start < cycle ? Math.Max(0, Array.FindLastIndex(windows, phase => phase.Start <= start)) : 0;
            var name = five ? SignalDrawingMap.LegDirectionLabel(clock) : SignalDrawingMap.DirectionLabel(direction);
            var bearing = (int)Math.Round((five ? clock : SignalDrawingMap.CardinalClock(direction)) * 8d / 12d) % 8;
            string[] sides = ["북", "북동", "동", "남동", "남", "남서", "서", "북서"];
            var crossingName = $"{name} 횡단보도({sides[bearing]}측)";
            var source = PedestrianTimingSource(row, five);
            if (source == "차단 없음")
            {
                if (markings.Any(marking => (marking & (SignalTurn.Right | SignalTurn.UTurn)) != SignalTurn.None))
                    entries.Add(new(0, crossingName, source, $"{crossingName} 보행녹색 {source}",
                        () => EditPhasePedestrianGreen(row, name, direction, five)));
                continue;
            }
            var selected = SelectedPedestrianPhases(direction, five);
            if (source.StartsWith("현시 지정", StringComparison.Ordinal))
            {
                var summary = string.Join(", ", selected.Select(phase => phase + 1));
                var times = timing is null ? "" : $" · {F(timing.Start)}초 시작, {F(timing.Duration)}초 지속";
                var detail = $"{crossingName} 보행녹색 {summary}현시 · {source}{times}";
                if (source == "현시 지정·녹색 전체") detail += $" · {AssignedWithoutLengthHint}";
                foreach (var phase in selected)
                    entries.Add(new(phase, crossingName, timing is null ? source : $"{F(timing.Start)} · {F(timing.Duration)} " +
                        (source == "현시 지정·녹색 전체" ? "전체" : "최소"), detail,
                        () => EditPhasePedestrianGreen(row, name, direction, five)));
                continue;
            }
            var compactSource = source == "자동 추정" ? "자동" : source;
            var text = timing is null ? source : $"{timing.Start:0.##} · {timing.Duration:0.##} {compactSource}";
            var description = timing is null ? $"{crossingName} 보행녹색 {source}" :
                $"{crossingName} 보행녹색 {source}, 주기 시작 후 {F(timing.Start)}초에 시작, {F(timing.Duration)}초 지속";
            entries.Add(new(index, crossingName, text, description, () => EditPhasePedestrianGreen(row, name, direction, five)));
        }
        // Keep signaled crossings first when the card also lists approaches without pedestrian blocking.
        return entries.OrderBy(entry => entry.Text == "차단 없음").ToArray();
    }

    private bool IsPedestrianGreen(SignalDirection direction, bool five)
    {
        var index = five ? fivePhases.CurrentRow?.Index ?? -1 : SelectedPhase;
        return IsPedestrianGreen(direction, five, index, PhaseWindows(five));
    }

    private bool IsPedestrianGreen(SignalDirection direction, bool five, int index,
        (double Start, double Green, double End)[] windows)
    {
        if (index < 0 || index >= windows.Length) return false;
        var row = five ? FiveRoadRow(direction) : rightTraffic.Rows[(int)direction];
        if (row is null) return false;
        var crossing = row.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
        if (!CrosswalkEnabled(crossing) || crossing.Tag is false || PedestrianPhasesAreUnassigned(row)) return false;
        var selected = SelectedPedestrianPhases(direction, five);
        if (selected.Length > 0) return selected.Contains(index);
        if (CurrentCrosswalkTiming(row) is not { } timing || timing.Start >= windows[^1].End) return false;
        var (start, green, _) = windows[index];
        var end = timing.Start + timing.Duration;
        return timing.Start < start + green && end > start || end - windows[^1].End > start;
    }

    private sealed record PhasePedestrianEdge(SignalDirection Direction, DataGridViewRow Row, PointF Center, PointF Tangent, float Reach)
    {
        internal PointF At(float lateral, float depth = 0) => new(
            Center.X + Tangent.X * lateral + Tangent.Y * depth,
            Center.Y + Tangent.Y * lateral - Tangent.X * depth);

        internal float Distance(Point point)
        {
            var x = point.X - Center.X;
            var y = point.Y - Center.Y;
            var lateral = Math.Abs(x * Tangent.X + y * Tangent.Y);
            var depth = x * Tangent.Y - y * Tangent.X;
            var pastEnd = Math.Max(0, lateral - Reach);
            return MathF.Sqrt(pastEnd * pastEnd + depth * depth);
        }
    }

    private IEnumerable<PhasePedestrianEdge> PhasePedestrianEdges(RectangleF box, bool five)
    {
        var radius = Math.Min(box.Width, box.Height) / 2 - 3;
        if (radius < 4) yield break;
        var center = new PointF(box.X + box.Width / 2, box.Y + box.Height / 2);
        var arms = (five ? FiveSketchGeometry() : Geometry()).Keys.Select(direction =>
            (Direction: direction, Outward: SignalDrawingMap.Outward(five ? FiveSketchClock(direction) : SignalDrawingMap.CardinalClock(direction))))
            .ToArray();
        foreach (var (direction, outward) in arms)
        {
            var row = five ? FiveRoadRow(direction) : rightTraffic.Rows[(int)direction];
            if (row is null) continue;
            var cell = row.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
            if (!CrosswalkEnabled(cell) || cell.Tag is false) continue;
            var nearest = arms.Where(arm => arm.Direction != direction)
                .Select(arm => outward.X * arm.Outward.X + outward.Y * arm.Outward.Y).DefaultIfEmpty(0).Max();
            var reach = radius * Math.Min(.60f, .74f * MathF.Sqrt((1 - nearest) / (1 + Math.Max(nearest, -.95f))));
            // Snap once for both painting and mouse hit testing. A subpixel hairline
            // can otherwise blend into the card on both adjacent pixel rows.
            var crossing = Point.Round(new PointF(center.X + outward.X * radius * .88f, center.Y + outward.Y * radius * .88f));
            yield return new(direction, row, crossing,
                new(-outward.Y, outward.X), reach);
        }
    }

    private Action? PhasePedestrianEdgeAt(int index, RectangleF box, Point position, bool five)
    {
        if (!box.Contains(position)) return null;
        var windows = PhaseWindows(five);
        if (index < 0 || index >= windows.Length) return null;
        var edge = PhasePedestrianEdges(box, five).OrderBy(item => item.Distance(position)).FirstOrDefault();
        if (edge is null || edge.Distance(position) > DesktopTheme.Px(this, 5)) return null; // grid-exempt: 도면·아이콘 내부 선 및 선택 영역
        return () =>
        {
            var selected = Enumerable.Range(0, windows.Length)
                .Where(phase => IsPedestrianGreen(edge.Direction, five, phase, windows)).ToList();
            if (!selected.Remove(index)) selected.Add(index);
            SetPedestrianPhases(edge.Direction, five, selected);
            SetPhasePedestrianGreen(edge.Row, null, unassigned: selected.Count == 0);
        };
    }

    private void DrawPhaseCardDiagram(Graphics graphics, RectangleF box, int index, bool five,
        Action<Graphics, RectangleF> drawVehicles)
    {
        var edges = PhasePedestrianEdges(box, five).ToArray();
        if (edges.Length == 0)
        {
            drawVehicles(graphics, box);
            return;
        }
        var radius = Math.Min(box.Width, box.Height) / 2 - 3;
        var margin = radius * .32f + 2;
        drawVehicles(graphics, RectangleF.Inflate(box, -margin, -margin));
        var ink = DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideInk : SystemColors.Highlight;
        using var inactive = new Pen(DesktopTheme.CustomColors ? Color.FromArgb(0x46, 0x71, 0xAC) : SystemColors.WindowText,
            DesktopTheme.Px(this, 2)); // grid-exempt: 횡단보도 선 굵기
        var stroke = Math.Max(1.6f, radius * .075f);
        using var shaft = new Pen(ink, stroke) { DashPattern = [2.2f, 1.45f] };
        using var head = new Pen(ink, stroke) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
        var windows = PhaseWindows(five);
        foreach (var edge in edges)
        {
            var reach = edge.Reach;
            if (!IsPedestrianGreen(edge.Direction, five, index, windows))
            {
                graphics.DrawLine(inactive, edge.At(-reach), edge.At(reach));
                continue;
            }
            var tip = Math.Min(reach / 2, radius * .12f);
            // Start both dash sequences at the clickable midpoint at every scale.
            graphics.DrawLine(shaft, edge.Center, edge.At(-reach + tip / 2));
            graphics.DrawLine(shaft, edge.Center, edge.At(reach - tip / 2));
            graphics.DrawLines(head, new PointF[] { edge.At(-reach + tip, -tip), edge.At(-reach), edge.At(-reach + tip, tip) });
            graphics.DrawLines(head, new PointF[] { edge.At(reach - tip, -tip), edge.At(reach), edge.At(reach - tip, tip) });
        }
    }

    private void EditPhasePedestrianGreen(DataGridViewRow row, string name, SignalDirection direction, bool five)
    {
        var windows = PhaseWindows(five);
        if (windows.Length == 0) return;
        using var dialog = new PhasePedestrianDialog(name, CurrentCrosswalkTiming(row), windows[^1].End,
            windows.Select(phase => phase.Green).ToArray(), SelectedPedestrianPhases(direction, five),
            HasSurveyedCrosswalk(row) || IsSurveyedPedestrianTiming(row),
            !five && HasUTurnLane(direction) ? () => EditPhaseUTurn(direction) : null,
            RightSignalPhases(row, five).Any() ? () => EditPhaseRightSignalGreen(row, five) : null);
        var answer = dialog.ShowDialog(this);
        if (answer is not (DialogResult.OK or DialogResult.Retry)) return;
        SetPedestrianPhases(direction, five, dialog.SelectedPhases);
        SetPhasePedestrianGreen(row, dialog.Timing);
    }

    private void SetPhasePedestrianGreen(DataGridViewRow row, SignalCrosswalkTiming? timing, bool unassigned = false)
    {
        var before = loading;
        loading = true;
        try
        {
            var (start, duration) = PedestrianColumns(row);
            row.Cells[start].Value = "";
            row.Cells[duration].Value = "";
            LoadSurveyedCrosswalk(row, timing, unassigned);
            if (row.DataGridView == rightTraffic)
            {
                var uTurn = uTurnTraffic.Rows[row.Index];
                uTurn.Cells[4].Value = timing is null ? "" : F(timing.Start);
                uTurn.Cells[5].Value = timing is null ? "" : F(timing.Duration);
            }
        }
        finally { loading = before; }
        Changed();
    }

    private void EditPhaseUTurn(SignalDirection direction)
    {
        var row = uTurnTraffic.Rows[(int)direction];
        var mode = (DataGridViewComboBoxCell)row.Cells[UTurnModeColumn];
        using var dialog = new PhaseOperationDetailsDialog($"{Short(direction)} 유턴 보행녹색 및 허용 신호");
        var choice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Enabled = !mode.ReadOnly };
        choice.Items.AddRange(mode.Items.Cast<object>().ToArray());
        choice.SelectedItem = mode.Value;
        dialog.Add("유턴 허용 신호", choice);
        var start = dialog.AddTime("유턴 보행녹색 시작 (초)", Cell(row, 4));
        var span = dialog.AddTime("유턴 보행녹색 지속시간 (초)", Cell(row, 5));
        void Refresh()
        {
            start.Enabled = span.Enabled = choice.SelectedItem is UTurnPedestrianGreen or UTurnBothGreens;
        }
        choice.SelectedIndexChanged += (_, _) => Refresh();
        Refresh();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var before = loading;
        loading = true;
        try
        {
            if (choice.SelectedItem is { } value) mode.Value = value;
            if (start.Enabled)
            {
                row.Cells[4].Value = start.Text.Trim();
                row.Cells[5].Value = span.Text.Trim();
            }
        }
        finally { loading = before; }
        Changed();
    }

    private void EditPhaseRightSignalGreen(DataGridViewRow row, bool five)
    {
        using var dialog = new PhaseOperationDetailsDialog(RightSignalGreenLabel);
        var column = five ? 12 : KhcsRightGreenColumn;
        var green = dialog.AddTime(RightSignalGreenLabel, Cell(row, column));
        if (dialog.ShowDialog(this) == DialogResult.OK && green.Enabled)
            row.Cells[column].Value = green.Text.Trim();
    }

    private sealed class PhaseOperationDetailsDialog : ThemedDialog
    {
        internal PhaseOperationDetailsDialog(string title) : base(title)
        {
            var apply = DialogButton("적용", DialogResult.OK, main: true);
            var cancel = DialogButton("취소", DialogResult.Cancel);
            Buttons.Controls.Add(cancel);
            Buttons.Controls.Add(apply);
            AcceptButton = apply;
            CancelButton = cancel;
        }

        internal void Add(string label, Control editor) => Body.Controls.Add(new ReferenceField(label, editor, Body.Controls.Count));

        internal TextBox AddTime(string label, string value)
        {
            var editor = new TextBox { Text = value };
            Add(label, editor);
            return editor;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitHeight(DesktopTheme.Px(this, 360));
        }
    }

    private sealed class PhasePedestrianDialog : ThemedDialog
    {
        private const int DialogWidth = 340;
        private readonly TextBox start = new(), duration = new();
        private readonly Label validation = new() { AutoSize = true };
        internal int[] SelectedPhases { get; private set; } = [];
        internal SignalCrosswalkTiming? Timing { get; private set; }

        internal PhasePedestrianDialog(string name, SignalCrosswalkTiming? current, double cycle,
            IReadOnlyList<double> greenTimes, IReadOnlyList<int> selected, bool canReset, Action? editUTurn, Action? editRight)
            : base($"{name} 횡단보도 보행녹색")
        {
            Body.Controls.Add(new Label
            {
                AutoSize = true, Margin = new Padding(0, 0, 0, 8), Text = "보행 가능한 현시 · 횡단보도 길이로 최소 보행시간 적용",
            });
            var phases = new TableLayoutPanel
            {
                ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 8),
            };
            var checks = greenTimes.Select((green, index) => new CheckBox
            {
                AutoSize = true, Text = $"{index + 1}현시 ({F(green)}초)", Checked = selected.Contains(index),
            }).ToArray();
            foreach (var check in checks) phases.Controls.Add(check);
            Body.Controls.Add(phases);
            var applyPhases = DialogButton("선택 현시 적용", DialogResult.None);
            applyPhases.AutoSize = true;
            applyPhases.Margin = new Padding(0, 0, 0, 16);
            Body.Controls.Add(applyPhases);
            applyPhases.Enabled = checks.Any(check => check.Checked);
            applyPhases.Click += (_, _) =>
            {
                SelectedPhases = Enumerable.Range(0, checks.Length).Where(index => checks[index].Checked).ToArray();
                DialogResult = DialogResult.OK;
            };
            Body.Controls.Add(new Label
            {
                AutoSize = true, Margin = new Padding(0, 0, 0, 8), Text = $"주기 {F(cycle)}초 · 시작은 1현시 시작 기준",
            });
            start.Text = current is null ? "" : F(current.Start);
            duration.Text = current is null ? "" : F(current.Duration);
            Body.Controls.Add(new ReferenceField("보행녹색 시작 (초)", start, 0));
            Body.Controls.Add(new ReferenceField("보행녹색 지속시간 (초)", duration, 0));
            Body.Controls.Add(validation);
            foreach (var (label, edit) in new (string, Action?)[]
                { ("유턴 보행녹색·허용 신호", editUTurn), ("우회전 전용신호 녹색", editRight) })
            {
                if (edit is null) continue;
                var button = DialogButton(label, DialogResult.None);
                button.AutoSize = true;
                button.Click += (_, _) => { edit(); DialogResult = DialogResult.Cancel; };
                Body.Controls.Add(button);
            }
            var cancel = DialogButton("취소", DialogResult.Cancel);
            var save = DialogButton("조사값 적용", DialogResult.None, main: true);
            Buttons.Controls.Add(cancel);
            Buttons.Controls.Add(save);
            if (canReset) LeftButtons.Controls.Add(DialogButton("자동 추정", DialogResult.Retry));
            AcceptButton = applyPhases.Enabled ? applyPhases : save;
            foreach (var check in checks)
                check.CheckedChanged += (_, _) =>
                {
                    applyPhases.Enabled = checks.Any(item => item.Checked);
                    AcceptButton = applyPhases.Enabled ? applyPhases : save;
                };
            start.Enter += (_, _) => AcceptButton = save;
            duration.Enter += (_, _) => AcceptButton = save;
            CancelButton = cancel;
            save.Click += (_, _) =>
            {
                if (!double.TryParse(start.Text, out var seconds) || !(seconds >= 0 && seconds < cycle) ||
                    !double.TryParse(duration.Text, out var span) || !(span > 0 && span < cycle))
                {
                    validation.Text = "시작은 0 이상, 지속시간은 0보다 크게 입력하세요. 두 값 모두 주기보다 작아야 합니다.";
                    FitHeight(DesktopTheme.Px(this, DialogWidth));
                    return;
                }
                Timing = new(seconds, span);
                DialogResult = DialogResult.OK;
            };
            Shown += (_, _) =>
            {
                if (selected.Count > 0) checks[selected[0]].Focus();
                else { start.Focus(); start.SelectAll(); }
            };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            validation.MaximumSize = new Size(DesktopTheme.Px(this, DialogWidth) -
                Padding.Horizontal - Body.Padding.Horizontal - validation.Margin.Horizontal, 0);
            FitHeight(DesktopTheme.Px(this, DialogWidth));
        }
    }
}
