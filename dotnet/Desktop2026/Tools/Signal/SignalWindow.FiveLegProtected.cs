using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class SignalWindow
{
    private void RefreshFivePhaseDestinations()
    {
        fivePhaseDestinations.Clear();
        if (fiveLegTemplate?.FiveLegGeometry is not { } original) return;
        var roads = fiveRoads.Rows.Cast<DataGridViewRow>().ToDictionary(LegId);
        SignalFileLeg[] legs;
        try { legs = ReadFiveLegs(original, roads); }
        catch (InvalidDataException) { return; }
        var geometry = original with { Legs = legs };
        foreach (var leg in legs)
            foreach (var move in geometry.GuideDestinations(leg.Id, 1))
            {
                var turn = move.Kind switch { "L" => SignalTurn.Left, "T" => SignalTurn.Through, "R" => SignalTurn.Right, _ => SignalTurn.None };
                if (turn != SignalTurn.None) fivePhaseDestinations[(leg.Direction, turn)] = SignalFiveLegGeometry.DirectionAt(move.ToClock);
            }
    }

    private IReadOnlyDictionary<int, SignalTurn> FiveProtectedTurns(DataGridViewRow phase) =>
        phase.Tag is ValueTuple<int, SignalStage> key && fiveProtected.TryGetValue(key.Item1, out var turns)
            ? turns : new Dictionary<int, SignalTurn>();

    private void EditFiveProtected()
    {
        if (!fivePhases.EndEdit() || fivePhases.CurrentRow is not { Tag: ValueTuple<int, SignalStage> key } phase) return;
        if (FiveBranchOnly(phase) != SignalThroughRoutes.None || Cell(phase, 9) == FiveRightOnlyMode)
            throw new InvalidDataException("본 현시를 선택하거나 허용 이동을 ‘접근로별 보호 이동’으로 바꾼 뒤 편집하세요.");
        var initial = FiveProtectedTurns(phase);
        if (initial.Count == 0 && Cell(phase, 9) != FiveProtectedMode &&
            fiveRoads.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => Cell(row, 0) == Cell(phase, 1)) is { } owner)
            initial = new Dictionary<int, SignalTurn> { [LegId(owner)] = SignalTurn.Left | SignalTurn.Through |
                (Cell(phase, 9) == FiveMainWithRightMode ? SignalTurn.Right : SignalTurn.None) };

        using var editor = new Form
        {
            Text = $"{phase.Index + 1}현시 보호 이동", ClientSize = new Size(580, 375),
            MinimumSize = new Size(470, 340), StartPosition = FormStartPosition.CenterParent,
        };
        var table = new TableLayoutPanel { ColumnCount = 4, Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12, 5, 12, 5) };
        foreach (var width in new[] { 32f, 23f, 22f, 23f }) table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        string[] headers = ["접근로", "주 직진", "보호 좌회전", "전용 우회전"];
        for (var col = 0; col < headers.Length; col++) table.Controls.Add(Note(headers[col]), col, 0);
        var choices = new List<(int Id, SignalTurn Turn, CheckBox Box)>();
        var entries = fiveRoads.Rows.Cast<DataGridViewRow>().Where(row => row.Cells[19].Value is true).OrderBy(FiveClock);
        foreach (var (road, index) in entries.Select((road, index) => (road, index + 1)))
        {
            var id = LegId(road);
            var label = $"{Cell(road, 2)} · {id}번";
            table.Controls.Add(Note(label), 0, index);
            var turns = new[] { SignalTurn.Through, SignalTurn.Left, SignalTurn.Right };
            for (var col = 0; col < turns.Length; col++)
            {
                var turn = turns[col];
                var enabled = turn != SignalTurn.Right || Cell(road, 11) == "우회전 전용신호";
                var box = new CheckBox
                {
                    Checked = enabled && initial.GetValueOrDefault(id).HasFlag(turn), Enabled = enabled,
                    AccessibleName = $"{label} {headers[col + 1]}", AutoSize = true, Anchor = AnchorStyles.Left,
                    Margin = new Padding(6, 7, 4, 7),
                };
                choices.Add((id, turn, box));
                table.Controls.Add(box, col + 1, index);
            }
        }
        var help = Note("같은 현시에 녹색을 받는 보호 이동을 선택하세요. 직진 분기는 기존 분기 칸에서 지정합니다.");
        help.Dock = DockStyle.Top;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6), FlowDirection = FlowDirection.RightToLeft };
        editor.CancelButton = Button(actions, "취소", () => editor.DialogResult = DialogResult.Cancel);
        editor.AcceptButton = Button(actions, "적용", () =>
        {
            var selected = choices.Where(choice => choice.Box.Checked).GroupBy(choice => choice.Id)
                .ToDictionary(group => group.Key, group => group.Aggregate(SignalTurn.None, (turns, choice) => turns | choice.Turn));
            if (selected.Count == 0)
            {
                AppMessage.Show(editor, "하나 이상의 보호 이동을 선택하세요.", editor.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            fiveProtected[key.Item1] = selected;
            phase.Cells[9].Value = FiveProtectedMode;
            editor.DialogResult = DialogResult.OK;
        });
        editor.Controls.AddRange([table, help, actions]);
        DesktopTheme.Apply(editor);
        if (editor.ShowDialog(this) == DialogResult.OK) Changed();
    }
}
