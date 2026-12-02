namespace Khcm.Desktop;

// Tabs at the bottom of the workspace, one per open analysis of the current tool, like worksheet tabs
// (user request 2026-12-01). Each tab has its own × button; the middle button also closes a tab; "+" starts a new
// analysis; a tab can be dragged to another place. The workspace handles Ctrl+W and Ctrl+Page Up / Ctrl+Page Down.
internal sealed class DocumentTabStrip : Control
{
    internal sealed record Tab(object Key, string Title, bool Dirty, bool Active);

    private readonly SlidingTabPill pill;
    private Tab[] tabs = [];
    private Rectangle[] bounds = [], closes = [];
    private Rectangle plus;
    private int hover = -1, hoverClose = -1, pressed = -1;
    private bool hoverPlus, dragging;
    private Point pressPoint;

    internal event Action<object>? Selected, CloseRequested;
    internal event Action<object, int>? Moved;
    internal event Action? NewRequested;

    internal DocumentTabStrip()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint, true);
        pill = new SlidingTabPill(this);
        Dock = DockStyle.Bottom;
        AccessibleName = "열린 분석 탭";
        AccessibleDescription = "이전 분석은 Ctrl+Page Up, 다음 분석은 Ctrl+Page Down";
        AccessibleRole = AccessibleRole.PageTabList;
        TabStop = false;
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Height = Math.Max(DesktopTheme.Px(this, 32), Font.Height + DesktopTheme.Px(this, 14));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Height = Math.Max(DesktopTheme.Px(this, 32), Font.Height + DesktopTheme.Px(this, 14));
    }

    internal void SetTabs(IReadOnlyList<Tab> items)
    {
        if (items.SequenceEqual(tabs)) return;
        var previous = tabs.FirstOrDefault(tab => tab.Active)?.Key;
        tabs = items.ToArray();
        AccessibleDescription = string.Join(", ", tabs.Select(tab => tab.Title + (tab.Active ? " (선택됨)" : "")));
        Arrange();
        pill.MoveTo(ActiveBounds(), animate: previous is not null && !Equals(previous, tabs.FirstOrDefault(tab => tab.Active)?.Key));
        Invalidate();
    }

    private Rectangle ActiveBounds()
    {
        var index = Array.FindIndex(tabs, tab => tab.Active);
        return index >= 0 ? Rectangle.Inflate(bounds[index], -1, -2) : Rectangle.Empty;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange();
    }

    private void Arrange()
    {
        var gap = DesktopTheme.Px(this, 2);
        var left = DesktopTheme.Px(this, 8);
        var plusWidth = DesktopTheme.Px(this, 30);
        var available = Math.Max(0, Width - left - plusWidth - DesktopTheme.Px(this, 12));
        var widths = tabs.Select(tab => Math.Min(DesktopTheme.Px(this, 230),
            TextRenderer.MeasureText(Label(tab), Font).Width + DesktopTheme.Px(this, 46))).ToArray();
        // Shrink every tab alike when they do not fit, down to a readable minimum.
        var total = widths.Sum() + gap * Math.Max(0, widths.Length - 1);
        if (total > available && widths.Length > 0)
        {
            var each = Math.Max(DesktopTheme.Px(this, 84), (available - gap * (widths.Length - 1)) / widths.Length);
            widths = widths.Select(width => Math.Min(width, each)).ToArray();
        }
        bounds = new Rectangle[tabs.Length];
        closes = new Rectangle[tabs.Length];
        var top = DesktopTheme.Px(this, 1);
        var height = Height - top - DesktopTheme.Px(this, 4);
        var x = left;
        var box = DesktopTheme.Px(this, 18);
        for (var i = 0; i < tabs.Length; i++)
        {
            bounds[i] = new Rectangle(x, top, widths[i], height);
            closes[i] = new Rectangle(bounds[i].Right - box - DesktopTheme.Px(this, 6), top + (height - box) / 2, box, box);
            x += widths[i] + gap;
        }
        plus = new Rectangle(x + DesktopTheme.Px(this, 2), top + (height - DesktopTheme.Px(this, 24)) / 2,
            DesktopTheme.Px(this, 26), DesktopTheme.Px(this, 24));
    }

    private static string Label(Tab tab) => tab.Dirty ? tab.Title + " *" : tab.Title;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var background = DesktopTheme.CustomColors ? DesktopTheme.Background : SystemColors.Control;
        g.Clear(background);
        using (var line = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Border : SystemColors.ControlDark))
            g.DrawLine(line, 0, 0, Width, 0);
        pill.MoveTo(ActiveBounds(), animate: false);
        var moving = pill.Bounds;
        for (var i = 0; i < tabs.Length; i++)
        {
            var rect = Rectangle.Inflate(bounds[i], -1, -2);
            var fill = i == hover
                ? DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight
                : background;
            DesktopTheme.Round(g, rect, rect.Height / 2, fill, DesktopTheme.CustomColors ? DesktopTheme.InputBorder : SystemColors.ControlDark);
        }
        var accent = DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.Highlight;
        DesktopTheme.Round(g, moving, moving.Height / 2, accent, accent);
        for (var i = 0; i < tabs.Length; i++)
        {
            var tab = tabs[i];
            var rect = bounds[i];
            var text = new Rectangle(rect.X + DesktopTheme.Px(this, 10), rect.Y, closes[i].X - rect.X - DesktopTheme.Px(this, 12), rect.Height);
            var overPill = moving.Contains(text.Left + text.Width / 2, text.Top + text.Height / 2);
            var ink = overPill ? (DesktopTheme.CustomColors ? Color.White : SystemColors.HighlightText) :
                DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.ControlText;
            TextRenderer.DrawText(g, Label(tab), Font, text, ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            var close = closes[i];
            if (i == hoverClose)
                DesktopTheme.Round(g, close, DesktopTheme.Px(this, 4), DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight,
                    DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight);
            var closeOnPill = moving.Contains(close.Left + close.Width / 2, close.Top + close.Height / 2);
            using var cross = new Pen(i == hoverClose ? DesktopTheme.Text : closeOnPill ? (DesktopTheme.CustomColors ? Color.White : SystemColors.HighlightText) :
                DesktopTheme.CustomColors ? DesktopTheme.Muted : SystemColors.GrayText,
                Math.Max(1.2f, DesktopTheme.Px(this, 1) * 1.4f));
            var inset = close.Width * .32f;
            g.DrawLine(cross, close.X + inset, close.Y + inset, close.Right - inset, close.Bottom - inset);
            g.DrawLine(cross, close.Right - inset, close.Y + inset, close.X + inset, close.Bottom - inset);
        }
        if (hoverPlus)
            DesktopTheme.Round(g, plus, DesktopTheme.Px(this, 5), DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight,
                DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight);
        using var plusPen = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.ControlText, Math.Max(1.4f, DesktopTheme.Px(this, 1) * 1.6f));
        var c = new PointF(plus.X + plus.Width / 2f, plus.Y + plus.Height / 2f);
        var arm = DesktopTheme.Px(this, 5);
        g.DrawLine(plusPen, c.X - arm, c.Y, c.X + arm, c.Y);
        g.DrawLine(plusPen, c.X, c.Y - arm, c.X, c.Y + arm);
    }

    private int TabAt(Point point) => Array.FindIndex(bounds, rect => rect.Contains(point));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (pressed >= 0 && e.Button == MouseButtons.Left &&
            (dragging || Math.Abs(e.X - pressPoint.X) > DesktopTheme.Px(this, 6)))
        {
            dragging = true;
            Cursor = Cursors.SizeWE;
            var over = TabAt(new Point(e.X, bounds.Length > 0 ? bounds[0].Y + 2 : e.Y));
            if (over >= 0 && over != pressed)
            {
                Moved?.Invoke(tabs[pressed].Key, over);
                pressed = over;
            }
            return;
        }
        var index = TabAt(e.Location);
        var onClose = index >= 0 && closes[index].Contains(e.Location) ? index : -1;
        var onPlus = plus.Contains(e.Location);
        if (index == hover && onClose == hoverClose && onPlus == hoverPlus) return;
        hover = index;
        hoverClose = onClose;
        hoverPlus = onPlus;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = hoverClose = -1;
        hoverPlus = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var index = TabAt(e.Location);
        if (e.Button == MouseButtons.Left && index >= 0 && !closes[index].Contains(e.Location))
        {
            pressed = index;
            pressPoint = e.Location;
            Selected?.Invoke(tabs[index].Key);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var wasDragging = dragging;
        pressed = -1;
        dragging = false;
        Cursor = Cursors.Default;
        if (wasDragging) return;
        var index = TabAt(e.Location);
        if (e.Button == MouseButtons.Middle && index >= 0) CloseRequested?.Invoke(tabs[index].Key);
        else if (e.Button == MouseButtons.Left && index >= 0 && closes[index].Contains(e.Location)) CloseRequested?.Invoke(tabs[index].Key);
        else if (e.Button == MouseButtons.Left && plus.Contains(e.Location)) NewRequested?.Invoke();
    }
}
