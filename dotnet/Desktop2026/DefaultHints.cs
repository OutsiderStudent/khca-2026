using System.Globalization;

namespace Khcm.Desktop;

// "(기본값)" after a value that is still the default (user request 2026-11-30). The default of a field is the
// value a new analysis starts with, read once when the analysis window is created (before any file is opened).
// Zero starting values (volumes, counts to fill in) are inputs, not defaults, and get no mark. The mark is a
// muted label inside the box after the text; it hides when the value changes or does not fit.
internal static class DefaultHints
{
    internal static void Record(Control root)
    {
        if (!DesktopTheme.CustomColors) return;
        foreach (var control in DesktopTheme.Descendants(root).ToArray())
        {
            switch (control)
            {
                case UpDownBase spin when spin.Controls.Count > 1 && spin.Controls[1] is TextBox inner:
                    Attach(inner, () => spin.Text);
                    break;
                case TextBox box when box.Parent is not UpDownBase && !box.Multiline && !box.ReadOnly &&
                    box is not DataGridViewTextBoxEditingControl && box.TextAlign == HorizontalAlignment.Left:
                    Attach(box, () => box.Text);
                    break;
            }
        }
    }

    private static void Attach(TextBox box, Func<string> current)
    {
        var start = current().Trim();
        if (!double.TryParse(start, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var standard) ||
            !double.IsFinite(standard) || standard == 0) return;
        var hint = new Label
        {
            Text = "(기본값)", AutoSize = true, UseMnemonic = false, ForeColor = DesktopTheme.Muted, Cursor = Cursors.IBeam,
            BackColor = box.BackColor, AccessibleRole = AccessibleRole.StaticText,
        };
        box.Controls.Add(hint);
        hint.Click += (_, _) => box.Focus();
        void Update(object? sender, EventArgs e)
        {
            var text = current().Trim();
            var same = double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) &&
                Math.Abs(value - standard) <= Math.Abs(standard) * 1e-12;
            var used = TextRenderer.MeasureText(box.Text, box.Font).Width;
            var size = hint.PreferredSize;
            var gap = DesktopTheme.Px(box, 6);
            hint.Visible = same && used + gap + size.Width <= box.ClientSize.Width;
            hint.BackColor = box.BackColor;
            hint.Location = new Point(Math.Min(box.ClientSize.Width - size.Width, used + gap), Math.Max(0, (box.ClientSize.Height - size.Height) / 2));
            box.AccessibleDescription = same ? "기본값" : null;
        }
        box.TextChanged += Update;
        box.Resize += Update;
        box.FontChanged += Update;
        box.BackColorChanged += Update;
        Update(null, EventArgs.Empty);
    }
}
