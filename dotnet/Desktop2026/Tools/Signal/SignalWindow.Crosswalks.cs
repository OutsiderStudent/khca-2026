using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Crosswalks (user request 2026-12-01): a length per approach leg, entered in the approach tab or from the plan, drawn on
// the plan, and used for the estimated right-turn pedestrian green while ‘우회전 보행녹색’ is not checked as a special input.
internal sealed partial class SignalWindow
{
    internal static Func<string, string?>? CrosswalkAnswer { get; set; }
    private bool loadingFile;
    private CrosswalkControls? cardinalCrosswalkSwitch;

    private bool CanEditSignalField(string label, double crosswalkMetres) => SpecialAllows(label) ||
        crosswalkMetres <= 0 && label is "우회전 보행녹색 시작 (초)" or "우회전 보행녹색 지속시간 (초)" or
            "우회전 운영" or "우회전 통행 방법";

    private static bool CrosswalkEnabled(DataGridViewCell cell) =>
        cell.Tag is bool || double.TryParse(Convert.ToString(cell.Value, CultureInfo.CurrentCulture), out var length) && length > 0;

    private sealed class RightOperationCombo(string signalizedMode) : ComboBox
    {
        internal bool NoPedestrianSignal { get; set; }

        internal bool RejectUnavailableSelection(string current)
        {
            if (!NoPedestrianSignal || SelectedItem as string != signalizedMode) return false;
            SelectedItem = current;
            return true;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            base.OnDrawItem(e);
            if (!NoPedestrianSignal || e.Index < 0 || GetItemText(Items[e.Index]) != signalizedMode) return;
            using var fill = new SolidBrush(DesktopTheme.Surface);
            e.Graphics.FillRectangle(fill, e.Bounds);
            var bounds = Rectangle.FromLTRB(e.Bounds.Left + DesktopTheme.Px(this, 8), e.Bounds.Top,
                e.Bounds.Right - 2, e.Bounds.Bottom);
            TextRenderer.DrawText(e.Graphics, signalizedMode, Font, bounds, DesktopTheme.DisabledText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);
        }
    }

    private static bool NoPedestrianSignal(DataGridViewCell crossing, string pedestrianDuration) =>
        crossing.Tag is false || !CrosswalkEnabled(crossing) && pedestrianDuration is "" or "0";

    private sealed record CrosswalkControls(ToggleSwitch Present, ToggleSwitch Signal, Label Timing);

    private CrosswalkControls AddCrosswalkSwitch(FlowLayoutPanel fields, Func<DataGridViewCell?> selectedCell)
    {
        ToggleSwitch AddToggle(string label, string text)
        {
            var toggle = new ToggleSwitch { Text = text, AutoSize = true };
            fields.Controls.Add(new ReferenceField(label, toggle, 0)
            {
                Dock = DockStyle.None, MinimumSize = new Size(DesktopTheme.Px(fields, 196), 0), Margin = new Padding(0, 0, 12, 8),
            });
            toggle.AccessibleName = label;
            return toggle;
        }

        var present = AddToggle("횡단보도 유무", "있음");
        var signal = AddToggle("횡단보도 보행신호", "신호 있음");
        var timing = new Label { AutoSize = true };
        fields.Controls.Add(new ReferenceField("보행녹색", timing, 0)
        {
            Dock = DockStyle.None, MinimumSize = new Size(DesktopTheme.Px(fields, 196), 0), Margin = new Padding(0, 0, 12, 8),
        });
        present.CheckedChanged += (_, _) =>
        {
            if (selectedCell() is not { } cell) return;
            SetCrosswalk(cell, present.Checked ? true : null, present.Checked ? Cell(cell.OwningRow!, cell.ColumnIndex) : "");
        };
        signal.CheckedChanged += (_, _) =>
        {
            if (selectedCell() is not { } cell || !CrosswalkEnabled(cell)) return;
            SetCrosswalk(cell, signal.Checked, Cell(cell.OwningRow!, cell.ColumnIndex));
        };
        return new(present, signal, timing);
    }

    private void RefreshCrosswalk(CrosswalkControls controls, DataGridViewCell cell)
    {
        controls.Present.Checked = CrosswalkEnabled(cell);
        controls.Signal.Enabled = controls.Present.Checked;
        controls.Signal.Checked = controls.Present.Checked && cell.Tag is not false;
        var row = cell.OwningRow!;
        var cardinal = row.DataGridView == rightTraffic;
        var start = Cell(row, cardinal ? 3 : 7);
        var duration = Cell(row, cardinal ? 4 : 8);
        var clock = cardinal ? -1 : FiveClock(row);
        var direction = cardinal ? (SignalDirection?)row.Index : clock < 0 ? null : SignalFiveLegGeometry.DirectionAt(clock);
        var surveyed = UsesSurveyedPedestrianGreens || HasSurveyedCrosswalk(row);
        var source = surveyed ? "조사" : direction is { } road && SelectedPedestrianPhases(road, !cardinal).Length > 0
            ? "현시 지정·녹색 전체" : "자동 추정";
        controls.Timing.Text = !controls.Present.Checked && duration.Length == 0 || cell.Tag is false
            ? "보행녹색 차단 없음" : duration.Length == 0 ? "추정 불가" :
                $"{source} · {start}초 시작 · {duration}초 지속";
    }

    private void SetCrosswalk(DataGridViewCell cell, bool? signalized, string length)
    {
        var right = cell.OwningRow!;
        var cardinal = right.DataGridView == rightTraffic;
        var modeCell = right.Cells[cardinal ? RightModeColumn : FiveRightModeColumn];
        var normal = cardinal ? RedRight : FiveRedRight;
        var before = loading;
        loading = true;
        try
        {
            cell.Tag = signalized;
            cell.Value = length;
            var mode = modeCell.Value as string;
            if (signalized == true && mode == RedRightWithoutCrosswalk)
                modeCell.Value = normal;
            else if (signalized != true && mode == normal)
                modeCell.Value = RedRightWithoutCrosswalk;
            if (signalized != true)
            {
                right.Cells[cardinal ? 3 : 7].Tag = null;
                right.Cells[cardinal ? 3 : 7].Value = "";
                right.Cells[cardinal ? 4 : 8].Value = "";
                if (cardinal)
                {
                    var uTurn = uTurnTraffic.Rows[right.Index];
                    if (Cell(uTurn, UTurnModeColumn) is UTurnPedestrianGreen or UTurnBothGreens)
                        uTurn.Cells[UTurnModeColumn].Value = UTurnLeftGreen;
                    uTurn.Cells[4].Value = "";
                    uTurn.Cells[5].Value = "";
                }
            }
        }
        finally { loading = before; }
        Changed();
    }

    private void EditCrosswalk(SignalDirection direction)
    {
        if (fiveLegTemplate is not null) return;
        var cell = rightTraffic[CrosswalkColumn, (int)direction];
        EditCrosswalkLength(cell, SignalDrawingMap.DirectionLabel(direction));
    }

    private void EditCrosswalkLength(DataGridViewCell cell, string name)
    {
        var current = Convert.ToString(cell.Value, CultureInfo.CurrentCulture) ?? "";
        var answer = CrosswalkAnswer is { } automatic ? automatic(current) : CrosswalkDialog.Ask(this, name, current);
        if (answer is null) return;
        var text = answer.Trim();
        var length = 0.0;
        if (text.Length > 0 && (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out length) ||
            !double.IsFinite(length) || length is < 0 or > 200))
            throw new InvalidDataException("횡단보도 길이는 0~200 m로 입력하세요. 비우면 횡단보도가 없습니다.");
        SetCrosswalk(cell, length > 0 ? (cell.Tag as bool? ?? true) : null, length > 0 ? text : "");
        SetStatus(length == 0 ? $"{name} 횡단보도 지움" : $"{name} 횡단보도 {text} m");
    }

    // While ‘보행녹색 시작·지속시간’ is not checked: 7초 + 횡단보도 길이 / 보행속도 on the approach's own crosswalk, from
    // the first crossing through green in its red (SignalCrosswalk). Approaches whose crosswalk has no length keep their values.
    private void EstimateCrossingGreens(List<SignalStage> stages)
    {
        // A file or example keeps the pedestrian greens it was saved with.
        if (fiveLegTemplate is not null || loadingFile) return;
        if (specialChecks.GetValueOrDefault(Specials[0].Input)?.Checked != false) return;
        var speed = walkingSpeed.SelectedIndex > 0 ? WalkingSpeeds[walkingSpeed.SelectedIndex].Speed : (double?)null;
        foreach (var direction in Directions)
        {
            // The approach's own crosswalk (편람 표 8-10): right turns on red avoid its 보행녹색, U-turns on red use it.
            var length = RightLength(direction, CrosswalkColumn);
            if (length <= 0 || rightTraffic[CrosswalkColumn, (int)direction].Tag is false ||
                HasSurveyedCrosswalk(rightTraffic.Rows[(int)direction])) continue;
            var estimate = SignalCrosswalk.EstimatedGreen(stages, direction, length, speed, yieldingLeft: (stage, origin) =>
                LeftMode(origin) == PermissiveLeft || LeftMode(origin) == CombinedLeft && stage.For(origin).HasFlag(SignalTurn.Through));
            var start = estimate is { } green ? F(green.Start) : "";
            var duration = estimate is { } interval ? F(interval.Duration) : "";
            foreach (var (grid, startColumn, durationColumn) in new[] { (rightTraffic, 3, 4), (uTurnTraffic, 4, 5) })
            {
                var row = grid.Rows[(int)direction];
                if (Cell(row, startColumn) != start) row.Cells[startColumn].Value = start;
                if (Cell(row, durationColumn) != duration) row.Cells[durationColumn].Value = duration;
            }
        }
    }

    private sealed class CrosswalkDialog : ThemedDialog
    {
        private readonly TextBox length = new() { Width = 120 };
        private readonly Label explanation;

        private CrosswalkDialog(string approach, string current) : base("횡단보도 길이")
        {
            explanation = new Label
            {
                Text = $"{approach} 갈래를 가로지르는 횡단보도 길이 (m)\n" +
                    "비우면 횡단보도가 없습니다.\n" +
                    "조사한 보행신호가 없으면 보행녹색을 추정합니다.\n" +
                    "추정 보행녹색 = 7초 + 횡단보도 길이 / 보행속도",
                AutoSize = true, Margin = new Padding(0, 0, 0, 10),
            };
            Body.Controls.Add(explanation);
            length.Text = current;
            Body.Controls.Add(length);
            var ok = DialogButton("확인", DialogResult.OK, main: true);
            var cancel = DialogButton("취소", DialogResult.Cancel);
            Buttons.Controls.Add(cancel);
            Buttons.Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;
            Shown += (_, _) => { length.Focus(); length.SelectAll(); };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var width = DesktopTheme.Px(this, 460);
            explanation.MaximumSize = new Size(width - Body.Padding.Horizontal - Padding.Horizontal - DesktopTheme.Px(this, 8), 0);
            FitHeight(width);
        }

        internal static string? Ask(IWin32Window owner, string approach, string current)
        {
            using var dialog = new CrosswalkDialog(approach, current);
            DesktopTheme.Apply(dialog);
            return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.length.Text : null;
        }
    }

    // 5·6 legs: the road row of the leg drawn for a direction.
    private DataGridViewRow? FiveRoadRow(SignalDirection direction) => fiveRoads?.Rows.Cast<DataGridViewRow>()
        .FirstOrDefault(row => FiveClock(row) is var clock and >= 0 && SignalFiveLegGeometry.DirectionAt(clock) == direction);

    private double FiveCrosswalk(SignalDirection direction) => FiveRoadRow(direction) is { } row &&
        double.TryParse(Cell(row, FiveCrosswalkColumn), NumberStyles.Float, CultureInfo.CurrentCulture, out var length) &&
        double.IsFinite(length) && length > 0 ? length : 0;

    private bool HasFiveCrosswalk(SignalDirection direction) =>
        FiveRoadRow(direction) is { } row && CrosswalkEnabled(row.Cells[FiveCrosswalkColumn]);

    private void EditFiveCrosswalk(SignalDirection direction)
    {
        if (FiveRoadRow(direction) is not { } row) return;
        var name = Cell(row, 1).Length > 0 ? Cell(row, 1) : SignalDrawingMap.DirectionLabel(direction);
        EditCrosswalkLength(row.Cells[FiveCrosswalkColumn], name);
    }

    // 5·6 legs: each approach's own crosswalk, green from the first phase after its green in which another leg's through runs.
    private bool estimatingFive;

    private void EstimateFiveCrossingGreens()
    {
        if (fiveLegTemplate is null || loadingFile || estimatingFive) return;
        if (specialChecks.GetValueOrDefault(Specials[0].Input)?.Checked != false) return;
        SignalInput input;
        try { input = ReadFiveLegInput(); }
        catch (Exception error) when (error is InvalidDataException or FormatException or ArgumentException or InvalidOperationException) { return; }
        var speed = walkingSpeed.SelectedIndex > 0 ? WalkingSpeeds[walkingSpeed.SelectedIndex].Speed : (double?)null;
        estimatingFive = true;
        try
        {
            foreach (var approach in input.Approaches)
            {
                var direction = approach.Direction;
                if (approach.CrosswalkSignalized == false || approach.CrosswalkMetres <= 0 ||
                    FiveRoadRow(direction) is not { } row || HasSurveyedCrosswalk(row)) continue;
                var estimate = SignalCrosswalk.EstimatedGreen(input with { PedestrianWalkingSpeed = speed }, approach);
                var start = estimate is { } green ? F(green.Start) : "";
                var duration = estimate is { } interval ? F(interval.Duration) : "";
                if (Cell(row, 7) != start) row.Cells[7].Value = start;
                if (Cell(row, 8) != duration) row.Cells[8].Value = duration;
            }
        }
        finally { estimatingFive = false; }
    }
}
