using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private readonly List<(ToggleSwitch Toggle, ComboBox Type)> bypassEditors = [];
    private readonly ToolTip bypassHints = new();
    private LaneRoadStrip? laneStrip;
    private LaneCountEditor? laneStepper;
    private bool syncingLanes;
    private int? displayedLaneApproach;

    private Control BuildLaneCard()
    {
        var strip = laneStrip = new LaneRoadStrip();
        strip.SelectedLaneChanged += () => InputPlan.Invalidate();
        strip.LaneClicked += lane =>
        {
            if (ApproachIndex is int index) Guard(() => OpenLaneMarking(index, lane));
        };
        var stepper = laneStepper = new LaneCountEditor(strip, () => Step(-1), () => Step(1));
        void Step(int direction)
        {
            if (ApproachIndex is int index)
                Guard(() => ChangeLaneCount(index, Convert.ToInt32(geometry.Rows[index].Cells[1].Value) + direction));
        }
        strip.AttachBypassEditor(BypassEditor("차로 구성 우회전 우회로", compact: true));
        return new RoundedGroupBox { Text = "차로 구성", Dock = DockStyle.Top, AutoSize = true, Controls = { stepper } };
    }

    private Control BypassEditor(string accessibleName, bool compact = false)
    {
        var toggle = new ToggleSwitch { Text = compact ? "우회로" : "우회전 우회로", AccessibleName = accessibleName, AutoSize = true };
        var type = Choice(BypassTypes[1..]);
        type.AccessibleName = $"{accessibleName} 형식";
        type.Width = 94;
        type.Visible = false;
        bypassEditors.Add((toggle, type));
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty,
            FlowDirection = FlowDirection.LeftToRight, Controls = { toggle, type } };
        if (compact)
        {
            panel.Dock = DockStyle.None;
            toggle.Margin = new Padding(0, 0, 4, 0);
            type.Margin = Padding.Empty;
            type.Width = DesktopTheme.Px(this, 86);
        }
        toggle.CheckedChanged += (_, _) =>
        {
            if (syncingLanes || ApproachIndex is not int index) return;
            if (!toggle.Checked && movements[index].Any(move => move.Bypass) &&
                AppMessage.Show(this, "우회로를 끄면 해당 교통량을 같은 진출로의 회전부 우회전 교통량에 합산합니다. 입력은 프로젝트에 보존되며 다시 켜면 우회로에 적용됩니다. KHCS 변환 또는 베타 비교를 하려면 우회로 행을 지우거나 우회로를 켜세요. 우회로를 끌까요?",
                    "우회전 우회로 끄기", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                UpdateLaneCard();
                return;
            }
            SetBypass(index, toggle.Checked ? RoundaboutBypass.Yield : RoundaboutBypass.None);
        };
        type.SelectionChangeCommitted += (_, _) =>
        {
            if (!syncingLanes && ApproachIndex is int index && type.SelectedIndex >= 0)
                SetBypass(index, (RoundaboutBypass)(type.SelectedIndex + 1));
        };
        return panel;
    }

    private void SetBypass(int approach, RoundaboutBypass value) => geometry.Rows[approach].Cells[4].Value = BypassTypes[(int)value];

    private DataGridViewRow[] LanesFor(int approach) => lanes.Rows.Cast<DataGridViewRow>()
        .Where(row => row.Tag is (DataGridViewRow source, int _) && source.Index == approach).ToArray();

    private SignalTurn LaneMarking(int approach, DataGridViewRow lane)
    {
        var count = geometry.Rows.Count;
        var marking = lane.Cells[3].Value is true ? SignalTurn.UTurn : SignalTurn.None;
        for (var destination = 0; destination < count; destination++)
            if (destination != approach && lane.Cells[4 + destination].Value is true)
                marking |= RoundaboutPlan.TurnForExit(approach, destination, count);
        return marking;
    }

    private void UpdateLaneCard()
    {
        if (syncingLanes || ApproachIndex is not int index || laneStrip is not { } strip || laneStepper is not { } stepper) return;
        syncingLanes = true;
        try
        {
            var source = geometry.Rows[index];
            var count = Convert.ToInt32(source.Cells[1].Value);
            var bypass = Array.IndexOf(BypassTypes, Convert.ToString(source.Cells[4].Value));
            var entry = !Equals(source.Cells[5].Value, Operations[(int)RoundaboutApproachOperation.ExitOnly]);
            foreach (var (toggle, type) in bypassEditors)
            {
                toggle.Checked = bypass > 0;
                toggle.Enabled = entry;
                bypassHints.ShowAlways = true;
                var reason = entry ? null : "진출 전용 접근로에는 진입 우회로를 설정할 수 없습니다.";
                bypassHints.SetToolTip(toggle, reason);
                if (toggle.Parent is { } panel) bypassHints.SetToolTip(panel, reason);
                type.Visible = bypass > 0;
                type.Enabled = entry;
                type.SelectedIndex = bypass > 0 ? bypass - 1 : -1;
            }
            var rows = LanesFor(index);
            var settings = rows.Select(row => LaneMarking(index, row)).ToArray();
            var selected = lanes.Visible && lanes.CurrentRow?.Tag is (DataGridViewRow parent, int rowIndex) && parent.Index == index
                ? rowIndex : displayedLaneApproach == index ? strip.SelectedIndex : 0;
            displayedLaneApproach = index;
            strip.SetLanes(settings, Math.Clamp(selected, 0, Math.Max(0, rows.Length - 1)), ApproachLabel(index), rows, -1, 2);
            var exits = Enumerable.Range(0, geometry.Rows.Count).Where(exit => exit != index).ToArray();
            strip.SetDetails(entry && bypass > 0 ? bypass == (int)RoundaboutBypass.Yield ? "양보" : "비양보" : null,
                rows.Select(row =>
                {
                    var custom = exits.GroupBy(exit => RoundaboutPlan.TurnForExit(index, exit, geometry.Rows.Count))
                        .Any(group => group.Select(exit => row.Cells[4 + exit].Value is true).Distinct().Count() > 1);
                    return custom ? string.Join(", ", exits.Where(exit => row.Cells[4 + exit].Value is true).Select(ApproachLabel)) : null;
                }).ToArray());
            stepper.SetCount(count, 1, available: entry, canIncrease: count == 1 && kind.SelectedIndex == (int)RoundaboutForm.TwoLanes);
        }
        finally { syncingLanes = false; }
    }
}
