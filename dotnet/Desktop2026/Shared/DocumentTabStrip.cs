namespace Khcm.Desktop;

// Tabs at the bottom of the workspace, one per open analysis of the current tool, like worksheet tabs
// (user request 2026-12-01). Each tab has its own × button; the middle button also closes a tab; "+" starts a new
// analysis; a tab can be dragged to another place. The workspace handles Ctrl+W and Ctrl+Page Up / Ctrl+Page Down.
internal sealed class DocumentTabStrip : Control
{
    internal sealed record Tab(object Key, string Title, bool Dirty, bool Active, string? Tool = null, string? Path = null, string? ToolTitle = null);

    private readonly SlidingTabPill pill;
    private readonly MotionClock stripMotion;
    private readonly MotionClock scrollMotion;
    private readonly MotionClock dirtyMarkMotion;
    private HashSet<object> fadingDirtyMarks = [];
    private Dictionary<object, Rectangle> previousBounds = [];
    private (string Label, Rectangle Bounds)[] closedTabs = [];
    private Tab[] tabs = [];
    private Rectangle[] bounds = [], closes = [];
    private Rectangle plus, viewport, previousButton, nextButton, listButton;
    private readonly MotionToolTip tips = new();
    private int scroll, maximumScroll, scrollFrom, scrollTo;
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
        stripMotion = new MotionClock(Invalidate, animateTabs: true, owner: this);
        scrollMotion = new MotionClock(ApplyScroll, animateTabs: true, owner: this);
        dirtyMarkMotion = new MotionClock(Invalidate, animateTabs: true, owner: this, sampleInCapture: true);
        Disposed += (_, _) => { stripMotion.Dispose(); scrollMotion.Dispose(); dirtyMarkMotion.Dispose(); };
        Dock = DockStyle.Bottom;
        AccessibleName = "열린 분석 탭";
        AccessibleDescription = "이전 분석은 Ctrl+Page Up, 다음 분석은 Ctrl+Page Down";
        AccessibleRole = AccessibleRole.PageTabList;
        TabStop = false;
        Disposed += (_, _) => tips.Dispose();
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
        var retained = items.Select(tab => tab.Key).ToHashSet();
        var sameTool = tabs.Any(tab => retained.Contains(tab.Key));
        var change = sameTool && (tabs.Any(tab => !retained.Contains(tab.Key)) ||
            items.Any(item => !tabs.Any(tab => Equals(tab.Key, item.Key))));
        if (change)
        {
            var current = StripProgress;
            var origins = tabs.Select((tab, index) => (Tab: tab, Bounds: PaintBounds(index, current))).ToArray();
            previousBounds = origins.Where(item => retained.Contains(item.Tab.Key)).ToDictionary(item => item.Tab.Key, item => item.Bounds);
            closedTabs = origins.Where(item => !retained.Contains(item.Tab.Key))
                .Select(item => (Label(item.Tab), item.Bounds)).ToArray();
            stripMotion.Start(MotionClock.Short);
        }
        else if (!sameTool)
        {
            previousBounds = [];
            closedTabs = [];
        }
        var addedDirtyMarks = items.Where(item => item.Dirty && tabs.Any(tab => Equals(tab.Key, item.Key) && !tab.Dirty))
            .Select(item => item.Key).ToHashSet();
        if (addedDirtyMarks.Count > 0)
        {
            fadingDirtyMarks = addedDirtyMarks;
            dirtyMarkMotion.Start(MotionClock.Short);
        }
        else fadingDirtyMarks.IntersectWith(retained);
        tabs = items.ToArray();
        AccessibleDescription = string.Join(", ", tabs.Select(tab => tab.Title + (tab.Active ? " (선택됨)" : "")));
        tips.Hide(this);
        Arrange(revealActive: true);
        pill.MoveTo(ActiveBounds(), animate: previous is not null && !Equals(previous, tabs.FirstOrDefault(tab => tab.Active)?.Key));
        Invalidate();
    }

    private double StripProgress => stripMotion.At(MotionClock.Short, 0, MotionClock.InOut);

    private Rectangle PaintBounds(int index, double progress)
    {
        var target = bounds[index];
        if (progress >= 1) return target;
        var start = previousBounds.TryGetValue(tabs[index].Key, out var old) ? old :
            new Rectangle(target.X, target.Y, 0, target.Height);
        int Mix(int a, int b) => (int)Math.Round(a + (b - a) * progress);
        return new Rectangle(Mix(start.Left, target.Left), target.Y, Math.Max(0, Mix(start.Width, target.Width)), target.Height);
    }

    private Rectangle CloseBounds(int index, Rectangle tab)
    {
        var close = closes[index];
        return new Rectangle(tab.Right - close.Width - DesktopTheme.Px(this, 6), close.Y, close.Width, close.Height);
    }

    private Rectangle ActiveBounds()
    {
        var index = Array.FindIndex(tabs, tab => tab.Active);
        return index >= 0 ? Rectangle.Inflate(bounds[index], -1, -2) : Rectangle.Empty;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange(revealActive: true);
    }

    private void Arrange(bool revealActive = false)
    {
        var gap = DesktopTheme.Px(this, 2);
        var left = DesktopTheme.Px(this, 8);
        var plusWidth = DesktopTheme.Px(this, 30);
        var available = Math.Max(0, ClientSize.Width - left - plusWidth - DesktopTheme.Px(this, 12));
        var minTextWidth = TextRenderer.MeasureText("가나다라마바사아", Font, Size.Empty, TabTextFlags).Width;
        var widths = tabs.Select(tab =>
        {
            var inset = DesktopTheme.Px(this, tab.Tool is null ? 36 : 54);
            return Math.Clamp(TextRenderer.MeasureText(Label(tab), Font, Size.Empty, TabTextFlags).Width + inset,
                Math.Min(DesktopTheme.Px(this, 240), Math.Max(DesktopTheme.Px(this, 116), minTextWidth + inset)),
                DesktopTheme.Px(this, 240));
        }).ToArray();
        var total = widths.Sum() + gap * Math.Max(0, widths.Length - 1);
        var top = DesktopTheme.Px(this, 1);
        var height = Height - top - DesktopTheme.Px(this, 4);
        var arrow = DesktopTheme.Px(this, 23);
        var overflow = total > available;
        var viewportWidth = overflow ? Math.Max(0, available - 3 * arrow) : total;
        viewport = new Rectangle(left, top, viewportWidth, height);
        maximumScroll = Math.Max(0, total - viewport.Width);
        if (revealActive && Array.FindIndex(tabs, tab => tab.Active) is var active && active >= 0)
        {
            var position = widths.Take(active).Sum() + gap * active;
            scroll = position < scroll ? position :
                position + widths[active] > scroll + viewport.Width ? position + widths[active] - viewport.Width : scroll;
        }
        scroll = Math.Clamp(scroll, 0, maximumScroll);
        scrollFrom = scrollTo = scroll;
        previousButton = overflow ? new Rectangle(viewport.Right, top, arrow, height) : Rectangle.Empty;
        nextButton = overflow ? new Rectangle(previousButton.Right, top, arrow, height) : Rectangle.Empty;
        listButton = overflow ? new Rectangle(nextButton.Right, top, arrow, height) : Rectangle.Empty;
        bounds = new Rectangle[tabs.Length];
        closes = new Rectangle[tabs.Length];
        var x = left - scroll;
        var box = DesktopTheme.Px(this, 18);
        for (var i = 0; i < tabs.Length; i++)
        {
            bounds[i] = new Rectangle(x, top, widths[i], height);
            closes[i] = new Rectangle(bounds[i].Right - box - DesktopTheme.Px(this, 6), top + (height - box) / 2, box, box);
            x += widths[i] + gap;
        }
        plus = new Rectangle((overflow ? listButton.Right : x) + DesktopTheme.Px(this, 2), top + (height - DesktopTheme.Px(this, 24)) / 2,
            DesktopTheme.Px(this, 26), DesktopTheme.Px(this, 24));
    }

    private static string Label(Tab tab) => tab.Dirty ? tab.Title + " *" : tab.Title;

    private const TextFormatFlags TabTextFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;

    private string ShortLabel(Tab tab, int width)
    {
        var label = Label(tab);
        bool Fits(string text) => TextRenderer.MeasureText(text, Font, Size.Empty, TabTextFlags).Width <= width;
        if (Fits(label)) return label;
        var parts = System.Globalization.StringInfo.ParseCombiningCharacters(tab.Title);
        var nearest = tabs.Where(other => other != tab)
            .Select(other => (Prefix: SharedStart(tab.Title, other.Title), Suffix: SharedEnd(tab.Title, other.Title)))
            .Where(other => other.Prefix > 0)
            .OrderByDescending(other => other.Prefix + other.Suffix)
            .FirstOrDefault();
        if (nearest.Prefix > 0)
        {
            var start = Array.FindLastIndex(parts, index => index <= nearest.Prefix);
            var end = Array.FindIndex(parts, index => index >= Math.Max(nearest.Prefix, tab.Title.Length - nearest.Suffix));
            if (end == -1) end = parts.Length;
            for (var keep = Math.Min(parts.Length, Math.Max(end, start + 8)); keep >= end && keep > start; keep--)
            {
                var tail = keep == parts.Length ? tab.Title.Length : parts[keep];
                var candidate = "…" + tab.Title[parts[start]..tail] + (keep < parts.Length ? "…" : "") + (tab.Dirty ? " *" : "");
                if (Fits(candidate)) return candidate;
            }
        }
        parts = System.Globalization.StringInfo.ParseCombiningCharacters(label);
        for (var count = parts.Length - 1; count > 0; count--)
        {
            var head = count / 3;
            var candidate = label[..parts[head]] + "…" + label[parts[parts.Length - (count - head)]..];
            if (Fits(candidate)) return candidate;
        }
        return "…";
    }

    private static int SharedStart(string first, string second)
    {
        var count = 0;
        while (count < Math.Min(first.Length, second.Length) && first[count] == second[count]) count++;
        return count;
    }

    private static int SharedEnd(string first, string second)
    {
        var count = 0;
        while (count < Math.Min(first.Length, second.Length) && first[^(count + 1)] == second[^(count + 1)]) count++;
        return count;
    }

    private void BrowseTabs()
    {
        var menu = new ContextMenuStrip { Renderer = new MenuRenderer() };
        foreach (var tab in tabs)
        {
            var item = new ToolStripMenuItem(Label(tab).Replace("&", "&&")) { Checked = tab.Active };
            item.Click += (_, _) => Selected?.Invoke(tab.Key);
            menu.Items.Add(item);
        }
        menu.Closed += (_, _) => menu.Dispose();
        menu.Show(this, new Point(listButton.Left, listButton.Top), ToolStripDropDownDirection.AboveRight);
    }

    private void Scroll(int amount)
    {
        var next = Math.Clamp(scrollTo + amount, 0, maximumScroll);
        if (next == scrollTo) return;
        scrollFrom = scroll;
        scrollTo = next;
        scrollMotion.Start(MotionClock.Normal);
        ApplyScroll();
    }

    private void ApplyScroll()
    {
        var progress = scrollMotion.At(MotionClock.Normal, 0, MotionClock.Out);
        var next = scrollFrom + (int)Math.Round((scrollTo - scrollFrom) * progress);
        var offset = scroll - next;
        if (offset == 0) return;
        scroll = next;
        for (var i = 0; i < bounds.Length; i++)
        {
            bounds[i].Offset(offset, 0);
            closes[i].Offset(offset, 0);
        }
        Invalidate();
    }

    private Rectangle LabelBounds(int index)
    {
        var rect = bounds[index];
        var inset = DesktopTheme.Px(this, tabs[index].Tool is null ? 10 : 28);
        return new Rectangle(rect.X + inset, rect.Y, Math.Max(1, closes[index].X - rect.X - inset - 2), rect.Height);
    }

    internal string[] SnapshotLabels() => tabs.Select((tab, index) => ShortLabel(tab, LabelBounds(index).Width)).ToArray();

    internal double SnapshotDirtyMarkOpacity(object key) => fadingDirtyMarks.Contains(key)
        ? dirtyMarkMotion.At(MotionClock.Short, 0, MotionClock.Out) : 1;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var background = DesktopTheme.CustomColors ? DesktopTheme.Background : SystemColors.Control;
        g.Clear(background);
        using (var line = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Border : SystemColors.ControlDark))
            g.DrawLine(line, 0, 0, Width, 0);
        var clip = g.Save();
        g.SetClip(viewport, System.Drawing.Drawing2D.CombineMode.Intersect);
        pill.MoveTo(ActiveBounds(), animate: false);
        var moving = pill.Bounds;
        var progress = StripProgress;
        if (fadingDirtyMarks.Count > 0 && dirtyMarkMotion.At(MotionClock.Short, 0, MotionClock.Out) >= 1)
            fadingDirtyMarks.Clear();
        if (progress >= 1 && (previousBounds.Count != 0 || closedTabs.Length != 0))
        {
            previousBounds.Clear();
            closedTabs = [];
        }
        var drawingBounds = tabs.Select((_, index) => PaintBounds(index, progress)).ToArray();
        if (progress < 1)
        {
            foreach (var (closed, original) in closedTabs)
            {
                var disappearing = original with { Width = (int)Math.Round(original.Width * (1 - progress)) };
                if (disappearing.Width < 10) continue;
                var fill = DesktopTheme.Blend(background, DesktopTheme.Hover, 1 - progress);
                var outline = DesktopTheme.Blend(background, DesktopTheme.InputBorder, 1 - progress);
                var ink = DesktopTheme.Blend(background, DesktopTheme.Text, 1 - progress);
                DesktopTheme.Round(g, disappearing, disappearing.Height / 2, fill, outline);
                TextRenderer.DrawText(g, closed, Font, Rectangle.Inflate(disappearing, -4, 0), ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                    TextFormatFlags.PreserveGraphicsClipping);
            }
        }
        for (var i = 0; i < tabs.Length; i++)
        {
            var rect = Rectangle.Inflate(drawingBounds[i], -1, -2);
            if (rect.Width < 2 || rect.Height < 2) continue;
            var fill = i == hover
                ? DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight
                : background;
            var border = DesktopTheme.CustomColors ? DesktopTheme.InputBorder : SystemColors.ControlDark;
            if (progress < 1 && !previousBounds.ContainsKey(tabs[i].Key))
            {
                fill = DesktopTheme.Blend(background, fill, progress);
                border = DesktopTheme.Blend(background, border, progress);
            }
            DesktopTheme.Round(g, rect, rect.Height / 2, fill, border);
        }
        var accent = DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.Highlight;
        if (progress < 1)
        {
            var active = Array.FindIndex(tabs, tab => tab.Active);
            if (active >= 0) moving = Rectangle.Inflate(drawingBounds[active], -1, -2);
        }
        if (moving.Width > 1 && moving.Height > 1)
            DesktopTheme.Round(g, moving, moving.Height / 2, accent, accent);
        for (var i = 0; i < tabs.Length; i++)
        {
            var tab = tabs[i];
            var rect = drawingBounds[i];
            var textInset = DesktopTheme.Px(this, tab.Tool is null ? 10 : 28);
            if (rect.Width < textInset + DesktopTheme.Px(this, 28)) continue;
            var close = CloseBounds(i, rect);
            var text = new Rectangle(rect.X + textInset, rect.Y, Math.Max(1, close.X - rect.X - textInset - 2), rect.Height);
            var overPill = moving.Contains(text.Left + text.Width / 2, text.Top + text.Height / 2);
            var ink = overPill ? (DesktopTheme.CustomColors ? Color.White : SystemColors.HighlightText) :
                DesktopTheme.CustomColors ? DesktopTheme.Text : SystemColors.ControlText;
            if (tab.Tool is { } tool && Glyphs.ForAnalysis(tool) is { } glyph)
            {
                var size = DesktopTheme.Px(this, 14);
                Glyphs.Draw(g, glyph, new RectangleF(rect.Left + DesktopTheme.Px(this, 9),
                    rect.Top + (rect.Height - size) / 2f, size, size), ink);
            }
            var label = ShortLabel(tab, text.Width);
            var markOpacity = tab.Dirty ? SnapshotDirtyMarkOpacity(tab.Key) : 1;
            if (markOpacity < 1 && label.EndsWith(" *", StringComparison.Ordinal))
            {
                var markWidth = TextRenderer.MeasureText(g, "*", Font, Size.Empty, TabTextFlags).Width;
                var labelWidth = TextRenderer.MeasureText(g, label, Font, Size.Empty, TabTextFlags).Width;
                var mark = new Rectangle(text.Left + labelWidth - markWidth, text.Top, markWidth, text.Height);
                var markBackground = overPill ? accent : i == hover ? DesktopTheme.Hover : background;
                TextRenderer.DrawText(g, label[..^2], Font, text, ink, TabTextFlags | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, "*", Font, mark, DesktopTheme.Blend(markBackground, ink, markOpacity), TabTextFlags);
            }
            else TextRenderer.DrawText(g, label, Font, text, ink, TabTextFlags | TextFormatFlags.EndEllipsis);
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
        g.Restore(clip);
        foreach (var (button, label) in new[] { (previousButton, "‹"), (nextButton, "›"), (listButton, "▾") })
            if (!button.IsEmpty) TextRenderer.DrawText(g, label, Font, button, DesktopTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (hoverPlus)
            DesktopTheme.Round(g, plus, DesktopTheme.Px(this, 5), DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight,
                DesktopTheme.CustomColors ? DesktopTheme.Hover : SystemColors.ControlLight);
        using var plusPen = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Accent : SystemColors.ControlText, Math.Max(1.4f, DesktopTheme.Px(this, 1) * 1.6f));
        var c = new PointF(plus.X + plus.Width / 2f, plus.Y + plus.Height / 2f);
        var arm = DesktopTheme.Px(this, 5);
        g.DrawLine(plusPen, c.X - arm, c.Y, c.X + arm, c.Y);
        g.DrawLine(plusPen, c.X, c.Y - arm, c.X, c.Y + arm);
    }

    private int TabAt(Point point)
    {
        if (!viewport.Contains(point)) return -1;
        var progress = StripProgress;
        for (var index = 0; index < tabs.Length; index++)
            if (PaintBounds(index, progress).Contains(point)) return index;
        return -1;
    }

    private bool OverClose(int index, Point point)
    {
        var tab = PaintBounds(index, StripProgress);
        return tab.Width >= DesktopTheme.Px(this, 44) && CloseBounds(index, tab).Contains(point);
    }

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
        var onClose = index >= 0 && OverClose(index, e.Location) ? index : -1;
        var onPlus = plus.Contains(e.Location);
        if (index == hover && onClose == hoverClose && onPlus == hoverPlus) return;
        if (hover != index)
        {
            tips.Hide(this);
            tips.SetToolTip(this, index >= 0
                ? $"{Label(tabs[index])}\n{tabs[index].ToolTitle}\n{tabs[index].Path ?? "파일 없음"}\n{(tabs[index].Dirty ? "저장하지 않은 변경 있음" : "변경 없음")}"
                : null);
        }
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
        tips.Hide(this);
        var index = TabAt(e.Location);
        if (index >= 0) scrollFrom = scrollTo = scroll;
        if (e.Button == MouseButtons.Left && index >= 0 && !OverClose(index, e.Location))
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
        else if (e.Button == MouseButtons.Left && index >= 0 && OverClose(index, e.Location)) CloseRequested?.Invoke(tabs[index].Key);
        else if (e.Button == MouseButtons.Left)
        {
            if (plus.Contains(e.Location)) NewRequested?.Invoke();
            else if (previousButton.Contains(e.Location)) Scroll(-viewport.Width / 2);
            else if (nextButton.Contains(e.Location)) Scroll(viewport.Width / 2);
            else if (listButton.Contains(e.Location)) BrowseTabs();
        }
    }
}
