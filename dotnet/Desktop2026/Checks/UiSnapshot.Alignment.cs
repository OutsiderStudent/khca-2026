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
            if (control is DisclosureHeader { Summary: { Visible: true } summary } header)
            {
                Equal(summary.Top + summary.Height / 2, header.Height / 2, "세부 조건 중심");
                if (!header.ClientRectangle.Contains(summary.Bounds)) errors.Add($"{tool} 요약 넘침");
            }
            if (control is TableLayoutPanel table)
            {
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
    internal void CheckEmptyButtons(string tool, List<string> errors)
    {
        var buttons = DesktopTheme.Descendants(toolEmpty).OfType<RoundedButton>().ToArray();
        if (buttons.Length != 2 || Math.Abs(buttons[0].Top - buttons[1].Top) > 1 ||
            Math.Abs(buttons[0].Bottom - buttons[1].Bottom) > 1 || !buttons[0].Font.Equals(buttons[1].Font))
            errors.Add($"{DeviceDpi} DPI {tool} 빈 화면 버튼 정렬");
    }
}
