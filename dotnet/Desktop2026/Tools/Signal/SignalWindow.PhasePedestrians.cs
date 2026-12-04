using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private bool UsesSurveyedPedestrianGreens => specialChecks.GetValueOrDefault(Specials[0].Input)?.Checked == true;

    private (int Start, int Duration) PedestrianColumns(DataGridViewRow row) =>
        row.DataGridView == rightTraffic ? (3, 4) : (7, 8);

    private const string PhaseSelectedCrosswalk = "PhaseCrossings";
    private bool HasSurveyedCrosswalk(DataGridViewRow row) =>
        row.Cells[PedestrianColumns(row).Start].Tag is true or PhaseSelectedCrosswalk;

    private SignalCrosswalkTiming? ReadSurveyedCrosswalk(DataGridViewRow row)
    {
        var (start, duration) = PedestrianColumns(row);
        if (row.Cells[start].Tag is not true) return null;
        return new(Value(row, start), Value(row, duration));
    }

    private void LoadSurveyedCrosswalk(DataGridViewRow row, SignalCrosswalkTiming? timing)
    {
        var (start, duration) = PedestrianColumns(row);
        row.Cells[start].Tag = timing is null ? null : true;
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

    private void RefreshSelectedPedestrianTimes(bool five)
    {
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
            if (selected.Length == 0 && row.Cells[start].Tag is not PhaseSelectedCrosswalk) continue;
            var first = selected.FirstOrDefault();
            if (!five && selected.Length > 1)
            {
                var lastThrough = phases.Rows.Cast<DataGridViewRow>()
                    .LastOrDefault(phase => PhaseTurn(phase, 5 + (int)direction).HasFlag(SignalTurn.Through));
                if (lastThrough is not null) first = selected.FirstOrDefault(index => index > lastThrough.Index, first);
            }
            row.Cells[start].Tag = selected.Length > 0 ? PhaseSelectedCrosswalk : null;
            var begin = selected.Length > 0 ? F(windows[first].Start) : "";
            var span = selected.Length > 0 ? F(selected.Sum(index => windows[index].Green)) : "";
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
            if (!active.ContainsKey(direction)) continue;
            var crossing = row.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
            if (crossing.Tag is false) continue;
            var timing = CurrentCrosswalkTiming(row);
            if (!CrosswalkEnabled(crossing) && timing is null) continue;

            // A card shows the complete interval under the phase in which it starts.
            var index = timing is { Start: var start } && start < cycle ? Array.FindLastIndex(windows, phase => phase.Start <= start) : 0;
            var name = five ? SignalDrawingMap.LegDirectionLabel(clock) : SignalDrawingMap.DirectionLabel(direction);
            var selected = SelectedPedestrianPhases(direction, five);
            if (selected.Length > 0)
            {
                var summary = string.Join(", ", selected.Select(phase => phase + 1));
                foreach (var phase in selected)
                    entries.Add(new(phase, name, "현시 지정", $"{name} 보행녹색 {summary}현시",
                        () => EditPhasePedestrianGreen(row, name, direction, five)));
                continue;
            }
            var source = timing is null ? "미설정" : UsesSurveyedPedestrianGreens || HasSurveyedCrosswalk(row) ? "조사" : "자동";
            var text = timing is null ? source : $"{timing.Start:0.##} · {timing.Duration:0.##} {source}";
            var description = timing is null ? $"{name} 보행녹색 미설정" :
                $"{name} 보행녹색 {source}, 주기 시작 후 {F(timing.Start)}초에 시작, {F(timing.Duration)}초 지속";
            entries.Add(new(index, name, text, description, () => EditPhasePedestrianGreen(row, name, direction, five)));
        }
        return entries;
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
        if (!CrosswalkEnabled(crossing) || crossing.Tag is false) return false;
        var selected = SelectedPedestrianPhases(direction, five);
        if (selected.Length > 0) return selected.Contains(index);
        if (CurrentCrosswalkTiming(row) is not { } timing || timing.Start >= windows[^1].End) return false;
        var (start, green, _) = windows[index];
        var end = timing.Start + timing.Duration;
        return timing.Start < start + green && end > start || end - windows[^1].End > start;
    }

    private void DrawPhaseCardDiagram(Graphics graphics, RectangleF box, int index, bool five,
        Action<Graphics, RectangleF> drawVehicles)
    {
        var windows = PhaseWindows(five);
        var radius = Math.Min(box.Width, box.Height) / 2 - 3;
        var directions = (five ? FiveSketchGeometry() : Geometry()).Keys
            .Where(direction => IsPedestrianGreen(direction, five, index, windows)).ToArray();
        if (directions.Length == 0 || radius < 4)
        {
            drawVehicles(graphics, box);
            return;
        }

        // Keep the vehicle arrowheads inside the outer band reserved for crossing arrows.
        var margin = radius * .32f + 2;
        drawVehicles(graphics, RectangleF.Inflate(box, -margin, -margin));
        var center = new PointF(box.X + box.Width / 2, box.Y + box.Height / 2);
        var ink = DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideInk : SystemColors.Highlight;
        var stroke = Math.Max(1.6f, radius * .075f);
        using var shaft = new Pen(ink, stroke) { DashPattern = [2.2f, 1.45f] };
        using var head = new Pen(ink, stroke) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
        foreach (var direction in directions)
        {
            var outward = SignalDrawingMap.Outward(five ? FiveSketchClock(direction) : SignalDrawingMap.CardinalClock(direction));
            var tangent = new PointF(-outward.Y, outward.X);
            PointF Across(float lateral, float depth = 0) => new(
                center.X + outward.X * (radius * .88f + depth) + tangent.X * lateral,
                center.Y + outward.Y * (radius * .88f + depth) + tangent.Y * lateral);
            var reach = radius * .40f;
            var tip = radius * .12f;
            var lineStart = Across(-reach + tip / 2);
            var lineEnd = Across(reach - tip / 2);
            PointF[] firstHead = [Across(-reach + tip, -tip), Across(-reach), Across(-reach + tip, tip)];
            PointF[] secondHead = [Across(reach - tip, -tip), Across(reach), Across(reach - tip, tip)];
            graphics.DrawLine(shaft, lineStart, lineEnd);
            graphics.DrawLines(head, firstHead);
            graphics.DrawLines(head, secondHead);
        }
    }

    private void EditPhasePedestrianGreen(DataGridViewRow row, string name, SignalDirection direction, bool five)
    {
        var windows = PhaseWindows(five);
        if (windows.Length == 0) return;
        using var dialog = new PhasePedestrianDialog(name, CurrentCrosswalkTiming(row), windows[^1].End,
            windows.Select(phase => phase.Green).ToArray(), SelectedPedestrianPhases(direction, five),
            !UsesSurveyedPedestrianGreens && HasSurveyedCrosswalk(row));
        var answer = dialog.ShowDialog(this);
        if (answer is not (DialogResult.OK or DialogResult.Retry)) return;
        SetPedestrianPhases(direction, five, dialog.SelectedPhases);
        SetPhasePedestrianGreen(row, dialog.Timing);
    }

    private void SetPhasePedestrianGreen(DataGridViewRow row, SignalCrosswalkTiming? timing)
    {
        var before = loading;
        loading = true;
        try
        {
            var (start, duration) = PedestrianColumns(row);
            row.Cells[start].Value = "";
            row.Cells[duration].Value = "";
            LoadSurveyedCrosswalk(row, timing);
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

    private sealed class PhasePedestrianDialog : ThemedDialog
    {
        private const int DialogWidth = 340;
        private readonly TextBox start = new(), duration = new();
        private readonly Label validation = new() { AutoSize = true };
        internal int[] SelectedPhases { get; private set; } = [];
        internal SignalCrosswalkTiming? Timing { get; private set; }

        internal PhasePedestrianDialog(string name, SignalCrosswalkTiming? current, double cycle,
            IReadOnlyList<double> greenTimes, IReadOnlyList<int> selected, bool canReset)
            : base($"{name} 횡단보도 보행녹색")
        {
            Body.Controls.Add(new Label { AutoSize = true, Text = "보행 가능한 현시 · 각 현시의 녹색 전체 적용" });
            var phases = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top };
            var checks = greenTimes.Select((green, index) => new CheckBox
            {
                AutoSize = true, Text = $"{index + 1}현시 ({F(green)}초)", Checked = selected.Contains(index),
            }).ToArray();
            foreach (var check in checks) phases.Controls.Add(check);
            Body.Controls.Add(phases);
            var applyPhases = DialogButton("선택 현시 적용", DialogResult.None);
            applyPhases.AutoSize = true;
            Body.Controls.Add(applyPhases);
            applyPhases.Enabled = checks.Any(check => check.Checked);
            applyPhases.Click += (_, _) =>
            {
                SelectedPhases = Enumerable.Range(0, checks.Length).Where(index => checks[index].Checked).ToArray();
                DialogResult = DialogResult.OK;
            };
            Body.Controls.Add(new Label { AutoSize = true, Text = $"주기 {F(cycle)}초 · 시작은 1현시 시작 기준" });
            start.Text = current is null ? "" : F(current.Start);
            duration.Text = current is null ? "" : F(current.Duration);
            Body.Controls.Add(new ReferenceField("보행녹색 시작 (초)", start, 0));
            Body.Controls.Add(new ReferenceField("보행녹색 지속시간 (초)", duration, 0));
            Body.Controls.Add(validation);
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
