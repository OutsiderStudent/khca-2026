using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Crosswalks (user request 2026-12-01): a length per approach leg, entered in the approach tab or from the plan, drawn on
// the plan, and used to estimate right-turn pedestrian green when no surveyed timing applies.
internal sealed partial class SignalWindow
{
    internal static Func<string, string?>? CrosswalkAnswer { get; set; }
    private bool loadingFile;
    private CrosswalkControls? cardinalCrosswalkSwitch;

    private static bool CrosswalkEnabled(DataGridViewCell cell) =>
        cell.Tag is bool || double.TryParse(Convert.ToString(cell.Value, CultureInfo.CurrentCulture), out var length) && length > 0;

    private const string AlwaysRightLabel = "상시 우회전";
    private const string NoRedRightLabel = "적신호시 우회전 금지";
    private static readonly object SavedNoPedestrianConflict = new();

    private static string LoadRightOperation(SignalInput input, SignalApproach approach, string normalMode)
    {
        if (approach.ProhibitRightOnRed) return NoRedRight;
        if (approach.DedicatedRightSignal)
            return input.Stages.Any(stage => stage.For(approach.Direction).HasFlag(SignalTurn.Right)) ? normalMode : DedicatedRight;
        return approach.RightTiming?.NoPedestrianConflict == true || SignalCrosswalk.HasNoPedestrianSignal(approach)
            ? RedRightWithoutCrosswalk : normalMode;
    }

    private static void LoadRightOperationOverride(DataGridViewCell mode, SignalApproach approach) =>
        mode.Tag = approach.RightTiming?.NoPedestrianConflict == true && !SignalCrosswalk.HasNoPedestrianSignal(approach)
            ? SavedNoPedestrianConflict : null;

    private void SetRightOperation(DataGridViewCell mode, string value)
    {
        mode.Tag = null;
        if (Equals(mode.Value, value)) Changed();
        else mode.Value = value;
    }

    private static DataGridViewCell RightOperationCell(DataGridViewRow road, bool five) =>
        road.Cells[five ? FiveRightModeColumn : RightModeColumn];

    private static bool IsRightOnRedProhibited(DataGridViewRow road, bool five) =>
        Equals(RightOperationCell(road, five).Value, NoRedRight);

    private void ToggleRightOnRed(DataGridViewRow road, bool five, string approach)
    {
        var prohibited = !IsRightOnRedProhibited(road, five);
        SetRightOperation(RightOperationCell(road, five), prohibited ? NoRedRight : five ? FiveRedRight : RedRight);
        SetStatus($"{approach} · {(prohibited ? NoRedRightLabel : AlwaysRightLabel)} (모든 현시에 적용)");
    }

    private static ToggleSwitch CreateRightRestrictionSwitch() => new()
    {
        Boxed = true, Text = NoRedRightLabel + " 설정", AccessibleName = NoRedRightLabel + " 설정",
        AutoSize = true, Margin = new Padding(8, 0, 0, 0),
    };

    internal static Color RightProhibitionInk => Theme.Tone(Color.FromArgb(0xA8, 0x28, 0x35));
    private static Color RightProhibitionFill => Theme.Tone(Color.FromArgb(0xFF, 0xE8, 0xEB));

    private static Label RightProhibitionLegend() => new()
    {
        Text = "⊘ " + NoRedRightLabel, AutoSize = true, ForeColor = RightProhibitionInk,
        BackColor = RightProhibitionFill, Margin = new Padding(4, 4, 0, 4), Padding = new Padding(8, 4, 8, 4),
    };

    internal static void DrawRightProhibition(Graphics graphics, PointF center, float diameter, Color ink)
    {
        using var pen = new Pen(ink, Math.Max(1.2f, diameter / 8));
        var radius = diameter / 2;
        graphics.DrawEllipse(pen, center.X - radius, center.Y - radius, diameter, diameter);
        var offset = radius * .7f;
        graphics.DrawLine(pen, center.X - offset, center.Y + offset, center.X + offset, center.Y - offset);
    }

    private IEnumerable<int> RightSignalPhases(DataGridViewRow road, bool five) =>
        (five ? fivePhases : phases).Rows.Cast<DataGridViewRow>()
            .Where(row => (five ? FiveExplicitPhaseTurns(row, road) : PhaseTurn(row, 5 + road.Index)).HasFlag(SignalTurn.Right))
            .Select(row => row.Index + 1);

    private bool UsesDedicatedRight(DataGridViewRow road, bool five) =>
        Cell(road, five ? FiveRightModeColumn : RightModeColumn) == DedicatedRight || RightSignalPhases(road, five).Any();

    private static bool UsesNoPedestrianConflict(DataGridViewRow road, bool five)
    {
        var crossing = road.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn];
        return Cell(road, five ? FiveRightModeColumn : RightModeColumn) == RedRightWithoutCrosswalk ||
            NoPedestrianSignal(crossing, Cell(road, five ? 8 : 4));
    }

    private string DescribeRightOperation(DataGridViewRow road, bool five)
    {
        var mode = road.Cells[five ? FiveRightModeColumn : RightModeColumn];
        var signalPhases = RightSignalPhases(road, five).ToArray();
        if (signalPhases.Length > 0)
        {
            var phasesText = string.Join("·", signalPhases.Select(number => $"{number}현시"));
            return $"우회전 전용신호({phasesText})" + (Equals(mode.Value, NoRedRight)
                ? " · 전용신호 우선 적용, 그 외 현시는 우회전 금지" : "");
        }
        if (Equals(mode.Value, DedicatedRight))
            return "파일에 저장된 ‘우회전 전용신호’ 설정 적용 중 · 현시에 ‘우’를 지정하세요.";
        if (Equals(mode.Value, NoRedRight)) return "직진 녹색 중 우회전 · 적신호시 우회전 금지";
        if (ReferenceEquals(mode.Tag, SavedNoPedestrianConflict))
            return "파일에 저장된 ‘보행 차단 없음’ 설정 적용 중";
        if (!UsesNoPedestrianConflict(road, five)) return "보행녹색 기준 적색 우회전";
        return (CrosswalkEnabled(road.Cells[five ? FiveCrosswalkColumn : CrosswalkColumn]) ? "보행신호 없음" : "횡단보도 없음") +
            " · 보행 차단 없이 적색 우회전";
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
                Dock = DockStyle.None, MinimumSize = new Size(DesktopTheme.Px(fields, 200), 0), Margin = new Padding(0, 0, 8, 8),
            });
            toggle.AccessibleName = label;
            return toggle;
        }

        var present = AddToggle("횡단보도 유무", "있음");
        var signal = AddToggle("횡단보도 보행신호", "신호 있음");
        var timing = new Label { AutoSize = true };
        fields.Controls.Add(new ReferenceField("보행녹색", timing, 0)
        {
            Dock = DockStyle.None, MinimumSize = new Size(DesktopTheme.Px(fields, 248), 0), Margin = new Padding(0, 0, 8, 8),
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
        var source = UsesSurveyedPedestrianGreens || HasSurveyedCrosswalk(row) ? "조사값" : "자동 추정";
        controls.Timing.Text = !controls.Present.Checked && duration.Length == 0 || cell.Tag is false
            ? "보행녹색 차단 없음" : duration.Length == 0 ? "추정 불가" :
                $"{source} · {Tenths(start)}초 시작 · {Tenths(duration)}초 지속";

        static string Tenths(string text) => double.TryParse(text, out var seconds) ? seconds.ToString("0.#") : text;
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
            if (signalized == true && mode == RedRightWithoutCrosswalk && !ReferenceEquals(modeCell.Tag, SavedNoPedestrianConflict))
            {
                modeCell.Tag = null;
                modeCell.Value = normal;
            }
            else if (signalized != true && mode == normal)
            {
                modeCell.Tag = true;
                modeCell.Value = RedRightWithoutCrosswalk;
            }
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
        if (UsesSurveyedPedestrianGreens) return;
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
            explanation = new SpacedLabel
            {
                Text = $"{approach} 갈래를 가로지르는 횡단보도 길이 (m)\n" +
                    "비우면 횡단보도가 없습니다.\n" +
                    "조사한 보행신호가 없으면 보행녹색을 추정합니다.\n" +
                    "추정 보행녹색 = 7초 + 횡단보도 길이 / 보행속도",
                AutoSize = true, Margin = new Padding(0, 0, 0, 16),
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
            var width = DesktopTheme.Px(this, 464);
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
        if (UsesSurveyedPedestrianGreens) return;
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
