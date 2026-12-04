using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class UnsignalizedWindow
{
    private readonly TabControl approachTabs = new() { Dock = DockStyle.Top, Height = 35, AccessibleName = "교통량 입력 접근로" };
    private readonly LaneRoadStrip approachStrip = new(showLaneInputs: false);
    private readonly ComboBox approachLayout = Select(LaneLabels);
    private readonly DataGridView approachVolumes = Grid(readOnly: false);
    private readonly Label rightmostNote = Caption("오른쪽 차로 직진 두 칸을 비우면 전체 직진의 절반을 적용합니다.");
    private LaneCountEditor approachLaneCount = null!;
    private Approach? selectedApproach;
    private bool syncingApproach;

    private Control BuildApproachEditor()
    {
        approachLayout.AccessibleName = "차로 구성 선택";
        approachLayout.Width = 190;
        approachLayout.SelectedIndexChanged += (_, _) =>
        {
            if (!syncingApproach && selectedApproach is { } approach && approachLayout.SelectedIndex >= 0)
                traffic.Rows[(int)approach].Cells[1].Value = LaneLabels[approachLayout.SelectedIndex];
        };
        approachStrip.LaneClicked += _ =>
        {
            if (!approachLayout.Enabled) return;
            approachLayout.Focus();
            approachLayout.DroppedDown = true;
        };
        approachLaneCount = new(approachStrip, () => Step(-1), () => Step(1));
        var laneCard = approachLaneCount.InCard();
        var laneFields = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(4, 0, 4, 5),
            Controls = { approachLayout } };
        laneCard.Controls.Add(laneFields);

        approachVolumes.Dock = DockStyle.Top;
        approachVolumes.RowHeadersVisible = true;
        approachVolumes.RowHeadersWidth = 54;
        approachVolumes.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        approachVolumes.ScrollBars = ScrollBars.None;
        approachVolumes.AccessibleName = "접근로별 첨두 교통량 입력표";
        Columns(approachVolumes, "좌회전 (대/시)", "직진 (대/시)", "우회전 (대/시)", "오른쪽 차로 직진 (대/시)");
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
            Controls = { rightmostNote, approachVolumes },
        };
        rightmostNote.Dock = DockStyle.Top;
        var stack = Stack();
        stack.Dock = DockStyle.Top;
        stack.AutoSize = true;
        stack.Padding = new Padding(8, 0, 8, 10);
        stack.Controls.AddRange([approachTabs, laneCard, volumes]);
        return stack;

        void Step(int delta)
        {
            if (selectedApproach is { } approach && EndTrafficEdit()) plan.ChangeLaneCount(approach, delta);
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
            approachLayout.Visible = IsStop;
            approachLayout.Enabled = IsStop;
            approachLayout.SelectedIndex = Math.Max(0, Array.IndexOf(LaneLabels, source.Cells[1].Value as string));

            var rightmost = !source.Cells[RightmostLightColumn].ReadOnly;
            if (!rightmost && approachVolumes.CurrentCell?.ColumnIndex == 3) approachVolumes.CurrentCell = null;
            approachVolumes.Columns[3].Visible = rightmost;
            rightmostNote.Visible = rightmost;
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
