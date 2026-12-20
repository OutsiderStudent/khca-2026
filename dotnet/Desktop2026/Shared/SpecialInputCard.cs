namespace Khcm.Desktop;

internal static class SpecialInputCard
{
    // These captions are immutable. The guide asks for the same wrapped text
    // several times while measuring its parent card and the scrolling page.
    private sealed class Description : Label
    {
        private (Size Maximum, Font Font, int Dpi) context;
        private readonly Dictionary<Size, Size> measures = new();

        public override Size GetPreferredSize(Size proposedSize)
        {
            var current = (MaximumSize, Font, DeviceDpi);
            if (context != current)
            {
                measures.Clear();
                context = current;
            }
            if (measures.TryGetValue(proposedSize, out var size)) return size;
            if (measures.Count >= 8) measures.Clear();
            return measures[proposedSize] = base.GetPreferredSize(proposedSize);
        }
    }

    internal static RoundedGroupBox Build(Font font, (ToggleSwitch Switch, string When)[] rows)
    {
        var guide = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(8, 2, 8, 2) };
        guide.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        guide.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var background = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Control;
        var descriptions = new List<Label>(rows.Length);
        var switchFont = new Font(font, FontStyle.Bold);
        guide.Disposed += (_, _) => switchFont.Dispose();
        guide.SuspendLayout();
        foreach (var (toggle, when) in rows)
        {
            toggle.AutoSize = true;
            toggle.Font = switchFont;
            toggle.Anchor = AnchorStyles.Left;
            toggle.AccessibleDescription = when;
            toggle.Margin = new Padding(4, DesktopTheme.Px(guide, 8), DesktopTheme.Px(guide, 18), DesktopTheme.Px(guide, 8));
            var description = new Description
            {
                Text = when, AutoSize = true, MaximumSize = new Size(DesktopTheme.Px(guide, 680), 0), Anchor = AnchorStyles.Left,
                Margin = new Padding(0, DesktopTheme.Px(guide, 8), 0, DesktopTheme.Px(guide, 8)),
            };
            description.Click += (_, _) =>
            {
                if (!toggle.Enabled) return;
                toggle.Focus();
                toggle.Checked = !toggle.Checked;
            };
            descriptions.Add(description);
            guide.Controls.Add(toggle);
            guide.Controls.Add(description);

            BindRowTint(toggle, () => toggle.Checked && toggle.Enabled
                ? DesktopTheme.CustomColors ? DesktopTheme.AccentTint : SystemColors.ControlLight : background,
                color =>
            {
                toggle.BackColor = description.BackColor = color;
                guide.Invalidate();
            });
        }
        guide.ResumeLayout(true);
        guide.CellPaint += (_, e) =>
        {
            var row = e.Row;
            if (row >= rows.Length) return;
            var toggle = rows[row].Switch;
            if (toggle.BackColor != background)
                using (var tint = new SolidBrush(toggle.BackColor)) e.Graphics.FillRectangle(tint, e.CellBounds);
            using var line = new Pen(DesktopTheme.CustomColors ? DesktopTheme.Divider : SystemColors.ControlDark);
            e.Graphics.DrawLine(line, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
        };
        // Measure at the actual description column width so narrow windows wrap the full text.
        var wrapping = false;
        void FitDescriptions()
        {
            if (wrapping || guide.GetColumnWidths() is not { Length: > 0 } widths) return;
            var width = Math.Max(DesktopTheme.Px(guide, 100), widths[^1] - 2);
            if (descriptions.All(label => label.MaximumSize.Width == width)) return;
            wrapping = true;
            guide.SuspendLayout();
            try { foreach (var label in descriptions) label.MaximumSize = new Size(width, 0); }
            finally
            {
                guide.ResumeLayout(true);
                wrapping = false;
            }
        }
        guide.SizeChanged += (_, _) => FitDescriptions();
        guide.Layout += (_, _) => FitDescriptions();
        return new RoundedGroupBox { Text = "특수 입력", Dock = DockStyle.Top, AutoSize = true, Controls = { guide } };
    }

    internal static RoundedGroupBox BuildWithToolTips(Font font, (ToggleSwitch Switch, string When)[] rows, ToolTip tips)
    {
        var guide = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(8, 2, 8, 2) };
        guide.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var switchFont = new Font(font, FontStyle.Bold);
        guide.Disposed += (_, _) => switchFont.Dispose();
        foreach (var (toggle, when) in rows)
        {
            var row = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty,
            };
            toggle.AutoSize = true;
            toggle.Font = switchFont;
            toggle.Margin = new Padding(4, 6, 4, 6);
            toggle.AccessibleDescription = when;
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            toggle.Dock = DockStyle.Top;
            row.Controls.Add(toggle);
            guide.Controls.Add(row);
            tips.SetToolTip(toggle, when);
            tips.SetToolTip(row, when);

            BindRowTint(toggle, () => DesktopTheme.CustomColors
                ? !toggle.Enabled ? DesktopTheme.DisabledFill : toggle.Checked ? DesktopTheme.AccentTint : DesktopTheme.Surface
                : SystemColors.Control, color => row.BackColor = toggle.BackColor = color);
        }
        var card = new RoundedGroupBox { Text = "특수 입력", Dock = DockStyle.Top, AutoSize = true, Controls = { guide } };
        card.BackColorChanged += (_, _) => guide.BackColor = card.BackColor;
        return card;
    }

    private static void BindRowTint(ToggleSwitch toggle, Func<Color> target, Action<Color> paint)
    {
        MotionClock? motion = null;
        var from = target();
        var to = from;
        paint(to);
        toggle.Disposed += (_, _) => motion?.Dispose();

        void Frame() => paint(DesktopTheme.Blend(from, to, motion!.At(MotionClock.Short, 0, MotionClock.Out)));

        void Update(bool useMotion)
        {
            from = toggle.BackColor;
            to = target();
            if (!useMotion || !toggle.Focused || !toggle.Visible || !MotionClock.Allowed || from == to)
            {
                from = to;
                paint(to);
                return;
            }
            motion ??= new MotionClock(Frame, animateTabs: true, owner: toggle);
            motion.Start(MotionClock.Short);
            Frame();
        }

        toggle.CheckedChanged += (_, _) => Update(useMotion: true);
        toggle.EnabledChanged += (_, _) => Update(useMotion: false);
    }
}
