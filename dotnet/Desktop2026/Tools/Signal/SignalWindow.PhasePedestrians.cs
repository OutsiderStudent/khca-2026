using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private bool UsesSurveyedPedestrianGreens => specialChecks.GetValueOrDefault(Specials[0].Input)?.Checked == true;

    private (int Start, int Duration) PedestrianColumns(DataGridViewRow row) =>
        row.DataGridView == rightTraffic ? (3, 4) : (7, 8);

    private bool HasSurveyedCrosswalk(DataGridViewRow row) => row.Cells[PedestrianColumns(row).Start].Tag is true;

    private SignalCrosswalkTiming? ReadSurveyedCrosswalk(DataGridViewRow row)
    {
        if (!HasSurveyedCrosswalk(row)) return null;
        var (start, duration) = PedestrianColumns(row);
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
            var source = timing is null ? "미설정" : UsesSurveyedPedestrianGreens || HasSurveyedCrosswalk(row) ? "조사" : "자동";
            var text = timing is null ? source : $"{timing.Start:0.##} · {timing.Duration:0.##} {source}";
            var description = timing is null ? $"{name} 보행녹색 미설정" :
                $"{name} 보행녹색 {source}, 주기 시작 후 {F(timing.Start)}초에 시작, {F(timing.Duration)}초 지속";
            entries.Add(new(index, name, text, description, () => EditPhasePedestrianGreen(row, name, timing, cycle)));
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
        if (!CrosswalkEnabled(crossing) || crossing.Tag is false ||
            CurrentCrosswalkTiming(row) is not { } timing || timing.Start >= windows[^1].End) return false;
        var (start, green, _) = windows[index];
        var end = timing.Start + timing.Duration;
        return timing.Start < start + green && end > start || end - windows[^1].End > start;
    }

    private void DrawPhasePedestrians(Graphics graphics, RectangleF box, int index, bool five)
    {
        var windows = PhaseWindows(five);
        if (index < 0 || index >= windows.Length) return;
        var radius = Math.Min(box.Width, box.Height) / 2 - 3;
        if (radius < 4) return;
        var center = new PointF(box.X + box.Width / 2, box.Y + box.Height / 2);
        var directions = (five ? FiveSketchGeometry() : Geometry()).Keys;
        var ink = DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideInk : SystemColors.Highlight;
        var outline = DesktopTheme.CustomColors ? SignalPlanSketch.PedestrianGuideOutline : SystemColors.WindowText;
        var stroke = Math.Max(1.5f, radius * .065f);
        using var shaft = Dashed(ink, stroke);
        using var shaftOutline = Dashed(outline, stroke + 1.4f);
        using var head = Head(ink, stroke);
        using var headOutline = Head(outline, shaftOutline.Width);
        foreach (var direction in directions)
        {
            if (!IsPedestrianGreen(direction, five, index, windows)) continue;
            var outward = SignalDrawingMap.Outward(five ? FiveSketchClock(direction) : SignalDrawingMap.CardinalClock(direction));
            var tangent = new PointF(-outward.Y, outward.X);
            PointF Across(float lateral, float depth = 0) => new(
                center.X + outward.X * (radius * .69f + depth) + tangent.X * lateral,
                center.Y + outward.Y * (radius * .69f + depth) + tangent.Y * lateral);
            var reach = radius * .40f;
            var tip = radius * .14f;
            var lineStart = Across(-reach + tip / 2);
            var lineEnd = Across(reach - tip / 2);
            PointF[] firstHead = [Across(-reach + tip, -tip), Across(-reach), Across(-reach + tip, tip)];
            PointF[] secondHead = [Across(reach - tip, -tip), Across(reach), Across(reach - tip, tip)];
            graphics.DrawLine(shaftOutline, lineStart, lineEnd);
            graphics.DrawLines(headOutline, firstHead);
            graphics.DrawLines(headOutline, secondHead);
            graphics.DrawLine(shaft, lineStart, lineEnd);
            graphics.DrawLines(head, firstHead);
            graphics.DrawLines(head, secondHead);
        }

        Pen Dashed(Color color, float width) => new(color, width) { DashPattern = [2.2f * stroke / width, 1.45f * stroke / width] };
        static Pen Head(Color color, float width) => new(color, width) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
    }

    private void EditPhasePedestrianGreen(DataGridViewRow row, string name, SignalCrosswalkTiming? current, double cycle)
    {
        using var dialog = new PhasePedestrianDialog(name, current, cycle,
            !UsesSurveyedPedestrianGreens && HasSurveyedCrosswalk(row));
        var answer = dialog.ShowDialog(this);
        if (answer is not (DialogResult.OK or DialogResult.Retry)) return;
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
        private readonly TextBox start = new(), duration = new();
        private readonly Label validation = new() { AutoSize = true };
        internal SignalCrosswalkTiming? Timing { get; private set; }

        internal PhasePedestrianDialog(string name, SignalCrosswalkTiming? current, double cycle, bool canReset)
            : base($"{name} 횡단보도 보행녹색")
        {
            Body.Controls.Add(new Label { AutoSize = true, Text = $"주기 {F(cycle)}초 · 시작은 1현시 시작부터의 경과 시간" });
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
            AcceptButton = save;
            CancelButton = cancel;
            save.Click += (_, _) =>
            {
                if (!double.TryParse(start.Text, out var seconds) || !(seconds >= 0 && seconds < cycle) ||
                    !double.TryParse(duration.Text, out var span) || !(span > 0 && span < cycle))
                {
                    validation.Text = "시작은 0 이상, 지속시간은 0보다 크게 입력하세요. 두 값 모두 주기보다 작아야 합니다.";
                    FitHeight(DesktopTheme.Px(this, 520));
                    return;
                }
                Timing = new(seconds, span);
                DialogResult = DialogResult.OK;
            };
            Shown += (_, _) => { start.Focus(); start.SelectAll(); };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitHeight(DesktopTheme.Px(this, 520));
        }
    }
}
