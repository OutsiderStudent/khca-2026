namespace Khcm.Desktop;

internal static class JunctionInputLayout
{
    internal static RadioButton ChoiceCard(string label)
    {
        var button = new ChoiceRadio
        {
            Appearance = Appearance.Button, FlatStyle = FlatStyle.Flat, Text = label,
            AccessibleName = label, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0), BackColor = DesktopTheme.CustomColors ? DesktopTheme.Surface : SystemColors.Control,
        };
        if (DesktopTheme.CustomColors)
        {
            button.FlatAppearance.BorderColor = DesktopTheme.InputBorder;
            button.FlatAppearance.CheckedBackColor = DesktopTheme.AccentTint;
            button.FlatAppearance.MouseOverBackColor = DesktopTheme.Hover;
            button.CheckedChanged += (_, _) =>
            {
                button.ForeColor = button.Checked ? DesktopTheme.AccentText : DesktopTheme.Text;
                button.FlatAppearance.BorderColor = button.Checked ? DesktopTheme.Accent : DesktopTheme.InputBorder;
            };
        }
        return button;
    }

    internal static void AnimateChoices(TableLayoutPanel group)
    {
        if (!DesktopTheme.CustomColors) return;
        var choices = group.Controls.OfType<ChoiceRadio>().ToArray();
        void Redraw()
        {
            foreach (var choice in choices) choice.Invalidate();
        }
        var selection = new SlidingTabPill(group, MotionClock.Normal, Redraw);
        foreach (var choice in choices)
        {
            choice.Selection = selection;
            choice.CheckedChanged += (_, _) =>
            {
                if (!choice.Checked) return;
                selection.MoveTo(choice.Bounds, group.Visible && group.IsHandleCreated);
                Redraw();
            };
        }
        void Resize()
        {
            selection.MoveTo(choices.FirstOrDefault(choice => choice.Checked)?.Bounds ?? Rectangle.Empty, animate: false);
            Redraw();
        }
        group.Layout += (_, _) => Resize();
        Resize();
    }

    internal sealed class ChoiceRadio : RadioButton
    {
        internal SlidingTabPill? Selection { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Selection is null || !DesktopTheme.CustomColors)
            {
                base.OnPaint(e);
                return;
            }
            var bounds = Rectangle.Inflate(ClientRectangle, -1, -1);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
            var fill = Enabled ? (hover ? DesktopTheme.Hover : DesktopTheme.Surface) : DesktopTheme.DisabledFill;
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, 4), fill,
                Checked && Enabled ? DesktopTheme.Accent : DesktopTheme.InputBorder);
            var highlight = Selection.Bounds;
            highlight.Offset(-Left, -Top);
            if (Enabled && highlight.IntersectsWith(bounds))
            {
                var state = e.Graphics.Save();
                try
                {
                    e.Graphics.SetClip(Rectangle.Inflate(bounds, -1, -1), System.Drawing.Drawing2D.CombineMode.Intersect);
                    using var path = DesktopTheme.RoundedPath(highlight, DesktopTheme.Px(this, 4));
                    using var brush = new SolidBrush(DesktopTheme.AccentTint);
                    e.Graphics.FillPath(brush, path);
                }
                finally { e.Graphics.Restore(state); }
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, bounds, Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3));
        }
    }

    internal static TableLayoutPanel Columns(Control left, Control right, float leftPercent)
    {
        var columns = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty,
        };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, leftPercent));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - leftPercent));
        columns.Controls.Add(left, 0, 0);
        columns.Controls.Add(right, 1, 0);
        return columns;
    }
}
