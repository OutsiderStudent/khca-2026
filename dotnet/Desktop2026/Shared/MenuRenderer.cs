namespace Khcm.Desktop;

// Top menu bar and its drop-downs in the theme colours: hover and open items get a lavender rounded
// fill with no border instead of the system blue box (user request 2026-11-29).
internal sealed class MenuRenderer(bool overflow = false) : ToolStripProfessionalRenderer(new Colors())
{
    internal static ContextMenuStrip Context()
    {
        var menu=new ContextMenuStrip();
        if(!DesktopTheme.CustomColors || SystemInformation.HighContrast) return menu;
        var renderer=new MenuRenderer();
        menu.Renderer=renderer;
        // Several menus are rebuilt on every click, including nested lane choices.
        menu.Opening+=(_,_)=>StylePopup(menu,menu.SourceControl?.Font ?? menu.Font,renderer);
        return menu;
    }

    private static void StylePopup(ToolStripDropDownMenu popup,Font font,MenuRenderer renderer)
    {
        popup.Renderer=renderer;
        popup.Font=font;
        popup.BackColor=DesktopTheme.Surface;
        popup.ShowImageMargin=false;
        popup.ShowCheckMargin=popup.Items.OfType<ToolStripMenuItem>().Any(i=>i.Checked || i.CheckOnClick);
        foreach(var item in popup.Items.OfType<ToolStripMenuItem>())
        {
            item.Padding=new Padding(DesktopTheme.Px(popup,4),DesktopTheme.Px(popup,6),DesktopTheme.Px(popup,4),DesktopTheme.Px(popup,6));
            if(item.HasDropDownItems && item.DropDown is ToolStripDropDownMenu child) StylePopup(child,font,renderer);
        }
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        if(e.ToolStrip is not ToolStripDropDownMenu { ShowCheckMargin:true } || SystemInformation.HighContrast)
        { base.OnRenderItemCheck(e); return; }
        var rect=e.ImageRectangle;
        using var pen=new Pen(DesktopTheme.Accent,Math.Max(2,rect.Width/8f));
        var previous=e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.DrawLines(pen,new PointF[] { new(rect.Left+2,rect.Top+rect.Height*.5f),
            new(rect.Left+rect.Width*.4f,rect.Top+rect.Height*.75f),new(rect.Right-2,rect.Top+rect.Height*.25f) });
        e.Graphics.SmoothingMode=previous;
    }

    internal Action<ToolStripItem, int>? OverflowTextPosition { get; set; }

    internal static int OverflowTextInset(ToolStrip strip) => DesktopTheme.Px(strip, 32);
    private static int OverflowRightInset(ToolStrip strip, ToolStripItem item) =>
        DesktopTheme.Px(strip, item is ToolStripDropDownItem { HasDropDownItems: true } ? 23 : 10);

    internal static int OverflowItemWidth(ToolStrip strip, ToolStripItem item) =>
        OverflowTextInset(strip) + TextRenderer.MeasureText(item.Text, item.Font).Width + OverflowRightInset(strip, item);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ToolStripDropDown, PopupAppearance> Popups = new();

    protected override void Initialize(ToolStrip toolStrip)
    {
        base.Initialize(toolStrip);
        if (toolStrip is ToolStripDropDown popup)
            Popups.GetValue(popup, dropdown => new PopupAppearance(dropdown));
    }

    protected override void InitializeItem(ToolStripItem item)
    {
        base.InitializeItem(item);
        if (item is not ToolStripDropDownItem dropdown) return;
        dropdown.DropDownOpening -= AttachPopup;
        dropdown.DropDownOpening += AttachPopup;
    }

    private static void AttachPopup(object? sender, EventArgs e)
    {
        if (sender is ToolStripDropDownItem dropdown)
            Popups.GetValue(dropdown.DropDown, popup => new PopupAppearance(popup));
    }

    private sealed class PopupAppearance
    {
        private readonly ToolStripDropDown popup;
        private readonly MotionClock motion;
        private Point target;
        private int slide;

        internal PopupAppearance(ToolStripDropDown popup)
        {
            this.popup = popup;
            motion = new MotionClock(DrawFrame, animateTabs: true, owner: popup);
            popup.Opened += Open;
            popup.Closed += (_, _) => popup.Opacity = 1;
            popup.Disposed += (_, _) => motion.Dispose();
        }

        private void Open(object? sender, EventArgs e)
        {
            if (!MotionClock.Allowed) return;
            target = popup.Location;
            var work = Screen.FromControl(popup).WorkingArea;
            slide = Math.Min(DesktopTheme.Px(popup, 4), Math.Max(0, target.Y - work.Top));
            motion.Start(MotionClock.Short);
            DrawFrame();
        }

        private void DrawFrame()
        {
            if (!popup.Visible || popup.IsDisposed) return;
            var progress = motion.At(MotionClock.Short, 0, MotionClock.Out);
            popup.Opacity = .60 + .40 * progress;
            var position = new Point(target.X, target.Y - (int)Math.Round(slide * (1 - progress)));
            if (popup.Location != position) popup.Location = position;
        }
    }

    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        if (!overflow || e.ToolStrip is not { } strip) { base.OnRenderItemImage(e); return; }
        var bounds = e.ImageRectangle;
        bounds.X = DesktopTheme.Px(strip, 8);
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
        if (e.ToolStrip is not { } strip || !e.Item.Selected && !e.Item.Pressed) return;
        var topLevel = e.Item.Owner is MenuStrip;
        var bounds = new Rectangle(Point.Empty, e.Item.Size);
        bounds = topLevel ? Rectangle.Inflate(bounds, -1, -DesktopTheme.Px(strip, 3)) : Rectangle.FromLTRB(3, 1, bounds.Width - 3, bounds.Height - 1); // grid-exempt: 선·글리프 내부 및 그림자
        if (!e.Item.Enabled) return;
        var fill = e.Item.Pressed && topLevel ? DesktopTheme.AccentTint : DesktopTheme.Hover;
        DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(strip, 6), fill, fill); // grid-exempt: 선·글리프 내부 및 그림자
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (overflow && e.ToolStrip is { } strip)
        {
            var bounds = e.TextRectangle;
            var textLeft = OverflowTextInset(strip);
            bounds.X = textLeft;
            bounds.Width = Math.Max(0, e.Item.Width - textLeft - OverflowRightInset(strip, e.Item));
            var ink = e.Item.Enabled ? DesktopTheme.Text : DesktopTheme.DisabledText;
            OverflowTextPosition?.Invoke(e.Item, e.Item.Bounds.Left + bounds.Left);
            CenteredText.Draw(e.Graphics, e.Text, e.TextFont, bounds, ink,
                (e.TextFormat & ~(TextFormatFlags.HorizontalCenter | TextFormatFlags.Right)) | TextFormatFlags.Left);
            return;
        }
        if (e.Item.Owner is ToolStripDropDownMenu)
        {
            // The native text rectangle keeps its own height at the top of a padded item.
            e.TextRectangle = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
            e.TextFormat = e.TextFormat & ~TextFormatFlags.Bottom | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        }
        if (e.Item.Enabled) e.TextColor = e.Item.Selected || e.Item.Pressed ? DesktopTheme.AccentText : DesktopTheme.Text;
        CenteredText.Lower(e);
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
