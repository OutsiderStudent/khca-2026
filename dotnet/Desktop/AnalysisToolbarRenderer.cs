namespace Khcm.Desktop;

internal sealed class AnalysisToolbarRenderer(ToolStripButton primary) : ToolStripSystemRenderer
{
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) =>
        DrawButton(e.Graphics, e.Item);

    protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
    {
        var button = (ToolStripSplitButton)e.Item;
        DrawButton(e.Graphics, button);
        var arrow = button.DropDownButtonBounds;
        using var divider = new Pen(BorderColor(button));
        var separator = button.RightToLeft == RightToLeft.Yes ? arrow.Right - 1 : arrow.Left;
        e.Graphics.DrawLine(divider, separator, 4, separator, button.Height - 5);
        DrawArrow(new ToolStripArrowRenderEventArgs(e.Graphics, button, arrow, TextColor(button), ArrowDirection.Down));
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item is ToolStripButton or ToolStripSplitButton)
            e.TextColor = TextColor(e.Item);
        base.OnRenderItemText(e);
    }

    private void DrawButton(Graphics graphics, ToolStripItem item) =>
        RoundedChrome.Draw(graphics, new Rectangle(Point.Empty, item.Size),
            item.GetCurrentParent()?.DeviceDpi ?? 96, BackgroundColor(item), BorderColor(item));

    private Color BackgroundColor(ToolStripItem item)
    {
        if (!item.Enabled) return Color.FromArgb(244, 246, 248);
        if (item == primary)
            return item.Pressed ? Color.FromArgb(18, 60, 105) : item.Selected ? Color.FromArgb(24, 75, 131) : Color.FromArgb(29, 89, 153);
        if (item.Pressed || item is ToolStripButton { Checked: true }) return Color.FromArgb(213, 232, 249);
        return item.Selected ? Color.FromArgb(233, 242, 251) : Color.White;
    }

    private static Color BorderColor(ToolStripItem item) =>
        !item.Enabled ? Color.FromArgb(214, 220, 227) : item.Selected || item.Pressed || item is ToolStripButton { Checked: true }
            ? Color.FromArgb(74, 119, 166) : Color.FromArgb(163, 175, 190);

    private Color TextColor(ToolStripItem item) =>
        !item.Enabled ? Color.FromArgb(105, 116, 129) : item == primary ? Color.White : Color.FromArgb(24, 42, 62);
}
