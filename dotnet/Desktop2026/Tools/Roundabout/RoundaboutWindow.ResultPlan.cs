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
        var details = new RoundaboutDisclosure { Text = "상세 열 보기", AccessibleName = "상세 열 보기",
            Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 29) };
        int[] extraColumns = [4, 3, 8, 9];
        void ToggleDetails()
        {
            if (!details.Expanded && output.CurrentCell is { } current && extraColumns.Contains(current.ColumnIndex))
                output.CurrentCell = output.Rows[current.RowIndex].Cells[0];
            foreach (var column in extraColumns) output.Columns[column].Visible = details.Expanded;
            if (!details.Expanded) output.FirstDisplayedScrollingColumnIndex = 0;
        }
        details.Click += (_, _) => { details.Expanded = !details.Expanded; ToggleDetails(); };
        ToggleDetails();
        var table = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Controls = { output, details } };
        var warningFill = DesktopTheme.CustomColors ? Color.FromArgb(0xFF, 0xF4, 0xE0) : SystemColors.Info;
        var warningInk = DesktopTheme.CustomColors ? Color.FromArgb(0x87, 0x4E, 0) : SystemColors.InfoText;
        var notice = new Panel
        {
            Dock = DockStyle.Top, Height = DesktopTheme.Px(this, 37), BackColor = warningFill, Visible = false,
        };
        var icon = new PictureBox { Dock = DockStyle.Left, Width = 32, SizeMode = PictureBoxSizeMode.CenterImage,
            Image = SystemIcons.Warning.ToBitmap(), BackColor = warningFill };
        icon.Disposed += (_, _) => icon.Image?.Dispose();
        var rerun = new RoundedButton { Text = "다시 분석 (F5)", AccessibleName = "다시 분석 (F5)",
            Dock = DockStyle.Right, AutoSize = true };
        rerun.Click += (_, _) => Guard(Run);
        var message = new Label
        {
            Text = "입력이 바뀌었습니다. F5로 다시 분석하세요",
            AccessibleName = "결과 갱신 안내",
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = warningInk,
            BackColor = warningFill, AutoEllipsis = true,
        };
        notice.Controls.AddRange([message, icon, rerun]);
        var folded = true;
        bool ShowPlan() => view.SelectedIndex != HideResultPlan && (resultSplit.IsSplit || !folded);
        var split = new RoundaboutSplit(diagram, table,
            () => commands.Height + (view.SelectedIndex != HideResultPlan && !folded ? DesktopTheme.Px(this, 200) : 0),
            summary, diagramFraction: .38, diagramMinimum: 320);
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
            refreshResultCards?.Invoke(stale);
            output.InvalidateColumn(7);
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
    private Action<bool>? refreshResultCards;

    private Color ResultGradeFill(Color grade) => DesktopTheme.CustomColors
        ? evaluated is not null && !resultPlanCurrent ? DesktopTheme.DisabledFill : grade
        : SystemColors.Window;

    private Control RoundaboutResultCards((string Label, string Value)[] headline, Action<int> open)
    {
        var layout = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = headline.Length,
            AccessibleName = "분석 요약", Margin = Padding.Empty };
        var current = new Control[headline.Length];
        var previous = new Control[headline.Length];
        for (var i = 0; i < headline.Length; i++)
        {
            var index = i;
            var (label, value) = headline[i];
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / headline.Length));
            current[i] = new AnalysisPresentation.ResultCard(label, value, 0);
            previous[i] = new RoundaboutPreviousResultCard(label, value);
            foreach (var card in new[] { current[i], previous[i] })
            {
                card.Dock = DockStyle.Fill;
                card.Margin = Padding.Empty;
                card.Cursor = Cursors.Hand;
                card.Click += (_, _) => open(index);
            }
            previous[i].Visible = false;
            var holder = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Height = DesktopTheme.Px(this, 82) };
            holder.Controls.AddRange([current[i], previous[i]]);
            layout.Controls.Add(holder, i, 0);
        }
        refreshResultCards = stale =>
        {
            layout.SuspendLayout();
            for (var i = 0; i < current.Length; i++)
            {
                current[i].Visible = !stale;
                previous[i].Visible = stale;
            }
            layout.ResumeLayout(true);
        };
        return layout;
    }

    private sealed class RoundaboutPreviousResultCard : Control
    {
        private readonly string title, value;
        private readonly Font valueFont;

        internal RoundaboutPreviousResultCard(string label, string value)
        {
            title = $"{label} · 이전 결과";
            this.value = value;
            AccessibleName = $"{title}, {value}";
            Size = new Size(212, 82);
            valueFont = new Font(Font.FontFamily, 18, FontStyle.Bold);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var bounds = Rectangle.Inflate(ClientRectangle, -5, -5);
            var fill = DesktopTheme.CustomColors ? DesktopTheme.DisabledFill : SystemColors.Control;
            var border = DesktopTheme.CustomColors ? DesktopTheme.DisabledBorder : SystemColors.GrayText;
            var text = DesktopTheme.CustomColors ? DesktopTheme.DisabledText : SystemColors.GrayText;
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, DesktopTheme.Radius), fill, border);
            var inset = DesktopTheme.Px(this, 10);
            var heading = new Rectangle(bounds.Left + inset, bounds.Top + 6, Math.Max(1, bounds.Width - inset * 2), bounds.Height / 2);
            TextRenderer.DrawText(e.Graphics, title, Font, heading, text, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            var number = Rectangle.FromLTRB(heading.Left, heading.Bottom - 2, heading.Right, bounds.Bottom - 4);
            TextRenderer.DrawText(e.Graphics, value, valueFont, number, text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) valueFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
