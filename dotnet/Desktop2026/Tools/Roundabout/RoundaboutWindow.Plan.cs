using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly Stack<(int Index, IReadOnlyList<RoundaboutApproach> Approaches)> removedLegs = new();
    private readonly ContextMenuStrip planMenu = MenuRenderer.Context();

    private RoundaboutBearing BearingAt(int index) => (RoundaboutBearing)geometry.Rows[index].Tag!;
    private string DirectionAt(int index) => RoundaboutPlan.DirectionLabel(BearingAt(index));
    private SignalTurn DrawingTurn(int origin, int destination) => RoundaboutPlan.TurnForExit(BearingAt(origin), BearingAt(destination));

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
        if (count < 6 && removedLegs.Count == 0)
            foreach (var bearing in AvailableBearings())
                Add($"접근로 추가 · {RoundaboutPlan.DirectionLabel(bearing)}", true, () => AddApproach(bearing));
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
                roadName.Focus();
            });
        }
        planMenu.Show(owner, location);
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
        var changed = old with { EntryLanes = count, ConflictLanes = count == 1 ? TypeLanes : old.ConflictLanes };
        var defaults = RoundaboutFiles.DefaultLanes(index, approaches.Length, changed);
        approaches[index] = changed with
        {
            Lanes = defaults.Select((lane, i) => i < old.Lanes!.Count ? old.Lanes[i] : lane).ToArray(),
        };
        ApplyPlan(input with { Approaches = approaches }, index);
    }

    private IEnumerable<RoundaboutBearing> AvailableBearings() => Enum.GetValues<RoundaboutBearing>()
        .Where(bearing => !geometry.Rows.Cast<DataGridViewRow>().Any(row => Equals(row.Tag, bearing)))
        .Where(bearing => geometry.Rows.Count == 3 || (int)bearing is 2 or 4 or 8 or 10);

    private bool CanInsert(RoundaboutBearing bearing)
    {
        var following = geometry.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => BearingAt(row.Index) > bearing) ?? geometry.Rows[0];
        return Equals(following.Cells[4].Value, BypassTypes[0]);
    }

    private void AddApproach(RoundaboutBearing bearing)
    {
        var input = ReadInput();
        var count = input.Approaches.Count;
        if (count >= 6 || removedLegs.Count != 0 || !AvailableBearings().Contains(bearing)) return;
        // KHCS and the chapter engine identify a bypass by the immediately preceding exit.
        // A new approach cannot split an existing bypass without changing its destination.
        if (!CanInsert(bearing))
            throw new InvalidDataException("이 방위에는 기존 우회로가 연결되어 있습니다. 우회로를 해제한 뒤 접근로를 추가하세요.");
        var index = input.Approaches.TakeWhile(road => road.Bearing!.Value < bearing).Count();
        var approaches = input.Approaches.Select((road, origin) => Remap(road with
        {
            Lanes = road.Lanes ?? RoundaboutFiles.DefaultLanes(origin, count, road),
        }, destination => destination >= index ? destination + 1 : destination)).ToList();
        var added = new RoundaboutApproach($"접근로 {count + 1}", 1, input.Form == RoundaboutForm.TwoLanes ? 2 : 1,
            0, RoundaboutBypass.None, []) { Bearing = bearing };
        approaches.Insert(index, added with
        {
            Lanes = RoundaboutFiles.DefaultLanes(index, count + 1, added)
                .Select(lane => lane with { UTurn = false }).ToArray(),
        });
        ApplyPlan(input with { Approaches = approaches }, index);
        InputPlan.AnimateAddedApproach(bearing);
    }

    private void RemoveApproach(int index)
    {
        var input = ReadInput();
        var before = input.Approaches;
        if (before.Count <= 3 || index < 0 || index >= before.Count) return;
        if (AppMessage.Show(this,
            $"{ApproachLabel(index)}의 차로와 이 접근로를 오가는 교통량을 제외합니다. 도면에서 접근로를 복원할 수 있습니다.",
            "접근로 삭제", MessageBoxButtons.OKCancel, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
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
        var rows = LanesFor(approach);
        if (lane >= rows.Length) return;
        laneStrip?.SelectLane(lane);
        if (lanes.Visible) lanes.CurrentCell = rows[lane].Cells[3];
        var exits = Enumerable.Range(0, count).Where(exit => exit != approach).ToArray();
        SignalTurn Turn(int exit) => DrawingTurn(approach, exit);
        using var dialog = new LaneMarkingDialog(DirectionAt(approach), rows.Length, lane, batch: false,
            [SignalTurn.UTurn | SignalTurn.Left, SignalTurn.UTurn, ..LaneMarkingDialog.StandardChoices],
            index => LaneMarking(approach, rows[index]), (index, marking) =>
            {
                rows[index].Cells[3].Value = marking.HasFlag(SignalTurn.UTurn);
                foreach (var exit in exits) rows[index].Cells[4 + exit].Value = marking.HasFlag(Turn(exit));
            },
            compact: true);
        if (dialog.ShowDialog(this) == DialogResult.OK) RefreshApproachEditors();
    }
}
