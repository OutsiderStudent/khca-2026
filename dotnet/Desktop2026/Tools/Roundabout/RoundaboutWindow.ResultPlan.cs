using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class RoundaboutWindow
{
    private RoundaboutPlan resultPlan = null!;
    private RoundaboutSplit resultSplit = null!;
    private bool resultPlanCurrent;
    private const int HideResultPlan = 4;

    private Control BuildResultPlan()
    {
        var view = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190, AccessibleName = "도면 결과 표시" };
        view.Items.AddRange(["서비스수준", "평균제어지체 (초/대)", "포화도", "보정 교통량 (대/시)", "숨기기"]);
        view.SelectedIndex = 0;
        resultPlan = new RoundaboutPlan(PlanLegs,
            () => circulation.SelectedIndex == 0 ? (kind.SelectedIndex == 2 ? 2 : 1) : circulation.SelectedIndex,
            () => kind.SelectedIndex == 0,
            () => resultPlanCurrent && output.CurrentRow is { Index: var row } && row < resultRows.Count
                ? resultRows[row].Approach : null)
        {
            AccessibleName = "회전교차로 분석 결과 도면",
            Dock = DockStyle.Fill,
            PlanHint = "접근로를 선택하면 결과 표의 해당 행으로 이동합니다.",
        };
        RoundaboutApproachResult? Value(int index) =>
            resultPlanCurrent && evaluated is { } result && index < result.Approaches.Count ? result.Approaches[index] : null;
        resultPlan.BadgeValue = index =>
        {
            if (Value(index) is not { } approach) return null;
            if (approach.Lanes.Count == 0) return "진출 전용";
            return view.SelectedIndex switch
            {
                0 => approach.Los,
                1 => $"{Delay(approach.Delay)} 초/대",
                2 => approach.Saturation.ToString("N3"),
                3 => $"{Show(approach.Lanes.Sum(lane => lane.Vehicles) + (approach.Bypass?.Vehicles ?? 0))} 대/시",
                _ => null,
            };
        };
        resultPlan.BadgeFill = index => view.SelectedIndex == 0
            ? DesktopTheme.GradeColor(Value(index)?.Los ?? "") : null;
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
        var commands = new FlowLayoutPanel { Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 38),
            WrapContents = false, Margin = Padding.Empty };
        commands.Controls.Add(view);
        var fold = new RoundedButton { Text = "도면 접기", AutoSize = true };
        commands.Controls.Add(fold);
        var diagram = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Controls = { resultPlan, commands } };
        var table = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Controls = { output } };
        var notice = new Label
        {
            Text = "입력이 바뀌었습니다. F5로 다시 분석하세요",
            AccessibleName = "결과 갱신 안내",
            Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 32), TextAlign = ContentAlignment.MiddleLeft,
            BackColor = DesktopTheme.CustomColors ? DesktopTheme.AccentTint : SystemColors.Info,
            ForeColor = DesktopTheme.CustomColors ? DesktopTheme.AccentText : SystemColors.InfoText,
            Padding = new Padding(8, 0, 0, 0),
            Visible = false,
        };
        var folded = false;
        bool ShowPlan() => view.SelectedIndex != HideResultPlan && (resultSplit.IsSplit || !folded);
        var split = new RoundaboutSplit(diagram, table,
            () => commands.Height + (view.SelectedIndex != HideResultPlan && !folded ? DesktopTheme.Px(this, 220) : 0), summary);
        resultSplit = split;
        var page = new Panel { Dock = DockStyle.Fill, Controls = { split, notice } };
        void Update()
        {
            split.UpdateSplit();
            fold.Visible = !split.IsSplit && view.SelectedIndex != HideResultPlan;
            fold.Text = folded ? "도면 펼치기" : "도면 접기";
            var stale = evaluated is not null && !resultPlanCurrent;
            notice.Visible = stale;
            resultPlan.Stale = stale;
            resultPlan.Visible = ShowPlan();
            resultPlan.Invalidate();
        }
        refreshResultPlan = Update;
        view.SelectedIndexChanged += (_, _) => Update();
        fold.Click += (_, _) => { folded = !folded; Update(); };
        split.SizeChanged += (_, _) => Update();
        edits.Changed += () =>
        {
            if (!resultPlanCurrent) return;
            resultPlanCurrent = false;
            Update();
        };
        return page;
    }

    private Action? refreshResultPlan;

    private Control RoundaboutResultCards((string Label, string Value)[] headline, Action<int> open)
    {
        var layout = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = headline.Length,
            AccessibleName = "분석 요약", Margin = Padding.Empty };
        for (var i = 0; i < headline.Length; i++)
        {
            var index = i;
            var (label, value) = headline[i];
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / headline.Length));
            var card = new AnalysisPresentation.ResultCard(label, value, 0)
            {
                Dock = DockStyle.Fill, Margin = Padding.Empty, Cursor = Cursors.Hand,
            };
            card.Click += (_, _) => open(index);
            layout.Controls.Add(card, i, 0);
        }
        return layout;
    }
}
