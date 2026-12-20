namespace Khcm.Desktop;

internal static class JunctionInputLayout
{
    internal const int AnalysisChoiceHeight = 56;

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

    internal sealed class ChoiceRadio : RadioButton
    {
        internal ChoiceRadio()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Opaque, DesktopTheme.CustomColors);
        }

        protected override void OnSystemColorsChanged(EventArgs e)
        {
            base.OnSystemColorsChanged(e);
            SetStyle(ControlStyles.Opaque, DesktopTheme.CustomColors);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!DesktopTheme.CustomColors)
            {
                base.OnPaint(e);
                return;
            }
            var background = DesktopTheme.Background;
            for (var owner = Parent; owner is not null; owner = owner.Parent)
            {
                if (owner.BackColor.A != 255) continue;
                background = owner.BackColor;
                break;
            }
            e.Graphics.Clear(background);
            var bounds = Rectangle.Inflate(ClientRectangle, -1, -1);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
            var fill = !Enabled ? DesktopTheme.DisabledFill :
                Checked ? DesktopTheme.AccentTint : hover ? DesktopTheme.Hover : DesktopTheme.Surface;
            DesktopTheme.Round(e.Graphics, bounds, DesktopTheme.Px(this, 4), fill,
                Checked && Enabled ? DesktopTheme.Accent : DesktopTheme.InputBorder);
            TextRenderer.DrawText(e.Graphics, Text, Font, bounds, Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues) DesktopTheme.FocusRing(e.Graphics, this, bounds);
        }
    }

    internal static TableLayoutPanel Columns(Control left, Control right, float leftPercent, bool alignBottom = false)
    {
        var columns = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty,
        };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, leftPercent));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - leftPercent));
        if (alignBottom)
        {
            // Both cards contribute their preferred height to the auto-sized row.
            columns.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            columns.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.Dock = right.Dock = DockStyle.Fill;
            // Equal bottom margins keep the visible card borders aligned.
            var bottom = Math.Max(left.Margin.Bottom, right.Margin.Bottom);
            left.Margin = new Padding(left.Margin.Left, left.Margin.Top, left.Margin.Right, bottom);
            right.Margin = new Padding(right.Margin.Left, right.Margin.Top, right.Margin.Right, bottom);
        }
        columns.Controls.Add(left, 0, 0);
        columns.Controls.Add(right, 1, 0);
        return columns;
    }
}
