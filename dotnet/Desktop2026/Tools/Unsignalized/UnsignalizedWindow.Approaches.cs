using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class UnsignalizedWindow
{
    private readonly TabControl approachTabs = new() { Dock = DockStyle.Top, AccessibleName = "교통량 입력 접근로" };
    private readonly LaneRoadStrip approachStrip = new(showLaneInputs: false);
    private readonly PresentationGrid approachVolumes = Grid(readOnly: false);
    private LaneCountEditor approachLaneCount = null!;
    private Approach? selectedApproach;
    private bool syncingApproach;

    private Control BuildApproachEditor()
    {
        approachStrip.LaneClicked += lane =>
        {
            if (selectedApproach is not { } approach || !EndTrafficEdit()) return;
            using var dialog = CreateApproachMarkingDialog(approach, lane);
            if (dialog is null) return;
            dialog.ShowDialog(this);
            RefreshApproachEditor();
            approachVolumes.Invalidate(invalidateChildren: true);
            plan.Invalidate();
        };
        approachLaneCount = new(approachStrip, () => Step(-1), () => Step(1));
        var laneCard = approachLaneCount.InCard();
        laneCard.Margin = new Padding(0, 0, 8, 0);

        approachVolumes.HideIdleSelection = true;
        approachVolumes.Dock = DockStyle.Top;
        approachVolumes.IsVolumeEntry = true;
        approachVolumes.CommitLastColumnOnEnter = true;
        approachTabs.Deselecting += (_, e) => e.Cancel |= !syncingApproach && !approachVolumes.FinishVolume();
        approachVolumes.RowHeadersVisible = true;
        approachVolumes.RowHeadersWidth = 54;
        approachVolumes.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        approachVolumes.ScrollBars = ScrollBars.None;
        approachVolumes.AccessibleName = "접근로별 첨두 교통량 입력표";
        approachVolumes.AccessibleDescription = "교통량 입력칸을 선택하면 도면에 해당 이동류의 유도선이 표시됩니다.";
        plan.SelectedTrafficMovement = () =>
            approachVolumes.ContainsFocus && approachVolumes.CurrentCell is { Visible: true, ReadOnly: false } cell &&
            cell.ColumnIndex >= 0 && cell.ColumnIndex < Turns.Length && selectedApproach is { } origin && origin != missingArm ? (origin, Turns[cell.ColumnIndex]) : null;
        approachVolumes.CurrentCellChanged += (_, _) => plan.Invalidate();
        approachVolumes.CellEndEdit += (_, _) => plan.Invalidate();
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
            if (!syncingApproach && approachVolumes.FinishVolume()) RefreshApproachEditor();
        };

        var volumes = new RoundedGroupBox
        {
            Text = "교통량", Dock = DockStyle.Top, AutoSize = true,
            Controls = { approachVolumes },
        };
        var cards = JunctionInputLayout.Columns(laneCard, volumes, 54, alignBottom: true);
        var stack = Stack();
        stack.Dock = DockStyle.Top;
        stack.AutoSize = true;
        stack.Padding = new Padding(8, 0, 8, 8);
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
        var markings = plan.LaneMarkings(approach);
        if (lane < 0 || lane >= markings.Length) return null;

        return new LaneMarkingDialog(IntersectionPlan.ApproachLabel(approach), markings.Length, lane, batch: false,
            LaneMarkingDialog.StandardChoices, index => markings[index],
            (index, marking) =>
            {
                if (markings[index] == marking) return;
                markings[index] = marking;
                ApplyApproachMarkings(approach, markings);
            }, instructions: "초기화는 선택한 차로의 노면표시를 지웁니다.\n편람 기본 조합에 없는 표시는 도면에 저장됩니다.",
            columns: 4);
    }

    private void ApplyApproachMarkings(Approach approach, SignalTurn[] markings)
    {
        if (!UnsignalizedLaneMarkings.IsValid(markings) || !EndTrafficEdit()) return;
        var supported = Enum.GetValues<LanePlan>().Where(layout => plan.LaneMarkings(approach, layout).SequenceEqual(markings))
            .Select(layout => (LanePlan?)layout).FirstOrDefault();
        customLaneMarkings[(int)approach] = supported.HasValue ? null : markings;
        if (supported is { } layout)
            traffic.Rows[(int)approach].Cells[1].Value = LaneLabels[(int)layout];
        SelectApproach(approach);
        RefreshApproachEditor();
        Changed();
        if (!supported.HasValue) UpdateTitle("사용자 지정 노면표시 · 도면 표시 전용");
    }

    private bool EndTrafficEdit() => approachVolumes.FinishVolume() && traffic.EndEdit();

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
        // A refresh must never rebind a live editor to another approach.
        if (!approachVolumes.FinishVolume()) return;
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
                    if (editor.IsInEditMode) continue;
                    var displayed = cell.ReadOnly ? null : cell.Value;
                    if (!Equals(editor.Value, displayed)) editor.Value = displayed;
                    SetTrafficCellEnabled(editor, !cell.ReadOnly);
                }
        }
        finally { syncingApproach = false; }
        plan.Invalidate();
    }
}
