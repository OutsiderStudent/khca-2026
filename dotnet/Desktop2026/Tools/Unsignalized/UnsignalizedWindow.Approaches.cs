using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class UnsignalizedWindow
{
    private readonly TabControl approachTabs = new() { Dock = DockStyle.Top, AccessibleName = "교통량 입력 접근로" };
    private readonly LaneRoadStrip approachStrip = new(showLaneInputs: false);
    private readonly DataGridView approachVolumes = Grid(readOnly: false);
    private LaneCountEditor approachLaneCount = null!;
    private Approach? selectedApproach;
    private bool syncingApproach;

    private Control BuildApproachEditor()
    {
        approachStrip.LaneClicked += lane =>
        {
            if (selectedApproach is not { } approach || !EndTrafficEdit()) return;
            using var dialog = CreateApproachMarkingDialog(approach, lane);
            dialog?.ShowDialog(this);
        };
        approachLaneCount = new(approachStrip, () => Step(-1), () => Step(1));
        var laneCard = approachLaneCount.InCard();
        laneCard.Margin = new Padding(0, 0, 8, 0);

        approachVolumes.Dock = DockStyle.Top;
        approachVolumes.RowHeadersVisible = true;
        approachVolumes.RowHeadersWidth = 54;
        approachVolumes.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        approachVolumes.ScrollBars = ScrollBars.None;
        approachVolumes.AccessibleName = "접근로별 첨두 교통량 입력표";
        approachVolumes.AccessibleDescription = "교통량 입력칸을 선택하면 도면에 해당 이동류의 유도선이 표시됩니다.";
        plan.SelectedTrafficMovement = () =>
            approachVolumes.ContainsFocus && approachVolumes.CurrentCell is { Visible: true, ReadOnly: false } cell &&
            selectedApproach is { } origin ? (origin, Turns[cell.ColumnIndex]) : null;
        approachVolumes.CurrentCellChanged += (_, _) => plan.Invalidate();
        approachVolumes.Enter += (_, _) => plan.Invalidate();
        approachVolumes.Leave += (_, _) => plan.Invalidate();
        Columns(approachVolumes, "좌회전 (대/시)", "직진 (대/시)", "우회전 (대/시)");
        foreach (var label in new[] { "소형", "대형" })
            approachVolumes.Rows[approachVolumes.Rows.Add()].HeaderCell.Value = label;
        void FitVolumes() => approachVolumes.Height = approachVolumes.ColumnHeadersHeight +
            approachVolumes.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + 4;
        approachVolumes.ColumnHeadersHeightChanged += (_, _) => FitVolumes();
        approachVolumes.RowHeightChanged += (_, _) => FitVolumes();
        approachVolumes.HandleCreated += (_, _) => FitVolumes();
        FitVolumes();
        approachVolumes.CellValueChanged += (_, e) =>
        {
            if (syncingApproach || selectedApproach is not { } approach || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var cell = traffic.Rows[(int)approach].Cells[2 + 2 * e.ColumnIndex + e.RowIndex];
            if (!cell.ReadOnly) cell.Value = approachVolumes[e.ColumnIndex, e.RowIndex].Value;
        };
        approachTabs.SelectedIndexChanged += (_, _) =>
        {
            if (!syncingApproach && approachVolumes.EndEdit()) RefreshApproachEditor();
        };

        var volumes = new RoundedGroupBox
        {
            Text = "교통량", Dock = DockStyle.Top, AutoSize = true,
            Controls = { approachVolumes },
        };
        var cards = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty };
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        cards.Controls.Add(laneCard, 0, 0);
        cards.Controls.Add(volumes, 1, 0);
        var stack = Stack();
        stack.Dock = DockStyle.Top;
        stack.AutoSize = true;
        stack.Padding = new Padding(8, 0, 8, 10);
        stack.Controls.AddRange([approachTabs, cards]);
        TabHeader.FitToContent(approachTabs);
        return stack;

        void Step(int delta)
        {
            if (selectedApproach is { } approach && EndTrafficEdit()) plan.ChangeLaneCount(approach, delta);
        }
    }

    private LaneMarkingDialog? CreateApproachMarkingDialog(Approach approach, int lane)
    {
        if (!IsStop || approach == missingArm) return null;
        var layoutCell = traffic.Rows[(int)approach].Cells[1];
        var current = (LanePlan)Math.Max(0, Array.IndexOf(LaneLabels, layoutCell.Value as string));
        var markings = plan.LaneMarkings(approach, current);
        if (lane < 0 || lane >= markings.Length) return null;

        var choices = Enumerable.Range(0, markings.Length).Select(Options).ToArray();
        return new LaneMarkingDialog(IntersectionPlan.ApproachLabel(approach), markings.Length, lane, batch: false,
            choices[lane].Keys.ToArray(), index => markings[index],
            (index, marking) => layoutCell.Value = LaneLabels[(int)choices[index][marking]], includeReset: false,
            instructions: "선택한 노면표시에 맞춰 접근로의 차로 구성과 차로 수를 바꿉니다.",
            choicesForLane: index => choices[index].Keys.ToArray());

        Dictionary<SignalTurn, LanePlan> Options(int index)
        {
            var options = new Dictionary<SignalTurn, LanePlan> { [markings[index]] = current };
            foreach (var option in Enum.GetValues<LanePlan>())
            {
                var alternative = plan.LaneMarkings(approach, option);
                if (markings.Length > 1 && alternative.Length == 1) continue;
                if (markings.Length > 1 && index == markings.Length - 1)
                    options.TryAdd(alternative[^1], option);
                else
                {
                    if (index < alternative.Length) options.TryAdd(alternative[index], option);
                    if (index == 0) continue;
                    foreach (var marking in alternative.Where(marking => marking.HasFlag(markings[index])))
                        options.TryAdd(marking, option);
                }
            }
            return options;
        }
    }

    private bool EndTrafficEdit() => approachVolumes.EndEdit() && traffic.EndEdit();

    private void SelectApproach(Approach approach)
    {
        if (!EndTrafficEdit()) return;
        foreach (TabPage tab in approachTabs.TabPages)
            if (Equals(tab.Tag, approach))
            {
                approachTabs.SelectedTab = tab;
                return;
            }
    }

    private void RefreshApproachTabs()
    {
        var available = Approaches.Where(approach => approach != missingArm).ToArray();
        if (!available.SequenceEqual(approachTabs.TabPages.Cast<TabPage>().Select(tab => (Approach)tab.Tag!)))
        {
            syncingApproach = true;
            approachTabs.SuspendLayout();
            try
            {
                foreach (var tab in approachTabs.TabPages.Cast<TabPage>().ToArray()) tab.Dispose();
                foreach (var approach in available)
                    approachTabs.TabPages.Add(new TabPage(IntersectionPlan.ApproachLabel(approach)) { Tag = approach });
                if (selectedApproach is { } selected && Array.IndexOf(available, selected) is >= 0 and var index)
                    approachTabs.SelectedIndex = index;
                else approachTabs.SelectedIndex = 0;
            }
            finally
            {
                approachTabs.ResumeLayout();
                syncingApproach = false;
            }
        }
        RefreshApproachEditor();
    }

    private void RefreshApproachEditor()
    {
        if (syncingApproach || approachTabs.SelectedTab?.Tag is not Approach approach) return;
        selectedApproach = approach;
        syncingApproach = true;
        try
        {
            var markings = plan.LaneMarkings(approach);
            approachStrip.SetMarkings(markings, IntersectionPlan.ApproachLabel(approach));
            approachLaneCount.SetCount(markings.Length, minimum: 1, available: IsStop,
                canDecrease: plan.CanChangeLaneCount(approach, -1), canIncrease: plan.CanChangeLaneCount(approach, 1));
            var source = traffic.Rows[(int)approach];
            approachStrip.Enabled = IsStop;

            for (var column = 0; column < approachVolumes.ColumnCount; column++)
                for (var row = 0; row < approachVolumes.RowCount; row++)
                {
                    var cell = source.Cells[2 + 2 * column + row];
                    var editor = approachVolumes[column, row];
                    var displayed = cell.ReadOnly ? null : cell.Value;
                    if (!Equals(editor.Value, displayed)) editor.Value = displayed;
                    SetTrafficCellEnabled(editor, !cell.ReadOnly);
                }
        }
        finally { syncingApproach = false; }
        plan.Invalidate();
    }
}
