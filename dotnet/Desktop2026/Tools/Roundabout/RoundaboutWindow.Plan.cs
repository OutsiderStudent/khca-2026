using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly Stack<(int Index, IReadOnlyList<RoundaboutApproach> Approaches)> removedLegs = new();
    private readonly ContextMenuStrip planMenu = new();

    private void ShowPlanMenu(Control owner, int? approach, Point location)
    {
        foreach (var item in planMenu.Items.Cast<ToolStripItem>().ToArray()) item.Dispose();
        var count = geometry.Rows.Count;
        void Add(string text, bool enabled, Action action)
        {
            var item = new ToolStripMenuItem(text) { Enabled = enabled };
            item.Click += (_, _) => Guard(action);
            planMenu.Items.Add(item);
        }
        Add("접근로 추가", count < 6 && removedLegs.Count == 0, AddApproach);
        Add("접근로 복원", removedLegs.Count > 0, RestoreApproach);
        if (approach is int index && index < count)
        {
            var entry = Convert.ToInt32(geometry.Rows[index].Cells[1].Value);
            Add("접근로 삭제", count > 3, () => RemoveApproach(index));
            Add("진입 차로 +", entry == 1 && kind.SelectedIndex == (int)RoundaboutForm.TwoLanes, () => ChangeLaneCount(index, 2));
            Add("진입 차로 −", entry == 2, () => ChangeLaneCount(index, 1));
            Add("노면표시", !Equals(geometry.Rows[index].Cells[5].Value, Operations[(int)RoundaboutApproachOperation.ExitOnly]),
                () => OpenLaneMarking(index, 0));
            Add("이 접근로 편집", true, () =>
            {
                if (!SelectApproach(index)) return;
                approachTabs.SelectedIndex = 0;
                roadName.Focus();
            });
        }
        planMenu.Show(owner, location);
    }

    private Control ApproachCommands(RoundaboutPlan plan, RoundedButton fold)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, TabIndex = 0,
            Padding = new Padding(0, 3, 0, 0), WrapContents = false,
        };
        RoundedButton Add(string label, Action action, string? accessibleName = null)
        {
            var button = new RoundedButton { Text = label, AutoSize = true, AccessibleName = accessibleName ?? label,
                Height = DesktopTheme.Px(this, 28), Margin = new Padding(1, 0, 1, 0) };
            button.Click += (_, _) => Guard(action);
            panel.Controls.Add(button);
            return button;
        }
        var add = Add("추가", AddApproach, "접근로 추가");
        var remove = Add("삭제", () => { if (ApproachIndex is int index) RemoveApproach(index); }, "접근로 삭제");
        var restore = Add("복원", RestoreApproach, "접근로 복원");
        Add("◀", () => MoveApproach(-1), "이전 접근로");
        Add("▶", () => MoveApproach(1), "다음 접근로");
        void Availability()
        {
            add.Enabled = geometry.Rows.Count < 6 && removedLegs.Count == 0;
            remove.Enabled = geometry.Rows.Count > 3 && ApproachIndex is not null;
            restore.Enabled = removedLegs.Count > 0;
        }
        edits.Changed += Availability;
        geometry.RowsAdded += (_, _) => Availability();
        geometry.RowsRemoved += (_, _) => Availability();
        Availability();
        plan.LegMenuRequested += (index, location) => ShowPlanMenu(plan, index, location);
        return new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 33), Controls = { panel, fold } };
    }

    private void MoveApproach(int offset)
    {
        var count = geometry.Rows.Count;
        if (count > 0) SelectApproach(((ApproachIndex ?? 0) + offset + count) % count);
    }

    private void ApplyPlan(RoundaboutInput input, int selected)
    {
        LoadInput(input, path, preserveUndo: true);
        SelectApproach(selected);
        edits.MarkChanged();
    }

    private void ChangeLaneCount(int index, int count)
    {
        var input = ReadInput();
        var approaches = input.Approaches.ToArray();
        var old = approaches[index];
        if (count == old.EntryLanes) return;
        if (count < old.EntryLanes && AppMessage.Show(this, "바깥 차로의 폭과 노면표시가 삭제됩니다. 진입 차로를 줄일까요?",
            "진입 차로 변경", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        var changed = old with { EntryLanes = count };
        var defaults = RoundaboutFiles.DefaultLanes(index, approaches.Length, changed);
        approaches[index] = changed with
        {
            Lanes = defaults.Select((lane, i) => i < old.Lanes!.Count ? old.Lanes[i] : lane).ToArray(),
        };
        ApplyPlan(input with { Approaches = approaches }, index);
    }

    private void AddApproach()
    {
        var input = ReadInput();
        var count = input.Approaches.Count;
        // Inserting before an approach without a bypass keeps each existing bypass's adjacent exit.
        var index = input.Approaches.Select((road, i) => (road, i))
            .Where(item => item.road.Bypass == RoundaboutBypass.None)
            .Select(item => item.i == 0 ? count : item.i).DefaultIfEmpty(-1).Max();
        if (index < 0)
            throw new InvalidDataException("새 접근로가 들어갈 위치에 우회로가 있습니다. 우회로 위치를 조정한 뒤 접근로를 추가하세요.");
        var approaches = input.Approaches.Select(road => Remap(road, destination => destination >= index ? destination + 1 : destination)).ToList();
        approaches.Insert(index, new($"접근로 {count + 1}", 1, input.Form == RoundaboutForm.TwoLanes ? 2 : 1,
            0, RoundaboutBypass.None, []));
        ApplyPlan(input with { Approaches = approaches }, index);
    }

    private void RemoveApproach(int index)
    {
        var input = ReadInput();
        var before = input.Approaches;
        removedLegs.Push((index, before));
        var approaches = before.Select((road, i) => (road, i)).Where(item => item.i != index)
            .Select(item =>
            {
                var road = Remap(item.road, destination => destination == index ? null : destination > index ? destination - 1 : destination);
                return (item.i + before.Count - 1) % before.Count == index ? road with { Bypass = RoundaboutBypass.None } : road;
            }).ToArray();
        ApplyPlan(input with { Approaches = approaches }, Math.Min(index, approaches.Length - 1));
    }

    private void RestoreApproach()
    {
        var input = ReadInput();
        var (index, before) = removedLegs.Peek();
        var restored = input.Approaches.Select((road, i) =>
        {
            var remapped = Remap(road, destination => destination >= index ? destination + 1 : destination);
            var prior = before[i >= index ? i + 1 : i];
            var recoveredLanes = remapped.Lanes?.Select((lane, j) =>
                j < prior.Lanes!.Count && prior.Lanes[j].Destinations.Contains(index)
                    ? lane with { Destinations = [..lane.Destinations, index] }
                    : lane).ToArray();
            var movements = prior.Movements.Where(move => move.Destination == index).ToArray();
            var bypass = remapped.Bypass;
            if ((i + input.Approaches.Count - 1) % input.Approaches.Count == (index + input.Approaches.Count - 1) % input.Approaches.Count)
            {
                if (bypass != RoundaboutBypass.None)
                    throw new InvalidDataException("복원할 위치의 우회로가 변경되었습니다. 먼저 해당 우회로를 해제하세요.");
                bypass = prior.Bypass;
            }
            return remapped with { Lanes = recoveredLanes, Movements = [..remapped.Movements, ..movements], Bypass = bypass };
        }).ToList();
        restored.Insert(index, before[index]);
        removedLegs.Pop();
        ApplyPlan(input with { Approaches = restored }, index);
    }

    private static RoundaboutApproach Remap(RoundaboutApproach road, Func<int, int?> map) => road with
    {
        Movements = road.Movements.Select(move => (move, destination: map(move.Destination)))
            .Where(item => item.destination.HasValue)
            .Select(item => item.move with { Destination = item.destination!.Value }).ToArray(),
        Lanes = road.Lanes?.Select(lane => lane with
        {
            Destinations = lane.Destinations.Select(map).Where(destination => destination.HasValue)
                .Select(destination => destination!.Value).ToArray(),
        }).ToArray(),
    };

    private void OpenLaneMarking(int approach, int lane)
    {
        if (!SelectApproach(approach)) return;
        var input = ReadInput();
        var count = input.Approaches.Count;
        tabs.SelectedTab = inputPage;
        approachTabs.SelectedIndex = 2;
        var rows = lanes.Rows.Cast<DataGridViewRow>()
            .Where(row => row.Tag is (DataGridViewRow source, int _) && source.Index == approach).ToArray();
        if (lane >= rows.Length) return;
        lanes.CurrentCell = rows[lane].Cells[3];
        var exits = Enumerable.Range(0, count).Where(exit => exit != approach).ToArray();
        SignalTurn Turn(int exit) => RoundaboutPlan.TurnForExit(approach, exit, count);
        SignalTurn Marking(int index) => exits.Where(exit => rows[index].Cells[4 + exit].Value is true)
            .Aggregate(rows[index].Cells[3].Value is true ? SignalTurn.UTurn : SignalTurn.None, (mask, exit) => mask | Turn(exit));
        using var dialog = new LaneMarkingDialog(RoundaboutPlan.DirectionLabel(approach, count), rows.Length, lane, batch: false,
            [SignalTurn.UTurn | SignalTurn.Left, SignalTurn.UTurn, ..LaneMarkingDialog.StandardChoices],
            Marking, (index, marking) =>
            {
                rows[index].Cells[3].Value = marking.HasFlag(SignalTurn.UTurn);
                foreach (var exit in exits) rows[index].Cells[4 + exit].Value = marking.HasFlag(Turn(exit));
            },
            instructions: "화살표를 고르면 해당 방향의 진출로가 선택됩니다. 진출로별 상세 선택은 차로별 허용 이동 표를 사용하세요.");
        dialog.ShowDialog(this);
    }
}
