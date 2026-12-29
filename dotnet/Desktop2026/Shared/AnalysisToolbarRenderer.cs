using System.Runtime.CompilerServices;

namespace Khcm.Desktop;

internal sealed class AnalysisToolbarRenderer(ToolStripButton? primary = null) : ToolStripSystemRenderer
{
    private readonly ConditionalWeakTable<ToolStripItem, ButtonMotion> motion = new();
    // WinForms forces ToolStripOverflow to inherit its toolbar's renderer.
    // Dispatch its paint calls to the same theme renderer used by other menus.
    internal MenuRenderer OverflowMenu { get; } = new(overflow: true);

    internal ToolStripButton? Primary => primary;

    // Soft accent shadow under the main command (reference: 0 2px 8px rgba(108,71,232,.35)).
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripOverflow)
        {
            OverflowMenu.DrawToolStripBackground(e);
            return;
        }
        base.OnRenderToolStripBackground(e);
        if (primary is not { Enabled: true, Placement: ToolStripItemPlacement.Main } ||
            primary.GetCurrentParent() != e.ToolStrip) return;
        var bounds = primary.Bounds;
        bounds.Height -= 2;
        DesktopTheme.DrawShadow(e.Graphics, bounds, bounds.Height / 2, DesktopTheme.Px(e.ToolStrip, 8),
            DesktopTheme.Px(e.ToolStrip, 2), DesktopTheme.Accent, 89); // grid-exempt: 선·글리프 내부 및 그림자
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripOverflow)
        {
            OverflowMenu.DrawToolStripBorder(e);
            return;
        }
        using var pen = new Pen(DesktopTheme.Border);
        e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripOverflow) OverflowMenu.DrawButtonBackground(e);
        else DrawButton(e.Graphics, e.Item);
    }
    protected override void OnRenderOverflowButtonBackground(ToolStripItemRenderEventArgs e)
    {
        var strip = e.ToolStrip;
        if (strip is null || !DesktopTheme.CustomColors)
        {
            base.OnRenderOverflowButtonBackground(e);
            return;
        }

        // WinForms stretches the native overflow hit target to the full height of the strip.
        // Paint inside the same padded display area as the other commands.
        var bounds = OverflowFace(strip);
        var item = e.Item;
        PaintButton(e.Graphics, item, strip, bounds, item.Selected ? 1 : 0, item.Pressed ? 1 : 0);
        var size = DesktopTheme.Px(strip, 16);
        Glyphs.Draw(e.Graphics, "more", new RectangleF(
            bounds.Left + (bounds.Width - size) / 2f, bounds.Top + (bounds.Height - size) / 2f, size, size),
            item.Enabled ? DesktopTheme.Muted : DesktopTheme.DisabledText);
    }

    internal static Rectangle OverflowFace(ToolStrip strip) => Rectangle.FromLTRB(
        DesktopTheme.Px(strip, 2), strip.DisplayRectangle.Top, // grid-exempt: 선·글리프 내부 및 그림자
        strip.OverflowButton.Width - DesktopTheme.Px(strip, 8), strip.DisplayRectangle.Bottom);

    protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripOverflow) OverflowMenu.DrawDropDownButtonBackground(e);
        else DrawButton(e.Graphics, e.Item);
    }
    protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.ToolStrip is ToolStripOverflow)
        {
            OverflowMenu.DrawSplitButton(e);
            return;
        }
        DrawButton(e.Graphics, e.Item);
        var button = (ToolStripSplitButton)e.Item;
        DrawArrow(new ToolStripArrowRenderEventArgs(e.Graphics, button, button.DropDownButtonBounds, Ink(button), ArrowDirection.Down));
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        if (Theme.IsDark && e.Item is ToolStripDropDownButton) e.ArrowColor = Ink(e.Item);
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        if (ToolbarActivity.Paint(e.Item, e.Graphics, e.ImageRectangle, Ink(e.Item))) return;
        if (e.ToolStrip is ToolStripOverflow) OverflowMenu.DrawItemImage(e);
        else base.OnRenderItemImage(e);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (ToolbarActivity.StillCaption(e.Item) is { } caption) e.Text = caption;
        if (e.ToolStrip is ToolStripOverflow)
        {
            OverflowMenu.DrawItemText(e);
            return;
        }
        if (e.Item is ToolStripButton or ToolStripDropDownButton or ToolStripSplitButton) e.TextColor = Ink(e.Item);
        CenteredText.Lower(e);
        base.OnRenderItemText(e);
    }

    private Color Ink(ToolStripItem item) => !item.Enabled ? DesktopTheme.DisabledText :
        item == primary ? Color.White : DesktopTheme.Text;

    private void DrawButton(Graphics graphics, ToolStripItem item)
    {
        var parent = item.GetCurrentParent();
        if (parent is null || parent is ToolStripDropDown) return;
        var bounds = new Rectangle(Point.Empty, item.Size);
        var interaction = motion.TryGetValue(item, out var value) ? value : null;
        var compression = interaction?.Pressed ?? (item.Pressed ? 1 : 0);
        var hover = interaction?.Hovered ?? (item.Selected ? 1 : 0);
        PaintButton(graphics, item, parent, bounds, hover, compression);
    }

    private void PaintButton(Graphics graphics, ToolStripItem item, ToolStrip parent, Rectangle bounds,
        double hover, double compression)
    {
        var active = item.Enabled && item == primary;
        var fill = active ? DesktopTheme.Blend(DesktopTheme.Accent, DesktopTheme.AccentDeep, compression * .12) :
            !item.Enabled ? DesktopTheme.DisabledFill :
            DesktopTheme.Blend(DesktopTheme.Blend(DesktopTheme.Surface, DesktopTheme.Hover, hover), DesktopTheme.AccentTint, compression);
        var border = active || item.Selected && item.Enabled ? DesktopTheme.Accent :
            item.Enabled ? DesktopTheme.InputBorder : DesktopTheme.DisabledBorder;
        // Pill buttons, as in the layout reference ("새 분석" and "분석 실행" filled with the accent).
        DesktopTheme.Round(graphics, bounds, bounds.Height / 2, fill, border);
        if (item.Selected && item.Enabled && (parent.Focused || parent.ContainsFocus))
            DesktopTheme.FocusRing(graphics, parent, bounds, active ? Color.White : null);
    }

    internal static ToolStripDropDownButton HandbookExamples()
    {
        var button = new ToolStripDropDownButton("편람 예제") { AutoToolTip = false };
        if (DesktopTheme.CustomColors)
            button.DropDown = new ToolStripDropDownMenu { Renderer = new MenuRenderer() };
        button.DropDownClosed += (_, _) =>
        {
            if (button.Owner?.FindForm() is not WorkspaceWindow { ActiveAnalysis: { } analysis } || analysis.IsDisposed)
                return;
            analysis.BeginInvoke(() =>
            {
                if (!analysis.IsDisposed && analysis.Visible && !analysis.ContainsFocus)
                    analysis.SelectNextControl(null, true, true, true, false);
            });
        };
        return button;
    }

    private static void PrepareAnalysisTip(ToolStrip strip, ToolStripItem run)
    {
        run.AutoToolTip = false;
        run.ToolTipText = "";
        run.AccessibleDescription = "분석 실행 (F5)";
        var tip = new MotionToolTip();
        var timer = new System.Windows.Forms.Timer { Interval = 400 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (!strip.Visible || !run.Enabled || !run.Available || run.GetCurrentParent() != strip ||
                !run.Bounds.Contains(strip.PointToClient(Control.MousePosition))) return;
            tip.Show("분석 실행 (F5)", strip, run.Bounds.Left, run.Bounds.Bottom + DesktopTheme.Px(strip, 4), 3000);
        };
        void Hide()
        {
            timer.Stop();
            tip.Hide(strip);
        }
        run.MouseEnter += (_, _) => timer.Start();
        run.MouseLeave += (_, _) => Hide();
        run.MouseDown += (_, _) => Hide();
        strip.VisibleChanged += (_, _) => { if (!strip.Visible) Hide(); };
        strip.Disposed += (_, _) => { timer.Dispose(); tip.Dispose(); };
    }

    internal static void Prepare(ToolStrip strip)
    {
        OrderCommands(strip);
        if (strip.Items.Cast<ToolStripItem>().FirstOrDefault(item => item is AnalysisRunButton) is { } run)
            PrepareAnalysisTip(strip, run);
        strip.AccessibleName = "분석 명령";
        strip.CanOverflow = true;
        strip.AutoSize = false;
        strip.Stretch = true;
        strip.Dock = DockStyle.Fill;
        strip.Padding = new Padding(DesktopTheme.Px(strip, 16), 0, DesktopTheme.Px(strip, 8), 0);
        var overflow = strip.OverflowButton;
        overflow.AccessibleName = "더 보기 명령";
        overflow.ToolTipText = overflow.AccessibleName;
        if (DesktopTheme.CustomColors)
        {
            // The native layout remeasures this item on every pass. Padding widens its preferred width.
            overflow.Padding = new Padding(DesktopTheme.Px(strip, 16), 0, DesktopTheme.Px(strip, 16), 0);
            var menu = overflow.DropDown;
            if (strip.Renderer is AnalysisToolbarRenderer renderer) menu.Renderer = renderer.OverflowMenu;
            var toolbarPadding = new Dictionary<ToolStripItem, Padding>();
            menu.Opening += (_, _) =>
            {
                if (menu.LayoutSettings is not FlowLayoutSettings flow) return;
                strip.SuspendLayout();
                try
                {
                    foreach (ToolStripItem item in strip.Items)
                    {
                        if (item.Placement != ToolStripItemPlacement.Overflow) continue;
                        flow.SetFlowBreak(item, true);
                        var extra = MenuRenderer.OverflowItemWidth(strip, item) - item.GetPreferredSize(Size.Empty).Width;
                        if (extra <= 0) continue;
                        toolbarPadding[item] = item.Padding;
                        var padding = item.Padding;
                        padding.Right += extra;
                        item.Padding = padding;
                    }
                }
                finally { strip.ResumeLayout(); }
            };
            menu.Closed += (_, _) =>
            {
                strip.SuspendLayout();
                try
                {
                    foreach (var (item, padding) in toolbarPadding)
                        item.Padding = padding;
                    toolbarPadding.Clear();
                }
                finally { strip.ResumeLayout(); }
            };
        }
        strip.Layout += (_, _) => LayoutOverflow(strip);
        LayoutOverflow(strip);
        if (!DesktopTheme.CustomColors) return;
        strip.BackColor = DesktopTheme.Surface;
        foreach (ToolStripItem item in strip.Items)
        {
            // The divider line is centred in the separator: the button before it already keeps 6px on its right,
            // so the separator keeps the same 6px before the next button (user request 2026-11-30).
            if (item is ToolStripSeparator)
            {
                item.Margin = new Padding(0, 0, DesktopTheme.Px(strip, 8), 0);
                continue;
            }
            item.Margin = new Padding(0, 0, DesktopTheme.Px(strip, 8), 0);
            item.Padding = new Padding(DesktopTheme.Px(strip, 8), 0, DesktopTheme.Px(strip, 8), 0);
            var primaryItem = strip.Renderer is AnalysisToolbarRenderer { Primary: { } main } && item == main;
            if (Glyphs.ForCommand(item.Text) is { } glyph && item is (ToolStripButton or ToolStripDropDownButton or ToolStripSplitButton))
            {
                var size = DesktopTheme.Px(strip, 16);
                strip.ImageScalingSize = new Size(size, size);
                var icon = Glyphs.Bitmap(glyph, size, primaryItem ? Color.White : DesktopTheme.Muted);
                item.Image = icon;
                item.Disposed += (_, _) => icon.Dispose();
                item.ImageScaling = ToolStripItemImageScaling.None;
                item.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
                item.TextImageRelation = TextImageRelation.ImageBeforeText;
            }
            if (strip.Renderer is not AnalysisToolbarRenderer renderer) continue;
            renderer.motion.Add(item, new ButtonMotion(item, strip));
            // The main command is bold in the canvas. Set the font before layout so the button is measured with it.
            if (item == renderer.Primary)
            {
                var bold = new Font(strip.Font, FontStyle.Bold);
                item.Font = bold;
                item.Disposed += (_, _) => bold.Dispose();
            }
        }
        // A horizontal ToolStrip stretches item height to its available display area.
        strip.Padding = new Padding(strip.Padding.Left, DesktopTheme.Px(strip, 8), strip.Padding.Right, DesktopTheme.Px(strip, 8));
    }

    private static readonly string[] commandOrder =
        ["새 분석", "파일 열기", "저장", "다른 이름으로 저장", "편람 예제", "분석 실행",
            Program.ConvertKhcsCommand, "분석지 내보내기", "결과 CSV", "일괄 분석"];

    private static void OrderCommands(ToolStrip strip)
    {
        var commands = strip.Items.Cast<ToolStripItem>().Where(item => item is not ToolStripSeparator)
            .OrderBy(item =>
            {
                var rank = Array.IndexOf(commandOrder, item.Text);
                return rank < 0 ? 11 : rank * 2;
            }).ToArray();
        var rules = strip.Items.OfType<ToolStripSeparator>().ToArray();
        var divider = rules.FirstOrDefault() ?? (commands.Any(command => command.Text == "저장") ? new ToolStripSeparator() : null);
        strip.SuspendLayout();
        try
        {
            foreach (ToolStripItem item in strip.Items.Cast<ToolStripItem>().ToArray()) strip.Items.Remove(item);
            foreach (var command in commands)
            {
                if (divider is not null && command.Text is "편람 예제" or "분석 실행")
                {
                    strip.Items.Add(divider);
                    divider = null;
                }
                strip.Items.Add(command);
            }
            foreach (var rule in rules.Where(rule => rule.Owner is null)) rule.Dispose();
        }
        finally { strip.ResumeLayout(false); }
    }

    private static readonly string[] overflowOrder =
        ["일괄 분석", "결과 CSV", Program.ConvertKhcsCommand, "편람 예제",
            "다른 이름으로 저장", "저장", "파일 열기"];

    private static int OverflowRank(ToolStripItem item)
    {
        var rank = Array.IndexOf(overflowOrder, item.Text);
        return rank < 0 ? 5 : rank < 3 ? rank * 2 : (rank + 1) * 2;
    }

    private static void LayoutOverflow(ToolStrip strip)
    {
        var items = strip.Items.Cast<ToolStripItem>().Where(item => item.Available).ToArray();
        var candidates = items.Where(item => item is not ToolStripSeparator &&
                item.Text is not ("새 분석" or "분석 실행" or "분석지 내보내기"))
            .Reverse().OrderBy(OverflowRank);
        static int Width(ToolStripItem item) =>
            (item.AutoSize ? item.GetPreferredSize(Size.Empty).Width : item.Width) + item.Margin.Horizontal;

        var available = strip.DisplayRectangle.Width;
        var remaining = items.Sum(Width);
        var moved = new HashSet<ToolStripItem>();
        var overflow = strip.OverflowButton;
        if (remaining > available)
        {
            available -= (overflow.AutoSize ? overflow.GetPreferredSize(strip.DisplayRectangle.Size).Width : overflow.Width)
                + overflow.Margin.Horizontal;
            foreach (var item in candidates)
            {
                moved.Add(item);
                remaining -= Width(item);
                if (remaining <= available) break;
            }
        }

        strip.SuspendLayout();
        try
        {
            foreach (var item in items)
            {
                var placement = moved.Contains(item) ? ToolStripItemOverflow.Always : ToolStripItemOverflow.Never;
                if (item.Overflow != placement) item.Overflow = placement;
            }
        }
        finally { strip.ResumeLayout(false); }
    }

    private sealed class ButtonMotion
    {
        private readonly MotionClock hover, press;
        private readonly ToolStripItem item;
        private double hoverFrom, hoverTo, pressFrom, pressTo;

        internal ButtonMotion(ToolStripItem item, ToolStrip owner)
        {
            this.item = item;
            hover = new MotionClock(item.Invalidate, animateTabs: true, owner: owner);
            press = new MotionClock(item.Invalidate, animateTabs: true, owner: owner);
            item.MouseEnter += (_, _) => SetHover(1);
            item.MouseLeave += (_, _) => { SetHover(0); SetPress(0); };
            item.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) SetPress(1); };
            item.MouseUp += (_, _) => SetPress(0);
            item.Disposed += (_, _) => { hover.Dispose(); press.Dispose(); };
        }

        internal double Hovered => hoverFrom + (hoverTo - hoverFrom) * hover.At(MotionClock.Short, 0, MotionClock.Out);
        internal double Pressed => pressFrom + (pressTo - pressFrom) * press.At(MotionClock.Short, 0, MotionClock.Out);

        private void SetHover(double target)
        {
            hoverFrom = Hovered;
            hoverTo = target;
            hover.Start(MotionClock.Short);
            item.Invalidate();
        }

        private void SetPress(double target)
        {
            pressFrom = Pressed;
            pressTo = target;
            press.Start(MotionClock.Short);
            item.Invalidate();
        }
    }
}
