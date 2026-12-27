using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private TableLayoutPanel? cardinalPhaseLayout;
    private bool movementEditorBuilt;

    private Control BuildPhases()
    {
        Column(phases, "현시", true);
        Column(phases, "녹색 (초)");
        Column(phases, "황색 (초)");
        Column(phases, "전적색 (초)");
        Column(phases, "최소 녹색 (초)");
        foreach (var direction in Directions)
            ComboColumn(phases, SignalDrawingMap.DirectionLabel(direction), TurnChoices[..4]);
        var actions = Bar();
        // The cycle stands out (user request 2026-11-30).
        var cycleFont = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);
        cycle.Font = cycleFont;
        cycle.Disposed += (_, _) => cycleFont.Dispose();
        cycle.ForeColor = DesktopTheme.Accent;
        cycle.Margin = new Padding(4, 8, 16, 4);
        actions.Controls.Add(cycle);
        actions.Controls.Add(new Label
        {
            Text = "카드의 시간 칸에 바로 입력 · + 현시 추가 · 카드를 끌어 순서 변경 · 오른쪽 클릭이나 휴지통으로 삭제",
            AutoSize = true, Margin = new Padding(4, 16, 4, 4), ForeColor = DesktopTheme.Muted,
        });
        // The phase cards edit times and the selected phase's movement table edits permissions.
        // Keep the backing grid with the page for disposal, but out of the workspace's fill-docked scroll hosts.
        phases.Dock = DockStyle.None;
        phases.Visible = false;
        phasePage.Controls.Add(phases);
        var cards = BuildPhaseHeader();
        actions.WrapContents = true;
        var view = cardinalPhaseLayout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, Padding = new Padding(16) };
        view.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        view.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var timingSection = PhaseSection(DockStyle.Top);
        timingSection.Margin = new Padding(0, 0, 0, 16);
        cards.Dock = DockStyle.Top;
        timingSection.Controls.AddRange([actions, cards]);
        view.Controls.Add(timingSection, 0, 0);
        // The hidden grid above still owns the project state; the editing surface
        // is created on the first visit to the cardinal phase page.
        phasePage.VisibleChanged += (_, _) => EnsureCardinalMovementEditor();
        view.VisibleChanged += (_, _) => EnsureCardinalMovementEditor();
        phaseCards.HeaderHeightChanged += UpdatePhaseScrollHeight;
        // Scroll short windows rather than squeezing the phase cards or movement rows.
        phasePage.AutoScroll = true;
        phasePage.ClientSizeChanged += (_, _) => UpdatePhaseScrollHeight();
        UpdatePhaseScrollHeight();
        return view;
    }

    private void EnsureCardinalMovementEditor()
    {
        if (movementEditorBuilt || fiveLegTemplate is not null || !phasePage.Visible ||
            cardinalPhaseLayout is not { Visible: true } layout) return;
        movementEditorBuilt = true;
        var editor = PairMovementCard(BuildMovementPanel(), phaseSketch);
        DesktopTheme.Apply(editor);
        layout.Controls.Add(editor, 0, 1);
        RefreshMovementTable();
        UpdatePhaseScrollHeight();
    }

    private void UpdatePhaseScrollHeight()
    {
        var uTurnHeight = movementTable.RowCount > movementTable.ColumnCount ? 72 : 0;
        var minimum = DesktopTheme.Px(phasePage, 848 + DesktopTheme.Space8 + uTurnHeight) +
            phaseCards.PreferredHeaderHeight - DesktopTheme.Px(phasePage, PhaseCardStrip.HeaderHeight);
        if (cardinalPhaseLayout is { } layout)
        {
            var height = Math.Max(minimum, phasePage.ClientSize.Height);
            if (layout.Height != height) layout.Height = height;
        }
        if (phasePage.AutoScrollMinSize.Height != minimum) phasePage.AutoScrollMinSize = new Size(0, minimum);
    }

    private int AddStage(SignalStage stage)
    {
        var cells = new List<object> { "", F(stage.Green), F(stage.Yellow), F(stage.AllRed), F(stage.MinimumGreen) };
        cells.AddRange(Directions.Select(dir => SignalAnalysis.TurnName(stage.For(dir) & (SignalTurn.Left | SignalTurn.Through))));
        var index = phases.Rows.Add(cells.ToArray());
        phases.Rows[index].Tag = stage;
        var geometry = Geometry();
        foreach (var direction in Directions)
        {
            var turns = stage.For(direction);
            var cell = (DataGridViewComboBoxCell)phases[5 + (int)direction, index];
            SetPhaseChoices(cell, UsesDedicatedRight(direction) || turns.HasFlag(SignalTurn.Right),
                UsesDedicatedUTurn(direction), geometry.GetValueOrDefault(direction)?.Any(t => t.HasFlag(SignalTurn.Through)) == true,
                LeftMode(direction), turns);
        }
        return index;
    }

    // Approaches of a new analysis start without lanes (user decision 2026-12-01): they keep their tab and their
    // "+" on the plan until lanes are added. An approach whose lanes were all deleted leaves the plan as before.
    private readonly HashSet<SignalDirection> emptyLegs = [];

    private SignalTurn StagePreview(SignalDirection direction)
    {
        if (SelectedPhaseRow is not { } row) return SignalTurn.None;
        var turns = PhaseTurn(row, 5 + (int)direction);
        if (!Geometry().TryGetValue(direction, out var markings) || !markings.Any(marking => marking.HasFlag(SignalTurn.UTurn))) return turns;
        var uTurn = uTurnTraffic.Rows[(int)direction];
        var mode = Cell(uTurn, UTurnModeColumn);
        if (mode == UTurnDedicated) return turns;
        if (mode != UTurnPedestrianGreen && turns.HasFlag(SignalTurn.Left)) return turns | SignalTurn.UTurn;
        if (mode is not (UTurnPedestrianGreen or UTurnBothGreens) ||
            !double.TryParse(Cell(uTurn, 4), out var start) || !double.TryParse(Cell(uTurn, 5), out var duration) ||
            !double.IsFinite(start) || !double.IsFinite(duration) || start < 0 || duration <= 0) return turns;

        var elapsed = 0d;
        var selectedStart = 0d;
        var selectedEnd = 0d;
        foreach (DataGridViewRow phase in phases.Rows)
        {
            if (!double.TryParse(Cell(phase, 1), out var green) || !double.TryParse(Cell(phase, 2), out var yellow) ||
                !double.TryParse(Cell(phase, 3), out var allRed) || !double.IsFinite(green + yellow + allRed)) return turns;
            if (phase == row) { selectedStart = elapsed; selectedEnd = elapsed + green + yellow + allRed; }
            elapsed += green + yellow + allRed;
        }
        if (start < elapsed && duration < elapsed && (start < selectedEnd && start + duration > selectedStart ||
            start - elapsed < selectedEnd && start + duration - elapsed > selectedStart))
            turns |= SignalTurn.UTurn;
        return turns;
    }

    private static void SetPhaseChoices(DataGridViewComboBoxCell cell, bool includeRight, bool includeUTurn,
        bool hasThroughLane, string leftMode, SignalTurn turns)
    {
        var count = includeRight ? 8 : 4;
        var permissive = leftMode == PermissiveLeft;
        string Format(SignalTurn value) => permissive || leftMode == CombinedLeft && value.HasFlag(SignalTurn.Through)
            ? SignalAnalysis.TurnName(value).Replace("좌", "좌(비보호)") : SignalAnalysis.TurnName(value);
        var options = Enumerable.Range(0, count).Select(i => (SignalTurn)i);
        if (includeUTurn)
        {
            options = options.Append(SignalTurn.UTurn);
            if (hasThroughLane) options = options.Append(UTurnThrough);
            else if (turns == UTurnThrough) turns = SignalTurn.UTurn;
        }
        else turns &= ~SignalTurn.UTurn;
        var choices = options.Where(t => !permissive ||
                t == turns || !t.HasFlag(SignalTurn.Left) || t.HasFlag(SignalTurn.Through))
            .Select(Format).ToArray();
        if (!cell.Items.Cast<string>().SequenceEqual(choices))
        {
            cell.Items.Clear();
            cell.Items.AddRange(choices);
        }
        var value = Format(turns);
        if (!Equals(cell.Value, value)) cell.Value = value;
    }

    // The phases and pedestrian starts as they stood when a phase time box took the focus. Each keystroke is
    // measured from here, so a half-typed number (the 1 of 17) cannot leave a crossing in another phase.
    private (List<SignalStage> Stages, string[] Starts)? timingEntry;

    private void BeginTimingEntry() => timingEntry = crossingBaseline is { } stages
        ? (stages, rightTraffic.Rows.Cast<DataGridViewRow>().Select(row => Cell(row, 3)).ToArray()) : null;

    private void MoveCrossingGreens(List<SignalStage> stages)
    {
        var entry = timingEntry;
        var before = entry?.Stages ?? crossingBaseline;
        crossingBaseline = stages;
        if (before is null || fiveLegTemplate is not null) return;
        bool Same(SignalStage a, SignalStage b) => a.Green == b.Green && a.Yellow == b.Yellow && a.AllRed == b.AllRed &&
            Directions.All(d => a.For(d).HasFlag(SignalTurn.Through) == b.For(d).HasFlag(SignalTurn.Through));
        var unchanged = before.Count == stages.Count && before.Zip(stages).All(pair => Same(pair.First, pair.Second));
        if (unchanged && entry is null) return;
        var moved = new List<string>();
        foreach (var direction in Directions)
        {
            var row = (int)direction;
            if (HasSurveyedCrosswalk(rightTraffic.Rows[row]) || !TryTime(rightTraffic.Rows[row], 3, out var start) ||
                !TryTime(rightTraffic.Rows[row], 4, out var duration)) continue;
            if (entry is { } typed)
            {
                rightTraffic[3, row].Value = typed.Starts[row];
                if (unchanged || !TryTime(rightTraffic.Rows[row], 3, out start)) continue;
            }
            if (SignalAnalysis.MovePedestrianGreen(before, stages, direction, start, duration) is not double next ||
                Math.Abs(next - start) < 1e-9) continue;
            rightTraffic[3, row].Value = F(next);
            moved.Add($"{SignalDrawingMap.DirectionLabel(direction)} {F(start)}→{F(next)}초");
        }
        if (moved.Count > 0) pendingStatus = "현시 변경에 맞춰 적색 우회전 보행녹색 시작을 옮겼습니다: " + string.Join(", ", moved);
    }
}
