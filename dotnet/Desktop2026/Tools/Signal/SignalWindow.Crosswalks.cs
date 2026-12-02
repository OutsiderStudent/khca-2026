using System.Globalization;
using Khcm.Edition2026;

namespace Khcm.Desktop;

// Crosswalks (user request 2026-12-01): a length per approach leg, entered in the approach tab or from the plan, drawn on
// the plan, and used for the estimated right-turn pedestrian green while ‘우회전 보행녹색’ is not checked as a special input.
internal sealed partial class SignalWindow
{
    internal static Func<string, string?>? CrosswalkAnswer { get; set; }
    private bool loadingFile;

    private void EditCrosswalk(SignalDirection direction)
    {
        if (fiveLegTemplate is not null) return;
        var cell = rightTraffic[CrosswalkColumn, (int)direction];
        var current = Convert.ToString(cell.Value, CultureInfo.CurrentCulture) ?? "";
        var name = SignalDrawingMap.DirectionLabel(direction);
        var answer = CrosswalkAnswer is { } automatic ? automatic(current) : CrosswalkDialog.Ask(this, name, current);
        if (answer is null) return;
        var text = answer.Trim();
        if (text.Length > 0 && (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var length) || length is < 0 or > 200))
            throw new InvalidDataException("횡단보도 길이는 0~200 m로 입력하세요. 비우면 횡단보도가 없습니다.");
        cell.Value = text == "0" ? "" : text;
        Changed();
        SetStatus(text.Length == 0 || text == "0" ? $"{name} 횡단보도 지움" : $"{name} 횡단보도 {text} m");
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
            if (SignalCrosswalk.EstimatedGreen(stages, direction, length, speed) is not { } green) continue;
            foreach (var (grid, startColumn, durationColumn) in new[] { (rightTraffic, 3, 4), (uTurnTraffic, 4, 5) })
            {
                var row = grid.Rows[(int)direction];
                if (Cell(row, startColumn) != F(green.Start)) row.Cells[startColumn].Value = F(green.Start);
                if (Cell(row, durationColumn) != F(green.Duration)) row.Cells[durationColumn].Value = F(green.Duration);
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
                Text = $"{approach} 갈래를 가로지르는 횡단보도 길이 (m)\n비우면 횡단보도가 없습니다. 보행신호 조사값이 없으면 이 접근로의 보행녹색(적색 우회전·유턴)을 7초 + 길이 / 보행속도로 정합니다.",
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
            // Wrap at the dialog's own width (a fixed 420 px wrapped mid-line at higher scaling, user report 2026-12-01).
            explanation.MaximumSize = new Size(Math.Max(DesktopTheme.Px(this, 240), Body.ClientSize.Width - Body.Padding.Horizontal - 4), 0);
            FitHeight(DesktopTheme.Px(this, 460));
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

    private void EditFiveCrosswalk(SignalDirection direction)
    {
        if (FiveRoadRow(direction) is not { } row) return;
        var cell = row.Cells[FiveCrosswalkColumn];
        var current = Convert.ToString(cell.Value, CultureInfo.CurrentCulture) ?? "";
        var name = Cell(row, 1).Length > 0 ? Cell(row, 1) : SignalDrawingMap.DirectionLabel(direction);
        var answer = CrosswalkAnswer is { } automatic ? automatic(current) : CrosswalkDialog.Ask(this, name, current);
        if (answer is null) return;
        var text = answer.Trim();
        if (text.Length > 0 && (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var length) || length is < 0 or > 200))
            throw new InvalidDataException("횡단보도 길이는 0~200 m로 입력하세요. 비우면 횡단보도가 없습니다.");
        cell.Value = text == "0" ? "" : text;
        fiveSketch.Invalidate();
        SetStatus(text.Length == 0 || text == "0" ? $"{name} 횡단보도 지움" : $"{name} 횡단보도 {text} m");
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
                if (FiveRoadRow(direction) is not { } row ||
                    SignalCrosswalk.EstimatedGreen(input.Stages, direction, approach.CrosswalkMetres, speed,
                        SignalCrosswalk.CrossingPredicate(input, direction),
                        useFirstRedFallback: input.FiveLegGeometry?.HasExplicitProtectedPlan != true) is not { } green)
                    continue;
                if (Cell(row, 7) != F(green.Start)) row.Cells[7].Value = F(green.Start);
                if (Cell(row, 8) != F(green.Duration)) row.Cells[8].Value = F(green.Duration);
            }
        }
        finally { estimatingFive = false; }
    }
}
