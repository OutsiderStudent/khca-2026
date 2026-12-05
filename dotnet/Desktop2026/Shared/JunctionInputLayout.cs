namespace Khcm.Desktop;

internal static class JunctionInputLayout
{
    internal static RadioButton ChoiceCard(string label)
    {
        var button = new RadioButton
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
