using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private RoundaboutPlan resultPlan = null!;
    private bool resultPlanCurrent;

    private Control BuildResultPlan()
    {
        var view = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 185, AccessibleName = "도면 결과 표시" };
        view.Items.AddRange(["도면 숨기기", "서비스수준", "평균제어지체 (초/대)", "포화도", "보정 교통량 (대/시)"]);
        view.SelectedIndex = 0;
        resultPlan = new RoundaboutPlan(PlanLegs,
            () => circulation.SelectedIndex == 0 ? (kind.SelectedIndex == 2 ? 2 : 1) : circulation.SelectedIndex,
            () => kind.SelectedIndex == 0,
            () => output.CurrentRow is { Index: var row } && row < resultRows.Count ? resultRows[row].Approach : null)
        {
            AccessibleName = "회전교차로 분석 결과 도면",
            Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 210), Visible = false,
            PlanHint = "접근로를 선택하면 결과 표의 해당 행으로 이동합니다.",
        };
        resultPlan.BadgeValue = index =>
        {
            if (!resultPlanCurrent || evaluated is not { } result || index >= result.Approaches.Count) return null;
            var approach = result.Approaches[index];
            if (approach.Lanes.Count == 0) return "진출 전용";
            return view.SelectedIndex switch
            {
                1 => approach.Los,
                2 => $"{Delay(approach.Delay)} 초/대",
                3 => approach.Saturation.ToString("N3"),
                4 => $"{Show(approach.Lanes.Sum(lane => lane.Vehicles) + (approach.Bypass?.Vehicles ?? 0))} 대/시",
                _ => null,
            };
        };
        resultPlan.ApproachSelected += index =>
        {
            if (!resultPlanCurrent) return;
            var row = resultRows.FindIndex(result => result.Approach == index);
            if (row >= 0)
            {
                output.CurrentCell = output.Rows[row].Cells[0];
                output.Focus();
            }
        };
        output.CurrentCellChanged += (_, _) => resultPlan.Invalidate();
        var panel = new Panel { Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 38) };
        view.Location = new Point(DesktopTheme.Px(this, 8), DesktopTheme.Px(this, 4));
        panel.Controls.Add(view);
        var host = new Panel { Dock = DockStyle.Top, Height = panel.Height };
        host.Controls.Add(resultPlan);
        host.Controls.Add(panel);
        void UpdateVisibility()
        {
            resultPlan.Visible = resultPlanCurrent && view.SelectedIndex > 0;
            host.Height = panel.Height + (resultPlanCurrent && view.SelectedIndex > 0 ? resultPlan.Height : 0);
            resultPlan.Invalidate();
        }
        view.SelectedIndexChanged += (_, _) => UpdateVisibility();
        tabs.SelectedIndexChanged += (_, _) => UpdateVisibility();
        edits.Changed += () =>
        {
            if (!resultPlanCurrent) return;
            resultPlanCurrent = false;
            UpdateVisibility();
        };
        return host;
    }
}
