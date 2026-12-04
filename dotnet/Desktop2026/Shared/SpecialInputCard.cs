namespace Khcm.Desktop;

internal static class SpecialInputCard
{
    internal static RoundedGroupBox Build(Font font, (ToggleSwitch Switch, string When)[] rows, bool stacked = false)
    {
        var guide = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = stacked ? 1 : 2, Padding = new Padding(8, 2, 8, 2) };
        if (!stacked) guide.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        guide.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var background = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Control;
        guide.EnabledChanged += (_, _) =>
        {
            if (DesktopTheme.CustomColors) guide.BackColor = guide.Enabled ? background : DesktopTheme.DisabledFill;
        };
        var descriptions = new List<Label>(rows.Length);
        var switchFont = new Font(font, FontStyle.Bold);
        guide.Disposed += (_, _) => switchFont.Dispose();
        foreach (var (toggle, when) in rows)
        {
            toggle.AutoSize = true;
            toggle.Font = switchFont;
            toggle.Anchor = AnchorStyles.Left;
            toggle.AccessibleDescription = when;
            toggle.Margin = stacked ? new Padding(4, 6, 0, 0)
                : new Padding(4, DesktopTheme.Px(guide, 8), DesktopTheme.Px(guide, 18), DesktopTheme.Px(guide, 8));
            var description = new Label
            {
                Text = when, AutoSize = !stacked, AutoEllipsis = stacked,
                MaximumSize = stacked ? Size.Empty : new Size(DesktopTheme.Px(guide, 680), 0),
                Anchor = stacked ? AnchorStyles.Left | AnchorStyles.Right : AnchorStyles.Left,
                Height = font.Height + DesktopTheme.Px(guide, 3),
                Margin = stacked ? new Padding(4 + toggle.CaptionInset, 2, 4, 8)
                    : new Padding(0, DesktopTheme.Px(guide, 8), 0, DesktopTheme.Px(guide, 8)),
            };
            description.Click += (_, _) =>
            {
                if (toggle.Enabled) toggle.Checked = !toggle.Checked;
            };
            descriptions.Add(description);
            guide.Controls.Add(toggle);
            guide.Controls.Add(description);

            void UpdateRow()
            {
                toggle.BackColor = description.BackColor = DesktopTheme.CustomColors
                    ? !toggle.Enabled ? DesktopTheme.DisabledFill : toggle.Checked ? DesktopTheme.AccentTint : background
                    : toggle.Checked && toggle.Enabled ? SystemColors.ControlLight : background;
                guide.Invalidate();
            }
            toggle.CheckedChanged += (_, _) => UpdateRow();
            toggle.EnabledChanged += (_, _) => UpdateRow();
            UpdateRow();
        }
        guide.CellPaint += (_, e) =>
        {
            var row = stacked ? e.Row / 2 : e.Row;
            if (row >= rows.Length) return;
            var toggle = rows[row].Switch;
            if (toggle.Checked && toggle.Enabled)
                using (var tint = new SolidBrush(toggle.BackColor)) e.Graphics.FillRectangle(tint, e.CellBounds);
            if (stacked && e.Row % 2 == 0) return;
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
            try { foreach (var label in descriptions) label.MaximumSize = new Size(width, 0); }
            finally { wrapping = false; }
        }
        if (!stacked)
        {
            guide.SizeChanged += (_, _) => FitDescriptions();
            guide.Layout += (_, _) => FitDescriptions();
        }
        return new RoundedGroupBox { Text = "특수 입력", Dock = DockStyle.Top, AutoSize = true, Controls = { guide } };
    }
}
