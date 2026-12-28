namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CheckAlignment(Control page, string tool, List<string> errors)
    {
        void Equal(int a, int b, string item)
        {
            if (Math.Abs(a - b) > 1) errors.Add($"{page.DeviceDpi} DPI {tool} {item} {a}/{b}px");
        }
        foreach (var control in DesktopTheme.Descendants(page).Where(c => c.Visible))
        {
            if (control is CheckBox { Text.Length: > 0, Appearance: Appearance.Normal } check)
            {
                var need = check.GetPreferredSize(new Size(check.Width, 0));
                if (need.Width > check.Width + 1 || need.Height > check.Height + 1)
                    errors.Add($"{page.DeviceDpi} DPI {tool} 체크박스 문구 잘림 {check.Text} {need}/{check.Size}");
            }
            if (control is TabControl { TabCount: > 1 } tabs && tabs.TabPages.Cast<TabPage>().Any(p => p.Text is "입력" or "상세 입력"))
            {
                Equal(tabs.ItemSize.Height, DesktopTheme.Px(tabs, DesktopTheme.TabHeight), "입력 탭 높이");
                Equal(tabs.Padding.X, DesktopTheme.Px(tabs, 16), "입력 탭 간격");
            }
            if (control is DisclosureHeader { Summary: { Visible: true } summary } header)
            {
                Equal(summary.Top + summary.Height / 2, header.Height / 2, "세부 조건 중심");
                if (!header.ClientRectangle.Contains(summary.Bounds)) errors.Add($"{tool} 요약 넘침");
            }
            if (control is TableLayoutPanel table)
            {
                foreach (var caption in table.Controls.OfType<Label>().Where(l => l.Visible && l.GetType().Name == "FieldLabel"))
                {
                    var rowIndex = table.GetPositionFromControl(caption).Row;
                    if (rowIndex >= 0 && table.GetControlFromPosition(1, rowIndex) is { Visible: true } field)
                        Equal(caption.Top + caption.Height / 2, 
                            // A text box is lowered inside its field so that the letters are in the middle.
                            field.Top + field.Height / 2 - (field is TextBox or UpDownBase && DesktopTheme.CustomColors ? CenteredText.EditShift(field) : 0),
                            "행 라벨과 편집기 중심");
                }
                foreach (var row in table.Controls.OfType<ReferenceField>().Where(f => f.Visible)
                             .GroupBy(f => table.GetPositionFromControl(f).Row))
                {
                    var frames = row.Select(f => f.GetControlFromPosition(0, 1)!)
                        .Select(c => c.RectangleToScreen(c.ClientRectangle)).ToArray();
                    foreach (var f in frames)
                    {
                        Equal(f.Top, frames[0].Top, "입력 위");
                        Equal(f.Bottom, frames[0].Bottom, "입력 아래");
                    }
                }
            }
            if (control is not FacilityInputLayout.CardColumns columns) continue;
            var cards = columns.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
            if (cards.Length == 0) continue;
            var gap = DesktopTheme.Px(columns, 8);
            if (columns.Parent is { } parent)
            {
                foreach (var diagram in parent.Controls.OfType<RoundedGroupBox>().Where(c => c.Visible && c.Text == "시설 개요"))
                {
                    Equal(columns.Left, diagram.Left, "도면·조건 왼쪽");
                    Equal(columns.Right, diagram.Right, "도면·조건 오른쪽");
                }
            }
            Equal(cards.Min(c => c.Left), 0, "카드 왼쪽");
            Equal(cards.Max(c => c.Right), columns.ClientSize.Width, "카드 오른쪽");
            var right = -gap;
            foreach (var stack in cards.GroupBy(c => c.Left).OrderBy(g => g.Key))
            {
                Equal(stack.Key - right, gap, "열 간격");
                right = stack.First().Right;
                var bottom = -gap;
                foreach (var card in stack.OrderBy(c => c.Top))
                {
                    Equal(card.Top - bottom, gap, "카드 간격");
                    bottom = card.Bottom;
                    foreach (Control child in card.Controls)
                        if (child.Visible && !card.ClientRectangle.Contains(child.Bounds)) errors.Add($"{tool} {card.Text} 넘침");
                }
            }
        }
    }
}

internal sealed partial class WorkspaceWindow
{
    internal void CheckWorkspaceAlignment(List<string> errors)
    {
        if (tabStrip.Visible && Math.Abs(tabStrip.Left - content.Left) > 1)
            errors.Add($"{DeviceDpi} DPI 탭 구분선 시작 위치");
        if (sidebar.Visible)
        {
            if (!sidebar.AlignedHeader)
                errors.Add($"{DeviceDpi} DPI 결과 제목과 본문 왼쪽");
        }
    }

    internal void CheckEmptyButtons(List<string> errors)
    {
        foreach (var target in SnapshotTargets())
        {
            var tool = target.Title;
            ShowToolEmpty(typeof(WorkspaceWindow).Assembly.GetType($"Khcm.Desktop.{target.Name}", true)!);
            CheckWorkspaceAlignment(errors);
            var buttons = DesktopTheme.Descendants(toolEmpty).OfType<RoundedButton>().ToArray();
            if (buttons.Length != 2 || Math.Abs(buttons[0].Top - buttons[1].Top) > 1 ||
                Math.Abs(buttons[0].Bottom - buttons[1].Bottom) > 1 || !buttons[0].Font.Equals(buttons[1].Font))
                errors.Add($"{DeviceDpi} DPI {tool} 빈 화면 버튼 정렬");
        }
    }
}
