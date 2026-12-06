namespace Khcm.Desktop;

// Top menu bar and its drop-downs in the theme colours: hover and open items get a lavender rounded
// fill with no border instead of the system blue box (user request 2026-11-29).
internal sealed class MenuRenderer(bool overflow = false) : ToolStripProfessionalRenderer(new Colors())
{
    internal Action<ToolStripItem, int>? OverflowTextPosition { get; set; }

    internal static int OverflowTextInset(ToolStrip strip) => DesktopTheme.Px(strip, 29);
    private static int OverflowRightInset(ToolStrip strip, ToolStripItem item) =>
        DesktopTheme.Px(strip, item is ToolStripDropDownItem { HasDropDownItems: true } ? 23 : 10);

    internal static int OverflowItemWidth(ToolStrip strip, ToolStripItem item) =>
        OverflowTextInset(strip) + TextRenderer.MeasureText(item.Text, item.Font).Width + OverflowRightInset(strip, item);

    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        if (!overflow) { base.OnRenderItemImage(e); return; }
        var bounds = e.ImageRectangle;
        bounds.X = DesktopTheme.Px(e.ToolStrip, 8);
        base.OnRenderItemImage(new ToolStripItemImageRenderEventArgs(e.Graphics, e.Item, e.Image, bounds));
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (overflow) OnRenderMenuItemBackground(e);
        else base.OnRenderButtonBackground(e);
    }

    protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (overflow) OnRenderMenuItemBackground(e);
        else base.OnRenderDropDownButtonBackground(e);
    }

    protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (!overflow) { base.OnRenderSplitButtonBackground(e); return; }
        OnRenderMenuItemBackground(e);
        var item = (ToolStripSplitButton)e.Item;
        DrawArrow(new ToolStripArrowRenderEventArgs(e.Graphics, item, item.DropDownButtonBounds,
            item.Enabled ? DesktopTheme.Muted : DesktopTheme.DisabledText, ArrowDirection.Down));
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected && !e.Item.Pressed) return;
        var topLevel = e.Item.Owner is MenuStrip;
        var bounds = new Rectangle(Point.Empty, e.Item.Size);
        bounds = topLevel ? Rectangle.Inflate(bounds, -1, -DesktopTheme.Px(e.ToolStrip, 3)) : Rectangle.FromLTRB(3, 1, bounds.Width - 3, bounds.Height - 1);
        if (!e.Item.Enabled) return;
        var fill = e.Item.Pressed && topLevel ? DesktopTheme.AccentTint : DesktopTheme.Hover;
        DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(e.ToolStrip, 6), fill, fill);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (overflow)
        {
            var bounds = e.TextRectangle;
            var textLeft = OverflowTextInset(e.ToolStrip);
            bounds.X = textLeft;
            bounds.Width = Math.Max(0, e.Item.Width - textLeft - OverflowRightInset(e.ToolStrip, e.Item));
            var ink = e.Item.Enabled ? DesktopTheme.Text : DesktopTheme.DisabledText;
            if (Glyphs.ForCommand(e.Item.Text) == "batch")
            {
                var size = DesktopTheme.Px(e.ToolStrip, 16);
                Glyphs.Draw(e.Graphics, "batch", new RectangleF(DesktopTheme.Px(e.ToolStrip, 8),
                    bounds.Top + (bounds.Height - size) / 2f, size, size), ink);
            }
            OverflowTextPosition?.Invoke(e.Item, e.Item.Bounds.Left + bounds.Left);
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, bounds, ink,
                (e.TextFormat & ~(TextFormatFlags.HorizontalCenter | TextFormatFlags.Right)) | TextFormatFlags.Left);
            return;
        }
        if (e.Item.Enabled) e.TextColor = e.Item.Selected || e.Item.Pressed ? DesktopTheme.AccentText : DesktopTheme.Text;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = e.Item?.Enabled == false ? DesktopTheme.DisabledText : DesktopTheme.Muted;
        base.OnRenderArrow(e);
    }

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color MenuItemSelected => DesktopTheme.Hover;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuBorder => DesktopTheme.Border;
        public override Color MenuItemSelectedGradientBegin => DesktopTheme.Hover;
        public override Color MenuItemSelectedGradientEnd => DesktopTheme.Hover;
        public override Color MenuItemPressedGradientBegin => DesktopTheme.AccentTint;
        public override Color MenuItemPressedGradientMiddle => DesktopTheme.AccentTint;
        public override Color MenuItemPressedGradientEnd => DesktopTheme.AccentTint;
        public override Color MenuStripGradientBegin => DesktopTheme.Surface;
        public override Color MenuStripGradientEnd => DesktopTheme.Surface;
        public override Color ToolStripDropDownBackground => DesktopTheme.Surface;
        public override Color ImageMarginGradientBegin => DesktopTheme.Surface;
        public override Color ImageMarginGradientMiddle => DesktopTheme.Surface;
        public override Color ImageMarginGradientEnd => DesktopTheme.Surface;
        public override Color SeparatorDark => DesktopTheme.Divider;
        public override Color SeparatorLight => DesktopTheme.Surface;
        public override Color CheckBackground => DesktopTheme.AccentTint;
        public override Color CheckSelectedBackground => DesktopTheme.AccentTint;
        public override Color CheckPressedBackground => DesktopTheme.AccentTint;
        public override Color ButtonSelectedBorder => Color.Transparent;
    }
}
